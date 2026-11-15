"""七日登录面板美术：奶油外框 + 棕色板 + 橙色标题带 + 卡片 + 绿勾。"""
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


def shape(size, radius, top, bottom=None, border=None, border_w=0, inner=None, inner_w=0):
    w, h = size
    sw, sh = w * SS, h * SS
    mask = Image.new("L", (sw, sh), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, sw - 1, sh - 1], radius=radius * SS, fill=255)

    grad = vgrad((sw, sh), top, bottom or top)
    canvas = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
    canvas.paste(grad, (0, 0), mask)

    d = ImageDraw.Draw(canvas)
    if border:
        d.rounded_rectangle([0, 0, sw - 1, sh - 1], radius=radius * SS, outline=border, width=max(1, border_w * SS))
    if inner:
        inset = border_w * SS + 2 * SS
        d.rounded_rectangle([inset, inset, sw - 1 - inset, sh - 1 - inset],
                            radius=max(1, radius * SS - inset), outline=inner, width=max(1, inner_w * SS))
    return canvas.resize((w, h), Image.LANCZOS)



def add_gloss(canvas, box, radius, color):
    """PIL 的 draw 不做 alpha 混合，高光要单独叠一层。"""
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(layer).rounded_rectangle(box, radius=radius, fill=color)
    return Image.alpha_composite(canvas, layer)


def save(img, name):
    path = os.path.join(OUT, name)
    img.save(path)
    print(name, img.size)


# ---------------------------------------------------------------- 面板底
def make_bg():
    w, h = 900, 1240
    base = shape((w, h), 66, (255, 249, 238, 255), (255, 233, 202, 255),
                 border=(226, 168, 94, 255), border_w=6)
    # 内层棕色板
    iw, ih = 806, 1116
    inner = shape((iw, ih), 50, (198, 133, 78, 255), (163, 96, 46, 255),
                  border=(143, 79, 34, 255), border_w=4,
                  inner=(255, 214, 160, 60), inner_w=3)
    base.alpha_composite(inner, ((w - iw) // 2, (h - ih) // 2))
    save(base, "seven_bg.png")


# ---------------------------------------------------------------- 标题带
def make_header():
    w, h = 880, 200
    img = shape((w, h), 46, (255, 183, 78, 255), (238, 132, 22, 255),
                border=(180, 83, 15, 255), border_w=6,
                inner=(255, 226, 173, 160), inner_w=4)
    img = add_gloss(img, [30, 16, w - 30, 74], 26, (255, 219, 156, 55))
    save(img, "seven_header.png")


# ---------------------------------------------------------------- 普通卡片
def make_card():
    w, h = 260, 240
    img = shape((w, h), 40, (211, 152, 99, 255), (181, 116, 63, 255),
                border=(236, 185, 137, 110), border_w=4)
    img = add_gloss(img, [14, 12, w - 14, 54], 20, (255, 226, 190, 38))
    save(img, "seven_card.png")


# ---------------------------------------------------------------- 高亮卡片
def make_card_active():
    w, h = 260, 240
    img = shape((w, h), 40, (255, 226, 143, 255), (255, 190, 66, 255),
                border=(255, 247, 208, 255), border_w=7,
                inner=(255, 175, 28, 200), inner_w=4)
    img = add_gloss(img, [20, 18, w - 20, 62], 22, (255, 255, 232, 90))
    save(img, "seven_card_active.png")


# ---------------------------------------------------------------- 绿勾
def make_check():
    w = h = 160
    sw = w * SS
    canvas = Image.new("RGBA", (sw, sw), (0, 0, 0, 0))
    d = ImageDraw.Draw(canvas)

    outer = [(0.09, 0.50), (0.27, 0.33), (0.43, 0.48), (0.72, 0.14),
             (0.92, 0.32), (0.43, 0.89)]
    inner = [(0.15, 0.50), (0.28, 0.40), (0.43, 0.55), (0.71, 0.23),
             (0.85, 0.33), (0.43, 0.79)]

    d.polygon([(x * sw, y * sw) for x, y in outer], fill=(255, 255, 255, 255))

    # 渐变直接贴进多边形蒙版，PIL 的 polygon 不做 alpha 混合
    body = Image.new("L", (sw, sw), 0)
    ImageDraw.Draw(body).polygon([(x * sw, y * sw) for x, y in inner], fill=255)
    grad = vgrad((sw, sw), (124, 216, 69, 255), (66, 160, 26, 255))
    canvas.paste(grad, (0, 0), body)
    save(canvas.resize((w, h), Image.LANCZOS), "seven_check.png")


# ---------------------------------------------------------------- Day7 横幅
def make_day7():
    w, h = 820, 230
    img = shape((w, h), 42, (250, 176, 66, 255), (224, 122, 16, 255),
                border=(255, 217, 138, 255), border_w=5,
                inner=(180, 90, 12, 120), inner_w=3)
    img = add_gloss(img, [22, 16, w - 22, 66], 22, (255, 232, 178, 60))
    save(img, "seven_day7.png")


# ---------------------------------------------------------------- Day7 奖励槽
def make_slot():
    w = h = 130
    img = shape((w, h), 34, (206, 124, 30, 255), (175, 93, 14, 255),
                border=(247, 193, 106, 255), border_w=3)
    save(img, "seven_slot.png")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    make_bg()
    make_header()
    make_card()
    make_card_active()
    make_check()
    make_day7()
    make_slot()
