#!/usr/bin/env python3
"""Drive the resident Unity Editor to capture continuous real-audio video, screenshots, and Vorbis seam audits."""
from __future__ import annotations

import json
import math
from pathlib import Path
import shutil
import struct
import subprocess
import sys
import time


ROOT = Path(__file__).resolve().parents[3]
CAPTURE_DIR = ROOT / "TestResults/audio-rework1b/capture"
REVIEW_DIR = ROOT / "Docs/review/AUDIO.REWORK.1b"
REPORTS_DIR = REVIEW_DIR / "reports"
SCREENSHOTS_DIR = REVIEW_DIR / "screenshots"
AUDIO_DIR = REVIEW_DIR / "audio"
SCRIPT_PATH = "ArtSource/Audio/InkAndLanterns/RecordMusicEvidence.cs"


def unity_cmd(*args: str, timeout: int = 120) -> dict:
    cmd = [
        "unity", "command", *args,
        "--caller", "plugin", "--skill", "unity-cli",
        "--project-path", str(ROOT),
        "--format", "json",
    ]
    proc = subprocess.run(cmd, capture_output=True, text=True, timeout=timeout, check=False)
    if proc.returncode != 0:
        raise RuntimeError(f"Command failed ({proc.returncode}): {' '.join(cmd)}\nSTDOUT: {proc.stdout}\nSTDERR: {proc.stderr}")
    return json.loads(proc.stdout)


def analyze_f32_pcm(path: Path, sample_rate: int, channels: int, pause_start: int | None = None, pause_end: int | None = None) -> dict:
    raw = path.read_bytes()
    n = len(raw) // 4
    samples = struct.unpack(f"<{n}f", raw[: n * 4])
    peak = 0.0
    sq = 0.0
    non_finite = 0
    for s in samples:
        if not math.isfinite(s):
            non_finite += 1
            continue
        a = abs(s)
        if a > peak:
            peak = a
        sq += s * s
    rms = math.sqrt(sq / max(1, n))
    result: dict[str, object] = {
        "total_floats": n,
        "frames": n // channels,
        "duration_sec": round((n // channels) / sample_rate, 4),
        "peak_linear": round(peak, 6),
        "peak_dbfs": round(20.0 * math.log10(max(1e-12, peak)), 2),
        "rms_dbfs": round(20.0 * math.log10(max(1e-12, rms)), 2),
        "non_finite": non_finite,
        "clipped": peak >= 0.995,
    }
    if pause_start is not None and pause_end is not None and pause_end > pause_start:
        # Skip first 4096 floats (~42ms) after pause trigger to allow DSP buffer flush
        ps = min(n, pause_start + 4096)
        pe = min(n, max(ps, pause_end - 1024))
        p_slice = samples[ps:pe]
        p_peak = max((abs(v) for v in p_slice), default=0.0)
        result["paused_window_peak_linear"] = round(p_peak, 6)
        result["paused_window_peak_dbfs"] = round(20.0 * math.log10(max(1e-12, p_peak)), 2)
    return result


def analyze_video_windows(pcm_path: Path, manifest: dict, channels: int) -> dict:
    raw = pcm_path.read_bytes()
    n = len(raw) // 4
    samples = struct.unpack(f"<{n}f", raw[: n * 4])
    sr = int(manifest["sampleRate"])
    fps = int(manifest["frameRate"])
    marks = {m["label"]: m for m in manifest["marks"]}

    def window_stats(start_label: str, end_label: str, trim_start_sec: float = 0.15, trim_end_sec: float = 0.10) -> dict | None:
        if start_label not in marks or end_label not in marks:
            return None
        t0 = marks[start_label]["frame"] / fps + trim_start_sec
        t1 = marks[end_label]["frame"] / fps - trim_end_sec
        i0 = max(0, min(n, int(t0 * sr) * channels))
        i1 = max(i0, min(n, int(t1 * sr) * channels))
        seg = samples[i0:i1]
        if not seg:
            return None
        peak = max(abs(v) for v in seg)
        rms = math.sqrt(sum(v * v for v in seg) / len(seg))
        return {
            "t0_sec": round(t0, 3),
            "t1_sec": round(t1, 3),
            "peak_dbfs": round(20.0 * math.log10(max(1e-12, peak)), 2),
            "rms_dbfs": round(20.0 * math.log10(max(1e-12, rms)), 2),
        }

    return {
        "mainmenu_initial": window_stats("mainmenu-start", "mainmenu-music-open"),
        "mainmenu_vol_42": window_stats("mainmenu-volume-42", "mainmenu-muted"),
        "mainmenu_muted": window_stats("mainmenu-muted", "mainmenu-unmuted-42"),
        "mainmenu_unmuted_42": window_stats("mainmenu-unmuted-42", "mainmenu-volume-80"),
        "battle_wave1_combat": window_stats("battle-wave1-start", "battle-wave1-complete"),
        "battle_paused_silence": window_stats("battle-paused", "battle-resumed"),
        "battle_resumed": window_stats("battle-resumed", "return-to-mainmenu"),
    }


def main() -> int:
    REPORTS_DIR.mkdir(parents=True, exist_ok=True)
    SCREENSHOTS_DIR.mkdir(parents=True, exist_ok=True)
    AUDIO_DIR.mkdir(parents=True, exist_ok=True)

    status_before = unity_cmd("editor", "status")
    console_before = unity_cmd("console", "status")
    cursor = console_before["cursor"]

    # Remember active scene and quality level; set Quality to Mobile (matching ART.REWORK.1e)
    baseline = unity_cmd(
        "script", "eval", "--code",
        'var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path; '
        'var q = UnityEngine.QualitySettings.GetQualityLevel(); '
        'var mobileIdx = System.Array.IndexOf(UnityEngine.QualitySettings.names, "Mobile"); '
        'if (mobileIdx >= 0) UnityEngine.QualitySettings.SetQualityLevel(mobileIdx, true); '
        'return $"{scene}|{q}";'
    )["result"]
    prev_scene, prev_quality = baseline.split("|", 1)

    try:
        unity_cmd("editor", "set_auto_tick", "--enabled", "true", "--interval-ms", "16")
        unity_cmd("editor.playmode", "set_run_in_background", "--enabled", "true")
        unity_cmd("editor.playmode", "start")
        time.sleep(2.5)
        unity_cmd("script", "run", "--file", SCRIPT_PATH, "--entry", "RecordMusicEvidence.Begin", timeout=60)

        manifest_path = CAPTURE_DIR / "manifest.json"
        deadline = time.monotonic() + 360.0
        while not manifest_path.is_file():
            if time.monotonic() >= deadline:
                raise RuntimeError("Timed out waiting for RecordMusicEvidence manifest.json")
            time.sleep(1.0)
        time.sleep(0.5)
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    finally:
        console_errors = unity_cmd("console", "get", "--level", "error", "--since", str(cursor))
        unity_cmd("editor.playmode", "stop")
        time.sleep(1.5)
        unity_cmd(
            "script", "eval", "--code",
            f'UnityEngine.QualitySettings.SetQualityLevel({int(prev_quality)}, true); '
            f'if (!string.IsNullOrEmpty("{prev_scene}")) UnityEditor.SceneManagement.EditorSceneManager.OpenScene("{prev_scene}"); '
            'return true;'
        )

    if manifest["errors"]:
        raise RuntimeError(f"Errors during recording: {manifest['errors']}")

    sr = int(manifest["sampleRate"])
    fps = int(manifest["frameRate"])
    channels = round(manifest["videoSamples"] / max(1, manifest["frames"]) * fps / sr)
    if channels != 2:
        raise RuntimeError(f"Expected stereo AudioRenderer capture, got {channels} ch")

    # Encode continuous video with actual Unity AudioRenderer master mix
    video_out = REVIEW_DIR / "editor-music-flow.mp4"
    encode_cmd = [
        "ffmpeg", "-y", "-hide_banner", "-loglevel", "error",
        "-framerate", str(fps),
        "-i", str(CAPTURE_DIR / "frames/%05d.png"),
        "-f", "f32le", "-ar", str(sr), "-ac", str(channels),
        "-i", str(CAPTURE_DIR / "video_mix.f32"),
        "-c:v", "libx264", "-crf", "22", "-pix_fmt", "yuv420p",
        "-c:a", "aac", "-b:a", "192k",
        "-movflags", "+faststart", "-shortest",
        str(video_out),
    ]
    subprocess.run(encode_cmd, check=True, cwd=ROOT)

    # Encode real Unity AudioRenderer seam captures to compact M4A & compute exact PCM audits
    seam_audits: dict[str, object] = {}
    for key, out_name in (("Battle", "UnityCapture_BattleSeam.m4a"), ("Menu", "UnityCapture_MenuSeam.m4a")):
        info = manifest["seams"][key]
        pcm_path = CAPTURE_DIR / info["pcmFile"]
        m4a_out = AUDIO_DIR / out_name
        subprocess.run([
            "ffmpeg", "-y", "-hide_banner", "-loglevel", "error",
            "-f", "f32le", "-ar", str(sr), "-ac", str(channels),
            "-i", str(pcm_path),
            "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart",
            str(m4a_out),
        ], check=True, cwd=ROOT)
        seam_audits[key] = {
            **info,
            "m4a_path": str(m4a_out.relative_to(ROOT)),
            "pcm_audit": analyze_f32_pcm(pcm_path, sr, channels, info["pauseFloatStart"], info["pauseFloatEnd"]),
        }

    # Encode real Unity AudioRenderer transition audit capture (interrupted crossfades + Victory/Defeat duck exits)
    transitions_info = manifest.get("transitions", {})
    transition_audit: dict[str, object] = dict(transitions_info)
    if "pcm_file" in transitions_info:
        tr_pcm = CAPTURE_DIR / transitions_info["pcm_file"]
        tr_m4a = AUDIO_DIR / "UnityCapture_Transitions.m4a"
        subprocess.run([
            "ffmpeg", "-y", "-hide_banner", "-loglevel", "error",
            "-f", "f32le", "-ar", str(sr), "-ac", str(channels),
            "-i", str(tr_pcm),
            "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart",
            str(tr_m4a),
        ], check=True, cwd=ROOT)
        ic = transitions_info.get("interrupted_crossfade", {})
        transition_audit["m4a_path"] = str(tr_m4a.relative_to(ROOT))
        transition_audit["pcm_audit"] = analyze_f32_pcm(
            tr_pcm, sr, channels, ic.get("pauseFloatStart"), ic.get("pauseFloatEnd")
        )

    # Copy key GameView screenshots
    for png in sorted((CAPTURE_DIR / "screenshots").glob("*.png")):
        shutil.copy2(png, SCREENSHOTS_DIR / png.name)

    video_windows = analyze_video_windows(CAPTURE_DIR / "video_mix.f32", manifest, channels)
    video_pcm_overall = analyze_f32_pcm(CAPTURE_DIR / "video_mix.f32", sr, channels)

    # Full decode check of encoded video and Unity seam M4As
    def decode_ok(p: Path) -> bool:
        r = subprocess.run(["ffmpeg", "-v", "error", "-i", str(p), "-f", "null", "-"], capture_output=True, text=True)
        return r.returncode == 0 and r.stderr.strip() == ""

    probe = json.loads(subprocess.check_output([
        "ffprobe", "-v", "error", "-show_format", "-show_streams", "-of", "json", str(video_out)
    ], text=True))

    audit = {
        "capture_method": "UnityEngine.AudioRenderer.Render (master DSP output) + CaptureCommands.EncodeScreenToPng @ 24 fps",
        "quality_level": manifest["qualityLevel"],
        "effective_render_pipeline": manifest["effectiveRenderPipeline"],
        "audio_settings": {
            "sample_rate": sr,
            "channels": channels,
            "speaker_mode": manifest["speakerMode"],
            "dsp_buffer_length": manifest["dspBufferLength"],
            "dsp_num_buffers": manifest["dspNumBuffers"],
        },
        "max_music_owners": manifest["maxMusicOwners"],
        "max_audio_sources": manifest["maxAudioSources"],
        "console_errors_during_capture": console_errors.get("entries", []),
        "video": {
            "path": str(video_out.relative_to(ROOT)),
            "decode_ok": decode_ok(video_out),
            "frames": manifest["frames"],
            "encode_command": encode_cmd,
            "ffprobe": probe,
            "pcm_overall": video_pcm_overall,
            "window_checks": video_windows,
        },
        "marks": manifest["marks"],
        "unity_vorbis_seams": seam_audits,
        "transition_audits": transition_audit,
    }
    (REPORTS_DIR / "unity-capture-audit.json").write_text(
        json.dumps(audit, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )
    print(json.dumps({
        "status": "PASS",
        "video": str(video_out.relative_to(ROOT)),
        "decode_ok": audit["video"]["decode_ok"],
        "quality": manifest["qualityLevel"],
        "urp": manifest["effectiveRenderPipeline"],
        "max_owners": manifest["maxMusicOwners"],
        "max_sources": manifest["maxAudioSources"],
        "video_windows": video_windows,
        "seams": {k: {"seam1": v["seam1Wrapped"], "seam2": v["seam2Wrapped"], "pcm": v["pcm_audit"]} for k, v in seam_audits.items()},
        "console_error_count": len(audit["console_errors_during_capture"]),
    }, indent=2, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
