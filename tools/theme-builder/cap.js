// L3 Debloat by soybean_alien
// GPL-3.0 License
// Runs inside the page. Finds what changes with the readings in one drawing, so compile.mjs can photograph it piece by piece.
document.getElementById('defs').innerHTML = DEFS;
const GLYPHS = '0123456789.-', PAD = 96;
const BASE = { t: [67, 42, 72], u: [84, 61, 38], p: ['286', '39.0', '118'], pf: [.72, .61, .55] };
const NEAR = [BASE, { ...BASE, t: [66, 41, 71], u: [83, 60, 37], p: ['285', '38.9', '117'] }, { ...BASE, t: [68, 43, 73], u: [85, 62, 39], p: ['287', '39.1', '119'] }];
const RE = /\d+(?:\.\d+)?/g, nbsp = s => s.replace(/ /g, '\u00a0');
let ST = null;

function draw(n, v) {
  D.forEach((d, i) => { d.t = v.t[i]; d.u = v.u[i]; d.p = v.p[i]; d.pf = v.pf[i]; });
  const o = document.getElementById('o');
  o.innerHTML = `<svg class="m" xmlns="http://www.w3.org/2000/svg" width="1920" height="480" viewBox="0 0 1920 480">${M[n].f()}</svg>`;
  const s = o.firstChild;
  s.pauseAnimations(); s.setCurrentTime(15); // every photograph shows the same moment of an animated drawing
  return s;
}
const texts = s => [...s.querySelectorAll('text')];
function textNodes(t) { const w = document.createTreeWalker(t, NodeFilter.SHOW_TEXT), a = []; let k; while (k = w.nextNode()) a.push(k); return a; }
const snap = s => texts(s).map(t => textNodes(t).map(k => k.data));
const fmt = (x, f) => f == 'raw' ? String(x) : f == 'int' ? String(Math.round(+x)) : String(x).padStart(+f.slice(3), '0');

// The same text under three sets of readings: which numbers in it are readings, and which reading each one is.
function tmpl(txt) {
  const tok = txt.map(s => s.match(RE) || []), lit = txt.map(s => s.split(RE));
  if (tok.some(t => t.length != tok[0].length) || lit.some(l => l.join('\0') != lit[0].join('\0'))) return null;
  const parts = []; let acc = lit[0][0];
  for (let j = 0; j < tok[0].length; j++) {
    const a = tok.map(t => t[j]);
    if (a[0] == a[1] && a[0] == a[2]) { acc += a[0] + lit[0][j + 1]; continue; }
    let hit = null;
    for (let i = 0; i < 3 && !hit; i++) for (const k of 'tup') {
      for (const f of ['raw', 'int', 'pad' + a[0].length]) if (NEAR.every((s, q) => fmt(s[k][i], f) == a[q])) { hit = { v: i + '.' + k, fmt: f }; break; }
      if (hit) break;
    }
    if (!hit) return null;
    if (acc) parts.push({ lit: acc });
    parts.push(hit); acc = lit[0][j + 1];
  }
  if (acc) parts.push({ lit: acc });
  return parts;
}
function fill(L, line, fn) {
  const nodes = textNodes(L), acc = nodes.map(() => '');
  line.parts.forEach((p, pi) => acc[p.ni] += fn(p, pi));
  nodes.forEach((k, j) => k.data = acc[j]);
}
const baseStr = p => p.lit != null ? nbsp(p.lit) : fmt(BASE[p.v[2]][+p.v[0]], p.fmt);

// Everything about how a line is drawn except its characters: its own attributes and those of whatever contains it.
function sig(el) {
  const one = e => '<' + e.tagName + [...e.attributes].map(a => ' ' + a.name + '=' + a.value).sort().join('');
  let s = [...el.querySelectorAll('*')].map(one).join('');
  for (let e = el; e && e.id != 'o'; e = e.parentNode) s += one(e);
  return s;
}
const want = (line, v, j) => line.parts.filter(p => p.ni == j).map(p => p.lit != null ? p.lit : fmt(v[p.v[2]][+p.v[0]], p.fmt)).join('');
const holds = (L, line, v) => textNodes(L).every((k, j) => !line.parts.some(p => p.ni == j) || k.data == want(line, v, j));

// Positions and digit widths of a line as it is drawn right now.
function measure(L, line) {
  const strs = line.parts.map(baseStr), V = { parts: line.parts.map(p => p.lit != null ? { lit: p.lit } : { v: p.v, fmt: p.fmt }) };
  fill(L, line, (p, pi) => strs[pi]);
  if (L.getNumberOfChars() != strs.join('').length) return 'characters';
  const y0 = L.getStartPositionOfChar(0).y; let i = 0, prev = null, bad = '';
  V.parts.forEach((p, pi) => {
    const len = strs[pi].length, s = L.getStartPositionOfChar(i), e = L.getEndPositionOfChar(i + len - 1);
    if (Math.abs(s.y - y0) > .01 || Math.abs(e.y - y0) > .01) bad = 'baseline';
    p.gap = prev == null ? 0 : s.x - prev; p.w = e.x - s.x; if (!pi) V.s = s.x; prev = e.x; i += len;
  });
  if (bad) return bad;
  V.e = prev; V.anchor = getComputedStyle(L).textAnchor;
  const m = L.getScreenCTM(); V.bx = m.c * y0 + m.e; V.by = m.d * y0 + m.f; V.ux = m.a; V.uy = m.b;
  V.parts.forEach((p, pi) => {
    if (p.lit != null) return;
    p.g = {}; p.k = []; const i0 = strs.slice(0, pi).join('').length;
    for (const a of GLYPHS) { // a digit's own width when it is the last one, then its step to each digit that can follow (fonts tuck some pairs closer)
      fill(L, line, (q, qi) => qi == pi ? a : strs[qi]);
      p.g[a] = { a: L.getEndPositionOfChar(i0).x - L.getStartPositionOfChar(i0).x };
      for (const b of GLYPHS) {
        fill(L, line, (q, qi) => qi == pi ? a + b : strs[qi]);
        p.k.push(L.getStartPositionOfChar(i0 + 1).x - L.getStartPositionOfChar(i0).x);
      }
    }
  });
  return V;
}

function analyze(n) {
  const sn = NEAR.map(v => snap(draw(n, v))), T = texts(draw(n, BASE)), cand = [], un = [];
  if (sn.some(x => x.length != sn[0].length)) return { error: 'the number of texts changes with the readings' };
  T.forEach((t, ti) => {
    const [A, B, C] = sn.map(x => x[ti]);
    if (A.length != B.length || A.length != C.length) { un.push({ ti, why: 'nodes', text: A.join('|') }); return; }
    if (A.every((x, j) => x == B[j] && x == C[j])) return;
    let bad = t.closest('defs,clipPath,mask,pattern,symbol') || t.querySelector('textPath,tspan[x],tspan[y],tspan[dy],tspan[rotate]') || t.hasAttribute('textLength') || t.hasAttribute('rotate') ? 'structure' : '';
    const line = { ti, parts: [], text: A.join('|'), sigs: {} };
    if (!bad) A.forEach((x, j) => {
      if (!x.trim()) return;
      if (x == B[j] && x == C[j]) { line.parts.push({ ni: j, lit: x }); return; }
      const p = tmpl([x, B[j], C[j]]);
      if (!p) { bad = 'template'; return; }
      p.forEach(q => line.parts.push({ ni: j, ...q }));
    });
    if (bad) un.push({ ti, why: bad, text: line.text }); else cand.push(line);
  });
  // A line can be drawn differently at some values (smaller at three digits, red when hot): find each look it has.
  const look = (v, key, K) => {
    const TT = texts(draw(n, { ...BASE, ...v }));
    if (TT.length != T.length) return false;
    for (const l of cand) {
      if (!holds(TT[l.ti], l, { ...BASE, ...v })) l.bad = 'the wording changes with the reading';
      if (key) (l.sigs[key] ||= [])[K] = sig(TT[l.ti]); else if (sig(TT[l.ti]) != l.base) l.bad = 'its look follows the power number';
    }
    return true;
  };
  for (const l of cand) l.base = sig(T[l.ti]);
  for (let i = 0; i < 3; i++) {
    for (const k of ['t', 'u', 'pf']) for (let K = 0; K <= 100; K++) {
      const a = [...BASE[k]]; a[i] = k == 'pf' ? K / 100 : K;
      if (!look({ [k]: a }, i + '.' + k, K)) return { error: 'the number of texts changes with the readings' };
    }
    for (const P of i == 1 ? ['7.1', '64.0'] : ['5', '64', '600']) { const a = [...BASE.p]; a[i] = P; if (!look({ p: a })) return { error: 'the number of texts changes with the readings' }; }
  }
  const lines = [];
  for (const l of cand) {
    const moving = Object.keys(l.sigs).filter(k => new Set(l.sigs[k]).size > 1);
    if (moving.length > 1) l.bad = l.bad || 'its look follows two readings';
    l.by = moving[0] || null; l.vars = [{ v: {} }]; l.map = null;
    if (l.by && !l.bad) {
      const seen = [...new Set(l.sigs[l.by])];
      if (seen.length > 101) l.bad = 'its look changes with every value'; // a small label that moves with its meter has a look per value
      l.map = l.sigs[l.by].map(s => seen.indexOf(s));
      l.vars = seen.map((s, vi) => { const K = l.map.indexOf(vi), k = l.by.slice(2), a = [...BASE[k]]; a[+l.by[0]] = k == 'pf' ? K / 100 : K; return { v: { [k]: a } }; });
    }
    if (!l.bad) for (const V of l.vars) {
      const m = measure(texts(draw(n, { ...BASE, ...V.v }))[l.ti], l);
      if (typeof m == 'string') { l.bad = m; break; }
      Object.assign(V, m);
    }
    delete l.sigs; delete l.base;
    if (l.bad) un.push({ ti: l.ti, why: l.bad, text: l.text }); else lines.push(l);
  }
  ST = { n, lines };
  return { lines, un };
}

// One glyph (or one fixed piece of text) of one line, alone on a transparent page.
function solo(n, v) { const s = draw(n, { ...BASE, ...v }); document.body.style.background = 'transparent'; s.style.visibility = 'hidden'; ST.T = texts(s); ST.cur = null; }
function prep(li, pi, ch) {
  const line = ST.lines[li], L = ST.T[line.ti];
  if (ST.cur && ST.cur != L) ST.cur.style.visibility = '';
  L.style.visibility = 'visible'; ST.cur = L;
  fill(L, line, (q, qi) => qi == pi ? (ch == null ? nbsp(q.lit) : ch) : '');
  if (L.getNumberOfChars() < 1) return null;
  const o = L.getStartPositionOfChar(0), m = L.getScreenCTM(), r = L.getBoundingClientRect();
  const x0 = Math.max(0, Math.floor(r.left - PAD)), y0 = Math.max(0, Math.floor(r.top - PAD)), x1 = Math.min(1920, Math.ceil(r.right + PAD)), y1 = Math.min(480, Math.ceil(r.bottom + PAD));
  if (x1 <= x0 || y1 <= y0) return null;
  return { x: x0, y: y0, w: x1 - x0, h: y1 - y0, ox: x0 - (m.a * o.x + m.c * o.y + m.e), oy: y0 - (m.b * o.x + m.d * o.y + m.f) };
}
// The whole drawing for a set of readings; with hide, without the lines the app writes itself.
function frame(n, v, hide) {
  const s = draw(n, { ...BASE, ...v }); document.body.style.background = '#000';
  if (hide) { const T = texts(s); ST.lines.forEach(l => T[l.ti].style.visibility = 'hidden'); }
}
async function warmUp(ns) {
  document.getElementById('o').innerHTML = ns.map(n => `<svg class="m" width="1920" height="480" viewBox="0 0 1920 480">${M[n].f()}</svg>`).join('');
  for (let ok = 0; ok < 4;) { await new Promise(r => setTimeout(r, 400)); await document.fonts.ready; ok = document.fonts.status == 'loaded' ? ok + 1 : 0; }
  return [...document.fonts].filter(f => f.status == 'error').map(f => f.family);
}
