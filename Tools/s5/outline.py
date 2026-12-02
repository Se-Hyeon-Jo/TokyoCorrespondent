#!/usr/bin/env python3
"""frames/<열쇠>.json 을 짧은 줄 목록으로 보여 준다 (게임 스크립트에서 요소 이름을 찾을 때).

    python3 -I Tools/s5/outline.py <작업 폴더> <열쇠> [깊이]
"""
import json
import os
import sys

work, key = sys.argv[1], sys.argv[2]
depth = int(sys.argv[3]) if len(sys.argv) > 3 else 99
tree = json.load(open(os.path.join(work, "frames", key + ".json"), encoding="utf-8"))


def walk(n, d):
    if d > depth:
        return
    txt = ""
    if n["t"] == "T":
        txt = " «" + "".join(s[0] for s in n["tx"]).replace("\n", "⏎")[:60] + "»"
    name = n.get("n", "")
    print("%s%s %s %s%s" % ("  " * d, n["t"], n["i"], name[:24], txt))
    for c in n.get("c", []):
        walk(c, d + 1)


walk(tree, 0)
