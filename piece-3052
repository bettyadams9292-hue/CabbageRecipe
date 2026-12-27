// Land into properties: every street's two sides cut into plots, a building on each, an address, gardens, and boundaries
// drawn from the plot's own lines. (metres, x east, z north)
import { shrink, add, sub, mul, dot, len, norm, left, lerp, rng, inPoly, bbox, atS, cumul, centroid, ribbon, lineDist } from './geo.mjs';
import { RIVER, CANAL, RAIL, BURN, corridor } from './skeleton.mjs';
import { OPEN, BEHIND } from './streets.mjs';
import { half, HEAD_R } from './network.mjs';
import { H, P, MATES, ENDS, BOARDED } from './houses.mjs';

const C = 0.5, X0 = -1520, Z0 = -700, NX = 5900, NZ = 3200;
const ix = (p) => { const i = Math.floor((p[0] - X0) / C), j = Math.floor((p[1] - Z0) / C); return i < 0 || j < 0 || i >= NX || j >= NZ ? -1 : j * NX + i; };
/** Every half metre of town: metres to the nearest road's land, to the nearest back lane's, and what it's taken by. */
export class Land {
  constructor(net) {
    this.road = new Float32Array(NX * NZ).fill(99); this.lane = new Float32Array(NX * NZ).fill(99); this.own = new Int32Array(NX * NZ);
    for (const s of net.S) {
      const f = s.cls === 'BackLane' || s.cls === 'Footpath' ? this.lane : this.road, h = half(s), reach = h + 48;
      for (let i = 1; i < s.line.length; i++) {
        const a = s.line[i - 1], b = s.line[i], dx = b[0] - a[0], dz = b[1] - a[1], L2 = dx * dx + dz * dz || 1, R = f === this.lane ? 16 : reach;
        const i0 = Math.max(0, Math.floor((Math.min(a[0], b[0]) - R - X0) / C)), i1 = Math.min(NX - 1, Math.ceil((Math.max(a[0], b[0]) + R - X0) / C)), j0 = Math.max(0, Math.floor((Math.min(a[1], b[1]) - R - Z0) / C)), j1 = Math.min(NZ - 1, Math.ceil((Math.max(a[1], b[1]) + R - Z0) / C));
        for (let j = j0; j <= j1; j++) { const pz = Z0 + (j + 0.5) * C; for (let k = i0; k <= i1; k++) { const px = X0 + (k + 0.5) * C; let t = ((px - a[0]) * dx + (pz - a[1]) * dz) / L2; t = t < 0 ? 0 : t > 1 ? 1 : t; const ex = a[0] + dx * t - px, ez = a[1] + dz * t - pz, d2 = ex * ex + ez * ez, q = j * NX + k, m = f[q] + h; if (d2 < m * m) f[q] = Math.sqrt(d2) - h; } }
      }
    }
    // Turning heads: the circle and the pavement round it.
    for (const n of net.nodes) if (n.kind === 'TurningHead') { const st = net.S[n.arms[0].street], h = HEAD_R + st.fw, R = h + 20, [cx, cz] = n.p;
      for (let j = Math.max(0, Math.floor((cz - R - Z0) / C)); j <= Math.min(NZ - 1, Math.ceil((cz + R - Z0) / C)); j++) for (let k = Math.max(0, Math.floor((cx - R - X0) / C)); k <= Math.min(NX - 1, Math.ceil((cx + R - X0) / C)); k++) { const d = Math.hypot(X0 + (k + 0.5) * C - cx, Z0 + (j + 0.5) * C - cz) - h, q = j * NX + k; if (d < this.road[q]) this.road[q] = d; } }
    // Land that isn't for plots (negative: why).
    this.fill(RIVER, -1); this.fill(ribbon(CANAL, 20), -2); this.fill(ribbon(RAIL, 16), -3); this.fill(ribbon(BURN, 12), -4);
    OPEN.forEach((o, i) => this.fill(o.pts, -100 - i)); OPEN.forEach((o, i) => this.reach(o, i)); net.game.streets.forEach((g, i) => this.fill(corridor(g, 0.6), -300 - i));
  }
  /** Land that people go to must be reachable: where no road runs beside it, keep a way through to the nearest ones. */
  reach(o, i) {
    const pts = [], want = o.k === 'park' ? 3 : 2; for (let k = 0; k < o.pts.length; k++) { const a = o.pts[k], b = o.pts[(k + 1) % o.pts.length], L = len(sub(b, a)); for (let t = 0; t < L; t += 3) pts.push(lerp(a, b, t / L)); }
    const near = [], got = []; for (const p of pts) { const d = this.roadAt(p); if (d < 14) near.push(p); } for (const p of near) if (!got.some((q) => len(sub(q, p)) < 70)) got.push(p); if (got.length >= want) return;
    const c = []; for (const p of pts) { let d = this.roadAt(p); if (d < 14 || d > 46) continue; let q = p, out = null; for (let n = 0; n < 60 && this.roadAt(q) > 0.3; n++) { if (!out) { let b = 1e9; for (let a = 0; a < 360; a += 10) { const u = [Math.cos(a * Math.PI / 180), Math.sin(a * Math.PI / 180)], v = this.roadAt(add(q, mul(u, 2))); if (v < b) { b = v; out = u; } } } q = add(q, out); const w = this.ownAt(q); if (w < 0 && w !== -100 - i) { q = null; break; } } if (q && this.roadAt(q) <= 0.3) c.push({ a: add(p, mul(out, -3)), b: q, l: len(sub(q, p)) }); }
    c.sort((a, b) => a.l - b.l); for (const w of c) { if (got.length >= want) break; if (got.some((q) => len(sub(q, w.b)) < 75)) continue; got.push(w.b); this.fill(ribbon([w.a, w.b], 7), -100 - i); }
  }
  fill(poly, v, only = false) {
    const b = bbox(poly);
    for (let j = Math.max(0, Math.floor((b[1] - Z0) / C)); j <= Math.min(NZ - 1, Math.ceil((b[3] - Z0) / C)); j++) {
      const z = Z0 + (j + 0.5) * C, xs = []; for (let i = 0, k = poly.length - 1; i < poly.length; k = i++) { const [xi, yi] = poly[i], [xk, yk] = poly[k]; if ((yi > z) !== (yk > z)) xs.push(xi + (z - yi) * (xk - xi) / (yk - yi)); }
      xs.sort((p, q) => p - q); for (let n = 0; n + 1 < xs.length; n += 2) for (let k = Math.max(0, Math.ceil((xs[n] - X0) / C - 0.5)); k <= Math.min(NX - 1, Math.floor((xs[n + 1] - X0) / C - 0.5)); k++) { const q = j * NX + k; if (!only || !this.own[q]) this.own[q] = v; }
    }
  }
  mix(f, p) { const x = (p[0] - X0) / C - 0.5, z = (p[1] - Z0) / C - 0.5, i = Math.floor(x), j = Math.floor(z); if (i < 0 || j < 0 || i >= NX - 1 || j >= NZ - 1) return 99; const a = x - i, b = z - j, q = j * NX + i; return (f[q] * (1 - a) + f[q + 1] * a) * (1 - b) + (f[q + NX] * (1 - a) + f[q + NX + 1] * a) * b; }
  roadAt(p) { return this.mix(this.road, p); }
  laneAt(p) { return this.mix(this.lane, p); }
  ownAt(p) { const i = ix(p); return i < 0 ? -9 : this.own[i]; }
  free(p) { return this.ownAt(p) === 0 && this.roadAt(p) > -0.3 && this.laneAt(p) > -0.3; }
}

const pick = (r, a) => a[Math.floor(r() * a.length) % a.length], R = (r, a, b) => a + (b - a) * r();

export function plots(net) {
  const land = new Land(net), out = [];
  // Old roads first: their frontages were built first.
  const rank = { Main: 0, Avenue: 1, Residential: 2, Close: 3 }, order = net.S.filter((s) => rank[s.cls] !== undefined && s.p !== '-').sort((a, b) => (a.cls === 'Close' ? -1 : rank[a.cls]) - (b.cls === 'Close' ? -1 : rank[b.cls]) || a.i - b.i);
  for (const st of order) for (const side of [1, -1]) {
    const pid = st.p.includes('/') ? st.p.split('/')[side > 0 ? 0 : 1] : st.p, pr = P[pid]; if (!pr) continue;
    const r = rng(`${st.name}:${side}`), L = st.cs[st.cs.length - 1], off = half(st);
    const F = (s) => { const q = atS(st.line, st.cs, s), n = mul(left(q.d), side); return { p: add(q.p, mul(n, off)), n }; };
    // How deep a plot can run from here: to a lane, half-way to the street behind, or to land that's taken.
    const room = (f, n) => { let t = 1; for (; t < pr.rear; t += 0.5) { const p = add(f, mul(n, t)); if (land.ownAt(p) !== 0 || land.laneAt(p) < 0.05) break; const q = land.roadAt(p); if (t > 4 && q < t - 0.6 && land.roadAt(add(p, n)) < q - 0.6) break; if (q < 0.1 && t > 1) break; } return t - 0.5; };
    const setOf = (id, v) => H[id].own ? 0.2 : v; const own = rng(st.name + ':' + side + ':kinds'), here = pr.kind === 'row' && pr.of.length > 4 ? [pick(own, pr.of), pick(own, pr.of), pick(own, pr.of)] : pr.of; // a street is the work of a builder or two
    let style = pick(r, here), set = R(r, pr.set[0], pr.set[1]), row = 0, s = 0.5, lastEnd = -9, lastAlt = ''; const share = pr.alt ? R(rng(st.name + ':share'), 0.3, 0.65) : 0;
    const okAt = (q) => land.free(add(add(q.p, mul(q.n, 0.6)), mul(left(q.n), -side * 0.45)));
    while (s < L - 4) {
      // What to build next: list of { id, w: plot width, hx: house centre from the plot's start, hw }.
      const start = F(s); if (!okAt(start)) { s += 0.5; continue; }
      const nearStart = !okAt(F(Math.max(0, s - 3))) || s < 4;
      let units = [], tries = 0, built = false, maxN = pr.n ? Math.round(R(r, pr.n[0], pr.n[1])) : 1;
      if (pr.kind === 'row') { style = pick(r, here); if (r() < 0.5) set = R(r, pr.set[0], pr.set[1]); }
      if (style === '4yptulcz') maxN = Math.min(maxN, 2);
      for (; maxN >= 1 && tries < 14; maxN--, tries++) {
        units = [];
        const corner = pr.corner && nearStart && r() < pr.corner && maxN > 3;
        const other = pr.alt ? pr.alt.filter((x) => x[0] !== lastAlt) : [];
        if (other.length && r() < share) { const [id, n2] = pick(r, other), h = H[style = id], near = n2 > 1 ? pr.gap : 1.2, g = r() < 0.5; if (h.pair) units.push({ id, w: h.W + 2 * pr.gap, hx: h.W / 2 + pr.gap, pair: 1 }); else for (let k = 0; k < n2; k++) { const l = k ? 0 : n2 > 1 || g ? pr.gap : near, e = k < n2 - 1 ? 0 : n2 > 1 || !g ? pr.gap : near; units.push({ id, w: h.W + l + e, hx: h.W / 2 + l, driveAt: n2 > 1 ? k : g ? 0 : 1 }); } }
        else if (pr.kind === 'pair') { const h = H[style = pick(r, pr.of)]; units.push({ id: style, w: h.W + 2 * pr.gap, hx: h.W / 2 + pr.gap, pair: 1 }); }
        else if (pr.kind === 'single') { style = pick(r, pr.of.filter((x) => x !== style || pr.of.length === 1)); const h = H[style], g = r() < 0.5; units.push({ id: style, w: h.W + pr.gap + pr.near, hx: h.W / 2 + (g ? pr.gap : pr.near), driveAt: g ? 0 : 1 }); }
        else {
          const e = pr.end || 0;
          for (let k = 0; k < maxN; k++) {
            let id = style; if (pr.kind === 'mix') id = k === 0 && pr.pub && nearStart && r() < pr.pub ? '22j4dcdp' : pick(r, pr.of.filter((x) => !units.length || x !== units[units.length - 1].id));
            if (corner && k === 0) id = 'vfkgffjv';
            const h = H[id]; units.push({ id, w: h.W, hx: h.W / 2 });
          }
          // Looking at the row, its right-hand end is the last house on this side of the street and the first on the other.
          if (pr.kind === 'row') {
            const q = side > 0 ? units.length - 1 : 0, swap = (k, id) => { units[k] = { id, w: H[id].W, hx: H[id].W / 2 }; }, was = (k) => units[k] && units[k].id === style;
            if (corner && side < 0 && r() < 0.5 && !H[style].own) swap(0, pr.front === 'dwarf' && r() < 0.4 ? 'ns006' : 'ns250');
            for (let k = 0; k < units.length; k++) if (was(k) && MATES[style] && r() < 0.12) swap(k, pick(r, MATES[style]));
            const b = BOARDED[pid]; if (b && !H[style].own) { const all = pr.yard && r() < 0.012; for (let k = 0; k < units.length; k++) if (was(k) && (all || r() < b[1] / 100 && (!units[k - 1] || units[k - 1].id !== b[0]))) swap(k, b[0]); }
            if (units.length > 1 && was(q) && ENDS[style]) swap(q, ENDS[style]);
          }
          if (e) { units[0].w += e; units[0].hx += e; units[units.length - 1].w += e; }
        }
        const width = units.reduce((a, u) => a + u.w, 0);
        if (s + width > L - 0.4) continue;
        // A joined row stands on a straight piece of street.
        const a = F(s); let run = width; for (let k = 0; k < 8; k++) { const e = width - len(sub(F(s + run).p, a.p)); run += e; if (Math.abs(e) < 0.004) break; } if (s + run > L - 0.4 || Math.abs(len(sub(F(s + run).p, a.p)) - width) > 0.03) continue;
        const b = F(s + run), bend = Math.acos(Math.min(1, dot(a.n, b.n))) * 180 / Math.PI;
        if (units.length > 1 && bend > (pr.kind === 'row' && !pr.yard ? 9 : 5)) continue;
        const u = norm(sub(b.p, a.p)), n = mul(left(u), side), chord = len(sub(b.p, a.p));
        // Side lines: square to the row inside it, square to the street at its two ends.
        let at = 0; const lines = [{ p: a.p, n: units.length > 1 && bend < 1 ? n : a.n }]; for (const q of units) { at += q.w; lines.push(at >= width - 0.01 ? { p: b.p, n: units.length > 1 && bend < 1 ? n : b.n } : { p: lerp(a.p, b.p, at / width), n }); }
        const depths = lines.map((q) => room(q.p, q.n)), cornerNear = (q, dirn) => land.roadAt(add(add(q.p, mul(q.n, 14)), mul(u, dirn * 5))) < 0.5;
        const D = units.map((q, k) => { let d = Math.min(depths[k], depths[k + 1], room(lerp(lines[k].p, lines[k + 1].p, 0.5), n)); if ((k === 0 && cornerNear(lines[0], -1)) || (k === units.length - 1 && cornerNear(lines[lines.length - 1], 1))) d = Math.min(d, Math.max(20, H[q.id].D + set + 7)); return d; });
        const at0 = set; if (pr.kind === 'row') set = setOf(style, at0);
        const back = units.map((q) => H[q.id].D + set); if (D.some((d, k) => d < back[k] + (pr.yard ? 2.4 : 5))) continue;
        const quads = units.map((q, k) => [lines[k].p, lines[k + 1].p, add(lines[k + 1].p, mul(lines[k + 1].n, D[k])), add(lines[k].p, mul(lines[k].n, D[k]))]);
        const clash = quads.some((q) => { const c = centroid(q), m = (v) => lerp(v, c, 0.03); for (let e = 0; e < 4; e++) { const p0 = m(q[e]), p1 = m(q[(e + 1) % 4]), m2 = Math.ceil(len(sub(p1, p0)) / 1.2); for (let t = 0; t < m2; t++) if (!land.free(lerp(p0, p1, t / m2))) return true; } return !land.free(c); });
        if (clash) continue;
        // The row's front wall stands clear of the street's bend.
        let acc = 0, sag = 0; row++; for (let t = 0; t <= width; t += 0.5) sag = Math.max(sag, 0.06 - land.roadAt(add(lerp(a.p, b.p, t / width), mul(n, set))));
        if (sag > 2.2) continue;
        // On the inside of a bend plots narrow towards the back: the end houses must still fit between their side lines.
        const Q0 = lines[0], Q1 = lines[lines.length - 1], hF = units[0], hL = units[units.length - 1], x0 = hF.hx - H[hF.id].W / 2, x1 = width - hL.w + hL.hx + H[hL.id].W / 2, off = (q, p) => dot(sub(p, q.p), [q.n[1], -q.n[0]]) * side;
        const cn = (x, D0) => add(lerp(a.p, b.p, x / width), mul(n, set + sag + D0)), inA = Math.min(...[0, H[hF.id].D].map((d) => off(Q0, cn(x0, d)))), inB = Math.min(...[0, H[hL.id].D].map((d) => -off(Q1, cn(x1, d))));
        if (inA < -0.06 || inB < -0.06) continue;
        { let c0 = 0, ok = true; units.forEach((q, k) => { const h = H[q.id], m = c0 + q.hx, big = shrink(quads[k], 1.01); for (const [x, d] of [[-0.495, 0], [0.495, 0], [0.495, 0.99], [-0.495, 0.99]]) if (!inPoly(cn(m + x * h.W, d * h.D + 0.03), big)) ok = false; for (const [x, d] of [[-0.5, 0], [0.5, 0], [0.5, 1], [-0.5, 1]]) { const p = cn(m + x * h.W, d * h.D); if (land.roadAt(p) < -0.04 || land.laneAt(p) < -0.04) ok = false; } c0 += q.w; });
          for (const [q, d] of [[Q0, D[0]], [Q1, D[D.length - 1]]]) for (let t = 0; t <= d; t += 0.5) { const p = add(q.p, mul(q.n, t)); if (land.roadAt(p) < -0.2 || land.laneAt(p) < -0.35) ok = false; }
          for (let t = 0; t <= width; t += 0.5) if (land.roadAt(lerp(a.p, b.p, t / width)) < -1.1) ok = false;
          if (!ok) continue; }
        units.forEach((q, k) => {
          const h = H[q.id], mid = lerp(a.p, b.p, (acc + q.hx) / width), front = add(mid, mul(n, set + sag)), face = mul(n, -1), right = [face[1], -face[0]];
          const c = add(front, mul(n, h.D / 2)), fp = [add(front, mul(right, h.W / 2)), add(front, mul(right, -h.W / 2)), add(add(front, mul(right, -h.W / 2)), mul(n, h.D)), add(add(front, mul(right, h.W / 2)), mul(n, h.D))];
          const base = { street: st.i, side, prof: pid, row: `${st.i}:${side}:${row}`, k, of: units.length, model: q.id, h: { p: c, n, face, right, front, yaw: Math.atan2(face[0], face[1]) * 180 / Math.PI, W: h.W, D: h.D, fp }, u, set, first: k === 0, last: k === units.length - 1, r: rng(`${st.name}:${side}:${Math.round(s)}:${k}`) };
          if (q.pair) {
            // Two properties: split down the party wall.
            const mf = lerp(quads[k][0], quads[k][1], 0.5), mb = lerp(quads[k][3], quads[k][2], 0.5);
            out.push({ ...base, id: out.length + 1, s: s + acc + q.w * 0.25, q: [quads[k][0], mf, mb, quads[k][3]], half: 0, driveAt: 0, depth: D[k] }); out.push({ ...base, id: out.length + 1, s: s + acc + q.w * 0.75, q: [mf, quads[k][1], quads[k][2], mb], half: 1, driveAt: 1, depth: D[k], r: rng(`${st.name}:${side}:${Math.round(s)}:b`) });
          } else out.push({ ...base, id: out.length + 1, s: s + acc + q.w / 2, q: quads[k], driveAt: q.driveAt, depth: D[k] });
          acc += q.w;
        });
        quads.forEach((q, k) => land.fill(q, out.length, true)); lastAlt = units[0].id;
        s += run + (pr.kind === 'row' || pr.kind === 'mix' ? (pr.yard ? 1.3 : 0.05) : 0.02); built = true; lastEnd = s; break;
      }
      if (!built) s += 0.75;
    }
  }
  grow(land, out);
  number(net, out);
  return { land, plots: out };
}

/** Gardens run on into land nobody else wants, up to `most` further; named land behind the houses keeps its middle. */
function grow(land, ps, most = 1.5) {
  const keep = BEHIND.map(([, , x, z]) => [x, z]), step = 0.5;
  for (const p of ps) { if (H[p.model].works) continue; p.grew = 0; }
  for (let pass = 0; pass < most / step; pass++) for (const p of ps) {
    if (p.grew === undefined) continue;
    const [f0, f1, b1, b0] = p.q, d0 = norm(sub(b0, f0)), d1 = norm(sub(b1, f1)), W = len(sub(b1, b0)); let ok = W > 3;
    const n = Math.ceil(W / 0.5); for (let k = 0; k <= n && ok; k++) { const t = 0.04 + 0.92 * k / n, q = add(lerp(b0, b1, t), mul(lerp(d0, d1, t), 0.75)); ok = land.free(q) && land.roadAt(q) > 0.6 && !keep.some((c) => len(sub(c, q)) < 17); }
    if (!ok) { p.grew = undefined; continue; }
    const n1 = add(b1, mul(d1, step)), n0 = add(b0, mul(d0, step)); land.fill([b0, b1, n1, n0], p.id, true); p.q = [f0, f1, n1, n0]; p.depth += step; p.grew += step;
  }
}

/** Odd numbers on the left going up the street, even on the right, in order; a block of flats or a parade takes a run of them. */
function number(net, ps) {
  const by = new Map(); for (const p of ps) { const k = net.S[p.street].name; if (!by.has(k)) by.set(k, []); by.get(k).push(p); }
  for (const [, list] of by) for (const side of [1, -1]) { let n = side > 0 ? 1 : 2; for (const p of list.filter((q) => q.side === side).sort((a, b) => a.s - b.s)) { const h = H[p.model], c = h.tower ? 1 : h.pair ? 1 : h.d.length; p.no = Array.from({ length: c }, (_, i) => n + 2 * i); if (side > 0) { /* seen from the road, the left side runs right to left */ } n += 2 * c; } }
}

if (import.meta.url === `file:///${(process.argv[1] || '').replace(/\\/g, '/')}`) {
  const t0 = Date.now(), { build } = await import('./network.mjs'), { Canvas } = await import('./raster.mjs');
  const net = build(), { plots: ps, land } = plots(net), A = process.argv.slice(2).map(Number), K = A[4] || 1, x0 = A[0] || -1500, z1 = A[1] || 880, W = A[2] || 2940, Hh = A[3] || 1560;
  const cv = new Canvas(Math.round(W * K), Math.round(Hh * K), [226, 230, 208]), Q = (p) => [(p[0] - x0) * K, (z1 - p[1]) * K];
  cv.poly(RIVER.map(Q), [150, 190, 215]); for (const o of OPEN) cv.poly(o.pts.map(Q), o.k === 'carpark' ? [180, 180, 180] : [150, 200, 130]); cv.polyline(CANAL.map(Q), 10 * K, [120, 170, 210]); cv.polyline(BURN.map(Q), 5 * K, [120, 170, 210]); cv.polyline(RAIL.map(Q), 9 * K, [110, 40, 40]);
  for (const g of net.game.streets) cv.poly(corridor(g).map(Q), [225, 150, 130]);
  for (const s of net.S) cv.polyline(s.line.map(Q), (s.w + 2 * s.fw) * K, [200, 196, 188]); for (const s of net.S) cv.polyline(s.line.map(Q), s.w * K, s.cls === 'BackLane' ? [150, 130, 115] : [90, 88, 88]);
  const col = { terrace: [178, 84, 60], workshops: [140, 120, 110], victorian: [196, 104, 72], edwardian: [206, 130, 90], pitrow: [160, 80, 80], council: [170, 130, 110], postwar: [150, 140, 160], interwar: [200, 160, 90], villa: [120, 100, 150], modern: [110, 150, 170], shops: [60, 110, 170], highstreet: [40, 90, 170], offices: [90, 90, 140], works: [120, 120, 120] };
  for (const p of ps) { cv.poly(p.q.map(Q), [206, 224, 186]); if (K >= 1.5) cv.polyline([...p.q, p.q[0]].map(Q), 1, [120, 140, 100]); cv.poly(p.h.fp.map(Q), col[p.prof]); }
  cv.save(process.argv[7] || 'Logs/town/plots.png');
  const n = {}; for (const p of ps) n[p.prof] = (n[p.prof] || 0) + 1; console.log(ps.length, 'properties', JSON.stringify(n), `${((Date.now() - t0) / 1000).toFixed(1)} s`);
}
