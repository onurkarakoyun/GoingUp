"""1920x1080 end card in the style of the itch banner: Velour's face large on the right,
GOING UP in cream display type on the left, dark violet ground. -> cards2/keyart.png"""
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(os.path.join(ROOT, "..", ".."))
BOSS = os.path.join(PROJ, "Assets", "_Project", "Art", "Rooms", "Puzzle", "Boss")
FONT = os.path.join(PROJ, "Assets", "_Project", "Art", "Fonts", "MidnightWestern.otf")
W, H = 1920, 1080
CREAM = (240, 196, 120)

EYE_AT = (437, 452)    # centre of Velour's open eye in Boss_Body.png pixels
SCALE = 2.3            # face fills the frame and bleeds off the top, like the banner
FACE_AT = (1180, 560)  # where EYE_AT lands on the card


def main():
    bg = Image.new("RGBA", (W, H), (14, 10, 28, 255))
    body = Image.open(os.path.join(BOSS, "Boss_Body.png")).convert("RGBA")
    eye = Image.open(os.path.join(BOSS, "Eye_Left_Normal.png")).convert("RGBA")
    body.alpha_composite(eye, (EYE_AT[0] - eye.width // 2, EYE_AT[1] - eye.height // 2))
    big = body.resize((int(body.width * SCALE), int(body.height * SCALE)), Image.LANCZOS)
    pos = (int(FACE_AT[0] - EYE_AT[0] * SCALE), int(FACE_AT[1] - EYE_AT[1] * SCALE))
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    glow.alpha_composite(big, pos) if pos[0] >= 0 and pos[1] >= 0 else glow.paste(big, pos, big)
    bg.alpha_composite(glow.filter(ImageFilter.GaussianBlur(40)).point(lambda v: v * 0.5))
    bg.paste(big, pos, big)
    # darken the left so the title reads, like the banner
    shade = Image.new("L", (W, H), 0)
    ImageDraw.Draw(shade).rectangle((0, 0, 760, H), fill=200)
    bg.paste((10, 6, 20, 255), (0, 0), shade.filter(ImageFilter.GaussianBlur(220)))
    # title: cream fill, dark brown outline, soft shadow
    font = ImageFont.truetype(FONT, 230)
    text = "GOING UP"
    tw = ImageDraw.Draw(bg).textlength(text, font=font)
    tx, ty = 90, H / 2 - 175
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).text((tx + 10, ty + 14), text, font=font, fill=(0, 0, 0, 230), stroke_width=12,
                            stroke_fill=(0, 0, 0, 230))
    bg.alpha_composite(sh.filter(ImageFilter.GaussianBlur(10)))
    ImageDraw.Draw(bg).text((tx, ty), text, font=font, fill=CREAM + (255,), stroke_width=9,
                            stroke_fill=(46, 22, 12, 255))
    assert tx + tw < FACE_AT[0], "title runs into the face"
    sub = ImageFont.truetype(os.path.join(os.path.dirname(FONT), "Alegreya-Medium.ttf"), 64)
    sw = ImageDraw.Draw(bg).textlength("COMING SOON", font=sub)
    ImageDraw.Draw(bg).text((tx + (tw - sw) / 2, ty + 285), "COMING SOON", font=sub, fill=CREAM + (255,),
                            stroke_width=3, stroke_fill=(0, 0, 0, 255))
    os.makedirs(os.path.join(ROOT, "cards2"), exist_ok=True)
    bg.convert("RGB").save(os.path.join(ROOT, "cards2", "keyart.png"))


if __name__ == "__main__":
    main()
