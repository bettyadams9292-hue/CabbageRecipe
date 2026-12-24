// What stands in a works yard, to suit the firm over the door. The name is dealt by the game (TownShopSigns.Firm) from the plot's
// seed; the same sum here gives the same trade, so the tyre place has tyres and the haulier has trailers. Gear is drawn by TownYard.cs.
import { sub, add, mul, len, inPoly, shrink } from './geo.mjs';
const TRADES = ['JOINERY', 'TYRES', 'FABRICATION', 'PALLETS', 'MOT', 'PLASTICS', 'SCAFFOLDING', 'COLD', 'PRINT', 'GLASS', 'HAULAGE', 'PLANT', 'METALS', 'UPHOLSTERY', 'PLUMBING'];
const SKIP = 'liiy2bmq', Y = (s) => 'made.yard.' + s;
/** Room each thing takes: along the fence, out from it. */
const SIZE = { [Y('pallets')]: [1.4, 1.2], [Y('pallets.low')]: [1.5, 1.3], [Y('load')]: [1.35, 1.15], [Y('load.boxes')]: [1.35, 1.15], [Y('drums')]: [2.6, 1.3], [Y('ibc')]: [1.35, 1.2], [Y('tyres')]: [2.2, 1.6], [Y('stillage')]: [1.35, 1.15], [Y('timber')]: [3.9, 1.25], [Y('tubes')]: [5.4, 1.3], [Y('boards')]: [4.1, 1.1], [Y('gas')]: [2.0, 1.1], [Y('cabin')]: [6.3, 3.0], [Y('trailer')]: [10.8, 2.8], [Y('pipes')]: [6.2, 1.9], [Y('glass')]: [2.2, 1.5], [Y('cones')]: [1.0, 0.7], [SKIP]: [3.9, 3.9], container: [6.4, 2.7], 'bin.trade': [1.7, 1.3], 'made.barrier': [2.2, 0.5] };
/** By trade: [thing, how many in a unit's yard, how many in a big one]. */
const KIT = {
  JOINERY: [['timber', 2, 5], ['load.boxes', 1, 2], ['pallets.low', 1, 1], [SKIP, 0.6, 1]],
  TYRES: [['tyres', 3, 6], [SKIP, 0.5, 1], ['drums', 1, 1]],
  FABRICATION: [['tubes', 1, 2], ['stillage', 2, 4], ['gas', 1, 1], [SKIP, 0.4, 1]],
  PALLETS: [['pallets', 8, 22], ['pallets.low', 2, 5]],
  MOT: [['tyres', 2, 3], ['drums', 1, 2], ['stillage', 1, 1]],
  PLASTICS: [['ibc', 3, 6], ['load', 2, 5], ['drums', 1, 2]],
  SCAFFOLDING: [['tubes', 2, 4], ['boards', 2, 4], ['stillage', 2, 4]],
  COLD: [['trailer', 0, 2], ['pallets', 2, 5], ['load', 2, 3]],
  PRINT: [['load.boxes', 2, 4], ['pallets.low', 1, 2], ['bin.trade', 1, 1]],
  GLASS: [['glass', 2, 3], ['pallets.low', 1, 2], [SKIP, 0.6, 1]],
  HAULAGE: [['trailer', 1, 3], ['container', 0, 1], ['pallets', 2, 4], ['load', 1, 3]],
  PLANT: [['cabin', 1, 1], ['container', 0, 2], ['gas', 1, 1], ['boards', 1, 1], ['made.barrier', 1, 3], ['cones', 1, 2]],
  METALS: [['stillage', 3, 7], [SKIP, 1, 2], ['pipes', 0, 1], ['drums', 1, 2]],
  UPHOLSTERY: [['load.boxes', 2, 3], ['timber', 1, 1], ['pallets.low', 1, 1]],
  PLUMBING: [['pipes', 1, 3], ['load.boxes', 1, 3], ['gas', 1, 1], ['pallets.low', 1, 1]],
};
const hash = (a, b) => { let h = (Math.imul(a >>> 0, 2654435761) ^ Math.imul((b + 0x9e3779b9) >>> 0, 2246822519)) >>> 0; h ^= h >>> 15; h = Math.imul(h, 2246822507) >>> 0; h ^= h >>> 13; h = Math.imul(h, 3266489909) >>> 0; return (h ^ (h >>> 16)) >>> 0; };
export const trade = (p) => { const h = hash(Math.floor(p.r0 * 2 ** 30), 35); return h % 9 === 0 ? 'TO LET' : TRADES[(h >>> 12) % TRADES.length]; };
const yawOf = (d) => Math.atan2(d[0], d[1]) * 180 / Math.PI;
export function yard(p, { at, W, hb, u, n, D0, D1, hx0, hx1, items }) {
  const what = trade(p), big = p.prof === 'works', seed = Math.floor(p.r0 * 2 ** 30); let c = 100; const r = () => hash(seed, c++) / 4294967296, deep = Math.min(D0, D1), RD = deep - hb;
  if (RD < 3.5) return; const taken = [], room = (a) => ![[a[0], a[1]], [a[2], a[1]], [a[2], a[3]], [a[0], a[3]]].some(([x, z]) => !inPoly(at(x, z), p.q)) && !taken.some((b) => a[0] < b[2] && a[2] > b[0] && a[1] < b[3] && a[3] > b[1]);
  // Kept clear: the way round from the front, and the back door.
  const wayLeft = hx0 > W - hx1; taken.push(wayLeft ? [0, 0, Math.max(3.4, hx0 - 0.1), hb + 3.2] : [Math.min(W - 3.4, hx1 + 0.1), 0, W, hb + 3.2], [hx0, 0, hx1, hb + 0.4], [(hx0 + hx1) / 2 - 1.3, hb, (hx0 + hx1) / 2 + 1.3, hb + 2.2]);
  const list = what === 'TO LET' ? [['pallets.low', 1, 1]] : [...KIT[what], ['cones', 0.4, 0.5], ['bin.trade', 1, 1]], out = [];
  for (const [m, a, b] of list) { const k = big ? b : a; for (let i = 0; i < k; i++) if (k - i >= 1 || r() < k - i) out.push(SIZE[m] ? m : Y(m)); }
  out.sort((a, b) => SIZE[b][0] * SIZE[b][1] - SIZE[a][0] * SIZE[a][1]);
  for (const m of out) {
    const [w, d] = SIZE[m], walls = m === Y('trailer') || m === 'container' ? ['back', 'left', 'right'] : r() < 0.5 ? ['back', 'left', 'right'] : ['left', 'right', 'back'], from = r(); let done = false;
    for (const s of walls) {
      if (done) break; const back = s === 'back', span = back ? W - w - 1 : deep - hb - w - 1.6; if (span < 0) continue;
      for (let i = 0; i < 26 && !done; i++) {
        // Like goes beside like, so tries run on along the fence from a start that depends on the thing.
        const t = ((from * 0.5 + i / 26) % 1) * span, gap = 0.55 + r() * 0.2, x0 = back ? 0.5 + t : s === 'left' ? gap : W - gap - d;
        for (let z1 = back ? deep - gap : 0; !done && (back ? z1 > deep - 3 : z1 < 1); z1 += back ? -0.7 : 1) {
          const a = back ? [x0, z1 - d, x0 + w, z1] : [x0, hb + 0.8 + t, x0 + d, hb + 0.8 + t + w]; if (!room([a[0] - 0.12, a[1] - 0.12, a[2] + 0.12, a[3] + 0.12])) continue;
          taken.push([a[0] - 0.15, a[1] - 0.15, a[2] + 0.15, a[3] + 0.15]); done = true; const face = back ? mul(n, -1) : s === 'left' ? u : mul(u, -1), id = m === 'container' ? 'container.' + Math.floor(r() * 5) : m;
          items.push({ m: id, at: at((a[0] + a[2]) / 2, (a[1] + a[3]) / 2), yaw: yawOf(face) + (m === 'container' || m === Y('trailer') ? (r() < 0.5 ? 90 : -90) : m === SKIP || w > 5 ? 0 : (r() - 0.5) * 7), s: 1, p: p.i, yard: 1 });
        }
      }
    }
  }
}
