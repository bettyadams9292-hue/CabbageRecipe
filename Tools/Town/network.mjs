// Streets into a network: junctions where they meet, edges between, and what each junction is.
import { add, sub, mul, dot, len, norm, segX, fillet, cumul, atS, nearestOn, sparse, bbox } from './geo.mjs';
import { lay, CANAL, RAIL, BURN } from './skeleton.mjs';
import streetsOf from './streets.mjs';

/** Carriageway and footway (m) and speed (mph). */
export const CLASS = { Main: { w: 7.3, fw: 2.6, mph: 30 }, Avenue: { w: 6.7, fw: 2.2, mph: 30 }, Residential: { w: 5.5, fw: 1.9, mph: 20 }, Close: { w: 4.8, fw: 1.8, mph: 20 }, BackLane: { w: 3.2, fw: 0, mph: 10 }, Footpath: { w: 2, fw: 0, mph: 0 } };
export const HEAD_R = 7.5;
// Pavements outside shops and offices are wider than outside houses: about 3 m, room for people, a bench and a door.
const WIDE = { highstreet: 3.2, shops: 2.6, offices: 2.4 };
export const half = (s) => s.w / 2 + s.fw;

export function build() {
  const L = lay(), S = [];
  for (const g of L.streets) {
    // Side streets reach the middle of the street they leave; that junction is part of the host's own ground.
    S.push({ name: g.name, cls: 'Game', game: g, w: g.w, fw: 2.8, mph: 20, line: [g.ja, g.a, g.b, g.jb], p: '-' });
  }
  for (const s of streetsOf(L.by)) { const c = CLASS[s.t]; if (!c) throw new Error('class ' + s.t); S.push({ name: s.n, cls: s.t, w: c.w, fw: Math.max(c.fw, WIDE[s.p] || 0), mph: c.mph, p: s.p || '-', ends: s.ends, head: s.head, line: sparse(fillet(s.pts, s.t === 'Main' || s.t === 'Avenue' ? 30 : 14)) }); }
  S.forEach((s, i) => { s.i = i; });
  // Ends marked to reach on: straight ahead to the first road, or back onto one just behind.
  for (const s of S) for (const end of [0, 1]) {
    if (!s.ends || !s.ends.includes(end ? '>' : '<')) continue;
    const l = s.line, k = end ? l.length - 1 : 0, p = l[k], q = l[end ? k - 1 : 1], d = norm(sub(p, q)), from = add(p, mul(d, -14)), to = add(p, mul(d, 45));
    let best = null;
    for (const b of S) { if (b === s || (b.cls === 'BackLane' && s.cls !== 'BackLane')) continue; for (let i = 1; i < b.line.length; i++) { const x = segX(from, to, b.line[i - 1], b.line[i]); if (x && (!best || Math.abs(x.t * 59 - 14) < Math.abs(best.t * 59 - 14))) best = { ...x, b }; } }
    if (!best) { if (!S.some((b) => b !== s && nearestOn(b.line, p).d < 6)) s.loose = true; continue; }
    while (l.length > 2 && dot(sub(l[end ? l.length - 2 : 1], best.p), d) > -1) end ? l.splice(l.length - 2, 1) : l.splice(1, 1);
    l[end ? l.length - 1 : 0] = best.p;
  }
  // Any end within 6 m of another street is put on it.
  for (const a of S) { if (a.cls === 'Game') continue; for (const end of [0, 1]) { const k = end ? a.line.length - 1 : 0; let best = null; for (const b of S) { if (b === a) continue; const n = nearestOn(b.line, a.line[k]); if (n.d < 6 && (!best || n.d < best.d)) best = n; } if (best) a.line[k] = best.p; } }
  const nodes = [], at = (p) => { for (const n of nodes) if (len(sub(n.p, p)) < 5) return n.id; nodes.push({ id: nodes.length, p }); return nodes.length - 1; };
  const cuts = S.map((s) => { s.cs = cumul(s.line); return []; });
  S.forEach((s, i) => { cuts[i].push({ s: 0, n: at(s.line[0]) }, { s: s.cs[s.cs.length - 1], n: at(s.line[s.line.length - 1]) }); });
  const bb = S.map((s) => bbox(s.line)), apart = (p, q) => p[0] > q[2] + 1 || q[0] > p[2] + 1 || p[1] > q[3] + 1 || q[1] > p[3] + 1;
  for (let i = 0; i < S.length; i++) for (let j = i + 1; j < S.length; j++) if (!apart(bb[i], bb[j])) for (let a = 1; a < S[i].line.length; a++) for (let b = 1; b < S[j].line.length; b++) {
    const x = segX(S[i].line[a - 1], S[i].line[a], S[j].line[b - 1], S[j].line[b]); if (!x) continue; const n = at(x.p);
    cuts[i].push({ s: S[i].cs[a - 1] + x.t * (S[i].cs[a] - S[i].cs[a - 1]), n }); cuts[j].push({ s: S[j].cs[b - 1] + x.u * (S[j].cs[b] - S[j].cs[b - 1]), n });
  }
  // Two streets that both bend exactly where they cross meet there too (their pieces only touch at the ends).
  for (let i = 0; i < S.length; i++) for (let j = 0; j < S.length; j++) if (i !== j && !apart(bb[i], bb[j])) for (let a = 1; a + 1 < S[i].line.length; a++) {
    const p = S[i].line[a], q = nearestOn(S[j].line, p), T = S[j].cs[S[j].cs.length - 1]; if (q.d > 0.5 || q.s < 1 || q.s > T - 1) continue;
    const n = at(p); cuts[i].push({ s: S[i].cs[a], n }); cuts[j].push({ s: q.s, n });
  }
  S.forEach((a, ai) => { for (const c of cuts[ai].slice(0, 2)) S.forEach((b, bi) => { if (bi === ai) return; const n = nearestOn(b.line, nodes[c.n].p), T = b.cs[b.cs.length - 1]; if (n.d < 5 && n.s > 1 && n.s < T - 1) cuts[bi].push({ s: n.s, n: c.n }); }); });
  const edges = [];
  S.forEach((a, ai) => {
    const cs = cuts[ai].sort((p, q) => p.s - q.s).filter((c, k, r) => !k || c.n !== r[k - 1].n);
    for (let k = 1; k < cs.length; k++) {
      const s0 = cs[k - 1].s, s1 = cs[k].s, pts = [nodes[cs[k - 1].n].p]; a.line.forEach((p, i) => { if (a.cs[i] > s0 + 0.5 && a.cs[i] < s1 - 0.5) pts.push(p); }); pts.push(nodes[cs[k].n].p);
      edges.push({ id: edges.length, street: ai, from: cs[k - 1].n, to: cs[k].n, pts, L: s1 - s0 });
    }
  });
  for (const n of nodes) n.arms = edges.flatMap((e) => [e.from === n.id ? [e, e.pts] : null, e.to === n.id ? [e, [...e.pts].reverse()] : null].filter(Boolean)).map(([e, pts]) => { const q = atS(pts, cumul(pts), 12).p; return { e, street: e.street, dir: Math.atan2(q[1] - n.p[1], q[0] - n.p[0]) }; });
  return { S, nodes, edges, game: L };
}

/** What can't be right in a street network. */
export function check(net) {
  const { S, nodes, edges } = net, E = [], push = (kind, at, msg) => E.push({ kind, at, msg }), nm = (a) => S[a.street].name;
  for (const s of S) if (s.loose) push('loose-end', s.line[0], `${s.name} was meant to reach a road and doesn't`);
  for (const n of nodes) {
    const arms = n.arms.filter((a) => S[a.street].cls !== 'Footpath'), names = [...new Set(arms.map(nm))].join(' / ');
    n.kind = arms.length === 1 ? 'End' : arms.length === 2 ? 'Bend' : arms.length === 3 ? 'Tee' : 'Cross';
    if (arms.length === 1) {
      const s = S[arms[0].street];
      const edge = Math.abs(n.p[0]) > 1410 || n.p[1] < -630;
      if (edge) n.reason = 'level edge'; else if (s.cls === 'Close' || ['Lock Road', 'Enterprise Way'].includes(s.name)) { n.kind = 'TurningHead'; n.reason = 'close'; } else if (s.cls === 'Footpath' || (s.cls === 'BackLane' && !s.ends)) n.reason = 'yard'; else push('dead-end', n.p, `${s.name} stops without a reason`);
      if (arms[0].e.L < 15) push('stub', n.p, `${s.name} runs ${arms[0].e.L.toFixed(0)} m past a junction`);
    }
    if (arms.length > 4) push('star', n.p, `${arms.length} arms: ${names}`);
    const a = arms.map((x) => x.dir).sort((p, q) => p - q);
    if (a.length > 2) for (let k = 0; k < a.length; k++) { const g = (((a[(k + 1) % a.length] - a[k]) + 2 * Math.PI) % (2 * Math.PI)) * 180 / Math.PI; if (g < 44) { push('sharp', n.p, `${g.toFixed(0)}° at ${names}`); break; } }
  }
  // Nothing may cross a game street between its ends (its own side street's mouth aside).
  for (const e of edges) { const s = S[e.street]; if (s.cls !== 'Game') continue; const es = edges.filter((x) => x.street === e.street); if (es[0] !== e) continue;
    for (const x of es.slice(0, -1)) { const n = nodes[x.to]; for (const a of n.arms) { const o = S[a.street]; if (o !== s && !(o.game && (o.game.host === s.game.id || s.game.host === o.game.id))) push('crosses-game-street', n.p, `${o.name} meets ${s.name} part way along`); } } }
  const real = (i) => nodes[i].arms.filter((a) => !['BackLane', 'Footpath'].includes(S[a.street].cls)).length > 2; // service lanes and paths may open near a corner
  // Junctions too close together; parallel streets too close for a row of plots.
  for (const e of edges) if (e.L < 18 && S[e.street].cls !== 'BackLane' && real(e.from) && real(e.to)) push('close-junctions', e.pts[0], `${S[e.street].name}: junctions ${e.L.toFixed(0)} m apart`);
  // All one network.
  const seen = new Set([0]), q = [0]; while (q.length) { const n = nodes[q.pop()]; for (const a of n.arms) for (const m of [a.e.from, a.e.to]) if (!seen.has(m)) { seen.add(m); q.push(m); } }
  for (const n of nodes) if (!seen.has(n.id)) push('cut-off', n.p, `${n.arms.map(nm).join(' / ')} isn't joined to the town`);
  return E;
}

if (import.meta.url === `file:///${(process.argv[1] || '').replace(/\\/g, '/')}`) {
  const { Canvas, text } = await import('./raster.mjs'); const { RIVER, corridor } = await import('./skeleton.mjs'); const { OPEN } = await import('./streets.mjs');
  const net = build(), errs = check(net), A = process.argv.slice(2).map(Number), K = A[4] || 1, X0 = A[0] || -1500, Z1 = A[1] || 880, cv = new Canvas(Math.round((A[2] || 2940) * K), Math.round((A[3] || 1560) * K), [232, 236, 214]), P = (p) => [(p[0] - X0) * K, (Z1 - p[1]) * K];
  cv.poly(RIVER.map(P), [150, 190, 215]); for (const o of OPEN) cv.poly(o.pts.map(P), o.k === 'carpark' ? [190, 190, 190] : [160, 205, 140]);
  cv.polyline(CANAL.map(P), 10 * K, [120, 170, 210]); cv.polyline(BURN.map(P), 5 * K, [120, 170, 210]); cv.polyline(RAIL.map(P), 9 * K, [110, 40, 40]);
  for (const g of net.game.streets) cv.poly(corridor(g).map(P), [225, 150, 130], 0.7);
  for (const s of net.S) cv.polyline(s.line.map(P), s.w * K, s.cls === 'BackLane' ? [170, 120, 90] : s.cls === 'Game' ? [200, 20, 20] : s.cls === 'Main' ? [30, 30, 30] : [85, 80, 80]);
  for (const s of net.S) if (s.cls !== 'BackLane') { const m = atS(s.line, s.cs, s.cs[s.cs.length - 1] * (0.3 + 0.2 * (s.i % 3))).p; text(cv, s.name.replace('’', ''), P(m)[0] - s.name.length * 3 * Math.max(1, Math.floor(K)), P(m)[1] - 4, [0, 0, 110], Math.max(1, Math.floor(K))); }
  for (const e of errs) cv.disc(P(e.at), 7, [240, 0, 170]);
  cv.save(process.argv[7] || 'Logs/town/network.png'); console.log(`${net.S.length} streets, ${net.nodes.length} nodes, ${net.edges.length} edges, ${errs.length} problems`); for (const e of errs) console.log(' ', e.kind, e.at.map(Math.round) + '', e.msg);
}
