import re, sys

PATH = r"D:\Unity\casualframework\Project\Assets\Game\Prefabs\HomeTopBar\HomeTopBar.prefab"

text = open(PATH, encoding="utf-8").read()
docs = text.split("--- !u!")
objects = {}
for d in docs[1:]:
    m = re.match(r"(\d+) &(\d+)", d)
    if not m:
        continue
    cls, fid = m.group(1), m.group(2)
    body = d[m.end():]
    objects[fid] = (cls, body)

def get(body, key):
    m = re.search(rf"^\s*{key}: (.*)$", body, re.M)
    return m.group(1).strip() if m else None

names, tris, go_of_tr = {}, {}, {}
for fid, (cls, body) in objects.items():
    if cls == "1":
        names[fid] = get(body, "m_Name")
    elif cls == "224":
        tris[fid] = {
            "go": re.search(r"m_GameObject: \{fileID: (\d+)\}", body).group(1),
            "father": re.search(r"m_Father: \{fileID: (\d+)\}", body).group(1),
            "children": re.findall(r"- \{fileID: (\d+)\}", (re.search(r"m_Children:(.*?)\n  m_Father:", body, re.S) or [None, ""])[1]) if "m_Children" in body else [],
            "pos": get(body, "m_AnchoredPosition"),
            "size": get(body, "m_SizeDelta"),
            "anchorMin": get(body, "m_AnchorMin"),
            "anchorMax": get(body, "m_AnchorMax"),
            "pivot": get(body, "m_Pivot"),
            "scale": get(body, "m_LocalScale"),
        }
        go_of_tr[tris[fid]["go"]] = fid

root_tr = [fid for fid, t in tris.items() if t["father"] == "0"][0]

def walk(tr, depth=0):
    t = tris[tr]
    name = names.get(t["go"], "?")
    print("  " * depth + f"{name}  pos={t['pos']} size={t['size']} anchor={t['anchorMin']}~{t['anchorMax']} pivot={t['pivot']}")
    for c in t["children"]:
        if c in tris:
            walk(c, depth + 1)

walk(root_tr)
