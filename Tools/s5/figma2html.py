"""Figma 레이어 트리(figma-extract.js 의 JSON)를 HTML 로 옮긴다.

- 자동 레이아웃 프레임은 flex 로, 나머지는 절대 위치로 옮긴다. 그래서 글을 바꾸면 Figma 처럼 다시 배치된다.
- 모든 요소에 data-id(Figma 노드 id)와 data-n(레이어 이름)을 단다. 게임 스크립트가 이것으로 요소를 찾는다.
- 그림 채우기는 data-img="<해시>" 로 남기고, 페이지가 열릴 때 assets.js 의 IMG 에서 채운다.
"""
import html
import math
import os

WEIGHT = {"Thin": 100, "ExtraLight": 200, "Extra Light": 200, "Light": 300, "Regular": 400, "Medium": 500,
          "SemiBold": 600, "Semi Bold": 600, "Bold": 700, "ExtraBold": 800, "Extra Bold": 800, "Black": 900}
JUST = {"s": "flex-start", "c": "center", "e": "flex-end", "b": "space-between"}
ALIGN = {"s": "flex-start", "c": "center", "e": "flex-end", "l": "baseline"}
TALIGN = {"L": "left", "C": "center", "R": "right", "J": "justify"}


def px(v):
    v = round(float(v), 2)
    return ("%d" % v if v == int(v) else ("%g" % v)) + "px"


def fam(f):
    fb = "serif" if "Serif" in f or f == "Hahmlet" else "monospace" if "Mono" in f else "sans-serif"
    extra = ", 'Noto Sans KR'" if f in ("Inter", "JetBrains Mono") else ""
    return "'%s'%s, %s" % (f, extra, fb)


def inv(m):
    (a, b, c), (d, e, f) = m
    det = a * e - b * d or 1e-9
    ia, ib, id_, ie = e / det, -b / det, -d / det, a / det
    return ia, ib, -(ia * c + ib * f), id_, ie, -(id_ * c + ie * f)


def gradient(g, w, h):
    ia, ib, ic, id_, ie, if_ = inv(g["m"])
    pt = lambda x, y: ((ia * x + ib * y + ic) * w, (id_ * x + ie * y + if_) * h)
    p0, p1 = pt(0, 0.5), pt(1, 0.5)
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    th = math.atan2(dx, -dy)
    ux, uy = math.sin(th), -math.cos(th)
    L = abs(w * ux) + abs(h * uy) or 1
    sx, sy = w / 2 - ux * L / 2, h / 2 - uy * L / 2
    stops = []
    for pos, c in g["s"]:
        qx, qy = p0[0] + pos * dx, p0[1] + pos * dy
        stops.append("%s %.2f%%" % (c, ((qx - sx) * ux + (qy - sy) * uy) / L * 100))
    return "linear-gradient(%.2fdeg, %s)" % (math.degrees(th), ", ".join(stops))


class Conv:
    def __init__(self, svgs):
        self.svgs = svgs          # id -> svg text
        self.images = set()       # 쓰인 그림 해시

    def style_paint(self, n, st, attrs):
        layers = []
        for f in reversed(n.get("f") or []):
            if isinstance(f, str):
                layers.append("linear-gradient(%s, %s)" % (f, f))
            elif "g" in f:
                layers.append(gradient(f, n["w"], n["h"]) if f["g"] == "L" else "linear-gradient(%s, %s)" % (f["s"][0][1], f["s"][-1][1]))
            elif "im" in f:
                self.images.add(f["im"])
                attrs["data-img"] = f["im"]
                if f["sm"] == "CROP" and f.get("t"):
                    (a, _, tx), (_, d, ty) = f["t"]
                    iw, ih = n["w"] / a, n["h"] / d
                    attrs["data-imgpos"] = "%s %s / %s %s" % (px(-tx * iw), px(-ty * ih), px(iw), px(ih))
                else:
                    attrs["data-imgpos"] = {"FILL": "center / cover", "FIT": "center / contain", "TILE": "0 0 / auto"}.get(f["sm"], "center / cover")
                if f.get("o") is not None and f["o"] < 1:
                    st["--imgop"] = "%g" % f["o"]
        if layers:
            st["background"] = ", ".join(layers) if len(layers) > 1 or layers[0].count(",") > 1 else layers[0]

    def effects(self, n, st, text=False):
        sh, tsh = [], []
        for typ, r, x, y, sp, c in n.get("e") or []:
            if typ == "DS":
                (tsh if text else sh).append("%s %s %s %s%s" % (px(x), px(y), px(r), "" if text else px(sp) + " ", c))
            elif typ == "IS":
                sh.append("inset %s %s %s %s %s" % (px(x), px(y), px(r), px(sp), c))
            elif typ == "LB":
                st["filter"] = "blur(%s)" % px(r / 2)
            elif typ == "BB":
                st["backdrop-filter"] = "blur(%s)" % px(r / 2)
        if sh:
            st["box-shadow"] = ", ".join(sh)
        if tsh:
            st["text-shadow"] = ", ".join(tsh)

    def stroke_div(self, n):
        if "s" not in n or n["t"] == "T":
            return ""
        c, w, a = n["s"]
        ws = w if isinstance(w, list) else [w] * 4
        if not any(ws):
            return ""
        mx = max(ws)
        inset = {"I": 0, "O": -mx, "C": -mx / 2}[a]
        bw = " ".join(px(v if a == "I" else v * (1 if a == "O" else 1)) for v in ws)
        r = n.get("r")
        rad = ""
        if n["t"] == "E":
            rad = "border-radius:50%;"
        elif r:
            rr = r if isinstance(r, list) else [r] * 4
            rad = "border-radius:%s;" % " ".join(px(max(0, v - inset)) for v in rr)
        return '<i class="stk" style="inset:%s;border-style:solid;border-color:%s;border-width:%s;%s"></i>' % (px(inset), c, bw, rad)

    def node(self, n, pal=None):
        st, attrs = {}, {"data-id": n["i"], "data-n": n.get("n", "")}
        absolute = pal is None or n.get("ab")
        if absolute:
            st["position"] = "absolute"
            st["left"], st["top"] = px(n["x"]), px(n["y"])
        al = n.get("al")
        hug_w = hug_h = False
        if al and absolute:
            hug_main, hug_cross = al[6] == "A", al[7] == "A"
            hug_w, hug_h = (hug_main, hug_cross) if al[0] == "H" else (hug_cross, hug_main)
        if not absolute:
            st["position"] = "relative"
            sh, sv = n.get("sz", "XX")
            main, cross = (sh, sv) if pal[0] == "H" else (sv, sh)
            mdim, cdim = ("width", "height") if pal[0] == "H" else ("height", "width")
            mval, cval = (n["w"], n["h"]) if pal[0] == "H" else (n["h"], n["w"])
            if main == "L":
                st["flex"] = "1 1 0"
                st["min-" + mdim] = "0"
            elif main == "X":
                st[mdim] = px(mval)
                st["flex"] = "0 0 auto"
            else:
                st["flex"] = "0 0 auto"
            if cross == "L":
                st["align-self"] = "stretch"
            elif cross == "X":
                st[cdim] = px(cval)
        else:
            if n["t"] != "T":
                if not hug_w:
                    st["width"] = px(n["w"])
                if not hug_h:
                    st["height"] = px(n["h"])
        if n.get("o") is not None:
            st["opacity"] = "%g" % n["o"]
        if n["t"] == "T":
            return self.text(n, st, attrs, absolute, pal)
        if n["t"] == "V":
            st.setdefault("width", px(n["w"]))
            st.setdefault("height", px(n["h"]))
            svg = self.svgs.get(n["i"])
            inner = svg if svg else ""
            return '<div class="n v"%s style="%s">%s</div>' % (self.attrs(attrs), self.css(st), inner)
        self.style_paint(n, st, attrs)
        self.effects(n, st)
        r = n.get("r")
        if n["t"] == "E":
            st["border-radius"] = "50%"
        elif r:
            st["border-radius"] = " ".join(px(v) for v in r) if isinstance(r, list) else px(r)
        if n.get("clip"):
            st["overflow"] = "hidden"
        if al:
            st["display"] = "flex"
            st["flex-direction"] = "row" if al[0] == "H" else "column"
            if al[1]:
                st["gap"] = px(al[1])
            if any(al[2]):
                st["padding"] = " ".join(px(v) for v in al[2])
            st["justify-content"] = JUST.get(al[3], "flex-start")
            st["align-items"] = ALIGN.get(al[4], "flex-start")
            if al[5]:
                st["flex-wrap"] = "wrap"
        kids = "".join(self.node(c, al if al else None) for c in n.get("c", []))
        return '<div class="n"%s style="%s">%s%s</div>' % (self.attrs(attrs), self.css(st), kids, self.stroke_div(n))

    def text(self, n, st, attrs, absolute, pal):
        segs = n["tx"]
        base = max(segs, key=lambda s: len(s[0]))
        ar = n.get("ar", "W")
        if absolute:
            if ar == "W":
                st["width"] = px(n["w"])
                st["white-space"] = "pre"
            elif ar == "H":
                st["width"] = px(n["w"])
                st["white-space"] = "pre-wrap"
            else:
                st["width"], st["height"] = px(n["w"]), px(n["h"])
                st["white-space"] = "pre-wrap"
        else:
            sh = n.get("sz", "HH")[0 if pal[0] == "H" else 1]
            wrap_dim = n.get("sz", "HH")[0]
            st["white-space"] = "pre" if wrap_dim == "H" and ar == "W" else "pre-wrap"
            if wrap_dim == "X" and "width" not in st:
                st["width"] = px(n["w"])
        st.update(self.seg_css(base))
        if not base[5]:  # Figma 의 '자동' 줄 높이는 웹의 normal 과 다르다. 상자 높이로 맞춘다
            lines = "".join(s[0] for s in segs).count("\n") + 1
            st["line-height"] = px(n["h"] / lines)
        st["text-align"] = TALIGN.get(n.get("ah", "L"), "left")
        if "s" in n:
            c, w, a = n["s"]
            st["-webkit-text-stroke"] = "%s %s" % (px((w if not isinstance(w, list) else w[0]) * (2 if a == "O" else 1)), c)
            st["paint-order"] = "stroke fill"
        self.effects(n, st, text=True)
        if n.get("av") == "C" and ar == "N":
            st["display"], st["flex-direction"], st["justify-content"] = "flex", "column", "center"
        parts = []
        mixed = len(segs) > 1
        if base[1] == "PS":
            attrs["data-ps"] = "1"
        for s in segs:
            t = ps_html(s[0]) if s[1] == "PS" else html.escape(s[0])
            if not mixed:
                parts.append(t)
                continue
            d = {k: v for k, v in self.seg_css(s).items() if self.seg_css(base).get(k) != v}
            parts.append('<span style="%s">%s</span>' % (self.css(d), t) if d else t)
        if mixed:
            attrs["data-mix"] = "1"
        return '<div class="n t"%s style="%s">%s</div>' % (self.attrs(attrs), self.css(st), "".join(parts))

    @staticmethod
    def seg_css(s):
        chars, family, style, size, ls, lh, color, deco = s
        if family == "PS":  # Pretendard 대역: 영문·숫자 Inter, 한글은 .k 로 Noto Sans KR
            family = "Inter"
        d = {"font-family": fam(family), "font-weight": str(WEIGHT.get(style, 400)), "font-size": px(size), "color": color}
        if ls:
            d["letter-spacing"] = "%.4gem" % ls
        d["line-height"] = px(lh) if isinstance(lh, (int, float)) and lh else (lh if lh else "normal")
        if "Italic" in style:
            d["font-style"] = "italic"
        if deco:
            d["text-decoration"] = "underline" if deco == "U" else "line-through"
        return d

    @staticmethod
    def css(st):
        return ";".join("%s:%s" % kv for kv in st.items())

    @staticmethod
    def attrs(a):
        return "".join(' %s="%s"' % (k, html.escape(str(v), quote=True)) for k, v in a.items())


def is_ko(c):
    o = ord(c)
    return 0xAC00 <= o <= 0xD7A3 or 0x1100 <= o <= 0x11FF or 0x3130 <= o <= 0x318F


def is_jp(c):
    o = ord(c)
    return 0x3040 <= o <= 0x30FF or 0x3400 <= o <= 0x9FFF or 0x3000 <= o <= 0x303F or 0xFF00 <= o <= 0xFFEF


def ps_html(s):
    """Pretendard 대역 글: 한글 묶음은 <span class="k">, 일본어 묶음은 <span class="j"> 로 감싼다."""
    out, i = [], 0
    while i < len(s):
        k = "k" if is_ko(s[i]) else "j" if is_jp(s[i]) else ""
        j = i + 1
        while j < len(s) and ("k" if is_ko(s[j]) else "j" if is_jp(s[j]) else "") == k:
            j += 1
        t = html.escape(s[i:j])
        out.append('<span class="%s">%s</span>' % (k, t) if k else t)
        i = j
    return "".join(out)


def vector_ids(tree, out=None):
    out = [] if out is None else out
    if tree.get("t") == "V":
        out.append(tree["i"])
    for c in tree.get("c", []):
        vector_ids(c, out)
    return out


def load_svgs(folder):
    svgs = {}
    if os.path.isdir(folder):
        for f in os.listdir(folder):
            if f.endswith(".svg"):
                i = f[:-4].replace("__", ";").replace("_", ":")
                svgs[i] = open(os.path.join(folder, f), encoding="utf-8").read()
    return svgs
