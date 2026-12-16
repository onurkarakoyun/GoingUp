"""Kinetic-text overlays for the v2 cut: poster-style display type, cream fill, crimson outline."""
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(ROOT, "..", "..", "Assets", "_Project", "Art", "Fonts")
DISPLAY = os.path.join(FONTS, "MidnightWestern.otf")
SERIF = os.path.join(FONTS, "Alegreya-Medium.ttf")
OUT = os.path.join(ROOT, "cards2")
W, H = 3840, 2160
CREAM = (246, 232, 200)
CRIMSON = (150, 18, 34)
DARK = (40, 18, 14)


def spaced(draw, text, font, spacing):
    widths = [draw.textlength(ch, font=font) for ch in text]
    return widths, sum(widths) + spacing * (len(text) - 1)


def title(name, text, px=330, spacing=34, y=None, sub=None, band=True, fill=CREAM, stroke=CRIMSON):
    y = H / 2 if y is None else y
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    if band:
        bandl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        b = ImageDraw.Draw(bandl)
        b.rectangle((0, y - px * 0.95, W, y + px * (0.95 if not sub else 1.45)), fill=(0, 0, 0, 150))
        img.alpha_composite(bandl.filter(ImageFilter.GaussianBlur(70)))
    font = ImageFont.truetype(DISPLAY, px)
    shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d, s = ImageDraw.Draw(layer), ImageDraw.Draw(shadow)
    widths, total = spaced(d, text, font, spacing)
    x = (W - total) / 2
    bb = font.getbbox(text)
    ty = y - (bb[1] + bb[3]) / 2
    for ch, w in zip(text, widths):
        s.text((x + 16, ty + 22), ch, font=font, fill=(0, 0, 0, 255), stroke_width=14, stroke_fill=(0, 0, 0, 255))
        d.text((x, ty), ch, font=font, fill=fill + (255,), stroke_width=12, stroke_fill=stroke + (255,))
        x += w + spacing
    if sub:
        f2 = ImageFont.truetype(SERIF, int(px * 0.32))
        tw = d.textlength(sub, font=f2)
        d.text(((W - tw) / 2, y + px * 0.62), sub, font=f2, fill=CREAM + (255,), stroke_width=5, stroke_fill=(0, 0, 0, 255))
    img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(14)))
    img.alpha_composite(layer)
    img.save(os.path.join(OUT, name + ".png"))


def soon(name):
    """'COMING SOON' set inside the menu board, in the menu's own ink style."""
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    font = ImageFont.truetype(DISPLAY, 250)
    widths, total = spaced(d, "COMING SOON", font, 30)
    x = (W - total) / 2
    for ch, w in zip("COMING SOON", widths):
        d.text((x, 1130), ch, font=font, fill=(70, 22, 30, 255))
        x += w + 30
    f2 = ImageFont.truetype(SERIF, 120)
    t2 = "The only way out is up."
    tw = d.textlength(t2, font=f2)
    d.text(((W - tw) / 2, 1460), t2, font=f2, fill=DARK + (235,))
    img.save(os.path.join(OUT, name + ".png"))


def main():
    os.makedirs(OUT, exist_ok=True)
    title("ov_down", "GOING DOWN", px=300, y=1700)
    title("ov_floor", "NO SAFE FLOOR", px=340)
    title("ov_outwit", "OUTWIT THE ACTS", px=320)
    title("ov_velour", "MADAM VELOUR", px=400, sub="THE LAST ACT", y=1650)
    title("ov_run", "RUN FOR THE LIFT", px=340, fill=CREAM, stroke=(190, 20, 30))
    soon("ov_soon")
    title("ov_end", "GOING UP", px=520, sub="COMING SOON", y=H / 2 - 120)


if __name__ == "__main__":
    main()
