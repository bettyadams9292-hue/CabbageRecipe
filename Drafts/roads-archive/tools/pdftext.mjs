// Minimal PDF text extractor: inflates content streams, maps glyphs through ToUnicode CMaps, prints text per page order.
import { readFileSync } from 'node:fs';
import zlib from 'node:zlib';
const buf = readFileSync(process.argv[2]);
const s = buf.toString('latin1');
const objs = new Map();
const re = /(\d+) 0 obj([\s\S]*?)endobj/g;
let m;
while ((m = re.exec(s))) objs.set(+m[1], m[2]);
function streamOfX(body){return streamOf(body);}
function streamOf(body) {
  const i = body.indexOf('stream');
  if (i < 0) return null;
  let start = i + 6; if (body[start] === '\r') start++; if (body[start] === '\n') start++;
  const end = body.lastIndexOf('endstream');
  const raw = Buffer.from(body.slice(start, end), 'latin1');
  if (/FlateDecode/.test(body.slice(0, i))) { try { return zlib.inflateSync(raw).toString('latin1'); } catch { try { return zlib.inflateRawSync(raw.subarray(2)).toString('latin1'); } catch { return null; } } }
  return raw.toString('latin1');
}
for (const [id, body] of [...objs]) {
  if (!/\/Type\s*\/ObjStm/.test(body.slice(0, body.indexOf('stream')))) continue;
  const st = streamOf(body); if (!st) continue;
  const n = +(body.match(/\/N (\d+)/)||[])[1], first = +(body.match(/\/First (\d+)/)||[])[1];
  const head = st.slice(0, first).trim().split(/\s+/).map(Number);
  for (let k = 0; k < n; k++) { const on = head[2*k], off = head[2*k+1]; const end = k+1<n ? head[2*k+3] : st.length - first; if (!objs.has(on)) objs.set(on, st.slice(first+off, first+end)); }
}
// ToUnicode maps per font object
const cmaps = new Map();
function parseCMap(txt) {
  const map = new Map();
  for (const b of txt.matchAll(/beginbfchar([\s\S]*?)endbfchar/g)) for (const p of b[1].matchAll(/<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>/g)) map.set(parseInt(p[1], 16), hexToStr(p[2]));
  for (const b of b2(txt)) { const [lo, hi, dst] = b; if (typeof dst === 'string') { const base = parseInt(dst, 16); for (let c = lo; c <= hi; c++) map.set(c, String.fromCodePoint(base + c - lo)); } }
  return map;
}
function* b2(txt) { for (const b of txt.matchAll(/beginbfrange([\s\S]*?)endbfrange/g)) for (const p of b[1].matchAll(/<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>/g)) yield [parseInt(p[1], 16), parseInt(p[2], 16), p[3]]; }
function hexToStr(h) { let o = ''; for (let i = 0; i < h.length; i += 4) o += String.fromCharCode(parseInt(h.slice(i, i + 4), 16)); return o; }
const fontMap = new Map(); // font obj id -> cmap
for (const [id, body] of objs) {
  const t = body.match(/\/ToUnicode (\d+) 0 R/);
  if (t && /\/Type\s*\/Font/.test(body)) { const cm = objs.get(+t[1]); const st = cm && streamOf(cm); if (st) fontMap.set(id, parseCMap(st)); }
}
// pages in order
const pagesRoot = [...objs].find(([, b]) => /\/Type\s*\/Pages/.test(b) && !/\/Parent/.test(b));
function kids(id) { const b = objs.get(id); if (!b) return []; if (/\/Type\s*\/Page[^s]/.test(b)) return [id]; const k = b.match(/\/Kids\s*\[([^\]]*)\]/); return k ? [...k[1].matchAll(/(\d+) 0 R/g)].flatMap((x) => kids(+x[1])) : []; }
const pages = pagesRoot ? kids(pagesRoot[0]) : [];
function resFonts(pid) {
  let b = objs.get(pid); let r = b.match(/\/Resources\s*(\d+) 0 R/); let res = r ? objs.get(+r[1]) : b;
  let f = res.match(/\/Font\s*<<([^>]*)>>/); if (!f) { const fr = res.match(/\/Font\s*(\d+) 0 R/); if (fr) f = [0, objs.get(+fr[1])]; }
  const out = new Map(); if (f) for (const x of f[1].matchAll(/\/(\S+?)\s+(\d+) 0 R/g)) out.set(x[1], fontMap.get(+x[2]));
  return out;
}
let pn = 0;
for (const pid of pages) {
  pn++;
  const b = objs.get(pid);
  const fonts = resFonts(pid);
  const c = b.match(/\/Contents\s*(\[[^\]]*\]|\d+ 0 R)/);
  const ids = c ? [...c[1].matchAll(/(\d+) 0 R/g)].map((x) => +x[1]) : [];
  let text = '';
  for (const id of ids) {
    const st = streamOf(objs.get(id) || ''); if (!st) continue;
    let cur = null;
    for (const tok of st.matchAll(/\/(\S+)\s+[\d.]+\s+Tf|\[((?:[^\]\\]|\\.)*)\]\s*TJ|<([0-9A-Fa-f]*)>\s*Tj|\(((?:[^)\\]|\\.)*)\)\s*Tj|(T\*|Td|TD|ET)/g)) {
      if (tok[1]) { cur = fonts.get(tok[1]); continue; }
      if (tok[5]) { text += tok[5] === 'ET' ? '\n' : ' '; continue; }
      const dec = (hex, lit) => {
        if (hex != null) { let o = ''; const w = cur && [...cur.keys()].some((k) => k > 255) ? 4 : 2; for (let i = 0; i < hex.length; i += w) { const code = parseInt(hex.slice(i, i + w), 16); o += cur?.get(code) ?? ''; } return o; }
        const str = lit.replace(/\\([()\\])/g, '$1').replace(/\\(\d{3})/g, (_, o) => String.fromCharCode(parseInt(o, 8)));
        let o = ''; for (const ch of str) { const code = ch.charCodeAt(0); o += cur?.get(code) ?? ch; } return o;
      };
      if (tok[2] != null) { for (const part of tok[2].matchAll(/<([0-9A-Fa-f]*)>|\(((?:[^)\\]|\\.)*)\)|(-?\d+\.?\d*)/g)) { if (part[3] && +part[3] < -200) text += ' '; else if (part[1] != null) text += dec(part[1], null); else if (part[2] != null) text += dec(null, part[2]); } }
      else if (tok[3] != null) text += dec(tok[3], null);
      else if (tok[4] != null) text += dec(null, tok[4]);
    }
  }
  console.log(`\n=== page ${pn} ===\n` + text.replace(/[ \t]+/g, ' ').replace(/\n\s*\n+/g, '\n'));
}
