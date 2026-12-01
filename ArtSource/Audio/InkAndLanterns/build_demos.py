#!/usr/bin/env python3
"""Build reproducible MenuDemo and CombatDemo WAV, MIDI, M4A, and preview files.

Zero third-party Python dependencies (Python 3 stdlib + clang++ + ffmpeg).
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
OUT_DIR = ROOT / "Docs/review/AUDIO.REWORK.1a/audio"
ENGINE_CPP = SRC_DIR / "synth_engine.cpp"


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

    # Track 0: tempo, time signature, title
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
    """Flatten JSON score into deterministic seconds-based event table for synth_engine."""
    bpm = float(score["bpm"])
    beat_sec = 60.0 / bpm
    beats_per_bar = int(score["time_signature"][0])
    duration = int(score["bars"]) * beats_per_bar * beat_sec + float(score["tail_seconds"])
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


def encode_m4a(wav_path: Path, m4a_path: Path) -> None:
    run_checked([
        "ffmpeg", "-y", "-v", "error",
        "-i", str(wav_path),
        "-c:a", "aac", "-b:a", "256k", "-ar", "48000", "-ac", "2",
        "-movflags", "+faststart",
        str(m4a_path),
    ])


def build_sequential_preview(menu_wav: Path, combat_wav: Path, preview_m4a: Path, pause_sec: float = 2.0) -> None:
    filter_complex = (
        f"[0:a]aformat=sample_rates=48000:channel_layouts=stereo[a0];"
        f"anullsrc=r=48000:cl=stereo,atrim=duration={pause_sec:.3f}[sil];"
        f"[1:a]aformat=sample_rates=48000:channel_layouts=stereo[a1];"
        f"[a0][sil][a1]concat=n=3:v=0:a=1[out]"
    )
    run_checked([
        "ffmpeg", "-y", "-v", "error",
        "-i", str(menu_wav),
        "-i", str(combat_wav),
        "-filter_complex", filter_complex,
        "-map", "[out]",
        "-c:a", "aac", "-b:a", "256k", "-ar", "48000", "-ac", "2",
        "-movflags", "+faststart",
        str(preview_m4a),
    ])


def main() -> int:
    parser = argparse.ArgumentParser(description="Build VEILWARD AUDIO.REWORK.1a music demos.")
    parser.add_argument("--stems-dir", type=Path, default=None, help="Optional directory to export stereo stems.")
    parser.add_argument("--out-dir", type=Path, default=OUT_DIR, help="Output directory for rendered audio files.")
    parser.add_argument("--midi-dir", type=Path, default=MIDI_DIR, help="Output directory for exported MIDI files.")
    args = parser.parse_args()

    args.out_dir.mkdir(parents=True, exist_ok=True)
    args.midi_dir.mkdir(parents=True, exist_ok=True)

    with tempfile.TemporaryDirectory(prefix="veilward_audio_") as tmp:
        tmp_path = Path(tmp)
        binary = tmp_path / "synth_engine"
        run_checked([
            "clang++", "-O3", "-std=c++17", "-Wall", "-Wextra",
            str(ENGINE_CPP), "-o", str(binary),
        ])

        targets = [
            ("menu_demo.json", "MenuDemo"),
            ("combat_demo.json", "CombatDemo"),
        ]
        rendered_wavs: dict[str, Path] = {}
        for json_name, stem_name in targets:
            score = json.loads((SCORES_DIR / json_name).read_text(encoding="utf-8"))
            midi_out = args.midi_dir / f"{stem_name}.mid"
            write_midi_from_score(score, midi_out)

            ev_file = tmp_path / f"{stem_name}.events.txt"
            score_to_event_file(score, ev_file)

            wav_out = args.out_dir / f"{stem_name}.wav"
            cmd = [str(binary), str(ev_file), str(wav_out)]
            if args.stems_dir is not None:
                stem_subdir = args.stems_dir / stem_name
                stem_subdir.mkdir(parents=True, exist_ok=True)
                cmd.extend(["--stems", str(stem_subdir)])
            out_msg = run_checked(cmd)
            print(out_msg)

            m4a_out = args.out_dir / f"{stem_name}.m4a"
            encode_m4a(wav_out, m4a_out)
            rendered_wavs[stem_name] = wav_out

        preview_m4a = args.out_dir / "MenuToCombatPreview.m4a"
        build_sequential_preview(
            rendered_wavs["MenuDemo"],
            rendered_wavs["CombatDemo"],
            preview_m4a,
            pause_sec=2.0,
        )
        print(f"Built sequential preview: {preview_m4a}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
