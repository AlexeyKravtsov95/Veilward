#!/usr/bin/env python3
"""Trim and audit matching before/after Unity Game View and master DSP recordings."""
from array import array
import json
import sys
import wave

from prepare_review import ROOT, ffmpeg, levels, true_peak


CAPTURE_ROOT = ROOT / "TestResults/audio49"
REVIEW = ROOT / "Docs/review/AUDIO.49"


def cue_is_present(capture, stage, cue):
    return any(m["stage"] == stage and m["label"] == cue for m in capture["marks"])


def prepare(version, video_name=None):
    directory = CAPTURE_ROOT / f"mix-{version}"
    capture = json.loads((directory / "manifest.json").read_text())
    assert capture["frames"] > 0 and not capture["errors"], capture["errors"]
    fps, rate, channels = (capture[k] for k in ("frameRate", "sampleRate", "channels"))
    raw_audio = directory / "mix.f32"
    samples = array("f", raw_audio.read_bytes())
    if sys.byteorder == "big":
        samples.byteswap()
    assert len(samples) == capture["samples"]
    marks = {m["label"]: m["frame"] for m in capture["marks"]}
    leaks = capture["heartLosses"]
    shades = [event for event in leaks if event["stage"] == "comparison-shade"]
    assert [(row["before"], row["after"]) for row in shades] == [(20, 19), (19, 18), (18, 17)]
    assert len(leaks) == 4 and (leaks[-1]["before"], leaks[-1]["after"]) == (20, 0)
    assert cue_is_present(capture, "synthetic-leak-defeat", "Defeat")
    for stage in ("comparison-shade", "synthetic-leak-defeat"):
        assert cue_is_present(capture, stage, "HeartDamage") == (version != "before"), (version, stage)
    for stage in ("comparison-seal-1x", "comparison-seal-2x", "synthetic-terminal-seal"):
        assert cue_is_present(capture, stage, "SealCast") and cue_is_present(capture, stage, "SealHit")

    sections = (
        ("shadeLeaks", [row["frame"] for row in shades], .85),
        ("wardenDefeat", [leaks[-1]["frame"]], 1.55),
        ("denseSeal1x", [marks["comparison-accepted-1x"]], 1.15),
        ("denseSeal2x", [marks["comparison-accepted-2x"]], 1.15),
        ("sealVictory", [marks["synthetic-terminal-seal-victory"]], 1.55),
    )
    filters = ["[0:v]split=5" + "".join(f"[v{i}]" for i in range(len(sections))),
               "[1:a]asplit=5" + "".join(f"[a{i}]" for i in range(len(sections)))]
    report = {}
    elapsed = 0
    for i, (name, events, tail) in enumerate(sections):
        first = events[0] - round(.72 * fps)
        last = events[-1] + round(tail * fps)
        filters += [
            f"[v{i}]trim=start_frame={first}:end_frame={last},setpts=PTS-STARTPTS[vc{i}]",
            f"[a{i}]atrim=start={first / fps:.9f}:end={last / fps:.9f},asetpts=PTS-STARTPTS[ac{i}]",
        ]
        window = samples[first * rate * channels // fps:last * rate * channels // fps]
        report[name] = {
            "start": round(elapsed / fps, 3),
            "events": [round((elapsed + event - first) / fps, 3) for event in events],
            "end": round((elapsed + last - first) / fps, 3),
            **levels(window),
        }
        elapsed += last - first
    inputs = "".join(f"[vc{i}][ac{i}]" for i in range(len(sections)))
    filters.append(f"{inputs}concat=n={len(sections)}:v=1:a=1[outv][outa]")

    video = REVIEW / (video_name or f"heart-seal-{version}.mp4")
    ffmpeg("-loglevel", "error", "-y", "-framerate", fps, "-i", directory / "frames/%05d.png",
           "-f", "f32le", "-ar", rate, "-ac", channels, "-i", raw_audio,
           "-filter_complex", ";".join(filters), "-map", "[outv]", "-map", "[outa]",
           "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "24", "-threads", "4",
           "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", video)

    master = levels(samples)
    master["encodedTruePeakDbtp"] = true_peak(video)
    assert master["clippedSamples"] == 0 and master["encodedTruePeakDbtp"] < 0
    return {"sections": report, "fullMaster": master, "unity": capture}


def hit_onset():
    path = ROOT / "Assets/_Game/Audio/Sfx/SealHit.wav"
    with wave.open(str(path)) as clip:
        rate = clip.getframerate()
        samples = array("h", clip.readframes(clip.getnframes()))
    if sys.byteorder == "big":
        samples.byteswap()
    onset = next(i for i, value in enumerate(samples) if value) / rate
    assert .125 <= onset < .126
    return round(onset, 5)


if __name__ == "__main__":
    report = {version: prepare(version) for version in ("before", "after")}
    report["authoredHitOnsetSeconds"] = hit_onset()
    (REVIEW / "heart-seal-mix.json").write_text(json.dumps(report, indent=2) + "\n")
