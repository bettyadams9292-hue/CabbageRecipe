"""Every car park in town laid out again the way a British one is (Leeko, 1 January 2027, 14:28 and 14:31: "far too big and doesn't resemble a UK car park"; "no UK car park road markings are ever laid out diagonally"): bays 2.5 by
4.8 square to a 6 metre aisle, rows square to the street or the wall beside them, the spaces by the way in kept wide, an island with a tree in every so many, a ticket machine, a way in and a way through on foot. None holds more
than a town one would. What was spare tarmac is what you'd find behind a street instead: lock-ups, allotments, a ball court, swings, somebody's yard, a bit of green.
python3 Tools/Town/carparks.py [pictures] -> Resources/World/carparks.txt, in homesteads.txt's words, read after corrections.txt (Town/Homesteads.cs Later, plan.py). Sizes: DfT Manual for Streets, Herefordshire and Surrey parking guides."""
import heapq, math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
H_ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H_); import plan
W = os.path.join(H_, '../../Assets/HardGraft/Resources/World/'); d = plan.Plan(corrections=W + 'corrections.txt', carparks=False); K = d.kinds.index; dist, fr = plan.dist, plan.fr; OUT, WIPE, LAND = [], set(), {}
n2 = lambda p: f'{p[0]:.2f},{p[1]:.2f}'; P_ = lambda *q: ' '.join(n2(p) for p in q)
def out(*f): OUT.append(' | '.join(str(x) for x in f))
S = .5   # the squares it thinks in, metres
SHRUB = ['ns126', 'ns127', 'ns128', 'ns129', 'ns131', 'ns132', 'lfdzx988']; TREE = ['ntbirch1', 'ntrowan1', 'nthawthorn1', 'ntplum1', 'ntbirch2', 'ntlime2', 'ntsycamore1']
DRIVEN = ('motors.', 'shop.petrol', 'bus.depot', 'park.decks', 'shop.super', 'fire.station', 'tools.c')   # these want a way in for a vehicle
# what each of the big ones becomes, in the order it's fitted: (what, along, across), metres; the rest are one car park each, as big as fits
CP = lambda n, m=2: ('cp', (6.5 if m == 1 else 12.6) + 2.5 * n + 1, 16.6 if m == 1 else 32.2, n, m)
SITES = {(-471, -137): ('leisure', [CP(11), ('allot', 44, 27), ('garages', 31, 17.5), ('play', 21, 15), ('allot', 24, 20), ('garages', 19, 17.5)]),
         (74, 245): ('saltmere', [CP(10), ('allot', 40, 30), ('court', 27, 17), ('garages', 31, 17.5), ('allot', 24, 20), ('garages', 19, 17.5)]),
         (662, -238): ('harrow', [CP(9), CP(8), ('yard', 32, 22), ('court', 27, 17), ('garages', 31, 17.5), ('yard', 24, 18), ('garages', 31, 17.5), ('garages', 19, 17.5)]),
         (113, -436): ('market', [CP(11), ('yard', 30, 22), ('garages', 31, 17.5), ('court', 27, 17), ('play', 21, 15), ('garages', 19, 17.5)]),
         (802, -61): ('super', [CP(15), CP(8, 1), ('garages', 19, 17.5)]),
         (505, -413): ('chance', [CP(9), CP(8, 1), ('garages', 19, 17.5), ('garages', 19, 17.5)]),
         (240, -541): ('canal', [CP(10), ('court', 27, 17), ('garages', 31, 17.5), ('yard', 24, 18), ('play', 21, 15), ('garages', 19, 17.5)]),
         (645, -376): ('neon', [CP(9), ('garages', 31, 17.5), CP(7, 1), ('garages', 19, 17.5)]),
         (331, -457): ('ropery', [CP(10), ('court', 27, 17), ('garages', 31, 17.5), CP(6, 1), ('garages', 19, 17.5)])}
def pubs():
    q = []
    for l in open(W + 'grounds.txt'):
        f = [x.strip() for x in l.split('|')]
        if f[0] == 'clear': q.append([tuple(float(v) for v in p.split(',')) for p in f[1].split()])
    return q
LIES = {'canal': 4, 'neon': 86, 'super': 87}   # where two ways of lying meet, the one the street has
PUBS = pubs(); lab, N = nd.label(d.land == K('carpark'))

class Site:
    def __init__(s, k):
        js, is_ = np.nonzero(lab == k); s.k = k; s.c = (is_.mean() + d.gx + .5, js.mean() + d.gz + .5); s.area = len(js); s.key = min(SITES, key=lambda q: dist(q, s.c)); s.big = dist(s.key, s.c) < 12; s.rnd = random.Random(f'{s.c[0]:.0f},{s.c[1]:.0f}'); pts = np.c_[is_ + d.gx + .5, js + d.gz + .5]
        # which way it lies: with the longest of what's beside it
        H = np.zeros(90); near = lambda p: np.min(np.hypot(*(pts[::7] - p).T)) < 11
        segs = [(a, b, 1.) for p in d.plots if abs(p.house[0] - s.c[0]) < 150 and abs(p.house[1] - s.c[1]) < 150 for a, b in zip(p.q, p.q[1:] + p.q[:1])] + [(a, b, 1.6) for t in d.streets for a, b in zip(t.pts, t.pts[1:]) if min(a[0], b[0]) < s.c[0] + 150 and max(a[0], b[0]) > s.c[0] - 150 and min(a[1], b[1]) < s.c[1] + 150 and max(a[1], b[1]) > s.c[1] - 150]
        for a, b, w in segs:
            n = max(1, int(dist(a, b) / 6)); th = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])) % 90
            for i in range(n):
                if near(plan.lerp(a, b, (i + .5) / n)): H[int(round(th)) % 90] += w * dist(a, b) / n
        H = sum(np.roll(H, r) * (3 - abs(r)) for r in (-2, -1, 0, 1, 2)); th = math.radians(LIES.get(SITES[s.key][0], int(H.argmax())) if s.big else int(H.argmax())); s.u = (math.cos(th), math.sin(th)); s.v = (-s.u[1], s.u[0]); s.th = math.degrees(th)
        loc = np.c_[(pts - s.c) @ s.u, (pts - s.c) @ s.v]; m = 42; s.o = loc.min(0) - m; s.nx, s.nz = (np.ceil((loc.max(0) + m - s.o) / S)).astype(int); X, Z = np.meshgrid((np.arange(s.nx) + .5) * S + s.o[0], (np.arange(s.nz) + .5) * S + s.o[1]); s.wx, s.wz = s.c[0] + s.u[0] * X + s.v[0] * Z, s.c[1] + s.u[1] * X + s.v[1] * Z
        I, J = np.clip((s.wx - d.gx).astype(int), 0, d.gw - 1), np.clip((s.wz - d.gz).astype(int), 0, d.gh - 1); kind = d.land[J, I]; s.comp = lab[J, I] == k
        box = (s.c[0] - 190, s.c[0] + 190, s.c[1] - 190, s.c[1] + 190); IN = lambda p: box[0] < p[0] < box[1] and box[2] < p[1] < box[3]
        s.plot = s.draw([p.q for p in d.plots if not p.fixed and IN(p.house)]); s.fixed = [p for p in d.plots if p.fixed and IN(p.house)]; s.feet = s.draw([d.foot(p) for p in d.plots if IN(p.house)]); s.pub = s.draw(PUBS); R = [t for t in d.streets if any(IN(p) for p in t.pts)]
        s.road = s.lines([(t.pts, t.w + 2 * t.fw) for t in R]); heads = [n.p for n in d.nodes if n.kind == 1 and IN(n.p)]
        for p in heads: s.road |= np.hypot(s.wx - p[0], s.wz - p[1]) < 9.3
        s.game = kind == K('game'); wet = s.lines([(d.canal, 24), (d.burn, 14), (d.rail, 16)]) | np.isin(kind, [K(q) for q in ('water', 'rail', 'school', 'cemetery', 'pitch', 'allotments', 'churchyard')])
        s.hard = s.plot | s.pub | s.game | wet | s.grow(s.feet, .5); s.free = s.comp & ~s.grow(s.plot, .7) & ~s.pub & ~s.road & ~s.grow(s.feet, .3) & ~s.game; s.free = nd.binary_opening(s.free, np.ones((3, 3)))
        s.used = np.zeros_like(s.free); s.cars = np.zeros_like(s.free); s.front = np.zeros_like(s.free); s.log = []
    def grow(s, m, r): return nd.distance_transform_edt(~m) * S <= r if m.any() else m
    def px(s, p): x, z = p[0] - s.c[0], p[1] - s.c[1]; return ((x * s.u[0] + z * s.u[1] - s.o[0]) / S, (x * s.v[0] + z * s.v[1] - s.o[1]) / S)
    def W(s, a, b): x, z = a * S + s.o[0], b * S + s.o[1]; return (s.c[0] + s.u[0] * x + s.v[0] * z, s.c[1] + s.u[1] * x + s.v[1] * z)
    def draw(s, polys):
        im = Image.new('L', (int(s.nx), int(s.nz)), 0); D = ImageDraw.Draw(im); [D.polygon([s.px(p) for p in q], fill=1) for q in polys]; return np.array(im) > 0
    def lines(s, ls):
        im = Image.new('L', (int(s.nx), int(s.nz)), 0); D = ImageDraw.Draw(im); [D.line([s.px(p) for p in l], fill=1, width=int(round(w / S)), joint='curve') for l, w in ls if len(l) > 1]; return np.array(im) > 0
    def spots(s, free, a, b):
        """top corners of every a by b (squares) rectangle that's all free"""
        I = np.pad(free.astype(np.int32).cumsum(0).cumsum(1), ((1, 0), (1, 0))); t = I[b:, a:] - I[:-b, a:] - I[b:, :-a] + I[:-b, :-a]; return np.argwhere(t == a * b)
    def route(s, starts, goal, w, reach=90, bad=None):
        """the shortest way w wide, square to the place, from any of (row, col, dir) to the goal; fewest turns"""
        q = int(1 / S); block = s.hard | s.used if bad is None else bad; r = w / 2; dt = nd.distance_transform_edt(~block) * S; ok = dt >= r - .3; DIR = ((0, 1), (1, 0), (0, -1), (-1, 0)); best = {}; H = [(0, j, i, k, None) for j, i, k in starts]; heapq.heapify(H); back = {}
        while H:
            c, j, i, k, fr_ = heapq.heappop(H)
            if (j, i, k) in back: continue
            back[j, i, k] = fr_
            if goal[j, i]:
                P = []; t = (j, i, k)
                while t: P.append(t); t = back[t]
                return P[::-1]
            if c > reach / S: return None
            for n in range(4):
                if (n - k) % 4 == 2: continue
                a, b = j + DIR[n][0], i + DIR[n][1]
                if 0 <= a < s.nz and 0 <= b < s.nx and (ok[a, b] or c < 3 and not s.hard[a, b]) and (a, b, n) not in back: heapq.heappush(H, (c + 1 + (9 if n != k else 0), a, b, n, (j, i, k)))
        return None
    def strip(s, P, w, m, kind='carpark', drop=True):
        """lay a way along a route"""
        pts = [P[0]] + [b for a, b, c in zip(P, P[1:], P[2:]) if b[2] != c[2] ] + [P[-1]]; h = w / 2 / S; cells = np.zeros_like(s.used); C = [(p[1] + .5, p[0] + .5) for p in pts]
        for n, (a, b) in enumerate(zip(C, C[1:])):
            if a == b: continue
            x0, x1, z0, z1 = min(a[0], b[0]), max(a[0], b[0]), min(a[1], b[1]), max(a[1], b[1])
            if x1 - x0 > z1 - z0: z0 -= h; z1 += h; x0 -= h if n or a[0] > b[0] and n else 0; x1 += h if n < len(C) - 2 else 0
            else: x0 -= h; x1 += h; z0 -= h if n else 0; z1 += h if n < len(C) - 2 else 0
            s.surf(m, x0, z0, x1, z1); cells[max(0, int(z0)):int(z1) + 1, max(0, int(x0)):int(x1) + 1] = True
        cells &= ~s.road; s.used |= cells; s.cars |= cells if w > 3 else False; s.put(cells, kind); s.wipe(cells); e = P[-1]; drop and out('drop', n2(s.W(e[1] + .5, e[0] + .5)), f'{w:.1f}'); return cells
    def surf(s, m, x0, z0, x1, z1, top=1): out('surf', m, top, P_(s.W(x0, z0), s.W(x1, z0), s.W(x1, z1), s.W(x0, z1)))
    def cells(s, m): return {(int(z - d.gz), int(x - d.gx)) for x, z in zip(s.wx[m], s.wz[m])}
    def put(s, m, kind): [LAND.__setitem__(c, kind) for c in s.cells(m)]
    def wipe(s, m): WIPE.update(s.cells(m))

class Box:
    """a rectangle of ground with its own way round: x along from -L/2, z across from -D/2, metres; turned by quarter turns"""
    def __init__(b, s, j, i, a, c, t): b.s, b.t = s, t; b.m = ((i + a / 2), (j + c / 2)); b.L, b.D = ((a, c) if t % 2 == 0 else (c, a)); b.L *= S; b.D *= S; b.rc = (j, i, a, c)
    def g(b, x, z): t = b.t; x, z = ((x, z), (-z, x), (-x, -z), (z, -x))[t]; return b.m[0] + x / S, b.m[1] + z / S
    def at(b, x, z): return b.s.W(*b.g(x, z))
    def yaw(b, x, z):   # the way a thing faces that looks along (x, z) here
        p, q = b.at(0, 0), b.at(x, z); return math.degrees(math.atan2(q[0] - p[0], q[1] - p[1])) % 360
    def surf(b, m, x0, z0, x1, z1, top=1): out('surf', m, top, P_(b.at(x0, z0), b.at(x1, z0), b.at(x1, z1), b.at(x0, z1)))
    def quad(b, m, *q, top=3): out('surf', m, top, P_(*[b.at(*p) for p in q]))
    def item(b, m, x, z, y=0., k=1.): out('item', m, n2(b.at(x, z)), f'{(b.yaw(0, 1) + y) % 360:.0f}', f'{k:.2f}')
    def stand(b, m, x, z, y=0., up=0., k=1.): out('stand', m, n2(b.at(x, z)), f'{(b.yaw(0, 1) + y) % 360:.1f}', f'{up:.2f}', f'{k:.2f}')
    def bound(b, k, h, p, q): math.dist(p, q) > .3 and out('bound', k, f'{h:.2f}', n2(b.at(*p)), n2(b.at(*q)))
    def ring(b, k, h, gaps, e=.15):
        """something round the edge, with gaps (side, from, to): side 0 the near end, 1 the far end, 2 and 3 the near and far sides"""
        x, z = b.L / 2 - e, b.D / 2 - e
        for side, (p, q) in enumerate((((-x, -z), (-x, z)), ((x, -z), (x, z)), ((-x, -z), (x, -z)), ((-x, z), (x, z)))):
            L = math.dist(p, q); lo = (-z if side < 2 else -x); g = sorted((a - lo, c - lo) for t, a, c in gaps if t == side); at = 0; f = lambda u: (p[0] + (q[0] - p[0]) * u / L, p[1] + (q[1] - p[1]) * u / L)
            for a, c in g + [(L, L)]:
                if a - at > .4: b.bound(k, h, f(max(0, at)), f(min(L, a)))
                at = max(at, c)
    def mask(b): m = np.zeros_like(b.s.used); j, i, a, c = b.rc; m[j:j + c, i:i + a] = True; return m

def doorway(b, ins):
    """squares to start a way out from: ins = (x, z, side) in the box's own metres"""
    o = []
    for x, z, side in ins:
        gx, gz = b.g(x, z); q = b.g(*{0: (x - 1, z), 1: (x + 1, z), 2: (x, z - 1), 3: (x, z + 1)}[side]); dx, dz = q[0] - gx, q[1] - gz; k = (0 if dx > 0 else 2) if abs(dx) > abs(dz) else (1 if dz > 0 else 3); o.append((int(gz + np.sign(dz) * (abs(dz) > 1) * 1), int(gx + np.sign(dx) * (abs(dx) > 1) * 1), k))
    return o

def lines(b, *q, w=.10):
    for x0, z0, x1, z1 in q: a, c = (w / 2, 0) if abs(x1 - x0) < .01 else (0, w / 2); b.quad('line', (x0 - a, z0 - c), (x1 + a, z0 - c), (x1 + a, z1 + c), (x0 - a, z1 + c))
def chair(b, x, z, f):
    """the wheelchair on the floor of a blue badge bay, cut out of straight strips as the stencil is"""
    k = 1.25; seg = lambda p, q, w=.11: (lambda l, n: b.quad('line', *[(x + f * a * k, z + f * c * k) for a, c in ((p[0] + n[0], p[1] + n[1]), (q[0] + n[0], q[1] + n[1]), (q[0] - n[0], q[1] - n[1]), (p[0] - n[0], p[1] - n[1]))]))(math.dist(p, q), (-(q[1] - p[1]) / math.dist(p, q) * w / 2, (q[0] - p[0]) / math.dist(p, q) * w / 2))
    R = [(-.02 + .34 * math.cos(t), -.28 + .34 * math.sin(t)) for t in np.radians(np.arange(75, 361, 32))]; [seg(p, q, .09) for p, q in zip(R, R[1:])]; seg((-.05, .42), (-.01, -.02), .14); seg((-.03, .18), (.24, .18), .09); seg((-.03, .0), (.28, .0), .12); seg((.27, .04), (.38, -.42), .12); seg((.36, -.42), (.50, -.38), .09); b.quad('line', *[(x + f * (-.06 + .10 * math.cos(t)) * k, z + f * (.60 + .10 * math.sin(t)) * k) for t in np.radians((45, 135, 225, 315))])
def arrow(b, x, z, f):
    b.quad('line', (x - .85 * f, z - .075), (x + .35 * f, z - .075), (x + .35 * f, z + .075), (x - .85 * f, z + .075)); b.quad('line', (x + .35 * f, z - .26), (x + .95 * f, z - .01), (x + .95 * f, z + .01), (x + .35 * f, z + .26))

def carpark(s, n, m, L, D, tight=False):
    """n spaces to a row and two rows to an aisle, m aisles; the best place for it is by a road, tucked into a corner"""
    a, c = int(round(L / S)), int(round(D / S)); far = nd.distance_transform_edt(~s.road) * S; best = []; wall = s.hard | s.road | s.used
    for t in (0, 1):
        A, C = (a, c) if t == 0 else (c, a); q = s.spots(s.free & ~s.used, A, C)
        if not len(q): continue
        q = q[::max(1, len(q) // 260)]
        for j, i in q: edge = np.r_[wall[max(0, j - 3), i:i + A], wall[min(s.nz - 1, j + C + 2), i:i + A], wall[j:j + C, max(0, i - 3)], wall[j:j + C, min(s.nx - 1, i + A + 2)]].mean(); best.append((far[j:j + C, i:i + A].min() * .7 - edge * 26, j, i, A, C, t))
    best.sort(); done = None
    for sc, j, i, A, C, t in best[:: max(1, len(best) // 60)][:60]:
        for tt in (t, t + 2):
            b = Box(s, j, i, A, C, tt); ins = [(-b.L / 2, 0, 0), (-b.L / 2 + 3.4, -b.D / 2, 2), (-b.L / 2 + 3.4, b.D / 2, 3)]; bad = s.hard | s.used | b.mask(); P = s.route(doorway(b, ins), s.road, 5.6, 60, bad)
            if P and (done is None or len(P) * S + sc < done[0]): done = (len(P) * S + sc, b, P, ins)
    if not done: return False
    _, b, P, ins = done; r = s.rnd; x0, x1, z1 = -b.L / 2, b.L / 2, b.D / 2; st = (P[0][1], P[0][0]); way = min(ins, key=lambda q: math.dist(b.g(q[0], q[1]), st)); M = b.mask(); s.put(M, 'carpark'); s.wipe(M); s.used |= s.grow(M, .6); s.cars |= M; s.strip(P, 5.6, 'tarmac'); b.surf('tarmac', x0, -z1, x1, z1)
    out_ = x0 + 6.6; rows = [(-z1 + .4, 1), (z1 - .4, -1)] if m == 1 else [(-z1 + .4, 1), (0, -1), (0, 1), (z1 - .4, -1)]; total = taken = 0
    for k, (zz, f) in enumerate(rows):
        ze = zz + f * 4.8; isl = {r.randrange(4, max(5, n - 2))} if n >= 8 else set(); isl |= {n - 1} if m == 2 and k in (1, 2) else set(); wide = k == (1 if m == 2 else 0); i = 0
        if wide:   # the ones by the way in: two, with room to get a chair out between them
            lines(b, *[(out_ + q, zz, out_ + q, ze) for q in (0, 2.5, 3.75, 6.25, 7.5)], (out_, ze, out_ + 7.5, ze)); [chair(b, out_ + q, (zz + ze) / 2, -f) for q in (1.25, 5.0)]; i = 3; r.random() < .6 and out('car', n2(b.at(out_ + 1.25, (zz + ze) / 2)), f'{b.yaw(0, -f):.1f}', r.randrange(997), 1); total += 2; isl = {q for q in isl if q > 3}
        prev = wide or None
        for q in range(i, n + 1):
            solid = q in isl
            if not (q in isl and q - 1 in isl): lines(b, (out_ + 2.5 * q, zz, out_ + 2.5 * q, ze))
            if q == n: break
            if solid:
                x = out_ + 2.5 * q; b.surf('block', x + .12, min(zz, ze) + .05, x + 2.38, max(zz, ze) - .05, 2); b.surf('soil', x + .34, min(zz, ze) + .28, x + 2.16, max(zz, ze) - .28, 3); b.item(r.choice(TREE[:6]), x + 1.25, (zz + ze) / 2 + r.uniform(-.5, .5), r.random() * 360, r.uniform(.5, .72)); [b.item(r.choice(SHRUB), x + 1.25 + r.uniform(-.45, .45), zz + f * o, r.random() * 360, r.uniform(.5, .8)) for o in (.9, 1.7, 3.3, 4.1)]; continue
            total += 1
            if r.random() < .64: taken += 1; out('car', n2(b.at(out_ + 2.5 * q + 1.25 + r.uniform(-.14, .14), (zz + ze) / 2 + r.uniform(-.22, .22))), f'{b.yaw(0, f if r.random() < .28 else -f) + r.uniform(-1.6, 1.6):.1f}', r.randrange(997), 1 if r.random() < .93 else 3)
        lines(b, (out_ if not wide else out_ + 7.5, zz, out_ + 2.5 * n, zz)) if m == 2 and k == 1 else None
    for zc in ([0] if m == 1 else [-z1 / 2, z1 / 2]): [arrow(b, out_ + 2.5 * n * q, zc + o, f) for q in (.22, .72) for o, f in ((-1.5, 1), (1.5, -1))]
    # what's round it, the way in, and what's stood by it
    gap = (way[2], (way[1] if way[2] == 0 else way[0]) - 3.0, (way[1] if way[2] == 0 else way[0]) + 3.0); foot = (1, -1.1, 1.1) if m == 2 else (1, -1.0, 1.0); k, h = r.choice((('knee', .45), ('hedge', 1.1), ('lowwall', .8), ('rail', 1.0), ('dwarf', .7))); 
    # nothing between it and a building it's there for: that side's open, with a way over to the doors
    G = lambda x, z: (lambda q: bool(s.front[min(s.nz - 1, max(0, int(q[1]))), min(s.nx - 1, max(0, int(q[0])))]))(b.g(x, z)); open_ = []
    for side, L2, f2 in ((0, b.D, lambda u, o: (x0 - o, u)), (1, b.D, lambda u, o: (x1 + o, u)), (2, b.L, lambda u, o: (u, -z1 - o)), (3, b.L, lambda u, o: (u, z1 + o))):
        if np.mean([any(G(*f2(-L2 / 2 + L2 * (i + .5) / 24, o)) for o in (1.0, 2.0, 3.0)) for i in range(24)]) < .45: continue
        open_.append((side, -99, 99)); s.log.append('open to the building')
        for i in range(5):   # a zebra over the first of the tarmac, in line with the cross aisle
            u = (x0 + 3.3) if side > 1 else 0.; c_ = -1.6 + .8 * i; p = [f2(u + c_ - .22, -.35), f2(u + c_ + .22, -.35), f2(u + c_ + .22, -3.0), f2(u + c_ - .22, -3.0)]; b.quad('line', *p)
    b.ring(k, h, [gap, foot] + open_); zs = 1 if way[1] <= 0 else -1
    b.surf('flags', x0 + .4, zs * (z1 - .3) - (1.9 if zs > 0 else 0), x0 + 5.9, zs * (z1 - .3) + (0 if zs > 0 else 1.9), 2)
    b.stand('cp_pay', x0 + 1.3, zs * (z1 - .75), 180 if zs > 0 else 0); b.stand('cp_tariff', x0 + 2.5, zs * (z1 - .55), 180 if zs > 0 else 0); [b.stand('cp_bank_' + 'abc'[q], x0 + 1.0 + 0, -zs * (z1 - 1.3 - 1.75 * q), 90) for q in range(3)] if way[2] != 0 or m == 2 else None; b.item('8xtsc6yc', x0 + 3.6, zs * (z1 - .7)); b.item('made.cycles', x0 + 4.9, zs * (z1 - 1.0), 90)
    q = {0: (x0 - .5, way[1] + 3.5), 2: (way[0] + 3.5, -z1 - .5), 3: (way[0] + 3.5, z1 + .5)}[way[2]]; b.item('made.sign.uk.3', *q, {0: 270, 2: 180, 3: 0}[way[2]]); q = {0: (x0 + .9, way[1]), 2: (way[0], -z1 + .9), 3: (way[0], z1 - .9)}[way[2]]; b.stand('cp_height', *q, {0: 90, 2: 0, 3: 180}[way[2]])
    for q in range(int(b.L / 19) + 1):
        x = x0 + 6.3 + 17.5 * q
        for zz in ((-z1 + .2, z1 - .2) if m == 1 else (-z1 + .2, z1 - .2)):
            if x < x1 - 1 and not (gap[0] in (2, 3) and gap[1] - .6 < x < gap[2] + .6): p, q_ = b.at(0, 0), b.at(0, -1 if zz > 0 else 1); out('lamp', n2(b.at(x, zz)), f'{q_[0] - p[0]:.2f},{q_[1] - p[1]:.2f}', 0)
    Q = s.route(doorway(b, [(x1, 0, 1)]), s.road & ~s.grow(np.array([[False]]), 0) if False else s.road, 1.9, 45, s.hard | s.used | M); Q and s.strip(Q, 1.9, 'flags', 'green', False); s.log.append(f'car park {total} spaces, in {len(P) * S:.0f} m'); return True

def place(s, L, D, width, access, score):
    a, c = int(round(L / S)), int(round(D / S)); best = []; wall = s.hard | s.used
    for t in (0, 1):
        A, C = (a, c) if t == 0 else (c, a); q = s.spots(s.free & ~s.used, A, C)
        if not len(q): continue
        for j, i in q[::max(1, len(q) // 200)]: edge = np.r_[wall[max(0, j - 3), i:i + A], wall[min(s.nz - 1, j + C + 2), i:i + A], wall[j:j + C, max(0, i - 3)], wall[j:j + C, min(s.nx - 1, i + A + 2)]].mean(); best.append((-edge, j, i, A, C, t))
    best.sort(); done = None
    for e, j, i, A, C, t in best[:36]:
        for tt in (t, t + 2):
            b = Box(s, j, i, A, C, tt); bad = s.hard | (s.used & ~s.cars) | b.mask(); goal = s.road | (s.cars if score else False); P = s.route(doorway(b, access(b)), goal, width, 70, bad)
            if P and (done is None or len(P) * S + e * 30 < done[0]): done = (len(P) * S + e * 30, b, P)
    return done
def claim(s, b, land): M = b.mask(); s.put(M, land); s.wipe(M); s.used |= s.grow(M, .7)
def garages(s, L, D):
    """lock-ups, two rows across a yard of cracked concrete; nobody knows whose the end one is"""
    q = place(s, L, D, 4.2, lambda b: [(-b.L / 2, 0, 0)], True)
    if not q: return False
    _, b, P = q; r = s.rnd; claim(s, b, 'garages'); s.strip(P, 4.2, 'concrete', 'garages', s.road[P[-1][0], P[-1][1]]); z = b.D / 2; n = int((b.L - 1.5) / 3.0); b.surf('concrete', -b.L / 2, -z + .2, b.L / 2, z - .2)
    for f in (1, -1):
        for i in range(n): b.stand('cp_lockup_' + r.choice('aaabbcd'), -b.L / 2 + 1.5 + 3.0 * i + 1.5 - .3, -f * (z - 2.62), 0 if f > 0 else 180)
    b.bound('wall', 1.9, (b.L / 2 - .2, -z + 5.3), (b.L / 2 - .2, z - 5.3)); [b.item(*q) for q in (('made.yard.pallets.low', b.L / 2 - 1.3, r.uniform(-1, 1), r.random() * 90), ('bin.trade', b.L / 2 - 1.2, 2.0, 270), ('nkfrsp2p', b.L / 2 - 1.4, -1.8, r.random() * 360), ('bramble', b.L / 2 - .9, 3.0, 0, .7), ('bramble', b.L / 2 - .7, -3.0, 0, .8))]; r.random() < .7 and out('car', n2(b.at(r.uniform(-4, 3), 1.9)), f'{b.yaw(1, 0) + r.uniform(-4, 4):.1f}', r.randrange(997), 1); b.stand('cp_lampwall', 0, -z + .25, 0) if False else None; p, q_ = b.at(0, 0), b.at(-1, 0); out('lamp', n2(b.at(b.L / 2 - .5, 0)), f'{q_[0] - p[0]:.2f},{q_[1] - p[1]:.2f}', 0); s.log.append(f'{2 * n} lock-ups'); return True
def court(s, L, D):
    """a caged ball court for the flats: five a side one way, hoops at the ends, a shelter to sit on"""
    q = place(s, L, D, 1.9, lambda b: [(0, -b.D / 2, 2)], False)
    if not q: return False
    _, b, P = q; claim(s, b, 'park'); s.strip(P, 1.9, 'tarmac', 'park', False); b.surf('tarmac', -b.L / 2 + .5, -b.D / 2 + .5, b.L / 2 - .5, b.D / 2 - .5); b.stand('cp_cage', 0, .35, 0); b.item('v61xpxen', -4.2, -b.D / 2 + .1 + .55, 180); b.item('8xtsc6yc', 3.0, -b.D / 2 + .6, 180); s.log.append('ball court'); return True
def play(s, L, D):
    q = place(s, L, D, 1.9, lambda b: [(0, -b.D / 2, 2)], False)
    if not q: return False
    _, b, P = q; r = s.rnd; claim(s, b, 'park'); s.strip(P, 1.9, 'tarmac', 'park', False); x, z = b.L / 2, b.D / 2; b.surf('tarmac', -x + .3, -z + .3, x - .3, z - .3); b.surf('soil', -x + 2.2, -z + 2.8, x - 1.0, z - 1.0, 2); b.ring('rail', 1.0, [(2, -.75, .75)], .2)
    for m, px, pz, t, k in (('ty54wk9o', -.28, .24, 0, 1.15), ('js0ile8h', .05, .22, 90, 1), ('2txh319u', .32, .20, 0, 1), ('yae80jsw', -.25, -.14, 40, 1), ('ve2ji7ky', .08, -.12, 20, 1), ('ttutfhk1', .24, -.14, -30, 1)): b.item(m, px * b.L, pz * b.D, t, k)
    b.item('v61xpxen', -x + 1.1, 0, 90); b.item('v61xpxen', -4, -z + 1.1, 0); b.item('8xtsc6yc', 1.6, -z + 1.0, 0); b.item('9fy1a7kp', 2.5, -z - .6, 180); s.log.append('swings'); return True
def yard(s, L, D):
    """somebody's works yard: palisade, a cabin, boxes, and a van that hasn't moved since spring"""
    q = place(s, L, D, 5.0, lambda b: [(-b.L / 2, 0, 0)], True)
    if not q: return False
    _, b, P = q; r = s.rnd; claim(s, b, 'yard'); s.strip(P, 5.0, 'concrete', 'yard', s.road[P[-1][0], P[-1][1]]); x, z = b.L / 2, b.D / 2; b.surf('concrete', -x + .2, -z + .2, x - .2, z - .2); b.ring('palisade', 2.1, [(0, -2.6, 2.6)], .2); out('gate', 'com85t0r', n2(b.at(-x + .2, 0)), f'{b.yaw(-1, 0):.1f}', '5.10', 2.0)
    [b.item(f'container.{r.randrange(5)}', x - 3.6, -z + 1.9 + 2.75 * i, 90 if False else 90) for i in range(int((b.D - 9) / 2.75))]; b.item('made.yard.cabin', -x + 4.6, z - 2.1, 180)
    kit = ['made.yard.pallets', 'made.yard.drums', 'made.yard.timber', 'made.yard.ibc', 'made.yard.stillage', 'made.yard.pipes', 'made.yard.load', 'made.yard.tyres', 'made.yard.gas', 'made.yard.boards', 'made.yard.cones', 'made.yard.pallets.low']; r.shuffle(kit); e = -x + 9.4; i = 0
    while e < x - 2: b.item(kit[i % 12], e, z - 1.5, r.choice((0, 180)) + r.uniform(-5, 5)); e += r.uniform(2.5, 3.1); i += 1
    e = -x + 2.0
    while e < x - 8.5: b.item(kit[i % 12], e, -z + 1.4, r.choice((0, 180)) + r.uniform(-5, 5)); e += r.uniform(2.5, 3.4); i += 1
    for q, (a, c, t) in enumerate(((-2.5, -z + 5.2, 90), (1.5, z - 5.4, 88))): r.random() < .85 and out('car', n2(b.at(a, c)), f'{b.yaw(1, 0) + r.uniform(-3, 3):.1f}', r.randrange(997), 3); 
    p, q_ = b.at(0, 0), b.at(-1, 0); out('lamp', n2(b.at(x - .6, z - .8)), f'{q_[0] - p[0]:.2f},{q_[1] - p[1]:.2f}', 0); s.log.append('works yard'); return True
def allot(s, L, D):
    """plots dug by people who've had them years: a cinder path up the middle, beds, sheds, glass, canes"""
    q = place(s, L, D, 2.2, lambda b: [(-b.L / 2, 0, 0)], False)
    if not q: return False
    _, b, P = q; r = s.rnd; claim(s, b, 'allotments'); s.strip(P, 2.2, 'gravel', 'green', False); x, z = b.L / 2, b.D / 2; b.surf('gravel', -x, -1.1, x - 2.0, 1.1); b.ring(*r.choice((('hedge', 1.5), ('chain', 1.5))), [(0, -1.1, 1.1)], .2); out('gate', 'kzxy3mgg', n2(b.at(-x + .2, 0)), f'{b.yaw(-1, 0):.1f}', '2.10', 0)
    b.item('rwouytxx', -x - .7, 1.9, 270); count = 0
    for f in (1, -1):
        e = -x + .9
        while e < x - 4.2:
            w = min(r.uniform(5.0, 7.4), x - .8 - e); w = x - .8 - e if x - .8 - e - w < 4.2 else w; Q = lambda px, pz: (e + px, f * (1.3 + pz)); deep = z - 1.3 - .6; count += 1; k = r.random(); back = deep - 1.3; sx = 1.5 if r.random() < .5 else w - 1.5; ox = w - sx
            if k < .1: [b.item('bramble', *Q(r.uniform(.6, w - .6), r.uniform(.8, deep - .6)), r.random() * 360, r.uniform(.4, 1.1)) for _ in range(9)]
            else:
                t = .5
                while t < deep - 3.4:
                    bw = r.uniform(1.0, 1.8); e0, e1 = .45 + r.uniform(0, .3), w - .45 - r.uniform(0, .4); j = lambda: r.uniform(-.08, .08); b.quad('soil', Q(e0 + j(), t + j()), Q(e1 + j(), t + j()), Q(e1 + j(), t + bw + j()), Q(e0 + j(), t + bw + j()), top=1); v = r.random()
                    # what's growing is the farm's own cabbages, leeks, tatties and beans, in rows (Cover/CoverMap.cs, Plant)
                    if .70 < v < .84: b.stand('al_canes', *Q((e0 + e1) / 2, t + bw / 2), 0 if f > 0 else 180)
                    elif v > .93: b.stand('al_frame', *Q(e0 + 1.0, t + bw / 2), 0 if f > 0 else 180)
                    t += bw + .5
            b.item('bwgnb53a' if r.random() < .5 else 'ylw717hs', *Q(sx, back), (180 if f > 0 else 0) + r.uniform(-7, 7), r.uniform(.78, .92)); b.stand('al_butt', *Q(sx + (1.35 if sx < w / 2 else -1.35), back + .5), r.random() * 360)
            if w > 5.6 and r.random() < .62: b.stand('al_glass', *Q(ox, back - .1), 180 if f > 0 else 0)
            else: b.stand(r.choice(('al_compost', 'furn.compost')), *Q(ox, back + .3), 180 if f > 0 else 0)
            r.random() < .4 and b.stand('barrow', *Q(w / 2 + r.uniform(-.5, .5), deep - 2.9), r.random() * 360); e += w
            if e < x - 2: b.bound(*r.choice((('picket', .8), ('hedge', .9), ('rail', .9))), (e, f * 1.5), (e, f * (z - .8))) if r.random() < .55 else None
            e += .25
    s.log.append(f'{count} allotments'); return True

def serve(s, go):
    """the big buildings that stand on it: tarmac or paving in front, and a way in off the street"""
    for p in s.fixed:
        nm = d.models[p.model]
        if nm.startswith('pub.'): continue
        foot = s.draw([d.foot(p)])
        if not (s.grow(foot, 2) & s.comp).any(): continue
        w, h, l = d.size(p) if len(d.size(p)) == 3 else (d.size(p)[0], 0, d.size(p)[1]); drives = nm.startswith(DRIVEN); f, r_ = fr(p.yaw); deep = {'shop.petrol': 8, 'bus.depot': 11, 'motors.': 9, 'park.decks': 9, 'shop.super': 7, 'fire.station': 11}.get(next((k for k in DRIVEN if nm.startswith(k)), ''), 4.0); c = p.house; Q = lambda x, z: (c[0] + r_[0] * x + f[0] * z, c[1] + r_[1] * x + f[1] * z)
        m = s.draw([[Q(-w / 2 - 1.2, l / 2 - .5), Q(w / 2 + 1.2, l / 2 - .5), Q(w / 2 + 1.2, l / 2 + deep), Q(-w / 2 - 1.2, l / 2 + deep)]]) | s.grow(foot, 1.3); both = nm in ('bus.depot', 'shop.petrol')
        if both: m |= s.draw([[Q(-w / 2 - 4, -l / 2 - 8), Q(w / 2 + 4, -l / 2 - 8), Q(w / 2 + 4, l / 2 + deep), Q(-w / 2 - 4, l / 2 + deep)]])
        m &= ~s.hard & ~s.road & (s.comp | s.grow(s.comp, 2)); m |= s.grow(foot, 1.3) & s.comp & ~s.plot
        if not go: s.put(m, 'carpark' if drives else 'green'); s.wipe(m); s.used |= s.grow(m, .5); s.cars |= m if drives else False
        if not go: s.front |= m
        if not go and drives: continue
        if go:edge = m & ~nd.binary_erosion(m); wd = 6.0 if drives else 2.0; mine = s.cars & ~s.grow(m, 1)
        if go and (s.grow(m, .8) & s.road).any(): s.log.append(nm + ' on the street')
        elif go:
            front = s.draw([[Q(-w / 2, l / 2), Q(w / 2, l / 2), Q(w / 2, l / 2 + deep + 1), Q(-w / 2, l / 2 + deep + 1)]]); st = np.argwhere(edge & (front if not both else True)); st = st[::max(1, len(st) // 60)]; P = s.route([(int(j), int(i), k) for j, i in st for k in range(4)], s.road | (mine if not drives or nm == 'shop.super' else False), wd, 95, s.hard & ~s.grow(foot, .6) | (s.used & ~s.grow(m, .6)))
            P = P or s.route([(int(j), int(i), k) for j, i in st for k in range(4)], s.road | mine, wd - .6, 130, s.hard & ~s.grow(foot, .6) | (s.used & ~s.grow(m, .6) & ~s.cars))
            if P: s.strip(P, wd, 'tarmac' if drives else 'flags', 'carpark' if drives else 'green', drives and bool(s.road[P[-1][0], P[-1][1]]))
            s.log.append(f'{nm} {"way in" if P else "NO WAY IN"}' + (f' {len(P) * S:.0f} m' if P else ''))
        if not go and not drives:   # paving to the door
            for a in np.arange(-w / 2 - 1.2, w / 2 + 1.2 - 1e-6, (w + 2.4) / 4): q = (Q(a, l / 2 - .3), Q(a + (w + 2.4) / 4, l / 2 - .3), Q(a + (w + 2.4) / 4, l / 2 + deep), Q(a, l / 2 + deep)); all(not s.hard[int(s.px(k)[1]), int(s.px(k)[0])] or s.feet[int(s.px(k)[1]), int(s.px(k)[0])] or i < 2 for i, k in enumerate(q)) and out('surf', 'flags', 1, P_(*q))

def cuts(s):
    """the ways people walk through: from one street to another, lit, with a seat on the way"""
    far = s.grow(s.comp, 3); ends, n = nd.label(far & s.road); free = s.hard | s.used; done = []
    size = sorted(((int((ends == k).sum()), k) for k in range(1, n + 1)), reverse=True)[:5]
    for a in range(len(size)):
        for b in range(a + 1, len(size)):
            if len(done) >= 2 or size[b][0] < 20: continue
            A, B = ends == size[a][1], ends == size[b][1]; pa, pb = np.argwhere(A).mean(0), np.argwhere(B).mean(0)
            if math.dist(pa, pb) * S < 55 or any(x in done for x in (size[a][1], size[b][1])) and len(done) > 1: continue
            st = np.argwhere(A & s.grow(~s.road, .6)); st = st[::max(1, len(st) // 40)]; P = s.route([(int(j), int(i), k) for j, i in st for k in range(4)], B, 2.2, 190, (s.hard | s.used) & ~A)
            if not P or len(P) * S < 50: continue
            s.strip(P, 1.9, 'tarmac', 'park', False); done += [size[a][1]]; s.log.append(f'a cut through, {len(P) * S:.0f} m')
            for q in range(18, len(P) - 8, 44): j, i, k = P[q]; dj, di = ((0, 1), (1, 0), (0, -1), (-1, 0))[(k + 1) % 4]; p0, p1 = s.W(i + .5 + di * 3, j + .5 + dj * 3), s.W(i + .5 + di * 2, j + .5 + dj * 2); out('lamp', n2(p0), f'{(p1[0] - p0[0]) / S:.2f},{(p1[1] - p0[1]) / S:.2f}', 0)
            for q in range(40, len(P) - 12, 88): j, i, k = P[q]; dj, di = ((0, 1), (1, 0), (0, -1), (-1, 0))[(k + 3) % 4]; p0, p1 = s.W(i + .5 + di * 3.2, j + .5 + dj * 3.2), s.W(i + .5, j + .5); s.hard[j + dj * 3, i + di * 3] or out('item', 'v61xpxen', n2(p0), f'{math.degrees(math.atan2(p1[0] - p0[0], p1[1] - p0[1])) % 360:.0f}', 1)

def rest(s):
    """what nobody's using: grass, trees that have had years, something thick along the backs of the walls, a seat here and there"""
    r = s.rnd; m = s.comp & ~s.used & ~s.hard & ~s.road; s.put(m, 'green'); s.wipe(m); dt = nd.distance_transform_edt(m & ~s.used) * S; back = nd.distance_transform_edt(~s.plot) * S; q = np.argwhere(dt > 1.0); q = [tuple(t) for t in q]; r.shuffle(q); T, B = [], []; E = lambda j, i: n2(s.W(i + .5, j + .5))
    for j, i in q:
        if dt[j, i] > 2.3 and len(T) < 400 and all(math.dist(t, (j, i)) * S > (6.0 if math.sin(j * .11 + s.k) + math.sin(i * .09) > .2 else 12.5) for t in T) and r.random() < .55: T.append((j, i)); out('item', r.choice(TREE), E(j, i), r.randrange(360), f'{r.uniform(.62, 1.05):.2f}')
    for j, i in q:
        near = back[j, i] < 3.2
        if (near and r.random() < .5 or not near and r.random() < .012) and all(math.dist(t, (j, i)) * S > (1.15 if near else 2.6) for t in B[-260:]) and all(math.dist(t, (j, i)) * S > 1.3 for t in T): B.append((j, i)); out('item', r.choice(SHRUB + ['bramble', 'bramble']), E(j, i), r.randrange(360), f'{r.uniform(.6, 1.15):.2f}')
    for j, i in q:
        if 1.2 < dt[j, i] < 1.7 and all(math.dist(t, (j, i)) * S > 1.8 for t in T + B) and s.used[max(0, j - 6):j + 7, max(0, i - 6):i + 7].any() and sum(1 for t in s.log if t == 'seat') < 3 and r.random() < .05: g = np.gradient(dt); y = math.degrees(math.atan2(*[-(g[1][j, i] * s.u[k] + g[0][j, i] * s.v[k]) for k in (0, 1)])); out('item', 'v61xpxen', E(j, i), f'{y % 360:.0f}', 1); s.log.append('seat')
    s.log.append(f'green {m.sum() * S * S:.0f} m2, {len(T)} trees')

def small(s):
    for m in (2, 1):
        for n in range(16, 3, -1):
            _, L, D, _, _ = CP(n, m)
            if 2 * m * n > (56 if s.area > 3000 else 44): continue
            if carpark(s, n, m, L, D): return True
    return False
if __name__ == '__main__':
    sizes = sorted(((int((lab == k).sum()), k) for k in range(1, N + 1)), reverse=True); made = {'garages': garages, 'court': court, 'play': play, 'yard': yard, 'allot': allot}; only = sys.argv[1:]
    for a, k in sizes:
        if a < 250: continue
        s = Site(k); serve(s, False)
        if s.big:
            todo = SITES[s.key][1]; cut = max(i for i, q in enumerate(todo) if q[0] == 'cp') + 1 if any(q[0] == 'cp' for q in todo[:3]) else 0; cut = min(cut, 2)
            for i, (w, L, D, *nm) in enumerate(todo):
                if i == cut: serve(s, True)
                if w == 'cp':
                    n, m = nm
                    while n > 4 and not carpark(s, n, m, *CP(n, m)[1:3]): n -= 1
                elif not made[w](s, L, D): s.log.append('no room: ' + w)
            len(todo) <= cut and serve(s, True); cuts(s)
        else: small(s) or s.log.append('NO CAR PARK FITS'); serve(s, True)
        rest(s); print(f'{s.c[0]:.0f},{s.c[1]:.0f}', a, 'm2, lying at', round(s.th), '|', '; '.join(t for t in s.log if t != 'seat'), flush=True)
    def runs(cs):
        by = {}; [by.setdefault(j, []).append(i) for j, i in cs]; o = []
        for j in sorted(by):
            q = sorted(by[j]); a = p = q[0]
            for i in q[1:] + [10 ** 9]:
                if i != p + 1: o.append(f'{j}:{a}-{p}'); a = i
                p = i
        return ' '.join(o)
    head = ['wipe | ' + runs(WIPE)] + [f'cells | {k} | 0 | ' + runs([c for c, v in LAND.items() if v == k]) for k in sorted(set(LAND.values()))]
    open(W + 'carparks.txt', 'w').write("# The car parks, and what's been made of the ground they didn't need. Made by Tools/Town/carparks.py (change it there); read after corrections.txt, in homesteads.txt's words; wipe | and cells | kind | wild | squares of the ground, row:from-to.\n" + '\n'.join(head + OUT) + '\n'); print(len(OUT), 'things')
