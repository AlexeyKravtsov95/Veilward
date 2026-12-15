"""Проверка данных MAP.FIX.1 из каталога отчёта. Нужен Python 3 и ffprobe."""
import csv
import gzip
import hashlib
import json
import subprocess
from pathlib import Path

root = Path(__file__).resolve().parent


def read(path):
    reader = gzip.open if path.suffix == ".gz" else open
    with reader(path, "rt", encoding="utf-8") as file:
        return list(csv.DictReader(file))


def cells(path):
    return {(r["x"], r["z"]) for r in read(path) if r["kind"] == "cell"}


def check_field(path, row):
    old, new = cells(path / "before.csv"), cells(path / "map.csv")
    assert [len(old), len(new), len(new - old), len(old - new)] == [
        int(row[k]) for k in ("old", "new", "added", "removed")]
    pairs = sum((str(int(x) + dx), str(int(z) + dz)) in new
                for x, z in new for dx, dz in ((1, 0), (0, 1)))
    assert pairs == int(row["pairs"])
    edges = read(path / "edges.csv.gz")
    assert len(edges) == int(row["rays"]) == 9 * int(row["cells"])
    assert len({(r["x"], r["z"], r["dx"], r["dz"]) for r in edges}) == len(edges)
    for r in edges:
        assert (r["x"], r["z"]) == (r["hitX"], r["hitZ"])
        assert (r["state"] == "Available") == ((r["x"], r["z"]) in new)
    touches = read(path / "touch.csv")
    assert {(r["x"], r["z"]) for r in touches} == new
    assert len({r["reselectedId"] for r in touches}) == len(touches) == len(new)
    for r in touches:
        assert r["x"] == r["selectedX"] == r["rootX"]
        assert r["z"] == r["selectedZ"] == r["rootZ"]
    assert (path / "before-scene.txt").read_text().split(" ", 1)[1] == (
        path / "scene.txt").read_text().split(" ", 1)[1]


def check_movie(path, row):
    media = subprocess.check_output([
        "ffprobe", "-v", "error", "-of", "json", "-show_streams", str(path / "motion.mp4")])
    stream, = json.loads(media)["streams"]
    height = 720 if row["aspect"] == "20x9" else 1000
    assert (stream["width"], stream["height"]) == (1600, height)
    assert stream["codec_name"] == "h264" and stream["avg_frame_rate"] == "10/1"
    assert int(stream["nb_frames"]) == sum(int(row[k]) for k in ("frames1", "frames2", "bossframes"))


def check_motion():
    traces = read(root / "traces.csv")
    assert len(traces) == 40
    for t in traces:
        path = root / "20x9" / t["mission"] / ("road" + t["speed"] + ".csv.gz")
        data = gzip.decompress(path.read_bytes())
        assert t["before"] == t["after"] == t["transform"] == hashlib.sha256(data).hexdigest()
        assert len(data.splitlines()) == int(t["rows"]) + 1
    for i in range(1, 11):
        def points(speed):
            records = read(root / "20x9" / str(i) / f"road{speed}.csv.gz")
            return {(r["tick"], r["id"]): (r["distance"], r["x"], r["z"])
                    for r in records if int(r["tick"]) % 2 == 0}
        assert points(1) == points(2)


def balance(path, series):
    rows = [r for r in read(path) if r["series"] in series and r["phase"] in ("Defeat", "Victory")]
    return len(rows), sum(r["phase"] == "Victory" for r in rows), sum(r["stars"] == "3" for r in rows)


if __name__ == "__main__":
    metrics = read(root / "metrics.csv")
    assert {(r["aspect"], int(r["mission"])) for r in metrics} == {
        (a, i) for a in ("20x9", "16x10") for i in range(1, 11)}
    assert len(metrics) == 20
    for r in metrics:
        folder = root / r["aspect"] / r["mission"]
        check_field(folder, r)
        check_movie(folder, r)
    check_motion()
    reference = root.parent / "HYBRID.3" / "data"
    assert balance(reference / "attribution.csv", {"choice"}) == (1320, 1320, 1239)
    assert balance(root / "attribution.csv.gz", {"choice"}) == (1320, 1320, 1211)
    assert balance(root / "grid-ranking.csv.gz", {"choice"}) == (1320, 1320, 1287)
    assert balance(reference / "holdout.csv", {"turn", "fringe"})[:2] == (720, 552)
    assert balance(root / "holdout.csv.gz", {"turn", "fringe"})[:2] == (720, 451)
    print("MAP.FIX.1 PASS · 20 полей и роликов, 40 трасс, 5 серий баланса")
