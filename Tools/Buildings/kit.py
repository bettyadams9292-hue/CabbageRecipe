"""Clean geometry for rebuilt buildings. Everything is in the model's own measure as the game has it: metres, x to the right
of someone standing inside looking out, y up, the front to +z, the floor at 0. A surface's picture runs in real metres, so brick
courses are 75 mm everywhere and carry on round corners. Each piece belongs to a level: 0 is drawn close by only, 1 further, 2 always; 3 takes level 0's place further off."""
import math, struct, numpy as np
RED, DARK, SOOT, BUFF, STONE, SLATE, PAINT, CLAY, RENDER, CONC, WOOD, METAL, DOOR, BACKDOOR, LOCAL, LINTEL = range(16)
TILE = {RED: 1.05, DARK: 1.05, SOOT: 1.65, BUFF: 1.2, STONE: 1.5, SLATE: 1.0, PAINT: 1.0, CLAY: 1.0, RENDER: 1.2, CONC: 1.3, WOOD: 0.6, METAL: 0.5, DOOR: 0.6, BACKDOOR: 0.6, LOCAL: 1.0, LINTEL: 1.0}
V = lambda *a: np.array(a, float)
class Kit:
    def __init__(s): s.P = []; s.N = []; s.T = []; s.U = []; s.C = []; s.S = []; s.tri = {0: [], 1: [], 2: [], 3: []}; s.doors = []; s.rooms = []; s.leaf = -1; s.of = []; s.tint = (1, 1, 1); s.mat = RED; s.level = 2; s.zoom = {}   # zoom: a surface's picture drawn larger, for big plain walls
    def ink(s, mat, tint=(1, 1, 1), level=2): s.mat, s.tint, s.level = mat, tint, level; return s
    def hang(s, kind, hinge, along, out, w, h):
        """A door that opens: what's drawn from here until k.leaf = -1 swings on it. kind: 'f' front, 'b' back, 's' shed or planked, 'g' up-and-over, 'w' a works or shop door.
        hinge: the inside bottom corner it turns on (an up-and-over's is the middle of its top edge); along: from there towards the latch; out: which way is outside."""
        s.doors.append([kind, V(*hinge), V(*along), V(*out), w, h]); s.leaf = len(s.doors) - 1
    def poly(s, pts, n=None, u=None, shift=(0, 0), smooth=None):
        """A flat piece, its corners in order; n is which way it faces. u: the way the picture runs along it (level, unless said)."""
        pts = [np.asarray(p, float) for p in pts]; f = np.zeros(3)
        for i in range(len(pts)): f += np.cross(pts[i] - pts[0], pts[(i + 1) % len(pts)] - pts[0])
        l = np.linalg.norm(f)
        if l < 1e-9: return
        f /= l; n = f if n is None else np.asarray(n, float) / np.linalg.norm(n)
        if np.dot(f, n) < 0: pts = pts[::-1]; smooth = smooth[::-1] if smooth else None
        if u is None:
            u = np.cross(V(0, 1, 0), n); u = V(1, 0, 0) if np.linalg.norm(u) < 1e-3 else u
        u = np.asarray(u, float); u = u - n * np.dot(u, n); u /= np.linalg.norm(u); v = np.cross(n, u); o = len(s.P); k = TILE[s.mat] * s.zoom.get(s.mat, 1)
        if v[1] < 0 and abs(n[1]) < 0.99: v = -v
        for i, p in enumerate(pts):
            s.P.append(p); s.N.append(smooth[i] if smooth else n); s.T.append((*u, 1.0 if np.dot(np.cross(n, u), v) > 0 else -1.0)); s.U.append((np.dot(p, u) / k + shift[0], np.dot(p, v) / k + shift[1])); s.C.append(s.tint); s.S.append(s.mat); s.of.append(s.leaf)
        for i in range(1, len(pts) - 1): s.tri[s.level].append((o, o + i, o + i + 1))
    def box(s, a, b, chamfer=0.0, faces='xXyYzZ'):
        """A block from corner a to corner b, its edges taken off by the chamfer so they catch the light."""
        (x0, y0, z0), (x1, y1, z1) = [np.minimum(a, b), np.maximum(a, b)]; c = min(chamfer, (x1 - x0) * .45, (y1 - y0) * .45, (z1 - z0) * .45)
        across = s.mat in (WOOD, DOOR, BACKDOOR) and (y1 - y0) < max(x1 - x0, z1 - z0)   # timber's grain goes along the piece
        def q(n, *p): s.poly(p, n, (0, 1, 0) if across and abs(n[1]) < .5 else None)
        if 'Z' in faces: q((0, 0, 1), (x0 + c, y0 + c, z1), (x1 - c, y0 + c, z1), (x1 - c, y1 - c, z1), (x0 + c, y1 - c, z1))
        if 'z' in faces: q((0, 0, -1), (x0 + c, y0 + c, z0), (x1 - c, y0 + c, z0), (x1 - c, y1 - c, z0), (x0 + c, y1 - c, z0))
        if 'X' in faces: q((1, 0, 0), (x1, y0 + c, z0 + c), (x1, y0 + c, z1 - c), (x1, y1 - c, z1 - c), (x1, y1 - c, z0 + c))
        if 'x' in faces: q((-1, 0, 0), (x0, y0 + c, z0 + c), (x0, y0 + c, z1 - c), (x0, y1 - c, z1 - c), (x0, y1 - c, z0 + c))
        if 'Y' in faces: q((0, 1, 0), (x0 + c, y1, z0 + c), (x1 - c, y1, z0 + c), (x1 - c, y1, z1 - c), (x0 + c, y1, z1 - c))
        if 'y' in faces: q((0, -1, 0), (x0 + c, y0, z0 + c), (x1 - c, y0, z0 + c), (x1 - c, y0, z1 - c), (x0 + c, y0, z1 - c))
        if c <= 0: return
        for sx in (0, 1):
            for sz in (0, 1):
                if ('xX'[sx] in faces) and ('zZ'[sz] in faces):
                    X = (x0, x1)[sx]; Z = (z0, z1)[sz]; dx = (c, -c)[sx]; dz = (c, -c)[sz]; q((sx * 2 - 1, 0, sz * 2 - 1), (X + dx, y0 + c, Z), (X, y0 + c, Z + dz), (X, y1 - c, Z + dz), (X + dx, y1 - c, Z))
        for sy, Y, dy in ((0, y0, c), (1, y1, -c)):
            if 'yY'[sy] not in faces: continue
            for sz, Z, dz in ((0, z0, c), (1, z1, -c)):
                if 'zZ'[sz] in faces: q((0, sy * 2 - 1, sz * 2 - 1), (x0 + c, Y, Z + dz), (x1 - c, Y, Z + dz), (x1 - c, Y + dy, Z), (x0 + c, Y + dy, Z))
            for sx, X, dx in ((0, x0, c), (1, x1, -c)):
                if 'xX'[sx] in faces: q((sx * 2 - 1, sy * 2 - 1, 0), (X + dx, Y, z0 + c), (X + dx, Y, z1 - c), (X, Y + dy, z1 - c), (X, Y + dy, z0 + c))
    def wall(s, at, along, n, width, y0, y1, holes=(), deep=0.12, reveal=None, top=None):
        """A wall: from `at` (its left foot) `along` for `width`, facing n, with holes (u0, v0, u1, v1) through it and the brick turning in at their sides.
        top: how high it goes at u (for a gable)."""
        at, along, n = V(*at), V(*along), V(*n); W = lambda u, v, d=0: at + along * u + V(0, v, 0) - n * d; us = sorted({0, width, *[c for h in holes for c in (h[0], h[2])]}); vs = sorted({y0, y1, *[c for h in holes for c in (h[1], h[3])]})
        us = [u for u in us if -1e-6 <= u <= width + 1e-6]; vs = [v for v in vs if y0 - 1e-6 <= v <= y1 + 1e-6]; inside = lambda u, v: any(h[0] < u < h[2] and h[1] < v < h[3] for h in holes)
        # Runs of brick between the holes: as few pieces as there can be, a band at a time.
        for a, b in zip(vs, vs[1:]):
            run = None
            for c, d in zip(us, us[1:]):
                if inside((c + d) / 2, (a + b) / 2):
                    if run is not None: s.poly([W(run, a), W(c, a), W(c, b), W(run, b)], n); run = None
                elif run is None: run = c
            if run is not None: s.poly([W(run, a), W(width, a), W(width, b), W(run, b)], n)
        if top:
            m = max(top, key=lambda p: p[1]); s.poly([W(0, y1), W(width, y1)] + [W(u, v) for u, v in sorted(top, reverse=True)], n)
        m, t = s.mat, s.tint
        for h in holes:
            if reveal: s.mat, s.tint = reveal
            u0, v0, u1, v1 = h[:4]; s.poly([W(u0, v0), W(u0, v0, deep), W(u0, v1, deep), W(u0, v1)], along); s.poly([W(u1, v0), W(u1, v0, deep), W(u1, v1, deep), W(u1, v1)], -along); s.poly([W(u0, v1), W(u1, v1), W(u1, v1, deep), W(u0, v1, deep)], (0, -1, 0)); s.poly([W(u0, v0), W(u1, v0), W(u1, v0, deep), W(u0, v0, deep)], (0, 1, 0)); s.mat, s.tint = m, t
    def run(s, path, profile, closed=False, cap=True):
        """A moulding: its profile (out, up) carried along a path of (x, z) at height, turning its corners properly. The path goes round clockwise from above, outside on its left."""
        pts = [V(p[0], p[1], p[2]) for p in path]; m = len(pts); side = []
        for i in range(m):
            a = pts[i] - pts[i - 1] if closed or i > 0 else None; b = pts[(i + 1) % m] - pts[i] if closed or i < m - 1 else None; L = lambda d: V(-d[2], 0, d[0]) / math.hypot(d[0], d[2])
            if a is None: side.append(L(b))
            elif b is None: side.append(L(a))
            else: x, y = L(a), L(b); o = x + y; side.append(o / max(np.dot(o, x), 0.2))
        for i in range(m if closed else m - 1):
            j = (i + 1) % m; d = pts[j] - pts[i]; d /= np.linalg.norm(d); out = V(-d[2], 0, d[0])
            for (o0, h0), (o1, h1) in zip(profile, profile[1:]):
                n = out * (h1 - h0) - V(0, o1 - o0, 0); s.poly([pts[i] + side[i] * o0 + V(0, h0, 0), pts[j] + side[j] * o0 + V(0, h0, 0), pts[j] + side[j] * o1 + V(0, h1, 0), pts[i] + side[i] * o1 + V(0, h1, 0)], n, d)
        if cap and not closed:
            for i, e in ((0, pts[0] - pts[1]), (m - 1, pts[-1] - pts[-2])): s.poly([pts[i] + side[i] * o + V(0, h, 0) for o, h in profile], e)
    def tube(s, pts, r, sides=8):
        """A round pipe through these points."""
        pts = [V(*p) for p in pts]; rings = []
        for i, p in enumerate(pts):
            d = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; d /= np.linalg.norm(d); a = np.cross(d, V(1, 0, 0) if abs(d[0]) < .8 else V(0, 0, 1)); a /= np.linalg.norm(a); b = np.cross(d, a); rings.append([(p, a * math.cos(t) + b * math.sin(t)) for t in [2 * math.pi * j / sides for j in range(sides)]])
        for A, B in zip(rings, rings[1:]):
            for j in range(sides):
                (p, m), (_, n), (q, m1), (_, n1) = A[j], A[(j + 1) % sides], B[j], B[(j + 1) % sides]; s.poly([p + m * r, p + n * r, q + n1 * r, q + m1 * r], m + n, None, (0, 0), [m, n, n1, m1])
    def gutter(s, a, b, r=.058, sides=6):
        """Half-round iron gutter from a to b, open to the sky."""
        a, b = V(*a), V(*b); d = (b - a) / np.linalg.norm(b - a); o = np.cross(d, V(0, 1, 0)); R = [(o * math.cos(t) - V(0, 1, 0) * math.sin(t)) for t in [math.pi * j / sides for j in range(sides + 1)]]
        for m, n in zip(R, R[1:]): s.poly([a + m * r, a + n * r, b + n * r, b + m * r], m + n, d, (0, 0), [m, n, n, m]); s.poly([a + m * (r - .006), a + n * (r - .006), b + n * (r - .006), b + m * (r - .006)], -(m + n), d, (0, 0), [-m, -n, -n, -m])
        for q, e in ((a, -d), (b, d)): s.poly([q + m * r for m in R], e)
    def lathe(s, at, prof, sides=8, turn=0.0):
        """A turned thing: (radius, height) pairs, bottom to top."""
        at = V(*at); ring = [V(math.cos(2 * math.pi * (i / sides) + turn), 0, math.sin(2 * math.pi * (i / sides) + turn)) for i in range(sides)]
        for (r0, h0), (r1, h1) in zip(prof, prof[1:]):
            for i in range(sides):
                a, b = ring[i], ring[(i + 1) % sides]; up = -(r1 - r0); q = [at + a * r0 + V(0, h0, 0), at + b * r0 + V(0, h0, 0), at + b * r1 + V(0, h1, 0), at + a * r1 + V(0, h1, 0)]; f = (a + b) * (h1 - h0) / 2 + V(0, up, 0)
                sm = [(a * (h1 - h0) + V(0, up, 0)), (b * (h1 - h0) + V(0, up, 0)), (b * (h1 - h0) + V(0, up, 0)), (a * (h1 - h0) + V(0, up, 0))]; sm = [x / max(np.linalg.norm(x), 1e-9) for x in sm]; s.poly(q, f, None, (0, 0), sm)
    def save(s, path, size):
        """What the game reads (Town/Rebuilt.cs): points, then a list of triangles for each level, near to far."""
        # Two front doors into one room are two homes (a Tyneside pair: one door for downstairs, the one beside it for the stairs up): a wall between them.
        for r in list(s.rooms):
            f = sorted((h + a * w / 2)[0] for k, h, a, o, w, _ in s.doors if k == 'f' and abs(o[2]) > .9 and abs(h[1] - r[4]) < .6 and r[0] < (h + a * w / 2)[0] < r[1] and r[2] - .3 < h[2] < r[3] + .3)
            if len(f) > 1 and r[1] - r[0] > 4: e = [r[0]] + [(p + q) / 2 for p, q in zip(f, f[1:])] + [r[1]]; i = s.rooms.index(r); s.rooms[i:i + 1] = [(p, q, *r[2:]) for p, q in zip(e, e[1:])]
        n = len(s.P); sets = [s.tri[0] + s.tri[1] + s.tri[2], s.tri[1] + s.tri[2] + s.tri[3], s.tri[2]]; wide = n > 65000
        with open(path, 'wb') as f:
            f.write(struct.pack('<4sii3f', b'HGKB', 1, n, *size)); P = np.array(s.P, '<f4'); f.write(P.tobytes()); f.write(np.array(s.N, '<f4').tobytes()); f.write(np.array(s.T, '<f4').tobytes()); f.write(np.array(s.U, '<f4').tobytes())
            c = np.zeros((n, 4), np.uint8); c[:, :3] = np.clip(np.array(s.C) * 255 + .5, 0, 255); c[:, 3] = s.S; f.write(c.tobytes()); f.write(struct.pack('<i', 3))
            # Each door's leaf goes last in every list, door by door, so the game can leave one out of the wall and hang it by itself (Rebuilt.Doors, .Without, .Leaf).
            cuts = []
            for t in sets:
                t = sorted(t, key=lambda q: s.of[q[0]]); a = np.array(t, '<u4' if wide else '<u2').reshape(-1); f.write(struct.pack('<i', len(a))); f.write(a.tobytes()); who = np.array([s.of[q[0]] for q in t] or [-1]); cuts.append([(int(np.searchsorted(who, d)) * 3, int((who == d).sum()) * 3) for d in range(len(s.doors))])
            # Where there's room inside: x from and to, z from and to (the walls' outer faces; a shed's inner ones), floor, and how high the walls go.
            f.write(struct.pack('<4si', b'ROOM', len(s.rooms))); [f.write(struct.pack('<6f', *r)) for r in s.rooms]
            f.write(struct.pack('<4si', b'DOOR', len(s.doors)))
            for d, (kind, hinge, along, out, w, h) in enumerate(s.doors):
                f.write(kind.encode() + struct.pack('<11f', *hinge, *along, *out, w, h)); [f.write(struct.pack('<ii', *c[d])) for c in cuts]
                p = np.array([q - hinge for q, o in zip(s.P, s.of) if o == d]); u = p @ along; o_ = p @ out; top_ = kind in 'gr'; lo = -h - .1 if top_ else -.12; side = -w / 2 - .1 if top_ else -.10
                assert len(p) and u.min() > side and u.max() < (w / 2 if top_ else w) + .1 and p[:, 1].min() > lo and p[:, 1].max() < h + .1 and -.12 < o_.min() and o_.max() < .30, (path, kind, 'hinge is off its door', u.min(), u.max(), w, p[:, 1].min(), p[:, 1].max(), h, o_.min(), o_.max())
        return n, [len(t) for t in sets]
