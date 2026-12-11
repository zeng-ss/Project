import struct
import sys
import zlib
import os


def read_png(path):
    with open(path, 'rb') as f:
        data = f.read()
    assert data[:8] == b'\x89PNG\r\n\x1a\n', 'not a png'
    pos = 8
    idat = b''
    w = h = bitdepth = colortype = interlace = None
    while pos < len(data):
        length = struct.unpack('>I', data[pos:pos + 4])[0]
        ctype = data[pos + 4:pos + 8]
        chunk = data[pos + 8:pos + 8 + length]
        pos += 12 + length
        if ctype == b'IHDR':
            w, h, bitdepth, colortype, comp, filt, interlace = struct.unpack('>IIBBBBB', chunk)
        elif ctype == b'IDAT':
            idat += chunk
        elif ctype == b'IEND':
            break
    assert bitdepth == 8 and interlace == 0, (bitdepth, interlace)
    channels = {0: 1, 2: 3, 4: 2, 6: 4}[colortype]
    raw = zlib.decompress(idat)
    stride = w * channels
    out = bytearray(w * h * 4)
    prev = bytearray(stride)
    p = 0
    for y in range(h):
        f = raw[p]
        p += 1
        line = bytearray(raw[p:p + stride])
        p += stride
        if f == 1:
            for i in range(channels, stride):
                line[i] = (line[i] + line[i - channels]) & 0xFF
        elif f == 2:
            for i in range(stride):
                line[i] = (line[i] + prev[i]) & 0xFF
        elif f == 3:
            for i in range(stride):
                left = line[i - channels] if i >= channels else 0
                line[i] = (line[i] + ((left + prev[i]) >> 1)) & 0xFF
        elif f == 4:
            for i in range(stride):
                a = line[i - channels] if i >= channels else 0
                b = prev[i]
                c = prev[i - channels] if i >= channels else 0
                pa = abs(b - c)
                pb = abs(a - c)
                pc = abs(a + b - 2 * c)
                if pa <= pb and pa <= pc:
                    pr = a
                elif pb <= pc:
                    pr = b
                else:
                    pr = c
                line[i] = (line[i] + pr) & 0xFF
        base = y * w * 4
        if channels == 4:
            out[base:base + w * 4] = line
        elif channels == 3:
            for x in range(w):
                out[base + x * 4] = line[x * 3]
                out[base + x * 4 + 1] = line[x * 3 + 1]
                out[base + x * 4 + 2] = line[x * 3 + 2]
                out[base + x * 4 + 3] = 255
        elif channels == 1:
            for x in range(w):
                v = line[x]
                out[base + x * 4] = v
                out[base + x * 4 + 1] = v
                out[base + x * 4 + 2] = v
                out[base + x * 4 + 3] = 255
        else:
            raise ValueError('unsupported channels')
        prev = line
    return w, h, out


def write_png(path, w, h, rgba):
    raw = bytearray()
    stride = w * 4
    for y in range(h):
        raw.append(0)
        raw.extend(rgba[y * stride:(y + 1) * stride])

    def chunk(ctype, data):
        return (struct.pack('>I', len(data)) + ctype + data
                + struct.pack('>I', zlib.crc32(ctype + data) & 0xFFFFFFFF))

    ihdr = struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', ihdr)
    png += chunk(b'IDAT', zlib.compress(bytes(raw), 9)) + chunk(b'IEND', b'')
    with open(path, 'wb') as f:
        f.write(png)


def trim_box(w, h, rgba, threshold=16):
    minx, miny, maxx, maxy = w, h, -1, -1
    for y in range(h):
        base = y * w * 4
        for x in range(w):
            if rgba[base + x * 4 + 3] > threshold:
                if x < minx:
                    minx = x
                if x > maxx:
                    maxx = x
                if y < miny:
                    miny = y
                if y > maxy:
                    maxy = y
    return minx, miny, maxx, maxy


def resize(cw, ch, rgba, ow, oh):
    out = bytearray(ow * oh * 4)
    for y in range(oh):
        sy0 = int(y * ch / oh)
        sy1 = max(sy0 + 1, int((y + 1) * ch / oh))
        for x in range(ow):
            sx0 = int(x * cw / ow)
            sx1 = max(sx0 + 1, int((x + 1) * cw / ow))
            sr = sg = sb = sa = 0.0
            n = 0
            for yy in range(sy0, min(sy1, ch)):
                base = yy * cw * 4
                for xx in range(sx0, min(sx1, cw)):
                    i = base + xx * 4
                    a = rgba[i + 3] / 255.0
                    sr += rgba[i] * a
                    sg += rgba[i + 1] * a
                    sb += rgba[i + 2] * a
                    sa += a
                    n += 1
            o = (y * ow + x) * 4
            if sa > 1e-6:
                out[o] = min(255, int(sr / sa + 0.5))
                out[o + 1] = min(255, int(sg / sa + 0.5))
                out[o + 2] = min(255, int(sb / sa + 0.5))
                out[o + 3] = min(255, int(sa / n * 255 + 0.5))
            else:
                out[o] = out[o + 1] = out[o + 2] = 0
                out[o + 3] = 0
    return out


def main():
    jobs = [
        (r'D:\Unity\casualframework\Project\IconRaw\Game_UI_feature_icon_in_glossy_2026-12-11T07-02-07.png',
         'UI_Icon_Feature_FrozenCup.png'),
        (r'D:\Unity\casualframework\Project\IconRaw\Game_UI_feature_icon_in_glossy_2026-12-11T07-02-33.png',
         'UI_Icon_Feature_PadlockCup.png'),
        (r'D:\Unity\casualframework\Project\IconRaw\Game_UI_feature_icon_in_glossy_2026-12-11T07-03-03.png',
         'UI_Icon_Feature_TunnelCup.png'),
    ]
    out_dir = r'D:\Unity\casualframework\Project\Assets\Game\Sprites\CarSort'
    target = 350
    pad = 6
    for src, name in jobs:
        w, h, rgba = read_png(src)
        minx, miny, maxx, maxy = trim_box(w, h, rgba)
        x0 = max(0, minx - pad)
        y0 = max(0, miny - pad)
        x1 = min(w, maxx + 1 + pad)
        y1 = min(h, maxy + 1 + pad)
        cw, ch = x1 - x0, y1 - y0
        scale = min(1.0, target / float(max(cw, ch)))
        ow, oh = max(1, int(round(cw * scale))), max(1, int(round(ch * scale)))
        cropped = bytearray(cw * ch * 4)
        for y in range(ch):
            s = ((y + y0) * w + x0) * 4
            cropped[y * cw * 4:(y + 1) * cw * 4] = rgba[s:s + cw * 4]
        scaled = resize(cw, ch, cropped, ow, oh)
        out_path = os.path.join(out_dir, name)
        write_png(out_path, ow, oh, scaled)
        print('{0}  {1}x{2}  (crop {3}x{4} from {5}x{6})'.format(name, ow, oh, cw, ch, w, h))


if __name__ == '__main__':
    main()
