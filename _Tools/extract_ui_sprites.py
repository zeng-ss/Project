import UnityPy, os, re
from collections import Counter

ROOT = r"D:\ASUS\下载\AssetRipper_win_x64\temp\126c\c8ac8dcc\assets\bin\Data"
OUT = r"D:\ASUS\下载\AssetRipper_win_x64\temp\126c\_ui_png"

KEY = ("ui_", "panel", "popup", "dialog", "window", "btn", "button", "icon",
       "hud", "atlas", "bg_", "_bg", "frame", "screen", "bar", "coin", "star", "gift")

os.makedirs(OUT, exist_ok=True)

def is_ui(name):
    low = name.lower()
    return any(k in low for k in KEY)

saved = Counter()
skipped = 0
made = []

files = []
for dirpath, dirnames, filenames in os.walk(ROOT):
    dirnames[:] = [d for d in dirnames if d != "Managed"]
    for f in filenames:
        if f.endswith((".json", ".config", ".resource")):
            continue
        files.append(os.path.join(dirpath, f))
files.sort()

seen = set()
for fp in files:
    try:
        env = UnityPy.load(fp)
    except Exception:
        continue
    for o in env.objects:
        if o.type.name != "Sprite":
            continue
        try:
            name = o.peek_name()
        except Exception:
            continue
        if not name or not is_ui(name):
            continue
        if name in seen:
            continue
        seen.add(name)
        try:
            img = o.read().image
        except Exception:
            skipped += 1
            continue
        safe = re.sub(r'[\\/:*?"<>|]', "_", name)
        path = os.path.join(OUT, safe + ".png")
        n = 1
        while os.path.exists(path):
            path = os.path.join(OUT, f"{safe}_{n}.png")
            n += 1
        img.save(path)
        saved["png"] += 1
        made.append((name, img.size, path))

print("exported", saved["png"], "sprites, skipped", skipped)
print("dir:", OUT)
for name, size, path in made[:12]:
    print(" ", name, size)
