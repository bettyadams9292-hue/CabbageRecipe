"""Bigger buildings, made a floor at a time: tower blocks, slabs, walk-up flats, offices. Each side is a list of columns, (what, how wide); every floor repeats them.
What they're taken from is in Docs/BUILDING_REGISTER.md (Shieldfield, Cruddas Park and the riverside towers at Newcastle; Gilley Law at Sunderland)."""
import math, numpy as np
from kit import *
from rebuild import pipe, WHITE, LEAD, BLACK, IRON, stack
FRAME = (.80, .79, .76)
class Side:
    """One face of a box of a building, measured along it from its left foot as you look at it from outside... the way Kit.wall goes."""
    def __init__(s, name, X, F, B): s.name = name; s.at, s.al, s.n, s.w = {'f': (V(-X, 0, F), V(1, 0, 0), V(0, 0, 1), 2 * X), 'b': (V(X, 0, B), V(-1, 0, 0), V(0, 0, -1), 2 * X), 'r': (V(X, 0, B), V(0, 0, 1), V(1, 0, 0), F - B), 'l': (V(-X, 0, B), V(0, 0, 1), V(-1, 0, 0), F - B)}[name]; s.X, s.F, s.B = X, F, B
    def p(s, u, y, d): return s.at + s.al * u + V(0, y, 0) + s.n * d
    def box(s, k, u0, y0, d0, u1, y1, d1, c=0, faces=None):
        a, b = s.p(u0, y0, d0), s.p(u1, y1, d1)
        if faces == 'out': faces = {'f': 'Z', 'b': 'z', 'r': 'X', 'l': 'x'}[s.name]
        if faces == 'edge': faces = {'f': 'ZyY', 'b': 'zyY', 'r': 'XyY', 'l': 'xyY'}[s.name]
        k.box(a, b, c, faces or 'xXyYzZ')
    def pane(s, extra, u0, y0, u1, y1, d, up=2, low=0, n=None, room=None):
        a, b = s.p(u0, 0, -d), s.p(u1, 0, -d)
        if s.name in 'fb': x0, x1 = sorted((a[0], b[0])); z = abs(a[2]); r = (-x1, y0, -x0, y1, z, z) if s.name == 'f' else (x0, y0, x1, y1, z, z)
        else: z0, z1 = sorted((a[2], b[2])); r = (z0, y0, z1, y1, abs(a[0]), abs(a[0])) if s.name == 'r' else (-z1, y0, -z0, y1, abs(a[0]), abs(a[0]))
        extra.append((s.name, *r, up, low, n))
def spread(cols, w):
    fixed = sum(c[1] for c in cols if c[1] > 0); free = [c for c in cols if c[1] <= 0]; each = (w - fixed) / max(1, len(free)); u = 0; out = []
    for t, c, *o in cols: cw = c if c > 0 else each; out.append((t, u, u + cw, o[0] if o else {})); u += cw
    return out
def block(P):
    k = Kit(); extra = []; X, F, B = P['X'], P['F'], P['B']; N, H, G = P['floors'], P['storey'], P['ground']; top = G + (N - 1) * H; wall = P['wall']; wt = P.get('wtint', (1, 1, 1)); panel, pt = P.get('panel', (RENDER, (.9, .9, .88))); band = P.get('band'); D = .13; bal, bt = P.get('balcony', (PAINT, (.30, .36, .40))); alt = P.get('alt', (wall, wt))
    for name, cols in (('f', P['front']), ('b', P['back']), ('r', P['side']), ('l', P.get('side2', P['side']))):
        S = Side(name, X, F, B); cols = spread(cols, S.w)
        for t, u0, u1, o in cols:
            m, mt = (alt if t in ('win', 'small', 'pair') and P.get('altwin') else (wall, wt)); w = u1 - u0; c = (u0 + u1) / 2; holes = []
            if t == 'win': holes = [(max(u0 + .12, c - .92), .88, min(u1 - .12, c + .92), 2.16, 2)]
            if t == 'pair': holes = [(u0 + .2, .88, c - .15, 2.16, 1), (c + .15, .88, u1 - .2, 2.16, 1)]
            if t == 'small': holes = [(c - .36, 1.12, c + .36, 2.16, 1)]
            if t == 'balc': holes = [(u0 + .22, .10, u0 + 1.08, 2.16, 1), (u0 + 1.16, .88, u1 - .22, 2.16, 2)]
            if t == 'stair': holes = [(c - .55, .95, c + .55, 2.25, 1)]
            every = [(h[0], G + i * H + h[1], h[2], G + i * H + h[3], h[4]) for i in range(N - 1) for h in holes]; low = []
            g = o.get('ground', 'win' if t in ('win', 'pair', 'balc') else 'none')
            if g == 'win': low = [(c - .8, 1.0, c + .8, 2.3, 2)]
            if g == 'door': low = [(u0 + .1, .06, u1 - .1, 2.75, 3)]
            if g == 'bins': low = [(u0 + .2, .06, u1 - .2, 2.45, 0)]
            k.ink(P.get('gwall', wall), P.get('gtint', wt)); k.wall(S.p(u0, 0, 0), S.al, S.n, w, -.6, G, [(a - u0, b, c_ - u0, d) for a, b, c_, d, _ in low], D); k.ink(m, mt); k.wall(S.p(u0, 0, 0), S.al, S.n, w, G, top, [(a - u0, b, c_ - u0, d) for a, b, c_, d, _ in every], D)
            for a, b, c_, d, n in low + every:
                if n == 0: # louvred doors on the bin store
                    k.ink(PAINT, (.26, .30, .33), 2); S.box(k, a, b, -D, c_, d, -D + .05, 0, 'out'); k.level = 0
                    for i in range(int((d - b) / .12)): S.box(k, a + .06, b + .08 + i * .12, -D + .05, (a + c_) / 2 - .03, b + .11 + i * .12, -D + .075); S.box(k, (a + c_) / 2 + .03, b + .08 + i * .12, -D + .05, c_ - .06, b + .11 + i * .12, -D + .075)
                    continue
                if n == 3: # the lobby
                    S.box(k.ink(PAINT, (.20, .21, .22), 1), a, d - .55, -D, c_, d - .47, -D + .07); q = (c_ - a) / 4
                    for i in range(5): S.box(k, a + q * i - .03, b, -D, a + q * i + .03, d, -D + .07)
                    for i in range(4): S.pane(extra, a + q * i + .03, b, a + q * (i + 1) - .03, d - .55, D - .02, 1, 0, 1)
                    S.pane(extra, a + .03, d - .47, c_ - .03, d - .03, D - .02, 1, 0, 4); k.ink(METAL, (.95, .96, .98), 0); [k.tube([S.p(x, .95, -D + .05), S.p(x, .95, -D + .12), S.p(x, 1.5, -D + .12), S.p(x, 1.5, -D + .05)], .016, 6) for x in (a + 2 * q - .1, a + 2 * q + .1)]
                    e = 1.7; k.ink(RENDER, (.78, .77, .74), 1); S.box(k, a - .5, 2.85, -.05, c_ + .5, 3.08, e, .02); k.ink(PAINT, LEAD, 1); S.box(k, a - .46, 3.08, 0, c_ + .46, 3.10, e - .04); k.ink(METAL, (.55, .56, .58), 1); [k.lathe(S.p(x, 0, e - .2), [(.06, 0), (.06, 2.85)], 8) for x in (a - .3, c_ + .3)]; k.ink(RENDER, (.70, .69, .66), 1); S.box(k, a - .7, -.5, 0, c_ + .7, .05, e + .5, .01)
                    continue
                S.pane(extra, a, b, c_, d, D - .025, 2 if d - b < 1.7 else 1, .68 if t != 'stair' and d - b < 1.7 else 0, n)
                if d - b < 1.7: k.ink(PAINT, FRAME, 1); S.box(k, a - .03, b - .05, -D, c_ + .03, b + .01, .035, .006)
            for i in range(N - 1): # the panel under a window, and the balconies
                y = G + i * H
                if t in ('win', 'pair') and P.get('panels', True): a, c_ = (every[0][0], every[0][2]) if t == 'win' else (u0 + .2, u1 - .2); k.ink(panel, pt, 2); S.box(k, a, y + (band or 0) + .02, -.02, c_, y + .82, .014, 0, 'out')
                if t == 'balc':
                    e = 1.25; k.ink(RENDER, (.76, .75, .72), 2); S.box(k, u0 + .06, y - .10, 0, u1 - .06, y + .06, e, 0); k.ink(bal, bt, 2); S.box(k, u0 + .08, y + .12, e - .06, u1 - .08, y + .98, e - .015, 0); [S.box(k, min(x, x2), y + .12, 0, max(x, x2), y + .98, e - .06, 0) for x, x2 in ((u0 + .08, u0 + .12), (u1 - .08, u1 - .12))]; k.ink(METAL, (.45, .46, .48), 1); S.box(k, u0 + .05, y + 1.05, e - .07, u1 - .05, y + 1.10, e - .01, .006); k.level = 0; [S.box(k, x - .02, y + .06, e - .055, x + .02, y + 1.06, e - .025) for x in (u0 + .12, (u0 + u1) / 2, u1 - .12)]
        if band:
            k.ink(RENDER, P.get('btint', (.88, .87, .83)), 2)
            for i in range(N): y = G + i * H; S.box(k, 0, y - .10, -.02, S.w, y + band - .10, .035, 0, 'edge')
        if P.get('piers'): # concrete frame showing between the columns
            k.ink(RENDER, P.get('btint', (.88, .87, .83)), 2); us = sorted({0.12, S.w - .12, *[c[1] for c in cols if c[1] > .1]})
            for u in us: S.box(k, u - .12, 0, -.02, u + .12, top, .05, 0)
        k.ink(P.get('cap', RENDER), P.get('btint', (.88, .87, .83)), 2); S.box(k, 0, top, -.25, S.w, top + 1.05, .04, 0); k.ink(METAL, (.60, .61, .62), 1); S.box(k, -.03, top + 1.05, -.30, S.w + .03, top + 1.10, .08, .008)
    # The roof: a flat of felt, the lift house, a tank, and what's been bolted to it since.
    k.ink(PAINT, (.23, .235, .24)); k.poly([(-X, top + .1, B), (X, top + .1, B), (X, top + .1, F), (-X, top + .1, F)], (0, 1, 0)); y = top + .1; lw, ld = P.get('lift', (5.2, 4.2)) or (2.2, 1.6); k.ink(P.get('liftwall', wall), P.get('gtint', wt)); k.box((-lw / 2, y, -ld / 2), (lw / 2, y + 3.0, ld / 2), 0, 'xXzZ'); k.ink(RENDER, (.80, .79, .76), 2); k.box((-lw / 2 - .15, y + 3.0, -ld / 2 - .15), (lw / 2 + .15, y + 3.22, ld / 2 + .15)); k.ink(PAINT, (.26, .30, .33), 1); k.box((-.5, y, ld / 2), (.5, y + 2.05, ld / 2 + .05)); k.ink(METAL, (.55, .56, .58), 1); k.box((lw / 2 + .8, y + .3, -1.4), (lw / 2 + 3.0, y + 1.7, .6), .03)
    if P.get('masts', True):
        for i in range(6): x = (-1, 1)[i % 2] * (lw / 2 - .1); z = (-.6, 0, .6)[i % 3] * ld; k.ink(METAL, (.62, .63, .65), 1); k.lathe((x, y + 3.2, z * .7), [(.035, 0), (.035, 2.4)], 6); k.ink(PAINT, (.84, .84, .82), 1); k.box((x - .13, y + 4.0, z * .7 - .08), (x + .13, y + 5.7, z * .7 + .08), .02)
    k.ink(METAL, (.45, .46, .48), 1)
    for a, b in (((-X + .5, F - .6), (X - .5, F - .6)), ((-X + .5, B + .6), (X - .5, B + .6))): k.box((a[0], y + 1.75, a[1] - .02), (b[0], y + 1.79, a[1] + .02))
    for u in P.get('pipes', []): pipe(k, u, B - .06, 0, top + .5, .055, -1)
    return k, (2 * X + .1, top + 1.1, F - B + .1), extra
BRICKBAND = dict(band=.34, wall=DARK, wtint=(.80, .74, .72), btint=(.86, .85, .80))
BLOCKS = {
 # Fifteen storeys of brown brick and white concrete, a balcony to each flat.
 'tower.brick': dict(BRICKBAND, X=10.6, F=8.4, B=-8.4, floors=15, storey=2.68, ground=3.30, balcony=(PAINT, (.70, .70, .67)), panel=(PAINT, (.76, .76, .73)),
   front=[('win', 2.9), ('balc', 3.3), ('small', 1.7), ('solid', 0, dict(ground='door')), ('small', 1.7), ('balc', 3.3), ('win', 2.9)], back=[('win', 2.9), ('balc', 3.3), ('small', 1.7), ('stair', 0, dict(ground='bins')), ('small', 1.7), ('balc', 3.3), ('win', 2.9)], side=[('solid', 1.9), ('win', 2.8), ('solid', 0), ('small', 1.6), ('win', 2.8), ('solid', 1.9)], pipes=[2.2, -2.2]),
 # The same age, wrapped in white render and coloured panels thirty years on.
 'tower.clad': dict(X=11.4, F=8.0, B=-8.0, floors=17, storey=2.66, ground=3.30, wall=PAINT, wtint=(.80, .80, .76), gwall=DARK, gtint=(.62, .60, .60), panel=(PAINT, (.80, .62, .26)), btint=(.80, .80, .78), liftwall=RENDER, lift=(6.4, 4.6),
   front=[('solid', 1.0), ('win', 2.6), ('win', 2.6), ('small', 1.5), ('win', 2.6), ('stair', 0, dict(ground='door')), ('win', 2.6), ('small', 1.5), ('win', 2.6), ('win', 2.6), ('solid', 1.0)], back=[('solid', 1.0), ('win', 2.6), ('win', 2.6), ('small', 1.5), ('win', 2.6), ('solid', 0, dict(ground='bins')), ('win', 2.6), ('small', 1.5), ('win', 2.6), ('win', 2.6), ('solid', 1.0)], side=[('solid', 0), ('win', 2.6), ('solid', 1.4), ('win', 2.6), ('solid', 0)]),
 # Eleven storeys in an exposed concrete frame, brick between, balconies at the corners.
 'tower.frame': dict(X=12.2, F=6.6, B=-6.6, floors=11, storey=2.70, ground=3.30, wall=BUFF, wtint=(.88, .84, .80), band=.30, piers=True, btint=(.74, .73, .69), balcony=(PAINT, (.36, .44, .50)), panel=(PAINT, (.62, .66, .66)), lift=(4.6, 3.8),
   front=[('balc', 3.6), ('win', 2.9), ('pair', 2.9), ('small', 0, dict(ground='door')), ('pair', 2.9), ('win', 2.9), ('balc', 3.6)], back=[('balc', 3.6), ('win', 2.9), ('pair', 2.9), ('stair', 0, dict(ground='bins')), ('pair', 2.9), ('win', 2.9), ('balc', 3.6)], side=[('solid', 0), ('win', 2.9), ('small', 1.8), ('win', 2.9), ('solid', 0)]),
 # Four storeys and a stair: the walk-up flats of the sixties.
 'flats.walkup': dict(X=13.4, F=4.4, B=-4.4, floors=4, storey=2.66, ground=2.72, wall=DARK, wtint=(.94, .88, .84), band=.22, btint=(.80, .79, .75), balcony=(PAINT, (.46, .50, .46)), panel=(PAINT, (.70, .70, .66)), masts=False,
   front=[('win', 2.8), ('balc', 3.2), ('stair', 0, dict(ground='door')), ('balc', 3.2), ('win', 2.8), ('win', 2.8), ('balc', 3.2), ('stair', 0, dict(ground='door')), ('balc', 3.2), ('win', 2.8)], back=[('win', 2.8), ('small', 1.5), ('win', 0), ('small', 1.5), ('win', 2.8), ('solid', 1.0), ('win', 2.8), ('small', 1.5), ('win', 0), ('small', 1.5), ('win', 2.8)], side=[('solid', 0), ('small', 1.6), ('solid', 0)], pipes=[0, 13.1, -13.1], lift=None),
}
