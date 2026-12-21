/**
 * Exports Brack, the web game's town plan (src/map/network/brack.ts), and the streets that are laid on it, for the
 * Unity port's open world. Nothing is invented here: the roads, river, bridges, parks, districts and building
 * footprints are buildBrack()'s, and the streets (with their district, length, ends and junctions) are the game's own
 * LevelDefs, the long street's order (world/strip.ts) and its side streets (world/sideStreets.ts).
 *
 * Run from the web game's folder (it needs that folder's node_modules for tsx):
 *   cd <street-fight-uk>
 *   npx tsx <HardGraft>/Tools/Export/exportBrack.mts <street-fight-uk> <HardGraft>/Assets/HardGraft/Resources/World
 */
import { mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { cleanRoads } from './cleanBrack.mts';
import { clearedBuildings, framePoint, layStreets, meetStreets, type Net, type Placement, type Road, type Street } from './layStreets.mts';

const [srcRoot, outDir] = process.argv.slice(2);
if (!srcRoot || !outDir) {
  console.error('usage: exportBrack.mts <street-fight-uk folder> <output folder>');
  process.exit(1);
}
const mod = (p: string) => import(pathToFileURL(resolve(srcRoot, 'src', p)).href);

const { buildBrack, ROAD_WIDTH } = await mod('map/network/brack.ts');
const { LEVELS } = await mod('world/levels.ts');
const { STRIP } = await mod('world/strip.ts');
const { SIDE_STREETS } = await mod('world/sideStreets.ts');
const { DISTRICTS, KERB_Z } = await mod('city/street.ts');
const { stripNeighbours } = await mod('world/strip.ts');

const net = buildBrack();
const r1 = (v: number) => Math.round(v * 100) / 100;
const pts = (p: [number, number][]) => p.map(([x, y]) => [r1(x), r1(y)]);

/** What the layout needs to know of a street, read the way city/street.ts planStreet reads it. */
function streetOf(id: string, lv: { name: string; district?: string; theme?: string; bounds: { minX: number; maxX: number; minZ: number; maxZ: number } }, side: boolean, extra: object = {}) {
  const d = DISTRICTS[id] ?? { ground: 'street' };
  const back = lv.bounds.minZ - 0.55, front = lv.bounds.maxZ + 0.4;
  const lane = !!d.backLane;
  const kerb = d.ground === 'street' || d.ground === 'suburb' ? KERB_Z : lane ? null : front;
  const near = stripNeighbours(id) ?? { left: null, right: null };
  return {
    id, name: lv.name, district: lv.district ?? null, theme: lv.theme ?? null, side, minX: lv.bounds.minX, maxX: lv.bounds.maxX,
    back, front, kerb, lane, ground: d.ground, openLeft: !near.left, openRight: !near.right, ...extra,
  };
}
const streets = [];
for (const id of STRIP) {
  const lv = LEVELS[id];
  if (lv) streets.push(streetOf(id, lv, false));
}
for (const [id, s] of Object.entries(SIDE_STREETS) as [string, { level: { name: string; district?: string; theme?: string; bounds: { minX: number; maxX: number; minZ: number; maxZ: number } }; left: { street: string; x: number }; right: { street: string; x: number }; kind: string }][]) {
  streets.push(streetOf(id, s.level, true, { kind: s.kind, left: s.left, right: s.right }));
}

const out = {
  w: net.w, h: net.h, roadWidth: { ...ROAD_WIDTH, path: 3, lane: 3 },
  river: pts(net.river), riverPoly: pts(net.riverPoly), basins: net.basins.map(pts),
  parks: net.parks.map((p: { name: string; poly: [number, number][] }) => ({ name: p.name, poly: pts(p.poly) })),
  rail: pts(net.rail),
  roads: net.roads.map((r: { id: number; name?: string; cls: string; pts: [number, number][]; district?: string; oneWay?: boolean; culDeSac?: boolean; ring?: boolean }) =>
    ({ id: r.id, name: r.name ?? null, cls: r.cls, district: r.district ?? null, ring: !!r.ring, culDeSac: !!r.culDeSac, pts: pts(r.pts) })),
  roundabouts: net.roundabouts.map((r: { at: [number, number]; r: number; mini: boolean; name?: string }) => ({ at: [r1(r.at[0]), r1(r.at[1])], r: r.r, mini: r.mini, name: r.name ?? null })),
  bridges: net.bridges.map((b: { road: number; a: [number, number]; b: [number, number]; cls: string }) => ({ road: b.road, a: [r1(b.a[0]), r1(b.a[1])], b: [r1(b.b[0]), r1(b.b[1])], cls: b.cls })),
  buildings: net.buildings.map((b: { kind: string; pts: [number, number][] }) => ({ kind: b.kind, pts: pts(b.pts) })),
  carParks: net.carParks.map(pts),
  districts: net.districts.map((d: { name: string; at: [number, number]; character: string; poly: [number, number][] }) => ({ name: d.name, at: d.at, character: d.character, poly: pts(d.poly) })),
  streets,
};
// ---- Brack's stubs, spurs and short closes taken out (cleanBrack.mts), before anything is laid on it
{
  const before = out.roads.length;
  const c = cleanRoads(out.roads as Road[]);
  out.roads = c.roads as typeof out.roads;
  console.log(`cleaned the road plan: ${before - out.roads.length} stubs and spurs taken out, ${out.roads.length} roads left`);
}
// ---- the streets laid on the town (layStreets.mts)
const isTown = (id: string) => /^t\d+d\d+$/.test(id);
const brackStreets = streets.filter((s) => !isTown(s.id)) as Street[];
const townStreets = streets.filter((s) => isTown(s.id)) as Street[];
const netLike = out as unknown as Net;
const laid = layStreets(netLike, brackStreets);
// The other towns, east along the A-road out of Brack (Brack Road leaves the sheet at 3240, 985): each a cross of
// the A-road and a road of its own, its four streets round the crossing.
const TOWN_Y = 985, TOWN_X0 = 3700, TOWN_STEP = 620;
const towns = [...new Set(townStreets.map((s) => s.id.replace(/d\d+$/, '')))];
let nextRoad = 100000;
const townRoads: Road[] = [{ id: nextRoad++, name: 'The A-road', cls: 'primary', district: null, ring: false, culDeSac: false, pts: [[3240, TOWN_Y], [TOWN_X0 + TOWN_STEP * towns.length, TOWN_Y]] }];
const townPlacements: Placement[] = [];
const townMisses: string[] = [];
towns.forEach((t, k) => {
  const cx = TOWN_X0 + TOWN_STEP * k;
  const cross: Road = { id: nextRoad++, name: townStreets.find((s) => s.id.startsWith(t))?.district ?? t, cls: 'secondary', district: null, ring: false, culDeSac: false, pts: [[cx, TOWN_Y - 280], [cx, TOWN_Y + 280]] };
  townRoads.push(cross);
  const local: Net = { ...netLike, roads: [], districts: [{ name: '__town', at: [cx, TOWN_Y], character: 'centre', poly: [[cx - 300, TOWN_Y - 300], [cx + 300, TOWN_Y - 300], [cx + 300, TOWN_Y + 300], [cx - 300, TOWN_Y + 300]] }] };
  const mine = townStreets.filter((s) => s.id.startsWith(t + 'd')).map((s) => ({ ...s, district: '__town' }));
  const r = layStreets(local, mine, [townRoads[0], cross], townPlacements, 300000 + k * 100);
  townPlacements.push(...r.placements);
  townMisses.push(...r.misses);
});
const placements = [...laid.placements, ...townPlacements];
const streetById = new Map<string, Street>(streets.map((s) => [s.id, s as Street]));
// Brack's local roads meet the streets at junctions (gaps opened in the frontages), or stop at the blocks behind.
const keptRoads = meetStreets(out.roads as Road[], laid.placements, streetById, ROAD_WIDTH);
const cleared = clearedBuildings(out.buildings as { pts: [number, number][] }[], placements, laid.extraRoads);
// Each kept building as the builder needs it: middle, width axis, size, which way its front faces (to the nearest
// road), and its district's character (for the game's tints).
const allRoads = [...keptRoads, ...townRoads, ...laid.extraRoads];
const cell = 40, grid = new Map<string, [number, number][][]>();
for (const r of allRoads) for (let i = 0; i < r.pts.length - 1; i++) {
  const a = r.pts[i], b = r.pts[i + 1];
  for (let x = Math.floor(Math.min(a[0], b[0]) / cell); x <= Math.floor(Math.max(a[0], b[0]) / cell); x++)
    for (let y = Math.floor(Math.min(a[1], b[1]) / cell); y <= Math.floor(Math.max(a[1], b[1]) / cell); y++) {
      const k = x + ',' + y; (grid.get(k) ?? grid.set(k, []).get(k)!).push([a, b]);
    }
}
const roadDist = (q: [number, number]) => {
  let best = Infinity;
  const kx = Math.floor(q[0] / cell), ky = Math.floor(q[1] / cell);
  for (let x = kx - 2; x <= kx + 2; x++) for (let y = ky - 2; y <= ky + 2; y++) for (const [a, b] of grid.get(x + ',' + y) ?? []) {
    const dx = b[0] - a[0], dy = b[1] - a[1];
    const t = Math.max(0, Math.min(1, ((q[0] - a[0]) * dx + (q[1] - a[1]) * dy) / (dx * dx + dy * dy || 1)));
    best = Math.min(best, Math.hypot(q[0] - a[0] - t * dx, q[1] - a[1] - t * dy));
  }
  return best;
};
const charAt = (q: [number, number]) => (out.districts as { character: string; poly: [number, number][] }[]).find((d) => {
  let c = false; const poly = d.poly;
  for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const [xi, yi] = poly[i], [xj, yj] = poly[j]; if ((yi > q[1]) !== (yj > q[1]) && q[0] < ((xj - xi) * (q[1] - yi)) / (yj - yi) + xi) c = !c; }
  return c;
})?.character ?? 'semi';
const lots = (out.buildings as { kind: string; pts: [number, number][] }[]).flatMap((b, i) => {
  if (cleared.includes(i)) return [];
  const [p0, p1, p2] = b.pts;
  const w = Math.hypot(p1[0] - p0[0], p1[1] - p0[1]), d = Math.hypot(p2[0] - p1[0], p2[1] - p1[1]);
  const dir: [number, number] = [(p1[0] - p0[0]) / w, (p1[1] - p0[1]) / w], n: [number, number] = [(p2[0] - p1[0]) / d, (p2[1] - p1[1]) / d];
  const c: [number, number] = [(b.pts[0][0] + b.pts[2][0]) / 2, (b.pts[0][1] + b.pts[2][1]) / 2];
  const ahead = roadDist([c[0] + n[0] * d, c[1] + n[1] * d]), behind = roadDist([c[0] - n[0] * d, c[1] - n[1] * d]);
  const front: [number, number] = ahead <= behind ? n : [-n[0], -n[1]];
  return [{ kind: b.kind, c: [r1(c[0]), r1(c[1])], dir: [r1(dir[0] * 1000) / 1000, r1(dir[1] * 1000) / 1000], w: r1(w), d: r1(d), front: [r1(front[0] * 1000) / 1000, r1(front[1] * 1000) / 1000], character: charAt(c) }];
});
// ---- filling in the residential districts: every free stretch of frontage gets a row of houses with room for
// their gardens behind, the way the estates and terraces are built right up (Brack's own plan leaves them sparse).
{
  type P = [number, number];
  const ROWS: Record<string, { w: number; d: number; set: number; gap: number; kind: string; garden: number } | undefined> = {
    terrace: { w: 22, d: 9, set: 2.5, gap: 1, kind: 'terrace', garden: 8 },
    council: { w: 22, d: 9, set: 5, gap: 4, kind: 'flats', garden: 9 },
    semi: { w: 13, d: 9, set: 6, gap: 3, kind: 'house', garden: 11 },
    villa: { w: 16, d: 11, set: 10, gap: 8, kind: 'house', garden: 13 },
    // The rest of the town, the same way: shops at the back of the pavement in the centre, big stores behind their
    // car parks, sheds and warehouses in their yards, the derelict land's empty shells.
    centre: { w: 18, d: 9, set: 0.4, gap: 0.5, kind: 'shop', garden: 6 },
    retail: { w: 46, d: 36, set: 24, gap: 14, kind: 'box', garden: 3 },
    industrial: { w: 40, d: 26, set: 14, gap: 10, kind: 'shed', garden: 4 },
    docks: { w: 40, d: 22, set: 10, gap: 10, kind: 'shed', garden: 4 },
    derelict: { w: 28, d: 18, set: 10, gap: 14, kind: 'ruin', garden: 4 },
  };
  const inside = (q: P, poly: P[]) => {
    let c = false;
    for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const [xi, yi] = poly[i], [xj, yj] = poly[j]; if ((yi > q[1]) !== (yj > q[1]) && q[0] < ((xj - xi) * (q[1] - yi)) / (yj - yi) + xi) c = !c; }
    return c;
  };
  // What's taken: each lot with its garden behind, as a rectangle; kept in a grid.
  const taken = new Map<string, P[][]>();
  const G = 40;
  const addRect = (r: P[]) => {
    const xs = r.map((q) => q[0]), ys = r.map((q) => q[1]);
    for (let x = Math.floor(Math.min(...xs) / G); x <= Math.floor(Math.max(...xs) / G); x++)
      for (let y = Math.floor(Math.min(...ys) / G); y <= Math.floor(Math.max(...ys) / G); y++) { const k = x + ',' + y; (taken.get(k) ?? taken.set(k, []).get(k)!).push(r); }
  };
  const rectOf = (c: P, dir: P, front: P, w: number, d: number, behind: number): P[] => {
    // From the front line (c + front·d/2) back to the end of the garden.
    const f = (a: number, z: number): P => [c[0] + dir[0] * a + front[0] * z, c[1] + dir[1] * a + front[1] * z];
    return [f(-w / 2, d / 2), f(w / 2, d / 2), f(w / 2, -d / 2 - behind), f(-w / 2, -d / 2 - behind)];
  };
  for (const l of lots) addRect(rectOf(l.c as P, l.dir as P, l.front as P, l.w, l.d, l.kind === 'house' || l.kind === 'terrace' || l.kind === 'flats' ? 10 : 2));
  const segX = (a: P, b: P, c: P, d: P) => {
    const r = [b[0] - a[0], b[1] - a[1]], q = [d[0] - c[0], d[1] - c[1]];
    const den = r[0] * q[1] - r[1] * q[0];
    if (Math.abs(den) < 1e-9) return false;
    const t = ((c[0] - a[0]) * q[1] - (c[1] - a[1]) * q[0]) / den, u = ((c[0] - a[0]) * r[1] - (c[1] - a[1]) * r[0]) / den;
    return t >= 0 && t <= 1 && u >= 0 && u <= 1;
  };
  const clashes = (r: P[]) => {
    const xs = r.map((q) => q[0]), ys = r.map((q) => q[1]);
    for (let x = Math.floor(Math.min(...xs) / G); x <= Math.floor(Math.max(...xs) / G); x++)
      for (let y = Math.floor(Math.min(...ys) / G); y <= Math.floor(Math.max(...ys) / G); y++)
        for (const o of taken.get(x + ',' + y) ?? []) {
          if (r.some((q) => inside(q, o)) || o.some((q) => inside(q, r))) return true;
          for (let i = 0; i < 4; i++) for (let j = 0; j < 4; j++) if (segX(r[i], r[(i + 1) % 4], o[j], o[(j + 1) % 4])) return true;
        }
    return false;
  };
  const nearRoad = (r: P[], pad: number) => {
    // Any road within pad of the rectangle (its corners, edge midpoints and middle), or crossing it.
    const probes: P[] = [...r, ...r.map((q, i) => [(q[0] + r[(i + 1) % 4][0]) / 2, (q[1] + r[(i + 1) % 4][1]) / 2] as P), [(r[0][0] + r[2][0]) / 2, (r[0][1] + r[2][1]) / 2]];
    if (probes.some((q) => roadDist(q) < pad)) return true;
    for (const rr of allRoads) for (let k = 0; k < rr.pts.length - 1; k++) {
      const a = rr.pts[k], b = rr.pts[k + 1];
      if (Math.max(a[0], b[0]) < Math.min(...r.map((q) => q[0])) - 1 || Math.min(a[0], b[0]) > Math.max(...r.map((q) => q[0])) + 1) continue;
      if (Math.max(a[1], b[1]) < Math.min(...r.map((q) => q[1])) - 1 || Math.min(a[1], b[1]) > Math.max(...r.map((q) => q[1])) + 1) continue;
      for (let i = 0; i < 4; i++) if (segX(a as P, b as P, r[i], r[(i + 1) % 4])) return true;
    }
    return false;
  };
  const W = out.roadWidth as Record<string, number>;
  const parks = (out.parks as { poly: P[] }[]).map((pk) => pk.poly);
  const water = (q: P) => inside(q, out.riverPoly as P[]) || (out.basins as P[][]).some((b) => inside(q, b));
  const onStreet = (q: P) => placements.some((pl) => inside(q, pl.footprint as P[]));
  let added = 0;
  for (const r of allRoads) {
    if (r.cls === 'path' || r.cls === 'lane' || r.ring) continue;
    const half = (W[r.cls] ?? 9) / 2;
    const mainRoad = r.cls === 'primary' || r.cls === 'pedestrian';
    // Walk the road at 2 m; at each step try both sides.
    let walked = 0;
    const next: Record<number, number> = { 1: 0, [-1]: 0 };
    for (let k = 0; k < r.pts.length - 1; k++) {
      const a = r.pts[k] as P, b = r.pts[k + 1] as P;
      const L = Math.hypot(b[0] - a[0], b[1] - a[1]);
      if (L < 1e-3) continue;
      const dir: P = [(b[0] - a[0]) / L, (b[1] - a[1]) / L];
      for (let t = 0; t < L; t += 2) {
        const at = walked + t;
        const m: P = [a[0] + dir[0] * t, a[1] + dir[1] * t];
        for (const side of [1, -1]) {
          if (at < next[side]) continue;
          const nrm: P = [-dir[1] * side, dir[0] * side];
          const ch = charAt(m);
          const spec = ROWS[ch];
          if (!spec) continue;
          // Main roads run between frontages, not through them, except in the centre and on the retail parks.
          if (mainRoad && ch !== 'centre' && ch !== 'retail') continue;
          const c: P = [m[0] + nrm[0] * (half + 2.6 + spec.set + spec.d / 2), m[1] + nrm[1] * (half + 2.6 + spec.set + spec.d / 2)];
          const front: P = [-nrm[0], -nrm[1]];
          const lot = rectOf(c, dir, front, spec.w, spec.d, spec.garden);
          if (lot.some((q) => water(q) || onStreet(q) || parks.some((pk) => inside(q, pk))) || clashes(lot)) continue;
          // Clear of every road but this one's own carriageway and pavement (gardens included).
          const body = rectOf(c, dir, front, spec.w + 1, spec.d + spec.set * 0.9, spec.garden + 1);
          if (nearRoad(body, 0.5)) continue;
          addRect(lot);
          lots.push({ kind: spec.kind, c: [r1(c[0]), r1(c[1])], dir: [r1(dir[0] * 1000) / 1000, r1(dir[1] * 1000) / 1000], w: spec.w, d: spec.d, front: [r1(front[0] * 1000) / 1000, r1(front[1] * 1000) / 1000], character: ch });
          next[side] = at + spec.w + spec.gap;
          added++;
        }
      }
      walked += L;
    }
  }
  console.log(`filled in ${added} more rows of buildings along free frontage`);
}
// ---- what each house plot knows about its street: which road it's on (each road gets a style of house, never the
// same as a road it meets), whether it's on a corner, and how far back its garden can run.
{
  type P = [number, number];
  const roadsAll = allRoads as Road[];
  const cell = 40;
  const segs = new Map<string, { r: Road; i: number; a: P; b: P; at: number }[]>();
  for (const r of roadsAll) {
    let at = 0;
    for (let i = 0; i < r.pts.length - 1; i++) {
      const a = r.pts[i] as P, b = r.pts[i + 1] as P;
      for (let x = Math.floor(Math.min(a[0], b[0]) / cell); x <= Math.floor(Math.max(a[0], b[0]) / cell); x++)
        for (let y = Math.floor(Math.min(a[1], b[1]) / cell); y <= Math.floor(Math.max(a[1], b[1]) / cell); y++) {
          const k = x + ',' + y; (segs.get(k) ?? segs.set(k, []).get(k)!).push({ r, i, a, b, at });
        }
      at += Math.hypot(b[0] - a[0], b[1] - a[1]);
    }
  }
  const lengthOf = new Map<number, number>(roadsAll.map((r) => [r.id, r.pts.reduce((n, q, i) => (i ? n + Math.hypot(q[0] - r.pts[i - 1][0], q[1] - r.pts[i - 1][1]) : 0), 0)]));
  const nearest = (q: P, reach = 2) => {
    let best: { r: Road; d: number; s: number } | null = null;
    const kx = Math.floor(q[0] / cell), ky = Math.floor(q[1] / cell);
    for (let x = kx - reach; x <= kx + reach; x++) for (let y = ky - reach; y <= ky + reach; y++)
      for (const g of segs.get(x + ',' + y) ?? []) {
        const dx = g.b[0] - g.a[0], dy = g.b[1] - g.a[1];
        const L = Math.hypot(dx, dy) || 1;
        const t = Math.max(0, Math.min(1, ((q[0] - g.a[0]) * dx + (q[1] - g.a[1]) * dy) / (L * L)));
        const d = Math.hypot(q[0] - g.a[0] - t * dx, q[1] - g.a[1] - t * dy);
        if (!best || d < best.d) best = { r: g.r, d, s: g.at + t * L };
      }
    return best;
  };
  // Road styles: a greedy colouring of roads that meet (touch within 3 m), three styles.
  const style = new Map<number, number>();
  for (const r of roadsAll) {
    const used = new Set<number>();
    for (const end of [r.pts[0], r.pts[r.pts.length - 1]] as P[]) {
      const kx = Math.floor(end[0] / cell), ky = Math.floor(end[1] / cell);
      for (let x = kx - 1; x <= kx + 1; x++) for (let y = ky - 1; y <= ky + 1; y++)
        for (const g of segs.get(x + ',' + y) ?? []) {
          if (g.r === r) continue;
          const dx = g.b[0] - g.a[0], dy = g.b[1] - g.a[1];
          const t = Math.max(0, Math.min(1, ((end[0] - g.a[0]) * dx + (end[1] - g.a[1]) * dy) / (dx * dx + dy * dy || 1)));
          if (Math.hypot(end[0] - g.a[0] - t * dx, end[1] - g.a[1] - t * dy) < 3 && style.has(g.r.id)) used.add(style.get(g.r.id)!);
        }
    }
    let k = (r.id * 7) % 3;
    for (let n = 0; n < 3 && used.has(k); n++) k = (k + 1) % 3;
    style.set(r.id, k);
  }
  (out as { roadStyles?: Record<number, number> }).roadStyles = Object.fromEntries(style);
  const blocks = lots.map((l) => {
    const c = l.c as P, dir = l.dir as P, f = l.front as P;
    const pt = (a: number, z: number): P => [c[0] + dir[0] * a + f[0] * z, c[1] + dir[1] * a + f[1] * z];
    return [pt(-l.w / 2, l.d / 2), pt(l.w / 2, l.d / 2), pt(l.w / 2, -l.d / 2), pt(-l.w / 2, -l.d / 2)] as P[];
  });
  const bgrid = new Map<string, number[]>();
  blocks.forEach((b, i) => {
    const xs = b.map((q) => q[0]), ys = b.map((q) => q[1]);
    for (let x = Math.floor(Math.min(...xs) / cell); x <= Math.floor(Math.max(...xs) / cell); x++)
      for (let y = Math.floor(Math.min(...ys) / cell); y <= Math.floor(Math.max(...ys) / cell); y++) { const k = x + ',' + y; (bgrid.get(k) ?? bgrid.set(k, []).get(k)!).push(i); }
  });
  const inside = (q: P, poly: P[]) => {
    let c = false;
    for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const [xi, yi] = poly[i], [xj, yj] = poly[j]; if ((yi > q[1]) !== (yj > q[1]) && q[0] < ((xj - xi) * (q[1] - yi)) / (yj - yi) + xi) c = !c; }
    return c;
  };
  const W = out.roadWidth as Record<string, number>;
  lots.forEach((l, i) => {
    const c = l.c as P, f = l.front as P;
    const frontPt: P = [c[0] + f[0] * (l.d / 2 + 4), c[1] + f[1] * (l.d / 2 + 4)];
    const nr = nearest(frontPt);
    if (nr) {
      (l as { road?: number }).road = nr.r.id;
      const L = lengthOf.get(nr.r.id) ?? 0;
      (l as { corner?: boolean }).corner = nr.s < 16 || nr.s > L - 16;
    }
    if (!(l.kind === 'house' || l.kind === 'terrace' || l.kind === 'flats' || l.kind === 'shop' || l.kind === 'shed')) return;
    // March back from the plot's back wall: stop at a road (garden ends short of its pavement), another building
    // (the gardens meet halfway), a street's land, water or a park.
    let free = 40, halve = true;
    for (let z = 1; z <= 40; z += 1) {
      const q: P = [c[0] - f[0] * (l.d / 2 + z), c[1] - f[1] * (l.d / 2 + z)];
      const rd = nearest(q, 1);
      if (rd && rd.d < (W[rd.r.cls] ?? 9) / 2 + 3) { free = z - 1; halve = false; break; }
      if (inside(q, out.riverPoly as P[]) || placements.some((pl) => inside(q, pl.footprint as P[]))) { free = z - 1; halve = false; break; }
      const kx = Math.floor(q[0] / cell), ky = Math.floor(q[1] / cell);
      if ((bgrid.get(kx + ',' + ky) ?? []).some((j) => j !== i && inside(q, blocks[j]))) { free = z; break; }
    }
    (l as { garden?: number }).garden = Math.round(Math.max(3, Math.min(32, halve ? free / 2 : free)) * 10) / 10;
  });
}
Object.assign(out, {
  lots,
  roads: [...keptRoads, ...townRoads, ...laid.extraRoads],
  placements: placements.map((p) => ({ ...p, lane: !!streetById.get(p.id)?.lane })),
  clearedBuildings: cleared,
});
console.log(`laid ${placements.length} streets (${placements.filter((p) => p.attachedTo).length} side streets at their junctions), missed: ${[...laid.misses, ...townMisses].join(' ') || 'none'}; ${placements.reduce((n, p) => n + p.mouths.length + p.farMouths.length, 0)} junctions opened; cleared ${cleared.length} Brack buildings`);
// What the bridge exports for each street: the gaps to open in each side, and where a side street's ground and
// buildings start (Tools/Bridge/exporter.js exportStreets reads this).
writeFileSync(join(outDir, '..', '..', '..', '..', 'Tools', 'Bridge', 'jobs.json'), JSON.stringify(placements.map((p) => ({
  id: p.id, mouths: p.mouths, farMouths: p.farMouths, cutGroundBefore: p.cutGroundBefore ?? null, cutBuildingsBefore: p.cutBuildingsBefore ?? null,
})), null, 1));

// A plan of it, to look at.
{
  const S = 0.25, Wd = (TOWN_X0 + TOWN_STEP * towns.length + 200) * S, Hd = out.h * S;
  const path = (p: number[][], close = false) => 'M' + p.map((q) => `${(q[0] * S).toFixed(1)},${(q[1] * S).toFixed(1)}`).join('L') + (close ? 'Z' : '');
  const svg = [`<svg xmlns="http://www.w3.org/2000/svg" width="${Wd}" height="${Hd}" viewBox="0 0 ${Wd} ${Hd}"><rect width="100%" height="100%" fill="#e8e4da"/>`];
  for (const pk of out.parks) svg.push(`<path d="${path(pk.poly, true)}" fill="#b9d3a0"/>`);
  svg.push(`<path d="${path(out.riverPoly, true)}" fill="#8fb4d8"/>`);
  out.buildings.forEach((b: { pts: number[][] }, i: number) => { if (!cleared.includes(i)) svg.push(`<path d="${path(b.pts, true)}" fill="#b0a898"/>`); });
  for (const r of out.roads as Road[]) svg.push(`<path d="${path(r.pts)}" fill="none" stroke="${r.cls === 'primary' ? '#f4c060' : '#fff'}" stroke-width="${((out.roadWidth as Record<string, number>)[r.cls] ?? 9) * S}" stroke-linecap="round"/>`);
  for (const p of placements) {
    svg.push(`<path d="${path(p.footprint, true)}" fill="#c0392b" fill-opacity="0.55" stroke="#7a1d14"/>`);
    const m = [(p.west[0] + p.east[0]) / 2 * S, (p.west[1] + p.east[1]) / 2 * S];
    svg.push(`<text x="${m[0]}" y="${m[1]}" font-size="9" font-family="sans-serif" fill="#000">${p.id}</text>`);
  }
  svg.push('</svg>');
  writeFileSync(join(outDir, '..', '..', '..', '..', 'Tools', 'Export', 'brack_plan.svg'), svg.join(''));
}

mkdirSync(outDir, { recursive: true });
writeFileSync(join(outDir, "brack.json"), JSON.stringify({ ...out, buildings: undefined }));
console.log(`brack.json: ${out.roads.length} roads, ${out.buildings.length} buildings, ${out.districts.length} districts, ${streets.length} streets (${streets.filter((s) => !s.side).length} on the long street)`);
