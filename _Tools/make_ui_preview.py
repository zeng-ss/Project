import os
from PIL import Image, ImageDraw, ImageFont

SRC = r"D:\ASUS\下载\AssetRipper_win_x64\temp\126c\_ui_png"
OUT = r"D:\ASUS\下载\AssetRipper_win_x64\temp\126c\_ui_preview.png"

files = [f for f in os.listdir(SRC) if f.lower().endswith(".png")]
items = []
for f in files:
    im = Image.open(os.path.join(SRC, f)).convert("RGBA")
    items.append((im.size[0] * im.size[1], f, im))
items.sort(key=lambda x: -x[0])

cols, rows, cell = 8, 7, 150
pad = 6
label_h = 16
sheet = Image.new("RGB", (cols * cell, rows * (cell + label_h)), "white")
draw = ImageDraw.Draw(sheet)
try:
    font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 10)
except Exception:
    font = ImageFont.load_default()

for i, (_, name, im) in enumerate(items[: cols * rows]):
    r, c = divmod(i, cols)
    box = cell - pad * 2
    scale = min(box / im.width, box / im.height, 1.0)
    w, h = max(1, int(im.width * scale)), max(1, int(im.height * scale))
    thumb = im.resize((w, h), Image.LANCZOS)
    x = c * cell + (cell - w) // 2
    y = r * (cell + label_h) + pad + (box - h) // 2
    sheet.paste(thumb, (x, y), thumb)
    label = os.path.splitext(name)[0]
    if len(label) > 22:
        label = label[:21] + "…"
    draw.text((c * cell + 3, r * (cell + label_h) + cell), label, fill=(40, 40, 40), font=font)

sheet.save(OUT)
print("saved", OUT, sheet.size, "sprites:", len(items))
