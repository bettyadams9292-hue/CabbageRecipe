// Blind comparison: one square of a hand-drawn district beside two real samples, same scale, same style, no labels,
// in a shuffled order. The key goes to a separate file, so the picture can be judged before looking.
//   node blind.mjs <district> <cx,cz> <sampleA> <sampleB> <out.png> [seed]
import { readFileSync, writeFileSync } from 'node:fs';
import { network, plots } from './hand.mjs';
import { rng } from './fabric.mjs';
const S = await import('./structure.mjs');
const M = await import('./measure.mjs');
const { Canvas, text } = await import('./raster.mjs');
const [id, at, sa, sb, outPng, seed = 'blind'] = process.argv.slice(2);
const [cx, cz] = at.split(',').map(Number);
const SCR = 'C:/Users/Derek/AppData/Local/Temp/claude/s/277570337850/scratchpad/osm/';
const H = (await import(`./hand/${id}.mjs`)).default;
const net = network(H.streets);
const add = (a, b) => [a[0] + b[0], a[1] + b[1]], sub = (a, b) => [a[0] - b[0], a[1] - b[1]], mul = (a, k) => [a[0] * k, a[1] * k];
const band = []; for (let i = 1; i < S.CANAL.length; i++) { const a = S.CANAL[i - 1], b = S.CANAL[i], d = sub(b, a), l = Math.hypot(...d), n = [-d[1] / l * 16, d[0] / l * 16]; band.push([add(a, n), add(b, n), sub(b, n), sub(a, n)]); }
const ps = plots(net, { mask: H.mask, open: [...(H.open || []), ...S.OPEN.map((o) => o.pts), ...band, ...(H.buildings || []).map((x) => x.pad || x.pts)], seed: id, profile: H.profile });
const ours = { ways: net.S.map((s) => ({ pts: s.line.map((p) => [p[0] - cx, p[1] - cz]), foot: s.cls === 'Footpath' })), blds: [...ps.filter((p) => p.footprint).map((p) => p.footprint), ...(H.buildings || []).map((b) => b.pts)].map((f) => f.map((p) => [p[0] - cx, p[1] - cz])) };
function real(sid) {
  const sample = JSON.parse(readFileSync(SCR + 'samples.json')).find((s) => s.id === sid);
  const m = M.measure({ ...sample, file: SCR + sample.file });
  const kx = 111320 * Math.cos(sample.lat * Math.PI / 180), kz = 110540;
  const bl = JSON.parse(readFileSync(SCR + 'bld_' + sid + '.json')).elements.filter((b) => b.geometry).map((b) => b.geometry.map((g) => [(g.lon - sample.lon) * kx, (g.lat - sample.lat) * kz]));
  return { ways: m._ways.filter((w) => w.kind !== 'service' || true).map((w) => ({ pts: w.pts, foot: w.kind === 'foot' })), blds: bl };
}
const panels = [{ k: 'ours', d: ours }, { k: sa, d: real(sa) }, { k: sb, d: real(sb) }];
const r = rng(seed); for (let i = panels.length - 1; i > 0; i--) { const j = Math.floor(r() * (i + 1)); [panels[i], panels[j]] = [panels[j], panels[i]]; }
const PX = 1.6, SQ = Number(process.env.SQ || 500), G = 30, W = Math.round(3 * SQ * PX + 4 * G), Hh = Math.round(SQ * PX + 2 * G + 20);
const cv = new Canvas(W, Hh, [255, 255, 255]);
panels.forEach((pn, i) => {
  const ox = G + i * (SQ * PX + G), oy = G + 20;
  const P = (p) => [ox + (p[0] + SQ / 2) * PX, oy + (SQ / 2 - p[1]) * PX];
  const base = cv.set.bind(cv), x1 = ox + SQ * PX, y1 = oy + SQ * PX;
  cv.set = (x, y, c, a) => { if (x >= ox && x < x1 && y >= oy && y < y1) base(x, y, c, a); };
  cv.poly([[ox, oy], [x1, oy], [x1, y1], [ox, y1]], [244, 241, 232]);
  for (const b of pn.d.blds) cv.poly(b.map(P), [176, 96, 76]);
  for (const w of pn.d.ways) cv.polyline(w.pts.map(P), w.foot ? 1.5 : 5.5 * PX, w.foot ? [180, 130, 80] : [70, 70, 75]);
  cv.set = base;
  text(cv, String.fromCharCode(65 + i), ox, 6, [0, 0, 0], 3);
});
cv.save(outPng);
writeFileSync(outPng.replace(/\.png$/, '.key.json'), JSON.stringify(panels.map((p, i) => [String.fromCharCode(65 + i), p.k])));
console.log('saved; key in', outPng.replace(/\.png$/, '.key.json'));
