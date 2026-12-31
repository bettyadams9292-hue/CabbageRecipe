"""Hard Graft's countryside plants: mature and woodland trees, young ones, thicket and hedge, grown for Resources/Greens (read by Scripts/Game/Greens).
Leaves and bark are the same CC0 photographs as grow.py's. Each plant has three meshes, near to far, and a picture of itself for further off still.
python3 greens.py <asset library> [names]   (writes into Assets/HardGraft/Resources/Greens)"""
import sys, os, math, random, struct
import numpy as np, cv2
HERE = os.path.dirname(os.path.abspath(__file__)); LIB = sys.argv[1]; ONLY = sys.argv[2:]; DEST = os.path.join(HERE, '../../Assets/HardGraft/Resources/Greens/'); os.makedirs(DEST, exist_ok=True)
src = open(os.path.join(HERE, 'grow.py')).read(); argv = sys.argv; sys.argv = ['grow', LIB, '/tmp/trees']; exec(compile(src[:src.index("LIST = [")], 'grow', 'exec')); sys.argv = argv
import bpy
from mathutils import Vector
old_shape = shape
def shape(kind, rng):
    if kind not in ('beech', 'alder', 'hazel', 'sloe', 'elder', 'holly', 'briar'): return old_shape(kind, rng)
    W, H = 220, 160; yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); t = (xx - 20) / (W - 30); v = (yy - H / 2) / (H / 2); s = np.clip(t, 0, 1); teeth, wave, n = .02, 0, 40
    if kind == 'beech': w = .62 * np.abs(np.sin(np.pi * s ** .85)) ** .75; wave = .05; n = 24
    elif kind == 'alder': w = .82 * np.abs(np.sin(np.pi * s ** .72)) ** .62; teeth = .05
    elif kind == 'hazel': w = .86 * np.abs(np.sin(np.pi * s ** .70)) ** .62; teeth = .07; n = 60
    elif kind == 'sloe': w = .46 * np.abs(np.sin(np.pi * s ** .9)) ** .8
    elif kind == 'elder': w = .44 * np.abs(np.sin(np.pi * s ** .8)) ** .85; teeth = .06; n = 60
    elif kind == 'briar': w = .56 * np.abs(np.sin(np.pi * s ** .8)) ** .8; teeth = .08; n = 50
    else: w = .56 * np.abs(np.sin(np.pi * s ** .9)) ** .7 * (.72 + .5 * np.abs(np.cos(s * 14)) ** 3)
    w = w * (1 + teeth * np.sign(np.sin(s * n * 1.6)) * (s > .05) + wave * np.sin(s * n)); a = ((np.abs(v) < w) & (t > 0) & (t < 1)).astype(np.float32); a = np.maximum(a, ((np.abs(yy - H / 2) < 2.2) & (xx > 0) & (t < .1)))
    vein = np.exp(-((v / .03) ** 2)) + .5 * np.exp(-((((t * 8 - np.abs(v) * 2.4) % 1) - .5) / .1) ** 2) * (np.abs(v) < w); g = .9 * surface(rng, H, W) + .18 * vein + .10 * (v > 0); return np.dstack([g, g, g, cv2.GaussianBlur(a, (3, 3), 0)])

# ---------------------------------------------------------------- foliage pictures: four sprigs each
def needles(seed, path, green, tips=None, flower=None, long=70, thick=2):
    """Pine sprays, and gorse: spikes along a stem, with its yellow flowers."""
    rng = np.random.default_rng(seed); tiles = []
    for _ in range(4):
        S_ = 512; can = np.zeros((S_, S_, 4), np.float32); can[..., :3] = np.array(green) * .7; stems = [((256, 505), -math.pi / 2 + rng.normal(0, .1), 420)]
        for k in range(9): y = 440 - k * 42; stems.append(((256 + rng.normal(0, 6), y), -math.pi / 2 + (1 if k % 2 else -1) * rng.uniform(.5, 1.0), rng.uniform(120, 230) * (1 - k * .05)))
        for (x, y), a, L in stems:
            n = int(L / 5)
            for i in range(n):
                a += rng.normal(0, .025); x += math.cos(a) * 5; y += math.sin(a) * 5; k = .55 + .5 * i / n; cv2.circle(can, (int(x), int(y)), 3, (.12, .16, .22, 1), -1)
                for sd in (-1, 1):
                    b = a + sd * rng.uniform(.35, .95); l = long * rng.uniform(.6, 1.05); c = np.array(green) * k * rng.uniform(.75, 1.25); cv2.line(can, (int(x), int(y)), (int(x + math.cos(b) * l), int(y + math.sin(b) * l)), (*[float(q) for q in c], 1.), thick, cv2.LINE_AA)
                if flower and i > n * .45 and rng.random() < .30: cv2.circle(can, (int(x + rng.normal(0, 9)), int(y + rng.normal(0, 9))), int(rng.integers(5, 9)), (*[float(q * rng.uniform(.8, 1.1)) for q in flower], 1.), -1, cv2.LINE_AA)
        tiles.append(can)
    save(tiles, path)
def save(t, path):
    q = np.vstack([np.hstack(t[:2]), np.hstack(t[2:])]); a = np.clip(q[..., 3], 0, 1); rgb = q[..., :3]; m = (a > .5).astype(np.float32); f = cv2.GaussianBlur(rgb * m[..., None], (0, 0), 9) / np.maximum(cv2.GaussianBlur(m, (0, 0), 9), 1e-3)[..., None]
    mean = rgb[a > .5].mean(0); rgb = np.where(m[..., None] > 0, rgb, np.where(cv2.GaussianBlur(m, (0, 0), 9)[..., None] > .01, f, mean)); cv2.imwrite(path, np.dstack([np.clip(rgb * 255, 0, 255), np.clip(a * 255, 0, 255)]).astype(np.uint8))
old_sprig = sprig
def sprig(sp, rng):
    can = old_sprig(dict(sp, berries=0), rng); yy, xx = np.nonzero(can[80:430, 80:430, 3] > .8)
    for _ in range(sp.get('berries', 0) * 2):
        i = rng.integers(len(yy)); x, y = xx[i] + 80, yy[i] + 80
        for _ in range(9): cv2.circle(can, (int(x + rng.normal(0, 9)), int(y + rng.normal(0, 8))), 4, (.08, .10 + rng.random() * .05, .52, 1.), -1, cv2.LINE_AA)
    return can
def willow_photos():
    c = cv2.imread(f'{GC}LeafSet013/LeafSet013_2K-JPG_Color.jpg'); o = cv2.imread(f'{GC}LeafSet013/LeafSet013_2K-JPG_Opacity.jpg', 0); k, l, st, _ = cv2.connectedComponentsWithStats((o > 127).astype(np.uint8)); r = []
    for i in range(1, k):
        x, y, w, h, a = st[i]
        if a > 4000: r.append(np.rot90(np.dstack([c[y:y+h, x:x+w], np.where(l[y:y+h, x:x+w] == i, o[y:y+h, x:x+w], 0)]), 3).copy())
    return r
L_ = {
 'oak': dict(leaf='oak', green=G(92, 106, 48), twig=G(86, 76, 62), side=7, size=74, full=.85), 'beech': dict(leaf='beech', green=G(88, 112, 46), twig=G(92, 80, 66), side=8, size=58, full=.9),
 'ash': dict(leaf='leaflet', green=G(100, 122, 62), twig=G(96, 100, 74), side=6, size=62, full=1, pinnate=1), 'sycamore': dict(leaf='maple', green=G(84, 104, 50), twig=G(92, 74, 58), side=5, size=104, full=.75),
 'birch': dict(leaf='birch', green=G(112, 128, 60), twig=G(70, 48, 42), side=8, size=46, full=.6, droop=1), 'rowan': dict(leaf='leaflet', green=G(96, 114, 58), twig=G(92, 82, 66), side=7, size=46, full=1, pinnate=1, berries=2),
 'haw': dict(leaf='haw', green=G(78, 98, 44), twig=G(74, 62, 52), side=10, size=40, full=.95, berries=1), 'alder': dict(leaf='alder', green=G(70, 96, 50), twig=G(76, 66, 56), side=7, size=60, full=.85),
 'willow': dict(leaf='willow', green=G(122, 140, 88), twig=G(122, 112, 70), side=8, size=92, full=.9, droop=1), 'hazel': dict(leaf='hazel', green=G(100, 124, 54), twig=G(98, 80, 60), side=6, size=82, full=.8),
 'sloe': dict(leaf='sloe', green=G(66, 84, 44), twig=G(48, 40, 38), side=11, size=36, full=1), 'elder': dict(leaf='elder', green=G(96, 118, 56), twig=G(120, 108, 86), side=6, size=58, full=1, pinnate=1), 'holly': dict(leaf='holly', green=G(42, 66, 34), twig=G(60, 72, 44), side=8, size=58, full=1, berries=1),
 'briar': dict(leaf='briar', green=G(92, 114, 58), twig=G(98, 82, 52), side=8, size=40, full=1, pinnate=1, berries=1),
}
B_ = {'oak': dict(bark='Bark001/Bark001_2K-JPG_Color.jpg', barkk=.88), 'ash': dict(bark='Bark002/Bark002_2K-JPG_Color.jpg', barkk=1.15), 'smooth': dict(bark='Bark006/Bark006_2K-JPG_Color.jpg', barkk=1.05), 'syc': dict(bark='Bark006/Bark006_2K-JPG_Color.jpg', barkk=.85), 'birch': dict(bark='Bark006/Bark006_2K-JPG_Color.jpg', birch=1), 'thorn': dict(bark='Bark014/Bark014_2K-JPG_Color.jpg', barkk=.9), 'pine': dict(bark='pine_bark/pine_bark_diff_2k.jpg')}

# ---------------------------------------------------------------- growing
class Plant:
    """lod: three lists of parts. Bark is tubes, leaves are cards; every corner carries how deep in the crown it is (shade), so a big tree has an inside."""
    def __init__(s): s.tubes, s.cards = [], []
    def tube(s, pts, rad, order): s.tubes.append((pts, rad, order))
def fork(R, P, p, d, L, r, order, sp, up):
    """One limb: bends as it goes, throws side branches, ends in twigs."""
    n = 6 if order < 2 else 4; pts = [p.copy()]; rad = [r]; bend = sp.get('bend', .11) * (1 + .3 * order); hang = sp.get('hang', 0)
    for i in range(n): d = (d + Vector((R.gauss(0, bend), R.gauss(0, bend), R.gauss(0, bend) + up * (1 - i / n) - hang * (i / n) * (.4 + .3 * order)))).normalized(); p = p + d * L / n; pts.append(p.copy()); rad.append(max(.006, r * (1 - .80 * (i + 1) / n)))
    P.tube(pts, rad, order); last = sp.get('orders', 3)
    if order >= last:
        for k in range(sp['cards']): u = (k + R.random()) / sp['cards'] * .85 + .2; i = min(n - 1, int(u * n)); q = pts[i].lerp(pts[i + 1], min(1, u * n - i)); P.cards.append((q, (pts[i + 1] - pts[i]).normalized()))
        P.cards.append((pts[-1], d)); return
    kids = sp['kids'][order - 1] + (1 if sp['h'] > 5 else 0)
    for k in range(2 + 2 * (order > 1)): u = .42 + .58 * (k + R.random()) / (2 + 2 * (order > 1)); i = min(n - 1, int(u * n)); q = pts[i].lerp(pts[i + 1], min(1, u * n - i)); P.cards.append((q, ((pts[i + 1] - pts[i]).normalized() + Vector((R.gauss(0, .7), R.gauss(0, .7), R.gauss(.1, .5)))).normalized()))   # leaves along the limb as well as at its ends
    for k in range(kids):
        u = .22 + .74 * (k + R.random() * .7) / kids; i = min(n - 1, int(u * n)); q = pts[i].lerp(pts[i + 1], u * n - i); ax = (pts[i + 1] - pts[i]).normalized(); side = ax.cross(Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, .55)))).normalized(); d2 = (ax * R.uniform(.55, .95) + side * R.uniform(.6, 1.0) + Vector((0, 0, .10 - hang * .5))).normalized()
        fork(R, P, q, d2, L * R.uniform(.44, .70) * (1.12 - .4 * u), max(.008, r * (1 - .75 * u) * .62), order + 1, sp, up * .5)
    fork(R, P, pts[-1], d, L * .38, max(.008, rad[-1]), last, sp, up * .5)
def tree(sp, seed):
    R = random.Random(seed); P = Plant(); H = sp['h']; stems = sp.get('stems', 1)
    for s_i in range(stems):
        a = 6.283 * s_i / stems + R.random() * .8; out = Vector((math.cos(a), math.sin(a), 0)) * (sp.get('spread', .35) if stems > 1 else 0); p = out * .35 + Vector((0, 0, -.45)); d = (Vector((R.gauss(0, sp.get('lean', .03)), R.gauss(0, sp.get('lean', .03)), 1)) + out * .9).normalized(); lead = H * sp.get('lead', .86) * (R.uniform(.72, 1) if stems > 1 else 1); n = 11; T = [p.copy()]; r0 = sp['r']; bend = sp.get('crook', .05)
        for i in range(n): d = (d + Vector((R.gauss(0, bend), R.gauss(0, bend), .07))).normalized(); p = p + d * lead / n; T.append(p.copy())
        flare = [1.55, 1.12] + [1] * (n - 1); rad = [r0 * ((1 - i / n) ** .75 * .93 + .07) * flare[i] for i in range(n + 1)]; P.tube(T, rad, 0); at = lambda t: (T[int(t * n)].lerp(T[min(n, int(t * n) + 1)], t * n - int(t * n)), rad[int(t * n)])
        N1 = max(3, round(sp['limbs'] * (1.45 if sp['h'] > 5 else 1.15) / (stems ** .6))); turn = R.random() * 6
        for k in range(N1):
            t = k / max(1, N1 - 1); z = sp['clear'] + (lead * .96 - sp['clear']) * t ** sp.get('low', .8); q, r = at(min(.995, z / lead)); turn += 2.4 + R.gauss(0, .3); L = max(.35, sp['wide'] / 2 * sp['env'](t) * R.uniform(.78, 1.15)); pitch = sp['pitch'][0] + (sp['pitch'][1] - sp['pitch'][0]) * t + R.gauss(0, .12)
            fork(R, P, q, Vector((math.cos(turn) * math.cos(pitch), math.sin(turn) * math.cos(pitch), math.sin(pitch))), L * .95, min(r * .66, .015 + L * .026), 1, sp, sp.get('lift', .10))
        for _ in range(3): fork(R, P, T[-1], (d + Vector((R.gauss(0, .4), R.gauss(0, .4), .4))).normalized(), lead * .14, rad[-1], 2, sp, .1)
    k = H / max(q.z for q, _ in P.cards); P.tubes = [([q * k for q in p], [v * k for v in r], o) for p, r, o in P.tubes]; P.cards = [(q * k, d) for q, d in P.cards]
    if sp.get('under'):   # room to walk beneath: pruned up in a street or a park, browsed level by cattle in a field. Low boughs are bent up, not cut off
        U_ = sp['under']; up = lambda q: Vector((q.x, q.y, U_ + .8 * math.log1p(math.exp(min(60, (q.z - U_) / .8))))); P.tubes = [(p if o == 0 else [up(q) for q in p], r, o) for p, r, o in P.tubes]; P.cards = [(up(q), Vector((d.x, d.y, max(d.z, -.1))).normalized() if q.z < U_ + 1 else d) for q, d in P.cards]
    return P
def hedge(sp, seed):
    """A length of field hedge along x: stems at the bottom, the rest leaf. Its ends run past its length, so the next one closes on it."""
    R = random.Random(seed); P = Plant(); L, H, W = sp['long'], sp['h'], sp['wide']; bump = [R.uniform(-1, 1) for _ in range(8)]
    top = lambda x: H * (1 + sp['uneven'] * (.6 * math.sin(x * 2.1 + bump[0] * 3) + .4 * math.sin(x * 4.7 + bump[1] * 3)) * math.cos(x / L * math.pi * .9)); wide = lambda x, z: W / 2 * (.62 + .38 * math.sin(math.pi * min(1, max(0, z / top(x))) ** .8)) * (1 + sp['uneven'] * .8 * math.sin(x * 2.9 + bump[2] * 3)) * (math.sqrt(max(0, 1 - max(0, (z / top(x) - .72) / .30) ** 2)) if not sp.get('flat') else (1 if z < top(x) * .93 else .85))
    for k in range(int(L * 4)):
        x = (k + R.random()) / (L * 4) * L - L / 2; y = R.gauss(0, W * .12); pts = [Vector((x, y, -.1))]; d = Vector((R.gauss(0, .35), R.gauss(0, .30), 1)).normalized()
        for i in range(4): d = (d + Vector((R.gauss(0, .22), R.gauss(0, .2), .05))).normalized(); pts.append(pts[-1] + d * top(x) * .22)
        P.tube(pts, [.035 * (1 - .18 * i) * R.uniform(.6, 1.2) for i in range(5)], 1)
    n = int(sp['leafy'] * L * (H * 2 + W))
    for _ in range(n):
        x = R.uniform(-.5, .5) * (L + .25); z = top(x) * (.10 + .90 * R.random() ** .75); sd = R.choice((-1, 1)); t = R.random(); y = sd * wide(x, z) * (R.uniform(.70, 1.0) if t < .8 else R.uniform(0, .7))
        if R.random() < .30: z = top(x) * R.uniform(.88, 1.0); y = R.uniform(-1, 1) * wide(x, z)
        o = Vector((R.gauss(0, .3), y / (W / 2) * 1.0, (z / top(x) - .35) * 1.3)).normalized(); P.cards.append((Vector((x, y * .92, z - sp['card'] * .35)), (o + Vector((0, 0, .5))).normalized()))
    if sp.get('stray'):
        for _ in range(int(L * sp['stray'])): x = R.uniform(-.5, .5) * L; P.cards.append((Vector((x, R.gauss(0, W * .2), top(x) * .9)), Vector((R.gauss(0, .3), R.gauss(0, .3), 1)).normalized()))
    P.core = [(x_, top(x_), wide) for x_ in np.linspace(-L / 2 - .05, L / 2 + .05, 6)]; return P
def smooth(p, r, k):
    """The same line with k steps for each one, bent through the same places."""
    P_, R_ = [], []
    for i in range(len(p) - 1):
        a, b, c, d = p[max(0, i - 1)], p[i], p[i + 1], p[min(len(p) - 1, i + 2)]
        for j in range(k): t = j / k; P_.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)); R_.append(r[i] + (r[i + 1] - r[i]) * t)
    return P_ + [p[-1]], R_ + [r[-1]]
SPRAY, BOUGH = .60, 1.70   # how wide the pictures are (sprays.py)
def meshes(P, sp, seed):
    """Four meshes: (positions, normals, uvs, corners, bark faces, leaf faces, tangents) each. Corners: how deep in the crown (light at the outside), the
    spray's own green, and moss on bark. Leaves are sprays and boughs, folded along the stem and drooping at the tip, never flat; further off there are fewer
    and bigger boughs, so a leaf stays the size it is."""
    pts = np.array([tuple(q) for q, _ in P.cards]); c = pts.mean(0); half = np.maximum(pts.std(0) * 1.95, .3); c[2] -= half[2] * .2; out = []; is_hedge = hasattr(P, 'core'); H = float(pts[:, 2].max()); big = H > 5 and not is_hedge; tight = sp.get('tight', 1)
    area = 4 * math.pi * ((half[0] * half[1] + half[0] * half[2] + half[1] * half[2]) / 3) * sp.get('thick', 1)
    if is_hedge: area = sp['long'] * (sp['h'] * 2 + sp['wide']) * 2.7
    if big: PLAN = [((BOUGH * .70 * tight, area * 1.9, 1900, 2), (SPRAY * 1.05, area * .60, 4000, 2)), ((BOUGH * .80 * tight, area * 2.1, 1500, 1), (SPRAY * 1.3, area * .30, 900, 1)), ((BOUGH * .82, area * 2.2, 1150, 1),), ((BOUGH * 1.05, area * 2.2, 640, 1),)]
    else: PLAN = [((SPRAY * 1.02 * tight, area * 3.1, 2600, 2),), ((BOUGH * .52 * tight, area * 2.6, 700, 2),), ((BOUGH * .78 * tight, area * 2.0, 200, 1),), ((BOUGH * 1.0 * tight, area * 1.5, 60, 1),)]
    lines = [(8, 9, (16, 8, 5, 3), 3), (3, 2, (9, 5, 3, 3), 2), (2, 2, (6, 3, 3, 3), 1), (0, 1, (5, 3, 3, 3), 1)]   # enough of the twigs that no spray hangs in the air by itself
    for lod in range(4):
        R = random.Random(seed + 5); V, N, T, U, C, fb, fl = [], [], [], [], [], [], []; _, orders, sides, fine = lines[lod]
        for p, r, o in P.tubes:
            if o > orders or (lod >= 1 and o == 1 and r[0] < (.0, .0, .025, .05)[lod]) or (o == 2 and r[0] < (0, .011, .017, 1)[lod]): continue
            if lod == 0 and o >= 3 and R.random() < .55: continue
            if o == 0 and lod < 2: p, r = smooth(p, r, 4 if lod == 0 else 2)
            elif lod == 0 and o == 1 and r[0] > .05: p, r = smooth(p, r, 2)
            s = sides[min(o, 3)]; step = 1 if lod < 2 else 2; idx = list(range(0, len(p), step)); idx += [len(p) - 1] if idx[-1] != len(p) - 1 else []; base = len(V); run = 0; round_ = max(1, round(2 * math.pi * r[min(len(r) - 1, 4)] / .85)); tile = max(.25, 2 * math.pi * r[min(len(r) - 1, 4)] / round_); a = None; lobes = 4 + seed % 3; ph = R.random() * 6
            for j, i in enumerate(idx):
                d = (p[min(i + 1, len(p) - 1)] - p[max(i - 1, 0)]).normalized(); a = (a - d * a.dot(d)).normalized() if a is not None else d.cross(Vector((1, 0, .01)) if abs(d.x) < .9 else Vector((0, 1, 0))).normalized(); b = d.cross(a)
                if j: run += (p[i] - p[idx[j - 1]]).length
                collar = 1 + (.20 * max(0, 1 - run / (r[0] * 3 + .02)) if o else 0) if j or not o else .42; z = p[i].z
                for k in range(s + 1):
                    t = 2 * math.pi * k / s; w = a * math.cos(t) + b * math.sin(t); q = r[i] * collar
                    if o == 0 and not is_hedge:   # roots spreading into the ground, and a trunk that isn't turned on a lathe
                        root = math.exp(-max(0, z + .05) / (r[0] * .75 + .05)); q *= 1 + root * (.75 * max(0, math.cos(t * lobes / 2 + ph)) ** 2 + .06) + .045 * math.sin(t * 3 + z * 1.3 + ph) + .035 * math.sin(t * 5 - z * 2.1 + ph * 2) * (lod < 2)
                    V.append(tuple(p[i] + w * q)); N.append(tuple(w)); T.append((*tuple(b * math.cos(t) - a * math.sin(t)), 1)); U.append((k / s * round_, run / (2 * tile)))
                    moss = max(0, 1 - max(0, z) / (.9 + 1.2 * min(1, r[0] * 2))) * .9 + .30 * max(0, w.y) * (o < 2) + .35 * max(0, w.z) * (o >= 1); deep = np.linalg.norm((np.array(tuple(p[i])) - c) / half); C.append((float(np.clip(.52 + .48 * max(deep - .35, (c[2] - half[2] * .7 - z) / 2), .5, 1)), .5, min(1, moss)))
            for i in range(len(idx) - 1):
                for k in range(s): A, B = base + i * (s + 1) + k, base + (i + 1) * (s + 1) + k; fb += [(A, B, B + 1), (A, B + 1, A + 1)]
        if is_hedge:   # a dark inside, so no light comes through the bottom of it
            rings = []
            for x, h, wide in P.core:
                ring = [(-.38 * wide(x, h * .1), .02 * h), (-.46 * wide(x, h * .5), h * .5), (-.34 * wide(x, h * .8), h * .70), (0, h * .76), (.34 * wide(x, h * .8), h * .70), (.46 * wide(x, h * .5), h * .5), (.38 * wide(x, h * .1), .02 * h)]; rings.append(len(V))
                for y, z in ring: V.append((float(x), y, z)); n_ = np.array([0, y, z - h * .4]); n_ = n_ / max(1e-3, np.linalg.norm(n_)); N.append(tuple(n_)); T.append((1, 0, 0, 1)); U.append((x * .8, (y + z) * .8)); C.append((.20 + .16 * z / h, .5, .6))
            for i in range(len(rings) - 1):
                for k in range(6): A, B = rings[i] + k, rings[i + 1] + k; fb += [(A, A + 1, B + 1), (A, B + 1, B)]
        for size0, cover, most, rows in PLAN[lod]:
            bough = size0 > .8; want = int(max(10, min(most, cover / (size0 * size0 * (.34 if bough else .36))))); R = random.Random(seed + (7 if bough else 9)); order = list(range(len(P.cards))); R.shuffle(order)
            if lod == 3: far = sorted(order[:want * 3], key=lambda i: -np.linalg.norm((pts[i] - c) / half)); order = far
            for n_ in range(want):
                i = order[n_ % len(order)]; p, d = P.cards[i]; again = n_ // len(order); hang = sp.get('hang', 0)
                p = p + Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, .8))) * (.16 + .16 * min(again, 2)) * (1 if big else .35); q = (np.array(tuple(p)) - c) / half; ln = np.linalg.norm(q); away = Vector(q / ln) if ln > .1 else Vector((0, 0, 1))
                dd = (d * .8 + away * .75 + Vector((R.gauss(0, .38), R.gauss(0, .38), R.gauss(0, .34) + sp.get('face', .10) - hang * 1.5))).normalized(); size = size0 * R.uniform(.80, 1.16); up = (away * .55 + Vector((0, 0, .85)) + Vector((R.gauss(0, .55), R.gauss(0, .55), R.gauss(0, .40)))).normalized()
                if hang and dd.z < -.3: up = (away + Vector((R.gauss(0, .5), R.gauss(0, .5), .1))).normalized()
                side = dd.cross(up); side = side.normalized() if side.length > .08 else dd.orthogonal().normalized(); up = side.cross(dd); cell = R.randrange(4); mirror = R.random() < .5; back = (.55 if bough else .30) if big else (.45 if bough else .25); p = p - dd * size * back
                fold = R.uniform(.16, .44) * (1 if lod < 3 else .7); droop = R.uniform(.08, .34) + hang * .3; b = len(V); own = float(np.clip(.5 + R.gauss(0, .11), 0, 1)); x0 = (.5 if bough else 0) + (cell % 2) * .25; y0 = .5 * (1 - cell // 2); cols = 2
                for j in range(rows + 1):
                    y = j / rows
                    for k in range(cols + 1):
                        x = k / cols - .5; w = p + side * (x * size) + dd * (y * size * (1 - .12 * droop * y)) + up * (size * (abs(x) * fold * (1.1 - .5 * y) - droop * y * y)); w.z = max(w.z, .03); V.append(tuple(w))
                        e = (np.array(tuple(w)) - c) / half; ln = np.linalg.norm(e); ball = Vector(e / ln) if ln > .05 else Vector((0, 0, 1)); face = (up * (1 + 2 * droop * y * .5) + dd * (2 * droop * y * .6) - side * (fold * (2 * x) * .9)).normalized(); face = -face if face.dot(ball + Vector((0, 0, .5))) < 0 else face
                        nn = (face * (.55, .38, .24, .16)[lod] + ball * .70 + Vector((0, 0, .12))).normalized(); N.append(tuple(nn)); tt = side - nn * side.dot(nn); tt = tt.normalized() if tt.length > .05 else side; tt = -tt if mirror else tt; T.append((*tuple(tt), 1 if nn.cross(tt).dot(dd) > 0 else -1))
                        u_ = (.5 - x) if mirror else (x + .5); U.append((x0 + (.003 + u_ * .494) * .5, y0 + .003 + y * .494)); C.append((float(np.clip(.30 + .70 * max(0, ln - .22) ** 1.05 + .10 * e[2], .28, 1)), own, 0))
                for j in range(rows):
                    for k in range(cols): A = b + j * 3 + k; fl += [(A, A + 1, A + 4), (A, A + 4, A + 3)]
        out.append((np.array(V, np.float32), np.array(N, np.float32), np.array(U, np.float32), np.array(C, np.float32), np.array(fb, np.int32).reshape(-1, 3), np.array(fl, np.int32).reshape(-1, 3), np.array(T, np.float32)))
    return out
CORNER = np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('c', 'u1', 4), ('u', '<f2', 2)])
def write(name, sp, M, scale=1):
    """GRN2: leaf and bark names, how it turns in autumn, trunk radius, shiver, then the meshes, corner by corner (Blender's z up becomes y up)."""
    b = b'GRN2'; put_ = lambda s: struct.pack('<B', len(s)) + s.encode(); b += put_(sp['leaves']) + put_(sp['bark']) + struct.pack('<fff', sp.get('turns', 1), sp.get('solid', 0), sp.get('flutter', 1)); b += struct.pack('<B', len(M)); by = lambda v: np.clip(np.round(v * 127), -127, 127)
    for V, N, U, C, fb, fl, T in M:
        assert len(V) < 65536, len(V); v = np.zeros(len(V), CORNER); v['p'] = V[:, [0, 2, 1]]; v['n'][:, :3] = by(N[:, [0, 2, 1]]); v['t'][:, :3] = by(T[:, [0, 2, 1]]); v['t'][:, 3] = T[:, 3] * -127; v['u'] = U; v['c'][:, :3] = np.clip(C * 255, 0, 255); v['c'][:, 3] = 255
        flip = lambda f: f[:, [0, 2, 1]].astype('<u2').ravel(); b += struct.pack('<iii', len(v), len(fb) * 3, len(fl) * 3) + v.tobytes() + flip(fb).tobytes() + flip(fl).tobytes()
    open(DEST + name + '.bytes', 'wb').write(b); return b

cosy = lambda a, k=.55, lo=.28: (lambda t: max(lo, math.cos(t * a) ** k)); tall = lambda t: max(.22, s_(math.pi * min(1, .22 + .78 * t)) ** .65)
KINDS = {
 # Standing in the open: big, low and wide.
 'oak.field': dict(under=2.3, leaves='oak', bark='oak', h=14.5, clear=2.6, wide=15, r=.48, limbs=15, kids=(5, 4), cards=5, card=1.12, pitch=(.05, 1.1), lead=.72, env=cosy(1.3), crook=.08, bend=.15, solid=.55),
 'oak.old': dict(under=2.1, leaves='oak', bark='oak', h=11.5, clear=2.0, wide=14, r=.62, limbs=13, kids=(5, 4), cards=5, card=1.02, pitch=(.08, .95), lead=.64, env=cosy(1.2), crook=.13, bend=.19, solid=.7),
 'beech.park': dict(under=2.5, leaves='beech', bark='smooth', h=18, clear=2.4, wide=15, r=.52, limbs=19, kids=(5, 4), cards=5, card=1.18, pitch=(.10, 1.15), lead=.84, env=tall, solid=.6),
 'syc.field': dict(under=2.3, leaves='sycamore', bark='syc', h=15, clear=2.4, wide=13, r=.42, limbs=17, kids=(5, 4), cards=5, card=1.12, pitch=(.20, 1.1), lead=.82, env=tall, solid=.5),
 'ash.field': dict(under=2.4, leaves='ash', bark='ash', h=16.5, clear=3.2, wide=11.5, r=.38, limbs=15, kids=(5, 4), cards=5, card=1.12, pitch=(.45, 1.15), lead=.84, env=tall, solid=.45),
 # Grown up close in a wood: drawn up tall, bare below.
 'oak.wood': dict(leaves='oak', bark='oak', h=17, clear=5.6, wide=11, r=.32, limbs=12, kids=(5, 3), cards=5, card=1.12, pitch=(.35, 1.1), lead=.86, env=dome, crook=.05, solid=.38),
 'beech.wood': dict(leaves='beech', bark='smooth', h=20, clear=6.5, wide=12, r=.36, limbs=13, kids=(5, 3), cards=5, card=1.18, pitch=(.35, 1.1), lead=.88, env=dome, solid=.42),
 'syc.wood': dict(leaves='sycamore', bark='syc', h=16.5, clear=5, wide=10.5, r=.27, limbs=12, kids=(5, 3), cards=5, card=1.12, pitch=(.4, 1.1), lead=.88, env=dome, solid=.33),
 'ash.wood': dict(leaves='ash', bark='ash', h=18, clear=6.2, wide=9.5, r=.25, limbs=11, kids=(5, 3), cards=5, card=1.08, pitch=(.6, 1.15), lead=.9, env=dome, solid=.32),
 'birch.a': dict(leaves='birch', bark='birch', h=14, clear=3.2, wide=7.4, r=.17, limbs=19, kids=(4, 3), cards=4, card=.88, pitch=(.55, 1.15), hang=.34, lead=.95, env=tall, lean=.06, solid=.22),
 'birch.b': dict(leaves='birch', bark='birch', h=10, clear=2.4, wide=5, r=.12, limbs=16, kids=(4, 3), cards=3, card=.85, pitch=(.5, 1.1), hang=.32, lead=.95, env=tall, lean=.10, solid=.18),
 'pine': dict(leaves='pine', bark='pine', h=17, clear=8.5, wide=7.5, r=.27, limbs=13, kids=(4, 3), cards=5, card=1.02, pitch=(.05, .8), lead=.95, env=cosy(1.2, .5, .3), bend=.16, turns=0, solid=.35),
 'alder': dict(leaves='alder', bark='syc', h=12, clear=1.8, wide=6, r=.18, limbs=18, kids=(4, 3), cards=4, card=.92, pitch=(.25, 1.1), lead=.94, env=tall, stems=2, spread=.35, solid=.3),
 'willow': dict(under=1.5, leaves='willow', bark='oak', h=12, clear=1.9, wide=12, r=.42, limbs=15, kids=(5, 4), cards=5, card=1.12, pitch=(.35, 1.1), hang=.20, lead=.68, env=cosy(1.1), crook=.10, lean=.12, solid=.55),
 'rowan': dict(leaves='rowan', bark='smooth', h=7.5, clear=1.8, wide=4.6, r=.11, limbs=14, kids=(4, 3), cards=3, card=.80, pitch=(.5, 1.15), env=dome, solid=.18),
 'haw.tree': dict(leaves='haw', bark='thorn', h=5.8, clear=1.1, wide=5.6, r=.16, limbs=14, kids=(5, 4), cards=3, card=.70, pitch=(.10, 1.0), lead=.75, env=cosy(1.25), crook=.12, bend=.2, lean=.12, solid=.28),
 'holly': dict(leaves='holly', bark='smooth', h=6, clear=.5, wide=3.6, r=.10, limbs=20, kids=(4, 3), cards=3, card=.62, pitch=(.05, 1.0), lead=.95, env=cosy(1.4, .8, .15), turns=0, flutter=.4, solid=.3),
 # Coming up underneath, and at the edge.
 'birch.young': dict(leaves='birch', bark='birch', h=4.2, clear=.8, wide=1.9, r=.04, limbs=12, kids=(3,), orders=2, cards=3, card=.62, pitch=(.6, 1.15), hang=.18, lead=.95, env=tall, solid=.08),
 'ash.young': dict(leaves='ash', bark='ash', h=3.6, clear=1.0, wide=1.7, r=.035, limbs=9, kids=(3,), orders=2, cards=3, card=.75, pitch=(.6, 1.1), env=dome, solid=.08),
 'oak.young': dict(leaves='oak', bark='oak', h=3.4, clear=.7, wide=2.2, r=.045, limbs=11, kids=(3,), orders=2, cards=3, card=.72, pitch=(.35, 1.1), env=dome, solid=.08),
 'hazel': dict(leaves='hazel', bark='smooth', h=4.6, clear=.7, wide=2.6, r=.045, limbs=17, kids=(3,), orders=2, cards=3, card=.85, pitch=(.5, 1.1), stems=6, spread=.45, env=dome, solid=.5),
 'elder': dict(leaves='elder', bark='thorn', h=3.6, clear=.5, wide=2.8, r=.06, limbs=16, kids=(4,), orders=2, cards=3, card=.85, pitch=(.35, 1.1), stems=4, spread=.45, env=dome, solid=.5),
 'haw.bush': dict(leaves='haw', bark='thorn', h=2.7, clear=.25, wide=2.8, r=.05, limbs=18, kids=(4,), orders=2, cards=3, card=.60, pitch=(.10, 1.0), stems=4, spread=.4, env=dome, solid=.7),
 'sloe': dict(leaves='sloe', bark='thorn', h=2.2, clear=.15, wide=2.4, r=.035, limbs=24, kids=(4,), orders=2, cards=3, card=.58, pitch=(.10, 1.0), stems=7, spread=.75, env=dome, solid=1.0),
 'briar': dict(leaves='briar', bark='thorn', h=1.7, clear=.1, wide=2.6, r=.018, limbs=18, kids=(3,), orders=2, cards=3, card=.55, pitch=(.35, 1.0), hang=.30, stems=8, spread=.6, env=cosy(1.1), solid=0),
 'gorse': dict(leaves='gorse', bark='thorn', h=1.6, clear=.1, wide=1.9, r=.03, limbs=22, kids=(4,), orders=2, cards=3, card=.48, pitch=(.05, 1.0), stems=6, spread=.55, env=cosy(1.2), turns=0, flutter=.25, solid=.8),
 # In the streets and parks: planted, pruned up to let people under. The sizes of the trees they stand in for (grow.py).
 'lime.a': dict(under=2.5, leaves='lime', bark='smooth', h=8.2, clear=2.4, wide=5.2, r=.15, limbs=19, kids=(5, 3), cards=4, pitch=(.30, 1.1), env=dome, solid=.2), 'lime.b': dict(under=2.4, leaves='lime', bark='smooth', h=7.2, clear=2.2, wide=4.8, r=.13, limbs=17, kids=(5, 3), cards=4, pitch=(.30, 1.1), env=dome, lean=.05, solid=.2),
 'syc.town': dict(under=2.5, leaves='sycamore', bark='syc', h=8.8, clear=2.4, wide=6.6, r=.18, limbs=18, kids=(5, 3), cards=4, pitch=(.25, 1.05), env=dome, solid=.24), 'ash.town': dict(under=2.5, leaves='ash', bark='ash', h=9.2, clear=2.7, wide=6.2, r=.17, limbs=16, kids=(5, 3), cards=4, pitch=(.50, 1.15), env=dome, solid=.22),
 'oak.town': dict(under=2.5, leaves='oak', bark='oak', h=10, clear=2.4, wide=9.4, r=.28, limbs=16, kids=(5, 3), cards=5, pitch=(.10, 1.05), lead=.80, env=cosy(1.35), crook=.07, bend=.14, solid=.36), 'oak.town2': dict(under=2.4, leaves='oak', bark='oak', h=9.2, clear=2.2, wide=8.6, r=.25, limbs=15, kids=(5, 3), cards=5, pitch=(.12, 1.05), lead=.78, env=cosy(1.3), crook=.10, bend=.16, lean=.06, solid=.34),
 'birch.town': dict(under=2.0, leaves='birch', bark='birch', h=7.6, clear=2.0, wide=3.8, r=.09, limbs=20, kids=(4, 3), cards=3, pitch=(.55, 1.15), hang=.32, lead=.96, env=tall, solid=.14), 'birch.town2': dict(under=1.9, leaves='birch', bark='birch', h=6.8, clear=1.7, wide=3.6, r=.08, limbs=18, kids=(4, 3), cards=3, pitch=(.5, 1.1), hang=.36, lead=.95, env=tall, lean=.08, solid=.12),
 'rowan.town': dict(under=1.9, leaves='rowan', bark='smooth', h=5.8, clear=1.8, wide=3.6, r=.08, limbs=15, kids=(4, 3), cards=3, pitch=(.5, 1.15), env=dome, solid=.13), 'haw.town': dict(under=1.7, leaves='haw', bark='thorn', h=5.0, clear=1.3, wide=4.4, r=.11, limbs=15, kids=(5, 3), cards=3, pitch=(.15, 1.0), lead=.78, env=cosy(1.25), crook=.10, bend=.18, solid=.18),
 'plum': dict(under=1.8, leaves='plum', bark='thorn', h=5.2, clear=1.6, wide=4.2, r=.10, limbs=17, kids=(5, 3), cards=3, pitch=(.4, 1.05), env=dome, turns=0, solid=.15), 'pine.town': dict(under=2.3, leaves='pine', bark='pine', h=8.4, clear=2.6, wide=4.6, r=.15, limbs=17, kids=(4, 3), cards=4, pitch=(.10, .9), lead=.96, env=cosy(1.35, .6, .2), bend=.13, turns=0, solid=.2),
 # Field hedges, two and a half metres at a time.
 'hedge.a': dict(leaves='haw', bark='thorn', turns=.35, long=2.5, h=1.9, wide=1.7, uneven=.13, leafy=26, card=.60, stray=3), 'hedge.b': dict(leaves='haw', bark='thorn', long=2.5, h=2.2, wide=1.9, uneven=.18, leafy=26, card=.62, stray=4),
 'hedge.sloe': dict(leaves='sloe', bark='thorn', turns=.35, long=2.5, h=1.8, wide=1.9, uneven=.16, leafy=27, card=.58, stray=4), 'hedge.hazel': dict(leaves='hazel', bark='thorn', long=2.5, h=2.4, wide=1.9, uneven=.16, leafy=19, card=.78, stray=3),
 'hedge.high': dict(leaves='haw', bark='thorn', turns=.35, long=2.5, h=3.3, wide=2.5, uneven=.16, leafy=21, card=.72, stray=5), 'hedge.cut': dict(leaves='haw', bark='thorn', long=2.5, h=1.35, wide=1.15, uneven=.035, leafy=34, card=.42, flat=1),
}
def pictures():
    """Bark: colour, and which way its ridges and cracks face (facing.bark.<name>.jpg: right is red, up is green). Leaves are sprays.py's."""
    DARK = {'oak': (.66, 1.25), 'ash': (.66, 1.1), 'smooth': (.74, .45), 'syc': (.70, 1.0), 'birch': (.88, .55), 'thorn': (.70, 1.2), 'pine': (.86, 1.2)}
    for k, sp in B_.items():
        f = f'{DEST}bark.{k}.jpg'; bark(sp, f); c = cv2.imread(f).astype(np.float32)
        if k == 'smooth': g_ = c.mean(2, keepdims=True); c = (g_ + (c - g_) * .25); c = c * .35 + cv2.GaussianBlur(c, (0, 0), 14) * .65   # a beech's bark is near enough bare
        d, deep = DARK[k]; g = cv2.cvtColor(c, cv2.COLOR_BGR2GRAY); wide = cv2.GaussianBlur(g, (0, 0), 30, borderType=cv2.BORDER_WRAP if False else cv2.BORDER_REFLECT); h = cv2.GaussianBlur(g, (0, 0), 1.2) / np.maximum(wide, 1)
        c = c * d * np.array((.86, .97, 1.05), np.float32) if k != 'birch' else c * d * np.array((.95, .99, 1.0), np.float32); c *= np.clip(.55 + .45 * h, .4, 1.25)[..., None]; cv2.imwrite(f, np.clip(c, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 92])
        x = cv2.Sobel(h, cv2.CV_32F, 1, 0, ksize=3) * deep * 1.6; y = cv2.Sobel(h, cv2.CV_32F, 0, 1, ksize=3) * deep * 1.6; n = np.dstack([np.ones_like(x), y, -x]); n /= np.linalg.norm(n, axis=2, keepdims=True); cv2.imwrite(f'{DEST}facing.bark.{k}.jpg', np.clip(n * 127.5 + 127.5, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 92]); print(k, c.mean((0, 1)).round())
if __name__ == '__main__':
    if 'pictures' in ONLY: pictures()
    if 'pictures' in ONLY and len(ONLY) == 1: sys.exit()
    for i, (name, sp) in enumerate(KINDS.items()):
        if ONLY and name not in ONLY: continue
        P = hedge(sp, 100 + i) if 'long' in sp else tree(sp, 100 + i); M = meshes(P, sp, 100 + i); b = write(name, sp, M); print(name, 'x'.join(f'{v:.1f}' for v in (M[0][0].max(0) - M[0][0].min(0))), [len(m[4]) + len(m[5]) for m in M], len(b) // 1024, 'KB', flush=True)
