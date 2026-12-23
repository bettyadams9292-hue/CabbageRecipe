// Brack's skeleton: river, canal, burn, railway, the game's 54 streets laid as walks along the old roads, through-roads,
// open land. Hand-drawn (metres, x east, z north). Other roads meet a game street only at its ends, so nothing ever
// crosses one: each game street is a road between two junctions, its own ground starting a little way in from each.
import { readFileSync } from 'node:fs';
import { add, sub, mul, dir, left, rect, ribbon, bbox } from './geo.mjs';

const G = JSON.parse(readFileSync(new URL('./game-streets.json', import.meta.url)));
/** Road centre to building line is c + 2.55; buildings and yards take about 12 m behind it. */
export const FRONT = 2.55, DEEP = 12;

/** Walks: [street, heading (0 east, 90 north), metres from the junction before it, metres to the junction after]. */
export const WALKS = [
  { id: 'main', at: [-640, -55], run: [
    ['stadium', 0, 12, 12], ['leisure', 0, 12, 12], ['residential', -3, 12, 12], ['estate', -4, 12, 12], ['high_street', -6, 12, 25],
    ['alleys', -84, 25, 12], ['industrial', -88, 12, 64], ['ind_estate', -3, 25, 22], ['market', -2, 22, 25], ['subway', -88, 25, 12], ['city', -92, 12, 25],
    ['docks', -4, 25, 25], ['precinct', 86, 25, 25], ['mall', 6, 25, 12], ['car_park', 4, 12, 25], ['nightlife', 84, 25, 25],
    ['factory', 6, 25, 25], ['underground', 88, 25, 14], ['territory', 85, 14, 12], ['hq', 62, 12, 25]] },
  // Saltmere: off Station Road to the canal, along the canal quay, and up to Bridge Lane.
  { id: 'saltmere', at: [-204, 176], run: [['t1d1', -14, 12, 12], ['t1d2', -20, 12, 25], ['t1d3', 40, 25, 25], ['t1d4', 100, 25, 14]] },
  // Ashby Moor: the old pit village west of the burn, along West Lane.
  { id: 'ashby', at: [-1152, 10], run: [['t2d1', 90, 14, 12], ['t2d2', 84, 12, 12], ['t2d3', 94, 12, 12], ['t2d4', 96, 12, 14]] },
  // Northgate: the north end of Station Road, up to the Coast Road.
  { id: 'northgate', at: [-232, 334], run: [['t3d1', 92, 14, 12], ['t3d2', 91, 12, 12], ['t3d3', 91, 12, 12], ['t3d4', 91, 12, 14]] },
  // Kingsbarrow: the old High Street's east end.
  { id: 'kingsbarrow', at: 'main:18', run: [['t4d1', -2, 28, 12], ['t4d2', 2, 12, 12], ['t4d3', 5, 12, 12], ['t4d4', 4, 12, 14]] },
  // Ironbridge: the yards and quay along the river, east.
  { id: 'ironbridge', at: [748, -538], run: [['t5d1', -3, 14, 12], ['t5d2', -1, 12, 12], ['t5d3', 1, 12, 12], ['t5d4', 2, 12, 14]] },
  // Crown Heights: along Crown Lane.
  { id: 'crown', at: [-112, 392], run: [['t6d1', 28, 14, 12], ['t6d2', 32, 12, 12], ['t6d3', 36, 12, 12], ['t6d4', 40, 12, 14]] },
];
/** Side streets: off the left of a street at its x, running away from it; `flip`: joined to it by their far end. */
const SIDES = { mill_lane: ['residential', 60], canal_towpath: ['industrial', 35.5], tanner_footpath: ['leisure', 73], terrace_walk: ['stadium', 30], gasworks_road: ['ind_estate', 48.1, 'flip'],
  chandlers_lane: ['subway', 51.5], coopers_yard: ['precinct', 47.4], neon_alley: ['mall', 42], harrow_cut: ['territory', 20, 'flip'] };

/** Lay every game street: { id, origin (road centre at the street's x = 0), u, L, minX, maxX, c, w, a, b (its ends), ja, jb (junctions) }. */
export function lay() {
  const out = [], by = {}, corners = [];
  const put = (s) => { out.push(s); by[s.id] = s; return s; };
  for (const W of WALKS) {
    let j = typeof W.at === 'string' ? corners.find((q) => q.name === W.at).p : W.at; corners.push({ p: j, name: `${W.id}:0` });
    W.run.forEach(([id, h, g0, g1], k) => {
      const g = G[id], u = dir(h), L = g.maxX - g.minX, a = add(j, mul(u, g0)), b = add(a, mul(u, L)), jb = add(b, mul(u, g1));
      put({ id, name: g.name, walk: W.id, heading: h, u, L, minX: g.minX, maxX: g.maxX, c: g.c, w: g.w, ground: g.ground, a, b, ja: j, jb, origin: add(a, mul(u, -g.minX)) });
      j = jb; corners.push({ p: j, name: `${W.id}:${k + 1}` });
    });
  }
  for (const [id, [host, x, flip]] of Object.entries(SIDES)) {
    const h = by[host], g = G[id], n = left(h.u), L = g.maxX - g.minX, start = add(add(h.origin, mul(h.u, x)), mul(n, h.c + FRONT + 14)), end = add(start, mul(n, L));
    const u = flip ? mul(n, -1) : n, a = flip ? end : start, b = flip ? start : end, mouth = add(h.origin, mul(h.u, x)), out0 = add(end, mul(n, 12));
    put({ id, name: g.name, side: true, host, hostX: x, flip: !!flip, heading: Math.atan2(u[1], u[0]) * 180 / Math.PI, u, L, minX: g.minX, maxX: g.maxX, c: g.c, w: g.w, ground: g.ground, a, b, ja: flip ? out0 : mouth, jb: flip ? mouth : out0, origin: add(a, mul(u, -g.minX)) });
  }
  // The Railway Arches: along the foot of the viaduct, just west of the terminus on Station Road.
  { const g = G.railway_arches, u = dir(0), a = ARCHES, L = g.maxX - g.minX; put({ id: 'railway_arches', name: g.name, walk: 'arches', heading: 0, u, L, minX: g.minX, maxX: g.maxX, c: g.c, w: g.w, ground: g.ground, a, b: add(a, mul(u, L)), ja: add(a, [-14, 0]), jb: add(a, [L + 14, 0]), origin: a }); }
  return { streets: out, by, corners };
}
const ARCHES = [-306, -338];
/** The land a game street's own buildings take. */
export const corridor = (s, grow = 0) => { const m = [(s.a[0] + s.b[0]) / 2, (s.a[1] + s.b[1]) / 2]; return rect(m[0], m[1], s.L + grow * 2, 2 * (s.c + FRONT + DEEP + grow), s.heading); };

// ------------------------------------------------------------------------------------------------ water, rail, open land
export const RIVER = [[-1500, -585], [-1000, -572], [-650, -566], [-300, -572], [-60, -612], [120, -645], [350, -648], [520, -625], [720, -592], [960, -590], [1420, -588], [1420, -840], [-1500, -840]];
export const CANAL = [[1420, 900], [1100, 760], [850, 620], [600, 470], [350, 296], [180, 176], [90, 84], [56, 10], [50, -70], [47, -170], [48, -260], [61, -345], [63, -400], [60, -500], [50, -600], [48, -680]];
export const BURN = [[-940, 840], [-915, 700], [-912, 600], [-950, 420], [-925, 250], [-945, 80], [-938, -90], [-955, -300], [-985, -640]];
/** On an embankment, then a viaduct, to the terminus (Brack Station) on Station Road. */
export const RAIL = [[-1500, -386], [-1000, -384], [-600, -378], [-400, -374], [-222, -374]];

if (import.meta.url === `file:///${(process.argv[1] || '').replace(/\\/g, '/')}`) {
  const { Canvas, text } = await import('./raster.mjs'); const { polysOverlap, shrink, lineDist } = await import('./geo.mjs');
  const { streets, by } = lay();
  const S = 1.05, X0 = -1300, Z1 = 860, cv = new Canvas(2760, 1600), P = (p) => [(p[0] - X0) * S, (Z1 - p[1]) * S];
  cv.poly(RIVER.map(P), [150, 190, 215]); cv.polyline(CANAL.map(P), 10, [120, 170, 210]); cv.polyline(BURN.map(P), 5, [120, 170, 210]); cv.polyline(RAIL.map(P), 9, [110, 40, 40]);
  for (const s of streets) { cv.poly(corridor(s).map(P), s.side ? [240, 190, 120] : [225, 150, 130], 0.7); cv.line(P(s.ja), P(s.jb), 7, [60, 55, 55]); cv.line(P(s.a), P(s.b), 7, [200, 20, 20]); }
  for (const s of streets) text(cv, s.id, P(s.a)[0], P(s.a)[1], [0, 0, 90], 1);
  let bad = 0;
  for (let i = 0; i < streets.length; i++) for (let j = i + 1; j < streets.length; j++) { const a = streets[i], b = streets[j]; if (a.host === b.id || b.host === a.id) continue; if (polysOverlap(shrink(corridor(a)), shrink(corridor(b)))) { bad++; console.log('overlap', a.id, b.id); } }
  for (const s of streets) { const q = corridor(s); for (const [n, l, w] of [['canal', CANAL, 7], ['rail', RAIL, 8]]) { let d = 1e9; for (let t = 0; t <= 1; t += 0.05) for (const side of [-1, 0, 1]) { const p = add(add(s.a, mul(s.u, s.L * t)), mul(left(s.u), side * (s.c + FRONT + DEEP))); d = Math.min(d, lineDist(p, l) - w); } if (d < 0 ) { bad++; console.log(n, 'under', s.id, d.toFixed(0)); } } if (q.some((p) => p[1] < -560)) console.log('river?', s.id); }
  cv.save(process.argv[2] || 'Logs/town/skeleton.png'); console.log(streets.length, 'streets,', bad, 'clashes');
}
