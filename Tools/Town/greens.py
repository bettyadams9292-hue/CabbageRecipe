"""The country round the town and every green place in it: fields with their hedges and gates, farms, woods, the dene, parks, estate greens and verges.
Reads the plan (town.bytes) and what's been built on it since, and writes greens.bytes (read by Scripts/Game/Greens), with a map to look at.
python3 Tools/Town/greens.py [folder for greens.bytes and map.png, default Assets/HardGraft/Resources/World] [--nomap] [--models=folder] [--keep=file]
--models: another folder of GRN1 files to take sizes from (things not in Resources/Greens yet). --keep: ground to leave alone, default Resources/World/greens-keep.txt if it's there; a line each:
  area | x,z x,z x,z ...      a piece of ground (car park, turning head, building)
  way 2.4 | x,z x,z ...       a path or road that wide
  spot 3 | x,z x,z ...        round places, that far across
Same answer every time from the same files. A minute and a half; numpy, scipy and Pillow."""
import os, sys, math, struct, random, time
from collections import Counter, defaultdict
HERE = os.path.dirname(os.path.abspath(__file__)); exec(open(os.path.join(HERE, 'estates.py'), encoding='utf8').read().split('def drop(')[0])
from scipy.spatial import cKDTree
from PIL import ImageFilter
T0 = time.time(); say = lambda *a: print(f'[{time.time() - T0:5.0f}s]', *a, flush=True)
opt = {a[2:].split('=')[0]: a.split('=', 1)[1] for a in sys.argv[1:] if a.startswith('--') and '=' in a}; args = [a for a in sys.argv[1:] if not a.startswith('--')]; OUT = args[0] if args else R + 'World'; os.makedirs(OUT, exist_ok=True)

# ================================================================ the plan again, for the lists estates.py passes over
o = 8; [L(S) for _ in range(3)]; bkinds = L(S); surfaces = L(S); L(S); L(S); S()
L(lambda: (S(), u('B'), u('f'), u('f'), u('B'), S(), L(P))); nodes = L(lambda: (P(), u('B'))); L(lambda: (u('HHH'), L(P))); L(lambda: u('HBBBBHBffffii8f')); L(lambda: u('BB8f')); L(lambda: u('BB4fi')); doors = L(lambda: (u('H'), P(), u('f'), u('f'), u('f'))); L(lambda: u('H4f'))
cars = L(lambda: (P(), u('f'), u('H'), u('B'))); L(lambda: u('4fB')); signs = L(lambda: (S(), P(), u('f'))); flats = L(lambda: (u('H'), P(), u('f'))); stops = L(lambda: (u('H'), P(), u('f'), u('B'))); L(lambda: (P(), u('f'))); zebras = L(lambda: (u('H'), P(), u('f')))
SIZE = {f[:-6]: struct.unpack_from('<3f', open(R + 'Rebuilt/' + f, 'rb').read(24), 12) for f in os.listdir(R + 'Rebuilt') if f.endswith('.bytes')}
K = {k: i for i, k in enumerate(kinds)}

# ================================================================ what can be planted: how far each spreads (its crown, not its longest twig) and how tall it is
WHERE = {f[:-6]: os.path.join(d, f) for d in (opt.get('models'), R + 'Greens') if d and os.path.isdir(d) for f in sorted(os.listdir(d)) if f.endswith('.bytes')}
def model(n):
    """The first mesh of a GRN1 file: crown radius and height."""
    q = open(WHERE[n], 'rb').read(); a = 4
    for _ in 1, 2: a += 1 + q[a]
    a += 13; n_ = struct.unpack_from('<i', q, a)[0]; v = np.frombuffer(q, '<f4', n_ * 3, a + 12).reshape(-1, 3) if q[:4] == b'GRN1' else np.frombuffer(q, '<f4', n_ * 7, a + 12).reshape(-1, 7)[:, :3]; return float(np.percentile(np.hypot(v[:, 0], v[:, 2]), 97)), float(v[:, 1].max())
MODEL = {n: model(n) for n in sorted(WHERE) if open(WHERE[n], 'rb').read(4) in (b'GRN1', b'GRN2')}
# Things being made alongside this (Tools/Trees, farm): radius and height to go by until their files are there.
for n, r, h in [('fern.big', .6, .8), ('log.a', 1.8, .5), ('log.b', 1.4, .4), ('stump.a', .5, .5), ('log.pile', 1.8, 1.2), ('branch.heap', 1.5, .9), ('pole.dead', .8, 7), ('bale.round.a', 1, 1.2), ('bale.round.b', 1, 1.2), ('bale.wrap.black', .7, 1.2), ('bale.wrap.green', .7, 1.2), ('bale.square', 1.6, 1), ('bale.stack', 2.6, 2), ('straw.loose', 1.2, .2), ('swath', 1.8, .3), ('stile', 1.5, 1.6), ('post.old', .15, 1.2), ('gate.steel', 1.8, 1.2), ('gate.wood', 1.8, 1.2), ('fence.wire', 1.5, 1.2),
                ('trough', 1, .6), ('feeder', 1.2, 1.2), ('trailer', 3.6, 2), ('roller', 1.6, 1), ('tyres', 1.2, 1), ('sleeper.heap', 1.5, .8), ('barn.dutch', 9.5, 6), ('barn.shed', 13, 6), ('barn.stone', 7.5, 5), ('silage.clamp', 8, 2)]: MODEL.setdefault(n, (r, h))
HEDGE = ['hedge.a', 'hedge.b', 'hedge.sloe', 'hedge.hazel', 'hedge.high', 'hedge.cut']; SWATH = 3.3
LEAN = set(HEDGE) | {'log.a', 'log.b', 'stump.a', 'log.pile', 'branch.heap', 'bale.round.a', 'bale.round.b', 'bale.wrap.black', 'bale.wrap.green', 'bale.square', 'bale.stack', 'straw.loose', 'stile', 'swath', 'gate.steel', 'gate.wood', 'fence.wire', 'trough', 'feeder', 'trailer', 'roller', 'tyres', 'sleeper.heap', 'fern.big', 'briar'}   # stands on the slope

# ================================================================ measures: half-metre rasters of how far everything is from everything
F = 2; FW, FH = gw * F, gh * F
def ras(draw, up=False):
    i = Image.new('L', (FW, FH), 0); draw(ImageDraw.Draw(i)); return np.array(i) > 0
Q = lambda p: ((p[0] - gx) * F - .5, (p[1] - gz) * F - .5)
far = lambda m: (nd.distance_transform_edt(~m) / F).astype(np.float16) if m.any() else np.full((FH, FW), 999, np.float16)
def least(*a):
    r = a[0].astype(np.float16)
    for q in a[1:]: np.minimum(r, q, out=r)
    return r
fine = lambda a: a.repeat(F, 0).repeat(F, 1)
def lines(ls):   # each: width, points
    def f(d):
        for w, p in ls:
            q = [Q(k) for k in p]; len(q) > 1 and d.line(q, fill=1, width=max(1, round(w * F))); [d.ellipse([a - w * F / 2, b_ - w * F / 2, a + w * F / 2, b_ + w * F / 2], fill=1) for a, b_ in q]
    return ras(f)
def dots(ps): 
    m = np.zeros((FH, FW), bool)
    for x, z in ps:
        i, j = int((x - gx) * F), int((z - gz) * F)
        if 0 <= i < FW and 0 <= j < FH: m[j, i] = True
    return m
def at(a, x, z): return a[min(FH - 1, max(0, int((z - gz) * F))), min(FW - 1, max(0, int((x - gx) * F)))]
def at1(a, x, z): return a[min(gh - 1, max(0, int(z - gz))), min(gw - 1, max(0, int(x - gx)))]
coarse = lambda a: a[F // 2::F, F // 2::F]   # back to the plan's own metre
def rect(x, z, yaw, w, d):
    s, c = math.sin(yaw), math.cos(yaw); return [(x + a * c + e * s, z - a * s + e * c) for a, e in ((-w / 2, d / 2), (w / 2, d / 2), (w / 2, -d / 2), (-w / 2, -d / 2))]
polys = lambda ps: ras(lambda d: [d.polygon([Q(q) for q in p], fill=1) for p in ps])

ROADS = [s for s in streets if len(s[-1]) > 1 and s[1] != 6]; FOOT = [(s[2], s[-1]) for s in streets if len(s[-1]) > 1 and s[1] == 6] + [p for p in paths if len(p[1]) > 1]
road_m = lines([(s[2] + 2 * s[3], s[-1]) for s in ROADS]); dRoad = far(road_m); dLane = far(lines([(s[2] + 2 * s[3], s[-1]) for s in ROADS if s[1] in (0, 1)])); dMain = far(lines([(s[2] + 2 * s[3], s[-1]) for s in ROADS if s[1] in (0, 1, 4)]))
plot_m = polys([p[-1] for p in plots]); dPlot = far(plot_m)
SOLID = {'works', 'workshops', 'shops', 'offices', 'highstreet'}; dSolid = far(polys([p[-1] for p in plots if profs[p[2]] in SOLID])); homes = [p for p in plots if profs[p[2]] not in SOLID]; dHouse = far(dots([p[7] for p in homes]))
KEEP = opt.get('keep', R + 'World/greens-keep.txt'); keep_m = np.zeros((FH, FW), bool)
if os.path.exists(KEEP):
    for l in open(KEEP, encoding='utf8'):
        f = [q.strip() for q in l.split('|')]
        if len(f) < 2 or l[0] == '#': continue
        k, *w = f[0].split(); q = [tuple(map(float, v.split(','))) for v in f[1].split()]; keep_m |= polys([q]) if k == 'area' else lines([(float(w[0]), q)]) if k == 'way' else lines([(float(w[0]), [v]) for v in q])
    say('kept clear', round(keep_m.sum() / F / F), 'sq m, from', KEEP)
foot_m = keep_m | lines(FOOT) | polys([s[2:] for s in surfs]); dFoot = far(foot_m)
# pitches: the ground inside their lines, and a few yards run-off
_m = ras(lambda d: [d.polygon([Q(q) for q in s[2:]], fill=1) for s in surfs if surfaces[s[0]] == 'line' and kinds[land[min(gh - 1, max(0, int(s[2][1] - gz))), min(gw - 1, max(0, int(s[2][0] - gx)))]] in ('park', 'green', 'pitch', 'school', 'common')])
_l, _k = nd.label(nd.binary_dilation(_m, iterations=2)); pitch_m = np.zeros((FH, FW), bool)
for _i, _s in enumerate(nd.find_objects(_l)):
    if _s[0].stop - _s[0].start < 30 or _s[1].stop - _s[1].start < 30: continue
    from scipy.spatial import ConvexHull
    _j, _x = np.nonzero(_l[_s] == _i + 1); _h = np.c_[_x, _j][ConvexHull(np.c_[_x, _j]).vertices] + [_s[1].start, _s[0].start]; _im = Image.new('L', (FW, FH), 0); ImageDraw.Draw(_im).polygon([tuple(map(int, q)) for q in _h], fill=1); pitch_m |= np.array(_im) > 0
dPitch = far(pitch_m); say('pitches', int(nd.label(pitch_m)[1]))
hard_m = fine(np.isin(land, [K[k] for k in ('carpark', 'yard', 'service', 'garages', 'quay', 'game')])); dHard = far(hard_m)
# water: the plan's own, and the ponds dug since
ponds = [tuple(float(v) for v in l.split()[1:]) for l in open(R + 'World/waters.txt') if l.startswith('pond')]
def pond(p, m=0): x, z, a, b_, t, _ = p; t = math.radians(t); return [(x + (a + m) * math.cos(k) * math.cos(t) - (b_ + m) * math.sin(k) * math.sin(t), z + (a + m) * math.cos(k) * math.sin(t) + (b_ + m) * math.sin(k) * math.cos(t)) for k in np.linspace(0, 6.283, 40)]
def pond_any(p): return pond(p) + pond((p[0], p[1], p[2], p[3], -p[4], p[5]))   # whichever way its turn is meant
river_m = fine(land == K['water']); burn_m = lines([(4.4, burn)]); dBurn = far(burn_m); pond_m = ras(lambda d: [d.polygon([Q(q) for q in pond((p[0], p[1], p[2], p[3], s * p[4], 0))], fill=1) for p in ponds for s in (1, -1)]); dPond = far(pond_m)
water_m = river_m | burn_m | pond_m | lines([(10, canal)]) | polys([river]); dWater = far(water_m); dRiver = far(polys([river])); dCanal = far(lines([(10, canal)]))
# the Netro
track, halt = [], []; pts = []
for l in open(R + 'World/netro.txt', encoding='utf8'):
    f = l.split()
    if f and f[0] == 'line': pts.append([])
    elif f and f[0] == 'p': pts[-1].append((float(f[1]), float(f[2]), int(f[4])))
    elif f and f[0] == 'stop' and len(pts) == 1: halt.append(int(f[1]))
rail_m = lines([(.6, [a[:2], b_[:2]]) for l in pts for a, b_ in zip(l, l[1:]) if min(a[2], b_[2]) < 3 and math.dist(a[:2], b_[:2]) < 12]); dRail = np.minimum(far(rail_m), far(fine(land == K['rail'])) + 6); dHalt = far(dots([pts[0][k][:2] for k in halt if k < len(pts[0]) and pts[0][k][2] < 3]))
say('halts', [tuple(round(v) for v in pts[0][k][:2]) for k in halt if k < len(pts[0])])
# buildings put up since
built, bpaths = [], []
for l in open(R + 'World/estates.txt', encoding='utf8'):
    f = [q.strip() for q in l.split('|')]
    if len(f) < 3 or f[0] == 'swap' or l[0] == '#': continue
    x, z, a = map(float, f[1].split()); w, h, d = SIZE[f[0]]; built.append((f[0], rect(x, z, math.radians(a), w, d))); s_, c_ = math.sin(math.radians(a)), math.cos(math.radians(a)); way = [tuple(map(float, q.split(','))) for q in f[3].split()] if len(f) > 3 and f[3] else []
    if way: bpaths.append((2.6, [(x + s_ * d / 2, z + c_ * d / 2)] + way))
built_m = polys([b_[1] for b_ in built]); dBuilt = far(built_m); dBPath = far(lines(bpaths)) if bpaths else np.full((FH, FW), 999, np.float16)
# junctions, crossings, lamps, signs and all that stands about
dNode = far(dots([n[0] for n in nodes if n[1] in (3, 4)])); dZebra = far(dots([z[1] for z in zebras])); dLamp = far(dots([l[0] for l in lamps])); dSign = far(dots([s[1] for s in signs] + [s[1] for s in stops]))
SHRUB = {'lfdzx988', 'ns126', 'ns127', 'ns128', 'ns129', 'ns131', 'ns132', 'bramble'}
wildish = lambda n: n.startswith('nt') or n in SHRUB
PLANTED = [K[k] for k in ('field', 'green', 'park', 'pitch', 'canalside', 'riverside', 'railside', 'wood', 'school', 'cemetery', 'common', 'dene', 'churchyard', 'gap', 'verge')]
def old(i):
    """May an old plant go? Not a garden's, not a street tree by the kerb, not a park's limes."""
    n, (x, z) = names[items[i][0]], items[i][1]
    if not wildish(n) or at(plot_m, x, z) or at(dRoad, x, z) < .3 or at1(land, x, z) not in PLANTED: return False
    k = kinds[at1(land, x, z)]
    if n.startswith('ntlime') and k in ('park', 'verge', 'churchyard', 'cemetery'): return False
    return not (n.startswith('nt') and k == 'verge' and at(dRoad, x, z) < 2.6)
OLD = [i for i in range(len(items)) if old(i)]; oldset = set(OLD); keepers = [i for i in range(len(items)) if i not in oldset]
dThing = far(dots([items[i][1] for i in keepers if not wildish(names[items[i][0]])] + [c[0] for c in cars] + [g[1] for g in doors] + [f[1] for f in flats])); dTree = far(dots([items[i][1] for i in keepers if names[items[i][0]].startswith('nt')])); dShrub = far(dots([items[i][1] for i in keepers if names[items[i][0]] in SHRUB]))
FENCES = {bkinds.index(k) for k in ('hedge', 'rail', 'stone')}
OLDB = [i for i, g in enumerate(bounds) if g[4] == -1 and g[0] in FENCES and all(at1(land, g[2][0] + (g[3][0] - g[2][0]) * t, g[2][1] + (g[3][1] - g[2][1]) * t) == K['field'] for t in (.1, .5, .9))]; ob = set(OLDB)
dBound = far(lines([(.3, [g[2], g[3]]) for i, g in enumerate(bounds) if i not in ob]))
say('measured')

# ---- the lie of the land
yy, xx = np.mgrid[0:gh, 0:gw]; WX, WZ = xx + gx + .5, yy + gz + .5
HT = nd.map_coordinates(LH.astype(float) * lu, [((WZ - lz) / ls).ravel(), ((WX - lx) / ls).ravel()], order=1, mode='nearest').reshape(gh, gw); gzz, gxx = np.gradient(nd.gaussian_filter(HT, 4)); SLOPE = np.hypot(gxx, gzz)
def noise(size, seed):
    r = np.random.default_rng(seed); g = r.normal(size=(int(gh / size) + 5, int(gw / size) + 5)); q = nd.map_coordinates(g, [((yy) / size + 1.5).ravel(), (xx / size + 1.5).ravel()], order=3).reshape(gh, gw).astype(np.float32); return (q - q.mean()) / q.std()
N9, N22, N45, N90 = noise(9, 1), noise(22, 2), noise(45, 3), noise(90, 4); M9, M22, M45 = noise(9, 11), noise(22, 12), noise(45, 13); MIX = noise(30, 21) * .7 + noise(12, 22) * .6

# ================================================================ writing down what stands where
plants, wbounds = [], []
class Near:
    """Finds what's already been put down close by."""
    def __init__(s, c): s.c = c; s.d = {}
    def add(s, x, z, r): s.d.setdefault((int(x // s.c), int(z // s.c)), []).append((x, z, r))
    def clear(s, x, z, r, k, least=0):
        """Nothing nearer than k of the two spreads together."""
        a, b_ = int(x // s.c), int(z // s.c); g = s.d.get
        for i in (a - 1, a, a + 1):
            for j in (b_ - 1, b_, b_ + 1):
                for X, Z, q in g((i, j), ()):
                    m = max(least, k * (r + q)); 
                    if (X - x) * (X - x) + (Z - z) * (Z - z) < m * m: return False
        return True
trees, small, low = Near(18), Near(8), Near(4)
def put(n, x, z, yaw=None, s=1.0, tint=None, rr=random):
    if not (gx <= x < gx + gw - .1 and gz <= z < gz + gh - .1): return
    plants.append((n, x, z, rr.random() * 360 if yaw is None else yaw % 360, s, int(max(0, min(255, rr.gauss(128, 38)))) if tint is None else tint, 1 if n in LEAN else 0))
def tree(n, x, z, rr, s=None, k=.8, over=False):
    """One tree, if there's room for it there: trunk off everything, crown off the houses."""
    r0, h0 = MODEL[n]; s = s or rr.uniform(.84, 1.14)
    if h0 * s > 6 and at(TALL, x, z) < 0:
        if h0 * .8 <= 6: s = 5.95 / h0
        else: return False
    r = r0 * s
    if r > (at(TALL, x, z) if h0 * s > 6 else at(LOWT, x, z)): return False
    if not trees.clear(x, z, r, k): return False
    trees.add(x, z, r); put(n, x, z, None, s, None, rr); return True
def bush(n, x, z, rr, s=None, k=.62, off=1.0):
    r0, h0 = MODEL[n]; s = min(s or rr.uniform(.72, 1.15), 5.9 / h0); r = r0 * s
    if h0 * s > 3.6 and (at(dLamp, x, z) < 5 or at(dHouse, x, z) < 6.5): return False
    if r * .8 > at(ROOM, x, z) or (h0 * s > 1 and at(dNode, x, z) < 13): return False
    if not small.clear(x, z, r, k) or not trees.clear(x, z, 0, 0, off): return False
    small.add(x, z, r); put(n, x, z, None, s, None, rr); return True
def pick(rr, w):
    t = rr.random() * sum(q for _, q in w)
    for n, q in w:
        t -= q
        if t <= 0: return n
    return w[-1][0]
def spots(mask, per, rr):
    """So many tries per square metre, anywhere in a mask."""
    j, i = np.nonzero(mask); n = int(len(j) * per)
    for _ in range(n if len(j) else 0): k = int(rr.random() * len(j)); yield i[k] + gx + rr.random(), j[k] + gz + rr.random()

# ================================================================ the woods and farms of the country, before it's cut into fields
is_ = lambda *ks: np.isin(land, [K[k] for k in ks])
C = {k: coarse(v) for k, v in dict(road=dRoad, plot=dPlot, foot=dFoot, water=dWater, river=dRiver, rail=dRail, built=dBuilt, hard=dHard, burn=dBurn, pond=dPond, canal=dCanal, main=dMain, house=dHouse, node=dNode, pitch=dPitch).items()}
town = nd.distance_transform_edt(C['plot'] > 0); field = is_('field') & (C['plot'] > 0) & (C['road'] > 0) & (C['water'] > 0)
#            name            x     z    a    b   turn  how rough
WOODS = [('staith wood', -1295, -492, 118, 62, 6, .5), ('hill wood', -1425, 560, 78, 118, 14, .55), ('lane wood', -1078, 716, 86, 62, -12, .5), ('north plantation', 175, 868, 150, 30, 1, .16), ('ings wood', 895, 545, 74, 40, 36, .55), ('bypass wood', 1392, 505, 60, 122, 2, .5), ('north wood', -590, 868, 130, 36, 2, .45),
         ('lonnen copse', -1455, 60, 44, 34, 30, .6), ('mill copse', -1235, -262, 38, 27, -30, .6), ('coast copse', 960, 872, 62, 24, 0, .5), ('top spinney', -1290, 690, 26, 40, 20, .6), ('gill', -1010, -470, 30, 90, 0, .5), ('eastfield copse', 1375, -470, 52, 38, 10, .5), ('south belt', -1420, -300, 16, 74, -20, .3)]
wood = np.zeros((gh, gw), bool); PINE = np.zeros((gh, gw), bool); wood_at = {}
for n, x, z, a, b_, t, rough in WOODS:
    c, s = math.cos(math.radians(t)), math.sin(math.radians(t)); U, V = ((WX - x) * c + (WZ - z) * s) / a, (-(WX - x) * s + (WZ - z) * c) / b_
    m = (np.abs(U) ** 2.7 + np.abs(V) ** 2.7) ** (1 / 2.7) + rough * (.30 * N45 + .20 * M22 + .07 * N9) < 1.0; m &= field & (C['road'] > 3.5) & (C['plot'] > 7) & (C['built'] > 19)
    m = nd.binary_opening(m, iterations=5); lab, k = nd.label(m)
    if k: m = lab == 1 + int(np.argmax(np.bincount(lab.ravel())[1:]))
    wood |= m; wood_at[n] = m
    if 'plantation' in n: PINE |= m
    say(n, round(m.sum() / 1e4, 2), 'ha')
farmland = field & ~wood; FARMS = []
def farm_sites():
    """Nearly level, by a road, well off from the houses, one to each side of the country."""
    ok = farmland & (C['road'] > 2) & (C['rail'] > 12) & (C['water'] > 14) & (C['built'] > 20); W, D_ = 66, 52; blocked = ~ok
    clear = nd.distance_transform_edt(ok); out = []
    for name, x0, x1, z0, z1, reach in (('west lonnen', -1420, -1165, -75, 105, 90), ('hill farm', -1515, -1180, 640, 880, 45), ('burn head', -1125, -930, 800, 890, 60), ('east field', 1305, 1428, -470, 780, 90)):
        best = None
        for z in range(z0, z1, 4):
            for x in range(x0, x1, 4):
                if at1(clear, x, z) < 24 or at1(town, x, z) < 72: continue
                dr = at(dLane, x, z)
                if dr > reach + 32: continue
                i, j = int(x - gx), int(z - gz); gy, gx_ = at1(ry, x, z), at1(rx, x, z); nx, nz = gx_ - i, gy - j; l = math.hypot(nx, nz) or 1; yaw = math.atan2(nx / l, nz / l)   # its front looks at the road
                q = rect(x, z, yaw, W, D_); mask = Image.new('L', (gw, gh), 0); inside = all(at1(ok, x + (a * W / 2) * math.cos(yaw) + (e * D_ / 2) * math.sin(yaw), z - (a * W / 2) * math.sin(yaw) + (e * D_ / 2) * math.cos(yaw)) and gx + 2 < x + (a * W / 2) * math.cos(yaw) + (e * D_ / 2) * math.sin(yaw) < gx + gw - 2 for a in np.linspace(-1, 1, 9) for e in np.linspace(-1, 1, 7))
                if not inside: continue
                hs = [at1(HT, *p) for p in q] + [at1(HT, x, z)]; fall = max(hs) - min(hs); score = -fall * 9 - abs(dr - 32) * .35
                if fall < 3.4 and (best is None or score > best[0]): best = (score, x, z, yaw, fall, dr)
        say('farm', name, best and [round(v, 1) for v in best])
        if best: out.append((name, *best[1:4]))
    return out
_, (ry, rx) = nd.distance_transform_edt(C['road'] > 0, return_indices=True)
lanes = coarse(dLane); _, (ry, rx) = nd.distance_transform_edt(lanes > 0, return_indices=True); FARMS = farm_sites(); farm_m = np.zeros((gh, gw), bool)
for n, x, z, yaw in FARMS: farm_m |= coarse(polys([rect(x, z, yaw, 66, 52)]))

# ================================================================ fields: cut and cut again by crooked lines, as the commons were
rf = random.Random('enclosure'); wob = N9 * .35 + N22 * .5
base = farmland & ~farm_m & (C['road'] > 2.3 + np.clip(wob, -.4, .8)) & (C['plot'] > 2.0) & (C['rail'] > 9.5) & (C['water'] > 5) & (C['river'] > 13 + 4 * N22) & (C['built'] > 9) & (C['foot'] > .4) & (C['hard'] > 1.5) & (C['pond'] > 7 + 3 * N22) & (nd.distance_transform_edt(~wood) > 1.5) & (nd.distance_transform_edt(~farm_m) > 1)
base = nd.binary_closing(base, iterations=2) & farmland & ~farm_m & (C['foot'] > 0) & (C['rail'] > 8.5); ins = nd.distance_transform_edt(base); core = nd.distance_transform_edt(~(ins > 11)) < 11.5; base &= core; lab, k = nd.label(base); sizes = np.bincount(lab.ravel())
for i in range(1, k + 1):
    if sizes[i] < 3000: base[lab == i] = False
lab, k = nd.label(base); label = np.zeros((gh, gw), np.int32); cuts = []; done = []
def want(x, z): d = at1(town, x, z); return (8000 + 56000 * min(1, d / 230) ** 1.1) * math.exp(rf.gauss(0, .38))
def shape(px, pz):
    c = np.cov(np.vstack([px, pz])) if len(px) > 3 else np.eye(2); w, v = np.linalg.eigh(c); return math.sqrt(max(w[1], 1e-6) / max(w[0], 1e-6)), v[:, 1]
def cut(cells):
    """cells: (n, 2) world points of one piece of land. Divides it or leaves it a field."""
    n = len(cells); mx, mz = cells.mean(0); asp, ax = shape(cells[:, 0], cells[:, 1])
    if n < 11000 or (n < min(45000, want(mx, mz) * (1.0 if asp < 2.6 else .8)) ): done.append(cells); return
    sub = cells[::max(1, n // 1500)]; best = None
    gx_, gz_ = at1(nd_gx, mx, mz), at1(nd_gz, mx, mz)
    for _ in range(46):
        a = math.atan2(ax[1], ax[0]) + math.radians(rf.gauss(0, 15 if asp > 1.6 else 45)); d = np.array([math.cos(a), math.sin(a)]); t = sub @ d; c = np.quantile(t, rf.uniform(.33, .67)); A, B = sub[t < c], sub[t >= c]
        if min(len(A), len(B)) * n / len(sub) < 5500: continue
        across = sub[np.abs(t - c) < 4] @ np.array([-d[1], d[0]]); length = np.ptp(across) if len(across) > 1 else 1; fill = len(across) / max(1, length); s = max(shape(*A.T)[0], 1) + max(shape(*B.T)[0], 1); s += length / math.sqrt(n) * 1.1 + rf.random() * .7 - .4 * abs(d[0] * gx_ + d[1] * gz_) / (math.hypot(gx_, gz_) + 1e-6)
        if best is None or s < best[0]: best = (s, d, c, length)
    if best is None: done.append(cells); return
    _, d, c, length = best; e = np.array([-d[1], d[0]]); mid = (cells @ e).mean(); a1 = rf.uniform(.012, .04) * length; l1, p1 = length * rf.uniform(.22, .5), rf.random() * 6.3; bend = rf.uniform(-.11, .11); kn = rf.gauss(0, length * .1); dog, dk, dw = (rf.uniform(4, 11) * rf.choice((-1, 1)) if rf.random() < .45 else 0), rf.gauss(0, length * .2), rf.uniform(3, 9)
    off = lambda v: a1 * np.sin(v / l1 * 2 + p1) + bend * np.abs(v - kn) + dog / 2 * np.tanh((v - dk) / dw) + .5 * np.sin(v / 7.3 + p1)
    v = cells @ e - mid; side = cells @ d - c - off(v) >= 0; vs = np.arange(-length * .9 - 40, length * .9 + 40, 1.0); line = np.outer(c + off(vs), d) + np.outer(mid + vs, e)
    own = np.zeros((gh, gw), bool); ii = (cells - [gx, gz]).astype(int); own[ii[:, 1], ii[:, 0]] = True; cuts.append((line, (ii[:, 0].min(), ii[:, 1].min(), own[ii[:, 1].min():ii[:, 1].max() + 1, ii[:, 0].min():ii[:, 0].max() + 1].copy())))
    for m in (side, ~side):
        w = np.zeros(own.shape, bool); w[ii[m, 1], ii[m, 0]] = True; l, q = nd.label(w)
        for i in range(1, q + 1):
            j_, i_ = np.nonzero(l == i); cut(np.c_[i_ + gx + .5, j_ + gz + .5])
nd_gx, nd_gz = gxx, gzz
for i in range(1, k + 1): j_, i_ = np.nonzero(lab == i); cut(np.c_[i_ + gx + .5, j_ + gz + .5])
done.sort(key=lambda c: -len(c)); crumbs = [c for c in done if len(c) < 1800]; done = [c for c in done if len(c) >= 1800]
for n, c in enumerate(done): label[(c[:, 1] - gz).astype(int), (c[:, 0] - gx).astype(int)] = n + 1
# a crumb goes in with the field beside it
for c in crumbs:
    m = np.zeros((gh, gw), bool); m[(c[:, 1] - gz).astype(int), (c[:, 0] - gx).astype(int)] = True; q = np.bincount(label[nd.binary_dilation(m, iterations=2)].ravel(), minlength=2); q[0] = 0
    if q.max() > 0: label[m] = int(q.argmax())
# copses in odd corners, where the lines meet
NF = len(done); say('fields', NF, 'ha', [round((label == i + 1).sum() / 1e4, 1) for i in range(NF)]); rc = random.Random('corners'); corner = []
for n in range(9000):
    x, z = gx + 6 + rc.random() * (gw - 12), gz + 6 + rc.random() * (gh - 12); i, j = int(x - gx), int(z - gz)
    if not base[j, i]: continue
    w = label[max(0, j - 4):j + 5, max(0, i - 4):i + 5]
    if len(set(np.unique(w)) - {0}) >= 3 and at1(town, x, z) > 40 and all(math.dist((x, z), c) > 210 for c in corner): corner.append((x, z))
dW0 = nd.distance_transform_edt(~wood); corner = [c for c in corner if at1(dW0, *c) > 60][:9]
for x, z in corner:
    a = rc.uniform(13, 23); m = (np.hypot(WX - x, WZ - z) + 4.5 * M22 + 2 * N9 < a) & (label > 0); wood |= m
# and belts of trees along a few of the hedges, against the wind
rc.shuffle(cuts_ := list(range(len(cuts)))); belts = 0; belt = np.zeros((gh, gw), bool)
for k_ in cuts_:
    line, (i0, j0, own) = cuts[k_]; keep = [p for p in line if 0 <= int(p[1] - gz) - j0 < own.shape[0] and 0 <= int(p[0] - gx) - i0 < own.shape[1] and own[int(p[1] - gz) - j0, int(p[0] - gx) - i0]]
    if belts >= 6 or len(keep) < 110 or len(keep) > 330: continue
    m = coarse(lines([(1, [tuple(p) for p in keep[6:-6:4]])])); d = nd.distance_transform_edt(~m); m = (d < 7.5 + 1.6 * M22) & (label > 0)
    if (m & (nd.distance_transform_edt(~(wood | belt)) < 45)).sum() > 300: continue
    belt |= m; belts += 1
wood |= belt; wood &= (C['road'] > 3) & (C['foot'] > .5); label[wood] = 0; dW = nd.distance_transform_edt(~wood)
for i in range(1, NF + 1):   # cut in two by a belt or a copse: the crumb goes back to rough
    l, q = nd.label(label == i)
    if q > 1: z_ = np.bincount(l.ravel()); z_[0] = 0; label[(l > 0) & (l != z_.argmax())] = 0
say('farm, copses, belts', len(FARMS), len(corner), belts)

# ---------------------------------------------------------------- what each is under this year
FIELD = {}; size = np.bincount(label.ravel(), minlength=NF + 1); adj = defaultdict(set)
for di, dj in ((7, 0), (0, 7), (5, 5), (5, -5)):
    A = label[max(0, -dj):gh - max(0, dj), :gw - di]; B = label[max(0, dj):gh - max(0, -dj), di:]; q = (A != B) & (A > 0) & (B > 0)
    for a, b_ in set(zip(A[q].tolist(), B[q].tolist())): adj[a].add(b_); adj[b_].add(a)
PASTURE, CUT, STUBBLE, PLOUGH, CORN, ROUGH, ROOTS, MEADOW = range(8); TYPES = ['pasture', 'cut', 'stubble', 'plough', 'winter corn', 'rough grazing', 'roots', 'meadow']; tally = Counter(); rt = random.Random('this year')
def lie(cells):
    """The way its longest side runs, in degrees like a yaw."""
    from scipy.spatial import ConvexHull
    h = cells[ConvexHull(cells).vertices]; best = None
    for a, b_ in zip(h, np.roll(h, -1, 0)):
        d = b_ - a; l = math.hypot(*d)
        if l < 4: continue
        d = d / l; w = np.ptp(h @ np.array([-d[1], d[0]])); q = np.ptp(h @ d)
        for s, k_ in ((w * q * (1 if q >= w else 1.02), (d if q >= w else np.array([-d[1], d[0]]))),):
            if best is None or s < best[0]: best = (s, k_)
    return math.degrees(math.atan2(best[1][0], best[1][1])) % 180
for i in range(1, NF + 1):
    if size[i] < 900: label[label == i] = 0; continue
    j_, i_ = np.nonzero(label == i); c = np.c_[i_ + gx + .5, j_ + gz + .5]; mx, mz = c.mean(0); dt, wet, sl, ha = town[j_, i_].mean(), (C['water'][j_, i_] < 45).mean(), SLOPE[j_, i_].mean(), len(c) / 1e4; near_town = max(0, 1 - dt / 170); high = mx < -1180 and mz > 380
    w = {PASTURE: 1.3 + 3.2 * near_town + 2.2 * wet, CUT: 1.5 + .5 * near_town, STUBBLE: 1.5 * min(1, ha / 1.6) * (1 - wet), PLOUGH: 1.15 * min(1, ha / 1.8) * (1 - wet) * (1 - near_town), CORN: 1.45 * min(1, ha / 1.8) * (1 - wet) * (1 - near_town * .6), ROUGH: .25 + 2.6 * wet + 16 * max(0, sl - .06) + 1.6 * high, ROOTS: .8 * min(1, ha / 1.4) * (1 - wet), MEADOW: .35 + .7 * near_town}
    if sl > .11: [w.__setitem__(t, w[t] * .15) for t in (STUBBLE, PLOUGH, CORN, ROOTS)]
    for t in w: w[t] = max(w[t], .01) * (.05 if any(FIELD.get(a, (9,))[0] == t for a in adj[i]) else 1) / (1 + .22 * tally[t])
    t = pick(rt, list(w.items())); tally[t] += 1; FIELD[i] = (t, lie(c), rt.random(), mx, mz, ha)
say('under', {TYPES[t]: n for t, n in tally.items()}, 'land in fields', round((label > 0).sum() / 1e4, 1), 'ha')

# ================================================================ the lines between them: hedge, wall and wire
def runs(line, ok, least=8):
    out, r = [], []
    for p in line:
        if ok(p): r.append(p)
        else:
            if len(r) >= least: out.append(np.array(r))
            r = []
    if len(r) >= least: out.append(np.array(r))
    return out
def outline(m):
    """The edges of a mask as smooth lines a metre a step."""
    a = np.pad(m, 1).astype(np.int8); nxt = {}
    J, I = np.nonzero(a[1:, :] != a[:-1, :])   # edges between rows: run along x
    for j, i in zip(J.tolist(), I.tolist()): p, q = (i, j + 1), (i + 1, j + 1); (nxt.setdefault(p, []).append(q) if a[j + 1, i] else nxt.setdefault(q, []).append(p))
    J, I = np.nonzero(a[:, 1:] != a[:, :-1])
    for j, i in zip(J.tolist(), I.tolist()): p, q = (i + 1, j), (i + 1, j + 1); (nxt.setdefault(q, []).append(p) if a[j, i + 1] else nxt.setdefault(p, []).append(q))
    out = []
    while nxt:
        p = next(iter(nxt)); r = [p]
        while p in nxt:
            q = nxt[p].pop()
            if not nxt[p]: del nxt[p]
            p = q; r.append(p)
        if len(r) > 60:
            v = np.array(r[:-1], float); v = nd.gaussian_filter1d(v, 2.6, axis=0, mode='wrap'); v = np.vstack([v, v[:1]]); d = np.r_[0, np.cumsum(np.hypot(*np.diff(v, axis=0).T))]; t = np.arange(0, d[-1], 1.0); out.append(np.c_[np.interp(t, d, v[:, 0]) + gx - 1, np.interp(t, d, v[:, 1]) + gz - 1])
    return out
LINES = []   # each: points a metre apart, what sort, fields either side
def beside(p, q, n):
    a = {at1(label, p[0] + n[0] * r, p[1] + n[1] * r) for r in (3, 5, 7)} - {0}; b_ = {at1(label, p[0] - n[0] * r, p[1] - n[1] * r) for r in (3, 5, 7)} - {0}; return (min(a) if a else 0), (min(b_) if b_ else 0)
high = lambda x, z: x < -1175 + 30 * at1(M45, x, z) and z > 385
for line, (i0, j0, own) in cuts:
    def in_(p):
        j, i = int(p[1] - gz) - j0, int(p[0] - gx) - i0; return 0 <= j < own.shape[0] and 0 <= i < own.shape[1] and own[j, i] and not at1(wood, *p)
    for r in runs(line, in_): LINES.append([r, 'wall' if high(*r[len(r) // 2]) else 'hedge' if rf.random() < .86 else 'wire'])
whole = label > 0; whole = nd.binary_closing(whole, iterations=3) & (base | whole) & ~wood; dF = nd.distance_transform_edt(~farm_m)
for line in outline(whole):
    def sort(p):
        x, z = p
        if x < gx + 3 or x > gx + gw - 3 or z > gz + gh - 3 or z < gz + 3: return ''
        c = {'farm': at1(dF, x, z) - 1.5, 'wood': at1(dW, x, z) - .5, 'road': at(dRoad, x, z) - 1.2, 'plot': at(dPlot, x, z) - .6, 'rail': at(dRail, x, z) - 9, 'water': min(at(dWater, x, z) - 5, at(dRiver, x, z) - 13), 'pond': at(dPond, x, z) - 7, 'path': at(dFoot, x, z)}; k_ = min(c, key=c.get); return k_ if c[k_] < 9 else 'other'
    ks = [sort(p) for p in line]; n = len(ks); ks = [Counter(ks[(i + d) % n] for d in range(-7, 8)).most_common(1)[0][0] for i in range(n)]; a = 0
    while a < n:
        b_ = a
        while b_ < n and ks[b_] == ks[a]: b_ += 1
        r = line[a:min(n, b_ + 1)]; k_ = ks[a]; a = b_; c = 0
        while c < len(r):   # a boundary was never all planted in one go
            m = c + int(rf.uniform(55, 150)); m = len(r) if len(r) - m < 25 else m; s = r[c:m + 1]; c = m; x, z = s[len(s) // 2]; hi = high(x, z)
            if len(s) < 7 or not k_: continue
            LINES.append([s, 'wall' if hi and k_ in ('road', 'other', 'farm', 'path') else {'road': 'hedge', 'other': 'hedge', 'farm': 'rail', 'wood': 'wire' if rf.random() < .7 else 'none', 'plot': pick(rf, [('hedge', 5), ('wild', 3), ('wire', 2)]), 'rail': 'hedge' if rf.random() < .55 else 'wire', 'water': pick(rf, [('wire', 4), ('hedge', 3), ('none', 2)]), 'pond': 'none' if rf.random() < .5 else 'rail', 'path': 'hedge' if rf.random() < .5 else 'rail'}[k_]]); LINES[-1].append(k_)
for l in LINES:
    if len(l) == 2: l.append('field')
say('boundaries', len(LINES), {k_: round(sum(len(l[0]) for l in LINES if l[1] == k_)) for k_ in ('hedge', 'wall', 'wire', 'rail', 'wild', 'none')})

# ---------------------------------------------------------------- gates: every field reached from a road, a farm or the next field
HROOMG = least(dRoad, dFoot, dPlot, dWater); GATES = []; rg = random.Random('gates'); reached = {}; gate_at = Near(40); mud = np.zeros((gh, gw), bool); track_w = np.zeros((gh, gw), bool)
def normal(r, k_): a, b_ = r[max(0, k_ - 3)], r[min(len(r) - 1, k_ + 3)]; d = b_ - a; d = d / (math.hypot(*d) or 1); return d, np.array([-d[1], d[0]])
def gate(l, k_, f0, f1, why):
    r = LINES[l][0]; d, n = normal(r, k_); x, z = r[k_]
    if not gate_at.clear(x, z, 0, 0, 14) or at(dNode, x, z) < 16 or at(dBound, x, z) < 1.5 or at(dLamp, x, z) < 2 or at(dRail, x, z) < 9.5 or at(dHalt, x, z) < 28 or at(HROOMG, x, z) < 1.6: return False
    gate_at.add(x, z, 0); open_ = rg.random() < (.5 if why != 'road' else .35); GATES.append(dict(line=l, k=k_, x=x, z=z, d=d, n=n, open=open_, fields=(f0, f1), why=why)); return True
def options(i, road):
    for l, (r, sort, by) in enumerate(LINES):
        if (by == 'road') != road or by in ('plot', 'water', 'rail', 'pond', 'wood') or len(r) < 14: continue
        for k_ in range(6, len(r) - 6, 3):
            _, n = normal(r, k_); a, b_ = beside(r[k_], None, n)
            if i in (a, b_): yield l, k_, a, b_, min(k_, len(r) - k_)
opt_r, opt_f = defaultdict(list), defaultdict(list)
for l, (r, sort, by) in enumerate(LINES):
    if len(r) < 14 or by in ('plot', 'water', 'rail', 'pond', 'wood'): continue
    for k_ in range(6, len(r) - 6, 2):
        _, n = normal(r, k_); a, b_ = beside(r[k_], None, n)
        for i in {a, b_} - {0}: (opt_r if by in ('road', 'farm') else opt_f)[i].append((l, k_, a, b_, min(k_, len(r) - k_)))
def choose(l): return sorted(l, key=lambda q: abs(q[4] - 12) + rg.random() * 30)[:40]   # a gate's by the corner of its field, more often than not
for i in FIELD:
    for q in choose(opt_r[i]):
        if gate(q[0], q[1], i, 0, 'road'): reached[i] = 'road'; break
go = True
while go:
    go = False
    for i in sorted(FIELD, key=lambda i: rg.random()):
        if i in reached: continue
        for q in choose([q for q in opt_f[i] if (q[2] if q[3] == i else q[3]) in reached]):
            if gate(q[0], q[1], i, q[2] if q[3] == i else q[3], 'field'): reached[i] = 'field'; go = True; break
    if not go:   # a block with no way in at all: from outside, by whatever it has
        for i in sorted(FIELD, key=lambda i: -FIELD[i][5]):
            if i in reached: continue
            q = next((q for q in choose([q for q in opt_f[i] if 0 in q[2:4]]) if gate(q[0], q[1], i, 0, 'out')), None)
            if q: reached[i] = 'out'; go = True; break
for i in FIELD:
    if reached.setdefault(i, 'none') == 'none': FIELD[i] = (MEADOW, *FIELD[i][1:])   # nobody can get a tractor to it: left to grow
for i in FIELD:   # and a second here and there, through to a neighbour
    if rg.random() < .42:
        for q in choose([q for q in opt_f[i] if q[2] and q[3]]):
            if gate(q[0], q[1], i, q[2] if q[3] == i else q[3], 'field'): break
say('gates', Counter(g['why'] for g in GATES), 'reached', Counter(reached.values()))
def wear(pts_, wide, dst, gap=0, fade=False, rr=rg):
    """Wheel marks or a trodden way along some points."""
    p = np.array(pts_, float); d = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; n = int(d[-1] * 2) + 1
    for t in np.linspace(0, d[-1], n):
        x, z = np.interp(t, d, p[:, 0]), np.interp(t, d, p[:, 1]); a, b_ = np.interp(t + .5, d, p[:, 0]) - np.interp(t - .5, d, p[:, 0]), np.interp(t + .5, d, p[:, 1]) - np.interp(t - .5, d, p[:, 1]); l = math.hypot(a, b_) or 1
        if fade and rr.random() < (t / d[-1]) ** 1.6 * .8: continue
        for s in ((-gap / 2, gap / 2) if gap else (0,)):
            for q in np.arange(-wide / 2, wide / 2 + .01, .5):
                i, j = int(x - b_ / l * (s + q) - gx), int(z + a / l * (s + q) - gz)
                if 0 <= i < gw and 0 <= j < gh: dst[j, i] = True
through = set(); by_field = defaultdict(list); [by_field[f_].append(g) for g in GATES for f_ in g['fields'] if f_]
def into(g, f_, k_): s_ = 1 if at1(label, g['x'] + g['n'][0] * 5, g['z'] + g['n'][1] * 5) == f_ else -1; return np.array([g['x'], g['z']]) + g['n'] * s_ * k_
for f_, gs in by_field.items():   # the way the tractor goes, gate to gate
    for a, b_ in zip(gs, gs[1:]):
        l = math.dist((a['x'], a['z']), (b_['x'], b_['z'])); p0, p1, p2, p3 = into(a, f_, 0), into(a, f_, l * .33), into(b_, f_, l * .33), into(b_, f_, 0); t = np.linspace(0, 1, 40)[:, None]; q = (1 - t) ** 3 * p0 + 3 * (1 - t) ** 2 * t * p1 + 3 * (1 - t) * t * t * p2 + t ** 3 * p3
        if rg.random() < .75 and l > 25 and np.hypot(*np.diff(q, axis=0).T).sum() < 1.1 * l and all(at1(label, *v) == f_ for v in q[4:-4]): wear(q, .8, track_w, 2.2); through |= {(id(a), f_), (id(b_), f_)}
for g in GATES:
    x, z, n, d = g['x'], g['z'], g['n'], g['d']; r = rg.uniform(2.6, 5); i, j = int(x - gx), int(z - gz)
    for jj in range(max(0, j - 7), min(gh, j + 8)):
        for ii in range(max(0, i - 7), min(gw, i + 8)):
            if math.hypot(ii - i, jj - j) + 1.3 * N9[jj, ii] < r: mud[jj, ii] = True
    for f_ in g['fields']:
        if not f_ or (id(g), f_) in through: continue
        side = 1 if at1(label, x + n[0] * 5, z + n[1] * 5) == f_ else -1; fx, fz = FIELD[f_][3:5]; c = np.array([x, z]); a = c + n * side * 9; to = np.array([fx, fz]) - a; to = to / (math.hypot(*to) or 1); reach = rg.uniform(28, 75); turn = rg.uniform(-.5, .5); P_ = [c, c + n * side * 5]
        q, h = a.copy(), to * .5 + n * side * .5
        for s in range(int(reach / 4)):
            h = h + np.array([-h[1], h[0]]) * turn * .07; h /= math.hypot(*h); q = q + h * 4
            if at1(label, *q) != f_: break
            P_.append(q.copy())
        if len(P_) > 2: wear(P_, .8, track_w, 2.2, True)
    if g['why'] == 'road':   # over the verge to the tarmac
        side = -1 if at1(label, x + n[0] * 5, z + n[1] * 5) == g['fields'][0] else 1; wear([(x, z), (x + n[0] * side * 6, z + n[1] * side * 6)], 3.2, mud)

# ---------------------------------------------------------------- the farms themselves
SOLIDS = []; rb = random.Random('farms'); yard = np.zeros((gh, gw), bool); FARMPROPS = []
for k_, (n, x, z, yaw) in enumerate(FARMS):
    s, c = math.sin(yaw), math.cos(yaw); m = -1 if k_ % 2 else 1; W_ = lambda a, e: (x + m * a * c + e * s, z - m * a * s + e * c)   # a along its front, e towards the road
    lay_ = [[('barn.shed', -5, -15, 0), ('silage.clamp', 20, -17, 0), ('barn.dutch', -26, 5, 90), ('barn.stone', 19, 15, 0), ('bale.stack', -27, 19, 90), ('bale.stack', -22.5, 19, 90), ('trailer', 3, 2, 35), ('roller', 28, 3, 80), ('tyres', 28, -9, 0), ('tyres', 11, -8, 0), ('sleeper.heap', -14, 21, 5), ('trough', 8, -7, 90)],
            [('barn.stone', -22, 15, 0), ('barn.stone', -28, -1, 90), ('barn.shed', 2, -16, 0), ('barn.dutch', 25, -4, 90), ('bale.stack', 25, 11, 0), ('silage.clamp', -23, -18, 0), ('trailer', 14, 0, 85), ('feeder', -8, -6, 0), ('tyres', -14, -13, 0), ('roller', 17, -18, 0), ('sleeper.heap', 16, 19, 80)]][k_ % 2]
    for q, a, e, t in lay_:
        px, pz = W_(a, e); w, d = {'barn.shed': (24, 12), 'barn.dutch': (18, 9), 'barn.stone': (14, 6), 'silage.clamp': (14, 8), 'trailer': (2.5, 9), 'bale.stack': (5.2, 2.7)}.get(q, (2.4, 2.4)); ya = yaw + math.radians(m * t); FARMPROPS.append((q, px, pz, math.degrees(ya))); SOLIDS.append((q, rect(px, pz, ya, w, d)))
    inner = coarse(polys([rect(x, z, yaw, 60, 46)])); yard |= inner & (nd.distance_transform_edt(inner) + N9 * 1.6 > 2.2)
    i_, j_ = int(x - gx), int(z - gz); e = W_(-2, 26); i, j = int(e[0] - gx), int(e[1] - gz); q = (rx[j, i] + gx + .5, ry[j, i] + gz + .5); wear([W_(-2, 10), e, ((e[0] + q[0]) / 2, (e[1] + q[1]) / 2), q], 4.2, yard)
    # its own wall or rails, open at the road
    for a, b_ in (((-33, 26), (-5.5, 26)), ((1.5, 26), (33, 26)), ((33, 26), (33, -26)), ((33, -26), (-33, -26)), ((-33, -26), (-33, 26))):
        a, b_ = W_(*a), W_(*b_); wbounds.append((1 if n in ('hill farm', 'west lonnen') else 2, 1.2, *a, *b_))
farmway = yard & ~farm_m; label[farmway] = 0
solid_m = polys([q for _, q in SOLIDS]) if SOLIDS else np.zeros((FH, FW), bool)

# ================================================================ ways worn through the woods and across the greens
WOODK = is_('wood', 'dene') & (C['road'] > .5) & (C['plot'] > 0) & (C['water'] > 0) & (C['hard'] > 0); worn = np.zeros((gh, gw), bool); rw = random.Random('ways')
def ramble(m, a, b_, wide=1.3, wander=9):
    """A path nobody laid, from a to b."""
    a, b_ = np.array(a, float), np.array(b_, float); l = math.dist(a, b_); n = max(4, int(l / 14)); d = (b_ - a) / l; e = np.array([-d[1], d[0]]); ph = rw.random() * 6; q = [a + (b_ - a) * t + e * (wander * math.sin(t * 5 + ph) + rw.gauss(0, wander * .25)) * math.sin(math.pi * t) for t in np.linspace(0, 1, n)]; v = np.array(q); t = np.linspace(0, 1, n); f = np.linspace(0, 1, n * 6)
    s = np.c_[np.interp(f, t, v[:, 0]), np.interp(f, t, v[:, 1])]; s = nd.gaussian_filter1d(s, 3, axis=0, mode='nearest'); tmp = np.zeros((gh, gw), bool); wear(s, wide, tmp); worn[tmp & m] = True
for n, m in wood_at.items():
    if m.sum() < 5000: continue
    j_, i_ = np.nonzero(m); p = np.c_[i_ + gx, j_ + gz]
    for t in range(2 if m.sum() > 14000 else 1): a = rw.random() * 3.1; d = p @ np.array([math.cos(a), math.sin(a)]); ramble(m, p[d.argmin()], p[d.argmax()], 1.5)
burn_l = np.array(burn, float); d = np.r_[0, np.cumsum(np.hypot(*np.diff(burn_l, axis=0).T))]; t = np.arange(0, d[-1], 6.); bl = nd.gaussian_filter1d(np.c_[np.interp(t, d, burn_l[:, 0]), np.interp(t, d, burn_l[:, 1])], 4, axis=0)
for side, seed in ((1, 5), (-1, 6)):   # one each side of the burn, now near it, now up the bank
    ph = rw.random() * 6; w = np.c_[np.interp(np.arange(len(bl)), np.arange(len(bl)), bl[:, 0]) + side * (15 + 6 * np.sin(np.arange(len(bl)) / 9 + ph) + 2 * np.sin(np.arange(len(bl)) / 3.1)), bl[:, 1]]; tmp = np.zeros((gh, gw), bool); wear(w, 1.6, tmp); worn |= tmp & (is_('dene') | wood) & (C['water'] > .8)
lab, k = nd.label(nd.binary_opening(is_('dene', 'wood') & ~is_('water'), iterations=6)); sz = np.bincount(lab.ravel())
for i in range(1, k + 1):
    if 2600 < sz[i] < 60000:
        j_, i_ = np.nonzero(lab == i); p = np.c_[i_ + gx, j_ + gz]
        for t in range(1 + (sz[i] > 9000) + (sz[i] > 25000)): a = rw.random() * 3.1; q = p @ np.array([math.cos(a), math.sin(a)]); ramble(WOODK, p[q.argmin()], p[q.argmax()], 1.3)
worn &= (C['road'] > 0) & (C['plot'] > .5) & (C['water'] > .5) & (C['foot'] > 0) & (C['hard'] > 0) & (C['built'] > 1) & (C['rail'] > 4)

# ================================================================ how much room there is for a trunk, a crown, a bush, at any place
new_m = fine(worn | mud | yard) | solid_m; dNew = far(new_m); gate_m = far(dots([(g['x'], g['z']) for g in GATES])); farm_f = far(fine(farm_m)) if FARMS else np.full((FH, FW), 999, np.float16); dBarn = far(solid_m)
bar = np.zeros((FH, FW), bool); bar |= hard_m | (dPitch < 4) | plot_m | road_m | foot_m | water_m | fine(is_('allotments', 'rail', 'game'))
stand = ~bar & (dRoad > 2.0) & (dFoot > 1.5) & (dPlot > 1.4) & (dWater > .8) & (dRail > 7.2) & (dBuilt > 9.1) & (dBPath > 2.6) & (dHalt > 25) & (dBound > 1.1) & (dThing > 2.1) & (dNew > .9) & (gate_m > 5) & (dLamp > 5.1) & (dSign > 3.2) & (dTree > 3.5) & (dNode > 14.5) & (dZebra > 13.5) & (dBarn > 2.5)
LOWT = np.where(stand, least(dHouse - 5.2, dSolid - .3, dBuilt, dBarn, dHard + .8), -1).astype(np.float16)
TALL = np.where(stand & (dHouse > 12.2) & (dPlot > 1.8), least(dHouse - 6.3, dSolid - .5, dBuilt - 1, dBarn - .5, dHard + 1.2, dTree * .8 + 1), -1).astype(np.float16)
ROOM = least(dRoad - .35, dFoot - .3, dPlot - .1, dRail - 7.1, dBPath - 2.5, dBuilt - 8, dHalt - 25, dBound - .1, dThing - .7, dNew + .15, gate_m - 2.6, dLamp - .7, dSign - 1.6, dShrub - .8, dTree - .8, dHard - .1, dBarn - .4, dHouse - 5); ROOM = np.where(bar, -1, ROOM).astype(np.float16); ROOM[dWater < .3] = -1
CLEAR = np.where(bar | (dNew < .3), -1, least(dRoad - .3, dFoot - .2, dPlot - .1, dRail - 7.1, dBuilt - 8.9, dBPath - 2.6, dHalt - 25.0, dThing - .5, dWater - .3, dBarn, dLamp - .3, dBound)).astype(np.float16)   # for what's low: ferns, logs
HROOM = np.where(road_m | plot_m | water_m | foot_m | built_m | hard_m | (dPitch < 5), -1, least(dRoad - .5, dFoot - .6, dPlot - .3, dWater - .5, dRail - 7.05, dBuilt - 9, dBPath - 2.5, dHalt - 25.05, dThing - .4, dSign - .8, dLamp - .5, dBarn - 1, np.where(fine(yard), -1, 9), np.where(dNode < 13, -1, 9))).astype(np.float16); ROOM = np.minimum(ROOM, np.where(dBuilt < 9.6, -1, 99)).astype(np.float16)
say('room measured')

# ================================================================ planting the hedges
rh = random.Random('hedges'); hedge_line = []; GAPS = defaultdict(list); MIXES = [('hedge.a', 5), ('hedge.b', 5), ('hedge.sloe', 3), ('hedge.hazel', 2.2), ('hedge.high', 2.4), ('hedge.cut', 3)]
for g in GATES: GAPS[g['line']].append((g['k'], 2.25))
stiles = 0
def lay(l):
    global stiles
    r, sort, by = LINES[l]; d = np.r_[0, np.cumsum(np.hypot(*np.diff(r, axis=0).T))]; full = d[-1]; at_ = lambda s: np.array([np.interp(s, d, r[:, 0]), np.interp(s, d, r[:, 1])]); shut = [(d[k_] - w, d[k_] + w) for k_, w in GAPS[l]]; gone = lambda s, h=0: any(a - h < s < b_ + h for a, b_ in shut)
    if sort in ('hedge', 'wild'):
        main = pick(rh, MIXES); second = pick(rh, MIXES); neat = main == 'hedge.cut'; gappy = 0.03 if neat else rh.choice((.05, .1, .1, .22, .42)); s = 1.0; hole = 0; next_tree = rh.uniform(6, 45); sp = pick(rh, [('oak.field', 3), ('ash.field', 4), ('syc.field', 2.4), ('haw.tree', 2.5), ('holly', 1)]); run = []
        if sort == 'wild': gappy = .6
        def close():
            if len(run) > 1:
                for a in range(0, len(run) - 1, 4): b_ = min(a + 4, len(run) - 1); wbounds.append((0, 1.4, *run[a], *run[b_]))
            run.clear()
        while s < full:
            p = at_(s); q = at_(min(full, s + 1.3)) - at_(max(0, s - 1.3)); L_ = math.hypot(*q) or 1; q = q / L_; n = np.array([-q[1], q[0]]); x, z = p + n * (rh.gauss(0, .13) + .35 * math.sin(s / 9 + l)); room = at(HROOM, x, z)
            if gone(s, 1.15) or room < .1: close(); s += .5 if gone(s, 1.15) else 1.2; continue
            if s > next_tree and not gone(s, 5):
                n_ = sp if rh.random() < .62 else pick(rh, [('oak.field', 3), ('ash.field', 3), ('syc.field', 2), ('haw.tree', 3), ('holly', 2), ('rowan', .7)]); tree(n_, x + n[0] * .5, z + n[1] * .5, rh, rh.uniform(.72, 1.12), .72); next_tree = s + (rh.uniform(7, 16) if rh.random() < .3 else rh.uniform(20, 62))
            if hole > 0:
                hole -= 1
                if rh.random() < .55: bush(pick(rh, [('haw.bush', 3), ('briar', 4), ('elder', 2), ('sloe', 1)]), x + n[0] * rh.gauss(0, .5), z + n[1] * rh.gauss(0, .5), rh, None, .5, .6)
                else:
                    close()
                    if rh.random() < .5: put('post.old', x, z, None, rh.uniform(.8, 1.05), None, rh)
                s += 2.3; continue
            if rh.random() < gappy * .28: hole = rh.choice((1, 1, 2, 2, 3, 5 if gappy > .2 else 2))
            t = rh.random(); n_ = main if t < .7 else second if t < .88 else pick(rh, MIXES[:5]) if not neat else 'hedge.cut'; near_ = room < 1.4
            if near_ and n_ in ('hedge.high', 'hedge.hazel'): n_ = 'hedge.cut'
            put(n_, x, z, math.degrees(math.atan2(-q[1], q[0])) + rh.gauss(0, 3) + (180 if rh.random() < .5 else 0), rh.uniform(.92, 1.1) if not near_ else rh.uniform(.8, .92), None, rh); small.add(x, z, 1.0); run.append((x, z)); hedge_line.append((x, z)); s += rh.uniform(2.2, 2.4)
        close()
    elif sort == 'wire':
        s = 1.5
        while s < full - 1:
            a, b_ = at_(s - 1.5), at_(min(full, s + 1.5)); p = (a + b_) / 2
            if gone(s, 1.5) or min(at(HROOM, *a), at(HROOM, *b_), at(HROOM, *p)) < .05: s += .75; continue
            q = b_ - a
            if stiles < 14 and by in ('path', 'wood', 'plot', 'field', 'water') and full * .4 < s < full * .4 + 3.5 and rh.random() < .3: stiles += 1; put('stile', *p, math.degrees(math.atan2(-q[1], q[0])), 1.0, None, rh); small.add(*p, 1.5); s += 3.0; continue
            put('fence.wire', *p, math.degrees(math.atan2(-q[1], q[0])), 1.0, None, rh); wbounds.append((3, 1.15, *a, *b_)); hedge_line.append(tuple(p)); small.add(*p, .5); s += 3.0
            if rh.random() < .12: bush(pick(rh, [('briar', 4), ('haw.bush', 3), ('elder', 1), ('gorse', 1)]), p[0] + rh.gauss(0, 1.2), p[1] + rh.gauss(0, 1.2), rh, None, .4, .6)
    elif sort in ('wall', 'rail'):
        s, step, h = 0, 6.0, rh.uniform(1.15, 1.4) if sort == 'wall' else 1.15; bad = lambda p: at(HROOM, *p) < .05 
        while s < full - .5:
            e = min(full, s + step); stop = [a for a, b_ in shut if s < b_ and e > a]; a, b_ = s, e
            if stop:
                g = next(w for w in shut if w[0] == stop[0]); e = g[1]; b_ = g[0]
                if s >= g[0]: s = e; continue
            if b_ - a > .8 and not any(bad(at_(a + (b_ - a) * t)) for t in (0, .33, .67, 1)): wbounds.append((1 if sort == 'wall' else 2, h, *at_(a), *at_(b_))); hedge_line.append(tuple(at_((a + b_) / 2)))
            s = e
            if sort == 'wall' and rh.random() < .13: q = at_((a + b_) / 2) + np.array([rh.gauss(0, 1.5), rh.gauss(0, 1.5)]); (tree if rh.random() < .5 else bush)('haw.tree', *q, rh)
        for _ in range(int(full / 60)):
            q = at_(rh.random() * full); tree(pick(rh, [('haw.tree', 4), ('rowan', 1.5), ('ash.field', 2), ('syc.field', 1.5)]), q[0] + rh.gauss(0, 1.5), q[1] + rh.gauss(0, 1.5), rh, None, 1.2)
for l in range(len(LINES)): lay(l)
for g in GATES:
    d, n = g['d'], g['n']; m = 'gate.wood' if rg.random() < .3 else 'gate.steel'; h = rg.choice((-1, 1)); hinge = np.array([g['x'], g['z']]) + d * 1.8 * h; swing = math.radians(rg.uniform(65, 100)) * rg.choice((-1, 1)) if g['open'] else 0; v = -d * h
    if swing: # it opens into the field
        s_ = 1 if at1(label, *(np.array([g['x'], g['z']]) + n * 5)) == g['fields'][0] else -1; w_ = -d * h; swing = abs(swing) * (1 if (np.array([-w_[1], w_[0]]) @ n) * s_ > 0 else -1)
    v = np.array([v[0] * math.cos(swing) - v[1] * math.sin(swing), v[0] * math.sin(swing) + v[1] * math.cos(swing)]); c = hinge + v * 1.8; g['model'] = m
    put(m, *c, math.degrees(math.atan2(-v[1], v[0])), 1.0, None, rg); wbounds.append((3, 1.2, *hinge, *(hinge + v * 3.6)))
for q, x, z, ya in FARMPROPS: put(q, x, z, ya, 1.0, None, rb); small.add(x, z, 2)
for n, x, z, yaw in FARMS:
    for _ in range(26):
        a, e = rb.uniform(-28, 28), rb.uniform(-21, 21); q = (x + a * math.cos(yaw) + e * math.sin(yaw), z - a * math.sin(yaw) + e * math.cos(yaw))
        if at(dBarn, *q) > .8 and at1(yard, *q) and low.clear(*q, .7, 1): low.add(*q, .7); put('straw.loose', *q, None, rb.uniform(.6, 1.1), None, rb)
say('hedges', len(plants), 'stiles', stiles)
dHedge = far(dots(hedge_line)); edge1 = coarse(dHedge)

# ================================================================ woodland
FERN = []
def forest(m, seed, sorts, dens=1.0, k=.64, under=1.0, ragged=True, dead=1.0):
    """Closed wood on a mask: big trees inside in families, thicket and thorn at its edges, saplings, fern and fallen timber on its floor."""
    rr = random.Random(seed); d = nd.distance_transform_edt(np.pad(m, 1, mode='edge'))[1:-1, 1:-1]; hole = (N22 + .5 * M9 > 1.95) & (d > 9); a = m.sum(); t0 = len(plants)
    wet = np.minimum(C['water'], C['pond']); inside = m & (d > 2.6 + .8 * N9) & ~hole
    for x, z in spots(inside, .22 * dens, rr):
        w = at1(wet, x, z); v = at1(MIX, x, z) + rr.gauss(0, .28)
        n = sorts(rr, x, z, w, v); 
        if n: tree(n, x, z, rr, rr.uniform(.78, 1.14) if rr.random() < .82 else rr.uniform(.6, .8), k)
    # edges come down in steps
    for x, z in spots(m & (d < 7.5), .16 * dens, rr):
        e = at1(d, x, z); dry = at1(wet, x, z) > 40 and at1(SLOPE, x, z) > .05
        if e > 2.2 and rr.random() < .5: tree(pick(rr, [('haw.tree', 5), ('rowan', 1.6), ('birch.b', 2), ('holly', 1.2), ('elder', 1.5), ('birch.young', 1.5)]), x, z, rr, None, .7)
        else: bush(pick(rr, [('haw.bush', 4), ('sloe', 3), ('briar', 4), ('elder', 1.3), ('hazel', 1.2), ('gorse', 2.4 if dry else 0)]), x, z, rr, None, .56)
    for x, z in spots(m & (d > 4) & (N9 + .6 * M22 > -.55), .075 * under, rr): bush(pick(rr, [('hazel', 4), ('holly', 2), ('elder', 1.2), ('haw.bush', 1.6), ('birch.young', 1.2), ('ash.young', 2.4), ('oak.young', 1.6), ('briar', 1.6)]), x, z, rr, rr.uniform(.6, 1.12), .85, 1.1)
    for x, z in spots(m & (d > 2) & (M9 + .8 * N22 > .55), .26 * under, rr):
        s = rr.uniform(.6, 1.25)
        if at(CLEAR, x, z) > .4 and low.clear(x, z, .6 * s, .85) and trees.clear(x, z, 0, 0, .7) and small.clear(x, z, 0, .6): low.add(x, z, .6 * s); put('fern.big', x, z, None, s, None, rr)
    for x, z in spots(m & (d > 3), .0085 * dead, rr):
        n = pick(rr, [('log.a', 3), ('log.b', 4), ('stump.a', 4), ('branch.heap', 1.5), ('log.pile', .5), ('pole.dead', 1.2)]); r_ = MODEL[n][0]
        if at(CLEAR, x, z) > r_ and low.clear(x, z, r_, 1) and small.clear(x, z, r_ * .6, .8) and trees.clear(x, z, 0, 0, r_ * .8): low.add(x, z, r_); put(n, x, z, None, rr.uniform(.8, 1.2), None, rr)
    say(f'  {seed}: {a / 1e4:.1f} ha, {len(plants) - t0} plants')
def broadleaf(rr, x, z, w, v):
    if w < 13 and rr.random() < .8: return 'alder' if rr.random() < .7 else 'willow'
    if v < -1.25: return 'birch.a' if rr.random() < .65 else 'birch.b'
    if v < -.35: return 'ash.wood'
    if v < .45: return 'oak.wood' if rr.random() < .85 else 'birch.a'
    if v < 1.1: return 'syc.wood'
    return 'beech.wood'
def firs(rr, x, z, w, v): return 'pine' if rr.random() < .9 else 'birch.a'
def light(rr, x, z, w, v):   # estate and colliery ground: what seeds itself
    if w < 9 and rr.random() < .7: return 'alder'
    return ('birch.a' if rr.random() < .6 else 'birch.b') if v < -.1 else 'syc.wood' if v < .5 else 'ash.wood' if v < 1 else 'oak.wood'
WET = np.minimum(C['water'], C['pond'])
free1 = ~coarse(bar)
forest(wood & ~PINE & free1, 'country woods', broadleaf); forest(PINE & free1, 'the plantation', firs, 1.4, .6, .35, dead=.6); fringe = WOODK & (C['rail'] > 7)
forest(fringe & is_('dene') & free1, 'the dene', broadleaf, 1.1); forest(is_('wood') & free1, 'town woods', light, 1.1, .68); wooded = (wood | is_('wood', 'dene')) & free1

# what's left of the field land: strips by the line and the lane, the river's edge, the ponds, the backs of houses
rs = random.Random('rough'); leftover = field & (label == 0) & ~wood & ~farm_m & ~yard & free1; dl = nd.distance_transform_edt(leftover); bankside = leftover & (WET < 13)
for x, z in spots(bankside & (N22 + .4 * M9 > -.45), .05, rs): (tree if rs.random() < .55 else bush)(*((pick(rs, [('alder', 5), ('willow', 2.2), ('haw.tree', .8), ('birch.b', .5)]), x, z, rs, None, .74) if rs.random() < 2 and (q := rs.random()) < .5 else (pick(rs, [('sloe', 1), ('elder', 1.5), ('haw.bush', 2), ('briar', 2)]), x, z, rs, None, .7)))
strip = leftover & (WET >= 13) & (dl > 1.2)
for x, z in spots(strip & (dl > 2.6) & (M22 + .5 * N9 > -.55), .08, rs): tree(pick(rs, [('birch.a', 3), ('birch.b', 3), ('ash.wood', 2), ('syc.wood', 2), ('haw.tree', 4), ('rowan', 1.5), ('oak.wood', 1.2)]), x, z, rs, None, .74)
for x, z in spots(strip & (N22 + .5 * M9 > -.35), .09, rs): bush(pick(rs, [('haw.bush', 4), ('sloe', 3), ('briar', 4), ('elder', 2), ('gorse', 1.6), ('hazel', 1), ('birch.young', 1)]), x, z, rs, None, .72)
# the rough margin inside a hedge
for x, z in spots((label > 0) & (edge1 > .8) & (edge1 < 3.2) & (N9 + .5 * M22 > .35), .05, rs): bush(pick(rs, [('briar', 6), ('haw.bush', 1.5), ('elder', 1), ('sloe', 1)]), x, z, rs, rs.uniform(.45, .9), .75)
say('country planted', len(plants))

# ================================================================ in the town
rp = random.Random('town'); TREES_T = lambda n: n
def inner(*ks): m = is_(*ks) & free1; return m, nd.distance_transform_edt(m)
def group(x, z, sp, n, rr, gap=7.5, k=.72, foot=.35, under=(('haw.bush', 2), ('holly', 1), ('hazel', 1), ('briar', 1))):
    """A clump: a few of a kind standing together, sometimes with something growing round their feet."""
    c = 0
    for t in range(n * 7):
        if c >= n: break
        a, r = rr.random() * 6.283, gap * .62 * math.sqrt(n) * math.sqrt(rr.random()); X, Z = x + math.cos(a) * r, z + math.sin(a) * r * .75
        if tree(sp if rr.random() < .8 else pick(rr, SECOND), X, Z, rr, rr.uniform(.78, 1.14), k): c += 1
    if c > 2 and rr.random() < foot:
        for t in range(c * 3): a, r = rr.random() * 6.283, gap * .6 * math.sqrt(n) * rr.random(); bush(pick(rr, under), x + math.cos(a) * r, z + math.sin(a) * r * .75, rr, None, .6)
    return c
SECOND = [('birch.a', 2), ('syc.field', 1), ('ash.field', 1), ('rowan', 1.4), ('oak.field', .8)]
def seeds(m, gap, tries, rr):
    """Scattered places at least so far apart."""
    near_ = Near(gap)
    for x, z in spots(m, tries, rr):
        if near_.clear(x, z, 0, 0, gap * rr.uniform(.75, 1.25)): near_.add(x, z, 0); yield x, z
# ---- parks
m, d = inner('park'); m &= C['plot'] > 1
forest(m & (d < 12 + 4 * M22) & (N45 + .3 * M22 > .1) & (C['pond'] > 10) & (C['foot'] > 2) & (C['road'] > 3), 'park belts', broadleaf, .8, .76, .5, dead=.3)
for w_, l in paths:   # an avenue along some of the longer walks
    v = np.array(l); q = np.r_[0, np.cumsum(np.hypot(*np.diff(v, axis=0).T))]
    if q[-1] < 45 or at1(land, *v[len(v) // 2]) != K['park']: continue
    sp = pick(rp, [('beech.park', 2), ('syc.field', 2)]); a0, a1 = (0, q[-1]) if q[-1] < 120 else (lambda a: (a, a + 130))(rp.random() * (q[-1] - 130)); s = a0 + 6
    while s < a1 - 5:
        x, z = np.interp(s, q, v[:, 0]), np.interp(s, q, v[:, 1]); dx, dz = np.interp(s + 1, q, v[:, 0]) - x, np.interp(s + 1, q, v[:, 1]) - z; e = math.hypot(dx, dz) or 1
        for sd in (1, -1):
            if rp.random() < .87: tree(sp, x - dz / e * sd * (w_ / 2 + 4.6) + rp.gauss(0, .3), z + dx / e * sd * (w_ / 2 + 4.6) + rp.gauss(0, .3), rp, rp.uniform(.78, .98), .66)
        s += rp.uniform(10.5, 12.5)
for x, z in seeds(m & (d > 12) & (C['foot'] > 5), 36, .05, rp): group(x, z, pick(rp, [('beech.park', 3), ('oak.old', 2), ('syc.field', 2.5), ('birch.a', 1.5), ('oak.field', 1.5)]), rp.choice((2, 3, 4, 5, 7)), rp, 9.5, .74, .1)
for x, z in seeds(m & (d > 7), 24, .04, rp): tree(pick(rp, [('oak.old', 3), ('beech.park', 2), ('syc.field', 2), ('haw.tree', 1), ('birch.a', 1), ('rowan', 1)]), x, z, rp, None, 1.25)
# ---- the greens between the houses
m, d = inner('green'); m &= C['plot'] > .6; big = nd.distance_transform_edt(~(d > 11)) < 12
pocket = m & big & (C['road'] > 5) & (C['foot'] > 1.5) & (N45 + .35 * M22 + .012 * np.minimum(C['house'], 40) > 1.02); pocket = nd.binary_opening(pocket, iterations=3); forest(pocket, 'pockets on the greens', light, 1.1, .7, .8, dead=.6)
beltm = m & (C['main'] > 2.2) & (C['main'] < 11 + 4 * N22) & (N22 + .5 * M9 > -.55) & (C['node'] > 15)
for x, z in spots(beltm, .05, rp):
    if rp.random() < .42: tree(pick(rp, [('birch.a', 2.5), ('syc.field', 1.4), ('rowan', 2), ('haw.tree', 2.5), ('ash.field', 1), ('birch.b', 2)]), x, z, rp, None, .85)
    else: bush(pick(rp, [('haw.bush', 4), ('hazel', 1.5), ('elder', 1.5), ('holly', 1.5), ('sloe', 1.5), ('briar', 1.5)]), x, z, rp, None, .72)
for x, z in seeds(m & (d > 5), 29, .08, rp): group(x, z, pick(rp, [('birch.a', 3), ('syc.field', 2.4), ('ash.field', 2), ('oak.field', 1.8), ('birch.b', 1.4), ('rowan', .6), ('beech.park', .6)]), rp.choice((3, 3, 4, 5, 6, 8, 10)), rp, 7.2, .7, .5)
for x, z in seeds(m & (d > 3), 21, .08, rp):   # a good tree on its own where there's room for one, a small one by the houses
    room = at(TALL, x, z); tree(pick(rp, [('syc.field', 3), ('oak.field', 3), ('ash.field', 3), ('beech.park', 1), ('birch.a', 1.5)] if room > 6 else [('birch.a', 3), ('birch.b', 3), ('rowan', 2), ('ash.wood', 1)] if room > 3.4 else [('rowan', 2), ('haw.tree', 3), ('birch.b', 2), ('oak.young', .6), ('holly', .7)]), x, z, rp, None, 1.1)
for x, z in seeds(m & (d > 1.4) & (M22 + .4 * N9 > .25), 9.5, .06, rp):   # shrub beds and self-sown corners
    n = pick(rp, [('haw.bush', 3), ('elder', 1.5), ('briar', 2), ('holly', 1.2), ('hazel', 1.4), ('sloe', 1)])
    for _ in range(rp.choice((4, 6, 8, 12, 16))): bush(n if rp.random() < .75 else 'briar', x + rp.gauss(0, 2.6), z + rp.gauss(0, 2.0), rp, None, .6)
# ---- verges, and what's between things
m, d = inner('verge', 'gap')
for x, z in seeds(m & (d > 1.1) & (C['road'] > 2), 10.5, .16, rp): tree(pick(rp, [('rowan', 3), ('birch.b', 3), ('haw.tree', 3), ('birch.a', 1.4), ('syc.field', .8), ('ash.field', .5)]), x, z, rp, rp.uniform(.72, 1), 1.0)
for x, z in seeds(m & (d > .9) & (C['main'] > 1.6) & (N9 + .4 * M22 > -.1), 2.8, .16, rp): bush(pick(rp, [('haw.bush', 3), ('briar', 4), ('elder', 1.4), ('sloe', 1.4), ('holly', .6)]), x, z, rp, rp.uniform(.45, .95), .7)
# ---- the line's banks, the canal and the river
m, d = inner('railside')
for x, z in spots(m & (N22 + .4 * M9 > -.35), .055, rp): tree(pick(rp, [('birch.a', 3), ('birch.b', 4), ('haw.tree', 3), ('syc.wood', 1.5), ('elder', 1), ('rowan', .8)]), x, z, rp, rp.uniform(.65, 1.08), .84)
for x, z in spots(m & (M22 + .5 * N9 > -.75), .16, rp): bush(pick(rp, [('sloe', 3), ('briar', 5), ('elder', 2), ('haw.bush', 3), ('gorse', 2.2), ('birch.young', 1.8)]), x, z, rp, None, .72)
m, d = inner('canalside', 'riverside')
for x, z in spots(m & (N22 + .5 * M9 > -.1), .035, rp): tree(pick(rp, [('alder', 4), ('willow', 2), ('birch.b', 1.5), ('haw.tree', 1.8), ('ash.field', .8)]) if at1(WET, x, z) < 22 else pick(rp, [('birch.a', 2), ('ash.field', 1), ('syc.field', 1), ('haw.tree', 2), ('rowan', 1)]), x, z, rp, None, .84)
for x, z in spots(m & (M22 + .6 * N9 > .05), .075, rp): bush(pick(rp, [('briar', 4), ('elder', 2), ('haw.bush', 3), ('sloe', 2), ('hazel', .8)]), x, z, rp, None, .74)
for x, z in seeds(m & (d > 3), 20, .06, rp): tree(pick(rp, [('willow', 2), ('alder', 2), ('birch.a', 1), ('rowan', 1)]), x, z, rp, None, 1.05)
ring = (C['pond'] > 1.2) & (C['pond'] < 9) & free1 & ~wooded
for x, z in spots(ring & (M22 + .5 * N9 > .25), .07, rp): (tree if rp.random() < .5 else bush)(*((n := pick(rp, [('alder', 3), ('willow', 2), ('haw.bush', 2), ('sloe', 1.5), ('birch.b', 1)])), x, z, rp, None, .8))
# ---- churchyard, cemetery, schools
m, d = inner('cemetery', 'churchyard')
for x, z in seeds(m & (d < 9) & (N22 > -.7), 7.5, .1, rp): tree(pick(rp, [('holly', 3), ('pine', 2), ('syc.field', 1.4), ('beech.park', 1), ('oak.old', 1), ('haw.tree', 1)]), x, z, rp, None, .85)
for x, z in seeds(m & (d >= 6), 23, .08, rp): tree(pick(rp, [('pine', 2.4), ('oak.old', 1.6), ('holly', 2.4), ('beech.park', 1.2), ('birch.a', 1)]), x, z, rp, None, 1.0)
for x, z in seeds(m & (d < 5) & (M22 > -.3), 3, .1, rp): bush(pick(rp, [('holly', 2), ('haw.bush', 2), ('elder', 1), ('briar', 1.5)]), x, z, rp, rp.uniform(.4, .8), .75)
m, d = inner('school', 'pitch'); d = nd.distance_transform_edt(is_('school', 'pitch'))
for x, z in spots(m & (d < 9) & (d > 1.2) & (N22 + .4 * M9 > -.45), .05, rp): (tree if rp.random() < .6 else bush)(*((n := pick(rp, [('birch.a', 2), ('syc.field', 1.4), ('rowan', 2), ('haw.tree', 2), ('hazel', 1.5), ('ash.field', 1), ('haw.bush', 2)])), x, z, rp, None, .85))
for x, z in seeds(m & (d > 9) & (M45 > .3), 26, .05, rp): group(x, z, pick(rp, [('birch.a', 2), ('oak.field', 1), ('rowan', 1)]), rp.choice((1, 2, 3)), rp, 7, .8, .1)
# ---- the commons: gorse in sheets, thorn, birch coming in on the old heap
m, d = inner('common')
forest(nd.binary_opening(m & (d > 3) & (C['foot'] > 2) & (N45 + .4 * M22 > 1.0), iterations=3), 'birch on the commons', lambda rr, x, z, w, v: 'birch.a' if rr.random() < .6 else 'birch.b' if rr.random() < .7 else 'oak.wood', 1, .8, .5, dead=.4)
for x, z in spots(m & (M22 + .6 * N9 > .55), .16, rp): bush('gorse' if rp.random() < .86 else pick(rp, [('briar', 2), ('haw.bush', 1)]), x, z, rp, rp.uniform(.7, 1.35), .56)
for x, z in seeds(m & (N22 + .5 * M9 > -.1), 11, .08, rp): tree(pick(rp, [('haw.tree', 6), ('birch.b', 2), ('rowan', 1), ('oak.field', .6)]), x, z, rp, rp.uniform(.7, 1.05), 1.1)
for x, z in seeds(m & (N9 > .2) & (N22 > -.3), 7, .06, rp): bush(pick(rp, [('gorse', 3), ('briar', 2), ('haw.bush', 2), ('sloe', 1)]), x, z, rp, None, .8)
say('town planted', len(plants))

# ================================================================ what's in the fields
rn = random.Random('harvest'); swaths = 0; free_f = lambda x, z, f, m=3.2: at1(label, x, z) == f and at(dHedge, x, z) > m and at(CLEAR, x, z) > .8 and at(gate_m, x, z) > 6 and trees.clear(x, z, .4, .5) and small.clear(x, z, .7, 1)
gates_of = defaultdict(list); [gates_of[f_].append(g) for g in GATES for f_ in g['fields'] if f_]
def prop(n, x, z, f, ya=None, s=1.0, m=3.2, r=None):
    r = r or MODEL[n][0]
    if not free_f(x, z, f, m) or not low.clear(x, z, r, 1): return False
    low.add(x, z, r); put(n, x, z, ya, s, None, rn); return True
mown = sorted((f for f in FIELD if FIELD[f][0] == CUT), key=lambda f: rn.random()); part = []
for f in mown:
    if 0.5 < FIELD[f][5] < 4.2 and len(part) < 5: part.append(f)
for f, (t, ang, tone, mx, mz, ha) in FIELD.items():
    a = math.radians(ang); d, e = np.array([math.sin(a), math.cos(a)]), np.array([math.cos(a), -math.sin(a)]); j_, i_ = np.nonzero(label == f); c = np.c_[i_ + gx + .5, j_ + gz + .5]; q = c @ d; w = c @ e; wide = np.array([mx, mz])
    if t in (CUT, STUBBLE):
        pitch = 6.2 if t == CUT else 9.5; kind = pick(rn, [('bale.wrap.black', 4), ('bale.wrap.green', 2.5), ('bale.round.b', 3)]) if t == CUT else pick(rn, [('bale.round.a', 5), ('bale.square', 2), ('bale.round.b', 1.5)]); big_b = 3.5 if kind == 'bale.square' else 1.5 if 'wrap' in kind else 1.75; left_ = rn.uniform(.45, .75) if f in part else 0; ks = np.arange(w.min() + pitch * .7, w.max(), pitch); gather = rn.random() < .4 or f in part
        if gather:   # carted to the gate side and set down in rows
            g = gates_of[f][0] if gates_of[f] else None
            if g is not None:
                sd = 1 if at1(label, g['x'] + g['n'][0] * 5, g['z'] + g['n'][1] * 5) == f else -1; o_ = np.array([g['x'], g['z']]) + g['n'] * sd * 6.5; h = g['d'] * rn.choice((-1, 1))
                for row in range(rn.choice((2, 2, 3))):
                    for b_ in range(rn.randint(5, 9)): p = o_ + h * (7 + b_ * big_b) + g['n'] * sd * row * (2.2 if big_b > 3 else 1.75); prop(kind, *p, f, math.degrees(math.atan2(-h[1], h[0])) + rn.gauss(0, 4), rn.uniform(.95, 1.05), 2.4, min(.8, big_b * .42))
                p = o_ + h * 26 + g['n'] * sd * 2
                if rn.random() < .6: prop('bale.stack', *p, f, math.degrees(math.atan2(-h[1], h[0])), 1.0, 3)
        since = rn.uniform(4, 20)
        for n_, k_ in enumerate(ks):
            cut_ = (k_ - w.min()) / np.ptp(w) < left_ and swaths < 4900
            if cut_:   # still lying in rows, waiting for the baler
                s = q.min()
                while s < q.max():
                    bow = .35 * math.sin(s / 23 + n_ * .2); p = d * s + e * (k_ + bow)
                    if free_f(*p, f, 3.6) and rn.random() < .985: put('swath', *p, ang - 90 + rn.gauss(0, 1.6), rn.uniform(.92, 1.08), None, rn); swaths += 1
                    s += SWATH
                continue
            if gather and rn.random() < .45 or t == CUT and n_ % 2 and f not in part: continue
            s = q.min() + since
            while s < q.max(): p = d * s + e * (k_ + rn.gauss(0, .3)); prop(kind, *p, f, ang + (90 if big_b > 3 else 0) + rn.gauss(0, 9), rn.uniform(.94, 1.06), 3.4); s += rn.uniform(18, 35)
            since = rn.uniform(3, 30)
        if t == STUBBLE:   # what the baler left
            for x, z in spots((label == f) & (N9 > .2), .006, rn): prop('straw.loose', x, z, f, None, rn.uniform(.7, 1.2), 2.5, .8)
        if f in part or rn.random() < .3: g = gates_of[f][0] if gates_of[f] else None; prop('trailer', *(wide if g is None else np.array([g['x'], g['z']]) * .72 + wide * .28), f, ang + rn.uniform(-20, 20), 1, 5)
    if t in (PASTURE, ROUGH, MEADOW):
        if gates_of[f]: g = gates_of[f][0]; sd = 1 if at1(label, g['x'] + g['n'][0] * 5, g['z'] + g['n'][1] * 5) == f else -1; p = np.array([g['x'], g['z']]) + g['n'] * sd * 4 + g['d'] * rn.choice((-1, 1)) * rn.uniform(8, 14); prop('trough', *p, f, math.degrees(math.atan2(-g['d'][1], g['d'][0])), 1, 1.8)
        if t == PASTURE and rn.random() < .5:
            for _ in range(30):
                x, z = c[int(rn.random() * len(c))]
                if at(dHedge, x, z) > 9 and prop('feeder', x, z, f): 
                    for jj in range(-4, 5):
                        for ii in range(-4, 5):
                            if math.hypot(ii, jj) + at1(N9, x + ii, z + jj) * .9 < 3.4 and at1(label, x + ii, z + jj) == f: mud[int(z - gz) + jj, int(x - gx) + ii] = True
                    break
        if t != MEADOW or rn.random() < .5:   # a tree or two left standing, and thorn on the rough
            for _ in range(int(rn.random() * 2.2 * ha + .4)): x, z = c[int(rn.random() * len(c))]; at(dHedge, x, z) > 13 and tree(pick(rn, [('oak.field', 3), ('ash.field', 2), ('syc.field', 1), ('oak.old', 1.5)]), x, z, rn, None, 2)
        if t == ROUGH:
            for x, z in spots((label == f) & (M22 + .5 * N9 > .5) & (edge1 > 3), .035, rn): bush(pick(rn, [('gorse', 5), ('haw.bush', 2), ('briar', 1.5), ('sloe', 1)]), x, z, rn, None, .8)
            for x, z in seeds((label == f) & (edge1 > 5), 30, .02, rn): tree('haw.tree', x, z, rn, rn.uniform(.65, 1), 1.2)
    if rn.random() < .3 and gates_of[f]:
        g = rn.choice(gates_of[f]); sd = 1 if at1(label, g['x'] + g['n'][0] * 5, g['z'] + g['n'][1] * 5) == f else -1; p = np.array([g['x'], g['z']]) + g['n'] * sd * 4.2 - g['d'] * rn.choice((-1, 1)) * rn.uniform(7, 11); prop(pick(rn, [('sleeper.heap', 2), ('tyres', 2), ('roller', 2)]), *p, f, math.degrees(math.atan2(-g['d'][1], g['d'][0])) + rn.gauss(0, 14), 1, 1.8)
say('fields filled; swaths', swaths, 'part gathered', part)

# ================================================================ the ground: woodland floor, worn earth, long grass
P_ = plants; crown = Image.new('L', (gw, gh), 0); dc = ImageDraw.Draw(crown)
for n, x, z, ya, s, t, fl in plants:
    r0, h0 = MODEL[n]
    if h0 > 6 and n not in ('pole.dead',) and not n.startswith('barn'): r = r0 * s * 1.05; dc.ellipse([x - gx - r - .5, z - gz - r - .5, x - gx + r - .5, z - gz + r - .5], fill=255)
cover = nd.uniform_filter((np.array(crown) > 0).astype(np.float32), 9); ground = np.zeros((gh, gw), np.uint8); anywood = wooded | pocket; soft = free1 & (land != K['none'])
ground[soft & (label > 0) & (edge1 < 1.7 + .8 * N9 + .5 * M22)] = 3
ground[soft & (leftover | (is_('railside', 'common', 'canalside', 'riverside', 'dene', 'wood') & (N9 + .7 * N22 > -.5)))] = 3; g_ = is_('green', 'park', 'cemetery', 'churchyard', 'school', 'gap') & soft; bushes = coarse(far(dots([(p[1], p[2]) for p in plants if p[0] in ('haw.bush', 'briar', 'elder', 'sloe', 'gorse', 'hazel', 'holly')])))
ground[g_ & (bushes < 2.6 + .8 * N9)] = 3; ground[is_('green') & soft & big & (M45 + .4 * N22 > 1.25)] = 3; ground[(wood | is_('dene', 'wood')) & soft] = 3
ground[soft & (cover > .62 + .06 * N9) & (anywood | (is_('park', 'railside', 'green', 'common', 'canalside', 'riverside') & (cover > .8)))] = 1
track_f = track_w & (label > 0); ground[(worn | mud | yard | track_f) & free1] = 2; ground[~free1] = 0; label[(ground == 1)] = 0
ground[(C['hard'] == 0)] = 0

# ================================================================ old plants that go, old hedges that go
tr = cKDTree([(p[1], p[2]) for p in plants]); drops = [i for i in OLD if tr.query(items[i][1])[0] < 8 or at1(label, *items[i][1]) or at1(wooded, *items[i][1])]
nd_ = {n: i for i, n in enumerate(sorted({p[0] for p in plants}))}
def pack(a):
    v = a.ravel(); e = np.flatnonzero(np.diff(v)) + 1; s = np.r_[0, e]; l = np.diff(np.r_[s, len(v)]); out = []
    for i, n in zip(s, l):
        while n > 0: c = min(n, 65535); out.append(struct.pack('<BH', int(v[i]), int(c))); n -= c
    return struct.pack('<i', len(out)) + b''.join(out)
TILLED = set()   # Leeko, 31 Dec: more of the fields in crop, bare earth and rows; every other hay meadow or rough field goes under the plough
for n_, (k_, q_) in enumerate([(k, q) for k, q in FIELD.items() if q[0] in (7, 5)]):
    if n_ % 2 == 0 and reached.get(k_) != 'none': FIELD[k_] = (3 if n_ % 4 == 0 else 4, *tuple(q_)[1:]); TILLED.add(k_)
before_ = len(plants); plants = [p for p in plants if not (at1(label, p[1], p[2]) in TILLED and at1(edge1, p[1], p[2]) > 3 and not p[0].startswith(('barn', 'silage', 'pole', 'hedge')))]; say('cleared off the new plough', before_ - len(plants))   # nobody ploughs round a gorse bush
remap = {f: k_ + 1 for k_, f in enumerate(FIELD)}; lut = np.zeros(NF + 2, np.uint8); [lut.__setitem__(f, k_) for f, k_ in remap.items()]; fr = lut[label]
assert len(FIELD) <= 200; order = sorted(plants, key=lambda p: (int((p[1] - gx) // 64), int((p[2] - gz) // 64), nd_[p[0]]))
wbounds = [b_ for b_ in wbounds if math.dist(b_[2:4], b_[4:6]) > .3]
with open(os.path.join(OUT, 'greens.bytes'), 'wb') as f:
    f.write(struct.pack('<ii', 0x534E5247, 1)); f.write(struct.pack('<i', len(nd_))); [f.write(struct.pack('<H', len(n.encode())) + n.encode()) for n in nd_]
    f.write(struct.pack('<i', len(FIELD))); [f.write(struct.pack('<Bff', q[0], q[1], q[2])) for q in FIELD.values()]
    f.write(pack(fr)); f.write(pack(ground)); f.write(struct.pack('<i', len(wbounds))); [f.write(struct.pack('<Bfffff', *b_)) for b_ in wbounds]
    f.write(struct.pack('<i', len(order))); [f.write(struct.pack('<BHHBBBB', nd_[n], int(round((x - gx) / .05)), int(round((z - gz) / .05)), int(round(ya / 360 * 256)) % 256, int(round(s * 100)), t, fl)) for n, x, z, ya, s, t, fl in order]
    f.write(struct.pack('<i', len(drops)) + struct.pack(f'<{len(drops)}i', *drops)); f.write(struct.pack('<i', len(OLDB)) + struct.pack(f'<{len(OLDB)}i', *OLDB))
say('written', os.path.getsize(os.path.join(OUT, 'greens.bytes')) // 1024, 'KB', len(plants), 'plants', len(wbounds), 'bounds', len(drops), 'of', len(OLD), 'old plants go,', len(OLDB), 'old bounds')

# ================================================================ is it right? measured on what was written, not on what was meant
TREEN = {n for n, (r, h) in MODEL.items() if h > 3 and not n.startswith(('hedge', 'barn', 'pole'))}; cat = lambda n: 'hedge' if n in HEDGE else 'tree' if n in TREEN else 'other'; bad = Counter(); eg = {}
for n, x, z, ya, s, t, fl in plants:
    r0, h0 = MODEL[n]; tall = h0 * s > 6 and n in TREEN; big_ = n.startswith('barn') or n in ('silage.clamp',)
    for what, no in (('road', at(road_m, x, z)), ('plot', at(plot_m, x, z)), ('building', at(built_m, x, z) or at(dBuilt, x, z) < 8.9), ('water', at(water_m, x, z)), ('track', at(dRail, x, z) < 6.9), ('path or paving', at(foot_m, x, z)), ('station', at(dHalt, x, z) < 24.8), ('pitch', at(dPitch, x, z) < 3 or at1(land, x, z) in (K['allotments'], K['game'], K['rail'], K['carpark'], K['yard'])), ('crown on a house', tall and r0 * s > at(dHouse, x, z) - 6.2), ('tall by a window', tall and at(dHouse, x, z) < 12), ('tree by lamp', n in TREEN and s * h0 > 4 and at(dLamp, x, z) < 4.6 and cat(n) == 'tree' and h0 > 6)):
        if no: bad[what] += 1; eg.setdefault(what, (n, round(x), round(z)))
say('WRONG:', dict(bad) or 'nothing', eg)
cell = Counter((int(p[1] // 64), int(p[2] // 64)) for p in plants); say('most in a 64 m square', cell.most_common(2)); cn = Counter(p[0] for p in plants); tall = [p for p in plants if p[0] in TREEN and MODEL[p[0]][1] * p[4] > 6]; say('trees over 6 m', len(tall)); print(dict(cn.most_common()))
was, now, tn = Counter(kinds[at1(land, *items[i][1])] for i in OLD), Counter(kinds[at1(land, p[1], p[2])] for p in plants), Counter(kinds[at1(land, p[1], p[2])] for p in tall); area = Counter(); [area.__setitem__(kinds[k_], round(n / 1e4, 1)) for k_, n in enumerate(np.bincount(land[free1], minlength=len(kinds)))]
print('kind: open ha | old plants -> new (tall trees)'); [print(f'  {k_}: {area[k_]} | {was[k_]} -> {now[k_]} ({tn[k_]})') for k_ in kinds if now[k_] or was[k_]]
alln = dots([(p[1], p[2]) for p in plants] + [items[i][1] for i in range(len(items)) if i not in set(drops)]); e = far(alln)[1::2, 1::2]
for ks in (('green',), ('park',), ('common',), ('dene', 'wood'), ('verge', 'gap'), ('railside', 'canalside', 'riverside'), ('school',), ('cemetery', 'churchyard')):
    q = np.where(is_(*ks) & free1, e, 0); j, i = np.unravel_index(q.argmax(), q.shape); print('  emptiest', '/'.join(ks), f'{q.max():.0f} m round {i + gx:.0f},{j + gz:.0f}')
print('no way in to', [(i, TYPES[FIELD[i][0]], round(FIELD[i][3]), round(FIELD[i][4]), FIELD[i][5]) for i in FIELD if reached.get(i) == 'none']); print('gates open', sum(g['open'] for g in GATES), 'of', len(GATES)); print('farms', [(n, round(x), round(z), round(math.degrees(y))) for n, x, z, y in FARMS]); print('fields by', [(k_, TYPES[q[0]], round(q[3]), round(q[4]), round(q[5], 1)) for k_, q in FIELD.items()])
print('woods', [(n, round(float(WX[m].mean())), round(float(WZ[m].mean()))) for n, m in wood_at.items() if m.any()])

# ================================================================ a picture of it from the air, north up
if '--nomap' not in sys.argv:
    [globals().pop(k_) for k_ in [k_ for k_, v in globals().items() if isinstance(v, np.ndarray) and v.size >= gh * gw and k_ not in ('land', 'label', 'ground', 'N9', 'N22', 'N90')]]; C.clear(); cuts.clear(); label = label.astype(np.uint8)   # the measures are done with, and the picture's a big one
    Z_ = 3; col = {'none': (118, 116, 112), 'field': (120, 128, 74), 'green': (104, 128, 66), 'park': (98, 126, 62), 'allotments': (112, 102, 70), 'canalside': (106, 120, 70), 'riverside': (104, 118, 72), 'railside': (112, 112, 76), 'wood': (92, 104, 58), 'school': (108, 134, 68), 'cemetery': (112, 132, 78), 'pitch': (106, 146, 66), 'common': (122, 124, 72), 'dene': (88, 102, 56), 'water': (62, 76, 78), 'rail': (104, 96, 88), 'churchyard': (108, 126, 74), 'gap': (110, 118, 72), 'verge': (108, 128, 68)}
    pal = np.array([col.get(k_, (128, 124, 118)) for k_ in kinds], np.float32); FC = [(114, 130, 72), (156, 158, 92), (186, 166, 108), (116, 92, 70), (124, 134, 80), (134, 130, 80), (92, 112, 66), (136, 142, 80)]
    im_ = np.asarray(Image.fromarray(pal[land].astype(np.uint8)).resize((gw * Z_, gh * Z_), 0)).astype(np.float32); LB = label.repeat(Z_, 0).repeat(Z_, 1)
    for f, (t, ang, tone, *_r) in FIELD.items():
        sl = nd.find_objects((label == f).astype(np.int8))
        if not sl: continue
        sy, sx = sl[0]; sy, sx = slice(sy.start * Z_, sy.stop * Z_), slice(sx.start * Z_, sx.stop * Z_); m = LB[sy, sx] == f; a = math.radians(ang); w = (np.arange(sx.start, sx.stop, dtype=np.float32)[None] * math.cos(a) - np.arange(sy.start, sy.stop, dtype=np.float32)[:, None] * math.sin(a)) / Z_; st = {CUT: .07 * np.sign(np.sin(w * 6.283 / 12.4)), STUBBLE: .05 * np.sin(w * 6.283 / 2.4), PLOUGH: .09 * np.sin(w * 6.283 / 2.2), CORN: .07 * np.sin(w * 6.283 / 2.0) - .22 * (np.abs((w % 24) - 12) < .5), ROOTS: .12 * np.sin(w * 6.283 / 2.0)}.get(t, 0 * w); c_ = np.array(FC[t], np.float32) * (.88 + .24 * tone); im_[sy, sx][m] = (c_ * (1 + st[..., None]))[m]
    GR = ground.repeat(Z_, 0).repeat(Z_, 1)
    for v, c_, a in ((1, (84, 72, 50), .85), (2, (128, 104, 76), .85), (3, (128, 128, 76), .5)): m = GR == v; im_[m] = im_[m] * (1 - a) + np.array(c_, np.float32) * a
    mott = (1 + .05 * N22 + .035 * N9 + .05 * N90 * (label > 0)).astype(np.float32).repeat(Z_, 0).repeat(Z_, 1); np.clip(mott, .75, 1.25, out=mott); im_ *= mott[..., None]; np.clip(im_, 0, 255, out=im_); I = Image.fromarray(im_.astype(np.uint8)); del im_, GR, LB, mott; D = ImageDraw.Draw(I); V = lambda p: ((p[0] - gx) * Z_, (p[1] - gz) * Z_)
    SC = {'tarmac': (104, 104, 104), 'grass': None, 'soil': (110, 90, 68), 'flags': (150, 146, 138), 'gravel': (146, 136, 118), 'line': (226, 226, 220), 'meadow': None}
    for p in plots: D.polygon([V(q) for q in p[-1]], fill=(112, 122, 80) if profs[p[2]] not in SOLID else (128, 124, 116))
    D.polygon([V(q) for q in river], fill=(62, 76, 78)); D.line([V(q) for q in canal], fill=(66, 78, 70), width=10 * Z_); D.line([V(q) for q in burn], fill=(74, 82, 72), width=4 * Z_); [D.polygon([V(q) for q in pond(p)], fill=(66, 80, 78)) for p in ponds]
    for s in sorted(surfs, key=lambda s: s[1]):
        c_ = SC.get(surfaces[s[0]], (142, 138, 130))
        if c_: D.polygon([V(q) for q in s[2:]], fill=c_)
    for w_, l in FOOT + bpaths: D.line([V(q) for q in l], fill=(150, 144, 132), width=max(2, round(w_ * Z_)))
    for e_, c_ in ((1, (148, 144, 138)), (0, (92, 92, 94))):
        for s in ROADS: w_ = (s[2] + 2 * s[3] * e_) * Z_; D.line([V(q) for q in s[-1]], fill=c_, width=round(w_), joint='curve')
    for l in pts:
        for a, b_ in zip(l, l[1:]):
            if max(a[2], b_[2]) < 3 and math.dist(a[:2], b_[:2]) < 12: D.line([V(a), V(b_)], fill=(118, 108, 98), width=6 * Z_ if a[2] == 0 else 9 * Z_); D.line([V(a), V(b_)], fill=(70, 66, 62), width=2)
    rm = random.Random('map'); SH = Image.new('L', I.size, 0); DS = ImageDraw.Draw(SH); sun = lambda h: (h * .42 * Z_, -h * .30 * Z_)   # the shadows fall north-east (the picture is turned over at the end)
    sun = lambda h: (h * .42 * Z_, h * .30 * Z_)
    houses_ = [(rect(*p[7], math.radians(p[8]), max(4.2, min(9, math.dist(p[-1][0], p[-1][1]))), 8), 7) for p in homes] + [([tuple(np.array(q) * .9 + np.mean(p[-1], 0) * .1) for q in p[-1]], 8) for p in plots if profs[p[2]] in SOLID] + [(q, 18 if 'tower' in n else 10) for n, q in built] + [(q, 2 if n in ('trailer', 'bale.stack', 'silage.clamp') else 6 if n.startswith('barn') else 1) for n, q in SOLIDS]
    for q, h in houses_: a, b_ = sun(h); v = [V(k_) for k_ in q]; [DS.polygon([v[i], v[(i + 1) % 4], (v[(i + 1) % 4][0] + a, v[(i + 1) % 4][1] + b_), (v[i][0] + a, v[i][1] + b_)], fill=110) for i in range(4)]
    def blob(x, z, r, rr, n=11, j=.16): a0 = rr.random(); return [(x + math.cos((k_ + a0) / n * 6.283) * r * (1 + rr.uniform(-j, j)), z + math.sin((k_ + a0) / n * 6.283) * r * (1 + rr.uniform(-j, j))) for k_ in range(n)]
    for n, x, z, ya, s, t, fl in plants:
        r0, h0 = MODEL[n]
        if h0 * s > 1 and not n.startswith(('barn', 'fence', 'gate', 'stile', 'post', 'straw')): a, b_ = sun(h0 * s * .62); cx, cz = V((x, z)); r = (r0 * s if n not in HEDGE else 1.1) * Z_; DS.ellipse([cx + a - r, cz + b_ - r, cx + a + r, cz + b_ + r], fill=105)
    dk = np.asarray(SH.filter(ImageFilter.GaussianBlur(1))).astype(np.float32) / 255; I = Image.fromarray(np.concatenate([(np.asarray(I)[k_:k_ + 600] * (1 - .95 * dk[k_:k_ + 600, :, None])).clip(0, 255).astype(np.uint8) for k_ in range(0, gh * Z_, 600)])); D = ImageDraw.Draw(I)
    for k_, h, ax_, az_, bx_, bz_ in wbounds:
        if k_: D.line([V((ax_, az_)), V((bx_, bz_))], fill={1: (150, 146, 136), 2: (116, 96, 74), 3: (128, 122, 104)}[k_], width=2 if k_ == 1 else 1)
    for i, g in enumerate(bounds):
        if i not in ob and g[4] == -1 and bkinds[g[0]] != 'grave': D.line([V(g[2]), V(g[3])], fill=(98, 92, 84), width=1)
    TC = {'oak': (84, 98, 44), 'ash': (102, 118, 58), 'syc': (80, 104, 48), 'beech': (92, 100, 46), 'birch': (118, 128, 70), 'pine': (48, 70, 50), 'alder': (72, 92, 52), 'willow': (122, 136, 88), 'haw': (88, 100, 52), 'holly': (46, 68, 40), 'rowan': (108, 112, 54), 'hazel': (100, 114, 56), 'elder': (88, 106, 56), 'sloe': (74, 84, 52), 'briar': (92, 98, 54), 'gorse': (104, 112, 44), 'hedge': (84, 98, 50), 'fern': (124, 118, 60)}
    PC = {'bale.wrap.black': (36, 38, 40), 'bale.wrap.green': (150, 176, 140), 'bale.round.a': (218, 190, 118), 'bale.round.b': (186, 170, 116), 'bale.square': (222, 194, 122), 'straw.loose': (206, 180, 112), 'stile': (150, 126, 98), 'post.old': (120, 104, 84), 'bale.stack': (206, 176, 104), 'log.a': (118, 100, 80), 'log.b': (118, 100, 80), 'trailer': (96, 74, 62), 'trough': (150, 152, 154), 'feeder': (130, 134, 138), 'gate.steel': (196, 200, 202), 'gate.wood': (150, 126, 98), 'barn.shed': (138, 146, 142), 'barn.dutch': (146, 88, 66), 'barn.stone': (126, 112, 98), 'silage.clamp': (52, 54, 54)}
    def roof(q, c_): v = [V(k_) for k_ in q]; D.polygon(v, fill=c_); m0, m1 = ((v[0][0] + v[3][0]) / 2, (v[0][1] + v[3][1]) / 2), ((v[1][0] + v[2][0]) / 2, (v[1][1] + v[2][1]) / 2); D.polygon([v[0], v[1], m1, m0], fill=tuple(int(k_ * .82) for k_ in c_))
    for q, h in houses_[:len(plots) + len(built)]: c_ = rm.choice([(116, 84, 72), (124, 92, 78), (104, 100, 102), (112, 80, 68), (128, 100, 86)]); roof(q, c_ if h < 8 else (140, 138, 134))
    for n, q in SOLIDS: roof(q, PC.get(n, (110, 104, 96)))
    for n, x, z, ya, s, t, fl in sorted(plants, key=lambda p: MODEL[p[0]][1] * p[4]):
        r0, h0 = MODEL[n]; r = r0 * s * Z_; cx, cz = V((x, z)); key = n.split('.')[0]; a = math.radians(ya)
        if n == 'swath' or n.startswith(('fence', 'gate', 'stile')): l = {'swath': 1.5, 'fence.wire': 0, 'gate.steel': 1.8, 'gate.wood': 1.8, 'stile': 1.5}[n] * Z_; l and D.line([(cx - math.cos(a) * l, cz + math.sin(a) * l), (cx + math.cos(a) * l, cz - math.sin(a) * l)], fill=(124, 130, 72) if n == 'swath' else PC[n], width=4 if n == 'swath' else 3); continue
        if any(n == q[0] for q in SOLIDS) and n.startswith(('barn', 'silage')): continue
        if n in PC or key not in TC: c_ = PC.get(n, (112, 98, 80)); r = max(2, r * .8); D.ellipse([cx - r, cz - r, cx + r, cz + r], fill=c_); continue
        c_ = np.array(TC[key]) * (.80 + .4 * t / 255); f_ = lambda k_: tuple(int(min(255, q * k_)) for q in c_)
        if n in HEDGE: v = [(cx + math.cos(a) * u_ * Z_ + math.sin(a) * w_ * Z_, cz - math.sin(a) * u_ * Z_ + math.cos(a) * w_ * Z_) for u_, w_ in ((-1.5, -.8), (0, -1.1), (1.5, -.8), (1.5, .8), (0, 1.1), (-1.5, .8))]; D.polygon(v, fill=f_(.78)); D.ellipse([cx - 4, cz - 4, cx + 2, cz + 2], fill=f_(1.05)); continue
        D.polygon(blob(cx, cz, r, rm), fill=f_(.68)); D.polygon(blob(cx - r * .14, cz - r * .12, r * .76, rm, 9), fill=f_(.92))
        if r > 5:
            for _ in range(int(3 + r * .5)): q, w_ = rm.random() * 6.283, r * .62 * math.sqrt(rm.random()); e_ = r * rm.uniform(.13, .26); X, Y = cx - r * .2 + math.cos(q) * w_, cz - r * .16 + math.sin(q) * w_; D.ellipse([X - e_, Y - e_, X + e_, Y + e_], fill=f_(rm.uniform(.98, 1.26)))
    I.save('/tmp/greens_big.png') if '--big' in sys.argv else None
    MAPS = args[0] if args else __import__('tempfile').gettempdir()   # never among the game's own files
    U_ = I.transpose(Image.FLIP_TOP_BOTTOM); U_.resize((gw * 2, gh * 2), Image.LANCZOS).save(os.path.join(MAPS, 'map.png'))
    def crop(name, x, z, w=300, h=200): cx, cz = (x - gx) * Z_, (gz + gh - z) * Z_; U_.crop((int(cx - w * Z_ / 2), int(cz - h * Z_ / 2), int(cx + w * Z_ / 2), int(cz + h * Z_ / 2))).save(os.path.join(MAPS, f'crop.{name}.png'))
    for n, x, z, w, h in [('west', -1300, -330, 480, 400), ('northwest', -1330, 640, 440, 400), ('dene', -930, 330, 420, 420), ('park', 590, 230, 420, 340), ('estate', 230, 330, 420, 340), ('hollins', -760, 470, 420, 340), ('east', 1350, 150, 200, 420), ('north', -500, 830, 560, 140), ('ings', 960, 620, 420, 340), ('heap', 1200, 260, 260, 360), ('farm', *(FARMS[0][1:3] if FARMS else (0, 0)), 260, 200), ('west2', -1300, 0, 440, 260)]: crop(n, x, z, w, h)
    say('map drawn')
