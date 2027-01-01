"""The inside of a pub as you'd find it on a Tuesday (Leeko, 1 January 2027: "the interior of the pubs is 5/10, needs more furnishings, seats where NPCs will sit, toilets etc"): booths with coloured glass over them, wheelback
chairs, screens between one lot and the next, a telly with the match on, cast radiators, what piles up on a bar, and the ladies' and the gents'. Ids trade.pb_*, home.pubtelly. Floor things stand centred, front at +z; wall things
back at z = 0. Seats 450 to 470 high, tables 730: so whoever sits there fits."""
from pubfit import *
import home
RED2, GRN2, TAN2 = 'SEAT:.155,.016,.022', 'SEAT:.022,.070,.045', 'SEAT:.17,.085,.035'; TILE, GROUT, LAM = 'GLOSS:.52,.52,.49', 'POLY:.20,.20,.19', 'POLY:.13,.050,.040'
def turned(h, r, x, z, m, y=0, splay=(0, 0)):
    """a turned leg: vase, rings and a taper"""
    p = ((0, .55), (.03, .62), (.10, .72), (.30, 1.0), (.42, .72), (.45, .95), (.48, .95), (.51, .66), (.60, .88), (.78, 1.05), (.90, .78), (1, .80)); q = lathe([(h * a, r * b) for a, b in p] + [(h, 0)], 14, 1, m); a = math.degrees(math.atan2(splay[1], h)); b = math.degrees(math.atan2(-splay[0], h)); return q.at((0, -h, 0)).at((x, y + h, z), rot(0, -a) @ rot(2, -b) if any(splay) else None)
def button(w, h, at, R_, c, n, m): return sum((lathe([(0, .013), (.005, .010), (.007, 0)], 10, 2, c).at((-w / 2 + w * (i + .5 + .5 * (j % 2)) / n, h * (j + .7) / m, .0)).at(at, R_) for j in range(m) for i in range(n) if i + .5 + .5 * (j % 2) < n - .1), M())
def leaded(Y, x0, x1, y0, y1, z, seed=1):
    """coloured glass in lead: a border, a diamond in the middle, and what the glazier had left"""
    rr = np.random.default_rng(seed); cs = ('GLOSS:.20,.03,.025', 'GLOSS:.03,.11,.05', 'GLOSS:.34,.20,.03', 'GLOSS:.04,.07,.17'); b = .055; lead = 'METAL:.13,.135,.14'; Y.box((x0, y0, z - .002), (x1, y1, z + .002), 'GLASS', .0003); pieces = M(); n = max(2, int((x1 - x0) / .11))
    for i in range(n):
        a, c = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
        for s, e in ((y0, y0 + b), (y1 - b, y1)): pieces = pieces + bit(c - a - .004, b - .004, .006, .001, cs[(i + int(s * 10)) % 4]).at(((a + c) / 2, (s + e) / 2, z))
    Y.mesh(pieces, 'panes', fix=False); cx, cy, r = (x0 + x1) / 2, (y0 + y1) / 2, min(y1 - y0, x1 - x0) * .28; Y.mesh(loft([[(cx + r * 1.2 * a, cy + r * c, z + q) for a, c in ((0, -1), (1, 0), (0, 1), (-1, 0))] for q in (-.0035, .0035)], cs[0]), 'diamond', fix=False)
    l = [((x0, y0 + b), (x1, y0 + b)), ((x0, y1 - b), (x1, y1 - b))] + [((x0 + (x1 - x0) * i / n, s), (x0 + (x1 - x0) * i / n, e)) for i in range(1, n) for s, e in ((y0, y0 + b), (y1 - b, y1))] + [((cx, y0 + b), (cx, cy - r)), ((cx, cy + r), (cx, y1 - b)), ((x0, cy), (cx - r * 1.2, cy)), ((cx + r * 1.2, cy), (x1, cy)), ((cx, cy - r), (cx + r * 1.2, cy)), ((cx + r * 1.2, cy), (cx, cy + r)), ((cx, cy + r), (cx - r * 1.2, cy)), ((cx - r * 1.2, cy), (cx, cy - r))]
    put(Y, sum((rod((*a, z), (*c, z), .0045, lead, 6) for a, c in l), M()), 'lead')
def bench(Y, z, f, w, c):
    """one side of a booth: its back at z, facing f"""
    Y.box((-w / 2, 0, min(z + f * .06, z + f * .46)), (w / 2, .10, max(z + f * .06, z + f * .46)), DKV_, .004); Y.box((-w / 2, .10, min(z, z + f * .50)), (w / 2, .33, max(z, z + f * .50)), DKV_, .006); [Y.box((x - .18, .135, min(z + f * .50, z + f * .508)), (x + .18, .295, max(z + f * .50, z + f * .508)), MAH, .005) for x in (-w / 4, w / 4)]
    Y.mesh(soft(w - .012, .15, .50, .05, c, 10, (0, .012, 0), .012).at((0, .400, z + f * .27)), 'seat', sharp=75, fix=False); R_ = rot(0, -f * 8) @ (np.eye(3) if f > 0 else rot(1, 180)); Y.mesh(soft(w - .012, .62, .12, .045, c, 10, (0, 0, .014)).at((0, .79, z + f * .085), rot(0, -f * 8)), 'back', sharp=75, fix=False)
    Y.mesh(button(w, .55, (0, .53, z + f * (.085 + .065)), rot(0, -f * 8) @ (np.eye(3) if f > 0 else rot(1, 180)), 'SEAT:.07,.008,.012', 7, 3), 'buttons', fix=False); Y.box((-w / 2, 0, min(z - f * .03, z + f * .025)), (w / 2, 1.12, max(z - f * .03, z + f * .025)), DKV_, .004); Y.box((-w / 2 - .01, 1.12, z - .035), (w / 2 + .01, 1.155, z + .035), MAH, .006)
DKV_ = MAHV
def pubtop(Y, w, d, y=.735):
    Y.plate(box2(-w / 2, -d / 2, w / 2, d / 2, .035, 4), y - .032, y, MAH, .006, 'xz', seg=3); I = 'CAST:.02,.02,.022'
class Quarter:
    """what's made looking along z, turned to look along x, so its closed end's to the wall"""
    def __init__(s, Y): s.Y = Y; s.col = Y.col
    def w(s, m): return m.replace('WOODX', '~').replace('WOODZ', 'WOODX').replace('~', 'WOODZ') if isinstance(m, str) else m
    def mesh(s, m, *a, **k): q = m.at((0, 0, 0), rot(1, 90)); q.m = [s.w(v) for v in q.m] if isinstance(q.m, list) else s.w(q.m); return s.Y.mesh(q, *a, **k)
    def box(s, a, b, m, *r, **k): p, q = (a[2], a[1], -b[0]), (b[2], b[1], -a[0]); return s.Y.box(tuple(map(min, p, q)), tuple(map(max, p, q)), s.w(m), *r, **k)
    def plate(s, P, a, b, m, bev, ax, **k): return s.Y.plate([(z, -x) for x, z, *_ in P][::1], a, b, s.w(m), bev, ax, **k)
def booth(c, seed):
    """two high backs facing over a table, coloured glass along the top, a lamp. 1.20 along the wall side to side; you get in from the front"""
    def go(Y):
        Y = Quarter(Y); w = 1.24; H = .96; bench(Y, -H, 1, w, c); bench(Y, H, -1, w, c)
        for s in (1, -1):
            z = s * H; leaded(Y, -w / 2 + .05, w / 2 - .05, 1.19, 1.50, z, seed + s); Y.box((-w / 2, 1.50, z - .028), (w / 2, 1.545, z + .028), MAH, .006); Y.box((-w / 2 - .01, 1.545, z - .04), (w / 2 + .01, 1.565, z + .04), MAH, .006)
            for x in (-w / 2 + .02, w / 2 - .02): Y.box((x - .028, 0, z - .032), (x + .028, 1.56, z + .032), DKV_, .005)
            put(Y, lathe([(1.56, .036), (1.575, .038), (1.585, .020), (1.60, .032), (1.63, .036), (1.66, .022), (1.672, 0)], 16, 1, MAHV).at((w / 2 - .02, 0, z)))
        pubtop(Y, 1.10, .68); I = 'CAST:.02,.02,.022'
        for x in (-.36, .36): put(Y, rod((x, .06, 0), (x, .71, 0), .026, I, 14) + lathe([(.10, .05), (.13, .045), (.16, .03)], 16, 1, I).at((x, 0, 0)) + sum((bar([(x, .10, 0), (x, .09, s * .14), (x, .035, s * .24), (x, .012, s * .29)], .017, I, 12, 10) for s in (1, -1)), M())); Y.box((x - .05, .69, -.24), (x + .05, .705, .24), I, .002)
        put(Y, bit(.095, .003, .095, .001, 'PADDING:.42,.38,.30').at((-.30, .7365, .17), rot(1, 12)) + bit(.095, .003, .095, .001, 'PADDING:.42,.38,.30').at((.22, .7365, -.16), rot(1, -20)) + bit(.095, .003, .095, .001, 'PADDING:.14,.03,.03').at((.25, .7395, -.14), rot(1, 30)), 'mats'); put(Y, lathe([(0, 0), (0, .030), (.05, .033), (.055, 0)], 14, 1, 'GLOSS:.28,.02,.015').at((.44, .735, .03)) + lathe([(0, 0), (0, .030), (.05, .033), (.055, 0)], 14, 1, 'GLOSS:.22,.08,.01').at((.44, .735, -.05)), 'sauce')
    return go
def chair_(c):
    def go(Y):
        """a wheelback, polished by a hundred years of trousers"""
        m, mz = MAHV, 'WOODZ:.13,.060,.026'; P = [(x, z) for x, z in fillet([(-.21, .20), (.21, .20), (.185, -.19), (-.185, -.19)], .06, 6)]; Y.plate(P, .435, .462, m, .008, 'xz', seg=3); Y.mesh(soft(.36, .035, .34, .015, c, 8, (0, .006, 0)).at((0, .475, .01)), 'pad', sharp=75, fix=False); legs = sum((turned(.437, .021, sx * .135, sz * .13, m, 0, (sx * .055, sz * .05)) for sx in (1, -1) for sz in (1, -1)), M())
        # the legs stand out at the foot
        put(Y, legs, 'legs'); put(Y, rod((-.165, .16, -.16), (-.165, .17, .165), .011, mz, 8) + rod((.165, .16, -.16), (.165, .17, .165), .011, mz, 8) + rod((-.165, .165, 0), (.165, .165, 0), .011, m, 8)); hoop = [(.175 * math.cos(t) * (1.02 if 0 < math.sin(t) else 1), .46 + (.02 if k in (0, 24) else 0) + .46 * max(0, math.sin(t)) ** .62, -.17 - .115 * max(0, math.sin(t)) ** .62) for k, t in enumerate(np.linspace(0, math.pi, 25))]; put(Y, tubeq(smoothline(hoop, 50), .0125, 10, m, up=(0, 0, 1)), 'hoop')
        sp = M()
        for x in (-.115, -.075, .075, .115): top = .46 + .46 * (1 - (x / .18) ** 2) ** .36; sp = sp + rod((x * .85, .455, -.165), (x, top, -.17 - .115 * (top - .46) / .46), .0065, m, 7)
        put(Y, sp, 'sticks'); R_ = rot(0, -14); sl = blade([(-.045, -.22), (.045, -.22), (.030, -.10), (.050, .0), (.030, .10), (.045, .22), (-.045, .22), (-.030, .10), (-.050, 0), (-.030, -.10)], .009, m).at((0, .675, -.222), R_); put(Y, sl + ring((0, 0, 0), .034, .006, m, 2, 22, 6).at((0, .675, -.214), R_) + sum((rod((0, 0, 0), (.034 * math.cos(a), .034 * math.sin(a), 0), .003, 'POLY:.03,.015,.01', 5).at((0, .675, -.214), R_) for a in np.arange(6) * math.tau / 6), M()), 'splat')
    return go
def screen(Y):
    """a partition between one lot and the next: panelled to the waist, coloured glass over it"""
    w = 1.50; Y.box((-w / 2, 0, -.03), (w / 2, .98, .03), DKV_, .004); [Y.mesh(door_(.44, .68, 'shaker', DKV_).at((-.48 + .48 * i, .17, s * .045), rot(1, 0 if s > 0 else 180)), 'panel') for i in range(3) for s in (1, -1)]; [Y.box((-w / 2, 0, min(s * .03, s * .046)), (w / 2, .13, max(s * .03, s * .046)), MAH, .004) for s in (1, -1)]; Y.box((-w / 2 - .01, .98, -.05), (w / 2 + .01, 1.02, .05), MAH, .007)
    for i in range(3): leaded(Y, -w / 2 + .06 + .475 * i, -w / 2 + .495 + .475 * i, 1.03, 1.52, 0, 10 + i)
    for i in range(4): x = -w / 2 + .03 + .48 * i; Y.box((x - .024, 1.02, -.024), (x + .024, 1.53, .024), DKV_, .004)
    Y.box((-w / 2 - .01, 1.53, -.045), (w / 2 + .01, 1.575, .045), MAH, .007)
    for x in (-w / 2, w / 2): Y.box((x - .04, 0, -.05), (x + .04, 1.60, .05), DKV_, .006); put(Y, lathe([(1.60, .045), (1.62, .050), (1.63, .026), (1.66, .044), (1.70, .046), (1.74, .026), (1.755, 0)], 18, 1, MAHV).at((x, 0, 0)))
def radiator(Y):
    """cast iron, painted so often the columns have met"""
    c = 'PAINT:.46,.44,.37'; n = 12; m = M()
    for i in range(n):
        x = (i - (n - 1) / 2) * .062
        for z in (.055, .105, .155): m = m + rod((x, .13, z), (x, .70, z), .0165, c, 9)
        m = m + tubeq(smoothline([(x, .13, .05), (x, .095, .075), (x, .09, .105), (x, .095, .135), (x, .13, .16)], 10), .021, 9, c, up=(1, 0, 0)) + tubeq(smoothline([(x, .70, .05), (x, .745, .075), (x, .755, .105), (x, .745, .135), (x, .70, .16)], 10), .021, 9, c, up=(1, 0, 0))
    put(Y, m, 'columns', 55); w = (n - 1) / 2 * .062; put(Y, sum((lathe([(0, .030), (.06, .030)], 12, 1, c).at((x, y, .105), rot(2, 90)) for y in (.11, .73) for x in (-w, w)), M()) + sum((rod((x, 0, z), (x, .11, z), .014, c, 8) + lathe([(0, .026), (.02, .020)], 10, 1, c).at((x, 0, z)) for x in (-w, w) for z in (.06, .15)), M())); put(Y, rod((w + .06, .0, .105), (w + .06, .11, .105), .0105, 'METAL:.50,.32,.16', 10) + rod((w + .06, .11, .105), (w, .11, .105), .0105, 'METAL:.50,.32,.16', 10) + lathe([(0, .016), (.02, .020), (.05, .019), (.055, 0)], 12, 1, 'POLY:.50,.50,.47').at((w + .06, .13, .105)) + rod((-w - .05, .0, .105), (-w - .05, .11, .105), .0105, 'METAL:.50,.32,.16', 10) + rod((-w - .05, .11, .105), (-w, .11, .105), .0105, 'METAL:.50,.32,.16', 10)); Y.box((-w - .10, .88, 0), (w + .10, .905, .215), MAH, .006); [Y.box((x - .012, .79, 0), (x + .012, .88, .17), MAHV, .004) for x in (-w + .05, w - .05)]
def coatstand(Y):
    """bentwood, and everybody's wet things"""
    m = MAHV; put(Y, rod((0, .05, 0), (0, 1.78, 0), .020, m, 14) + lathe([(1.78, .022), (1.80, .030), (1.83, .022), (1.845, 0)], 14, 1, m)); rr = np.random.default_rng(12)
    for k in range(4): a = k * math.pi / 2 + .4; c, s = math.cos(a), math.sin(a); put(Y, bar([(0, .42, 0), (.06 * c, .24, .06 * s), (.20 * c, .06, .20 * s), (.29 * c, .012, .29 * s)], .013, m, 18, 9) + bar([(.015 * c, 1.52, .015 * s), (.09 * c, 1.58, .09 * s), (.19 * c, 1.66, .19 * s), (.17 * c, 1.76, .17 * s)], .010, m, 16, 9) + bar([(.015 * c, 1.44, .015 * s), (.07 * c, 1.42, .07 * s), (.12 * c, 1.47, .12 * s)], .009, m, 10, 8))
    put(Y, ring((0, .48, 0), .17, .008, m, 1, 30, 7) + ring((0, .10, 0), .17, .010, m, 1, 30, 7))
    for k, (c_, L, w) in enumerate((('BAG:.035,.045,.065', .98, .23), ('BAG:.12,.10,.065', .86, .25), ('BAG:.15,.03,.03', .74, .20))):
        a = k * math.pi / 2 + .4; ca, sa = math.cos(a), math.sin(a); P = np.zeros((16, 33, 3))
        for j in range(16):
            t = j / 15; ww = (.055 + (w - .055) * min(1, t * 3.4) ** .7) * (1 + .18 * t); dd = (.035 + .075 * min(1, t * 2.6)) * (1 - .22 * t)
            for i in range(33): q = math.tau * i / 32; f = 1 + (.16 * t) * math.sin(q * 7 + k * 2) + .05 * math.sin(q * 3 + j * .5); P[j, i] = (ww * math.cos(q) * f, 1.63 - L * t ** 1.05, dd * math.sin(q) * f)
        mm = turned_sheet(P, c_).at((0, 0, 0), rot(1, 90 - math.degrees(a))) if False else sheet(P, c_); Y.mesh((mm + mm.at((0, -.001, 0)).flip()).at((.155 * ca, 0, .155 * sa), rot(1, -math.degrees(a) + 90)), 'coat', fix=False, sharp=80)
        for s in (1, -1): Y.mesh(tubeq(smoothline([(s * .10, 1.52, 0), (s * (w * .95), 1.36, .02), (s * (w * 1.08), 1.12, .035), (s * (w * 1.04), .98, .05)], 12), [.045] * 3 + [.05] * 6 + [.046] * 3 if False else .047, 12, c_, up=(0, 0, 1)).at((.155 * ca, 0, .155 * sa), rot(1, -math.degrees(a) + 90)), 'sleeve', fix=False, sharp=80)
    a = 3 * math.pi / 2 + .4; Y.mesh(lathe([(0, .105), (.004, .135), (.010, .137), (.014, .10), (.05, .098), (.085, .085), (.095, .04), (.096, 0)], 26, 1, 'BAG:.10,.085,.06').at((.17 * math.cos(a), 1.73, .17 * math.sin(a)), rot(0, 12)), 'cap'); put(Y, rod((-.12, .07, -.06), (-.15, .88, -.04), .008, 'METAL:.35,.36,.36', 8) + lathe([(0, .006), (.06, .020), (.35, .030), (.60, .022), (.63, .010)], 12, 1, 'BAG:.02,.03,.06').at((-.122, .13, -.058), rot(2, 2)) + bar([(-.15, .88, -.04), (-.155, .95, -.04), (-.185, .97, -.04), (-.20, .93, -.04)], .010, MAHV, 10, 8), 'umbrella')
def hungcoats(v):
    """the hooks in the hall, and everybody's things on them: a parka, a kid's coat, a mac, a bag for life, a dog lead"""
    def go(Y):
        home.coathooks(Y); rr = np.random.default_rng(40 + v); xs = np.linspace(-.32, .32, 5); cols = [['BAG:.05,.065,.045', 'BAG:.22,.03,.035', 'BAG:.035,.05,.09'], ['BAG:.16,.13,.085', 'BAG:.03,.03,.035', 'BAG:.05,.13,.17'], ['BAG:.06,.06,.065', 'BAG:.24,.15,.03', 'BAG:.11,.05,.085']][v]
        for k, (i, L, w) in enumerate((([0, 1, 0][v], .98, .215), ([2, 3, 2][v], .56, .165), ([3, 4, 4][v], .86, .205))):
            x0 = xs[i]; P = np.zeros((20, 41, 3)); c = cols[k]; off = k * 2.1 + v
            for j in range(20):
                u = j / 19; ww = (.030 + (w - .030) * min(1, u * 4.0) ** .62) * (1 + .10 * u); dd = (.022 + .058 * min(1, u * 3.0)) * (1 - .20 * u)
                for q_ in range(41): q = math.tau * q_ / 40; f = 1 + .15 * u * math.sin(q * 8 + off) + .05 * math.sin(q * 3 + j * .45 + off); P[j, q_] = (x0 + .012 * math.sin(u * 3 + off) + ww * math.cos(q) * f, 1.645 - L * u ** 1.05, .083 + dd * math.sin(q) * f)
            m = sheet(P, c); Y.mesh(m + m.at((0, -.001, 0)).flip(), 'coat', fix=False, sharp=80)
            for s in (1, -1): Y.mesh(tubeq(smoothline([(x0 + s * .07, 1.565, .083), (x0 + s * w * .86, 1.44, .10), (x0 + s * w * .98, 1.645 - L * .42, .115), (x0 + s * w * .92, 1.645 - L * .62, .128)], 14), .040 if k != 1 else .032, 12, c, up=(0, 0, 1)), 'sleeve', fix=False, sharp=80)
            Y.mesh(tubeq(smoothline([(x0 - .055, 1.60, .10), (x0 - .03, 1.56, .14), (x0, 1.545, .152), (x0 + .03, 1.56, .14), (x0 + .055, 1.60, .10)], 12), .022, 10, ['BAG:.30,.26,.19', c, c][k], up=(0, 1, 0)), 'collar', fix=False, sharp=80); 
            def face(q, u, out=0): ww = (.030 + (w - .030) * min(1, u * 4.0) ** .62) * (1 + .10 * u); dd = (.022 + .058 * min(1, u * 3.0)) * (1 - .20 * u); f = 1 + .15 * u * math.sin(q * 8 + off) + .05 * math.sin(q * 3 + u * 19 * .45 + off); return (x0 + .012 * math.sin(u * 3 + off) + ww * math.cos(q) * f, 1.645 - L * u ** 1.05, .083 + dd * math.sin(q) * f + out)
            H_ = math.pi / 2; put(Y, tubeq([face(H_, u, .002) for u in np.linspace(.14, .985, 26)], .0042, 7, 'METAL:.34,.33,.30' if k else 'BAG:.02,.02,.02', up=(1, 0, 0)), 'zip'); dark = 'BAG:' + ','.join('%.3f' % (float(n) * .72) for n in c[4:].split(','))
            for s in (1, -1):
                Q = np.array([[face(H_ - s * a_, u, .006) for a_ in np.linspace(.38, .92, 9)] for u in np.linspace(.60, .66, 4)]); m = sheet(Q, dark); Y.mesh(m + m.at((0, 0, -.001)).flip(), 'flap', fix=False, sharp=80); Y.mesh(tubeq([face(H_ - s * a_, .665, .005) for a_ in np.linspace(.38, .92, 9)], .0035, 6, dark, up=(0, 0, 1)), 'welt', fix=False, sharp=80); put(Y, lathe([(0, .008), (.004, .008), (.005, 0)], 12, 1, BR).at(face(H_ - s * .65, .645, .006), rot(0, 90)), 'popper')
            Y.mesh(tubeq([face(q, .995, 0) for q in np.linspace(0, math.pi, 30)], .005, 7, dark, up=(0, 1, 0)), 'hem', fix=False, sharp=80)
            if k != 2: put(Y, sum((rod(face(H_ + .10, u, .010), face(H_ - .10, u, .010), .006, 'GLOSS:.10,.055,.02', 8) for u in np.linspace(.20, .74, 5)), M()), 'toggles')
        x = xs[[1, 2, 1][v]]
        if v == 1: put(Y, ring((x, 1.50, .075), .10, .005, 'BAG:.22,.03,.035', 2, 26, 7) + rod((x, 1.40, .075), (x + .02, 1.05, .07), .005, 'BAG:.22,.03,.035', 7) + lathe([(0, .004), (.03, .008), (.05, .004)], 10, 1, BR).at((x + .02, 1.00, .07)), 'lead')
        else:
            P = np.array([[(x + (.13 + .03 * u) * math.cos(q) * (1 + .05 * math.sin(q * 5 + u * 4)), 1.36 - .40 * u, .075 + (.018 + .045 * u) * math.sin(q) * (1 + .12 * math.sin(q * 6 + u * 7))) for q in np.linspace(0, math.tau, 33)] for u in np.linspace(0, 1, 12)]); c = 'BAG:.38,.20,.02' if v == 0 else 'BAG:.06,.17,.09'; m = sheet(P, c); Y.mesh(m + m.at((0, -.001, 0)).flip(), 'bag', fix=False, sharp=80); put(Y, bar([(x - .06, 1.36, .088), (x - .045, 1.50, .085), (x, 1.63, .08), (x + .045, 1.50, .085), (x + .06, 1.36, .088)], .006, c, 16, 7), 'handle')
    return go
def barstuff(Y):
    """what's always on the bar: towel, mats, nuts on a card, a tin for the lifeboat, straws, yesterday's paper"""
    Y.mesh(cloth(sheet(np.array([[(x, .006 + .0022 * math.sin(x * 60) + .002 * math.sin(z * 50 + x * 9), z) for z in np.linspace(.15, -.06, 9)] for x in np.linspace(-.78, -.30, 24)]), 'CARPET:.13,.02,.025')), 'towel', fix=False, sharp=80); [Y.box((-.77, .009, z - .006), (-.31, .0105, z + .006), 'CARPET:.42,.30,.08', 0) for z in (.12, -.03)]
    Y.box((-.20, 0, -.10), (-.09, .012, .02), MAH, .003); put(Y, sum((bit(.094, .0032, .094, .001, 'PADDING:%.2f,%.2f,%.2f' % c).at((-.145 + .002 * math.sin(k * 3), .0145 + .0033 * k, -.04 + .002 * math.cos(k * 5)), rot(1, 3 * math.sin(k * 7))) for k, c in enumerate([(.42, .38, .30), (.16, .03, .03)] * 9)), M()), 'mats')
    Y.turn([(0, .055), (.004, .060), (.13, .060), (.14, .055), (.15, .030), (.152, 0)], (.05, 0, -.04), (0, 1, 0), 'GLOSS:.03,.07,.20', 30); Y.turn([(.045, .0606), (.105, .0606)], (.05, 0, -.04), (0, 1, 0), 'POLY:.50,.49,.45', 30); Y.box((.03, .150, -.0425), (.07, .1535, -.0375), BLK, 0); put(Y, lathe([(0, 0), (0, .034), (.11, .038), (.11, .035), (.01, .031)], 18, 1, 'CLEAR').at((.19, 0, -.06)) + sum((rod((.19 + .018 * math.cos(a), .01, -.06 + .018 * math.sin(a)), (.19 + .034 * math.cos(a + .3), .215, -.06 + .034 * math.sin(a + .3)), .0032, c, 6) for a, c in zip(np.arange(11) * .6, ['POLY:.45,.05,.05', 'POLY:.50,.50,.47', 'POLY:.03,.14,.30'] * 4)), M()), 'straws')
    w = .30; Y.box((.33, 0, -.075), (.33 + w, .010, .035), MAH, .003); [Y.box((x - .006, .01, -.045), (x + .006, .44, -.033), MAHV, .002) for x in (.345, .33 + w - .015)]; Y.box((.34, .05, -.039), (.33 + w - .01, .43, -.036), 'PADDING:.30,.06,.02', .001); put(Y, sum((soft(.078, .098, .020, .008, c, 5).at((.385 + .092 * i, .102 + .112 * j, -.024), rot(2, 2 * math.sin(i * 3 + j))) for i in range(3) for j in range(3) if (i, j) != (1, 0) for c in (('PADDING:.50,.34,.05', 'PADDING:.10,.16,.05', 'PADDING:.28,.05,.03')[j],)), M()), 'nuts')
    R_ = rot(1, -14); Y.mesh(sum((bit(.30, .0025, .21, .0006, 'PADDING:.40,.39,.36').at((.80, .004 + .003 * k, .02), rot(1, -14 + 2 * k)) for k in range(4)), M()), 'paper', fix=False); Y.box((.66, .0, .09), (.72, .075, .17), 'POLY:.03,.03,.033', .012); Y.box((.668, .035, .168), (.712, .066, .1715), 'GLOSS:.05,.09,.12', .002)
def brasses(Y):
    """what the landlord's mother left: a warming pan, a bugle, a strap of horse brasses"""
    put(Y, lathe([(0, .0), (.0, .135), (.018, .145), (.040, .130), (.052, .06), (.055, 0)], 34, 1, BR).at((-.44, 1.42, .0), rot(0, 90)) + ring((-.44, 1.42, .047), .085, .004, BR, 2, 34, 6) + ring((-.44, 1.42, .053), .045, .004, BR, 2, 26, 6) + rod((-.44, 1.555, .025), (-.44, 2.16, .025), .012, MAHV, 10) + ring((-.44, 2.185, .025), .018, .004, BR, 2, 16, 6))
    Y.box((-.030, 1.28, 0), (.030, 2.12, .006), 'POLY:.045,.022,.012', .002); rr = np.random.default_rng(2)
    for k in range(5): y = 2.02 - .165 * k; put(Y, lathe([(0, .0), (0, .050), (.006, .050), (.008, .046)], 26, 1, BR).at((0, y, .005), rot(0, 90)) + sum((rod((.0, y, .0125), (.036 * math.cos(a), y + .036 * math.sin(a), .0125), .0035, BR, 5) for a in np.arange(5 + k) * math.tau / (5 + k)), M()) + ring((0, y, .013), .038, .0035, BR, 2, 26, 6))
    P = [(.25, 1.76, .035), (.36, 1.80, .035), (.58, 1.80, .035), (.66, 1.74, .035), (.62, 1.67, .035), (.42, 1.67, .035), (.34, 1.735, .035), (.44, 1.795, .035), (.62, 1.79, .035), (.74, 1.76, .035)]; put(Y, tubeq(smoothline(P, 60), .0085, 10, BR, up=(0, 0, 1)) + lathe([(0, .0085), (.07, .014), (.12, .030), (.15, .060), (.152, .058), (.12, .026)], 24, 1, BR).at((.255, 1.765, .035), rot(2, 100)) + lathe([(0, .008), (.02, .008), (.03, .014), (.032, .004)], 14, 1, BR).at((.74, 1.76, .035), rot(2, -75))); put(Y, sum((rod((x, 1.79, 0), (x, 1.79, .04), .004, BR, 6) for x in (.40, .60)), M()))
def pubtelly(Y):
    """up in the corner on a bracket, the match on, sound off"""
    w, h = 1.24, .72; y = 1.62; R_ = rot(0, 9); at = lambda m: m.at((0, 0, 0), R_).at((0, y + h / 2, .17)); Y.mesh(at(bit(w, h, .035, .006, 'PLASTIC:.02,.02,.022')), 'set'); Y.mesh(at(home_pic('tv', (0, .006, .0185), (1, 0, 0), (0, 1, 0), w - .022, h - .036, (0, .06, 1, .94))), 'screen', fix=False); Y.mesh(at(bit(w * .62, h * .55, .05, .012, 'PLASTIC:.02,.02,.022').at((0, -.02, -.035))), 'hump'); Y.box((-.13, y + .17, 0), (.13, y + .55, .012), 'METAL:.10,.10,.105', .003); put(Y, rod((-.05, y + .36, .01), (-.05, y + .36, .13), .016, 'METAL:.10,.10,.105', 8) + rod((.05, y + .36, .01), (.05, y + .36, .13), .016, 'METAL:.10,.10,.105', 8) + bar([(.30, y + .05, .10), (.31, y - .08, .03), (.30, y - .30, .012), (.30, y - .75, .010)], .005, BLK, 14, 6))
def home_pic(*a): return home.pic(*a)
# ------------------------------------------------------------------------------------------ the ladies' and the gents'
def cubicle(Y, side=1):
    """laminate on steel feet, a door that's been kicked, left ajar; the pan behind it. 0.92 wide, 1.52 deep, its back to the wall"""
    w, d, z1, z0 = .92, 1.52, .76, -.76; Lm = LAM; h0, h1 = .14, 2.02
    for s in (1, -1): Y.box((min(s * w / 2, s * (w / 2 - .02)), h0, z0), (max(s * w / 2, s * (w / 2 - .02)), h1, z1), Lm, .002); [put(Y, rod((s * (w / 2 - .01), 0, z), (s * (w / 2 - .01), h0, z), .011, 'METAL:.45,.46,.46', 10) + lathe([(0, .030), (.010, .028), (.014, .012)], 16, 1, 'METAL:.45,.46,.46').at((s * (w / 2 - .01), 0, z))) for z in (z1 - .05, z0 + .25)]; Y.box((min(s * w / 2, s * (w / 2 - .13)), h0, z1 - .02), (max(s * w / 2, s * (w / 2 - .13)), h1, z1), Lm, .002)
    Y.box((-w / 2, h1, z1 - .03), (w / 2, h1 + .045, z1 + .01), 'METAL:.45,.46,.46', .004); dw = w - .27; a = -38 * side; hx = -side * dw / 2; D_ = bit(dw, h1 - h0 - .01, .019, .002, Lm).at((side * dw / 2, (h0 + h1) / 2, 0)) + lathe([(0, .022), (.012, .022), (.018, .026), (.030, .024), (.032, 0)], 18, 1, 'METAL:.45,.46,.46').at((side * (dw - .05), 1.02, .010), rot(0, 90)) + bit(.10, .035, .016, .004, 'METAL:.45,.46,.46').at((side * (dw - .06), 1.02, -.018)); Y.mesh(D_.at((hx, 0, z1 - .012), rot(1, -a * -1)), 'door', fix=False)
    put(Y, sum((rod((hx, y, z1 - .012), (hx, y + .09, z1 - .012), .009, 'METAL:.45,.46,.46', 8) for y in (.32, 1.05, 1.76)), M())); n = len(Y.col.objects); home.toilet(Shift(Y, (0, 0, z0 + .345))); Y.box((w / 2 - .14, .62, z0 + .62), (w / 2 - .02, .86, z0 + .86), 'POLY:.50,.50,.48', .012); put(Y, lathe([(-.05, .018), (-.05, .045), (.05, .045), (.05, .018)], 18, 0, 'PADDING:.55,.54,.52', True).at((w / 2 - .08, .60, z0 + .74), rot(0, 90)) + bit(.10, .13, .002, .0004, 'PADDING:.55,.54,.52').at((w / 2 - .08, .55, z0 + .79))); put(Y, lathe([(0, 0), (0, .05), (.11, .055), (.11, .05), (.02, .045)], 18, 1, 'POLY:.50,.50,.48').at((-w / 2 + .12, 0, z0 + .16)) + rod((-w / 2 + .12, .06, z0 + .16), (-w / 2 + .12, .40, z0 + .16), .008, 'POLY:.50,.50,.48', 8))
class Shift:
    """somebody else's maker, stood somewhere else"""
    def __init__(s, Y, o): s.Y, s.o = Y, np.array(o, float); s.col = Y.col
    def mesh(s, m, *a, **k): return s.Y.mesh(m.at(tuple(s.o)), *a, **k)
    def box(s, a, b, *r, **k): return s.Y.box(tuple(np.array(a) + s.o), tuple(np.array(b) + s.o), *r, **k)
    def turn(s, p, at, *r, **k): return s.Y.turn(p, tuple(np.array(at) + s.o), *r, **k)
    def plate(s, P, a, b, m, bev=.002, ax='xz', **k): o = s.o; i, j, n = {'xz': (0, 2, 1), 'xy': (0, 1, 2), 'zy': (2, 1, 0)}[ax]; h = lambda q: [(x + o[i], y + o[j], *r) for x, y, *r in q]; k['holes'] = [h(q) for q in k.get('holes', [])] or None; (k['holes'] is None) and k.pop('holes'); return s.Y.plate(h(P), a + o[n], b + o[n], m, bev, ax, **k)
def splash(Y, w, y0, y1, z=0.0, t=.15):
    """white tiles, and the dirt between them"""
    Y.box((-w / 2, y0, z), (w / 2, y1, z + .004), GROUT, 0); n, m = max(1, round(w / t)), max(1, round((y1 - y0) / t)); put(Y, sum((bit(w / n - .004, (y1 - y0) / m - .004, .008, .0015, TILE).at((-w / 2 + w * (i + .5) / n, y0 + (y1 - y0) * (j + .5) / m, z + .006)) for i in range(n) for j in range(m)), M()), 'tiles', 40)
def urinals(Y):
    """two bowls, a modesty panel, an auto flush that goes when it likes"""
    w = 1.36; splash(Y, w, 0, 1.50); c = CHINA
    for x in (-.34, .34):
        o = lambda wd, dp, y, z=0: [(x + a * wd / 2, y, .012 + max(0, (b + 1) / 2) * dp + z) for a, b in sq(1, 1, .7, 30)]; Y.mesh(loft([o(.16, .16, .47), o(.24, .24, .53), o(.31, .31, .62), o(.33, .33, .74), o(.335, .30, .90), o(.33, .20, 1.06), o(.29, .15, 1.13)], c).out(), 'bowl', sub=1, sharp=60); q = lambda k, y, dz: [(x + a * .125 * k, y + .0, .10 + dz + b * .085 * k) for a, b in sq(1, 1, .8, 26)]; Y.mesh(loft([q(1.0, .80, .125), q(.95, .74, .11), q(.75, .66, .08), q(.3, .635, .06)], 'GLOSS:.40,.39,.35').flip(), 'inside', fix=False); Y.turn([(0, .045), (.004, .044), (.006, 0)], (x, .655, .165), (0, 1, 0), 'GLOSS:.03,.14,.26', 16)
        put(Y, rod((x, 1.13, .05), (x, 1.62, .05), .011, CHROME, 10) + lathe([(0, .020), (.03, .024), (.05, .014)], 14, 1, CHROME).at((x, 1.10, .05)) + rod((x, .47, .09), (x, .30, .09), .020, CHROME, 10) + rod((x, .30, .09), (x, .30, .0), .020, CHROME, 10))
    put(Y, rod((-.34, 1.62, .05), (.34, 1.62, .05), .011, CHROME, 10) + rod((0, 1.62, .05), (0, 1.74, .05), .011, CHROME, 10)); Y.box((-.25, 1.74, .006), (.25, 2.02, .17), 'POLY:.50,.50,.47', .014, 3); Y.box((-.26, 2.02, .0), (.26, 2.045, .18), 'POLY:.50,.50,.47', .008); Y.box((-.012, .55, .012), (.012, 1.42, .42), LAM, .003)
def vanity(Y):
    """two basins in a slab, a mirror with the silver going, soap that's run out"""
    w = 1.30; splash(Y, w, .88, 1.18); holes = [[(x + a * .19, .25 + b * .135) for a, b in sq(1, 1, .85, 34)] for x in (-.32, .32)]; Y.plate(box2(-w / 2, .008, w / 2, .47, .02, 3), .845, .875, 'GLOSS:.10,.10,.105', .006, 'xz', holes=holes); Y.box((-w / 2, .74, .445), (w / 2, .845, .465), 'GLOSS:.10,.10,.105', .004)
    for x in (-.32, .32):
        Y.mesh(bowl_([[(x + (a - x) * k, y, .25 + (b - .25) * k) for a, b in holes[0 if x < 0 else 1]] for y, k in ((.872, 1.02), (.84, .96), (.77, .82), (.735, .5), (.73, .1))], CHINA, 'MESHY'), 'bowl', fix=False, sharp=70); put(Y, rod((x, .73, .25), (x, .55, .25), .016, CHROME, 10) + bar([(x, .55, .25), (x, .50, .22), (x, .50, .12), (x, .50, 0)], .016, CHROME, 12, 10))
        for s, k in ((1, 'GLOSS:.03,.09,.30'), (-1, 'GLOSS:.35,.03,.02')): put(Y, lathe([(0, .018), (.05, .014), (.055, .020), (.075, .020), (.078, 0)], 14, 1, CHROME).at((x + s * .085, .875, .075)) + bar([(x + s * .085, .91, .075), (x + s * .08, .915, .12), (x + s * .075, .90, .155)], .008, CHROME, 8, 8)); Y.turn([(0, .009), (.001, 0)], (x + s * .085, .9535, .075), (0, 1, 0), k, 12)
    [Y.box((min(s * w / 2, s * (w / 2 - .03)), 0, .02), (max(s * w / 2, s * (w / 2 - .03)), .845, .42), LAM, .003) for s in (1, -1)]; Y.box((-.60, 1.24, .0), (.60, 1.90, .006), 'MIRROR', .001); put(Y, sum((lathe([(0, .012), (.006, .010), (.007, 0)], 12, 1, CHROME).at((a * .56, b, .006), rot(0, 90)) for a in (1, -1) for b in (1.28, 1.86)), M())); Y.box((-.055, 1.00, .012), (.055, 1.20, .105), 'POLY:.50,.50,.48', .014, 3); Y.box((-.03, .985, .05), (.03, 1.0, .095), 'POLY:.10,.10,.105', .004)
def dryer(Y): Y.box((-.145, 1.12, 0), (.145, 1.40, .16), 'GLOSS:.52,.52,.50', .03, 4); Y.turn([(0, .034), (.016, .032), (.020, 0)], (0, 1.28, .16), (0, 0, 1), CHROME, 24); put(Y, lathe([(0, .030), (-.05, .026), (-.055, .020)], 16, 1, CHROME).at((0, 1.12, .09), rot(0, -18))); Y.box((-.09, 1.33, .1595), (.09, 1.37, .1608), 'POLY:.03,.06,.16', 0)
def machine(Y):
    """breath mints, combs, and something nobody admits to buying"""
    Y.box((-.24, 1.05, 0), (.24, 1.72, .13), 'GLOSS:.48,.48,.46', .010); Y.box((-.215, 1.36, .13), (.215, 1.69, .1315), 'GLOSS:.05,.05,.16', .001); cs = ('POLY:.45,.06,.05', 'POLY:.05,.28,.20', 'POLY:.50,.36,.04'); [(Y.box((-.20 + .14 * i, 1.40, .1315), (-.08 + .14 * i, 1.64, .1335), cs[i], .001), Y.box((-.175 + .14 * i, 1.24, .13), (-.105 + .14 * i, 1.28, .145), CHROME, .004), Y.turn([(0, .020), (.016, .019), (.018, 0)], (-.14 + .14 * i, 1.325, .13), (0, 0, 1), CHROME, 18), Y.box((-.185 + .14 * i, 1.08, .13), (-.095 + .14 * i, 1.16, .136), BLK, .002)) for i in range(3)]; letters(Y, 'MINTS', (-.14, 1.53, .1335), (1, 0, 0), (0, 1, 0), .028, FB_, 'POLY:.55,.55,.52', .0008, 0); letters(Y, 'COMBS', (0, 1.53, .1335), (1, 0, 0), (0, 1, 0), .028, FB_, 'POLY:.55,.55,.52', .0008, 0); letters(Y, 'DON’T ASK', (.14, 1.53, .1335), (1, 0, 0), (0, 1, 0), .020, FB_, 'POLY:.04,.04,.045', .0008, 0)
def plaque(t):
    def go(Y): Y.plate(box2(-.15, 1.56, .15, 1.68, .018, 4), 0, .006, BR, .002, 'xy'); letters(Y, t, (0, 1.62, .006), (1, 0, 0), (0, 1, 0), .056, FB_, 'POLY:.025,.022,.02', .0015, 0); put(Y, sum((lathe([(0, .006), (.002, .005), (.003, 0)], 10, 1, BR).at((s * .132, 1.62, .006), rot(0, 90)) for s in (1, -1)), M()))
    return go
def loodoor(t):
    """a door off the bar, hung at x = 0, to stand open: panelled, a brass plate where it's pushed, and whose it is"""
    def go(Y): Y.mesh(door_(.80, 2.02, 'shaker', DKV_).at((.40, .01, .018)) + door_(.80, 2.02, 'shaker', DKV_).at((.40, .01, .018), rot(1, 180)), 'leaf'); Y.box((.065, .02, .018), (.735, .22, .022), BR, .001); Y.box((.68, 1.00, .018), (.77, 1.28, .022), BR, .001); plaque(t)(Shift(Y, (.40, 0, .018)))
    return go
import sitekit; FB_ = sitekit.FB
MAKES = {'home.hungcoats_a': hungcoats(0), 'home.hungcoats_b': hungcoats(1), 'home.hungcoats_c': hungcoats(2), 'trade.pb_booth_a': booth(RED2, 1), 'trade.pb_booth_b': booth(GRN2, 5), 'trade.pb_booth_c': booth(TAN2, 9), 'trade.pb_chair_a': chair_(RED2), 'trade.pb_chair_b': chair_(GRN2), 'trade.pb_chair_c': chair_(TAN2), 'trade.pb_screen': screen, 'trade.pb_radiator': radiator, 'trade.pb_coats': coatstand, 'trade.pb_barstuff': barstuff, 'trade.pb_brasses': brasses, 'home.pubtelly': pubtelly, 'trade.pb_cubicle': cubicle, 'trade.pb_cubicle_b': lambda Y: cubicle(Y, -1), 'trade.pb_urinals': urinals, 'trade.pb_vanity': vanity, 'trade.pb_dryer': dryer, 'trade.pb_machine': machine, 'trade.pb_gents': plaque('GENTS'), 'trade.pb_ladies': plaque('LADIES'), 'trade.pb_door_gents': loodoor('GENTS'), 'trade.pb_door_ladies': loodoor('LADIES')}
