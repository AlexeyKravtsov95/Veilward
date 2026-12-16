#!/bin/bash
set -euo pipefail
export PYTHONDONTWRITEBYTECODE=1
a=ArtSource/InkAndLanterns
target=Assets/_Game/Art/Sprites/InkAndLanterns
out=$(mktemp -d)
python3 "$a/prepare_sprites.py" --family enemies --check
python3 "$a/prepare_sprites.py" --family enemies --check-rgba
python3 "$a/prepare_sprites.py" --family enemies --check-hashes
python3 "$a/prepare_sprites.py" --check-hashes
for family in swarm flyer armored_shade; do
    python3 "$a/render_$family.py" "$out"
done
test "$(find "$out" -name '*.png' |wc -l)" -eq 9
for file in "$out"/*.png; do
    cmp "$file" "$target/$(basename "$file")"
    echo "matched $(basename "$file")"
done
git diff --exit-code 7ff55c45 -- "$target"/*Stride*.png.meta Packages ProjectSettings/ProjectVersion.txt
python3 - <<'PY'
import json,subprocess
from pathlib import Path
src = Path("ArtSource/InkAndLanterns/delivery_hashes.json")
old = json.loads(subprocess.check_output(["git","show","7ff55c45:"+str(src)]))["sprites"]
new = json.loads(src.read_bytes())["sprites"]
assert {k:v for k,v in old.items() if "Stride" not in k} == {k:v for k,v in new.items() if "Stride" not in k}
assert set(new) - set(old) == {f"{name}Stride{i}.png" for name in ("Flyer","Swarm") for i in range(3)}
print("Non-enemy entries unchanged:",sum("Stride" not in k for k in old))
PY
