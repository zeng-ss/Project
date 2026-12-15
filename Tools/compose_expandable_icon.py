"""把 Play 模式渲染出的托盘+星星杯合成「新玩法预告」图标（350x253，淡紫描边 + 投影，风格对齐同系列图标）。"""
import sys, math
sys.path.insert(0, 'Tools')
from icon_postprocess import read_png, write_png

SRC = "Shots/icon_raw.png"
OUT = "Assets/Game/Sprites/CarSort/UI_Icon_Feature_ExpandableHolder.png"
PREVIEW = "Shots/icon_new_preview.png"

OUTLINE_COLOR_TOP = (233, 229, 255)
OUTLINE_COLOR_BOT = (205, 198, 246)
SHADOW_COLOR = (20, 14, 48)


def clamp(v, lo=0.0, hi=1.0):
    return lo if v < lo else (hi if v > hi else v)


def rotate_rgba(w, h, px, deg):
    """顺时针旋转 deg 度（图像坐标），双线性采样，预乘 alpha。"""
    rad = math.radians(deg)
    cos_a, sin_a = math.cos(rad), math.sin(rad)
    cx, cy = (w - 1) / 2.0, (h - 1) / 2.0
    # 旋转后尺寸
    nw = int(abs(w * cos_a) + abs(h * sin_a)) + 2
    nh = int(abs(w * sin_a) + abs(h * cos_a)) + 2
    ncx, ncy = (nw - 1) / 2.0, (nh - 1) / 2.0

    # 预乘
    pm = [0.0] * (w * h * 4)
    for i in range(w * h):
        a = px[i * 4 + 3] / 255.0
        pm[i * 4] = px[i * 4] * a
        pm[i * 4 + 1] = px[i * 4 + 1] * a
        pm[i * 4 + 2] = px[i * 4 + 2] * a
        pm[i * 4 + 3] = px[i * 4 + 3]

    out = bytearray(nw * nh * 4)
    for y in range(nh):
        for x in range(nw):
            dx, dy = x - ncx, y - ncy
            # 逆变换（顺时针旋转用 -deg）
            sx = dx * cos_a - dy * sin_a + cx
            sy = dx * sin_a + dy * cos_a + cy
            if sx < 0 or sy < 0 or sx > w - 1.001 or sy > h - 1.001:
                continue
            x0, y0 = int(sx), int(sy)
            fx, fy = sx - x0, sy - y0
            i00 = (y0 * w + x0) * 4
            i10 = i00 + 4
            i01 = i00 + w * 4
            i11 = i01 + 4
            acc = [0.0, 0.0, 0.0, 0.0]
            for k in range(4):
                v00, v10, v01, v11 = pm[i00 + k], pm[i10 + k], pm[i01 + k], pm[i11 + k]
                acc[k] = (v00 * (1 - fx) + v10 * fx) * (1 - fy) + (v01 * (1 - fx) + v11 * fx) * fy
            a = acc[3]
            d = (y * nw + x) * 4
            if a > 1:
                out[d] = min(255, int(acc[0] / a * 255.0 + 0.5))
                out[d + 1] = min(255, int(acc[1] / a * 255.0 + 0.5))
                out[d + 2] = min(255, int(acc[2] / a * 255.0 + 0.5))
            out[d + 3] = min(255, int(a + 0.5))
    return nw, nh, out


def bbox_of(w, h, px, th=8):
    minx, miny, maxx, maxy = w, h, -1, -1
    for y in range(h):
        row = y * w * 4
        for x in range(w):
            if px[row + x * 4 + 3] > th:
                if x < minx: minx = x
                if x > maxx: maxx = x
                if y < miny: miny = y
                if y > maxy: maxy = y
    return minx, miny, maxx, maxy


def crop(w, h, px, x0, y0, x1, y1):
    nw, nh = x1 - x0 + 1, y1 - y0 + 1
    out = bytearray(nw * nh * 4)
    for y in range(nh):
        s = ((y0 + y) * w + x0) * 4
        d = y * nw * 4
        out[d:d + nw * 4] = px[s:s + nw * 4]
    return nw, nh, out


def distance_transform(w, h, mask):
    """mask=1 表示物体内部；返回到最近物体像素的近似欧氏距离（chamfer）。"""
    INF = 1e9
    d = [0.0 if mask[i] else INF for i in range(w * h)]
    D1, D2 = 1.0, 1.41421356
    for y in range(h):
        base = y * w
        for x in range(w):
            i = base + x
            v = d[i]
            if v == 0:
                continue
            if x > 0:
                v = min(v, d[i - 1] + D1)
            if y > 0:
                v = min(v, d[i - w] + D1)
                if x > 0:
                    v = min(v, d[i - w - 1] + D2)
                if x < w - 1:
                    v = min(v, d[i - w + 1] + D2)
            d[i] = v
    for y in range(h - 1, -1, -1):
        base = y * w
        for x in range(w - 1, -1, -1):
            i = base + x
            v = d[i]
            if v == 0:
                continue
            if x < w - 1:
                v = min(v, d[i + 1] + D1)
            if y < h - 1:
                v = min(v, d[i + w] + D1)
                if x < w - 1:
                    v = min(v, d[i + w + 1] + D2)
                if x > 0:
                    v = min(v, d[i + w - 1] + D2)
            d[i] = v
    return d


def box_blur_alpha(w, h, a, rad):
    tmp = [0.0] * (w * h)
    for y in range(h):
        s = 0.0
        for x in range(-rad, rad + 1):
            if 0 <= x < w:
                s += a[y * w + x]
        for x in range(w):
            lo, hi = max(0, x - rad), min(w - 1, x + rad)
            tmp[y * w + x] = s / (hi - lo + 1)
            nx, ox = x + rad + 1, x - rad
            if nx < w: s += a[y * w + nx]
            if ox >= 0: s -= a[y * w + ox]
    out = [0.0] * (w * h)
    for x in range(w):
        s = 0.0
        for y in range(-rad, rad + 1):
            if 0 <= y < h:
                s += tmp[y * w + x]
        for y in range(h):
            lo, hi = max(0, y - rad), min(h - 1, y + rad)
            out[y * w + x] = s / (hi - lo + 1)
            ny, oy = y + rad + 1, y - rad
            if ny < h: s += tmp[ny * w + x]
            if oy >= 0: s -= tmp[oy * w + x]
    return out


SAT = 1.16
CONTRAST = 1.05


def grade(px, n):
    """提饱和 + 轻微对比，让星星杯橙色在缩略图里更跳。"""
    for i in range(n):
        a = px[i * 4 + 3]
        if a == 0:
            continue
        r, g, b = px[i * 4], px[i * 4 + 1], px[i * 4 + 2]
        lum = 0.299 * r + 0.587 * g + 0.114 * b
        r = lum + (r - lum) * SAT
        g = lum + (g - lum) * SAT
        b = lum + (b - lum) * SAT
        r = (r - 128) * CONTRAST + 128
        g = (g - 128) * CONTRAST + 128
        b = (b - 128) * CONTRAST + 128
        px[i * 4] = int(clamp(r, 0, 255) + 0.5)
        px[i * 4 + 1] = int(clamp(g, 0, 255) + 0.5)
        px[i * 4 + 2] = int(clamp(b, 0, 255) + 0.5)


def main():
    w, h, px = read_png(SRC)
    grade(px, w * h)
    x0, y0, x1, y1 = bbox_of(w, h, px)
    pad = 6
    x0, y0 = max(0, x0 - pad), max(0, y0 - pad)
    x1, y1 = min(w - 1, x1 + pad), min(h - 1, y1 + pad)
    w, h, px = crop(w, h, px, x0, y0, x1, y1)
    print("crop", w, h)

    # 竖着的托盘 → 顺时针转 62°，长边朝右上（原图标是左下→右上斜放）
    w, h, px = rotate_rgba(w, h, px, 62.0)
    x0, y0, x1, y1 = bbox_of(w, h, px)
    w, h, px = crop(w, h, px, max(0, x0 - 2), max(0, y0 - 2), min(w - 1, x1 + 2), min(h - 1, y1 + 2))
    print("rotated", w, h)

    # 描边：物体按比例定半径（内容宽 ~ 700 → 描边 ~22px）
    R = max(14.0, round(max(w, h) * 0.036))
    mask = [1 if px[i * 4 + 3] > 128 else 0 for i in range(w * h)]
    dist = distance_transform(w, h, mask)

    # 投影：外扩后的整体 alpha 做模糊
    union = [1.0 if dist[i] <= R * 0.75 else 0.0 for i in range(w * h)]
    shadow = box_blur_alpha(w, h, union, 12)
    off_x, off_y = 5, 11

    out = bytearray(w * h * 4)
    for y in range(h):
        t = y / max(1, h - 1)
        oc = [OUTLINE_COLOR_TOP[k] * (1 - t) + OUTLINE_COLOR_BOT[k] * t for k in range(3)]
        for x in range(w):
            i = y * w + x
            d = dist[i]
            r = g = b = 0.0
            a = 0.0

            # 投影
            sy, sx = y - off_y, x - off_x
            if 0 <= sy < h and 0 <= sx < w:
                sa = shadow[sy * w + sx] * 0.34
                if sa > 0.002:
                    r, g, b, a = SHADOW_COLOR[0], SHADOW_COLOR[1], SHADOW_COLOR[2], sa * 255.0

            # 描边
            if d <= R + 0.5:
                oa = clamp(R + 0.5 - d) * 255.0
                if oa > a:
                    r, g, b, a = oc[0], oc[1], oc[2], oa

            # 本体
            src_a = px[i * 4 + 3]
            if src_a > 0:
                fa = src_a / 255.0
                r = px[i * 4] * fa + r * (1 - fa)
                g = px[i * 4 + 1] * fa + g * (1 - fa)
                b = px[i * 4 + 2] * fa + b * (1 - fa)
                a = src_a + a * (1 - fa)

            out[i * 4] = int(clamp(r, 0, 255) + 0.5)
            out[i * 4 + 1] = int(clamp(g, 0, 255) + 0.5)
            out[i * 4 + 2] = int(clamp(b, 0, 255) + 0.5)
            out[i * 4 + 3] = int(clamp(a, 0, 255) + 0.5)

    # 裁到非空
    x0, y0, x1, y1 = bbox_of(w, h, out, 6)
    w2, h2, out2 = crop(w, h, out, x0, y0, x1, y1)
    print("composed", w2, h2)

    # 缩放进 350x253（留边，居中略偏上）
    TW, TH = 350, 253
    MARGIN = 7
    scale = min((TW - MARGIN * 2) / w2, (TH - MARGIN * 2) / h2)
    nw, nh = max(1, int(w2 * scale)), max(1, int(h2 * scale))
    final = bytearray(TW * TH * 4)
    ox, oy = (TW - nw) // 2, (TH - nh) // 2 - 1

    for y in range(nh):
        sy0 = y / scale
        sy1 = (y + 1) / scale
        for x in range(nw):
            sx0 = x / scale
            sx1 = (x + 1) / scale
            # 面积平均（预乘 alpha）
            ar = ag = ab = aa = wsum = 0.0
            iy0, iy1 = int(sy0), min(h2 - 1, int(math.ceil(sy1)) - 1)
            ix0, ix1 = int(sx0), min(w2 - 1, int(math.ceil(sx1)) - 1)
            for yy in range(iy0, iy1 + 1):
                cy0, cy1 = max(sy0, yy), min(sy1, yy + 1)
                wy = max(0.0, cy1 - cy0)
                if wy <= 0: continue
                for xx in range(ix0, ix1 + 1):
                    cx0, cx1 = max(sx0, xx), min(sx1, xx + 1)
                    wx = max(0.0, cx1 - cx0)
                    wgt = wx * wy
                    if wgt <= 0: continue
                    j = (yy * w2 + xx) * 4
                    a = out2[j + 3] / 255.0
                    ar += out2[j] * a * wgt
                    ag += out2[j + 1] * a * wgt
                    ab += out2[j + 2] * a * wgt
                    aa += a * wgt
                    wsum += wgt
            if aa > 0:
                d = ((oy + y) * TW + (ox + x)) * 4
                final[d] = min(255, int(ar / aa + 0.5))
                final[d + 1] = min(255, int(ag / aa + 0.5))
                final[d + 2] = min(255, int(ab / aa + 0.5))
                final[d + 3] = min(255, int(aa / max(1e-6, wsum) * 255.0 + 0.5))

    write_png(OUT, TW, TH, final)
    # 预览（米色底 + 旁边放原图对比）
    import shutil
    shutil.copyfile(OUT, PREVIEW)
    print("done ->", OUT)


if __name__ == "__main__":
    main()
