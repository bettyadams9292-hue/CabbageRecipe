/**
 * Tidies Brack's generated road plan (src/map/network/brack.ts) for walking round in 3D. The generator is drawn for a
 * flat map: at street level its stubs, spurs and short closes read as tarmac that goes nowhere. Here a local road
 * (residential, service) is kept only if both its ends meet the rest of the network, or it is a proper close long
 * enough to have houses down it; main roads and roundabouts are never touched. Repeated until nothing changes, since
 * taking away one stub can leave the road it hung off dangling.
 */
type V = [number, number];
export interface Road { id: number; name: string | null; cls: string; district: string | null; ring: boolean; culDeSac: boolean; pts: V[] }

const len = (r: Road) => r.pts.reduce((n, p, i) => (i ? n + Math.hypot(p[0] - r.pts[i - 1][0], p[1] - r.pts[i - 1][1]) : 0), 0);
function segDist(p: V, a: V, b: V): number {
  const dx = b[0] - a[0], dy = b[1] - a[1];
  const t = Math.max(0, Math.min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / (dx * dx + dy * dy || 1)));
  return Math.hypot(p[0] - a[0] - t * dx, p[1] - a[1] - t * dy);
}

/** Local roads only: main roads and rings always stay. */
const local = (r: Road) => !r.ring && (r.cls === 'residential' || r.cls === 'service');

export function cleanRoads(roads: Road[], { minClose = 120, minPiece = 40 } = {}): { roads: Road[]; removed: number } {
  let keep = roads.filter((r) => r.pts.length > 1);
  let removed = 0;
  for (let pass = 0; pass < 6; pass++) {
    // A grid of every road's segments, to ask "does anything else touch this point?".
    const G = 30;
    const grid = new Map<string, { r: Road; a: V; b: V }[]>();
    for (const r of keep) for (let i = 0; i < r.pts.length - 1; i++) {
      const a = r.pts[i], b = r.pts[i + 1];
      for (let x = Math.floor(Math.min(a[0], b[0]) / G); x <= Math.floor(Math.max(a[0], b[0]) / G); x++)
        for (let y = Math.floor(Math.min(a[1], b[1]) / G); y <= Math.floor(Math.max(a[1], b[1]) / G); y++) {
          const k = x + ',' + y; (grid.get(k) ?? grid.set(k, []).get(k)!).push({ r, a, b });
        }
    }
    const joined = (r: Road, p: V) => {
      const kx = Math.floor(p[0] / G), ky = Math.floor(p[1] / G);
      for (let x = kx - 1; x <= kx + 1; x++) for (let y = ky - 1; y <= ky + 1; y++)
        for (const s of grid.get(x + ',' + y) ?? []) if (s.r !== r && segDist(p, s.a, s.b) < 3) return true;
      // The map's edge counts as joined (roads run off the sheet).
      return p[0] < 6 || p[1] < 6 || p[0] > 3194 || p[1] > 1994;
    };
    const next = keep.filter((r) => {
      if (!local(r)) return true;
      const L = len(r);
      if (L < minPiece) return false;
      const a = joined(r, r.pts[0]), b = joined(r, r.pts[r.pts.length - 1]);
      if (a && b) return true;
      if (!a && !b) return false;
      // One end loose: a close, kept if it's long enough to be a street of its own.
      return L >= minClose;
    });
    removed += keep.length - next.length;
    if (next.length === keep.length) break;
    keep = next;
  }
  return { roads: keep, removed };
}
