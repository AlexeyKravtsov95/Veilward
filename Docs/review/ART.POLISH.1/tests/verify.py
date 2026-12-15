"""Проверка AP1 из корня проекта, исходная версия должна быть в Git."""
from pathlib import Path
import io
import json
import re
import subprocess
from PIL import Image, ImageChops

def original(path):
    return subprocess.check_output(["git", "show", "e09a9fc2:" + path])

atlas = "Assets/_Game/Art/UI/InkAndLanterns/InkUi.png"
meta = atlas + ".meta"
slices = "ArtSource/UI/InkAndLanterns/slices.json"
cells = json.loads(Path(slices).read_text())
assert len(cells) == 31 and cells[:-1] == json.loads(original(slices))
keys = ["Stone", "Heart", "Warden", "CrackBadge", "FractureBadge"]
assert cells[-1]["name"] == keys[-1]

def identifiers(data):
    return re.findall(rb"^      name: (.+?)\n.*?^      internalID: ([-0-9]+)", data, re.S | re.M)

data = Path(meta).read_bytes()
assert data.splitlines()[1] == original(meta).splitlines()[1]
ids = identifiers(data)
assert ids[:-1] == identifiers(original(meta))
assert len(set(i for _, i in ids)) == len(cells)
assert set(k.decode() for k, _ in ids) == {cell["name"] for cell in cells}

current = Image.open(atlas)
assert current.mode == "RGBA" and current.size == (1024, 512)
diff = ImageChops.difference(Image.open(io.BytesIO(original(atlas))), current)
for cell in cells:
    if cell["name"] not in keys:
        continue
    x, w, h = cell["x"], cell["width"], cell["height"]
    y = current.height - cell["y"] - h
    rect = (x, y, x + w, y + h)
    assert diff.crop(rect).getbbox(alpha_only=False)
    alpha = current.crop(rect).getchannel("A")
    bounds = alpha.point(lambda a: 255 if a >= 128 else 0).getbbox()
    left, top, right, bottom = bounds
    assert min(left, top, w - right, h - bottom) >= 2
    print(cell["name"], "alpha >= 128:", bounds, "size", right - left, bottom - top)
    diff.paste(0, rect)
assert not diff.getbbox(alpha_only=False)
print("PASS: original atlas GUID, 30 prior fileIDs and slices, 26 unchanged sprites, 5 updated regions")
