"""Blender: a breed's textures and its coat colours.
  blender -b --python coats.py -- <breed> <source .blend> <folder of its 2048 maps> <folder of its 1024 maps> <out folder>"""
import bpy, sys, os, numpy as np
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Vector
import build as BD

def read(path, raw=True):
    im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'
    w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(h, w, 4)
def write(a, path, fmt='JPEG', q=91):
    h, w = a.shape[:2]; im = bpy.data.images.new('o', w, h, alpha=fmt == 'PNG'); im.colorspace_settings.name = 'Non-Color'
    if a.shape[2] == 3: a = np.concatenate([a, np.ones((h, w, 1), np.float32)], 2)
    im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); im.file_format = fmt; im.filepath_raw = path
    im.save(filepath=path, quality=q); bpy.data.images.remove(im)

def keep_mask(breed, src, size, spots):
    """The eyes: 1 where the coat's colour mustn't touch."""
    bpy.ops.wm.open_mainfile(filepath=src, use_scripts=False)
    o = bpy.data.objects[BD.BREEDS[breed]['mesh']]; me = o.data; me.calc_loop_triangles(); uv = me.uv_layers.active.data
    m = np.zeros((size, size), np.float32)
    for t in me.loop_triangles:
        P = [me.vertices[i].co for i in t.vertices]; c = sum(P, Vector()) / 3
        for at, r in spots:
            if (c - at).length > r * 3: continue
            U = np.array([uv[l].uv[:] for l in t.loops]) * size; lo = np.floor(U.min(0)).astype(int); hi = np.ceil(U.max(0)).astype(int) + 1
            xs, ys = np.meshgrid(np.arange(max(0, lo[0]), min(size, hi[0])), np.arange(max(0, lo[1]), min(size, hi[1])))
            a, b, d = U; den = (b[1] - d[1]) * (a[0] - d[0]) + (d[0] - b[0]) * (a[1] - d[1])
            if abs(den) < 1e-9 or not xs.size: continue
            u = ((b[1] - d[1]) * (xs - d[0]) + (d[0] - b[0]) * (ys - d[1])) / den; v = ((d[1] - a[1]) * (xs - d[0]) + (a[0] - d[0]) * (ys - d[1])) / den; w = 1 - u - v
            ins = (u > -.03) & (v > -.03) & (w > -.03)
            pos = u[..., None] * np.array(P[0]) + v[..., None] * np.array(P[1]) + w[..., None] * np.array(P[2])
            k = np.clip((r - np.linalg.norm(pos - np.array(at), axis=-1)) / (r * .3), 0, 1) * ins
            m[ys, xs] = np.maximum(m[ys, xs], k)
    return m

def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def german_shepherd(rgb, keep):
    L = rgb @ np.array([.3, .59, .11], np.float32); mx, mn = rgb.max(2), rgb.min(2); sat = (mx - mn) / (mx + 1e-4)
    tan = ss(.30, .55, sat) * ss(.12, .30, L)                       # the brown parts
    hold = lambda c: rgb * keep[..., None] + c * (1 - keep[..., None])
    g = L[..., None]
    black = np.concatenate([g * .94, g * .97, g * 1.03], 2) ** 1.05 * .40 * (1 - .32 * tan[..., None]) + .008
    red = rgb * (1 - tan[..., None]) + (rgb * np.array([.96, .74, .55], np.float32)) * tan[..., None]
    grey = np.concatenate([g * 1.06, g * .97, g * .86], 2)
    # sable: greyer, with the dark hair tips running all through it
    n = np.random.default_rng(4).random(L.shape).astype(np.float32); streak = np.abs(L - np.roll(L, 3, 0)) * 9
    dark = (1 - .20 * tan * np.clip(streak + n * .35, 0, 1))[..., None]
    saddle = ((1 - ss(.10, .30, L)) * (1 - tan))[..., None]
    sable = (rgb * .45 + grey * .55) * dark * (1 - saddle) + (rgb * 1.55 + np.array([.045, .038, .028], np.float32)) * saddle
    return dict(black_tan=rgb, sable=hold(sable), black=hold(black), dark_red=hold(red))

SPOTS = {'german_shepherd': [(Vector((s * .041, -.373, .7206)), .0125) for s in (1, -1)]}

def main():
    breed, src, big, small, out = sys.argv[sys.argv.index('--') + 1:][:5]
    P = lambda d, n: os.path.join(d, 'mat_001_%s.png' % n)
    base = read(P(big, 'BaseColor'))[..., :3]; keep = keep_mask(breed, src, base.shape[0], SPOTS[breed]); print('KEEP', float(keep.sum()))
    for n, c in globals()[breed](base, keep).items(): write(c, os.path.join(out, '%s_%s.jpg' % (breed, n)))
    r = read(P(small, 'Roughness'))[..., 0]; ao = read(P(small, 'Ambient_Occlusion'))[..., 0]
    write(np.stack([np.zeros_like(r), ao, np.zeros_like(r), 1 - r], 2), os.path.join(out, breed + '_surface.png'), 'PNG')   # URP: G occlusion, A smoothness
    write(read(P(small, 'Normal'))[..., :3], os.path.join(out, breed + '_normal.jpg'), q=96)
    print('COATS', breed)
main()
