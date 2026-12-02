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


def build_road_flagstone() -> Image.Image:
    """Calm, broad hand-painted sandstone flagstones framed by single-row dark-slate curbs
    and mossy-earth outer shoulders (`BroadFlagstoneRoad.jpg`), matching Concept A's calm road.
    """
    master = Image.open(MASTERS / "BroadFlagstoneRoad.jpg").convert("RGB")
    mw, mh = master.size
    # Trim the outer top/bottom extra grey strip (top/bottom 5.5%) so a crisp single-row
    # carved dark-slate curb frames the 2 broad calm warm-sandstone flagstone lanes cleanly!
    trimmed = master.crop((0, int(mh * 0.052), mw, int(mh * 0.948)))
    seamless = make_horizontally_seamless(trimmed, blend_frac=0.08, size=(1024, 512))
    seamless = ImageEnhance.Color(seamless).enhance(1.04)
    seamless = ImageEnhance.Contrast(seamless).enhance(1.04)

    # Organic feathered mossy-earth outer lip outside the stone curbs so the road seats into the painted shoulders
    rgba = seamless.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()

    def edge_offset(x: int, phase: float) -> float:
        t = (x / float(w)) * 2.0 * math.pi
        return 10.0 + 4.5 * math.sin(t * 5.0 + phase) + 2.5 * math.cos(t * 11.0 - phase)

    for x in range(w):
        top_cut = edge_offset(x, 0.3)
        bot_cut = h - 1 - edge_offset(x, 2.0)
        for y in range(h):
            r, g, b, _ = px[x, y]
            d = min(y - top_cut, bot_cut - y)
            if d <= 0:
                px[x, y] = (68, 98, 76, 0)
            elif d < 12:
                t = d / 12.0
                alpha = int(255 * (t * t * (3 - 2 * t)))
                soil = 1.0 - t
                nr = int(r * (1.0 - 0.5 * soil) + 38 * 0.5 * soil)
                ng = int(g * (1.0 - 0.4 * soil) + 56 * 0.4 * soil)
                nb = int(b * (1.0 - 0.45 * soil) + 46 * 0.45 * soil)
                px[x, y] = (nr, ng, nb, alpha)
            else:
                px[x, y] = (r, g, b, 255)
    return rgba


def build_island_cliff() -> Image.Image:
    """Non-repeating panoramic asymmetric terraced rock cliff facade (`AsymmetricTerracedCliff.jpg`, 2048x1024).
    Maps cleanly u=0..1 ONCE across the visible front/side cliff with massive asymmetric rock bastions,
    overhanging jade-moss lip matching BattleIslandTop (86,126,97), and misty twilight base.
    """
    master = Image.open(MASTERS / "AsymmetricTerracedCliff.jpg").convert("RGB")
    cliff = master.resize((2048, 1024), Image.Resampling.LANCZOS)
    cliff = ImageEnhance.Contrast(cliff).enhance(1.06)
    cliff = ImageEnhance.Color(cliff).enhance(1.04)

    # Guarantee the very top 32px blends smoothly into the exact jade-moss tone (86, 126, 97) of BattleIslandTop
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

    # Fit cleanly into 1024x512 RGBA preserving exact aspect ratio (centered vertically; slate threshold at ~63% X)
    out = crop_and_fit(cropped, 1024, 512, margin=8, bottom_align=False)
    out = enhance_sprite_contrast(out, contrast=1.06, saturation=1.06, ink_radius=0)
    return out


def build_sanctuary_stairs() -> Image.Image:
    """Hand-painted horizontal 4-step weathered sandstone staircase (`BattleSanctuaryStairs.png`)
    carved directly from BroadFlagstoneRoad.jpg's authentic sandstone & dark-slate curb artwork
    so the road from (4,2) seamlessly rises step-by-step straight into the 3-tier octagonal Seal Heart dais.
    Zero white gaps, zero mismatched textures!
    """
    road = Image.open(MASTERS / "BroadFlagstoneRoad.jpg").convert("RGB")
    mw, mh = road.size
    # Top and bottom single-row carved dark-slate curb cheeks directly from BroadFlagstoneRoad.jpg
    top_curb = road.crop((0, int(mh * 0.052), int(mw * 0.52), int(mh * 0.175))).resize((480, 66), Image.Resampling.LANCZOS)
    bot_curb = road.crop((0, int(mh * 0.825), int(mw * 0.52), int(mh * 0.948))).resize((480, 66), Image.Resampling.LANCZOS)
    # Authentic painterly sandstone surface from the broad middle lane of BroadFlagstoneRoad.jpg (rotated 90° so grain runs across steps)
    sand_src = road.crop((int(mw * 0.05), int(mh * 0.22), int(mw * 0.58), int(mh * 0.78))).resize((348, 480), Image.Resampling.LANCZOS)
    slabs = sand_src.transpose(Image.Transpose.ROTATE_90)  # 480 x 348 solid painterly sandstone!

    # Sculpt 4 bold, high-readability ascending sandstone steps (left = step 1 ground level -> right = step 4 into dais!)
    sp = slabs.load()
    step_w = 120
    for y in range(348):
        for x in range(480):
            r, g, b = sp[x, y]
            step_idx = min(3, x // step_w)
            local_x = x - step_idx * step_w
            # Distinct warm ascending brightness per step so every step reads unmistakably on phone screens
            step_lift = 0.88 + 0.095 * step_idx
            if local_x <= 7:
                # Bold dark-ink vertical riser contour
                nr, ng, nb = 26, 30, 38
            elif local_x <= 30:
                # Deeply shaded vertical stone riser face (clear 3D step drop!)
                t = (local_x - 7) / 23.0
                shade = (0.50 + 0.14 * t) * step_lift
                nr, ng, nb = int(r * shade), int(g * shade * 0.94), int(b * shade * 0.86)
            elif local_x <= 42:
                # Warm sunlit sandstone step nosing bevel highlight
                t = 1.0 - (local_x - 30) / 12.0
                lift = step_lift * (1.06 + 0.18 * t)
                nr, ng, nb = min(255, int(r * lift)), min(255, int(g * lift)), min(255, int(b * lift))
            else:
                # Smooth painterly sandstone tread with gentle depth shading toward next riser
                t = (local_x - 42) / float(step_w - 42)
                shade = step_lift * (1.04 - 0.08 * t)
                nr, ng, nb = min(255, int(r * shade)), min(255, int(g * shade)), min(255, int(b * shade))
            joint_y = 148 if (step_idx % 2 == 0) else 204
            if abs(y - joint_y) <= 2 and local_x > 30:
                nr, ng, nb = int(nr * 0.56), int(ng * 0.54), int(nb * 0.52)
            sp[x, y] = (nr, ng, nb)

    canvas = Image.new("RGBA", (512, 480), (0, 0, 0, 0))
    canvas.paste(top_curb.convert("RGBA"), (16, 10))
    canvas.paste(slabs.convert("RGBA"), (16, 66))
    canvas.paste(bot_curb.convert("RGBA"), (16, 404))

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

    # 3. Clean continuous hand-painted Road Shoulders (`обочины`) hugging the exact smooth S-curve
    #    (NO lumpy round dots — smooth wide mossy-earth verge + warm beaten dirt bedding under curbs!)
    shoulder = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    sod = ImageDraw.Draw(shoulder)
    # Dense smooth arc polyline matching BattleEnvironmentBuilder.CreateRouteMesh()
    route_world = [(-6.05, -2.0), (-0.56, -2.0)]
    for i in range(1, 9):
        a = -math.pi * 0.5 + (math.pi * 0.5) * (i / 8.0)
        route_world.append((-0.56 + math.cos(a) * 0.56, -2.0 + 0.56 + math.sin(a) * 0.56))
    route_world.append((0.0, 2.0 - 0.56))
    for i in range(1, 9):
        a = math.pi - (math.pi * 0.5) * (i / 8.0)
        route_world.append((0.56 + math.cos(a) * 0.56, 2.0 - 0.56 + math.sin(a) * 0.56))
    route_world.append((5.02, 2.0))
    route_px = [world_to_island_px(wx, wz, size) for wx, wz in route_world]

    sod.line(route_px, fill=(58, 90, 68, 92), width=212, joint="curve")    # wide mossy verge
    sod.line(route_px, fill=(96, 102, 78, 96), width=162, joint="curve")   # warm earthy stone shoulder
    sod.line(route_px, fill=(36, 54, 46, 106), width=138, joint="curve")   # curb contact AO

    # Subtle warm stone-apron grounding under Seal Heart dais & Torii entry landing (gentle, non-blobby)
    for wx, wz, rx_u, rz_u, col in [
        (4.95, 2.00, 1.24, 0.90, (82, 92, 76, 82)),
        (-5.45, -2.00, 1.15, 0.82, (84, 92, 74, 78)),
    ]:
        cx, cy = world_to_island_px(wx, wz, size)
        rx_px = rx_u / (ISLAND_MAX_X - ISLAND_MIN_X) * size
        ry_px = rz_u / (ISLAND_MAX_Z - ISLAND_MIN_Z) * size
        sod.ellipse([cx - rx_px, cy - ry_px, cx + rx_px, cy + ry_px], fill=col)

    shoulder = shoulder.filter(ImageFilter.GaussianBlur(radius=22.0))
    img = Image.alpha_composite(img, shoulder)

    # 4. Subtle, soft grounded contact shadows (ONLY directly beneath Torii, Seal Heart, sakura & lanterns —
    #    low opacity & softly feathered so they NEVER look like dark round dots!)
    shadows = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    shd = ImageDraw.Draw(shadows)
    contact_shadows = [
        (-5.06, -2.00, 0.72, 0.62, (24, 38, 36, 72)),    # Torii archway
        (4.96, 2.00, 1.04, 0.76, (22, 34, 38, 84)),      # Seal Heart dais
        (-7.42, 2.25, 0.78, 0.46, (26, 42, 38, 66)),     # Sakura left
        (6.48, -1.45, 0.76, 0.44, (26, 42, 38, 66)),     # Sakura right
        (-7.05, 1.05, 0.34, 0.22, (26, 40, 36, 56)),     # Lantern West
        (-6.98, -3.55, 0.32, 0.22, (26, 40, 36, 56)),    # Lantern SW
        (6.08, -2.55, 0.34, 0.22, (26, 40, 36, 56)),     # Lantern East
    ]
    for wx, wz, rx_u, rz_u, col in contact_shadows:
        cx, cy = world_to_island_px(wx, wz, size)
        rx_px = rx_u / (ISLAND_MAX_X - ISLAND_MIN_X) * size
        ry_px = rz_u / (ISLAND_MAX_Z - ISLAND_MIN_Z) * size
        shd.ellipse([cx - rx_px, cy - ry_px, cx + rx_px, cy + ry_px], fill=col)
    shadows = shadows.filter(ImageFilter.GaussianBlur(radius=28.0))
    img = Image.alpha_composite(img, shadows)

    # 5. Bold dark-inked mossy contour tracing the north/west/east rim polygon,
    #    CLEANLY OPEN along the entire southern front cliff (wz < -4.2) so the turf drapes
    #    seamlessly into AsymmetricTerracedCliff's overhanging moss lip and both waterfall basins!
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
        z_mid = 0.5 * (rim_world[i][1] + rim_world[j][1])
        if z_mid < -4.05:
            continue
        # Smooth alpha taper near southern waterfall corners (-4.05..-3.10) so no blunt ink line stops above water!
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

    sw, sh = 1024, 256
    skirt = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
    sd = ImageDraw.Draw(skirt)
    puff_specs = [
        (145, 128, 125, 58, (168, 184, 208, 195)),
        (218, 104, 105, 54, (206, 222, 234, 215)),
        (335, 148, 145, 62, (132, 148, 178, 180)),
        (500, 154, 175, 64, (124, 138, 172, 185)),
        (665, 148, 145, 62, (136, 150, 180, 180)),
        (792, 104, 105, 54, (206, 222, 234, 215)),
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


def build_torii_layers(decor_sheet: Image.Image) -> tuple[Image.Image, Image.Image, Image.Image]:
    """Prepare full Torii + Back (rear pillar & arch) + Front (front pillar & lantern) for walk-under passage."""
    torii_raw = remove_white_matte(extract_panel(decor_sheet, 0.00, 0.37), open_holes_min=160)
    torii_flipped = torii_raw.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    full = crop_and_fit(torii_flipped, 384, 512, margin=14, bottom_align=True)
    full = add_subtle_ink_rim(full, rim_color=(24, 30, 38), radius=1, alpha_boost=0.75)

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
            if x >= 232 and y >= 214 + int((270 - min(270, x)) * 0.5):
                fp[x, y] = (r, g, b, a)
                bp[x, y] = (0, 0, 0, 0)
    return full, back, front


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
