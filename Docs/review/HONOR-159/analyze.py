#!/usr/bin/env python3
"""Compare cold and hot #159 captures using the #142 timing statistics."""
import argparse
import bisect
import importlib.util
import json
import re
import sys
from collections import Counter
from pathlib import Path

BOUNDS = {8: (330, 510), 6: (150, 330)}
SUMMARY = r"AND3_SAMPLE (\S+) (.+)"


def load_stand():
    sys.dont_write_bytecode = True
    source = Path(__file__).resolve().parent.parent / "ANDROID.3" / "post-141" / "analyze.py"
    spec = importlib.util.spec_from_file_location("and3_analyze", source)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


STAND = load_stand()
check = STAND.check


def summaries(log):
    result = {}
    for match in re.finditer(SUMMARY, log):
        name, fields = match.groups()
        check(name not in result, f"Duplicate capture window {name}")
        result[name] = dict(field.split("=") for field in fields.split())
    return result


def signature(fields):
    return {key: fields[key] for key in ("hash", "ticks", "bossTicks", "peakEnemies", "attacks",
                                          "reactions", "castHits", "castLoss")}


def windows(path, records, phases):
    result = {}
    for stage in phases:
        for wave, (begin, end) in BOUNDS.items():
            for speed in (1, 2):
                for repeat in (1, 2):
                    name = f"{stage}-w{wave}-x{speed}-r{repeat}"
                    fields = records[name]
                    file = path / "honor159-data" / (name + ".csv")
                    check(file.with_suffix(".txt").read_text().strip() == " ".join(f"{k}={v}" for k, v in fields.items()),
                          f"{name}: metadata mismatch")
                    rows = STAND.read_csv(file, float)
                    check(rows and len(rows) == int(fields["frames"]) and int(fields["ticks"]) == end - begin
                          and int(fields["bossTicks"]) == end - begin and int(fields["castHits"]) > 0
                          and int(fields["castLoss"]) > 0 and int(fields["peakEnemies"]) >= 5,
                          f"{name}: incomplete combat load")
                    check(all(begin <= r["before"] <= r["after"] <= end and r["frame_ms"] > 0 for r in rows)
                          and all(a["after"] == b["before"] and a["mono_s"] < b["mono_s"]
                                  for a, b in zip(rows, rows[1:])), f"{name}: broken frame/tick order")
                    result[stage, wave, speed, repeat] = rows
    return result


def memory_samples(path, pid, first, warm_start, warm_end, last, allow_incomplete_host):
    # Android Uptime and Unity/logcat monotonic are on the awake clock. /proc/uptime includes suspend.
    raw = (path / "device.log").read_text()
    pattern = re.compile(r"Uptime:\s+(\d+).*?\*\* MEMINFO in pid (\d+) \[.*?TOTAL PSS:\s+(\d+)"
                         r"\s+TOTAL RSS:\s+(\d+)(?:[ \t]+TOTAL SWAP PSS:[ \t]+(\d+))?", re.DOTALL)
    samples = []
    for snapshot in raw.split("Applications Memory Usage (in Kilobytes):")[1:]:
        match = pattern.search(snapshot)
        if match is None:
            continue
        at, process, pss, rss, swap = match.groups()
        at = int(at) / 1000
        check(process == pid, "Unexpected PID in memory sample")
        if warm_start is not None and warm_start <= at < warm_end:
            phase = "warm"
        elif warm_end is not None and warm_end <= at <= last + 10:
            phase = "hot"
        elif first - 5 <= at < (warm_start or last + 10):
            phase = "cold"
        else:
            continue
        samples.append({"elapsed_s": round(at - first, 3), "phase": phase, "pss_kib": int(pss), "rss_kib": int(rss),
                        "swap_pss_kib": int(swap) if swap is not None else None})
    stages = {}
    for stage in ("cold", "warm", "hot"):
        group = [row for row in samples if row["phase"] == stage]
        if group:
            stages[stage] = {key: STAND.stats([row[key] for row in group if row[key] is not None])
                             for key in ("pss_kib", "rss_kib", "swap_pss_kib")}
    warm_complete = None
    if warm_start is not None:
        warm = [row for row in samples if row["phase"] == "warm"]
        elapsed = [row["elapsed_s"] + first - warm_start for row in warm]
        gaps_ok = len(elapsed) >= 100 and max(b - a for a, b in zip(elapsed, elapsed[1:])) < 22
        warm_complete = gaps_ok and elapsed[0] < 22 and warm_end - warm_start - elapsed[-1] < 22
        check(allow_incomplete_host or (warm_complete and "hot" in stages), "Endurance memory series incomplete")
        if gaps_ok and elapsed[0] <= 300 and elapsed[-1] >= 1200:
            stages["warm"]["trend"] = {key: STAND.trend(list(zip(elapsed, [row[key] for row in warm])))
                                        for key in ("pss_kib", "rss_kib")}
    return {"series": samples, "stages": stages, "warm_complete": warm_complete}


def environment(path):
    raw = (path / "device.log").read_text()
    baseline = (path / "baseline.log").read_text()
    def statuses(data):
        return [int(value) for value in re.findall(r"^Thermal Status: (\d+)", data, re.MULTILINE)]
    def battery(data):
        return [int(value) / 10 for value in re.findall(r"^\s*temperature:\s*(\d+)\s*$", data, re.MULTILINE)]
    modes = sorted(set((int(mode), float(rate), int(rotation)) for mode, rate, rotation in
                       re.findall(r"DisplayDeviceInfo.*?modeId (\d+), renderFrameRate ([\d.]+),.*?rotation (\d+)", raw)))
    return {"baseline_thermal_status": statuses(baseline) or None, "thermal_statuses": statuses(raw) or None,
            "baseline_battery_c": battery(baseline), "battery_c": battery(raw), "display_modes": modes}


def timestamp(log, marker):
    found = re.search(r"^\[?\s*(\d+\.\d+)\]?\s+[^\n]*" + marker, log, re.MULTILINE)
    check(found is not None, f"Missing monotonic timestamp for {marker}")
    return float(found[1])


def analyze(path, allow_incomplete_host=False):
    log = (path / "unity.log").read_text()
    config = re.search(r"HONOR159_CONFIG (.+)", log)
    check(config and "AND3_DONE" in log, "Incomplete Unity capture")
    check("target=60 " in config[1] and "quality=Mobile " in config[1] and "scale=0.80 " in config[1]
          and "OpenGL ES" in config[1], "Unexpected rendering configuration")
    records = summaries(log)
    long = "HONOR159_WARM_START" in log
    phases = ("cold", "hot") if long else ("cold",)
    rows = windows(path, records, phases)
    check(len([name for name in records if not name.startswith("warm-")]) == len(rows), "Unexpected sample count")
    report = {}
    for wave in BOUNDS:
        reference = signature(records[f"cold-w{wave}-x1-r1"])
        for name, fields in records.items():
            if f"-w{wave}-" in name:
                check(signature(fields) == reference, f"{name}: combat signature changed")
        report[wave] = {"signature": reference, "intervals": {}}

    surface = STAND.read_csv(path / "surface.csv", int)
    check(surface, "No SurfaceFlinger samples")
    polls = Counter(row["poll"] for row in surface)
    check(len(polls) > 1 and max(count for poll, count in polls.items() if poll != min(polls)) < 127,
          "SurfaceFlinger latency ring may have saturated")
    presented = sorted(row["present_ns"] for row in surface)
    check(len(set(presented)) == len(presented), "Duplicate presentation timestamps")
    for wave, (begin, end) in BOUNDS.items():
        sets = [{row["before"] for row in group} | {group[-1]["after"]}
                for (_, w, _, _), group in rows.items() if w == wave]
        common = set.intersection(*sets)
        check(common and max(common) - min(common) >= 165, f"W{wave}: common frame window too short")
        left, right = min(common), max(common)
        report[wave]["trace_ticks"] = [begin + 1, end]
        report[wave]["common_frame_ticks"] = [int(left) + 1, int(right)]
        for stage in phases:
            for speed in (1, 2):
                measurements = []
                for repeat in (1, 2):
                    group = [row for row in rows[stage, wave, speed, repeat]
                             if left <= row["before"] and row["after"] <= right]
                    lo, hi = group[0]["mono_s"] + .10, group[-1]["mono_s"] - .10
                    a, b = bisect.bisect_left(presented, lo * 1e9), bisect.bisect_right(presented, hi * 1e9)
                    points = presented[a:b]
                    complete = len(points) > 1 and points[0] / 1e9 - lo < .15 and hi - points[-1] / 1e9 < .15
                    check(allow_incomplete_host or complete,
                          f"{stage} W{wave} ×{speed} r{repeat}: SurfaceFlinger and probe are not aligned")
                    intervals = [(y - x) / 1e6 for x, y in zip(points, points[1:])] if complete else []
                    measurements.append((group, intervals, []))
                present_repeats = sum(bool(intervals) for _, intervals, _ in measurements)
                if present_repeats != len(measurements):
                    measurements = [(group, [], []) for group, _, _ in measurements]
                stats = STAND.aggregate(measurements)
                report[wave]["intervals"][f"{stage}-x{speed}"] = {**stats, "present_repeats": present_repeats}

    warm_start = warm_end = None
    if long:
        warm_start = timestamp(log, "HONOR159_WARM_START")
        warm_end = timestamp(log, "HONOR159_WARM_END")
        metadata = re.search(r"HONOR159_WARM_END runtime=([\d.]+) repeats=(\d+)", log)
        check(metadata and 1200 <= float(metadata[1]) <= 1800 and int(metadata[2]) == len(
            [name for name in records if name.startswith("warm-w6-x2-")]), "Endurance duration or workload mismatch")
        check(abs(warm_end - warm_start - float(metadata[1])) < .4, "Endurance timestamp mismatch")
    pid = re.search(r"pid=(\d+)", (path / "process.txt").read_text())[1]
    memory = memory_samples(path, pid, timestamp(log, "AND3_RUN"), warm_start, warm_end,
                            timestamp(log, "AND3_DONE"), allow_incomplete_host)
    return {"apk_sha256": (path / "apk.sha256").read_text().split()[0], "configuration": config[1],
            "warm_seconds": float(metadata[1]) if long else None, "warm_repeats": int(metadata[2]) if long else None,
            "environment": environment(path), "refresh_period_ns": sorted({row["period_ns"] for row in surface}),
            "memory": memory, "missions": report}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--allow-incomplete-host", action="store_true",
                        help="Keep valid Unity data when an interruption left gaps in host telemetry")
    args = parser.parse_args()
    result = analyze(args.capture, args.allow_incomplete_host)
    args.out.write_text(json.dumps(result, indent=2) + "\n")
    for wave, mission in result["missions"].items():
        for label, metrics in mission["intervals"].items():
            for metric, units in (("present_ms", "SurfaceFlinger"), ("unity_ms", "Unity")):
                stats = metrics[metric]
                if stats is None:
                    print(f"W{wave} {label}, {units}: incomplete")
                else:
                    print(f"W{wave} {label}, {units}: n={stats['n']} p95={stats['p95']:.3f} ms p99={stats['p99']:.3f} ms")


if __name__ == "__main__":
    main()
