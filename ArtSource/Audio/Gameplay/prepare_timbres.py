#!/usr/bin/env python3
"""Compare original and revised cue masters and package the revised Unity DSP recording."""
from array import array
from hashlib import sha256
import io
import json
import subprocess
import sys
import wave

from prepare_comparison import CAPTURE_ROOT, REVIEW, hit_onset, prepare
from prepare_review import ROOT, ffmpeg


ORIGINAL = "7d96bed382b23898fa1d4ab1c119125d35031946"
FAMILIES = ("Flame", "Tide", "Gale", "Stone", "Steam", "Storm")
KEY_CUES = ("SteamBurst", "StormChain", "SealCast", "HeartDamage")
BANK = ROOT / "Assets/_Game/Audio/Sfx"
RATE = 48000


def original_bytes(path):
    return subprocess.check_output(["git", "show", f"{ORIGINAL}:{path.relative_to(ROOT)}"], cwd=ROOT)


def pcm(data):
    with wave.open(io.BytesIO(data), "rb") as track:
        assert (track.getframerate(), track.getnchannels(), track.getsampwidth()) == (RATE, 1, 2)
        return track.readframes(track.getnframes())


def isolated_catalog():
    samples = CAPTURE_ROOT / "elemental-timbres.wav"
    timings = {}
    elapsed = 0
    with wave.open(str(samples), "wb") as track:
        track.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        for cue in [*(family + "Shot1" for family in FAMILIES), *KEY_CUES]:
            path = BANK / f"{cue}.wav"
            timings[cue] = {}
            for version, data, gap in (("before", original_bytes(path), .24),
                                       ("after", path.read_bytes(), .42)):
                timings[cue][version] = round(elapsed / RATE, 3)
                audio = pcm(data)
                tail = bytes(2 * round(gap * RATE))
                track.writeframes(audio + tail)
                elapsed += (len(audio) + len(tail)) // 2

    preview = REVIEW / "elemental-timbres-catalog.m4a"
    ffmpeg("-loglevel", "error", "-y", "-i", samples, "-c:a", "aac", "-b:a", "160k", preview)
    return timings, preview


def audit_masters():
    changed = {f"{family}Shot{variant}" for family in FAMILIES for variant in (1, 2)} | set(KEY_CUES)
    files = sorted(BANK.glob("*.wav"))
    assert len(files) == 28
    report = {}
    for path in files:
        data = path.read_bytes()
        assert (data != original_bytes(path)) == (path.stem in changed), path
        signal = array("h", pcm(data))
        if sys.byteorder == "big":
            signal.byteswap()
        assert signal[0] == signal[-1] == 0 and 0 < max(map(abs, signal)) < 32767, path
        report[path.stem] = {"durationSeconds": round(len(signal) / RATE, 4), "sha256": sha256(data).hexdigest()}
    return report


if __name__ == "__main__":
    unity = prepare("timbres", "elemental-timbres-battle.mp4")
    observed = {mark["label"] for mark in unity["unity"]["marks"] if mark["stage"].startswith("comparison-")}
    for family in FAMILIES:
        assert any(f"{family}Shot{variant}" in observed for variant in (1, 2)), family
    assert {"SteamBurst", "StormChain"} <= observed
    tracks, preview = isolated_catalog()
    report = {
        "originalRevision": ORIGINAL,
        "catalogTimestamps": tracks,
        "sealHitOnsetSeconds": hit_onset(),
        "assets": audit_masters(),
        "mediaSha256": {file.name: sha256(file.read_bytes()).hexdigest()
                        for file in (preview, REVIEW / "elemental-timbres-battle.mp4")},
        **unity,
    }
    (REVIEW / "elemental-timbres.json").write_text(json.dumps(report, indent=2) + "\n")
