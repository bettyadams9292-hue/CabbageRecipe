// Trial streets for one district: streets (B rules), plots and footprints, drawn beside a real sample square at the
// same scale, with the A measurements of both.   node trial.mjs <districtId> <pattern> <sampleId> <out.png> [out.json]
import { readFileSync, writeFileSync } from 'node:fs';
process.argv[1] = process.argv[1] || '';
const ARGS = process.argv.slice(2);
process.argv.splice(1, 1, 'x');   // keep structure.mjs from running its own drawing
const S = await import('./structure.mjs');
const { layDistrict, cutPlots, inPoly, lineDist, densify, centroid } = await import('./fabric.mjs');
const { buildGraph } = await import('./graph.mjs');
const M = await import('./measure.mjs');
const { Canvas, text } = await import('./raster.mjs');
const [id, pattern, sampleId, outPng, outJson] = ARGS;
const SCR = 'C:/Users/Derek/AppData/Local/Temp/claude/s/277570337850/scratchpad/osm/';
const PROFILES = {
  garden: { carriageway: 5.8, footway: 2.0, plotW: [5.5, 7], plotD: [24, 30], setback: [2, 4], house: [1.0, 9], terrace: true },
  terraces: { carriageway: 5.0, footway: 1.8, plotW: [4.3, 5.2], plotD: [11, 14], setback: [0, 0.5], house: [1.0, 8], terrace: true },
  interwar: { carriageway: 5.5, footway: 1.8, plotW: [6.5, 8], plotD: [30, 40], setback: [5, 7], house: [0.82, 8.5], semi: true, gap: 3.2 },
  postwar: { carriageway: 5.5, footway: 1.8, plotW: [5, 7], plotD: [24, 30], setback: [4, 6], house: [1.0, 8.5], terrace: true },
  modern: { carriageway: 5.5, footway: 1.8, plotW: [8, 12], plotD: [25, 32], setback: [5, 7], house: [0.7, 9], gap: 2.5 },
};

const d = S.DISTRICTS.find((x) => x.id === id);
const oldRoads = [...S.OLD_ROADS, ...S.LATER_ROADS];
// Streets keep out of open land, water and the game streets' land.
const run = S.layRun().filter((r) => r.id);
const streetLand = run.map((r) => { const u = [(r.to[0] - r.from[0]) / r.L, (r.to[1] - r.from[1]) / r.L], n = [-u[1], u[0]], h = r.c + 20; return [[r.from[0] + n[0] * h, r.from[1] + n[1] * h], [r.to[0] + n[0] * h, r.to[1] + n[1] * h], [r.to[0] - n[0] * h, r.to[1] - n[1] * h], [r.from[0] - n[0] * h, r.from[1] - n[1] * h]]; });
const canalBand = []; for (let i = 1; i < S.CANAL.length; i++) { const a = S.CANAL[i - 1], b = S.CANAL[i], dx = b[0] - a[0], dz = b[1] - a[1], l = Math.hypot(dx, dz), n = [-dz / l * 12, dx / l * 12]; canalBand.push([[a[0] + n[0], a[1] + n[1]], [b[0] + n[0], b[1] + n[1]], [b[0] - n[0], b[1] - n[1]], [a[0] - n[0], a[1] - n[1]]]); }
const blocked = [...S.OPEN.map((o) => o.pts), ...streetLand, ...canalBand];
const local = layDistrict(d, oldRoads, pattern, blocked);
// The roads round it (old roads clipped to a margin round the district) bound its plots and join its streets.
const near = (p) => d.pts.some((q, k) => lineDist(p, [q, d.pts[(k + 1) % d.pts.length]]) < 60) || inPoly(p, d.pts);
const frame = oldRoads.map((r) => ({ pts: densify(r.pts, 6).filter(near), cls: r.cls })).filter((r) => r.pts.length > 1);
const lines = [...frame.map((r) => ({ pts: r.pts, attrs: { cls: r.cls, frame: true } })), ...local.roads.map((r) => ({ pts: r.pts, attrs: { cls: r.cls, close: !!r.close } }))];
const graph = buildGraph(lines.map((l) => ({ pts: l.pts.map((p) => [...p]), attrs: l.attrs })), { prune: false, reach: true, reachDist: 90 });
const streets = graph.edges.filter((e) => !e.frame);
const prof = PROFILES[pattern];
const plots = cutPlots(streets.filter((e) => e.cls !== 'Footpath'), prof, d.pts, id, blocked.slice(0, S.OPEN.length));

// ---- measure: our district as an OSM-like extract, on a 500 m square at its middle (or smaller to stay inside it)
const c = centroid(d.pts);
const lat0 = 55, lon0 = -1.5, kx = 111320 * Math.cos(lat0 * Math.PI / 180), kz = 110540;
const LL = (p) => ({ lat: lat0 + (p[1] - c[1]) / kz, lon: lon0 + (p[0] - c[0]) / kx });
let nid = 1e9; const nodeId = new Map(graph.nodes.map((n) => [n.id, n.id + 1]));
const OSM_H = { Main: 'primary', Avenue: 'tertiary', Residential: 'residential', Close: 'residential', Shopping: 'residential', Service: 'service', BackLane: 'service', Footpath: 'footway' };
const byLine = new Map(); for (const e of graph.edges) { if (!byLine.has(e.line)) byLine.set(e.line, []); byLine.get(e.line).push(e); }
const elements = [];
for (const es of byLine.values()) {
  // Chain this line's pieces end to end (they share nodes).
  const left = [...es]; let chain = [left.shift()];
  while (left.length) { const last = chain[chain.length - 1], first = chain[0]; let k = left.findIndex((e) => e.from === last.to || e.to === last.to); if (k >= 0) { let e = left.splice(k, 1)[0]; if (e.to === last.to) e = { ...e, from: e.to, to: e.from, pts: [...e.pts].reverse() }; chain.push(e); continue; } k = left.findIndex((e) => e.to === first.from || e.from === first.from); if (k >= 0) { let e = left.splice(k, 1)[0]; if (e.from === first.from) e = { ...e, from: e.to, to: e.from, pts: [...e.pts].reverse() }; chain.unshift(e); continue; } break; }
  const pts = [], nodes = [];
  chain.forEach((e, j) => e.pts.forEach((p, i) => { if (j > 0 && i === 0) return; pts.push(p); nodes.push(i === 0 ? nodeId.get(e.from) : i === e.pts.length - 1 ? nodeId.get(e.to) : nid++); }));
  const e0 = chain[0];
  elements.push({ type: 'way', id: elements.length + 1, tags: { highway: OSM_H[e0.cls] || 'residential', ...(e0.cls === 'BackLane' ? { service: 'alley' } : {}) }, nodes, geometry: pts.map(LL) });
  if (left.length) for (const e of left) elements.push({ type: 'way', id: elements.length + 1, tags: { highway: OSM_H[e.cls] || 'residential' }, nodes: e.pts.map((p, i) => i === 0 ? nodeId.get(e.from) : i === e.pts.length - 1 ? nodeId.get(e.to) : nid++), geometry: e.pts.map(LL) });
}
M.setData('plan:' + id, { elements });
const half = 250;   // the same 500 m square as the real samples, centred on the district (its edges take in the roads round it)
// Measured inside the district only (its own area), so land outside it doesn't dilute the figures.
const mine = M.measure({ id: id, type: pattern, place: 'Brack', file: 'plan:' + id, lat: lat0, lon: lon0, half, mask: d.pts.map((p) => [p[0] - c[0], p[1] - c[1]]) });
const samples = JSON.parse(readFileSync(SCR + 'samples.json'));
const sample = samples.find((s) => s.id === sampleId);
const real = M.measure({ ...sample, file: SCR + sample.file });
const strip = ({ _ways, _ends, _rails, _water, _half, ...r }) => r;
const row = (r) => [r.junctionsPerKm2, r.tShare, r.crossShare, r.staggered, r.deadEndsPerKm2, r.junctionSpacingMedian, r.runMedian + '/' + r.runP90, r.gridShare, r.bearingEntropy, r.streetMPerHa, r.alleyMPerHa, r.blockLengthMedian + 'x' + r.blockDepthMedian];
console.log('metric      junc/km2 T X stag ends/km2 spacing run grid H m/ha lane/ha block');
console.log('ours  ', row(strip(mine)).join(' | '), ' (square ' + 2 * half + ' m)');
console.log('real  ', row(strip(real)).join(' | '));
// Plot statistics.
const ha = (2 * half) ** 2 / 10000;
const inSq = plots.filter((p) => inPoly(p.front, d.pts));
const distA = (() => { let A = 0; const q = d.pts; for (let i = 0, j = q.length - 1; i < q.length; j = i++) A += q[j][0] * q[i][1] - q[i][0] * q[j][1]; return Math.abs(A / 2) / 10000; })();
console.log('plots', plots.length, 'in district', inSq.length, 'district', distA.toFixed(1), 'ha →', (inSq.length / distA).toFixed(0), 'dwellings/ha (gross, incl. streets and open land)');
if (outJson) writeFileSync(outJson, JSON.stringify({ id, pattern, mine: strip(mine), real: strip(real), plots: plots.length, dph: inSq.length / distA }));

// ---- drawing: ours (left) and the real sample (right), both 500 m squares, 1.6 px per metre
const PX = 1.6, SQ = 500, W = Math.round(SQ * PX * 2 + 90), H = Math.round(SQ * PX + 140);
const cv = new Canvas(W, H, [255, 255, 255]);
function panel(ox, oy, centre, draw) {
  // Clip drawing to the panel.
  const base = cv.set.bind(cv), x1c = ox + SQ * PX, y1c = oy + SQ * PX;
  cv.set = (x, y, c, a) => { if (x >= ox && x < x1c && y >= oy && y < y1c) base(x, y, c, a); };
  const P = (p) => [ox + (p[0] - centre[0] + SQ / 2) * PX, oy + (centre[1] - p[1] + SQ / 2) * PX];
  cv.poly([[ox, oy], [ox + SQ * PX, oy], [ox + SQ * PX, oy + SQ * PX], [ox, oy + SQ * PX]], [244, 241, 232]);
  draw(P);
  cv.set = base;
  if (false) {
  const x1 = ox + SQ * PX, y1 = oy + SQ * PX, gap = 15;
  cv.poly([[ox - gap, 0], [x1 + gap, 0], [x1 + gap, oy], [ox - gap, oy]], [255, 255, 255]);
  cv.poly([[ox - gap, y1], [x1 + gap, y1], [x1 + gap, H], [ox - gap, H]], [255, 255, 255]);
  cv.poly([[ox - gap, oy], [ox, oy], [ox, y1], [ox - gap, y1]], [255, 255, 255]);
  cv.poly([[x1, oy], [x1 + gap, oy], [x1 + gap, y1], [x1, y1]], [255, 255, 255]);
  }
}
const W_ = { Main: 9, Avenue: 7, Residential: prof.carriageway, Close: 4.8, Shopping: 6.5, Service: 6, BackLane: 3.2, Footpath: 1.5 };
const drawOurs = () => panel(30, 50, c, (P) => {
  cv.poly(d.pts.map(P), [236, 226, 210]);
  for (const o of [...S.OPEN, ...local.open]) cv.poly(o.pts.map(P), [170, 205, 150]);
  for (const p of plots) cv.poly(p.outline.map(P), [222, 234, 206]);
  for (const p of plots) { cv.polyline([...p.outline, p.outline[0]].map(P), 1, [160, 170, 150]); }
  for (const p of plots) if (p.footprint) cv.poly(p.footprint.map(P), [176, 96, 76]);
  for (const b of canalBand) cv.poly(b.map(P), [150, 190, 215]);
  for (const e of graph.edges) cv.polyline(e.pts.map(P), Math.max(1.2, (W_[e.cls] || 5) * PX), e.cls === 'BackLane' ? [205, 70, 50] : e.cls === 'Footpath' ? [180, 130, 80] : [70, 70, 75]);
});
const bld = (() => { try { return JSON.parse(readFileSync(SCR + 'bld_' + sampleId + '.json')).elements; } catch { return []; } })();
const drawReal = () => panel(60 + SQ * PX, 50, [0, 0], (P) => {
  const k2x = 111320 * Math.cos(sample.lat * Math.PI / 180);
  const Q = (g) => P([(g.lon - sample.lon) * k2x, (g.lat - sample.lat) * kz]);
  for (const b of bld) if (b.geometry) cv.poly(b.geometry.map(Q), [176, 96, 76]);
  for (const w of real._ways) {
    const wd = w.kind === 'street' ? 5.5 : w.kind === 'alley' ? 3.2 : w.kind === 'service' ? 4 : 1.5;
    const col = w.kind === 'alley' ? [205, 70, 50] : w.kind === 'foot' ? [180, 130, 80] : w.kind === 'service' ? [140, 140, 140] : [70, 70, 75];
    cv.polyline(w.pts.map((p) => P(p)), wd * PX, col);
  }
});
drawReal(); drawOurs();
text(cv, `BRACK ${d.name.toUpperCase()} (TRIAL, ${pattern.toUpperCase()})`, 30, 14, [0, 0, 0], 3);
text(cv, `REAL SAMPLE ${sampleId} ${sample.type.toUpperCase()} (${sample.place.toUpperCase()})`, 60 + SQ * PX, 14, [0, 0, 0], 3);
for (const ox of [30, 60 + SQ * PX]) { cv.line([ox, 50 + SQ * PX + 16], [ox + 100 * PX, 50 + SQ * PX + 16], 4, [0, 0, 0]); text(cv, '100 M', ox + 100 * PX + 8, 50 + SQ * PX + 10, [0, 0, 0], 2); }
text(cv, 'BOTH 500 X 500 M AT ONE SCALE. RIGHT: STREETS AND BUILDINGS (C) OPENSTREETMAP CONTRIBUTORS, ODBL', 30, H - 40, [60, 60, 60], 2);
cv.save(outPng);
if (process.env.DEBUG) {
  const ln = graph.edges.filter((e) => e.cls === 'BackLane'), st = graph.edges.filter((e) => e.cls !== 'BackLane' && e.cls !== 'Footpath');
  for (const p of plots.slice(0, 6)) { if (!p.footprint) continue; const fc = centroid(p.footprint); console.log('fp centre to street', Math.min(...st.map((e) => lineDist(fc, e.pts))).toFixed(1), 'to lane', Math.min(...ln.map((e) => lineDist(fc, e.pts))).toFixed(1), 'front→street', Math.min(...st.map((e) => lineDist(p.front, e.pts))).toFixed(1), 'depth', p.depth.toFixed(1)); }
}
