import re

PATH = r"D:\Unity\casualframework\Project\Assets\Game\Prefabs\HomeTopBar\HomeTopBar.prefab"
text = open(PATH, encoding="utf-8").read()
docs = text.split("--- !u!")
objs = {}
for d in docs[1:]:
    m = re.match(r"(\d+) &(\d+)", d)
    if m:
        objs[m.group(2)] = (m.group(1), d[m.end():])

def field(body, key):
    m = re.search(rf"^\s*{key}: (.*)$", body, re.M)
    return m.group(1).strip() if m else None

names, comps = {}, {}
for fid, (cls, body) in objs.items():
    if cls == "1":
        names[fid] = field(body, "m_Name")
        comps[fid] = re.findall(r"component: \{fileID: (\d+)\}", body)

for go, name in names.items():
    if name not in ("Bar", "Fill", "Strip", "Slot0", "Reward", "Time", "time", "Helmet", "CountTxt", "Frame"):
        continue
    print("==", name)
    for c in comps.get(go, []):
        if c not in objs:
            continue
        cls, body = objs[c]
        info = []
        if cls == "114":
            info.append("script=" + (field(body, "m_Script") or ""))
            for k in ("m_Enabled", "m_Sprite", "m_Type", "m_FillAmount", "m_FillMethod", "m_Color", "m_RaycastTarget"):
                v = field(body, k)
                if v:
                    info.append(f"{k}={v}")
        elif cls == "222":
            info.append("CanvasRenderer")
        elif cls == "225":
            info.append("CanvasGroup alpha=" + (field(body, "m_Alpha") or ""))
        elif cls == "331":
            info.append("CanvasGroup?")
        elif cls == "65":
            info.append("RectMask2D")
        elif cls == "21":
            info.append("Mask showMask=" + (field(body, "m_ShowMaskGraphic") or ""))
        elif cls == "210":
            info.append("SortingGroup")
        else:
            info.append("cls" + cls)
        print("   ", ", ".join(info))
