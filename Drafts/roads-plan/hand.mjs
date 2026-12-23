// Hand-drawn streets → what follows from them: junctions, blocks, plots, footprints; and the checks that must pass.
// The streets themselves are drawn by hand in hand/<district>.mjs (named polylines, world metres, x east z north).
// No generator decides a street here: this file only derives frontage and fails loudly on what can't be right.
//   node hand.mjs <district> <out.png> [--window cx,cz,size] [--blind] [--px n]
import { rng, inPoly, lineDist, densify, pathLen, centroid, area } from './fabric.mjs';

const add = (a, b) => [a[0] + b[0], a[1] + b[1]], sub = (a, b) => [a[0] - b[0], a[1] - b[1]], mul = (a, k) => [a[0] * k, a[1] * k];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1], len = (a) => Math.hypot(a[0], a[1]), norm = (a) => mul(a, 1 / (len(a) || 1));
const perp = (a) => [-a[1], a[0]];
const deg = (r) => r * 180 / Math.PI;

/** Carriageway and footway (m) per class. */
export const CLASS = {
  Main: { w: 7.3, fw: 2.5 }, Avenue: { w: 6.7, fw: 2.0 }, Residential: { w: 5.5, fw: 1.8 }, Close: { w: 4.8, fw: 1.8 },
  Shopping: { w: 6.5, fw: 3.0 }, Service: { w: 4.5, fw: 0 }, BackLane: { w: 3.2, fw: 0 }, Footpath: { w: 2.0, fw: 0 },
};
const half = (st) => CLASS[st.cls].w / 2 + CLASS[st.cls].fw;

/** Round a hand polyline's corners (radius r, metres) and resample every `step` m. */
export function fillet(pts, r = 14, step = 2) {
  if (pts.length < 3 || r <= 0) return densify(pts, step);
  const out = [pts[0]];
  for (let i = 1; i < pts.length - 1; i++) {
    const a = pts[i - 1], b = pts[i], c = pts[i + 1];
    const u = norm(sub(a, b)), v = norm(sub(c, b));
    const turn = Math.acos(Math.max(-1, Math.min(1, dot(u, v))));        // interior angle
    if (Math.PI - turn < 0.03) { out.push(b); continue; }                // straight through
    const t = Math.min(r / Math.tan(turn / 2), len(sub(a, b)) * 0.48, len(sub(c, b)) * 0.48);
    const p0 = add(b, mul(u, t)), p1 = add(b, mul(v, t));
    const n = 8; for (let k = 0; k <= n; k++) { const s = k / n; out.push(add(add(mul(p0, (1 - s) * (1 - s)), mul(b, 2 * s * (1 - s))), mul(p1, s * s))); }
  }
  out.push(pts[pts.length - 1]);
  return densify(out, step);
}

function segX(a, b, c, d) {
  const r = sub(b, a), s = sub(d, c), den = r[0] * s[1] - r[1] * s[0];
  if (Math.abs(den) < 1e-9) return null;
  const t = ((c[0] - a[0]) * s[1] - (c[1] - a[1]) * s[0]) / den, u = ((c[0] - a[0]) * r[1] - (c[1] - a[1]) * r[0]) / den;
  return t > 1e-6 && t < 1 - 1e-6 && u > 1e-6 && u < 1 - 1e-6 ? { p: add(a, mul(r, t)), t, u } : null;
}
function nearestOn(pts, p) {
  let best = { d: Infinity, p: null, s: 0 }, acc = 0;
  for (let i = 1; i < pts.length; i++) {
    const a = pts[i - 1], b = pts[i], d = sub(b, a), l = len(d);
    const t = Math.max(0, Math.min(1, dot(sub(p, a), d) / (l * l || 1))), q = add(a, mul(d, t)), dd = len(sub(q, p));
    if (dd < best.d) best = { d: dd, p: q, s: acc + t * l };
    acc += l;
  }
  return best;
}
function cumul(pts) { const s = [0]; for (let i = 1; i < pts.length; i++) s.push(s[i - 1] + len(sub(pts[i], pts[i - 1]))); return s; }
function atS(pts, cs, s) {
  s = Math.max(0, Math.min(cs[cs.length - 1], s));
  let i = 1; while (i < cs.length - 1 && cs[i] < s) i++;
  const t = (s - cs[i - 1]) / ((cs[i] - cs[i - 1]) || 1), d = norm(sub(pts[i], pts[i - 1]));
  return { p: add(pts[i - 1], mul(sub(pts[i], pts[i - 1]), t)), d };
}

// ------------------------------------------------------------------------------------------------ network
/** Streets → nodes (junctions, ends) and edges. Ends within 3.5 m of another street are snapped onto it (a T). */
export function network(streets) {
  const S = streets.map((st, i) => ({ ...st, i, line: fillet(st.pts, st.r ?? (st.cls === 'Avenue' || st.cls === 'Main' ? 30 : 14)) }));
  // Ends drawn to meet a named street are put on it (the hand says which street; this only makes it exact).
  const byName = (n) => S.find((s) => s.name === n);
  for (const a of S) for (const [end, nm] of [[0, a.from], [1, a.to]]) { if (!nm) continue; const b = byName(nm); if (!b) throw new Error(a.name + ': no street ' + nm); const k = end ? a.line.length - 1 : 0; a.line[k] = nearestOn(b.line, a.line[k]).p; }
  for (const a of S) for (const end of [0, 1]) {
    const k = end ? a.line.length - 1 : 0, p = a.line[k];
    let best = null;
    for (const b of S) { if (b === a) continue; const n = nearestOn(b.line, p); if (n.d < 3.5 && (!best || n.d < best.d)) best = n; }
    if (best) a.line[k] = best.p;
  }
  const nodes = [];
  const nodeAt = (p) => { for (const n of nodes) if (len(sub(n.p, p)) < 4) return n.id; nodes.push({ id: nodes.length, p }); return nodes.length - 1; };
  const cuts = S.map(() => []);
  S.forEach((a, ai) => { const cs = cumul(a.line); a.cs = cs; cuts[ai].push({ s: 0, n: nodeAt(a.line[0]) }, { s: cs[cs.length - 1], n: nodeAt(a.line[a.line.length - 1]) }); });
  for (let ai = 0; ai < S.length; ai++) for (let bi = ai + 1; bi < S.length; bi++) {
    const A = S[ai], B = S[bi];
    for (let i = 1; i < A.line.length; i++) for (let j = 1; j < B.line.length; j++) {
      const x = segX(A.line[i - 1], A.line[i], B.line[j - 1], B.line[j]);
      if (!x) continue;
      const n = nodeAt(x.p);
      cuts[ai].push({ s: A.cs[i - 1] + x.t * (A.cs[i] - A.cs[i - 1]), n }); cuts[bi].push({ s: B.cs[j - 1] + x.u * (B.cs[j] - B.cs[j - 1]), n });
    }
  }
  // Ends snapped onto another street make a node on that street too.
  S.forEach((a, ai) => { for (const c of [cuts[ai][0], cuts[ai][1]]) S.forEach((b, bi) => { if (bi === ai) return; const nn = nearestOn(b.line, nodes[c.n].p); if (nn.d < 0.6 && nn.s > 0.5 && nn.s < b.cs[b.cs.length - 1] - 0.5) cuts[bi].push({ s: nn.s, n: c.n }); }); });
  const edges = [];
  S.forEach((a, ai) => {
    const cs = cuts[ai].sort((p, q) => p.s - q.s).filter((c, k, arr) => k === 0 || c.n !== arr[k - 1].n);
    for (let k = 1; k < cs.length; k++) {
      const s0 = cs[k - 1].s, s1 = cs[k].s, pts = [nodes[cs[k - 1].n].p];
      for (let i = 0; i < a.line.length; i++) if (a.cs[i] > s0 + 0.3 && a.cs[i] < s1 - 0.3) pts.push(a.line[i]);
      pts.push(nodes[cs[k].n].p);
      edges.push({ street: ai, from: cs[k - 1].n, to: cs[k].n, pts, L: s1 - s0 });
    }
  });
  for (const n of nodes) n.arms = edges.filter((e) => e.from === n.id || e.to === n.id).map((e) => {
    const pts = e.from === n.id ? e.pts : [...e.pts].reverse(), cs = cumul(pts), q = atS(pts, cs, Math.min(12, cs[cs.length - 1])).p;
    return { e, street: e.street, dir: Math.atan2(q[1] - n.p[1], q[0] - n.p[0]) };
  });
  return { S, nodes, edges };
}

// ------------------------------------------------------------------------------------------------ plots
/**
 * Frontage on both sides of every street (unless that side is marked open), back gardens meeting half-way to the
 * street behind, corner plots shortened to fit, houses round the heads of closes. Semis in pairs, now and then
 * a block of four; detached where a run leaves one plot.
 */
export function plots(net, opts) {
  const { mask, open = [], seed = 'x' } = opts, r = rng(seed);
  const P = opts.profile;  // { plotW:[a,b], depth:[a,b], minDepth, setback, houseD, sideGap, groups:[2,2,2,4] }
  const out = [];
  const streets = net.S.filter((s) => !['Footpath', 'BackLane', 'Service'].includes(s.cls));
  const inCorridor = (p, pad = 0, except = null) => net.S.some((s) => s !== except && s.cls !== 'Footpath' && nearestOn(s.line, p).d < half(s) - pad);
  const blockedAt = (p) => !inPoly(p, mask) || open.some((o) => inPoly(p, o));
  const shrink = (q) => { const c = centroid(q); return q.map((v) => add(c, mul(sub(v, c), 0.97))); };
  const overlaps = (q) => { const qs = shrink(q); return out.some((o) => polysOverlap(qs, o.outline)); };
  const fits = (q, self) => {
    const pts = [...q, centroid(q), mul(add(q[0], q[1]), 0.5), mul(add(q[1], q[2]), 0.5), mul(add(q[2], q[3]), 0.5), mul(add(q[3], q[0]), 0.5)];
    if (pts.some((p) => inCorridor(p, 0.25, null))) return false;
    if (pts.slice(4).some((p) => blockedAt(p))) return false;
    return !overlaps(q);
  };
  // Depth available behind a frontage point: half-way to the next street, or up to open land / the district edge.
  const room = (f, n, self) => {
    for (let t = 1; t < 2 * P.depth[1] + 12; t += 1) {
      const p = add(f, mul(n, t));
      if (blockedAt(p)) return t - 1;
      for (const s of net.S) if (s !== self && s.cls !== 'Footpath' && nearestOn(s.line, p).d < half(s)) return t / 2;
      if (nearestOn(self.line, p).d < half(self) - 0.2 && t > 4) return t / 2;   // own street curling round behind
    }
    return P.depth[1];
  };
  const tryPlot = (self, side, f0, f1, n0, n1, meta) => {
    const fm = mul(add(f0, f1), 0.5), nm = norm(add(n0, n1));
    const maxD = Math.min(R(r, P.depth[0], P.depth[1]), room(fm, nm, self));
    for (let d = maxD; d >= P.minDepth; d -= 2.5) {
      const q = [f0, f1, add(f1, mul(n1, d)), add(f0, mul(n0, d))];
      if (fits(q, self)) { out.push({ outline: q, street: self.i, side, front: fm, n: nm, depth: d, w: len(sub(f1, f0)), ...meta }); return true; }
    }
    return false;
  };
  // 1. Heads of closes: wedge plots round the turning head.
  for (const st of streets) {
    if (st.cls !== 'Close') continue;
    const endNode = net.nodes.find((n) => len(sub(n.p, st.line[st.line.length - 1])) < 1 && n.arms.length === 1);
    if (!endNode) continue;
    const pts = st.line, e = pts[pts.length - 1], d = norm(sub(e, pts[Math.max(0, pts.length - 6)]));
    const rf = 9 + 1.8, ang0 = Math.atan2(d[1], d[0]), n = st.head ?? 5, span = st.headSpan ?? 200;
    for (let k = 0; k < n; k++) {
      const a0 = ang0 + ((-span / 2 + span * k / n) * Math.PI) / 180, a1 = ang0 + ((-span / 2 + span * (k + 1) / n) * Math.PI) / 180;
      const u0 = [Math.cos(a0), Math.sin(a0)], u1 = [Math.cos(a1), Math.sin(a1)];
      tryPlot(st, 0, add(e, mul(u1, rf)), add(e, mul(u0, rf)), u1, u0, { head: true, run: `${st.i}h` });
    }
  }
  // 2. Frontage along each side, in the order the streets are listed (old roads first).
  for (const st of streets) {
    for (const side of [1, -1]) {
      if (st.open === 'both' || st.open === (side > 0 ? 'left' : 'right')) continue;
      const pts = st.line, cs = cumul(pts), L = cs[cs.length - 1], off = half(st);
      const w = R(r, P.plotW[0], P.plotW[1]);
      let s = 1, run = 0, last = false;
      while (s + w < L - 1) {
        const A = atS(pts, cs, s), B = atS(pts, cs, s + w);
        const n0 = mul(perp(A.d), side), n1 = mul(perp(B.d), side);
        const f0 = add(A.p, mul(n0, off)), f1 = add(B.p, mul(n1, off));
        const ok = tryPlot(st, side, side > 0 ? f1 : f0, side > 0 ? f0 : f1, side > 0 ? n1 : n0, side > 0 ? n0 : n1, { run: `${st.i}:${side}:${last ? run : ++run}`, s });
        last = ok; s += ok ? w : 1.5;
      }
    }
  }
  // 3. Houses: runs of plots grouped into semis (and some fours); a single plot gets a detached house.
  const runs = new Map(); for (const p of out) { if (!runs.has(p.run)) runs.set(p.run, []); runs.get(p.run).push(p); }
  for (const [, ps] of runs) {
    if (ps[0].head) { for (const p of ps) p.footprint = house([p], P, true); continue; }
    ps.sort((a, b) => a.s - b.s);
    let i = 0;
    while (i < ps.length) {
      let g = P.groups[Math.floor(r() * P.groups.length)];
      if (ps.length - i === 3 && g === 2) g = 3;
      g = Math.min(g, ps.length - i);
      const grp = ps.slice(i, i + g);
      const fp = house(grp, P, false);
      for (const p of grp) p.footprint = null;
      grp[0].footprint = fp;
      i += g;
    }
  }
  return out;
}
function R(r, a, b) { return a + (b - a) * r(); }
/** One building over a group of neighbouring plots, following the street's curve: set back, gaps at the group's ends. */
function house(grp, P, head) {
  const minD = Math.min(...grp.map((p) => p.depth));
  const sb = Math.max(2, Math.min(P.setback, minD - P.houseD - 6)), hd = Math.min(P.houseD, minD - sb - 5);
  if (hd < 5) return null;
  if (head) {
    const p = grp[0], q = p.outline, a = q[0], b = q[1], u = norm(sub(b, a)), wTot = len(sub(b, a)), w = Math.min(wTot * 0.85, 9.5);
    if (w < 5) return null;
    const c = add(mul(add(a, b), 0.5), mul(p.n, 4));
    return [add(c, mul(u, -w / 2)), add(c, mul(u, w / 2)), add(add(c, mul(u, w / 2)), mul(p.n, hd)), add(add(c, mul(u, -w / 2)), mul(p.n, hd))];
  }
  // Corners along the frontage in order, each with its own inward normal.
  const corners = [];
  grp.forEach((p, k) => {
    const st = p.side > 0 ? 1 : 0, en = 1 - st, q = p.outline;
    const cn = (i) => ({ p: q[i], n: norm(sub(q[i === 0 ? 3 : 2], q[i])) });
    if (k === 0) corners.push(cn(st));
    corners.push(cn(en));
  });
  const F = corners.map((c) => add(c.p, mul(c.n, sb))), B = corners.map((c) => add(c.p, mul(c.n, sb + hd)));
  const g = P.sideGap, last = F.length - 1;
  const inset = (arr, i, j) => { arr[i] = add(arr[i], mul(norm(sub(arr[j], arr[i])), g)); };
  inset(F, 0, 1); inset(B, 0, 1); inset(F, last, last - 1); inset(B, last, last - 1);
  if (len(sub(F[last], F[0])) < 5) return null;
  return [...F, ...B.reverse()];
}
function polysOverlap(A, B) {
  for (let i = 0; i < A.length; i++) for (let j = 0; j < B.length; j++) if (segX(A[i], A[(i + 1) % A.length], B[j], B[(j + 1) % B.length])) return true;
  return inPoly(A[0], B) || inPoly(B[0], A);
}

// ------------------------------------------------------------------------------------------------ checks
/** Everything that can't be right in a real place. Returns a list of { kind, at, msg }; empty means pass. */
export function check(net, ps, opts = {}) {
  const errs = [], E = (kind, at, msg) => errs.push({ kind, at, msg });
  const name = (i) => net.S[i].name || `street ${i}`;
  // Houses over a road.
  for (const p of ps) if (p.footprint) for (const v of [...p.footprint, centroid(p.footprint)]) for (const s of net.S) if (nearestOn(s.line, v).d < half(s) - 0.2) { E('house-on-road', v, `house over ${s.name}`); break; }
  for (const n of net.nodes) {
    // Stubs: a dead end under 15 m past a junction.
    if (n.arms.length === 1 && n.arms[0].e.L < 15) { const other = n.arms[0].e; const far = other.from === n.id ? other.to : other.from; if (net.nodes[far].arms.length > 1) E('stub', n.p, `${name(n.arms[0].street)} runs ${other.L.toFixed(0)} m past a junction`); }
    if (n.arms.length >= 5) E('star', n.p, `${n.arms.length}-arm junction (${[...new Set(n.arms.map((a) => name(a.street)))].join(', ')})`);
    if (n.arms.length >= 3) {
      const a = n.arms.map((x) => x.dir).sort((p, q) => p - q);
      for (let k = 0; k < a.length; k++) { const gap = deg(((a[(k + 1) % a.length] - a[k]) + 2 * Math.PI) % (2 * Math.PI)); if (gap < 50 && gap > 0.5) { E('sharp', n.p, `junction angle ${gap.toFixed(0)}° (${[...new Set(n.arms.map((x) => name(x.street)))].join(' / ')})`); break; } }
    }
  }
  // Two streets closer than a plot's depth (kerb to kerb under 15 m), away from where they meet.
  const minGap = opts.minGap ?? 15;
  for (let i = 0; i < net.S.length; i++) for (let j = i + 1; j < net.S.length; j++) {
    const A = net.S[i], B = net.S[j];
    if (A.cls === 'Footpath' || B.cls === 'Footpath') continue;
    const shared = net.nodes.filter((n) => n.arms.some((x) => x.street === i) && n.arms.some((x) => x.street === j)).map((n) => n.p);
    let worst = null;
    for (let k = 0; k < A.line.length; k += 3) {
      const p = A.line[k]; if (shared.some((q) => len(sub(q, p)) < 45)) continue;
      const nb = nearestOn(B.line, p); if (shared.some((q) => len(sub(q, nb.p)) < 45)) continue;
      const gap = nb.d - half(A) - half(B);
      if (gap < minGap && (!worst || gap < worst.gap)) worst = { gap, p };
    }
    if (worst) E('too-close', worst.p, `${A.name} and ${B.name} ${worst.gap.toFixed(0)} m apart kerb to kerb`);
  }
  // A street with no frontage or purpose; a close serving few houses.
  net.S.forEach((s, i) => {
    if (s.cls === 'Footpath') return;
    const n = ps.filter((p) => p.street === i).length;
    if (n === 0 && !s.purpose) E('no-frontage', s.line[Math.floor(s.line.length / 2)], `${s.name} has no houses and no stated purpose`);
    if (s.cls === 'Close' && n < 6) E('thin-close', s.line[s.line.length - 1], `${s.name} serves only ${n} houses`);
  });
  return errs;
}

// ------------------------------------------------------------------------------------------------ run
if (import.meta.url === `file:///${process.argv[1].replace(/\\/g, '/')}`) {
  const [id, outPng, ...rest] = process.argv.slice(2);
  const arg = (k) => { const i = rest.indexOf(k); return i >= 0 ? rest[i + 1] : null; };
  const H = (await import(`./hand/${id}.mjs`)).default;
  const S = await import('./structure.mjs');
  const { Canvas, text } = await import('./raster.mjs');
  const net = network(H.streets);
  // Land no house may stand on: parks, fields and the school field, the canal and its towpath (16 m each side).
  const band = []; for (let i = 1; i < S.CANAL.length; i++) { const a = S.CANAL[i - 1], b = S.CANAL[i], n = mul(norm(perp(sub(b, a))), 16); band.push([add(a, n), add(b, n), sub(b, n), sub(a, n)]); }
  const openLand = [...(H.open || []), ...S.OPEN.map((o) => o.pts), ...band];
  const ps = plots(net, { mask: H.mask, open: openLand, seed: id, profile: H.profile });
  const errs = check(net, ps, H.checks || {});
  const win = arg('--window') ? arg('--window').split(',').map(Number) : H.window;
  const [cx, cz, size] = win, PX = Number(arg('--px') || (size > 600 ? 1.2 : 1.6));
  const blind = rest.includes('--blind');
  const W = Math.round(size * PX), Hh = Math.round(size * PX * (win[3] || 1));
  const cv = new Canvas(W, Hh, [244, 241, 232]);
  const Pp = (p) => [(p[0] - cx + size / 2) * PX, (cz - p[1] + size * (win[3] || 1) / 2) * PX];
  if (!blind) {
    cv.poly(H.mask.map(Pp), [236, 228, 212]);
    for (const o of S.OPEN) cv.poly(o.pts.map(Pp), o.kind === 'fields' ? [214, 222, 186] : [170, 205, 150]);
    for (const o of H.open || []) cv.poly(o.map(Pp), [170, 205, 150]);
    cv.polyline(S.CANAL.map(Pp), 14 * PX, [150, 190, 215]);
    for (const r of [...S.OLD_ROADS, ...S.LATER_ROADS]) cv.polyline(r.pts.map(Pp), 6 * PX, [175, 170, 165]);
    for (const p of ps) cv.poly(p.outline.map(Pp), [222, 234, 206]);
    for (const p of ps) cv.polyline([...p.outline, p.outline[0]].map(Pp), 1, [165, 175, 155]);
  }
  for (const s of net.S) cv.polyline(s.line.map(Pp), Math.max(1.5, (blind ? (s.cls === 'Footpath' ? 1.5 : 5.5) : CLASS[s.cls].w) * PX), s.cls === 'Footpath' ? [180, 130, 80] : s.cls === 'BackLane' ? [205, 70, 50] : [70, 70, 75]);
  for (const s of net.S) if (s.cls === 'Close') { const e = s.line[s.line.length - 1]; if (net.nodes.some((n) => len(sub(n.p, e)) < 1 && n.arms.length === 1)) cv.disc(Pp(e), (blind ? 6 : 8) * PX, [70, 70, 75]); }
  for (const p of ps) if (p.footprint) cv.poly(p.footprint.map(Pp), [176, 96, 76]);
  if (!blind) {
    for (const e of errs) { const q = Pp(e.at); cv.disc(q, 7, [230, 0, 160]); }
    for (const s of net.S) if (s.name && s.cls !== 'Footpath') { const m = s.line[Math.floor(s.line.length / 2)], q = Pp(m); text(cv, s.name.toUpperCase(), q[0] - s.name.length * 6, q[1] - 7, [20, 20, 120], 2); }
    // Grid every 50 m for drawing by hand.
    for (let x = Math.ceil((cx - size / 2) / 50) * 50; x < cx + size / 2; x += 50) { const q = Pp([x, cz]); for (let y = 0; y < Hh; y += 6) cv.set(q[0], y, [120, 120, 200], 0.5); if (x % 100 === 0) text(cv, String(x), q[0] + 2, 2, [80, 80, 160], 1); }
    for (let z = Math.ceil((cz - size * (win[3] || 1) / 2) / 50) * 50; z < cz + size * (win[3] || 1) / 2; z += 50) { const q = Pp([cx, z]); for (let x = 0; x < W; x += 6) cv.set(x, q[1], [120, 120, 200], 0.5); if (z % 100 === 0) text(cv, String(z), 2, q[1] + 2, [80, 80, 160], 1); }
  }
  cv.save(outPng);
  const houses = ps.filter((p) => p.footprint).length;
  console.log(`${net.S.length} streets, ${net.nodes.filter((n) => n.arms.length >= 3).length} junctions, ${ps.length} plots, ${houses} buildings; ${errs.length} problems`);
  for (const e of errs) console.log(`  ${e.kind.padEnd(12)} (${e.at.map((v) => v.toFixed(0)).join(', ')})  ${e.msg}`);
  if (rest.includes('--json')) { const { writeFileSync } = await import('node:fs'); writeFileSync(outPng.replace(/\.png$/, '.json'), JSON.stringify({ streets: net.S.map((s) => ({ name: s.name, cls: s.cls, pts: s.line })), plots: ps.map((p) => ({ outline: p.outline, footprint: p.footprint, street: p.street })), problems: errs })); }
  process.exitCode = errs.length ? 1 : 0;
}
