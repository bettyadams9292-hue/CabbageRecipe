"""The town plan as the game sees it: Resources/World/town.bytes, then estates.txt (as Town/Estates.cs), then corrections.txt (as Town/Corrections.cs).
Only for looking and checking: nothing here writes to the plan.   Used by Tools/Town/layout.py"""
import struct, math, os, json
import numpy as np
from PIL import Image, ImageDraw
AWAY = 99999.0
def root():
    if os.environ.get('HG_REPO'): return os.environ['HG_REPO']
    return os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'))
class O:
    def __init__(self, **k): self.__dict__.update(k)
def dist(p, q): return math.hypot(p[0] - q[0], p[1] - q[1])
def segd(p, a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]; l = dx * dx + dy * dy; t = 0 if l < 1e-9 else ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / l; c = min(1, max(0, t)); return math.hypot(a[0] + dx * c - p[0], a[1] + dy * c - p[1]), t
def lerp(a, b, t): return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
def inside(p, q):
    if not any(k[0] >= p[0] for k in q) or not any(k[0] <= p[0] for k in q): return False
    c = False; n = len(q)
    for i in range(n):
        a, b = q[i], q[i - 1]
        if (a[1] > p[1]) != (b[1] > p[1]) and p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]: c = not c
    return c
def fr(yaw): a = math.radians(yaw); f = (math.sin(a), math.cos(a)); return f, (f[1], -f[0])
def rect(c, yaw, w, d): f, r = fr(yaw); return [(c[0] + r[0] * x + f[0] * z, c[1] + r[1] * x + f[1] * z) for x, z in ((-w / 2, d / 2), (w / 2, d / 2), (w / 2, -d / 2), (-w / 2, -d / 2))]
def u32(x): return x & 0xffffffff
def thash(a, b):
    """TownBuildings.Hash"""
    h = u32(u32(a * 2654435761) ^ u32((b + 0x9e3779b9) * 2246822519)); h ^= h >> 15; h = u32(h * 2246822507); h ^= h >> 13; h = u32(h * 3266489909); return h ^ (h >> 16)

class Plan:
    def __init__(d, estates=True, corrections=None, homesteads=True, grounds=True, carparks=True):
        d.repo = root(); W = os.path.join(d.repo, 'Assets/HardGraft/Resources/World/'); d.W = W; b = open(W + 'town.bytes', 'rb').read(); o = [0]
        def u(f): v = struct.unpack_from('<' + f, b, o[0]); o[0] += struct.calcsize('<' + f); return v if len(v) > 1 else v[0]
        def S(): n = u('H'); s = b[o[0]:o[0] + n].decode(); o[0] += n; return s
        def L(f): return [f() for _ in range(u('i'))]
        P = lambda: u('ff')
        assert u('i') == 0x48475431; u('i'); d.cls = L(S); d.profs = L(S); d.models = L(S); d.boundKinds = L(S); d.surfaces = L(S); d.kinds = L(S); d.names = L(S); d.placements = json.loads(S())
        d.streets = L(lambda: O(name=S(), cls=d.cls[u('B')], w=u('f'), fw=u('f'), mph=u('B'), game=S(), pts=L(P)))
        for i, s in enumerate(d.streets): s.id = i; s.half = s.w / 2 + s.fw; s.len = sum(dist(s.pts[k - 1], s.pts[k]) for k in range(1, len(s.pts)))
        d.nodes = L(lambda: O(p=P(), kind=u('B'))); d.edges = L(lambda: O(street=u('H'), a=u('H'), b=u('H'), pts=L(P)))
        d.plots = L(lambda: O(street=u('H'), left=u('B'), prof=u('B'), model=u('B'), half=u('B'), no=u('H'), count=u('B'), house=P(), yaw=u('f'), set=u('f'), seed=u('i'), row=u('i'), q=[P(), P(), P(), P()], fixed=False))
        for i, p in enumerate(d.plots): p.id = i
        d.surfs = L(lambda: O(m=u('B'), top=u('B'), q=[P(), P(), P(), P()])); d.bounds = L(lambda: O(kind=u('B'), h=u('B') / 100, a=P(), b=P(), plot=u('i')))
        d.gates = L(lambda: O(m=u('H'), p=P(), yaw=u('f'), w=u('f'), h=u('f'))); d.items = L(lambda: O(m=u('H'), p=P(), yaw=u('f'), s=u('f'))); d.cars = L(lambda: O(p=P(), yaw=u('f'), k=u('H'), f=u('B')))
        d.lamps = L(lambda: O(p=P(), over=P(), main=u('B'))); d.signs = L(lambda: O(name=S(), p=P(), yaw=u('f'))); d.flat = L(lambda: O(m=u('H'), p=P(), yaw=u('f'))); d.stops = L(lambda: O(street=u('H'), p=P(), yaw=u('f'), sh=u('B')))
        d.drops = L(lambda: O(p=P(), w=u('f'))); d.zebras = L(lambda: O(street=u('H'), p=P(), yaw=u('f'))); d.river, d.canal, d.burn, d.rail = L(P), L(P), L(P), L(P); d.open = L(lambda: O(name=S(), kind=u('B'), pts=L(P)))
        d.gx, d.gz = u('ff'); d.gw, d.gh = u('ii')
        def grid():
            a = []; 
            for _ in range(u('i')): v = u('B'); a.append(np.full(u('H'), v, np.uint8))
            return np.concatenate(a).reshape(d.gh, d.gw)
        d.land = grid(); d.wild = grid(); d.paths = L(lambda: O(w=u('f'), pts=L(P))); assert o[0] == len(b)
        d.n0 = {k: len(getattr(d, k)) for k in ('plots', 'surfs', 'bounds', 'items', 'paths', 'gates', 'cars', 'lamps', 'streets')}
        d.sizes = {}; 
        for f in os.listdir(W + '../Rebuilt'):
            if f.endswith('.bytes') and '~' not in f: h = open(W + '../Rebuilt/' + f, 'rb').read(24); d.sizes[f[:-6]] = struct.unpack_from('<3f', h, 12)
        d.sizes['unit'] = (13, 6, 9.5); d.sizes['shed'] = (22, 8, 16)
        d.netro = []; run = []; d.stopsN = []
        for l in open(W + 'netro.txt'):
            f = l.split()
            if not f: continue
            if f[0] == 'line': run = []; d.netro.append(run)
            elif f[0] == 'p': run.append((float(f[1]), float(f[2]), int(f[4])))
            elif f[0] == 'stop': d.stopsN.append((run[int(f[1])][:2] if int(f[1]) < len(run) else None, ' '.join(f[2:])))
        d.doors = {}
        for l in open(W + 'signs.txt'):
            f = l.strip().split('|')
            if len(f) > 3 and f[1] == '*door': v = [float(x) for x in f[2].split()]; d.doors[f[0]] = (v[0], v[2])
        d.log = []
        if estates: d.estates()
        if homesteads and estates and os.path.exists(W + 'homesteads.txt'): [d.homesteads(W + n) for n in ('homesteads.txt', 'grounds.txt')[:2 if grounds else 1] if os.path.exists(W + n)]
        d.after = {k: len(getattr(d, k)) for k in d.n0}
        if corrections: d.correct(corrections)
        if homesteads and estates and carparks and os.path.exists(W + 'carparks.txt'): d.homesteads(W + 'carparks.txt')
        if estates and os.path.exists(W + 'deeper.txt'): d.deeper(W + 'deeper.txt')
    # ---------------------------------------------------------------- shapes
    def size(d, p): 
        if p.half == 2: p = d.plots[p.id - 1]
        s = d.sizes.get(d.models[p.model], (8, 8, 8)); return s[0], s[2]
    def foot(d, p, more=0): w, dd = d.size(p); return rect(p.house, p.yaw, w + 2 * more, dd + 2 * more)
    def kind(d, x, z): i, j = math.floor(x - d.gx), math.floor(z - d.gz); return d.kinds[d.land[j, i]] if 0 <= i < d.gw and 0 <= j < d.gh else 'field'
    # ---------------------------------------------------------------- Estates.Place
    def estates(d):
        def kid(m):
            if m not in d.models: d.models.append(m)
            return d.models.index(m)
        def pid(n):
            if n not in d.profs: d.profs.append(n)
            return d.profs.index(n)
        pid('flats'); green = d.kinds.index('green'); fresh = []; first = len(d.plots); added = 0; tar = d.surfaces.index('tarmac')
        for line in open(d.W + 'estates.txt'):
            if len(line) < 5 or line[0] == '#': continue
            f = [x.strip() for x in line.split('|')]
            if len(f) < 4: continue
            if f[0] == 'swap':
                if f[1] not in d.models: continue
                w0 = d.models.index(f[1]); to = f[2].split(' '); share = int(f[3]); only = f[4] if len(f) > 4 else '*'; sort = f[5] if len(f) > 5 else '*'; st = None if only == '*' else set(only.split(',')); did = False; pair = 0
                for p in d.plots[:first]:
                    if p.half == 2 and did: p.model = pair; did = False; continue
                    did = False
                    if p.model != w0 or p.half == 2 or st is not None and d.streets[p.street].name not in st or sort != '*' and d.profs[p.prof] != sort: continue
                    h = thash(u32(p.seed), 811)
                    if h % 100 >= share: continue
                    now = to[(h // 100) % len(to)]
                    if now not in d.sizes: continue
                    p.model = pair = kid(now); did = p.half == 1
                continue
            if f[0] not in d.sizes: print('no building', f[0]); continue
            x, z, yaw = [float(v) for v in f[1].split()]; c = (x, z); w, _, l = d.sizes[f[0]]; fwd, right = fr(yaw); yard = len(f) > 4 and f[4] == 'yard'; Q = lambda a, b: (c[0] + right[0] * a + fwd[0] * b, c[1] + right[1] * a + fwd[1] * b); W, H = w / 2 + 2, l / 2 + 2
            d.plots.append(O(id=len(d.plots), street=int(f[2]), left=0, prof=pid('flats' if f[0].startswith(('tower.', 'flats.')) else 'civic'), model=kid(f[0]), half=0, no=0, count=1, house=c, yaw=yaw, set=2, seed=0, row=0x40000000 + added, q=[Q(-W, H), Q(W, H), Q(W, -H), Q(-W, -H)], fixed=True)); added += 1
            def In(p, more): a, b = p[0] - c[0], p[1] - c[1]; return abs(a * right[0] + b * right[1]) < w / 2 + more and abs(a * fwd[0] + b * fwd[1]) < l / 2 + more
            for lst, m in ((d.items, 3), (d.flat, 1), (d.cars, 3)):
                for q in lst:
                    if In(q.p, m): q.p = (AWAY, AWAY)
            if yard:
                for q in d.lamps:
                    if In(q.p, 1): q.p = q.over = (AWAY, AWAY)
                for q in d.surfs:
                    if q.top == 1 and (In(lerp(q.q[0], q.q[2], .5), .5) or In(q.q[0], 0) or In(q.q[2], 0)): q.q = [(AWAY, AWAY)] * 4
            new = []
            for pa in d.paths:
                pts = pa.pts; th = any(In(lerp(pts[k - 1], pts[k], g / max(1, math.ceil(dist(pts[k - 1], pts[k])))), .3) for k in range(1, len(pts)) for g in range(max(1, math.ceil(dist(pts[k - 1], pts[k]))) + 1))
                if not th: new.append(pa); continue
                piece = []
                for k in range(1, len(pts)):
                    n = max(1, math.ceil(dist(pts[k - 1], pts[k])))
                    for g in range(0 if k == 1 else 1, n + 1):
                        v = lerp(pts[k - 1], pts[k], g / n)
                        if In(v, .6):
                            if len(piece) > 1: new.append(O(w=pa.w, pts=piece))
                            piece = []
                        else: piece.append(v)
                if len(piece) > 1: new.append(O(w=pa.w, pts=piece))
            d.paths = new
            r = math.ceil(max(w, l) * .75) + 12; ci, cj = math.floor(c[0] - d.gx), math.floor(c[1] - d.gz)
            for j in range(cj - r, cj + r + 1):
                for i in range(ci - r, ci + r + 1):
                    if not (0 <= i < d.gw and 0 <= j < d.gh) or not In((i + d.gx + .5, j + d.gz + .5), 9): continue
                    if yard: d.wild[j, i] = 0; continue
                    if d.kinds[d.land[j, i]] in ('field', 'green', 'none', 'gap', 'verge', 'common', 'canalside', 'service'): d.land[j, i] = green; d.wild[j, i] = 0
            way = [tuple(float(v) for v in q.split(',')) for q in f[3].split()]
            if way:
                dr = d.doors.get(f[0]); 
                if dr: way.insert(0, Q(dr[0], dr[1] + .1)); way.insert(1, Q(dr[0], l / 2 + 1.5))
                else: way.insert(0, Q(0, l / 2 + .2))
                for lst in (d.items, d.flat):
                    for q in lst:
                        if q.p[0] < AWAY and any(segd(q.p, way[k - 1], way[k])[0] < 2 for k in range(1, len(way))): q.p = (AWAY, AWAY)
                pa = O(w=2.4, pts=way); d.paths.append(pa); fresh.append(pa); d.pave(way, 1.0, tar)
        d.gaps(fresh, d.plots[first:])
    def pave(d, way, half, m):
        for i in range(1, len(way)):
            a, b = way[i - 1], way[i]; L = dist(a, b)
            if L < .05: continue
            u = ((b[0] - a[0]) / L, (b[1] - a[1]) / L); s = (u[1] * half, -u[0] * half); n = max(1, math.ceil(L / 4)); lap = half if i < len(way) - 1 else 0
            for k in range(n):
                p = lerp(a, b, k / n); q = lerp(a, b, (k + 1) / n)
                if k == n - 1: q = (q[0] + u[0] * lap, q[1] + u[1] * lap)
                d.surfs.append(O(m=m, top=1, q=[(p[0] - s[0], p[1] - s[1]), (p[0] + s[0], p[1] + s[1]), (q[0] + s[0], q[1] + s[1]), (q[0] - s[0], q[1] - s[1])]))
    def gaps(d, paths, plots, wide=1.7):
        def hit(p): return any(segd(p, q.pts[i - 1], q.pts[i])[0] < wide for q in paths for i in range(1, len(q.pts))) or any(inside(p, b.q) for b in plots)
        ends = [q for k in paths for q in k.pts] + [b.house for b in plots]; more = []
        for b in d.bounds:
            mid = lerp(b.a, b.b, .5); L = dist(b.a, b.b)
            if b.a[0] >= AWAY or not any(dist(e, mid) < L / 2 + 70 for e in ends): continue
            n = max(1, math.ceil(L / .4)); fro = -1; anyh = False; runs = []
            for k in range(n + 1):
                h = hit(lerp(b.a, b.b, k / n)); anyh |= h
                if not h and fro < 0: fro = k
                if (h or k == n) and fro >= 0:
                    to = k - 1 if h else k
                    if to - fro >= 3: runs.append((fro / n, to / n))
                    fro = -1
            if not anyh: continue
            if not runs: b.a = b.b = (AWAY, AWAY); continue
            a0, b0 = b.a, b.b
            for k, (s, t) in enumerate(runs):
                if k == 0: b.a, b.b = lerp(a0, b0, s), lerp(a0, b0, t)
                else: more.append(O(kind=b.kind, h=b.h, a=lerp(a0, b0, s), b=lerp(a0, b0, t), plot=b.plot))
        d.bounds += more
    # ---------------------------------------------------------------- Homesteads.Place, line for line
    def deeper(d, path):
        """Town/Deeper.cs, line for line: houses that run further back than they were measured"""
        by = {l.split()[0]: float(l.split()[1]) for l in open(path) if l.strip() and l[0] != '#'}; near = {}; was = None
        for i in d.items: i.p[0] < AWAY - 9 and near.setdefault((i.p[0] // 8, i.p[1] // 8), []).append(i)
        for p in d.plots:
            if p.house[0] > AWAY - 9: was = None; continue
            if p.half == 2 and was: p.model, p.house = was; was = None; continue
            was = None; id = d.models[p.model]; e = by.get(id)
            if not e: continue
            f, r = fr(p.yaw); w, l = d.size(p); h = (l - e) / 2; loc = lambda q, a: (q[0] - p.house[0]) * a[0] + (q[1] - p.house[1]) * a[1]; back = min(0, *(loc(q, f) for q in p.q))
            if -back - h < e + 1.3:
                if id + 's' not in d.models: d.models.append(id + 's')
                p.model = d.models.index(id + 's')
            else:
                for x in range(-2, 3):
                    for y in range(-2, 3):
                        for i in near.get((p.house[0] // 8 + x, p.house[1] // 8 + y), ()):
                            if i.p[0] > AWAY - 9 or abs(loc(i.p, r)) > w / 2 + .2 or not -h - e - .5 <= loc(i.p, f) <= -h + .3: continue
                            i.p = (i.p[0] - f[0] * e, i.p[1] - f[1] * e) if loc(i.p, f) - e > back + .4 else (AWAY, AWAY)
                p.house = (p.house[0] - f[0] * e / 2, p.house[1] - f[1] * e / 2)
            was = (p.model, p.house) if p.half == 1 else None
    def homesteads(d, path):
        d.stands = []
        XY = lambda t: tuple(float(v) for v in t.split(',')); PT = lambda t: [XY(q) for q in t.split()]; OUT = (AWAY, AWAY); S = {}
        def name(m):
            if m not in d.names: d.names.append(m)
            return d.names.index(m)
        def model(m):
            if m not in d.models: d.models.append(m)
            return d.models.index(m)
        def node(p, last, end):
            i = next((i for i, n in enumerate(d.nodes) if dist(n.p, p) < 1.5), -1)
            if i >= 0:
                if d.nodes[i].kind < 2: d.nodes[i].kind = 2
                return i
            for e in list(d.edges):
                for k in range(1, len(e.pts)):
                    r, t = segd(p, e.pts[k - 1], e.pts[k])
                    if r < 1.5 and 0 < t < 1: d.nodes.append(O(p=p, kind=3)); i = len(d.nodes) - 1; d.edges.append(O(street=e.street, a=i, b=e.b, pts=[p] + e.pts[k:])); e.pts = e.pts[:k] + [p]; e.b = i; return i
            d.nodes.append(O(p=p, kind=1 if last and end == 'head' else 0)); return len(d.nodes) - 1
        for line in open(path, encoding='utf-8'):
            f = [x.strip() for x in line.split('|')]; v = f[0]
            if not v or v[0] == '#': continue
            if v == 'clear':
                q = PT(f[1]); lo = (min(p[0] for p in q), min(p[1] for p in q)); hi = (max(p[0] for p in q), max(p[1] for p in q)); In = lambda p: lo[0] < p[0] < hi[0] and lo[1] < p[1] < hi[1] and inside(p, q)
                for l in (d.items, d.flat, d.cars):
                    for i in l:
                        if In(i.p): i.p = OUT
                for i in d.lamps:
                    if In(i.p): i.p = i.over = OUT
                for i in d.gates:
                    if In(i.p): i.p = OUT
                more = []
                for b in d.bounds:
                    if b.a[0] >= AWAY or max(b.a[0], b.b[0]) < lo[0] or min(b.a[0], b.b[0]) > hi[0] or max(b.a[1], b.b[1]) < lo[1] or min(b.a[1], b.b[1]) > hi[1]: continue
                    n = max(1, math.ceil(dist(b.a, b.b) / .5)); keep = [not In(lerp(b.a, b.b, (k + .5) / n)) for k in range(n)]
                    if all(keep): continue
                    a0, b0 = b.a, b.b; b.a = b.b = OUT; k = 0; fst = True
                    while k < n:
                        if not keep[k]: k += 1; continue
                        j = k
                        while j + 1 < n and keep[j + 1]: j += 1
                        if fst: b.a, b.b = lerp(a0, b0, k / n), lerp(a0, b0, (j + 1) / n); fst = False
                        else: more.append(O(kind=b.kind, h=b.h, a=lerp(a0, b0, k / n), b=lerp(a0, b0, (j + 1) / n), plot=b.plot))
                        k = j + 1
                d.bounds += more
            elif v == 'land':
                q = PT(f[3]); kd = d.kinds.index(f[1]); im = Image.new('L', (d.gw, d.gh), 0); ImageDraw.Draw(im).polygon([(p[0] - d.gx, p[1] - d.gz) for p in q], fill=1); m = np.array(im) > 0; d.land[m] = kd; d.wild[m] = int(f[2])
            elif v == 'street':
                pts = PT(f[7]); s = O(name=f[1], cls=f[2], w=float(f[3]), fw=float(f[4]), mph=int(f[5]), game='', pts=pts, id=len(d.streets)); s.half = s.w / 2 + s.fw; s.len = sum(dist(a, b) for a, b in zip(pts, pts[1:])); d.streets.append(s); S[f[1]] = s.id; a = node(pts[0], False, f[6]); b = node(pts[-1], True, f[6]); d.edges.append(O(street=s.id, a=a, b=b, pts=list(pts)))
            elif v == 'plot':
                if f[3] not in d.profs: d.profs.append(f[3])
                d.plots.append(O(id=len(d.plots), street=S[f[1]], left=int(f[2]), prof=d.profs.index(f[3]), model=model(f[4]), half=int(f[5]), no=int(f[6]), count=1, house=XY(f[7]), yaw=float(f[8]), set=float(f[9]), seed=int(f[10]), row=int(f[11]), q=PT(f[12]), fixed=False))
            elif v == 'surf': d.surfs.append(O(m=d.surfaces.index(f[1]), top=int(f[2]), q=PT(f[3])))
            elif v == 'bound': d.bounds.append(O(kind=d.boundKinds.index(f[1]), h=float(f[2]), a=XY(f[3]), b=XY(f[4]), plot=len(d.plots) - 1))
            elif v == 'gate': d.gates.append(O(m=name(f[1]), p=XY(f[2]), yaw=float(f[3]), w=float(f[4]), h=float(f[5])))
            elif v == 'item': d.items.append(O(m=name(f[1]), p=XY(f[2]), yaw=float(f[3]), s=float(f[4])))
            elif v == 'flat': d.flat.append(O(m=name(f[1]), p=XY(f[2]), yaw=float(f[3])))
            elif v == 'car': d.cars.append(O(p=XY(f[1]), yaw=float(f[2]), k=int(f[3]), f=int(f[4])))
            elif v == 'lamp': d.lamps.append(O(p=XY(f[1]), over=XY(f[2]), main=int(f[3])))
            elif v == 'sign': d.signs.append(O(name=f[1], p=XY(f[2]), yaw=float(f[3])))
            elif v == 'drop': d.drops.append(O(p=XY(f[1]), w=float(f[2])))
            elif v == 'stand': d.stands.append(O(id=f[1], p=XY(f[2]), yaw=float(f[3]), up=float(f[4]), s=float(f[5])))
            elif v == 'raw': pass
            elif v == 'stuff': [d.surfaces.append(q) for q in f[1].split() if q not in d.surfaces]; [d.kinds.append(q) for q in f[2].split() if q not in d.kinds]
            elif v in ('wipe', 'cells'):
                m = np.zeros((d.gh, d.gw), bool)
                for q in f[-1].split(): j, r_ = q.split(':'); i0, i1 = r_.split('-'); m[int(j), int(i0):int(i1) + 1] = True
                if v == 'cells': d.land[m] = d.kinds.index(f[1]); d.wild[m] = int(f[2]); continue
                On = lambda p: 0 <= p[0] - d.gx < d.gw and 0 <= p[1] - d.gz < d.gh and m[int(p[1] - d.gz), int(p[0] - d.gx)]
                for l in (d.items, d.flat, d.cars):
                    for i in l:
                        if On(i.p): i.p = OUT
                for i in d.lamps:
                    if On(i.p): i.p = i.over = OUT
                for i in d.gates:
                    if On(i.p): i.p = OUT; i.w = 0
                for s in d.surfs:
                    if s.top >= 1 and On(lerp(s.q[0], s.q[2], .5)): s.q = [OUT] * 4
                for b in d.bounds:
                    if b.a[0] < AWAY - 9 and On(lerp(b.a, b.b, .5)): b.a = b.b = OUT
            elif v == 'strip':
                q = PT(f[1])
                for s in d.surfs:
                    if s.top == 1 and inside(lerp(s.q[0], s.q[2], .5), q): s.q = [OUT] * 4
            else: raise Exception('homesteads: ' + v)
    # ---------------------------------------------------------------- Corrections.Place, line for line
    def correct(d, path):
        XY = lambda t: tuple(float(v) for v in t.split(',')); PT = lambda t: [XY(q) for q in t.split()]; OUT = (AWAY, AWAY); d.touched = []
        gone = lambda p: p[0] > AWAY - 9
        for n, line in enumerate(open(path, encoding='utf-8'), 1):
            line = line.strip()
            if not line or line[0] == '#': continue
            f = [x.strip() for x in line.split('|')]; v = f[0]; why = f[-1]; d.touched.append((n, v, f, why))
            if v == 'clear':
                q = PT(f[2]); what = set(f[1].split())
                for w in what: assert w in ('paths', 'ground', 'lines', 'bounds', 'items', 'cars', 'lamps', 'flat', 'gates'), f'line {n}: {w}'
                for w in ('paths', 'ground'):
                    if w not in what: continue
                    more = []
                    for s in d.surfs:
                        if (s.top < 1) == (w == 'paths') or d.surfaces[s.m] == 'line' or gone(s.q[0]): continue
                        a, b, c, e = s.q; x = [p[0] for p in s.q]; z = [p[1] for p in s.q]
                        if max(x) < min(p[0] for p in q) or min(x) > max(p[0] for p in q) or max(z) < min(p[1] for p in q) or min(z) > max(p[1] for p in q): continue
                        if w == 'paths' and d.inplot(lerp(a, c, .5)): continue   # a garden's own path isn't ours to take
                        # A long strip is cut to lengths first, so only the part inside goes.
                        if dist(a, b) < dist(b, c): a, b, c, e = b, c, e, a
                        if w == 'ground':
                            # A lawn or a yard: cut both ways.
                            n_, m_ = max(1, math.ceil(dist(a, b) / 1.5)), max(1, math.ceil(dist(b, c) / 1.5)); C4 = lambda i, j: lerp(lerp(a, b, i / n_), lerp(e, c, i / n_), j / m_); cells = [[not inside(C4(i + .5, j + .5), q) for i in range(n_)] for j in range(m_)]
                            if all(all(r) for r in cells): continue
                            s.q = [OUT] * 4
                            for j, r in enumerate(cells):
                                i = 0
                                while i < n_:
                                    if not r[i]: i += 1; continue
                                    g = i
                                    while g + 1 < n_ and r[g + 1]: g += 1
                                    more.append(O(m=s.m, top=s.top, q=[C4(i, j), C4(g + 1, j), C4(g + 1, j + 1), C4(i, j + 1)])); i = g + 1
                            continue
                        n_ = max(1, math.ceil(dist(a, b) / 1.5)) if min(dist(a, b), dist(b, c)) < 4 else 1; keep = [k for k in range(n_) if not inside(lerp(lerp(a, b, (k + .5) / n_), lerp(e, c, (k + .5) / n_), .5), q)]
                        if len(keep) == n_: continue
                        s.q = [OUT] * 4; k = 0
                        while k < len(keep):
                            g = k
                            while g + 1 < len(keep) and keep[g + 1] == keep[g] + 1: g += 1
                            more.append(O(m=s.m, top=s.top, q=[lerp(a, b, keep[k] / n_), lerp(a, b, (keep[g] + 1) / n_), lerp(e, c, (keep[g] + 1) / n_), lerp(e, c, keep[k] / n_)])); k = g + 1
                    d.surfs += more
                    if w == 'paths': d.cutpaths(lambda p: inside(p, q), q)
                if 'lines' in what:
                    for s in d.surfs:
                        if d.surfaces[s.m] == 'line' and not gone(s.q[0]) and inside(lerp(s.q[0], s.q[2], .5), q): s.q = [OUT] * 4
                if 'bounds' in what: d.breaks(lambda p: inside(p, q), q, 0)
                for w, l in (('items', d.items), ('cars', d.cars), ('lamps', d.lamps), ('flat', d.flat), ('gates', d.gates)):
                    if w in what:
                        for i in l:
                            if inside(i.p, q):
                                if w == 'gates': i.w = 0
                                else: i.p = OUT
                                if w == 'lamps': i.over = OUT
            elif v == 'spot':
                q = PT(f[3]); r = float(f[2]); at = lambda p: any(abs(p[0] - k[0]) < r and dist(p, k) < r for k in q)
                if 'lines' in f[1]:
                    for s in d.surfs:
                        if d.surfaces[s.m] == 'line' and not gone(s.q[0]) and at(lerp(s.q[0], s.q[2], .5)): s.q = [OUT] * 4
                if 'cars' in f[1]:
                    for i in d.cars:
                        if at(i.p): i.p = OUT
            elif v == 'gap': c = XY(f[1]); r = float(f[2]) / 2; d.breaks(lambda p: dist(p, c) < r, [c], r)
            elif v == 'land':
                k = d.kinds.index(f[1]); wild = int(f[2]); q = PT(f[3]); skip = [i for i, x in enumerate(d.kinds) if x in ('water', 'rail', 'game')]
                for j in range(math.floor(min(p[1] for p in q) - d.gz), math.ceil(max(p[1] for p in q) - d.gz) + 1):
                    for i in range(math.floor(min(p[0] for p in q) - d.gx), math.ceil(max(p[0] for p in q) - d.gx) + 1):
                        if 0 <= i < d.gw and 0 <= j < d.gh and d.land[j, i] not in skip and inside((i + d.gx + .5, j + d.gz + .5), q): d.land[j, i] = k; d.wild[j, i] = wild
            elif v in ('path', 'road'):
                w = float(f[1]); m = d.surfaces.index(f[2]); q = PT(f[3]); qx0, qx1, qz0, qz1 = min(a[0] for a in q) - 9, max(a[0] for a in q) + 9, min(a[1] for a in q) - 9, max(a[1] for a in q) + 9; near = lambda p, r: qx0 < p[0] < qx1 and qz0 < p[1] < qz1 and any(segd(p, q[k - 1], q[k])[0] < r for k in range(1, len(q)))
                for l, r in ((d.items, w / 2 + .5), (d.flat, w / 2 + .3), (d.lamps, w / 2 + .1), (d.cars, w / 2 + .9)):
                    for i in l:
                        if not gone(i.p) and near(i.p, r):
                            i.p = OUT
                            if l is d.lamps: i.over = OUT
                d.breaks(lambda p: near(p, w / 2 + .3), q, w / 2 + .3); d.weed(lambda p: near(p, w / 2 + 2.6)); d.strip(q, w / 2, m)
                if v == 'path': d.paths.append(O(w=w, pts=q))
                for i in range(1, len(q)):
                    L = dist(q[i - 1], q[i]); 
                    for a in np.arange(0, L + .01, .5):
                        p = lerp(q[i - 1], q[i], a / max(L, .01))
                        for x in np.arange(-w / 2 - 1, w / 2 + 1.01, .5):
                            u = ((q[i][0] - q[i - 1][0]) / max(L, .01), (q[i][1] - q[i - 1][1]) / max(L, .01)); g, h = math.floor(p[0] + u[1] * x - d.gx), math.floor(p[1] - u[0] * x - d.gz)
                            if 0 <= g < d.gw and 0 <= h < d.gh: d.wild[h, g] = 0
            elif v == 'drop': d.drops.append(O(p=XY(f[1]), w=float(f[2])))
            elif v == 'surf': q = PT(f[3]); assert len(q) == 4; d.surfs.append(O(m=d.surfaces.index(f[1]), top=int(f[2]), q=q))
            elif v == 'bays':
                # n bays side by side, the row's middle at c; a car noses in the way yaw points; so many in a hundred are taken; what's laid under them, or - if there's tarmac already.
                c = XY(f[1]); yaw = float(f[2]); k = int(f[3]); full = int(f[4]); d.courts = getattr(d, 'courts', []) + [c]; fw, r = fr(yaw); W, D = 2.5, 4.8; m = d.surfaces.index('line'); Q = lambda x, z: (c[0] + r[0] * x + fw[0] * z, c[1] + r[1] * x + fw[1] * z)
                def ln(x0, z0, x1, z1):
                    a, b = Q(x0, z0), Q(x1, z1); L = dist(a, b); e = ((b[1] - a[1]) / L * .05, -(b[0] - a[0]) / L * .05); d.surfs.append(O(m=m, top=3, q=[(a[0] + e[0], a[1] + e[1]), (b[0] + e[0], b[1] + e[1]), (b[0] - e[0], b[1] - e[1]), (a[0] - e[0], a[1] - e[1])]))
                for i in range(k + 1): x = (i - k / 2) * W; ln(x, -D / 2, x, D / 2)
                ln(-k * W / 2, D / 2, k * W / 2, D / 2)
                if f[5] != '-':
                    d.weed(lambda p: abs((p[0] - c[0]) * r[0] + (p[1] - c[1]) * r[1]) < k * W / 2 + 2.2 and abs((p[0] - c[0]) * fw[0] + (p[1] - c[1]) * fw[1]) < D / 2 + 2.2)
                    b = d.surfaces.index(f[5])
                    for i in range(k): x = (i - k / 2) * W; d.surfs.append(O(m=b, top=1, q=[Q(x, D / 2), Q(x + W, D / 2), Q(x + W, -D / 2 - .1), Q(x, -D / 2 - .1)]))
                for i in range(k):
                    x = (i - (k - 1) / 2) * W; h = thash(u32(int(math.floor(Q(x, 0)[0] * 10))), u32(int(math.floor(Q(x, 0)[1] * 10))))
                    if h % 100 < full: d.cars.append(O(p=Q(x, ((h >> 8) % 5 - 2) * .1), yaw=yaw if (h >> 12) % 4 else yaw + 180, k=(h >> 16) % 997, f=3 if (h >> 27) == 0 else 1))
            elif v == 'bound':
                q = PT(f[3]); k = d.boundKinds.index(f[1]); 
                for i in range(1, len(q)): d.bounds.append(O(kind=k, h=float(f[2]), a=q[i - 1], b=q[i], plot=-1))
            elif v == 'item': d.items.append(O(m=d.names.index(f[1]), p=XY(f[2]), yaw=float(f[3]), s=float(f[4])))
            elif v == 'lamp': d.lamps.append(O(p=XY(f[1]), over=XY(f[2]), main=0))
            elif v == 'shift':
                a = XY(f[2]); m = d.names.index(f[1]); q = min((i for i in d.items if i.m == m), key=lambda i: dist(i.p, a)); assert dist(q.p, a) < 1.5, f'line {n}: no {f[1]} there'; b = f[3].split(); q.p = XY(b[0]); q.yaw = float(b[1])
            elif v == 'building':
                a = XY(f[2]); p = min((i for i in d.plots if i.model < len(d.models) and d.models[i.model] == f[1]), key=lambda i: dist(i.house, a)); assert dist(p.house, a) < 3, f'line {n}: no {f[1]} there'; b = f[3].split(); c = XY(b[0]); turn = float(b[1]) - p.yaw; t = math.radians(turn); C_, S_ = math.cos(t), math.sin(t); o = p.house
                p.q = [(c[0] + (x - o[0]) * C_ + (z - o[1]) * S_, c[1] - (x - o[0]) * S_ + (z - o[1]) * C_) for x, z in p.q]; p.house = c; p.yaw = float(b[1]); w, l = d.size(p); fw, r = fr(p.yaw)
                for lst, m in ((d.items, 1.5), (d.flat, .5), (d.cars, 1), (d.lamps, .5)):
                    for i in lst:
                        x, z = i.p[0] - c[0], i.p[1] - c[1]
                        if abs(x * r[0] + z * r[1]) < w / 2 + m and abs(x * fw[0] + z * fw[1]) < l / 2 + m: i.p = OUT
                        if lst is d.lamps and gone(i.p): i.over = OUT
            elif v == 'yard':
                a = XY(f[1]); p = min(d.plots, key=lambda i: dist(i.house, a)); assert dist(p.house, a) < 1.5, f'line {n}: no house there'; p.q = PT(f[2]); assert len(p.q) == 4
            elif v == 'foot':
                q = PT(f[2]); s = [i for i in d.streets if i.name == f[1] and i.cls == 'Footpath'][0]; e = [i for i in d.edges if i.street == s.id]; assert len(e) == 1, f'line {n}: a path in one piece only'; e = e[0]
                for node, was, now in ((e.a, e.pts[0], q[0]), (e.b, e.pts[-1], q[-1])):
                    if dist(was, now) > .05: assert sum(node in (i.a, i.b) for i in d.edges) == 1, f'line {n}: that end is a junction'; d.nodes[node].p = now
                s.pts = q; e.pts = q; s.len = sum(dist(q[k - 1], q[k]) for k in range(1, len(q)))
            else: raise Exception(f'line {n}: what is {v}?')
    def weed(d, hit):
        """Patches of wild flowers and bare earth lie over the grass: none may lie over new tarmac. A play area's bark is bigger, and stays."""
        for s in d.surfs:
            if s.top >= 1 and s.q[0][0] < AWAY - 9 and d.surfaces[s.m] in ('meadow', 'soil') and hit(lerp(s.q[0], s.q[2], .5)) and dist(s.q[0], s.q[1]) * dist(s.q[1], s.q[2]) < 40: s.q = [(AWAY, AWAY)] * 4
    def strip(d, q, half, m):
        """Laid in short lengths, the corners mitred so both edges run on unbroken."""
        u = [((b[0] - a[0]) / max(.01, dist(a, b)), (b[1] - a[1]) / max(.01, dist(a, b))) for a, b in zip(q, q[1:])]; side = []
        for i in range(len(q)):
            a, b = u[max(0, i - 1)], u[min(len(u) - 1, i)]; x, z = a[1] + b[1], -a[0] - b[0]; L = math.hypot(x, z)
            if L < .2: x, z, L = a[1], -a[0], 1
            x /= L; z /= L; k = half / max(.5, x * a[1] - z * a[0]); side.append((x * k, z * k))
        for i in range(len(u)):
            n = max(1, math.ceil(dist(q[i], q[i + 1]) / 4)); l = [(p[0] - s[0], p[1] - s[1]) for p, s in zip(q[i:i + 2], side[i:i + 2])]; r = [(p[0] + s[0], p[1] + s[1]) for p, s in zip(q[i:i + 2], side[i:i + 2])]
            for k in range(n): d.surfs.append(O(m=m, top=1, q=[lerp(*l, k / n), lerp(*r, k / n), lerp(*r, (k + 1) / n), lerp(*l, (k + 1) / n)]))
    def inplot(d, p): return any(not o.fixed and abs(o.house[0] - p[0]) < 45 and abs(o.house[1] - p[1]) < 45 and inside(p, o.q) for o in d.plots)
    def cutpaths(d, hit, about):
        new = []; x0, x1, z0, z1 = min(p[0] for p in about), max(p[0] for p in about), min(p[1] for p in about), max(p[1] for p in about)
        for pa in d.paths:
            pts = pa.pts
            if max(p[0] for p in pts) < x0 or min(p[0] for p in pts) > x1 or max(p[1] for p in pts) < z0 or min(p[1] for p in pts) > z1: new.append(pa); continue
            run = []; pieces = []; cut = False
            for k in range(1, len(pts)):
                n = max(1, math.ceil(dist(pts[k - 1], pts[k]) * 2))
                for g in range(0 if k == 1 else 1, n + 1):
                    p = lerp(pts[k - 1], pts[k], g / n)
                    if hit(p): cut = True; pieces.append(run); run = []
                    else: run.append((p, g in (0, n)))
            pieces.append(run)
            if not cut: new.append(pa); continue
            for r in pieces:
                # Only its corners and its two ends.
                q = [p for i, (p, c) in enumerate(r) if c or i in (0, len(r) - 1)]
                if len(q) > 1 and dist(q[0], q[-1]) > .6: new.append(O(w=pa.w, pts=q))
        d.paths = new
    def breaks(d, hit, about, reach):
        more = []; x0, x1 = min(p[0] for p in about) - reach, max(p[0] for p in about) + reach; z0, z1 = min(p[1] for p in about) - reach, max(p[1] for p in about) + reach
        for b in d.bounds:
            if b.a[0] > AWAY - 9 or max(b.a[0], b.b[0]) < x0 or min(b.a[0], b.b[0]) > x1 or max(b.a[1], b.b[1]) < z0 or min(b.a[1], b.b[1]) > z1: continue
            L = dist(b.a, b.b); n = max(1, math.ceil(L / .2)); fro = -1; anyh = False; runs = []
            for k in range(n + 1):
                h = hit(lerp(b.a, b.b, k / n)); anyh |= h
                if not h and fro < 0: fro = k
                if (h or k == n) and fro >= 0:
                    to = k - 1 if h else k
                    if to > fro: runs.append((fro / n, to / n))
                    fro = -1
            if not anyh: continue
            if not runs: b.a = b.b = (AWAY, AWAY); continue
            a0, b0 = b.a, b.b
            for k, (s, t) in enumerate(runs):
                if k == 0: b.a, b.b = lerp(a0, b0, s), lerp(a0, b0, t)
                else: more.append(O(kind=b.kind, h=b.h, a=lerp(a0, b0, s), b=lerp(a0, b0, t), plot=b.plot))
        d.bounds += more

# ==================================================================== drawing
BIG = {'dkktgfjd': (9.4, 3.0), 'eiq97w2s': (9.4, 3.0), 'xxjwcyov': (10.73, 8), 'rl5wrk3s': (18.61, 16.3), 'w6ouipxg': (18, 10), 'pwr3fxs2': (18, 10), 'drivhh7v': (18, 10), '47jglnq8': (18, 10), 'container.0': (2.44, 6.06), 'container.1': (2.44, 6.06), 'container.2': (2.44, 6.06), 'container.3': (2.44, 6.06), 'container.4': (2.44, 6.06)}   # things in the plan's items as big as a building: across, deep
COL = {'none': (255, 0, 255), 'field': (196, 205, 140), 'green': (150, 196, 120), 'park': (120, 186, 110), 'allotments': (170, 160, 100), 'carpark': (150, 150, 158), 'yard': (176, 168, 158), 'service': (190, 180, 172), 'garages': (165, 160, 170), 'canalside': (160, 200, 150), 'riverside': (160, 200, 150), 'railside': (150, 160, 110), 'wood': (92, 140, 82), 'school': (140, 205, 160), 'cemetery': (140, 180, 140), 'pitch': (110, 200, 100), 'quay': (185, 185, 175), 'common': (180, 200, 120), 'dene': (110, 160, 95), 'water': (130, 175, 215), 'rail': (120, 80, 80), 'churchyard': (140, 175, 130), 'gap': (205, 200, 150), 'alley': (200, 190, 185), 'verge': (170, 205, 140), 'game': (235, 215, 200)}
SURF = {'tarmac': (105, 105, 110), 'flags': (200, 195, 185), 'concrete': (185, 185, 180), 'gravel': (205, 195, 165), 'line': (255, 255, 255), 'soil': (130, 100, 70), 'meadow': (170, 200, 95), 'setts': (140, 130, 130), 'lawn': (150, 215, 120), 'grass': (150, 215, 120), 'block': (190, 130, 110), 'patio': (215, 205, 190), 'yard': (190, 180, 170)}
def draw(d, x0, z0, x1, z1, k=5, out=None, grid=True, names=True, ids=True, marks=()):
    W, H = int((x1 - x0) * k), int((z1 - z0) * k); T = lambda p: ((p[0] - x0) * k, (z1 - p[1]) * k)
    lut = np.array([COL.get(n, (220, 220, 220)) for n in d.kinds] + [(0, 0, 0)] * (256 - len(d.kinds)), np.uint8); xs = np.clip(np.floor(x0 + (np.arange(W) + .5) / k - d.gx).astype(int), 0, d.gw - 1); zs = np.clip(np.floor(z1 - (np.arange(H) + .5) / k - d.gz).astype(int), 0, d.gh - 1)
    im = Image.fromarray(lut[d.land[np.ix_(zs, xs)]]); D = ImageDraw.Draw(im); near = lambda p, m=40: x0 - m < p[0] < x1 + m and z0 - m < p[1] < z1 + m
    for l, w in ((d.canal, 10), (d.burn, 4.4)): D.line([T(p) for p in l], fill=(100, 150, 205), width=int(w * k), joint='curve')
    D.line([T(p) for p in d.rail], fill=(120, 80, 80), width=int(8 * k))
    for p in d.plots:
        if near(p.house): D.polygon([T(q) for q in p.q], fill=(228, 240, 200) if p.id < d.n0['plots'] else (250, 230, 170), outline=(150, 160, 120))
    ss = [q for q in d.surfs if near(q.q[0])]; ss.sort(key=lambda q: q.top)
    for q in ss: D.polygon([T(c) for c in q.q], fill=SURF.get(d.surfaces[q.m], (200, 160, 220)))
    for cl in ('Footpath', 'BackLane'):
        for s in d.streets:
            if s.cls == cl: D.line([T(p) for p in s.pts], fill=(150, 120, 100) if cl == 'BackLane' else (120, 90, 150), width=max(1, int(s.w * k)), joint='curve')
    road = [s for s in d.streets if s.cls not in ('Footpath', 'BackLane') and any(near(p, 400) for p in s.pts)]
    for s in road: 
        for c, w in (((214, 208, 200), 2 * s.half),):
            D.line([T(p) for p in s.pts], fill=c, width=int(w * k), joint='curve')
    for n in d.nodes:
        if n.kind == 1 and near(n.p): r = HEADR(d, n) + 1.8; x, y = T(n.p); D.ellipse([x - r * k, y - r * k, x + r * k, y + r * k], fill=(214, 208, 200))
    for s in road: D.line([T(p) for p in s.pts], fill=(200, 90, 90) if s.cls == 'Game' else (78, 78, 84), width=int(s.w * k), joint='curve')
    for n in d.nodes:
        if n.kind == 1 and near(n.p): r = HEADR(d, n); x, y = T(n.p); D.ellipse([x - r * k, y - r * k, x + r * k, y + r * k], fill=(78, 78, 84))
    for p in d.paths:
        if len(p.pts) > 1 and any(near(q) for q in p.pts): D.line([T(q) for q in p.pts], fill=(120, 40, 160), width=max(1, k // 4))
    for l in d.netro:
        for a, b in zip(l, l[1:]):
            if near(a): D.line([T(a), T(b)], fill={0: (90, 60, 30), 1: (220, 120, 20), 2: (220, 120, 20), 3: (200, 190, 220)}[a[2]], width=int((7 if a[2] < 3 else 1) * k))
    for p in d.plots:
        if not near(p.house) or p.half == 2: continue
        f = d.foot(p); D.polygon([T(q) for q in f], fill=(196, 110, 80) if p.id < d.n0['plots'] else (235, 120, 30), outline=(60, 20, 10)); D.line([T(f[0]), T(f[1])], fill=(20, 40, 230), width=max(2, k // 2))
        if ids and k >= 5: D.text((T(p.house)[0] - 9, T(p.house)[1] - 5), str(p.id), fill=(255, 255, 255))
    BC = {'hedge': (20, 110, 30), 'fence': (120, 70, 20), 'wall': (150, 30, 30), 'palisade': (60, 60, 160), 'chain': (60, 60, 160), 'knee': (230, 160, 0)}
    for b in d.bounds:
        if near(b.a, 20) and d.boundKinds[b.kind] != 'grave': D.line([T(b.a), T(b.b)], fill=BC.get(d.boundKinds[b.kind], (80, 30, 90)), width=max(1, k // 3))
    for g in d.gates:
        if near(g.p) and g.w > .1: f, r = fr(g.yaw); D.line([T((g.p[0] - r[0] * g.w / 2, g.p[1] - r[1] * g.w / 2)), T((g.p[0] + r[0] * g.w / 2, g.p[1] + r[1] * g.w / 2))], fill=(0, 230, 230), width=max(2, k // 2))
    for q in d.items:
        if not near(q.p, 2): continue
        x, y = T(q.p); m = d.names[q.m]
        if m in BIG: r_ = [T(c) for c in rect(q.p, q.yaw, *BIG[m])]; D.polygon(r_, fill=(150, 100, 140) if not m.startswith('con') else (90, 110, 150), outline=(0, 0, 0)); D.line(r_[:2], fill=(20, 40, 230), width=2)
        else: D.ellipse([x - 2, y - 2, x + 2, y + 2], fill=(0, 90, 0) if m[:2] == 'nt' or m == 'bramble' else (160, 0, 160) if m not in ('bin.green', 'bin.blue', 'crop') else (0, 60, 60))
    for q in d.cars:
        if near(q.p, 2): D.polygon([T(c) for c in rect(q.p, q.yaw, 1.8, 4.2)], outline=(30, 30, 160))
    if names:
        done = []
        for s in d.streets:
            L = s.len; a = 0
            for i in range(1, len(s.pts)):
                m = lerp(s.pts[i - 1], s.pts[i], .5)
                if x0 + 2 < m[0] < x1 - 8 and z0 + 2 < m[1] < z1 - 2 and not any(dist(m, q) < 40 for q, n in done if n == s.id): x, y = T(m); t = f'{s.name}'; D.rectangle([x - 1, y - 6, x + 6 * len(t) + 1, y + 6], fill=(255, 255, 220)); D.text((x, y - 6), t, fill=(0, 0, 0)); done.append((m, s.id))
    if grid:
        st = 50 if (x1 - x0) > 120 else 20
        for g in range(math.ceil(x0 / st) * st, int(x1) + 1, st): D.line([T((g, z0)), T((g, z1))], fill=(0, 0, 0, 40), width=1); D.text((T((g, 0))[0] + 2, 1), str(g), fill=(0, 0, 0))
        for g in range(math.ceil(z0 / st) * st, int(z1) + 1, st): D.line([T((x0, g)), T((x1, g))], fill=(0, 0, 0), width=1); D.text((2, T((0, g))[1] + 1), str(g), fill=(0, 0, 0))
    for m in marks: x, y = T(m[:2]); r = (m[2] if len(m) > 2 else 6) * k; D.ellipse([x - r, y - r, x + r, y + r], outline=(255, 0, 200), width=3)
    if out: im.save(out)
    return im
def HEADR(d, n): return getattr(n, 'r', 7.5)
