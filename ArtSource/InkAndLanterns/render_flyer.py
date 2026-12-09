"""Рисует три фазы взмаха крыльев Летуна из оригинальных контуров."""

import argparse
from pathlib import Path

from PIL import Image, ImageDraw

SIZE = 192
SCALE = 3
INK = "#263451"


def draw_frame(frame):
    image = Image.new("RGBA", (SIZE * SCALE, SIZE * SCALE))
    pen = ImageDraw.Draw(image)

    def shape(fill, points, outline=INK, width=4):
        pixels = [(x * SCALE, y * SCALE) for x, y in points]
        pen.polygon(pixels, fill=fill)
        if outline:
            pen.line(pixels + pixels[:1], fill=outline, width=width * SCALE, joint="curve")

    def accent(fill, *points):
        shape(fill, points, None)

    wingtip = (60, 16, 110)[frame]
    wingback = (117, 84, 150)[frame]

    # Серповидные крылья меняют силуэт на взмахе: перепонки остаются широкими у корпуса.
    for side in (-1, 1):
        skew = 12 if side == -1 else 0

        def wing(fill, points, outline=INK):
            shape(fill, [(96 + side * x, y + skew) for x, y in points], outline)

        wing("#3f6285", [(14, 89), (32, wingtip + 15), (69, wingtip + 4), (86, wingtip),
                         (77, wingback), (62, wingback - 11), (46, wingback + 6), (31, 123), (13, 118)])
        wing("#6bd1d7", [(25, 99), (41, wingtip + 19), (76, wingtip + 8),
                         (67, wingback - 10), (51, wingback - 19), (36, 110)], None)
        wing("#c5eee0", [(31, 99), (46, wingtip + 19), (72, wingtip + 10),
                         (59, wingtip + 23), (46, 102)], None)

    # Узкая маска и лента вместо ног сохраняют воздушный силуэт даже при сведённых крыльях.
    drift = (0, 10, -8)[frame]
    shape("#48698f", [(80, 107), (112, 107), (108, 139), (84 + drift, 154),
                       (69 + drift, 171), (78 + drift, 152), (88, 130)])
    accent("#7bded7", (84, 118), (102, 120), (98, 137), (74 + drift, 162), (87, 136))
    shape("#406388", [(74, 82), (69, 70), (72, 53), (87, 67), (107, 67), (121, 55),
                       (123, 80), (118, 102), (103, 119), (87, 119), (75, 106)])
    shape("#e5f4dd", [(79, 76), (89, 73), (108, 73), (116, 78), (113, 99),
                       (101, 111), (91, 112), (81, 102)])
    accent("#64aab3", (81, 95), (92, 102), (108, 98), (101, 108), (92, 110))
    accent(INK, (83, 87), (94, 90), (93, 96), (86, 94))
    accent(INK, (101, 90), (112, 85), (110, 93), (102, 96))
    return image.resize((SIZE, SIZE), Image.Resampling.LANCZOS)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output_dir", type=Path)
    output = parser.parse_args().output_dir
    output.mkdir(parents=True, exist_ok=True)
    for frame in range(3):
        draw_frame(frame).save(output / f"FlyerStride{frame}.png")


if __name__ == "__main__":
    main()
