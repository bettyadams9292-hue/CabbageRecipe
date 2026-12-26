"""Blender: a dog's 4K coat, hair by hair. Reads the skin saved by build.py, works out which way the hair lies on every bit of
the dog and how long it is, draws the hairs along it, and paints each colour the breed comes in.
  blender -b --python coat.py -- <breed> <folder of maps the shepherd came with> <folder with <breed>.blend> <out folder> [size]
Writes <breed>_<coat>.jpg, _normal.jpg, _surface.png (G shade, A shine) and _fur.png (RG the way it lies, B its length)."""
import bpy, sys, os, math, json, numpy as np
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Vector
F = np.float32
def C(*a): return np.array(a, F)
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return (t * t * (3 - 2 * t)).astype(F)
def unit(a): return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)

def read(im):
    w, h = im.size; a = np.empty(w * h * 4, F); im.pixels.foreach_get(a); return a.reshape(h, w, 4)
def load(path): im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'; return read(im)
def write(a, path, q=90):
    h, w = a.shape[:2]; png = path.endswith('.png'); im = bpy.data.images.new('o', w, h, alpha=png and a.shape[2] == 4); im.colorspace_settings.name = 'Non-Color'
    if a.shape[2] == 3: a = np.concatenate([a, np.ones((h, w, 1), F)], 2)
    im.pixels.foreach_set(np.clip(a, 0, 1).astype(F).ravel()); im.file_format = 'PNG' if png else 'JPEG'; im.save(filepath=path, quality=q); bpy.data.images.remove(im)

class Noise:
    def __init__(self, seed): self.g = np.random.default_rng(seed).random((32, 32, 32)).astype(F)
    def __call__(self, p, f):
        q = p * f; i = np.floor(q).astype(np.int32); t = (q - i).astype(F); t = t * t * (3 - 2 * t); out = 0
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1): out = out + self.g[(i[:, 0] + dx) & 31, (i[:, 1] + dy) & 31, (i[:, 2] + dz) & 31] * np.abs(1 - dx - t[:, 0]) * np.abs(1 - dy - t[:, 1]) * np.abs(1 - dz - t[:, 2])
        return out.astype(F)

def nearest_cell(p, f, seed):
    """Distance to the nearest of a scatter of points, in cells: pebbled skin."""
    q = p * f; i = np.floor(q).astype(np.int32); r = np.random.default_rng(seed).random((32, 32, 32, 3)).astype(F); best = np.full(len(p), 9, F)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                c = i + np.array([dx, dy, dz]); g = c + r[c[:, 0] & 31, c[:, 1] & 31, c[:, 2] & 31]; best = np.minimum(best, np.linalg.norm(q - g, axis=1))
    return best

# How long the hair is, in millimetres: body, neck, head, muzzle, legs, tail, the backs of the thighs; and how flat it lies (0..1).
FUR = {
    'german_shepherd': dict(body=14, neck=24, head=6, muzzle=2, legs=4, tail=26, breech=24, flat=.72),
    'malinois': dict(body=9, neck=14, head=4, muzzle=1.6, legs=3, tail=13, breech=14, flat=.78),
    'rottweiler': dict(body=7, neck=9, head=3.5, muzzle=1.6, legs=3, tail=7, breech=9, flat=.82),
    'cane_corso': dict(body=3.6, neck=4, head=2.2, muzzle=1.2, legs=2.2, tail=3, breech=3.6, flat=.86),
    'pit_bull': dict(body=3.2, neck=3.4, head=2, muzzle=1.1, legs=2, tail=2.6, breech=3, flat=.86),
    'xl_bully': dict(body=3.4, neck=3.6, head=2.1, muzzle=1.1, legs=2, tail=2.6, breech=3.2, flat=.86),
    'staffie': dict(body=3.4, neck=3.6, head=2.1, muzzle=1.1, legs=2, tail=2.8, breech=3.2, flat=.86),
}

class Skin:
    """Everything known about the dog at every texel that's on it."""
    def __init__(self, breed, blend, N):
        bpy.ops.wm.open_mainfile(filepath=blend, use_scripts=False); self.breed, self.N = breed, N; o = self.o = bpy.data.objects[breed]; me = o.data; sk = bpy.data.objects['Dog']; self.info = I = json.loads(o['skin'])
        k = I['k']; V = np.empty(len(me.vertices) * 3, F); me.vertices.foreach_get('co', V); V = V.reshape(-1, 3); Nn = np.empty(len(me.vertices) * 3, F); me.vertices.foreach_get('normal', Nn); Nn = Nn.reshape(-1, 3)
        coat = me.materials.find('Coat'); me.calc_loop_triangles(); L = len(me.loop_triangles); tv = np.empty(L * 3, np.int32); me.loop_triangles.foreach_get('vertices', tv); tl = np.empty(L * 3, np.int32); me.loop_triangles.foreach_get('loops', tl); tm = np.empty(L, np.int32); me.loop_triangles.foreach_get('material_index', tm)
        sel = tm == coat; tv, tl = tv.reshape(-1, 3)[sel], tl.reshape(-1, 3)[sel]
        def uvs(n): a = np.empty(len(me.loops) * 2, F); me.uv_layers[n].data.foreach_get('uv', a); return a.reshape(-1, 2)[tl]
        U, Uo = uvs('UVMap'), uvs('Old')
        # --- the way the hair lies, and its length, at each corner of the mesh
        B = {b.name: (np.array(b.head_local, F), np.array(b.tail_local, F)) for b in sk.data.bones}; names = [g.name for g in o.vertex_groups]; nose = np.array(I['nose'], F); f = FUR[breed]
        d, ln, wt = np.zeros_like(V), np.zeros(len(V), F), np.zeros(len(V), F); self.w = {}
        hy = B['head'][0]
        for v in me.vertices:
            p = V[v.index]; s = 1 if p[0] > 0 else -1
            for g in v.groups:
                n = names[g.group]; w = g.weight
                if w < .01: continue
                b = B[n]; ax = b[1] - b[0]; ax = ax / np.linalg.norm(ax)
                if n in ('head', 'jaw', 'tongue') or n[:3] == 'eye':
                    q = p - nose + C(0, -.01 * k, .004 * k); q = q / np.linalg.norm(q); m = float(ss(I['corner_y'] + .02 * k, I['corner_y'] - .03 * k, p[1])); l = f['muzzle'] * m + f['head'] * (1 - m)
                elif n[:3] == 'ear': q, l = ax, f['head'] * .8
                elif n[:4] == 'neck': q = C(.10 * s * min(1, abs(p[0]) / .04), .82, -.55); l = f['neck']
                elif n[:4] == 'tail': q, l = ax + C(0, 0, -.35), f['tail']
                elif n[:-2] in ('forearm', 'pastern', 'toes', 'shin', 'hock', 'hindpaw'): q, l = ax * .9 + C(0, .30, -.2), f['legs']
                elif n[:-2] == 'upperarm': q, l = C(0, .45, -.9), (f['legs'] + f['body']) / 2
                elif n[:-2] == 'thigh': q = C(0, .40, -.95); a = float(ss(b[0][1] - .02 * k, b[0][1] + .07 * k, p[1])); l = f['body'] * (1 - a) + f['breech'] * a
                else: q, l = C(.05 * s, .93, -.42 if p[2] > B['spine1'][0][2] - .12 * k else -.05), f['body']
                d[v.index] += w * q; ln[v.index] += w * l; wt[v.index] += w
        ln /= np.maximum(wt, 1e-6); E = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', E); E = E.reshape(-1, 2); deg = np.bincount(E.ravel(), minlength=len(V)).astype(F)
        for _ in range(14):
            for a in (d, ln):
                z = np.zeros_like(a); np.add.at(z, E[:, 0], a[E[:, 1]]); np.add.at(z, E[:, 1], a[E[:, 0]]); g = np.maximum(deg, 1); a[:] = a * .5 + z / (g[:, None] if a.ndim > 1 else g) * .5
        # --- which triangle each texel is on, and where in it
        tri = np.full((N, N), -1, np.int32); bu, bv = np.zeros((N, N), F), np.zeros((N, N), F); P = U * N - .5
        lo = np.maximum(0, np.floor(P.min(1) - 1)).astype(int); hi = np.minimum(N, np.ceil(P.max(1) + 1) + 1).astype(int); e1, e2 = P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]; den = e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]
        # Where two bits of it share the same paint (under the tail and the outside of a buttock), the outside one's done last and wins.
        co = np.empty(len(me.vertices) * 3, F); me.vertices.foreach_get('co', co); out = np.abs(co.reshape(-1, 3)[tv][:, :, 0]).mean(1); some = np.nonzero(np.abs(den) > 1e-7)[0]
        for t in some[np.argsort(out[some], kind='stable')]:
            (x0, y0), (x1, y1) = lo[t], hi[t]
            if x1 <= x0 or y1 <= y0: continue
            xs = np.arange(x0, x1, dtype=F) - P[t, 0, 0]; ys = (np.arange(y0, y1, dtype=F) - P[t, 0, 1])[:, None]; u = (xs * e2[t, 1] - ys * e2[t, 0]) / den[t]; v = (e1[t, 0] * ys - e1[t, 1] * xs) / den[t]
            e = 1.0 / max(1.0, abs(den[t]) ** .5); i = (u > -e) & (v > -e) & (u + v < 1 + e); s = (u >= 0) & (v >= 0) & (u + v <= 1); T = tri[y0:y1, x0:x1]; i &= (T < 0) | s; T[i] = t; bu[y0:y1, x0:x1][i] = u[i]; bv[y0:y1, x0:x1][i] = v[i]
        self.on = tri >= 0; self.at = np.nonzero(self.on); T = tri[self.on]; u, v = bu[self.on], bv[self.on]; w = 1 - u - v; W3 = np.stack([w, u, v], 1)
        def lerp(a): a = a[tv[T]]; return np.einsum('ij,ij...->i...', W3, a).astype(F)
        self.pos, self.n = lerp(V), unit(lerp(Nn)); self.len = lerp(ln); q = lerp(d); q = unit(q - self.n * (q * self.n).sum(1, keepdims=True)); self.dir = q
        def frame(U):
            """The way u and v run over the dog, per triangle."""
            a, b = U[:, 1] - U[:, 0], U[:, 2] - U[:, 0]; p, r = V[tv[:, 1]] - V[tv[:, 0]], V[tv[:, 2]] - V[tv[:, 0]]; D = a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]; D = np.where(np.abs(D) < 1e-12, 1e-12, D)[:, None]; return (p * b[:, 1:] - r * a[:, 1:]) / D, (r * a[:, :1] - p * b[:, :1]) / D
        Tu, Tv = frame(U); self.T = unit(Tu)[T]; self.T = unit(self.T - self.n * (self.T * self.n).sum(1, keepdims=True)); bt = Tv[T]; bt = bt - self.n * (bt * self.n).sum(1, keepdims=True); self.Bt = unit(bt - self.T * (bt * self.T).sum(1, keepdims=True))
        # the hair's way across the picture: q = a dP/du + b dP/dv
        g11, g12, g22 = (Tu * Tu).sum(1)[T], (Tu * Tv).sum(1)[T], (Tv * Tv).sum(1)[T]; r1, r2 = (Tu[T] * q).sum(1), (Tv[T] * q).sum(1); D = np.maximum(g11 * g22 - g12 * g12, 1e-12); a, b = (r1 * g22 - r2 * g12) / D, (r2 * g11 - r1 * g12) / D; m = np.maximum(np.hypot(a, b), 1e-9)
        self.flow = np.zeros((N, N, 2), F); self.flow[self.on] = np.stack([a / m, b / m], 1); area = np.linalg.norm(np.cross(Tu, Tv), axis=1)[T]; self.texel = float(np.median(np.sqrt(area)) / N)
        old = np.einsum('ij,ijk->ik', W3, Uo[T]); To, Bo = frame(Uo); self.old, self.oT, self.oB = old, unit(To)[T], unit(Bo)[T]
        # where on it
        ring = lambda n: B[n][0]
        self.k, self.B, self.nose = k, B, nose; self.eye = np.min([np.linalg.norm(self.pos - np.array(e, F), axis=1) for e in I['eyes']], 0)
        gw = {n: np.zeros(len(V), F) for n in ('head', 'ear', 'leg', 'tail', 'jaw')}
        for v_ in me.vertices:
            for g in v_.groups:
                n = names[g.group]; h = 'ear' if n[:3] == 'ear' else 'leg' if n[:-2] in ('forearm', 'pastern', 'toes', 'shin', 'hock', 'hindpaw') else n[:4] if n[:4] in ('head', 'tail') else 'jaw' if n == 'jaw' else None
                if h: gw[h][v_.index] += g.weight
        self.w = {n: lerp(a) for n, a in gw.items()}; self.at_skin = V, Nn
        self.hid = lerp(hidden(o, V, Nn, gw['head'] + gw['jaw'])) if I['open'] else np.zeros(len(self.pos), F)
        print('SKIN', breed, 'texel %.3f mm' % (self.texel * 1000), 'on %.2f' % self.on.mean(), flush=True)

    def full(self, a, fill=0):
        out = np.full((self.N, self.N) + a.shape[1:], fill, F); out[self.on] = a; return out
    def sample(self, im):
        """Another picture, laid out the old way, at every texel."""
        h, w = im.shape[:2]; x, y = np.clip(self.old[:, 0] * w - .5, 0, w - 1.001), np.clip(self.old[:, 1] * h - .5, 0, h - 1.001); i, j = x.astype(int), y.astype(int); s, t = (x - i)[:, None], (y - j)[:, None]
        return (im[j, i] * (1 - s) * (1 - t) + im[j, i + 1] * s * (1 - t) + im[j + 1, i] * (1 - s) * t + im[j + 1, i + 1] * s * t).astype(F)
    def blur(self, a, r):
        """Averaged over the skin only, about r texels out."""
        a = a if a.ndim > 1 else a[:, None]; N = self.N
        def box(x):
            for ax in (0, 1):
                c = np.cumsum(x, ax, dtype=np.float64); c = np.concatenate([np.zeros_like(np.take(c, [0], ax)), c], ax); i = np.arange(N); x = (np.take(c, np.minimum(N, i + r + 1), ax) - np.take(c, np.maximum(0, i - r), ax)).astype(F)
            return x
        k = np.maximum(box(box(self.on.astype(F))), 1e-6)[self.on]; out = np.stack([box(box(self.full(a[:, c])))[self.on] / k for c in range(a.shape[1])], 1); return out if out.shape[1] > 1 else out[:, 0]
    def pad(self, a, n=10):
        """Colour carried a little past the edges of each piece, so none of the background shows at a cut."""
        on = self.on.copy()
        for _ in range(n):
            s, c = np.zeros_like(a), np.zeros(on.shape, F)
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): m = np.roll(on, (dy, dx), (0, 1)); s += np.roll(a, (dy, dx), (0, 1)) * m[..., None]; c += m
            e = ~on & (c > 0); a[e] = s[e] / c[e][:, None]; on |= e
        return a
    def hairs(self, seed, steps, grain=1):
        """Noise drawn out along the way the hair lies: strands. 0..1, evenly spread."""
        N = self.N // grain; g = np.random.default_rng(seed).random((N, N)).astype(F); flow, on = self.flow[::grain, ::grain], self.on[::grain, ::grain]; y0, x0 = np.nonzero(on); out = g[y0, x0] - .5; cnt = np.ones(len(out), F)
        for sgn in (1, -1):
            x, y = x0.astype(F), y0.astype(F); i, j = x0.copy(), y0.copy(); live = np.ones(len(x), bool)
            for s in range(steps):
                f = flow[j, i]; nx, ny = x + f[:, 0] * sgn, y + f[:, 1] * sgn; ni, nj = np.clip(np.rint(nx), 0, N - 1).astype(np.int32), np.clip(np.rint(ny), 0, N - 1).astype(np.int32); ok = live = live & on[nj, ni]              # a hair stops at a cut
                x, y, i, j = np.where(ok, nx, x), np.where(ok, ny, y), np.where(ok, ni, i), np.where(ok, nj, j); out += (g[j, i] - .5) * ok; cnt += ok
        out /= np.sqrt(cnt); q = np.quantile(out[::97], (.02, .98)); out = np.clip((out - q[0]) / (q[1] - q[0]), 0, 1); a = np.zeros((N, N), F); a[on] = out
        if grain > 1: a = np.repeat(np.repeat(a, grain, 0), grain, 1); return self.blur(a[self.on], grain // 2)
        return a[self.on]

from coats import COLOURS
import detail

def main():
    a = sys.argv[sys.argv.index('--') + 1:]; breed, maps, blends, out = a[:4]; N = int(a[4]) if len(a) > 4 else 4096; os.makedirs(out, exist_ok=True)
    s = Skin(breed, os.path.join(blends, breed + '.blend'), N); base_body = s.info['body']; k = s.k
    if base_body == 'german_shepherd': M = lambda n: load(os.path.join(maps, 'mat_001_%s.png' % n)); base, nrm, ao, rough = M('BaseColor')[..., :3], M('Normal')[..., :3], M('Ambient_Occlusion')[..., :1], M('Roughness')[..., :1]
    else:
        bpy.ops.import_scene.gltf(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), 'bodies', base_body + '.glb')); I = {i.name.split('.')[0]: i for i in bpy.data.images}
        for i in I.values(): i.colorspace_settings.name = 'Non-Color'
        base, nrm = read(I['diffuse'])[..., :3], read(I['normal'])[..., :3]; orm = read(I['orm']); ao, rough = orm[..., :1], orm[..., 1:2]
    base, nrm, ao, rough = (s.sample(x) for x in (base, nrm, ao, rough)); r = max(2, round(.0035 * k / s.texel)); own = s.blur(base, r) if base_body != 'german_shepherd' else base; ao = s.blur(ao, max(1, r // 2))
    # the shape in its old normal map, turned to the new layout (softened: the knitted look goes with it)
    n0 = nrm * 2 - 1; world = unit(s.oT * n0[:, :1] + s.oB * n0[:, 1:2] + s.n * np.maximum(n0[:, 2:], .1)); shape = np.stack([(world * s.T).sum(1), (world * s.Bt).sum(1)], 1)
    if base_body != 'german_shepherd': shape = s.blur(shape, max(2, r // 2))
    else: shape *= .6
    # hair: fine strands, and the locks they fall in
    mm = .001 / s.texel; hair = s.hairs(1, int(np.clip(4.5 * mm, 8, 22))); lock = s.hairs(2, int(np.clip(3.2 * mm, 6, 14)), 4); print('HAIR', breed, flush=True)
    p = s.pos; head = np.clip(s.w['head'] + s.w['jaw'], 0, 1); nz = Noise(3); I = s.info
    q = (p - s.nose - C(0, .009, -.001) * k) / ((C(.0205, .0160, .0150) if s.info['open'] else C(.0235, .0185, .0175)) * k); leather = ss(1.0, .88, np.linalg.norm(q, axis=1)) * ss(.5, .9, head); hole = detail.dip(p[:, 0], p[:, 2] - s.nose[2] + .001 * k, k) * leather if s.info['open'] else 0 * leather
    lipz = np.array(I['lip'], F); lip = s.lip = ss(.0050 * k, .0015 * k, dist_to(p, lipz)) if len(lipz) else np.zeros(len(p), F)
    pads = ss(.010 * k, .004 * k, p[:, 2]) * ss(-.45, -.8, s.n[:, 2]); rim = ss(.0145 * k, .0118 * k, s.eye) if s.info['open'] else ss(.0165 * k, .0125 * k, s.eye); gob = s.gob = mouth_inside(s, own)
    inner = s.inner = s.w['ear'] * ss(.15, .5, -s.n[:, 1] * .8 + np.sign(p[:, 0]) * s.n[:, 0] * 0) * ss(.6, .95, s.w['ear'])
    bare = np.clip(np.maximum.reduce([leather, lip, pads, ss(.0145 * k, .0118 * k, s.eye), gob]), 0, 1); s.leather, s.pads, s.rim = leather, pads, rim
    ln = s.len * (1 - bare) * (1 - .55 * inner) * (1 - .6 * ss(.030 * k, .015 * k, s.eye)) * (1 - .5 * ss(.040 * k, .020 * k, np.linalg.norm(p - s.nose, axis=1))) * ss(.0, .035 * k, p[:, 2] + .012 * k); ln = np.maximum(ln, 0); s.ln = ln; top = float(FUR[breed]['tail'] if FUR[breed]['tail'] > FUR[breed]['neck'] else FUR[breed]['neck'])
    # the height of the surface, for its bumps: hair where there's hair, pebbles on the nose and pads
    peb = nearest_cell(p, 1 / (.0017 * k), 5) if True else 0; big = np.clip(s.len / 14, .25, 1); furry = 1 - bare
    H = (hair * .62 + lock * (.35 + .75 * big)) * furry + (1 - np.clip(peb, 0, 1)) * .9 * np.maximum(leather, pads) + .25 * nz(p, 900 / k) * np.maximum(lip, gob * .4)
    G = s.full(H); fill = s.on
    def slope(ax): a, b = np.roll(G, -1, ax), np.roll(G, 1, ax); ma, mb = np.roll(fill, -1, ax), np.roll(fill, 1, ax); return (np.where(ma, a, G) - np.where(mb, b, G))[s.on] * .5
    amp = (.75 + .5 * big) * furry + 1.1 * (1 - furry); nx, ny = shape[:, 0] - slope(1) * amp, shape[:, 1] - slope(0) * amp; n = unit(np.stack([nx, ny, np.ones_like(nx)], 1)); flat = np.array([.5, .5, 1], F)
    im = np.broadcast_to(flat, (N, N, 3)).copy(); im[s.on] = n * .5 + .5; write(s.pad(im, 6), os.path.join(out, breed + '_normal.jpg'), 92)
    smooth = np.clip((.20 + .22 * hair + .10 * lock) * (1.15 - .45 * big) * furry + leather * .62 * (1 - hole) + lip * .55 + gob * .30 + pads * .25, 0, .9); occ = np.clip(.35 + .65 * ao[:, 0], 0, 1) * (.80 + .20 * hair * furry + .20 * (1 - furry)) if ao.ndim > 1 else np.clip(.35 + .65 * ao, 0, 1) * (.80 + .20 * hair * furry + .20 * (1 - furry))
    im = np.zeros((N, N, 4), F); im[..., 1] = 1; im[..., 3] = .3; im[s.on] = np.stack([0 * occ, occ, 0 * occ, smooth], 1); im = s.pad(im, 6); write(im.reshape(N // 2, 2, N // 2, 2, 4).mean((1, 3)), os.path.join(out, breed + '_surface.png'))
    im = np.zeros((N, N, 3), F); im[..., :2] = .5; im[s.on] = np.stack([(s.dir * s.T).sum(1) * .5 + .5, (s.dir * s.Bt).sum(1) * .5 + .5, ln / top], 1); im = s.pad(im, 12); write(im.reshape(N // 4, 4, N // 4, 4, 3).mean((1, 3)), os.path.join(out, breed + '_fur.png'))
    json.dump(dict(longest=round(top / 1000, 4), flat=FUR[breed]['flat'], texel=round(s.texel * 1000, 4)), open(os.path.join(out, breed + '_fur_about.json'), 'w'))
    s.hair, s.lock, s.furry = hair, lock, furry; L = own @ C(.3, .59, .11); s.nostril = np.clip((L / max(1e-3, float(np.median(L[leather > .6])))) ** 1.3, .15, 1.35) if (leather > .6).any() else np.ones(len(L), F); s.nostril = s.nostril * (1 - .90 * np.clip(hole * 1.3, 0, 1))
    for name, paint in COLOURS[breed].items():
        c = paint(s, own, base).astype(F); mean = np.median(c[::101], 0); im = np.broadcast_to(mean, (N, N, 3)).astype(F).copy(); im[s.on] = c; write(s.pad(im, 10), os.path.join(out, '%s_%s.jpg' % (breed, name)), 88); print('COAT', breed, name, flush=True)

def hidden(o, V, Nn, head):
    """1 where hardly anything outside can be seen from the skin (behind the lips), 0 out in the open."""
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    me = o.data; w = me.materials.find('Whisker'); t = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons if p.material_index != w]); out = np.zeros(len(V), F)
    i = np.arange(40); z = 1 - (i + .5) / 20; a = i * 2.39996; D = np.stack([np.sqrt(1 - z * z) * np.cos(a), np.sqrt(1 - z * z) * np.sin(a), z], 1)
    for v in np.nonzero(head > .5)[0]:
        n = Nn[v]; at = Vector(V[v] + n * .0006); up = D[D @ n > .15]; out[v] = np.mean([t.ray_cast(at, Vector(d), .25)[0] is not None for d in up])
    return ss(.72, .90, out)

def dist_to(p, pts):
    best = np.full(len(p), 9, F); near = np.nonzero((p > pts.min(0) - .02).all(1) & (p < pts.max(0) + .02).all(1))[0]; q = p[near]; b = np.full(len(near), 9, F)
    for a, c in zip(pts[:-1], pts[1:]):
        d = c - a; t = np.clip(((q - a) @ d) / max(1e-12, d @ d), 0, 1); b = np.minimum(b, np.linalg.norm(q - a - t[:, None] * d, axis=1))
    best[near] = b; return best

def mouth_inside(s, own):
    """The bull breeds' own mouths are part of the skin: told by their colour and by being between the lips."""
    if not s.info['open']: return np.zeros(len(s.pos), F)
    I, p, k = s.info, s.pos, s.k; red = own[:, 0] - own[:, 1:].mean(1); box = ss(I['corner_y'] + .030 * k, I['corner_y'] + .012 * k, p[:, 1]) * ss(.55, .8, s.w['head'] + s.w['jaw']); line = I['line_z'] + (p[:, 1] - I['line_y']) * I['slope']
    near = ss(.030 * k, .016 * k, np.abs(p[:, 2] - line - .004 * k)); inward = ss(.25, -.1, (s.n * unit(p - np.array([0, I['corner_y'] + .02 * k, I['line_z']], F))).sum(1)); gob = np.maximum(inward, ss(.09, .17, red)) * near * box
    # and all that's out of sight behind the lips, right up to the palate
    back = ss(I['corner_y'] + .050 * k, I['corner_y'] + .035 * k, p[:, 1]) * ss(.060 * k, .050 * k, np.abs(p[:, 2] - line)) * ss(.022 * k, .030 * k, s.eye) * ss(.020 * k, .026 * k, np.linalg.norm(p - s.nose, axis=1))
    return np.clip(np.maximum(gob, s.hid * back), 0, 1)

if __name__ == '__main__': main()
