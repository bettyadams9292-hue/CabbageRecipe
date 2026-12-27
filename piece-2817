"""Bakes the sign writer's alphabets (Resources/World/letters.bytes) from open fonts (SIL Open Font Licence, npm @fontsource): each letter's outline, and the same
outline a little smaller and cut into triangles for its face, so Town/Letters.cs can make it stand out from a fascia with a bevelled edge.
Run: python3 letters.py <folder with node_modules/@fontsource>   (pip install fonttools brotli mapbox_earcut numpy skia-pathops)"""
import struct, sys, math, numpy as np, mapbox_earcut as ec, pathops
from fontTools.ttLib import TTFont
from fontTools.pens.recordingPen import DecomposingRecordingPen
ROOT = sys.argv[1] + '/node_modules/@fontsource/'
FACES = {'heavy': 'archivo-black/files/archivo-black-latin-400-normal', 'serif': 'playfair-display/files/playfair-display-latin-800-normal', 'serifItalic': 'playfair-display/files/playfair-display-latin-800-italic',
         'rounded': 'fredoka/files/fredoka-latin-600-normal', 'script': 'lobster/files/lobster-latin-400-normal', 'condensed': 'anton/files/anton-latin-400-normal', 'stencil': 'saira-stencil-one/files/saira-stencil-one-latin-400-normal',
         'italic': 'kanit/files/kanit-latin-800-italic', 'plain': 'oswald/files/oswald-latin-500-normal',
         # What each trade's families would have painted over the door (trades.py FACE).
         'bread': 'shrikhand/files/shrikhand-latin-400-normal', 'slab': 'alfa-slab-one/files/alfa-slab-one-latin-400-normal', 'press': 'staatliches/files/staatliches-latin-400-normal', 'caff': 'oleo-script/files/oleo-script-latin-700-normal', 'crate': 'black-ops-one/files/black-ops-one-latin-400-normal', 'sharp': 'racing-sans-one/files/racing-sans-one-latin-400-normal',
         'bloom': 'berkshire-swash/files/berkshire-swash-latin-400-normal', 'pole': 'rye/files/rye-latin-400-normal', 'paw': 'lilita-one/files/lilita-one-latin-400-normal', 'didone': 'abril-fatface/files/abril-fatface-latin-400-normal', 'deco': 'limelight/files/limelight-latin-400-normal', 'pacific': 'pacifico/files/pacifico-latin-400-normal',
         'brush': 'kaushan-script/files/kaushan-script-latin-400-normal', 'chunky': 'bowlby-one/files/bowlby-one-latin-400-normal', 'lucky': 'luckiest-guy/files/luckiest-guy-latin-400-normal', 'satin': 'satisfy/files/satisfy-latin-400-normal', 'spartan': 'league-spartan/files/league-spartan-latin-700-normal', 'pop': 'poppins/files/poppins-latin-700-normal'}
CHARS = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789&'\u2019!?,.-\u00b7\u00a3%\u00e9/+():"
BEVEL = {'serif': 0.008, 'serifItalic': 0.008, 'script': 0.010, 'plain': 0.013, 'didone': 0.007, 'satin': 0.008, 'brush': 0.009, 'pole': 0.009, 'bloom': 0.010, 'pacific': 0.010, 'deco': 0.009}   # of a capital's height; 0.020 for the rest

def flat(ops, k):
    out, cur = [], []
    def add(p):
        if not cur or math.dist(cur[-1], p) > 1e-4: cur.append(p)
    for op, a in ops:
        a = [(p[0] * k, p[1] * k) for p in a if p is not None] if a else a; round_ = op == 'qCurveTo' and not cur
        if round_: s0 = ((a[-1][0] + a[0][0]) / 2, (a[-1][1] + a[0][1]) / 2); cur = [s0]; a = a + [s0]
        if op == 'moveTo': cur = [a[0]]
        elif op == 'lineTo': add(a[0])
        elif op == 'curveTo':
            p0, (p1, p2, p3) = cur[-1], a; n = max(2, min(7, int(1 + 9 * (math.dist(p0, p1) + math.dist(p1, p2) + math.dist(p2, p3)))))
            for i in range(1, n + 1): t = i / n; s = 1 - t; add(tuple(s**3*p0[j] + 3*s*s*t*p1[j] + 3*s*t*t*p2[j] + t**3*p3[j] for j in (0, 1)))
        elif op == 'qCurveTo':
            pts = a; p0 = cur[-1]
            for i in range(len(pts) - 1):
                c = pts[i]; e = pts[i + 1] if i == len(pts) - 2 else ((pts[i][0] + pts[i+1][0]) / 2, (pts[i][1] + pts[i+1][1]) / 2); n = max(2, min(6, int(1 + 8 * (math.dist(p0, c) + math.dist(c, e)))))
                for q in range(1, n + 1): t = q / n; s = 1 - t; add(tuple(s*s*p0[j] + 2*s*t*c[j] + t*t*e[j] for j in (0, 1)))
                p0 = e
        elif op in ('closePath', 'endPath'):
            if len(cur) > 1 and math.dist(cur[0], cur[-1]) < 1e-4: cur.pop()
            if len(cur) > 2: out.append(cur)
            cur = []
    return out
area = lambda c: sum(c[i-1][0]*c[i][1] - c[i][0]*c[i-1][1] for i in range(len(c))) / 2
def inside(p, c):
    r = False
    for i in range(len(c)):
        (x0, y0), (x1, y1) = c[i-1], c[i]
        if (y0 > p[1]) != (y1 > p[1]) and p[0] < (x1 - x0) * (p[1] - y0) / (y1 - y0) + x0: r = not r
    return r
def inset(c, d):   # c with the inside on its left
    o = []
    for i in range(len(c)):
        a, b, e = c[i-1], c[i], c[(i+1) % len(c)]; u = np.subtract(b, a); v = np.subtract(e, b); u = u / np.linalg.norm(u); v = v / np.linalg.norm(v)
        n = np.array([-u[1] - v[1], u[0] + v[0]]); l = np.linalg.norm(n); n = np.array([-u[1], u[0]]) if l < 1e-3 else n / l; m = d / max(0.45, float(np.dot(n, [-u[1], u[0]]))); o.append((b[0] + n[0]*m, b[1] + n[1]*m))
    return o
out = struct.pack('<i', len(FACES)); total = 0
for name, path in FACES.items():
    f = TTFont(ROOT + path + '.woff2'); gs = f.getGlyphSet(); cmap = f.getBestCmap(); up = f['hmtx']
    p = DecomposingRecordingPen(gs); gs[cmap[ord('H')]].draw(p); top = max(y for op, a in p.value for x, y in a); k = 1 / top; body = b''; n = 0
    for ch in CHARS + ' ':
        if ord(ch) not in cmap:
            if ch != '\u2019': print(name, 'has no', ch)
            continue
        g = cmap[ord(ch)]; p = DecomposingRecordingPen(gs); whole = pathops.Path(); gs[g].draw(whole.getPen(glyphSet=gs)); whole.simplify(fix_winding=True, keep_starting_points=False); whole.draw(p); cs = flat(p.value, k)   # strokes that overlap are joined
        # Which way an outline runs says nothing certain about holes: count how many others it lies in.
        deep = [sum(inside(c[0], o) for o in cs if o is not c) for c in cs]; rings = []
        for c, q in zip(cs, deep):
            if (area(c) > 0) != (q % 2 == 0): c = c[::-1]
            rings.append((c, q))
        verts, inner, tris, ends = [], [], [], []
        for c, q in rings:
            verts += c; inner += inset(c, BEVEL.get(name, 0.020)); ends.append(len(verts))
        start = [0] + ends[:-1]
        for i, (c, q) in enumerate(rings):
            if q % 2: continue
            mine = [i] + [j for j, (h, r) in enumerate(rings) if r == q + 1 and inside(h[0], c)]; idx = [x for j in mine for x in range(start[j], ends[j])]; e = np.cumsum([ends[j] - start[j] for j in mine]).astype(np.uint32)
            t = ec.triangulate_float32(np.array([verts[x] for x in idx], np.float32), e); tris += [idx[x] for x in t]
        body += struct.pack('<HfHHH', ord(ch), up[g][0] * k, len(ends), len(verts), len(tris)) + struct.pack(f'<{len(ends)}H', *ends) + b''.join(struct.pack('<4f', *a, *b) for a, b in zip(verts, inner)) + struct.pack(f'<{len(tris)}H', *tris); n += 1; total += len(verts)
    out += struct.pack('<H', len(name)) + name.encode() + struct.pack('<i', n) + body
open('Assets/HardGraft/Resources/World/letters.bytes', 'wb').write(out); print(len(out), 'bytes', total, 'points')
