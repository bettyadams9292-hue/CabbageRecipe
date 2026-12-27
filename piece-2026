// What a street has on it: lamps, names, drains, covers, post boxes, bins, stops and parked cars, by its class.
import { AVENUES } from './planting.mjs';
import { add, sub, mul, len, left, lerp, rng, atS } from './geo.mjs';
import { half } from './network.mjs';
import { P } from './houses.mjs';
// Stops on the way to a junction no bus can get through, so none ever comes (Hard Graft > Traffic > Explain missed bus
// stops). Taken out at the end, so that nothing else on those streets moves.
const NO_BUS = [[-897, -181], [-438, -534], [-109, -557], [1094, 696]];
export function streetThings(net, ps, det) {
  const lamps = [], signs = [], flat = [], things = [], parked = [], stops = [], zebras = [], yaw = (d) => Math.atan2(d[0], d[1]) * 180 / Math.PI;
  const doors = new Map(), hit = (s, side, t, m) => (doors.get(`${s}:${side}`) || []).some(([a, b]) => t > a - m && t < b + m);
  for (const p of ps) if (p.drive) { const k = `${p.street}:${p.side}`; if (!doors.has(k)) doors.set(k, []); const W = len(sub(p.q[1], p.q[0])), a = p.s - W / 2 + (p.side > 0 ? p.drive[0] : p.drive[0]); doors.get(k).push([a, a + p.drive[1] - p.drive[0]]); }
  const prof = new Map(); for (const p of ps) { const k = `${p.street}:${p.side}`; prof.set(k, p.prof); }
  const traded = new Set(ps.filter((p) => ['shops', 'highstreet', 'offices'].includes(p.prof)).map((p) => p.street));
  for (const s of net.S) {
    if (s.cls === 'Game' || s.cls === 'Footpath') continue; const L = s.cs[s.cs.length - 1], r = rng('street ' + s.name), h = s.w / 2, main = s.cls === 'Main' || s.cls === 'Avenue';
    // Places on this street where another road opens.
    const mouths = net.nodes.filter((n) => n.arms.some((a) => a.street === s.i) && (n.arms.length > 2 || n.kind === 'TurningHead')).map((n) => { let b = 0, bd = 1e9; for (let t = 0; t <= L; t += 1) { const d = len(sub(atS(s.line, s.cs, t).p, n.p)); if (d < bd) { bd = d; b = t; } } return b; });
    const clear = (t, m) => t > 2 && t < L - 2 && !mouths.some((x) => Math.abs(x - t) < m), at = (t, side, off) => { const q = atS(s.line, s.cs, t), n = mul(left(q.d), side); return { p: add(q.p, mul(n, off)), n, d: q.d }; };
    if (s.cls === 'BackLane') { for (let t = 14; t < L - 6; t += 38) { const q = at(t, 1, 0.9); if (clear(t, 5)) flat.push({ m: 'dcgppbwi', at: q.p, yaw: yaw(q.d) }); } continue; }
    // Lamps at the back of the kerb: one side on narrow streets, both in turn on main ones.
    let k = 0; for (let t = 9; t < L - 4; t += main ? 27 : 31, k++) { const usual = main ? (k & 1 ? 1 : -1) : s.i & 1 ? 1 : -1; let done = false; for (const side of [usual, -usual]) { for (const j of [0, 2, -2, 4, -4, 6, -6, 8, -8]) { if (Math.abs(j) > 4 && side === usual && main) continue; if (!clear(t + j, 8) || hit(s.i, side, t + j, 0.8)) continue; const q = at(t + j, side, h + 0.45); if (lamps.some((l) => len(sub(l.at, q.p)) < 13)) continue; lamps.push({ at: q.p, over: mul(q.n, -1), main }); done = true; break; } if (done) break; } }
    for (let t = 6; t < L - 4; t += 36) for (const side of [1, -1]) if (clear(t, 7)) { const q = at(t, side, h - 0.24); flat.push({ m: '3a8aav1l', at: q.p, yaw: yaw(q.d) }); }
    for (let t = 20; t < L - 8; t += 55) if (clear(t, 6)) { const q = at(t, r() < 0.5 ? 1 : -1, 0.9); flat.push({ m: 'dcgppbwi', at: q.p, yaw: r() * 360 }); }
    // Its name, where you turn into it.
    for (const e of [0, 1]) { const n = net.nodes.find((q) => len(sub(q.p, e ? s.line[s.line.length - 1] : s.line[0])) < 5); if (!n || n.arms.length < 3) continue; const other = Math.max(...n.arms.filter((a) => a.street !== s.i).map((a) => half(net.S[a.street])), 4), t = e ? L - other - 3.4 : other + 3.4; if (t < 3 || t > L - 3) continue; const side = e ? 1 : -1, q = at(t, side, half(s) - 0.18); signs.push({ name: s.name, at: q.p, yaw: yaw(mul(q.n, -1)) }); }
    const shops = [1, -1].some((d) => ['shops', 'highstreet'].includes(prof.get(`${s.i}:${d}`)));
    for (let t = 24 + r() * 20; t < L - 10; t += shops ? 34 : 210) { const side = r() < 0.5 ? 1 : -1; if (clear(t, 8) && !hit(s.i, side, t, 1)) { const q = at(t, side, h + 0.5); things.push({ m: r() < 0.5 ? '8xtsc6yc' : '5fpixb58', at: q.p, yaw: yaw(mul(q.n, -1)) }); if (shops && r() < 0.5 && s.fw > 2.1) { const b = at(t + 2.2, side, h + 0.75); things.push({ m: 'v61xpxen', at: b.p, yaw: yaw(b.n) }); } } }
    if (r() < (shops ? 0.8 : 0.22) && L > 80) { const t = L * (0.35 + 0.3 * r()), side = r() < 0.5 ? 1 : -1; if (clear(t, 9) && !hit(s.i, side, t, 1.5)) { const q = at(t, side, h + 0.5); things.push({ m: 'postbox', at: q.p, yaw: yaw(mul(q.n, -1)) }); } }
    if (r() < 0.55 && L > 60) { const t = 15 + r() * (L - 30), side = r() < 0.5 ? 1 : -1; if (clear(t, 8) && !hit(s.i, side, t, 1)) { const q = at(t, side, half(s) - 0.3); things.push({ m: 'lh7fs168', at: q.p, yaw: yaw(mul(q.n, -1)) }); } }
    if (!main && r() < 0.12) { const t = L * 0.5, side = 1; if (clear(t, 8) && !hit(s.i, side, t, 1)) { const q = at(t, side, half(s) - 0.45); things.push({ m: '7d29enn7', at: q.p, yaw: yaw(mul(q.n, -1)) }); } }
    if (main && L > 160) for (let t = 90; t < L - 50; t += 330) for (const side of [1, -1]) for (const j of [0, 10, 20, -14]) { const u = t + j + side * 22; if (!clear(u, 16) || hit(s.i, side, u, 2)) continue; const q = at(u, side, h + 0.5); const own = ps.filter((p) => p.street === s.i && p.side === side && Math.abs(p.s - u - 2.4) < len(sub(p.q[1], p.q[0])) / 2 + 2.2); stops.push({ street: s.i, side, s: u, shelter: s.fw > 2.5 && own.every((p) => p.set >= 2) && !det.gates.some((g) => len(sub(g.at, [q.p[0] + q.n[0] * (s.fw - 0.5) - q.n[1] * 2.6, q.p[1] + q.n[1] * (s.fw - 0.5) + q.n[0] * 2.6])) < 2.8) ? 1 : 0, at: q.p, yaw: yaw(mul(q.n, -1)) }); break; }
    // Zebra crossings on the busy roads: closer together by the shops, clear of junctions, stops and drives.
    if (main && L > 120) for (let t = shops ? 60 : 90; t < L - 40; t += shops ? 150 : 300) for (const j of [0, 8, -8, 16, -16, 24, -24, 34]) {
      const u = t + j; if (ps.filter((p) => p.street === s.i && Math.abs(p.s - u) < 45).length < 4) continue;   // only where people live or shop
      if (!clear(u, 22) || hit(s.i, 1, u, 2) || hit(s.i, -1, u, 2) || stops.some((b) => b.street === s.i && Math.abs(b.s - u) < 20) || zebras.some((z) => z.street === s.i && Math.abs(z.s - u) < 90)) continue;
      const q = atS(s.line, s.cs, u), bend = atS(s.line, s.cs, Math.min(L, u + 12)).d; if (q.d[0] * bend[0] + q.d[1] * bend[1] < 0.97) continue;
      const ends = [1, -1].map((k) => at(u, k, h + 0.4).p); if (lamps.some((l) => ends.some((e) => len(sub(l.at, e)) < 2.2))) continue;
      for (let i = things.length - 1; i >= 0; i--) if (ends.some((e) => len(sub(things[i].at, e)) < 2.6)) things.splice(i, 1);
      for (let i = flat.length - 1; i >= 0; i--) if (len(sub(flat[i].at, q.p)) < h + 1 && Math.abs((flat[i].at[0] - q.p[0]) * q.d[0] + (flat[i].at[1] - q.p[1]) * q.d[1]) < 1.8) flat.splice(i, 1);
      zebras.push({ street: s.i, s: u, at: q.p, yaw: yaw(q.d), ends }); break;
    }
    // Trees in the pavement of a shopping street, in turn along each side.
    if (s.cls === 'Main' && shops) { let k = s.i; for (let t = 22; t < L - 14; t += 19) { const side = k++ & 1 ? 1 : -1, q = at(t, side, h + 0.75);
      if (!clear(t, 11) || hit(s.i, side, t, 1.5) || [...lamps, ...things, ...signs].some((o) => len(sub(o.at, q.p)) < 3) || stops.some((b) => b.street === s.i && b.side === side && Math.abs(b.s - t) < 9) || zebras.some((z) => z.street === s.i && Math.abs(z.s - t) < 9)) continue;
      const two = AVENUES[s.i % 2 ? 0 : 1]; things.push({ m: two[Math.floor(r() * 2)], at: q.p, yaw: r() * 360, s: 0.80 + 0.14 * r() }); } }
    // Room to swing out and back: more by a wide junction, and none left standing on a bend.
    const wide = net.nodes.filter((n) => n.arms.some((a) => a.street === s.i) && (n.arms.length > 2 || n.kind === 'TurningHead')).map((n) => ({ p: n.p, m: 20 + Math.max(0, ...n.arms.filter((a) => a.street !== s.i).map((a) => net.S[a.street].w / 2 - 2.75)) * 1.5 + 3 }));
    const room = (t) => { const q = atS(s.line, s.cs, t).p; return !wide.some((n) => len(sub(q, n.p)) < n.m); }, straight = (t) => { const a = atS(s.line, s.cs, Math.max(0, t - 14)).d, b = atS(s.line, s.cs, Math.min(L, t + 14)).d; return a[0] * b[0] + a[1] * b[1] > 0.94; };
    // Cars at the kerb: most outside terraces, few where houses have drives, none on main roads.
    const busy = s.cls === 'Main' || (s.cls === 'Avenue' && traded.has(s.i));   // double yellows (TownGround.Busy)
    if (!busy) for (const side of [s.i & 2 ? 1 : -1]) { const pr = P[prof.get(`${s.i}:${side}`)], want = !pr ? 0.05 : pr.drive ? 0.16 : pr.shop || shops ? 0.45 : pr.yard ? 0.5 : 0.36; for (let t = 15; t < L - 15; t += 5.6 + r() * 1.2) if (r() < want && clear(t, 20) && !zebras.some((z) => z.street === s.i && Math.abs(z.s - t) < 14) && room(t) && straight(t) && !hit(s.i, side, t, 3)) { const q = at(t, side, h - 1.02); parked.push({ at: q.p, yaw: yaw(mul(q.d, (r() < 0.82 ? 1 : -1) * side)), k: Math.floor(r() * 997), s: s.i, side, t }); } }
    // Street trees where the houses have gardens: one sort to a street, at the kerb, clear of lamps and drives, with 1.4 m left to walk past.
    const leafy = { interwar: 0.7, edwardian: 0.6, villa: 0.9, modern: 0.45, postwar: 0.35 }, r2 = rng('trees ' + s.name), any = r2(), sort = AVENUES[Math.floor(r2() * AVENUES.length)];
    if (s.cls !== 'Main' && L > 60) for (const side of [1, -1]) { if (any > (leafy[prof.get(`${s.i}:${side}`)] || 0)) continue; for (let t = side > 0 ? 18 : 29; t < L - 14; t += 23) { const u = t + (r2() - 0.5) * 3, q = at(u, side, h + 0.42), size = 0.70 + 0.2 * r2();
      if (!clear(u, 13) || hit(s.i, side, u, 1.6) || lamps.some((o) => len(sub(o.at, q.p)) < 5.5) || [...things, ...signs].some((o) => len(sub(o.at, q.p)) < 2.6) || det.gates.some((g) => len(sub(g.at, q.p)) < 2.3) || stops.some((b) => b.street === s.i && b.side === side && Math.abs(b.s - u) < 10) || zebras.some((z) => z.street === s.i && Math.abs(z.s - u) < 10)) continue;
      things.push({ m: sort[Math.floor(r2() * sort.length)], at: q.p, yaw: r2() * 360, s: size }); } }
  }
  const served = stops.filter((b) => !NO_BUS.some((p) => len(sub(b.at, p)) < 2));
  if (stops.length - served.length !== NO_BUS.length) console.log(` ${NO_BUS.length} bus stops should have been left out, ${stops.length - served.length} were: check NO_BUS in street.mjs`);
  return { lamps, signs, flat, things, parked, stops: served, zebras };
}
