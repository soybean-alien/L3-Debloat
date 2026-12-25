// L3 Debloat by soybean_alien
// GPL-3.0 License
// node compile.mjs <port> <work folder> <drawing numbers...>
// Photographs each drawing in headless Chrome: its still background, every digit of every number, and every state of every meter.
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const [port, work, ...nums] = process.argv.slice(2);
const chromePath = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(p => fs.existsSync(p));
const profile = path.join(work, 'profile' + port);
fs.mkdirSync(work, { recursive: true });
const chrome = spawn(chromePath, ['--headless=new', '--remote-debugging-port=' + port, '--user-data-dir=' + profile, '--hide-scrollbars', '--force-device-scale-factor=1',
  '--window-size=1920,480', '--allow-file-access-from-files', pathToFileURL(path.join(here, 'build.html')).href], { stdio: 'ignore' });

const sleep = ms => new Promise(r => setTimeout(r, ms));
process.on("exit", () => { try { chrome.kill(); } catch { } });
let target;
for (let i = 0; i < 100 && !target; i++) {
  await sleep(200);
  try { target = (await (await fetch(`http://127.0.0.1:${port}/json/list`)).json()).find(t => t.type == 'page' && t.url.includes('build.html')); } catch { }
}
if (!target) { chrome.kill(); throw new Error('Chrome did not start'); }
const ws = new WebSocket(target.webSocketDebuggerUrl);
await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = no; });
let id = 0; const waiting = new Map();
ws.onmessage = e => { const m = JSON.parse(e.data); if (m.id && waiting.has(m.id)) { const [ok, no] = waiting.get(m.id); waiting.delete(m.id); m.error ? no(new Error(m.error.message)) : ok(m.result); } };
const send = (method, params = {}) => new Promise((ok, no) => { waiting.set(++id, [ok, no]); ws.send(JSON.stringify({ id, method, params })); });
const ev = async expression => {
  const r = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
  if (r.exceptionDetails) throw new Error(expression.slice(0, 60) + ': ' + (r.exceptionDetails.exception?.description || r.exceptionDetails.text));
  return r.result.value;
};
const shot = async c => Buffer.from((await send('Page.captureScreenshot', { format: 'png', optimizeForSpeed: true, ...(c ? { clip: { x: c.x, y: c.y, width: c.w, height: c.h, scale: 1 } } : {}) })).data, 'base64');

function decode(buf) {
  let p = 8, w, h, ct; const idat = [];
  while (p < buf.length) {
    const len = buf.readUInt32BE(p), type = buf.toString('ascii', p + 4, p + 8);
    if (type == 'IHDR') { w = buf.readUInt32BE(p + 8); h = buf.readUInt32BE(p + 12); ct = buf[p + 17]; }
    else if (type == 'IDAT') idat.push(buf.subarray(p + 8, p + 8 + len));
    p += 12 + len;
  }
  const bpp = ct == 6 ? 4 : 3, raw = zlib.inflateSync(Buffer.concat(idat)), stride = w * bpp, out = Buffer.alloc(h * stride);
  for (let y = 0; y < h; y++) {
    const f = raw[y * (stride + 1)], o = y * stride, s = y * (stride + 1) + 1;
    for (let x = 0; x < stride; x++) {
      const a = x >= bpp ? out[o + x - bpp] : 0, b = y ? out[o - stride + x] : 0, c = x >= bpp && y ? out[o - stride + x - bpp] : 0; let v = raw[s + x];
      if (f == 1) v += a; else if (f == 2) v += b; else if (f == 3) v += (a + b) >> 1;
      else if (f == 4) { const pa = Math.abs(b - c), pb = Math.abs(a - c), pc = Math.abs(a + b - 2 * c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      out[o + x] = v & 255;
    }
  }
  return { w, h, bpp, data: out };
}
function grow(box, a, b) { // widen box to cover every pixel that differs between two pictures
  for (let y = 0; y < a.h; y++) for (let x = 0; x < a.w; x++) {
    const i = (y * a.w + x) * a.bpp;
    if (Math.abs(a.data[i] - b.data[i]) > 6 || Math.abs(a.data[i + 1] - b.data[i + 1]) > 6 || Math.abs(a.data[i + 2] - b.data[i + 2]) > 6) {
      if (x < box.x0) box.x0 = x; if (x > box.x1) box.x1 = x; if (y < box.y0) box.y0 = y; if (y > box.y1) box.y1 = y;
    }
  }
}

await send('Emulation.setDeviceMetricsOverride', { width: 1920, height: 480, deviceScaleFactor: 1, mobile: false });
await send('Emulation.setDefaultBackgroundColorOverride', { color: { r: 0, g: 0, b: 0, a: 0 } });
for (let i = 0; i < 100 && !(await ev('typeof warmUp == "function" && typeof M == "object"')); i++) await sleep(200);
const names = await ev('M.map(m => m.name)');
const fontErrors = await ev(`warmUp([${nums.map(n => n - 1)}])`);
if (fontErrors.length) console.log('fonts that failed to load:', fontErrors.join(', '));

const BASE = await ev('BASE');
const TRUTH = [{ t: [48, 55, 91], u: [7, 100, 63], p: ['64', '12.3', '187'], pf: [.16, 1, .93] }, { t: [100, 31, 59], u: [100, 9, 45], p: ['402', '7.1', '33'], pf: [1, .09, .16] }];
for (const num of nums) {
  const n = num - 1, t0 = Date.now(), blobs = []; let size = 0;
  const keep = b => { blobs.push(b); const r = [size, b.length]; size += b.length; return r; };
  const a = await ev(`analyze(${n})`);
  const meta = { num: +num, name: names[n], error: a.error, lines: a.lines || [], un: a.un || [], sprites: [], strips: [], truth: [] };
  if (!a.error) {
    for (let li = 0; li < a.lines.length; li++) for (let vi = 0; vi < a.lines[li].vars.length; vi++) {
      await ev(`solo(${n},${JSON.stringify(a.lines[li].vars[vi].v)})`);
      for (let pi = 0; pi < a.lines[li].parts.length; pi++) for (const ch of a.lines[li].parts[pi].lit != null ? [null] : [...'0123456789.-']) {
        const c = await ev(`prep(${li},${pi},${JSON.stringify(ch)})`);
        if (c) meta.sprites.push({ li, vi, pi, ch, ox: c.ox, oy: c.oy, blob: keep(await shot(c)) });
      }
    }
    await ev(`frame(${n},{},true)`);
    const bgPng = await shot(); meta.bg = keep(bgPng); const bg = decode(bgPng);
    for (let i = 0; i < 3; i++) for (const k of ['t', 'u', 'pf']) {
      const set = K => { const v = [...BASE[k]]; v[i] = k == 'pf' ? K / 100 : K; return `frame(${n},${JSON.stringify({ [k]: v })},true)`; };
      const box = { x0: 1e9, y0: 1e9, x1: -1, y1: -1 };
      for (let K = 0; K <= 100; K += 10) { await ev(set(K)); grow(box, bg, decode(await shot())); }
      if (box.x1 < 0) continue;
      const c = { x: Math.max(0, box.x0 - 6), y: Math.max(0, box.y0 - 6) }; c.w = Math.min(1920, box.x1 + 7) - c.x; c.h = Math.min(480, box.y1 + 7) - c.y;
      const states = [];
      for (let K = 0; K <= 100; K++) { await ev(set(K)); states.push(keep(await shot(c))); }
      meta.strips.push({ v: i + '.' + k, ...c, states });
    }
    for (const v of TRUTH) { await ev(`frame(${n},${JSON.stringify(v)},false)`); meta.truth.push({ v, blob: keep(await shot()) }); }
  }
  fs.writeFileSync(path.join(work, num + '.bin'), Buffer.concat(blobs));
  fs.writeFileSync(path.join(work, num + '.json'), JSON.stringify(meta));
  console.log(`${num} ${meta.name}: ${meta.error || `${meta.lines.length} lines, ${meta.sprites.length} sprites, strips ${meta.strips.map(s => `${s.v} ${s.w}x${s.h}`).join(', ') || 'none'}, not handled ${meta.un.length}`} (${((Date.now() - t0) / 1000).toFixed(1)} s)`);
  for (const u of meta.un) console.log(`   left in the picture (${u.why}): ${u.text}`);
}
ws.close(); chrome.kill();
await sleep(500);
fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 300 });
