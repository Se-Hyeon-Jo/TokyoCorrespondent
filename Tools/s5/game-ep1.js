/* ===== 에피소드 1 · 전후 70년 담화 한 판 =====
   흐름: 8월 6일 짧은 기사 → 8월 13일 하루 두 칸 → 8월 14일 담화 날(메일·자료실·통화·기사) → 파장 → 실제로는
        → 9월 19일 조간 발제 → 에피소드 결산 → (프로토타입 끝) 엔딩 미리 보기 → 기자 결산
   실존 인물의 말은 공식 문서 원문만 쓴다. 가상 인물·가상 반응은 화면에 '가상'이라고 적는다. */

const S = {
  day: 'd0', clock: '15:10', stamina: 78, desk: 60, rep: 40, rival: 20,
  tak: { rank: 1, trust: 45 }, sae: { rank: 1, trust: 51 },
  promise: '이름은 쓰지 않는다 · 지키는 중', named: false,
  docs: new Set(), heard: {}, interp: new Set(), rumor: 0,
  short: null, plan: { noon: null, night: null }, planDone: false,
  inbox: [], mailSel: 0, searches: [], selItem: null,
  art: { head: 1, ev: new Set(), tone: 1, termA: 0, termB: 1, anon: true },
  result: null, pitch: null, called: false, d2step: 0, flags: {},
};

/* 자료실: 날짜가 된 자료만 보인다(설계서 6.5). 원문은 공식 문서에서 그대로 옮긴 문장이다. */
const DOCS = {
  mur: { g: '원문 A', org: '총리관저 · 무라야마 내각', d: '1995.8.15', from: 0, ti: '戦後50周年の終戦記念日にあたって', ko: '전후 50주년 종전기념일을 맞아 (무라야마 담화)',
    gist: '식민지 지배와 침략으로 아시아 여러 나라 사람들에게 큰 손해와 고통을 주었다고 하고, 총리 자신의 말로 통절한 반성과 사죄를 표명했다.',
    q: 'ここにあらためて痛切な反省の意を表し、心からのお詫びの気持ちを表明いたします。', kw: '무라야마 담화 사죄 반성 침략 식민지 1995 お詫び 談話 오와비' },
  koi: { g: '원문 A', org: '총리관저 · 고이즈미 내각', d: '2005.8.15', from: 0, ti: '内閣総理大臣談話（戦後60年）', ko: '전후 60년 총리 담화 (고이즈미 담화)',
    gist: '무라야마 담화의 표현을 이어받아, 식민지 지배와 침략에 대해 통절한 반성과 진심 어린 사죄의 마음을 다시 표명했다.',
    q: 'ここに改めて痛切な反省と心からのお詫びの気持ちを表明するとともに', kw: '고이즈미 담화 사죄 반성 침략 2005 お詫び 談話 오와비' },
  kono: { g: '원문 A', org: '내각관방장관 고노 요헤이', d: '1993.8.4', from: 0, ti: '慰安婦関係調査結果発表に関する河野内閣官房長官談話', ko: '위안부 관계 조사 결과 발표에 관한 고노 관방장관 담화',
    gist: '위안소 설치와 관리에 옛 일본군이 직간접으로 관여했다고 인정하고, 피해자들에게 사죄와 반성의 뜻을 밝혔다.',
    q: '心からお詫びと反省の気持ちを申し上げる。', kw: '고노 담화 위안부 사죄 1993 관방장관 お詫び 談話' },
  rep: { g: '정리 B', org: '21세기 구상 간담회 (총리 자문)', d: '2015.8.6', from: 1, ti: '21世紀構想懇談会 報告書', ko: '21세기 구상 간담회 보고서',
    gist: '전후 70년 담화를 앞두고 총리 자문 기구가 낸 보고서. 만주사변 이후 일본이 대륙 침략을 확대했다고 적었다. 사죄를 담화에 넣으라는 권고는 하지 않았다.',
    q: '', kw: '간담회 보고서 21세기 구상 침략 만주사변 2015 담화' },
  d70: { g: '원문 A', org: '총리관저 · 각의 결정', d: '2015.8.14', from: 3, ti: '内閣総理大臣談話（戦後70年）', ko: '전후 70년 총리 담화 (아베 담화)',
    gist: '‘침략’ ‘식민지 지배’ ‘반성’ ‘사죄’ 네 낱말이 모두 들어갔다. 다만 사죄는 역대 내각이 표명해 왔고 그 입장이 흔들리지 않는다고 소개하는 방식이다. 전쟁과 관계없는 다음 세대에게 사죄를 계속할 숙명을 지워서는 안 된다는 문장도 있다.',
    q: '我が国は、先の大戦における行いについて、繰り返し、痛切な反省と心からのお詫びの気持ちを表明してきました。', kw: '아베 담화 전후 70년 사죄 반성 침략 식민지 2015 お詫び 談話 각의 결정 오와비' },
};
// 시간 단계: 0=8.6, 1=8.13, 2=8.14 오전, 3=8.14 18시 이후
const stage = () => S.day === 'd0' ? 1 : S.day === 'd1' ? 2 : S.day === 'd2' ? (S.d2step >= 1 ? 3 : 2) : 4;
const docOpen = k => stage() >= DOCS[k].from;

/* 노션 출처 DB에서 뽑은 자료(Tools/sources/collect.py → build.py 가 SRCDB 로 넣는다).
   자료실에는 게임 속 날짜까지 발행된 것만 뜬다. 원본 파일은 GitHub 릴리스 sources-latest 에 있다. */
const REL = 'https://github.com/Se-Hyeon-Jo/TokyoCorrespondent/releases/download/sources-latest/';
const DB = (typeof SRCDB !== 'undefined' && SRCDB.sources) || [];
const GL = { A: '원문 A', B: '정리 B', C: '학술 C', D: '언론 D', E: '당사자 E', F: '참고 F' };
const gameDate = () => ['', '2015-08-06', '2015-08-13', '2015-08-14', '2015-09-19'][stage()];
const ymd = s => s ? s.replace(/^(\d{4})-0?(\d+)-0?(\d+)$/, '$1.$2.$3') : '날짜 미상';
const cut = (s, n) => s.length > n ? s.slice(0, n - 1) + '…' : s;
const dbOf = id => DB.find(x => 'db:' + x.id === id);
const dbRead = () => S.dbRead || (S.dbRead = new Set());
function dbHits(k) {
  const gd = gameDate();
  return DB.filter(x => x.d && x.d <= gd && (x.t + ' ' + x.o + ' ' + x.m + ' ' + x.e.join(' ')).toLowerCase().includes(k))
    .sort((a, b) => a.g.localeCompare(b.g) || b.d.localeCompare(a.d)).map(x => 'db:' + x.id);
}
function srcOpen(x) { const u = x && (x.f.length ? REL + x.f[0] : x.u); if (u) window.open(u, '_blank', 'noopener'); else toast('열 수 있는 원본이 없어요'); }
// 이 판의 핵심 문서 다섯 개를 출처 DB의 같은 문서와 잇는다
const DOCDB = { mur: x => /村山/.test(x.t) && /談話/.test(x.t), koi: x => /小泉/.test(x.t) && x.d.startsWith('2005-08'),
  kono: x => /河野/.test(x.t) && /談話/.test(x.t) && !/検討|経緯/.test(x.t), rep: x => /21世紀構想懇談会/.test(x.t), d70: x => x.d === '2015-08-14' && /内閣総理大臣談話/.test(x.t) };
const docSrc = k => DOCDB[k] && DB.filter(DOCDB[k]).sort((a, b) => b.f.length - a.f.length)[0];

/* 사건 보드 항목. 확인은 설계서 6.2 규칙: 원문 A 하나, 또는 최초 출처가 다른 두 곳 */
function boardItems() {
  const out = [];
  const d70 = S.docs.has('d70');
  if (d70) {
    out.push({ id: 'f1', kind: '사실', text: '담화에 ‘침략’ ‘식민지 지배’ ‘반성’ ‘사죄’ 네 낱말이 모두 들어갔다', src: '원문 A · 전후 70년 담화 전문 (총리관저, 8.14)', ok: true, a: true });
    out.push({ id: 'f2', kind: '사실', text: '‘사죄’는 “거듭 … 표명해 왔습니다”라는 문장에 나온다', src: '원문 A · 전후 70년 담화 전문 (총리관저, 8.14)', ok: true, a: true });
  }
  if (S.docs.has('mur')) out.push({ id: 'f3', kind: '사실', text: '1995년 무라야마 담화는 총리 자신의 말로 “사죄의 마음을 표명합니다”라고 했다', src: '원문 A · 무라야마 담화 전문 (1995.8.15) · 비교용', ok: true, a: true });
  if (S.docs.has('koi')) out.push({ id: 'f4', kind: '사실', text: '2005년 고이즈미 담화도 무라야마 담화의 반성과 사죄 표현을 이어받았다', src: '원문 A · 고이즈미 담화 전문 (2005.8.15) · 비교용', ok: true, a: true });
  if (S.docs.has('rep')) out.push({ id: 'f5', kind: '사실', text: '총리 자문 간담회 보고서는 만주사변 이후 ‘대륙 침략을 확대했다’고 적었다', src: '정리 B · 21세기 구상 간담회 보고서 (8.6)', ok: true, a: false });
  const h = S.heard.h1;
  if (h) {
    const two = h.size >= 2, ok = d70 || two;
    out.push({ id: 'h1', kind: '들은 말', text: '“‘사죄’는 들어가되, 역대 내각의 입장을 잇는 식”', src: [...h].map(x => x === 'tak' ? '다카세 과장(가상)' : '사에키 기자(가상)').join(', ') + ' · 최초 출처 ' + (two ? '두 곳' : '한 곳') + (d70 ? ' · 원문과 맞춰 봄' : ''), ok, a: false });
  }
  if (S.heard.h2) out.push({ id: 'h2', kind: '들은 말', text: '“문안은 마지막 날까지 고쳤다. 어느 대목인지는 말 못 한다”', src: '다카세 과장(가상) · 최초 출처 본인 · 원문으로 확인할 수 없는 말', ok: false, a: false });
  if (S.interp.has('i1')) out.push({ id: 'i1', kind: '해석', text: '‘침략’이라는 말보다 그 주어가 누구인지가 쟁점이 될 것이다', src: '외신기자클럽에서 만난 외국 특파원(가상) · 해석은 확인되지 않는다', ok: false, a: false, interp: true });
  if (S.interp.has('i2')) out.push({ id: 'i2', kind: '해석', text: '‘사죄’가 담화 자신의 말인지, 과거 내각의 말을 옮긴 것인지가 관건이다', src: '대사관 서기관(가상) · 해석은 확인되지 않는다', ok: false, a: false, interp: true });
  if (S.rumor) out.push({ id: 'r1', kind: '소문', text: '‘사죄’가 담화에서 빠진다', src: '기자실 · 최초 출처 모름' + (S.rumor > 1 ? ' · 사에키 기자도 누가 처음 한 말인지 몰랐다' : ''), ok: false, a: false, rumor: true });
  return out;
}

/* 기사 점수 (설계서 6.6 가중치: 원문 A 22, B 16, 들은 말 확인 12, 미확인 0.55배) */
const HEADS = [
  { t: '아베 전후 70년 담화… ‘역대 내각 입장 계승’ 방식으로 사죄 언급', heat: 30, cut: 0, tag: '자극 낮음' },
  { t: '아베 담화, 네 단어 다 넣었지만 ‘직접 사죄’는 없었다', heat: 55, cut: -2, tag: '자극 보통' },
  { t: '아베, 끝내 사죄하지 않았다', heat: 88, cut: -12, tag: '자극 높음 · 원문과 다를 수 있음' },
];
function score() {
  const items = boardItems(); const used = items.filter(x => S.art.ev.has(x.id));
  const rows = []; let trust = 0;
  const A = used.filter(x => x.a), B = used.filter(x => !x.a && x.ok && x.kind === '사실');
  const heard = used.filter(x => x.kind === '들은 말'), rum = used.filter(x => x.rumor), interp = used.filter(x => x.interp);
  if (A.length) { trust += 22 * A.length; rows.push(['근거', '원문 A ' + A.length + '개 (' + A.map(() => 22).join(' + ') + ')', '+' + 22 * A.length]); }
  else rows.push(['근거', '원문 A 없음', '0']);
  if (B.length) { trust += 16 * B.length; rows.push(['정리 자료', '정리 B ' + B.length + '개', '+' + 16 * B.length]); }
  const hok = heard.filter(x => x.ok), hno = heard.filter(x => !x.ok);
  if (hok.length) { trust += 12 * hok.length; rows.push(['들은 말', '확인됨 ' + hok.length + '개', '+' + 12 * hok.length]); }
  if (hno.length) { const v = Math.round(12 * 0.55 * hno.length); trust += v; rows.push(['미확인 근거', hno.length + '개 (0.55배)', '+' + v]); }
  else rows.push(['미확인 근거', '없음 (있으면 0.55배)', '0']);
  if (interp.length) rows.push(['해석', '누구의 해석인지 밝힘', '0']);
  const termOk = S.docs.has('d70') && S.art.termB === 1;
  if (termOk) { trust += 6; rows.push(['용어', '원문을 읽고 담화 표현을 그대로 옮김', '+6']); } else rows.push(['용어', S.docs.has('d70') ? '담화 표현을 한국식으로 바꿈' : '원문을 읽지 않고 옮김', '0']);
  const h = HEADS[S.art.head]; trust += h.cut; rows.push(['헤드라인', h.tag, String(h.cut)]);
  if (rum.length) { trust -= 15; rows.push(['소문', '근거로 씀', '-15']); } else rows.push(['소문', '쓰지 않음', '0']);
  const heat = h.heat + (rum.length ? 10 : 0) + (S.art.tone === 0 ? 8 : 0);
  let kind;
  if (rum.length || S.art.head === 2) kind = '정정보도';
  else if (!S.docs.has('d70') || !A.some(x => x.id === 'f1' || x.id === 'f2')) kind = '한발 늦은 기사';
  else if (S.heard.h1 && S.heard.h1.size >= 2 && heard.some(x => x.id === 'h1') && trust >= 55) kind = '특종';
  else if (trust >= 55 && heat < 70) kind = '정론';
  else if (heat >= 70) kind = '화제작';
  else kind = '평범한 기사';
  return { trust: clamp(Math.round(trust), 0, 100), heat, kind, rows, used };
}

/* ---------- 공통 도구 ---------- */
const CHK_ON = '<svg width="18" height="18" viewBox="0 0 18 18" fill="none" xmlns="http://www.w3.org/2000/svg"><rect width="18" height="18" rx="3" fill="#2C5E86"/><path d="M4.5 9.2L7.5 12.1L13.5 6" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" stroke="white"/></svg>';
const LEDGER_ON = '<svg width="110" height="24" viewBox="0 0 110 24" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M106.25 3.75H95.75C94.09 3.75 92.75 5.09 92.75 6.75V17.25C92.75 18.91 94.09 20.25 95.75 20.25H106.25C107.91 20.25 109.25 18.91 109.25 17.25V6.75C109.25 5.09 107.91 3.75 106.25 3.75Z" fill="#2C5E86" stroke-width="1.5" stroke="#2C5E86"/><path d="M96.5 12.3L99.6 15.3L105.5 8.9" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" stroke="white"/></svg>';
const LEDGER_OFF = '<svg width="110" height="24" viewBox="0 0 110 24" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M106.25 3.75H95.75C94.09 3.75 92.75 5.09 92.75 6.75V17.25C92.75 18.91 94.09 20.25 95.75 20.25H106.25C107.91 20.25 109.25 18.91 109.25 17.25V6.75C109.25 5.09 107.91 3.75 106.25 3.75Z" fill="white" stroke-width="1.5" stroke="#8A97A1"/></svg>';
const tx = el => el ? $$('.t', el) : [];
function fill(el, arr) { tx(el).forEach((t, i) => { if (arr[i] !== undefined && arr[i] !== null) setText(t, arr[i]); }); }
function vis(el, on) { if (el) el.hidden = !on; }
function setRadio(row, on) {
  const r = N(row, '라디오'); if (!r) return;
  let dot = N(r, '고름 표시');
  if (on && !dot) { dot = document.createElement('div'); dot.className = 'n'; dot.dataset.n = '고름 표시'; dot.style.cssText = 'position:absolute;left:5px;top:5px;width:8px;height:8px;border-radius:50%;background:#2c5e86'; r.appendChild(dot); }
  if (!on && dot) dot.parentNode.removeChild(dot);
  const t = tx(row)[0]; if (t) t.style.fontWeight = on ? 500 : 400;
}
function setCheck(row, on) {
  const box = N(row, '체크 칸'); if (!box) return;
  let m = N(box, '고름 표시');
  if (on && !m) { m = document.createElement('div'); m.className = 'n v'; m.dataset.n = '고름 표시'; m.style.cssText = 'position:absolute;left:0;top:0;width:18px;height:18px'; m.innerHTML = CHK_ON; box.appendChild(m); }
  if (!on && m) m.parentNode.removeChild(m);
}
function radioGroup(rows, sel, onPick) {
  rows.forEach((r, i) => { setRadio(r, i === sel); hit(r, () => { rows.forEach((x, j) => setRadio(x, j === i)); onPick(i); }); });
}
function kv(root, name, value) { const row = N(root, name); if (row) { const t = tx(row); setText(t[t.length - 1], value); } return row; }
// 목록 다시 만들기: 첫 줄을 본으로 복제해 채운다
function rebuild(rows, data, fillRow) {
  const tpl = rows[0]; const parent = tpl.parentNode; const anchor = rows[rows.length - 1].nextSibling;
  rows.forEach(r => parent.removeChild(r));
  return data.map((d, i) => { const c = tpl.cloneNode(true); c.removeAttribute('data-id'); parent.insertBefore(c, anchor); fillRow(c, d, i); return c; });
}
function paint(el, color) { if (el) el.style.background = color ? 'linear-gradient(' + color + ',' + color + ')' : 'none'; }
const DATES = { d0: '8월 6일 목요일', d1: '8월 13일 목요일', d2: '8월 14일 금요일', d3: '2015년 9월 19일 토요일', d4: '2015년 12월 31일 목요일' };
const fmtDate = () => DATES[S.day] + '  ' + S.clock;
const mins = c => { const [h, m] = c.split(':').map(Number); return h * 60 + m; };
const hhmm = m => String(Math.floor(m / 60)).padStart(2, '0') + ':' + String(m % 60).padStart(2, '0');
function addMin(m) { S.clock = hhmm(Math.min(mins(S.clock) + m, 23 * 60 + 59)); }

/* ---------- 지국 책상의 윗줄과 아랫줄 ---------- */
const BAR = $('#desk-bars');
const TABS = { '받은편지함 1': 'inbox', '조간': 'papers', '오늘의 취재': 'day', '취재원': 'sources', '사건 보드': 'board', '자료실': 'archive', '달력': 'calendar', '기사 작성': 'write' };
const tabFrames = $$('[data-n^="탭 "]', BAR);
const tabInd = N(BAR, '선택 표시');
const TAB_OF = { inbox: 'inbox', papers: 'papers', day: 'day', sources: 'sources', call: 'sources', board: 'board', archive: 'archive', calendar: 'calendar', write: 'write', ripple: 'write', actually: 'write', short: 'write', ledger: 'archive' };
let preview = false;
for (const f of tabFrames) {
  const key = TABS[f.dataset.n.slice(2)];
  hit(f, () => {
    if (preview) { toast('미리 보기에서는 탭을 쓰지 않아요'); return; }
    if (key === 'write' && !(S.day === 'd2' && S.d2step >= 1)) { if (S.day === 'd0') { show('short'); return; } toast('큰 기사는 담화가 나온 뒤에 써요'); return; }
    if (key === 'day' && S.day !== 'd1') { toast(S.day === 'd2' ? '오늘은 담화 날이에요. 메일과 자료실로 움직여요' : '오늘의 취재는 8월 13일에 열려요'); return; }
    if (key === 'papers' && S.day !== 'd3') { toast('조간은 9월 19일 아침에 열려요'); return; }
    show(key);
  });
}
const btnNext = N(BAR, '계속'), btnText = tx(btnNext)[0], dateEl = N(BAR, '날짜'), statusEl = N(BAR, '상태');
hit(btnNext, () => next());
function bars(key) {
  const tk = TAB_OF[key];
  for (const f of tabFrames) {
    const on = TABS[f.dataset.n.slice(2)] === tk, t = tx(f)[0];
    t.style.color = on ? '#1c262e' : '#5e6c77'; t.style.fontWeight = on ? 500 : 400;
    if (on) { f.appendChild(tabInd); tabInd.style.width = f.offsetWidth + 'px'; }
  }
  vis(tabInd, !!tk);
  const unread = S.inbox.filter(m => !m.read).length;
  setText(tx(tabFrames[0])[0], unread ? '받은편지함 ' + unread : '받은편지함');
  setText(btnText, key === 'final' ? '처음 화면으로' : key === 'epend' ? '에피소드 2로' : '계속');
  btnNext.style.left = (1892 - btnNext.offsetWidth) + 'px';
  setText(dateEl, preview ? S.pvDate : key === 'final' ? '2026년 11월 30일 월요일' : fmtDate());
  dateEl.style.width = 'auto'; dateEl.style.left = 'auto'; dateEl.style.right = (1920 - (1892 - btnNext.offsetWidth - 28)) + 'px';
  setText(statusEl, '체력 ' + S.stamina + '     경쟁사 ' + S.rival + '%     데스크 신뢰 ' + S.desk);
  statusEl.style.width = 'auto'; statusEl.style.left = '50%'; statusEl.style.transform = 'translateX(-50%)';
}
function refreshBars() { if (DESK.includes(cur)) bars(cur); }
/* ---------- 오프닝 ---------- */
const CAPS = [['2019 · 7', '일본은 반도체 소재 세 가지의\n한국 수출 심사를 까다롭게 바꿨다.'], ['2022 · 12', '일본은 상대의 미사일 기지를 칠 수 있는\n‘반격 능력’을 갖기로 했다.'], ['2015 · 8', '일본 총리의 담화 한 문장에\n한국의 아침 신문이 달라졌다.'], ['', '이 결정들은 왜 내려졌을까.\n도쿄에서 그 이유를 묻는 기자가 된다.']];
let openT = 0;
ON.open = el => {
  const sc = scr('open'); let i = 0, t0 = Date.now(); const dur = 18000;
  const step = () => { const [d, c] = CAPS[i % CAPS.length]; setText(T(sc, '20') || byId('4:81'), d); setText(byId('4:81'), d); setText(byId('4:82'), c); };
  step(); clearInterval(openT);
  openT = setInterval(() => {
    if (cur !== 'open') { clearInterval(openT); return; }
    const p = Math.min(1, (Date.now() - t0) / dur);
    byId('4:84').style.width = (1920 * p) + 'px';
    const s = Math.floor(p * 60); setText(byId('4:85'), '0:' + String(s).padStart(2, '0') + ' / 1:00');
    const k = Math.min(CAPS.length - 1, Math.floor(p * CAPS.length)); if (k !== i) { i = k; step(); }
    if (p >= 1) { clearInterval(openT); show('title'); }
  }, 100);
  setText(byId('4:80'), '필요성 영상 자리  ·  지금 장면은 임시 그림');
};
hit(byId('4:86'), () => { clearInterval(openT); show('title'); });

/* ---------- 시작 화면 ---------- */
const MENU_ON = '#efa54e', MENU_TX = '#1b0f07', MENU_OFF_TX = '#f2e6d8';
function menu(items, acts) {
  const set = i => items.forEach((it, j) => { paint(it, j === i ? MENU_ON : null); tx(it)[0].style.color = j === i ? MENU_TX : MENU_OFF_TX; });
  items.forEach((it, i) => { hit(it, acts[i]); it.onmouseenter = () => { if (!it.classList.contains('off')) set(i); }; });
  return set;
}
const titleItems = NN(scr('title'), '시작 메뉴 항목');
titleItems[1].style.opacity = ''; titleItems[1].classList.add('off');
const setTitle = menu(titleItems, [() => show('episodes'), () => toast('저장된 진행이 없어요'), () => show('open'), () => toast('설정은 준비 중이에요')]);
let titleSel = 0;
document.addEventListener('keydown', e => {
  if (cur !== 'title') return;
  const ok = [0, 2, 3];
  if (e.key === 'ArrowDown') titleSel = ok[(ok.indexOf(titleSel) + 1) % ok.length];
  else if (e.key === 'ArrowUp') titleSel = ok[(ok.indexOf(titleSel) + ok.length - 1) % ok.length];
  else if (e.key === 'Enter') { titleItems[titleSel].click(); return; } else return;
  setTitle(titleSel);
});

/* ---------- 에피소드 고르기 · 브리핑 ---------- */
const epCards = NN(scr('episodes'), '에피소드 카드');
const epMenu = NN(scr('episodes'), '시작 메뉴 항목');
menu(epMenu, [() => show('briefing'), () => show('title')]);
hit(epCards[0], () => show('briefing'));
hit(epCards[1], () => toast('에피소드 2는 준비 중이에요'));
hit(epCards[2], () => startPreview('ledger'));
hit(epCards[3], () => startPreview('election'));
for (const c of [epCards[2], epCards[3]]) setText(T(c, '준비 중'), '미리 보기');
for (const c of epCards) { c.style.transition = 'transform .15s'; c.onmouseenter = () => { c.style.transform = 'translateY(-4px)'; }; c.onmouseleave = () => { c.style.transform = ''; }; }
document.addEventListener('keydown', e => {
  if (cur === 'episodes') { if (e.key === 'Enter') show('briefing'); if (e.key === 'Escape') show('title'); }
  else if (cur === 'briefing') { if (e.key === 'Enter') startEp1(); if (e.key === 'Escape') show('episodes'); }
});
menu(NN(scr('briefing'), '시작 메뉴 항목'), [() => startEp1(), () => show('episodes')]);

/* ---------- 메일 ---------- */
const MAILS = {
  w0806: { from: '통신 속보', ini: '속', time: '14:50', date: '2015년 8월 6일 (목) 오후 2:50', addr: 'flash@wire.example', tag: '', sub: '총리 자문 간담회, 담화 앞두고 보고서 제출',
    body: '총리 자문 기구인 21세기 구상 간담회가 6일 아베 총리에게 보고서를 냈다.\n\n보고서는 전후 70년 담화의 밑그림으로 꼽힌다.\n보고서 전문은 자료실에 들어왔다.',
    card: [['21세기 구상 간담회 보고서', '자료실에 들어왔어요', '자료실에서 읽기', () => openArchive('간담회')]] },
  desk0806: { from: '서울 본사 데스크', ini: '데', time: '15:05', date: '2015년 8월 6일 (목) 오후 3:05', addr: 'desk@seoul-daily.example', tag: '가상 인물', sub: '간담회 보고서, 단신으로 받는다',
    body: '도쿄,\n\n담화 밑그림이다. 오늘 안에 단신 하나 보내라.\n쓸 게 없으면 넘겨도 된다. 그러면 경쟁사가 쓴다.\n\n데스크',
    card: [['짧은 기사 · 오늘 안에', '헤드라인과 근거 한두 개만 고르면 돼요', '짧은 기사 쓰기', () => show('short')]] },
  desk0813: { from: '서울 본사 데스크', ini: '데', time: '08:50', date: '2015년 8월 13일 (목) 오전 8:50', addr: 'desk@seoul-daily.example', tag: '가상 인물', sub: '내일이 담화다. 오늘은 사람을 만나라',
    body: '도쿄,\n\n내일 저녁 전후 70년 담화가 나온다.\n오늘은 낮과 밤, 두 번 움직일 수 있다. 누구를 만날지 정해라.\n\n데스크',
    card: [['오늘의 취재 · 낮과 밤 두 칸', '어디에 쓸지 고르고 하루를 실행해요', '오늘의 취재 열기', () => show('day')]] },
  w0814: { from: '통신 속보', ini: '속', time: '08:40', date: '2015년 8월 14일 (금) 오전 8:40', addr: 'flash@wire.example', tag: '', sub: '아베 총리, 오늘 저녁 전후 70년 담화 발표',
    body: '정부는 오늘 각의에서 전후 70년 담화를 결정하고, 저녁 총리 회견에서 발표한다.', card: [] },
  desk0814: { from: '서울 본사 데스크', ini: '데', time: '09:12', date: '2015년 8월 14일 (금) 오전 9:12', addr: 'desk@seoul-daily.example', tag: '가상 인물', sub: '담화 나오는 날. 마감 밤 11시',
    body: '도쿄,\n\n오늘 저녁 전후 70년 담화가 나온다. 전문이 뜨면 바로 읽고\n무라야마 담화와 견줘라. 마감은 밤 11시.\n\n데스크',
    card: [['오늘 할 일', '전문이 뜨면 읽고 예전 담화와 견주기', '자료실 열기', () => openArchive('담화')]] },
  tak0814: { from: '다카세 과장', ini: '다', time: '10:31', date: '2015년 8월 14일 (금) 오전 10:31', addr: 'takase.k@post.example', tag: '가상 인물', sub: '오늘은 어렵고, 발표 끝나고 잠깐이면',
    body: '기자님,\n\n오늘은 하루 종일 회의예요. 발표 끝나고 9시쯤 5분 정도 통화는 될 것 같아요.\n\n‘사죄’라는 말은 들어갑니다. 다만 새로 하는 사죄가 아니라,\n역대 내각의 입장을 잇는다는 식이에요.\n\n이름은 쓰지 않는 걸로요.\n\n다카세',
    card: [['21:00 다카세 과장과 통화 5분', '오늘 일정에 넣었어요', '일정 보기', () => show('calendar')],
      ['‘사죄’는 들어가되, 역대 내각 입장을 잇는 식', '들은 말 · 미확인 · 최초 출처 다카세(가상)', '사건 보드에 붙이기', () => { hear('h1', 'tak'); S.selItem = 'h1'; show('board'); }]],
    replies: [['공감 · 고마워요, 9시에 전화할게요', '다카세: “네, 9시에요.”', 3], ['떠보기 · 예전 담화 문구를 그대로 가져오나요?', '다카세: “그건 저녁에 보시죠.”', 0], ['압박 · 한 문장만 더 확인해 주세요', '다카세: “…오늘은 여기까지 하죠.”', -5]] },
  room0814: { from: '기자실', ini: '기', time: '11:05', date: '2015년 8월 14일 (금) 오전 11:05', addr: 'kishaclub-board@press.example', tag: '', sub: '‘사죄’가 직접 들어가느냐를 두고 말이 갈린다',
    body: '기자실에선 ‘사죄’라는 말이 직접 들어간다는 쪽과 빠진다는 쪽으로 말이 갈린다.\n누가 처음 한 말인지는 아무도 모른다.',
    card: [['‘사죄’가 담화에서 빠진다는 말', '소문 · 최초 출처 모름', '사건 보드에 붙이기', () => { S.rumor = Math.max(S.rumor, 1); S.selItem = 'r1'; show('board'); }]] },
  w1805: { from: '통신 속보', ini: '속', time: '18:05', date: '2015년 8월 14일 (금) 오후 6:05', addr: 'flash@wire.example', tag: '', sub: '아베 총리, 전후 70년 담화 발표… 전문 공개',
    body: '아베 총리가 각의 결정을 거친 전후 70년 담화를 발표했다. 총리관저가 담화 전문을 공개했다.\n전문은 자료실에 들어왔다.',
    card: [['전후 70년 담화 전문', '자료실에 들어왔어요', '자료실에서 읽기', () => openArchive('담화')],
      ['18:00 총리 회견 · 실제 영상', '총리관저가 올린 영상을 지국 TV로 봐요', 'TV로 보기', () => openTV()]] },
};
function mail(id, notify) {
  S.inbox.unshift(Object.assign({ id, read: false, replied: false }, MAILS[id])); S.mailSel = 0;
  if (notify) { const n = byId('19:386'); fill(n, ['새 메일 · ' + MAILS[id].time, MAILS[id].from, MAILS[id].sub]); vis(n, true); clearTimeout(mail.t); mail.t = setTimeout(() => vis(n, false), 4500); }
  refreshBars();
}
vis(byId('19:386'), false);
hit(byId('19:386'), () => { vis(byId('19:386'), false); S.mailSel = 0; show('inbox'); });
const inbox = scr('inbox');
ON.inbox = () => {
  const rows = NN(inbox, '메일 목록 줄'); const div = N(inbox, '날짜 나눔'); vis(div, false);
  const list = S.inbox;
  rebuild(rows, list, (row, m, i) => {
    fill(row, [m.ini, m.from, m.time, m.sub, m.body.replace(/\n+/g, ' ').slice(0, 34) + '…']);
    vis(N(row, '안 읽음 점'), !m.read);
    if (!N(row, '안 읽음 점') && !m.read) { const d = document.createElement('div'); d.dataset.n = '안 읽음 점'; d.style.cssText = 'position:absolute;left:0;top:14px;width:8px;height:8px;border-radius:50%;background:#2c5e86'; N(row, '점 자리').appendChild(d); }
    paint(row, i === S.mailSel ? '#e6edf2' : '#f7f9fa');
    hit(row, () => { S.mailSel = i; ON.inbox(); });
  });
  setText(byId('19:228'), '받은편지함 ' + list.length);
  const SCHED = { d0: [['15:10', '단신 · 간담회 보고서'], ['23:00', '마감 · 서울 본사']], d1: [['낮', '오늘의 취재 한 칸'], ['밤', '오늘의 취재 한 칸']],
    d2: [['10:00', '지국 회의 · 서울과 화상'], ['저녁', '담화 발표 회견 · 총리관저'], ['21:00', '다카세 과장(가상)과 통화 5분'], ['23:00', '마감 · 서울 본사']] }[S.day] || [];
  ['일정 10:00', '일정 저녁', '일정 21:00', '일정 23:00'].forEach((n, i) => { const r = N(inbox, n); vis(r, !!SCHED[i]); if (SCHED[i]) fill(r, SCHED[i]); });
  kv(inbox, '신뢰', String(S.tak.trust)); kv(inbox, '약속', '이름은 쓰지 않는다 · ' + (S.named ? '어김' : '지키는 중'));
  const m = list[S.mailSel]; if (!m) return; m.read = true; refreshBars();
  setText(byId('19:344'), (S.mailSel + 1) + ' / ' + list.length);
  setText(byId('19:345'), m.sub); setText(byId('19:348'), m.ini); setText(byId('19:351'), m.from); setText(byId('19:352'), m.addr);
  setText(byId('19:353'), m.tag); setText(byId('19:354'), '받는 사람: 나  ·  ' + m.date); setText(byId('19:356'), m.body);
  const card = byId('19:357'), r1 = byId('19:360'), r2 = byId('19:369');
  vis(card, m.card.length > 0); vis(r2, m.card.length > 1);
  [r1, r2].forEach((r, i) => { const c = m.card[i]; if (!c) return; fill(r, [c[0], c[1], c[2]]); hit(tx(r)[2], c[3]); });
  const rep = byId('19:377'); vis(rep, !!m.replies);
  if (m.replies) {
    [byId('19:380'), byId('19:382'), byId('19:384')].forEach((b, i) => {
      setText(tx(b)[0], m.replies[i][0]); b.classList.toggle('off', m.replied);
      hit(b, () => { if (m.replied) return; m.replied = true; S.tak.trust = clamp(S.tak.trust + m.replies[i][2], 0, 100); toast(m.replies[i][1]); ON.inbox(); });
    });
  }
};
for (const [id, msg] of [['19:325', '답장은 빠른 답장으로 해요'], ['19:330', '전달은 준비 중이에요'], ['19:335', '중요 표시를 했어요'], ['19:339', '넘겼어요']]) hit(byId(id), () => toast(msg));

/* ---------- 하루 진행 ---------- */
function startEp1() {
  Object.assign(S, { day: 'd0', clock: '15:10', stamina: 78, desk: 60, rep: 40, rival: 20, tak: { rank: 1, trust: 45 }, sae: { rank: 1, trust: 51 }, named: false,
    docs: new Set(), heard: {}, interp: new Set(), rumor: 0, short: null, plan: { noon: null, night: null }, planDone: false, inbox: [], mailSel: 0, searches: [], selItem: null,
    art: { head: 1, ev: new Set(), tone: 1, termA: 0, termB: 1, anon: true }, result: null, pitch: null, d2step: 0 });
  preview = false;
  mail('w0806'); mail('desk0806');
  show('inbox'); toast('2015년 8월 6일. 담화를 여드레 앞둔 도쿄 지국');
}
function hear(id, src) { (S.heard[id] = S.heard[id] || new Set()).add(src); }
function goDay(d) {
  S.day = d;
  if (d === 'd1') { S.clock = '09:00'; mail('desk0813'); show('day'); toast('8월 13일. 담화 전날이에요'); }
  if (d === 'd2') { S.clock = '10:31'; S.d2step = 0; mail('w0814'); mail('desk0814'); mail('tak0814'); show('inbox'); setTimeout(() => { if (S.day === 'd2' && S.d2step === 0) { mail('room0814', true); if (cur === 'inbox') ON.inbox(); } }, 3500); toast('8월 14일. 담화가 나오는 날, 마감은 밤 11시'); }
  if (d === 'd3') { S.clock = '07:10'; show('papers'); toast('9월 19일 아침. 새벽에 안보법제가 참의원을 통과했어요'); }
  if (d === 'd4') { S.clock = '23:50'; show('epend'); }
}
function next() {
  if (preview) { if (cur === 'ledger') { if (!S.pv.ok) { toast('맞지 않는 줄을 고르고 ‘대조 끝’을 누르세요'); return; } show('friday'); return; } endPreview(); return; }
  if (cur === 'final') { show('title'); return; }
  if (cur === 'epend') { toast('에피소드 2는 준비 중이에요. 엔딩 장면을 미리 볼게요'); show('ending1'); return; }
  if (S.day === 'd0') { if (!S.short) { S.short = { skip: true }; S.rival += 5; toast('짧은 기사를 넘겼어요. 경쟁사가 썼어요'); } goDay('d1'); return; }
  if (S.day === 'd1') { if (!S.planDone) { toast('오늘의 취재에서 하루를 실행하세요'); show('day'); return; } goDay('d2'); return; }
  if (S.day === 'd2') {
    if (S.d2step === 0) { S.d2step = 1; S.clock = '18:05'; S.rival += 15; mail('w1805', true); show('inbox'); openTV(); toast('18:00 총리 회견. 지국 TV를 켰어요'); return; }
    if (S.d2step === 1) { S.d2step = 2; S.clock = '21:02'; callD2(); return; }
    if (S.d2step === 2) { S.d2step = 3; S.clock = '22:10'; show('write'); toast('마감까지 50분이에요'); return; }
    if (S.d2step === 3) { show('write'); toast('기사를 다 쓰면 ‘송고하기’를 누르세요'); return; }
    goDay('d3'); return;
  }
  if (S.day === 'd3') { if (!S.pitch) { toast('발제를 골라 보내세요'); return; } goDay('d4'); return; }
}

/* ---------- 장면 전환 카드 ---------- */
function transition(when, title, place, done) {
  const sc = scr('transition');
  setText(byId('51:394'), when); setText(byId('51:395'), title); setText(byId('51:396'), place);
  for (const id of ['51:394', '51:395', '51:396']) { const e = byId(id); e.style.left = '0'; e.style.width = '1920px'; e.style.textAlign = 'center'; }
  const bar = byId('51:398'); bar.style.width = '0px'; bar.style.transition = 'none';
  show('transition');
  requestAnimationFrame(() => { bar.style.transition = 'width 1.8s linear'; bar.style.width = '420px'; });
  setTimeout(done, 2000);
  sc.onclick = null;
}

/* ---------- 오늘의 취재 (하루 두 칸) ---------- */
const day = scr('day');
const NOON = ['arch', 'fccj', 'emb', 'lunch'], NIGHT = ['dinner', 'call', 'youchi', 'rest'];
function dayRows(root) { return { noon: NN(N(root, '낮'), '선택 줄'), night: NN(N(root, '밤'), '선택 줄') }; }
const dots = n => '●'.repeat(n) + '○'.repeat(3 - n);
ON.day = () => {
  const r = dayRows(day);
  fill(N(day, '날'), ['8월 13일 목요일', '내일 저녁 전후 70년 담화 발표 · 오늘은 두 칸']);
  const pick = () => {
    r.noon.forEach((row, i) => setRadio(row, S.plan.noon === NOON[i]));
    r.night.forEach((row, i) => {
      setRadio(row, S.plan.night === NIGHT[i]);
      const locked = NIGHT[i] === 'youchi' || (NIGHT[i] === 'call' && S.plan.noon !== 'lunch' && S.tak.rank < 2);
      row.classList.toggle('off', locked || S.planDone);
    });
    r.noon.forEach(row => row.classList.toggle('off', S.planDone));
    setText(tx(N(day, '칸 낮'))[1], S.plan.noon ? '고른 것 · ' + tx(r.noon[NOON.indexOf(S.plan.noon)])[0].textContent : '아직 안 고름');
    setText(tx(N(day, '칸 밤'))[1], S.plan.night ? '고른 것 · ' + tx(r.night[NIGHT.indexOf(S.plan.night)])[0].textContent : '아직 안 고름');
    const go = N(day, '하루 실행'); go.classList.toggle('off', !(S.plan.noon && S.plan.night) || S.planDone);
    setText(tx(N(day, '실행'))[1], S.planDone ? '오늘 일정을 마쳤어요 · 계속을 누르면 8월 14일' : '확률 없음 · 고른 만큼 쌓임');
  };
  r.noon.forEach((row, i) => hit(row, () => { if (S.planDone) return; S.plan.noon = NOON[i]; if (S.plan.night === 'call' && NOON[i] !== 'lunch') S.plan.night = null; pick(); }));
  r.night.forEach((row, i) => hit(row, () => { if (S.planDone || row.classList.contains('off')) return; S.plan.night = NIGHT[i]; pick(); }));
  hit(N(day, '하루 실행'), runDay);
  pick(); dayPanel(day);
};
function dayPanel(root) {
  kv(root, '체력', S.planDone ? '78 → ' + S.stamina : String(S.stamina));
  kv(root, '확보한 원문', [...S.docs].filter(k => DOCS[k].g.startsWith('원문')).length + '건');
  kv(root, '들은 말', S.heard.h1 ? '1건 · ' + (S.heard.h1.size >= 2 ? '최초 출처 두 곳' : '미확인') : '0건');
  kv(root, '다카세 과장(가상)', dots(S.tak.rank)); kv(root, '사에키 기자(가상)', dots(S.sae.rank));
}
function runDay() {
  if (!(S.plan.noon && S.plan.night) || S.planDone) return;
  const q = [];
  const n = S.plan.noon, m = S.plan.night;
  if (n === 'arch') { S.stamina -= 10; S.docs.add('mur'); S.docs.add('koi'); }
  if (n === 'fccj') { S.stamina -= 10; S.interp.add('i1'); }
  if (n === 'emb') { S.stamina -= 5; S.interp.add('i2'); }
  if (n === 'lunch') { S.stamina -= 10; q.push(done => (S.clock = '12:30') && transition('2015 · 8 · 13   12:30', '다카세 과장을 만나러 간다', '긴자의 찻집 · 가상 인물', () => startCall(MEET, done))); }
  if (m === 'dinner') { S.stamina -= 10; q.push(done => (S.clock = '19:30') && transition('2015 · 8 · 13   19:30', '사에키 기자와 저녁', '신바시의 이자카야 · 가상 인물', () => { S.sae.rank = 2; S.sae.trust += 5; hear('h1', 'sae'); toast('사에키: “관저 쪽 간담에서도 ‘역대 내각 입장 계승’이라는 말이 나왔어.”'); done(); })); }
  if (m === 'call') { S.stamina -= 5; q.push(done => { S.tak.trust += 2; toast('다카세: “내일 오전에 메일 드릴게요. 이름은 빼 주시고요.”'); done(); }); }
  if (m === 'rest') S.stamina = Math.min(100, S.stamina + 20);
  const run = () => { const f = q.shift(); if (f) f(run); else { S.planDone = true; S.clock = '22:30'; show('day'); setTimeout(() => overlay('event', true), 400); } };
  run();
}

/* ---------- 돌발 상황 ---------- */
const ev = scr('event');
ON.event = () => {
  const rows = NN(ev, '선택 줄'); let sel = 1;
  fill(N(ev, '일'), ['기자실에 도는 말', '“담화에 ‘사죄’가 빠진다더라.” 일본 기자들 사이에 말이 돈다. 누가 처음 한 말인지는 아무도 모른다.']);
  setText(tx(rows[1])[1], S.sae.rank >= 2 ? '사에키 기자에게 메시지로 묻는다 · 최초 출처를 따라간다' : '아는 기자에게 메시지로 묻는다 · 최초 출처를 따라간다');
  radioGroup(rows, sel, i => { sel = i; });
  hit(N(ev, '정하기'), () => {
    if (sel === 0) { S.rumor = Math.max(S.rumor, 1); toast('소문으로 사건 보드에 붙였어요. 근거로는 못 써요'); }
    if (sel === 1) { S.rumor = 2; toast('“누가 처음 한 말인지는 나도 몰라.” 최초 출처를 모르는 말이에요'); }
    if (sel === 2) toast('흘려들었어요');
    overlay('event', false); ON.day(); refreshBars();
  });
};

/* ---------- 지국 TV: 그날의 실제 영상 (기획서 6장) ----------
   총리관저가 YouTube 에 올린 영상을 퍼가기 플레이어로 튼다. 내려받거나 플레이어 위를 덮지 않는다.
   관저 저작권 정책은 관저 SNS 영상에 공공데이터 이용규약(PDL1.0)을 적용한다.
   자막 일본어는 외무성 『외교청서 2016』에 실린 담화 전문 그대로, 우리말은 팀 번역(검수 전).
   대목의 시작·끝 초는 이 영상의 YouTube 자막 목록에서 찾았다. 창 모양은 돌발 상황 카드(Figma 03l)를 복제한다. */
const TV = {
  vid: 'Ys840kc79h4', page: 'https://www.youtube.com/watch?v=Ys840kc79h4',
  head: '지국 TV  ·  8월 14일 오후 6시  ·  총리관저 기자회견',
  src: '실제 영상  ·  총리관저 YouTube 「内閣総理大臣談話－平成27年8月14日」',
  note: '자막: 일본어는 담화 전문(외무성 『외교청서 2016』), 우리말은 팀 번역(검수 전)  ·  기자와 취재원은 가상, 이 영상은 실제',
  clips: [
    { name: '사죄 대목', len: '1:16', from: 721, to: 797, lines: [
      [721, '我が国は、先の大戦における行いについて、繰り返し、痛切な反省と心からのお詫びの気持ちを表明してきました。', '우리나라는 지난 대전에서의 행위에 대해 거듭 통절한 반성과 진심 어린 사죄의 마음을 표명해 왔습니다.'],
      [741, 'その思いを実際の行動で示すため、インドネシア、フィリピンはじめ東南アジアの国々、台湾、韓国、中国など、隣人であるアジアの人々が歩んできた苦難の歴史を胸に刻み、戦後一貫して、その平和と繁栄のために力を尽くしてきました。', '그 마음을 실제 행동으로 보이기 위해, 인도네시아와 필리핀을 비롯한 동남아시아 나라들, 대만, 한국, 중국 등 이웃인 아시아 사람들이 걸어온 고난의 역사를 가슴에 새기고, 전후 한결같이 그 평화와 번영을 위해 힘을 다해 왔습니다.'],
      [782, 'こうした歴代内閣の立場は、今後も、揺るぎないものであります。', '이러한 역대 내각의 입장은 앞으로도 흔들림이 없을 것입니다.']] },
    { name: '다음 세대 대목', len: '0:41', from: 960, to: 1001, lines: [
      [960, '日本では、戦後生まれの世代が、今や、人口の八割を超えています。', '일본에서는 전후에 태어난 세대가 이제 인구의 80%를 넘었습니다.'],
      [969, 'あの戦争には何ら関わりのない、私たちの子や孫、そしてその先の世代の子どもたちに、謝罪を続ける宿命を背負わせてはなりません。', '그 전쟁과 아무 관계가 없는 우리의 자녀와 손주, 그리고 그다음 세대의 아이들에게 사죄를 계속해야 하는 숙명을 지워서는 안 됩니다.']] },
  ],
};
const tvEl = (() => {
  const base = scr('event'); if (!base) return null;
  const el = base.cloneNode(true); el.id = 'scr-tv'; el.dataset.key = 'tv'; el.classList.remove('on');
  for (const n of $$('[data-id]', el)) n.removeAttribute('data-id');
  base.parentNode.insertBefore(el, base.nextSibling);
  return el;
})();
const PS = "font-family:'Inter', 'Noto Sans KR', sans-serif;letter-spacing:-0.021em;text-align:left;";
function psDiv(style, s) { const d = document.createElement('div'); d.className = 'n t'; d.dataset.ps = '1'; d.style.cssText = 'position:relative;' + PS + style; setText(d, s); return d; }
let tvPlayer = null, tvTimer = 0, tvClip = 0, tvApi = null, tvBox, tvKo, tvJa, tvLinks = [];
if (tvEl) {
  const W = 1000, card = N(tvEl, '돌발 상황 카드'), head = N(card, '창 머리 (정리안)'), body = N(card, '창 내용');
  card.style.left = (1920 - W) / 2 + 'px'; card.style.width = W + 'px';
  head.style.width = W + 'px'; for (const c of head.children) if (!c.classList.contains('t')) c.style.width = W + 'px';
  const name = N(head, '창 이름'); name.style.width = 'auto'; setText(name, TV.head);
  const act = N(body, '행동');
  for (const c of [...body.children]) if (c !== act) body.removeChild(c);
  body.style.width = W + 'px'; body.style.height = 'auto';
  tvBox = document.createElement('div'); tvBox.className = 'n'; tvBox.style.cssText = 'position:relative;flex:0 0 auto;width:920px;height:518px;background:#0e1318;border-radius:2px;overflow:hidden';
  const srcRow = document.createElement('div'); srcRow.className = 'n'; srcRow.style.cssText = 'position:relative;flex:0 0 auto;align-self:stretch;display:flex;justify-content:space-between;align-items:baseline;padding:12px 0 0 0';
  const full = psDiv('font-weight:400;font-size:13px;line-height:18px;color:#2c5e86', '전체 영상 ↗');
  hit(full, () => window.open(TV.page, '_blank', 'noopener'));
  srcRow.append(psDiv('font-weight:400;font-size:13px;line-height:18px;color:#5e6c77', TV.src), full);
  const sub = document.createElement('div'); sub.className = 'n'; sub.style.cssText = 'position:relative;flex:0 0 auto;align-self:stretch;display:flex;flex-direction:column;gap:6px;padding:16px 0 0 0;min-height:156px';
  tvKo = psDiv('white-space:pre-wrap;font-weight:500;font-size:18px;line-height:28px;color:#1c262e', '');
  tvJa = psDiv('white-space:pre-wrap;font-weight:400;font-size:14px;line-height:22px;color:#5e6c77', '');
  sub.append(tvKo, tvJa);
  const note = psDiv('white-space:pre-wrap;font-weight:400;font-size:13px;line-height:18px;color:#8a97a1;padding:10px 0 0 0', TV.note);
  body.insertBefore(tvBox, act); body.insertBefore(srcRow, act); body.insertBefore(sub, act); body.insertBefore(note, act);
  const btn = N(act, '정하기'); setText(tx(btn)[0], '전문 읽기');
  hit(btn, () => { closeTV(); openArchive('담화'); });
  const link = s => psDiv('flex:0 0 auto;white-space:pre;font-weight:400;font-size:15px;line-height:22px;color:#2c5e86', s);
  tvLinks = TV.clips.map((c, i) => hit(link(c.name + ' ' + c.len), () => tvPlay(i)));
  const off = hit(link('TV 끄기'), () => { closeTV(); toast('전문이 자료실에 들어왔어요'); });
  act.append(...tvLinks, off);
  // 다른 화면으로 넘어가 TV 창이 닫히면 소리도 끈다
  new MutationObserver(() => { if (!tvEl.classList.contains('on')) tvStop(); }).observe(tvEl, { attributes: true, attributeFilter: ['class'] });
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && tvEl.classList.contains('on')) closeTV(); });
}
function tvLayout() { const card = N(tvEl, '돌발 상황 카드'), body = N(card, '창 내용'); const h = 40 + body.offsetHeight; card.style.height = h + 'px'; card.style.top = Math.max(16, (1080 - h) / 2) + 'px'; }
function subtitle(l) { setText(tvKo, l ? l[2] : ''); setText(tvJa, l ? l[1] : ''); }
function ytApi() {
  if (tvApi) return tvApi;
  tvApi = new Promise((res, rej) => {
    if (window.YT && window.YT.Player) { res(window.YT); return; }
    const prev = window.onYouTubeIframeAPIReady;
    window.onYouTubeIframeAPIReady = () => { if (prev) prev(); res(window.YT); };
    const s = document.createElement('script'); s.src = 'https://www.youtube.com/iframe_api'; s.onerror = () => rej(new Error('api'));
    document.head.appendChild(s); setTimeout(() => rej(new Error('timeout')), 6000);
  });
  tvApi.catch(() => { tvApi = null; });
  return tvApi;
}
function tvPlay(i) {
  const c = TV.clips[tvClip = i];
  tvLinks.forEach((l, j) => { l.style.fontWeight = j === i ? 500 : 400; });
  subtitle(c.lines[0]);
  if (tvPlayer && tvPlayer.loadVideoById) { tvPlayer.loadVideoById({ videoId: TV.vid, startSeconds: c.from, endSeconds: c.to }); return; }
  tvBox.innerHTML = '<div></div>';
  ytApi().then(YT => {
    if (!tvEl.classList.contains('on')) return;
    tvPlayer = new YT.Player(tvBox.firstChild, { host: 'https://www.youtube-nocookie.com', videoId: TV.vid, width: 920, height: 518,
      playerVars: { start: c.from, end: c.to, autoplay: 1, rel: 0, playsinline: 1, iv_load_policy: 3 },
      events: { onReady: e => e.target.playVideo() } });
    clearInterval(tvTimer);
    tvTimer = setInterval(() => {
      if (!tvPlayer || !tvPlayer.getCurrentTime) return;
      const t = tvPlayer.getCurrentTime(), ls = TV.clips[tvClip].lines; let k = 0;
      ls.forEach((l, j) => { if (t >= l[0] - 0.3) k = j; }); subtitle(ls[k]);
    }, 250);
  }).catch(() => {
    // 플레이어 스크립트를 못 받으면 일반 퍼가기 주소로 튼다(자막은 첫 줄에 머문다)
    tvBox.innerHTML = '<iframe width="920" height="518" style="border:0;display:block" src="https://www.youtube-nocookie.com/embed/' + TV.vid + '?start=' + c.from + '&end=' + c.to + '&autoplay=1&rel=0&playsinline=1" title="' + esc(TV.src) + '" allow="autoplay; encrypted-media; picture-in-picture" allowfullscreen></iframe>';
  });
}
function tvStop() {
  clearInterval(tvTimer);
  if (tvPlayer) { try { tvPlayer.destroy(); } catch (e) { /* 이미 닫힘 */ } tvPlayer = null; }
  if (tvBox) tvBox.innerHTML = '';
}
function openTV() { if (!tvEl) { toast('TV 화면을 열 수 없어요'); return; } overlay('tv', true); tvLayout(); tvPlay(0); }
function closeTV() { overlay('tv', false); }

/* ---------- 통화와 만남 ---------- */
const call = scr('call');
const MEET = { title: '만남', who: '다카세 과장', sub: '가상 인물 · 외무성 아시아대양주국 과장', when: '12:30 · 긴자의 찻집',
  lines: [['다카세', '“담화 이야기 하러 오신 거죠. 다들 같은 걸 물어요.”'], ['나', '“바쁘실 때 시간 내 주셔서 고마워요.”'], ['다카세', '“제가 문안을 쓰는 사람은 아니라서요.”']],
  qs: [['요즘 잠은 좀 주무세요? 담화 준비로 바쁘시죠.', '공감', '“…솔직히 못 자요. 역대 내각의 입장을 잇는다, 그게 기본이라는 것만 알아 두세요.”', 4, 'h1'],
    ['예전 담화 문구를 그대로 가져옵니까?', '떠보기', '“그대로는 아니에요. 다만 역대 내각의 입장을 잇는 식은 될 거예요.”', 1, 'h1'],
    ['한 문장만 확인해 주세요. ‘사죄’가 들어갑니까?', '압박 · 상대가 자리를 뜰 수 있다', '“그건 말할 수 없어요. 오늘은 이만 일어나죠.”', -6, null]],
  after: () => { S.tak.rank = Math.max(S.tak.rank, 2); } };
const D2CALL = { title: '통화', who: '다카세 과장', sub: '가상 인물 · 외무성 아시아대양주국 과장', when: '21:02 · 남은 시간 4분',
  lines: [['다카세', '“발표 보셨죠. 아침에 말씀드린 대로예요.”'], ['나', '“‘사죄’는 표명해 왔다고만 돼 있더군요.”'], ['다카세', '“역대 내각의 입장을 잇는다, 거기까지가 문안입니다.”']],
  qs: [['늦은 시간에 고마워요. 문안은 언제 굳었나요?', '공감', '“문안은 마지막 날까지 고쳤어요. 어느 대목인지는 말 못 해요.”', 2, 'h2'],
    ['총리가 직접 고친 대목이 있습니까?', '떠보기', '“그건 말할 수 없어요. 발표된 문장이 전부예요.”', 0, null],
    ['한 문장만 더 확인해 주세요. ‘사죄’의 주어가 누구입니까?', '압박 · 상대가 끊을 수 있다', '“그건 기자님이 원문을 읽고 판단하실 일이죠. 이만 끊을게요.”', -6, null]],
  after: () => { show('inbox'); toast('통화를 마쳤어요. 계속을 누르면 22:10, 기사 작성'); } };
function callD2() { startCall(D2CALL, () => {}); }
function startCall(cfg, done) {
  setText(N(call, '창 이름') || tx(call)[0], cfg.title);
  fill(N(call, '상대'), [cfg.who, cfg.sub, cfg.when]);
  const lineRows = $$('[data-n^="말 "]', call);
  const qRows = NN(call, '선택 줄');
  let sel = 0, asked = false;
  const renderLines = ls => rebuild($$('[data-n^="말 "]', call), ls, (row, l) => { fill(row, [l[0], l[1]]); tx(row)[0].style.color = l[0] === '나' ? '#2c5e86' : '#3e4c57'; });
  renderLines(cfg.lines);
  qRows.forEach((r, i) => { fill(r, [cfg.qs[i][0], cfg.qs[i][1]]); r.classList.remove('off'); });
  radioGroup(qRows, 0, i => { sel = i; });
  const ask = N(call, '묻기'); ask.classList.remove('off');
  const end = T(N(call, '행동'), '끊기') || tx(N(call, '행동'))[1];
  setText(end, cfg.title === '만남' ? '자리에서 일어나기' : '끊기');
  const panel = () => {
    kv(call, '들은 말', S.heard.h1 ? (S.heard.h2 ? '2건' : '1건') + ' · ' + (S.heard.h1.size >= 2 || S.docs.has('d70') ? '확인됨' : '미확인') : '0건');
    kv(call, '신뢰', String(S.tak.trust)); kv(call, '약속', '이름은 쓰지 않는다 · ' + (S.named ? '어김' : '지키는 중'));
    const card = $$('[data-n="들은 말"]', call).pop();
    vis(card, !!S.heard.h1); vis(N(call, '제목 사건 보드에 붙은 말'), !!S.heard.h1);
    fill(card, [S.heard.h2 ? '“문안은 마지막 날까지 고쳤어요. 어느 대목인지는 말 못 해요.”' : '“역대 내각의 입장을 잇는다, 거기까지가 문안입니다.”', '다카세 과장(가상) · 최초 출처 본인 · ' + (S.heard.h2 ? '원문으로 확인할 수 없는 말' : '원문과 맞춰 보면 확인됨')]);
  };
  panel();
  hit(ask, () => {
    if (asked) return; asked = true; const q = cfg.qs[sel];
    S.tak.trust = clamp(S.tak.trust + q[3], 0, 100); if (q[4]) hear(q[4], 'tak');
    renderLines(cfg.lines.concat([['나', '“' + q[0] + '”'], ['다카세', q[2]]]).slice(-4));
    qRows.forEach(r => r.classList.add('off')); ask.classList.add('off'); panel(); refreshBars();
    toast(q[3] < 0 ? '다카세가 불편해했어요 · 신뢰 ' + q[3] : q[4] ? '들은 말이 사건 보드에 붙었어요' : '더 들은 말은 없어요');
  });
  hit(end, () => { cfg.after(); done(); });
  show('call');
}

/* ---------- 짧은 기사 (8월 6일) ---------- */
const sh = scr('short');
const SHEADS = [['자문 간담회 “만주사변 뒤 침략 확대”… 사죄 권고는 없어', '보고서에 있는 것과 없는 것을 그대로'], ['아베 담화 밑그림 나왔다… ‘침략’ 명기', '한 대목을 앞세움'], ['“아베 담화, 사죄 빠질 듯”', '추정을 제목으로 · 뒷받침할 근거 없음']];
ON.short = () => {
  const hs = NN(sh, '선택 줄'), es = NN(sh, '확인 줄');
  let head = S.short && S.short.head !== undefined ? S.short.head : 0; const ev2 = new Set([1]);
  const repRead = S.docs.has('rep');
  fill(es[0], ['21세기 구상 간담회 보고서 (8.6)', repRead ? '정리 B · 자료실에서 읽음' : '정리 B · 자료실에서 아직 안 읽음 · 읽으면 쓸 수 있다']);
  es[0].classList.toggle('off', !repRead);
  if (repRead) ev2.add(0);
  const preview_ = () => {
    fill(N(sh, '지면'), ['국제 · 단신', SHEADS[head][0], '도쿄=본지 특파원', head === 2 ? '아베 신조 일본 총리의 자문 기구가 6일 보고서를 냈다. 담화에 사죄가 빠질 것이라는 관측이 나온다.' : '아베 신조 일본 총리의 자문 기구인 21세기 구상 간담회가 6일 보고서를 냈다. 보고서는 만주사변 이후 일본이 대륙 침략을 확대했다고 적었다.']);
    es.forEach((r, i) => setCheck(r, ev2.has(i)));
  };
  hs.forEach((r, i) => fill(r, SHEADS[i]));
  radioGroup(hs, head, i => { head = i; preview_(); });
  es.forEach((r, i) => hit(r, () => { if (i === 2 || r.classList.contains('off') || S.short) return; ev2.has(i) ? ev2.delete(i) : ev2.add(i); preview_(); }));
  es[2].classList.add('off');
  preview_();
  const sent = S.short && !S.short.skip;
  kv(sh, '서울 본사 데스크 · 가상', sent ? S.short.reply : '송고하면 답이 와요');
  kv(sh, '데스크 신뢰', sent ? '60 → ' + S.desk : String(S.desk));
  kv(sh, '경쟁사 · 가상', sent ? '같은 날 단신으로 씀' : '오늘 안에 쓴다');
  const btn = N(sh, '송고하기'); btn.classList.toggle('off', !!S.short);
  hit(btn, () => {
    if (S.short) return; if (!ev2.size) { toast('근거를 하나 이상 고르세요'); return; }
    const reply = head === 2 ? '“추정을 제목으로 쓰지 마라. 고쳐서 받는다.”' : head === 1 ? '“‘침략’ 명기, 제목 좋다. 단신으로 받는다.”' : '“단신으로 받는다.”';
    S.desk += head === 2 ? -3 : 1; S.short = { head, reply }; ON.short(); refreshBars();
    toast('송고했어요. 계속을 누르면 8월 13일로');
  });
  hit(T(N(sh, '행동'), '넘긴다'), () => { if (S.short) return; next(); });
};

/* ---------- 자료실 ---------- */
const arc = scr('archive');
let arcQ = '', arcOpen = null;
(function () {
  const box = N(arc, '찾을 말'); const t = tx(box)[0];
  const inp = document.createElement('input'); inp.id = 'arc-q'; inp.type = 'search'; inp.placeholder = '찾을 말 (예: 사죄, 무라야마, 간담회, お詫び)';
  inp.setAttribute('aria-label', '찾을 말'); inp.autocomplete = 'off';
  inp.style.cssText = 'border:0;outline:0;background:transparent;width:100%;padding:0;margin:0;font:400 16px/24px Inter,"Noto Sans KR",sans-serif;letter-spacing:-0.021em;color:#1c262e';
  t.replaceWith(inp);
  inp.onkeydown = e => { if (e.key === 'Enter') search(inp.value); };
  hit(N(arc, '찾기 버튼'), () => search(inp.value));
})();
function openArchive(q) { show('archive'); if (q) { $('#arc-q').value = q; search(q); } }
function search(q) { q = (q || '').trim(); if (q.length < 2) { toast('두 글자 이상 넣어 주세요'); return; } arcQ = q; S.searches = [q].concat(S.searches.filter(x => x !== q)).slice(0, 3); ON.archive(); }
function hits(q) { const k = q.toLowerCase(); return Object.keys(DOCS).filter(id => docOpen(id) && (DOCS[id].ti + DOCS[id].ko + DOCS[id].kw + DOCS[id].org).toLowerCase().includes(k)).concat(dbHits(k)); }
const hitName = id => DOCS[id] ? DOCS[id].ko.split(' (')[0] : cut(dbOf(id).t, 18);
const LEARN = {
  mur: ['총리 자신의 말로 한 사죄', '무라야마 담화는 총리 자신이 주어인 문장으로 사죄를 표명했다. 이번 담화와 견줄 기준이 된다.', '원문 A · 비교용'],
  koi: ['10년 뒤에도 같은 표현', '고이즈미 담화는 무라야마 담화의 반성과 사죄 표현을 거의 그대로 이어받았다.', '원문 A · 비교용'],
  kono: ['위안부 문제의 기준 문서', '고노 담화는 관방장관 담화다. 각의 결정을 거친 총리 담화와는 무게가 다르다.', '원문 A'],
  rep: ['담화의 밑그림', '자문 기구의 보고서는 정부 입장이 아니다. 담화가 이 표현을 따를지는 발표를 봐야 안다.', '정리 B'],
  d70: ['같은 낱말, 다른 문장', '‘사죄’는 들어갔지만 “표명해 왔습니다”처럼 역대 내각이 주어인 문장 안에 있다. 무라야마 담화와 문장을 견줘 보라.', '원문 A · 확인됨'],
};
ON.archive = () => {
  const res = arcQ ? hits(arcQ) : [];
  const shown = res.slice(0, 5);
  const left = S.day === 'd2' ? Math.max(0, 23 * 60 - mins(S.clock)) : null;
  let hint = '';
  if (arcQ && !res.length) hint = /사과/.test(arcQ) ? ' · 원문은 ‘お詫び(오와비)’. 한국 신문은 ‘사죄’로 옮겨요' : /아베|70/.test(arcQ) ? ' · 아직 나오지 않은 자료예요' : '';
  fill(N(arc, '상태'), [arcQ ? '‘' + arcQ + '’ · 찾은 자료 ' + res.length + '건' + (res.length > 5 ? ' (5건까지)' : '') + hint : '찾을 말을 넣어 보세요', left === null ? '' : '마감까지 ' + Math.floor(left / 60) + '시간 ' + String(left % 60).padStart(2, '0') + '분']);
  const rows = $$('[data-n^="자료 "]', arc);
  const made = rebuild(rows, shown.length ? shown : [null], (row, id) => {
    vis(row, !!id); if (!id) return;
    const d = DOCS[id], x = !d && dbOf(id), read = d ? S.docs.has(id) : dbRead().has(id);
    fill(row, d ? [d.g, d.ti, d.org + ' · ' + d.d + (read ? ' · 읽음' : ''), read ? '다시 보기' : (S.day === 'd2' ? '읽기 20분' : '읽기')]
      : [GL[x.g] || x.g, cut(x.t, 44), cut(x.o, 26) + ' · ' + ymd(x.d) + (read ? ' · 읽음' : ''), read ? '다시 보기' : (S.day === 'd2' ? '읽기 20분' : '읽기')]);
    paint(row, arcOpen === id ? '#e6edf2' : null);
    hit(row, () => {
      const seen = d ? S.docs : dbRead();
      if (!seen.has(id)) { seen.add(id); if (S.day === 'd2') addMin(20); }
      arcOpen = id; ON.archive(); refreshBars();
    });
  });
  const pr = $$('[data-n^="찾은 말 "]', arc);
  vis(N(arc, '제목 앞서 찾은 말'), S.searches.length > 1);
  rebuild(pr, S.searches.slice(1).length ? S.searches.slice(1) : [null], (row, q) => { vis(row, !!q); if (!q) return; const h = hits(q); fill(row, ['‘' + q + '’', h.length ? cut(h.map(hitName).join(', '), 60) : '찾은 자료 없음', h.length + '건']); hit(row, () => { $('#arc-q').value = q; search(q); }); });
  const d = arcOpen && DOCS[arcOpen], x = arcOpen && !d && dbOf(arcOpen);
  const blk = N(arc, '자료');
  fill(blk, d ? [d.g + ' · ' + d.org + ' · ' + d.d, d.ti, d.ko, d.gist]
    : x ? [(GL[x.g] || x.g) + ' · ' + cut(x.o, 40) + ' · ' + ymd(x.d), x.t, x.e.length ? '관련 사건 · ' + x.e.join(' · ') : (x.k || ''), x.m]
    : ['', '자료를 읽으면 여기에 떠요', '', '']);
  const L = d && LEARN[arcOpen];
  vis(N(arc, '제목 알게 된 것'), !!L); vis(N(arc, '알게 된 것'), !!L); vis(N(arc, '행동'), !!(d || x));
  if (L) fill(N(arc, '알게 된 것'), L);
  const act = N(arc, '행동');
  hit(N(act, '사건 보드에 붙이기'), () => { if (x) { toast('이번 사건 보드에는 담화 관련 원문만 붙어요. 이 자료는 참고로 읽었어요'); return; } show('board'); toast('읽은 원문이 사건 보드에 붙었어요'); });
  hit(T(act, '출처 열기'), () => {
    const s = x || docSrc(arcOpen);
    if (s) srcOpen(s);
    else if (arcOpen === 'd70') window.open('https://japan.kantei.go.jp/97_abe/statement/201508/0814statement.html', '_blank', 'noopener');
    else toast('출처 DB에 아직 원본이 없어요');
  });
};

/* ---------- 사건 보드 ---------- */
const bd = scr('board');
const bdTpl = { title: N(bd, '제목 확인된 것'), item: N(bd, '항목 사실'), empty: N(bd, '빈 칸') };
ON.board = () => {
  const box = N(N(bd, '사건 보드'), '내용') || bdTpl.title.parentNode;
  for (const e of $$('[data-dyn]', box)) e.parentNode.removeChild(e);
  for (const e of [...NN(box, '제목 확인된 것'), ...$$('[data-n^="제목 "]', box), ...$$('[data-n^="항목 "]', box), ...NN(box, '빈 칸')]) if (e.parentNode === box) e.parentNode.removeChild(e);
  fill(N(bd, '사건'), ['전후 70년 담화', S.day === 'd2' ? '아베 내각 · 8월 14일 각의 결정 · 마감 오늘 23:00' : '아베 내각 · 8월 14일 발표 예정', '각의 결정 · 내각 전원이 동의해 정하는 정부의 공식 입장']);
  const items = boardItems();
  if (!S.selItem || !items.some(x => x.id === S.selItem)) S.selItem = items.length ? items[0].id : null;
  const groups = [['확인된 것', items.filter(x => x.ok && !x.interp)], ['아직 확인 안 된 것', items.filter(x => !x.ok && !x.rumor && !x.interp)], ['근거로 못 쓰는 것', items.filter(x => x.rumor)], ['입장과 해석', items.filter(x => x.interp)]];
  for (const [name, list] of groups) {
    if (!list.length && name === '아직 확인 안 된 것') continue;
    const t = bdTpl.title.cloneNode(true); t.dataset.dyn = 1; fill(t, [name, String(list.length)]); box.appendChild(t);
    if (!list.length) { const e = bdTpl.empty.cloneNode(true); e.dataset.dyn = 1; fill(e, [name === '입장과 해석' ? '아직 없음 · 사람을 만나거나 담화가 나오면 들어와요' : '아직 없음']); box.appendChild(e); continue; }
    for (const it of list) {
      const r = bdTpl.item.cloneNode(true); r.dataset.dyn = 1;
      const status = it.rumor ? '근거로 못 씀' : it.interp ? '해석' : it.ok ? '확인됨' : '미확인';
      fill(r, [it.kind, it.text, it.src, (S.art.ev.has(it.id) ? '근거로 씀 · ' : '') + status]);
      const st = tx(r)[3]; st.style.color = it.ok ? '#2c5e86' : '#5e6c77';
      paint(r, it.id === S.selItem ? '#e6edf2' : null);
      hit(r, () => { S.selItem = it.id; ON.board(); });
      box.appendChild(r);
    }
  }
  if (!items.length) { const e = bdTpl.empty.cloneNode(true); e.dataset.dyn = 1; fill(e, ['아직 붙은 것이 없어요 · 메일과 자료실, 사람에게서 모아요']); box.appendChild(e); }
  const it = items.find(x => x.id === S.selItem);
  const right = N(bd, '고른 항목');
  fill(N(right, '이름'), it ? [it.kind, it.text, it.src.split(' · ')[0]] : ['', '항목을 고르세요', '']);
  const rows = ['들은 때', '최초 출처', '확인 기준', '상태'];
  if (it) {
    const vals = it.kind === '들은 말' ? [it.id === 'h1' ? '8월 13–14일' : '8월 14일 21:02', it.src.split(' · ')[0], '원문 A 1건, 또는 다른 최초 출처 2곳', it.ok ? '확인됨 · ' + (S.docs.has('d70') ? '원문과 맞음' : '최초 출처 두 곳') : '미확인']
      : it.rumor ? ['8월 13–14일', '모름', '최초 출처를 모르면 확인되지 않음', '근거로 못 씀']
      : it.interp ? ['8월 13일', it.src.split(' · ')[0], '해석은 확인되지 않음 · 누구의 해석인지 밝혀 씀', '해석']
      : ['자료실', it.src.split(' · ')[1] || it.src, '원문 A는 그것만으로 확인', '확인됨'];
    rows.forEach((n, i) => { const r = N(right, n); vis(r, true); if (r) { const t = tx(r); setText(t[0], it.kind === '사실' && i === 0 ? '읽은 곳' : n); setText(t[1], vals[i]); t[1].style.color = i === 3 && it.ok ? '#2c5e86' : '#1c262e'; } });
  } else rows.forEach(n => vis(N(right, n), false));
  const q = it && (it.id === 'h1' || it.id === 'f1' || it.id === 'f2') && S.docs.has('d70') ? DOCS.d70 : it && it.id === 'f3' ? DOCS.mur : it && it.id === 'f4' ? DOCS.koi : null;
  vis(N(right, '제목 맞춰 본 원문'), !!q); vis(N(right, '원문 카드'), !!q);
  if (q) fill(N(right, '원문 카드'), [q.ko.split(' (')[0] + ' · ' + q.d + ' · ' + q.org.split(' · ')[0], q.q, '우리말 요지: ' + q.gist.split('. ')[0] + '.', '우리말은 예시 번역 · 팀 검수 전']);
  const cmp = it && S.docs.has('mur') && it.id !== 'f3';
  vis(N(right, '제목 견줘 볼 원문'), cmp); vis(N(right, '견줌'), cmp);
  const use = N(right, '기사 근거로 쓰기');
  vis(N(right, '행동'), !!it);
  if (it) {
    setText(tx(use)[0], S.art.ev.has(it.id) ? '기사 근거에서 빼기' : '기사 근거로 쓰기');
    hit(use, () => { if (S.art.ev.has(it.id)) S.art.ev.delete(it.id); else { if (S.art.ev.size >= 4) { toast('근거는 4개까지예요'); return; } S.art.ev.add(it.id); } ON.board(); });
    hit(T(N(right, '행동'), '출처 다시 따지기'), () => toast(it.rumor ? '최초 출처를 모르는 말은 몇 번을 들어도 확인되지 않아요' : it.ok ? '이미 확인된 항목이에요' : it.id === 'h1' ? '담화 전문이 나오면 원문과 맞춰 볼 수 있어요. 다른 최초 출처에게 들어도 돼요' : '원문으로 확인할 수 없는 말이에요'));
  }
};

/* ---------- 취재원 ---------- */
const src = scr('sources');
ON.sources = () => {
  const rows = $$('[data-n^="취재원 "]', src);
  const tak = rows.find(r => r.dataset.n === '취재원 다카세 과장'), sae = rows.find(r => r.dataset.n === '취재원 사에키 기자');
  if (tak) { const t = tx(tak); setText(t[3], String(S.tak.trust)); setText(t[6], '이름은 쓰지 않는다 · ' + (S.named ? '어김' : '지키는 중')); }
  if (sae) setText(tx(sae)[3], String(S.sae.trust));
  kv(src, '신뢰', String(S.tak.trust)); kv(src, '약속', '이름은 쓰지 않는다 · ' + (S.named ? '어김' : '지키는 중'));
  rows.forEach(r => hit(r, () => { if (r !== tak) toast(r === sae ? '사에키 기자 · 관계 ' + dots(S.sae.rank) + ' · 저녁을 함께하면 관계가 오른다' : '아직 깊이 아는 사이가 아니에요. 덜 아는 사람은 능력치가 범위로 보여요'); }));
  hit(N(src, '연락하기'), () => toast(S.day === 'd2' ? '오늘 21시 통화가 잡혀 있어요' : S.day === 'd1' ? '오늘의 취재에서 만날 수 있어요' : '지금은 연락할 일이 없어요'));
  hit(T(N(src, '행동'), '오늘의 취재에 넣기'), () => { if (S.day === 'd1') show('day'); else toast('오늘의 취재는 8월 13일에 열려요'); });
};

/* ---------- 기사 작성 (8월 14일 밤) ---------- */
const wr = scr('write');
function evItems() {
  const order = ['f1', 'f2', 'h1', 'f3', 'r1', 'f4', 'f5', 'i1', 'i2', 'h2'];
  return boardItems().sort((a, b) => order.indexOf(a.id) - order.indexOf(b.id)).slice(0, 5);
}
const SHORT = { f1: '담화 전문: 네 낱말이 모두 들어감', f2: '담화 전문: ‘사죄’는 “표명해 왔습니다” 문장에', f3: '무라야마 담화: 총리 자신의 말로 사죄', f4: '고이즈미 담화: 같은 표현을 이어받음', f5: '간담회 보고서: ‘대륙 침략을 확대’',
  h1: '다카세(가상)의 말: ‘역대 내각 입장을 잇는 식’', h2: '다카세(가상)의 말: ‘마지막 날까지 고쳤다’', i1: '외국 특파원(가상)의 해석: ‘주어’가 쟁점', i2: '대사관 서기관(가상)의 해석', r1: '기자실 소문: ‘사죄’가 빠진다' };
const TONES = ['한국 쪽으로 많이', '한국 쪽으로 조금', '가운데', '일본 쪽으로 조금'];
ON.write = () => {
  const heads = NN(N(wr, '헤드라인'), '선택 줄');
  heads.forEach((r, i) => fill(r, [HEADS[i].t.replace('… ', '…\n'), HEADS[i].tag]));
  radioGroup(heads, S.art.head, i => { S.art.head = i; upd(); });
  const items = evItems();
  const evRows = rebuild(NN(N(wr, '근거'), '확인 줄'), items.length ? items : [null], (row, it) => {
    if (!it) { fill(row, ['아직 근거가 없어요', '사건 보드에 모은 것이 여기에 와요']); row.classList.add('off'); return; }
    fill(row, [SHORT[it.id] || it.text, it.src.split(' · ')[0] + ' · ' + (it.rumor ? '출처 모름 · 근거로 못 씀' : it.interp ? '해석 · 누구의 해석인지 밝힘' : it.ok ? '확인됨' : '미확인 · 0.55배')]);
    hit(row, () => { if (S.art.ev.has(it.id)) S.art.ev.delete(it.id); else { if (S.art.ev.size >= 4) { toast('근거는 4개까지예요'); return; } S.art.ev.add(it.id); } upd(); });
  });
  const bar = N(wr, '막대'), knob = N(bar, '손잡이');
  hit(bar, e => { const r = bar.getBoundingClientRect(); S.art.tone = clamp(Math.floor((e.clientX - r.left) / r.width * 4), 0, 3); upd(); });
  const chips = [['사죄', '사과'], ['위안부 피해자', '담화 표현 그대로']];
  chips.forEach((pair, g) => pair.forEach((name, i) => hit(N(wr, name), () => { if (g === 0) S.art.termA = i; else S.art.termB = i; upd(); })));
  hit(N(wr, '익명 스위치'), () => { S.art.anon = !S.art.anon; upd(); });
  hit(N(wr, '송고하기'), file);
  function upd() {
    heads.forEach((r, i) => setRadio(r, i === S.art.head));
    for (const id of [...S.art.ev]) if (!items.some(x => x.id === id)) S.art.ev.delete(id);
    evRows.forEach((r, i) => items[i] && setCheck(r, S.art.ev.has(items[i].id)));
    fill(N(wr, '제목 근거'), ['근거', S.art.ev.size + '개 고름 · 최대 4개']);
    knob.style.left = (S.art.tone / 3 * (bar.offsetWidth - knob.offsetWidth)) + 'px';
    setText(T(N(wr, '논조'), '한국 쪽') || tx(N(wr, '논조'))[3], TONES[S.art.tone]);
    chips.forEach((pair, g) => pair.forEach((name, i) => { const on = (g === 0 ? S.art.termA : S.art.termB) === i, el = N(wr, name); paint(el, on ? '#2c5e86' : null); tx(el)[0].style.color = on ? '#ffffff' : '#1c262e'; }));
    setText(byId('14:393'), S.docs.has('d70') ? '원문 확인함' : '원문을 아직 안 읽음');
    setText(byId('14:402'), S.docs.has('d70') ? '담화 표현 확인함' : '원문을 아직 안 읽음');
    const sw = N(wr, '익명 스위치'); paint(sw, S.art.anon ? '#2c5e86' : '#b8c4cc'); sw.style.justifyContent = S.art.anon ? 'flex-end' : 'flex-start';
    setText(byId('14:409'), S.art.anon ? '기사에는 ‘한 외무성 관계자’로 · 약속 지킴' : '실명으로 · 약속을 어김');
    const sc = score();
    const acc = sc.trust >= 55 ? '높음' : sc.trust >= 30 ? '보통' : '낮음', bal = S.art.tone === 0 ? '낮음' : S.art.tone === 2 ? '높음' : '보통';
    const heat = sc.heat >= 70 ? '높음' : sc.heat >= 50 ? '보통~높음' : '보통', risk = sc.kind === '정정보도' ? '높음' : sc.used.some(x => !x.ok) ? '보통' : '낮음';
    setText(byId('14:415'), '정확성 ' + acc + ' · 균형 ' + bal + ' · 화제성 ' + heat + ' · 정정보도 위험 ' + risk);
    const left = 23 * 60 - mins(S.clock); setText(byId('14:417'), left > 0 ? '마감까지 ' + left + '분' : '마감 시간이에요');
    const h = HEADS[S.art.head];
    setText(byId('14:430'), h.t.replace(', ', ',\n').replace('… ', '…\n'));
    setText(byId('14:431'), S.art.head === 2 ? '담화에 ‘사죄’ 낱말은 있었지만… 경쟁 보도와 다른 제목' : '‘역대 내각의 입장’을 소개하는 방식으로 사죄 언급…\n“미래 세대에 사죄를 계속할 숙명을 지워선 안 돼”');
    const used = sc.used;
    setText(byId('14:435'), '아베 신조 일본 총리가 14일 각의 결정을 거쳐 전후 70년 담화를 발표했다. ' + (used.some(x => x.id === 'f1') ? '담화에는 ‘침략’ ‘식민지 지배’ ‘반성’ ‘사죄’라는 네 낱말이 모두 들어갔다.' : '담화의 문구를 두고 해석이 갈린다.'));
    setText(byId('14:436'), (used.some(x => x.id === 'f2') ? '담화는 “이러한 역대 내각의 입장은 앞으로도 흔들림 없을 것”이라고 밝혔다. ' : '') + (used.some(x => x.id === 'h1') ? (S.art.anon ? '한 외무성 관계자는 ' : '외무성 다카세 과장(가상)은 ') + '“새로 하는 사죄가 아니라 역대 내각의 입장을 잇는 식”이라고 말했다. ' : '') + (used.some(x => x.rumor) ? '일본 기자들 사이에서는 사죄가 빠진다는 말도 돌았다.' : ''));
    setText(byId('14:438'), '근거  ' + (used.length ? used.map(x => x.kind === '사실' ? x.src.split(' · ')[1].split(' (')[0] + '(' + x.src.split(' · ')[0] + ')' : x.kind === '들은 말' ? (S.art.anon ? '외무성 관계자' : '다카세 과장') + '(들은 말, ' + (x.ok ? '확인됨' : '미확인') + ')' : x.kind).join(', ') : '아직 고르지 않음'));
  }
  upd();
};
function file() {
  if (!S.art.ev.size) { toast('근거를 하나 이상 고르세요'); return; }
  const r = score(); S.result = r; S.d2step = 4; addMin(42);
  const before = { tak: S.tak.trust, desk: S.desk, rep: S.rep };
  const named = !S.art.anon && r.used.some(x => x.id === 'h1');
  if (named) { S.named = true; S.tak.trust = clamp(S.tak.trust - 20, 0, 100); } else if (r.used.some(x => x.id === 'h1')) S.tak.trust += 8;
  S.desk += { 특종: 10, 정론: 6, 화제작: 3, 정정보도: -8, '한발 늦은 기사': -3, '평범한 기사': 1 }[r.kind];
  S.rep += { 특종: 8, 정론: 4, 화제작: 6, 정정보도: -6, '한발 늦은 기사': 0, '평범한 기사': 1 }[r.kind];
  S.before = before; S.named = named;
  show('ripple');
}

/* ---------- 파장 ---------- */
const rp = scr('ripple');
const RIPPLE = {
  특종: ['“출처 두 곳으로 받친 기사다. 1면 머리로 간다.”', '데스크 신뢰 +10', '‘사죄 안 했다’ 제목으로 냈지만\n우리 기사가 먼저 인용됐다.', '화제성은 우리가 앞섬', '“발표 전부터 이 얘기를 썼네”\n“출처가 두 곳이래”', '독자 반응 좋음', '광복절 아침, 가장 많이 공유된\n담화 기사가 됐다.', '평판 +8', '이번 건은 특종이었다.\n다음은 안보법제다.'],
  정론: ['“제목 좋다. 원문 인용이 탄탄해.\n1면 아래로 받는다.”', '데스크 신뢰 +6', '‘아베, 끝내 사죄 안 했다’ 제목으로\n우리보다 30분 먼저 냈다.', '화제성은 경쟁사가 앞섬', '“결국 직접 사죄는 없었다는 거네”\n“네 단어는 다 들어갔다는데?”', '독자 반응 갈림', '광복절 아침, 담화 원문을 그대로\n옮긴 기사로 많이 공유됐다.', '평판 +4', '이번 건은 정론이었다.\n다음은 안보법제다.'],
  화제작: ['“제목이 세다. 반응은 좋겠군.”', '데스크 신뢰 +3', '비슷한 제목으로 거의 같은 시각에 냈다.', '화제성은 비슷함', '“역시 사죄는 없었네”\n“원문 읽어 보긴 했나?”', '독자 반응 뜨거움', '많이 공유됐지만 원문과\n견준 반박 글도 붙었다.', '평판 +6', '많이 읽혔다. 다음엔 원문을 더 붙여라.'],
  정정보도: ['“사죄라는 말은 들어 있잖아. 제목 고친다.”', '데스크 신뢰 −8', '경쟁사도 비슷한 제목이었지만\n먼저 고쳐 냈다.', '정정은 우리가 늦음', '“사죄 들어갔는데 무슨 소리야”\n“기사 고쳐라”', '독자 항의', '담화 원문과 다르다는 항의로\n제목을 고치고 정정을 냈다.', '평판 −6', '정정보도가 나갔다. 다음은 원문부터 읽어라.'],
  '한발 늦은 기사': ['“원문도 없이 썼나? 늦어도 원문은 붙여라.”', '데스크 신뢰 −3', '경쟁사는 전문을 인용해 먼저 냈다.', '경쟁사가 앞섬', '“다른 신문에 다 나온 얘기네”', '반응 적음', '눈에 띄지 않고 묻혔다.', '평판 0', '한발 늦었다. 다음은 안보법제다.'],
  '평범한 기사': ['“받는다.”', '데스크 신뢰 +1', '경쟁사와 비슷한 기사를 냈다.', '화제성 비슷함', '“그렇구나”', '반응 적음', '조용히 지나갔다.', '평판 +1', '무난했다. 다음은 안보법제다.'],
};
const KIND_EXPLAIN = {
  특종: '최초 출처가 다른 두 사람에게 들은 말을\n원문으로도 받쳤어요.',
  정론: '원문으로 확인한 사실을 중심에 두고, 들은 말은 원문과\n맞춰 본 뒤 썼어요.',
  화제작: '제목이 눈길을 끌었지만 원문보다 앞서 나갔어요.',
  정정보도: '원문과 다른 제목이거나, 출처 모를 소문을 근거로 썼어요.',
  '한발 늦은 기사': '담화 전문을 읽지 않고 써서 원문 인용이 없어요.',
  '평범한 기사': '틀린 데는 없지만 근거가 약했어요.',
};
ON.ripple = () => {
  const r = S.result; if (!r) return; const R = RIPPLE[r.kind];
  setText(byId('16:481'), HEADS[S.art.head].t);
  setText(byId('16:482'), HEADS[S.art.head].tag.split(' · ')[0] + ' · 근거 ' + r.used.length + '개(원문 A ' + r.used.filter(x => x.a).length + ') · ' + TONES[S.art.tone] + ' · 취재원 ' + (S.art.anon ? '익명' : '실명'));
  setText(byId('16:489'), '8월 14일 23:52'); setText(byId('16:493'), R[0]); setText(byId('16:494'), R[1]);
  setText(byId('16:499'), R[2]); setText(byId('16:500'), R[3]); setText(byId('16:505'), R[4]); setText(byId('16:506'), R[5]);
  const usedH1 = r.used.some(x => x.id === 'h1');
  setText(byId('16:515'), S.named ? '이름을 쓰셨더군요.\n당분간 연락은 어렵겠어요.' : usedH1 ? '이름 안 써 줘서 고마워요.\n다음에도 연락할게요.' : '기사 잘 봤어요.');
  setText(byId('16:516'), S.named ? '다카세 신뢰 −20 · 약속 어김' : usedH1 ? '다카세 신뢰 +8 · 약속 지킴' : '다카세 신뢰 그대로');
  setText(byId('16:521'), R[6]); setText(byId('16:522'), R[7]);
  setText(byId('16:531'), r.kind === '정정보도' ? '‘사죄 안 했다’ 제목을 함께 고쳤다.' : '‘사죄 안 했다’는 제목에 원문과\n다르다는 항의가 이어져 제목을 고쳤다.');
  setText(byId('16:532'), r.kind === '정정보도' ? '우리 기사도 정정' : '우리 기사는 정정 없음');
  setText(byId('16:536'), R[8]);
  setText(byId('16:544'), '에피소드 1  ·  짧은 기사 ' + (S.short && !S.short.skip ? '1건' : '넘김') + '  ·  전후 70년 담화 ' + r.kind);
  setText(byId('16:556'), r.kind); setText(byId('16:557'), KIND_EXPLAIN[r.kind]);
  const row = (lab) => r.rows.find(x => x[0] === lab);
  const g = row('근거'), b = row('정리 자료');
  setText(byId('16:564'), g[1] + (b ? ', ' + b[1] : '')); setText(byId('16:565'), b ? '+' + (parseInt(g[2]) + parseInt(b[2])) : g[2]);
  const hh = row('들은 말'); setText(byId('16:568'), hh ? hh[1] : '쓰지 않음'); setText(byId('16:569'), hh ? hh[2] : '0');
  const un = row('미확인 근거'); setText(byId('16:572'), un[1]); setText(byId('16:573'), un[2]);
  const tm = row('용어'); setText(byId('16:576'), tm[1]); setText(byId('16:577'), tm[2]);
  const hd = row('헤드라인'); setText(byId('16:580'), hd[1].split(' · ')[0]); setText(byId('16:581'), hd[2]);
  const rm = row('소문'); setText(byId('16:584'), rm[1]); setText(byId('16:585'), rm[2]);
  setText(byId('16:589'), '55 이상이고 화제성 70 미만이면 정론'); setText(byId('16:590'), String(r.trust));
  setText(byId('16:595'), S.before.tak + ' → ' + S.tak.trust); setText(byId('16:598'), S.before.desk + ' → ' + S.desk); setText(byId('16:601'), S.before.rep + ' → ' + S.rep);
  setText(byId('16:604'), r.kind === '특종' ? '보통 → 낮음' : '보통 → 높음');
  hit(byId('16:546'), () => goDay('d3')); hit(byId('16:548'), () => show('actually'));
};

/* ---------- 실제로는 ---------- */
ON.actually = () => {
  const r = S.result;
  if (r) { setText(byId('20:319'), HEADS[S.art.head].t); setText(byId('20:320'), S.art.head === 2 ? '원문과 달라요. 사죄라는 말은 들어 있었어요' : '원문과 맞아요'); byId('20:320').style.color = S.art.head === 2 ? '#a33a2b' : ''; }
  if (!S.heard.h1) { setText(byId('20:347'), '이번 판에서는 다카세의 말을 듣지 않았어요'); setText(byId('20:348'), '메일이나 만남에서 들을 수 있었어요'); }
  hit(byId('20:353'), () => show('board')); hit(byId('20:355'), () => goDay('d3'));
};

/* ---------- 조간과 발제 (9월 19일) ---------- */
const pp = scr('papers');
const PITCH = [['“좋다. 1면으로 받는다.”', '눈에 띄는 제목이에요. 다만 일본 신문 여섯 곳 가운데 세 곳이 비판했다는 사실은 기사에서 빠져요.'], ['“밋밋하지만 정확하다. 사설 인용을 붙여라.”', '일본 안의 찬반을 함께 실어요. 자료실에서 각 신문 사설을 찾는 일이 열려요.'], ['“한국 독자가 가장 궁금해할 대목이다. 우리 정부 입장을 받아라.”', '한국에 닿는 쟁점을 잡았지만, 일본 안의 논쟁은 한 줄로 줄어요.']];
ON.papers = () => {
  const rows = NN(N(pp, '발제'), '선택 줄'); let sel = S.pitch !== null ? S.pitch : 1;
  const upd = () => { fill(N(pp, '데스크'), [S.pitch !== null ? PITCH[S.pitch][0] : '발제를 보내면 데스크의 답이 와요', S.pitch !== null ? '서울 본사 데스크 · 가상 · 08:05' : '서울 본사 데스크 · 가상']); };
  radioGroup(rows, sel, i => { sel = i; });
  hit(N(pp, '발제 보내기'), () => { S.pitch = sel; upd(); toast(PITCH[sel][1]); });
  hit(T(N(pp, '행동'), '다시 고르기'), () => { S.pitch = null; upd(); });
  upd();
};

/* ---------- 에피소드 결산 ---------- */
const ep = scr('epend');
ON.epend = () => {
  const r = S.result, kind = r ? r.kind : '쓰지 않음';
  const set = (n, v, on) => { const row = N(ep, n); if (!row) return; const t = tx(row); setText(t[t.length - 1], v); if (on !== undefined) { t[t.length - 1].style.color = on ? '#2c5e86' : '#5e6c77'; t[t.length - 1].style.fontWeight = on ? 500 : 400; } };
  set('제목 큰 기사', '1건');
  set('기사 신오쿠보 혐한 시위', '이 판에서 하지 않음'); set('기사 전후 70년 담화', kind); set('기사 안보법제 성립', S.pitch !== null ? '발제까지' : '넘김');
  set('짧은 기사', S.short && !S.short.skip ? '1건' : '0건'); set('넘긴 사건', (S.short && S.short.skip ? 1 : 0) + '건');
  const A = [...S.docs].filter(k => DOCS[k].g.startsWith('원문')).length;
  set('모은 자료', S.docs.size + '건 (원문 ' + A + '건)'); set('데스크 신뢰', '60 → ' + S.desk); set('독자 평판', '40 → ' + S.rep);
  set('취재원', '다카세 ' + dots(S.tak.rank) + ' · 사에키 ' + dots(S.sae.rank));
  fill(N(ep, '데스크 한마디'), [kind === '정론' || kind === '특종' ? '“담화 기사는 원문 인용이 탄탄했다. 다음은 안보법제다.”' : kind === '정정보도' ? '“제목이 원문보다 앞서 나갔다. 원문부터 읽어라.”' : '“다음엔 원문을 먼저 붙여라.”', '서울 본사 데스크 · 가상']);
  const mine = { '일 전후 70년 담화': ['취재함 · ' + kind, true], '일 안보법제 성립': [S.pitch !== null ? '발제함' : '넘김 · 경쟁사가 씀', S.pitch !== null], '일 신오쿠보 혐한 시위': ['이 판에서 하지 않음', false], '일 아베 총리 야스쿠니 참배': ['뉴스로 지나감', false], '일 참의원 선거': ['뉴스로 지나감', false], '일 집단적 자위권 각의 결정': ['뉴스로 지나감', false], '일 한일 위안부 합의': ['뉴스로 지나감', false] };
  for (const [n, [v, on]] of Object.entries(mine)) set(n, v, on);
  hit(N(ep, '에피소드 2로'), () => next());
};

/* ---------- 엔딩과 기자 결산 ---------- */
let endT = 0;
function film(key, total, done) {
  const sc = scr(key), prog = N(sc, '진행'), time = N(sc, '시간'); const t0 = Date.now(); clearInterval(endT);
  endT = setInterval(() => { if (cur !== key) { clearInterval(endT); return; } const p = Math.min(1, (Date.now() - t0) / total); prog.style.width = 1920 * p + 'px'; const s = Math.round(p * total / 1000); setText(time, '0:' + String(s).padStart(2, '0') + ' / 0:' + String(Math.round(total / 1000)).padStart(2, '0')); if (p >= 1) { clearInterval(endT); done && done(); } }, 100);
}
ON.ending1 = () => {
  const r = S.result;
  if (r) { setText(byId('37:228'), HEADS[S.art.head].t.replace(', ', ',\n').replace('… ', '…\n')); setText(byId('37:237'), '전후 70년 담화  ·  2015년 8월 14일 송고  ·  ' + r.kind); }
  film('ending1', 9000, () => show('ending2'));
};
hit(byId('37:232'), () => show('ending2'));
ON.ending2 = () => film('ending2', 6000);
hit(byId('37:251'), () => show('final'));
ON.final = () => {
  const r = S.result; if (!r) return;
  setText(byId('34:225'), { 특종: '특종형', 정론: '정론형', 화제작: '화제형', 정정보도: '조급형', '한발 늦은 기사': '신중형', '평범한 기사': '무난형' }[r.kind]);
  setText(byId('34:238'), r.kind);
  toast('기자 결산은 네 에피소드를 다 했을 때의 모습이에요. 지금은 담화 기사만 내 기록이에요');
};

/* ---------- 미리 보기: 에피소드 3 (문서 대조 · 금요일 회견), 에피소드 4 (선거의 밤) ---------- */
function startPreview(key) {
  preview = true; S.pv = { ok: false, marks: new Set(), tries: 0, step: 0, filed: null, pick: null };
  S.pvDate = key === 'election' ? '2024년 10월 27일 일요일  20:00' : '2022년 11월 7일 월요일  14:20';
  S.stamina = 66; S.rival = 0; S.desk = 62;
  show(key); toast(key === 'election' ? '에피소드 4 미리 보기 · 2024년 총선 개표' : '에피소드 3 미리 보기 · 파벌 비자금 사건의 시작');
}
function endPreview() { preview = false; show('episodes'); }
const lg = scr('ledger');
const LEDGER_TRUE = [true, true, true, false, false];
ON.ledger = () => {
  const rows = $$('[data-n^="줄 "]', lg);
  const draw = () => rows.forEach((r, i) => { const m = N(r, '표시'); m.innerHTML = S.pv.marks.has(i) ? LEDGER_ON : LEDGER_OFF; paint(r, S.pv.marks.has(i) ? '#e6edf2' : null); });
  rows.forEach((r, i) => hit(r, () => { if (S.pv.ok) return; S.pv.marks.has(i) ? S.pv.marks.delete(i) : S.pv.marks.add(i); draw(); }));
  const msg = T(N(lg, '행동'), '세 건') || tx(N(lg, '행동'))[1];
  setText(msg, S.pv.ok ? '세 건을 찾았다 · 계속을 누르면 금요일 회견' : '맞지 않는 줄을 고른다');
  hit(N(lg, '대조 끝'), () => {
    const wrong = LEDGER_TRUE.filter((v, i) => v !== S.pv.marks.has(i)).length;
    if (!wrong) { S.pv.ok = true; setText(msg, '세 건을 찾았다 · 계속을 누르면 금요일 회견'); msg.style.color = '#2c5e86'; toast('2022년 아카하타 일요판이 공개된 보고서를 이렇게 맞춰 봤어요'); }
    else { setText(msg, wrong + '줄이 아직 맞지 않다 · 20만 엔 ‘초과’부터 적어야 한다'); msg.style.color = '#a33a2b'; }
  });
  draw();
};
const fr = scr('friday');
const FQ = ['과학적 근거에 바탕을 두지 않은 조치이며, 즉시 철폐를 요구했다.', 'ALPS 처리수는 트리튬 말고는 규제 기준을 밑돌 때까지 정화한 물이다. 과학적 근거로 설명해 가겠다.', '이상이 확인되면 방류를 멈추는 절차가 정해져 있다.'];
ON.friday = () => {
  const rows = NN(fr, '질문 줄'); let asked = null;
  const ans = byId('51:362'), note = byId('51:363');
  setText(ans, '질문을 하나 고르면 답이 여기에 나와요'); setText(note, '외국 기자는 금요일 오후 회견에만 들어간다 · 질문은 하나');
  rows.forEach((r, i) => {
    const dot = r.querySelector('[data-n="고름"],[data-n="안 고름"]'); const t = tx(r)[0];
    const st = on => { dot.style.background = on ? '#8fc0e8' : 'transparent'; const s = dot.querySelector('.stk'); if (s) s.style.display = on ? 'none' : ''; t.style.opacity = on || asked === null ? 1 : .55; t.style.fontWeight = on ? 500 : 400; };
    if (!dot.querySelector('.stk')) { const s = document.createElement('i'); s.className = 'stk'; s.style.cssText = 'inset:0;border:1.5px solid rgba(255,255,255,.5);border-radius:50%'; dot.appendChild(s); }
    st(false); t.style.color = '#ffffff';
    hit(r, () => { if (asked !== null) return; asked = i; rows.forEach((x, j) => { const d = x.querySelector('[data-n="고름"],[data-n="안 고름"]'); d.style.background = j === i ? '#8fc0e8' : 'transparent'; const s = d.querySelector('.stk'); if (s) s.style.display = j === i ? 'none' : ''; const tt = tx(x)[0]; tt.style.opacity = j === i ? 1 : .55; tt.style.fontWeight = j === i ? 500 : 400; }); setText(ans, '“' + FQ[i] + '”'); setText(note, '일본 정부 입장 요지 · 게임에서는 이 자리에 그날 회견의 실제 답변 원문과 출처가 들어간다'); });
  });
  hit(byId('51:379'), () => endPreview());
};
const el_ = scr('election');
const STEPS = [['20:00', 0, 0, '방송사 출구조사, 여당 과반이 불확실하다고 전함'], ['21:30', 96, 104, '도시 선거구에서 야당이 앞선다 (연출)'], ['23:00', 162, 188, '여당 중진 몇 명이 지역구에서 졌다 (연출)'], ['00:30', 196, 228, '남은 곳은 접전 지역과 비례대표 (연출)'], ['01:30', 209, 240, '남은 의석이 16석으로 줄었다 (연출)'], ['새벽', 215, 250, '모든 의석이 확정됐다 · 여당 215석']];
ON.election = () => {
  const draw = () => {
    const s = STEPS[S.pv.step], gov = s[1], opp = s[2], rest = 465 - gov - opp, max = gov + rest;
    const W = N(el_, '바탕').offsetWidth;
    const g = $$('[data-n^="여당 "]', N(el_, '의석 막대'))[0], o = $$('[data-n^="야당과"]', N(el_, '의석 막대'))[0];
    g.style.width = W * gov / 465 + 'px'; o.style.width = W * opp / 465 + 'px'; o.style.left = (W - W * opp / 465) + 'px';
    fill(N(el_, '선거'), ['중의원 총선 개표', '465석 · 여당은 자민당과 공명당 · 남은 의석 ' + rest + '석']);
    kv(el_, '여당 확정', gov + '석'); kv(el_, '야당과 그 밖 확정', opp + '석'); kv(el_, '아직 미정', rest + '석');
    kv(el_, '여당이 남은 의석을 다 얻으면', max + '석' + (max < 233 ? ' · 과반에 못 미침' : ' · 과반 가능'));
    setText(N(N(el_, '개표'), '창 이름') || tx(N(el_, '개표'))[0], '개표 · ' + s[0]);
    S.pvDate = (S.pv.step < 3 ? '2024년 10월 27일 일요일  ' : '2024년 10월 28일 월요일  ') + s[0]; refreshBars();
    const flash = $$('[data-n^="속보 "]', el_);
    rebuild(flash, STEPS.slice(0, S.pv.step + 1).reverse().slice(0, 4), (row, st) => fill(row, [st[0], st[3]]));
  };
  const rows = NN(N(el_, '내 기사'), '선택 줄'); let sel = 0;
  radioGroup(rows, 0, i => { sel = i; });
  const card = N(el_, '낱말 풀이');
  const decide = choice => {
    if (S.pv.filed) return;
    if (choice === 2) { if (S.pv.step < 5) { S.pv.step++; draw(); } return; }
    S.pv.filed = choice; const s = STEPS[S.pv.step], max = s[1] + (465 - s[1] - s[2]);
    let out;
    if (choice === 1) out = ['정정보도', '‘여당 과반 유지’로 썼지만 최종 결과는 215석이었어요.'];
    else if (S.pv.step === 0) out = ['맞았지만 위험한 송고', '출구조사만 보고 단정했어요. 그 시각엔 여당이 최대 465석까지 가능했어요.'];
    else if (S.pv.step === 5) out = ['한발 늦은 기사', '모든 의석이 확정된 뒤에 썼어요.'];
    else if (max < 233) out = ['정확하고 빠른 기사', '남은 의석을 다 얻어도 ' + max + '석이라 233석에 못 미치는 때에 썼어요.'];
    else out = ['맞았지만 이른 송고', '그 시각엔 여당이 남은 의석을 다 얻으면 ' + max + '석이라 과반이 아직 가능했어요.'];
    S.pv.step = 5; draw();
    setText(tx(N(el_, '제목 낱말'))[0], '결과');
    fill(card, [out[0], out[1], '실제로는 2024.10.27 총선 · 자민 191, 공명 24, 합계 215석 · 과반 233석에 미달 · 계속을 누르면 에피소드 고르기로']);
  };
  hit(N(el_, '송고하기'), () => decide(sel));
  hit(T(N(el_, '행동'), '기다린다'), () => decide(2));
  draw();
};
