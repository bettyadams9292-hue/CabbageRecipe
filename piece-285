#!/usr/bin/env python3
"""Netro: where the metro runs, how high, what carries it and where it stops. From the town plan and the natural lie of the land.

Mostly above ground: viaducts, embankments, cuttings and bridges, with a short tunnel under the middle of town for the stations reached
by stairs. Called by land.py (which cuts and fills the ground to it); writes Assets/HardGraft/Resources/World/netro.txt and Docs/netro-map.
Real figures it keeps to: standard gauge, 4% at the steepest, 5.3 m clear over a road, platforms for a 60 m train.
"""
import numpy as np
from scipy.optimize import linprog
from scipy import sparse
STEP = 4.0
HALF = 4.6          # half the width of two tracks and their cesses
TRAIN = 64.0
# corner points and the radius of the curve at each
LINES = {
  'loop': dict(colour='#e8601c', pts=[(237,-610,0),(345,-601,400),(690,-577,500),(1140,-577,260),(1196,-597,260),(1318,-597,96),(1318,832,110),(-800,832,300),(-917,770,140),(-917,640,260),(-962,430,300),(-962,215,600),(-940.8,-55,900),(-937.2,-140,120),(-1012,-262,110),(-1012,-385.2,92),(-930,-383.6,2000),(-600,-378,900),(-400,-374,900),(-262,-374,0)]),
  'south': dict(colour='#0f7f86', pts=[(-1100,-1000,0),(-1100,-386.2,100),(-920,-383.5,0)]),
  'depot': dict(colour='#6b7078', pts=[(-1400,-386.5,0),(-1000,-384.6,0)]),
}
# name, line, where along (x, z)
STATIONS = [
  ('Ironbridge','loop',(940,-577)), ('Kingsbarrow','loop',(1318,80)), ('Hetton Heap','loop',(1318,350)), ('Enterprise Park','loop',(960,832)),
  ('Crown Heights','loop',(250,832)), ('Northgate','loop',(-300,832)), ('Kielder','loop',(-660,832)), ('Burn Dene','loop',(-962,322)),
  ('Kirk Lane','loop',(-790,-381.2)), ('Brack Central','loop',(-340,-374)),
]
UNDER = [('High Street',-161,-73),('Tanner Road',185,-381),('Market Square',187,-535),('Canal Docks',237,-610),('Riverside',356,-477),('Neon Mile',594,-365),('Deep Line',734,-240)]

def curve(pts):
    """Straights joined by arcs, a point every STEP metres."""
    P = [np.array(p[:2], float) for p in pts]; out = [P[0]]
    for i in range(1, len(P) - 1):
        a, b, c = P[i-1], P[i], P[i+1]; u = (b - a) / np.linalg.norm(b - a); v = (c - b) / np.linalg.norm(c - b); th = np.arccos(np.clip(u @ v, -1, 1))
        if th < 1e-3 or pts[i][2] == 0: out.append(b); continue
        r = pts[i][2]; t = r * np.tan(th / 2); t0 = b - u * t; side = np.sign(u[0]*v[1] - u[1]*v[0]); n = np.array([-u[1], u[0]]) * side; ctr = t0 + n * r; k = max(2, int(th * r / 1.0))
        for q in range(k + 1):
            f = th * q / k * side; w = -n * r; out.append(ctr + np.array([w[0]*np.cos(f) - w[1]*np.sin(f), w[0]*np.sin(f) + w[1]*np.cos(f)]))
    out.append(P[-1]); o = np.array(out); s = np.r_[0, np.cumsum(np.hypot(*np.diff(o, axis=0).T))]; m = np.r_[True, np.diff(s) > 1e-6]; o, s = o[m], s[m]; n = int(round(s[-1] / STEP)); S = np.linspace(0, s[-1], n + 1)
    return S, np.c_[np.interp(S, s, o[:,0]), np.interp(S, s, o[:,1])]

def crossings(S, P, line):
    r = []; f = lambda p, q, w: (q[0]-p[0])*(w[1]-p[1]) - (q[1]-p[1])*(w[0]-p[0])
    for a, b in zip(line, line[1:]):
        lo = np.minimum(P[:-1], P[1:]); hi = np.maximum(P[:-1], P[1:]); m = (hi[:,0] >= min(a[0],b[0])-1) & (lo[:,0] <= max(a[0],b[0])+1) & (hi[:,1] >= min(a[1],b[1])-1) & (lo[:,1] <= max(a[1],b[1])+1)
        for i in np.where(m)[0]:
            u, v = P[i], P[i+1]
            if f(a, b, u) * f(a, b, v) <= 0 and f(u, v, a) * f(u, v, b) <= 0: r.append(S[i] + STEP/2)
    return r

def profile(G, lo, hi, flat, fixed, grade=0.038, bend=0.013):
    """The heights nearest the ground that keep the grades, the headroom and level platforms."""
    n = len(G); I = sparse.eye(n, format='csr'); D = sparse.diags([-np.ones(n-1), np.ones(n-1)], [0, 1], shape=(n-1, n)); C = sparse.diags([np.ones(n-2), -2*np.ones(n-2), np.ones(n-2)], [0, 1, 2], shape=(n-2, n))
    Z = lambda a: sparse.csr_matrix((a, n)); g = np.full(n-1, grade * STEP); 
    for a, b in flat: g[a:b] = 0.004 * STEP
    A = sparse.vstack([sparse.hstack([I, -I]), sparse.hstack([-I, -I]), sparse.hstack([D, Z(n-1)]), sparse.hstack([-D, Z(n-1)]), sparse.hstack([C, Z(n-2)]), sparse.hstack([-C, Z(n-2)])]); b = np.r_[G, -G, g, g, np.full(2*(n-2), bend)]
    # headroom gives way last: anything it can't keep is reported, not hidden
    lo, hi = lo.copy(), hi.copy()
    for i, v in fixed: lo[i] = hi[i] = v
    k = np.where((lo > -30) | (hi < 80))[0]; m = len(k); E = sparse.csr_matrix((np.ones(m), (np.arange(m), k)), shape=(m, n)); Sl = sparse.eye(m, format='csr')
    A = sparse.vstack([sparse.hstack([A, sparse.csr_matrix((A.shape[0], m))]), sparse.hstack([-E, sparse.csr_matrix((m, n)), -Sl]), sparse.hstack([E, sparse.csr_matrix((m, n)), -Sl])]); b = np.r_[b, -lo[k], hi[k]]
    r = linprog(np.r_[np.zeros(n), np.ones(n), np.full(m, 60.0)], A_ub=A, b_ub=b, bounds=[(-60, 90)] * n + [(0, None)] * (n + m), method='highs'); assert r.status == 0, r.message
    for q in np.where(r.x[2*n:] > 0.05)[0]: print('   ! short of room by %.2f m at step %d' % (r.x[2*n+q], k[q]))
    return r.x[:n]

def build(T, ground):
    """T: the town (land.py). ground(points) -> heights before any earthworks."""
    roads = [s for s in T['streets'] if s[2][0] not in (5,) or s[3]]; res = {}
    for name in ('loop', 'south', 'depot'):
        S, P = curve(LINES[name]['pts']); G = ground(P); n = len(S); lo = np.full(n, -30.0); hi = np.full(n, 80.0); fixed = []; cross = []
        at = lambda q: int(np.argmin(np.hypot(P[:,0]-q[0], P[:,1]-q[1])))
        for s in T['streets']:
            for c in crossings(S, P, s[4]):
                w = s[1][1] / 2 + 3.5; m = np.abs(S - c) < w + 3; cross.append((c, w, s[0]))
                # over everything, but for Station Road, which the line dives under
                lo[m] = np.maximum(lo[m], G[int(c/STEP)] + 6.7)
        wet = [(c, 13.0, 'canal') for c in crossings(S, P, T['canal'])] + [(c, 9.0, 'burn') for c in crossings(S, P, T['burn'])]
        for c, w, _ in wet: m = np.abs(S - c) < w; lo[m] = np.maximum(lo[m], G[int(c/STEP)] + 3.4)
        flat = []; stops = []
        for nm, ln, q in STATIONS:
            if ln != name: continue
            i = at(q); k = int(TRAIN/2/STEP) + 3; flat.append((i-k, i+k)); stops.append((nm, i))
        if name == 'loop':
            hi[P[:,0] < -1e9] = 0
            m = (P[:,0] < 350) & (P[:,0] > 0) & (P[:,1] < -500); hi[m] = G[m] - 5.6; lo[m] = -30; hi[-3:] = G[-3:] - 5.2; lo[-6:] = -30          # in tunnel by the Docks and at Station Road
            m = (P[:,0] > 830) & (P[:,0] < 1330) & (P[:,1] < -540); lo[m] = np.maximum(lo[m], 9.5)    # the riverside viaduct
        if name == 'south':
            m = P[:,1] < -585; lo[m] = 15.0; L = res['loop']; j = int(np.argmin(np.hypot(L['P'][:,0]-P[-1,0], L['P'][:,1]-P[-1,1]))); fixed = [(n-1, L['Y'][j])]
        if name == 'depot':
            L = res['south']; j = int(np.argmin(np.hypot(L['P'][:,0]-P[-1,0], L['P'][:,1]-P[-1,1]))); fixed = [(n-1, L['Y'][j])]
        Y = profile(G, lo, hi, flat, fixed); d = Y - G
        # what carries it: 0 on the ground (bank or cutting), 1 a viaduct, 2 a bridge over a road or water, 3 in tunnel
        kind = np.zeros(n, int); kind[d > 5.2] = 1; kind[d < -6.6] = 3
        for c, w, _ in cross + wet: kind[(np.abs(S - c) < w + 2) & (kind != 3)] = 2
        if name == 'south': kind[P[:,1] < -560] = 2
        if name == 'loop':
            m = (P[:,1] < -540) & (P[:,0] > 640) & (kind != 3) & (kind != 2); kind[m] = 1
            kind[(P[:,0] < 352) & (P[:,0] > 0) & (P[:,1] < -500)] = 3; kind[-4:] = 3
        # no scraps: a bit of bank between two spans, or of viaduct in a bank, joins its neighbours
        def runs(k): e = np.flatnonzero(np.diff(k)) + 1; return list(zip(np.r_[0, e], np.r_[e, len(k)]))
        for a, b in runs(np.isin(kind, (1, 2)).astype(int)):
            if not kind[a] in (1, 2) and (b - a) * STEP < 40 and a > 0 and b < n and (kind[a:b] == 0).all(): kind[a:b] = 1
        res[name] = dict(S=S, P=P, G=G, Y=Y, kind=kind, stops=stops, cross=cross, wet=wet, runs=runs)
    return res

def earth(X, Z, H, lines, C, keep):
    """Banks and cuttings: the ground brought to the line where nothing else carries it, sloping off at about 1 in 2."""
    from scipy.spatial import cKDTree
    form = np.full(H.shape, np.nan); best = np.full(H.shape, 1e9)
    for l in lines.values():
        m = l['kind'] == 0
        if not m.any(): continue
        t = cKDTree(l['P'][m]); d, i = t.query(np.c_[X.ravel(), Z.ravel()], distance_upper_bound=40); ok = np.isfinite(d); q = np.where(ok)[0]; y = l['Y'][m][i[q]] - 0.66
        # between the points the line is straight: take off the half step
        d = np.sqrt(np.maximum(d[q] ** 2 - 1.3, 0)); b = best.ravel(); f = form.ravel(); w = d < b[q]; b[q[w]] = d[w]; f[q[w]] = y[w]
    # behind a tunnel mouth the ground closes over again
    for l in lines.values():
        k = l['kind']
        for i in range(1, len(k)):
            if (k[i] == 3) != (k[i-1] == 3):
                into = l['P'][i] - l['P'][i-1]; into = into / np.linalg.norm(into) * (1 if k[i] == 3 else -1); e = l['P'][i] + into * 3.0; a = (X - e[0]) * into[0] + (Z - e[1]) * into[1]; m = (a > 0) & (a < 45) & (np.abs((X - e[0]) * into[1] - (Z - e[1]) * into[0]) < 45); best[m] = 1e9
    r = np.maximum(best - 5.6, 0) * 0.5; near = best < 40; out = H.copy(); out[near] = np.clip(H[near], (form - r)[near], (form + r)[near])
    # in front of a station the bank is dug back, so its door is never below the ground outside
    for l in lines.values():
        for nm, i in l['stops']:
            if nm == 'Kirk Lane':
                # the platforms stand up on their own walls here: no bank in front of them, so the way in is level
                u = l['P'][i+1] - l['P'][i-1]; u = u / np.linalg.norm(u); a = np.abs((X - l['P'][i][0]) * u[0] + (Z - l['P'][i][1]) * u[1]); x = np.abs((X - l['P'][i][0]) * u[1] - (Z - l['P'][i][1]) * u[0]); m = (x > 6.6) & (x < 40) & (a < 48); t = np.clip((a - 33) / 14, 0, 1)
                near = m & (x < 12) & (a < 30); level = np.median(H[near]); lay = np.where(x < 20, level, level + (H - level) * np.clip((x - 20) / 10, 0, 1)); out[m] = np.minimum(out[m], (lay * (1 - t) + out * t)[m]); continue
            side = {'Burn Dene': 1, 'Hetton Heap': -1}.get(nm)
            if side is None: continue
            u = l['P'][i+1] - l['P'][i-1]; u = u / np.linalg.norm(u); a = (X - l['P'][i][0]) * u[0] + (Z - l['P'][i][1]) * u[1]; x = ((X - l['P'][i][0]) * u[1] - (Z - l['P'][i][1]) * u[0]) * side; most = l['Y'][i] + 0.80 + np.maximum(x - 20, 0) * 0.10 + np.maximum(np.abs(a) - 16, 0) * 0.3; m = (x > 5) & (x < 45) & (np.abs(a) < 30); out[m] = np.minimum(out[m], most[m])
    return out

def write(path, lines):
    o = ['# made by Tools/Town/land.py from netro.py. line <name> <colour>; p x z rail kind (0 ground 1 viaduct 2 bridge 3 tunnel); stop <step> <name>; under x z <name>']
    for n, l in lines.items():
        o.append('line %s %s' % (n, LINES[n]['colour'])); o += ['p %.2f %.2f %.3f %d' % (*p, y, k) for p, y, k in zip(l['P'], l['Y'], l['kind'])]; o += ['stop %d %s' % (i, nm) for nm, i in l['stops']]
    o += ['under %.1f %.1f %s' % (x, z, n) for n, x, z in UNDER]; open(path, 'w').write('\n'.join(o) + '\n')
