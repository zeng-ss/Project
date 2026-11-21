from PIL import Image, ImageFilter, ImageEnhance
import os, shutil

SRC = r"D:\Unity\casualframework\Project\Assets\Game\Sprites\Item\Side_Top.png"
BACKUP = r"D:\Unity\casualframework\Project\_Tools\Side_Top_backup.png"
OUT = SRC

if not os.path.exists(BACKUP):
    shutil.copyfile(SRC, BACKUP)
    print("backup ->", BACKUP)

helmet = Image.open(BACKUP).convert("RGBA")
# 放大到 512 画布内，留出光晕空间
target = 380
scale = target / max(helmet.size)
helmet = helmet.resize((int(helmet.width * scale), int(helmet.height * scale)), Image.LANCZOS)

SIZE = 512
canvas = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))

# ---- 背景：暖金色径向光 ----
bg = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
import math
cx = cy = SIZE / 2
r_max = SIZE / 2 - 6
px = bg.load()
for y in range(SIZE):
    for x in range(SIZE):
        d = math.hypot(x - cx, y - cy) / r_max
        if d >= 1.0:
            continue
        # 实心金色圆盘 + 外圈渐隐
        t = d
        if t < 0.86:
            k = t / 0.44
            r = 255
            g = int(250 - 34 * k)
            b = int(214 - 96 * k)
            a = 255
        elif t < 0.98:
            k = (t - 0.86) / 0.12
            r = 255
            g = int(216 - 40 * k)
            b = int(118 - 60 * k)
            a = int(255 * (1 - k) ** 0.7)
        else:
            k = (t - 0.98) / 0.02
            r = 255
            g = 156
            b = 48
            a = int(200 * (1 - k))
        px[x, y] = (r, g, b, a)
bg = bg.filter(ImageFilter.GaussianBlur(2))
canvas.alpha_composite(bg)

# ---- 背景外圈：柔和光圈 ----
ring = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
rp = ring.load()
for y in range(SIZE):
    for x in range(SIZE):
        d = math.hypot(x - cx, y - cy) / r_max
        if 0.52 < d < 0.92:
            k = (d - 0.52) / 0.4
            a = int(150 * (1 - abs(k - 0.5) * 2) ** 2)
            if a > 0:
                rp[x, y] = (255, 226, 150, a)
canvas.alpha_composite(ring.filter(ImageFilter.GaussianBlur(14)))

# ---- 提亮头盔 ----
helmet = ImageEnhance.Brightness(helmet).enhance(1.16)
helmet = ImageEnhance.Color(helmet).enhance(1.18)
helmet = ImageEnhance.Contrast(helmet).enhance(1.04)

# 外发光：用头盔 alpha 做一层暖白光
glow = Image.new("RGBA", helmet.size, (255, 240, 190, 0))
glow.putalpha(helmet.getchannel("A"))
glow = glow.filter(ImageFilter.GaussianBlur(16))

ox = int((SIZE - helmet.width) / 2)
oy = int((SIZE - helmet.height) / 2) + 6

canvas.alpha_composite(glow, (ox, oy))

# 投影
shadow = Image.new("RGBA", helmet.size, (120, 60, 10, 0))
shadow.putalpha(helmet.getchannel("A").point(lambda v: int(v * 0.55)))
shadow = shadow.filter(ImageFilter.GaussianBlur(12))
canvas.alpha_composite(shadow, (ox, oy + 16))

canvas.alpha_composite(helmet, (ox, oy))

canvas.save(OUT)
print("saved", OUT, canvas.size)
