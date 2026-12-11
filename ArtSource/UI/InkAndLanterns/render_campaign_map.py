#!/usr/bin/env python3
"""Prepare the 10-island campaign map backdrop and crisp uGUI sprites for the single-screen map."""
import io
import json
import math
from pathlib import Path

import cairosvg
from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
DESTINATION = HERE.parents[2] / "Assets/_Game/Art/UI/InkAndLanterns"
UI_SPRITES_DIR = DESTINATION / "CampaignMap"
MASTER_PATH = HERE / "campaign-islands-v2-master.png"

# Sky gradient stops matched to the outer clouds of the night campaign artwork.
SKY_TOP = (9, 20, 48)
SKY_MID = (17, 34, 74)
SKY_BOT = (13, 25, 57)


def lerp_rgb(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def sky_color_at(v):
    if v < 0.5:
        return lerp_rgb(SKY_TOP, SKY_MID, v * 2.0)
    return lerp_rgb(SKY_MID, SKY_BOT, (v - 0.5) * 2.0)


def make_sky_gradient(width, height):
    img = Image.new("RGB", (width, height))
    px = img.load()
    for y in range(height):
        col = sky_color_at(y / max(1, height - 1))
        for x in range(width):
            px[x, y] = col
    return img


def expand_horizontal_band(img, split_y, extra_px, blend_half=26):
    """Seamlessly widen a quiet horizontal cloud band around split_y by extra_px."""
    w, h = img.size
    out_h = h + extra_px
    out = Image.new("RGB", (w, out_h))
    # Paste top portion down to split_y + blend_half
    top_end = min(h, split_y + blend_half)
    out.paste(img.crop((0, 0, w, top_end)), (0, 0))
    # Paste bottom portion shifted down by extra_px
    bot_start = max(0, split_y - blend_half)
    bot_crop = img.crop((0, bot_start, w, h))
    # Smoothly cross-fade the central seam over 2 * blend_half + extra_px using blurred cloud strip
    strip_y0 = max(0, split_y - blend_half)
    strip_y1 = min(h, split_y + blend_half)
    strip = img.crop((0, strip_y0, w, strip_y1)).resize(
        (w, extra_px + 2 * blend_half), Image.Resampling.BICUBIC
    ).filter(ImageFilter.GaussianBlur(radius=3.5))

    # Build alpha ramp for top->strip->bottom
    px_out = out.load()
    px_strip = strip.load()
    px_bot = bot_crop.load()

    # First paste bottom starting at bot_start + extra_px
    out.paste(bot_crop, (0, bot_start + extra_px))

    # Blend stretched cloud strip across [strip_y0, strip_y0 + strip.height)
    sh = strip.height
    for dy in range(sh):
        y = strip_y0 + dy
        if y >= out_h:
            break
        # Bell weight: 0 at top/bottom edges of seam, 1 in middle
        if dy < blend_half:
            t = dy / float(blend_half)
            alpha = 0.5 - 0.5 * math.cos(math.pi * t)
        elif dy > sh - blend_half:
            t = (sh - dy) / float(blend_half)
            alpha = 0.5 - 0.5 * math.cos(math.pi * t)
        else:
            alpha = 1.0
        for x in range(w):
            base = px_out[x, y]
            over = px_strip[x, dy]
            px_out[x, y] = (
                int(round(base[0] * (1 - alpha) + over[0] * alpha)),
                int(round(base[1] * (1 - alpha) + over[1] * alpha)),
                int(round(base[2] * (1 - alpha) + over[2] * alpha)),
            )
    return out


def prepare_islands_backdrop():
    master = Image.open(MASTER_PATH).convert("RGB")
    mw, mh = master.size
    assert (mw, mh) == (1344, 756), f"Unexpected master dimensions: {(mw, mh)}"

    # 1. Gently widen the empty cloud lane below Row 1 (around y=300) by +34 px
    #    so Row 1 medallions + stars have clean breathing room above Row 2 island peaks.
    expanded = expand_horizontal_band(master, split_y=302, extra_px=34, blend_half=24)

    # 2. Crop vertically to frame both rows + generous bottom node/star lane cleanly.
    #    Original Row 1 tops start at y=75 (10% of 756); Row 2 bottoms end at y=560+34=594.
    #    Keep y=[54, 712] -> height = 658 px.
    crop_top = 54
    crop_bot = 712
    cropped = expanded.crop((0, crop_top, mw, crop_bot))
    cw, ch = cropped.size  # 1344 x 658

    # 3. Extend left (+38 px) and right (+92 px) with quiet starry night sky
    #    so Column 5 (Mist Terraces & Moonlit Ruins) sits cleanly inside and the 5 -> 6 U-turn
    #    wraps through open night sky on the right without touching any island.
    pad_left = 38
    pad_right = 92
    out_w = cw + pad_left + pad_right  # 1474 x 658 -> aspect 2.240
    out_h = ch

    sky = make_sky_gradient(out_w, out_h)
    canvas = sky.copy()
    canvas.paste(cropped, (pad_left, 0))

    # 4. Smoothly feather the artwork into the seamless sky gradient along all four borders
    #    using a gentle wider S-curve so 20:9 side margins have zero visible rectangle boundary.
    px_c = canvas.load()
    px_s = sky.load()
    feather_l = 64
    feather_r = 82
    feather_t = 30
    feather_b = 34
    for y in range(out_h):
        wt = min(1.0, y / float(feather_t)) if y < feather_t else 1.0
        wb = min(1.0, (out_h - 1 - y) / float(feather_b)) if y > out_h - 1 - feather_b else 1.0
        wy = 0.5 - 0.5 * math.cos(math.pi * min(wt, wb))
        for x in range(out_w):
            dx_l = x - pad_left
            dx_r = (pad_left + cw - 1) - x
            if dx_l < 0 or dx_r < 0:
                wx = 0.0
            else:
                wl = min(1.0, dx_l / float(feather_l)) if dx_l < feather_l else 1.0
                wr = min(1.0, dx_r / float(feather_r)) if dx_r < feather_r else 1.0
                wx = 0.5 - 0.5 * math.cos(math.pi * min(wl, wr))
                wx = wx * wx * (3.0 - 2.0 * wx)
            w = wx * wy
            if w < 1.0:
                c = px_c[x, y]
                s = px_s[x, y]
                px_c[x, y] = (
                    int(round(s[0] + (c[0] - s[0]) * w)),
                    int(round(s[1] + (c[1] - s[1]) * w)),
                    int(round(s[2] + (c[2] - s[2]) * w)),
                )

    # Sprinkle subtle deterministic pin-prick stars in the quiet extended right/left sky margins
    import random
    rng = random.Random(18160)
    draw = ImageDraw.Draw(canvas)
    for _ in range(42):
        sx = rng.choice([rng.randint(4, pad_left + 16), rng.randint(pad_left + cw - 24, out_w - 6)])
        sy = rng.randint(14, out_h - 18)
        bright = rng.randint(120, 195)
        draw.point((sx, sy), fill=(bright, bright + 12, min(255, bright + 35)))

    out_path = DESTINATION / "CampaignIslands.jpg"
    canvas.save(out_path, format="JPEG", quality=91, subsampling=0, optimize=True)
    return out_path, (out_w, out_h)


def svg_render(body, width, height, defs=""):
    svg = (
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {width} {height}">'
        f'<defs>{defs}</defs>{body}</svg>'
    )
    png = cairosvg.svg2png(bytestring=svg.encode("utf-8"), output_width=width * 3, output_height=height * 3)
    return Image.open(io.BytesIO(png)).convert("RGBA").resize((width, height), Image.Resampling.LANCZOS)


def star_points(cx, cy, r_outer, r_inner):
    pts = []
    for i in range(10):
        angle = -math.pi / 2 + i * math.pi / 5
        r = r_outer if i % 2 == 0 else r_inner
        pts.append(f"{cx + r * math.cos(angle):.2f},{cy + r * math.sin(angle):.2f}")
    return " ".join(pts)


def render_campaign_ui_sprites():
    UI_SPRITES_DIR.mkdir(parents=True, exist_ok=True)
    saved = []

    def emit(name, img):
        path = UI_SPRITES_DIR / f"{name}.png"
        img.save(path, format="PNG", optimize=True)
        saved.append(name)

    # 1. MapNodeHalo (128x128): luminous golden outer halo aligned directly around the 96px medallion rim
    halo_defs = (
        '<radialGradient id="glow" cx="50%" cy="50%" r="50%">'
        '<stop offset="56%" stop-color="#ffe7a6" stop-opacity="0"/>'
        '<stop offset="63%" stop-color="#ffeaad" stop-opacity="0.92"/>'
        '<stop offset="72%" stop-color="#f6c76a" stop-opacity="0.56"/>'
        '<stop offset="86%" stop-color="#e5aa4e" stop-opacity="0.16"/>'
        '<stop offset="100%" stop-color="#e5aa4e" stop-opacity="0"/>'
        '</radialGradient>'
    )
    halo_body = (
        '<circle cx="64" cy="64" r="62" fill="url(#glow)"/>'
        '<circle cx="64" cy="64" r="40.5" fill="none" stroke="#fff6cf" stroke-width="3.6"/>'
    )
    emit("MapNodeHalo", svg_render(halo_body, 128, 128, halo_defs))

    # 2. MapNodeFill (96x96): dark midnight medallion interior + subtle drop shadow
    fill_defs = (
        '<radialGradient id="disc" cx="50%" cy="38%" r="60%">'
        '<stop offset="0%" stop-color="#1e2d52"/>'
        '<stop offset="78%" stop-color="#121c38"/>'
        '<stop offset="100%" stop-color="#0b1227"/>'
        '</radialGradient>'
    )
    fill_body = (
        '<circle cx="48" cy="50" r="41" fill="#050814" opacity="0.58"/>'
        '<circle cx="48" cy="48" r="39.5" fill="url(#disc)"/>'
    )
    emit("MapNodeFill", svg_render(fill_body, 96, 96, fill_defs))

    # 3. MapNodeBorder (96x96): neutral crisp white circular border (tinted by Unity Image.color)
    border_body = (
        '<circle cx="48" cy="48" r="39.5" fill="none" stroke="#ffffff" stroke-width="3.6"/>'
    )
    emit("MapNodeBorder", svg_render(border_body, 96, 96))

    # 4. MapStarFilled (48x48): warm faceted golden star with subtle shadow
    pts = star_points(24, 24.5, 19.5, 8.6)
    pts_shadow = star_points(24, 26.2, 19.5, 8.6)
    star_defs = (
        '<linearGradient id="sg" x1="0" y1="0" x2="0.2" y2="1">'
        '<stop offset="0%" stop-color="#fff0ad"/>'
        '<stop offset="52%" stop-color="#f2c45e"/>'
        '<stop offset="100%" stop-color="#c98732"/>'
        '</linearGradient>'
    )
    star_filled_body = (
        f'<polygon points="{pts_shadow}" fill="#070c1b" opacity="0.62"/>'
        f'<polygon points="{pts}" fill="url(#sg)" stroke="#8e5822" stroke-width="1.3" stroke-linejoin="round"/>'
    )
    emit("MapStarFilled", svg_render(star_filled_body, 48, 48, star_defs))

    # 5. MapStarEmpty (48x48): hollow warm-gold outlined star with soft dark interior
    star_empty_body = (
        f'<polygon points="{pts_shadow}" fill="#070c1b" opacity="0.55"/>'
        f'<polygon points="{pts}" fill="#0d1730" fill-opacity="0.72" stroke="#d8b46d" stroke-width="2.1" stroke-linejoin="round"/>'
    )
    emit("MapStarEmpty", svg_render(star_empty_body, 48, 48))

    # 6. MapLockSmall (48x48): delicate ivory-gold padlock beside locked nodes
    lock_defs = (
        '<linearGradient id="lg" x1="0" y1="0" x2="0" y2="1">'
        '<stop offset="0%" stop-color="#f5e6c8"/>'
        '<stop offset="100%" stop-color="#c4ad8b"/>'
        '</linearGradient>'
    )
    lock_body = (
        '<g opacity="0.58" transform="translate(0 1.8)">'
        '<path d="M16 22V16.5C16 10.5 32 10.5 32 16.5V22" fill="none" stroke="#050914" stroke-width="4.4" stroke-linecap="round"/>'
        '<rect x="11.5" y="21" width="25" height="20.5" rx="4" fill="#050914"/>'
        '</g>'
        '<path d="M16.5 21.5V16C16.5 10.6 31.5 10.6 31.5 16V21.5" fill="none" stroke="#e4d2b4" stroke-width="3.6" stroke-linecap="round"/>'
        '<rect x="12" y="20.5" width="24" height="19.5" rx="3.8" fill="url(#lg)" stroke="#3e3242" stroke-width="1.4"/>'
        '<circle cx="24" cy="28.5" r="2.6" fill="#232234"/>'
        '<path d="M22.8 30.2L22.2 35.2H25.8L25.2 30.2Z" fill="#232234"/>'
    )
    emit("MapLockSmall", svg_render(lock_body, 48, 48, lock_defs))

    # 7. MapSkyBackdrop (32x64): seamless full-bleed night sky gradient matching artwork borders
    emit("MapSkyBackdrop", make_sky_gradient(32, 64).convert("RGBA"))

    # 8. MapPillOutline (192x120, horizontal border 48): dark midnight capsule with transparent vertical
    #    padding so a 60pt touch target displays a sleek ~42pt pill matching the mockup.
    pill_outline_defs = (
        '<linearGradient id="po" x1="0" y1="0" x2="0" y2="1">'
        '<stop offset="0%" stop-color="#19284b" stop-opacity="0.92"/>'
        '<stop offset="100%" stop-color="#0f1a36" stop-opacity="0.95"/>'
        '</linearGradient>'
    )
    pill_outline_body = (
        '<rect x="6" y="21" width="180" height="80" rx="40" fill="#050914" opacity="0.46"/>'
        '<rect x="6" y="19" width="180" height="80" rx="40" fill="url(#po)" stroke="#d9be89" stroke-width="2.4"/>'
    )
    emit("MapPillOutline", svg_render(pill_outline_body, 192, 120, pill_outline_defs))

    # 9. MapPillPrimary (192x120, horizontal border 48): warm terracotta-coral capsule ("Start" / "Начать")
    pill_primary_defs = (
        '<linearGradient id="pp" x1="0" y1="0" x2="0" y2="1">'
        '<stop offset="0%" stop-color="#c35d54"/>'
        '<stop offset="55%" stop-color="#ab4842"/>'
        '<stop offset="100%" stop-color="#8b3636"/>'
        '</linearGradient>'
    )
    pill_primary_body = (
        '<rect x="6" y="21" width="180" height="80" rx="40" fill="#050914" opacity="0.50"/>'
        '<rect x="6" y="19" width="180" height="80" rx="40" fill="url(#pp)" stroke="#e4a988" stroke-width="2.0"/>'
    )
    emit("MapPillPrimary", svg_render(pill_primary_body, 192, 120, pill_primary_defs))

    return UI_SPRITES_DIR, saved


def main():
    islands_path, islands_size = prepare_islands_backdrop()
    sprites_dir, names = render_campaign_ui_sprites()
    print(f"Saved {islands_path} ({islands_size[0]}x{islands_size[1]}, aspect={islands_size[0]/islands_size[1]:.3f})")
    print(f"Saved {len(names)} sprites in {sprites_dir}: {', '.join(names)}")


if __name__ == "__main__":
    main()
