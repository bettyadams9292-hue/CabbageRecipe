"""Hard Graft's farm and woodland props for the countryside: bales, gates and fences, troughs and trailers, barns, logs and stumps.
GRN1 files (the plants have since gone on to GRN2, which has a facing for each corner; Greens.cs reads both), three meshes each, near to far. The far one is also what you walk into, so it has every wall and post. The shade in every corner is worked out by looking at the sky
from it (bake), so it's dark under a bale and inside a barn. Pictures are trim sheets: bands that run right across, so they repeat along u (keep both kinds on Repeat).
python3 farm.py <asset library> <output folder> [names, or 'pictures', or 'pictures:straw']"""
import sys, os, math, random, zlib
import numpy as np, cv2
HERE = os.path.dirname(os.path.abspath(__file__)); LIB, DEST = sys.argv[1], os.path.join(sys.argv[2], ''); ONLY = sys.argv[3:]; os.makedirs(DEST, exist_ok=True)
import struct, bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
TEX = os.path.join(LIB, '09_MATERIALS_AND_TEXTURES/'); VEG = os.path.join(LIB, '01_VEGETATION/Ground_Cover/')
pi, sin, cos = math.pi, math.sin, math.cos; vec = lambda *a: np.array(a, float); unit = lambda v: v / max(1e-9, float(np.linalg.norm(v)))

def write(name, sp, M):
    """GRN1: leaf and bark names, autumn (none), collision radius, shiver (none), then the meshes: places, facings, uvs, shades, bark corners, leaf corners (Blender's z up becomes y up, so the triangles turn round)."""
    b = b'GRN1'; put = lambda s: struct.pack('<B', len(s)) + s.encode(); b += put(sp['leaves']) + put(sp['bark']) + struct.pack('<fff', sp['turns'], sp['solid'], sp['flutter']) + struct.pack('<B', len(M))
    for V, N, U, S, fb, fl in M:
        assert len(V) < 65536; n = np.zeros((len(V), 4), 'i1'); n[:, :3] = np.clip(np.round(N[:, [0, 2, 1]] * 127), -127, 127); c = np.full((len(V), 4), 255, 'u1'); c[:, :3] = np.clip(S * 255, 0, 255).astype('u1')[:, None]; turn = lambda f: f[:, [0, 2, 1]].astype('<u2').tobytes()
        b += struct.pack('<iii', len(V), len(fb) * 3, len(fl) * 3) + V[:, [0, 2, 1]].astype('<f4').tobytes() + n.tobytes() + U.astype('<f4').tobytes() + c.tobytes() + turn(fb) + turn(fl)
    open(DEST + name + '.bytes', 'wb').write(b); return b

# ================================================================ pictures
PICS = {}
def pic(f): PICS[f.__name__[2:]] = f; return f
C = lambda r, g, b: np.array((b, g, r), np.float32)   # said as red, green, blue; kept as OpenCV likes it
def noise(h, w, s, seed, sy=None):
    """Soft noise that tiles, 0..1 about .5; s and sy are how long the lumps are."""
    r = np.random.default_rng(seed).normal(size=(h, w)).astype(np.float32); fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.rfftfreq(w)[None]; sy = sy or s
    q = np.fft.irfft2(np.fft.rfft2(r) * np.exp(-2 * pi * pi * ((fx * s) ** 2 + (fy * sy) ** 2)), (h, w)); return np.clip(.5 + .22 * q / max(1e-9, q.std()), 0, 1).astype(np.float32)
def fbm(h, w, s, seed, sy=None): return sum(noise(h, w, max(.6, s / 2 ** i), seed + i, (sy or s) / 2 ** i) * .5 ** i for i in range(4)) / 1.875
def photo(p, w, h, sat=1, k=1, turn=0):
    c = cv2.imread(TEX + p); assert c is not None, p
    if turn: c = np.rot90(c, turn).copy()
    c = cv2.resize(c, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32); g = c.mean(2, keepdims=True); return (g + (c - g) * sat) * k
def tint(c, to, amount): g = c.mean(2, keepdims=True); return c * (1 - amount) + g / max(1, g.mean()) * to * amount
def lit(h, k, up=1.):
    """How a bumpy thing catches the light from above: 1 is flat."""
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k; n = np.sqrt(gx * gx + gy * gy + 1); return np.clip((1 + .55 * gy * up + .30 * gx) / n, .25, 1.7)
def jpg(n, c): cv2.imwrite(f'{DEST}bark.{n}.jpg', np.clip(c, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 90])
def png(n, rgb, a):
    """Colour runs on under the clear parts, so edges never go dark in the distance."""
    m = (a > .4).astype(np.float32); near = cv2.GaussianBlur(m, (0, 0), 7); f = cv2.GaussianBlur(rgb * m[..., None], (0, 0), 7) / np.maximum(near, 1e-3)[..., None]; mean = rgb[m > 0].mean(0); rgb = np.where(m[..., None] > 0, rgb, np.where(near[..., None] > .02, f, mean))
    cv2.imwrite(f'{DEST}leaf.{n}.png', np.dstack([np.clip(rgb, 0, 255), np.clip(a * 255, 0, 255)]).astype(np.uint8), [cv2.IMWRITE_PNG_COMPRESSION, 9])
STRAW = dict(dark=C(70, 56, 32), mid=C(156, 135, 95), light=C(198, 181, 140)); HAY = dict(dark=C(44, 38, 25), mid=C(110, 99, 68), light=C(150, 139, 100)); CUT = dict(dark=C(44, 46, 26), mid=C(118, 122, 74), light=C(162, 160, 108))
def strands(w, h, pal, n, long, angle, rng, wide=(2, 4), wrap=True, region=None, base=None, keep=None):
    """Stalks laid over each other, the last ones brightest. angle(x, y) is the way they lie. Painted at the size given (do it double and shrink)."""
    img = np.empty((h, w, 3), np.uint8); img[:] = pal['dark'].astype(np.uint8)
    if base is not None: img = base.copy()
    x0, y0, x1, y1 = region or (0, 0, w, h)
    for i in range(n):
        t = i / n; x, y = rng.uniform(x0, x1), rng.uniform(y0, y1)
        if keep and not keep(x, y): continue
        a = angle(x, y) + rng.normal(0, .05); l = long * rng.uniform(.4, 1.2) / 2; bow = rng.normal(0, .12); s = rng.random(); c = pal['dark'] + (pal['mid'] - pal['dark']) * (.35 + .65 * t) * rng.uniform(.65, 1.1)
        if s > .6: c = c + (pal['light'] - pal['mid']) * (s - .6) / .4 * (.3 + .7 * t)
        k = int(rng.integers(*wide)); pts = np.array([(x - cos(a - bow) * l, y - sin(a - bow) * l), (x, y), (x + cos(a + bow) * l, y + sin(a + bow) * l)])
        for dx in ((0, w, -w) if wrap and (x < long or x > w - long) else (0,)):
            q = np.round((pts + (dx, 0)) * 8).astype(np.int32); cv2.polylines(img, [q + (4, 14)], False, tuple(float(v) for v in c * .42), k + 1, cv2.LINE_AA, 3); cv2.polylines(img, [q], False, tuple(float(v) for v in c), k, cv2.LINE_AA, 3)
    return img
half = lambda i: cv2.resize(i, None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA)
def round_bale(name, pal, seed, net):
    """Top half: the outside of the roll, stalks wound round it under a net. Bottom left: the end, rolled up. Bottom right: loose straw."""
    rng = np.random.default_rng(seed); W = 2048; top = strands(W, 1024, pal, 15000, 210, lambda x, y: .10 * sin(y / 90) + rng.normal(0, .20), rng).astype(np.float32)
    top *= (.74 + .52 * fbm(1024, W, 200, seed, 26))[..., None]; top *= (.80 + .40 * noise(1024, W, 60, seed + 9))[..., None]
    lines = np.zeros((1024, W), np.uint8)   # the net: strings round it, and the zigzag between them
    for j in range(20):
        y = 26 + j * 51.2; w_ = lambda x: 5 * sin(x / W * 2 * pi * 3 + j * .4); xs = np.arange(0, W + 32, 32); p = np.array([(x, y + w_(x)) for x in xs]); cv2.polylines(lines, [np.round(p * 8).astype(np.int32)], False, 255, 2, cv2.LINE_AA, 3)
        if j < 19: z = np.array([(x, y + w_(x) + (51 if i % 2 else 0)) for i, x in enumerate(xs)]); cv2.polylines(lines, [np.round(z * 8).astype(np.int32)], False, 120, 1, cv2.LINE_AA, 3)
    l = lines.astype(np.float32)[..., None] / 255 * (noise(1024, W, 90, seed + 3) > .30)[..., None]; top = top * (1 - .35 * np.roll(l, 3, 0)) * (1 - .55 * l) + np.array(net, np.float32) * .55 * l
    S = 1024; c = S / 2; ends = np.empty((S, S, 3), np.uint8); ends[:] = pal['dark'].astype(np.uint8); pitch = 58
    def roll(x, y): r, a = math.hypot(x - c, y - c), math.atan2(y - c, x - c); return r, a, ((r + a / (2 * pi) * pitch + 7 * sin(a * 3 + r * .02)) / pitch) % 1
    ends = strands(S, S, pal, 15000, 74, lambda x, y: roll(x, y)[1] + pi / 2 + rng.normal(0, .42), rng, (2, 4), False)
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32); r = np.hypot(xx - c, yy - c); a = np.arctan2(yy - c, xx - c); f = ((r + a / (2 * pi) * pitch + 7 * np.sin(a * 3 + r * .02) + 26 * (noise(S, S, 70, seed + 5) - .5)) / pitch) % 1
    ends = ends * (.52 + .62 * np.clip(np.minimum(f, 1 - f) * 5, 0, 1))[..., None] * (.72 + .5 * fbm(S, S, 90, seed + 6))[..., None]; ends *= (1 - .28 * np.clip(1 - r / 90, 0, 1))[..., None]
    mat = strands(S, S, pal, 13000, 130, lambda x, y: rng.uniform(0, pi), rng, (2, 5), False) * (.7 + .55 * fbm(S, S, 80, seed + 8))[..., None]
    jpg(name, half(np.vstack([top, np.hstack([ends, mat])]).astype(np.float32)))
@pic
def p_straw(): round_bale('straw', STRAW, 1, (176, 190, 184))
@pic
def p_hay(): round_bale('hay', HAY, 2, (120, 138, 128))
@pic
def p_bale():
    """A big square bale: its long side in flakes, its top with the six strings, its end, and loose straw."""
    rng = np.random.default_rng(5); W = 2048; P = STRAW; cuts = [0]
    while cuts[-1] < W - 150: cuts.append(cuts[-1] + rng.uniform(80, 170))
    cuts[-1] = W; tone = rng.uniform(.90, 1.06, len(cuts)); tilt = rng.normal(0, .16, len(cuts))
    def flakes(h, seed, mess):
        im = strands(W, h, P, h * 18, 100, lambda x, y: pi / 2 + tilt[int(np.searchsorted(cuts, x) - 1) % len(tilt)] + rng.normal(0, mess), rng, (2, 4)).astype(np.float32); yy, xx = np.mgrid[0:h, 0:W].astype(np.float32); xx = xx + 46 * (noise(h, W, 90, seed) - .5) + 34 * (noise(h, W, 9, seed + 2) - .5)
        i = np.clip(np.searchsorted(cuts, xx % W) - 1, 0, len(cuts) - 2); lo = np.array(cuts)[i]; hi = np.array(cuts)[i + 1]; d = np.minimum(xx % W - lo, hi - xx % W); return im * tone[i][..., None] * (1 - (.55 * np.clip(1 - d / 9, 0, 1) + .16 * np.clip(1 - d / 34, 0, 1)) * np.clip(fbm(h, W, 70, seed + 4, 110) * 2.6 - .75, 0, 1))[..., None] * (.72 + .52 * fbm(h, W, 120, seed + 3))[..., None]
    side = flakes(768, 11, .55); top = flakes(768, 21, .8); end = strands(1024, 512, P, 9000, 120, lambda x, y: rng.normal(0, .7), rng, (2, 4), False).astype(np.float32) * (.72 + .5 * fbm(512, 1024, 90, 31))[..., None]
    for k in range(6):
        y = 768 * (k + .6) / 6.2; p = np.array([(x, y + 3 * sin(x * .012 + k)) for x in range(0, W + 20, 20)]); 
        for im, q in ((top, p), (end, np.array([(1024 * (k + .6) / 6.2 + 2 * sin(v * .03 + k), v) for v in range(0, 530, 20)]))):
            m = np.zeros(im.shape[:2], np.uint8); cv2.polylines(m, [np.round(q * 8).astype(np.int32)], False, 255, 5, cv2.LINE_AA, 3); soft = cv2.GaussianBlur(m, (0, 0), 9).astype(np.float32)[..., None] / 255; m = m.astype(np.float32)[..., None] / 255; im *= 1 - np.clip(soft * 1.5, 0, .55); im[:] = im * (1 - m) + C(112, 104, 88) * (.8 + .4 * rng.random()) * m
    mat = strands(1024, 512, P, 7000, 130, lambda x, y: rng.uniform(0, pi), rng, (2, 5), False) * (.7 + .55 * fbm(512, 1024, 80, 41))[..., None]; sheet = half(np.vstack([side, top, np.hstack([end, mat])]).astype(np.float32)); jpg('bale', sheet); al = np.ones((1024, 1024), np.float32); c = np.hstack(wisps(STRAW, 64, 256)[2:]).astype(np.float32); sheet[768:, 512:] = c[..., :3]; al[768:, 512:] = c[..., 3] / 255; png('bales', sheet, al)   # and again as a second sheet for the Dutch barn, with cut-out straw in the corner
def wisps(pal, seed, S=512, green=None):
    """Four: two tufts sticking up out of something, two scatters lying flat."""
    rng = np.random.default_rng(seed); cells = []
    for k in range(4):
        q = S * 2; im = np.zeros((q, q, 4), np.uint8); im[..., :3] = pal['mid'].astype(np.uint8)
        for i in range(74 if k < 2 else 210):
            t = i / 200; c = (pal['dark'] * .5 + pal['mid'] * .5) + (pal['light'] - pal['dark']) * (rng.random() * .75 * min(1, t + .3) - .08); w = int(rng.integers(4, 8)) + (k > 1)
            if k < 2: x, y = q / 2 + rng.normal(0, q * .20), q * rng.uniform(.80, .985); a = -pi / 2 + (x - q / 2) / q * 1.6 + rng.normal(0, .62); L = q * rng.uniform(.18, 1.) ** 1.5 * .92 * max(.25, cos((a + pi / 2) * .8)); bow = rng.normal(0, .55) + (a + pi / 2) * .35
            else:
                r = q * .40 * rng.random() ** .6; b = rng.uniform(0, 2 * pi); a = rng.uniform(0, 2 * pi); L = q * rng.uniform(.12, .32); x, y = q / 2 + cos(b) * r - cos(a) * L / 2, q / 2 + sin(b) * r - sin(a) * L / 2; bow = rng.normal(0, .5)
            p = [];
            for s in range(6): p.append((x, y)); x += cos(a) * L / 5; y += sin(a) * L / 5; a += bow / 5
            p = np.clip(np.array(p), 6, q - 6); z = np.round(p * 8).astype(np.int32); cv2.polylines(im, [z + (0, 20)], False, (*[float(v) for v in c * .5], 255), w, cv2.LINE_AA, 3); cv2.polylines(im, [z], False, (*[float(v) for v in c], 255), w, cv2.LINE_AA, 3)
        cells.append(half(im))
    return cells
def quad4(c): return np.vstack([np.hstack(c[:2]), np.hstack(c[2:])]).astype(np.float32)
@pic
def p_leafstraw(): q = quad4(wisps(STRAW, 61)); png('straw', q[..., :3], q[..., 3] / 255)
@pic
def p_leafhay(): q = quad4(wisps(HAY, 62)); png('hay', q[..., :3], q[..., 3] / 255)
@pic
def p_leafcut(): q = quad4(wisps(CUT, 63, 256)); png('cut', q[..., :3], q[..., 3] / 255)
@pic
def p_swath(): rng = np.random.default_rng(8); i = strands(1024, 1024, CUT, 17000, 120, lambda x, y: rng.normal(0, .75), rng, (2, 5)); jpg('swath', half(i.astype(np.float32)) * (.62 + .7 * fbm(512, 512, 50, 9))[..., None])
def film(name, col, seed):
    """Stretch film. Top half: the side, bands going up and over, each lapping the last, puckered, with a tear and a patch. Bottom left: the flat top. Bottom right: plain."""
    rng = np.random.default_rng(seed); W, H = 1024, 512; yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); slack = np.clip(fbm(H, W, 60, seed + 30) * 3 - 1.1, .12, 1); hgt = 7 * noise(H, W, 34, seed, 30) + slack * (3.2 * noise(H, W, 26, seed + 1, 4.5) * noise(H, W, 40, seed + 31) + 2.6 * noise(H, W, 5, seed + 2, 24)) + .5 * noise(H, W, 3, seed + 7); lay = np.zeros((H, W), np.float32); edge = np.zeros((H, W), np.float32)
    for k in range(17):
        x0 = W * k / 17 + rng.normal(0, 9); s = rng.choice((-1, 1)) * rng.uniform(.03, .20); d = (xx - x0 - (yy - H / 2) * s - 3 * np.sin(yy / 40 + k) + W / 2) % W - W / 2; lay += np.where((d > 0) & (d < 110), rng.uniform(-.09, .10), 0); edge = np.maximum(edge, np.exp(-(d / 1.6) ** 2) * rng.uniform(.4, 1)); lay -= .16 * np.exp(-np.clip(d + 5, 0, 99) / 6) * (d > -5) * (d < 40)
        for _ in range(4):   # puckers running off the edge of a band
            y = rng.uniform(0, H); L = rng.uniform(20, 80); hgt += 1.1 * np.exp(-((yy - y - d * rng.normal(0, .25)) / 2.5) ** 2) * np.clip(1 - d / L, 0, 1) * (d > 0)
    sh = lit(hgt, .85) ** 1.5; dust = fbm(H, W, 90, seed + 3); low = np.clip((yy / H - .80) / .2, 0, 1); side = (col * (1 + lay)[..., None]) * sh[..., None] + (edge * (12 + .12 * col.mean()))[..., None]; side = side * (1 - .30 * dust[..., None]) + C(112, 106, 92) * (.02 + .24 * dust ** 2 + .34 * low * dust)[..., None]
    streak = noise(H, W, 5, seed + 5, 90); side *= (.90 + .2 * streak)[..., None]
    x, y = 640, 300; m = np.zeros((H, W), np.float32); poly = np.array([(x + cos(a) * rng.uniform(16, 42) * (1.7 if abs(cos(a)) < .4 else .8), y + sin(a) * rng.uniform(26, 54)) for a in np.linspace(0, 2 * pi, 15)[:-1]]); cv2.fillPoly(m, [poly.astype(np.int32)], 1.); m = cv2.GaussianBlur(m, (0, 0), 1.2)[..., None]; hay = half(strands(2048, 1024, HAY, 5000, 90, lambda a, b: rng.uniform(0, pi), rng, (2, 4), True, (1160, 460, 1400, 740)).astype(np.float32)); halo = cv2.GaussianBlur(m, (0, 0), 5)[..., None]; side = side * (1 + .5 * halo * (1 - m)) * (1 - m) + hay * .75 * m
    pat = np.zeros((H, W), np.float32); cv2.fillPoly(pat, [np.array([(214, 150), (300, 142), (306, 206), (220, 212)])], 1.); pat = cv2.GaussianBlur(pat, (0, 0), .8)[..., None]; side = side * (1 - pat) + (side * .62 + col * .30 + 4) * pat
    S = 512; yy, xx = np.mgrid[0:S, 0:S].astype(np.float32); r = np.hypot(xx - 256, yy - 256); top = np.ones((S, S), np.float32); h2 = 2.0 * noise(S, S, 14, seed + 11) + 1.2 * noise(S, S, 5, seed + 12)
    for k in range(17): b = pi * k / 17 + rng.normal(0, .04); d = (xx - 256) * cos(b) + (yy - 256) * sin(b) - rng.normal(22, 6); top *= 1 - .20 * np.exp(-np.clip(d, 0, 99) / 7) * (d > 0); h2 += .8 * np.exp(-(d / 2) ** 2) + .5 * np.sin(((yy - 256) * cos(b) - (xx - 256) * sin(b)) / 9 + k) * np.exp(-(d / 14) ** 2)
    pool = np.clip(1.15 - r / 170, 0, 1) * fbm(S, S, 40, seed + 14); top = col * (top * lit(h2, .8) ** 1.2)[..., None]; top = top * (1 - .5 * pool[..., None]) + C(112, 104, 82) * (.10 + .62 * pool)[..., None]
    plain = col * (lit(2 * noise(S, S, 20, seed + 20, 6) + noise(S, S, 5, seed + 21), .8))[..., None] * .9 + 8; jpg(name, np.vstack([side, np.hstack([top, plain])]))
@pic
def p_wrapb(): film('wrapb', C(29, 30, 32), 101)
@pic
def p_wrapg(): film('wrapg', C(98, 109, 86), 102)
def rust(h, w, seed, s=1): n = fbm(h, w, 40 * s, seed); g = noise(h, w, 2.0, seed + 5); c = C(72, 49, 37)[None, None] * (.55 + .9 * n[..., None]) + C(100, 70, 48) * (.24 * np.clip(g - .45, 0, 1) * 2)[..., None]; return c * (.8 + .4 * noise(h, w, 9, seed + 7))[..., None]
def grain(h, w, seed, col, k=.5): f = .5 * noise(h, w, 130, seed, 1.6) + .3 * noise(h, w, 220, seed + 1, 4) + .2 * noise(h, w, 40, seed + 2, .8); crack = np.clip((noise(h, w, 90, seed + 3, 1.3) - .80) * 6, 0, 1); return col * ((1 - k + 2 * k * f) * (1 - .62 * crack))[..., None]
Y_ = dict(galv=(0, 128), rust=(128, 256), post=(256, 448), board=(448, 704), rubber=(704, 720), paint=(720, 768), concrete=(768, 896), ends=(896, 1024))
@pic
def p_yard():
    """The yard's trim sheet, along u: galvanised pipe, rusty iron, tanalised post, grey boards (three), rubber, concrete, then a row of squares: sawn ends, old blue paint, mud, water."""
    W = 1024; out = np.zeros((1024, W, 3), np.float32); put = lambda k, c: out.__setitem__(slice(*Y_[k]), c[:Y_[k][1] - Y_[k][0]])
    sp = noise(128, W, 5, 201); g = C(124, 127, 125) * (.74 + .34 * fbm(128, W, 60, 202) + .06 * (sp > .55) + .08 * sp)[..., None]; r = rust(128, W, 203); m = np.clip((fbm(128, W, 26, 206) - .645) * 9, 0, .8)[..., None]; white = np.clip((noise(128, W, 24, 208, 6) - .62) * 4, 0, .5)[..., None]; put('galv', (g * (1 - white) + 156 * white) * (1 - m * .8) + r * m * .8); put('rust', rust(128, W, 210))
    p = (grain(192, W, 220, C(104, 98, 80), .34) * .5 + grain(192, W, 225, C(98, 95, 82), .5) * .5) * (.72 + .5 * fbm(192, W, 50, 228))[..., None] * (.9 + .2 * noise(192, W, 14, 229, .7))[..., None]; green = np.clip((fbm(192, W, 60, 224) - .48) * 3, 0, .5)[..., None]; put('post', p * (1 - green) + C(88, 98, 62) * green * (.6 + .8 * noise(192, W, 3, 226))[..., None])
    b = photo('Wood/wood_planks_grey/wood_planks_grey_diff_2k.jpg', 1024, 1024, .7, 1, 1)[:, :]; b = b / b.mean() * 104; b = tint(b, C(116, 112, 98), .8); rows = []
    for k in range(3): q = grain(86, W, 230 + 5 * k, C(118, 115, 100) * (.86 + .12 * k), .42); q *= (.55 + .5 * np.clip(np.minimum(np.arange(86), 85 - np.arange(86)) / 5, 0, 1))[:, None, None]; w = b[20 + 205 * k:20 + 205 * k + 86]; rows.append(q * .55 + w * .45)
    put('board', np.vstack(rows)); put('rubber', C(44, 43, 42) * (.7 + .6 * fbm(64, W, 30, 240))[..., None] + 6); m = np.clip((fbm(48, W, 26, 242) - .52) * 7, 0, 1)[..., None]; put('paint', C(74, 86, 92) * (.66 + .6 * fbm(48, W, 60, 244))[..., None] * (1 - m) + rust(48, W, 246) * m)
    c = fbm(128, W, 50, 250); spots = noise(128, W, 1.5, 252); put('concrete', C(132, 128, 118) * (.62 + .45 * c + .16 * (spots - .5) - .25 * np.clip(noise(128, W, 6, 254, 60) - .6, 0, 1))[..., None])
    for k in range(4):   # sawn ends
        yy, xx = np.mgrid[0:128, 0:128].astype(np.float32); r = np.hypot(xx - 64 + 6 * k - 9, yy - 64) * (1 + .05 * np.sin(3 * np.arctan2(yy - 64, xx - 64) + k)); e = C(134, 118, 90) * (.70 + .22 * np.sin(r * (.9 + .1 * k)) + .35 * (noise(128, 128, 6, 260 + k) - .5) - .25 * np.clip(r / 64 - .75, 0, 1))[..., None]
        for _ in range(3): a = 2.1 * _ + k; d = np.abs((xx - 64) * sin(a) - (yy - 64) * cos(a)); e = e * (1 - .7 * np.exp(-(d / 1.3) ** 2) * (((xx - 64) * cos(a) + (yy - 64) * sin(a)) > 0) * (r < 56))[..., None]
        out[896:, k * 128:k * 128 + 128] = e
    bl = C(66, 82, 92) * (.7 + .5 * fbm(128, 128, 30, 270))[..., None]; m = np.clip((fbm(128, 128, 14, 272) - .55) * 9, 0, 1)[..., None]; out[896:, 512:640] = bl * (1 - m) + rust(128, 128, 274) * m; out[896:, 640:768] = C(80, 62, 44) * (.6 + .7 * fbm(128, 128, 14, 276))[..., None]; out[896:, 768:896] = C(52, 60, 56) * (.8 + .35 * fbm(128, 128, 30, 278))[..., None] + 8 * (noise(128, 128, 5, 279) > .72)[..., None]; out[896:, 896:] = C(150, 52, 40) * .6 * (.7 + .5 * fbm(128, 128, 20, 280))[..., None]
    jpg('yard', out)
@pic
def p_leafwire():
    """Stock netting and barbed wire, 3 m of each; then both again with thick wires and fewer, for further off."""
    W = 1024; k = 4; im = np.zeros((512 * k, W * k), np.uint8); L = lambda x0, y0, x1, y1, t: cv2.line(im, (int(x0 * k), int(y0 * k)), (int(x1 * k), int(y1 * k)), 255, int(t * k), cv2.LINE_AA)
    ys = [6, 48, 88, 126, 160, 191, 219, 249]
    for y in ys: L(0, y, W, y, 3.0)
    for i in range(20):
        x = (i + .5) * W / 20; L(x, 6, x + 1.5 * sin(i * 3), 249, 2.6)
        for y in ys: L(x - 4, y - 3, x + 4, y + 3, 3)
    for y in (264, 292, 330, 377): L(0, y, W, y, 5.5)
    for i in range(10): L((i + .5) * W / 10, 262, (i + .5) * W / 10, 379, 4.5)
    for y0, t in ((416, 3), (480, 9)):
        L(0, y0, W, y0, t)
        for i in range(27): x = (i + .5) * W / 27; (L(x - 5, y0 - 10, x + 5, y0 + 10, 2.6), L(x + 5, y0 - 10, x - 4, y0 + 10, 2.6)) if t < 5 else None
    a = cv2.resize(im, (W, 512), interpolation=cv2.INTER_AREA).astype(np.float32) / 255; c = C(126, 128, 124) * (.62 + .5 * fbm(512, W, 20, 301))[..., None]; m = np.clip((fbm(512, W, 24, 303) - .50) * 3, 0, .8)[..., None]; c = c * (1 - m) + rust(512, W, 304) * m; png('wire', c, np.clip(a * 1.15, 0, 1))

# ================================================================ building
class Made:
    """One mesh being put together. mat 0 is the solid picture, 1 the second one. Everything goes through at (turn, move) and warp first."""
    def __init__(s, lod, seed): s.lod, s.R = lod, random.Random(seed); s.V, s.N, s.U, s.K, s.D, s.F, s.block, s.T, s.O, s.warp, s.tone = [], [], [], [], [], ([], []), [], np.eye(3), np.zeros(3), None, 1.
    def put(s, V, N, U, F, mat=0, tone=1., solid=True, soft=False):
        V = np.asarray(V, float).reshape(-1, 3); N = np.asarray(N, float).reshape(-1, 3); b = len(s.V); V = V @ s.T.T + s.O; N = N @ s.T.T
        if s.warp: V = np.array([s.warp(p) for p in V])
        s.V += list(V); s.N += list(N); s.U += [tuple(u) for u in np.asarray(U, float).reshape(-1, 2)]; s.K += list(np.broadcast_to(np.asarray(tone, float) * s.tone, (len(V),))); s.D += [soft] * len(V); F = [tuple(int(i) + b for i in f) for f in F]; s.F[mat].extend(F)
        if solid: s.block += F
    def grid(s, P, U, mat=0, tone=1., loop=False, solid=True, flip=False, soft=False):
        """A sheet of points [i][j]; the outside is di x dj (flip turns it over). loop: the first and last rows meet, and are smoothed together."""
        P = np.asarray(P, float); a, b, _ = P.shape; di = np.empty_like(P); dj = np.empty_like(P)
        if loop: di[1:-1] = P[2:] - P[:-2]; di[0] = di[-1] = P[1] - P[-2]
        else: di[1:-1] = P[2:] - P[:-2]; di[0] = P[1] - P[0]; di[-1] = P[-1] - P[-2]
        dj[:, 1:-1] = P[:, 2:] - P[:, :-2]; dj[:, 0] = P[:, 1] - P[:, 0]; dj[:, -1] = P[:, -1] - P[:, -2]; N = np.cross(di, dj) * (-1 if flip else 1); L = np.linalg.norm(N, axis=2, keepdims=True); mean = N.reshape(-1, 3).sum(0); N = np.where(L > 1e-9, N / np.maximum(L, 1e-9), unit(mean)); F = []
        for i in range(a - 1):
            for j in range(b - 1):
                q = (i * b + j, (i + 1) * b + j, (i + 1) * b + j + 1, i * b + j + 1); F += [(q[0], q[1], q[2]), (q[0], q[2], q[3])] if not flip else [(q[0], q[2], q[1]), (q[0], q[3], q[2])]
        PF = P.reshape(-1, 3); F = [f for f in F if np.linalg.norm(np.cross(PF[f[1]] - PF[f[0]], PF[f[2]] - PF[f[0]])) > 1e-9]; s.put(P, N, U, F, mat, np.asarray(tone).reshape(-1) if np.ndim(tone) else tone, solid, soft)
    def quad(s, a, b, c, d, uv, mat=0, tone=1., solid=True, both=False):
        n = unit(np.cross(np.subtract(b, a), np.subtract(d, a))); s.put([a, b, c, d], [n] * 4, uv, [(0, 1, 2), (0, 2, 3)], mat, tone, solid)
        if both: s.put([a, b, c, d], [-n] * 4, uv, [(0, 2, 1), (0, 3, 2)], mat, tone, solid)
    def flat(s, a, b, c, d, uv, nu, nv, mat=0, tone=1., flip=False):
        """A flat wall cut into nu x nv, so the shade has corners to sit in. uv: (u0, v0, u1, v1)."""
        a, b, c, d = (np.asarray(q, float) for q in (a, b, c, d)); P = [[(a * (1 - i / nu) + b * i / nu) * (1 - j / nv) + (d * (1 - i / nu) + c * i / nu) * j / nv for j in range(nv + 1)] for i in range(nu + 1)]; s.grid(P, [[(uv[0] + (uv[2] - uv[0]) * i / nu, uv[1] + (uv[3] - uv[1]) * j / nv) for j in range(nv + 1)] for i in range(nu + 1)], mat, tone, flip=flip)
    def beam(s, a, b, w, h, band, mat=0, up=(0, 0, 1), per=1.0, ends=None, tone=None, taper=1., segs=1, bow=None, skip=''):
        """A length of timber or steel from a to b, w wide and h deep (h along up). band = (v0, v1): the grain runs along u, `per` repeats a metre."""
        a, b = np.asarray(a, float), np.asarray(b, float); d = unit(b - a); up = np.asarray(up, float); r = unit(np.cross(d, up)) if abs(np.dot(d, unit(up))) < .99 else unit(np.cross(d, vec(0, 1, 0))); u_ = np.cross(r, d); L = np.linalg.norm(b - a); tone = tone if tone is not None else s.R.uniform(.82, 1.05); u0 = s.R.random(); v0, v1 = band
        rows = [];
        for i in range(segs + 1): t = i / segs; k = 1 + (taper - 1) * t; c = a + (b - a) * t + (np.asarray(bow(t)) if bow else 0); rows.append([c + r * x * w / 2 * k + u_ * z * h / 2 * k for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        big = max(w, h)
        for f in range(4):
            if 'bfta'[f] in skip: continue   # b under, f right, t top, a left
            span = (w, h, w, h)[f] / big * (v1 - v0); o = s.R.random() * (v1 - v0 - span); n = unit(np.cross(d, unit(rows[0][(f + 1) % 4] - rows[0][f]))) * -1; V, U, F = [], [], []
            for i, q in enumerate(rows): V += [q[f], q[(f + 1) % 4]]; U += [(u0 + L * per * i / segs, v0 + o), (u0 + L * per * i / segs, v0 + o + span)]
            for i in range(segs): F += [(2 * i, 2 * i + 1, 2 * i + 3), (2 * i, 2 * i + 3, 2 * i + 2)]
            g = np.cross(np.subtract(V[1], V[0]), np.subtract(V[3], V[0])); F = F if np.dot(g, n) > 0 else [(p, r_, q) for p, q, r_ in F]; s.put(V, [n] * len(V), U, F, mat, tone)
        if ends is not None:
            e = ends
            for q, n in ((rows[0], -d), (rows[-1], d)):
                F = [(0, 1, 2), (0, 2, 3)]; g = np.cross(q[1] - q[0], q[2] - q[0]); F = F if np.dot(g, n) > 0 else [(0, 2, 1), (0, 3, 2)]; s.put(q, [n] * 4, [(e[0], e[1]), (e[2], e[1]), (e[2], e[3]), (e[0], e[3])], F, mat, tone)
    def box(s, c, size, band, mat=0, per=1., ends=None, tone=None, turn=0, skip=''):
        """An upright-sided block; its longest side is the way the grain runs."""
        size = np.asarray(size, float); c = np.asarray(c, float); k = int(np.argmax(size)); ax = np.eye(3); R_ = np.array([[cos(turn), -sin(turn), 0], [sin(turn), cos(turn), 0], [0, 0, 1]]); d = R_ @ ax[k]; up = ax[2] if k != 2 else R_ @ ax[1]; other = [i for i in range(3) if i != k]; h = size[2] if k != 2 else size[1]; w = size[1 if k == 0 else 0]; s.beam(c - d * size[k] / 2, c + d * size[k] / 2, w, h, band, mat, up, per, ends or (.02, band[0], .02 + min(.4, w / max(h, .01) * (band[1] - band[0])), band[1]), tone, skip=skip)
    def tube(s, pts, rad, sides, band, mat=0, per=1., around=1, cap=None, tone=None, wob=0):
        """A pipe, post or limb along pts. u runs along it, v round it."""
        pts = [np.asarray(p, float) for p in pts]; n = len(pts); rad = rad if hasattr(rad, '__len__') else [rad] * n; tone = tone if tone is not None else s.R.uniform(.88, 1.05); run = s.R.random(); P, U = [], []; v0, v1 = band; ph = s.R.random() * 6; prev = None
        for i, p in enumerate(pts):
            d = unit(pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]); a = unit(np.cross(d, prev if prev is not None else (vec(0, 0, 1) if abs(d[2]) < .9 else vec(1, 0, 0)))); b = np.cross(d, a); prev = (vec(0, 0, 1) if abs(d[2]) < .9 else vec(1, 0, 0)) if prev is None else prev
            if i: run += np.linalg.norm(p - pts[i - 1]) * per
            P.append([p + (a * cos(t) + b * sin(t)) * rad[i] * (1 + wob * sin(t * 3 + ph + i)) for t in np.linspace(0, 2 * pi, sides + 1)]); U.append([(run, v0 + (v1 - v0) * abs((k / sides * around * 2) % 2 - 1)) for k in range(sides + 1)])
        P = np.array(P); q = P.transpose(1, 0, 2); s.grid(q, np.array(U).transpose(1, 0, 2), mat, tone, loop=True, flip=np.dot(np.cross(q[1, 0] - q[0, 0], q[0, 1] - q[0, 0]), q[0, 0] - pts[0]) < 0)
        if cap:
            for e, sg in ((0, -1), (-1, 1)):
                if cap[1] == 'end' and e == 0: continue
                nrm = unit(pts[e] - pts[1 if e == 0 else -2]); r = cap[0]; ring = P[e][:-1]; k = len(ring); cu, cv, ru, rv = (r[0] + r[2]) / 2, (r[1] + r[3]) / 2, (r[2] - r[0]) / 2, (r[3] - r[1]) / 2; V = [pts[e]] + list(ring); U_ = [(cu, cv)] + [(cu + ru * .96 * cos(2 * pi * i / k), cv + rv * .96 * sin(2 * pi * i / k)) for i in range(k)]; F = [(0, 1 + i, 1 + (i + 1) % k) for i in range(k)]
                if np.dot(np.cross(V[1] - V[0], V[2] - V[0]), nrm) < 0: F = [(a, c, b) for a, b, c in F]
                s.put(V, [nrm] * (k + 1), U_, F, mat, tone)
    def lathe(s, prof, n, band, mat=0, axis='z', at=(0, 0, 0), reps=1, tone=1., wob=None, flip=False, along=None):
        """Something turned: prof is (radius, height) points; u goes round, v along the profile (or `along`, its own 0..1)."""
        ax = {'z': np.eye(3), 'x': np.array([[0, 0, 1], [1, 0, 0], [0, 1, 0.]]), 'y': np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0.]])}[axis] if isinstance(axis, str) else np.asarray(axis); pr = np.asarray(prof, float); L = np.r_[0, np.cumsum(np.hypot(*np.diff(pr, axis=0).T))]; L = L / L[-1] if along is None else np.asarray(along); P, U = [], []
        for i in range(n + 1): t = 2 * pi * (i % n) / n; P.append([ax @ vec(cos(t) * r * (wob(t, h) if wob else 1), sin(t) * r * (wob(t, h) if wob else 1), h) + at for r, h in pr]); U.append([(i / n * reps, band[0] + (band[1] - band[0]) * l) for l in L])
        s.grid(P, U, mat, tone, loop=True, flip=flip)
    def card(s, p, up, side, w, h, cell, mat=1, n=None, tone=1., root=0.):
        p, up, side = np.asarray(p, float), unit(np.asarray(up, float)), unit(np.asarray(side, float)); p = p - up * root * h; n = unit(np.asarray(n if n is not None else np.cross(side, up), float)); u0, v0, u1, v1 = cell; s.put([p - side * w / 2, p + side * w / 2, p + side * w / 2 + up * h, p - side * w / 2 + up * h], [n] * 4, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], [(0, 1, 2), (0, 2, 3)] if np.dot(np.cross(side, up), n) >= 0 else [(0, 2, 1), (0, 3, 2)], mat, tone, False, True)
    def done(s, reach=1.2, low=.34, rays=40, ground=.35):
        """Bakes the shade: how much sky each corner sees. The ground gives a bit of light back (ground)."""
        V = np.array(s.V); N = np.array(s.N); bvh = BVHTree.FromPolygons([tuple(v) for v in V], s.block, all_triangles=True) if s.block else None; rng = np.random.default_rng(7); d = rng.normal(size=(rays, 3)); d /= np.linalg.norm(d, axis=1, keepdims=True); out = np.empty(len(V)); seen = {}
        for i in range(len(V)):
            key = (*np.round(V[i], 3), *np.round(N[i], 1), s.D[i])
            if key in seen: out[i] = seen[key]; continue
            n = N[i] if not s.D[i] else vec(0, 0, .6); w = d + n * 1.02 if not s.D[i] else d + vec(0, 0, .5); w = w / np.linalg.norm(w, axis=1, keepdims=True); o = V[i] + N[i] * .012; o[2] = max(o[2], .015); O = Vector(o); t = 0
            for q in w:
                hit = bvh.ray_cast(O, Vector(q), reach) if bvh else (None,) * 4; g = o[2] / -q[2] if q[2] < -.01 else 1e9; h = hit[3] if hit[0] is not None else 1e9; m = min(g, h)
                if m >= reach: t += 1
                else: t += (m / reach) ** 1.5 * .6 + (ground if g < h else 0) * (1 - (m / reach) ** 1.5 * .6)
            out[i] = seen[key] = t / len(w)
        c = low + (1 - low) * np.clip(out * 1.12, 0, 1) ** 1.15; return (V.astype(np.float32), N.astype(np.float32), np.array(s.U, np.float32), np.clip(c * np.array(s.K), 0, 1).astype(np.float32), np.array(s.F[0], np.int32).reshape(-1, 3), np.array(s.F[1], np.int32).reshape(-1, 3))
def alike(near, far):
    """A further mesh has few corners to carry its shade, so one that sits in a dark nook would darken a whole roof: lean on the near mesh's shade round about, and match it over all."""
    from scipy.spatial import cKDTree
    V, N, U, S, fb, fl = far; S = S.copy(); size = np.ptp(near[0], axis=0).max(); mean = lambda M, f, q: (lambda a: (a * q[f].mean(1)).sum() / max(1e-9, a.sum()))(np.linalg.norm(np.cross(M[0][f[:, 1]] - M[0][f[:, 0]], M[0][f[:, 2]] - M[0][f[:, 0]]), axis=1))
    for k in (4, 5):
        if not len(near[k]) or not len(far[k]): continue
        a, b = np.unique(near[k]), np.unique(far[k]); t = cKDTree(np.c_[near[0][a] / size, near[1][a] * .35]); d, i = t.query(np.c_[V[b] / size, N[b] * .35], k=min(14, len(a))); w = 1 / (d + .02); S[b] = .4 * S[b] + .6 * (near[3][a][i] * w).sum(1) / w.sum(1); S[b] = np.clip(S[b] * np.clip(mean(near, near[k], near[3]) / mean(far, far[k], S), .75, 1.35), 0, 1)
    return V, N, U, S.astype(np.float32), fb, fl
THINGS = {}
def thing(name, bark, leaf, solid=0, **k):
    def go(f): THINGS[name] = (f, dict(bark=bark, leaves=leaf, solid=solid, turns=0, flutter=0), k); return f
    return go
rows = lambda y0, y1, H=1024, pad=2: (1 - (y1 - pad) / H, 1 - (y0 + pad) / H); cell4 = lambda k, e=.004: (k % 2 * .5 + e, .5 - k // 2 * .5 + e, k % 2 * .5 + .5 - e, 1 - k // 2 * .5 - e)
YB = {k: rows(*v) for k, v in Y_.items()}; end_ = lambda k: (k / 8 + .004, .004, (k + 1) / 8 - .004, .121); BOARD = [rows(448 + 85 * k, 448 + 85 * (k + 1), pad=4) for k in range(3)]
def lump(p, s, k): return k * (sin(p[0] * 2.3 * s + 1.3) * cos(p[1] * 2.9 * s + .7) + .6 * sin(p[1] * 4.7 * s + p[2] * 3.1 * s) + .4 * cos(p[0] * 6.1 * s - p[2] * 5.3 * s))

# ---------------------------------------------------------------- bales
def tufts(m, spots, cells=(0, 1), size=(.14, .30), root=.12):
    for p, out in spots: r = m.R; out = unit(np.asarray(out) + vec(r.gauss(0, .35), r.gauss(0, .35), r.gauss(0, .30))); side = unit(np.cross(out, vec(r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1)))); h = r.uniform(*size); m.card(p, out, side, h * r.uniform(.8, 1.3), h, cell4(r.choice(cells)), n=unit(out + vec(0, 0, .8)), tone=r.uniform(.78, 1), root=root)
@thing('bale.round.a', 'straw', 'straw', .62, reach=.9, seed=1)
@thing('bale.round.b', 'hay', 'hay', .60, reach=.9, seed=2)
def round_(m, seed=1):
    """On its curved side, settled: flat underneath, a bit wider low down, its top gone soft."""
    R, W = (.625, 1.2) if seed == 1 else (.60, 1.18); n, k = ((30, 9), (16, 5), (9, 3))[m.lod]; sag = .075 if seed == 1 else .12
    def warp(p):
        x, y, z = p; z0 = z / R; y = y * (1 + .055 * (1 - z0) * .5 + .04 * (seed == 2)); z = z * (1 - .03 * (z0 > 0) * z0 - .05 * (seed == 2)); z = max(z, -R + sag + .012 * sin(x * 7 + y * 5)); d = lump((x + seed * 3, y, z), 1.6, .010 if m.lod < 2 else .006); r = math.hypot(y, z); y += y / max(r, .05) * d; z += z / max(r, .05) * d * (z0 > -.7); return vec(x + (.03 * z0 * (seed == 2)) + lump((y, z, x), 1.3, .010) * abs(x) / W, y, z + R - sag - .035)
    m.warp = warp; xs = np.linspace(-.5, .5, k); prof = [(R * (1 - (.13 if seed == 1 else .17) * max(0, (abs(x) - .36) / .14) ** 2.2), x * W) for x in xs]; m.lathe(prof, n, rows(0, 512), axis='x', reps=2)
    rr = ((0, .30, .62, .88, 1), (0, .55, 1), (0, 1))[m.lod]; rim = prof[0][0]
    for sd in (-1, 1):
        P = [[(sd * (W / 2 + (.035 * (1 - q) - .05 * (q < .1) if m.lod < 2 else 0) * (1 if q < 1 else 0)), cos(t) * rim * q, sin(t) * rim * q) for q in rr] for t in np.linspace(0, 2 * pi, n + 1)]; P[-1] = P[0]; U = [[(.25 + sd * .244 * q * cos(t), .25 + .244 * q * sin(t)) for q in rr] for t in np.linspace(0, 2 * pi, n + 1)]; m.grid(P, U, loop=True, flip=sd < 0)
    m.warp = None; r = m.R; spots = []
    for i in range((46, 14, 0)[m.lod]):
        t = r.uniform(0, 2 * pi); sd = r.choice((-1, 1)); q = r.uniform(.90, 1.0); p = warp(vec(sd * W * .492, cos(t) * rim * q, sin(t) * rim * q)); spots.append((p, vec(sd * .9, cos(t) * .8, sin(t) * .8 + .1)))
    tufts(m, spots, size=((.09, .22), (.14, .26), (.2, .3))[m.lod], root=.2); spots = []
    for i in range((16, 6, 0)[m.lod]): t = r.uniform(.1, pi - .1); x = r.uniform(-.45, .45); p = warp(vec(x * W, cos(t) * R * .985, sin(t) * R * .985)); a = r.choice((-1, 1)); spots.append((p, vec(r.gauss(0, .3), -sin(t) * a + cos(t) * .22, cos(t) * a + sin(t) * .22)))
    tufts(m, spots, size=(.10, .20)); 
    for i in range((14, 6, 0)[m.lod]): a = r.uniform(0, 2 * pi); q = vec(cos(a) * W * .62, sin(a) * .42, .025 + .02 * r.random()); b = r.uniform(0, 6.3); u_ = vec(cos(b), sin(b), r.gauss(0, .06)); w = r.uniform(.30, .55); m.card(q, u_, np.cross(u_, vec(0, 0, 1)), w, w, cell4(r.choice((2, 3))), n=(0, 0, 1), tone=.9, root=.5)
@thing('bale.wrap.black', 'wrapb', 'hay', .64, reach=.9, seed=3)
@thing('bale.wrap.green', 'wrapg', 'hay', .64, reach=.9, seed=4)
def wrapped(m, seed=3):
    """Stood on its flat end, as they are so the film lasts: soft shoulders, corners of the roll showing through."""
    R, H = (.63, 1.18) if seed == 3 else (.62, 1.22); n = (32, 16, 9)[m.lod]; c = .20
    prof = ((R * .90, -.05), (R * .965, .02), (R * .995, .12), (R, .32), (R * 1.0, H * .55), (R * .995, H - .32), (R * .98, H - .18), (R * .945, H - .095), (R * .885, H - .042), (R * .80, H - .016)) if m.lod == 0 else ((R * .95, -.05), (R, .28), (R, H - .25), (R * .93, H - .08), (R * .80, H - .016)) if m.lod == 1 else ((R * .97, -.05), (R, H - .2), (R * .82, H - .016))
    def warp(p): x, y, z = p; t = math.atan2(y, x); k = 1 + .012 * sin(t * 3 + seed) + .010 * sin(t * 8 + z * 3 + seed) * (m.lod < 2) + .025 * (1 - z / H) ** 2 + .008 * sin(z * 11 + t * 2) * (m.lod == 0); return vec(x * k + .035 * z * (seed == 4), y * k, z + (.018 * sin(x * 4 + seed) + .012 * cos(y * 7)) * (z > .8))
    m.warp = warp; al = [(h + .05) / (H + .05) * .97 if r > R * .85 else 1 for r, h in prof]; m.lathe(prof, n, rows(0, 512), along=al); rr = ((0, .35, .7, 1), (0, .6, 1), (0, 1))[m.lod]; T = np.linspace(0, 2 * pi, n + 1); P = [[(cos(t) * R * .8 * q, sin(t) * R * .8 * q, H - .016 - .035 * (1 - q * q) + (.012 * sin(t * 5) * q * (1 - q) * 4 if m.lod == 0 else 0)) for q in rr] for t in T]; P[-1] = P[0]; m.grid(P, [[(.25 + .243 * q * cos(t), .25 + .243 * q * sin(t)) for q in rr] for t in T], loop=True, flip=True)
    if m.lod < 2:
        t = .627 * 2 * pi; p = warp(vec(cos(t) * R * .97, sin(t) * R * .97, .50)); o = vec(cos(t), sin(t), -.15); tufts(m, [(p + vec(0, 0, m.R.gauss(0, .07)), o) for _ in range((7, 3)[m.lod])], size=(.10, .19), root=.25)
def block(m, L=2.4, W=1.2, H=.9, seed=0, faces='all', tuft=0):
    """One big square bale, standing on z = 0: rounded edges, sides bulging between the strings, one end not quite square. Uses bark.bale."""
    r = random.Random(seed * 7 + 1); d = (3, 1, 0)[m.lod]; nx, ny, nz = ((12, 6, 5), (4, 3, 3), (1, 1, 1))[m.lod]; T, O = m.T, m.O; old = m.warp; ph = r.random() * 9
    sg = lambda v, k: math.copysign(abs(v) ** k, v)
    def warp(p):
        x, y, z = p; a, b, c = x / (L / 2), y / (W / 2), (z - H / 2) / (H / 2)
        if m.lod < 2:
            e = lambda u, v: 1 - .035 * (max(0, abs(u) - .7) / .3) ** 2 - .035 * (max(0, abs(v) - .7) / .3) ** 2; x *= e(b, c); y *= e(a, c); zc = (z - H / 2) * e(a, b) * (e(b, c)); z = zc + H / 2; k = lump((x + ph, y, z + ph), 1.7, .012); x += k * a; y += k * b * 1.3; z += k * c * .7 + (.012 * cos(b * pi * 6) * abs(c) if abs(c) > .8 and m.lod == 0 else 0)
        q = np.array((x + .03 * c * sin(ph), y, z)); return q
    sheets = {'s': (rows(0, 384), (0, 1)), 't': (rows(384, 768), (0, 1)), 'e': (rows(768, 1024), (.003, .497))}; keep = m.warp
    def sheet(o, a, b, na, nb, k, turned=False, flip=False):
        v, u = sheets[k]; o, a, b = map(np.asarray, (o, a, b)); P = [[warp(o + a * i / na + b * j / nb) for j in range(nb + 1)] for i in range(na + 1)]; f = r.random() < .5; U = [[(u[0] + (u[1] - u[0]) * ((1 - i / na) if f else i / na), v[0] + (v[1] - v[0]) * j / nb) for j in range(nb + 1)] for i in range(na + 1)]; m.grid(P, U, flip=flip, tone=r.uniform(.86, 1.02))
    A, B, H_ = L / 2, W / 2, H
    if faces == 'all' or 'f' in faces: sheet((-A, -B, 0), (L, 0, 0), (0, 0, H), nx, nz, 's')
    if faces == 'all' or 'k' in faces: sheet((A, B, 0), (-L, 0, 0), (0, 0, H), nx, nz, 's')
    if faces == 'all' or 'l' in faces: sheet((-A, B, 0), (0, -W, 0), (0, 0, H), ny, nz, 'e')
    if faces == 'all' or 'r' in faces: sheet((A, -B, 0), (0, W, 0), (0, 0, H), ny, nz, 'e')
    if faces == 'all' or 't' in faces: sheet((-A, -B, H), (L, 0, 0), (0, W, 0), nx, ny, 't')
    if tuft:
        sp = []
        for _ in range(tuft):
            x, y, z = r.uniform(-A, A), r.uniform(-B, B), r.uniform(.05, H); f = r.choice('fkltr'); p, o = {'f': (vec(x, -B, z), vec(0, -1, 0)), 'k': (vec(x, B, z), vec(0, 1, 0)), 'l': (vec(-A, y, z), vec(-1, 0, 0)), 'r': (vec(A, y, z), vec(1, 0, 0)), 't': (vec(x, y, H), vec(0, 0, 1))}[f]
            if faces != 'all' and f not in faces: continue
            sp.append((warp(p) - o * .01, o * .55 + vec(r.gauss(0, .5), r.gauss(0, .5), r.gauss(0, .4))))
        return sp
@thing('bale.square', 'bale', 'straw', 1.0, reach=1.)
def square(m):
    m.O = vec(0, 0, -.03); sp = block(m, seed=3, tuft=(44, 14, 0)[m.lod]) or []; tufts(m, sp, size=(.09, .20)); r = m.R; m.O = np.zeros(3)
    for i in range((18, 8, 0)[m.lod]): a = r.uniform(0, 2 * pi); q = vec(max(-1.2, min(1.2, cos(a) * 1.7)) * 1.03, max(-.6, min(.6, sin(a) * .9)) * 1.05, .022 + .02 * r.random()); b = r.uniform(0, 6.3); u_ = vec(cos(b), sin(b), r.gauss(0, .05)); w = r.uniform(.3, .6); m.card(q, u_, np.cross(u_, vec(0, 0, 1)), w, w, cell4(r.choice((2, 3))), n=(0, 0, 1), tone=.9, root=.5)
@thing('straw.loose', 'straw', 'straw', 0, reach=.5)
def loose(m):
    r = m.R
    for i in range((40, 13, 6)[m.lod]):
        a = r.uniform(0, 2 * pi); q = r.random() ** .62 * (.78, .74, .58)[m.lod]; w = r.uniform(.42, .72) * (1, 1.5, 2.3)[m.lod]; b = r.uniform(0, 6.3); u_ = vec(cos(b), sin(b), r.gauss(0, .09)); s_ = vec(-sin(b), cos(b), r.gauss(0, .09)); m.card((cos(a) * q * 1.1, sin(a) * q * .85, .02 + .05 * (1 - q) * r.random() + .012 * r.random()), u_, s_, w, w, cell4(r.choice((2, 3))), n=(0, 0, 1), tone=r.uniform(.72, 1), root=.5)
    if m.lod == 0: tufts(m, [(vec(r.gauss(0, .35), r.gauss(0, .3), .0), vec(r.gauss(0, 1), r.gauss(0, 1), .45)) for _ in range(10)], size=(.12, .22))
@thing('swath', 'swath', 'cut', 0, reach=.6)
def swath(m):
    """Three metres of cut grass as the mower leaves it; both ends run out thin and go past the length, so the next lies over it."""
    r = m.R; L = 3.5; na, nb = ((26, 8), (9, 4), (3, 3))[m.lod]; P, U = [], []
    for i in range(na + 1):
        x = (i / na - .5) * L if m.lod < 2 else (-1.75, -1.2, 1.2, 1.75)[i]; e = min(1, (L / 2 - abs(x)) / .42); e = max(0, e) ** .6; w = .45 * (.86 + .10 * sin(x * 3.1 + 1) + .07 * sin(x * 7.7)) * (.55 + .45 * e); h = .20 * (.80 + .16 * sin(x * 4.3) + .14 * sin(x * 9.1 + 2)) * e; mid = .05 * sin(x * 2.2); P.append([]); U.append([])
        for j in range(nb + 1): t = j / nb * 2 - 1; z = h * (1 - abs(t) ** 2.4) - .035 + (.022 * sin(x * 13 + t * 9) * sin(t * 6 + x * 5) * e * (abs(t) < .95) if m.lod == 0 else 0); P[-1].append((x, mid + t * w, z)); U[-1].append((x * 1.05, t * w * 1.05 * 1.1))
    m.grid(P, U, tone=(.82, .82, .70)[m.lod])
    for i in range((86, 26, 9)[m.lod]):
        x = r.uniform(-.5, .5) * (L - .28) if m.lod < 2 else (i - 4) * .36; t = r.uniform(-1, 1); h = .19 * (1 - abs(t) ** 2.4); b = r.gauss(0, .8) + r.choice((0, pi)); u_ = vec(cos(b), sin(b), r.gauss(.05, .16) * (m.lod < 2)); w = r.uniform(.26, .46) * (1, 1.6, 1.9)[m.lod]; x *= .85 if m.lod == 2 else 1; t *= .5 if m.lod == 2 else 1; m.card((x, .05 * sin(x * 2.2) + t * .43, h * .97 + .012), u_, vec(-sin(b), cos(b), -t * cos(b) * .5), w, w, cell4(r.choice((2, 3))), n=(0, t * .5, 1), tone=r.uniform(.75, 1), root=.5)
    tufts(m, [(vec(r.uniform(-1.5, 1.5), r.uniform(-.4, .4), .08), vec(r.gauss(0, 1), r.gauss(0, 1), .5)) for _ in range((26, 8, 0)[m.lod])], size=(.12, .24))

# ---------------------------------------------------------------- gates and fences
def post(m, x, y, h, r_, lean=(0, 0), sides=None, tone=1., deep=.25):
    s = sides or (9, 6, 4)[m.lod]; top = vec(x + lean[0] * h, y + lean[1] * h, h); a = vec(x, y, 0) - vec(lean[0], lean[1], 1) * deep
    if m.lod == 0: d = unit(top - a); m.tube([a, vec(x, y, .02), (a * .4 + top * .6), top - d * .03, top], [r_ * 1.04, r_ * 1.03, r_, r_ * .97, r_ * .78], s, YB['post'], per=.75, cap=(end_(1), 'end'), tone=tone, wob=.025)
    else: m.tube([a, top], r_, s, YB['post'], per=.75, cap=(end_(1), 'end'), tone=tone)
@thing('gate.steel', 'yard', 'wire', 0, reach=.5, low=.5)
def gate_steel(m):
    """Seven bars, hung on the left and shut on the right. It's been leant on: bowed, and a dint in the bars where something's backed into it."""
    zs = [.16, .27, .385, .51, .66, .84, 1.10]; x0, x1 = -1.68, 1.66; s = (7, 5, 3)[m.lod]; bow = lambda x, z: vec(x, -.028 * cos(x / 1.7 * pi / 2) - .055 * math.exp(-((x - .55) / .28) ** 2) * math.exp(-((z - .72) / .22) ** 2) * (m.lod < 2), z - .012 * (x - x0) / 3.3)
    xs = (np.r_[np.linspace(x0, .1, 4), .3, .45, .55, .68, .85, 1.1, x1], np.array((x0, 0, .55, x1)), np.array((x0, x1)))[m.lod]
    for i, z in enumerate(zs): m.tube([bow(x, z) for x in xs], .021 if i < 6 else .024, s, YB['galv'], per=.8)
    for x in (x0, -.56, .56, x1):
        if m.lod == 2 and abs(x) < 1: m.beam(bow(x, .16), bow(x, 1.10), .035, .012, YB['galv'], up=(0, 1, 0)); continue
        o = vec(0, -.028 if abs(x) < 1 else 0, 0); rr = .024 if abs(x) > 1 else .016; q = [bow(x, z) + o for z in ((.13, .5, .72, 1.12) if m.lod == 0 and x > 0 and x < 1 else (.13, 1.12))]; m.tube(q, rr, s if abs(x) > 1 else 4, YB['galv'], per=.8, cap=(end_(5), 'both') if m.lod == 0 and abs(x) > 1 else None)
    post(m, -1.83, .01, 1.38, .095, (-.008, .01)); post(m, 1.83, .0, 1.30, .09, (.02, -.01), tone=.92)
    if m.lod < 2:
        for z in (.24, 1.02): m.beam((-1.80, 0, z), (-1.66, 0, z), .022, .022, YB['rust']); m.box((x0, 0, z), (.066, .066, .05), YB['galv'], per=2, tone=.9)   # gudgeons and eyes
        m.beam((1.45, -.045, .75), (1.79, -.045, .755), .018, .018, YB['galv']); m.box((1.57, -.036, .75), (.05, .05, .06), YB['galv'], per=2); m.box((1.745, -.075, .755), (.09, .02, .11), YB['rust'], per=2)
        if m.lod == 0: m.tube([(1.50, -.05, .75), (1.50, -.095, .77), (1.50, -.10, .83)], .008, 4, YB['rust']); m.tube([(1.70, .02, .93), (1.78, -.085, .90), (1.86, -.10, .93), (1.93, .0, .94)], .007, 4, YB['rust'])   # and a bit of chain, which is what really keeps it shut
@thing('gate.wood', 'yard', 'wire', 0, reach=.5, low=.45)
def gate_wood(m):
    w0, w1 = -1.60, 1.60; drop = lambda x: -.035 * (x - w0) / 3.2; E = end_(0) if m.lod == 0 else None; r = m.R
    zs = [.20, .37, .555, .76]
    for i, z in enumerate(zs): a = r.gauss(0, .006); m.beam((w0, a, z), (w1, -a, z + drop(w1)), .024, .082, BOARD[i % 3], per=.7, ends=E, segs=(3, 1, 1)[m.lod], bow=(lambda t, i=i: vec(0, .008 * sin(t * 3.1 + i), -.006 * sin(t * pi))) if m.lod == 0 else None)
    m.beam((w0 - .02, 0, 1.06), (w1, 0, 1.04 + drop(w1)), .070, .105, BOARD[1], per=.7, ends=E, taper=.72)
    m.beam((w0, 0, .12), (w0, 0, 1.27), .078, .10, BOARD[0], up=(1, 0, 0), per=.7, ends=E); m.beam((w1, 0, .11), (w1, 0, 1.13), .070, .078, BOARD[2], up=(1, 0, 0), per=.7, ends=E)
    for a, b, y in (((w0 + .05, .17), (-.02, 1.0), .026), ((-.02, .15), (-.02, 1.02), -.026), ((w1 - .05, .14), (.02, .98), .026)): m.beam((a[0], y, a[1]), (b[0], y, b[1]), .022, .075, BOARD[1], up=(0, 0, 1) if a[0] != b[0] else (1, 0, 0), per=.7, ends=E, tone=.9)
    for x, h, l in ((-1.80, 1.45, .008), (1.80, 1.36, -.022)):
        m.beam((x, 0, -.25), (x + l, .01, h - .04), .19, .19, BOARD[0], up=(1, 0, 0), per=.55, tone=.85 if x < 0 else .95); c = vec(x + l, .01, h - .04); q = [c + vec(a * .096, b * .096, 0) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; t = c + vec(0, 0, .055)
        for i in range(4): n = unit(np.cross(q[(i + 1) % 4] - q[i], t - q[i])); m.put([q[i], q[(i + 1) % 4], t], [n] * 3, [(.02, .02), (.11, .02), (.065, .10)], [(0, 1, 2)], 0, .95)
    if m.lod < 2:
        for z in (.30, 1.06): m.beam((w0 - .10, -.045, z), (w0 + .42, -.045, z), .008, .042, YB['rust'], taper=.6); m.beam((w0 - .12, -.03, z), (w0 - .12, -.03, z + .09), .02, .02, YB['rust'], up=(1, 0, 0)); 
        m.beam((w1 - .30, -.045, .80), (w1 + .13, -.045, .80), .010, .030, YB['rust']); m.box((w1 + .10, -.05, .80), (.035, .035, .10), YB['rust'], per=2)
NET, NETF, BARB, BARBF = rows(0, 256, 512, 1), rows(256, 384, 512, 1), rows(388, 444, 512, 1), rows(452, 508, 512, 1)
def netting(m, x0, x1, y=0., z0=.06, z1=.86, barb=1.03, sag=.02, posts=()):
    n = (10, 4, 1)[m.lod]; far = m.lod > 0; xs = np.linspace(x0, x1, n + 1); hump = lambda x, k: k * (cos(x * 4.1 + 1) * .6 + cos(x * 9) * .3) if m.lod < 2 else 0; P = [[(x, y + hump(x, .018) * t, z0 + (z1 - z0) * t - sag * abs(sin((x - .75) / 1.5 * pi)) * t) for t in (0, .5, 1)] for x in xs]; v = NETF if far else NET; m.grid(P, [[(x / 3, v[0] + (v[1] - v[0]) * t) for t in (0, .5, 1)] for x in xs], 1, solid=False, tone=.95)
    if barb: v = BARBF if far else BARB; h = .055 if not far else .05; m.grid([[(x, y - .005, barb - .7 * sag * abs(sin((x - .75) / 1.5 * pi)) + (t - .5) * h) for t in (0, 1)] for x in xs], [[(x / 3 + .13, v[0] + (v[1] - v[0]) * t) for t in (0, 1)] for x in xs], 1, solid=False)
@thing('fence.wire', 'yard', 'wire', 0, reach=.4, low=.5)
def fence_wire(m):
    """Posts a metre and a half apart, half a gap in from each end, so lengths run on. Netting on the field side."""
    post(m, -.75, .055, 1.20, .046, (.02, .015)); post(m, .75, .058, 1.16, .050, (-.03, -.012), tone=.9); netting(m, -1.5, 1.5)
@thing('stile', 'yard', 'wire', 0, reach=.6, low=.45)
def stile(m):
    """Two rails, a step through the fence either way, and a tall post to hold on to; netting off to each side."""
    E = end_(2) if m.lod == 0 else None
    for x, h, l in ((-.55, 1.18, .015), (.55, 1.62, -.012)): m.beam((x, .03, -.25), (x + l, .03, h), .11, .11, BOARD[0], up=(1, 0, 0), per=.7, ends=E, tone=.92)
    post(m, -1.45, .055, 1.18, .046, (.02, 0)); post(m, 1.45, .055, 1.16, .048, (-.02, .01), tone=.9)
    for z, d in ((1.02, .01), (.66, -.012)): m.beam((-.66, -.045, z), (.68, -.045, z + d), .038, .095, BOARD[2], per=.7, ends=E)
    for x, z, w, t in ((-.12, .32, .20, .16), (.20, .55, .20, -.10)):
        m.beam((x - .55 * sin(t), -.55, z), (x + .55 * sin(t), .55, z), .22, .045, BOARD[1], per=.7, ends=E, tone=1.02)
        for sy in (-.42, .42): m.beam((x + sy / .55 * .55 * sin(t), sy, -.2), (x + sy / .55 * .55 * sin(t), sy, z - .02), .09, .09, BOARD[0], up=(1, 0, 0), per=.7, tone=.8)
    netting(m, -1.5, -.55); netting(m, .55, 1.5)

# ================================================================ the yard
LY = dict(side=(0, 104), tread=(104, 232), sheet=(232, 488), hay=(488, 744), weeds=(744, 1000))
def weed(rng, S, kind):
    """A tuft of what grows on a muck heap: 1 long grass, 2 nettles, 3 dock."""
    q = S * 2; im = np.zeros((q, q, 4), np.uint8); L = lambda p, w, c: cv2.polylines(im, [np.round(np.clip(np.array(p), 6, q - 6) * 8).astype(np.int32)], False, (*[float(v) for v in np.clip(c, 0, 255)], 255), w, cv2.LINE_AA, 3)
    for i in range((120, 100, 11, 9)[kind]):
        x, y = q / 2 + rng.normal(0, q * .10), q * .99; a = -pi / 2 + (x - q / 2) / q * 1.3 + rng.normal(0, .13); l = q * rng.uniform(.30, .92); bend = rng.normal(0, .4) + (a + pi / 2) * .5; p = [(x, y)]; k = rng.uniform(.6, 1.15)
        for s in range(8): a += bend / 8; x += cos(a) * l / 8; y += sin(a) * l / 8; p.append((x, y))
        if kind < 2: dry = rng.random() < .3; c = (C(122, 112, 70) if dry else C(84, 94, 52)) * k; L(p, int(rng.integers(4, 9)), c); continue
        L(p, 5, C(96, 84, 56) * k)
        for s in range(1, 8):
            for sd in (-1, 1):
                w = (.10 if kind == 2 else .20) * q * (1.1 - s / 11) * rng.uniform(.7, 1.1); b = -pi / 2 + sd * rng.uniform(.7, 1.6); x0, y0 = p[s]; t = np.linspace(0, 1, 9); wd = w * (.30 if kind == 2 else .20) * np.sin(pi * t ** .7); cx, cy = x0 + cos(b) * w * t, y0 + sin(b) * w * t + .12 * w * t * t; poly = np.r_[np.c_[cx - sin(b) * wd, cy + cos(b) * wd], np.c_[cx + sin(b) * wd, cy - cos(b) * wd][::-1]]; c = (C(66, 88, 44) if kind == 2 else C(92, 104, 48)) * k * rng.uniform(.75, 1.15); cv2.fillPoly(im, [np.round(np.clip(poly, 6, q - 6) * 8).astype(np.int32)], (*[float(v) for v in c], 255), cv2.LINE_AA, 3); L(np.c_[cx, cy], 2, c * 1.3)
    return half(im).astype(np.float32)
@pic
def p_leafyard():
    """Second sheet for the yard: tyre wall, tyre tread, black plastic sheet, a mat of old hay (all solid), then loose straw, long grass, nettles and docks cut out."""
    W = 1024; out = np.zeros((1024, W, 3), np.float32); al = np.ones((1024, W), np.float32); base = C(47, 46, 45); r = np.linspace(0, 1, 104)[:, None]; xx = np.arange(W)[None].astype(np.float32); ring = np.exp(-((r - .10) / .03) ** 2) + np.exp(-((r - .80) / .025) ** 2) + .6 * np.exp(-((r - .86) / .02) ** 2); let = np.zeros((104, W), np.uint8); rng = np.random.default_rng(400)
    for k in range(2):
        for i in range(9): x = 90 + k * 512 + i * 26; cv2.putText(let, chr(int(rng.integers(65, 90))), (x, 62), cv2.FONT_HERSHEY_DUPLEX, .9, 255, 2, cv2.LINE_AA)
    h = ring + cv2.GaussianBlur(let.astype(np.float32) / 510, (0, 0), .8) + .8 * (np.sin(xx / W * 2 * pi * 64) > 0) * (r > .87); mud = fbm(104, W, 40, 401); s = base * (lit(h, .7) * (.85 + .3 * mud))[..., None]; m = (.10 + .55 * np.clip(mud - .35, 0, 1))[..., None]; out[0:104] = s * (1 - m) + C(104, 92, 74) * m
    yy = np.arange(128)[:, None].astype(np.float32); d = np.abs(yy - 64); lug = (((xx + d * 1.1 * np.where(yy > 64, 1, 1)) % 32) < 19) & (d > 4) & (d < 60); h = cv2.GaussianBlur(lug.astype(np.float32), (0, 0), 1.2); mud = fbm(128, W, 26, 403); s = base * ((.55 + .6 * h) * lit(h * 3, .5))[..., None]; m = (.10 + .75 * np.clip(mud - .30, 0, 1) * (1 - .6 * h))[..., None]; out[104:232] = s * (1 - m) + C(100, 86, 66) * m
    f = 9 * noise(256, W, 40, 410, 22) + 3 * noise(256, W, 10, 411, 14) + 1.2 * noise(256, W, 4, 412); d = fbm(256, W, 60, 413); s = C(33, 34, 35) * (lit(f, .9) ** 1.6)[..., None]; m = (.05 + .55 * np.clip(d - .40, 0, 1) + .12 * (noise(256, W, 2, 414) > .72))[..., None]; out[232:488] = s * (1 - m) + C(122, 116, 100) * m
    out[488:744] = half(strands(2048, 512, HAY, 9000, 120, lambda x, y: rng.normal(0, .9), rng, (2, 5)).astype(np.float32)) * (.65 + .6 * fbm(256, W, 50, 416))[..., None]
    for k in range(4): c = weed(rng, 256, k) if k else wisps(STRAW, 430, 256)[2].astype(np.float32); out[744:1000, k * 256:k * 256 + 256] = c[..., :3]; al[744:1000, k * 256:k * 256 + 256] = c[..., 3] / 255
    al[1000:] = 0; png('yard', out, al)
@pic
def p_muck():
    rng = np.random.default_rng(420); s = photo('Ground/farm_soil/farm_soil_diff_2k.jpg', 512, 512, .75, .62); st = strands(1024, 1024, dict(dark=C(40, 32, 22), mid=C(104, 86, 56), light=C(140, 122, 84)), 5200, 70, lambda x, y: rng.uniform(0, pi), rng, (1, 3), base=cv2.resize(s, (1024, 1024)).astype(np.uint8)); jpg('muck', half(st.astype(np.float32)) * (.55 + .8 * fbm(512, 512, 60, 421))[..., None])
SIDE, TREAD, SHEET, HAYB = (rows(*LY[k]) for k in ('side', 'tread', 'sheet', 'hay')); weed_ = lambda k: (k / 4 + .004, 1 - 999 / 1024, (k + 1) / 4 - .004, 1 - 746 / 1024)
def frame(z, spin=0): z = unit(np.asarray(z, float)); x = unit(np.cross(vec(0, 1, 0) if abs(z[1]) < .9 else vec(1, 0, 0), z)); y = np.cross(z, x); return np.column_stack([x * cos(spin) + y * sin(spin), -x * sin(spin) + y * cos(spin), z])
def tyre(m, at, R, w, axis=(0, 0, 1), sides=None, hub=None, hole=True, under=True):
    """An old tyre; axis is through its middle. hub: put a wheel in it (a band of bark.yard)."""
    n = sides or (14, 8, 5)[m.lod]; A = frame(axis, m.R.random() * 6); b = R * .56; t = m.R.uniform(.82, 1.05); h = w / 2; at = np.asarray(at, float)
    if m.lod == 2: m.lathe([(b, h * .9), (R, h * .7), (R, -h * .7), (b, -h * .9)], n, SIDE, 1, A, at, 2, t * .9, along=(.1, .9, .9, .1)); 
    else:
        m.lathe([(R * .965, h * .80), (R, 0), (R * .965, -h * .80)], n, TREAD, 1, A, at, max(2, round(R * 5)), t)
        for sg in ((1, -1) if under else (1,)): m.lathe([(b, sg * h * .82), ((b + R) / 2, sg * h), (R * .965, sg * h * .80)] if sg > 0 else [(R * .965, sg * h * .80), ((b + R) / 2, sg * h), (b, sg * h * .82)], n, SIDE if sg > 0 else SIDE[::-1], 1, A, at, 1, t)
    if hub:
        for sg in (1, -1):
            P = [((b, sg * h * .82), (b * .92, sg * h * .5), (b * .45, sg * h * .42), (b * .32, sg * h * .75), (0.001, sg * h * .78)), ((b, sg * h * .82), (b * .4, sg * h * .5), (.001, sg * h * .7)), ((b, sg * h * .8), (.001, sg * h * .6))][m.lod]; m.lathe(P[::-1] if sg > 0 else P, n, hub, 0, A, at, 1, .9)
    elif hole and m.lod < 2: m.lathe([(b, -h * .82), (b * 1.04, h * .82)], n, SIDE, 1, A, at, 1, .42, along=(.2, .5))
def limp(m, tops, x0, x1, y0, y1, nx, ny, hang, seed, tile=.42):
    """A sheet thrown over something: tops(x, y) is how high the thing is, or None outside it. Past the edge it hangs."""
    P, U = [], []; ex, ey = (x1 - x0) / 2, (y1 - y0) / 2; cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    def spot(i, n, e):   # inside, then two rows down the side
        ins = np.r_[-1.9, -1.45, np.linspace(-1, 1, n), 1.45, 1.9]; return ins[i], n + 4
    N, M_ = nx + 4, ny + 4
    for i in range(N):
        P.append([]); U.append([])
        for j in range(M_):
            a, b = spot(i, nx, ex)[0], spot(j, ny, ey)[0]; oa, ob = max(0, abs(a) - 1), max(0, abs(b) - 1); x, y = cx + math.copysign(min(1, abs(a)), a) * ex, cy + math.copysign(min(1, abs(b)), b) * ey; z = tops(x, y) + (.025, .035, .075)[m.lod]; o = max(oa, ob); fold = .05 * sin((x + y) * 5.1 + seed) + .035 * sin((x - y) * 11 + seed * 2); L = hang * (1 + .35 * sin(x * 1.9 + y * 2.3 + seed))
            if o: s_ = min(1, o / .9); x += math.copysign((.05 + fold * s_ + .02) * (oa > 0), a) ; y += math.copysign((.05 + fold * s_ + .02) * (ob > 0), b); z -= L * s_ + (.0 if min(oa, ob) == 0 else .12 * s_)
            else: z += .03 * sin(x * 3.7 + seed) * cos(y * 4.3) + .02 * sin(x * 8 + y * 7)
            P[-1].append((x, y, z)); U[-1].append(((x + (oa * hang if a > 0 else -oa * hang)) * tile * .6 + .2, SHEET[0] + (SHEET[1] - SHEET[0]) * (.02 + .96 * j / (M_ - 1))))
    m.grid(P, U, 1)
@thing('bale.stack', 'bale', 'yard', 2.6, reach=1.6)
def stack(m):
    """Four along the bottom, four across the top of them, a sheet over that and old tyres to keep it there."""
    r = random.Random(12); keep = m.lod; low = (1, 2, 2)[keep]; k = 0
    for L in range(2):
        for i in range(4):
            if L == 0: x, y, turn, f = (-1.21, 1.21)[i % 2], (-.61, .61)[i // 2], 0, ('f' if i < 2 else 'k') + ('l' if i % 2 == 0 else 'r')
            else: x, y, turn, f = -1.83 + 1.22 * i, 0, pi / 2, 'lr' + ('k' if i == 0 else 'f' if i == 3 else '')
            turn += r.gauss(0, .014); m.T = np.array([[cos(turn), -sin(turn), 0], [sin(turn), cos(turn), 0], [0, 0, 1]]); m.O = vec(x + r.gauss(0, .03), y + r.gauss(0, .035), L * .895 - .03); m.lod = low; block(m, seed=20 + k, faces=('fklr' if keep < 2 else f) + ('t' if keep < 2 and L == 0 else '')); k += 1
    m.lod = keep; m.T, m.O = np.eye(3), np.zeros(3); top = 1.79; nx, ny = ((13, 8), (6, 4), (2, 2))[keep]; limp(m, lambda x, y: top + .03 * sin(x * 2.6), -2.42, 2.42, -1.19, 1.19, nx, ny, .52, 3)
    for x, y, a in ((-1.9, -.7, .1), (-1.2, .55, -.1), (-.45, -.75, .12), (.35, .35, 0), (1.05, -.6, .1), (1.75, .6, -.1), (2.0, -.5, .05), (-2.05, .5, 0)): tyre(m, (x, y, top + .13), r.uniform(.29, .34), .19, (a, .05, 1), (12, 7, 4)[keep], under=False)
    for i in range((20, 8, 0)[keep]): a = r.uniform(0, 2 * pi); x, y = max(-2.5, min(2.5, cos(a) * 3.3)), max(-1.28, min(1.28, sin(a) * 1.8)); b = r.uniform(0, 6.3); w = r.uniform(.4, .7); m.card((x, y, .03 + .02 * r.random()), (cos(b), sin(b), 0), (-sin(b), cos(b), 0), w, w, weed_(0), n=(0, 0, 1), root=.5)
@thing('tyres', 'yard', 'yard', 1.1, reach=.9)
def tyres(m):
    r = random.Random(5); n = (12, 7, 4)[m.lod]; T = [(-.72, -.30, .10, 0, 0), (-.70, -.27, .29, .05, .04), (-.74, -.33, .49, -.08, .05), (.02, -.42, .10, 0, 0), (.06, -.38, .30, .04, -.06), (.70, -.10, .11, 0, 0), (-.30, .38, .10, 0, 0), (-.27, .36, .30, -.05, 0), (-.33, .40, .50, .02, .06), (.45, .55, .11, 0, .0), (-.12, 0, .70, .22, -.16), (.42, .16, .36, -.25, .30)]
    for x, y, z, a, b in T: tyre(m, (x, y, z), r.uniform(.31, .37), r.uniform(.18, .22), (a, b, 1), n, under=z > .6 or z == .36)
    tyre(m, (.98, -.52, .31), .34, .20, (.72, -.62, .30), n); tyre(m, (-1.12, .32, .30), .33, .19, (-.95, .18, .38), n); tyre(m, (.98, .42, .16), .40, .24, (.12, .3, 1), n)
    for i in range((16, 6, 2)[m.lod]): a = r.uniform(0, 6.3); h = r.uniform(.25, .5); m.card((cos(a) * r.uniform(.8, 1.25), sin(a) * r.uniform(.5, .95), 0), (r.gauss(0, .2), r.gauss(0, .2), 1), (cos(a * 3), sin(a * 3), 0), h * 1.1, h, weed_(r.choice((1, 1, 2))), n=(cos(a), sin(a), 1), root=.06)
@thing('trough', 'yard', 'yard', .9, reach=.6)
def trough(m):
    """Galvanised trough on two blocks, ballcock box on the left end, water a hand below the lip, mud where they stand to drink."""
    n = (24, 16, 8)[m.lod]; L, W = 1.22, .31; pw = .22
    def ring(sx, sy, z): return [(math.copysign(abs(cos(t)) ** pw, cos(t)) * sx, math.copysign(abs(sin(t)) ** pw, sin(t)) * sy, z) for t in np.linspace(0, 2 * pi, n + 1)]
    pf = ((L - .07, W - .07, .10), (L - .01, W - .012, .50), (L + .025, W + .025, .51), (L + .028, W + .028, .545), (L - .012, W - .012, .545), (L - .03, W - .03, .44)) if m.lod < 2 else ((L - .07, W - .07, .10), (L + .02, W + .02, .545), (L - .03, W - .03, .44)); R_ = [ring(*q) for q in pf]; g = YB['galv']; vs = np.linspace(0, 1, len(pf)); P = [[R_[j][i] for j in range(len(pf))] for i in range(n + 1)]; m.grid(P, [[(i / n * 4, g[0] + (g[1] - g[0]) * vs[j]) for j in range(len(pf))] for i in range(n + 1)], 0, [[(.95, .95, .95, 1, 1, .6)[j] if m.lod < 2 else (.95, 1, .7)[j] for j in range(len(pf))] for i in range(n + 1)], loop=True)
    w = (.752, .008, .868, .118); a = L - .03; b = W - .03; z = .455; m.quad((-a, -b, z), (a, -b, z), (a, b, z), (-a, b, z), [(w[0], w[1]), (w[2], w[1]), (w[2], w[3]), (w[0], w[3])], tone=1.1)
    m.box((-L + .20, 0, .535), (.40, .60, .05), g, per=1.2, tone=1.0); m.box((-L + .20, 0, .575), (.30, .34, .06), g, per=1.2, tone=.92)
    for x in (-.78, .80): m.box((x, 0, .035), (.24, .66, .19), YB['concrete'], per=.8, tone=.85)
    if m.lod < 2:
        for x in (-.35, .42): m.beam((x, -W - .012, .13), (x, -W - .022, .52), .03, .02, g, up=(0, 1, 0)); m.beam((x, W + .012, .13), (x, W + .022, .52), .03, .02, g, up=(0, 1, 0))
        m.tube([(-L - .16, .1, -.1), (-L - .15, .1, .42), (-L - .10, .1, .55), (-L + .1, .1, .56)], .016, 5, YB['rubber'])
    r = m.R
    for i in range((12, 5, 0)[m.lod]): a = r.uniform(0, 6.3); h = r.uniform(.15, .32); m.card((max(-1.3, min(1.3, cos(a) * 1.7)), max(-.4, min(.4, sin(a) * .7)), 0), (r.gauss(0, .2), r.gauss(0, .2), 1), (cos(a * 3), sin(a * 3), 0), h * 1.2, h, weed_(r.choice((1, 1, 3))), n=(cos(a), sin(a), 1), root=.06)
def heap(m, mat, band, fn, x, y, n, tile=.5):
    """A mound: fn(u, v) over -1..1 squared gives its height, round-cornered to an oval."""
    P, U = [], []
    for i in range(n + 1):
        P.append([]); U.append([])
        for j in range(n + 1):
            a, b = i / n * 2 - 1, j / n * 2 - 1; q = a * math.sqrt(max(0, 1 - b * b / 2)), b * math.sqrt(max(0, 1 - a * a / 2)); X, Y = q[0] * x, q[1] * y; P[-1].append((X, Y, fn(*q))); U[-1].append((X * tile, band[0] + (band[1] - band[0]) * (.5 + q[1] * .48) if band else Y * tile))
    m.grid(P, U, mat)
@thing('feeder', 'yard', 'yard', 1.15, reach=.9)
def feeder(m):
    """Ring feeder: sheeted at the bottom, bars leaning in to a top hoop, half a bale pulled about in it."""
    n = (24, 14, 8)[m.lod]; g = YB['galv']; hoop = lambda r_, z, k, b: m.tube([(cos(t) * r_, sin(t) * r_, z) for t in np.linspace(0, 2 * pi, n + 1)], k, (6, 4, 3)[m.lod], b, per=.8)
    dent = lambda t, h: 1 - .035 * math.exp(-((t - 4.4) / .25) ** 2); m.lathe([(1.05, -.04), (1.05, .50)], n, g, reps=6, wob=dent, tone=.95); m.lathe([(1.035, .50), (1.035, -.04)], n, g, reps=6, wob=dent, tone=.7); hoop(1.045, .52, .02, g); hoop(1.05, .02, .02, YB['rust']); hoop(.98, 1.12, .024, g)
    if m.lod < 2: hoop(1.015, .80, .016, g)
    for i in range((16, 12, 8)[m.lod]):
        t = 2 * pi * (i + .5) / (16, 12, 8)[m.lod]; a = vec(cos(t) * 1.045, sin(t) * 1.045, .5); b = vec(cos(t + .16) * .98, sin(t + .16) * .98, 1.12); m.tube([a, b], .017, (5, 4, 3)[m.lod], g)
    r = m.R; f = lambda a, b: max(-.02, .74 * (1 - (a * a + b * b)) ** .45 + .10 * sin(a * 5 + 1) * cos(b * 4) + .05 * sin(b * 11 + a * 7)) if a * a + b * b < .999 else .18; heap(m, 1, HAYB, f, .99, .99, (11, 6, 3)[m.lod], .5)
    for i in range((46, 14, 0)[m.lod]):
        t = r.uniform(0, 6.3); q = r.random() ** .5; x, y = cos(t) * q * .9, sin(t) * q * .9; b = r.uniform(0, 6.3); w = r.uniform(.3, .5); out = i % 4 == 0; t2 = vec(cos(t) * 1.25, sin(t) * 1.25, .02) if out else vec(x, y, f(x / .99, y / .99) + .02); m.card(t2, (cos(b), sin(b), r.gauss(0, .15)), (-sin(b), cos(b), r.gauss(0, .15)), w, w, weed_(0), n=(0, 0, 1), tone=.8, root=.5)
@thing('trailer', 'yard', 'yard', 2.2, reach=1.3, low=.30)
def trailer(m):
    """Flat bed for bales, 7.2 m of it and 2.4 wide; the drawbar points at -y. Boards gone grey, one missing its corner, straw still on it."""
    E = m.lod == 0; L, W, z = 3.6, 1.2, .98; r = random.Random(9); pn, ru, g = YB['paint'], YB['rust'], YB['galv']
    n = 12
    if m.lod < 2:
        for i in range(n): x = -W + .1 + (2 * W - .2) * i / (n - 1); short = .22 if i == 9 else 0; m.beam((x, -L + .05 + short, z), (x, L - .05 - r.random() * .02, z + r.gauss(0, .003)), (2 * W) / n - .008, .045, BOARD[i % 3], per=.45, ends=end_(i % 4) if E else None, segs=(4, 1)[m.lod], skip='b')
        m.quad((-W, -L, z - .035), (-W, L, z - .035), (W, L, z - .035), (W, -L, z - .035), [(0, BOARD[0][0]), (2, BOARD[0][0]), (2, BOARD[0][1]), (0, BOARD[0][1])], tone=.55)
    else: m.quad((-W, -L, z + .02), (W, -L, z + .02), (W, L, z + .02), (-W, L, z + .02), [(0, BOARD[2][0]), (0, BOARD[0][1]), (3, BOARD[0][1]), (3, BOARD[2][0])], tone=.8)
    for x in (-W - .02, W + .02): m.beam((x, -L, z - .035), (x, L, z - .035), .05, .13, pn, per=.4)
    for y in (-L - .02, L + .02): m.beam((-W - .045, y, z - .035), (W + .045, y, z - .035), .05, .13, pn, per=.4)
    for x in (-.42, .42): m.beam((x, -L, z - .17), (x, L, z - .17), .08, .20, pn, per=.4, segs=(4, 1, 1)[m.lod])
    if m.lod == 0:
        for y in np.linspace(-3, 3, 7): m.beam((-W, y, z - .10), (W, y, z - .10), .05, .08, ru, per=.6, skip='t')
    for y in (.35, 1.42):
        m.beam((-.95, y, .43), (.95, y, .43), .09, .09, ru, per=.6)
        for x in (-.96, .96): tyre(m, (x, y, .43), .43, .30, (1, 0, 0), (18, 10, 6)[m.lod], hub=pn)
        if m.lod < 2:
            for x in (-.42, .42): m.beam((x, y - .12, .55), (x, y + .12, .55), .10, .28, ru, per=.6)
    for sx in (-1, 1): m.beam((sx * .42, -L + .2, z - .20), (sx * .05, -L - 1.35, .56), .09, .12, pn, per=.4)
    m.beam((0, -L - 1.2, .56), (0, -L - 1.52, .55), .08, .06, ru, per=.6, ends=end_(4))
    if m.lod < 2: m.tube([(0, -L - 1.62, .53), (0, -L - 1.62, .57)], .085, 8, ru, cap=(end_(4), 'both')); m.tube([(.16, -L - .85, -.03), (.16, -L - .85, .80)], .035, 6, ru, cap=(end_(4), 'both')); m.box((.16, -L - .85, -.005), (.2, .2, .03), ru); m.beam((.16, -L - .85, .62), (0, -L - .85, .62), .06, .06, ru)
    for x in (-1.12, 0, 1.12): m.beam((x, -L - .01, z), (x, -L - .16, 2.28), .06, .06, pn, up=(0, 1, 0), per=.5)
    for zz in (1.25, 1.58, 1.92, 2.28): t = (zz - z) / 1.3; m.beam((-1.15, -L - .01 - .15 * t - .02, zz), (1.15, -L - .01 - .15 * t - .02, zz), .05 if zz > 2 else .025, .06 if zz > 2 else .10, pn if zz > 2 else BOARD[1], up=(0, .11, 1), per=.45)
    if m.lod < 2:
        m.box((0, L + .06, z - .22), (2.2, .03, .16), pn, per=.4, tone=.9)
        for x in (-.95, .95): m.box((x, L + .085, z - .22), (.16, .03, .10), pn, tone=.6); e = end_(7); y = L + .102; m.quad((x + .07, y, z - .26), (x - .07, y, z - .26), (x - .07, y, z - .18), (x + .07, y, z - .18), [(e[0], e[1]), (e[2], e[1]), (e[2], e[3]), (e[0], e[3])], tone=1.2)
    for i in range((22, 8, 0)[m.lod]): b = r.uniform(0, 6.3); w = r.uniform(.4, .8); u = r.random() * .5; m.card((r.uniform(-1, 1), r.uniform(-3.3, 3.3), z + .035 + .01 * r.random()), (cos(b), sin(b), 0), (-sin(b), cos(b), 0), w, w, weed_(0), n=(0, 0, 1), root=.5, tone=.9)
@thing('roller', 'yard', 'yard', 1.6, reach=.7, low=.3)
def roller(m):
    """Ring roller, three metres of it, left where it was unhitched. Drawbar to -y."""
    ru, pn = YB['rust'], YB['paint']; n = (14, 10, 7)[m.lod]; k = (30, 12, 1)[m.lod]; pf, tn = [(.05, -1.5)], [.6]
    for i in range(k): x = -1.5 + 3 * i / k; w = 3 / k; pf += [(.235, x + w * .06), (.285, x + w * .5)]; tn += [.62 if m.lod < 2 else .85, 1.05]
    pf += [(.235, 1.5), (.05, 1.5)]; tn += [.6, .6]; al = [(i % 2) * .8 + .1 for i in range(len(pf))]; b0 = len(m.V); m.lathe(pf, n, ru, 0, 'x', (0, 0, .255), 3, 1., along=al)
    for i in range(b0, len(m.V)): m.K[i] *= tn[(i - b0) % len(pf)]
    for x in (-1.58, 1.58): m.beam((x, .30, .255), (x, -.55, .47), .05, .12, pn, per=.5, ends=end_(4)); m.box((x, 0, .27), (.09, .16, .16), ru, per=1)
    m.beam((-1.62, -.55, .47), (1.62, -.55, .47), .10, .10, pn, per=.4, ends=end_(4)); m.beam((-1.6, .32, .28), (1.6, .32, .28), .06, .06, pn, per=.4) if m.lod < 2 else None
    for x in (-.75, .75): m.beam((x, -.55, .47), (x * .06, -1.75, .30), .07, .09, pn, per=.5)
    m.beam((0, -1.65, .30), (0, -2.02, .26), .09, .05, ru, per=.6, ends=end_(4)); m.box((0, -1.9, .10), (.12, .22, .28), BOARD[1], per=.8, tone=.8)
    r = m.R
    for i in range((22, 8, 2)[m.lod]): h = r.uniform(.25, .55); a = r.uniform(0, 6.3); m.card((r.uniform(-1.6, 1.6), r.choice((-.35, .33, -.6)) + r.gauss(0, .06), 0), (r.gauss(0, .25), r.gauss(0, .25), 1), (cos(a), sin(a), 0), h * 1.1, h, weed_(r.choice((1, 1, 2))), n=(r.gauss(0, .5), -.3, 1), root=.06)
@thing('sleeper.heap', 'muck', 'yard', 1.6, reach=1.)
def muck(m):
    f = lambda a, b: (-.06 + 1.12 * max(0, 1 - (a * a + b * b)) ** .8 * (.78 + .22 * sin(a * 3 + 1) + .16 * cos(b * 4 + a * 2)) + (.09 * sin(a * 9 + b * 5) * cos(b * 11 - a * 3) + .05 * sin(a * 19) * sin(b * 17) * (m.lod == 0)) * min(1, 3 * (1 - (a * a + b * b)))) if a * a + b * b < 1 else -.06; heap(m, 0, None, f, 2.1, 1.45, (19, 9, 4)[m.lod], .55); r = random.Random(4)
    for i in range((70, 24, 9)[m.lod]):
        t = r.uniform(0, 6.3); q = r.random() ** .45 * .98; q = q if r.random() < .6 else r.uniform(.8, 1); a, b = cos(t) * q, sin(t) * q; h = r.uniform(.22, .55) * (1, 1.4, 1.7)[m.lod]; s_ = r.uniform(0, 6.3); m.card((a * 2.1, b * 1.45, f(a, b)), (a * .4 + r.gauss(0, .15), b * .4 + r.gauss(0, .15), 1), (cos(s_), sin(s_), 0), h * 1.15, h, weed_(r.choice((1, 1, 2, 2, 3, 1))), n=(a, b, 1), root=.08, tone=r.uniform(.8, 1))

# ================================================================ barns
def sheeting(h, w, n, seed, sheets, laps, trap=False):
    """Corrugated sheets seen square on, the ribs running up the picture. n ribs, `sheets` wide, lapped `laps` times. Returns light and a tone for each sheet."""
    xx = np.arange(w)[None].astype(np.float32); yy = np.arange(h)[:, None].astype(np.float32); p = xx / w * n % 1; prof = np.clip(np.sin(p * 2 * pi) * 2.2, -1, 1) if trap else np.sin(p * 2 * pi); li = 1 + .20 * np.cos(p * 2 * pi) * (np.abs(prof) < .98 if trap else 1) + .06 * prof; rng = np.random.default_rng(seed); tone = np.ones((h, w), np.float32); edge = np.zeros((h, w), np.float32)
    for j in range(laps):
        y0, y1 = int(h * j / laps), int(h * (j + 1) / laps)
        for i in range(sheets): tone[y0:y1, int(w * i / sheets):int(w * (i + 1) / sheets)] = rng.uniform(.86, 1.10)
        edge = np.maximum(edge, np.exp(-np.abs(yy - y1 + 3) / 2.2) * np.ones_like(xx))
    for i in range(sheets): edge = np.maximum(edge, .6 * np.exp(-np.abs(xx - w * (i + .01) / sheets) / 1.2) * np.ones_like(yy))
    return (li * tone * (1 - .45 * edge)).astype(np.float32), edge
@pic
def p_dutch():
    """Top 5/8: the curved roof, eaves at the bottom, ridge at the top. Then red-oxide steel, the clean underside, the floor."""
    W = 1024; h = 640; li, edge = sheeting(h, W, 72, 500, 9, 2); yy = np.linspace(0, 1, h)[:, None]; big = fbm(h, W, 70, 501, 150); run = noise(h, W, 3.5, 503, 70); rs = np.clip((big * .7 + run * .5 + .16 * edge + .16 * yy - .69) * 3.4, 0, 1)[..., None]
    zinc = C(128, 130, 126) * (.80 + .35 * fbm(h, W, 40, 505, 90))[..., None]; paint = C(94, 62, 52) * (.75 + .5 * fbm(h, W, 50, 507))[..., None]; wear = np.clip((fbm(h, W, 60, 509, 120) - .52) * 5, 0, 1)[..., None]; c = zinc * (1 - wear) + paint * wear; c = c * (1 - rs) + rust(h, W, 510) * (.8 + .5 * run)[..., None] * rs; det = photo('Metal/worn_corrugated_iron/worn_corrugated_iron_diff_2k.jpg', W, h, 0)[..., :1]; det = np.clip(det / np.maximum(cv2.GaussianBlur(det[..., 0], (0, 0), 9), 1)[..., None], .7, 1.2)
    roof = c * li[..., None] * (.6 + .4 * det); st = grain(64, W, 520, C(82, 56, 48), .35); m = np.clip((fbm(64, W, 30, 521) - .45) * 5, 0, 1)[..., None]; st = st * (1 - m) + rust(64, W, 522) * m; li2, e2 = sheeting(160, W, 72, 530, 9, 1); un = C(108, 108, 102) * (li2 * (.8 + .35 * fbm(160, W, 40, 531)))[..., None]; m = np.clip((fbm(160, W, 26, 533, 60) - .58) * 5, 0, .8)[..., None]; un = un * (1 - m) + rust(160, W, 534) * m
    fl = photo('Ground/raked_dirt/raked_dirt_diff_2k.jpg', 1024, 1024, .7, .8)[:160] * (.7 + .5 * fbm(160, W, 40, 540))[..., None]; jpg('dutch', np.vstack([roof, st, un, fl]))
D_ = dict(roof=rows(0, 640), steel=rows(640, 704), under=rows(704, 864), floor=rows(864, 1024))
def hbeam(m, a, b, w, band, up=(0, 1, 0), per=.5, tone=None):
    """A steel stanchion: two flanges and a web near, a plain square further off."""
    a, b = np.asarray(a, float), np.asarray(b, float); up = np.asarray(up, float)
    if m.lod: m.beam(a, b, w, w, band, up=up, per=per, tone=tone); return
    for s_ in (-1, 1): m.beam(a + up * s_ * w * .46, b + up * s_ * w * .46, w, w * .09, band, up=up, per=per, tone=tone)
    m.beam(a, b, w * .08, w * .85, band, up=up, per=per, tone=tone)
def bale_wall(m, x0, x1, y0, y1, hs, seed, mat=1):
    """Stacked square bales filling a block; hs(i, j) is how many high each pile is. Only faces that can be seen are made."""
    r = random.Random(seed); L, W, H = 2.4, 1.2, .9; nx, ny = round((x1 - x0) / L), round((y1 - y0) / W); v = {k: rows(*q) for k, q in dict(s=(0, 384), t=(384, 768), e=(768, 1024)).items()}; g = lambda i, j: hs(i, j) if 0 <= i < nx and 0 <= j < ny else 0
    if m.lod == 2:
        top = max(g(i, j) for i in range(nx) for j in range(ny))
        for z in range(top):
            I = [i for i in range(nx) if any(g(i, j) > z for j in range(ny))]; J = [j for j in range(ny) if any(g(i, j) > z for i in range(nx))]
            if not I: continue
            a, b, c, d = x0 + min(I) * L, x0 + (max(I) + 1) * L, y0 + min(J) * W, y0 + (max(J) + 1) * W; n = len(I); s_ = v['s']; e = v['e']; q = .9
            for P, u in (([(a, c, 0), (b, c, 0)], n), ([(b, d, 0), (a, d, 0)], n)): m.quad(vec(*P[0]) + (0, 0, z * H), vec(*P[1]) + (0, 0, z * H), vec(*P[1]) + (0, 0, z * H + H), vec(*P[0]) + (0, 0, z * H + H), [(0, s_[0]), (u, s_[0]), (u, s_[1]), (0, s_[1])], mat, q)
            for P, u in (([(b, c, 0), (b, d, 0)], 1), ([(a, d, 0), (a, c, 0)], 1)): m.quad(vec(*P[0]) + (0, 0, z * H), vec(*P[1]) + (0, 0, z * H), vec(*P[1]) + (0, 0, z * H + H), vec(*P[0]) + (0, 0, z * H + H), [(0, s_[0]), (2, s_[0]), (2, s_[1]), (0, s_[1])], mat, q)
            t = v['t']; m.quad((a, c, z * H + H), (b, c, z * H + H), (b, d, z * H + H), (a, d, z * H + H), [(0, t[0]), (n, t[0]), (n, t[1]), (0, t[1])], mat, q)
        return
    for i in range(nx):
        for j in range(ny):
            for z in range(g(i, j)):
                dx, dy, k = r.gauss(0, .035), r.gauss(0, .04), r.uniform(.84, 1.04); f = r.random(); a, b = x0 + i * L + .02 + dx, x0 + (i + 1) * L - .02 + dx; c, d = y0 + j * W + .015 + dy, y0 + (j + 1) * W - .015 + dy; h0, h1 = z * H + .01, z * H + H - .01; s_, e, t = v['s'], v['e'], v['t']; k0 = k * .80; T_ = [k0, k0, k, k]
                if g(i, j - 1) <= z: m.quad((a, c, h0), (b, c, h0), (b, c, h1), (a, c, h1), [(f, s_[0]), (f + 1, s_[0]), (f + 1, s_[1]), (f, s_[1])], mat, T_)
                if g(i, j + 1) <= z: m.quad((b, d, h0), (a, d, h0), (a, d, h1), (b, d, h1), [(f, s_[0]), (f + 1, s_[0]), (f + 1, s_[1]), (f, s_[1])], mat, T_)
                if g(i - 1, j) <= z: m.quad((a, d, h0), (a, c, h0), (a, c, h1), (a, d, h1), [(.004, e[0]), (.496, e[0]), (.496, e[1]), (.004, e[1])], mat, T_)
                if g(i + 1, j) <= z: m.quad((b, c, h0), (b, d, h0), (b, d, h1), (b, c, h1), [(.004, e[0]), (.496, e[0]), (.496, e[1]), (.004, e[1])], mat, T_)
                a2, b2, c2, d2, z2 = x0 + i * L, x0 + (i + 1) * L, y0 + j * W, y0 + (j + 1) * W, z * H + H - .06; q = .16; dk = [(.6, t[0]), (.7, t[0]), (.7, t[1]), (.6, t[1])]   # something dark behind, so no daylight comes through the gaps
                for on, p0, p1 in ((g(i, j - 1) <= z, (a2, c2 + q), (b2, c2 + q)), (g(i, j + 1) <= z, (b2, d2 - q), (a2, d2 - q)), (g(i - 1, j) <= z, (a2 + q, d2), (a2 + q, c2)), (g(i + 1, j) <= z, (b2 - q, c2), (b2 - q, d2))):
                    if on: m.quad((*p0, z * H), (*p1, z * H), (*p1, z2), (*p0, z2), dk, mat, .3)
                if g(i, j) == z + 1: m.quad((a, c, h1), (b, c, h1), (b, d, h1), (a, d, h1), [(f, t[0]), (f + 1, t[0]), (f + 1, t[1]), (f, t[1])], mat, k)
SCAT = lambda k: (.504 + .25 * k, .004, .746 + .25 * k, .246)   # loose straw in the corner of leaf.bales
def strewn(m, n, fx, fy, size, seed):
    r = random.Random(seed)
    for _ in range(n): b = r.uniform(0, 6.3); w = r.uniform(*size); m.card((r.uniform(*fx), r.uniform(*fy), .03 + .03 * r.random()), (cos(b), sin(b), 0), (-sin(b), cos(b), 0), w, w, SCAT(r.randrange(2)), n=(0, 0, 1), root=.5, tone=r.uniform(.8, 1))
@thing('barn.dutch', 'dutch', 'bales', 0, reach=5., low=.30)
def dutch(m):
    """Dutch barn, open all round but for the sheeting under the eaves and the top of each end: four bays, two and a half of them full of straw."""
    L, W, e, rise = 9., 4.5, 5.2, 1.75; st = D_['steel']; nb = 5; bays = np.linspace(-L + .15, L - .15, nb); nt = (14, 8, 4)[m.lod]; nx = (12, 4, 2)[m.lod]; R = (W * W + rise * rise) / (2 * rise); am = math.asin(W / R); arc = lambda t, o=0, k=1.: (math.sin(t * am) * (R + o) * k, e + rise - R + (R + o) * math.cos(t * am))
    ts = np.linspace(-1, 1, nt + 1) * 1.035; v = D_['roof']; sagx = lambda x, t: -.05 * (1 - abs(t)) * abs(sin((x + L) / 4.5 * pi)) - .03 * sin(x * .4 + 1); P = [[(x, arc(t)[0], arc(t)[1] + sagx(x, t)) for t in ts] for x in np.linspace(-L - .25, L + .25, nx + 1)]; U = [[(p[0][0] / 6.2, v[1] - (v[1] - v[0]) * min(1, abs(t) / 1.036)) for t in ts] for p in P]; m.grid(P, U)
    v = D_['under']; m.grid([[(p[0], p[1], p[2] - .05) for p in q] for q in P], [[(p[0][0] / 6.2, v[0] + (v[1] - v[0]) * abs(t) / 1.04) for t in ts] for p in P], flip=True, tone=.8)
    for x in bays:
        for y in (-W + .12, W - .12): hbeam(m, (x, y, -.3), (x, y, e + .02), .20, st)
        if m.lod < 2:
            q = [vec(x, *arc(t, -.16)) for t in np.linspace(-.96, .96, (9, 5)[m.lod])]
            for a, b in zip(q, q[1:]): m.beam(a, b, .09, .10, st, up=(1, 0, 0), per=.5)
            m.beam((x, -W + .1, e - .05), (x, W - .1, e - .05), .05, .07, st, per=.5)
            for y in (-1.6, 1.6): m.beam((x, y, e - .05), (x, *arc(y / R / am * 1.02, -.16)), .05, .05, st, up=(1, 0, 0), per=.5)
    for y in (-W + .12, W - .12): m.beam((-L, y, e - .10), (L, y, e - .10), .08, .16, st, per=.4)
    if m.lod < 2:
        for t in (-.75, -.45, -.15, .15, .45, .75): m.beam((-L - .2, *arc(t, -.09)), (L + .2, *arc(t, -.09)), .07, .09, st, per=.4, skip='t')
    v = D_['roof']; hv = lambda z, z0, z1: v[0] + (v[1] - v[0]) * (.15 + .5 * (z - z0) / (z1 - z0))
    for sy in (-1, 1):   # a skirt of sheets under the eaves; the back one comes lower
        y = sy * (W + .02); z0, z1 = (e - .9 if sy < 0 else e - 2.4), e + .02
        for y_, fl, k in ((y, sy < 0, 1), (y - sy * .03, sy > 0, .8)): m.flat((-L - .02, y_, z0), (L + .02, y_, z0), (L + .02, y_, z1), (-L - .02, y_, z1), (0, hv(z0, z0, z1), 2.95, hv(z1, z0, z1)), (8, 4, 1)[m.lod], 1, tone=k, flip=not fl)
    for sx in (-1, 1):   # and each end closed in above the eaves
        x = sx * (L + .02); q = np.linspace(-1, 1, nt + 1)
        for x_, fl, k in ((x, sx > 0, 1), (x - sx * .03, sx < 0, .8)): m.grid([[(x_, arc(t)[0], z) for z in (e - 1.1, arc(t)[1] - .02)] for t in q], [[(arc(t)[0] / 6.2, v[0] + .02 + (v[1] - v[0]) * .11 * (z - e + 1.1)) for z in (e - 1.1, arc(t)[1])] for t in q], tone=k, flip=not fl)
    f = D_['floor']; m.flat((-L, -W, .02), (L, -W, .02), (L, W, .02), (-L, W, .02), (0, f[0], 3, f[1]), (10, 5, 1)[m.lod], (5, 3, 1)[m.lod], tone=.95)
    H = [[5, 5, 5, 4], [5, 5, 5, 3], [5, 5, 4, 2], [5, 5, 3, 1], [5, 5, 4, 1], [5, 5, 4, 2], [5, 5, 5, 3]]; bale_wall(m, -L + .35, -L + .35 + 9.6, -W + .28, W + .28 - .42, lambda i, j: H[j % 7][i], 77)
    strewn(m, (34, 10, 0)[m.lod], (-.5, 8), (-4, 4), (.9, 1.8), 6); m.T = np.array([[cos(.5), -sin(.5), 0], [sin(.5), cos(.5), 0], [0, 0, 1]]); m.O = vec(4.6, 1.2, 0); s_ = rows(0, 384); bale_wall(m, -1.2, 1.2, -.6, .6, lambda i, j: 1, 5); m.O = vec(6.8, -1.9, 0); m.T = np.eye(3); bale_wall(m, -1.2, 1.2, -.6, .6, lambda i, j: 1, 8)
@pic
def p_shed():
    """Grey fibre-cement roof with its rooflights (top half, ridge at the top), then concrete panel, galvanised steel, green box-profile door sheeting."""
    W, h = 1024, 512; li, edge = sheeting(h, W, 33, 600, 5, 3); li = li ** .8; yy = np.linspace(0, 1, h)[:, None]; lich = np.clip((fbm(h, W, 16, 601) - .56) * 6, 0, 1)[..., None]; dirt = fbm(h, W, 60, 603, 120); moss = np.clip((noise(h, W, 5, 605) * .6 + .5 * edge + .25 * dirt - .72) * 5, 0, .8)[..., None]; c = C(130, 128, 120) * (.74 + .36 * dirt)[..., None]; c = c * (1 - .5 * lich) + C(142, 140, 120) * .5 * lich; c = c * (1 - moss) + C(66, 70, 44) * moss; xx = np.arange(W)[None]; rl = ((xx > W * .405) & (xx < W * .6) & (yy > .22) & (yy < .80))[..., None]; lite = C(150, 154, 142) * (.72 + .4 * dirt)[..., None]; c = np.where(rl, lite * (1 - .5 * moss), c) * li[..., None] * (1 - .12 * yy[..., None])
    b = fbm(128, W, 60, 610); st = noise(128, W, 6, 612, 90); con = C(126, 123, 114) * (.62 + .36 * b + .28 * st)[..., None]; y = np.arange(128)[:, None]; x = np.arange(W)[None]; con *= (1 - .35 * np.exp(-((x % 512 - 2) / 2.) ** 2) - .25 * np.exp(-((y - 64) / 1.2) ** 2))[..., None]; g = np.clip((y / 128 - .62) * 2 + (b - .5) * 1.5, 0, .8)[..., None]; con = con * (1 - g) + C(70, 66, 50) * (.7 + .5 * b)[..., None] * g
    s = C(122, 124, 120) * (.78 + .36 * fbm(128, W, 50, 620))[..., None]; m = np.clip((fbm(128, W, 26, 622) - .60) * 6, 0, .7)[..., None]; s = s * (1 - m) + rust(128, W, 623) * m; li, e = sheeting(256, W, 24, 630, 5, 1, True); d = fbm(256, W, 50, 631, 90); yy = np.linspace(0, 1, 256)[:, None]; sh = C(58, 74, 58) * (li * (.75 + .45 * d))[..., None]; fade = np.clip(.10 + .30 * d + .35 * np.clip(yy - .7, 0, 1), 0, .7)[..., None]; sh = sh * (1 - fade) + C(116, 116, 98) * li[..., None] * fade; m = np.clip((noise(256, W, 4, 633, 40) + .35 * e + .3 * np.clip(yy - .85, 0, 1) - .82) * 5, 0, .8)[..., None]; sh = sh * (1 - m) + rust(256, W, 635) * m
    jpg('shed', np.vstack([c, con, s, sh]))
@pic
def p_boarding():
    """Yorkshire boarding: upright boards with gaps between, clear through."""
    W = 1024; n = 14; p = grain(W, W, 640, C(124, 117, 102), .45).transpose(1, 0, 2).copy(); ph = photo('Wood/wood_planks_grey/wood_planks_grey_diff_2k.jpg', W, W, .3); p = p * .7 + ph / ph.mean() * 34 * np.array([1, 1.02, 1.06], np.float32); a = np.ones((W, W), np.float32); rng = np.random.default_rng(641); yy = np.arange(W) / W
    for i in range(n):
        x0, x1 = round(W * i / n), round(W * (i + 1) / n); g = 11 + int(rng.integers(-2, 3)); a[:, x1 - g:x1] = 0; k = rng.uniform(.74, 1.12); green = max(0, rng.normal(.10, .10)); p[:, x0:x1] = np.roll(p[:, x0:x1], int(rng.integers(0, W)), 0) * k * (1 - green) + C(84, 90, 62) * green * k; e = np.minimum(np.arange(x1 - x0), np.maximum(0, x1 - x0 - g - 1 - np.arange(x1 - x0))); p[:, x0:x1] *= (.6 + .4 * np.clip(e / 4, 0, 1))[None, :, None]
        for y in (.12, .5, .88):
            for dx in (.25, .65): cv2.circle(p, (int(x0 + (x1 - x0 - g) * dx), int(W * y)), 3, (40, 46, 56), -1); cv2.line(p, (int(x0 + (x1 - x0 - g) * dx), int(W * y)), (int(x0 + (x1 - x0 - g) * dx), int(W * y + 26)), tuple(float(v) for v in p[min(W - 1, int(W * y) + 30), x0 + 10] * .7), 2)
    png('boarding', p, a)
S_ = dict(roof=rows(0, 512), con=rows(512, 640), steel=rows(640, 768), door=rows(768, 1024))
@thing('barn.shed', 'shed', 'boarding', 0, reach=5., low=.22)
def shed(m):
    """Portal-frame cattle shed, five bays along x: concrete panels to chest height, gapped boards over, a pair of sliding doors in the front with one left open."""
    L, W, e, pit = 12., 6., 4.2, math.tan(math.radians(14)); rz = e + W * pit; st, con, dr = S_['steel'], S_['con'], S_['door']; bay = 4.8; nx = (15, 5, 1)[m.lod]; nr = (5, 2, 1)[m.lod]; ov = .35; v = S_['roof']
    for sy in (-1, 1):
        Y = np.linspace(0, W + ov, nr + 1); P = [[(x, sy * y, rz + .22 - y * pit - (.02 * sin(x * 1.3) if m.lod < 2 else 0)) for y in Y] for x in np.linspace(-L - .3, L + .3, nx + 1)]; m.grid(P, [[((p[0][0] + L) / bay, v[1] - (v[1] - v[0]) * y / (W + ov)) for y in Y] for p in P], flip=sy > 0, tone=1.3)
        m.grid([[(p[0], p[1], p[2] - .06) for p in q] for q in P], [[((p[0][0] + L) / bay, v[1] - (v[1] - v[0]) * y / (W + ov)) for y in Y] for p in P], flip=sy < 0, tone=.62)
        m.beam((-L - .3, sy * (W + ov + .04), e - ov * pit + .13), (L + .3, sy * (W + ov + .04), e - ov * pit + .13), .13, .10, st, per=.3)
        if m.lod < 2:
            m.beam((-L - .3, sy * .16, rz + .235), (L + .3, sy * .16, rz + .235), .34, .03, con, up=(0, sy * .24, 1), per=.2, tone=.95)
            for x in (-L + .3, L - .3): m.tube([(x, sy * (W + ov + .04), e + .1), (x, sy * (W + .16), e - .35), (x, sy * (W + .16), 0)], .045, (6, 4)[m.lod], st, per=.4)
    fr = np.linspace(-L + .12, L - .12, 6)
    for x in fr:
        for sy in (-1, 1): hbeam(m, (x, sy * (W - .18), -.3), (x, sy * (W - .18), e + .05), .24, st, per=.4); (hbeam(m, (x, sy * (W - .1), e + .02), (x, 0, rz + .02), .22, st, up=(1, 0, 0), per=.4) if m.lod < 2 else None)
    if m.lod < 2:
        for sy in (-1, 1):
            for y in ((1.2, 2.4, 3.6, 4.8) if m.lod == 0 else (2, 4)): m.beam((-L, sy * y, rz + .08 - y * pit), (L, sy * y, rz + .08 - y * pit), .07, .15, st, per=.3, skip='t', tone=.8)
    def wall(a, b, z1, top=None, inside=(0, 0), low=1.5, k=1.):
        """Panel then boards from a to b. top(t): where the boards stop, if it isn't level."""
        a, b, n = vec(*a, 0), vec(*b, 0), vec(*inside, 0); L_ = np.linalg.norm(b - a); q = max(1, round(L_ / 2.4)) if m.lod == 0 else max(1, round(L_ / 4.8)) if m.lod == 1 else (2 if top else 1); d = (b - a) / L_; o = vec(d[1], -d[0], 0)
        m.flat(a, b, b + (0, 0, low), a + (0, 0, low), (0, con[0], L_ / 4.8, con[1]), q, (3, 1, 1)[m.lod], tone=k); m.flat(b + n * .16, a + n * .16, a + n * .16 + (0, 0, low), b + n * .16 + (0, 0, low), (0, con[0], L_ / 4.8, con[1]), q, 1, tone=.75); m.quad(a + (0, 0, low), b + (0, 0, low), b + n * .16 + (0, 0, low), a + n * .16 + (0, 0, low), [(0, con[1] - .02), (L_ / 4.8, con[1] - .02), (L_ / 4.8, con[1]), (0, con[1])])
        T = [top(i / q) if top else z1 for i in range(q + 1)]; P = [[a + d * L_ * i / q + o * .03 + (0, 0, low - .08 + (T[i] - low + .08) * j / 2) for j in range(3)] for i in range(q + 1)]; m.grid(P, [[(L_ * i / q / 2.24 + .3, p[2] / 4.) for p in P[i]] for i in range(q + 1)], 1, tone=k)
    x_ = lambda i: -L + bay * i; wall((x_(0), -W), (x_(1), -W), e, inside=(0, 1)); wall((x_(3), -W), (x_(5), -W), e, inside=(0, 1)); wall((L, W), (-L, W), e, inside=(0, -1))
    gab = lambda t: e + (W - abs(t * 2 - 1) * W) * pit + .1
    wall((-L, W), (-L, -W), e, gab, (1, 0)); wall((L, -W), (L, W), e, gab, (-1, 0))
    for x0, y, k in ((x_(1) - .1, -W - .14, 1), (x_(3) - .55, -W - .24, .95)):   # the doors: one shut across its half of the bay, the other pushed right back
        w = 4.9; z0, z1 = .08, 3.95; q = (4, 2, 1)[m.lod]; m.flat((x0, y, z0), (x0 + w, y, z0), (x0 + w, y, z1), (x0, y, z1), (0, dr[0], w / 5, dr[1]), q, (3, 1, 1)[m.lod], tone=k); m.flat((x0 + w, y + .06, z0), (x0, y + .06, z0), (x0, y + .06, z1), (x0 + w, y + .06, z1), (0, dr[0], w / 5, dr[1]), 1, 1, tone=.7)
        if m.lod < 2:
            for x in (x0, x0 + w): m.beam((x, y + .02, z0), (x, y + .02, z1), .06, .10, st, up=(0, 1, 0), per=.4)
            for z in (z0, z1): m.beam((x0, y + .02, z), (x0 + w, y + .02, z), .06, .10, st, up=(0, 0, 1), per=.4)
    m.beam((x_(1) - .2, -W - .12, 4.08), (x_(4) + .1, -W - .12, 4.08), .18, .14, st, per=.3)
    m.flat((x_(1), -W, 3.95), (x_(3), -W, 3.95), (x_(3), -W, e + .05), (x_(1), -W, e + .05), (0, con[0], 2, con[0] + .03), 2, 1)
    slabs(m, -L, L, -W, W, .03, (con[0], con[0] + (con[1] - con[0]) * .4), .12, ((10, 5, 1)[m.lod], 1), .8)
    for z in (.45, .85, 1.25): m.beam((-L + .3, 1.2, z), (L - .3, 1.2, z), .05, .06, st, per=.3)   # a feed barrier across the inside, so there's something in there to see
    if m.lod < 2:
        for x in np.linspace(-L + .3, L - .3, (21, 6)[m.lod]): m.beam((x, 1.2, 0), (x, 1.2, 1.3), .05, .05, st, up=(0, 1, 0), per=.4)
@pic
def p_byre():
    a = photo('Stone/sandstone_blocks_05/sandstone_blocks_05_diff_2k.jpg', 1024, 1024, .75); a = a / a.mean() * 104; soot = fbm(1024, 1024, 120, 700, 60); fine = noise(1024, 1024, 9, 703); a = a * (.56 + .75 * soot)[..., None] * (.9 + .2 * fine)[..., None]; a = a * .35 + tint(a, C(106, 91, 68), 1) * .65; m = np.clip((fbm(1024, 1024, 34, 705) - .62) * 5, 0, .45)[..., None]; jpg('byre', a * (1 - m) + C(84, 86, 62) * m)
@pic
def p_leafbyre():
    """Stone slates and moss (top half, eaves at the bottom), old tarred plank door, sandstone copings, cobbles, dark."""
    W, h = 1024, 512; rng = np.random.default_rng(710); out = np.zeros((1024, W, 3), np.float32); y = 0; r_ = []; hh = 20
    while y < h: r_.append((int(y), int(min(h, y + hh)))); y += hh; hh *= 1.035
    roof = np.zeros((h, W, 3), np.float32); base = C(100, 97, 92)
    for y0, y1 in r_:
        x = -rng.uniform(0, 30); xs = []
        while x < W: w = rng.uniform(.75, 1.4) * (y1 - y0) * .85 + 8; xs.append((x, x + w)); x += w
        for x0, x1 in xs:
            x0, x1 = int(max(0, x0)), int(min(W, x1)); c = base * rng.uniform(.66, 1.2) + C(14, 8, 0) * rng.uniform(-.6, 1); dy = int(rng.integers(-1, 3)); roof[y0:y1, x0:x1] = c; roof[max(0, y1 - 3 + dy):y1 + dy, x0:x1] *= .42; roof[y0:min(h, y0 + 2), x0:x1] *= .7; roof[y0:y1, x0:x0 + 1] *= .4
    roof *= (.72 + .5 * fbm(h, W, 14, 711))[..., None]; yy = np.linspace(0, 1, h)[:, None]; ms = np.clip((fbm(h, W, 26, 713) * .8 + .35 * noise(h, W, 4, 715) + .16 * yy - .80) * 7, 0, .85)[..., None]; roof = roof * (1 - ms) + C(76, 80, 48) * (.5 + .9 * noise(h, W, 3, 717))[..., None] * ms; li = np.clip((noise(h, W, 6, 719) - .72) * 6, 0, .5)[..., None]; out[:h] = roof * (1 - li) + C(140, 140, 122) * li
    d = np.rot90(grain(W, 256, 720, C(86, 74, 60), .5)[:, :], 1); x = np.arange(W)[None]; gap = np.clip(np.minimum(x % 73, 73 - x % 73) / 3, 0, 1); d = d * (.35 + .65 * gap)[..., None] * (.75 + .5 * fbm(256, W, 40, 722))[..., None]; k = np.array([np.random.default_rng(i // 73).uniform(.7, 1.15) for i in range(W)])[None, :, None]; d = d * k; yy = np.linspace(0, 1, 256)[:, None, None]; out[512:768] = d * (1 - .35 * np.clip(yy - .8, 0, 1) * 5) + C(80, 78, 58) * .4 * np.clip(yy - .8, 0, 1) * 5
    s = fbm(64, W, 30, 730); q = C(118, 106, 84) * (.6 + .6 * s)[..., None] * (1 - .5 * np.exp(-((np.arange(W) % 128 - 2) / 2.) ** 2))[None, :, None]; m = np.clip((fbm(64, W, 18, 732) - .5) * 5, 0, .6)[..., None]; out[768:832] = q * (1 - m) + C(82, 86, 54) * m
    g = np.zeros((128, W), np.float32)
    for _ in range(1500): cv2.ellipse(g, (int(rng.integers(0, W)), int(rng.integers(0, 128))), (int(rng.integers(6, 11)), int(rng.integers(5, 9))), 0, 0, 360, float(rng.uniform(.5, 1)), -1); 
    out[832:960] = C(98, 92, 80) * (lit(cv2.GaussianBlur(g, (0, 0), 1.5) * 3, .6) * (.5 + .5 * g))[..., None]; out[960:] = C(24, 22, 20) * (.7 + .6 * fbm(64, W, 30, 740))[..., None]; png('byre', out, np.ones((1024, W), np.float32))
B2 = dict(slate=rows(0, 512), door=rows(512, 768), cope=rows(768, 832), cobble=rows(832, 960), dark=rows(960, 1024))
@thing('barn.stone', 'byre', 'byre', 0, reach=3.2, low=.24)
def byre(m):
    """Stone byre with a hayloft: cart arch, stable door, slits for air, a loft door in the end; the roof has sagged and grown moss."""
    L, W, e, rz, th = 7., 3., 3.9, 6.35, .55; T = .42   # T: texture repeats a metre
    def wall(xs, zs, holes, at, tone=1.):
        """A wall cut into cells at xs and zs, with the holes left out. at(x, z, d) puts it in place, d deep."""
        for i in range(len(xs) - 1):
            for j in range(len(zs) - 1):
                x0, x1, z0, z1 = xs[i], xs[i + 1], zs[j], zs[j + 1]
                if any(h[0] <= (x0 + x1) / 2 <= h[1] and h[2] <= (z0 + z1) / 2 <= h[3] for h in holes): continue
                k = max(1, round((x1 - x0) / (.85, 2.4, 99)[m.lod])), max(1, round((z1 - z0) / (.8, 2.2, 99)[m.lod])); m.flat(at(x0, z0, 0), at(x1, z0, 0), at(x1, z1, 0), at(x0, z1, 0), (x0 * T, z0 * T, x1 * T, z1 * T), *k, tone=tone)
    arch = (-4.6, -1.7, 0, 2.95); door = (2.3, 3.4, 0, 2.15); slits = [(x, x + .16, 1.5, 2.35) for x in (-6.0, -.6, .75, 4.6, 5.9)] + [(x, x + .16, 2.95, 3.5) for x in (2.75,)]; back = [(x, x + .16, 1.5, 2.35) for x in (-5.6, -3.4, -1.1, 1.2, 3.4, 5.6)]; cuts = lambda H, a, b: sorted({a, b, *[h[0] for h in H], *[h[1] for h in H]}); f = lambda x, z, d: vec(x, -W + d, z); bk = lambda x, z, d: vec(-x, W - d, z)
    if m.lod == 2: slits, back = [], []
    wall(cuts([arch, door, *slits], -L, L), sorted({-.2, e, 2.95, 2.15, *([1.5, 2.35, 3.5] if m.lod < 2 else [])}), [arch, door, *slits], f); wall(cuts(back, -L, L), sorted({-.2, e, *([1.5, 2.35] if m.lod < 2 else [])}), back, bk)
    def reveal(x0, x1, z0, z1, put, d, tone=.9, sill=False):   # the thickness of the wall round a hole
        q = [((x0, z0), (x0, z1)), ((x0, z1), (x1, z1)), ((x1, z1), (x1, z0))] + ([((x1, z0), (x0, z0))] if sill else [])
        for a, b in q: l = abs(a[0] - b[0]) + abs(a[1] - b[1]); m.quad(put(*b, 0), put(*a, 0), put(*a, d), put(*b, d), [(l * T, 0), (0, 0), (0, d * T), (l * T, d * T)], tone=tone)
    dk = B2['dark']
    for H, put in ((slits, f), (back, bk)):
        for x0, x1, z0, z1 in H: reveal(x0, x1, z0, z1, put, .35, .7, True); m.quad(put(x0, z0, .35), put(x1, z0, .35), put(x1, z1, .35), put(x0, z1, .35), [(0, dk[0]), (.1, dk[0]), (.1, dk[1]), (0, dk[1])], 1)
    # the arch: a shallow curve made of cut stones, and an inside you can see into
    x0, x1, z0, z1 = arch; n = (10, 6, 3)[m.lod]; cx = (x0 + x1) / 2; hw = (x1 - x0) / 2; spring = 2.15; A = [(cx - cos(pi * i / n) * hw, spring + sin(pi * i / n) * (z1 - spring - .0)) for i in range(n + 1)]
    for i in range(n):
        a, b = A[i], A[i + 1]; m.quad(f(a[0], a[1], 0), f(b[0], b[1], 0), f(b[0], z1, 0), f(a[0], z1, 0), [(a[0] * T, a[1] * T), (b[0] * T, b[1] * T), (b[0] * T, z1 * T), (a[0] * T, z1 * T)]); m.quad(f(b[0], b[1], 0), f(a[0], a[1], 0), f(a[0], a[1], th), f(b[0], b[1], th), [(b[0] * T, 0), (a[0] * T, 0), (a[0] * T, th * T), (b[0] * T, th * T)], tone=.9)
        if m.lod < 2:
            c = vec(cx, 0, spring - .3); cp = B2['cope']; o = lambda p: (vec(p[0], 0, p[1]) + unit(vec(p[0], 0, p[1]) - c) * .34); p, q = o(a), o(b); u = i * .125 + .01; m.quad(f(a[0], a[1], -.03), f(b[0], b[1], -.03), f(q[0], q[2], -.03), f(p[0], p[2], -.03), [(u, cp[0]), (u + .115, cp[0]), (u + .115, cp[1]), (u, cp[1])], 1, m.R.uniform(.85, 1.1))
    for x, s_ in ((x0, 1), (x1, -1)): q = [f(x, 0, 0), f(x, 0, th), f(x, spring, th), f(x, spring, 0)]; q = q if s_ > 0 else [q[1], q[0], q[3], q[2]]; m.quad(*q, [(0, 0), (th * T, 0), (th * T, spring * T), (0, spring * T)] if s_ > 0 else [(th * T, 0), (0, 0), (0, spring * T), (th * T, spring * T)], tone=.92)
    if m.lod < 2:   # the cart bay: cobbles, back and side walls, loft boards over
        X0, X1 = x0 - .5, x1 + .5; cb = B2['cobble']; d = 4.6; w2, h2 = X1 - X0, 3.0; m.flat(f(X0, .03, -.05), f(X1, .03, -.05), f(X1, .03, d), f(X0, .03, d), (0, cb[0], 1, cb[1]), 4, 5, 1, .9); m.flat(f(X0, 0, d), f(X1, 0, d), f(X1, h2, d), f(X0, h2, d), (0, 0, w2 * T, h2 * T), 3, 3, tone=.7)
        m.flat(f(X0, 0, th), f(X0, 0, d), f(X0, h2, d), f(X0, h2, th), (0, 0, d * T, h2 * T), 4, 2, tone=.8); m.flat(f(X1, 0, d), f(X1, 0, th), f(X1, h2, th), f(X1, h2, d), (0, 0, d * T, h2 * T), 4, 2, tone=.8); dd = B2['door']; m.flat(f(X0, h2, d), f(X1, h2, d), f(X1, h2, th), f(X0, h2, th), (0, dd[0], 1, dd[1]), 2, 3, 1, .6)
    else:   # just the dark, but as deep as the real thing, so you can still walk in
        X0, X1, d = x0 - .5, x1 + .5, 4.6; q = [(0, dk[0]), (1, dk[0]), (1, dk[1]), (0, dk[1])]; m.quad(f(X0, 0, d), f(X1, 0, d), f(X1, 3, d), f(X0, 3, d), q, 1, .8); m.quad(f(X0, 0, th), f(X0, 0, d), f(X0, 3, d), f(X0, 3, th), q, 1, .8); m.quad(f(X1, 0, d), f(X1, 0, th), f(X1, 3, th), f(X1, 3, d), q, 1, .8); m.quad(f(X0, 3, d), f(X1, 3, d), f(X1, 3, th), f(X0, 3, th), q, 1, .8); m.quad(f(X0, .03, 0), f(X1, .03, 0), f(X1, .03, d), f(X0, .03, d), q, 1, 1)
    dd = B2['door']; x0, x1, z0, z1 = door; reveal(*door, f, .30); sp = 1.15; u = .30; m.quad(f(x0, .06, .26), f(x1, .06, .26), f(x1, sp, .26), f(x0, sp, .26), [(0, dd[0]), (u, dd[0]), (u, dd[0] + (dd[1] - dd[0]) * .5), (0, dd[0] + (dd[1] - dd[0]) * .5)], 1); m.quad(f(x0, sp + .03, .22), f(x1, sp + .03, .22), f(x1, z1, .22), f(x0, z1, .22), [(.4, dd[0] + (dd[1] - dd[0]) * .5), (.4 + u, dd[0] + (dd[1] - dd[0]) * .5), (.4 + u, dd[1]), (.4, dd[1])], 1, .95)
    cp = B2['cope']
    if m.lod < 2:
        for x0, x1, z in ((door[0] - .22, door[1] + .22, door[3] + .13), ): m.box((( x0 + x1) / 2, -W + .02, z), (x1 - x0, .16, .27), cp, 1, per=.25)
        for x in (door[0] - .1, door[1] + .1): m.box((x, -W + .03, .06), (.24, .16, .12), cp, 1, per=.3)
    # ends, up to the point; the right one has the loft door
    top = lambda y: e + (rz - e) * (1 - abs(y) / W); loft = (-.55, .55, 3.0, 4.6)
    for sx in (-1, 1):
        g = lambda y, z, d, sx=sx: vec(sx * (L - d), sx * y, z); H = [loft] if sx > 0 else []; wall(cuts(H, -W, W), sorted({-.2, e, *([loft[2]] if H else [])}), H, g); ny = (8, 4, 2)[m.lod]; ys = np.linspace(-W, W, ny + 1)
        for a, b in zip(ys, ys[1:]):
            lo = [max(e, loft[3]) if H and abs(a + b) / 2 < .5 else e] * 2
            m.quad(g(a, lo[0], 0), g(b, lo[1], 0), g(b, max(lo[1], top(b)), 0), g(a, max(lo[0], top(a)), 0), [(a * T, lo[0] * T), (b * T, lo[1] * T), (b * T, max(lo[1], top(b)) * T), (a * T, max(lo[0], top(a)) * T)])
        if H:
            y0, y1, z0, z1 = loft; w = (W * 2 / ny); 
            for a, b in ((-w, y0), (y1, w)): m.quad(g(a, e, -.0), g(b, e, 0), g(b, z1, 0), g(a, z1, 0), [(a * T, e * T), (b * T, e * T), (b * T, z1 * T), (a * T, z1 * T)]) if ny == 8 else None
            m.quad(g(y0, z0, .12), g(y1, z0, .12), g(y1, z1, .12), g(y0, z1, .12), [(.2, dd[0]), (.5, dd[0]), (.5, dd[1]), (.2, dd[1])], 1); reveal(y0, y1, z0, z1, g, .2)
            if m.lod < 2: m.beam(g(0, z1 + .45, .3), g(0, z1 + .45, -.85), .12, .16, dd, 1, per=.1, ends=(.01, dd[0], .06, dd[0] + .05)); m.box(vec(L + .02, 0, z0 - .08), (.2, 1.5, .16), cp, 1, per=.25)
    v = B2['slate']; nx, ns = ((14, 5), (6, 2), (2, 1))[m.lod]; sl = (rz - e) / W; ov = .28; sag = lambda x, t: -(.13 * math.exp(-((x + 1.5) / 2.6) ** 2) + .07 * math.exp(-((x - 4) / 1.5) ** 2)) * (1 - .55 * t) if m.lod < 2 else -.05 * (1 - t) * (abs(x) < 1)
    for sy in (-1, 1):
        tt = np.linspace(0, 1, ns + 1); P = [[(x, sy * t * (W + ov), rz + .15 - t * (W + ov) * sl + sag(x, t) + .02 * sin(x * 2.3 + t * 5) * (m.lod == 0)) for t in tt] for x in np.linspace(-L + .02, L - .02, nx + 1)]; U = [[(p[0][0] / 3.6 + .3 * (sy > 0), v[1] - (v[1] - v[0]) * t) for t in tt] for p in P]; m.grid(P, U, 1, flip=sy > 0)
        m.beam((-L, sy * (W + ov), e - ov * sl + .10), (L, sy * (W + ov), e - ov * sl + .10), .05, .06, cp, 1, per=.2, tone=.55, skip='t'); m.quad(*[(x, y, z) for x, y, z in (((-L, sy * W, e - .02), (L, sy * W, e - .02), (L, sy * (W + ov), e - ov * sl + .10), (-L, sy * (W + ov), e - ov * sl + .10)) if sy > 0 else ((L, sy * W, e - .02), (-L, sy * W, e - .02), (-L, sy * (W + ov), e - ov * sl + .10), (L, sy * (W + ov), e - ov * sl + .10)))], [(0, dk[0]), (1, dk[0]), (1, dk[1]), (0, dk[1])], 1, tone=1, both=True)
        for sx in (-1, 1): m.beam((sx * (L - .12), sy * (W + ov + .05), e - ov * sl + .16), (sx * (L - .12), 0, rz + .24), .34, .15, cp, 1, up=(0, sy * .6, 1), per=.25, ends=(.02, cp[0], .1, cp[1])); 
    xs = np.linspace(-L + .28, L - .28, nx + 1)
    for a, b in zip(xs, xs[1:]): m.beam((a, 0, rz + .17 + sag(a, 0)), (b, 0, rz + .17 + sag(b, 0)), .30, .13, cp, 1, per=.25, tone=.92, skip='b')
def slabs(m, x0, x1, y0, y1, z, band, per, n, tone):
    nx, ny = n; k = max(1, round((y1 - y0) * per * 4)) if m.lod < 2 else 1; ny = max(ny, k); m.grid([[(x, y, z) for y in np.linspace(y0, y1, ny + 1)] for x in np.linspace(x0, x1, nx + 1)], [[((x * per), band[j % 2]) for j in range(ny + 1)] for x in np.linspace(x0, x1, nx + 1)], tone=tone)
@thing('silage.clamp', 'yard', 'yard', 0, reach=2.6, low=.28)
def clamp(m):
    """Three walls of concrete panels, open towards -y: the silage under its black sheet and tyres, the cut face showing and a bit pulled out."""
    L, W, H, th = 7., 4., 2.3, .22; con = YB['concrete']; r = random.Random(31); q = (6, 3, 1)[m.lod]
    def slab(a, b, n):
        a, b, n = vec(*a, 0), vec(*b, 0), vec(*n, 0) * th; l = np.linalg.norm(b - a); k = max(1, round(l / (2.3, 4.6, 99)[m.lod])); z = (0, 0, H); u = (0, con[0], l / 4.5, con[1])
        for j in range(3): c0, c1 = H * j / 3, H * (j + 1) / 3; m.flat(a + (0, 0, c0 - (.2 if j == 0 else 0)), b + (0, 0, c0 - (.2 if j == 0 else 0)), b + (0, 0, c1), a + (0, 0, c1), (u[0] + j * .37, u[1], u[2] + j * .37, u[3]), k, 1, tone=r.uniform(.86, 1.05)); m.flat(b + n + (0, 0, c0), a + n + (0, 0, c0), a + n + (0, 0, c1), b + n + (0, 0, c1), (u[0] + j * .37, u[1], u[2] + j * .37, u[3]), k, 1, tone=r.uniform(.62, .85))
        m.quad(a + z, b + z, b + n + z, a + n + z, [(0, con[0]), (l / 4.5, con[0]), (l / 4.5, con[0] + .03), (0, con[0] + .03)], tone=.95)
        for i in range(max(2, round(l / 2.3)) + 1): # outside ribs
            p = a + (b - a) * min(.985, max(.015, i / max(2, round(l / 2.3)))); o = -n / th
            if m.lod < 2: m.beam(p + o * .10 + (0, 0, -.2), p + o * .06 + (0, 0, H - .1), .18, .22, con, up=o, per=.3, tone=.85); 
    slab((L, W), (-L, W), (0, -1)); slab((-L, W), (-L, -W), (1, 0)); slab((L, -W), (L, W), (-1, 0))
    for sx in (-1, 1): a = sx * L; b = sx * (L - th); p, s_ = (min(a, b), max(a, b)); m.quad((p, -W, -.2), (s_, -W, -.2), (s_, -W, H), (p, -W, H), [(0, con[0]), (.06, con[0]), (.06, con[1]), (0, con[1])])
    slabs(m, -L, L, -W - .6, W if m.lod == 2 else -1.4, .015, con, .22, ((8, 4, 1)[m.lod], 1), .7)
    X = L - th - .02; y0 = -1.9; hill = lambda x, y: (1.75 + .75 * (1 - (x / X) ** 4)) * (1 - .10 * max(0, (y - 1.5) / 2.3)) + (.05 * sin(x * 1.9 + y) + .04 * sin(y * 3 + x * 2.7)) * (m.lod < 2); nx, ny = ((22, 9), (9, 4), (4, 1))[m.lod]; xs = np.linspace(-X, X, nx + 1); ys = np.linspace(y0 - .34, W - th - .02, ny + 1); m.grid([[(x, y + (.10 * sin(x * 4) * (j == 0)), hill(x, y) - (.20 + .10 * sin(x * 5) if j == 0 else 0)) for j, y in enumerate(ys)] for x in xs], [[(x * .22, SHEET[0] + (SHEET[1] - SHEET[0]) * j / ny) for j in range(ny + 1)] for x in xs], 1)
    nf = (4, 2, 1)[m.lod]; m.grid([[(x, y0 + .10 * sin(x * 2.1) * sin(z * 3) - .25 * (1 - z), hill(x, y0) * .95 * z) for z in np.linspace(0, 1, nf + 1)] for x in xs], [[(x * .8, HAYB[int(round(z * nf)) % 2]) for z in np.linspace(0, 1, nf + 1)] for x in xs], 1, [[.62 + .10 * sin(z * 9 + x) for z in np.linspace(0, 1, nf + 1)] for x in xs])
    f = lambda a, b: .42 * max(0, 1 - a * a - b * b) ** .8 * (1 + .3 * sin(a * 7) * cos(b * 5)) - .02; m.O = vec(2.2, -2.5, 0); heap(m, 1, HAYB, f, 1.9, .95, (9, 5, 2)[m.lod], .5); m.O = np.zeros(3)
    n = 0
    for j in range(5):
        for i in range(10):
            if (i * 7 + j * 3) % 9 == 0 or (m.lod == 2 and (i + j) % 2): continue
            x = -X + .6 + (2 * X - 1.2) * (i + .5 * (j % 2) * .9) / 9.5 + r.gauss(0, .16); y = y0 + .28 + j * 1.27 + r.gauss(0, .12); x = max(-X + .4, min(X - .4, x)); y = min(y, W - .7); tyre(m, (x, y, hill(x, y) + .075), r.uniform(.29, .36), .19, (r.gauss(0, .06) + .1 * x / X, r.gauss(0, .06), 1), (8, 5, 4)[m.lod], under=False, hole=m.lod == 0)
    for i in range((26, 9, 0)[m.lod]): h = r.uniform(.25, .6); s_ = r.choice((-1, 1)); a = r.uniform(0, 6.3); p = (s_ * (L + .3), r.uniform(-4, 4)) if r.random() < .5 else (r.uniform(-7, 7), W + .3); m.card((*p, 0), (r.gauss(0, .2), r.gauss(0, .2), 1), (cos(a), sin(a), 0), h * 1.1, h, weed_(r.choice((1, 1, 2, 2, 3))), n=(*(vec(*p) / 8), 1), root=.06)

# ================================================================ the wood
@pic
def p_logs():
    """Bark with its grain along u (top three quarters), and four sawn ends."""
    b = photo('Wood/Bark014/Bark014_2K-JPG_Color.jpg', 1024, 1024, .6, .80, 1)[:768]; b = b * (.65 + .6 * fbm(768, 1024, 90, 800))[..., None]; m = np.clip((fbm(768, 1024, 50, 802) - .60) * 5, 0, .7)[..., None]; b = b * (1 - m) + C(84, 92, 52) * (.6 + .8 * noise(768, 1024, 3, 804))[..., None] * m; ends = []
    for k in range(4):
        yy, xx = np.mgrid[0:256, 0:256].astype(np.float32); ang = np.arctan2(yy - 128, xx - 128); r = np.hypot(xx - 128 + 12 * sin(k * 2), yy - 128 + 9 * cos(k * 3)) * (1 + .04 * np.sin(3 * ang + k) + .02 * np.sin(7 * ang)); R_ = np.hypot(xx - 128, yy - 128); e = C(150, 126, 90) * (.76 + .13 * np.sin(r * (.62 + .08 * k)) + .06 * np.sin(r * 1.9) + .45 * (fbm(256, 256, 30, 810 + k) - .5) + .12 * (noise(256, 256, 2, 820 + k, 14) - .5))[..., None]; e = e * (1 - .28 * np.exp(-(r / 30) ** 2))[..., None]
        for j in range(5): a = j * 1.3 + k; d = np.abs((xx - 128) * sin(a) - (yy - 128) * cos(a) + 3 * np.sin(R_ / 9 + j)); l = ((xx - 128) * cos(a) + (yy - 128) * sin(a)); e *= (1 - .65 * np.exp(-(d / 1.4) ** 2) * (l > 0) * (l < 40 + 16 * j))[..., None]
        rim = np.clip((R_ - 112) / 5, 0, 1)[..., None]; grey = .35 + .3 * fbm(256, 256, 40, 830 + k)[..., None]; e = e * (1 - grey) + C(122, 116, 104) * .85 * grey; ends.append(e * (1 - rim) + C(66, 54, 42) * rim)
    jpg('logs', np.vstack([b, np.hstack(ends)]))
@pic
def p_deadwood():
    """Barkless wood gone silver, bits of bark hanging on, grain along u."""
    g = grain(512, 1024, 840, C(132, 126, 114), .55) * (.7 + .5 * fbm(512, 1024, 70, 842))[..., None]; b = photo('Wood/Bark002/Bark002_2K-JPG_Color.jpg', 1024, 1024, .7, .62, 1)[:512]; m = np.clip((fbm(512, 1024, 90, 844, 50) - .50) * 14, 0, 1); ed = cv2.GaussianBlur(m, (0, 0), 5); g = g * (1 - .45 * ed)[..., None]; c = g * (1 - m[..., None]) + b * m[..., None]; gr = np.clip((fbm(512, 1024, 40, 846) - .60) * 4, 0, .5)[..., None]; jpg('deadwood', c * (1 - gr) + C(86, 94, 62) * gr)
@pic
def p_twigs():
    """Four bare sprays, one or two dead leaves still on."""
    rng = np.random.default_rng(850); cells = []
    for k in range(4):
        q = 1024; im = np.zeros((q, q, 4), np.uint8)
        def go(x, y, a, l, w, d):
            p = [(x, y)]; n = 7; c = C(92, 78, 62) * rng.uniform(.7, 1.15)
            for i in range(n):
                a += rng.normal(0, .13); x += cos(a) * l / n; y += sin(a) * l / n; p.append((x, y))
                if d and i > 0 and rng.random() < .75: go(x, y, a + rng.choice((-1, 1)) * rng.uniform(.4, .95), l * rng.uniform(.35, .6) * (1.1 - i / n * .5), max(4, w * .6), d - 1)
            cv2.polylines(im, [np.round(np.clip(np.array(p), 8, q - 8) * 8).astype(np.int32)], False, (*[float(v) for v in c], 255), int(w), cv2.LINE_AA, 3)
            if rng.random() < .10: cv2.ellipse(im, (int(np.clip(x, 30, q - 30)), int(np.clip(y, 30, q - 30))), (26, 12), float(rng.uniform(0, 180)), 0, 360, (*[float(v) for v in C(112, 82, 50) * rng.uniform(.7, 1.1)], 255), -1, cv2.LINE_AA)
        go(q / 2, q - 8, -pi / 2 + rng.normal(0, .1), q * .92, 13, 3); cells.append(half(im))
    q = quad4(cells); png('twigs', q[..., :3], q[..., 3] / 255)
@pic
def p_bracken():
    """Two bracken fronds side by side, each leaflet drawn; the greens are the fern photograph's own, the second frond is turning."""
    ph = cv2.imread(VEG + 'fern_02/textures/fern_02_diff_2k.jpg').astype(np.float32); s = ph[700:1300, 300:420].reshape(-1, 3); s = s[np.argsort(s.sum(1))]; pal = s[np.linspace(len(s) * .35, len(s) * .97, 40).astype(int)]; rng = np.random.default_rng(860); cells = []
    for k in range(2):
        w, h = 1024, 2048; im = np.zeros((h, w, 4), np.uint8); st = C(120, 124, 62) if k == 0 else C(132, 106, 58); X = lambda t: w / 2 + 26 * sin(t * 3 + k); Y = lambda t: h - 10 - t * (h - 40)
        def leafy(x, y, a, L, turn_):
            """One side branch: a stem with little blunt leaflets both sides."""
            n = max(4, int(L / 15)); dx, dy = cos(a), sin(a)
            for i in range(n):
                t = (i + .5) / n; px, py = x + dx * L * t, y + dy * L * t + .10 * L * t * t; l = (.235 * L * (1 - t) ** .75 + 8) * rng.uniform(.85, 1.1)
                for sd in (-1, 1):
                    b = a + sd * 1.12; c = pal[int(np.clip(rng.normal(.55, .22), 0, .99) * 40)] * (1.25 if sd * dx < 0 else 1.0)
                    if rng.random() < turn_: c = c * .3 + C(140, 104, 50) * .7 * rng.uniform(.7, 1.1)
                    cv2.ellipse(im, (int((px + cos(b) * l / 2) * 8), int((py + sin(b) * l / 2) * 8)), (int(l * 4.4), int(max(3.6, L / n * .40) * 8)), math.degrees(b), 0, 360, (*[float(min(255, v)) for v in c], 255), -1, cv2.LINE_AA, 3)
            q = np.array([(x + dx * L * t, y + dy * L * t + .10 * L * t * t) for t in np.linspace(0, 1, 6)]); cv2.polylines(im, [np.round(q * 8).astype(np.int32)], False, (*[float(v) for v in st * .9], 255), 4, cv2.LINE_AA, 3)
        n = 21
        for i in range(n):
            t = .20 + .80 * (i / n) ** .92; L = w * .47 * min(1, (t - .10) * 6) * (1 - ((t - .2) / .82)) ** .80 + 14
            for sd in (-1, 1): leafy(X(t), Y(t + .008 * sd), -pi / 2 + sd * (1.36 - .45 * t) + rng.normal(0, .04), min(L * rng.uniform(.9, 1.03), w * .47), (.03, .34)[k] * (1.6 - t))
        cv2.polylines(im, [np.round(np.array([(X(t), Y(t)) for t in np.linspace(0, 1, 30)]) * 8).astype(np.int32)], False, (*[float(v) for v in st], 255), 13, cv2.LINE_AA, 3); cells.append(half(im))
    q = np.hstack(cells).astype(np.float32); png('bracken', q[..., :3], q[..., 3] / 255)
SCANS = dict(loga='dead_tree_trunk', logb='dead_tree_trunk_02', stump='tree_stump_01')
@pic
def p_scans():
    for n, f in SCANS.items():
        c = cv2.resize(cv2.imread(f'{VEG}{f}/textures/{f}_diff_2k.jpg'), (1024, 1024), interpolation=cv2.INTER_AREA).astype(np.float32); g = c.mean(2, keepdims=True); jpg(n, (g + (c - g) * dict(loga=.55, logb=.62, stump=.8)[n]) * dict(loga=1.55, logb=.92, stump=1.05)[n])
KEPT = {}
def scan(m, key, tris, up=(0, 0, 0), size=1., tip=0.):
    """A photo-scanned thing brought down to so many triangles, keeping its own picture."""
    import json; f = SCANS[key]; d = f'{VEG}{f}/'
    if key not in KEPT:
        j = json.load(open(f'{d}{f}_2k.gltf')); b = open(f'{d}{f}.bin', 'rb').read()
        def acc(i): a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]; return np.frombuffer(b, {5123: '<u2', 5125: '<u4', 5126: '<f4'}[a['componentType']], a['count'] * n, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, n)
        p = j['meshes'][0]['primitives'][0]; P = acc(p['attributes']['POSITION']).astype(float); P = np.c_[P[:, 0], -P[:, 2], P[:, 1]]; uv = acc(p['attributes']['TEXCOORD_0']).astype(float); fc = acc(p['indices']).reshape(-1, 3).astype(int); _, one, back = np.unique(np.round(P, 5), axis=0, return_index=True, return_inverse=True); P = P @ np.array([[cos(tip), 0, sin(tip)], [0, 1, 0], [-sin(tip), 0, cos(tip)]]).T; KEPT[key] = (P[one], uv, fc, back.reshape(-1))
    P, uv, fc, back = KEPT[key]; me = bpy.data.meshes.new(key); ff = back[fc]; ok = (ff[:, 0] != ff[:, 1]) & (ff[:, 1] != ff[:, 2]) & (ff[:, 0] != ff[:, 2]); me.from_pydata(P.tolist(), [], ff[ok].tolist()); l = me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', uv[fc[ok]].astype('f4').ravel()); o = bpy.data.objects.new(key, me); bpy.context.scene.collection.objects.link(o); md = o.modifiers.new('d', 'DECIMATE'); md.ratio = tris / len(ff[ok]); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = e.to_mesh(); q.calc_loop_triangles()
    V = np.empty(len(q.vertices) * 3); q.vertices.foreach_get('co', V); V = V.reshape(-1, 3); Nn = np.empty(len(q.vertices) * 3); q.vertices.foreach_get('normal', Nn); Nn = Nn.reshape(-1, 3); T = np.array([t.vertices[:] for t in q.loop_triangles]); Lo = np.array([t.loops[:] for t in q.loop_triangles]); u = np.empty(len(q.loops) * 2); q.uv_layers[0].data.foreach_get('uv', u); u = u.reshape(-1, 2); keys = np.c_[T.reshape(-1), np.round(u[Lo.reshape(-1)] * 2048)].astype(int); un, first, inv = np.unique(keys, axis=0, return_index=True, return_inverse=True); vi = T.reshape(-1)[first]; U = u[Lo.reshape(-1)[first]].copy(); U[:, 1] = 1 - U[:, 1]; F = inv.reshape(-1, 3); X = V[vi]
    N = Nn[vi].copy(); c = (P.max(0) + P.min(0)) / 2; m.put((X - vec(c[0], c[1], P[:, 2].min())) * size + up, N, U, F, 0, 1.); bpy.data.objects.remove(o)
@thing('log.a', 'loga', 'twigs', 0, reach=.6)
def log_a(m): scan(m, 'loga', (2500, 700, 150)[m.lod], (0, 0, -.035), 1.25)
TIP = .17   # laid over until both ends bear on the ground
@thing('log.b', 'logb', 'twigs', .5, reach=.9)
def log_b(m): scan(m, 'logb', (2500, 700, 300)[m.lod], (0, 0, -.16), tip=TIP)
@thing('stump.a', 'stump', 'twigs', .45, reach=.7)
def stump(m): scan(m, 'stump', (2000, 600, 140)[m.lod], (0, 0, -.13))
BARKL = rows(0, 768); CUTE = lambda k: (k / 4 + .004, .004, k / 4 + .246, .246)
@thing('log.pile', 'logs', 'yard', 1.3, reach=.9)
def pile(m):
    """Cut timber, two and a half metres long, rolled up against a pair of stakes; ends sawn, no two the same."""
    r = random.Random(3); n = (12, 7, 5)[m.lod]; at = [(-.98, 0), (-.60, 0), (-.20, 0), (.19, 0), (.58, 0), (.99, 0), (-.79, 1), (-.40, 1), (-.01, 1), (.38, 1), (.77, 1), (-.58, 2), (-.19, 2), (.20, 2), (.56, 2), (-.36, 3), (.04, 3)]
    for i, (y, k) in enumerate(at):
        rr = r.uniform(.165, .21); z = .165 + k * .325; dx = r.gauss(0, .10); t = r.gauss(0, .025); L = 1.25 + r.gauss(0, .06); rr *= 1.0; pts = [vec(dx - L, y - t, z), vec(dx, y + r.gauss(0, .015), z + r.gauss(0, .012)), vec(dx + L, y + t, z)]; pts = pts if m.lod == 0 else pts[::2]; u = r.randrange(4); v = r.random() * .3; m.tube(pts, [rr * 1.05, rr, rr * .92][:3] if m.lod == 0 else [rr * 1.05, rr * .92], n, (BARKL[0] + (BARKL[1] - BARKL[0]) * v, BARKL[0] + (BARKL[1] - BARKL[0]) * (v + .7)), per=.45, cap=(CUTE(u), 'both'), tone=r.uniform(.75, 1.05), wob=.03)
    for x in (-.75, .75):
        for y in (-1.27, 1.27): m.tube([(x, y, -.2), (x + .02, y * 1.03, 1.0 + r.random() * .2)], .045, (6, 4, 3)[m.lod], BARKL, per=.5, cap=(CUTE(1), 'both') if m.lod == 0 else None)
    for i in range((16, 6, 2)[m.lod]): h = r.uniform(.25, .5); a = r.uniform(0, 6.3); m.card((r.uniform(-1.3, 1.3), r.choice((-1, 1)) * r.uniform(1.18, 1.4), 0), (r.gauss(0, .2), r.gauss(0, .2), 1), (cos(a), sin(a), 0), h * 1.1, h, weed_(r.choice((1, 1, 2, 3))), n=(0, 0, 1), root=.06)
def limb(m, R, p, d, L, r_, sides, band, twigs, deep=0, size=.55, bend=.12):
    """A dead limb: bends, forks, and ends in bare sprays."""
    n = (5, 3, 2)[m.lod] if deep == 0 else (3, 2, 1)[m.lod]; pts = [p]; rad = [r_]
    for i in range(n): d = unit(d + vec(R.gauss(0, bend), R.gauss(0, bend), R.gauss(0, bend))); p = p + d * L / n; pts.append(p); rad.append(r_ * (1 - .8 * (i + 1) / n))
    m.tube(pts, rad, sides, band, per=.6, tone=R.uniform(.8, 1.05))
    for k in range(twigs):
        i = R.randrange(1, len(pts)); s_ = unit(np.cross(d, vec(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1)))); u = unit(d + s_ * R.uniform(.3, .9)); w = size * R.uniform(.7, 1.2) * (1, 1.5, 2.2)[m.lod]; m.card(pts[i], u, np.cross(u, vec(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))), w, w, cell4(R.randrange(4)), n=unit(s_ + vec(0, 0, 1)), root=.03, tone=R.uniform(.75, 1))
    return pts, d
@thing('branch.heap', 'logs', 'twigs', 0, reach=.7)
def brash(m):
    R = random.Random(8)
    for i in range((26, 14, 9)[m.lod]):
        t = R.gauss(0, .55) + R.choice((0, pi)); L = R.uniform(.9, 1.9); r_ = R.uniform(.014, .045) * (1, 1.1, 1.4)[m.lod]; q = R.random(); c = vec(R.gauss(0, .35), R.gauss(0, .34), 0); z = .04 + (1 - min(1, np.linalg.norm(c) / .95)) * R.uniform(.05, .62); d = vec(cos(t), sin(t), R.gauss(.0, .16)); a = c + vec(0, 0, z) - d * L / 2; a[2] = max(.03, a[2]); limb(m, R, a, d, L, r_, (5, 3, 3)[m.lod], BARKL, (4, 2, 2)[m.lod], size=.62, bend=.10)
    for i in range((22, 9, 6)[m.lod]): t = R.uniform(0, 6.3); q = R.random() ** .5; w = R.uniform(.5, .85) * (1, 1.4, 1.9)[m.lod]; u = vec(cos(t * 3), sin(t * 3), R.gauss(.12, .15)); m.card((cos(t) * q * .95, sin(t) * q * .75, .05 + .30 * (1 - q)), u, vec(-sin(t * 3), cos(t * 3), R.gauss(0, .5)), w, w, cell4(R.randrange(4)), n=(0, 0, 1), root=.5, tone=R.uniform(.6, .9))
@thing('pole.dead', 'deadwood', 'twigs', .22, reach=.6)
def pole(m):
    """What's left of a dead tree: five metres, snapped off, a few limbs."""
    R = random.Random(21); n = (10, 6, 4)[m.lod]; b = (0, 1); sp = [vec(0, 0, -.2), vec(0, 0, .08), vec(.02, .01, .5), vec(.05, .02, 1.6), vec(.02, .05, 2.8), (vec(.09, .02, 3.9)), vec(.14, .06, 4.55)]; rd = [.30, .24, .185, .165, .145, .12, .105]
    if m.lod: sp, rd = sp[::2], rd[::2]
    m.tube(sp, rd, n, (0, .9), per=.45, wob=.07); c = sp[-1]; r_ = rd[-1]   # and the break: long splinters round a hollow
    k = n; ring = []
    for i in range(k):
        a0, a1 = 2 * pi * i / k, 2 * pi * (i + 1) / k; h = (.10 + .55 * max(0, cos((i / k - .3) * 2 * pi)) ** 2 + R.uniform(0, .16)); p0, p1 = c + vec(cos(a0), sin(a0), 0) * r_ * .98, c + vec(cos(a1), sin(a1), 0) * r_ * .98; t = c + vec(cos((a0 + a1) / 2) * r_ * .72, sin((a0 + a1) / 2) * r_ * .72, h); nn = unit(vec(cos((a0 + a1) / 2), sin((a0 + a1) / 2), .2)); u = R.random(); m.put([p0 - (0, 0, .06), p1 - (0, 0, .06), t], [nn] * 3, [(u, .3), (u, .42), (u + .3, .36)], [(0, 1, 2)], 0, 1.05); m.put([p1 - (0, 0, .06), p0 - (0, 0, .06), t - nn * .012], [-nn] * 3, [(u, .3), (u, .42), (u + .3, .36)], [(0, 1, 2)], 0, .6)
    for z, a, L, r2, tw in ((2.35, .4, .9, .05, 3), (3.1, 2.9, 1.35, .055, 5), (3.55, 5.0, .55, .04, 0), (4.05, 1.4, 1.0, .042, 4), (1.5, 4.2, .28, .045, 0)):
        if m.lod == 2 and L < .8: continue
        p = vec(np.interp(z, [q[2] for q in sp], [q[0] for q in sp]), np.interp(z, [q[2] for q in sp], [q[1] for q in sp]), z); pts, d = limb(m, R, p, unit(vec(cos(a), sin(a), .55)), L, r2, (6, 4, 3)[m.lod], (.1, .45), (tw, (tw + 1) // 2, tw // 3)[m.lod], size=.5)
        if L > .8 and m.lod < 2: limb(m, R, pts[len(pts) // 2], unit(d + vec(R.gauss(0, .8), R.gauss(0, .8), .5)), L * .6, r2 * .5, 4, (.1, .4), (3, 1, 0)[m.lod], 1, .42)
    for i in range(5 if m.lod == 0 else 0): a = 2 * pi * i / 5 + .4; m.tube([vec(cos(a) * .15, sin(a) * .15, .22), vec(cos(a) * .30, sin(a) * .30, .05), vec(cos(a) * .48, sin(a) * .48, -.08)], [.09, .07, .03], 5, (.1, .6), per=.6)
@thing('fern.big', 'logs', 'bracken', 0, reach=.5, low=.36)
def fern(m):
    """A clump of bracken: a dozen fronds up and over, the low ones outside and going brown."""
    R = random.Random(6); N = (15, 9, 5)[m.lod]; S = (6, 3, 2)[m.lod]
    for i in range(N):
        a = i * 2.4 + R.gauss(0, .25); inner = i / N; L = R.uniform(.80, 1.10) * (1.05 - .15 * inner); w = L * R.uniform(.50, .60) * (1, 1.25, 1.7)[m.lod]; el = .85 + .50 * inner + R.gauss(0, .08); p = vec(cos(a) * .07, sin(a) * .07, -.03); k = 1 if (i % 4 == 0) else 0; u0, u1 = k * .5 + .004, k * .5 + .496; sd = vec(-sin(a), cos(a), 0); roll = R.gauss(0, .22); P, U, T = [], [], []
        for s_ in range(S + 1):
            t = s_ / S; d = vec(cos(a) * cos(el), sin(a) * cos(el), sin(el)); up = np.cross(d, sd) * -1; up = up if up[2] > 0 else -up; side = unit(sd * cos(roll) + up * sin(roll)); v = .06 * w * sin(pi * min(1, t + .1)); P.append([p - side * w / 2 - up * v, p, p + side * w / 2 - up * v]); U.append([(u0, .004 + .992 * t), ((u0 + u1) / 2, .004 + .992 * t), (u1, .004 + .992 * t)]); T.append([.45 + .55 * min(1, t * 1.7)] * 3); p = p + d * L / S; el -= (1.25 - .25 * inner) / S * (.6 + .9 * t)
        P = np.array(P); P[..., 2] = np.maximum(P[..., 2], .015); g = np.cross(P[1, 1] - P[0, 1], P[0, 2] - P[0, 0]); m.grid(P, U, 1, T, solid=False, flip=g[2] < 0)
@thing('post.old', 'yard', 'yard', .1, reach=.4)
def post_old(m):
    """The last post of a fence that's gone: leaning, split at the top, mossed over, a scrap of wire hanging off it."""
    n = (9, 6, 4)[m.lod]; a, t = vec(0, 0, -.25), vec(.19, .05, 1.02); q = [a, a * .75 + t * .25, a * .45 + t * .55, t - (t - a) * .05, t]; m.tube(q if m.lod == 0 else [a, t], [.066, .064, .058, .054, .038] if m.lod == 0 else .058, n, YB['post'], per=.75, cap=(end_(3), 'end'), tone=.82, wob=.06); R = random.Random(2)
    if m.lod < 2:
        for z, A in ((.80, 1.), (.52, .7)):
            c = a + (t - a) * ((z + .25) / 1.27); m.tube([c + vec(cos(s_) * .066, sin(s_) * .066, .01 * s_) for s_ in np.linspace(0, 5.6, (9, 5)[m.lod])], .0035, 3, YB['rust']); m.tube([c + vec(.06 + .36 * A * sin(s_ * 1.9), -.05 * s_ - .10 * s_ * s_, -.46 * A * s_ ** 1.7 + (.10 * (s_ - 1) if s_ > 1 else 0)) for s_ in np.linspace(0, 1.25, (11, 5)[m.lod])], .004, 3, YB['rust'], per=2)
    for i in range((9, 4, 2)[m.lod]): h = R.uniform(.22, .5); b = R.uniform(0, 6.3); m.card((cos(b * 2) * .09, sin(b * 2) * .09, 0), (R.gauss(0, .2), R.gauss(0, .2), 1), (cos(b), sin(b), 0), h * 1.1, h, weed_(R.choice((1, 1, 1, 2))), n=(cos(b * 2), sin(b * 2), 1), root=.06)

if __name__ == '__main__':
    want = lambda n: not ONLY or n in ONLY
    for n, f in PICS.items():
        if not ONLY or 'pictures' in ONLY or 'pictures:' + n in ONLY: f(); print('picture', n, flush=True)
    for name, (f, sp, k) in THINGS.items():
        if not want(name): continue
        k = dict(k); seed = k.pop('seed', None); M = []
        for lod in range(3):
            m = Made(lod, zlib.crc32(name.encode()) + lod); f(m, seed) if seed is not None else f(m); q = m.done(**k); M.append(q); v, n, _, _, fb, fl = q; t = v[fb]; g = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); bad = int(((g * n[fb].mean(1)).sum(1) < -1e-9).sum())
            if bad: print('  !', name, lod, 'inside out:', bad, 'of', len(fb))
        M = [M[0], alike(M[0], M[1]), alike(M[0], M[2])]; b = write(name, sp, M); V = M[0][0]; print(f'{name:16}', 'x'.join(f'{q:.2f}' for q in V.max(0) - V.min(0)), 'from z %.2f' % V[:, 2].min(), [len(q[4]) + len(q[5]) for q in M], 'corners', len(V), len(b) // 1024, 'KB', flush=True)
