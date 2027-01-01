"""What a conservatory stands on: a dwarf wall in the house's own brick, a stone cill, the slab, its tiles and a step out. The frame, the glass and the chairs are Tools/Vehicles/workshop/garden.py (cons_*), and the two are put
together by Town/Renewed.cs. Ids: consbase_<plan>_<brick>: a and c are the Edwardian and the Victorian with doors in front, b has them on one side of the front, d on the other. python3 rebuild.py consbase"""
from kit import *
import math
BRICKS = {0: (RED, (1, 1, 1)), 1: (DARK, (1, 1, 1)), 2: (SOOT, (1, 1, 1)), 3: (BUFF, (1, 1, 1)), 8: (RENDER, (.80, .78, .73)), 14: (LOCAL, (1, 1, 1))}
X, B, F = 1.75, -1.55, 1.55
COATS = {'w': (.90, .90, .87), 'o': (.44, .28, .15), 'g': (.24, .29, .26)}; USED = ('a_w', 'a_o', 'd_w', 'd_o', 'b_w', 'b_g', 'd_g', 'c_w', 'c_g')
HALF = {'s': 1.30, 'm': 1.50, 'l': 1.75, 'x': 2.15}; BAYS = {'a': {'s': (3, (1,)), 'm': (4, (1, 2)), 'l': (4, (1, 2)), 'x': (5, (2, 3))}, 'b': {'s': (4, (0, 1)), 'm': (4, (0, 1)), 'l': (5, (0, 1)), 'x': (6, (0, 1))}, 'd': {'s': (4, (2, 3)), 'm': (4, (2, 3)), 'l': (5, (3, 4)), 'x': (6, (4, 5))}}   # garden.py has the same
def shape(p, w): X = HALF[w]; x1 = .86 if X < 2 else 1.0; return ([(-X, B), (-X, F - .78), (-x1, F), (x1, F), (X, F - .78), (X, B)], {2: (2, (0, 1))}) if p == 'c' else ([(-X, B), (-X, F), (X, F), (X, B)], {1: BAYS[p][w]})
def base(id):
    _, p, b, c_, w_ = id.split('_'); pts, doors = shape(p, w_); X = HALF[w_]; x1 = .86 if X < 2 else 1.0; mat, tint = BRICKS[int(b)]; k = Kit(); S_ = .655; T = .05; h = .24
    for i, (p0, p1) in enumerate(zip(pts, pts[1:])):
        a, c = np.array(p0, float), np.array(p1, float); L = float(np.linalg.norm(c - a)); d = (c - a) / L; n = np.array((-d[1], d[0])); al, nn = V(d[0], 0, d[1]), V(n[0], 0, n[1]); P = lambda u, y, e=0.: V(a[0] + d[0] * u + n[0] * e, y, a[1] + d[1] * u + n[1] * e); spans = [(0, L)]; w = None
        if i in doors: m, bays = doors[i]; w = (L / m * bays[0], L / m * (bays[-1] + 1)); spans = [s for s in ((0, w[0]), (w[1], L)) if s[1] - s[0] > .05]
        for u0, u1 in spans:
            k.ink(mat, tint); k.wall(P(u0, 0, T), al, nn, u1 - u0, -.5, S_, (), 0); k.ink(RENDER, (.78, .76, .70), 1); k.poly([P(u1, .15, T - h), P(u0, .15, T - h), P(u0, S_ + .03, T - h), P(u1, S_ + .03, T - h)], -nn); k.ink(mat, tint, 1)
            for u, s in ((u0, -1), (u1, 1)): k.poly([P(u, -.1, T), P(u, -.1, T - h), P(u, S_, T - h), P(u, S_, T)][::s], al * s)
            k.ink(CONC, (.80, .78, .73), 1); k.poly([P(u0 - .02, S_ + .018, T + .055), P(u1 + .02, S_ + .018, T + .055), P(u1 + .02, S_ + .030, T - h), P(u0 - .02, S_ + .030, T - h)], (0, 1, 0)); k.poly([P(u0 - .02, S_ - .045, T + .055), P(u1 + .02, S_ - .045, T + .055), P(u1 + .02, S_ + .018, T + .055), P(u0 - .02, S_ + .018, T + .055)], nn); k.poly([P(u0 - .02, S_ - .045, T - .002), P(u1 + .02, S_ - .045, T - .002), P(u1 + .02, S_ - .045, T + .055), P(u0 - .02, S_ - .045, T + .055)], (0, -1, 0))
            for u, s in ((u0 - .02, -1), (u1 + .02, 1)): k.poly([P(u, S_ - .045, T + .055), P(u, S_ - .045, T - h), P(u, S_ + .03, T - h), P(u, S_ + .018, T + .055)][::s], al * s)
            k.ink(WOOD, (.86, .84, .79), 0); k.poly([P(u0, .15, T - h - .012), P(u1, .15, T - h - .012), P(u1, .25, T - h - .012), P(u0, .25, T - h - .012)][::-1], -nn)   # skirting
        if w:   # the threshold, a step, and the slab's edge under it
            k.ink(mat, tint); k.wall(P(w[0], 0, T), al, nn, w[1] - w[0], -.5, .10, (), 0); k.ink(CONC, (.78, .76, .71), 1); q = P(0, 0); lo, hi = P(w[0] - .02, .09, T - h), P(w[1] + .02, .155, T + .03); k.box(np.minimum(lo, hi), np.maximum(lo, hi), .008); lo, hi = P(w[0] - .12, -.5, T + .03), P(w[1] + .12, .0, T + .42); k.box(np.minimum(lo, hi), np.maximum(lo, hi), .018)
        if w:
            m, bays = doors[i]; W_ = L / m; x = lambda u: a[0] + d[0] * u; z = a[1]; y0, y1 = .157, 2.058; co = COATS[c_]
            for bay in bays:
                left = bay == bays[0] and len(bays) > 1; pair = len(bays) > 1; u0, u1 = x(W_ * bay) + (.002 if pair and not left else .034), x(W_ * (bay + 1)) - (.002 if pair and left else .034); lw = u1 - u0; s = .075; k.hang('w', (u0 if left else u1, y0, z - .030), (1 if left else -1, 0, 0), (0, 0, 1), lw, y1 - y0); k.ink(PAINT, co, 2); Kb = lambda q0, v0, q1, v1, e=.03, r=.005: k.box((q0, v0, z - e), (q1, v1, z + e), r)
                Kb(u0 + .002, y0 + .004, u0 + s, y1 - .004); Kb(u1 - s, y0 + .004, u1 - .002, y1 - .004); Kb(u0 + s, y0 + .004, u1 - s, y0 + .16); Kb(u0 + s, y1 - s, u1 - s, y1 - .004); Kb(u0 + s, y0 + .86, u1 - s, y0 + .93, .026); k.level = 1; pair and left and Kb(u1 - .022, y0 + .006, u1 + .020, y1 - .006, .040, .006); k.box((u0 + .004, y0 + .010, z + .028), (u1 - .004, y0 + .060, z + .052), .008); Kb(u0 + s, y0 + .16, u1 - s, y0 + .86, .012, 0); Kb(u0 + s + .07, y0 + .24, u1 - s - .07, y0 + .78, .020, .010)
                hh = u1 - s / 2 if left else u0 + s / 2; sg = -1 if left else 1; k.ink(METAL, (.86, .74, .44), 0); [k.box((hh - .016, y0 + .92, min(z + e0, z + e1)), (hh + .016, y0 + 1.16, max(z + e0, z + e1)), .003) for e0, e1 in ((.030, .038), (-.038, -.030))]; [k.tube([(hh, y0 + 1.06, z + q * .036), (hh, y0 + 1.06, z + q * .078), (hh + sg * .11, y0 + 1.055, z + q * .080)], .0085, 6) for q in (1, -1)]; k.ink(PAINT, co, 0); hx = u0 if left else u1; [k.box((hx - .012, y, z + .022), (hx + .012, y + .09, z + .044), .003) for y in (y0 + .2, y0 + .95, y1 - .3)]; k.leaf = -1
    # the floor: quarry tiles on the slab, laid square
    poly = [V(x, .15, z) for x, z in pts]; k.ink(CLAY, (.95, .84, .74), 1); k.poly(poly, (0, 1, 0)); k.ink(CONC, (.35, .33, .30), 0); g = .30
    for i in range(1, int(2 * X / g)): x = -X + g * i; zf = F - max(0, (abs(x) - x1) / (X - x1) * .78) if p == 'c' else F; k.poly([V(x - .003, .1512, B), V(x + .003, .1512, B), V(x + .003, .1512, zf - .2), V(x - .003, .1512, zf - .2)][::-1], (0, 1, 0))
    for i in range(1, int((F - B) / g)): z = B + g * i; xf = X - max(0, (z - (F - .78)) / .78 * (X - x1)) if p == 'c' else X; k.poly([V(-xf + .2, .1512, z - .003), V(xf - .2, .1512, z - .003), V(xf - .2, .1512, z + .003), V(-xf + .2, .1512, z + .003)][::-1], (0, 1, 0))
    k.rooms.append((-X + .03, X - .03, B, F - .02, .15, 2.12)); return k, (2 * X + .4, 3.1, 3.3), ()
MAKES = {f'consbase_{u[0]}_{b}_{u[2]}_{w}': base for u in USED for b in BRICKS for w in HALF if not (u[0] == 'c' and w == 's')}
