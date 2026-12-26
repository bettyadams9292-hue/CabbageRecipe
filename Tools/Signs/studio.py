"""The sign studio: artwork for shop signs, drawn from shapes and open fonts, kept as layers that each stand out from the board by so much (cut acrylic, built-up letters, neon
tube, the glow behind a halo-lit letter). brands.py has the designs; bake.py turns them into Resources/World/logos.bytes for Town/Logos.cs.
Across and up are in heights of the board the logo goes on (1 = the whole fascia); depths are metres."""
import math, functools, glob
from fontTools.ttLib import TTFont
from fontTools.pens.recordingPen import DecomposingRecordingPen
import pathops
from shapely.geometry import Polygon, MultiPolygon, LineString, Point, box, GeometryCollection
from shapely.ops import unary_union
from shapely import affinity as af
FONTS = '/tmp/fonts/node_modules/@fontsource/'
def hexc(c): c = c.lstrip('#'); c = ''.join(a * 2 for a in c) if len(c) == 3 else c; return tuple(int(c[i:i + 2], 16) / 255 for i in (0, 2, 4))
def mix(a, b, t): a, b = hexc(a) if isinstance(a, str) else a, hexc(b) if isinstance(b, str) else b; return tuple(x + (y - x) * t for x, y in zip(a, b))

# ---------------------------------------------------------------- letters
@functools.lru_cache(None)
def font(name):
    fam, _, w = name.partition(':'); w = w or '400'; it = 'italic' if w.endswith('i') else 'normal'; f = TTFont(f'{FONTS}{fam}/files/{fam}-latin-{w.rstrip("i")}-{it}.woff2'); gs = f.getGlyphSet(); cm = f.getBestCmap()
    p = DecomposingRecordingPen(gs); gs[cm[ord('H')]].draw(p); top = max(b for _, a in p.value for q in a if q for b in [q[1]]); return gs, cm, 1 / top, f['hmtx']
def flat(ops, k, fine=9):
    out, cur = [], []
    for op, a in ops:
        a = [(q[0] * k, q[1] * k) for q in a if q is not None] if a else []; ring = op == 'qCurveTo' and not cur
        if ring: s0 = ((a[-1][0] + a[0][0]) / 2, (a[-1][1] + a[0][1]) / 2); cur = [s0]; a = a + [s0]
        if op == 'moveTo': cur = [a[0]]
        elif op == 'lineTo': cur.append(a[0])
        elif op == 'curveTo':
            p0, (p1, p2, p3) = cur[-1], a; n = max(3, min(10, int(2 + fine * (math.dist(p0, p1) + math.dist(p1, p2) + math.dist(p2, p3)))))
            for i in range(1, n + 1): t = i / n; s = 1 - t; cur.append(tuple(s**3 * p0[j] + 3 * s * s * t * p1[j] + 3 * s * t * t * p2[j] + t**3 * p3[j] for j in (0, 1)))
        elif op == 'qCurveTo':
            p0 = cur[-1]
            for i in range(len(a) - 1):
                c = a[i]; e = a[i + 1] if i == len(a) - 2 else ((a[i][0] + a[i + 1][0]) / 2, (a[i][1] + a[i + 1][1]) / 2); n = max(2, min(8, int(2 + fine * (math.dist(p0, c) + math.dist(c, e)))))
                for q in range(1, n + 1): t = q / n; s = 1 - t; cur.append(tuple(s * s * p0[j] + 2 * s * t * c[j] + t * t * e[j] for j in (0, 1)))
                p0 = e
        elif op in ('closePath', 'endPath'):
            if len(cur) > 2: out.append(cur)
            cur = []
    return out
def rings(cs):
    g = Polygon()
    for c in sorted((Polygon(c).buffer(0) for c in cs), key=lambda q: -q.area): g = g.symmetric_difference(c)
    return g.buffer(0)
@functools.lru_cache(None)
def glyph(name, ch):
    gs, cm, k, mtx = font(name)
    if ord(ch) not in cm: ch = {'’': "'", '‘': "'"}.get(ch, ' ')
    g = cm.get(ord(ch), 'space'); path = pathops.Path(); gs[g].draw(path.getPen(glyphSet=gs)); path.simplify(fix_winding=True); p = DecomposingRecordingPen(gs); path.draw(p); return rings(flat(p.value, k)), mtx[g][0] * k
def text(s, name, size=1, x=0, y=0, at='c', track=0, squash=1, slant=0, bold=0, wide=None):
    """A line of lettering with capitals `size` tall, its foot at y; at = l, c or r of x. wide: no wider than this."""
    parts, u = [], 0
    for ch in s:
        g, w = glyph(name, ch)
        if not g.is_empty: parts.append(af.translate(g, u))
        u += w + track
    g = unary_union(parts)
    if bold: g = g.buffer(bold, join_style=1)
    if slant: g = af.affine_transform(g, [1, slant, 0, 1, 0, 0])
    g = af.scale(g, size * squash, size, origin=(0, 0)); a, _, b, _ = g.bounds
    if wide and b - a > wide: q = wide / (b - a); g = af.scale(g, q, q, origin=(0, 0)); a, _, b, _ = g.bounds
    return af.translate(g, x - {'l': a, 'c': (a + b) / 2, 'r': b}[at], y)
def letters(s, name, size=1, x=0, y=0, track=0, move=None):
    """The same, a letter at a time: move(i, n) -> (dx, dy, turn, scale)."""
    out, u, n = [], 0, len(s); 
    for i, ch in enumerate(s):
        g, w = glyph(name, ch); dx, dy, r, k = move(i, n) if move else (0, 0, 0, 1); g = af.scale(g, k, k, origin=(w / 2, 0)); g = af.rotate(g, r, origin=(w / 2, .5)); out.append(af.translate(g, u + dx, dy)); u += w + track
    a = unary_union(out).bounds; return [af.translate(af.scale(g, size, size, origin=(0, 0)), x - (a[0] + a[2]) / 2 * size, y) for g in out]
def arc(s, name, size, r, cx=0, cy=0, mid=90, track=0.05, inside=False):
    """Lettering round a circle, its middle at `mid` degrees; inside: along the bottom, still the right way up."""
    ws = [glyph(name, c) for c in s]; tot = sum(w + track for _, w in ws) * size; u = -tot / 2; out = []
    for g, w in ws:
        c = u + w * size / 2; q = c / r; g = af.translate(af.scale(g, size, size, origin=(0, 0)), -w * size / 2, 0)
        if inside: a = math.radians(mid) + q; g = af.rotate(g, math.degrees(a) + 90, origin=(0, 0)); g = af.translate(g, cx + math.cos(a) * r, cy + math.sin(a) * r)
        else: a = math.radians(mid) - q; g = af.rotate(g, math.degrees(a) - 90, origin=(0, 0)); g = af.translate(g, cx + math.cos(a) * r, cy + math.sin(a) * r)
        out.append(g); u += (w + track) * size
    return unary_union(out)
def bend(g, up=.15, over=None):
    """Bow a line of lettering upwards in the middle."""
    a, _, b, _ = g.bounds; m, h = (a + b) / 2, (b - a) / 2; from shapely import transform; import numpy as np
    return transform(g.segmentize(.06), lambda p: np.c_[p[:, 0], p[:, 1] + up * (1 - ((p[:, 0] - m) / h) ** 2)]).buffer(0)
def grow(g, big=1.5, how=None):
    """Taller towards the ends (big > 1) or the middle (big < 1)."""
    a, y0, b, y1 = g.bounds; m, h = (a + b) / 2, (b - a) / 2; from shapely import transform; import numpy as np
    return transform(g.segmentize(.05), lambda p: np.c_[p[:, 0], y0 + (p[:, 1] - y0) * (1 + (big - 1) * ((p[:, 0] - m) / h) ** 2)]).buffer(0)
def rise(g, k0, k1):
    """Taller from one end to the other, on a level foot."""
    a, y0, b, y1 = g.bounds; from shapely import transform; import numpy as np
    return transform(g.segmentize(.05), lambda p: np.c_[p[:, 0], y0 + (p[:, 1] - y0) * (k0 + (k1 - k0) * (p[:, 0] - a) / (b - a))]).buffer(0)

# ---------------------------------------------------------------- shapes
def disc(x, y, r, ry=None, n=16): return af.scale(Point(x, y).buffer(r, quad_segs=n), 1, (ry or r) / r)
def ring(x, y, r, w): return disc(x, y, r).difference(disc(x, y, r - w))
def poly(*p): return Polygon(p).buffer(0)
def line(p, w, cap='round', join='round'): return LineString(p).buffer(w / 2, quad_segs=6, cap_style=cap, join_style=join)
def spline(p, closed=True, n=7):
    out = []; m = len(p)
    for i in range(m if closed else m - 1):
        a, b, c, d = (p[(i + k) % m] if closed else p[min(max(i + k, 0), m - 1)] for k in (-1, 0, 1, 2))
        for q in range(n): t = q / n; out.append(tuple(.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t**3) for j in (0, 1)))
    return out if closed else out + [p[-1]]
def blob(*p, n=7): return Polygon(spline(p, True, n)).buffer(0)
def curve(p, w, n=7, cap='round'): return line(spline(p, False, n), w, cap)
def rbox(x0, y0, x1, y1, r): return box(x0 + r, y0 + r, x1 - r, y1 - r).buffer(r, quad_segs=6)
def star(x, y, r, n=5, k=.42, turn=90): return Polygon([(x + math.cos(math.radians(turn + i * 180 / n)) * (r if i % 2 == 0 else r * k), y + math.sin(math.radians(turn + i * 180 / n)) * (r if i % 2 == 0 else r * k)) for i in range(2 * n)])
def flip(g, x=0): return af.scale(g, -1, 1, origin=(x, 0))
def move(g, dx, dy=0): return af.translate(g, dx, dy)
def turn(g, a, o=(0, 0)): return af.rotate(g, a, origin=o)
def size(g, k, o=(0, 0)): return af.scale(g, k, k, origin=o)
def fuse(*g): return unary_union([q for q in g])

class Art:
    """Layers, back to front. kind 0: a cut shape standing out; 1: light spilling round a shape onto the board."""
    def __init__(s): s.layers = []
    def add(s, g, col, z=0, d=.012, glow=0, side=None, shine=.42):
        g = g.simplify(.0018).buffer(0); g = MultiPolygon([p for p in (g.geoms if hasattr(g, 'geoms') else [g]) if p.geom_type == 'Polygon' and p.area > 2e-5])
        if not g.is_empty: s.layers.append(dict(kind=0, g=g, col=hexc(col) if isinstance(col, str) else col, side=(hexc(side) if isinstance(side, str) else side) or mix(col, '#000', .45), z=z, d=d, glow=glow, shine=shine))
        return s
    def halo(s, g, col, far=.13, glow=1.6, z=.001): s.layers.append(dict(kind=1, g=g.buffer(.004).simplify(.006), col=hexc(col), far=far, glow=glow, z=z)); return s
    def sign(s, g, col, side=None, d=.045, z=0, glow=.85, edge=None, edgew=.03, halo=None, drop=None, dropc='#000', far=.13):
        """Lettering: an outline behind it, a shade thrown to one side, a glow round it."""
        if halo: s.halo(g if not edge else g.buffer(edgew), halo, far)
        if drop: s.add(fuse(*[move(g.buffer(edgew if edge else 0), drop[0] * t, drop[1] * t) for t in (.25, .5, .75, 1)]), dropc, z, .010, 0)
        if edge: s.add(g.buffer(edgew, join_style=1, quad_segs=3), edge, z + (.006 if drop else 0), .016, 0); z += .020
        return s.add(g, col, z, d, glow, side)
    def neon(s, g, col, w=.05, z=.01, glow=2.2):
        """Tube bent along lines: a coloured glass wall and a white-hot middle."""
        l = [g] if g.geom_type in ('LineString', 'LinearRing') else list(g.geoms); b = unary_union([q.buffer(w / 2, quad_segs=3) for q in l]); s.halo(b, col, w * 2.4, glow * .55, .002); s.add(b, col, z, w * .16, glow); return s.add(unary_union([q.buffer(w * .19, quad_segs=2) for q in l]), mix(col, '#fff', .72), z + w * .16, w * .06, glow * 1.3)
    def put(s, o, k=1, x=0, y=0, dz=0):
        for l in o.layers: q = dict(l); q['g'] = af.translate(af.scale(l['g'], k, k, origin=(0, 0)), x, y); q['z'] += dz; s.layers.append(q | ({'far': l['far'] * k} if l['kind'] else {}))
        return s
    def bounds(s):
        b = [l['g'].bounds for l in s.layers if l['kind'] == 0]; return min(q[0] for q in b), min(q[1] for q in b), max(q[2] for q in b), max(q[3] for q in b)
    def centre(s):
        a, _, b, _ = s.bounds(); return s.shift(-(a + b) / 2, 0)
    def shift(s, dx, dy):
        for l in s.layers: l['g'] = af.translate(l['g'], dx, dy)
        return s

def preview(art, bg, px=150, night=False, pad=.35, w=None, h=1.0):
    """Roughly how it looks, from in front."""
    import numpy as np, cv2; S = 3; W = w or max(3, art.bounds()[2] - art.bounds()[0] + pad * 2); Hh = h + .5; iw, ih = int(W * px * S), int(Hh * px * S); bgc = np.array(hexc(bg)[::-1], np.float32); im = np.zeros((ih, iw, 3), np.float32) + np.array([.32, .34, .36], np.float32) * (.12 if night else 1)
    y0, y1 = int((Hh - h) / 2 * px * S), int((Hh + h) / 2 * px * S); im[y0:y1] = bgc * (.10 if night else .9)
    def T(c): a = np.array(c); return np.round(np.c_[(a[:, 0] + W / 2) * px * S, ih / 2 - (a[:, 1] - .5) * px * S]).astype(np.int32)
    def mask(g):
        m = np.zeros((ih, iw), np.uint8)
        for p in (g.geoms if hasattr(g, 'geoms') else [g]):
            t = np.zeros_like(m); cv2.fillPoly(t, [T(p.exterior.coords)], 255)
            for q in p.interiors: cv2.fillPoly(t, [T(q.coords)], 0)
            m = np.maximum(m, t)
        return m.astype(np.float32) / 255
    for l in art.layers:
        m = mask(l['g']); c = np.array(l['col'][::-1], np.float32)
        if l['kind']: b = cv2.GaussianBlur(m, (0, 0), l['far'] * px * S * .5)[..., None]; im += (c - im) * np.clip(b * (1.1 if night else .28), 0, 1); continue
        if not night: dz = l['z'] + l['d']; k = max(1, int(dz / .62 * px * S * .8)); sh = cv2.GaussianBlur(np.roll(np.roll(m, k, 0), k // 2, 1), (0, 0), max(1, k * .5))[..., None]; im *= 1 - .45 * sh
        im = im * (1 - m[..., None]) + m[..., None] * np.clip(c * (.12 + min(l['glow'], 1.6) * .75 if night else 1), 0, 1.05)
    return cv2.resize(np.clip(im * 255, 0, 255).astype(np.uint8), (iw // S, ih // S), interpolation=cv2.INTER_AREA)
