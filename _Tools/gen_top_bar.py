"""生成顶部横条（头盔连赢活动）用的 UI 素材：底条、进度条填充、头盔底座圆环。"""

from PIL import Image, ImageDraw, ImageFilter

OUT = "Assets/Resources/Activity/"

NAVY = (26, 44, 88, 255)
NAVY_LIGHT = (44, 70, 128, 255)
GOLD = (242, 190, 74, 255)
GOLD_DARK = (168, 110, 30, 255)
CREAM = (255, 246, 224, 255)


def rounded(size, radius, fill):
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    ImageDraw.Draw(img).rounded_rectangle([0, 0, size[0] - 1, size[1] - 1], radius=radius, fill=fill)
    return img


def make_bar_bg(w=320, h=110, radius=52):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    # 外描边（深棕）+ 金边
    d.rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=GOLD_DARK)
    d.rounded_rectangle([3, 3, w - 4, h - 4], radius=radius - 3, fill=GOLD)

    # 内层深蓝，顶部带一点高光
    inset = 9
    d.rounded_rectangle([inset, inset, w - inset - 1, h - inset - 1], radius=radius - inset, fill=NAVY)
    d.rounded_rectangle([inset + 4, inset + 3, w - inset - 5, h // 2], radius=(h // 2 - inset) // 2,
                        fill=NAVY_LIGHT)

    # 内部再压一层，让边缘有厚度感
    d.rounded_rectangle([inset + 4, inset + 4, w - inset - 5, h - inset - 5], radius=radius - inset - 4,
                        outline=(12, 24, 52, 255), width=2)
    return img


def make_bar_fill(w=320, h=110, radius=52):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=(245, 166, 35, 255))
    d.rounded_rectangle([2, 2, w - 3, h - 3], radius=radius - 2, fill=(255, 205, 90, 255))
    # 上半部分高光
    d.rounded_rectangle([4, 4, w - 5, h // 2], radius=(h // 2 - 4) // 2, fill=(255, 230, 150, 255))
    return img


def make_icon_ring(size=120):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([0, 0, size - 1, size - 1], fill=GOLD_DARK)
    d.ellipse([4, 4, size - 5, size - 5], fill=GOLD)
    d.ellipse([10, 10, size - 11, size - 11], fill=CREAM)
    return img


def glow(size=160):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([0, 0, size - 1, size - 1], fill=(255, 236, 170, 200))
    return img.filter(ImageFilter.GaussianBlur(18))


if __name__ == "__main__":
    make_bar_bg().save(OUT + "top_bar_bg.png")
    make_bar_fill().save(OUT + "top_bar_fill.png")
    make_icon_ring().save(OUT + "top_icon_ring.png")
    glow().save(OUT + "top_glow.png")
    print("done")
