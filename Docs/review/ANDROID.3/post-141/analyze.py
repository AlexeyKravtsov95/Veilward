#!/usr/bin/env python3
"""Check capture integrity and summarize the A/B matrix and ×2 endurance captures."""
import argparse
import bisect
import csv
import json
import math
import re
import statistics
from collections import Counter
from pathlib import Path

BOUNDS = {7: (120, 300), 8: (330, 510)}
# Rolling signatures and counters from the independent #141 fixture runs.
SIGNATURES = {7: ("ED89B82A760F8339", "9", "11", "0"),
              8: ("A93C2F6A2B0D6D2B", "10", "18", "180")}
TIMINGS = ("cpu_ms", "main_ms", "render_ms", "gpu_ms", "present_wait_ms")
PERIOD_MS = 1000 / 60


def check(condition, message):
    if not condition:
        raise ValueError(message)


def stats(values, frame_intervals=False):
    values = sorted(values)
    if not values:
        return None
    count = len(values)
    result = {"n": count, "mean": statistics.mean(values), "max": values[-1]}
    for percentile in (50, 95, 99):
        result[f"p{percentile}"] = values[math.ceil(count * percentile / 100) - 1]
    if frame_intervals:
        for threshold, key in ((16.7, "over_16_7"), (25, "over_25")):
            over = sum(value > threshold for value in values)
            result[key] = over
            result[f"{key}_pct"] = 100 * over / count
    return result


def read_csv(path, convert):
    with path.open() as stream:
        return [{key: convert(value) for key, value in row.items()} for row in csv.DictReader(stream)]


class Capture:
    def __init__(self, path, endurance=False):
        self.path = path
        self.apk_sha256 = (path / "apk.sha256").read_text().split()[0]
        self.log = (path / "unity.log").read_text()
        self.device = (path / "device.log").read_text()
        check("AND3_DONE" in self.log, f"{path}: incomplete Unity capture")
        check(re.search(r"AND3_CONFIG 1600x720 refresh=60\.\d+ target=60 vsync=\d+ quality=Mobile gpu=Mali-G52 MC2 api=OpenGL ES 3\.2 .*timing=True",
                        self.log), f"{path}: unexpected Unity configuration")
        check("AND360_MODES scale=0.80 timingCapture=True" in self.log, f"{path}: unexpected URP scale")
        modes = re.findall(r"^modeId (\d+) renderFrameRate ([\d.]+)", self.device, re.MULTILINE)
        check(modes and all(mode == "3" and abs(float(rate) - 60) < .02 for mode, rate in modes),
              f"{path}: unexpected device display mode")
        self.windows = self.read_windows((2,) if endurance else (1, 2))
        if not endurance:
            check(len(self.windows) == 12, f"{path}: expected three repetitions")
        surface = read_csv(path / "surface.csv", int)
        check(surface and all(abs(row["period_ns"] / 1e6 - PERIOD_MS) < .2 for row in surface),
              f"{path}: unexpected SurfaceFlinger period")
        # A saturated 128-entry latency ring may have dropped data between polls.
        polls = Counter(row["poll"] for row in surface)
        check(max(count for poll, count in polls.items() if poll != min(polls)) < 127,
              f"{path}: SurfaceFlinger latency ring saturated")
        self.presented = sorted(row["present_ns"] for row in surface)
        check(len(set(self.presented)) == len(self.presented), f"{path}: duplicate timestamps")
        self.rss = read_csv(path / "rss.csv", int)

    def read_windows(self, speeds):
        windows = {}
        for file in sorted((self.path / "files").glob("w*-x*-r*.csv")):
            wave, speed, repeat = map(int, re.fullmatch(r"w(\d)-x(\d)-r(\d+)", file.stem).groups())
            fields = dict(item.split("=") for item in file.with_suffix(".txt").read_text().split())
            signature = tuple(fields[key] for key in ("hash", "peakEnemies", "attacks", "bossTicks"))
            check(fields["ticks"] == "180" and signature == SIGNATURES[wave],
                  f"{file}: combat signature changed")
            rows = read_csv(file, float)
            check(len(rows) == int(fields["frames"]), f"{file}: frame count mismatch")
            low, high = BOUNDS[wave]
            # The first frame after reusing Battle can straddle checkpoint restore.
            if rows and rows[0]["before"] in (300, 510) and rows[0]["after"] == 0:
                rows = rows[1:]
            check(rows and all(low <= row["before"] <= row["after"] <= high for row in rows)
                  and all(a["after"] == b["before"] and a["mono_s"] < b["mono_s"]
                          for a, b in zip(rows, rows[1:])), f"{file}: broken frame/tick sequence")
            windows[wave, speed, repeat] = rows
        check(windows, f"{self.path}: no frame samples")
        repeats = range(1, max(r for _, _, r in windows) + 1)
        check(set(windows) == {(w, s, r) for w in BOUNDS for s in speeds for r in repeats},
              f"{self.path}: incomplete combat matrix")
        return windows

    def present_intervals(self, begin, end):
        lo = bisect.bisect_left(self.presented, begin * 1e9)
        hi = bisect.bisect_right(self.presented, end * 1e9)
        times = self.presented[lo:hi]
        check(len(times) > 1 and times[0] / 1e9 - begin < .12 and end - times[-1] / 1e9 < .12,
              f"{self.path}: insufficient presentations for {begin:.3f}–{end:.3f}")
        return [(b - a) / 1e6 for a, b in zip(times, times[1:])]

    def environment(self):
        temps = re.findall(r"mValue=([\d.]+).*?mName=(CPU|GPU|BATTERY|SKIN),", self.device)
        status = list(map(int, re.findall(r"^Thermal Status: (\d+)", self.device, re.MULTILINE)))
        check(status, f"{self.path}: missing thermal status")
        return {
            "thermal_statuses": sorted(set(status)),
            "temperature_range_c": {key: [min(values), max(values)] for key in sorted({k for _, k in temps})
                                    if (values := [float(v) for v, k in temps if k == key])},
            "n_device_polls": len(status),
        }


def common_bounds(captures, wave, repeat):
    points = []
    for capture in captures:
        for speed in (1, 2):
            rows = capture.windows[wave, speed, repeat]
            points.append({row["before"] for row in rows} | {rows[-1]["after"]})
    common = set.intersection(*points)
    check(common and max(common) - min(common) >= 175, f"W{wave} r{repeat}: common window too short")
    return min(common), max(common)


def aggregate(windows):
    delayed = [row for rows, _, _ in windows for row in rows[4:]]
    samples = [row for rows, _, _ in windows for row in rows]
    return {
        "unity_ms": stats([row["frame_ms"] for row in samples], frame_intervals=True),
        "present_ms": stats([value for _, intervals, _ in windows for value in intervals], frame_intervals=True),
        "timing_ms": {key: stats([row[key] for row in delayed if row[key] > 0]) for key in TIMINGS},
        "gc_alloc_bytes": stats([row["gc_bytes"] for row in delayed if row["gc_bytes"] >= 0]),
        "unity_allocated_bytes": stats([row["unity_used_bytes"] for row in samples
                                        if row["unity_used_bytes"] > 0]),
        "unity_reserved_bytes": stats([row["unity_reserved_bytes"] for row in samples
                                       if row["unity_reserved_bytes"] > 0]),
        "sampled_rss_kib": stats([value for _, _, rss in windows for value in rss]),
        "late_update_ms": stats([row["late_ms"] for row in samples]),
    }


def compare(captures):
    a1, b1, b2, a2 = (capture.apk_sha256 for capture in captures)
    check(a1 == a2 and b1 == b2 and a1 != b1, "APKs do not match A/B/B/A order")
    sessions = {capture.path.name: {"environment": capture.environment(),
                                    "apk_sha256": capture.apk_sha256, "groups": {}}
                for capture in captures}
    groups = {}
    for wave in BOUNDS:
        bounds = [common_bounds(captures, wave, repeat) for repeat in range(1, 4)]
        for speed in (1, 2):
            label = f"w{wave}-x{speed}"
            all_windows = []
            for capture in captures:
                windows = []
                for repeat, (left, right) in enumerate(bounds, 1):
                    rows = [r for r in capture.windows[wave, speed, repeat]
                            if left <= r["before"] and r["after"] <= right]
                    begin, end = rows[0]["mono_s"] + .10, rows[-1]["mono_s"] - .10
                    windows.append((rows, capture.present_intervals(begin, end), [
                        row["rss_kib"] for row in capture.rss if begin <= row["last_present_ns"] / 1e9 <= end
                    ]))
                sessions[capture.path.name]["groups"][label] = aggregate(windows)
                all_windows.append(windows)
            groups[label] = {"traced_ticks": [BOUNDS[wave][0] + 1, BOUNDS[wave][1]],
                             "common_frame_ticks": [[int(left) + 1, int(right)] for left, right in bounds],
                             "trace_hash": SIGNATURES[wave][0],
                             "before": aggregate(all_windows[0] + all_windows[3]),
                             "after": aggregate(all_windows[1] + all_windows[2])}
    return {"groups": groups, "sessions_in_order": sessions}


def trend(points):
    check(len(points) > 12, "Insufficient endurance memory samples")
    early = [value for elapsed, value in points if 300 <= elapsed < 600]
    late = [value for elapsed, value in points if 900 <= elapsed < 1200]
    warm = [(elapsed / 60, value) for elapsed, value in points if 300 <= elapsed < 1200]
    check(early and late, "Missing warmed endurance memory data")
    return {
        "n": len(points),
        "peak": max(value for _, value in points),
        "median_5_to_10_min": statistics.median(early),
        "median_15_to_20_min": statistics.median(late),
        "slope_per_min_5_to_20": statistics.linear_regression(*zip(*warm)).slope,
    }


def endurance(capture):
    log = capture.log
    start = re.search(r"^([\d.]+) .*AND360_START\s*$", log, re.MULTILINE)
    end = re.search(r"^([\d.]+) .*AND360_END runtime=([\d.]+) windows=(\d+)", log, re.MULTILINE)
    check(start and end, "Missing endurance start/end")
    begin, finish = float(start[1]), float(end[1])
    check(finish - begin >= 1200 and abs(finish - begin - float(end[2])) < .2
          and int(end[3]) == len(capture.windows), "Endurance did not complete as specified")
    memlog = (capture.path / "process-memory.log").read_text()
    proc = (capture.path / "process.txt").read_text()
    pid = re.search(r"pid=(\d+)", proc)[1]
    pss, rss = [], []
    for dump in memlog.split("Applications Memory Usage (in Kilobytes):")[1:]:
        uptime = re.search(r"Uptime:\s+(\d+)", dump)
        sizes = re.search(r"TOTAL PSS:\s+(\d+)\s+TOTAL RSS:\s+(\d+)", dump)
        check(uptime and sizes and f"MEMINFO in pid {pid} " in dump, "Malformed process memory sample")
        elapsed = int(uptime[1]) / 1000 - begin
        if 0 <= elapsed <= finish - begin:
            pss.append((elapsed, int(sizes[1])))
            rss.append((elapsed, int(sizes[2])))
    check(pss and pss[0][0] < 15 and pss[-1][0] > 1190
          and max(b[0] - a[0] for a, b in zip(pss, pss[1:])) < 16,
          "Process memory sampling was interrupted")
    rows = sorted((row for window in capture.windows.values() for row in window), key=lambda row: row["mono_s"])
    # Use one median per minute for the Unity memory slope to weight time evenly.
    frame_memory = {}
    for col in ("unity_used_bytes", "unity_reserved_bytes"):
        points = [(row["mono_s"] - begin, int(row[col])) for row in rows if row[col] > 0]
        bins = [[v for t, v in points if 60 * i <= t < 60 * (i + 1)] for i in range(20)]
        frame_memory[col] = {**trend([(60 * i + 30, statistics.median(bucket)) for i, bucket in enumerate(bins)]),
                             "peak": max(value for _, value in points), "n": len(points),
                             "minute_medians": list(map(statistics.median, bins))}
    intervals = capture.present_intervals(begin, finish)
    resident = [(row["last_present_ns"] / 1e9 - begin, row) for row in capture.rss
                if begin <= row["last_present_ns"] / 1e9 <= finish]
    return {
        "runtime_s": float(end[2]), "windows": len(capture.windows), "pid": int(pid),
        "apk_sha256": capture.apk_sha256,
        "environment": capture.environment(),
        "present_ms": stats(intervals, frame_intervals=True),
        "pss_kib": trend(pss), "rss_kib": trend(rss),
        "process_samples": [{"elapsed_s": time, "pss_kib": value, "rss_kib": resident}
                            for (time, value), (_, resident) in zip(pss, rss)],
        "proc_rss_kib": trend([(elapsed, row["rss_kib"]) for elapsed, row in resident]) if resident else None,
        "process_hwm_kib": max((row["hwm_kib"] for _, row in resident), default=None),
        **frame_memory,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--short", nargs=4, type=Path, metavar=("A1", "B1", "B2", "A2"))
    parser.add_argument("--endurance", nargs="+", type=Path)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args()
    result = compare([Capture(path) for path in args.short]) if args.short else {}
    if args.endurance:
        result["endurance"] = {path.name: endurance(Capture(path, endurance=True)) for path in args.endurance}
        if args.short:
            after = list(result["sessions_in_order"].values())[1]["apk_sha256"]
            check(all(run["apk_sha256"] == after for run in result["endurance"].values()),
                  "Endurance did not use the post-#141 APK")
    check(result, "Specify at least one group of captures")
    args.out.write_text(json.dumps(result, indent=2) + "\n")


if __name__ == "__main__":
    main()
