#!/usr/bin/env python3
"""Build reproducible seamless MenuMusic and BattleMusic WAV masters, Type-1 MIDI, and two-cycle previews.

Zero third-party Python dependencies (Python 3 stdlib + clang++ + ffmpeg).
Preserves AUDIO.REWORK.1a demos untouched; renders full loops via synth_engine_loop.cpp with LOOP_MODE 1.
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import struct
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[3]
SRC_DIR = Path(__file__).resolve().parent
SCORES_DIR = SRC_DIR / "scores"
MIDI_DIR = SRC_DIR / "midi"
OUT_WAV_DIR = ROOT / "Assets/_Game/Audio/Music"
PREVIEW_DIR = ROOT / "Docs/review/AUDIO.REWORK.1b/audio"
ENGINE_CPP = SRC_DIR / "synth_engine_loop.cpp"

TARGETS = (
    ("menu_loop.json", "MenuMusic", "MenuLoop", "MenuLoop_2Cycles"),
    ("combat_loop.json", "BattleMusic", "CombatLoop", "CombatLoop_2Cycles"),
)


def encode_vlq(value: int) -> bytes:
    value = max(0, int(value))
    out = [value & 0x7F]
    value >>= 7
    while value:
        out.append((value & 0x7F) | 0x80)
        value >>= 7
    return bytes(reversed(out))


def write_midi_from_score(score: dict, out_path: Path) -> None:
    """Export a standard Type-1 multi-track MIDI file from a JSON score."""
    tpq = 480
    bpm = float(score["bpm"])
    beats_per_bar = int(score["time_signature"][0])
    beat_unit = int(score["time_signature"][1])
    tempo_us = int(round(60_000_000.0 / bpm))

    meta_events: list[tuple[int, bytes]] = []
    title_bytes = score["title"].encode("utf-8")
    meta_events.append((0, b"\xFF\x03" + encode_vlq(len(title_bytes)) + title_bytes))
    denom_pow = {1: 0, 2: 1, 4: 2, 8: 3, 16: 4}[beat_unit]
    meta_events.append((0, bytes([0xFF, 0x58, 0x04, beats_per_bar, denom_pow, 24, 8])))
    meta_events.append((0, b"\xFF\x51\x03" + struct.pack(">I", tempo_us)[1:]))

    tracks_bytes: list[bytes] = []

    def pack_track(ev_list: list[tuple[int, bytes]]) -> bytes:
        ev_list.sort(key=lambda item: item[0])
        buf = bytearray()
        last_tick = 0
        for tick, payload in ev_list:
            buf.extend(encode_vlq(tick - last_tick))
            buf.extend(payload)
            last_tick = tick
        buf.extend(b"\x00\xFF\x2F\x00")
        return b"MTrk" + struct.pack(">I", len(buf)) + bytes(buf)

    tracks_bytes.append(pack_track(meta_events))

    for track in score["tracks"]:
        ch = int(track.get("midi_channel", 0)) & 0x0F
        prog = int(track.get("midi_program", 0)) & 0x7F
        t_events: list[tuple[int, bytes]] = []
        name_b = track["name"].encode("utf-8")
        t_events.append((0, b"\xFF\x03" + encode_vlq(len(name_b)) + name_b))
        if ch != 9:
            t_events.append((0, bytes([0xC0 | ch, prog])))
        pan_val = int(round((float(track.get("pan", 0.0)) + 1.0) * 63.5))
        pan_val = max(0, min(127, pan_val))
        t_events.append((0, bytes([0xB0 | ch, 10, pan_val])))

        for note in track["notes"]:
            beat_pos = (int(note["bar"]) - 1) * beats_per_bar + (float(note["beat"]) - 1.0)
            start_tick = int(round(beat_pos * tpq))
            dur_ticks = max(1, int(round(float(note["dur"]) * tpq)))
            midi_note = max(0, min(127, int(round(float(note["midi"])))))
            vel = max(1, min(127, int(round(float(note["vel"]) * 127.0))))
            t_events.append((start_tick, bytes([0x90 | ch, midi_note, vel])))
            t_events.append((start_tick + dur_ticks, bytes([0x80 | ch, midi_note, 0])))

        tracks_bytes.append(pack_track(t_events))

    header = b"MThd" + struct.pack(">IHHH", 6, 1, len(tracks_bytes), tpq)
    out_path.parent.mkdir(parents=True, exist_ok=True)
    out_path.write_bytes(header + b"".join(tracks_bytes))


def score_to_event_file(score: dict, out_path: Path) -> float:
    """Flatten JSON score into deterministic seconds-based event table for synth_engine_loop."""
    bpm = float(score["bpm"])
    beat_sec = 60.0 / bpm
    beats_per_bar = int(score["time_signature"][0])
    loop_mode = bool(score.get("loop_mode", True))
    tail_sec = 0.0 if loop_mode else float(score.get("tail_seconds", 0.0))
    duration = int(score["bars"]) * beats_per_bar * beat_sec + tail_sec
    mix = score["mix"]

    lines = [
        f"RATE {int(score['sample_rate'])}",
        f"DURATION {duration:.6f}",
        f"REVERB_WET {float(mix['reverb_wet']):.6f}",
        f"REVERB_RT60 {float(mix['reverb_rt60']):.6f}",
        f"SFX_SCOOP_DB {float(mix['sfx_scoop_db']):.6f}",
        f"HIGH_SHELF_DB {float(mix['high_shelf_db']):.6f}",
        f"MASTER_GAIN {float(mix['master_gain']):.6f}",
        f"SEED {int(score['seed'])}",
        f"LOOP_MODE {1 if loop_mode else 0}",
    ]

    for track in score["tracks"]:
        inst = track["instrument"]
        default_pan = float(track.get("pan", 0.0))
        default_rev = float(track.get("reverb", 0.35))
        for note in track["notes"]:
            beat_pos = (int(note["bar"]) - 1) * beats_per_bar + (float(note["beat"]) - 1.0)
            start_s = beat_pos * beat_sec
            dur_s = float(note["dur"]) * beat_sec
            midi = float(note["midi"])
            vel = float(note["vel"])
            pan = float(note.get("pan", default_pan))
            rev = float(note.get("reverb", default_rev))
            bend = float(note.get("bend", 0.0))
            extra = float(note.get("extra", 0.0))
            lines.append(
                f"NOTE {inst} {start_s:.6f} {dur_s:.6f} {midi:.3f} {vel:.4f} "
                f"{pan:.4f} {rev:.4f} {bend:.4f} {extra:.4f}"
            )

    out_path.write_text("\n".join(lines) + "\n", encoding="utf-8")
    return duration


def run_checked(cmd: list[str]) -> str:
    proc = subprocess.run(cmd, check=True, capture_output=True, text=True)
    return proc.stdout.strip()


def build_two_cycle_preview(wav_path: Path, m4a_path: Path) -> None:
    """Concatenate 2 exact consecutive cycles of a seamless loop into a compact M4A preview."""
    m4a_path.parent.mkdir(parents=True, exist_ok=True)
    run_checked([
        "ffmpeg", "-y", "-v", "error",
        "-i", str(wav_path),
        "-i", str(wav_path),
        "-filter_complex", "[0:a][1:a]concat=n=2:v=0:a=1[out]",
        "-map", "[out]",
        "-c:a", "aac", "-b:a", "224k", "-ar", "48000", "-ac", "2",
        "-movflags", "+faststart",
        str(m4a_path),
    ])


def main() -> int:
    parser = argparse.ArgumentParser(description="Build VEILWARD AUDIO.REWORK.1b seamless music loops.")
    parser.add_argument("--out-dir", type=Path, default=OUT_WAV_DIR, help="Output directory for lossless WAV masters.")
    parser.add_argument("--midi-dir", type=Path, default=MIDI_DIR, help="Output directory for exported MIDI files.")
    parser.add_argument("--preview-dir", type=Path, default=PREVIEW_DIR, help="Output directory for two-cycle M4A previews.")
    parser.add_argument("--stems-dir", type=Path, default=None, help="Optional directory to export stereo stems.")
    parser.add_argument("--skip-previews", action="store_true", help="Skip encoding two-cycle M4A previews.")
    args = parser.parse_args()

    args.out_dir.mkdir(parents=True, exist_ok=True)
    args.midi_dir.mkdir(parents=True, exist_ok=True)
    if not args.skip_previews:
        args.preview_dir.mkdir(parents=True, exist_ok=True)

    with tempfile.TemporaryDirectory(prefix="veilward_loops_") as tmp:
        tmp_path = Path(tmp)
        binary = tmp_path / "synth_engine_loop"
        run_checked([
            "clang++", "-O3", "-std=c++17", "-Wall", "-Wextra",
            str(ENGINE_CPP), "-o", str(binary),
        ])

        for json_name, wav_stem, midi_stem, preview_stem in TARGETS:
            score = json.loads((SCORES_DIR / json_name).read_text(encoding="utf-8"))
            midi_out = args.midi_dir / f"{midi_stem}.mid"
            write_midi_from_score(score, midi_out)

            ev_file = tmp_path / f"{wav_stem}.events.txt"
            score_to_event_file(score, ev_file)

            wav_out = args.out_dir / f"{wav_stem}.wav"
            cmd = [str(binary), str(ev_file), str(wav_out)]
            if args.stems_dir is not None:
                stem_subdir = args.stems_dir / wav_stem
                stem_subdir.mkdir(parents=True, exist_ok=True)
                cmd.extend(["--stems", str(stem_subdir)])
            out_msg = run_checked(cmd)
            print(out_msg)

            if not args.skip_previews:
                preview_out = args.preview_dir / f"{preview_stem}.m4a"
                build_two_cycle_preview(wav_out, preview_out)
                print(f"Built two-cycle preview: {preview_out}")

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
