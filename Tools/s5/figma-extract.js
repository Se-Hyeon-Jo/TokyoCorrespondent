// Figma 시안 프레임을 짧은 JSON 트리로 뽑는다. Figma MCP 의 use_figma 에 이 파일 내용을 그대로 넘긴다.
// 맨 위 JOBS 만 바꿔 쓴다: [열쇠, 노드 id, 건너뛸 자식 이름들]. 결과는 {"__k":열쇠,"tree":...} 의 배열.
// Tools/s5/pull.py 가 Claude Code 대화 기록에서 결과를 찾아 frames/<열쇠>.json 으로 저장한다.
const JOBS = [/*JOBS*/];
const page = figma.root.children[0];
await figma.setCurrentPageAsync(page);
const h2 = x => Math.round(Math.max(0, Math.min(1, x)) * 255).toString(16).padStart(2, '0');
const col = (c, a) => '#' + h2(c.r) + h2(c.g) + h2(c.b) + (a !== undefined && a < 0.999 ? h2(a) : '');
const R = v => Math.round(v * 10) / 10;
const R4 = v => Math.round(v * 10000) / 10000;
const SZ = { FIXED: 'X', FILL: 'L', HUG: 'H' };
const AL = { MIN: 's', CENTER: 'c', MAX: 'e', SPACE_BETWEEN: 'b', BASELINE: 'l' };
function fills(n) {
  if (!('fills' in n) || n.fills === figma.mixed) return null;
  const out = [];
  for (const p of n.fills) {
    if (p.visible === false) continue;
    if (p.type === 'SOLID') out.push(col(p.color, p.opacity));
    else if (p.type.startsWith('GRADIENT')) out.push({ g: p.type.slice(9, 10), m: p.gradientTransform.map(r => r.map(R4)), s: p.gradientStops.map(s => [R4(s.position), col(s.color, s.color.a * (p.opacity === undefined ? 1 : p.opacity))]) });
    else if (p.type === 'IMAGE') out.push({ im: p.imageHash, sm: p.scaleMode, t: p.imageTransform ? p.imageTransform.map(r => r.map(R4)) : null, o: p.opacity });
  }
  return out.length ? out : null;
}
function vec(n) {
  if (['VECTOR', 'BOOLEAN_OPERATION', 'STAR', 'POLYGON'].includes(n.type)) return true;
  if ((n.type === 'FRAME' || n.type === 'GROUP') && 'children' in n) { const v = n.children.filter(c => c.visible); return v.length > 0 && v.every(vec); }
  return false;
}
function walk(n, pAbs, pAL, skip) {
  const t = n.absoluteTransform;
  const o = { i: n.id, n: n.name.slice(0, 30), x: R(t[0][2] - pAbs[0]), y: R(t[1][2] - pAbs[1]), w: R(n.width), h: R(n.height) };
  if (n.opacity !== undefined && n.opacity < 1) o.o = R4(n.opacity);
  if (pAL) {
    if (n.layoutPositioning === 'ABSOLUTE') o.ab = 1;
    o.sz = (SZ[n.layoutSizingHorizontal] || 'X') + (SZ[n.layoutSizingVertical] || 'X');
  }
  if (vec(n)) { o.t = 'V'; return o; }
  const f = fills(n); if (f && n.type !== 'TEXT') o.f = f;
  if ('strokes' in n && n.strokes.some(s => s.visible !== false)) {
    const s = n.strokes.find(s => s.visible !== false);
    const w = n.strokeWeight === figma.mixed ? [n.strokeTopWeight, n.strokeRightWeight, n.strokeBottomWeight, n.strokeLeftWeight] : n.strokeWeight;
    o.s = [s.type === 'SOLID' ? col(s.color, s.opacity) : '#000000', w, n.strokeAlign[0]];
  }
  if ('cornerRadius' in n) { if (n.cornerRadius === figma.mixed) o.r = [n.topLeftRadius, n.topRightRadius, n.bottomRightRadius, n.bottomLeftRadius]; else if (n.cornerRadius) o.r = n.cornerRadius; }
  if ('effects' in n && n.effects.length) { const e = n.effects.filter(e => e.visible !== false).map(e => [e.type.split('_').map(w => w[0]).join(''), R(e.radius), e.offset ? R(e.offset.x) : 0, e.offset ? R(e.offset.y) : 0, e.spread ? R(e.spread) : 0, e.color ? col(e.color, e.color.a) : null]); if (e.length) o.e = e; }
  if (n.type === 'TEXT') {
    o.t = 'T';
    o.tx = n.getStyledTextSegments(['fontName', 'fontSize', 'letterSpacing', 'lineHeight', 'fills', 'textDecoration']).map(s => {
      const lh = s.lineHeight.unit === 'AUTO' ? 0 : s.lineHeight.unit === 'PIXELS' ? R(s.lineHeight.value) : R(s.lineHeight.value) + '%';
      const ls = s.letterSpacing.unit === 'PERCENT' ? R4(s.letterSpacing.value / 100) : R4(s.letterSpacing.value / s.fontSize);
      const fc = s.fills.find(p => p.visible !== false && p.type === 'SOLID');
      return [s.characters, s.fontName.family, s.fontName.style, s.fontSize, ls, lh, fc ? col(fc.color, fc.opacity) : '#000000', s.textDecoration === 'NONE' ? 0 : s.textDecoration[0]];
    });
    // Pretendard 대역(한글 Noto Sans KR + 영문 Inter)으로 쪼개진 글은 한 덩어리 'PS' 로 합친다
    const fams = new Set(o.tx.map(s => s[1]));
    const same = o.tx.every(s => s[2] === o.tx[0][2] && s[3] === o.tx[0][3] && s[5] === o.tx[0][5] && s[6] === o.tx[0][6] && s[7] === o.tx[0][7]);
    if (o.tx.length > 1 && same && [...fams].every(f => f === 'Noto Sans KR' || f === 'Inter' || f === 'Noto Sans JP')) {
      const lat = o.tx.find(s => s[1] === 'Inter');
      o.tx = [[o.tx.map(s => s[0]).join(''), 'PS', o.tx[0][2], o.tx[0][3], lat ? lat[4] : -0.021, o.tx[0][5], o.tx[0][6], o.tx[0][7]]];
    } else if (o.tx.length === 1 && o.tx[0][1] === 'Noto Sans KR' && Math.abs(o.tx[0][4] + 0.056) < 0.002) {
      const w = o.tx[0][2]; o.tx[0][1] = 'PS'; o.tx[0][4] = w === 'Bold' ? -0.011 : w === 'Medium' ? -0.017 : -0.021;
    }
    if (o.tx.map(s => s[0]).join('').replace(/\s+/g, ' ').startsWith(o.n.replace(/\s+/g, ' ').slice(0, 18))) delete o.n;
    o.ah = n.textAlignHorizontal[0]; o.av = n.textAlignVertical[0]; o.ar = n.textAutoResize[0];
    return o;
  }
  o.t = n.type === 'ELLIPSE' ? 'E' : (n.type === 'RECTANGLE' || n.type === 'LINE') ? 'R' : n.type === 'GROUP' ? 'G' : 'F';
  if ('clipsContent' in n && n.clipsContent) o.clip = 1;
  const al = 'layoutMode' in n && n.layoutMode !== 'NONE';
  if (al) o.al = [n.layoutMode[0], n.itemSpacing, [n.paddingTop, n.paddingRight, n.paddingBottom, n.paddingLeft], AL[n.primaryAxisAlignItems], AL[n.counterAxisAlignItems], n.layoutWrap === 'WRAP' ? 1 : 0, n.primaryAxisSizingMode[0], n.counterAxisSizingMode[0]];
  if ('children' in n) {
    const kids = n.children.filter(c => c.visible && !(skip && skip.includes(c.name)));
    if (kids.length) o.c = kids.map(c => walk(c, [t[0][2], t[1][2]], al, null));
  }
  return o;
}
const out = [];
for (const [key, id, skip] of JOBS) {
  const root = await figma.getNodeByIdAsync(id);
  if (!root || !('absoluteTransform' in root)) { out.push({ __k: key, error: 'missing ' + id }); continue; }
  const tree = walk(root, [root.absoluteTransform[0][2], root.absoluteTransform[1][2]], false, skip || null);
  tree.x = 0; tree.y = 0;
  out.push({ __k: key, tree });
}
const s = JSON.stringify(out);
return s.length > 36000 ? JSON.stringify({ tooBig: s.length, sizes: out.map(o => [o.__k, JSON.stringify(o).length]) }) : s;
