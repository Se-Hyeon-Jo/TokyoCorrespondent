#!/usr/bin/env python3
"""시즌 5 화면 프로토타입(눌러 보는 판)을 Docs/prototype/ 에 만든다.

Figma 시안 프레임을 그림으로 내보낸 폴더를 받아 화면마다 HTML 한 장을 쓴다.
그림은 HTML 안에 넣는다. 저장소는 png·jpg 를 Git LFS 로 다루는데, 배포 워크플로는
LFS 를 받지 않고 Docs/prototype/*.html 만 복사하기 때문이다.

    python3 Tools/build-s5-prototype.py <그림 폴더>

그림 폴더에는 open.jpg, inbox.png 처럼 화면 열쇠 이름으로 된 1920x1080 그림이 있어야 한다.
누를 자리의 좌표는 Figma 프레임 안 좌표(1920x1080 기준)다. 시안을 고치면 여기 숫자도 고친다.
"""
import base64
import html
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Docs", "prototype")
W, H = 1920, 1080

# (열쇠, 화면 이름, 덧붙임, 직접 해 보는 장면의 #이름)  ← 이 순서가 '이전/다음'과 '계속' 버튼의 순서
SCREENS = [
    ("open", "오프닝", "필요성 영상이 들어갈 자리", None),
    ("title", "시작 화면", "", None),
    ("episodes", "에피소드 고르기", "에피소드 2–4는 준비 중", None),
    ("briefing", "에피소드 브리핑", "", None),
    ("inbox", "지국 책상 · 받은편지함", "2015년 8월 14일, 담화가 나오는 날", None),
    ("papers", "조간", "2015년 9월 19일의 예", "papers"),
    ("day", "오늘의 취재", "담화 전날의 예", "day"),
    ("event", "돌발 상황", "", None),
    ("sources", "취재원", "모두 가상 인물", None),
    ("call", "전화 통화", "가상 인물과의 통화", None),
    ("archive", "자료실", "2019년 8월 2일의 예", "archive"),
    ("board", "사건 보드", "", None),
    ("transition", "장면 전환 카드", "여기서 3D 인터뷰(Unity)가 열려요", None),
    ("write", "기사 작성", "", None),
    ("ripple", "파장", "반응은 게임이 만든 가상 반응", None),
    ("actually", "실제로는", "", None),
    ("short", "짧은 기사", "", None),
    ("calendar", "달력", "", None),
    ("friday", "금요일 회견", "2023년 8월 25일의 예 · 답변은 요지", "friday"),
    ("election", "선거의 밤", "2024년 총선 · 중간 숫자는 연출", "election"),
    ("ledger", "문서 대조", "에피소드 3 · 연습용 줄이 섞여 있음", "ledger"),
    ("epend", "에피소드 결산", "", None),
    ("ending1", "엔딩 1 · 되짚기", "", None),
    ("ending2", "엔딩 2 · 마지막 장면", "", None),
    ("final", "기자 결산", "정치인 좌표는 조사 중인 값", None),
]
KEYS = [s[0] for s in SCREENS]

# 윗줄 탭: (이름, x, 너비). y 는 0, 높이는 56.
TAB_TARGET = {"받은편지함": "inbox", "조간": "papers", "오늘의 취재": "day", "취재원": "sources",
              "사건 보드": "board", "자료실": "archive", "달력": "calendar", "기사 작성": "write"}
TAB_LAYOUTS = {
    "old6": [("받은편지함", 300, 86), ("취재원", 422, 44), ("사건 보드", 502, 62), ("자료실", 600, 44), ("달력", 680, 29), ("기사 작성", 745, 62)],
    "new6": [("받은편지함", 300, 76), ("취재원", 412, 40), ("사건 보드", 488, 57), ("자료실", 581, 40), ("달력", 657, 27), ("기사 작성", 720, 57)],
    "new8": [("받은편지함", 300, 76), ("조간", 412, 27), ("오늘의 취재", 475, 70), ("취재원", 581, 40), ("사건 보드", 657, 57), ("자료실", 750, 40), ("달력", 826, 27), ("기사 작성", 889, 57)],
}
TABS_OF = {"inbox": "old6", "write": "old6", "ripple": "old6", "actually": "old6",
           "sources": "new6", "board": "new6", "epend": "new6", "final": "new6"}
for _k in ("papers", "day", "archive", "calendar", "election", "ledger", "short", "call", "event"):
    TABS_OF[_k] = "new8"
# '계속' 버튼(다음 화면으로): 예전 글꼴 화면과 새 글꼴 화면의 자리가 조금 다르다
CONTINUE = {k: (1822, 10, 70, 37) for k in ("inbox", "write", "ripple", "actually")}
CONTINUE.update({k: (1825, 10, 67, 37) for k in ("sources", "board", "papers", "day", "archive", "calendar", "election", "ledger", "short", "call", "event")})

# 화면마다 따로 누를 자리: (이름, x, y, 너비, 높이, 갈 화면)
SPOTS = {
    "open": [("건너뛰기", 1778, 872, 142, 52, "title")],
    "title": [("게임 시작하기", 128, 452, 236, 51, "episodes"), ("이어 하기", 128, 511, 236, 51, "inbox"), ("오프닝 다시 보기", 128, 570, 236, 51, "open")],
    "episodes": [("처음부터", 128, 452, 236, 51, "briefing"), ("시작 화면으로", 128, 511, 236, 51, "title"), ("에피소드 1", 470, 210, 320, 640, "briefing")],
    "briefing": [("지국으로", 128, 452, 236, 51, "inbox"), ("다시 고르기", 128, 511, 236, 51, "episodes")],
    "inbox": [("일정 보기", 1255, 737, 58, 18, "calendar"), ("사건 보드에 붙이기", 1197, 803, 116, 18, "board"),
              ("빠른 답장: 공감", 521, 891, 236, 36, "call"), ("빠른 답장: 떠보기", 767, 891, 306, 36, "call"), ("빠른 답장: 압박", 1083, 891, 231, 36, "call")],
    "papers": [("발제 보내기", 1428, 709, 110, 40, "day")],
    "day": [("하루 실행", 72, 597, 97, 40, "event")],
    "event": [("정하기", 560, 693, 80, 40, "sources")],
    "sources": [("연락하기", 1428, 876, 93, 40, "call"), ("오늘의 취재에 넣기", 1541, 885, 113, 22, "day")],
    "call": [("묻기", 72, 700, 67, 40, "board"), ("끊기", 159, 709, 27, 22, "inbox")],
    "archive": [("사건 보드에 붙이기", 1428, 557, 152, 40, "board")],
    "board": [("기사 근거로 쓰기", 1428, 830, 139, 40, "write"), ("출처 다시 따지기", 1587, 839, 100, 22, "archive")],
    "write": [("송고하기", 901, 973, 107, 39, "ripple")],
    "ripple": [("다음 날로", 1025, 972, 104, 41, "short"), ("실제로는", 1141, 973, 107, 39, "actually")],
    "actually": [("사건 보드 보기", 1605, 972, 136, 41, "board"), ("다음 날로", 1753, 973, 111, 39, "short")],
    "short": [("송고하기", 72, 800, 93, 40, "calendar"), ("넘긴다", 185, 809, 40, 22, "inbox")],
    "friday": [("지국으로", 1112, 948, 93, 40, "election")],
    "election": [("송고하기", 1428, 563, 93, 40, "ledger")],
    "ledger": [("대조 끝", 72, 695, 84, 40, "epend")],
    "epend": [("에피소드 2로", 1773, 10, 119, 37, "ending1"), ("에피소드 2로", 696, 833, 119, 40, "ending1")],
    "ending1": [("건너뛰기", 1778, 872, 142, 52, "ending2")],
    "ending2": [("결산 보기", 1774, 872, 146, 52, "final")],
    "final": [("처음 화면으로", 1769, 10, 123, 37, "title")],
}
# 화면 어디를 눌러도 넘어가는 화면
FULL = {"open": "title", "ending1": "ending2", "transition": "write"}

CSS = """*{box-sizing:border-box}html,body{height:100%;margin:0}
body{background:#0c0f12;color:#dfe5ea;font:14px/1.4 Pretendard,"Noto Sans KR","Apple SD Gothic Neo","Malgun Gothic",system-ui,sans-serif;display:flex;flex-direction:column}
.wrap{flex:1;min-height:0;display:flex;align-items:center;justify-content:center}
.stage{position:relative;width:min(100vw,calc((100vh - 46px)*16/9));aspect-ratio:16/9}
.stage img{display:block;width:100%;height:100%}
.hs{position:absolute;display:block;border-radius:4px}
.hs:hover,.hs:focus-visible,.show .hs,.flash .hs{outline:2px solid rgba(90,165,255,.9);background:rgba(90,165,255,.14)}
.hs.full,.hs.full:hover,.show .hs.full,.flash .hs.full{outline:none;background:none;border-radius:0}
.bar{flex:0 0 46px;display:flex;align-items:center;gap:10px;padding:0 12px;background:#14181d;border-top:1px solid #262d35;white-space:nowrap}
.t{flex:1;min-width:0;overflow:hidden;text-overflow:ellipsis;color:#9aa7b3}.t b{color:#eef2f5;font-weight:500;margin-right:10px}
.b,.list summary{color:#dfe5ea;text-decoration:none;background:#222a33;border:0;border-radius:4px;padding:7px 12px;font:inherit;cursor:pointer}
.b:focus-visible,.list summary:focus-visible{outline:2px solid #5aa5ff}
.b[aria-disabled=true]{opacity:.35;pointer-events:none}
.list{position:relative}.list summary{list-style:none}.list summary::-webkit-details-marker{display:none}
.menu{position:absolute;bottom:42px;right:0;width:260px;max-height:70vh;overflow:auto;background:#1a2027;border:1px solid #2c343d;border-radius:6px;padding:6px;display:flex;flex-direction:column;z-index:5}
.menu a{color:#dfe5ea;text-decoration:none;padding:7px 10px;border-radius:4px}.menu a:hover,.menu a[aria-current=page]{background:#2a3440}
@media (max-width:760px){.note,#hint{display:none}.bar{gap:6px;padding:0 6px}.b,.list summary{padding:7px 8px}}"""

JS = """const stage=document.querySelector('.stage');
if(location.hash==='#spots')stage.classList.add('show');
document.getElementById('hint').addEventListener('click',()=>stage.classList.toggle('show'));
stage.addEventListener('click',e=>{if(!e.target.closest('a')){stage.classList.add('flash');setTimeout(()=>stage.classList.remove('flash'),700);}});
document.addEventListener('keydown',e=>{const p=document.querySelector('a[rel=prev]'),n=document.querySelector('a[rel=next]');
if(e.key==='ArrowRight'&&n&&n.getAttribute('aria-disabled')!=='true')location.href=n.href;
if(e.key==='ArrowLeft'&&p&&p.getAttribute('aria-disabled')!=='true')location.href=p.href;
if(e.key==='h')stage.classList.toggle('show');});"""


def fname(key):
    return "index.html" if key == "open" else "s5-%s.html" % key


def spot(label, x, y, w, h, target, cls="hs"):
    pad = 0 if cls != "hs" else 6
    x, y, w, h = max(0, x - pad), max(0, y - pad), w + 2 * pad, h + 2 * pad
    return '<a class="%s" href="%s" aria-label="%s" style="left:%.3f%%;top:%.3f%%;width:%.3f%%;height:%.3f%%"></a>' % (
        cls, fname(target), html.escape(label), x / W * 100, y / H * 100, min(w, W - x) / W * 100, min(h, H - y) / H * 100)


def spots_for(key):
    out = []
    i = KEYS.index(key)
    if key in FULL:
        out.append(spot("다음 화면", 0, 0, W, H, FULL[key], "hs full"))
    for name, x, w in TAB_LAYOUTS.get(TABS_OF.get(key, ""), []):
        out.append(spot(name + " 탭", x, 0, w, 56, TAB_TARGET[name]))
    if key in CONTINUE and i + 1 < len(KEYS):
        out.append(spot("계속", *CONTINUE[key], KEYS[i + 1]))
    for s in SPOTS.get(key, []):
        out.append(spot(*s))
    return "\n".join(out)


def page(key, img_dir):
    i = KEYS.index(key)
    _, name, note, live = SCREENS[i]
    path = next((os.path.join(img_dir, key + ext) for ext in (".png", ".jpg") if os.path.exists(os.path.join(img_dir, key + ext))), None)
    if not path:
        raise SystemExit("그림 없음: %s" % key)
    mime = "image/png" if path.endswith(".png") else "image/jpeg"
    data = base64.b64encode(open(path, "rb").read()).decode()
    prev_a = '<a class="b" rel="prev" href="%s"%s>← 이전</a>' % (fname(KEYS[i - 1]) if i else "#", "" if i else ' aria-disabled="true"')
    last = i + 1 == len(KEYS)
    next_a = '<a class="b" rel="next" href="%s"%s>다음 →</a>' % ("#" if last else fname(KEYS[i + 1]), ' aria-disabled="true"' if last else "")
    menu = "".join('<a href="%s"%s>%d. %s</a>' % (fname(k), ' aria-current="page"' if k == key else "", n + 1, html.escape(nm)) for n, (k, nm, _, _) in enumerate(SCREENS))
    menu += '<a href="../3d/">3D 판 열기 (Unity)</a>'
    live_a = '<a class="b" href="desk-work.html#%s">직접 해 보기</a>' % live if live else ""
    if key == "transition":
        live_a = '<a class="b" href="../3d/">3D 판 열기</a>'
    prefetch = "" if last else '<link rel="prefetch" href="%s">' % fname(KEYS[i + 1])
    return """<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>도쿄 특파원 · %s</title>%s
<style>%s</style></head>
<body>
<div class="wrap"><main class="stage"><img src="data:%s;base64,%s" alt="%s 화면" width="%d" height="%d">
%s
</main></div>
<nav class="bar" aria-label="프로토타입 이동">%s<span class="t"><b>%d/%d · %s</b><span class="note">%s</span></span>%s<details class="list"><summary>화면 목록</summary><div class="menu">%s</div></details><button class="b" type="button" id="hint">누를 곳 보기</button>%s</nav>
<script>%s</script>
</body></html>
""" % (html.escape(name), prefetch, CSS, mime, data, html.escape(name), W, H, spots_for(key), prev_a, i + 1, len(KEYS), html.escape(name), html.escape(note), live_a, menu, next_a, JS)


def check():
    for key, items in SPOTS.items():
        assert key in KEYS, key
        for label, x, y, w, h, target in items:
            assert target in KEYS, (key, label, target)
            assert 0 <= x < W and 0 <= y < H and w > 0 and h > 0, (key, label)
    for key, target in FULL.items():
        assert key in KEYS and target in KEYS
    assert all(t in KEYS for t in TAB_TARGET.values())
    assert len(set(fname(k) for k in KEYS)) == len(KEYS)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    check()
    os.makedirs(OUT, exist_ok=True)
    total = 0
    for k in KEYS:
        text = page(k, sys.argv[1])
        with open(os.path.join(OUT, fname(k)), "w", encoding="utf-8") as f:
            f.write(text)
        total += len(text)
    print("화면 %d장, %.1f MB → %s" % (len(KEYS), total / 1e6, OUT))
