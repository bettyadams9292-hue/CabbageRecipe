"""What can be changed on the hatchback: exhausts, spoilers, splitters, skirts, diffusers. Everything is laid out from the
car's own measured surface, so each piece fits this car and no other. Also the fixing points and the list the game reads."""
import json, numpy as np
from turned import *
from press import Part, smoothline
import rims, hatch_fit as F
from hatch_body import SK, E_, lay, wf, wr, K
from hatch_inside import sum_
Zr = lambda x, y: float(E_(abs(x), y, -1)[2]); Zf = lambda x, y: float(E_(abs(x), y, 1)[2])
def both(o): return o + o.mirror()
# ---- exhausts: each from the front pipe back, silencer, tail pipes, tips and the surround in the diffuser
def tip(x, y, z, r, L=.115, wall=.0022, cut=0, m='CHROME', oval=1.0, inner='EXHAUST'):
    """a rolled-edge tail pipe, hollow, sooty inside; cut: slash angle in degrees"""
    n = 32; o = lathe([(-L, r * .93), (-L * .5, r * .985), (-.010, r), (-.003, r * 1.012), (0, r * .995), (-.001, r - wall * 1.6), (-.010, r - wall * 2), (-L * .9, r * .82), (-L * .92, 0)], n, 2, m); o.m = [inner if np.hypot(*(o.v[list(q)].mean(0)[:2])) < r - wall * 1.7 and o.v[list(q)].mean(0)[2] < -.006 else k for q, k in zip(o.f, o.m)]; v = o.v.copy(); v[:, 0] *= oval; v[:, 2] += np.where(v[:, 2] > -L * .5, 1 + v[:, 2] / (L * .5), 0) * (v[:, 1] * -np.tan(np.radians(cut)) - (r * np.tan(np.radians(cut)) if cut else 0) * 0); v[:, 2] *= -1; return M(v, [q[::-1] for q in o.f], o.m).at((x, y, z))
def surround(x, y, z, a, b, m='GLOSS'):
    ring = [(x + p, y + q) for p, q in sq(a, b, .55, 28)]; P = [(p, q, z) for p, q in ring]; return sweep(P + P[:0], sq(.0060, .0085, .6, 8), m, up=(0, 0, 1), closed=True)
def system(tips, box=(.30, .056, .085), at=(0, .208, -1.60), r=.0265, m='METAL'):
    bx = loft([[(at[0] + p, at[1] + q, at[2] + z) for p, q in sq(box[0] * k, box[1] * k, .8, 32)] for z, k in ((-box[2] - .012, .55), (-box[2], .93), (-box[2] + .010, 1), (-box[2] * .3, 1.012), (box[2] * .3, 1.012), (box[2] - .010, 1), (box[2], .93), (box[2] + .012, .55))], m)
    o = bx + tubeq(smoothline([(at[0] + .06, at[1] + .004, at[2] + box[2]), (.03, .196, -1.38), (.0, .176, -1.10), (0, .170, -.4), (0, .170, .3), (.02, .175, .80), (.05, .23, 1.02)], 40), r, 14, m) + lathe([(-.16, r), (-.13, .052), (.13, .052), (.16, r)], 24, 2, m).at((0, .170, -.15))
    for z in (-1.0, .55): o = o + block(.050, .004, .014, .002, 'UNDER').at((0, .205, z)) + both(block(.004, .020, .010, .002, 'UNDER').at((.034, .190, z)))
    for x, y, zt, rt in tips: o = o + tubeq(smoothline([(np.clip(x, at[0] - box[0] * .7, at[0] + box[0] * .7), at[1], at[2] - box[2]), (x * .97 + .03 * at[0], (at[1] * .4 + y * .6), at[2] - box[2] - .05), (x, y, zt + .10)], 12), min(rt * .80, .026), 14, m)
    return o
def _ex(tips, r, m='CHROME', cut=0, sur=None, box=None, oval=1.0, out=.012):
    T = []; o = M()
    for x, y in tips: z = Zr(x, max(y, .30)) - out; T.append((x, y, z, r)); o = o + tip(x, y, z, r, m=m, cut=cut, oval=oval)
    if sur:
        for x, y, a, b in sur: o = o + surround(x, y, Zr(x, .30) + .004, a, b)
    return o + system(T, **(box or {}))
Y = .262
EXHAUST = dict(
    factory=lambda: _ex([(-.46, .246)], .0270, m='METAL', out=-.012),
    sports=lambda: _ex([(-.505, Y), (-.425, Y)], .0340, cut=8, sur=[(-.465, Y, .092, .046)], box=dict(box=(.33, .058, .095))),
    dual=lambda: _ex([(-.47, Y), (.47, Y)], .0400, cut=6, sur=[(-.47, Y, .054, .050), (.47, Y, .054, .050)], box=dict(box=(.38, .056, .080))),
    quad=lambda: _ex([(-.512, Y), (-.430, Y), (.430, Y), (.512, Y)], .0360, m='BLUED', cut=6, sur=[(-.471, Y, .094, .049), (.471, Y, .094, .049)], box=dict(box=(.40, .058, .095))),
    performance=lambda: _ex([(-.045, Y), (.045, Y)], .0400, m='CARBON', sur=[(0, Y, .100, .052)], box=dict(box=(.20, .055, .13))))
EXHAUST_NAMES = dict(factory='Standard', sports='Sports twin', dual='Dual', quad='Quad', performance='Performance, centre exit')
def diffuser(kind, holes=()):
    """the black panel under the back bumper"""
    yt, yb = .312, (.262 if kind == 'factory' else .232); xs = np.linspace(0, .70, 23); rows = []
    for t, d in ((0, .006), (.12, -.002), (.5, .002), (.9, .010), (1, .018), (1, .075)): rows.append([(x, yt + (yb - yt) * t * (1 - .55 * (x / .7) ** 5) - .006 * (x / .7) ** 4, Zr(x, yt) + d + .012) for x in xs])
    g = np.array(rows); s = facing(M(g.reshape(-1, 3), grid_faces(len(rows), len(xs)), 'PLASTIC'), (0, -.2, -1)); o = both(s)
    if kind != 'factory':
        for x in ((.10, .20, .30) if kind == 'sport' else (.08, .16, .24, .32)):
            if any(abs(abs(h) - x) < w + .012 for h, w in holes): continue
            z = Zr(x, .30); f = loft([[(x + a, y + b, z + zz) for a, b in sq(.0035, h, .4, 10)] for zz, y, h in ((-.018, .238, .022), (.0, .240, .030), (.08, .236, .026), (.17, .228, .012))], 'GLOSS' if kind == 'sport' else 'CARBON'); o = o + both(f)
    return o
def facing(s, d): return F.facing(s, d)
def grid_faces(h, w): from turned import grid_faces as g; return g(h, w)
def splitter(kind):
    if kind == 'factory': lip = lay([E_(x, .200 + .02 * x * x, 1) for x in (0, .2, .4, .54)] + [E_(.68, .206, 1)], 24); return both(sweep([p + [0, -.003, -.020] for p in lip], sq(.022, .008, .5, 10), 'PLASTIC', scale=np.clip((.715 - lip[:, 0]) / .16, .12, 1)))
    out, m = (.030, 'GLOSS') if kind == 'street' else (.052, 'CARBON'); lip = lay([E_(x, .200 + .02 * x * x, 1) for x in (0, .2, .4, .54)] + [E_(.68, .206, 1)], 24); d = np.gradient(lip, axis=0); nr = np.column_stack([-d[:, 2], 0 * d[:, 0], d[:, 0]]); nr /= np.linalg.norm(nr, axis=1)[:, None]; k = np.clip((.74 - lip[:, 0]) / .1, .35, 1); nr = nr * np.sign(nr[:, 2:3] + 1e-9); secs = []
    for p, q, u in zip(lip, nr, k): a = p + [0, -.012, 0]; secs.append([tuple(a + q * e * (u if e > 0 else 1) + [0, h, 0]) for e, h in ((-.05, .005), (out * .6, .004), (out * .94, .0025), (out, 0), (out * .94, -.0030), (out * .6, -.005), (-.05, -.006))])
    o = loft(secs, m); 
    if kind == 'race': p = lip[-3]; o = o + loft([[(p[0] + .035 + a, .218 + h * .5 + b, p[2] - .030 - zz) for a, b in sq(.003, h, .4, 10)] for zz, h in ((-.03, .010), (.0, .030), (.07, .036), (.13, .030))], m)
    return both(o)
def skirt(kind):
    dz = np.sqrt((K.R + K.arch) ** 2 - (K.R - .230) ** 2) + .006; z0, z1 = wr + dz, wf - dz; zz = np.linspace(z1, z0, 26); secs = []
    out, dn, m = dict(factory=(.004, .010, 'PLASTIC'), street=(.018, .022, 'GLOSS'), race=(.034, .026, 'CARBON'))[kind]
    for i, z in enumerate(zz): t = i / 25; e = np.clip(min(t, 1 - t) / .10, .02, 1) ** .6; flare = 1 + (.35 * t ** 2 if kind != 'factory' else 0); x = float(SK.fx(z, .238)); u = out * e * flare; secs.append([(x + a, .216 + b, z) for a, b in ((-.070, .012), (-.006, .016), (.001 + u * .5, .012), (u, .002), (u * .98, -dn * .55), (u * .6, -dn), (-.070, -dn * .9))])
    o = loft(secs, m)
    if kind == 'race': x = float(SK.fx(z0, .238)); o = o + loft([[(x + out * 1.15 + a, .225 + h * .6 + b, z0 + q) for a, b in sq(.003, h, .4, 10)] for q, h in ((.17, .008), (.09, .024), (.03, .036), (.005, .030))], m)
    return both(o)
def spoiler(kind, P):
    """fixed to the tailgate's own roof spoiler, along its trailing edge"""
    v = [p for p in P if p.name == 'Tailgate spoiler'][0].v; xs = np.linspace(0, .50, 14); edge = []
    for x in xs: k = np.abs(np.abs(v[:, 0]) - x) < .03; w = v[k]; j = np.argmin(w[:, 2]); edge.append((x, w[w[:, 2] < w[:, 2].min() + .012][:, 1].max(), w[:, 2].min()))
    e = np.array(edge); e[:, 1:] = np.column_stack([np.convolve(np.pad(e[:, k], 2, 'edge'), np.ones(5) / 5, 'valid') for k in (1, 2)]); out = []
    def blade(L, rise, m, y0=0, z0=0, th=.010, keep=1.0, tip_=.55):
        secs = []
        for p in e: u = 1 - (p[0] / .5) ** 6 * (1 - tip_); a = p + [0, y0, z0]; secs.append([tuple(a + [0, y, z]) for z, y in ((.045, .0015), (0, .003), (-L * u * .6, rise * .5 * u + .002), (-L * u, rise * u), (-L * u - .003, rise * u - .003), (-L * u * .6, rise * .4 * u - th * .8), (.0, -th), (.045, -th * .7))])
        return both(loft(secs, m))
    if kind == 'lip': return blade(.045, .016, 'GLOSS')
    if kind == 'hot': 
        o = blade(.095, .012, 'PAINT', th=.016); 
        return o + both(loft([[(.492 + a, e[-1][1] - .012 + b - h * .4, e[-1][2] + q) for a, b in sq(.005, h, .5, 10)] for q, h in ((.03, .012), (-.02, .030), (-.055, .030), (-.070, .018))], 'GLOSS'))
    if kind == 'twin': return blade(.080, .006, 'GLOSS', th=.012) + blade(.085, .020, 'GLOSS', y0=.058, z0=-.030, th=.009) + both(block(.004, .032, .034, .002, 'GLOSS').at((.40, e[10][1] + .030, e[10][2] - .040))) + both(block(.004, .032, .034, .002, 'GLOSS').at((.14, e[4][1] + .030, e[4][2] - .050)))
    if kind == 'wing':
        yw = e[0][1] + .105; zw = e[0][2] - .030; af = [(.070, .000), (.062, .010), (.030, .016), (-.020, .013), (-.070, .010), (-.092, .016), (-.090, .012), (-.060, -.001), (-.010, -.006), (.040, -.007), (.064, -.006)]; secs = [[(x, yw - .020 * (x / .56) ** 2 + b, zw + a) for a, b in af] for x in np.linspace(-.56, .56, 25)]
        o = loft(secs, 'CARBON') + both(loft([[(.562 + a, yw - .022 + b, zw + q) for a, b in sq(.003, h, .4, 12)] for q, h in ((.098, .018), (.080, .034), (-.030, .044), (-.098, .046), (-.112, .034))], 'CARBON'))
        return o + both(loft([[(.285 + a, y, z + b) for a, b in sq(.0050, d, .5, 14)] for y, z, d in ((e[7][1] - .012, e[7][2] + .040, .052), (e[7][1] + .035, zw + .030, .032), (yw - .036, zw + .010, .026), (yw - .012, zw + .004, .040))], 'METAL'))
SPOILER_NAMES = dict(lip='Lip', hot='Hot hatch', twin='Twin deck', wing='Race wing')
def fixings(P):
    """named fixing points: the same names on every vehicle, whatever the vehicle"""
    n = {p.name: p for p in P}; ctr = lambda k: (n[k].v.max(0) + n[k].v.min(0)) / 2; hub = lambda k: n['Hub ' + k].pivot; tg = n['Tailgate'].pivot
    pts = {'FrontBumper': (ctr('Bumper front'), 'Body'), 'RearBumper': (ctr('Bumper rear'), 'Body'), 'Grille': (ctr('Grille'), 'Body'), 'Bonnet': (n['Bonnet'].pivot, 'Body'), 'Splitter': ((0, .200, Zf(0, .21)), 'Body'), 'Diffuser': ((0, .30, Zr(0, .30)), 'Body'), 'Exhaust': ((0, .208, -1.60), 'Body'), 'SkirtR': ((float(SK.fx(0, .238)), .216, 0), 'Body'), 'SkirtL': ((-float(SK.fx(0, .238)), .216, 0), 'Body'), 'Spoiler': ((0, 1.40, n['Tailgate spoiler'].v[:, 2].min()), 'Tailgate'), 'MirrorR': (ctr('Mirror R') * [0, 1, 1] + [.835, 0, 0], 'Door front R'), 'MirrorL': (ctr('Mirror R') * [0, 1, 1] - [.835, 0, 0], 'Door front L'), 'Roof': ((0, float(SK.fy(0, -.55)), -.55), 'Body'), 'PlateFront': (ctr('Plate front'), 'Body'), 'PlateRear': (ctr('Plate rear'), 'Body'), 'SteeringWheel': (n['Steering wheel'].pivot, 'Body'), 'GearSelector': (n['Gear lever'].pivot, 'Body'), 'DriverSeat': (ctr('Seat driver'), 'Body'), 'PassengerSeat': (ctr('Seat passenger'), 'Body'), 'DriverEye': ((.37, 1.17, -.30), 'Body')}
    for k in ('FR', 'FL', 'RR', 'RL'): pts['Wheel' + k] = (hub(k), 'Hub ' + k)
    for k, (p, par) in pts.items(): P.append(Part('Socket ' + k, np.zeros((0, 3)), [], 'METAL', pivot=np.asarray(p, float), parent=par))
    return P
SPOTS = dict(exhaust='Exhaust', spoiler='Spoiler', splitter='Splitter', skirts='Side skirts', diffuser='Diffuser', wheels='Wheel')
HOLES = dict(factory=[(-.46, .04)], sports=[(-.465, .10)], dual=[(.47, .06)], quad=[(.471, .10)], performance=[(0, .11)])
def fit(P, exhaust='factory', spoiler_=None, split='factory', skirts='factory', diff='factory'):
    tg = [p for p in P if p.name == 'Tailgate'][0].pivot
    P += [EXHAUST[exhaust]().part('Exhaust', pivot=(0, .208, -1.60), sub=1), diffuser(diff, HOLES[exhaust]).part('Diffuser', pivot=(0, .30, Zr(0, .30)), sub=1), splitter(split).part('Splitter', pivot=(0, .2, Zf(0, .21)), sub=1), skirt(skirts).part('Side skirts', sub=1)]
    if spoiler_: P.append(spoiler(spoiler_, P).part('Spoiler', pivot=tg, parent='Tailgate', sub=1))
    return P

WHEELY = ('Hub', 'Wheel', 'Tyre', 'Brake', 'Socket Wheel')
def ride(P, drop):
    """let the body down (or up) over wheels that stay on the road, as springs do; drop in metres"""
    if drop:
        for p in P:
            if not p.name.startswith(WHEELY): p.v = np.asarray(p.v) - [0, drop, 0] if len(p.v) else p.v; p.pivot = np.asarray(p.pivot, float) - [0, drop, 0]
    return P
