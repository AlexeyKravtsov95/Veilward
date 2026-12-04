#!/usr/bin/env python3
"""Capture combat samples, SurfaceFlinger presentation timestamps and thermal readings."""
import argparse
import csv
import hashlib
import re
import shlex
import subprocess
import time
from pathlib import Path

PACKAGE = "com.veilward.spiritdefense.and3perf"
REMOTE = f"/sdcard/Android/data/{PACKAGE}/files"
LAYER = re.compile(r"(SurfaceView\[" + re.escape(PACKAGE) + r"/[^\n]*?\]\(BLAST\)#\d+)")
INVALID_FENCE = (1 << 63) - 1


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("device")
    parser.add_argument("apk", type=Path)
    parser.add_argument("out", type=Path)
    parser.add_argument("--seconds", type=int, default=0, help="duration of repeated W7/W8 at ×2, rounded up to a full pair")
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=False)
    adb_prefix = ["adb", "-s", args.device]

    def adb(*command, check=True):
        return subprocess.run(adb_prefix + list(command), text=True, capture_output=True,
                              check=check, timeout=90).stdout

    with args.apk.open("rb") as apk:
        digest = hashlib.file_digest(apk, "sha256").hexdigest()
    (args.out / "apk.sha256").write_text(f"{digest}  {args.apk.name}\n")
    hardware = adb("shell", "getprop ro.product.model; getprop ro.build.version.release; "
                   "getprop ro.build.version.sdk; getprop ro.build.version.security_patch; wm size")
    (args.out / "hardware.txt").write_text(hardware)
    print(adb("install", "-r", str(args.apk)).strip(), flush=True)
    adb("shell", "am", "force-stop", PACKAGE)
    adb("shell", f"rm -f {REMOTE}/and3.done {REMOTE}/w*-x*-r*.csv {REMOTE}/w*-x*-r*.txt")
    component = adb("shell", "cmd", "package", "resolve-activity", "--brief", PACKAGE).splitlines()[-1]
    command = ["shell", "am", "start", "-W", "-n", component, "--ez", "and3_target60", "true",
               "--ei", "and3_seconds", str(args.seconds)]
    if "Status: ok" not in adb(*command):
        raise RuntimeError("Probe activity launch failed.")

    pid = adb("shell", "pidof", PACKAGE).strip()
    if not pid.isdecimal():
        raise RuntimeError("Probe process did not start.")
    (args.out / "process.txt").write_text(f"pid={pid} package={PACKAGE}\n")
    log_path = args.out / "unity.log"
    logger = None
    try:
        with log_path.open("w") as log, (args.out / "surface.csv").open("w") as sf, \
                (args.out / "device.log").open("w") as device, \
                (args.out / "process-memory.log").open("w") as memory, \
                (args.out / "rss.csv").open("w") as rss:
            logger = subprocess.Popen(adb_prefix + ["logcat", "--pid", pid, "-v", "monotonic",
                                                   "-s", "Unity", "AndroidRuntime"], stdout=log)
            frames = csv.writer(sf)
            frames.writerow(["poll", "period_ns", "desired_ns", "present_ns", "ready_ns"])
            resident = csv.writer(rss)
            resident.writerow(["poll", "last_present_ns", "rss_kib", "hwm_kib"])
            # Retain every valid presentation and count ring-buffer gaps in analysis.
            presented = set()
            layer = None
            telemetry = 0
            started = time.monotonic()
            for poll in range(args.seconds + 260):
                if layer is None:
                    found = LAYER.search(adb("shell", "dumpsys SurfaceFlinger --list"))
                    if found:
                        layer = found.group(1)
                if layer is not None:
                    dump = adb("shell", f"dumpsys SurfaceFlinger --latency {shlex.quote(layer)}; "
                               f"grep -E '^Vm(RSS|HWM):' /proc/{pid}/status", check=False)
                    lines = dump.splitlines()
                    if len(lines) <= 1 or not lines[0].strip().isdecimal():
                        layer = None
                    else:
                        period = int(lines[0])
                        latest = 0
                        for line in lines[1:]:
                            if not re.fullmatch(r"\s*\d+\s+\d+\s+\d+\s*", line):
                                continue
                            desired, present, ready = map(int, line.split())
                            if 0 < present < INVALID_FENCE:
                                latest = max(latest, present)
                                if present not in presented:
                                    presented.add(present)
                                    frames.writerow([poll, period, desired, present, ready])
                        footprint = dict(re.findall(r"^Vm(RSS|HWM):\s+(\d+) kB", dump, re.MULTILINE))
                        if latest and footprint.keys() >= {"RSS", "HWM"}:
                            resident.writerow([poll, latest, footprint["RSS"], footprint["HWM"]])
                elapsed = time.monotonic() - started
                if elapsed >= telemetry:
                    snapshot = adb("shell",
                        f"cat /proc/uptime; ls {REMOTE}/and3.done 2>/dev/null; "
                        "dumpsys display | grep -m 1 DisplayDeviceInfo; "
                        "dumpsys battery | grep -E 'level:|temperature:|AC powered:|USB powered:'; "
                        r"dumpsys thermalservice | grep -E '^(Thermal Status|Cached temperatures|Current temperatures from HAL|[[:space:]]*Temperature\{.*mName=(CPU|GPU|BATTERY|SKIN),)'; "
                        "cat /sys/devices/system/cpu/cpufreq/policy*/scaling_cur_freq", check=False)
                    snapshot = re.sub(r".*modeId (\d+), renderFrameRate ([\d.]+).*", r"modeId \1 renderFrameRate \2", snapshot)
                    device.write(f"host_elapsed_s={elapsed:.2f}\n{snapshot}")
                    device.flush()
                    sf.flush()
                    rss.flush()
                    if f"{REMOTE}/and3.done" in snapshot.splitlines():
                        break
                    visible = log_path.read_text()
                    if args.seconds and "AND360_START" in visible and "AND360_END" not in visible:
                        sample = adb("shell", f"dumpsys meminfo -s {pid}")
                        memory.write(sample + "\n")
                        memory.flush()
                    marker = "AND360_START" if args.seconds else "AND3_RUN"
                    active = visible.partition(marker)[2].partition("AND360_END" if args.seconds else "AND3_DONE")[0]
                    if "APP_CMD_LOST_FOCUS" in active or "APP_CMD_PAUSE" in active:
                        raise RuntimeError("The Android activity lost focus during the measured interval.")
                    errors = [line for line in visible.splitlines() if " E Unity" in line or " F AndroidRuntime" in line]
                    if errors:
                        raise RuntimeError("\n".join(errors[-10:]))
                    telemetry += 10
                time.sleep(max(0, .9 - (time.monotonic() - started - .9 * poll)))
            else:
                raise RuntimeError("Capture did not complete before timeout.")
            if not presented:
                raise RuntimeError("SurfaceFlinger did not expose valid timestamps.")
        (args.out / "layer.txt").write_text(f"{layer}\n")
        adb("pull", REMOTE, str(args.out))
        count = len(list((args.out / "files").glob("w*-x*-r*.csv")))
        log_text = log_path.read_text()
        marker = "AND360_START" if args.seconds else "AND3_RUN"
        active = log_text.partition(marker)[2].partition("AND360_END" if args.seconds else "AND3_DONE")[0]
        if "APP_CMD_LOST_FOCUS" in active or "APP_CMD_PAUSE" in active:
            raise RuntimeError("The Android activity lost focus during the measured interval.")
        complete = count >= 2 and count % 2 == 0 if args.seconds else count == 12
        if "AND3_DONE" not in log_text or not complete:
            raise RuntimeError(f"Incomplete capture: {count} combat windows.")
        print(f"Recorded {count} windows and {len(presented)} presentations in {args.out}", flush=True)
    finally:
        if logger is not None:
            logger.terminate()
            logger.wait(timeout=10)
        adb("shell", "am", "force-stop", PACKAGE, check=False)


if __name__ == "__main__":
    main()
