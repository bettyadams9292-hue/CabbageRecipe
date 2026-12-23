// Plane geometry for the town plan (metres, [x east, z north]).
export const add = (a, b) => [a[0] + b[0], a[1] + b[1]], sub = (a, b) => [a[0] - b[0], a[1] - b[1]], mul = (a, k) => [a[0] * k, a[1] * k];
export const dot = (a, b) => a[0] * b[0] + a[1] * b[1], len = (a) => Math.hypot(a[0], a[1]), norm = (a) => mul(a, 1 / (len(a) || 1));
/** Left of a direction. */
export const left = (a) => [-a[1], a[0]];
export const dir = (deg) => [Math.cos(deg * Math.PI / 180), Math.sin(deg * Math.PI / 180)];
export const lerp = (a, b, t) => add(a, mul(sub(b, a), t));
export const cross = (a, b) => a[0] * b[1] - a[1] * b[0];
export function rng(seed) { let h = 2166136261; for (const ch of String(seed)) { h ^= ch.charCodeAt(0); h = Math.imul(h, 16777619); } h = h || 1; const f = () => { h ^= h << 13; h ^= h >>> 17; h ^= h << 5; return (h >>> 0) / 4294967296; }; f.at = (v) => v === undefined ? h : (h = v, f); return f; }
export function inPoly(p, poly) { let c = false; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const [xi, yi] = poly[i], [xj, yj] = poly[j]; if ((yi > p[1]) !== (yj > p[1]) && p[0] < ((xj - xi) * (p[1] - yi)) / (yj - yi) + xi) c = !c; } return c; }
export function segDist(p, a, b) { const d = sub(b, a), t = Math.max(0, Math.min(1, dot(sub(p, a), d) / (dot(d, d) || 1))); return len(sub(add(a, mul(d, t)), p)); }
export function lineDist(p, pts) { let d = Infinity; for (let i = 1; i < pts.length; i++) d = Math.min(d, segDist(p, pts[i - 1], pts[i])); return d; }
export function pathLen(pts) { let l = 0; for (let i = 1; i < pts.length; i++) l += len(sub(pts[i], pts[i - 1])); return l; }
export function densify(pts, step) { const out = [pts[0]]; for (let i = 1; i < pts.length; i++) { const n = Math.max(1, Math.ceil(len(sub(pts[i], pts[i - 1])) / step)); for (let k = 1; k <= n; k++) out.push(lerp(pts[i - 1], pts[i], k / n)); } return out; }
export function centroid(q) { let x = 0, z = 0; for (const p of q) { x += p[0]; z += p[1]; } return [x / q.length, z / q.length]; }
export function area(q) { let A = 0; for (let i = 0, j = q.length - 1; i < q.length; j = i++) A += q[j][0] * q[i][1] - q[i][0] * q[j][1]; return Math.abs(A / 2); }
export function bbox(q) { let a = Infinity, b = Infinity, c = -Infinity, d = -Infinity; for (const p of q) { a = Math.min(a, p[0]); b = Math.min(b, p[1]); c = Math.max(c, p[0]); d = Math.max(d, p[1]); } return [a, b, c, d]; }
export function segX(a, b, c, d) { const r = sub(b, a), s = sub(d, c), den = cross(r, s); if (Math.abs(den) < 1e-9) return null; const t = cross(sub(c, a), s) / den, u = cross(sub(c, a), r) / den; return t > 1e-6 && t < 1 - 1e-6 && u > 1e-6 && u < 1 - 1e-6 ? { p: add(a, mul(r, t)), t, u } : null; }
export function polysOverlap(A, B) {
  const a = bbox(A), b = bbox(B); if (a[0] >= b[2] || a[2] <= b[0] || a[1] >= b[3] || a[3] <= b[1]) return false;
  for (let i = 0; i < A.length; i++) for (let j = 0; j < B.length; j++) if (segX(A[i], A[(i + 1) % A.length], B[j], B[(j + 1) % B.length])) return true;
  return inPoly(centroid(A), B) || inPoly(centroid(B), A) || inPoly(A[0], B) || inPoly(B[0], A);
}
/** Pull a polygon in towards its middle (for overlap tests that allow touching). */
export function shrink(q, k = 0.98) { const c = centroid(q); return q.map((v) => add(c, mul(sub(v, c), k))); }
export function cumul(pts) { const s = [0]; for (let i = 1; i < pts.length; i++) s.push(s[i - 1] + len(sub(pts[i], pts[i - 1]))); return s; }
export function atS(pts, cs, s) { s = Math.max(0, Math.min(cs[cs.length - 1], s)); let i = 1, hi = cs.length - 1; while (i < hi) { const m = (i + hi) >> 1; if (cs[m] < s) i = m + 1; else hi = m; } const t = (s - cs[i - 1]) / ((cs[i] - cs[i - 1]) || 1); return { p: lerp(pts[i - 1], pts[i], t), d: norm(sub(pts[i], pts[i - 1])) }; }
export function nearestOn(pts, p) { let best = { d: Infinity, p: null, s: 0 }, acc = 0; for (let i = 1; i < pts.length; i++) { const a = pts[i - 1], b = pts[i], d = sub(b, a), l = len(d), t = Math.max(0, Math.min(1, dot(sub(p, a), d) / (l * l || 1))), q = add(a, mul(d, t)), dd = len(sub(q, p)); if (dd < best.d) best = { d: dd, p: q, s: acc + t * l, dir: norm(d) }; acc += l; } return best; }
/** Round a hand-drawn line's corners (radius r) and step it evenly. */
export function fillet(pts, r = 14, step = 2) {
  if (pts.length < 3 || r <= 0) return densify(pts, step);
  const out = [pts[0]];
  for (let i = 1; i < pts.length - 1; i++) {
    const a = pts[i - 1], b = pts[i], c = pts[i + 1], u = norm(sub(a, b)), v = norm(sub(c, b)), turn = Math.acos(Math.max(-1, Math.min(1, dot(u, v))));
    if (Math.PI - turn < 0.03) { out.push(b); continue; }
    const t = Math.min(r / Math.tan(turn / 2), len(sub(a, b)) * 0.48, len(sub(c, b)) * 0.48), p0 = add(b, mul(u, t)), p1 = add(b, mul(v, t));
    for (let k = 0; k <= 8; k++) { const s = k / 8; out.push(add(add(mul(p0, (1 - s) * (1 - s)), mul(b, 2 * s * (1 - s))), mul(p1, s * s))); }
  }
  out.push(pts[pts.length - 1]);
  return densify(out, step);
}
/** A rectangle centred at (x, z): w along its heading (degrees from east), d across. */
export const rect = (x, z, w, d, a = 0) => { const u = dir(a), v = left(u); return [[-w / 2, -d / 2], [w / 2, -d / 2], [w / 2, d / 2], [-w / 2, d / 2]].map(([p, q]) => add([x, z], add(mul(u, p), mul(v, q)))); };
/** A line as a polygon w wide. */
export function ribbon(pts, w) { const L = [], R = []; pts.forEach((p, i) => { const d = norm(sub(pts[Math.min(pts.length - 1, i + 1)], pts[Math.max(0, i - 1)])), n = left(d); L.push(add(p, mul(n, w / 2))); R.push(add(p, mul(n, -w / 2))); }); return [...L, ...R.reverse()]; }
/** The same line without the points that lie on the straight between their neighbours. */
export function sparse(pts, tol = 0.002) { const out = [pts[0]]; let k = 0; for (let i = 1; i < pts.length - 1; i++) { let ok = true; for (let j = k + 1; j <= i && ok; j++) ok = segDist(pts[j], pts[k], pts[i + 1]) < tol; if (!ok) { out.push(pts[i]); k = i; } } out.push(pts[pts.length - 1]); return out; }
