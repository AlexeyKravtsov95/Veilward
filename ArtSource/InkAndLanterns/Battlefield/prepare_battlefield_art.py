#!/usr/bin/env python3
"""Deterministic battlefield art preparation for VEILWARD ART.REWORK.2b.

Extracts isolated RGBA cutouts from Masters/ sheets (white-matte flood-fill +
interior hole removal + edge decontamination), creates horizontally seamless
cliff & flagstone road textures, synthesizes the calm Concept B 3-layer
backdrop and matte jade-moss plateau directly from the approved Concept A/B
palettes, and writes SHA-256 provenance manifest.
"""

from collections import deque
import hashlib
import json
import math
from pathlib import Path
import random

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent
REPO = ROOT.parents[2]
MASTERS = ROOT / "Masters"
REF_2A = REPO / "ArtSource" / "References" / "ART_REWORK_2"
TEX_OUT = REPO / "Assets" / "_Game" / "Art" / "Textures" / "Battlefield"
SPR_OUT = REPO / "Assets" / "_Game" / "Art" / "Sprites" / "Battlefield"
MANIFEST_PATH = ROOT / "battlefield_hashes.json"


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def _is_white(r: int, g: int, b: int, min_ch: int = 236, max_spread: int = 22) -> bool:
    return min(r, g, b) >= min_ch and (max(r, g, b) - min(r, g, b)) <= max_spread


def remove_white_matte(img: Image.Image, min_ch: int = 236, max_spread: int = 22, open_holes_min: int = 120) -> Image.Image:
    """Remove exterior white background and large interior white holes with clean edge decontamination."""
    rgba = img.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()

    bg = bytearray(w * h)
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            r, g, b, _ = px[x, y]
            if _is_white(r, g, b, min_ch, max_spread):
                idx = y * w + x
                if not bg[idx]:
                    bg[idx] = 1
                    q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            r, g, b, _ = px[x, y]
            if _is_white(r, g, b, min_ch, max_spread):
                idx = y * w + x
                if not bg[idx]:
                    bg[idx] = 1
                    q.append((x, y))

    while q:
        cx, cy = q.popleft()
        for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
            if 0 <= nx < w and 0 <= ny < h:
                idx = ny * w + nx
                if not bg[idx]:
                    r, g, b, _ = px[nx, ny]
                    if _is_white(r, g, b, min_ch, max_spread):
                        bg[idx] = 1
                        q.append((nx, ny))

    # Open large interior white holes (e.g. hollow runic ring center, Torii archway opening)
    if open_holes_min > 0:
        visited = bytearray(bg)
        for y in range(h):
            row = y * w
            for x in range(w):
                idx = row + x
                if visited[idx]:
                    continue
                r, g, b, _ = px[x, y]
                if not _is_white(r, g, b, min_ch + 2, max_spread - 2):
                    continue
                comp = []
                hq = deque([(x, y)])
                visited[idx] = 1
                while hq:
                    cx, cy = hq.popleft()
                    comp.append((cx, cy))
                    for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                        if 0 <= nx < w and 0 <= ny < h:
                            nidx = ny * w + nx
                            if not visited[nidx]:
                                nr, ng, nb, _ = px[nx, ny]
                                if _is_white(nr, ng, nb, min_ch + 2, max_spread - 2):
                                    visited[nidx] = 1
                                    hq.append((nx, ny))
                if len(comp) >= open_holes_min:
                    for cx, cy in comp:
                        bg[cy * w + cx] = 1

    # Soft anti-aliased fringe & white-halo decontamination on 1-2px border
    alpha = bytearray(w * h)
    for y in range(h):
        row = y * w
        for x in range(w):
            if bg[row + x]:
                alpha[row + x] = 0
                px[x, y] = (0, 0, 0, 0)
            else:
                alpha[row + x] = 255

    # Feather immediate fringe pixels that are bright near-white next to bg
    for y in range(1, h - 1):
        row = y * w
        for x in range(1, w - 1):
            idx = row + x
            if bg[idx]:
                continue
            adj_bg = bg[idx - 1] or bg[idx + 1] or bg[idx - w] or bg[idx + w]
            if adj_bg:
                r, g, b, _ = px[x, y]
                lum = (r + g + b) / 3.0
                spread = max(r, g, b) - min(r, g, b)
                if lum > 205 and spread < 40:
                    a = max(0, min(255, int((242 - lum) / 37.0 * 255)))
                    if a < 20:
                        px[x, y] = (0, 0, 0, 0)
                    else:
                        # Un-premultiply white halo toward dark ink
                        factor = a / 255.0
                        nr = max(0, min(255, int((r - 255 * (1 - factor)) / max(0.25, factor))))
                        ng = max(0, min(255, int((g - 255 * (1 - factor)) / max(0.25, factor))))
                        nb = max(0, min(255, int((b - 255 * (1 - factor)) / max(0.25, factor))))
                        px[x, y] = (nr, ng, nb, a)
    return rgba


def keep_largest_component(rgba: Image.Image) -> Image.Image:
    w, h = rgba.size
    px = rgba.load()
    visited = bytearray(w * h)
    best = []
    for y in range(h):
        for x in range(w):
            idx = y * w + x
            if visited[idx] or px[x, y][3] < 24:
                continue
            q = deque([(x, y)])
            visited[idx] = 1
            comp = []
            while q:
                cx, cy = q.popleft()
                comp.append((cx, cy))
                for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                    if 0 <= nx < w and 0 <= ny < h:
                        nidx = ny * w + nx
                        if not visited[nidx] and px[nx, ny][3] >= 24:
                            visited[nidx] = 1
                            q.append((nx, ny))
            if len(comp) > len(best):
                best = comp
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    op = out.load()
    for cx, cy in best:
        op[cx, cy] = px[cx, cy]
    return out


def crop_and_fit(rgba: Image.Image, target_w: int, target_h: int, margin: int = 12, bottom_align: bool = True) -> Image.Image:
    bbox = rgba.getchannel("A").point(lambda a: 255 if a >= 48 else 0).getbbox()
    if bbox is None:
        raise ValueError("Empty alpha cutout")
    x0 = max(0, bbox[0] - 4)
    y0 = max(0, bbox[1] - 4)
    x1 = min(rgba.width, bbox[2] + 4)
    y1 = min(rgba.height, bbox[3] + 4)
    cropped = rgba.crop((x0, y0, x1, y1))
    scale = min((target_w - 2 * margin) / cropped.width, (target_h - 2 * margin) / cropped.height)
    nw = max(1, round(cropped.width * scale))
    nh = max(1, round(cropped.height * scale))
    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    px = (target_w - nw) // 2
    py = (target_h - margin - nh) if bottom_align else (target_h - nh) // 2
    canvas.paste(resized, (px, py))
    return canvas


def extract_panel(sheet: Image.Image, x0_frac: float, x1_frac: float, y0_frac: float = 0.0, y1_frac: float = 1.0) -> Image.Image:
    w, h = sheet.size
    return sheet.crop((int(w * x0_frac), int(h * y0_frac), int(w * x1_frac), int(h * y1_frac)))


def make_horizontally_seamless(img: Image.Image, blend_frac: float = 0.10, size=(1024, 512)) -> Image.Image:
    rgb = img.convert("RGB").resize(size, Image.Resampling.LANCZOS)
    w, h = rgb.size
    bw = max(16, int(w * blend_frac))
    # Shift by half width and cross-fade original over seam in center, then shift back
    shifted = ImageChops.offset(rgb, w // 2, 0)
    # Create mask that is 255 in the central band (over the old edge seam) and 0 elsewhere
    out = shifted.copy()
    p_orig = rgb.load()
    p_out = out.load()
    cx = w // 2
    for x in range(cx - bw, cx + bw):
        t = (x - (cx - bw)) / float(2 * bw)
        # Smooth bell weight: 1 at center cx, 0 at cx +- bw
        weight = 0.5 * (1.0 - math.cos(2.0 * math.pi * t))
        for y in range(h):
            or_, og, ob = p_orig[x, y]
            sr, sg, sb = p_out[x, y]
            p_out[x, y] = (
                int(sr * (1.0 - weight) + or_ * weight),
                int(sg * (1.0 - weight) + og * weight),
                int(sb * (1.0 - weight) + ob * weight),
            )
    return ImageChops.offset(out, -(w // 2), 0)


def build_road_flagstone() -> Image.Image:
    master = Image.open(MASTERS / "RoadFlagstone.jpg").convert("RGB")
    # Crop slightly tighter vertically (keep top curb + 3 bold flagstone courses + bottom curb)
    # so individual stones read larger and more hand-painted on mobile screens.
    mw, mh = master.size
    top_curb = master.crop((0, 0, mw, int(mh * 0.13)))
    mid_stones = master.crop((0, int(mh * 0.13), mw, int(mh * 0.62)))
    bot_curb = master.crop((0, int(mh * 0.87), mw, mh))
    composed = Image.new("RGB", (mw, mh))
    curb_h = int(mh * 0.14)
    composed.paste(top_curb.resize((mw, curb_h), Image.Resampling.LANCZOS), (0, 0))
    composed.paste(mid_stones.resize((mw, mh - 2 * curb_h), Image.Resampling.LANCZOS), (0, curb_h))
    composed.paste(bot_curb.resize((mw, curb_h), Image.Resampling.LANCZOS), (0, mh - curb_h))
    seamless = make_horizontally_seamless(composed, blend_frac=0.08, size=(1024, 512))
    # Add crisp dark-ink outer curb edges at top & bottom so the road contrasts cleanly against jade grass
    draw = ImageDraw.Draw(seamless)
    ink = (28, 34, 42)
    draw.rectangle([0, 0, 1023, 8], fill=ink)
    draw.rectangle([0, 503, 1023, 511], fill=ink)
    return seamless


def build_island_cliff() -> Image.Image:
    master = Image.open(MASTERS / "IslandCliffSide.jpg").convert("RGB")
    return make_horizontally_seamless(master, blend_frac=0.10, size=(1024, 512))


def build_island_grass_top() -> Image.Image:
    """Synthesize a calm matte hand-painted jade-moss grass plateau texture matching Concept A."""
    # Sample exact palette anchors from concept_a_environment_master.jpg grass & IslandCliffSide top lip
    size = 1024
    rng = random.Random(20261202)
    # Multi-octave smooth painterly noise using low-res bicubic layers (pure Pillow, 100% deterministic)
    base = Image.new("RGB", (size, size), (84, 121, 95))  # #54795F matte jade-moss

    def noise_layer(grid_n: int, lo: tuple, hi: tuple, seed_offset: int) -> Image.Image:
        r_local = random.Random(20261202 + seed_offset)
        small = Image.new("RGB", (grid_n, grid_n))
        sp = small.load()
        for y in range(grid_n):
            for x in range(grid_n):
                t = r_local.random()
                sp[x, y] = (
                    int(lo[0] + (hi[0] - lo[0]) * t),
                    int(lo[1] + (hi[1] - lo[1]) * t),
                    int(lo[2] + (hi[2] - lo[2]) * t),
                )
        # Tile-wrap borders before upsampling so texture tiles cleanly if needed
        pad = 2
        tiled = Image.new("RGB", (grid_n + 2 * pad, grid_n + 2 * pad))
        tp = tiled.load()
        for y in range(grid_n + 2 * pad):
            for x in range(grid_n + 2 * pad):
                tp[x, y] = sp[(x - pad) % grid_n, (y - pad) % grid_n]
        up = tiled.resize((size + 2 * int(pad * size / grid_n), size + 2 * int(pad * size / grid_n)), Image.Resampling.BICUBIC)
        off = int(pad * size / grid_n)
        return up.crop((off, off, off + size, off + size))

    broad = noise_layer(8, (72, 108, 86), (98, 136, 104), 1)
    mid = noise_layer(20, (76, 114, 90), (96, 134, 102), 2)
    fine = noise_layer(48, (80, 118, 93), (94, 130, 100), 3)

    img = Image.blend(base, broad, 0.70)
    img = Image.blend(img, mid, 0.38)
    img = Image.blend(img, fine, 0.22)

    # Subtle painterly gouache grass-tuft & warm-moss strokes (very calm, low contrast!)
    overlay = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    for _ in range(420):
        cx = rng.randint(16, size - 16)
        cy = rng.randint(16, size - 16)
        rx = rng.randint(10, 34)
        ry = rng.randint(5, 16)
        warm = rng.random() > 0.48
        col = (108, 142, 102, 18) if warm else (58, 94, 78, 20)
        draw.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=col)
    for _ in range(260):
        cx = rng.randint(12, size - 12)
        cy = rng.randint(12, size - 12)
        col = (48, 82, 68, 34) if rng.random() > 0.4 else (112, 146, 108, 28)
        for k in (-3, 0, 3):
            draw.line([(cx + k, cy), (cx + k + rng.randint(-2, 2), cy - rng.randint(4, 9))], fill=col, width=1)
    overlay = overlay.filter(ImageFilter.GaussianBlur(radius=1.1))
    img = Image.alpha_composite(img.convert("RGBA"), overlay).convert("RGB")

    # Gentle edge rim darkening to ground the island border harmoniously with IslandCliffSide
    px = img.load()
    for y in range(size):
        ny = abs((y / (size - 1)) * 2.0 - 1.0)
        for x in range(size):
            nx = abs((x / (size - 1)) * 2.0 - 1.0)
            edge = max(nx, ny)
            if edge > 0.80:
                t = (edge - 0.80) / 0.20
                shade = 1.0 - 0.18 * (t * t)
                r, g, b = px[x, y]
                px[x, y] = (int(r * shade), int(g * shade), int(b * shade))
    return img


def build_calm_b_backdrops():
    """Create 3 low-contrast calm Concept B backdrop layers (sky+peaks, mid clouds, near mist).
    Zero moon, zero pagoda, muted indigo-jade twilight palette matching concept_b_environment_master.jpg.
    """
    # Layer 0: Sky gradient + ultra-faint mist-veiled distant peaks (opaque 1024x576)
    w, h = 1024, 576
    sky = Image.new("RGB", (w, h))
    sp = sky.load()
    # Palette directly sampled from Concept B background:
    # top: muted slate-indigo #6E8795, horizon: misty pale sage-jade #95B1AD, bottom: deep twilight cloud-indigo #3B4C62
    stops = [
        (0.00, (104, 128, 144)),
        (0.28, (132, 158, 160)),
        (0.50, (148, 174, 168)),
        (0.68, (106, 130, 142)),
        (0.85, (72, 92, 114)),
        (1.00, (54, 68, 92)),
    ]
    for y in range(h):
        f = y / float(h - 1)
        c = stops[-1][1]
        for i in range(len(stops) - 1):
            t0, c0 = stops[i]
            t1, c1 = stops[i + 1]
            if t0 <= f <= t1:
                u = (f - t0) / max(1e-6, t1 - t0)
                u = u * u * (3 - 2 * u)
                c = tuple(int(c0[k] + (c1[k] - c0[k]) * u) for k in range(3))
                break
        for x in range(w):
            # Subtle warm-jade atmospheric shift toward upper-right horizon
            hx = x / float(w - 1)
            lift = int(8 * math.sin(hx * math.pi) * max(0.0, 1.0 - abs(f - 0.42) * 3.0))
            sp[x, y] = (min(255, c[0] + lift), min(255, c[1] + lift + 2), min(255, c[2] + lift))

    # Faint mist-veiled distant mountain monolith silhouettes (very low contrast, zero buildings/moon!)
    peaks = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    pd = ImageDraw.Draw(peaks)
    # Far misty mountain monoliths positioned gently above the island silhouette (matching Concept B)
    far_ridge = [
        (0, 290), (85, 240), (138, 128), (174, 124), (218, 232),
        (335, 265), (470, 242), (610, 268), (725, 215), (782, 86),
        (834, 84), (868, 198), (908, 165), (952, 224), (1024, 245),
        (1024, 576), (0, 576),
    ]
    pd.polygon(far_ridge, fill=(98, 124, 134, 96))
    # Secondary gentle mist ridge
    mid_ridge = [
        (0, 320), (175, 282), (345, 308), (520, 278), (705, 304),
        (885, 266), (1024, 292), (1024, 576), (0, 576),
    ]
    pd.polygon(mid_ridge, fill=(80, 104, 120, 125))
    peaks = peaks.filter(ImageFilter.GaussianBlur(radius=5.0))
    sky = Image.alpha_composite(sky.convert("RGBA"), peaks)

    # Soft horizontal mist bands over mountain bases to keep contrast whisper-quiet
    mist = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    md = ImageDraw.Draw(mist)
    for y in range(200, 380):
        t = 1.0 - abs(y - 290) / 90.0
        a = int(max(0.0, t) * 82)
        md.line([(0, y), (w, y)], fill=(144, 170, 166, a))
    sky = Image.alpha_composite(sky, mist).convert("RGB")

    # Layer 1: Mid rolling cloud sea bank (RGBA 1024x512 — transparent sky top, soft indigo-jade cloud billows below)
    cw, ch = 1024, 512
    clouds = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    cd = ImageDraw.Draw(clouds)
    rng = random.Random(1302026)
    # Soft pale-jade cloud highlight crests (low contrast, matching Concept B)
    for i in range(24):
        cx = int(i * (cw / 22.0) + rng.randint(-26, 26))
        cy = int(ch * 0.34 + math.sin(i * 0.72) * 28 + rng.randint(-12, 16))
        rx = rng.randint(72, 132)
        ry = rng.randint(38, 68)
        cd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(128, 152, 160, 145))
    # Upper misty teal-slate cloud bank
    for i in range(24):
        cx = int(i * (cw / 22.0) + rng.randint(-28, 28))
        cy = int(ch * 0.42 + math.sin(i * 0.72) * 26 + rng.randint(-12, 18))
        rx = rng.randint(75, 138)
        ry = rng.randint(42, 74)
        cd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(92, 116, 132, 175))
    cd.rectangle([0, int(ch * 0.46), cw, ch], fill=(76, 98, 118, 195))
    # Lower deeper indigo-slate cloud pillows
    for i in range(22):
        cx = int(i * (cw / 20.0) + rng.randint(-28, 28))
        cy = int(ch * 0.62 + math.cos(i * 0.85) * 26 + rng.randint(-10, 16))
        rx = rng.randint(85, 150)
        ry = rng.randint(48, 84)
        cd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(58, 76, 104, 225))
    cd.rectangle([0, int(ch * 0.69), cw, ch], fill=(50, 66, 94, 245))
    clouds = clouds.filter(ImageFilter.GaussianBlur(radius=9.5))

    # Layer 2: Soft near mist wisps floating below the island cliffs (RGBA 1024x512)
    near = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    nd = ImageDraw.Draw(near)
    for i in range(20):
        cx = int(i * (cw / 18.0) + rng.randint(-30, 30))
        cy = int(ch * 0.68 + math.sin(i * 1.1) * 22)
        rx = rng.randint(85, 155)
        ry = rng.randint(36, 66)
        nd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(116, 136, 154, 130))
    for i in range(18):
        cx = int(i * (cw / 16.0) + rng.randint(-30, 30))
        cy = int(ch * 0.84 + math.cos(i * 0.9) * 18)
        rx = rng.randint(95, 175)
        ry = rng.randint(44, 76)
        nd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(78, 94, 122, 185))
    near = near.filter(ImageFilter.GaussianBlur(radius=14.0))
    return sky, clouds, near


def build_waterfall_ribbon() -> Image.Image:
    """Hand-painted stylized turquoise-white cascading waterfall ribbon with dark-ink edges."""
    w, h = 256, 512
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    # Main turquoise-aqua cascade body tapering gently into mist at bottom
    for y in range(20, h - 18):
        t = (y - 20) / float(h - 38)
        half_w = int(68 * (1.0 - 0.14 * t) + 4 * math.sin(t * 9.0))
        alpha = int(240 * (1.0 - max(0.0, (t - 0.72) / 0.28) ** 1.6))
        r = int(172 + 48 * (1.0 - t))
        g = int(214 + 28 * (1.0 - t))
        b = int(222 + 24 * (1.0 - t))
        draw.line([(128 - half_w, y), (128 + half_w, y)], fill=(r, g, b, alpha))
    # Stylized vertical water streaks & ink side edges
    streaks = [(-44, 6, (124, 174, 188, 170)), (-16, 12, (238, 248, 250, 210)),
               (14, 9, (132, 182, 194, 160)), (34, 10, (234, 246, 248, 195))]
    for ox, sw, col in streaks:
        for y in range(28, h - 42):
            t = (y - 28) / float(h - 70)
            a = int(col[3] * (1.0 - max(0.0, (t - 0.65) / 0.35)))
            cx = 128 + ox + int(2 * math.sin(t * 14.0 + ox))
            draw.line([(cx - sw // 2, y), (cx + sw // 2, y)], fill=(col[0], col[1], col[2], a))
    # Subtle ink contour sides near top/mid
    for y in range(20, int(h * 0.78)):
        t = (y - 20) / float(h - 38)
        half_w = int(68 * (1.0 - 0.14 * t) + 4 * math.sin(t * 9.0))
        a = int(200 * (1.0 - max(0.0, (t - 0.55) / 0.25)))
        draw.line([(128 - half_w - 3, y), (128 - half_w + 1, y)], fill=(38, 52, 64, a))
        draw.line([(128 + half_w - 1, y), (128 + half_w + 3, y)], fill=(38, 52, 64, a))
    # Crest mossy stone basin lip at top (hand-painted mossy rim holding the pool)
    draw.ellipse([36, 2, 220, 62], fill=(42, 54, 48, 245))
    draw.ellipse([44, 8, 212, 54], fill=(92, 126, 94, 245))
    draw.ellipse([54, 14, 202, 48], fill=(154, 202, 212, 245))
    draw.ellipse([66, 20, 190, 44], fill=(220, 240, 244, 230))
    # Soft misty foam cloud fading gently into the cloud sea at bottom
    foam = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    fd = ImageDraw.Draw(foam)
    fd.ellipse([18, h - 165, 238, h - 22], fill=(168, 194, 210, 95))
    foam = foam.filter(ImageFilter.GaussianBlur(radius=20.0))
    img = Image.alpha_composite(img, foam)
    return img


def build_heart_vfx_sprites():
    # 1. Soft serene radial jade-gold glow halo (256x256)
    glow = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    gp = glow.load()
    for y in range(256):
        dy = (y - 127.5) / 120.0
        for x in range(256):
            dx = (x - 127.5) / 120.0
            r = math.sqrt(dx * dx + dy * dy)
            if r < 1.0:
                falloff = (1.0 - r) ** 2.2
                cr = int(255 * (1.0 - 0.25 * r))
                cg = int(248 - 18 * r)
                cb = int(196 + 42 * r)
                gp[x, y] = (cr, cg, cb, int(falloff * 205))

    # 2. Crisp coral-crimson shockwave ring (256x160 elliptical 3/4)
    shock = Image.new("RGBA", (256, 160), (0, 0, 0, 0))
    sp = shock.load()
    for y in range(160):
        dy = (y - 79.5) / 62.0
        for x in range(256):
            dx = (x - 127.5) / 112.0
            r = math.sqrt(dx * dx + dy * dy)
            ring = math.exp(-((r - 0.80) / 0.11) ** 2)
            inner = math.exp(-((r - 0.65) / 0.08) ** 2) * 0.45
            val = min(1.0, ring + inner)
            if val > 0.02:
                sp[x, y] = (255, int(92 + 95 * ring), int(68 + 45 * ring), int(val * 235))

    # 3. Stylized purple-indigo void smoke wisps around dais base (256x128)
    wisps = Image.new("RGBA", (256, 128), (0, 0, 0, 0))
    wd = ImageDraw.Draw(wisps)
    blobs = [
        (48, 86, 40, 22, (76, 44, 118, 210)),
        (86, 98, 46, 20, (58, 34, 98, 220)),
        (134, 102, 52, 22, (72, 42, 116, 215)),
        (184, 94, 46, 22, (62, 36, 104, 210)),
        (214, 76, 32, 18, (88, 52, 134, 195)),
        (36, 66, 26, 18, (92, 56, 138, 185)),
        (110, 74, 38, 16, (108, 62, 152, 165)),
        (166, 72, 34, 16, (102, 58, 146, 170)),
    ]
    for cx, cy, rx, ry, col in blobs:
        wd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=col)
    wisps = wisps.filter(ImageFilter.GaussianBlur(radius=5.5))
    return glow, shock, wisps


def main():
    TEX_OUT.mkdir(parents=True, exist_ok=True)
    SPR_OUT.mkdir(parents=True, exist_ok=True)

    outputs = {}

    def save_png(img: Image.Image, path: Path):
        img.save(path, format="PNG", optimize=True)
        outputs[str(path.relative_to(REPO))] = {
            "width": img.width,
            "height": img.height,
            "mode": img.mode,
            "sha256": sha256_file(path),
        }

    # 1. Textures (Concept B calm backdrop + Concept A island/cliff/road/waterfall)
    sky, clouds, mist = build_calm_b_backdrops()
    save_png(sky, TEX_OUT / "BattleBackdropSky.png")
    save_png(clouds, TEX_OUT / "BattleBackdropClouds.png")
    save_png(mist, TEX_OUT / "BattleBackdropMist.png")
    save_png(build_island_grass_top(), TEX_OUT / "BattleIslandTop.png")
    save_png(build_island_cliff(), TEX_OUT / "BattleIslandCliff.png")
    save_png(build_road_flagstone(), TEX_OUT / "BattleRoadFlagstone.png")
    save_png(build_waterfall_ribbon(), TEX_OUT / "BattleWaterfall.png")

    # 2. Heart of the Seal normal sprites (from SealHeartNormalSheet.jpg)
    heart_norm = Image.open(MASTERS / "SealHeartNormalSheet.jpg")
    dais_raw = remove_white_matte(extract_panel(heart_norm, 0.00, 0.46), open_holes_min=0)
    crys_raw = remove_white_matte(extract_panel(heart_norm, 0.45, 0.62), open_holes_min=0)
    ring_raw = remove_white_matte(extract_panel(heart_norm, 0.61, 1.00), open_holes_min=200)
    save_png(crop_and_fit(dais_raw, 512, 384, margin=14, bottom_align=True), SPR_OUT / "SealHeartDais.png")
    save_png(crop_and_fit(crys_raw, 256, 384, margin=14, bottom_align=False), SPR_OUT / "SealHeartCrystal.png")
    save_png(crop_and_fit(ring_raw, 384, 384, margin=16, bottom_align=False), SPR_OUT / "SealHeartRing.png")

    # 3. Heart of the Seal damaged/leak cue sprites (from SealHeartDamagedSheet.jpg)
    heart_dmg = Image.open(MASTERS / "SealHeartDamagedSheet.jpg")
    crys_dmg_raw = remove_white_matte(extract_panel(heart_dmg, 0.00, 0.42), open_holes_min=0)
    ring_dmg_raw = remove_white_matte(extract_panel(heart_dmg, 0.42, 1.00), open_holes_min=200)
    save_png(crop_and_fit(crys_dmg_raw, 256, 384, margin=14, bottom_align=False), SPR_OUT / "SealHeartCrystalDamaged.png")
    save_png(crop_and_fit(ring_dmg_raw, 384, 384, margin=16, bottom_align=False), SPR_OUT / "SealHeartRingDamaged.png")

    # 4. Heart VFX sprites (glow, shockwave, void wisps)
    glow, shock, wisps = build_heart_vfx_sprites()
    save_png(glow, SPR_OUT / "SealHeartGlow.png")
    save_png(shock, SPR_OUT / "SealHeartShock.png")
    save_png(wisps, SPR_OUT / "SealHeartWisps.png")

    # 5. Spawn Torii Gate & Outer Decor (from SpawnToriiAndDecorSheet.jpg)
    decor = Image.open(MASTERS / "SpawnToriiAndDecorSheet.jpg")
    torii_raw = remove_white_matte(extract_panel(decor, 0.00, 0.37), open_holes_min=160)
    sakura_raw = remove_white_matte(extract_panel(decor, 0.37, 0.79), open_holes_min=90)
    lantern_raw = keep_largest_component(remove_white_matte(extract_panel(decor, 0.79, 1.00), open_holes_min=120))
    save_png(crop_and_fit(torii_raw, 384, 512, margin=14, bottom_align=True), SPR_OUT / "SpawnToriiGate.png")
    save_png(crop_and_fit(sakura_raw, 512, 384, margin=14, bottom_align=True), SPR_OUT / "PropSakuraBranch.png")
    save_png(crop_and_fit(lantern_raw, 256, 384, margin=14, bottom_align=True), SPR_OUT / "PropStoneLantern.png")

    manifest = {
        "masters": {
            p.name: sha256_file(p) for p in sorted(MASTERS.glob("*.jpg"))
        },
        "outputs": outputs,
    }
    MANIFEST_PATH.write_text(json.dumps(manifest, indent=2, sort_keys=True) + "\n", encoding="utf-8")
    print(f"Prepared {len(outputs)} battlefield art assets. Manifest: {MANIFEST_PATH}")


if __name__ == "__main__":
    main()
