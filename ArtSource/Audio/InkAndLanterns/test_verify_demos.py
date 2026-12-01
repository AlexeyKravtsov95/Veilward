#!/usr/bin/env python3
"""Regression tests for read-only verify_demos.py (--check-repro) and tool portability."""
from __future__ import annotations

import hashlib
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
VERIFY_SCRIPT = SRC_DIR / "verify_demos.py"
CHECKOUT_MIDI_DIR = SRC_DIR / "midi"
CHECKOUT_AUDIO_DIR = ROOT / "Docs/review/AUDIO.REWORK.1a/audio"


def file_snapshot(path: Path) -> tuple[str, int]:
    data = path.read_bytes()
    return hashlib.sha256(data).hexdigest(), path.stat().st_mtime_ns


def make_restricted_bin_dir(tmp_dir: Path) -> Path:
    """Create a PATH directory exposing only ffmpeg and ffprobe (no clang++, no sw_vers)."""
    bin_dir = tmp_dir / "restricted_bin"
    bin_dir.mkdir(parents=True, exist_ok=True)
    for tool in ("ffmpeg", "ffprobe"):
        resolved = shutil.which(tool)
        if resolved is None:
            raise RuntimeError(f"Test environment missing required tool: {tool}")
        (bin_dir / tool).symlink_to(resolved)
    return bin_dir


class VerifyDemosRegressionTests(unittest.TestCase):
    def _checkout_targets(self) -> list[Path]:
        return [
            CHECKOUT_MIDI_DIR / "MenuDemo.mid",
            CHECKOUT_MIDI_DIR / "CombatDemo.mid",
            CHECKOUT_AUDIO_DIR / "MenuDemo.wav",
            CHECKOUT_AUDIO_DIR / "CombatDemo.wav",
            CHECKOUT_AUDIO_DIR / "MenuDemo.m4a",
            CHECKOUT_AUDIO_DIR / "CombatDemo.m4a",
            CHECKOUT_AUDIO_DIR / "MenuToCombatPreview.m4a",
        ]

    def test_check_repro_preserves_modified_midi_and_fails_on_mismatch(self) -> None:
        if shutil.which("clang++") is None:
            self.skipTest("clang++ not available in this environment")

        before_checkout = {p: file_snapshot(p) for p in self._checkout_targets()}

        with tempfile.TemporaryDirectory(prefix="veilward_midi_fixture_") as tmp:
            tmp_midi = Path(tmp) / "midi"
            tmp_midi.mkdir()
            menu_dst = tmp_midi / "MenuDemo.mid"
            combat_dst = tmp_midi / "CombatDemo.mid"

            # Copy MIDI files and alter one payload byte in MenuDemo.mid (simulating a DAW edit)
            orig_menu = (CHECKOUT_MIDI_DIR / "MenuDemo.mid").read_bytes()
            altered_menu = orig_menu[:-1] + bytes([orig_menu[-1] ^ 0x01])
            menu_dst.write_bytes(altered_menu)
            shutil.copy2(CHECKOUT_MIDI_DIR / "CombatDemo.mid", combat_dst)

            # Set a distinct historical mtime on the modified fixture MIDI
            fixed_ns = 1_700_000_000_123_456_000
            os.utime(menu_dst, ns=(fixed_ns, fixed_ns))
            before_fixture = file_snapshot(menu_dst)

            proc = subprocess.run(
                [
                    sys.executable,
                    str(VERIFY_SCRIPT),
                    "--check-repro",
                    "--midi-dir",
                    str(tmp_midi),
                ],
                capture_output=True,
                text=True,
                check=False,
            )

            self.assertNotEqual(proc.returncode, 0, f"Expected FAIL on modified MIDI; stdout={proc.stdout}")
            self.assertEqual(proc.stderr.strip(), "", f"Unexpected stderr: {proc.stderr}")

            payload = json.loads(proc.stdout)
            self.assertEqual(payload["status"], "FAIL")
            repro = payload["reproducibility"]
            self.assertFalse(repro["ok"])
            self.assertTrue(repro["read_only_temp_repro"])
            self.assertFalse(repro["midi_exact_matches"]["MenuDemo.mid"])
            self.assertTrue(repro["midi_exact_matches"]["CombatDemo.mid"])
            self.assertTrue(all(repro["wav_exact_matches"].values()))
            self.assertTrue(
                any("MIDI reproducibility mismatch" in err and "MenuDemo.mid" in err for err in payload["errors"]),
                f"Expected explicit MIDI mismatch error, got: {payload['errors']}",
            )

            # Modified fixture MIDI must preserve exact bytes AND exact mtime
            after_fixture = file_snapshot(menu_dst)
            self.assertEqual(after_fixture, before_fixture, "Modified fixture MIDI bytes or mtime were altered!")

        # Real checkout MIDI and audio files must preserve exact bytes AND exact mtime
        after_checkout = {p: file_snapshot(p) for p in self._checkout_targets()}
        self.assertEqual(after_checkout, before_checkout, "Checkout files were modified during --check-repro!")

    def test_check_repro_clean_preserves_checkout_mtime_and_bytes(self) -> None:
        if shutil.which("clang++") is None:
            self.skipTest("clang++ not available in this environment")

        before_checkout = {p: file_snapshot(p) for p in self._checkout_targets()}

        proc = subprocess.run(
            [sys.executable, str(VERIFY_SCRIPT), "--check-repro"],
            capture_output=True,
            text=True,
            check=False,
        )

        self.assertEqual(proc.returncode, 0, f"stdout={proc.stdout}\nstderr={proc.stderr}")
        self.assertEqual(proc.stderr.strip(), "")
        payload = json.loads(proc.stdout)
        self.assertEqual(payload["status"], "PASS")
        repro = payload["reproducibility"]
        self.assertTrue(repro["ok"])
        self.assertTrue(repro["read_only_temp_repro"])
        self.assertTrue(all(repro["wav_exact_matches"].values()))
        self.assertTrue(all(repro["midi_exact_matches"].values()))

        after_checkout = {p: file_snapshot(p) for p in self._checkout_targets()}
        self.assertEqual(after_checkout, before_checkout, "Clean --check-repro modified checkout files or mtimes!")

    def test_plain_verify_succeeds_without_clang_or_sw_vers(self) -> None:
        with tempfile.TemporaryDirectory(prefix="veilward_no_clang_") as tmp:
            bin_dir = make_restricted_bin_dir(Path(tmp))
            env = dict(os.environ)
            env["PATH"] = str(bin_dir)

            proc = subprocess.run(
                [sys.executable, str(VERIFY_SCRIPT)],
                capture_output=True,
                text=True,
                env=env,
                check=False,
            )

            self.assertEqual(proc.returncode, 0, f"stdout={proc.stdout}\nstderr={proc.stderr}")
            self.assertEqual(proc.stderr.strip(), "", f"Unexpected stderr/traceback: {proc.stderr}")
            payload = json.loads(proc.stdout)
            self.assertEqual(payload["status"], "PASS")
            self.assertEqual(payload["tools"]["clang++"], "not installed")
            self.assertTrue(payload["tools"]["os"], "OS metadata should be populated via platform fallback")

    def test_check_repro_without_clang_fails_cleanly_without_traceback(self) -> None:
        before_checkout = {p: file_snapshot(p) for p in self._checkout_targets()}

        with tempfile.TemporaryDirectory(prefix="veilward_no_clang_repro_") as tmp:
            bin_dir = make_restricted_bin_dir(Path(tmp))
            env = dict(os.environ)
            env["PATH"] = str(bin_dir)

            proc = subprocess.run(
                [sys.executable, str(VERIFY_SCRIPT), "--check-repro"],
                capture_output=True,
                text=True,
                env=env,
                check=False,
            )

            self.assertNotEqual(proc.returncode, 0)
            self.assertEqual(proc.stderr.strip(), "", f"Expected clean JSON failure, not stderr: {proc.stderr}")
            payload = json.loads(proc.stdout)
            self.assertEqual(payload["status"], "FAIL")
            self.assertEqual(payload["reproducibility"]["prerequisite_missing"], "clang++")
            self.assertTrue(
                any("NOT VERIFIED" in err and "clang++" in err for err in payload["errors"]),
                f"Expected prerequisite error for clang++, got: {payload['errors']}",
            )

        after_checkout = {p: file_snapshot(p) for p in self._checkout_targets()}
        self.assertEqual(after_checkout, before_checkout)


if __name__ == "__main__":
    unittest.main(verbosity=2)
