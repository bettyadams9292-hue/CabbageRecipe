"""The same house down the street, done up differently since: rendered, reroofed, a rooflight let in, solar panels on. <model>~1, ~2, ~3 keep every opening where it was, so the
windows, the door, its number and the garden all still fit; the game deals them out (TownBuildings.Build). Also the prefab, which is a house of its own."""
import math
from kit import *
import houses
def slope(P, front):
    F, B, E, YR = P['F'], P['B'], P['E'], P['YR']; RG = P.get('RG', (F + B) / 2); z = F if front else B; s = 1 if front else -1; t = (YR - E) / abs(z - RG); n = V(0, 1, s * t); n /= np.linalg.norm(n)
    return lambda x, u, o: V(x, YR - u * t + .06, RG + s * u) + n * o, abs(z - RG), n
def panel(k, at, n, x0, x1, u0, u1, o, frame, glass, edge=.05):
    """A flat thing lying on a roof slope: its frame, its sides and its glass."""
    c = [at(x0, u0, o), at(x1, u0, o), at(x1, u1, o), at(x0, u1, o)]; b = [at(x0, u0, 0), at(x1, u0, 0), at(x1, u1, 0), at(x0, u1, 0)]; k.ink(PAINT, frame, 1); k.poly(c, n)
    m = sum(c) / 4
    for i in range(4): j = (i + 1) % 4; k.poly([b[i], b[j], c[j], c[i]], (c[i] + c[j]) / 2 - m)
    k.ink(METAL if glass is None else PAINT, glass or (.1, .1, .1), 1); k.poly([at(x0 + edge, u0 + edge, o + .012), at(x1 - edge, u0 + edge, o + .012), at(x1 - edge, u1 - edge, o + .012), at(x0 + edge, u1 - edge, o + .012)], n)
def extras(lights=(), solar=None, front=True):
    def go(k, P, E, was):
        if was: was(k, P, E)
        X = P['X'] if 'X' in P else P['size'][0] / 2
        for f, x, u in lights: at, L, n = slope(P, f); panel(k, at, n, x * X - .39, x * X + .39, L * u, L * u + 1.15, .09, (.16, .17, .18), (.045, .055, .065))
        if solar:
            at, L, n = slope(P, front); rows = max(1, min(2, int((L - .5) / 1.2))); cols = min(solar, int((2 * X - 1.3) / 1.02))
            for r in range(rows):
                for c in range(cols): x = -X + .45 + c * 1.02; panel(k, at, n, x, x + 1.0, .38 + r * 1.14, .38 + r * 1.14 + 1.12, .13, (.10, .10, .11), (.018, .022, .040), .025)
    return go
def whole(id):
    P = dict(houses.PLANS[id]); like = P.pop('like', None)
    if like: q = dict(houses.PLANS[like]); q.update(P); P = q
    return P
def make(id, n, over, ex):
    P = whole(id)
    was = P.get('more'); P.update(over); P['more'] = lambda k, p, e: ex(k, p, e, was); houses.PLANS[f'{id}~{n}'] = P
CREAM, GREY_, SAGE, WARM, PALE = (.80, .76, .66), (.62, .64, .66), (.62, .67, .60), (.74, .66, .56), (.80, .80, .77)
OLD = ['ns063', 'ns048', 'ns246', 'tyeutkk8', 'o7qvar85', 'ns004', 'qfn6cfjv', 'ns062', 'ns042', 'ns043', 'ns045']
NEW = ['ns008', 'ns038', 'ns039', 'ns007', 'ns003', 'ns068', 'wp616slp', 'ji1y3hr1', 'ns001', 'ns002']
def build():
    for i, id in enumerate(OLD):
        P = whole(id); back = bool(P.get('dormers')); br = P.get('brick', LOCAL); skin = dict(brick=RENDER, rear=P.get('rear', br), stackbrick=br, masonry=None)
        make(id, 1, dict(skin, btint=(CREAM, PALE, SAGE)[i % 3]), extras([(False, -.6, .3)]))
        make(id, 2, dict(tile=CONC, ttint=((.86, .82, .80), (.95, .78, .70))[i % 2]), extras([(not back, -.35, .28), (False, .4, .3)]))
        make(id, 3, dict(skin, btint=(GREY_, WARM, CREAM)[i % 3]), extras(solar=6, front=not back))
    for i, id in enumerate(NEW):
        P = whole(id); hip = bool(P.get('hip')); br = P.get('brick', DARK); other = {RED: BUFF, DARK: BUFF, BUFF: RED, LOCAL: DARK, RENDER: RENDER}.get(br, RED)
        make(id, 1, dict(brick=other, rear=other, urear=other, stackbrick=other, **({'btint': (.86, .84, .82)} if br != RENDER else {'btint': WARM})), extras())
        make(id, 2, dict(brick=RENDER, rear=RENDER, upper=RENDER, urear=RENDER, btint=(PALE, CREAM)[i % 2], utint=(PALE, CREAM)[i % 2], stackbrick=br if br != RENDER else DARK, tile=(CONC, CLAY)[i % 2] if P['tile'] != CLAY else CONC), extras(solar=None if hip else 5))
        make(id, 3, dict(tile=SLATE if P['tile'] != SLATE else CONC), extras([] if hip else [(False, 0, .3)], solar=None))
    # The estates of the eighties and nineties: the same plots and plans, one builder's bricks after another's.
    for id in ('ns009', 'ns010'):
        make(id, 1, dict(brick=DARK, rear=DARK, upper=CONC, urear=DARK, split=2.72, utint=(.95, .80, .72), tile=CONC, ttint=(.90, .80, .74), btint=(.86, .82, .80), ptint=(.20, .13, .09)), extras())                                       # brown brick, tiles hung upstairs: 1983
        make(id, 2, dict(brick=RED, rear=RED, upper=RED, split=2.72, band=True, dress=STONE, dtint=(.86, .84, .78), tile=SLATE, ttint=(.8, .8, .82)), extras([(False, .4, .3)]))                                                    # red with buff bands: 1996
        make(id, 3, dict(brick=BUFF, rear=BUFF, upper=RENDER, urear=BUFF, split=2.72, utint=CREAM, btint=(.80, .79, .78), tile=CLAY, ttint=(.86, .74, .68)), extras(solar=4, front=False))                                            # buff below, render above: 1988
def prefab(k, P, E):
    """The panels a prefab bolts together from, their cover strips, and the stove pipe."""
    X, F, B, EV = P['X'], P['F'], P['B'], P['E']; k.ink(PAINT, (.56, .57, .52), 1)
    for z, s, w in ((F, 1, [q for q in P['front']]), (B, -1, [q for q in P['back']])):
        for x in np.linspace(-X, X, 9): 
            if any(q[1] - .05 < x < q[3] + .05 for q in w): continue
            k.box((x - .035, 0, min(z, z + s * .03)), (x + .035, EV, max(z, z + s * .03)), 0, 'xXzZ')
    for s in (1, -1): [k.box((min(s * X, s * (X + .03)), 0, z - .035), (max(s * X, s * (X + .03)), EV, z + .035), 0, 'xXzZ') for z in np.linspace(B, F, 6)]
    k.ink(METAL, (.42, .43, .44), 1); k.lathe((1.3, EV, -.4), [(.09, 0), (.09, 1.7), (.16, 1.72), (.16, 1.86), (0, 1.95)], 10)
def add():
    build(); PRE = dict(size=(10.0, 3.7, 8.5), X=4.62, F=3.5, B=-3.3, E=2.45, YR=3.35, tile=METAL, ttint=(.66, .67, .66), modern=1, sill='tile', head='none', eaves=.22, verge=.18, dress=RENDER, dtint=(.72, .73, .70), stacks=[], pipes=6, ptint=(.34, .35, .34), alone=True, more=prefab,
        front=[('door', -.48, .14, .48, 2.14, {'canopy': 'flat'}), ('case', -4.2, 1.0, -1.5, 2.12, {'n': 4}), ('case', 1.5, 1.0, 4.2, 2.12, {'n': 4})], back=[('bdoor', -3.62, .14, -2.76, 2.1), ('case', -1.6, 1.05, .3, 2.12, {'n': 3}), ('wc', 1.1, 1.3, 1.7, 2.12), ('case', 2.3, 1.05, 4.0, 2.12, {'n': 3})], downf=[4.46], downb=[-4.46], flue=[], **{'side+': [('case', 1.6, 1.0, 3.0, 2.12)], 'side-': [('case', 1.6, 1.0, 3.0, 2.12)]})
    houses.PLANS['home.prefab'] = dict(PRE, brick=PAINT, btint=(.74, .73, .65)); houses.PLANS['home.prefab.b'] = dict(PRE, brick=PAINT, btint=(.60, .66, .66))
