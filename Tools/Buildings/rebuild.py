"""Rebuild a building from its measurements: python3 rebuild.py <id>|all. Openings come from Resources/World/windows.txt (heights as
the game corrects them, ModelFix.Heights), so lights, curtains, house numbers and shopfronts land where they did. Out: Resources/Rebuilt/<id>.bytes."""
import sys, os, math
from kit import *
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../..')); R = ROOT + '/Assets/HardGraft/Resources/'
def heights(h): return lambda y: y if y <= 0 else next((h[i - 1] + (h[i + 1] - h[i - 1]) * (y - h[i - 2]) / (h[i] - h[i - 2]) for i in range(2, len(h), 2) if y <= h[i]), y + h[-1] - h[-2])
def openings(id, side, Y=lambda y: y):
    """(left, bottom, right, top, how far out) as you face that side."""
    out = []
    for l in open(R + 'World/windows.txt'):
        f = l.split()
        if len(f) >= 11 and f[0] == id and f[1] == side: a = [float(x) for x in f[3:9]]; out.append((a[0], Y(a[1]), a[2], Y(a[3]), (a[4] + a[5]) / 2, int(f[2])))
    return out
WHITE = (.80, .78, .73); LEAD = (.30, .32, .35); BLACK = (.035, .035, .04); IRON = (.05, .055, .06)
def surround(k, at, along, n, u0, v0, u1, v1, key=True, w=.15, out=.05, tint=(1, 1, 1), stone=STONE):
    """Dressed stone round a window: jambs, a moulded head, a keystone, a sill with its drip."""
    A = V(*at); L = V(*along); N = V(*n)
    def B(a0, h0, a1, h1, o, c, level=1): # a block on the wall
        k.level = level; p = A + L * a0 + V(0, h0, 0) - N * .10; q = A + L * a1 + V(0, h1, 0) + N * o; k.box(p, q, c)
    k.ink(stone, tint, 1); B(u0 - w, v0, u0 + .005, v1, out, .012); B(u1 - .005, v0, u1 + w, v1, out, .012); B(u0 - w - .03, v1 - .005, u1 + w + .03, v1 + .22, out + .02, .014); B(u0 - w - .08, v1 + .22, u1 + w + .08, v1 + .285, out + .09, .018); B(u0 - w - .06, v0 - .12, u1 + w + .06, v0 + .008, out + .08, .014)
    if key: m = (u0 + u1) / 2; B(m - .10, v1 - .03, m + .10, v1 + .30, out + .055, .016, 0)
    for u in (u0 - w / 2, u1 + w / 2): B(u - .055, v0 - .27, u + .055, v0 - .115, out + .03, .016, 0)
def quoins(k, x, z, sx, sz, y0, y1, out=.035, h=.30, long_=.46, short=.29):
    """Corner stones, long and short by turns, a joint between each."""
    k.ink(STONE, level=1); n = int(round((y1 - y0) / h)); h = (y1 - y0) / n
    for i in range(n):
        a, b = (long_, short) if i % 2 else (short, long_); p = V(x + sx * out, y0 + i * h + .006, z + sz * out); q = V(x - sx * a, y0 + (i + 1) * h - .006, z - sz * b)
        k.box(V(p[0], p[1], p[2]), V(q[0], q[1], z - sz * .02), .012); k.box(V(p[0], p[1], z - sz * .02), V(x - sx * .02, q[1], q[2]), .012)
CORNICE = [(0, 0), (.05, 0), (.05, .07), (.09, .11), (.09, .16), (.20, .20), (.24, .24), (.24, .31), (.30, .35), (.32, .40), (.32, .44), (0, .52)]
STRING = [(0, 0), (.04, .01), (.07, .05), (.07, .13), (.03, .17), (0, .20)]
def ring(x, f, b, y): return [(-x, y, f), (x, y, f), (x, y, b), (-x, y, b)]
def offices(id):
    k = Kit(); Y = heights([0, 0, 3.20, 2.35, 5.55, 4.70]); X, F, B, T = 5.17, 3.62, -3.60, 4.46; roof = 11.10
    # What the shopfront is built into starts at T; at the sides the ground floor is channelled stone with tall windows of its own.
    front = [(-u1, v0, -u0, v1) for u0, v0, u1, v1, z, r in openings(id, 'f', Y)]
    up = [(-2.28, -1.22), (1.22, 2.28)]; rows = sorted({(round(h[1], 2), round(h[3], 2)) for h in front}); print(rows)
    k.ink(RED); k.wall((-X, 0, F), (1, 0, 0), (0, 0, 1), 2 * X, T, roof, [(h[0] + X, h[1], h[2] + X, h[3]) for h in front], .14, (STONE, (1, 1, 1)))
    extra = []
    # The back, as such buildings have it: cheaper brick, no stone but lintels and sills. Stairs up the middle, so their windows come between the floors; offices to one side,
    # closets stacked on the other over one soil pipe; at the foot the back door with a light over it, a barred office window by it, a closet window. (Blucher, Jesmond, Howard Street.)
    COMMON = DARK; panes = [(-3.95, 1.25, -2.65, 2.95, 'bars'), (1.05, .10, 2.05, 2.62, 'door'), (3.15, 1.75, 3.70, 2.65, 'wc'), (-.55, 3.05, .55, 5.05, 'stair'), (-.55, 6.35, .55, 8.35, 'stair'), (-3.95, 5.10, -2.75, 6.95, ''), (-3.95, 8.25, -2.75, 10.05, ''), (3.15, 5.65, 3.70, 6.75, 'wc'), (3.15, 8.80, 3.70, 9.90, 'wc'), (-2.05, 5.10, -1.25, 6.95, ''), (-2.05, 8.25, -1.25, 10.05, '')]
    k.ink(COMMON); k.wall((X, 0, B), (-1, 0, 0), (0, 0, -1), 2 * X, 0, roof, [(X - x1, y0, X - x0, y1) for x0, y0, x1, y1, t in panes], .12)
    for x0, y0, x1, y1, t in panes:
        rear(k, x0, y0, x1, y1, B, t != 'door')
        if t != 'door': extra.append(('b', x0, y0, x1, y1, -B - .09))
        if t == 'bars':
            k.ink(METAL, IRON, 1)
            for n in range(9): x = x0 + .07 + n * (x1 - x0 - .14) / 8; k.box((x - .009, y0 + .02, B - .03), (x + .009, y1 - .02, B - .012))
            for y in (y0 + .30, y1 - .30): k.box((x0, y - .015, B - .034), (x1, y + .015, B - .010))
    door(k, 1.55, .10, B + .10, -1, 1.0, 2.52, (.09, .13, .20), back=True); k.ink(STONE, (.9, .9, .9), 1); k.box((.95, 0, B - .34), (2.15, .10, B + .12), .012)
    soil(k, 4.12, B, 11.7, [(3.42, 1.35, True), (3.42, 5.25, True), (3.42, 8.40, True), (3.58, 1.52, False), (3.58, 5.42, False), (3.58, 8.57, False)]); pipe(k, -4.55, B - .062, .24, 11.5, .040); k.ink(METAL, BLACK, 0); k.box((-4.70, 11.45, B - .20), (-4.40, 11.68, B - .01), .02); k.box((-4.73, 11.66, B - .22), (-4.37, 11.70, B - .01), .008); k.tube([(-4.55, .26, B - .062), (-4.55, .18, B - .07), (-4.55, .12, B - .16)], .042); gully(k, -4.55, B - .18); flue(k, -2.35, 1.9, B)
    for sx, name in ((1, 'r'), (-1, 'l')):
        n = (sx, 0, 0); D = F - B; at = (sx * X, 0, B); al = (0, 0, 1); holes = [(a - B, y0, b - B, y1) for y0, y1 in rows for a, b in up]; k.ink(RED); k.wall(at, al, n, D, T, roof, holes, .14, (STONE, (1, 1, 1)))
        for a, y0, b, y1 in holes: surround(k, at, al, n, a, y0, b, y1); extra.append((name, (a + B) * sx, y0, (b + B) * sx, y1, X - .10))
        # Ground floor: courses of cut stone with sunk joints, and three tall windows under one lintel course.
        g = [(z - .62 - B, .95, z + .62 - B, 3.35) for z in (-2.35, 0.0, 2.05)]; cut = F - .44 - B; k.ink(STONE, (.97, .96, .95)); k.wall(at, al, n, cut, 0, T, g, .20); ys = [.62, 1.08, 1.54, 2.0, 2.46, 2.92, 3.38, 3.84]
        for i, y in enumerate([0] + ys):
            top = (ys + [T])[i]; 
            for a, b in zip([0] + [h[2] for h in g], [h[0] for h in g] + [cut]):
                if y >= 3.38: continue
                k.ink(STONE, [(1, 1, 1), (.95, .94, .92), (1.0, .98, .95)][(i * 3 + int(a * 7)) % 3], 1); p = V(sx * (X - .02), y + .008, B + a + .004); q = V(sx * (X + .035), min(top, 3.38) - .008, B + b - .004); k.box(p, q, .014, 'xXYyZz')
        k.ink(STONE, level=1); k.box((sx * (X - .02), 3.385, B), (sx * (X + .05), 3.83, B + cut), .014); k.box((sx * (X - .02), 3.846, B), (sx * (X + .035), T, B + cut), .014); k.box((sx * (X - .05), 0, B - .05), (sx * (X + .11), .60, B + cut), .03)
        for a, y0, b, y1 in g: extra.append((name, (a + B) * sx, y0, (b + B) * sx, y1, X - .16)); k.ink(STONE, level=1); k.box((sx * (X - .19), y0 - .12, B + a + .001), (sx * (X + .12), y0 + .012, B + b - .001), .015)
        quoins(k, sx * X, F, sx, 1, T + .52, roof); quoins(k, sx * X, B, sx, -1, T + .52, roof)
    path = ring(X, F, B, 0); turn = [(-X + .42, 0, B), (-X, 0, B), (-X, 0, F), (X, 0, F), (X, 0, B), (X - .42, 0, B)]; k.ink(STONE); k.run([(x, T + .02, z) for x, y, z in turn], CORNICE); k.run([(x, rows[0][1] + .52, z) for x, y, z in turn], STRING); k.run([(x, roof, z) for x, y, z in path], [(0, 0), (.06, 0), (.06, .10), (.16, .16), (.16, .22), (.30, .28), (.34, .33), (.34, .42), (.42, .47), (.44, .52), (.44, .57), (.10, .66)], True)
    # Brackets under the top cornice.
    k.ink(STONE, level=0)
    for i in range(17): x = -X + .35 + i * (2 * X - .7) / 16; k.box((x - .05, roof + .10, F), (x + .05, roof + .28, F + .24), .012)
    for sx in (1, -1):
        for i in range(12): z = B + .35 + i * (F - B - .7) / 11; k.box((sx * X, roof + .10, z - .05), (sx * (X + .24), roof + .28, z + .05), .012)
    # The parapet: pedestals, turned balusters between, a coping; and the flat lead roof behind it.
    py = roof + .60; ph = .92; xs = [-X + .16, -1.62, 1.62, X - .16]; zs = [B + .16, 0, F - .16]; k.ink(STONE)
    def pier(x, z, w): k.ink(STONE); k.box((x - w, py, z - w), (x + w, py + ph, z + w), .015); k.box((x - w - .05, py + ph, z - w - .05), (x + w + .05, py + ph + .13, z + w + .05), .025); k.box((x - w - .04, py, z - w - .04), (x + w + .04, py + .14, z + w + .04), .02)
    for x in xs: pier(x, F - .14, .20)
    for x in (xs[0], xs[3]): pier(x, B + .14, .20); pier(x, 0, .17)
    def rail(a, b, solid=False):
        a, b = V(*a), V(*b); d = (b - a) / np.linalg.norm(b - a); l = np.linalg.norm(b - a); o = V(abs(d[2]), 0, abs(d[0])); k.ink(STONE); k.box(a - o * .11 + V(0, py, 0), b + o * .11 + V(0, py + .14, 0), .015); k.box(a - o * .13 + V(0, py + ph - .16, 0), b + o * .13 + V(0, py + ph, 0), .02)
        if solid: k.box(a - o * .08 + V(0, py + .1, 0), b + o * .08 + V(0, py + ph - .1, 0)); return
        n = max(2, int(l / .21)); k.ink(STONE, level=0); h = ph - .30
        for i in range(n): p = a + d * l * (i + .5) / n; k.lathe((p[0], py + .14, p[2]), [(.055, 0), (.055, .04), (.03, .07), (.062, h * .34), (.055, h * .5), (.028, h * .78), (.05, h - .05), (.05, h)], 7); k.level = 3; k.lathe((p[0], py + .14, p[2]), [(.05, 0), (.06, h * .4), (.03, h * .8), (.05, h)], 4); k.level = 0
        k.ink(STONE, (.55, .54, .52), 2) if False else None
    for a, b in zip(xs, xs[1:]): rail((a + .20, 0, F - .14), (b - .20, 0, F - .14))
    for x in (xs[0], xs[3]): rail((x, 0, zs[0] + .2), (x, 0, -.17)); rail((x, 0, .17), (x, 0, zs[2] - .2))
    rail((xs[0] + .2, 0, B + .14), (xs[3] - .2, 0, B + .14), True)
    for x in (xs[0], xs[3]): k.ink(STONE, level=1); k.lathe((x, py + ph + .13, F - .14), [(.13, 0), (.13, .05), (.05, .09), (.15, .20), (.17, .28), (.10, .38), (.05, .43), (.07, .47), (.0, .56)], 10)
    k.ink(PAINT, LEAD); k.poly([(-X, roof + .56, B), (X, roof + .56, B), (X, roof + .56, F), (-X, roof + .56, F)], (0, 1, 0))
    for i in range(9): x = -X + .9 + i * (2 * X - 1.8) / 8; k.ink(PAINT, LEAD, 0); k.box((x - .02, roof + .55, B + .3), (x + .02, roof + .60, F - .35), 0, 'xXYZz')
    # Stacks on the party side, a tank room, and a rooflight.
    stack(k, -X + 1.0, -1.2, .45, .95, roof + .5, 2.05, 4, RED); k.ink(PAINT, (.45, .46, .46)); k.box((1.2, roof + .55, -2.2), (3.0, roof + 1.5, -.8), .02); k.ink(PAINT, WHITE, 1); k.box((-1.2, roof + .55, .3), (.4, roof + .80, 1.5), .02)
    return k, (10.73, 13.15, 7.96), extra
def rear(k, x0, y0, x1, y1, z, sill=True, s=-1, tint=(.93, .92, .90), stone=STONE):
    """A plain opening at the back: a stone lintel, square and flat, and a sill that throws the water off."""
    k.ink(stone, tint, 1); k.box((x0 - .11, y1 - .004, z - s * .10), (x1 + .11, y1 + .215, z + s * .014), .008)
    if sill: k.box((x0 - .06, y0 - .11, z - s * .12), (x1 + .06, y0 + .012, z + s * .055), .010)
def pipe(k, x, z, y0, y1, r=.036, s=-1):
    """A cast-iron pipe stood off the wall, in six-foot lengths: a collar at each joint with its ears nailed to the wall."""
    k.ink(METAL, BLACK, 2); k.lathe((x, y0, z), [(r, 0), (r, y1 - y0)], 8)
    for i in range(int((y1 - y0 - .25) / 1.83) + 1):
        y = y0 + .25 + i * 1.83; k.ink(METAL, BLACK, 0); k.lathe((x, y, z), [(r, 0), (r * 1.32, .004), (r * 1.32, .075), (r * 1.18, .09), (r, .094)], 8); k.box((x - r * 2.5, y + .018, z - s * r * .9), (x + r * 2.5, y + .058, z - s * (r * .9 + .014)), .004)
        for e in (-1, 1): k.box((x + e * r * 1.95 - .007, y + .031, z - s * r * .7), (x + e * r * 1.95 + .007, y + .045, z - s * r * .95))
def rainwater(k, x, wall, eave, gz, gy, s, to=.17, low=False):
    """From the gutter's outlet by a swan neck back to the wall, down, and off a shoe into the gully."""
    r = .034; z = wall + s * .062; k.ink(METAL, BLACK, 1); k.lathe((x, gy - .13, gz), [(r * .95, 0), (r * 1.25, .03), (r * 1.25, .08)], 8); k.tube([(x, gy - .10, gz), (x, gy - .16, gz), (x, gy - .20, gz - s * .02), (x, eave - .30, z + s * .02), (x, eave - .34, z), (x, eave - .42, z)], r)
    if low: pipe(k, x, z, -.60, eave - .40, r, s); return
    pipe(k, x, z, to + .08, eave - .40, r, s); k.ink(METAL, BLACK, 0); k.tube([(x, to + .10, z), (x, to + .03, z), (x, to - .02, z + s * .03), (x, to - .05, z + s * .10)], r * 1.05); gully(k, x, z + s * .10)
def gully(k, x, z):
    """A yard gully: a square of old stone with an iron grid let into it."""
    k.ink(STONE, (.60, .58, .55), 0); k.box((x - .17, 0, z - .17), (x + .17, .055, z + .17), .012); k.ink(METAL, (.03, .03, .032), 0); k.box((x - .10, .05, z - .10), (x + .10, .058, z + .10)); k.ink(METAL, IRON, 0)
    for i in range(5): k.box((x - .09 + i * .04, .056, z - .10), (x - .072 + i * .04, .066, z + .10))
def soil(k, x, wall, top, branches, s=-1):
    """The soil stack: four inches across, a swept branch from each closet, a smaller waste from each basin into a hopper, and a wire balloon on its end above the gutter."""
    r = .055; z = wall + s * .085; pipe(k, x, z, -.60, top, r, s); k.ink(METAL, BLACK, 0); k.lathe((x, -.02, z), [(r * 1.5, 0), (r * 1.5, .05), (r * 1.1, .10)], 10); k.lathe((x, top, z), [(r * .9, 0), (r * 1.15, .03), (r * 1.1, .09), (r * .6, .14), (0, .155)], 8)
    for bx, y, wc in branches:
        k.ink(METAL, BLACK, 1); d = 1 if x > bx else -1
        if wc: k.tube([(bx, y, wall - s * .02), (bx, y, z - s * .02), (bx + d * .03, y - .005, z), (x - d * .12, y - .05, z), (x - d * .03, y - .12, z), (x, y - .20, z)], .048); k.ink(METAL, BLACK, 0); k.lathe((x, y - .30, z), [(r, 0), (r * 1.35, .01), (r * 1.35, .10), (r, .11)], 8)
        else: k.ink(PAINT, (.62, .61, .58), 0); k.tube([(bx, y, wall - s * .02), (bx, y, wall + s * .035), (bx + d * .02, y, wall + s * .045), (x - d * .06, y - .04, wall + s * .045), (x, y - .06, z - s * .03)], .02)
def flue(k, x, y, wall, s=-1):
    """The boiler's flue, with its plate, and the little overflow beside it that has dripped down the wall for years."""
    k.ink(PAINT, (.66, .65, .62), 0); k.box((x - .09, y - .09, wall - s * .01), (x + .09, y + .09, wall + s * .012), .004); k.tube([(x, y, wall), (x, y, wall + s * .11)], .052, 10); k.ink(PAINT, (.05, .05, .05), 0); k.poly([(x + .044 * math.cos(t), y + .044 * math.sin(t), wall + s * .1105) for t in [i * math.pi / 5 for i in range(10)]], (0, 0, s))
    k.ink(PAINT, (.62, .61, .57), 0); k.tube([(x + .32, y + .06, wall), (x + .32, y + .055, wall + s * .13), (x + .32, y + .02, wall + s * .145)], .0115, 6)
def bay_terrace(id):
    """A two-storey bay-fronted terrace house as in Heaton and Whitley Bay: canted bay with stone mullions, the door beside it up two steps with a light over it, a sash over the door;
    behind, the back door off the passage, the kitchen window by it, a bedroom sash over that and a small bathroom window by the soil pipe. Slate, a stack on the party wall, a walled front."""
    o = dict(dfcrutfw=dict(b=DARK, t=(.74, .71, .62), st=PAINT, d=(.10, .15, .12), wall=DARK), ns051=dict(b=DARK, t=(1, 1, 1), st=STONE, d=(.24, .08, .08), wall=DARK, arch=True), ns052=dict(b=SOOT, t=(.78, .76, .72), st=PAINT, d=(.12, .14, .19), wall=SOOT, dormer=True))
    o['1wziw98c'] = dict(b=RED, t=(.76, .75, .70), st=PAINT, d=(.13, .13, .13), wall=RED); import houses; shut = id.endswith('s'); o = o[id[:-1] if shut else id]; e_ = 0 if shut else houses.DEEP[id]; k = Kit(); X, F, B, E, RG, YR = 2.625, 1.42, -3.26 - e_, 6.20, -.92, 7.80; sl = (YR - E) / (F - RG); sb = (YR - E) / (RG - B); BR, ST, T = o['b'], o['st'], o['t']; extra = []; FL = .55
    def block(a, b, c=.012, lv=1): k.ink(ST, T, lv); k.box(a, b, c)
    # ---- front wall beside and behind the bay: the door and the window over it
    k.rooms.append((-X, X, B, F, FL, E)); dx0, dx1, dt = -2.15, -1.15, 3.00; hall = (-2.02, 3.95, -1.20, 5.30); k.ink(BR); k.wall((-X, 0, F), (1, 0, 0), (0, 0, 1), 2 * X, 0, E, [(dx0 + X, FL, dx1 + X, dt), (hall[0] + X, hall[1], hall[2] + X, hall[3]), (-.45 + X, FL, 2.05 + X, E - .5)], .13, (ST, T))
    extra.append(('f', -hall[2], hall[1], -hall[0], hall[3], F - .10)); block((hall[0] - .12, hall[1] - .13, F - .1), (hall[2] + .12, hall[1] + .008, F + .09)); block((hall[0] - .15, hall[3] - .005, F - .1), (hall[2] + .15, hall[3] + .25, F + .03)); m = (hall[0] + hall[2]) / 2; block((m - .08, hall[3] - .02, F - .05), (m + .08, hall[3] + .29, F + .06), .012, 0)
    door(k, (dx0 + dx1) / 2, FL, F - .12, 1, dx1 - dx0, dt - FL, o['d'], True, (.72, .70, .65), fan=True); extra.append(('f', -dx1 + .06, FL + 2.08, -dx0 - .06, dt - .06, F - .15, F - .15, 1)); block((dx0 - .16, FL, F - .08), (dx0 + .004, dt, F + .045)); block((dx1 - .004, FL, F - .08), (dx1 + .16, dt, F + .045))
    block((dx0 - .20, dt - .005, F - .08), (dx1 + .20, dt + .24, F + .06)); block((dx0 - .25, dt + .24, F - .08), (dx1 + .25, dt + .31, F + .16), .02); m = (dx0 + dx1) / 2; block((m - .09, dt - .03, F), (m + .09, dt + .25, F + .09), .015, 0)
    k.ink(STONE, (.86, .85, .83), 1)
    for i in range(3): k.box((dx0 - .02, 0, F - .05), (dx1 + .02, FL - i * .183, F + .10 + (i + 1) * .27), .018)
    k.ink(METAL, IRON, 1); k.box((dx1 + .06, FL + .30, F + .04), (dx1 + .075, FL + .315, F + .06))
    # ---- the bay: three faces, stone mullions and heads, brick aprons
    P = [(2.08, F), (1.30, 2.20), (.27, 2.20), (-.51, F)]; faces = [((P[3], P[2]), .20, .86), ((P[2], P[1]), .14, .89), ((P[1], P[0]), .24, .90)]; rows = [(1.05, 2.75), (3.95, 5.30)]
    for (a, b), t0, t1 in faces:
        a, b = V(a[0], 0, a[1]), V(b[0], 0, b[1]); d = b - a; l = np.linalg.norm(d); d /= l; n = V(-d[2], 0, d[0]); w = t1 - t0; k.ink(BR); k.wall(a, d, n, l, 0, E - .25, [(t0, y0, t1, y1) for y0, y1 in rows], .09, (ST, T))
        for y0, y1 in rows:
            # stone either side of the light, as wide as the pier
            for s0, s1 in ((0, t0 + .004), (t1 - .004, l)):
                k.ink(ST, T, 1); q = [a + d * s0 + n * .035, a + d * s1 + n * .035]; k.poly([q[0] + V(0, y0, 0), q[1] + V(0, y0, 0), q[1] + V(0, y1 + .05, 0), q[0] + V(0, y1 + .05, 0)], n); e = a + d * (s1 if s0 == 0 else s0); f = d if s0 == 0 else -d; k.poly([e + n * .035 + V(0, y0, 0), e - n * .06 + V(0, y0, 0), e - n * .06 + V(0, y1, 0), e + n * .035 + V(0, y1, 0)], f)
            p0, p1 = a + d * t0 - n * .065, a + d * t1 - n * .065; u0, z0, u1, z1 = -p1[0], p1[2], -p0[0], p0[2]; extra.append(('f', u0, y0, u1, y1, z0, z1))
    for q, u, v in ((P[3], None, P[2]), (P[2], P[3], P[1]), (P[1], P[2], P[0]), (P[0], P[1], None)): # the corner posts, closing one face to the next
        f = lambda a, b: (lambda d: V(-d[1], 0, d[0]) / math.hypot(*d))((b[0] - a[0], b[1] - a[1])); at = V(q[0], 0, q[1]); n0 = f(u, q) if u else V(1 if q[0] > 0 and v is None else -1, 0, 0) * 0; n1 = f(q, v) if v else V(0, 0, 0); c = n0 + n1; c = c / np.linalg.norm(c)
        for y0, y1 in rows:
            k.ink(ST, T, 1)
            if u and v: k.poly([at + n0 * .035 + V(0, y0, 0), at + n1 * .035 + V(0, y0, 0), at + n1 * .035 + V(0, y1 + .05, 0), at + n0 * .035 + V(0, y1 + .05, 0)], c)
    line = lambda y: [(P[3][0], y, P[3][1] - .02), (P[3][0], y, P[3][1]), (P[2][0], y, P[2][1]), (P[1][0], y, P[1][1]), (P[0][0], y, P[0][1]), (P[0][0], y, P[0][1] - .02)][1:5]
    k.ink(ST, T); SILL = [(0, 0), (.05, 0), (.10, .03), (.10, .085), (.03, .115), (0, .115)]; HEAD = [(0, 0), (.045, 0), (.045, .18), (.095, .18), (.11, .24), (.11, .31), (0, .35)]; PLAT = [(0, 0), (.03, .02), (.03, .16), (0, .18)]
    k.run(line(rows[0][0] - .115), SILL); k.run(line(rows[0][1]), HEAD); k.run(line(rows[1][0] - .115), SILL); k.run(line(rows[1][1]), HEAD); k.run(line(FL - .16), PLAT)
    # Its little roof runs back into the big one.
    by, ap = E - .27, V(.785, 0, .72); ap[1] = YR - sl * (ap[2] - RG) + .02; R0 = [(P[3][0] - .16, by, F - .05), (P[2][0] - .10, by, P[2][1] + .20), (P[1][0] + .10, by, P[1][1] + .20), (P[0][0] + .16, by, F - .05)]; up = lambda x: YR - sl * (.98 - RG) + .02
    k.ink(SLATE); k.poly([R0[1], R0[2], ap], (0, 1, 1), (1, 0, 0)); k.poly([R0[0], R0[1], ap, (-.30, up(0), .98)], (-1, 1.2, .6), (.7, 0, .7)); k.poly([R0[3], R0[2], ap, (1.87, up(0), .98)], (1, 1.2, .6), (-.7, 0, .7)); k.ink(PAINT, LEAD, 1)
    for q in (R0[1], R0[2]): a, b = V(*q), ap; d = (b - a) / np.linalg.norm(b - a); w = np.cross(d, V(0, 1, 0)); w /= np.linalg.norm(w); k.poly([a + w * .07 + V(0, .012, 0), a - w * .07 + V(0, .012, 0), b - w * .07 + V(0, .012, 0), b + w * .07 + V(0, .012, 0)], (0, 1, 0))
    k.ink(WOOD, (.72, .70, .65), 2); k.run([(q[0], by - .15, q[2]) for q in R0], [(-.13, 0), (0, 0), (0, .15)], cap=False)
    # ---- the sides, with their gables; and the back
    for sx in (1, -1): k.ink(BR); k.wall((sx * X, 0, B), (0, 0, 1), (sx, 0, 0), F - B, 0, E, (), 0, None, [(RG - B, YR)])
    back = [(-2.10, .55, -1.20, 2.95, 'door'), (.15, 1.35, 1.35, 2.80, ''), (.25, 3.95, 1.25, 5.35, ''), (-1.95, 4.35, -1.40, 5.35, 'wc')]; k.ink(BR if BR != RED else DARK); k.wall((X, 0, B), (-1, 0, 0), (0, 0, -1), 2 * X, 0, E, [(X - x1, y0, X - x0, y1) for x0, y0, x1, y1, t in back], .11)
    for x0, y0, x1, y1, t in back:
        rear(k, x0, y0, x1, y1, B, t != 'door', -1, (.92, .90, .86) if ST == STONE else T, ST)
        if t != 'door': extra.append(('b', x0, y0, x1, y1, -B - .085))
    door(k, -1.65, .55, B + .09, -1, .90, 2.40, (.30, .20, .13) if o.get('dormer') else (.13, .17, .20), back=True); k.ink(STONE, (.80, .79, .77), 1)
    for i in range(6): k.box((-2.12, -.62, B + .05), (-1.18, .55 - i * .183, B - .06 - (i + 1) * .26), .014)
    soil(k, -.62, B, E + .75, [(-1.55, 4.18, True), (-1.82, 3.96, False)]); flue(k, 1.75, 2.15, B); k.ink(PAINT, (.62, .61, .58), 0); k.tube([(.75, 1.12, B + .02), (.75, 1.12, B - .045), (.75, 1.05, B - .055), (.75, -.60, B - .055)], .02)
    gy = E - sl * .24 + .06 - .045
    for z, sg in ((F, 1), (B, -1)):
        gz = z + sg * (.24 + .045); spans = [(-X, X)] if sg < 0 else [(-X, P[3][0] - .20), (P[0][0] + .20, X)]; k.ink(METAL, BLACK, 1)
        for a, b in spans:
            gy = E - (sl if sg > 0 else sb) * .24 + .015; k.level = 1; k.gutter((a, gy, gz), (b, gy, gz))
            for n in range(int((b - a) / .9) + 1): x = min(a + .2 + n * .9, b - .05); k.ink(METAL, BLACK, 0); k.box((x - .012, gy - .066, gz - sg * .065), (x + .012, gy - .056, gz + sg * .062)); k.box((x - .012, gy - .066, gz - sg * .065), (x + .012, gy + .02, gz - sg * .055))
    rainwater(k, X - .16, B, E, B - .285, E - sb * .24 + .015, -1, low=True); rainwater(k, -X + .16, F, E, F + .285, E - sl * .24 + .015, 1)
    # Corbelled brick under the eaves, front and back.
    for z, s in ((F, 1), (B, -1)):
        k.ink(BR, (.93, .92, .91), 1)
        spans = [(-X, X)] if s < 0 else [(-X, P[3][0] - .1), (P[0][0] + .1, X)]
        for a, b in spans: k.box((a, E - .15, z - s * .02), (b, E - .075, z + s * .035)); k.box((a, E - .075, z - s * .02), (b, E + .02, z + s * .075))
    # ---- the roof: slates, clay ridge, a stack on the party wall
    ov = .24; k.ink(SLATE); e1, e2 = F + ov, B - ov; y1, y2 = E - sl * ov + .06, E - sb * ov + .06; top = YR + .06; k.poly([(-X, y1, e1), (X, y1, e1), (X, top, RG), (-X, top, RG)], (0, 1, sl)); k.poly([(-X, y2, e2), (X, y2, e2), (X, top, RG), (-X, top, RG)], (0, 1, -sb))
    yf_ = y1
    for e, s, y1 in ((e1, 1, yf_), (e2, -1, y2)): k.ink(SLATE, (.7, .7, .7)); k.poly([(-X, y1, e), (X, y1, e), (X, y1 - .03, e), (-X, y1 - .03, e)], (0, 0, s)); k.ink(WOOD, (.72, .70, .65)); k.poly([(-X, y1 - .03, e - s * .03), (X, y1 - .03, e - s * .03), (X, y1 - .19, e - s * .03), (-X, y1 - .19, e - s * .03)], (0, 0, s)); k.poly([(-X, y1 - .19, e - s * .03), (X, y1 - .19, e - s * .03), (X, y1 - .19, e - s * ov), (-X, y1 - .19, e - s * ov)], (0, -1, 0))
    for sx in (1, -1):
        for e, y1 in ((e1, yf_), (e2, y2)): k.ink(PAINT, (.55, .53, .50)); k.poly([(sx * X, y1, e), (sx * X, top, RG), (sx * X, top - .07, RG), (sx * X, y1 - .07, e)], (sx, 0, 0))
    k.ink(CLAY, (.86, .80, .76), 1); n = 12
    for i in range(n): a, b = -X + 2 * X * i / n, -X + 2 * X * (i + 1) / n - .008; k.poly([(a, top - .06, RG + .15), (b, top - .06, RG + .15), (b, top + .055, RG + .03), (a, top + .055, RG + .03)], (0, 1, 1)); k.poly([(a, top - .06, RG - .15), (b, top - .06, RG - .15), (b, top + .055, RG - .03), (a, top + .055, RG - .03)], (0, 1, -1)); k.poly([(a, top + .055, RG + .03), (b, top + .055, RG + .03), (b, top + .055, RG - .03), (a, top + .055, RG - .03)], (0, 1, 0))
    stack(k, X - .40, RG + .02, .34, .52, YR - .45, 1.22, 3, BR); k.ink(PAINT, LEAD, 1); k.box((X - .78, YR - .30, RG - .52), (X + .002, YR - .12, RG + .56), .01)
    if o.get('dormer'):
        x0, x1, zf = -.55, .75, .55; yb = YR - sl * (zf - RG) + .04; yt = yb + 1.02; k.ink(SLATE, (.92, .92, .95)); zb = RG + (YR - yt) / sl
        for sx, x in ((-1, x0), (1, x1)): k.poly([(x, yb, zf), (x, yt, zf), (x, yt, zb)], (sx, 0, 0))
        k.ink(WOOD, (.72, .70, .65)); k.wall((x0, 0, zf), (1, 0, 0), (0, 0, 1), x1 - x0, yb, yt, [(.14, yb + .16, x1 - x0 - .14, yt - .10)], .06); extra.append(('f', -(x1 - .14), yb + .16, -(x0 + .14), yt - .10, zf - .045)); k.ink(PAINT, LEAD); k.box((x0 - .10, yt, zb - .1), (x1 + .10, yt + .07, zf + .12), .012)
    # ---- the front garden: a low wall with a stone coping, piers at the gate, a tiled path
    G, W = 3.28, .115; k.ink(o['wall']); gate = (-2.16, -1.24)
    for a, b in ((-X, gate[0] - .16), (gate[1] + .16, X)):
        if b - a < .05: continue
        k.ink(o['wall']); k.box((a, 0, G - W), (b, .80, G + W), 0, 'xXzZ'); block((a, .80, G - W - .045), (b, .885, G + W + .045), .02)
    for sx in (1, -1):
        x = sx * (X - .07); k.ink(o['wall']); k.box((x - .07, 0, F), (x + .07, .80, G - W), 0, 'xXzZ'); block((x - .115 if sx > 0 else x - .07, .80, F), (x + .07 if sx > 0 else x + .115, .87, G - W - .05), .015)
    for x in (gate[0] - .12, gate[1] + .12): k.ink(o['wall']); k.box((x - .14, 0, G - .15), (x + .14, 1.08, G + .15), 0, 'xXzZ'); block((x - .19, 1.08, G - .20), (x + .19, 1.16, G + .20), .02); k.ink(ST, T, 1); k.poly([(x - .17, 1.16, G - .18), (x + .17, 1.16, G - .18), (x, 1.26, G)], (0, 1, -1)); k.poly([(x - .17, 1.16, G + .18), (x + .17, 1.16, G + .18), (x, 1.26, G)], (0, 1, 1)); k.poly([(x - .17, 1.16, G - .18), (x - .17, 1.16, G + .18), (x, 1.26, G)], (-1, 1, 0)); k.poly([(x + .17, 1.16, G - .18), (x + .17, 1.16, G + .18), (x, 1.26, G)], (1, 1, 0))
    k.ink(CLAY, (.95, .90, .86)); k.poly([(gate[0] + .02, .035, F + .3), (gate[1] - .02, .035, F + .3), (gate[1] - .02, .035, G + W), (gate[0] + .02, .035, G + W)], (0, 1, 0)); k.ink(STONE, (.66, .65, .63)); k.poly([(gate[1] - .02, .028, F - .05), (X - .1, .028, F - .05), (X - .1, .028, G - W), (gate[1] - .02, .028, G - W)], (0, 1, 0)); k.poly([(-X + .1, .028, F - .05), (gate[0] + .02, .028, F - .05), (gate[0] + .02, .028, G - W), (-X + .1, .028, G - W)], (0, 1, 0))
    houses.deepen(k, extra, e_); return k, (5.25, 8.5, 6.32 + e_), extra
def side_by(k, s): return sum(1 for d in k.doors[:-1] if d[0] in 'fb' and d[3][2] * s > 0)
def lining(k, x, y, z, s, a, lh, C, back):
    """The side of the leaf nobody sees till it opens: its panels, a rim lock and knob, a letterbox flap, and its two hinges."""
    B = lambda a_, b, c, d, o0, o1, ch=.003: (setattr(k, 'level', 0), k.box((x + a_, y + b, z + s * o0), (x + c, y + d, z + s * o1), ch)); k.ink(DOOR + bool(back), C, 0); q = -.075
    for c, d in ((-a, -a + .105), (a - .105, a)): B(c, .012, d, lh, q, q - .012)
    for c, d in ((.012, .23), (.80, .98), (lh - .115, lh)): B(-a, c, a, d, q, q - .012)
    k.ink(METAL, (.30, .30, .31), 0); B(a - .10, .98, a - .01, 1.13, q - .012, q - .034); k.ink(PAINT, (.33, .27, .14), 0); B(a - .07, 1.03, a - .035, 1.065, q - .034, q - .075)
    if not back: B(-.13, .84, .13, .92, q - .012, q - .018)
    k.ink(METAL, (.42, .42, .43), 0); [B(-a - .004, h_, -a + .022, h_ + .10, q - .002, q - .016) for h_ in (.18, lh - .30)]; k.leaf = -1
def door(k, x, y, z, face, w, h, tint, light=True, frame=WHITE, back=False, fan=False):
    """A panelled door in its frame, facing +z (1) or -z (-1). x is its middle, z the face of its frame."""
    s = face; B = lambda a, b, c, d, o0, o1, ch=.004, lv=1: (setattr(k, 'level', lv), k.box((x + a, y + b, z + s * o0), (x + c, y + d, z + s * o1), ch)); f = .06
    k.ink(WOOD, frame, 1); B(-w / 2, 0, -w / 2 + f, h, -.05, .02); B(w / 2 - f, 0, w / 2, h, -.05, .02); B(-w / 2, h - f, w / 2, h, -.05, .02); lh = h - f
    if light and h > 2.25: lh = 2.03; k.ink(WOOD, frame, 1); B(-w / 2, lh, w / 2, lh + .05, -.05, .02); k.ink(PAINT, (.03, .035, .04), 2); fan or B(-w / 2 + f, lh + .05, w / 2 - f, h - f, -.05, -.02, 0, 2)
    a = w / 2 - f; k.hang('b' if back else 'f', (x - a, y + .012, z - s * .075), (1, 0, 0), (0, 0, s), 2 * a, lh - .012); C = (.73, .73, .73) if side_by(k, s) % 2 == 0 else (.755, .755, .755)   # the second of a pair picks its own colour (Look/Building.shader)
    k.ink(DOOR + bool(back), C, 2); B(-a, .012, a, lh, -.075, -.034, 0, 2); k.ink(DOOR + bool(back), C, 1)
    st = .105; mid_ = .05
    for c, d in ((-a, -a + st), (a - st, a), (-mid_, mid_)): B(c, .012, d, lh, -.045, .0)
    rails = ((.012, .22), (.92, 1.06), (lh - .12, lh)) if back else ((.012, .23), (.78, .97), (lh - .115, lh))
    for c, d in rails: B(-a, c, a, d, -.045, .001)
    if back: # a kitchen door: glass above, two panels below, a lever and no letterbox
        k.ink(PAINT, (.05, .06, .07), 2); B(-a + st, 1.06, a - st, lh - .12, -.05, -.022, 0, 2); k.ink(DOOR + bool(back), C, 1); B(-.014, 1.06, .014, lh - .12, -.03, -.004); B(-a + st, 1.44, a - st, 1.465, -.03, -.004)
    for sx in (-1, 1):
        for y0, y1 in ((rails[0][1], rails[1][0]),) + (() if back else ((rails[1][1], rails[2][0]),)):
            c, d = (-a + st, -mid_) if sx < 0 else (mid_, a - st); k.ink(DOOR + bool(back), C, 0) # a moulding round the panel, and the panel's raised middle
            B(c, y0, d, y0 + .022, -.03, .008, .006, 0); B(c, y1 - .022, d, y1, -.03, .008, .006, 0); B(c, y0, c + .022, y1, -.03, .008, .006, 0); B(d - .022, y0, d, y1, -.03, .008, .006, 0); B(c + .055, y0 + .055, d - .055, y1 - .055, -.045, -.006, .012, 0)
    k.ink(PAINT, (.45, .45, .44), 0)
    if back: B(a - .085, .96, a - .055, 1.12, 0, .010); B(a - .17, 1.035, a - .06, 1.055, .03, .045); lining(k, x, y, z, s, a, lh, C, back); return
    k.ink(PAINT, (.33, .27, .14), 0); B(-.125, .84, .125, .91, 0, .012); B(-.10, .862, .10, .888, .012, .017); B(a - .075, 1.30, a - .035, 1.34, 0, .012); B(-.028, 1.44, .028, 1.47, 0, .03); B(-.022, 1.33, .022, 1.45, .018, .034); lining(k, x, y, z, s, a, lh, C, back)
    k.ink(STONE, (.62, .60, .56), 1); B(-w / 2 - .04, -.05, w / 2 + .04, .012, -.10, .09, .012)
def stack(k, x, z, hx, hz, y0, h, pots, brick):
    """A chimney stack with its oversailing courses, flaunching and pots."""
    k.ink(brick); k.box((x - hx, y0, z - hz), (x + hx, y0 + h, z + hz), 0, 'xXzZ'); k.ink(brick, (.86, .84, .82)); k.box((x - hx - .045, y0 + h - .30, z - hz - .045), (x + hx + .045, y0 + h - .15, z + hz + .045), .006); k.box((x - hx - .09, y0 + h - .15, z - hz - .09), (x + hx + .09, y0 + h, z + hz + .09), .006)
    k.ink(PAINT, (.42, .40, .37)); m = V(x, y0 + h + .09, z); c = [(x - hx - .06, y0 + h, z - hz - .06), (x + hx + .06, y0 + h, z - hz - .06), (x + hx + .06, y0 + h, z + hz + .06), (x - hx - .06, y0 + h, z + hz + .06)]; t = [(x - hx * .5, y0 + h + .1, z - hz * .8), (x + hx * .5, y0 + h + .1, z - hz * .8), (x + hx * .5, y0 + h + .1, z + hz * .8), (x - hx * .5, y0 + h + .1, z + hz * .8)]
    for i in range(4): j = (i + 1) % 4; e = V(*c[i]) + V(*c[j]) - 2 * V(x, 0, z); k.poly([c[i], c[j], t[j], t[i]], (e[0], abs(hx) * 3, e[2]))
    k.poly(t, (0, 1, 0))
    for i in range(pots): p = z + (i - (pots - 1) / 2) * (2 * hz - .2) / max(pots, 1); ht = (.44, .52, .44, .38)[i % 4]; k.ink(CLAY, ((1.0, .92, .85), (.86, .80, .74), (1.1, 1.0, .92), (.62, .58, .55))[i % 4], 2); k.lathe((x, y0 + h + .06, p), [(.125, 0), (.115, .06), (.10, ht - .08), (.13, ht - .06), (.13, ht), (.09, ht), (.08, ht - .2)], 9)
def back(h): return lambda y: y if y <= 0 else next((h[i - 2] + (h[i] - h[i - 2]) * (y - h[i - 1]) / (h[i + 1] - h[i - 1]) for i in range(2, len(h), 2) if y <= h[i + 1]), y - h[-1] + h[-2])
def _heights():
    """Where the game has moved a model's storeys (ModelFix.Heights): windows.txt keeps the old model's measure."""
    import re; t = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/HardGraft/Scripts/Game/Town/ModelFix.cs')).read(); return {m.group(1): [float(x.strip().rstrip('f')) for x in m.group(2).split(',')] for m in re.finditer(r'\["(\w+)"\] = new\[\] \{ (0, 0,[^}]*)\}', t)}
HEIGHTS = _heights()
BUILD = {'xxjwcyov': offices, **{i + s: bay_terrace for i in ('dfcrutfw', '1wziw98c', 'ns051', 'ns052') for s in ('', 's')}}
SEALED = ('4yptulcz', 'ns004', 'rx8tv15v')   # too small inside to be lived in, so their front doors stay shut
if __name__ == '__main__':
    import houses, variants, newhomes; variants.add(); newhomes.add(); BUILD.update({id: houses.house for id in houses.PLANS})
    import blocks; BUILD.update({id: (lambda i: blocks.block(blocks.BLOCKS[i])) for id in blocks.BLOCKS})
    BUILD.update(zfz07mol=blocks.parade, ghdoa2as=blocks.parade, dkktgfjd=blocks.lockups, eiq97w2s=blocks.lockups); import public, works, stores, pubs; BUILD.update(public.MAKES); import sheds; BUILD.update({id: sheds.shed for id in sheds.SHEDS}); import site_ as site; BUILD.update(site.MAKES)
    import conservatory; BUILD.update(conservatory.MAKES); sys.argv[1:] = [q for a in sys.argv[1:] for q in (conservatory.MAKES if a == 'consbase' else [a])]
    todo = list(BUILD) if sys.argv[1:] in ([], ['all']) else sys.argv[1:]; rows = {}
    for id in todo:
        k, size, extra = BUILD[id](id); n, t = k.save(f'{R}Rebuilt/{id}.bytes', size); print(id, n, 'points', t, 'triangles', os.path.getsize(f'{R}Rebuilt/{id}.bytes') // 1024, 'KB'); rows[id] = extra if '~' not in id else ()
    public.save_signs(R, todo)
    # Windows the old model had no measurements for.
    p = R + 'World/windows.txt'; raw = open(p, newline='').read(); nl = '\r\n' if '\r\n' in raw else '\n'; L = [l for l in raw.split(nl)]; tail = []
    for id, e in rows.items():
        if not e: continue
        sides = {r[0] for r in e}; L = [l for l in L if not (l.split(' ')[0] == id and len(l.split(' ')) > 1 and l.split(' ')[1] in sides)]; inv = back(HEIGHTS[id]) if id in HEIGHTS else lambda y: y; room = {}; ups = {}
        for r in e:
            side, a, y0, b, y1, z0 = r[:6]; z1 = r[6] if len(r) > 6 else z0
            if a > b: a, b, z0, z1 = b, a, z1, z0
            n = room.get(side, 0); key = (side, round(y0, 1), r[10] if len(r) > 10 else len(r) == 7)
            if len(r) == 7 or len(r) > 10: # the faces of a bay are one window, with one room behind
                if key not in ups: ups[key] = n; room[side] = n + 1
                n = ups[key]
            else: room[side] = n + 1
            across = max(0, r[9]) if len(r) > 9 and r[9] else 1 if b - a < 1.12 else 2 if b - a < 1.9 else 3; low = f' {r[8]:.2f}' if len(r) > 8 and r[8] else ''; tail.append(f'{id} {side} {n} {a:.3f} {inv(y0):.3f} {b:.3f} {inv(y1):.3f} {z0:.3f} {z1:.3f} {across} {r[7] if len(r) > 7 else 2}{low}')
    while L and not L[-1].strip(): L.pop()
    open(p, 'w', newline='').write(nl.join(L + tail) + nl)
    # Which have a front door that opens with a room behind it (Town/Properties.cs).
    import glob; have = []
    for f in sorted(glob.glob(R + 'Rebuilt/*.bytes')):
        b = open(f, 'rb').read(); i = b.rfind(b'DOOR'); j = b.rfind(b'ROOM', 0, i)
        if i > 0 and j > 0 and struct.unpack_from('<i', b, j + 4)[0] and any(b[i + 8 + 69 * n:i + 9 + 69 * n] == b'f' for n in range(struct.unpack_from('<i', b, i + 4)[0])) and '~' not in f and os.path.basename(f)[:-6] not in SEALED and not (f.endswith('s.bytes') and os.path.exists(f[:-7] + '.bytes')): have.append(os.path.basename(f)[:-6])
    open(R + 'World/homes.txt', 'w').write('# Homes whose front door opens. Written by Tools/Buildings/rebuild.py\n' + '\n'.join(have) + '\n')
    deep = {i: e for i, e in houses.DEEP.items()}; deep.update({i: houses.DEEP[P['like']] for i, P in houses.PLANS.items() if P.get('like') in houses.DEEP and '~' not in i})
    open(R + 'World/deeper.txt', 'w').write('# Houses that run further back than the plan measured them, and by how many metres. Written by Tools/Buildings/rebuild.py from houses.py (DEEP)\n' + '\n'.join(f'{i} {e}' for i, e in sorted(deep.items())) + '\n')
