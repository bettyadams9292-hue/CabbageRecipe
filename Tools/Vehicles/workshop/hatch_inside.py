"""The hatchback's cabin. Right-hand drive: the driver sits at x = +.37."""
import numpy as np
from turned import *
from press import smoothline, Part
import hatch_body as B, upholstery as U_
DX = .37
def seat(x, z, y=.475, name='Seat', lean=21, w=.255, rear=False):
    """cushion and back with side bolsters, a stitched middle, headrest on two posts; its hinge on the runners"""
    bol = lambda u, v: .012 * np.cos(v * 9) * (abs(u) < .6) * .3 + .052 * np.clip((abs(u) - .52) / .30, 0, 1) ** 1.5 * (1 - .5 * v) + .030 * v - .020 * np.sin(v * np.pi); c = cushion(lambda v: w * (.98 - .04 * v), .50, 'SEAT', 14, 12, .13, bol=bol).at((0, y - .03, -.22)); c.m = ['SEATTRIM' if abs(c.v[list(q)].mean(0)[0]) > w * .60 or c.v[list(q)].mean(0)[1] < y - .08 else a for q, a in zip(c.f, c.m)]
    half = lambda v: w * (.92 + .10 * np.sin(min(v * 1.6, 1) * np.pi / 2) - .30 * max(v - .62, 0) / .38); bb = lambda u, v: .060 * np.clip((abs(u) - .50) / .32, 0, 1) ** 1.4 * (1 - .75 * max(v - .45, 0) / .55) + .018 * np.sin(v * np.pi * 1.1) + .006; b = cushion(half, .63, 'SEAT', 14, 16, .095, bol=bb); b.m = ['SEATTRIM' if abs(b.v[list(q)].mean(0)[0]) > w * .58 or b.v[list(q)].mean(0)[1] < -.03 or b.v[list(q)].mean(0)[2] > .50 else a for q, a in zip(b.f, b.m)]
    R = rot(0, -(90 - lean) + 0) ; b = b.at((0, 0, 0), np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0]])).flip().out(); b = b.at((0, y - .015, z * 0 - .235), rot(0, -lean)); dirn = rot(0, -lean) @ np.array([0, 1, 0]); fwd = rot(0, -lean) @ np.array([0, 0, 1]); p0 = np.array([0, y - .015, -.235]); hr = cushion(lambda v: .125 * (1 - .12 * v), .185, 'SEATTRIM', 8, 6, .085, bol=lambda u, v: .012 * np.cos(u * 1.5)).at((0, 0, 0), np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0]])).flip().out().at(p0 + dirn * .665 + fwd * .025, rot(0, -lean)); o = c + b + hr
    for s in (-.052, .052): o = o + tubeq([p0 + dirn * .58 + [s, 0, 0] - fwd * .015, p0 + dirn * .72 + [s, 0, 0] - fwd * .015], .006, 8, 'CHROME')
    if not rear:
        for s in (-1, 1): o = o + block(.018, .022, .24, .006, 'PLASTIC').at((s * w * .72, y - .195, .01)) + block(.028, .050, .20, .015, 'SEATTRIM' if False else 'CABIN').at((s * (w + .005), y - .10, .0))
        o = o + block(.012, .045, .010, .004, 'PLASTIC').at((-np.sign(x) * (w - .005), y + .005, -.17)) + block(.010, .014, .008, .003, 'BUCKLE').at((-np.sign(x) * (w - .005), y + .056, -.17))
    return o.at((x, 0, z)).part(name, pivot=(x, .28, z), sub=2)
def belt_(s):
    """the front belt, on the middle pillar: out of its slot low down, up through the ring, back down to its anchor by the seat, the tongue parked on it"""
    sec = sq(.0008, .023, .4, 8); ln = lambda *q: np.array([np.array(q[0]) + (np.array(q[1]) - np.array(q[0])) * t for t in np.linspace(0, 1, 10)]); o = sweep(ln((.6865, 1.108, -.243), (.7745, .560, -.243)), sec, 'BELT', up=(0, 0, 1)) + sweep(ln((.6825, 1.108, -.250), (.7120, .770, -.272)), sec, 'BELT', up=(0, 0, 1)) + sweep(ln((.7120, .770, -.272), (.7420, .375, -.300)), sec, 'BELT', up=(0, 0, 1))
    T = rot(2, 9.5); o = o + block(.0050, .018, .034, .004, 'CABIN').at((.6860, 1.116, -.246), T) + block(.0075, .012, .012, .004, 'CABIN').at((.6955, 1.126, -.246), T) + block(.0026, .0055, .030, .002, 'CHROME').at((.6815, 1.106, -.247), T) + block(.0050, .016, .032, .004, 'CABIN').at((.7770, .552, -.243)) + block(.0016, .030, .021, .003, 'CHROME').at((.7105, .800, -.270)) + block(.0045, .016, .024, .004, 'CABIN').at((.7100, .826, -.268)) + block(.0040, .018, .020, .003, 'CABIN').at((.7440, .365, -.301))
    return o if s > 0 else o.mirror()
def facing_x(m, d): n = sum(np.cross(m.v[q[1]] - m.v[q[0]], m.v[q[2]] - m.v[q[0]])[0] for q in m.f); return m if n * d > 0 else m.flip()
def dash():
    """a profile carried across the car: pad, driver's pod, decor line, vent line, knee roll"""
    xs = np.r_[np.linspace(-.735, .735, 43)]; secs = []; W = .735
    for x in xs:
        e = max(abs(x) - .60, 0) / .135; pod = np.exp(-((x - DX) / .235) ** 6); mid = np.exp(-((x - .02) / .17) ** 6); zb = .985 - .16 * x * x; top = .925 - .02 * e; fr = .625 + .055 * e; yf = .880 - .012 * e + .026 * pod
        pr = [(zb, .905), (zb - .02, top), (.86, top + .004), (.76, top + .002 + .012 * pod), (fr + .055, yf + .014), (fr + .015, yf + .008), (fr, yf - .008), (fr + .018 + .055 * pod, yf - .024), (fr + .030 + .060 * pod, .812 + .004 * pod), (fr + .010, .806), (fr - .004, .798), (fr - .006, .778), (fr + .004, .771), (fr + .030, .768), (fr + .032, .742), (fr + .006, .738), (fr - .010, .728), (fr + .004, .690), (fr + .040, .610), (fr + .085, .540), (fr + .15, .505), (.93, .50)]
        secs.append([(x, b, a) for a, b in pr])
    P = np.array(secs); s = sheet(P, 'CABIN'); w = P.shape[1]
    for i, q in enumerate(s.f): j = i % (w - 1); s.m[i] = {9: 'TRIM', 10: 'TRIM', 11: 'TRIM', 13: 'GAP', 6: 'CABIN', 7: 'GLOSS' if abs((P[i // (w - 1), 0, 0]) - DX) < .22 else 'CABIN'}.get(j, 'PADDING' if j < 7 else 'CABIN')
    c = s.v.mean(0); q = s.f[20]; n = np.cross(s.v[q[1]] - s.v[q[0]], s.v[q[2]] - s.v[q[0]]); s = s if n[1] > 0 else s.flip(); o = s
    for e_ in (0, -1): pr_ = P[e_]; n_ = len(pr_); c_ = pr_.mean(0) + [0, -.02, .02]; cap = M(np.vstack([pr_, c_[None]]), [(q_, (q_ + 1) % n_, n_) for q_ in range(n_)], 'CABIN'); o = o + facing_x(cap, 1 if e_ else -1)
    for i in range(3): o = o + sweep([(x, .7475 + i * .0072, .648 + .055 * (max(abs(x) - .60, 0) / .135)) for x in np.linspace(-.70, .70, 29)], sq(.007, .0014, .5, 8), 'GLOSS')         # the vent line's blades
    for x in (-.56, -.40, .12, -.08, .20, .57): o = o + block(.006, .012, .010, .002, 'TRIM').at((x, .755, .644))
    o = o + block(.055, .012, .006, .004, 'GLOSS').at((.02, .716, .616), rot(0, 8)); [None for _ in ()]
    for i, x in enumerate(np.linspace(-.022, .062, 5)): o = o + block(.0072, .0075, .004, .002, 'CABIN' if i != 2 else 'HAZARD').at((x, .716, .611), rot(0, 8))
    o = o + block(.150, .002, .003, .001, 'GAP').at((-.37, .700, .628)) + block(.150, .002, .003, .001, 'GAP').at((-.37, .560, .690)) + block(.030, .006, .006, .003, 'CABIN').at((-.37, .668, .632)); return o
def screens():
    """the dials behind the wheel and the middle screen: glass faces with our own artwork"""
    R = rot(0, 14); o = block(.165, .062, .006, .010, 'GLOSS').at((DX, .862, .688), R) + quad(np.array([DX, .862, .688]) - R @ np.array([0, 0, .0075]), (1, 0, 0), R @ np.array([0, 1, 0]), .300, .104, 'SCREEN', (0, .5, 1, 1)).flip(); T = rot(1, -7) @ rot(0, 9); return o + block(.128, .076, .007, .006, 'GLOSS').at((.045, .905, .612), T) + block(.050, .030, .030, .010, 'CABIN').at((.045, .872, .650), T) + quad(np.array([.045, .905, .612]) - T @ np.array([0, 0, .0088]), T @ np.array([1, 0, 0]), T @ np.array([0, 1, 0]), .238, .134, 'SCREEN', (0, 0, 1, .5)).flip()
def wheel_():
    """the steering wheel, flat at the bottom, on its own axis"""
    t = np.linspace(0, 2 * np.pi, 40, endpoint=False); r = .183; path = np.array([(r * np.cos(a), max(r * np.sin(a), -.150 - .010 * np.cos(a * 2)), 0) for a in t]); grip = 1 + .10 * np.exp(-((np.abs(np.sin(t) - .55)) / .22) ** 2); o = sweep(path, round_(1, 12, 1.12), 'LEATHER', up=(0, 0, 1), closed=True, scale=.0155 * grip)
    hub = loft([[(a * k + 0, b * k - .012, z) for a, b in sq(.074, .056, .55, 16)] for k, z in ((.80, .030), (1.0, .018), (1.0, .000), (.93, -.016), (.70, -.024), (.35, -.027))], 'CABIN'); o = o + hub
    for s in (-1, 1): o = o + loft([[(s * x, y0 + b * h, z + a * .010) for a, b in sq(1, 1, .45, 12)] for x, y0, h, z in ((.055, .004, .030, -.004), (.090, .010, .025, -.006), (.130, .016, .019, -.004), (.172, .020, .015, 0))], 'GLOSS') + sum_([block(.0085, .0075, .003, .002, 'CABIN').at((s * x, .010 + (x - .1) * .15 + dy, -.0165)) for x in (.098, .120) for dy in (-.010, .010)])
    for s in (-1, 1): o = o + tubeq(smoothline([(s * .030, -.055, -.006), (s * .038, -.10, -.004), (s * .030, -.150, 0)], 6), .0085, 8, 'TRIM')
    o = o + lathe([(-.0285, .0), (-.0285, .017), (-.0265, .019), (-.024, .019)], 20, 2, 'CHROME'); return o
def sum_(a):
    r = M()
    for q in a: r = r + q
    return r
def build():
    P = []; add = P.append; TILT = rot(0, 24); HUB = np.array([DX, .832, .395])
    add(dash().part('Dashboard', sub=1)); add(screens().part('Dashboard screens', parent='Dashboard', sub=0))
    w = U_.wheel(); add(w.at(HUB, TILT).part('Steering wheel', pivot=HUB, sub=1)); col = loft([[(a * k, b * k, z) for a, b in sq(.045, .05, .6, 14)] for k, z in ((.86, .036), (.97, .050), (1.0, .13), (1.02, .30))], 'CABIN')
    for s, m in ((-1, 'CABIN'), (1, 'CABIN')): col = col + tubeq([(s * .04, .012, .055), (s * .10, .016, .050), (s * .155, .022, .045)], [.0075, .008, .010], 8, m) + block(.012, .010, .007, .003, 'GLOSS').at((s * .158, .022, .045))
    add(col.at(HUB, TILT).part('Steering column', sub=1)); add(U_.wheel_marks().at(HUB, TILT).part('Steering wheel symbols', pivot=HUB, parent='Steering wheel', sub=0)); R8 = rot(0, 8); add(sum_([mark(n, np.array([x, .716, .611]) - R8 @ np.array([0, 0, .0043]), (1, 0, 0), R8 @ np.array([0, 1, 0]), .0112) for n, x in zip(('front', 'rear', 'hazard', 'recirc', 'lock'), np.linspace(-.022, .062, 5))]).part('Dashboard symbols', parent='Dashboard', sub=0))
    # pedals and footrest: accelerator on the right
    pd = M()
    for x, y, wd, ht in ((.455, .335, .024, .062), (.365, .365, .034, .028), (.275, .365, .030, .028)): pd = pd + block(wd, ht, .006, .004, 'RUBBER').at((x, y, .80), rot(0, 38)) + tubeq([(x, y + .02, .81), (x, y + .13, .87), (x, y + .24, .90)], .007, 6, 'METAL') + sum_([block(wd * .8, .0025, .002, .001, 'METAL').at(np.array([x, y, .80]) + rot(0, 38) @ np.array([0, d, -.007]), rot(0, 38)) for d in np.linspace(-ht * .7, ht * .7, 5 if ht > .04 else 3)])
    add((pd + block(.042, .11, .008, .005, 'CABIN').at((.185, .345, .84), rot(0, 40))).part('Pedals', sub=1))
    # middle console: tunnel, gear lever, parking brake switch, cups, armrest
    sec = lambda z, w0, w1, y: [(-w1, .25, z), (-w1, y * .6 + .1, z), (-w0 - .01, y - .012, z), (-w0 + .006, y, z), (0, y, z), (w0 - .006, y, z), (w0 + .01, y - .012, z), (w1, y * .6 + .1, z), (w1, .25, z), (0, .25, z)]; con = loft([sec(z, a, b, y) for z, a, b, y in ((.72, .075, .10, .60), (.62, .082, .105, .585), (.50, .085, .105, .535), (.38, .085, .105, .500), (.10, .085, .105, .492), (-.12, .085, .10, .492), (-.30, .080, .10, .488), (-.42, .078, .095, .47))], 'CABIN').at((0, 0, 0))
    con = con + block(.066, .003, .125, .008, 'GLOSS').at((0, .5005, .30), rot(0, 4)) + sum_([block(.010, .004, .007, .002, 'CABIN').at((x, .5045, z)) for x in (-.045, .045) for z in (.36, .33, .30)]) + block(.012, .006, .016, .003, 'CABIN').at((-.045, .505, .235)); add((sum_([mark(n, (x, .50865, z), (1, 0, 0), (0, 0, 1), .0125) for n, x, z in (('stop', -.045, .36), ('grip', -.045, .33), ('hold', -.045, .30), ('mode', .045, .36), ('boot', .045, .33), ('lamps', .045, .30))]) + mark('park', (-.045, .51115, .235), (1, 0, 0), (0, 0, 1), .017)).part('Console symbols', parent='Centre console', sub=0))
    for z in (.105, .015): con = con + lathe([(.4935, .040), (.4985, .042), (.4995, .0405), (.4985, .038), (.43, .036), (.43, 0)], 24, 1, 'CABIN').at((0, 0, z)) + lathe([(.4988, .0385), (.500, .0415), (.5008, .0400)], 24, 1, 'CHROME').at((0, 0, z))
    con = con + cushion(lambda v: .078, .26, 'LEATHER', 8, 8, .045, bol=lambda u, v: .004).at((0, .560, -.40)); add(con.part('Centre console', sub=1))
    gl = loft([[(a * k, y, b * k) for a, b in sq(.040, .050, .7, 14)] for k, y in ((1.05, .000), (.92, .012), (.62, .040), (.36, .068), (.24, .082))], 'LEATHER') + tubeq([(0, .07, 0), (0, .125, -.004)], .0065, 8, 'CHROME') + loft([[(a * k, y, b * k) for a, b in round_(.0225, 14)] for k, y in ((.45, .112), (.80, .122), (1.0, .142), (.98, .158), (.70, .170), (.30, .174))], 'LEATHER') + lathe([(.1746, .0), (.1746, .010)], 14, 1, 'TRIM'); gl.v = gl.v @ rot(0, 6).T; add(gl.at((.0, .503, .295)).part('Gear lever', pivot=(0, .49, .295), sub=1)); K6 = rot(0, 6); add(mark('gears', np.array([0, .503, .295]) + K6 @ np.array([0, .1751, 0]), (1, 0, 0), K6 @ np.array([0, 0, 1]), .0165).part('Gear knob symbols', pivot=(0, .49, .295), parent='Gear lever', sub=0))
    add(U_.seat(DX, -.12, .475, 'Seat driver', inner=-1)); add(U_.seat(-DX, -.12, .475, 'Seat passenger', inner=1)); 
    for x, wd in ((-.415, .248), (0, .172), (.415, .248)): add(U_.seat(x, -.93, .515, 'Seat rear ' + {-1: 'L', 0: 'M', 1: 'R'}[int(np.sign(x))], 24, wd, True))
    add(belt_(1).part('Seat belt R', sub=1)); add(belt_(-1).part('Seat belt L', sub=1))
    # floor, bulkhead, boot, shelf
    fl = sheet(np.array([[(x, .235 + .09 * np.exp(-(x / .13) ** 4) * (z > -.75) + .16 * step(-.72, -.80, z) - .11 * step(-1.25, -1.35, z), z) for x in np.linspace(-.74, .74, 21)] for z in np.linspace(.80, -1.88, 40)]), 'CARPET'); fl = fl if np.cross(fl.v[fl.f[0][1]] - fl.v[fl.f[0][0]], fl.v[fl.f[0][2]] - fl.v[fl.f[0][0]])[1] > 0 else fl.flip(); toe = sheet(np.array([[(x, y, z) for x in np.linspace(-.74, .74, 9)] for z, y in ((.80, .235), (.90, .33), (.98, .48), (1.02, .70), (1.03, .92))]), 'CARPET'); toe = toe if np.cross(toe.v[toe.f[0][1]] - toe.v[toe.f[0][0]], toe.v[toe.f[0][2]] - toe.v[toe.f[0][0]])[2] < 0 else toe.flip(); add((fl + toe).part('Floor', sub=1)); add((block(.585, .009, .235, .008, 'CARPET').at((0, .962, -1.555)) + block(.575, .016, .010, .006, 'CABIN').at((0, .950, -1.330)) + block(.55, .16, .012, .01, 'CARPET').at((0, .52, -1.93))).part('Parcel shelf', sub=1))
    mats_ = M(); 
    for x in (-.37, .37): mats_ = mats_ + block(.19, .005, .22, .02, 'CARPET').at((x, .246, .50))
    add(mats_.part('Floor mats', sub=1))
    # mirror, visors, lamp, lining
    T = rot(1, 14) @ rot(0, -5); mp = np.array([.0, 1.248, .215]); mr = loft([[(a * k, b * k, z) for a, b in sq(.118, .036, .55, 20)] for k, z in ((.55, .024), (.90, .018), (1.0, .004), (1.0, -.006), (.96, -.009))], 'GLOSS') + loft([[(a, b, z) for a, b in sq(.111, .0315, .55, 20)] for z in (-.0092, -.0118)], 'MIRROR'); add((mr.at(mp, T) + tubeq([mp + [0, .01, .02], mp + [0, .050, .050], mp + [0, .075, .070]], .010, 8, 'CABIN') + block(.042, .016, .040, .010, 'CABIN').at(mp + [0, .070, .062], rot(0, 34))).part('Rear-view mirror', sub=1))
    for s in (-1, 1): add((block(.165, .007, .070, .006, 'LINING').at((s * .33, 1.330, .085), rot(0, 14)) + tubeq([(s * .16, 1.338, .125), (s * .50, 1.338, .125)], .005, 6, 'LINING')).part('Sun visor ' + ('R' if s > 0 else 'L'), pivot=(s * .33, 1.34, .125), sub=1))
    add((block(.075, .012, .055, .008, 'LINING').at((0, 1.372, .06), rot(0, 6)) + block(.022, .004, .016, .003, 'REVERSE').at((.032, 1.358, .06), rot(0, 6)) + block(.022, .004, .016, .003, 'REVERSE').at((-.032, 1.358, .06), rot(0, 6))).part('Roof console', sub=1)); add(sills_().part('Sill trims R', sub=1)); add(sills_().mirror().part('Sill trims L', sub=1)); return P
def sills_():
    """inside the door openings: carpet edge, plastic tread plate, the seal round the opening"""
    zz = np.linspace(-1.02, .84, 30); sx = lambda z: float(B.SK.fx(z, .30)); g = np.array([[(.700, .232, z), (.722, .250, z), (.735, .318, z), (.748, .330, z), (.775, .329, z), (sx(z) - .064, .327, z), (sx(z) - .058, .322, z), (sx(z) - .056, .300, z)] for z in zz]); o = sheet(g, 'CABIN'); q = o.f[60]; n = np.cross(o.v[q[2]] - o.v[q[0]], o.v[q[3]] - o.v[q[1]]); o = o if n[1] > 0 else o.flip()
    o = o + sum_([sweep([(x, .3318, z) for z in np.linspace(-.62, -.34, 6)], sq(.0016, .0014, .6, 6), 'TRIM') + sweep([(x, .3318, z) for z in np.linspace(.12, .62, 8)], sq(.0016, .0014, .6, 6), 'TRIM') for x in (.758, .768, .778)])
    return o
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
if __name__ == '__main__':
    P = build(); print(len(P), sum(len(p.f) for p in P))
