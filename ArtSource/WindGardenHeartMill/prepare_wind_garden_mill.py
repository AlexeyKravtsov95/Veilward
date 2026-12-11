#!/usr/bin/env python3
"""Convert the Wind Garden Windmill Heart master art into clean 1024x896 Back and Crown RGBA Unity sprites."""
from collections import deque
from pathlib import Path
from PIL import Image

HERE = Path(__file__).resolve().parent
MASTER = HERE / "WindGardenHeartMill_Master.jpg"
SPRITES_DIR = HERE.parents[1] / "Assets/_Game/Art/Sprites/Battlefield"
OUTPUT_BACK = SPRITES_DIR / "WindGardenHeartMill.png"
OUTPUT_CROWN = SPRITES_DIR / "WindGardenHeartMillCrown.png"

TARGET_WIDTH = 1024
TARGET_HEIGHT = 896

# Verified interior pure-white background gaps on the 1024x1024 master canvas (keeping bright ivory
# highlights on the carp windsock and cream windmill sails untouched).
INTERIOR_BG_SEEDS = [
    (636, 560),  # gap between the two flagpole masts
    (520, 515),  # gap between windmill body, lower-right blade, stone arch roof, and tall mast
    (587, 566),  # small wedge under the lower-right blade tip above the stone arch roof
    (598, 577),  # small triangle between tall mast and stone arch roof
    (616, 285),  # thin gap between tall mast and crimson streamer binding
]

# Upper silhouette rendered slightly behind Back with MAT_Battle_Torii (_DepthWrite=1, _StencilWriteMask=0)
# so sky clouds/mist (Queue 3000) never wash over the windmill roof, upper blades, or crimson streamer.
# On the windmill tower side (x < 570, strictly west of the enemy approach lane) the island rim slopes
# slightly lower, so Crown extends down to y=445; on the right approach side (x >= 570) it stops at
# y=355 (strictly above the carp windsock and approaching Shades on (5,2)->(1,2)).
CROWN_SPLIT_X = 570
CROWN_MAX_Y_LEFT = 445
CROWN_MAX_Y_RIGHT = 355


def sample_bilinear(px, w: int, h: int, x: float, y: float) -> tuple[int, int, int, int]:
    x0 = int(x)
    y0 = int(y)
    fx = x - x0
    fy = y - y0
    if x0 < 0 or y0 < 0 or x0 + 1 >= w or y0 + 1 >= h:
        return (0, 0, 0, 0)
    c00 = px[x0, y0]
    c10 = px[x0 + 1, y0]
    c01 = px[x0, y0 + 1]
    c11 = px[x0 + 1, y0 + 1]
    out = []
    for k in range(4):
        v = (
            c00[k] * (1.0 - fx) * (1.0 - fy)
            + c10[k] * fx * (1.0 - fy)
            + c01[k] * (1.0 - fx) * fy
            + c11[k] * fx * fy
        )
        out.append(int(max(0, min(255, round(v)))))
    return tuple(out)


def align_right_stairs_to_road(img: Image.Image) -> Image.Image:
    """Gently align the right-hand sandstone staircase (x >= 572, below the flagpole masts) to match
    Wind Garden's +3 deg horizontal road slope and full flagstone curb width without touching the
    archway, windmill tower, or vertical flagpole masts."""
    w, h = img.size
    src = img.copy()
    spx = src.load()
    dst = img.copy()
    dpx = dst.load()

    # Exact top/bottom Y of the staircase at each column x in [572, 950] on the 1024x896 canvas.
    # For x in [642, 668] the lower flagpole mast meets the top stone curb around y=674..706, so keep
    # the pole pixels untouched above the target north curb line and lift only the staircase masonry.
    x_start = 572
    x_end = 945
    pole_x0, pole_x1 = 635, 675

    for x in range(x_start, min(x_end, w)):
        t = max(0.0, min(1.0, (x - x_start) / (915.0 - x_start)))
        # Smooth ramp from archway join so masonry joints and the north curb stay unbroken.
        blend = min(1.0, (x - x_start) / 64.0)

        # Source staircase vertical span (measured on normalized 1024x896 back sprite):
        # tapers from ~[702, 870] at x=620 to ~[734, 870] at x=900.
        src_top = 700.0 + 34.0 * t
        src_bot = 870.0

        # Target road-aligned span: gentle +3 deg upward-right slope matching Wind Garden's road
        # (top curb aligns cleanly with the road's north grey curb, bottom curb with the south grey curb).
        tgt_top = 700.0 * (1.0 - blend) + (680.0 - 22.0 * t) * blend
        tgt_bot = 870.0 * (1.0 - blend) + (869.0 - 21.0 * t) * blend

        y_lo = int(min(src_top, tgt_top)) - 8
        y_hi = int(max(src_bot, tgt_bot)) + 4
        for y in range(max(0, y_lo), min(h, y_hi)):
            is_pole_col = pole_x0 <= x <= pole_x1
            if y < tgt_top - 4.0:
                continue
            if y > tgt_bot + 2.0:
                if y >= src_top - 2.0:
                    dpx[x, y] = (0, 0, 0, 0)
                continue
            u = (y - tgt_top) / max(1.0, (tgt_bot - tgt_top))
            sy = src_top + u * (src_bot - src_top)
            sampled = sample_bilinear(spx, w, h, float(x), sy)
            # In the flagpole column, keep the pole visible wherever the lifted stair curb is transparent.
            if is_pole_col and y < src_top + 6.0 and sampled[3] < 220:
                bg_c = spx[x, y]
                a = sampled[3] / 255.0
                if a <= 0.02:
                    dpx[x, y] = bg_c
                else:
                    dpx[x, y] = (
                        int(round(sampled[0] * a + bg_c[0] * (1.0 - a))),
                        int(round(sampled[1] * a + bg_c[1] * (1.0 - a))),
                        int(round(sampled[2] * a + bg_c[2] * (1.0 - a))),
                        max(sampled[3], bg_c[3]),
                    )
            else:
                dpx[x, y] = sampled

    return dst


def extract_rgba(src_path: Path) -> tuple[Image.Image, Image.Image, dict]:
    im = Image.open(src_path).convert("RGB")
    w, h = im.size
    px = im.load()

    def is_bg(r: int, g: int, b: int) -> bool:
        return r >= 238 and g >= 238 and b >= 236 and max(r, g, b) - min(r, g, b) <= 14

    # 1. Flood-fill exterior white background from corners and the verified interior background openings.
    bg = [[False] * w for _ in range(h)]
    q = deque()
    for sx, sy in [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1), *INTERIOR_BG_SEEDS]:
        if 0 <= sx < w and 0 <= sy < h and is_bg(*px[sx, sy]) and not bg[sy][sx]:
            bg[sy][sx] = True
            q.append((sx, sy))

    while q:
        x, y = q.popleft()
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h and not bg[ny][nx]:
                if is_bg(*px[nx, ny]):
                    bg[ny][nx] = True
                    q.append((nx, ny))

    # 2. Compute soft anti-aliased alpha & 2px white-matte defringe along the exterior/opening boundary.
    rgba = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out_px = rgba.load()

    dist = [[99] * w for _ in range(h)]
    b1 = []
    for y in range(h):
        for x in range(w):
            if bg[y][x]:
                dist[y][x] = 0
            else:
                for nx, ny in (
                    (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1),
                    (x - 1, y - 1), (x + 1, y - 1), (x - 1, y + 1), (x + 1, y + 1),
                ):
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

    # 3. Tight aspect-preserving fit into 1024x896 with clean 14px margin so FullRect bounds match the visual silhouette.
    bbox = rgba.getchannel("A").getbbox()
    assert bbox is not None, "Empty alpha!"
    cropped = rgba.crop(bbox)
    bw, bh = cropped.size
    pad = 14
    scale = min((TARGET_WIDTH - 2 * pad) / bw, (TARGET_HEIGHT - 2 * pad) / bh)
    nw = int(round(bw * scale))
    nh = int(round(bh * scale))
    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)
    back = Image.new("RGBA", (TARGET_WIDTH, TARGET_HEIGHT), (0, 0, 0, 0))
    ox = (TARGET_WIDTH - nw) // 2
    oy = (TARGET_HEIGHT - nh) // 2
    back.paste(resized, (ox, oy))

    # 4. Align the right-side sandstone steps to Wind Garden's exact horizontal +3 deg road angle and width.
    back = align_right_stairs_to_road(back)

    # 5. Detect the exact center of the recessed circular turquoise socket inside the stone archway.
    fpx = back.load()
    tx_sum = ty_sum = t_cnt = 0
    for y in range(int(TARGET_HEIGHT * 0.72), int(TARGET_HEIGHT * 0.92)):
        for x in range(int(TARGET_WIDTH * 0.36), int(TARGET_WIDTH * 0.60)):
            r, g, b, a = fpx[x, y]
            if a > 200 and g > r + 24 and b > r + 18 and g >= 90:
                tx_sum += x
                ty_sum += y
                t_cnt += 1
    assert t_cnt > 100, f"Could not detect turquoise socket (count={t_cnt})"
    cx = tx_sum / t_cnt
    cy = ty_sum / t_cnt
    pivot_u = cx / TARGET_WIDTH
    pivot_v = 1.0 - (cy / TARGET_HEIGHT)

    # 6. Extract Crown (upper windmill cap/blades on the left down to CROWN_MAX_Y_LEFT, and crimson
    #    streamer on the right down to CROWN_MAX_Y_RIGHT, strictly above approaching enemies).
    #    Back remains 100% intact for ASTC 6x6 / mipmap seam safety.
    crown = Image.new("RGBA", (TARGET_WIDTH, TARGET_HEIGHT), (0, 0, 0, 0))
    cpx = crown.load()
    crown_pixels = 0
    for x in range(TARGET_WIDTH):
        max_y = CROWN_MAX_Y_LEFT if x < CROWN_SPLIT_X else CROWN_MAX_Y_RIGHT
        for y in range(0, max_y):
            r, g, b, a = fpx[x, y]
            if a > 0:
                cpx[x, y] = (r, g, b, a)
                crown_pixels += 1

    full_bbox = back.getchannel("A").getbbox()
    info = {
        "src_size": (w, h),
        "raw_bbox": bbox,
        "final_size": back.size,
        "final_bbox": full_bbox,
        "socket_px": (round(cx, 1), round(cy, 1)),
        "socket_pixels": t_cnt,
        "crown_max_y": (CROWN_MAX_Y_LEFT, CROWN_MAX_Y_RIGHT),
        "crown_pixels": crown_pixels,
        "unity_pivot": (round(pivot_u, 4), round(pivot_v, 4)),
    }
    return back, crown, info


def main():
    back, crown, info = extract_rgba(MASTER)
    OUTPUT_BACK.parent.mkdir(parents=True, exist_ok=True)
    back.save(OUTPUT_BACK, format="PNG", optimize=True)
    crown.save(OUTPUT_CROWN, format="PNG", optimize=True)
    print("Saved:", OUTPUT_BACK)
    print("Saved:", OUTPUT_CROWN)
    for k, v in info.items():
        print(f"  {k}: {v}")


if __name__ == "__main__":
    main()
