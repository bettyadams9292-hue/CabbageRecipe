"""The doorways and the insides of the doors: what you see when one is opened. The body has a painted rebate the door shuts into, a middle pillar, a sill, a rubber seal round each opening, hinges, strikers and check straps; the doors have real thickness, an inner panel, a latch and the back of the window frame."""
import numpy as np
from shapely.geometry import Polygon, LineString, Point
from hatch_fit import *
from hatch_fit import inset
import hatch_body as B
from hatch_body import S, SK, zb, zd, zr, wtop, WR, SILL, belt, L_
WEB, STEP = .036, .045
def outlines():
    y = np.linspace(SILL, 1, 14); f = [(zb(SILL), SILL)] + [(z, SILL) for z in np.linspace(zb(SILL), zd(SILL), 12)[1:-1]] + [(zd(q), q) for q in np.linspace(SILL, .918, 16)] + [(z, wtop(z)) for z in np.r_[.775, .755, np.linspace(.74, -.24, 26)]] + [(zb(q), q) for q in np.linspace(wtop(-.25), SILL, 24)[1:-1]]
    r = [(z, SILL) for z in np.linspace(zr(SILL), zb(SILL), 10)] + [(zb(q), q) for q in np.linspace(SILL, wtop(-.25), 24)[1:]] + [(z, wtop(z)) for z in np.linspace(-.27, -1.2, 20)] + [(q[0], q[1]) for q in B.WR[::-1]] + [(zr(q), q) for q in np.linspace(1.03, SILL, 26)[:-1]]
    return Polygon(f).buffer(0), Polygon(r).buffer(0)
def ring(poly, d, rad, n):
    """matching points on the inner edge of an opening and on the door's outline, going round"""
    q = poly.buffer(-d - rad).buffer(rad, 24); q = max(q.geoms, key=lambda a: a.area) if hasattr(q, 'geoms') else q; e = q.exterior; a, b = [], []; t = np.arange(n) / n * e.length; ccw = e.is_ccw
    for s in t:
        p, u = np.array(e.interpolate(s).coords[0]), np.array(e.interpolate((s + .004) % e.length).coords[0]) - np.array(e.interpolate((s - .004) % e.length).coords[0]); u /= np.linalg.norm(u); o = np.array([u[1], -u[0]]) * (1 if ccw else -1)
        h = LineString([p, p + o * .35]).intersection(poly.exterior); h = Point(p + o * d) if h.is_empty else min(h.geoms, key=lambda g: g.distance(Point(p))) if hasattr(h, 'geoms') else h; a.append(p); b.append(np.array(h.coords[0]))
    return np.array(a), np.array(b)
def on_(zy): return np.array([S(z, y) for z, y in zy])
def shut(poly, n=230):
    """one opening: painted step and web, rubber on its edge, trim behind"""
    a, b = ring(poly, WEB, .055, n); mid = np.array([abs(q[0] - zb(q[1])) < .008 and q[1] < 1.375 for q in b]); rows = []
    P = lambda t, d, only=None: inset(on_(b + (a - b) * t), 0) - nrm(on_(b + (a - b) * t)) * np.where(mid, STEP, d)[:, None]
    for t, d in ((0, .005), (0, .022), (0, .0405), (.05, .0446), (.12, STEP), (.5, STEP), (.88, STEP), (.96, STEP + .0004), (1, STEP + .004), (1, STEP + .012)): rows.append(P(t, d) if t < .96 else inset(on_(b + (a - b) * t), d))
    g = np.array(rows); o = facing(sheet(np.concatenate([g, g[:, :1]], 1), 'PAINT'), (1, 0, 0)); sl = inset(on_(a), STEP + .001); o = o + sweep(sl, round_(.0068, 10), 'RUBBER', closed=True)
    al = b + (b - a) / (np.linalg.norm(b - a, axis=1)[:, None] + 1e-9) * np.where(mid, 0, .024)[:, None]; hi = np.array([q[1] > belt(np.clip(q[0], -1.2, .78)) - .02 for q in a]); tr = []
    for t, d in ((0, .050), (0, .060), (.04, .0655), (.12, .068), (.55, .070), (1, .066)): q = on_(a + (al - a) * t); tr.append(q - nrm(q) * (d if t < .9 else np.where(mid, .070, .046)[:, None]))
    g = np.array(tr); k = sheet(np.concatenate([g, g[:, :1]], 1), 'LINING'); k.m = [('LINING' if hi[i % n] else 'CABIN') for i in range(len(k.f))]; return o, facing(k, (-1, 0, 0)), a, b
def leaf(poly, card, nm):
    """the door's own edge and inner panel, from the skin round to the trim"""
    a, b = ring(poly, .030, .012, 170); top = np.array([q[1] > belt(np.clip(q[0], -1.29, .80)) - .012 for q in b]); lead = np.array([abs(q[0] - (zd(q[1]) if nm == 'front' else zb(q[1]))) < .01 for q in b]); rows = []
    for t, d, l in ((.05, .004, .004), (.07, .014, .010), (.09, .034, .022), (.16, .0385, .027), (.45, .040, .030), (.90, .040, .036), (.99, .043, .043), (1.0, .066, .066)): q = on_(b + (a - b) * t); rows.append(q - nrm(q) * np.where(top, np.maximum(d, .032), np.where(lead, l, d))[:, None])
    g = np.array(rows); return facing(sheet(np.concatenate([g, g[:, :1]], 1), 'PAINT'), (-1, 0, 0))
def bar(p, r, h, m='METAL'): return lathe([(-h, 0), (-h, r * .8), (-h + .002, r), (h - .002, r), (h, r * .8), (h, 0)], 18, 1, m).at(p)
def doorways(P):
    P[:] = [p for p in P if p.name != 'Door aperture R']; add = P.append; F_, R_ = outlines(); body, trim = M(), M(); piv = {p.name: np.array(p.pivot, float) for p in P}
    for poly in (F_, R_): o, k, a, b = shut(poly); body, trim = body + o, trim + k
    # strikers: a steel loop on the pillar behind each door; hinges and check straps in front of it
    def at(z, y, d): return inset(on_([(z, y)]), d)[0]
    loop = lambda z, y: (block(.0022, .021, .012, .001, 'METAL').at(at(z, y, STEP - .0015)) + tubeq(smoothline([at(z, y - .011, STEP), at(z, y - .011, STEP - .021), at(z, y + .011, STEP - .021), at(z, y + .011, STEP)], 14), .0036, 8, 'CHROME'))
    body = body + loop(zb(.70) + .018, .70) + loop(zr(.80) + .020, .80)
    for nm, z0 in (('front', piv['Door front R'][2]), ('rear', piv['Door rear R'][2])):
        dn = 'Door ' + nm + ' R'; px = piv[dn]; d_ = M()
        for y in (.43, .78):
            c = np.array([float(SK.fx(z0, y)) - .022, y, z0]); body = body + bar(c, .0068, .024, 'PAINT') + block(.0105, .020, .0040, .0015, 'PAINT').at(c - [.0125, 0, 0]) + block(.0030, .024, .015, .0015, 'PAINT').at(c - [.0215, 0, .006]); d_ = d_ + bar(c + [0, .030, 0], .0068, .0055, 'PAINT') + bar(c - [0, .030, 0], .0068, .0055, 'PAINT') + sum((block(.0035, .0050, .013, .0012, 'PAINT').at(c + [.0010, s * .030, -.013]) for s in (-1, 1)), M()) + block(.0028, .034, .010, .0015, 'PAINT').at(c + [.0010, 0, -.026])
        c = np.array([float(SK.fx(z0, .605)) - .030, .605, z0]); body = body + block(.004, .016, .010, .002, 'METAL').at(c - [.012, 0, 0]); d_ = d_ + block(.0022, .009, .034, .001, 'PLASTIC').at(c - [.002, 0, .030])
        # the latch in the other edge
        zl, yl = (zb(.70), .70) if nm == 'front' else (zr(.80), .80); q = at(zl + .0035, yl, .026); T_ = np.degrees(np.arctan((zr(.84) - zr(.76)) / .08)) if nm == 'rear' else 0; R0 = rot(0, T_); d_ = d_ + block(.0105, .029, .0014, .003, 'METAL').at(q + [0, 0, .0002], R0) + block(.0060, .013, .0020, .002, 'GAP').at(q + [.002, 0, -.0004], R0) + sum((lathe([(0, .0040), (.0014, .0036), (.0018, .0022), (.0010, .0014), (.0010, 0)], 12, 2, 'METAL').flip().at(q + R0 @ np.array([0, s * .021, -.0014]), rot(1, 180)) for s in (-1, 1)), M())
        poly = (F_ if nm == 'front' else R_).intersection(Polygon([(z, belt(np.clip(z, -1.29, .80)) - .002) for z in np.linspace(-1.5, 1, 60)] + [(1, 0), (-1.5, 0)])); d_ = d_ + leaf(poly, None, nm)
        W = L_[nm + ' window']; path = np.vstack([W[2:, :2].mean(1), W[-2:, 2:-2].mean(0), W[2:, -2:].mean(1)[::-1]]); path = inset(smoothline(path, 60), .0195); d_ = d_ + sweep(path, sq(.0085, .0105, .5, 12), 'GLOSS', up=(1, 0, 0))
        add(d_.part('Door ' + nm + ' inner R', pivot=px, parent=dn, sub=1))
    add(body.part('Doorway R', sub=1)); add(trim.part('Doorway trim R', sub=1))
    # the side of the footwell, ahead of the opening
    kp = np.array([[(min(float(SK.fx(z, y)) - .062, .762), y, z) for z in np.linspace(.735, 1.02, 8)] for y in np.linspace(.232, .905, 9)]); add(facing(sheet(kp, 'CARPET'), (-1, 0, 0)).part('Footwell side R', sub=1)); return P
