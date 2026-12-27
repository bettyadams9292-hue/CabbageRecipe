"""Surfaces for the vehicles: a body is a smooth field worked out from its side view, its plan and its section (the way a car's drawn), turned into a mesh, then cut
along the lines of its doors, glass and lamps. x is to the right, y up, z forward; half a car (x >= 0) is made and mirrored. Metres."""
import numpy as np
from scipy.ndimage import map_coordinates, spline_filter, gaussian_filter1d
from scipy.spatial import cKDTree
from matplotlib.path import Path
from skimage.measure import marching_cubes
import fast_simplification as fs

def smax(a, b, k): h = np.maximum(k - np.abs(a - b), 0) / np.maximum(k, 1e-6); return np.maximum(a, b) + h * h * k * .25
def smin(a, b, k): return -smax(-a, -b, k)
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def curve(*pts):
    """a smooth line through points (x, y), flat beyond its ends"""
    from scipy.interpolate import PchipInterpolator
    p = sorted(pts); x = [a for a, _ in p]; y = [b for _, b in p]; f = PchipInterpolator(x, y); lo, hi = x[0], x[-1]; return lambda v: f(np.clip(v, lo, hi))

def outline(pts, soft=.012, closed=True):
    """through points (a, b) smoothly; a third value of 1 makes that point a corner. soft: how rounded even the corners are"""
    P = [np.array(p[:2], float) for p in pts]; C = [len(p) > 2 and p[2] for p in pts]; n = len(P); out = []
    for i in range(n if closed else n - 1):
        p1, p2 = P[i], P[(i + 1) % n]; p0 = P[i - 1] if not C[i] and (closed or i > 0) else p1 * 2 - p2; p3 = P[(i + 2) % n] if not C[(i + 1) % n] and (closed or i + 2 < n) else p2 * 2 - p1
        d = max(np.linalg.norm(p2 - p1), 1e-6); m = max(3, int(d / .004)); t = np.linspace(0, 1, m, endpoint=False)[:, None]; a = d ** .5; d0 = max(np.linalg.norm(p1 - p0), 1e-6) ** .5; d3 = max(np.linalg.norm(p3 - p2), 1e-6) ** .5
        m1 = a * ((p1 - p0) / d0 - (p2 - p0) / (d0 + a) + (p2 - p1) / a); m2 = a * ((p2 - p1) / a - (p3 - p1) / (a + d3) + (p3 - p2) / d3)
        out.append((2 * t**3 - 3 * t**2 + 1) * p1 + (t**3 - 2 * t**2 + t) * m1 + (-2 * t**3 + 3 * t**2) * p2 + (t**3 - t**2) * m2)
    o = np.vstack(out); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.vstack([o, o[:1]]), axis=0), axis=1))]; L = s[-1]; k = max(16, int(L / .003)); u = np.linspace(0, L, k, endpoint=False); q = np.vstack([o, o[:1]]); o = np.c_[np.interp(u, s, q[:, 0]), np.interp(u, s, q[:, 1])]
    if soft > 0: o = gaussian_filter1d(o, soft / .003, axis=0, mode='wrap')
    return o
class Flat:
    """how far a point in the plane is from an outline (inside is negative), smooth enough to take normals from"""
    def __init__(self, line, pad=.5, res=.005):
        self.line = line; lo, hi = line.min(0) - pad, line.max(0) + pad; self.lo, self.res = lo, res; n = np.ceil((hi - lo) / res).astype(int) + 1; self.n = n
        g = np.stack(np.meshgrid(lo[0] + np.arange(n[0]) * res, lo[1] + np.arange(n[1]) * res, indexing='ij'), -1).reshape(-1, 2); d, i = cKDTree(line).query(g); nx = np.roll(line, -1, 0) - np.roll(line, 1, 0); nx /= np.linalg.norm(nx, axis=1)[:, None] + 1e-9
        v = g - line[i]; e = np.abs(v[:, 0] * nx[i, 1] - v[:, 1] * nx[i, 0]); d = np.where(np.abs(v[:, 0] * nx[i, 0] + v[:, 1] * nx[i, 1]) < .004, e, d); ins = Path(line).contains_points(g); self.c = spline_filter(np.where(ins, -d, d).reshape(n).astype(np.float32), order=3)
    def __call__(self, a, b):
        a, b = np.broadcast_arrays(a, b); s = a.shape; q = np.array([np.clip((a.ravel() - self.lo[0]) / self.res, 0, self.n[0] - 1), np.clip((b.ravel() - self.lo[1]) / self.res, 0, self.n[1] - 1)]); return map_coordinates(self.c, q, order=3, prefilter=False, mode='nearest').reshape(s)

class Mesh:
    def __init__(self, v=None, f=None, n=None, c=None, a=None):
        self.v = np.zeros((0, 3)) if v is None else np.asarray(v, float); self.f = np.zeros((0, 3), int) if f is None else np.asarray(f, int); self.n = np.zeros_like(self.v) if n is None else n
        self.c = np.zeros(len(self.f), int) if c is None else np.broadcast_to(c, len(self.f)).astype(int).copy(); self.a = np.zeros((len(self.v), 2)) if a is None else a   # c: what it's made of (a face each); a: two numbers a point for the shader
    def copy(self): return Mesh(self.v.copy(), self.f.copy(), self.n.copy(), self.c.copy(), self.a.copy())
    def keep(self, faces):
        f = self.f[faces]; u, i = np.unique(f, return_inverse=True); return Mesh(self.v[u], i.reshape(-1, 3), self.n[u], self.c[faces], self.a[u])
    def __add__(self, o): return Mesh(np.vstack([self.v, o.v]), np.vstack([self.f, o.f + len(self.v)]), np.vstack([self.n, o.n]), np.r_[self.c, o.c], np.vstack([self.a, o.a]))
    def mirror(self): m = np.array([-1, 1, 1]); return Mesh(self.v * m, self.f[:, ::-1], self.n * m, self.c, self.a)
    def move(self, by=(0, 0, 0), R=None, s=1): v = self.v * s; n = self.n; v, n = (v, n) if R is None else (v @ R.T, n @ R.T); return Mesh(v + np.array(by), self.f, n, self.c, self.a)
    def flip(self): return Mesh(self.v, self.f[:, ::-1], -self.n, self.c, self.a)
    def shade(self, angle=40):
        """normals from the faces, sharp where they turn by more than the angle"""
        v, f = self.v, self.f; fn = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); ar = np.linalg.norm(fn, axis=1); fu = fn / (ar[:, None] + 1e-12); key = np.round(v / 1e-5).astype(np.int64); _, w = np.unique(key, axis=0, return_inverse=True); w = w.ravel(); corner = w[f].ravel(); face = np.repeat(np.arange(len(f)), 3)
        order = np.argsort(corner, kind='stable'); cs, fc = corner[order], face[order]; start = np.r_[0, np.flatnonzero(np.diff(cs)) + 1, len(cs)]; out = np.zeros((len(f) * 3, 3)); ct = np.cos(np.radians(angle))
        for s, e in zip(start[:-1], start[1:]): k = fc[s:e]; d = fu[k] @ fu[k].T > ct; out[order[s:e]] = d @ fn[k]
        out /= np.linalg.norm(out, axis=1)[:, None] + 1e-12; vv = v[f].reshape(-1, 3); aa = self.a[f].reshape(-1, 2); q = np.round(np.c_[vv / 1e-5, out * 200, aa * 1000]).astype(np.int64); _, i, inv = np.unique(q, axis=0, return_index=True, return_inverse=True); return Mesh(vv[i], inv.reshape(-1, 3), out[i], self.c, aa[i])

    # ---- cutting
    def slice(self, f, only=None):
        """split the faces that a line (where f = 0, a value a point) crosses, so that every face is wholly to one side; gives back f for all the points"""
        f = np.where(np.abs(f) < 2e-5, 0, f); F = self.f; s = np.sign(f)[F]; cross = (s.max(1) > 0) & (s.min(1) < 0); cross = cross if only is None else cross & only
        # points on an edge shared with a face that isn't being cut would open a crack: cut those too
        V, N, A = [self.v], [self.n], [self.a]; fv = [f]; made = {}; n0 = len(self.v); nf = list(map(tuple, F[~cross])); nc = list(self.c[~cross]); ab = []
        def mid(i, j):
            k = (i, j) if i < j else (j, i); m = made.get(k)
            if m is None: m = made[k] = n0 + len(made); t = f[k[0]] / (f[k[0]] - f[k[1]]); ab.append((k[0], k[1], t))
            return m
        for t, c in zip(F[cross], self.c[cross]):
            g = f[t]; r = 0
            while not ((g[r] > 0) != (g[(r + 1) % 3] > 0) and (g[r] > 0) != (g[(r + 2) % 3] > 0) and g[r] != 0) and r < 2: r += 1
            i, j, k = t[r], t[(r + 1) % 3], t[(r + 2) % 3]; gi, gj, gk = f[i], f[j], f[k]
            if gj * gi < 0 and gk * gi < 0: p, q = mid(i, j), mid(i, k); nf += [(i, p, q), (p, j, k), (p, k, q)]; nc += [c] * 3
            else:   # through one of its corners
                z = [m for m in range(3) if f[t[m]] == 0]
                if not z: nf.append(tuple(t)); nc.append(c); continue
                m = z[0]; i, j, k = t[m], t[(m + 1) % 3], t[(m + 2) % 3]; p = mid(j, k); nf += [(i, j, p), (i, p, k)]; nc += [c] * 2
        if ab:
            q = np.array(ab); i, j, t = q[:, 0].astype(int), q[:, 1].astype(int), q[:, 2][:, None]; V.append(self.v[i] * (1 - t) + self.v[j] * t); m = self.n[i] * (1 - t) + self.n[j] * t; N.append(m / (np.linalg.norm(m, axis=1)[:, None] + 1e-12)); A.append(self.a[i] * (1 - t) + self.a[j] * t); fv.append(np.zeros(len(q)))
        self.v, self.n, self.a = np.vstack(V), np.vstack(N), np.vstack(A); self.f = np.array(nf, int).reshape(-1, 3); self.c = np.array(nc, int); return np.concatenate(fv)
    def side(self, f): return f[self.f].mean(1)          # which side of the line each face is
    def edge(self, faces):
        """the rim of some faces: their open edges, in the faces' own order"""
        f = self.f[faces]; e = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); k = e.min(1).astype(np.int64) * (len(self.v) + 1) + e.max(1); _, i, n = np.unique(k, return_index=True, return_counts=True); return e[i[n == 1]]

def surface(field, lo, hi, res, faces, trim=True):
    """the skin where a field is nought, near enough `faces` triangles, exact to the field and with its normals; trim: only x >= 0"""
    lo, hi = np.array(lo, float), np.array(hi, float); n = np.ceil((hi - lo) / res).astype(int) + 1; own = getattr(field, '__self__', None); key = (tuple(lo), tuple(hi), res)
    if own is not None and getattr(own, '_skin', (None,))[0] == key: v, f = own._skin[1].copy(), own._skin[2].copy()
    else:
        ax = [lo[i] + np.arange(n[i]) * res for i in range(3)]; g = np.empty(n, np.float32)
        for i in range(0, n[2], 40): X, Y, Z = np.meshgrid(ax[0], ax[1], ax[2][i:i + 40], indexing='ij'); g[:, :, i:i + 40] = field(X, Y, Z)
        v, f, _, _ = marching_cubes(g, 0); v = v * res + lo; f = f[:, ::-1]
        if trim: k = (v[f][:, :, 0].max(1) > -res * 1.2); f = f[k]
        if own is not None: own._skin = (key, v.copy(), f.copy())
    if faces and len(f) > faces: v, f = fs.simplify(v.astype(np.float32), f.astype(np.int32), target_count=int(faces), agg=3); v = v.astype(float)
    v, nn = settle(field, v); m = Mesh(v, f, nn); fn = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    if (fn * nn[f[:, 0]]).sum() < 0: m.f = m.f[:, ::-1]
    if trim: x = m.slice(m.v[:, 0].copy()); m = m.keep(m.side(m.v[:, 0]) > 0); z = m.v[:, 0] < 1e-4; m.v[z, 0] = 0; m.n[z, 0] = 0; m.n /= np.linalg.norm(m.n, axis=1)[:, None]
    return m
def slope(field, v, h=.0015): return np.stack([field(*(v + np.eye(3)[i] * h).T) - field(*(v - np.eye(3)[i] * h).T) for i in range(3)], -1) / (2 * h)
def settle(field, v, times=3):
    for _ in range(times): g = slope(field, v); d = field(*v.T); v = v - g * (np.clip(d / ((g * g).sum(1) + 1e-9), -.02, .02))[:, None]
    g = slope(field, v); return v, g / (np.linalg.norm(g, axis=1)[:, None] + 1e-9)

# ---- things made of plain shapes
def lathe(prof, n=32, axis=0, c=0, seam=None):
    """turned round an axis: pairs of (along it, radius)"""
    p = np.array(prof, float); a = np.arange(n) * 2 * np.pi / n; o = [(axis + 1) % 3, (axis + 2) % 3]; v = np.zeros((len(p), n, 3)); v[..., axis] = p[:, 0:1]; v[..., o[0]] = p[:, 1:2] * np.cos(a); v[..., o[1]] = p[:, 1:2] * np.sin(a); f = []
    k = len(p); i = np.arange(k - 1)[:, None] * n; j = np.arange(n); A, B = i + j, i + (j + 1) % n; f = np.concatenate([np.stack([A, B, B + n], -1).reshape(-1, 3), np.stack([A, B + n, A + n], -1).reshape(-1, 3)]); m = Mesh(v.reshape(-1, 3), f, c=c)
    t = m.v[m.f]; ar = np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1); return m.keep(ar > 1e-10)
def box(lo, hi, c=0, r=.0):
    """a block; r: its edges rounded off (one step)"""
    lo, hi = np.array(lo, float), np.array(hi, float); s = (hi - lo) / 2; mid = (hi + lo) / 2; r = min(r, s.min() * .95); q = []
    for ax in range(3):
        for d in (-1, 1):
            u, w = (ax + 1) % 3, (ax + 2) % 3; p = np.zeros((4, 3)); p[:, ax] = d * s[ax]
            for i, (a, b) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))): p[i, u] = a * (s[u] - r); p[i, w] = b * (s[w] - r)
            q.append(p if d > 0 else p[::-1])
    from scipy.spatial import ConvexHull
    v = np.vstack(q); h = ConvexHull(v); f = h.simplices.copy(); o = (np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]) * h.equations[:, :3]).sum(1) < 0; f[o] = f[o][:, ::-1]; return Mesh(v + mid, f, c=c)
def tube(path, r, n=8, c=0, flat=1.0, up=(0, 1, 0), closed=False):
    """something bendy: a path of points, a radius (or one each), squashed by `flat` across `up`"""
    P = np.array(path, float); r = np.broadcast_to(r, len(P)); T = np.gradient(P, axis=0) if not closed else np.roll(P, -1, 0) - np.roll(P, 1, 0); T /= np.linalg.norm(T, axis=1)[:, None] + 1e-9; U = np.array(up, float) - T * (T @ np.array(up, float))[:, None]; U /= np.linalg.norm(U, axis=1)[:, None] + 1e-9; S = np.cross(T, U); a = np.arange(n) * 2 * np.pi / n
    v = P[:, None] + (U[:, None] * np.sin(a)[None, :, None] * flat + S[:, None] * np.cos(a)[None, :, None]) * r[:, None, None]; k = len(P); f = []
    for i in range(k if closed else k - 1):
        for j in range(n): A, B = i * n + j, i * n + (j + 1) % n; C, D = ((i + 1) % k) * n + (j + 1) % n, ((i + 1) % k) * n + j; f += [(A, C, B), (A, D, C)]
    v = v.reshape(-1, 3)
    if not closed: v = np.vstack([v, P[:1], P[-1:]]); a0, a1 = len(v) - 2, len(v) - 1; f += [(a0, j, (j + 1) % n) for j in range(n)] + [(a1, (k - 1) * n + (j + 1) % n, (k - 1) * n + j) for j in range(n)]
    m = Mesh(v, f, c=c); t = m.v[m.f]; vol = (t[:, 0] * np.cross(t[:, 1], t[:, 2])).sum(); 
    if vol < 0: m.f = m.f[:, ::-1]
    return m
def turn(axis, deg): a = np.radians(deg); c, s = np.cos(a), np.sin(a); i, j = (axis + 1) % 3, (axis + 2) % 3; R = np.eye(3); R[i, i] = c; R[j, j] = c; R[i, j] = -s; R[j, i] = s; return R
