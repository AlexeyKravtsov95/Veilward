#!/usr/bin/env python3
"""Independent read-only technical verification for AUDIO.REWORK.1b full seamless music loops.

Checks full FFmpeg decoding, PCM format/headroom/DC/silence, EBU R128 loudness agreement,
loop-boundary (seam) continuity without fade dips or clicks, two-cycle M4A previews,
MIDI Type-1 headers, SHA-256 hashes, and strictly read-only temp reproducibility (--check-repro).
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
from pathlib import Path
import platform
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import wave


ROOT = Path(__file__).resolve().parents[3]
SRC_DIR = Path(__file__).resolve().parent
MIDI_DIR = SRC_DIR / "midi"
WAV_DIR = ROOT / "Assets/_Game/Audio/Music"
REVIEW_DIR = ROOT / "Docs/review/AUDIO.REWORK.1b"
PREVIEW_DIR = REVIEW_DIR / "audio"
REPORTS_DIR = REVIEW_DIR / "reports"

WAV_TARGETS = ("MenuMusic.wav", "BattleMusic.wav")
MIDI_TARGETS = ("MenuLoop.mid", "CombatLoop.mid")
PREVIEW_TARGETS = ("MenuLoop_2Cycles.m4a", "CombatLoop_2Cycles.m4a")
SOURCE_FILES = (
    "ArtSource/Audio/InkAndLanterns/synth_engine_loop.cpp",
    "ArtSource/Audio/InkAndLanterns/build_loops.py",
    "ArtSource/Audio/InkAndLanterns/verify_loops.py",
    "ArtSource/Audio/InkAndLanterns/test_verify_loops.py",
    "ArtSource/Audio/InkAndLanterns/scores/menu_loop.json",
    "ArtSource/Audio/InkAndLanterns/scores/combat_loop.json",
    "ArtSource/Audio/InkAndLanterns/midi/MenuLoop.mid",
    "ArtSource/Audio/InkAndLanterns/midi/CombatLoop.mid",
)


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def run_cmd(cmd: list[str]) -> subprocess.CompletedProcess[str]:
    try:
        return subprocess.run(cmd, capture_output=True, text=True, check=False)
    except FileNotFoundError:
        return subprocess.CompletedProcess(
            args=cmd,
            returncode=127,
            stdout="",
            stderr=f"executable not found: {cmd[0]}",
        )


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


def analyze_loop_wav_pcm(path: Path) -> dict:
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

    # Seam continuity across loop boundary (last frame -> frame 0)
    last_l = samples[(nframes - 1) * 2]
    last_r = samples[(nframes - 1) * 2 + 1]
    first_l = samples[0]
    first_r = samples[1]
    seam_jump_l_pcm16 = abs(first_l - last_l)
    seam_jump_r_pcm16 = abs(first_r - last_r)
    seam_jump_max_pcm16 = max(seam_jump_l_pcm16, seam_jump_r_pcm16)
    seam_jump_dbfs = round(20.0 * math.log10(max(1e-12, seam_jump_max_pcm16 * scale)), 2)

    # Compare 250 ms RMS before seam vs after seam (ensures NO fade-out / fade-in dip)
    edge_win = min(nframes // 4, int(0.25 * rate))
    pre_sq = 0.0
    post_sq = 0.0
    for k in range(edge_win):
        bi = (nframes - edge_win + k) * 2
        ai = k * 2
        pre_sq += (samples[bi] * scale) ** 2 + (samples[bi + 1] * scale) ** 2
        post_sq += (samples[ai] * scale) ** 2 + (samples[ai + 1] * scale) ** 2
    pre_rms_dbfs = round(20.0 * math.log10(max(1e-12, math.sqrt(pre_sq / (edge_win * 2)))), 2)
    post_rms_dbfs = round(20.0 * math.log10(max(1e-12, math.sqrt(post_sq / (edge_win * 2)))), 2)

    # Check internal silence across entire loop (including across seam!)
    win = int(0.10 * rate)
    cur_silent = 0
    max_silent = 0
    thresh = 10 ** (-55.0 / 20.0)
    for f0 in range(0, nframes - win + 1, win):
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

    dur = nframes / rate
    return {
        "frames": nframes,
        "duration_exact_sec": round(dur, 6),
        "sample_rate": rate,
        "channels": channels,
        "bit_depth": sampwidth * 8,
        "peak_dbfs": round(20.0 * math.log10(max(1e-12, peak)), 3),
        "rms_dbfs": round(20.0 * math.log10(max(1e-12, rms)), 3),
        "clipped_samples": clipped,
        "dc_offset_l": round(dc_l, 7),
        "dc_offset_r": round(dc_r, 7),
        "max_internal_silence_sec": round(max_silent * 0.10, 2),
        "seam": {
            "cycle_1_to_2_sec": round(dur, 6),
            "cycle_2_to_3_sec": round(dur * 2.0, 6),
            "jump_l_pcm16": seam_jump_l_pcm16,
            "jump_r_pcm16": seam_jump_r_pcm16,
            "jump_max_pcm16": seam_jump_max_pcm16,
            "jump_dbfs": seam_jump_dbfs,
            "pre_250ms_rms_dbfs": pre_rms_dbfs,
            "post_250ms_rms_dbfs": post_rms_dbfs,
            "edge_rms_delta_db": round(abs(post_rms_dbfs - pre_rms_dbfs), 2),
        },
    }


def check_midi_header(path: Path) -> dict:
    data = path.read_bytes()
    if len(data) < 14 or data[:4] != b"MThd":
        raise RuntimeError(f"{path}: invalid MIDI header")
    _, fmt, ntrks, division = struct.unpack(">IHHH", data[4:14])
    return {
        "size_bytes": len(data),
        "format": fmt,
        "tracks": ntrks,
        "ticks_per_quarter": division,
        "sha256": sha256_file(path),
    }


def get_tool_versions() -> dict:
    def first_line_optional(cmd: list[str]) -> str:
        if shutil.which(cmd[0]) is None:
            return "not installed"
        p = run_cmd(cmd)
        if p.returncode != 0:
            return f"unavailable (exit {p.returncode})"
        out = (p.stdout or p.stderr).strip().splitlines()
        return out[0] if out else "unknown"

    os_info = f"{platform.system()} {platform.release()} ({platform.machine()})"
    if sys.platform == "darwin" and shutil.which("sw_vers") is not None:
        sw = run_cmd(["sw_vers", "-productVersion"])
        if sw.returncode == 0 and sw.stdout.strip():
            os_info = f"macOS {sw.stdout.strip()} ({platform.machine()})"

    return {
        "python3": f"Python {platform.python_version()}",
        "clang++": first_line_optional(["clang++", "--version"]),
        "ffmpeg": first_line_optional(["ffmpeg", "-version"]),
        "ffprobe": first_line_optional(["ffprobe", "-version"]),
        "os": os_info,
    }


def verify_reproducibility(
    expected_wav_hashes: dict[str, str],
    expected_midi_hashes: dict[str, str],
) -> dict:
    """Re-render WAV, MIDI, and two-cycle previews strictly inside a temp dir and compare hashes."""
    if shutil.which("clang++") is None:
        return {
            "ok": False,
            "prerequisite_missing": "clang++",
            "error": "clang++ not found in PATH; --check-repro requires a C++17 compiler (clang++)",
        }
    if shutil.which("ffmpeg") is None:
        return {
            "ok": False,
            "prerequisite_missing": "ffmpeg",
            "error": "ffmpeg not found in PATH; --check-repro requires ffmpeg",
        }

    with tempfile.TemporaryDirectory(prefix="veilward_loop_repro_") as tmp:
        tmp_root = Path(tmp)
        tmp_wav = tmp_root / "wav"
        tmp_midi = tmp_root / "midi"
        tmp_preview = tmp_root / "preview"
        proc = run_cmd([
            sys.executable,
            str(SRC_DIR / "build_loops.py"),
            "--out-dir", str(tmp_wav),
            "--midi-dir", str(tmp_midi),
            "--preview-dir", str(tmp_preview),
        ])
        if proc.returncode != 0:
            return {
                "ok": False,
                "error": (proc.stderr or proc.stdout).strip() or f"build_loops.py failed with exit {proc.returncode}",
            }

        wav_matches: dict[str, bool] = {}
        wav_mismatches: list[str] = []
        for name, expected in expected_wav_hashes.items():
            actual = sha256_file(tmp_wav / name)
            matched = (actual == expected)
            wav_matches[name] = matched
            if not matched:
                wav_mismatches.append(f"{name}: expected {expected}, rebuilt {actual}")

        midi_matches: dict[str, bool] = {}
        midi_mismatches: list[str] = []
        for name, expected in expected_midi_hashes.items():
            actual = sha256_file(tmp_midi / name)
            matched = (actual == expected)
            midi_matches[name] = matched
            if not matched:
                midi_mismatches.append(f"{name}: expected {expected}, rebuilt {actual}")

        previews_built = all((tmp_preview / p).is_file() for p in PREVIEW_TARGETS)
        ok = all(wav_matches.values()) and all(midi_matches.values()) and previews_built
        result: dict[str, object] = {
            "ok": ok,
            "read_only_temp_repro": True,
            "wav_exact_matches": wav_matches,
            "midi_exact_matches": midi_matches,
            "previews_rebuilt_in_temp": previews_built,
        }
        if wav_mismatches:
            result["wav_mismatches"] = wav_mismatches
        if midi_mismatches:
            result["midi_mismatches"] = midi_mismatches
        return result


def rel_or_str(path: Path) -> str:
    try:
        return str(path.relative_to(ROOT))
    except ValueError:
        return str(path)


def main() -> int:
    parser = argparse.ArgumentParser(description="Read-only verifier for AUDIO.REWORK.1b seamless music loops.")
    parser.add_argument("--write-reports", action="store_true", help="Write loop-metrics.json report.")
    parser.add_argument(
        "--check-repro",
        action="store_true",
        help="Re-render WAV, MIDI, and two-cycle previews strictly in temp and compare hashes (read-only).",
    )
    parser.add_argument("--wav-dir", type=Path, default=WAV_DIR, help="Directory containing WAV masters.")
    parser.add_argument("--midi-dir", type=Path, default=MIDI_DIR, help="Directory containing editable MIDI files.")
    parser.add_argument("--preview-dir", type=Path, default=PREVIEW_DIR, help="Directory containing two-cycle M4A previews.")
    args = parser.parse_args()

    errors: list[str] = []
    tools = get_tool_versions()

    for req_tool in ("ffmpeg", "ffprobe"):
        if shutil.which(req_tool) is None:
            errors.append(f"Required tool missing in PATH: {req_tool}")

    files_report: dict[str, dict] = {}
    if not errors:
        for name in WAV_TARGETS:
            p = args.wav_dir / name
            if not p.is_file():
                errors.append(f"Missing WAV: {p}")
                continue
            probe = ffprobe_info(p)
            dec = decode_full_check(p)
            lufs = measure_ebur128(p)
            pcm = analyze_loop_wav_pcm(p)
            h = sha256_file(p)
            files_report[name] = {
                "path": rel_or_str(p),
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
            if not (60.0 <= pcm["duration_exact_sec"] <= 120.0):
                errors.append(f"{name}: duration {pcm['duration_exact_sec']}s outside 60..120s")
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
            seam = pcm["seam"]
            if seam["jump_max_pcm16"] > 450:
                errors.append(f"{name}: seam discontinuity too large ({seam['jump_max_pcm16']} PCM16 units)")
            if seam["pre_250ms_rms_dbfs"] < -42.0 or seam["post_250ms_rms_dbfs"] < -42.0:
                errors.append(f"{name}: fade-out/silence dip detected near loop seam ({seam})")

        for name in PREVIEW_TARGETS:
            p = args.preview_dir / name
            if not p.is_file():
                errors.append(f"Missing two-cycle preview: {p}")
                continue
            probe = ffprobe_info(p)
            dec = decode_full_check(p)
            lufs = measure_ebur128(p)
            h = sha256_file(p)
            files_report[name] = {
                "path": rel_or_str(p),
                "sha256": h,
                "ffprobe": probe,
                "decode": dec,
                "ebur128": lufs,
            }
            if not dec["ok"]:
                errors.append(f"{name}: decode failed: {dec['stderr']}")
            if probe["sample_rate"] != 48000 or probe["channels"] != 2 or probe["codec_name"] != "aac":
                errors.append(f"{name}: unexpected preview format {probe}")
            if lufs["true_peak_dbtp"] is None or lufs["true_peak_dbtp"] > -1.0:
                errors.append(f"{name}: true peak violation {lufs['true_peak_dbtp']}")

    loudness_comparison: dict[str, object] = {}
    if "MenuMusic.wav" in files_report and "BattleMusic.wav" in files_report:
        menu_lufs = files_report["MenuMusic.wav"]["ebur128"]["integrated_lufs"]
        combat_lufs = files_report["BattleMusic.wav"]["ebur128"]["integrated_lufs"]
        lufs_delta = round(abs(menu_lufs - combat_lufs), 2)
        if lufs_delta > 1.5:
            errors.append(
                f"Loudness mismatch too large: Menu={menu_lufs} LUFS, Combat={combat_lufs} LUFS (delta={lufs_delta})"
            )
        loudness_comparison = {
            "menu_lufs": menu_lufs,
            "combat_lufs": combat_lufs,
            "delta_lu": lufs_delta,
            "menu_true_peak_dbtp": files_report["MenuMusic.wav"]["ebur128"]["true_peak_dbtp"],
            "combat_true_peak_dbtp": files_report["BattleMusic.wav"]["ebur128"]["true_peak_dbtp"],
            "matched_within_1_5_lu": lufs_delta <= 1.5,
        }

    midi_info: dict[str, dict] = {}
    for name in MIDI_TARGETS:
        mp = args.midi_dir / name
        if not mp.is_file():
            errors.append(f"Missing MIDI: {mp}")
            continue
        try:
            midi_info[name] = check_midi_header(mp)
        except RuntimeError as exc:
            errors.append(str(exc))

    repro = None
    if args.check_repro:
        if all(name in files_report for name in WAV_TARGETS) and all(name in midi_info for name in MIDI_TARGETS):
            repro = verify_reproducibility(
                expected_wav_hashes={name: files_report[name]["sha256"] for name in WAV_TARGETS},
                expected_midi_hashes={name: midi_info[name]["sha256"] for name in MIDI_TARGETS},
            )
            if not repro["ok"]:
                if repro.get("prerequisite_missing"):
                    errors.append(f"Reproducibility NOT VERIFIED: {repro['error']}")
                else:
                    if repro.get("wav_mismatches"):
                        errors.append(f"WAV reproducibility mismatch: {repro['wav_mismatches']}")
                    if repro.get("midi_mismatches"):
                        errors.append(f"MIDI reproducibility mismatch: {repro['midi_mismatches']}")
                    if not repro.get("wav_mismatches") and not repro.get("midi_mismatches"):
                        errors.append(f"Reproducibility check failed: {repro.get('error', repro)}")
        else:
            errors.append("Cannot run --check-repro: missing required WAV or MIDI inputs")

    report = {
        "task": "AUDIO.REWORK.1b",
        "issue": 121,
        "status": "PASS" if not errors else "FAIL",
        "errors": errors,
        "tools": tools,
        "loudness_comparison": loudness_comparison,
        "midi": midi_info,
        "sources": {rel: sha256_file(ROOT / rel) for rel in SOURCE_FILES if (ROOT / rel).is_file()},
        "files": files_report,
        "reproducibility": repro,
    }

    if args.write_reports:
        REPORTS_DIR.mkdir(parents=True, exist_ok=True)
        (REPORTS_DIR / "loop-metrics.json").write_text(
            json.dumps(report, indent=2, ensure_ascii=False) + "\n",
            encoding="utf-8",
        )

    print(json.dumps({
        "status": report["status"],
        "errors": errors,
        "tools": tools,
        "loudness_comparison": loudness_comparison,
        "seams": {
            name: files_report[name]["pcm"]["seam"]
            for name in WAV_TARGETS if name in files_report
        },
        "reproducibility": repro,
    }, indent=2, ensure_ascii=False))
    return 0 if not errors else 1


if __name__ == "__main__":
    raise SystemExit(main())
