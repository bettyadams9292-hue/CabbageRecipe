"""Seats and steering wheels: closed, padded, sewn. Shared by every vehicle; sizes are given by the car."""
import numpy as np
from turned import *
from press import smoothline
G = lambda x, c, w: np.exp(-((x - c) / w) ** 2)
def st(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def pad(L, w, front, back, nv=30, nu=26, mid=.60, face='SEAT', side='SEATTRIM', rear='SEATTRIM', flutes=(), round_=.055):
    """a closed cushion L long: w(v) half width, front(u, v) and back(u, v) thickness either side of its middle plane. u runs across, v along"""
    us = np.r_[np.linspace(-1, 1, nu), np.linspace(1, -1, nu)]; vs = np.r_[0, .012, .035, np.linspace(.07, .93, nv), .965, .988, 1]; rows = []; mats = []
    for v in vs:
        e = np.sqrt(np.clip(1 - (1 - np.clip(min(v, 1 - v) * L / round_, 0, 1)) ** 2, .0004, 1)); row = []
        for i, u in enumerate(us):
            f = i < nu; ed = np.sqrt(np.clip(1 - max(abs(u) - .86, 0) ** 2 / .14 ** 2, 0, 1)); seam = .0075 * G(abs(u), mid, .035) * st(.06, .12, v) * st(.97, .90, v) + sum(.0060 * G(v, c, .011) * (abs(u) < mid) for c in flutes)
            z = (front(u, v) - seam) * ed * (.25 + .75 * e) if f else -back(u, v) * ed * (.25 + .75 * e); row.append((u * w(v) * (.90 + .10 * e), v * L, z))
        rows.append(row)
    P = np.array(rows); h, n = P.shape[:2]; f = grid_faces(h, n, True); ms = []
    for k in range(len(f)): j = k % n; u = (us[j] + us[(j + 1) % n]) / 2; ms.append((face if abs(u) < mid and vs[k // n] > .05 else side) if j < nu - 1 else side if j in (nu - 1, n - 1) else rear)
    r = M(P.reshape(-1, 3), f, ms); r.f += [tuple(range(n))[::-1], tuple((h - 1) * n + i for i in range(n))]; r.m += [side, side]; return tidy(r).out()
def piping(w, L, front, mid=.60, r=.0019, m='STITCH'):
    o = M()
    for s in (-1, 1): o = o + tubeq([(s * mid * w(v) * .995, v * L, front(s * mid, v) - .0042) for v in np.linspace(.09, .92, 26)], r, 6, m)
    return o
def seat(x, z, y, name, lean=21, w=.255, rear=False, inner=1, sporty=0):
    """hinged on its runners; inner: which side the belt buckle is"""
    bl = .070 if not rear else .030; bl += .018 * sporty
    # cushion
    cf = lambda u, v: .062 + bl * .62 * st(.55, .86, abs(u)) * st(.0, .25, v) * (1 - .35 * v) - .012 * np.sin(v * np.pi) + .020 * st(.75, 1, v); cw = lambda v: w * (.97 + .03 * np.sin(v * np.pi)); cb = lambda u, v: .055
    Rc = np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0]]); c = pad(.52, cw, cf, cb, flutes=(.26, .42, .58, .74), rear='CABIN') + piping(cw, .52, cf); c = c.at(R=Rc).flip(); c = c.at((0, y - .055, -.255), rot(0, -4))
    # back
    H = .60 if not rear else .56; bf = lambda u, v: .050 + bl * st(.55, .84, abs(u)) * st(.02, .20, v) * (1 - .72 * st(.55, .95, v)) + .018 * G(v, .28, .20) * (abs(u) < 2) - .010 * G(v, .62, .18); bw = (lambda v: w * (.985 - .05 * st(.80, 1.0, v))) if rear else (lambda v: w * (.90 + .09 * G(v, .38, .34) - .30 * st(.66, 1.0, v))); bb = lambda u, v: .040 + .012 * (1 - u * u)
    b = pad(H, bw, bf, bb, flutes=(.22, .34, .46, .58, .70), rear='CARPET' if rear else 'CABIN') + piping(bw, H, bf)
    if not rear: b = b + sweep([(u * .165, .30 + .012 * u * u, -bb(u, .5) - .0045) for u in np.linspace(-1, 1, 12)], sq(.0045, .0030, .6, 8), 'LEATHER', up=(0, 1, 0)) + facing_(sheet(np.array([[(u * .165, .30 - t * .22, -bb(u, .3) - .0040 - .010 * np.sin(t * np.pi) * (1 - u * u)) for u in np.linspace(-1, 1, 9)] for t in np.linspace(0, 1, 7)]), 'LEATHER'))
    # headrest, on two posts
    hw = lambda v: .128 * (1 - .10 * v); hf = lambda u, v: .050 - .010 * u * u + .008 * G(v, .55, .3); hb = lambda u, v: .034 - .006 * u * u; hr = pad(.175 if not rear else .145, hw, hf, hb, nv=12, nu=16, mid=.80, face='SEAT', round_=.050).at((0, H + .045, .010))
    for s in (-.050, .050): hr = hr + tubeq([(s, H - .04, .004), (s, H + .10, .006)], .0062, 10, 'CHROME') + lathe([(0, .013), (.006, .012), (.007, .0065)], 16, 1, 'PLASTIC').at((s, H - .008, .004))
    b = (b + hr).at((0, y - .030, -.215), rot(0, -lean)); o = c + b
    if not rear:
        for s in (-1, 1): o = o + block(.016, .020, .235, .006, 'METAL').at((s * w * .74, y - .215, .01)) + block(.022, .046, .205, .016, 'CABIN').at((s * (w + .012), y - .105, -.01))
        o = o + block(.010, .010, .036, .004, 'GLOSS').at((-inner * (w + .036), y - .092, .07)) + block(.009, .030, .013, .004, 'GLOSS').at((-inner * (w + .036), y - .085, -.10), rot(0, -15)) + block(.010, .060, .013, .005, 'PLASTIC').at((inner * (w + .016), y - .020, -.215), rot(0, 12)) + block(.0105, .010, .010, .003, 'BUCKLE').at((inner * (w + .016), y + .042, -.202), rot(0, 12))
    return o.at((x, 0, z)).part(name, pivot=(x, .28, z), sub=1)
def facing_(s): c = s.f[0]; n = np.cross(s.v[c[2]] - s.v[c[0]], s.v[c[3]] - s.v[c[1]]); return s if n[2] < 0 else s.flip()
def wheel(style='standard', r=.183):
    """a steering wheel: leather rim, moulded boss, spokes that grow out of it, switches, paddles. Its face looks to -z; origin at its middle"""
    t = np.linspace(0, 2 * np.pi, 72, endpoint=False); flat = style != 'classic'; path = np.array([(r * np.cos(a), max(r * np.sin(a), -.153 - .004 * np.cos(a * 2)) if flat else r * np.sin(a), 0) for a in t]); swell = 1 + .14 * (G(np.degrees(t), 28, 9) + G(np.degrees(t), 152, 9)) + .04 * np.sin(t); rim = sweep(path, round_(1, 16, 1.10), 'LEATHER', up=(0, 0, 1), closed=True, scale=.0158 * swell)
    if style == 'sport': rim.m = ['STITCHED' if abs(np.degrees(t[(i // 16) % 72]) - 90) < 5 else m for i, m in enumerate(rim.m)]
    # boss: one soft shape, airbag seam round it
    ring = lambda k, z, a=.071, b=.055, e=.62: [(p * k, q * k * (1 + .10 * (q < 0)) - .006, z) for p, q in sq(a, b, e, 32)]; o = rim + loft([ring(.62, .040), ring(.92, .030), ring(1.02, .012), ring(1.02, -.004), ring(.985, -.0135), ring(.955, -.0145), ring(.945, -.0125), ring(.930, -.0150), ring(.80, -.0215), ring(.52, -.0262), ring(.20, -.0275)], 'CABIN')
    def spoke(p, wd, m, dz=(0, 0)): p = np.array(p, float); return loft([[tuple(q + d * a * w_ + np.array([0, 0, b * h + z0])) for a, b in sq(1, 1, .55, 16)] for q, d, w_, h, z0 in zip(p, perp(p), wd, np.linspace(.0125, .0075, len(p)), np.linspace(.001, 0, len(p)))], m)
    for s in (-1, 1):
        o = o + spoke([(s * .052, .002, 0), (s * .080, .006, 0), (s * .115, .012, 0), (s * .150, .017, 0), (s * .180, .020, 0)], (.034, .029, .0235, .0195, .0190), 'CABIN') + loft([[(s * x, y0 + b * h, zz - a) for a, b in ((.0, -1), (.0022, -.92), (.0028, 0), (.0022, .92), (.0, 1), (-.004, 1), (-.004, -1))] for x, y0, h, zz in ((.080, .006, .020, -.0112), (.090, .008, .0215, -.0112), (.130, .0145, .0165, -.0098), (.142, .0160, .0135, -.0092))], 'GLOSS')
        for dx, dy, hw, hh in ((.092, .0075, .0062, .0052), (.092, -.0055 + .012 - .012, .0062, .0052), (.110, .018, .0072, .0050), (.110, .0045, .0072, .0050), (.127, .0140, .0055, .0095)): o = o + block(hw, hh, .0022, .0016, 'CABIN').at((s * dx, dy + .004, -.0140))
        o = o + spoke([(s * .020, -.050, 0), (s * .024, -.085, 0), (s * .030, -.120, 0), (s * .034, -.156, 0)], (.0135, .0105, .0098, .0115), 'TRIM')
        if style == 'sport': o = o + block(.022, .030, .0022, .004, 'GLOSS').at((s * .118, .030, .026), rot(2, s * -12))       # paddles: only with the automatic
    return o + lathe([(-.0278, 0), (-.0300, .0), (-.0300, .0150), (-.0290, .0168), (-.0272, .0168)][1:], 28, 2, 'CHROME').at((0, -.004, .0005)) + sweep([(-.0085, -.0120, -.0303), (-.0085, .0040, -.0303), (0, -.0045, -.0303), (.0085, .0040, -.0303), (.0085, -.0120, -.0303)], sq(.0011, .0010, .6, 6), 'GLOSS', up=(0, 0, 1))
def wheel_marks():
    o = M()
    for s, names in ((-1, ('cruise', 'set', 'plus', 'minus', 'res')), (1, ('phone', 'voice', 'plus', 'minus', 'next'))):
        for (dx, dy, k), n in zip(((.092, .0075, .0092), (.092, -.0055, .0092), (.110, .018, .0092), (.110, .0045, .0092), (.127, .0140, .0098)), names): o = o + mark(n, (s * dx, dy + .004, -.01650), (1, 0, 0), (0, 1, 0), k)
    return o
def perp(p): d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; return np.column_stack([-d[:, 1], d[:, 0], 0 * d[:, 0]])
