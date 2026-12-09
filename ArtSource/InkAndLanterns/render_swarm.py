"""Рисует три кадра духа роя из оригинальных векторных контуров."""

import argparse
from pathlib import Path
from random import Random

from PIL import Image, ImageDraw

SIZE = (192, 192)
SCALE = 3
INK = "#30243b"


def draw_frame(frame):
    image = Image.new("RGBA", (SIZE[0] * SCALE, SIZE[1] * SCALE))
    pen = ImageDraw.Draw(image)

    def shape(fill, points, outline=INK, width=4):
        pixels = [(x * SCALE, y * SCALE) for x, y in points]
        pen.polygon(pixels, fill=fill)
        if outline:
            pen.line(pixels + pixels[:1], fill=outline, width=width * SCALE, joint="curve")

    def accent(fill, *points):
        shape(fill, points, outline=None)

    # Согнутые лапы и низко волочащийся плащ держат силуэт у земли.
    shape("#58405f", [(72,79),(119,82),(142,109),(177,134),(155,150),(129,139),
                     (118,151),(94,145),(72,156),(49,144),(22,157),(42,122)])
    accent("#926078", (27,152),(50,133),(67,106),(72,139),(54,145))
    accent("#ab735f", (140,116),(166,134),(151,141),(140,133))
    for x, offset, sign in ((66, (0, 7, -9)[frame], -1), (119, (1, -8, 7)[frame], 1)):
        shape("#634b6e", [(x-12,128),(x+18,125),(x+16,152+offset),
                          (x+24*sign,168+offset),(x+11*sign,175+offset),(x-12,160+offset)])
        accent("#cc8e7c", (x-7,150+offset),(x+13,148+offset),
               (x+8,158+offset),(x-8,157+offset))

    # Раздвоенная маска слоновой кости с тёплыми прорезями и тёмными сколами.
    shape("#594064", [(47,83),(37,57),(43,20),(70,56),(93,49),(111,55),(145,14),
                     (151,64),(140,93),(132,121),(108,138),(81,135),(57,119)], width=6)
    shape("#f2d8ab", [(45,34),(68,64),(89,58),(108,63),(142,28),(143,58),
                     (132,81),(136,97),(117,119),(104,130),(95,114),(78,131),(62,116),
                     (56,95),(53,72)], width=5)
    accent("#c18b7e", (49,44),(58,73),(72,89),(69,108),(78,126),(64,113),(58,93))
    accent("#cd9a81", (138,46),(139,61),(129,81),(131,98),(116,116),(104,125),(112,104))
    accent("#fff0c8", (55,65),(67,72),(88,64),(106,69),(121,59),(114,78),(88,77),(72,84))
    shape(INK, [(62,86),(86,90),(91,102),(78,106),(68,98)])
    shape(INK, [(105,89),(128,82),(121,97),(110,103),(102,100)])
    accent("#ec9962", (68,89),(82,93),(85,98),(76,100))
    accent("#ffbe6e", (108,92),(122,87),(118,95),(109,98))
    accent("#a36368", (91,70),(100,72),(104,81),(95,88),(89,79))

    image = image.resize(SIZE, Image.Resampling.LANCZOS)
    grain = Random(6105)
    pixels = image.load()
    for y in range(SIZE[1]):
        for x in range(SIZE[0]):
            noise = grain.randint(-6, 6)
            *rgb, alpha = pixels[x, y]
            if alpha:
                pixels[x, y] = tuple(max(0, min(255, channel + noise)) for channel in rgb) + (alpha,)
    return image


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output_dir", type=Path)
    output = parser.parse_args().output_dir
    output.mkdir(parents=True, exist_ok=True)
    for frame in range(3):
        draw_frame(frame).save(output / f"SwarmStride{frame}.png")


if __name__ == "__main__":
    main()
