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
  { id: 'church', name: 'Church Bank', cls: 'Avenue', pts: [[740, 200], [840, 300], [960, 420], [1080, 540], [1170, 640], [1300, 760]] },
  // Down to the quay at the riverside hamlet, east end.
  { id: 'quay', name: 'Quay Road', cls: 'Avenue', pts: [[1000, -132], [1010, -260], [1000, -400], [985, -560]] },
  // The west lane from the High Street to the old church and the burn mouth (Kirkgate).
  { id: 'kirk', name: 'Kirk Lane', cls: 'Avenue', pts: [[-900, -75], [-905, -200], [-890, -330], [-880, -470], [-872, -520]] },
  // An old field road north from the High Street between the town and the burn.
  { id: 'west', name: 'West Lane', cls: 'Avenue', pts: [[-1150, -95], [-1160, 80], [-1140, 260], [-1170, 450], [-1150, 620], [-1170, 800]] },
  // The market lane: from the High Street south to the old market place by the railway.
  { id: 'market', name: 'Market Lane', cls: 'Avenue', pts: [[0, -100], [2, -200], [4, -284]] },
  // From the quay up under the railway to the High Street (Neon Mile), and the works lane along the railway east of it.
  { id: 'neon', name: 'Neon Lane', cls: 'Residential', pts: [[432, -372], [445, -320], [455, -230], [450, -140]] },
  { id: 'works', name: 'Works Lane', cls: 'Residential', pts: [[455, -262], [500, -255], [550, -246]] },
  // Old lanes over the canal (its bridges), joining the north-west to Hale and the north-east.
  { id: 'bridge', name: 'Bridge Lane', cls: 'Residential', pts: [[-120, 380], [60, 330], [180, 300], [300, 262], [430, 175], [520, 150], [600, 30]] },
  { id: 'moor', name: 'Moor Lane', cls: 'Residential', pts: [[150, 540], [300, 520], [430, 490], [560, 450], [700, 420], [840, 300]] },
  // The old colliery lane: from the riverside works north across the High Street to the pit and the hamlet of Hale.
  { id: 'pit', name: 'Pit Lane', cls: 'Avenue', pts: [[560, -520], [556, -330], [558, -140], [565, -40], [600, 30], [660, 120], [740, 200]] },
];
/** The canal (an old line, stage 0): from the north-east down past Canal Side Works, under the High Street and the railway, into the river at the docks. */
export const CANAL = [[1300, 860], [1100, 760], [850, 620], [600, 470], [350, 300], [120, 140], [-40, 20], [-90, -60], [-95, -150], [-100, -265], [-104, -300], [-95, -335], [-50, -400], [30, -455], [100, -500], [120, -540]];
/** Dock basins cut into the north bank beside the canal mouth. */
export const BASINS = [[[110, -445], [205, -447], [208, -486], [112, -488]], [[-60, -470], [20, -468], [60, -505], [-40, -515]]];
/** The game's stations (metro stops on the railway; Deep Line is underground). */
/** Metro entrances (steps down from the street) on the game streets, at the x the game gives (levels.json exits). */
export const METRO = [['High Street', 'high_street', 40], ['Tanner Road', 'subway', 8], ['Market Square', 'city', 40], ['Canal Docks', 'docks', 35], ['Riverside', 'mall', 12], ['Neon Mile', 'nightlife', 60], ['Deep Line', 'underground', 44]];
export const FOOTBRIDGES = [[[400, 420], [470, 345]]];
/** Where roads leave town (labels at the map edge). */
export const EXITS = [['To Newcastle', [-1400, -105]], ['A-road to Saltmere and the coast', [1400, -110]], ['Coast Road west', [-1400, 760]], ['Coast Road east', [1400, 780]], ['Bypass north', [1300, 900]], ['Bypass south, river tunnel', [1160, -540]], ['To the moor', [-1010, 860]]];
/** Open land drawn now (streets stop at it): parks, the burn's dene, playing fields, cemetery, allotments, fields at the edges. */
export const OPEN = [
  { name: 'Burn Dene', kind: 'park', pts: [[-975, 820], [-880, 820], [-868, 700], [-872, 560], [-895, 400], [-893, 250], [-890, 60], [-880, -76], [-905, -300], [-940, -440], [-960, -522], [-1010, -525], [-992, -420], [-975, -250], [-962, -80], [-972, 100], [-975, 250], [-955, 420], [-950, 600], [-962, 720]] },
  { name: 'Kirkgate Park', kind: 'pitch', pts: [[-875, -108], [-770, -96], [-705, -118], [-700, -232], [-760, -252], [-878, -238]] },
  { name: 'Victoria Park', kind: 'park', pts: [[-430, 205], [-335, 192], [-262, 248], [-258, 335], [-300, 385], [-410, 372], [-458, 300]] },
  { name: 'Hollins Rec', kind: 'pitch', pts: [[-800, 330], [-692, 318], [-645, 398], [-682, 490], [-792, 482]] },
  { name: 'Hale Park', kind: 'park', pts: [[540, 140], [640, 150], [700, 226], [665, 318], [565, 300], [515, 220]] },
  { name: 'Brack Cemetery', kind: 'cemetery', pts: [[-1150, 290], [-1000, 300], [-992, 420], [-1010, 520], [-1150, 530], [-1162, 420]] },
  { name: 'Leazes Allotments', kind: 'allotments', pts: [[-210, 705], [-60, 688], [-30, 770], [-200, 790]] },
  { name: 'School field', kind: 'pitch', pts: [[225, 560], [330, 540], [420, 520], [432, 600], [250, 640]] },
  { name: 'Farm fields', kind: 'fields', pts: [[-1160, -92], [-962, -82], [-972, 100], [-1150, 80]] },
  { name: 'Playing fields', kind: 'pitch', pts: [[-1400, -92], [-1160, -92], [-1180, -300], [-1400, -305]] },
  { name: 'Farm fields', kind: 'fields', pts: [[-1420, -80], [-1160, -92], [-1150, 80], [-1160, 260], [-1150, 290], [-1162, 420], [-1150, 530], [-1150, 620], [-1170, 800], [-1420, 820]] },
  { name: 'Farm fields', kind: 'fields', pts: [[-1150, 80], [-972, 100], [-975, 250], [-1000, 300], [-1150, 290], [-1160, 260]] },
  { name: 'Farm fields', kind: 'fields', pts: [[-1150, 530], [-1010, 520], [-955, 420], [-950, 600], [-962, 720], [-975, 820], [-1170, 805], [-1150, 620]] },
  { name: 'Riverside meadow', kind: 'fields', pts: [[-1420, -310], [-1180, -310], [-1180, -480], [-1100, -525], [-1420, -548]] },
  { name: 'Farm fields', kind: 'fields', pts: [[-868, 700], [-700, 722], [-480, 742], [-262, 692], [-210, 705], [-200, 790], [-250, 802], [-880, 815]] },
  { name: 'Farm fields', kind: 'fields', pts: [[-30, 770], [100, 702], [330, 762], [520, 722], [700, 692], [850, 622], [1100, 760], [1180, 790], [1170, 805], [-30, 802]] },
  { name: 'Farm fields', kind: 'fields', pts: [[1180, -330], [1420, -320], [1420, 860], [1180, 860]] },
];
// ------------------------------------------------------------------------------------------------ stage 1 and later main roads
/** The railway on embankment along the river terrace, bridging the old roads. */
export const RAIL = [[-1400, -320], [-1000, -318], [-600, -322], [-300, -330], [0, -338], [300, -345], [600, -340], [900, -330], [1200, -322], [1400, -318]];
/** 1920s arterial along the north edge, and the 1970s bypass (dual) on the east edge with the trading estate beyond. */
export const LATER_ROADS = [
  { id: 'coast', name: 'Coast Road', cls: 'Main', pts: [[-1400, 760], [-1000, 790], [-600, 805], [-250, 800], [100, 800], [500, 795], [1150, 790], [1400, 780]] },
  { id: 'bypass', name: 'Brack Bypass', cls: 'Main', dual: true, pts: [[1180, 790], [1170, 640], [1150, 450], [1150, 250], [1170, 40], [1180, -150], [1170, -350], [1160, -520]] },
  { id: 'riverside', name: 'Riverside Road', cls: 'Main', pts: [[-872, -520], [-600, -515], [-300, -512], [-150, -512]] },
  { id: 'riverside_e', name: 'Riverside Road', cls: 'Main', pts: [[432, -372], [470, -430], [560, -500], [700, -530], [985, -535], [1160, -520]] },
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
  { id: 'kirkgate', name: 'Kirkgate', era: 'Victorian', pts: [[-1180, -100], [-962, -82], [-880, -76], [-690, -58], [-560, -56], [-560, -330], [-300, -330], [-300, -512], [-660, -515], [-1100, -525], [-1180, -480], [-1180, -310]] },
  { id: 'leisure', name: 'Leisure Park', era: 'LateTwentieth', pts: [[-560, -56], [-440, -55], [-440, -95], [-300, -95], [-300, -330], [-560, -330]] },
  { id: 'hollins', name: 'Hollins', era: 'PostWar', pts: [[-880, -76], [-690, -58], [-560, -56], [-440, -55], [-440, -95], [-330, -95], [-330, -64], [-330, 120], [-450, 190], [-560, 300], [-600, 420], [-640, 560], [-760, 620], [-868, 600], [-872, 560], [-895, 400], [-893, 250], [-890, 60]] },
  { id: 'home', name: 'Home Estate', era: 'Interwar', pts: [[-330, -64], [-330, -95], [-240, -95], [-240, -68], [-236, 120], [-236, 320], [-236, 480], [-262, 692], [-480, 742], [-700, 722], [-868, 700], [-868, 600], [-760, 620], [-640, 560], [-600, 420], [-560, 300], [-450, 190], [-330, 120]] },
  { id: 'highstreet', name: 'High Street', era: 'Victorian', pts: [[-240, -95], [-90, -95], [-90, -88], [-110, -20], [-160, 50], [-236, 60], [-240, -68]] },
  { id: 'alleys', name: 'Back Alleys', era: 'Victorian', pts: [[-300, -95], [-96, -95], [-95, -170], [-300, -170]] },
  { id: 'industrial', name: 'Industrial Quarter', era: 'Victorian', pts: [[-300, -170], [-95, -170], [-100, -265], [-104, -300], [-95, -335], [-300, -330]] },
  { id: 'trading_yard', name: 'Trading Estate', era: 'LateTwentieth', pts: [[-95, -335], [-104, -300], [-100, -265], [-95, -200], [0, -200], [0, -338]] },
  { id: 'trading', name: 'Trading Estate', era: 'LateTwentieth', pts: [[850, 622], [1100, 760], [1180, 790], [1175, 450], [1000, 420], [900, 500]] },
  { id: 'market', name: 'Old Market', era: 'Historic', pts: [[0, -105], [140, -115], [140, -340], [0, -338], [0, -200]] },
  { id: 'subway', name: 'The Subway', era: 'Victorian', pts: [[60, -338], [140, -340], [140, -400], [60, -400]] },
  { id: 'city', name: 'City Centre', era: 'LateTwentieth', pts: [[-90, -88], [-40, 20], [120, 140], [250, 180], [300, 120], [300, -128], [425, -140], [425, -342], [232, -341], [215, -400], [205, -492], [100, -496], [60, -470], [30, -455], [-50, -400], [-95, -336], [0, -338], [0, -200], [-95, -200], [-95, -150]] },
  { id: 'kingsway', name: 'Kingsway', era: 'PostWar', pts: [[215, -400], [232, -341], [290, -380], [285, -450], [300, -518], [205, -506], [205, -492]] },
  { id: 'riverside', name: 'Riverside Centre', era: 'LateTwentieth', pts: [[232, -341], [345, -344], [360, -450], [380, -522], [300, -518], [285, -450], [290, -380]] },
  { id: 'multistorey', name: 'Multi-storey', era: 'LateTwentieth', pts: [[345, -344], [425, -345], [432, -372], [470, -430], [470, -522], [380, -522], [360, -450]] },
  { id: 'neon', name: 'Neon Mile', era: 'Victorian', pts: [[425, -140], [480, -142], [478, -255], [470, -345], [480, -425], [470, -430], [432, -372], [425, -345]] },
  { id: 'factory', name: 'Abandoned Factory', era: 'Victorian', pts: [[480, -142], [548, -140], [548, -255], [760, -255], [760, -340], [470, -345], [478, -255]] },
  { id: 'quayworks', name: 'Quay Works', era: 'Victorian', pts: [[470, -345], [760, -340], [1170, -335], [1160, -520], [985, -535], [700, -530], [560, -505], [470, -522], [470, -430], [480, -425]] },
  { id: 'deepline', name: 'Deep Line', era: 'PostWar', pts: [[548, -140], [700, -150], [1000, -132], [1170, -140], [1170, -335], [760, -340], [760, -255], [548, -255]] },
  { id: 'duncs', name: 'Dunc’s Territory', era: 'PostWar', pts: [[300, -128], [425, -140], [548, -140], [700, -150], [900, -142], [900, 40], [800, 120], [740, 200], [660, 120], [600, 30], [580, -45], [500, -30], [430, -40], [300, 120]] },
  { id: 'pit', name: 'The Pit', era: 'Victorian', pts: [[900, -142], [1170, -140], [1160, 250], [900, 300], [820, 300], [740, 200], [800, 120], [900, 40]] },
  { id: 'hale', name: 'Hale House', era: 'Historic', pts: [[300, 120], [250, 180], [350, 300], [600, 470], [700, 420], [820, 300], [740, 200], [660, 120], [600, 30], [580, -45], [500, -30], [430, -40]] },
  { id: 'ironbridge', name: 'Ironbridge Fields', era: 'Contemporary', pts: [[600, 470], [850, 622], [900, 500], [1000, 420], [1175, 450], [1160, 250], [900, 300], [820, 300], [700, 420]] },
  { id: 'saltmere', name: 'Saltmere Road', era: 'Edwardian', pts: [[-236, 60], [-160, 50], [-110, -20], [-90, -60], [-40, 20], [120, 140], [160, 230], [60, 330], [-120, 380], [-236, 320], [-236, 120]] },
  { id: 'crown', name: 'Crown Heights', era: 'Interwar', pts: [[-236, 320], [-120, 380], [60, 330], [160, 230], [120, 140], [250, 180], [350, 300], [600, 470], [850, 622], [700, 692], [520, 722], [330, 762], [100, 702], [-30, 770], [-60, 688], [-210, 705], [-262, 692], [-236, 480]] },
  { id: 'docks', name: 'Canal Docks', era: 'Victorian', pts: [[-300, -330], [-95, -336], [-50, -400], [30, -455], [60, -470], [100, -496], [205, -506], [300, -518], [300, -530], [-150, -525], [-300, -512]] },
];

function segX(a, b, c, d) { const r = [b[0] - a[0], b[1] - a[1]], s2 = [d[0] - c[0], d[1] - c[1]], den = r[0] * s2[1] - r[1] * s2[0]; if (Math.abs(den) < 1e-9) return null; const t = ((c[0] - a[0]) * s2[1] - (c[1] - a[1]) * s2[0]) / den, u = ((c[0] - a[0]) * r[1] - (c[1] - a[1]) * r[0]) / den; return t >= 0 && t <= 1 && u >= 0 && u <= 1 ? [a[0] + r[0] * t, a[1] + r[1] * t] : null; }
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
  let lx = W - 1300, ly = H - 170;
  items.forEach(([label, col, kind], i) => {
    const cx = lx + [0, 470, 820][Math.floor(i / 6)], cy = ly + (i % 6) * 26;
    if (kind === 'line') cv.line([cx, cy + 7], [cx + 40, cy + 7], 5, col); else { const bg = [246, 243, 236], a = 0.45, c = col.map((v, k) => Math.round(bg[k] * (1 - a) + v * a)); cv.poly([[cx, cy], [cx + 40, cy], [cx + 40, cy + 16], [cx, cy + 16]], kind === 'solid' ? col : c); }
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
  for (const o of OPEN) cv.poly(o.pts.map(P), o.kind === 'fields' ? [214, 222, 186] : o.kind === 'cemetery' ? [170, 195, 165] : o.kind === 'allotments' ? [175, 200, 120] : [150, 200, 130], 0.95);
  cv.poly(riverPoly().map(P), [150, 190, 215]);
  for (const b of BASINS) cv.poly(b.map(P), [150, 190, 215]);
  cv.polyline(CANAL.map(P), 14 * S * 1.6, [120, 170, 210]);
  cv.polyline(BURN.map(P), 6, [120, 170, 210]);
  for (const r of OLD_ROADS) cv.polyline(r.pts.map(P), (r.cls === 'Main' ? 9 : 6) * S * 1.6, [60, 50, 45]);
  for (const r of LATER_ROADS) cv.polyline(r.pts.map(P), (r.dual ? 20 : 10) * S * 1.6, [30, 30, 30]);
  cv.polyline(RAIL.map(P), 5, [110, 40, 40]);
  for (let i = 0; i < RAIL.length - 1; i++) for (let t = 0; t < 1; t += 0.1) { const a = RAIL[i], b = RAIL[i + 1]; const p = [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]; const q = P(p); cv.line([q[0], q[1] - 6], [q[0], q[1] + 6], 2, [110, 40, 40]); }
  if (false) for (const [name, x] of []) { let best = RAIL[0], bd = 1e9; for (let i = 0; i + 1 < RAIL.length; i++) { const a = RAIL[i], b = RAIL[i + 1]; if (x >= a[0] && x <= b[0]) { best = [x, a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0])]; } } const q = P(best); cv.poly([[q[0] - 9, q[1] - 9], [q[0] + 9, q[1] - 9], [q[0] + 9, q[1] + 9], [q[0] - 9, q[1] + 9]], [255, 255, 255]); cv.poly([[q[0] - 6, q[1] - 6], [q[0] + 6, q[1] - 6], [q[0] + 6, q[1] + 6], [q[0] - 6, q[1] + 6]], [200, 30, 30]); }
  const run = layRun();
  // The metro: underground (dashed), between its entrances on the game streets.
  const entries = METRO.map(([name, id, x]) => { const r = run.find((q) => q.id === id); const t = (x - r.minX) / r.L; return { name, at: [r.from[0] + (r.to[0] - r.from[0]) * t, r.from[1] + (r.to[1] - r.from[1]) * t] }; });
  for (let i = 0; i + 1 < entries.length; i++) { const a = P(entries[i].at), b = P(entries[i + 1].at); const n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) / 14); for (let k = 0; k < n; k += 2) cv.line([a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n], [a[0] + (b[0] - a[0]) * (k + 1) / n, a[1] + (b[1] - a[1]) * (k + 1) / n], 4, [30, 80, 200]); }
  for (const e of entries) { const q = P(e.at); cv.disc(q, 10, [255, 255, 255]); cv.disc(q, 7, [30, 80, 200]); }
  // Bridges where roads cross the canal; footbridges.
  for (const r of [...OLD_ROADS, ...LATER_ROADS]) for (let i = 1; i < r.pts.length; i++) for (let j = 1; j < CANAL.length; j++) { const p = segX(r.pts[i - 1], r.pts[i], CANAL[j - 1], CANAL[j]); if (p) { const q = P(p); cv.poly([[q[0] - 13, q[1] - 13], [q[0] + 13, q[1] - 13], [q[0] + 13, q[1] + 13], [q[0] - 13, q[1] + 13]], [30, 30, 30]); cv.poly([[q[0] - 9, q[1] - 9], [q[0] + 9, q[1] - 9], [q[0] + 9, q[1] + 9], [q[0] - 9, q[1] + 9]], [255, 255, 255]); } }
  for (const fb of FOOTBRIDGES) cv.line(P(fb[0]), P(fb[1]), 4, [170, 120, 70]);
  run.forEach((r) => { if (r.id) cv.line(P(r.from), P(r.to), 7, [210, 20, 20]); });
  const L = [];
  run.filter((r) => r.id).forEach((r, i) => { const m = P([(r.from[0] + r.to[0]) / 2, (r.from[1] + r.to[1]) / 2]); L.push({ s: String(i + 1), at: [m[0], m[1] - 16], col: [200, 0, 0], scale: 3 }); });
  for (const d of DISTRICTS) { let cx = 0, cz = 0; for (const p of d.pts) { cx += p[0]; cz += p[1]; } L.push({ s: d.name, at: P([cx / d.pts.length, cz / d.pts.length]), scale: 4 }); }
  for (const r of [...OLD_ROADS, ...LATER_ROADS]) { const p = r.pts[Math.floor(r.pts.length / 2)]; L.push({ s: r.name, at: P(p), scale: 3, col: [60, 40, 30] }); }
  L.push({ s: 'RIVER BRACK', at: P([-300, -590]), scale: 5, col: [40, 80, 120] }); L.push({ s: 'BRACK BURN', at: P([-930, 400]), scale: 3, col: [40, 80, 120] }); L.push({ s: 'CANAL', at: P([500, 420]), scale: 3, col: [40, 80, 120] });
  for (const o of OPEN) { let cx = 0, cz = 0; for (const p of o.pts) { cx += p[0]; cz += p[1]; } L.push({ s: o.name, at: P([cx / o.pts.length, cz / o.pts.length]), scale: 2, col: [40, 90, 40] }); }
  for (const [name, id, x] of METRO) { const r = run.find((q) => q.id === id); const t = (x - r.minX) / r.L; L.push({ s: name + ' metro', at: P([r.from[0] + (r.to[0] - r.from[0]) * t + 40, r.from[1] + (r.to[1] - r.from[1]) * t + 14]), scale: 2, col: [30, 60, 170] }); }
  for (const [name, at] of EXITS) L.push({ s: name, at: P([Math.max(-1380, Math.min(1180, at[0])), Math.max(-600, Math.min(800, at[1]))]), scale: 2, col: [80, 60, 40] });
  L.push({ s: 'FERRY', at: P([-150, -560]), scale: 2, col: [40, 80, 120] });
  labels(f, L);
  legendAndScale(f, [['Old through-road', [60, 50, 45], 'line'], ['Later main road', [30, 30, 30], 'line'], ['Railway', [110, 40, 40], 'line'], ['Game street (in order)', [210, 20, 20], 'line'], ['River, canal, burn', [150, 190, 215], 'solid'], ['Park, pitch, cemetery', [150, 200, 130], 'solid'], ['Fields at the edge', [214, 222, 186], 'solid'], ['Metro, underground', [30, 80, 200], 'line'], ['Canal bridge', [250, 250, 250], 'solid'], ['Historic', ERA_COL.Historic], ['Victorian', ERA_COL.Victorian], ['Edwardian', ERA_COL.Edwardian], ['Interwar', ERA_COL.Interwar], ['Post-war', ERA_COL.PostWar], ['Late 20th c.', ERA_COL.LateTwentieth], ['Contemporary', ERA_COL.Contemporary]], 'BRACK - STRUCTURE V4 - TOWN 2.4 X 1.3 KM');
  cv.save(process.argv[2]);
  console.log(run.filter((r) => r.id).map((r, i) => `${i + 1} ${r.id} ${r.from.map(Math.round)} -> ${r.to.map(Math.round)}`).join('\n'));
}
