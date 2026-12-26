#!/usr/bin/env python3
"""Netro's surfaces, drawn from noise so they tile: Assets/HardGraft/Streetscape/Netro/Textures/<name>_a.png (colour), _n.png (relief), _m.png (R metal, G shade, A shine).
Hard Graft > Town > Make Netro materials turns them into Resources/Netro/<name>.mat. Real sizes: a tactile slab is 400 mm, a coping stone 900 mm, a wall tile 150 x 75 mm."""
import numpy as np, os, sys
from PIL import Image
from scipy.ndimage import gaussian_filter as G
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/HardGraft/Streetscape/Netro/Textures/')
rng = np.random.default_rng(7)
def noise(S, cells, seed=0, oct=4, fall=.5, ax=1.0):
    """Tiling noise, 0 to 1; ax stretches it along x."""
    r = np.random.default_rng(1000 + seed); o = np.zeros((S, S), np.float32); a = 1
    for k in range(oct): n = r.standard_normal((S, S)).astype(np.float32); s = S / cells / 2 ** k / 2.2; n = G(n, (s, s * ax), mode='wrap'); o += a * n / (n.std() + 1e-9); a *= fall
    o /= o.std(); return np.clip(o * .18 + .5, 0, 1)
def cells(S, n, seed, jit=1.0, squash=1.0):
    """Tiling Voronoi: distance to the nearest and second nearest points, and which."""
    r = np.random.default_rng(seed); y, x = np.mgrid[0:S, 0:S].astype(np.float32) / S * n; ix, iy = x.astype(int), y.astype(int); px = r.random((n, n)) * jit + (1 - jit) / 2; py = r.random((n, n)) * jit + (1 - jit) / 2; d1 = np.full((S, S), 9., np.float32); d2 = d1.copy(); who = np.zeros((S, S), int)
    for j in range(-2, 3):
        for i in range(-2, 3): cx, cy = (ix + i) % n, (iy + j) % n; d = np.hypot((ix + i + px[cy, cx] - x), (iy + j + py[cy, cx] - y) * squash).astype(np.float32); w = cy * n + cx; near = d < d1; d2 = np.where(near, d1, np.minimum(d2, d)); who = np.where(near, w, who); d1 = np.where(near, d, d1)
    return d1, d2, who
S1 = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def grid(S): y, x = np.mgrid[0:S, 0:S].astype(np.float32); return (x + .5) / S, 1 - (y + .5) / S   # u right, v up
def save(name, col, h, metal, shine, tile, bump, ao=None):
    """h in millimetres, tile in metres: the relief comes out at its true slope times bump."""
    S = h.shape[0]; k = bump / 1000 / (tile / S); dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2 * k; dy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) / 2 * k; n = np.dstack([-dx, dy * -1, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    if ao is None: ao = np.clip(1 + (h - G(h, S / 60, mode='wrap')) / (h.std() * 6 + 1e-6), .55, 1)
    one = np.ones((S, S), np.float32); im = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
    Image.fromarray(im(col if col.ndim == 3 else np.dstack([col] * 3))).save(OUT + name + '_a.png'); Image.fromarray(im(n * .5 + .5)).save(OUT + name + '_n.png'); Image.fromarray(np.dstack([im(metal * one), im(ao * one), im(one * 0), im(shine * one)]), 'RGBA').save(OUT + name + '_m.png'); print(name, tile)
def mix(a, b, t): return np.array(a, np.float32) * (1 - t[..., None]) + np.array(b, np.float32) * t[..., None]
def tint(c, g): return np.array(c, np.float32) * g[..., None]

def paint():
    S = 512; u, v = grid(S); peel = noise(S, 60, 1, 2); dirt = noise(S, 4, 2, 5); rub = S1(.55, 1.0, noise(S, 16, 3, 4, ax=3)); save('Paint', .955 - .05 * dirt - .015 * rub, peel * .05, 0, .62 + .06 * peel - .14 * dirt - .06 * rub, 1.0, 1.0, np.ones((S, S)))
def galv():
    S = 512; d1, d2, w = cells(S, 26, 5); g = np.random.default_rng(6).random(26 * 26)[w]; d = noise(S, 4, 7, 5); save('Galv', tint((.60, .62, .63), .80 + .20 * g + .12 * (d - .5)), g * .03, .75, .40 + .16 * g - .12 * d, .6, 1, np.ones((S, S)))
def stainless():
    S = 512; b = noise(S, 90, 8, 3, ax=60); d = noise(S, 5, 9, 4); save('Stainless', tint((.68, .68, .67), .86 + .16 * b), b * .02, .95, .60 + .14 * b - .16 * d, .5, 1, np.ones((S, S)))
def cast():
    # Shuttered concrete: panels 1.8 by 1.2, four tie holes in each, pour lines, rain streaks.
    S = 2048; T = 3.6; u, v = grid(S); X, Y = u * T, v * T; px, py = np.mod(X, 1.8), np.mod(Y, 1.2); e = np.minimum(np.minimum(px, 1.8 - px), np.minimum(py, 1.2 - py)); joint = 1 - S1(.003, .011, e); tone = np.random.default_rng(12).random((3, 2))[(Y / 1.2).astype(int) % 3, (X / 1.8).astype(int) % 2]
    hx = np.minimum(abs(px - .35), abs(px - 1.45)); hy = np.minimum(abs(py - .3), abs(py - .9)); hole = np.hypot(hx, hy); pit = 1 - S1(.017, .022, hole); d1, _, w = cells(S, 90, 13); keep = np.random.default_rng(14).random(8100)[w]; bug = (1 - S1(.10, .22, d1)) * (keep > .86); fine = noise(S, 130, 15, 3); cloud = noise(S, 5, 16, 5); streak = noise(S, 26, 17, 3); streak = G(streak, (S / 12, 1), mode='wrap'); streak = np.clip((streak - streak.mean()) / streak.std() * .2 + .5, 0, 1)
    drip = np.zeros((S, S), np.float32)
    g = .90 + .10 * (fine - .5) + .16 * (cloud - .5) + .16 * (streak - .5) + .08 * (tone - .5) - .20 * joint - .38 * pit - .22 * bug; save('Cast', mix((.63, .615, .58), (.55, .555, .52), S1(.55, .85, streak)) * g[..., None], -6 * joint - 14 * pit - 2.5 * bug + .5 * fine + .8 * tone, 0, .20 + .10 * cloud, T, .8, np.clip(1 - .5 * joint - .6 * pit, .4, 1))
def precast():
    S = 512; f = noise(S, 70, 21, 3); c = noise(S, 5, 22, 5); d1, d2, w = cells(S, 60, 23); a = np.random.default_rng(24).random(3600)[w]; chip = (1 - S1(.22, .34, d1)) * (a > .62); g = .92 + .10 * (f - .5) + .14 * (c - .5) + chip * (.16 * (a - .82) / .2); save('Precast', tint((.66, .645, .61), g), .35 * f + .12 * chip, 0, .22 + .08 * c, .9, 1.2)
def coping():
    # Platform edge units, 900 mm long, with a fine ribbed grip.
    S = 1024; T = .9; u, v = grid(S); X, Y = u * T, v * T; e = np.minimum(X, T - X); joint = 1 - S1(.003, .007, e); rib = np.mod(Y, .025) / .025; rib = S1(.30, .42, abs(rib - .5)); f = noise(S, 110, 31, 3); c = noise(S, 5, 32, 5); wear = S1(.55, .8, noise(S, 7, 33, 5)); g = .96 + .10 * (f - .5) + .13 * (c - .5) - .45 * joint - .05 * rib * (1 - wear); save('Coping', tint((.76, .75, .715), g), -7 * joint - 1.3 * rib * (1 - .5 * wear) + .3 * f, 0, .24 + .06 * c, T, .9)
def tactile():
    # The platform-edge sort: offset rows of flat-topped domes, 22.5 mm across, 66.8 mm apart, on 400 mm buff yellow slabs.
    S = 1024; T = .4; u, v = grid(S); X, Y = u * T, v * T; p = T / 6; row = np.floor(Y / p); cx = np.mod(X + (row % 2) * p / 2, p) - p / 2; cy = np.mod(Y, p) - p / 2; r = np.hypot(cx, cy); dome = 1 - S1(.0095, .0145, r); e = np.minimum(np.minimum(X, T - X), np.minimum(Y, T - Y)); joint = 1 - S1(.0015, .0035, e); f = noise(S, 90, 41, 3); c = noise(S, 3, 42, 5); ring = S1(.008, .014, r) * (1 - S1(.014, .021, r))
    g = .95 + .09 * (f - .5) + .14 * (c - .5) - .20 * ring + .05 * dome - .5 * joint; save('Tactile', mix((.80, .60, .20), (.70, .545, .235), S1(.45, .8, c)) * g[..., None], 5 * dome - 4 * joint + .25 * f, 0, .26 + .14 * dome, T, 1.0, np.clip(1 - .35 * ring - .5 * joint, .4, 1))
def ballast():
    # Crushed granite, 40 to 60 mm, two layers deep.
    S = 1024; T = 1.6; c = np.zeros((S, S, 3), np.float32); h = np.zeros((S, S), np.float32)
    for k, (n, lift) in enumerate(((36, 0.), (30, 16.))):
        d1, d2, w = cells(S, n, 51 + k, 1.0); r = np.random.default_rng(53 + k); q = r.random((n * n, 6)); y, x = np.mgrid[0:S, 0:S].astype(np.float32) / S * n; edge = d2 - d1; body = S1(.02, .16, edge); a = (q[w, 0] - .5) * 2; b = (q[w, 1] - .5) * 2; tilt = a * np.sin(x * 2 * np.pi * 0 + x - np.floor(x)) + b * (y - np.floor(y)); z = body * (12 + 8 * q[w, 2]) + tilt * 7 * body + lift * (q[w, 3] > .45); col = mix((.50, .485, .465), (.36, .335, .315), q[w, 4]); col = np.where((q[w, 5] > .82)[..., None], np.array((.47, .39, .33)), col); show = (z > h); h = np.where(show, z, h); c = np.where(show[..., None], col * (.42 + .58 * body)[..., None], c)
    f = noise(S, 60, 55, 4); h = h + 1.5 * f; low = G(h, 14, mode='wrap'); ao = np.clip(.72 + (h - low) / 26, .30, 1); big = noise(S, 3, 56, 4); c = c * ((.86 + .28 * f) * (.90 + .22 * (big - .5) * 2 * .6) * (.55 + .45 * ao))[..., None] * 1.12; save('Ballast', c, h, 0, .14 + .06 * f, T, .85, ao)
def rust():
    S = 512; a = noise(S, 6, 61, 6); f = noise(S, 70, 62, 3); save('Rust', mix((.245, .150, .105), (.355, .215, .135), a) * (.82 + .36 * f)[..., None], f * .5, 0, .16 + .08 * a, .7, 1.0)
def head():
    S = 512; b = noise(S, 110, 63, 3, ax=80); save('RailHead', tint((.70, .69, .68), .84 + .2 * b), b * .02, .95, .70 + .12 * b, .5, 1, np.ones((S, S)))
def tile():
    # Glazed wall tiles 150 x 75, brick bond, no two quite level.
    S = 1024; T = .6; u, v = grid(S); X, Y = u * T, v * T; row = np.floor(Y / .075).astype(int); xs = X + (row % 2) * .075; cx = np.floor(xs / .15).astype(int) % 4; lx, ly = np.mod(xs, .15), np.mod(Y, .075); e = np.minimum(np.minimum(lx, .15 - lx), np.minimum(ly, .075 - ly)); body = S1(.0012, .0045, e); r = np.random.default_rng(71); t = r.random((8, 4)); a, b = (r.random((8, 4)) - .5), (r.random((8, 4)) - .5); q = (row % 8, cx); wob = noise(S, 14, 72, 2); g = (.93 + .07 * t[q] - .02 * wob); col = np.where((e < .0013)[..., None], np.array((.56, .54, .50)), tint((1, .995, .985), g)); save('Tile', col, 2.2 * body + a[q] * lx / .15 * .9 + b[q] * ly / .075 * .5 + .12 * wob, 0, .22 + .66 * body, T, 1.0, .62 + .38 * body)
def terrazzo():
    S = 1024; T = 1.2; u, v = grid(S); X, Y = u * T, v * T; lx, ly = np.mod(X, .6), np.mod(Y, .6); e = np.minimum(np.minimum(lx, .6 - lx), np.minimum(ly, .6 - ly)); joint = 1 - S1(.0012, .0026, e); d1, d2, w = cells(S, 88, 81); r = np.random.default_rng(82).random((88 * 88, 2)); chip = S1(.04, .10, d2 - d1) * (r[w, 0] > .42); pal = np.array([(.80, .785, .75), (.56, .55, .535), (.72, .655, .58), (.68, .675, .66), (.47, .46, .455)]); col = np.array((.70, .685, .655)) * (1 - chip[..., None]) + pal[(r[w, 1] * 5).astype(int)] * chip[..., None]; c = noise(S, 4, 83, 5); slab = np.random.default_rng(84).random((2, 2))[(Y / .6).astype(int) % 2, (X / .6).astype(int) % 2]; col = col * (.93 + .12 * (c - .5) + .05 * slab - .55 * joint)[..., None]; save('Terrazzo', col, -1.6 * joint + .12 * slab * 2, 0, .60 - .20 * c - .3 * joint, T, 1, np.clip(1 - .5 * joint, .4, 1))
def slate():
    # Welsh slates, 300 wide, 220 showing.
    S = 1024; T = 1.2; row_h = T / 6; u, v = grid(S); X, Y = u * T, v * T; row = np.floor(Y / row_h).astype(int); xs = X + (row % 2) * .15; cx = np.floor(xs / .3).astype(int) % 4; lx, ly = np.mod(xs, .3), np.mod(Y, row_h); r = np.random.default_rng(91).random((6, 4, 3)); q = r[row % 6, cx]; side = np.minimum(lx, .3 - lx); gap = 1 - S1(.0012, .004, side); f = noise(S, 60, 92, 4, ax=.4); c = noise(S, 4, 93, 5); lich = S1(.66, .8, noise(S, 22, 94, 4)); col = mix((.235, .250, .275), (.325, .325, .345), q[..., 0]) * (.82 + .36 * (f - .5) + .16 * (c - .5))[..., None]; col = col * (1 - lich * .14)[..., None] + np.array((.40, .41, .33)) * (lich * .14)[..., None]; shade = 1 - S1(row_h * .90, row_h, ly) * .45; col = col * (shade * (1 - .5 * gap))[..., None]; save('Slate', col, 8 * (1 - ly / row_h) + 1.2 * f - 5 * gap + 1.2 * q[..., 1], 0, .34 + .12 * q[..., 2] - .1 * lich, T, .8, shade * (1 - .4 * gap))
def seam():
    # Standing-seam metal roof, seams 400 mm apart running up the slope.
    S = 512; T = 1.6; u, v = grid(S); X = u * T; lx = np.mod(X, .4); r = S1(.010, .004, abs(lx - .2)); c = noise(S, 5, 96, 5); f = noise(S, 40, 97, 3); save('Seam', .90 - .09 * c - .05 * S1(.03, .01, abs(lx - .2)), 25 * r + .8 * noise(S, 4, 98, 2), 0, .46 + .10 * f - .1 * c, T, .7, 1 - .35 * S1(.04, .012, abs(lx - .2)) * (1 - r))
def cloth():
    # Our own seat cloth: ink ground, teal and orange slanted dashes, like the mark's slant.
    S = 512; T = .24; u, v = grid(S); X, Y = u * 4, v * 4; row = np.floor(Y).astype(int); xs = X + row * .5 - (Y - row) * .35; cx = np.floor(xs).astype(int) % 4; lx, ly = np.mod(xs, 1), Y - row; dash = S1(.14, .10, abs(lx - .5)) * S1(.40, .36, abs(ly - .5)); pick = np.random.default_rng(101).random((4, 4))[row % 4, cx]; col = np.array((.075, .20, .225)) * np.ones((S, S, 3)); c2 = np.where((pick > .74)[..., None], np.array((.80, .34, .11)), np.where((pick > .34)[..., None], np.array((.12, .47, .49)), np.array((.72, .70, .62)))); col = col * (1 - dash[..., None]) + c2 * dash[..., None]; weave = np.sin(u * S / 4 * np.pi) * np.sin(v * S / 4 * np.pi); n = noise(S, 90, 102, 2); save('Cloth', col * (.86 + .10 * weave + .20 * (n - .5))[..., None], .3 * weave + .3 * n, 0, .08 * np.ones((S, S)), T, .8)
def rubber():
    S = 512; d1, d2, w = cells(S, 70, 111); r = np.random.default_rng(112).random((4900, 2)); fl = (1 - S1(.16, .24, d1)) * (r[w, 0] > .55); col = np.array((.115, .12, .13)) * (.9 + .2 * noise(S, 4, 113, 4))[..., None]; col = col * (1 - fl[..., None]) + np.where((r[w, 1] > .7)[..., None], np.array((.42, .44, .46)), np.array((.24, .25, .27))) * fl[..., None]; save('Rubber', col, .15 * noise(S, 80, 114, 2), 0, .36 * np.ones((S, S)), .6, 1, np.ones((S, S)))
def sheen():
    # What a window gives back of the street opposite: pale sky, a soft line of roofs and trees, darker below. Glass is see-through, so it's faint.
    W, H = 2048, 512; r = np.random.default_rng(121); x = np.arange(W); sky = np.full(W, .40); at = 0
    while at < W: w = int(r.integers(70, 210)); k = r.random(); hh = .40 + .16 * r.random(); xs = np.arange(at, min(W, at + w)); t = (xs - at) / w; sky[xs] = np.maximum(sky[xs], hh + (.10 * (1 - abs(2 * t - 1)) if k < .6 else .13 * np.sqrt(np.clip(1 - (2 * t - 1) ** 2, 0, 1)))); at += w + int(r.integers(-20, 60))
    v = (1 - (np.arange(H) + .5) / H)[:, None]; m = 1 / (1 + np.exp(-(v - sky[None, :]) / .03)); m = G(m, (18, 26), mode=('nearest', 'wrap')); top = np.array((.40, .47, .53)) * (.80 + .35 * v[..., None]); low = np.array((.05, .058, .06)) * np.ones((H, W, 1)); col = top * m[..., None] + low * (1 - m[..., None]); al = .24 * m + .40 * (1 - m); Image.fromarray((np.dstack([col, al]).clip(0, 1) * 255).astype(np.uint8), 'RGBA').save(OUT + 'Sheen_a.png'); print('Sheen')
ALL = [sheen, paint, galv, stainless, cast, precast, coping, tactile, ballast, rust, head, tile, terrazzo, slate, seam, cloth, rubber]
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for f in ALL:
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]: f()
