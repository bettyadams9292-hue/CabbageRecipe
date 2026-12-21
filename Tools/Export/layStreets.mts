/**
 * Lays Hard Graft's streets onto Brack: each exported street (a rigid, straight strip of buildings, pavement and the
 * near half of a road, from the web game's LevelView) goes onto a straight run of a real Brack road in its own
 * district, the long street's districts in their order, the side streets near the streets they join. Brack's own
 * buildings and back lanes are cleared from the land a street brings with it (its frontage and the blocks behind).
 * The six other towns, east along the A-road, get the same treatment on a small cross of roads each.
 *
 * Pure geometry on the exported data: no three.js, no Unity. Coordinates are Brack's (x east, y south, metres).
 *
 * A street's own frame (the web game's): x along it, minX at its west end; z across it, buildings at -z, the kerb at
 * KERB_Z, the road towards +z. Walking towards +x the buildings are on your left. In Brack that's:
 *   P(x, z) = origin + u·x + b·(roadHalf + KERB_Z − z)      b = left of u = (u.y, −u.x) (y points south)
 * where origin is the point on the road's centre line level with x = 0.
 */

export type V = [number, number];
const add = (a: V, b: V): V => [a[0] + b[0], a[1] + b[1]];
const sub = (a: V, b: V): V => [a[0] - b[0], a[1] - b[1]];
const mul = (a: V, k: number): V => [a[0] * k, a[1] * k];
const dot = (a: V, b: V) => a[0] * b[0] + a[1] * b[1];
const len = (a: V) => Math.hypot(a[0], a[1]);
const norm = (a: V): V => mul(a, 1 / (len(a) || 1));
const dist = (a: V, b: V) => len(sub(a, b));

export const KERB_Z = 0.45;
/** How far a street's scenery carries on past each end (city/street.ts STREET_EXTENT, less a little). */
const END_PAD = 14;
/** How deep the blocks behind a street's frontage go (the exported streets reach about 44 m back). */
const BACK_DEPTH = 46;

export interface Road { id: number; name: string | null; cls: string; district: string | null; ring: boolean; culDeSac: boolean; pts: V[] }
export interface District { name: string; at: V; character: string; poly: V[] }
export interface Street { id: string; name: string; district: string | null; side: boolean; minX: number; maxX: number; left?: { street: string; x: number }; right?: { street: string; x: number } }
export interface Net { roads: Road[]; districts: District[]; riverPoly: V[]; basins: V[][]; parks: { name: string; poly: V[] }[]; buildings: { kind: string; pts: V[] }[]; roadWidth: Record<string, number>; streets: Street[] }

export interface Placement {
  id: string;
  /** Point on the host road's centre line level with the street's x = 0. */
  origin: V;
  /** Unit direction of the street's +x. */
  u: V;
  /** Host road, its class and width (where the street's kerb meets it). */
  road: number;
  cls: string;
  roadWidth: number;
  /** Land the street brings: the corners of its footprint (frontage and blocks behind, ends padded). */
  footprint: V[];
  /** Its two ends on the road's centre line (minX and maxX), for joining things up. */
  west: V;
  east: V;
}

export function inPoly(p: V, poly: V[]): boolean {
  let c = false;
  for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) {
    const [xi, yi] = poly[i], [xj, yj] = poly[j];
    if ((yi > p[1]) !== (yj > p[1]) && p[0] < ((xj - xi) * (p[1] - yi)) / (yj - yi) + xi) c = !c;
  }
  return c;
}
function segDist(p: V, a: V, b: V): number {
  const d = sub(b, a);
  const t = Math.max(0, Math.min(1, dot(sub(p, a), d) / (dot(d, d) || 1)));
  return dist(p, add(a, mul(d, t)));
}
function segsCross(a: V, b: V, c: V, d: V): boolean {
  const r = sub(b, a), s = sub(d, c);
  const den = r[0] * s[1] - r[1] * s[0];
  if (Math.abs(den) < 1e-9) return false;
  const q = sub(c, a);
  const t = (q[0] * s[1] - q[1] * s[0]) / den, u = (q[0] * r[1] - q[1] * r[0]) / den;
  return t >= 0 && t <= 1 && u >= 0 && u <= 1;
}
function polysOverlap(a: V[], b: V[]): boolean {
  if (a.some((p) => inPoly(p, b)) || b.some((p) => inPoly(p, a))) return true;
  for (let i = 0; i < a.length; i++) for (let j = 0; j < b.length; j++) if (segsCross(a[i], a[(i + 1) % a.length], b[j], b[(j + 1) % b.length])) return true;
  return false;
}
function resample(pts: V[], step: number): V[] {
  const out: V[] = [pts[0]];
  let carry = 0;
  for (let i = 0; i < pts.length - 1; i++) {
    const a = pts[i], b = pts[i + 1], l = dist(a, b);
    let t = step - carry;
    while (t < l) { out.push(add(a, mul(sub(b, a), t / l))); t += step; }
    carry = l - (t - step);
  }
  return out;
}

/** b, the left of u in Brack's y-south frame. */
export const leftOf = (u: V): V => [u[1], -u[0]];

/** A street frame point in Brack. */
export function framePoint(pl: { origin: V; u: V; roadWidth: number }, x: number, z: number): V {
  return add(add(pl.origin, mul(pl.u, x)), mul(leftOf(pl.u), pl.roadWidth / 2 + KERB_Z - z));
}

function footprintOf(origin: V, u: V, w: number, s: Street): V[] {
  const f = { origin, u, roadWidth: w };
  const x0 = s.minX - END_PAD, x1 = s.maxX + END_PAD, zFront = KERB_Z, zBack = -BACK_DEPTH;
  return [framePoint(f, x0, zFront), framePoint(f, x1, zFront), framePoint(f, x1, zBack), framePoint(f, x0, zBack)];
}

export function layStreets(net: Net, streets: Street[], fixedRoads: Road[] = []): { placements: Placement[]; misses: string[] } {
  const W = net.roadWidth;
  const roads = [...net.roads, ...fixedRoads];
  const placements: Placement[] = [];
  const misses: string[] = [];
  const mains = roads.filter((r) => r.cls === 'primary' || r.cls === 'secondary' || r.cls === 'pedestrian' || r.ring);
  const inWater = (p: V) => inPoly(p, net.riverPoly) || net.basins.some((b) => inPoly(p, b));
  const byId = new Map(placements.map((p) => [p.id, p]));

  for (const s of streets) {
    const d = net.districts.find((x) => x.name === s.district);
    const L = s.maxX - s.minX;
    let best: { score: number; pl: Placement } | null = null;
    for (const r of roads) {
      if (r.ring) continue;
      const w = W[r.cls] ?? 9;
      const fine = resample(r.pts, 3);
      const n = Math.ceil(L / 3);
      for (let i = 0; i + n < fine.length; i += 2) {
        const a = fine[i], b = fine[i + n];
        const chord = sub(b, a);
        if (len(chord) < L * 0.97) continue;
        // Straight enough for a rigid street: no point of the run more than a metre off the chord.
        let bend = 0;
        for (let k = i + 1; k < i + n; k++) bend = Math.max(bend, segDist(fine[k], a, b));
        if (bend > 1.0) continue;
        const mid = mul(add(a, b), 0.5);
        if (d && !fixedRoads.includes(r) && !inPoly(mid, d.poly)) continue;
        for (const dir of [1, -1]) {
          const u = norm(dir > 0 ? chord : mul(chord, -1));
          const start = dir > 0 ? a : b;
          const origin = add(start, mul(u, -s.minX));
          const fp = footprintOf(origin, u, w, s);
          if (fp.some(inWater)) continue;
          // Not over anything else's street, nor across a main road (its own excepted).
          if (placements.some((p) => polysOverlap(fp, p.footprint))) continue;
          const inner = [framePoint({ origin, u, roadWidth: w }, s.minX - END_PAD + 2, -1), framePoint({ origin, u, roadWidth: w }, s.maxX + END_PAD - 2, -1),
            framePoint({ origin, u, roadWidth: w }, s.maxX + END_PAD - 2, -BACK_DEPTH), framePoint({ origin, u, roadWidth: w }, s.minX - END_PAD + 2, -BACK_DEPTH)];
          let crossesMain = false;
          for (const m of mains) {
            if (m === r) continue;
            for (let k = 0; k < m.pts.length - 1 && !crossesMain; k++) {
              if (inPoly(m.pts[k], inner)) crossesMain = true;
              for (let e = 0; e < 4 && !crossesMain; e++) if (segsCross(m.pts[k], m.pts[k + 1], inner[e], inner[(e + 1) % 4])) crossesMain = true;
            }
            if (crossesMain) break;
          }
          if (crossesMain) continue;
          if (net.parks.some((pk) => polysOverlap(inner, pk.poly))) continue;
          const west = add(origin, mul(u, s.minX)), east = add(origin, mul(u, s.maxX));
          // Prefer the district's middle, then a street the right size for it, then being near what it joins.
          let score = d ? dist(mid, d.at) : 0;
          if (r.cls === 'primary') score += 120;
          if (r.cls === 'service') score += 30;
          const prev = placements[placements.length - 1];
          if (!s.side && prev) score += 0.15 * dist(prev.east, west);
          if (s.side) {
            for (const [end, j] of [[west, s.left], [east, s.right]] as [V, Street['left']][]) {
              const host = j && placements.find((p) => p.id === j.street);
              if (host) score += 0.5 * dist(end, add(host.origin, mul(host.u, j!.x)));
            }
          }
          if (!best || score < best.score) best = { score, pl: { id: s.id, origin, u, road: r.id, cls: r.cls, roadWidth: w, footprint: fp, west, east } };
        }
      }
    }
    if (best) { placements.push(best.pl); byId.set(s.id, best.pl); }
    else misses.push(s.id);
  }
  return { placements, misses };
}

/** Brack buildings that stand on land a street brings with it, by index. */
export function clearedBuildings(net: Net, placements: Placement[]): number[] {
  const out: number[] = [];
  net.buildings.forEach((b, i) => { if (placements.some((p) => polysOverlap(b.pts, p.footprint))) out.push(i); });
  return out;
}

/** Back lanes and service roads cut where they run into a street's blocks (main roads never go through one). */
export function clipLocalRoads(roads: Road[], placements: Placement[]): Road[] {
  const out: Road[] = [];
  for (const r of roads) {
    if (r.cls === 'primary' || r.cls === 'secondary' || r.cls === 'pedestrian' || r.ring) { out.push(r); continue; }
    const host = placements.some((p) => p.road === r.id);
    const blocked = (q: V) => placements.some((p) => {
      // The host road's own line in front of its street is the street's road: keep it.
      if (host && p.road === r.id) return inPoly(q, shrink(p.footprint, p, 1.2));
      return inPoly(q, p.footprint);
    });
    let cur: V[] = [];
    const flush = () => { if (cur.length > 1) out.push({ ...r, pts: cur }); cur = []; };
    for (const q of resample(r.pts, 2).concat([r.pts[r.pts.length - 1]])) {
      if (blocked(q)) flush(); else cur.push(q);
    }
    flush();
  }
  return out;
}
/** The footprint pulled back from the kerb, so the host road in front of it isn't counted as inside. */
function shrink(fp: V[], p: Placement, by: number): V[] {
  const b = leftOf(p.u);
  return [add(fp[0], mul(b, by)), add(fp[1], mul(b, by)), fp[2], fp[3]];
}
