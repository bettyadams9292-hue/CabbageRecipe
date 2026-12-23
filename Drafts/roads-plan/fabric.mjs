// Stages 2–6: each district's streets from the B rules (Docs/departments/2-roads/B-rules.md), laid field by field off
// the old roads, then blocks, plots and building footprints. Deterministic (seeded by district id). World metres.
const add = (a, b) => [a[0] + b[0], a[1] + b[1]], sub = (a, b) => [a[0] - b[0], a[1] - b[1]], mul = (a, k) => [a[0] * k, a[1] * k];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1], len = (a) => Math.hypot(a[0], a[1]), norm = (a) => mul(a, 1 / (len(a) || 1));
const rot = (a, deg) => { const c = Math.cos(deg * Math.PI / 180), s = Math.sin(deg * Math.PI / 180); return [a[0] * c - a[1] * s, a[0] * s + a[1] * c]; };
const perp = (a) => [-a[1], a[0]];
export function rng(seed) { let h = 2166136261; for (const ch of String(seed)) { h ^= ch.charCodeAt(0); h = Math.imul(h, 16777619); } return () => { h ^= h << 13; h ^= h >>> 17; h ^= h << 5; return ((h >>> 0) % 100000) / 100000; }; }
export const R = (r, a, b) => a + (b - a) * r();
export function inPoly(p, poly) { let c = false; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const [xi, yi] = poly[i], [xj, yj] = poly[j]; if ((yi > p[1]) !== (yj > p[1]) && p[0] < ((xj - xi) * (p[1] - yi)) / (yj - yi) + xi) c = !c; } return c; }
export function segDist(p, a, b) { const d = sub(b, a); const t = Math.max(0, Math.min(1, dot(sub(p, a), d) / (dot(d, d) || 1))); return len(sub(add(a, mul(d, t)), p)); }
export function lineDist(p, pts) { let d = Infinity; for (let i = 1; i < pts.length; i++) d = Math.min(d, segDist(p, pts[i - 1], pts[i])); return d; }
export function densify(pts, step = 4) { const out = [pts[0]]; for (let i = 1; i < pts.length; i++) { const n = Math.max(1, Math.ceil(len(sub(pts[i], pts[i - 1])) / step)); for (let k = 1; k <= n; k++) out.push(add(pts[i - 1], mul(sub(pts[i], pts[i - 1]), k / n))); } return out; }
export function pathLen(pts) { let l = 0; for (let i = 1; i < pts.length; i++) l += len(sub(pts[i], pts[i - 1])); return l; }
function thin(pts, step = 6) { const out = [pts[0]]; let acc = 0; for (let i = 1; i < pts.length; i++) { acc += len(sub(pts[i], pts[i - 1])); if (acc >= step || i === pts.length - 1) { out.push(pts[i]); acc = 0; } } return out; }
/** Pieces of a polyline inside a polygon and outside every blocked polygon. */
export function clip(pts, poly, blocked = []) { const out = []; let cur = []; for (const p of densify(pts, 3)) { if (inPoly(p, poly) && !blocked.some((b) => inPoly(p, b))) cur.push(p); else { if (cur.length > 1) out.push(cur); cur = []; } } if (cur.length > 1) out.push(cur); return out.filter((l) => pathLen(l) > 10).map((l) => thin(l)); }
export function curve(ctrl, step = 6) { const n = Math.max(2, Math.ceil(pathLen(ctrl) / step)); const out = []; for (let i = 0; i <= n; i++) { let pts = ctrl, t = i / n; while (pts.length > 1) { const nx = []; for (let k = 0; k + 1 < pts.length; k++) nx.push(add(pts[k], mul(sub(pts[k + 1], pts[k]), t))); pts = nx; } out.push(pts[0]); } return out; }
export function centroid(poly) { let x = 0, z = 0; for (const p of poly) { x += p[0]; z += p[1]; } return [x / poly.length, z / poly.length]; }
function halfPlane(poly, o, n) { const out = []; for (let i = 0; i < poly.length; i++) { const a = poly[i], b = poly[(i + 1) % poly.length]; const da = dot(sub(a, o), n), db = dot(sub(b, o), n); if (da >= 0) out.push(a); if ((da >= 0) !== (db >= 0)) out.push(add(a, mul(sub(b, a), da / (da - db)))); } return out; }
function extent(poly, o, u) { let a = Infinity, b = -Infinity; for (const p of poly) { const t = dot(sub(p, o), u); a = Math.min(a, t); b = Math.max(b, t); } return [a, b]; }
export function area(poly) { let A = 0; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) A += poly[j][0] * poly[i][1] - poly[i][0] * poly[j][1]; return Math.abs(A / 2); }

/** The district's frontage road (the old road running along most of its edge) and the way in from it. */
export function frontage(d, roads) {
  const c = centroid(d.pts);
  let best = null;
  for (const r of roads) {
    if (d.front && r.id !== d.front) continue;
    let near = 0, at = null, dir = null;
    for (let i = 1; i < r.pts.length; i++) {
      const m = mul(add(r.pts[i - 1], r.pts[i]), 0.5);
      const dd = Math.min(...d.pts.map((p, k) => segDist(m, p, d.pts[(k + 1) % d.pts.length])));
      if (dd < 30) { near += len(sub(r.pts[i], r.pts[i - 1])); if (!at || len(sub(m, c)) < len(sub(at, c))) { at = m; dir = norm(sub(r.pts[i], r.pts[i - 1])); } }
    }
    if (near > 0 && (!best || near > best.near)) best = { near, at, dir };
  }
  if (!best) return { o: c, u: [1, 0], v: [0, 1] };
  let v = perp(best.dir); if (dot(sub(c, best.at), v) < 0) v = mul(v, -1);
  return { o: best.at, u: best.dir, v };
}

/** Fields: strips across the frontage road, wMin–wMax wide, their side lines each turned a little (old field lines). */
export function fields(d, F, r, wMin, wMax) {
  const [a0, a1] = extent(d.pts, F.o, F.u);
  const cuts = [];
  for (let t = a0 + R(r, wMin, wMax); t < a1 - wMin * 0.6; t += R(r, wMin, wMax)) cuts.push({ t, ang: R(r, -12, 12) });
  const out = [];
  let rest = d.pts;
  for (const c of cuts) {
    const n = rot(F.u, c.ang), o = add(F.o, mul(F.u, c.t));
    const left = halfPlane(rest, o, mul(n, -1)); rest = halfPlane(rest, o, n);
    if (left.length > 2 && area(left) > 2500) out.push({ pts: left, edge: { o, n } });
  }
  if (rest.length > 2 && area(rest) > 2500) out.push({ pts: rest });
  return out;
}

// ------------------------------------------------------------------------------------------------ patterns
/**
 * Terraces (stage 2): one straight grid per field. Long streets run back from the frontage road at the field's own
 * angle, 54–60 m apart (62–66 for garden terraces), a back lane down the middle of each block; cross streets parallel
 * to the road every 100–150 m at the field's own offset (neighbouring fields meet in staggered Ts); about half the
 * field boundaries become streets.
 */
function terraces(d, F, r, out, garden) {
  const spacing = garden ? [62, 66] : [54, 60], block = garden ? [120, 170] : [100, 150];
  for (const f of fields(d, F, r, 150, 260)) {
    const ang = R(r, -12, 12), u = rot(F.u, ang), v = rot(F.v, ang), o = centroid(f.pts);
    const [a0, a1] = extent(f.pts, o, u), [b0, b1] = extent(f.pts, o, v);
    const sp = R(r, spacing[0], spacing[1]);
    for (let a = a0 + R(r, 0.35, 0.65) * sp; a < a1 - 12; a += sp) {
      for (const l of clip([add(o, add(mul(u, a), mul(v, b0 - 40))), add(o, add(mul(u, a), mul(v, b1 + 40)))], f.pts, out.blocked)) out.roads.push({ pts: l, cls: 'Residential', kind: 'terrace' });
      if (a + sp / 2 < a1 - 8) for (const l of clip([add(o, add(mul(u, a + sp / 2), mul(v, b0 - 40))), add(o, add(mul(u, a + sp / 2), mul(v, b1 + 40)))], f.pts, out.blocked)) out.roads.push({ pts: l, cls: 'BackLane' });
    }
    const bl = R(r, block[0], block[1]);
    // Cross streets one block wide between neighbouring long streets, each at its own offset, so they meet the long
    // streets in staggered Ts rather than running straight through as crossroads (A: T share 76–89 % in terraces).
    const longs = []; for (let a = a0 + R(r, 0.35, 0.65) * sp, k = 0; a < a1 - 12; a += sp, k++) longs.push(a);
    for (let b = b0 + R(r, 0.6, 1.0) * bl; b < b1 - 30; b += bl)
      for (let i = 0; i + 1 < longs.length; i++) {
        if (r() < 0.25) continue;
        const bb = b + R(r, -14, 14);
        for (const l of clip([add(o, add(mul(u, longs[i]), mul(v, bb))), add(o, add(mul(u, longs[i + 1]), mul(v, bb)))], f.pts, out.blocked)) out.roads.push({ pts: l, cls: 'Residential', kind: 'cross' });
      }
    if (f.edge && r() < 0.55) { const e = f.edge, along = perp(e.n); for (const l of clip([add(e.o, mul(along, -2000)), add(e.o, mul(along, 2000))], d.pts, out.blocked)) out.roads.push({ pts: l, cls: 'Residential', kind: 'boundary' }); }
  }
}

/**
 * Interwar (stage 4): per field, streets running roughly with the old road in gentle bends (an 8–18 m swing over
 * 180–260 m: pieces of bends, never rings), 80–105 m apart (two rows of 30–40 m gardens back to back, A: blocks
 * 160–200 × 80–135); cross streets every 140–200 m, staggered between rows so they meet as Ts (A: 0–9 % crossroads);
 * a short close into about a third of the blocks (A: 60–72 ends /km²).
 */
function interwar(d, F, r, out) {
  for (const f of fields(d, F, r, 200, 340)) {
    const ang = R(r, -10, 10), u = rot(F.u, ang), v = rot(F.v, ang), o = centroid(f.pts);
    const [a0, a1] = extent(f.pts, o, u), [b0, b1] = extent(f.pts, o, v);
    const rows = [];
    for (let b = b0 + R(r, 40, 55); b < b1 - 20; b += R(r, 80, 105)) rows.push({ b, A: R(r, 3, 9), lam: R(r, 320, 480), ph: R(r, 0, 6.28) });
    const at = (row, a) => add(o, add(mul(u, a), mul(v, row.b + row.A * Math.sin(a / row.lam * 6.28 + row.ph))));
    for (const row of rows) {
      const pts = []; for (let a = a0 - 40; a <= a1 + 40; a += 15) pts.push(at(row, a));
      for (const l of clip(pts, f.pts, [...out.blocked, ...(out.oldBands || [])])) out.roads.push({ pts: l, cls: 'Residential', kind: 'row' });
    }
    for (let i = 0; i + 1 < rows.length; i++) {
      for (let a = a0 + R(r, 60, 120); a < a1 - 40; a += R(r, 140, 200)) {
        const p = at(rows[i], a), q = at(rows[i + 1], a + R(r, -20, 20)), m = add(mul(add(p, q), 0.5), mul(u, R(r, -10, 10)));
        for (const l of clip(curve([p, m, q]), f.pts, out.blocked)) out.roads.push({ pts: l, cls: 'Residential', kind: 'cross' });
        // A close into the block beside this cross street, from the row below, now and then.
        for (let c = 0; c < 2; c++) if (r() < 0.45) {
          const ca = a + R(r, 45, 70) * (c ? 1 : -1), from = c ? rows[i + 1] : rows[i], to = c ? rows[i] : rows[i + 1], c0 = at(from, ca), dirv = norm(sub(at(to, ca), c0));
          const c1 = add(c0, mul(dirv, R(r, 30, 42)));
          if (inPoly(c0, f.pts) && inPoly(c1, f.pts) && !out.blocked.some((bk) => inPoly(c1, bk))) out.roads.push({ pts: densify([c0, c1], 6), cls: 'Close', close: true });
        }
      }
    }
    // Rows reach the old road or the field edge; a street along the field boundary now and then joins them up.
    if (f.edge && r() < 0.6) { const e = f.edge, along = perp(e.n); for (const l of clip(curve([add(e.o, mul(along, -900)), add(e.o, mul(e.n, R(r, -20, 20))), add(e.o, mul(along, 900))]), d.pts, out.blocked)) out.roads.push({ pts: l, cls: 'Residential', kind: 'boundary' }); }
  }
}

/** Post-war (stage 5): an estate road with a comb of closes (40–70 m) on alternate sides, footpaths on, an open green. */
function postwar(d, F, r, out) {
  for (const f of fields(d, F, r, 180, 300)) {
    const o = centroid(f.pts), u = F.u, v = F.v;
    const [a0, a1] = extent(f.pts, o, u), [b0, b1] = extent(f.pts, o, v);
    const road = curve([0, 1, 2, 3].map((k) => add(o, add(mul(u, (a0 + a1) / 2 + R(r, -0.15, 0.15) * (a1 - a0)), mul(v, b0 - 40 + (b1 - b0 + 80) * k / 3)))));
    for (const l of clip(road, f.pts, out.blocked)) out.roads.push({ pts: l, cls: 'Residential', kind: 'estate' });
    let k = 0;
    for (let s = 40; s < pathLen(road) - 40; s += R(r, 42, 60), k++) {
      const i = Math.min(road.length - 2, Math.round(s / pathLen(road) * (road.length - 1)));
      const p = road[i], n = perp(norm(sub(road[i + 1], road[i]))), side = k % 2 ? 1 : -1, q = add(p, mul(n, side * R(r, 40, 70)));
      if (!inPoly(p, f.pts) || !inPoly(q, f.pts)) continue;
      out.roads.push({ pts: densify([p, q], 6), cls: 'Close', close: true });
      for (const l of clip([q, add(q, mul(n, side * 60))], f.pts, out.blocked)) out.roads.push({ pts: l, cls: 'Footpath' });
    }
    const g0 = add(o, add(mul(u, (a1 - a0) * 0.22), mul(v, R(r, -0.2, 0.2) * (b1 - b0)))), gw = R(r, 45, 70), gd = R(r, 35, 55);
    const g = [add(g0, add(mul(u, -gw / 2), mul(v, -gd / 2))), add(g0, add(mul(u, gw / 2), mul(v, -gd / 2))), add(g0, add(mul(u, gw / 2), mul(v, gd / 2))), add(g0, add(mul(u, -gw / 2), mul(v, gd / 2)))];
    if (g.every((p) => inPoly(p, f.pts))) out.open.push({ pts: g, kind: 'green' });
  }
}

/** Modern (stage 6): one short loop per site off the old roads, closes with hammerheads, footpaths. */
function modern(d, F, r, out) {
  for (const f of fields(d, F, r, 220, 340)) {
    const o = centroid(f.pts), u = rot(F.u, R(r, -15, 15)), v = perp(u);
    const [a0, a1] = extent(f.pts, o, u), [b0, b1] = extent(f.pts, o, v);
    const cu = (a0 + a1) / 2 + R(r, -0.1, 0.1) * (a1 - a0), cv = (b0 + b1) / 2 + R(r, -0.1, 0.1) * (b1 - b0);
    const hw = Math.min(110, (a1 - a0) * 0.3), hd = Math.min(80, (b1 - b0) * 0.28);
    const P = (x, y) => add(o, add(mul(u, cu + x), mul(v, cv + y)));
    const loop = curve([P(-hw, 0), P(-hw, hd * 1.3), P(hw * 0.2, hd * 1.2), P(hw, hd * 0.9), P(hw * 1.1, -hd * 0.4), P(hw * 0.3, -hd * 1.2), P(-hw * 0.9, -hd), P(-hw, 0)], 6);
    for (const l of clip(loop, f.pts, out.blocked)) out.roads.push({ pts: l, cls: 'Residential', kind: 'loop' });
    for (const s of [-1, 1]) for (const l of clip([P(s * hw, 0), P(s * (hw + 400), R(r, -40, 40))], f.pts, out.blocked)) out.roads.push({ pts: l, cls: 'Residential', kind: 'link' });
    for (let i = 0; i < loop.length - 1; i += Math.max(4, Math.round(R(r, 7, 11)))) {
      const p = loop[i], n = perp(norm(sub(loop[i + 1], p))), sg = r() < 0.6 ? 1 : -1, q = add(p, mul(n, sg * R(r, 30, 55)));
      if (!inPoly(q, f.pts)) continue;
      out.roads.push({ pts: densify([p, q], 6), cls: 'Close', close: true });
      for (const l of clip([q, add(q, mul(n, sg * 50))], f.pts, out.blocked)) out.roads.push({ pts: l, cls: 'Footpath' });
    }
  }
}

export const PATTERNS = { terraces: (d, F, r, o) => terraces(d, F, r, o, false), garden: (d, F, r, o) => terraces(d, F, r, o, true), interwar, postwar, modern };

/** Lay one district's streets; blocked: polygons streets keep out of (parks, water, the game streets' land). */
export function layDistrict(d, oldRoads, pattern, blocked = []) {
  const r = rng(d.id), F = frontage(d, oldRoads);
  const out = { roads: [], open: [], blocked, oldBands: oldRoads.flatMap((rd) => { const b = []; for (let i = 1; i < rd.pts.length; i++) { const a = rd.pts[i - 1], c = rd.pts[i], dd = norm(sub(c, a)), n = mul(perp(dd), 9); b.push([add(a, n), add(c, n), sub(c, n), sub(a, n)]); } return b; }) };
  PATTERNS[pattern](d, F, r, out);
  delete out.blocked; delete out.oldBands;
  return out;
}

// ------------------------------------------------------------------------------------------------ plots and footprints
/**
 * Plots along every street with frontage: cut along the kerb line by the profile (plot width range; one width per row
 * for terraces), front at the back of the pavement, depth half-way to the next street or lane behind (or the profile's
 * depth), footprint at the profile's setback. Plots never overlap (checked against those already cut).
 * prof: { carriageway, footway, plotW: [a, b], plotD: [a, b], setback: [a, b], house: [w-fill, depth], semi, gap }
 */
export function cutPlots(roads, prof, district, seed, avoid = []) {
  const r = rng(seed), plots = [];
  const roadLines = roads.map((x) => ({ pts: x.pts, lane: x.cls === 'BackLane' }));
  const quadFree = (q) => plots.every((p) => !overlap(p.outline, q)) && avoid.every((a) => !q.some((pt) => inPoly(pt, a)));
  const behindRoom = (front, n, self) => {
    // Distance back to the next street or lane centre line.
    // How deep the plot can go: to a back lane (its rear boundary) or half-way to a street behind (back to back).
    for (let s = 3; s < 120; s += 1.5) { const p = add(front, mul(n, s)); if (!inPoly(p, district)) return s; for (const L of roadLines) if (L.pts !== self && lineDist(p, L.pts) < (L.lane ? 1.8 : 3)) return L.lane ? 2 * (s - 0.2) : s; }
    return 120;
  };
  for (const road of roads) {
    if (road.cls === 'BackLane' || road.cls === 'Footpath') continue;
    const pts = densify(road.pts, 2), L = pathLen(pts);
    for (const side of [1, -1]) {
      const off = prof.carriageway / 2 + prof.footway;
      const rowW = R(r, prof.plotW[0], prof.plotW[1]), setback = R(r, prof.setback[0], prof.setback[1]);
      let s = 6, k = 0;
      while (s < L - 6) {
        const w = prof.semi ? rowW : prof.terrace ? rowW : R(r, prof.plotW[0], prof.plotW[1]);
        const gap = prof.semi ? (k % 2 ? prof.gap : 0) : prof.terrace ? 0 : prof.gap || 0;
        if (s + w > L - 6) break;
        const at = (t) => { let acc = 0; for (let i = 1; i < pts.length; i++) { const l = len(sub(pts[i], pts[i - 1])); if (acc + l >= t) return [add(pts[i - 1], mul(sub(pts[i], pts[i - 1]), (t - acc) / (l || 1))), norm(sub(pts[i], pts[i - 1]))]; acc += l; } return [pts[pts.length - 1], [1, 0]]; };
        const [p0, d0] = at(s), [p1, d1] = at(s + w), [pm, dm] = at(s + w / 2);
        const n0 = mul(perp(d0), side), n1 = mul(perp(d1), side), nm = mul(perp(dm), side);
        const f0 = add(p0, mul(n0, off)), f1 = add(p1, mul(n1, off)), fm = add(pm, mul(nm, off));
        const room = behindRoom(fm, nm, road.pts);
        const depth = Math.min(R(r, prof.plotD[0], prof.plotD[1]), room / 2 - 0.3);
        if (depth >= 7 && inPoly(fm, district)) {
          const q = [f0, f1, add(f1, mul(n1, depth)), add(f0, mul(n0, depth))];
          if (quadFree(q)) {
            const hd = Math.min(prof.house[1], depth - setback - 2), hw = w * prof.house[0];
            const c0 = add(fm, mul(nm, setback)), t = dm;
            const fp = hd > 4 ? [add(c0, mul(t, -hw / 2)), add(c0, mul(t, hw / 2)), add(add(c0, mul(t, hw / 2)), mul(nm, hd)), add(add(c0, mul(t, -hw / 2)), mul(nm, hd))] : null;
            plots.push({ outline: q, footprint: fp, front: fm, w, depth, setback });
          }
        }
        s += w + gap; k++;
      }
    }
  }
  return plots;
}
function overlap(P, Q) {
  for (const poly of [P, Q]) for (let i = 0; i < poly.length; i++) {
    const e = sub(poly[(i + 1) % poly.length], poly[i]), ax = [-e[1], e[0]];
    let p0 = Infinity, p1 = -Infinity, q0 = Infinity, q1 = -Infinity;
    for (const v of P) { const t = dot(v, ax); p0 = Math.min(p0, t); p1 = Math.max(p1, t); }
    for (const v of Q) { const t = dot(v, ax); q0 = Math.min(q0, t); q1 = Math.max(q1, t); }
    if (p1 <= q0 + 0.05 || q1 <= p0 + 0.05) return false;
  }
  return true;
}
