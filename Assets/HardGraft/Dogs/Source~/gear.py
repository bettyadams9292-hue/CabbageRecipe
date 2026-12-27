"""Blender: what collars, harnesses and leads are made of. blender -b --python gear.py -- <out folder>
web (10 cm along x the strap's width): woven nylon with a stitched line down each edge; pad: air mesh, 6 cm; each a grey
picture the strap's colour is multiplied by, and a normal map."""
import bpy, sys, os
import numpy as np
out = sys.argv[sys.argv.index('--') + 1]; N = 2048; F = np.float32; rng = np.random.default_rng(3)
def save(name, a, fmt='JPEG'):
    h, w = a.shape[:2]; im = bpy.data.images.new(name, w, h); im.colorspace_settings.name = 'Non-Color'; p = np.ones((h, w, 4), F); p[..., :3] = a if a.ndim == 3 else a[..., None]
    im.pixels.foreach_set(np.clip(p, 0, 1).ravel()); im.file_format = fmt; im.filepath_raw = os.path.join(out, name); s = bpy.context.scene; s.render.image_settings.quality = 93; im.save(quality=93)
def normal(h, sx, sy):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * sx; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * sy; n = np.stack([-dx, -dy, np.ones_like(h)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True) * .5 + .5
def noise(n):
    a = rng.random((n, n), F); i = np.linspace(0, n, N, endpoint=False); k = i.astype(int); f = (i - k).astype(F); f = f * f * (3 - 2 * f); k2 = (k + 1) % n
    r = a[k] * (1 - f)[:, None] + a[k2] * f[:, None]; return r[:, k] * (1 - f) + r[:, k2] * f
u, v = np.meshgrid(np.arange(N, dtype=F) / N, np.arange(N, dtype=F) / N)          # u along, v across
# Webbing: cords running along it, each going over two and under two of the cross threads, a step on from its neighbour.
W, L = 26, 64; c = np.floor(v * W); x = v * W - c - .5; ph = (u * L + c * 1.0) % 4 / 4; over = .5 + .5 * np.cos((ph - .5) * 2 * np.pi)
cord = np.sqrt(np.clip(1 - (x * 2) ** 2, 0, 1)); h = cord * (.45 + .55 * over)
tw = .5 + .5 * np.sin(2 * np.pi * (u * L * 3 + x * 2.2)); h += .10 * tw * cord
tone = .70 + .30 * h + .05 * (noise(256) - .5) + .06 * (rng.random(W)[c.astype(int)] - .5)
# Two rows of stitches: a thicker thread, dipping in and out every 3.1 mm.
for y0 in (.13, .87):
    n = 32; p = (u * n) % 1; d = (v - y0) / .017; inn = np.clip((.40 - abs(p - .5)) * 14, 0, 1); r = np.sqrt(np.clip(1 - d * d, 0, 1)) * inn; pull = np.exp(-(d / 2.2) ** 2) * .55
    h = np.where(r > .05, .75 + .75 * r + .06 * np.sin(2 * np.pi * (p * 9 + d)), h * (1 - pull)); tone = np.where(r > .05, 1.02 + .18 * r, tone * (1 - .35 * pull))
tone *= .92 + .12 * noise(9)
save('web.jpg', tone / 1.25); save('web_normal.jpg', normal(h, 5.0 * N / 2048, 5.0 * N / 2048))
# Air mesh: rows of little holes, a step on each row.
n = 26; rr = np.floor(v * n); q = (u * n + .5 * (rr % 2)) % 1 - .5; y = v * n - rr - .5; d = np.sqrt((q * 1.0) ** 2 + (y * 1.15) ** 2); hole = 1 / (1 + np.exp((d - .27) * 40)); fib = .5 + .5 * np.sin(2 * np.pi * (u + v) * n * 7)
h = 1 - hole + .10 * fib * (1 - hole); save('pad.jpg', (.80 + .1 * fib) * (1 - .75 * hole) * (.93 + .14 * noise(12))); save('pad_normal.jpg', normal(h, 6, 6))
# Leather, 10 cm along by about 3 cm across: pebbled grain with creases, burnished edges, two rows of waxed stitches sunk in a groove, scuffs along the high parts.
X, Y = u * 100, v * 31                                                               # millimetres
def cells(s, seed):
    """The nearest and next nearest of a scatter of points: grain is the ridge between them. Joins up end to end."""
    g = np.random.default_rng(seed); nx, ny = int(round(100 / s)), int(np.ceil(31 / s)) + 1; pt = g.random((ny + 2, nx, 2)).astype(F); fx, fy = X / 100 * nx, Y / s; ix, iy = np.floor(fx).astype(int), np.floor(fy).astype(int); a = np.full(fx.shape, 9, F); b = a.copy()
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            q = pt[np.clip(iy + j + 1, 0, ny + 1), (ix + i) % nx]; d = np.hypot(ix + i + q[..., 0] - fx, iy + j + q[..., 1] - fy).astype(F); b = np.where(d < a, a, np.minimum(b, d)); a = np.minimum(a, d)
    return a, b
a1, b1 = cells(.85, 11); a2, b2 = cells(2.6, 12); grain = np.clip((b1 - a1) * 2.6, 0, 1) ** .7; fold = np.clip((b2 - a2) * 5, 0, 1) ** .5
rough = noise(300); h = .30 * grain + .16 * fold + .05 * rough; edge = np.clip(np.minimum(Y, 31 - Y) / 1.6, 0, 1); h *= .35 + .65 * edge; wear = np.clip((noise(14) - .52) * 3, 0, 1) * np.clip(noise(90) * 1.6 - .4, 0, 1)
tone = .60 + .16 * grain + .08 * fold + .10 * (noise(7) - .5) + .05 * (rough - .5); tone = tone * (.55 + .45 * edge ** .6) + .16 * wear * edge
for y0 in (3.2, 27.8):
    n = 28; p = (u * n) % 1; d = (Y - y0) / .52; groove = np.exp(-(d / 1.7) ** 2); inn = np.clip((.41 - abs(p - .5)) * 12, 0, 1); r = np.sqrt(np.clip(1 - (d - .25 * (p - .5)) ** 2, 0, 1)) * inn; hole = np.exp(-((np.minimum(p, 1 - p) * 100 / n / .45) ** 2) - (d / .9) ** 2)
    h = np.where(r > .05, .42 + .38 * r + .05 * np.sin(2 * np.pi * (p * 7 + d)), h - .30 * groove - .4 * hole); tone = np.where(r > .05, 1.0 + .16 * r, tone * (1 - .38 * groove) * (1 - .6 * hole))
save('leather.jpg', tone / 1.25); save('leather_normal.jpg', normal(h, 6.0, 1.9))
# Metal: fine scratches, in the smoothness (alpha) of a metallic map.
sc = noise(6) * .10 + noise(300) * .06; a = np.ones((1024, 1024, 4), F); k = np.zeros((1024, 1024), F)
for _ in range(900):
    x0, y0, an, l = rng.random() * 1024, rng.random() * 1024, rng.random() * 6.28, 20 + rng.random() * 160; t = np.arange(l); k[(y0 + np.sin(an) * t).astype(int) % 1024, (x0 + np.cos(an) * t).astype(int) % 1024] += rng.random() * .35
a[..., 3] = np.clip(1 - sc[::2, ::2] - k, .25, 1); im = bpy.data.images.new('m', 1024, 1024, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(a.ravel()); im.file_format = 'PNG'; im.filepath_raw = os.path.join(out, 'metal.png'); im.save()
