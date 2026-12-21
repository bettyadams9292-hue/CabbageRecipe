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
