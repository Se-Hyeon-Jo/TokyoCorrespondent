// 도쿄 특파원 시즌 5 플레이 프로토타입: 화면 진행과 게임 규칙.
// 화면 모양은 Figma 레이어를 옮긴 HTML 이고(Tools/s5/figma2html.py), 이 파일은 글을 바꾸고 누를 곳을 붙인다.
// 요소는 Figma 레이어 이름(data-n)이나 글 내용으로 찾는다. 시안의 레이어 이름을 바꾸면 여기서도 바꾼다.
(() => {
'use strict';
const $ = (s, r = document) => r.querySelector(s);
const $$ = (s, r = document) => [...r.querySelectorAll(s)];

/* ---------- 바탕: 그림, 크기 맞춤, 글 ---------- */
for (const el of $$('[data-img]')) {
  const src = IMG[el.dataset.img]; if (!src) continue;
  const p = el.dataset.imgpos.split('/');
  el.style.backgroundImage = 'url(' + src + ')'; el.style.backgroundPosition = p[0]; el.style.backgroundSize = p[1];
}
function fit() { const s = Math.min(innerWidth / 1920, innerHeight / 1080); $('#stage').style.transform = 'scale(' + s + ')'; }
addEventListener('resize', fit); fit();

const isK = c => /[ᄀ-ᇿ㄰-㆏가-힣]/.test(c);
const isJ = c => /[぀-ヿ㐀-鿿　-〿＀-￯]/.test(c);
const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
function psHtml(s) {
  let out = '', i = 0; s = String(s);
  while (i < s.length) {
    const k = isK(s[i]) ? 'k' : isJ(s[i]) ? 'j' : ''; let j = i + 1;
    while (j < s.length && (isK(s[j]) ? 'k' : isJ(s[j]) ? 'j' : '') === k) j++;
    out += k ? '<span class="' + k + '">' + esc(s.slice(i, j)) + '</span>' : esc(s.slice(i, j)); i = j;
  }
  return out;
}
// 글 바꾸기: Pretendard 대역 글(data-ps)은 한글 묶음을 다시 감싸고, 여러 글꼴이 섞인 글은 첫 조각 모양을 따른다
function setText(el, s) {
  if (!el) return;
  if (el.dataset.ps) { el.innerHTML = psHtml(s); return; }
  if (el.dataset.mix) {
    const first = el.querySelector('span');
    const kSpan = [...el.querySelectorAll('span')].find(sp => isK(sp.textContent[0] || ''));
    if (first && kSpan && first !== kSpan) {
      const kStyle = kSpan.getAttribute('style') || '';
      let out = '', i = 0; s = String(s);
      while (i < s.length) { const k = isK(s[i]); let j = i + 1; while (j < s.length && isK(s[j]) === k) j++; out += k ? '<span style="' + kStyle + '">' + esc(s.slice(i, j)) + '</span>' : esc(s.slice(i, j)); i = j; }
      el.innerHTML = out; return;
    }
  }
  el.textContent = s;
}
const scr = k => $('#scr-' + k);
const N = (root, name) => root && root.querySelector('[data-n="' + CSS.escape(name) + '"]');
const NN = (root, name) => root ? $$('[data-n="' + CSS.escape(name) + '"]', root) : [];
const T = (root, start) => root && $$('.t', root).find(e => e.textContent.replace(/\s+/g, ' ').startsWith(start));
const TT = (root, start) => root ? $$('.t', root).filter(e => e.textContent.replace(/\s+/g, ' ').startsWith(start)) : [];
const byId = id => $('[data-id="' + CSS.escape(id) + '"]');
function hit(el, fn) {
  if (!el) return el;
  el.classList.add('hit'); el.tabIndex = 0; el.setAttribute('role', 'button');
  el.onclick = e => { e.stopPropagation(); fn(e); };
  el.onkeydown = e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); fn(e); } };
  return el;
}
let toastT = 0;
function toast(msg) { const t = $('#toast'); t.textContent = msg; t.classList.add('on'); clearTimeout(toastT); toastT = setTimeout(() => t.classList.remove('on'), 2600); }
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

/* ---------- 화면 바꾸기 ---------- */
const DESK = ['inbox', 'papers', 'day', 'sources', 'call', 'archive', 'board', 'calendar', 'write', 'ripple', 'actually', 'short', 'election', 'ledger', 'epend', 'final'];
const ON = {};      // 화면이 열릴 때 부르는 함수
let cur = null;
function show(key) {
  for (const s of $$('.scr.on')) s.classList.remove('on');
  const el = scr(key); if (!el) { toast('준비 중인 화면이에요'); return; }
  el.classList.add('on'); cur = key;
  document.body.classList.toggle('desk', DESK.includes(key));
  if (ON[key]) ON[key](el);
  if (DESK.includes(key)) bars(key);
  try { sessionStorage.setItem('s5-last', key); } catch (e) { /* 저장이 막혀도 진행 */ }
}
function overlay(key, on) { const el = scr(key); if (el) el.classList.toggle('on', !!on); if (on && ON[key]) ON[key](el); }

/* ---------- 팀 확인용 화면 바로 가기 ---------- */
const NAMES = { open: '오프닝', title: '시작 화면', episodes: '에피소드 고르기', briefing: '에피소드 브리핑', inbox: '지국 책상 · 받은편지함', papers: '조간', day: '오늘의 취재', sources: '취재원', call: '전화 통화', archive: '자료실', board: '사건 보드', calendar: '달력', transition: '장면 전환 카드', write: '기사 작성', ripple: '파장', actually: '실제로는', short: '짧은 기사', friday: '금요일 회견', election: '선거의 밤', ledger: '문서 대조', epend: '에피소드 결산', ending1: '엔딩 1', ending2: '엔딩 2', final: '기자 결산' };
$('#dev-menu').innerHTML = Object.keys(NAMES).filter(k => scr(k)).map(k => '<a href="#' + k + '" data-k="' + k + '">' + NAMES[k] + '</a>').join('')
  + '<a href="sources.html" target="_blank" rel="noopener" style="border-top:1px solid #333c46">출처 자료실 (원본 파일 목록) ↗</a>';
$('#dev-btn').onclick = () => $('#dev').classList.toggle('open');
$('#dev-menu').onclick = e => { const a = e.target.closest('a'); if (!a || !a.dataset.k) return; e.preventDefault(); $('#dev').classList.remove('open'); show(a.dataset.k); };

/* ===== 아래부터 게임 ===== */
/*GAME*/

const start = (location.hash || '').slice(1);
show(scr(start) ? start : 'open');
})();
