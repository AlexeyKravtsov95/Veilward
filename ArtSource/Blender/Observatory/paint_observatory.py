"""Собирает два атласа BaseColor с зерном из мастера каменной дороги."""
from pathlib import Path
from random import Random

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parents[3]
OUTPUT = ROOT / "Assets/_Game/Art/Textures/Battlefield"
MASTER = ROOT / "ArtSource/InkAndLanterns/Battlefield/Masters/BroadFlagstoneRoad.jpg"
STONE = Image.open(MASTER).convert("L")
# Полосовой фильтр сохраняет зерно кисти без оттенка песчаника.
STONE = ImageChops.subtract(STONE.filter(ImageFilter.GaussianBlur(1.2)),
                            STONE.filter(ImageFilter.GaussianBlur(19)), offset=128)
SIZE = (1024, 512)
OUTLINE = ((-2.08, -.64), (-1.81, -.97), (1.81, -.97), (2.08, -.64),
           (2.08, .64), (1.81, .97), (-1.81, .97), (-2.08, .64))


def tint(color, change):
    return tuple(max(0, min(255, channel + change)) for channel in color)


def grain(image, strength):
    strokes = ImageOps.fit(STONE, image.size, Image.Resampling.BICUBIC)
    bands = [ImageChops.add(channel, strokes, scale=1, offset=-128) for channel in image.split()]
    return Image.blend(image, Image.merge("RGB", bands), strength)


def paint_terrace():
    rng = Random(5901)
    atlas = Image.new("RGB", SIZE, (66, 75, 74))
    field = Image.new("RGB", SIZE, (60, 73, 73))
    brush = ImageDraw.Draw(field)
    # Два широких ряда оставляют спокойную каменную поверхность под тремя
    # свободными метками. Поперечные швы проходят между проекциями меток.
    rows = (2, 57, 139, 205, 249, 333, 386)
    palette = ((93, 107, 108), (88, 101, 103), (101, 111, 107),
               (87, 102, 106), (94, 109, 111), (101, 110, 106))
    for row, (lower, upper) in enumerate(zip(rows, rows[1:])):
        mark_course = row in (1, 4)
        joints = [-160 + (row % 2) * 78] + [
            n * 157 + (row % 2) * 78 + rng.randint(-23, 23) for n in range(7)
        ] + [1150]
        for left, right in zip(joints, joints[1:]):
            color = rng.choice(palette)
            if mark_course:
                color = tint(color, -32)
            skew = rng.randint(-9, 9)
            mid = (left + right) // 2
            bump = rng.randint(-3, 5)
            poly = ((left + 3, lower + 4), (mid, lower + 2 + bump),
                    (right - 6, lower + 4), (right + skew - 3, upper - 7),
                    (right + skew - 9, upper - 3), (left + skew + 5, upper - 3))
            brush.polygon(poly, fill=color)
            brush.line(poly[:3], fill=tint(color, 12 if mark_course else 18), width=3)
            brush.line(poly[2:5], fill=tint(color, -18), width=4)
            brush.line((poly[-1], poly[0]), fill=tint(color, 12), width=3)
            for _ in range(13):
                x = rng.randint(left + 15, max(left + 15, right - 28))
                y = rng.randint(lower + 10, upper - 12)
                brush.line((x, y, x + rng.randint(8, 24), y - rng.randint(0, 3)),
                           fill=tint(color, rng.choice((-8, -4, 5, 9))), width=rng.choice((1, 2, 3)))
            if rng.randrange(3) == 0:
                x = right - 28
                brush.line((x, upper - 4, x - 12, upper - 13, x - 25, upper - 17),
                           fill=tint(color, -24), width=2)

    brush = ImageDraw.Draw(atlas)
    # Пояс кромки складывается из серых граней, тёмного шва и блика на фаске.
    for scale, color in ((1.046, (58, 68, 67)), (1.004, (73, 85, 82)), (.989, (133, 140, 123)),
                         (.970, (113, 125, 114)), (.901, (99, 114, 106)), (.875, (67, 83, 80))):
        brush.polygon([terrace_pixel(x * scale, z * scale) for x, z in OUTLINE], fill=color)
    for index, (x, z) in enumerate(OUTLINE):
        xx, zz = OUTLINE[(index + 1) % len(OUTLINE)]
        seams = max(1, round(((xx - x) ** 2 + (zz - z) ** 2) ** .5 / .43))
        for step in range(seams):
            progress = step / seams
            px, pz = x + (xx - x) * progress, z + (zz - z) * progress
            brush.line((terrace_pixel(px * .884, pz * .884), terrace_pixel(px * 1.025, pz * 1.025)),
                       fill=(66, 82, 77), width=3)
    mask = Image.new("L", SIZE)
    ImageDraw.Draw(mask).polygon([terrace_pixel(x * .857, z * .857) for x, z in OUTLINE], fill=255)
    atlas.paste(field, mask=mask)
    brush.rectangle((0, 400, 1024, 511), fill=(74, 88, 85))
    brush.rectangle((0, 416, 1024, 433), fill=(117, 129, 117))
    brush.rectangle((0, 434, 1024, 450), fill=(99, 112, 103))
    brush.rectangle((0, 478, 1024, 489), fill=(55, 71, 68))
    for x in range(16, 1024, 44):
        brush.line((x, 417, x - 3, 441, x + 1, 477), fill=(55, 70, 67), width=3)
        brush.line((x + 3, 419, x + 1, 462), fill=(127, 136, 122), width=2)
    return grain(atlas, .77)


def terrace_pixel(x, z):
    return (512 + 464 * x / 2.08, 190 - 161 * z / .97)


def paint_armillary():
    atlas = Image.new("RGB", SIZE, (68, 80, 78))
    brush = ImageDraw.Draw(atlas)
    # Каждая полоса — образец оттенка. Отступ около области выборки
    # помогает сохранить разницу между сплавами на mip-уровнях.
    swatches = ((72, 81, 80), (91, 106, 105), (120, 133, 126), (146, 151, 129),
                (86, 62, 47), (143, 102, 59), (190, 146, 78), (230, 185, 107),
                (49, 80, 79), (72, 115, 107), (120, 148, 129), (204, 166, 112))
    for index, color in enumerate(swatches):
        y = 124 + index * 32
        brush.rectangle((0, y, 1024, y + 31), fill=color)
        brush.line((0, y + 8, 1024, y + 8), fill=tint(color, -9), width=3)
        brush.line((0, y + 22, 1024, y + 22), fill=tint(color, 9), width=2)

    for y, colors in (
        (6, ((116, 75, 48), (189, 140, 72), (233, 190, 109), (100, 63, 39))),
        (64, ((95, 78, 53), (151, 128, 78), (205, 165, 92), (79, 58, 44))),
    ):
        dark, base, glint, etched = colors
        brush.rectangle((0, y, 1024, y + 51), fill=dark)
        brush.rectangle((16, y + 6, 1008, y + 43), fill=base)
        brush.line((16, y + 7, 1008, y + 7), fill=glint, width=3)
        brush.line((16, y + 42, 1008, y + 42), fill=glint, width=2)
        for i in range(48):
            x = round(24 + (i + .5) * 976 / 48)
            large = i % 4 == 0
            brush.line((x, y + 13, x, y + (35 if large else 24)), fill=etched, width=4 if large else 2)
            if large:
                brush.ellipse((x - 3, y + 34, x + 3, y + 40), fill=glint)
        for i in range(14):
            x = i * 73 + 19
            brush.line((x, y + 40, x + 28, y + 38), fill=glint, width=1)

    return grain(atlas, .58)


if __name__ == "__main__":
    for asset, resolution, atlas in (("Terrace", 1024, paint_terrace()), ("Armillary", 512, paint_armillary())):
        if asset == "Armillary":
            atlas = atlas.resize((512, 512), Image.Resampling.LANCZOS)
        atlas.save(OUTPUT / f"Environment_Observatory{asset}_BaseColor_{resolution}.png", optimize=True)
