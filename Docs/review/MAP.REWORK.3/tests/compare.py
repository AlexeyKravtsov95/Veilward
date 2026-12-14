"""Сверка записей Play Mode и контрольных строк HYBRID.3. Запускать из корня."""
import csv
from pathlib import Path
from statistics import median
import sys


def read(path):
    with path.open(encoding="utf-8-sig", newline="") as src:
        return list(csv.DictReader(src))


def write(path, data):
    with path.open("w", newline="") as dst:
        writer = csv.DictWriter(dst, data[0].keys(), lineterminator="\n")
        writer.writeheader()
        writer.writerows(data)


def require(ok, label):
    if not ok:
        raise ValueError(label)


def pick(path):
    choice = {"8": "pact", "9": "lantern_gift", "10": "resolve"}
    return [r for r in read(path) if r["series"] == "choice" and r["plan"] == "GSGSGSGSGS"
            and r["position"] == "0" and r["cast"] == "120" and choice.get(r["map"]) == r["choice"]]


def blocks(t):
    # Один блок ASTC 6×6 занимает 16 байт. Учитываем неполные блоки каждого mip.
    require(t["android"] == "ASTC_6x6", t)
    w, h = int(t["width"]), int(t["height"])
    return sum(((max(1, w >> i) + 5) // 6) * ((max(1, h >> i) + 5) // 6) * 16
               for i in range(int(t["mips"])))


root = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("Docs/review/MAP.REWORK.3")
replay = Path(sys.argv[2]) if len(sys.argv) > 2 else root / "after/waves.csv"
if len(sys.argv) > 3:
    write(root / "before/waves.csv", pick(Path(sys.argv[3])))
expected = pick(Path("Docs/review/HYBRID.3/data/attribution.csv"))
require(len(expected) == 18 and read(root / "before/waves.csv") == expected == pick(replay), "HYBRID.3")
for n in ("8", "9", "10"):
    waves = [r for r in expected if r["map"] == n]
    require([int(w["wave"]) for w in waves] == list(range(1, 7)), n)
    require(waves[-1]["phase"] == "Victory" and waves[-1]["stars"] == "3", n)
    print(n, "6 waves match", *(waves[-1][k] for k in ("hp", "kills", "endGold", "tick")))
if replay != root / "after/waves.csv":
    write(root / "after/waves.csv", pick(replay))

def overlap(path, height):
    # Верхняя оценка по прямоугольникам: сумма площадей минус их объединение.
    boxes = [[float(r[k]) for k in ("x0", "y0", "x1", "y1")] for r in read(path)]
    area = sum((x1-x0)*(y1-y0) for x0,y0,x1,y1 in boxes)
    xs = sorted({x for a,_,b,_ in boxes for x in (a,b)})
    union = 0
    for left,right in zip(xs, xs[1:]):
        end = 0
        for low,high in sorted((y,t) for x,y,r,t in boxes if x <= left and r >= right):
            union += (right-left)*max(0,high-max(low,end))
            end = max(end,high)
    return round((area-union)/(1600*height),3)


added_names = {a+b for a in ("Archive","Crimson","Seal") for b in ("Sky","Land")}
added_names.update({"ArchiveKeeper","CrimsonBastion","SealAltar"})
metrics = []
for aspect in ("20x9", "16x10"):
    base, revised = (root / phase / aspect for phase in ("before", "after"))
    for n, count in (("8", 8), ("9", 9), ("10", 13)):
        for f in ("map.csv", "touch.csv", "scene.txt"):
            require((base / n / f).read_bytes() == (revised / n / f).read_bytes(), str(revised / n / f))
        geo = read(base / n / "map.csv")
        cells = {(r["x"], r["z"]) for r in geo if r["kind"] == "cell"}
        taps = read(revised / n / "touch.csv")
        require(len(taps) == len(cells) == count, n)
        require(cells == {(r["x"], r["z"]) for r in taps}, n)
        require(len({t["reselectedId"] for t in taps}) == count, n)
        for t in taps:
            require(t["x"] == t["selectedX"] == t["rootX"] and t["z"] == t["selectedZ"] == t["rootZ"], t)
        print(aspect, n, "camera/light, anchors, path, input and towers match", count)
    for n in ("1", "8", "9", "10", "return"):
        for state in (("start", "combat") if n in ("8", "9", "10") else ("start",)):
            for folder in (base, revised):
                path = folder / n / state
                frames = read(path / "render.csv")
                require(len(frames) == 10 and all(int(f["gcBytes"]) >= 0 for f in frames), path)
                textures = read(path / "battlefield.csv")
                require(len(textures) == len({t["asset"] for t in textures}) > 0, path)
                new = [t for t in textures if Path(t["asset"]).stem in added_names]
                require(len(new) == (0 if folder == base else 9), path)
                metrics.append(dict(aspect=aspect, map=n, phase=folder.parent.name, state=state,
                                    overlap=overlap(path / "bounds.csv", 720 if aspect == "20x9" else 1000),
                                    loaded=len(textures), resident=sum(int(t["bytes"]) for t in textures),
                                    added=sum(int(t["bytes"]) for t in new), astc=sum(map(blocks, new)),
                                    **{k: median(int(f[k]) for f in frames) for k in frames[0]}))
if len(sys.argv) > 2:
    write(root / "metrics.csv", metrics)
else:
    require(read(root / "metrics.csv") == [{k: str(v) for k, v in r.items()} for r in metrics], "metrics")
print(len(metrics), "profile groups verified")

# Маски опираются на конкретные PNG. Смена содержимого под тем же именем требует новой обводки.
import hashlib
hashes = (root / "tests/round-2.sha256").read_text()
require((root / "tests/round-1.sha256").read_text() == hashes and len(hashes.splitlines()) == 50, "roundtrip")
for line in hashes.splitlines():
    digest, filename = line.split("  ", 1)
    if filename.endswith(".png"):
        require(hashlib.sha256(Path(filename).read_bytes()).hexdigest() == digest, filename)
print("Both rebuild manifests and the nine source images match")
