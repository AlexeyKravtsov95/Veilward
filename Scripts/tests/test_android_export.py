"""AND1-01…04, AND1-07: оркестрация, source provenance, semantic drift и APK-аудит с fake Unity/SDK tools.

Host-тесты НЕ доказывают реальную IL2CPP/Android сборку или работу на физическом устройстве.
"""
import importlib.util
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
import zipfile

sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location("android_export", Path(__file__).parents[1] / "export-android.py")
android = importlib.util.module_from_spec(spec)
spec.loader.exec_module(android)


def write_executable(path: Path, content: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding="utf-8")
    path.chmod(0o755)


def write_fake_apk(apk_path: Path, abis=("arm64-v8a",), include_libs=True, include_manifest=True) -> None:
    with zipfile.ZipFile(apk_path, "w", compression=zipfile.ZIP_DEFLATED) as archive:
        if include_manifest:
            archive.writestr("AndroidManifest.xml", b"fake-binary-manifest")
        archive.writestr("classes.dex", b"fake-dex")
        if include_libs:
            for abi in abis:
                archive.writestr(f"lib/{abi}/libil2cpp.so", b"fake-il2cpp")
                archive.writestr(f"lib/{abi}/libunity.so", b"fake-unity")


PROJECT_SETTINGS_FIXTURE = """\
%YAML 1.1
PlayerSettings:
  AndroidMinSdkVersion: 29
  AndroidTargetSdkVersion: 36
  iOSTargetOSVersionString: 17.0
  m_BuildTargetBatching: []
  m_BuildTargetGraphicsAPIs:
  - m_BuildTarget: AndroidPlayer
    m_APIs: 0b000000
    m_Automatic: 0
"""

UNITY_CONNECT_FIXTURE = """\
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!310 &1
UnityConnectSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 1
  m_Enabled: 0
  m_TestMode: 0
  UnityAnalyticsSettings:
    m_Enabled: 0
"""

MOBILE_RP_FIXTURE = """\
%YAML 1.1
MonoBehaviour:
  k_AssetVersion: 12
  m_RenderScale: 1
  m_ShadowDistance: 50
  m_ReflectionProbeBoxProjection: 1
  m_ColorGradingLutSize: 32
  m_UseLegacyLightmaps: 0
  m_PrefilteringModeAdditionalLight: 4
  m_PrefilterUseLegacyLightmaps: 0
"""

VOLUME_PROFILE_FIXTURE = """\
%YAML 1.1
MonoBehaviour:
  skyOcclusionIntensityMultiplier:
    m_OverrideState: 1
    m_Value: 1
  highQualityFiltering:
    m_OverrideState: 1
    m_Value: 0
  components:
  - {fileID: -6288072647309666549}
  - {fileID: -7750755424749557576}
  - {fileID: -5139089513906902183}
"""

URP_GLOBAL_FIXTURE = """\
%YAML 1.1
MonoBehaviour:
  m_Settings:
    m_List:
      - rid: 6852985685364965378
      - rid: 4609416728803541008
    m_RuntimeSettings:
      m_List: []
  m_RenderingLayerNames:
  - Default
"""


class AndroidExportTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.base_tmp = Path(self.temp.name).resolve()
        self.root = self.base_tmp / "project"
        self.root.mkdir()
        self.editor_root = self.base_tmp / "Editor/6000.3.28f1"
        self.editor = self.editor_root / "Unity.app/Contents/MacOS/Unity"
        write_executable(self.editor, "#!/bin/sh\nexit 0\n")

        self.android_player = self.editor_root / "PlaybackEngines/AndroidPlayer"
        write_executable(self.android_player / "OpenJDK/bin/java", "#!/bin/sh\nexit 0\n")
        (self.android_player / "SDK/platforms/android-36").mkdir(parents=True)
        (self.android_player / "NDK").mkdir(parents=True)
        (self.android_player / "NDK/source.properties").write_text("Pkg.Revision = 27.2.12479018\n", encoding="utf-8")

        self.build_tools = self.android_player / "SDK/build-tools/36.0.0"
        self.badging_template = (
            "package: name='com.veilward.spiritdefense' versionCode='{vc}' versionName='{vn}'\n"
            "minSdkVersion:'29'\n"
            "targetSdkVersion:'36'\n"
            "launchable-activity: name='com.unity3d.player.UnityPlayerGameActivity'\n"
            "  uses-gl-es: '0x30000'\n"
            "  uses-feature: name='android.hardware.screen.landscape'\n"
            "native-code: 'arm64-v8a'\n"
        )
        self.xmltree_template = (
            "          E: activity (line=73)\n"
            "            A: http://schemas.android.com/apk/res/android:name(0x01010003)=\"com.unity3d.player.UnityPlayerGameActivity\"\n"
            "            A: http://schemas.android.com/apk/res/android:screenOrientation(0x0101001e)=6\n"
        )
        self.write_sdk_tools()

        (self.root / ".gitignore").write_text(
            "Builds/\nLibrary/\nTemp/\n[Bb]uild/\n*.log\n.DS_Store\n",
            encoding="utf-8",
        )
        (self.root / "Assets/Settings").mkdir(parents=True)
        (self.root / "Packages").mkdir(parents=True)
        (self.root / "ProjectSettings").mkdir(parents=True)
        (self.root / "Assets/scene.meta").write_text("unchanged GUID\n", encoding="utf-8")
        (self.root / "Packages/manifest.json").write_text("{}\n", encoding="utf-8")
        (self.root / "ProjectSettings/ProjectSettings.asset").write_text(PROJECT_SETTINGS_FIXTURE, encoding="utf-8")
        (self.root / "ProjectSettings/UnityConnectSettings.asset").write_text(UNITY_CONNECT_FIXTURE, encoding="utf-8")
        (self.root / "Assets/Settings/Mobile_RPAsset.asset").write_text(MOBILE_RP_FIXTURE, encoding="utf-8")
        (self.root / "Assets/Settings/DefaultVolumeProfile.asset").write_text(VOLUME_PROFILE_FIXTURE, encoding="utf-8")
        (self.root / "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset").write_text(
            URP_GLOBAL_FIXTURE, encoding="utf-8"
        )
        for args in (
            ("init", "-q"),
            ("add", "."),
            ("-c", "user.name=Test", "-c", "user.email=test@example.invalid", "commit", "-qm", "fixture"),
        ):
            android.git(self.root, *args)
        self.real_run = subprocess.run

    def write_sdk_tools(self, badging_override=None, xmltree_override=None, apksigner_exit=0, aapt2_exit=0):
        badging = badging_override if badging_override is not None else self.badging_template.format(vc="1", vn="0.1.0")
        xmltree = xmltree_override if xmltree_override is not None else self.xmltree_template
        write_executable(
            self.build_tools / "aapt2",
            "#!/usr/bin/env python3\n"
            "import sys\n"
            f"if len(sys.argv) >= 3 and sys.argv[2] == 'xmltree':\n"
            f"    sys.stdout.write({xmltree!r})\n"
            f"else:\n"
            f"    sys.stdout.write({badging!r})\n"
            f"raise SystemExit({aapt2_exit})\n",
        )
        write_executable(
            self.build_tools / "apksigner",
            "#!/usr/bin/env python3\n"
            "import sys\n"
            "sys.stdout.write('Verifies\\nVerified using v2 scheme (APK Signature Scheme v2): true\\nSigner #1 certificate DN: C=US, O=Android, CN=Android Debug\\n')\n"
            f"raise SystemExit({apksigner_exit})\n",
        )

    def make_unity_runner(
        self,
        *,
        returncode=0,
        write_apk=True,
        write_receipt=True,
        receipt_overrides=None,
        receipt_raw=None,
        apk_abis=("arm64-v8a",),
        apk_include_libs=True,
        apk_corrupt=False,
        write_log=True,
        extra_hook=None,
    ):
        captured_commands = []

        def runner(command, **kwargs):
            if Path(command[0]) != self.editor.resolve():
                return self.real_run(command, **kwargs)
            captured_commands.append(list(command))
            env = kwargs["env"]
            out = Path(env["VEILWARD_ANDROID_OUTPUT"])
            out.mkdir(parents=True, exist_ok=True)
            if write_log:
                Path(command[command.index("-logFile") + 1]).write_text("fake Unity Android log\n", encoding="utf-8")
            version = env["VEILWARD_ANDROID_VERSION"]
            version_code = int(env["VEILWARD_ANDROID_VERSION_CODE"])
            development = env.get("VEILWARD_ANDROID_DEVELOPMENT") == "1"
            expected = android.expected_receipt_fields(env["VEILWARD_SOURCE_SHA"], version, version_code, development)
            apk_path = out / expected["apkFileName"]
            if write_apk:
                if apk_corrupt:
                    apk_path.write_bytes(b"not-a-valid-zip")
                else:
                    write_fake_apk(apk_path, abis=apk_abis, include_libs=apk_include_libs)
            if write_receipt:
                receipt_path = out / "veilward-android-build.json"
                if receipt_raw is not None:
                    receipt_path.write_text(receipt_raw, encoding="utf-8")
                else:
                    payload = dict(expected)
                    payload["warnings"] = 0
                    payload["apkSizeBytes"] = apk_path.stat().st_size if apk_path.exists() else 0
                    payload["apkSha256"] = android.sha256_file(apk_path) if apk_path.exists() else ("0" * 64)
                    if receipt_overrides:
                        payload.update(receipt_overrides)
                    receipt_path.write_text(json.dumps(payload, indent=2), encoding="utf-8")
            if extra_hook is not None:
                extra_hook(command, kwargs)
            return subprocess.CompletedProcess(command, returncode)

        return runner, captured_commands

    def run_build(
        self,
        runner=None,
        version="0.1.0",
        version_code="1",
        development=False,
        tracked_drift_policy="report-derived",
    ):
        if runner is None:
            runner, _ = self.make_unity_runner()
        with patch.object(android.subprocess, "run", side_effect=runner):
            return android.run_export(
                self.root,
                self.editor,
                version,
                version_code,
                development=development,
                tracked_drift_policy=tracked_drift_policy,
            )

    def test_invalid_version_and_version_code_rejected_before_unity(self):
        for version, code in (
            ("1.0", "1"),
            ("0.1.0\n", "1"),
            ("../0.1.0", "1"),
            ("0.1.0", "0"),
            ("0.1.0", "01"),
            ("0.1.0", "-1"),
            ("0.1.0", "1000000000"),
            ("0.1.0", "abc"),
        ):
            with self.subTest(version=version, code=code), self.assertRaises(ValueError):
                android.run_export(self.root, self.editor, version, code)
        self.assertFalse((self.root / "Builds").exists())

    def test_missing_android_module_and_toolchain_components_rejected(self):
        (self.android_player / "NDK/source.properties").unlink()
        with self.assertRaisesRegex(ValueError, "Android NDK"):
            self.run_build()
        (self.android_player / "NDK/source.properties").write_text("Pkg.Revision = 27.2.12479018\n", encoding="utf-8")

        (self.android_player / "SDK/platforms/android-36").rmdir()
        with self.assertRaisesRegex(ValueError, "android-36"):
            self.run_build()
        (self.android_player / "SDK/platforms/android-36").mkdir()

        (self.android_player / "OpenJDK/bin/java").unlink()
        with self.assertRaisesRegex(ValueError, "OpenJDK"):
            self.run_build()
        write_executable(self.android_player / "OpenJDK/bin/java", "#!/bin/sh\nexit 0\n")

        (self.build_tools / "apksigner").unlink()
        with self.assertRaisesRegex(ValueError, "aapt2 and apksigner"):
            self.run_build()
        self.write_sdk_tools()

        shutil.rmtree(self.android_player)
        with self.assertRaisesRegex(ValueError, "Android Build Support"):
            self.run_build()

    def test_bundle_layout_android_support_is_detected(self):
        bundle_player = self.editor.parent.parent / "PlaybackEngines/AndroidPlayer"
        bundle_player.parent.mkdir(parents=True)
        self.android_player.rename(bundle_player)
        output = self.run_build()
        self.assertTrue((output / "veilward-0.1.0-vc1.apk").is_file())

    def test_open_editor_and_lockfile_rejected(self):
        descriptor = self.root / "Library/Pipeline/.unity-pipeline-port"
        descriptor.parent.mkdir(parents=True)
        descriptor.touch()
        with self.assertRaisesRegex(ValueError, "close the Editor"):
            self.run_build()
        descriptor.unlink()

        lockfile = self.root / "Temp/UnityLockfile"
        lockfile.parent.mkdir(parents=True)
        lockfile.touch()
        with self.assertRaisesRegex(ValueError, "close the Editor"):
            self.run_build()

    def test_preexisting_untracked_and_ignored_project_inputs_rejected_while_user_note_preserved(self):
        note = self.root / "OwnerNote.txt"
        note.write_text("do not delete me\n", encoding="utf-8")

        # Unity-ignored OS dotfile (.DS_Store) does not falsely block; unrelated root note preserved.
        ds_store = self.root / "Assets/.DS_Store"
        ds_store.write_bytes(b"finder")
        output = self.run_build()
        self.assertTrue((output / "veilward-0.1.0-vc1.apk").is_file())
        self.assertEqual("do not delete me\n", note.read_text(encoding="utf-8"))
        ds_store.unlink()

        # Pre-existing untracked files inside Assets, Packages, ProjectSettings must block BEFORE Unity.
        for rel in (
            "Assets/InjectedScript.cs",
            "Packages/local-override.json",
            "ProjectSettings/ExtraSettings.asset",
        ):
            with self.subTest(untracked=rel):
                extra = self.root / rel
                extra.write_text("untracked input\n", encoding="utf-8")
                runner, commands = self.make_unity_runner()
                with self.assertRaisesRegex(ValueError, "pre-existing untracked files"):
                    self.run_build(runner=runner)
                self.assertEqual([], commands)
                self.assertEqual("untracked input\n", extra.read_text(encoding="utf-8"))
                self.assertEqual("do not delete me\n", note.read_text(encoding="utf-8"))
                extra.unlink()

        # Build-relevant ignored files inside Assets/ProjectSettings must block BEFORE Unity.
        for rel in (
            "Assets/Build/HiddenScript.cs",
            "Assets/extra.log",
            "ProjectSettings/override.log",
        ):
            with self.subTest(ignored=rel):
                extra = self.root / rel
                extra.parent.mkdir(parents=True, exist_ok=True)
                extra.write_text("ignored build input\n", encoding="utf-8")
                runner, commands = self.make_unity_runner()
                with self.assertRaisesRegex(ValueError, "build-relevant ignored files"):
                    self.run_build(runner=runner)
                self.assertEqual([], commands)
                self.assertEqual("ignored build input\n", extra.read_text(encoding="utf-8"))
                self.assertEqual("do not delete me\n", note.read_text(encoding="utf-8"))
                extra.unlink()

        # Dirty tracked file also rejected while preserving user note.
        (self.root / "Assets/scene.meta").write_text("dirty tracked\n", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "tracked files have uncommitted changes"):
            self.run_build()
        self.assertEqual("do not delete me\n", note.read_text(encoding="utf-8"))

    def test_git_head_and_inventory_change_during_build_rejected_and_preserves_previous(self):
        previous = self.run_build()
        prev_bytes = (previous / "veilward-0.1.0-vc1.apk").read_bytes()

        # 1. Git HEAD mutated during Unity run.
        def move_head(_cmd, _kwargs):
            android.git(
                self.root,
                "-c",
                "user.name=Test",
                "-c",
                "user.email=test@example.invalid",
                "commit",
                "--allow-empty",
                "-qm",
                "unexpected head move",
            )

        head_runner, _ = self.make_unity_runner(extra_hook=move_head)
        with self.assertRaisesRegex(ValueError, "Git HEAD changed"):
            self.run_build(runner=head_runner)
        report = json.loads((self.root / "Builds/Android/last-tracked-drift.json").read_text(encoding="utf-8"))
        self.assertTrue(report["headChanged"])
        self.assertNotEqual(report["sourceSHA"], report["afterHeadSHA"])
        self.assertEqual(prev_bytes, (previous / "veilward-0.1.0-vc1.apk").read_bytes())

        # 2. Tracked inventory altered (staged new file) during Unity run.
        def add_tracked_inventory(_cmd, _kwargs):
            new_file = self.root / "Assets/StagedDuringBuild.cs"
            new_file.write_text("// staged\n", encoding="utf-8")
            android.git(self.root, "add", "Assets/StagedDuringBuild.cs")

        inv_runner, _ = self.make_unity_runner(extra_hook=add_tracked_inventory)
        with self.assertRaisesRegex(ValueError, "tracked Git inventory changed"):
            self.run_build(runner=inv_runner)
        report = json.loads((self.root / "Builds/Android/last-tracked-drift.json").read_text(encoding="utf-8"))
        self.assertEqual(["Assets/StagedDuringBuild.cs"], report["trackedInventoryAdded"])
        self.assertEqual(prev_bytes, (previous / "veilward-0.1.0-vc1.apk").read_bytes())
        android.git(self.root, "rm", "-qf", "Assets/StagedDuringBuild.cs")

        # 3. Build-relevant ignored file created inside Assets/ during Unity run.
        def create_ignored_asset(_cmd, _kwargs):
            ignored = self.root / "Assets/Build/GeneratedDuringBuild.cs"
            ignored.parent.mkdir(parents=True, exist_ok=True)
            ignored.write_text("// generated\n", encoding="utf-8")

        ign_runner, _ = self.make_unity_runner(extra_hook=create_ignored_asset)
        with self.assertRaisesRegex(ValueError, "new untracked or build-relevant ignored files"):
            self.run_build(runner=ign_runner)
        self.assertTrue((self.root / "Assets/Build/GeneratedDuringBuild.cs").is_file())
        self.assertEqual(prev_bytes, (previous / "veilward-0.1.0-vc1.apk").read_bytes())

    def test_reuses_existing_checkout_without_worktree_and_replaces_output_atomically(self):
        before = android.snapshot_tracked(self.root)
        runner, commands = self.make_unity_runner()
        first = self.run_build(runner=runner)
        self.assertEqual(self.root / "Builds/Android/0.1.0-1", first)
        cmd = commands[-1]
        self.assertEqual(str(self.root), cmd[cmd.index("-projectPath") + 1])
        self.assertEqual("Android", cmd[cmd.index("-buildTarget") + 1])
        self.assertEqual("Veilward.Editor.AndroidBuild.Export", cmd[cmd.index("-executeMethod") + 1])
        self.assertTrue((first / "veilward-0.1.0-vc1.apk").is_file())
        self.assertTrue((first / "veilward-android-build.json").is_file())
        self.assertTrue((first / "apk-audit.json").is_file())
        self.assertTrue((first / "source-audit.json").is_file())

        (first / "obsolete.tmp").write_text("stale", encoding="utf-8")
        second = self.run_build(runner=runner)
        self.assertEqual(first, second)
        self.assertFalse((second / "obsolete.tmp").exists())
        self.assertEqual(before, android.snapshot_tracked(self.root))
        worktrees = android.git(self.root, "worktree", "list", "--porcelain").decode("utf-8")
        self.assertEqual(1, worktrees.count("worktree "))

    def test_failed_unity_preserves_previous_output_and_log_symlink_target(self):
        previous = self.run_build()
        prev_apk = (previous / "veilward-0.1.0-vc1.apk").read_bytes()
        external = self.base_tmp / "external-target.txt"
        external.write_text("untouched\n", encoding="utf-8")
        last_log = self.root / "Builds/Android/last-export.log"
        last_log.unlink(missing_ok=True)
        last_log.symlink_to(external)

        fail_runner, _ = self.make_unity_runner(returncode=1, write_apk=False, write_receipt=False)
        with self.assertRaisesRegex(ValueError, "Unity Android build failed"):
            self.run_build(runner=fail_runner)
        self.assertEqual(prev_apk, (previous / "veilward-0.1.0-vc1.apk").read_bytes())
        self.assertEqual("untouched\n", external.read_text(encoding="utf-8"))
        self.assertFalse(last_log.is_symlink())

    def test_empty_success_or_invalid_receipt_preserves_previous_output(self):
        previous = self.run_build()
        prev_receipt = (previous / "veilward-android-build.json").read_bytes()

        empty_runner, _ = self.make_unity_runner(returncode=0, write_apk=False, write_receipt=False)
        with self.assertRaisesRegex(ValueError, "did not produce expected APK"):
            self.run_build(runner=empty_runner)

        for label, overrides, raw in (
            ("non-object", None, "[]"),
            ("bad-json", None, "{bad"),
            ("wrong-sha", {"sourceSHA": "0" * 40}, None),
            ("wrong-app-id", {"applicationId": "com.example.wrong"}, None),
            ("wrong-abi", {"abi": "armeabi-v7a"}, None),
            ("wrong-gfx", {"graphicsApis": ["Vulkan"]}, None),
            ("wrong-content", {"contentId": "wrong"}, None),
            ("wrong-scenes", {"scenes": ["Assets/_Game/Scenes/Battle.unity"]}, None),
            ("wrong-apk-sha", {"apkSha256": "f" * 64}, None),
            ("wrong-apk-size", {"apkSizeBytes": 1}, None),
        ):
            with self.subTest(case=label):
                bad_runner, _ = self.make_unity_runner(receipt_overrides=overrides, receipt_raw=raw)
                with self.assertRaises(ValueError):
                    self.run_build(runner=bad_runner)
                self.assertEqual(prev_receipt, (previous / "veilward-android-build.json").read_bytes())

    def test_apk_audit_enforces_abi_manifest_gles_landscape_and_signature(self):
        previous = self.run_build()
        prev_bytes = (previous / "veilward-0.1.0-vc1.apk").read_bytes()

        # Extra ABI inside APK ZIP
        runner, _ = self.make_unity_runner(apk_abis=("arm64-v8a", "armeabi-v7a"))
        with self.assertRaisesRegex(ValueError, "native ABIs mismatch"):
            self.run_build(runner=runner)

        # Missing libil2cpp.so / libunity.so
        runner, _ = self.make_unity_runner(apk_include_libs=False)
        with self.assertRaisesRegex(ValueError, "native ABIs mismatch"):
            self.run_build(runner=runner)

        # Corrupt ZIP
        runner, _ = self.make_unity_runner(apk_corrupt=True)
        with self.assertRaisesRegex(ValueError, "not a valid ZIP"):
            self.run_build(runner=runner)

        # Legacy aapt2 sdkVersion label is also supported.
        self.write_sdk_tools(
            badging_override=self.badging_template.format(vc="1", vn="0.1.0").replace(
                "minSdkVersion:'29'", "sdkVersion:'29'"
            )
        )
        legacy_output = self.run_build()
        self.assertTrue((legacy_output / "apk-audit.json").is_file())
        prev_bytes = (legacy_output / "veilward-0.1.0-vc1.apk").read_bytes()

        # P3 negative controls: missing/wrong GLES baseline and missing landscape / present portrait
        for label, badging_mod, pattern in (
            (
                "missing-gles",
                self.badging_template.format(vc="1", vn="0.1.0").replace("  uses-gl-es: '0x30000'\n", ""),
                "uses-gl-es mismatch",
            ),
            (
                "wrong-gles-2.0",
                self.badging_template.format(vc="1", vn="0.1.0").replace("0x30000", "0x20000"),
                "uses-gl-es mismatch",
            ),
            (
                "missing-landscape",
                self.badging_template.format(vc="1", vn="0.1.0").replace(
                    "  uses-feature: name='android.hardware.screen.landscape'\n", ""
                ),
                "landscape orientation feature mismatch",
            ),
            (
                "portrait-declared",
                self.badging_template.format(vc="1", vn="0.1.0")
                + "  uses-feature: name='android.hardware.screen.portrait'\n",
                "landscape orientation feature mismatch",
            ),
            (
                "wrong-package",
                self.badging_template.format(vc="1", vn="0.1.0").replace(
                    "com.veilward.spiritdefense", "com.UnityTechnologies.template"
                ),
                "package/version mismatch",
            ),
        ):
            with self.subTest(case=label):
                self.write_sdk_tools(badging_override=badging_mod)
                with self.assertRaisesRegex(ValueError, pattern):
                    self.run_build()
                self.assertEqual(prev_bytes, (legacy_output / "veilward-0.1.0-vc1.apk").read_bytes())

        # Failed apksigner verify
        self.write_sdk_tools(apksigner_exit=1)
        with self.assertRaisesRegex(ValueError, "apksigner verify failed"):
            self.run_build()
        self.assertEqual(prev_bytes, (legacy_output / "veilward-0.1.0-vc1.apk").read_bytes())

        # AND2-02: userLandscape (screenOrientation=11) is accepted even when aapt2 does not imply hardware.screen.landscape.
        self.write_sdk_tools(
            badging_override=self.badging_template.format(vc="1", vn="0.1.0").replace(
                "  uses-feature: name='android.hardware.screen.landscape'\n", ""
            ),
            xmltree_override=self.xmltree_template.replace("screenOrientation(0x0101001e)=6", "screenOrientation(0x0101001e)=11"),
        )
        user_landscape_output = self.run_build()
        audit_ul = json.loads((user_landscape_output / "apk-audit.json").read_text(encoding="utf-8"))
        self.assertEqual(11, audit_ul["screenOrientation"])
        prev_bytes = (user_landscape_output / "veilward-0.1.0-vc1.apk").read_bytes()

        # AND2-02 negative controls: single-landscape lock (0), portrait (1), unspecified/sensor (4), or missing MUST FAIL.
        for label, xml_override in (
            ("single-landscape-0", self.xmltree_template.replace("screenOrientation(0x0101001e)=6", "screenOrientation(0x0101001e)=0")),
            ("portrait-1", self.xmltree_template.replace("screenOrientation(0x0101001e)=6", "screenOrientation(0x0101001e)=1")),
            ("full-sensor-4", self.xmltree_template.replace("screenOrientation(0x0101001e)=6", "screenOrientation(0x0101001e)=4")),
            ("missing-orientation", "          E: activity (line=73)\n"),
        ):
            with self.subTest(case=label):
                self.write_sdk_tools(xmltree_override=xml_override)
                with self.assertRaisesRegex(ValueError, "screenOrientation mismatch"):
                    self.run_build()
                self.assertEqual(prev_bytes, (user_landscape_output / "veilward-0.1.0-vc1.apk").read_bytes())

    def test_tracked_drift_distinguishes_unity_serialization_from_semantic_changes(self):
        previous = self.run_build()
        prev_bytes = (previous / "veilward-0.1.0-vc1.apk").read_bytes()

        # 1. Unexpected non-allowlisted tracked file ALWAYS fails without auto-reset.
        def mutate_unexpected(_cmd, _kwargs):
            (self.root / "Assets/scene.meta").write_text("mutated by unity\n", encoding="utf-8")

        drift_runner, _ = self.make_unity_runner(extra_hook=mutate_unexpected)
        with self.assertRaisesRegex(ValueError, "changed tracked project files"):
            self.run_build(runner=drift_runner, tracked_drift_policy="report-derived")
        self.assertEqual("mutated by unity\n", (self.root / "Assets/scene.meta").read_text(encoding="utf-8"))
        self.assertEqual(prev_bytes, (previous / "veilward-0.1.0-vc1.apk").read_bytes())
        android.git(self.root, "checkout", "--", "Assets/scene.meta")

        # 2. Benign serialization-only mutation of all 5 Unity derived files:
        #    - fails in strict 'fail' policy without auto-reset;
        #    - passes with explicit disclosure in 'report-derived' policy without auto-reset.
        def mutate_benign_five(_cmd, _kwargs):
            (self.root / "ProjectSettings/ProjectSettings.asset").write_text(
                PROJECT_SETTINGS_FIXTURE.replace(
                    "  m_BuildTargetBatching: []",
                    "  m_BuildTargetBatching:\n  - m_BuildTarget: Android\n    m_StaticBatching: 1\n    m_DynamicBatching: 0",
                ),
                encoding="utf-8",
            )
            (self.root / "ProjectSettings/UnityConnectSettings.asset").write_text(
                UNITY_CONNECT_FIXTURE.replace("  m_Enabled: 0\n", "  m_Enabled: 1\n", 1),
                encoding="utf-8",
            )
            (self.root / "Assets/Settings/Mobile_RPAsset.asset").write_text(
                MOBILE_RP_FIXTURE.replace("  k_AssetVersion: 12", "  k_AssetVersion: 13")
                .replace("  m_ReflectionProbeBoxProjection: 1", "  m_ReflectionProbeBoxProjection: 1\n  m_ReflectionProbeAtlas: 1")
                .replace("  m_ColorGradingLutSize: 32", "  m_ColorGradingLutSize: 32\n  m_AllowPostProcessAlphaOutput: 0")
                .replace("  m_UseLegacyLightmaps: 0\n", "")
                .replace("  m_PrefilteringModeAdditionalLight: 4", "  m_PrefilteringModeAdditionalLight: 3")
                .replace(
                    "  m_PrefilterUseLegacyLightmaps: 0",
                    "  m_PrefilterUseLegacyLightmaps: 0\n  m_PrefilterReflectionProbeAtlas: 1",
                ),
                encoding="utf-8",
            )
            (self.root / "Assets/Settings/DefaultVolumeProfile.asset").write_text(
                VOLUME_PROFILE_FIXTURE.replace(
                    "    m_Value: 1",
                    "    m_Value: 1\n  worldOffset:\n    m_OverrideState: 1\n    m_Value: {x: 0, y: 0, z: 0}",
                )
                .replace(
                    "    m_Value: 0",
                    "    m_Value: 0\n  filter:\n    m_OverrideState: 1\n    m_Value: 0",
                )
                .replace("  - {fileID: -7750755424749557576}\n", "")
                .replace("  - {fileID: -5139089513906902183}\n", ""),
                encoding="utf-8",
            )
            (self.root / "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset").write_text(
                URP_GLOBAL_FIXTURE.replace(
                    "      m_List: []",
                    "      m_List:\n      - rid: 6852985685364965378\n      - rid: 4609416728803541008",
                ),
                encoding="utf-8",
            )

        benign_runner, _ = self.make_unity_runner(extra_hook=mutate_benign_five)
        with self.assertRaisesRegex(ValueError, "changed tracked project files"):
            self.run_build(runner=benign_runner, tracked_drift_policy="fail")
        self.assertIn("k_AssetVersion: 13", (self.root / "Assets/Settings/Mobile_RPAsset.asset").read_text(encoding="utf-8"))
        self.assertEqual(prev_bytes, (previous / "veilward-0.1.0-vc1.apk").read_bytes())

        android.git(self.root, "checkout", "--", "Assets", "ProjectSettings")
        output = self.run_build(runner=benign_runner, tracked_drift_policy="report-derived")
        report = json.loads((output / "tracked-drift.json").read_text(encoding="utf-8"))
        self.assertEqual(sorted(android.KNOWN_UNITY_DERIVED_DRIFT_FILES), report["knownDerivedFiles"])
        self.assertEqual({}, report["semanticDriftFiles"])
        self.assertEqual([], report["unexpectedTrackedFiles"])
        self.assertFalse(report["autoResetPerformed"])
        self.assertIn(b"k_AssetVersion: 13", (output / "tracked-drift.patch").read_bytes())
        prev_bytes = (output / "veilward-0.1.0-vc1.apk").read_bytes()

        # 3. Negative controls: semantic changes inside allowlisted PlayerSettings & URP files MUST FAIL.
        semantic_cases = [
            (
                "player-settings-minsdk",
                "ProjectSettings/ProjectSettings.asset",
                PROJECT_SETTINGS_FIXTURE.replace("AndroidMinSdkVersion: 29", "AndroidMinSdkVersion: 25"),
            ),
            (
                "player-settings-graphics-api",
                "ProjectSettings/ProjectSettings.asset",
                PROJECT_SETTINGS_FIXTURE.replace("m_APIs: 0b000000", "m_APIs: 15000000"),
            ),
            (
                "player-settings-ios-drift",
                "ProjectSettings/ProjectSettings.asset",
                PROJECT_SETTINGS_FIXTURE.replace("iOSTargetOSVersionString: 17.0", "iOSTargetOSVersionString: 16.0"),
            ),
            (
                "unity-connect-analytics-enabled",
                "ProjectSettings/UnityConnectSettings.asset",
                UNITY_CONNECT_FIXTURE.replace("    m_Enabled: 0", "    m_Enabled: 1"),
            ),
            (
                "mobile-rp-render-scale",
                "Assets/Settings/Mobile_RPAsset.asset",
                MOBILE_RP_FIXTURE.replace("m_RenderScale: 1", "m_RenderScale: 0.5"),
            ),
            (
                "mobile-rp-shadow-distance",
                "Assets/Settings/Mobile_RPAsset.asset",
                MOBILE_RP_FIXTURE.replace("m_ShadowDistance: 50", "m_ShadowDistance: 10"),
            ),
            (
                "volume-profile-override-value",
                "Assets/Settings/DefaultVolumeProfile.asset",
                VOLUME_PROFILE_FIXTURE.replace("    m_Value: 1", "    m_Value: 0.25"),
            ),
            (
                "urp-global-unknown-rid",
                "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset",
                URP_GLOBAL_FIXTURE.replace("      m_List: []", "      m_List:\n      - rid: 9999999999"),
            ),
            (
                "urp-global-rendering-layers",
                "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset",
                URP_GLOBAL_FIXTURE.replace("  - Default", "  - CustomLayer"),
            ),
        ]
        for label, rel_path, mutated_text in semantic_cases:
            with self.subTest(semantic_case=label):
                android.git(self.root, "checkout", "--", "Assets", "ProjectSettings")

                def mutate_semantic(_cmd, _kwargs, path=rel_path, text=mutated_text):
                    (self.root / path).write_text(text, encoding="utf-8")

                sem_runner, _ = self.make_unity_runner(extra_hook=mutate_semantic)
                with self.assertRaisesRegex(ValueError, "unexpected semantic drift"):
                    self.run_build(runner=sem_runner, tracked_drift_policy="report-derived")
                # Must NOT auto-reset user files and MUST preserve previous successful APK!
                self.assertEqual(mutated_text, (self.root / rel_path).read_text(encoding="utf-8"))
                drift = json.loads((self.root / "Builds/Android/last-tracked-drift.json").read_text(encoding="utf-8"))
                self.assertIn(rel_path, drift["semanticDriftFiles"])
                self.assertFalse(drift["autoResetPerformed"])
                self.assertEqual(prev_bytes, (output / "veilward-0.1.0-vc1.apk").read_bytes())

    def test_symlink_build_dir_and_concurrent_lock_rejected(self):
        external = self.base_tmp / "outside"
        external.mkdir()
        (self.root / "Builds").symlink_to(external, target_is_directory=True)
        with self.assertRaisesRegex(ValueError, "symlink"):
            self.run_build()
        self.assertEqual([], list(external.iterdir()))

        (self.root / "Builds").unlink()
        (self.root / "Builds/Android/.export-lock").mkdir(parents=True)
        with self.assertRaises(FileExistsError):
            self.run_build()


if __name__ == "__main__":
    unittest.main()
