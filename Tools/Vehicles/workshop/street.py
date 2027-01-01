"""The things that stand about outside houses and yards, made again so they're as good as the digger (Leeko, 1 January 2027: "the change must affect ... anything thats to do with the world"). Each takes the place of one of the
library's (World/renewed.txt: old id, new id) at the same size and the same way round: front +z. Measured off the real ones: a 240 litre wheelie bin is 580 x 740 x 1070, a 1100 litre trade bin 1370 x 1115 x 1370 with its lid,
a four-arm rotary airer 2.7 m corner to corner, a UK standard pallet 1200 x 1000, an eight-seat A-frame picnic bench with 38 mm boards."""
from garden import *
GN, GY = 'POLY:.035,.115,.050', 'POLY:.050,.075,.110'; PINEX, PINEY, PINEZ = 'WOODX:.33,.235,.140', 'WOODY:.33,.235,.140', 'WOODZ:.33,.235,.140'
def shell(rings, n=36, m=GN): return loft([[(x + cx, y, z + cz) for x, z in sq(a, b, r, n)] for y, a, b, r, cx, cz in rings], m)
def wheelie(col, lid, tag):
    def go(Y):
        put(Y, shell([(.055, .205, .215, .25, 0, .03), (.075, .222, .232, .22, 0, .03), (.30, .234, .262, .20, 0, .022), (.70, .254, .300, .18, 0, .006), (.925, .266, .322, .17, 0, -.002), (.932, .286, .344, .16, 0, 0), (.985, .290, .348, .16, 0, 0), (.990, .280, .338, .16, 0, 0), (.975, .262, .318, .17, 0, 0)], 48, col), 'tub', 38)
        # what's moulded into it: two flutes down each side, the comb the lorry lifts it by, the lettering
        for s in (1, -1): put(Y, sum((loft([[(s * (.232 + .046 * (y - .14) / .78 + d), y, z * (1 + .34 * (y - .14) / .78) + w) for d, w in ((-.010, -.020), (.007, -.013), (.007, .013), (-.010, .020))] for y in np.linspace(.14, .88, 6)], col) for z in (-.095, .125)), M()), 'flute', 30)
        put(Y, bit(.44, .030, .055, .010, col).at((0, .905, .345)) + sum((bit(.012, .075, .050, .004, col).at((x, .872, .340)) for x in np.linspace(-.20, .20, 7)), M()), 'comb', 35)
        txt(Y, tag, (0, .66, .3135), .045, col, .004); txt(Y, 'NO HOT ASHES', (0, .60, .3075), .017, col, .003)
        # the axle, the wheels, the foot you tip it with
        put(Y, rod((-.255, .100, -.265), (.255, .100, -.265), .011, 'GALV', 14) + sum((bit(.05, .16, .09, .014, col).at((s * .175, .125, -.235)) for s in (1, -1)), M()), 'axle', 35)
        for s in (1, -1): Y.turn([(-.024, 0), (-.024, .060), (-.018, .072), (-.024, .078), (-.024, .094), (-.016, .101), (.016, .101), (.024, .094), (.024, .078), (.014, .072), (.018, .030), (.030, .026), (.032, 0)], (s * .262, .101, -.265), (s, 0, 0), 'RUBBER:.030,.030,.031', 32, 'wheel'); put(Y, sum((bit(.006, .044, .010, .002, 'RUBBER:.040,.040,.041').at((s * .281, .101, -.265) + rot(0, a) @ np.array((0, .048, 0)), rot(0, a)) for a in range(0, 360, 60)), M()))
        # the lid, its lip, its hinge and the bar
        L = lid; put(Y, loft([[(x, y + h * (1 - (x / a) ** 2) * .0 + .012 * (1 - min(1, abs(z - cz) / b)), z + cz) for x, z in sq(a, b, .18, 48)] for y, a, b, cz, h in ((.978, .300, .366, .012, 0), (.972, .306, .372, .012, 0), (.992, .307, .373, .012, 0), (1.020, .292, .356, .010, 0), (1.040, .245, .300, .004, 0), (1.050, .130, .170, 0, 0))], L), 'lid', 42)
        put(Y, bit(.20, .018, .045, .007, L).at((0, .990, .388)) + sum((bit(.026, .013, .46, .005, L).at((x, 1.041, .0)) for x in (-.125, .125)), M()), 'lip', 35)
        put(Y, rod((-.225, .965, -.395), (.225, .965, -.395), .0135, col, 16) + sum((bit(.030, .050, .085, .009, col).at((x, .965, -.365)) for x in (-.215, 0, .215)), M()) + sum((bit(.040, .040, .075, .012, L).at((x, .990, -.368)) for x in (-.108, .108)), M()), 'bar', 35)
    return go
def dress_(rr, w, h, c, kind, seed):
    """one thing hung over a line: it drops, it's creased where it's pegged, it swings a bit. Hangs from y = 0 across x."""
    nx, ny = 15, 15; P = np.zeros((ny, nx, 3)); ph = rr.uniform(0, 6, 3)
    for j in range(ny):
        v = j / (ny - 1)
        for i in range(nx):
            u = i / (nx - 1) * 2 - 1; half = w / 2
            if kind == 'shirt': half = w / 2 * (1.55 if v > .70 else 1)   # upside down: the sleeves at the bottom
            if kind == 'skirt': half = w / 2 * (.7 + .5 * v)
            sag = .018 * (1 - (2 * abs(u) - 1) ** 2) * (1 - v); P[j, i] = (u * half, -h * v - sag - (.05 * (abs(u) > .66) if kind == 'shirt' and v > .9 else 0), (.012 + .035 * v) * math.sin(u * 5 + ph[0] + v * 1.2) + .016 * v * math.sin(u * 11 + ph[1]) + .05 * v * v * math.sin(ph[2]))
    if kind == 'legs':
        o = M()
        for s in (1, -1): Q = P.copy(); Q[..., 0] = s * w / 4 * (1.05 - .25 * np.linspace(0, 1, ny)[:, None]) + P[..., 0] * .46 * (1 - .25 * np.linspace(0, 1, ny)[:, None]); o = o + cloth(Q, c)
        return o
    return cloth(P, c)
def cloth(P, c): return sheet(P - [0, 0, .004], c) + sheet(P + [0, 0, .004], c).flip()
CL = ['PADDING:.42,.41,.38', 'PADDING:.035,.055,.13', 'PADDING:.26,.030,.035', 'PADDING:.045,.045,.05', 'PADDING:.16,.24,.30', 'PADDING:.30,.27,.20', 'PADDING:.07,.15,.10', 'PADDING:.36,.20,.22']
def peg(p, a, c): R = rot(1, a); return bit(.008, .060, .005, .002, c).at(V(*p) + R @ V(0, .012, .006), R) + bit(.008, .060, .005, .002, c).at(V(*p) + R @ V(0, .012, -.006), R)
def airer4(span, wash, seed, H=1.52):
    """the rotary airer: a pole in a ground socket, four arms braced off a collar, the line wound round them (TownGardens hangs the washing at .463 and .731 of the way out)"""
    def go(Y):
        rr = np.random.default_rng(seed); al = 'METAL:.60,.61,.61'; gr = 'POLY:.045,.105,.085'; r = span / 2; tip = 1.90; hub = H
        put(Y, lathe([(0, .0), (0, .045), (.02, .048), (.05, .030), (.07, .030), (.072, 0)], 20, 1, 'POLY:.03,.03,.03'), 'socket'); put(Y, lathe([(.05, .0185), (1.02, .0185), (1.025, .0225), (1.05, .0225), (1.055, .0165), (tip - .03, .0165), (tip - .028, 0)], 20, 1, al), 'pole'); put(Y, lathe([(hub - .05, .030), (hub - .045, .042), (hub + .03, .044), (hub + .035, .030)], 20, 1, gr) + lathe([(1.62, .028), (1.625, .034), (1.66, .034), (1.665, .028)], 18, 1, gr) + lathe([(tip - .05, .024), (tip - .045, .032), (tip - .005, .030), (tip, .010), (tip, 0)], 18, 1, gr), 'collars')
        put(Y, bit(.075, .022, .018, .006, gr).at((.045, 1.03, 0), rot(2, 20)), 'lever'); ends = []; A = [0, 90, 180, 270]
        for a in A:
            R = rot(1, a); e = R @ V(r, tip - .02, 0); s0 = R @ V(.040, hub, 0); m = bar([s0, e], .0105, al, 4, 10); k = R @ V(r * .46, hub + (tip - .02 - hub) * .46, 0); m = m + bar([R @ V(.032, 1.645 + .10, 0), k], .0065, al, 4, 8); put(Y, m, 'arm', 40); put(Y, lathe([(-.03, 0), (-.03, .0135), (.014, .0135), (.02, .008), (.02, 0)], 12, 1, gr).at(e, R) + bit(.020, .030, .026, .005, gr).at(k, R), 'caps'); ends.append((s0, e))
        ts = [.20, .33, .463, .597, .731, .865, .985]; m = M(); runs = []
        for t in ts:
            q = [a + (b - a) * t + V(0, .016, 0) for a, b in ends]
            for i in range(4): p0, p1 = q[i], q[(i + 1) % 4]; L = np.linalg.norm(p1 - p0); m = m + curve([p0, (p0 + p1) / 2 - V(0, .010 + .012 * L * wash, 0), p1], .0021, 'POLY:.10,.24,.30', 10, 5); runs.append((p0, p1, t))
        put(Y, m, 'line', 60)
        if not wash: return
        outs = [q for q in runs if q[2] > .6]; rr.shuffle(outs); cl = M(); pg = M(); n = 0
        for p0, p1, t in outs:
            L = np.linalg.norm(p1 - p0); d = (p1 - p0) / L; a = -math.degrees(math.atan2(d[2], d[0])); u = .10 + rr.uniform(0, .12)
            while u < L - .30 and n < wash:
                kind = ['towel', 'shirt', 'legs', 'towel', 'shirt', 'skirt'][rr.integers(6)]; w = {'towel': rr.uniform(.36, .58), 'shirt': rr.uniform(.34, .46), 'legs': .36, 'skirt': .32}[kind]; h = {'towel': rr.uniform(.5, .85), 'shirt': rr.uniform(.50, .68), 'legs': rr.uniform(.72, .95), 'skirt': .5}[kind]
                if u + w > L - .06: break
                c = p0 + d * (u + w / 2) - V(0, .012 + .010 * L, 0); cl = cl + dress_(rr, w, h, CL[rr.integers(len(CL))], kind, n).at(c, rot(1, a)); [pg := pg + peg(c + d * s * (w / 2 - .03) + V(0, .004, 0), a, ['WOODY:.45,.33,.18', 'POLY:.30,.05,.05', 'POLY:.05,.12,.30'][rr.integers(3)]) for s in (1, -1)]; u += w + rr.uniform(.05, .28); n += 1
        put(Y, cl, 'washing', 70); put(Y, pg, 'pegs')
    return go
def board(Y, a, b, t=.038, w=.145, m=None, seed=0, name='board'):
    """a sawn board from a to b, flat side up, its edges gone and its ends weathered"""
    a, b = V(*a), V(*b); d = b - a; L = np.linalg.norm(d); d /= L; R = np.array([d, V(0, 1, 0) if abs(d[1]) < .5 else V(0, 0, 1), np.cross(d, V(0, 1, 0) if abs(d[1]) < .5 else V(0, 0, 1))]).T; R[:, 1] = np.cross(R[:, 2], R[:, 0]); put(Y, block(L / 2, t / 2, w / 2, .006, m).at((a + b) / 2, R), name, 40)
def picnic(Y):
    """the one in every back garden and every beer garden: A frames, three boards a seat, bolts through"""
    rr = np.random.default_rng(3); C = [(.300, .205, .120), (.275, .195, .120), (.325, .225, .135), (.285, .215, .145)]; X_ = lambda i: 'WOODX:%.3f,%.3f,%.3f' % C[i % 4]; PZ = 'WOODZ:.27,.185,.110'; PY = 'WOODY:.27,.185,.110'
    for i, z in enumerate(np.linspace(-.30, .30, 5)): board(Y, (-.90 + rr.normal() * .004, .735, z), (.90 + rr.normal() * .004, .735, z), .036, .138, X_(i))
    for s in (1, -1): [board(Y, (-.90 + rr.normal() * .004, .445, s * (.545 + .152 * k)), (.90, .445, s * (.545 + .152 * k)), .036, .140, X_(i + k + 1)) for k in range(2)]
    for x in (-.62, .62):
        put(Y, block(.019, .045, .345, .004, PZ).at((x, .672, 0)) + block(.019, .0475, .735, .004, PZ).at((x - .039 * np.sign(x), .380, 0)), 'rail', 40)
        for s in (1, -1): a, b = V(x, 0, s * .60), V(x, .690, s * .235); d = b - a; L = np.linalg.norm(d); ang = math.degrees(math.atan2(-s * (.60 - .235) * 1, .690)); put(Y, block(.019, L / 2, .0475, .004, PY).at((a + b) / 2, rot(0, math.degrees(math.atan2(b[2] - a[2], b[1] - a[1])))), 'leg', 40); Y.turn([(0, .013), (.004, .013), (.008, .008), (.009, 0)], (x + .0195 * np.sign(x), .380, s * .405), (np.sign(x), 0, 0), 'GALV', 10); Y.turn([(0, .013), (.004, .013), (.008, .008), (.009, 0)], (x + .0195 * np.sign(x), .665, s * .25), (np.sign(x), 0, 0), 'GALV', 10)
        a, b = V(x * .97, .645, 0), V(x * .20, .700, 0); board(Y, (x * .95, .400, 0), (x * .22, .700, 0), .038, .070, 'WOODX:.27,.185,.110', name='brace')
    put(Y, sum((lathe([(0, .0042), (.001, .0042), (.0012, 0)], 8, 1, 'METAL:.20,.19,.18').at((x + dx, .7535, z), rot(2, 90)) for x in (-.62, .62) for dx in (-.0, ) for z in np.linspace(-.30, .30, 5)), M()), 'screws')
def pallet_(Y):
    """a UK pallet that's been round the houses: one board split, one gone dark, a stencil nobody reads"""
    rr = np.random.default_rng(9); T = [(.30, .235, .155), (.24, .20, .145), (.33, .255, .165), (.205, .175, .130)]; W3 = lambda ax, i: 'WOOD%s:%.3f,%.3f,%.3f' % ((ax,) + T[i % 4])
    for z in (-.49, 0, .49): [put(Y, block(.0485, .045, .050, .004, W3('X', i)).at((x, .063, z * .92)), 'block', 40) for i, x in enumerate((-.55, 0, .55))]
    for i, z in enumerate((-.48, 0, .48)): put(Y, block(.60, .009, .050, .003, W3('X', i + 1)).at((0, .009, z * .94)), 'base', 40)
    for i, x in enumerate((-.55, 0, .55)): put(Y, block(.049, .010, .50, .003, W3('Z', i + 2)).at((x, .118, 0)), 'stringer', 40)
    for i, z in enumerate(np.linspace(-.452, .452, 7)):
        gone = i == 4; L = .60 if not gone else .33; put(Y, block(L, .0095, .048, .003, W3('X', int(rr.integers(4)))).at((0 if not gone else -.27, .1375 + rr.normal() * .0006, z), rot(1, rr.normal() * .5)), 'deck', 40)
        put(Y, sum((lathe([(0, .0042), (.0008, .0042), (.001, 0)], 7, 1, 'METAL:.13,.085,.06').at((x + dx, .1472, z + dz), rot(2, 90)) for x in (-.55, 0, .55) for dx, dz in ((-.022, .020), (.022, -.018)) if not gone or x < .03), M()), 'nails')
    txt(Y, 'HT', (-.55, .063, .5105), .034, 'PAINT:.05,.03,.02', .0008)
def swing(Y):
    """the steel one off the catalogue: tube legs, a crossbar, chains, a flat seat and a toddler's bucket"""
    G = 'PAINT:.030,.105,.060'; top = 2.08; put(Y, rod((-1.30, top, 0), (1.30, top, 0), .0300, G, 20), 'bar'); [Y.turn([(0, .030), (.004, .033), (.016, .028), (.018, 0)], (s * 1.30, top, 0), (s, 0, 0), 'POLY:.02,.02,.02', 18) for s in (1, -1)]
    for s in (1, -1):
        for t in (1, -1): put(Y, bar([(s * 1.24, top + .004, t * .018), (s * 1.50, .035, t * .88)], .0255, G, 4, 16), 'leg', 40); put(Y, lathe([(0, .034), (.06, .034), (.064, .028)], 16, 1, 'POLY:.02,.02,.02').at((s * 1.504, 0, t * .893), np.array([V(0, 1, 0), V(1, 0, 0), V(0, 0, -1)]).T), 'foot')
        put(Y, bar([(s * 1.407, .76, -.577), (s * 1.407, .76, .577)], .0155, G, 4, 12) + bit(.09, .11, .15, .016, G).at((s * 1.245, top - .012, 0)), 'tie', 40); [Y.turn([(0, .012), (.005, .012), (.010, .007), (.011, 0)], (s * 1.292, top + dy, dz), (s, 0, 0), 'GALV', 6) for dy, dz in ((-.045, .05), (-.045, -.05), (.018, 0))]
    def chain(x, z, y0, y1):
        o = M(); n = int((y1 - y0) / .030); R2 = rot(1, 90)
        for i in range(n): y = y0 + (y1 - y0) * (i + .5) / n; q = curve([(.0085 * math.cos(a), .021 * math.sin(a), 0) for a in np.linspace(0, 2 * math.pi, 9)], .0026, 'GALV', 9, 4); o = o + q.at((x, y, z), R2 if i % 2 else None)
        return o
    for x, kid in ((-.58, 0), (.52, 1)):
        for s in (1, -1): put(Y, chain(x + s * .225, 0, .50 if not kid else .80, top - .065), 'chain', 80); put(Y, ring((x + s * .225, top - .048, 0), .020, .0045, 'GALV', 2, 14, 6) + bit(.030, .010, .075, .003, 'GALV').at((x + s * .225, top - .030, 0)), 'hanger')
        if not kid: put(Y, loft([[(x + .235 * u, .470 + .022 * u * u + dy, dz) for dz, dy in ((-.088, -.003), (-.080, .012), (.080, .012), (.088, -.003), (.080, -.013), (-.080, -.013))] for u in np.linspace(-1, 1, 11)], 'POLY:.34,.035,.025'), 'seat', 45); put(Y, sum((bit(.030, .034, .050, .006, 'GALV').at((x + s * .225, .495, 0)) for s in (1, -1)), M()))
        else:
            c = 'POLY:.42,.22,.012'; put(Y, loft([[(x + px * a, y, pz * b) for px, pz in sq(1, 1, .45, 28)] for y, a, b in ((.47, .10, .10), (.455, .135, .125), (.50, .165, .150), (.66, .182, .168), (.668, .190, .176), (.655, .174, .160), (.52, .150, .136), (.50, .12, .11))], c), 'bucket', 40); put(Y, rod((x - .20, .70, .13), (x + .20, .70, .13), .012, c, 12) + sum((bit(.022, .10, .034, .006, c).at((x + s * .195, .70, .05)) + bit(.018, .022, .11, .005, c).at((x + s * .200, .70, .085)) for s in (1, -1)), M()), 'guard', 40)
            put(Y, sum((bar([(x + s * .225, .81, 0), (x + s * .195, .745, 0)], .005, 'GALV', 4, 8) for s in (1, -1)), M()))
def kettle(c, seed):
    """a kettle barbecue that lives outside: enamel, a wire shelf, three legs, two wheels, last summer's fat down the front"""
    def go(Y):
        y = .62; Y.turn([(-.235, 0), (-.232, .06), (-.205, .145), (-.13, .245), (-.03, .283), (0, .285), (.004, .290), (.008, .285), (.006, .276), (-.03, .272), (-.12, .235)], (0, y, 0), (0, 1, 0), c, 44, 'bowl'); Y.turn([(.006, .281), (.004, .292), (.016, .293), (.030, .286), (.11, .245), (.175, .150), (.200, .060), (.204, 0)], (0, y, 0), (0, 1, 0), c, 44, 'lid')
        al = 'METAL:.48,.48,.47'; wd = 'WOODX:.11,.065,.035'; put(Y, rod((-.055, y + .262, 0), (.055, y + .262, 0), .013, wd, 14) + sum((rod((s * .045, y + .19, 0), (s * .045, y + .262, 0), .005, al, 8) for s in (1, -1)), M()), 'handle'); put(Y, lathe([(0, .034), (.003, .034), (.005, .028), (.005, 0)], 20, 1, al).at((.13, y + .150, .09), rot(2, 55)), 'damper')
        for s in (1, -1): put(Y, curve([(s * .283, y - .03, .06), (s * .345, y - .03, .05), (s * .345, y - .03, -.05), (s * .283, y - .03, -.06)], .006, al, 20, 8) + rod((s * .343, y - .03, -.045), (s * .343, y - .03, .045), .0115, wd.replace('X', 'Z', 1).replace('WOODZ', 'WOODZ'), 12), 'side handle')
        feet = [(.27, .22), (-.27, .22), (0, -.30)]; m = M()
        for i, (fx, fz) in enumerate(feet): m = m + bar([(fx * .48, y - .155, fz * .48), (fx, .012 if i == 2 else .085, fz)], .0105, al, 4, 12)
        put(Y, m, 'legs', 40); put(Y, rod((-.31, .085, .22), (.31, .085, .22), .005, al, 8)); [Y.turn([(-.016, 0), (-.016, .05), (-.010, .060), (-.018, .068), (-.016, .082), (.016, .082), (.018, .068), (.010, .060), (.014, .020), (.018, 0)], (s * .305, .085, .22), (s, 0, 0), 'PLASTIC:.030,.030,.031', 28, 'wheel') for s in (1, -1)]; Y.turn([(0, 0), (0, .016), (.02, .018), (.03, .012)], (0, 0, -.30), (0, 1, 0), 'PLASTIC:.03,.03,.03', 14)
        put(Y, ring((0, .245, 0), .185, .004, al, 1, 40, 6) + sum((rod((x, .245, -math.sqrt(.185 ** 2 - x * x)), (x, .245, math.sqrt(.185 ** 2 - x * x)), .0022, al, 5) for x in np.linspace(-.15, .15, 9)), M()), 'shelf'); Y.turn([(0, 0), (0, .100), (.004, .112), (.016, .116), (.014, .108), (.004, .098)], (0, .385, 0), (0, 1, 0), al, 30); put(Y, sum((rod((.10 * math.cos(a), .39, .10 * math.sin(a)), (.13 * math.cos(a), .47, .13 * math.sin(a)), .003, al, 6) for a in (.5, 2.6, 4.7)), M()))
    return go
def grit(Y):
    """the council's grit bin: a moulded tub with a sloped lid, GRIT on the front, a stone in the lid so it never quite shuts"""
    c = 'POLY:.46,.30,.020'; put(Y, loft([[(x, y, z + cz) for x, z in sq(a, b, .14, 44)] for y, a, b, cz in ((0, .40, .24, 0), (.02, .425, .262, 0), (.30, .455, .285, 0), (.58, .485, .308, 0), (.585, .505, .328, 0), (.625, .508, .330, 0), (.630, .490, .312, 0))], c), 'tub', 40)
    for s in (1, -1): put(Y, sum((loft([[(x + dx, y, s * (.262 + .046 * y / .58 + d)) for dx, d in ((-.035, -.012), (-.024, .012), (.024, .012), (.035, -.012))] for y in np.linspace(.05, .55, 4)], c) for x in (-.33, .33)), M()), 'rib', 30)
    put(Y, loft([[(x, y + .135 * (.5 - (z / b) * .5), z) for x, z in sq(a, b, .14, 44)] for y, a, b in ((.628, .515, .340), (.622, .522, .347), (.655, .522, .347), (.685, .490, .315), (.697, .40, .24))], c), 'lid', 40); put(Y, sum((bit(.05, .016, .50, .006, c).at((x, .762, 0), rot(0, 11.2)) for x in (-.27, 0, .27)), M()), 'lid rib', 30)
    put(Y, bit(.16, .028, .035, .009, c).at((0, .640, .352)), 'pull'); txt(Y, 'GRIT', (0, .33, .2885), .135, 'PAINT:.030,.030,.032', .003); txt(Y, 'FOR USE ON PUBLIC ROADS AND PATHS', (0, .225, .2815), .020, 'PAINT:.030,.030,.032', .002); put(Y, sum((bit(.06, .035, .05, .010, c).at((x, .775, -.345)) for x in (-.33, .33)), M()), 'hinge')
def tradebin(col, lid):
    def go(Y):
        """eleven hundred litres on four castors, for a shop's back lane"""
        put(Y, loft([[(x, y, z) for x, z in sq(a, b, .12, 52)] for y, a, b in ((.235, .50, .36), (.25, .545, .405), (.60, .585, .445), (1.10, .625, .490), (1.105, .665, .525), (1.165, .668, .528), (1.170, .640, .500), (1.10, .612, .476))], col), 'tub', 40)
        for s in (1, -1):
            put(Y, sum((loft([[(x + dx, y, s * (.405 + .085 * (y - .25) / .85 + d)) for dx, d in ((-.045, -.012), (-.030, .018), (.030, .018), (.045, -.012))] for y in np.linspace(.30, 1.06, 5)], col) for x in (-.44, -.15, .15, .44)), M()), 'rib', 30); put(Y, sum((loft([[(s * (.545 + .080 * (y - .25) / .85 + d), y, z + dz) for dz, d in ((-.04, -.012), (-.028, .016), (.028, .016), (.04, -.012))] for y in np.linspace(.30, 1.06, 5)], col) for z in (-.24, .24)), M()), 'rib', 30)
            Y.turn([(-.02, .030), (-.02, .046), (.0, .050), (.065, .027), (.085, .027), (.088, .034), (.100, .034), (.102, 0)], (s * .655, .99, 0), (s, 0, 0), 'GALV', 24, 'trunnion'); put(Y, rod((s * .70, 1.075, -.30), (s * .70, 1.075, .30), .013, 'GALV', 14) + sum((bar([(s * .655, 1.10, z), (s * .70, 1.075, z)], .010, 'GALV', 4, 10) for z in (-.28, .28)), M()), 'grab')
            for t in (1, -1): Y.turn([(-.022, 0), (-.022, .070), (-.028, .080), (-.022, .097), (.022, .097), (.028, .080), (.022, .070), (.022, 0)], (s * .43, .099, t * .29), (1, 0, 0), 'RUBBER:.030,.030,.031', 30, 'castor'); put(Y, sum((bit(.006, .15, .07, .003, 'GALV').at((s * .43 + k * .034, .155, t * .29)) for k in (1, -1)), M()) + bit(.10, .012, .10, .003, 'GALV').at((s * .43, .232, t * .29)), 'fork')
        for s in (1, -1): put(Y, loft([[(s * .322 + x, y + .080 * (1 - ((z - .0) / .56) ** 2), z) for x, z in sq(a, b, .12, 40)] for y, a, b in ((1.168, .318, .535), (1.164, .322, .545), (1.188, .322, .545), (1.205, .300, .520), (1.212, .20, .40))], lid), 'lid', 42); put(Y, bit(.18, .022, .030, .008, lid).at((s * .322, 1.185, .552)), 'lip')
        put(Y, rod((-.60, 1.195, -.545), (.60, 1.195, -.545), .012, 'GALV', 12) + sum((bit(.05, .045, .06, .010, lid).at((x, 1.195, -.535)) for x in (-.5, -.15, .15, .5)), M()), 'hinge'); txt(Y, 'TRADE WASTE', (0, .80, .4805), .085, 'PAINT:.55,.55,.52', .002); txt(Y, 'KNACKER & SONS, BRACK', (0, .715, .472), .036, 'PAINT:.55,.55,.52', .002)
    return go
# ------------------------------------------------------------------------------------------------------------ the street and the park
def bench(Y):
    """the council's: cast ends with a bit of scroll to them, seven slats, a plate to somebody who liked the view"""
    I = 'CAST:.022,.030,.026'; rr = np.random.default_rng(6)
    for s in (1, -1):
        x = s * .66; L = lambda pts, r: curve([(x, y, z) for y, z in pts], r, I, 8, 20)
        put(Y, L([(.0, .30), (.06, .285), (.22, .25), (.38, .27), (.43, .29)], .019) + L([(0, -.36), (.06, -.34), (.22, -.24), (.40, -.20), (.60, -.25), (.80, -.315), (.915, -.345)], .019) + L([(.395, -.20), (.385, 0), (.405, .24), (.43, .29)], .018) + L([(.43, .285), (.55, .30), (.64, .27), (.665, .18), (.655, .02), (.64, -.16), (.63, -.25)], .0165) + L([(.16, -.27), (.25, -.12), (.27, .05), (.20, .25)], .012) + ring((x, .305, .02), .060, .009, I, 0, 24, 8) + ring((x, .305, .155), .042, .008, I, 0, 20, 8) + ring((x, .305, -.115), .042, .008, I, 0, 20, 8) + ring((x, .535, .02), .055, .009, I, 0, 24, 8), 'end', 45)
        put(Y, sum((bit(.075, .018, .11, .006, I).at((x, .009, z)) for z in (.30, -.36)), M()), 'foot')
    C = [(.24, .155, .085), (.27, .18, .10), (.215, .14, .08), (.255, .17, .10)]
    for k, z in enumerate((.245, .155, .065, -.025, -.115)): board(Y, (-.80, .425 - .012 * abs(k - 2) * .6, z), (.80, .425 - .012 * abs(k - 2) * .6, z), .030, .075, 'WOODX:%.3f,%.3f,%.3f' % C[k % 4])
    for k, (y, z) in enumerate(((.55, -.215), (.675, -.250), (.80, -.290))): put(Y, block(.80, .046, .014, .005, 'WOODX:%.3f,%.3f,%.3f' % C[(k + 1) % 4]).at((0, y, z), rot(0, -17)), 'back', 40)
    put(Y, bit(.15, .035, .002, .0006, 'METAL:.55,.42,.16').at((0, .8025, -.2745), rot(0, -17)), 'plate')
def roundbin(Y):
    """the town's own litter bin: ribbed black, a gold band, a hood so it doesn't fill with rain"""
    c = 'GLOSS:.018,.019,.021'; g = 'PAINT:.42,.30,.07'; Y.turn([(0, 0), (0, .235), (.03, .250), (.05, .242), (.70, .255), (.715, .268), (.74, .268), (.755, .255), (.755, .235), (.60, .225), (.60, 0)], (0, 0, 0), (0, 1, 0), c, 44, 'drum'); put(Y, sum((bit(.016, .60, .014, .004, c).at((.2525 * math.cos(a), .375, .2525 * math.sin(a)), rot(1, 90 - math.degrees(a))) for a in np.arange(24) * math.pi / 12), M()), 'rib'); put(Y, lathe([(.630, .2625), (.632, .2665), (.668, .2675), (.670, .2635)], 44, 1, g) + lathe([(.095, .2585), (.097, .2625), (.115, .263), (.117, .259)], 44, 1, g), 'band')
    Y.turn([(.90, .262), (.895, .275), (.915, .278), (.945, .262), (.985, .20), (1.005, .10), (1.01, 0)], (0, 0, 0), (0, 1, 0), c, 44, 'hood'); put(Y, sum((bit(.030, .17, .018, .005, c).at((.246 * math.cos(a), .825, .246 * math.sin(a)), rot(1, 90 - math.degrees(a))) for a in np.arange(4) * math.pi / 2 + math.pi / 4), M()), 'post'); txt(Y, 'LITTER', (0, .46, .2625), .066, g, .004)
def squarebin(Y):
    c = 'POLY:.020,.070,.040'; put(Y, loft([[(x, y, z) for x, z in sq(a, b, .25, 40)] for y, a, b in ((0, .185, .185), (.03, .200, .200), (.60, .218, .218), (.605, .228, .228), (.64, .228, .228))], c) , 'tub', 40); put(Y, loft([[(x, y, z) for x, z in sq(a, b, .25, 40)] for y, a, b in ((.86, .224, .224), (.855, .230, .230), (.90, .230, .230), (.955, .175, .175), (.99, .08, .08), (.995, .01, .01))], c), 'hood', 40)
    for s in (1, -1): put(Y, sum((bit(.05, .25, .022, .006, c).at((t * .185, .745, s * .208)) for t in (1, -1)), M()) + bit(.022, .25, .40, .006, c).at((s * .213, .745, 0)), 'post')
    put(Y, loft([[(x, y, z) for x, z in sq(.19, .19, .25, 30)] for y in (.50, .505)], 'POLY:.01,.01,.01'), 'dark'); txt(Y, 'LITTER', (0, .48, .2155), .052, 'PAINT:.60,.58,.50', .002); txt(Y, 'BRACK COUNCIL', (0, .42, .2135), .021, 'PAINT:.60,.58,.50', .002)
def dogbin(Y):
    c = 'POLY:.30,.020,.018'; Y.box((-.03, 0, -.10), (.03, .98, -.04), 'GALV', .006); put(Y, loft([[(x, y, z + .05) for x, z in sq(a, b, .25, 36)] for y, a, b in ((.46, .165, .125), (.475, .180, .140), (.93, .195, .155), (.935, .205, .165), (.96, .205, .165))], c), 'tub', 40); put(Y, loft([[(x, y + (.05 - z * .30), z + .05) for x, z in sq(a, b, .25, 36)] for y, a, b in ((.955, .206, .166), (.95, .212, .172), (.975, .212, .172), (1.02, .16, .12))], c), 'lid', 40); put(Y, bit(.10, .02, .04, .006, c).at((0, .955, .235)), 'pull'); txt(Y, 'DOG WASTE', (0, .78, .2015), .045, 'PAINT:.70,.69,.64', .002); txt(Y, 'BAG IT, BIN IT, MAN', (0, .71, .199), .020, 'PAINT:.70,.69,.64', .002)
def cabinet_(Y):
    """the broadband box on the corner, with its vents, its lock and its bad back"""
    c = 'PAINT:.055,.085,.060'; Y.box((-.30, 0, -.22), (.30, .07, .22), 'CONCRETE:.34,.33,.30', .012); Y.box((-.275, .07, -.195), (.275, 1.24, .19), c, .012); Y.box((-.295, 1.23, -.215), (.295, 1.275, .215), c, .014); [Y.plate(box2(a, .12, b, 1.20, .008), .188, .202, c, .004, 'xy') for a, b in ((-.262, -.003), (.003, .262))]
    put(Y, sum((bit(.17, .007, .012, .002, c).at((x, y, .2045), rot(0, 35)) for x in (-.132, .132) for y in [*np.arange(.20, .36, .019), *np.arange(1.00, 1.16, .019)]), M()), 'vents'); [Y.turn([(0, .016), (.004, .016), (.007, .012), (.007, 0)], (x, .68, .202), (0, 0, 1), 'METAL', 18) for x in (-.035, .035)]; put(Y, sum((rod((s * .2665, y - .03, .195), (s * .2665, y + .03, .195), .007, 'GALV', 8) for s in (1, -1) for y in (.25, 1.05)), M())); Y.box((-.20, .82, .2015), (-.07, .88, .2035), 'POLY:.60,.44,.02', .0005)
def drum_(x=0, z=0, y=0, c='PAINT:.030,.085,.20'): return (lathe([(0, 0), (0, .275), (.006, .290), (.018, .290), (.022, .284), (.285, .284), (.292, .295), (.300, .295), (.307, .284), (.570, .284), (.577, .295), (.585, .295), (.592, .284), (.858, .284), (.862, .291), (.876, .291), (.880, .280), (.868, .276), (.864, 0)], 44, 1, c) + lathe([(.862, .034), (.882, .034), (.884, .026), (.884, 0)], 14, 1, 'GALV').at((.17, 0, .05)) + lathe([(.862, .020), (.878, .020), (.880, 0)], 12, 1, 'GALV').at((-.19, 0, -.04))).at((x, y, z))
def drum1(Y): put(Y, drum_(), 'drum', 35)
def drums(Y): pallet_(Y); [put(Y, drum_(x, z, y, c).at((0, 0, 0)), 'drum', 35) for x, z, y, c in ((-.30, -.25, .148, 'PAINT:.030,.085,.20'), (.30, -.22, .148, 'PAINT:.030,.085,.20'), (-.28, .34, .148, 'PAINT:.035,.035,.038'), (.95, .10, 0, 'PAINT:.30,.055,.020'))]
def tyre_(r=.32, w=.205, k=0): s = r / .318; return (lathe([(-.100 * s, .20 * s), (-.105, .215 * s), (-.108, .27 * s), (-.095, .305 * s), (-.075, r), (.075, r), (.095, .305 * s), (.108, .27 * s), (.105, .215 * s), (.100, .20 * s), (.085, .205 * s), (.085, .285 * s), (-.085, .285 * s), (-.085, .205 * s)], 40, 1, 'TYRE:.020,.020,.021', True) + sum((lathe([(y - .004, r + .0005), (y - .004, r + .0012), (y + .004, r + .0012), (y + .004, r + .0005)], 32, 1, 'POLY:.006,.006,.006', True) for y in (-.045, -.015, .015, .045)), M())).at((0, 0, 0), rot(1, 37 * k))
def tyrestack(L):
    def go(Y):
        rr = np.random.default_rng(len(L) * 7)
        for x, z, n, r in L:
            for i in range(n): put(Y, tyre_(r, k=i).at((x + rr.normal() * .018, .108 + i * .2135, z + rr.normal() * .018), rot(0, rr.normal() * .9)), 'tyre', 35)
    return go
def plank(a, b, c, r, m):
    """a board with something in the middle of it for the light to be worked out at (half sizes, like block)"""
    n = 0 if a >= c else 2; L = max(a, c); u = [-L, -L * .86, -L * .55, 0, L * .55, L * .86, L]; w = min(a, c); S = [(-w, -b + r), (-w, b - r), (-w + r, b), (w - r, b), (w, b - r), (w, -b + r), (w - r, -b), (-w + r, -b)]
    return loft([[(x, q[1], q[0]) if n == 0 else (q[0], q[1], x) for q in S] for x in u], m).out()
def crate_(Y):
    """a slatted crate, nailed, with the corner boards gone dark"""
    rr = np.random.default_rng(2); w, h, d = .42, .58, .35; T = [(.31, .225, .13), (.26, .19, .115), (.34, .25, .15)]; W3 = lambda a: 'WOOD%s:%.3f,%.3f,%.3f' % ((a,) + T[rr.integers(3)])
    for k in range(5):
        y = .058 + k * .1155
        for s in (1, -1): put(Y, plank(w - .002, .053, .0085, .003, W3('X')).at((0, y, s * (d - .01))) + plank(.0085, .053, d - .020, .003, W3('Z')).at((s * (w - .01), y, 0)), 'slat', 40)
    for k in range(6): put(Y, block(.066, .009, d, .003, W3('Z')).at((-.35 + .14 * k, h - .002, 0)), 'lid', 40)
    for s in (1, -1):
        for t in (1, -1): put(Y, block(.034, h / 2 - .008, .010, .003, 'WOODY:.20,.145,.085').at((s * (w - .034), h / 2 - .006, t * (d + .008))) + block(.010, h / 2 - .008, .034, .003, 'WOODY:.20,.145,.085').at((s * (w + .006), h / 2 - .006, t * (d - .018))), 'corner', 40); put(Y, sum((lathe([(0, .0045), (.001, .0045), (.0012, 0)], 7, 2, 'METAL:.15,.10,.07').at((s * (w - .034) + .012 * (-1) ** k, .058 + k * .1155, t * (d + .0185))) for k in range(5)), M()), 'nails')
    put(Y, sum((block(.030, .255, .009, .003, 'WOODY:.22,.16,.09').at((0, .285, s * (d + .008)), rot(2, 52)) for s in (1, -1)), M()), 'brace', 40)
def brokencrate(Y):
    rr = np.random.default_rng(12); W3 = lambda a: 'WOOD%s:%.3f,%.3f,%.3f' % (a, *(np.array((.31, .225, .13)) * rr.uniform(.7, 1.1)))
    for k in range(4): put(Y, plank(.40 - .09 * (k == 3), .050, .0085, .003, W3('X')).at((-.09 * (k == 3), .055 + k * .115, -.33)), 'slat', 40)
    for k in range(3): put(Y, plank(.0085, .050, .32, .003, W3('Z')).at((-.41, .055 + k * .115, 0)), 'slat', 40)
    for s, t in ((-1, -1), (1, -1), (-1, 1)): put(Y, block(.030, .24 if t < 0 else .17, .012, .003, W3('Y')).at((s * .38, .24 if t < 0 else .17, t * .345)), 'corner', 40)
    for k in range(2): put(Y, block(.40, .050, .0085, .003, W3('X')).at((.02 + .05 * k, .055 + k * .112, .33), rot(2, 2 - 7 * k)), 'slat', 40)
    for _ in range(9): put(Y, block(rr.uniform(.18, .40), .0085, .050, .003, W3('X')).at((rr.uniform(-.25, .42), .014 + .020 * _ * .8, rr.uniform(-.30, .42)), rot(1, rr.uniform(0, 180)) @ rot(2, rr.normal() * 6)), 'loose', 40)
def sack(rr, r, h, c='POLY:.016,.016,.018'):
    """a full bin bag: it sits down on itself, the plastic pulls into the knot"""
    n, m_ = 30, 15; P = []; ph = rr.uniform(0, 6, 5)
    for j in range(m_ + 1):
        t = j / m_; y = h * .84 * t; q = r * (.80 + .36 * math.sin(math.pi * min(1, t * 1.02) ** .75) ** .8 - .70 * max(0, t - .62) ** 1.2 * 1.9); row = []
        for i in range(n): a = i * 2 * math.pi / n; k = 1 + .055 * math.sin(3 * a + ph[0] + t * 2) + .045 * math.sin(5 * a + ph[1] - t * 3) + (.03 + .14 * max(0, t - .55)) * math.sin(11 * a + ph[2]) + .012 * math.sin(17 * a + t * 9 + ph[3]); row.append((q * k * math.cos(a), max(0, y + .012 * math.sin(4 * a + ph[4])) if j else 0, q * k * math.sin(a) * .92))
        P.append(row)
    top = P[-1]; c0 = np.mean(top, axis=0); P.append([tuple(c0 + (np.array(p) - c0) * .22 + V(0, h * .045, 0)) for p in top]); P.append([tuple(c0 + (np.array(p) - c0) * .20 + V(0, h * .07, 0)) for p in top]); P.append([tuple(c0 + (np.array(p) - c0) * (.95 + .35 * math.sin(i * 1.9)) + V(0, h * (.15 + .03 * math.sin(i * 2.3)), 0)) for i, p in enumerate(top)])
    return loft(P, c)
def bag(Y): put(Y, sack(np.random.default_rng(3), .235, .66), 'bag', 70)
def bags(seed, n, R, extra=None):
    def go(Y):
        rr = np.random.default_rng(seed); k = 0
        for i in range(n):
            a = i * 2.399; q = R * math.sqrt((i + .3) / n); up = 0 if i >= n * .28 else .30 * (1 - q / R) + .08; c = ['POLY:.016,.016,.018', 'POLY:.016,.016,.018', 'POLY:.019,.019,.020', 'POLY:.035,.10,.055'][rr.integers(4)]; put(Y, sack(rr, rr.uniform(.19, .26), rr.uniform(.48, .66), c).at((q * math.cos(a), up, q * math.sin(a)), rot(1, rr.uniform(0, 360)) @ rot(0, rr.normal() * 13) @ rot(2, rr.normal() * 13)), 'bag', 70)
        if extra: put(Y, D_box(.46, .30, .34).at((R * .8, 0, R * .55), rot(1, 24)) + D_box(.34, .24, .28).at((R * .72, .30, R * .50), rot(1, -12)), 'box')
    return go
from sheds import cbox as _cb
def D_box(w, h, d): return _cb(w, h, d)
def slide(Y):
    """a proper park slide: a steel chute with rolled sides, a ladder with treads, a platform with rails. The bottom's to +z"""
    st = 'METAL:.55,.56,.56'; gr = 'PAINT:.030,.13,.065'; yl = 'PAINT:.55,.36,.020'; top = 1.55; P = smoothline([(0, top, -.72), (0, top - .02, -.55), (0, 1.12, -.05), (0, .66, .50), (0, .36, .95), (0, .30, 1.28), (0, .30, 1.50)], 26); S_ = [(-.265, .145), (-.262, .165), (-.240, .165), (-.232, .03), (-.19, .004), (0, 0), (.19, .004), (.232, .03), (.240, .165), (.262, .165), (.265, .145), (.245, -.006), (.19, -.016), (0, -.018), (-.19, -.016), (-.245, -.006)]
    R_ = []
    for i, p in enumerate(P): d = np.array(P[min(i + 1, len(P) - 1)]) - P[max(i - 1, 0)]; d /= np.linalg.norm(d); n = np.array((0, d[2], -d[1])); R_.append([tuple(np.array(p) + V(x, 0, 0) + n * y) for x, y in S_])
    put(Y, loft(R_, st), 'chute', 35)
    for s in (1, -1):
        put(Y, curve([(s * .262, p[1] + .168, p[2]) for p in P[::3]], .016, yl, 12, 4), 'edge', 50); put(Y, rod((s * .25, 0, -.60), (s * .25, top, -.60), .021, gr, 16) + rod((s * .25, 0, -1.42), (s * .25, top, -1.02), .021, gr, 16) + curve([(s * .25, top, -1.02), (s * .25, top + .58, -.98), (s * .25, top + .62, -.80), (s * .25, top + .55, -.62), (s * .25, top + .16, -.56)], .017, yl, 12, 10) + rod((s * .25, top + .30, -1.00), (s * .25, top + .30, -.60), .012, gr, 12) + rod((s * .25, top, -1.02), (s * .25, top, -.60), .018, gr, 14) + rod((s * .25, .34, .95), (s * .25, 0, .95), .018, gr, 14) + rod((s * .25, .28, 1.42), (s * .25, 0, 1.42), .018, gr, 14), 'frame', 45)
    put(Y, sum((bit(.50, .022, .13, .005, 'METAL:.36,.37,.37').at((0, .22 + i * .222, -1.42 + .40 * (.22 + i * .222) / top)) for i in range(6)), M()), 'treads'); put(Y, bit(.50, .020, .44, .004, 'METAL:.40,.41,.41').at((0, top - .010, -.81)), 'platform'); put(Y, rod((-.25, .70, -.60), (.25, .70, -.60), .014, gr, 12) + bar([(.25, .10, -.60), (-.25, 1.40, -.60)], .010, gr, 4, 10), 'brace')
def roundabout(Y):
    rd, yl = 'PAINT:.36,.030,.022', 'PAINT:.55,.36,.020'; Y.turn([(0, 0), (0, .17), (.05, .19), (.13, .19), (.14, 0)], (0, 0, 0), (0, 1, 0), 'DARK', 40, 'hub'); Y.turn([(.14, .0), (.14, .93), (.135, .965), (.150, .985), (.175, .985), (.190, .965), (.192, .93), (.192, 0)], (0, 0, 0), (0, 1, 0), 'METAL:.33,.34,.34', 72, 'deck')
    put(Y, lathe([(.138, .965), (.140, .992), (.160, .998), (.182, .992), (.188, .965)], 72, 1, rd), 'rim'); put(Y, sum((ring((0, .1935, 0), r, .0032, 'METAL:.42,.43,.43', 1, 60, 5) for r in np.linspace(.25, .90, 9)), M()) + sum((bit(.66, .004, .010, .001, 'METAL:.42,.43,.43').at((.57 * math.cos(a), .1935, .57 * math.sin(a)), rot(1, -math.degrees(a))) for a in np.arange(24) * math.pi / 12), M()), 'tread')
    Y.turn([(.19, .09), (.20, .075), (.70, .062), (.72, .08), (.74, .08), (.76, .05), (.765, 0)], (0, 0, 0), (0, 1, 0), rd, 32, 'post')
    for k in range(6):
        a = k * math.pi / 3; R = rot(1, -math.degrees(a)); c = rd if k % 2 else yl; put(Y, curve([R @ V(.06, .70, 0), R @ V(.45, .74, 0), R @ V(.80, .74, 0), R @ V(.90, .66, 0), R @ V(.90, .40, 0), R @ V(.90, .19, 0)], .0185, c, 14, 10) + lathe([(.190, .045), (.200, .045), (.204, .030)], 16, 1, c).at(R @ V(.90, 0, 0)), 'rail', 50)
def seesaw_(Y):
    rd, gr = 'PAINT:.36,.030,.022', 'PAINT:.030,.13,.065'; R = rot(1, 45); T_ = rot(2, 7); at = lambda m: m.at((0, 0, 0), R); tip = lambda m: m.at((0, .55, 0), R @ T_)
    put(Y, at(bar([(-.24, 0, .17), (0, .56, .10)], .027, gr, 4, 14) + bar([(.24, 0, .17), (0, .56, .10)], .027, gr, 4, 14) + bar([(-.24, 0, -.17), (0, .56, -.10)], .027, gr, 4, 14) + bar([(.24, 0, -.17), (0, .56, -.10)], .027, gr, 4, 14) + rod((0, .55, -.14), (0, .55, .14), .030, 'GALV', 18)), 'stand', 40)
    put(Y, tip(block(1.92, .032, .045, .010, 'METAL:.44,.45,.45').at((0, .045, 0))), 'beam', 40)
    for s in (1, -1): put(Y, tip(loft([[(s * 1.66 + x, y, z) for x, z in sq(a, b, .45, 32)] for y, a, b in ((.072, .15, .12), (.078, .18, .145), (.102, .18, .145), (.108, .15, .12))], rd)), 'seat', 40); put(Y, tip(curve([(s * 1.38, .07, .10), (s * 1.38, .30, .115), (s * 1.38, .34, .07), (s * 1.38, .34, -.07), (s * 1.38, .30, -.115), (s * 1.38, .07, -.10)], .0155, rd, 12, 10)), 'handle', 50); put(Y, tip(lathe([(-.20, .0), (-.20, .055), (-.17, .075), (-.02, .078), (.01, .05)], 24, 1, 'RUBBER:.03,.03,.03').at((s * 1.80, 0, 0))), 'buffer')
def springer(kind, along='z'):
    """a beast on a spring: two cut boards with a seat between, a footrest and handles"""
    def go(Y):
        c, e = {'whippet': ('PAINT:.20,.23,.26', 'PAINT:.05,.05,.055'), 'pony': ('PAINT:.52,.34,.03', 'PAINT:.34,.030,.022')}[kind]; R = rot(1, 90) if along == 'x' else np.eye(3); at = lambda m: m.at((0, 0, 0), R)
        put(Y, at(tubeq([(.085 * math.cos(a), .03 + .33 * a / (2 * math.pi * 6), .085 * math.sin(a)) for a in np.linspace(0, 2 * math.pi * 6, 110)], .0125, 9, 'PAINT:.34,.030,.022')), 'spring', 60); put(Y, at(bit(.26, .016, .26, .004, 'GALV').at((0, .008, 0)) + bit(.20, .02, .30, .004, 'GALV').at((0, .375, 0))), 'plate')
        O = {'pony': [(-.44, .46), (-.46, .60), (-.40, .66), (-.28, .62), (-.05, .60), (.12, .62), (.20, .74), (.26, .88), (.30, .90), (.33, .86), (.46, .76), (.475, .70), (.44, .665), (.36, .69), (.32, .64), (.30, .50), (.26, .38), (.20, .36), (.16, .42), (-.14, .42), (-.20, .36), (-.27, .37), (-.30, .46), (-.38, .52), (-.40, .47)], 'whippet': [(-.47, .30), (-.46, .36), (-.38, .44), (-.34, .58), (-.22, .66), (-.05, .62), (.10, .56), (.20, .66), (.27, .80), (.33, .845), (.37, .82), (.50, .745), (.505, .72), (.47, .70), (.36, .71), (.33, .60), (.28, .44), (.24, .36), (.18, .36), (.15, .42), (-.10, .46), (-.20, .42), (-.24, .36), (-.31, .37), (-.33, .42), (-.42, .32), (-.45, .28)]}[kind]
        out = fillet(O, .035, 4)
        for s in (1, -1): Y.plate(out if along == 'z' else [(z, y) for z, y in out], s * .070, s * .088, c, .004, 'zy' if along == 'z' else 'xy')
        put(Y, at(loft([[(x, y, z - .05) for x, z in sq(a, b, .5, 30)] for y, a, b in ((.615, .10, .13), (.622, .135, .165), (.645, .135, .165), (.655, .11, .14))], e)), 'seat', 45); put(Y, at(rod((-.19, .76, .24), (.19, .76, .24), .0145, e, 14) + rod((-.20, .44, .10), (.20, .44, .10), .0145, e, 14)) , 'bars'); put(Y, at(sum((lathe([(0, .024), (.004, .022), (.006, 0)], 18, 0, 'PAINT:.02,.02,.02').at((s * .088, {'pony': .795, 'whippet': .775}[kind], .345), None if s > 0 else rot(1, 180)) for s in (1, -1)), M())), 'eye')
    return go
# ------------------------------------------------------------------------------------------------------------ the yards
def wrapped(Y):
    """something on a pallet in stretch film, pulled tight round the corners"""
    pallet_(Y); rr = np.random.default_rng(5); L = M()
    for j in range(4):
        for i in range(3):
            for k in range(2): L = L + _cb(.372, .262, .465).at((-.385 + .385 * i + rr.normal() * .004, .150 + .264 * j, -.238 + .476 * k + rr.normal() * .004))
    put(Y, L, 'boxes'); n = 72; P = []; ph = rr.uniform(0, 6, 4)
    for y in np.linspace(.09, 1.235, 26): P.append([(x + .004 * math.sin(y * 38 + i * .5 + ph[0]), y + .006 * math.sin(i * .4 + ph[1]), z + .004 * math.sin(y * 31 + i * .7 + ph[2])) for i, (x, z) in enumerate(sq(.592, .490, .08, n))])
    Y.mesh(loft(P, 'GLASS', caps=False), 'film', fix=False); put(Y, sum((curve([(x, y0 + dy * i / 40, z) for i, (x, z) in enumerate(np.r_[sq(.597, .495, .08, 40), sq(.597, .495, .08, 40)[:1]])], .0028, 'POLY:.52,.55,.56', 5, 2) for y0, dy in ((.16, .20), (.40, .22), (.66, .18), (.88, .20), (1.06, .12))), M()), 'wrap', 60); put(Y, bit(.11, .15, .002, .0005, 'POLY:.62,.62,.58').at((.2, .80, .502)), 'label')
def boxload(Y):
    pallet_(Y); rr = np.random.default_rng(8)
    for j in range(3):
        for i in range(3):
            for k in range(2):
                if j == 2 and i == 2: continue
                put(Y, _cb(.375, .350, .465, lab='fragile' if (i + j + k) % 4 == 0 else None) .at((-.39 + .39 * i + rr.normal() * .006, .150 + .352 * j, -.24 + .48 * k + rr.normal() * .006), rot(1, rr.normal() * 1.3)), 'box')
    for y in (.55, .95): put(Y, loft([[(x, y + d, z) for x, z in sq(.590, .482, .05, 40)] for d in (-.007, .007)], 'POLY:.03,.10,.26', caps=False), 'strap', fix=False) if False else None
def ibc(Y):
    """a thousand litres of something, in its cage"""
    pallet_(Y); w = 'POLY:.60,.62,.58'; rr = np.random.default_rng(4); P = [[(x, y, z) for x, z in sq(a, b, .16, 60)] for y, a, b in ((.155, .53, .43), (.17, .555, .455), (.40, .562, .462), (.62, .566, .466), (.86, .562, .462), (1.07, .555, .455), (1.10, .52, .42), (1.105, .2, .2))]; put(Y, loft(P, w), 'tank', 40); put(Y, lathe([(1.10, .125), (1.13, .125), (1.135, .112), (1.165, .112), (1.170, .100), (1.170, 0)], 30, 1, 'POLY:.02,.02,.022') + sum((bit(.012, .030, .02, .003, 'POLY:.02,.02,.022').at((.113 * math.cos(a), 1.15, .113 * math.sin(a)), rot(1, 90 - math.degrees(a))) for a in np.arange(12) * math.pi / 6), M()), 'cap')
    g = 'GALV'; m = M()
    for y in (.20, .38, .56, .74, .92, 1.10): q = [tuple((x, y, z)) for x, z in sq(.580, .480, .10, 44)]; m = m + sweep(q, round_(.0088, 7), g, closed=True, caps=False)
    for s in (1, -1): m = m + sum((rod((x, .15, s * .489), (x, 1.115, s * .489), .0088, g, 7) for x in np.linspace(-.50, .50, 8)), M()) + sum((rod((s * .589, .15, z), (s * .589, 1.115, z), .0088, g, 7) for z in np.linspace(-.40, .40, 7)), M())
    put(Y, m, 'cage', 60); put(Y, lathe([(0, .040), (.05, .040), (.055, .052), (.085, .052), (.09, .036), (.15, .036), (.155, .044), (.18, .044), (.18, 0)], 22, 2, 'POLY:.02,.02,.022').at((0, .205, .44)) + bit(.016, .012, .10, .004, 'POLY:.32,.025,.02').at((0, .262, .55)) + bit(.03, .05, .03, .006, 'POLY:.32,.025,.02').at((0, .245, .52)), 'tap'); put(Y, bit(.34, .26, .003, .001, 'METAL:.55,.56,.56').at((.25, .83, .4995)) + bit(.14, .14, .002, .0005, 'POLY:.56,.40,.02').at((.18, .83, .5015), rot(2, 45)), 'plate')
def stillage(Y):
    b = 'PAINT:.035,.075,.15'; rr = np.random.default_rng(6); rs = 'PAINT:.10,.085,.075'
    for s in (1, -1):
        for t in (1, -1): Y.box((s * .57 - .028, 0, t * .47 - .028), (s * .57 + .028, .98, t * .47 + .028), b, .005); put(Y, loft([[(s * .57 + x, y, t * .47 + z) for x, z in sq(a, a, .2, 16)] for y, a in ((0, .05), (.03, .05), (.06, .029))], b), 'cup', 40)
        Y.box((s * .57 - .018, .13, -.47), (s * .57 + .018, .17, .47), b, .004); Y.box((s * .57 - .018, .90, -.47), (s * .57 + .018, .94, .47), b, .004); h = .92 if s < 0 else .58; Y.box((-.57, .13, s * .47 - .018), (.57, .17, s * .47 + .018), b, .004); Y.box((-.57, h, s * .47 - .018), (.57, h + .04, s * .47 + .018), b, .004)
        put(Y, sum((rod((s * .57, .15, z), (s * .57, .92, z), .0045, b, 6) for z in np.linspace(-.42, .42, 14)), M()) + sum((rod((s * .57, y, -.46), (s * .57, y, .46), .0045, b, 6) for y in np.linspace(.24, .84, 9)), M()) + sum((rod((x, .15, s * .47), (x, h, s * .47), .0045, b, 6) for x in np.linspace(-.52, .52, 17)), M()) + sum((rod((-.56, y, s * .47), (.56, y, s * .47), .0045, b, 6) for y in np.arange(.24, h - .02, .075)), M()), 'mesh', 60)
    Y.box((-.56, .12, -.46), (.56, .135, .46), 'PLATE' if False else 'METAL:.20,.17,.15', .002)
    for i in range(26):
        L_ = rr.uniform(.18, .44); R = rot(1, rr.uniform(0, 180)) @ rot(2, rr.normal() * 14) @ rot(0, rr.uniform(0, 90)); p = (rr.uniform(-.28, .28), .17 + i * .0165, rr.uniform(-.22, .22)); k = i % 4; m = ['METAL:.36,.37,.38', 'PAINT:.16,.075,.035', 'METAL:.24,.23,.22', 'GALV'][rr.integers(4)]
        if k == 0: put(Y, tubeq([(-L_, 0, 0), (L_, 0, 0)], .022, 14, m).at(p, R), 'offcut')
        elif k == 1: put(Y, loft([[(x, y, z) for y, z in ((0, 0), (.05, 0), (.05, .005), (.005, .005), (.005, .05), (0, .05))] for x in (-L_, L_)], m).at(p, R), 'angle', 30)
        elif k == 2: put(Y, block(L_, .003, rr.uniform(.03, .08), .001, m).at(p, R), 'flat')
        else: put(Y, loft([[(x, y, z) for y, z in sq(.02, .03, .12, 14)] for x in (-L_, L_)], m).at(p, R), 'box section', 30)
def sawn(rows, cols, L, w, h, seed, thin=False):
    def go(Y):
        rr = np.random.default_rng(seed)
        for x in (-L * .36, 0, L * .36): put(Y, block(.045, .045, cols * w / 2 + .03, .005, 'WOODZ:.22,.165,.105').at((x, .045, 0)), 'bearer', 40)
        for j in range(rows):
            m = M(); n = cols - (1 if j > rows - 3 and not thin else 0)
            for k in range(n):
                t = rr.uniform(.82, 1.08); c = 'WOODX:%.3f,%.3f,%.3f' % (.36 * t, .255 * t, .145 * t); put(Y, block(L / 2, h / 2 - .0015, w / 2 - .004, .004, c).at((rr.normal() * .035, .090 + h * (j + .5), (k - (n - 1) / 2) * w)), 'timber', 40)
        for x in (-L * .30, L * .30): H = .090 + h * rows; W_ = cols * w / 2 + .004; n = cols - (0 if thin else 1); q = [(0, .088, W_), (0, H - (2 * h if not thin else 0), W_), (0, H + .002, W_ - (w / 2 if not thin else 0)), (0, H + .002, -W_ + (w / 2 if not thin else 0)), (0, H - (2 * h if not thin else 0), -W_), (0, .088, -W_)]; put(Y, sum((loft([[(x - .008, *p[1:]), (x + .008, *p[1:]), (x + .008, p[1] + .0015, p[2]), (x - .008, p[1] + .0015, p[2])] if abs(q0[1] - q1[1]) < .01 else [(x - .008, p[1], p[2]), (x + .008, p[1], p[2]), (x + .008, p[1], p[2] - .0015 * np.sign(p[2])), (x - .008, p[1], p[2] - .0015 * np.sign(p[2]))] for p in (q0, q1)], 'POLY:.03,.10,.26') for q0, q1 in zip(q, q[1:])), M()), 'strap', 30)
    return go
def tubes(Y):
    o = 'PAINT:.46,.28,.020'; rr = np.random.default_rng(7)
    for x in (-1.6, 1.6): Y.box((x - .04, .06, -.56), (x + .04, .14, .56), o, .006); [(Y.box((x - .04, 0, s * .52 - .04), (x + .04, 1.05, s * .52 + .04), o, .006), Y.box((x - .09, 0, s * .52 - .09), (x + .09, .012, s * .52 + .09), o, .003)) for s in (1, -1)]
    for j in range(8):
        m = M(); n = 17 - (j & 1) - (5 if j > 5 else 0)
        for k in range(n):
            dx = rr.normal() * .05; a, b = V(-2.5 + dx, .165 + j * .0485, -.45 + (j & 1) * .028 + k * .056), V(2.5 + dx, .165 + j * .0485, -.45 + (j & 1) * .028 + k * .056); c = 'GALV' if rr.random() < .8 else 'PAINT:.15,.075,.04'; m = m + lathe([(a[0], .0195), (a[0], .0242), (b[0], .0242), (b[0], .0195)], 9, 0, c).at((0, a[1], a[2])) + lathe([(a[0] + .12, 0), (a[0] + .12, .0198)], 9, 0, 'DARK').at((0, a[1], a[2])) + lathe([(b[0] - .12, .0198), (b[0] - .12, 0)], 9, 0, 'DARK').at((0, a[1], a[2]))
        put(Y, m, 'tubes', 50)
def clay(Y):
    rr = np.random.default_rng(3)
    for x in (-1.9, 1.9): put(Y, block(.06, .05, .85, .006, 'WOODZ:.22,.165,.105').at((x, .05, 0)) + sum((block(.06, .07, .06, .006, 'WOODZ:.20,.15,.095').at((x, .17, s * .78)) for s in (1, -1)), M()), 'bearer', 40)
    for j in range(3):
        for k in range(5 - j):
            dx = rr.normal() * .04; c = 'POLY:%.3f,%.3f,%.3f' % tuple(np.array((.30, .105, .055)) * rr.uniform(.85, 1.1)); put(Y, lathe([(-2.9, .128), (-2.9, .150), (2.66, .150), (2.70, .168), (2.90, .170), (2.90, .152), (2.72, .150), (2.66, .128)], 30, 0, c, True).at((dx, .25 + j * .264, -.605 + j * .151 + k * .302)), 'pipe', 40)
def gascage(Y):
    g = 'GALV'
    for s in (1, -1):
        for t in (1, -1): Y.box((s * .87 - .024, 0, t * .42 - .024), (s * .87 + .024, 1.80, t * .42 + .024), g, .004)
        for y in (.08, .92, 1.76): Y.box((-.87, y - .018, s * .42 - .018), (.87, y + .018, s * .42 + .018), g, .003); Y.box((s * .87 - .018, y - .018, -.42), (s * .87 + .018, y + .018, .42), g, .003)
    m = M()
    for y in np.linspace(.15, 1.70, 20): m = m + sweep([(-.87, y, -.42), (-.87, y, .42), (.87, y, .42), (.87, y, -.42)], round_(.0026, 5), g, closed=True, caps=False)
    for s in (1, -1): m = m + sum((rod((x, .08, s * .42), (x, 1.76, s * .42), .0026, g, 5) for x in np.linspace(-.80, .80, 20)), M()) + sum((rod((s * .87, .08, z), (s * .87, 1.76, z), .0026, g, 5) for z in np.linspace(-.35, .35, 9)), M())
    put(Y, m, 'mesh', 70); Y.box((-.92, 1.80, -.47), (.92, 1.825, .47), g, .005); Y.box((-.86, .05, -.41), (.86, .07, .41), 'METAL:.3,.3,.3', .003); [Y.box((x - .020, .08, .425), (x + .020, 1.76, .452), g, .003) for x in (-.03, .03)]; put(Y, bit(.10, .05, .02, .004, 'METAL:.5,.4,.15').at((0, .98, .462)) + ring((0, 1.02, .462), .022, .005, 'METAL', 2, 18, 6), 'padlock')
    def bottle(r, h, c): return lathe([(0, r * .86), (.0, r * .94), (.05, r * .94), (.055, r * .80), (.07, r * .86), (.09, r), (h * .78, r), (h * .88, r * .86), (h * .95, r * .45), (h * .96, r * .18), (h * 1.0, r * .18), (h * 1.0, 0)], 26, 1, c) + lathe([(h * .93, r * .62), (h * .93, r * .66), (h * 1.06, r * .66), (h * 1.06, r * .62)], 22, 1, c, True) + lathe([(h, .014), (h + .03, .014), (h + .035, .022), (h + .05, .022), (h + .052, 0)], 12, 1, 'METAL:.50,.38,.14')
    for x, z, r, h, c in ((.14, -.20, .155, .56, 'PAINT:.44,.10,.020'), (.50, -.20, .155, .56, 'PAINT:.030,.085,.24'), (.14, .17, .155, .56, 'PAINT:.030,.085,.24'), (.50, .17, .155, .56, 'PAINT:.44,.10,.020'), (.74, .0, .10, .40, 'PAINT:.030,.085,.24'), (-.68, -.16, .115, 1.42, 'PAINT:.22,.025,.030'), (-.42, -.16, .115, 1.42, 'PAINT:.035,.035,.036'), (-.17, -.16, .115, 1.42, 'PAINT:.22,.025,.030')): put(Y, bottle(r, h, c).at((x, .07, z)), 'bottle', 35)
    put(Y, bit(.32, .32, .003, .001, 'PAINT:.60,.42,.02').at((-.45, 1.20, .445)), 'sign'); txt(Y, 'GAS', (.45, 1.25, .4475), .085, 'PAINT:.02,.02,.02', .001); txt(Y, 'NO SMOKING', (.45, 1.13, .4475), .032, 'PAINT:.02,.02,.02', .001)
def glassrack(Y):
    f = 'PAINT:.030,.085,.055'
    for x in (-.9, .9): Y.box((x - .035, 0, -.66), (x + .035, .085, .66), f, .005); put(Y, sum((bar([(x, .08, s * .60), (x, 1.82, s * .06)], .026, f, 4, 12) for s in (1, -1)), M()) + rod((x, .80, -.38), (x, .80, .38), .016, f, 12), 'upright', 40)
    put(Y, rod((-.95, 1.80, 0), (.95, 1.80, 0), .024, f, 14) + sum((rod((-.9, .11, s * .60), (.9, .11, s * .60), .018, f, 12) for s in (1, -1)), M()), 'rail'); R_ = lambda s: rot(0, -s * 17.2)
    for s in (1, -1):
        for i in range(4): w, h = .98 - .11 * i, 1.50 - .07 * i; c = V(s * .03 * i, .145 + h / 2 * .955, s * (.615 + .032 * i - h / 2 * .296)); Y.mesh(bit(2 * w, h, .010, .001, 'GLASS').at(c, R_(s)), 'sheet', fix=False); put(Y, sum((bit(.05, .05, .030, .006, 'RUBBER').at(c + R_(s) @ V(u * w * .8, v * h * .46, -s * .016), R_(s)) for u in (1, -1) for v in (1, -1)), M()))
    Y.box((-1.0, .085, -.66), (1.0, .11, -.52), 'RUBBER', .004); Y.box((-1.0, .085, .52), (1.0, .11, .66), 'RUBBER', .004)
def conestack(Y):
    o, w = 'POLY:.56,.105,.012', 'POLY:.66,.66,.63'
    def one(): return loft([[(x, y, z) for x, z in sq(a, a, .2, 28)] for y, a in ((0, .19), (.004, .20), (.030, .20), (.036, .185))], 'RUBBER:.03,.03,.03') + lathe([(.034, .150), (.040, .138), (.22, .105)], 28, 1, o) + lathe([(.22, .105), (.22, .1065), (.36, .081), (.36, .0795)], 28, 1, w) + lathe([(.36, .0795), (.49, .056), (.50, .0), ], 28, 1, o) + lathe([(.49, .056), (.68, .024), (.695, .020), (.70, .0)], 28, 1, o)
    for k in range(5): put(Y, one().at((-.3, .095 * k, 0), rot(1, 11 * k)), 'cone', 40)
    put(Y, one().at((.22, 0, .10), rot(1, 20)), 'cone', 40)
def palletstack(n, seed):
    def go(Y):
        rr = np.random.default_rng(seed); keep = Y.mesh
        for i in range(n):
            R = rot(1, rr.normal() * 2.2); off = V(rr.normal() * .018, .149 * i, rr.normal() * .018); k = rr.uniform(.72, 1.06)
            def moved(m, *a, _R=R, _o=off, _k=k, **q): m.m = [re.sub(r'(WOOD.):([\d.]+),([\d.]+),([\d.]+)', lambda g: '%s:%.2f,%.2f,%.2f' % (g[1], *(round(float(g[j]) * _k * 25) / 25 + .005 for j in (2, 3, 4))), s) for s in m.m]; return keep(m.at(_o, _R), *a, **q)
            Y.mesh = moved; pallet_(Y)
        Y.mesh = keep
    return go
import re
T1, T2 = [(0, 0, 4, .315)], [(-.68, -.05, 6, .32), (0, .06, 4, .31), (.70, -.08, 7, .33), (.38, .62, 2, .34)]
B2 = dict(st_bench=bench, st_litter=roundbin, st_litter_b=squarebin, st_dogbin=dogbin, st_cabinet=cabinet_, st_drum=drum1, st_drums=drums, st_tyres=tyrestack(T1), st_tyres_b=tyrestack(T2), st_crate=crate_, st_crate_broken=brokencrate, st_bag=bag, st_bags=bags(4, 9, .55), st_bags_b=bags(11, 7, .42, 1), st_bags_low=bags(21, 5, .40), st_slide=slide, st_roundabout=roundabout, st_seesaw=seesaw_, st_springer=springer('pony'), st_springer_b=springer('whippet', 'x'), yd_load=wrapped, yd_boxes=boxload, yd_ibc=ibc, yd_stillage=stillage, yd_timber=sawn(8, 5, 3.6, .22, .10, 3), yd_boards=sawn(13, 4, 3.9, .23, .042, 5, True), yd_tubes=tubes, yd_pipes=clay, yd_gas=gascage, yd_glass=glassrack, yd_cones=conestack, yd_pallets=palletstack(9, 2), yd_pallets_low=palletstack(4, 6))
# ------------------------------------------------------------------------------------------------------------ what the council and the bus company put out. The pictures in them are the town's own (Town/Renewed.cs keeps those)
SH = 'PAINT:.040,.055,.062'
def shelter(w, deep, slim):
    """an aluminium shelter: round-cornered posts with feet and covers, glass in gaskets on stainless clips, a curved roof with a gutter, a perch seat, a light"""
    def go(Y):
        high = 2.35; zb, zf, x0 = -deep / 2 + .05, deep / 2, w / 2 - .05; bays = 2 if slim else 3; end = .55 if slim else .95; X_ = [-x0 + 2 * x0 * i / bays for i in range(bays + 1)]; G = 'RUBBER:.02,.02,.02'
        def post(x, z, h=high): put(Y, loft([[(x + a, y, z + b) for a, b in sq(.040, .040, .25, 24)] for y in (.01, h * .5, h)], SH), 'post', 40); put(Y, loft([[(x + a, y, z + b) for a, b in sq(k, k, .2, 24)] for y, k in ((0, .075), (.012, .075), (.016, .055), (.05, .046))], SH), 'foot', 40)
        for x in X_: post(x, zb)
        for s in (1, -1): post(s * x0, zb + end)
        def glass_(a, b):
            a, b = V(*a), V(*b); d = b - a; L = np.linalg.norm(d); u = d / L; n = V(-u[2], 0, u[0]); q = [(a + u * .055), (b - u * .055)]; pane(Y, tuple(q[0] + V(0, .20, 0)), tuple(q[1] + V(0, .20, 0)), tuple(q[1] + V(0, 2.06, 0)), tuple(q[0] + V(0, 2.06, 0))); R = np.array([u, V(0, 1, 0), n]).T; m = M()
            for y in (.20, 2.06): m = m + bit(L - .10, .016, .018, .004, G).at((a + b) / 2 + V(0, y, 0), R)
            for p in (a + u * .050, b - u * .050):
                for y in (.45, 1.13, 1.82): m = m + bit(.055, .05, .030, .006, 'METAL:.55,.56,.56').at(p + V(0, y, 0), R)
            put(Y, m, 'clips', 40); put(Y, bit(L - .09, .045, .035, .008, SH).at((a + b) / 2 + V(0, 2.18, 0), R), 'rail')
        for p, q in zip(X_, X_[1:]): glass_((p, 0, zb), (q, 0, zb))
        for s in (-1, 1) if slim else (-1,): glass_((s * x0, 0, zb), (s * x0, 0, zb + end))
        if not slim: Y.plate(box2(zb + .05, .22, zb + end - .05, 2.06, .03), x0 - .045, x0 + .045, SH, .012, 'zy', seg=3)
        n = 17; P = np.array([[(x, high + .035 + .085 * (1 - ((z - .02) / (deep / 2 + .06)) ** 2), z) for z in np.linspace(-deep / 2 - .04, deep / 2 + .08, n)] for x in np.linspace(-w / 2, w / 2, 5)]); m = sheet(P, SH); m2 = sheet(P - [0, .030, 0], 'PAINT:.40,.41,.40'); put(Y, m.flip() if m.f and np.cross(np.subtract(m.v[m.f[0][1]], m.v[m.f[0][0]]), np.subtract(m.v[m.f[0][2]], m.v[m.f[0][0]]))[1] < 0 else m, 'roof', 60); put(Y, m2 if np.cross(np.subtract(m2.v[m2.f[0][1]], m2.v[m2.f[0][0]]), np.subtract(m2.v[m2.f[0][2]], m2.v[m2.f[0][0]]))[1] < 0 else m2.flip(), 'ceiling', 60)
        for x in (-w / 2, w / 2): put(Y, curve([(x, high + .020 + .085 * (1 - ((z - .02) / (deep / 2 + .06)) ** 2), z) for z in np.linspace(-deep / 2 - .04, deep / 2 + .08, 7)], .026, SH, 10, 3), 'verge', 50)
        put(Y, bit(w + .02, .17, .045, .014, SH).at((0, high - .035, zf + .055)) + bit(w, .07, .09, .02, SH).at((0, high + .01, -deep / 2 - .05)) + sum((bit(.045, .05, deep - .02, .008, SH).at((x, high + .010, .0)) for x in X_), M()), 'fascia', 40); put(Y, rod((X_[0] - .0, high, zb - .075), (X_[0], .1, zb - .075), .024, SH, 14), 'downpipe')
        put(Y, bit(w * .55, .035, .10, .012, 'POLY:.45,.45,.43').at((0, high + .045, .05)) + bit(w * .52, .012, .07, .005, 'HEAD:.9,.95,1.0').at((0, high + .024, .05)), 'light')
        c, bw = (.2, 1.3) if slim else (.3, 2.3); put(Y, sum((bit(bw, .022, .085, .008, 'POLY:.30,.022,.020').at((c, y, zb + z), rot(0, a)) for z, y, a in ((.20, .555, 7), (.30, .548, 0), (.40, .540, -7))), M()), 'perch', 40); put(Y, sum((bit(.045, .05, .36, .008, SH).at((c + s * bw * .38, .515, zb + .20)) + bit(.045, .30, .045, .008, SH).at((c + s * bw * .38, .40, zb + .03)) for s in (1, -1)), M()), 'bracket'); Y.plate(box2(-x0 + .12, .98, -x0 + .72, 1.82, .02), zb + .015, zb + .045, SH, .006, 'xy', seg=2)
        for x in X_[:1]: txt(Y, 'NETRO BUS', (0, high - .035, zf + .0785), .075, 'PAINT:.70,.70,.66', .002)
    return go
def stop(Y):
    put(Y, loft([[(a, y, b) for a, b in sq(k, k, .2, 24)] for y, k in ((0, .11), (.014, .11), (.018, .07), (.06, .05))], 'PAINT:.10,.11,.12'), 'foot'); Y.turn([(.02, .038), (2.95, .038), (2.97, .041), (2.985, .030), (2.99, 0)], (0, 0, 0), (0, 1, 0), 'PAINT:.10,.11,.12', 24, 'post'); Y.plate(box2(-.535, 2.40, -.045, 2.94, .035), -.0155, .0155, 'PAINT:.10,.11,.12', .005, 'xy', seg=3); put(Y, sum((bit(.05, .035, .10, .006, 'GALV').at((-.02, y, 0)) + ring((0, y, 0), .041, .006, 'GALV', 1, 24, 6) for y in (2.48, 2.86)), M()), 'clamp'); Y.plate(box2(-.18, 1.03, .18, 1.57, .02), -.086, -.045, 'PAINT:.10,.11,.12', .008, 'xy', seg=3); put(Y, sum((ring((0, y, 0), .041, .006, 'GALV', 1, 24, 6) + bit(.06, .03, .03, .004, 'GALV').at((0, y, -.042)) for y in (1.14, 1.46)), M()), 'clamp')
def boll(kind):
    def go(Y):
        I = 'CAST:.020,.021,.022'
        if kind == 'iron': Y.turn([(0, 0), (0, .118), (.03, .122), (.06, .112), (.09, .104), (.12, .088), (.14, .080), (.60, .070), (.62, .080), (.635, .092), (.655, .092), (.67, .080), (.685, .088), (.70, .088), (.715, .066), (.80, .058), (.835, .070), (.85, .086), (.865, .090), (.90, .088), (.94, .070), (.97, .042), (.985, .026), (1.0, .024), (1.015, .014), (1.018, 0)], (0, 0, 0), (0, 1, 0), I, 40); put(Y, sum((bit(.010, .42, .012, .003, I).at((.0765 * math.cos(a), .37, .0765 * math.sin(a)), rot(1, 90 - math.degrees(a))) for a in np.arange(10) * math.pi / 5), M()), 'flute'); put(Y, lathe([(.640, .0925), (.642, .0945), (.650, .0945), (.652, .0925)], 40, 1, 'PAINT:.45,.33,.06'), 'band')
        elif kind == 'steel': Y.turn([(0, 0), (0, .085), (.006, .085), (.010, .058), (.96, .057), (.99, .050), (1.002, .030), (1.004, 0)], (0, 0, 0), (0, 1, 0), 'METAL:.44,.45,.45', 36); put(Y, lathe([(.80, .0575), (.80, .0585), (.90, .0585), (.90, .0575)], 36, 1, 'PAINT:.62,.62,.58') + lathe([(.70, .0575), (.702, .0598), (.718, .0598), (.72, .0575)], 36, 1, 'DARK'), 'tape')
        elif kind == 'concrete': Y.turn([(0, 0), (0, .135), (.05, .130), (.78, .117), (.80, .112), (.815, .117), (.83, .112), (.87, .088), (.895, .045), (.90, 0)], (0, 0, 0), (0, 1, 0), 'CONCRETE:.33,.32,.29', 28)
        elif kind == 'verge': Y.turn([(0, 0), (0, .078), (.70, .072), (.94, .069), (.985, .050), (1.0, .020), (1.002, 0)], (0, 0, 0), (0, 1, 0), 'POLY:.020,.021,.022', 28); put(Y, lathe([(.72, .0722), (.72, .0735), (.86, .0722), (.86, .0705)], 28, 1, 'PAINT:.62,.62,.58') + bit(.048, .085, .008, .003, 'TAIL').at((0, .79, .0735)) + bit(.048, .085, .008, .003, 'HEAD:.8,.8,.8').at((0, .79, -.0735)), 'band')
        else: put(Y, loft([[(a, y, b) for a, b in sq(k, k, .12, 24)] for y, k in ((0, .074), (.40, .074), (.70, .074), (.703, .068), (.718, .068), (.721, .074), (.86, .074), (.905, .004))], 'WOODY:.24,.175,.105'), 'post', 30)
    return go
def guardrail(Y):
    g = 'GALV'
    for s in (1, -1): Y.turn([(0, .0), (0, .042), (.006, .042), (.008, .0245), (1.06, .0245), (1.068, .016), (1.07, 0)], (s * .97, 0, 0), (0, 1, 0), g, 20)
    put(Y, rod((-.97, 1.03, 0), (.97, 1.03, 0), .0215, g, 16) + rod((-.97, .17, 0), (.97, .17, 0), .0170, g, 14) + sum((rod((x, .17, 0), (x, 1.03, 0), .0068, g, 8) for x in np.linspace(-.865, .865, 17)), M()) + sum((ring((s * .955, y, 0), .024, .005, g, 0, 16, 6) for s in (1, -1) for y in (.17, 1.03)), M()), 'rail', 50)
def kneerail(Y):
    for x in (-.9, .9): put(Y, block(.052, .20, .052, .007, 'WOODY:.235,.17,.10').at((x, .195, 0)), 'post', 40); put(Y, bit(.050, .012, .135, .003, 'GALV').at((x, .442, 0)) + sum((bit(.050, .09, .004, .001, 'GALV').at((x, .395, s * .0665)) for s in (1, -1)), M()), 'strap')
    R = rot(0, 45); put(Y, sweep([(-1.0, .405, 0), (-.5, .405, 0), (0, .405, 0), (.5, .405, 0), (1.0, .405, 0)], [tuple(rot(2, 45)[:2, :2] @ np.array(p)) for p in sq(.046, .046, .12, 16)], 'WOODX:.27,.20,.12'), 'rail', 30)
def sheffield(Y):
    """three stands, each one tube bent twice and bolted down"""
    for z in (-1, 0, 1): put(Y, sweep([(-.35, .008, z), (-.35, .30, z), (-.35, .62, z)] + [(-.22 - .13 * math.cos(a), .62 + .13 * math.sin(a), z) for a in np.linspace(.2, math.pi / 2, 7)] + [(.22 + .13 * math.sin(a), .62 + .13 * math.cos(a), z) for a in np.linspace(0, math.pi / 2 - .2, 7)] + [(.35, .62, z), (.35, .30, z), (.35, .008, z)], round_(.0242, 16), 'METAL:.44,.45,.45', up=(0, 0, 1)), 'stand', 50); put(Y, sum((lathe([(0, .060), (.008, .060), (.010, .052), (.011, 0)], 24, 1, 'METAL:.40,.41,.41').at((x, 0, z)) + sum((lathe([(.010, .008), (.016, .008), (.018, 0)], 6, 1, 'GALV').at((x + .044 * math.cos(a), 0, z + .044 * math.sin(a))) for a in np.arange(3) * 2.094 + .4), M()) for x in (-.35, .35)), M()), 'foot'); put(Y, rod((-.35, .42, z), (.35, .42, z), .0125, 'METAL:.44,.45,.45', 12), 'bar')
def roadcab(w, h, deep, c, two):
    def go(Y):
        Y.box((-w / 2 - .04, 0, -deep / 2 - .04), (w / 2 + .04, .06, deep / 2 + .04), 'CONCRETE:.34,.33,.30', .012); Y.box((-w / 2, .06, -deep / 2), (w / 2, h - .06, deep / 2), c, .010); put(Y, loft([[(a, y, b) for a, b in sq(p, q, .08, 32)] for y, p, q in ((h - .07, w / 2 + .02, deep / 2 + .025), (h - .03, w / 2 + .025, deep / 2 + .03), (h - .010, w / 2 - .01, deep / 2 - .005), (h, w / 2 - .08, deep / 2 - .06))], c), 'hood', 40); z = deep / 2; D = ((-w / 2 + .012, -.004), (.004, w / 2 - .012)) if two else ((-w / 2 + .012, w / 2 - .012),)
        for a, b in D:
            Y.plate(box2(a, .10, b, h - .10, .006), z - .002, z + .012, c, .004, 'xy'); m = (a + b) / 2; put(Y, sum((bit((b - a) * .55, .006, .011, .002, c).at((m, y, z + .0145), rot(0, 35)) for y in [*np.arange(.16, .30, .018), *np.arange(h - .30, h - .15, .018)]), M()), 'vents')
        put(Y, lathe([(0, .018), (.004, .018), (.007, .013), (.007, 0)], 18, 2, 'METAL').at((.045 if two else w / 2 - .06, h * .55, z + .012)) + bit(.022, .10, .018, .005, 'DARK').at((.045 if two else w / 2 - .06, h * .47, z + .020)), 'lock'); Y.plate(box2(-w / 2 + .05, h * .70, -w / 2 + .17, h * .75, .003), z + .0122, z + .0132, 'POLY:.60,.58,.50', .0003, 'xy'); rr = np.random.default_rng(3); put(Y, sum((bit(rr.uniform(.05, .10), rr.uniform(.05, .11), .0006, .0002, 'POLY:%.2f,%.2f,%.2f' % tuple(rr.uniform(.2, .55, 3))).at((rr.uniform(-w / 2 + .1, w / 2 - .1), rr.uniform(.6, h - .35), z + .0128), rot(2, rr.normal() * 14)) for _ in range(4 if two else 1)), M()), 'stickers')
    return go
def adpanel(Y): put(Y, loft([[(a, y, b) for a, b in sq(p, q, .15, 36)] for y, p, q in ((0, .48, .09), (.02, .48, .09), (.05, .45, .065), (.56, .45, .06))], SH), 'plinth', 40); Y.plate(box2(-.67, .55, .67, 2.60, .05), -.080, .080, SH, .018, 'xy', seg=3); put(Y, bit(1.20, .05, .165, .02, SH).at((0, 2.61, 0)), 'cap'); txt(Y, 'BRACK', (0, .615, .081), .050, 'PAINT:.55,.55,.52', .002)
def steelbench(Y):
    m = 'METAL:.44,.45,.45'
    for x in (-.68, .68): put(Y, curve([(x, .02, -.20), (x, .10, -.17), (x, .38, -.15), (x, .425, -.10), (x, .425, .10), (x, .38, .15), (x, .10, .17), (x, .02, .20)], .024, m, 14, 8) + sum((bit(.075, .012, .10, .003, m).at((x, .006, s * .20)) for s in (1, -1)), M()), 'leg', 50)
    put(Y, sum((rod((-.90, y, z), (.90, y, z), .0135, m, 14) for z, y in zip(np.linspace(-.20, .20, 9), (.452, .457, .458, .458, .458, .458, .458, .457, .452))), M()) + sum((curve([(s * .90, .452, -.20), (s * .935, .452, -.16), (s * .935, .452, .16), (s * .90, .452, .20)], .0135, m, 12, 8) for s in (1, -1)), M()), 'slats', 50)
def telegraph(Y):
    c = 'WOODY:.125,.090,.060'; Y.turn([(0, .0), (0, .140), (1.5, .128), (4, .113), (6, .102), (8.35, .090), (8.38, .07), (8.40, 0)], (0, 0, 0), (0, 1, 0), c, 24, 'pole'); put(Y, sum((curve([((.1 if i % 2 == 0 else -.1), 3.0 + .5 * i, 0), ((.22 if i % 2 == 0 else -.22), 3.0 + .5 * i, 0), ((.245 if i % 2 == 0 else -.245), 3.03 + .5 * i, 0)], .0105, 'GALV', 8, 6) for i in range(10)), M()), 'steps', 50); Y.turn([(7.68, .10), (7.685, .17), (7.70, .185), (7.74, .185), (7.755, .17), (7.76, .10)], (0, 0, 0), (0, 1, 0), 'GALV', 32, 'ring'); put(Y, sum((lathe([(7.76, .010), (7.80, .010), (7.805, .022), (7.83, .024), (7.845, .014), (7.86, .018), (7.875, .010), (7.88, 0)], 12, 1, 'GLOSS:.35,.34,.31').at((.165 * math.cos(a), 0, .165 * math.sin(a))) for a in np.arange(10) * math.pi / 5), M()), 'pots')
    put(Y, block(.11, .17, .055, .016, 'POLY:.045,.047,.05').at((0, 7.05, .150)) + curve([(.05, 6.9, .15), (.06, 6.6, .125), (.03, 5.0, .118), (.03, 2.6, .132), (.03, .0, .145)], .011, 'RUBBER', 8, 20), 'box'); put(Y, bit(.10, .14, .002, .0005, 'POLY:.58,.42,.03').at((0, 2.25, .1275)) + bit(.07, .05, .003, .0005, 'METAL:.45,.45,.44').at((0, 1.72, .1295)), 'plate'); put(Y, sum((lathe([(y, .1005), (y, .1035), (y + .025, .1030), (y + .025, .1000)], 24, 1, 'GALV') for y in (6.2, 6.7)), M()), 'bands')
def signpost(w, h, y):
    def go(Y): put(Y, lathe([(0, .0), (0, .048), (.03, .048), (.045, .0385), (y + h + .04, .0382), (y + h + .055, .030), (y + h + .058, 0)], 24, 1, 'PAINT:.17,.175,.18'), 'post'); Y.plate(box2(-w / 2 - .006, y - .006, w / 2 + .006, y + h + .006, .030), .0435, .0498, 'METAL:.36,.37,.37', .002, 'xy', seg=3); put(Y, sum((bit(w * .8, .030, .012, .003, 'GALV').at((0, y + h * k, .038)) + ring((0, y + h * k, 0), .0400, .0045, 'GALV', 1, 22, 6) for k in (.22, .78)), M()), 'clip')
    return go
def aboard(Y):
    f = 'WOODY:.045,.030,.022'
    for k in (1, -1):
        R = rot(0, -k * 12.65); c = V(0, .51, k * .1235); at = lambda m: m.at(c, R); put(Y, at(block(.285, .475, .006, .001, 'PAINT:.016,.017,.018')) + at(sum((block(.019, .50, .0125, .004, f).at((s * .287, 0, 0)) for s in (1, -1)), M()) + sum((block(.27, .019, .0125, .004, f.replace('WOODY', 'WOODX')).at((0, y, 0)) for y in (-.455, .481)), M())), 'board', 40)
    put(Y, sum((bit(.05, .020, .045, .003, 'METAL:.45,.36,.15').at((x, 1.005, 0)) for x in (-.18, .18)), M()) + sum((curve([(s * .27, .32, -.17), (s * .27, .27, 0), (s * .27, .32, .17)], .0025, 'POLY:.35,.33,.28', 5, 10) for s in (1, -1)), M()), 'hinge')
def roadbarrier(Y):
    for s in (1, -1): Y.box((s * .85 - .04, 0, -.08), (s * .85 + .04, 1.06, 0), 'GALV', .007); Y.box((s * .85 - .045, 1.055, -.085), (s * .85 + .045, 1.07, .005), 'PLASTIC', .004)
    for y in (.42, .80):
        for i in range(8): put(Y, block(.1495, .10, .011, .0015, 'PAINT:.34,.022,.020' if i % 2 == 0 else 'PAINT:.60,.60,.56').at((-1.05 + .3 * i, y + .10, .012)), 'board', 40)
        put(Y, sum((lathe([(0, .012), (.004, .012), (.008, .007), (.009, 0)], 10, 2, 'GALV').at((s * .85, y + d, .023)) for s in (1, -1) for d in (.05, .15)), M()), 'bolt'); put(Y, sum((lathe([(0, .030), (.006, .030), (.008, .026), (.008, 0)], 24, 2, 'TAIL').at((s * .97, y + .1, .023)) for s in (1, -1)), M()), 'reflector')
def trolley(Y):
    """Ardly's, and a long way from it"""
    w = 'GALV'; m = M(); T = [(.285, .97, -.40), (.215, .98, .43)]; 
    R_ = lambda t: (.19 + .075 * t, .50 + .47 * t); 
    for t in np.linspace(0, 1, 9): a, y = R_(t); q = [(-a, y, -.37 - .03 * t), (a, y, -.37 - .03 * t), (a * .80, y, .33 + .10 * t), (-a * .80, y, .33 + .10 * t)]; m = m + sweep(q, round_(.0026 if 0 < t < 1 else .0055, 6), w, closed=True, caps=False)
    for s in (1, -1):
        for u in np.linspace(0, 1, 19): f = lambda t: (s * R_(t)[0] * (1 - .20 * u), R_(t)[1], (-.37 - .03 * t) * (1 - u) + (.33 + .10 * t) * u); m = m + rod(f(0), f(1), .0022, w, 5)
    for u in np.linspace(-1, 1, 11): m = m + rod((u * R_(0)[0] * .8, .50, .33), (u * R_(1)[0] * .8, .97, .43), .0022, w, 5) + rod((u * R_(0)[0], .50, -.37), (u * R_(1)[0], .97, -.40), .0022, w, 5) + rod((u * .19, .50, -.37), (u * .152, .50, .33), .0022, w, 5)
    put(Y, m, 'basket', 70)
    for s in (1, -1): put(Y, curve([(s * .27, 1.00, -.44), (s * .25, .80, -.42), (s * .215, .46, -.38), (s * .225, .17, -.34), (s * .19, .14, .0), (s * .15, .14, .38)], .0115, w, 12, 9), 'frame', 50); [(Y.turn([(-.014, 0), (-.014, .045), (-.018, .052), (-.014, .062), (.014, .062), (.018, .052), (.014, .045), (.014, 0)], (x, .062, z), (1, 0, 0), 'RUBBER:.05,.05,.052', 24, 'castor'), put(Y, sum((bit(.004, .09, .03, .001, 'GALV').at((x + k * .021, .095, z)) for k in (1, -1)), M()) + bit(.046, .006, .04, .002, 'GALV').at((x, .139, z)))) for x, z in ((s * .215, -.33), (s * .15, .37))]
    put(Y, rod((-.27, 1.0, -.44), (.27, 1.0, -.44), .0155, 'POLY:.04,.16,.08', 16) + bit(.20, .045, .05, .010, 'POLY:.04,.16,.08').at((0, 1.0, -.44)) + rod((-.19, .14, 0), (.19, .14, 0), .009, w, 10) + rod((-.15, .14, .36), (.15, .14, .36), .009, w, 10), 'handle', 50)
def trough(Y):
    """a slatted planter; what grows in it is the town's own (Renewed stands it in)"""
    for s in (1, -1): put(Y, sum((plank(.75, .060, .014, .004, 'WOODX:%.3f,%.3f,%.3f' % c).at((0, .13 + .130 * k, s * .245)) for k, c in enumerate(((.235, .165, .095), (.27, .19, .11), (.215, .15, .088), (.255, .18, .105)))), M()), 'slat', 40); put(Y, sum((plank(.014, .060, .232, .004, 'WOODZ:.24,.17,.10').at((s * .736, .13 + .130 * k, 0)) for k in range(4)), M()), 'end', 40); put(Y, block(.033, .30, .012, .004, 'WOODY:.19,.135,.08').at((s * .70, .30, .271)) + block(.033, .30, .012, .004, 'WOODY:.19,.135,.08').at((s * .70, .30, -.271)) + plank(.80, .013, .040, .004, 'WOODX:.26,.185,.108').at((0, .600, s * .245)), 'post', 40)
    Y.box((-.72, .40, -.225), (.72, .50, .225), 'SOIL:.05,.035,.025', .02)
K3 = dict(kt_shelter=shelter(3.9, 1.30, False), kt_shelter_slim=shelter(3.0, .95, True), kt_stop=stop, **{'kt_boll_' + k: boll(k) for k in ('iron', 'steel', 'concrete', 'verge', 'timber')}, kt_guard=guardrail, kt_knee=kneerail, kt_cycles=sheffield, kt_cab=roadcab(.80, 1.45, .45, 'PAINT:.030,.075,.050', True), kt_cab_s=roadcab(.45, 1.05, .30, 'PAINT:.20,.21,.21', False), kt_ad=adpanel, kt_steelbench=steelbench, kt_pole=telegraph, kt_sign_45=signpost(.45, .45, 2.1), kt_sign_60=signpost(.60, .42, 1.5), kt_sign_30=signpost(.30, .30, 2.1), kt_sign_dog=signpost(.30, .30, 1.6), kt_sign_private=signpost(.60, .45, 1.5), kt_aboard=aboard, kt_barrier=roadbarrier, kt_trolley=trolley, kt_trough=trough)
MAKES = dict(st_bin_green=wheelie(GN, 'POLY:.040,.130,.058', 'BRACK COUNCIL'), st_bin_blue=wheelie(GY, 'POLY:.030,.085,.24', 'PAPER CANS GLASS'), st_airer=airer4(2.68, 0, 5), st_airer_small=airer4(1.48, 0, 8), st_picnic=picnic, st_pallet=pallet_, st_swing=swing, st_bbq=kettle('GLOSS:.018,.018,.020', 1), st_bbq_red=kettle('GLOSS:.13,.012,.012', 2), st_grit=grit, st_trade=tradebin('GALV', 'POLY:.030,.085,.24'), st_trade_g=tradebin('PAINT:.035,.11,.060', 'POLY:.035,.11,.060'))
MAKES.update(B2)
MAKES.update(K3)
