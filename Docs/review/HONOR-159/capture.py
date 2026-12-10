#!/usr/bin/env python3
"""Capture the #159 probe, Android SurfaceFlinger and process telemetry."""
import argparse
import csv
import hashlib
import json
import re
import shlex
import subprocess
import time
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager
from pathlib import Path

PACKAGE = "com.veilward.spiritdefense.honor159"
REMOTE = f"/sdcard/Android/data/{PACKAGE}/files/honor159-data"
LAYER = re.compile(
    r"^(?:RequestedLayerState\{)?((?:[0-9a-f]+ )?SurfaceView\[" + re.escape(PACKAGE)
    + r"/[^\n]*?\]\(BLAST\)#\d+)(?: parentId=[^\n]*\})?$",
    re.MULTILINE,
)
INVALID_FENCE = (1 << 63) - 1


def adb_for(serial):
    prefix = ["adb", "-s", serial]

    def adb(*command, check=True):
        proc = subprocess.run(prefix + list(command), text=True, capture_output=True, timeout=30)
        if check and proc.returncode:
            raise RuntimeError(f"adb {shlex.join(command)}: {proc.stdout.strip()} {proc.stderr.strip()}")
        return proc.stdout

    return adb


def component(adb):
    candidate = adb("shell", "cmd", "package", "resolve-activity", "--brief", PACKAGE).strip().splitlines()[-1]
    if not candidate.startswith(PACKAGE + "/"):
        raise RuntimeError("The isolated QA activity is missing.")
    return candidate


def launch(adb, mode=None, seconds=0):
    adb("shell", "am", "force-stop", PACKAGE)
    command = ["shell", "am", "start", "-W", "-n", component(adb)]
    if mode:
        command += ["--es", "honor159", mode, "--ei", "honor159_seconds", str(seconds)]
    if "Status: ok" not in adb(*command):
        raise RuntimeError("The isolated QA activity did not launch.")


@contextmanager
def unity_logging(adb):
    # Honor filters Unity's logcat markers by default. Scope the override to this tag and run.
    original = adb("shell", "getprop", "log.tag.Unity").strip()
    adb("shell", "setprop log.tag.Unity V")
    try:
        yield
    finally:
        adb("shell", f"setprop log.tag.Unity {shlex.quote(original)}")


@contextmanager
def keep_awake_on_usb(adb, seconds):
    if not seconds or "USB powered: true" not in adb("shell", "dumpsys battery"):
        yield
        return
    setting = "stay_on_while_plugged_in"
    original = adb("shell", "settings", "get", "global", setting).strip()
    if original != "null" and not original.isdecimal():
        raise RuntimeError(f"Unexpected Android power setting: {original!r}")
    adb("shell", "svc", "power", "stayon", "usb")
    try:
        yield
    finally:
        if original == "null":
            adb("shell", "settings", "delete", "global", setting)
        else:
            adb("shell", "settings", "put", "global", setting, original)


def seed(adb, mission):
    with unity_logging(adb):
        launch(adb, mission)
        pid = adb("shell", "pidof", PACKAGE).strip()
        if not pid.isdecimal():
            raise RuntimeError("The QA process did not start.")
        deadline = time.monotonic() + 30
        while time.monotonic() < deadline:
            log = adb("logcat", "-b", "main", "-d", "--pid", pid, "-s", "Unity:I")
            if f"HONOR159_SEEDED {mission}" in log:
                print(f"{mission}: Continue is ready.")
                return
            if " E Unity" in log:
                raise RuntimeError("Unity failed while loading the QA checkpoint.\n" + log)
            time.sleep(.5)
        raise RuntimeError("The QA menu did not confirm the requested checkpoint.")


def surface_latency(dump):
    first, _, tail = dump.strip().partition("\n")
    if not first.isdecimal() or int(first) <= 0:
        return None, []
    entries = []
    for line in tail.splitlines():
        if re.fullmatch(r"\s*\d+\s+\d+\s+\d+\s*", line):
            desired, present, ready = map(int, line.split())
            if 0 < present < INVALID_FENCE:
                entries.append((desired, present, ready))
    return int(first), entries


def validate_apk(apk):
    receipt = json.loads(apk.with_name("veilward-android-build.json").read_text())
    with apk.open("rb") as stream:
        digest = hashlib.file_digest(stream, "sha256").hexdigest()
    if (receipt.get("applicationId") != PACKAGE or receipt.get("developmentBuild") is not False
            or receipt.get("apkFileName") != apk.name or receipt.get("apkSha256") != digest):
        raise ValueError("An APK matching its isolated #159 Release build receipt is required.")
    return digest


def capture(adb, serial, apk, out, seconds):
    digest = validate_apk(apk)
    out.mkdir(parents=True, exist_ok=False)
    (out / "apk.sha256").write_text(f"{digest}  {apk.name}\n")
    hardware = adb("shell", "getprop ro.product.manufacturer; getprop ro.product.model; "
                   "getprop ro.build.version.release; getprop ro.build.version.sdk; "
                   "getprop ro.build.version.security_patch; getprop ro.build.display.id; wm size; wm density; "
                   "settings get system screen_brightness; settings get system screen_brightness_mode; "
                   "settings get system peak_refresh_rate; settings get system min_refresh_rate")
    (out / "hardware.txt").write_text(hardware)
    print(adb("install", "-r", str(apk)).strip(), flush=True)
    component(adb)
    # Only the probe's output directory, separate from both QA and production saves.
    adb("shell", "am", "force-stop", PACKAGE)
    adb("shell", "rm", "-rf", REMOTE)
    (out / "baseline.log").write_text(adb("shell", "dumpsys battery; dumpsys thermalservice; dumpsys display"))
    if re.search(r"^\s*mIsShowing=true$", adb("shell", "dumpsys window policy"), re.MULTILINE):
        raise RuntimeError("Unlock the tablet before starting the capture.")

    def telemetry(pid):
        return adb("shell", "cat /proc/uptime; dumpsys display | sed -n '/DisplayDeviceInfo/{p;q;}'; "
                   "dumpsys battery | grep -E 'level:|temperature:|powered:'; "
                   "dumpsys thermalservice; "
                   f"dumpsys meminfo -s {pid}; cat /proc/uptime")

    log_path = out / "unity.log"
    logger = None
    pid = None
    try:
        launch(adb, "capture", seconds)
        pid = adb("shell", "pidof", PACKAGE).strip()
        if not pid.isdecimal():
            raise RuntimeError("Probe process did not start.")
        (out / "process.txt").write_text(f"pid={pid} package={PACKAGE}\n")
        with log_path.open("w") as log, (out / "surface.csv").open("w") as surface, \
                (out / "device.log").open("w") as device, ThreadPoolExecutor(max_workers=1) as pool:
            logger = subprocess.Popen(["adb", "-s", serial, "logcat", "-b", "main", "-b", "crash", "--pid", pid, "-v", "monotonic",
                                       "-s", "Unity", "AndroidRuntime"], stdout=log, stderr=log)
            rows = csv.writer(surface)
            rows.writerow(["poll", "period_ns", "desired_ns", "present_ns", "ready_ns"])
            seen = set()
            layer = None
            layers = []
            pending = None
            started = time.monotonic()
            next_telemetry = started
            poll = 0
            while time.monotonic() - started < seconds + 240:
                if logger.poll() is not None:
                    raise RuntimeError("The Unity logcat stream disconnected.")
                tick = time.monotonic()
                if layer is None:
                    names = adb("shell", "dumpsys SurfaceFlinger --list")
                    matches = LAYER.findall(names)
                    if matches:
                        layer = matches[-1]
                        layers.append(layer)
                if layer is not None:
                    dump = adb("shell", f"dumpsys SurfaceFlinger --latency {shlex.quote(layer)}")
                    period, entries = surface_latency(dump)
                    if period is None:
                        layer = None
                    for desired, present, ready in entries:
                        if present not in seen:
                            seen.add(present)
                            rows.writerow([poll, period, desired, present, ready])
                poll += 1
                if pending is not None and pending.done():
                    device.write(pending.result() + "\n")
                    device.flush()
                    pending = None
                if pending is None and tick >= next_telemetry:
                    pending = pool.submit(telemetry, pid)
                    next_telemetry = tick + 10
                visible = log_path.read_text(errors="replace")
                active = visible.partition("AND3_RUN")[2].partition("AND3_DONE")[0]
                errors = [line for line in visible.splitlines() if " E Unity" in line or " F AndroidRuntime" in line]
                if errors:
                    raise RuntimeError("\n".join(errors[-10:]))
                if "APP_CMD_LOST_FOCUS" in active or "APP_CMD_PAUSE" in active:
                    raise RuntimeError("The Android activity lost focus during the run.")
                if "AND3_DONE" in visible:
                    if pending:
                        device.write(pending.result() + "\n")
                    device.write(telemetry(pid) + "\n")
                    break
                if poll % 20 == 0:
                    surface.flush()
                    if adb("shell", "pidof", PACKAGE, check=False).strip() != pid:
                        raise RuntimeError("The probe process exited or restarted.")
                time.sleep(max(0, .6 - (time.monotonic() - tick)))
            else:
                raise RuntimeError("Capture did not complete before timeout.")
        if not seen:
            raise RuntimeError("SurfaceFlinger did not expose valid timestamps.")
        (out / "layers.txt").write_text("\n".join(layers) + "\n")
        print(adb("pull", REMOTE, str(out)).strip(), flush=True)
        count = len(list((out / "honor159-data").glob("*.csv")))
        if count != (16 if seconds else 8):
            raise RuntimeError(f"Incomplete probe output: {count} windows.")
        print(f"Recorded {count} windows and {len(seen)} presentations in {out}", flush=True)
    finally:
        if logger is not None:
            logger.terminate()
            logger.wait(timeout=10)
        if pid and adb("shell", "pidof", PACKAGE, check=False).strip() == pid:
            adb("shell", "am", "force-stop", PACKAGE, check=False)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("device")
    actions = parser.add_subparsers(dest="action", required=True)
    run = actions.add_parser("capture")
    run.add_argument("apk", type=Path)
    run.add_argument("out", type=Path)
    run.add_argument("--seconds", type=int, default=1500, help="Use 0 for an eight-window smoke run")
    manual = actions.add_parser("seed")
    manual.add_argument("mission", choices=("sanctuary", "observatory"))
    actions.add_parser("relaunch")
    args = parser.parse_args()
    adb = adb_for(args.device)
    if args.action == "capture":
        if args.seconds != 0 and not 1200 <= args.seconds <= 1770:
            parser.error("--seconds must be 0 or between 1200 and 1770")
        with unity_logging(adb), keep_awake_on_usb(adb, args.seconds):
            capture(adb, args.device, args.apk, args.out, args.seconds)
    elif args.action == "seed":
        seed(adb, args.mission)
    else:
        launch(adb)


if __name__ == "__main__":
    main()
