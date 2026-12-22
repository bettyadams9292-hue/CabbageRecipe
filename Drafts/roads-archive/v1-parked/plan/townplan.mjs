// Brack, the town plan (Department 2). Levels 1 and 2 are drawn here by hand: the river, the railway, the main roads
// and avenues, the greens, the neighbourhoods with their profiles, and the run of the game's twenty streets. Level 3
// (local streets) is laid from each neighbourhood's pattern by streets.mjs. Output: Resources/World/town_plan.json and
// a preview PNG. World metres: x east, z north (drawn with north up).
//   node Drafts/roads/plan/townplan.mjs <out.json> <preview.png>
import { readFileSync, writeFileSync } from 'node:fs';
import { Canvas, text } from './raster.mjs';
import { layStreets } from './streets.mjs';
import { buildGraph, pathLen } from './graph.mjs';

const brack = JSON.parse(readFileSync(new URL('../../../Assets/HardGraft/Resources/World/brack.json', import.meta.url)));
const placementOf = Object.fromEntries(brack.placements.map((p) => [p.id, p]));
const streetOf = Object.fromEntries(brack.streets.map((s) => [s.id, s]));

// ------------------------------------------------------------------------------------------------ level 1: the frame
/** The Tyne-like river along the south: centre line (hand-drawn), and its width. */
const river = { width: 160, pts: [[-1500, -590], [-1100, -575], [-700, -560], [-350, -562], [0, -575], [350, -600], [700, -590], [1050, -565], [1500, -555]] };
/** The railway (Metro) on its embankment: the hard edge between the fine-grained town and the riverside (NTDC-A 4.5). */
const rail = [[-1500, -335], [-1000, -330], [-600, -335], [-200, -330], [200, -318], [600, -300], [1000, -270], [1500, -240]];

/**
 * The game's twenty streets, in the game's order, as one walk through the town: each street's heading (degrees, 0 =
 * east, 90 = north) drawn by hand; 20 m junctions between them (a corner where the heading changes).
 */
const RUN_START = [-1060, -70];
const RUN = [
  ['stadium', 0], ['leisure', 2], ['residential', 3], ['estate', -2], ['high_street', 0],
  ['alleys', -90], ['industrial', -90], ['ind_estate', 0], ['market', 0], ['subway', -90],
  ['city', -90], ['docks', 0], ['precinct', 90], ['mall', 0], ['car_park', 0],
  ['nightlife', 90], ['factory', 0], ['underground', 90], ['territory', 0], ['hq', 90],
];

/** Main roads and avenues (hand-drawn centre lines; smoothed). cls: Main | Avenue | Shopping. */
const ROADS = [
  // The long bending main road along the bottom of the town (the photo's): from the west edge to Kirkgate, and on from
  // the end of the High Street, bending north-east through the town and out to the dual carriageway.
  { name: 'Brack Road', cls: 'Main', pts: [[-1500, -95], [-1300, -80], [-1060, -70]] },
  { name: 'Brack Road', cls: 'Main', pts: [[-554, -64], [-440, -40], [-300, -10], [-100, 20], [150, 35], [450, 40], [800, 55], [1130, 70]] },
  // The dual carriageway on the east edge (A19-like), with the trading estate beyond it.
  { name: 'Brack Bypass', cls: 'Main', dual: true, pts: [[1060, -480], [1100, -250], [1130, 70], [1150, 400], [1190, 800]] },
  // The spine road up the middle, from the riverside to the north edge (the photo's).
  { name: 'Station Road', cls: 'Main', pts: [[-300, -10], [-290, 200], [-260, 420], [-250, 800]] },
  // The coast road along the north edge.
  { name: 'Coast Road', cls: 'Main', pts: [[-1500, 760], [-900, 780], [-250, 800], [400, 805], [1190, 800], [1500, 790]] },
  // The riverside road (works, quays).
  { name: 'Quayside', cls: 'Main', pts: [[-1300, -455], [-900, -462], [-600, -470], [-348, -472]] },
  { name: 'Quayside', cls: 'Main', pts: [[-232, -472], [0, -480], [350, -505], [700, -495], [1060, -480]] },
  { name: 'Station Road', cls: 'Main', pts: [[-440, -40], [-425, -150], [-396, -258]] },
  { name: 'Hale Lane', cls: 'Residential', pts: [[184, -30], [190, 37]] },
  // Avenues curving through the neighbourhoods (the photo's long avenues).
  { name: 'Hollins Avenue', cls: 'Avenue', pts: [[-1300, -80], [-1250, 150], [-1150, 380], [-1000, 560], [-900, 780]] },
  { name: 'Park Road', cls: 'Avenue', pts: [[-666, -62], [-600, 120], [-560, 320], [-520, 520], [-500, 785]] },
  { name: 'Crown Avenue', cls: 'Avenue', pts: [[-290, 200], [-50, 250], [200, 330], [450, 420], [700, 470], [1145, 500]] },
  { name: 'Ironbridge Road', cls: 'Avenue', pts: [[450, 40], [480, 250], [450, 420], [420, 600], [400, 805]] },
  { name: 'Deep Line Road', cls: 'Avenue', pts: [[260, 38], [330, -60], [520, -160], [800, -200], [1100, -250]] },
  { name: 'Kirk Lane', cls: 'Avenue', pts: [[-960, -70], [-975, -200], [-975, -330], [-970, -460]] },
  { name: 'Hollins Road', cls: 'Avenue', pts: [[-860, -68], [-870, 100], [-840, 300], [-820, 540], [-850, 785]] },
  { name: 'Home Avenue', cls: 'Avenue', pts: [[-754, -61], [-735, 120], [-700, 330], [-640, 560], [-640, 790]] },
];

/** Greens, parks, pitches, cemetery, school fields (hand-drawn). */
const OPEN = [
  { name: 'Victoria Park', kind: 'park', pts: [[-560, 330], [-420, 300], [-330, 360], [-340, 520], [-470, 560], [-560, 480]] },
  { name: 'St Mary’s Green', kind: 'green', pts: [[380, 120], [470, 110], [500, 170], [450, 210], [370, 190]] },
  { name: 'Brack Common', kind: 'park', pts: [[-1450, 250], [-1290, 200], [-1220, 360], [-1300, 520], [-1450, 520]] },
  { name: 'Kirkgate Rec', kind: 'pitch', pts: [[-1180, -150], [-1060, -150], [-1060, -270], [-1180, -270]] },
  { name: 'Brack Cemetery', kind: 'cemetery', pts: [[-880, 560], [-720, 560], [-700, 730], [-880, 730]] },
  { name: 'Leazes Allotments', kind: 'allotments', pts: [[700, 560], [880, 560], [880, 700], [700, 700]] },
  { name: 'Hale Park', kind: 'park', pts: [[560, 150], [760, 130], [800, 300], [600, 340], [540, 250]] },
  { name: 'Waggonway', kind: 'corridor', pts: [[-700, -40], [-680, -40], [-660, 760], [-700, 760]] },
  { name: 'Waggonway', kind: 'corridor', pts: [[100, 60], [125, 60], [140, 780], [115, 780]] },
  { name: 'Bypass verge', kind: 'verge', pts: [[1080, -480], [1115, -480], [1170, 800], [1135, 800]] },
];

/**
 * Neighbourhoods (level 2): name (the game's own districts), profile (Resources/World/neighbourhoods.json), the
 * polygon drawn by hand, and the pattern's own drawn lines (axis, loops, spines) for streets.mjs.
 */
const HOODS = [
  { id: 'kirkgate', name: 'Kirkgate', profile: 'terrace_tight', pts: [[-1290, -90], [-965, -78], [-965, -320], [-1290, -320]], axis: 0 },
  { id: 'leisure', name: 'Leisure Park', profile: 'retail_park', pts: [[-955, -78], [-865, -75], [-865, -320], [-955, -320]] },
  { id: 'hollins', name: 'Hollins', profile: 'postwar', pts: [[-1250, -60], [-865, -52], [-878, 100], [-850, 300], [-830, 540], [-1100, 560], [-1240, 360]], towers: [[-1010, 240], [-960, 300], [-1060, 330]] },
  { id: 'home_estate', name: 'Home Estate', profile: 'interwar', pts: [[-855, -52], [-680, -50], [-680, 60], [-600, 330], [-560, 560], [-650, 780], [-860, 780], [-822, 540], [-842, 300], [-866, 100]] },
  { id: 'high_street', name: 'High Street', profile: 'centre', pts: [[-672, -48], [-540, -48], [-440, -28], [-450, 60], [-672, 55]] },
  { id: 'back_alleys', name: 'Back Alleys', profile: 'terrace_tight', pts: [[-670, -80], [-430, -60], [-430, -150], [-670, -150]], axis: 0 },
  { id: 'industrial', name: 'Industrial Quarter', profile: 'industry', pts: [[-670, -158], [-490, -158], [-490, -258], [-670, -258]] },
  { id: 'trading', name: 'Trading Estate', profile: 'industry', pts: [[-670, -262], [-450, -262], [-450, -322], [-670, -322]] },
  { id: 'old_market', name: 'Old Market', profile: 'centre', pts: [[-480, -158], [-330, -150], [-330, -322], [-445, -322], [-445, -258], [-480, -258]] },
  { id: 'saltmere', name: 'Saltmere Road', profile: 'terrace_garden', pts: [[-600, 70], [-300, 80], [-300, 200], [-420, 290], [-570, 300]], axis: 0 },
  { id: 'city', name: 'City Centre', profile: 'centre', pts: [[-430, -20], [-300, 0], [-100, 25], [150, 32], [150, -150], [-60, -150], [-200, -240], [-320, -240], [-320, -150], [-425, -150]] },
  { id: 'subway', name: 'The Subway', profile: 'terrace_tight', pts: [[-700, -340], [-358, -340], [-358, -462], [-700, -460]], axis: 0 },
  { id: 'docks', name: 'Canal Docks', profile: 'industry', pts: [[-700, -478], [-240, -478], [-240, -540], [-700, -545]] },
  { id: 'city_south', name: 'City Centre', profile: 'centre', pts: [[-340, -340], [-240, -340], [-240, -462], [-340, -462]] },
  { id: 'kingsway', name: 'Kingsway', profile: 'local_centre', pts: [[-226, -374], [-160, -374], [-160, -462], [-226, -462]] },
  { id: 'riverside', name: 'Riverside Centre', profile: 'retail_park', pts: [[-226, -340], [-120, -340], [-120, -540], [-226, -540]] },
  { id: 'multi_storey', name: 'Multi-storey', profile: 'centre', pts: [[-120, -340], [-25, -340], [-25, -540], [-120, -540]] },
  { id: 'neon_mile', name: 'Neon Mile', profile: 'centre', pts: [[-60, -250], [0, -250], [0, -338], [-60, -338]] },
  { id: 'factory', name: 'Abandoned Factory', profile: 'industry', pts: [[-15, -150], [160, -150], [160, -335], [-15, -335]] },
  { id: 'the_pit', name: 'The Pit', profile: 'terrace_tight', pts: [[-15, -350], [600, -330], [600, -490], [-15, -485]], axis: 0 },
  { id: 'deep_line', name: 'Deep Line', profile: 'postwar', pts: [[165, -152], [330, -60], [520, -150], [800, -195], [800, -325], [165, -330]] },
  { id: 'duncs', name: 'Dunc’s Territory', profile: 'postwar', pts: [[800, -190], [1085, -250], [1110, 50], [800, 55]] },
  { id: 'hale_house', name: 'Hale House', profile: 'village_green', pts: [[160, -150], [175, -40], [170, 45], [330, -60], [330, -55], [520, -145], [800, -190], [800, 55], [800, 330], [450, 420], [200, 330], [160, 60]] },
  { id: 'crown_heights', name: 'Crown Heights', profile: 'interwar', pts: [[-290, 210], [180, 320], [440, 430], [400, 790], [-240, 790], [-255, 420]] },
  { id: 'crown_heights_e', name: 'Crown Heights', profile: 'interwar', pts: [[810, 60], [1120, 80], [1135, 490], [700, 460], [810, 330]] },
  { id: 'ironbridge', name: 'Ironbridge Fields', profile: 'suburb_late', pts: [[470, 430], [700, 480], [1130, 510], [1170, 790], [420, 795]] },
  { id: 'trading_east', name: 'Trading Estate', profile: 'retail_park', pts: [[1200, -300], [1480, -280], [1480, 760], [1240, 760]] },
];

// ------------------------------------------------------------------------------------------------ geometry helpers
const add = (a, b) => [a[0] + b[0], a[1] + b[1]], sub = (a, b) => [a[0] - b[0], a[1] - b[1]], mul = (a, k) => [a[0] * k, a[1] * k];
const len = (a) => Math.hypot(a[0], a[1]), norm = (a) => mul(a, 1 / (len(a) || 1));
const dir = (deg) => [Math.cos(deg * Math.PI / 180), Math.sin(deg * Math.PI / 180)];
/** Catmull-Rom through the drawn points, a point every `step` metres. */
export function smooth(pts, step = 6) {
  if (pts.length < 3) return densify(pts, step);
  const out = [];
  for (let i = 0; i < pts.length - 1; i++) {
    const p0 = pts[Math.max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.min(pts.length - 1, i + 2)];
    const n = Math.max(2, Math.ceil(len(sub(p2, p1)) / step));
    for (let k = 0; k < n; k++) {
      const t = k / n, t2 = t * t, t3 = t2 * t;
      out.push([0, 1].map((c) => 0.5 * (2 * p1[c] + (-p0[c] + p2[c]) * t + (2 * p0[c] - 5 * p1[c] + 4 * p2[c] - p3[c]) * t2 + (-p0[c] + 3 * p1[c] - 3 * p2[c] + p3[c]) * t3)));
    }
  }
  out.push(pts[pts.length - 1]);
  return out;
}
export function densify(pts, step = 6) {
  const out = [pts[0]];
  for (let i = 1; i < pts.length; i++) { const n = Math.max(1, Math.ceil(len(sub(pts[i], pts[i - 1])) / step)); for (let k = 1; k <= n; k++) out.push(add(pts[i - 1], mul(sub(pts[i], pts[i - 1]), k / n))); }
  return out;
}

// ------------------------------------------------------------------------------------------------ the game's streets
function layRun() {
  const out = [];
  let at = RUN_START, prevDir = null;
  for (const [id, heading] of RUN) {
    const p = placementOf[id], s = streetOf[id];
    const d = dir(heading);
    if (prevDir) {
      // 20 m of junction between streets: the corner (or straight-on junction) node in the middle.
      const corner = add(at, mul(prevDir, 10));
      at = add(corner, mul(d, 10));
      out.push({ junction: corner });
    }
    const L = p.maxX - p.minX;
    const a = at, b = add(at, mul(d, L));
    out.push({ id, from: a, to: b, heading, width: p.roadWidth, c: p.c, minX: p.minX, maxX: p.maxX, ground: s.ground, lane: p.lane });
    at = b; prevDir = d;
  }
  return out;
}

// ------------------------------------------------------------------------------------------------ output
const run = layRun();
const streets = run.filter((r) => r.id);
const roads = ROADS.map((r) => ({ ...r, pts: smooth(r.pts, 8) }));
const local = layStreets(HOODS, roads, streets, OPEN, river, rail);
// ---- one road graph: main roads, local streets and the game's streets (each from corner to corner of the run)
const lines = [];
for (const r of roads) lines.push({ pts: r.pts.map((p) => [...p]), attrs: { name: r.name, cls: r.cls, dual: !!r.dual } });
for (const r of local.roads) lines.push({ pts: r.pts.map((p) => [...p]), attrs: { cls: r.cls, zone: r.zone, style: r.style ?? 0, close: !!r.close } });
const RUN_CLS = { street: 'Residential', suburb: 'Residential', lane: 'BackLane', yard: 'Service', quay: 'Service', plaza: 'Shopping' };
run.forEach((r, i) => {
  if (!r.id) return;
  const before = run[i - 1]?.junction, after = run[i + 1]?.junction;
  const pts = [before ?? r.from, r.from, r.to, after ?? r.to].filter((p, k, a) => k === 0 || len(sub(p, a[k - 1])) > 0.5);
  const cls = i < 5 ? (r.id === 'high_street' ? 'Shopping' : 'Main') : RUN_CLS[r.ground] || 'Residential';
  lines.push({ fixed: true, pts, attrs: { cls, street: r.id, width: r.width, cars: !(r.ground === 'plaza' || r.ground === 'lane' || r.ground === 'quay'), name: brack.streets.find((x) => x.id === r.id)?.name } });
});
const graph = buildGraph(lines);
const plan = {
  version: 1,
  river: { width: river.width, pts: smooth(river.pts, 20) },
  rail: smooth(rail, 20),
  run: streets.map((s) => ({ id: s.id, from: s.from, to: s.to, width: s.width, c: s.c, minX: s.minX, maxX: s.maxX, ground: s.ground })),
  nodes: graph.nodes,
  edges: graph.edges,
  open: [...OPEN, ...local.open],
  zones: HOODS.map((h) => ({ id: h.id, name: h.name, profile: h.profile, pts: h.pts })),
};
const [outJson, outPng] = process.argv.slice(2);
if (outJson) writeFileSync(outJson, JSON.stringify(plan));
if (outPng) preview(plan, outPng);

// ------------------------------------------------------------------------------------------------ preview
function preview(plan, file) {
  const S = 0.5, X0 = -1520, Z1 = 820, W = 3040 * S, H = 1640 * S;
  const cv = new Canvas(W, H, [226, 222, 208]);
  const P = (p) => [(p[0] - X0) * S, (Z1 - p[1]) * S];
  const ERA = { centre: [196, 120, 96], terrace_tight: [170, 92, 70], terrace_garden: [205, 140, 100], village_green: [150, 160, 110], interwar: [222, 190, 120], postwar: [170, 170, 200], suburb_late: [200, 200, 160], infill_modern: [180, 200, 220], local_centre: [210, 150, 150], retail_park: [190, 190, 190], industry: [150, 150, 160] };
  for (const z of plan.zones) cv.poly(z.pts.map(P), ERA[z.profile] || [200, 200, 200], 0.55);
  const KIND = { park: [120, 170, 100], green: [140, 190, 110], pitch: [110, 180, 90], cemetery: [120, 150, 110], allotments: [150, 170, 90], corridor: [110, 160, 95], verge: [130, 170, 110] };
  for (const o of plan.open) cv.poly(o.pts.map(P), KIND[o.kind] || [130, 170, 110], 0.9);
  // river (a ribbon round its line)
  const rv = plan.river.pts;
  for (let i = 0; i + 1 < rv.length; i++) cv.line(P(rv[i]), P(rv[i + 1]), plan.river.width * S, [92, 130, 160]);
  cv.polyline(plan.rail.map(P), 4, [70, 60, 60]);
  const W_ = { Main: 9, Avenue: 6, Shopping: 7, Residential: 4, Close: 3.6, BackLane: 2, Service: 5, Footpath: 1.5 };
  for (const r of plan.edges) cv.polyline(r.pts.map(P), Math.max(1.2, (W_[r.cls] || 4) * S * (r.dual ? 2 : 1)), r.cls === 'BackLane' ? [150, 140, 130] : r.cls === 'Footpath' ? [170, 150, 120] : [70, 70, 75]);
  // the game's streets in red, numbered in order
  plan.run.forEach((s, i) => { cv.line(P(s.from), P(s.to), 6, [200, 30, 30]); const m = P([(s.from[0] + s.to[0]) / 2, (s.from[1] + s.to[1]) / 2]); text(cv, String(i + 1), m[0] + 4, m[1] + 4, [255, 255, 255], 2); });
  for (const z of plan.zones) { let cx = 0, cz = 0; for (const p of z.pts) { cx += p[0]; cz += p[1]; } const c = P([cx / z.pts.length, cz / z.pts.length]); text(cv, z.name, c[0] - z.name.length * 5, c[1] - 6, [20, 20, 20], 2); }
  const deg = new Map(); for (const e of plan.edges) for (const n of [e.from, e.to]) deg.set(n, (deg.get(n) || 0) + 1);
  for (const n of plan.nodes) if (deg.get(n.id) === 1) { const e = plan.edges.find((x) => x.from === n.id || x.to === n.id); cv.disc(P(n.at), e.close ? 2.5 : 4, e.close ? [40, 120, 40] : [230, 0, 200]); }
  cv.save(file);
}
