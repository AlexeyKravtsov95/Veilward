"""Сверка воспроизводимых серий BALANCE.1. Python 3, без зависимостей."""
import csv
import gzip
import io
import math
import hashlib
import re
import sys
from collections import Counter, defaultdict
from itertools import groupby
from pathlib import Path
from statistics import median

HERE = Path(__file__).resolve().parent
LOGS = HERE / "data"
SCRATCH = Path("TestResults/Bal91")
MAPS = range(1, 11)
KEY = ("map", "series", "plan", "choice", "position", "cast")


def read(path):
    stream = gzip.open(path, "rt", encoding="utf-8-sig") if path.suffix == ".gz" else path.open()
    with stream:
        return list(csv.DictReader(stream))


def write(name, rows):
    with (HERE / name).open("w") as stream:
        writer = csv.DictWriter(stream, list(rows[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def parts(text):
    return [(kind, int(n), int(t), int(k)) for kind, n, t, k in
            re.findall(r"([SARFB])(\d+)@(\d+)/(\d+)", text)]


def validate_trial():
    raw = gzip.decompress((HERE / "trial.csv.gz").read_bytes())
    assert hashlib.sha256(raw).hexdigest() == "53297b4d407fda47487850d12117c1dd205339f2345b85d65fe455801e41f804"
    trial = read(HERE / "trial.csv.gz")
    inputs = read(LOGS / "inputs.csv.gz")
    assert len(trial) == 91
    for m in MAPS:
        rows = [r for r in trial if int(r["mission"]) == m]
        gross = int(rows[0]["start_gold"])
        for index, row in enumerate(rows, 1):
            groups = parts(row["groups"])
            assert len(groups) == len(row["groups"].split())
            pay = sum(n * (50 if k == "B" else int(row["kill_swarm" if k == "R" else "kill_regular"]))
                      for k, n, t, s in groups)
            checks = (index, len(rows), sum(n for k, n, t, s in groups),
                      max(t + (n-1)*s for k, n, t, s in groups), pay, gross, int(index == (4 if m <= 6 else 5)))
            assert checks == tuple(int(row[k]) for k in (
                "wave", "total", "units", "last_spawn_tick", "kill_gold_max", "gross_before_wave", "blessing_after"))
            gross += pay + int(row["wave_bonus"])
    assert [[r[k] or "0" for k in ("mission", "groups", "shade_speed", "kill_regular", "kill_swarm",
                                     "wave_bonus", "blessing_after")] + ["-"] for r in trial] == [
        list(r.values())[1:] for r in inputs if r["variant"] == "trial"]
    if "--prepare" in sys.argv:
        folder = SCRATCH / "input"
        folder.mkdir(parents=True, exist_ok=True)
        for name, rows in groupby(inputs, lambda r: r["variant"]):
            assert name.isalnum()
            (folder / (name + ".csv")).write_text("".join(",".join(list(r.values())[1:]) + "\n" for r in rows))
    return trial


def battles(name):
    lines = read(LOGS / (name + ".csv.gz"))
    if "--compare" in sys.argv:
        assert lines == read(SCRATCH / (name + ".csv")), name
    if name == "base-run":
        for tag, file in (("grid", "grid-ranking"), ("hold", "holdout")):
            ref = read(HERE.parents[1] / "MAP.FIX.1" / (file + ".csv.gz"))
            def project(row):
                return [row[k] for k in ref[0] if k != "series"]
            assert [project(r) for r in lines if r["series"] == tag] == [
                project(r) for r in ref if r["series"] != "single"]
    for key, group in groupby(lines, lambda r: tuple(r[k] for k in KEY)):
        run = list(group)
        assert run[-1]["phase"] in ("Defeat", "Victory")
        tick = cooldown = 0
        for w, r in enumerate(run, 1):
            assert int(r["wave"]) == w and int(r["cooldownIn"]) == cooldown
            assert len(r["targets"].split()) == len(r["casts"].split())
            for cast in map(int, r["casts"].split()):
                assert cast >= tick + cooldown
                tick, cooldown = cast, 600
            cooldown = max(0, tick + cooldown - int(r["tick"]))
            assert cooldown == int(r["cooldownOut"])
            tick = int(r["tick"])
        yield run


def schedules(label, trial):
    names = dict(zip(("shade", "armored-shade", "swarm", "flyer", "rift-warden"), "SARFB"))
    schedules = defaultdict(list)
    if label == "trial":
        for r in trial:
            schedules[int(r["mission"])].append((parts(r["groups"]), int(r["gross_before_wave"])))
    else:
        path = HERE / ("base-schedule.csv" if label == "base-run" else "schedule.csv")
        for (m, _), group in groupby(read(path), lambda r: (int(r["map"]), int(r["wave"]))):
            rows = list(group)
            schedules[m].append(([(names[r["enemy"]], int(r["count"]), int(r["first"]), int(r["interval"]))
                                  for r in rows], int(rows[0]["gross"])))
    return schedules


def timing(waves):
    gaps, density = [], []
    for w, (groups, _) in enumerate(waves, 1):
        times = sorted(t + i*s for k, n, t, s in groups for i in range(n))
        gaps += [b-a for a, b in zip(times, times[1:])]
        density += [(sum(t <= x < t+30 for x in times), w, t) for t in times]
    count, wave, tick = max(density, key=lambda x: x[0])
    return dict(preFinal=waves[-1][1], wave2=waves[1][1], gapMedian=median(gaps), gapMax=max(gaps),
                spawnPer30=count, denseWave=wave, denseAt=tick)


def first(run, field):
    return next((r for r in run if r[field]), None)


def economy(run):
    # В этих сериях нет продаж, поле вмещает весь план. Если есть 60, всегда доступен Прилив.
    towers, idle, skipped = [], 0, 0
    early = {"buy": [], "upgrade": [], "evolution": []}
    for r in run:
        w = int(r["wave"])
        if not r["commands"]:
            skipped += 1
            owned = {kind for kind, level in towers}
            def can_evolve(tower):
                kind, level = tower
                partner = {"F": "TGS", "T": "FG", "G": "FT", "S": "F"}.get(kind, "")
                if not owned.intersection(partner):
                    return False
                return int(r["startGold"]) >= {"F": 40, "T": 50, "G": 30, "S": 20}[kind] * (1, 2.5, 4.5)[level]
            if int(r["startGold"]) < 60 and not any(map(can_evolve, towers)):
                idle += 1
        for cmd in r["commands"].split():
            if cmd.startswith("+"):
                towers[int(cmd[1:])-1][1] += 1
                early["upgrade"].append(w)
            elif cmd[0].islower():
                towers[0][0] = cmd[0]
                early["evolution"].append(w)
            else:
                towers.append([cmd[0], 0])
                early["buy"].append(w)
    return dict(noCommand=skipped, noPurchase=idle,
                **{k: min(v) if v else "" for k, v in early.items()})


def summary(label, run):
    end = run[-1]
    leak = first(run, "leaks")
    spent = sum(int(r["startGold"]) - int(r["remaining"]) for r in run)
    return dict(variant=label, **{k: end[k] for k in KEY}, win=int(end["phase"] == "Victory"),
                stars=int(end["stars"]), hp=end["hp"], firstLeak=int(leak["wave"]) if leak else 0,
                enemyAtTickHP=leak["leaks"].split()[0] if leak else "", spent=spent,
                beforeFight=int(end["remaining"]), endGold=int(end["endGold"]), tick=int(end["tick"]),
                casts=sum(len(r["casts"].split()) for r in run), hits=sum(int(r["hits"]) for r in run),
                peak=max(int(r["peak"]) for r in run), **economy(run))


def stats(runs):
    ticks = sorted(r["tick"] for r in runs)
    return dict(starts=len(runs), wins=sum(r["win"] for r in runs), perfect=sum(r["stars"] == 3 for r in runs),
                early=sum(1 <= r["firstLeak"] <= 3 for r in runs), median=round(median(ticks)/30, 2),
                p90=round(ticks[math.ceil(.9*len(ticks))-1]/30, 2), peak=max(r["peak"] for r in runs),
                **{k: round(median(values), 1) if values else "" for k in (
                    "spent", "beforeFight", "endGold", "casts", "buy", "upgrade", "evolution")
                   for values in [[r[k] for r in runs if r[k] != ""]]},
                idle=sum(r["noPurchase"] for r in runs), skipped=sum(r["noCommand"] for r in runs))


def check_candidate():
    # Сравниваем все волны и команды, включая контроль, с выбранным опытом для каждой карты.
    final = read(LOGS / "final.csv.gz")
    for m, label in enumerate("refine refine rev late refine mixed refine steady alt mixed".split(), 1):
        variant = read(LOGS / (label + ".csv.gz"))
        assert [x for x in final if int(x["map"]) == m] == [x for x in variant if int(x["map"]) == m], m
    old = read(HERE / "base-prices.csv")
    new = read(HERE / "prices.csv")
    for row in old + new:
        del row["id"]
    assert old == new
    for name, count in (("schedule.csv", 91), ("base-schedule.csv", 62)):
        rows = read(HERE / name)
        assert len({(r["map"], r["wave"]) for r in rows}) == count
        if "--compare" in sys.argv and name == "schedule.csv":
            assert rows == read(SCRATCH / name)
            assert read(HERE / "prices.csv") == read(SCRATCH / "prices.csv")


def main():
    trial = validate_trial()
    check_candidate()
    variants = ["base-run", "trial", "final", "decisions"]
    variants += sorted({r["variant"] for r in read(LOGS / "inputs.csv.gz")} - {"trial"})
    records, metrics, factors = [], [], []
    for name in variants:
        current = [summary(name, b) for b in battles(name)]
        if name in variants[:4]:
            records.extend(current)
        waves = schedules(name, trial) if name in variants[:3] else None
        for (m, s), rows in groupby(current, lambda r: (int(r["map"]), r["series"])):
            if name == "decisions":
                continue
            result = dict(variant=name, map=m, series=s, **stats(list(rows)))
            assert result["starts"] == (132 if s == "grid" else 72)
            if waves:
                metrics.append(dict(**result, **timing(waves[m])))
            factors.append(result)
    assert len(metrics) == 60
    write("metrics.csv", metrics)
    write("factors.csv", factors)
    trace = io.StringIO()
    writer = csv.DictWriter(trace, list(records[0]), lineterminator="\n")
    writer.writeheader()
    writer.writerows(records)
    (LOGS / "summary.csv.gz").write_bytes(gzip.compress(trace.getvalue().encode(), mtime=0))
    for label in variants[:3]:
        for tag in ("grid", "hold"):
            data = [r for r in records if r["variant"] == label and r["series"] == tag]
            print(label, tag, stats(data))
            if tag == "grid":
                print(Counter(r["plan"] for r in data if r["stars"] == 3))
    print("Trials and cooldowns OK")


if __name__ == "__main__":
    main()
