"""Сбор журналов из TestResults. Запускать после всех прогонов, из корня проекта."""
import gzip
import re
from pathlib import Path
from subprocess import check_call

root = Path("TestResults/Bal91")
out = Path(__file__).parent
for name in ("data", "tests", "20x9", "16x10"):
    (out / name).mkdir(exist_ok=True)


def save(path, data):
    path.write_bytes(gzip.compress(data, compresslevel=9, mtime=0))


for name in ("Base Trial Factors Tempo Rev Refine Late Seal Tail Armor Candidate "
             "Write Read Menu Transitions EditMode PlayMode").split():
    source = root / (name + ".xml")
    check_call(["python3", "Scripts/verify_unity_test_results.py", source])
    save(out / "tests" / (name + ".xml.gz"), re.sub(rb"/Users/[^/\s<>]+", b"/Users/USER", source.read_bytes()))
(out / "tests/static.txt").write_bytes((root / "static.txt").read_bytes())

for name in ("schedule", "prices"):
    for prefix in ("", "base/"):
        path = root / prefix / (name + ".csv")
        (out / (("base-" if prefix else "") + path.name)).write_bytes(path.read_bytes())

inputs = sorted((root / "input").glob("*.csv"))
data = ["variant,map,groups,speed,regular,swarm,bonus,blessingAfter,health"]
for path in inputs:
    data.extend(path.stem + "," + line for line in path.read_text().splitlines())
save(out / "data/inputs.csv.gz", ("\n".join(data) + "\n").encode())
for name in ["base-run", "final", "decisions"] + [path.stem for path in inputs]:
    path = root / (name + ".csv")
    save(out / "data" / (path.name + ".gz"), path.read_bytes())

frames = list((root / "screens").glob("*/*.png"))
assert len(frames) == 104
for path in frames:
    check_call(["cwebp", "-quiet", "-q", "87", "-m", "5", path, "-o",
                out / path.parent.name / (path.stem + ".webp")])
