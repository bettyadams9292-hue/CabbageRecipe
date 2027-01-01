"""Garden sheds: hollow, boarded inside and out, with a door that opens, a window you can see through, and somewhere to put things. They take the places (and the ids) of the
library's two solid ones. python3 rebuild.py ylw717hs bwgnb53a"""
from kit import *
SHEDS = {'ylw717hs': dict(size=(1.654, 2.2, 1.805), door=(.02, .70), stain=(.44, .33, .24), win='r'),          # six by five, creosoted
         'bwgnb53a': dict(size=(2.512, 2.2, 2.223), door=(-.35, .76), stain=(.50, .43, .33), win='f')}          # eight by seven, gone silver
def shed(id):
    o = SHEDS[id]; W, H, L = o['size']; X, Z = W / 2 - .07, L / 2 - .10; EV, RG, FL = 1.78, H - .045, .085; k = Kit(); T = o['stain']; dark = tuple(c * .72 for c in T); pale = (.66, .56, .43); m, dw = o['door']; d0, d1, dt = m - dw / 2, m + dw / 2, FL + 1.68
    win = {'r': ('r', .12, 1.030, .66, 1.530), 'f': ('f', .30, 1.030, .90, 1.530)}[o['win']]   # its top and bottom on the joint between two boards
    def side(at, along, n, width, holes, gable):
        """One wall: weatherboard outside, the back of it and its framing inside. holes: (u0, v0, u1, v1)."""
        at, along, n = V(*at), V(*along), V(*n); P = lambda u, y, d=0: at + along * u + V(0, y, 0) + n * d; top = lambda u: EV + ((RG - EV) * (1 - abs(u - width / 2) / (width / 2)) if gable else 0); pitch = .125; rows = int(np.ceil((RG if gable else EV) / pitch)); y0 = .03
        for i in range(rows):
            a = y0 + i * pitch; b = a + pitch; peak = RG if gable else EV
            if a >= peak: break
            b = min(b, peak); lo2 = max(0, (b - EV) / (RG - EV) * width / 2); lo, hi = (0, width) if a < EV else ((a - EV) / (RG - EV) * width / 2, width - (a - EV) / (RG - EV) * width / 2); cut = sorted((u0, u1) for u0, v0, u1, v1 in holes if v0 < b - .01 and v1 > a + .01); u = lo; tone = tuple(c * (.93 + .14 * ((i * 7 + int(width * 10)) % 5) / 4) for c in T)
            for c, d in cut + [(hi, hi)]:
                if c - u > .02:
                    c2, u2 = (min(c, width - lo2), max(u, lo2)) if b > EV + .001 else (c, u)
                    k.ink(WOOD, tone, 2); k.poly([P(u, a, .020), P(c, a, .020), P(c2, b, .004), P(u2, b, .004)], n, along); k.ink(WOOD, dark, 1); k.poly([P(u, a, .020), P(c, a, .020), P(c, a, .002), P(u, a, .002)], (0, -1, 0), along)
                    k.ink(WOOD, tuple(q * (.9 + .1 * (i % 3) / 2) for q in pale), 0); k.poly([P(u, a + .002, -.006), P(c, a + .002, -.006), P(c2, b, -.006), P(u2, b, -.006)], -n, along)
                u = max(u, d)
        k.ink(WOOD, tuple(c * .93 for c in pale), 0)   # studs, a rail half way up, and a plate along the top
        for u in [.022] + [width * i / max(2, round(width / .6)) for i in range(1, max(2, round(width / .6)))] + [width - .022]:
            if not any(h[0] - .03 < u < h[2] + .03 for h in holes): a, b = P(u - .019, FL, -.006), P(u + .019, top(u) - .01, -.050); k.box(a, b, .002)
        for y in (EV - .05,): 
            if not gable: k.box(P(0, y, -.006), P(width, y + .045, -.050), .002)
        for u0, v0, u1, v1 in holes:
            k.ink(WOOD, dark, 1); f = .035
            if v0 > .5: [k.box(P(*a), P(*b), .003) for a, b in (((u0 - f, v0 - f, -.05), (u1 + f, v0, .030)), ((u0 - f, v1, -.05), (u1 + f, v1 + f, .030)), ((u0 - f, v0, -.05), (u0, v1, .030)), ((u1, v0, -.05), (u1 + f, v1, .030)), (((u0 + u1) / 2 - .011, v0, -.02), ((u0 + u1) / 2 + .011, v1, .004)))]
            else: [k.box(P(*a), P(*b), .003) for a, b in (((u0 - f, FL - .02, -.05), (u0, v1 + f, .026)), ((u1, FL - .02, -.05), (u1 + f, v1 + f, .026)), ((u0 - f, v1, -.05), (u1 + f, v1 + f, .026)))]
    fw = [(d0 + X, FL, d1 + X, dt)] + ([(win[1] + X, win[2], win[3] + X, win[4])] if win[0] == 'f' else [])
    side((-X, 0, Z), (1, 0, 0), (0, 0, 1), 2 * X, fw, True); side((X, 0, -Z), (-1, 0, 0), (0, 0, -1), 2 * X, [], True)
    side((X, 0, Z), (0, 0, -1), (1, 0, 0), 2 * Z, [(Z - win[3] + .0, win[2], Z - win[1], win[4])] if win[0] == 'r' else [], False); side((-X, 0, -Z), (0, 0, 1), (-1, 0, 0), 2 * Z, [], False)
    k.ink(WOOD, dark, 1)
    for sx in (-1, 1):
        for sz in (-1, 1): x, z = sx * X, sz * Z; k.box((x - sx * .046, .02, z - sz * .046), (x + sx * .026, EV, z + sz * .026), .004)
    n = round(2 * X / .115); k.ink(WOOD, pale, 1)   # the floor, its boards running front to back, on two bearers
    for i in range(n): a = -X + .008 + (2 * X - .016) * i / n; k.ink(WOOD, tuple(c * (.74 + .1 * ((i * 5) % 4) / 3) for c in pale), 1); k.box((a + .002, FL - .016, -Z + .006), (a + (2 * X - .016) / n - .002, FL, Z - .002), .002, 'xXYZz')
    k.ink(WOOD, dark, 1); [k.box((x - .03, -.06, -Z), (x + .03, FL - .016, Z), 0) for x in (-X * .7, 0, X * .7)]; k.ink(CONC, (.62, .61, .58), 1); [k.box((x - .11, -.18, z - .11), (x + .11, .0, z + .11), .01) for x in (-X * .8, X * .8) for z in (-Z * .85, Z * .85)]
    s = (RG - EV) / X; ov = .05; g = .09   # the roof: boards seen from inside, green mineral felt outside, tacked battens and bargeboards
    for sx in (-1, 1):
        e = (sx * (X + ov), EV - ov * s); nrm = (sx * s, 1, 0); k.ink(PAINT, (.155, .165, .150) if id[0] == 'y' else (.145, .150, .155), 2); k.poly([(e[0], e[1] + .03, Z + g), (0, RG + .03, Z + g), (0, RG + .03, -Z - g), (e[0], e[1] + .03, -Z - g)], nrm, (0, 0, 1)); k.ink(PAINT, (.10, .105, .10), 1); k.poly([(e[0], e[1] + .03, Z + g), (e[0], e[1] + .03, -Z - g), (e[0], e[1] - .01, -Z - g), (e[0], e[1] - .01, Z + g)], (sx, 0, 0))
        for i in range(8): a, b = i / 8, (i + 1) / 8; k.ink(WOOD, tuple(c * (.80 + .15 * (i % 3) / 2) for c in pale), 0); p = lambda t, z: (sx * X * (1 - t), EV + (RG - EV) * t - .004, z); k.poly([p(a + .006, Z), p(b, Z), p(b, -Z), p(a + .006, -Z)], (-sx * s, -1, 0), (0, 0, 1))
        k.ink(WOOD, dark, 1); k.poly([(e[0], e[1] - .01, Z + g), (0, RG - .01, Z + g), (0, RG - .01, -Z - g), (e[0], e[1] - .01, -Z - g)], (-sx * s, -1, 0), (0, 0, 1))
        for z in (Z + g, -Z - g): sz = 1 if z > 0 else -1; k.ink(WOOD, dark, 1); k.poly([(e[0], e[1] - .055, z + sz * .004), (e[0], e[1] + .035, z + sz * .004), (0, RG + .035, z + sz * .004), (0, RG - .055, z + sz * .004)], (0, 0, sz), (sx, -s, 0))
        k.ink(WOOD, tuple(c * .8 for c in pale), 1)
    k.ink(WOOD, tuple(c * .85 for c in pale), 0); k.box((-.018, RG - .09, -Z), (.018, RG - .012, Z), .002)
    k.ink(WOOD, tuple(c * .86 for c in pale), 0); sh = -Z + .012; [k.box((-X + .06, y, sh), (X - .06, y + .02, sh + .24), .002) for y in (1.05, 1.42)]; [k.box((x - .015, y - .16, sh), (x + .015, y, sh + .16), .002) for x in (-X + .12, X - .12) for y in (1.05, 1.42)]   # two shelves across the back
    # the door: planks on ledges, tee hinges, a hasp and a padlock
    k.hang('s', (d0 + .004, FL + .006, Z - .020), (1, 0, 0), (0, 0, 1), dw - .008, dt - FL - .012); nn = 6
    for i in range(nn): a = d0 + .006 + (dw - .012) * i / nn; k.ink(WOOD, tuple(c * (.92 + .16 * ((i * 3) % 5) / 4) for c in T), 2); k.box((a + .0015, FL + .008, Z - .002), (a + (dw - .012) / nn - .0015, dt - .006, Z + .016), .002)
    k.ink(WOOD, tuple(c * .9 for c in pale), 0); [k.box((d0 + .03, FL + y, Z - .022), (d1 - .03, FL + y + .09, Z - .002), .003) for y in (.16, .78, 1.42)]; 
    for ya, yb in ((.25, .78), (.87, 1.42)): k.poly([(d0 + .05, FL + ya, Z - .020), (d0 + .13, FL + ya, Z - .020), (d1 - .05, FL + yb, Z - .020), (d1 - .13, FL + yb, Z - .020)], (0, 0, -1), (dw, yb - ya, 0))
    k.ink(METAL, (.16, .16, .17), 0); [k.box((d0 + .01, FL + y + .03, Z + .016), (d0 + dw * .46, FL + y + .065, Z + .021), .001) for y in (.16, 1.42)]; k.box((d1 - .13, FL + .93, Z + .016), (d1 - .005, FL + .965, Z + .022), .001); k.ink(METAL, (.60, .55, .36), 0); k.box((d1 - .066, FL + .865, Z + .022), (d1 - .026, FL + .915, Z + .040), .003); k.leaf = -1
    k.rooms.append((-X + .006, X - .006, -Z + .006, Z - .006, FL, EV)); return k, o['size'], ()
