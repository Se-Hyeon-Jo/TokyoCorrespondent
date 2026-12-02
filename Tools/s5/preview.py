#!/usr/bin/env python3
"""변환 결과를 화면 하나씩 확인용 HTML 로 만든다 (Figma 렌더와 나란히 비교할 때).

    python3 -I Tools/s5/preview.py <작업 폴더> <열쇠> [<열쇠> ...]

작업 폴더: frames/<열쇠>.json, svg/*.svg, img/<해시>.* 가 있는 곳. 결과는 <작업 폴더>/preview/<열쇠>.html
"""
import base64
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from figma2html import Conv, load_svgs  # noqa: E402

FONTS = ("https://fonts.googleapis.com/css2?family=Noto+Sans+KR:wght@400;500;700&family=Noto+Serif+KR:wght@500;700"
         "&family=Inter:wght@400;500;700&family=Gothic+A1:wght@400;500;700&family=Hahmlet:wght@400;500"
         "&family=Black+Han+Sans&family=JetBrains+Mono:wght@400;500&family=Noto+Sans+JP:wght@400;500&display=block")
BASE_CSS = """html,body{margin:0;background:#000}
.n{box-sizing:border-box;margin:0}
.t{font-kerning:normal}
.stk{position:absolute;box-sizing:border-box;pointer-events:none}
.v svg{display:block;width:100%;height:100%}
[data-img]{background-repeat:no-repeat}
body{-webkit-font-smoothing:antialiased;-moz-osx-font-smoothing:grayscale;text-rendering:geometricPrecision}"""
IMG_JS = """for(const el of document.querySelectorAll('[data-img]')){const s=IMG[el.dataset.img];if(!s)continue;
const p=el.dataset.imgpos.split('/');el.style.backgroundImage='url('+s+')';el.style.backgroundPosition=p[0];el.style.backgroundSize=p[1];}"""


def img_map(folder, hashes):
    out = {}
    for h in hashes:
        for ext, mime in ((".jpg", "image/jpeg"), (".png", "image/png"), (".raw", "image/png")):
            p = os.path.join(folder, h + ext)
            if os.path.exists(p):
                out[h] = "data:%s;base64,%s" % (mime, base64.b64encode(open(p, "rb").read()).decode())
                break
    return out


if __name__ == "__main__":
    work, keys = sys.argv[1], sys.argv[2:]
    conv = Conv(load_svgs(os.path.join(work, "svg")))
    os.makedirs(os.path.join(work, "preview"), exist_ok=True)
    for k in keys:
        tree = json.load(open(os.path.join(work, "frames", k + ".json"), encoding="utf-8"))
        conv.images = set()
        body = conv.node(tree)
        imgs = img_map(os.path.join(work, "img"), conv.images)
        page = ('<!doctype html><html lang="ko"><head><meta charset="utf-8"><link rel="stylesheet" href="%s"><style>%s</style></head>'
                '<body><div style="position:relative;width:1920px;height:1080px;overflow:hidden">%s</div>'
                '<script>const IMG=%s;%s</script></body></html>') % (FONTS, BASE_CSS, body, json.dumps(imgs), IMG_JS)
        open(os.path.join(work, "preview", k + ".html"), "w", encoding="utf-8").write(page)
        print(k, len(page), "missing images:", sorted(conv.images - set(imgs)))
