#!/usr/bin/env python3
"""
Deterministic concept compositor for VEILWARD ART.REWORK.2a (#129).
Composites real production Ink & Lanterns sprites (Assets/_Game/Art/Sprites/InkAndLanterns/)
and real Unity baseline HUD elements onto Concept A & Concept B environment masters using
exact 2D affine mapping from the 12x8 Domain grid and S-shaped path waypoints.

All outputs are explicitly marked as CONCEPT MOCKUPs (not Unity GameView renders).
"""

import collections
import math
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
REF_DIR = os.path.join(REPO_ROOT, "ArtSource", "References", "ART_REWORK_2")
SPRITE_DIR = os.path.join(REPO_ROOT, "Assets", "_Game", "Art", "Sprites", "InkAndLanterns")
BASE_DIR = os.path.join(REPO_ROOT, "Docs", "review", "ART.REWORK.2a", "baseline")
CONCEPT_DIR = os.path.join(REPO_ROOT, "Docs", "review", "ART.REWORK.2a", "concepts")
CROP_DIR = os.path.join(REPO_ROOT, "Docs", "review", "ART.REWORK.2a", "crops")

os.makedirs(CONCEPT_DIR, exist_ok=True)
os.makedirs(CROP_DIR, exist_ok=True)

# Exact blocked path cells of the production 12x8 grid (origin (-6,-4), cellSize 1)
BLOCKED_CELLS = {
    (-5, -2), (-4, -2), (-3, -2), (-2, -2), (-1, -2), (0, -2),
    (0, -1), (0, 0), (0, 1), (0, 2),
    (1, 2), (2, 2), (3, 2), (4, 2), (5, 2),
}

# Ordered path waypoints (total length 14.0)
PATH_WAYPOINTS = [(-5.0, -2.0), (0.0, -2.0), (0.0, 2.0), (5.0, 2.0)]


def load_font(size: int, bold: bool = False):
    candidates = [
        "/System/Library/Fonts/Supplemental/Arial Bold.ttf" if bold else "/System/Library/Fonts/Supplemental/Arial.ttf",
        "/System/Library/Fonts/Helvetica.ttc",
        "/Library/Fonts/Arial.ttf",
    ]
    for path in candidates:
        if os.path.exists(path):
            try:
                return ImageFont.truetype(path, size)
            except Exception:
                pass
    return ImageFont.load_default()


def path_pos(dist: float):
    """Exact Domain PathDefinition.GetPosition(distance) along (-5,-2)->(0,-2)->(0,2)->(5,2)."""
    d = max(0.0, min(14.0, dist))
    if d <= 5.0:
        return (-5.0 + d, -2.0)
    if d <= 9.0:
        return (0.0, -2.0 + (d - 5.0))
    return (d - 9.0, 2.0)


def fit_affine_from_waypoints(pts_master):
    """
    Least-squares affine mapping (x, z) -> (u, v) from the 4 painted path waypoints
    (-5,-2), (0,-2), (0,2), (5,2) in master coordinates.
    """
    domain_pts = [(-5.0, -2.0), (0.0, -2.0), (0.0, 2.0), (5.0, 2.0)]
    # Solve normal equations for u = ax*x + az*z + c0, v = bx*x + bz*z + d0
    # Using simple 3x3 Gaussian elimination (no numpy dependency needed).
    def solve_3x3(A, b):
        M = [row[:] + [bv] for row, bv in zip(A, b)]
        for i in range(3):
            piv = max(range(i, 3), key=lambda r: abs(M[r][i]))
            M[i], M[piv] = M[piv], M[i]
            f = M[i][i]
            for j in range(i, 4):
                M[i][j] /= f
            for r in range(3):
                if r != i:
                    k = M[r][i]
                    for j in range(i, 4):
                        M[r][j] -= k * M[i][j]
        return [M[0][3], M[1][3], M[2][3]]

    XtX = [[0.0] * 3 for _ in range(3)]
    Xtu = [0.0] * 3
    Xtv = [0.0] * 3
    for (x, z), (u, v) in zip(domain_pts, pts_master):
        row = [x, z, 1.0]
        for i in range(3):
            Xtu[i] += row[i] * u
            Xtv[i] += row[i] * v
            for j in range(3):
                XtX[i][j] += row[i] * row[j]
    cu = solve_3x3(XtX, Xtu)
    cv = solve_3x3(XtX, Xtv)
    return cu, cv


def build_vertical_gradient(w: int, h: int, stops):
    """Smooth vertical atmospheric gradient from [(frac, (r,g,b)), ...]."""
    img = Image.new("RGBA", (w, h))
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / max(1, h - 1)
        for i in range(len(stops) - 1):
            t0, c0 = stops[i]
            t1, c1 = stops[i + 1]
            if t0 <= t <= t1:
                u = (t - t0) / max(1e-6, t1 - t0)
                col = tuple(int(round(c0[k] * (1 - u) + c1[k] * u)) for k in range(3)) + (255,)
                d.line([(0, y), (w - 1, y)], fill=col)
                break
    return img


def extend_backdrop(master_img: Image.Image, out_w: int, out_h: int, scale_h: float, y_offset: int, variant_key: str):
    """
    Place master_img scaled cleanly to height=int(out_h * scale_h) centered horizontally
    at top=y_offset, and seamlessly blend into a clean atmospheric sky/cloud gradient
    matching the variant palette (zero horizontal streaks, zero duplicated trees/waterfalls,
    zero squashing of the island).
    """
    mw, mh = master_img.size
    th = int(round(out_h * scale_h))
    tw = int(round(mw * (th / mh)))
    resized = master_img.resize((tw, th), Image.Resampling.LANCZOS).convert("RGBA")

    if variant_key == "A":
        stops = [
            (0.00, (70, 88, 118)),
            (0.28, (88, 114, 132)),
            (0.54, (82, 102, 122)),
            (0.76, (76, 80, 112)),
            (1.00, (68, 72, 104)),
        ]
    else:
        stops = [
            (0.00, (132, 166, 162)),
            (0.32, (124, 158, 154)),
            (0.58, (84, 106, 122)),
            (0.80, (56, 70, 92)),
            (1.00, (44, 54, 74)),
        ]

    canvas = build_vertical_gradient(out_w, out_h, stops)
    x0 = (out_w - tw) // 2
    y0 = y_offset

    # Soft feathered mask on all borders where the master sits inside the wider/taller frame
    mask = Image.new("L", (tw, th), 255)
    md = ImageDraw.Draw(mask)
    fx = 68 if x0 > 0 else 0
    ft = 32 if y0 > 0 else 0
    fb = 32 if (y0 + th) < out_h else 0
    for i in range(fx):
        a = int(255 * ((i + 1) / (fx + 1)) ** 1.3)
        md.line([(i, 0), (i, th)], fill=a)
        md.line([(tw - 1 - i, 0), (tw - 1 - i, th)], fill=a)
    for i in range(ft):
        a = int(255 * ((i + 1) / (ft + 1)) ** 1.2)
        for x in range(tw):
            cur = mask.getpixel((x, i))
            mask.putpixel((x, i), min(cur, a))
    for i in range(fb):
        a = int(255 * ((i + 1) / (fb + 1)) ** 1.2)
        for x in range(tw):
            cur = mask.getpixel((x, th - 1 - i))
            mask.putpixel((x, th - 1 - i), min(cur, a))

    canvas.paste(resized, (x0, y0), mask)
    scale_factor = th / mh
    return canvas, (x0, y0, scale_factor)


def extract_hud_overlay(baseline_png_path: str, boxes):
    """
    Extract real production Unity HUD panels from a baseline GameView PNG by flood-filling
    the solid #1B2E3B camera clear background within each HUD region box.
    """
    src = Image.open(baseline_png_path).convert("RGBA")
    w, h = src.size
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    bg_r, bg_g, bg_b = 27, 46, 59  # exact BattleEnvironmentBuilder camera.backgroundColor #1B2E3B

    for (x0, y0, x1, y1) in boxes:
        crop = src.crop((x0, y0, x1, y1))
        cw, ch = crop.size
        pix = crop.load()
        visited = [[False] * cw for _ in range(ch)]
        q = collections.deque()

        def is_bg(r, g, b):
            return abs(r - bg_r) <= 10 and abs(g - bg_g) <= 10 and abs(b - bg_b) <= 10

        for x in range(cw):
            for y in (0, ch - 1):
                if is_bg(*pix[x, y][:3]):
                    visited[y][x] = True
                    q.append((x, y))
        for y in range(ch):
            for x in (0, cw - 1):
                if not visited[y][x] and is_bg(*pix[x, y][:3]):
                    visited[y][x] = True
                    q.append((x, y))

        while q:
            cx, cy = q.popleft()
            pix[cx, cy] = (0, 0, 0, 0)
            for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                if 0 <= nx < cw and 0 <= ny < ch and not visited[ny][nx]:
                    r, g, b, _ = pix[nx, ny]
                    if is_bg(r, g, b):
                        visited[ny][nx] = True
                        q.append((nx, ny))

        # Soft 1px edge cleanup on semi-blended dark-teal pixels adjacent to cleared bg
        for y in range(1, ch - 1):
            for x in range(1, cw - 1):
                r, g, b, a = pix[x, y]
                if a > 0 and abs(r - bg_r) <= 22 and abs(g - bg_g) <= 22 and abs(b - bg_b) <= 22:
                    if any(pix[nx, ny][3] == 0 for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1))):
                        pix[x, y] = (r, g, b, 90)

        overlay.alpha_composite(crop, (x0, y0))
    return overlay


def load_sprite(name: str):
    return Image.open(os.path.join(SPRITE_DIR, name + ".png")).convert("RGBA")


def paste_sprite(canvas: Image.Image, sp: Image.Image, anchor_x: float, anchor_y: float,
                 target_h_px: float, pivot=(0.5, 0.03), flip_x: bool = False, alpha_mul: float = 1.0):
    """Paste an RGBA sprite scaled to target_h_px with Unity-style bottom-up pivot (px, py)."""
    if flip_x:
        sp = sp.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    sw, sh = sp.size
    nh = max(1, int(round(target_h_px)))
    nw = max(1, int(round(sw * (nh / sh))))
    scaled = sp.resize((nw, nh), Image.Resampling.LANCZOS)
    if alpha_mul < 0.999:
        r, g, b, a = scaled.split()
        a = a.point(lambda v: int(v * alpha_mul))
        scaled = Image.merge("RGBA", (r, g, b, a))
    # Unity pivot y=0 is bottom, y=1 is top
    px = int(round(anchor_x - pivot[0] * nw))
    py = int(round(anchor_y - (1.0 - pivot[1]) * nh))
    canvas.alpha_composite(scaled, (px, py))


def draw_ground_shadow(canvas: Image.Image, cx: float, cy: float, rx: float, ry: float, alpha: int = 92):
    shadow = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(shadow)
    d.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(16, 24, 34, alpha))
    shadow = shadow.filter(ImageFilter.GaussianBlur(radius=3.5))
    canvas.alpha_composite(shadow)


def draw_tower(canvas: Image.Image, family: str, level: int, cx: float, cy: float, px_per_unit: float,
               flip_spirit: bool = False, alpha_mul: float = 1.0):
    """Composite a real production Ink & Lanterns tower matching InkBattleArtBuilder.cs proportions."""
    # Subtle stone plinth footing shadow grounding the tower on the courtyard
    draw_ground_shadow(canvas, cx, cy + 2, 0.44 * px_per_unit, 0.22 * px_per_unit, alpha=int(98 * alpha_mul))

    # Draw subtle dark-slate beveled plinth base matching InkFlameFoundation.asset
    plinth = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    pd = ImageDraw.Draw(plinth)
    rw, rh = 0.40 * px_per_unit, 0.19 * px_per_unit
    pts = [
        (cx - rw * 0.72, cy - rh), (cx + rw * 0.72, cy - rh),
        (cx + rw, cy - rh * 0.25), (cx + rw, cy + rh * 0.40),
        (cx + rw * 0.72, cy + rh), (cx - rw * 0.72, cy + rh),
        (cx - rw, cy + rh * 0.40), (cx - rw, cy - rh * 0.25),
    ]
    pd.polygon(pts, fill=(44, 54, 66, int(220 * alpha_mul)), outline=(22, 28, 38, int(235 * alpha_mul)))
    canvas.alpha_composite(plinth)

    u = px_per_unit
    base_y = cy - 0.04 * u

    if family == "flame":
        sh_h = {1: 0.96, 2: 1.06, 3: 1.16}[level]
        fx_h = {1: 0.62, 2: 0.71, 3: 0.78}[level]
        paste_sprite(canvas, load_sprite(f"Flame{level}Shrine"), cx, base_y, sh_h * u, (0.5, 0.03), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Flame{level}Fox"), cx, base_y - sh_h * 0.87 * u, fx_h * u, (0.68, 0.03),
                     flip_x=flip_spirit, alpha_mul=alpha_mul)
    elif family == "tide":
        cfg = {
            1: (1.24, -0.14, 0.40, -0.15, 0.84, 0.94, 0.26, 0.02),
            2: (1.44, -0.14, 0.46, -0.14, 0.85, 1.06, 0.29, 0.02),
            3: (1.76, -0.16, 0.48, -0.21, 0.86, 1.18, 0.31, 0.02),
        }[level]
        sh_h, sh_x, b_h, bx, by, sp_h, sx, sy = cfg
        paste_sprite(canvas, load_sprite(f"Tide{level}Shrine"), cx + sh_x * u, base_y, sh_h * u, (0.5, 0.03), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Tide{level}Bell"), cx + bx * u, base_y - by * u, b_h * u, (0.5, 0.90), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Tide{level}Spirit"), cx + sx * u, base_y - sy * u, sp_h * u, (0.5, 0.05),
                     flip_x=flip_spirit, alpha_mul=alpha_mul)
    elif family == "gale":
        cfg = {
            1: (1.22, -0.14, 0.48, -0.15, 0.74, 0.94, 0.26, 0.02),
            2: (1.44, -0.15, 0.50, -0.16, 0.72, 1.08, 0.30, 0.02),
            3: (1.78, -0.17, 0.62, -0.18, 0.70, 1.20, 0.31, 0.02),
        }[level]
        sh_h, sh_x, t_h, tx, ty, sp_h, sx, sy = cfg
        paste_sprite(canvas, load_sprite(f"Gale{level}Shrine"), cx + sh_x * u, base_y, sh_h * u, (0.5, 0.03), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Gale{level}Talisman"), cx + tx * u, base_y - ty * u, t_h * u, (0.5, 0.50), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Gale{level}Spirit"), cx + sx * u, base_y - sy * u, sp_h * u, (0.5, 0.05),
                     flip_x=flip_spirit, alpha_mul=alpha_mul)
    elif family == "stone":
        cfg = {
            1: (0.96, -0.14, 0.46, -0.14, 0.94, 0.94, 0.28, 0.02),
            2: (1.24, -0.15, 0.54, -0.15, 0.98, 1.08, 0.30, 0.02),
            3: (1.62, -0.17, 0.68, -0.16, 1.14, 1.20, 0.32, 0.02),
        }[level]
        sh_h, sh_x, s_h, sx0, sy0, sp_h, sx, sy = cfg
        paste_sprite(canvas, load_sprite(f"Stone{level}Shrine"), cx + sh_x * u, base_y, sh_h * u, (0.5, 0.03), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Stone{level}Seal"), cx + sx0 * u, base_y - sy0 * u, s_h * u, (0.5, 0.50), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Stone{level}Spirit"), cx + sx * u, base_y - sy * u, sp_h * u, (0.5, 0.05),
                     flip_x=flip_spirit, alpha_mul=alpha_mul)
    elif family == "steam":
        cfg = {
            1: (0.76, -0.16, 0.72, -0.16, 0.54, 0.96, 0.28, 0.02),
            2: (1.02, -0.16, 0.70, -0.16, 0.78, 1.08, 0.31, 0.02),
            3: (1.38, -0.18, 0.86, -0.23, 0.95, 1.22, 0.33, 0.02),
        }[level]
        sh_h, sh_x, p_h, px0, py0, sp_h, sx, sy = cfg
        paste_sprite(canvas, load_sprite(f"Steam{level}Shrine"), cx + sh_x * u, base_y, sh_h * u, (0.5, 0.03), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Steam{level}Plume"), cx + px0 * u, base_y - py0 * u, p_h * u, (0.5, 0.08), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Steam{level}Spirit"), cx + sx * u, base_y - sy * u, sp_h * u, (0.5, 0.05),
                     flip_x=flip_spirit, alpha_mul=alpha_mul)
    elif family == "storm":
        cfg = {
            1: (0.64, 0.0, 0.80, -0.08, 0.88, 0.96, 0.04, 0.40),
            2: (0.64, 0.0, 0.88, 0.0, 1.02, 1.18, 0.02, 0.42),
            3: (0.78, 0.0, 1.04, 0.0, 1.22, 1.40, 0.03, 0.54),
        }[level]
        b_h, bx, c_h, cx0, cy0, cp_h, cpx, cpy = cfg
        paste_sprite(canvas, load_sprite(f"Storm{level}Base"), cx + bx * u, base_y, b_h * u, (0.5, 0.03), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Storm{level}Crest"), cx + cx0 * u, base_y - cy0 * u, c_h * u, (0.5, 0.50), alpha_mul=alpha_mul)
        paste_sprite(canvas, load_sprite(f"Storm{level}Carp"), cx + cpx * u, base_y - cpy * u, cp_h * u, (0.5, 0.14),
                     flip_x=flip_spirit, alpha_mul=alpha_mul)


def draw_enemy(canvas: Image.Image, kind: str, stride: int, cx: float, cy: float, px_per_unit: float,
               hp_ratio: float, statuses=None, flip_x: bool = False):
    """Composite a real production Ink Shade or Rift Warden with overhead HP bar & up to 2 status badges."""
    is_boss = (kind == "warden")
    h_u = 1.83 if is_boss else 1.19
    draw_ground_shadow(canvas, cx, cy + 3, (0.55 if is_boss else 0.34) * px_per_unit,
                       (0.24 if is_boss else 0.15) * px_per_unit, alpha=110)
    sp = load_sprite(("Warden" if is_boss else "Shade") + f"Stride{stride}")
    paste_sprite(canvas, sp, cx, cy - 0.05 * px_per_unit, h_u * px_per_unit, (0.5, 0.03), flip_x=flip_x)

    # Overhead HP bar (matching EnemyHealthBarView proportions)
    bar_y = cy - (h_u + 0.16) * px_per_unit
    bar_w = (0.95 if is_boss else 0.72) * px_per_unit
    bar_h = max(5, int(round(0.11 * px_per_unit)))
    d = ImageDraw.Draw(canvas)
    bx0, by0 = cx - bar_w / 2, bar_y
    d.rectangle((bx0 - 1, by0 - 1, bx0 + bar_w + 1, by0 + bar_h + 1), fill=(20, 12, 16, 235))
    fill_color = (232, 110, 96, 255) if is_boss else (66, 224, 92, 255)
    d.rectangle((bx0, by0, bx0 + bar_w * max(0.05, hp_ratio), by0 + bar_h), fill=fill_color)

    # Up to 2 status badges above HP bar
    if statuses:
        badge_colors = {
            "burn": ((215, 76, 52), (255, 206, 118)),
            "wet": ((48, 152, 198), (186, 242, 255)),
            "gust": ((76, 178, 146), (222, 255, 235)),
            "crack": ((166, 134, 94), (255, 224, 156)),
        }
        r = max(7, int(round(0.14 * px_per_unit)))
        total_w = len(statuses) * (2 * r + 4) - 4
        sx = cx - total_w / 2 + r
        sy = by0 - r - 4
        for st in statuses[:2]:
            bgc, fgc = badge_colors[st]
            d.ellipse((sx - r, sy - r, sx + r, sy + r), fill=(24, 28, 38, 235), outline=(231, 194, 121, 230), width=2)
            d.ellipse((sx - r + 3, sy - r + 3, sx + r - 3, sy + r - 3), fill=bgc + (245,))
            d.ellipse((sx - r // 3, sy - r // 3, sx + r // 3, sy + r // 3), fill=fgc + (255,))
            sx += 2 * r + 4


def draw_combat_vfx(canvas: Image.Image, events):
    """Draw clean restrained VFX.1a-c stylized projectiles/reactions without obscuring enemies."""
    vfx = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(vfx)
    for ev in events:
        kind = ev[0]
        if kind == "flame_orb":
            _, p0, p1 = ev
            # Warm tapered ember streak + bright core
            d.line([p0, p1], fill=(255, 132, 62, 155), width=6)
            d.line([p0, p1], fill=(255, 228, 138, 225), width=2)
            mx = p0[0] * 0.35 + p1[0] * 0.65
            my = p0[1] * 0.35 + p1[1] * 0.65
            d.ellipse((mx - 9, my - 9, mx + 9, my + 9), fill=(255, 118, 52, 200))
            d.ellipse((mx - 5, my - 5, mx + 5, my + 5), fill=(255, 245, 192, 255))
        elif kind == "storm_chain":
            _, pts = ev
            for i in range(len(pts) - 1):
                a, b = pts[i], pts[i + 1]
                mid = ((a[0] + b[0]) / 2 + 8, (a[1] + b[1]) / 2 - 12)
                d.line([a, mid, b], fill=(102, 228, 246, 170), width=6)
                d.line([a, mid, b], fill=(238, 252, 255, 245), width=2)
        elif kind == "steam_ring":
            _, c, rx, ry = ev
            d.ellipse((c[0] - rx, c[1] - ry, c[0] + rx, c[1] + ry),
                      fill=(228, 244, 242, 42), outline=(238, 248, 245, 190), width=3)
        elif kind == "tide_drop":
            _, p0, p1 = ev
            d.line([p0, p1], fill=(82, 212, 232, 150), width=4)
            mx = p0[0] * 0.4 + p1[0] * 0.6
            my = p0[1] * 0.4 + p1[1] * 0.6
            d.ellipse((mx - 6, my - 6, mx + 6, my + 6), fill=(168, 244, 255, 240))
    vfx_glow = vfx.filter(ImageFilter.GaussianBlur(radius=3))
    canvas.alpha_composite(vfx_glow)
    canvas.alpha_composite(vfx)


def draw_build_overlay(canvas: Image.Image, grid_to_px, occupied, selected_cell, radius_cells=3.0):
    """Contextual BuildCellOverlay strokes (ART.REWORK.0c) + 4-corner bracket + range preview."""
    ov = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)

    # Available cell short strokes (subtle warm sage-cream, zero grid clutter)
    for z in range(-4, 4):
        for x in range(-6, 6):
            if (x, z) in BLOCKED_CELLS or (x, z) in occupied or (x, z) == selected_cell:
                continue
            p0 = grid_to_px(x - 0.09, z)
            p1 = grid_to_px(x + 0.09, z)
            d.line([p0, p1], fill=(214, 236, 220, 140), width=3)

    # Range preview circle around selected cell (projected through exact grid affine!)
    sx, sz = selected_cell
    ring_pts = []
    for k in range(65):
        ang = 2 * math.pi * k / 64.0
        ring_pts.append(grid_to_px(sx + radius_cells * math.cos(ang), sz + radius_cells * math.sin(ang)))
    d.polygon(ring_pts, fill=(116, 224, 228, 30))
    d.line(ring_pts, fill=(142, 240, 242, 210), width=3)

    # Selected cell 4-corner warm-gold bracket
    for cx_s in (-1, 1):
        for cz_s in (-1, 1):
            c = grid_to_px(sx + cx_s * 0.47, sz + cz_s * 0.47)
            a = grid_to_px(sx + cx_s * 0.24, sz + cz_s * 0.47)
            b = grid_to_px(sx + cx_s * 0.47, sz + cz_s * 0.24)
            d.line([a, c, b], fill=(255, 214, 134, 245), width=3)

    canvas.alpha_composite(ov)


def add_concept_tag(canvas: Image.Image, text: str, top_center: bool = False):
    """Explicit non-removable concept disclaimer badge so mockups are never mistaken for GameView."""
    w, h = canvas.size
    font = load_font(max(13, int(round(h * 0.019))), bold=True)
    d = ImageDraw.Draw(canvas)
    tb = d.textbbox((0, 0), text, font=font)
    tw, th = tb[2] - tb[0], tb[3] - tb[1]
    pad_x, pad_y = 12, 5
    if top_center:
        x0 = (w - (tw + pad_x * 2)) // 2
        y0 = int(round(h * 0.125))
    else:
        x0, y0 = 14, h - th - pad_y * 2 - 12
    ov = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    od.rounded_rectangle((x0, y0, x0 + tw + pad_x * 2, y0 + th + pad_y * 2),
                         radius=7, fill=(16, 20, 32, 205), outline=(231, 194, 121, 185), width=1)
    od.text((x0 + pad_x, y0 + pad_y - 1), text, font=font, fill=(245, 233, 209, 240))
    canvas.alpha_composite(ov)


def compose_variant(variant_key: str, master_path: str, master_wps, out_w: int, out_h: int,
                    scale_h: float, y_offset: int, mode: str, hud_overlay: Image.Image,
                    unit_scale_boost: float, out_path: str):
    master = Image.open(master_path).convert("RGBA")
    canvas, (x0, y0, sf) = extend_backdrop(master, out_w, out_h, scale_h, y_offset, variant_key)
    cu, cv = fit_affine_from_waypoints(master_wps)

    def grid_to_px(gx: float, gz: float):
        mu = cu[0] * gx + cu[1] * gz + cu[2]
        mv = cv[0] * gx + cv[1] * gz + cv[2]
        return (x0 + mu * sf, y0 + mv * sf)

    # Effective pixels per world unit on this canvas (measured directly from painted grid spacing!)
    p00 = grid_to_px(0, 0)
    p10 = grid_to_px(1, 0)
    p01 = grid_to_px(0, 1)
    step_x = math.hypot(p10[0] - p00[0], p10[1] - p00[1])
    step_z = math.hypot(p01[0] - p00[0], p01[1] - p00[1])
    # In 38-44 deg pitch orthographic view, vertical world-to-screen px/u is ~step_x / cos(yaw)
    px_per_u = max(step_x, step_z * 1.45) * unit_scale_boost

    if mode == "prep":
        towers = [
            ("flame", 2, (-3, -1)),
            ("tide", 1, (-1, -1)),
            ("gale", 1, (1, 1)),
            ("storm", 1, (3, 1)),
        ]
        selected_cell = (-1, 1)
        draw_build_overlay(canvas, grid_to_px, {c for _, _, c in towers}, selected_cell, radius_cells=3.0)
        # Depth-sort towers + preview by screen y
        draw_items = []
        for fam, lvl, (gx, gz) in towers:
            cx, cy = grid_to_px(gx, gz)
            draw_items.append((cy, "tower", fam, lvl, cx, cy, 1.0))
        pcx, pcy = grid_to_px(*selected_cell)
        draw_items.append((pcy, "tower", "steam", 1, pcx, pcy, 0.72))
        draw_items.sort(key=lambda item: item[0])
        for item in draw_items:
            _, _, fam, lvl, cx, cy, a = item
            draw_tower(canvas, fam, lvl, cx, cy, px_per_u, alpha_mul=a)
    else:
        # Dense Wave 8 combat with ALL 6 tower families cleanly separated + 4 Shades + Rift Warden boss!
        towers = [
            ("flame", 3, (-4, 0)),
            ("tide", 2, (-2, -3)),
            ("stone", 2, (-2, 1)),
            ("gale", 2, (2, -2)),
            ("steam", 2, (1, 0)),
            ("storm", 3, (3, 0)),
        ]
        enemies = [
            ("warden", 1, 2.1, 0.74, ["burn", "crack"]),
            ("shade", 0, 4.9, 0.58, ["burn", "wet"]),
            ("shade", 2, 7.2, 0.42, ["wet", "gust"]),
            ("shade", 1, 10.3, 0.68, ["gust"]),
            ("shade", 0, 12.1, 0.34, ["wet", "crack"]),
        ]
        draw_items = []
        tower_centers = {}
        for fam, lvl, (gx, gz) in towers:
            cx, cy = grid_to_px(gx, gz)
            tower_centers[fam] = (cx, cy)
            draw_items.append((cy, "tower", fam, lvl, cx, cy))
        enemy_centers = []
        for kind, st, dist, hp, sts in enemies:
            gx, gz = path_pos(dist)
            cx, cy = grid_to_px(gx, gz)
            enemy_centers.append((kind, cx, cy))
            draw_items.append((cy, "enemy", kind, st, cx, cy, hp, sts))
        draw_items.sort(key=lambda item: item[0])

        # Steam AoE ring under ground plane around enemy #2 before foreground sprites
        e_steam = enemy_centers[2]
        draw_combat_vfx(canvas, [("steam_ring", (e_steam[1], e_steam[2] - 6), 0.75 * px_per_u, 0.38 * px_per_u)])

        for item in draw_items:
            if item[1] == "tower":
                _, _, fam, lvl, cx, cy = item
                draw_tower(canvas, fam, lvl, cx, cy, px_per_u)
            else:
                _, _, kind, st, cx, cy, hp, sts = item
                draw_enemy(canvas, kind, st, cx, cy, px_per_u, hp, sts)

        # Clean crisp foreground combat projectiles (flame orb, tide drop, storm chain)
        f_pos = tower_centers["flame"]
        t_pos = tower_centers["tide"]
        s_pos = tower_centers["storm"]
        w_pos = enemy_centers[0]
        e1_pos = enemy_centers[1]
        e3_pos = enemy_centers[3]
        e4_pos = enemy_centers[4]
        draw_combat_vfx(canvas, [
            ("flame_orb", (f_pos[0] + 14, f_pos[1] - 1.2 * px_per_u), (w_pos[1], w_pos[2] - 0.65 * px_per_u)),
            ("tide_drop", (t_pos[0] + 10, t_pos[1] - 0.85 * px_per_u), (e1_pos[1], e1_pos[2] - 0.45 * px_per_u)),
            ("storm_chain", [
                (s_pos[0] + 8, s_pos[1] - 1.15 * px_per_u),
                (e4_pos[1], e4_pos[2] - 0.45 * px_per_u),
                (e3_pos[1], e3_pos[2] - 0.45 * px_per_u),
            ]),
        ])

    # Composite real Unity HUD overlay
    canvas.alpha_composite(hud_overlay)
    label = f"CONCEPT {variant_key} MOCKUP · {out_w}x{out_h} · NOT Unity GameView (AI backdrop + real Ink sprites/HUD)"
    add_concept_tag(canvas, label, top_center=(mode == "prep"))
    canvas.convert("RGB").save(out_path, optimize=True)
    print(f"Wrote {out_path} ({out_w}x{out_h}, effective px/u={px_per_u:.1f})")
    return canvas, grid_to_px


def build_heart_sheet():
    src = Image.open(os.path.join(REF_DIR, "heart_of_the_seal_master.jpg")).convert("RGBA")
    sw, sh = src.size
    header_h = 84
    out_w, out_h = sw, sh + header_h + 44
    canvas = Image.new("RGBA", (out_w, out_h), (240, 231, 212, 255))
    canvas.paste(src, (0, header_h))

    d = ImageDraw.Draw(canvas)
    f_title = load_font(28, bold=True)
    f_sub = load_font(16, bold=False)
    f_badge = load_font(18, bold=True)
    f_note = load_font(15, bold=False)

    # Top title banner in Ink and Lanterns parchment/indigo theme
    d.rectangle((0, 0, out_w, header_h), fill=(22, 28, 42, 255))
    d.line([(0, header_h - 2), (out_w, header_h - 2)], fill=(231, 194, 121, 255), width=3)
    d.text((28, 14), "HEART OF THE SEAL (СЕРДЦЕ ПЕЧАТИ) — ENDPOINT CONCEPT SHEET", font=f_title, fill=(245, 233, 209, 255))
    d.text((28, 50), "Protected sanctuary objective at (5, 2) · Distinct from towers & spawn gate · Leak cue = visual feedback on existing HP loss (no new mechanics)",
           font=f_sub, fill=(203, 191, 175, 255))

    # Quadrant badges
    badges = [
        (22, header_h + 14, "CONCEPT A · Normal State (Floating Crystal Sanctum)", (34, 88, 86)),
        (sw // 2 + 22, header_h + 14, "CONCEPT A · Enemy Leak / HP-Loss Cue", (152, 46, 48)),
        (22, header_h + sh // 2 + 14, "CONCEPT B · Normal State (Runic Astrolabe Altar)", (34, 88, 86)),
        (sw // 2 + 22, header_h + sh // 2 + 14, "CONCEPT B · Enemy Leak / HP-Loss Cue", (152, 46, 48)),
    ]
    for bx, by, txt, col in badges:
        tb = d.textbbox((0, 0), txt, font=f_badge)
        bw, bh = tb[2] - tb[0], tb[3] - tb[1]
        d.rounded_rectangle((bx, by, bx + bw + 22, by + bh + 12), radius=6,
                            fill=col + (235,), outline=(231, 194, 121, 230), width=2)
        d.text((bx + 11, by + 5), txt, font=f_badge, fill=(248, 240, 224, 255))

    # Footer note
    d.rectangle((0, out_h - 44, out_w, out_h), fill=(22, 28, 42, 255))
    d.text((24, out_h - 32), "CONCEPT ART MOCKUP (AI-generated visual exploration, Style B) — endpoint coordinates (5,2), leak damage & HP rules unchanged; awaits owner approval.",
           font=f_note, fill=(215, 205, 190, 255))

    out_path = os.path.join(CONCEPT_DIR, "heart-of-the-seal-states.png")
    canvas.convert("RGB").save(out_path, optimize=True)
    print(f"Wrote {out_path} ({out_w}x{out_h})")


def build_comparison_sheet(base_img_path, comp_a_path, comp_b_path):
    """3-row high-res executive comparison sheet at 1600x720 aspect."""
    imgs = [
        ("BASELINE (Real Unity GameView, Mobile_RPAsset, 1600x720) — ortho=8.5, 42.4 px/u, grid 37.4% W, Heart 25px", Image.open(base_img_path)),
        ("CONCEPT A (Mockup, Recommended) — Wide 3/4 Diorama, ortho=5.05, 71.3 px/u (+68%), Left->Right, Crystal Heart 153px", Image.open(comp_a_path)),
        ("CONCEPT B (Mockup) — Tactical 2.5D Isometric Bastion, ortho=6.15, 58.5 px/u (+38%), Diamond Path, Astrolabe Heart 102px", Image.open(comp_b_path)),
    ]
    tw, th = 1280, 576
    bar_h = 38
    pad = 16
    out_w = tw + pad * 2
    out_h = 3 * (th + bar_h + pad) + pad + 56
    sheet = Image.new("RGB", (out_w, out_h), (16, 20, 32))
    d = ImageDraw.Draw(sheet)
    f_hdr = load_font(22, bold=True)
    f_lbl = load_font(16, bold=True)

    d.text((pad, 16), "VEILWARD ART.REWORK.2a (#129) — BASELINE vs CONCEPT A vs CONCEPT B (20:9 Android 1600x720)", font=f_hdr, fill=(245, 233, 209))
    y = 56
    for title, im in imgs:
        d.rectangle((pad, y, pad + tw, y + bar_h), fill=(30, 40, 56))
        d.text((pad + 12, y + 9), title, font=f_lbl, fill=(231, 194, 121))
        y += bar_h
        sheet.paste(im.resize((tw, th), Image.Resampling.LANCZOS), (pad, y))
        y += th + pad

    out_path = os.path.join(CONCEPT_DIR, "concept-sheet-comparison.png")
    sheet.save(out_path, optimize=True)
    print(f"Wrote {out_path} ({out_w}x{out_h})")


def build_native_crops(base_boss_path, comp_a_combat_path, comp_b_combat_path, grid_a, grid_b):
    """
    Create STRICT 1:1 native-pixel (ZERO scaling!) readability comparison strips
    directly from the 1600x720 frames.
    """
    b_im = Image.open(base_boss_path).convert("RGB")
    a_im = Image.open(comp_a_combat_path).convert("RGB")
    c_im = Image.open(comp_b_combat_path).convert("RGB")

    def crop_centered(im, cx, cy, cw, ch):
        w, h = im.size
        x0 = max(0, min(w - cw, int(round(cx - cw / 2))))
        y0 = max(0, min(h - ch, int(round(cy - ch / 2))))
        return im.crop((x0, y0, x0 + cw, y0 + ch))

    # 1) Towers & Enemies (Shades + Rift Warden + mixed towers) — 500x360 exact 1:1 pixels each
    cw, ch = 500, 360
    base_combat_crop = crop_centered(b_im, 795, 315, cw, ch)
    a_mid = grid_a(-1.2, -1.2)
    b_mid = grid_b(-1.0, -1.0)
    a_combat_crop = crop_centered(a_im, a_mid[0], a_mid[1] - 20, cw, ch)
    b_combat_crop = crop_centered(c_im, b_mid[0], b_mid[1] - 20, cw, ch)

    def make_strip(out_path, header, panels):
        pad, hdr_h, lbl_h = 16, 48, 34
        pw, ph = panels[0][1].size
        out_w = pad + len(panels) * (pw + pad)
        out_h = hdr_h + lbl_h + ph + pad * 2
        strip = Image.new("RGB", (out_w, out_h), (16, 20, 32))
        d = ImageDraw.Draw(strip)
        f_h = load_font(19, bold=True)
        f_l = load_font(14, bold=True)
        d.text((pad, 13), header, font=f_h, fill=(245, 233, 209))
        x = pad
        for title, im in panels:
            d.rectangle((x, hdr_h, x + pw, hdr_h + lbl_h), fill=(30, 40, 56))
            d.text((x + 10, hdr_h + 8), title, font=f_l, fill=(231, 194, 121))
            strip.paste(im, (x, hdr_h + lbl_h))
            d.rectangle((x, hdr_h, x + pw - 1, hdr_h + lbl_h + ph - 1), outline=(120, 110, 95), width=1)
            x += pw + pad
        strip.save(out_path, optimize=True)
        print(f"Wrote {out_path} ({out_w}x{out_h}, 1:1 native pixels)")

    make_strip(
        os.path.join(CROP_DIR, "crop-1to1-towers-and-enemies.png"),
        "1:1 NATIVE PIXEL READABILITY (100% scale from 1600x720, zero zoom) — Towers, Shades & Rift Warden",
        [
            ("BASELINE (Unity GameView, 42.4 px/u)", base_combat_crop),
            ("CONCEPT A (Mockup, 71.3 px/u)", a_combat_crop),
            ("CONCEPT B (Mockup, 58.5 px/u)", b_combat_crop),
        ],
    )

    # 2) Heart of the Seal Endpoint — 420x320 exact 1:1 pixels each
    hw, hh = 420, 320
    base_heart_crop = crop_centered(b_im, 710, 495, hw, hh)
    a_h = grid_a(5.0, 2.0)
    b_h = grid_b(5.0, 2.0)
    a_heart_crop = crop_centered(a_im, a_h[0] - 10, a_h[1] - 35, hw, hh)
    b_heart_crop = crop_centered(c_im, b_h[0] - 10, b_h[1] - 10, hw, hh)

    make_strip(
        os.path.join(CROP_DIR, "crop-1to1-endpoints-heart.png"),
        "1:1 NATIVE PIXEL READABILITY (100% scale from 1600x720, zero zoom) — Endpoint: Heart of the Seal",
        [
            ("BASELINE ('pot' SealHeart, 25px tall)", base_heart_crop),
            ("CONCEPT A (Crystal Shrine Sanctum)", a_heart_crop),
            ("CONCEPT B (Runic Astrolabe Altar)", b_heart_crop),
        ],
    )


def main():
    # Extract real production Unity HUD overlays from captured baseline screenshots (tight HUD-only boxes!)
    hud_720_prep = extract_hud_overlay(
        os.path.join(BASE_DIR, "01-baseline-1600x720-prep-6families.png"),
        [(0, 0, 815, 92), (1180, 0, 1600, 118), (130, 560, 1470, 720)],
    )
    hud_720_combat = extract_hud_overlay(
        os.path.join(BASE_DIR, "03-baseline-1600x720-boss-dense.png"),
        [(0, 0, 815, 92), (0, 92, 520, 205), (1440, 0, 1600, 120), (1380, 550, 1600, 720)],
    )
    hud_900_combat = extract_hud_overlay(
        os.path.join(BASE_DIR, "04-baseline-1600x900-boss-dense.png"),
        [(0, 0, 960, 116), (0, 116, 595, 250), (1420, 0, 1600, 145), (1340, 690, 1600, 900)],
    )

    # Calibrated master waypoints on 1376x768 paintings
    wps_a = [(345, 488), (748, 434), (688, 282), (1025, 232)]
    wps_b = [(368, 304), (645, 438), (775, 294), (995, 398)]

    master_a = os.path.join(REF_DIR, "concept_a_environment_master.jpg")
    master_b = os.path.join(REF_DIR, "concept_b_environment_master.jpg")

    # Concept A: 1600x720 Prep & Combat, 1600x900 Combat (faithful to 71.3 px/u diorama scale)
    compose_variant("A", master_a, wps_a, 1600, 720, 0.88, 42, "prep", hud_720_prep, 1.08,
                    os.path.join(CONCEPT_DIR, "concept-a-1600x720-prep.png"))
    _, grid_a_720 = compose_variant("A", master_a, wps_a, 1600, 720, 0.88, 42, "combat", hud_720_combat, 1.08,
                                    os.path.join(CONCEPT_DIR, "concept-a-1600x720-combat.png"))
    compose_variant("A", master_a, wps_a, 1600, 900, 0.90, 48, "combat", hud_900_combat, 1.08,
                    os.path.join(CONCEPT_DIR, "concept-a-1600x900-combat.png"))

    # Concept B: 1600x720 Prep & Combat, 1600x900 Combat (faithful to 58.5 px/u tactical isometric scale)
    compose_variant("B", master_b, wps_b, 1600, 720, 0.87, 40, "prep", hud_720_prep, 0.98,
                    os.path.join(CONCEPT_DIR, "concept-b-1600x720-prep.png"))
    _, grid_b_720 = compose_variant("B", master_b, wps_b, 1600, 720, 0.87, 40, "combat", hud_720_combat, 0.98,
                                    os.path.join(CONCEPT_DIR, "concept-b-1600x720-combat.png"))
    compose_variant("B", master_b, wps_b, 1600, 900, 0.89, 46, "combat", hud_900_combat, 0.98,
                    os.path.join(CONCEPT_DIR, "concept-b-1600x900-combat.png"))

    # Heart of the Seal annotated sheet
    build_heart_sheet()

    # Side-by-side comparison sheet + 1:1 native pixel crops
    build_comparison_sheet(
        os.path.join(BASE_DIR, "03-baseline-1600x720-boss-dense.png"),
        os.path.join(CONCEPT_DIR, "concept-a-1600x720-combat.png"),
        os.path.join(CONCEPT_DIR, "concept-b-1600x720-combat.png"),
    )
    build_native_crops(
        os.path.join(BASE_DIR, "03-baseline-1600x720-boss-dense.png"),
        os.path.join(CONCEPT_DIR, "concept-a-1600x720-combat.png"),
        os.path.join(CONCEPT_DIR, "concept-b-1600x720-combat.png"),
        grid_a_720,
        grid_b_720,
    )


if __name__ == "__main__":
    main()
