// The whole plan in one go: build, check, and write what Unity reads (Resources/World/town.bytes) and what the pictures
// read (Logs/town/plan.json). Nothing is written to the game if a check that matters fails (--force to look anyway).
import { planting } from './planting.mjs';
import { writeFileSync, mkdirSync } from 'node:fs';
import { add, sub, mul, dot, len, left, lerp, shrink, polysOverlap, bbox, inPoly, atS } from './geo.mjs';
import { build, check, half } from './network.mjs'; import { cached } from './cache.mjs'; import { detail, B, M } from './detail.mjs';
import { ground, KIND, GX, GZ, GW, GH } from './ground.mjs'; import { streetThings } from './street.mjs';
import { RIVER, CANAL, RAIL, BURN } from './skeleton.mjs'; import { OPEN, BEHIND } from './streets.mjs'; import { H, P } from './houses.mjs';
let parks = null; try { parks = await import('./parks.mjs'); } catch (e) { if (e.code !== 'ERR_MODULE_NOT_FOUND') throw e; }

const T = [Date.now()], laps = [], lap = (n) => { T.push(Date.now()); laps.push(`${n} ${((T[T.length - 1] - T[T.length - 2]) / 1000).toFixed(1)}`); };
const net = build(); const errs = check(net).map((e) => ({ kind: 'network: ' + e.kind, at: e.at, msg: e.msg })); lap('network');
const { plots: ps, land } = cached(net); lap('plots');
const D = detail(net, ps, land); lap('gardens'); const G = ground(net, ps, land, D); lap('land'); const S = streetThings(net, ps, D); lap('streets');
if (parks) { const said = parks.lay({ net, ps, land, D, G, S }); mkdirSync('Logs/town', { recursive: true }); writeFileSync('Logs/town/open-land.txt', said.join('\n')); lap('parks'); } planting(D.items);

// -------------------------------------------------------------------------------- checks
const E = (kind, at, msg) => errs.push({ kind, at, msg }), addr = (p) => `${p.no[0]} ${net.S[p.street].name}`;
const seen = new Map(); for (const p of ps) { if (!p.no || !p.no.length) E('missing address', p.h.p, `plot ${p.id}`); for (const n of p.no) { const k = `${n} ${net.S[p.street].name}`; if (seen.has(k)) E('duplicate address', p.h.p, k); seen.set(k, p); } }
for (const p of ps) {
  if (p.half !== 1) { const whole = p.half === 0 ? [p.q[0], ps[p.i + 1].q[1], ps[p.i + 1].q[2], p.q[3]] : p.q, big = shrink(whole, 1.012); for (const c of shrink(p.h.fp, 0.99)) if (!inPoly(c, big)) { E('building outside its plot', c, addr(p)); break; } }
  for (const c of p.h.fp) if (land.roadAt(c) < -0.05 || land.laneAt(c) < -0.05) { E('building on a road', c, addr(p)); break; }
  const own = P[p.prof]; if (p.front !== 'none' && !H[p.model].works && !p.doorAt.length) E('no way to the door', p.h.p, addr(p));
}
const grid = new Map(); ps.forEach((p) => { const b = bbox(p.h.fp); for (let x = Math.floor(b[0] / 20); x <= b[2] / 20; x++) for (let z = Math.floor(b[1] / 20); z <= b[3] / 20; z++) { const k = `${x},${z}`; if (!grid.has(k)) grid.set(k, []); grid.get(k).push(p); } });
const done = new Set(); for (const l of grid.values()) for (let i = 0; i < l.length; i++) for (let j = i + 1; j < l.length; j++) { const a = l[i], b = l[j]; if (a.h === b.h || (a.half !== undefined && b.h.p === a.h.p)) continue; const k = a.i < b.i ? `${a.i}:${b.i}` : `${b.i}:${a.i}`; if (done.has(k)) continue; done.add(k); if (polysOverlap(shrink(a.h.fp, 0.96), shrink(b.h.fp, 0.96))) E('buildings overlap', a.h.p, `${addr(a)} / ${addr(b)}`); }
for (const b of D.bounds) { if (b.kind === 'parapet') continue; const L = len(sub(b.b, b.a)), n = Math.max(2, Math.ceil(L)); let road = 0, thru = null; for (let k = 0; k <= n; k++) { const p = lerp(b.a, b.b, k / n); if (land.roadAt(p) < -0.35 || land.laneAt(p) < -0.45) road++; if (b.p >= 0 && k && k < n) { const o = D.plotAt(p); if (o && o.i !== b.p) { const d = Math.min(...o.q.map((a, i) => { const c = o.q[(i + 1) % 4], u = sub(c, a), l = len(u); return Math.abs((p[0] - a[0]) * u[1] - (p[1] - a[1]) * u[0]) / l; })); if (d > 0.75) thru = o; } } }
  if (road) E('boundary on a road or pavement', b.a, `${b.kind}${b.p >= 0 ? ' of ' + addr(ps[b.p]) : ' at road edge'}`); if (thru) E('boundary through another plot', b.a, `${addr(ps[b.p])} into ${addr(thru)}`); }
for (const s of D.surf) if (s.p === -1) { const c = [(s.q[0][0] + s.q[2][0]) / 2, (s.q[0][1] + s.q[2][1]) / 2], o = D.plotAt(c); if (o) E('path across a property', c, addr(o)); else if (land.roadAt(c) < -0.4) E('path on a road', c, s.m); }
for (const o of OPEN) if (parks && !parks.reached.has(o.n)) E('no way in', [o.pts[0][0], o.pts[0][1]], o.n);
// A gate somebody's fence runs across is no gate: the fence stays, the gate goes.
{ const o = (p, q, r) => (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0]), X = (a, b, c, d) => o(a, b, c) * o(a, b, d) < 0 && o(c, d, a) * o(c, d, b) < 0; D.gates = D.gates.filter((g) => { const t = g.yaw * Math.PI / 180, f = [Math.sin(t) * 0.9, Math.cos(t) * 0.9], a = [g.at[0] - f[0], g.at[1] - f[1]], b = [g.at[0] + f[0], g.at[1] + f[1]]; return !D.bounds.some((w) => Math.abs((w.a[0] + w.b[0]) / 2 - g.at[0]) < 40 && Math.abs((w.a[1] + w.b[1]) / 2 - g.at[1]) < 40 && X(a, b, w.a, w.b)); }); }
for (const g of D.gates) if (land.roadAt(g.at) < -0.3) E('gate on a pavement', g.at, g.p < 0 ? 'park gate' : addr(ps[g.p]));
for (const i of D.items) if (land.roadAt(i.at) < 0) E('object on a road or pavement', i.at, i.m);
for (const c of D.cars) if (land.roadAt(c.at) < 0.4) E('drive car over the pavement', c.at, '');
for (const q of G.patches) if (q.a && !q.kind || q.kind === 'none') E('land with no purpose', q.c, `${q.a} m2`); for (const q of []) if (!q.kind || q.kind === 'none') E('land with no purpose', q.c, `${q.a} m2`);
const need = OPEN.map((o) => o.n).concat(BEHIND.map((b) => b[0])); for (const b of BEHIND) if (!G.patches.some((q) => q.name === b[0])) E('named land lost', [b[2], b[3]], b[0]);
lap('checks');
const by = {}; for (const e of errs) (by[e.kind] = by[e.kind] || []).push(e);
const rep = [`# Town plan check\n`, `${net.S.length} streets, ${net.nodes.length} junctions, ${ps.length} properties, ${seen.size} addresses, ${D.bounds.length} boundaries, ${D.gates.length} gates, ${D.items.length} garden and landscape objects, ${S.lamps.length} lamps, ${S.parked.length + D.cars.length} parked cars\n`];
for (const [k, l] of Object.entries(by)) { rep.push(`\n## ${k}: ${l.length}\n`); for (const e of l.slice(0, 40)) rep.push(`- (${e.at.map((v) => v.toFixed(1))}) ${e.msg}`); }
mkdirSync('Logs/town', { recursive: true }); writeFileSync('Logs/town/plan-check.md', rep.join('\n')); console.log(rep[1].trim()); for (const [k, l] of Object.entries(by)) console.log(` ${l.length} × ${k}: ${l.slice(0, 8).map((e) => e.at.map(Math.round) + ' ' + e.msg).join(' | ')}`);
const use = {}; for (const q of G.patches) use[q.kind] = (use[q.kind] || 0) + q.a / 1e4; console.log(' land (ha):', Object.entries(use).map(([k, v]) => `${k} ${v.toFixed(1)}`).join(', '));

// -------------------------------------------------------------------------------- the file
class W { constructor() { this.b = Buffer.alloc(1 << 22); this.n = 0; } need(k) { if (this.n + k > this.b.length) this.b = Buffer.concat([this.b, Buffer.alloc(this.b.length)]); }
  u8(v) { this.need(1); this.b.writeUInt8(v & 255, this.n); this.n += 1; } u16(v) { this.need(2); this.b.writeUInt16LE(v & 65535, this.n); this.n += 2; } i32(v) { this.need(4); this.b.writeInt32LE(v | 0, this.n); this.n += 4; } f(v) { this.need(4); if (!Number.isFinite(v)) throw new Error('bad number'); this.b.writeFloatLE(v, this.n); this.n += 4; }
  p(v) { this.f(v[0]); this.f(v[1]); } s(t) { const q = Buffer.from(t || '', 'utf8'); this.u16(q.length); this.need(q.length); q.copy(this.b, this.n); this.n += q.length; } l(a, fn) { this.i32(a.length); a.forEach(fn); } pts(a) { this.l(a, (q) => this.p(q)); } }
const w = new W(), names = [], nameId = (m) => { let i = names.indexOf(m); if (i < 0) { names.push(m); i = names.length - 1; } return i; };
const CLS = ['Main', 'Avenue', 'Residential', 'Close', 'Game', 'BackLane', 'Footpath'], NK = ['End', 'TurningHead', 'Bend', 'Tee', 'Cross'], PROFS = Object.keys(P), MODELS = Object.keys(H);
const body = new W(); { const w = body;
  w.l(net.S, (s) => { w.s(s.name); w.u8(CLS.indexOf(s.cls)); w.f(s.w); w.f(s.fw); w.u8(s.mph); w.s(s.game ? s.game.id : ''); w.pts(s.line); });
  w.l(net.nodes, (n) => { w.p(n.p); w.u8(NK.indexOf(n.kind)); });
  w.l(net.edges, (e) => { w.u16(e.street); w.u16(e.from); w.u16(e.to); w.pts(e.pts); });
  w.l(ps, (p) => { w.u16(p.street); w.u8(p.side > 0 ? 1 : 0); w.u8(PROFS.indexOf(p.prof)); w.u8(MODELS.indexOf(p.model)); w.u8(p.half === undefined ? 0 : p.half + 1); w.u16(p.no[0]); w.u8(p.no.length); w.p(p.h.p); w.f(p.h.yaw); w.f(p.set); w.i32(Math.floor(p.r0 * 2 ** 30)); w.i32([...p.row].reduce((h, c) => Math.imul(h ^ c.charCodeAt(0), 16777619), 2166136261)); for (const q of p.q) w.p(q); });
  w.l(D.surf, (s) => { w.u8(M.indexOf(s.m)); w.u8(s.top || 0); for (const q of s.q) w.p(q); });
  w.l(D.bounds, (b) => { w.u8(B.indexOf(b.kind)); w.u8(Math.round(b.h * 100)); w.p(b.a); w.p(b.b); w.i32(b.p); });
  w.l(D.gates, (g) => { w.u16(nameId(g.m)); w.p(g.at); w.f(g.yaw); w.f(g.w); w.f(g.h || 0); });
  w.l([...D.items, ...S.things], (i) => { w.u16(nameId(i.m)); w.p(i.at); w.f(i.yaw); w.f(i.s || 1); });
  w.l([...D.cars.map((c) => ({ ...c, drive: 1 })), ...S.parked], (c) => { w.p(c.at); w.f(c.yaw); w.u16(c.k); w.u8((c.drive ? 1 : 0) | (c.van ? 2 : 0)); });
  w.l(S.lamps, (l) => { w.p(l.at); w.p(l.over); w.u8(l.main ? 1 : 0); });
  w.l(S.signs, (s) => { w.s(s.name); w.p(s.at); w.f(s.yaw); });
  w.l(S.flat, (f) => { w.u16(nameId(f.m)); w.p(f.at); w.f(f.yaw); });
  w.l(S.stops, (s) => { w.u16(s.street); w.p(s.at); w.f(s.yaw); w.u8(s.shelter); });
  w.l([...D.drops, ...S.zebras.flatMap((z) => z.ends.map((e) => ({ p: e, w: 4.4 })))], (d) => { w.p(d.p); w.f(d.w); });
  w.l(S.zebras, (z) => { w.u16(z.street); w.p(z.at); w.f(z.yaw); });
  w.pts(RIVER); w.pts(CANAL); w.pts(BURN); w.pts(RAIL);
  w.l([...OPEN.map((o) => [o.n, o.k, o.pts]), ...BEHIND.filter((b) => !OPEN.some((o) => o.n === b[0])).map((b) => [b[0], b[1], [[b[2], b[3]]]])], ([n, k, pts]) => { w.s(n); w.u8(KIND.indexOf(k)); w.pts(pts); });
  // Land, run-length coded, south-west corner first.
  w.f(GX); w.f(GZ); w.i32(GW); w.i32(GH); let runs = []; for (let i = 0; i < G.under.length;) { let j = i; while (j < G.under.length && G.under[j] === G.under[i] && j - i < 65535) j++; runs.push([G.under[i], j - i]); i = j; } w.l(runs, ([k, n]) => { w.u8(k); w.u16(n); });
  const wild = G.wild || new Uint8Array(G.under.length); runs = []; for (let i = 0; i < wild.length;) { let j = i; while (j < wild.length && wild[j] === wild[i] && j - i < 65535) j++; runs.push([wild[i], j - i]); i = j; } w.l(runs, ([k, n]) => { w.u8(k); w.u16(n); });
  w.l(D.paths || [], (q) => { w.f(q.w); w.pts(q.pts); });
}
w.i32(0x48475431); w.i32(1); w.l(CLS, (v) => w.s(v)); w.l(PROFS, (v) => w.s(v)); w.l(MODELS, (v) => w.s(v)); w.l(B, (v) => w.s(v)); w.l(M, (v) => w.s(v)); w.l(KIND, (v) => w.s(v)); w.l(names, (v) => w.s(v));
// The game's streets, in the form the world hands to gameplay (the old plan's sheet: x + 1600, 1000 - z).
const sheet = (p) => [p[0] + 1600, 1000 - p[1]], placements = net.game.streets.map((g) => ({ id: g.id, origin: sheet(g.origin), u: [g.u[0], -g.u[1]], west: sheet(g.a), east: sheet(g.b), road: g.side ? -1 : net.S.findIndex((s) => s.game === g), cls: 'residential', roadWidth: g.w, c: g.c, minX: g.minX, maxX: g.maxX, lane: !!g.side && g.c === 0, mouths: [], farMouths: [], ...(g.side ? { attachedTo: g.host, cutGroundBefore: g.flip ? g.maxX + 14 : -14, cutBuildingsBefore: g.flip ? g.maxX + 0.5 : -0.5 } : {}) }));
// The opening in the main street's frontage for each side street: its road and both its pavements.
for (const g of net.game.streets) if (g.side) placements.find((p) => p.id === g.host).mouths.push({ x: g.hostX, half: g.c + (g.c === 0 ? 2.6 : 2.5) });
w.s(JSON.stringify(placements)); const file = Buffer.concat([w.b.subarray(0, w.n), body.b.subarray(0, body.n)]);
const bad = errs.length; if (!bad || process.argv.includes('--force')) { writeFileSync('Assets/HardGraft/Resources/World/town.bytes', file); console.log(`town.bytes ${(file.length / 1e6).toFixed(2)} MB`); } else console.log('not written:', bad, 'problems');
writeFileSync('Logs/town/plan.json', JSON.stringify({ zebras: S.zebras.map((z) => ({ at: z.at, yaw: z.yaw, ends: z.ends })), S: net.S.map((s) => ({ name: s.name, cls: s.cls, w: s.w, fw: s.fw, line: s.line })), ps: ps.map((p) => ({ seed: Math.floor(p.r0 * 2 ** 30), set: p.set, half: p.half === undefined ? 0 : p.half + 1, yaw: p.h.yaw, at: p.h.p, prof: p.prof, q: p.q, fp: p.h.fp, no: p.no, st: p.street, model: p.model })), D: { surf: D.surf, bounds: D.bounds, gates: D.gates, items: D.items, cars: D.cars }, st: S, errs }));
writeFileSync('Logs/town/land.bin', Buffer.from(G.under)); lap('writing'); console.log(' seconds:', laps.join(', '));
