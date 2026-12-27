"""The wheel shop. A wheel face is a tiling of polar cells; each cell has one window cut in it, and what's left between
the windows is the spokes. Hub, spokes and barrel are one welded casting, all quads, so the subdivision runs clean
through every join. Any design comes in any size. The axle is x and the outside face looks to +x; the origin is the
middle of the wheel (its mounting face is at x = the offset, ET)."""
import numpy as np
from shapely.geometry import Polygon, LineString, Point
from shapely.ops import unary_union
from turned import M, lathe, sweep, tubeq, sq, rot
INCH = .0254
P2 = lambda a, r: np.array([r * np.cos(a), r * np.sin(a)])
def flange(d): return d * INCH / 2 + .0175          # radius of the rim's edge for a wheel of d inches
class Cell:
    """corners (angle, radius) in turn; n: points a side; w: half the metal left along each side; ro: corner rounding; win False: solid"""
    def __init__(s, corners, n, w=None, ro=.006, win=True): s.c = [tuple(c) for c in corners]; s.n = n; s.w = w; s.ro = ro; s.win = win
    def edge(s):
        out = []; tag = []
        for i in range(4):
            (a0, r0), (a1, r1) = s.c[i], s.c[(i + 1) % 4]
            for k in range(s.n[i]): t = k / s.n[i]; out.append((a0 + (a1 - a0) * t, r0 + (r1 - r0) * t)); tag.append((i, t))
        return np.array(out), tag
def along(ring, p): return ring.project(Point(*p))
def window(cell, E):
    """the hole: the cell less a band of metal along each side, its corners rounded; its points answer the cell's own"""
    xy = np.array([P2(a, r) for a, r in E]); dense = [P2(a0 + (a1 - a0) * t, r0 + (r1 - r0) * t) for (a0, r0), (a1, r1) in ((cell.c[i], cell.c[(i + 1) % 4]) for i in range(4)) for t in np.linspace(0, 1, 40)[:-1]]
    band = []
    for i in range(4):
        (a0, r0), (a1, r1) = cell.c[i], cell.c[(i + 1) % 4]; w = cell.w[i]; w = w if isinstance(w, tuple) else (w, w)
        for t in np.linspace(0, 1, 40): band.append(Point(*P2(a0 + (a1 - a0) * t, r0 + (r1 - r0) * t)).buffer(max(1e-4, w[0] + (w[1] - w[0]) * t), 24))
    segs = [unary_union([band[i * 40 + k].union(band[i * 40 + k + 1]).convex_hull for k in range(39)]) for i in range(4)]
    g = Polygon(dense).difference(unary_union(segs)).buffer(-cell.ro, 24).buffer(cell.ro, 24)
    if g.geom_type != 'Polygon': g = max(g.geoms, key=lambda q: q.area)
    ring = LineString(np.array(g.exterior.coords)); L = ring.length; co = np.array(g.exterior.coords)[:-1]
    if Polygon(xy).exterior.is_ccw != g.exterior.is_ccw: co = co[::-1]; ring = LineString(np.vstack([co, co[:1]]))
    cs = [along(ring, P2(*c)) for c in cell.c]; out = []; j = 0
    for i in range(4):
        a, b = cs[i], cs[(i + 1) % 4]; b = b if b > a else b + L
        for k in range(cell.n[i]): out.append(ring.interpolate((a + (b - a) * k / cell.n[i]) % L).coords[0])
    return np.array(out), np.array(g.centroid.coords[0])
def cast(cells, rep, xc, r0, r1, th=.040, crown=.004, bevel=.0035, draft=.16, face='ALLOY', side='WHEELDARK', dish=None):
    """one casting: cells repeated round the wheel. xc(r): how far out the face stands at a radius"""
    V, F, Ms = [], [], []; n0 = 0
    def ring_faces(a, b, n): return [(a + i, a + (i + 1) % n, b + (i + 1) % n, b + i) for i in range(n)]
    for k in range(rep):
        da = 2 * np.pi * k / rep
        for c in cells:
            E, tag = c.edge(); n = len(E); xy = np.array([P2(a + da, r) for a, r in E]); xe = xc(E[:, 1])
            if not c.win:            # solid: a grid between its sides
                nu, nv = c.n[0], c.n[1]; g = []
                for v in np.linspace(0, 1, nv + 1):
                    for u in np.linspace(0, 1, nu + 1): a = (np.array(c.c[0]) * (1 - u) + np.array(c.c[1]) * u) * (1 - v) + (np.array(c.c[3]) * (1 - u) + np.array(c.c[2]) * u) * v; g.append((xc(a[1]), *P2(a[0] + da, a[1])))
                V.append(np.array(g)); f = [(n0 + v * (nu + 1) + u, n0 + v * (nu + 1) + u + 1, n0 + (v + 1) * (nu + 1) + u + 1, n0 + (v + 1) * (nu + 1) + u) for v in range(nv) for u in range(nu)]; F += f; Ms += [face] * len(f); n0 += len(g); continue
            W, cen = window(c, E); W = W @ np.array([[np.cos(da), np.sin(da)], [-np.sin(da), np.cos(da)]]); cen = cen @ np.array([[np.cos(da), np.sin(da)], [-np.sin(da), np.cos(da)]]); rad = lambda p: np.linalg.norm(p, axis=1); rows = []
            for t in (0, .55): q = xy + (W - xy) * t; rows.append((q, xc(rad(q)) - crown * t ** 2, face))
            d = W - xy; d /= np.linalg.norm(d, axis=1)[:, None] + 1e-9; q = W - d * bevel; rows.append((q, xc(rad(q)) - crown * .9, face)); q = W; rows.append((q, xc(rad(q)) - crown - bevel * .8, side))
            for u in (.35, .80, 1.0): q = W + (cen - W) * draft * u; rows.append((q, xc(rad(q)) - crown - bevel - (th - bevel) * u, side))
            q = W + (cen - W) * draft + (xy - W) * .35; rows.append((q, xc(rad(q)) - crown - th - .003, side)); rows.append((xy, xe - crown - th - .002, side)); base = n0
            for j, (q, x, m) in enumerate(rows):
                V.append(np.column_stack([x, q])); 
                if j: f = ring_faces(base + (j - 1) * n, base + j * n, n); F += f; Ms += [m] * n
                n0 += n
    v = np.vstack(V); key = np.round(v / 2e-5).astype(np.int64); _, ix, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); f2, m2 = [], []
    for q, m in zip(F, Ms):
        q = tuple(inv[a] for a in q); u = tuple(a for i, a in enumerate(q) if a not in q[:i])
        if len(u) > 2: f2.append(u); m2.append(m)
    o = M(v[ix], f2, m2); front = [i for i, m in enumerate(m2) if m == face]; nx = 0
    for i in front[:400]: c = o.v[list(o.f[i])]; nx += np.cross(c[1] - c[0], c[2] - c[0])[0]
    return o if nx > 0 else o.flip()
def skirt(o, r, prof, m, tol=2e-4, top=True):
    """carry the casting on from its open edge at radius r: rows of (x, radius) at the very same angles"""
    R = np.hypot(o.v[:, 1], o.v[:, 2]); k = np.where(np.abs(R - r) < tol)[0]; xs = o.v[k, 0]; mid = (xs.max() + xs.min()) / 2; k = k[xs > mid] if xs.max() - xs.min() > .006 else k; a = np.arctan2(o.v[k, 2], o.v[k, 1]); s = np.argsort(a); k = k[s]; a = a[s]; n = len(k); v = [np.column_stack([np.full(n, x), q * np.cos(a), q * np.sin(a)]) for x, q in prof]; N = len(o.v); ids = [k] + [N + j * n + np.arange(n) for j in range(len(prof))]; f, ms = [], []
    mm = [m] * len(prof) if isinstance(m, str) else m
    for j in range(len(prof)):
        A, B = ids[j], ids[j + 1]
        for i in range(n): f.append((int(A[i]), int(B[i]), int(B[(i + 1) % n]), int(A[(i + 1) % n]))); ms.append(mm[j])
    c = np.vstack([o.v] + v); t = [i for i in range(len(f))]; q = c[list(f[0])]; nn = np.cross(q[2] - q[0], q[3] - q[1]); ref = np.array([1., 0, 0]) + (np.array([0, *-P2(a[0], 1)]) * .8 if top else np.array([0, *P2(a[0], 1)]) * .2)
    if nn @ ref < 0: f = [x[::-1] for x in f]
    return M(c, o.f + f, o.m + ms)
def fittings(xh, bolts=5, pcd=.054, cap='WHEELDARK', nut='CHROME', capr=.031):
    """centre cap with the maker's mark (ours), nuts in their pockets"""
    o = lathe([(xh - .020, capr), (xh + .002, capr), (xh + .0052, capr * .93), (xh + .0050, capr * .82), (xh + .0068, capr * .55), (xh + .0072, 0)], 40, 0, cap) + sweep([(xh + .0085, -.012, -.012), (xh + .0085, .012, -.012), (xh + .0085, -.002, 0), (xh + .0085, .012, .012), (xh + .0085, -.012, .012)], sq(.0014, .0018, .6, 8), 'CHROME', up=(1, 0, 0))
    for i in range(bolts): a = (i + .5) * 2 * np.pi / bolts; c = np.array([0, pcd * np.cos(a), pcd * np.sin(a)]); o = o + lathe([(xh + .0004, .0128), (xh + .0014, .0120), (xh + .0006, .0112), (xh - .012, .0104), (xh - .012, 0)], 24, 0, 'WHEELDARK').at(c) + lathe([(xh - .014, .0088), (xh - .002, .0086), (xh + .0002, .0070), (xh + .0006, 0)], 6, 0, nut).at(c)
    return o
def curve_(pts): r, x = np.array(pts, float).T; from scipy.interpolate import PchipInterpolator as Q; f = Q(r, x); return lambda q: f(np.clip(q, r[0], r[-1]))
def wheel(style, dia=17, width=.19, et=.045, face=None, side=None):
    """a whole wheel (no tyre). width: between the flanges"""
    R = flange(dia); w = width / 2; lipx = w + .008; r1 = R - .022; r0 = .072; xh0 = et + .004; S = STYLES[style]; k = S(R, r1, r0, lipx); fa = face or k.get('face', 'ALLOY'); si = side or k.get('side', 'WHEELDARK'); xc = curve_(k['prof']); o = cast(k['cells'], k['rep'], xc, r0, k.get('r1', r1), th=k.get('th', .040), crown=k.get('crown', .004), bevel=k.get('bevel', .0035), draft=k.get('draft', .14), face=fa, side=si); re = k.get('r1', r1); xe = float(xc(re)); lip = k.get('lip', 'ALLOY')
    if k.get('deep'): pr = [(xe - .003, re + .003), (xe - .003, R - .020), (xe + .004, R - .0135), (xe + (lipx - xe) * .5, R - .0125), (lipx - .006, R - .0110), (lipx - .001, R - .0085), (lipx, R - .004), (lipx - .003, R - .0002), (lipx - .010, R), (w - .010, R - .006)]; ms = [lip] * len(pr)
    else: pr = [(xe - .0010, re + .004), (xe + (lipx - xe) * .35, R - .0140), (lipx - .004, R - .0110), (lipx - .001, R - .0085), (lipx, R - .004), (lipx - .003, R - .0002), (lipx - .010, R), (w - .010, R - .006)]; ms = [fa] * 2 + [lip] * 6
    o = skirt(o, re, pr, ms); xh = float(xc(r0)); o = skirt(o, r0, [(xh, r0 * .90), (xh - .0002, .040), (xh - .001, .034), (xh - .010, .033)], [fa] * 2 + [si] * 2, top=False); o = o + fittings(xh, cap=k.get('cap', 'WHEELDARK'), nut=k.get('nut', 'CHROME'))
    b = lathe([(w - .004, R - .006), (w - .020, R - .018), (w * .45, R - .034), (-w * .10, R - .046), (-w * .55, R - .036), (-w + .022, R - .018), (-w + .006, R - .006), (-w - .006, R - .003), (-w - .008, R - .001), (-w - .004, R), (-w + .002, R - .001)], 72, 0, si); bi = lathe([(xh - .040, .070), (xh - .042, .034), (et - .004, .034), (et, .036), (et, .070), (xh - .040, .070)][:5], 40, 0, si)
    a = .5 * 2 * np.pi / k['rep']; return o + b + bi + tubeq([(w * .62, (R - .024) * np.cos(a), (R - .024) * np.sin(a)), (w * .84, (R - .034) * np.cos(a), (R - .034) * np.sin(a))], .0040, 8, 'RUBBER')
def _five(R, r1, r0, lx):            # five broad, crowned spokes
    h = np.pi / 5; return dict(rep=5, cells=[Cell([(-h, r0), (h, r0), (h, r1), (-h, r1)], (8, 10, 14, 10), w=(.012, (.030, .021), .004, (.021, .030)), ro=.013)], prof=[(r0, lx - .030), (.12, lx - .020), (R * .75, lx - .012), (r1, lx - .012)], crown=.006, th=.044)
def _split(R, r1, r0, lx):           # factory wheel: five arms, each splitting in two
    h = np.pi / 5; f = .150; rs = r0 + (r1 - r0) / 3; q = .30; qs = f + (q - f) / 3; return dict(rep=5, cells=[Cell([(-f, r0), (f, r0), (qs, rs), (-qs, rs)], (4, 4, 4, 4), win=False), Cell([(-qs, rs), (qs, rs), (q, r1), (-q, r1)], (4, 8, 8, 8), w=(.010, (.011, .0095), .004, (.0095, .011)), ro=.006), Cell([(f, r0), (2 * h - f, r0), (2 * h - q, r1), (q, r1)], (6, 12, 10, 12), w=(.010, (.017, .0095), .004, (.0095, .017)), ro=.012)], prof=[(r0, lx - .026), (.12, lx - .021), (R * .75, lx - .012), (r1, lx - .010)])
def _multi(R, r1, r0, lx):           # twelve slim spokes
    h = np.pi / 12; return dict(rep=12, cells=[Cell([(-h, r0), (h, r0), (h, r1), (-h, r1)], (4, 10, 6, 10), w=(.006, (.0135, .0088), .003, (.0088, .0135)), ro=.0050)], prof=[(r0, lx - .034), (.115, lx - .024), (R * .75, lx - .013), (r1, lx - .010)], crown=.0032, th=.034, bevel=.0025)
def _mesh(R, r1, r0, lx):            # crossed lattice
    h = np.pi / 12; ra = r0 + (r1 - r0) * .36; rb = r0 + (r1 - r0) * .70; W = (.0058, .0058, .0058, .0058); return dict(rep=12, cells=[Cell([(-h, r0), (0, r0), (h, r0), (0, ra)], (3, 3, 6, 6), w=(.004, .004, .0062, .0062), ro=.0028), Cell([(h, r0), (2 * h, ra), (h, rb), (0, ra)], (6, 6, 6, 6), w=W, ro=.0042), Cell([(0, ra), (h, rb), (0, r1), (-h, rb)], (6, 5, 5, 6), w=W, ro=.0042), Cell([(h, rb), (2 * h, r1), (h, r1), (0, r1)], (5, 3, 3, 5), w=(.0056, .003, .003, .0056), ro=.0035)], prof=[(r0, lx - .036), (.12, lx - .028), (R * .75, lx - .020), (r1, lx - .018)], crown=.0026, th=.026, bevel=.0020, deep=True, lip='POLISHED')
def _dish(R, r1, r0, lx):            # five spokes sunk behind a deep polished lip
    h = np.pi / 5; re = R - .034; return dict(rep=5, r1=re, cells=[Cell([(-h, r0), (h, r0), (h, re), (-h, re)], (8, 10, 14, 10), w=(.010, (.027, .023), .008, (.023, .027)), ro=.011)], prof=[(r0, lx - .058), (.12, lx - .060), (re, lx - .070)], crown=.005, th=.034, deep=True, lip='POLISHED')
def _concave(R, r1, r0, lx):         # seven twin spokes falling in towards the hub
    h = np.pi / 7; q = .150; return dict(rep=7, cells=[Cell([(-q, r0), (q, r0), (q, r1), (-q, r1)], (4, 10, 4, 10), w=(.012, (.0105, .0080), .004, (.0080, .0105)), ro=.0040), Cell([(q, r0), (2 * h - q, r0), (2 * h - q, r1), (q, r1)], (5, 10, 8, 10), w=(.008, (.0105, .0080), .004, (.0080, .0105)), ro=.0068)], prof=[(r0, lx - .066), (.12, lx - .052), (R * .75, lx - .026), (r1, lx - .010)], crown=.0030, th=.034, bevel=.0026)
def _steel(R, r1, r0, lx):           # pressed steel with round-cornered vents
    h = np.pi / 10; rs = r0 + (r1 - r0) * .52; return dict(rep=10, cells=[Cell([(-h, r0), (h, r0), (h, rs), (-h, rs)], (6, 6, 6, 6), win=False), Cell([(-h, rs), (h, rs), (h, r1), (-h, r1)], (6, 6, 6, 6), w=(.010, .013, .010, .013), ro=.012)], prof=[(r0, lx - .066), (.095, lx - .058), (.120, lx - .040), (R * .72, lx - .046), (r1, lx - .070)], crown=.003, th=.006, bevel=.0018, draft=.03, face='STEEL', side='STEEL', lip='STEEL', cap='STEEL', nut='STEEL', deep=True)
STYLES = dict(split=_split, five=_five, multi=_multi, mesh=_mesh, dish=_dish, concave=_concave, steel=_steel)
