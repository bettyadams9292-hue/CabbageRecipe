// Parks, greens, pitches, allotments, cemeteries, schools, car parks and garage courts, laid out on the land the plan
// gives them: ways in from the pavement first, then paths joining them, then what the paths lead to, then planting.
import { add, sub, mul, dot, len, norm, left, lerp, rng, inPoly, bbox, segDist, centroid, dir, atS } from './geo.mjs';
import { KIND, GX, GZ, GW, GH } from './ground.mjs'; import { OPEN } from './streets.mjs'; import { I, trim } from './detail.mjs'; import { RIVER, CANAL, RAIL, BURN } from './skeleton.mjs';
const Q = { bench: 'v61xpxen', bench2: 'zgd1clbw', bin: '5fpixb58', bin2: '8xtsc6yc', dog: '9fy1a7kp', board: 'rwouytxx', bollard: '5xxz0l7z', planter: 'axej90cx', picnic: 'm7t9zavy', swing: 'ty54wk9o', swing2: '2mecte26', slide: 'js0ile8h', seesaw: 'yae80jsw', round: '2txh319u', rocker: 've2ji7ky', rocker2: 'ttutfhk1', court: 'w6ouipxg', court2: 'pwr3fxs2', cage: '47jglnq8', muga: 'drivhh7v', flag: 'c1l5oouj', butt: 'k65l49qb', garage: 'eiq97w2s', garage2: 'dkktgfjd', skip: 'liiy2bmq', skip2: '9gfp4jwr', pallets: 'aq3yi1vb', dumpster: 'zwkhwsxp', office: 'rl5wrk3s', block: 'xxjwcyov' };
const yaw = (d) => Math.atan2(d[0], d[1]) * 180 / Math.PI, turnL = left;

/** Named land with at least one way in. */
export const reached = new Set();

export function lay({ net, ps, land, D, G, S }) {
  const report = [], cuts = [], cleared = [], g = G.g, cellAt = (p) => { const i = Math.floor(p[0] - GX), j = Math.floor(p[1] - GZ); return i < 0 || j < 0 || i >= GW || j >= GH ? -1 : j * GW + i; };

  // One piece of open land to work on: a metre grid of what's inside, how far each metre is from the edge, and what's taken.
  const piece = (name, kind, cells) => {
    let x0 = 1e9, z0 = 1e9, x1 = -1e9, z1 = -1e9; for (const q of cells) { const x = q % GW, z = Math.floor(q / GW); x0 = Math.min(x0, x); x1 = Math.max(x1, x); z0 = Math.min(z0, z); z1 = Math.max(z1, z); }
    x0 -= 2; z0 -= 2; const W = x1 - x0 + 3, Hh = z1 - z0 + 3, din = new Float32Array(W * Hh), busy = new Uint8Array(W * Hh); for (const q of cells) din[(Math.floor(q / GW) - z0) * W + (q % GW) - x0] = 1e6;
    for (let j = 1; j < Hh - 1; j++) for (let i = 1; i < W - 1; i++) { const q = j * W + i; if (din[q]) din[q] = Math.min(din[q], din[q - 1] + 1, din[q - W] + 1, din[q - W - 1] + 1.41, din[q - W + 1] + 1.41); }
    for (let j = Hh - 2; j > 0; j--) for (let i = W - 2; i > 0; i--) { const q = j * W + i; if (din[q]) din[q] = Math.min(din[q], din[q + 1] + 1, din[q + W] + 1, din[q + W + 1] + 1.41, din[q + W - 1] + 1.41); }
    const at = (p) => { const i = Math.floor(p[0] - GX) - x0, j = Math.floor(p[1] - GZ) - z0; return i < 0 || j < 0 || i >= W || j >= Hh ? -1 : j * W + i; };
    const o = { name, kind, a: cells.length, r: rng('open ' + name), din: (p) => { const q = at(p); return q < 0 ? 0 : din[q]; }, busy: (p) => { const q = at(p); return q < 0 || busy[q] > 0; }, take: (p) => { const q = at(p); if (q >= 0) busy[q] = 1; }, cells, box: [GX + x0, GZ + z0, GX + x1 + 1, GZ + z1 + 1], P: (q) => [GX + (q % GW) + 0.5, GZ + Math.floor(q / GW) + 0.5], ways: [], paths: [] };
    let bx = 0, bz = 0, n = 0; for (const q of cells) { const p = o.P(q); bx += p[0]; bz += p[1]; n++; } o.c = [bx / n, bz / n]; return o;
  };
  const surf = (m, q, top = 1) => D.surf.push({ m, q, p: -1, top }), item = (m, at, yw, s = 1) => D.items.push({ m, at, yaw: yw, s, p: -1, laid: 1 }), bound = (kind, h, a, b) => { if (len(sub(b, a)) > 0.1) D.bounds.push({ kind, h, a, b, p: -1 }); };
  const lamp = (at, over) => { if (!S.lamps.some((l) => Math.hypot(l.at[0] - at[0], l.at[1] - at[1]) < 12.5)) S.lamps.push({ at, over, main: 0 }); };
  const box = (c, u, w, d) => { const v = turnL(u), k = (x, z) => add(c, add(mul(u, x), mul(v, z))); return { c, u, v, w, d, at: k, q: [k(-w / 2, -d / 2), k(w / 2, -d / 2), k(w / 2, d / 2), k(-w / 2, d / 2)] }; };
  const each = (b, m, fn, step = 1) => { for (let x = -b.w / 2 - m; x <= b.w / 2 + m + 0.01; x += step) for (let z = -b.d / 2 - m; z <= b.d / 2 + m + 0.01; z += step) if (fn(b.at(x, z)) === false) return false; return true; };
  const fits = (o, b, edge = 2.5, gap = 1.5) => each(b, 0, (p) => o.din(p) > edge && land.laneAt(p) > 1.2, 2) && each(b, gap, (p) => !o.busy(p), 1.5);
  const claim = (o, b, gap = 0.5) => { each(b, gap, (p) => o.take(p), 0.7); cleared.push({ ...b, m: gap }); };
  /** Somewhere in the piece this rectangle fits, as near to a point (or as far from the edge) as can be found. */
  const find = (o, w, d, { near = null, angles = [0], edge = 2.5, gap = 1.5, tries = 500 } = {}) => { let best = null, bs = 1e9; for (let k = 0; k < tries; k++) { const p = o.P(o.cells[Math.floor(o.r() * o.cells.length)]); if (o.din(p) < edge + 1) continue; const s = near ? len(sub(p, near)) : -o.din(p); if (s >= bs) continue; const a = angles[Math.floor(o.r() * angles.length)], b = box(p, dir(a), w, d); if (fits(o, b, edge, gap)) { best = b; bs = s; } } return best; };
  /** The way the land lies: its longest straight side. */
  const lie = (poly) => { let b = 0, a = 0; for (let i = 0; i < poly.length; i++) { const u = sub(poly[(i + 1) % poly.length], poly[i]); if (len(u) > b) { b = len(u); a = Math.atan2(u[1], u[0]) * 180 / Math.PI; } } return a; };

  const lieOf = (o, poly) => poly ? lie(poly) : o.ang;

  // ---- ways in: where the edge meets a pavement, spread out, near street corners when there are any.
  const waysIn = (o, most, apart = 70) => {
    const c = []; for (const q of o.cells) { const p = o.P(q); if (o.din(p) > 1.5) continue; const r = land.roadAt(p); if (r > 2.2 || r < 0) continue; if (land.laneAt(p) < 3) continue; let s = 0; for (const n of net.nodes) { const d = len(sub(n.p, p)); if (d < 40) s += (40 - d) / 40; } c.push({ p, s: s + o.r() * 0.3 }); }
    c.sort((a, b) => b.s - a.s); for (const k of c) { if (o.ways.length >= most) break; if (o.ways.some((w) => len(sub(w.p, k.p)) < apart)) continue;
      // Straight in from the pavement.
      let out = null; for (let a = 0; a < 360; a += 10) { const u = dir(a), v = land.roadAt(add(k.p, mul(u, 1.2))); if (!out || v < out.v) out = { v, u }; } let e = k.p; for (let i = 0; i < 24 && land.roadAt(e) > 0.02; i++) e = add(e, mul(out.u, 0.12)); if (land.roadAt(e) > 0.25) continue; let ok = true; for (let t = 0.8; t <= 3.4; t += 0.4) for (const z of [-1.5, 0, 1.5]) if (o.din(add(add(e, mul(out.u, -t)), mul(left(out.u), z))) < 0.5) ok = false; if (!ok) continue; o.ways.push({ p: add(e, mul(out.u, -3)), e, u: mul(out.u, -1) }); }
    return o.ways;
  };
  const open = (w, wide) => cuts.push({ p: w.e, r: wide / 2 + 0.25 });

  // ---- paths: strips of ground with straight pieces, and lamps, benches and bins beside them.
  const smooth = (pts, closed, n = 2) => { for (let k = 0; k < n; k++) { const o = []; if (!closed) o.push(pts[0]); for (let i = 0; i < pts.length - (closed ? 0 : 1); i++) { const a = pts[i], b = pts[(i + 1) % pts.length]; o.push(lerp(a, b, 0.25), lerp(a, b, 0.75)); } if (!closed) o.push(pts[pts.length - 1]); pts = o; } return pts; };
  const path = (o, pts, w, m, closed = false, top = 1) => {
    const n = pts.length, N = pts.map((p, i) => { const a = closed ? pts[(i + n - 1) % n] : pts[Math.max(0, i - 1)], b = closed ? pts[(i + 1) % n] : pts[Math.min(n - 1, i + 1)]; return left(norm(sub(b, a))); });
    for (let i = 0; i < n - (closed ? 0 : 1); i++) { const j = (i + 1) % n; surf(m, [add(pts[i], mul(N[i], w / 2)), add(pts[j], mul(N[j], w / 2)), add(pts[j], mul(N[j], -w / 2)), add(pts[i], mul(N[i], -w / 2))], top); const L = len(sub(pts[j], pts[i])), u = norm(sub(pts[j], pts[i])), v = left(u); for (let t = 0; t <= L; t += 0.7) for (let s = -w / 2 - 0.6; s <= w / 2 + 0.6; s += 0.7) o.take(add(add(pts[i], mul(u, t)), mul(v, s))); cleared.push({ a: pts[i], b: pts[j], m: w / 2 + 0.5 }); }
    o.paths.push({ pts: closed ? [...pts, pts[0]] : pts, w });
  };
  const along = (pts, step, from, fn) => { let next = from, acc = 0, k = 0; for (let i = 1; i < pts.length; i++) { const L = len(sub(pts[i], pts[i - 1])), u = norm(sub(pts[i], pts[i - 1])); while (next <= acc + L) { fn(add(pts[i - 1], mul(u, next - acc)), u, k++); next += step; } acc += L; } };
  const okSpot = (o, p, r = 0.6) => o.din(p) > 1.5 && land.laneAt(p) > 1 && land.roadAt(p) > 0.8 && !o.busy(p) && !o.busy(add(p, [r, 0])) && !o.busy(add(p, [-r, 0])) && !o.busy(add(p, [0, r])) && !o.busy(add(p, [0, -r]));
  const furnish = (o, { lamps = 28, benches = 38, trees = 0 }) => {
    for (const q of o.paths) {
      if (lamps) along(q.pts, lamps, 6, (p, u, k) => { const n = mul(left(u), k & 1 ? 1 : -1), a = add(p, mul(n, q.w / 2 + 0.95)); if (okSpot(o, a, 0.1)) { lamp(a, mul(n, -1)); o.take(a); } });
      if (benches) along(q.pts, benches, 15, (p, u, k) => { const n = mul(left(u), k & 1 ? -1 : 1), a = add(p, mul(n, q.w / 2 + 1.25)); if (!okSpot(o, a, 0.35)) return; item(k % 4 === 3 ? Q.bench2 : Q.bench, a, yaw(mul(n, -1))); o.take(a); const b = add(a, mul(u, 1.7)); if (k % 2 === 0 && okSpot(o, b, 0.2)) { item(k % 3 ? Q.bin : Q.dog, b, yaw(mul(n, -1))); o.take(b); } });
      if (trees) along(q.pts, trees, 9, (p, u, k) => { for (const sd of [1, -1]) { if (o.r() < 0.25) continue; const a = add(add(p, mul(left(u), sd * (q.w / 2 + 3.2 + o.r()))), mul(u, o.r() * 3)); if (okSpot(o, a, 1.4)) { item(o.r() < 0.55 ? I.tree2 : I.tree1, a, o.r() * 360, 0.85 + o.r() * 0.35); blob(o, a, 2); } } });
    }
  };
  const blob = (o, p, r) => { for (let x = -r; x <= r; x += 0.8) for (let z = -r; z <= r; z += 0.8) if (x * x + z * z <= r * r) o.take(add(p, [x, z])); };
  const clumps = (o, n, big = 0.5) => { for (let k = 0; k < n; k++) { const c = o.P(o.cells[Math.floor(o.r() * o.cells.length)]), m = 3 + Math.floor(o.r() * 4); for (let i = 0; i < m; i++) { const p = add(c, mul(dir(o.r() * 360), 2 + o.r() * 9)); if (o.din(p) < 3 || !okSpot(o, p, 1.8)) continue; item(o.r() < big ? I.big : o.r() < 0.5 ? I.tree1 : I.tree2, p, o.r() * 360, 0.8 + o.r() * 0.4); blob(o, p, 3); } } };
  const shrubs = (o, n) => { for (let k = 0; k < n; k++) { const p = o.P(o.cells[Math.floor(o.r() * o.cells.length)]); if (o.din(p) > 4 || !okSpot(o, p, 0.9)) continue; item(I.shrub, p, o.r() * 360, 0.8 + o.r() * 0.7); blob(o, p, 1); } };

  /** A path round the inside, a little way from the edge, whatever the shape. */
  const loop = (o, off) => { const pts = []; for (let a = 0; a < 360; a += 12) { const u = dir(a); let t = 0, last = 0; for (; t < 400; t += 1) { const p = add(o.c, mul(u, t)), d = o.din(p); if (d <= 0) break; if (d >= off && land.laneAt(p) > off * 0.6) last = t; } pts.push([a, last]); } const R = pts.map((q, i) => { const n = pts.length; return (pts[(i + n - 1) % n][1] + 2 * q[1] + pts[(i + 1) % n][1]) / 4; }); return pts.map((q, i) => add(o.c, mul(dir(q[0]), Math.min(R[i], q[1])))); };
  const nearest = (pts, p) => { let b = null, bd = 1e9; pts.forEach((q, i) => { const d = len(sub(q, p)); if (d < bd) { bd = d; b = q; } }); return b; };
  const gateway = (o, w, wide, piers = true) => { open(w, wide); const v = left(w.u); if (piers) for (const s of [1, -1]) { const c = add(add(w.e, mul(w.u, 0.35)), mul(v, s * (wide / 2 + 0.3))); if (land.roadAt(c) > 0.12 && land.laneAt(c) > 0.3) bound('stone', 1.5, add(c, mul(v, -0.1)), add(c, mul(v, 0.1))); } // Iron gates between the piers, hung to swing in; the bollard stands far enough back to clear them.
    D.gates.push({ m: 'qjcf5s36', at: add(w.e, mul(w.u, 0.35)), yaw: yaw(mul(w.u, -1)), w: wide, h: 0, p: -1 }); item(Q.bollard, add(w.e, mul(w.u, 0.35 + wide / 2 + 0.9)), 0); };

  /** The way on foot between two places, inside the land and round what stands on it. */
  const route = (o, a, b, solid = false) => {
    const X0 = o.box[0], Z0 = o.box[1], W = Math.ceil(o.box[2] - X0), Hh = Math.ceil(o.box[3] - Z0), at = (p) => Math.floor(p[1] - Z0) * W + Math.floor(p[0] - X0), P = (q) => [X0 + (q % W) + 0.5, Z0 + Math.floor(q / W) + 0.5], snap = (p) => { let k = null, bd = 1e9; for (let x = -4; x <= 4; x++) for (let z = -4; z <= 4; z++) { const q = add(p, [x, z]), d = Math.hypot(x, z); if (o.din(q) > 0.5 && d < bd) { bd = d; k = q; } } return k; };
    const sa = snap(a), sb = snap(b); if (!sa || !sb) return null; const A = at(sa), B = at(sb), cost = new Float32Array(W * Hh).fill(1e9), from = new Int32Array(W * Hh).fill(-1), buckets = [[A]]; cost[A] = 0; const goal = P(B);
    for (let k = 0; k < buckets.length; k++) { const l = buckets[k]; if (!l) continue; for (let n = 0; n < l.length; n++) { const q = l[n]; if (q === B) { k = 1e9; break; } const p = P(q), g0 = cost[q]; for (const [x, z, d] of [[1, 0, 1], [-1, 0, 1], [0, 1, 1], [0, -1, 1], [1, 1, 1.41], [1, -1, 1.41], [-1, 1, 1.41], [-1, -1, 1.41]]) { const m = add(p, [x, z]), e = o.din(m); if (e < 0.5) continue; const j = at(m), c = g0 + d * (e < 2 ? 4 : e < 3.5 ? 1.8 : 1) * (land.laneAt(m) < 1 ? 1.5 : 1) * (solid && o.busy(m) ? 12 : 1); if (c < cost[j] - 1e-4) { cost[j] = c; from[j] = q; const f = Math.floor(c + len(sub(m, goal))); const h = Math.max(f, k); (buckets[h] = buckets[h] || []).push(j); } } } if (k >= 1e9) break; }
    if (from[B] < 0 && A !== B) return null; const line = []; for (let q = B; q >= 0; q = from[q]) line.push(P(q)); line.reverse();
    // Pulled straight wherever nothing's in the way.
    const see = (p, q) => { const L = len(sub(q, p)); for (let t = 0; t <= L; t += 0.7) { const m = lerp(p, q, t / (L || 1)); if (o.din(m) < 2 && o.din(m) < Math.min(o.din(p), o.din(q)) || o.din(m) < 0.5 || (solid && o.busy(m))) return false; } return true; }, out = [line[0]]; for (let i = 0; i < line.length - 1;) { let j = line.length - 1; while (j > i + 1 && !see(line[i], line[j])) j = i + Math.max(1, Math.floor((j - i) * 0.8)); out.push(line[j]); i = j; }
    out[0] = a; out[out.length - 1] = b; if (out.length < 3) return out; const inside = (l) => l.every((p, i) => !i || [0.25, 0.5, 0.75, 1].every((t) => { const m = lerp(l[i - 1], p, t); return o.din(m) > 0.5 || len(sub(m, a)) < 3 || len(sub(m, b)) < 3; })); for (const n of [2, 1]) { const l = smooth(out, false, n); if (inside(l)) return l; } return inside(out) ? out : line;
  };
  const link = (o, a, b, w, m) => { const p = route(o, a, b); if (p) path(o, p, w, m); return !!p; };
  /** From a way in to the nearest of these points on foot. */
  const joinUp = (o, w, pts, wide, m) => { path(o, [add(w.e, mul(w.u, -0.05)), w.p], wide, m); for (const q of [...pts].sort((a, b) => len(sub(a, w.p)) - len(sub(b, w.p))).slice(0, 1)) link(o, w.p, q, wide, m); };

  // ---- football: lines, goals and a rail round it.
  const pitch = (o, b, rail = true) => {
    const LW = 0.1, L = b.w - 6, W = b.d - 6, line = (x0, z0, x1, z1) => { const u = norm([x1 - x0, z1 - z0]), n = mul(left(u), LW / 2), k = Math.max(1, Math.ceil(Math.hypot(x1 - x0, z1 - z0) / 12)); for (let i = 0; i < k; i++) { const p = lerp([x0, z0], [x1, z1], i / k), q = lerp([x0, z0], [x1, z1], (i + 1) / k); surf('line', [add(p, n), add(q, n), sub(q, n), sub(p, n)].map((v) => b.at(v[0], v[1])), 3); } };
    const X = L / 2, Z = W / 2, area = Math.min(20, Z * 0.62), box6 = Math.min(9.2, Z * 0.3), deep = Math.min(16.5, X * 0.31); line(-X, -Z, X, -Z); line(-X, Z, X, Z); line(-X, -Z, -X, Z); line(X, -Z, X, Z); line(0, -Z, 0, Z); const ring = Math.min(9.15, Z * 0.28); for (let k = 0; k < 32; k++) line(Math.cos(k * Math.PI / 16) * ring, Math.sin(k * Math.PI / 16) * ring, Math.cos((k + 1) * Math.PI / 16) * ring, Math.sin((k + 1) * Math.PI / 16) * ring);
    for (const s of [1, -1]) { line(s * X, -area, s * (X - deep), -area); line(s * X, area, s * (X - deep), area); line(s * (X - deep), -area, s * (X - deep), area); line(s * X, -box6, s * (X - deep / 3), -box6); line(s * X, box6, s * (X - deep / 3), box6); line(s * (X - deep / 3), -box6, s * (X - deep / 3), box6); const w = W > 45 ? 3.66 : 2.4; bound('goal', W > 45 ? 2.44 : 2, b.at(s * X, -w), b.at(s * X, w)); }
    if (rail) { const x = b.w / 2, z = b.d / 2; for (const [a, c] of [[[-x, -z], [-2, -z]], [[2, -z], [x, -z]], [[-x, z], [x, z]], [[-x, -z], [-x, z]], [[x, -z], [x, z]]]) bound('rail', 1.1, b.at(...a), b.at(...c)); }
    claim(o, b, 0.6);
  };
  const play = (o, b) => { surf('tarmac', b.q); surf('soil', box(b.c, b.u, b.w - 5, b.d - 5).q, 2); const x = b.w / 2, z = b.d / 2; for (const [a, c] of [[[-x, -z], [-1, -z]], [[1, -z], [x, -z]], [[-x, z], [x, z]], [[-x, -z], [-x, z]], [[x, -z], [x, z]]]) bound('knee', 0.9, b.at(...a), b.at(...c)); const y = yaw(b.v), A = [[Q.swing, -0.31, 0.2, 0], [Q.slide, 0.02, 0.22, 90], [Q.round, 0.32, 0.18, 0], [Q.seesaw, -0.28, -0.24, 40], [Q.rocker, 0.08, -0.22, 20], [Q.rocker2, 0.2, -0.26, -30]]; for (const [m, px, pz, t] of A) item(m, b.at(px * b.w, pz * b.d), y + t, m === Q.swing ? 1.15 : 1); item(Q.bench, b.at(x - 1.2, -z + 3.2), yaw(mul(b.u, -1))); item(Q.bench, b.at(-x + 1.2, -z + 3.2), yaw(b.u)); item(Q.bin2, b.at(2, -z + 0.9), y); claim(o, b, 0.8); };
  const spur = (o, b, w = 1.8, m = 'tarmac') => { const from = b.at(0, -b.d / 2 - 0.2); let to = null, bd = 1e9; for (const q of o.paths) for (const p of q.pts) { const d = len(sub(p, from)); if (d < bd) { bd = d; to = p; } } if (to && bd > 1 && bd < 90) link(o, from, to, w, m); };

  const layouts = {
    park(o, poly) {
      const big = o.a > 15000, W = waysIn(o, big ? 5 : 3, big ? 75 : 40), a = lieOf(o, poly), ringPts = smooth(loop(o, big ? 13 : 8), true, 2), m = 'tarmac'; path(o, ringPts, big ? 2.6 : 2.2, m, true);
      for (const w of W) { gateway(o, w, 3); joinUp(o, w, ringPts, 2.6, m); }
      // The middle: a round paved place with seats and planting, and two walks across to it.
      const rr = big ? 7.5 : 4.5, mid = o.c, disc = []; for (let k = 0; k < 16; k++) disc.push(add(mid, mul(dir(k * 22.5), rr))); for (let k = 0; k < 16; k += 2) surf('flags', [mid, disc[k], disc[k + 1], disc[(k + 2) % 16]], 2);
      const ax = [a + 8, a + 98, a + 188, a + 278].map((t) => { let b = null, bs = -2; for (const p of ringPts) { const s = dot(norm(sub(p, mid)), dir(t)); if (s > bs) { bs = s; b = p; } } return b; }); for (const p of big ? ax : [ax[0], ax[2]]) { const u = norm(sub(p, mid)); path(o, smooth([add(mid, mul(u, rr - 0.6)), add(lerp(mid, p, 0.5), mul(left(u), big ? 5 : 2)), p], false, 2), 2.2, m); }
      item(Q.planter, mid, 0, 1.6); if (big) item(Q.flag, add(mid, [1.6, 1.2]), 0); for (let k = 0; k < (big ? 6 : 3); k++) { const t = 20 + k * (big ? 60 : 120), p = add(mid, mul(dir(t), rr - 1.3)); item(Q.bench, p, yaw(mul(dir(t), -1))); if (k % 2 === 0) item(Q.planter, add(mid, mul(dir(t + 24), rr - 1.2)), 0); } blob(o, mid, rr + 1); cleared.push({ a: mid, b: mid, m: rr + 1 });
      if (W[0]) { const w = W[0], p = add(add(w.e, mul(w.u, 2.4)), mul(left(w.u), 2.6)); item(Q.board, p, yaw(mul(w.u, -1))); o.take(p); }
      const angs = [a, a + 90, a + 180, a + 270], pl = find(o, big ? 26 : 18, big ? 18 : 13, { near: W[0] ? W[0].p : mid, angles: angs, edge: 4 }); if (pl) { play(o, pl); spur(o, pl); }
      if (big) { const c = find(o, 22, 13, { near: W[1] ? W[1].p : mid, angles: angs, edge: 5 }); if (c) { surf('tarmac', c.q); item(Q.court, c.c, yaw(c.v), 1); claim(o, c, 1); spur(o, c); } const p = find(o, 66, 44, { angles: angs, edge: 4, tries: 3000 }) || find(o, 50, 34, { angles: angs, edge: 4, tries: 3000 }); if (p) pitch(o, p, false); for (let k = 0; k < 5; k++) { const t = find(o, 3, 3, { near: pl ? pl.c : mid, edge: 5, tries: 60 }); if (t) { item(Q.picnic, t.c, o.r() * 360); claim(o, t, 1); } } }
      furnish(o, { lamps: 27, benches: big ? 34 : 24, trees: 13 }); clumps(o, Math.round(o.a / 1300), 0.6); shrubs(o, Math.round(o.a / 90));
    },
    pitch(o, poly) {
      const a = lieOf(o, poly), W = waysIn(o, 2, 60); let p = null; for (const [w, d] of [[108, 70], [98, 62], [86, 54], [74, 46], [60, 38]]) { p = find(o, w, d, { angles: [a, a + 90, a + 180, a + 270], edge: 1.6, tries: 6000 }); if (p) break; } if (p) pitch(o, p);
      for (const w of W) { open(w, 3); path(o, [w.e, add(w.e, mul(w.u, 7))], 3, 'tarmac'); } if (p && o.a > 9000) { const c = find(o, 24, 14, { near: W[0] ? W[0].p : p.c, angles: [a, a + 90], edge: 2 }); if (c) { item(o.r() < 0.5 ? Q.muga : Q.court2, c.c, yaw(c.v)); surf('tarmac', c.q); claim(o, c); spur(o, c); } }
      if (p) for (const s of [-1, 1]) for (const z of [1]) { const k = p.at(s * 6, z * (p.d / 2 + 1.2)); if (o.din(k) > 1) item(Q.bench, k, yaw(mul(p.v, -1))); } clumps(o, Math.round(o.a / 2500), 0.4); furnish(o, { lamps: 0, benches: 0 });
    },
    allotments(o) {
      // Let out a plot at a time over eighty years: rows that bend with the land, no two plots alike, grass paths trodden
      // between them, and everything that isn't dug is rough grass, brambles and old fruit trees.
      const r = o.r, W = waysIn(o, 2, 45); if (!W.length) { const l = laneWay(o); if (l) W.push(l); }
      const a = o.ang + (r() - 0.5) * 14, u = dir(a), v = left(u), span = Math.max(o.box[2] - o.box[0], o.box[3] - o.box[1]), ph = r() * 6, amp = 3 + r() * 3;
      const at = (x, z) => add(o.c, add(mul(u, x), mul(v, z + amp * Math.sin(x / 26 + ph + z / 60)))), free = (p, e) => o.din(p) > e && land.laneAt(p) > 1.5;
      // The way in, and one stony track winding up the middle with a turning place by the hut.
      let run = [], best = []; for (let x = -span; x <= span; x += 3) { if (free(at(x, 0), 4.5)) run.push(at(x, 0)); else { if (run.length > best.length) best = run; run = []; } } if (run.length > best.length) best = run;
      if (best.length > 3) path(o, best, 2.6, 'gravel'); for (const w of W) { open(w, 3.2); if (best.length > 3) joinUp(o, w, best, 2.6, 'gravel'); else path(o, [w.e, w.p], 2.6, 'gravel'); }
      const hut = find(o, 9, 7, { near: W[0] ? W[0].p : o.c, angles: [a, a + 90], edge: 2.5, gap: 0.4, tries: 900 }); if (hut) { surf('gravel', hut.q); claim(o, hut, 0.3); item(I.shed, hut.at(-2.2, 1.6), yaw(mul(hut.v, -1)), 1.15); item(Q.butt, hut.at(0.2, 2.4), 0); item(Q.picnic, hut.at(2.4, 1.2), r() * 40); item(Q.board, hut.at(3.6, -2.6), yaw(mul(hut.v, -1))); item(Q.pallets, hut.at(-3.6, -2), r() * 90); }
      let n = 0; const beds = (P, w, d) => { // dug ground: beds of different lengths, some lying fallow, crops in broken rows
        const across = r() < 0.7; let t = 0.5 + r() * 0.5; const L = across ? d : w, X = across ? w : d; while (t < L * (0.62 + r() * 0.12)) { const bw = 0.9 + r() * 1.9; if (t + bw > L - 0.4) break; const e0 = 0.35 + r() * 0.5, e1 = X - 0.35 - (r() < 0.3 ? r() * X * 0.4 : r() * 0.5), k = (x, y) => across ? P(x, y) : P(y, x); if (r() < 0.86) { const j = () => (r() - 0.5) * 0.22; surf('soil', [k(e0 + j(), t + j()), k(e1 + j(), t + j()), k(e1 + j(), t + bw + j()), k(e0 + j(), t + bw + j())]); if (r() < 0.72) for (let x = e0 + 0.5; x < e1 - 0.3; x += 0.75 + r() * 0.7) if (r() < 0.7) item('crop', k(x, t + bw / 2 + j()), r() * 360, 0.16 + r() * 0.3); } t += bw + 0.45 + r() * 0.5; } };
      for (let z = -span + r() * 8, row = 0; z < span; row++) {
        const deep = 10 + r() * 6; for (let x = -span + r() * 5; x < span;) {
          const w = 4.6 + r() * 4.4, d = deep * (0.72 + r() * 0.28), m = at(x + w / 2, z + deep / 2), ta = norm(sub(at(x + w, z + deep / 2), at(x, z + deep / 2))), bx = box(m, dir(Math.atan2(ta[1], ta[0]) * 180 / Math.PI + (r() - 0.5) * 6), w, d);
          if (!fits(o, bx, 2.4, 0.25)) { x += 1.2; continue; } x += w + 0.8 + r() * 0.9; if (r() < 0.1) continue;   // given up: gone back to grass
          claim(o, bx, 0.15); n++; const f = row & 1 ? 1 : -1, P = (px, py) => bx.at(px - w / 2, f * (py - d / 2)), kind = r();
          if (kind < 0.14) { for (let i = 0; i < 9; i++) item(r() < 0.12 ? I.tree1 : 'bramble', P(0.6 + r() * (w - 1.2), 0.6 + r() * (d - 1.2)), r() * 360, 0.35 + r() * 0.9); if (r() < 0.6) item(I.shed2, P(w / 2, d - 1.5), r() * 360, 0.85); }
          else { if (kind < 0.26) { for (let i = 0; i < 3; i++) item(r() < 0.5 ? I.tree1 : I.maple, P(1.3 + r() * (w - 2.6), 1.5 + i * (d - 4) / 3), r() * 360, 0.34 + r() * 0.2); surf('soil', [P(0.4, 0.5), P(w * 0.5, 0.4), P(w * 0.48, 2.4), P(0.5, 2.5)]); } else beds(P, w, d);
            const sx = r() < 0.5 ? 1.4 : w - 1.4; if (r() < 0.78) { item(r() < 0.4 ? I.shed : I.shed2, P(sx, d - 1.4), yaw(mul(bx.v, -f)) + (r() < 0.35 ? 90 : 0) + (r() - 0.5) * 12, 0.75 + r() * 0.15); if (r() < 0.6) item(Q.butt, P(sx > w / 2 ? sx - 1.7 : sx + 1.7, d - 0.7), 0); }
            const oth = sx > w / 2 ? 1 : w - 1; if (r() < 0.18) item(I.picnic, P(oth, d - 1.6), r() * 90, 0.9); else if (r() < 0.25) item(['aq3yi1vb', 'e5ouoosj', 'temg16f7', 'f2kzmz5t'][Math.floor(r() * 4)], P(oth, d - 1), r() * 360, 0.85); if (r() < 0.3) item([I.pot, I.pot2][Math.floor(r() * 2)], P(oth, d - 2.6), 0); }
          // What marks one plot from the next, where anything does.
          const edge = r(); for (const sx of [0, w]) { const e = r(); if (e < 0.16) bound('hedge', 0.8 + r() * 0.4, P(sx, 0.2), P(sx, d * (0.5 + r() * 0.5))); else if (e < 0.34) bound('rail', 0.9, P(sx, 0), P(sx, d)); else if (e < 0.42) bound('chain', 1.0, P(sx, 0), P(sx, d)); } if (edge < 0.15) bound('picket', 0.8, P(0, 0), P(w * 0.6, 0));
        }
        z += deep + (row & 1 ? 3 + r() * 2.5 : 1.1 + r() * 0.8);
      }
      // Hedgerow and trees round the outside, thick in some places and gone in others, then brambles wherever's left.
      for (const q of o.cells) { const p = o.P(q), d = o.din(p); if (d < 1 || d > 3.2 || r() > 0.2 || Math.sin(p[0] * 0.09 + ph) + Math.sin(p[1] * 0.07) < -0.9 || o.busy(p) || land.laneAt(p) < 1.2 || land.roadAt(p) < 1.6) continue; if (r() < 0.16) { item([I.tree1, I.tree2, I.maple][Math.floor(r() * 3)], p, r() * 360, 0.55 + r() * 0.45); blob(o, p, 1.9); } else { item('bramble', p, r() * 360, 0.8 + r() * 0.9); blob(o, p, 0.8); } }
      for (let k = 0; k < o.a / 26; k++) { const p = o.P(o.cells[Math.floor(r() * o.cells.length)]); if (o.din(p) < 1.6 || !okSpot(o, p, 0.8)) continue; const big = r() < 0.14; item(big ? [I.tree1, I.tree2, I.conifer][Math.floor(r() * 3)] : 'bramble', p, r() * 360, big ? 0.6 + r() * 0.4 : 0.45 + r() * 0.9); blob(o, p, big ? 2 : 0.7); }
      o.note = `${n} allotments`;
    },
    cemetery(o, poly) {
      const old = o.kind === 'churchyard', W = waysIn(o, old ? 2 : 2, 50), a = lieOf(o, poly), u = dir(a), v = left(u); const reach = (d) => { let t = 0; while (t < 300 && o.din(add(o.c, mul(d, t + 1))) > 7) t++; return add(o.c, mul(d, t)); }, ends = [u, mul(u, -1), v, mul(v, -1)].map(reach); const ringPts = smooth(loop(o, old ? 6 : 8), true, 2);
      if (!old) path(o, ringPts, 2.6, 'tarmac', true); path(o, [ends[0], o.c, ends[1]], old ? 2 : 3, old ? 'flags' : 'tarmac'); path(o, [ends[2], o.c, ends[3]], 2, old ? 'flags' : 'tarmac'); for (const w of W) { gateway(o, w, 3.2); joinUp(o, w, old ? [...ends, o.c] : ringPts, 2.6, old ? 'flags' : 'tarmac'); }
      let n = 0; const span = 140; for (let z = -span; z < span; z += 2.9) for (let x = -span; x < span; x += 1.35) { const p = add(o.c, add(mul(u, x + (old ? (o.r() - 0.5) * 0.5 : 0)), mul(v, z + (old ? (o.r() - 0.5) * 0.7 : 0)))); if (o.din(p) < 3 || land.laneAt(p) < 2 || o.busy(p) || o.busy(add(p, mul(u, 0.7))) || o.busy(add(p, mul(u, -0.7)))) continue; const block = Math.sin(p[0] * 0.05) + Math.sin(p[1] * 0.061 + 1); if (block < (old ? -0.5 : -0.1) || o.r() < (old ? 0.45 : 0.3)) continue; const w = 0.26 + o.r() * 0.12, t = old ? (o.r() - 0.5) * 0.25 : 0, k = norm(add(u, mul(v, t))); bound('grave', 0.65 + Math.floor(o.r() * 6) * 0.1, add(p, mul(k, -w)), add(p, mul(k, w))); o.take(p); n++; }
      o.note = `${n} graves`; furnish(o, { lamps: old ? 0 : 45, benches: old ? 30 : 50, trees: old ? 0 : 16 }); for (let k = 0; k < (old ? 12 : 26); k++) { const p = o.P(o.cells[Math.floor(o.r() * o.cells.length)]); if (okSpot(o, p, 1.5) && o.din(p) > 2.5) { item(o.r() < 0.5 ? I.conifer : I.conifer2, p, o.r() * 360, 0.7 + o.r() * 0.35); blob(o, p, 1.6); } }
    },
    school(o, poly) {
      const W = waysIn(o, 2, 55), a = lieOf(o, poly), angs = [a, a + 90, a + 180, a + 270], near = W[0] ? W[0].p : o.c, big = o.a > 9000; let h = null; for (const w of big ? [54, 42] : [42, 30]) { h = find(o, w, 20, { near, angles: angs, edge: 6, tries: 3000 }); if (h) break; } if (!h) return; claim(o, h, 0.5);
      // Its front (local -d side) faces the way in where it can.
      const f = dot(h.v, sub(near, h.c)) > 0 ? 1 : -1, y = yaw(mul(h.v, f)); item(Q.office, h.c, y); for (const s of [-1, 1]) if (h.w > 40 || s < 0) item(Q.block, h.at(s * (9.3 + 5.4), 0), y); if (h.w > 50) for (const s of [-1, 1]) item(Q.block, h.at(s * (9.3 + 16.1), 0), y);
      for (const w of W) { gateway(o, w, 3.4); joinUp(o, w, [h.at(0, f * (h.d / 2 + 0.5))], 3, 'tarmac'); }
      const yard = find(o, big ? 42 : 30, big ? 26 : 18, { near: h.c, angles: angs, edge: 3, gap: 0.6, tries: 3000 }); if (yard) { surf('tarmac', yard.q); claim(o, yard); spur(o, yard, 2.4); const l = (x0, z0, x1, z1) => { const q = norm([x1 - x0, z1 - z0]), n = mul(left(q), 0.04); surf('line', [add([x0, z0], n), add([x1, z1], n), sub([x1, z1], n), sub([x0, z0], n)].map((k) => yard.at(k[0], k[1])), 3); }; const nx = yard.w / 2 - 3, nz = yard.d / 2 - 3; l(-nx, -nz, nx, -nz); l(-nx, nz, nx, nz); l(-nx, -nz, -nx, nz); l(nx, -nz, nx, nz); l(-nx / 3, -nz, -nx / 3, nz); l(nx / 3, -nz, nx / 3, nz); for (let k = 0; k < 20; k++) { const a = k * Math.PI / 10, b = a + Math.PI / 10; l(Math.cos(a) * 2, Math.sin(a) * 2, Math.cos(b) * 2, Math.sin(b) * 2); } item(Q.bench, yard.at(yard.w / 2 - 1, 3), yaw(mul(yard.u, -1))); item(Q.bench, yard.at(yard.w / 2 - 1, -3), yaw(mul(yard.u, -1))); item(Q.bin2, yard.at(yard.w / 2 - 1, 0), 0); }
      const p = find(o, 60, 40, { angles: angs, edge: 3, tries: 4000 }) || find(o, 44, 30, { angles: angs, edge: 3, tries: 4000 }); if (p) pitch(o, p, false); furnish(o, { lamps: 24, benches: 0, trees: 0 }); clumps(o, Math.round(o.a / 1800), 0.3);
    },
    carpark(o, poly) {
      const W = waysIn(o, 1, 30), a = lieOf(o, poly), u = dir(a), v = left(u), back = W.length ? null : laneWay(o), w = W[0] || back; if (back) o.ways.push(back); if (w) { open(w, 6); if (!back) D.drops.push({ p: add(w.e, mul(w.u, -0.8)), w: 5.2 }); path(o, [w.e, w.p, add(w.p, mul(w.u, 4))], 5.4, 'tarmac'); }
      // Double rows of bays across the land, six metres between them to drive.
      const BW = 2.5, BD = 4.8, span = 130; let n = 0, used = 0, dis = 0; const L = (p, q) => { const d = norm(sub(q, p)), k = mul(left(d), 0.05); surf('line', [add(p, k), add(q, k), sub(q, k), sub(p, k)], 3); };
      for (let z = -span; z < span; z += BD * 2 + 6.2) for (const s of [1, -1]) for (let x = -span; x < span; x += BW) { const c = add(o.c, add(mul(u, x), mul(v, z + s * BD / 2))), b = box(c, u, BW, BD); if (!each(b, 0, (p) => o.din(p) > 1.0 && land.laneAt(p) > 1 && !o.busy(p), 1.2)) continue; const out = b.at(0, s * (BD / 2 + 3)); if (o.din(out) < 0.8) continue; const d = dis < 3 && w && len(sub(c, w.p)) < 40 && ++dis; n++; L(b.at(-BW / 2, -BD / 2), b.at(-BW / 2, BD / 2)); L(b.at(BW / 2, -BD / 2), b.at(BW / 2, BD / 2)); L(b.at(-BW / 2, -s * BD / 2), b.at(BW / 2, -s * BD / 2)); if (d) { L(b.at(-BW / 2 + 0.2, -1.6), b.at(BW / 2 - 0.2, 1.6)); L(b.at(-BW / 2 + 0.2, 1.6), b.at(BW / 2 - 0.2, -1.6)); } b.taken = !d && o.r() < 0.5; if (b.taken) { used++; S.parked.push({ at: b.at((o.r() - 0.5) * 0.25, (o.r() - 0.5) * 0.4), yaw: yaw(mul(v, o.r() < 0.75 ? -s : s)), k: Math.floor(o.r() * 997), s: -1, side: 0, t: 0, park: 1, van: o.r() < 0.07 ? 1 : 0 }); } blobBox(o, b); }
      const c = []; for (const q of o.cells) { const p = o.P(q); if (o.din(p) > 0.6 && o.din(p) < 1.6 && land.roadAt(p) > 0.8 && land.laneAt(p) > 1 && !o.busy(p)) c.push(p); } const put = []; for (let k = 0; k < c.length && put.length < 10; k++) { const p = c[Math.floor(o.r() * c.length)]; if (put.some((q) => len(sub(p, q)) < 24)) continue; put.push(p); lamp(p, norm(sub(o.c, p))); } if (w) { const m = add(add(w.e, mul(w.u, 3)), mul(left(w.u), 4)); if (o.din(m) > 0.5 && !o.busy(m)) item('abdkla9i', m, yaw(mul(w.u, -1))); }
      o.note = `${n} bays, ${used} taken, ${dis} disabled`;
    },
    garages(o) { wayFor(o, 1, 'tarmac'); const a = o.ang, u = dir(a), v = left(u); let n = 0; for (const s of [1, -1]) for (let x = -80; x < 80; x += 9.6) for (let z = 0; z < 60; z += 2) { const b = box(add(o.c, add(mul(u, x), mul(v, s * z))), u, 9.4, 3); if (!fits(o, b, 1.2, 0)) continue; const far = box(add(b.c, mul(v, s * 2)), u, 9.4, 3); if (fits(o, far, 1.2, 0)) continue; if (z < 4) continue; item(Q.garage2, b.c, yaw(mul(v, -s))); claim(o, b, 0.2); n++; break; } o.note = `${n} garage blocks`; for (let k = 0; k < 4; k++) { const p = o.P(o.cells[Math.floor(o.r() * o.cells.length)]); if (okSpot(o, p, 1)) { item(k ? Q.pallets : Q.skip2, p, o.r() * 360); blob(o, p, 2); } } },
    dene(o) { const W = waysIn(o, 5, 70).slice().sort((a, b) => a.p[1] - b.p[1]); for (const w of W) { open(w, 2); path(o, [w.e, w.p], 1.7, 'gravel'); } for (let k = 1; k < W.length; k++) link(o, W[k - 1].p, W[k].p, 1.7, 'gravel'); furnish(o, { lamps: 0, benches: 90, trees: 0 }); },
    yard(o) {
      const gate = wayFor(o, 2, 'concrete');
      const r = o.r, angs = [o.ang, o.ang + 90, o.ang + 180, o.ang + 270]; let ranks = 0;
      // Years of patching: tarmac, bare earth and newer concrete laid over the old slab, and weeds in the corners.
      for (let k = 0; k < o.a / 260; k++) { const w = 5 + r() * 12, b = find(o, w, 4 + r() * 8, { angles: angs, edge: 0.6, gap: 0, tries: 12 }); if (b) surf(r() < 0.45 ? 'tarmac' : r() < 0.6 ? 'soil' : 'concrete', b.q); }
      for (let k = 0; k < o.a / 70; k++) { const p = o.P(o.cells[Math.floor(r() * o.cells.length)]); if (o.din(p) > 3.5 || o.din(p) < 1 || !okSpot(o, p, 0.6)) continue; const w = 1.4 + r() * 2.4, t = r(); if (t < 0.45) item('bramble', p, t * 800, 0.3 + w * 0.09); }
      // Ranks of containers with room for a lorry between them, then stacks of pallets and skips.
      if (o.a > 700) for (let k = 0, want = Math.min(16, Math.round(o.a / 420)); k < want; k++) {
        const n = 3 + Math.floor(r() * 5), b = find(o, n * 2.75 + 0.6, 6.8, { angles: angs, edge: 2.2, gap: k % 3 ? 4.5 : 1.5, tries: 160 }); if (!b) continue; ranks++;
        const p0 = Math.floor(r() * 5); for (let q = 0; q < n; q++) { if (r() < 0.12) continue; const c = b.at((q - (n - 1) / 2) * 2.75, (r() - 0.5) * 0.4), y = yaw(b.v) + (r() < 0.5 ? 180 : 0) + (r() - 0.5) * 1.6; item('container.' + (r() < 0.5 ? p0 : Math.floor(r() * 5)), c, y); if (r() < 0.3) item('container.' + Math.floor(r() * 5), c, y, 0.995); } claim(o, b, 0.6);
      }
      if (o.a > 500) for (let k = 0; k < Math.min(14, o.a / 500); k++) { const b = find(o, 7.5, 4.5, { angles: angs, edge: 1.4, gap: 2, tries: 120 }); if (!b) continue; for (let x = -1; x <= 1; x++) for (const z of [-0.9, 0.9]) if (r() < 0.8) item(Q.pallets, b.at(x * 2.3, z), yaw(b.v) + (r() - 0.5) * 8); claim(o, b, 0.4); }
      for (let k = 0; k < Math.min(110, o.a / 80); k++) { const p = o.P(o.cells[Math.floor(o.r() * o.cells.length)]), m = [Q.pallets, Q.pallets, Q.skip, Q.skip2, Q.dumpster, 'hdig1uy1'][Math.floor(o.r() * 6)]; if (o.din(p) > 3 || o.din(p) < 1.6 || !okSpot(o, p, 1.8)) continue; item(m, p, Math.round(o.r() * 4) * 90 + o.ang); blob(o, p, 2.4); }
      o.note = `${ranks} ranks of containers`; if (!gate) o.note += ', no way in found';
    },
    service(o) { if (o.a > 400) wayFor(o, 1, 'concrete'); for (let k = 0; k < Math.min(60, o.a / 45); k++) { const p = o.P(o.cells[Math.floor(o.r() * o.cells.length)]); if (o.din(p) > 2.4 || o.din(p) < 1.3 || !okSpot(o, p, 1.2)) continue; item(o.r() < 0.75 ? 'bin.trade' : Q.pallets, p, Math.round(o.r() * 4) * 90 + o.ang); blob(o, p, 1.8); } },
    green(o) {
      const W = waysIn(o, 4, 35); if (!W.length) { const l = laneWay(o); if (l) W.push(l); } for (const w of W) open(w, 2.4);
      // Nobody can get to it: it's left to the trees.
      if (!W.length) { clumps(o, Math.max(2, Math.round(o.a / 260)), 0.5); o.note = 'a wood behind the houses'; return; }
      // A big one has a path all the way round it; a small one a path across, or in to a bench in the middle.
      const round = o.a > 2600 ? smooth(loop(o, 7), true, 2) : null; if (round && round.every((p, i) => { const q = round[(i + 1) % round.length]; for (let k = 0; k <= 4; k++) if (o.din(lerp(p, q, k / 4)) < 2.5) return false; return true; })) { path(o, round, 1.6, 'tarmac', true); for (const w of W) joinUp(o, w, round, 1.8, 'tarmac'); }
      else if (W.length === 1) joinUp(o, W[0], [add(o.c, [0.01, 0])], 1.8, 'tarmac');
      else { const m = add(o.c, [0.01, 0]); for (const w of W) joinUp(o, w, [m], 1.8, 'tarmac'); } if (o.a > 2500 && o.r() < 0.6) { const pl = find(o, 15, 11, { angles: [o.ang, o.ang + 90, o.ang + 180, o.ang + 270], edge: 5 }); if (pl) { play(o, pl); spur(o, pl, 1.5); } } furnish(o, { lamps: 26, benches: 30, trees: 0 });
    },
    common(o) { const W = waysIn(o, 4, 80); for (const w of W) { open(w, 2.4); } if (W.length) { const R2 = smooth(loop(o, 14), true, 2); path(o, R2, 1.6, 'gravel', true); for (const w of W) { joinUp(o, w, R2, 1.8, 'gravel'); } } furnish(o, { lamps: 0, benches: 60, trees: 0 }); clumps(o, Math.round(o.a / 3500), 0.3); },
  };
  // The quay: a setted edge with bollards along the water, a road behind it, and stacks of containers, pallets and
  // drums standing about the hardstanding, half of it not used any more.
  layouts.quay = (o) => {
    const edge = RIVER.slice(0, 11).map((p) => [p[0], p[1]]), cs = [0]; for (let i = 1; i < edge.length; i++) cs.push(cs[i - 1] + len(sub(edge[i], edge[i - 1]))); const r = o.r, end = cs[cs.length - 1];
    const E = (t, off) => { const q = atS(edge, cs, Math.min(end, Math.max(0, t))), n = left(q.d); return add(q.p, mul(n[1] > 0 ? n : mul(n, -1), off)); }, inn = (p, m) => o.din(p) > m;
    let road = [], best = []; for (let t = 0; t <= end; t += 5) { const p = E(t, 15); if (inn(p, 4)) road.push(p); else { if (road.length > best.length) best = road; road = []; } } if (road.length > best.length) best = road;
    for (let t = 0; t < end; t += 5) { const q = [E(t, 0.4), E(t + 5, 0.4), E(t + 5, 8.5), E(t, 8.5)]; if (inn(E(t + 2.5, 4.5), 2.5)) surf('setts', q); if (inn(E(t, 1.6), 0.3) && t % 15 < 5) item(Q.bollard, E(t, 1.5), 0, 0.8); if (t % 40 < 5 && inn(E(t, 10), 3)) { lamp(E(t, 10), norm(sub(E(t, 0), E(t, 10)))); o.take(E(t, 10)); } }
    if (best.length > 4) { path(o, best, 6, 'concrete'); const W = waysIn(o, 3, 120); for (const w of W) { open(w, 6); joinUp(o, w, best, 5.4, 'concrete'); } }
    let boxes = 0, stacks = 0; for (let k = 0; k < Math.round(o.a / 1300); k++) {
      const rows = 1 + Math.floor(r() * 2), n = 3 + Math.floor(r() * 5), b = find(o, n * 2.75 + 2, rows * 6.7 + 2, { near: o.P(o.cells[Math.floor(r() * o.cells.length)]), angles: [o.ang, o.ang, o.ang + 90], edge: 3, gap: 2, tries: 260 }); if (!b) continue; claim(o, b, 0.5); stacks++;
      for (let j = 0; j < rows; j++) for (let i = 0; i < n; i++) { if (r() < 0.16) continue; const c = b.at((i - (n - 1) / 2) * 2.75, (j - (rows - 1) / 2) * 6.7 + (r() - 0.5) * 0.3), y = yaw(b.v) + (r() < 0.5 ? 180 : 0) + (r() - 0.5) * 1.6; item('container.' + Math.floor(r() * 5), c, y); boxes++; if (r() < 0.42) { item('container.' + Math.floor(r() * 5), c, y + (r() - 0.5) * 2, 0.995); boxes++; } } }
    for (let k = 0; k < o.a / 700; k++) { const c = o.P(o.cells[Math.floor(r() * o.cells.length)]), kind = r(), m = 2 + Math.floor(r() * 6); if (!okSpot(o, c, 2.5)) continue; if (kind < 0.12) { item(r() < 0.5 ? Q.skip : Q.skip2, c, r() * 360); blob(o, c, 2.4); continue; } for (let i = 0; i < m; i++) { const p = add(c, mul(dir(i * 67 + r() * 30), 0.3 + Math.sqrt(i) * 0.95)); if (okSpot(o, p, 0.4)) item(kind < 0.45 ? Q.pallets : kind < 0.75 ? 'temg16f7' : r() < 0.5 ? 'e5ouoosj' : 'hyzjz418', p, r() * 360); } blob(o, c, 2.6); }
    for (let k = 0; k < 16; k++) { const b = find(o, 3, 6, { near: best[Math.floor(r() * best.length)] || o.c, angles: [o.ang, o.ang + 90], edge: 2, gap: 0.6, tries: 120 }); if (!b) continue; claim(o, b, 0.4); S.parked.push({ at: b.c, yaw: yaw(b.v), k: Math.floor(r() * 997), s: -1, side: 0, t: 0, park: 1, van: r() < 0.7 ? 1 : 0 }); }
    // The hardstanding was laid in bits: patches of tarmac, and gravel where it's broken up.
    for (let k = 0; k < o.a / 900; k++) { const p = o.P(o.cells[Math.floor(r() * o.cells.length)]), w = 4 + r() * 12, b = box(p, dir(o.ang), w, 3 + r() * 9); if (each(b, 0.5, (q) => o.din(q) > 0.5 && !o.busy(q), 1.5)) surf(r() < 0.6 ? 'concrete' : 'gravel', b.q); }
    o.note = `${boxes} containers in ${stacks} stacks`;
  };
  layouts.churchyard = layouts.cemetery; const blobBox = (o, b) => each(b, 0, (p) => o.take(p), 0.8);
  const laneWay = (o) => { let b = null, bd = 1e9; for (const q of o.cells) { const p = o.P(q), d = land.laneAt(p); if (d < bd && d > 0) { bd = d; b = p; } } if (!b || bd > 3) return null; let out = null; for (let a = 0; a < 360; a += 10) { const u = dir(a), v = land.laneAt(add(b, mul(u, 1))); if (!out || v < out.v) out = { v, u }; } return { p: add(b, mul(out.u, -2)), e: add(b, mul(out.u, bd)), u: mul(out.u, -1) }; };

  /** A gateway a lorry or a car can use, from the street if the land meets one, else from the lane behind. */
  const wayFor = (o, most, m) => {
    // Wide enough for a lorry all the way in, or it's no gateway: look at plenty of places and keep the best few apart.
    const clear = (w) => { for (let t = 1.2; t <= 9; t += 0.8) for (const s of [-2.6, 0, 2.6]) { const p = add(add(w.e, mul(w.u, t)), mul(left(w.u), s)); if (o.din(p) < 0.4 || land.roadAt(p) < 0) return false; } return true; };
    const some = waysIn(o, 40, 6).filter(clear), W = []; for (const w of some) if (W.length < most && !W.some((q) => len(sub(q.p, w.p)) < 60)) W.push(w);
    const back = W.length ? null : laneWay(o); if (back && clear(back)) W.push(back); o.ways = W;
    for (const w of W) { open(w, 6); if (w !== back) D.drops.push({ p: add(w.e, mul(w.u, -0.8)), w: 5.2 }); path(o, [add(w.e, mul(w.u, 0.35)), w.p, add(w.p, mul(w.u, 6))], 5.4, m); } return W.length > 0;
  };

  // ---- every piece: the named polygons, then the patches between the streets.
  const all = []; OPEN.forEach((o, i) => { const b = bbox(o.pts).map((v, k) => v + (k < 2 ? -18 : 18)), cells = []; for (let j = Math.max(0, Math.floor(b[1] - GZ)); j <= Math.min(GH - 1, Math.ceil(b[3] - GZ)); j++) for (let k = Math.max(0, Math.floor(b[0] - GX)); k <= Math.min(GW - 1, Math.ceil(b[2] - GX)); k++) { const p = [GX + k + 0.5, GZ + j + 0.5]; if (G.grown[j * GW + k] === i + 1 && land.roadAt(p) > 0 && land.laneAt(p) > 0) cells.push(j * GW + k); } if (cells.length > 60) all.push([piece(o.n, o.k, cells), o.pts]); else report.push(`${o.n}: no land left`); });
  for (const c of G.patches) if (layouts[c.kind] && (c.name || ['green', 'yard', 'service'].includes(c.kind)) && c.a > (c.kind === 'green' ? 700 : 220) && c.a < (c.kind === 'quay' ? 90000 : 60000)) all.push([piece(c.name || `${c.kind} ${c.id}`, c.kind, c.cells), null]);
  for (const [o, poly] of all) { const f = layouts[o.kind]; if (!f) continue; let xx = 0, zz = 0, xz = 0; for (let k = 0; k < o.cells.length; k += 7) { const p = sub(o.P(o.cells[k]), o.c); xx += p[0] * p[0]; zz += p[1] * p[1]; xz += p[0] * p[1]; } o.ang = 0.5 * Math.atan2(2 * xz, xx - zz) * 180 / Math.PI; f(o, poly); if (o.ways.length || o.kind === 'none') reached.add(o.name); if (poly || o.a > 3000) report.push(`${o.name} (${o.kind}, ${o.a} m2): ${o.ways.length} ways in, ${o.paths.length} paths${o.note ? ', ' + o.note : ''}`); }

  // ---- spare land behind the houses: never bare. Self-sown trees, scrub and long grass, lock-ups where a lane reaches it,
  // and what gets dumped; along the back lanes, what's been put out or left.
  const JUNK = ['h8vkfebd', 'h8vkfebd', 'utjv5lg4', 'nkfrsp2p', 'w0wb8wb1', 'f2kzmz5t', 'aq3yi1vb', '6mvh0j4u', 'e5ouoosj', 'temg16f7', 'g1n25dj5'], junk = (rr) => JUNK[Math.floor(rr() * JUNK.length)];
  let filled = 0, dumped = 0, lockups = 0; const stood = new Map(), sp = (p, gap) => { const kx = Math.floor(p[0] / 8), kz = Math.floor(p[1] / 8); for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) for (const q of stood.get(`${kx + a},${kz + b}`) || []) if (len(sub(q.p, p)) < (q.g + gap) / 2) return false; const k = `${kx},${kz}`; if (!stood.has(k)) stood.set(k, []); stood.get(k).push({ p, g: gap }); return true; };
  for (const i of D.items) if (i.p === -1) sp(i.at, 2.2);
  for (const c of G.patches) {
    if (c.name || !['green', 'wood', 'gap', 'verge', 'service', 'yard'].includes(c.kind) || c.a < 14 || c.a > 40000) continue;
    const found = all.find(([o]) => o.cells === c.cells), o = found ? found[0] : piece(`spare ${c.id}`, c.kind, c.cells), rr = rng(`spare ${Math.round(o.c[0])},${Math.round(o.c[1])}`), hard = c.kind === 'service' || c.kind === 'yard', road = c.kind === 'verge';
    let xx = 0, zz = 0, xz = 0; for (let k = 0; k < c.cells.length; k += 3) { const p = sub(o.P(c.cells[k]), o.c); xx += p[0] * p[0]; zz += p[1] * p[1]; xz += p[0] * p[1]; } o.ang = 0.5 * Math.atan2(2 * xz, xx - zz) * 180 / Math.PI;
    if (!road && c.a > 260 && c.a < 6000) { const lw = laneWay(o); if (lw) for (let k = 0; k < (c.a > 900 ? 2 : 1); k++) { const b = find(o, 9.6, 6.2, { near: lw.p, angles: [o.ang, o.ang + 90, o.ang + 180, o.ang + 270], edge: 0.9, gap: 0.6, tries: 500 }); if (!b || len(sub(b.c, lw.p)) > 22) break; surf('concrete', b.q); item(Q.garage2, b.at(0, 1.2), yaw(mul(b.v, -1))); claim(o, b, 0.4); lockups++; } }
    // Rough patches of long grass and bare earth.
    if (!hard) for (let k = 0; k < c.a / 45; k++) { const p = o.P(c.cells[Math.floor(rr() * c.cells.length)]), w = 1.6 + rr() * 2.6, b = box(p, dir(rr() * 180), w, w * (0.6 + rr() * 0.5)); if (o.din(p) < w * 0.75 || !each(b, 0, (q) => o.din(q) > 0.4 && !o.busy(q) && land.laneAt(q) > 0.3, 0.8)) continue; surf(rr() < 0.75 ? 'meadow' : 'soil', b.q); }
    const n = Math.min(900, c.a / (hard ? 34 : road ? 30 : 11));
    for (let k = 0; k < n; k++) {
      const p = o.P(c.cells[Math.floor(rr() * c.cells.length)]), d = o.din(p), lane = land.laneAt(p), rd = land.roadAt(p); if (o.busy(p) || lane < 0.6 || rd < 1.2) continue; const t = rr();
      if (t < (hard ? 0.7 : road ? 0.03 : lane < 5 ? 0.3 : d < 4 ? 0.09 : 0.03)) { if (rd > 5 && sp(p, 2.2)) { item(junk(rr), p, rr() * 360, 0.9 + rr() * 0.25); dumped++; } }
      else if (t < 0.62) { if ((!hard || d < 1.8) && sp(p, 1.4)) { item(rr() < 0.92 ? 'bramble' : I.shrub, p, rr() * 360, 0.6 + rr() * 1.1); filled++; } }
      else if (!hard && d > 1.6 && rd > 2.6 && sp(p, d > 3 ? 5 : 3.6)) { item([I.tree1, I.tree2, I.tree1, I.maple, I.conifer][Math.floor(rr() * 5)], p, rr() * 360, (d > 3 ? 0.8 : 0.5) + rr() * 0.35); filled++; }
    }
  }
  for (const s of net.S) if (s.cls === 'BackLane') { const rr = rng('lane ' + s.name), L = s.cs[s.cs.length - 1]; for (let t = 5 + rr() * 8; t < L - 5; t += 9 + rr() * 16) { const q = atS(s.line, s.cs, t), p = add(q.p, mul(left(q.d), (rr() < 0.5 ? 1 : -1) * (s.w / 2 - 0.45))); if (land.roadAt(p) < 3 || D.gates.some((g) => Math.abs(g.at[0] - p[0]) < 1.5 && Math.abs(g.at[1] - p[1]) < 1.5) || !sp(p, 1.5)) continue; item(rr() < 0.55 ? ['h8vkfebd', 'utjv5lg4', 'utjv5lg4'][Math.floor(rr() * 3)] : junk(rr), p, rr() * 360, 0.85); dumped++; } }
  report.push(`spare land: ${filled} trees and shrubs, ${dumped} things dumped, ${lockups} blocks of lock-ups`);

  // ---- the country round the town: old fields, no two the same size, hedged and gated, with a tree left standing here and there.
  { const f = KIND.indexOf('field'), rr = rng('fields'), isField = (p) => { const q = cellAt(p); return q >= 0 && g[q] === f; }; let hedges = 0, trees = 0;
    const lines = []; for (let x = -1500; x < 1420; x += 85 + rr() * 75) lines.push([[x + (rr() - 0.5) * 60, -690], [x + (rr() - 0.5) * 60, 895]]); for (let z = -650; z < 890; z += 70 + rr() * 60) lines.push([[-1515, z + (rr() - 0.5) * 50], [1425, z + (rr() - 0.5) * 50]]);
    for (const [a, b] of lines) { const L = len(sub(b, a)), u = norm(sub(b, a)), n = left(u), ph = rr() * 6, amp = 2 + rr() * 5, P = (t) => add(add(a, mul(u, t)), mul(n, amp * Math.sin(t / 47 + ph)));
      const ok = (p) => land.roadAt(p) > 3 && land.laneAt(p) > 2.5 && [[0, 0], [3, 0], [-3, 0], [0, 3], [0, -3]].every((d) => { const q = add(p, d); return isField(q) && !D.plotAt(q); });
      let from = null, next = 40 + rr() * 80, tree = rr() * 20; for (let t = 0; t <= L; t += 8) { const p = P(t); if (!ok(p)) { from = null; continue; }
        if (t > next) { next = t + 60 + rr() * 110; from = null; const e = P(t - 8); if (ok(e)) { const q = lerp(e, p, 0.5); if (rr() < 0.6) { bound('rail', 1.1, lerp(e, p, 0.1), lerp(e, p, 0.9)); } else bound('stone', 1.1, q, add(q, mul(u, 0.4))); } from = p; continue; }
        if (from) { bound('hedge', 1.35 + rr() * 0.5, from, p); hedges += 8; if (t > tree && sp(add(p, mul(n, 1.2)), 6)) { tree = t + 14 + rr() * 60; item(rr() < 0.5 ? I.big : I.tree2, add(p, mul(n, 1.2)), rr() * 360, 0.8 + rr() * 0.45); trees++; } } from = p; } }
    report.push(`fields: ${Math.round(hedges)} m of hedge, ${trees} hedgerow trees`); }

  // ---- openings in the walls and railings, and nothing left standing on a path.
  const keep = trim(D.bounds.filter((b) => b.p === -1 && !['stone', 'goal', 'grave'].includes(b.kind)), (p) => !cuts.some((c) => Math.abs(c.p[0] - p[0]) < 5 && Math.abs(c.p[1] - p[1]) < 5 && len(sub(c.p, p)) < c.r)), rest = D.bounds.filter((b) => b.p !== -1 || ['stone', 'goal', 'grave'].includes(b.kind)); D.bounds.length = 0; for (const b of rest) D.bounds.push(b); for (const b of keep) D.bounds.push(b);
  const cell = new Map(); for (const c of cleared) { const q = c.q ? bbox(c.q) : bbox([c.a, c.b]); for (let x = Math.floor((q[0] - c.m) / 16); x <= (q[2] + c.m) / 16; x++) for (let z = Math.floor((q[1] - c.m) / 16); z <= (q[3] + c.m) / 16; z++) { const k = `${x},${z}`; if (!cell.has(k)) cell.set(k, []); cell.get(k).push(c); } }
  const inWay = (p, m) => (cell.get(`${Math.floor(p[0] / 16)},${Math.floor(p[1] / 16)}`) || []).some((c) => c.q ? Math.abs(dot(sub(p, c.c), c.u)) < c.w / 2 + m && Math.abs(dot(sub(p, c.c), c.v)) < c.d / 2 + m : segDist(p, c.a, c.b) < c.m + m);
  // A path's edge that clips the corner of a garden stops at the fence (anything further in still fails the check).
  D.surf = D.surf.filter((q) => { if (q.p !== -1) return true; const c = [(q.q[0][0] + q.q[2][0]) / 2, (q.q[0][1] + q.q[2][1]) / 2], o = D.plotAt(c), rd = land.roadAt(c); if (rd < -0.4 && rd > -1) return false; return !o || Math.min(...o.q.map((a, i) => segDist(c, a, o.q[(i + 1) % 4]))) > 0.8; });
  // How overgrown every square metre is, for the long grass: never a road, a lane, a path or anyone's garden.
  const wild = new Uint8Array(g.length), WILD = { quay: 1, wood: 3, dene: 3, railside: 3, riverside: 2, canalside: 2, common: 2, field: 2, allotments: 2, gap: 2, churchyard: 2, verge: 1, cemetery: 1 }, spare = new Set(), hard = new Uint8Array(g.length); for (const c of G.patches) if (!c.name && c.kind === 'green') for (const q of c.cells) spare.add(q);
  for (const q of D.surf) if (q.p === -1 && !['meadow', 'grass'].includes(q.m)) { const b = bbox(q.q), area2 = (a, b, c) => (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]); for (let z = Math.floor(b[1] - 0.6); z <= b[3] + 0.6; z++) for (let x = Math.floor(b[0] - 0.6); x <= b[2] + 0.6; x++) { const p = [x + 0.5, z + 0.5], i = cellAt(p); if (i < 0 || hard[i]) continue; const sg = area2(q.q[0], q.q[1], q.q[2]) > 0 ? 1 : -1; let inn = true; for (let k = 0; k < 4; k++) { const a = q.q[k], c = q.q[(k + 1) % 4], l = len(sub(c, a)); if (l > 0.01 && sg * area2(a, c, p) / l < -0.55) { inn = false; break; } } if (inn) hard[i] = 1; } }
  for (let i = 0; i < g.length; i++) { const w = spare.has(i) ? 2 : WILD[KIND[g[i]]]; if (!w || hard[i]) continue; const p = [GX + (i % GW) + 0.5, GZ + Math.floor(i / GW) + 0.5]; if (KIND[g[i]] === 'field' && (p[0] < -1480 || p[1] > 860)) continue; if (land.roadAt(p) < 0.8 || land.laneAt(p) < 0.8 || D.plotAt(p)) continue; wild[i] = w; }
  G.wild = wild;
  // The paths people stroll on.
  D.paths = all.filter(([o]) => ['park', 'green', 'common', 'cemetery', 'churchyard', 'quay', 'riverside', 'canalside', 'dene', 'wood', 'allotments', 'school', 'square'].includes(o.kind)).flatMap(([o]) => o.paths).filter((q) => q.w >= 1.6 && q.pts.length > 1);
  const was = D.items.length, left0 = D.items.filter((i) => i.p !== -1 || i.laid || !inWay(i.at, 0.8)); D.items.length = 0; for (const i of left0) D.items.push(i); report.push(`${was - D.items.length} trees and shrubs moved off paths and pitches`);
  return report;
}
