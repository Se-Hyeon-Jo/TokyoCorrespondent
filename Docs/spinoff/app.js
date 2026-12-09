// 아베 빙의 스핀오프: 장면 데이터(data/*.json)를 순서대로 재생하는 플레이어 하나.
// 장면 = 그림(또는 영상) + 자막 묶음 (+ 갈림길). 갈림길의 등급이 숨은 의심 점수를 움직이고, 깃발이 뒤 장면 판본을 고른다.
const $ = s => document.querySelector(s);
const SAVE = 'abe-save';
let D, flow = [], S, timers = [], waiting = null, SCENE = 0;   // SCENE: 장면이 바뀔 때마다 +1. 앞 장면 영상이 늦게 준비돼 뒤늦게 켜지는 자막·효과음 시계를 버리는 데 쓴다

const fresh = () => ({ i: 0, score: D.config.start, log: [], flags: [], picks: {}, effects: { support: 0, economy: 0, korea: 0, world: 0 }, shown: [] });
const SPEED = location.search.includes('fast') ? 0.03 : 1;   // ?fast : 시험 재생(자막 시간 단축)
const at = (sec, f) => timers.push(setTimeout(f, sec * 1000 * SPEED));
let ticks = [];
const clear = () => { $('#cite').textContent = ''; timers.forEach(clearTimeout); timers = []; ticks.forEach(clearInterval); ticks = []; waiting = null; AU.gen = (AU.gen || 0) + 1; };   // gen: 장면·줄이 바뀐 뒤 늦게 도착한 효과음은 버린다
const has = f => f[0] === '!' ? !S.flags.includes(f.slice(1)) : S.flags.includes(f);
const meter = (show = true) => {                              // 항상 보이는 의심 게이지 (0~100, 탈출선 눈금)
  const m = $('#meter'); if (!m) return; const v = Math.max(0, Math.min(100, S ? S.score : 0));
  m.hidden = !show; m.querySelector('b').style.setProperty('--w', v + '%'); m.querySelector('.v').textContent = v;
  m.querySelector('u').style.left = D.config.escape + '%'; m.classList.toggle('over', v > D.config.escape);
};
const kdate = d => d ? d.replace(/(\d+)-(\d+)-(\d+)/, (_, y, m, dd) => `${y}년 ${+m}월 ${+dd}일`).replace(/(\d+)-(\d+)$/, (_, y, m) => `${y}년 ${+m}월`) : '';
const esc = s => String(s ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
// 출처 한 줄: 자료 id(또는 그냥 글)를 「발행처」 이름만 짧게. 화면을 가리지 않게 아주 작게 쓴다 (2026-12-09). 전체 목록은 메뉴의 「출처」
const ORG = { '国立国会図書館 国会会議録': '国会会議録', '東京オリンピック・パラリンピック競技大会組織委員会': '東京2020組織委員会', '政策研究大学院大学・東京大学東洋文化研究所': '「世界と日本」DB' };
const org = o => { o = String(o || '').replace(/\s*[（(][^）)]*[）)]/g, '').trim(); return ORG[o] || (/^[\x00-\x7f]/.test(o) ? o : o.split(/\s/)[0]); };
const cite = ids => [...new Set([].concat(ids || []).flatMap(id => D.sources[id] ? (D.sources[id].s ? [D.sources[id].s] : org(D.sources[id].o).split('・')) : [id]))].filter(Boolean).join(' · ');   // 「内閣府・財務省・日本銀行」 같은 공동 발표는 나눠서 겹침을 없앤다
const citeS = ids => { const t = cite(ids); return t ? ` <small class="cite">${esc(t)}</small>` : ''; };   // 글 끝에 붙는 작은 출처
const citeP = (ids, cls = 'cite') => { const t = cite(ids); return t ? `<p class="${cls}">출처 ${esc(t)}</p>` : ''; };

const VQ = (() => { const v = document.currentScript && new URL(document.currentScript.src).searchParams.get('v'); return v ? `?v=${v}` : ''; })();   // 배포 꼬리표(app.js?v=…)를 데이터 파일에도 붙여, 배포 뒤에도 옛 장면 순서가 캐시로 남지 않게
async function load() {
  const names = ['common', 'round1', 'round2', 'round3', 'round4'];
  const files = await Promise.all(names.map(n => fetch(`data/${n}.json${VQ}`).then(r => r.json())));
  const [common, ...rounds] = files;
  const db = await fetch(`data/sources-db.json${VQ}`).then(r => r.json()).catch(() => []);
  D = { ...common, rounds, sources: {} };
  D.leaning = await fetch(`data/leaning.json${VQ}`).then(r => r.json()).catch(() => null);   // 결산: 선택지 점수표·정당 자리 (노션 「판단 기준」)
  D.voice = await fetch(`data/voice.json${VQ}`).then(r => r.json()).catch(() => ({}));   // 자막 한 줄 → 일본어 음성 파일
  db.forEach(r => D.sources[r.id] = r);                       // 기존 출처 DB (759건 중 2012~2022)
  files.forEach(f => Object.assign(D.sources, f.sources || {})); // 새로 조사한 출처
  D.branches = Object.assign({}, ...files.map(f => f.branches || {}));
  D.forks = {};
  rounds.forEach(r => r.scenes.forEach(sc => { if (sc.fork) D.forks[sc.fork.id] = { ...sc.fork, round: r.round, scene: sc }; }));
  Object.values(D.branches).forEach(sc => { if (sc.fork) D.forks[sc.fork.id] = { ...sc.fork, scene: sc }; });
  menu();
}
const branchScene = (id, sc) => ({ fiction: true, tag: '가상 전개', imgFallback: sc.img, amb: 'office', ...D.branches[id] });   // 가상 전개는 그림만이라 실내 환경음을 깐다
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


// ── 소리: 음악(영화처럼 계속)·효과음·환경음. 파일 이름은 common.json의 audio에서 찾는다. 첫 클릭 뒤에만 소리가 난다 ──
const AU = { ctx: null, bus: null, buf: {}, pending: {}, music: null, musicId: null, amb: null, ambId: null };
const AUD = () => D.audio || { music: {}, amb: {}, sfx: {} };
function auInit() {
  if (AU.ctx) return AU.ctx; const C = window.AudioContext || window.webkitAudioContext; if (!C) return null;
  const ctx = AU.ctx = new C(); AU.master = ctx.createGain(); AU.master.gain.value = SOUND ? 1 : 0; AU.master.connect(ctx.destination);
  const mk = g => { const n = ctx.createGain(); n.gain.value = g; n.connect(AU.master); return n; };
  AU.bus = { music: mk(AU.MUSIC = 0.28), amb: mk(0.35), sfx: mk(0.7), voice: mk(1) }; return ctx;
}
function auBuf(name) {                                        // 파일을 받아 풀어 둔다 (다음 장면 것은 미리)
  if (!name || !AU.ctx) return Promise.resolve(null);
  if (AU.buf[name]) return Promise.resolve(AU.buf[name]);
  if (!AU.pending[name]) AU.pending[name] = fetch(VB() + name).then(r => r.ok ? r.arrayBuffer() : Promise.reject()).then(b => AU.ctx.decodeAudioData(b)).then(d => AU.buf[name] = d).catch(() => null);
  return AU.pending[name];
}
const fade = (g, to, sec) => { const t = AU.ctx.currentTime; g.gain.cancelScheduledValues(t); g.gain.setValueAtTime(g.gain.value, t); g.gain.linearRampToValueAtTime(to, t + sec); };
async function auLoop(slot, name, bus, vol, xf) {              // 음악·환경음 자리 하나: 같은 파일이면 그대로, 바뀌면 겹쳐서 바꾼다
  if (!AU.ctx) return;
  if (AU[slot + 'Id'] === name) { if (AU[slot] && AU[slot].vol !== vol) { fade(AU[slot].g, vol, xf); AU[slot].vol = vol; } return; }
  const old = AU[slot]; AU[slot + 'Id'] = name; AU[slot] = null;
  if (old) { fade(old.g, 0, xf); setTimeout(() => { try { old.s.stop(); } catch (e) {} }, xf * 1000 + 100); }
  if (!name) return;
  const d = await auBuf(name); if (!d || AU[slot + 'Id'] !== name || AU[slot]) return;
  const s = AU.ctx.createBufferSource(); s.buffer = d; s.loop = true; const g = AU.ctx.createGain(); g.gain.value = 0; s.connect(g); g.connect(AU.bus[bus]); s.start(); fade(g, vol, xf);
  AU[slot] = { s, g, vol };
}
const music = id => auLoop('music', id ? AUD().music[id] || null : null, 'music', 1, 2.5);          // id: 'calm'|'tense'|'storm'|'end'|null(끔)
const amb = (id, vol = 1) => auLoop('amb', id ? AUD().amb[id] || null : null, 'amb', vol, 1);
async function sfx(id, vol = 1, rate = 1) {
  if (!AU.ctx) return; const g0 = AU.gen; const d = await auBuf(AUD().sfx[id]); if (!d || AU.gen !== g0) return;
  const s = AU.ctx.createBufferSource(); s.buffer = d; s.playbackRate.value = rate; const g = AU.ctx.createGain(); g.gain.value = vol; s.connect(g); g.connect(AU.bus.sfx); s.start();
  (AU.live ||= new Set()).add({ s, g }); s.onended = () => AU.live.forEach(x => x.s === s && AU.live.delete(x)); return s;
}
function hushSfx() { if (!AU.live) return; AU.live.forEach(x => { fade(x.g, 0, 0.5); setTimeout(() => { try { x.s.stop(); } catch (e) {} }, 600); }); AU.live.clear(); }   // 장면이 바뀌면 울리던 효과음을 끈다
function voice(line, cb) {                              // 일본어 음성: 있으면 틀고, 길이를 알려 준다 (없으면 null)
  const f = D.voice && D.voice[line]; if (!f || !AU.ctx) return cb(null);
  auBuf(f).then(d => { if (AU.voiceLine !== line) return; if (d) { const sr = AU.ctx.createBufferSource(); sr.buffer = d; sr.connect(AU.bus.voice); sr.start(); AU.voice = sr; } cb(d); });
}
const stopVoice = () => { if (AU.voice) { try { AU.voice.stop(); } catch (e) {} AU.voice = null; } };
const preVoice = sc => { if (!AU.ctx || !sc || !D.voice) return; [...(sc.subs || []), ...(sc.variants || []).flatMap(v => v.subs || []), ...(sc.swap || []).map(w => w.to)].forEach(l => D.voice[l] && auBuf(D.voice[l])); };
// 경보: 여러 휴대폰이 엇갈려 울리듯 반복하고 화면이 붉게 깜박인다. stop()까지 계속
let ALARM = null;
function alarm(a) {
  stopAlarm(); const live = [], tos = [], st = $('#stage'); let dead = false; st.classList.add('alarm');
  const ring = () => { [[0, 1, a.vol], [0.35, 1.06, a.vol * 0.7], [0.8, 0.94, a.vol * 0.55]].slice(0, a.phones || 3).forEach(([d, r, v]) => tos.push(setTimeout(() => sfx(a.sfx, v, r).then(x => { if (!x) return; if (dead) { try { x.stop(); } catch (e) {} } else live.push(x); }), d * 1000))); };
  ring(); const id = setInterval(ring, a.every * 1000);   // 자막 넘김(clear)에도 끊기지 않게 ticks에 넣지 않는다
  ALARM = { stop() { dead = true; clearInterval(id); tos.forEach(clearTimeout); live.forEach(x => { try { x.stop(); } catch (e) {} }); st.classList.remove('alarm'); } };
}
function stopAlarm() { if (ALARM) { ALARM.stop(); ALARM = null; } }
const duck = on => { if (AU.bus) fade(AU.bus.music, on ? AU.MUSIC * 0.5 : AU.MUSIC, 0.6); };      // 자막이 떠 있는 동안 음악을 절반으로
function auScene(sc) {                                        // 장면에 적힌 음악·환경음. 안 적혀 있으면 앞 장면 것이 이어진다
  if (!AU.ctx) return; preVoice(sc);
  if ('music' in sc) music(sc.music);
  if ('amb' in sc) amb(sc.amb, sc.video ? 0.4 : 1); else if (sc.video && AU.amb) amb(AU.ambId && Object.keys(AUD().amb).find(k => AUD().amb[k] === AU.ambId), 0.4);
}
const auPre = scs => { if (!AU.ctx) return; scs.filter(Boolean).forEach(sc => { preVoice(sc); const a = AUD(); auBuf(a.music[sc.music]); auBuf(a.amb[sc.amb]); (sc.sfx || []).forEach(x => auBuf(a.sfx[x[0]])); if (sc.fork) { auBuf(a.music.tense); auBuf(a.sfx['ui-open']); } }); };   // 갈림길 음악은 두 장면 앞에서 미리
addEventListener('pointerdown', () => { if (!auInit()) return; AU.ctx.resume(); if ($('#menu').classList.contains('on')) music('title'); }, { once: true });

// ── 타이틀 ──
function menu() { stopAlarm(); hushSfx(); SCENE++;
  if (D) meter(false);
  clear(); S = null;
  $('#panel').className = ''; $('#choice').className = ''; $('#stage').innerHTML = ''; $('#sub').textContent = ''; $('#tag').textContent = $('#date').textContent = '';
  $('#vignette').className = ''; $('#skip').hidden = true;
  const saved = localStorage.getItem(SAVE);
  const m = $('#menu'); m.className = 'on'; if (AU.ctx) { music('title'); amb(null); }
  m.innerHTML = `<div class="bg" style="${D.title.img ? `background-image:url(media/${esc(D.title.img)})` : ''}">${D.title.video ? `<video autoplay muted loop playsinline src="${(D.config.videoBase || 'media/') + esc(D.title.video)}"></video>` : ''}</div>
  <nav><h1>${esc(D.title.name)}<small>${esc(D.title.sub || '')}</small></h1>
    <button data-go="start">처음부터</button>
    ${saved ? '<button data-go="resume">이어하기</button>' : ''}
    <button data-go="opening">오프닝 다시 보기</button>
    <button data-go="sources">자료와 출처</button></nav>
  <div class="note">${esc(D.title.note || '')}</div>`;
  enqueue(D.opening.slice(0, 2), m.querySelector('video'));   // 제목을 보는 동안 첫 두 장면 영상을 미리 받아 둔다 (처음 켤 때 걸어가는 장면이 늦게 나오던 것)
  m.onclick = e => {
    const go = e.target.dataset.go; if (!go) return;
    if (go === 'start' && saved && !e.target.dataset.sure) { e.target.dataset.sure = 1; e.target.textContent = '한 번 더 누르면 처음부터 (저장 지워짐)'; return; }   // confirm()은 막힌 브라우저가 있어 화면 안에서 확인
    m.className = '';
    m.querySelectorAll('video').forEach(v => { v.pause(); v.removeAttribute('src'); v.load(); });   // 제목 영상 내려받기를 멈춰 첫 장면에 회선을 양보
    if (go === 'resume') { S = { ...fresh(), ...JSON.parse(saved) }; buildFlow(); const j = S.id ? flow.findIndex(s => s.id === S.id) : S.i; play(j >= 0 ? j : flow.findIndex(s => s.type === 'ending')); return; }   // 옛 저장본엔 shown 같은 새 칸이 없어 갈림길에서 멈추던 것 (2026-12-08)
    S = fresh(); buildFlow();
    if (go === 'start') play(0);
    if (go === 'opening') { S.replay = true; play(0); }
    if (go === 'sources') sourcesPanel();
  };
}

// ── 재생 ──
function play(i) {
  clear(); stopAlarm(); hushSfx(); SCENE++; $('#flash')?.remove();
  $('#choice').className = ''; $('#panel').className = '';
  if (i >= flow.length) return menu();
  let sc = flow[i];
  if (sc.if && !has(sc.if)) return play(i + 1);                                           // 깃발이 있을 때만 나오는 장면
  S.i = i; S.id = sc.id; meter(!['result','ending'].includes(sc.type) && !['opening','ending'].includes(sc.group) && !sc.nohud); if (!S.replay) localStorage.setItem(SAVE, JSON.stringify(S));  // 저장은 장면 id로 (가상 전개가 끼어도 같은 자리로 돌아온다)
  (sc.variants || []).some(v => has(v.if) && (sc = { ...sc, ...v, variants: null }));   // 깃발에 따른 판본 (첫 번째 맞는 것)
  (sc.swap || []).some(w => has(w.if) && (sc = { ...sc, subs: sc.subs.map(l => l.startsWith(w.at) ? w.to : l) }));   // 깃발에 따라 한 줄만 바꾼다 (앞 장 선택과 어긋나는 대사)
  if (S.replay && sc.group !== 'opening') return menu();
  if (sc.cite) $('#cite').textContent = '출처 ' + cite(sc.cite);   // 화면 속 숫자·사진의 출처 (왼쪽 아래 검은 띠 안)
  auScene(sc); auPre([flow[i + 1], flow[i + 2]]);
  $('#skip').hidden = sc.group !== 'opening';
  $('#vignette').className = S.score >= D.config.signals[2].at ? 'on' : '';
  if (sc.type === 'text') return textScene(sc);
  if (sc.type === 'roundtitle') return roundTitle(sc);
  if (sc.type === 'record') return record(sc);
  if (sc.type === 'handshake') return handshake(sc);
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
  for (const k in pre) if (!keep.has(k)) { if (pre[k] === busy) busy = null; pre[k].removeAttribute('src'); pre[k].load(); delete pre[k]; }   // 안 쓸 것은 내려받기 중단. 받는 중인 것도 끊는다: 건너뛰기·이어하기 뒤 옛 미리받기가 계속 받아져 지금 영상이 3~4초씩 멈추던 것 (2026-12-09)
  if (current) track(current); else pump();
}
function track(v) {                                    // v가 끝까지 받아지거나 브라우저가 받기를 멈추면(suspend) 다음 것을 받는다. 예전엔 8초가 지나면 무조건 다음 것을 받기 시작해, 덜 받은 지금 영상과 회선을 나눠 쓰다 멈췄다 (2026-12-09)
  busy = v;
  const done = () => { if (busy !== v) return; busy = null; v.removeEventListener('progress', check); pump(); };
  const check = () => { if (v.duration && v.buffered.length && v.buffered.end(v.buffered.length - 1) >= v.duration - 0.3) done(); };
  v.addEventListener('progress', check); v.addEventListener('error', done, { once: true }); v.addEventListener('suspend', done, { once: true });
  setTimeout(done, 20000); check();   // 20초: 신호가 끝내 안 올 때만
}
function pump() {
  if (busy) return;
  const sc = queue.shift(); if (!sc) return;
  if (!sc.video) { preload(sc); return pump(); }
  track(preload(sc));
}

const hush = v => { let k = 10; const t0 = v.volume, iv = setInterval(() => { v.volume = Math.max(0, t0 * --k / 10); if (!k) { clearInterval(iv); v.pause(); setTimeout(() => { v.removeAttribute('src'); v.load(); }, 500); } }, 80); };   // 앞 장면 영상 소리를 0.8초에 걸쳐 줄이고 멈춤 (빨리 넘길 때 겹치던 것). 새 장면이 다 덮은 뒤(1.3초)엔 내려받기도 끊는다: 덜 받은 채 넘긴 영상이 뒤에서 회선을 나눠 써 지금 영상이 멈추던 것 (2026-12-09)
function media(sc, cls = '', onShow) {
  const w = document.createElement('div'); w.className = 'shot';
  const ph = () => { const d = document.createElement('div'); d.className = 'ph'; d.innerHTML = `${esc(sc.place || '')}\n<small>${esc(sc.id)}</small>`; w.replaceChildren(d); };
  let v = null;
  if (sc.video) {
    v = pre[sc.video] || preload(sc) || pre[sc.video]; delete pre[sc.video];
    v.loop = !!sc.loop; v.muted = !SOUND; v.volume = 1; w.appendChild(v);
    const toImg = () => { if (!sc.img || !v.parentNode) return; v.pause(); const im = new Image(); im.className = `cam-${sc.cam || 'push'}`; im.alt = ''; im.onerror = ph; im.src = `media/${sc.img}`; v.replaceWith(im); };   // 영상이 없으면 그림으로
    if (v.error) toImg(); else v.addEventListener('error', toImg, { once: true });   // networkState로는 판단하지 않는다: 방금 만든 영상은 잠깐 「출처 없음」이라, 멀쩡한 장 제목 영상을 그림으로 바꾸고 떼어낸 영상의 소리만 끝없이 나던 버그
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
  let shown = false; const tok = SCENE;
  const prev = [...bg.querySelectorAll('.shot video')].filter(x => x !== v);
  const go = () => { if (shown || tok !== SCENE) return; shown = true; w.classList.add('on'); if (v && v.isConnected) v.play().catch(() => {}); prev.forEach(hush); if (onShow) onShow(); };   // 이미 다음 장면으로 넘어갔으면 앞 장면의 자막·효과음 시계를 켜지 않는다 (지진 경보가 몇 장면 뒤에 울리고 자막이 겹치던 것)
  const wait = v && v.readyState < 3;                       // 아직 안 받아졌으면 받아질 때까지 앞 장면을 유지 (보통 2.5초, 앞 장면이 없으면 8초)
  if (wait) v.addEventListener('canplay', go, { once: true });
  setTimeout(go, wait ? (prev.length ? 2500 : 8000) : 30);
  enqueue([flow[S.i + 1], flow[S.i + 2]], v);
  return w;
}

function shot(sc) {
  $('#date').textContent = kdate(sc.date);
  const tag = $('#tag'); tag.textContent = sc.tag ?? '재구성한 가상 장면'; tag.className = sc.fiction ? 'fiction' : '';
  const subs = sc.subs || [];
  let n = 0;
  const fx = k => (sc.sfx || []).filter(x => (x[1] ?? 0) === k).forEach(x => sfx(x[0], x[2]));   // sfx: [[이름, 자막 번호, 음량]] — 그 자막이 뜰 때 울린다 (-1 = 장면 시작)
  const step = () => {
    if (n >= subs.length) { say(''); return sc.fork ? fork(sc) : sc.quick ? quick(sc) : at(sc.hold ?? 1.2, next); }
    fx(n); const line = subs[n++]; say(line); waiting = step;
    voice(line, d => hold(line, step, d ? Math.max(d.duration + 0.5, 1.2 + line.length * 0.04) : undefined));   // 음성이 있으면 음성 길이만큼
  };
  media(sc, '', () => {                                   // 영상이 실제로 보이는 순간부터 시계를 센다 (받는 중이면 그만큼 늦게)
    if (sc.alarm) at(sc.alarm.at ?? 0, () => alarm(sc.alarm));
    fx(-1); (sc.sfx || []).forEach(x => typeof x[1] === 'string' && x[1][0] === '@' && at(+x[1].slice(1), () => sfx(x[0], x[2])));   // '@4' = 장면 시작 4초 뒤
    if (sc.cut) at(sc.cut, next);                        // cut: 영상 몇 초에서 자막과 상관없이 다음 장면으로
    at(sc.delay ?? 1, step);
  });
}
function hold(line, f, dur) {                            // 짧은 줄은 길이만큼 기다렸다 넘기고, 40자 넘는 줄은 클릭할 때까지 둔다
  waiting = f;
  if (dur == null && line.length > 40 && SPEED === 1) $('#sub').classList.add('wait');   // 음성이 있으면 긴 줄도 영화처럼 음성이 끝나면 넘어간다 (클릭하면 바로)
  else at(dur ?? Math.min(8, 1.6 + line.length * 0.06), f);
}
function say(line) {
  const el = $('#sub'); el.className = ''; duck(!!line); stopVoice(); AU.voiceLine = line;
  const m = line.match(/^([^:：()（]{1,10})[:：]\s*(.+)$/s);
  if (m) el.innerHTML = `<span class="who">${esc(m[1])}</span>${esc(m[2])}`;
  else { el.textContent = line; if (!/^[(（]/.test(line)) el.className = 'narr'; }
}
const next = () => play(S.i + 1);
let SOUND = localStorage.getItem('abe-sound') !== 'off';
$('#snd').onclick = () => { SOUND = !SOUND; localStorage.setItem('abe-sound', SOUND ? 'on' : 'off'); $('#snd').textContent = SOUND ? '소리 켬' : '소리 끔'; document.querySelectorAll('#stage video').forEach(v => v.muted = !SOUND); if (AU.master) fade(AU.master, SOUND ? 1 : 0, 0.3); };
$('#snd').textContent = SOUND ? '소리 켬' : '소리 끔';
function advance() { if (waiting) { const f = waiting; clear(); f(); } }

function textScene(sc) {
  media({ ...sc, img: sc.img, cam: 'drift' }); say('');   // 앞 장면 자막을 걷는다
  const d = document.createElement('div'); d.className = 'text-scene fade';
  d.innerHTML = `<p>${esc(sc.lines.join('\n'))}</p><button>${esc(sc.button || '다음')}</button>`;   // 단추를 글 아래에 같이 둔다 (글이 길어도 안 가림)
  d.querySelector('button').onclick = e => { e.stopPropagation(); if (d.dataset.done) return; d.dataset.done = 1; next(); };   // done: 글 상자는 0.8초 동안 흐려지며 남아 있어, 두 번 누르면(또는 엔터 두 번) 다음 장면까지 건너뛰었다 (2026-12-09)
  $('#stage').appendChild(d); d.querySelector('button').focus();   // stopPropagation: 클릭이 #stage까지 올라가 advance()로 다음 장면(1장 제목)까지 0.01초 만에 넘기던 것 (2026-12-09)
  $('#date').textContent = ''; $('#tag').textContent = ''; $('#choice').className = '';
}
function record(sc) {                                      // 기록 창: 그림 위에 「기록」 카드 하나(자막 없음). 숫자가 하루 넘어가고 플래시·박수, 누르면 다음 장면 (예: 2020.8.24 연속 재임 역대 최장)
  media(sc); say('');
  $('#date').textContent = kdate(sc.date); const tag = $('#tag'); tag.textContent = sc.tag ?? ''; tag.className = '';
  const r = sc.record, n = x => Number(x).toLocaleString('ko-KR'), d = document.createElement('div'); d.className = 'record';
  d.innerHTML = `<div class="flash"></div><div class="card"><span class="kicker">${esc(r.kicker || '기록')}</span><h2>${esc(r.title)}</h2><div class="rule"></div><div class="days"><span>${n(r.from)}</span><small>${esc(r.unit || '')}</small></div><div class="vs">${esc(r.note || '')}</div></div>`;
  $('#stage').appendChild(d); requestAnimationFrame(() => d.classList.add('on'));
  const N = d.querySelector('.days span'), F = d.querySelector('.flash');
  const flash = () => { F.classList.remove('go'); void F.offsetWidth; F.classList.add('go'); };
  sfx('applause', 0.6);
  at(1.9, () => { N.textContent = n(r.to); N.parentNode.classList.add('tick'); flash(); sfx('camera-burst', 0.5); });   // 하루 넘어가는 순간
  [2.3, 2.7, 3.4].forEach(t => at(t, flash));                                                                        // 이어지는 카메라 플래시
  const close = () => { waiting = null; d.classList.remove('on'); hushSfx(); setTimeout(() => d.remove(), 800); at(0.7, next); };
  at(1.2, () => { waiting = close; });                     // 숫자가 넘어가기 전에 실수로 넘기지 않게 잠깐 뒤부터 누를 수 있다
}
function handshake(sc) {                                   // 오사카 G20 악수 (g20.js): 누르고 있는 동안 악수가 이어진다. 끝나면 의심·깃발, 5초 미만이면 외신 속보, 그리고 다음 장면
  $('#date').textContent = kdate(sc.date); const tag = $('#tag'); tag.textContent = sc.tag ?? '재구성한 가상 장면'; tag.className = ''; say('');
  const g = G20.run({ ctx: auInit, out: () => AU.bus && AU.bus.sfx, sound: () => SOUND, media: VB(), sub: say, done: r => {
    if (r.d) bump(r.d);
    r.flags.forEach(f => !S.flags.includes(f) && S.flags.push(f));
    const go = () => { g.remove(); at(0.6, next); };
    if (r.news) flash({ grade: 'B', kr: { head: r.news, sub: 'G20 환영식 악수가 몇 초 만에 끝났다는 보도가 이어졌다.' } }, go); else go();
  } });
}
function roundTitle(sc) {
  media(sc);
  const d = document.createElement('div'); d.className = 'roundtitle fade'; d.innerHTML = `<div><b>${esc(sc.name)}</b><span>${esc(sc.years)}</span></div>`; $('#stage').appendChild(d);
  $('#date').textContent = ''; $('#tag').textContent = ''; say('');
  waiting = next; at(sc.video ? 8.5 : 5, next);
}

// ── 갈림길 ──
const mix = a => { a = [...a]; for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(Math.random() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; } return a; };   // 선택지 순서 섞기: 데이터는 늘 A(아베의 답)가 맨 위라 그대로 두면 답이 보인다 (12/7 수정 목록의 보류 항목, 2026-12-09)
document.documentElement.dataset.voices = new URLSearchParams(location.search).get('voices') || '';   // 시안: ?voices=1·2·3 으로 찬반 의견 바탕을 바꿔 본다 (style.css 맨 아래). 하나로 정해지면 기본으로 옮기고 이 줄과 나머지 시안은 지운다
const voicesHtml = f => (f.voices || []).map(v => `<p class="${v.side === '찬' ? 'pro' : 'con'}"><b class="${v.side === '찬' ? 'pro' : 'con'}">${esc(v.side)}</b><span>${esc(v.who)}</span> ${esc(v.line)}</p>`).join('');
function fork(sc) {
  const f = sc.fork; const c = $('#choice'); waiting = null;   // 갈림길이 뜬 뒤 바탕을 눌러도 앞 자막 단계가 다시 돌지 않게
  // 상황 자료: 갈림길 위에 뜨는 작은 상자 (제도·경위·구도). 아베의 실제 결정은 적지 않는다
  const brief = f.brief?.length ? `<div class="brief" hidden><h3>${esc(f.name)}${f.ja ? ` <span class="ja">(${esc(f.ja)})</span>` : ''}</h3>
    ${f.brief.map(b => `<h4>${esc(b.h)}</h4><p>${esc(b.p)}${citeS(b.src)}</p>`).join('')}<p class="src">${esc(kdate(f.date))} 시점의 자료. 근거 자료는 이 장이 끝난 뒤에 볼 수 있다.</p><button class="close" type="button">닫기</button></div>` : '';
  c.innerHTML = brief + `${f.voices?.length ? `<div class="voices">${voicesHtml(f)}</div>` : ''}<div class="q">${esc(f.question || '')}${brief ? '<button class="info" type="button">상황 자료 보기</button>' : ''}</div><div class="opts">` + mix(f.options).map(o => `<button data-o="${o.id}">${esc(o.line)}</button>`).join('') + '</div>';
  c.className = 'on';   // 첫 선택지에 초점을 주지 않는다: 첫 줄이 늘 아베의 선택(A)이라 키보드로 넘긴 뒤엔 그것만 흰 상자로 칠해져 답이 보였다 (2026-12-09)
  const clk = f.clock ? startClock(c, f.clock) : null;   // 남은 시간 시계 (예: ISIL 72시간)
  const wasMusic = AU.musicId; if (AU.ctx && AUD().music.tense) { sfx('ui-open', 0.5); music('tense'); }
  const bx = c.querySelector('.brief');
  if (bx) { c.querySelector('.info').onclick = () => { clk?.cost(); bx.hidden = false; bx.querySelector('.close').focus({ preventScroll: true }); bx.scrollTop = 0; }; bx.querySelector('.close').onclick = () => { bx.hidden = true; }; }
  enqueue([...f.options.map(o => o.then && D.branches[o.then[0]]), flow[S.i + 1]]);   // 고르는 동안 각 선택지의 첫 장면을 받아 둔다
  const L = D.config.limit || {}, lim = f.clock ? 0 : (f.sec ?? L[f.type] ?? 0);   // 실시간 제한(초): 긴 정책 갈림길은 길게, 짧은 습관 질문은 짧게. 72시간 시계가 있는 갈림길은 그 시계만
  const fuse = lim ? startFuse(c, lim) : null;
  let done = false;
  const choose = (o, late) => {
    if (done) return; done = true; fuse?.stop();
    const left = clk ? clk.stop() : null;
    c.className = ''; c.onclick = null; sfx('ui-select', 0.6); if (AU.ctx) auLoop('music', wasMusic, 'music', 1, 2.5);
    const w = D.config.weights[f.type][o.grade] ?? 0;
    bump(w); S.picks[f.id] = o.id; S.log.push({ fork: f.id, opt: o.id, grade: o.grade, delta: w, score: S.score });
    (o.flags || []).forEach(fl => !S.flags.includes(fl) && S.flags.push(fl));
    Object.entries(o.effects || {}).forEach(([k, v]) => S.effects[k] = (S.effects[k] || 0) + v);
    if (o.then) flow.splice(S.i + 1, 0, ...o.then.map(id => branchScene(id, sc)));
    const lines = late ? [] : [o.react].filter(Boolean);   // 시간 초과 때는 하지도 않은 말에 대한 반응 멘트를 틀지 않는다
    if (late) { bump(L.penalty?.[f.type] || 0); lines.unshift((f.type === 'tmi' && L.lateLineTmi) || L.lateLine || ''); }   // 시간 초과: 의심이 오르고 비서관이 대신 처리한다 (습관 질문은 말투가 다른 한 줄)
    if (clk && left <= f.clock.late) { bump(f.clock.penalty); lines.unshift(f.clock.lateLine.replace('{h}', Math.round(f.clock.from - left))); }
    const sig = D.config.signals.find(s => S.score >= s.at && !S.shown.includes(s.at));
    if (sig) { S.shown.push(sig.at); lines.push(sig.text); }   // 의심이 선을 넘은 첫 순간: 주위의 반응이 반응 멘트 뒤에 보통 대사(음성)로 이어진다. 옛 화면 위 회색 글씨(#signal)는 없앴다 (2026-12-08)
    let n = 0; const step = () => { if (n >= lines.length) { say(''); return o.kr ? flash(o, () => at(1, next)) : at(1, next); } const l = lines[n++]; say(l); waiting = step; const k = l.split('\n')[0]; AU.voiceLine = k; voice(k, d => hold(l, step, d ? Math.max(d.duration + 1, 4.5) : 4.5)); };   // 반응 멘트에도 음성 (첫 줄)
    step();
  };
  if (lim) at(lim, () => choose([...f.options].sort((x, y) => String(y.grade).localeCompare(String(x.grade)))[0], true));   // 시간이 다 되면 아베와 가장 먼 쪽(D)으로 처리된다 — 망설임은 아베답지 않다
  c.onclick = e => { const o = f.options.find(x => x.id === e.target.dataset.o); if (o) choose(o); };
}


// ── 시간 압박 ──
function bump(w) {                                       // 의심을 w만큼 올린다(게이지 흔들림·소리 포함)
  if (!w) return; S.score += w; meter();
  const m = $('#meter'); m.classList.remove('up'); void m.offsetWidth; m.classList.add('up'); sfx(S.score > D.config.escape ? 'meter-over' : 'meter-up', 0.5);
  if (!S.tipped && !m.hidden) {                           // 게이지가 처음 움직일 때 한 번만: 이 숫자가 무엇이고 선을 넘으면 어떻게 되는지
    S.tipped = true; const t = document.createElement('span'); t.className = 'tip'; t.textContent = `주위가 당신을 의심한다. ${D.config.escape}을 넘으면 들킨다.`; m.appendChild(t); setTimeout(() => t.remove(), 8000);
  }
}
function startClock(c, k) {                               // 갈림길 위 남은 시간. 실제 1초 = 게임 k.rate분, 상황 자료를 열 때마다 k.cost시간
  let left = k.from * 60; const el = document.createElement('div'); el.className = 'clock';
  const draw = () => { const h = Math.floor(left / 60), m = Math.floor(left % 60); el.innerHTML = `<small>${esc(k.label)}</small><b>${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}</b>`; el.classList.toggle('low', left <= k.late * 60); };
  draw(); c.prepend(el);
  const id = setInterval(() => { left = Math.max(0, left - k.rate / 4); draw(); }, 250 * SPEED); ticks.push(id);
  return {
    cost() { if (!k.cost) return; left = Math.max(0, left - k.cost * 60); draw(); const t = document.createElement('i'); t.textContent = `−${k.cost}시간`; el.appendChild(t); setTimeout(() => t.remove(), 1600); sfx('clock', 0.5); },
    stop() { clearInterval(id); el.remove(); return left / 60; },
  };
}
function flash(o, cb) {                                   // 서울 발 속보: 한국에 닿는 선택 뒤, TV 속보 띠가 왼쪽에서 들어오고 속마음 한 줄(음성)을 말한 뒤 걷힌다. 클릭하면 바로
  const k = o.kr, el = document.createElement('div'); el.id = 'flash';
  el.innerHTML = `<small>한국 · ${esc(k.when || '이튿날 아침')}<i>${o.grade === 'A' ? '실제 보도를 바탕으로' : '가상 전개'}${k.src ? ` · ${esc(cite(k.src))}` : ''}</i></small><div class="h"><b>속보</b><span>${esc(k.head)}</span></div><div class="s"><span>${esc(k.sub)}</span></div>`;
  $('#stage').appendChild(el); requestAnimationFrame(() => requestAnimationFrame(() => el.classList.add('on'))); sfx('news', 0.6);
  let out = false; const done = () => { if (out) return; out = true; el.classList.remove('on'); setTimeout(() => el.remove(), 700); say(''); cb(); };
  waiting = done;
  at(2.2, () => { if (!k.me) return at(5, done); say(k.me); waiting = done; voice(k.me, d => hold(k.me, done, d ? Math.max(d.duration + 1.2, 5) : 5)); });
}
function startFuse(c, sec) {                              // 갈림길 위 실시간 제한: 줄어드는 막대와 남은 시간. 마지막 10초는 초침이 울리고 3초부터 빨라진다
  const el = document.createElement('div'); el.className = 'fuse'; el.innerHTML = '<b></b><i></i>'; c.querySelector('.q').after(el);
  const bar = el.querySelector('b'), num = el.querySelector('i'); bar.style.transition = `width ${sec * SPEED}s linear`; requestAnimationFrame(() => requestAnimationFrame(() => bar.style.width = '0%'));
  let left = sec; const draw = () => { const s = Math.ceil(left); num.textContent = sec >= 60 ? `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}` : String(s); }; draw();
  const id = setInterval(() => { left = Math.max(0, left - 0.5); draw(); const late = left <= 3; if (left <= 10 && (late || left % 1 === 0)) sfx('clock', late ? 0.6 : 0.35, late ? 1.25 : 1); if (late) c.classList.add('late'); }, 500 * SPEED); ticks.push(id);
  return { stop() { clearInterval(id); el.remove(); } };
}
function quick(sc) {                                     // 몇 초 안에 고르는 짧은 결정 (스토리 트리·결산에는 들어가지 않고 의심만 움직인다)
  const q = sc.quick, c = $('#choice'); let done = false; waiting = null;
  c.innerHTML = `<div class="q">${esc(q.question)}</div><div class="fuse"><b></b></div><div class="opts">` + mix(q.options.map((o, i) => [o, i])).map(([o, i]) => `<button data-o="${i}">${esc(o.line)}</button>`).join('') + '</div>';
  c.className = 'on quick';
  const bar = c.querySelector('.fuse b'); bar.style.transition = `width ${q.sec * SPEED}s linear`; requestAnimationFrame(() => requestAnimationFrame(() => bar.style.width = '0%'));
  let el = 0; const beep = setInterval(() => { el += 0.5; const late = el >= q.sec - 3; if (late || el % 1 === 0) sfx('clock', late ? 0.6 : 0.35, late ? 1.25 : 1); if (late) c.classList.add('late'); }, 500 * SPEED); ticks.push(beep);
  const hb = () => sfx('heartbeat', 0.8); hb(); const hbId = setInterval(hb, 3900 * SPEED); ticks.push(hbId);
  const go = o => {
    if (done) return; done = true; clearInterval(beep); clearInterval(hbId); stopAlarm(); c.className = ''; c.onclick = null; sfx('ui-select', 0.6);
    bump(o.delta || 0);
    const lines = o.react || []; let n = 0;
    const step = () => { if (n >= lines.length) { say(''); return at(1, next); } const l = lines[n++]; say(l); waiting = step; voice(l, d => hold(l, step, d ? Math.max(d.duration + 0.8, 4) : 4)); };
    step();
  };
  at(q.sec, () => go(q.timeout));
  c.onclick = e => { const i = e.target.dataset.o; if (i != null) go(q.options[+i]); };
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
  sfx('press', 0.6);
  show('news', `<div class="mast"><b>東京日報</b><small>${esc(kdate(paper.date || pol[pol.length - 1].f.date))} · 조간 · 제1면</small></div>
  <h1>${esc(h1.replace(/\s*—\s*/g, ', '))}</h1><h2>${esc(h2)}</h2>
  <div class="body"><figure><div class="pic" style="background-image:url(${lead.diff ? lead.yours : lead.img})"></div><figcaption>${esc((lead.diff && lead.o.then && D.branches[lead.o.then[0]]?.place) || lead.f.scene.place || '')}</figcaption></figure><div class="cols">${body}</div></div>
  <div class="footrow"><p class="foot">${diff.length ? `(가상 전개: 당신은 ${esc(diff.map(x => x.f.name).join('·'))}에서 아베와 다른 길을 골랐다. 이 1면은 그 선택을 따라 다시 쓴 것이다)` : '(당신은 이 장의 갈림길에서 모두 아베와 같은 길을 골랐다. 실제 1면에 가까운 요약이다)'}${citeP(pol.filter(x => !x.diff).flatMap(x => x.f.actual.sources || []), 'cite').replace('<p', '<span').replace('</p>', '</span>')}</p><button class="next">다음 ▸</button></div>`);
  const cols = $('#panel .cols'), over = () => cols.scrollWidth > cols.clientWidth + 1;   // 글이 길면 셋째 단으로 넘어가 잘린다
  for (let f = 1.35; over() && f >= 1.15; f -= 0.05) cols.style.fontSize = f + 'cqw';
  for (let g = 0; over() && g < 16; g++) {                 // 그래도 넘치면 가장 긴 문단의 끝 문장부터 덜어 낸다 (전문은 바로 다음 화면 「당신의 길」에 있다)
    const p = [...cols.children].sort((x, y) => y.textContent.length - x.textContent.length)[0], s = p.textContent.match(/.*?[^\d]\.(\s+|$)/g) || [];
    if (s.length < 2) break; p.textContent = s.slice(0, -1).join('').trim();
  }
  $('#panel .next').onclick = () => detail(sc, 0);
}
function detail(sc, i) {
  if (sc.back && i < 0 && sc.round > 1) return detail({ ...sc, round: sc.round - 1 }, roundForks(D.rounds[sc.round - 2]).length - 1);   // 결산에서 온 경우 화살표가 장을 넘나든다
  if (sc.back && i >= roundForks(D.rounds[sc.round - 1]).length && sc.round < D.rounds.length) return detail({ ...sc, round: sc.round + 1 }, 0);
  const r = D.rounds[sc.round - 1], fx = roundForks(r), x = fx[i], f = x.f;
  const pct = Math.max(0, Math.min(100, S.score));
  const chain = a => `<ol>${a.filter(Boolean).map(s => `<li>${esc(s)}</li>`).join('')}</ol>`;
  show('det', `<header><button class="nav" data-d="-1" ${i || (sc.back && sc.round > 1) ? '' : 'disabled'}>◂</button><div>${sc.back ? `<small>제${sc.round}장 · ${esc(r.title.years)} · ${i + 1} / ${fx.length}</small>` : ''}<h1>${esc(f.name)}${f.ja ? `<span class="ja">(${esc(f.ja)})</span>` : ''}</h1></div><button class="nav" data-d="1" ${i < fx.length - 1 || (sc.back && sc.round < D.rounds.length) ? '' : 'disabled'}>▸</button></header>
  <div class="two">
    <section class="you"><div class="pic" style="background-image:url(${x.yours})"><span>당신의 길</span></div><b>${esc(strip(x.o.line))}</b>${chain(x.diff ? [(x.o.why || '').length > 12 && x.o.why, x.o.outcome, x.o.react] : ['아베와 같은 길.', x.o.react])}</section>
    <section class="abe"><div class="pic" style="background-image:url(${x.img})"><span>아베의 길</span></div><b>${esc(strip(x.a.line))}</b><dl>${[['그때 상황', f.actual.context], [f.type === 'tmi' ? '실제로는' : '아베의 결정', f.actual.summary], ['그 뒤', f.actual.after]].filter(p => p[1]).map(p => `<dt>${p[0]}</dt><dd>${esc(p[1])}</dd>`).join('')}</dl>${citeP(f.actual.sources)}</section>
  </div>
  <div class="strip">${fx.map((y, j) => `<div class="th ${j === i ? 'cur' : ''} ${y.diff ? 'diff' : ''}" data-i="${j}" style="background-image:url(${y.img})"><span>${esc(y.f.name)}</span></div>`).join('')}</div>
  <footer><div class="meter"><b>의심 ${pct}%</b><i style="--w:${pct}%"></i></div><button class="next">${sc.back ? '결산으로 ▸' : '다음 ▸'}</button></footer>`);
  const p = $('#panel');
  p.querySelectorAll('.nav').forEach(b => b.onclick = () => detail(sc, i + +b.dataset.d));
  p.querySelector('.strip').onclick = e => { const el = e.target.closest('.th'); if (el) detail(sc, +el.dataset.i); };
  p.querySelector('.next').onclick = sc.back ? result : next;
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

// ── 결산: 스토리 트리 (피그마 29:3) — 장면 사진이 노드, 빨간 선 = 아베의 길, 흰 선 = 당신의 길 ──
const sdate = d => (d || '').split('-').map(Number).join('. ');
const allForks = () => D.rounds.flatMap(r => roundForks(r).map((x, i) => ({ ...x, round: r.round, idx: i, years: r.title.years })));
function tree() {                                          // 길 그림 (결산에서 「길 그림 보기」)
  const fx = allForks(), n = fx.length, per = Math.ceil(n / 2);
  const pct = Math.max(0, Math.min(100, S.score)), escd = S.score <= D.config.escape, same = fx.filter(x => !x.diff).length;
  const P = v => (v / 19.2).toFixed(3) + 'cqw';                        // 피그마 1920 기준 px → cqw
  const SW = 136, SH = 76, PITCH = 176, X0 = 100, LX = 90, LW = 1760;
  let paths = '', nodes = '';
  const seg = (x1, y1, x2, y2, c) => { paths += `<path d="M${x1} ${y1}L${x2} ${y2}" stroke="${c}"/>`; };
  for (let row = 0; row < 2; row++) {
    const y0 = row ? 600 : 176, my = y0 + 82, dy = y0 + 252, xs = j => X0 + j * PITCH;
    seg(LX, my, LX + LW, my, '#e04a3a');
    for (let j = 0; j < per; j++) {
      const i = row * per + j, d = fx[i]; if (!d) break;
      const x = xs(j), a = x - 20, b = x + SW + 20, prev = fx[i - 1];
      const start = j === 0 ? LX : (prev.diff ? xs(j - 1) + SW + 20 : xs(j - 1) + SW);
      seg(start, my, d.diff ? a : x, my, '#fff');
      if (d.diff) { seg(a, my, a, dy, '#fff'); seg(b, my, b, dy, '#fff'); seg(a, dy, b, dy, '#fff'); }
      if (j === per - 1 || !fx[i + 1]) seg(d.diff ? b : x + SW, my, LX + LW, my, '#fff');
      const cap = (o, cls) => `<p class="cap ${cls}">${esc(strip(o.line))}</p>`;
      nodes += `${!prev || prev.round !== d.round ? `<small class="ch" style="left:${P(x)};top:${P(y0 - 30)}">${d.round}장 · ${esc(d.years)}</small>` : ''}
      <div class="n ${d.diff ? 'diff' : ''}" style="left:${P(x)};top:${P(y0)}" data-r="${d.round}" data-i="${d.idx}">
        <b>${esc(d.f.name)}</b><small>${sdate(d.f.date)}</small>
        <div class="pic abe" style="background-image:url(${d.img})"></div>${cap(d.a, d.diff ? 'abe' : '')}
        ${d.diff ? `<div class="pic you" style="top:${P(dy - SH / 2 - y0)};background-image:url(${d.yours})"></div><p class="cap you" style="top:${P(dy + SH / 2 + 8 - y0)}">${esc(strip(d.o.line))}</p>` : ''}
      </div>`;
    }
  }
  show('tree', `<div class="bg" style="background-image:url(media/${esc(D.ending.nara[1]?.img || 'nara-street.jpg')})"></div>
  <header><small>최종 결산 · ${sdate(fx[0]?.f.date)} – 2022. 7. 8</small><h1>${n === 20 ? '스무' : n} 갈림길, 당신의 길과 아베의 길</h1>
    <div class="legend"><i class="you"></i>당신의 길 <i class="abe"></i><span>아베의 길</span></div>
    <div class="sus"><small>의심</small><b>${pct} / ${D.config.escape}</b><i><u style="--w:${pct}%"></u><s style="left:${D.config.escape}%"></s></i></div></header>
  <svg viewBox="0 0 1920 1080" preserveAspectRatio="none" fill="none" stroke-width="2">${paths}</svg>${nodes}
  <footer><b>아베와 같은 길  ${same} / ${n}</b><span>엔딩 :  ${escd ? '당신은 빠져나왔다. 2022. 7. 8 나라' : '2022. 7. 8  나라, 유세 중에 쓰러졌다'}</span>
    <button class="lnk" data-go="fin">결산으로 ▸</button><button class="lnk" data-go="chap">장별로 보기 ▸</button><button class="lnk" data-go="quiz">확인 문제 풀기 ▸</button><button class="lnk" data-go="more">연표 · 용어 ▸</button><button class="lnk" data-go="menu">처음으로</button></footer>`);
  const p = $('#panel');
  p.onclick = e => {
    const nd = e.target.closest('.n'); if (nd) return detail({ round: +nd.dataset.r, back: true }, +nd.dataset.i);
    const l = e.target.closest('.lnk'); if (!l) return;
    ({ fin: result, chap: () => detail({ round: 1, back: true }, 0), quiz, more: () => chron(), menu })[l.dataset.go]();
  };
}
// ── 결산 (피그마 38:2) · 판단 기준 (42:2): 아베와의 일치율과 「선택의 정치 성향」. 점수표·정당 자리는 data/leaning.json ──
const PX = v => (v / 19.2).toFixed(3) + 'cqw';                                   // 피그마 1920 기준 px → cqw
const TX = (t, x, y, size, cls = '', w = 0, al = '') => `<div class="a ${cls}" style="left:${PX(x)};top:${PX(y)};font-size:${PX(size)}${w ? `;width:${PX(w)}` : ''}${al ? `;text-align:${al}` : ''}">${t}</div>`;
const BOX = (x, y, w, h, cls = '') => `<i class="a bx ${cls}" style="left:${PX(x)};top:${PX(y)};width:${PX(w)};height:${PX(h)}"></i>`;
const DOT = (cx, cy, d, cls) => `<i class="a dot ${cls}" style="left:${PX(cx - d / 2)};top:${PX(cy - d / 2)};width:${PX(d)};height:${PX(d)}"></i>`;
const BG = () => `<div class="bg" style="background-image:url(media/${esc(D.ending.nara[1]?.img || 'nara-street.jpg')})"></div>`;
const first = s => strip(s).split(/[.。]/)[0];
function leaning() {                                       // 내 선택·아베의 자리(축별 평균), 일치율, 축을 움직인 선택, 정당과의 거리
  const L = D.leaning, fx = allForks().filter(x => L.tags[x.f.id.toLowerCase()]);
  const tag = (x, id) => L.tags[x.f.id.toLowerCase()][id] || {};
  const mean = pick => Object.fromEntries(L.axes.map(a => { const v = fx.map(x => pick(x)[a.k]).filter(v => v !== undefined); return [a.k, v.length ? v.reduce((p, q) => p + q, 0) / v.length : 0]; }));
  const me = mean(x => tag(x, x.o.id)), abe = mean(x => tag(x, x.a.id));
  const moved = fx.flatMap(x => Object.entries(tag(x, x.o.id)).filter(([, v]) => v).map(([k, v]) => ({ x, k, v, same: tag(x, x.a.id)[k] === v })));
  const dist = p => Math.hypot(...L.axes.filter(a => !a.noParty).map(a => me[a.k] - p[a.k]));
  const parties = L.parties.map(p => ({ ...p, d: dist(p) })).sort((a, b) => a.d - b.d);
  const same = fx.filter(x => !x.diff).length;
  return { L, fx, me, abe, moved, parties, same, n: fx.length, pct: Math.round(same / fx.length * 100) };
}
const names = xs => xs.map(x => esc(x.f.name)).join(' · ');
function result() {
  localStorage.removeItem(SAVE); music('end'); amb(null);
  if (!D.leaning) return tree();
  const R = leaning(), { L, me, abe } = R, sus = Math.max(0, Math.min(100, S.score)), E = D.config.escape;
  const grade = R.pct >= 90 ? '거의 같았다' : R.pct >= 65 ? '많이 유사했다' : R.pct >= 40 ? '절반 정도 유사했다' : R.pct >= 15 ? '조금 유사했다' : '거의 다 달랐다';
  let h = BG();
  h += TX(`당신의 선택은 아베와 ${grade}.`, 100, 62, 34, 'b');
  h += TX('의심', 1620, 52, 14, 'g', 200, 'right') + TX(`${sus} / ${E}`, 1620, 70, 30, 'b', 200, 'right') + BOX(1620, 120, 200, 4, 'track') + BOX(1620, 120, 200 * sus / 100, 4, 'red') + BOX(1620 + 200 * E / 100 - 1, 116, 2, 12, 'red');
  h += TX('아베와의 일치율', 100, 176, 18, 'm') + TX(`${R.pct}%`, 94, 196, 150, 'b huge');
  D.rounds.forEach((r, i) => {                             // 장별 네 칸: 흰색 = 아베와 같은 길, 빨강 = 다른 길
    const y = 420 + i * 100, fx = R.fx.filter(x => x.round === r.round), diff = fx.filter(x => x.diff);
    h += TX(`${r.round}장`, 100, y, 18, 'b') + TX(esc(r.title.years), 146, y + 4, 13, 'g');
    fx.forEach((x, j) => h += BOX(280 + j * 98, y + 11, 90, 6, x.diff ? 'red' : 'white'));
    h += TX(`${Math.round((fx.length - diff.length) / fx.length * 100)}%`, 670, y, 18, 'b') + TX(names(diff), 280, y + 28, 13, 'red');
  });
  h += TX('선택으로 본 정치 성향', 860, 170, 22, 'b') + BOX(860, 214, 4, 22, 'red') + TX('당신이 아니라 당신이 고른 선택의 성향이다. 아베인 척 살아남으려고 고른 선택이라, 아베 쪽으로 쏠리기 쉽다.', 876, 212, 15, 'l', 780);
  h += DOT(1638, 181, 12, 'white') + TX('내 선택', 1650, 171, 14) + DOT(1748, 181, 12, 'red') + TX('아베', 1760, 171, 14, 'red');
  const far = [...L.axes].sort((a, b) => Math.abs(me[b.k] - abe[b.k]) - Math.abs(me[a.k] - abe[a.k]));
  L.axes.forEach((a, i) => {
    const y = 262 + i * 150, mv = R.moved.filter(m => m.k === a.k), sm = mv.filter(m => m.same), df = mv.filter(m => !m.same);
    const line = !mv.length ? '이 축을 움직인 선택은 없었다.' : [sm.length && `${names(sm.map(m => m.x))}에서는 아베와 같은 쪽을 골랐다`, df.length && `${names(df.map(m => m.x))}에서는 아베와 다른 쪽이었다`].filter(Boolean).join(', ') + '.';
    h += TX(esc(a.name), 860, y, 18, 'm') + TX(esc(a.lo), 860, y + 36, 14, 'g', 110) + TX(esc(a.hi), 1700, y + 36, 14, 'g', 120, 'right') + BOX(962, y + 44, 760, 2, 'track') + BOX(1341, y + 39, 2, 12, 'track');
    h += DOT(1342 + abe[a.k] * 380, y + 45, 16, 'red') + DOT(1342 + me[a.k] * 380, y + 45, Math.abs(me[a.k] - abe[a.k]) < 0.04 ? 8 : 16, 'white') + TX(line, 860, y + 72, 15, 'l', 960);   // 겹치면 흰 점을 작게 해 빨간 테가 보이게
  });
  const near = far[far.length - 1], gap = Math.abs(me[near.k] - abe[near.k]);
  h += TX(Math.abs(me[far[0].k] - abe[far[0].k]) < 0.2 ? '네 가지 문제 모두에서 아베와 거의 같은 쪽을 골랐다.' : `${esc(far[0].short)} 문제에서 아베와 가장 멀었고, ${esc(near.short)}에서는 아베와 ${gap < 0.2 && R.moved.some(m => m.k === near.k) && R.moved.every(m => m.k !== near.k || m.same) ? '거의 같았다' : '가장 가까웠다'}.`.replace('외교 문제', '다른 나라 문제').replace('결정 문제에서', '결정에서'), 860, 866, 24, 'b', 960);
  h += TX(`이 선택들과 가장 가까운 일본 정당은 ${esc(R.parties[0].name)}이다.`, 860, 908, 22, 'b red', 960);
  h += TX('정당 자리 출처 東大谷口研・朝日新聞 共同調査 (2021)', 100, 994, 12, 'g');
  h += BOX(100, 972, 1720, 1, 'hair') + `<div class="a links" style="left:${PX(1000)};top:${PX(986)};width:${PX(820)}"><button class="lnk" data-go="crit">판단 기준 보기 ▸</button><button class="lnk" data-go="tree">길 그림 보기 ▸</button><button class="lnk" data-go="quiz">확인 문제 풀기 ▸</button></div>`;
  show('fin', h);
  $('#panel').onclick = e => { const l = e.target.closest('.lnk'); if (l) ({ crit: criteria, tree, quiz })[l.dataset.go](); };
}
function criteria() {                                      // 13-B: 왜 이 정당인가
  const R = leaning(), { L, me } = R, top = R.parties[0];
  let h = BG();
  h += TX(`왜 ${esc(top.name)}인가`, 100, 62, 34, 'b') + `<button class="lnk a" style="left:${PX(1660)};top:${PX(66)};width:${PX(160)};text-align:right;font-size:${PX(20)}" data-go="back">닫기 ✕</button>`;
  h += TX('판단 기준', 100, 170, 18, 'm');
  ['선택 하나하나를 네 축 위에서 −1 · 0 · +1로 매긴다.', '축마다 열여섯 선택의 평균을 내어 선택의 자리를 구한다.', '2021년 중의원 선거 후보자 조사로 구한 다섯 정당의 자리와 거리를 재어, 가장 가까운 정당을 고른다.']
    .forEach((t, i) => h += TX(String(i + 1), 100, 206 + i * 32, 15, 'red') + TX(t, 124, 206 + i * 32, 15, 'l', 660));
  h += TX('자리를 움직인 선택', 100, 318, 18, 'm');
  const rows = R.moved.slice(0, 12), AX = Object.fromEntries(L.axes.map(a => [a.k, a]));
  rows.forEach((m, i) => { const y = 356 + i * 36, a = AX[m.k]; h += TX(`${esc(m.x.f.name)} — ${esc(first(m.x.o.line))}`, 100, y, 15, 'one ' + (m.same ? 'red' : ''), 420) + TX(esc(a.short), 540, y, 14, 'g', 110) + TX(esc(m.v > 0 ? a.hi : a.lo), 660, y, 14, m.same ? 'red' : '', 150) + BOX(100, y + 28, 720, 1, 'hair'); });
  h += TX(R.moved.length > 12 ? `빨간 글씨는 아베와 같은 방향으로 움직인 선택이다. 자리를 움직인 선택 ${R.moved.length}개 중 12개만 보인다.` : '빨간 글씨는 아베와 같은 방향으로 움직인 선택이다.', 100, 792, 14, 'g', 720);
  h += TX('선택의 자리와 다섯 정당', 860, 170, 18, 'm') + DOT(1638, 181, 12, 'white') + TX('내 선택', 1650, 171, 14) + BOX(1746, 176, 2, 10, 'white') + TX('정당', 1760, 171, 14);
  L.axes.forEach((a, i) => {
    const y = 262 + i * 92;
    h += TX(esc(a.name), 860, y - 48, 16, 'm') + TX(esc(a.lo), 860, y - 8, 13, 'g', 160) + TX(esc(a.hi), 1740, y - 8, 13, 'g', 80, 'right') + BOX(1050, y, 680, 2, 'track');
    if (a.noParty) h += TX(esc(a.noParty), 1050, y + 10, 12, 'g', 680);
    else {
      const rowsY = [-24, 10, -40, 26], used = rowsY.map(() => []);                    // 겹치는 정당 이름은 위·아래 줄로 비켜 놓는다
      [...L.parties].sort((p, q) => p[a.k] - q[a.k]).forEach(p => {
        const x = 1390 + p[a.k] * 340, r = used.findIndex(u => u.every(v => Math.abs(v - x) >= 72)); used[r < 0 ? 3 : r].push(x);
        const red = p.name === top.name ? 'red' : 'white';
        h += BOX(x - 1, y - 6, 2, 14, red) + TX(esc(p.short), x - 40, y + rowsY[r < 0 ? 3 : r], 12, red, 80, 'center');
      });
    }
    h += DOT(1390 + me[a.k] * 340, y + 1, 14, 'white');
  });
  h += TX('정당과의 거리 · 가까울수록 짧다', 860, 596, 18, 'm');
  R.parties.forEach((p, i) => {
    const y = 634 + i * 56, red = i === 0 ? 'red' : '';
    const gaps = L.axes.filter(a => !a.noParty).map(a => ({ a, g: me[a.k] - p[a.k] })).sort((u, v) => Math.abs(v.g) - Math.abs(u.g));
    const why = gaps.filter(g => Math.abs(g.g) >= 0.25).slice(0, 2).map((g, j) => `${esc(g.a.short)}에서는 ${j ? '' : '이 선택들이 '}더 ${esc(g.g > 0 ? g.a.hi : g.a.lo)} 쪽`).join(', ');
    h += TX(esc(p.name), 860, y, 16, red || 'b') + BOX(1050, y + 10, 300, 4, 'track') + BOX(1050, y + 10, Math.min(300, p.d * 150), 4, red || 'white') + TX(p.d.toFixed(2), 1360, y, 15, red, 50) + TX((why || '세 축 모두 가깝다') + '.', 1430, y + 1, 14, 'g', 390);
  });
  h += TX(esc(L.source), 860, 920, 13, 'g', 960) + BOX(100, 972, 1720, 1, 'hair') + `<div class="a links" style="left:${PX(1500)};top:${PX(986)};width:${PX(320)}"><button class="lnk" data-go="back">결산으로 돌아가기 ▸</button></div>`;
  show('crit', h);
  $('#panel').onclick = e => { if (e.target.closest('.lnk')) result(); };
}
function quiz(i = 0, sel = -1, done = false) {           // 확인 문제: 듀오링고 식 한 문제씩 (피그마 31:3·31:40·31:80). 점수는 남기지 않는다
  const Q = D.quiz || [], q = Q[i]; if (!q) return result();
  const st = j => !done ? (j === sel ? 'sel' : '') : (j === q.a ? 'ok' : j === sel ? 'ng' : 'dim');
  const ok = done && sel === q.a;
  show('quiz', `<div class="bg" style="background-image:url(media/${esc(D.ending.nara[1]?.img || 'nara-street.jpg')})"></div>
  <button class="x" title="결산으로">✕</button><div class="prog">${Q.map((_, j) => `<i class="${j < i ? 'done' : j === i ? 'cur' : ''}"></i>`).join('')}</div><small class="cnt">${i + 1} / ${Q.length}</small>
  <h1>${esc(q.q)}</h1>
  <div class="opts">${q.o.map((o, j) => `<button class="opt ${st(j)}" data-j="${j}" ${done ? 'disabled' : ''}><b>${j + 1}</b>${esc(o)}</button>`).join('')}</div>
  ${done ? `<div class="band ${ok ? 'ok' : 'ng'}"><b>${ok ? '정답' : '오답'}</b><p>${esc(q.why)}</p><button class="go">${i + 1 < Q.length ? '다음 ▸' : '결산으로 ▸'}</button></div>`
    : `<div class="foot"><button class="skip">건너뛰기</button><button class="go" ${sel < 0 ? 'disabled' : ''}>확인</button></div>`}`);
  const p = $('#panel');
  p.querySelector('.x').onclick = result;
  p.querySelectorAll('.opt').forEach(b => b.onclick = () => quiz(i, +b.dataset.j, false));
  const sk = p.querySelector('.skip'); if (sk) sk.onclick = () => quiz(i + 1);
  p.querySelector('.go').onclick = () => done ? quiz(i + 1) : quiz(i, sel, true);
}
// ── 연표 (피그마 46:2) · 용어 (48:2): 위 탭 둘, 닫기는 온 곳(길 그림)으로 ──
const lexTop = (tab, extra = '') => BG() + ['연표', '용어'].map((t, i) => `<button class="lnk a tab ${tab === i ? '' : 'off'}" data-go="${i ? 'lex' : 'chron'}" style="left:${PX(100 + i * 99)};top:${PX(62)};font-size:${PX(34)}">${t}</button>`).join('')
  + extra + `<button class="lnk a" style="left:${PX(1660)};top:${PX(66)};width:${PX(160)};text-align:right;font-size:${PX(20)}" data-go="close">닫기 ✕</button>`;
function lexNav(e, back) {                                 // 두 화면이 같이 쓰는 클릭: 탭 · 닫기
  const b = e.target.closest('[data-go]'); if (!b) return false;
  ({ chron: () => chron(null, back), lex: () => lexicon(null, back), close: back })[b.dataset.go]?.(); return true;
}
function chron(at = null, back = tree) {                   // 연표: 옆으로 넘기는 띠. 갈림길이 있던 날은 장면 사진 + 빨간 줄(아베) · 흰 줄(당신), 그 사이 일은 날짜와 한 줄
  const TL = D.timeline || [], CH = D.rounds.map(r => ({ r: r.round, y: +r.title.years.slice(0, 4), t: r.title.years }));
  const chOf = d => [...CH].reverse().find(c => +d.slice(0, 4) >= c.y) || CH[0];
  const cols = TL.map((t, i) => {
    const f = t.fork && D.forks[t.fork], yr = t.d.slice(0, 4), head = `${yr !== TL[i - 1]?.d.slice(0, 4) ? `<b class="yr">${yr}</b>` : ''}<i class="dt"></i><small>${sdate(t.d)}</small>`;
    if (!f) return `<div class="ev" data-i="${i}">${head}<p>${esc(t.t)}${citeS(t.src)}</p></div>`;
    const a = f.options.find(x => x.grade === 'A') || f.options[0], o = f.options.find(x => x.id === S.picks[f.id]), diff = o && o.grade !== 'A';
    return `<div class="ev fk ${diff ? 'diff' : ''}" data-i="${i}">${head}<div class="pic" style="background-image:url(media/${esc(f.scene.img)})"></div>
      <h3>${esc(f.name)} ${f.ja ? `<span class="ja">${esc(f.ja)}</span>` : ''}</h3>
      <div class="abe"><b>${esc(a.line)}</b><p>${esc(f.actual.after || f.actual.summary)}${citeS(t.src || f.actual.sources)}</p></div>
      ${!o ? '' : diff ? `<div class="you"><b>${esc(o.line)}</b><p>${esc(o.head || first(o.outcome))}</p><small>가상 전개</small></div>` : '<div class="you same"><p>당신도 같은 길을 골랐다.</p></div>'}</div>`;
  }).join('');
  const t0 = Date.parse(TL[0].d), t1 = Date.parse(TL[TL.length - 1].d), X = d => 100 + (Date.parse(d) - t0) / (t1 - t0) * 1720;   // 아래 띠: 2012–2022 전체를 시간 비례로
  let sb = BOX(100, 991, 1720, 2, 'track');
  CH.forEach((c, i) => { const x = i ? X(`${c.y}-01-01`) : 100; if (i) sb += BOX(x, 984, 1, 16, 'mid'); sb += TX(`${c.r}장  ${esc(c.t)}`, i ? x + 10 : x, 952, 15, `chl g`).replace('class="a', `data-r="${c.r}" class="a`); });
  TL.forEach(t => sb += BOX(X(t.d) - 1, t.fork ? 984 : 987, 2, t.fork ? 16 : 10, t.fork ? 'red' : 'tick'));
  show('crit chron', lexTop(0, BOX(1180, 88, 28, 2, 'white') + TX('당신의 길', 1218, 76, 15, 'l') + BOX(1330, 88, 28, 2, 'red') + TX('아베의 길', 1368, 76, 15, 'red')
    + TX('', 100, 150, 16, 'm g cap') + `<div class="rail" style="top:${PX(190)};height:${PX(752)}"><div class="trk">${cols}</div></div>`
    + sb + `<i class="a bx view" style="top:${PX(990)};height:${PX(4)}"></i><div class="a scrub" style="left:${PX(90)};top:${PX(940)};width:${PX(1740)};height:${PX(70)}"></div>`));
  const p = $('#panel'), rail = p.querySelector('.rail'), evs = [...rail.querySelectorAll('.ev')], view = p.querySelector('.view'), cap = p.querySelector('.cap');
  const go = (i, smooth) => rail.scrollTo({ left: evs[i].offsetLeft - rail.clientWidth * 120 / 1920, behavior: smooth ? 'smooth' : 'auto' });
  const upd = () => {                                      // 지금 보이는 구간 → 아래 흰 막대 · 위 「n장」
    const L = rail.scrollLeft + rail.clientWidth * .06, R = rail.scrollLeft + rail.clientWidth * .92;
    const vis = evs.filter(e => e.offsetLeft + e.offsetWidth > L && e.offsetLeft < R); if (!vis.length) return;
    const a = TL[vis[0].dataset.i].d, b = TL[vis[vis.length - 1].dataset.i].d, c = chOf(a);
    view.style.left = PX(X(a) - 4); view.style.width = PX(X(b) - X(a) + 8);
    cap.textContent = `${c.r}장 · ${c.t}`; p.querySelectorAll('.chl').forEach(l => l.classList.toggle('on', +l.dataset.r === c.r));
  };
  rail.onscroll = upd;
  rail.addEventListener('wheel', e => { if (Math.abs(e.deltaY) > Math.abs(e.deltaX)) { rail.scrollLeft += e.deltaY; e.preventDefault(); } }, { passive: false });   // 세로 휠도 옆으로
  let drag = null;                                         // 끌어서 넘기기
  rail.onpointerdown = e => { if (e.pointerType === 'mouse') drag = { x: e.clientX, s: rail.scrollLeft }; };
  rail.onpointermove = e => { if (drag) rail.scrollLeft = drag.s - (e.clientX - drag.x); };
  rail.onpointerup = rail.onpointerleave = () => drag = null;
  p.onclick = e => {
    if (lexNav(e, back)) return;
    const s = e.target.closest('.scrub'); if (!s) return;   // 아래 띠를 누르면 가장 가까운 날로
    const r = s.getBoundingClientRect(), x = 90 + (e.clientX - r.left) / r.width * 1740;
    go(TL.reduce((m, t, i) => Math.abs(X(t.d) - x) < Math.abs(X(TL[m].d) - x) ? i : m, 0), true);
  };
  const j = at ? TL.findIndex(t => t.d === at) : -1;
  if (j >= 0) { go(j); evs[j].classList.add('hi'); }
  upd();
}
const gname = k => {                                       // 「각의(閣議)·각의결정(閣議決定)」 → 한국어 「각의 · 각의결정」, 일본어 「閣議 · 閣議決定」
  const ja = [], ko = k.replace(/\(([^)]*)\)/g, (_, s) => { const keep = s.split(/,\s*/).filter(x => !(/[぀-ヿ一-鿿]/.test(x) && ja.push(x))); return keep.length ? `(${keep.join(', ')})` : ''; });
  return { ko: ko.replace(/\s*·\s*/g, ' · ').trim(), ja: ja.join(' · ') };
};
function sceneOf(img) {                                    // 사진 이름으로 장면(장 · 장소 · 날짜) 찾기
  for (const r of D.rounds) { const s = r.scenes.find(x => x.img === img); if (s) return { ...s, round: r.round }; }
  return null;
}
function lexicon(k = null, back = tree) {                  // 용어: 왼쪽 묶음별 목록, 오른쪽 뜻 · 장면 사진 · 연표에서 그 말이 나온 날
  const G = D.glossary || [], g = G.find(x => x.k === k) || G[0], nm = gname(g.k);
  const W = g.w || [nm.ko], rows = (D.timeline || []).filter(t => W.some(w => t.t.includes(w)));
  const sent = t => { const s = t.split('. '); return (s.find(x => W.some(w => x.includes(w))) || s[0]).replace(/\.$/, '') + '.'; };   // 그 말이 든 문장 하나
  const fk = rows.map(t => t.fork && D.forks[t.fork]).find(Boolean), sc = fk ? { ...fk.scene, round: fk.round } : g.img && sceneOf(g.img);
  const groups = [...new Set(G.map(x => x.g))].map(n => G.filter(x => x.g === n));
  let n = 0; const cut = groups.findIndex(x => (n += x.length) >= G.length / 2) + 1;   // 두 단으로: 앞 묶음들이 절반을 넘을 때까지 왼쪽
  const col = gs => `<div>${gs.map(x => `<small>${esc(x[0].g)}</small>${x.map(y => `<button class="it ${y === g ? 'on' : ''}" data-k="${esc(y.k)}">${esc(gname(y.k).ko)}</button>`).join('')}`).join('')}</div>`;
  show('crit lex', lexTop(1, `<div class="a list" style="left:${PX(100)};top:${PX(160)};width:${PX(640)}">${col(groups.slice(0, cut))}${col(groups.slice(cut))}</div>` + BOX(790, 160, 1, 840, 'hair')
    + `<div class="a ent" style="left:${PX(850)};top:${PX(150)};width:${PX(970)};height:${PX(850)}"><h2>${esc(nm.ko)}</h2>${nm.ja ? `<p class="ja">${esc(nm.ja)}</p>` : ''}
      ${sc ? `<div class="pic" style="background-image:url(media/${esc(sc.img)})"></div><small>${sc.round}장 · ${esc(sc.place || '')}${sc.date ? `, ${kdate(sc.date)}` : ''} · 재구성한 장면</small>` : ''}
      <p class="v">${esc(g.v)}${citeS(g.src)}</p>
      ${rows.length ? `<h3>연표에서</h3>${rows.map(t => `<button class="row ${t.fork ? 'fk' : ''}" data-d="${t.d}"><i></i><span>${sdate(t.d)}</span><b>${esc(sent(t.t))}</b><u>▸</u></button>`).join('')}` : ''}</div>`));
  const p = $('#panel');
  p.onclick = e => {
    if (lexNav(e, back)) return;
    const it = e.target.closest('.it'); if (it) return lexicon(it.dataset.k, back);
    const r = e.target.closest('.row'); if (r) chron(r.dataset.d, back);   // 날짜 줄 → 연표의 그날
  };
}
function sourcesPanel() {
  const used = new Set(); JSON.stringify({ ...D, sources: null }, (k, v) => (typeof v === 'string' && D.sources[v] && used.add(v), v));   // 갈림길 근거·상황 자료·속보·연표·용어·장면 구석 출처가 가리킨 자료 전부
  const rows = [...used].map(id => D.sources[id]).filter(Boolean).sort((a, b) => (a.d || '').localeCompare(b.d || ''));
  panel(`<h1>자료와 출처</h1><p><small>${esc(D.title.note || '')} 게임 안에서 근거·출처로 쓴 자료 ${rows.length}건. 기존 「도쿄 특파원」 출처 자료실의 자료는 같은 번호를 씁니다.</small></p>
  <table>${rows.map(r => `<tr><td>${esc(r.d || '')}</td><td><a href="${esc(r.u)}" target="_blank" rel="noopener">${esc(r.t)}</a><br><small>${esc(r.o || '')}</small></td></tr>`).join('')}</table>
  <h2>사진</h2><table>${(D.photoCredits || []).map(r => `<tr><td><a href="${esc(r.u)}" target="_blank" rel="noopener">${esc(r.t)}</a><br><small>${esc(r.o || '')}</small></td></tr>`).join('')}</table>
  <h2>소리</h2><table>${(AUD().credits || []).map(r => `<tr><td>${r.u ? `<a href="${esc(r.u)}" target="_blank" rel="noopener">${esc(r.t)}</a>` : esc(r.t)}<br><small>${esc(r.o || '')}</small></td></tr>`).join('')}</table>`, menu, '돌아가기');
}

// ── 입력 ──
$('#sub').onclick = advance; $('#stage').onclick = advance;
$('#skip').onclick = () => { const j = flow.findIndex(s => s.group !== 'opening'); S.replay ? menu() : play(j); };
addEventListener('keydown', e => {
  if (e.key === 'Escape') { const bx = document.querySelector('#choice .brief:not([hidden])'); return bx ? bx.querySelector('.close').click() : askQuit(); }
  if ([' ', 'Enter', 'ArrowRight'].includes(e.key) && !e.target.closest('button') && !$('#quit')) { e.preventDefault(); advance(); }   // 그만할지 묻는 창이 떠 있으면 뒤의 자막을 넘기지 않는다
});
function askQuit() {                                       // Esc: 바로 제목으로 나가지 않고 화면 안에서 한 번 묻는다 (confirm()은 막힌 브라우저가 있다). 묻는 동안에도 뒤의 장면은 멈추지 않는다
  const old = $('#quit'); if (old) return old.remove();    // 창이 떠 있을 때 한 번 더 누르면 닫힌다
  if (!D) return;
  if (!S || S.replay || $('#menu').className) return menu();   // 제목·출처 화면·오프닝 다시 보기에서는 잃을 것이 없어 묻지 않는다
  const q = document.createElement('div'); q.id = 'quit';
  q.innerHTML = `<div><b>정말 그만하시겠습니까?</b>${localStorage.getItem(SAVE) ? '<p>여기까지는 저장되어 있습니다.<br>제목 화면의 「이어하기」를 누르면 이 장면부터 다시 할 수 있습니다.</p>' : ''}<div class="row"><button type="button" data-quit="1">그만하기</button><button type="button">계속하기</button></div></div>`;
  q.onclick = e => { if (e.target !== q && e.target.tagName !== 'BUTTON') return; q.remove(); if (e.target.dataset.quit) menu(); };   // 창 밖을 눌러도 닫힌다
  $('#screen').appendChild(q); q.querySelector('button:last-child').focus({ preventScroll: true });
}
window.dbg = { play: i => play(i), jump: id => play(flow.findIndex(s => s.id === id)), S: () => S };
load();
