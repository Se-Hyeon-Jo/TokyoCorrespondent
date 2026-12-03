#!/usr/bin/env python3
"""시즌 5 플레이 프로토타입을 Docs/prototype/index.html 한 파일로 만든다.

    python3 -I Tools/s5/build.py <작업 폴더>

작업 폴더: frames/<열쇠>.json (figma-extract.js 결과), svg/*.svg, img/<해시>.jpg
화면은 Figma 레이어를 figma2html.py 로 옮긴 것이고, 게임 진행은 Tools/s5/game.js 가 맡는다.
그림은 HTML 안에 넣는다(저장소의 png·jpg 는 Git LFS 라서 배포 때 받지 않는다).
"""
import base64
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from figma2html import Conv, load_svgs  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(ROOT, "Docs", "prototype", "index.html")

# 영상형 화면(공통 틀 없음)과 책상 화면(공통 틀 위에 창만)
CINE = ["open", "title", "episodes", "briefing", "transition", "friday", "ending1", "ending2"]
DESK = ["inbox", "papers", "day", "sources", "call", "archive", "board", "calendar", "write", "ripple",
        "actually", "short", "election", "ledger", "epend", "final"]
OVERLAY = {"event": ["바탕 어둡게", "돌발 상황 카드"]}   # 화면 전체가 아니라 이 레이어들만 겹쳐 띄운다

FONTS = ("https://fonts.googleapis.com/css2?family=Noto+Sans+KR:wght@400;500;700&family=Noto+Serif+KR:wght@500;700"
         "&family=Inter:wght@400;500;700&family=Gothic+A1:wght@400;500;700&family=Hahmlet:wght@400;500;700"
         "&family=Black+Han+Sans&family=JetBrains+Mono:wght@400;500&family=Noto+Sans+JP:wght@400;500&display=block")

CSS = """*{box-sizing:border-box}
html,body{margin:0;height:100%;background:#000;overflow:hidden}
body{-webkit-font-smoothing:antialiased;-moz-osx-font-smoothing:grayscale;text-rendering:geometricPrecision}
#stage{position:absolute;left:50%;top:50%;width:1920px;height:1080px;margin:-540px 0 0 -960px;transform-origin:50% 50%;overflow:hidden;background:#000}
.scr{position:absolute;left:0;top:0;width:1920px;height:1080px;display:none}
.scr.on{display:block}
#desk-bg,#desk-bars{position:absolute;left:0;top:0;width:1920px;height:1080px;display:none;pointer-events:none}
#desk-bars>*{pointer-events:auto}
body.desk #desk-bg,body.desk #desk-bars{display:block}
#desk-bg{z-index:0}.scr{z-index:1}#desk-bars{z-index:5}.ovl{z-index:8}#toast{z-index:9}
.n{box-sizing:border-box;margin:0}
.t{font-kerning:normal}
.k{font-family:'Noto Sans KR',sans-serif;letter-spacing:-0.056em}
.j{font-family:'Noto Sans JP',sans-serif;letter-spacing:0}
.stk{position:absolute;box-sizing:border-box;pointer-events:none}
.v svg{display:block;width:100%;height:100%}
[data-img]{background-repeat:no-repeat}
[hidden]{display:none!important}
.hit{cursor:pointer}
.hit:focus-visible{outline:2px solid #5aa5ff;outline-offset:2px}
.off{opacity:.4;pointer-events:none}
#toast{position:absolute;left:50%;bottom:76px;transform:translateX(-50%);background:#1c262e;color:#fff;font:500 17px/1.5 Inter,'Noto Sans KR',sans-serif;padding:12px 22px;border-radius:6px;opacity:0;transition:opacity .25s;pointer-events:none;white-space:pre}
#toast.on{opacity:.95}
#dev{position:fixed;right:10px;bottom:10px;z-index:20;font:12px/1.4 sans-serif}
#dev button{background:rgba(20,24,29,.8);color:#cfd8e0;border:1px solid #333c46;border-radius:4px;padding:5px 9px;cursor:pointer}
#dev .menu{position:absolute;right:0;bottom:30px;width:230px;max-height:70vh;overflow:auto;background:#14181d;border:1px solid #333c46;border-radius:6px;padding:4px;display:none}
#dev.open .menu{display:block}
#dev .menu a{display:block;color:#dfe5ea;text-decoration:none;padding:6px 8px;border-radius:4px}
#dev .menu a:hover{background:#26303a}
@keyframes fadein{from{opacity:0}to{opacity:1}}
.scr.on{animation:fadein .25s ease-out}"""


def load(work, key):
    p = os.path.join(work, "frames", key + ".json")
    return json.load(open(p, encoding="utf-8")) if os.path.exists(p) else None


def img_map(work, hashes):
    out = {}
    for h in sorted(hashes):
        p = os.path.join(work, "img", h + ".jpg")
        if os.path.exists(p):
            out[h] = "data:image/jpeg;base64," + base64.b64encode(open(p, "rb").read()).decode()
    return out


def main(work):
    conv = Conv(load_svgs(os.path.join(work, "svg")))
    parts, missing = [], []
    # 공통 틀: 03c 조간 프레임에서 뽑은 배경 무늬·윗줄·아랫줄
    chrome = load(work, "chrome")
    kids = {c["n"]: c for c in chrome["c"]}
    bg = conv.node(kids["배경 면"])
    bars = conv.node(kids["윗줄"]) + conv.node(kids["아랫줄"])
    for key in CINE + DESK:
        tree = load(work, key)
        if not tree:
            missing.append(key)
            continue
        if key in DESK:
            tree.pop("f", None)          # 바탕은 공통 틀이 그린다
        parts.append('<section class="scr" id="scr-%s" data-key="%s">%s</section>' % (key, key, conv.node(tree)))
    for key, names in OVERLAY.items():
        tree = load(work, key)
        if not tree:
            missing.append(key)
            continue
        inner = "".join(conv.node(c) for c in tree["c"] if c.get("n") in names)
        parts.append('<section class="scr ovl" id="scr-%s" data-key="%s">%s</section>' % (key, key, inner))
    imgs = img_map(work, conv.images)
    # 노션 출처 DB 목록(Tools/sources/collect.py 결과). 자료실 검색과 출처 자료실 화면이 쓴다
    sj = os.path.join(ROOT, "Sources", "sources.json")
    srcdb = json.load(open(sj, encoding="utf-8")) if os.path.exists(sj) else {"sources": [], "events": []}
    srcdb["when"] = __import__("datetime").date.today().isoformat()
    tpl = open(os.path.join(ROOT, "Tools", "sources", "sources.html"), encoding="utf-8").read()
    open(os.path.join(os.path.dirname(OUT), "sources.html"), "w", encoding="utf-8").write(
        tpl.replace("/*DATA*/", json.dumps(srcdb, ensure_ascii=False, separators=(",", ":")).replace("</", "<\\/")))
    game = open(os.path.join(HERE, "game.js"), encoding="utf-8").read().replace(
        "/*GAME*/", open(os.path.join(HERE, "game-ep1.js"), encoding="utf-8").read())
    page = """<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>도쿄 특파원 · 시즌 5 프로토타입</title>
<link rel="preconnect" href="https://fonts.googleapis.com"><link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
<link rel="stylesheet" href="%s">
<style>%s</style></head>
<body>
<div id="stage">
<div id="desk-bg">%s</div>
%s
<div id="desk-bars">%s</div>
<div id="toast" role="status" aria-live="polite"></div>
</div>
<div id="dev"><button type="button" id="dev-btn" title="화면 바로 가기 (팀 확인용)">화면 ▾</button><div class="menu" id="dev-menu"></div></div>
<script>const IMG=%s;</script>
<script>const SRCDB=%s;</script>
<script>
%s
</script>
</body></html>
""" % (FONTS, CSS, bg, "\n".join(parts), bars, json.dumps(imgs), json.dumps(srcdb, ensure_ascii=False, separators=(",", ":")).replace("</", "<\\/"), game)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    open(OUT, "w", encoding="utf-8").write(page)
    print("index.html %.2f MB, screens %d, images %d, missing %s, unknown images %s" % (
        len(page) / 1e6, len(parts), len(imgs), missing, sorted(conv.images - set(imgs))))


if __name__ == "__main__":
    main(sys.argv[1])
