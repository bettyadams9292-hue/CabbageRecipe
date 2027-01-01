"""A new estate while it's still going up (Leeko, 1 Jan 2027: "it must look like its still under development, half built houses, streets completed when others are just shells").
The houses of newhomes.py stopped at each stage a real one goes through, in the order the big builders work (NHBC's own stages; Bellway's and Redrow's guides):
  site.dig.*    footings poured, blocks up to damp course, drains poking through a beam and block floor
  site.lift.*   outer brick and inner block to the first lift, its corners run up ahead of the walls, scaffold round the bottom
  site.plate.*  walls to the plate, joists in, no glass, trusses set out along the top, two lifts of scaffold
  site.felt.*   felted and battened, one slope tiled part way, windows in, scaffold still up
and what's round them: plant, cabins, welfare, stacks, heaps, fencing. Stood by Tools/Town/homes.py as things, not homes: nobody lives in one and it has no address."""
import math, numpy as np
from kit import *
import houses, newhomes
from houses import mirror
BLOCK = (.60, .61, .60); MUD = (.36, .27, .19); PLY = (.78, .62, .42); BOARD = (.66, .55, .40); YELLOW = (.78, .52, .05); GALV = (.62, .64, .65); STEEL = (.12, .125, .13)
def whole(id): P = dict(newhomes.PLANS[id]); return P
def openings(P):
    """Holes in the four walls, as (across from that wall's own left, foot, across, head)."""
    X, F, B = P['X'], P['F'], P['B']; f = lambda l, s: [((q[1] + X, q[2], q[3] + X, q[4]) if s > 0 else (X - q[3], q[2], X - q[1], q[4])) for q in l if q[0] != 'bay']
    return f(P['front'], 1), f(P['back'], -1), [(q[1] - B, q[2], q[3] - B, q[4]) for q in P.get('side+', [])], [(q[1] - B, q[2], q[3] - B, q[4]) for q in P.get('side-', [])]
def skins(k, P, h, gables=False, rag=True, inner=None):
    """The two leaves of a cavity wall up to h: brick outside, block inside, the tops left as they were put down at knocking off."""
    X, F, B = P['X'], P['F'], P['B']; br = P['brick']; sp = P.get('split') if P.get('upper', br) != br and P.get('upper') != RENDER else None; of, ob, or_, ol = openings(P); E, YR = P['E'], P['YR']; RG = (F + B) / 2; ins = .30; h2 = inner or h
    for at, al, n, w, hs, gab in (((-X, 0, F), (1, 0, 0), (0, 0, 1), 2 * X, of, None), ((X, 0, B), (-1, 0, 0), (0, 0, -1), 2 * X, ob, None), ((X, 0, B), (0, 0, 1), (1, 0, 0), F - B, or_, 1), ((-X, 0, B), (0, 0, 1), (-1, 0, 0), F - B, ol, 1)):
        at, al, n = V(*at), V(*al), V(*n); H = [(a, b, c, min(d, h + .01)) for a, b, c, d in hs if b < h - .1]; top = [(RG - B, YR)] if gables and gab else None
        k.ink(br, P.get('btint', (1, 1, 1))); k.wall(at, al, n, w, -.45, h, H, .11, None, top); H2 = [(w - c, b, w - a, min(d, h2 + .01)) for a, b, c, d in hs if b < h2 - .1]
        i0 = at + al * w - n * ins; k.ink(RENDER, BLOCK); k.zoom = {}; k.wall(i0 - al * ins * 0, -al, -n, w, -.45, h2, H2, .10, None, [(w - (RG - B), YR)] if top else None); k.wall(at - n * .11, al, -n, w, -.45, h, [(a, b, c, d) for a, b, c, d in H], 0)
        # Mortar lines in the blockwork, which is what says block and not render.
        k.ink(RENDER, (.44, .44, .43), 1); m = int((h2 + .2) / .225)
        for r in range(m):
            y = .05 + r * .225
            if y > h2 - .05: break
            cuts = sorted((a, c) for a, b0, c, d in H2 if b0 < y < d); u = 0
            for a, c in cuts + [(w, w)]:
                if a - u > .1: k.poly([i0 - al * u - n * .004 + V(0, y, 0), i0 - al * a - n * .004 + V(0, y, 0), i0 - al * a - n * .004 + V(0, y + .012, 0), i0 - al * u - n * .004 + V(0, y + .012, 0)], -n)
                u = max(u, c)
        if not top:   # the tops of both, with the cavity and its insulation between
            cuts = sorted((a, c) for a, b0, c, d in hs if b0 < h < d); u = 0
            for a, c in cuts + [(w, w)]:
                if a - u > .05:
                    for d0, d1, mat, tint, y in ((0, .11, br, P.get('btint', (1, 1, 1)), h), (.11, .20, PAINT, (.72, .62, .22), h - .12), (.20, ins, RENDER, BLOCK, h2)): p = lambda u_, d_: at + al * u_ - n * d_ + V(0, y, 0); k.ink(mat, tint, 2); k.poly([p(u, d0), p(a, d0), p(a, d1), p(u, d1)], (0, 1, 0))
                u = max(u, c)
            if rag:   # corners run up ahead, stepped back a brick at a time, and a few left part way along
                k.ink(br, P.get('btint', (1, 1, 1)), 1)
                for end, sg in ((0, 1), (w, -1)):
                    for s in range(5):
                        a = end + sg * (1.35 - .225 * s)
                        if any(min(end, a) < c and max(end, a) > e for e, c in cuts): continue
                        p0, p1 = at + al * end + V(0, h + .075 * s, 0), at + al * a - n * .1025 + V(0, h + .075 * (s + 1), 0); k.box(p0, p1, .003)
def slab(k, P, y=.12):
    X, F, B = P['X'], P['F'], P['B']; k.ink(RENDER, (.64, .63, .60)); k.poly([(-X + .2, y, B + .2), (X - .2, y, B + .2), (X - .2, y, F - .2), (-X + .2, y, F - .2)], (0, 1, 0)); k.ink(RENDER, (.50, .50, .48), 1); [k.box((-X + .2, y, B + .2 + .52 * i), (X - .2, y + .012, B + .33 + .52 * i)) for i in range(int((F - B) / .52))]
    k.ink(PAINT, (.55, .25, .08), 1); [k.tube([(x, -.2, z), (x, .75, z)], .055, 12) for x, z in ((X * .55, B + 1.0), (X * .2, B + 1.1), (-X * .5, F - 1.2))]; k.ink(PAINT, (.05, .18, .50), 1); k.tube([(X * .62, 0, B + 1.5), (X * .62, 1.0, B + 1.5), (X * .62 + .12, 1.1, B + 1.5)], .016, 6); k.ink(PAINT, (.72, .58, .05), 1); k.tube([(-X + .6, 0, F - .7), (-X + .6, .8, F - .7)], .022, 6)
def scaffold(k, X, F, B, lifts, gaps=(), ladder=True):
    """Tube and fitting, as it goes round a house: standards on sole boards, ledgers and transoms, five boards wide, toe boards, two rails, a brace to each face, a ladder."""
    a, b = .32, 1.55; H = lifts[-1] + 1.15; k.ink(METAL, GALV, 2); r = .0242
    def face(p0, p1, n):
        p0, p1, n = V(*p0), V(*p1), V(*n); L = np.linalg.norm(p1 - p0); u = (p1 - p0) / L; m = max(2, round(L / 2.0)); q = lambda s, o, y: p0 + u * s + n * o + V(0, y, 0)
        for i in range(m + 1):
            s = L * i / m; j = .12 * math.sin(i * 5.1 + L); k.ink(METAL, GALV, 2); k.tube([q(s, b, -.05), q(s, b, H + j)], r, 8); k.level = 1; k.tube([q(s, a, -.05), q(s, a, lifts[-1] + .25 + j)], r, 8); k.ink(WOOD, BOARD, 1); k.box(q(s - .2, a - .1, -.06) if False else q(s, (a + b) / 2, -.03) - V(.12, .03, .12) - n * 0, q(s, (a + b) / 2, -.03) + V(.12, .01, .12)) if False else None
            for y in lifts: k.ink(METAL, GALV, 1); k.tube([q(s + .06, a - .18, y - .05), q(s + .06, b + .14, y - .05)], r, 6)
            for o in (a, b): k.ink(WOOD, BOARD, 1); c = q(s, o, 0); k.box(c - V(.11, .05, .11), c + V(.11, .0, .11), .004)
            k.ink(METAL, (.36, .36, .35), 0); [k.box(q(s, o, y) - V(.04, .04, .04), q(s, o, y) + V(.04, .04, .04), .01) for y in lifts for o in (a, b)]
        for y in lifts:
            k.ink(METAL, GALV, 1); [k.tube([q(-.35, o, y - .10), q(L + .35, o, y - .10)], r, 6) for o in (a, b)]; k.level = 2; [k.tube([q(-.1, b, y + g), q(L + .1, b, y + g)], r, 8) for g in (.52, 1.02)]
            w = .225
            for i in range(5):
                s = -.3
                while s < L + .3:
                    e = min(L + .35, s + 3.9); t = .86 + .22 * ((i * 7 + int(s * 3)) % 5) / 5; k.ink(WOOD, tuple(c * t for c in BOARD), 2 if i == 2 else 1); o = a + .06 + i * (w + .006); c0, c1 = q(s + .01, o, y), q(e - .01, o + w, y + .038); k.box(c0, c1, .004); s = e
            k.ink(WOOD, tuple(c * .95 for c in BOARD), 1); k.box(q(-.1, b - .06, y + .04), q(L + .1, b - .022, y + .26), .003)
        k.ink(METAL, GALV, 1); k.tube([q(L * .12, b + .05, .1), q(L * .12 + min(L * .7, 4.2), b + .05, lifts[-1] + .5)], r, 8)
    for name, p0, p1, n in (('f', (-X, 0, F), (X, 0, F), (0, 0, 1)), ('b', (-X, 0, B), (X, 0, B), (0, 0, -1)), ('r', (X, 0, B), (X, 0, F), (1, 0, 0)), ('l', (-X, 0, B), (-X, 0, F), (-1, 0, 0))):
        if name not in gaps: face(p0, p1, n)
    if ladder:
        x, z = X - .9, F + b + .35
        for t, y in enumerate(lifts): y0 = lifts[t - 1] if t else 0; x = X - .9 - t * 1.7; zz = F + b - .25 if t else F + b + .55; z1 = F + b - .05 - (.55 if t else 0); k.ink(METAL, (.72, .73, .74), 1); [k.tube([(x + s * .19, y0, zz), (x + s * .19, y + 1.0, z1)], .02, 6) for s in (1, -1)]; n = int((y + 1 - y0) / .26); k.level = 0; [k.tube([(x - .19, y0 + .26 * i, zz + (z1 - zz) * .26 * i / (y + 1 - y0)), (x + .19, y0 + .26 * i, zz + (z1 - zz) * .26 * i / (y + 1 - y0))], .012, 6) for i in range(1, n)]
def joists(k, P, y):
    X, F, B = P['X'], P['F'], P['B']; k.ink(WOOD, PLY, 2); [k.box((x - .024, y, B + .22), (x + .024, y + .22, F - .22), 0, 'xXyY') for x in np.arange(-X + .45, X - .3, .45)]; k.ink(WOOD, (.70, .62, .46)); k.box((-X + .32, y + .22, B + .32), (X * .35, y + .242, F - .32), 0, 'yYX')
def truss(k, x, P, tint=PLY, lean=0):
    F, B, E, YR = P['F'], P['B'], P['E'], P['YR']; RG = (F + B) / 2; ov = .32; s = (YR - E) / (F - RG); w = .019; d = .10; k.ink(WOOD, tint, 2)
    def bar(p, q, lv=1):
        p, q = V(x + lean * 0, *p), V(x, *q); u = (q - p) / np.linalg.norm(q - p); n = V(0, -u[2], u[1]); k.level = lv; e = V(w, 0, 0)
        for sd in (1, -1): k.poly([p + e * sd, q + e * sd, q + e * sd + n * d, p + e * sd + n * d], (sd, 0, 0), u)
        k.poly([p - e + n * d, p + e + n * d, q + e + n * d, q - e + n * d], n, u); k.poly([p - e, p + e, q + e, q - e], -n, u)
    bar((E, B + .1), (E, F - .1), 2); [bar((E - ov * s, z0 + sg * ov), (YR, RG), 2) for z0, sg in ((F, 1), (B, -1))]; L = F - B; a, b = B + L / 3, B + 2 * L / 3; bar((E + .05, a), (E + s * L / 4 + 0, B + L / 4)); bar((E + .05, a), (YR - .1, RG)); bar((E + .05, b), (YR - .1, RG)); bar((E + .05, b), (E + s * L / 4, F - L / 4))
def site_dig(id):
    def go(me):
        P = whole(id); k = Kit(); X, F, B = P['X'], P['F'], P['B']; skins(k, P, .12, rag=False, inner=.12); slab(k, P, .10); k.ink(RENDER, MUD)   # spoil banked along the trench
        for z, s in ((F, 1), (B, -1)): mound(k, -X - .6, X + .6, z + s * .7, z + s * 2.0, .34, 9 + int(s))
        k.ink(WOOD, BOARD, 1); [(k.box((x - .03, 0, z - .03), (x + .03, .75, z + .03)), k.box((x - .03, .55, z - .5) if abs(x) > X else (x - .5, .55, z - .03), (x + .03, .66, z + .5) if abs(x) > X else (x + .5, .66, z + .03))) for x, z in ((X + 1.1, F), (X + 1.1, B), (-X - 1.1, F), (-X - 1.1, B))]; return k, (2 * X + 2.4, .8, F - B + 4), []
    return go
def site_lift(id):
    def go(me):
        P = whole(id); k = Kit(); X, F, B = P['X'], P['F'], P['B']; skins(k, P, 1.62, inner=1.35); slab(k, P); scaffold(k, X, F, B, [1.5]); bricks(k, X * .3, 1.55, F + .95, .7); bricks(k, -X * .5, 1.55, B - .95, .9); tub(k, -X * .1, 1.54, F + .9); return k, (2 * X + 3.4, 2.9, F - B + 3.6), []
    return go
def site_plate(id):
    def go(me):
        P = whole(id); k = Kit(); X, F, B, E = P['X'], P['F'], P['B'], P['E']; skins(k, P, E, rag=False, inner=E); slab(k, P); joists(k, P, 2.48); n = int((2 * X - .5) / .6); [truss(k, -X + .3 + .6 * i, P, tuple(c * (.92 + .05 * (i % 4)) for c in PLY)) for i in range(n + 1) if i < n * .72]; k.ink(WOOD, PLY, 1)
        s = (P['YR'] - E) / (F - (F + B) / 2); k.tube([(-X + .2, E + 1.0, F - 1.0 / s), (X * .4, E + 1.0, F - 1.0 / s)], .03, 5); scaffold(k, X, F, B, [1.9, 3.75]); bricks(k, X * .5, 3.8, F + .95, .5); return k, (2 * X + 3.4, P['YR'] + .1, F - B + 3.6), []
    return go
def site_felt(id):
    def go(me):
        P = whole(id); k = Kit(); X, F, B, E, YR = P['X'], P['F'], P['B'], P['E'], P['YR']; RG = (F + B) / 2; s = (YR - E) / (F - RG); ov = .22; skins(k, P, E, gables=True, rag=False, inner=E); slab(k, P); joists(k, P, 2.48); ln = math.hypot(1, s); n = V(0, 1, s) / ln; at = lambda x, t, o=0: V(x, YR - t * s, RG + t) + n * o; T = F - RG + ov
        k.ink(PAINT, (.26, .29, .32)); k.poly([at(-X - .05, 0), at(X + .05, 0), at(X + .05, T), at(-X - .05, T)], n); k.ink(P['tile'], P.get('ttint', (1, 1, 1))); bk = lambda x, t, o=0: V(x, YR - t * s, RG - t) + V(0, 1, -s) / ln * o; k.poly([bk(-X - .05, 0, .07), bk(X + .05, 0, .07), bk(X + .05, T, .07), bk(-X - .05, T, .07)], (0, 1, -s), (1, 0, 0))
        k.ink(WOOD, (.72, .60, .42), 1); m = int(T * ln / .33); [k.poly([at(-X, .33 * i / ln + .02, .03), at(X, .33 * i / ln + .02, .03), at(X, .33 * i / ln + .06, .03), at(-X, .33 * i / ln + .06, .03)], n) for i in range(1, m + 1)]
        for c in range(6): x0 = -X - .05 + (2 * X + .1) * c / 6 * .62; x1 = -X - .05 + (2 * X + .1) * (c + 1) / 6 * .62; up = (.0, .0, .1, .3, .55, .8)[c]; k.ink(P['tile'], P.get('ttint', (1, 1, 1))); k.poly([at(x0, T * up, .07), at(x1, T * up, .07), at(x1, T, .07), at(x0, T, .07)], n, (1, 0, 0)); k.ink(PAINT, (.2, .2, .2), 1); k.poly([at(x0, T * up, .03), at(x1, T * up, .03), at(x1, T * up, .07), at(x0, T * up, .07)], (0, 1, -1))
        # (tiles stand on the scaffold, not loose on the slope)
        k.ink(PAINT, (.86, .87, .88), 2)
        for side, z, hs in (('f', F, P['front']), ('b', B, P['back'])):
            g = 1 if side == 'f' else -1; k.ink(PAINT, (.84, .84, .82)); k.box((-X - .1, E - .30 * 1, z + g * .02), (X + .1, E - .06, z + g * .24), .01)
            for q in hs:
                if q[0] in ('door', 'bdoor', 'garage', 'bay'): k.ink(WOOD, PLY, 2) if q[0] != 'garage' else k.ink(PAINT, (.12, .13, .14)); k.box((q[1] + .02, q[2], z - g * .11), (q[3] - .02, q[4], z - g * .08)); continue
                window(k, q[1], q[2], q[3], q[4], z - g * .09, g, max(1, round((q[3] - q[1]) / .6)))
        scaffold(k, X, F, B, [1.9, 3.75, E + .15 - .45 + .2]) if False else scaffold(k, X, F, B, [1.9, 4.05]); return k, (2 * X + 3.4, YR + .2, F - B + 3.6), []
    return go
def window(k, x0, y0, x1, y1, z, g, n):
    k.ink(PAINT, (.86, .87, .86), 2); t = .06; [k.box((a, y0, z), (a + t, y1, z + g * .06), .006) for a in np.linspace(x0, x1 - t, n + 1)]; [k.box((x0, y, z), (x1, y + t, z + g * .06), .006) for y in (y0, y1 - t, y0 + (y1 - y0) * .68)]; k.ink(METAL, (.10, .12, .14)); k.poly([(x0, y0, z + g * .02), (x1, y0, z + g * .02), (x1, y1, z + g * .02), (x0, y1, z + g * .02)], (0, 0, g)); k.ink(PAINT, (.10, .25, .62), 1); [k.box((a + .02, y0 + .2, z + g * .061), (a + .05, y0 + .9, z + g * .063)) for a in np.linspace(x0, x1 - t, n + 1)]
# ------------------------------------------------------------------------------------------------------------------ heaps and stacks
def mound(k, x0, x1, z0, z1, h, seed, nx=14, nz=8, rough=.25):
    """Tipped earth: steep, lumpy, slumped at the foot."""
    rg = np.random.default_rng(seed); z0, z1 = min(z0, z1), max(z0, z1); G = np.zeros((nz + 1, nx + 1))
    for j in range(nz + 1):
        for i in range(nx + 1): u, v = 2 * i / nx - 1, 2 * j / nz - 1; e = max(0, 1 - (abs(u) ** 2.4 + abs(v) ** 2.0) ** .8); G[j, i] = h * e ** .72 * (1 + rough * (rg.random() - .5) * 1.6 + .18 * math.sin(i * 1.7 + seed)) - (.06 if e <= 0 else 0)
    P_ = [[V(x0 + (x1 - x0) * i / nx, G[j, i], z0 + (z1 - z0) * j / nz) + (V(rg.normal() * .06, 0, rg.normal() * .06) if 0 < i < nx and 0 < j < nz else 0) for i in range(nx + 1)] for j in range(nz + 1)]; N_ = [[None] * (nx + 1) for _ in range(nz + 1)]
    for j in range(nz + 1):
        for i in range(nx + 1): a, b, c, d = P_[j][max(0, i - 1)], P_[j][min(nx, i + 1)], P_[max(0, j - 1)][i], P_[min(nz, j + 1)][i]; n = np.cross(d - c, b - a); N_[j][i] = n / np.linalg.norm(n) * (1 if n[1] > 0 else -1)
    for j in range(nz):
        for i in range(nx): q = [(j, i), (j, i + 1), (j + 1, i + 1), (j + 1, i)]; k.poly([P_[a][b] for a, b in q], sum(N_[a][b] for a, b in q), (1, 0, 0), (0, 0), [N_[a][b] for a, b in q])
def bricks(k, x, y, z, h=1.0, tint=None, mat=RED):
    k.ink(mat, tint or (1, 1, 1), 2); k.box((x - .5, y + .02, z - .33), (x + .5, y + h, z + .33), .008); k.ink(PAINT, (.06, .07, .08), 1); [k.box((x + q - .01, y, z - .335), (x + q + .01, y + h + .006, z + .335)) for q in (-.28, .28)]
def tub(k, x, y, z): k.ink(PAINT, (.05, .05, .055), 1); k.lathe((x, y, z), [(.30, 0), (.36, .34), (.37, .35), (.33, .35), (.30, .26), (0, .26)], 16); k.ink(RENDER, (.56, .54, .49), 1); k.lathe((x, y + .27, z), [(.31, 0), (.2, .05), (0, .07)], 14)
def pallet(k, x, z, w=1.2, d=1.0): k.ink(WOOD, (.62, .50, .36), 1); [k.box((x - w / 2, .11, z - d / 2 + (d - .1) * i / 6), (x + w / 2, .13, z - d / 2 + (d - .1) * i / 6 + .1)) for i in range(7)]; [k.box((x - w / 2 + (w - .1) * i / 2, 0, z - d / 2), (x - w / 2 + (w - .1) * i / 2 + .1, .11, z + d / 2)) for i in range(3)]
def wrap_(k, a, b, tint=(.80, .82, .84)):   # shrink film round a pack, its top bagged
    k.ink(PAINT, tint, 2); k.box(a, b, .03); k.ink(PAINT, tuple(c * .88 for c in tint), 1); [k.box((a[0] - .004, y, a[2] - .004), (b[0] + .004, y + .012, b[2] + .004)) for y in np.arange(a[1] + .2, b[1], .23)]
def made(f, size):
    def go(id): k = Kit(); f(k); P = np.array(k.P); return k, size or tuple(P.max(0) - P.min(0)), []
    return go
def brickstack(k):
    mats = [(RED, (1, 1, 1)), (RED, (1, 1, 1)), (BUFF, (.96, .93, .9)), (RED, (1, 1, 1)), (BUFF, (.96, .93, .9))]
    for i, (m, t) in enumerate(mats): x = -2.3 + 1.12 * i; bricks(k, x, .0, 0 + .05 * math.sin(i * 3), .98, t, m); bricks(k, x + .03, 1.0, .02, .98, t, m) if i % 3 else None
def blockstack(k):
    for i in range(4):
        x = -1.95 + 1.3 * i; pallet(k, x, 0)
        for t in range(2 if i % 2 else 1): k.ink(RENDER, BLOCK, 2); y = .13 + t * .92; k.box((x - .55, y, -.45), (x + .55, y + .88, .45), .006); k.ink(RENDER, (.40, .40, .39), 1); [k.box((x - .553, y + .22 * j, -.453), (x + .553, y + .22 * j + .01, .453)) for j in (1, 2, 3)]; [k.box((x - .55 + .215 * j, y, -.454), (x - .545 + .215 * j, y + .88, .454)) for j in range(1, 6)]
def trusspack(k):
    P = whole('new.a'); P = dict(P, E=.55, YR=.55 + P['YR'] - P['E']); k.ink(WOOD, (.5, .4, .3), 2); [k.box((-.6, 0, z - .06), (.6, .5, z + .06), .005) for z in (-3.2, 0, 3.0)]; [truss(k, -.35 + .05 * i, P, tuple(c * (.9 + .06 * (i % 3)) for c in PLY)) for i in range(14)]
def timber(k):
    k.ink(WOOD, (.5, .42, .32), 1); [k.box((x - .05, 0, -.5), (x + .05, .1, 1.2)) for x in (-1.8, 0, 1.8)]
    for j in range(5):
        for i in range(7): t = .9 + .2 * ((i * 3 + j * 5) % 7) / 7; k.ink(WOOD, tuple(c * t for c in PLY), 1); e = .12 * math.sin(i * 2 + j * 3); k.box((-2.4 + e, .1 + .10 * j, -.45 + .075 * i), (2.4 + e, .19 + .10 * j, -.45 + .075 * i + .068), .003)
    k.ink(WOOD, (.72, .64, .48), 2); k.box((-1.2, .1, .25), (1.2, .55, 1.15), .004)
def sandbags(k):
    for i, (x, t, f) in enumerate(((-1.1, (.74, .60, .36), .9), (0, (.60, .59, .56), .8), (1.1, (.74, .60, .36), .5))):
        k.ink(PAINT, (.82, .82, .78), 2); h = .85 * f + .1; prof = [(.44, 0), (.52, .2), (.53, h * .6), (.50, h), (.47, h + .02)]; k.lathe((x, 0, 0), prof, 14, .3 * i); k.ink(RENDER, t, 2); k.lathe((x, h - .12, 0), [(.48, 0), (.3, .14), (0, .24)], 14); k.ink(PAINT, (.10, .25, .55), 1); [k.tube([(x + a * .38, h, b * .38), (x + a * .44, h + .22, b * .44), (x + a * .28, h + .2, b * .44)], .014, 5) for a in (1, -1) for b in (1, -1)]
def pipes(k):
    k.ink(PAINT, (.62, .25, .06), 2)
    for j, n in enumerate((7, 6, 5)):
        for i in range(n): z = (i - n / 2) * .23; y = .12 + .2 * j; k.tube([(-3, y, z), (3, y, z)], .11, 14); k.ink(PAINT, (.05, .03, .02), 1); [k.lathe((0, 0, 0), [(0, 0)], 3) for _ in ()]; k.ink(PAINT, (.62, .25, .06), 2)
    k.ink(WOOD, PLY, 1); [k.box((x - .04, 0, s * .9 - .04), (x + .04, .8, s * .9 + .04)) for x in (-2, 2) for s in (1, -1)]
    k.ink(RENDER, (.62, .62, .60), 2); [k.lathe((x, .0 + y, 2.2), [(.60, 0), (.66, 0), (.66, .5), (.60, .5), (.60, 0)], 22) for x, y in ((-2, 0), (-2, .51), (-.5, 0), (.95, 0), (.95, .51), (.95, 1.02))]
def kerbs(k):
    for i in range(3):
        x = -1.5 + 1.5 * i; pallet(k, x, 0); k.ink(RENDER, (.66, .66, .64), 1)
        for j in range(4 - i % 2):
            for q in range(6): k.box((x - .46, .13 + .155 * j, -.45 + .15 * q), (x + .46, .28 + .155 * j, -.45 + .15 * q + .135), .012)
def heap(big, seed):
    def go(k):
        k.zoom = {RENDER: .7}; k.ink(RENDER, MUD); w = 7.5 if big else 3.4; mound(k, -w, w, -w * .55, w * .55, 3.0 if big else 1.25, seed, 20 if big else 14, 12 if big else 9, .30); k.ink(RENDER, tuple(c * .8 for c in MUD), 1); rg = np.random.default_rng(seed)
        for _ in range(26 if big else 12): a = rg.random() * 6.28; r = rg.uniform(.85, 1.12); x, z = w * r * math.cos(a), w * .55 * r * math.sin(a); s = rg.uniform(.1, .26); k.lathe((x, -.03, z), [(s, 0), (s * .9, s * .5), (s * .4, s * .85), (0, s * .9)], 7, a)
    return go
def stone(k): k.zoom = {RENDER: .6}; k.ink(RENDER, (.56, .54, .50)); mound(k, -2.8, 2.8, -1.9, 1.9, 1.35, 5, 16, 11, .34)
# ------------------------------------------------------------------------------------------------------------------ fencing, cabins, signs
def heras(k):
    """One panel of mesh fence, 3.5 m, in its rubber feet."""
    k.ink(METAL, GALV, 2); w = 1.72; r = .019; k.tube([(-w, .12, 0), (-w, 2.0, 0), (w, 2.0, 0), (w, .12, 0), (-w, .12, 0)], r, 7); k.level = 1; k.tube([(-w, 1.05, 0), (w, 1.05, 0)], .012, 5); k.level = 0; [k.tube([(x, .14, 0), (x, 1.98, 0)], .0035, 3) for x in np.linspace(-w + .1, w - .1, 33)]; [k.tube([(-w, y, .004), (w, y, .004)], .003, 3) for y in np.linspace(.35, 1.85, 7)]
    k.ink(PAINT, (.06, .06, .065), 2); [k.box((x - .12, 0, -.34), (x + .12, .13, .34), .03) for x in (-w, w)]
def hoarding(k):
    """Painted ply on posts, the builder's green, a run of it."""
    k.ink(WOOD, PLY, 1); [k.box((x - .05, 0, -.16), (x + .05, 2.4, -.06)) for x in (-1.83, 0, 1.83)]; [k.box((-1.85, y, -.06), (1.85, y + .09, -.02)) for y in (.4, 1.3, 2.2)]; k.ink(PAINT, (.06, .20, .16), 2); [k.box((-1.83 + 1.22 * i + .003, .05, -.02), (-.61 + 1.22 * i - .003, 2.42, 0), .002) for i in range(3)]; k.ink(PAINT, (.86, .85, .80), 2); k.box((-1.83, 1.95, .0), (1.83, 2.12, .004)); k.ink(PAINT, (.05, .16, .13), 1); k.box((-1.86, 2.42, -.08), (1.86, 2.46, .03), .005)
def cabin(k, y=0, c=(.10, .24, .34), door=True, x=0):
    X, Z = 4.8, 1.5; H = 2.65; k.ink(PAINT, c, 2); k.box((x - X, y + .1, -Z), (x + X, y + H, Z), .03); k.ink(PAINT, tuple(q * .7 for q in c), 1); [k.box((x + a - .02, y + .2, s * Z - (.0 if s > 0 else .018)), (x + a + .02, y + H - .1, s * Z + (.018 if s > 0 else 0))) for a in np.arange(-X + .3, X, .3) for s in (1, -1)]; [k.box((x + s * X - .09, y, t * Z - .09), (x + s * X + .09, y + H + .03, t * Z + .09), .01) for s in (1, -1) for t in (1, -1)]; k.ink(METAL, (.55, .57, .58), 1); k.box((x - X - .02, y + H, -Z - .02), (x + X + .02, y + H + .05, Z + .02), .01)
    for a in (-2.6, 2.4): k.ink(PAINT, (.80, .81, .80), 2); k.box((x + a - .65, y + 1.0, Z), (x + a + .65, y + 2.05, Z + .05), .01); k.ink(METAL, (.09, .11, .13)); k.box((x + a - .58, y + 1.07, Z + .03), (x + a + .58, y + 1.98, Z + .053)); k.ink(METAL, (.45, .46, .47), 1); [k.box((x + a - .62 + .2 * i, y + 1.0, Z + .07), (x + a - .6 + .2 * i, y + 2.05, Z + .085)) for i in range(7)]
    k.ink(PAINT, (.62, .63, .62), 2); k.box((x - .48, y + .12, Z), (x + .45, y + 2.15, Z + .04), .01); k.ink(METAL, STEEL, 0); k.box((x + .28, y + 1.05, Z + .04), (x + .36, y + 1.2, Z + .1)); k.ink(PAINT, (.85, .85, .80), 0); k.box((x + .7, y + 2.2, Z), (x + 1.0, y + 2.34, Z + .18), .01)
def offices(k):
    """Two up, two down and a stair on the end: where the site's run from."""
    cabin(k); cabin(k, 2.72, (.10, .24, .34)); k.ink(METAL, (.52, .54, .55), 1); n = 13
    for i in range(n): y = 2.72 * (i + 1) / n; x = 2.9 - .26 * i; k.box((x - .14, y - .03, 1.75), (x + .14, y, 2.65), .004)
    for z in (1.75, 2.65): k.tube([(3.05, .1, z), (3.05, 1.0, z), (-.55, 3.72, z), (-1.5, 3.72, z)], .024, 7); k.box((-1.6, 2.64, z - .02), (-.3, 2.72, z + .02)); k.tube([(3.0, 0, z), (-.4, 2.68, z)], .05, 6)
    k.box((-1.6, 2.66, 1.55), (-.3, 2.72, 2.67), .004); [k.tube([(-1.5, 0, z), (-1.5, 3.72, z)], .03, 7) for z in (1.75, 2.65)]
def loo(k):
    c = (.06, .25, .48); k.ink(PAINT, c, 2); k.box((-.55, .1, -.55), (.55, 2.12, .55), .05); k.ink(PAINT, (.80, .81, .82), 2); k.box((-.58, 2.1, -.58), (.58, 2.24, .58), .06); k.lathe((-.3, 2.2, -.3), [(.06, 0), (.06, .2), (0, .2)], 10); k.ink(PAINT, tuple(q * 1.25 for q in c), 1); k.box((-.42, .2, .55), (.42, 2.0, .575), .015); k.ink(PAINT, (.9, .9, .9), 0); k.box((.24, 1.05, .575), (.36, 1.12, .6), .005); [k.box((-.3, 1.75 + .05 * i, .575), (.3, 1.77 + .05 * i, .58)) for i in range(4)]; k.ink(PAINT, (.05, .05, .055), 1); k.box((-.6, 0, -.6), (.6, .1, .6), .02)
def silo(k):
    k.ink(PAINT, (.74, .76, .76), 2); k.lathe((0, 2.0, 0), [(.12, 0), (1.15, 1.35), (1.18, 1.42), (1.18, 4.3), (1.05, 4.6), (.3, 4.8), (0, 4.8)], 28); k.ink(PAINT, (.60, .10, .08), 1); k.lathe((0, 4.3, 0), [(1.19, 0), (1.19, .9)], 28); k.ink(METAL, (.42, .44, .46), 2); [(k.box((a * 1.02 - .06, 0, b * 1.02 - .06), (a * 1.02 + .06, 3.8, b * 1.02 + .06), .008), k.box((a * 1.02 - .2, -.02, b * 1.02 - .2), (a * 1.02 + .2, .03, b * 1.02 + .2))) for a in (1, -1) for b in (1, -1)]; [k.box((-1.05, y, b * 1.02 - .04), (1.05, y + .08, b * 1.02 + .04)) for y in (.5, 1.7) for b in (1, -1)]; [k.box((a * 1.02 - .04, y, -1.05), (a * 1.02 + .04, y + .08, 1.05)) for y in (.5, 1.7) for a in (1, -1)]; k.ink(PAINT, YELLOW, 2); k.box((-.35, .7, -.3), (1.5, 1.15, .3), .04); k.tube([(1.5, .95, 0), (2.1, .95, 0)], .13, 14); [k.tube([(a * .55 + .1, 1.0, a * .2), (a * .55 + .1, 6.7, 1.22)], .018, 6) for a in ()]
def skip(k):
    c = (.72, .50, .03); k.ink(PAINT, c, 2); B_ = [(-1.05, .12), (1.05, .12), (1.85, 1.25), (-1.85, 1.25)]; w = .85
    for s in (1, -1): k.poly([(x, y, s * w) for x, y in B_], (0, 0, s)); k.poly([(x * .985, y + .02, s * (w - .03)) for x, y in B_], (0, 0, -s))
    for s in (1, -1): k.poly([(s * 1.05, .12, -w), (s * 1.05, .12, w), (s * 1.85, 1.25, w), (s * 1.85, 1.25, -w)], (s, -.7, 0)); k.poly([(s * 1.02, .14, -w), (s * 1.02, .14, w), (s * 1.82, 1.25, w), (s * 1.82, 1.25, -w)], (-s, .7, 0))
    k.poly([(-1.05, .14, -w), (1.05, .14, -w), (1.05, .14, w), (-1.05, .14, w)], (0, 1, 0)); k.level = 1; [k.box((-1.9, 1.2, s * w - .04), (1.9, 1.3, s * w + .04), .01) for s in (1, -1)]; [k.box((s * 1.85 - .04, 1.2, -w), (s * 1.85 + .04, 1.3, w), .01) for s in (1, -1)]; [k.box((x - .03, .2, s * w), (x + .03, 1.2, s * (w + .03))) for x in (-.9, -.3, .3, .9) for s in (1, -1)]; [k.tube([(x, .75, s * (w + .02)), (x, .75, s * (w + .16))], .05, 10) for x in (-.9, .9) for s in (1, -1)]
    k.ink(WOOD, PLY, 1); rg = np.random.default_rng(3); [k.tube([(rg.uniform(-1.3, 1.3), .7, rg.uniform(-.6, .6)), (rg.uniform(-1.6, 1.6), rg.uniform(1.2, 1.75), rg.uniform(-.7, .7))], .035, 4) for _ in range(9)]; k.ink(RENDER, (.60, .56, .49)); o = len(k.P); mound(k, -1.45, 1.45, -.78, .78, .42, 8, 12, 8, .4)
    for i in range(o, len(k.P)): k.P[i] = k.P[i] + V(0, .92, 0)
def salesboard(k): k.ink(WOOD, (.80, .80, .76), 2); [k.box((x - .05, 0, -.05), (x + .05, 3.9, .05), .006) for x in (-1.35, 1.35)]; k.ink(PAINT, (.05, .17, .14), 2); k.box((-1.55, 1.5, .05), (1.55, 3.75, .10), .01); k.ink(PAINT, (.88, .86, .80), 1); k.box((-1.48, 1.57, .10), (1.48, 1.95, .104)); k.box((-1.48, 1.57, -.0), (1.48, 1.6, .0)) if False else None
def flag(k): k.ink(METAL, (.84, .85, .85), 2); k.lathe((0, 0, 0), [(.045, 0), (.03, 6.0), (.05, 6.05), (0, 6.1)], 12); k.ink(PAINT, (.05, .20, .16), 2); n = 9; P_ = [(.05 + 1.0 * i / n, .07 * math.sin(i * 1.1)) for i in range(n + 1)]; [k.poly([(a, 3.9, b), (c, 3.9, d), (c, 5.95, d), (a, 5.95, b)], (0, 0, s)) for (a, b), (c, d) in zip(P_, P_[1:]) for s in (1, -1)]
# ------------------------------------------------------------------------------------------------------------------ plant
def wheel(k, x, y, z, r, w, hub, s=1, lugs=True):
    """A site tyre on its rim, its axle along z."""
    M = 28; ring = lambda a, rr, zz: V(x + rr * math.cos(a), y + rr * math.sin(a), z + zz); prof = [(r * .52, -w / 2 + .02), (r * .80, -w / 2), (r * .97, -w / 2 + .05), (r, -w / 4), (r, w / 4), (r * .97, w / 2 - .05), (r * .80, w / 2), (r * .52, w / 2 - .02)]; k.ink(PAINT, (.045, .045, .047), 2)
    for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
        for i in range(M): a, b = 2 * math.pi * i / M, 2 * math.pi * (i + 1) / M; n = lambda t: V(math.cos(t) * (z1 - z0), math.sin(t) * (z1 - z0), -(r1 - r0)); k.poly([ring(a, r0, z0), ring(b, r0, z0), ring(b, r1, z1), ring(a, r1, z1)], n((a + b) / 2), None, (0, 0), [n(a) / (np.linalg.norm(n(a)) + 1e-9), n(b) / (np.linalg.norm(n(b)) + 1e-9), n(b) / (np.linalg.norm(n(b)) + 1e-9), n(a) / (np.linalg.norm(n(a)) + 1e-9)])
    if lugs:
        k.level = 1
        for i in range(18):
            for sd in (1, -1): a = 2 * math.pi * (i + (.5 if sd > 0 else 0)) / 18; u, v = V(math.cos(a), math.sin(a), 0), V(-math.sin(a), math.cos(a), 0); c = V(x, y, z + sd * w * .22); p = lambda q, t, o: c + u * (r + o) + v * q + V(0, 0, t + 0) + v * (sd * t * .35); k.poly([p(-.035, -w * .24, .03), p(.035, -w * .24, .03), p(.035, w * .24, .03), p(-.035, w * .24, .03)], u); k.poly([p(.035, -w * .24, .03), p(.045, -w * .24, 0), p(.045, w * .24, 0), p(.035, w * .24, .03)], v); k.poly([p(-.035, -w * .24, .03), p(-.045, -w * .24, 0), p(-.045, w * .24, 0), p(-.035, w * .24, .03)], -v)
    for sd in (1, -1):
        k.ink(PAINT, hub, 2); z1 = z + sd * (w / 2 - .06); R_ = [(r * .54, 0), (r * .46, .03), (r * .40, -.05), (r * .18, -.03), (r * .16, .05), (0, .06)]
        for (r0, d0), (r1, d1) in zip(R_, R_[1:]):
            for i in range(20): a, b = 2 * math.pi * i / 20, 2 * math.pi * (i + 1) / 20; f = lambda t, rr, d: V(x + rr * math.cos(t), y + rr * math.sin(t), z1 + sd * d); m = (a + b) / 2; k.poly([f(a, r0, d0), f(b, r0, d0), f(b, r1, d1), f(a, r1, d1)], V(math.cos(m) * (d0 - d1) * -1 * -1, math.sin(m) * (d0 - d1), sd * (r0 - r1)))
        k.ink(METAL, STEEL, 0); [k.tube([(x + r * .3 * math.cos(a), y + r * .3 * math.sin(a), z1 - sd * .05), (x + r * .3 * math.cos(a), y + r * .3 * math.sin(a), z1 + sd * .0)], .022, 6) for a in np.linspace(0, 2 * math.pi, 9)[:-1]]
def hull(k, prof, z0, z1, c=.03):
    """A body: its outline seen from the side, from one side to the other, its edges eased."""
    n = len(prof); A = sum(prof[i][0] * prof[(i + 1) % n][1] - prof[(i + 1) % n][0] * prof[i][1] for i in range(n)); prof = prof if A > 0 else prof[::-1]; cx, cy = sum(p[0] for p in prof) / n, sum(p[1] for p in prof) / n
    def inn(i):
        p, a, b = V(*prof[i], 0), V(*prof[i - 1], 0), V(*prof[(i + 1) % n], 0); u, v = (p - a) / np.linalg.norm(p - a), (b - p) / np.linalg.norm(b - p); m, q = V(-u[1], u[0], 0), V(-v[1], v[0], 0); o = m + q; return p + o / max(.35, np.dot(o, m)) * c
    I = [inn(i) for i in range(n)]; [k.poly([V(p[0], p[1], z) for p in I], (0, 0, s)) for z, s in ((z0, -1), (z1, 1))]
    for i in range(n):
        j = (i + 1) % n; a, b = V(*prof[i], 0), V(*prof[j], 0); d = b - a; out = V(d[1], -d[0], 0); k.poly([a + V(0, 0, z0 + c), b + V(0, 0, z0 + c), b + V(0, 0, z1 - c), a + V(0, 0, z1 - c)], out, (0, 0, 1) if abs(d[0]) > abs(d[1]) else None); o = out / np.linalg.norm(out)
        for z, s in ((z0, -1), (z1, 1)): k.poly([a + V(0, 0, z - s * c), b + V(0, 0, z - s * c), V(I[j][0], I[j][1], z), V(I[i][0], I[i][1], z)], o + V(0, 0, s))
def beam(k, p, q, w, h0, h1=None):
    """A box section arm from p to q in the xy plane, w across."""
    p, q = V(*p), V(*q); u = (q - p) / np.linalg.norm(q - p); n = V(-u[1], u[0], 0); h1 = h1 or h0; pr = [p - n * h0 / 2, q - n * h1 / 2, q + n * h1 / 2, p + n * h0 / 2]; hull(k, [(a[0], a[1]) for a in pr], p[2] - w / 2, p[2] + w / 2, .018)
def ram(k, p, q, r=.055, out=.55): p, q = V(*p), V(*q); k.ink(PAINT, STEEL, 2); k.tube([p, p + (q - p) * out], r, 14); k.ink(METAL, (.80, .82, .84), 2); k.tube([p + (q - p) * out, q], r * .58, 12); k.ink(METAL, STEEL, 1); [k.tube([c - V(0, 0, .12), c + V(0, 0, .12)], r * .75, 10) for c in (p, q)]
def cab(k, x0, x1, y0, y1, z0, z1, c, rake=.18):
    """Glass all round on posts, a roof, a seat and a wheel inside."""
    pr = [(x0, y0), (x1, y0), (x1, y0 + (y1 - y0) * .45), (x1 - rake, y1), (x0 + .05, y1)]; k.ink(METAL, (.07, .09, .10), 2); hull(k, [(x0 + .05, y0 + .5), (x1 - .04, y0 + .5), (x1 - .04, y0 + (y1 - y0) * .46), (x1 - rake - .03, y1 - .05), (x0 + .09, y1 - .05)], z0 + .03, z1 - .03, .02); k.ink(PAINT, c, 2); hull(k, [(x0, y0), (x1, y0), (x1, y0 + .55), (x0, y0 + .55)], z0, z1, .03); k.ink(PAINT, STEEL, 2)
    for z in (z0 + .035, z1 - .035): [k.tube([(a[0], a[1], z), (b[0], b[1], z)], .035, 7) for a, b in (((x0 + .03, y0 + .5), (x0 + .07, y1)), ((x1 - .02, y0 + .5), (x1 - .02, y0 + (y1 - y0) * .45)), ((x1 - .02, y0 + (y1 - y0) * .45), (x1 - rake, y1)), ((x0 + (x1 - x0) * .42, y0 + .5), (x0 + (x1 - x0) * .42, y1)))]
    k.ink(PAINT, c, 2); hull(k, [(x0 - .03, y1 - .03), (x1 - rake + .08, y1 - .03), (x1 - rake, y1 + .09), (x0 + .05, y1 + .09)], z0 - .03, z1 + .03, .03); k.ink(PAINT, (.85, .42, .03), 1); k.lathe((x0 + .25, y1 + .09, (z0 + z1) / 2), [(.07, 0), (.07, .12), (.05, .16), (0, .17)], 12)
def digger(k):
    """A thirteen tonne tracked excavator, its bucket down."""
    c = YELLOW; k.ink(PAINT, STEEL, 2)
    for s in (1, -1):
        z0, z1 = sorted((s * .78, s * 1.28)); N = 40; L, r = 1.38, .40; pt = lambda t: (lambda a: (L + r * math.cos(a), r + .03 + r * math.sin(a)) if t < .25 else (L - 2 * L * (t - .25) * 4, 2 * r + .03) if t < .5 else (-L + r * math.cos(a), r + .03 + r * math.sin(a)) if t < .75 else (-L + 2 * L * (t - .75) * 4, .03))(-math.pi / 2 + math.pi * t * 4 if t < .25 else math.pi / 2 + math.pi * (t - .5) * 4)
        T = [pt(i / N) for i in range(N)]; k.ink(METAL, (.20, .19, .18), 2); [k.poly([(a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), (a[0], a[1], z1)], (b[1] - a[1], -(b[0] - a[0]), 0)) for a, b in zip(T, T[1:] + T[:1])]; k.level = 1
        for a, b in zip(T, T[1:] + T[:1]): u = V(b[0] - a[0], b[1] - a[1], 0); l = np.linalg.norm(u); u /= l; n = V(u[1], -u[0], 0); m = V((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, 0); k.poly([m - u * .025 + n * .035 + V(0, 0, z0), m + u * .025 + n * .035 + V(0, 0, z0), m + u * .025 + n * .035 + V(0, 0, z1), m - u * .025 + n * .035 + V(0, 0, z1)], n); [k.poly([m + u * g * .025 + n * .035 + V(0, 0, z0), m + u * g * .04 + V(0, 0, z0), m + u * g * .04 + V(0, 0, z1), m + u * g * .025 + n * .035 + V(0, 0, z1)], u * g) for g in (1, -1)]
        k.ink(PAINT, STEEL, 2); hull(k, [(-L, .16), (L, .16), (L - .1, .68), (-L + .1, .68)], z0 + .09, z1 - .09, .03)
        for x in (-L, L): wheelp = [(.0, 0)]; k.ink(PAINT, c, 2); k.tube([(x, r + .03, z0 - .01), (x, r + .03, z1 + .01)], .27, 20); k.ink(PAINT, STEEL, 1); k.tube([(x, r + .03, z0 - .02), (x, r + .03, z1 + .02)], .10, 12)
        k.ink(METAL, (.3, .3, .3), 1); [k.tube([(x, .20, z0 + .04), (x, .20, z1 - .04)], .10, 12) for x in np.linspace(-.95, .95, 6)]
    k.ink(PAINT, STEEL, 2); k.box((-.8, .45, -.8), (.8, .88, .8), .04); k.lathe((0, .85, 0), [(.62, 0), (.62, .14)], 24); k.ink(PAINT, c, 2); hull(k, [(-2.05, 1.0), (1.05, 1.0), (1.05, 1.45), (.1, 1.5), (-.15, 2.02), (-1.75, 2.02), (-2.2, 1.7), (-2.2, 1.15)], -1.22, .15, .05); hull(k, [(-2.05, 1.0), (-.25, 1.0), (-.25, 2.02), (-1.75, 2.02), (-2.2, 1.7), (-2.2, 1.15)], .15, 1.22, .05); k.ink(PAINT, STEEL, 1); [k.box((-1.7 + .09 * i, 1.25, 1.22), (-1.66 + .09 * i, 1.75, 1.232)) for i in range(12)]; k.box((-2.21, 1.3, -1.0), (-2.19, 1.42, 1.0)); k.tube([(-1.1, 2.0, -.6), (-1.1, 2.45, -.6), (-1.18, 2.55, -.6)], .05, 10)
    cab(k, -.28, 1.15, 1.0, 2.72, .2, 1.18, c); k.ink(PAINT, c, 2); B1, B2, D1 = (.75, 1.55, -.35), (2.2, 3.15, -.35), (4.0, 2.9, -.35); beam(k, B1, B2, .34, .42, .50); beam(k, B2, D1, .32, .50, .30); S1 = (4.55, .75, -.35); beam(k, (3.72, 3.28, -.35), S1, .26, .40, .22); [ram(k, (.95, 1.15, -.35 + s * .26), (2.35, 2.75, -.35 + s * .26), .06) for s in (1, -1)]; ram(k, (2.2, 3.55, -.35), (3.65, 3.42, -.35), .065); ram(k, (4.05, 3.05, -.35), (4.62, 1.35, -.35), .05); k.ink(METAL, (.25, .25, .25), 1); beam(k, (4.62, 1.35, -.35), (4.95, .78, -.35), .14, .09)
    k.ink(METAL, (.30, .29, .27), 2); bk = [(4.5, .85), (5.0, .80), (5.12, .45), (4.95, .12), (4.55, .02), (4.1, .1), (4.28, .4)]; hull(k, bk[:6] + [(4.2, .18), (4.52, .16), (4.85, .26), (4.95, .48), (4.86, .68), (4.5, .74)], -.85, .15, .01) if False else hull(k, bk, -.85, .15, .03); [k.box((4.0, .03, z - .04), (4.16, .09, z + .04), .01) for z in np.linspace(-.8, .1, 5)]; k.ink(PAINT, (.05, .05, .05), 1); [k.tube([(.9, 1.7, -.35 + s), (1.6, 2.65, -.35 + s), (2.3, 3.5, -.35 + s), (3.1, 3.42, -.35 + s)], .016, 6) for s in (-.06, 0, .06)]
def telehandler(k):
    """What carries everything: four big wheels, a cab on one side, a long boom down the other, forks."""
    c = YELLOW; R_ = .62; [wheel(k, x, R_, s * .95, R_, .42, (.74, .74, .70)) for x in (-1.35, 1.45) for s in (1, -1)]; k.ink(PAINT, STEEL, 2); hull(k, [(-2.0, .55), (2.0, .55), (2.0, .95), (-2.0, .95)], -.62, .62, .04); k.ink(PAINT, c, 2); hull(k, [(-2.3, .8), (.6, .8), (.6, 1.2), (-.2, 1.25), (-2.1, 1.3), (-2.35, 1.1)], -1.15, -.35, .05); hull(k, [(-2.45, .75), (-1.9, .75), (-1.9, 1.75), (-2.25, 1.75), (-2.45, 1.5)], -.95, 1.05, .05); cab(k, -.85, .75, .85, 2.35, .22, 1.12, c); k.ink(PAINT, STEEL, 2)
    for x in (-1.35, 1.45):
        for s in (1, -1):
            A = np.linspace(.3, math.pi - .3, 12); z0, z1 = sorted((s * .74, s * 1.2)); f = lambda a, r, z: V(x + r * math.cos(a), R_ + r * math.sin(a), z)
            for a, b in zip(A, A[1:]): m = (a + b) / 2; u = V(math.cos(m), math.sin(m), 0); k.poly([f(a, .74, z0), f(b, .74, z0), f(b, .74, z1), f(a, .74, z1)], u); k.poly([f(a, .715, z0), f(b, .715, z0), f(b, .715, z1), f(a, .715, z1)], -u); [k.poly([f(a, .69, z), f(b, .69, z), f(b, .74, z), f(a, .74, z)], (0, 0, g)) for z, g in ((z0, -1), (z1, 1))]
    k.ink(PAINT, c, 2); beam(k, (-2.15, 1.78, -.15), (1.2, 1.32, -.15), .34, .36); k.ink(PAINT, tuple(q * .9 for q in c), 2); beam(k, (1.1, 1.33, -.15), (2.75, 1.10, -.15), .27, .28); beam(k, (2.65, 1.12, -.15), (3.05, .55, -.15), .24, .26); ram(k, (-1.0, 1.0, -.15), (.3, 1.32, -.15), .06); k.ink(METAL, STEEL, 2); [k.box((3.05, .2 + .55 * i, -.75), (3.12, .3 + .55 * i, .45), .01) for i in range(2)]; [k.box((3.03, .12, z - .04), (3.15, 1.0, z + .04), .01) for z in (-.75, .45, -.15)]; [k.box((3.1, .12, z - .06), (4.3, .17, z + .06), .012) for z in (-.5, .2)]; k.ink(PAINT, (.85, .83, .78), 1); [k.box((1.98, .8, s * .5 - .09), (2.03, .95, s * .5 + .09), .01) for s in (1, -1)]; k.ink(PAINT, (.55, .04, .03), 1); [k.box((-2.47, .95, s * .8 - .08), (-2.44, 1.15, s * .8 + .08), .01) for s in (1, -1)]
def dumper(k):
    """A six tonner: the skip in front, the driver behind it under a roll bar."""
    c = YELLOW; R_ = .55; [wheel(k, x, R_, s * .88, R_, .46, (.72, .72, .68)) for x in (-1.15, 1.05) for s in (1, -1)]; k.ink(PAINT, STEEL, 2); hull(k, [(-1.7, .5), (1.4, .5), (1.4, .78), (-1.7, .78)], -.42, .42, .04); k.ink(PAINT, c, 2); hull(k, [(-1.85, .75), (-.35, .75), (-.35, 1.2), (-.6, 1.25), (-1.0, 1.5), (-1.7, 1.5), (-1.85, 1.35)], -.55, .55, .06)
    o = [(.05, .95), (1.2, .85), (2.05, 1.5), (1.95, 1.62), (.9, 1.72), (-.15, 1.72)]; i_ = [(.14, 1.02), (1.16, .93), (1.93, 1.52), (.9, 1.66), (-.05, 1.66)]
    for s in (1, -1): k.poly([(x, y, s * .92) for x, y in o], (0, 0, s)); k.poly([(x, y, s * .87) for x, y in i_], (0, 0, -s))
    for p, q in zip(o, o[1:] + o[:1]):
        if p[1] > 1.6 and q[1] > 1.6: continue
        k.poly([(p[0], p[1], -.92), (q[0], q[1], -.92), (q[0], q[1], .92), (p[0], p[1], .92)], (q[1] - p[1], -(q[0] - p[0]), 0))
    k.level = 1; [k.box((-.15, 1.66, s * .9 - .04), (1.9, 1.74, s * .9 + .04), .012) for s in (1, -1)]; k.ink(RENDER, MUD); k.zoom = {RENDER: .7}; mound(k, .0, 1.8, -.85, .85, .45, 6, 10, 8, .3); lift = 1.35
    m_ = [i for i, (mt, t) in enumerate(zip(k.S, k.C)) if mt == RENDER]; 
    for i in m_: k.P[i] = k.P[i] + V(0, lift, 0)
    k.ink(PAINT, STEEL, 2); k.box((-1.25, 1.5, -.28), (-.75, 1.62, .28), .04); k.box((-1.35, 1.55, -.28), (-1.22, 2.0, .28), .04); k.tube([(-.55, 1.2, 0), (-.45, 1.75, 0)], .03, 8); k.tube([(-.45 + .2 * math.sin(a) * .3, 1.76 + .2 * math.sin(a) * .1, .2 * math.cos(a)) for a in np.linspace(0, 2 * math.pi, 17)], .016, 6); k.tube([(-1.45, 1.4, -.5), (-1.45, 2.75, -.46), (-1.45, 2.85, -.36), (-1.45, 2.85, .36), (-1.45, 2.75, .46), (-1.45, 1.4, .5)], .035, 10); k.ink(PAINT, (.85, .42, .03), 1); k.lathe((-1.45, 2.88, 0), [(.06, 0), (.06, .11), (0, .15)], 10)
def roller(k): pass
SHELLS = {f'site.{s}.{t}': f(f'new.{t}') for s, f in (('dig', site_dig), ('lift', site_lift), ('plate', site_plate), ('felt', site_felt)) for t in ('a', 'c')}
MAKES = {**SHELLS, **{'site.' + n: made(f, None) for n, f in dict(bricks=brickstack, blocks=blockstack, trusses=trusspack, timber=timber, sand=sandbags, pipes=pipes, kerbs=kerbs, heap=heap(True, 4), heap2=heap(False, 7), stone=stone, heras=heras, hoarding=hoarding, cabin=cabin, offices=offices, loo=loo, silo=silo, skip=skip, board=salesboard, flag=flag, digger=digger, telehandler=telehandler, dumper=dumper).items()}}
