#!/usr/bin/env python3
"""Воспроизводимая локальная сборка Android APK в существующем checkout.

Не создаёт worktree/clone/full copy, переиспользует Library, проверяет tracked drift,
валидирует JSON receipt и реальную APK через Android SDK tools (aapt2/apksigner/ZIP).
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile

UNITY_VERSION = "6000.3.28f1"
APPLICATION_ID = "com.veilward.spiritdefense"
CONTENT_ID = "eight-wave-ability-boss-v2"
SCENARIO_PATH = "Assets/_Game/Configs/EightWaveAbilityBossV2.asset"
SCENES = [
    "Assets/_Game/Scenes/Bootstrap.unity",
    "Assets/_Game/Scenes/MainMenu.unity",
    "Assets/_Game/Scenes/Battle.unity",
]
MIN_SDK = 29
TARGET_SDK = 36
ABI = "arm64-v8a"
GRAPHICS_APIS = ["OpenGLES3"]
PROJECT_GUARDED_DIRS = ("Assets", "Packages", "ProjectSettings")
# Пять известных derived-файлов, которые Unity 6000.3.28f1 BuildPlayer сериализует
# на диск при сборке (совпадают с QA.1 revision-2 import-audit). Они никогда не
# сбрасываются автоматически и всегда явно раскрываются в tracked-drift.json/.patch.
KNOWN_UNITY_DERIVED_DRIFT_FILES = frozenset(
    {
        "Assets/Settings/DefaultVolumeProfile.asset",
        "Assets/Settings/Mobile_RPAsset.asset",
        "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset",
        "ProjectSettings/ProjectSettings.asset",
        "ProjectSettings/UnityConnectSettings.asset",
    }
)


def validate_version(version, version_code):
    if not isinstance(version, str) or not re.fullmatch(r"[0-9]{1,4}\.[0-9]{1,2}\.[0-9]{1,2}", version):
        raise ValueError("version must be major.minor.patch (4/2/2 digits maximum)")
    if not isinstance(version_code, str) or not re.fullmatch(r"[1-9][0-9]{0,8}", version_code):
        raise ValueError("versionCode must be an integer in 1..999999999 without leading zeros")
    return int(version_code)


def git(root, *args):
    return subprocess.check_output(["git", "-C", str(root), *args], stderr=subprocess.PIPE)


def sha256_file(path):
    digest = hashlib.sha256()
    with Path(path).open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def snapshot_tracked(root):
    paths = git(root, "ls-files", "-z").decode("utf-8").split("\0")
    result = {}
    for rel in paths:
        if not rel:
            continue
        full = root / rel
        result[rel] = sha256_file(full) if full.is_file() else None
    return result


def snapshot_guarded_untracked(root):
    raw = git(root, "ls-files", "--others", "--exclude-standard", "-z", "--", *PROJECT_GUARDED_DIRS)
    return sorted(p for p in raw.decode("utf-8").split("\0") if p)


def atomic_publish_file(source_path, destination_path):
    """Заменяет destination_path через os.replace, не следуя symlink/hardlink цели."""
    temp_path = None
    try:
        with tempfile.NamedTemporaryFile(dir=destination_path.parent, prefix=".publish-", delete=False) as stream:
            temp_path = Path(stream.name)
            with Path(source_path).open("rb") as src:
                shutil.copyfileobj(src, stream)
        os.replace(temp_path, destination_path)
    finally:
        if temp_path is not None:
            temp_path.unlink(missing_ok=True)


def atomic_publish_bytes(payload, destination_path):
    temp_path = None
    try:
        with tempfile.NamedTemporaryFile(dir=destination_path.parent, prefix=".publish-", delete=False) as stream:
            temp_path = Path(stream.name)
            stream.write(payload)
        os.replace(temp_path, destination_path)
    finally:
        if temp_path is not None:
            temp_path.unlink(missing_ok=True)


def locate_android_toolchain(editor):
    editor = editor.resolve()
    contents = editor.parent.parent
    candidates = (
        contents / "PlaybackEngines/AndroidPlayer",
        contents.parent.parent / "PlaybackEngines/AndroidPlayer",
    )
    android_player = next((p for p in candidates if p.is_dir()), None)
    if android_player is None:
        raise ValueError("BLOCKED: Android Build Support not found in selected Editor layouts")

    openjdk = android_player / "OpenJDK"
    sdk = android_player / "SDK"
    ndk = android_player / "NDK"
    missing = []
    if not (openjdk / "bin/java").is_file():
        missing.append("OpenJDK")
    if not sdk.is_dir() or not (sdk / "platforms" / f"android-{TARGET_SDK}").is_dir():
        missing.append(f"Android SDK (android-{TARGET_SDK})")
    if not ndk.is_dir() or not (ndk / "source.properties").is_file():
        missing.append("Android NDK")
    if missing:
        raise ValueError(
            "BLOCKED: Android toolchain incomplete in selected Editor: missing " + ", ".join(missing)
        )

    build_tools_root = sdk / "build-tools"
    if not build_tools_root.is_dir():
        raise ValueError("BLOCKED: Android SDK build-tools directory is missing")

    def parse_ver(name):
        parts = [int(p) for p in re.findall(r"\d+", name)]
        return tuple(parts) if parts else (0,)

    tool_dirs = sorted(
        (p for p in build_tools_root.iterdir() if p.is_dir()),
        key=lambda p: parse_ver(p.name),
        reverse=True,
    )
    aapt2 = next((d / "aapt2" for d in tool_dirs if (d / "aapt2").is_file() and os.access(d / "aapt2", os.X_OK)), None)
    apksigner = next((d / "apksigner" for d in tool_dirs if (d / "apksigner").is_file() and os.access(d / "apksigner", os.X_OK)), None)
    if aapt2 is None or apksigner is None:
        raise ValueError("BLOCKED: aapt2 and apksigner are required in Android SDK build-tools")

    return {
        "androidPlayer": android_player,
        "openjdk": openjdk,
        "sdk": sdk,
        "ndk": ndk,
        "aapt2": aapt2,
        "apksigner": apksigner,
    }


def expected_receipt_fields(source, version, version_code, development):
    return {
        "sourceSHA": source,
        "version": version,
        "versionCode": version_code,
        "applicationId": APPLICATION_ID,
        "unityVersion": UNITY_VERSION,
        "minSdk": MIN_SDK,
        "targetSdk": TARGET_SDK,
        "abi": ABI,
        "targetArchitectures": "ARM64",
        "scriptingBackend": "IL2CPP",
        "graphicsApis": GRAPHICS_APIS,
        "scenes": SCENES,
        "contentId": CONTENT_ID,
        "scenarioPath": SCENARIO_PATH,
        "signingMode": "debug-local",
        "developmentBuild": bool(development),
        "apkFileName": f"veilward-{version}-vc{version_code}.apk",
        "profile": "production",
        "purpose": "ANDROID.1 local APK build",
    }


def inspect_apk(apk_path, toolchain, version, version_code):
    apk_path = Path(apk_path)
    if not apk_path.is_file():
        raise ValueError("FAIL: APK file is missing")

    # 1. ZIP integrity and native ABI entries
    try:
        with zipfile.ZipFile(apk_path, "r") as archive:
            bad = archive.testzip()
            if bad is not None:
                raise ValueError(f"FAIL: APK ZIP integrity error on entry {bad}")
            names = archive.namelist()
    except zipfile.BadZipFile as error:
        raise ValueError(f"FAIL: APK is not a valid ZIP archive ({error})")

    if "AndroidManifest.xml" not in names:
        raise ValueError("FAIL: APK is missing AndroidManifest.xml")

    lib_entries = [n for n in names if n.startswith("lib/") and n.endswith(".so")]
    abis = sorted({n.split("/")[1] for n in lib_entries if len(n.split("/")) >= 3})
    if abis != [ABI]:
        raise ValueError(f"FAIL: APK native ABIs mismatch: expected [{ABI}], got {abis}")

    required_libs = {f"lib/{ABI}/libil2cpp.so", f"lib/{ABI}/libunity.so"}
    missing_libs = sorted(required_libs.difference(lib_entries))
    if missing_libs:
        raise ValueError("FAIL: APK missing required native libraries: " + ", ".join(missing_libs))

    # 2. aapt2 dump badging
    tool_env = dict(os.environ)
    tool_env["JAVA_HOME"] = str(toolchain["openjdk"])
    tool_env["PATH"] = str(toolchain["openjdk"] / "bin") + os.pathsep + tool_env.get("PATH", "")

    badging_proc = subprocess.run(
        [str(toolchain["aapt2"]), "dump", "badging", str(apk_path)],
        capture_output=True,
        text=True,
        env=tool_env,
        check=False,
    )
    if badging_proc.returncode != 0:
        raise ValueError("FAIL: aapt2 dump badging failed")
    badging = badging_proc.stdout

    pkg_match = re.search(r"^package:\s+name='([^']+)'\s+versionCode='([^']+)'\s+versionName='([^']+)'", badging, re.MULTILINE)
    if not pkg_match:
        raise ValueError("FAIL: aapt2 badging missing package header")
    pkg_name, pkg_vc, pkg_vn = pkg_match.group(1), pkg_match.group(2), pkg_match.group(3)
    if pkg_name != APPLICATION_ID or pkg_vc != str(version_code) or pkg_vn != version:
        raise ValueError(
            f"FAIL: APK package/version mismatch: got name={pkg_name} versionCode={pkg_vc} versionName={pkg_vn}"
        )

    min_match = re.search(r"^(?:minSdkVersion|sdkVersion):'(\d+)'", badging, re.MULTILINE)
    target_match = re.search(r"^targetSdkVersion:'(\d+)'", badging, re.MULTILINE)
    if not min_match or int(min_match.group(1)) != MIN_SDK:
        found_min = min_match.group(1) if min_match else "missing"
        raise ValueError(f"FAIL: APK minSdk mismatch: expected {MIN_SDK}, got {found_min}")
    if not target_match or int(target_match.group(1)) != TARGET_SDK:
        found_target = target_match.group(1) if target_match else "missing"
        raise ValueError(f"FAIL: APK targetSdk mismatch: expected {TARGET_SDK}, got {found_target}")

    native_match = re.search(r"^native-code:\s*(.+)$", badging, re.MULTILINE)
    native_codes = re.findall(r"'([^']+)'", native_match.group(1)) if native_match else []
    if native_codes != [ABI]:
        raise ValueError(f"FAIL: aapt2 native-code mismatch: expected [{ABI}], got {native_codes}")

    activity_match = re.search(r"^launchable-activity:\s+name='([^']+)'", badging, re.MULTILINE)
    if not activity_match:
        raise ValueError("FAIL: APK missing launchable-activity")

    gles_match = re.search(r"^\s*uses-gl-es:\s*'([^']+)'", badging, re.MULTILINE)
    landscape_present = "android.hardware.screen.landscape" in badging

    # 3. apksigner verify
    verify_proc = subprocess.run(
        [str(toolchain["apksigner"]), "verify", "--verbose", "--print-certs", str(apk_path)],
        capture_output=True,
        text=True,
        env=tool_env,
        check=False,
    )
    if verify_proc.returncode != 0:
        raise ValueError("FAIL: apksigner verify failed")

    schemes = sorted(
        re.findall(r"Verified using (v\d+(?:\.\d+)?) scheme.*:\s*true", verify_proc.stdout)
    )
    signer_match = re.search(r"^Signer #1 certificate DN:\s*(.+)$", verify_proc.stdout, re.MULTILINE)
    return {
        "zipIntegrity": "PASS",
        "entryCount": len(names),
        "nativeAbis": abis,
        "nativeLibraries": sorted(lib_entries),
        "packageName": pkg_name,
        "versionCode": int(pkg_vc),
        "versionName": pkg_vn,
        "minSdk": int(min_match.group(1)),
        "targetSdk": int(target_match.group(1)),
        "nativeCode": native_codes,
        "launchableActivity": activity_match.group(1),
        "usesGlEs": gles_match.group(1) if gles_match else None,
        "landscapeFeature": landscape_present,
        "apksignerVerified": True,
        "apksignerSchemes": schemes,
        "signerDn": signer_match.group(1).strip() if signer_match else None,
        "apkSizeBytes": apk_path.stat().st_size,
        "apkSha256": sha256_file(apk_path),
    }


def check_no_symlink_in_chain(root, rel_parts):
    current = root
    for part in rel_parts:
        current = current / part
        if current.is_symlink():
            raise ValueError("symlink build directories or outputs are not supported")


def run_export(root, editor, version, version_code_str, development=False, tracked_drift_policy="report-derived"):
    if tracked_drift_policy not in ("report-derived", "fail"):
        raise ValueError("tracked_drift_policy must be 'report-derived' or 'fail'")
    root = Path(root).resolve()
    version_code = validate_version(version, version_code_str)

    if not editor.is_file() or not os.access(editor, os.X_OK):
        raise ValueError("Unity executable unavailable; set UNITY_EDITOR_PATH")
    toolchain = locate_android_toolchain(editor)

    if (root / "Library/Pipeline/.unity-pipeline-port").exists() or (root / "Temp/UnityLockfile").exists():
        raise ValueError("BLOCKED: close the Editor for this checkout before building Android APK")

    check_no_symlink_in_chain(root, ("Builds", "Android", f"{version}-{version_code}"))
    base = root / "Builds/Android"
    if base.exists() and base.resolve() != root / "Builds/Android":
        raise ValueError("symlink build directories are not supported")
    destination = base / f"{version}-{version_code}"

    if git(root, "status", "--porcelain", "--untracked-files=no").strip():
        raise ValueError("BLOCKED: tracked files have uncommitted changes; commit or resolve before Android build")

    source = git(root, "rev-parse", "HEAD").decode("utf-8").strip()
    base.mkdir(parents=True, exist_ok=True)
    lock = base / ".export-lock"
    lock.mkdir()

    before_tracked = snapshot_tracked(root)
    before_guarded_untracked = snapshot_guarded_untracked(root)
    try:
        with tempfile.TemporaryDirectory(prefix=".export-", dir=base) as temp:
            stage = Path(temp)
            env = dict(
                os.environ,
                VEILWARD_ANDROID_OUTPUT=str(stage),
                VEILWARD_ANDROID_VERSION=version,
                VEILWARD_ANDROID_VERSION_CODE=str(version_code),
                VEILWARD_SOURCE_SHA=source,
                VEILWARD_ANDROID_DEVELOPMENT="1" if development else "0",
            )
            log_file = stage / "Unity-export.log"
            result = subprocess.run(
                [
                    str(editor.resolve()),
                    "-batchmode",
                    "-nographics",
                    "-quit",
                    "-projectPath",
                    str(root),
                    "-buildTarget",
                    "Android",
                    "-executeMethod",
                    "Veilward.Editor.AndroidBuild.Export",
                    "-logFile",
                    str(log_file),
                ],
                env=env,
                stdout=subprocess.DEVNULL,
                stderr=subprocess.DEVNULL,
                check=False,
            )

            if log_file.exists():
                atomic_publish_file(log_file, base / "last-export.log")

            after_tracked = snapshot_tracked(root)
            after_guarded_untracked = snapshot_guarded_untracked(root)
            tracked_dirty = git(root, "status", "--porcelain", "--untracked-files=no").strip()
            drift_files = {
                p: {"beforeSHA256": before_tracked.get(p), "afterSHA256": after_tracked.get(p)}
                for p in sorted(set(before_tracked) | set(after_tracked))
                if before_tracked.get(p) != after_tracked.get(p)
            }
            new_guarded_untracked = sorted(set(after_guarded_untracked) - set(before_guarded_untracked))
            unexpected_drift_files = sorted(set(drift_files) - KNOWN_UNITY_DERIVED_DRIFT_FILES)
            derived_drift_files = sorted(set(drift_files) & KNOWN_UNITY_DERIVED_DRIFT_FILES)
            drift_report = {
                "sourceSHA": source,
                "policy": tracked_drift_policy,
                "autoResetPerformed": False,
                "changedTrackedFiles": drift_files,
                "knownDerivedFiles": derived_drift_files,
                "unexpectedTrackedFiles": unexpected_drift_files,
                "newProjectUntrackedFiles": new_guarded_untracked,
            }
            drift_json_bytes = (json.dumps(drift_report, indent=2, sort_keys=True) + "\n").encode("utf-8")
            drift_patch_bytes = git(root, "diff", "--binary", "HEAD") if (drift_files or tracked_dirty) else b""

            if drift_files or tracked_dirty or new_guarded_untracked:
                atomic_publish_bytes(drift_json_bytes, base / "last-tracked-drift.json")
                atomic_publish_bytes(drift_patch_bytes, base / "last-tracked-drift.patch")

            has_unexpected_drift = bool(unexpected_drift_files or new_guarded_untracked)
            has_unexplained_dirty = bool(tracked_dirty and not drift_files)
            if has_unexpected_drift or has_unexplained_dirty or (
                tracked_drift_policy == "fail" and (drift_files or tracked_dirty)
            ):
                raise ValueError(
                    "FAIL: Unity changed tracked project files; inspect Builds/Android/last-tracked-drift.json and git diff locally"
                )

            if result.returncode != 0:
                raise ValueError("FAIL: Unity Android build failed; inspect Builds/Android/last-export.log locally")

            receipt_path = stage / "veilward-android-build.json"
            expected = expected_receipt_fields(source, version, version_code, development)
            apk_path = stage / expected["apkFileName"]
            if not apk_path.is_file() or not receipt_path.is_file():
                raise ValueError("FAIL: Unity did not produce expected APK and JSON receipt")

            try:
                actual = json.loads(receipt_path.read_text(encoding="utf-8"))
            except (OSError, json.JSONDecodeError) as error:
                raise ValueError(f"FAIL: invalid JSON receipt ({error})")

            if not isinstance(actual, dict):
                raise ValueError("FAIL: Android build receipt must be a JSON object")

            for key, value in expected.items():
                if actual.get(key) != value:
                    raise ValueError(f"FAIL: receipt field mismatch for {key}")

            warnings = actual.get("warnings")
            if type(warnings) is not int or warnings < 0:
                raise ValueError("FAIL: receipt warnings must be a non-negative integer")

            actual_size = apk_path.stat().st_size
            actual_sha256 = sha256_file(apk_path)
            if actual_size <= 0 or actual.get("apkSizeBytes") != actual_size:
                raise ValueError("FAIL: receipt apkSizeBytes does not match APK file size")
            if actual.get("apkSha256") != actual_sha256:
                raise ValueError("FAIL: receipt apkSha256 does not match actual APK SHA256")

            audit = inspect_apk(apk_path, toolchain, version, version_code)
            if audit["apkSha256"] != actual_sha256 or audit["apkSizeBytes"] != actual_size:
                raise ValueError("FAIL: APK audit integrity mismatch")

            (stage / "apk-audit.json").write_text(json.dumps(audit, indent=2, sort_keys=True) + "\n", encoding="utf-8")
            (stage / "source-audit.json").write_text(
                json.dumps(before_tracked, indent=2, sort_keys=True) + "\n", encoding="utf-8"
            )
            (stage / "tracked-drift.json").write_bytes(drift_json_bytes)
            (stage / "tracked-drift.patch").write_bytes(drift_patch_bytes)

            previous = base / f".{version}-{version_code}.previous"
            if previous.exists():
                raise ValueError("previous Android build backup exists; inspect it locally before retry")
            if destination.exists():
                destination.rename(previous)
            try:
                stage.rename(destination)
            except OSError:
                if previous.exists():
                    previous.rename(destination)
                raise
            if previous.exists():
                shutil.rmtree(previous)

        print(
            f"BUILT: {(destination / expected['apkFileName']).relative_to(root)} "
            f"appId={APPLICATION_ID} version={version}({version_code}) "
            f"sha256={actual_sha256} sourceSHA={source}"
        )
        if derived_drift_files:
            print(
                f"TRACKED_DRIFT: {len(derived_drift_files)} known Unity derived file(s) modified "
                f"(not auto-reset; inspect {destination.relative_to(root)}/tracked-drift.json and git diff before commit): "
                + ", ".join(derived_drift_files),
                file=sys.stderr,
            )
        return destination
    finally:
        lock.rmdir()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--version", required=True, help="Explicit versionName (major.minor.patch)")
    parser.add_argument("--version-code", required=True, help="Explicit Android versionCode (1..999999999)")
    parser.add_argument("--development", action="store_true", help="Enable BuildOptions.Development")
    parser.add_argument(
        "--tracked-drift-policy",
        choices=("report-derived", "fail"),
        default="report-derived",
        help="report-derived: disclose known Unity BuildPlayer derived drift without auto-reset; fail: fail on any tracked drift",
    )
    args = parser.parse_args()

    root = Path(__file__).resolve().parent.parent
    match = re.search(r"m_EditorVersion:\s*(\S+)", (root / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8"))
    if not match:
        print("FAIL: could not determine Unity version from ProjectSettings/ProjectVersion.txt", file=sys.stderr)
        return 2
    editor = Path(
        os.environ.get(
            "UNITY_EDITOR_PATH",
            f"/Applications/Unity/Hub/Editor/{match.group(1)}/Unity.app/Contents/MacOS/Unity",
        )
    )
    try:
        run_export(
            root,
            editor,
            args.version,
            args.version_code,
            development=args.development,
            tracked_drift_policy=args.tracked_drift_policy,
        )
    except (ValueError, OSError, subprocess.SubprocessError) as error:
        print(
            str(error) if isinstance(error, ValueError) else f"FAIL: {type(error).__name__}; inspect local environment/output",
            file=sys.stderr,
        )
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
