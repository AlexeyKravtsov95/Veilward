#!/usr/bin/env python3
"""Convert the Observatory Armillary Heart master art into clean 1024x1024 Back, Crown, and Front RGBA Unity sprites."""
from collections import deque
from pathlib import Path
from PIL import Image

HERE = Path(__file__).resolve().parent
MASTER = HERE / "ObservatoryHeartArmillary_Master.jpg"
SPRITES_DIR = HERE.parents[1] / "Assets/_Game/Art/Sprites/Battlefield"
OUTPUT_BACK = SPRITES_DIR / "ObservatoryHeartArmillaryBack.png"
OUTPUT_CROWN = SPRITES_DIR / "ObservatoryHeartArmillaryCrown.png"
OUTPUT_FRONT = SPRITES_DIR / "ObservatoryHeartArmillaryFront.png"

# Exact hand-measured top and bottom dark-ink boundary control points of the unbroken front
# equatorial golden ring on the normalized 1024x1024 canvas across the crystal column (x in [492, 696]).
FRONT_TOP_CURVE = [
    (492, 388.0),
    (512, 392.5),
    (544, 397.5),
    (576, 399.5),
    (594, 400.0),
    (616, 399.0),
    (648, 395.0),
    (680, 389.0),
    (696, 384.5),
]

FRONT_BOT_CURVE = [
    (492, 434.0),
    (512, 438.0),
    (544, 442.5),
    (576, 444.5),
    (594, 444.5),
    (616, 444.0),
    (648, 441.5),
    (680, 435.5),
    (696, 431.5),
]

# Upper golden armillary crown bounds (strictly east of the steps/left finial and west of the right finial).
# Rendered with MAT_Battle_Torii (_DepthWrite=1, _StencilWriteMask=0) behind the crystal so sky clouds/mist
# never wash over the golden rings projecting above the island rim while approaching enemies stay unclipped.
CROWN_BOUNDS = (316, 100, 844, 386)


def interp_curve(curve: list[tuple[int, float]], x: float) -> float:
    if x <= curve[0][0]:
        return curve[0][1]
    if x >= curve[-1][0]:
        return curve[-1][1]
    for i in range(len(curve) - 1):
        x0, y0 = curve[i]
        x1, y1 = curve[i + 1]
        if x0 <= x <= x1:
            t = (x - x0) / (x1 - x0)
            return y0 + (y1 - y0) * t
    return curve[-1][1]


def extract_rgba(src_path: Path, target_size: int = 1024) -> tuple[Image.Image, Image.Image, Image.Image, dict]:
    im = Image.open(src_path).convert("RGB")
    w, h = im.size
    px = im.load()

    def is_bg(r: int, g: int, b: int) -> bool:
        return r >= 238 and g >= 238 and b >= 236 and max(r, g, b) - min(r, g, b) <= 14

    # 1. Flood-fill exterior background from corners AND all enclosed white openings inside the armillary rings.
    bg = [[False] * w for _ in range(h)]
    q = deque()
    for sx, sy in [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)]:
        if is_bg(*px[sx, sy]) and not bg[sy][sx]:
            bg[sy][sx] = True
            q.append((sx, sy))

    for y in range(int(h * 0.08), int(h * 0.56)):
        for x in range(int(w * 0.28), int(w * 0.84)):
            r, g, b = px[x, y]
            if r >= 244 and g >= 244 and b >= 242 and max(r, g, b) - min(r, g, b) <= 10 and not bg[y][x]:
                bg[y][x] = True
                q.append((x, y))

    while q:
        x, y = q.popleft()
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h and not bg[ny][nx]:
                if is_bg(*px[nx, ny]):
                    bg[ny][nx] = True
                    q.append((nx, ny))

    # 2. Compute soft anti-aliased alpha & defringe (un-premultiply white matte) along the 2px boundary.
    rgba = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out_px = rgba.load()

    dist = [[99] * w for _ in range(h)]
    b1 = []
    for y in range(h):
        for x in range(w):
            if bg[y][x]:
                dist[y][x] = 0
            else:
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1),
                               (x - 1, y - 1), (x + 1, y - 1), (x - 1, y + 1), (x + 1, y + 1)):
                    if 0 <= nx < w and 0 <= ny < h and bg[ny][nx]:
                        dist[y][x] = 1
                        b1.append((x, y))
                        break
    for x, y in b1:
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h and dist[ny][nx] == 99:
                dist[ny][nx] = 2

    for y in range(h):
        for x in range(w):
            if dist[y][x] == 0:
                out_px[x, y] = (0, 0, 0, 0)
                continue
            r, g, b = px[x, y]
            if dist[y][x] == 1:
                whiteness = min(r, g, b) / 255.0
                if whiteness > 0.72 and max(r, g, b) - min(r, g, b) < 28:
                    alpha_f = max(0.0, min(1.0, (0.97 - whiteness) / 0.35))
                    if alpha_f <= 0.04:
                        out_px[x, y] = (0, 0, 0, 0)
                        continue
                    ur = int(max(0, min(255, round((r - (1.0 - alpha_f) * 255.0) / alpha_f))))
                    ug = int(max(0, min(255, round((g - (1.0 - alpha_f) * 255.0) / alpha_f))))
                    ub = int(max(0, min(255, round((b - (1.0 - alpha_f) * 255.0) / alpha_f))))
                    out_px[x, y] = (ur, ug, ub, int(round(alpha_f * 255)))
                else:
                    out_px[x, y] = (r, g, b, 255)
            elif dist[y][x] == 2:
                whiteness = min(r, g, b) / 255.0
                if whiteness > 0.85 and max(r, g, b) - min(r, g, b) < 20:
                    alpha_f = max(0.0, min(1.0, (0.97 - whiteness) / 0.25))
                    if alpha_f <= 0.04:
                        out_px[x, y] = (0, 0, 0, 0)
                    else:
                        ur = int(max(0, min(255, round((r - (1.0 - alpha_f) * 255.0) / alpha_f))))
                        ug = int(max(0, min(255, round((g - (1.0 - alpha_f) * 255.0) / alpha_f))))
                        ub = int(max(0, min(255, round((b - (1.0 - alpha_f) * 255.0) / alpha_f))))
                        out_px[x, y] = (ur, ug, ub, int(round(alpha_f * 255)))
                else:
                    out_px[x, y] = (r, g, b, 255)
            else:
                out_px[x, y] = (r, g, b, 255)

    # 3. Crop to tight alpha bbox with clean square padding, then resize to 1024x1024.
    bbox = rgba.getchannel("A").getbbox()
    assert bbox is not None, "Empty alpha!"
    x0, y0, x1, y1 = bbox
    bw, bh = x1 - x0, y1 - y0
    side = max(bw, bh) + 24
    sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    sq.paste(rgba.crop(bbox), ((side - bw) // 2, (side - bh) // 2))
    back = sq.resize((target_size, target_size), Image.Resampling.LANCZOS)

    # 4. Detect the exact center of the recessed circular turquoise socket for Unity pivot.
    fpx = back.load()
    tx_sum = ty_sum = t_cnt = 0
    for y in range(int(target_size * 0.42), int(target_size * 0.62)):
        for x in range(int(target_size * 0.44), int(target_size * 0.72)):
            r, g, b, a = fpx[x, y]
            if a > 200 and g > r + 24 and b > r + 18 and g >= 90:
                tx_sum += x
                ty_sum += y
                t_cnt += 1
    assert t_cnt > 100, f"Could not detect turquoise socket (count={t_cnt})"
    cx = tx_sum / t_cnt
    cy = ty_sum / t_cnt
    pivot_u = cx / target_size
    pivot_v = 1.0 - (cy / target_size)

    # 5. Extract Crown (upper golden rings projecting above the island horizon, depth-writing via MAT_Battle_Torii
    #    so backdrop clouds/mist never wash over the rings).
    crown = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
    cpx = crown.load()
    cx0, cy0, cx1, cy1 = CROWN_BOUNDS
    crown_pixels = 0
    for y in range(cy0, cy1):
        for x in range(cx0, cx1):
            r, g, b, a = fpx[x, y]
            if a > 0:
                cpx[x, y] = (r, g, b, a)
                crown_pixels += 1

    # 6. Extract Front overlay (ONLY the unbroken front equatorial golden ring crossing in front of the
    #    live SealHeartView crystal). Back stays 100% intact for ASTC 6x6 / mipmap seam safety.
    front = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
    frpx = front.load()

    x_min, x_max = FRONT_TOP_CURVE[0][0], FRONT_TOP_CURVE[-1][0]
    front_pixels = 0
    for x in range(x_min, x_max + 1):
        yt = interp_curve(FRONT_TOP_CURVE, x)
        yb = interp_curve(FRONT_BOT_CURVE, x)
        if x < x_min + 12:
            hx = (x - x_min) / 12.0
        elif x > x_max - 12:
            hx = (x_max - x) / 12.0
        else:
            hx = 1.0
        for y in range(int(yt) - 2, int(yb) + 3):
            if not (0 <= y < target_size):
                continue
            r, g, b, a = fpx[x, y]
            if a == 0:
                continue
            if y < yt:
                vy = max(0.0, 1.0 - (yt - y))
            elif y > yb:
                vy = max(0.0, 1.0 - (y - yb))
            else:
                vy = 1.0
            w_front = max(0.0, min(1.0, hx * vy))
            if w_front <= 0.0:
                continue
            fa = int(round(a * w_front))
            if fa > 0:
                frpx[x, y] = (r, g, b, fa)
                front_pixels += 1

    full_bbox = back.getchannel("A").getbbox()
    info = {
        "src_size": (w, h),
        "raw_bbox": bbox,
        "final_size": back.size,
        "final_bbox": full_bbox,
        "socket_px": (round(cx, 1), round(cy, 1)),
        "socket_pixels": t_cnt,
        "crown_pixels": crown_pixels,
        "front_pixels": front_pixels,
        "unity_pivot": (round(pivot_u, 4), round(pivot_v, 4)),
    }
    return back, crown, front, info


def main():
    back, crown, front, info = extract_rgba(MASTER, 1024)
    OUTPUT_BACK.parent.mkdir(parents=True, exist_ok=True)
    back.save(OUTPUT_BACK, format="PNG", optimize=True)
    crown.save(OUTPUT_CROWN, format="PNG", optimize=True)
    front.save(OUTPUT_FRONT, format="PNG", optimize=True)
    print("Saved:", OUTPUT_BACK)
    print("Saved:", OUTPUT_CROWN)
    print("Saved:", OUTPUT_FRONT)
    for k, v in info.items():
        print(f"  {k}: {v}")


if __name__ == "__main__":
    main()
