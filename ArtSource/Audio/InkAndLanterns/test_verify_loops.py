#!/usr/bin/env python3
"""Regression tests for read-only verify_loops.py (--check-repro, MIDI/WAV tamper preservation, missing tools)."""
from __future__ import annotations

import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest


SRC_DIR = Path(__file__).resolve().parent
ROOT = SRC_DIR.parents[2]
VERIFY = SRC_DIR / "verify_loops.py"
WAV_DIR = ROOT / "Assets/_Game/Audio/Music"
MIDI_DIR = SRC_DIR / "midi"
PREVIEW_DIR = ROOT / "Docs/review/AUDIO.REWORK.1b/audio"


class VerifyLoopsRegressionTests(unittest.TestCase):
    def _run_verifier(self, extra_args: list[str], env: dict[str, str] | None = None) -> tuple[int, dict]:
        proc = subprocess.run(
            [sys.executable, str(VERIFY), *extra_args],
            capture_output=True,
            text=True,
            check=False,
            env=env,
        )
        self.assertTrue(proc.stdout.strip(), f"Expected JSON stdout, stderr={proc.stderr!r}")
        return proc.returncode, json.loads(proc.stdout)

    def test_tampered_midi_fails_without_overwriting_and_preserves_checkout(self) -> None:
        if shutil.which("clang++") is None:
            self.skipTest("clang++ required for --check-repro test")

        with tempfile.TemporaryDirectory(prefix="veilward_loop_midi_tamper_") as tmp:
            tmp_midi = Path(tmp) / "midi"
            tmp_midi.mkdir()
            for name in ("MenuLoop.mid", "CombatLoop.mid"):
                shutil.copy2(MIDI_DIR / name, tmp_midi / name)

            tampered = tmp_midi / "MenuLoop.mid"
            original_bytes = tampered.read_bytes()
            modified_bytes = original_bytes[:-1] + bytes([original_bytes[-1] ^ 0x5A])
            tampered.write_bytes(modified_bytes)
            mtime_before = tampered.stat().st_mtime_ns

            rc, payload = self._run_verifier([
                "--check-repro",
                "--midi-dir", str(tmp_midi),
            ])
            self.assertNotEqual(rc, 0)
            self.assertEqual(payload["status"], "FAIL")
            self.assertTrue(any("MIDI reproducibility mismatch" in err for err in payload["errors"]))
            self.assertEqual(tampered.read_bytes(), modified_bytes)
            self.assertEqual(tampered.stat().st_mtime_ns, mtime_before)

    def test_clean_check_repro_passes_and_is_read_only(self) -> None:
        if shutil.which("clang++") is None:
            self.skipTest("clang++ required for --check-repro test")

        tracked = [
            WAV_DIR / "MenuMusic.wav",
            WAV_DIR / "BattleMusic.wav",
            MIDI_DIR / "MenuLoop.mid",
            MIDI_DIR / "CombatLoop.mid",
        ]
        before = {p: (p.stat().st_mtime_ns, p.stat().st_size) for p in tracked}
        rc, payload = self._run_verifier(["--check-repro"])
        self.assertEqual(rc, 0, f"Unexpected failure: {payload}")
        self.assertEqual(payload["status"], "PASS")
        self.assertTrue(payload["reproducibility"]["read_only_temp_repro"])
        for p in tracked:
            self.assertEqual((p.stat().st_mtime_ns, p.stat().st_size), before[p], f"Modified {p}")

    def test_plain_verify_handles_missing_clang_and_sw_vers(self) -> None:
        ffmpeg = shutil.which("ffmpeg")
        ffprobe = shutil.which("ffprobe")
        if not ffmpeg or not ffprobe:
            self.skipTest("ffmpeg/ffprobe required")

        with tempfile.TemporaryDirectory(prefix="veilward_loop_minpath_") as tmp:
            bin_dir = Path(tmp) / "bin"
            bin_dir.mkdir()
            (bin_dir / "ffmpeg").symlink_to(ffmpeg)
            (bin_dir / "ffprobe").symlink_to(ffprobe)
            env = {k: v for k, v in os.environ.items() if k != "PATH"}
            env["PATH"] = str(bin_dir)

            rc, payload = self._run_verifier([], env=env)
            self.assertEqual(rc, 0, f"Plain verify failed without clang++/sw_vers: {payload}")
            self.assertEqual(payload["status"], "PASS")
            self.assertEqual(payload["tools"]["clang++"], "not installed")

    def test_check_repro_without_clang_returns_structured_fail(self) -> None:
        ffmpeg = shutil.which("ffmpeg")
        ffprobe = shutil.which("ffprobe")
        if not ffmpeg or not ffprobe:
            self.skipTest("ffmpeg/ffprobe required")

        with tempfile.TemporaryDirectory(prefix="veilward_loop_noclang_") as tmp:
            bin_dir = Path(tmp) / "bin"
            bin_dir.mkdir()
            (bin_dir / "ffmpeg").symlink_to(ffmpeg)
            (bin_dir / "ffprobe").symlink_to(ffprobe)
            env = {k: v for k, v in os.environ.items() if k != "PATH"}
            env["PATH"] = str(bin_dir)

            rc, payload = self._run_verifier(["--check-repro"], env=env)
            self.assertNotEqual(rc, 0)
            self.assertEqual(payload["status"], "FAIL")
            self.assertEqual(payload["reproducibility"]["prerequisite_missing"], "clang++")


if __name__ == "__main__":
    unittest.main()
