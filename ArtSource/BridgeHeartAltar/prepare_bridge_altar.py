#!/usr/bin/env python3
"""Convert the Bridge Heart Altar master art into a clean 1024x1024 RGBA Unity sprite."""
from collections import deque
from pathlib import Path
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
MASTER = HERE / "BridgeHeartAltar_Master.jpg"
OUTPUT = HERE.parents[1] / "Assets/_Game/Art/Sprites/Battlefield/BridgeHeartAltar.png"


def extract_rgba(src_path: Path, target_size: int = 1024) -> tuple[Image.Image, dict]:
    im = Image.open(src_path).convert("RGB")
    w, h = im.size
    px = im.load()

    def is_bg(r: int, g: int, b: int) -> bool:
        # Pure/near-white flat background (warm stone & amber lanterns have much lower blue channel).
        return r >= 238 and g >= 238 and b >= 236 and max(r, g, b) - min(r, g, b) <= 14

    # 1. Flood fill exterior background from corners.
    bg = [[False] * w for _ in range(h)]
    q = deque()
    for sx, sy in [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)]:
        if is_bg(*px[sx, sy]) and not bg[sy][sx]:
            bg[sy][sx] = True
            q.append((sx, sy))

    # Also seed enclosed pure-white gaps strictly between the open upper/right wooden railing bars.
    # Any pixel inside the open sky-slats has very bright neutral white (r>=244, g>=244, b>=242)
    # and lies in the upper/right railing band above the sandstone terrace (y < 0.56*h).
    for y in range(int(h * 0.24), int(h * 0.52)):
        for x in range(int(w * 0.27), int(w * 0.87)):
            r, g, b = px[x, y]
            if r >= 245 and g >= 245 and b >= 243 and max(r, g, b) - min(r, g, b) <= 8 and not bg[y][x]:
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

    # Distance-to-bg classification: 0 = bg, 1 = 1px border touching bg, 2 = 2px border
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

    # Typical dark ink outline color around our prop for un-premultiplication fallback
    for y in range(h):
        for x in range(w):
            if dist[y][x] == 0:
                out_px[x, y] = (0, 0, 0, 0)
                continue
            r, g, b = px[x, y]
            if dist[y][x] == 1:
                # Estimate coverage from luminance distance away from pure white (255,255,255)
                # against typical dark ink edge (~45..80)
                whiteness = min(r, g, b) / 255.0
                # If pixel is still fairly bright neutral near-white, treat as fractional edge coverage
                if whiteness > 0.72 and max(r, g, b) - min(r, g, b) < 28:
                    alpha_f = max(0.0, min(1.0, (0.97 - whiteness) / 0.35))
                    if alpha_f <= 0.04:
                        out_px[x, y] = (0, 0, 0, 0)
                        continue
                    # Un-premultiply white background to eliminate any white fringe
                    ur = int(max(0, min(255, round((r - (1.0 - alpha_f) * 255.0) / alpha_f))))
                    ug = int(max(0, min(255, round((g - (1.0 - alpha_f) * 255.0) / alpha_f))))
                    ub = int(max(0, min(255, round((b - (1.0 - alpha_f) * 255.0) / alpha_f))))
                    out_px[x, y] = (ur, ug, ub, int(round(alpha_f * 255)))
                else:
                    out_px[x, y] = (r, g, b, 255)
            elif dist[y][x] == 2:
                # Defringe light halo if JPEG ringing brightened a 2nd-ring pixel near neutral white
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

    # 3. Crop to tight alpha bbox with small clean square padding, then resize cleanly to 1024x1024.
    bbox = rgba.getchannel("A").getbbox()
    assert bbox is not None, "Empty alpha!"
    x0, y0, x1, y1 = bbox
    bw, bh = x1 - x0, y1 - y0
    side = max(bw, bh) + 24  # 12px margin around longest axis
    sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    ox = (side - bw) // 2
    oy = (side - bh) // 2
    sq.paste(rgba.crop(bbox), (ox, oy))
    final = sq.resize((target_size, target_size), Image.Resampling.LANCZOS)

    # 4. Detect the exact center of the circular recessed turquoise socket in the final 1024x1024 sprite!
    fpx = final.load()
    tx_sum = ty_sum = t_cnt = 0
    for y in range(int(target_size * 0.35), int(target_size * 0.65)):
        for x in range(int(target_size * 0.38), int(target_size * 0.72)):
            r, g, b, a = fpx[x, y]
            # Turquoise socket interior: green & blue significantly higher than red
            if a > 200 and g > r + 24 and b > r + 18 and g >= 90:
                tx_sum += x
                ty_sum += y
                t_cnt += 1
    assert t_cnt > 100, f"Could not detect turquoise socket (count={t_cnt})"
    cx = tx_sum / t_cnt
    cy = ty_sum / t_cnt
    pivot_u = cx / target_size
    pivot_v = 1.0 - (cy / target_size)  # Unity bottom-up UV!

    info = {
        "src_size": (w, h),
        "raw_bbox": bbox,
        "final_size": final.size,
        "socket_px": (round(cx, 1), round(cy, 1)),
        "socket_pixels": t_cnt,
        "unity_pivot": (round(pivot_u, 4), round(pivot_v, 4)),
    }
    return final, info


def main():
    sprite, info = extract_rgba(MASTER, 1024)
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    sprite.save(OUTPUT, format="PNG", optimize=True)
    print("Saved:", OUTPUT)
    for k, v in info.items():
        print(f"  {k}: {v}")


if __name__ == "__main__":
    main()
