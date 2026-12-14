"""Сверка геометрии, результатов касаний и эталонной экономики из корня репозитория."""
import csv
from pathlib import Path
from statistics import median
import sys


def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as file:
        return list(csv.DictReader(file))


def pick(path):
    return [r for r in rows(path) if r["map"] in ("1", "2", "4")
            and r["series"] == "choice" and r["choice"] == "lantern_gift"
            and r["plan"] == "GSGSGSGSGS" and r["position"] == "0" and r["cast"] == "120"]


def require(condition, label):
    if not condition:
        raise ValueError(label)


root = Path(sys.argv[1] if len(sys.argv) > 1 else "Docs/review/MAP.REWORK.1")
replay = Path(sys.argv[2] if len(sys.argv) > 2 else "TestResults/HYBRID.3/replay/attribution.csv")
reference = Path("Docs/review/HYBRID.3/data/attribution.csv")
actual = pick(replay)
require(actual == pick(reference), "HYBRID.3 mismatch")
for n, count in (("1", 8), ("2", 6), ("4", 6)):
    waves = [r for r in actual if r["map"] == n]
    require([int(w["wave"]) for w in waves] == list(range(1, count + 1)), n)
    last = waves[-1]
    require(last["phase"] == "Victory" and last["stars"] == "3", n)
    print("map", n, count, "waves match", *(last[k] for k in ("phase", "stars", "hp", "endGold", "tick")))

stats = []
for aspect in ("20x9", "16x10"):
    base, revised = (root / phase / aspect for phase in ("before", "after"))
    for n, count in (("1", 81), ("2", 15), ("4", 15)):
        for f in ("map.csv", "touch.csv", "scene.txt"):
            require((base / n / f).read_bytes() == (revised / n / f).read_bytes(), str(revised / n / f))
        cells = {(r["x"], r["z"]) for r in rows(base / n / "map.csv") if r["kind"] == "cell"}
        taps = rows(revised / n / "touch.csv")
        require(len(taps) == len(cells) == count, n)
        require(cells == {(r["x"], r["z"]) for r in taps}, n)
        for t in taps:
            require(t["x"] == t["selectedX"] == t["rootX"] and t["z"] == t["selectedZ"] == t["rootZ"], t)
        print(aspect, n, "camera/light, anchors, path, input and towers match", count)
        for folder in (base, revised):
            sample = rows(folder / n / "render.csv")
            require(len(sample) == 10, "missing frames")
            stats.append(dict(aspect=aspect, map=n, phase=folder.parent.name,
                              **{k: median(int(r[k]) for r in sample) for k in sample[0]}))
    for control in ("3", "5"):
        a, b = [d / control / "start.jpg" for d in (base, revised)]
        print(aspect, control, "byte-identical" if a.read_bytes() == b.read_bytes() else "inspect animated pixels")

for name, data in (("waves", actual), ("metrics", stats)):
    with (root / (name + ".csv")).open("w", newline="") as output:
        writer = csv.DictWriter(output, fieldnames=data[0].keys(), lineterminator="\n")
        writer.writeheader()
        writer.writerows(data)
