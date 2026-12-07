// 아베 빙의 스핀오프: 장면 데이터(data/*.json)를 순서대로 재생하는 플레이어 하나.
// 장면 = 그림(또는 영상) + 자막 묶음 (+ 갈림길). 갈림길의 등급이 숨은 의심 점수를 움직이고, 깃발이 뒤 장면 판본을 고른다.
const $ = s => document.querySelector(s);
const SAVE = 'abe-save';
let D, flow = [], S, timers = [], waiting = null;

const fresh = () => ({ i: 0, score: D.config.start, log: [], flags: [], picks: {}, effects: { support: 0, economy: 0, korea: 0, world: 0 }, shown: [] });
const SPEED = location.search.includes('fast') ? 0.03 : 1;   // ?fast : 시험 재생(자막 시간 단축)
const at = (sec, f) => timers.push(setTimeout(f, sec * 1000 * SPEED));
const clear = () => { timers.forEach(clearTimeout); timers = []; waiting = null; };
const has = f => f[0] === '!' ? !S.flags.includes(f.slice(1)) : S.flags.includes(f);
const meter = (show = true) => {                              // 항상 보이는 의심 게이지 (0~100, 탈출선 눈금)
  const m = $('#meter'); if (!m) return; const v = Math.max(0, Math.min(100, S ? S.score : 0));
  m.hidden = !show; m.querySelector('b').style.setProperty('--w', v + '%'); m.querySelector('.v').textContent = v;
  m.querySelector('u').style.left = D.config.escape + '%'; m.classList.toggle('over', v > D.config.escape);
};
const kdate = d => d ? d.replace(/(\d+)-(\d+)-(\d+)/, (_, y, m, dd) => `${y}년 ${+m}월 ${+dd}일`).replace(/(\d+)-(\d+)$/, (_, y, m) => `${y}년 ${+m}월`) : '';
const esc = s => String(s ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const src = ids => (ids || []).map(id => D.sources[id] ? `<a href="${esc(D.sources[id].u)}" target="_blank" rel="noopener">${esc(D.sources[id].t)}</a>` : `<span class="src">[출처 미확인: ${esc(id)}]</span>`).join(' · ');

async function load() {
  const names = ['common', 'round1', 'round2', 'round3', 'round4'];
  const files = await Promise.all(names.map(n => fetch(`data/${n}.json`).then(r => r.json())));
  const [common, ...rounds] = files;
  const db = await fetch('data/sources-db.json').then(r => r.json()).catch(() => []);
  D = { ...common, rounds, sources: {} };
  db.forEach(r => D.sources[r.id] = r);                       // 기존 출처 DB (759건 중 2012~2022)
  files.forEach(f => Object.assign(D.sources, f.sources || {})); // 새로 조사한 출처
  D.branches = Object.assign({}, ...files.map(f => f.branches || {}));
  D.forks = {};
  rounds.forEach(r => r.scenes.forEach(sc => { if (sc.fork) D.forks[sc.fork.id] = { ...sc.fork, round: r.round, scene: sc }; }));
  Object.values(D.branches).forEach(sc => { if (sc.fork) D.forks[sc.fork.id] = { ...sc.fork, scene: sc }; });
  menu();
}
const branchScene = (id, sc) => ({ fiction: true, tag: '가상 전개', imgFallback: sc.img, ...D.branches[id] });
function buildFlow() {                                   // 기본 흐름 + 이미 고른 선택이 연 가상 전개. 판마다 새로 만들어 앞 판이 섞이지 않게 한다
  flow = [
    ...D.opening.map(s => ({ ...s, group: 'opening' })),
    { type: 'text', id: 'concept', ...D.concept },
    ...D.rounds.flatMap(r => [{ type: 'roundtitle', id: `r${r.round}-title`, ...r.title }, ...r.scenes, { type: 'round_end', id: `r${r.round}-end`, round: r.round }]),
    ...D.ending.nara,
    { type: 'ending', id: 'ending' },
    { type: 'result', id: 'result' },
  ];
  for (let i = 0; i < flow.length; i++) {
    const f = flow[i].fork, o = f && S && f.options.find(x => x.id === S.picks[f.id]);
    if (o && o.then) flow.splice(i + 1, 0, ...o.then.map(id => branchScene(id, flow[i])));
  }
}

// ── 타이틀 ──
function menu() {
  if (D) meter(false);
  clear(); S = null;
  $('#panel').className = ''; $('#choice').className = ''; $('#stage').innerHTML = ''; $('#sub').textContent = ''; $('#tag').textContent = $('#date').textContent = '';
  $('#vignette').className = ''; $('#signal').className = ''; $('#skip').hidden = true;
  const saved = localStorage.getItem(SAVE);
  const m = $('#menu'); m.className = 'on';
  m.innerHTML = `<div class="bg" style="${D.title.img ? `background-image:url(media/${esc(D.title.img)})` : ''}">${D.title.video ? `<video autoplay muted loop playsinline src="${(D.config.videoBase || 'media/') + esc(D.title.video)}"></video>` : ''}</div>
  <nav><h1>${esc(D.title.name)}<small>${esc(D.title.sub || '')}</small></h1>
    <button data-go="start">처음부터</button>
    ${saved ? '<button data-go="resume">이어하기</button>' : ''}
    <button data-go="opening">오프닝 다시 보기</button>
    <button data-go="sources">자료와 출처</button></nav>
  <div class="note">${esc(D.title.note || '')}</div>`;
  m.onclick = e => {
    const go = e.target.dataset.go; if (!go) return;
    if (go === 'start' && saved && !confirm('저장된 진행이 지워집니다. 처음부터 시작할까요?')) return;
    m.className = '';
    m.querySelectorAll('video').forEach(v => { v.pause(); v.removeAttribute('src'); v.load(); });   // 제목 영상 내려받기를 멈춰 첫 장면에 회선을 양보
    if (go === 'resume') { S = JSON.parse(saved); buildFlow(); const j = S.id ? flow.findIndex(s => s.id === S.id) : S.i; play(j >= 0 ? j : flow.findIndex(s => s.type === 'ending')); return; }
    S = fresh(); buildFlow();
    if (go === 'start') play(0);
    if (go === 'opening') { S.replay = true; play(0); }
    if (go === 'sources') sourcesPanel();
  };
}

// ── 재생 ──
function play(i) {
  clear();
  $('#choice').className = ''; $('#panel').className = ''; $('#signal').className = '';
  if (i >= flow.length) return menu();
  let sc = flow[i];
  if (sc.if && !has(sc.if)) return play(i + 1);                                           // 깃발이 있을 때만 나오는 장면
  S.i = i; S.id = sc.id; meter(!['result','ending'].includes(sc.type) && !['opening','ending'].includes(sc.group) && !sc.nohud); if (!S.replay) localStorage.setItem(SAVE, JSON.stringify(S));  // 저장은 장면 id로 (가상 전개가 끼어도 같은 자리로 돌아온다)
  (sc.variants || []).some(v => has(v.if) && (sc = { ...sc, ...v, variants: null }));   // 깃발에 따른 판본 (첫 번째 맞는 것)
  if (S.replay && sc.group !== 'opening') return menu();
  $('#skip').hidden = sc.group !== 'opening';
  $('#vignette').className = S.score >= D.config.signals[2].at ? 'on' : '';
  if (sc.type === 'text') return textScene(sc);
  if (sc.type === 'roundtitle') return roundTitle(sc);
  if (sc.type === 'round_end') return roundEnd(sc);
  if (sc.type === 'ending') { const list = S.score <= D.config.escape ? D.ending.escape : D.ending.death; flow.splice(i, 1, ...list.map(x => ({ ...x, group: 'ending' }))); return play(i); }
  if (sc.type === 'result') return result();
  shot(sc);
}

// 다음 장면 영상을 미리 받아 둔다 (장면 사이 끊김 방지). 받아 둔 요소를 그대로 화면에 쓴다.
// 한 번에 하나씩 줄 세워 받는다: 지금 장면 → 다음 → 그 다음. 셋을 동시에 받으면 재생 중인 영상이 끊긴다.
const VB = () => D.config.videoBase || 'media/';
const pre = {};
let queue = [], busy = null;
function preload(sc) {
  if (!sc) return;
  if (sc.video) { if (!pre[sc.video]) { const v = document.createElement('video'); v.preload = 'auto'; v.muted = true; v.setAttribute('playsinline', ''); v.src = VB() + sc.video; v.load(); pre[sc.video] = v; } return pre[sc.video]; }
  if (sc.img) new Image().src = `media/${sc.img}`;
}
function enqueue(scs, current) {                       // current: 지금 화면의 영상 (다 받아진 뒤에 줄을 시작)
  queue = scs.filter(s => s && (s.video || s.img));
  const keep = new Set(queue.map(s => s.video));
  for (const k in pre) if (!keep.has(k) && pre[k] !== busy) { pre[k].removeAttribute('src'); pre[k].load(); delete pre[k]; }   // 안 쓸 것은 내려받기 중단
  if (current) track(current); else pump();
}
function track(v) {                                    // v가 끝까지 받아지면(신호가 없어도 8초 뒤엔) 다음 것을 받는다
  busy = v;
  const done = () => { if (busy !== v) return; busy = null; v.removeEventListener('progress', check); pump(); };
  const check = () => { if (v.duration && v.buffered.length && v.buffered.end(v.buffered.length - 1) >= v.duration - 0.3) done(); };
  v.addEventListener('progress', check); v.addEventListener('error', done, { once: true });
  setTimeout(done, 8000); check();
}
function pump() {
  if (busy) return;
  const sc = queue.shift(); if (!sc) return;
  if (!sc.video) { preload(sc); return pump(); }
  track(preload(sc));
}

function media(sc, cls = '') {
  const w = document.createElement('div'); w.className = 'shot';
  const ph = () => { const d = document.createElement('div'); d.className = 'ph'; d.innerHTML = `${esc(sc.place || '')}\n<small>${esc(sc.id)}</small>`; w.replaceChildren(d); };
  let v = null;
  if (sc.video) {
    v = pre[sc.video] || preload(sc) || pre[sc.video]; delete pre[sc.video];
    v.loop = !!sc.loop; v.muted = !SOUND; v.volume = 1; w.appendChild(v);
    if (!sc.loop) {
      v.ontimeupdate = () => { const r = v.duration - v.currentTime; if (r < 1.2) v.volume = Math.max(0, r / 1.2); };   // 끝나기 전 소리 줄이기
      v.onended = () => v.classList.add('held');                                                                      // 마지막 프레임에서 천천히 줌
    }
  }
  else if (sc.img) { const im = new Image(); im.className = `cam-${sc.cam || 'push'}`; im.alt = ''; im.onerror = () => { if (sc.imgFallback && im.src.indexOf(sc.imgFallback) < 0) im.src = `media/${sc.imgFallback}`; else ph(); }; im.src = `media/${sc.img}`; w.appendChild(im); }
  else ph();
  const bg = $('#stage');
  bg.querySelectorAll('.text-scene,.roundtitle').forEach(x => { x.style.transition = 'opacity .8s'; x.style.opacity = 0; setTimeout(() => x.remove(), 800); });   // 글 상자·장 제목은 다음 장면이 오면 바로 걷는다
  bg.appendChild(w); [...bg.querySelectorAll('.shot')].slice(0, -2).forEach(x => x.remove());
  let shown = false;
  const go = () => { if (shown) return; shown = true; w.classList.add('on'); if (v) v.play().catch(() => {}); };
  const wait = v && v.readyState < 3;                       // 아직 안 받아졌으면 받아질 때까지(최대 2.5초) 앞 장면을 유지
  if (wait) v.addEventListener('canplay', go, { once: true });
  setTimeout(go, wait ? 2500 : 30);
  enqueue([flow[S.i + 1], flow[S.i + 2]], v);
  return w;
}

function shot(sc) {
  media(sc);
  $('#date').textContent = kdate(sc.date);
  const tag = $('#tag'); tag.textContent = sc.tag ?? '재구성한 가상 장면'; tag.className = sc.fiction ? 'fiction' : '';
  const subs = sc.subs || [];
  let n = 0;
  const step = () => {
    if (n >= subs.length) { say(''); return sc.fork ? fork(sc) : at(sc.hold ?? 1.2, next); }
    const line = subs[n++]; say(line); hold(line, step);
  };
  at(sc.delay ?? 1, step);
}
function hold(line, f, dur) {                            // 짧은 줄은 길이만큼 기다렸다 넘기고, 40자 넘는 줄은 클릭할 때까지 둔다
  waiting = f;
  if (line.length > 40 && SPEED === 1) $('#sub').classList.add('wait');
  else at(dur ?? Math.min(8, 1.6 + line.length * 0.06), f);
}
function say(line) {
  const el = $('#sub'); el.className = '';
  const m = line.match(/^([^:：()（]{1,8})[:：]\s*(.+)$/s);
  if (m) el.innerHTML = `<span class="who">${esc(m[1])}</span>${esc(m[2])}`;
  else { el.textContent = line; if (!/^[(（]/.test(line)) el.className = 'narr'; }
}
const next = () => play(S.i + 1);
let SOUND = localStorage.getItem('abe-sound') !== 'off';
$('#snd').onclick = () => { SOUND = !SOUND; localStorage.setItem('abe-sound', SOUND ? 'on' : 'off'); $('#snd').textContent = SOUND ? '소리 켬' : '소리 끔'; document.querySelectorAll('#stage video').forEach(v => v.muted = !SOUND); };
$('#snd').textContent = SOUND ? '소리 켬' : '소리 끔';
function advance() { if (waiting) { const f = waiting; clear(); f(); } }

function textScene(sc) {
  media({ ...sc, img: sc.img, cam: 'drift' }); say('');   // 앞 장면 자막을 걷는다
  const d = document.createElement('div'); d.className = 'text-scene fade';
  d.innerHTML = `<p>${esc(sc.lines.join('\n'))}</p><button>${esc(sc.button || '다음')}</button>`;   // 단추를 글 아래에 같이 둔다 (글이 길어도 안 가림)
  d.querySelector('button').onclick = next; $('#stage').appendChild(d); d.querySelector('button').focus();
  $('#date').textContent = ''; $('#tag').textContent = ''; $('#choice').className = '';
}
function roundTitle(sc) {
  media(sc);
  const d = document.createElement('div'); d.className = 'roundtitle fade'; d.innerHTML = `<div><b>${esc(sc.name)}</b><span>${esc(sc.years)}</span></div>`; $('#stage').appendChild(d);
  $('#date').textContent = ''; $('#tag').textContent = ''; say('');
  waiting = next; at(sc.video ? 8.5 : 5, next);
}

// ── 갈림길 ──
const voicesHtml = f => (f.voices || []).map(v => `<p><b class="${v.side === '찬' ? 'pro' : 'con'}">${esc(v.side)}</b><span>${esc(v.who)}</span> ${esc(v.line)}</p>`).join('');
function fork(sc) {
  const f = sc.fork; const c = $('#choice');
  // 상황 자료: 갈림길 위에 뜨는 작은 상자 (제도·경위·구도). 아베의 실제 결정은 적지 않는다
  const brief = f.brief?.length ? `<div class="brief" hidden><h3>${esc(f.name)}${f.ja ? ` <span class="ja">(${esc(f.ja)})</span>` : ''}</h3>
    ${f.brief.map(b => `<h4>${esc(b.h)}</h4><p>${esc(b.p)}</p>`).join('')}<p class="src">${esc(kdate(f.date))} 시점의 자료. 근거 자료는 이 장이 끝난 뒤에 볼 수 있다.</p><button class="close" type="button">닫기</button></div>` : '';
  c.innerHTML = brief + `${f.voices?.length ? `<div class="voices">${voicesHtml(f)}</div>` : ''}<div class="q">${esc(f.question || '')}${brief ? '<button class="info" type="button">상황 자료 보기</button>' : ''}</div>` + f.options.map(o => `<button data-o="${o.id}">${esc(o.line)}</button>`).join('');
  c.className = 'on'; c.querySelector('button[data-o]').focus();
  const bx = c.querySelector('.brief');
  if (bx) { c.querySelector('.info').onclick = () => { bx.hidden = false; bx.querySelector('.close').focus({ preventScroll: true }); bx.scrollTop = 0; }; bx.querySelector('.close').onclick = () => { bx.hidden = true; c.querySelector('button[data-o]').focus(); }; }
  enqueue([...f.options.map(o => o.then && D.branches[o.then[0]]), flow[S.i + 1]]);   // 고르는 동안 각 선택지의 첫 장면을 받아 둔다
  c.onclick = e => {
    const o = f.options.find(x => x.id === e.target.dataset.o); if (!o) return;
    c.className = ''; c.onclick = null;
    const w = D.config.weights[f.type][o.grade] ?? 0;
    S.score += w; S.picks[f.id] = o.id; S.log.push({ fork: f.id, opt: o.id, grade: o.grade, delta: w, score: S.score });
    meter(); if (w > 0) { const m = $('#meter'); m.classList.remove('up'); void m.offsetWidth; m.classList.add('up'); }
    (o.flags || []).forEach(fl => !S.flags.includes(fl) && S.flags.push(fl));
    Object.entries(o.effects || {}).forEach(([k, v]) => S.effects[k] = (S.effects[k] || 0) + v);
    if (o.then) flow.splice(S.i + 1, 0, ...o.then.map(id => ({ fiction: true, tag: '가상 전개', imgFallback: sc.img, ...D.branches[id] })));
    const lines = [o.react].filter(Boolean);
    const sig = D.config.signals.find(s => S.score >= s.at && !S.shown.includes(s.at));
    if (sig) { S.shown.push(sig.at); at(lines.length ? 3 : 1, () => { $('#signal').textContent = sig.text; $('#signal').className = 'on'; }); }
    let n = 0; const step = () => { if (n >= lines.length) { say(''); return at(sig ? 4 : 1, next); } const l = lines[n++]; say(l); hold(l, step, 4.5); };
    step();
  };
}

// ── 라운드 끝: 신문 1면 → 갈림길 하나씩(당신의 길 · 아베의 길) ──
const strip = s => String(s || '').replace(/^[「『]|[」』]$/g, '').replace(/^\(가상 전개\)\s*/, '');
function roundForks(r) {                                  // 이 장의 갈림길: 당신(o)·아베(a)·갈라졌나(diff)·의심 변화(delta)
  return r.scenes.filter(s => s.fork).map(s => {
    const f = D.forks[s.fork.id], o = f.options.find(x => x.id === S.picks[f.id]) || f.options[0], a = f.options.find(x => x.grade === 'A') || f.options[0];
    const l = S.log.find(x => x.fork === f.id);
    return { f, o, a, diff: o.grade !== 'A', delta: l ? l.delta : 0, img: `media/${esc(s.img)}`, yours: `media/${esc((o.then && D.branches[o.then[0]]?.img) || s.img)}` };
  });
}
function roundEnd(sc) {                                   // 장 끝의 1면: 제목·부제·사진·머리기사는 모두 「처음 갈라진 갈림길」 하나를 기준으로 한다
  const r = D.rounds[sc.round - 1], fx = roundForks(r), pol = fx.filter(x => x.f.type === 'policy'), paper = r.paper;
  const diff = pol.filter(x => x.diff), lead = diff[0] || pol[pol.length - 1];
  const ym = d => kdate(d).replace(/ \d+일$/, '');                                        // 본문은 연·월만 (날짜는 제호 옆에 한 번)
  const nodate = t => String(t || '').replace(/^\d{4}\.\d{1,2}\.\d{1,2}\s*/, '');                   // 요약 앞의 「2013.1.22」는 뺀다 (연·월을 앞에 쓰므로)
  const body = pol.map(x => {
    const t = x.diff ? (x.o.outcome || x.o.why) : `${nodate(x.f.actual.summary)} ${x.f.actual.after || ''}`;
    const pre = /\d{4}[년.]/.test(t.slice(0, 40)) ? '' : `${ym(x.f.date)}, `;             // 첫 문장에 이미 날짜가 있으면 앞에 또 쓰지 않는다
    return `<p>${esc(pre)}${esc(t)}</p>`;
  }).join('');
  const h1 = lead.diff ? (lead.o.head || strip(lead.o.outcome)) : paper.headline, h2 = lead.diff ? (lead.o.sub || '') : (paper.sub || paper.lead || '');
  show('news', `<div class="mast"><b>東京日報</b><small>${esc(kdate(paper.date || pol[pol.length - 1].f.date))} · 조간 · 제1면</small></div>
  <h1>${esc(h1.replace(/\s*—\s*/g, ', '))}</h1><h2>${esc(h2)}</h2>
  <div class="body"><figure><div class="pic" style="background-image:url(${lead.diff ? lead.yours : lead.img})"></div><figcaption>${esc((lead.diff && lead.o.then && D.branches[lead.o.then[0]]?.place) || lead.f.scene.place || '')}</figcaption></figure><div class="cols">${body}</div></div>
  <p class="foot">${diff.length ? `(가상 전개: 당신은 ${esc(diff.map(x => x.f.name).join('·'))}에서 아베와 다른 길을 골랐다. 이 1면은 그 선택을 따라 다시 쓴 것이다)` : '(당신은 이 장의 갈림길에서 모두 아베와 같은 길을 골랐다. 실제 1면에 가까운 요약이다)'}</p>
  <button class="next">다음 ▸</button>`);
  $('#panel .next').onclick = () => detail(sc, 0);
}
function detail(sc, i) {
  const r = D.rounds[sc.round - 1], fx = roundForks(r), x = fx[i], f = x.f;
  const pct = Math.max(0, Math.min(100, S.score));
  const chain = a => `<ol>${a.filter(Boolean).map(s => `<li>${esc(s)}</li>`).join('')}</ol>`;
  show('det', `<header><button class="nav" data-d="-1" ${i ? '' : 'disabled'}>◂</button><div><h1>${esc(f.name)}${f.ja ? `<span class="ja">(${esc(f.ja)})</span>` : ''}</h1></div><button class="nav" data-d="1" ${i < fx.length - 1 ? '' : 'disabled'}>▸</button></header>
  <div class="two">
    <section class="you"><div class="pic" style="background-image:url(${x.yours})"><span>당신의 길</span></div><b>${esc(strip(x.o.line))}</b>${chain(x.diff ? [(x.o.why || '').length > 12 && x.o.why, x.o.outcome, x.o.react] : ['아베와 같은 길.', x.o.react])}</section>
    <section class="abe"><div class="pic" style="background-image:url(${x.img})"><span>아베의 길</span></div><b>${esc(strip(x.a.line))}</b><dl>${[['그때 상황', f.actual.context], [f.type === 'tmi' ? '아베는' : '아베의 결정', f.actual.summary], ['그 뒤', f.actual.after]].filter(p => p[1]).map(p => `<dt>${p[0]}</dt><dd>${esc(p[1])}</dd>`).join('')}</dl></section>
  </div>
  <div class="strip">${fx.map((y, j) => `<div class="th ${j === i ? 'cur' : ''} ${y.diff ? 'diff' : ''}" data-i="${j}" style="background-image:url(${y.img})"><span>${esc(y.f.name)}</span></div>`).join('')}</div>
  <footer><div class="meter"><b>의심 ${pct}%</b><i style="--w:${pct}%"></i></div><button class="next">다음 ▸</button></footer>`);
  const p = $('#panel');
  p.querySelectorAll('.nav').forEach(b => b.onclick = () => detail(sc, i + +b.dataset.d));
  p.querySelector('.strip').onclick = e => { const el = e.target.closest('.th'); if (el) detail(sc, +el.dataset.i); };
  p.querySelector('.next').onclick = next;
}
function show(cls, html) {                                // 전면 화면 하나 (신문·결산·갈림길)
  clear(); $('#choice').className = ''; say(''); $('#date').textContent = $('#tag').textContent = '';
  const p = $('#panel'); p.className = `on ${cls}`; p.scrollTop = 0; p.innerHTML = html;
}
function panel(html, onNext, label = '다음 ▸') {
  clear(); $('#choice').className = ''; say(''); $('#date').textContent = $('#tag').textContent = '';
  const p = $('#panel'); p.className = 'on'; p.scrollTop = 0;
  p.innerHTML = `<div class="ptop"><button class="next">${label}</button></div>` + html;   // 단추는 위 띠에 (아래 고정 단추가 표를 가리던 문제)
  p.querySelector('.next').onclick = onNext;
}

// ── 결산 ──
function result() {
  localStorage.removeItem(SAVE);
  const log = S.log, W = 900, H = 260, pad = 40;
  const pts = [[pad, H - pad - D.config.start * 2], ...log.map((l, i) => [pad + (i + 1) * (W - 2 * pad) / log.length, H - pad - Math.max(0, Math.min(100, l.score)) * 2])];
  const esc50 = H - pad - D.config.escape * 2;
  const svg = `<svg viewBox="0 0 ${W} ${H}"><line x1="${pad}" x2="${W - pad}" y1="${esc50}" y2="${esc50}" stroke="#a44" stroke-dasharray="4"/><text x="${W - pad}" y="${esc50 - 6}" fill="#a44" font-size="12" text-anchor="end">탈출선 ${D.config.escape}</text>
    <polyline fill="none" stroke="#ffd080" stroke-width="2" points="${pts.map(p => p.join(',')).join(' ')}"/>${pts.slice(1).map((p, i) => `<circle cx="${p[0]}" cy="${p[1]}" r="3" fill="${log[i].delta > 0 ? '#f66' : '#8c8'}"><title>${esc(D.forks[log[i].fork]?.name || log[i].fork)} ${log[i].delta > 0 ? '+' : ''}${log[i].delta}</title></circle>`).join('')}
    <text x="${pad}" y="${H - 12}" fill="#888" font-size="12">${kdate(flow.find(s => s.date)?.date)}</text><text x="${W - pad}" y="${H - 12}" fill="#888" font-size="12" text-anchor="end">2022년 7월 8일</text></svg>`;
  const policy = log.filter(l => D.forks[l.fork]?.type === 'policy'), tmi = log.filter(l => D.forks[l.fork]?.type === 'tmi');
  const row = l => { const f = D.forks[l.fork], o = f.options.find(x => x.id === l.opt), a = f.options.find(x => x.grade === 'A'); const same = (o.figures || []).filter(k => k !== 'abe').map(k => D.figures[k]).join(', '); return `<tr><td>${kdate(f.date)}<br><small>${esc(f.name || '')}</small></td><td class="you">${esc(o.line)}${o.grade !== 'A' ? `<br><small>${esc(o.why || '')}</small>` : ''}${same ? `<br><small>같은 쪽: ${esc(same)}</small>` : ''}</td><td>${esc(a?.line || f.actual.summary)}<br><small>${esc(f.actual.summary)}</small></td><td class="src">${src(f.actual.sources)}</td></tr>`; };
  const tl = policy.map(l => { const f = D.forks[l.fork], o = f.options.find(x => x.id === l.opt); return `<tr><td>${kdate(f.date)}</td><td class="you">${esc(o.outcome || o.line)}${o.grade !== 'A' ? '<span class="fic">가상 전개</span>' : ''}</td><td>${esc(f.actual.after || f.actual.summary)}</td></tr>`; }).join('');
  // 성향 비교: 그 갈림길에서 입장이 출처로 확인되는 인물만, 6개 이상
  const fig = Object.entries(D.figures).map(([k, name]) => {
    const asked = policy.filter(l => D.forks[l.fork].options.some(o => (o.figures || []).includes(k)));
    const hit = asked.filter(l => (D.forks[l.fork].options.find(o => o.id === l.opt).figures || []).includes(k));
    return { name, n: asked.length, hit: hit.length, rate: asked.length ? hit.length / asked.length : 0 };
  }).filter(f => f.n >= D.config.minFigure).sort((a, b) => b.rate - a.rate);
  const escd = S.score <= D.config.escape;
  panel(`<h1>${escd ? '빠져나왔다' : '빠져나오지 못했다'}</h1><p>의심 합계 <b>${Math.max(0, Math.min(100, S.score))}</b> (${escd ? '≤' : '>'} ${D.config.escape}). 큰 갈림길 ${policy.filter(l => l.grade === 'A').length}/${policy.length} 일치, 사소한 취향 ${tmi.filter(l => l.grade === 'A').length}/${tmi.length} 일치.</p>
  <h2>1. 의심은 어디서 올랐나</h2>${svg}
  <h2>2. 갈림길마다: 당신 / 실제 아베 / 왜 / 출처</h2><table><tr><th>때</th><th>당신</th><th>실제 아베</th><th>출처</th></tr>${policy.map(row).join('')}</table>
  <h2>2-1. 당신이 만든 일본 · 실제 일본</h2><table><tr><th>때</th><th>당신의 일본</th><th>실제 일본</th></tr>${tl}</table>
  <h2>사소한 취향</h2><table>${tmi.map(row).join('')}</table>
  <h2>3. 이 갈림길들에서 당신과 같은 쪽에 선 사람</h2><p><small>각 갈림길에서 그 입장을 공개적으로 밝힌 것이 출처로 확인되는 인물만 셉니다. 일치율 = 같은 선택 ÷ 그 인물의 입장이 있는 갈림길. 성향 진단이 아닙니다.</small></p>
  <table>${fig.map(f => `<tr><td>${esc(f.name)}</td><td>${Math.round(f.rate * 100)}%</td><td><small>${f.hit}/${f.n}</small></td></tr>`).join('') || '<tr><td>입장이 확인된 갈림길이 6개를 넘는 인물이 없습니다.</td></tr>'}</table>
  <h2>4. 연표 2012–2022</h2><table>${(D.timeline || []).map(t => `<tr><td>${esc(kdate(t.d))}</td><td>${esc(t.t)}${t.fork && D.forks[t.fork] ? ` <small class="you">갈림길 · ${esc(D.forks[t.fork].name)}</small>` : ''}</td></tr>`).join('')}</table>
  <h2>5. 용어</h2><table>${(D.glossary || []).map(g => `<tr><td><b>${esc(g.k)}</b></td><td>${esc(g.v)}</td></tr>`).join('')}</table>
  <h2>6. 확인 문제</h2><p><small>답을 고르면 바로 맞는지 보여 줍니다. 점수는 남기지 않습니다.</small></p>
  ${(D.quiz || []).map((q, i) => `<div class="qz" data-a="${q.a}"><p><b>Q${i + 1}.</b> ${esc(q.q)}</p>${q.o.map((o, j) => `<button data-j="${j}">${esc(o)}</button>`).join('')}<p class="why" hidden>${esc(q.why)}</p></div>`).join('')}
  <p><small>${esc(D.title.note || '')}</small></p>`, menu, '처음으로');
  $('#panel').querySelectorAll('.qz').forEach(d => d.onclick = e => {
    const b = e.target.closest('button[data-j]'); if (!b || d.classList.contains('done')) return;
    d.classList.add('done'); b.classList.add(+b.dataset.j === +d.dataset.a ? 'ok' : 'ng');
    d.querySelectorAll('button')[+d.dataset.a].classList.add('ok'); d.querySelector('.why').hidden = false;
  });
}
function sourcesPanel() {
  const used = new Set(); Object.values(D.forks).forEach(f => { (f.actual.sources || []).forEach(s => used.add(s)); f.options.forEach(o => (o.basis || []).forEach(s => used.add(s))); });
  const rows = [...used].map(id => D.sources[id]).filter(Boolean).sort((a, b) => (a.d || '').localeCompare(b.d || ''));
  panel(`<h1>자료와 출처</h1><p><small>${esc(D.title.note || '')} 갈림길·취향·가상 전개의 근거로 쓴 자료 ${rows.length}건. 기존 「도쿄 특파원」 출처 자료실의 자료는 같은 번호를 씁니다.</small></p>
  <table>${rows.map(r => `<tr><td>${esc(r.d || '')}</td><td><a href="${esc(r.u)}" target="_blank" rel="noopener">${esc(r.t)}</a><br><small>${esc(r.o || '')}</small></td></tr>`).join('')}</table>`, menu, '돌아가기');
}

// ── 입력 ──
$('#sub').onclick = advance; $('#stage').onclick = advance;
$('#skip').onclick = () => { const j = flow.findIndex(s => s.group !== 'opening'); S.replay ? menu() : play(j); };
addEventListener('keydown', e => {
  if (e.key === 'Escape') { const bx = document.querySelector('#choice .brief:not([hidden])'); return bx ? bx.querySelector('.close').click() : menu(); }
  if ([' ', 'Enter', 'ArrowRight'].includes(e.key) && !e.target.closest('button')) { e.preventDefault(); advance(); }
});
window.dbg = { play: i => play(i), jump: id => play(flow.findIndex(s => s.id === id)), S: () => S };
load();
