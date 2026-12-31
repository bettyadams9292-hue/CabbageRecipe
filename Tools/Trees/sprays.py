"""Sprays of leaves for Hard Graft's trees, modelled and then baked: every twig is a real shape with curled leaves on it at their own size, looked at from above.
For each sort, four sprays 60 cm across and four boughs 1.7 m across (so a further-off tree has bigger boughs, never bigger leaves), as colour with the shade
the leaves throw on each other, cover, and which way each leaf faces.   python3 sprays.py <asset library> [sorts]
Writes Resources/Greens/sprays/<sort>/far.png (sprays on the left, boughs on the right; called that so GreensImporter lets it in at full size) and facing.jpg."""
import sys, os, math, random
import numpy as np, cv2
HERE = os.path.dirname(os.path.abspath(__file__)); LIB = sys.argv[1]; ONLY = sys.argv[2:]; DEST = os.path.join(HERE, '../../Assets/HardGraft/Resources/Greens/'); WANT = ONLY
src = open(os.path.join(HERE, 'greens.py')).read(); argv = sys.argv; sys.argv = ['greens', LIB]; exec(compile(src[:src.index("# ---------------------------------------------------------------- growing")], 'greens', 'exec')); sys.argv = argv
import bpy
from mathutils import Vector, Matrix
SPRAY, BOUGH, PX = .60, 1.70, 512
PH['oak'] = [q[:, ::-1] for q in photo('012')]; PH['maple'] = photo('028'); PH['willow'] = willow_photos()
# size: a leaf's length in metres (a leaflet's, where it's a feather of them); gap: how far apart along the twig, in leaves
SORTS = {
 'oak': dict(size=.105, gap=.30, curl=.22, green=G(86, 102, 44)), 'beech': dict(size=.085, gap=.36, curl=.14, flat=1, green=G(84, 110, 44)), 'ash': dict(size=.072, pairs=5, gap=.8, curl=.12, green=G(94, 118, 58)),
 'sycamore': dict(size=.145, gap=.40, curl=.26, green=G(78, 100, 46)), 'birch': dict(size=.055, gap=.42, curl=.16, hang=1, green=G(106, 126, 54)), 'rowan': dict(size=.050, pairs=6, gap=.9, curl=.12, green=G(90, 110, 54), berries=1),
 'haw': dict(size=.046, gap=.34, curl=.25, green=G(74, 96, 42), berries=1), 'alder': dict(size=.080, gap=.38, curl=.2, green=G(66, 92, 46)), 'willow': dict(size=.105, gap=.22, curl=.2, hang=1, green=G(116, 136, 82)),
 'hazel': dict(size=.105, gap=.42, curl=.2, green=G(96, 120, 50)), 'sloe': dict(size=.040, gap=.32, curl=.2, green=G(62, 82, 42)), 'elder': dict(size=.085, pairs=3, gap=.9, curl=.2, green=G(92, 114, 52)),
 'holly': dict(size=.068, gap=.30, curl=.42, green=G(40, 64, 32)), 'briar': dict(size=.034, pairs=3, gap=.9, curl=.15, green=G(88, 110, 54), berries=1), 'lime': dict(size=.090, gap=.40, curl=.2, green=G(94, 116, 52)), 'plum': dict(size=.066, gap=.34, curl=.25, green=G(78, 42, 48)),
 'pine': dict(needle=.062, gap=.0042, green=G(64, 88, 58)), 'gorse': dict(needle=.026, gap=.0040, green=G(62, 84, 40), flower=1),
}
KIN = {'ash': 'leaflet', 'rowan': 'leaflet', 'sycamore': 'maple', 'lime': 'lime', 'plum': 'plum'}
class Pile:
    """Everything in one mesh: leaves by a picture of eight, twigs and the rest by plain colour."""
    def __init__(s): s.v, s.f, s.uv, s.c = [], [], [], []
    def leaf(s, p, d, up, L, pic, col, curl, R):
        side = d.cross(up).normalized(); up = side.cross(d).normalized(); b = len(s.v); W = L * 160 / 220; bend = curl * R.uniform(.4, 1.5); fold = curl * R.uniform(.5, 1.6); twist = R.gauss(0, .25)
        for j in range(5):
            t = j / 4
            for k in range(3):
                x = k / 2 - .5; ca, sa = math.cos(twist * t), math.sin(twist * t); w = side * ca + up * sa; u = up * ca - side * sa; s.v.append(tuple(p + d * (L * (t - .3 * bend * t * t)) + w * (x * W) + u * (abs(x) * W * fold - bend * L * t * t * .8)))
        for j in range(4):
            for k in range(2):
                a = b + j * 3 + k; s.f.append((a, a + 1, a + 4, a + 3)); g, h = pic % 4, pic // 4
                for jj, kk in ((j, k), (j, k + 1), (j + 1, k + 1), (j + 1, k)): s.uv.append(((g + .02 + .96 * jj / 4) / 4, (h + .02 + .96 * kk / 2) / 3)); s.c.append((*col, 1))
    def rod(s, pts, r, col, n=5):
        b = len(s.v)
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(0, i - 1)]).normalized(); a = d.cross(Vector((.1, .2, 1))).normalized(); q = d.cross(a); w = r * (1 - .75 * i / max(1, len(pts) - 1))
            for k in range(n): t = 6.2832 * k / n; s.v.append(tuple(p + a * (math.cos(t) * w) + q * (math.sin(t) * w)))
        for i in range(len(pts) - 1):
            for k in range(n):
                A, B = b + i * n, b + (i + 1) * n; s.f.append((A + k, A + (k + 1) % n, B + (k + 1) % n, B + k)); s.uv += [(.05, .72)] * 4; s.c += [(*col, 1)] * 4
    def blade(s, p, d, L, w, col):
        side = d.cross(Vector((0, 0, 1))); side = side.normalized() if side.length > .05 else Vector((1, 0, 0)); b = len(s.v); s.v += [tuple(p - side * w), tuple(p + side * w), tuple(p + d * L + side * w * .5), tuple(p + d * L - side * w * .5)]; s.f.append((b, b + 1, b + 2, b + 3)); s.uv += [(.05, .72)] * 4; s.c += [(*col, 1)] * 4
    def ball(s, p, r, col):
        b = len(s.v); s.v += [tuple(p + Vector(q) * r) for q in ((1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
        for k in range(4): s.f += [(b + k, b + (k + 1) % 4, b + 4), (b + (k + 1) % 4, b + k, b + 5)]; s.uv += [(.05, .72)] * 6; s.c += [(*col, 1)] * 6
def lin(bgr): return [max(0, min(1, float(q))) ** 2.2 for q in (bgr[2], bgr[1], bgr[0])]
def grow_spray(sp, across, R, twigcol):
    """A shoot from the bottom edge up the picture (y), side shoots off it, and leaves on all of them, each a little off the flat."""
    P = Pile(); big = across > 1; green = np.array(sp['green'], np.float32); lo, hi = -across / 2 + .01, across / 2 - .012; needle = sp.get('needle')
    def inside(p): return lo < p.x < hi and 0 < p.y < across - .015
    def room(p):   # thins out towards the edge of the picture, raggedly, so nothing's cut off square
        e = min(across / 2 - abs(p.x), across - p.y) / across; return e > .012 and R.random() < .25 + (e - .012) / .05
    def shoot(p, d, L, r, order):
        n = max(4, int(L / .05)); pts = [p.copy()]
        for i in range(n):
            d = (d + Vector((R.gauss(0, .10), R.gauss(0, .07) + .02, R.gauss(0, .07) - (.02 if not sp.get('hang') else .0)))).normalized(); d.z *= .8; q = p + d * L / n
            if i > 1 and not inside(q): break
            p = q; pts.append(p.copy())
        P.rod(pts, r, twigcol); return pts
    def tint(): k = R.gauss(1, .13); h = R.gauss(0, .06); c = green * k * np.array([1 - h, 1, 1 + h]); return lin(c if R.random() > .010 else green * np.array([.5, .95, 1.35]))
    def one(p, d, L, up=None):
        if not inside(p) or not inside(p + d * L) or (up is None and not room(p + d * L)): return
        t = .30 if sp.get('flat') else .48; u = Vector((R.gauss(0, t), R.gauss(0, t), 1)).normalized() if up is None else up; P.leaf(p, d, u, L, R.randrange(8), tint(), sp['curl'], R)
    def dress(pts, order):
        ln = sum((pts[i + 1] - pts[i]).length for i in range(len(pts) - 1)); start = 0 if order else ln * .12
        def at(s):
            for i in range(len(pts) - 1):
                g = (pts[i + 1] - pts[i]).length
                if s <= g or i == len(pts) - 2: return pts[i].lerp(pts[i + 1], min(1, s / g)), (pts[i + 1] - pts[i]).normalized()
                s -= g
        if needle:
            s = start
            while s < ln:
                p, d = at(s); s += sp['gap'] * R.uniform(.6, 1.4) * (1.7 if big else 1)
                for _ in range(2):
                    a = R.uniform(0, 6.283); side = d.cross(Vector((0, 0, 1))).normalized(); w = side * math.cos(a) + side.cross(d) * math.sin(a); q = (d * R.uniform(.45, 1.1) + w).normalized(); L = needle * R.uniform(.7, 1.15)
                    if inside(p) and inside(p + q * L): P.blade(p, q, L, .0011 if not big else .0022, tint())
                if sp.get('flower') and s > ln * .5 and R.random() < .03 and inside(p): c = lin(G(222, 176, 30)); [P.ball(p + Vector((R.gauss(0, .007), R.gauss(0, .007), .008)), .006, c) for _ in range(4)]
            return
        s = start; k = 0; Z = sp['size']; pairs = sp.get('pairs'); step = sp['gap'] * Z * (2.0 if pairs else 1)
        while s < ln:
            p, d = at(s); s += step * R.uniform(.75, 1.25); k += 1; side = d.cross(Vector((0, 0, 1))).normalized() * (1 if k % 2 else -1); q = (d * R.uniform(.35, .95) + side * R.uniform(.7, 1.0) + Vector((0, 0, R.gauss(.05, .28)))).normalized(); L = Z * R.uniform(.72, 1.14)
            if pairs: feather(p, q, L, pairs)
            else: one(p + q * L * .08, q, L)
            if not pairs and R.random() < .45: q2 = (d * R.uniform(.2, .9) - side * R.uniform(.5, 1.0) + Vector((0, 0, R.gauss(0, .3)))).normalized(); one(p, q2, L * R.uniform(.7, 1))
            if sp.get('berries') and R.random() < .05 and inside(p): c = lin(G(150, 30, 22)); [P.ball(p + Vector((R.gauss(0, .012), R.gauss(0, .012), .014 + R.random() * .008)), .0055, c) for _ in range(6)]
        p, d = at(ln); (feather(p, d, Z, pairs) if pairs else one(p, d, Z))
    def feather(p, d, L, pairs):
        long = L * (pairs * .55 + .3); q = p + d * long
        if not inside(p) or not inside(q + d * L) or not room(q): return
        P.rod([p, p.lerp(q, .5) + Vector((0, 0, .01)), q], .0012, lin(green * .9), 3); side = d.cross(Vector((0, 0, 1))).normalized(); up = (Vector((R.gauss(0, .3), R.gauss(0, .3), 1))).normalized()
        for i in range(pairs):
            t = .28 + .66 * i / pairs; r = p.lerp(q, t)
            for sd in (-1, 1): one(r, (side * sd + d * .42 + Vector((0, 0, R.gauss(0, .12)))).normalized(), L * R.uniform(.85, 1.08), up)
        one(q, d, L, up)
    main = shoot(Vector((0, .004, 0)), Vector((R.gauss(0, .08), 1, 0)), across * R.uniform(.80, .90), .0032 if not big else .011, 0); shoots = []; n = 8 if not big else 13; lop = R.uniform(-.3, .3); gone = set(R.sample(range(2, 12), 3)) if big else set()
    if needle: n = int(n * 1.5)
    for k in range(n):
        if k in gone: continue
        t = .10 + .80 * k / n + R.uniform(0, .05); i = min(len(main) - 2, int(t * (len(main) - 1))); d = (main[i + 1] - main[i]).normalized(); sd = 1 if k % 2 else -1; side = d.cross(Vector((0, 0, 1))).normalized() * sd
        L = across * (.52 if big else .44) * ((1 - .55 * abs(t - .35)) * (1.02 - .55 * t) * R.uniform(.75, 1.15) if not big else R.uniform(.45, 1.15) * (1 - .25 * t) * (1 + lop * sd)); pts = shoot(main[i], (d * R.uniform(.45, .9) + side + Vector((0, 0, R.gauss(0, .16)))).normalized(), L, .0020 if not big else .0055, 1); shoots.append(pts)
        if big:
            m = max(2, int(L / (.125 if not needle else .08)))
            for j in range(m):
                u = .15 + .82 * j / m; e = min(len(pts) - 2, int(u * (len(pts) - 1))); d3 = (pts[e + 1] - pts[e]).normalized(); s3 = d3.cross(Vector((0, 0, 1))).normalized() * (1 if j % 2 else -1); shoots.append(shoot(pts[e], (d3 * R.uniform(.4, 1) + s3 * R.uniform(.6, 1) + Vector((0, 0, R.gauss(0, .3)))).normalized(), .23 * (1 - .4 * u) * R.uniform(.5, 1.35), .0026, 2))
    if not big: dress(main, 0)
    else: dress(main[len(main) * 3 // 5:], 1)
    for p in shoots: dress(p, 1)
    return P
def pictures(sort, sp, seed):
    """Eight leaves side by side, as light and dark only (their green comes from the corners), and a white square for twigs."""
    rng = np.random.default_rng(seed); W, H = 256, 186; sheet = np.zeros((H * 3, W * 4, 4), np.float32); old = L_.get(sort, {}); kind = 'plum' if sp.get('needle') else old.get('leaf', KIN.get(sort, sort)); ph = PH.get(kind)
    for i in range(8):
        lf = ph[rng.integers(len(ph))] if ph else shape(kind, rng); q = lf.astype(np.float32).copy()
        if q[..., :3].max() > 8: m = q[..., 3] > 200; g = cv2.cvtColor(q[..., :3], cv2.COLOR_BGR2GRAY); g = g / max(1, g[m].mean()); q[..., :3] = (.40 + .60 * g)[..., None]; q[..., 3] /= 255
        h, w = q.shape[:2]; k = min((W - 6) / w, (H - 6) / h) if ph else 1; q = cv2.resize(q, (max(2, int(w * k)) if ph else W - 6, max(2, int(h * k)) if ph else H - 6), interpolation=cv2.INTER_AREA); h, w = q.shape[:2]; cell = np.zeros((H, W, 4), np.float32); cell[..., :3] = .8; y = (H - h) // 2; a = q[..., 3:]; cell[y:y+h, 3:3+w, :3] = q[..., :3]; cell[y:y+h, 3:3+w, 3:] = a; sheet[(i // 4) * H:(i // 4 + 1) * H, (i % 4) * W:(i % 4 + 1) * W] = cell
    sheet[H * 2:] = 1; return np.clip(sheet[::1], 0, 1.6) / 1.6
def bake(sort, sp):
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.use_denoising = False; s.cycles.transparent_max_bounces = 24; s.cycles.max_bounces = 1; s.cycles.diffuse_bounces = 1; s.render.film_transparent = True; s.render.resolution_x = s.render.resolution_y = PX; s.view_settings.view_transform = 'Standard'; s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.cycles.pixel_filter_type = 'BLACKMAN_HARRIS'; s.cycles.filter_width = 1.2
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1)
    sh = pictures(sort, sp, abs(hash(sort)) % 9999 if False else sum(map(ord, sort))); im = bpy.data.images.new('l', sh.shape[1], sh.shape[0], alpha=True, float_buffer=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(sh[..., [2, 1, 0, 3]].astype(np.float32).ravel())
    def mat(facing):
        m = bpy.data.materials.new('m'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; K = nt.links.new; out = N('ShaderNodeOutputMaterial'); t = N('ShaderNodeTexImage'); t.image = im; cut = N('ShaderNodeMath'); cut.operation = 'GREATER_THAN'; cut.inputs[1].default_value = .5; K(t.outputs[1], cut.inputs[0]); tr = N('ShaderNodeBsdfTransparent'); mx = N('ShaderNodeMixShader'); K(cut.outputs[0], mx.inputs[0]); K(tr.outputs[0], mx.inputs[1])
        if facing: g = N('ShaderNodeNewGeometry'); a = N('ShaderNodeVectorMath'); a.operation = 'MULTIPLY_ADD'; a.inputs[1].default_value = a.inputs[2].default_value = (.5, .5, .5); K(g.outputs['Normal'], a.inputs[0]); e = N('ShaderNodeEmission'); K(a.outputs[0], e.inputs[0]); K(e.outputs[0], mx.inputs[2])
        else: c = N('ShaderNodeVertexColor'); c.layer_name = 'c'; u = N('ShaderNodeVectorMath'); u.operation = 'MULTIPLY'; K(c.outputs[0], u.inputs[0]); k = N('ShaderNodeVectorMath'); k.operation = 'SCALE'; k.inputs['Scale'].default_value = 1.6; K(t.outputs[0], k.inputs[0]); K(k.outputs[0], u.inputs[1]); d = N('ShaderNodeBsdfDiffuse'); K(u.outputs[0], d.inputs[0]); K(d.outputs[0], mx.inputs[2])
        K(mx.outputs[0], out.inputs[0]); return m
    ms = [mat(False), mat(True)]; c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); s.collection.objects.link(co); c.type = 'ORTHO'; s.camera = co; co.location = (0, 0, 10); big = [np.zeros((PX * 2, PX * 4, 4), np.float32), np.zeros((PX * 2, PX * 4, 3), np.float32)]; big[1][:] = (255, 128, 128); twig = lin(np.array(L_.get(sort, {}).get('twig', G(84, 72, 58))))
    for i in range(8):
        across = SPRAY if i < 4 else BOUGH; P = grow_spray(sp, across, random.Random(i * 77 + sum(map(ord, sort))), twig); me = bpy.data.meshes.new('s'); me.from_pydata(P.v, [], P.f); uv = me.uv_layers.new(name='u'); uv.data.foreach_set('uv', np.array(P.uv, np.float32).ravel()); cl = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); cl.data.foreach_set('color', np.array(P.c, np.float32).ravel()); me.polygons.foreach_set('use_smooth', [True] * len(P.f)); me.materials.append(ms[0]); o = bpy.data.objects.new('s', me); s.collection.objects.link(o); c.ortho_scale = across; co.location = (0, across / 2, 10); x = (i % 4) % 2 + (2 if i >= 4 else 0); y = (i % 4) // 2
        for k in (0, 1):
            me.materials[0] = ms[k]; s.cycles.samples = 14 if k == 0 else 6; s.view_settings.view_transform = 'Standard' if k == 0 else 'Raw'; s.render.filepath = f'/tmp/spray{os.getpid()}.png'; bpy.ops.render.render(write_still=True); q = cv2.imread(s.render.filepath, -1).astype(np.float32); a = q[..., 3]; m = (a > 100).astype(np.float32)[..., None]; f = q[..., :3] * m
            fill = np.full_like(f, 0); fill[:] = f.sum((0, 1)) / max(1, m.sum()) if k == 0 else (255, 128, 128)
            for sg in (24, 8, 3): bl = cv2.GaussianBlur(m, (0, 0), sg)[..., None]; bb = cv2.GaussianBlur(f, (0, 0), sg) / np.maximum(bl, 1e-3); fill = np.where(bl > .02, bb, fill)
            rgb = np.where(m > 0, q[..., :3], fill); big[k][y * PX:(y + 1) * PX, x * PX:(x + 1) * PX, :3] = rgb
            if k == 0: big[0][y * PX:(y + 1) * PX, x * PX:(x + 1) * PX, 3] = a
        cover = (a > 107).mean(); bpy.data.objects.remove(o); bpy.data.meshes.remove(me); print(sort, i, len(P.f), f'cover {cover:.2f}', flush=True)
    for yy in range(2):   # clear edges, so nothing leaks from the picture next door
        for xx in range(4): r = big[0][yy * PX:(yy + 1) * PX, xx * PX:(xx + 1) * PX, 3]; r[:3] = 0; r[-1:] = 0; r[:, :3] = 0; r[:, -3:] = 0
    os.makedirs(DEST + f'sprays/{sort}', exist_ok=True); cv2.imwrite(DEST + f'sprays/{sort}/far.png', np.clip(big[0], 0, 255).astype(np.uint8), [cv2.IMWRITE_PNG_COMPRESSION, 9]); cv2.imwrite(DEST + f'sprays/{sort}/facing.jpg', np.clip(big[1], 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 88])
for k, sp in SORTS.items():
    if not WANT or k in WANT: bake(k, sp)
