#!/usr/bin/env python3
"""Overlay instrumentation on the current checkout for the isolated Android APK."""
import importlib.util
import subprocess
import sys
from pathlib import Path

ROOT = Path(subprocess.check_output(["git", "rev-parse", "--show-toplevel"], text=True).strip())
CONTROLLER = ROOT / "Assets/_Game/Scripts/Presentation/BattleSceneController.cs"
EDITOR = ROOT / "Assets/_Game/Scripts/Editor/AndroidBuild.cs"
SOURCE = CONTROLLER.with_name("AndroidBattleProbe.cs")


def replace_once(text, old, new):
    if text.count(old) != 1:
        raise RuntimeError(f"Expected one occurrence of {old!r}")
    return text.replace(old, new)


def instrument(text):
    first = text.index("        private void Update() => AdvanceFrame(Time.deltaTime);")
    end = text.index("        public void FreezePresentationClock()", first)
    prefix, body, suffix = text[:first], text[first:end], text[end:]
    body = replace_once(body, "        private void Update() => AdvanceFrame(Time.deltaTime);",
        """        private void Update()
        {
            var probe = AndroidBattleProbe.StartClock();
            AdvanceFrame(Time.deltaTime);
            AndroidBattleProbe.RecordUpdate(probe);
        }""")
    body = replace_once(body, "                _simulation.Step();\n                ProcessAttackEvents();\n                if (checkpointController != null) checkpointController.ObservePhaseTransition();",
        """                var stepProbe = AndroidBattleProbe.StartClock();
                _simulation.Step();
                AndroidBattleProbe.RecordStep(stepProbe);
                AndroidBattleProbe.ObserveTick(_simulation);
                var eventsProbe = AndroidBattleProbe.StartClock();
                ProcessAttackEvents();
                AndroidBattleProbe.RecordEvents(eventsProbe);
                var checkpointProbe = AndroidBattleProbe.StartClock();
                if (checkpointController != null) checkpointController.ObservePhaseTransition();
                AndroidBattleProbe.RecordCheckpoint(checkpointProbe);""")
    body = replace_once(body, "            Presentation.Advance(activeDelta);",
        "            var probe = AndroidBattleProbe.StartClock();\n            Presentation.Advance(activeDelta);")
    body = replace_once(body, "            if (spawnPortal != null) spawnPortal.Advance(activeDelta);",
        "            if (spawnPortal != null) spawnPortal.Advance(activeDelta);\n            AndroidBattleProbe.RecordEffects(probe);")
    body = replace_once(body, "            // UI callbacks", "            var probe = AndroidBattleProbe.StartClock();\n            // UI callbacks")
    body = replace_once(body, "            SynchronizeViews();",
        "            var syncProbe = AndroidBattleProbe.StartClock();\n            SynchronizeViews();\n            AndroidBattleProbe.RecordSync(syncProbe);")
    body = replace_once(body, "            SyncMusicState();", "            SyncMusicState();\n            AndroidBattleProbe.RecordLate(probe);")
    return prefix + body + suffix


def build_overlay(text):
    before = "            var oldAndroidBuildSystem = EditorUserBuildSettings.androidBuildSystem;"
    text = replace_once(text, before, before + "\n            var oldTiming = PlayerSettings.enableFrameTimingStats;")
    text = replace_once(text, "                PlayerSettings.SetApplicationIdentifier(target, ExpectedApplicationId);",
        """                PlayerSettings.SetApplicationIdentifier(target, ExpectedApplicationId + ".and3perf");
                PlayerSettings.enableFrameTimingStats = true;""")
    text = replace_once(text, "                    applicationId = ExpectedApplicationId,",
        '                    applicationId = ExpectedApplicationId + ".and3perf",')
    text = replace_once(text, '                    profile = "production",', '                    profile = "android3-instrumented-production-v3",')
    text = replace_once(text, '                    purpose = "ANDROID.1 local APK build"', '                    purpose = "ANDROID.3 isolated device measurements"')
    return replace_once(text, "                EditorUserBuildSettings.androidBuildSystem = oldAndroidBuildSystem;",
        "                PlayerSettings.enableFrameTimingStats = oldTiming;\n                EditorUserBuildSettings.androidBuildSystem = oldAndroidBuildSystem;")


def restore_unity_serialization():
    # Используем тот же список файлов и семантический аудит, что и штатный Android export.
    sys.dont_write_bytecode = True
    spec = importlib.util.spec_from_file_location("veilward_android_export", ROOT / "Scripts/export-android.py")
    exporter = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(exporter)
    changes = []
    for path in sorted(exporter.KNOWN_UNITY_DERIVED_DRIFT_FILES):
        original = subprocess.check_output(["git", "show", f"HEAD:{path}"], cwd=ROOT)
        current = (ROOT / path).read_bytes()
        if original == current:
            continue
        error = exporter.validate_derived_serialization_drift(path, original, current)
        if error is not None:
            raise RuntimeError(f"Unrecognized change in {path}: {error}")
        changes.append((path, original))
    for path, original in changes:
        (ROOT / path).write_bytes(original)
        print(f"Restored Unity serialization drift: {path}")


if __name__ == "__main__":
    if len(sys.argv) != 2 or sys.argv[1] not in ("apply", "restore"):
        raise SystemExit("usage: instrument.py apply|restore")
    backup = ROOT / "Builds/Android/ANDROID.3-post-141/probe-source-backup"
    if sys.argv[1] == "apply":
        status = subprocess.check_output(
            ["git", "status", "--porcelain", "--untracked-files=all", "--", "Assets", "Packages", "ProjectSettings"],
            cwd=ROOT, text=True,
        )
        if status or SOURCE.exists() or SOURCE.with_suffix(".cs.meta").exists():
            raise RuntimeError("The Unity project must be clean before applying the probe.")
        controller, editor = CONTROLLER.read_text(), EDITOR.read_text()
        instrumented, builder = instrument(controller), build_overlay(editor)
        backup.mkdir(parents=True, exist_ok=False)
        (backup / CONTROLLER.name).write_text(controller)
        (backup / EDITOR.name).write_text(editor)
        CONTROLLER.write_text(instrumented)
        EDITOR.write_text(builder)
        SOURCE.write_bytes(Path(__file__).with_name("Probe.cs").read_bytes())
    else:
        for source in (CONTROLLER, EDITOR):
            copy = backup / source.name
            source.write_bytes(copy.read_bytes())
            copy.unlink()
        SOURCE.unlink()
        SOURCE.with_suffix(".cs.meta").unlink(missing_ok=True)
        backup.rmdir()
        restore_unity_serialization()
