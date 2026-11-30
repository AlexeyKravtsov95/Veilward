#!/usr/bin/env python3
"""Independent read-only technical verification for AUDIO.REWORK.1a music demos."""
from __future__ import annotations

import argparse
import hashlib
import json
import math
from pathlib import Path
import re
import struct
import subprocess
import sys
import tempfile
import wave


ROOT = Path(__file__).resolve().parents[3]
SRC_DIR = Path(__file__).resolve().parent
REVIEW_DIR = ROOT / "Docs/review/AUDIO.REWORK.1a"
AUDIO_DIR = REVIEW_DIR / "audio"
REPORTS_DIR = REVIEW_DIR / "reports"

WAV_TARGETS = ("MenuDemo.wav", "CombatDemo.wav")
M4A_TARGETS = ("MenuDemo.m4a", "CombatDemo.m4a", "MenuToCombatPreview.m4a")
SOURCE_FILES = (
    "ArtSource/Audio/InkAndLanterns/synth_engine.cpp",
    "ArtSource/Audio/InkAndLanterns/build_demos.py",
    "ArtSource/Audio/InkAndLanterns/verify_demos.py",
    "ArtSource/Audio/InkAndLanterns/scores/menu_demo.json",
    "ArtSource/Audio/InkAndLanterns/scores/combat_demo.json",
    "ArtSource/Audio/InkAndLanterns/midi/MenuDemo.mid",
    "ArtSource/Audio/InkAndLanterns/midi/CombatDemo.mid",
)


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def run_cmd(cmd: list[str]) -> subprocess.CompletedProcess[str]:
    return subprocess.run(cmd, capture_output=True, text=True, check=False)


def ffprobe_info(path: Path) -> dict:
    proc = run_cmd([
        "ffprobe", "-v", "error",
        "-show_format", "-show_streams", "-of", "json",
        str(path),
    ])
    if proc.returncode != 0:
        raise RuntimeError(f"ffprobe failed for {path}: {proc.stderr.strip()}")
    data = json.loads(proc.stdout)
    streams = [s for s in data.get("streams", []) if s.get("codec_type") == "audio"]
    if len(streams) != 1:
        raise RuntimeError(f"{path}: expected 1 audio stream, found {len(streams)}")
    st = streams[0]
    fmt = data.get("format", {})
    return {
        "codec_name": st.get("codec_name"),
        "sample_fmt": st.get("sample_fmt"),
        "sample_rate": int(st.get("sample_rate", 0)),
        "channels": int(st.get("channels", 0)),
        "channel_layout": st.get("channel_layout"),
        "duration_sec": round(float(fmt.get("duration", st.get("duration", 0.0))), 6),
        "bit_rate": int(fmt.get("bit_rate", st.get("bit_rate", 0)) or 0),
        "size_bytes": path.stat().st_size,
    }


def decode_full_check(path: Path) -> dict:
    proc = run_cmd(["ffmpeg", "-v", "error", "-i", str(path), "-f", "null", "-"])
    return {
        "ok": proc.returncode == 0 and proc.stderr.strip() == "",
        "returncode": proc.returncode,
        "stderr": proc.stderr.strip(),
    }


def measure_ebur128(path: Path) -> dict:
    proc = run_cmd([
        "ffmpeg", "-nostats", "-i", str(path),
        "-filter_complex", "ebur128=peak=true",
        "-f", "null", "-",
    ])
    if proc.returncode != 0:
        raise RuntimeError(f"ebur128 failed for {path}: {proc.stderr[-300:]}")
    text = proc.stderr
    # Parse final Summary block
    summary_idx = text.rfind("Summary:")
    tail = text[summary_idx:] if summary_idx != -1 else text[-1200:]

    def grab(pattern: str) -> float | None:
        m = re.search(pattern, tail)
        return float(m.group(1)) if m else None

    return {
        "integrated_lufs": grab(r"Integrated loudness:\s*\n\s*I:\s*([-\d.]+)\s*LUFS"),
        "lra_lu": grab(r"Loudness range:\s*\n\s*LRA:\s*([-\d.]+)\s*LU"),
        "true_peak_dbtp": grab(r"True peak:\s*\n\s*Peak:\s*([-\d.]+)\s*dBFS"),
    }


def analyze_wav_pcm(path: Path) -> dict:
    with wave.open(str(path), "rb") as w:
        channels = w.getnchannels()
        sampwidth = w.getsampwidth()
        rate = w.getframerate()
        nframes = w.getnframes()
        raw = w.readframes(nframes)
    if channels != 2 or sampwidth != 2:
        raise RuntimeError(f"{path}: expected stereo 16-bit PCM, got ch={channels}, width={sampwidth}")

    samples = struct.unpack(f"<{nframes * channels}h", raw)
    scale = 1.0 / 32768.0

    peak = 0.0
    clipped = 0
    sum_l = 0.0
    sum_r = 0.0
    sq_sum = 0.0

    for i in range(0, len(samples), 2):
        sl = samples[i] * scale
        sr = samples[i + 1] * scale
        al = abs(sl)
        ar = abs(sr)
        if al > peak:
            peak = al
        if ar > peak:
            peak = ar
        if samples[i] in (-32768, 32767) or samples[i + 1] in (-32768, 32767):
            clipped += 1
        sum_l += sl
        sum_r += sr
        sq_sum += sl * sl + sr * sr

    rms = math.sqrt(sq_sum / max(1, len(samples)))
    dc_l = sum_l / max(1, nframes)
    dc_r = sum_r / max(1, nframes)

    # Edge cleanliness: first 5 ms and last 15 ms max abs
    edge_start_frames = min(nframes, int(0.005 * rate))
    edge_end_frames = min(nframes, int(0.015 * rate))
    start_peak = max(
        abs(samples[i] * scale) for i in range(edge_start_frames * 2)
    ) if edge_start_frames > 0 else 0.0
    end_peak = max(
        abs(samples[i] * scale) for i in range((nframes - edge_end_frames) * 2, nframes * 2)
    ) if edge_end_frames > 0 else 0.0

    # Longest internal silence (100ms RMS < -55 dBFS) inside [0.5s, duration - 2.5s]
    win = int(0.10 * rate)
    start_win = int(0.5 * rate)
    end_win = max(start_win, nframes - int(2.5 * rate))
    cur_silent = 0
    max_silent = 0
    thresh = 10 ** (-55.0 / 20.0)
    for f0 in range(start_win, end_win - win + 1, win):
        w_sq = 0.0
        base = f0 * 2
        for j in range(win * 2):
            v = samples[base + j] * scale
            w_sq += v * v
        w_rms = math.sqrt(w_sq / (win * 2))
        if w_rms < thresh:
            cur_silent += 1
            if cur_silent > max_silent:
                max_silent = cur_silent
        else:
            cur_silent = 0

    return {
        "frames": nframes,
        "duration_exact_sec": round(nframes / rate, 6),
        "sample_rate": rate,
        "channels": channels,
        "bit_depth": sampwidth * 8,
        "peak_dbfs": round(20.0 * math.log10(max(1e-12, peak)), 3),
        "rms_dbfs": round(20.0 * math.log10(max(1e-12, rms)), 3),
        "clipped_samples": clipped,
        "dc_offset_l": round(dc_l, 7),
        "dc_offset_r": round(dc_r, 7),
        "start_5ms_peak_dbfs": round(20.0 * math.log10(max(1e-12, start_peak)), 2),
        "end_15ms_peak_dbfs": round(20.0 * math.log10(max(1e-12, end_peak)), 2),
        "max_internal_silence_sec": round(max_silent * 0.10, 2),
    }


def check_midi_header(path: Path) -> dict:
    data = path.read_bytes()
    if len(data) < 14 or data[:4] != b"MThd":
        raise RuntimeError(f"{path}: invalid MIDI header")
    hdr_len, fmt, ntrks, division = struct.unpack(">IHHH", data[4:14])
    return {
        "size_bytes": len(data),
        "format": fmt,
        "tracks": ntrks,
        "ticks_per_quarter": division,
        "sha256": sha256_file(path),
    }


def get_tool_versions() -> dict:
    def first_line(cmd: list[str]) -> str:
        p = run_cmd(cmd)
        out = (p.stdout or p.stderr).strip().splitlines()
        return out[0] if out else "unknown"

    return {
        "python3": first_line(["python3", "--version"]),
        "clang++": first_line(["clang++", "--version"]),
        "ffmpeg": first_line(["ffmpeg", "-version"]),
        "ffprobe": first_line(["ffprobe", "-version"]),
        "os": first_line(["sw_vers", "-productVersion"]),
    }


def verify_reproducibility(expected_wav_hashes: dict[str, str]) -> dict:
    with tempfile.TemporaryDirectory(prefix="veilward_repro_") as tmp:
        tmp_dir = Path(tmp)
        proc = run_cmd([
            sys.executable,
            str(SRC_DIR / "build_demos.py"),
            "--out-dir",
            str(tmp_dir),
        ])
        if proc.returncode != 0:
            return {"ok": False, "error": proc.stderr.strip()}
        matches = {}
        for name, expected in expected_wav_hashes.items():
            actual = sha256_file(tmp_dir / name)
            matches[name] = (actual == expected)
        return {
            "ok": all(matches.values()),
            "wav_exact_matches": matches,
        }


def main() -> int:
    parser = argparse.ArgumentParser(description="Verify AUDIO.REWORK.1a music demos.")
    parser.add_argument("--write-reports", action="store_true", help="Write audio-metrics.json and manifest.json.")
    parser.add_argument("--check-repro", action="store_true", help="Re-render into temp dir and check exact WAV hashes.")
    args = parser.parse_args()

    errors: list[str] = []
    files_report: dict[str, dict] = {}

    for name in WAV_TARGETS:
        p = AUDIO_DIR / name
        if not p.is_file():
            errors.append(f"Missing WAV: {p}")
            continue
        probe = ffprobe_info(p)
        dec = decode_full_check(p)
        lufs = measure_ebur128(p)
        pcm = analyze_wav_pcm(p)
        h = sha256_file(p)
        files_report[name] = {
            "path": str(p.relative_to(ROOT)),
            "sha256": h,
            "ffprobe": probe,
            "decode": dec,
            "ebur128": lufs,
            "pcm": pcm,
        }
        if not dec["ok"]:
            errors.append(f"{name}: decode failed: {dec['stderr']}")
        if probe["sample_rate"] != 48000 or probe["channels"] != 2 or probe["codec_name"] != "pcm_s16le":
            errors.append(f"{name}: unexpected WAV format {probe}")
        if not (20.0 <= pcm["duration_exact_sec"] <= 30.0):
            errors.append(f"{name}: duration {pcm['duration_exact_sec']}s outside 20..30s")
        if pcm["clipped_samples"] > 0 or pcm["peak_dbfs"] > -1.5:
            errors.append(f"{name}: peak/clipping violation peak={pcm['peak_dbfs']} clipped={pcm['clipped_samples']}")
        if lufs["true_peak_dbtp"] is None or lufs["true_peak_dbtp"] > -1.5:
            errors.append(f"{name}: true peak violation {lufs['true_peak_dbtp']}")
        if abs(pcm["dc_offset_l"]) > 0.002 or abs(pcm["dc_offset_r"]) > 0.002:
            errors.append(f"{name}: excessive DC offset")
        if pcm["max_internal_silence_sec"] > 1.5:
            errors.append(f"{name}: prolonged internal silence {pcm['max_internal_silence_sec']}s")
        if pcm["rms_dbfs"] < -35.0:
            errors.append(f"{name}: track appears empty/too quiet rms={pcm['rms_dbfs']}")

    for name in M4A_TARGETS:
        p = AUDIO_DIR / name
        if not p.is_file():
            errors.append(f"Missing M4A: {p}")
            continue
        probe = ffprobe_info(p)
        dec = decode_full_check(p)
        lufs = measure_ebur128(p)
        h = sha256_file(p)
        files_report[name] = {
            "path": str(p.relative_to(ROOT)),
            "sha256": h,
            "ffprobe": probe,
            "decode": dec,
            "ebur128": lufs,
        }
        if not dec["ok"]:
            errors.append(f"{name}: decode failed: {dec['stderr']}")
        if probe["sample_rate"] != 48000 or probe["channels"] != 2 or probe["codec_name"] != "aac":
            errors.append(f"{name}: unexpected M4A format {probe}")
        if lufs["true_peak_dbtp"] is None or lufs["true_peak_dbtp"] > -1.0:
            errors.append(f"{name}: true peak violation {lufs['true_peak_dbtp']}")

    # Loudness match comparison between MenuDemo and CombatDemo
    menu_lufs = files_report["MenuDemo.wav"]["ebur128"]["integrated_lufs"]
    combat_lufs = files_report["CombatDemo.wav"]["ebur128"]["integrated_lufs"]
    lufs_delta = round(abs(menu_lufs - combat_lufs), 2)
    if lufs_delta > 1.5:
        errors.append(f"Loudness mismatch too large: Menu={menu_lufs} LUFS, Combat={combat_lufs} LUFS (delta={lufs_delta})")

    # Exact timecodes for MenuToCombatPreview.m4a
    menu_dur = files_report["MenuDemo.wav"]["pcm"]["duration_exact_sec"]
    combat_dur = files_report["CombatDemo.wav"]["pcm"]["duration_exact_sec"]
    pause_dur = 2.0
    preview_timecodes = {
        "menu_start_sec": 0.0,
        "menu_end_sec": round(menu_dur, 3),
        "pause_start_sec": round(menu_dur, 3),
        "pause_end_sec": round(menu_dur + pause_dur, 3),
        "combat_start_sec": round(menu_dur + pause_dur, 3),
        "combat_end_sec": round(menu_dur + pause_dur + combat_dur, 3),
        "expected_total_sec": round(menu_dur + pause_dur + combat_dur, 3),
        "actual_m4a_duration_sec": files_report["MenuToCombatPreview.m4a"]["ffprobe"]["duration_sec"],
    }

    midi_info = {
        "MenuDemo.mid": check_midi_header(SRC_DIR / "midi/MenuDemo.mid"),
        "CombatDemo.mid": check_midi_header(SRC_DIR / "midi/CombatDemo.mid"),
    }

    repro = None
    if args.check_repro:
        repro = verify_reproducibility({
            name: files_report[name]["sha256"] for name in WAV_TARGETS
        })
        if not repro["ok"]:
            errors.append(f"Reproducibility check failed: {repro}")

    report = {
        "task": "AUDIO.REWORK.1a",
        "issue": 119,
        "status": "PASS" if not errors else "FAIL",
        "errors": errors,
        "tools": get_tool_versions(),
        "loudness_comparison": {
            "menu_lufs": menu_lufs,
            "combat_lufs": combat_lufs,
            "delta_lu": lufs_delta,
            "menu_true_peak_dbtp": files_report["MenuDemo.wav"]["ebur128"]["true_peak_dbtp"],
            "combat_true_peak_dbtp": files_report["CombatDemo.wav"]["ebur128"]["true_peak_dbtp"],
            "matched_within_1_5_lu": lufs_delta <= 1.5,
        },
        "preview_timecodes": preview_timecodes,
        "midi": midi_info,
        "files": files_report,
        "reproducibility": repro,
    }

    if args.write_reports:
        REPORTS_DIR.mkdir(parents=True, exist_ok=True)
        (REPORTS_DIR / "audio-metrics.json").write_text(
            json.dumps(report, indent=2, ensure_ascii=False) + "\n",
            encoding="utf-8",
        )
        manifest = {
            "task": "AUDIO.REWORK.1a",
            "issue": 119,
            "parent_issues": [49, 100],
            "authoring_method": "Original C++17 physical-modeling synthesis (standard library only) driven by editable JSON scores and Type-1 MIDI",
            "license_and_provenance": "100% original project compositions and code; zero third-party samples, SoundFonts, Apple DLS, or AI-generated audio",
            "loop_status": "Standalone 20-30s theme demos with clean intros/endings (seamless runtime loops deferred until musical direction is approved)",
            "sources": {
                rel: sha256_file(ROOT / rel) for rel in SOURCE_FILES
            },
            "deliverables": {
                files_report[name]["path"]: files_report[name]["sha256"]
                for name in (*WAV_TARGETS, *M4A_TARGETS)
            },
        }
        (REVIEW_DIR / "manifest.json").write_text(
            json.dumps(manifest, indent=2, ensure_ascii=False) + "\n",
            encoding="utf-8",
        )

    print(json.dumps({
        "status": report["status"],
        "errors": errors,
        "loudness_comparison": report["loudness_comparison"],
        "preview_timecodes": preview_timecodes,
        "reproducibility": repro,
    }, indent=2, ensure_ascii=False))
    return 0 if not errors else 1


if __name__ == "__main__":
    raise SystemExit(main())
