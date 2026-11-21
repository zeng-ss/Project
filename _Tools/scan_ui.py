import UnityPy, os, json, time
from collections import Counter, defaultdict

ROOT = r"D:\ASUS\下载\AssetRipper_win_x64\temp\126c\c8ac8dcc\assets\bin\Data"
OUT = r"D:\ASUS\下载\AssetRipper_win_x64\temp\126c\_ui_scan.txt"

skip_dirs = {"Managed"}
files = []
for dirpath, dirnames, filenames in os.walk(ROOT):
    dirnames[:] = [d for d in dirnames if d not in skip_dirs]
    for f in filenames:
        if f.endswith((".json", ".config", ".resource")):
            continue
        files.append(os.path.join(dirpath, f))
files.sort()

types = Counter()
uniq = {"Sprite": set(), "Texture2D": set(), "GameObject": set(), "MonoBehaviour": set()}
owner = defaultdict(set)          # asset name -> files
errors = []
t0 = time.time()

for fp in files:
    try:
        env = UnityPy.load(fp)
    except Exception as e:
        errors.append((os.path.basename(fp), str(e)[:50]))
        continue
    rel = os.path.relpath(fp, ROOT)
    for o in env.objects:
        t = o.type.name
        types[t] += 1
        if t not in uniq:
            continue
        try:
            n = o.peek_name()
        except Exception:
            continue
        if not n:
            continue
        uniq[t].add(n)
        owner[n].add(rel)

def ui(name):
    low = name.lower()
    return any(k in low for k in ("ui_", "panel", "popup", "dialog", "window", "btn", "button",
                                  "icon", "hud", "atlas", "bg_", "_bg", "frame", "screen"))

lines = []
lines.append(f"扫描文件 {len(files)} 个，用时 {time.time()-t0:.1f}s，解析失败 {len(errors)}")
lines.append("对象类型统计: " + ", ".join(f"{k}={v}" for k, v in types.most_common(12)))
for t in ("Sprite", "Texture2D", "GameObject", "MonoBehaviour"):
    names = uniq[t]
    hits = [n for n in names if ui(n)]
    lines.append(f"{t}: 去重 {len(names)} 个，其中 UI 相关 {len(hits)} 个")
    lines.append("   样例: " + ", ".join(sorted(hits)[:18]))

# 找出带 "panel/dialog/popup/window/screen" 的预制体/对象，通常是整屏界面
screens = sorted(n for n in uniq["GameObject"]
                 if any(k in n.lower() for k in ("panel", "dialog", "popup", "window", "screen", "form")))
lines.append("\n界面类 GameObject（前 60）: " + ", ".join(screens[:60]))

# 列出包含 UI 名字的 Addressables 包（32 位哈希名，非 sharedassets/level）
bundle_ui = defaultdict(list)
for n, fs in owner.items():
    if not ui(n):
        continue
    for f in fs:
        base = os.path.basename(f)
        if len(base) == 32 and all(c in "0123456789abcdef" for c in base):
            bundle_ui[base].append(n)

lines.append(f"\n含 UI 资源的独立 bundle: {len(bundle_ui)} 个")
for b, names in sorted(bundle_ui.items(), key=lambda kv: -len(kv[1]))[:15]:
    lines.append(f"  {b}: {len(names)} 个 -> {sorted(set(names))[:6]}")

with open(OUT, "w", encoding="utf-8") as f:
    f.write("\n".join(lines))
print("\n".join(lines))
