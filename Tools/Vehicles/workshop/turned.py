"""Everything that isn't a body panel: turned, swept, lofted and cushioned parts, all in quads."""
import numpy as np
from press import Part, smoothline
def grid_faces(h, w, close_w=False, close_h=False): return [(a * w + b, a * w + (b + 1) % w, ((a + 1) % h) * w + (b + 1) % w, ((a + 1) % h) * w + b) for a in range(h if close_h else h - 1) for b in range(w if close_w else w - 1)]
class M:
    """a bit of mesh with a material a face"""
    def __init__(s, v=None, f=None, m='CABIN', uv=None): s.v = np.zeros((0, 3)) if v is None else np.asarray(v, float); s.f = [tuple(map(int, q)) for q in (f or [])]; s.m = [m] * len(s.f) if isinstance(m, str) else list(m); s.uv = np.zeros((len(s.v), 2)) if uv is None else np.asarray(uv, float)
    def __add__(s, o): n = len(s.v); r = M(np.vstack([s.v, o.v]), s.f + [tuple(a + n for a in q) for q in o.f], s.m + o.m, np.vstack([s.uv, o.uv])); return r
    def at(s, p=(0, 0, 0), R=None, k=1): v = s.v * k; v = v if R is None else v @ np.asarray(R).T; return M(v + np.asarray(p, float), s.f, s.m, s.uv)
    def mirror(s): return M(s.v * [-1, 1, 1], [q[::-1] for q in s.f], s.m, s.uv)
    def flip(s): return M(s.v, [q[::-1] for q in s.f], s.m, s.uv)
    def out(s):
        """right way out, for a closed piece"""
        t = np.array([q if len(q) == 4 else q + (q[2],) for q in s.f]); a, b, c, d = [s.v[t[:, i]] for i in range(4)]; vol = ((a - s.v.mean(0)) * (np.cross(b - a, c - a) + np.cross(c - a, d - a))).sum(); return s if vol > 0 else s.flip()
    def part(s, name, pivot=(0, 0, 0), parent='Body', sub=1, sharp=0):
        ms = sorted(set(s.m)); p = Part(name, s.v, s.f, '|'.join(ms), pivot=pivot, parent=parent, sub=sub, fm=[ms.index(a) for a in s.m]); p.sharp = sharp; p.uv = s.uv if np.abs(s.uv).any() else None; return p
def rot(ax, deg): a = np.radians(deg); c, s = np.cos(a), np.sin(a); i, j = (ax + 1) % 3, (ax + 2) % 3; R = np.eye(3); R[i, i] = c; R[j, j] = c; R[i, j] = -s; R[j, i] = s; return R
def lathe(prof, n, ax=0, m='METAL', close=False):
    """turned: (along, radius) points; quads, with a fan where it reaches the middle"""
    p = np.array(prof, float); a = np.arange(n) * 2 * np.pi / n; v = np.zeros((len(p), n, 3)); v[..., ax] = p[:, :1]; v[..., (ax + 1) % 3] = p[:, 1:] * np.cos(a); v[..., (ax + 2) % 3] = p[:, 1:] * np.sin(a); r = M(v.reshape(-1, 3), grid_faces(len(p), n, True, close), m); k = np.abs(p[:, 1]) < 1e-7
    if k.any():
        keep = []; ms = []
        for q, mm in zip(r.f, r.m):
            u = []; [u.append(a_ if not k[a_ // n] else (a_ // n) * n) for a_ in q]; w = [x for i, x in enumerate(u) if x not in u[:i]]
            if len(w) > 2: keep.append(tuple(w)); ms.append(mm)
        r.f, r.m = keep, ms
    return r.out()
def sweep(path, sec, m='PLASTIC', up=(0, 1, 0), closed=False, caps=True, scale=None):
    """a section (points a, b) carried along a path; a goes sideways, b up"""
    P = np.array(path, float); S_ = np.array(sec, float); T = np.roll(P, -1, 0) - np.roll(P, 1, 0) if closed else np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None] + 1e-12; up = np.broadcast_to(np.array(up, float), P.shape); U = up - T * (T * up).sum(1)[:, None]; U /= np.linalg.norm(U, axis=1)[:, None] + 1e-12; A = np.cross(U, T); k = np.ones(len(P)) if scale is None else np.asarray(scale); v = P[:, None] + (A[:, None] * S_[None, :, :1] + U[:, None] * S_[None, :, 1:]) * k[:, None, None]; h, w = len(P), len(S_); f = grid_faces(h, w, True, closed); r = M(v.reshape(-1, 3), f, m)
    if caps and not closed: r.f += [tuple(range(w))[::-1], tuple((h - 1) * w + i for i in range(w))]; r.m += [m, m]; 
    return tidy(r).out()
def tidy(r):
    """many-sided ends into quads round a middle point"""
    f, ms, V, U = [], [], [r.v], [r.uv]; n = len(r.v)
    for q, m in zip(r.f, r.m):
        if len(q) <= 4: f.append(q); ms.append(m); continue
        c = r.v[list(q)].mean(0); V.append(c[None]); U.append(r.uv[list(q)].mean(0)[None]); k = len(q)
        if k % 2 == 0: f += [(q[i], q[i + 1], q[(i + 2) % k], n) for i in range(0, k, 2)]; ms += [m] * (k // 2)
        else: f += [(q[i], q[(i + 1) % k], n) for i in range(k)]; ms += [m] * k
        n += 1
    return M(np.vstack(V), f, ms, np.vstack(U))
def round_(r, n=10, flat=1.0): a = np.arange(n) * 2 * np.pi / n; return np.c_[r * np.cos(a), r * flat * np.sin(a)]
def sq(a, b, r=.3, n=16): t = np.arange(n) * 2 * np.pi / n + np.pi / n; c, s = np.cos(t), np.sin(t); return np.c_[a * np.sign(c) * np.abs(c) ** r, b * np.sign(s) * np.abs(s) ** r]
def block(a, b, c, r=.006, m='PLASTIC', bulge=0):
    """a box with softened edges, half sizes a b c: a cage with close loops at its edges, so a subdivision rounds it to about r"""
    def ax(h): rr = min(r, h * .45); return np.array([-h, -h + rr, h - rr, h])
    X, Y, Z = ax(a), ax(b), ax(c); V, F, seen = [], [], {}
    def vid(i, j, k):
        if (i, j, k) not in seen: seen[(i, j, k)] = len(V); V.append((X[i], Y[j], Z[k]))
        return seen[(i, j, k)]
    for s in (0, 3):
        for p in range(3):
            for q in range(3):
                for ax_ in range(3): e = lambda u, w: [(s, u, w), (w, s, u), (u, w, s)][ax_]; g = [vid(*e(p, q)), vid(*e(p + 1, q)), vid(*e(p + 1, q + 1)), vid(*e(p, q + 1))]; F.append(tuple(g if s else g[::-1]))
    return M(V, F, m).out()
def tubeq(path, r, n=10, m='PLASTIC', **k): return sweep(path, round_(1.0, n), m, scale=np.broadcast_to(r, len(path)), **k)
def loft(secs, m='CABIN', caps=True): s = np.array(secs, float); h, w = s.shape[:2]; r = M(s.reshape(-1, 3), grid_faces(h, w, True), m); (r.f.extend([tuple(range(w))[::-1], tuple((h - 1) * w + i for i in range(w))]), r.m.extend([m, m])) if caps else 0; return tidy(r).out()
def sheet(P, m='CABIN', uv=None): h, w = P.shape[:2]; return M(P.reshape(-1, 3), grid_faces(h, w), m, uv)
def quad(c, right, up, w, h, m, uv=(0, 0, 1, 1)): c, right, up = [np.array(q, float) for q in (c, right, up)]; right /= np.linalg.norm(right); up /= np.linalg.norm(up); return M([c + right * a * w / 2 + up * b * h / 2 for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2, 3)], m, [(uv[0], uv[1]), (uv[2], uv[1]), (uv[2], uv[3]), (uv[0], uv[3])])
def mark(name, c, right, up, size, m='SYMBOL'):
    """one of the switch symbols, printed at a place: right and up are how it reads"""
    import symbols; right, up = np.array(right, float), np.array(up, float); q = quad(c, right, up, size, size, m, symbols.uv(name)); return q
def cushion(half, top, m='SEAT', nx=12, nz=12, thick=.10, side=.35, bol=None, seams=()):
    """a stuffed shape: half width along x, length along z from 0 to `top`; its upper face raised by bol(u, v), its edges rolled under. u is -1 to 1 across, v 0 to 1 along"""
    U = np.linspace(-1, 1, nx + 1); V = np.linspace(0, 1, nz + 1); P = np.array([[(u * half(v), bol(u, v) - .035 * (max(abs(u) - .80, 0) / .20) ** 2 - .030 * (max(.10 - v, 0) / .10) ** 2 - .040 * (max(v - .90, 0) / .10) ** 2, v * top) for u in U] for v in V]); h, w = P.shape[:2]; f = grid_faces(h, w); V_ = [P.reshape(-1, 3)]; idx = np.arange(h * w).reshape(h, w); ring = np.r_[idx[0, :], idx[1:, -1], idx[-1, -2::-1], idx[-2:0:-1, 0]]; k = len(ring); c = P.reshape(-1, 3)[ring]; mid = np.array([0, 0, top / 2]); n = h * w; prev = ring
    for d, s in ((.30, 1.012), (.70, 1.0), (1.0, .93)): q = c.copy(); q[:, 0] *= s; q[:, 2] = mid[2] + (q[:, 2] - mid[2]) * s; q[:, 1] = c[:, 1] - thick * d; V_.append(q); cur = np.arange(n, n + k); n += k; f += [(prev[i], cur[i], cur[(i + 1) % k], prev[(i + 1) % k]) for i in range(k)]; prev = cur
    f.append(tuple(prev[::-1])); r = tidy(M(np.vstack(V_), f, m)); r = r.out()
    return r
