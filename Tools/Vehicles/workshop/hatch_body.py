"""The family hatchback's bodywork, panel by panel (right side; the left is its reflection)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from press import *
import hero
import press as _p
K = hero.hero(); _p.CREASE = lambda z: K.creaseF(z); SK = Skin(K.field); wf, wr, R = K.wf, K.wr, K.R + K.arch; HUB = K.R
def S(z, y): return np.array([float(SK.fx(z, y)), y, z])            # a place on the side
def T(x, z): return np.array([x, float(SK.fy(x, z)), z])            # on the top
def E_(x, y, end): return np.array([x, y, float(SK.fz(x, y, end))]) # on the front (1) or back (-1)
def on(pts, n): p = smoothline([SK.onto(np.array(p, float)[None])[0][0] for p in pts], n + 1); return SK.onto(p)[0]
def lay(p, n): return on([q for q in p], n)
def arc(axle, a0, a1, n): a = np.radians(np.linspace(a0, a1, n + 1)); return np.array([S(axle + R * np.cos(t), HUB + R * np.sin(t)) for t in a])
def net(b, t, l, r, U=None, V=None):
    if U is not None: b, t = SK.onto(resample(b, U))[0], SK.onto(resample(t, U))[0]
    if V is not None: l, r = SK.onto(resample(l, V))[0], SK.onto(resample(r, V))[0]
    U = np.linspace(0, 1, len(b)) if U is None else U; V = np.linspace(0, 1, len(l)) if V is None else V; u, v = U[None, :, None], V[:, None, None]
    P = (1 - v) * b[None] + v * t[None] + (1 - u) * l[:, None] + u * r[:, None] - ((1 - u) * (1 - v) * b[0] + u * v * t[-1] + u * (1 - v) * b[-1] + (1 - u) * v * t[0]); return SK.onto(P)[0]
belt = lambda z: float(K.belt(z)); L_ = {}                                                   # shared lines, so neighbours meet exactly
zb = lambda y: -.240 - .035 * max(0, y - .95)                                                # between the doors
zd = lambda y: float(curve((.25, .770), (.55, .788), (.80, .800), (1.0, .800))(y))            # the front door's leading edge
zr = lambda y: float(curve((.25, -.862), (.36, -.880), (.50, -.940), (.70, -1.050), (.90, -1.180), (1.045, -1.292), (1.2, -1.36))(y))  # the back door's trailing edge
SILL = .285
corner = lambda y: float(curve((.98, -1.934), (1.012, -1.895), (1.045, -1.850), (1.12, -1.800), (1.18, -1.750), (1.24, -1.700), (1.30, -1.655), (1.372, -1.594))(y))   # where the tailgate meets the back pillar
# window opening
wtop = lambda z: float(curve((-1.36, 1.300), (-1.20, 1.350), (-.90, 1.392), (-.50, 1.404), (-.15, 1.380), (.10, 1.318), (.35, 1.215), (.60, 1.085), (.80, .968))(z))
WR = [(-1.292, 1.047), (-1.345, 1.115), (-1.335, 1.200), (-1.240, 1.340)]                        # its back edge
def door_rows(zl, zr_, cols, handle, rad=.016, rows=(4, 8, 9)):
    """rows run with the pressings: sill to the lower line, up to the crease, up to the waist"""
    us = np.array(cols); out = []
    hs = []
    for a, b, n in ((0, 1, rows[0]), (1, 2, rows[1]), (2, 3, rows[2])): hs += [a + (b - a) * t for t in np.linspace(0, 1, n, endpoint=False)]
    hs = sorted(hs + [1.955, 2.055] + [3.0])
    for h in hs:
        row = []
        for u in us:
            z = zl(.7) + (zr_(.7) - zl(.7)) * u; d = min(abs(u) , abs(1 - u)) * abs(zr_(.7) - zl(.7)); low = SILL + (rad - np.sqrt(max(rad * rad - max(rad - d, 0) ** 2, 0)) if d < rad else 0); f = [low, float(K.lowF(z)) + .02, float(K.creaseF(z)), belt(z) - .001]; i = min(int(h), 2); y = f[i] + (f[i + 1] - f[i]) * (h - i); z = zl(y) + (zr_(y) - zl(y)) * u; f = [low, float(K.lowF(z)) + .02, float(K.creaseF(z)), belt(z) - .001]; y = f[i] + (f[i + 1] - f[i]) * (h - i); row.append((zl(y) + (zr_(y) - zl(y)) * u, y))
        out.append(row)
    a = np.array(out); x = SK.fx(a[..., 0], a[..., 1]); return np.stack([x, a[..., 1], a[..., 0]], -1)
def rims(nu, nv, l, r, t, b, wide=1.0, tall=.40):
    """places across a window whose first and last steps are the width of its frame"""
    l, r, t, b = l / wide, r / wide, t / tall, b / tall; return np.r_[0, np.linspace(l, 1 - r, nu - 1), 1], np.r_[0, np.linspace(b, 1 - t, nv - 1), 1]
def cols(n, extra, w=.10, m=8): c = np.unique(np.round(np.r_[np.linspace(0, 1, n), np.linspace(extra - w, extra + w, m)], 4)); c = c[(c >= 0) & (c <= 1)]; k = [0]; [k.append(i) for i in range(1, len(c)) if c[i] - c[k[-1]] > .012]; k[-1] = len(c) - 1; return c[k]
def cut(e, n0, n1):
    """an edge running up across the shoulder line, in two: up to it and on from it"""
    d = np.array([p[1] - float(K.creaseF(p[2])) for p in e]); i = int(np.where((d[:-1] < 0) & (d[1:] >= 0))[0][0]); t = d[i] / (d[i] - d[i + 1]); c = SK.onto((e[i] + (e[i + 1] - e[i]) * t)[None])[0][0]; return lay(list(e[:i + 1]) + [c], n0) if i else lay([e[0], c], n0), lay([c] + list(e[i + 1:]), n1), c
def shoulder(arch_, base_, t, door, far, n0, n1):
    """a panel round a wheel, in two nets meeting along the shoulder line: below it the rows spread out from the arch to the door's edge and the line itself"""
    n = len(t) - 1; d0, d1, a = cut(door, n0, n1); f0, f1, c = cut(far, len(base_) - 1, n1); zs = np.linspace(a[2], c[2], 11); m_ = lay([a] + [S(z, float(K.creaseF(z))) for z in zs[1:-1]] + [c], n); assert len(arch_) == n0 + n + 1; return [net(arch_, join(d0, m_), base_, f0), net(m_, t, d1, f1)]
def build():
    P = []; add = P.append
    # ---- doors
    hx = lambda z, a, b: (z - a) / (b - a)
    add(press(SK, [door_rows(zb, zd, cols(24, hx(K.handles[0][0], -.245, .79)), 0)], 'Door front R', pivot=S(.76, .60) - [.02, 0, 0])); add(press(SK, [door_rows(zr, zb, cols(22, hx(K.handles[1][0], -1.05, -.245)), 0)], 'Door rear R', pivot=S(-.265, .60) - [.02, 0, 0]))
    jz = np.linspace(-.02, 1.02, 40); jy = np.linspace(SILL - .012, 1.0, 16); jn = np.array([[(0, min(y, belt(z) + .004), z) for z in (zr(max(y, SILL)) - .012 - .035 * (y > .76) + (zd(min(max(y, SILL), .95)) + .012 - zr(max(y, SILL)) + .012 + .035 * (y > .76)) * u for u in np.linspace(0, 1, 40))] for y in jy]); jx = SK.fx(jn[..., 2], jn[..., 1]); jn[..., 0] = jx; add(press(SK, [jn], 'Door aperture R', lift=-.024, fold=False, sub=1))
    # ---- the side of the body: sill, quarter, back pillar, roof rail, front pillar, all one pressing
    za, zc = wr + np.sqrt(R * R - (SILL - HUB) ** 2), wf - np.sqrt(R * R - (SILL - HUB) ** 2); bot = .208; z0, z1 = wr + np.sqrt(R * R - (bot - HUB) ** 2), wf - np.sqrt(R * R - (bot - HUB) ** 2)
    a_ = lay([S(za, SILL), S(zr(SILL), SILL)], 9); b_ = lay([S(zr(SILL), SILL), S(zd(SILL), SILL)], 34); c_ = lay([S(zd(SILL), SILL), S(zc, SILL)], 9); top = join(a_, b_, c_); base = lay([S(z0, bot), S(0, bot), S(z1, bot)], len(top) - 1); v = 4
    sill = net(base, top, arc(wr, np.degrees(np.arcsin((bot - HUB) / R)), np.degrees(np.arcsin((SILL - HUB) / R)), v), arc(wf, 180 - np.degrees(np.arcsin((bot - HUB) / R)), 180 - np.degrees(np.arcsin((SILL - HUB) / R)), v))
    J = (wr - np.sqrt(R * R - (.600 - HUB) ** 2), .600); LT = (-1.705, .828); LU = (-1.932, .985)                             # where bumper, arch and lamp meet; the lamp's tip and its top
    aj = np.degrees(np.arctan2(J[1] - HUB, J[0] - wr)); nq = 30; arch = arc(wr, np.degrees(np.arcsin((SILL - HUB) / R)), aj, nq + 16); hq = 20
    ql = lay([S(zr(y), y) for y in np.linspace(SILL, 1.047, 9)], hq); qr = join(lay([S(*J), S(-1.622, .705), S(*LT)], 10), lay([S(*LT), S(-1.800, .908), S(*LU)], hq - 10)); qt = lay([S(-1.292, 1.047), S(-1.46, 1.046), S(-1.68, 1.028), S(*LU)], nq); quarter = shoulder(arch, a_, qt, ql, qr, 16, 7)
    CT = (-1.590, 1.372); cl = lay([S(*q) for q in WR], 14); cr = lay([S(*LU)] + [S(corner(y), y) for y in (1.012, 1.045, 1.12, 1.18, 1.24, 1.30)] + [S(*CT)], 14); ct = lay([S(-1.240, 1.340), S(-1.42, 1.362), S(*CT)], nq); pillar = net(qt, ct, cl, cr)
    ditch = lambda z: float(curve((-1.62, .512), (-1.0, .552), (-.4, .562), (.0, .548), (.14, .535))(z)); RF = .135
    d1 = lay([T(ditch(z), z) for z in np.linspace(-1.578, -1.235, 5)], nq); d2 = lay([T(ditch(z), z) for z in np.linspace(-1.235, RF, 9)], 22); a0 = T(ditch(RF), RF); scr = [a0, (.600, 1.290, .345), (.665, 1.160, .610), (.735, 1.020, .880), (.752, .985, .945)]; d3 = lay(scr, 20)
    e4 = 4; ra = net(ct, d1[::-1] , lay([S(-1.240, 1.340), T(ditch(-1.235), -1.235)], e4), lay([S(*CT), T(ditch(-1.578), -1.578)], e4))
    w1 = lay([S(-1.240, 1.340)] + [S(z, wtop(z)) for z in (-1.0, -.7, -.4, -.15, .05, .135)], 22); w2 = lay([S(.135, wtop(.135))] + [S(z, wtop(z)) for z in (.30, .45, .60, .72)] + [S(.800, .955)], 20)
    m = lay([S(.135, wtop(.135)), a0], e4); rb = net(w1, d2, lay([S(-1.240, 1.340), T(ditch(-1.235), -1.235)], e4), m); rc = net(w2, d3, m, lay([S(.800, .955), (.800, .972, .885), (.752, .985, .945)], e4))
    add(press(SK, [sill] + quarter + [pillar, ra, rb, rc], 'Body side R', pivot=(0, 0, 0))); L_['trims'] = [pillar, ra, rb, rc]; L_['scr'] = scr
    # ---- wing
    TIP = np.array([.800, .770, 1.565]); fj = (wf + np.sqrt(R * R - (.555 - HUB) ** 2), .555); af = np.degrees(np.arctan2(fj[1] - HUB, fj[0] - wf)); nw = 30; wb = arc(wf, 180 - np.degrees(np.arcsin((SILL - HUB) / R)), af, nw + 16)
    shut = [S(.800, .905), T(.792, .885), T(.778, .985), T(.772, 1.15), T(.776, 1.33), SK.onto(TIP[None])[0][0]]; wt = lay(shut, nw); L_['shut'] = lay(shut[2:], 24); wl = lay([S(zd(y), y) for y in np.linspace(SILL, .905, 8)], 16); wrr = lay([S(*fj), S(1.570, .66), SK.onto(TIP[None])[0][0]], 16); add(press(SK, shoulder(wb, c_[::-1], wt, wl, wrr, 16, 6), 'Wing R'))
    # the corner at the foot of the front pillar, under the edges of the wing, the door and the pillar
    add(press(SK, [net(lay([S(.768, .885), S(.800, .890), T(.784, .905), T(.768, 1.000)], 14), lay([S(.752, 1.000), S(.795, .968), (.795, .980, .885), (.742, .995, .955)], 14), lay([S(.768, .885), S(.752, 1.000)], 6), lay([T(.768, 1.000), (.742, .995, .955)], 6))], 'Pillar foot R', 'GLOSS', gap=0, deep=.006, lift=-.0075))
    # ---- bonnet
    lt = [SK.onto(TIP[None])[0][0], E_(.715, .752, 1), E_(.60, .735, 1), E_(.44, .712, 1), E_(.22, .716, 1), E_(0, .720, 1)]; bf = lay(lt, 26)[::-1]; bc = lay([T(0, z) for z in (2.02, 1.8, 1.5, 1.25, 1.03)], 24); bc[0] = bf[0]; cw = lay([T(0, 1.03), T(.3, 1.022), T(.6, 1.004), T(.778, .985)], 26); bc[-1] = cw[0]; add(press(SK, [net(bf, cw, bc, L_['shut'][::-1])], 'Bonnet', mirror=True, pivot=(0, .95, 1.0), deep=.022)); L_['bonnet front'] = bf
    # ---- front bumper: round the intake
    und = [E_(0, .640, 1), E_(.22, .640, 1), E_(.425, .632, 1), E_(.52, .612, 1), E_(.62, .600, 1), E_(.72, .612, 1), S(1.72, .655), SK.onto(TIP[None] - [0, .010, .004])[0][0]]; ia, ib, ix = .262, .448, .555
    n1, n2 = 14, 18; ut = lay(und[:4], n1); ut2 = lay(und[3:], n2); i1 = lay([E_(x, ib + .006 * np.cos(x * 2.8), 1) for x in (0, .2, .4, ix)], n1); i0 = lay([E_(x, ia, 1) for x in (0, .2, .4, ix - .02)], n1); lp = lay([E_(x, .192 + .02 * x * x, 1) for x in (0, .2, .4, .54)], n1)
    side3 = lay([i1[-1], ut[-1]], 7); side2 = lay([i0[-1], E_(ix + .035, .39, 1), i1[-1]], 7); side1 = lay([lp[-1], i0[-1]], 4); yb = .200; ze = wf + np.sqrt(R * R - (yb - HUB) ** 2); be = lay([lp[-1], E_(.68, .200, 1), S(1.80, .198), S(ze, yb)], n2)
    arcf = arc(wf, np.degrees(np.arctan2(yb - HUB, ze - wf)), af, 11); rj = lay([S(*fj), S(1.570, .66), SK.onto(TIP[None] - [0, .010, .004])[0][0]], 7); mid = lambda a, b, n: lay([a, b], n)
    add(press(SK, [net(i1, ut, mid(i1[0], ut[0], 7), side3), net(lp, i0, mid(lp[0], i0[0], 4), side1), net(be, ut2, join(side1, side2, side3), join(arcf, rj))], 'Bumper front', mirror=True, deep=.03)); L_.update(iu=i1, il=i0, iside=side2, under=lay(und, 30), tip=SK.onto(TIP[None])[0][0])
    # ---- roof
    rf = lay([T(0, .17), T(.25, .165), T(ditch(RF), RF)], 14); rk = lay([T(0, -1.60), T(.25, -1.597), T(ditch(-1.578), -1.578)], 14); add(press(SK, [net(rk, rf, lay([T(0, z) for z in (-1.60, -1.0, -.4, .17)], 26), lay([T(ditch(z), z) for z in np.linspace(-1.578, RF, 9)], 26))], 'Roof', mirror=True))
    # ---- tailgate: spoiler, frame round the glass, lower skin round the lamps
    gx = [(1.050, .585), (1.12, .578), (1.22, .550), (1.300, .515)]; n = 14; side = lambda y: S(corner(y), y); rr = lay([(0, 1.392, -1.612), (.25, 1.389, -1.609), (.44, 1.379, -1.598), S(*CT)], n); tip = lay([(0, 1.366, -1.765), (.25, 1.362, -1.760), (.44, 1.352, -1.742), (.545, 1.336, -1.700), side(1.318)], n); L_['spoiler'] = tip
    sp = net(tip, rr, mid(tip[0], rr[0], 5), mid(tip[-1], rr[-1], 5)); g1 = lay([E_(0, 1.318, -1), E_(.25, 1.316, -1), E_(gx[3][1], gx[3][0], -1)], n); g0 = lay([E_(0, 1.070, -1), E_(.3, 1.066, -1), E_(gx[0][1], gx[0][0], -1)], n)
    side = lambda y: S(corner(y), y); hs = lay([side(1.045), side(1.12), side(1.18), side(1.24), side(1.285), tip[-1]], 12); gs = lay([g0[-1], E_(.576, 1.13, -1), E_(.550, 1.22, -1), g1[-1]], 12)
    top_ = net(g1, tip, mid(g1[0], tip[0], 2), mid(g1[-1], tip[-1], 2)); up = lay([g0[-1], side(1.045)], 4); fr = net(gs, hs, up, lay([g1[-1], tip[-1]], 4))
    lx = .345; lo, l0, l1 = .6565, .842, .972; c1 = 8; c2 = 14; r1 = lay([E_(0, lo, -1), E_(lx, lo, -1)], c1); r2 = lay([E_(lx, lo, -1), E_(.50, lo + .002, -1), E_(.592, lo + .016, -1)], c2); k1 = lay([E_(0, l0 - .004, -1), E_(lx, l0, -1)], c1); k2 = lay([E_(0, l1, -1), E_(lx, l1 - .004, -1)], c1); m1 = lay([E_(lx, l0, -1), E_(.5, .836, -1), E_(.640, .832, -1)], c2); m2 = lay([E_(lx, l1 - .004, -1), E_(.48, l1 + .003, -1), E_(.60, l1 + .009, -1), side(.984)], c2); q1 = lay([E_(0, 1.070, -1), E_(.2, 1.068, -1), E_(lx * .95, 1.064, -1)], c1); q2 = lay([E_(lx * .95, 1.064, -1), E_(.5, 1.054, -1), g0[-1], side(1.045)], c2)
    low = [net(r1, k1, mid(r1[0], k1[0], 9), mid(r1[-1], k1[-1], 9)), net(r2, m1, mid(r2[0], m1[0], 9), lay([r2[-1], E_(.628, .76, -1), m1[-1]], 9)), net(k1, k2, mid(k1[0], k2[0], 6), mid(k1[-1], k2[-1], 6)), net(k2, q1, mid(k2[0], q1[0], 5), mid(k2[-1], q1[-1], 5)), net(m2, q2, mid(m2[0], q2[0], 5), lay([m2[-1], side(1.02), q2[-1]], 5))]
    add(press(SK, low, 'Tailgate', mirror=True, pivot=(0, 1.36, -1.60))); add(press(SK, [sp], 'Tailgate spoiler', mirror=True, pivot=(0, 1.36, -1.60), parent='Tailgate', deep=.012)); add(press(SK, [fr], 'Tailgate glass surround R', 'GLOSS', pivot=(0, 1.36, -1.60), parent='Tailgate', gap=.0005, deep=.008)); add(press(SK, [top_], 'Tailgate glass top', 'GLOSS', mirror=True, pivot=(0, 1.36, -1.60), parent='Tailgate', gap=.0005, deep=.008)); L_['sidept'] = side; L_['topline'] = q2; L_.update(g0=g0, g1=g1, gs=gs, m1=m1, m2=m2, lampin=mid(m1[0], m2[0], 6))
    # ---- back bumper
    n = 14; nb = 20; hh = 12; yb = .262; zz = wr - np.sqrt(R * R - (yb - HUB) ** 2); b1 = lay([E_(0, .398, -1), E_(.3, .396, -1), E_(.50, .384, -1), E_(.575, .352, -1)], n); t1 = lay([E_(0, .655, -1), E_(.3, .655, -1), E_(.594, .672, -1)], n); b2 = lay([E_(.575, .352, -1), E_(.645, .300, -1), E_(.72, .283, -1), S(-1.90, .272), S(zz, yb)], nb); t2 = lay([E_(.646, .826, -1), S(-1.955, .824), S(-1.84, .820), S(-1.703, .816)], nb); up2 = lay([t1[-1], E_(.634, .755, -1), t2[0]], 8); jo = join(arc(wr, np.degrees(np.arctan2(yb - HUB, zz - wr)) + 360 if False else np.degrees(np.arctan2(yb - HUB, zz - wr)), aj, 2) if False else np.array([S(wr + R * np.cos(a), HUB + R * np.sin(a)) for a in np.radians(np.linspace(360 + np.degrees(np.arctan2(yb - HUB, zz - wr)), aj, 11))]), lay([S(*J), S(-1.624, .700), S(-1.703, .816)], 10))
    ml = mid(b1[0], t1[0], hh); mr = lay([b1[-1], E_(.592, .48, -1), t1[-1]], hh); add(press(SK, [net(b1, t1, ml, mr), net(b2, t2, join(mr, up2), jo)], 'Bumper rear', mirror=True, deep=.03)); L_.update(t2=t2, lampq=qr[10:], LU=S(*LU))
    v1 = lay([E_(0, .286, -1), E_(.3, .286, -1), E_(.52, .284, -1), E_(.648, .290, -1)], n); add(press(SK, [net(v1, b1, mid(v1[0], b1[0], 5), mid(v1[-1], b1[-1], 5))], 'Rear valance', 'PLASTIC', mirror=True, gap=.0012, deep=.02, lift=-.0045))
    # front: air curtains at the corners, dark lower lip
    q0 = lay([E_(.640, .300, 1), E_(.690, .305, 1)], 5); q1 = lay([E_(.632, .478, 1), E_(.700, .500, 1)], 5); add(press(SK, [net(q0, q1, lay([q0[0], E_(.622, .39, 1), q1[0]], 12), lay([q0[-1], E_(.700, .40, 1), q1[-1]], 12))], 'Air curtain R', 'GAP', gap=0, deep=.004, lift=.0010)); L_['curtain'] = (q0, q1, lay([q0[0], E_(.622, .39, 1), q1[0]], 12), lay([q0[-1], E_(.700, .40, 1), q1[-1]], 12))
    e0 = lay([E_(0, .197, 1), E_(.3, .199, 1), E_(.54, .203, 1), E_(.70, .210, 1), S(1.80, .214)], 30); e1 = lay([E_(0, .232, 1), E_(.3, .234, 1), E_(.54, .238, 1), E_(.70, .240, 1), S(1.80, .226)], 30); add(press(SK, [net(e0, e1, mid(e0[0], e1[0], 3), mid(e0[-1], e1[-1], 3))], 'Bumper front lip', 'PLASTIC', mirror=True, gap=0, deep=.004, lift=.0020))
    # ---- glass and window frames
    fl = lay([S(zb(y), y) for y in np.linspace(belt(-.24) + .002, wtop(-.25), 5)], 12); fb = lay([S(z, belt(z) + .002) for z in np.linspace(-.24, .775, 6)], 26); ft = lay([S(z, wtop(z)) for z in np.linspace(-.25, .745, 10)], 26); ff = lay([S(.775, belt(.775) + .002), S(.745, wtop(.745))], 12); L_['front window'] = net(fb, ft, fl, ff, *rims(26, 12, .020, .024, .030, .016))
    rb_ = lay([S(z, belt(z) + .002) for z in np.linspace(-1.292, -.245, 6)], 26); rt = lay([S(-1.240, 1.340)] + [S(z, wtop(z)) for z in np.linspace(-1.1, -.26, 7)], 26); L_['rear window'] = net(rb_, rt, lay([S(*q) for q in WR], 12), lay([S(zb(y) - .004, y) for y in np.linspace(belt(-.25) + .002, wtop(-.26), 5)], 12), *rims(26, 12, .030, .020, .020, .016))
    for a, b, bars in (('front', 'Door front R', []), ('rear', 'Door rear R', [])):
        W = L_[a + ' window']; h, w = W.shape[:2]; g = 1; rim = [W[:g + 1], W[-g - 1:], W[g:h - g, :g + 1], W[g:h - g, -g - 1:]]; piv = [q for q in P if q.name == b][0].pivot
        add(press(SK, rim, b.replace(' R', '') + ' frame R', 'GLOSS', pivot=piv, parent=b, gap=.001, deep=.010, lift=-.001)); gl = W[g:h - g, g:w - g]; add(press(SK, [gl], b.replace(' R', '') + ' glass R', 'GLASS', pivot=piv, parent=b, gap=0, deep=.004, lift=-.0045))
    sc = lay(scr, 20); wsb = lay([T(0, 1.035), T(.3, 1.028), T(.6, 1.005), sc[-1]], 24); wst = lay([T(0, .175), T(.25, .17), sc[0]], 24); wsm = lay([T(0, z) for z in (1.035, .8, .5, .175)], 20); W = net(wsb, wst, wsm, sc[::-1]); add(press(SK, [W], 'Windscreen', 'GLASS', mirror=True, gap=.003, deep=.005, lift=-.002)); L_['screen'] = W
    add(press(SK, [net(g0, g1, mid(g0[0], g1[0], 12), gs)], 'Rear glass', 'GLASS', mirror=True, gap=.001, deep=.004, lift=-.003, pivot=(0, 1.36, -1.60), parent='Tailgate')); return P
if __name__ == '__main__':
    P = build(); print(len(P), sum(len(p.f) for p in P)); [print(p.name, len(p.v), len(p.f), np.isnan(p.v).sum(), p.v.min(0).round(2), p.v.max(0).round(2)) for p in P]
