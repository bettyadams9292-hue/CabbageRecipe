"""Blender: short coats for the breeds made out of the shepherd, painted by where each bit of skin is on the dog.
  blender -b --python shortcoats.py -- <breed or all> <source .blend> <its 2048 maps> <its 1024 maps> <out folder>"""
import bpy, sys, os, numpy as np
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build as BD
N = 2048

def read(path):
    im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'
    w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(h, w, 4)
def write(a, path, fmt='JPEG', q=91):
    h, w = a.shape[:2]; im = bpy.data.images.new('o', w, h, alpha=fmt == 'PNG'); im.colorspace_settings.name = 'Non-Color'
    if a.shape[2] == 3: a = np.concatenate([a, np.ones((h, w, 1), np.float32)], 2)
    im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); im.file_format = fmt; im.filepath_raw = path; im.save(filepath=path, quality=q); bpy.data.images.remove(im)
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def where(o):
    """For every texel: the point of the dog it's on, and whether it's on one."""
    me = o.data; me.calc_loop_triangles(); uv = me.uv_layers.active.data; pos = np.zeros((N, N, 3), np.float32); on = np.zeros((N, N), bool)
    for t in me.loop_triangles:
        P = np.array([me.vertices[i].co[:] for i in t.vertices]); U = np.array([uv[l].uv[:] for l in t.loops]) * N - .5
        lo = np.maximum(0, np.floor(U.min(0) - 1).astype(int)); hi = np.minimum(N, np.ceil(U.max(0) + 1).astype(int) + 1)
        if (hi <= lo).any(): continue
        xs, ys = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1])); a, b, d = U; den = (b[1] - d[1]) * (a[0] - d[0]) + (d[0] - b[0]) * (a[1] - d[1])
        if abs(den) < 1e-9: continue
        u = ((b[1] - d[1]) * (xs - d[0]) + (d[0] - b[0]) * (ys - d[1])) / den; v = ((d[1] - a[1]) * (xs - d[0]) + (a[0] - d[0]) * (ys - d[1])) / den; w = 1 - u - v
        e = -1.2 / max(1.0, abs(den) ** .5); ins = (u > e) & (v > e) & (w > e); q = u[..., None] * P[0] + v[..., None] * P[1] + w[..., None] * P[2]
        pos[ys[ins], xs[ins]] = q[ins]; on[ys[ins], xs[ins]] = True
    return pos, on

def blur(a, on, r):
    """A soft average over the skin only."""
    def box(x):
        for ax in (0, 1):
            c = np.cumsum(np.concatenate([np.zeros_like(np.take(x, [0], ax)), x], ax), ax, dtype=np.float64); i = np.arange(N); hi, lo = np.minimum(N, i + r + 1), np.maximum(0, i - r)
            x = np.take(c, hi, ax) - np.take(c, lo, ax)
        return x
    w = on.astype(np.float64); s, k = box(a * w), box(w); s, k = box(s), box(k); return (s / np.maximum(k, 1e-6)).astype(np.float32)

class Noise:
    def __init__(self, seed): self.g = np.random.default_rng(seed).random((24, 24, 24)).astype(np.float32)
    def __call__(self, p, f):
        q = np.asarray(p) * f; i = np.floor(q).astype(int); t = q - i; t = t * t * (3 - 2 * t); out = 0
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1): out = out + self.g[(i[..., 0] + dx) % 24, (i[..., 1] + dy) % 24, (i[..., 2] + dz) % 24] * np.abs(1 - dx - t[..., 0]) * np.abs(1 - dy - t[..., 1]) * np.abs(1 - dz - t[..., 2])
        return out

C = lambda *a: np.array(a, np.float32)
COATS = {   # base colour, then what's on it
    'cane_corso': dict(black=(C(.105, .100, .100), {}), grey=(C(.345, .350, .365), dict(chest=.35)), fawn=(C(.640, .500, .345), dict(mask=.9, belly=.25)), brindle=(C(.430, .300, .190), dict(stripes=.85, mask=.7))),
    'rottweiler': dict(black_tan=(C(.095, .088, .085), dict(points=1))),
    'pit_bull': dict(blue=(C(.365, .385, .420), dict(chest=1, toes=.8)), red=(C(.480, .305, .200), dict(chest=.8, belly=.2)), brindle=(C(.470, .320, .195), dict(stripes=.9, chest=.7)), black_white=(C(.100, .098, .100), dict(chest=1, toes=1, blaze=1, collar=.9))),
    'xl_bully': dict(grey_white=(C(.415, .425, .450), dict(chest=1, toes=1, blaze=.9, collar=.6)), fawn=(C(.660, .490, .325), dict(chest=.7, belly=.3)), black=(C(.105, .100, .102), dict(chest=.6)), chocolate=(C(.300, .190, .135), dict(chest=.5))),
    'malinois': dict(fawn=(C(.600, .430, .265), dict(mask=1, tips=.55, belly=.35)), mahogany=(C(.480, .290, .165), dict(mask=1, tips=.7, belly=.3))),
    'staffie': dict(blue=(C(.380, .400, .435), dict(chest=.9)), brindle=(C(.400, .260, .155), dict(stripes=.95, chest=.5)), red=(C(.470, .285, .180), dict(chest=.7)), black=(C(.100, .096, .098), dict(chest=.8, toes=.5))),
}

def paint(col, on_it, pos, L, detail, keep, eye):
    x, y, z = np.abs(pos[..., 0]), pos[..., 1], pos[..., 2]; n = Noise(7); big = n(pos, 13.0) - .5; mid = n(pos, 38.0) - .5; fine = n(pos, 150.0) - .5
    c = np.broadcast_to(col, pos.shape).copy(); dark = float(col.mean()) < .2
    # lighter under, darker along the back; a little uneven, as a real coat is
    c *= (1 + .16 * (ss(.50, .34, z) - .4) * (0 if dark else 1) + .10 * big + .08 * fine)[..., None]
    def lay(k, to): nonlocal c; k = np.clip(k, 0, 1)[..., None]; c = c * (1 - k) + np.asarray(to, np.float32) * k
    white, tan = C(.80, .775, .735), C(.420, .262, .150)
    g = on_it.get('stripes', 0)
    if g:                                       # brindle: broken dark bars running down the sides
        warp = pos + np.stack([0 * x, .030 * big, 0 * x], -1); s = np.sin(warp[..., 1] * 420 + 9 * mid + 6 * big + 3.5 * fine + z * 40)
        lay(ss(-.5, .9, s + 1.6 * mid + .9 * fine) * g * (.72 + .7 * mid), col * .34 + C(.02, .018, .016)); lay(ss(.42, .56, z) * .3 * g, C(.12, .09, .075))
    if 'tips' in on_it: lay(ss(.44, .58, z + .05 * big) * ss(-.34, -.22, y) * on_it['tips'] * (.55 + 1.1 * n(pos * C(1, .25, 1), 190.0)) * .8, C(.10, .08, .07)); lay(ss(.36, .44, y) * .7 * on_it['tips'], C(.10, .08, .07))
    if 'belly' in on_it: lay(ss(.42, .30, z) * ss(-.10, -.02, y) * on_it['belly'], C(.74, .64, .52))
    if 'points' in on_it:                       # rottweiler's tan: cheeks, brows, chest patches, legs, under the tail
        e = .02 * mid
        lay(ss(.700, .672, z + e) * ss(-.325, -.350, y) * ss(.018, .032, x + e * .6), tan); lay(ss(.0085, .0060, np.hypot(x - .029, (z - .7425) * 1.1)), tan)
        lay(ss(.034, .024, np.hypot(x - .050, (z - .455) * .9) + e * .5) * ss(-.20, -.24, y), tan)
        leg = ss(.415, .400, y); lay(ss(.215, .150, z + e) * leg, tan); lay(ss(.30, .20, z + e) * ss(.095, .075, x) * leg, tan); lay(ss(.035, .02, x) * ss(.25, .28, y) * ss(.44, .41, z) * ss(.30, .33, z), tan)
        for a in (-.004, .006, -.013): lay(ss(.022, .008, z) * ss(.0022, .0008, np.abs(((x - .1) - a))) * .7, C(.05, .04, .04))   # pencilled toes
    edge = .035 * big + .014 * mid
    if 'chest' in on_it: lay(ss(.052, .034, x + edge * .8) * ss(-.185, -.215, y + edge) * ss(.27, .32, z) * ss(.58, .53, z + edge) * on_it['chest'], white)
    if 'toes' in on_it: lay(ss(.085, .060, z + edge) * on_it['toes'], white)
    if 'collar' in on_it: lay(ss(.050, .036, np.abs(y + .232 - (z - .60) * .75) + edge) * ss(.40, .46, z) * on_it['collar'], white)
    if 'blaze' in on_it: lay(ss(.016, .010, x + edge * .35 - .010 * ss(-.40, -.45, y)) * ss(-.31, -.34, y) * ss(.655, .672, z) * on_it['blaze'], white)
    if 'mask' in on_it: lay(ss(-.355, -.395, y + edge * .4) * on_it['mask'], C(.085, .072, .066)); lay(ss(.775, .84, z) * .6 * on_it['mask'], C(.10, .085, .078))
    c *= detail[..., None]
    # nose, lips and the rims of the eyes stay dark
    line = .6215 + (y + .4417) * .24; lay(ss(.0075, .0025, np.abs(z - line)) * ss(-.370, -.385, y) * .85, C(.075, .062, .060))
    lay(ss(-.4775, -.4815, y) * ss(.640, .650, z), C(.060, .054, .054) * detail[..., None]); lay(ss(.0185, .0135, eye) * .8, C(.060, .050, .046))
    return c

def main():
    which, src, big, small, out = sys.argv[sys.argv.index('--') + 1:][:5]; P = lambda d, n: os.path.join(d, 'mat_001_%s.png' % n)
    bpy.ops.wm.open_mainfile(filepath=src, use_scripts=False); pos, on = where(bpy.data.objects[BD.BREEDS['german_shepherd']['mesh']]); print('ON', on.mean())
    base = read(P(big, 'BaseColor'))[..., :3]; L = base @ C(.3, .59, .11); soft = blur(L, on, 9)
    detail = np.clip(1 + (L / np.maximum(soft, .03) - 1) * .34, .72, 1.25); eye = np.linalg.norm(np.stack([np.abs(pos[..., 0]) - .041, pos[..., 1] + .373, pos[..., 2] - .7206], -1), axis=-1); keep = ss(.0128, .0098, eye) * on
    nrm = read(P(small, 'Normal'))[..., :3]; r = read(P(small, 'Roughness'))[..., 0]; ao = read(P(small, 'Ambient_Occlusion'))[..., 0]; flat = C(.5, .5, 1)
    k2 = keep[::N // nrm.shape[0], ::N // nrm.shape[1]][..., None]
    for breed in (COATS if which == 'all' else [which]):
        d = os.path.join(out, breed); os.makedirs(d, exist_ok=True); calm = .75 if breed == 'malinois' else .38
        for name, (col, on_it) in COATS[breed].items():
            c = paint(col, on_it, pos, L, detail, keep, eye); c = c * (1 - keep[..., None]) + base * keep[..., None]; c = np.where(on[..., None], c, col); write(c, os.path.join(d, '%s_%s.jpg' % (breed, name)))
        write(flat + (nrm - flat) * (calm + (1 - calm) * k2), os.path.join(d, breed + '_normal.jpg'), q=94)
        sm_ = 1 - r; sm_ = sm_ * (1 - k2[..., 0]) * 1.12 + .10 * (1 - k2[..., 0]) * (breed != 'malinois') + sm_ * k2[..., 0]
        write(np.stack([np.zeros_like(r), .35 + .65 * ao, np.zeros_like(r), sm_], 2), os.path.join(d, breed + '_surface.png'), 'PNG'); print('COATS', breed)
main()
