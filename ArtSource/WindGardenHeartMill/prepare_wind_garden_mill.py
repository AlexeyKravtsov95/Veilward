#!/usr/bin/env python3
"""Compose the Wind Garden Windmill Heart runtime sprites (1024x896 Back and Crown RGBA).

Combines:
  1. Preserved upper windmill silhouette, conical slate roof, wooden body, four X-cross wooden
     lattice sails, two flagpole masts with pennants, and curved left stone base drum from
     WindGardenHeartMill_Master.jpg.
  2. Camera-exact east-southeast vaulted stone archway, recessed shadowed chamber, carved
     circular turquoise socket, and phase-locked flush road threshold rendered by Blender
     (render_wind_garden_archway.py -> WindGardenHeartMill_LowerArch.png / *_LowerArchStone.png).
"""
from collections import deque
from pathlib import Path
from PIL import Image, ImageChops, ImageFilter, ImageOps

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
MASTER = HERE / "WindGardenHeartMill_Master.jpg"
LOWER_ARCH = HERE / "WindGardenHeartMill_LowerArch.png"
LOWER_ARCH_STONE = HERE / "WindGardenHeartMill_LowerArchStone.png"
GRAIN_SOURCE = REPO / "ArtSource/InkAndLanterns/Battlefield/Masters/BroadFlagstoneRoad.jpg"
SPRITES_DIR = REPO / "Assets/_Game/Art/Sprites/Battlefield"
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


def extract_master_base(src_path: Path) -> Image.Image:
    """Extract white-matted master illustration into a clean 1024x896 RGBA canvas."""
    im = Image.open(src_path).convert("RGB")
    w, h = im.size
    px = im.load()

    def is_bg(r: int, g: int, b: int) -> bool:
        return r >= 238 and g >= 238 and b >= 236 and max(r, g, b) - min(r, g, b) <= 14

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

    bbox = rgba.getchannel("A").getbbox()
    assert bbox is not None, "Empty alpha!"
    cropped = rgba.crop(bbox)
    bw, bh = cropped.size
    pad = 14
    scale = min((TARGET_WIDTH - 2 * pad) / bw, (TARGET_HEIGHT - 2 * pad) / bh)
    nw = int(round(bw * scale))
    nh = int(round(bh * scale))
    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (TARGET_WIDTH, TARGET_HEIGHT), (0, 0, 0, 0))
    ox = (TARGET_WIDTH - nw) // 2
    oy = (TARGET_HEIGHT - nh) // 2
    canvas.paste(resized, (ox, oy))
    return canvas


def prepare_lower_arch() -> Image.Image:
    """Apply subtle curb-free Ink & Lanterns brush grain to stone masonry only and softly feather the
    right-hand phase-locked road threshold join along Wind Garden's exact road cross-section."""
    full_r = Image.open(LOWER_ARCH).convert("RGBA")
    stone_r = Image.open(LOWER_ARCH_STONE).convert("RGBA")
    assert full_r.size == (TARGET_WIDTH, TARGET_HEIGHT), f"Unexpected lower arch size: {full_r.size}"
    assert stone_r.size == (TARGET_WIDTH, TARGET_HEIGHT), f"Unexpected stone mask size: {stone_r.size}"

    # Band-pass stone brush grain cropped strictly from the flat sandstone center (no curb edges)
    grain_src = Image.open(GRAIN_SOURCE).convert("L")
    gw, gh = grain_src.size
    grain_crop = grain_src.crop((int(gw * 0.22), int(gh * 0.32), int(gw * 0.78), int(gh * 0.66)))
    grain_bp = ImageChops.subtract(
        grain_crop.filter(ImageFilter.GaussianBlur(1.2)),
        grain_crop.filter(ImageFilter.GaussianBlur(14)),
        offset=128,
    )
    grain_fit = ImageOps.fit(grain_bp, stone_r.size, Image.Resampling.BICUBIC)

    f_rgb = full_r.convert("RGB")
    f_bands = [ImageChops.add(ch, grain_fit, scale=1, offset=-128) for ch in f_rgb.split()]
    f_grained = Image.blend(f_rgb, Image.merge("RGB", f_bands), 0.34)
    final_rgb = Image.composite(f_grained, f_rgb, stone_r.getchannel("A"))
    rend = Image.merge("RGBA", (*final_rgb.split(), full_r.getchannel("A")))

    # Feather the far-right join of the phase-locked threshold along exact road cross-section tilt (+0.207 dx/dy)
    rpx = rend.load()
    for y in range(580, TARGET_HEIGHT):
        xc = 795.0 + (y - 630.0) * 0.207
        for x in range(int(xc), TARGET_WIDTH):
            r, g, b, a = rpx[x, y]
            if a > 0:
                fade = max(0.0, 1.0 - (x - xc) / 56.0)
                rpx[x, y] = (r, g, b, int(round(a * fade)))
    return rend


def build_sprites() -> tuple[Image.Image, Image.Image, dict]:
    master_base = extract_master_base(MASTER)
    lower_arch = prepare_lower_arch()

    # 1. Remove the legacy south-facing lower arch and right staircase while preserving the entire
    #    upper windmill silhouette, conical roof, wooden body, left stone drum, all four blades,
    #    and both flagpole masts + pennants.
    upper = master_base.copy()
    upx = upper.load()
    for y in range(535, TARGET_HEIGHT):
        for x in range(340, TARGET_WIDTH):
            # Short flagpole plants behind/atop the North Pier buttress down to y=618
            if y < 618 and (642 <= x <= 670):
                continue
            y_blade = 455.0 + 127.0 * (x - 380.0) / 200.0
            x_blade_right = 577.0 + (580.0 - y) * 0.54
            if x <= x_blade_right and y <= y_blade + 4.0 and not (y > 545 and x < 525):
                continue
            upx[x, y] = (0, 0, 0, 0)

    # 2. Composite: upper windmill/drum/flagpoles -> new east-southeast stone archway & flush road
    #    threshold -> lower-right wooden windmill blade sweeping naturally in front of vault roof.
    back = Image.new("RGBA", (TARGET_WIDTH, TARGET_HEIGHT), (0, 0, 0, 0))
    back.alpha_composite(upper)
    back.alpha_composite(lower_arch)

    blade = Image.new("RGBA", (TARGET_WIDTH, TARGET_HEIGHT), (0, 0, 0, 0))
    bpx = master_base.load()
    blpx = blade.load()
    for y in range(360, 592):
        # Exact bottom spar line from (380, 426) to (580, 588) and outer sail contour on the right
        x_right_edge = 584.0 + (588.0 - y) * 0.48
        for x in range(380, 668):
            y_edge = 426.0 + 162.0 * (x - 380.0) / 200.0
            if y <= y_edge + 3.0 and x <= x_right_edge:
                blpx[x, y] = bpx[x, y]
    back.alpha_composite(blade)

    # 3. Detect the exact center of the recessed circular turquoise crystal well inside the archway.
    fpx = back.load()
    tx_sum = ty_sum = t_cnt = 0
    for y in range(int(TARGET_HEIGHT * 0.78), int(TARGET_HEIGHT * 0.92)):
        for x in range(int(TARGET_WIDTH * 0.36), int(TARGET_WIDTH * 0.56)):
            r, g, b, a = fpx[x, y]
            if a > 240 and g > r + 95 and b > r + 95 and g >= 165:
                tx_sum += x
                ty_sum += y
                t_cnt += 1
    assert t_cnt > 1000, f"Could not detect turquoise socket (count={t_cnt})"
    cx = tx_sum / t_cnt
    cy = ty_sum / t_cnt
    pivot_u = cx / TARGET_WIDTH
    pivot_v = 1.0 - (cy / TARGET_HEIGHT)

    # 4. Extract Crown (upper windmill cap/blades on left down to y=445, crimson streamer on right
    #    down to y=355) without cutting into Back (protects ASTC 6x6 / mipmap edges).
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

    info = {
        "final_size": back.size,
        "final_bbox": back.getchannel("A").getbbox(),
        "socket_px": (round(cx, 2), round(cy, 2)),
        "socket_pixels": t_cnt,
        "crown_max_y": (CROWN_MAX_Y_LEFT, CROWN_MAX_Y_RIGHT),
        "crown_pixels": crown_pixels,
        "unity_pivot": (round(pivot_u, 4), round(pivot_v, 4)),
    }
    return back, crown, info


def main() -> None:
    back, crown, info = build_sprites()
    OUTPUT_BACK.parent.mkdir(parents=True, exist_ok=True)
    back.save(OUTPUT_BACK, format="PNG", optimize=True)
    crown.save(OUTPUT_CROWN, format="PNG", optimize=True)
    print("Saved:", OUTPUT_BACK)
    print("Saved:", OUTPUT_CROWN)
    for k, v in info.items():
        print(f"  {k}: {v}")


if __name__ == "__main__":
    main()
