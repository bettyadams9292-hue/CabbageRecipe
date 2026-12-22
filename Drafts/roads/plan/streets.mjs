// Level 3: each neighbourhood's local streets from its profile's street pattern (Docs/departments/2-roads/2, 3),
// laid inside the polygon drawn for it, joined to the roads round it. Deterministic: no randomness but a hash of ids.
const add = (a, b) => [a[0] + b[0], a[1] + b[1]], sub = (a, b) => [a[0] - b[0], a[1] - b[1]], mul = (a, k) => [a[0] * k, a[1] * k];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1], len = (a) => Math.hypot(a[0], a[1]), norm = (a) => mul(a, 1 / (len(a) || 1));
const rot = (a, deg) => { const c = Math.cos(deg * Math.PI / 180), s = Math.sin(deg * Math.PI / 180); return [a[0] * c - a[1] * s, a[0] * s + a[1] * c]; };
export function inPoly(p, poly) {
  let c = false;
  for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) {
    const [xi, yi] = poly[i], [xj, yj] = poly[j];
    if ((yi > p[1]) !== (yj > p[1]) && p[0] < ((xj - xi) * (p[1] - yi)) / (yj - yi) + xi) c = !c;
  }
  return c;
}
function hash(s) { let h = 2166136261; for (const ch of String(s)) { h ^= ch.charCodeAt(0); h = Math.imul(h, 16777619); } return (h >>> 0) / 4294967296; }
function centroid(poly) { let x = 0, z = 0; for (const p of poly) { x += p[0]; z += p[1]; } return [x / poly.length, z / poly.length]; }
function distToPolyEdge(p, poly) { let d = Infinity; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) d = Math.min(d, segDist(p, poly[j], poly[i])); return d; }
export function segDist(p, a, b) { const d = sub(b, a); const t = Math.max(0, Math.min(1, dot(sub(p, a), d) / (dot(d, d) || 1))); return len(sub(add(a, mul(d, t)), p)); }
/** The parts of a densified polyline inside poly and at least `inset` from its edge. */
function clip(pts, poly, inset = 0) {
  const out = []; let cur = [];
  for (const p of densify(pts, 3)) {
    const ok = inPoly(p, poly) && (inset <= 0 || distToPolyEdge(p, poly) >= inset);
    if (ok) cur.push(p); else { if (cur.length > 1) out.push(cur); cur = []; }
  }
  if (cur.length > 1) out.push(cur);
  return out.filter((l) => pathLen(l) > 12).map((l) => thin(l, 6));
}
function densify(pts, step) { const out = [pts[0]]; for (let i = 1; i < pts.length; i++) { const n = Math.max(1, Math.ceil(len(sub(pts[i], pts[i - 1])) / step)); for (let k = 1; k <= n; k++) out.push(add(pts[i - 1], mul(sub(pts[i], pts[i - 1]), k / n))); } return out; }
function thin(pts, step) { const out = [pts[0]]; let acc = 0; for (let i = 1; i < pts.length; i++) { acc += len(sub(pts[i], pts[i - 1])); if (acc >= step || i === pts.length - 1) { out.push(pts[i]); acc = 0; } } return out; }
export function pathLen(pts) { let l = 0; for (let i = 1; i < pts.length; i++) l += len(sub(pts[i], pts[i - 1])); return l; }
/** The polygon's long axis (degrees) and extents along it. */
function frame(poly, axisDeg) {
  const c = centroid(poly);
  let best = axisDeg;
  if (best == null) {
    let bestW = -1;
    for (let a = 0; a < 180; a += 5) { const u = rot([1, 0], a); let lo = Infinity, hi = -Infinity; for (const p of poly) { const t = dot(sub(p, c), u); lo = Math.min(lo, t); hi = Math.max(hi, t); } if (hi - lo > bestW) { bestW = hi - lo; best = a; } }
  }
  const u = rot([1, 0], best), v = rot([1, 0], best + 90);
  let u0 = Infinity, u1 = -Infinity, v0 = Infinity, v1 = -Infinity;
  for (const p of poly) { const t = dot(sub(p, c), u), s = dot(sub(p, c), v); u0 = Math.min(u0, t); u1 = Math.max(u1, t); v0 = Math.min(v0, s); v1 = Math.max(v1, s); }
  return { c, u, v, u0, u1, v0, v1, axis: best, P: (a, b) => add(c, add(mul(u, a), mul(v, b))) };
}

// ------------------------------------------------------------------------------------------------ patterns
/**
 * Terraces and the centre: long straight parallel streets along the axis (NTDC-A 3.1.2 "long, straight streets"), a
 * back lane down the middle of each block, cross streets every block length (MfS 7.4.3: links ≤ ~70–140 m).
 */
function grid(h, prof, roads, open) {
  const F = frame(h.pts, h.axis);
  const spacing = prof.spacing, blockLen = prof.blockLen;
  const v0 = F.v0 + prof.firstRow;
  for (let v = v0, k = 0; v < F.v1 - 8; v += spacing, k++) {
    for (const l of clip([F.P(F.u0 - 50, v), F.P(F.u1 + 50, v)], h.pts, 0)) roads.push({ cls: prof.cls, pts: l, zone: h.id, style: k % 3 });
    if (prof.lanes && v + spacing / 2 < F.v1 - 8) for (const l of clip([F.P(F.u0 - 50, v + spacing / 2), F.P(F.u1 + 50, v + spacing / 2)], h.pts, 2)) roads.push({ cls: 'BackLane', pts: l, zone: h.id });
  }
  const n = Math.max(1, Math.round((F.u1 - F.u0) / blockLen));
  for (let i = 1; i < n; i++) {
    const u = F.u0 + (F.u1 - F.u0) * i / n;
    for (const l of clip([F.P(u, F.v0 - 50), F.P(u, F.v1 + 50)], h.pts, 0)) roads.push({ cls: prof.cls, pts: l, zone: h.id, style: (i + 1) % 3 });
  }
  if (prof.cornerGreen) {
    // A small green on one block (Type 1 terraces: "small landscaped spaces", directive 7.2).
    const g = [F.P(F.u0 + (F.u1 - F.u0) * 0.5 - 18, v0 + spacing * 0.5 - 14), F.P(F.u0 + (F.u1 - F.u0) * 0.5 + 18, v0 + spacing * 0.5 - 14), F.P(F.u0 + (F.u1 - F.u0) * 0.5 + 18, v0 + spacing * 0.5 + 14), F.P(F.u0 + (F.u1 - F.u0) * 0.5 - 18, v0 + spacing * 0.5 + 14)];
    if (g.every((p) => inPoly(p, h.pts))) open.push({ name: null, kind: 'green', pts: g, zone: h.id });
  }
}

/** An ellipse-ish closed loop round the frame's centre at fractions (a, b) of its half-extents, a point every 6 m. */
function ring(F, fa, fb, wob, seed) {
  const pts = [], cu = (F.u0 + F.u1) / 2, cv = (F.v0 + F.v1) / 2, ru = (F.u1 - F.u0) / 2 * fa, rv = (F.v1 - F.v0) / 2 * fb;
  const n = Math.max(24, Math.round(2 * Math.PI * Math.max(ru, rv) / 6));
  for (let i = 0; i <= n; i++) {
    const t = i / n * Math.PI * 2;
    // Squarer than an ellipse (an interwar crescent's straight runs and rounded ends), with a gentle wobble.
    const k = 1 + wob * Math.sin(t * 3 + seed * 6);
    const c = Math.cos(t), s = Math.sin(t);
    const sq = (x) => Math.sign(x) * Math.pow(Math.abs(x), 0.7);
    pts.push(F.P(cu + ru * sq(c) * k, cv + rv * sq(s) * k));
  }
  return pts;
}

/** Interwar: crescents round an oval green, spokes out to the roads round it, a few short closes (directive 7.3). */
function crescents(h, prof, roads, open) {
  const F = frame(h.pts, h.axis), seed = hash(h.id);
  const W = F.u1 - F.u0, D = F.v1 - F.v0;
  // Concentric rings while they fit: the inner one round the green.
  const rings = [];
  const step = Math.max(0.24, 70 / Math.min(W, D));
  for (let f = 0.42; f < 0.98; f += step) rings.push(f);
  const greenF = rings[0] - 30 / (Math.min(W, D) / 2);
  if (greenF > 0.08) open.push({ name: null, kind: 'green', pts: ring(F, greenF, greenF, 0.03, seed), zone: h.id });
  rings.forEach((f, k) => { for (const l of clip(ring(F, f, f, 0.05, seed + k), h.pts, 14)) roads.push({ cls: 'Residential', pts: l, zone: h.id, style: k % 3 }); });
  // Spokes: four ways out from the inner crescent to the roads round the neighbourhood.
  const cu = (F.u0 + F.u1) / 2, cv = (F.v0 + F.v1) / 2;
  for (let i = 0; i < 4; i++) {
    const a = i * 90 + 45 * seed;
    const d = rot([1, 0], a);
    const from = F.P(cu + d[0] * W / 2 * rings[0] * 0.95, cv + d[1] * D / 2 * rings[0] * 0.95), to = F.P(cu + d[0] * W, cv + d[1] * D);
    for (const l of clip([from, to], h.pts, 0)) roads.push({ cls: 'Residential', pts: l, zone: h.id, style: (i + 1) % 3, spoke: true });
  }
  // Closes off the outer crescent, inwards between the spokes, each ending in a turning head.
  if (rings.length > 1) {
    const f = rings[rings.length - 1];
    for (let i = 0; i < 4; i++) {
      const a = i * 90 + 45 * seed + 45;
      const d = rot([1, 0], a);
      const from = F.P(cu + d[0] * W / 2 * f, cv + d[1] * D / 2 * f), to = F.P(cu + d[0] * W / 2 * (f - step * 0.55), cv + d[1] * D / 2 * (f - step * 0.55));
      if (inPoly(from, h.pts) && inPoly(to, h.pts) && len(sub(to, from)) > 25) roads.push({ cls: 'Close', pts: densify([from, to], 6), zone: h.id, close: true });
    }
  }
}

/** Post-war: a curving estate road through the long axis, short estate roads off it, rectangular greens between them, footpaths. */
function estate(h, prof, roads, open) {
  const F = frame(h.pts, h.axis), seed = hash(h.id);
  const spine = [];
  for (let t = -0.1; t <= 1.1; t += 0.05) { const u = F.u0 + (F.u1 - F.u0) * t; spine.push(F.P(u, ((F.v0 + F.v1) / 2) + Math.sin(t * Math.PI * 1.5 + seed * 5) * (F.v1 - F.v0) * 0.12)); }
  for (const l of clip(spine, h.pts, 0)) roads.push({ cls: 'Avenue', pts: l, zone: h.id, style: 0 });
  const n = Math.max(2, Math.round((F.u1 - F.u0) / 110));
  for (let i = 1; i < n; i++) {
    const u = F.u0 + (F.u1 - F.u0) * i / n;
    const sv = (F.v0 + F.v1) / 2 + Math.sin((i / n) * Math.PI * 1.5 + seed * 5) * (F.v1 - F.v0) * 0.12;
    for (const side of [-1, 1]) {
      const end = side < 0 ? F.v0 : F.v1;
      // Every other estate road runs through to the road beyond; the rest stop short as closes with a turning head.
      const through = (i + (side > 0 ? 1 : 0)) % 2 === 0;
      const to = through ? end + side * 60 : sv + (end - sv) * 0.72;
      for (const l of clip([F.P(u, sv), F.P(u, to)], h.pts, through ? 0 : 10)) roads.push({ cls: through ? 'Residential' : 'Close', pts: l, zone: h.id, style: i % 3, close: !through });
      // The rectangular green between this estate road and the next, houses round it (the photo's).
      const u2 = u + (F.u1 - F.u0) / n * 0.5, gv = sv + (end - sv) * 0.45;
      const g = [F.P(u2 - 25, gv - 18), F.P(u2 + 25, gv - 18), F.P(u2 + 25, gv + 18), F.P(u2 - 25, gv + 18)];
      if (i % 2 === 1 && g.every((p) => inPoly(p, h.pts) && distToPolyEdge(p, h.pts) > 20)) open.push({ name: null, kind: 'green', pts: g, zone: h.id });
    }
  }
}

/** Late twentieth century: a loop distributor and short closes off it outwards, footpaths on to the roads beyond. */
function loops(h, prof, roads, open) {
  const F = frame(h.pts, h.axis), seed = hash(h.id);
  const loop = ring(F, 0.55, 0.5, 0.06, seed);
  for (const l of clip(loop, h.pts, 10)) roads.push({ cls: 'Residential', pts: l, zone: h.id, style: 0 });
  const cu = (F.u0 + F.u1) / 2, cv = (F.v0 + F.v1) / 2, W = F.u1 - F.u0, D = F.v1 - F.v0;
  // Two links to the roads round it.
  for (const a of [0, 180]) {
    const d = rot([1, 0], a + seed * 30);
    for (const l of clip([F.P(cu + d[0] * W * 0.27, cv + d[1] * D * 0.25), F.P(cu + d[0] * W, cv + d[1] * D)], h.pts, 0)) roads.push({ cls: 'Residential', pts: l, zone: h.id, style: 1, spoke: true });
  }
  const n = Math.max(4, Math.round((W + D) / 90));
  for (let i = 0; i < n; i++) {
    const a = (i + 0.5) / n * 360 + seed * 30;
    if ([0, 180].some((x) => Math.abs(((a - x - seed * 30) % 360 + 540) % 360 - 180) < 20)) continue;
    const d = rot([1, 0], a);
    const from = F.P(cu + d[0] * W * 0.275, cv + d[1] * D * 0.25), to = F.P(cu + d[0] * W * 0.45, cv + d[1] * D * 0.43);
    const inner = F.P(cu + d[0] * W * 0.15, cv + d[1] * D * 0.13);
    for (const [p, q] of [[from, to], [from, inner]]) if (inPoly(p, h.pts) && inPoly(q, h.pts) && distToPolyEdge(q, h.pts) > 18) roads.push({ cls: 'Close', pts: densify([p, q], 6), zone: h.id, close: true, style: i % 3 });
  }
}

/** Big plots on a service road grid (industry, retail parks). */
function serviceGrid(h, prof, roads, open) {
  const F = frame(h.pts, h.axis);
  for (let v = F.v0 + prof.spacing / 2; v < F.v1 - 10; v += prof.spacing) for (const l of clip([F.P(F.u0 - 40, v), F.P(F.u1 + 40, v)], h.pts, 0)) roads.push({ cls: 'Service', pts: l, zone: h.id });
  if (prof.carParks) {
    const g = [F.P(F.u0 + 10, F.v0 + 8), F.P(F.u1 - 10, F.v0 + 8), F.P(F.u1 - 10, F.v0 + Math.min(45, (F.v1 - F.v0) * 0.35)), F.P(F.u0 + 10, F.v0 + Math.min(45, (F.v1 - F.v0) * 0.35))];
    if (g.every((p) => inPoly(p, h.pts))) open.push({ name: null, kind: 'carpark', pts: g, zone: h.id });
  }
}

/** A village green: the green in the middle with a road round it and lanes off (Reference D, The Green). */
function green(h, prof, roads, open) {
  const F = frame(h.pts, h.axis), seed = hash(h.id);
  open.push({ name: 'The Green', kind: 'green', pts: ring(F, 0.28, 0.3, 0.04, seed), zone: h.id });
  for (const l of clip(ring(F, 0.36, 0.38, 0.04, seed), h.pts, 8)) roads.push({ cls: 'Residential', pts: l, zone: h.id, style: 0 });
  const cu = (F.u0 + F.u1) / 2, cv = (F.v0 + F.v1) / 2, W = F.u1 - F.u0, D = F.v1 - F.v0;
  for (const a of [20, 110, 200, 290]) {
    const d = rot([1, 0], a + seed * 20);
    for (const l of clip([F.P(cu + d[0] * W * 0.18, cv + d[1] * D * 0.19), F.P(cu + d[0] * W, cv + d[1] * D)], h.pts, 0)) roads.push({ cls: 'Residential', pts: l, zone: h.id, style: 1, spoke: true });
  }
}

const PATTERNS = {
  terrace_tight: (h, r, o) => grid(h, { cls: 'Residential', spacing: 36, blockLen: 140, firstRow: 22, lanes: true }, r, o),
  terrace_garden: (h, r, o) => grid(h, { cls: 'Residential', spacing: 64, blockLen: 160, firstRow: 34, lanes: true, cornerGreen: true }, r, o),
  centre: (h, r, o) => grid(h, { cls: 'Shopping', spacing: 70, blockLen: 95, firstRow: 38, lanes: false }, r, o),
  local_centre: (h, r, o) => serviceGrid(h, { spacing: 80, carParks: true }, r, o),
  interwar: (h, r, o) => crescents(h, {}, r, o),
  postwar: (h, r, o) => estate(h, {}, r, o),
  suburb_late: (h, r, o) => loops(h, {}, r, o),
  village_green: (h, r, o) => green(h, {}, r, o),
  retail_park: (h, r, o) => serviceGrid(h, { spacing: 110, carParks: true }, r, o),
  industry: (h, r, o) => serviceGrid(h, { spacing: 90 }, r, o),
};

export function layStreets(hoods, mainRoads, streets, openLand, river, rail) {
  const nearLine = (p, pts, d) => { for (let i = 1; i < pts.length; i++) if (segDist(p, pts[i - 1], pts[i]) < d) return true; return false; };
  const roads = [], open = [];
  for (const h of hoods) (PATTERNS[h.profile] || (() => {}))(h, roads, open);
  // Nothing inside a drawn open space (park, pitch, corridor) or on the game's streets' land.
  const blocked = (p) => openLand.some((o) => o.kind !== 'verge' && inPoly(p, o.pts)) || streets.some((s) => nearStreet(p, s)) || (river && nearLine(p, river.pts, river.width / 2 + 12)) || (rail && nearLine(p, rail, 10));
  const out = [];
  for (const r of roads) {
    let cur = [];
    for (const p of r.pts) { if (blocked(p)) { if (cur.length > 1 && pathLen(cur) > 12) out.push({ ...r, pts: cur }); cur = []; } else cur.push(p); }
    if (cur.length > 1 && pathLen(cur) > 12) out.push({ ...r, pts: cur });
  }
  return { roads: out, open };
}

/** Within a game street's land (both its sides, 20 m deep) — its frontages are StreetBuilder's. */
function nearStreet(p, s) {
  const d = sub(s.to, s.from), L = len(d), u = mul(d, 1 / L);
  const t = dot(sub(p, s.from), u), side = Math.abs(dot(sub(p, s.from), [-u[1], u[0]]));
  return t > -4 && t < L + 4 && side < s.c + 20;
}
