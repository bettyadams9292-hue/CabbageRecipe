"""Grows Hard Graft's street trees: British species, from the CC0 photographs of bark and leaves in HARD_GRAFT_ASSET_LIBRARY
(ambientCG LeafSet012, 028, 029, Bark001, 006, 014; Poly Haven bark_willow_02). python3 grow.py <asset library> <output folder> [names]
Each tree: a trunk and two orders of branches, then sprigs of leaves on flat cards lit as one rounded crown. About 4,500 triangles."""
import sys, os, math, random
import numpy as np, cv2, bpy
from mathutils import Vector, Quaternion
LIB, OUT = sys.argv[1], sys.argv[2]; os.makedirs(OUT, exist_ok=True)
GC = LIB + '/01_VEGETATION/Ground_Cover/'; WD = LIB + '/09_MATERIALS_AND_TEXTURES/Wood/'

# ---------------------------------------------------------------- leaves
def photo(n, keep=None):
    c = cv2.imread(f'{GC}LeafSet{n}/LeafSet{n}_2K-JPG_Color.jpg'); o = cv2.imread(f'{GC}LeafSet{n}/LeafSet{n}_2K-JPG_Opacity.jpg', 0)
    if n == '028': c = cv2.resize(c, (2048, 2048)); o = cv2.resize(o, (2048, 2048))   # squeezed 2:1 as supplied
    k, l, st, _ = cv2.connectedComponentsWithStats((o > 127).astype(np.uint8)); r = []
    for i in range(1, k):
        x, y, w, h, a = st[i]
        if a < 4000: continue
        r.append(np.dstack([c[y:y+h, x:x+w], np.where(l[y:y+h, x:x+w] == i, o[y:y+h, x:x+w], 0)]))
    return r
IVY = None
def surface(rng, h, w):
    """A patch of a real leaf's surface, as light and dark only."""
    global IVY
    if IVY is None: IVY = cv2.imread(f'{GC}LeafSet029/LeafSet029_2K-JPG_Color.jpg', 0)[820:1180, 3000//2-120:1750].astype(np.float32); IVY /= cv2.GaussianBlur(IVY, (0, 0), 40)
    y, x = rng.integers(0, IVY.shape[0] - 100), rng.integers(0, IVY.shape[1] - 100); return cv2.resize(IVY[y:y+100, x:x+100], (w, h))
def shape(kind, rng):
    """One leaf pointing right, stalk at the left: 4 channels."""
    W, H = 220, 160; yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); t = (xx - 20) / (W - 30); v = (yy - H / 2) / (H / 2); s = np.clip(t, 0, 1)
    if kind == 'lime': w = 0.80 * np.abs(np.sin(np.pi * np.clip(s, 0, 1) ** 0.62)) ** 0.75 * (1 - 0.25 * s); teeth = 0.035
    elif kind == 'birch': w = 0.72 * np.where(s < 0.3, (s / 0.3) ** 0.6, ((1 - s) / 0.7) ** 0.95); teeth = 0.07
    elif kind == 'leaflet': w = 0.40 * np.abs(np.sin(np.pi * s ** 0.8)) ** 0.9; teeth = 0.03
    elif kind == 'plum': w = 0.55 * np.abs(np.sin(np.pi * s ** 0.8)) ** 0.8; teeth = 0.02
    elif kind == 'haw': w = 0.78 * np.abs(np.sin(np.pi * s ** 0.75)) ** 0.7 * (0.72 + 0.28 * np.cos(s * 15)); teeth = 0.02
    w = w * (1 + teeth * np.sign(np.sin(s * 70)) * (s > .05)); a = ((np.abs(v) < w) & (t > 0) & (t < 1)).astype(np.float32); a = np.maximum(a, ((np.abs(yy - H / 2) < 2.2) & (xx > 0) & (t < 0.1)))
    vein = np.exp(-((v / 0.03) ** 2)) + 0.45 * np.exp(-(((np.abs(v) * 0.8 - (t * 8 % 1) * 0.0 - ((t * 7 - np.abs(v) * 2.2) % 1) * 0) * 0 + ((t * 7 - np.abs(v) * 2.2) % 1 - 0.5) / 0.09) ** 2)) * (np.abs(v) < w)
    g = 0.92 * surface(rng, H, W) + 0.16 * vein + 0.10 * (v > 0); return np.dstack([g, g, g, cv2.GaussianBlur(a, (3, 3), 0)])
def tinted(leaf, bgr, rng, spread=0.10):
    q = leaf.astype(np.float32).copy()
    if q[..., :3].max() > 8: m = q[..., 3] > 200; g = cv2.cvtColor(q[..., :3], cv2.COLOR_BGR2GRAY); g = g / max(1, g[m].mean()); q[..., :3] = (0.45 + 0.55 * g)[..., None]; q[..., 3] /= 255
    k = 1 + rng.normal(0, spread); hue = rng.normal(0, 0.05); q[..., :3] *= np.array(bgr, np.float32) * k * np.array([1 - hue, 1, 1 + hue]); return q
def put(can, leaf, x, y, ang, size, shade):
    """Lay a leaf with its stalk at (x, y), pointing along ang (radians, y down)."""
    h, w = leaf.shape[:2]; k = size / w; c, s = math.cos(ang) * k, math.sin(ang) * k
    M = np.float32([[c, -s, x + s * h / 2], [s, c, y - c * h / 2]]); S = can.shape[0]
    a = cv2.warpAffine(leaf[..., 3], M, (S, S), flags=cv2.INTER_AREA if k < 1 else cv2.INTER_LINEAR); rgb = cv2.warpAffine(leaf[..., :3], M, (S, S), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    can[..., :3] = can[..., :3] * (1 - a[..., None]) + rgb * shade * a[..., None]; can[..., 3] = np.maximum(can[..., 3], a)
def sprig(sp, rng):
    S = 512; can = np.zeros((S, S, 4), np.float32); can[..., :3] = np.array(sp['green']) * 0.8; tw = tuple(float(q) for q in sp['twig']); photos = PH.get(sp['leaf'])
    def twig(x, y, ang, L, wide, order):
        n = max(4, int(L / 14)); pts = [(x, y)]; a = ang
        for _ in range(n): a += rng.normal(0, 0.09) + sp.get('droop', 0) * 0.02 * math.copysign(1, math.cos(a)); x += math.cos(a) * L / n; y += math.sin(a) * L / n; pts.append((x, y))
        lay = np.zeros((S, S), np.uint8); cv2.polylines(lay, [np.int32(np.array(pts) * 8)], False, 255, wide, cv2.LINE_AA, 3); m = lay[..., None] / 255.; can[..., :3] = can[..., :3] * (1 - m) + np.array(tw) * m; can[..., 3] = np.maximum(can[..., 3], m[..., 0])
        return pts, a
    leaves = []
    main, a0 = twig(S / 2, S - 4, -math.pi / 2 + rng.normal(0, .12), S * rng.uniform(.62, .76), 5, 0); stems = [(main, a0)]
    for k in range(sp['side']):
        i = int(len(main) * (0.18 + 0.72 * k / sp['side'])); sd = 1 if k % 2 else -1; i = min(i, len(main) - 2); dx, dy = main[i + 1][0] - main[i][0], main[i + 1][1] - main[i][1]
        stems.append(twig(*main[i], math.atan2(dy, dx) + sd * rng.uniform(.6, 1.0), S * rng.uniform(.20, .36) * (1 - .3 * k / sp['side']), 3, 1))
    for pts, a in stems:
        if sp.get('pinnate'):
            for j in range(1, len(pts)):
                dx, dy = pts[j][0] - pts[j - 1][0], pts[j][1] - pts[j - 1][1]; b = math.atan2(dy, dx)
                for sd in (-1, 1): leaves.append((*pts[j], b + sd * 0.95 + rng.normal(0, .1), sp['size'] * rng.uniform(.85, 1.1)))
            leaves.append((*pts[-1], a, sp['size']))
        else:
            for j in range(1, len(pts)):
                dx, dy = pts[j][0] - pts[j - 1][0], pts[j][1] - pts[j - 1][1]; b = math.atan2(dy, dx)
                for sd in ((-1, 1) if rng.random() < sp['full'] else (1 if j % 2 else -1,)): leaves.append((*pts[j], b + sd * rng.uniform(.5, 1.25), sp['size'] * rng.uniform(.7, 1.15)))
            leaves.append((*pts[-1], a, sp['size']))
    rng.shuffle(leaves); n = len(leaves)
    for i, (x, y, b, z) in enumerate(leaves):
        lf = photos[rng.integers(len(photos))] if photos else shape(sp['leaf'], rng)
        put(can, tinted(lf, sp['green'], rng), x, y, b, z, 0.62 + 0.42 * i / n)
    for _ in range(sp.get('berries', 0)):
        x, y = rng.uniform(.25, .75) * S, rng.uniform(.2, .7) * S
        for _ in range(14): cv2.circle(can, (int(x + rng.normal(0, 13)), int(y + rng.normal(0, 10))), 5, (0.10, 0.12 + rng.random() * .06, 0.62, 1.0), -1, cv2.LINE_AA)
    return can
PH = {}
def atlas(sp, seed, path):
    rng = np.random.default_rng(seed); t = [sprig(sp, rng) for _ in range(4)]; q = np.vstack([np.hstack(t[:2]), np.hstack(t[2:])]); a = q[..., 3]
    # Colour runs on under the clear parts, so the edges never go dark in the distance.
    rgb = q[..., :3].astype(np.float32); m = (a > .5).astype(np.float32); f = cv2.GaussianBlur(rgb * m[..., None], (0, 0), 9) / np.maximum(cv2.GaussianBlur(m, (0, 0), 9), 1e-3)[..., None]; rgb = np.where(m[..., None] > 0, rgb, np.where(cv2.GaussianBlur(m, (0, 0), 9)[..., None] > .01, f, rgb))
    cv2.imwrite(path, np.dstack([np.clip(rgb * 255, 0, 255), np.clip(a * 255, 0, 255)]).astype(np.uint8))
def bark(sp, path):
    c = cv2.resize(cv2.imread(WD + sp['bark']), (512, 1024), interpolation=cv2.INTER_AREA).astype(np.float32)
    if sp.get('birch'):
        g = cv2.cvtColor(c.astype(np.uint8), cv2.COLOR_BGR2GRAY).astype(np.float32); g = g / cv2.GaussianBlur(g, (0, 0), 40); c = np.dstack([198 * g ** .5, 204 * g ** .5, 208 * g ** .5]); r = np.random.default_rng(3)
        for _ in range(70): x, y, w = r.integers(0, 512), r.integers(0, 1024), r.integers(20, 110); cv2.ellipse(c, (int(x), int(y)), (int(w), int(r.integers(2, 7))), r.normal(0, 4), 0, 360, (60, 66, 72), -1, cv2.LINE_AA)
        dark = cv2.GaussianBlur(r.random((1024, 512)).astype(np.float32), (0, 0), 14); dark = (dark - dark.min()) / (dark.max() - dark.min()); c = np.where((dark > .72)[..., None], c * .35, c)
    else: c = c * sp.get('barkk', 1); g = c.mean(2, keepdims=True); c = g + (c - g) * .7
    cv2.imwrite(path, np.clip(c, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 92])

# ---------------------------------------------------------------- growing
class Mesh:
    def __init__(s): s.v, s.n, s.uv, s.f, s.m = [], [], [], [], []
    def tube(s, pts, rad, sides, vs):
        rings = []; run = 0; up = Vector((.3, .2, 1)).normalized()
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); a = d.cross(Vector((1, 0, .01)) if abs(d.x) < .9 else Vector((0, 1, 0))).normalized(); b = d.cross(a); base = len(s.v)
            if i: run += (p - pts[i - 1]).length
            for k in range(sides + 1): t = 2 * math.pi * k / sides; o = a * math.cos(t) + b * math.sin(t); s.v.append(p + o * rad[i]); s.n.append(o); s.uv.append((k / sides * max(1, round(rad[0] * 6)), run * vs))
            rings.append(base)
        for i in range(len(pts) - 1):
            for k in range(sides): A, B = rings[i] + k, rings[i + 1] + k; s.f.append((A, A + 1, B + 1, B)); s.m.append(0)
    def card(s, p, d, side, size, cell):
        d = d.normalized(); r = side - d * side.dot(d); r = r.normalized() if r.length > .05 else d.orthogonal().normalized(); b = len(s.v); cx, cy = cell % 2 * .5, .5 - cell // 2 * .5; e = .004
        for x, y in ((-.5, 0), (.5, 0), (.5, 1), (-.5, 1)): s.v.append(p + r * x * size + d * (y - .03) * size); s.n.append(None); s.uv.append((cx + e + (x + .5) * (.5 - 2 * e), cy + e + y * (.5 - 2 * e)))
        s.f.append((b, b + 1, b + 2, b + 3)); s.m.append(1)
def grow(sp, seed):
    R = random.Random(seed); M = Mesh(); H, clear, wide = sp['h'], sp['clear'], sp['wide']; tips = []; rnd = lambda k: Vector((R.gauss(0, k), R.gauss(0, k), R.gauss(0, k)))
    lead = H * sp.get('lead', .9); n = 9; p = Vector((0, 0, -.05)); d = Vector((R.gauss(0, .02), R.gauss(0, .02), 1)).normalized(); T = [p.copy()]; rad = []; r0 = sp['r']
    for i in range(n): d = (d + rnd(sp.get('bend', .05)) + Vector((0, 0, .06))).normalized(); p = p + d * lead / n; T.append(p.copy())
    for i in range(n + 1): t = i / n; rad.append(r0 * ((1 - t) ** .8 * .92 + .08) * (1.35 if i == 0 else 1))
    M.tube(T, rad, 9, .45); at = lambda t: (T[int(t * n)].lerp(T[min(n, int(t * n) + 1)], t * n - int(t * n)), rad[int(t * n)])
    env = lambda t: wide / 2 * sp['env'](t)   # half the crown's width at this share of its height
    N1 = sp['limbs']; turn = R.random() * 6
    for k in range(N1):
        t = k / (N1 - 1); z = clear + (lead * .97 - clear) * t ** sp.get('low', .85); q, r = at(min(.999, z / lead)); turn += 2.4 + R.gauss(0, .25); L = max(.5, env(t) * R.uniform(.85, 1.12)); pitch = sp['pitch'][0] + (sp['pitch'][1] - sp['pitch'][0]) * t + R.gauss(0, .1)
        d = Vector((math.cos(turn) * math.cos(pitch), math.sin(turn) * math.cos(pitch), math.sin(pitch))); L /= max(.55, math.cos(pitch) * .85 + .15); P = [q.copy()]; m = 5; p = q.copy()
        for i in range(m): d = (d + rnd(.13) + Vector((0, 0, sp.get('lift', .05) - sp.get('hang', 0) * (i / m)))).normalized(); p = p + d * L / m; P.append(p.copy())
        rr = min(r * .62, .02 + L * .021); M.tube(P, [rr * (1 - .82 * i / m) for i in range(m + 1)], 5 if rr > .035 else 4, .8)
        for j in range(sp['twigs'] + 3):
            u = .28 + .72 * (j + R.random() * .6) / (sp['twigs'] + 3); u = min(u, .985); i = min(m - 1, int(u * m)); q2 = P[i].lerp(P[i + 1], u * m - i); ax = (P[i + 1] - P[i]).normalized(); d2 = (ax * .8 + rnd(.72) + Vector((0, 0, .12 - sp.get('hang', 0)))).normalized(); L2 = L * R.uniform(.24, .40) * (1.15 - .45 * u); Q = [q2, q2 + d2 * L2 * .5 + rnd(.04), q2 + (d2 + rnd(.2)) * L2 - Vector((0, 0, sp.get('hang', 0) * L2 * .5))]
            M.tube(Q, [rr * .34, rr * .2, rr * .08], 3, 1.2)
            for g in range(sp['cards']):
                w = (g + .6) / sp['cards']; a, b = (Q[0], Q[1]) if w < .5 else (Q[1], Q[2]); tips.append((a.lerp(b, (w * 2) % 1), (b - a).normalized(), R))
        tips.append((P[-1], (P[-1] - P[-2]).normalized(), R))
    for _ in range(sp['cards'] * 2): tips.append((T[-1] - Vector((0, 0, R.random() * lead * .1)), (Vector((0, 0, 1)) + rnd(.5)).normalized(), R))
    # Sprigs on the fine twigs that are too small to build, out where the crown would otherwise show gaps.
    zs = [q[0].z for q in tips]; z0, z1 = min(zs), max(zs); mid = lambda z: Vector((sum(q[0].x for q in tips) / len(tips), sum(q[0].y for q in tips) / len(tips), z))
    for _ in range(sp['limbs'] * 9):
        t = R.random() ** .8; z = z0 + (z1 - z0) * t; e = env(t) * R.uniform(.45, .98); a = R.random() * 6.283; o = Vector((math.cos(a), math.sin(a), 0)); tips.append((mid(z) + o * e, (o + Vector((0, 0, .5 - sp.get('hang', 0)))).normalized(), R))
    first = len(M.v)
    for p, d, _ in tips: dd = (d + rnd(.55) + Vector((0, 0, sp.get('face', .15) - sp.get('hang', 0) * .9))).normalized(); M.card(p, dd, rnd(1).normalized(), sp['card'] * R.uniform(.78, 1.2), R.randrange(4))
    pts = np.array([tuple(q) for q in M.v[first:]]); c = Vector(pts.mean(0)); half = np.maximum(pts.std(0) * 1.9, .3); c.z -= half[2] * .25
    for i in range(first, len(M.v)): q = M.v[i] - c; q = Vector((q.x / half[0], q.y / half[1], q.z / half[2])); q.z += .28; M.n[i] = q.normalized() if q.length > .05 else Vector((0, 0, 1))
    k = H / max(v.z for v in M.v); M.v = [v * k for v in M.v]; return M
def build(name, number, sp, seed):
    bpy.ops.wm.read_factory_settings(use_empty=True); d = f'/tmp/trees/{name}'; os.makedirs(d, exist_ok=True); lp, bp = f'{d}/{name}_leaves.png', f'{d}/{name}_bark.jpg'
    if sp['leaf'] in ('oak', 'maple') and sp['leaf'] not in PH: PH['oak'] = [q[:, ::-1] for q in photo('012')]; PH['maple'] = photo('028')
    atlas(sp, seed, lp); bark(sp, bp); M = grow(sp, seed); me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in M.v], [], M.f); uv = me.uv_layers.new(name='UVMap')
    for l in me.loops: uv.data[l.index].uv = M.uv[l.vertex_index]
    for i, p in enumerate(me.polygons): p.material_index = M.m[i]; p.use_smooth = True
    for nm, f, al in (('bark', bp, 0), ('leaves', lp, 1)):
        m = bpy.data.materials.new(f'{name} {nm}'); m.use_nodes = True; b = [x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f); m.node_tree.links.new(t.outputs['Color'], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .85
        if al: m.node_tree.links.new(t.outputs['Alpha'], b.inputs['Alpha'])
        me.materials.append(m)
    me.normals_split_custom_set_from_vertices([tuple(n) for n in M.n]); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    v = np.array([tuple(q) for q in M.v]); tri = sum(len(f) - 2 for f in M.f); f = f'{OUT}/{number}_{name}.fbx'
    bpy.ops.export_scene.fbx(filepath=f, path_mode='COPY', embed_textures=True, mesh_smooth_type='OFF', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False, bake_anim=False)
    print('TREE', name, (v.max(0) - v.min(0)).round(1), tri, 'triangles', os.path.getsize(f) // 1024, 'KB')
s_ = math.sin; dome = lambda t: max(.18, s_(math.pi * min(1, .16 + .84 * t) ** .85) ** .7)
G = lambda r, g, b: (b / 255, g / 255, r / 255)
S = {
 'Lime': dict(leaf='lime', green=G(98, 118, 56), twig=G(88, 72, 54), side=7, size=78, full=.75, bark='bark_willow_02/bark_willow_02_diff_2k.jpg', h=7.5, clear=2.0, wide=4.8, r=.13, limbs=19, twigs=5, cards=5, card=.80, pitch=(.25, 1.0), env=dome),
 'Birch': dict(leaf='birch', green=G(112, 128, 60), twig=G(70, 48, 42), side=8, size=46, full=.55, droop=1, birch=1, bark='Bark006/Bark006_2K-JPG_Color.jpg', h=7.4, clear=1.9, wide=3.6, r=.085, limbs=21, twigs=5, cards=5, card=.68, pitch=(.55, 1.1), hang=.34, lead=.97, env=lambda t: max(.12, s_(math.pi * min(1, .2 + .8 * t)) ** .8)),
 'Oak': dict(leaf='oak', green=G(92, 106, 48), twig=G(86, 76, 62), side=7, size=74, full=.8, bark='Bark001/Bark001_2K-JPG_Color.jpg', h=10, clear=2.3, wide=9.4, r=.27, limbs=21, twigs=7, cards=5, card=1.12, pitch=(.10, 1.05), bend=.09, lead=.84, env=lambda t: max(.3, math.cos(t * 1.35) ** .55)),
 'Ash': dict(leaf='leaflet', green=G(100, 122, 62), twig=G(96, 100, 74), side=6, size=62, full=1, pinnate=1, bark='Bark001/Bark001_2K-JPG_Color.jpg', barkk=1.05, h=9, clear=2.6, wide=6.0, r=.16, limbs=18, twigs=6, cards=4, card=1.0, pitch=(.45, 1.1), env=dome),
 'Sycamore': dict(leaf='maple', green=G(84, 104, 50), twig=G(92, 74, 58), side=5, size=104, full=.7, bark='Bark006/Bark006_2K-JPG_Color.jpg', barkk=.85, h=8.5, clear=2.1, wide=6.4, r=.17, limbs=20, twigs=6, cards=5, card=.98, pitch=(.25, 1.0), env=dome),
 'Hawthorn': dict(leaf='haw', green=G(80, 98, 46), twig=G(74, 62, 52), side=9, size=40, full=.9, bark='Bark014/Bark014_2K-JPG_Color.jpg', h=4.8, clear=1.1, wide=4.2, r=.10, limbs=20, twigs=5, cards=5, card=.62, pitch=(.15, .95), bend=.14, env=lambda t: max(.25, math.cos(t * 1.3) ** .6)),
 'Rowan': dict(leaf='leaflet', green=G(96, 114, 58), twig=G(92, 82, 66), side=7, size=46, full=1, pinnate=1, berries=2, bark='bark_willow_02/bark_willow_02_diff_2k.jpg', barkk=1.1, h=5.6, clear=1.7, wide=3.4, r=.08, limbs=17, twigs=5, cards=5, card=.68, pitch=(.5, 1.1), env=dome),
 'PurplePlum': dict(leaf='plum', green=G(82, 46, 50), twig=G(58, 40, 40), side=8, size=52, full=.9, bark='Bark014/Bark014_2K-JPG_Color.jpg', barkk=.8, h=5, clear=1.5, wide=4.0, r=.09, limbs=18, twigs=5, cards=5, card=.68, pitch=(.4, 1.05), env=dome),
}
LIST = [('Lime1', '901', 'Lime', 11), ('Lime2', '902', 'Lime', 23), ('Birch1', '903', 'Birch', 5), ('Birch2', '904', 'Birch', 17), ('Oak1', '905', 'Oak', 7), ('Oak2', '906', 'Oak', 31), ('Ash1', '907', 'Ash', 9), ('Sycamore1', '908', 'Sycamore', 13), ('Hawthorn1', '909', 'Hawthorn', 19), ('Rowan1', '910', 'Rowan', 3), ('PurplePlum1', '911', 'PurplePlum', 29)]
for nm, no, sp, seed in LIST:
    if len(sys.argv) < 4 or nm in sys.argv[3:]: build(nm, no, S[sp], seed)
