"""AND1-01…04: оркестрация и APK-аудит с fake Unity/SDK tools, без заявления реальной IL2CPP/Android сборки."""
import importlib.util
import json
import os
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
        self.write_sdk_tools()

        (self.root / ".gitignore").write_text("Builds/\nLibrary/\nTemp/\n", encoding="utf-8")
        (self.root / "Assets/Settings").mkdir(parents=True)
        (self.root / "Assets/scene.meta").write_text("unchanged GUID\n", encoding="utf-8")
        (self.root / "Assets/Settings/Mobile_RPAsset.asset").write_text("k_AssetVersion: 12\n", encoding="utf-8")
        for args in (
            ("init", "-q"),
            ("add", "."),
            ("-c", "user.name=Test", "-c", "user.email=test@example.invalid", "commit", "-qm", "fixture"),
        ):
            android.git(self.root, *args)
        self.real_run = subprocess.run

    def write_sdk_tools(self, badging_override=None, apksigner_exit=0, aapt2_exit=0):
        badging = badging_override if badging_override is not None else self.badging_template.format(vc="1", vn="0.1.0")
        write_executable(
            self.build_tools / "aapt2",
            "#!/usr/bin/env python3\n"
            "import sys\n"
            f"sys.stdout.write({badging!r})\n"
            f"raise SystemExit({aapt2_exit})\n",
        )
        write_executable(
            self.build_tools / "apksigner",
            "#!/usr/bin/env python3\n"
            "import sys\n"
            "sys.stdout.write('Verifies\\nVerified using v1 scheme (JAR signing): true\\nVerified using v2 scheme (APK Signature Scheme v2): true\\n')\n"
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
        # Missing NDK
        (self.android_player / "NDK/source.properties").unlink()
        with self.assertRaisesRegex(ValueError, "Android NDK"):
            self.run_build()
        (self.android_player / "NDK/source.properties").write_text("Pkg.Revision = 27.2.12479018\n", encoding="utf-8")

        # Missing target SDK platform 36
        (self.android_player / "SDK/platforms/android-36").rmdir()
        with self.assertRaisesRegex(ValueError, "android-36"):
            self.run_build()
        (self.android_player / "SDK/platforms/android-36").mkdir()

        # Missing OpenJDK
        (self.android_player / "OpenJDK/bin/java").unlink()
        with self.assertRaisesRegex(ValueError, "OpenJDK"):
            self.run_build()
        write_executable(self.android_player / "OpenJDK/bin/java", "#!/bin/sh\nexit 0\n")

        # Missing aapt2/apksigner
        (self.build_tools / "apksigner").unlink()
        with self.assertRaisesRegex(ValueError, "aapt2 and apksigner"):
            self.run_build()
        self.write_sdk_tools()

        # Missing AndroidPlayer completely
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

    def test_dirty_tracked_rejected_but_unrelated_untracked_is_preserved(self):
        note = self.root / "OwnerNote.txt"
        note.write_text("do not delete me\n", encoding="utf-8")
        output = self.run_build()
        self.assertTrue((output / "veilward-0.1.0-vc1.apk").is_file())
        self.assertEqual("do not delete me\n", note.read_text(encoding="utf-8"))

        (self.root / "Assets/scene.meta").write_text("dirty tracked\n", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "tracked files have uncommitted changes"):
            self.run_build()
        self.assertEqual("do not delete me\n", note.read_text(encoding="utf-8"))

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

    def test_apk_audit_rejects_bad_abi_missing_libs_corrupt_zip_bad_manifest_and_signature(self):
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

        # Wrong package in aapt2 badging
        self.write_sdk_tools(
            badging_override=self.badging_template.format(vc="1", vn="0.1.0").replace(
                "com.veilward.spiritdefense", "com.UnityTechnologies.template"
            )
        )
        with self.assertRaisesRegex(ValueError, "package/version mismatch"):
            self.run_build()

        # Failed apksigner verify
        self.write_sdk_tools(apksigner_exit=1)
        with self.assertRaisesRegex(ValueError, "apksigner verify failed"):
            self.run_build()

    def test_tracked_drift_and_new_asset_fail_without_resetting_source(self):
        previous = self.run_build()
        prev_bytes = (previous / "veilward-0.1.0-vc1.apk").read_bytes()

        # 1. Unexpected tracked drift (Assets/scene.meta) ALWAYS fails, even in report-derived mode.
        def mutate_unexpected(_cmd, _kwargs):
            (self.root / "Assets/scene.meta").write_text("mutated by unity\n", encoding="utf-8")

        drift_runner, _ = self.make_unity_runner(extra_hook=mutate_unexpected)
        with self.assertRaisesRegex(ValueError, "changed tracked project files"):
            self.run_build(runner=drift_runner, tracked_drift_policy="report-derived")
        self.assertEqual("mutated by unity\n", (self.root / "Assets/scene.meta").read_text(encoding="utf-8"))
        drift_report = json.loads((self.root / "Builds/Android/last-tracked-drift.json").read_text(encoding="utf-8"))
        self.assertEqual(["Assets/scene.meta"], drift_report["unexpectedTrackedFiles"])
        self.assertFalse(drift_report["autoResetPerformed"])
        self.assertEqual(prev_bytes, (previous / "veilward-0.1.0-vc1.apk").read_bytes())

        # Restore fixture for next sub-check
        android.git(self.root, "checkout", "--", "Assets/scene.meta")

        # 2. New untracked file inside Assets/ ALWAYS fails without deleting it.
        def create_new_asset(_cmd, _kwargs):
            (self.root / "Assets/UnwantedGenerated.txt").write_text("generated\n", encoding="utf-8")

        untracked_runner, _ = self.make_unity_runner(extra_hook=create_new_asset)
        with self.assertRaisesRegex(ValueError, "changed tracked project files"):
            self.run_build(runner=untracked_runner, tracked_drift_policy="report-derived")
        self.assertTrue((self.root / "Assets/UnwantedGenerated.txt").is_file())
        (self.root / "Assets/UnwantedGenerated.txt").unlink()

        # 3. Known derived drift in strict 'fail' mode fails without auto-reset.
        def mutate_derived(_cmd, _kwargs):
            (self.root / "Assets/Settings/Mobile_RPAsset.asset").write_text("k_AssetVersion: 13\n", encoding="utf-8")

        derived_runner, _ = self.make_unity_runner(extra_hook=mutate_derived)
        with self.assertRaisesRegex(ValueError, "changed tracked project files"):
            self.run_build(runner=derived_runner, tracked_drift_policy="fail")
        self.assertEqual("k_AssetVersion: 13\n", (self.root / "Assets/Settings/Mobile_RPAsset.asset").read_text(encoding="utf-8"))
        self.assertEqual(prev_bytes, (previous / "veilward-0.1.0-vc1.apk").read_bytes())

        # Restore fixture for report-derived check
        android.git(self.root, "checkout", "--", "Assets/Settings/Mobile_RPAsset.asset")

        # 4. Known derived drift in 'report-derived' mode discloses drift explicitly without auto-reset.
        output = self.run_build(runner=derived_runner, tracked_drift_policy="report-derived")
        self.assertEqual("k_AssetVersion: 13\n", (self.root / "Assets/Settings/Mobile_RPAsset.asset").read_text(encoding="utf-8"))
        report = json.loads((output / "tracked-drift.json").read_text(encoding="utf-8"))
        self.assertEqual(["Assets/Settings/Mobile_RPAsset.asset"], report["knownDerivedFiles"])
        self.assertEqual([], report["unexpectedTrackedFiles"])
        self.assertFalse(report["autoResetPerformed"])
        self.assertIn(b"k_AssetVersion: 13", (output / "tracked-drift.patch").read_bytes())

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
