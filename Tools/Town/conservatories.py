"""Where a conservatory can really go (Leeko, 1 January 2027, 16:16: "some are covering doors and windows and drainpipes ... it doesnt look convincing that it was built as part of the extensions of the houses"). For every one the plan asks for:
the back wall of that house is read from its own model; a door or a window under it has to be wholly inside or well clear, a pipe is never inside, it stays under the sills upstairs, on one side of a party wall, inside its own fence and off
everything else in the garden; and there has to be a door into it. The widest that fits, in four widths. Where nothing fits there isn't one.
python3 Tools/Town/conservatories.py -> Resources/World/conservatories.txt: where the plan had it | where it stands | which way | which (Town/Renewed.cs)"""
import sys, os, struct, collections, math, random
import numpy as np
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H); import plan
from shapely.geometry import Polygon, LineString, Point
from shapely.strtree import STRtree
R = os.path.join(H, '../../Assets/HardGraft/Resources/'); HALF = {'s': 1.30, 'm': 1.50, 'l': 1.75, 'x': 2.15}; DEEP = 1.55; WALL = .30; TOP = 3.02
win = collections.defaultdict(list)
for l in open(R + 'World/windows.txt'):
    f = l.split()
    if len(f) >= 9 and f[1] == 'b': win[f[0]].append(tuple(map(float, f[3:9])))
def load(id):
    b = open(f'{R}Rebuilt/{id}.bytes', 'rb').read(); n = struct.unpack_from('<i', b, 8)[0]; P = np.frombuffer(b, '<f4', n * 3, 24).reshape(n, 3); N = np.frombuffer(b, '<f4', n * 3, 24 + 12 * n).reshape(n, 3); o = 24 + n * 52 + 4; c = struct.unpack_from('<i', b, o)[0]; I = np.frombuffer(b, '<u4' if n > 65000 else '<u2', c, o + 4).reshape(-1, 3); i = b.rfind(b'DOOR'); D = []
    for j in range(struct.unpack_from('<i', b, i + 4)[0]): q = i + 8 + 69 * j; v = struct.unpack_from('<11f', b, q + 1); D.append((chr(b[q]), np.array(v[:3]), np.array(v[3:6]), np.array(v[6:9]), v[9], v[10]))
    return P, N, I, D
def read(id):
    """the back wall: its plane, the doors and windows in it, and what sticks out of it that isn't theirs"""
    P, N, I, D = load(id); T = P[I]; n = N[I].mean(1); flat = n[:, 2] < -.95; z = T[:, :, 2].mean(1); y0, y1 = T[:, :, 1].min(1), T[:, :, 1].max(1); x0, x1 = T[:, :, 0].min(1), T[:, :, 0].max(1); area = (x1 - x0) * (y1 - y0)
    doors = []
    for k, h, a, o, w, hh in D:
        if k in 'bs' and o[2] < -.9: e = h + a * w; doors.append((min(h[0], e[0]), h[1], max(h[0], e[0]), h[1] + hh, h[2]))
    wins = [(q[0], q[1], q[2], q[3], -q[4]) for q in win.get(id.split('~')[0], [])]
    def plane(a, b):   # the brick there, by far the most of what faces back between these
        m = flat & (x1 > a) & (x0 < b) & (y0 < 2.6) & (y1 > .5) & (area > .02)
        if not m.any(): return None
        c = collections.Counter()
        for zz, aa, l, r in zip(z[m], area[m], x0[m], x1[m]): c[round(float(zz) * 50) / 50] += float(aa) * min(1, max(0, min(r, b) - max(l, a)) / max(.01, r - l))
        return c.most_common(1)[0][0]
    return P, T, doors, wins, plane, (x0, x1, y0, y1)
def clutter(w, zp):
    """spans of the wall with something on them: pipes, boxes, a side wall, an offshoot"""
    P, T, doors, wins, plane, (x0, x1, y0, y1) = w; out = T[:, :, 2].min(1) < zp - .035; low = (y1 > .45) & (y0 < 2.95); m = out & low; S = []
    for a, b, l, h in zip(x0[m], x1[m], y0[m], y1[m]):
        if any(a > q[0] - .22 and b < q[2] + .22 for q in doors + [q for q in wins if q[1] < 2.6]): continue
        if l > 2.5 and b - a > 1.5: continue    # a string course
        S.append((float(a), float(b)))
    S.sort(); J = []
    for a, b in S:
        if J and a < J[-1][1] + .02: J[-1][1] = max(J[-1][1], b)
        else: J.append([a, b])
    return J
sys.path.insert(0, os.path.join(H, '../Buildings')); import houses
def slots(id):
    """where it goes on this house, both halves of a pair: houses.py has moved the pipes for it (the model with a c on the end)"""
    if id not in houses.CONS or id == 'ns011' or not os.path.exists(f'{R}Rebuilt/{id}c.bytes'): return []
    code, c, two = houses.CONS[id][:3]; h = houses.CONS_HALF[code]; out = []
    for cc in ((c, -c) if two else (c,)):
        w = read(id + 'c'); zp = w[4](cc - h, cc + h); way = [q for q in w[2] if cc - h < q[0] and q[2] < cc + h]; stuck = [q for q in clutter(w, zp) if q[1] > cc - h - .04 and q[0] < cc + h + .04]; (way and not stuck) or print('  !', id, cc, 'doors', len(way), 'in the way', [[round(v, 2) for v in q] for q in stuck]); way and out.append((code + (' any ' if all(2.15 + .67 * (1 - max(abs(q[0] - cc), abs(q[2] - cc)) / h) > q[3] + .12 for q in list(w[2]) + [(v[0], v[1], v[2], v[3]) for v in w[3] if v[1] < 2.6] if q[0] > cc - h and q[2] < cc + h) else ' lean ') + str((lambda P: P.get('rear', P['brick']))(houses.whole_(id + 'c'))), cc, zp))
    return out
CACHE = {}
def fits(id):
    if id not in CACHE: CACHE[id] = slots(id)
    return CACHE[id]
if __name__ == '__main__':
    d = plan.Plan(); nm = lambda m, L: L[m] if isinstance(m, int) else m; fr = plan.fr
    plots = [p for p in d.plots if p.house[0] < 9e4]; B = [LineString([b.a, b.b]).buffer(.06) for b in d.bounds if b.a[0] < 9e4 and plan.dist(b.a, b.b) > .1]; feet = [Polygon(d.foot(p)) for p in plots]; Bt, Ft = STRtree(B), STRtree(feet); import re
    big = {'ns013': 3.0, 'ns014': 2.7, 'ylw717hs': 1.1, 'bwgnb53a': 1.6, 'ty54wk9o': 1.7}; stuff = [(nm(i.m, d.names), i.p) for i in d.items if i.p[0] < 9e4 and nm(i.m, d.names) != 'ns017']; St = STRtree([Point(p).buffer(big.get(m, .35 if m.startswith('made') or m.startswith('bin') else .5)) for m, p in stuff])
    L = []; n = collections.Counter(); why = collections.Counter(); used = set()
    def stand(p):
        """the places on this house that are clear, or why not"""
        id = nm(p.model, d.models); pf, pr = fr(p.yaw); ok = []; seen = 'not a house that has one'
        for code, c, zp in fits(id):
            z = zp - DEEP; at = (p.house[0] + pr[0] * c + pf[0] * z, p.house[1] + pr[1] * c + pf[1] * z); h = HALF[code[0]] + .10; q = [(at[0] + pr[0] * x + pf[0] * zz, at[1] + pr[1] * x + pf[1] * zz) for x, zz in ((-h, DEEP - .1), (h, DEEP - .1), (h, -DEEP - .7), (-h, -DEEP - .7))]; g = Polygon(q); cx = Point(at)
            if not Polygon(p.q).buffer(.05).contains(g): seen = 'over the edge of the plot'; continue
            if any(B[j].intersects(g) for j in Bt.query(g)): seen = 'a fence in the way'; continue
            if any(feet[j].intersection(g).area > .5 for j in Ft.query(g) if plots[j] is not p and plan.dist(plots[j].house, p.house) > .3): seen = 'next door in the way'; continue
            hit = [stuff[j] for j in St.query(g) if St.geometries[j].intersects(g)]
            if any(m in big or m.startswith('nt') for m, _ in hit): seen = 'a garage, a shed or a tree in the way'; continue
            ok.append((code, at, [q for _, q in hit]))
        return ok, seen
    spare = collections.defaultdict(list)
    for p in plots:
        if nm(p.model, d.models) in houses.CONS: spare[p.street].append(p)
    for it in d.items:
        if nm(it.m, d.names) != 'ns017' or it.p[0] > 9e4: continue
        f, r = fr(it.yaw); own = min(plots, key=lambda p: plan.dist(p.house, (it.p[0] - f[0] * 3, it.p[1] - f[1] * 3))); rnd = random.Random(f'{it.p[0]:.1f}{it.p[1]:.1f}'); got = None
        # Its own house first; then somebody else's on the same street; then anybody's near by.
        near = sorted((p for p in spare[own.street] if p is not own), key=lambda p: plan.dist(p.house, it.p)); far = sorted((p for l in spare.values() for p in l if p.street != own.street and plan.dist(p.house, it.p) < 260), key=lambda p: plan.dist(p.house, it.p)); first = None
        for p in [own] + near + far[:60]:
            if p.id in used: continue
            ok, seen = stand(p); first = first or seen
            if ok: got = (p, ok[0]); break
        if not got: n['none'] += 1; why[first] += 1; L.append(f'{it.p[0]:.2f},{it.p[1]:.2f} | none'); continue
        p, (code, at, off) = got; [used.add(q.id) for q in plots if plan.dist(q.house, p.house) < .3]; n[code[:-2].strip()] += 1; n['its own house' if p is own else 'moved'] += 1; L.append(f'{it.p[0]:.2f},{it.p[1]:.2f} | {at[0]:.3f},{at[1]:.3f} | {(p.yaw + 180) % 360:.1f} | {code} | {p.house[0]:.3f},{p.house[1]:.3f} | ' + ' '.join(f'{q[0]:.2f},{q[1]:.2f}' for q in off))
    print(dict(n), dict(why)); open(R + 'World/conservatories.txt', 'w').write('# Written by Tools/Town/conservatories.py: where the plan had it | where it stands | which way it faces | width s 2.6, m 3.0, l 3.5, x 4.3 m, whether a hipped roof clears the doors and windows or only a lean-to does, and the brick | the house | what it pushes out of the way\n' + '\n'.join(L) + '\n')
