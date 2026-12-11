"""Generate 4K title cards and transparent text overlays for the trailer (PIL)."""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(ROOT, "..", "..", "Assets", "_Project", "Art", "Fonts")
DISPLAY = os.path.join(FONTS, "MidnightWestern.otf")
SERIF = os.path.join(FONTS, "Alegreya-Medium.ttf")
OUT = os.path.join(ROOT, "cards")
W, H = 3840, 2160
GOLD = (242, 211, 138)
CREAM = (238, 226, 205)
CRIMSON = (178, 34, 52)


def background(seed=1):
    random.seed(seed)
    img = Image.new("RGB", (W // 4, H // 4))
    px = img.load()
    cx, cy = W / 8, H / 8
    for y in range(H // 4):
        for x in range(W // 4):
            d = math.hypot((x - cx) / cx, (y - cy) / cy) / 1.25
            k = max(0.0, 1.0 - d)
            r = int(8 + 52 * k ** 1.6)
            g = int(3 + 8 * k ** 1.6)
            b = int(10 + 22 * k ** 1.6)
            px[x, y] = (r, g, b)
    img = img.resize((W, H), Image.BICUBIC)
    noise = Image.effect_noise((W // 2, H // 2), 22).resize((W, H)).convert("RGB")
    return Image.blend(img, noise, 0.045)


def bulbs(img, y, spacing=120, radius=13):
    glow = Image.new("RGBA", img.size, (0, 0, 0, 0))
    g = ImageDraw.Draw(glow)
    core = ImageDraw.Draw(img)
    x = spacing // 2
    while x < W:
        g.ellipse((x - radius * 3, y - radius * 3, x + radius * 3, y + radius * 3), fill=(255, 200, 120, 90))
        x += spacing
    glow = glow.filter(ImageFilter.GaussianBlur(18))
    img.paste(glow, (0, 0), glow)
    x = spacing // 2
    while x < W:
        core.ellipse((x - radius, y - radius, x + radius, y + radius), fill=(255, 244, 220))
        x += spacing


def text_layer(lines, size=(W, H)):
    """lines: list of (text, font_path, px, color, y_center)."""
    layer = Image.new("RGBA", size, (0, 0, 0, 0))
    shadow = Image.new("RGBA", size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    s = ImageDraw.Draw(shadow)
    for text, font_path, px, color, yc, spacing in lines:
        font = ImageFont.truetype(font_path, px)
        # manual letter spacing for the display face
        widths = [d.textlength(ch, font=font) for ch in text]
        total = sum(widths) + spacing * (len(text) - 1)
        x = (size[0] - total) / 2
        bbox = font.getbbox(text)
        y = yc - (bbox[1] + bbox[3]) / 2
        for ch, w in zip(text, widths):
            s.text((x + 10, y + 14), ch, font=font, fill=(0, 0, 0, 230))
            d.text((x, y), ch, font=font, fill=color + (255,))
            x += w + spacing
    shadow = shadow.filter(ImageFilter.GaussianBlur(16))
    glow = layer.filter(ImageFilter.GaussianBlur(28))
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    out.alpha_composite(shadow)
    tinted = Image.new("RGBA", size, (255, 150, 60, 0))
    tinted.putalpha(glow.getchannel("A").point(lambda a: int(a * 0.35)))
    out.alpha_composite(tinted)
    out.alpha_composite(layer)
    return out


def card(name, lines, seed=1, marquee=True):
    bg = background(seed).convert("RGBA")
    if marquee:
        bulbs(bg, 150)
        bulbs(bg, H - 150)
    bg.alpha_composite(text_layer(lines))
    bg.convert("RGB").save(os.path.join(OUT, name + ".png"))


def overlay(name, lines):
    text_layer(lines).save(os.path.join(OUT, name + ".png"))


def main():
    os.makedirs(OUT, exist_ok=True)
    card("c_open", [("THE SHOW NEVER ENDS", DISPLAY, 210, GOLD, H / 2, 18)], seed=2)
    card("c_acts", [("EVERY ROOM IS AN ACT", DISPLAY, 210, GOLD, H / 2, 18)], seed=3)
    card("c_puzzle", [("OUTWIT THE SIDESHOW", DISPLAY, 210, GOLD, H / 2, 18)], seed=4)
    card("c_her", [("SHE HAS BEEN WAITING", DISPLAY, 210, CRIMSON, H / 2, 18)], seed=5, marquee=False)
    card("c_run", [("NOW RUN FOR THE LIFT", DISPLAY, 230, CRIMSON, H / 2, 30)], seed=6, marquee=False)
    card("c_title", [
        ("GOING UP", DISPLAY, 560, GOLD, H / 2 - 120, 60),
        ("THE ONLY WAY OUT IS UP", SERIF, 120, CREAM, H / 2 + 330, 14),
        ("COMING SOON", DISPLAY, 110, CRIMSON, H / 2 + 560, 26),
    ], seed=7)
    overlay("o_hub", [("STEP INTO THE ELEVATOR", DISPLAY, 170, GOLD, H - 300, 14)])
    overlay("o_down", [("GOING DOWN", DISPLAY, 200, GOLD, H - 300, 20)])
    overlay("o_dash", [("DASH. SLASH. SURVIVE.", DISPLAY, 170, GOLD, H - 260, 14)])
    overlay("o_velour", [("MADAM VELOUR", DISPLAY, 260, GOLD, H - 330, 26),
                         ("THE LAST ACT", SERIF, 110, CREAM, H - 160, 10)])
    overlay("o_hands", [("HER HANDS NEVER REST", DISPLAY, 170, GOLD, H - 260, 14)])


if __name__ == "__main__":
    main()
