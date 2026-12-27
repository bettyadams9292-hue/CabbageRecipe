"""The hatchback's boot and roof lining: load floor over a spare wheel, side trims, sill, sealed frame, struts, tailgate trim; lining, visors, console, grab handles, rear lamp and belts."""
import numpy as np
from turned import *
from press import smoothline, Part
import hatch_fit as F, rims as R_
from hatch_body import SK, S, T, E_, lay, wr, wf, K, corner, belt, wtop, curve
from hatch_inside import sum_
from hatch_fit import nrm, facing
st = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
side = lambda y: S(corner(y), y)
HINGE = np.array([0, 1.36, -1.60]); FLOOR = .500
def aperture():
    """the right half of the opening's edge, sill to roof, and its frame's four rows going in"""
    P = lay([E_(0, .655, -1), E_(.30, .655, -1), E_(.50, .658, -1), E_(.592, .672, -1), E_(.628, .76, -1), E_(.640, .832, -1), E_(.655, .91, -1), side(.984), side(1.045), side(1.12), side(1.24), side(1.318), S(-1.590, 1.372), T(.44, -1.598), T(.2, -1.609), T(0, -1.612)], 80); n = nrm(P); c = np.array([0, 1.00, -1.90]) - P; c -= n * (c * n).sum(1)[:, None]; c /= np.linalg.norm(c, axis=1)[:, None]; tang = np.gradient(P, axis=0); tang /= np.linalg.norm(tang, axis=1)[:, None]; c -= tang * (c * tang).sum(1)[:, None]; c /= np.linalg.norm(c, axis=1)[:, None]
    for _ in range(6): c[1:-1] = (c[:-2] + c[1:-1] * 2 + c[2:]) / 4
    rows = [P - n * a + c * b for a, b in ((.012, -.004), (.030, .004), (.042, .018), (.046, .038), (.052, .044), (.085, .046))]
    for r in rows: r[0, 0] = r[-1, 0] = 0
    return P, n, c, rows
def frame(rows):
    g = np.array(rows); s = facing(sheet(g, 'PAINT'), (0, 0, -1)); q = [i for i in range(len(s.f)) if .2 < abs(s.v[list(s.f[i])].mean(0)[0])][:1]; o = s + s.mirror(); seal = (rows[3] + rows[4]) / 2; ring = np.vstack([seal, (seal * [-1, 1, 1])[::-1][1:-1]]); return o, tubeq(ring, .0085, 10, 'RUBBER', closed=True)
def sidewall(rows):
    """moulded trim, bellied out over the wheel, a pocket behind it"""
    ie = rows[5]; k = (ie[:, 1] > .66) & (ie[:, 0] > .3) & (ie[:, 1] < 1.2); oy = np.argsort(ie[k][:, 1]); zi = lambda y: float(np.interp(y, ie[k][oy][:, 1], ie[k][oy][:, 2])); g = []
    ys = np.r_[np.linspace(FLOOR - .02, .775, 12), .782, .788, np.linspace(.80, .945, 7), .952, .955]
    for y in ys:
        z1 = min(zi(max(y, .67)), -1.90) if y < .70 else zi(y); row = []
        for u in np.linspace(0, 1, 34):
            z = -1.19 + (z1 + 1.19) * u; r = np.hypot(y - K.R, z - wr); out = min(.655, float(SK.fx(z, max(y, .45))) - .075); over = st(.455, .395, r); x = out + (.512 - out) * over * (out > .512); x -= .010 * st(.779, .790, y) - .0; x -= .022 * st(.935, .952, y); x += .016 * np.exp(-((y - .69) / .055) ** 4) * np.exp(-((z + 1.86) / .055) ** 4); row.append((x, y, z))
        g.append(row)
    s = facing(sheet(np.array(g), 'CABIN'), (-1, 0, 0)); ym = np.array([s.v[list(q)].mean(0)[1] for q in s.f]); s.m = ['CARPET' if a < .778 else 'GAP' if a < .7885 else 'CABIN' for a in ym]; return s
def boot(P):
    add = P.append; Pt, n, c, rows = aperture(); fr, seal = frame(rows); add(fr.part('Boot frame', sub=1)); add(seal.part('Boot seal', sub=1)); sw = sidewall(rows)
    loop = lambda x, y, z: tubeq([(x + .020 * np.cos(a), y + .024 * np.sin(a), z) for a in np.linspace(0, np.pi, 12)], .0032, 8, 'METAL') + block(.030, .003, .010, .002, 'PLASTIC').at((x, y - .001, z))
    hook = lambda x, y, z: block(.004, .016, .012, .003, 'CABIN').at((x, y, z)) + tubeq(smoothline([(x - .003, y + .008, z), (x - .020, y + .002, z), (x - .026, y - .010, z), (x - .022, y - .018, z)], 10), .0042, 8, 'CABIN')
    d = hook(.628, .845, -1.70); add((sw + d).part('Boot trim R', sub=1)); lamp = block(.004, .014, .030, .003, 'CABIN').at((.622, .885, -1.52)) + block(.003, .010, .025, .002, 'DOME').at((.619, .885, -1.52)); sock = lathe([(0, .017), (.004, .0165), (.005, .013), (.007, .0125), (.0075, 0)], 24, 0, 'PLASTIC').flip().at(R=rot(1, 180)).at((.634, .850, -1.80)); add((sw.mirror() + d.mirror() + lamp.mirror() + sock.mirror()).part('Boot trim L', sub=1))
    # load floor: a carpeted board, wider behind the arches, with a lift handle; hinged at its front edge
    zz = np.r_[np.linspace(-1.225, -1.66, 10), -1.70, -1.735, -1.77, np.linspace(-1.80, -1.915, 5)]; w = lambda z: .500 + .128 * st(-1.70, -1.775, z); prof = lambda y: np.array([[(x * w(z), y, z) for x in np.linspace(-1, 1, 21)] for z in zz]); top = facing(sheet(prof(FLOOR), 'CARPET'), (0, 1, 0)); bot = facing(sheet(prof(FLOOR - .016), 'UNDER'), (0, -1, 0)); rim_ = [(x * w(z), z) for x, z in [(1, z) for z in zz] + [(x, zz[-1]) for x in np.linspace(.9, -.9, 19)] + [(-1, z) for z in zz[::-1]]]; e = facing(sheet(np.array([[(x, y, z) for x, z in rim_] for y in (FLOOR - .016, FLOOR)]), 'CARPET'), (0, 0, -1)); hd = loft([[(a * k, FLOOR + y, -1.862 + b * k) for a, b in sq(.058, .021, .55, 24)] for k, y in ((1, -.002), (1, .0025), (.95, .004), (.80, .0035), (.74, -.004), (.70, -.0095), (.3, -.010))], 'PLASTIC') + block(.040, .0025, .008, .002, 'GLOSS').at((0, FLOOR + .0008, -1.871)); add((top + bot + e + hd).part('Boot floor', pivot=(0, FLOOR, -1.225), sub=1))
    # under it: the well, a space-saver on its steel rim, the jack
    TV = rot(2, 90); sp = (R_.wheel('steel', 16, .110, .030) + F.tyre(.292, R_.flange(16), .135)).at((0, .385, -1.605), TV); add((sp + lathe([(0, .030), (.020, .029), (.024, .012), (.060, .010), (.062, 0)], 8, 1, 'BUCKLE').at((0, .432, -1.605))).part('Spare wheel', pivot=(0, .385, -1.605), sub=0, sharp=38)); jk = block(.16, .018, .024, .004, 'METAL').at((-.40, .42, -1.82)) + tubeq([(-.54, .445, -1.82), (-.26, .445, -1.82)], .007, 8, 'METAL') + lathe([(-.012, .020), (.012, .020)], 12, 0, 'METAL').at((-.41, .445, -1.82)); wl = facing(sheet(np.array([[(x, .300 + .185 * st(.40, .60, abs(x)), z) for x in np.linspace(-.64, .64, 15)] for z in np.linspace(-1.24, -1.93, 8)]), 'UNDER'), (0, 1, 0)); add((wl + jk).part('Boot well', sub=1))
    # sill: ribbed plastic from the seal down to the floor, and the striker
    pr = [(-2.030, .634), (-2.020, .668), (-2.008, .676), (-1.990, .678), (-1.945, .678), (-1.932, .674), (-1.924, .660), (-1.918, .600), (-1.914, FLOOR - .02)]; xs = np.linspace(-.60, .60, 25); sl = facing(sheet(np.array([[(x, y - .010 * abs(x / .6) ** 3, z + .075 * abs(x / .6) ** 3 * (z < -1.93)) for x in xs] for z, y in pr]), 'PLASTIC'), (0, 1, -.2)); ribs = sum_([sweep([(x, .6788 - .010 * abs(x / .6) ** 3, z + .075 * abs(x / .6) ** 3) for x in np.linspace(-.46, .46, 21)], sq(.0022, .0016, .6, 6), 'PLASTIC') for z in (-1.985, -1.975, -1.965, -1.955)]); sk = block(.030, .003, .016, .002, 'METAL').at((0, .679, -2.006)) + tubeq(smoothline([(-.012, .676, -2.012), (-.012, .700, -2.016), (.012, .700, -2.016), (.012, .676, -2.012)], 16), .0045, 8, 'CHROME'); tie = sum_([loop(s * .47, FLOOR + .002, z) for s in (-1, 1) for z in (-1.27, -1.885)]); add((sl + ribs + sk + tie).part('Boot sill', sub=1))
    # the seat backs from behind: carpeted boards split 60/40, with their catches
    Rb = rot(0, -24); at = np.array([0, .485, -1.145]); bd = sum_([block((b - a) / 2, .275, .006, .005, 'CARPET').at((((a + b) / 2), .292, -.0600)) for a, b in ((-.662, .176), (.184, .662))]) + sum_([block(.022, .012, .006, .003, 'PLASTIC').at((x, .52, -.0665)) + block(.012, .005, .003, .001, 'BUCKLE').at((x, .52, -.0720)) for x in (-.60, .60)]); add(bd.at(at, Rb).part('Seat back boards', sub=1))
    # shelf: carpeted, on ledges, with its pegs
    zz = np.linspace(-1.335, -1.800, 12); wz = lambda z: min(.640, float(SK.fx(z, .97)) - .085); up_ = lambda y: np.array([[(x * wz(z), y + .004 * (1 - x * x), z) for x in np.linspace(-1, 1, 19)] for z in zz]); ed = [(x * wz(z), z) for x, z in [(1, z) for z in zz] + [(x, zz[-1]) for x in np.linspace(.88, -.88, 15)] + [(-1, z) for z in zz[::-1]] + [(x, zz[0]) for x in np.linspace(-.88, .88, 15)]]; ed.append(ed[0]); sh = facing(sheet(up_(.974), 'CARPET'), (0, 1, 0)) + facing(sheet(up_(.958), 'CARPET'), (0, -1, 0)); es = sheet(np.array([[(x, y, z) for x, z in ed] for y in (.958, .974)]), 'CABIN'); q = es.f[4]; nn = np.cross(es.v[q[2]] - es.v[q[0]], es.v[q[3]] - es.v[q[1]]); es = es if nn[0] > 0 else es.flip(); add((sh + es + sum_([lathe([(-.012, .008), (.012, .008), (.013, 0)], 12, 0, 'PLASTIC').at((s * (wz(-1.40) + .004), .966, -1.40)) for s in (-1, 1)])).part('Parcel shelf', pivot=(0, .966, -1.40), sub=1))
    # gas struts: the body's end and the tailgate's end, each on its own ball
    A, B_ = np.array([.612, .905, -1.905]), np.array([.560, 1.195, -1.768]); u = (B_ - A) / np.linalg.norm(B_ - A)
    for s, nm in ((1, 'R'), (-1, 'L')):
        m = np.array([s, 1, 1]); a, b, d = A * m, B_ * m, u * m; add((tubeq([a + d * t for t in (.012, .10, .20, .262)], .0095, 14, 'GLOSS') + lathe([(-.010, .009), (.010, .009), (.012, 0)], 12, 0, 'PLASTIC').at(a)).part('Tailgate strut ' + nm, pivot=a, sub=1)); add((tubeq([b - d * t for t in (.0, .10, .20, .290)], .0042, 10, 'CHROME') + lathe([(-.010, .009), (.010, .009), (.012, 0)], 12, 0, 'PLASTIC').at(b)).part('Tailgate strut rod ' + nm, pivot=b, parent='Tailgate', sub=1))
def tailgate_card(P):
    """moulded lower trim with pull-down pockets, latch and clips; slim trims up round the glass"""
    xs = np.linspace(-.585, .585, 41); ys = np.r_[.672, .676, .684, np.linspace(.70, 1.03, 15), 1.044, 1.052, 1.056]; g = []
    for j, y in enumerate(ys):
        row = []; lim = .585 + .040 * st(.68, .90, y)
        for x in xs:
            xx = x / .585 * lim; e = min(1 - abs(x) / .585, 1) * .585; edge = st(0, .030, e) * st(.670, .695, y) * st(1.058, 1.036, y); inn = .012 + .030 * edge + .010 * st(.70, .78, y) * st(1.0, .92, y) * st(.02, .09, e); pk = np.exp(-((abs(xx) - .27) / .075) ** 6) * np.exp(-((y - .728) / .024) ** 4); row.append((xx, y, float(E_(abs(xx), y, -1)[2]) + inn - .030 * pk))
        g.append(row)
    o = facing(sheet(np.array(g), 'CABIN'), (0, 0, 1)); o = o + block(.055, .026, .022, .006, 'PLASTIC').at((0, .700, float(E_(0, .70, -1)[2]) + .040)) + block(.012, .020, .005, .002, 'GAP').at((0, .694, float(E_(0, .70, -1)[2]) + .063)) + sum_([lathe([(0, .0095), (.0025, .009), (.003, 0)], 16, 2, 'PLASTIC').at((x, y, float(E_(abs(x), y, -1)[2]) + (.052 if abs(x) < .5 else .046))) for x in (-.46, 0, .46) for y in (.80, .98)])
    from hatch_body import L_
    g0, g1, gs = L_['g0'], L_['g1'], L_['gs']; ring = np.vstack([g0, gs[1:], g1[::-1][1:]]); ring = np.vstack([ring, (ring * [-1, 1, 1])[::-1][1:-1]]); nn = nrm(ring * np.where(ring[:, :1] < 0, [-1, 1, 1], [1, 1, 1])) * np.where(ring[:, :1] < 0, [-1, 1, 1], [1, 1, 1]); cc = np.array([0, 1.19, -1.85]) - ring; cc /= np.linalg.norm(cc, axis=1)[:, None]; pth = ring - nn * .020 - cc * .012; o = o + sweep(pth, sq(.026, .0085, .6, 12), 'CABIN', up=nn, closed=True)
    P.append(o.part('Tailgate card', pivot=HINGE, parent='Tailgate', sub=1))
def roof(P):
    add = P.append; ditch = lambda z: float(curve((-1.62, .512), (-1.0, .552), (-.4, .562), (.0, .548), (.14, .535))(z)); zz = np.r_[-1.588, -1.580, np.linspace(-1.56, .118, 30), .138, .146]; us = np.r_[np.linspace(-1, 1, 33)]; g = []
    drop = lambda z: .030 + .012 * st(-1.50, -1.585, z) - .016 * st(.12, .146, z) - .010 * st(-1.57, -1.588, z)
    for z in zz: p = np.array([(abs(u) * (ditch(z) + .022), float(SK.fy(abs(u) * (ditch(z) + .022), z)), z) for u in us]); n = nrm(p); q = p - n * drop(z); q[:, 0] *= np.sign(us) + (us == 0); g.append(q)
    s = facing(sheet(np.array(g), 'LINING'), (0, -1, 0)); add(s.part('Headlining', sub=1)); lin = lambda x, z: float(SK.fy(abs(x), z)) - drop(z)
    slope_ = lambda x, z: np.degrees(np.arctan((lin(x, z - .04) - lin(x, z + .04)) / .08))
    # console: a moulded pod with two reading lamps, switches, the alarm sensor's grille and a specs holder
    z0 = .010; a = slope_(0, z0); R = rot(0, a); at = np.array([0, lin(0, z0), z0]); pod = loft([[(p * k, y, q * k) for p, q in sq(.092, .098, .45, 32)] for k, y in ((1.03, .004), (1.0, -.006), (.95, -.0125), (.80, -.0155), (.40, -.0165))], 'LINING')
    pod = pod + sum_([block(.026, .0025, .019, .004, 'DOME').at((x, -.0160, .042), rot(2, 0)) + block(.0085, .0030, .0060, .002, 'CABIN').at((x, -.0168, .010)) for x in (-.044, .044)]) + block(.012, .0030, .0075, .002, 'CABIN').at((0, -.0170, .010)) + block(.056, .0025, .026, .008, 'LINING').at((0, -.0172, -.040)) + block(.014, .0020, .0035, .001, 'GAP').at((0, -.0192, -.062)) + sum_([block(.0010, .0015, .010, .0005, 'GAP').at((x, -.0168, .044)) for x in np.linspace(-.010, .010, 6)]); add(pod.at(at, R).part('Roof console', sub=1))
    # visors: padded, stitched round, on a corner pivot with a clip; a mirror behind a sliding cover
    for s in (-1, 1):
        zc = .066; xc = s * .335; aa = slope_(xc, zc); R = rot(0, aa); at = np.array([xc, lin(xc, zc) - .013, zc]); v = loft([[(p * k, y, q * k) for p, q in sq(.172, .070, .28, 36)] for k, y in ((.90, .0085), (.985, .0055), (1.0, 0), (.985, -.0055), (.90, -.0085), (.3, -.0090))], 'LINING') + tubeq([(p * .965, -.0066, q * .925) for p, q in sq(.172, .070, .28, 40)], .0010, 6, 'STITCHLIGHT', closed=True)
        v = v + block(.060, .0022, .034, .003, 'LINING').at((0, -.0100, .004)) + block(.042, .0012, .025, .002, 'MIRROR').at((-s * .006, -.0122, .004)) + tubeq([(s * .150, .002, .066), (-s * .150, .002, .066)], .0042, 10, 'LINING'); mt = lathe([(-.012, .013), (.004, .013), (.007, .009), (.008, 0)], 16, 1, 'LINING').flip().at((s * .158, .008, .066)) + block(.011, .010, .010, .003, 'LINING').at((-s * .158, .006, .066)); add((v + mt).at(at, R).part('Sun visor ' + ('R' if s > 0 else 'L'), pivot=at + R @ np.array([0, .002, .066]), sub=1))
    # grab handles over three doors; the back two with a coat hook. On the rail between the window and the roof
    def handle(z, coat):
        zs = np.linspace(z - .088, z + .088, 15); rail = np.array([S(q, float(wtop(q)) + .034) for q in zs]); n = nrm(rail); b = rail - n * .030; k = np.sin(np.linspace(0, np.pi, 15)) ** .45; p = b - n * (.006 + .030 * k[:, None]) - np.array([0, .010, 0]) * k[:, None]; o = sweep(p, sq(.0068, .0095, .7, 12), 'LINING', up=(0, 1, 0), scale=np.r_[1.25, 1.12, np.ones(11), 1.12, 1.25]) + sum_([block(.0075, .0150, .0165, .004, 'LINING').at(b[i] - n[i] * .003) for i in (0, -1)])
        if coat: o = o + tubeq(smoothline([b[2] - n[2] * .006, b[2] - n[2] * .020 - [0, .006, 0], b[2] - n[2] * .026 - [0, .018, 0], b[2] - n[2] * .018 - [0, .024, 0]], 10), .0036, 8, 'LINING')
        return o
    add(handle(.02, False).mirror().part('Grab handle front L', sub=1)); hb = handle(-.72, True); add(hb.part('Grab handle rear R', sub=1)); add(hb.mirror().part('Grab handle rear L', sub=1))
    zc = -.80; at = np.array([0, lin(0, zc), zc]); add((loft([[(p * k, y, q * k) for p, q in sq(.064, .040, .5, 28)] for k, y in ((1.04, .003), (1, -.004), (.93, -.0085), (.84, -.0085))], 'LINING') + loft([[(p * k, y, q * k) for p, q in sq(.054, .032, .5, 28)] for k, y in ((1, -.007), (.98, -.0110), (.85, -.0130), (.3, -.0138))], 'DOME')).at(at, rot(0, slope_(0, zc))).part('Rear lamp', sub=1))
    # back belts: from the pillar down beside each outer seat, middle one out of the lining
    for s, nm in ((1, 'R'), (-1, 'L')):
        p = smoothline([(s * .612, 1.115, -1.395), (s * .600, 1.02, -1.372), (s * .588, .92, -1.300), (s * .606, .72, -1.165), (s * .628, .560, -1.080)], 18); add((sweep(p, sq(.0008, .023, .4, 8), 'BELT', up=(0, .25, 1)) + block(.010, .020, .032, .006, 'LINING').at((s * .620, 1.120, -1.392)) + block(.004, .030, .018, .003, 'CHROME').at((s * .592, .86, -1.262), rot(0, 20)) + block(.007, .020, .020, .004, 'CABIN').at((s * .592, .885, -1.276), rot(0, 20))).part('Rear belt ' + nm, sub=1))
    add((sum_([block(.011, .016, .010, .004, 'CABIN').at((x, .640, -1.085), rot(0, -24)) + block(.0075, .006, .0075, .002, 'BUCKLE').at((x, .656, -1.092), rot(0, -24)) for x in (-.205, .150, .205)])).part('Rear buckles', sub=1))
DROPPED = ('Boot side R', 'Tailgate card', 'Headlining', 'Sun visor L', 'Sun visor R', 'Roof console', 'Parcel shelf')
def build(P):
    P[:] = [p for p in P if p.name not in DROPPED]; boot(P); tailgate_card(P); roof(P); return P
