"""把 Explain/Step2/Icon 那组"三张倍率券"合成一张 Sprite。
布局按预制体：三张券各 173x123，中心分别在 x=-162.4 / 0 / +163.5，中间那张是红色，文字 x5 / x10 / x50。
输出 2 倍尺寸（1000x250），透明底。
"""
from PIL import Image, ImageDraw, ImageFont
import os

PROJECT = r"D:/Unity/casualframework/Project"
YELLOW = os.path.join(PROJECT, "Assets/Game/Sprites/CarSort/multipler-yellow.png")
RED = os.path.join(PROJECT, "Assets/Game/Sprites/CarSort/multipler-red.png")
FONT = os.path.join(PROJECT, "Assets/RawAsset/TTF/BalooPaaji2-ExtraBold.ttf")
OUT = os.path.join(PROJECT, "Assets/Game/Sprites/CarSort/explain_multiplier.png")

SCALE = 2
CHIP_W, CHIP_H = 173 * SCALE, 123 * SCALE
OFFSETS = [(-162.4, "x5"), (163.5, "x50")]   # 两侧（黄色）
CENTER_TEXT = "x10"                          # 中间（红色）

PAD = 6
WIDTH = int((max(abs(o[0]) for o in OFFSETS) * 2 + 173) * SCALE) + PAD * 2
HEIGHT = CHIP_H + PAD * 2

canvas = Image.new("RGBA", (WIDTH, HEIGHT), (0, 0, 0, 0))

yellow = Image.open(YELLOW).convert("RGBA").resize((CHIP_W, CHIP_H), Image.LANCZOS)
red = Image.open(RED).convert("RGBA").resize((CHIP_W, CHIP_H), Image.LANCZOS)

font = ImageFont.truetype(FONT, int(54.7 * SCALE))

TEXT_LIGHT = (255, 255, 255, 255)
TEXT_DARK = (93, 74, 74, 255)      # 预制体里 0.366/0.292/0.292

cx, cy = WIDTH / 2, HEIGHT / 2


def paste_chip(img, offset_x, text, color):
    x = int(cx + offset_x * SCALE - CHIP_W / 2)
    y = int(cy - CHIP_H / 2)
    canvas.alpha_composite(img, (x, y))

    draw = ImageDraw.Draw(canvas)
    box = draw.textbbox((0, 0), text, font=font)
    tw, th = box[2] - box[0], box[3] - box[1]
    draw.text((x + (CHIP_W - tw) / 2 - box[0], y + (CHIP_H - th) / 2 - box[1]), text, font=font, fill=color)


# 先画两侧黄色，再画中间红色（预制体里中间那张在上面）
for offset_x, text in OFFSETS:
    paste_chip(yellow, offset_x, text, TEXT_DARK)

paste_chip(red, 0, CENTER_TEXT, TEXT_LIGHT)

canvas.save(OUT)
print("saved", OUT, canvas.size)
