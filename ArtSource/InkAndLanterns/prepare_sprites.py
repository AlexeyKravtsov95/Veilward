"""Rebuild runtime sprite PNGs from the registered RGBA masters (Pillow 12.3)."""

import argparse
from collections import deque
from io import BytesIO
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

SOURCE = Path(__file__).resolve().parent
OUTPUT = SOURCE.parents[1] / "Assets/_Game/Art/Sprites/InkAndLanterns"
HEIGHT = 384
BELL_HEIGHT = 256
MARGIN = 12

# Inverse-warp control points for one extreme of the gait, in normalized canvas units.
# Each pair moves a point in the 3-by-3 interior of the sampling grid.
GAIT = {
    "Shade": (
        ((.018, -.003), (.007, .003), (0, .005)),
        ((.043, -.017), (.010, .010), (-.018, .022)),
        ((.052, -.008), (.039, -.025), (-.046, .035)),
    ),
    "Warden": (
        ((.010, -.004), (0, 0), (0, 0)),
        ((-.033, .019), (.002, .005), (.012, -.008)),
        ((-.051, -.018), (.022, .018), (-.025, -.024)),
    ),
}

# Roof edge in the left half of Flame3.png. Remove only the duplicate fox above it.
FLAME3_ROOF = (
    (0, 275), (240, 275), (267, 268), (300, 269), (335, 266),
    (363, 259), (396, 250), (441, 244), (468, 241), (482, 230),
    (503, 224), (531, 225), (552, 229), (565, 215), (585, 204),
    (609, 211), (646, 235), (887, 235),
)


def cutout(image):
    silhouette = image.getchannel("A").point(lambda value: 255 if value >= 72 else 0)
    x0, y0, x1, y1 = silhouette.getbbox()
    image = image.crop((x0 - 3, y0 - 3, x1 + 3, y1 + 3))
    image.putalpha(image.getchannel("A").point(lambda value: value if value >= 10 else 0))
    return image


def register(image, height=HEIGHT):
    image = cutout(image)
    scale = min((height - 2 * MARGIN) / image.height, (512 - 2 * MARGIN) / image.width)
    size = (round(image.width * scale), round(image.height * scale))
    resized = image.resize(size, Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (size[0] + 2 * MARGIN, height))
    canvas.paste(resized, (MARGIN, height - MARGIN - resized.height))
    return canvas


def _is_white_bg(r, g, b):
    return min(r, g, b) >= 240 and max(r, g, b) - min(r, g, b) <= 16


def extract_tide_cutouts(image):
    """Extract three isolated ink-outlined cutouts (Shrine, Bell, Spirit) from a white-matte master."""
    rgb = image.convert("RGB")
    w, h = rgb.size
    px = rgb.load()
    fg = bytearray(w * h)
    for y in range(h):
        row = y * w
        for x in range(w):
            r, g, b = px[x, y]
            if not _is_white_bg(r, g, b):
                fg[row + x] = 1

    visited = bytearray(w * h)
    objects = []
    for y in range(h):
        for x in range(w):
            idx = y * w + x
            if fg[idx] and not visited[idx]:
                queue = deque([(x, y)])
                visited[idx] = 1
                points = []
                bx0 = bx1 = x
                by0 = by1 = y
                while queue:
                    cx, cy = queue.popleft()
                    points.append((cx, cy))
                    if cx < bx0:
                        bx0 = cx
                    if cx > bx1:
                        bx1 = cx
                    if cy < by0:
                        by0 = cy
                    if cy > by1:
                        by1 = cy
                    for dy in (-1, 0, 1):
                        ny = cy + dy
                        if ny < 0 or ny >= h:
                            continue
                        nrow = ny * w
                        for dx in (-1, 0, 1):
                            if dx == 0 and dy == 0:
                                continue
                            nx = cx + dx
                            if 0 <= nx < w and fg[nrow + nx] and not visited[nrow + nx]:
                                visited[nrow + nx] = 1
                                queue.append((nx, ny))
                objects.append((len(points), (bx0, by0, bx1, by1), points))

    objects.sort(reverse=True)
    if len(objects) < 3:
        raise RuntimeError(f"Expected 3 isolated TIDE cutouts, found {len(objects)}")
    main = sorted(objects[:3], key=lambda item: (item[1][0] + item[1][2]) / 2)
    groups = [list(item[2]) for item in main]
    centers = [((item[1][0] + item[1][2]) / 2, (item[1][1] + item[1][3]) / 2) for item in main]
    for area, bbox, points in objects[3:]:
        if area < 5:
            continue
        cx = (bbox[0] + bbox[2]) / 2
        cy = (bbox[1] + bbox[3]) / 2
        nearest = min(range(3), key=lambda i: (cx - centers[i][0]) ** 2 + (cy - centers[i][1]) ** 2)
        groups[nearest].extend(points)

    results = []
    for points in groups:
        xs = [p[0] for p in points]
        ys = [p[1] for p in points]
        pad = 6
        x0, y0 = max(0, min(xs) - pad), max(0, min(ys) - pad)
        x1, y1 = min(w, max(xs) + pad + 1), min(h, max(ys) + pad + 1)
        cw, ch = x1 - x0, y1 - y0
        local_fg = bytearray(cw * ch)
        for gx, gy in points:
            local_fg[(gy - y0) * cw + (gx - x0)] = 1

        bg = bytearray(cw * ch)
        vis_w = bytearray(cw * ch)
        for y in range(ch):
            for x in range(cw):
                li = y * cw + x
                if local_fg[li] or vis_w[li]:
                    continue
                queue = deque([(x, y)])
                vis_w[li] = 1
                comp = []
                touches_border = False
                while queue:
                    cx, cy = queue.popleft()
                    comp.append((cx, cy))
                    if cx == 0 or cy == 0 or cx == cw - 1 or cy == ch - 1:
                        touches_border = True
                    for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                        if 0 <= nx < cw and 0 <= ny < ch:
                            ni = ny * cw + nx
                            if not local_fg[ni] and not vis_w[ni]:
                                vis_w[ni] = 1
                                queue.append((nx, ny))
                # Exterior white and interior background cutouts >= 140 px become transparent;
                # small eye highlights stay opaque.
                if touches_border or len(comp) >= 140:
                    for cx, cy in comp:
                        bg[cy * cw + cx] = 1

        rgba = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
        out_px = rgba.load()
        for y in range(ch):
            for x in range(cw):
                li = y * cw + x
                if bg[li]:
                    continue
                r, g, b = px[x + x0, y + y0]
                adj_bg = False
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    if 0 <= nx < cw and 0 <= ny < ch and bg[ny * cw + nx]:
                        adj_bg = True
                        break
                if adj_bg:
                    lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0
                    if lum > 0.35:
                        alpha = max(0.0, min(1.0, (1.0 - lum) / 0.65))
                        if alpha < 0.08:
                            continue
                        nr = max(0, min(255, round((r - (1.0 - alpha) * 255.0) / alpha)))
                        ng = max(0, min(255, round((g - (1.0 - alpha) * 255.0) / alpha)))
                        nb = max(0, min(255, round((b - (1.0 - alpha) * 255.0) / alpha)))
                        out_px[x, y] = (nr, ng, nb, round(alpha * 255))
                    else:
                        out_px[x, y] = (r, g, b, 255)
                else:
                    out_px[x, y] = (r, g, b, 255)
        results.append(rgba)
    return results


def stride(image, control, sign):
    width, height = image.size
    xs = [round(width * n / 4) for n in range(5)]
    ys = [round(height * n / 4) for n in range(5)]
    points = []
    for row, y in enumerate(ys):
        line = []
        for column, x in enumerate(xs):
            dx, dy = control[row - 1][column - 1] if 0 < row < 4 and 0 < column < 4 else (0, 0)
            line.append((x + sign * dx * width, y + sign * dy * height))
        points.append(line)

    mesh = []
    for row in range(4):
        for column in range(4):
            rect = (xs[column], ys[row], xs[column + 1], ys[row + 1])
            quad = (points[row][column] + points[row + 1][column]
                    + points[row + 1][column + 1] + points[row][column + 1])
            mesh.append((rect, quad))
    return image.convert("RGBa").transform(image.size, Image.Transform.MESH, mesh,
                                           Image.Resampling.BICUBIC).convert("RGBA")


def build():
    for level in range(1, 4):
        name = f"Flame{level}"
        with Image.open(SOURCE / "Masters" / (name + ".png")) as image:
            middle = image.width // 2
            shrine = image.crop((0, 0, middle, image.height))
            if level == 3:
                mask = Image.new("L", shrine.size, 255)
                ImageDraw.Draw(mask).polygon(((0, 0), (middle, 0), *reversed(FLAME3_ROOF)), fill=0)
                shrine.putalpha(ImageChops.multiply(shrine.getchannel("A"), mask))
            yield name + "Shrine", register(shrine)
            yield name + "Fox", register(image.crop((middle, 0, image.width, image.height)))

    for name, control in GAIT.items():
        with Image.open(SOURCE / "Masters" / (name + ".png")) as image:
            pose = register(image)
        yield name + "Stride0", pose
        yield name + "Stride1", stride(pose, control, 1)
        yield name + "Stride2", stride(pose, control, -1)

    for level in range(1, 4):
        name = f"Tide{level}"
        with Image.open(SOURCE / "Masters" / (name + ".jpg")) as image:
            shrine, bell, spirit = extract_tide_cutouts(image)
        if level == 3:
            # Align default facing direction with Tide1/Tide2 (screen-right).
            spirit = spirit.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        yield name + "Shrine", register(shrine, HEIGHT)
        yield name + "Bell", register(bell, BELL_HEIGHT)
        yield name + "Spirit", register(spirit, HEIGHT)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Check existing PNG bytes without writing")
    options = parser.parse_args()
    for name, image in build():
        path = OUTPUT / (name + ".png")
        encoded = BytesIO()
        image.save(encoded, format="PNG", optimize=True)
        if options.check:
            if path.read_bytes() != encoded.getvalue():
                raise SystemExit(f"Runtime PNG differs from master: {path}")
        else:
            OUTPUT.mkdir(parents=True, exist_ok=True)
            path.write_bytes(encoded.getvalue())


if __name__ == "__main__":
    main()
