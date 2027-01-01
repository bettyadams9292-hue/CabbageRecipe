"""What's on the back of the houses and round them, made again to the buildings' standard (Leeko, 1 January 2027, 15:47: "its so low poly compared to the house, no glass textures"): conservatories first. Ids cons_* here are the frame, the
glass and what's inside; the dwarf wall they stand on is real brick, in the house's own colour, from Tools/Buildings/conservatory.py. +z is the garden, the house is behind at -z, the floor .15 up.
Measured by: 3.5 m Edwardian and Victorian uPVC conservatories of about 1995, 600 mm dwarf walls, 2.1 m eaves, 25 degree roofs, 70 mm frames, 54 mm sashes, a box gutter and a 65 mm downpipe."""
from carpark import *
import dress
def put(Y, m, *a, **k): dress.put(Y, m, *a, **k) if len(m.v) else None
X_, B_, F_ = 1.75, -1.55, 1.55; EAVE = 2.12; SILL = .66; FLOOR = .15
FRAMES = {'w': 'PAINT:.60,.60,.575', 'o': 'PAINT:.20,.105,.045', 'g': 'PAINT:.085,.11,.095'}
def aim(p, q):
    """turns something made along x to lie from p to q, keeping its top up"""
    d = np.array(q, float) - np.array(p, float); L = np.linalg.norm(d); d = d / L; s = np.cross(d, (0, 1, 0)); s = s / np.linalg.norm(s) if np.linalg.norm(s) > 1e-6 else np.array((0, 0, 1.)); u = np.cross(s, d); return L, np.array([d, u, s]).T
def beam(p, q, w, h, m, r=.006, lift=0.): L, R = aim(p, q); c = (np.array(p, float) + np.array(q, float)) / 2 + R[:, 1] * lift; return bit(L, h, w, r, m).at(tuple(c), R)
def upright(x, z, y0, y1, w, m, a=0., d=None, r=.006): return bit(w, y1 - y0, d or w, r, m).at((x, (y0 + y1) / 2, z), rot(1, a))
def pane(Y, *q): Y.mesh(M(list(q), [(0, 1, 2, 3)[:len(q)]], 'GLASS'), 'pane', fix=False)
def wallrun(Y, p, q, n, c, seed, door=None, blinds=True):
    """One side of it: posts, a rail, sashes with their own beads, top lights that open, a blind half down in some. p, q: its feet, left to right from outside. door: which bays are the doors."""
    rr = np.random.default_rng(seed); p, q = np.array(p, float), np.array(q, float); L = np.linalg.norm(q - p); d = (q - p) / L; out = np.array((-d[1], d[0])); out = -out if False else out; a = -math.degrees(math.atan2(d[1], d[0])); R = rot(1, a); m = M(); beads = M(); dark = 'RUBBER'
    O = lambda u, y, e=0.: (p[0] + d[0] * u + out[0] * e, y, p[1] + d[1] * u + out[1] * e); box = lambda u0, y0, u1, y1, e0, e1, mat=c, r=.005: bit(u1 - u0, y1 - y0, e1 - e0, r, mat).at(O((u0 + u1) / 2, (y0 + y1) / 2, (e0 + e1) / 2), R); w = L / n; top = EAVE - .06; split = 1.66
    for i in range(n + 1): u = min(max(w * i, .032), L - .032); y0 = SILL if not (door and (i - 1 in door and i in door)) else FLOOR + 2.0; m = m + (box(u - .032, (FLOOR if door and ((i - 1) in door) != (i in door) else y0), u + .032, top, -.035, .035) if not (door and (i - 1 in door and i in door)) else M())
    m = m + box(0, top, L, EAVE, -.04, .045)
    if door: m = m + sum((box(w * i, SILL, w * (i + 1), SILL + .055, -.035, .05) for i in range(n) if i not in door), M())
    else: m = m + box(0, SILL, L, SILL + .055, -.035, .05)
    for i in range(n):
        u0, u1 = w * i + .034, w * (i + 1) - .034
        if door and i in door:
            continue   # the doors open: they're with the wall (Tools/Buildings/conservatory.py), and their glass is consglass_*
        for k, (y0, y1) in enumerate(((SILL + .055, split), (split + .05, top))):
            opens = k == 1 and (i % 2 == 0 or n < 3); s = .050 if opens else .018; e = .046 if opens else .024
            if s > .03: m = m + box(u0 - .012, y0 - .014, u0 + s, y1 + .012, .004, e) + box(u1 - s, y0 - .014, u1 + .012, y1 + .012, .004, e) + box(u0 + s, y0 - .014, u1 - s, y0 + s, .004, e) + box(u0 + s, y1 - s, u1 - s, y1 + .012, .004, e); hm = (u0 + u1) / 2; beads = beads + box(hm - .05, y0 + .008, hm + .05, y0 + .026, -.035, -.012, c, .003)
            else: m = m + box(u0, y0, u0 + s, y1, -.02, e) + box(u1 - s, y0, u1, y1, -.02, e) + box(u0 + s, y0, u1 - s, y0 + s, -.02, e) + box(u0 + s, y1 - s, u1 - s, y1, -.02, e)
            g0, g1, v0, v1 = u0 + s, u1 - s, y0 + s, y1 - s; beads = beads + sum((box(*b, .008, .016, dark, .002) for b in ((g0, v0, g0 + .007, v1), (g1 - .007, v0, g1, v1), (g0, v0, g1, v0 + .007), (g0, v1 - .007, g1, v1))), M()); pane(Y, O(g0, v0), O(g1, v0), O(g1, v1), O(g0, v1))
        m = m + box(u0 - .002, split, u1 + .002, split + .05, -.035, .035)
        if blinds and rr.random() < .62:
            dn = rr.uniform(.18, 1.05); yb = top - .03 - dn; bl = ['POLY:.36,.32,.23', 'POLY:.28,.31,.27', 'POLY:.40,.38,.33'][seed % 3]; beads = beads + rod(O(u0 + .02, top - .045, -.07), O(u1 - .02, top - .045, -.07), .019, bl, 12); pts = [[O(u, y, -.070 + .004 * math.sin(u * 31 + y * 9)) for u in np.linspace(u0 + .03, u1 - .03, 7)] for y in np.linspace(top - .05, yb, 6)]; sh = sheet(np.array(pts), bl); beads = beads + sh + M([O((i % 7) * (u1 - u0 - .06) / 6 + u0 + .03, sh.v[i][1], -.074) for i in range(len(sh.v))], sh.f, bl).flip() + box(u0 + .03, yb - .018, u1 - .03, yb + .004, -.076, -.064, bl, .003) + rod(O((u0 + u1) / 2, yb - .02, -.07), O((u0 + u1) / 2, yb - .17, -.07), .0015, 'POLY:.5,.5,.47', 5) + bit(.012, .03, .012, .005, 'POLY:.5,.5,.47').at(O((u0 + u1) / 2, yb - .18, -.07))
    put(Y, m, 'frame', 40); put(Y, beads, 'fittings', 40)
def slope(Y, a, b, c, d, n, col, seed=0):
    """One face of the roof, from its eaves (a to b) to its top (d to c; the same point twice for a hip's end), glazing bars with their caps, and glass between."""
    a, b, c, d = [np.array(v, float) for v in (a, b, c, d)]; E = lambda t: a + (b - a) * t; T = lambda t: d + (c - d) * t; nrm = np.cross(b - a, d - a) if np.linalg.norm(d - a) > .01 else np.cross(b - a, c - a); nrm = nrm / np.linalg.norm(nrm); nrm = nrm if nrm[1] > 0 else -nrm; m = M()
    for i in range(n + 1): t = i / n; p, q = E(t), T(t); m = (m + beam(p, q, .052, .034, col, .008, .022) + beam(p, q, .040, .05, col, .006, -.022)) if np.linalg.norm(p - q) > .05 else m; 
    for i in range(n): p0, p1, q1, q0 = E(i / n), E((i + 1) / n), T((i + 1) / n), T(i / n); P = [tuple(p0), tuple(p1), tuple(q1), tuple(q0)] if np.linalg.norm(q1 - q0) > .02 else [tuple(p0), tuple(p1), tuple(q1)]; pane(Y, *P); m = m + beam(p0, p1, .05, .020, col, .004, .012)
    put(Y, m, 'glazing bars', 40)
def gutter(Y, P, col, pipe):
    """a box gutter along these points, and the way down"""
    m = M()
    for p, q in zip(P, P[1:]): m = m + beam((p[0], EAVE + .02, p[1]), (q[0], EAVE + .02, q[1]), .10, .012, col, .004) + sum((beam((p[0], EAVE + .055, p[1]), (q[0], EAVE + .055, q[1]), .012, .085, col, .004).at(tuple(np.array((-(q[1] - p[1]), 0, q[0] - p[0])) / max(1e-6, math.dist(p, q)) * e)) for e in (.05, -.045)), M())
    x, z = pipe; m = m + tubeq(smoothline([(x, EAVE + .02, z), (x, EAVE - .07, z), (x, EAVE - .16, z - .06), (x, EAVE - .24, z - .07)], 12), .032, 12, col) + rod((x, EAVE - .24, z - .07), (x, .16, z - .07), .032, col, 14) + tubeq(smoothline([(x, .17, z - .07), (x, .08, z - .07), (x, .05, z + .03)], 8), .034, 12, col) + sum((ring((x, y, z - .07), .036, .007, col, 1, 18, 8) for y in (.5, 1.2, 1.8)), M()); put(Y, m, 'gutter', 50)
CANE, CANED = 'WOODY:.34,.20,.085', 'WOODY:.23,.13,.055'
def cane(Y, x, z, a, cu, wide=.66):
    """a cane chair, or a settee when it's wide, its cushions gone flat"""
    R = rot(1, a); at = lambda m: m.at((x, FLOOR, z), R); w = wide / 2; m = M()
    for s in (1, -1):
        m = m + bar([(s * (w - .04), 0, .30), (s * (w - .03), .30, .32), (s * (w - .0), .56, .30), (s * (w + .005), .585, .10), (s * w, .60, -.18), (s * (w - .03), .78, -.30), (s * (w - .10), .90, -.34)], .017, CANE, 26, 10) + bar([(s * (w - .04), 0, -.28), (s * (w - .04), .34, -.27), (s * (w - .05), .62, -.29)], .016, CANE, 14, 10) + bar([(s * (w - .03), .30, .30), (s * (w - .035), .33, 0), (s * (w - .04), .32, -.27)], .012, CANED, 12, 8)
        for k in range(7): t = k / 6; m = m + rod((s * (w - .03), .32, .28 - .54 * t), (s * (w - .002), .575 + .02 * t, .28 - .46 * t), .0055, CANED, 6)
    n = max(5, int(wide / .075)); back = lambda u: .90 + .055 * (1 - (2 * u - 1) ** 2); m = m + bar([(w * (2 * u - 1) * .86, back(u), -.345) for u in np.linspace(0, 1, 11)], .016, CANE, 24, 10) + rod((-w + .04, .34, .30), (w - .04, .34, .30), .016, CANE, 10) + rod((-w + .04, .34, -.27), (w - .04, .34, -.27), .014, CANE, 10)
    for k in range(n): u = (k + .5) / n; xx = w * (2 * u - 1) * .88; m = m + rod((xx, .35, -.275), (xx * .98, back(u), -.345), .006, CANED, 6) + rod((xx, .345, .30), (xx, .345, -.27), .006, CANED, 6)
    for y in (.5, .66, .8): m = m + rod((-w * .9, y, -.275 - (y - .35) * .125), (w * .9, y, -.275 - (y - .35) * .125), .006, CANED, 6)
    put(Y, at(m), 'cane', 60); k = max(1, round(wide / .7)); cw = (wide - .10) / k
    for i in range(k): cx = -wide / 2 + .05 + cw * (i + .5); Y.mesh(at(soft(cw - .012, .105, .52, .045, cu, 7).at((cx, .405, .03)) + soft(cw - .02, .40, .11, .05, cu, 7).at((cx, .655, -.235), rot(0, -11))), 'cushion', fix=False, sharp=80)
class Spread:
    """the same things in a wider or a narrower room: moved apart or together, never stretched"""
    def __init__(s, Y, k): s.Y, s.k = Y, k; s.col = Y.col
    def go(s, m): v = np.array(m.v); c = (v[:, 0].min() + v[:, 0].max()) / 2; return m.at((c * s.k - c, 0, 0))
    def mesh(s, m, *a, **q): return s.Y.mesh(s.go(m) if s.hold is None else m.at((s.hold, 0, 0)), *a, **q)
    def box(s, a, b, *r, **q): d = (a[0] + b[0]) / 2 * (s.k - 1) if s.hold is None else s.hold; return s.Y.box((a[0] + d, a[1], a[2]), (b[0] + d, b[1], b[2]), *r, **q)
    hold = None
def held(f):
    """everything one piece of furniture is made of moves by the same amount"""
    def g(Y, x, *a, **q):
        if isinstance(Y, Spread): Y.hold = x * (Y.k - 1); f(Y, x, *a, **q); Y.hold = None
        else: f(Y, x, *a, **q)
    return g
@held
def teatable(Y, x, z, r=.27):
    put(Y, sum((bar([(r * .8 * math.cos(a), 0, r * .8 * math.sin(a)), (r * .45 * math.cos(a), .24, r * .45 * math.sin(a)), (r * .85 * math.cos(a), .43, r * .85 * math.sin(a))], .012, CANE, 12, 8) for a in np.arange(4) * math.pi / 2 + .4), M()).at((x, FLOOR, z)) + ring((x, FLOOR + .435, z), r, .014, CANE, 1, 34, 8) + ring((x, FLOOR + .24, z), r * .47, .008, CANED, 1, 24, 7) + lathe([(.436, 0), (.436, r), (.444, r), (.445, 0)], 34, 1, 'GLOSS:.11,.14,.13').at((x, FLOOR, z)) + lathe([(0, 0), (0, .032), (.085, .040), (.085, .036), (.01, .028), (.01, 0)], 20, 1, 'GLOSS:.38,.10,.07').at((x + .07, FLOOR + .445, z - .05)), 'table'); Y.box((x - .17, FLOOR + .445, z + .01), (x - .02, FLOOR + .455, z + .20), 'PADDING:.50,.47,.40', .002)
@held
def potted(Y, x, z, r, h, c='POLY:.34,.13,.06'): put(Y, lathe([(0, 0), (0, r * .70), (h * .80, r * .94), (h * .81, r * 1.06), (h, r * 1.08), (h, r * .95), (h * .84, r * .90), (h * .82, 0)], 28, 1, c).at((x, FLOOR + .012, z)) + lathe([(0, 0), (0, r * 1.0), (.022, r * 1.15), (.022, r * 1.08), (.008, r * .95), (.008, 0)], 28, 1, c).at((x, FLOOR, z)) + lathe([(h * .86, 0), (h * .86, r * .91)], 24, 1, 'SOIL').at((x, FLOOR + .012, z)).flip(), 'pot')
@held
def airer(Y, x, z, a):
    """a winter's washing that won't dry"""
    R = rot(1, a); at = lambda m: m.at((x, FLOOR, z), R); w = 'METAL:.58,.58,.56'; m = M()
    for s in (1, -1): m = m + rod((s * .52, 0, .30), (s * .52, .95, -.20), .009, w, 8) + rod((s * .52, 0, -.30), (s * .52, .95, .20), .009, w, 8)
    bars = [(y, zz) for y, zz in ((.95, -.20), (.95, 0), (.95, .20), (.62, -.10), (.62, .10), (.32, -.24), (.32, .24))]; m = m + sum((rod((-.52, y, q), (.52, y, q), .005, w, 6) for y, q in bars), M()); put(Y, at(m), 'airer'); rr = np.random.default_rng(int(abs(x) * 10) + 7)
    for y, q in bars[:5]:
        u = -.48
        while u < .34:
            ww = rr.uniform(.14, .36); ln = rr.uniform(.18, .42); c = ['PADDING:.40,.39,.36', 'PADDING:.06,.09,.18', 'PADDING:.28,.05,.06', 'PADDING:.10,.10,.11', 'PADDING:.18,.26,.30'][rr.integers(5)]; P = np.array([[(u + ww * i / 8, y + .008 - abs(t) * ln + .0, q + (.010 if t > 0 else -.010) + .012 * math.sin(i * 1.5 + y * 7) * abs(t)) for i in range(9)] for t in np.linspace(-.72, 1, 9)]); s_ = sheet(P, c); Y.mesh(at(s_ + s_.at((0, -.0008, 0)).flip()), 'washing', fix=False, sharp=80); u += ww + rr.uniform(.02, .09)
def inside(Y, seed, X=1.75):
    Y = Spread(Y, X / 1.75)
    k = seed % 4; cu = ['PADDING:.30,.24,.13', 'PADDING:.12,.20,.16', 'PADDING:.34,.13,.10', 'PADDING:.18,.22,.30'][(seed // 4) % 4]
    if k == 0: cane(Y, -1.18, -.55, 90, cu, 1.32); cane(Y, 1.10, -.95, -62, cu); teatable(Y, .05, -.72); potted(Y, -1.42, .62, .15, .27); potted(Y, 1.45, .25, .12, .20, 'GLOSS:.05,.10,.16')
    elif k == 1: airer(Y, -.85, -.35, 82); cane(Y, 1.10, -.75, -75, cu); [Y.box((x - .2, FLOOR, z - .17), (x + .2, FLOOR + .30, z + .17), 'POLY:.30,.33,.35', .02) for x, z in ((1.35, .30),)]; potted(Y, -1.45, .75, .13, .22)
    elif k == 2: cane(Y, -1.05, -1.02, 28, cu); cane(Y, 1.05, -1.02, -28, cu); teatable(Y, 0, -.90, .32); [potted(Y, x, z, r, r * 1.7, c) for x, z, r, c in ((-1.45, .2, .16, 'POLY:.34,.13,.06'), (-1.40, .62, .11, 'POLY:.34,.13,.06'), (1.45, .15, .14, 'GLOSS:.33,.30,.22'))]
    else:
        rr = np.random.default_rng(seed); [put(Y, bit(w, h, d, .004, 'PLY').at((x, FLOOR + h / 2 + y, z), rot(1, a)) + bit(w * .99, .002, .05, .0005, 'POLY:.36,.27,.14').at((x, FLOOR + h + y + .001, z), rot(1, a)), 'box') for x, y, z, w, h, d, a in ((-1.28, 0, -1.0, .52, .36, .42, 6), (-1.25, .36, -1.02, .46, .30, .38, -9), (-1.30, 0, -.45, .50, .33, .40, 3), (1.25, 0, -1.1, .55, .40, .42, -4))]; cane(Y, 1.10, -.42, -96, cu); airer(Y, -.20, -.95, 4)
def rugfloor(Y, pts, c): Y.mesh(M([(x, FLOOR + .004, z) for x, z in pts], [tuple(range(len(pts)))], c), 'floor', fix=False)
def common(Y, X, col, seed):
    """the plate it's fixed to the house with, a matwell, a vent"""
    m = beam((-X, FLOOR, B_ + .03), (-X, 2.2, B_ + .03), .05, .06, col, .006) + beam((X, FLOOR, B_ + .03), (X, 2.2, B_ + .03), .05, .06, col, .006); put(Y, m, 'house plate', 40)
def edwardian(col, seed, X=1.75):
    n = {1.3: 3, 1.5: 4, 1.75: 4, 2.15: 5}[X]; dr = ((1, 2) if n % 2 == 0 else (1,) if n == 3 else (2, 3))
    def go(Y):
        c = FRAMES[col]; rz = F_ - 1.02; ry = 2.82; E = EAVE + .03; wallrun(Y, (-X, B_ + .06), (-X, F_), 4, c, seed + 1); wallrun(Y, (-X, F_), (X, F_), n, c, seed + 2, door=dr); wallrun(Y, (X, F_), (X, B_ + .06), 4, c, seed + 3)
        slope(Y, (-X - .03, E, B_), (-X - .03, E, F_ + .03), (0, ry, rz), (0, ry, B_), 5, c); slope(Y, (X + .03, E, F_ + .03), (X + .03, E, B_), (0, ry, B_), (0, ry, rz), 5, c); slope(Y, (-X - .03, E, F_ + .03), (X + .03, E, F_ + .03), (0, ry, rz), (0, ry, rz), 6, c)
        m = beam((0, ry + .03, B_), (0, ry + .03, rz + .03), .12, .05, c, .014) + lathe([(0, .030), (.03, .034), (.05, .016), (.09, .030), (.13, .034), (.16, .014), (.24, .004), (.25, 0)], 18, 1, c).at((0, ry + .05, rz))
        for i in range(9): z = B_ + .12 + (rz - B_ - .22) * i / 8; m = m + beam((0, ry + .05, z), (0, ry + .135, z), .016, .014, c, .003) + ring((0, ry + .10, z + .05), .035, .006, c, 0, 16, 6)
        put(Y, m, 'ridge', 40); gutter(Y, [(-X - .09, B_), (-X - .09, F_ + .09), (X + .09, F_ + .09), (X + .09, B_)], c, (X + .09, B_ + .14)); common(Y, X, c, seed); inside(Y, seed, X)
    return go
def leanto(col, seed, X=1.75):
    n = {1.3: 4, 1.5: 4, 1.75: 5, 2.15: 6}[X]
    def go(Y):
        c = FRAMES[col]; E = EAVE + .03; ry = 2.86; wallrun(Y, (-X, B_ + .06), (-X, F_), 4, c, seed + 1); wallrun(Y, (-X, F_), (X, F_), n, c, seed + 2, door=(n - 2, n - 1) if seed % 2 else (0, 1)); wallrun(Y, (X, F_), (X, B_ + .06), 4, c, seed + 3); slope(Y, (-X - .03, E, F_ + .03), (X + .03, E, F_ + .03), (X + .03, ry, B_), (-X - .03, ry, B_), round(X * 4), c)
        for s in (1, -1):   # the gable ends, glass up to the slope
            a, b, t = (s * X, E, F_ - .02), (s * X, E, B_ + .04), (s * X, ry - .05, B_ + .04); pane(Y, a, b, t); put(Y, beam(a, b, .06, .05, c) + beam(b, t, .06, .06, c) + beam(a, t, .06, .06, c, .006, -.02) + sum((beam((s * X, E, F_ + (B_ - F_) * u), (s * X, E + (ry - E) * u - .03, F_ + (B_ - F_) * u), .045, .04, c) for u in (.5, .75)), M()), 'gable', 40)
        put(Y, beam((-X - .05, ry + .03, B_ + .04), (X + .05, ry + .03, B_ + .04), .10, .07, c, .01) + beam((-X - .05, ry + .09, B_ + .02), (X + .05, ry + .09, B_ + .02), .015, .12, 'METAL:.20,.205,.215', .003), 'top', 40); gutter(Y, [(-X - .05, F_ + .09), (X + .05, F_ + .09)], c, (X - .02, F_ + .09)); common(Y, X, c, seed); inside(Y, seed, X)
    return go
def victorian(col, seed, X=1.75):
    def go(Y):
        c = FRAMES[col]; E = EAVE + .03; ry = 2.84; z1 = F_ - .78; x1 = .86 if X < 2 else 1.0; rz = z1 - .35; V = [(-X, B_ + .06), (-X, z1), (-x1, F_), (x1, F_), (X, z1), (X, B_ + .06)]; ns = (3, 2, 2, 2, 3)
        for i, (p, q) in enumerate(zip(V, V[1:])): wallrun(Y, p, q, ns[i], c, seed + i, door=(0, 1) if i == 2 else None)
        top = [(0, ry, B_), (0, ry, rz)]; e = lambda p: (p[0] * 1.02, E, p[1] + (.03 if p[1] > B_ + .1 else -.06)); slope(Y, e(V[0]), e(V[1]), top[1], top[0], 4, c); slope(Y, e(V[4]), e(V[5]), top[0], top[1], 4, c); [slope(Y, e(V[i]), e(V[i + 1]), top[1], top[1], n, c) for i, n in ((1, 2), (2, 3), (3, 2))]
        put(Y, beam((0, ry + .03, B_), (0, ry + .03, rz + .03), .12, .05, c, .014) + lathe([(0, .05), (.03, .05), (.05, .022), (.09, .036), (.14, .038), (.18, .014), (.30, .004), (.31, 0)], 18, 1, c).at((0, ry + .05, rz)) + sum((beam((0, ry + .05, z), (0, ry + .13, z), .016, .014, c, .003) + ring((0, ry + .10, z + .05), .035, .006, c, 0, 16, 6) for z in np.linspace(B_ + .12, rz - .12, 7)), M()), 'ridge', 40)
        gutter(Y, [(p[0] * 1.05, p[1] + (.07 if B_ + .1 < p[1] else 0)) for p in V], c, (X * 1.05, B_ + .16)); common(Y, X, c, seed); inside(Y, seed + 2, X)
    return go
def doorglass(z, x0, x1, n, bays):
    """the glass in the doors while they're shut"""
    def go(Y):
        w = (x1 - x0) / n
        for i in bays: pr = len(bays) > 1; u0, u1 = x0 + w * i + (.002 if pr and i == bays[1] else .034) + .075, x0 + w * (i + 1) - (.002 if pr and i == bays[0] else .034) - .075; v0, v1 = FLOOR + .007 + .93, EAVE - .06 - .004 - .075; pane(Y, (u0, v0, z), (u1, v0, z), (u1, v1, z), (u0, v1, z)); put(Y, sum((bit(a1 - a0, b1 - b0, .006, .001, 'RUBBER').at(((a0 + a1) / 2, (b0 + b1) / 2, z + s * .010)) for a0, b0, a1, b1 in ((u0, v0, u0 + .007, v1), (u1 - .007, v0, u1, v1), (u0, v0, u1, v0 + .007), (u0, v1 - .007, u1, v1)) for s in (1, -1)), M()), 'beads')
    return go
cane = held(cane)
HALF = {'s': 1.30, 'm': 1.50, 'l': 1.75, 'x': 2.15}; BAYS = {'a': {'s': (3, (1,)), 'm': (4, (1, 2)), 'l': (4, (1, 2)), 'x': (5, (2, 3))}, 'b': {'s': (4, (0, 1)), 'm': (4, (0, 1)), 'l': (5, (0, 1)), 'x': (6, (0, 1))}, 'd': {'s': (4, (2, 3)), 'm': (4, (2, 3)), 'l': (5, (3, 4)), 'x': (6, (4, 5))}}
GLASSES = {**{f'consglass_{p}_{w}': doorglass(F_, -HALF[w], HALF[w], *BAYS[p][w]) for p in 'abd' for w in HALF}, **{f'consglass_c_{w}': doorglass(F_, -(.86 if HALF[w] < 2 else 1.0), .86 if HALF[w] < 2 else 1.0, 2, (0, 1)) for w in HALF}}
SORTS = {'a1': (edwardian, 'w', 0), 'a2': (edwardian, 'w', 5), 'a3': (edwardian, 'o', 2), 'b1': (leanto, 'w', 1), 'b2': (leanto, 'o', 7), 'b3': (leanto, 'w', 4), 'b4': (leanto, 'g', 9), 'b5': (leanto, 'g', 6), 'b6': (leanto, 'o', 3), 'c1': (victorian, 'w', 2), 'c2': (victorian, 'g', 0), 'c3': (victorian, 'w', 3)}
MAKES = {**GLASSES, **{f'cons_{s}_{w}': f(c, k, HALF[w]) for s, (f, c, k) in SORTS.items() for w in HALF if not (s[0] == 'c' and w == 's')}}
