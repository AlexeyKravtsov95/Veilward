#!/usr/bin/env python3
"""Build the #159 APK with the #142 measurement overlay in the current checkout."""
import argparse
import hashlib
import importlib.util
import json
import os
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
STAND = HERE.parent / "ANDROID.3" / "post-141"
PACKAGE = "com.veilward.spiritdefense.honor159"


def load_stand():
    sys.dont_write_bytecode = True
    spec = importlib.util.spec_from_file_location("and3_instrument", STAND / "instrument.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def overlays(stand, controller, editor):
    # #161 calls the shared battle-progress observer after consuming step events.
    old_observer = "if (checkpointController != null) checkpointController.ObservePhaseTransition();"
    new_observer = "ObserveBattleProgress();"
    anchor = "                ProcessAttackEvents();\n                "
    controller = stand.replace_once(controller, anchor + new_observer, anchor + old_observer)
    controller = stand.instrument(controller)
    controller = stand.replace_once(controller, "                " + old_observer, "                " + new_observer)
    controller = stand.replace_once(controller, "                var eventsProbe = AndroidBattleProbe.StartClock();",
        "                var eventsProbe = AndroidBattleProbe.StartClock();\n                AndroidBattleProbe.CastOnTick(_simulation);")
    editor = stand.build_overlay(editor).replace(".and3perf", ".honor159").replace(
        "android3-instrumented-production-v3", "honor159-qa-release").replace(
        "ANDROID.3 isolated device measurements", "Honor Pad X8a stress test #159")
    editor = stand.replace_once(editor, "            var oldVersion = PlayerSettings.bundleVersion;",
        "            var oldVersion = PlayerSettings.bundleVersion;\n            var oldName = PlayerSettings.productName;")
    editor = stand.replace_once(editor, "                PlayerSettings.bundleVersion = version;",
        '                PlayerSettings.bundleVersion = version;\n                PlayerSettings.productName = "Veilward QA 159";')
    editor = stand.replace_once(editor, "                PlayerSettings.bundleVersion = oldVersion;",
        "                PlayerSettings.bundleVersion = oldVersion;\n                PlayerSettings.productName = oldName;")

    original = (STAND / "Probe.cs").read_text()
    prefix = original[:original.index('        private const string Content')]
    prefix = prefix.replace("using Veilward.Domain;", "using Veilward.Application;\nusing Veilward.Domain;")
    common = original[original.index("        private static readonly double Milliseconds"):original.index("        private readonly Sample[]")]
    writer = original[original.index("        private static void WriteWindow"):original.index("        private static WaveCheckpointEnvelope Fixture")]
    sampler = original[original.index("        private static TowerCheckpoint Tower"):]
    sampler = stand.replace_once(sampler, "            _attacks += simulation.AttackEvents.Count;",
        "            _attacks += simulation.AttackEvents.Count;\n            probe._reactions += simulation.ReactionEvents.Count;")
    sampler = stand.replace_once(sampler, "            var now = Stopwatch.GetTimestamp();",
        "            if (!_automated) return;\n            var now = Stopwatch.GetTimestamp();")
    sampler = stand.replace_once(sampler, "if (_captureTiming) FrameTimingManager.CaptureFrameTimings();",
        "if (_captureTiming && !_warmup) FrameTimingManager.CaptureFrameTimings();")
    sampler = stand.replace_once(sampler, "var fresh = _captureTiming &&", "var fresh = _captureTiming && !_warmup &&")
    sampler = stand.replace_once(sampler, "_previousTick >= _begin && tick <= _end",
        "_previousTick >= _begin && _previousTick <= tick && tick <= _end")
    probe = prefix + common + (HERE / "Scenario.cs").read_text() + "\n" + writer + sampler
    return {stand.CONTROLLER: controller, stand.EDITOR: editor, stand.SOURCE: probe}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--version-code", type=int, default=315)
    args = parser.parse_args()
    stand = load_stand()
    os.chdir(stand.ROOT)
    project = ("Assets", "Packages", "ProjectSettings")
    if (stand.ROOT / "Temp/UnityLockfile").exists():
        raise SystemExit("The current Unity project already has an Editor lock.")
    if subprocess.check_output(["git", "status", "--porcelain", "--untracked-files=all", "--", *project]):
        raise SystemExit("The Unity project must be clean before applying the #159 overlay.")
    source = subprocess.check_output(["git", "rev-parse", "HEAD"], text=True).strip()
    originals = {path: path.read_bytes() for path in (stand.CONTROLLER, stand.EDITOR)}
    changed = overlays(stand, originals[stand.CONTROLLER].decode(), originals[stand.EDITOR].decode())
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    backup = output / "overlay"
    backup.mkdir()
    for path, before in originals.items():
        (backup / (path.name + ".original")).write_bytes(before)
    hashes = {}
    for path, after in changed.items():
        data = after.encode()
        (backup / path.name).write_bytes(data)
        hashes[str(path.relative_to(stand.ROOT))] = hashlib.sha256(data).hexdigest()
    (output / "overlay.sha256.json").write_text(json.dumps(hashes, indent=2) + "\n")
    try:
        for path, after in changed.items():
            path.write_text(after)
        env = dict(os.environ, VEILWARD_ANDROID_VERSION="0.1.0", VEILWARD_ANDROID_VERSION_CODE=str(args.version_code),
                   VEILWARD_ANDROID_DEVELOPMENT="0", VEILWARD_ANDROID_OUTPUT=str(output), VEILWARD_SOURCE_SHA=source)
        subprocess.run(["unity", "run", ".", "--timeout", "1200", "--log-file", str(output / "Unity.log"),
                        "--no-tail", "--", "-nographics", "-buildTarget", "Android", "-executeMethod",
                        "Veilward.Editor.AndroidBuild.Export"], check=True, env=env)
    finally:
        for path, before in originals.items():
            path.write_bytes(before)
        stand.SOURCE.unlink(missing_ok=True)
        stand.SOURCE.with_suffix(".cs.meta").unlink(missing_ok=True)
        stand.restore_unity_serialization()
    receipt = json.loads((output / "veilward-android-build.json").read_text())
    if receipt["applicationId"] != PACKAGE or receipt["sourceSHA"] != source or receipt["developmentBuild"]:
        raise ValueError("Unexpected APK receipt")
    apk = output / receipt["apkFileName"]
    with apk.open("rb") as stream:
        digest = hashlib.file_digest(stream, "sha256").hexdigest()
    if digest != receipt["apkSha256"]:
        raise ValueError("APK hash does not match the Unity receipt")
    (output / "apk.sha256").write_text(f"{digest}  {apk.name}\n")
    if subprocess.check_output(["git", "status", "--porcelain", "--untracked-files=all", "--", *project]):
        raise RuntimeError("The Unity project differs after restoring the overlay.")
    print(apk)


if __name__ == "__main__":
    main()
