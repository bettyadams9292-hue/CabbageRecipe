"""What's fitted to the hatchback's body: lamps, grille, wheels, mirrors, handles, wipers, plates, door cards and linings."""
import numpy as np
from turned import *
from press import *
import hatch_body as B
from hatch_body import SK, S, T, E_, L_, lay, net, wf, wr, belt, zb, zd, zr, K, SILL
from hatch_inside import sum_, step as st
import rims as R_
def nrm(p): g = slope(SK.field, np.atleast_2d(np.asarray(p, float))); return g / (np.linalg.norm(g, axis=1)[:, None] + 1e-12)
def bowl(N_, deep, back, m, flat=.0):
    """the inside of a lamp: the shape of its cover, sunk back from a rim just behind it"""
    h, w = N_.shape[:2]; n = nrm(N_.reshape(-1, 3)).reshape(N_.shape); u = np.linspace(0, 1, w)[None]; v = np.linspace(0, 1, h)[:, None]; d = np.minimum(np.minimum(u, 1 - u) * w / 2.2, np.minimum(v, 1 - v) * h / 2.2).clip(0, 1); d = d * d * (3 - 2 * d); return sheet(N_ - n * (.004 + .012 * d)[..., None] + np.array(back)[None, None] * (deep * d)[..., None], m)
def facing(s, d):
    q = np.array([a for a in s.f if len(a) == 4]); n = np.cross(s.v[q[:, 2]] - s.v[q[:, 0]], s.v[q[:, 3]] - s.v[q[:, 1]]).sum(0); return s if n @ np.array(d, float) > 0 else s.flip()
def inset(p, d): return np.asarray(p) - nrm(p) * d
def lamps(P):
    add = P.append
    # ---- front
    bf = L_['bonnet front']; un = L_['under']; tip = L_['tip']; i0 = np.argmin(np.abs(bf[:, 0] - .440)); j0 = np.argmin(np.abs(un[:, 0] - .432)); top = lay(bf[i0:], 22); bot = lay(un[j0:-1], 22); lf = lay([bot[0], top[0]], 8); rt = lay([bot[-1], top[-1]], 8); G = net(bot, top, lf, rt)
    add(press(SK, [G], 'Headlamp cover R', 'CLEAR', gap=.0016, deep=.012, lift=-.0006)); h = facing(bowl(G, .070, (-.25, 0, -1), 'HOUSING'), (.3, 0, 1)); g = lambda u, v, d: inset(np.array([[np.interp(v * 8, range(9), [np.interp(u * 22, range(23), G[j, :, k]) for j in range(9)]) for k in range(3)]]), d)[0]
    guide = [g(u, v, .013) for u, v in ((.030, .80), (.045, .30), (.10, .155), (.24, .135), (.42, .135), (.58, .16), (.72, .22), (.86, .34), (.955, .55))]
    o = h + tubeq(smoothline(guide, 40), .0036, 8, 'DRL') + sweep(smoothline([a - np.array([.002, 0, .010]) for a in guide], 40), sq(.0105, .0070, .5, 10), 'LAMPGLOSS')
    def cup(c, R, w0, h0, w1, h1, deep, n=20):
        """a bright reflector: a wide mouth in a black surround, narrowing to the light at the back"""
        ring = lambda w, h_, z, r=.35: [tuple(c + R @ np.array([a, b, z])) for a, b in sq(w, h_, r, n)]; r = M(np.array([ring(w0 + .0055, h0 + .0045, -.016), ring(w0 + .0050, h0 + .0040, .003), ring(w0 + .0015, h0 + .0012, .004), ring(w0, h0, .002), ring(w0 * .93, h0 * .92, -deep * .22), ring((w0 + w1) / 2, (h0 + h1) / 2, -deep * .62), ring(w1, h1, -deep)]).reshape(-1, 3), grid_faces(7, n, True), ['LAMPGLOSS'] * 2 * n + ['LAMPGLOSS'] * n + ['LAMPCHROME'] * 3 * n); f = r.f[2 * n]; nn = np.cross(r.v[f[2]] - r.v[f[0]], r.v[f[3]] - r.v[f[1]]); r = r if nn @ (R @ np.array([0, 0, 1.])) > 0 else r.flip(); led = M(np.vstack([ring(w1, h1, -deep), ring(w1 * .5, h1 * .5, -deep + .004)]), grid_faces(2, n, True), 'HEAD'); led.f.append(tuple(range(n, 2 * n))); led.m.append('HEAD'); led = tidy(led); return r + facing(led, R @ np.array([0, 0, 1.]))
    R9 = rot(1, 10) @ rot(0, 2)
    for u, v, w0, h0 in ((.155, .52, .0225, .0150), (.262, .515, .0230, .0165), (.372, .51, .0235, .0178)): c = g(u, v, .028); o = o + cup(c, R9, w0, h0, w0 * .42, h0 * .40, .040) + block(w0 * 1.02, .0011, .010, .0008, 'LAMPCHROME').at(c + R9 @ np.array([0, h0 * .05, -.012]), R9)
    RR = rot(1, 17) @ rot(0, 3); c = g(.545, .50, .034); hi = cup(c, RR, .0400, .0270, .0330, .0245, .020, 28) + lathe([(-.030, .0225), (-.018, .0240), (-.008, .0232), (.0, .0190), (.005, .0110), (.0065, 0)], 28, 2, 'HEAD').at(c - RR @ np.array([0, 0, .010]), RR) + lathe([(-.022, .0262), (-.012, .0272), (-.010, .0262), (-.013, .0245)], 28, 2, 'LAMPCHROME').at(c - RR @ np.array([0, 0, .004]), RR); hi.m = ['MAIN' if q == 'HEAD' else q for q in hi.m]; o = o + hi + tubeq(smoothline([g(u, v, .013) for u, v in ((.52, .255), (.62, .285), (.74, .345), (.86, .455), (.93, .60))], 26), .0032, 8, 'TURN')
    c = g(.70, .50, .030); o = o + cup(c, rot(1, 26) @ rot(0, 4), .0240, .0150, .0100, .0060, .034)
    for d_, y_ in ((.030, .20), (.034, .74)): o = o + sum_([sweep(smoothline([g(u, y_ + k * .040, d_) for u in (.10, .30, .50, .70)], 16), sq(.006, .0010, .5, 6), 'HOUSING') for k in range(4)])
    add(o.part('Headlamp inside R', sub=1))
    # ---- grille between them
    a = lay(bf[:i0 + 1], 16); b = lay(un[:j0 + 1], 16); Gg = net(b, a, lay([b[0], a[0]], 5), lay([b[-1], a[-1]], 5)); add(press(SK, [Gg], 'Grille', 'GLOSS', mirror=True, gap=.001, deep=.02, lift=-.010))
    mid = lay([E_(x, .6785 + .010 * (x / .43) ** 2 * 0, 1) for x in (0, .15, .30, .425)], 14); bar = sweep([p + np.array([0, 0, -.004]) for p in mid], sq(.004, .0042, .5, 10), 'CHROME'); add((bar + bar.mirror()).part('Grille bar', sub=1))
    # ---- intake: slats over a dark duct
    iu, il, sd = L_['iu'], L_['il'], L_['iside']; x1 = .565; o = M()
    for f in np.linspace(.12, .90, 6):
        y = .262 + (.448 - .262) * f; p = np.array([E_(x, y, 1) for x in np.linspace(0, .56 + .03 * np.sin(f * 3), 12)]); s = sweep([q + [0, 0, -.026] for q in p], sq(.014, .0030, .45, 10), 'PLASTIC'); o = o + s + s.mirror()
    for x in (0, .19, .38): 
        for s in ((1,) if x == 0 else (1, -1)): o = o + block(.0035, .092, .010, .002, 'PLASTIC').at((s * x, .355, float(E_(x, .355, 1)[2]) - .044))
    lp = [E_(x, .262, 1) + [0, .004, -.012] for x in np.linspace(0, .53, 10)]; c = sweep(lp, sq(.010, .0045, .5, 10), 'GLOSS'); o = o + c + c.mirror(); back = sheet(np.array([[(x, y, 1.93 - .22 * abs(x) ** 2) for x in np.linspace(-.66, .66, 9)] for y in (.18, .32, .48, .72)]), 'GAP'); add((o + facing(back, (0, 0, 1))).part('Intake', sub=1))
    # ---- back lamps: one half on the tailgate, one on the body
    BAND = .235; row_ = lambda G_, v: np.array([[np.interp(v * (len(G_) - 1), range(len(G_)), G_[:, i, k]) for k in range(3)] for i in range(G_.shape[1])])
    split = lambda G_: np.array([row_(G_, v) for v in sorted([q / (len(G_) - 1) for q in range(len(G_)) if abs(q / (len(G_) - 1) - BAND) > .025] + [BAND])])
    def banded(p, G_):
        """red over the lights, clear over the indicator and the reversing lamp"""
        from scipy.spatial import cKDTree
        Q = np.array([row_(G_, v) for v in np.linspace(0, 1, 81)]); c = np.array([p.v[list(q)].mean(0) for q in p.f]); i = cKDTree(Q.reshape(-1, 3)).query(c)[1] // Q.shape[1] / 80; p.mat = 'CLEARRED|CLEAR'; p.fm = [int(q < BAND) for q in i]; return p
    m1, m2, li = L_['m1'], L_['m2'], L_['lampin']; ed_ = lay([m1[-1], m2[-1]], 6); GA = net(m1, m2, li, ed_); add(banded(press(SK, [split(GA)], 'Tail lamp cover inner R', 'CLEARRED', gap=.0014, deep=.010, pivot=(0, 1.36, -1.60), parent='Tailgate'), GA))
    t2 = L_['t2']; tp = lay([m2[-1], S(-1.955, .987), S(-1.88, .987), L_['LU']], len(t2) - 1); GB = net(t2, tp, lay([t2[0], m2[-1]], len(L_['lampq']) - 1), lay(L_['lampq'], len(L_['lampq']) - 1)); add(banded(press(SK, [split(GB)], 'Tail lamp cover outer R', 'CLEARRED', gap=.0014, deep=.010), GB))
    def at(G_, u, v, d): h_, w_ = G_.shape[:2]; p = np.array([np.interp(v * (h_ - 1), range(h_), [np.interp(u * (w_ - 1), range(w_), G_[j, :, k]) for j in range(h_)]) for k in range(3)]); return inset(p[None], d)[0]
    line_ = lambda G_, uv, d, n=22: smoothline([at(G_, u, v, d) for u, v in uv], n)
    oa = facing(bowl(GA, .040, (0, 0, 1), 'LAMPBLACK'), (0, 0, -1)) + tubeq(line_(GA, ((.08, .80), (.35, .80), (.65, .80), (.985, .80)), .010), .0055, 8, 'TAIL') + sum_([block(.026, .0135, .004, .003, 'BRAKE').at(at(GA, u, .45, .016), rot(1, 6 + 6 * u)) + block(.030, .0165, .003, .003, 'GLOSS').at(at(GA, u, .45, .021), rot(1, 6 + 6 * u)) for u in (.36, .58, .80)]) + tubeq(line_(GA, ((.10, .16), (.5, .15), (.985, .15)), .010), .0040, 8, 'REVERSE')
    add(oa.part('Tail lamp inside inner R', pivot=(0, 1.36, -1.60), parent='Tailgate', sub=1))
    ob = facing(bowl(GB, .040, (-.8, 0, .5), 'LAMPBLACK'), (.5, 0, -1)) + tubeq(line_(GB, ((.015, .80), (.25, .81), (.50, .82), (.70, .82), (.84, .76), (.80, .50), (.72, .33), (.45, .31), (.20, .31), (.015, .31)), .010, 40), .0062, 8, 'TAIL') + sum_([tubeq(line_(GB, ((.10, v), (.35, v + .005), (.62, v + .01)), .013), .0052, 8, 'BRAKE') for v in (.50, .62)]) + tubeq(line_(GB, ((.015, .15), (.30, .15), (.60, .16)), .010), .0055, 8, 'TURN') + tubeq(line_(GB, ((.64, .16), (.80, .19), (.90, .24)), .010), .0050, 8, 'REVERSE'); add(ob.part('Tail lamp inside outer R', sub=1))
    # reflectors, high brake light, plates, badges, aerial
    for x0, y0 in ((.60, .452),): p = [E_(x, y0 + .004 * (x - .5), -1) for x in np.linspace(x0 - .085, x0 + .085, 8)]; r = sweep([q + [0, 0, .001] for q in p], sq(.004, .0115, .5, 10), 'RED'); fg = lambda m: sweep([q + [0, 0, .001] for q in [E_(x, y0 + .004 * (x - .5), -1) for x in np.linspace(x0 - .138, x0 - .093, 5)]], sq(.004, .0115, .5, 10), m); add((r + r.mirror() + fg('FOG') + fg('REVERSE').mirror()).part('Rear reflectors', sub=1))
    add(block(.13, .006, .004, .003, 'BRAKE').at((0, 1.352, -1.7735), rot(0, 20)).part('High brake light', pivot=(0, 1.36, -1.6), parent='Tailgate', sub=1))
def vents(P):
    """the bumper's corner vents: a rolled frame and angled blades over the dark opening"""
    q0, q1, a, b = L_['curtain']; ring = np.vstack([q0, b[1:], q1[::-1][1:], a[::-1][1:-1]]); n = nrm(ring); o = sweep(ring + n * .0015, sq(.0042, .0046, .7, 10), 'GLOSS', up=n, closed=True)
    for t in (.24, .43, .62, .81):
        k = t * (len(a) - 1); i = int(k); u = k - i; A, B_ = a[i] * (1 - u) + a[i + 1] * u, b[i] * (1 - u) + b[i + 1] * u; L = lay([A, B_], 8); nn = nrm(L); o = o + sweep(L + nn * .0015, sq(.0016, .0060, .5, 8), 'GLOSS', up=nn * .8 + np.array([0, .6, 0]))
    P.append(o.part('Air curtain trim R', sub=1))
def plates(P):
    add = P.append
    for e, y, m, nm in ((1, .548, 'PLATEF', 'front'), (-1, .520, 'PLATER', 'rear')):
        z = max(e * float(E_(x, yy, e)[2]) for x in (0, .13, .255) for yy in (y - .05, y + .05)) + .004; o = block(.263, .0585, .0045, .004, 'PLASTIC').at((0, y, e * z)) + quad((0, y, e * (z + .0058)), (-e, 0, 0), (0, 1, 0), .520, .111, m); add(o.part('Plate ' + nm, sub=0))
    for s in (-1, 1): q = E_(.125, .592, -1) * [s, 1, 1]; add((block(.026, .0060, .009, .003, 'PLASTIC').at(q + [0, 0, .001]) + block(.019, .0014, .006, .001, 'PLATELAMP').at(q + [0, -.0064, -.001])).part('Plate lamp ' + ('R' if s > 0 else 'L') + ' ', sub=1))
    rr = .033; bd = lambda: lathe([(0, rr), (.0045, rr), (.0062, rr * .93), (.0040, rr * .85), (.0036, 0)], 32, 2, 'CHROME') + sweep([(-.017, -.013, .0046), (-.017, .013, .0050), (-.0165, .0135, .0050), (0, -.004, .0050), (.0165, .0135, .0050), (.017, .013, .0050), (.017, -.013, .0046)], sq(.0022, .0026, .6, 8), 'CHROME', up=(0, 0, 1))
    z = float(E_(0, .6785, 1)[2]); add(bd().at((0, .676, z + .001)).part('Badge front', sub=1)); z = float(E_(0, .905, -1)[2]); add(bd().at((0, 0, 0), rot(1, 180)).at((0, .905, z - .001)).part('Badge rear', pivot=(0, 1.36, -1.6), parent='Tailgate', sub=1))
    y = float(T(0, -1.40)[1]); secs = [[(x * w, y - .006 + h, -1.40 + z0 + a * ln) for a, x in [(np.cos(t), np.sin(t)) for t in np.arange(12) * np.pi / 6]] for w, h, z0, ln in ((.021, 0, 0, .082), (.017, .012, -.004, .070), (.009, .034, -.022, .044), (.0045, .052, -.036, .022), (.002, .058, -.042, .011))]; add(loft(secs, 'GLOSS').part('Aerial', sub=1))
def mirror_(P):
    add = P.append; c = np.array([.985, 1.000, .585]); secs = []
    for x, y0, h, z0, d in ((-.098, -.012, .034, .014, .030), (-.088, -.008, .052, .008, .052), (-.050, .000, .066, .002, .070), (.010, .002, .067, -.004, .074), (.060, .000, .060, -.014, .066), (.092, -.004, .044, -.026, .046), (.103, -.006, .024, -.034, .024)):
        s = sq(d, h, .62, 20); secs.append([(x, y0 + b - (.10 * a if a > 0 else 0) * .2, z0 + (a if a > -d * .55 else -d * .55 - (abs(a) - d * .55) * .12)) for a, b in s])
    sh = loft(secs, 'PAINT').at(c); a_ = np.arange(20) * 2 * np.pi / 20 + np.pi / 20; sh.m = ['GLOSS' if i < (len(secs) - 1) * 20 and max(np.sin(a_[i % 20]), np.sin(a_[(i + 1) % 20])) < -.15 else m for i, m in enumerate(sh.m)]
    g = np.array([[(x, y0 + v * h * .82, z0 - d * .60 - .0015) for v in np.linspace(-1, 1, 5)] for x, y0, h, z0, d in ((-.082, -.008, .050, .008, .052), (-.050, .000, .064, .002, .070), (.0, .002, .066, -.003, .074), (.045, .001, .062, -.010, .069), (.082, -.003, .048, -.022, .052))]); gl = facing(sheet(g, 'MIRROR').at(c), (0, 0, -1)); arm = loft([[(p[0], p[1] + b, p[2] + a) for a, b in sq(w, h, .7, 14)] for p, w, h in (((.835, .925, .640), .040, .022), ((.865, .930, .636), .034, .018), ((.895, .945, .620), .030, .016), ((.925, .960, .600), .034, .018))], 'GLOSS'); ind = sweep(smoothline([c + [-.02, -.022, .073], c + [.04, -.022, .062], c + [.085, -.022, .030], c + [.099, -.022, -.004]], 12), sq(.0028, .0052, .6, 8), 'TURN')
    pv = [q for q in P if q.name == 'Door front R'][0].pivot; add((sh + gl + arm + ind).part('Mirror R', pivot=pv, parent='Door front R', sub=1))
def handles(P):
    for (hz, hy), nm in zip(K.handles, ('Door front R', 'Door rear R')):
        pv = [q for q in P if q.name == nm][0].pivot; secs = []
        for t in np.linspace(-1, 1, 13): z = hz + t * .098; x = np.interp(t, (-1, 1), (float(SK.fx(hz - .098, hy)), float(SK.fx(hz + .098, hy)))) + .030 * (1 - abs(t) ** 4.5) - .004; k = 1 - .35 * abs(t) ** 6; secs.append([(x + a, hy + .0035 * (1 - t * t) + b, z) for a, b in sq(.0075 * k, .0135 * k, .75, 14)])
        cup = facing(sheet(np.array([[(float(SK.fx(hz + u * .080, hy)) * 0 + float(SK.fx(hz + u * .080, hy - .004 + v * .026)) - .0006 + .0012, hy - .004 + v * .026, hz + u * .080) for u in np.linspace(-1, 1, 5)] for v in (-1, 0, 1)]), 'GAP'), (1, 0, 0)); P.append(loft(secs, 'PAINT').part(nm.replace(' R', '') + ' handle R', pivot=pv, parent=nm, sub=1))
def wipers(P):
    scz = lambda x, y: float(next(z for z in np.linspace(1.15, .1, 1400) if SK.field(np.array([abs(x)]), np.array([y]), np.array([z]))[0] < 0))
    for nm, piv, tipx, tipy, ln in (('Wiper driver', (.60, .955), -.02, 1.005, .62), ('Wiper passenger', (-.05, .955), -.60, .990, .52)):
        p0 = np.array([piv[0], piv[1], scz(*piv) + .020]); bl = []
        for t in np.linspace(0, 1, 14): x = piv[0] - .035 + (tipx - piv[0] + .035) * t; y = .972 + (tipy - .972) * t + .010 * np.sin(t * np.pi); bl.append((x, y, scz(x, y) + .007))
        bl = np.array(bl); q_ = bl * [np.sign(bl[:, 0].mean()) or 1, 1, 1]; nb = np.tile([0., .866, .5], (len(bl), 1)); bl = bl - nb * .0030; m_ = bl[6]; o = sweep(bl, sq(.0014, .0052, .8, 8), 'WIPER', up=nb) + sweep(bl + nb * .0068, sq(.0055, .0030, .6, 10), 'WIPER', up=nb) + sweep(smoothline([p0, p0 + (m_ - p0) * .35 + [0, .004, .016], p0 + (m_ - p0) * .8 + [0, .004, .016], m_ + [0, .003, .011]], 14), sq(.0095, .0045, .5, 8), 'WIPER', scale=np.linspace(1.25, .65, 14)) + lathe([(-.012, .013), (.006, .0125), (.010, .008), (.011, 0)], 16, 2, 'WIPER').at(p0, rot(0, -55)); P.append(o.part(nm, pivot=p0, sub=1))
    # the back one, parked: spindle on the metal under the glass, arm and blade lying together along the bottom of the screen, rubber edge on the glass
    gl = lambda x, y: E_(abs(x), y, -1) * [np.sign(x) or 1, 1, 1]; p0 = E_(0, 1.044, -1); bx = np.linspace(-.030, -.385, 18); bl = np.array([gl(x, 1.083 + .020 * (-x - .03) / .355) for x in bx]); nb = nrm(bl * [-1, 1, 1]) * [-1, 1, 1]; bl = bl + nb * .0045; up_ = nb.mean(0); up_ /= np.linalg.norm(up_); m_ = bl[9]; n0 = nrm(p0[None])[0]
    o = sweep(bl, sq(.0013, .0050, .8, 8), 'WIPER', up=nb) + sweep(bl + nb * .0062, sq(.0046, .0026, .6, 10), 'WIPER', up=nb, scale=np.r_[.75, np.ones(16), .75])
    arm_ = smoothline([p0 + n0 * .014, p0 + n0 * .019 + (m_ - p0) * .22, p0 + (m_ - p0) * .62 + up_ * .017, m_ + up_ * .0125], 18); o = o + sweep(arm_, sq(.0085, .0042, .5, 12), 'WIPER', up=up_, scale=np.linspace(1.45, .72, 18)) + block(.015, .0060, .0052, .002, 'WIPER').at(m_ + up_ * .0095, rot(0, 150))
    o = o + lathe([(-.006, .0195), (.010, .019), (.018, .0150), (.0205, .008), (.021, 0)], 24, 2, 'WIPER').at(p0, rot(0, 150)); P.append(o.part('Wiper rear', pivot=p0, parent='Tailgate', sub=1))
RT, RIM, TW = .322, R_.flange(17), .215
def tyre(RT=RT, RIM=RIM, TW=TW):
    """rolling radius, rim edge radius, width"""
    h = RT - RIM; w = TW / 2; pr = [(w * .76, RIM - .006), (w * .86, RIM + .001), (w * .905, RIM + .006), (w * .885, RIM + .012), (w * .945, RIM + h * .22), (w * .985, RIM + h * .42), (w * .992, RIM + h * .455), (w * .985, RIM + h * .49), (w * .980, RIM + h * .66), (w * .955, RIM + h * .80), (w * .965, RIM + h * .825), (w * .920, RT - .011), (w * .865, RT - .0045)]
    tread = [(w * .80, RT - .0025), (w * .60, RT - .0008), (w * .592, RT - .0030), (w * .580, RT - .0078), (w * .505, RT - .0078), (w * .493, RT - .0030), (w * .485, RT - .0004), (w * .25, RT), (w * .242, RT - .003), (w * .230, RT - .0078), (w * .150, RT - .0078), (w * .138, RT - .003), (w * .130, RT)]; full = pr + tread; full = np.array(full + [(-a, r) for a, r in full[::-1]]); nb = 44; st_ = 2 * np.pi / nb; off = np.array([-.115, -.085, .085, .115]); ang = np.concatenate([(i + np.r_[off, .5]) * st_ for i in range(nb)]); cutk = np.tile([0, 1, 1, 0, 0], nb).astype(float); V = []
    for x, r in full:
        out = abs(x) > w * .595; mid_ = abs(x) < w * .49 and abs(x) > w * .24; sh = .5 * st_ if mid_ else 0; skew = .35 * st_ * np.sign(x) * ((abs(x) - w * .6) / (w * .3) if out else (abs(x) - w * .37) / (w * .13) if mid_ else 0); d = .0058 * np.clip((r - (RT - .016)) / .006, 0, 1) if out else .0052 if mid_ and r > RT - .002 else 0; rr = r - cutk * d; V.append(np.stack([np.full(len(ang), x), rr * np.cos(ang + skew + sh), rr * np.sin(ang + skew + sh)], 1))
    return M(np.array(V).reshape(-1, 3), grid_faces(len(full), len(ang), True), 'TYRE').out()
WHEEL = dict(style='split', dia=17, width=TW - .022, et=.050, tw=TW, rt=RT)
def wheels(P):
    W_ = WHEEL
    x = K.W / 2 - TW / 2 - .010; ty, al = tyre(W_['rt'], R_.flange(W_['dia']), W_['tw']), R_.wheel(W_['style'], W_['dia'], width=W_['width'], et=W_['et']); disc = lathe([(-.004, .052), (.022, .050), (.024, .066), (-.002, .070), (-.002, .148), (-.008, .150), (-.020, .150), (-.026, .148), (-.026, .070)], 48, 0, 'DISC') + lathe([(-.030, .11), (-.032, .11), (-.032, 0)], 24, 0, 'UNDER')
    cal = [(a, r) for r in (.098, .172) for a in np.linspace(-.42, .42, 9)]; sec = np.array([[(xx, r * np.cos(a), r * np.sin(a)) for xx, r in ((-.046, .100), (.018, .100), (.030, .118), (.030, .158), (.018, .172), (-.046, .172))] for a in np.linspace(-.42, .42, 9)]); ca = loft(sec, 'METAL')
    for nm, sx, z in (('FR', 1, wf), ('FL', -1, wf), ('RR', 1, wr), ('RL', -1, wr)):
        p = np.array([sx * (x - float(K.planF(z)) * 0), RT, z]); hub = Part('Hub ' + nm, np.zeros((0, 3)), [], 'METAL', pivot=p); P.append(hub); f = (lambda m: m) if sx > 0 else (lambda m: m.at(R=rot(1, 180))); P.append(f(al).at(p).part('Wheel ' + nm, pivot=p, parent='Hub ' + nm, sub=1)); P.append(f(ty).at(p).part('Tyre ' + nm, pivot=p, parent='Wheel ' + nm, sub=0, sharp=38)); d = f(disc); P.append(d.at(p).part('Brake disc ' + nm, pivot=p, parent='Wheel ' + nm, sub=1)); P.append((ca if sx > 0 else ca.mirror()).at(p, rot(0, 62 if z > 0 else -62) if sx > 0 else rot(0, 62 if z > 0 else -62)).part('Brake calliper ' + nm, pivot=p, parent='Hub ' + nm, sub=1))
def under(P):
    o = M()
    for ax in (wf, wr):
        r = K.R + K.arch + .012; q = np.radians(np.linspace(-24, 204, 27)); X = [.86, .80, .70, .60, .55]; g = np.array([[(min(xx, float(SK.fx(ax + min(r, r) * np.cos(a), max(K.R + r * np.sin(a), .2), lo=.3)) - .022 if j == 0 else 9) if j == 0 else xx, K.R + r * np.sin(a), ax + r * np.cos(a)) for j, xx in enumerate(X)] for a in q]); s = sheet(g, 'UNDER'); c = s.v[list(s.f[60])].mean(0); f = s.f[60]; n = np.cross(s.v[f[2]] - s.v[f[0]], s.v[f[3]] - s.v[f[1]]); s = s if n @ (np.array([c[0], K.R, ax]) - c) > 0 else s.flip(); inner = sheet(np.array([[(.55, K.R + rr * np.sin(a), ax + rr * np.cos(a)) for rr in (0.02, r * .5, r)] for a in q]), 'UNDER'); inner = facing(inner, (1, 0, 0)); li = s + inner; nm = 'front' if ax > 0 else 'rear'; P.append(li.part('Arch liner ' + nm + ' R', sub=1)); P.append(li.mirror().part('Arch liner ' + nm + ' L', sub=1))
    tray = facing(sheet(np.array([[(x, .185 + .02 * (abs(z) > 1.6), z) for x in np.linspace(-.76, .76, 7)] for z in np.linspace(-.96, .92, 12)]), 'UNDER'), (0, -1, 0)); f2 = facing(sheet(np.array([[(x, .215, z) for x in np.linspace(-.55, .55, 5)] for z in np.linspace(.92, 1.98, 8)]), 'UNDER'), (0, -1, 0)); r2 = facing(sheet(np.array([[(x, .235 + .06 * (z < -1.9), z) for x in np.linspace(-.55, .55, 5)] for z in np.linspace(-2.02, -.96, 8)]), 'UNDER'), (0, -1, 0)); P.append((o + tray + f2 + r2).part('Underneath', sub=1))
def pod_(x, z, front):
    """the window switches: a gloss plinth let into the armrest, rockers proud of it with a lip to pull"""
    if not front: return block(.017, .014, .026, .006, 'GLOSS').at((x - .0235, .695, z)) + block(.0095, .0032, .0125, .0022, 'CABIN').at((x - .0235, .7110, z)) + block(.0092, .0022, .0022, .0014, 'CABIN').at((x - .0235, .7142, z + .0105))
    o = block(.0235, .014, .052, .007, 'GLOSS').at((x - .0235, .695, z + .003))
    for dx in (-.0335, -.0135):
        for dz, h in ((.031, .0125), (.003, .0125), (-.024, .0100)): o = o + block(.0088, .0032, h, .0022, 'CABIN').at((x + dx, .7110, z + dz)) + (block(.0085, .0022, .0022, .0014, 'CABIN').at((x + dx, .7142, z + dz + h - .002)) if dz > 0 else M())
    return o
def cards(P):
    """door cards: a soft top, an armrest with its pull, a pocket and a speaker"""
    for nm, zl, zh in (('front', zb, zd), ('rear', zr, zb)):
        rows = []; n = 34; fr = nm == 'front'; ts = np.unique(np.r_[np.linspace(0, 1, 27), .468, .474, .585, .591, .612, .618, .772, .778])
        for t in ts:
            row = []
            for u in np.linspace(0, 1, n):
                yd = .315 + .675 * t; z = zl(yd) + (zh(yd) - zl(yd)) * (.03 + .94 * u); y = .315 + (belt(z) + .004 - .315) * t; x = float(SK.fx(z, y)) - .052; arm_ = np.exp(-((yd - .672) / .034) ** 4) * st(.02, .14, u) * st(.99, .80, u); pock = np.exp(-((yd - .42) / .075) ** 4) * st(.06, .16, u) * st(.99, .88, u); groove = .0045 * sum(np.exp(-((t - c) / .006) ** 2) for c in (.471, .588, .615, .775)); x -= .012 + .052 * arm_ + .022 * pock + .014 * st(.74, .84, t) * st(1.02, .95, t) - groove; row.append((x, y, z))
            rows.append(row)
        g = np.array(rows); s = facing(sheet(g, 'CABIN'), (-1, 0, 0)); tm = (ts[1:] + ts[:-1]) / 2; s.m = ['PADDING' if t > .775 else 'LEATHER' if .471 < t < .588 else 'SEAT' if .615 < t < .775 else 'CABIN' for t in np.repeat(tm, n - 1)]; zz = lambda u: zl(.7) + (zh(.7) - zl(.7)) * u; hy_ = lambda u, yd: .315 + (belt(zz(u)) + .004 - .315) * (yd - .315) / .675; xi = lambda u, y: float(SK.fx(zz(u), y)) - .064
        o = s + tubeq(smoothline([(xi(.60, .795) - .004, .795, zz(.60)), (xi(.66, .795) - .022, .797, zz(.66)), (xi(.76, .795) - .022, .797, zz(.76)), (xi(.82, .795) - .004, .795, zz(.82))], 10), .0065, 8, 'CHROME') + block(.004, .028, .060, .008, 'GLOSS').at((xi(.71, .795) + .002, .795, zz(.71))); u0 = .80 if fr else .78; o = o + lathe([(0, .082), (-.007, .080), (-.009, .074), (-.004, .070), (-.005, 0)], 32, 0, 'SPEAKER').at((xi(u0, .46) - .010, .455, zz(u0))) + pod_(xi(.62, .69), zz(.62), fr) + sweep([(xi(u, .86) - .014, .853, zz(u)) for u in np.linspace(.06, .94, 12)], sq(.0025, .0040, .6, 8), 'TRIM')
        dn = 'Door ' + nm + ' R'; pv = [q for q in P if q.name == dn][0].pivot; P.append(o.part('Door ' + nm + ' card R', pivot=pv, parent=dn, sub=1)); marks = M()
        for k, dx, dz in (('window', -.0335, .031), ('window', -.0135, .031), ('window', -.0335, .003), ('window', -.0135, .003), ('mirror', -.0335, -.024), ('lock', -.0135, -.024)) if fr else (('window', -.0235, .0),): marks = marks + mark(k, (xi(.62, .69) + dx, .7142, zz(.62) + dz), (1, 0, 0), (0, 0, 1), .0125)
        P.append(marks.part('Door ' + nm + ' switch symbols R', pivot=pv, parent=dn, sub=0))
        sl = [(float(SK.fx(z, belt(z) + .002)) + .0012, belt(z) + .0005, z) for z in np.linspace(zl(1.0) + .012, zh(.91) - .012, 20)]; P.append((sweep(sl, sq(.0045, .0055, .5, 8), 'CHROME') + sweep([(a - .030, b + .004, c) for a, b, c in sl], sq(.008, .006, .5, 8), 'RUBBER')).part('Door ' + nm + ' waist strip R', pivot=pv, parent=dn, sub=1))
def linings(P):
    o = M()
    for N_ in L_['trims']: n = nrm(N_.reshape(-1, 3)).reshape(N_.shape); o = o + facing(sheet(N_ - n * .026, 'LINING'), (-1, -.3, 0))
    P.append(o.part('Pillar trims R', sub=1)); g = np.array([[(x, float(SK.fy(x, z)) - .030, z) for x in np.linspace(-.545, .545, 15)] for z in np.linspace(-1.62, .150, 22)]); P.append(facing(sheet(g, 'LINING'), (0, -1, 0)).part('Headlining', sub=1))
    sd = []; 
    for t in np.linspace(0, 1, 8): y = .36 + (1.03 - .36) * t; sd.append([(min(.70, float(SK.fx(z, max(y, .45))) - .06), y, z) for z in np.linspace(-.90, -1.88, 12)])
    P.append(facing(sheet(np.array(sd), 'CABIN'), (-1, 0, 0)).part('Boot side R', sub=1)); tg = np.array([[(x, y, float(E_(abs(x), max(y, .68), -1)[2]) + .045) for x in np.linspace(-.56, .56, 11)] for y in np.linspace(.60, 1.055, 7)]); P.append(facing(sheet(tg, 'CABIN'), (0, 0, 1)).part('Tailgate card', pivot=(0, 1.36, -1.6), parent='Tailgate', sub=1))
    b = facing(sheet(np.array([[(x, y, -1.99 + .10 * abs(x) ** 2) for x in np.linspace(-.66, .66, 9)] for y in (.33, .48, .66)]), 'GAP'), (0, 0, -1)); P.append(b.part('Rear panel', sub=0)); cowl = []
    for t in np.linspace(0, 1, 4): cowl.append([(x, .968 - .010 * abs(x) ** 2 * 2 - .018 * np.sin(t * np.pi), 1.045 - .10 * abs(x) ** 2 + (t - .5) * .085) for x in np.linspace(-.74, .74, 17)])
    P.append(facing(sheet(np.array(cowl), 'PLASTIC'), (0, 1, 0)).part('Scuttle', sub=1))
def build(P):
    lamps(P); vents(P); plates(P); mirror_(P); handles(P); wipers(P); wheels(P); under(P); cards(P); linings(P); return P
