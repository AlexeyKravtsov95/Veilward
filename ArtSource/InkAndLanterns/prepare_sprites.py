"""Rebuild runtime sprite PNGs from the registered masters with versioned verification (P3 #109)."""

import argparse
from collections import deque
import hashlib
from io import BytesIO
import json
from pathlib import Path
import zlib

import PIL
from PIL import Image, ImageChops, ImageDraw, features
from render_armored_shade import draw_frame

SOURCE = Path(__file__).resolve().parent
OUTPUT = SOURCE.parents[1] / "Assets/_Game/Art/Sprites/InkAndLanterns"
DELIVERY_HASHES = SOURCE / "delivery_hashes.json"
HEIGHT = 384
ACCENT_HEIGHT = 256
MARGIN = 12

DECLARED_AUTHORING_ENV = {
    "pillow": "12.3.0",
    "zlib": "1.2.12",
    "libjpeg_turbo": "3.1.4.1",
}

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


def runtime_env():
    return {
        "pillow": PIL.__version__,
        "zlib": zlib.ZLIB_VERSION,
        "libjpeg_turbo": features.version("libjpeg_turbo") or "unknown",
    }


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


def _is_white_bg(r, g, b, min_channel=240, max_spread=16):
    return min(r, g, b) >= min_channel and max(r, g, b) - min(r, g, b) <= max_spread


def extract_three_cutouts(image, label="cutouts", min_channel=240, max_spread=16, interior_hole_min=140):
    """Extract three isolated ink-outlined cutouts (left, middle, right) from a white-matte master."""
    rgb = image.convert("RGB")
    w, h = rgb.size
    px = rgb.load()
    fg = bytearray(w * h)
    for y in range(h):
        row = y * w
        for x in range(w):
            r, g, b = px[x, y]
            if not _is_white_bg(r, g, b, min_channel=min_channel, max_spread=max_spread):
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
        raise RuntimeError(f"Expected 3 isolated {label}, found {len(objects)}")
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
                # Exterior white and large enclosed white background holes become transparent;
                # small eye/paper/feather highlights stay opaque.
                if touches_border or len(comp) >= interior_hole_min:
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


def build(family="all"):
    if family in ("all", "flame"):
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

    if family in ("all", "enemies"):
        for name, control in GAIT.items():
            with Image.open(SOURCE / "Masters" / (name + ".png")) as image:
                pose = register(image)
            yield name + "Stride0", pose
            yield name + "Stride1", stride(pose, control, 1)
            yield name + "Stride2", stride(pose, control, -1)
        for frame in range(3):
            yield f"ArmoredShadeStride{frame}", draw_frame(frame)

    if family in ("all", "tide"):
        for level in range(1, 4):
            name = f"Tide{level}"
            with Image.open(SOURCE / "Masters" / (name + ".jpg")) as image:
                shrine, bell, spirit = extract_three_cutouts(image, label="TIDE cutouts")
            if level == 3:
                # Align default facing direction with Tide1/Tide2 (screen-right).
                spirit = spirit.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            yield name + "Shrine", register(shrine, HEIGHT)
            yield name + "Bell", register(bell, ACCENT_HEIGHT)
            yield name + "Spirit", register(spirit, HEIGHT)

    if family in ("all", "gale"):
        for level in range(1, 4):
            name = f"Gale{level}"
            with Image.open(SOURCE / "Masters" / (name + ".jpg")) as image:
                shrine, talisman, spirit = extract_three_cutouts(
                    image,
                    label="GALE cutouts",
                    min_channel=245,
                    max_spread=12,
                    interior_hole_min=260,
                )
            if level == 3:
                # Align default facing direction with Gale1/Gale2 (screen-right).
                spirit = spirit.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            yield name + "Shrine", register(shrine, HEIGHT)
            yield name + "Talisman", register(talisman, ACCENT_HEIGHT)
            yield name + "Spirit", register(spirit, HEIGHT)

    if family in ("all", "stone"):
        for level in range(1, 4):
            name = f"Stone{level}"
            with Image.open(SOURCE / "Masters" / (name + ".jpg")) as image:
                shrine, seal, spirit = extract_three_cutouts(
                    image,
                    label="STONE cutouts",
                    min_channel=245,
                    max_spread=12,
                    interior_hole_min=260,
                )
            # Align default facing & stone-mallet strike direction to screen-right (consistent with Flame/Tide/Gale).
            spirit = spirit.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            yield name + "Shrine", register(shrine, HEIGHT)
            yield name + "Seal", register(seal, ACCENT_HEIGHT)
            yield name + "Spirit", register(spirit, HEIGHT)

    if family in ("all", "steam"):
        for level in range(1, 4):
            name = f"Steam{level}"
            with Image.open(SOURCE / "Masters" / (name + ".jpg")) as image:
                shrine, plume, spirit = extract_three_cutouts(
                    image,
                    label="STEAM cutouts",
                    min_channel=245,
                    max_spread=12,
                    interior_hole_min=260,
                )
            yield name + "Shrine", register(shrine, HEIGHT)
            yield name + "Plume", register(plume, ACCENT_HEIGHT)
            yield name + "Spirit", register(spirit, HEIGHT)

    if family in ("all", "hybrids"):
        # Границы пустых промежутков у двух мастер-листов различаются.
        for prefix, edges in (("Wildfire", (0, 510, 1000, 1536)), ("Magma", (0, 435, 918, 1536))):
            with Image.open(SOURCE / "Masters" / (prefix + ".png")) as sheet:
                if sheet.size != (1536, 1024) or sheet.mode != "RGBA":
                    raise ValueError(f"Unexpected {prefix} atlas")
                for level, (left, right) in enumerate(zip(edges, edges[1:]), 1):
                    for layer, top in (("Spirit", 0), ("Base", 512)):
                        part = sheet.crop((left, top, right, top + 512))
                        yield f"{prefix}{level}{layer}", register(part)

    if family in ("all", "storm"):
        for level in range(1, 4):
            name = f"Storm{level}"
            with Image.open(SOURCE / "Masters" / (name + ".jpg")) as image:
                base, crest, carp = extract_three_cutouts(
                    image,
                    label="STORM cutouts",
                    min_channel=245,
                    max_spread=12,
                    interior_hole_min=260,
                )
            if level == 2:
                # Align default facing direction with Storm1/Storm3 (screen-right).
                carp = carp.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            yield name + "Base", register(base, HEIGHT)
            yield name + "Crest", register(crest, ACCENT_HEIGHT)
            yield name + "Carp", register(carp, HEIGHT)


def diagnose_rgba_diff(disk_image, regen_image):
    if disk_image.size != regen_image.size:
        return {
            "sizeMatch": False,
            "diskSize": list(disk_image.size),
            "regenSize": list(regen_image.size),
            "diffPixels": -1,
            "maxChannelDelta": -1,
            "maxOpaqueChannelDelta": -1,
        }
    a = disk_image.convert("RGBA").tobytes()
    b = regen_image.convert("RGBA").tobytes()
    if a == b:
        return {
            "sizeMatch": True,
            "diffPixels": 0,
            "maxChannelDelta": 0,
            "maxOpaqueChannelDelta": 0,
        }
    diff_pixels = 0
    max_delta = 0
    max_opaque_delta = 0
    for i in range(0, len(a), 4):
        p0, p1 = a[i:i + 4], b[i:i + 4]
        if p0 != p1:
            diff_pixels += 1
            delta = max(abs(p0[c] - p1[c]) for c in range(4))
            if delta > max_delta:
                max_delta = delta
            if max(p0[3], p1[3]) >= 100 and delta > max_opaque_delta:
                max_opaque_delta = delta
    return {
        "sizeMatch": True,
        "diffPixels": diff_pixels,
        "maxChannelDelta": max_delta,
        "maxOpaqueChannelDelta": max_opaque_delta,
    }


def check_delivery_hashes(family):
    if not DELIVERY_HASHES.is_file():
        raise SystemExit(f"Missing delivery hash manifest: {DELIVERY_HASHES}")
    manifest = json.loads(DELIVERY_HASHES.read_text())
    entries = manifest["sprites"]
    prefix_filter = {
        "all": None,
        "flame": ("Flame",),
        "enemies": ("Shade", "ArmoredShade", "Warden"),
        "tide": ("Tide",),
        "gale": ("Gale",),
        "stone": ("Stone",),
        "steam": ("Steam",),
        "storm": ("Storm",),
        "hybrids": ("Wildfire", "Magma"),
    }[family]
    checked = 0
    mismatches = []
    for filename, expected in sorted(entries.items()):
        if prefix_filter and not filename.startswith(prefix_filter):
            continue
        path = OUTPUT / filename
        if not path.is_file():
            mismatches.append(f"MISSING {filename}")
            continue
        actual = hashlib.sha256(path.read_bytes()).hexdigest()
        checked += 1
        if actual != expected:
            mismatches.append(f"SHA256_MISMATCH {filename}: expected {expected}, actual {actual}")
    if mismatches:
        raise SystemExit("FAIL | delivery hashes:\n" + "\n".join(mismatches))
    print(f"PASS | delivery SHA-256 ({family}): {checked}/{checked} exact matches | env={runtime_env()}")


def write_delivery_hashes():
    sprites = {}
    for path in sorted(OUTPUT.glob("*.png")):
        sprites[path.name] = hashlib.sha256(path.read_bytes()).hexdigest()
    payload = {
        "authoringEnv": runtime_env(),
        "declaredAuthoringEnv": DECLARED_AUTHORING_ENV,
        "sprites": sprites,
    }
    DELIVERY_HASHES.write_text(json.dumps(payload, indent=2) + "\n")
    print(f"WROTE | {DELIVERY_HASHES} ({len(sprites)} sprites) | env={payload['authoringEnv']}")


def encode_png(name, image):
    encoded = BytesIO()
    # Сохраняем исходную упаковку процедурных кадров и прежних спрайтов.
    image.save(encoded, format="PNG", optimize=not name.startswith("ArmoredShade"))
    return encoded.getvalue()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--family",
        choices=("all", "flame", "enemies", "tide", "gale", "stone", "steam", "storm", "hybrids"),
        default="all",
        help="Restrict generation/checking to one family so existing sprites are never re-encoded",
    )
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument(
        "--check",
        action="store_true",
        help="Strict byte-identical regeneration check (requires matching authoring Pillow/zlib/libjpeg)",
    )
    mode.add_argument(
        "--check-rgba",
        action="store_true",
        help="Semantic RGBA pixel-equivalence check (explicitly separates PNG byte diff from RGBA diff; never reports byte-identical PASS)",
    )
    mode.add_argument(
        "--check-hashes",
        action="store_true",
        help="Strict SHA-256 verification of committed PNG files against delivery_hashes.json (encoder-independent)",
    )
    mode.add_argument(
        "--write-hashes",
        action="store_true",
        help="Record SHA-256 hashes of all committed PNG files in delivery_hashes.json",
    )
    options = parser.parse_args()

    if options.check_hashes:
        check_delivery_hashes(options.family)
        return
    if options.write_hashes:
        write_delivery_hashes()
        return

    env = runtime_env()
    env_matches = env == DECLARED_AUTHORING_ENV

    if options.check or options.check_rgba:
        byte_diffs = []
        rgba_diffs = []
        checked = 0
        for name, regen in build(options.family):
            path = OUTPUT / (name + ".png")
            disk_bytes = path.read_bytes()
            regen_bytes = encode_png(name, regen)
            checked += 1
            if disk_bytes != regen_bytes:
                with Image.open(BytesIO(disk_bytes)) as disk_img:
                    diag = diagnose_rgba_diff(disk_img, regen)
                byte_diffs.append((path.name, diag))
                if not diag["sizeMatch"] or diag["diffPixels"] > 0:
                    rgba_diffs.append((path.name, diag))

        print(f"ENV | runtime={env} | declared={DECLARED_AUTHORING_ENV} | envMatch={env_matches}")
        if options.check:
            if byte_diffs:
                lines = [
                    f"FAIL | strict byte-identical regeneration ({options.family}): "
                    f"{len(byte_diffs)}/{checked} PNG byte diffs, {len(rgba_diffs)}/{checked} RGBA pixel diffs"
                ]
                for fname, diag in byte_diffs:
                    lines.append(f"  - {fname}: {json.dumps(diag)}")
                raise SystemExit("\n".join(lines))
            print(f"PASS | strict byte-identical regeneration ({options.family}): {checked}/{checked} exact PNG bytes & RGBA")
            return

        # Semantic RGBA mode: never report byte-identical PASS if PNG bytes differ.
        if rgba_diffs:
            lines = [
                f"FAIL | semantic RGBA regeneration ({options.family}): "
                f"{len(rgba_diffs)}/{checked} RGBA diffs, {len(byte_diffs)}/{checked} PNG byte diffs"
            ]
            for fname, diag in rgba_diffs:
                lines.append(f"  - {fname}: {json.dumps(diag)}")
            raise SystemExit("\n".join(lines))
        if byte_diffs:
            print(
                f"SEMANTIC_RGBA_ONLY | {checked}/{checked} exact RGBA pixels, "
                f"NOT byte-identical ({len(byte_diffs)}/{checked} compressed PNG byte diffs)"
            )
        else:
            print(
                f"SEMANTIC_RGBA_PASS | {checked}/{checked} exact RGBA pixels "
                f"(PNG bytes also matched in this env; run --check for strict byte-identical gate)"
            )
        return

    OUTPUT.mkdir(parents=True, exist_ok=True)
    written = 0
    for name, image in build(options.family):
        path = OUTPUT / (name + ".png")
        path.write_bytes(encode_png(name, image))
        written += 1
    print(f"GENERATED | family={options.family} | files={written} | env={env}")


if __name__ == "__main__":
    main()
