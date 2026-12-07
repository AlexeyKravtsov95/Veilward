#!/usr/bin/env python3
"""Воспроизводимая локальная сборка Android APK в существующем checkout.

Не создаёт worktree/clone/full copy, переиспользует Library, проверяет source provenance
(untracked/ignored в Assets/Packages/ProjectSettings, неизменность HEAD и inventory),
различает служебную Unity serialization и semantic drift, валидирует JSON receipt и
реальную APK через Android SDK tools (aapt2/apksigner/ZIP).
"""
import argparse
import difflib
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
CONTENT_ID = "eight-wave-ability-boss-v4"
SCENARIO_PATH = "Assets/_Game/Configs/EightWaveAbilityBossV3.asset"
SCENES = [
    "Assets/_Game/Scenes/Bootstrap.unity",
    "Assets/_Game/Scenes/MainMenu.unity",
    "Assets/_Game/Scenes/Battle.unity",
]
MIN_SDK = 29
TARGET_SDK = 36
ABI = "arm64-v8a"
GRAPHICS_APIS = ["OpenGLES3"]
EXPECTED_GLES_VERSION = "0x30000"
# Android ActivityInfo: 6 = sensorLandscape, 11 = userLandscape (both allow LandscapeLeft & LandscapeRight, forbid Portrait).
ALLOWED_LANDSCAPE_SCREEN_ORIENTATIONS = (6, 11)
PROJECT_GUARDED_DIRS = ("Assets", "Packages", "ProjectSettings")

# Пять файлов, для которых Unity 6000.3.28f1 BuildPlayer выполняет известную
# служебную пересириализацию (совпадает с QA.1 revision-2 import-audit).
# Совпадение имени НЕ достаточно: каждый файл проходит строгий semantic diff validator.
KNOWN_UNITY_DERIVED_DRIFT_FILES = frozenset(
    {
        "Assets/Settings/DefaultVolumeProfile.asset",
        "Assets/Settings/Mobile_RPAsset.asset",
        "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset",
        "ProjectSettings/ProjectSettings.asset",
        "ProjectSettings/UnityConnectSettings.asset",
    }
)

_MOBILE_RP_PREFILTER_RE = re.compile(r"^  m_Prefilter(?:ingMode)?[A-Za-z0-9_]+: [0-9]+$")
_MOBILE_RP_ALLOWED_ADDED = frozenset(
    {
        "  m_ReflectionProbeAtlas: 1",
        "  m_AllowPostProcessAlphaOutput: 0",
    }
)
_MOBILE_RP_ALLOWED_DELETED = frozenset({"  m_UseLegacyLightmaps: 0"})
_VOLUME_ALLOWED_INSERT_BLOCKS = (
    ["  worldOffset:", "    m_OverrideState: 1", "    m_Value: {x: 0, y: 0, z: 0}"],
    ["  filter:", "    m_OverrideState: 1", "    m_Value: 0"],
)
_VOLUME_ALLOWED_DELETED_REFS = frozenset(
    {
        "  - {fileID: -7750755424749557576}",
        "  - {fileID: -5139089513906902183}",
    }
)
_URP_GLOBAL_RID_RE = re.compile(r"^      - rid: (-?\d+)$")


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


def is_unity_ignored_path(rel_path):
    """Пути, которые Unity сам игнорирует при импорте (dotfiles вроде .DS_Store и суффикс ~)."""
    return any(part.startswith(".") or part.endswith("~") for part in Path(rel_path).parts)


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


def snapshot_guarded_ignored(root):
    raw = git(root, "ls-files", "--others", "--ignored", "--exclude-standard", "-z", "--", *PROJECT_GUARDED_DIRS)
    return sorted(p for p in raw.decode("utf-8").split("\0") if p and not is_unity_ignored_path(p))


def validate_derived_serialization_drift(rel_path, before_bytes, after_bytes):
    """Проверяет, что изменение allowlist-файла состоит строго из известной служебной сериализации Unity.

    Возвращает None при допустимой служебной сериализации или текстовую причину отказа при semantic drift.
    """
    if rel_path not in KNOWN_UNITY_DERIVED_DRIFT_FILES:
        return "file is outside known Unity derived set"
    if before_bytes is None or after_bytes is None:
        return "file was created or deleted instead of serialized in place"
    try:
        before_text = before_bytes.decode("utf-8")
        after_text = after_bytes.decode("utf-8")
    except UnicodeDecodeError:
        return "non-UTF-8 binary mutation"

    before_lines = before_text.splitlines()
    after_lines = after_text.splitlines()
    opcodes = [op for op in difflib.SequenceMatcher(None, before_lines, after_lines).get_opcodes() if op[0] != "equal"]
    if not opcodes:
        return "whitespace/newline-only unexpected mutation"

    if rel_path == "ProjectSettings/ProjectSettings.asset":
        expected_before = ["  m_BuildTargetBatching: []"]
        expected_after = [
            "  m_BuildTargetBatching:",
            "  - m_BuildTarget: Android",
            "    m_StaticBatching: 1",
            "    m_DynamicBatching: 0",
        ]
        if len(opcodes) != 1:
            return f"expected only Android m_BuildTargetBatching hunk, got {len(opcodes)} hunks"
        tag, i1, i2, j1, j2 = opcodes[0]
        if tag != "replace" or before_lines[i1:i2] != expected_before or after_lines[j1:j2] != expected_after:
            return "semantic PlayerSettings drift outside Android m_BuildTargetBatching"
        return None

    if rel_path == "ProjectSettings/UnityConnectSettings.asset":
        if len(opcodes) != 1:
            return f"expected only top-level m_Enabled toggle, got {len(opcodes)} hunks"
        tag, i1, i2, j1, j2 = opcodes[0]
        if (
            tag != "replace"
            or before_lines[i1:i2] != ["  m_Enabled: 0"]
            or after_lines[j1:j2] != ["  m_Enabled: 1"]
            or i1 <= 0
            or i1 >= 10
            or not before_lines[i1 - 1].startswith("  serializedVersion:")
        ):
            return "semantic UnityConnectSettings drift outside top-level m_Enabled"
        return None

    if rel_path == "Assets/Settings/Mobile_RPAsset.asset":
        for tag, i1, i2, j1, j2 in opcodes:
            b_chunk = before_lines[i1:i2]
            a_chunk = after_lines[j1:j2]
            b_version = "  k_AssetVersion: 12" in b_chunk
            a_version = "  k_AssetVersion: 13" in a_chunk
            if b_version != a_version:
                return f"semantic Mobile_RPAsset version change: {b_chunk[:2]} -> {a_chunk[:2]}"
            for b_line in b_chunk:
                if (
                    b_line == "  k_AssetVersion: 12"
                    or b_line in _MOBILE_RP_ALLOWED_DELETED
                    or _MOBILE_RP_PREFILTER_RE.match(b_line)
                ):
                    continue
                return f"semantic Mobile_RPAsset removed/changed line: {b_line}"
            for a_line in a_chunk:
                if (
                    a_line == "  k_AssetVersion: 13"
                    or a_line in _MOBILE_RP_ALLOWED_ADDED
                    or _MOBILE_RP_PREFILTER_RE.match(a_line)
                ):
                    continue
                return f"semantic Mobile_RPAsset added/changed line: {a_line}"
        return None

    if rel_path == "Assets/Settings/DefaultVolumeProfile.asset":
        # Strip only newly inserted known Unity default override blocks from after_lines,
        # and only removed obsolete component fileIDs from before_lines, then require exact equality.
        filtered_after = []
        idx = 0
        while idx < len(after_lines):
            matched_block = None
            for block in _VOLUME_ALLOWED_INSERT_BLOCKS:
                if after_lines[idx : idx + len(block)] == block:
                    matched_block = block
                    break
            if matched_block is not None and matched_block[0] not in before_lines:
                idx += len(matched_block)
                continue
            filtered_after.append(after_lines[idx])
            idx += 1

        filtered_before = [
            line
            for line in before_lines
            if not (line in _VOLUME_ALLOWED_DELETED_REFS and line not in after_lines)
        ]
        if filtered_before != filtered_after:
            return "semantic DefaultVolumeProfile change outside known worldOffset/filter/obsolete refs"
        return None

    if rel_path == "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset":
        if len(opcodes) != 1:
            return f"expected only m_RuntimeSettings.m_List update, got {len(opcodes)} hunks"
        tag, i1, i2, j1, j2 = opcodes[0]
        b_chunk = before_lines[i1:i2]
        a_chunk = after_lines[j1:j2]
        if (
            tag != "replace"
            or i1 <= 0
            or before_lines[i1 - 1] != "    m_RuntimeSettings:"
            or b_chunk != ["      m_List: []"]
            or len(a_chunk) < 2
            or a_chunk[0] != "      m_List:"
        ):
            return "semantic UniversalRenderPipelineGlobalSettings drift outside m_RuntimeSettings.m_List"
        known_rids = set(re.findall(r"^\s+- rid: (-?\d+)$", before_text, re.MULTILINE))
        for line in a_chunk[1:]:
            match = _URP_GLOBAL_RID_RE.match(line)
            if not match or match.group(1) not in known_rids:
                return f"unexpected UniversalRenderPipelineGlobalSettings runtime setting entry: {line}"
        return None

    return "no semantic validator registered"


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
    gles_value = gles_match.group(1) if gles_match else None
    if gles_value is None or gles_value.lower() != EXPECTED_GLES_VERSION:
        raise ValueError(
            f"FAIL: APK uses-gl-es mismatch: expected {EXPECTED_GLES_VERSION}, got {gles_value or 'missing'}"
        )

    landscape_present = bool(
        re.search(
            r"^\s*uses-(?:implied-)?feature:\s+name='android\.hardware\.screen\.landscape'",
            badging,
            re.MULTILINE,
        )
    )
    portrait_present = bool(
        re.search(
            r"^\s*uses-(?:implied-)?feature:\s+name='android\.hardware\.screen\.portrait'",
            badging,
            re.MULTILINE,
        )
    )
    if portrait_present:
        raise ValueError(
            f"FAIL: APK landscape orientation feature mismatch: landscape={landscape_present} portrait={portrait_present}"
        )

    # 2b. aapt2 dump xmltree AndroidManifest.xml — verify dual-landscape (sensorLandscape=6 or userLandscape=11)
    xmltree_proc = subprocess.run(
        [str(toolchain["aapt2"]), "dump", "xmltree", str(apk_path), "--file", "AndroidManifest.xml"],
        capture_output=True,
        text=True,
        env=tool_env,
        check=False,
    )
    if xmltree_proc.returncode != 0:
        raise ValueError("FAIL: aapt2 dump xmltree AndroidManifest.xml failed")
    orient_match = re.search(
        r"android:screenOrientation\([^)]*\)=((?:0x)?[0-9a-fA-F]+|-?\d+)",
        xmltree_proc.stdout,
    )
    screen_orientation = int(orient_match.group(1), 0) if orient_match else None
    if screen_orientation not in ALLOWED_LANDSCAPE_SCREEN_ORIENTATIONS:
        raise ValueError(
            f"FAIL: APK screenOrientation mismatch: expected one of {ALLOWED_LANDSCAPE_SCREEN_ORIENTATIONS} "
            f"(sensorLandscape/userLandscape), got {screen_orientation}"
        )
    if screen_orientation == 6 and not landscape_present:
        raise ValueError(
            f"FAIL: APK landscape orientation feature mismatch: landscape={landscape_present} portrait={portrait_present}"
        )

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
        "usesGlEs": gles_value,
        "landscapeFeature": landscape_present,
        "portraitFeature": portrait_present,
        "screenOrientation": screen_orientation,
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

    pre_untracked = snapshot_guarded_untracked(root)
    if pre_untracked:
        raise ValueError(
            "BLOCKED: pre-existing untracked files inside Assets/Packages/ProjectSettings: "
            + ", ".join(pre_untracked[:5])
        )

    pre_ignored = snapshot_guarded_ignored(root)
    if pre_ignored:
        raise ValueError(
            "BLOCKED: build-relevant ignored files inside Assets/Packages/ProjectSettings: "
            + ", ".join(pre_ignored[:5])
        )

    source = git(root, "rev-parse", "HEAD").decode("utf-8").strip()
    base.mkdir(parents=True, exist_ok=True)
    lock = base / ".export-lock"
    lock.mkdir()

    before_tracked = snapshot_tracked(root)
    before_derived_bytes = {
        p: (root / p).read_bytes()
        for p in sorted(KNOWN_UNITY_DERIVED_DRIFT_FILES)
        if (root / p).is_file()
    }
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

            after_head = git(root, "rev-parse", "HEAD").decode("utf-8").strip()
            after_tracked = snapshot_tracked(root)
            after_guarded_untracked = snapshot_guarded_untracked(root)
            after_guarded_ignored = snapshot_guarded_ignored(root)
            staged_files = [
                p for p in git(root, "diff", "--cached", "--name-only", "-z").decode("utf-8").split("\0") if p
            ]
            tracked_dirty = git(root, "status", "--porcelain", "--untracked-files=no").strip()

            inventory_added = sorted(set(after_tracked) - set(before_tracked))
            inventory_removed = sorted(set(before_tracked) - set(after_tracked))
            drift_files = {
                p: {"beforeSHA256": before_tracked.get(p), "afterSHA256": after_tracked.get(p)}
                for p in sorted(set(before_tracked) | set(after_tracked))
                if before_tracked.get(p) != after_tracked.get(p)
            }

            unexpected_drift_files = sorted(set(drift_files) - KNOWN_UNITY_DERIVED_DRIFT_FILES)
            derived_drift_files = []
            semantic_drift_files = {}
            for rel_path in sorted(set(drift_files) & KNOWN_UNITY_DERIVED_DRIFT_FILES):
                after_path = root / rel_path
                after_bytes = after_path.read_bytes() if after_path.is_file() else None
                reason = validate_derived_serialization_drift(
                    rel_path,
                    before_derived_bytes.get(rel_path),
                    after_bytes,
                )
                if reason is None:
                    derived_drift_files.append(rel_path)
                else:
                    semantic_drift_files[rel_path] = reason

            head_changed = after_head != source
            drift_report = {
                "sourceSHA": source,
                "afterHeadSHA": after_head,
                "headChanged": head_changed,
                "policy": tracked_drift_policy,
                "autoResetPerformed": False,
                "trackedInventoryAdded": inventory_added,
                "trackedInventoryRemoved": inventory_removed,
                "stagedFiles": sorted(staged_files),
                "changedTrackedFiles": drift_files,
                "knownDerivedFiles": derived_drift_files,
                "semanticDriftFiles": semantic_drift_files,
                "unexpectedTrackedFiles": unexpected_drift_files,
                "newProjectUntrackedFiles": after_guarded_untracked,
                "newProjectIgnoredFiles": after_guarded_ignored,
            }
            drift_json_bytes = (json.dumps(drift_report, indent=2, sort_keys=True) + "\n").encode("utf-8")
            drift_patch_bytes = git(root, "diff", "--binary", "HEAD") if (drift_files or tracked_dirty) else b""

            any_change = bool(
                head_changed
                or inventory_added
                or inventory_removed
                or staged_files
                or drift_files
                or tracked_dirty
                or after_guarded_untracked
                or after_guarded_ignored
            )
            if any_change:
                atomic_publish_bytes(drift_json_bytes, base / "last-tracked-drift.json")
                atomic_publish_bytes(drift_patch_bytes, base / "last-tracked-drift.patch")

            if head_changed:
                raise ValueError(
                    f"FAIL: Git HEAD changed during Android build ({source} -> {after_head}); inspect Builds/Android/last-tracked-drift.json"
                )
            if inventory_added or inventory_removed or staged_files:
                raise ValueError(
                    "FAIL: tracked Git inventory changed during Android build; inspect Builds/Android/last-tracked-drift.json"
                )
            if after_guarded_untracked or after_guarded_ignored:
                raise ValueError(
                    "FAIL: new untracked or build-relevant ignored files created inside Assets/Packages/ProjectSettings; "
                    "inspect Builds/Android/last-tracked-drift.json"
                )
            if semantic_drift_files:
                details = "; ".join(f"{k}: {v}" for k, v in sorted(semantic_drift_files.items()))
                raise ValueError(
                    f"FAIL: unexpected semantic drift in Unity settings ({details}); "
                    "inspect Builds/Android/last-tracked-drift.json and git diff locally"
                )
            has_unexplained_dirty = bool(tracked_dirty and not drift_files)
            if unexpected_drift_files or has_unexplained_dirty or (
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
                f"TRACKED_DRIFT: {len(derived_drift_files)} verified Unity serialization-only derived file(s) modified "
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
        help="report-derived: disclose strictly verified Unity serialization-only derived drift without auto-reset; fail: fail on any tracked drift",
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
