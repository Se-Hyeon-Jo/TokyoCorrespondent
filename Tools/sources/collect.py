#!/usr/bin/env python3
"""노션 출처 DB·사건 DB를 내보낸 대화 기록에서 자료 목록을 만들고, 원본 파일을 릴리스 이름으로 맞춘다.

    python3 Tools/sources/collect.py <내보내기 대화 기록.jsonl>

- 기록 속 view 조회 결과({"results": [...]})에서 출처 줄(자료명)과 사건 줄(사건명)을 모은다. 같은 줄은 나중 것을 쓴다.
- 원본 파일은 노션 「원본 파일」 칸의 파일 이름으로 Sources/originals/** 에서 찾고, 없으면 각 갈래 manifest.tsv 의 노션 주소로 찾는다.
- 결과
  Sources/sources.json : 앱이 쓰는 목록 (빌드가 index.html·sources.html 에 넣는다)
  Sources/release/     : 릴리스에 올릴 파일. 이름은 <노션 페이지 id>[-n].<확장자> (GitHub 릴리스가 일본어 이름을 망가뜨려서)
"""
import json
import os
import re
import sys
from urllib.parse import unquote

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "Sources")
ORIG = os.path.join(SRC, "originals")
REL = os.path.join(SRC, "release")


def texts(obj):
    if isinstance(obj, str):
        yield obj
    elif isinstance(obj, list):
        for x in obj:
            yield from texts(x)
    elif isinstance(obj, dict):
        if obj.get("type") == "text" and isinstance(obj.get("text"), str):
            yield obj["text"]
        for k in ("content", "message", "toolUseResult"):
            if k in obj:
                yield from texts(obj[k])


def pid(url):
    m = re.search(r"([0-9a-f]{32})", (url or "").replace("-", ""))
    return m.group(1) if m else None


def jl(v):
    try:
        return json.loads(v) if v else []
    except ValueError:
        return []


def rows_from(log):
    src, ev = {}, {}
    for line in open(log, encoding="utf-8"):
        if '"results"' not in line and '\\"results\\"' not in line:
            continue
        try:
            rec = json.loads(line)
        except ValueError:
            continue
        for t in texts(rec):
            t = t.strip()
            if not t.startswith("{") or '"results"' not in t:
                continue
            try:
                data = json.loads(t)
            except ValueError:
                continue
            for r in data.get("results", []):
                if not isinstance(r, dict):
                    continue
                k = pid(r.get("url"))
                if not k:
                    continue
                if "자료명" in r:
                    src[k] = r
                elif "사건명" in r:
                    ev[k] = r
    return src, ev


def local_files():
    by_name, by_page = {}, {}
    for d in sorted(os.listdir(ORIG)):
        p = os.path.join(ORIG, d)
        if not os.path.isdir(p):
            continue
        for f in os.listdir(p):
            if f != "manifest.tsv":
                by_name.setdefault(f, os.path.join(p, f))
        man = os.path.join(p, "manifest.tsv")
        if os.path.exists(man):
            for line in open(man, encoding="utf-8"):
                cols = line.rstrip("\n").split("\t")
                page = next((pid(c) for c in cols if "notion" in c), None)
                fname = next((c for c in cols if re.search(r"\.(pdf|png|jpe?g|xlsx?|csv|html?)$", c, re.I)), None)
                if page and fname and os.path.exists(os.path.join(p, fname)):
                    by_page.setdefault(page, []).append(os.path.join(p, fname))
    return by_name, by_page


def notion_names(v):
    out = []
    for item in jl(v):
        s = unquote(item)
        m = re.search(r'attachment:[0-9a-f-]+:([^"]+?)"', s)
        if m:
            out.append(m.group(1))
    return out


def plain(s):
    """노션 view 조회는 굵게·기울임을 <b>…</b> 같은 태그로, 특수 문자를 \\< 같은 이스케이프로 준다. 화면에는 글자만 쓴다."""
    s = re.sub(r"</?(b|i|u|s|em|strong|code|span)[^>]*>", "", s or "")
    return re.sub(r"\\([<>*_`\[\]()#\\~|])", r"\1", s)


def short(s, n=220):
    s = re.sub(r"\s+", " ", plain(s)).strip()
    return s if len(s) <= n else s[: n - 1] + "…"


def main(log):
    src, ev = rows_from(log)
    by_name, by_page = local_files()
    ev_name = {k: plain(r.get("사건명", "")) for k, r in ev.items()}
    os.makedirs(REL, exist_ok=True)
    want = set()
    out, missing = [], []
    for k, r in src.items():
        files = [by_name[n] for n in notion_names(r.get("원본 파일")) if n in by_name]
        if not files and r.get("원본 파일") not in (None, "", "[]"):
            files = by_page.get(k, [])
        assets = []
        for i, f in enumerate(files):
            ext = os.path.splitext(f)[1].lower()
            name = k + ("" if i == 0 else "-%d" % (i + 1)) + ext
            dst = os.path.join(REL, name)
            if not os.path.exists(dst):
                os.link(f, dst) if os.stat(f).st_dev == os.stat(REL).st_dev else __import__("shutil").copy2(f, dst)
            assets.append(name)
            want.add(name)
        if r.get("원본 파일") not in (None, "", "[]") and not assets:
            missing.append(r.get("자료명", "")[:50])
        g = (r.get("등급") or "")[:1]
        out.append({
            "id": k, "n": int(r["출처 ID"]) if str(r.get("출처 ID", "")).isdigit() else None,
            "t": plain(r.get("자료명", "")), "g": g, "c": r.get("국가") or "", "o": plain(r.get("기관·저자") or ""),
            "w": r.get("담당자") or "",
            "d": r.get("date:발행일:start") or "", "m": short(r.get("메모")), "u": r.get("userDefined:URL") or "",
            "k": r.get("원본 형태") or "", "s": r.get("상태") or "",
            "e": [ev_name.get(pid(u), "") for u in jl(r.get("관련 사건")) if ev_name.get(pid(u))],
            "f": assets,
        })
    out.sort(key=lambda x: (x["d"] or "9999", x["t"]))
    evs = sorted(({"id": k, "t": plain(r.get("사건명", "")), "y": r.get("연도"), "d": plain(r.get("날짜(공식 기준)") or ""),
                   "r": r.get("게임 범위") or ""} for k, r in ev.items()), key=lambda x: (x["y"] or 0, x["t"]))
    json.dump({"sources": out, "events": evs}, open(os.path.join(SRC, "sources.json"), "w", encoding="utf-8"),
              ensure_ascii=False, separators=(",", ":"))
    for f in os.listdir(REL):
        if f not in want:
            os.remove(os.path.join(REL, f))
    by_g = {}
    for x in out:
        by_g[x["g"]] = by_g.get(x["g"], 0) + 1
    print("sources %d (by grade %s), with files %d, events %d, release files %d, notion file not found locally %d"
          % (len(out), by_g, sum(1 for x in out if x["f"]), len(evs), len(want), len(missing)))
    for m in missing[:20]:
        print("  missing:", m)


if __name__ == "__main__":
    main(sys.argv[1])
