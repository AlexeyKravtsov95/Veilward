#!/usr/bin/env python3
"""
Unified camera model, projection/overlap auditor, and deterministic concept compositor
for VEILWARD ART.REWORK.2a (#129).

Single source of truth:
  - CAMERA_MODELS defines exact orthographic camera poses & unit scale multipliers for
    Baseline, Concept A, and Concept B.
  - Exports Docs/review/ART.REWORK.2a/baseline/camera-comparison.json directly from CAMERA_MODELS.
  - Aligns AI-painted environment masters via least-squares similarity fit (uniform scale +
    translation, zero distortion) to exact orthographic waypoints and exports exact projection
    residuals + full visual bounding-box overlap audits to
    Docs/review/ART.REWORK.2a/baseline/projection-and-overlap-audit.json.
  - Composites real production Ink & Lanterns RGBA sprites (scaled strictly by
    camera_px_per_unit * unit_scale from CAMERA_MODELS) and real Unity HUD overlays onto
    1600x720 and 1600x900 frames in both Preparation and Dense Combat.

All concept outputs are explicitly marked as CONCEPT MOCKUPs (not Unity GameView renders).
"""

import collections
import json
import math
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
REF_DIR = os.path.join(REPO_ROOT, "ArtSource", "References", "ART_REWORK_2")
SPRITE_DIR = os.path.join(REPO_ROOT, "Assets", "_Game", "Art", "Sprites", "InkAndLanterns")
BASE_DIR = os.path.join(REPO_ROOT, "Docs", "review", "ART.REWORK.2a", "baseline")
CONCEPT_DIR = os.path.join(REPO_ROOT, "Docs", "review", "ART.REWORK.2a", "concepts")
CROP_DIR = os.path.join(REPO_ROOT, "Docs", "review", "ART.REWORK.2a", "crops")

os.makedirs(BASE_DIR, exist_ok=True)
os.makedirs(CONCEPT_DIR, exist_ok=True)
os.makedirs(CROP_DIR, exist_ok=True)

# Exact Domain 12x8 grid (origin (-6,-4), cellSize 1.0): 81 buildable, 15 blocked path cells
BLOCKED_CELLS = {
    (-5, -2), (-4, -2), (-3, -2), (-2, -2), (-1, -2), (0, -2),
    (0, -1), (0, 0), (0, 1), (0, 2),
    (1, 2), (2, 2), (3, 2), (4, 2), (5, 2),
}
BUILDABLE_CELLS = [(x, z) for z in range(-4, 4) for x in range(-6, 6) if (x, z) not in BLOCKED_CELLS]
ALL_CELLS = [(x, z) for z in range(-4, 4) for x in range(-6, 6)]
GRID_CORNERS_3D = [(-6.5, 0.0, -4.5), (5.5, 0.0, -4.5), (5.5, 0.0, 3.5), (-6.5, 0.0, 3.5)]
WAYPOINTS_3D = [(-5.0, 0.0, -2.0), (0.0, 0.0, -2.0), (0.0, 0.0, 2.0), (5.0, 0.0, 2.0)]

# Authoritative camera models shared identically by camera-comparison.json, overlap audit, and compositor
CAMERA_MODELS = {
    "Baseline": {
        "key": "Baseline",
        "pos": (8.0, 11.0, 8.0),
        "target": (0.0, 0.0, 0.0),
        "orthoBase": 8.50,
        "adaptMinAspect": None,
        "unitScale": 1.00,
        "heartH": 0.59,
        "heartW": 0.92,
    },
    "Concept A (Wide 3/4 Diorama)": {
        "key": "A",
        "pos": (-2.2, 10.6, -13.6),
        "target": (-0.5, 0.18, -0.15),
        "orthoBase": 5.45,
        "adaptMinAspect": 1.65,
        "unitScale": 1.05,
        "heartH": 1.90,
        "heartW": 1.55,
    },
    "Concept B (Tactical 2.5D Iso)": {
        "key": "B",
        "pos": (5.8, 12.2, -11.4),
        "target": (-0.5, 0.25, -0.15),
        "orthoBase": 6.40,
        "adaptMinAspect": 1.72,
        "unitScale": 1.05,
        "heartH": 1.45,
        "heartW": 1.65,
    },
}

VIEWPORTS = [
    ("1600x720", 1600, 720),
    ("1600x900", 1600, 900),
    ("1136x640", 1136, 640),
    ("2560x1600", 2560, 1600),
    ("2048x1536", 2048, 1536),
]

# Calibrated path waypoints on the 1376x768 hand-painted concept masters
MASTER_WAYPOINTS = {
    "A": [(345.0, 488.0), (748.0, 434.0), (688.0, 282.0), (1025.0, 232.0)],
    "B": [(368.0, 304.0), (645.0, 438.0), (775.0, 294.0), (995.0, 398.0)],
}


# ---------------------------------------------------------------------------
# Unified Orthographic Camera Math
# ---------------------------------------------------------------------------

def _norm(v):
    l = math.sqrt(sum(c * c for c in v))
    return tuple(c / l for c in v)


def _sub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def _cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def _dot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def effective_ortho(model, w: int, h: int) -> float:
    aspect = w / h
    adapt = model["adaptMinAspect"]
    base = model["orthoBase"]
    if adapt and aspect < adapt:
        return base * (adapt / aspect)
    return base


def camera_axes(model):
    fwd = _norm(_sub(model["target"], model["pos"]))
    right = _norm(_cross((0.0, 1.0, 0.0), fwd))  # Unity left-handed
    up = _cross(fwd, right)
    pitch = math.degrees(math.atan2(-fwd[1], math.sqrt(fwd[0] ** 2 + fwd[2] ** 2)))
    yaw = math.degrees(math.atan2(fwd[0], fwd[2]))
    return fwd, right, up, pitch, yaw


def project_world(model, w: int, h: int, pt3d):
    _, right, up, _, _ = camera_axes(model)
    ortho = effective_ortho(model, w, h)
    hw, hh = ortho * (w / h), ortho
    rel = _sub(pt3d, model["pos"])
    cx = _dot(rel, right)
    cy = _dot(rel, up)
    return ((cx / hw * 0.5 + 0.5) * w, (0.5 - cy / hh * 0.5) * h)


def path_pos(dist: float):
    d = max(0.0, min(14.0, dist))
    if d <= 5.0:
        return (-5.0 + d, -2.0)
    if d <= 9.0:
        return (0.0, -2.0 + (d - 5.0))
    return (d - 9.0, 2.0)


def get_hud_boxes(w: int, h: int, mode: str):
    """Exact HUD boxes from BattlePlayerUiBuilder.cs (CanvasScaler ref 800x450 matchHeight=1)."""
    s = h / 450.0
    boxes = {
        "StatsPanel": (10 * s, 10 * s, 295 * s, 56 * s),
        "PhasePlate": (304 * s, 12 * s, 432 * s, 52 * s),
        "PauseButton": (w - 70 * s, 8 * s, w - 10 * s, 68 * s),
    }
    if mode == "prep":
        boxes["StartWave"] = (w - 215 * s, 8 * s, w - 78 * s, 68 * s)
        pw = min(718 * s, w - 20 * s)
        boxes["PlacementPanel"] = ((w - pw) / 2.0, h - 92 * s, (w + pw) / 2.0, h - 8 * s)
    else:
        boxes["BossPanel"] = (10 * s, 60 * s, 256 * s, 112 * s)
        boxes["RiftSeal"] = (w - 110 * s, h - 100 * s, w - 10 * s, h - 8 * s)
    return boxes


def rect_intersect_area(a, b) -> float:
    ix0, iy0 = max(a[0], b[0]), max(a[1], b[1])
    ix1, iy1 = min(a[2], b[2]), min(a[3], b[3])
    if ix1 <= ix0 or iy1 <= iy0:
        return 0.0
    return (ix1 - ix0) * (iy1 - iy0)


def fit_similarity_to_camera(master_wps, cam_wps):
    """Optimal uniform scale + translation (zero shear/rotation/aspect warp) mapping master -> camera."""
    mx = sum(p[0] for p in master_wps) / len(master_wps)
    my = sum(p[1] for p in master_wps) / len(master_wps)
    cx = sum(p[0] for p in cam_wps) / len(cam_wps)
    cy = sum(p[1] for p in cam_wps) / len(cam_wps)
    num = sum((m[0] - mx) * (c[0] - cx) + (m[1] - my) * (c[1] - cy) for m, c in zip(master_wps, cam_wps))
    den = sum((m[0] - mx) ** 2 + (m[1] - my) ** 2 for m in master_wps)
    sf = num / den
    x0 = cx - sf * mx
    y0 = cy - sf * my
    return sf, x0, y0


def fit_affine_from_waypoints(pts_2d):
    """Least-squares 2D affine mapping Domain (x, z) -> (u, v) from 4 path waypoints."""
    domain_pts = [(-5.0, -2.0), (0.0, -2.0), (0.0, 2.0), (5.0, 2.0)]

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
    for (x, z), (u, v) in zip(domain_pts, pts_2d):
        row = [x, z, 1.0]
        for i in range(3):
            Xtu[i] += row[i] * u
            Xtv[i] += row[i] * v
            for j in range(3):
                XtX[i][j] += row[i] * row[j]
    return solve_3x3(XtX, Xtu), solve_3x3(XtX, Xtv)


# ---------------------------------------------------------------------------
# Camera Comparison & Full Visual BBox Overlap Audit
# ---------------------------------------------------------------------------

def build_camera_and_overlap_audits():
    cam_comparison = {}
    overlap_audit = {}

    for model_name, model in CAMERA_MODELS.items():
        cam_comparison[model_name] = {}
        overlap_audit[model_name] = {}
        _, _, _, pitch, yaw = camera_axes(model)
        u_scale = model["unitScale"]
        heart_h = model["heartH"]
        heart_w = model["heartW"]

        for vname, w, h in VIEWPORTS:
            ortho = effective_ortho(model, w, h)
            px_u = h / (2.0 * ortho)
            eff_u = px_u * u_scale

            gc = [project_world(model, w, h, p) for p in GRID_CORNERS_3D]
            cc = [project_world(model, w, h, (x, 0.0, z)) for (x, z) in ALL_CELLS]
            wps = [project_world(model, w, h, p) for p in WAYPOINTS_3D]
            p00 = project_world(model, w, h, (0.0, 0.0, 0.0))
            p10 = project_world(model, w, h, (1.0, 0.0, 0.0))
            p01 = project_world(model, w, h, (0.0, 0.0, 1.0))

            minX, maxX = min(p[0] for p in gc), max(p[0] for p in gc)
            minY, maxY = min(p[1] for p in gc), max(p[1] for p in gc)
            step_x = math.hypot(p10[0] - p00[0], p10[1] - p00[1])
            step_z = math.hypot(p01[0] - p00[0], p01[1] - p00[1])
            dy_z = abs(p01[1] - p00[1])

            hud_prep = get_hud_boxes(w, h, "prep")
            hud_comb = get_hud_boxes(w, h, "combat")
            top_hud_y = hud_prep["StartWave"][3]
            bot_place_y = hud_prep["PlacementPanel"][1]

            cells_under_top = sum(1 for (_, y) in cc if y < top_hud_y)
            cells_under_bot = sum(1 for (_, y) in cc if y > bot_place_y)
            cells_oob = sum(1 for (x, y) in cc if x < 0 or x > w or y < 0 or y > h)

            # Exact opaque visible sprite heights (0.938 opaque ratio * InkBattleArtBuilder world height)
            flame1_px = 1.35 * eff_u
            flame3_px = 1.74 * eff_u
            l3_max_px = 1.85 * eff_u
            shade_px = 1.12 * eff_u
            warden_px = 1.72 * eff_u
            heart_px = heart_h * px_u

            cam_comparison[model_name][vname] = {
                "w": w, "h": h,
                "pos": list(model["pos"]),
                "target": list(model["target"]),
                "ortho": round(ortho, 2),
                "pxPerUnit": round(px_u, 2),
                "unitScale": u_scale,
                "effectiveSpritePxPerUnit": round(eff_u, 2),
                "pitchDeg": round(pitch, 1),
                "yawDeg": round(yaw, 1),
                "gridWpx": round(maxX - minX, 1),
                "gridHpx": round(maxY - minY, 1),
                "gridWPct": round((maxX - minX) / w * 100.0, 1),
                "gridHPct": round((maxY - minY) / h * 100.0, 1),
                "gridMinX": round(minX, 1), "gridMaxX": round(maxX, 1),
                "gridMinY": round(minY, 1), "gridMaxY": round(maxY, 1),
                "topHudPx": round(top_hud_y, 1),
                "botPlacePx": round(bot_place_y, 1),
                "groundCentersUnderTopHud": cells_under_top,
                "groundCentersUnderBotPlace": cells_under_bot,
                "groundCentersOob": cells_oob,
                "flame1Px": round(flame1_px, 1),
                "flame3Px": round(flame3_px, 1),
                "l3MaxPx": round(l3_max_px, 1),
                "shadePx": round(shade_px, 1),
                "wardenPx": round(warden_px, 1),
                "heartPx": round(heart_px, 1),
                "stepXpx": round(step_x, 1),
                "stepZpx": round(step_z, 1),
                "dyZpx": round(dy_z, 1),
                "waypoints": [[round(x, 1), round(y, 1)] for (x, y) in wps],
                "gridCorners": [[round(x, 1), round(y, 1)] for (x, y) in gc],
            }

            # Full visual bounding-box overlap checks
            l3_top_hud = []
            l3_boss_hud = []
            l3_bot_panel = []
            l3_rift_seal = []
            l3_oob = []
            for (gx, gz) in BUILDABLE_CELLS:
                cx, cy = project_world(model, w, h, (gx, 0.0, gz))
                box = (cx - 0.77 * eff_u, cy - 1.85 * eff_u, cx + 0.77 * eff_u, cy + 0.22 * px_u)
                if box[0] < 0 or box[1] < 0 or box[2] > w or box[3] > h:
                    l3_oob.append({"cell": [gx, gz], "topY": round(box[1], 1), "botY": round(box[3], 1)})
                for hk in ("StatsPanel", "PhasePlate", "StartWave", "PauseButton"):
                    a = rect_intersect_area(box, hud_prep[hk])
                    if a > 0:
                        l3_top_hud.append({"cell": [gx, gz], "hud": hk, "topY": round(box[1], 1),
                                           "overlapPct": round(a / ((box[2] - box[0]) * (box[3] - box[1])) * 100, 1)})
                a_boss = rect_intersect_area(box, hud_comb["BossPanel"])
                if a_boss > 0:
                    l3_boss_hud.append({"cell": [gx, gz], "overlapPct": round(a_boss / ((box[2] - box[0]) * (box[3] - box[1])) * 100, 1)})
                a_bot = rect_intersect_area(box, hud_prep["PlacementPanel"])
                if a_bot > 0:
                    l3_bot_panel.append({"cell": [gx, gz], "botY": round(box[3], 1)})
                a_rs = rect_intersect_area(box, hud_comb["RiftSeal"])
                if a_rs > 0:
                    l3_rift_seal.append({"cell": [gx, gz]})

            # Heart of the Seal bbox vs ALL HUD boxes + neighboring buildable cells
            hx, hy = project_world(model, w, h, (5.0, 0.0, 2.0))
            heart_box = (hx - 0.5 * heart_w * px_u, hy - heart_h * px_u, hx + 0.5 * heart_w * px_u, hy + 0.30 * px_u)
            heart_area = (heart_box[2] - heart_box[0]) * (heart_box[3] - heart_box[1])
            heart_hud_overlaps = []
            for mode_name, hdict in (("prep", hud_prep), ("combat", hud_comb)):
                for hk, hb in hdict.items():
                    a = rect_intersect_area(heart_box, hb)
                    if a > 0:
                        heart_hud_overlaps.append({"mode": mode_name, "hud": hk, "overlapPct": round(a / heart_area * 100, 1)})

            # Neighboring buildable cell centers vs Heart visual bbox (check if Heart blocks tapping neighbor cells)
            heart_neighbor_tap_overlap = []
            for ncell in [(4, 3), (5, 3), (4, 1), (5, 1)]:
                nx, ny = project_world(model, w, h, (ncell[0], 0.0, ncell[1]))
                inside = (heart_box[0] <= nx <= heart_box[2]) and (heart_box[1] <= ny <= heart_box[3])
                heart_neighbor_tap_overlap.append({"cell": list(ncell), "center": [round(nx, 1), round(ny, 1)], "coveredByHeartSprite": inside})

            # Rift Warden (+HP bar + 2 status icons = 2.42u) & Shade (+HP + 2 status = 1.78u) along path
            boss_hud_overlaps = []
            shade_hud_overlaps = []
            for step in range(29):
                d = step * 0.5
                gx, gz = path_pos(d)
                ex, ey = project_world(model, w, h, (gx, 0.0, gz))
                bbox_w = (ex - 0.78 * eff_u, ey - 2.42 * eff_u, ex + 0.78 * eff_u, ey + 0.15 * px_u)
                bbox_s = (ex - 0.52 * eff_u, ey - 1.78 * eff_u, ex + 0.52 * eff_u, ey + 0.12 * px_u)
                for hk, hb in hud_comb.items():
                    if rect_intersect_area(bbox_w, hb) > 0:
                        boss_hud_overlaps.append({"dist": d, "hud": hk, "topY": round(bbox_w[1], 1)})
                    if rect_intersect_area(bbox_s, hb) > 0:
                        shade_hud_overlaps.append({"dist": d, "hud": hk, "topY": round(bbox_s[1], 1)})

            # Front-row L3 tower (placed in row z-1 south of path row z) overhang analysis
            # Shade HP bar sits at ~1.35*eff_u above row z ground; Warden HP bar at ~1.95*eff_u.
            l3_overhang_past_path_ground = l3_max_px - dy_z
            l3_vs_shade_hp = l3_max_px - (dy_z + 1.19 * eff_u)
            l3_vs_warden_hp = l3_max_px - (dy_z + 1.83 * eff_u)

            overlap_audit[model_name][vname] = {
                "l3TopHudHitCount": len(l3_top_hud),
                "l3TopHudHits": l3_top_hud,
                "l3BossHudHitCount": len(l3_boss_hud),
                "l3BossHudHits": l3_boss_hud,
                "l3BotPlacementHitCount": len(l3_bot_panel),
                "l3BotPlacementCells": [x["cell"] for x in l3_bot_panel],
                "l3RiftSealHitCount": len(l3_rift_seal),
                "l3OobCount": len(l3_oob),
                "heartBbox": [round(v, 1) for v in heart_box],
                "heartHudOverlaps": heart_hud_overlaps,
                "heartNeighborCellCenters": heart_neighbor_tap_overlap,
                "bossAndBadgesHudHitCount": len(boss_hud_overlaps),
                "shadeAndBadgesHudHitCount": len(shade_hud_overlaps),
                "frontRowL3Occlusion": {
                    "dyZpx": round(dy_z, 1),
                    "l3MaxHeightPx": round(l3_max_px, 1),
                    "overhangPastBackRowGroundPx": round(l3_overhang_past_path_ground, 1),
                    "deltaVsBackRowShadeHpBarPx": round(l3_vs_shade_hp, 1),
                    "deltaVsBackRowWardenHpBarPx": round(l3_vs_warden_hp, 1),
                    "note": "Positive deltaVsBackRowShadeHpBarPx means tall L3 spire tip reaches Shade HP bar height in row z+1; mitigated by SpiritOccluded stencil-64 and HP/status render ordering verified in AR2B-03.",
                },
            }

    return cam_comparison, overlap_audit


# ---------------------------------------------------------------------------
# Compositing Helpers
# ---------------------------------------------------------------------------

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


def build_vertical_gradient(w: int, h: int, stops):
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


def place_master_with_similarity_fit(master_img: Image.Image, out_w: int, out_h: int,
                                     sf: float, x0: float, y0: float, variant_key: str):
    """
    Place master_img using the exact least-squares similarity fit (sf, x0, y0) to the
    orthographic camera model and blend outer margins seamlessly into a smooth atmospheric
    gradient matching the variant palette.
    """
    mw, mh = master_img.size
    tw = int(round(mw * sf))
    th = int(round(mh * sf))
    ix0 = int(round(x0))
    iy0 = int(round(y0))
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

    # Feathered alpha mask on edges that fall inside the output frame
    mask = Image.new("L", (tw, th), 255)
    md = ImageDraw.Draw(mask)
    fx = 68 if ix0 > 0 or (ix0 + tw) < out_w else 0
    ft = 32 if iy0 > 0 else 0
    fb = 32 if (iy0 + th) < out_h else 0
    if ix0 > 0:
        for i in range(min(fx, tw // 4)):
            a = int(255 * ((i + 1) / (fx + 1)) ** 1.3)
            md.line([(i, 0), (i, th)], fill=a)
    if (ix0 + tw) < out_w:
        for i in range(min(fx, tw // 4)):
            a = int(255 * ((i + 1) / (fx + 1)) ** 1.3)
            md.line([(tw - 1 - i, 0), (tw - 1 - i, th)], fill=a)
    if ft > 0:
        for i in range(ft):
            a = int(255 * ((i + 1) / (ft + 1)) ** 1.2)
            for x in range(tw):
                mask.putpixel((x, i), min(mask.getpixel((x, i)), a))
    if fb > 0:
        for i in range(fb):
            a = int(255 * ((i + 1) / (fb + 1)) ** 1.2)
            for x in range(tw):
                mask.putpixel((x, th - 1 - i), min(mask.getpixel((x, th - 1 - i)), a))

    # Paste safely even if ix0/iy0 is slightly negative or extends past out_w/out_h
    src_x0 = max(0, -ix0)
    src_y0 = max(0, -iy0)
    src_x1 = min(tw, out_w - ix0)
    src_y1 = min(th, out_h - iy0)
    dst_x0 = max(0, ix0)
    dst_y0 = max(0, iy0)
    canvas.paste(resized.crop((src_x0, src_y0, src_x1, src_y1)),
                 (dst_x0, dst_y0),
                 mask.crop((src_x0, src_y0, src_x1, src_y1)))
    return canvas


def extract_hud_overlay(baseline_png_path: str, boxes):
    """Extract real production Unity HUD panels by flood-filling solid #1B2E3B background."""
    src = Image.open(baseline_png_path).convert("RGBA")
    w, h = src.size
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    bg_r, bg_g, bg_b = 27, 46, 59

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
    px = int(round(anchor_x - pivot[0] * nw))
    py = int(round(anchor_y - (1.0 - pivot[1]) * nh))
    canvas.alpha_composite(scaled, (px, py))
    return (px, py, px + nw, py + nh)


def draw_ground_shadow(canvas: Image.Image, cx: float, cy: float, rx: float, ry: float, alpha: int = 92):
    shadow = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(shadow)
    d.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(16, 24, 34, alpha))
    shadow = shadow.filter(ImageFilter.GaussianBlur(radius=3.5))
    canvas.alpha_composite(shadow)


def draw_tower(canvas: Image.Image, family: str, level: int, cx: float, cy: float,
               cam_px_u: float, eff_px_u: float, flip_spirit: bool = False, alpha_mul: float = 1.0):
    draw_ground_shadow(canvas, cx, cy + 2, 0.44 * cam_px_u, 0.22 * cam_px_u, alpha=int(98 * alpha_mul))
    plinth = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    pd = ImageDraw.Draw(plinth)
    rw, rh = 0.40 * cam_px_u, 0.19 * cam_px_u
    pts = [
        (cx - rw * 0.72, cy - rh), (cx + rw * 0.72, cy - rh),
        (cx + rw, cy - rh * 0.25), (cx + rw, cy + rh * 0.40),
        (cx + rw * 0.72, cy + rh), (cx - rw * 0.72, cy + rh),
        (cx - rw, cy + rh * 0.40), (cx - rw, cy - rh * 0.25),
    ]
    pd.polygon(pts, fill=(44, 54, 66, int(220 * alpha_mul)), outline=(22, 28, 38, int(235 * alpha_mul)))
    canvas.alpha_composite(plinth)

    u = eff_px_u
    base_y = cy - 0.04 * cam_px_u
    boxes = [(cx - rw, cy - rh, cx + rw, cy + rh)]

    if family == "flame":
        sh_h = {1: 0.96, 2: 1.06, 3: 1.16}[level]
        fx_h = {1: 0.62, 2: 0.71, 3: 0.78}[level]
        boxes.append(paste_sprite(canvas, load_sprite(f"Flame{level}Shrine"), cx, base_y, sh_h * u, (0.5, 0.03), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Flame{level}Fox"), cx, base_y - sh_h * 0.87 * u, fx_h * u, (0.68, 0.03),
                                  flip_x=flip_spirit, alpha_mul=alpha_mul))
    elif family == "tide":
        cfg = {
            1: (1.24, -0.14, 0.40, -0.15, 0.84, 0.94, 0.26, 0.02),
            2: (1.44, -0.14, 0.46, -0.14, 0.85, 1.06, 0.29, 0.02),
            3: (1.76, -0.16, 0.48, -0.21, 0.86, 1.18, 0.31, 0.02),
        }[level]
        sh_h, sh_x, b_h, bx, by, sp_h, sx, sy = cfg
        boxes.append(paste_sprite(canvas, load_sprite(f"Tide{level}Shrine"), cx + sh_x * u, base_y, sh_h * u, (0.5, 0.03), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Tide{level}Bell"), cx + bx * u, base_y - by * u, b_h * u, (0.5, 0.90), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Tide{level}Spirit"), cx + sx * u, base_y - sy * u, sp_h * u, (0.5, 0.05),
                                  flip_x=flip_spirit, alpha_mul=alpha_mul))
    elif family == "gale":
        cfg = {
            1: (1.22, -0.14, 0.48, -0.15, 0.74, 0.94, 0.26, 0.02),
            2: (1.44, -0.15, 0.50, -0.16, 0.72, 1.08, 0.30, 0.02),
            3: (1.78, -0.17, 0.62, -0.18, 0.70, 1.20, 0.31, 0.02),
        }[level]
        sh_h, sh_x, t_h, tx, ty, sp_h, sx, sy = cfg
        boxes.append(paste_sprite(canvas, load_sprite(f"Gale{level}Shrine"), cx + sh_x * u, base_y, sh_h * u, (0.5, 0.03), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Gale{level}Talisman"), cx + tx * u, base_y - ty * u, t_h * u, (0.5, 0.50), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Gale{level}Spirit"), cx + sx * u, base_y - sy * u, sp_h * u, (0.5, 0.05),
                                  flip_x=flip_spirit, alpha_mul=alpha_mul))
    elif family == "stone":
        cfg = {
            1: (0.96, -0.14, 0.46, -0.14, 0.94, 0.94, 0.28, 0.02),
            2: (1.24, -0.15, 0.54, -0.15, 0.98, 1.08, 0.30, 0.02),
            3: (1.62, -0.17, 0.68, -0.16, 1.14, 1.20, 0.32, 0.02),
        }[level]
        sh_h, sh_x, s_h, sx0, sy0, sp_h, sx, sy = cfg
        boxes.append(paste_sprite(canvas, load_sprite(f"Stone{level}Shrine"), cx + sh_x * u, base_y, sh_h * u, (0.5, 0.03), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Stone{level}Seal"), cx + sx0 * u, base_y - sy0 * u, s_h * u, (0.5, 0.50), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Stone{level}Spirit"), cx + sx * u, base_y - sy * u, sp_h * u, (0.5, 0.05),
                                  flip_x=flip_spirit, alpha_mul=alpha_mul))
    elif family == "steam":
        cfg = {
            1: (0.76, -0.16, 0.72, -0.16, 0.54, 0.96, 0.28, 0.02),
            2: (1.02, -0.16, 0.70, -0.16, 0.78, 1.08, 0.31, 0.02),
            3: (1.38, -0.18, 0.86, -0.23, 0.95, 1.22, 0.33, 0.02),
        }[level]
        sh_h, sh_x, p_h, px0, py0, sp_h, sx, sy = cfg
        boxes.append(paste_sprite(canvas, load_sprite(f"Steam{level}Shrine"), cx + sh_x * u, base_y, sh_h * u, (0.5, 0.03), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Steam{level}Plume"), cx + px0 * u, base_y - py0 * u, p_h * u, (0.5, 0.08), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Steam{level}Spirit"), cx + sx * u, base_y - sy * u, sp_h * u, (0.5, 0.05),
                                  flip_x=flip_spirit, alpha_mul=alpha_mul))
    elif family == "storm":
        cfg = {
            1: (0.64, 0.0, 0.80, -0.08, 0.88, 0.96, 0.04, 0.40),
            2: (0.64, 0.0, 0.88, 0.0, 1.02, 1.18, 0.02, 0.42),
            3: (0.78, 0.0, 1.04, 0.0, 1.22, 1.40, 0.03, 0.54),
        }[level]
        b_h, bx, c_h, cx0, cy0, cp_h, cpx, cpy = cfg
        boxes.append(paste_sprite(canvas, load_sprite(f"Storm{level}Base"), cx + bx * u, base_y, b_h * u, (0.5, 0.03), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Storm{level}Crest"), cx + cx0 * u, base_y - cy0 * u, c_h * u, (0.5, 0.50), alpha_mul=alpha_mul))
        boxes.append(paste_sprite(canvas, load_sprite(f"Storm{level}Carp"), cx + cpx * u, base_y - cpy * u, cp_h * u, (0.5, 0.14),
                                  flip_x=flip_spirit, alpha_mul=alpha_mul))

    return (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))


def draw_enemy(canvas: Image.Image, kind: str, stride: int, cx: float, cy: float,
               cam_px_u: float, eff_px_u: float, hp_ratio: float, statuses=None, flip_x: bool = False):
    is_boss = (kind == "warden")
    h_u = 1.83 if is_boss else 1.19
    draw_ground_shadow(canvas, cx, cy + 3, (0.55 if is_boss else 0.34) * cam_px_u,
                       (0.24 if is_boss else 0.15) * cam_px_u, alpha=110)
    sp = load_sprite(("Warden" if is_boss else "Shade") + f"Stride{stride}")
    sbox = paste_sprite(canvas, sp, cx, cy - 0.05 * cam_px_u, h_u * eff_px_u, (0.5, 0.03), flip_x=flip_x)

    bar_y = cy - (h_u + 0.16) * eff_px_u
    bar_w = (0.95 if is_boss else 0.72) * eff_px_u
    bar_h = max(5, int(round(0.11 * eff_px_u)))
    d = ImageDraw.Draw(canvas)
    bx0, by0 = cx - bar_w / 2, bar_y
    d.rectangle((bx0 - 1, by0 - 1, bx0 + bar_w + 1, by0 + bar_h + 1), fill=(20, 12, 16, 235))
    fill_color = (232, 110, 96, 255) if is_boss else (66, 224, 92, 255)
    d.rectangle((bx0, by0, bx0 + bar_w * max(0.05, hp_ratio), by0 + bar_h), fill=fill_color)

    top_y = by0 - 1
    if statuses:
        badge_colors = {
            "burn": ((215, 76, 52), (255, 206, 118)),
            "wet": ((48, 152, 198), (186, 242, 255)),
            "gust": ((76, 178, 146), (222, 255, 235)),
            "crack": ((166, 134, 94), (255, 224, 156)),
        }
        r = max(7, int(round(0.13 * eff_px_u)))
        total_w = len(statuses) * (2 * r + 4) - 4
        sx = cx - total_w / 2 + r
        sy = by0 - r - 4
        top_y = sy - r
        for st in statuses[:2]:
            bgc, fgc = badge_colors[st]
            d.ellipse((sx - r, sy - r, sx + r, sy + r), fill=(24, 28, 38, 235), outline=(231, 194, 121, 230), width=2)
            d.ellipse((sx - r + 3, sy - r + 3, sx + r - 3, sy + r - 3), fill=bgc + (245,))
            d.ellipse((sx - r // 3, sy - r // 3, sx + r // 3, sy + r // 3), fill=fgc + (255,))
            sx += 2 * r + 4

    return (min(sbox[0], bx0 - 1), min(sbox[1], top_y), max(sbox[2], bx0 + bar_w + 1), sbox[3])


def draw_combat_vfx(canvas: Image.Image, events):
    vfx = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(vfx)
    for ev in events:
        kind = ev[0]
        if kind == "flame_orb":
            _, p0, p1 = ev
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
    canvas.alpha_composite(vfx.filter(ImageFilter.GaussianBlur(radius=3)))
    canvas.alpha_composite(vfx)


def draw_build_overlay(canvas: Image.Image, grid_to_px, occupied, selected_cell, radius_cells=3.0):
    ov = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    for (x, z) in BUILDABLE_CELLS:
        if (x, z) in occupied or (x, z) == selected_cell:
            continue
        p0 = grid_to_px(x - 0.09, z)
        p1 = grid_to_px(x + 0.09, z)
        d.line([p0, p1], fill=(214, 236, 220, 140), width=3)

    sx, sz = selected_cell
    ring_pts = [grid_to_px(sx + radius_cells * math.cos(2 * math.pi * k / 64.0),
                           sz + radius_cells * math.sin(2 * math.pi * k / 64.0)) for k in range(65)]
    d.polygon(ring_pts, fill=(116, 224, 228, 30))
    d.line(ring_pts, fill=(142, 240, 242, 210), width=3)

    for cx_s in (-1, 1):
        for cz_s in (-1, 1):
            c = grid_to_px(sx + cx_s * 0.47, sz + cz_s * 0.47)
            a = grid_to_px(sx + cx_s * 0.24, sz + cz_s * 0.47)
            b = grid_to_px(sx + cx_s * 0.47, sz + cz_s * 0.24)
            d.line([a, c, b], fill=(255, 214, 134, 245), width=3)
    canvas.alpha_composite(ov)


def add_concept_tag(canvas: Image.Image, text: str, top_center: bool = False):
    w, h = canvas.size
    font = load_font(max(13, int(round(h * 0.0185))), bold=True)
    d = ImageDraw.Draw(canvas)
    tb = d.textbbox((0, 0), text, font=font)
    tw, th = tb[2] - tb[0], tb[3] - tb[1]
    pad_x, pad_y = 12, 5
    if top_center:
        x0 = (w - (tw + pad_x * 2)) // 2
        y0 = int(round(h * 0.132))
    else:
        x0, y0 = 14, h - th - pad_y * 2 - 12
    ov = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    od.rounded_rectangle((x0, y0, x0 + tw + pad_x * 2, y0 + th + pad_y * 2),
                         radius=7, fill=(16, 20, 32, 205), outline=(231, 194, 121, 185), width=1)
    od.text((x0 + pad_x, y0 + pad_y - 1), text, font=font, fill=(245, 233, 209, 240))
    canvas.alpha_composite(ov)


def compose_variant(model_name: str, master_path: str, out_w: int, out_h: int,
                    mode: str, hud_overlay: Image.Image, out_path: str):
    model = CAMERA_MODELS[model_name]
    vkey = model["key"]
    ortho = effective_ortho(model, out_w, out_h)
    cam_px_u = out_h / (2.0 * ortho)
    eff_px_u = cam_px_u * model["unitScale"]

    # Compute exact orthographic waypoints & similarity alignment of AI master
    cam_wps = [project_world(model, out_w, out_h, p) for p in WAYPOINTS_3D]
    master_wps = MASTER_WAYPOINTS[vkey]
    sf, x0, y0 = fit_similarity_to_camera(master_wps, cam_wps)

    fitted_wps = [(x0 + sf * m[0], y0 + sf * m[1]) for m in master_wps]
    wp_errs = [math.hypot(f[0] - c[0], f[1] - c[1]) for f, c in zip(fitted_wps, cam_wps)]
    rms_err = math.sqrt(sum(e * e for e in wp_errs) / len(wp_errs))

    master = Image.open(master_path).convert("RGBA")
    canvas = place_master_with_similarity_fit(master, out_w, out_h, sf, x0, y0, vkey)

    # Painted surface affine map so composited sprites sit squarely on the painted road/courtyard
    cu, cv = fit_affine_from_waypoints(fitted_wps)

    def grid_to_px(gx: float, gz: float):
        return (cu[0] * gx + cu[1] * gz + cu[2], cv[0] * gx + cv[1] * gz + cv[2])

    p00, p10, p01 = grid_to_px(0, 0), grid_to_px(1, 0), grid_to_px(0, 1)
    painted_step_x = math.hypot(p10[0] - p00[0], p10[1] - p00[1])
    painted_step_z = math.hypot(p01[0] - p00[0], p01[1] - p00[1])

    hud_boxes = get_hud_boxes(out_w, out_h, mode)
    rendered_entities = []

    if mode == "prep":
        towers = [
            ("flame", 2, (-3, -1)),
            ("tide", 1, (-1, -1)),
            ("gale", 1, (1, 1)),
            ("storm", 1, (3, 1)),
        ]
        selected_cell = (-1, 1)
        draw_build_overlay(canvas, grid_to_px, {c for _, _, c in towers}, selected_cell, radius_cells=3.0)
        draw_items = []
        for fam, lvl, (gx, gz) in towers:
            cx, cy = grid_to_px(gx, gz)
            draw_items.append((cy, fam, lvl, (gx, gz), cx, cy, 1.0))
        pcx, pcy = grid_to_px(*selected_cell)
        draw_items.append((pcy, "steam", 1, selected_cell, pcx, pcy, 0.72))
        draw_items.sort(key=lambda item: item[0])
        for _, fam, lvl, cell, cx, cy, a in draw_items:
            bbox = draw_tower(canvas, fam, lvl, cx, cy, cam_px_u, eff_px_u, alpha_mul=a)
            hud_hits = [hk for hk, hb in hud_boxes.items() if rect_intersect_area(bbox, hb) > 0]
            rendered_entities.append({"kind": f"{fam}L{lvl}", "cell": list(cell),
                                      "bbox": [round(v, 1) for v in bbox], "hudHits": hud_hits})
    else:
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
            draw_items.append((cy, "tower", fam, lvl, (gx, gz), cx, cy))
        enemy_centers = []
        for kind, st, dist, hp, sts in enemies:
            gx, gz = path_pos(dist)
            cx, cy = grid_to_px(gx, gz)
            enemy_centers.append((kind, cx, cy))
            draw_items.append((cy, "enemy", kind, st, dist, cx, cy, hp, sts))
        draw_items.sort(key=lambda item: item[0])

        e_steam = enemy_centers[2]
        draw_combat_vfx(canvas, [("steam_ring", (e_steam[1], e_steam[2] - 6), 0.75 * cam_px_u, 0.38 * cam_px_u)])

        for item in draw_items:
            if item[1] == "tower":
                _, _, fam, lvl, cell, cx, cy = item
                bbox = draw_tower(canvas, fam, lvl, cx, cy, cam_px_u, eff_px_u)
                hud_hits = [hk for hk, hb in hud_boxes.items() if rect_intersect_area(bbox, hb) > 0]
                rendered_entities.append({"kind": f"{fam}L{lvl}", "cell": list(cell),
                                          "bbox": [round(v, 1) for v in bbox], "hudHits": hud_hits})
            else:
                _, _, kind, st, dist, cx, cy, hp, sts = item
                bbox = draw_enemy(canvas, kind, st, cx, cy, cam_px_u, eff_px_u, hp, sts)
                hud_hits = [hk for hk, hb in hud_boxes.items() if rect_intersect_area(bbox, hb) > 0]
                rendered_entities.append({"kind": kind, "dist": dist,
                                          "bbox": [round(v, 1) for v in bbox], "hudHits": hud_hits})

        f_pos = tower_centers["flame"]
        t_pos = tower_centers["tide"]
        s_pos = tower_centers["storm"]
        w_pos, e1_pos, e3_pos, e4_pos = enemy_centers[0], enemy_centers[1], enemy_centers[3], enemy_centers[4]
        draw_combat_vfx(canvas, [
            ("flame_orb", (f_pos[0] + 14, f_pos[1] - 1.2 * eff_px_u), (w_pos[1], w_pos[2] - 0.65 * eff_px_u)),
            ("tide_drop", (t_pos[0] + 10, t_pos[1] - 0.85 * eff_px_u), (e1_pos[1], e1_pos[2] - 0.45 * eff_px_u)),
            ("storm_chain", [
                (s_pos[0] + 8, s_pos[1] - 1.15 * eff_px_u),
                (e4_pos[1], e4_pos[2] - 0.45 * eff_px_u),
                (e3_pos[1], e3_pos[2] - 0.45 * eff_px_u),
            ]),
        ])

    canvas.alpha_composite(hud_overlay)
    label = (f"CONCEPT {vkey} MOCKUP · {out_w}x{out_h} · cam {cam_px_u:.1f} px/u (x{model['unitScale']:.2f}={eff_px_u:.1f}) · "
             f"RMS fit {rms_err:.1f}px · NOT GameView")
    add_concept_tag(canvas, label, top_center=(mode == "prep"))
    canvas.convert("RGB").save(out_path, optimize=True)

    meta = {
        "file": os.path.relpath(out_path, REPO_ROOT),
        "variant": vkey,
        "viewport": f"{out_w}x{out_h}",
        "mode": mode,
        "cameraPxPerUnit": round(cam_px_u, 2),
        "unitScale": model["unitScale"],
        "effectiveSpritePxPerUnit": round(eff_px_u, 2),
        "masterSimilarityFit": {"scale": round(sf, 4), "x0": round(x0, 1), "y0": round(y0, 1)},
        "waypointProjectionErrorsPx": [round(e, 1) for e in wp_errs],
        "rmsWaypointErrorPx": round(rms_err, 1),
        "maxWaypointErrorPx": round(max(wp_errs), 1),
        "paintedAffineStepXpx": round(painted_step_x, 1),
        "paintedAffineStepZpx": round(painted_step_z, 1),
        "renderedEntityHudHitCount": sum(len(e["hudHits"]) for e in rendered_entities),
        "renderedEntities": rendered_entities,
    }
    print(f"Wrote {out_path} ({out_w}x{out_h}, cam={cam_px_u:.1f} eff={eff_px_u:.1f} px/u, RMS={rms_err:.1f}px, hudHits={meta['renderedEntityHudHitCount']})")
    return canvas, grid_to_px, meta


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

    d.rectangle((0, 0, out_w, header_h), fill=(22, 28, 42, 255))
    d.line([(0, header_h - 2), (out_w, header_h - 2)], fill=(231, 194, 121, 255), width=3)
    d.text((28, 14), "HEART OF THE SEAL (СЕРДЦЕ ПЕЧАТИ) — ENDPOINT CONCEPT SHEET", font=f_title, fill=(245, 233, 209, 255))
    d.text((28, 50), "Protected sanctuary objective at (5, 2) · Distinct from towers & spawn gate · Leak cue = visual feedback on existing HP loss (no new mechanics)",
           font=f_sub, fill=(203, 191, 175, 255))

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

    d.rectangle((0, out_h - 44, out_w, out_h), fill=(22, 28, 42, 255))
    d.text((24, out_h - 32), "CONCEPT ART MOCKUP (AI-generated visual exploration, Style B) — endpoint coordinates (5,2), leak damage & HP rules unchanged; awaits owner approval.",
           font=f_note, fill=(215, 205, 190, 255))

    out_path = os.path.join(CONCEPT_DIR, "heart-of-the-seal-states.png")
    canvas.convert("RGB").save(out_path, optimize=True)
    print(f"Wrote {out_path} ({out_w}x{out_h})")


def build_comparison_sheet(base_img_path, comp_a_path, comp_b_path):
    imgs = [
        ("BASELINE (Real Unity GameView, Mobile_RPAsset, 1600x720) — ortho=8.50, cam 42.4 px/u, grid 37.4% W, Heart 25px",
         Image.open(base_img_path)),
        ("CONCEPT A (Mockup, Recommended) — Wide 3/4 Diorama, ortho=5.45, cam 66.1 px/u (x1.05=69.4), 0% Heart/Boss HUD overlap",
         Image.open(comp_a_path)),
        ("CONCEPT B (Mockup) — Tactical 2.5D Isometric Bastion, ortho=6.40, cam 56.2 px/u (x1.05=59.1), 0% Heart/Boss HUD overlap",
         Image.open(comp_b_path)),
    ]
    tw, th = 1280, 576
    bar_h = 38
    pad = 16
    out_w = tw + pad * 2
    out_h = 3 * (th + bar_h + pad) + pad + 56
    sheet = Image.new("RGB", (out_w, out_h), (16, 20, 32))
    d = ImageDraw.Draw(sheet)
    f_hdr = load_font(22, bold=True)
    f_lbl = load_font(15, bold=True)

    d.text((pad, 16), "VEILWARD ART.REWORK.2a (#129) — BASELINE vs CONCEPT A vs CONCEPT B (20:9 Android 1600x720)", font=f_hdr, fill=(245, 233, 209))
    y = 56
    for title, im in imgs:
        d.rectangle((pad, y, pad + tw, y + bar_h), fill=(30, 40, 56))
        d.text((pad + 12, y + 10), title, font=f_lbl, fill=(231, 194, 121))
        y += bar_h
        sheet.paste(im.resize((tw, th), Image.Resampling.LANCZOS), (pad, y))
        y += th + pad

    out_path = os.path.join(CONCEPT_DIR, "concept-sheet-comparison.png")
    sheet.save(out_path, optimize=True)
    print(f"Wrote {out_path} ({out_w}x{out_h})")


def build_native_crops(base_boss_path, comp_a_combat_path, comp_b_combat_path, grid_a, grid_b):
    b_im = Image.open(base_boss_path).convert("RGB")
    a_im = Image.open(comp_a_combat_path).convert("RGB")
    c_im = Image.open(comp_b_combat_path).convert("RGB")

    def crop_centered(im, cx, cy, cw, ch):
        w, h = im.size
        x0 = max(0, min(w - cw, int(round(cx - cw / 2))))
        y0 = max(0, min(h - ch, int(round(cy - ch / 2))))
        return im.crop((x0, y0, x0 + cw, y0 + ch))

    def make_strip(out_path, header, panels):
        pad, hdr_h, lbl_h = 16, 48, 34
        pw, ph = panels[0][1].size
        out_w = pad + len(panels) * (pw + pad)
        out_h = hdr_h + lbl_h + ph + pad * 2
        strip = Image.new("RGB", (out_w, out_h), (16, 20, 32))
        d = ImageDraw.Draw(strip)
        f_h = load_font(19, bold=True)
        f_l = load_font(13, bold=True)
        d.text((pad, 13), header, font=f_h, fill=(245, 233, 209))
        x = pad
        for title, im in panels:
            d.rectangle((x, hdr_h, x + pw, hdr_h + lbl_h), fill=(30, 40, 56))
            d.text((x + 10, hdr_h + 9), title, font=f_l, fill=(231, 194, 121))
            strip.paste(im, (x, hdr_h + lbl_h))
            d.rectangle((x, hdr_h, x + pw - 1, hdr_h + lbl_h + ph - 1), outline=(120, 110, 95), width=1)
            x += pw + pad
        strip.save(out_path, optimize=True)
        print(f"Wrote {out_path} ({out_w}x{out_h}, 1:1 native pixels)")

    cw, ch = 500, 360
    a_mid = grid_a(-1.2, -1.0)
    b_mid = grid_b(-1.0, -0.8)
    make_strip(
        os.path.join(CROP_DIR, "crop-1to1-towers-and-enemies.png"),
        "1:1 NATIVE PIXEL READABILITY (100% scale from 1600x720, zero zoom) — Towers, Shades & Rift Warden",
        [
            ("BASELINE (Unity GameView, cam 42.4 px/u)", crop_centered(b_im, 795, 315, cw, ch)),
            ("CONCEPT A (Mockup, cam 66.1 x1.05 = 69.4 px/u)", crop_centered(a_im, a_mid[0], a_mid[1] - 25, cw, ch)),
            ("CONCEPT B (Mockup, cam 56.2 x1.05 = 59.1 px/u)", crop_centered(c_im, b_mid[0], b_mid[1] - 20, cw, ch)),
        ],
    )

    hw, hh = 420, 320
    a_h = grid_a(5.0, 2.0)
    b_h = grid_b(5.0, 2.0)
    make_strip(
        os.path.join(CROP_DIR, "crop-1to1-endpoints-heart.png"),
        "1:1 NATIVE PIXEL READABILITY (100% scale from 1600x720, zero zoom) — Endpoint: Heart of the Seal",
        [
            ("BASELINE ('pot' SealHeart, 25px tall)", crop_centered(b_im, 710, 495, hw, hh)),
            ("CONCEPT A (Crystal Shrine, cam 66.1 px/u)", crop_centered(a_im, a_h[0] - 10, a_h[1] - 35, hw, hh)),
            ("CONCEPT B (Astrolabe Altar, cam 56.2 px/u)", crop_centered(c_im, b_h[0] - 10, b_h[1] - 10, hw, hh)),
        ],
    )


def main():
    cam_comparison, overlap_audit = build_camera_and_overlap_audits()

    # Extract real production Unity HUD overlays from captured baseline screenshots
    hud_720_prep = extract_hud_overlay(
        os.path.join(BASE_DIR, "01-baseline-1600x720-prep-6families.png"),
        [(0, 0, 815, 92), (1180, 0, 1600, 118), (130, 560, 1470, 720)],
    )
    hud_900_prep = extract_hud_overlay(
        os.path.join(BASE_DIR, "07-baseline-1600x900-prep-6families.png"),
        [(0, 0, 960, 118), (1120, 0, 1600, 145), (20, 714, 1580, 895)],
    )
    hud_720_combat = extract_hud_overlay(
        os.path.join(BASE_DIR, "03-baseline-1600x720-boss-dense.png"),
        [(0, 0, 815, 92), (0, 92, 520, 205), (1440, 0, 1600, 120), (1380, 550, 1600, 720)],
    )
    hud_900_combat = extract_hud_overlay(
        os.path.join(BASE_DIR, "04-baseline-1600x900-boss-dense.png"),
        [(0, 0, 960, 116), (0, 116, 595, 250), (1420, 0, 1600, 145), (1340, 690, 1600, 900)],
    )

    master_a = os.path.join(REF_DIR, "concept_a_environment_master.jpg")
    master_b = os.path.join(REF_DIR, "concept_b_environment_master.jpg")

    mockup_reports = []
    # Concept A: 1600x720 (Prep + Combat) & 1600x900 (Prep + Combat)
    _, _, m = compose_variant("Concept A (Wide 3/4 Diorama)", master_a, 1600, 720, "prep", hud_720_prep,
                              os.path.join(CONCEPT_DIR, "concept-a-1600x720-prep.png"))
    mockup_reports.append(m)
    _, grid_a_720, m = compose_variant("Concept A (Wide 3/4 Diorama)", master_a, 1600, 720, "combat", hud_720_combat,
                                       os.path.join(CONCEPT_DIR, "concept-a-1600x720-combat.png"))
    mockup_reports.append(m)
    _, _, m = compose_variant("Concept A (Wide 3/4 Diorama)", master_a, 1600, 900, "prep", hud_900_prep,
                              os.path.join(CONCEPT_DIR, "concept-a-1600x900-prep.png"))
    mockup_reports.append(m)
    _, _, m = compose_variant("Concept A (Wide 3/4 Diorama)", master_a, 1600, 900, "combat", hud_900_combat,
                              os.path.join(CONCEPT_DIR, "concept-a-1600x900-combat.png"))
    mockup_reports.append(m)

    # Concept B: 1600x720 (Prep + Combat) & 1600x900 (Prep + Combat)
    _, _, m = compose_variant("Concept B (Tactical 2.5D Iso)", master_b, 1600, 720, "prep", hud_720_prep,
                              os.path.join(CONCEPT_DIR, "concept-b-1600x720-prep.png"))
    mockup_reports.append(m)
    _, grid_b_720, m = compose_variant("Concept B (Tactical 2.5D Iso)", master_b, 1600, 720, "combat", hud_720_combat,
                                       os.path.join(CONCEPT_DIR, "concept-b-1600x720-combat.png"))
    mockup_reports.append(m)
    _, _, m = compose_variant("Concept B (Tactical 2.5D Iso)", master_b, 1600, 900, "prep", hud_900_prep,
                              os.path.join(CONCEPT_DIR, "concept-b-1600x900-prep.png"))
    mockup_reports.append(m)
    _, _, m = compose_variant("Concept B (Tactical 2.5D Iso)", master_b, 1600, 900, "combat", hud_900_combat,
                              os.path.join(CONCEPT_DIR, "concept-b-1600x900-combat.png"))
    mockup_reports.append(m)

    # Export authoritative camera-comparison.json and projection-and-overlap-audit.json
    with open(os.path.join(BASE_DIR, "camera-comparison.json"), "w", encoding="utf-8") as f:
        json.dump(cam_comparison, f, indent=2)
    with open(os.path.join(BASE_DIR, "projection-and-overlap-audit.json"), "w", encoding="utf-8") as f:
        json.dump({
            "cameraModelOverlapAudit": overlap_audit,
            "mockupProjectionAndRenderAudit": mockup_reports,
        }, f, indent=2)
    print("Wrote camera-comparison.json and projection-and-overlap-audit.json")

    build_heart_sheet()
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
