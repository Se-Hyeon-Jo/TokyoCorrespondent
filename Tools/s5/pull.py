#!/usr/bin/env python3
"""Claude Code 대화 기록(.jsonl)에서 figma-extract.js 의 결과를 찾아 frames/<열쇠>.json 으로 저장한다.

    python3 -I Tools/s5/pull.py <대화 기록.jsonl> <frames 폴더>

같은 열쇠가 여러 번 나오면 가장 나중 것을 쓴다. SVG 결과({"__svg": {...}})도 svg/<id>.svg 로 저장한다.
"""
import json
import os
import sys

log, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
svg_dir = os.path.join(os.path.dirname(out.rstrip("/")), "svg")
os.makedirs(svg_dir, exist_ok=True)
found, svgs = {}, {}


def texts(obj):
    if isinstance(obj, str):
        yield obj
    elif isinstance(obj, list):
        for x in obj:
            yield from texts(x)
    elif isinstance(obj, dict):
        if obj.get("type") == "text" and isinstance(obj.get("text"), str):
            yield obj["text"]
        for k in ("content", "message"):
            if k in obj:
                yield from texts(obj[k])


for line in open(log, encoding="utf-8"):
    if '__k' not in line and '__svg' not in line:
        continue
    try:
        rec = json.loads(line)
    except ValueError:
        continue
    for t in texts(rec):
        t = t.strip()
        if not t.startswith(("[", "{")):
            continue
        try:
            data = json.loads(t)
        except ValueError:
            continue
        if isinstance(data, dict) and "__svg" in data:
            svgs.update(data["__svg"])
        elif isinstance(data, list):
            for item in data:
                if isinstance(item, dict) and "__k" in item and "tree" in item:
                    found[item["__k"]] = item["tree"]

for k, tree in found.items():
    with open(os.path.join(out, k + ".json"), "w", encoding="utf-8") as f:
        json.dump(tree, f, ensure_ascii=False)
for i, s in svgs.items():
    with open(os.path.join(svg_dir, i.replace(":", "_").replace(";", "__") + ".svg"), "w", encoding="utf-8") as f:
        f.write(s)
print("frames:", sorted(found), "svgs:", len(svgs))
