"""The press shop: body panels as separate quad meshes. The car's shape is one measured surface (../hero.py); a panel is a net of quads laid on it inside the panel's own outline,
its rows along the creases, its edges folded in like pressed steel. Everything is x right, y up, z forward, in metres; parts carry a hinge and a parent for Blender and Unity."""
import sys, os; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import numpy as np
from shape import settle, slope, curve, smax, smin, step
GAP = .0019; FOLD = .0022; DEEP = .016
class Part:
    def __init__(s, name, v, f, mat, uv=None, pivot=(0, 0, 0), parent=None, sub=1, crease=None, fm=None): s.name, s.v, s.f, s.mat, s.pivot, s.parent, s.sub, s.crease, s.fm = name, np.asarray(v, float).reshape(-1, 3), [tuple(map(int, q)) for q in f], mat, pivot, parent, sub, crease or [], fm
    def _like(s, o):
        for a in ('sharp', 'uv'):
            if hasattr(o, a): setattr(s, a, getattr(o, a))
        return s
    def mirrored(s, name): return Part(name, s.v * [-1, 1, 1], [q[::-1] for q in s.f], s.mat, pivot=(-s.pivot[0], *s.pivot[1:]), parent=s.parent and s.parent.replace('.R', '.L'), sub=s.sub, crease=s.crease, fm=s.fm)._like(s)
def smoothline(pts, n, power=1.0):
    """points evenly along a line through the given ones (a third number of 1: a corner)"""
    from scipy.interpolate import PchipInterpolator, CubicSpline
    p = np.array([q[:len(pts[0]) if len(pts[0]) < 4 else 3] for q in pts], float) if False else np.array([q for q in pts], float); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1) ** .5)]; t = np.linspace(0, d[-1], 600); q = np.stack([(CubicSpline(d, p[:, i], bc_type='natural') if len(p) > 2 else PchipInterpolator(d, p[:, i]))(t) for i in range(p.shape[1])], 1); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]; u = np.linspace(0, s[-1], n) if np.ndim(n) == 0 else np.asarray(n) * s[-1]; return np.stack([np.interp(u, s, q[:, i]) for i in range(q.shape[1])], 1)
def join(*lines):
    o = [lines[0]]; [o.append(l[1:]) for l in lines[1:]]; return np.vstack(o)
def resample(p, u): s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; return np.stack([np.interp(np.asarray(u) * s[-1], s, p[:, i]) for i in range(p.shape[1])], 1)
def spread(n, tight=(.004, .013)):
    """places across a panel, 0 to 1, with a close pair at each edge to hold the fold"""
    return np.linspace(0, 1, n)
def coons(b, t, l, r, U, V):
    """a net between four edges: bottom and top run the same way, left and right run up"""
    B, T, L, R = resample(b, U), resample(t, U), resample(l, V), resample(r, V); u, v = U[None, :, None], V[:, None, None]; return (1 - v) * B[None] + v * T[None] + (1 - u) * L[:, None] + u * R[:, None] - ((1 - u) * (1 - v) * b[0] + u * v * t[-1] + u * (1 - v) * b[-1] + (1 - u) * v * t[0])
class Skin:
    """the measured surface, and getting on to it"""
    def __init__(s, field): s.field = field
    def fx(s, z, y, lo=.2, hi=1.05):
        z, y = np.broadcast_arrays(np.asarray(z, float), np.asarray(y, float)); a, b = np.full(z.shape, lo), np.full(z.shape, hi)
        xs = np.linspace(lo, hi, 86); F = np.stack([s.field(np.full(z.shape, q), y, z) for q in xs]); inside = F < 0; last = np.where(inside.any(0), len(xs) - 1 - inside[::-1].argmax(0), 0); a = xs[last]; b = xs[np.minimum(last + 1, len(xs) - 1)]
        for _ in range(26): m = (a + b) / 2; i = s.field(m, y, z) < 0; a, b = np.where(i, m, a), np.where(i, b, m)
        return a
    def fy(s, x, z, lo=.45, hi=1.62):
        x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float)); ys = np.linspace(lo, hi, 100); F = np.stack([s.field(x, np.full(x.shape, q), z) for q in ys]); inside = F < 0; last = np.where(inside.any(0), len(ys) - 1 - inside[::-1].argmax(0), 0); a = ys[last]; b = ys[np.minimum(last + 1, len(ys) - 1)]
        for _ in range(26): m = (a + b) / 2; i = s.field(x, m, z) < 0; a, b = np.where(i, m, a), np.where(i, b, m)
        return a
    def fz(s, x, y, end, far=2.35):
        x, y = np.broadcast_arrays(np.asarray(x, float), np.asarray(y, float)); zs = np.linspace(.9, far, 160); F = np.stack([s.field(x, y, np.full(x.shape, q * end)) for q in zs]); inside = F < 0; last = np.where(inside.any(0), len(zs) - 1 - inside[::-1].argmax(0), 0); a = zs[last]; b = zs[np.minimum(last + 1, len(zs) - 1)]
        for _ in range(26): m = (a + b) / 2; i = s.field(x, y, m * end) < 0; a, b = np.where(i, m, a), np.where(i, b, m)
        return a * end
    def onto(s, P): v = P.reshape(-1, 3); v, n = settle(s.field, v, 6); return v.reshape(P.shape), n.reshape(P.shape)
CREASE = None                                   # set by the vehicle: height of the shoulder line at z
def finer(skin, P, snap):
    """twice as close, back on the measured surface, with a row of points brought on to the shoulder line so it stays sharp"""
    a = np.zeros((P.shape[0] * 2 - 1, P.shape[1], 3)); a[::2] = P; a[1::2] = (P[1:] + P[:-1]) / 2; b = np.zeros((a.shape[0], P.shape[1] * 2 - 1, 3)); b[:, ::2] = a; b[:, 1::2] = (a[:, 1:] + a[:, :-1]) / 2; b = skin.onto(b)[0]
    if snap and CREASE is not None:
        c = np.array(CREASE(b[..., 2])); d = b[..., 1] - c; side = (np.abs(b[..., 0]) > .70) & (np.abs(b[..., 2]) < 1.80)
        for ax in (0, 1):
            dd = d if ax == 0 else d.T; q = b if ax == 0 else b.transpose(1, 0, 2); ss = side if ax == 0 else side.T; step_ = np.abs(np.diff(dd, axis=0)).mean()
            if step_ < .004: continue
            j = np.abs(dd).argmin(0)
            for k in range(1, dd.shape[1] - 1):
                i = j[k]
                if 0 < i < dd.shape[0] - 1 and ss[i, k] and abs(dd[i, k]) < np.abs(q[i + 1, k, 1] - q[i - 1, k, 1]) * .30: t = -dd[i, k]; o = i + 1 if (dd[i + 1, k] > dd[i, k]) == (t > 0) else i - 1; w = t / (dd[o, k] - dd[i, k] + 1e-12); q[i, k] = q[i, k] + (q[o, k] - q[i, k]) * np.clip(w, 0, .6)
            break
        b = skin.onto(b)[0]
    return b
def press(skin, nets, name, mat='PAINT', pivot=(0, 0, 0), parent='Body', gap=GAP, deep=DEEP, lift=0., sub=1, fold=True, mirror=False, keep=None, turnin=None):
    """nets of points (rows, columns) laid on the surface and joined where their edges meet; every open edge is pulled back half a gap and folded in. mirror: a piece across the middle, made whole"""
    fine = skin is not None and mat in ('PAINT', 'GLASS') and sub
    if fine: nets = [finer(skin, P, False) for P in nets]; sub = 0
    V, F, n = [], [], 0; who = []
    for P in nets:
        who += [len(F)] * ((P.shape[0] - 1) * (P.shape[1] - 1))
        h, w = P.shape[:2]; i = np.arange(h * w).reshape(h, w) + n; n += h * w; V.append(P.reshape(-1, 3)); F.append(np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4))
    V, F = np.vstack(V), np.vstack(F)
    if skin is not None: V, _ = settle(skin.field, V, 5)
    who = np.array(who)
    if mirror: who = np.r_[who, who + 1000]; V[np.abs(V[:, 0]) < .004, 0] = 0; F = np.vstack([F, F[:, ::-1] + len(V)]); V = np.vstack([V, V * [-1, 1, 1]])
    from scipy.spatial import cKDTree
    pid = np.concatenate([np.full(P.shape[0] * P.shape[1], i) for i, P in enumerate(nets)]); pid = np.r_[pid, pid + 1000] if mirror else pid; pr = cKDTree(V).query_pairs(.0012, output_type='ndarray'); pr = pr[pid[pr[:, 0]] != pid[pr[:, 1]]]; par = np.arange(len(V))
    def root(a):
        while par[a] != a: par[a] = par[par[a]]; a = par[a]
        return a
    for a, b in pr: ra, rb = root(a), root(b); par[max(ra, rb)] = min(ra, rb)
    r = np.array([root(a) for a in range(len(V))]); u, inv = np.unique(r, return_inverse=True); V = V[u]; F = inv[F]
    nn = np.zeros_like(V); fn = np.cross(V[F[:, 2]] - V[F[:, 0]], V[F[:, 3]] - V[F[:, 1]])
    if skin is not None:
        g = slope(skin.field, V); g /= np.linalg.norm(g, axis=1)[:, None] + 1e-12; score = (fn * g[F].mean(1)).sum(1); bad = np.array([score[who == a].sum() < 0 for a in np.unique(who)])[np.unique(who, return_inverse=True)[1]]; F[bad] = F[bad][:, ::-1]; N = g
    else: 
        for q in range(4): np.add.at(nn, F[:, q], fn)
        N = nn / (np.linalg.norm(nn, axis=1)[:, None] + 1e-12)
    N = N.copy(); F = [tuple(q) for q in F]; E = {}
    for q in F:
        for a, b in zip(q, q[1:] + q[:1]): E[(a, b)] = E.get((a, b), 0) + 1
    open_ = {a: b for (a, b) in E if (b, a) not in E}; V = V + N * lift; loops = []; left = dict(open_)
    while left:
        a, b = left.popitem(); lp = [a, b]
        while lp[-1] in left: lp.append(left.pop(lp[-1]))
        loops.append(lp[:-1] if lp[0] == lp[-1] else lp)
    if len(loops) and sum(len(l) for l in loops) != len(open_) or any(l[0] not in open_ or open_[l[-1]] != l[0] for l in loops): print('  !', name, 'has edges that do not close', [len(l) for l in loops])
    if len(loops) > 1: print('   ', name, 'edges', [len(l) for l in loops])
    near = [[] for _ in V]
    for q in F:
        c = V[list(q)].mean(0)
        for a in q: near[a].append(c)
    vv, ff, n = [V.copy()], list(F), len(V)
    for lp in loops if fold else []:
        r = np.array(lp); k = len(r); p = V[r]; t = np.roll(p, -1, 0) - np.roll(p, 1, 0); t /= np.linalg.norm(t, axis=1)[:, None] + 1e-12; q = N[r]; d = np.cross(q, t); d /= np.linalg.norm(d, axis=1)[:, None] + 1e-12; inward = np.array([np.mean(near[a], 0) for a in r]) - p; s = np.sign((d * inward).sum(1)); s[s == 0] = 1; d = d * s[:, None]
        g = np.full(k, gap) if keep is None else np.where(keep(p), 0, gap); p = p + d * g[:, None]; vv[0][r] = p; q = q if turnin is None else np.broadcast_to(-np.array(turnin, float), q.shape); rings = [r]
        for back, down in ((-.0007, .0008), (-.0010, .0022), (-.0007, .0050), (0, deep * .5), (.002, deep)): vv.append(p + d * back - q * down); rings.append(np.arange(n, n + k)); n += k
        for a, b in zip(rings[:-1], rings[1:]):
            for i in range(k): j = (i + 1) % k; ff.append((a[j], a[i], b[i], b[j]))
    return Part(name, np.vstack(vv), ff, mat, pivot=pivot, parent=parent, sub=sub)
