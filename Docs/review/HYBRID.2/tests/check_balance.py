"""Сверить опубликованные CSV HYBRID.2, запустив python3 без -O."""
import csv
from collections import Counter, defaultdict
from pathlib import Path

root = Path(__file__).resolve().parents[1]
data = root / "data"


def read(path):
    with path.open(encoding="utf-8") as file:
        return list(csv.DictReader(file))


def games(path):
    runs = defaultdict(list)
    for row in read(path):
        key = row["plan"], int(row["position"]), int(row["cast"])
        runs[key].append(row)
    for key, waves in runs.items():
        assert [int(r["wave"]) for r in waves] == list(range(1, len(waves) + 1)), (path, key)
        assert waves[-1]["phase"] in ("Victory", "Defeat"), (path, key)
        assert all(int(r["remaining"]) >= 0 for r in waves), (path, key)
    return runs


def count(runs):
    finals = [waves[-1] for waves in runs]
    return (len(finals), sum(r["phase"] == "Victory" for r in finals),
            sum(r["stars"] == "3" for r in finals))


if not __debug__:
    raise RuntimeError("Run without -O")

for name in ("isolated.csv", "isolated-waves.csv"):
    assert (root / "before" / name).read_bytes() == (data / name).read_bytes(), name
moves = read(data / "isolated.csv")
assert Counter(r["phase"] + r["stars"] for r in moves) == {"Victory3": 30, "Victory2": 4, "Defeat0": 2}
assert sum(r["controlPosition"] != "0" for r in moves) == 3
sanctuary = games(data / "sanctuary.csv")
for plan in ("GTGGSSGGS", "GSGSGSGSG", "FTG1GGSS", "FTeGSGGGG"):
    last = sanctuary[plan, 0, 0][-1]
    assert (last["hp"], last["stars"], last["phase"]) == ("20", "3", "Victory")
print("Sanctuary 4/4, P2.1 36/36")

prices = {95: ((64, 37, 32), (64, 46, 38)), 110: ((64, 37, 32), (64, 46, 38)),
          130: ((64, 36, 32), (64, 46, 35))}
for price, expected in prices.items():
    runs = games(data / f"price-{price}.csv")
    assert len(runs) == 128
    for cast, result in zip((0, 150), expected):
        assert count(v for k, v in runs.items() if k[2] == cast) == result
    print(price, expected)

targets = read(data / "targets.csv")
assert len(targets) == 30 and all(row["spent"] == "190" for row in targets)
probes = {(r["family"], int(r["count"]), int(r["armor"])): r for r in targets}
assert len(probes) == 30
for armor, delta in [(0, 0), (5, 78), (10, 0)]:
    assert int(probes["magma", 1, armor]["ally"]) - int(probes["unbroken", 1, armor]["ally"]) == delta
assert int(probes["wildfire", 8, 0]["damage"]) - int(probes["steam", 8, 0]["damage"]) == 94
print("Matched probes 30/30")

for group, expected in [("smoke", (280, 280, 247)), ("expanded", (160, 154, 134))]:
    paths = sorted(data.glob(group + "-*.csv"))
    assert len(paths) == 10
    all_runs = []
    for path in paths:
        runs = list(games(path).values())
        assert len(runs) == expected[0] // 10
        assert count(runs)[1] > 0
        if group == "expanded":
            for run in runs:
                assert any({"w1", "m1"}.intersection(r["commands"].split()) for r in run)
                last = run[-1]
                if last["phase"] == "Defeat":
                    assert path.stem == "expanded-LastSeal" and "rift-warden@" in last["leaks"]
        all_runs.extend(runs)
    assert count(all_runs) == expected
    print(group, expected)
