// Street-network measurements of 500 m samples from OpenStreetMap extracts (Overpass "out geom", cached).
// node measure.mjs samples.json out.json out.png
import { readFileSync, writeFileSync } from 'node:fs';
import { Canvas, text } from './raster.mjs';

const samples = process.argv[2] && process.argv[2].endsWith('.json') && import.meta.url.endsWith('measure.mjs') && process.argv[1].endsWith('measure.mjs') ? JSON.parse(readFileSync(process.argv[2])) : null;
const cache = {};
const STREET = new Set(['primary', 'primary_link', 'secondary', 'secondary_link', 'tertiary', 'tertiary_link', 'trunk', 'trunk_link', 'residential', 'unclassified', 'living_street']);
const FOOT = new Set(['footway', 'path', 'pedestrian', 'cycleway', 'steps', 'bridleway']);

export function setData(key, d) { cache[key] = d; }
function load(file) {
  if (cache[file]) return cache[file];
  const d = JSON.parse(readFileSync(file));
  return (cache[file] = d);
}

export function measure(s) {
  const d = load(s.file);
  const lat0 = s.lat, lon0 = s.lon, half = s.half ?? 250;
  const kx = 111320 * Math.cos(lat0 * Math.PI / 180), kz = 110540;
  const P = (g) => [(g.lon - lon0) * kx, (g.lat - lat0) * kz];
  const inMask = (p) => { if (!s.mask) return true; let c = false; const poly = s.mask; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const [xi, yi] = poly[i], [xj, yj] = poly[j]; if ((yi > p[1]) !== (yj > p[1]) && p[0] < ((xj - xi) * (p[1] - yi)) / (yj - yi) + xi) c = !c; } return c; };
  const inside = (p, m = 0) => Math.abs(p[0]) <= half - m && Math.abs(p[1]) <= half - m && (m < 0 || inMask(p));
  const coords = new Map();
  const ways = [];
  for (const e of d.elements) {
    if (e.type !== 'way' || !e.tags || !e.geometry) continue;
    const h = e.tags.highway; if (!h) continue;
    const pts = e.geometry.map(P);
    if (!pts.some((p) => inside(p, -60))) continue;
    e.nodes.forEach((id, i) => coords.set(id, pts[i]));
    const kind = STREET.has(h) ? 'street' : h === 'service' ? (e.tags.service === 'alley' ? 'alley' : 'service') : FOOT.has(h) ? 'foot' : 'other';
    ways.push({ id: e.id, kind, h, name: e.tags.name, nodes: e.nodes, pts, rail: false });
  }
  const rails = d.elements.filter((e) => e.type === 'way' && e.tags && e.tags.railway && e.geometry).map((e) => e.geometry.map(P));
  const water = d.elements.filter((e) => e.type === 'way' && e.tags && (e.tags.waterway === 'riverbank' || (e.tags.natural === 'water' && /river|canal|dock|basin/.test(e.tags.water || ''))) && e.geometry).map((e) => e.geometry.map(P));
  // Degree over the street graph (streets + alleys count as roads for junctions; alleys separately reported).
  const deg = (kinds) => {
    const m = new Map();
    for (const w of ways) if (kinds.has(w.kind)) w.nodes.forEach((id, i) => { const inc = i === 0 || i === w.nodes.length - 1 ? 1 : 2; m.set(id, (m.get(id) || 0) + inc); });
    return m;
  };
  const dS = deg(new Set(['street'])), dR = deg(new Set(['street', 'service']));
  const len = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);
  // Clip-length inside the box.
  let streetLen = 0, alleyLen = 0, serviceLen = 0, footLen = 0;
  for (const w of ways) for (let i = 1; i < w.pts.length; i++) {
    const a = w.pts[i - 1], b = w.pts[i]; const m = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
    if (!inside(m)) continue; const l = len(a, b);
    if (w.kind === 'street') streetLen += l; else if (w.kind === 'alley') alleyLen += l; else if (w.kind === 'service') serviceLen += l; else if (w.kind === 'foot') footLen += l;
  }
  // Junctions (street graph) inside the box.
  let T = 0, X = 0, multi = 0, dead = 0, closes = 0, ends = [];
  const junctions = [];
  for (const [id, k] of dS) {
    const p = coords.get(id); if (!p || !inside(p, 25)) continue;
    if (k === 3) { T++; junctions.push(id); } else if (k === 4) { X++; junctions.push(id); } else if (k > 4) { multi++; junctions.push(id); }
    else if (k === 1) {
      // A street ending here: a dead end only if no service road or path carries on.
      // Every street end is a close/dead end for the count; 'dead' alone: nothing (not even a service road) carries on.
      const kAll = dR.get(id) || 0;
      closes++; ends.push(p);
      if (kAll <= 1) dead++;
    }
  }
  // Links between junctions/ends along streets: length and straightness; runs before a bend of > 20°.
  const isNode = (id) => { const k = dS.get(id) || 0; return k !== 2; };
  const links = [], runs = [];
  for (const w of ways) {
    if (w.kind !== 'street') continue;
    let acc = 0, start = 0;
    for (let i = 1; i < w.nodes.length; i++) {
      acc += len(w.pts[i - 1], w.pts[i]);
      if (isNode(w.nodes[i]) || i === w.nodes.length - 1) {
        const a = w.pts[start], b = w.pts[i], m = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
        if (inside(m) && acc > 3) links.push({ len: acc, straight: len(a, b) / acc, junctions: isNode(w.nodes[start]) && (dS.get(w.nodes[start]) || 0) >= 3 && (dS.get(w.nodes[i]) || 0) >= 3 });
        acc = 0; start = i;
      }
    }
    // Straight runs: heading within 20° of the run's first heading.
    let runLen = 0, h0 = null;
    for (let i = 1; i < w.pts.length; i++) {
      const a = w.pts[i - 1], b = w.pts[i], l = len(a, b); if (l < 0.5) continue;
      const h = Math.atan2(b[1] - a[1], b[0] - a[0]);
      if (h0 === null) { h0 = h; runLen = l; continue; }
      let dh = Math.abs(((h - h0 + Math.PI * 3) % (Math.PI * 2)) - Math.PI);
      if (dh > 20 * Math.PI / 180) { if (inside(a)) runs.push(runLen); h0 = h; runLen = l; } else runLen += l;
    }
    if (h0 !== null && inside(w.pts[w.pts.length - 1])) runs.push(runLen);
  }
  // Staggered junctions: two Ts within 40 m on the same way, side roads leaving on opposite sides.
  let staggered = 0;
  for (const w of ways) {
    if (w.kind !== 'street') continue;
    const tees = [];
    w.nodes.forEach((id, i) => { if (dS.get(id) === 3 && i > 0 && i < w.nodes.length - 1 && inside(coords.get(id), 25)) tees.push(i); });
    for (let k = 0; k + 1 < tees.length; k++) {
      const i = tees[k], j = tees[k + 1];
      let l = 0; for (let q = i + 1; q <= j; q++) l += len(w.pts[q - 1], w.pts[q]);
      if (l > 40) continue;
      const side = (idx) => {
        const id = w.nodes[idx], p = coords.get(id), dir = [w.pts[idx + 1][0] - w.pts[idx - 1][0], w.pts[idx + 1][1] - w.pts[idx - 1][1]];
        for (const v of ways) if (v !== w && v.kind === 'street') { const n = v.nodes.indexOf(id); if (n < 0) continue; const o = v.pts[n === 0 ? 1 : n - 1]; return Math.sign(dir[0] * (o[1] - p[1]) - dir[1] * (o[0] - p[0])); }
        return 0;
      };
      if (side(i) * side(j) < 0) staggered++;
    }
  }
  // Direction spread: length-weighted bearings mod 180 in 10° bins; "grid share" = length within ±10° of the
  // dominant bearing or its perpendicular; entropy in bits (0 = one direction, 4.17 = uniform over 18 bins).
  const bins = new Array(18).fill(0);
  for (const w of ways) if (w.kind === 'street' || w.kind === 'alley') for (let i = 1; i < w.pts.length; i++) {
    const a = w.pts[i - 1], b = w.pts[i]; if (!inside([(a[0] + b[0]) / 2, (a[1] + b[1]) / 2])) continue;
    let deg = Math.atan2(b[1] - a[1], b[0] - a[0]) * 180 / Math.PI; deg = ((deg % 180) + 180) % 180;
    bins[Math.floor(deg / 10) % 18] += len(a, b);
  }
  const tot = bins.reduce((a, b) => a + b, 0) || 1;
  let dom = 0; bins.forEach((v, i) => { if (v > bins[dom]) dom = i; });
  const near = (i) => bins[(i + 18) % 18];
  const gridShare = (near(dom - 1) / 2 + near(dom) + near(dom + 1) / 2 + near(dom + 8) / 2 + near(dom + 9) + near(dom + 10) / 2) / tot;
  const entropy = -bins.reduce((a, v) => a + (v > 0 ? (v / tot) * Math.log2(v / tot) : 0), 0);
  // Blocks: faces of the street graph (streets only), by angle-sorted traversal; inside-box faces only.
  const adj = new Map();
  for (const w of ways) if (w.kind === 'street') for (let i = 1; i < w.nodes.length; i++) {
    const a = w.nodes[i - 1], b = w.nodes[i]; if (a === b) continue;
    if (!adj.has(a)) adj.set(a, new Set()); if (!adj.has(b)) adj.set(b, new Set());
    adj.get(a).add(b); adj.get(b).add(a);
  }
  const sorted = new Map();
  for (const [a, set] of adj) { const pa = coords.get(a); sorted.set(a, [...set].sort((x, y) => { const px = coords.get(x), py = coords.get(y); return Math.atan2(px[1] - pa[1], px[0] - pa[0]) - Math.atan2(py[1] - pa[1], py[0] - pa[0]); })); }
  const usedHE = new Set(), blocks = [];
  for (const [a, list] of sorted) for (const b of list) {
    const key0 = a + '>' + b; if (usedHE.has(key0)) continue;
    const poly = []; let u = a, v = b, guard = 0, ok = true;
    while (guard++ < 2000) {
      const key = u + '>' + v; if (usedHE.has(key)) { ok = key === key0; break; }
      usedHE.add(key); poly.push(coords.get(u));
      const lv = sorted.get(v); const k = lv.indexOf(u);
      const next = lv[(k - 1 + lv.length) % lv.length];
      u = v; v = next;
      if (u === a && v === b) break;
    }
    if (!ok || poly.length < 3) continue;
    let A = 0; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) A += poly[j][0] * poly[i][1] - poly[i][0] * poly[j][1];
    A /= 2;
    if (A <= 200 || A > 300000) continue;
    if (!poly.every((p) => inside(p, -20))) continue;
    // Oriented minimum bounding rectangle by edge directions.
    let best = null;
    for (let i = 0; i < poly.length; i++) {
      const p = poly[i], q = poly[(i + 1) % poly.length], ang = Math.atan2(q[1] - p[1], q[0] - p[0]);
      const c = Math.cos(ang), s2 = Math.sin(ang);
      let x0 = Infinity, x1 = -Infinity, y0 = Infinity, y1 = -Infinity;
      for (const r of poly) { const x = r[0] * c + r[1] * s2, y = -r[0] * s2 + r[1] * c; x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
      const area = (x1 - x0) * (y1 - y0);
      if (!best || area < best.area) best = { area, L: Math.max(x1 - x0, y1 - y0), D: Math.min(x1 - x0, y1 - y0) };
    }
    blocks.push({ area: A, L: best.L, D: best.D });
  }
  const med = (a) => { if (!a.length) return 0; const s = [...a].sort((x, y) => x - y); return s[Math.floor(s.length / 2)]; };
  const pct = (a, q) => { if (!a.length) return 0; const s = [...a].sort((x, y) => x - y); return s[Math.min(s.length - 1, Math.floor(s.length * q))]; };
  let maskA = 0; if (s.mask) { const poly = s.mask; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) maskA += poly[j][0] * poly[i][1] - poly[i][0] * poly[j][1]; maskA = Math.abs(maskA / 2); }
  const haArea = (s.mask ? maskA : (2 * half) * (2 * half)) / 10000;
  const J = T + X + multi;
  const jl = links.filter((l) => l.junctions).map((l) => l.len);
  // Footpath links: path ways that join the street network at a node.
  let footLinks = 0;
  for (const w of ways) if (w.kind === 'foot' && w.pts.some((p) => inside(p)) && w.nodes.some((id) => (dS.get(id) || 0) > 0)) footLinks++;
  return {
    id: s.id, type: s.type, place: s.place,
    junctionsPerKm2: +(J / (haArea / 100)).toFixed(0), tShare: +(T / Math.max(1, J)).toFixed(2), crossShare: +(X / Math.max(1, J)).toFixed(2), multi, staggered,
    deadEndsPerKm2: +(closes / (haArea / 100)).toFixed(0), blindEndsPerKm2: +(dead / (haArea / 100)).toFixed(0),
    junctionSpacingMedian: Math.round(med(jl)), junctionSpacingP25: Math.round(pct(jl, 0.25)), junctionSpacingP75: Math.round(pct(jl, 0.75)),
    linkStraightness: +med(links.map((l) => l.straight)).toFixed(3), runMedian: Math.round(med(runs)), runP90: Math.round(pct(runs, 0.9)),
    gridShare: +gridShare.toFixed(2), bearingEntropy: +entropy.toFixed(2),
    streetMPerHa: Math.round(streetLen / haArea), alleyMPerHa: Math.round(alleyLen / haArea), serviceMPerHa: Math.round(serviceLen / haArea), footMPerHa: Math.round(footLen / haArea), footLinks,
    blocks: blocks.length, blockLengthMedian: Math.round(med(blocks.map((b) => b.L))), blockDepthMedian: Math.round(med(blocks.map((b) => b.D))), blockAreaMedianHa: +(med(blocks.map((b) => b.area)) / 10000).toFixed(2),
    _ways: ways, _ends: ends, _rails: rails, _water: water, _half: half,
  };
}

// ------------------------------------------------------------------------------------------------ run
if (samples) {
const results = samples.map(measure);
writeFileSync(process.argv[3], JSON.stringify(results.map(({ _ways, _ends, _rails, _water, _half, ...r }) => r), null, 1));
// All samples drawn at one scale (1 px = 0.5 m), in a grid of 4.
const S = 1.0, cell = 520 * S, cols = 4, rows = Math.ceil(results.length / cols);
const cv = new Canvas(cols * cell, rows * (cell + 40), [255, 255, 255]);
results.forEach((r, k) => {
  const ox = (k % cols) * cell + 10, oy = Math.floor(k / cols) * (cell + 40) + 30;
  const half = r._half;
  const P = (p) => [ox + (p[0] + half) * S, oy + (half - p[1]) * S];
  // Clip to the sample square (Liang-Barsky per segment; Sutherland-Hodgman for areas).
  const clipSegs = (pts) => { const out = []; for (let i = 1; i < pts.length; i++) { let [x0, y0] = pts[i - 1], [x1, y1] = pts[i]; let t0 = 0, t1 = 1; const dx = x1 - x0, dy = y1 - y0; let ok = true; for (const [p, q] of [[-dx, x0 + half], [dx, half - x0], [-dy, y0 + half], [dy, half - y0]]) { if (p === 0) { if (q < 0) { ok = false; break; } continue; } const t = q / p; if (p < 0) { if (t > t1) { ok = false; break; } if (t > t0) t0 = t; } else { if (t < t0) { ok = false; break; } if (t < t1) t1 = t; } } if (ok) out.push([P([x0 + dx * t0, y0 + dy * t0]), P([x0 + dx * t1, y0 + dy * t1])]); } return out; };
  const clipPoly = (pts) => { let poly = pts; for (const [ax, sgn] of [[0, 1], [0, -1], [1, 1], [1, -1]]) { const inn = (p) => sgn * p[ax] <= half; const out = []; for (let i = 0; i < poly.length; i++) { const a = poly[i], b = poly[(i + 1) % poly.length]; if (inn(a)) out.push(a); if (inn(a) !== inn(b)) { const t = (sgn * half - a[ax]) / (b[ax] - a[ax]); out.push([a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]); } } poly = out; if (!poly.length) break; } return poly.map(P); };
  const clipLine = null;
  cv.poly([[ox, oy], [ox + 2 * half * S, oy], [ox + 2 * half * S, oy + 2 * half * S], [ox, oy + 2 * half * S]], [246, 244, 238]);
  for (const wpoly of r._water) { const c = clipPoly(wpoly); if (c.length > 2) cv.poly(c, [170, 200, 225]); }
  for (const rl of r._rails) for (const [a, b] of clipSegs(rl)) cv.line(a, b, 2, [120, 70, 70]);
  const W = { street: 5.5, alley: 2.2, service: 2.5, foot: 1, other: 1 };
  const C = { street: [30, 30, 30], alley: [205, 70, 50], service: [130, 130, 130], foot: [180, 130, 80], other: [180, 180, 180] };
  for (const kind of ['foot', 'service', 'alley', 'street']) for (const w of r._ways) if (w.kind === kind) for (const [a, b] of clipSegs(w.pts)) cv.line(a, b, W[kind] * S, C[kind]);
  for (const e of r._ends) cv.disc(P(e), 4, [0, 150, 0]);
  // Mask outside the sample square.
  cv.poly([[ox - 10, oy - 30], [ox + cell, oy - 30], [ox + cell, oy], [ox - 10, oy]], [255, 255, 255]);
  cv.poly([[ox - 10, oy + 2 * half * S], [ox + cell, oy + 2 * half * S], [ox + cell, oy + cell + 10], [ox - 10, oy + cell + 10]], [255, 255, 255]);
  cv.poly([[ox - 10, oy], [ox, oy], [ox, oy + 2 * half * S], [ox - 10, oy + 2 * half * S]], [255, 255, 255]);
  cv.poly([[ox + 2 * half * S, oy], [ox + cell, oy], [ox + cell, oy + 2 * half * S], [ox + 2 * half * S, oy + 2 * half * S]], [255, 255, 255]);
  text(cv, `${r.id} ${r.type}`, ox, oy - 24, [20, 20, 20], 2);
  cv.line([ox, oy + 2 * half * S + 6], [ox + 100 * S, oy + 2 * half * S + 6], 3, [0, 0, 0]);
});
text(cv, 'SAMPLES AT ONE SCALE - BAR 100 M - DATA OPENSTREETMAP CONTRIBUTORS ODBL', 10, rows * (cell + 40) - 22, [0, 0, 0], 2);
cv.save(process.argv[4]);
console.log(results.map(({ _ways, _ends, _rails, _water, _half, ...r }) => r));

}
