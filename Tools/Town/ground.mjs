// The land that isn't road or plot: what each metre of it is, what stands on it, and what it's fenced with.
import { add, sub, mul, dot, len, norm, left, lerp, rng, atS, cumul, segDist, inPoly, bbox, area, densify, nearestOn } from './geo.mjs';
import { RIVER, CANAL, RAIL, BURN, corridor } from './skeleton.mjs';
import { OPEN, BEHIND } from './streets.mjs';
import { half } from './network.mjs';
import { H, P } from './houses.mjs';
import { I, trim } from './detail.mjs';
/** Kinds of land, in the order Unity knows them. */
export const KIND = ['none', 'field', 'green', 'park', 'allotments', 'carpark', 'yard', 'service', 'garages', 'canalside', 'riverside', 'railside', 'wood', 'school', 'cemetery', 'pitch', 'quay', 'common', 'dene', 'water', 'rail', 'churchyard', 'gap', 'alley', 'verge', 'game'];
const id = (k) => KIND.indexOf(k);
export const GX = -1520, GZ = -700, GW = 2950, GH = 1600;

export function ground(net, ps, land, det) {
  const g = new Uint8Array(GW * GH), free = new Uint8Array(GW * GH), P0 = (q) => [GX + (q % GW) + 0.5, GZ + Math.floor(q / GW) + 0.5], q0 = (p) => { const i = Math.floor(p[0] - GX), j = Math.floor(p[1] - GZ); return i < 0 || j < 0 || i >= GW || j >= GH ? -1 : j * GW + i; };
  const yards = net.game.streets.map((s) => corridor(s, -0.7));   // the ragged edge of this lies under the yard walls (StreetBacks.cs)
  for (let q = 0; q < g.length; q++) { const p = P0(q), o = land.ownAt(p); if (o === -1 || o === -2 || o === -4) g[q] = id('water'); else if (o === -3) g[q] = id('rail'); else if (o <= -300) { if (inPoly(p, yards[-300 - o])) g[q] = id('game'); else free[q] = 1; } else if (o <= -100) g[q] = id(OPEN[-100 - o].k); else if (o === 0 && land.roadAt(p) > 0 && land.laneAt(p) > 0) free[q] = 1; }
  // Canal and burn: open land either side of the water, not water the width of the band.
  const bank = (pts, w, k) => { const s = cumul(pts); for (let q = 0; q < g.length; q++) if (g[q] === id('water')) { const p = P0(q); if (land.ownAt(p) === (pts === CANAL ? -2 : -4) && nearestOn(pts, p).d > w) g[q] = id(k); } }; bank(CANAL, 5, 'canalside'); bank(BURN, 2.2, 'dene');
  // Patches, joined only where they're at least 3 m wide.
  const open = new Uint8Array(g.length); for (let q = GW + 1; q < g.length - GW - 1; q++) open[q] = free[q] && free[q - 1] && free[q + 1] && free[q - GW] && free[q + GW] ? 1 : 0;
  const lab = new Int32Array(g.length), patches = [];
  for (let q = 0; q < g.length; q++) if (open[q] && !lab[q]) { const st = [q], c = { id: patches.length + 1, cells: [] }; lab[q] = c.id; while (st.length) { const k = st.pop(); c.cells.push(k); for (const m of [k - 1, k + 1, k - GW, k + GW]) if (open[m] && !lab[m]) { lab[m] = c.id; st.push(m); } } patches.push(c); }
  const roadish = (p) => land.roadAt(p);
  for (const c of patches) {
    c.a = c.cells.length; let x = 0, z = 0, edge = 0, best = 0, road = 0; const step = Math.max(1, Math.floor(c.cells.length / 400)); c.near = {}; let rail = 0, canal = 0, river = 0, burn = 0, n = 0;
    for (let k = 0; k < c.cells.length; k += step) { const p = P0(c.cells[k]); n++; x += p[0]; z += p[1]; if (p[0] < -1430 || p[0] > 1395 || p[1] > 790 || p[1] < -640) edge++; if (nearestOn(RAIL, p).d < 28) rail++; if (nearestOn(CANAL, p).d < 32) canal++; if (nearestOn(BURN, p).d < 60) burn++; if (land.roadAt(p) < 6) road++; if (p[1] < -545) river++;
      for (const d of [[6, 0], [-6, 0], [0, 6], [0, -6], [14, 0], [-14, 0], [0, 14], [0, -14]]) { const o = det.plotAt(add(p, d)); if (o) c.near[o.prof] = (c.near[o.prof] || 0) + 1; else { const w = land.ownAt(add(p, d)); if (w <= -300) c.near.game = (c.near.game || 0) + 1; else if (w <= -100) c.touch = -100 - w; } } }
    c.c = [x / n, z / n]; const N = (...k) => k.reduce((s, q) => s + (c.near[q] || 0), 0), shops = N('shops', 'highstreet', 'offices', 'game'), work = N('works', 'workshops'), homes = N('terrace', 'victorian', 'edwardian', 'pitrow', 'council', 'postwar', 'interwar', 'villa', 'modern');
    const named = BEHIND.find((b) => { const q = q0([b[2], b[3]]); if (q < 0) return false; for (let dx = -6; dx <= 6; dx += 2) for (let dz = -6; dz <= 6; dz += 2) if (lab[q + dx + dz * GW] === c.id) return true; return false; });
    c.kind = named ? named[1] : c.a > 26000 || edge / n > 0.12 || c.c[0] > 1296 ? 'field' : rail / n > 0.5 ? 'railside' : river / n > 0.6 ? 'riverside' : canal / n > 0.55 ? 'canalside' : burn / n > 0.6 ? 'dene' : c.touch !== undefined && ['park', 'common', 'cemetery', 'churchyard', 'school', 'carpark'].includes(OPEN[c.touch].k) && N('game') === 0 && c.a > 300 ? OPEN[c.touch].k
      : c.a < 160 ? (road / n > 0.3 ? 'verge' : 'gap') : work > homes && work > shops ? 'yard' : shops > homes ? (c.a > 700 ? 'green' : 'service') : road / n > 0.35 ? 'verge' : c.a > 2600 ? 'green' : 'wood';
    c.name = named ? named[0] : null;
    for (const q of c.cells) g[q] = id(c.kind);
  }
  // Only a band along the river is still quay; what's behind it went back to rough land long ago.
  for (const c of patches.slice()) if (c.kind === 'quay') {
    const bank = RIVER.slice(0, 11), keep = [], rough = []; for (const q of c.cells) { const p = P0(q); (nearestOn(bank, p).d < 46 + 5 * Math.sin(p[0] / 23) + 3 * Math.sin(p[0] / 9) ? keep : rough).push(q); }
    if (rough.length < 500) continue; c.cells = keep; c.a = keep.length; const o = { id: patches.length + 1, cells: rough, a: rough.length, kind: 'common', name: 'Staithes Common', c: [0, 0], near: {} }; for (const q of rough) { g[q] = id('common'); lab[q] = o.id; o.c[0] += P0(q)[0] / rough.length; o.c[1] += P0(q)[1] / rough.length; } patches.push(o);
  }
  // A park or ground reaches the pavement: the leftover strip round it is its own.
  const grown = new Uint8Array(g.length); { let q = []; for (let i = 0; i < g.length; i++) { const o = land.ownAt(P0(i)); if (o <= -100 && o > -300 && land.roadAt(P0(i)) > 0) { grown[i] = -99 - o; q.push(i); } } for (let n = 0; n < 16; n++) { const nx = []; for (const i of q) for (const m of [i - 1, i + 1, i - GW, i + GW]) if (m >= 0 && m < g.length && !grown[m] && free[m] && !(lab[m] && patches[lab[m] - 1].name)) { grown[m] = grown[i]; g[m] = id(OPEN[grown[i] - 1].k); if (!lab[m]) lab[m] = -1; nx.push(m); } q = nx; } }
  for (const c of patches) { c.cells = c.cells.filter((q) => !grown[q]); c.a = c.cells.length; }
  // Slivers take the kind beside them; between terraces they're a paved alley.
  const sl = []; for (let q = 0; q < g.length; q++) if (free[q] && !lab[q]) sl.push(q);
  for (const q of sl) { const p = P0(q); let k = 0; for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1], [2, 0], [-2, 0], [0, 2], [0, -2]]) { const m = q + a + b * GW; if (m >= 0 && lab[m] > 0 && !grown[m]) { k = id(patches[lab[m] - 1].kind); break; } } if (!k) { let o = null; for (const d of [[1, 0], [-1, 0], [0, 1], [0, -1], [1.5, 1.5], [-1.5, -1.5]]) { o = det.plotAt(add(p, d)); if (o) break; } k = o && (P[o.prof].yard || H[o.model].shop) ? id('alley') : id(land.roadAt(p) < 1.5 ? 'verge' : 'gap'); } g[q] = k; }
  // Ground runs on under everything else, so nothing shows a hole at its edges.
  const under = g.slice(); { let q = []; for (let i = 0; i < under.length; i++) if (under[i]) q.push(i); for (let r = 0; r < 3; r++) { const nx = []; for (const i of q) for (const m of [i - 1, i + 1, i - GW, i + GW]) if (m >= 0 && m < under.length && !under[m] && under[i] !== id('water')) { under[m] = under[i]; nx.push(m); } q = nx; } }

  const { bounds, items, cars } = det, kindAt = (p) => { const q = q0(p); return q < 0 ? 'field' : KIND[g[q]]; };
  const yaw = (d) => Math.atan2(d[0], d[1]) * 180 / Math.PI;
  // ---- along every road, open land has an edge: hedge, rail, railing or wall by what it is.
  const EDGE = { field: ['hedge', 1.6], wood: ['rail', 1.1], railside: ['palisade', 2.1], canalside: ['dwarf', 1.1], riverside: ['rail', 1.1], park: ['dwarf', 1.1], green: ['knee', 0.45], common: ['rail', 1.1], dene: ['rail', 1.1], school: ['palisade', 1.9], allotments: ['chain', 1.8], cemetery: ['wall', 1.4], churchyard: ['stone', 1.1], pitch: ['chain', 1.8], carpark: ['knee', 0.45], yard: ['palisade', 2.1], service: ['wall', 1.9] };
  const lanesAt = (p) => land.laneAt(p) < 0.5, edges = [];
  for (const s of net.S) if (!['Game', 'BackLane', 'Footpath'].includes(s.cls)) for (const side of [1, -1]) {
    let run = null; const L = s.cs[s.cs.length - 1], off = half(s) + 0.3, end = () => { if (run && len(sub(run.b, run.a)) > 1.2) edges.push(run); run = null; };
    for (let t = 0; t <= L; t += 1) { const q = atS(s.line, s.cs, t), n = mul(left(q.d), side), p = add(q.p, mul(n, off)), k = kindAt(add(q.p, mul(n, off + 1.0))), e = EDGE[k], bad = !e || land.roadAt(p) < 0.12 || lanesAt(p) || det.plotAt(p) || ['water', 'rail'].includes(kindAt(add(q.p, mul(n, off + 0.4))));
      if (bad) { end(); continue; } if (run && (run.k !== k || dot(run.d, q.d) < 0.9995)) { const l = run.b; end(); run = { k, kind: e[0], h: e[1], a: l, b: p, d: q.d, s: s.i }; } if (!run) run = { k, kind: e[0], h: e[1], a: p, b: p, d: q.d, s: s.i }; run.b = p; }
    end();
  }
  for (const e of trim(edges, (q) => land.roadAt(q) > 0.05)) bounds.push({ kind: e.kind, h: e.h, a: e.a, b: e.b, p: -1 });
  // ---- bridges: a parapet each side wherever a road goes over water or the railway is beside it.
  const water = (p) => { const o = land.ownAt(p); return (o === -2 && nearestOn(CANAL, p).d < 6) || (o === -4 && nearestOn(BURN, p).d < 3); };
  const overWater = (line, off, h) => { const cs = cumul(line), L = cs[cs.length - 1]; for (const side of [1, -1]) { let a = null, b = null; for (let t = 0; t <= L + 1; t += 1) { const q = atS(line, cs, t), n = mul(left(q.d), side), p = add(q.p, mul(n, off)), w = t <= L && (nearestOn(CANAL, p).d < 9 || nearestOn(BURN, p).d < 6); if (w) { a = a || p; b = p; } else if (a) { if (len(sub(a, b)) > 3) bounds.push({ kind: 'parapet', h, a, b, p: -2 }); a = null; } } } };
  for (const s of net.S) if (s.cls !== 'Footpath' && s.cls !== 'Game') overWater(s.line, half(s) + 0.05, 1.15);

  // ---- what grows: spaced, uneven, off paths, gates and sight lines.
  const r = rng('green'), clear = (p, m) => land.roadAt(p) > m && land.laneAt(p) > 1 && land.ownAt(p) >= -299;
  const near = new Map(), put = (m, p, s, gap) => { const kx = Math.floor(p[0] / 12), kz = Math.floor(p[1] / 12); for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) for (const o of near.get(`${kx + a},${kz + b}`) || []) if (len(sub(o.p, p)) < (o.gap + gap) / 2) return false; const k = `${kx},${kz}`; if (!near.has(k)) near.set(k, []); near.get(k).push({ p, gap }); items.push({ m, at: p, yaw: r() * 360, s, p: -1 }); return true; };
  const TREES = [I.big, I.tree1, I.tree2, I.tree2, I.big], pick = (a) => a[Math.floor(r() * a.length)];
  const DENS = { wood: [0.018, 5.5, 0.4], dene: [0.013, 6, 0.45], green: [0.0035, 11, 0.2], verge: [0.006, 9, 0.3], common: [0.0016, 9, 0.55], canalside: [0.004, 9, 0.5], riverside: [0.003, 9, 0.6], railside: [0.008, 5, 0.75], field: [0.00035, 14, 0.2], park: [0, 9, 0], churchyard: [0.005, 9, 0.25], cemetery: [0.0028, 12, 0.2] };
  for (let q = 0; q < g.length; q++) { const d = DENS[KIND[g[q]]]; if (!d || r() > d[0]) continue; const p = P0(q); if (!clear(p, 2.6)) continue; if (det.plotAt(add(p, [1.6, 0])) || det.plotAt(add(p, [-1.6, 0])) || det.plotAt(add(p, [0, 1.6])) || det.plotAt(add(p, [0, -1.6])) || ['water', 'rail'].includes(kindAt(add(p, [2, 0]))) || ['water', 'rail'].includes(kindAt(add(p, [-2, 0]))) || kindAt(add(p, [0, 2])) === 'water' || kindAt(add(p, [0, -2])) === 'water') continue;
    if (r() < d[2]) put(['wood', 'dene', 'railside', 'canalside', 'riverside', 'common', 'field'].includes(KIND[g[q]]) ? 'bramble' : I.shrub, p, 0.8 + r() * 0.9, 2.4); else { const m = pick(TREES), room = land.roadAt(p) > 6; put(room ? m : I.tree1, p, 0.75 + r() * 0.45, d[1]); } }
  return { g, under, grown, patches, edges, kindAt };
}
