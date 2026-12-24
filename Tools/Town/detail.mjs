// A plot becomes a property: ground surfaces, boundaries on the plot's own lines (a shared one drawn once), gates where
// there's a way in, and a garden someone lives with. Nothing here is placed except relative to its plot.
import { yard } from './yards.mjs';
import { add, sub, mul, dot, len, norm, left, lerp, inPoly, centroid, shrink } from './geo.mjs';
import { half } from './network.mjs';
import { H, P } from './houses.mjs';
/** Boundary kinds, in the order Unity knows them. */
export const B = ['wall', 'lowwall', 'fence', 'picket', 'hedge', 'dwarf', 'palisade', 'villa', 'rail', 'knee', 'chain', 'stone', 'parapet', 'goal', 'grave'];
export const M = ['grass', 'flags', 'concrete', 'tarmac', 'gravel', 'block', 'soil', 'setts', 'patio', 'meadow', 'line'];
/** Houses with steel sheets over the windows and door: nobody lives there (as TownBuildings.Derelict). */
const GARAGES = { interwar: 0.55, villa: 0.6, modern: 0.4, council: 0.3, postwar: 0.25, edwardian: 0.2 }, SUNROOMS = { interwar: 0.16, modern: 0.2, villa: 0.12, postwar: 0.04 };
export const EMPTY = new Set(['ypf7j95o', '7tk6v3fu', 'ns251']);
const I = { shed: 'bwgnb53a', shed2: 'ylw717hs', dryer: '8n233142', dryer2: 'mdoiyo5x', bbq: 'psbvrtdq', bbq2: 'lziel00k', swing: 'ty54wk9o', picnic: 'm7t9zavy', shrub: 'lfdzx988', tree1: 'feci3pu0', tree2: 'ko64jaml', maple: 'bg1ifblr', conifer: '7xugzd2h', conifer2: 'obsg2cc3', big: 'zafblut8', pot: 'rxcjf5it', pot2: 'gvcxikxb', olive: '6vxohej3', pergola: 'v7gkrdxs', dustbin: 'hdig1uy1',
  gGarden: 'kzxy3mgg', gIron: 'qjcf5s36', gSide: 'en1eynqt', gYard: 'com85t0r', gRed: 'e7gqrxjn', gWorks: 'vp2xcc5u' };
export { I };
const LOW = { lowwall: 0.75, hedge: 1.15, picket: 0.9, dwarf: 1.0, villa: 1.0, palisade: 2.1, wall: 1.8, fence: 1.7 };

/** A boundary run cut back to the parts that stand where they may. */
export function trim(bounds, clear) {
  const cut = [];
  for (const b of bounds) {
    const L = len(sub(b.b, b.a)), m = Math.max(2, Math.ceil(L / 0.25)), ok = []; let from = -1, any = false; for (let k = 0; k <= m; k++) { ok[k] = clear(lerp(b.a, b.b, k / m), b); if (!ok[k]) any = true; }
    if (!any) { cut.push(b); continue; }
    for (let k = 0; k <= m + 1; k++) { if (k <= m && ok[k]) { if (from < 0) from = k; } else if (from >= 0) { if ((k - 1 - from) * L / m > 0.4) cut.push({ ...b, a: lerp(b.a, b.b, from / m), b: lerp(b.a, b.b, (k - 1) / m) }); from = -1; } }
  }
  return cut;
}

export function detail(net, ps, land) {
  const bounds = [], gates = [], items = [], surf = [], cars = [], drops = [], errs = [];
  // Which plot has each half metre.
  land.ownPlot = new Int32Array(land.own.length); { const keep = land.own; land.own = land.ownPlot; ps.forEach((p, i) => { p.i = i; land.fill(p.q, i + 1, true); }); land.own = keep; }
  const plotAt = (x) => { const k = land.own; land.own = land.ownPlot; const v = land.ownAt(x); land.own = k; return v > 0 ? ps[v - 1] : null; };
  const lines = new Map(), key = (p) => `${Math.round(p[0] / 0.6)},${Math.round(p[1] / 0.6)}`;
  const taken = (f, d) => { const [a, b] = key(f).split(',').map(Number); for (let x = a - 1; x <= a + 1; x++) for (let z = b - 1; z <= b + 1; z++) for (const l of lines.get(`${x},${z}`) || []) if (len(sub(l.f, f)) < 0.95 && dot(l.d, d) > 0.975) return l; return null; };
  const bound = (kind, h, a, b, p) => { if (len(sub(b, a)) > 0.15) bounds.push({ kind, h, a, b, p: p.i }); };
  const yaw = (d) => Math.atan2(d[0], d[1]) * 180 / Math.PI;

  // Gates added after the first plan are kept at the end, so every gate before them has the number it always had (saves use it).
  const late = [];
  /** How many in ten of the drives behind a wall or hedge have gates across them. */
  const DRIVE_GATES = { villa: 0.7, edwardian: 0.4, interwar: 0.4, council: 0.25, postwar: 0.25 };
  /** Iron goes with railings, villa walls and older brick; timber with hedges, pickets and the estates. */
  const frontGate = (p, kind) => kind === 'villa' || ['victorian', 'edwardian', 'terrace'].includes(p.prof) && p.r2 < 0.7 || ['interwar', 'council'].includes(p.prof) && p.r2 < 0.35 ? I.gIron : I.gGarden;
  // A pair or row decides its fronts together, so neighbours' boundaries agree where they meet.
  const front = (p) => {
    const pr = P[p.prof], h = H[p.model]; if (h.own || p.set < 0.8) return 'none';
    if (pr.front !== 'mixed' && pr.front !== 'open' && pr.front !== 'villa') return pr.front;
    const r = p.r0;
    if (pr.front === 'mixed') return r < 0.4 ? 'lowwall' : r < 0.72 ? 'hedge' : r < 0.86 ? 'lowhedge' : 'none';
    if (pr.front === 'villa') return r < 0.6 ? 'villa' : 'hedge';
    return r < 0.22 ? 'hedge' : 'none';
  };
  for (const p of ps) { p.r0 = p.r(); p.r1 = p.r(); p.r2 = p.r(); }
  for (const p of ps) p.front = H[p.model].shop || H[p.model].office ? 'none' : front(p); // a shop on the corner opens straight onto the pavement

  for (const p of ps) {
    const r = p.r, pr = P[p.prof], h = H[p.model], u = p.u, n = p.h.n, [f0, f1, b1, b0] = p.q, W = len(sub(f1, f0)), works = !!h.works, shop = !!(h.shop || h.office), commercial = shop || works;
    const d0 = norm(sub(b0, f0)), d1 = norm(sub(b1, f1)), D0 = len(sub(b0, f0)), D1 = len(sub(b1, f1)), rearAt = p.set + h.D;
    const frontAt = dot(sub(p.h.front, f0), n), hb = Math.max(rearAt, frontAt + h.D);   // the house's back wall, along the plot
    const at = (x, z) => add(add(f0, mul(u, x)), mul(n, z)), hx = dot(sub(p.h.p, f0), u);
    // The house's own span along the plot (a semi's plot has half the pair).
    const side = p.half === undefined ? 0 : p.half ? 1 : -1, hx0 = side > 0 ? 0 : hx - h.W / 2, hx1 = side < 0 ? W : hx + h.W / 2, gap0 = Math.max(0, hx0), gap1 = Math.max(0, W - hx1);
    const doorsW = h.d.map((x) => add(p.h.front, mul(p.h.right, x))).map((q) => dot(sub(q, f0), u)), doors = doorsW.filter((x) => x > 0 && x < W); p.doorAt = doors;
    // ---- surfaces: front, back, then what's laid on them
    const quad = (m, x0, z0, x1, z1) => surf.push({ m, q: [at(x0, z0), at(x1, z0), at(x1, z1), at(x0, z1)], p: p.i, top: 1 });
    const cutF = (z) => [add(f0, mul(d0, Math.min(D0, z))), add(f1, mul(d1, Math.min(D1, z)))], mid = cutF(hb);
    const paveFront = shop || p.set < 1.5 || h.own ? 'flags' : works ? 'concrete' : p.prof === 'pitrow' || p.set < 3 ? (p.r1 < 0.55 ? 'flags' : p.r1 < 0.8 ? 'grass' : 'gravel') : p.r1 < 0.72 ? 'grass' : p.r1 < 0.86 ? 'gravel' : 'block';
    const rear = works ? 'concrete' : shop ? 'tarmac' : pr.yard ? (p.r2 < 0.55 ? 'concrete' : p.r2 < 0.8 ? 'flags' : 'setts') : p.r2 < 0.93 ? 'grass' : 'flags';
    surf.push({ m: paveFront, q: [f0, f1, mid[1], mid[0]], p: p.i }); surf.push({ m: rear, q: [mid[0], mid[1], b1, b0], p: p.i });
    // ---- the drive
    let drive = null;
    if (pr.drive && r() * 10 < pr.drive) {
      const w = works ? 5 : 2.8, onRight = p.driveAt === 1, g = onRight ? gap1 : gap0;
      if (works) { const c = doors.length ? doors[0] : W / 2; drive = [Math.max(0.6, c - w / 2), Math.min(W - 0.6, c + w / 2)]; }
      else if (g >= 2.5) drive = onRight ? [W - g + 0.05, W - 0.12] : [0.12, g - 0.05];
      if (drive) { quad(works ? 'concrete' : ['tarmac', 'block', 'concrete', 'flags'][Math.floor(p.r2 * 3.99)], drive[0], 0, drive[1], works ? p.set : hb - 0.3); p.drive = drive; drops.push({ p: lerp(at(drive[0], 0), at(drive[1], 0), 0.5), w: drive[1] - drive[0] }); }
    }
    // ---- a garage behind the end of the drive, up against the side of the plot, its door to the road; a conservatory on the back of a semi
    const deep = Math.min(D0, D1) - hb, luck = (p.r1 * 977 + p.r2 * 331) % 1, built = [];
    if (drive && !works && !shop && !pr.yard && deep > 9 && !EMPTY.has(p.model) && luck < (GARAGES[p.prof] || 0)) {
      const m = ['interwar', 'villa', 'modern'].includes(p.prof) && p.r1 < 0.62 ? 'ns013' : 'ns014', [gw, gd] = m === 'ns013' ? [3.4, 6.1] : [3.1, 5.4], x = p.driveAt === 1 ? W - gw / 2 - 0.25 : gw / 2 + 0.25, z = hb + 0.7 + gd / 2, q = at(x, z), ok = [[-1, -1], [1, -1], [1, 1], [-1, 1]].every(([a, b]) => inPoly(at(x + a * (gw / 2 + 0.1), z + b * (gd / 2 + 0.3)), p.q));
      if (ok) { items.push({ m, at: q, yaw: yaw(mul(n, -1)), s: 1, p: p.i }); built.push([x - gw / 2 - 0.3, z - gd / 2 - 1.2, x + gw / 2 + 0.3, z + gd / 2 + 0.3]); p.garage = 1; quad('concrete', Math.max(0.12, x - gw / 2), hb - 0.35, Math.min(W - 0.12, x + gw / 2), hb + 0.9); }
    }
    if (!works && !shop && !pr.yard && deep > 9 && !EMPTY.has(p.model) && (luck * 7.3) % 1 < (SUNROOMS[p.prof] || 0) && hx1 - hx0 > 4.4) {
      const x = Math.max(hx0 + 1.95, Math.min(hx1 - 1.95, (hx0 + hx1) / 2 + (p.driveAt === 1 ? -0.6 : 0.6))), z = hb + 1.58, b = [x - 1.9, hb, x + 1.9, hb + 3.3];
      if (!built.some((g) => g[0] < b[2] && g[2] > b[0] && g[1] < b[3])) { items.push({ m: 'ns017', at: at(x, z), yaw: yaw(n), s: 1, p: p.i }); built.push(b); }
    }
    // ---- path from the pavement to the door
    const walkIn = p.set > 0.8 && !h.own && !commercial ? doors : [], openings = [];
    for (const x of walkIn) { if (drive && x > drive[0] - 0.6 && x < drive[1] + 0.6) continue; quad(paveFront === 'flags' ? 'block' : p.r2 < 0.5 ? 'flags' : 'concrete', x - 0.5, 0, x + 0.5, p.set + 0.05); openings.push([x - 0.5, x + 0.5, 'gate']); }
    if (drive) openings.push([drive[0], drive[1], works ? 'works' : 'drive']);
    openings.sort((a, b) => a[0] - b[0]);
    // ---- front boundary, broken at the openings
    if (p.front !== 'none') {
      const kind = p.front === 'lowhedge' ? 'lowwall' : p.front, hh = LOW[kind], e0 = 0.0; let z = 0.12, x = e0; for (let t = 0; t <= W; t += 0.5) z = Math.max(z, 0.12 + Math.max(0, 0.05 - land.roadAt(at(t, 0))));
      const run = (a, b) => { if (b - a > 0.25) { bound(kind, hh, at(a, z), at(b, z), p); if (p.front === 'lowhedge') bound('hedge', 1.3, at(a, z + 0.45), at(b, z + 0.45), p); } };
      for (const [a, b, what] of openings) { run(x, a); x = b; const c = at((a + b) / 2, z); if (what === 'gate') { const g = { m: frontGate(p, kind), at: c, yaw: yaw(p.h.face), w: b - a, h: 0, p: p.i }; (kind !== 'hedge' ? p.r1 < 0.85 : p.r1 < 0.5) ? gates.push(g) : late.push(g); }
        if (what === 'drive' && p.r2 < (DRIVE_GATES[p.prof] || 0) && p.set >= 4.4) { p.gated = true; late.push({ m: kind === 'villa' || p.r1 < 0.6 ? I.gIron : I.gGarden, at: c, yaw: yaw(p.h.face), w: b - a, h: 0, p: p.i }); } if (what === 'works') gates.push({ m: I.gWorks, at: c, yaw: yaw(p.h.face), w: b - a, h: 0, p: p.i }); }
      run(x, W);
    }
    // ---- a house that brings its own front wall leaves an opening in it with no gate: hang one there
    if (h.own && h.gap && !commercial) { const [x, w, back] = h.gap, c = add(add(p.h.front, mul(p.h.right, x)), mul(n, back)); late.push({ m: p.r2 < 0.8 ? I.gIron : I.gGarden, at: c, yaw: yaw(p.h.face), w, h: 0, p: p.i }); }
    // ---- side boundaries, one per shared line
    const [sk, sh] = pr.side; p.gate = null;
    for (const [f, d, D, outer, gap, sgn] of [[f0, d0, D0, p.first && p.half !== 1, gap0, -1], [f1, d1, D1, p.last && p.half !== 0, gap1, 1]]) {
      const l = taken(f, d); if (l) { if (D > l.D + 0.4) { bound(sk, sh, add(f, mul(d, Math.max(l.D, hb))), add(f, mul(d, D)), p); l.D = D; } continue; }
      const k = key(f); if (!lines.has(k)) lines.set(k, []); lines.get(k).push({ f, d, D });
      const party = !outer, from = party ? hb : commercial ? hb : frontAt + 0.1, own = p.front !== 'none' ? p.front : null, inset = 0.0;
      const F = (z) => add(add(f, mul(d, z)), mul(u, inset * -sgn));
      if (own && p.set > 1) bound(own === 'lowhedge' ? 'lowwall' : own === 'villa' ? 'wall' : own, own === 'villa' ? 1.05 : LOW[own === 'lowhedge' ? 'lowwall' : own], F(0.12), F(Math.max(0.2, from)), p);
      bound(sk, sh, F(from), F(D), p);
    }
    // ---- back boundary
    const bm = lerp(b0, b1, 0.5), out = norm(sub(bm, lerp(f0, f1, 0.5))); let behind = null, dist = 0; for (let t = 0.4; t < 1.7; t += 0.25) { const q = plotAt(add(bm, mul(out, t))); if (q && q !== p) { behind = q; dist = t; break; } }
    const lane = land.laneAt(add(bm, mul(out, 0.5))) < 0.6, [bk, bh] = lane && pr.yard ? ['wall', 2.0] : pr.back;
    if (behind && behind.i < p.i && behind.backDone) { bound(sk, sh, b0, add(b0, mul(out, dist)), p); bound(sk, sh, b1, add(b1, mul(out, dist)), p); }
    else {
      p.backDone = true;
      if (lane) { const g = pr.yard ? 1.0 : 1.0, x = W > 3 ? (p.r1 < 0.5 ? 0.9 : W - 0.9) : W / 2, dir = norm(sub(b1, b0)), L = len(sub(b1, b0)), a = add(b0, mul(dir, Math.min(L - 1.2, Math.max(0.2, x - g / 2)))), b = add(a, mul(dir, g)); bound(bk, bh, b0, a, p); bound(bk, bh, b, b1, p); gates.push({ m: I.gSide, at: lerp(a, b, 0.5), yaw: yaw(mul(out, 1)), w: g, h: 1.8, p: p.i }); p.backGate = lerp(a, b, 0.5); }
      else bound(bk, bh, b0, b1, p);
    }
    // ---- side passage: a gate level with the front of the house, only where there's a way past it
    // (none across a drive that runs on to a garage: the car has to get to it)
    for (const [g, x0, x1, dr] of [[gap0, 0, gap0, drive && p.driveAt !== 1], [gap1, W - gap1, W, drive && p.driveAt === 1]]) if (g > 0.75 && !(dr && p.garage) && !commercial && !(p.half === 0 && x1 === W) && !(p.half === 1 && x0 === 0)) {
      const z = dr ? hb - 0.35 : frontAt + 0.6, w = x1 - x0; if (w < 1.35) gates.push({ m: I.gSide, at: at((x0 + x1) / 2, z), yaw: yaw(p.h.face), w: w - 0.1, h: 1.8, p: p.i });
      else { const wide = Math.min(w - 0.15, dr ? 2.4 : 1.05), house = x0 === 0 ? 1 : 0, g0 = house ? x1 - wide - 0.05 : x0 + 0.05; gates.push({ m: wide > 1.5 ? I.gYard : I.gSide, at: at(g0 + wide / 2, z), yaw: yaw(p.h.face), w: wide, h: 1.8, p: p.i }); if (w - wide > 0.3) house ? bound('fence', 1.7, at(x0, z), at(g0, z), p) : bound('fence', 1.7, at(g0 + wide, z), at(x1, z), p); }
      // A plot that widens towards the back leaves a gap beside the gate: fence it out to the plot's own side.
      const [d, X] = x0 === 0 ? [d0, 0] : [d1, W], e = X + dot(d, u) * z / dot(d, n); if (x0 === 0 ? e < -0.25 : e > W + 0.25) bound('fence', 1.7, at(X, z), at(e, z), p);
    }
    // ---- a car on the drive
    if (drive && !works && r() < 0.62) { const z = Math.max(p.gated ? 3.9 : 0, Math.min(p.set + 2.4, Math.max(2.9, p.set - 0.4))), c = at((drive[0] + drive[1]) / 2, z); const car = { at: c, yaw: yaw(r() < 0.75 ? n : mul(n, -1)), k: Math.floor(r() * 997) }; if (!EMPTY.has(p.model)) cars.push(car); }
    if (commercial) {
      if (shop && !h.parade) { const c = at(W * 0.5, Math.min(hb + 1.0, (hb + Math.min(D0, D1)) / 2)); if (Math.min(D0, D1) - hb > 2) items.push({ m: 'bin.trade', at: at(W * (0.25 + 0.5 * p.r1), hb + 0.8), yaw: yaw(n), p: p.i }); if (Math.min(D0, D1) - hb > 7 && r() < 0.5) cars.push({ at: at(W / 2, Math.min(D0, D1) - 3.2), yaw: yaw(n), k: Math.floor(r() * 997), van: r() < 0.5 }); }
      if (works) { for (let k = 0; k < 2; k++) if (r() < 0.7 && p.set > 6) cars.push({ at: at(k ? W - 2 : 2, 3.6), yaw: yaw(n), k: Math.floor(r() * 997), van: r() < 0.45 }); }
      if (works) yard(p, { at, W, hb, u, n, D0, D1, hx0, hx1, items, quad });
      continue;
    }
    // ---- the back garden, laid out from the house outwards
    const RD = Math.min(D0, D1) - hb, inner = shrink(p.q, 0.97), put = (m, x, z, y, s = 1) => { const q = at(x, z), m0 = m === I.shed ? 1.6 : m === I.shed2 ? 1.1 : m === I.swing ? 2.1 : m === I.picnic ? 1.1 : 0.5; if (!inPoly(q, inner) || built.some((g) => x > g[0] - m0 && x < g[2] + m0 && z > g[1] - m0 && z < g[3] + m0)) return false; items.push({ m, at: q, yaw: y, s, p: p.i }); return true; };
    const bins = (x, z, y) => { put('bin.green', x, z, y); put('bin.blue', x + 0.68, z, y); };
    if (pr.yard) {
      if (RD > 3) { bins(p.r1 < 0.5 ? W - 1.6 : 0.6, hb + RD - 0.6, yaw(n)); if (r() < 0.35 && RD > 5) put(r() < 0.5 ? I.shed2 : I.shed2, p.r1 < 0.5 ? 1.1 : W - 1.1, hb + RD - 1.2, yaw(mul(n, -1))); if (r() < 0.4 && RD > 5) put(I.dryer2, W / 2, hb + RD / 2, r() * 90); if (r() < 0.5) put(r() < 0.5 ? I.pot : I.pot2, 0.5, hb + 0.6, 0); if (r() < 0.14) put(I.picnic, W / 2, hb + 2, yaw(u)); }
    } else {
      const pd = Math.min(RD - 1.5, 2.2 + r() * 1.6), pw = (hx1 - hx0) * (0.55 + r() * 0.45), px = p.r1 < 0.5 ? hx0 : hx1 - pw;
      if (pd > 1.2 && rear === 'grass') quad(r() < 0.5 ? 'patio' : 'flags', px + 0.05, hb, px + pw - 0.05, hb + pd);
      if (RD > 6) {
        const sx = p.r1 < 0.5 ? 1 : 0, big = W > 7;
        if (r() < 0.66) { const s = big && r() < 0.6 ? I.shed : I.shed2, k = s === I.shed ? 1.7 : 1.25; if (put(s, sx ? W - k : k, hb + RD - 1.7, yaw(mul(n, -1)))) quad('concrete', sx ? W - 2 * k + 0.1 : 0.1, hb + RD - 3, sx ? W - 0.1 : 2 * k - 0.1, hb + RD - 0.4); }
        if (r() < 0.45) put(r() < 0.6 ? I.dryer : I.dryer2, W * (0.35 + 0.3 * r()), hb + pd + 2 + r() * 2, r() * 90);
        if (r() < 0.16 && RD > 10) put(I.swing, W * 0.5, hb + RD * 0.55, yaw(u)); else if (r() < 0.2) put(I.picnic, px + pw / 2, hb + pd / 2 + 0.2, yaw(u) + r() * 30);
        if (r() < 0.12) put(r() < 0.5 ? I.bbq : I.bbq2, px + 0.6, hb + pd - 0.5, r() * 360);
        if (r() < 0.4 && RD > 9) put([I.tree1, I.tree2, I.maple, I.conifer][Math.floor(r() * 4)], sx ? 1.8 : W - 1.8, hb + RD - 2.2 - r() * 2, r() * 360, 0.6 + r() * 0.35);
        const nb = Math.floor(r() * 4); for (let k = 0; k < nb; k++) put(I.shrub, (k + sx) % 2 ? 0.7 : W - 0.7, hb + pd + 1 + r() * Math.max(0, RD - pd - 4), r() * 360, 0.7 + r() * 0.6);
        // A flower bed along one fence.
        if (r() < 0.4 && RD > 8 && rear === 'grass') quad('soil', sx ? 0.15 : W - 0.85, hb + pd + 0.5, sx ? 0.85 : W - 0.15, hb + RD - 3.4);
      }
      if (r() < 0.8) { const dside = p.driveAt === 1 ? W - 1.7 : 0.7; if (gap0 > 1 && p.driveAt !== 0) bins(0.4, frontAt + 1.6, yaw(u)); else bins(p.r1 < 0.5 ? hx0 + 0.6 : hx1 - 1.4, hb + 0.5, yaw(n)); }
    }
    // ---- the front garden
    if (p.set >= 2.4 && !h.own) {
      const free = (x) => !openings.some(([a, b]) => x > a - 0.6 && x < b + 0.6), beds = paveFront === 'grass' && r() < 0.5;
      if (beds) { const xs = [0.4, ...openings.flatMap(([a, b]) => [a - 0.1, b + 0.1]), W - 0.4]; for (let k = 0; k + 1 < xs.length; k += 2) if (xs[k + 1] - xs[k] > 1) quad('soil', xs[k], p.set - 0.75, xs[k + 1], p.set - 0.1); }
      const m = Math.floor(r() * 3); for (let k = 0; k < m; k++) { const x = 0.7 + r() * (W - 1.4); if (free(x)) put(r() < 0.75 ? I.shrub : I.pot2, x, p.set - 0.45, r() * 360, 0.55 + r() * 0.35); }
      if (p.set > 4.4 && r() < 0.16) { const x = 1.2 + r() * (W - 2.4); if (free(x)) put(r() < 0.6 ? I.maple : I.tree1, x, 1.7 + r(), r() * 360, 0.5 + r() * 0.25); }
      if (!pr.yard && r() < 0.2 && paveFront !== 'grass') { const x = hx0 + 0.6; if (free(x)) bins(x, p.set - 0.5, yaw(mul(n, -1))); }
    }
  }
  // Nothing stands on a road or pavement: runs that stray over one are cut back to the plot side of it.
  const inside = (o, p) => Math.min(...o.q.map((v, i) => { const u = sub(o.q[(i + 1) % 4], v); return Math.abs((p[0] - v[0]) * u[1] - (p[1] - v[1]) * u[0]) / (len(u) || 1); }));
  const cut = trim(bounds, (q, b) => { if (land.roadAt(q) <= -0.12 || land.laneAt(q) <= -0.2) return false; const o = plotAt(q); return !o || o.i === b.p || inside(o, q) < 0.6; });
  gates.push(...late);
  // Nobody lives in a boarded-up house: no bins put out, no washing, no pots or barbecue, nothing kept up.
  const kept = new Set(['bin.green', 'bin.blue', I.dryer, I.dryer2, I.bbq, I.bbq2, I.swing, I.picnic, I.pot, I.pot2, I.olive, I.pergola]);
  for (let i = items.length - 1; i >= 0; i--) if (items[i].p >= 0 && kept.has(items[i].m) && EMPTY.has(ps[items[i].p].model)) items.splice(i, 1);
  return { bounds: cut, gates, items, surf, cars, drops, errs, plotAt };
}
