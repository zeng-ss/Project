"""宝箱奖励预览条：奶油圆角底 + 指向宝箱的小箭头。"""
import os
from PIL import Image, ImageDraw

SS = 4
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
                   "Assets", "Resources", "Activity")


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def vgrad(size, top, bottom):
    w, h = size
    img = Image.new("RGBA", (1, h))
    px = img.load()
    for y in range(h):
        px[0, y] = lerp(top, bottom, y / max(1, h - 1))
    return img.resize((w, h), Image.BILINEAR)


def rounded(size, radius, top, bottom, border, border_w, gloss=None):
    w, h = size
    sw, sh = w * SS, h * SS
    mask = Image.new("L", (sw, sh), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, sw - 1, sh - 1], radius=radius * SS, fill=255)
    canvas = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
    canvas.paste(vgrad((sw, sh), top, bottom), (0, 0), mask)
    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle([0, 0, sw - 1, sh - 1], radius=radius * SS, outline=border, width=border_w * SS)
    if gloss:
        layer = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
        ImageDraw.Draw(layer).rounded_rectangle(
            [18 * SS, 12 * SS, sw - 18 * SS, 56 * SS], radius=24 * SS, fill=gloss)
        canvas = Image.alpha_composite(canvas, layer)
    return canvas.resize((w, h), Image.LANCZOS)


def make_bg():
    img = rounded((600, 170), 48,
                  (255, 250, 240, 255), (255, 233, 204, 255),
                  (143, 90, 42, 255), 5, gloss=(255, 255, 255, 70))
    img.save(os.path.join(OUT, "reward_preview_bg.png"))
    print("reward_preview_bg.png", img.size)


def make_arrow():
    w, h = 48, 30
    sw, sh = w * SS, h * SS
    canvas = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
    d = ImageDraw.Draw(canvas)
    outer = [(2, 2), (46, 2), (24, 28)]
    inner = [(9, 6), (39, 6), (24, 23)]
    d.polygon([(x * SS, y * SS) for x, y in outer], fill=(143, 90, 42, 255))
    d.polygon([(x * SS, y * SS) for x, y in inner], fill=(255, 244, 226, 255))
    img = canvas.resize((w, h), Image.LANCZOS)
    img.save(os.path.join(OUT, "reward_preview_arrow.png"))
    print("reward_preview_arrow.png", img.size)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    make_bg()
    make_arrow()
