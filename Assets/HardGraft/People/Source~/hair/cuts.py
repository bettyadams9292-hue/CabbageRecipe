# Grows a haircut out of the scalp as cards on hg_strands.png and writes it out for Unity (points kept UMA's way: z up, facing -y).
#   blender -b --factory-startup -P cuts.py -- <shape folder> <out folder> <name,...> [pictures]
# <name>.hair: counts, then points, normals, tangents, uv, colours (root to tip, lock, depth, how loose), triangles.
# Also scalp_<name>.png: how thick the hair is at the skin, laid out on the two head tiles, for painting underneath it.
import bpy, sys, os, math, struct, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
A = sys.argv[sys.argv.index('--')+1:]; shape, out, names = A[0], A[1], A[2].split(','); PIC = len(A) > 3
def read(n):
    v, t, f = [], [], []
    for l in open(os.path.join(shape, n+'.obj')):
        a = l.split()
        if not a: continue
        if a[0] == 'v': v.append([float(x) for x in a[1:4]])
        elif a[0] == 'vt': t.append([float(x) for x in a[1:3]])
        elif a[0] == 'f': f.append([int(x)-1 for x in a[1:4]])
    return np.array(v), np.array(t), np.array(f)
face, back = read('UMA30_Body_UDIM1001_slot'), read('UMA30_Body_UDIM1003_slot')
V = np.concatenate([face[0], back[0]]); F = np.concatenate([face[2], back[2]+len(face[0])]); HEAD = BVHTree.FromPolygons(V.tolist(), F.tolist())
MID = Vector((0, .025, 1.885))
def out_of(d):
    """The skull straight out from the middle of the head that way: where, and which way it faces."""
    d = Vector(d).normalized(); p, n, i, _ = HEAD.ray_cast(MID, d)
    if p is None: return None
    if n.dot(d) < 0: n = -n
    return p, n
def over(p):
    q, n, i, d = HEAD.find_nearest(p); n = n if n.dot(q-MID) > 0 else -n
    return (p-q).dot(n), q, n
def smooth(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
# The hairline: height by bearing, 0 at the front, 90 over the ear, 180 at the back.
LINES = {'man': [(0, 1.934), (18, 1.936), (34, 1.941), (47, 1.930), (56, 1.908), (64, 1.884), (69, 1.866), (73, 1.842), (86, 1.840), (91, 1.868), (100, 1.877), (110, 1.872), (118, 1.855), (128, 1.818), (140, 1.796), (160, 1.787), (180, 1.786)],
         'woman': [(0, 1.930), (9, 1.930), (18, 1.925), (27, 1.917), (36, 1.907), (45, 1.896), (54, 1.885), (63, 1.875), (72, 1.867), (84, 1.868), (91, 1.880), (100, 1.886), (110, 1.880), (118, 1.855), (128, 1.820), (140, 1.800), (160, 1.790), (180, 1.788)]}
def line(k, b): a = np.array(LINES[k]); return np.interp(abs(b), a[:, 0], a[:, 1])
def bearing(p): return math.degrees(math.atan2(p[0], -(p[1]-MID.y)))
def roots(k, n, rng, keep=lambda p, b, up: 1.0, gap=.004):
    """Points spread evenly over the scalp, inside the hairline."""
    got, tries = [], 0
    cells = {}
    while len(got) < n and tries < n*60:
        tries += 1; z = rng.uniform(-.75, 1); a = rng.uniform(-math.pi, math.pi); r = math.sqrt(1-z*z); h = out_of((r*math.sin(a), -r*math.cos(a), z))
        if h is None: continue
        p, nn = h; b = bearing(p); up = p.z-line(k, b)
        if up < 0 or rng.random() > keep(p, b, up): continue
        c = (int(p.x/gap), int(p.y/gap), int(p.z/gap))
        if any((cells[q]-p).length < gap for q in [(c[0]+i, c[1]+j, c[2]+l) for i in (-1, 0, 1) for j in (-1, 0, 1) for l in (-1, 0, 1)] if q in cells): continue
        cells[c] = p; got.append((p, nn, b, up))
    return got
LONG = [(256*i/2048, 0, 256/2048, 1) for i in range(6)]; TUFT = [((1536+256*(i % 2))/2048, .25*(i//2), .125, .25) for i in range(8)]
def behind(pts, k, by):
    """Combed out along the hairline, not down over it: whatever hangs over the forehead is moved back up the scalp."""
    for i, q in enumerate(pts):
        b = abs(bearing(q)); short = (by-(q.z-line(k, b)))*(1-smooth(38, 56, b))
        if short > 0: high = max(.0012, min(.006, over(q)[0])); _, on, n = over(q+Vector((0, short*2.2, short*.9))); pts[i] = on+n*(high if i else -.0015)   # the root itself stays in the skin: no square end on show
    return pts
def few(r, n, rng): return (r[0]+r[2]*rng.integers(n)/n, r[1], r[2]/n, r[3])                 # a slice of a lock: single hairs, not a brushful
class Cut:
    ear = False; edge = None
    def __init__(s): s.p, s.n, s.t, s.uv, s.c, s.f = [], [], [], [], [], []
    def card(s, pts, wide, rect, lock, depth, loose, rng, twist=0., cup=0., flip=None, round_=.55):
        """A ribbon down those points. It lies flat to the head, and its light comes as much from the roundness of the head as from its own face."""
        k = len(pts); start = len(s.p); flip = rng.random() < .5 if flip is None else flip; u0, v0, du, dv = rect; L = [0]
        for a, b in zip(pts[:-1], pts[1:]): L.append(L[-1]+(b-a).length)
        cols = 3 if cup else 2
        for i, p in enumerate(pts):
            along = (pts[min(i+1, k-1)]-pts[max(i-1, 0)]).normalized(); _, q, nn = over(p); fl = (p-Vector((0, .03, min(p.z, 1.88)))).normalized(); nn = (nn*max(0, 1-(p-q).length/.06)+fl*min(1, (p-q).length/.06)).normalized()
            if s.ear: en, ek = ear_way(p); nn = (nn*(1-ek)+en*ek).normalized()
            side = along.cross(nn); side = side.normalized() if side.length > 1e-4 else Vector((1, 0, 0)); face_ = side.cross(along).normalized(); tw = twist*(i/(k-1)); side = (side*math.cos(tw)+face_*math.sin(tw)).normalized(); own = side.cross(along).normalized()
            if own.dot(nn) < 0: own = -own
            g = L[i]/L[-1]; w = wide(g) if callable(wide) else wide
            for c in range(cols):
                x = c/(cols-1)-.5; q2 = s.back(p+side*w*x-own*cup*(4*x*x)*w, lock) if s.edge and g < .35 else p+side*w*x-own*cup*(4*x*x)*w; s.p.append(q2); nr = (own*(1-round_)+nn*round_+side*x*.9).normalized(); s.n.append(nr); s.t.append(along); s.uv.append((u0+du*((x+.5) if not flip else (.5-x))*.98+du*.01, v0+dv*(.004+.992*g))); s.c.append((g, lock, depth, loose))
        for i in range(k-1):
            for c in range(cols-1): a = start+i*cols+c; s.f += [(a, a+1, a+cols), (a+1, a+cols+1, a+cols)]
    def back(s, q, lock):
        """The sides of a lock as well as its middle stay behind the hairline: a side hanging over it was a square step."""
        b = abs(bearing(q)); short = (.0004+.0022*((lock*7.3) % 1)-(q.z-line(s.edge, b)))*(1-smooth(34, 50, b))
        if short <= 0 or over(q)[0] > .012: return q
        high = max(.0006, min(.005, over(q)[0])); _, on, n = over(q+Vector((0, short*2.2, short*.9))); return on+n*high
    def write(s, path):
        with open(path, 'wb') as f:
            f.write(struct.pack('<ii', len(s.p), len(s.f)*3))
            for a, k in ((s.p, 3), (s.n, 3), (s.t, 3), (s.uv, 2)): f.write(np.array([list(x) for x in a], '<f4').tobytes())
            f.write(np.clip(np.array(s.c)*255, 0, 255).astype('u1').tobytes()); f.write(np.array(s.f, '<i4').tobytes())
def comb(p, n, length, rows, way, lift, lay, fall, rng, wob=0., floor=.0015, body=None):
    """From a root outwards: starts standing by `lift`, lies down along `way` at the rate `lay`, drops by `fall`, and never goes into the head."""
    pts = [p-n*.0015]; d = (n*lift+Vector(way(p, n))*(1-lift)).normalized(); step = length/(rows-1); phase = rng.uniform(0, 6.28)
    sub = 3
    even = step
    for i in range(1, rows):
        q = pts[-1].copy(); step = even*(.45+1.1*(i-1)/(rows-2)) if rows > 9 else even         # closer together where it bends over the crown
        for j in range(sub):
            g = (i-1+j/sub)/(rows-1); _, at, nn = over(q); w = Vector(way(q, nn)); w = w-nn*w.dot(nn)*(.8 if (q-at).length < .05 else 0); d = (d*(1-lay)+w.normalized()*lay+Vector((0, 0, -1))*fall*(.3+g)).normalized()
            if wob: d = (d+nn.cross(d)*math.sin(phase+g*7)*wob).normalized()
            q = q+d*step/sub; h, at, nn = over(q); m = floor*min(1, (i-1+(j+1)/sub)*min(1.2, .006/floor))   # a top layer climbs on to the ones under it, it doesn't start with a step
            if h < m and (q-at).length < .05: q = at+nn*m; d = (d-nn*min(0, d.dot(nn))).normalized()
            if body: q = body(q)
        pts.append(q)
    return pts
def groups(rs, n, rng):
    """Which lock each root belongs to: the nearest of n of them."""
    c = [rs[i][0] for i in rng.choice(len(rs), min(n, len(rs)), False)]; return [min(range(len(c)), key=lambda i: (c[i]-r[0]).length) for r in rs]

FINE = [((1536+128*(i % 4))/2048, .25*(i//4), .0625, .25) for i in range(6)]
def man(rng):
    """Short back and sides with a couple of inches on top worn forward: one head of hair, its length and the way it lies changing bit by bit."""
    o = Cut(); K = 'man'; crown = Vector((.012, .080, 1.975))
    def ridge(p, b): return p.z-(1.938+.010*smooth(30, 80, abs(b))-.006*smooth(120, 180, abs(b)))
    def wave(p): return .30*math.sin(p.x*118+p.y*64+1.)+.22*math.sin(p.y*171-p.x*97+p.z*60)+.12*math.sin(p.x*260+p.y*210)       # neighbours lean together
    def flow(q, nn):
        v = Vector((q.x-crown.x, q.y-crown.y, 0)); r = v.length; away = v/r if r > 1e-4 else Vector((0, -1, 0)); round_ = Vector((-away.y, away.x, 0))
        k = float(smooth(.008, .055, r)); ahead = Vector((.42, -1, -.10)).normalized(); top = ahead*(k if away.y < .2 else k*.35)+(away*.75+round_*.5)*(1-k if away.y < .2 else 1-k*.35)
        side = Vector((0, .40 if q.y > -.035 else .12, -1)); t = float(smooth(-.022, .012, ridge(q, bearing(q)))); w = top*t+side*(1-t); return (w-nn*w.dot(nn)).normalized()
    def long_(p, b, up):
        t = float(smooth(-.020, .030, ridge(p, b))); return (.0035+.0105*float(smooth(0, .080, up)))*(1-t)+(.034+.006*float(smooth(.03, -.06, p.y)))*t, t
    heads = [r[0] for r in roots(K, 130, rng, lambda p, b, up: float(smooth(-.03, .0, ridge(p, b))), .008)]; own = rng.normal(0, 1, (len(heads), 4))    # the locks it falls into on top
    def grow(rs, rects, wide, much, lift, depth, loose, stray=.10):
        for p, n, b, up in rs:
            j = min(range(len(heads)), key=lambda i: (heads[i]-p).length_squared); mine = own[j]; root = heads[j]
            L, t = long_(p, b, up); L *= much*rng.uniform(.80, 1.18); a = wave(p)*(.35+.3*t)+mine[0]*.30*t+rng.normal(0, stray); u = float(np.clip(.5+.42*mine[1], 0, 1.2)); L *= 1+.14*float(np.clip(mine[2], -1.5, 1.5))*t; to = root+flow(root, over(root)[2])*L*1.05
            def way(q, nn, a=a, to=to, t=t): f = flow(q, nn); g = to-q; g = g-nn*g.dot(nn); return (f+nn.cross(f)*a+(g.normalized()*.75*t if g.length > .003 else Vector())).normalized()     # drawn in towards the end of the lock
            edge = 1-float(smooth(.0, .012, up))*(1 if abs(b) < 62 else 0) if abs(b) < 62 else 0; L *= 1-.35*edge
            pts = comb(p, n, L, 4 if t > .3 else 3 if L > .0095 else 2, way, min(.9, lift*(.55+.45*t)*(.65+.7*u*t)+.12*edge), .36-.14*t, .05*t, rng, .05*t, .0010+.0040*depth*t)
            o.card(pts, lambda g, w=wide*(.62+.38*t)*rng.uniform(.8, 1.2): w*(1-.45*g), rects[rng.integers(len(rects))], (p.x*31.7+p.y*17.3+.15*rng.random()) % 1, depth, 1., rng, rng.normal(0, .18), round_=.86)
    top = lambda p, b, up: float(smooth(-.026, .004, ridge(p, b))); low = lambda p, b, up: float(smooth(.004, -.020, ridge(p, b))*(.25+.75*smooth(.002, .034, up)))
    grow(roots(K, 620, rng, top, .0034), FINE[0:2], .0062, .62, .40, .20, .1)
    grow(roots(K, 820, rng, top, .0030), FINE[0:4], .0050, .92, .62, .60, .4)
    grow(roots(K, 560, rng, top, .0034), FINE[2:6], .0043, 1.08, .78, 1.0, .8, .14)
    grow(roots(K, 1450, rng, low, .0022), FINE[0:4], .0042, 1.0, .20, .35, .1, .16)
    grow(roots(K, 720, rng, low, .0029), FINE[2:6], .0036, 1.15, .28, .75, .2, .2)
    # Along the front a row of short ones, so it doesn't start all at once.
    grow([r for r in roots(K, 420, rng, lambda p, b, up: 1. if abs(b) < 66 and up < .012 else 0., .0019)], FINE[2:6], .0034, .62, .42, .8, .8, .2)
    return o
def t_loose(k): return (0., .2, .6, 1.)[k]

def capsule(q, a, b, r):
    d = b-a; t = max(0, min(1, (q-a).dot(d)/d.dot(d))); c = a+d*t; o = q-c; return q if o.length >= r or o.length < 1e-6 else c+o.normalized()*r
def torso(q):
    """Kept off the neck, shoulders, chest and back, jumper and all: round shapes, so it slides over and finds its own side."""
    if q.z > 1.80: return q
    q = capsule(q, Vector((0, .060, 1.58)), Vector((0, .035, 1.80)), .066)
    for s in (1, -1): q = capsule(q, Vector((0, .052, 1.598)), Vector((s*.20, .056, 1.583)), .083)
    e = Vector((q.x/.215, (q.y-.035)/.150, (q.z-1.43)/.23))
    if e.length < 1 and e.length > 1e-5: e.normalize(); q = Vector((e.x*.215, .035+e.y*.150, 1.43+e.z*.23))
    return q
EAR, EARR = Vector((.060, .036, 1.848)), Vector((.0385, .058, .064))
def ear(q, more=0.):
    """A smooth shape over each ear, so hair lies over it in one sweep and not into its folds."""
    s = 1 if q.x > 0 else -1; o = Vector((q.x-s*EAR.x, q.y-EAR.y, q.z-EAR.z)); r = EARR+Vector((more,)*3); e = Vector((o.x/r.x, o.y/r.y, o.z/r.z)); d = e.length
    if d >= 1 or d < 1e-5 or abs(q.x) < .05: return q
    k = math.sqrt(max(0, 1-e.y*e.y-e.z*e.z)); return Vector((s*(EAR.x+max(abs(e.x), k)*r.x), q.y, q.z))
def ear_way(p):
    """Which way is out there, and how much of it counts."""
    s = 1 if p.x > 0 else -1; o = Vector((p.x-s*EAR.x, p.y-EAR.y, p.z-EAR.z)); e = Vector((o.x/EARR.x, o.y/EARR.y, o.z/EARR.z)); n = Vector((max(.25, abs(o.x)/EARR.x**2*.03)*s, o.y/EARR.y**2*.02, o.z/EARR.z**2*.02)).normalized(); return n, (1-smooth(1.15, 1.7, e.length))*smooth(.045, .060, abs(p.x))
def even(pts, body, times=3):
    """Each lock drawn out smooth, its root left where it is, and put back outside whatever it lies on."""
    for _ in range(times):
        was = [q.copy() for q in pts]
        for i in range(2, len(pts)-1): pts[i] = body(was[i-1]*.25+was[i]*.5+was[i+1]*.25)
    return pts
def woman(rng):
    """Long, parted a little off the middle, past the shoulder, with a loose wave in it: most of it down her back, the front of it forward."""
    o = Cut(); K = 'woman'; part = .014; o.ear = True; o.edge = K
    for layer, (count, wide, rects, lift, depth, lo, hi) in enumerate([(146, .030, LONG[0:2], .06, .1, .36, .43), (146, .023, LONG[1:3], .16, .45, .39, .48), (140, .018, LONG[2:5], .22, .8, .40, .50), (56, .010, LONG[3:6], .26, 1., .34, .50)]):
        def way(p, n, layer=layer, aim=(0, 0, 1)):
            s = 1 if p.x > part else -1; near = smooth(.0, .05, abs(p.x-part)); high = smooth(1.86, 1.95, p.z); w = Vector((s*1.0*high*(1-smooth(.045, .085, abs(p.x))), .55*high+.06, -1.15*(1-high)-.45*near-.9*smooth(.05, .085, abs(p.x))))
            if p.y > .08 and high > 0: w = Vector((p.x*3*high, .5*high, -1))
            if p.z < 1.865:                                                              # below the ears it draws in round the neck
                v = Vector((p.x, p.y-.045, 0)); want = .094+.007*layer+.10*smooth(1.72, 1.58, p.z) if p.z > 1.58 else 9; k = max(-.5, min(.9, (v.length-want)/.03)) if want < 9 else 0
                if v.length > 1e-4: w = w.normalized()-v.normalized()*k*.75
                if p.y < .0 and p.z > 1.76: w.y += .28                                    # and the front of it goes back behind the jaw
                k = smooth(1.79, 1.70, p.z)                                              # then down her back, or forward over the collarbone
                if k > 0: w = w.normalized()*(1-k*.8)+Vector((max(-1, min(1, (aim[0]-p.x)*9)), max(-1, min(1, (aim[1]-p.y)*9))*(.9 if p.z > 1.55 else .2), -1))*k*.8
            return w.normalized()
        rs = roots(K, count, rng, lambda p, b, up: 1. if up > .003 else 0., .007); g = groups(rs, 34, rng); ph = rng.uniform(0, 6.28, 40); am = rng.uniform(.5, 1.2, 40)
        for (p, n, b, up), k in zip(rs, g):
            L = rng.uniform(lo, hi)-max(0, (1.93-p.z))*.95; rows = 16
            s = 1 if p.x > part else -1; fore = abs(b) < 74 and (k*.37) % 1 < .8; aim = (s*(.088+.03*((k*.618) % 1)), -.085, 1) if fore else (max(-.15, min(.15, math.sin(math.radians(min(abs(b), 180)))*s*.19*(.25+.75*((k*.618) % 1))+s*.01)), .175, 1)
            pts = comb(p, n, max(.16, L), rows, lambda q, nn, aim=aim: way(q, nn, aim=aim), (lift+.10*(1-smooth(.03, .07, abs(p.x-part)))*(layer < 2))*(1-.75*smooth(1.945, 1.965, p.z)), .32, .06, rng, 0, .0042+.0042*layer, lambda q, layer=layer: torso(ear(q, .0020*layer)))
            for i, q in enumerate(pts):                                                  # the wave, more of it lower down
                t = i/(rows-1); m = .0085*am[k]*smooth(.3, .85, t); out_ = q-Vector((0, .04, q.z)); out_ = out_.normalized() if out_.length > 1e-4 else Vector((0, 1, 0)); side = Vector((-out_.y, out_.x, 0)); pts[i] = torso(q+side*math.sin(ph[k]+t*11)*m+out_*(math.cos(ph[k]*1.3+t*11)*.5+.5)*m)
            even(pts, lambda q, layer=layer: torso(ear(q, .0020*layer)));
            if layer > 1: even(pts, lambda q: torso(q), 6)                               # the top ones fall past the ear, they don't turn a corner on it
            near = 1-smooth(.010, .026, up) if abs(b) < 84 else 0; snug = .72+.20*(1-smooth(36, 52, abs(b)))
            o.card(pts, lambda t, w=wide*rng.uniform(.85, 1.15), near=near, snug=snug: w*(1-near*snug*(1-smooth(0, .16, t)))*(.7+.5*math.sin(min(1, t*1.25)*math.pi*.5))*(1-.60*smooth(.78, 1, t)), rects[rng.integers(len(rects))], (k*.618+.07*rng.random()) % 1, depth, t_loose(layer), rng, rng.normal(0, .2), .10 if layer in (1, 2) else 0, round_=.5)
    # Flat against the scalp down both sides of the parting, edge to edge, so there's hair and not skin between the locks laid over them.
    for s in (1, -1):
        for i in range(34):
            y = -.066+.158*(i+.5)/34; h = HEAD.ray_cast(Vector((part-s*(.0024+.0003*rng.random()), y, 2.2)), Vector((0, 0, -1)))
            if h[0] is None or h[0].z-line(K, bearing(h[0])) < .0015: continue
            n = h[1] if h[1].z > 0 else -h[1]
            def flat_(q, nn, s=s): off = abs(q.x-part); w = Vector((s*(1-.7*smooth(.045, .080, off)), .30*(1-.7*smooth(.035, .070, off)), -.25-9*max(0, off-.035))); return (w-nn*w.dot(nn)).normalized()
            o.card(comb(h[0], n, rng.uniform(.060, .085), 6, flat_, 0, .6, .02, rng, .01, .0009), lambda t: .0082*(1-.5*smooth(.6, 1, t)), LONG[0], rng.random(), .35, .05, rng, round_=.8)
    for s in (1, -1):
        for i in range(44):
            y = -.062+.150*(i+rng.random()*.6)/44; h = HEAD.ray_cast(Vector((part-s*(.0040+.0012*rng.random()), y, 2.2)), Vector((0, 0, -1)))
            if h[0] is None or h[0].z-line(K, bearing(h[0])) < .002: continue
            n = h[1] if h[1].z > 0 else -h[1]
            def over_(q, nn, s=s): off = abs(q.x-part); w = Vector((s*(1-.8*smooth(.045, .080, off)), (.30+.25*(y > .03))*(1-.7*smooth(.035, .070, off)), -.25-9*max(0, off-.035))); return (w-nn*w.dot(nn)).normalized()
            pts = comb(h[0], n, rng.uniform(.10, .17), 8, over_, .10, .5, .02, rng, .03, .0022+.0015*(i % 3))
            o.card(behind(pts, K, .0004+.0035*rng.random()) if i < 16 else pts, (lambda t: .0125*(.35+.65*smooth(0, .35, t))*(1-.75*smooth(.45, 1, t))) if i > 6 else (lambda t: .006*(.15+.85*smooth(0, .25, t))*(1-.6*smooth(.5, 1, t))), LONG[rng.integers(0, 3)] if i > 6 else few(LONG[rng.integers(3, 5)], 2, rng), rng.random(), .55, .1, rng, round_=.8)
    # Round the crown, where the parting runs out and it starts to fall every way.
    for i in range(38):
        a = math.radians(-82+164*(i+.5*rng.random())/38)                          # to the back and sides only: forward of that it crossed the locks coming down from the parting
        q0 = Vector((part+math.sin(a)*.013*rng.random(), .078+math.cos(a)*.013*rng.random(), 2.2)); h = HEAD.ray_cast(q0, Vector((0, 0, -1)))
        if h[0] is None: continue
        n = h[1] if h[1].z > 0 else -h[1]; go_ = Vector((math.sin(a), math.cos(a), 0))
        def fan(q, nn, go_=go_): w = go_+Vector((0, .15, -.25-9*max(0, 1.955-q.z))); return (w-nn*w.dot(nn)).normalized()
        pts = even(comb(h[0], n, rng.uniform(.13, .19), 9, fan, .12, .5, .02, rng, .02, .0030+.0016*(i % 3)), lambda q: q, 2); o.card(pts, lambda t: .017*(.4+.6*smooth(0, .3, t))*(1-.8*smooth(.5, 1, t)), LONG[rng.integers(0, 3)], rng.random(), .6, .15, rng, round_=.8)
    # Short ones at the forehead and temples, and either side of the parting.
    rs = [r for r in roots(K, 130, rng, lambda p, b, up: 1. if (abs(b) < 58 and up < .010) else 0., .003)]
    fine = roots(K, 760, rng, lambda p, b, up: (1. if abs(p.x-part) < .035 else .6*(1-smooth(46, 62, abs(b)))) if (abs(b) < 62 and up < .010) else 0., .0012)                                  # finer and shorter still across the front, so it isn't one cut edge
    def back_(q, nn): w = Vector((.9*(1 if q.x > part else -1)*(.4+.6*smooth(0, .05, abs(q.x-part))), .8, .15)); return (w-nn*w.dot(nn)).normalized()
    for p, n, b, up in fine: pts = comb(p, n, rng.uniform(.020, .046), 4, back_, .30, .45, .03, rng, .10, .0016+.0026*rng.random()); w_ = rng.uniform(.0036, .0062); o.card(pts, lambda t, w_=w_: w_*(.12+.88*smooth(0, .3, t)), few(LONG[rng.integers(1, 5)], 4, rng), rng.random(), .6, .5, rng)   # solid at the root, or the edge is bare
    for p, n, b, up in rs[:130]: pts = comb(p, n, rng.uniform(.03, .065), 4, way, .22, .3, .05, rng, .05, .0025); w_ = rng.uniform(.005, .008); o.card(pts, lambda t, w_=w_: w_*(.12+.88*smooth(0, .3, t)), few(LONG[rng.integers(2, 5)], 3, rng), rng.random(), .55, .7, rng)
    return o
def brows(line_, thick, count, long_):
    """Both brows: fine hairs along the ridge, standing up at the inner end, lying outwards and a little down towards the tail."""
    def make(rng):
        o = Cut(); L = np.array(line_)                                                   # x, height, half as deep
        for s in (1, -1):
            for i in range(count):
                u = (i+rng.random())/count; u = u if u > .06 else u+.06*rng.random(); x = L[0, 0]+(L[-1, 0]-L[0, 0])*u; z = np.interp(x, L[:, 0], L[:, 1]); hw = np.interp(x, L[:, 0], L[:, 2])*thick; k = np.clip(rng.normal(-.1, .5), -1, 1); z += hw*k
                h = HEAD.ray_cast(Vector((s*x, -.2, z)), Vector((0, 1, 0)))
                if h[0] is None: continue
                p, n = h[0], h[1]; n = n if n.y < 0 else -n; up = (1-smooth(0, .30, u))*1.05+.30-.30*u-k*.30
                def way(q, nn, up=up+rng.normal(0, .14)): w = Vector((s*(.35+.65*smooth(0, .25, u)), .0, up)); return (w-nn*w.dot(nn)).normalized()
                pts = comb(p, n, long_*rng.uniform(.75, 1.2)*(1-.25*u), 3, way, .20, .5, .0, rng, 0, .0006); o.card(pts, rng.uniform(.0030, .0046), few(TUFT[rng.integers(3, 8)], 7, rng), rng.random(), .75, .4, rng, round_=.8)
        return o
    return make
MAN = [(.0125, 1.8745, .0052), (.020, 1.8765, .0056), (.032, 1.8795, .0050), (.044, 1.8815, .0038), (.054, 1.8790, .0026), (.063, 1.8735, .0012)]
WOMAN = [(.0135, 1.8760, .0036), (.020, 1.8780, .0040), (.032, 1.8815, .0036), (.045, 1.8845, .0026), (.055, 1.8815, .0017), (.063, 1.8760, .0008)]
CUTS = {'hg_brows': (brows(MAN, .9, 250, .0100), None, 3), 'hg_brows_fine': (brows(WOMAN, .85, 185, .0080), None, 4), 'hg_hair_fade': (man, 'man', 11), 'hg_hair_long': (woman, 'woman', 5)}

def scalp(name, K, close):
    """How thick it grows, on each head tile: soft at the hairline, and for a clipped head fading out down the sides."""
    R = 1024
    for tag, (v, t, f) in (('face', face), ('back', back)):
        g = np.zeros((R, R), np.float32)
        b = np.degrees(np.arctan2(v[:, 0], -(v[:, 1]-MID.y))); h = np.array([line(K, x) for x in b]); up = v[:, 2]-h; ear = np.array([(lambda h, p: h is not None and (p-MID).length > (h[0]-MID).length+.004)(out_of(Vector(x)-MID), Vector(x)) for x in v])
        for tri in f:
            q = t[tri]*(R-1); x0, y0 = np.floor(q.min(0)).astype(int)-1; x1, y1 = np.ceil(q.max(0)).astype(int)+1; x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, R-1), min(y1, R-1); ar = (q[1, 0]-q[0, 0])*(q[2, 1]-q[0, 1])-(q[1, 1]-q[0, 1])*(q[2, 0]-q[0, 0])
            if abs(ar) < 1e-6 or ear[tri].all(): continue
            y, x = np.mgrid[y0:y1+1, x0:x1+1]; w1 = ((x-q[0, 0])*(q[2, 1]-q[0, 1])-(y-q[0, 1])*(q[2, 0]-q[0, 0]))/ar; w2 = ((q[1, 0]-q[0, 0])*(y-q[0, 1])-(q[1, 1]-q[0, 1])*(x-q[0, 0]))/ar; w0 = 1-w1-w2; m = (w0 >= -.06) & (w1 >= -.06) & (w2 >= -.06)
            if not m.any(): continue
            U = w0*up[tri[0]]+w1*up[tri[1]]+w2*up[tri[2]]; B = np.abs(w0*b[tri[0]]+w1*b[tri[1]]+w2*b[tri[2]]) if np.ptp(b[tri]) < 180 else np.full(x.shape, 180.)
            J = .0011*np.sin(B*.31+.7)+.0008*np.sin(B*.83+2.1)                 # nobody's hairline is a ruled line
            d = smooth(-.002, .010, U) if close else smooth(-.0025, .0085, U+J)
            if not close: X = w0*v[tri[0], 0]+w1*v[tri[1], 0]+w2*v[tri[2], 0]; Y = w0*v[tri[0], 1]+w1*v[tri[1], 1]+w2*v[tri[2], 1]; d = d*(1-.62*(1-smooth(.0005, .0026, np.abs(X-.014)))*(1-smooth(.06, .09, Y)))
            if close: d = smooth(-.003, .010, U+J)*(1-smooth(44, 62, B))+smooth(44, 62, B)*(.42*smooth(-.006, .020, U+J*2)+.58*smooth(.004, .052, U))
            g[y0:y1+1, x0:x1+1][m] = d[m]
        if not close: rg = np.random.default_rng(3); n = rg.random((R, R)).astype(np.float32); n = (n+np.roll(n, 1, 0)+np.roll(n, 2, 0))/3; n = (n-n.min())/np.ptp(n); k = 1-(1-g)**2.4; g = np.clip(k+(g > .004)*(n-.42)*2.6*np.sqrt(k*(1.02-k)), 0, 1)
        if close:                                                                    # clipped hair seen end on: dots, closer and darker the longer it is, over a soft shade
            rg = np.random.default_rng(3); n = rg.random((R, R)).astype(np.float32); n = (n+np.roll(n, 1, 0)*.35)/1.35; n = (n-n.mean())/n.std(); dot = np.clip(.5+(n-(1.5-2.4*g))*.9, 0, 1); g = np.where(g > .003, np.clip(g*(.52+.45*g)+1.1*dot*g*(1-g), 0, .97), 0)
        im = np.ones((R, R, 4), np.float32); im[..., :3] = g[..., None]; i = bpy.data.images.new('g', R, R); i.colorspace_settings.name = 'Non-Color'; i.pixels.foreach_set(im.ravel()); i.file_format = 'PNG'; i.filepath_raw = os.path.join(out, f'scalp_{name}_{tag}.png'); i.save()
        im[..., :3] = 1; im[..., 3] = g*.94; i = bpy.data.images.new('a', R, R, alpha=True); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(im.ravel()); i.file_format = 'PNG'; i.filepath_raw = os.path.join(out, f'scalp_{name}_{tag}_rgba.png'); i.save()

def picture(name, o, colour):
    worn = name if 'brows' not in name else 'hg_hair_long' if 'fine' in name else 'hg_hair_fade'
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene
    def mesh(n, v, f): m = bpy.data.meshes.new(n); m.from_pydata([tuple(x) for x in v], [], [tuple(int(k) for k in x) for x in f]); m.update(); b = bpy.data.objects.new(n, m); bpy.context.collection.objects.link(b); return b, m
    skin = bpy.data.materials.new('skin'); skin.use_nodes = True; bs = skin.node_tree.nodes['Principled BSDF']; bs.inputs['Roughness'].default_value = .55
    for tag, (v, t, f) in (('face', face), ('back', back)):
        b, m = mesh(tag, v, f); uv = m.uv_layers.new(); uv.data.foreach_set('uv', t[f.ravel()].ravel().astype(np.float32)); m.shade_smooth(); k = skin.copy(); nt = k.node_tree; im = nt.nodes.new('ShaderNodeTexImage'); im.image = bpy.data.images.load(os.path.join(out, f'scalp_{worn}_{tag}.png')); im.image.colorspace_settings.name = 'Non-Color'
        mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = .96; nt.links.new(im.outputs['Color'], mul.inputs[0]); nt.links.new(mul.outputs[0], mx.inputs[0]); mx.inputs[6].default_value = (.62, .36, .25, 1); mx.inputs[7].default_value = (*[c*.8 for c in colour], 1); nt.links.new(mx.outputs[2], nt.nodes['Principled BSDF'].inputs['Base Color']); m.materials.append(k)
    b, m = mesh('hair', o.p, o.f); uv = m.uv_layers.new(); idx = np.array(o.f).ravel(); uv.data.foreach_set('uv', np.array(o.uv, np.float32)[idx].ravel()); m.shade_smooth(); m.normals_split_custom_set_from_vertices([tuple(x) for x in o.n])
    h = bpy.data.materials.new('hair'); h.use_nodes = True; nt = h.node_tree; bs = nt.nodes['Principled BSDF']; im = nt.nodes.new('ShaderNodeTexImage'); im.image = bpy.data.images.load(os.path.join(HERE, 'hg_strands.png')); im.image.colorspace_settings.name = 'Non-Color'; im.image.alpha_mode = 'CHANNEL_PACKED'; sp = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(im.outputs['Color'], sp.inputs[0])
    ma = nt.nodes.new('ShaderNodeMapRange'); ma.inputs[3].default_value = .45; ma.inputs[4].default_value = 1.6; nt.links.new(sp.outputs[0], ma.inputs[0]); mu = nt.nodes.new('ShaderNodeMix'); mu.data_type = 'RGBA'; mu.blend_type = 'MULTIPLY'; mu.inputs[0].default_value = 1; mu.inputs[6].default_value = (*colour, 1); nt.links.new(ma.outputs[0], mu.inputs[7]); nt.links.new(mu.outputs[2], bs.inputs['Base Color']); nt.links.new(im.outputs['Alpha'], bs.inputs['Alpha']); bs.inputs['Roughness'].default_value = .42; bs.inputs['Anisotropic'].default_value = .7; m.materials.append(h)
    s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = 24; s.cycles.transparent_max_bounces = 24; s.cycles.max_bounces = 4; s.cycles.use_denoising = False; s.render.resolution_x = 460; s.render.resolution_y = 560 if 'long' not in name else 680; s.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .38, .42, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
    l = bpy.data.lights.new('l', 'SUN'); l.energy = 3.2; l.angle = .05; lo = bpy.data.objects.new('l', l); lo.rotation_euler = (math.radians(52), 0, math.radians(-38)); bpy.context.collection.objects.link(lo)
    cam = bpy.data.cameras.new('c'); cam.angle = math.radians(24); co = bpy.data.objects.new('c', cam); bpy.context.collection.objects.link(co); s.camera = co; look = Vector((0, .02, 1.87 if 'long' not in name else 1.80))
    if 'brows' in name: cam.angle = math.radians(12); look = Vector((0, -.05, 1.865)); s.render.resolution_y = 300
    for tag, a in (('front', 10), ('three', 42), ('side', 90), ('nape', 150)):
        r = math.radians(a); d = 1.0 if 'long' not in name else 1.3; co.location = look+Vector((-math.sin(r)*d, -math.cos(r)*d, .08)); co.rotation_euler = (look-co.location).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = os.path.join(out, f'{name}-{tag}.png'); bpy.ops.render.render(write_still=True)
HERE = os.path.dirname(os.path.abspath(__file__))
for n in names:
    fn, K, seed = CUTS[n]; o = fn(np.random.default_rng(seed)); o.write(os.path.join(out, n+'.hair')); K and scalp(n, K, 'fade' in n); print('made', n, len(o.p), 'points', len(o.f), 'triangles', flush=True)
    if PIC: picture(n, o, (.060, .032, .018) if 'fade' in n else (.16, .075, .035))
