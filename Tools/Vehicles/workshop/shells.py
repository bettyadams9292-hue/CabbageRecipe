"""The builder's houses stopped part way, in the order a real one goes up (NHBC's stages): dig = footings and floor; lift = the first lift of brick and block; plate = to the wall plate, joists in, trusses going up;
felt = felted, battened and half tiled, windows in; and the scaffold round them, tube by tube. Walls come from Tools/Buildings/site_.py and newhomes.py, so a shell is exactly the house it will be."""
import sys, os; H = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [H, os.path.join(H, '../../Buildings')]
from yard import *
from plant_decals import uv
import site_ as S, sitekit as K
from kit import Kit, RED, BUFF, RENDER, PAINT, WOOD, METAL, CONC, SLATE, CLAY, STONE, DARK as DARKB
rg = np.random.default_rng(23)
AS = {RED: 'BRICKA', DARKB: 'BRICKA', BUFF: 'BRICKB', CONC: 'TILEC', SLATE: 'SLATE', CLAY: 'CLAYT', STONE: 'CONCRETE', METAL: 'GALV'}
def take(Y, k, name='shell'):
    """a Kit's pieces as one part, each in this workshop's own stuff"""
    P, C, Z = np.array(k.P), np.array(k.C), np.array(k.S); m = M(); by = {}
    for t in k.tri[0] + k.tri[1] + k.tri[2]:
        z, c = Z[t[0]], tuple(round(float(q), 3) for q in C[t[0]]); e = np.ptp(P[list(t)], axis=0)
        if z == WOOD: q = 'XYZ'[int(np.argmax(e))]; n = f'WOOD{q}:{c[0] * .58:.3f},{c[1] * .50:.3f},{c[2] * .36:.3f}' if max(e) < 99 else ''
        elif z == RENDER: n = 'BLOCK:.40,.405,.40' if abs(c[0] - .60) < .005 else 'CONCRETE:' + ','.join(f'{q ** 2.2:.3f}' for q in c)
        elif z == PAINT: n = 'WRAP:' + ','.join(f'{q ** 2.2:.3f}' for q in c)
        else: n = AS.get(int(z), 'CONCRETE') + ':' + ','.join(f'{q:.3f}' for q in c)
        by.setdefault(n, []).append(t)
    for n, T in by.items(): T = np.array(T); u, inv = np.unique(T, return_inverse=True); m = m + M(P[u], [tuple(q) for q in inv.reshape(-1, 3)], n)
    Y.mesh(m, name, fix=False, sharp=20)
def scaffold(Y, X, F, B, lifts, netting=(), bay=True):
    """tube and fitting: standards on plates and sole boards, ledgers, transoms at every board end, five boards, toe boards, two rails, a brace to each face; ladders tied at the top, a tag by the way up"""
    a, b = .30, 1.48; r = .0242; Hh = lifts[-1] + 1.10; T, CP, LG = M(), M(), M(); tb = lambda p, q: lathe([(0, r - .003), (0, r), (np.linalg.norm(V(*q) - V(*p)), r), (np.linalg.norm(V(*q) - V(*p)), r - .003)], 11, 0, 'GALV')
    def tube(p, q):
        nonlocal T; p, q = V(*p), V(*q); w = (q - p) / np.linalg.norm(q - p); u = np.cross(w, V(0, 1, 0) if abs(w[1]) < .9 else V(1, 0, 0)); u /= np.linalg.norm(u); R = np.array([w, u, np.cross(w, u)]).T; T = T + tb(p, q).at(p, R)
    def fit(p, ax=0):   # a right-angle coupler: two saddles, their flaps and nuts
        nonlocal CP; R = rot(1, ax); p = V(*p); CP = CP + K.chip(.030, .033, .036, .010, 'CAST:.16,.15,.14').at(p, R) + K.chip(.012, .014, .030, .003, 'GALV').at(p + R @ V(.036, .012, .006), R) + K.chip(.030, .012, .012, .003, 'GALV').at(p + R @ V(.006, -.012, .044), R)
    faces = (('f', V(-X, 0, F), V(X, 0, F), V(0, 0, 1), 0), ('b', V(X, 0, B), V(-X, 0, B), V(0, 0, -1), 180), ('r', V(X, 0, F), V(X, 0, B), V(1, 0, 0), 90), ('l', V(-X, 0, B), V(-X, 0, F), V(-1, 0, 0), 270))
    for nm, p0, p1, n, ax in faces:
        L = np.linalg.norm(p1 - p0); u = (p1 - p0) / L; m = max(2, round(L / 1.95)); q = lambda s, o, y: p0 + u * s + n * o + V(0, y, 0); R = np.array([u, V(0, 1, 0), n]).T
        for i in range(m + 1):
            s = L * i / m + .05 * math.sin(i * 7 + L); e = .18 * rg.random(); tube(q(s, b, .02), q(s, b, Hh + e)); tube(q(s, a, .02), q(s, a, lifts[-1] + .12 + .25 * rg.random()))
            for o in (a, b): c = q(s, o, 0); Y.mesh(lathe([(.030, 0), (.030, .062), (.036, .075), (.040, .072), (.040, .026), (.11, .025), (.11, 0)], 16, 1, 'GALV').at(c), 'base plate', sharp=40); CP = CP + K.chip(.16, .019, .11, .004, K.W('X', K.OLDPINE)).at(c + V(0, .012, 0), R)
            for y in lifts: tube(q(s + .055, a - .16, y - .055), q(s + .055, b + .12 + .08 * rg.random(), y - .055)); [(fit(q(s, o, y - .10), ax), fit(q(s + .03, o, y - .055), ax)) for o in (a, b)]; [fit(q(s, b, y + g), ax) for g in (.50, 1.0)]
            if i < m:
                for y in lifts: s2 = s + L / m / 2; tube(q(s2, a - .16, y - .055), q(s2, b + .10, y - .055))
        for y in lifts:
            for o in (a, b): tube(q(-.30 - .2 * rg.random(), o + .048, y - .105), q(L + .30 + .2 * rg.random(), o + .048, y - .105))
            for g in (.50, 1.0): tube(q(-.25, b - .048, y + g), q(L + .30, b - .048, y + g))
            for i in range(5):   # boards: 225 wide, 38 thick, irons on the ends, lapped where they meet
                s = -.32 - .1 * rg.random()
                while s < L + .25:
                    e = min(L + .42, s + 3.9); k = rg.uniform(.72, 1.15); o = a + .055 + i * .231 + .112; c = tuple(float(v) * k for v in '.36,.27,.17'.split(',')); cc = ','.join(f'{v:.3f}' for v in c); LG = LG + K.chip((e - s) / 2, .019, .111, .004, f"WOOD{'X' if abs(u[0]) > .5 else 'Z'}:{cc}").at(q((s + e) / 2, o, y + .019 + .002 * rg.random()), R @ rot(1, rg.normal() * .15)); CP = CP + sum((K.chip(.014, .0202, .112, .001, 'GALV').at(q(t, o, y + .0195), R) for t in (s + .016, e - .016)), M()); s = e + .01
            LG = LG + K.chip(L / 2 + .25, .11, .019, .004, f"WOOD{'X' if abs(u[0]) > .5 else 'Z'}:.33,.25,.16").at(q(L / 2, b - .045, y + .15), R)
        tube(q(L * .10, b + .05, .15), q(L * .10 + min(L * .8, Hh * .62), b + .05, Hh - .35))
        if nm in netting: P = np.array([[q(s, b + .03 + .03 * math.sin(s * 3 + y * 2) + .012 * math.sin(s * 11), y) for s in np.linspace(-.1, L + .1, 40)] for y in np.linspace(1.2, Hh, 20)]); Y.mesh(sheet(P, 'NET:.016,.070,.036') + sheet(P - n * .004, 'NET:.016,.070,.036').flip(), 'netting', fix=False, sharp=180)
    Y.mesh(T, 'scaffold tube', fix=False, sharp=40); Y.mesh(CP, 'couplers', fix=False, sharp=50); Y.mesh(LG, 'boards', fix=False, sharp=50)
    for t, y in enumerate(lifts):   # ladders, one lift at a time
        y0 = lifts[t - 1] + .04 if t else .02; x = X - 1.0 - t * 1.5; z1 = F + b - .10 if t == 0 else F + .95; z0 = z1 + (.55 if t == 0 else .0) + .0; z0 = F + b + .55 if t == 0 else F + b - .22; z1 = F + b - .04 if t == 0 else F + .62; top = y + 1.05; [Y.tube([(x + s * .20, y0, z0), (x + s * .17, top, z1)], .024, 'GALV', 12) for s in (1, -1)]; n = int((top - y0) / .255); Y.mesh(sum((tubeq([(x - .19, y0 + (top - y0) * i / n, z0 + (z1 - z0) * i / n), (x + .19, y0 + (top - y0) * i / n, z0 + (z1 - z0) * i / n)], .0145, 8, 'GALV') for i in range(1, n)), M()), 'rungs', sharp=60)
    Y.plate(box2(X - 1.72, 1.35, X - 1.46, 1.61, .01), F + b + .028, F + b + .032, 'PAINT:.6,.6,.58', .001, 'xy'); Y.decal((X - 1.59, 1.48, F + b + .0330), (1, 0, 0), (0, 1, 0), .25, .25, uv('scaff'))
    if bay: y = lifts[-1] + .042; [K.brickpack(Y, (x, y, F + .92), kind, gone=g, seed=int(g + 3), turn_=t) for x, g, kind, t in ((-X * .45, 210, 'BRICKA:1,1,1' if Y.brick == RED else 'BRICKB:.95,.92,.88', 1),)]; Y.turn([(0, 0), (0, .29), (.34, .355), (.35, .365), (.36, .355), (.355, .345), (.25, .33), (.25, 0)], (X * .05, y, F + .9), (0, 1, 0), 'PLASTIC:.03,.03,.032', 28); Y.turn([(.25, 0), (.25, .33), (.29, .28), (.33, .10), (.34, 0)], (X * .05, y, F + .9), (0, 1, 0), 'CONCRETE:.33,.315,.285', 28)
def stage(s, t):
    def go(Y):
        P = S.whole(t); X, F, B, E, YR = P['X'], P['F'], P['B'], P['E'], P['YR']; k = Kit(); Y.brick = P['brick']
        if s == 'dig': S.skins(k, P, .12, rag=False, inner=.12); S.slab(k, P, .10); take(Y, k); [K.timber(Y, *q) for x, z in ((X + 1.3, F + .4), (X + 1.3, B - .4), (-X - 1.3, F + .4), (-X - 1.3, B - .4)) for q in (((x - .025, 0, z - .025), (x + .025, .72, z + .025)), ((x - .025, 0, z - .6 - .025), (x + .025, .72, z - .6 + .025)), ((x - .012, .56, z - .72), (x + .012, .68, z + .12)))]; rowlock(Y, X, F, B); return
        if s == 'lift': S.skins(k, P, 1.62, inner=1.35); S.slab(k, P); take(Y, k); scaffold(Y, X, F, B, [1.45]); return
        if s == 'plate':
            S.skins(k, P, E, rag=False, inner=E); S.slab(k, P); S.joists(k, P, 2.48); take(Y, k); n = int((2 * X - .5) / .6); sp = F - B
            for i in range(int(n * .72)): K.truss(Y, -X + .3 + .6 * i, sp, YR - E - .08, y=E + .03, c=K.PINE if i % 4 else '.50,.34,.18')
            c_ = (F + B) / 2
            for o in Y.col.objects:
                if 'truss' in o.name: o.location.y += c_
            scaffold(Y, X, F, B, [1.9, 3.75], netting=('b',)); return
        W0, S0 = S.window, S.scaffold; S.window = lambda k, x0, y0, x1, y1, z, g, n: upvc(Y, x0, y0, x1, y1, z, g, n); S.scaffold = lambda *a, **q: None; k, _, _ = S.site_felt(t)(None); S.window, S.scaffold = W0, S0; take(Y, k); scaffold(Y, X, F, B, [1.9, 4.05], bay=False)
    return go
def rowlock(Y, X, F, B):
    for z, s in ((F, 1), (B, -1)):   # spoil off the footings, still lying along the trench
        n = 30; P = np.array([[(x, (.30 + .10 * math.sin(x * 2.1 + s) + .05 * rg.random()) * max(0, 1 - abs(v) ** 1.8) * min(1, (1.0 + X + .5 - abs(x)) / .8) - .02 * (abs(v) > .95), z + s * (1.35 + v * .75 + .08 * math.sin(x * 3))) for x in np.linspace(-X - 1.4, X + 1.4, n)] for v in np.linspace(-1, 1, 11)]); m = sheet(P, 'SOIL:.115,.074,.045'); Y.mesh(m.flip() if s < 0 or True else m, 'spoil', fix=False, sharp=180)
def upvc(Y, x0, y0, x1, y1, z, g, n):
    """a window in its opening: frame, mullions, a top light, glass, the blue tape still on it"""
    w = 'PAINT:.72,.73,.72'; z0, z1 = sorted((z - g * .03, z + g * .035)); t = y0 + (y1 - y0) * .70; hl = []; W_ = (x1 - x0)
    for i in range(n): a, b = x0 + W_ * i / n + (.055 if i == 0 else .028), x0 + W_ * (i + 1) / n - (.055 if i == n - 1 else .028); hl += [box2(a, y0 + .06, b, t - .028, .003), box2(a, t + .028, b, y1 - .055, .003)]
    Y.plate(box2(x0 + .004, y0 + .004, x1 - .004, y1 - .004, .002), z0, z1, w, .004, 'xy', holes=hl, seg=1, name='upvc'); [Y.plate(inset(h, -.005), z - .008, z + .008, 'GLASS', .001, 'xy', seg=1) for h in hl]; Y.box((x0 - .02, y0 - .03, min(z, z + g * .13)), (x1 + .02, y0 + .004, max(z, z + g * .13)), w, .004, seg=1); [Y.plate([(h[0][0], h[0][1] + .10), (h[1][0], h[1][1] + .10), (h[1][0], h[1][1] + .145), (h[0][0], h[0][1] + .145)], z + g * .0084, z + g * .0092, 'POLY:.02,.12,.42', .0001, 'xy') for h in hl[:2]]
MAKES = {f'shell_{s}_{t[-1]}': stage(s, t) for s in ('dig', 'lift', 'plate', 'felt') for t in ('new.a', 'new.c')}
