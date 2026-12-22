// Brack master plan v2 — stage 0/1 structure: river, burn, old through-roads, railway, later main roads, district
// boundaries and the run of the game's twenty streets on the old roads. Hand-drawn (world metres, x east, z north).
import { readFileSync, writeFileSync } from 'node:fs';
import { Canvas, text } from './raster.mjs';

export const GAME = JSON.parse(readFileSync(new URL('./game_streets.json', import.meta.url)));

// ------------------------------------------------------------------------------------------------ stage 0: ground
/** River Brack along the south (north bank line drawn by hand; the river is 200 m wide). */
export const RIVER = { width: 200, bank: [[-1400, -560], [-1000, -548], [-650, -540], [-300, -538], [0, -522], [300, -526], [600, -560], [900, -565], [1200, -555], [1400, -548]] };
/** Brack Burn: a stream in a wooded dene, north to south into the river (the town's western edge of the old town). */
export const BURN = [[-930, 800], [-905, 600], [-940, 420], [-905, 250], [-935, 80], [-915, -90], [-950, -300], [-985, -540]];
/** Old through-roads (before c. 1840): the lanes everything later hangs off. */
export const OLD_ROADS = [
  // The old road along the river terrace (the town's High Street in the middle), bending gently.
  { id: 'high', name: 'High Street', cls: 'Main', pts: [[-1400, -105], [-1150, -95], [-900, -75], [-690, -58], [-500, -52], [-300, -62], [-180, -78], [0, -100], [200, -118], [420, -140], [558, -140], [700, -150], [1000, -132], [1400, -110]] },
  // The old lane from the ferry landing up through the village green and on north (Station Road through the centre).
  { id: 'station', name: 'Station Road', cls: 'Main', pts: [[-150, -512], [-160, -420], [-170, -300], [-176, -180], [-182, -80], [-195, 60], [-212, 190], [-230, 320], [-236, 480], [-240, 640], [-250, 800]] },
  // The lane from the High Street north-west past the old pit to the next village.
  { id: 'hollins', name: 'Hollins Lane', cls: 'Avenue', pts: [[-390, -55], [-450, 60], [-540, 150], [-640, 180], [-760, 330], [-850, 470], [-930, 620], [-1010, 800]] },
  // From the village green north-east to the hamlet on the hill, and on to the north road.
  { id: 'crown', name: 'Crown Lane', cls: 'Avenue', pts: [[-230, 320], [-120, 380], [20, 450], [150, 540], [250, 660], [300, 800]] },
  // The church lane from the High Street east end north-east to the old colliery hamlet.
  { id: 'church', name: 'Church Bank', cls: 'Avenue', pts: [[420, -140], [470, -20], [560, 110], [660, 230], [780, 340], [920, 450], [1060, 560], [1150, 640]] },
  // Down to the quay at the riverside hamlet, east end.
  { id: 'quay', name: 'Quay Road', cls: 'Avenue', pts: [[1000, -132], [1010, -260], [1000, -400], [985, -560]] },
  // The west lane from the High Street to the old church and the burn mouth (Kirkgate).
  { id: 'kirk', name: 'Kirk Lane', cls: 'Avenue', pts: [[-900, -75], [-905, -200], [-890, -330], [-880, -470], [-870, -545]] },
  // An old field road north from the High Street between the town and the burn.
  { id: 'west', name: 'West Lane', cls: 'Avenue', pts: [[-1150, -95], [-1160, 80], [-1140, 260], [-1170, 450], [-1150, 620], [-1170, 800]] },
  // The market lane: from the High Street south to the old market place by the railway.
  { id: 'market', name: 'Market Lane', cls: 'Avenue', pts: [[0, -100], [2, -200], [4, -284]] },
];
// ------------------------------------------------------------------------------------------------ stage 1 and later main roads
/** The railway on embankment along the river terrace, bridging the old roads. */
export const RAIL = [[-1400, -320], [-1000, -318], [-600, -322], [-300, -330], [0, -338], [300, -345], [600, -340], [900, -330], [1200, -322], [1400, -318]];
/** 1920s arterial along the north edge, and the 1970s bypass (dual) on the east edge with the trading estate beyond. */
export const LATER_ROADS = [
  { id: 'coast', name: 'Coast Road', cls: 'Main', pts: [[-1400, 760], [-1000, 790], [-600, 805], [-250, 800], [100, 800], [500, 795], [1150, 790], [1400, 780]] },
  { id: 'bypass', name: 'Brack Bypass', cls: 'Main', dual: true, pts: [[1180, 790], [1170, 640], [1150, 450], [1150, 250], [1170, 40], [1180, -150], [1170, -350], [1160, -520]] },
  { id: 'riverside', name: 'Riverside Road', cls: 'Main', pts: [[-870, -520], [-600, -515], [-300, -515], [-150, -510], [0, -500], [100, -492]] },
  { id: 'riverside_e', name: 'Riverside Road', cls: 'Main', pts: [[215, -504], [400, -515], [700, -535], [985, -535], [1160, -520]] },
];

/**
 * The game's twenty streets in order as one walk along the old roads: each street's heading (degrees, 0 = east,
 * 90 = north), drawn by hand to follow the road it sits on; 20 m junctions between them.
 */
export const RUN_START = [-634, -55];
export const RUN = [
  // On the High Street, west to east: Kirkgate, Leisure Park, Hollins, Home Estate, the High Street itself.
  ['stadium', 2], ['leisure', 0], ['residential', -3], ['estate', -4], ['high_street', -6],
  // Off the High Street's east end down the back lane behind the shops, into the works yard by the railway, along the
  // railway to the old market place, under the railway (the subway), down to the river and along the quay.
  ['alleys', -80], ['industrial', -86], ['ind_estate', -4], ['market', -2], ['subway', -88], ['city', -92], ['docks', -6],
  // Back up from the quay through the precinct and the shopping centre, the car park, and under the railway again up
  // Neon Mile to the High Street's east end; along it past the old factory; up Church Bank through the estates to
  // Hale House on its green.
  ['precinct', 84], ['mall', 8], ['car_park', 6], ['nightlife', 82], ['factory', 8], ['underground', 88], ['territory', 85], ['hq', 60],
];

/** Districts (the game's names), drawn by hand along roads, the railway, the burn and field boundaries. */
export const DISTRICTS = [
  { id: 'kirkgate', name: 'Kirkgate', era: 'Victorian', pts: [[-1400, -105], [-1150, -95], [-900, -75], [-690, -58], [-540, -52], [-400, -56], [-400, -322], [-1400, -320]] },
  { id: 'leisure', name: 'Leisure Park', era: 'LateTwentieth', pts: [[-915, -76], [-690, -58], [-540, -52], [-440, -54], [-480, 100], [-540, 160], [-700, 180], [-905, 200], [-935, 80]] },
  { id: 'hollins', name: 'Hollins', era: 'PostWar', pts: [[-1400, -105], [-915, -78], [-935, 80], [-905, 200], [-700, 180], [-540, 160], [-480, 100], [-440, -54], [-330, -64], [-330, 180], [-600, 300], [-700, 420], [-760, 560], [-760, 800], [-1400, 780]] },
  { id: 'home', name: 'Home Estate', era: 'Interwar', pts: [[-330, -64], [-240, -68], [-236, 180], [-236, 480], [-240, 800], [-760, 800], [-760, 560], [-700, 420], [-600, 300], [-330, 180]] },
  { id: 'highstreet', name: 'High Street', era: 'Victorian', pts: [[-240, -68], [-60, -88], [0, -100], [10, -20], [-195, 60], [-238, 60]] },
  { id: 'saltmere', name: 'Saltmere Road', era: 'Edwardian', pts: [[-238, 60], [-195, 60], [10, -20], [0, -100], [200, -118], [300, -128], [250, 160], [150, 300], [20, 380], [-120, 380], [-236, 320]] },
  { id: 'crown', name: 'Crown Heights', era: 'Interwar', pts: [[-236, 320], [-120, 380], [20, 380], [150, 300], [300, 380], [320, 800], [-240, 800], [-236, 480]] },
  { id: 'alleys', name: 'Back Alleys', era: 'Victorian', pts: [[-400, -56], [-60, -88], [0, -100], [60, -105], [60, -192], [-400, -192]] },
  { id: 'industrial', name: 'Industrial Quarter', era: 'Victorian', pts: [[-400, -192], [-100, -192], [-100, -326], [-400, -328]] },
  { id: 'trading', name: 'Trading Estate', era: 'LateTwentieth', pts: [[-100, -192], [-8, -192], [-8, -334], [-100, -332]] },
  { id: 'market', name: 'Old Market', era: 'Historic', pts: [[-8, -192], [60, -192], [60, -105], [140, -112], [140, -338], [-8, -334]] },
  { id: 'neon', name: 'Neon Mile', era: 'Victorian', pts: [[140, -112], [300, -128], [420, -140], [470, -142], [470, -515], [430, -515], [430, -345], [140, -338]] },
  { id: 'factory', name: 'Abandoned Factory', era: 'Victorian', pts: [[470, -142], [545, -141], [545, -345], [1170, -330], [1165, -500], [985, -535], [700, -535], [470, -515]] },
  { id: 'deepline', name: 'Deep Line', era: 'PostWar', pts: [[545, -141], [700, -150], [1000, -132], [1180, -140], [1170, -330], [545, -345]] },
  { id: 'duncs', name: 'Dunc’s Territory', era: 'PostWar', pts: [[300, -128], [420, -140], [700, -150], [1000, -132], [1180, -140], [1170, 40], [1150, 300], [900, 300], [780, 230], [640, 120], [500, 100], [420, 40], [250, 160]] },
  { id: 'hale', name: 'Hale House', era: 'Historic', pts: [[250, 160], [420, 40], [500, 100], [640, 120], [780, 230], [900, 300], [760, 420], [560, 400], [300, 380], [150, 300]] },
  { id: 'ironbridge', name: 'Ironbridge Fields', era: 'Contemporary', pts: [[300, 380], [560, 400], [760, 420], [900, 300], [1150, 300], [1150, 640], [1170, 790], [320, 800]] },
  { id: 'subway', name: 'The Subway', era: 'Victorian', pts: [[60, -338], [140, -338], [140, -400], [60, -400]] },
  { id: 'city', name: 'City Centre', era: 'LateTwentieth', pts: [[-170, -332], [60, -338], [60, -400], [140, -400], [170, -340], [170, -492], [100, -492], [0, -500], [-150, -510]] },
  { id: 'kingsway', name: 'Kingsway', era: 'PostWar', pts: [[170, -340], [240, -341], [240, -496], [170, -494]] },
  { id: 'riverside', name: 'Riverside Centre', era: 'LateTwentieth', pts: [[240, -341], [340, -343], [340, -510], [240, -500]] },
  { id: 'multistorey', name: 'Multi-storey', era: 'LateTwentieth', pts: [[340, -343], [430, -345], [430, -515], [340, -510]] },
  { id: 'pit', name: 'The Pit', era: 'Victorian', pts: [[-1400, -320], [-400, -328], [-170, -332], [-150, -510], [-300, -515], [-870, -520], [-1400, -545]] },
  { id: 'docks', name: 'Canal Docks', era: 'Victorian', pts: [[-150, -510], [0, -500], [100, -492], [215, -504], [400, -515], [470, -515], [470, -560], [-150, -545]] },
];

const dir = (deg) => [Math.cos(deg * Math.PI / 180), Math.sin(deg * Math.PI / 180)];
export function layRun() {
  const out = [];
  let at = RUN_START, prev = null;
  for (const [id, heading] of RUN) {
    const g = GAME[id], d = dir(heading);
    if (prev) { const corner = [at[0] + prev[0] * 10, at[1] + prev[1] * 10]; at = [corner[0] + d[0] * 10, corner[1] + d[1] * 10]; out.push({ junction: corner }); }
    const b = [at[0] + d[0] * g.L, at[1] + d[1] * g.L];
    out.push({ id, from: at, to: b, heading, ...g });
    at = b; prev = d;
  }
  return out;
}

// ------------------------------------------------------------------------------------------------ drawing
export const ERA_COL = { Historic: [196, 170, 120], Victorian: [205, 120, 95], Edwardian: [225, 160, 120], Interwar: [232, 205, 130], PostWar: [175, 180, 215], LateTwentieth: [200, 200, 200], Contemporary: [175, 210, 225] };
export function frame(W = 3200) {
  const X0 = -1420, X1 = 1220, Z0 = -620, Z1 = 820, S = W / (X1 - X0), H = Math.round((Z1 - Z0) * S) + 160;
  const cv = new Canvas(W, H, [246, 243, 236]);
  const P = (p) => [(p[0] - X0) * S, (Z1 - p[1]) * S];
  return { cv, P, S, W, H, X0, Z1 };
}
export function riverPoly() {
  const top = RIVER.bank, bottom = top.map(([x, z]) => [x, z - RIVER.width]).reverse();
  return [...top, ...bottom];
}
export function legendAndScale(f, items, title) {
  const { cv, S, H, W } = f;
  // Scale bar (500 m in 100 m steps) and north arrow, bottom left.
  const y = H - 70, x = 40;
  for (let i = 0; i < 5; i++) cv.poly([[x + i * 100 * S, y], [x + (i + 1) * 100 * S, y], [x + (i + 1) * 100 * S, y + 10], [x + i * 100 * S, y + 10]], i % 2 ? [255, 255, 255] : [20, 20, 20]);
  cv.line([x, y], [x + 500 * S, y], 1, [20, 20, 20]); cv.line([x, y + 10], [x + 500 * S, y + 10], 1, [20, 20, 20]);
  text(cv, '0', x - 4, y + 16, [0, 0, 0], 2); text(cv, '500 M', x + 500 * S - 20, y + 16, [0, 0, 0], 2);
  const nx = x + 500 * S + 80;
  cv.poly([[nx, y - 40], [nx - 14, y + 10], [nx, y], [nx + 14, y + 10]], [20, 20, 20]); text(cv, 'N', nx - 6, y - 62, [0, 0, 0], 3);
  text(cv, title, nx + 60, y - 30, [0, 0, 0], 3);
  // Legend, bottom right.
  let lx = W - 900, ly = H - 150;
  items.forEach(([label, col, kind], i) => {
    const cx = lx + Math.floor(i / 5) * 300, cy = ly + (i % 5) * 26;
    if (kind === 'line') cv.line([cx, cy + 7], [cx + 40, cy + 7], 5, col); else cv.poly([[cx, cy], [cx + 40, cy], [cx + 40, cy + 16], [cx, cy + 16]], col);
    text(cv, label, cx + 50, cy + 1, [0, 0, 0], 2);
  });
}
/** Labels placed without overlap: try a few offsets round each anchor, skip if none is free. */
export function labels(f, list) {
  const placed = [];
  for (const { s, at, scale = 2, col = [20, 20, 20] } of list) {
    const w = s.length * 6 * scale, h = 7 * scale;
    for (const [dx, dy] of [[0, 0], [0, -h - 4], [0, h + 4], [-w / 2, 0], [w / 2, 0], [0, -2 * h - 8], [0, 2 * h + 8]]) {
      const x = at[0] - w / 2 + dx, y = at[1] - h / 2 + dy;
      if (placed.some((r) => x < r[2] && x + w > r[0] && y < r[3] && y + h > r[1])) continue;
      placed.push([x - 3, y - 3, x + w + 3, y + h + 3]);
      f.cv.poly([[x - 3, y - 3], [x + w + 3, y - 3], [x + w + 3, y + h + 3], [x - 3, y + h + 3]], [255, 255, 255], 0.7);
      text(f.cv, s, x, y, col, scale);
      break;
    }
  }
}

if (import.meta.url === `file:///${process.argv[1].replace(/\\/g, '/')}`) {
  const f = frame(3200), { cv, P, S } = f;
  for (const d of DISTRICTS) cv.poly(d.pts.map(P), ERA_COL[d.era], 0.45);
  for (const d of DISTRICTS) cv.polyline([...d.pts, d.pts[0]].map(P), 2, [90, 80, 70], 0.8);
  cv.poly(riverPoly().map(P), [150, 190, 215]);
  cv.polyline(BURN.map(P), 6, [120, 170, 210]);
  for (const r of OLD_ROADS) cv.polyline(r.pts.map(P), (r.cls === 'Main' ? 9 : 6) * S * 1.6, [60, 50, 45]);
  for (const r of LATER_ROADS) cv.polyline(r.pts.map(P), (r.dual ? 20 : 10) * S * 1.6, [30, 30, 30]);
  cv.polyline(RAIL.map(P), 5, [110, 40, 40]);
  for (let i = 0; i < RAIL.length - 1; i++) for (let t = 0; t < 1; t += 0.1) { const a = RAIL[i], b = RAIL[i + 1]; const p = [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]; const q = P(p); cv.line([q[0], q[1] - 6], [q[0], q[1] + 6], 2, [110, 40, 40]); }
  const run = layRun();
  run.forEach((r) => { if (r.id) cv.line(P(r.from), P(r.to), 7, [210, 20, 20]); });
  const L = [];
  run.filter((r) => r.id).forEach((r, i) => { const m = P([(r.from[0] + r.to[0]) / 2, (r.from[1] + r.to[1]) / 2]); L.push({ s: String(i + 1), at: [m[0], m[1] - 14], col: [200, 0, 0] }); });
  for (const d of DISTRICTS) { let cx = 0, cz = 0; for (const p of d.pts) { cx += p[0]; cz += p[1]; } L.push({ s: d.name, at: P([cx / d.pts.length, cz / d.pts.length]), scale: 3 }); }
  for (const r of [...OLD_ROADS, ...LATER_ROADS]) { const p = r.pts[Math.floor(r.pts.length / 2)]; L.push({ s: r.name, at: P(p), scale: 2, col: [60, 40, 30] }); }
  L.push({ s: 'RIVER BRACK', at: P([0, -650]), scale: 4, col: [40, 80, 120] }); L.push({ s: 'BRACK BURN', at: P([-900, 300]), scale: 2, col: [40, 80, 120] });
  labels(f, L);
  legendAndScale(f, [['Old through-road', [60, 50, 45], 'line'], ['Later main road', [30, 30, 30], 'line'], ['Railway', [110, 40, 40], 'line'], ['Game street (in order)', [210, 20, 20], 'line'], ['River and burn', [150, 190, 215]], ['Historic', ERA_COL.Historic], ['Victorian', ERA_COL.Victorian], ['Edwardian', ERA_COL.Edwardian], ['Interwar', ERA_COL.Interwar], ['Post-war', ERA_COL.PostWar], ['Late 20th c.', ERA_COL.LateTwentieth], ['Contemporary', ERA_COL.Contemporary]], 'BRACK - STRUCTURE V2 - TOWN 2.6 X 1.4 KM');
  cv.save(process.argv[2]);
  console.log(run.filter((r) => r.id).map((r, i) => `${i + 1} ${r.id} ${r.from.map(Math.round)} -> ${r.to.map(Math.round)}`).join('\n'));
}
