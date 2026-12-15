"""生成星星杯顶部奶泡贴图 MilkFoam_Star.png。

结构与 MilkFoam_Heart.png 一致（alpha 通道决定形状）：
  - 外圈：不透明的奶泡环（r 约 0.58~0.98）
  - 中间：纯白星星（alpha 255，柔边）
  - 圆环/内部有很淡的同心圆纹路
"""
import sys, math
sys.path.insert(0, 'Tools')
from icon_postprocess import write_png

S = 1254
cx, cy = S * 0.5, S * 0.535
outer = S * 0.275
inner = outer * 0.42
pts = []
for i in range(10):
    ang = -math.pi / 2 + i * (math.pi / 5)
    r = outer if i % 2 == 0 else inner
    pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))


def inside_star(x, y):
    n = len(pts)
    c = False
    j = n - 1
    for i in range(n):
        xi, yi = pts[i]
        xj, yj = pts[j]
        if ((yi > y) != (yj > y)) and (x < (xj - xi) * (y - yi) / (yj - yi) + xi):
            c = not c
        j = i
    return c


W = S
star = [0.0] * (W * W)
SS = 3
for y in range(W):
    if abs(y - cy) > outer + 6:
        continue
    for x in range(W):
        if abs(x - cx) > outer + 6:
            continue
        cnt = 0
        for sy in range(SS):
            for sx in range(SS):
                if inside_star(x + (sx + 0.5) / SS - 0.5, y + (sy + 0.5) / SS - 0.5):
                    cnt += 1
        if cnt:
            star[y * W + x] = cnt / (SS * SS)


def box_blur(src, rad):
    dst = [0.0] * len(src)
    for y in range(W):
        s = 0.0
        for x in range(-rad, rad + 1):
            if 0 <= x < W:
                s += src[y * W + x]
        for x in range(W):
            lo = max(0, x - rad)
            hi = min(W - 1, x + rad)
            dst[y * W + x] = s / (hi - lo + 1)
            nx = x + rad + 1
            if nx < W:
                s += src[y * W + nx]
            ox = x - rad
            if ox >= 0:
                s -= src[y * W + ox]
    out = [0.0] * len(src)
    for x in range(W):
        s = 0.0
        for y in range(-rad, rad + 1):
            if 0 <= y < W:
                s += dst[y * W + x]
        for y in range(W):
            lo = max(0, y - rad)
            hi = min(W - 1, y + rad)
            out[y * W + x] = s / (hi - lo + 1)
            ny = y + rad + 1
            if ny < W:
                s += dst[ny * W + x]
            oy = y - rad
            if oy >= 0:
                s -= dst[oy * W + x]
    return out


for _ in range(3):
    star = box_blur(star, 4)


def smooth(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


buf = bytearray(W * W * 4)
R0 = S * 0.5
for y in range(W):
    for x in range(W):
        r = math.hypot(x - S * 0.5, y - S * 0.5) / R0  # 以贴图中心算圆盘半径

        # 外圈奶泡环
        ring_in = smooth(0.50, 0.60, r) * (1.0 - smooth(0.93, 1.0, r))
        ring = ring_in * 0.82

        # 内圈淡淡的同心纹路（只在环内侧到中心之间）
        ripple = 0.0
        if r < 0.62:
            ripple = (0.5 + 0.5 * math.sin(r * 46.0)) * 0.10 * (1.0 - smooth(0.52, 0.62, r))

        a = max(ring, ripple, star[y * W + x])

        # 颜色：奶泡白，圆心区域略灰让星星更亮（对比）
        v = 255.0
        if star[y * W + x] < 0.5 and r < 0.58:
            v = 236.0
        i = (y * W + x) * 4
        buf[i] = int(v)
        buf[i + 1] = int(v)
        buf[i + 2] = int(v)
        buf[i + 3] = int(255 * max(0.0, min(1.0, a)))

write_png("Assets/Texture2D/CupTexture/MilkFoam_Star.png", W, W, buf)

# 预览：alpha 灰度图
sc = 3
Wp = W // sc
cv = bytearray(Wp * Wp * 4)
for j in range(Wp):
    for i in range(Wp):
        s = ((j * sc) * W + i * sc) * 4
        al = buf[s + 3]
        d = (j * Wp + i) * 4
        cv[d] = al
        cv[d + 1] = al
        cv[d + 2] = al
        cv[d + 3] = 255
write_png("Shots/foam_star_alpha.png", Wp, Wp, cv)
print("ok")
