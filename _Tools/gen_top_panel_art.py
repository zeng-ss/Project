"""生成顶部活动面板用的补充素材：锁、勾、阶段圆、深蓝底。"""

from PIL import Image, ImageDraw

OUT = "Assets/Resources/Activity/"

GOLD = (242, 190, 74, 255)
GOLD_DARK = (168, 110, 30, 255)
NAVY = (26, 44, 88, 255)
BLUE = (58, 132, 226, 255)
BLUE_LIGHT = (108, 176, 246, 255)
GREEN = (86, 190, 80, 255)
GREEN_LIGHT = (140, 226, 122, 255)
WHITE = (255, 255, 255, 255)


def circle(size, fill, ring, ring_w=6):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([0, 0, size - 1, size - 1], fill=ring)
    d.ellipse([ring_w, ring_w, size - 1 - ring_w, size - 1 - ring_w], fill=fill)
    return img


def make_lock(w=72, h=84):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # 锁梁
    d.arc([14, 2, w - 14, 52], start=180, end=360, fill=GOLD_DARK, width=14)
    d.arc([18, 5, w - 18, 48], start=180, end=360, fill=GOLD, width=8)
    # 锁体
    d.rounded_rectangle([4, 36, w - 5, h - 1], radius=14, fill=GOLD_DARK)
    d.rounded_rectangle([7, 39, w - 8, h - 4], radius=12, fill=GOLD)
    # 钥匙孔
    d.ellipse([w // 2 - 7, 52, w // 2 + 7, 66], fill=(120, 74, 16, 255))
    d.rectangle([w // 2 - 4, 60, w // 2 + 4, 74], fill=(120, 74, 16, 255))
    return img


def make_check(size=96):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([0, 0, size - 1, size - 1], fill=GREEN)
    d.ellipse([6, 6, size - 7, size - 7], fill=GREEN_LIGHT)
    d.line([(26, 50), (43, 68), (72, 32)], fill=WHITE, width=11, joint="curve")
    return img


def make_panel_bg(w=300, h=300, radius=56, border=60):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=GOLD_DARK)
    d.rounded_rectangle([4, 4, w - 5, h - 5], radius=radius - 4, fill=GOLD)
    d.rounded_rectangle([border // 3, border // 3, w - border // 3 - 1, h - border // 3 - 1],
                        radius=radius - border // 3, fill=(24, 42, 96, 255))
    return img


if __name__ == "__main__":
    circle(96, BLUE, BLUE_LIGHT).save(OUT + "top_circle_blue.png")
    circle(96, GREEN, GREEN_LIGHT).save(OUT + "top_circle_green.png")
    make_lock().save(OUT + "top_lock.png")
    make_check().save(OUT + "top_check.png")
    make_panel_bg().save(OUT + "top_panel_bg.png")
    print("done")
