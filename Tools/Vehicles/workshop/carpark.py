"""What stands in a British car park and on the ground behind it (Leeko, 1 January 2027): a pay machine and its tariff board, a height bar with the scrapes on it, the council's bottle banks, lock-ups with their doors kicked in,
a caged ball court, and what people build on allotments out of other people's windows. Ids cp_* and al_*: outdoors, so they get the building site's dirt and rust (Look/Machine.shader) and paint is given clean.
Measured by: 2.1 m height bars, 2.4 m3 bottle banks, prefabricated concrete garages 2.7 by 5.2, a 3 m ball court fence, 8 by 6 glasshouses."""
from beergarden import *
WHT, YEL, NAV, GRN = 'PAINT:.58,.58,.55', 'PAINT:.60,.42,.03', 'PAINT:.020,.045,.120', 'PAINT:.022,.085,.040'; CON = 'CONCRETE'
def txt(Y, t, at, h, mat, deep=.003): letters(Y, t, at, (1, 0, 0), (0, 1, 0), h, FB, mat, deep, 0)
def bolt(x, y, z, r=.012, m=GAL): return lathe([(0, 0), (0, r), (r * .8, r), (r, r * .7), (r, 0)], 6, 1, m).at((x, y, z), rot(0, 90))
def pay(Y):
    """takes coins, when it takes owt"""
    Y.box((-.34, 0, -.30), (.34, .06, .30), CON, .012); Y.mesh(loft([[(x, y, z) for x, z in box2(-.20, -.15, .20, .15, .05, 5)] for y in (.06, 1.50)], NAV), 'body'); Y.mesh(loft([[(x * k, y, z * k) for x, z in box2(-.215, -.165, .215, .165, .055, 5)] for y, k in ((1.50, 1), (1.56, 1), (1.60, .84))], NAV).out(), 'cap'); Y.box((-.165, .93, .145), (.165, 1.42, .158), 'PAINT:.50,.51,.50', .006)
    Y.box((-.115, 1.27, .158), (.115, 1.375, .166), BLK, .004); Y.box((-.098, 1.285, .166), (.098, 1.360, .1665), 'PAINT:.16,.20,.12', 0); [Y.box((-.10 + .052 * i, 1.10 + .046 * j, .158), (-.062 + .052 * i, 1.134 + .046 * j, .168), 'PAINT:.10,.105,.11', .004) for i in range(3) for j in range(3)]
    Y.box((.075, 1.11, .158), (.135, 1.22, .172), 'PAINT:.22,.225,.23', .005); Y.box((.100, 1.135, .172), (.106, 1.195, .1725), BLK, 0); Y.turn([(0, .024), (.008, .023), (.010, 0)], (.105, 1.06, .158), (0, 0, 1), 'PAINT:.03,.22,.06', 22); Y.turn([(0, .024), (.008, .023), (.010, 0)], (.045, 1.06, .158), (0, 0, 1), 'PAINT:.36,.03,.025', 22)
    Y.box((-.13, .955, .150), (.13, 1.025, .175), 'PAINT:.22,.225,.23', .006); Y.box((-.10, .968, .172), (.10, 1.012, .1755), BLK, .004); Y.box((-.16, .18, .145), (.16, .86, .154), NAV, .006); Y.turn([(0, .022), (.006, .022), (.008, 0)], (.12, .56, .154), (0, 0, 1), GAL, 18); put(Y, sum((bolt(x, .07, z, .016) for x in (-.28, .28) for z in (-.24, .24)), M()))
    Y.mesh(rod((0, 1.59, -.05), (0, 2.18, -.05), .026, GAL, 14), 'post'); Y.box((-.20, 2.02, -.082), (.20, 2.42, -.072), 'PAINT:.018,.07,.26', .008); Y.box((-.185, 2.035, -.072), (.185, 2.405, -.0712), 'PAINT:.018,.07,.26', 0); txt(Y, 'P', (0, 2.25, -.072), .235, WHT); txt(Y, 'PAY HERE', (0, 2.075, -.072), .048, WHT); txt(Y, 'PAY HERE', (0, 1.445, .158), .030, NAV, .001); Y.box((-.17, 1.60, -.18), (.17, 1.615, .03), 'PAINT:.015,.018,.05', .004)
def tariff(Y):
    """what it costs, and what'll happen"""
    for x in (-.40, .40): Y.mesh(rod((x, 0, 0), (x, 2.05, 0), .030, GAL, 16) + lathe([(2.05, .032), (2.06, .030), (2.066, 0)], 14, 1, BLK).at((x, 0, 0)), 'post'); Y.turn([(0, .085), (.012, .085), (.018, .034)], (x, 0, 0), (0, 1, 0), CON, 18)
    Y.box((-.52, .92, .030), (.52, 1.98, .038), 'PAINT:.56,.56,.53', .004); Y.box((-.52, 1.72, .038), (.52, 1.98, .0392), 'PAINT:.018,.07,.26', 0); txt(Y, 'BRACK COUNCIL', (0, 1.90, .0392), .060, WHT, .001); txt(Y, 'PAY AND DISPLAY', (0, 1.79, .0392), .085, WHT, .001); [Y.box((-.50, y, -.030), (.50, y + .045, .030), GAL, .003) for y in (1.05, 1.80)]
    for i, (a, b) in enumerate((('Up to 1 hour', '1.20'), ('Up to 2 hours', '2.00'), ('Up to 4 hours', '3.40'), ('All day', '5.00'), ('Overnight', 'free'))): y = 1.63 - .088 * i; letters(Y, a, (-.24, y, .038), (1, 0, 0), (0, 1, 0), .046, FB, 'PAINT:.03,.03,.04', .0008, 0); letters(Y, b, (.38, y, .038), (1, 0, 0), (0, 1, 0), .046, FB, 'PAINT:.03,.03,.04', .0008, 0); Y.box((-.48, y - .045, .038), (.48, y - .0425, .0385), 'PAINT:.30,.30,.29', 0)
    Y.box((-.50, .94, .038), (.50, 1.17, .0392), YEL, 0); txt(Y, 'NO TICKET, NO EXCUSES', (0, 1.105, .0392), .050, BLK, .001); txt(Y, 'Fine of 60 if you chance it', (0, 1.01, .0392), .040, BLK, .001)
def height(Y):
    """2.1 metres, and the marks where people found out"""
    w = 2.95
    for s in (1, -1): Y.box((s * w - .09, 0, -.09), (s * w + .09, .02, .09), GAL, .003); Y.box((s * w - .055, .02, -.055), (s * w + .055, 2.86, .055), YEL, .008); put(Y, sum((bolt(s * w + dx, .02, dz, .012).at((0, 0, 0)) for dx in (-.07, .07) for dz in (-.07, .07)), M())); [Y.box((s * w - .057, y, -.057), (s * w + .057, y + .16, .057), BLK, .006) for y in (.30, .70, 1.10)]
    Y.mesh(rod((-w, 2.80, 0), (w, 2.80, 0), .045, YEL, 18), 'top'); put(Y, sum((rod((x, 2.78, 0), (x, 2.26, 0), .006, GAL, 6) for x in (-2.2, -.75, .75, 2.2)), M())); Y.mesh(rod((-2.62, 2.17, 0), (2.62, 2.17, 0), .075, YEL, 22), 'bar'); [Y.mesh(loft([[(x + k, 2.17 + .0765 * math.cos(a), .0765 * math.sin(a)) for a in np.arange(22) * math.tau / 22] for k in (0, .26)], BLK), 'band', fix=False) for x in np.arange(-2.55, 2.5, .56)]
    Y.box((-.62, 1.995, .078), (.62, 2.36, .086), WHT, .006); txt(Y, 'MAX HEIGHT 2.1 m', (0, 2.255, .086), .105, BLK); txt(Y, 'Aye, that means you', (0, 2.085, .086), .070, 'PAINT:.34,.02,.02')
def bank(c, t):
    def go(Y):
        o = lambda k: [(a * .78 * k, b * .78 * k) for a, b in sq(1, 1, .42, 40)]; prof = ((.06, .97), (.10, 1), (1.20, 1), (1.30, .985), (1.52, .80), (1.60, .62), (1.62, .40)); Y.mesh(loft([[(x, y, z) for x, z in o(k)] for y, k in prof], c).out(), 'bank', sharp=50); Y.box((-.70, 0, -.70), (-.50, .07, .70), BLK, .01); Y.box((.50, 0, -.70), (.70, .07, .70), BLK, .01)
        put(Y, sum((loft([[(x * 1.004, y, z * 1.004) for x, z in o(1)] for y in (h - .018, h + .018)], c).out() for h in (.22, 1.16)), M())); [Y.turn([(-.02, .150), (.030, .150), (.045, .135), (.045, .105), (-.01, .100), (-.03, 0)], (x, 1.345, .735 * (1 if s > 0 else -1)), (0, .25, s), 'RUBBER', 30) for s in (1, -1) for x in (-.33, .33)]
        for s in (1, -1): Y.box((-.56, .42, min(s * .775, s * .787)), (.56, 1.04, max(s * .775, s * .787)), WHT, .004)
        letters(Y, t, (0, .86, .787), (1, 0, 0), (0, 1, 0), .145, FB, c, .002, .0004); txt(Y, 'BRACK COUNCIL', (0, .68, .787), .052, 'PAINT:.05,.05,.055', .001); txt(Y, 'Not after ten, man', (0, .56, .787), .058, 'PAINT:.05,.05,.055', .001)
        put(Y, rod((-.16, 1.61, 0), (-.16, 1.76, 0), .018, GAL, 10) + rod((.16, 1.61, 0), (.16, 1.76, 0), .018, GAL, 10) + rod((-.16, 1.76, 0), (.16, 1.76, 0), .018, GAL, 10)); rr = np.random.default_rng(len(t)); put(Y, sum((lathe([(0, 0), (0, .034), (.16, .034), (.20, .013), (.27, .013), (.272, 0)], 14, 1, q).at((x, .034 if lay else 0, z), rot(1, rr.uniform(0, 180)) @ (rot(2, 90) if lay else np.eye(3))) for x, z, lay, q in ((-.52, .93, 0, 'GLOSS:.03,.10,.03'), (-.38, .97, 0, 'GLOSS:.16,.07,.01'), (.1, 1.0, 1, 'GLOSS:.03,.10,.03'), (.55, .92, 0, 'CLEAR'))), M()), 'empties')
    return go
def lockup(c, kind=0):
    """a concrete one, 2.96 to its neighbour's wall and 5.1 deep: an up-and-over door that's been up and over a few things"""
    def go(Y):
        w, l, h0, h1 = 1.48, 2.55, 2.32, 2.10
        for s in (1, -1):
            Y.mesh(loft([[(x, y, z) for y, z in ((0, -l), (0, l), (h0 + .03, l), (h1 + .02, -l))] for x in sorted((s * w, s * (w - .09)))], CON).out(), 'wall', bev=.004); [Y.box((min(s * (w + .001), s * (w - .012)) , 0, z - .045), (max(s * (w + .004), s * (w - .012)), 2.08, z + .045), CON, .003) for z in np.linspace(-l + .05, l - .05, 7)]
            Y.box((min(s * w, s * (w - .22)), 0, l - .10), (max(s * w, s * (w - .22)), 2.14, l + .012), CON, .008)
        Y.box((-w, 0, -l), (w, 2.02, -l + .09), CON, .004); Y.box((-w, 2.10, l - .10), (w, 2.34, l + .014), 'PAINT:.44,.43,.39', .006); Y.box((-w - .01, 2.30, l - .02), (w + .01, 2.40, l + .035), 'PAINT:.30,.30,.28', .006)
        n = 40; P = []; F = []; e = ((h0 + .03, l + .07), (h1 + .02, -l - .09))
        for y, z in e:
            for k in (0, 1): P += [(-w - .0 + 2 * w * i / (n * 2), y + .020 * math.cos(math.pi * i * .5) + .007 * k, z) for i in range(n * 2 + 1)]
        q = n * 2 + 1; F = [(i, i + 1, 2 * q + i + 1, 2 * q + i) for i in range(q - 1)] + [(q + i + 1, q + i, 3 * q + i, 3 * q + i + 1) for i in range(q - 1)] + [(i + 1, i, q + i, q + i + 1) for i in range(q - 1)] + [(2 * q + i, 2 * q + i + 1, 3 * q + i + 1, 3 * q + i) for i in range(q - 1)]; Y.mesh(M(P, F, 'PAINT:.27,.265,.25'), 'roof', fix=False, sharp=40)
        x = w - .245; Y.box((-x - .03, 0, l - .085), (-x, 2.10, l - .03), WHT, .003); Y.box((x, 0, l - .085), (x + .03, 2.10, l - .03), WHT, .003); tilt = rot(0, -16) if kind == 2 else np.eye(3); dz = l - .055
        door = M(); m = 15
        for i in range(m): a, b = -x + 2 * x * i / m, -x + 2 * x * (i + 1) / m; g = .012; door = door + loft([[(px, y, pz) for px, pz in ((a, 0), (a + g, .014), (b - g, .014), (b, 0), (b, -.006), (a, -.006))] for y in (.03, 2.07)], c)
        door = door + sum((bit(2 * x, .05, .030, .003, c).at((0, y, .004)) for y in (.055, 1.02, 2.05)), M()); door = door if kind != 1 else M([(p[0], p[1], p[2] - .055 * math.exp(-((p[0] - .3) ** 2 + (p[1] - .62) ** 2) / .07)) for p in door.v], door.f, door.m, door.uv); at = lambda q: q.at((0, 2.07, 0)).at((0, 0, dz)) if False else q
        Y.mesh(door.at((0, 0, dz)) if kind != 2 else door.at((0, -2.07, 0)).at((0, 2.07, dz), rot(0, -14)), 'door', fix=False, sharp=35); hz = dz + .016; kind != 2 and put(Y, lathe([(0, .030), (.006, .029), (.008, 0)], 20, 1, GAL).at((0, 1.0, hz), rot(0, 90)) + rod((0, 1.0, hz), (0, 1.0, hz + .035), .009, GAL, 8) + rod((-.055, 1.0, hz + .035), (.055, 1.0, hz + .035), .008, GAL, 8))
        if kind == 3: Y.box((-.36, .22, hz), (-.26, .30, hz + .012), GAL, .003); put(Y, ring((-.31, .215, hz + .012), .022, .005, 'METAL:.42,.43,.43', 2, 18, 8) + bit(.05, .045, .022, .006, 'METAL:.35,.27,.10').at((-.31, .17, hz + .014)))
        Y.box((-.12, 2.155, l + .012), (.12, 2.285, l + .018), WHT, .002); txt(Y, str({0: 7, 1: 12, 2: 9, 3: 4}[kind]), (0, 2.22, l + .018), .095, BLK, .001); put(Y, rod((w - .06, 2.0, -l - .03), (w - .06, .05, -l - .03), .034, 'PLASTIC:.03,.03,.032', 12))
    return go
def cage(Y):
    """ball court: 26 by 15, mesh three metres up, goals let into the ends and a hoop over each"""
    L, D, H = 13.0, 7.4, 3.0; G = 'PAINT:.018,.070,.045'; ps = []
    def run(a, b, gap=None):
        l = math.dist(a, b); n = int(round(l / 2.5)); u = ((b[0] - a[0]) / l, (b[1] - a[1]) / l); at = lambda t: (a[0] + u[0] * t, a[1] + u[1] * t)
        for i in range(n + 1):
            x, z = at(l * i / n); put(Y, rod((x, 0, z), (x, H, z), .030, G, 8) + lathe([(H, .034), (H + .012, 0)], 8, 1, G).at((x, 0, z)), 'post')
        for i in range(n):
            if gap == i: continue
            p, q = at(l * i / n + .04), at(l * (i + 1) / n - .04); s = math.dist(p, q); wires = M(); v = 24
            for k in range(v + 1): x, z = p[0] + (q[0] - p[0]) * k / v, p[1] + (q[1] - p[1]) * k / v; wires = wires + tubeq([(x, .05, z), (x, H - .03, z)], .0038, 3, G, up=(1, 0, 0))
            for y in np.r_[np.arange(.05, 1.25, .20), np.arange(1.25, H, .35), [H - .03]]: wires = wires + tubeq([(p[0], y, p[1]), (q[0], y, q[1])], .0052, 3, G, up=(0, 1, 0))
            put(Y, wires, 'mesh')
    run((-L, -D), (L, -D), 5); run((-L, D), (L, D)); [[run((s * L, a), (s * L, b)) for a, b in ((-D, -1.7), (1.7, D))] for s in (1, -1)]
    for s in (1, -1):
        x = s * L; W_ = 'PAINT:.56,.56,.53'; put(Y, rod((x, 0, -1.7), (x, 2.1, -1.7), .045, W_, 12) + rod((x, 0, 1.7), (x, 2.1, 1.7), .045, W_, 12) + rod((x, 2.1, -1.74), (x, 2.1, 1.74), .045, W_, 12), 'goal'); back = M()
        for k in range(15): z = -1.7 + 3.4 * k / 14; back = back + tubeq([(x + s * .95, .04, z), (x + s * .95, H, z)], .0045, 3, G, up=(1, 0, 0))
        for y in np.linspace(.05, H, 12): back = back + tubeq([(x, y, -1.7), (x + s * .95, y, -1.7), (x + s * .95, y, 1.7), (x, y, 1.7)], .005, 3, G, up=(0, 1, 0))
        put(Y, back, 'net'); put(Y, rod((x + s * .95, 0, -1.7), (x + s * .95, H, -1.7), .030, G, 8) + rod((x + s * .95, 0, 1.7), (x + s * .95, H, 1.7), .030, G, 8) + rod((x, H, -1.7), (x, H, 1.7), .030, G, 8))
        Y.mesh(bit(.025, 1.05, 1.60, .006, W_).at((x - s * .30, 3.25, 0)), 'board'); [Y.mesh(q, 'mark') for q in (bit(.004, .03, .59, .001, 'PAINT:.40,.03,.02').at((x - s * .315, 2.98, 0)), bit(.004, .03, .59, .001, 'PAINT:.40,.03,.02').at((x - s * .315, 3.42, 0)), bit(.004, .46, .03, .001, 'PAINT:.40,.03,.02').at((x - s * .315, 3.20, -.28)), bit(.004, .46, .03, .001, 'PAINT:.40,.03,.02').at((x - s * .315, 3.20, .28)))]
        put(Y, ring((x - s * .56, 3.05, 0), .228, .010, 'PAINT:.55,.13,.02', 1, 26, 8) + rod((x, 2.95, 0), (x - s * .30, 3.10, 0), .035, GAL, 10) + rod((x, 2.4, 0), (x - s * .28, 2.95, 0), .022, GAL, 8) + rod((x, 2.1, 0), (x, 3.3, 0), .040, GAL, 12) + sum((rod((x - s * .56 + .225 * math.cos(t), 3.045, .225 * math.sin(t)), (x - s * .56 + .13 * math.cos(t + .5), 2.66, .13 * math.sin(t + .5)), .004, 'METAL:.40,.41,.41', 4) for t in np.arange(12) * math.tau / 12), M()), 'hoop')
    lw = .05; W2 = 'PAINT:.52,.50,.42'; [Y.box((min(a, c), .012, min(b, e)), (max(a, c), .0165, max(b, e)), W2, 0) for a, b, c, e in ((-L + .3, -D + .3, L - .3, -D + .3 + lw), (-L + .3, D - .3 - lw, L - .3, D - .3), (-L + .3, -D + .3, -L + .3 + lw, D - .3), (L - .3 - lw, -D + .3, L - .3, D - .3), (-lw / 2, -D + .3, lw / 2, D - .3))]; Y.mesh(loft([[(r * math.cos(t), .0165, r * math.sin(t)) for t in np.arange(40) * math.tau / 40] for r in (1.5, 1.55)], W2).out() if False else ring((0, .012, 0), 1.5, .006, W2, 1, 44, 6), 'circle', fix=False)
    Y.box((-.95, 1.0, -D - .012), (-.02, 1.55, -D - .004), 'PAINT:.018,.07,.26', .003) if False else None
def canes(Y):
    """a double row of runner bean canes, tied at the top, grown up"""
    rr = np.random.default_rng(4); BAM = 'POLY:.36,.27,.11'; top = 1.95; c = M(); leaf = M()
    for i in range(7):
        x = -1.2 + .4 * i
        for s in (1, -1): a, b = (x + rr.normal() * .03, 0, s * .36), (x + rr.normal() * .03, top + .18, -s * .035); c = c + rod(a, b, .0075, BAM, 6)
    c = c + rod((-1.35, top, 0), (1.35, top + .02, 0), .008, BAM, 6); put(Y, c, 'canes'); put(Y, sum((ring((-1.2 + .4 * i, top + .005, 0), .017, .003, 'PAINT:.05,.20,.07', 0, 10, 4) for i in range(7)), M()))
    for i in range(7):
        for s in (1, -1):
            for k in range(38):
                t = rr.uniform(.05, .97); x = -1.2 + .4 * i + rr.normal() * .07; y = t * top; z = s * .36 * (1 - t) + rr.normal() * .05; r = rr.uniform(.035, .068); q = blade([(0, 0), (r * .8, r * .7), (r * .62, r * 1.6), (0, r * 2.2), (-r * .62, r * 1.6), (-r * .8, r * .7)], .001, 'PAINT:%.3f,%.3f,%.3f' % (rr.uniform(.03, .07), rr.uniform(.10, .19), .02)); leaf = leaf + q.at((x, y, z), rot(1, rr.uniform(0, 360)) @ rot(0, rr.uniform(20, 115)))
            for k in range(2): x = -1.2 + .4 * i + rr.normal() * .06; t = rr.uniform(.35, .9); leaf = leaf + curve([(x, t * top, s * .36 * (1 - t) + s * .04), (x + .01, t * top - .10, s * .36 * (1 - t) + s * .06), (x + .03, t * top - .21, s * .36 * (1 - t) + s * .05)], .0065, 'PAINT:.06,.19,.03', 5, 8)
    put(Y, leaf, 'beans', 60)
def frame(Y):
    """a cold frame made out of a window off a skip"""
    BRK = 'CLAY:.20,.085,.05' if False else 'POLY:.20,.085,.05'; rr = np.random.default_rng(8)
    for j in range(5):
        for a, b, ax in (((-.62, .42), (.62, .42), 0), ((-.62, -.42), (.62, -.42), 0), ((-.62, -.42), (-.62, .42), 1), ((.62, -.42), (.62, .42), 1)):
            if j > 2 and b[1] == .42 and a[1] == .42: continue
            l = math.dist(a, b); n = int(l / .225)
            for i in range(n):
                t = (i + .5 * (j % 2)) / n + .5 / n
                if t > 1: continue
                x, z = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
                if j > 2 and ax == 1 and z > .30 - (j - 2) * .28: continue
                Y.mesh(bit(.212, .064, .10, .005, 'POLY:%.3f,%.3f,%.3f' % (rr.uniform(.14, .25), rr.uniform(.06, .10), .045)).at((x, .035 + .073 * j, z), rot(1, 90 * ax + rr.normal() * 1.5)), 'brick')
    R_ = rot(0, 9); at = lambda m: m.at((0, .32, 0), R_); Y.mesh(at(sum((bit(1.34, .045, .06, .004, WHT).at((0, 0, s * .47)) for s in (1, -1)), M()) + sum((bit(.055, .045, .98, .004, WHT).at((x, 0, 0)) for x in (-.64, -.215, .215, .64)), M())), 'sash'); Y.mesh(at(bit(1.24, .005, .92, .0005, 'GLASS')), 'pane', fix=False); Y.box((-.58, .01, -.38), (.58, .07, .38), 'SOIL', .02); put(Y, sum((blade([(0, 0), (.035, .05), (.028, .10), (0, .13), (-.028, .10), (-.035, .05)], .001, 'PAINT:.07,.20,.03').at((x + .03 * math.cos(a), .07, z + .03 * math.sin(a)), rot(1, math.degrees(a)) @ rot(0, 35)) for x in np.linspace(-.48, .48, 7) for z in (-.24, 0, .24) for a in np.arange(6) * 1.05), M()), 'lettuce', 60)
def butt(Y): Y.turn([(0, 0), (0, .24), (.03, .255), (.14, .275), (.16, .285), (.19, .275), (.44, .30), (.46, .31), (.49, .30), (.78, .285), (.80, .295), (.83, .285), (.90, .27), (.92, .28), (.95, .28), (.955, .265), (.90, .255)], (0, .30, 0), (0, 1, 0), 'PLASTIC:.022,.050,.030', 44); Y.turn([(0, .256), (.002, 0)], (0, 1.19, 0), (0, 1, 0), 'GLOSS:.03,.035,.03', 40); [Y.mesh(bit(.215, .10, .44, .006, CON).at((s * .13, .05 + .10 * k, 0), rot(1, 90 * (k % 2)) if False else None), 'block') for s in (1, -1) for k in range(3)]; put(Y, lathe([(0, .016), (.05, .016), (.05, .011), (.09, .011), (.09, 0)], 14, 1, 'METAL:.35,.25,.08').at((0, .42, .26), rot(0, 90)) + curve([(0, .42, .34), (0, .41, .37), (0, .37, .375)], .010, 'METAL:.35,.25,.08', 8, 8) + bit(.05, .012, .012, .003, 'PAINT:.40,.03,.02').at((0, .445, .315))); put(Y, curve([(.0, 1.95, -.34), (.0, 1.5, -.33), (.0, 1.34, -.20), (.0, 1.26, -.08)], .032, 'PLASTIC:.022,.022,.024', 12, 12), 'downpipe')
def glass(Y):
    """an eight by six, mostly its own glass, tomatoes in it"""
    w, l, e, rdg = .95, 1.25, 1.42, 2.08; A_ = 'METAL:.44,.45,.45'; f = M(); Y.box((-w - .06, 0, -l - .06), (w + .06, .06, l + .06), CON, .01); b = lambda p, q, r=.013: rod(p, q, r, A_, 5); Y.box((-w + .06, .06, -l + .1), (w - .06, .075, l - .1), 'SOIL', 0)
    for z in np.linspace(-l, l, 5): f = f + b((-w, .06, z), (-w, e, z)) + b((w, .06, z), (w, e, z)) + b((-w, e, z), (0, rdg, z)) + b((w, e, z), (0, rdg, z))
    for x, y in ((-w, .07), (w, .07), (-w, e), (w, e), (0, rdg)): f = f + b((x, y, -l), (x, y, l), .018)
    for s in (1, -1): f = f + b((-w, .07, s * l), (w, .07, s * l), .018) + b((-w, e, s * l), (w, e, s * l)) + sum((b((x, .06, s * l), (x, e + (rdg - e) * (1 - abs(x) / w), s * l)) for x in (-.32, .32)), M())
    put(Y, f, 'frame'); pane = lambda *q: Y.mesh(M(list(q), [(0, 1, 2, 3)], 'GLASS'), 'pane', fix=False); Z = np.linspace(-l, l, 5)
    for i, (a, c) in enumerate(zip(Z, Z[1:])):
        for s in (1, -1): (s > 0 and i == 2) or pane((s * w, .07, a), (s * w, .07, c), (s * w, e, c), (s * w, e, a)); pane((s * w, e, a), (s * w, e, c), (0, rdg, c), (0, rdg, a))
    for s in (1, -1):
        for x0, x1 in ((-w, -.32), (.32, w)) + (((-.32, .32),) if s < 0 else ()): hy = lambda x: e + (rdg - e) * (1 - abs(x) / w); pane((x0, .07, s * l), (x1, .07, s * l), (x1, hy(x1), s * l), (x0, hy(x0), s * l))
    Y.box((w - .004, .30, Z[2] + .02), (w + .006, 1.38, Z[3] - .02), 'PLY', .002); rr = np.random.default_rng(3); leaf = M(); put(Y, b((.34, .07, l + .01), (.34, 1.78, l + .55), .014) + b((.34, .08, l + .55), (.34, 1.76, l + .55)) + b((.34, .08, l), (.34, .08, l + .55)) + b((.34, 1.76, l), (.34, 1.76, l + .55)) + b((.34, .95, l), (.34, .95, l + .55)), 'door')
    for s in (1, -1):
        for z in np.linspace(-l + .25, l - .35, 5):
            x = s * (w - .30); leaf = leaf + rod((x, .07, z), (x, 1.35, z), .006, 'POLY:.36,.27,.11', 5)
            for k in range(26): y = rr.uniform(.18, 1.32); r = rr.uniform(.05, .09); leaf = leaf + blade([(0, 0), (r * .7, r * .6), (r * .5, r * 1.5), (0, r * 2.1), (-r * .5, r * 1.5), (-r * .7, r * .6)], .001, 'PAINT:%.3f,%.3f,.02' % (rr.uniform(.035, .07), rr.uniform(.11, .18))).at((x + rr.normal() * .07, y, z + rr.normal() * .07), rot(1, rr.uniform(0, 360)) @ rot(0, rr.uniform(35, 120)))
            for k in range(7): leaf = leaf + lathe([(-.03, 0), (-.02, .024), (0, .032), (.02, .024), (.03, 0)], 10, 1, 'GLOSS:.50,.03,.015' if rr.random() < .6 else 'GLOSS:.25,.26,.03').at((x + rr.normal() * .06, rr.uniform(.3, 1.1), z + rr.normal() * .07))
    put(Y, leaf, 'tomatoes', 60)
def compost(Y):
    """pallets wired into three sides of a box, and what goes in"""
    for (x, z, a) in ((0, -.55, 0), (-.58, .0, 90), (.58, .0, 90)):
        for s in (-.055, .055): [Y.mesh(bit(1.10, .095, .018, .003, GRX if a == 0 else GRZ).at((0, .10 + .145 * i, s)).at((x, 0, z), rot(1, a)), 'slat') for i in range(7)]
        [Y.mesh(bit(.09, 1.02, .09, .005, GRY).at((q, .52, 0)).at((x, 0, z), rot(1, a)), 'stump') for q in (-.50, 0, .50)]
    rr = np.random.default_rng(6); o = [(a * .48, b * .46) for a, b in sq(1, 1, .5, 26)]; Y.mesh(loft([[(x * k + rr.normal() * .012, y + rr.normal() * .018, z * k + rr.normal() * .012) for x, z in o] for y, k in ((0, 1), (.30, 1), (.44, .93), (.53, .78), (.59, .55), (.615, .28), (.62, .05))], 'SOIL').out(), 'heap', fix=False, sharp=70); put(Y, sum((bit(rr.uniform(.03, .09), .004, rr.uniform(.02, .05), .001, c).at((rr.uniform(-.34, .34), .60 + rr.uniform(-.03, .07), rr.uniform(-.3, .3)), rot(1, rr.uniform(0, 180)) @ rot(0, rr.uniform(-35, 35))) for c in ('PAINT:.10,.16,.03', 'PAINT:.30,.16,.04', 'PAINT:.07,.13,.02', 'PAINT:.42,.38,.28') for _ in range(13)), M()), 'scraps'); put(Y, rod((.28, .62, .1), (.42, 1.62, .42), .016, 'WOODY:.36,.25,.13', 10) + sum((rod((.28 + dx, .64, .1), (.25 + dx * 1.2, .34, .02), .006, 'METAL:.20,.20,.20', 6) for dx in (-.07, -.023, .023, .07)), M()) + rod((.20, .64, .1), (.36, .64, .1), .009, 'METAL:.20,.20,.20', 6), 'fork')
MAKES = {'cp_pay': pay, 'cp_tariff': tariff, 'cp_height': height, 'cp_bank_a': bank('PAINT:.018,.10,.045', 'GREEN GLASS'), 'cp_bank_b': bank('PAINT:.16,.065,.018', 'BROWN GLASS'), 'cp_bank_c': bank('PAINT:.02,.07,.20', 'CLOTHES'), 'cp_lockup_a': lockup('PAINT:.02,.085,.055'), 'cp_lockup_b': lockup('PAINT:.19,.035,.028', 1), 'cp_lockup_c': lockup('PAINT:.028,.075,.18', 2), 'cp_lockup_d': lockup('PAINT:.42,.41,.37', 3), 'cp_cage': cage, 'al_canes': canes, 'al_frame': frame, 'al_butt': butt, 'al_glass': glass, 'al_compost': compost}
