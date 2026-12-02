#!/usr/bin/env python3
"""Deterministic battlefield art preparation for VEILWARD ART.REWORK.2b (Hybrid A + Calm B).

Produces all runtime Textures and Sprites for Battle.unity directly from original
project masters in Masters/ and References/ART_REWORK_2/:
- Calm Concept B 3-layer backdrop (misty karst mountains, rolling mid clouds,
  deep lower cloud sea) + under-cliff cloud skirt catching both waterfalls.
- Hand-painted large-form jade-moss island plateau (`BattleIslandTop.png`, 2048x2048)
  with calm sunlit meadow sweeps, broad rim moss banks, painted mossy-earth road
  shoulders (`обочины`), grounded shadows, and sculpted asymmetric perimeter.
- Non-repeating asymmetric panoramic terraced cliff facade (`BattleIslandCliff.png`,
  2048x1024 from `AsymmetricTerracedCliff.jpg`) with massive left-center rock bastion,
  recessed stratified center wall, sweeping right terrace ledges, and moss overhang.
- Broad calm curbed sandstone flagstone road (`BattleRoadFlagstone.png` from
  `BroadFlagstoneRoad.jpg`) with single-row dark-slate curbs and mossy-earth edges.
- Hand-painted Torii stone gateway threshold & short weathered stepping-stone
  approach (`SpawnThreshold.png` from `ToriiThresholdApproach.jpg`).
- Sculpted stone waterfall spring basins (left/right) color-matched to the dark-slate
  cliff terraces so each basin embeds naturally into the front rock ledges.
- Heroic walk-under Torii entrance split into Back (rear pillar + arch + shimenawa)
  and Front (front pillar + lantern) for true 2.5D enemy walk-through depth.
- Monumental unified Concept A Heart of the Seal (`SealHeartV3Sheet.jpg`):
  3-tier dark-slate & bronze octagonal pedestal with horizontal west-facing sandstone
  steps continuing the road straight from (4,2), tall faceted amber-gold/jade crystal,
  and 2-layer orbiting golden runic halo ring (back arc behind + front arc in front).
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
ISLAND_MIN_X, ISLAND_MAX_X = -8.4, 7.4
ISLAND_MIN_Z, ISLAND_MAX_Z = -6.3, 4.8


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def island_rim_polygon(count: int = 64) -> list[tuple[float, float]]:
    """Shared deterministic sculpted asymmetric terraced island perimeter matching BattleEnvironmentBuilder.cs.
    Strictly encloses playable [-6.5, 5.5] x [-4.5, 3.5] with smooth chamfered rocky corners and
    asymmetric front cliff bastions aligned 1-to-1 with AsymmetricTerracedCliff.jpg.
    """
    cx, cz = -0.5, -0.5
    rx, rz = 7.22, 4.94
    pts = []
    for i in range(count):
        a = i * (2.0 * math.pi / count)
        ca = math.cos(a)
        sa = math.sin(a)
        # Smooth chamfered-slab superellipse (n=5.4 -> crisp Concept A rocky corners with zero kinks!)
        sx = math.copysign(abs(ca) ** (2.0 / 5.4), ca)
        sz = math.copysign(abs(sa) ** (2.0 / 5.4), sa)
        wx = cx + sx * rx
        wz = cz + sz * rz
        wobble = 0.08 * math.sin(a * 5.0 + 0.45) + 0.05 * math.cos(a * 9.0 - 0.35)
        wx += sx * wobble
        wz += sz * wobble
        # Strong ASYMMETRIC front cliff terrace geometry (z < -4.2) matching AsymmetricTerracedCliff.jpg:
        #   - Left waterfall rock shelf around x = -5.75
        #   - Massive protruding multi-tier rock bastion on left-center (x = -3.05, jutting +0.62u)
        #   - Dramatic recessed stratified center cliff wall (x = +0.55)
        #   - Sweeping stepped right terrace ledge (x = +2.85, jutting +0.34u)
        #   - Right waterfall rock shelf around x = +4.25
        if wz < -4.2:
            bastion_lc = 0.62 * math.exp(-((wx - (-3.05)) / 1.55) ** 2)
            recess_mid = -0.12 * math.exp(-((wx - 0.55) / 1.35) ** 2)
            ledge_r = 0.34 * math.exp(-((wx - 2.85) / 1.25) ** 2)
            alcove_l = -0.16 * math.exp(-((wx - (-5.75)) / 0.80) ** 2)
            alcove_r = -0.14 * math.exp(-((wx - 4.25) / 0.80) ** 2)
            wz -= (bastion_lc + recess_mid + ledge_r + alcove_l + alcove_r)
        pts.append((wx, wz))
    return pts


def world_to_island_px(wx: float, wz: float, size: int) -> tuple[float, float]:
    u = (wx - ISLAND_MIN_X) / (ISLAND_MAX_X - ISLAND_MIN_X)
    v = (wz - ISLAND_MIN_Z) / (ISLAND_MAX_Z - ISLAND_MIN_Z)
    return u * (size - 1), (1.0 - v) * (size - 1)


def _is_white(r: int, g: int, b: int, min_ch: int = 232, max_spread: int = 26) -> bool:
    return min(r, g, b) >= min_ch and (max(r, g, b) - min(r, g, b)) <= max_spread


def remove_white_matte(img: Image.Image, min_ch: int = 232, max_spread: int = 26, open_holes_min: int = 120) -> Image.Image:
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
                if lum > 200 and spread < 44:
                    a = max(0, min(255, int((242 - lum) / 42.0 * 255)))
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


def crop_and_fit(rgba: Image.Image, target_w: int, target_h: int, margin: int = 10, bottom_align: bool = True) -> Image.Image:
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


def enhance_sprite_contrast(rgba: Image.Image, contrast: float = 1.12, saturation: float = 1.10, ink_radius: int = 2) -> Image.Image:
    rgb = ImageEnhance.Contrast(rgba.convert("RGB")).enhance(contrast)
    rgb = ImageEnhance.Color(rgb).enhance(saturation)
    out = rgb.convert("RGBA")
    out.putalpha(rgba.getchannel("A"))
    if ink_radius > 0:
        out = add_subtle_ink_rim(out, rim_color=(24, 30, 38), radius=ink_radius, alpha_boost=0.88)
    return out


def extract_clean_sandstone_grain(master: Image.Image) -> Image.Image:
    """Extract a completely seam-free, bright warm-sandstone painterly brush tile from BroadFlagstoneRoad.jpg."""
    mw, mh = master.size
    # Sample from the clean upper-left sandstone slab interior (strictly away from vertical & horizontal seams)
    patch = master.crop((int(mw * 0.04), int(mh * 0.22), int(mw * 0.56), int(mh * 0.44)))
    patch = ImageEnhance.Brightness(patch).enhance(1.10)
    patch = ImageEnhance.Color(patch).enhance(0.95)
    patch = ImageEnhance.Contrast(patch).enhance(1.03)
    return patch


def draw_masonry_slab(
    canvas: Image.Image,
    grain: Image.Image,
    x0: int,
    y0: int,
    x1: int,
    y1: int,
    rng: random.Random,
    wrap_w: int = 0,
    wear: float = 0.0,
):
    """Paint a single hand-inked warm light sandstone flagstone slab with bevels, subtle per-stone value variation,
    organic hand-drawn ink mortar outline, and optional weathering cracks (wrapping cleanly if wrap_w > 0)."""
    sw = max(8, x1 - x0)
    sh = max(8, y1 - y0)
    gw, gh = grain.size

    # Pick unique painterly brush sub-patch & flip for zero stone repetition
    crop_w = min(gw, max(64, int(sw * 1.15)))
    crop_h = min(gh, max(48, int(sh * 1.15)))
    ox = rng.randint(0, max(0, gw - crop_w))
    oy = rng.randint(0, max(0, gh - crop_h))
    sub = grain.crop((ox, oy, ox + crop_w, oy + crop_h)).resize((sw, sh), Image.Resampling.BILINEAR)
    if rng.random() > 0.5:
        sub = sub.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    if rng.random() > 0.5:
        sub = sub.transpose(Image.Transpose.FLIP_TOP_BOTTOM)

    # Individual light warm sandstone tone variation (luminous cream-buff / pale ochre / warm stone)
    bright = rng.uniform(0.94, 1.07) - 0.05 * wear
    warm_r = rng.uniform(0.985, 1.025)
    warm_b = rng.uniform(0.96, 1.02)
    sub_rgba = sub.convert("RGBA")
    sp = sub_rgba.load()

    # Hand-inked bevels & rounded stone corners inside the slab rectangle
    for ly in range(sh):
        for lx in range(sw):
            r, g, b, _ = sp[lx, ly]
            # Slight organic hand-drawn edge wobble
            wob = math.sin((lx + x0) * 0.075) * 1.1 + math.cos((ly + y0) * 0.09) * 0.9
            d_left = lx + wob * 0.5
            d_right = (sw - 1 - lx) - wob * 0.5
            d_top = ly + wob * 0.5
            d_bot = (sh - 1 - ly) - wob * 0.5
            d_edge = min(d_left, d_right, d_top, d_bot)
            # Softly chamfered stone corners
            corner = max(0.0, (5.5 - d_left) + (5.5 - d_top)) if (d_left < 5.5 and d_top < 5.5) else 0.0
            corner = max(corner, (5.5 - d_right) + (5.5 - d_top) if (d_right < 5.5 and d_top < 5.5) else 0.0)
            corner = max(corner, (5.5 - d_left) + (5.5 - d_bot) if (d_left < 5.5 and d_bot < 5.5) else 0.0)
            corner = max(corner, (5.5 - d_right) + (5.5 - d_bot) if (d_right < 5.5 and d_bot < 5.5) else 0.0)

            nr = r * bright * warm_r
            ng = g * bright
            nb = b * bright * warm_b

            if d_edge < 1.8 or corner > 4.2:
                # Crisp dark warm-slate mortar joint
                nr, ng, nb = 58, 52, 48
            elif d_edge < 3.4 or corner > 2.6:
                # Subtle dark bevel transition
                nr *= 0.72
                ng *= 0.70
                nb *= 0.68
            elif d_top < 9.0 or d_left < 8.0:
                # Sunlit upper-left bevel highlight (reads crisply on phone screens!)
                t_hl = 1.0 - min(d_top / 9.0, d_left / 8.0)
                lift = 1.0 + 0.11 * t_hl
                nr *= lift
                ng *= lift
                nb *= lift * 0.98
            elif d_bot < 10.0 or d_right < 9.0:
                # Subtle lower-right shaded stone lip
                t_sh = 1.0 - min(d_bot / 10.0, d_right / 9.0)
                shade = 1.0 - 0.11 * t_sh
                nr *= shade
                ng *= shade * 0.98
                nb *= shade * 0.96

            sp[lx, ly] = (
                max(0, min(255, int(nr))),
                max(0, min(255, int(ng))),
                max(0, min(255, int(nb))),
                255,
            )

    # Occasional delicate painterly hairline crack
    if rng.random() < (0.30 + 0.45 * wear):
        cd = ImageDraw.Draw(sub_rgba)
        cx_s = rng.randint(14, max(15, sw - 14))
        cy_s = 3 if rng.random() > 0.5 else sh - 4
        dy_dir = 1 if cy_s < sh // 2 else -1
        pts = [(cx_s, cy_s)]
        px_c, py_c = cx_s, cy_s
        for _ in range(rng.randint(3, 5)):
            px_c += rng.randint(-12, 12)
            py_c += dy_dir * rng.randint(7, 16)
            pts.append((max(4, min(sw - 5, px_c)), max(4, min(sh - 5, py_c))))
        cd.line(pts, fill=(68, 60, 54, 155), width=2)

    # Paste onto canvas (wrapping horizontally if tileable)
    if wrap_w > 0:
        for offset in (0, -wrap_w, wrap_w):
            px_pos = x0 + offset
            if px_pos + sw > 0 and px_pos < canvas.width:
                canvas.paste(sub_rgba, (px_pos, y0), sub_rgba)
    else:
        canvas.paste(sub_rgba, (x0, y0), sub_rgba)


def build_road_flagstone() -> Image.Image:
    """Light warm sandstone staggered stone masonry (`швы вразбежку`) with NO continuous central seam,
    varying-length slabs, subtle per-stone value variation, and neat single-row carved dark-slate curbs
    with crisp short edges (NO muddy outer smudge). Seamless 1024x512 RGBA tile."""
    master = Image.open(MASTERS / "BroadFlagstoneRoad.jpg").convert("RGB")
    mw, mh = master.size
    grain = extract_clean_sandstone_grain(master)

    w, h = 1024, 512
    # Warm dark mortar background inside the curb span
    road = Image.new("RGBA", (w, h), (58, 52, 48, 0))
    rd = ImageDraw.Draw(road)
    rd.rectangle([0, 56, w - 1, h - 57], fill=(64, 58, 52, 255))

    rng = random.Random(20261299)
    # 3 staggered courses with tight uniform 3px mortar joints and ZERO continuous central seam!
    # Center course spans straight across y=256 (180..332), flanked by north (60..180) and south (332..452) courses.
    # Varying slab lengths + staggered vertical joints in every course + organic per-slab ±5px row interlock!
    c0_lens = [174, 248, 152, 266, 184]
    c0_bots = [180, 185, 177, 184, 179]
    c1_lens = [292, 208, 316, 208]
    c1_tops = [181, 184, 179, 183]
    c1_bots = [333, 328, 335, 330]
    c2_lens = [228, 166, 258, 182, 190]
    c2_tops = [330, 335, 329, 334, 331]

    # Draw Course 0 (north)
    x = 0
    for idx, length in enumerate(c0_lens):
        draw_masonry_slab(road, grain, x, 58, x + length, c0_bots[idx], rng, wrap_w=w)
        x += length

    # Draw Course 2 (south)
    x = 178
    for idx, length in enumerate(c2_lens):
        draw_masonry_slab(road, grain, x, c2_tops[idx], x + length, 454, rng, wrap_w=w)
        x += length

    # Draw Course 1 (wide central course painted last so its slight ±4px interlocks key cleanly into north & south!)
    x = 96
    for idx, length in enumerate(c1_lens):
        draw_masonry_slab(road, grain, x, c1_tops[idx], x + length, c1_bots[idx], rng, wrap_w=w)
        x += length

    # Neat symmetrical single-row carved dark-slate curbs (top_curb mirrored vertically for south curb so both sides match!)
    top_curb_src = make_horizontally_seamless(
        master.crop((0, int(mh * 0.054), mw, int(mh * 0.168))),
        blend_frac=0.07,
        size=(w, 50),
    )
    top_curb = ImageEnhance.Contrast(top_curb_src).enhance(1.06).convert("RGBA")
    bot_curb = top_curb.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    # Shift bottom curb horizontally by 137px so curb stone joints are staggered north vs south too!
    bot_curb_shifted = Image.new("RGBA", (w, 50))
    bot_curb_shifted.paste(bot_curb.crop((137, 0, w, 50)), (0, 0))
    bot_curb_shifted.paste(bot_curb.crop((0, 0, 137, 50)), (w - 137, 0))

    road.paste(top_curb, (0, 12))
    road.paste(bot_curb_shifted, (0, h - 62))

    # Crisp dark-ink borders separating curbs from sandstone masonry and tight outer alpha edge (NO muddy halo!)
    px = road.load()
    for x in range(w):
        for iy in (60, 61, 62, h - 63, h - 62, h - 61):
            px[x, iy] = (34, 40, 46, 255)
        wob_t = 12.0 + 0.9 * math.sin((x / float(w)) * 12.0 * math.pi + 0.4)
        wob_b = (h - 13.0) - 0.9 * math.cos((x / float(w)) * 10.0 * math.pi + 1.1)
        for y in range(h):
            r, g, b, a = px[x, y]
            d = min(y - wob_t, wob_b - y)
            if d <= 0.0:
                px[x, y] = (30, 36, 44, 0)
            elif d < 2.5:
                t = d / 2.5
                px[x, y] = (28, 34, 42, int(255 * t))
            elif d < 4.5:
                px[x, y] = (32, 38, 46, 255)
    return road


def build_island_cliff() -> Image.Image:
    """Non-repeating panoramic asymmetric terraced rock cliff facade (`AsymmetricTerracedCliff.jpg`, 2048x1024).
    Maps cleanly u=0..1 ONCE across the visible front/side cliff with massive asymmetric rock bastions,
    overhanging jade-moss lip matching BattleIslandTop (86,126,97), and a crisp readable dark-slate lower keel
    (NO washed-out bright haze hiding the bottom rock silhouette!).
    """
    master = Image.open(MASTERS / "AsymmetricTerracedCliff.jpg").convert("RGB")
    # Crop out the very bottom 12% washed-out misty haze of the master so the bottom of the cliff mesh
    # ends on solid, dark-inked rocky strata that read crisply against the twilight clouds behind!
    mw, mh = master.size
    solid_rock = master.crop((0, 0, mw, int(mh * 0.88)))
    cliff = solid_rock.resize((2048, 1024), Image.Resampling.LANCZOS)
    cliff = ImageEnhance.Contrast(cliff).enhance(1.08)
    cliff = ImageEnhance.Color(cliff).enhance(1.04)

    # Guarantee the very top 36px blends smoothly into the exact jade-moss tone (86, 126, 97) of BattleIslandTop
    # and add subtle grounded dark-slate keel shading along the very bottom 44px so the lower rock contour pops!
    cp = cliff.load()
    target = (86, 126, 97)
    for y in range(36):
        t = (y / 36.0) ** 1.5
        for x in range(2048):
            r, g, b = cp[x, y]
            cp[x, y] = (
                int(target[0] * (1.0 - t) + r * t),
                int(target[1] * (1.0 - t) + g * t),
                int(target[2] * (1.0 - t) + b * t),
            )
    for y in range(1024 - 64, 1024):
        t = (y - (1024 - 64)) / 64.0
        shade = 1.0 - 0.36 * (t * t)
        for x in range(2048):
            r, g, b = cp[x, y]
            cp[x, y] = (int(r * shade), int(g * shade), int(b * (shade + 0.04 * t)))
    return cliff


def build_spawn_threshold() -> Image.Image:
    """Hand-painted Style B carved dark-slate Torii gateway threshold + short 3-slab weathered
    sandstone approach (`ToriiThresholdApproach.jpg`), prepared as a top-down ground decal RGBA sprite.
    """
    master = Image.open(MASTERS / "ToriiThresholdApproach.jpg")
    cutout = remove_white_matte(master, min_ch=232, max_spread=24, open_holes_min=80)
    # Trim 1 of the 4 approach slabs by gently cropping the far-left & keeping a tight, inviting
    # 3-slab weathered sandstone approach + tapering mossy stones + heavy slate plinth threshold + curved road wings!
    # Original content x in [141..1238], slate bar center at x=834.5, y in [59..709], right road y in [212..553].
    # Keep full authentic art (all 3-4 compact stones + tapering moss pebbles look super organic!),
    # tighten top/bottom plinth overhang slightly (~0.84 vertical squash on outer plinths only? No - keep clean proportions!)
    # and softly feather the far-right vertical cut edge over 24px so it merges invisibly into BattleRoadFlagstone!
    bbox = cutout.getchannel("A").point(lambda a: 255 if a >= 32 else 0).getbbox()
    cropped = cutout.crop((max(0, bbox[0] - 8), max(0, bbox[1] - 8), min(cutout.width, bbox[2] + 4), min(cutout.height, bbox[3] + 8)))
    cw, ch = cropped.size
    px = cropped.load()
    fade_w = 34
    for x in range(cw - fade_w, cw):
        t = max(0.0, (cw - 1 - x) / float(fade_w))
        smooth = t * t * (3.0 - 2.0 * t)
        for y in range(ch):
            r, g, b, a = px[x, y]
            if a > 0:
                px[x, y] = (r, g, b, int(a * smooth))

    # Fit cleanly into 1024x512 RGBA preserving exact aspect ratio (centered vertically; slate threshold at ~61.7% X)
    out = crop_and_fit(cropped, 1024, 512, margin=8, bottom_align=False)
    # Apply a smooth ±55px horizontal shear across ONLY the vertical dark-slate threshold bar (u≈0.53..0.72)
    # so the north plinth shifts to (-5.115, -1.42) and south plinth shifts to (-4.885, -2.58)
    # while keeping the western mossy approach stones and eastern road join 100% aligned with the X-axis!
    ow, oh = out.size
    src_px = out.load()
    aligned = Image.new("RGBA", (ow, oh), (0, 0, 0, 0))
    dst_px = aligned.load()
    for y in range(oh):
        t_y = (y - oh * 0.5) / (oh * 0.5)  # -1 (north) .. +1 (south)
        bar_shift = 55.0 * t_y  # north (-55px = -0.115u), south (+55px = +0.115u)
        for x in range(ow):
            # Smooth bell-curve weight peaking across the dark-slate bar & tapering cleanly to 0 at far-left & far-right
            dist_from_bar = abs((x - bar_shift) - ow * 0.6167)
            w_bar = max(0.0, 1.0 - dist_from_bar / 280.0)
            w_bar = w_bar * w_bar * (3.0 - 2.0 * w_bar)
            sx_f = x - bar_shift * w_bar
            x0 = int(math.floor(sx_f))
            frac = sx_f - x0
            if 0 <= x0 < ow - 1:
                c0 = src_px[x0, y]
                c1 = src_px[x0 + 1, y]
                dst_px[x, y] = (
                    int(c0[0] * (1.0 - frac) + c1[0] * frac),
                    int(c0[1] * (1.0 - frac) + c1[1] * frac),
                    int(c0[2] * (1.0 - frac) + c1[2] * frac),
                    int(c0[3] * (1.0 - frac) + c1[3] * frac),
                )
            elif 0 <= x0 < ow:
                dst_px[x, y] = src_px[x0, y]
    out = enhance_sprite_contrast(aligned, contrast=1.04, saturation=0.96, ink_radius=0)
    # Gently feather far-left end of Torii threshold approach (x < 290) so it blends invisibly into BattleBridgeCauseway!
    op = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = op[x, y]
            if a == 0:
                continue
            if x < 290:
                t_l = max(0.0, (x - 110) / 180.0)
                a = int(a * (t_l * t_l * (3.0 - 2.0 * t_l)))
            # Gently lift warm sandstone slabs (leaving cool dark-slate plinths untouched)
            if r > b + 16:
                op[x, y] = (min(255, int(r * 1.09)), min(255, int(g * 1.08)), min(255, int(b * 1.06)), a)
            else:
                op[x, y] = (r, g, b, a)
    return out


def build_bridge_causeway() -> Image.Image:
    """Flat weathered stone bridge causeway (`BattleBridgeCauseway.png`, 1024x512) extending westward from
    the Torii stone threshold across buildable cell (-6,-2) all the way to the western cliff edge (-7.55).
    100% flat ground decal matching the new staggered warm-sandstone masonry + crumbling dark-slate curbs
    so (-6,-2) stays completely buildable & readable while visually connecting the Torii to the broken bridge abutment!
    """
    master = Image.open(MASTERS / "BroadFlagstoneRoad.jpg").convert("RGB")
    mw, mh = master.size
    grain = extract_clean_sandstone_grain(master)

    w, h = 1024, 512
    causeway = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    cd = ImageDraw.Draw(causeway)
    # Mortar bed from broken cliff end (x≈58) cleanly to Torii join (x=1024)
    cd.rectangle([72, 68, w - 1, h - 69], fill=(56, 54, 48, 255))

    rng = random.Random(20261307)
    # 3 staggered weathered courses transitioning from intact masonry near Torii (right)
    # to cracked/weathered mossy bridge slabs across (-6,-2) (middle) and jagged broken slabs at cliff edge (left)!
    c0_specs = [(88, 232, 182, 0.85), (232, 434, 179, 0.55), (434, 622, 184, 0.35), (622, 838, 180, 0.20), (838, 1024, 182, 0.10)]
    c1_specs = [(48, 286, 180, 331, 0.90), (286, 512, 183, 329, 0.55), (512, 768, 179, 333, 0.30), (768, 1024, 182, 330, 0.12)]
    c2_specs = [(104, 276, 330, 0.85), (276, 486, 333, 0.55), (486, 684, 328, 0.35), (684, 876, 332, 0.20), (876, 1024, 329, 0.10)]

    for x0, x1, y1, wear in c0_specs:
        draw_masonry_slab(causeway, grain, x0, 62, x1, y1, rng, wrap_w=0, wear=wear)
    for x0, x1, y0, wear in c2_specs:
        draw_masonry_slab(causeway, grain, x0, y0, x1, 450, rng, wrap_w=0, wear=wear)
    for x0, x1, y0, y1, wear in c1_specs:
        draw_masonry_slab(causeway, grain, x0, y0, x1, y1, rng, wrap_w=0, wear=wear)

    # Symmetrical neat single-row carved dark-slate curbs matching BattleRoadFlagstone.png!
    top_curb = ImageEnhance.Contrast(
        make_horizontally_seamless(master.crop((0, int(mh * 0.054), mw, int(mh * 0.168))), 0.07, (w, 50))
    ).enhance(1.06).convert("RGBA")
    bot_curb = top_curb.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    causeway.paste(top_curb, (0, 14))
    causeway.paste(bot_curb, (0, h - 64))

    # Crisp dark-ink borders & organic jagged fracture along far-left cliff break (x < 120) and smooth right join
    px = causeway.load()
    for x in range(w):
        for iy in (62, 63, h - 64, h - 63):
            px[x, iy] = (34, 40, 46, 255)
    for y in range(h):
        t_y = abs((y - h * 0.5) / (h * 0.5))
        break_x = 46.0 + 72.0 * (t_y ** 1.5) + 22.0 * math.sin(y * 0.045) + 12.0 * math.cos(y * 0.11)
        for x in range(w):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            if x < break_x:
                px[x, y] = (28, 34, 42, 0)
            elif x < break_x + 4.5:
                px[x, y] = (30, 36, 44, 255)
            elif x > w - 72:
                t_r = max(0.0, (w - 1 - x) / 72.0)
                px[x, y] = (r, g, b, int(a * (t_r * t_r * (3.0 - 2.0 * t_r))))
            else:
                if y < 14 or y > h - 15:
                    px[x, y] = (30, 36, 44, 0)
                elif y < 17 or y > h - 18:
                    px[x, y] = (30, 36, 44, min(a, 245))
    return causeway


def build_sanctuary_stairs() -> Image.Image:
    """Hand-painted horizontal 4-step weathered sandstone staircase (`BattleSanctuaryStairs.png`)
    carved directly from the SAME light warm-sandstone grain & symmetrical single-row dark-slate curbs
    as BattleRoadFlagstone.png so the road from (4,2) seamlessly rises into the Seal Heart dais.
    """
    road = Image.open(MASTERS / "BroadFlagstoneRoad.jpg").convert("RGB")
    mw, mh = road.size
    top_curb = ImageEnhance.Contrast(
        road.crop((0, int(mh * 0.054), int(mw * 0.52), int(mh * 0.168))).resize((480, 52), Image.Resampling.LANCZOS)
    ).enhance(1.06)
    bot_curb = top_curb.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    sand_src = extract_clean_sandstone_grain(road).resize((368, 480), Image.Resampling.LANCZOS)
    slabs = sand_src.transpose(Image.Transpose.ROTATE_90)  # 480 x 368 solid painterly light sandstone!

    sp = slabs.load()
    step_w = 120
    for y in range(368):
        for x in range(480):
            r, g, b = sp[x, y]
            step_idx = min(3, x // step_w)
            local_x = x - step_idx * step_w
            step_lift = 0.94 + 0.055 * step_idx
            if local_x <= 6:
                nr, ng, nb = 38, 36, 38
            elif local_x <= 26:
                t = (local_x - 6) / 20.0
                shade = (0.56 + 0.14 * t) * step_lift
                nr, ng, nb = int(r * shade), int(g * shade * 0.95), int(b * shade * 0.88)
            elif local_x <= 38:
                t = 1.0 - (local_x - 26) / 12.0
                lift = step_lift * (1.05 + 0.14 * t)
                nr, ng, nb = min(255, int(r * lift)), min(255, int(g * lift)), min(255, int(b * lift))
            else:
                t = (local_x - 38) / float(step_w - 38)
                shade = step_lift * (1.03 - 0.07 * t)
                nr, ng, nb = min(255, int(r * shade)), min(255, int(g * shade)), min(255, int(b * shade))
            # Staggered vertical stone joints on each step tread
            joint_ys = [128, 256] if (step_idx % 2 == 0) else [96, 224]
            if any(abs(y - jy) <= 2 for jy in joint_ys) and local_x > 26:
                nr, ng, nb = int(nr * 0.56), int(ng * 0.54), int(nb * 0.52)
            sp[x, y] = (nr, ng, nb)

    canvas = Image.new("RGBA", (512, 480), (0, 0, 0, 0))
    canvas.paste(top_curb.convert("RGBA"), (16, 12))
    canvas.paste(slabs.convert("RGBA"), (16, 62))
    canvas.paste(bot_curb.convert("RGBA"), (16, 412))

    # Crisp dark-ink cheek seam & warm bronze accent strip along inner curb lip matching SealHeartDais molding
    cd = ImageDraw.Draw(canvas)
    cd.line([(16, 66), (496, 66)], fill=(24, 30, 38, 245), width=6)
    cd.line([(16, 404), (496, 404)], fill=(24, 30, 38, 245), width=6)
    cd.line([(16, 58), (496, 58)], fill=(156, 122, 82, 180), width=5)
    cd.line([(16, 412), (496, 412)], fill=(156, 122, 82, 180), width=5)

    # Clean alpha feather on left (merges invisibly into BattleRoadFlagstone) and outer top/bottom edges
    px = canvas.load()
    for y in range(480):
        for x in range(512):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            fade_l = min(1.0, max(0.0, (x - 16) / 22.0))
            fade_t = min(1.0, max(0.0, (y - 10) / 10.0))
            fade_b = min(1.0, max(0.0, (469 - y) / 10.0))
            fade_r = min(1.0, max(0.0, (495 - x) / 14.0))
            f = fade_l * fade_t * fade_b * fade_r
            px[x, y] = (r, g, b, int(a * (f * f * (3.0 - 2.0 * f))))

    return enhance_sprite_contrast(canvas, contrast=1.05, saturation=1.05, ink_radius=0)


def build_island_grass_top() -> Image.Image:
    """Hand-painted LARGE-FORM jade-moss island plateau (2048x2048) matching Concept A's calm
    illustrated terrain: authentic painterly brush grain sampled from Concept A's open meadow,
    broad sunlit sage-olive zones, cool jade-moss rim cushions, smooth continuous mossy-earth
    road shoulders (`обочины`), subtle grounded shadows, and clean open south edge for the cliff.
    """
    size = 2048

    # 1. Base jade-moss matching AsymmetricTerracedCliff top rim (86, 126, 97)
    base = Image.new("RGB", (size, size), (86, 126, 97))

    # Sample authentic hand-painted watercolor meadow brush grain from Concept A's open right meadow
    # (scaled smoothly once across the entire plateau — zero mirror symmetry or repeating patterns!)
    ref = Image.open(REF_2A / "concept_a_environment_master.jpg").convert("RGB")
    meadow_patch = ref.crop((820, 322, 1110, 472)).resize((size, size), Image.Resampling.BICUBIC)
    meadow_patch = meadow_patch.filter(ImageFilter.GaussianBlur(radius=3.0))
    # Blend authentic Concept A painterly brush surface gently with base jade-moss (calm & organic!)
    img = Image.blend(base, meadow_patch, 0.52).convert("RGBA")

    # 2. Large sculpted painterly light/shadow & moss sweeps (bold, calm hand-painted forms)
    forms = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    fd = ImageDraw.Draw(forms)

    def draw_organic_patch(pts_world: list[tuple[float, float]], color: tuple[int, int, int, int]):
        pts_px = [world_to_island_px(wx, wz, size) for wx, wz in pts_world]
        fd.polygon(pts_px, fill=color)

    # Large warm sunlit sage-olive glade sweeping across upper-left & center-left meadow
    draw_organic_patch([
        (-6.2, 2.4), (-3.5, 3.5), (-0.7, 3.1), (-0.4, 0.3), (-1.4, -1.2), (-4.6, -0.8), (-6.3, 0.8)
    ], (124, 158, 106, 78))
    # Large sunlit clearing across right-center meadow
    draw_organic_patch([
        (0.8, 1.5), (3.8, 1.6), (5.2, 0.2), (4.7, -2.5), (2.2, -3.2), (0.6, -1.6)
    ], (122, 156, 104, 74))
    # Warm sunlit terrace plateau near Seal Heart
    draw_organic_patch([
        (1.4, 3.5), (4.6, 3.6), (5.8, 2.3), (4.2, 1.5), (1.2, 2.4)
    ], (126, 158, 108, 66))
    # Calm sage meadow south of entry road
    draw_organic_patch([
        (-5.6, -2.8), (-2.0, -2.7), (-0.4, -3.4), (-2.0, -4.4), (-5.0, -4.2)
    ], (114, 148, 100, 62))

    # Broad cool jade-moss shadow shelves along outer flanks & rim
    draw_organic_patch([
        (-7.8, 4.4), (-3.0, 4.6), (2.5, 4.5), (6.8, 4.2), (6.5, 3.1), (1.5, 3.5), (-3.5, 3.6), (-7.0, 2.9)
    ], (52, 86, 72, 92))
    draw_organic_patch([
        (-7.8, 3.6), (-6.4, 2.6), (-6.2, -0.6), (-6.8, -4.5), (-8.0, -4.8)
    ], (50, 84, 72, 96))
    draw_organic_patch([
        (5.6, 3.5), (7.2, 3.0), (7.2, -4.4), (5.2, -4.6), (5.4, -1.0)
    ], (48, 82, 70, 98))
    # Southern cliff moss overhang band (matches AsymmetricTerracedCliff top rim smoothly!)
    draw_organic_patch([
        (-7.5, -4.0), (-4.0, -4.3), (0.0, -4.2), (4.2, -4.3), (6.6, -3.9),
        (6.8, -6.0), (0.0, -6.2), (-7.6, -6.0)
    ], (58, 94, 74, 96))

    # Broad warm moss banks atop the protruding front rock bastions
    for wx, wz, rx_u, rz_u, col in [
        (-3.05, -4.82, 2.15, 0.72, (108, 142, 92, 86)),
        (2.80, -4.72, 1.75, 0.62, (104, 138, 90, 80)),
        (-5.70, -4.45, 1.45, 0.62, (66, 102, 76, 86)),
        (4.20, -4.45, 1.45, 0.62, (66, 102, 76, 86)),
    ]:
        cx, cy = world_to_island_px(wx, wz, size)
        rx_px = rx_u / (ISLAND_MAX_X - ISLAND_MIN_X) * size
        ry_px = rz_u / (ISLAND_MAX_Z - ISLAND_MIN_Z) * size
        fd.ellipse([cx - rx_px, cy - ry_px, cx + rx_px, cy + ry_px], fill=col)

    forms = forms.filter(ImageFilter.GaussianBlur(radius=56.0))
    img = Image.alpha_composite(img, forms)

    # 3. Short, crisp contact shadow strictly under the stone curb edges (ZERO wide muddy dark halo!)
    #    Matches the exact smooth curve radius=0.74f in BattleEnvironmentBuilder.CreateRouteMesh()
    #    plus the weathered western bridge causeway leading across (-6,-2) to the cliff abutment (-7.48,-2.0).
    shoulder = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    sod = ImageDraw.Draw(shoulder)
    rad = 0.74
    route_world = [(-7.42, -2.0), (-rad, -2.0)]
    for i in range(1, 17):
        a = -math.pi * 0.5 + (math.pi * 0.5) * (i / 16.0)
        route_world.append((-rad + math.cos(a) * rad, -2.0 + rad + math.sin(a) * rad))
    route_world.append((0.0, 2.0 - rad))
    for i in range(1, 17):
        a = math.pi - (math.pi * 0.5) * (i / 16.0)
        route_world.append((rad + math.cos(a) * rad, 2.0 - rad + math.sin(a) * rad))
    route_world.append((4.95, 2.0))
    # Short directional contact shadow shifted +4px right, +5px down (away from upper-left sun)
    route_px = [(world_to_island_px(wx, wz, size)[0] + 4, world_to_island_px(wx, wz, size)[1] + 5) for wx, wz in route_world]
    sod.line(route_px, fill=(24, 42, 38, 72), width=134, joint="curve")
    shoulder = shoulder.filter(ImageFilter.GaussianBlur(radius=5.0))
    img = Image.alpha_composite(img, shoulder)

    # 4. Short grounded contact shadows directly beneath Torii, Seal Heart, bridge abutment, sakura & lanterns
    shadows = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    shd = ImageDraw.Draw(shadows)
    contact_shadows = [
        (-5.02, -2.00, 0.58, 0.56, (22, 36, 36, 68)),    # Torii archway
        (-7.38, -2.02, 0.56, 0.62, (22, 34, 38, 74)),    # Broken bridge abutment at cliff edge
        (4.96, 2.00, 0.88, 0.68, (22, 34, 38, 78)),      # Seal Heart dais
        (-7.42, 2.25, 0.72, 0.42, (26, 42, 38, 60)),     # Sakura left
        (6.48, -1.45, 0.70, 0.40, (26, 42, 38, 60)),     # Sakura right
        (-7.05, 1.05, 0.30, 0.20, (26, 40, 36, 52)),     # Lantern West
        (-6.98, -3.55, 0.28, 0.20, (26, 40, 36, 52)),    # Lantern SW
        (6.08, -2.55, 0.30, 0.20, (26, 40, 36, 52)),     # Lantern East
    ]
    for wx, wz, rx_u, rz_u, col in contact_shadows:
        cx, cy = world_to_island_px(wx, wz, size)
        rx_px = rx_u / (ISLAND_MAX_X - ISLAND_MIN_X) * size
        ry_px = rz_u / (ISLAND_MAX_Z - ISLAND_MIN_Z) * size
        shd.ellipse([cx - rx_px, cy - ry_px, cx + rx_px, cy + ry_px], fill=col)
    shadows = shadows.filter(ImageFilter.GaussianBlur(radius=14.0))
    img = Image.alpha_composite(img, shadows)

    # 5. Bold dark-inked mossy contour tracing the north/west/east rim polygon,
    #    CLEANLY OPEN along the southern front cliff (wz < -4.2) AND at the western broken bridge deck (-2.55..-1.45)
    #    so the bridge causeway meets the cliff-edge abutment with zero seam cutting across the stones!
    rim_world = island_rim_polygon(64)
    rim_px = [world_to_island_px(wx, wz, size) for wx, wz in rim_world]
    inner_px = [
        world_to_island_px(-0.5 + (wx + 0.5) * 0.980, -0.5 + (wz + 0.5) * 0.974, size)
        for wx, wz in rim_world
    ]

    rim_shade = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    rsd = ImageDraw.Draw(rim_shade)
    ink_rim = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    idraw = ImageDraw.Draw(ink_rim)
    n_rim = len(rim_world)
    for i in range(n_rim):
        j = (i + 1) % n_rim
        x_mid = 0.5 * (rim_world[i][0] + rim_world[j][0])
        z_mid = 0.5 * (rim_world[i][1] + rim_world[j][1])
        if z_mid < -4.05:
            continue
        if x_mid < -6.6 and -2.55 <= z_mid <= -1.45:
            continue
        taper = min(1.0, max(0.0, (z_mid - (-4.05)) / 0.95))
        rsd.line([rim_px[i], rim_px[j]], fill=(40, 64, 52, int(148 * taper)), width=42)
        idraw.line([rim_px[i], rim_px[j]], fill=(26, 34, 42, int(236 * taper)), width=14)
        idraw.line([inner_px[i], inner_px[j]], fill=(132, 166, 110, int(92 * taper)), width=9)

    img = Image.alpha_composite(img, rim_shade.filter(ImageFilter.GaussianBlur(radius=12.0)))
    img = Image.alpha_composite(img, ink_rim.filter(ImageFilter.GaussianBlur(radius=1.2)))
    return img.convert("RGB")


def build_calm_b_backdrops():
    """Calm Concept B 3-layer backdrop calibrated to exact orthographic frustum (26.5 x 13.8 u):
    - Layer 0 (Sky): twilight sage-teal gradient + soft distant mountain silhouettes (zero moon/pagoda).
    - Layer 1 (Mid Clouds): rolling cloud banks floating behind island flanks.
    - Layer 2 (Near Mist): deep twilight indigo-lavender cloud sea behind the terraced cliff.
    - Layer 3 (Cloud Skirt): foreground soft cloud billows under the cliff catching waterfalls.
    """
    w, h = 1024, 576
    sky = Image.new("RGB", (w, h))
    sp = sky.load()
    stops = [
        (0.00, (112, 138, 146)),
        (0.24, (138, 164, 164)),
        (0.46, (152, 178, 170)),
        (0.66, (108, 132, 146)),
        (0.84, (74, 92, 118)),
        (1.00, (54, 68, 96)),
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

    far_profile = [
        (0, 224), (48, 212), (82, 168), (110, 108), (132, 102), (154, 114),
        (182, 166), (212, 152), (242, 160), (284, 206), (360, 224), (470, 216),
        (595, 226), (695, 202), (746, 134), (774, 88), (804, 84), (828, 102),
        (856, 164), (890, 134), (918, 140), (952, 188), (1024, 206),
    ]
    sky_rgba = paint_mountain_layer(sky, far_profile, peak_col=(104, 128, 138), base_mist_col=(146, 172, 168),
                                    max_alpha=0.70, y_mist_start=115, y_mist_end=280, blur_r=2.4)

    mid_profile = [
        (0, 198), (38, 178), (76, 172), (118, 194), (174, 232), (260, 252),
        (430, 260), (620, 256), (780, 238), (860, 196), (924, 164), (976, 162), (1024, 178),
    ]
    sky_rgba = paint_mountain_layer(sky_rgba.convert("RGB"), mid_profile, peak_col=(90, 114, 130),
                                    base_mist_col=(136, 162, 162), max_alpha=0.74, y_mist_start=165, y_mist_end=310, blur_r=3.0)

    valley_mist = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    vmd = ImageDraw.Draw(valley_mist)
    for y in range(165, 345):
        t = 1.0 - abs(y - 250) / 90.0
        a = int(max(0.0, t) ** 1.3 * 132)
        vmd.line([(0, y), (w, y)], fill=(152, 176, 170, a))
    sky = Image.alpha_composite(sky_rgba, valley_mist).convert("RGB")

    cw, ch = 1024, 512
    clouds = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    cd = ImageDraw.Draw(clouds)
    rng = random.Random(1302029)
    for i in range(20):
        cx = int(i * (cw / 18.0) + rng.randint(-28, 28))
        cy = int(ch * 0.36 + math.sin(i * 0.68) * 32 + rng.randint(-12, 14))
        rx = rng.randint(82, 148)
        ry = rng.randint(36, 60)
        cd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(168, 188, 192, 160))
    for i in range(22):
        cx = int(i * (cw / 20.0) + rng.randint(-26, 26))
        cy = int(ch * 0.48 + math.cos(i * 0.72) * 28 + rng.randint(-12, 16))
        rx = rng.randint(86, 156)
        ry = rng.randint(42, 70)
        cd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(116, 138, 154, 192))
    cd.rectangle([0, int(ch * 0.54), cw, ch], fill=(86, 106, 130, 210))
    for i in range(18):
        cx = int(i * (cw / 16.0) + rng.randint(-30, 30))
        cy = int(ch * 0.70 + math.sin(i * 0.9) * 24)
        rx = rng.randint(96, 170)
        ry = rng.randint(48, 84)
        cd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(68, 84, 116, 235))
    cd.rectangle([0, int(ch * 0.78), cw, ch], fill=(56, 70, 102, 250))
    clouds = clouds.filter(ImageFilter.GaussianBlur(radius=7.0))

    near = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    nd = ImageDraw.Draw(near)
    for i in range(18):
        cx = int(i * (cw / 16.0) + rng.randint(-28, 28))
        cy = int(ch * 0.64 + math.sin(i * 0.95) * 24)
        rx = rng.randint(88, 158)
        ry = rng.randint(36, 62)
        nd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(134, 150, 174, 150))
    for i in range(16):
        cx = int(i * (cw / 14.0) + rng.randint(-30, 30))
        cy = int(ch * 0.79 + math.cos(i * 0.85) * 20)
        rx = rng.randint(105, 185)
        ry = rng.randint(44, 76)
        nd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(88, 100, 134, 212))
    nd.rectangle([0, int(ch * 0.86), cw, ch], fill=(66, 78, 112, 235))
    near = near.filter(ImageFilter.GaussianBlur(radius=9.0))

    # Layer 3: Soft twilight mist bank sitting BEHIND the cliff skirt (catches waterfall tails softly,
    # zero harsh bright-white cut across the dark rock face!)
    sw, sh = 1024, 256
    skirt = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
    sd = ImageDraw.Draw(skirt)
    puff_specs = [
        (145, 138, 135, 58, (108, 124, 158, 150)),
        (225, 126, 115, 52, (132, 150, 182, 165)),
        (355, 154, 155, 62, (92, 108, 144, 155)),
        (512, 158, 185, 64, (86, 100, 138, 160)),
        (670, 154, 155, 62, (92, 108, 144, 155)),
        (792, 126, 115, 52, (132, 150, 182, 165)),
        (885, 138, 135, 58, (104, 120, 154, 150)),
    ]
    for cx, cy, rx, ry, col in puff_specs:
        sd.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=col)
    for i in range(14):
        cx = int(i * (sw / 12.0))
        cy = 206 + int(14 * math.sin(i * 1.1))
        sd.ellipse([cx - 140, cy - 56, cx + 140, cy + 56], fill=(74, 88, 124, 185))
    skirt = skirt.filter(ImageFilter.GaussianBlur(radius=18.0))
    skp = skirt.load()
    for y in range(sh):
        top_fade = min(1.0, y / 68.0)
        bot_fade = min(1.0, (sh - 1 - y) / 24.0)
        fade = top_fade * bot_fade
        for x in range(sw):
            r, g, b, a = skp[x, y]
            skp[x, y] = (r, g, b, int(a * fade))

    return sky, clouds, near, skirt


def build_waterfall_basin(flip: bool = False) -> Image.Image:
    """Extract the carved mossy stone waterfall spring basins + mist cascade from Concept A
    (`concept_a_environment_master.jpg`) and tone-match their slate rock to AsymmetricTerracedCliff.jpg
    so both basins visibly embed into the front terraced rock ledges.
    """
    src = Image.open(REF_2A / "concept_a_environment_master.jpg").convert("RGBA")
    if not flip:
        crop = src.crop((125, 462, 305, 738))
        poly = [
            (20, 42), (48, 14), (92, 10), (144, 24), (168, 52), (170, 82),
            (142, 108), (124, 142), (102, 162), (76, 160), (62, 186), (62, 268),
            (22, 268), (22, 140), (12, 76),
        ]
    else:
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
    out = crop_and_fit(out, 384, 512, margin=10, bottom_align=False)
    # Slightly cool-slate match rock body to AsymmetricTerracedCliff while keeping water luminous
    out = enhance_sprite_contrast(out, contrast=1.08, saturation=1.04, ink_radius=0)
    return out


def build_waterfall_ribbon() -> Image.Image:
    """Hand-painted turquoise-white cascading waterfall ribbon dissolving cleanly into clouds below."""
    w, h = 256, 512
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    for y in range(6, h - 24):
        t = (y - 6) / float(h - 30)
        half_w = int(64 * (1.0 - 0.16 * t) + 5 * math.sin(t * 10.0))
        fade_bot = 1.0 - max(0.0, (t - 0.58) / 0.42) ** 1.45
        fade_top = min(1.0, (y - 6) / 14.0)
        alpha = int(242 * fade_bot * fade_top)
        r = int(162 + 64 * (1.0 - t))
        g = int(208 + 34 * (1.0 - t))
        b = int(220 + 26 * (1.0 - t))
        draw.line([(128 - half_w, y), (128 + half_w, y)], fill=(r, g, b, alpha))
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
    for y in range(8, int(h * 0.72)):
        t = (y - 8) / float(h - 30)
        half_w = int(64 * (1.0 - 0.16 * t) + 5 * math.sin(t * 10.0))
        a = int(215 * (1.0 - max(0.0, (t - 0.44) / 0.28)))
        draw.line([(128 - half_w - 4, y), (128 - half_w + 1, y)], fill=(32, 44, 56, a))
        draw.line([(128 + half_w - 1, y), (128 + half_w + 4, y)], fill=(32, 44, 56, a))
    mist = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    md = ImageDraw.Draw(mist)
    md.ellipse([18, h - 220, 238, h - 42], fill=(182, 206, 220, 125))
    md.ellipse([36, h - 185, 220, h - 75], fill=(214, 232, 240, 110))
    mist = mist.filter(ImageFilter.GaussianBlur(radius=22.0))
    mp = mist.load()
    for y in range(h - 48, h):
        fade = max(0.0, (h - 1 - y) / 48.0)
        for x in range(w):
            r, g, b, a = mp[x, y]
            mp[x, y] = (r, g, b, int(a * fade))
    return Image.alpha_composite(img, mist)


def build_seal_heart_v3() -> tuple[Image.Image, Image.Image, Image.Image, Image.Image]:
    """Build monumental unified Concept A Seal Heart from SealHeartV3Sheet.jpg:
    1. SealHeartDais.png: Crisp symmetrical 3-tier dark-slate & bronze octagonal pedestal with
       glowing turquoise runic well + HORIZONTAL WEST-FACING sandstone steps directly continuing
       the incoming road from (4,2) straight onto the sanctuary platform!
    2. SealHeartCrystal.png: Tall heroic faceted amber-gold & luminous turquoise-jade crystal.
    3. SealHeartRing.png (Back arc behind crystal) + SealHeartRingFront.png (Front arc wrapping
       in front of crystal's waist) so pedestal + crystal + orbiting rune ring form ONE silhouette!
    """
    sheet = Image.open(MASTERS / "SealHeartV3Sheet.jpg")

    # --- 1. Symmetrical 3-tier octagonal pedestal + horizontal west sandstone steps ---
    dais_panel = keep_largest_component(remove_white_matte(extract_panel(sheet, 0.00, 0.50), open_holes_min=0))
    pw, ph = dais_panel.size
    # Exact turquoise well centerline measured on SealHeartV3Sheet.jpg: cx = 422.5
    cx = 423
    # Build clean symmetrical 3-tier octagon by mirroring the clean right half (x >= cx) across cx
    right_half = dais_panel.crop((cx, 0, pw, ph))
    left_mirror = right_half.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    oct_w = right_half.width * 2
    sym_dais = Image.new("RGBA", (oct_w, ph), (0, 0, 0, 0))
    sym_dais.paste(left_mirror, (0, 0))
    sym_dais.paste(right_half, (right_half.width, 0))
    # Preserve the original organic top turquoise well (non-mirrored center runes) cleanly inside the octagon top
    well_patch = dais_panel.crop((cx - 95, 190, cx + 95, 315))
    well_mask = Image.new("L", well_patch.size, 0)
    ImageDraw.Draw(well_mask).ellipse([6, 6, well_patch.width - 6, well_patch.height - 6], fill=255)
    well_mask = well_mask.filter(ImageFilter.GaussianBlur(radius=4.0))
    sym_dais.paste(well_patch, (right_half.width - 95, 190), well_mask)

    # Clean, monumental symmetrical 3-tier octagonal pedestal (horizontal sandstone stairs lie flush on the
    # ground road plane via BattleSanctuaryStairs.png so the stairs continue the horizontal road organically!)
    dais_fit = enhance_sprite_contrast(crop_and_fit(sym_dais, 512, 384, margin=8, bottom_align=True),
                                       contrast=1.08, saturation=1.08, ink_radius=1)

    # --- 2. Heroic Faceted Amber-Gold & Turquoise-Jade Crystal ---
    crys_raw = keep_largest_component(remove_white_matte(extract_panel(sheet, 0.49, 0.66), open_holes_min=0))
    crys_fit = enhance_sprite_contrast(crop_and_fit(crys_raw, 256, 384, margin=10, bottom_align=False),
                                       contrast=1.10, saturation=1.10, ink_radius=1)

    # --- 3. Tilted Golden Runic Halo Ring split into BACK arc (behind crystal) + FRONT arc (in front of crystal!) ---
    ring_raw = remove_white_matte(extract_panel(sheet, 0.66, 1.00), open_holes_min=200)
    ring_fit = enhance_sprite_contrast(crop_and_fit(ring_raw, 384, 384, margin=12, bottom_align=False),
                                       contrast=1.08, saturation=1.10, ink_radius=1)

    # Split ring along its tilted major axis (left-lower -> right-upper ~ -24 deg) so the upper-back band sits
    # BEHIND the crystal and the lower-front band with crisp engraved runes sweeps IN FRONT of the crystal!
    rw, rh = ring_fit.size
    ring_back = ring_fit.copy()
    ring_front = Image.new("RGBA", (rw, rh), (0, 0, 0, 0))
    rbp = ring_back.load()
    rfp = ring_front.load()
    cy_mid = rh * 0.50
    slope = -0.38  # tilted ellipse major-axis slope matching ~21 deg tilt
    for y in range(rh):
        for x in range(rw):
            r, g, b, a = rbp[x, y]
            if a == 0:
                continue
            split_y = cy_mid + (x - rw * 0.50) * slope
            if y >= split_y:
                rfp[x, y] = (r, g, b, a)
                rbp[x, y] = (0, 0, 0, 0)

    return dais_fit, crys_fit, ring_back, ring_front


def build_torii_and_portal_layers(decor_sheet: Image.Image) -> tuple[Image.Image, Image.Image, Image.Image, Image.Image, Image.Image, Image.Image, tuple[float, float]]:
    """Prepare perspective-aligned Torii (Back + Front) so BOTH pillars stand vertically on the common
    stone threshold plinths at the north/south edges of the flagstones ((-5.18, -1.48) and (-4.82, -2.52))
    with exact doorway midpoint on (-5.00, -2.00), PLUS 3 archway-masked Rift Portal sprites:
    - SpawnPortalVeil.png: smoky-purple rift veil filling the exact archway opening
    - SpawnPortalFlare.png: luminous violet-magenta activation & spawn flare
    - SpawnPortalSilhouette.png: emerging smoky Shade silhouette (from real Shade0.png) inside the rift!
    """
    torii_raw = remove_white_matte(extract_panel(decor_sheet, 0.00, 0.37), open_holes_min=24)
    torii_flipped = torii_raw.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    base = crop_and_fit(torii_flipped, 384, 512, margin=14, bottom_align=True)

    # Apply exact horizontal compression (0.50) + pure vertical shear (+0.62) around canvas center:
    # Vertical pillars stay 100% upright vertical while their foot-to-foot screen vector matches
    # world (-5.115, -1.42) <-> (-4.885, -2.58) (screen dx/dy = +0.547) on the common stone threshold!
    w, h = 384, 512
    sx = 0.50
    shear_y = 0.62
    cx, cy = w * 0.50, h * 0.52
    a = 1.0 / sx
    b = 0.0
    c = cx - cx / sx
    d = -shear_y
    e = 1.0
    f = shear_y * cx
    # Expand into taller intermediate canvas (384x640) first so roof & front foot NEVER clip during shear!
    pad_h = 640
    padded = Image.new("RGBA", (w, pad_h), (0, 0, 0, 0))
    padded.paste(base, (0, (pad_h - h) // 2))
    warped = padded.transform((w, pad_h), Image.Transform.AFFINE, (a, b, c, d, e, f), resample=Image.Resampling.BICUBIC)
    # Fit back cleanly into 384x512 preserving full upright proportions
    full = crop_and_fit(warped, 384, 512, margin=10, bottom_align=True)
    full = add_subtle_ink_rim(full, rim_color=(24, 30, 38), radius=1, alpha_boost=0.75)

    # Measure exact Back & Front pillar foot coordinates in the aligned 384x512 sprite!
    fp_full = full.load()
    # Left half = Back pillar (x in 50..188), Right half = Front pillar (x in 192..340)
    back_max_y = max(y for y in range(h) for x in range(50, 188) if fp_full[x, y][3] > 120)
    back_xs = [x for y in range(back_max_y - 10, back_max_y + 1) for x in range(50, 188) if fp_full[x, y][3] > 120]
    bx = sum(back_xs) / len(back_xs)

    front_max_y = max(y for y in range(h) for x in range(192, 340) if fp_full[x, y][3] > 120)
    front_xs = [x for y in range(front_max_y - 10, front_max_y + 1) for x in range(192, 340) if fp_full[x, y][3] > 120]
    fx = sum(front_xs) / len(front_xs)

    mid_x = 0.5 * (bx + fx)
    mid_y = 0.5 * (back_max_y + front_max_y)
    pivot_u = mid_x / w
    pivot_v = (h - 1 - mid_y) / h
    print(f"  Aligned Torii feet: back=({bx:.1f},{back_max_y}) front=({fx:.1f},{front_max_y}) dx={fx-bx:.1f} dy={front_max_y-back_max_y:.1f} ratio={(fx-bx)/max(1,front_max_y-back_max_y):.4f} pivot=({pivot_u:.4f},{pivot_v:.4f})")

    # Split cleanly into Back (rear pillar + entire roof + shimenawa + shide) and Front (near pillar + lantern)
    back = full.copy()
    front = Image.new("RGBA", full.size, (0, 0, 0, 0))
    bp = back.load()
    fp = front.load()
    cut_x = int(fx - 14)
    for y in range(h):
        eff_cut_x = int(fx - 19) if y >= 370 else cut_x
        for x in range(w):
            r, g, b, al = bp[x, y]
            if al == 0:
                continue
            beam_y = int(248 + (x - cut_x) * 0.85)
            if x >= eff_cut_x and y >= beam_y:
                fp[x, y] = (r, g, b, al)
                bp[x, y] = (0, 0, 0, 0)

    # --- Build 3 Rift Portal Sprites precisely masked to the exact archway opening! ---
    x_left = int(bx + 3)
    x_right = int(fx - 3)
    y_top_l = int(back_max_y - 210)
    y_top_r = int(front_max_y - 210)
    y_bot_l = int(back_max_y - 2)
    y_bot_r = int(front_max_y - 4)

    arch_mask = Image.new("L", (w, h), 0)
    amd = ImageDraw.Draw(arch_mask)
    amd.polygon([(x_left, y_top_l), (x_right, y_top_r), (x_right, y_bot_r), (x_left, y_bot_l)], fill=255)
    # Subtract ALL opaque pixels of Back & Front Torii (wood, pillars, shimenawa, white paper shide!)
    # so the smoky-purple veil stays 100% INSIDE the doorway behind the rope & pillars!
    amp_raw = arch_mask.load()
    for y in range(h):
        for x in range(w):
            if bp[x, y][3] > 80 or fp[x, y][3] > 80:
                amp_raw[x, y] = 0
    # Smoothly feather the bottom threshold edge (last 28px) so the misty veil dissolves softly onto the dark-slate sill!
    for y in range(h):
        for x in range(w):
            if amp_raw[x, y] == 0:
                continue
            t_x = (x - x_left) / max(1.0, float(x_right - x_left))
            y_floor = y_bot_l + (y_bot_r - y_bot_l) * t_x
            d_floor = y_floor - y
            if d_floor < 28.0:
                t_f = max(0.0, d_floor / 28.0)
                amp_raw[x, y] = int(amp_raw[x, y] * (t_f * t_f * (3.0 - 2.0 * t_f)))
    arch_mask = arch_mask.filter(ImageFilter.GaussianBlur(radius=2.2))
    amp = arch_mask.load()
    for y in range(h):
        for x in range(w):
            if bp[x, y][3] > 140 or fp[x, y][3] > 140:
                amp[x, y] = 0

    # 1. Smoky-purple rift veil WITH DEPTH (SpawnPortalVeil.png):
    #    Deep indigo-plum void framing a misty distant silhouette of a shattered ancient shrine archway
    #    and broken stone bridge on the far side of the Rift, seen through swirling violet mist!
    veil = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    vp = veil.load()
    rng = random.Random(20261291)
    cx_arch = 0.5 * (x_left + x_right)
    cy_arch = 0.25 * (y_top_l + y_top_r + y_bot_l + y_bot_r)
    rx_arch = max(12.0, 0.52 * (x_right - x_left))
    ry_arch = max(24.0, 0.52 * ((y_bot_l + y_bot_r) * 0.5 - (y_top_l + y_top_r) * 0.5))
    arch_slope = (y_bot_r - y_bot_l) / max(1.0, x_right - x_left)

    for y in range(h):
        for x in range(w):
            m = amp[x, y]
            if m == 0:
                continue
            nx = (x - cx_arch) / rx_arch
            slope_off = (x - cx_arch) * arch_slope
            ny = (y - (cy_arch + slope_off)) / ry_arch
            r_norm = math.sqrt(nx * nx * 0.90 + ny * ny * 0.72)
            # Deep perspective tunnel: darker indigo frame near Torii pillars, brighter misty violet horizon deeper inside!
            horizon = math.exp(-((nx + 0.06) ** 2) * 2.2 - ((ny + 0.08) ** 2) * 1.9)
            edge_depth = min(1.0, max(0.0, (r_norm - 0.35) / 0.75))
            swirl = 0.5 + 0.5 * math.sin(ny * 4.2 + math.sin(nx * 3.0) * 1.3) * math.cos(nx * 2.4 - ny * 1.6)
            cr = int(34 + 106 * horizon + 20 * swirl - 14 * edge_depth)
            cg = int(18 + 58 * horizon + 12 * swirl - 8 * edge_depth)
            cb = int(66 + 132 * horizon + 28 * swirl - 12 * edge_depth)
            base_a = min(238, int((168 + 64 * horizon + 18 * swirl) * (m / 255.0)))
            vp[x, y] = (max(0, min(255, cr)), max(0, min(255, cg)), max(0, min(255, cb)), base_a)

    # Distant shattered shrine archway & ruined bridge span visible THROUGH the misty Rift depth!
    distant = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dd = ImageDraw.Draw(distant)
    # Perspective-shrunken ruined arch centered slightly deeper in the portal opening
    ax = int(cx_arch - 2)
    ay_base = int(cy_arch + 48)
    # Faint misty ruined bridge stones leading toward the distant shattered arch
    dd.polygon([
        (ax - 28, ay_base + 34), (ax + 26, ay_base + 56),
        (ax + 14, ay_base + 14), (ax - 18, ay_base - 2),
    ], fill=(24, 14, 46, 155))
    # Left distant pillar (intact, weathered)
    dd.polygon([
        (ax - 22, ay_base + 12), (ax - 13, ay_base + 18),
        (ax - 13, ay_base - 72), (ax - 22, ay_base - 78),
    ], fill=(20, 11, 42, 205))
    # Right distant pillar (snapped off lower, jagged ruin!)
    dd.polygon([
        (ax + 12, ay_base + 34), (ax + 22, ay_base + 42),
        (ax + 22, ay_base - 24), (ax + 17, ay_base - 34), (ax + 12, ay_base - 20),
    ], fill=(20, 11, 42, 205))
    # Snapped curved top lintel (left half intact with swept eave, right half jaggedly broken!)
    dd.polygon([
        (ax - 32, ay_base - 88), (ax + 8, ay_base - 56),
        (ax + 12, ay_base - 44), (ax + 3, ay_base - 46), (ax - 2, ay_base - 52),
        (ax - 30, ay_base - 74),
    ], fill=(18, 10, 38, 215))
    # Broken secondary crossbeam stub
    dd.polygon([
        (ax - 25, ay_base - 62), (ax + 2, ay_base - 42),
        (ax - 2, ay_base - 34), (ax - 25, ay_base - 52),
    ], fill=(24, 14, 48, 195))
    # Drifting broken stone shard suspended near the shattered right tip
    dd.polygon([
        (ax + 14, ay_base - 52), (ax + 22, ay_base - 45),
        (ax + 20, ay_base - 38), (ax + 12, ay_base - 44),
    ], fill=(26, 14, 52, 185))
    # Soft pale-lavender rim light behind the ruined arch so its silhouette reads clearly even at phone scale!
    distant = distant.filter(ImageFilter.GaussianBlur(radius=1.4))
    dp_im = distant.load()
    for y in range(h):
        for x in range(w):
            m = amp[x, y]
            if m < 255:
                r, g, b, al = dp_im[x, y]
                dp_im[x, y] = (r, g, b, int(al * (m / 255.0)))
    veil = Image.alpha_composite(veil, distant)

    # Paint stylized translucent swirling violet mist tendrils IN FRONT of the distant ruined arch for layered depth!
    wisps = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    wd = ImageDraw.Draw(wisps)
    for _ in range(16):
        wx = rng.randint(x_left + 8, x_right - 8)
        slope_off = (wx - cx_arch) * arch_slope
        wy = int(cy_arch + slope_off + rng.randint(-75, 75))
        rw_w = rng.randint(12, 30)
        rh_w = rng.randint(20, 46)
        col = (158, 102, 224, 78) if rng.random() > 0.45 else (42, 20, 72, 92)
        wd.ellipse([wx - rw_w, wy - rh_w, wx + rw_w, wy + rh_w], fill=col)
    wisps = wisps.filter(ImageFilter.GaussianBlur(radius=6.5))
    wp = wisps.load()
    for y in range(h):
        for x in range(w):
            m = amp[x, y]
            if m < 255:
                r, g, b, al = wp[x, y]
                wp[x, y] = (r, g, b, int(al * (m / 255.0)))
    veil = Image.alpha_composite(veil, wisps)

    # 2. Luminous violet-magenta activation & spawn flare (SpawnPortalFlare.png)
    flare = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    flp = flare.load()
    for y in range(h):
        for x in range(w):
            m = amp[x, y]
            if m == 0:
                continue
            nx = (x - cx_arch) / (rx_arch * 0.92)
            slope_off = (x - cx_arch) * ((y_bot_r - y_bot_l) / max(1.0, x_right - x_left))
            ny = (y - (cy_arch + slope_off)) / (ry_arch * 0.92)
            r2 = nx * nx + ny * ny * 0.72
            glow = math.exp(-r2 * 1.9)
            rim = math.exp(-((math.sqrt(r2) - 0.75) / 0.24) ** 2) * 0.55
            val = min(1.0, glow + rim)
            if val > 0.02:
                cr = int(172 + 83 * glow)
                cg = int(96 + 132 * (glow ** 1.4))
                cb = int(248 + 7 * glow)
                flp[x, y] = (cr, cg, cb, int(min(255, val * 245) * (m / 255.0)))

    # 3. Emerging smoky Shade silhouette (SpawnPortalSilhouette.png) built from real production Shade0.png!
    shade_src = Image.open(REPO / "Assets" / "_Game" / "Art" / "Sprites" / "InkAndLanterns" / "ShadeStride0.png").convert("RGBA")
    sbbox = shade_src.getchannel("A").point(lambda al: 255 if al >= 40 else 0).getbbox()
    shade_crop = shade_src.crop(sbbox)
    # Fit Shade silhouette cleanly upright inside the glowing heart of the archway opening (~94px tall)
    target_sh = 94
    target_sw = max(1, round(shade_crop.width * (target_sh / shade_crop.height)))
    shade_resized = shade_crop.resize((target_sw, target_sh), Image.Resampling.LANCZOS)
    sil_a = shade_resized.getchannel("A")
    sil_dil = sil_a.filter(ImageFilter.MaxFilter(5))
    sil_img = Image.new("RGBA", shade_resized.size, (0, 0, 0, 0))
    sip = sil_img.load()
    srp = shade_resized.load()
    sap = sil_a.load()
    sdp = sil_dil.load()
    for yy in range(shade_resized.height):
        for xx in range(shade_resized.width):
            oa = sap[xx, yy]
            da = sdp[xx, yy]
            if oa > 30:
                sr, sg, sb, _ = srp[xx, yy]
                # Preserve subtle eerie pale-lavender mask highlights inside the dark void-violet body!
                lum = (sr + sg + sb) / 765.0
                mask_hint = max(0.0, (lum - 0.68) / 0.32) if yy < shade_resized.height * 0.52 else 0.0
                foot_fade = 1.0 - max(0.0, (yy / shade_resized.height - 0.80) / 0.20) * 0.45
                cr = int(26 + 150 * mask_hint)
                cg = int(12 + 108 * mask_hint)
                cb = int(48 + 188 * mask_hint)
                sip[xx, yy] = (cr, cg, cb, int(min(242, oa * 0.94 * foot_fade)))
            elif da > 25:
                sip[xx, yy] = (212, 152, 255, int(da * 0.85))
    sil_img = sil_img.filter(ImageFilter.GaussianBlur(radius=0.6))

    silhouette = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px_s = int(cx_arch - target_sw * 0.48)
    py_s = int(mid_y - target_sh - 22)
    silhouette.paste(sil_img, (px_s, py_s), sil_img)
    # Mask strictly inside archway so silhouette materializes FROM inside the rift veil!
    silp = silhouette.load()
    for y in range(h):
        for x in range(w):
            m = amp[x, y]
            if m < 255:
                r, g, b, al = silp[x, y]
                silp[x, y] = (r, g, b, int(al * (m / 255.0)))

    return full, back, front, veil, flare, silhouette, (pivot_u, pivot_v)


def build_heart_vfx_sprites():
    glow = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    gp = glow.load()
    for y in range(256):
        dy = (y - 127.5) / 120.0
        for x in range(256):
            dx = (x - 127.5) / 120.0
            r = math.sqrt(dx * dx + dy * dy)
            if r < 1.0:
                falloff = (1.0 - r) ** 2.0
                cr = int(238 * (1.0 - 0.35 * r))
                cg = int(248 - 10 * r)
                cb = int(206 + 38 * r)
                gp[x, y] = (cr, cg, cb, int(falloff * 225))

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


def build_bridge_ruin_props() -> tuple[Image.Image, Image.Image]:
    """Build two authentic hand-painted Style B stone bridge ruin sprites by composing GENUINE
    hand-inked architectural stone elements from our approved masters (ZERO polygon collage!):
    - Left stepped stone bastion of AsymmetricTerracedCliff.jpg (genuine hand-inked 3/4 dark-slate cliff masonry & flat stone terrace!)
    - Carved dark-slate square gate/bridge plinths from ToriiThresholdApproach.jpg
    - Carved weathered stone lantern pedestal from SpawnToriiAndDecorSheet.jpg (authentic temple bridge post!)
    - Mossy stone boulders & cliff rocks from PeripheralRocksAndFoliageSheet.jpg
    """
    cliff_src = Image.open(MASTERS / "AsymmetricTerracedCliff.jpg").convert("RGBA")
    thresh_src = remove_white_matte(Image.open(MASTERS / "ToriiThresholdApproach.jpg"), min_ch=232, max_spread=24, open_holes_min=80)
    decor_src = Image.open(MASTERS / "SpawnToriiAndDecorSheet.jpg")
    foliage_src = Image.open(MASTERS / "PeripheralRocksAndFoliageSheet.jpg")

    cw, ch = cliff_src.size

    # Extract genuine hand-painted carved dark-slate square bridge post from ToriiThresholdApproach.jpg top plinth!
    tb = thresh_src.getchannel("A").point(lambda a: 255 if a > 32 else 0).getbbox()
    thresh_crop = thresh_src.crop(tb)
    tw, th = thresh_crop.size
    # Top carved square slate plinth cap (genuine hand-inked architectural bridge bollard cap!)
    slate_plinth = thresh_crop.crop((int(tw * 0.54), 0, int(tw * 0.72), int(th * 0.24)))

    # Extract genuine hand-painted weathered stone pedestal base from SpawnToriiAndDecorSheet.jpg stone lantern
    lantern_full = keep_largest_component(remove_white_matte(extract_panel(decor_src, 0.79, 1.00), open_holes_min=120))
    lb = lantern_full.getchannel("A").point(lambda a: 255 if a > 32 else 0).getbbox()
    lantern_crop = lantern_full.crop(lb)
    # Lower carved stone shaft & stepped stone base, with a weathered jagged snapped stone top (NO flat crop line!)
    post_raw = lantern_crop.crop((0, int(lantern_crop.height * 0.54), lantern_crop.width, lantern_crop.height))
    pw_p, ph_p = post_raw.size
    post_p = post_raw.load()
    for x in range(pw_p):
        t = x / max(1.0, float(pw_p - 1))
        cut_y = 6.0 + 12.0 * abs(t - 0.35) + 4.0 * math.sin(t * 14.0)
        for y in range(ph_p):
            r, g, b, a = post_p[x, y]
            if a == 0:
                continue
            if y < cut_y:
                post_p[x, y] = (0, 0, 0, 0)
            elif y < cut_y + 4.0:
                post_p[x, y] = (34, 40, 48, 255)
            elif y < cut_y + 10.0:
                # Chipped lighter stone fracture rim
                post_p[x, y] = (min(255, int(r * 1.18)), min(255, int(g * 1.16)), min(255, int(b * 1.14)), a)
    bridge_post = post_raw

    # Genuine hand-painted mossy rocks & river boulders from PeripheralRocksAndFoliageSheet.jpg
    moss_rock = remove_white_matte(extract_panel(foliage_src, 0.00, 0.50, 0.00, 0.50), open_holes_min=60)
    boulders = remove_white_matte(extract_panel(foliage_src, 0.50, 1.00, 0.50, 1.00), open_holes_min=60)

    def extract_bastion(x0f: float, y0f: float, x1f: float, y1f: float, poly_norm: list[tuple[float, float]]) -> Image.Image:
        """Cut along the genuine hand-inked rock silhouette of a stepped cliff bastion in AsymmetricTerracedCliff.jpg."""
        sub = cliff_src.crop((int(cw * x0f), int(ch * y0f), int(cw * x1f), int(ch * y1f)))
        sw, sh = sub.size
        mask = Image.new("L", (sw, sh), 0)
        pts = [(int(px * sw), int(py * sh)) for px, py in poly_norm]
        ImageDraw.Draw(mask).polygon(pts, fill=255)
        mask = mask.filter(ImageFilter.GaussianBlur(radius=1.5))
        out = sub.copy()
        out.putalpha(mask)
        return add_subtle_ink_rim(out, rim_color=(24, 30, 38), radius=2, alpha_boost=0.95)

    # Genuine hand-painted massive stepped stone bastion from AsymmetricTerracedCliff.jpg (x=8%..51%, y=32%..91%)
    bastion_raw = extract_bastion(
        0.085, 0.320, 0.508, 0.905,
        [
            (0.14, 0.07), (0.36, 0.02), (0.68, 0.02), (0.86, 0.06), (0.98, 0.24),
            (0.96, 0.42), (0.84, 0.62), (0.76, 0.82), (0.58, 0.98), (0.34, 0.96),
            (0.16, 0.78), (0.04, 0.54), (0.02, 0.28),
        ],
    )

    # =========================================================================
    # 1. PropBridgeAbutment.png (512x384) — Broken Temple Bridge Abutment at Western Cliff Edge
    # =========================================================================
    abut = Image.new("RGBA", (512, 384), (0, 0, 0, 0))
    # Sculpted stepped stone abutment mass (genuine hand-painted multi-tiered rock bastion jutting from the cliff!)
    shelf = bastion_raw.transpose(Image.Transpose.FLIP_LEFT_RIGHT).resize((356, 268), Image.Resampling.LANCZOS)
    abut.alpha_composite(shelf, (68, 102))

    # Two authentic carved shrine stone bridge parapet posts (snapped weathered tops!) flanking north & south deck edges
    post_n = bridge_post.resize((72, 92), Image.Resampling.LANCZOS)
    post_s = bridge_post.resize((86, 108), Image.Resampling.LANCZOS)
    abut.alpha_composite(post_n, (226, 62))
    abut.alpha_composite(post_s, (268, 122))

    # Authentic mossy boulders gripping the fractured western abutment edge
    rock_accent = boulders.resize((134, 100), Image.Resampling.LANCZOS)
    abut.alpha_composite(rock_accent, (92, 114))
    moss_accent = moss_rock.resize((96, 80), Image.Resampling.LANCZOS)
    abut.alpha_composite(moss_accent, (318, 92))

    # Softly fade the very bottom 58px gently into the misty cliffside!
    ap = abut.load()
    for y in range(320, 384):
        fade = max(0.0, (384 - y) / 64.0)
        for x in range(512):
            r, g, b, a = ap[x, y]
            if a > 0:
                ap[x, y] = (r, g, b, int(a * fade))

    # =========================================================================
    # 2. PropBridgeRuins.png (512x384) — Shattered Volumetric Bridge Pier & Drifting Ruins in the Mist
    # =========================================================================
    ruins = Image.new("RGBA", (512, 384), (0, 0, 0, 0))
    pier = bastion_raw.resize((272, 264), Image.Resampling.LANCZOS)
    ruins.alpha_composite(pier, (186, 88))
    # Snapped carved stone shrine bridge post standing atop the ruined pier (clean fractured top!)
    pier_post = bridge_post.resize((68, 86), Image.Resampling.LANCZOS)
    ruins.alpha_composite(pier_post, (290, 38))
    pier_moss = moss_rock.resize((112, 92), Image.Resampling.LANCZOS)
    ruins.alpha_composite(pier_moss, (206, 56))

    # Secondary drifting fractured stone arch chunk to the left-lower mist
    chunk_l = bastion_raw.transpose(Image.Transpose.FLIP_LEFT_RIGHT).resize((126, 118), Image.Resampling.LANCZOS)
    ruins.alpha_composite(chunk_l, (44, 146))
    chunk_b = boulders.resize((92, 72), Image.Resampling.LANCZOS)
    ruins.alpha_composite(chunk_b, (108, 224))

    # Softly dissolve the lower 92px of the floating broken pier into twilight mist (matching the cliff mist!)
    rp = ruins.load()
    for y in range(282, 384):
        fade = max(0.0, (384 - y) / 102.0)
        smooth = fade * fade * (3.0 - 2.0 * fade)
        for x in range(512):
            r, g, b, a = rp[x, y]
            if a > 0:
                rp[x, y] = (r, g, b, int(a * smooth))

    abut = enhance_sprite_contrast(abut, contrast=1.04, saturation=1.02, ink_radius=0)
    ruins = enhance_sprite_contrast(ruins, contrast=1.02, saturation=0.94, ink_radius=0)
    return abut, ruins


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

    # 1. Textures (Calm B backdrop + under-cliff cloud skirt + Large-form Concept A island top,
    #    non-repeating asymmetric terraced cliff facade, broad curbed sandstone road, Torii stone threshold)
    sky, clouds, mist, skirt = build_calm_b_backdrops()
    save_png(sky, TEX_OUT / "BattleBackdropSky.png")
    save_png(clouds, TEX_OUT / "BattleBackdropClouds.png")
    save_png(mist, TEX_OUT / "BattleBackdropMist.png")
    save_png(skirt, TEX_OUT / "BattleCloudSkirt.png")
    save_png(build_island_grass_top(), TEX_OUT / "BattleIslandTop.png")
    save_png(build_island_cliff(), TEX_OUT / "BattleIslandCliff.png")
    save_png(build_road_flagstone(), TEX_OUT / "BattleRoadFlagstone.png")
    save_png(build_waterfall_ribbon(), TEX_OUT / "BattleWaterfall.png")
    save_png(build_spawn_threshold(), TEX_OUT / "BattleSpawnThreshold.png")
    save_png(build_bridge_causeway(), TEX_OUT / "BattleBridgeCauseway.png")
    save_png(build_sanctuary_stairs(), TEX_OUT / "BattleSanctuaryStairs.png")

    # 2. Waterfall Stone Basins (left & right carved mossy spring bowls embedded into front rock shelves)
    save_png(build_waterfall_basin(flip=False), SPR_OUT / "WaterfallBasinLeft.png")
    save_png(build_waterfall_basin(flip=True), SPR_OUT / "WaterfallBasinRight.png")

    # 3. Monumental Unified Heart of the Seal (V3: horizontal west steps + heroic crystal + 2-layer orbiting ring)
    dais_fit, crys_fit, ring_back, ring_front = build_seal_heart_v3()
    save_png(dais_fit, SPR_OUT / "SealHeartDais.png")
    save_png(crys_fit, SPR_OUT / "SealHeartCrystal.png")
    save_png(ring_back, SPR_OUT / "SealHeartRing.png")
    save_png(ring_front, SPR_OUT / "SealHeartRingFront.png")

    # 4. Heart of the Seal damaged/leak cue sprites (from SealHeartDamagedSheet.jpg)
    heart_dmg = Image.open(MASTERS / "SealHeartDamagedSheet.jpg")
    crys_dmg_raw = remove_white_matte(extract_panel(heart_dmg, 0.00, 0.42), open_holes_min=0)
    ring_dmg_raw = remove_white_matte(extract_panel(heart_dmg, 0.42, 1.00), open_holes_min=200)
    save_png(enhance_sprite_contrast(crop_and_fit(crys_dmg_raw, 256, 384, margin=10, bottom_align=False),
                                     contrast=1.14, saturation=1.15, ink_radius=1), SPR_OUT / "SealHeartCrystalDamaged.png")
    save_png(enhance_sprite_contrast(crop_and_fit(ring_dmg_raw, 384, 384, margin=12, bottom_align=False),
                                     contrast=1.14, saturation=1.15, ink_radius=1), SPR_OUT / "SealHeartRingDamaged.png")

    # 5. Heart VFX sprites
    glow, shock, wisps = build_heart_vfx_sprites()
    save_png(glow, SPR_OUT / "SealHeartGlow.png")
    save_png(shock, SPR_OUT / "SealHeartShock.png")
    save_png(wisps, SPR_OUT / "SealHeartWisps.png")

    # 6. Spawn Torii Gate (perspective-aligned Back/Front + 3 Rift Portal layers) & Outer Decor
    decor = Image.open(MASTERS / "SpawnToriiAndDecorSheet.jpg")
    torii_full, torii_back, torii_front, portal_veil, portal_flare, portal_sil, torii_pivot = build_torii_and_portal_layers(decor)
    save_png(torii_full, SPR_OUT / "SpawnToriiGate.png")
    save_png(torii_back, SPR_OUT / "SpawnToriiBack.png")
    save_png(torii_front, SPR_OUT / "SpawnToriiFront.png")
    save_png(portal_veil, SPR_OUT / "SpawnPortalVeil.png")
    save_png(portal_flare, SPR_OUT / "SpawnPortalFlare.png")
    save_png(portal_sil, SPR_OUT / "SpawnPortalSilhouette.png")

    sakura_raw = remove_white_matte(extract_panel(decor, 0.37, 0.79), open_holes_min=90)
    lantern_raw = keep_largest_component(remove_white_matte(extract_panel(decor, 0.79, 1.00), open_holes_min=120))
    save_png(crop_and_fit(sakura_raw, 512, 384, margin=14, bottom_align=True), SPR_OUT / "PropSakuraBranch.png")
    save_png(crop_and_fit(lantern_raw, 256, 384, margin=14, bottom_align=True), SPR_OUT / "PropStoneLantern.png")

    rocks_a, bonsai, fern, boulders = extract_peripheral_rock_foliage_props()
    save_png(rocks_a, SPR_OUT / "PropMossRocksA.png")
    save_png(bonsai, SPR_OUT / "PropBonsaiShrub.png")
    save_png(fern, SPR_OUT / "PropFernTuft.png")
    save_png(boulders, SPR_OUT / "PropRiverBoulders.png")

    bridge_abut, bridge_ruins = build_bridge_ruin_props()
    save_png(bridge_abut, SPR_OUT / "PropBridgeAbutment.png")
    save_png(bridge_ruins, SPR_OUT / "PropBridgeRuins.png")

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
