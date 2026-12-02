#!/usr/bin/env python3
"""Deterministic battlefield art preparation for VEILWARD ART.REWORK.2b (Hybrid A + Calm B).

Produces all runtime Textures and Sprites for Battle.unity directly from original
project masters in Masters/ and References/ART_REWORK_2/:
- Calm Concept B 3-layer backdrop (misty karst mountains, rolling mid clouds,
  deep lower cloud sea) + under-cliff cloud skirt catching both waterfalls.
- Hand-painted broad-tonal jade-moss plateau with embedded S-road ambient shadow,
  organic grass tufts, and dark-inked terraced perimeter contour.
- Bold terraced mossy rock cliff texture (`IslandCliffSide.jpg`).
- Embedded warm sandstone flagstone road (`BattleRoadFlagstone.png`, RGBA with
  organic mossy-earth feathered borders).
- Sculpted stone waterfall spring basins (left/right) + hand-inked turquoise
  waterfalls dissolving smoothly into clouds.
- Heroic walk-under Torii entrance split into Back (rear pillar + arch + shimenawa)
  and Front (front pillar + lantern) for true 2.5D enemy walk-through depth.
- Cohesive high-contrast Concept A Seal Heart (stepped octagonal dark-slate dais
  with front-left sandstone stairs from SealHeartV2NormalSheet.jpg, faceted
  amber-jade crystal, tilted Eastern runic halo ring, and crimson leak cue).
"""

from collections import deque
import hashlib
import json
import math
from pathlib import Path
import random

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parent
REPO = ROOT.parents[2]
MASTERS = ROOT / "Masters"
REF_2A = REPO / "ArtSource" / "References" / "ART_REWORK_2"
TEX_OUT = REPO / "Assets" / "_Game" / "Art" / "Textures" / "Battlefield"
SPR_OUT = REPO / "Assets" / "_Game" / "Art" / "Sprites" / "Battlefield"
MANIFEST_PATH = ROOT / "battlefield_hashes.json"

# Exact UV bounds matching BattleEnvironmentBuilder.CreateIslandTopMesh()
ISLAND_MIN_X, ISLAND_MAX_X = -8.2, 7.2
ISLAND_MIN_Z, ISLAND_MAX_Z = -6.0, 4.8


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def island_rim_polygon(count: int = 48) -> list[tuple[float, float]]:
    """Shared deterministic sculpted terraced island perimeter matching BattleEnvironmentBuilder.cs."""
    cx, cz = -0.5, -0.5
    rx, rz = 7.18, 4.96
    pts = []
    for i in range(count):
        a = i * (2.0 * math.pi / count)
        ca = math.cos(a)
        sa = math.sin(a)
        sx = math.copysign(abs(ca) ** (2.0 / 4.4), ca)
        sz = math.copysign(abs(sa) ** (2.0 / 4.4), sa)
        wx = cx + sx * rx
        wz = cz + sz * rz
        # Organic rocky edge modulation (strictly outward or neutral around playable [-6.5, 5.5] x [-4.5, 3.5])
        wobble = 0.10 * math.sin(a * 5.0 + 0.35) + 0.07 * math.cos(a * 9.0 - 0.5)
        wx += sx * wobble
        wz += sz * wobble
        # Bold terraced front rock buttresses along southern cliff edge (z < -4.4)
        if wz < -4.2:
            # Center-front broad rocky terrace spur + front-left & front-right stepped buttresses
            b_left = 0.28 * math.exp(-((wx - (-3.7)) / 1.35) ** 2)
            b_mid = 0.44 * math.exp(-((wx - (-0.4)) / 1.75) ** 2)
            b_right = 0.26 * math.exp(-((wx - 2.35) / 1.20) ** 2)
            # Slight rocky alcoves at waterfall basin heads (-5.65 and +4.05)
            notch_l = -0.16 * math.exp(-((wx - (-5.65)) / 0.85) ** 2)
            notch_r = -0.14 * math.exp(-((wx - 4.05) / 0.85) ** 2)
            wz -= (b_left + b_mid + b_right + notch_l + notch_r)
        pts.append((wx, wz))
    return pts


def world_to_island_px(wx: float, wz: float, size: int) -> tuple[float, float]:
    u = (wx - ISLAND_MIN_X) / (ISLAND_MAX_X - ISLAND_MIN_X)
    v = (wz - ISLAND_MIN_Z) / (ISLAND_MAX_Z - ISLAND_MIN_Z)
    # Unity UV v=0 is bottom of PNG (y = size-1), v=1 is top (y = 0)
    return u * (size - 1), (1.0 - v) * (size - 1)


def _is_white(r: int, g: int, b: int, min_ch: int = 234, max_spread: int = 24) -> bool:
    return min(r, g, b) >= min_ch and (max(r, g, b) - min(r, g, b)) <= max_spread


def remove_white_matte(img: Image.Image, min_ch: int = 234, max_spread: int = 24, open_holes_min: int = 120) -> Image.Image:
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

    for y in range(h):
        row = y * w
        for x in range(w):
            if bg[row + x]:
                px[x, y] = (0, 0, 0, 0)

    # Decontaminate 1-2px bright white fringe toward dark ink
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
                if lum > 202 and spread < 42:
                    a = max(0, min(255, int((242 - lum) / 40.0 * 255)))
                    if a < 22:
                        px[x, y] = (0, 0, 0, 0)
                    else:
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


def add_subtle_ink_rim(rgba: Image.Image, rim_color=(26, 33, 42), radius: int = 2, alpha_boost: float = 0.85) -> Image.Image:
    """Reinforce crisp dark-ink silhouette outline on small mobile sprites without thickening interiors."""
    a = rgba.getchannel("A")
    dilated = a.filter(ImageFilter.MaxFilter(radius * 2 + 1))
    outline = Image.new("RGBA", rgba.size, (*rim_color, 0))
    op = outline.load()
    dp = dilated.load()
    ap = a.load()
    w, h = rgba.size
    for y in range(h):
        for x in range(w):
            da = dp[x, y]
            oa = ap[x, y]
            if da > 20 and oa < 220:
                op[x, y] = (*rim_color, int(min(255, da * alpha_boost)))
    return Image.alpha_composite(outline, rgba)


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
    shifted = ImageChops.offset(rgb, w // 2, 0)
    out = shifted.copy()
    p_orig = rgb.load()
    p_out = out.load()
    cx = w // 2
    for x in range(cx - bw, cx + bw):
        t = (x - (cx - bw)) / float(2 * bw)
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
    """Warm weathered sandstone flagstones embedded into mossy terrain with organic RGBA edges."""
    master = Image.open(MASTERS / "RoadFlagstone.jpg").convert("RGB")
    mw, mh = master.size
    top_curb = master.crop((0, 0, mw, int(mh * 0.13)))
    mid_stones = master.crop((0, int(mh * 0.13), mw, int(mh * 0.64)))
    bot_curb = master.crop((0, int(mh * 0.87), mw, mh))

    composed = Image.new("RGB", (mw, mh))
    curb_h = int(mh * 0.13)
    composed.paste(top_curb.resize((mw, curb_h), Image.Resampling.LANCZOS), (0, 0))
    composed.paste(mid_stones.resize((mw, mh - 2 * curb_h), Image.Resampling.LANCZOS), (0, curb_h))
    composed.paste(bot_curb.resize((mw, curb_h), Image.Resampling.LANCZOS), (0, mh - curb_h))

    seamless = make_horizontally_seamless(composed, blend_frac=0.09, size=(1024, 512))
    # Slightly warmer sunlit sandstone center so road reads cleanly against jade-moss grass & dark towers
    seamless = ImageEnhance.Color(seamless).enhance(1.08)
    seamless = ImageEnhance.Brightness(seamless).enhance(1.04)

    # Convert to RGBA with organic mossy-earth border blending (no hard rectangular sticker edge!)
    rgba = seamless.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()
    rng = random.Random(20261222)

    # Compute periodic scalloped border profile (seamless in x!)
    def edge_offset(x: int, seed_phase: float) -> float:
        t = (x / float(w)) * 2.0 * math.pi
        return (
            18.0
            + 7.5 * math.sin(t * 6.0 + seed_phase)
            + 4.5 * math.cos(t * 13.0 - seed_phase * 1.4)
            + 2.5 * math.sin(t * 23.0 + seed_phase * 0.7)
        )

    for x in range(w):
        top_cut = edge_offset(x, 0.4)
        bot_cut = h - 1 - edge_offset(x, 2.1)
        for y in range(h):
            r, g, b, _ = px[x, y]
            # Distance inward from organic scalloped edge
            d_top = y - top_cut
            d_bot = bot_cut - y
            d = min(d_top, d_bot)
            if d <= 0:
                px[x, y] = (72, 102, 78, 0)
            elif d < 16:
                # Smooth alpha feather + subtle dark mossy earth rim embedding stone curb into soil
                t = d / 16.0
                alpha = int(255 * (t * t * (3 - 2 * t)))
                # Subtle dark-ink soil crease right along stone curb lip (d in 10..24)
                soil_mix = 1.0 - t
                nr = int(r * (1.0 - 0.55 * soil_mix) + 42 * 0.55 * soil_mix)
                ng = int(g * (1.0 - 0.45 * soil_mix) + 60 * 0.45 * soil_mix)
                nb = int(b * (1.0 - 0.50 * soil_mix) + 48 * 0.50 * soil_mix)
                px[x, y] = (nr, ng, nb, alpha)
            elif d < 32:
                # Subtle weathered ink shadow just inside stone curb
                t = (d - 16) / 16.0
                ink_shade = 0.78 + 0.22 * t
                px[x, y] = (int(r * ink_shade), int(g * ink_shade), int(b * ink_shade), 255)
            else:
                px[x, y] = (r, g, b, 255)

    # Paint tiny organic mossy grass tufts creeping softly over the curb edges (periodic x)
    tufts = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    td = ImageDraw.Draw(tufts)
    for _ in range(95):
        cx = rng.randint(0, w - 1)
        top_side = rng.random() < 0.5
        base_y = int(edge_offset(cx, 0.4) + rng.randint(6, 28)) if top_side else int(h - 1 - edge_offset(cx, 2.1) - rng.randint(6, 28))
        rx = rng.randint(8, 22)
        ry = rng.randint(4, 10)
        col = (82, 114, 78, 175) if rng.random() > 0.4 else (64, 96, 72, 165)
        for ox in (-w, 0, w):
            td.ellipse([cx + ox - rx, base_y - ry, cx + ox + rx, base_y + ry], fill=col)
    tufts = tufts.filter(ImageFilter.GaussianBlur(radius=1.4))
    # Mask tufts to road alpha so they sit cleanly on the stone rim
    tp = tufts.load()
    for y in range(h):
        for x in range(w):
            ra = px[x, y][3]
            if ra < 255:
                tr, tg, tb, ta = tp[x, y]
                tp[x, y] = (tr, tg, tb, int(ta * (ra / 255.0)))
    return Image.alpha_composite(rgba, tufts)


def build_island_cliff() -> Image.Image:
    """Chunky hand-inked terraced rock cliff texture with mossy overhangs and misty base."""
    master = Image.open(MASTERS / "IslandCliffSide.jpg").convert("RGB")
    seamless = make_horizontally_seamless(master, blend_frac=0.09, size=(1024, 512))
    # Enhance contrast slightly so stepped rock terraces, ink cracks, and moss shelves read clearly on mobile
    seamless = ImageEnhance.Contrast(seamless).enhance(1.12)
    seamless = ImageEnhance.Color(seamless).enhance(1.06)
    return seamless


def build_island_grass_top() -> Image.Image:
    """Hand-painted broad-tonal jade-moss plateau with embedded S-road shading & dark-ink rim."""
    size = 1024
    rng = random.Random(20261229)

    # 1. Base rich jade-moss tone matching Concept A master
    base = Image.new("RGB", (size, size), (88, 126, 94))

    def painterly_patch_layer(grid_n: int, lo: tuple, hi: tuple, seed_offset: int) -> Image.Image:
        r_local = random.Random(20261229 + seed_offset)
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
        return small.resize((size, size), Image.Resampling.BICUBIC)

    # Broad painterly watercolor tonal sweeps (large soft patches so terrain looks hand-painted yet calm!)
    broad = painterly_patch_layer(6, (66, 102, 82), (114, 148, 102), 11)
    mid = painterly_patch_layer(14, (74, 112, 86), (108, 142, 98), 23)
    img = Image.blend(base, broad, 0.72)
    img = Image.blend(img, mid, 0.34).convert("RGBA")

    # 2. Richer hand-painted light/shadow & moss/grass tonal patches breaking up uniform meadows
    # (low local frequency & gentle contrast so all 81 buildable cells stay open and readable even without towers!)
    pools = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    pd = ImageDraw.Draw(pools)
    sunlit_patches = [
        (-3.6, 1.4, 2.6, 1.5, (132, 164, 106, 86)),   # upper-left sunlit glade
        (-1.6, 2.5, 2.2, 1.2, (124, 158, 102, 76)),   # upper-center moss warmth
        (-2.2, -0.5, 2.1, 1.3, (128, 160, 104, 72)),  # mid-left warm sweep
        (2.4, 2.3, 2.4, 1.4, (128, 160, 104, 82)),    # upper-right meadow near Heart
        (2.6, -1.0, 2.5, 1.5, (126, 158, 102, 82)),   # lower-right sunlit clearing
        (0.9, -3.0, 2.2, 1.2, (118, 150, 98, 72)),    # south-center clearing
        (-4.6, -3.3, 2.0, 1.1, (118, 148, 98, 64)),   # south-west moss patch
    ]
    moss_dapples = [
        (-5.2, 0.2, 1.8, 1.3, (64, 100, 78, 76)),     # cool mossy pocket left
        (-2.8, 2.9, 1.9, 1.0, (60, 96, 76, 74)),      # northern moss band
        (-1.2, -3.2, 1.9, 1.1, (62, 98, 78, 70)),     # south-left cool moss
        (1.6, 0.5, 1.7, 1.2, (64, 100, 80, 68)),      # mid-right mossy patch
        (4.2, -0.2, 2.0, 1.3, (60, 96, 76, 76)),      # east meadow cool patch
        (2.8, -3.2, 2.1, 1.1, (56, 92, 74, 78)),      # southeast moss bank
    ]
    shadow_patches = [
        (-6.0, 2.5, 2.6, 1.8, (48, 80, 68, 84)),
        (-5.6, -4.4, 2.4, 1.3, (44, 74, 66, 86)),
        (0.0, -4.7, 3.6, 1.3, (46, 76, 66, 84)),
        (5.2, -3.4, 2.5, 1.8, (48, 80, 70, 86)),
        (5.5, 2.9, 1.9, 1.3, (52, 84, 72, 68)),
        (-0.8, 3.8, 4.4, 1.1, (54, 88, 74, 66)),
    ]
    for wx, wz, rx_u, rz_u, col in sunlit_patches + moss_dapples + shadow_patches:
        cx, cy = world_to_island_px(wx, wz, size)
        rx_px = rx_u / (ISLAND_MAX_X - ISLAND_MIN_X) * size
        ry_px = rz_u / (ISLAND_MAX_Z - ISLAND_MIN_Z) * size
        pd.ellipse([cx - rx_px, cy - ry_px, cx + rx_px, cy + ry_px], fill=col)
    pools = pools.filter(ImageFilter.GaussianBlur(radius=28.0))
    img = Image.alpha_composite(img, pools)

    # 3. Soft embedded mossy-earth shadow framing the curved S-road + worn stone thresholds at Torii & Seal Heart
    road_ao = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    rd = ImageDraw.Draw(road_ao)
    route_pts = [
        world_to_island_px(-5.48, -2.0, size),
        world_to_island_px(-0.56, -2.0, size),
        world_to_island_px(-0.16, -1.84, size),
        world_to_island_px(0.0, -1.44, size),
        world_to_island_px(0.0, 1.44, size),
        world_to_island_px(0.16, 1.84, size),
        world_to_island_px(0.56, 2.0, size),
        world_to_island_px(5.00, 2.0, size),
    ]
    rd.line(route_pts, fill=(44, 70, 56, 72), width=78, joint="curve")
    rd.line(route_pts, fill=(34, 54, 44, 82), width=58, joint="curve")

    # Warm weathered earth/stone wear softly framing the Torii entrance threshold and Seal Heart staircase landing
    wear = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    wd = ImageDraw.Draw(wear)
    for wx, wz, rx_u, rz_u, col in [
        (-5.25, -2.0, 0.72, 0.62, (132, 126, 94, 78)),   # worn earth beneath Torii threshold
        (4.55, 2.0, 0.85, 0.68, (148, 136, 102, 92)),    # stone landing approach leading into Seal Heart stairs
    ]:
        cx, cy = world_to_island_px(wx, wz, size)
        rx_px = rx_u / (ISLAND_MAX_X - ISLAND_MIN_X) * size
        ry_px = rz_u / (ISLAND_MAX_Z - ISLAND_MIN_Z) * size
        wd.ellipse([cx - rx_px, cy - ry_px, cx + rx_px, cy + ry_px], fill=col)
    img = Image.alpha_composite(img, wear.filter(ImageFilter.GaussianBlur(radius=12.0)))

    # Grounded soft contact shadows under Torii pillars/arch, Seal Heart dais/stairs, sakura, lanterns, rocks & basins
    contact_shadows = [
        (-5.06, -2.00, 0.72, 0.62, (24, 38, 36, 98)),    # Torii archway shadow
        (-5.30, -1.52, 0.30, 0.24, (20, 32, 32, 118)),   # Torii back pillar base
        (-4.84, -2.44, 0.30, 0.24, (20, 32, 32, 118)),   # Torii front pillar base
        (4.92, 2.00, 1.08, 0.82, (22, 36, 38, 118)),     # Seal Heart stepped dais shadow
        (4.44, 1.96, 0.50, 0.40, (26, 40, 38, 86)),      # Seal Heart stairs foot shadow
        (-7.45, 2.20, 0.82, 0.52, (26, 42, 38, 96)),     # Sakura left
        (6.48, -1.45, 0.80, 0.50, (26, 42, 38, 96)),     # Sakura right
        (-7.05, 1.05, 0.38, 0.26, (26, 40, 36, 88)),
        (-7.00, -3.55, 0.36, 0.25, (26, 40, 36, 88)),
        (6.10, -2.55, 0.38, 0.26, (26, 40, 36, 88)),
        # Peripheral rock & foliage cluster soft shadows (strictly outside playable [-6.5,5.5] x [-4.5,3.5])
        (-6.75, -4.35, 0.52, 0.34, (26, 42, 38, 86)),
        (-4.68, -4.85, 0.50, 0.32, (26, 42, 38, 86)),
        (3.05, -4.88, 0.50, 0.32, (26, 42, 38, 86)),
        (5.22, -4.55, 0.52, 0.34, (26, 42, 38, 86)),
        (-3.85, 4.02, 0.50, 0.32, (26, 42, 38, 82)),
        (1.65, 4.08, 0.50, 0.32, (26, 42, 38, 82)),
        (6.22, 0.35, 0.48, 0.32, (26, 42, 38, 84)),
        (-0.85, -4.95, 0.56, 0.32, (26, 42, 38, 86)),
    ]
    for wx, wz, rx_u, rz_u, col in contact_shadows:
        cx, cy = world_to_island_px(wx, wz, size)
        rx_px = rx_u / (ISLAND_MAX_X - ISLAND_MIN_X) * size
        ry_px = rz_u / (ISLAND_MAX_Z - ISLAND_MIN_Z) * size
        rd.ellipse([cx - rx_px, cy - ry_px, cx + rx_px, cy + ry_px], fill=col)
    road_ao = road_ao.filter(ImageFilter.GaussianBlur(radius=13.0))
    img = Image.alpha_composite(img, road_ao)

    # 4. Hand-painted organic grass-tuft clusters & delicate moss-pebble flecks (calm, low local contrast!)
    tufts = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    td = ImageDraw.Draw(tufts)
    for _ in range(280):
        cx = rng.randint(52, size - 52)
        cy = rng.randint(52, size - 52)
        warm = rng.random() > 0.44
        col = (130, 166, 108, 58) if warm else (50, 84, 68, 62)
        for dx, h_blade in ((-5, 7), (-1, 11), (3, 8), (6, 5)):
            td.line([(cx + dx, cy), (cx + dx + rng.randint(-2, 2), cy - h_blade)], fill=col, width=2)
    # Subtle small organic moss patches & pale-stone flecks near road edges & outer meadow corners
    for _ in range(95):
        cx = rng.randint(72, size - 72)
        cy = rng.randint(72, size - 72)
        r_p = rng.randint(3, 7)
        col = (138, 154, 126, 46) if rng.random() > 0.5 else (62, 96, 76, 48)
        td.ellipse([cx - r_p, cy - int(r_p * 0.7), cx + r_p, cy + int(r_p * 0.7)], fill=col)
    tufts = tufts.filter(ImageFilter.GaussianBlur(radius=0.8))
    img = Image.alpha_composite(img, tufts)

    # 5. Hand-inked mossy rim highlight + crisp dark-ink border tracing the exact sculpted rim polygon,
    #    CLEANLY BROKEN across the two stone waterfall basins so no straight rim line cuts across either pool!
    rim_world = island_rim_polygon(48)
    rim_px = [world_to_island_px(wx, wz, size) for wx, wz in rim_world]

    def skip_rim_ink(wx: float, wz: float) -> bool:
        # По южной фронтальной кромке (wz < -4.2) верхняя текстура плавно переходит в рисованный
        # волнистый мшистый карниз BattleIslandCliff и в чаши водопадов — без прямой линии поверх травы и воды!
        return wz < -4.20

    rim_layer = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    rld = ImageDraw.Draw(rim_layer)
    ink_rim = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    idraw = ImageDraw.Draw(ink_rim)
    inner_px = [
        world_to_island_px(-0.5 + (wx + 0.5) * 0.982, -0.5 + (wz + 0.5) * 0.976, size)
        for wx, wz in rim_world
    ]
    n_rim = len(rim_world)
    for i in range(n_rim):
        j = (i + 1) % n_rim
        if skip_rim_ink(*rim_world[i]) or skip_rim_ink(*rim_world[j]):
            continue
        rld.line([rim_px[i], rim_px[j]], fill=(42, 68, 54, 155), width=26)
        idraw.line([rim_px[i], rim_px[j]], fill=(28, 36, 44, 235), width=8)
        idraw.line([inner_px[i], inner_px[j]], fill=(126, 160, 106, 90), width=5)

    img = Image.alpha_composite(img, rim_layer.filter(ImageFilter.GaussianBlur(radius=6.0)))
    img = Image.alpha_composite(img, ink_rim.filter(ImageFilter.GaussianBlur(radius=0.8)))

    return img.convert("RGB")


def build_calm_b_backdrops():
    """Calm Concept B 3-layer backdrop calibrated to exact orthographic frustum (26.5 x 13.8 u):
    - Layer 0 (Sky): twilight sage-teal gradient + clearly readable yet soft distant mountain silhouettes
      (zero moon, zero pagoda, low contrast).
    - Layer 1 (Mid Clouds): distinct soft painted rolling cloud banks floating behind island flanks.
    - Layer 2 (Near Mist): deep twilight indigo-lavender rolling cloud sea behind the cliff.
    - Layer 3 (Cloud Skirt): foreground soft cloud billows tucked under the cliff catching waterfalls.
    """
    w, h = 1024, 576
    sky = Image.new("RGB", (w, h))
    sp = sky.load()
    stops = [
        (0.00, (112, 138, 146)),  # calm misty teal-slate zenith
        (0.24, (138, 164, 164)),  # soft misty horizon glow
        (0.46, (152, 178, 170)),  # luminous pale-jade valley mist behind island top
        (0.66, (108, 132, 146)),  # cool slate mid-depth
        (0.84, (74, 92, 118)),    # deep cloud-indigo lower sky
        (1.00, (54, 68, 96)),     # deep twilight abyss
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
            hx = x / float(w - 1)
            lift = int(10 * math.sin(hx * math.pi) * max(0.0, 1.0 - abs(f - 0.36) * 2.8))
            sp[x, y] = (min(255, c[0] + lift), min(255, c[1] + lift + 3), min(255, c[2] + lift))

    # Distant misty karst mountain monoliths (upper-left & upper-right above island, Concept B style, NO moon/pagoda!)
    # Painted with smooth vertical atmospheric haze fade (zero dark halo outline!)
    def paint_mountain_layer(base_rgb: Image.Image, profile_pts: list[tuple[int, int]], peak_col: tuple[int, int, int],
                             base_mist_col: tuple[int, int, int], max_alpha: float, y_mist_start: int, y_mist_end: int,
                             blur_r: float) -> Image.Image:
        mask = Image.new("L", (w, h), 0)
        md = ImageDraw.Draw(mask)
        md.polygon(profile_pts + [(w, h), (0, h)], fill=255)
        mask = mask.filter(ImageFilter.GaussianBlur(radius=blur_r))
        layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        lp = layer.load()
        mp = mask.load()
        for yy in range(h):
            # Vertical atmospheric perspective: crispest at crest, dissolving into valley mist below
            mist_t = max(0.0, min(1.0, (yy - y_mist_start) / float(max(1, y_mist_end - y_mist_start))))
            mist_t = mist_t * mist_t * (3.0 - 2.0 * mist_t)
            cr = int(peak_col[0] + (base_mist_col[0] - peak_col[0]) * mist_t)
            cg = int(peak_col[1] + (base_mist_col[1] - peak_col[1]) * mist_t)
            cb = int(peak_col[2] + (base_mist_col[2] - peak_col[2]) * mist_t)
            row_a = max_alpha * (1.0 - 0.55 * mist_t)
            for xx in range(w):
                m = mp[xx, yy]
                if m > 0:
                    lp[xx, yy] = (cr, cg, cb, int(m * row_a))
        return Image.alpha_composite(base_rgb.convert("RGBA"), layer)

    # Smooth far misty karst spires (matching Concept B calm silhouette framing upper-left & upper-right sky)
    far_profile = [
        (0, 224), (48, 212), (82, 168), (110, 108), (132, 102), (154, 114),
        (182, 166), (212, 152), (242, 160), (284, 206), (360, 224), (470, 216),
        (595, 226), (695, 202), (746, 134), (774, 88), (804, 84), (828, 102),
        (856, 164), (890, 134), (918, 140), (952, 188), (1024, 206),
    ]
    sky_rgba = paint_mountain_layer(sky, far_profile, peak_col=(104, 128, 138), base_mist_col=(146, 172, 168),
                                    max_alpha=0.72, y_mist_start=115, y_mist_end=280, blur_r=2.2)

    # Closer softer mountain shoulders framing far-left & far-right flanks
    mid_profile = [
        (0, 198), (38, 178), (76, 172), (118, 194), (174, 232), (260, 252),
        (430, 260), (620, 256), (780, 238), (860, 196), (924, 164), (976, 162), (1024, 178),
    ]
    sky_rgba = paint_mountain_layer(sky_rgba.convert("RGB"), mid_profile, peak_col=(90, 114, 130),
                                    base_mist_col=(136, 162, 162), max_alpha=0.78, y_mist_start=165, y_mist_end=310, blur_r=2.8)

    # Luminous pale-jade atmospheric mist band veiling mountain bases (keeps background calmer than island!)
    valley_mist = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    vmd = ImageDraw.Draw(valley_mist)
    for y in range(165, 345):
        t = 1.0 - abs(y - 250) / 90.0
        a = int(max(0.0, t) ** 1.3 * 128)
        vmd.line([(0, y), (w, y)], fill=(152, 176, 170, a))
    sky = Image.alpha_composite(sky_rgba, valley_mist).convert("RGB")

    # Layer 1: Soft rolling mid-distance cloud banks (clearly readable pale-sage crests floating behind island flanks!)
    cw, ch = 1024, 512
    clouds = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    cd = ImageDraw.Draw(clouds)
    rng = random.Random(1302029)
    # Soft pale sunlit cloud crests around y = 32%..50% (floating cleanly behind island flanks & upper horizon)
    for i in range(20):
        cx = int(i * (cw / 18.0) + rng.randint(-28, 28))
        cy = int(ch * 0.36 + math.sin(i * 0.68) * 32 + rng.randint(-12, 14))
        rx = rng.randint(82, 148)
        ry = rng.randint(36, 60)
        cd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(168, 188, 192, 165))
    # Main mid-tone slate-teal cloud pillows
    for i in range(22):
        cx = int(i * (cw / 20.0) + rng.randint(-26, 26))
        cy = int(ch * 0.48 + math.cos(i * 0.72) * 28 + rng.randint(-12, 16))
        rx = rng.randint(86, 156)
        ry = rng.randint(42, 70)
        cd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(116, 138, 154, 195))
    cd.rectangle([0, int(ch * 0.54), cw, ch], fill=(86, 106, 130, 210))
    # Lower twilight indigo cloud pillows
    for i in range(18):
        cx = int(i * (cw / 16.0) + rng.randint(-30, 30))
        cy = int(ch * 0.70 + math.sin(i * 0.9) * 24)
        rx = rng.randint(96, 170)
        ry = rng.randint(48, 84)
        cd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(68, 84, 116, 235))
    cd.rectangle([0, int(ch * 0.78), cw, ch], fill=(56, 70, 102, 250))
    clouds = clouds.filter(ImageFilter.GaussianBlur(radius=6.5))

    # Layer 2: Near lower mist & lavender-indigo cloud sea wrapping behind the cliff skirt
    near = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    nd = ImageDraw.Draw(near)
    for i in range(18):
        cx = int(i * (cw / 16.0) + rng.randint(-28, 28))
        cy = int(ch * 0.64 + math.sin(i * 0.95) * 24)
        rx = rng.randint(88, 158)
        ry = rng.randint(36, 62)
        nd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(134, 150, 174, 155))
    for i in range(16):
        cx = int(i * (cw / 14.0) + rng.randint(-30, 30))
        cy = int(ch * 0.79 + math.cos(i * 0.85) * 20)
        rx = rng.randint(105, 185)
        ry = rng.randint(44, 76)
        nd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(88, 100, 134, 215))
    nd.rectangle([0, int(ch * 0.86), cw, ch], fill=(66, 78, 112, 235))
    near = near.filter(ImageFilter.GaussianBlur(radius=8.5))

    # Layer 3: Foreground under-cliff cloud skirt (catches waterfall mist cleanly beneath front cliffs!)
    sw, sh = 1024, 256
    skirt = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
    sd = ImageDraw.Draw(skirt)
    # Soft pale mist puffs right where the two waterfalls plunge (x~21% and x~79%) + sweeping cloud bank below
    puff_specs = [
        (145, 128, 125, 58, (168, 184, 208, 195)),
        (218, 104, 105, 54, (206, 222, 234, 215)),  # left waterfall splash cloud catch
        (335, 148, 145, 62, (132, 148, 178, 180)),
        (500, 154, 175, 64, (124, 138, 172, 185)),
        (665, 148, 145, 62, (136, 150, 180, 180)),
        (792, 104, 105, 54, (206, 222, 234, 215)),  # right waterfall splash cloud catch
        (880, 128, 125, 58, (162, 178, 204, 195)),
        (60, 154, 120, 60, (118, 134, 168, 190)),
        (964, 154, 120, 60, (118, 134, 168, 190)),
    ]
    for cx, cy, rx, ry, col in puff_specs:
        sd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=col)
    for i in range(14):
        cx = int(i * (sw / 12.0))
        cy = 200 + int(14 * math.sin(i * 1.1))
        sd.ellipse([cx - 135, cy - 58, cx + 135, cy + 58], fill=(92, 104, 142, 225))
    skirt = skirt.filter(ImageFilter.GaussianBlur(radius=12.0))
    skp = skirt.load()
    for y in range(sh):
        top_fade = min(1.0, y / 46.0)
        bot_fade = min(1.0, (sh - 1 - y) / 18.0)
        fade = top_fade * bot_fade
        for x in range(sw):
            r, g, b, a = skp[x, y]
            skp[x, y] = (r, g, b, int(a * fade))

    return sky, clouds, near, skirt


def build_waterfall_basin(flip: bool = False) -> Image.Image:
    """Extract the real hand-painted Style B carved mossy stone waterfall spring basins + mist cascade
    directly from the approved Concept A environment master (`concept_a_environment_master.jpg`).
    """
    src = Image.open(REF_2A / "concept_a_environment_master.jpg").convert("RGBA")
    if not flip:
        # Left mossy stone spring basin + rocky outcrop + cascading water dissolving into clouds
        crop = src.crop((125, 462, 305, 738))
        poly = [
            (20, 42), (48, 14), (92, 10), (144, 24), (168, 52), (170, 82),
            (142, 108), (124, 142), (102, 162), (76, 160), (62, 186), (62, 268),
            (22, 268), (22, 140), (12, 76),
        ]
    else:
        # Right mossy stone spring basin + rocky outcrop + cascading water dissolving into clouds
        crop = src.crop((1040, 468, 1215, 738))
        poly = [
            (6, 46), (48, 18), (94, 8), (138, 10), (164, 34), (168, 72),
            (154, 134), (154, 262), (106, 262), (104, 152), (76, 156), (44, 136),
            (24, 96), (6, 66),
        ]
    cw, ch = crop.size
    mask = Image.new("L", (cw, ch), 0)
    md = ImageDraw.Draw(mask)
    md.polygon(poly, fill=255)
    # Feather outer boundary 2px for clean integration onto the island rim, and dissolve lower waterfall smoothly into clouds
    mask = mask.filter(ImageFilter.GaussianBlur(radius=1.8))
    mp = mask.load()
    for y in range(ch):
        if y > ch - 92:
            t = (y - (ch - 92)) / 92.0
            fade = max(0.0, 1.0 - t ** 1.35)
            for x in range(cw):
                mp[x, y] = int(mp[x, y] * fade)
    out = crop.copy()
    out.putalpha(mask)
    # Resize crisply to 384x512 preserving aspect
    out = crop_and_fit(out, 384, 512, margin=10, bottom_align=False)
    out = enhance_sprite_contrast(out, contrast=1.06, saturation=1.08, ink_radius=0)
    return out


def build_waterfall_ribbon() -> Image.Image:
    """Hand-painted turquoise-white cascading waterfall ribbon dissolving cleanly into clouds below."""
    w, h = 256, 512
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    # Flowing water body (starts slightly below top y=8 to tuck seamlessly under stone basin spill lip)
    for y in range(6, h - 24):
        t = (y - 6) / float(h - 30)
        half_w = int(64 * (1.0 - 0.16 * t) + 5 * math.sin(t * 10.0))
        # Smooth dissolve into cloud sea over the lower 38% (so water visibly vanishes into clouds!)
        fade_bot = 1.0 - max(0.0, (t - 0.58) / 0.42) ** 1.45
        fade_top = min(1.0, (y - 6) / 14.0)
        alpha = int(242 * fade_bot * fade_top)
        r = int(162 + 64 * (1.0 - t))
        g = int(208 + 34 * (1.0 - t))
        b = int(220 + 26 * (1.0 - t))
        draw.line([(128 - half_w, y), (128 + half_w, y)], fill=(r, g, b, alpha))

    # Stylized vertical water streaks & foam bands
    streaks = [
        (-42, 7, (112, 166, 184, 185)),
        (-16, 14, (238, 249, 252, 225)),
        (12, 9, (124, 178, 194, 175)),
        (34, 11, (234, 247, 250, 210)),
    ]
    for ox, sw, col in streaks:
        for y in range(10, h - 55):
            t = (y - 10) / float(h - 65)
            a = int(col[3] * (1.0 - max(0.0, (t - 0.55) / 0.45)))
            cx = 128 + ox + int(3 * math.sin(t * 13.0 + ox))
            draw.line([(cx - sw // 2, y), (cx + sw // 2, y)], fill=(col[0], col[1], col[2], a))

    # Bold dark-ink edge contours tapering off as water enters mist
    for y in range(8, int(h * 0.72)):
        t = (y - 8) / float(h - 30)
        half_w = int(64 * (1.0 - 0.16 * t) + 5 * math.sin(t * 10.0))
        a = int(215 * (1.0 - max(0.0, (t - 0.44) / 0.28)))
        draw.line([(128 - half_w - 4, y), (128 - half_w + 1, y)], fill=(32, 44, 56, a))
        draw.line([(128 + half_w - 1, y), (128 + half_w + 4, y)], fill=(32, 44, 56, a))

    # Soft billowing mist splash cloud at waterfall base (blending into under-cliff clouds!)
    mist = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    md = ImageDraw.Draw(mist)
    md.ellipse([18, h - 220, 238, h - 42], fill=(182, 206, 220, 125))
    md.ellipse([36, h - 185, 220, h - 75], fill=(214, 232, 240, 110))
    mist = mist.filter(ImageFilter.GaussianBlur(radius=22.0))
    # Fade very bottom edge cleanly to 0
    mp = mist.load()
    for y in range(h - 48, h):
        fade = max(0.0, (h - 1 - y) / 48.0)
        for x in range(w):
            r, g, b, a = mp[x, y]
            mp[x, y] = (r, g, b, int(a * fade))
    return Image.alpha_composite(img, mist)


def build_torii_layers(decor_sheet: Image.Image) -> tuple[Image.Image, Image.Image, Image.Image]:
    """Prepare full Torii + Back (rear pillar & arch) + Front (front pillar & lantern) for walk-under passage."""
    torii_raw = remove_white_matte(extract_panel(decor_sheet, 0.00, 0.37), open_holes_min=160)
    # Flip horizontally so the wide 3/4 archway opens left-to-right along the path (-5,-2) -> (0,-2)!
    # After flip: left-rear pillar sits behind road (z=-1.52), right-front pillar sits in front (z=-2.48)!
    torii_flipped = torii_raw.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    full = crop_and_fit(torii_flipped, 384, 512, margin=14, bottom_align=True)
    full = add_subtle_ink_rim(full, rim_color=(24, 30, 38), radius=1, alpha_boost=0.75)

    # Split cleanly into Back (arch, shimenawa, left-rear pillar + rear lantern) and Front (lower right-front pillar + front lantern)
    # In the flipped 384x512 canvas, the right-front pillar runs vertically around x in [235..375], y in [188..505]
    # while the kasagi roof beam & shimenawa span above y < 225.
    back = full.copy()
    front = Image.new("RGBA", full.size, (0, 0, 0, 0))
    bp = back.load()
    fp = front.load()
    w, h = full.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = bp[x, y]
            if a == 0:
                continue
            # Front pillar & hanging front lantern sit on the lower-right side (x >= 232, y >= 214)
            # Clean diagonal cut below lower nuki tie-beam so 0px of front pillar stays on Back!
            if x >= 232 and y >= 214 + int((270 - min(270, x)) * 0.5):
                fp[x, y] = (r, g, b, a)
                bp[x, y] = (0, 0, 0, 0)
    return full, back, front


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
                falloff = (1.0 - r) ** 2.1
                cr = int(255 * (1.0 - 0.22 * r))
                cg = int(246 - 16 * r)
                cb = int(190 + 48 * r)
                gp[x, y] = (cr, cg, cb, int(falloff * 215))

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
                sp[x, y] = (255, int(92 + 95 * ring), int(68 + 45 * ring), int(val * 240))

    # 3. Stylized purple-indigo void smoke wisps around dais base (256x128)
    wisps = Image.new("RGBA", (256, 128), (0, 0, 0, 0))
    wd = ImageDraw.Draw(wisps)
    blobs = [
        (48, 86, 40, 22, (76, 44, 118, 215)),
        (86, 98, 46, 20, (58, 34, 98, 225)),
        (134, 102, 52, 22, (72, 42, 116, 220)),
        (184, 94, 46, 22, (62, 36, 104, 215)),
        (214, 76, 32, 18, (88, 52, 134, 200)),
        (36, 66, 26, 18, (92, 56, 138, 190)),
        (110, 74, 38, 16, (108, 62, 152, 170)),
        (166, 72, 34, 16, (102, 58, 146, 175)),
    ]
    for cx, cy, rx, ry, col in blobs:
        wd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=col)
    wisps = wisps.filter(ImageFilter.GaussianBlur(radius=5.5))
    return glow, shock, wisps


def enhance_sprite_contrast(rgba: Image.Image, contrast: float = 1.15, saturation: float = 1.12, ink_radius: int = 2) -> Image.Image:
    rgb = ImageEnhance.Contrast(rgba.convert("RGB")).enhance(contrast)
    rgb = ImageEnhance.Color(rgb).enhance(saturation)
    out = rgb.convert("RGBA")
    out.putalpha(rgba.getchannel("A"))
    if ink_radius > 0:
        out = add_subtle_ink_rim(out, rim_color=(24, 30, 38), radius=ink_radius, alpha_boost=0.88)
    return out


def extract_peripheral_rock_foliage_props() -> tuple[Image.Image, Image.Image, Image.Image, Image.Image]:
    """Extract 4 hand-painted Style B rock & botanical foliage props from PeripheralRocksAndFoliageSheet.jpg."""
    sheet = Image.open(MASTERS / "PeripheralRocksAndFoliageSheet.jpg")
    rocks_a = remove_white_matte(extract_panel(sheet, 0.00, 0.50, 0.00, 0.50), open_holes_min=60)
    bonsai = remove_white_matte(extract_panel(sheet, 0.50, 1.00, 0.00, 0.50), open_holes_min=45)
    fern = remove_white_matte(extract_panel(sheet, 0.00, 0.50, 0.50, 1.00), open_holes_min=35)
    boulders = remove_white_matte(extract_panel(sheet, 0.50, 1.00, 0.50, 1.00), open_holes_min=60)
    return (
        crop_and_fit(rocks_a, 256, 256, margin=10, bottom_align=True),
        crop_and_fit(bonsai, 256, 256, margin=10, bottom_align=True),
        crop_and_fit(fern, 256, 256, margin=10, bottom_align=True),
        crop_and_fit(boulders, 256, 256, margin=10, bottom_align=True),
    )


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

    # 1. Textures (Concept B calm backdrop + under-cliff cloud skirt + Concept A terraced island/cliff/embedded road/waterfall)
    sky, clouds, mist, skirt = build_calm_b_backdrops()
    save_png(sky, TEX_OUT / "BattleBackdropSky.png")
    save_png(clouds, TEX_OUT / "BattleBackdropClouds.png")
    save_png(mist, TEX_OUT / "BattleBackdropMist.png")
    save_png(skirt, TEX_OUT / "BattleCloudSkirt.png")
    save_png(build_island_grass_top(), TEX_OUT / "BattleIslandTop.png")
    save_png(build_island_cliff(), TEX_OUT / "BattleIslandCliff.png")
    save_png(build_road_flagstone(), TEX_OUT / "BattleRoadFlagstone.png")
    save_png(build_waterfall_ribbon(), TEX_OUT / "BattleWaterfall.png")

    # 2. Waterfall Stone Basins (left & right carved mossy spring bowls)
    save_png(build_waterfall_basin(flip=False), SPR_OUT / "WaterfallBasinLeft.png")
    save_png(build_waterfall_basin(flip=True), SPR_OUT / "WaterfallBasinRight.png")

    # 3. Heart of the Seal normal sprites:
    # - Stepped octagonal dark-slate dais with front-left sandstone stairs from SealHeartV2NormalSheet.jpg
    # - High-contrast faceted amber-jade crystal + Eastern runic halo ring from SealHeartNormalSheet.jpg
    heart_v2 = Image.open(MASTERS / "SealHeartV2NormalSheet.jpg")
    dais_raw = keep_largest_component(remove_white_matte(extract_panel(heart_v2, 0.00, 0.47), open_holes_min=0))
    dais_fit = enhance_sprite_contrast(crop_and_fit(dais_raw, 512, 384, margin=12, bottom_align=True), contrast=1.10, saturation=1.08, ink_radius=2)
    save_png(dais_fit, SPR_OUT / "SealHeartDais.png")

    heart_norm = Image.open(MASTERS / "SealHeartNormalSheet.jpg")
    crys_raw = remove_white_matte(extract_panel(heart_norm, 0.45, 0.62), open_holes_min=0)
    ring_raw = remove_white_matte(extract_panel(heart_norm, 0.61, 1.00), open_holes_min=200)
    crys_fit = enhance_sprite_contrast(crop_and_fit(crys_raw, 256, 384, margin=14, bottom_align=False), contrast=1.18, saturation=1.18, ink_radius=2)
    ring_fit = enhance_sprite_contrast(crop_and_fit(ring_raw, 384, 384, margin=16, bottom_align=False), contrast=1.16, saturation=1.16, ink_radius=2)
    save_png(crys_fit, SPR_OUT / "SealHeartCrystal.png")
    save_png(ring_fit, SPR_OUT / "SealHeartRing.png")

    # 4. Heart of the Seal damaged/leak cue sprites (from SealHeartDamagedSheet.jpg)
    heart_dmg = Image.open(MASTERS / "SealHeartDamagedSheet.jpg")
    crys_dmg_raw = remove_white_matte(extract_panel(heart_dmg, 0.00, 0.42), open_holes_min=0)
    ring_dmg_raw = remove_white_matte(extract_panel(heart_dmg, 0.42, 1.00), open_holes_min=200)
    save_png(enhance_sprite_contrast(crop_and_fit(crys_dmg_raw, 256, 384, margin=14, bottom_align=False), contrast=1.16, saturation=1.15, ink_radius=2), SPR_OUT / "SealHeartCrystalDamaged.png")
    save_png(enhance_sprite_contrast(crop_and_fit(ring_dmg_raw, 384, 384, margin=16, bottom_align=False), contrast=1.14, saturation=1.15, ink_radius=1), SPR_OUT / "SealHeartRingDamaged.png")

    # 5. Heart VFX sprites (glow, shockwave, void wisps)
    glow, shock, wisps = build_heart_vfx_sprites()
    save_png(glow, SPR_OUT / "SealHeartGlow.png")
    save_png(shock, SPR_OUT / "SealHeartShock.png")
    save_png(wisps, SPR_OUT / "SealHeartWisps.png")

    # 6. Spawn Torii Gate (full + Back/Front walk-under layers) & Outer Decor
    decor = Image.open(MASTERS / "SpawnToriiAndDecorSheet.jpg")
    torii_full, torii_back, torii_front = build_torii_layers(decor)
    save_png(torii_full, SPR_OUT / "SpawnToriiGate.png")
    save_png(torii_back, SPR_OUT / "SpawnToriiBack.png")
    save_png(torii_front, SPR_OUT / "SpawnToriiFront.png")

    sakura_raw = remove_white_matte(extract_panel(decor, 0.37, 0.79), open_holes_min=90)
    lantern_raw = keep_largest_component(remove_white_matte(extract_panel(decor, 0.79, 1.00), open_holes_min=120))
    save_png(crop_and_fit(sakura_raw, 512, 384, margin=14, bottom_align=True), SPR_OUT / "PropSakuraBranch.png")
    save_png(crop_and_fit(lantern_raw, 256, 384, margin=14, bottom_align=True), SPR_OUT / "PropStoneLantern.png")

    rocks_a, bonsai, fern, boulders = extract_peripheral_rock_foliage_props()
    save_png(rocks_a, SPR_OUT / "PropMossRocksA.png")
    save_png(bonsai, SPR_OUT / "PropBonsaiShrub.png")
    save_png(fern, SPR_OUT / "PropFernTuft.png")
    save_png(boulders, SPR_OUT / "PropRiverBoulders.png")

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
