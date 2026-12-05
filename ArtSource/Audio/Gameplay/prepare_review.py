#!/usr/bin/env python3
"""Package the Unity DSP capture and original cue preview for review."""
from array import array
import json
from hashlib import sha256
from math import isfinite, log10, sqrt
from pathlib import Path
import re
import subprocess
import sys
import wave


ROOT = Path(__file__).resolve().parents[3]
CAPTURE = ROOT / "TestResults/audio49/capture"
BEFORE = CAPTURE.parent / "before"
REVIEW = ROOT / "Docs/review/AUDIO.49"
BANK = ROOT / "Assets/_Game/Audio/Sfx"


def ffmpeg(*args, capture_output=False):
    return subprocess.run(
        ["ffmpeg", "-hide_banner", "-nostdin", *map(str, args)],
        check=True, capture_output=capture_output, text=True,
    )


def db(value):
    return round(20 * log10(max(1e-12, value)), 2)


def levels(samples):
    assert samples and all(isfinite(s) for s in samples)
    return {
        "samplePeakDbfs": db(max(map(abs, samples))),
        "rmsDbfs": db(sqrt(sum(s * s for s in samples) / len(samples))),
        "clippedSamples": sum(abs(s) >= 1 for s in samples),
    }


def true_peak(path):
    log = ffmpeg("-i", path, "-map", "0:a:0", "-af", "ebur128=peak=true", "-f", "null", "-",
                 capture_output=True).stderr
    return float(re.search(r"Peak:\s+(-?[\d.]+) dBFS", log.rsplit("True peak:", 1)[1])[1])


def make_catalog():
    ordered = [f"{family}Shot1" for family in ("Flame", "Tide", "Gale", "Stone", "Steam", "Storm")]
    ordered += "SteamBurst StormChain SealCast SealHit BossSpawn BossDeath BossLeak WaveStart WaveEnd Victory Defeat Build Upgrade Sell Select".split()
    timings = {}
    assets = {}
    for path in sorted(BANK.glob("*.wav")):
        with wave.open(str(path)) as clip:
            assert (clip.getframerate(), clip.getnchannels(), clip.getsampwidth()) == (48000, 1, 2)
            signal = array("h", clip.readframes(clip.getnframes()))
        if sys.byteorder == "big":
            signal.byteswap()
        peak = max(map(abs, signal)) / 32768
        assert 0 < peak < 1 and signal[0] == signal[-1] == 0, path
        assets[path.stem] = {
            "durationSeconds": round(len(signal) / 48000, 4),
            "sourcePeakDbfs": db(peak), "sha256": sha256(path.read_bytes()).hexdigest(),
        }

    with wave.open(str(CAPTURE / "catalog.wav"), "wb") as stream:
        stream.setparams((1, 2, 48000, 0, "NONE", "not compressed"))
        pos = 0
        for name in ordered:
            with wave.open(str(BANK / f"{name}.wav")) as clip:
                timings[name] = round(pos / 48000, 3)
                stream.writeframes(clip.readframes(clip.getnframes()))
                stream.writeframes(bytes(48000 * 2 * 3 // 10))
                pos += clip.getnframes() + 48000 * 3 // 10
    ffmpeg("-loglevel", "error", "-y", "-i", CAPTURE / "catalog.wav",
           "-c:a", "aac", "-b:a", "160k", REVIEW / "catalog.m4a")
    return timings, assets


def main():
    REVIEW.mkdir(parents=True, exist_ok=True)
    capture = json.loads((CAPTURE / "manifest.json").read_text())
    assert capture["frames"] > 0 and not capture["errors"], capture["errors"]
    audio_path = CAPTURE / "mix.f32"
    samples = array("f", audio_path.read_bytes())
    if sys.byteorder == "big":
        samples.byteswap()
    assert len(samples) == capture["samples"]
    rate, channels, fps = (capture[k] for k in ("sampleRate", "channels", "frameRate"))
    stamped = {m["label"]: round(m["frame"] / fps, 3) for m in capture["marks"]}
    windows = {}
    for label, start, end in (
        ("ordinary", "ordinary-wave", "ordinary-wave-end"),
        ("dense", "dense-wave-max-levels", "synthetic-terminal-seal"),
        ("muted", "mute-all", "unmute-all"),
        ("paused", "pause", "sfx-preview"),
    ):
        begin = int((stamped[start] + .15) * rate) * channels
        limit = int((stamped[end] - .10) * rate) * channels
        windows[label] = levels(samples[begin:limit])
    master = levels(samples)
    assert master["clippedSamples"] == 0
    assert windows["muted"]["samplePeakDbfs"] < -90 and windows["paused"]["samplePeakDbfs"] < -90

    video = REVIEW / "unity-game-audio.mp4"
    ffmpeg("-loglevel", "error", "-y", "-framerate", fps, "-i", CAPTURE / "frames/%05d.png",
           "-f", "f32le", "-ar", rate, "-ac", channels, "-i", audio_path,
           "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "24", "-threads", "4",
           "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", video)
    master["encodedTruePeakDbtp"] = true_peak(video)
    assert master["encodedTruePeakDbtp"] < 0

    catalog_times, assets = make_catalog()
    for part in ("menu", "pause"):
        for stage, source in (("before", BEFORE), ("after", CAPTURE)):
            ffmpeg("-loglevel", "error", "-y", "-i", source / f"{part}.png",
                   "-q:v", "3", REVIEW / f"{part}-{stage}.jpg")
    capture["masterLevels"] = master
    capture["windows"] = windows
    capture["reviewTimestamps"] = stamped
    capture["catalogTimestamps"] = catalog_times
    capture["clips"] = assets
    capture["mediaSha256"] = {
        file.name: sha256(file.read_bytes()).hexdigest()
        for file in (video, REVIEW / "catalog.m4a")
    }
    (REVIEW / "capture.json").write_text(json.dumps(capture, indent=2) + "\n")
    print(json.dumps({"master": master, "windows": windows}))


if __name__ == "__main__":
    main()
