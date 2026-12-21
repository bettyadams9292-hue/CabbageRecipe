/**
 * Lays Hard Graft's streets onto Brack as whole streets: each exported street (the game's frontage, and the far side
 * built from the same district's makings, see Tools/Bridge/exporter.js exportStreet) goes either side of a straight run
 * of a real Brack road in its own district, the road between them. Where a Brack road meets a street's frontage, a
 * gap is opened in it (a junction); the side streets turn off their main street at the junction the game gives them
 * (world/sideStreets.ts), running back between the buildings, and join the town's roads at their far end. Brack's own
 * buildings and back lanes are cleared from the land a street takes.
 *
 * Pure geometry on the exported data: no three.js, no Unity. Coordinates are Brack's (x east, y south, metres).
 *
 * A street's frame (the web game's): x along it, z across it, the street's own buildings at −z. In Brack:
 *   P(x, z) = origin + u·x + b·(c − z)          b = left of u = (u.y, −u.x) (y points south)
 * where origin is on the road's centre line level with x = 0, and c is how far the frame's z = 0 sits from the
 * centre line: half the road plus the kerb's z on a street with a road, 0 on a back lane (its two sides share it).
 * The far side is the same with u and b turned round, its x running back the other way (x' = minX + maxX − x).
 */

export type V = [number, number];
const add = (a: V, b: V): V => [a[0] + b[0], a[1] + b[1]];
const sub = (a: V, b: V): V => [a[0] - b[0], a[1] - b[1]];
const mul = (a: V, k: number): V => [a[0] * k, a[1] * k];
const dot = (a: V, b: V) => a[0] * b[0] + a[1] * b[1];
const len = (a: V) => Math.hypot(a[0], a[1]);
const norm = (a: V): V => mul(a, 1 / (len(a) || 1));
const dist = (a: V, b: V) => len(sub(a, b));

/** How deep a frontage's buildings go behind the building line (the kit's deepest are about 13 m). */
export const DEPTH = 15;
/** A side street starts this far back from its main street's building line: behind the main street's buildings. */
export const SIDE_SET_BACK = 14;
const PAVEMENT = 2.6;

export interface Road { id: number; name: string | null; cls: string; district: string | null; ring: boolean; culDeSac: boolean; pts: V[] }
export interface District { name: string; at: V; character: string; poly: V[] }
export interface Street {
  id: string; name: string; district: string | null; side: boolean;
  minX: number; maxX: number;
  /** Building line (z), front of the walkable band, the kerb's z (null on a back lane). */
  back: number; front: number; kerb: number | null; lane: boolean;
  /** Does the scenery run on past each end (no neighbour on the long street there)? */
  openLeft: boolean; openRight: boolean;
  left?: { street: string; x: number }; right?: { street: string; x: number };
}
export interface Net { roads: Road[]; districts: District[]; riverPoly: V[]; basins: V[][]; parks: { name: string; poly: V[] }[]; roadWidth: Record<string, number> }

export interface Mouth { x: number; half: number }
export interface Placement {
  id: string;
  origin: V;
  u: V;
  /** Host road (−1: none of Brack's, the street brings its own way). */
  road: number;
  cls: string;
  roadWidth: number;
  c: number;
  minX: number;
  maxX: number;
  footprint: V[];
  west: V;
  east: V;
  /** Gaps to open in each side's frontage, in that side's own x. */
  mouths: Mouth[];
  farMouths: Mouth[];
  /** A side street: ground starts here (its x), buildings here (behind its main street's). */
  cutGroundBefore?: number;
  cutBuildingsBefore?: number;
  attachedTo?: string;
  junctionX?: number;
}

export function inPoly(p: V, poly: V[]): boolean {
  let c = false;
  for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) {
    const [xi, yi] = poly[i], [xj, yj] = poly[j];
    if ((yi > p[1]) !== (yj > p[1]) && p[0] < ((xj - xi) * (p[1] - yi)) / (yj - yi) + xi) c = !c;
  }
  return c;
}
export function segDist(p: V, a: V, b: V): number {
  const d = sub(b, a);
  const t = Math.max(0, Math.min(1, dot(sub(p, a), d) / (dot(d, d) || 1)));
  return dist(p, add(a, mul(d, t)));
}
function crossAt(a: V, b: V, c: V, d: V): { t: number; u: number; at: V } | null {
  const r = sub(b, a), s = sub(d, c);
  const den = r[0] * s[1] - r[1] * s[0];
  if (Math.abs(den) < 1e-9) return null;
  const q = sub(c, a);
  const t = (q[0] * s[1] - q[1] * s[0]) / den, u = (q[0] * r[1] - q[1] * r[0]) / den;
  return t >= 0 && t <= 1 && u >= 0 && u <= 1 ? { t, u, at: add(a, mul(r, t)) } : null;
}
function polysOverlap(a: V[], b: V[]): boolean {
  if (a.some((p) => inPoly(p, b)) || b.some((p) => inPoly(p, a))) return true;
  for (let i = 0; i < a.length; i++) for (let j = 0; j < b.length; j++) if (crossAt(a[i], a[(i + 1) % a.length], b[j], b[(j + 1) % b.length])) return true;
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

export const leftOf = (u: V): V => [u[1], -u[0]];
export function framePoint(pl: { origin: V; u: V; c: number }, x: number, z: number): V {
  return add(add(pl.origin, mul(pl.u, x)), mul(leftOf(pl.u), pl.c - z));
}
/** Where a side street's frame sits from the road's centre: half the road and the kerb, or 0 on a back lane. */
export const offsetOf = (s: Street, roadWidth: number) => (s.lane || s.kerb === null ? 0 : roadWidth / 2 + s.kerb);
/** Half the width between a street's two building lines. */
export const halfWidth = (s: Street, roadWidth: number) => offsetOf(s, roadWidth) - s.back;

const pads = (s: Street) => [s.openLeft ? 14 : 1.5, s.openRight ? 14 : 1.5];
/** The land a whole street takes: both frontages and the buildings behind them, ends padded where scenery runs on. */
function footprintOf(origin: V, u: V, c: number, s: Street, from = s.minX): V[] {
  const f = { origin, u, c };
  const [pl, pr] = pads(s);
  const x0 = from - pl, x1 = s.maxX + pr;
  // Near side's back (+b) at z = back − DEPTH; far side's at the mirror across the centre line.
  const zNear = s.back - DEPTH, zFar = 2 * c - s.back + DEPTH;
  return [framePoint(f, x0, zFar), framePoint(f, x1, zFar), framePoint(f, x1, zNear), framePoint(f, x0, zNear)];
}

const isMain = (r: Road) => r.cls === 'primary' || r.cls === 'secondary' || r.cls === 'pedestrian' || r.ring;

export interface Laid { placements: Placement[]; misses: string[]; extraRoads: Road[] }

/**
 * Lay the streets. Main streets (and the towns' streets) go first, each on its own road; then each side street at one
 * of its junctions, or failing that on a road in its district like a main street.
 */
export function layStreets(net: Net, streets: Street[], fixedRoads: Road[] = [], placed: Placement[] = [], nextRoadId = 200000): Laid {
  const W = net.roadWidth;
  const roads = [...net.roads, ...fixedRoads];
  const placements: Placement[] = [];
  const misses: string[] = [];
  const extraRoads: Road[] = [];
  const mains = roads.filter(isMain);
  const inWater = (p: V) => inPoly(p, net.riverPoly) || net.basins.some((b) => inPoly(p, b));
  const all = () => [...placed, ...placements];

  /** Main roads (other than `except`) running into this land. */
  const crossesMain = (poly: V[], except: Road | null) => {
    for (const m of mains) {
      if (m === except) continue;
      for (let k = 0; k < m.pts.length - 1; k++) {
        if (inPoly(m.pts[k], poly)) return true;
        for (let e = 0; e < poly.length; e++) if (crossAt(m.pts[k], m.pts[k + 1], poly[e], poly[(e + 1) % poly.length])) return true;
      }
    }
    return false;
  };
  const landOk = (fp: V[], except: Road | null, ignore: string | null = null) =>
    !fp.some(inWater) && !all().some((p) => p.id !== ignore && polysOverlap(fp, p.footprint)) && !crossesMain(fp, except) && !net.parks.some((pk) => polysOverlap(fp, pk.poly));

  /**
   * One street on a straight run of road. A side street (or the first of the long street) goes near its district's
   * middle; each later street of the long street goes where it carries on from the one before: along the same road if
   * it runs on, otherwise from the nearest junction, so walking off one district's end brings you into the next.
   */
  const layOnRoad = (s: Street, preferNear: V | null, chainFrom: Placement | null = null) => {
    const d = net.districts.find((x) => x.name === s.district);
    const L = s.maxX - s.minX;
    let best: { score: number; pl: Placement } | null = null;
    for (const r of roads) {
      if (r.ring) continue;
      const w = W[r.cls] ?? 9;
      const c = offsetOf(s, w);
      const fine = resample(r.pts, 3);
      const n = Math.ceil(L / 3);
      for (let i = 0; i + n < fine.length; i += 2) {
        const a = fine[i], b = fine[i + n];
        const chord = sub(b, a);
        if (len(chord) < L * 0.97) continue;
        let bend = 0;
        for (let k = i + 1; k < i + n; k++) bend = Math.max(bend, segDist(fine[k], a, b));
        if (bend > 1.0) continue;
        const mid = mul(add(a, b), 0.5);
        if (!chainFrom && d && !fixedRoads.includes(r) && !inPoly(mid, d.poly)) continue;
        if (chainFrom && dist(chainFrom.east, a) > 260 && dist(chainFrom.east, b) > 260) continue;
        for (const dir of [1, -1]) {
          const u = norm(dir > 0 ? chord : mul(chord, -1));
          const start = dir > 0 ? a : b;
          const origin = add(start, mul(u, -s.minX));
          const fp = footprintOf(origin, u, c, s);
          if (!landOk(fp, r)) continue;
          const west = add(origin, mul(u, s.minX)), east = add(origin, mul(u, s.maxX));
          let score = d ? dist(mid, d.at) : 0;
          if (preferNear) score = dist(mid, preferNear);
          if (chainFrom)
          {
            // Joined to the last street's east end: that gap is what you walk; its own district only a little.
            score = 4 * dist(chainFrom.east, west) + 0.05 * (d ? dist(mid, d.at) : 0);
            if (r.id === chainFrom.road && dot(u, chainFrom.u) > 0.9) score -= 60;   // the same road, running on
          }
          if (r.cls === 'primary') score += s.kerb === null ? 400 : 60;
          if (r.cls === 'service' && !s.lane) score += 30;
          if (s.lane && r.cls !== 'service' && r.cls !== 'residential') score += 200;

          if (!best || score < best.score) best = { score, pl: { id: s.id, origin, u, road: r.id, cls: r.cls, roadWidth: w, c, minX: s.minX, maxX: s.maxX, footprint: fp, west, east, mouths: [], farMouths: [] } };
        }
      }
    }
    return best?.pl ?? null;
  };

  /** A side street turning off its main street at a junction: back between the buildings, away from the road. */
  const layAtJunction = (s: Street, host: Placement, hostStreet: Street, jx: number, atWest: boolean): Placement | null => {
    const v = leftOf(host.u); // from the main road through its own frontage
    const w = W.service;
    const c = offsetOf(s, w);
    // Its x runs away from the main street if it joins at its west end, towards it if at its east end.
    const u = atWest ? v : mul(v, -1);
    const line = framePoint(host, jx, hostStreet.back); // the main street's building line at the junction
    const startX = atWest ? s.minX - SIDE_SET_BACK : s.maxX + SIDE_SET_BACK;
    // Choose origin so the side street's centre line passes through the junction and x = startX is on the building line.
    const origin = sub(line, add(mul(u, startX), mul(leftOf(u), c)));
    const pl: Placement = { id: s.id, origin, u, road: -1, cls: s.lane ? 'lane' : 'service', roadWidth: w, c, minX: s.minX, maxX: s.maxX, footprint: [], west: add(origin, mul(u, s.minX)), east: add(origin, mul(u, s.maxX)), mouths: [], farMouths: [], attachedTo: host.id };
    const f = { origin, u, c };
    const [pl0, pr0] = pads(s);
    const x0 = atWest ? startX : s.minX - pl0, x1 = atWest ? s.maxX + pr0 : startX;
    const zNear = s.back - DEPTH, zFar = 2 * c - s.back + DEPTH;
    pl.footprint = [framePoint(f, x0, zFar), framePoint(f, x1, zFar), framePoint(f, x1, zNear), framePoint(f, x0, zNear)];
    // Its land, less the stretch inside the main street's own (the passage through the frontage).
    const bx = atWest ? s.minX + 2 : s.maxX - 2;
    const beyond = atWest ? [framePoint(f, bx, zFar), framePoint(f, x1, zFar), framePoint(f, x1, zNear), framePoint(f, bx, zNear)]
      : [framePoint(f, x0, zFar), framePoint(f, bx, zFar), framePoint(f, bx, zNear), framePoint(f, x0, zNear)];
    const why = beyond.some(inWater) ? 'water' : all().find((p) => p.id !== host.id && polysOverlap(beyond, p.footprint))?.id ?? (crossesMain(beyond, null) ? 'main road' : net.parks.some((pk) => polysOverlap(beyond, pk.poly)) ? 'park' : all().some((p) => p.id === host.id && polysOverlap(beyond, p.footprint)) ? 'own host' : null);
    if (why) { if (process.env.LAY_DEBUG) console.log(`  ${s.id} at ${host.id}@${jx}: ${why}`); return null; }
    if (atWest) { pl.cutGroundBefore = startX; pl.cutBuildingsBefore = s.minX - 0.5; }
    else { pl.cutGroundBefore = startX; pl.cutBuildingsBefore = s.maxX + 0.5; }
    host.mouths.push({ x: jx, half: halfWidth(s, w) + 0.4 });
    pl.junctionX = jx;
    return pl;
  };

  const byId = new Map<string, Street>(streets.map((s) => [s.id, s]));
  for (const s of streets.filter((x) => !x.side)) {
    const prev = placements.filter((p) => !p.attachedTo).slice(-1)[0] ?? null;
    // The long street in its order, each district carrying on from the last; failing that, in its own district.
    const pl = (prev ? layOnRoad(s, null, prev) : null) ?? layOnRoad(s, null);
    if (pl) placements.push(pl); else misses.push(s.id);
  }
  for (const s of streets.filter((x) => x.side)) {
    let pl: Placement | null = null;
    for (const [j, atWest] of [[s.left, true], [s.right, false]] as const) {
      const host = j && all().find((p) => p.id === j.street && !p.attachedTo);
      const hostStreet = j && (byId.get(j.street) ?? null);
      if (!host || !hostStreet || pl) continue;
      pl = layAtJunction(s, host, hostStreet, j.x, atWest);
    }
    if (!pl) {
      const near = s.left && all().find((p) => p.id === s.left!.street);
      pl = layOnRoad(s, near ? mul(add(near.west, near.east), 0.5) : null);
    }
    if (!pl) { misses.push(s.id); continue; }
    placements.push(pl);
    // Its own way: a lane is paved by its setts, a side road gets its road from the main road's centre line; both
    // carry on from their open end to the nearest road of the town.
    if (pl.road < 0) {
      const atWest = pl.cutGroundBefore! < s.minX;
      const centre = { ...pl, c: 0 };
      const endX = atWest ? s.maxX + pads(s)[1] : s.minX - pads(s)[0];
      const end = framePoint(centre, endX, 0);
      let best: V | null = null, bd = 140;
      for (const r of roads) for (let k = 0; k < r.pts.length - 1; k++) {
        const pa = r.pts[k], pb = r.pts[k + 1], dd = sub(pb, pa);
        const t = Math.max(0, Math.min(1, dot(sub(end, pa), dd) / (dot(dd, dd) || 1)));
        const q = add(pa, mul(dd, t));
        if (dist(q, end) < bd) { bd = dist(q, end); best = q; }
      }
      const host = all().find((p) => p.id === pl!.attachedTo)!;
      const way: V[] = s.lane ? [end] : [framePoint(host, pl.junctionX!, host.c), end];
      if (best) way.push(best);
      if (way.length > 1) extraRoads.push({ id: nextRoadId++, name: s.name, cls: s.lane ? 'path' : 'service', district: s.district, ring: false, culDeSac: false, pts: way });
    }
  }
  return { placements, misses, extraRoads };
}

/** Indexes of buildings that stand on land a street takes. */
export function clearedBuildings(buildings: { pts: V[] }[], placements: Placement[], ways: Road[]): number[] {
  const out: number[] = [];
  buildings.forEach((b, i) => {
    if (placements.some((p) => polysOverlap(b.pts, p.footprint))) { out.push(i); return; }
    // Nor across the new ways out of the side streets.
    for (const r of ways) for (let k = 0; k < r.pts.length - 1; k++) {
      if (b.pts.some((q) => segDist(q, r.pts[k], r.pts[k + 1]) < 6) || b.pts.some((_, e) => crossAt(b.pts[e], b.pts[(e + 1) % b.pts.length], r.pts[k], r.pts[k + 1]))) { out.push(i); return; }
    }
  });
  return out;
}

/**
 * Brack's local roads where they meet the streets: one that runs up to a street's frontage is a junction (the frontage
 * gets a gap and the road carries on to the street's own road); one that would run on through the blocks behind a
 * street is cut where it reaches them. Main roads are never laid across a street's land in the first place.
 */
export function meetStreets(roads: Road[], placements: Placement[], streets: Map<string, Street>, W: Record<string, number>): Road[] {
  const out: Road[] = [];
  for (const r of roads) {
    if (isMain(r) && !placements.some((p) => p.road === r.id)) { out.push(r); continue; }
    if (isMain(r)) { out.push(r); continue; }
    const fine = resample(r.pts, 2).concat([r.pts[r.pts.length - 1]]);
    // For each point: which street's land it is on, and in that street's frame where.
    const where = fine.map((q) => {
      for (const p of placements) {
        if (!inPoly(q, p.footprint)) continue;
        const rel = sub(q, p.origin);
        const x = dot(rel, p.u);
        const across = dot(rel, leftOf(p.u)); // + towards the near side's buildings
        return { p, x, across };
      }
      return null;
    });
    let cur: V[] = [];
    const flush = () => { if (cur.length > 1) out.push({ ...r, pts: cur }); cur = []; };
    for (let i = 0; i < fine.length; i++) {
      const w = where[i];
      if (!w) { cur.push(fine[i]); continue; }
      if (w.p.road === r.id) { cur.push(fine[i]); continue; }
      const s = streets.get(w.p.id)!;
      // Coming in from outside: does it head for the street's road, across the frontage? Then it's a junction.
      const prev = i > 0 ? where[i - 1] : null;
      if (!prev && cur.length && w.p.road >= 0 && w.x > w.p.minX + 3 && w.x < w.p.maxX - 3) {
        const side = w.across > 0 ? 'near' : 'far';
        const half = (W[r.cls] ?? 9) / 2 + PAVEMENT + 0.4;
        const clash = (side === 'near' ? w.p.mouths : w.p.farMouths).some((m) => Math.abs(m.x - (side === 'near' ? w.x : w.p.minX + w.p.maxX - w.x)) < m.half + half + 4);
        if (!clash) {
          if (side === 'near') w.p.mouths.push({ x: w.x, half });
          else w.p.farMouths.push({ x: w.p.minX + w.p.maxX - w.x, half });
          // Run it straight on to the street's road centre line and end it there.
          cur.push(add(w.p.origin, mul(w.p.u, w.x)));
          flush();
          // Skip on until it's off this street's land; if it comes out the far side it's a junction there too.
          let j = i;
          while (j < fine.length && where[j]?.p === w.p) j++;
          if (j < fine.length) {
            const back = where[j - 1]!;
            const otherSide = back.across > 0 ? 'near' : 'far';
            if (otherSide !== side) {
              if (otherSide === 'near') w.p.mouths.push({ x: back.x, half }); else w.p.farMouths.push({ x: w.p.minX + w.p.maxX - back.x, half });
              cur = [add(w.p.origin, mul(w.p.u, back.x))];
            }
          }
          i = j - 1;
          continue;
        }
      }
      void s;
      flush();
    }
    flush();
  }
  return out;
}
