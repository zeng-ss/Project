import math
import os
import struct
import zlib

SIZE = 512
SS = 2  # 超采样
OUT = r"D:\Unity\casualframework\Project\Assets\Game\Sprites\Cup\StarPattern.png"


def star_polygon(cx, cy, outer, inner, points=5, rotation=-math.pi / 2):
    pts = []
    for i in range(points * 2):
        r = outer if i % 2 == 0 else inner
        a = rotation + i * math.pi / points
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts


def fill_polygon(mask, W, poly, value):
    """扫描线填充，mask 是 W*W 的 float 列表"""
    ys = [p[1] for p in poly]
    y0 = max(0, int(math.floor(min(ys))))
    y1 = min(W - 1, int(math.ceil(max(ys))))
    n = len(poly)
    for y in range(y0, y1 + 1):
        yc = y + 0.5
        xs = []
        for i in range(n):
            x1, y1p = poly[i]
            x2, y2p = poly[(i + 1) % n]
            if (y1p <= yc < y2p) or (y2p <= yc < y1p):
                t = (yc - y1p) / (y2p - y1p)
                xs.append(x1 + t * (x2 - x1))
        if not xs:
            continue
        xs.sort()
        for k in range(0, len(xs) - 1, 2):
            xa = max(0, int(round(xs[k])))
            xb = min(W - 1, int(round(xs[k + 1])))
            base = y * W
            for x in range(xa, xb):
                if value > mask[base + x]:
                    mask[base + x] = value


def main():
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    W = SIZE * SS
    mask = [0.0] * (W * W)

    # 一杯子展开面上：1 个大星 + 2 中星 + 2 小星 + 点缀
    layout = [
        (0.30, 0.34, 0.150, 1.00),
        (0.78, 0.70, 0.105, 0.85),
        (0.80, 0.20, 0.058, 0.75),
        (0.20, 0.82, 0.050, 0.75),
        (0.52, 0.56, 0.028, 0.55),
        (0.05, 0.55, 0.024, 0.55),
        (0.60, 0.06, 0.022, 0.55),
    ]

    for (fx, fy, r, alpha) in layout:
        cx, cy = fx * W, fy * W
        outer = r * W
        poly = star_polygon(cx, cy, outer, outer * 0.42)
        # 平铺：九宫格偏移
        for ox in (-W, 0, W):
            for oy in (-W, 0, W):
                shifted = [(x + ox, y + oy) for (x, y) in poly]
                if max(p[0] for p in shifted) < 0 or min(p[0] for p in shifted) > W:
                    continue
                if max(p[1] for p in shifted) < 0 or min(p[1] for p in shifted) > W:
                    continue
                fill_polygon(mask, W, shifted, alpha)

    rows = []
    for y in range(SIZE):
        row = bytearray()
        for x in range(SIZE):
            acc = 0.0
            for sy in range(SS):
                for sx in range(SS):
                    acc += mask[(y * SS + sy) * W + (x * SS + sx)]
            a = int(round(acc / (SS * SS) * 255))
            row += bytes((255, 255, 255, a))
        rows.append(bytes(row))

    raw = b''.join(b'\x00' + r for r in rows)

    def chunk(ctype, data):
        return (struct.pack('>I', len(data)) + ctype + data
                + struct.pack('>I', zlib.crc32(ctype + data) & 0xFFFFFFFF))

    png = b'\x89PNG\r\n\x1a\n'
    png += chunk(b'IHDR', struct.pack('>IIBBBBB', SIZE, SIZE, 8, 6, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(raw, 9))
    png += chunk(b'IEND', b'')
    with open(OUT, 'wb') as f:
        f.write(png)
    print('saved', OUT, SIZE)


if __name__ == '__main__':
    main()
