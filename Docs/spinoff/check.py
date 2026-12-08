#!/usr/bin/env python3
"""장면 데이터 검사. python3 Docs/spinoff/check.py  → 문제가 있으면 줄마다 찍고 종료 코드 1."""
import json, os, sys
H = os.path.dirname(os.path.abspath(__file__)); D = os.path.join(H, 'data')
load = lambda n: json.load(open(os.path.join(D, n + '.json'), encoding='utf-8'))
common = load('common'); rounds = [load(f'round{i}') for i in range(1, 5)]
db = {r['id']: r for r in json.load(open(os.path.join(D, 'sources-db.json'), encoding='utf-8'))}
srcs = dict(db); [srcs.update(f.get('sources', {})) for f in [common] + rounds]
branches = {}; [branches.update(f.get('branches', {})) for f in [common] + rounds]
W = common['config']['weights']; errs, warns = [], []
err = lambda s: errs.append(s); warn = lambda s: warns.append(s)
forks, flags_set, scenes = [], set(), []
for r in rounds:
    scenes += r['scenes']
    for sc in r['scenes'] + list(r.get('branches', {}).values()):
        if sc.get('fork'): forks.append((r['round'], sc['fork']))
scenes += common['opening'] + sum(common['ending'].values(), [])
if any(s.get('type') == 'handshake' for s in scenes): flags_set.add('g20-long')   # 오사카 G20 악수(g20.js)가 12초 넘게 잡으면 세우는 깃발
ids = [s['id'] for s in scenes] + list(branches)
dup = {i for i in ids if ids.count(i) > 1}
if dup: err(f'장면 id 중복: {dup}')
allA = allD = common['config']['start']
for rn, f in forks:
    g = [o['grade'] for o in f['options']]
    if g.count('A') != 1: err(f"{f['id']}: A 등급이 {g.count('A')}개")
    for o in f['options']:
        if o['grade'] not in W[f['type']]: err(f"{f['id']}/{o['id']}: {f['type']}에 없는 등급 {o['grade']}")
        flags_set.update(o.get('flags', []))
        for b in o.get('then', []):
            if b not in branches: err(f"{f['id']}/{o['id']}: 가상 전개 장면 없음 {b}")
        if o.get('figures') and o['grade'] != 'A' and not o.get('basis'): warn(f"{f['id']}/{o['id']}: figures {o['figures']} 에 basis(출처) 없음")
        for s in o.get('basis', []):
            if s not in srcs: err(f"{f['id']}/{o['id']}: basis 출처 없음 {s}")
        if o['grade'] != 'A' and f['type'] == 'policy' and not o.get('then'): warn(f"{f['id']}/{o['id']}: 가상 전개(then) 없음")
    if not f['actual'].get('sources'): err(f"{f['id']}: actual.sources 비어 있음")
    for s in f['actual'].get('sources', []):
        if s not in srcs: err(f"{f['id']}: actual 출처 없음 {s}")
    if f['type'] == 'tmi' and not f.get('clue'): err(f"{f['id']}: TMI에 clue 없음")
    if not f.get('reviewed'): warn(f"{f['id']}: reviewed:false")
    allA += W[f['type']]['A']; allD += W[f['type']]['D']
E = common['config']['escape']
if allA > E: err(f'모두 A일 때 {allA} > {E}: 탈출 불가')
if allD <= E: err(f'모두 D일 때 {allD} <= {E}: 죽음 불가')
for s in scenes + list(branches.values()):
    for v in s.get('variants', []):
        if v['if'].lstrip('!') not in flags_set: err(f"{s['id']}: variants.if 깃발을 어느 선택지도 세우지 않음 {v['if']}")
    for k in ('img', 'video'):
        if s.get(k) and not os.path.exists(os.path.join(H, 'media', s[k])): warn(f"{s['id']}: media/{s[k]} 없음")
pol = [f for _, f in forks if f['type'] == 'policy']; tmi = [f for _, f in forks if f['type'] == 'tmi']
print(f"갈림길 {len(pol)}개, TMI {len(tmi)}개, 가상 전개 장면 {len(branches)}개, 출처 {len(srcs) - len(db)}건 새로 추가. 모두A={allA} 모두D={allD} 탈출선={E}")
media_missing = sum(1 for w in warns if '없음' in w and 'media/' in w)
for w in warns:
    if 'media/' not in w: print('경고:', w)
print(f'경고: 그림·영상 파일 없음 {media_missing}건')
for e in errs: print('오류:', e)
sys.exit(1 if errs else 0)
