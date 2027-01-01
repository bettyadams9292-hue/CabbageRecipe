"""New streets of homes, laid on spare ground (stage 4; Docs/WHO_LIVES_WHERE.md). Writes Resources/World/homesteads.txt, read by Town/Homesteads.cs and plan.py after estates.txt and before
corrections.txt. Everything goes on the ends of the plan's lists, so nothing already in town changes its number.   python3 Tools/Town/homes.py
Each street says where it runs and, side by side, what stands on it; a plot that would be on a road, in water or on somebody else's ground is left out and said so."""
import re, os, sys, math, random
H_ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H_); import plan
from plan import fr, dist, lerp
from shapely.geometry import Polygon, LineString, Point
from shapely.ops import unary_union
W = os.path.join(H_, '../../Assets/HardGraft/Resources/World/'); OUT = []; open(W + 'homesteads.txt', 'a').close()
d = plan.Plan(corrections=W + 'corrections.txt', homesteads=False); CLS = {'Avenue': (6.7, 2.2, 30), 'Residential': (5.5, 1.9, 20), 'Close': (4.8, 1.8, 20), 'Lane': (4.2, 0.9, 20)}
I = dict(shed='bwgnb53a', shed2='ylw717hs', dryer='8n233142', dryer2='mdoiyo5x', bbq='psbvrtdq', bbq2='lziel00k', swing='ty54wk9o', picnic='m7t9zavy', shrub='lfdzx988', maple='ntrowan1', olive='6vxohej3', pergola='v7gkrdxs', garage='ns013', sunroom='ns017')
GARDEN, IRON, SIDE, YARD = 'kzxy3mgg', 'qjcf5s36', 'en1eynqt', 'com85t0r'
n2 = lambda p: f'{p[0]:.2f},{p[1]:.2f}'; P_ = lambda *q: ' '.join(n2(p) for p in q)
def out(*f): OUT.append(' | '.join(str(x) for x in f))
# ---- what's in the way already
taken = [Polygon(p.q).buffer(0) for p in d.plots]; roads = [LineString(s.pts).buffer(s.w / 2 + s.fw + .1, cap_style=2) for s in d.streets if len(s.pts) > 1]; roads += [Point(n.p).buffer(9.5) for n in d.nodes if n.kind == 1]; water = [LineString(d.canal).buffer(13), LineString(d.burn).buffer(9), LineString(d.rail).buffer(10)]; netro = [LineString([q[:2] for q in r]).buffer(9) for r in d.netro if len(r) > 1]
from shapely.strtree import STRtree
own = {i for i in range(len(d.plots))}; built = [LineString([b.a, b.b]).buffer(.35) for b in d.bounds if b.a[0] < 9e4 and dist(b.a, b.b) > .1 and not (-1386 < (b.a[0] + b.b[0]) / 2 < -1299 and 604 < (b.a[1] + b.b[1]) / 2 < 771)] + [Polygon(q.q).buffer(.2) for q in d.surfs if q.top == 1 and q.q[0][0] < 9e4 and Polygon(q.q).is_valid]
ALL = taken + roads + water + netro + built; tree = STRtree(ALL); mine = []; heads = []
def at(pts, s):
    for a, b in zip(pts, pts[1:]):
        l = dist(a, b)
        if s <= l or (a, b) == (pts[-2], pts[-1]): t = s / l; return lerp(a, b, t), ((b[0] - a[0]) / l, (b[1] - a[1]) / l)
        s -= l
def bend(pts, r=12):
    """The corners of a road rounded off."""
    o = [pts[0]]
    for a, b, c in zip(pts, pts[1:], pts[2:]):
        k = min(r, dist(a, b) * .48, dist(b, c) * .48); p, q = lerp(b, a, k / dist(a, b)), lerp(b, c, k / dist(b, c)); o += [(p[0] * (1 - t) ** 2 + 2 * b[0] * t * (1 - t) + q[0] * t * t, p[1] * (1 - t) ** 2 + 2 * b[1] * t * (1 - t) + q[1] * t * t) for t in (0, .2, .4, .6, .8, 1)]
    return o + [pts[-1]]
STYLE = {
  'new': dict(prof='modern', set=5.6, rear=9.5, drive=['block', 'block', 'tarmac'], path='flags', front=[None, None, 'hedge'], side=('fence', 1.8), back=('fence', 1.8), patio='patio', shed=.55, trees=.35, beds=.5, kerb='block'),
  'fine': dict(prof='villa', set=10.5, rear=18, drive=['gravel', 'gravel', 'block'], path='flags', front=['villa', 'villa', 'hedge'], side=('hedge', 1.6), back=('wall', 1.9), patio='patio', shed=.4, trees=1.0, beds=1.0, kerb='setts'),
  'vill': dict(prof='villa', set=4.2, rear=13, drive=['gravel'], path='flags', front=['stone', 'stone', 'hedge'], side=('stone', 1.1), back=('stone', 1.1), patio='flags', shed=.7, trees=.9, beds=.9, kerb='gravel')}
def plots(name, pts, side, run, style, start=2.0, first=1, step=2, half=None, skip=()):
    """Down one side of a street: run is (model, width of plot, depth behind) in order; side 1 is the left going along it."""
    Z = STYLE[style]; L = LineString(pts).length; s = start; no = first; rnd = random.Random(name + str(side)); placed = 0
    for model, w, deep in run:
        if model == 'gap': s += w; continue
        pair = model == 'new.b'; base = model.split('~')[0]; sw, _, sl = d.sizes[base]; s0 = s; s += w
        if s > L + 7: print('  no road left for', model, 'on', name); break
        p, u = at(pts, min(L, s0 + w / 2)); n = (-u[1] * side, u[0] * side); over = max(0, s0 + w / 2 - L); p = (p[0] + u[0] * over, p[1] + u[1] * over); off = half; st = Z['set'] + rnd.uniform(-.3, .6); D = st + sl + deep; Q = lambda x, z: (p[0] + u[0] * (x - w / 2) + n[0] * (off + z), p[1] + u[1] * (x - w / 2) + n[1] * (off + z)); q = [Q(0, 0), Q(w, 0), Q(w, D), Q(0, D)]
        for cut in range(8):   # shorten the garden before giving the plot up
            me = Polygon(q).buffer(-.15); hit = [g for g in tree.query(me) if ALL[g].intersection(me).area > .4] or [g for g in mine if g.intersection(me).area > .4] or [g for g in heads if g.intersection(me).area > .4]
            if not hit: break
            D -= 1.5; q = [Q(0, 0), Q(w, 0), Q(w, D), Q(0, D)]
        if hit or D < st + sl + 2.7: print('  left out', model, 'on', name, [round(v) for v in p], 'plot', s0, 'D', round(D,1), 'needs', round(st+sl+2.7,1), [(g.geom_type, [round(v) for v in g.bounds], round(g.intersection(me).area,1)) for g in [ALL[h_] if isinstance(h_, (int, __import__('numpy').integer)) else h_ for h_ in hit]][:3]); continue
        # Which way the front faces; x across the plot runs along the road, the model's own x the other way for one side.
        face = (-n[0], -n[1]); yaw = math.degrees(math.atan2(face[0], face[1])) % 360; r_ = fr(yaw)[1]; sg = 1 if r_[0] * u[0] + r_[1] * u[1] > 0 else -1; rs = [rnd.random() for _ in range(12)]; driveL = rs[0] < .5
        garage = {'new.c': 2.55, 'fine.a': 8.85, 'fine.c': -3.75}.get(base); gw = {'new.c': 2.7, 'fine.a': 5.0, 'fine.c': 5.2}.get(base, 2.9); room = w - sw
        hx = w / 2 if garage is not None or pair else (w - sw / 2 - .6 if driveL else sw / 2 + .6) if room > 3.1 else w / 2; house = Q(hx, st + sl / 2); X = lambda mx: hx + mx * sg
        door = {'new.a': [-1.67], 'new.b': [3.84, -3.84], 'new.c': [.53], 'fine.a': [0], 'fine.b': [-.35], 'fine.c': [.68], 'vill.a': [0], 'vill.b': [0], 'vill.c': [-3.4]}[base]; hb = st + sl
        seed = rnd.randrange(1, 2 ** 31 - 1); row = 0x50000000 + len(mine); halves = [(1, 0, w / 2), (2, w / 2, w)] if pair else [(0, 0, w)]
        for hf, xa, xb in halves:
            out('plot', name, int(side > 0), Z['prof'], base, hf, no, n2(house), f'{yaw:.2f}', f'{st:.2f}', rnd.randrange(1, 2 ** 31 - 1), row, P_(Q(xa, 0), Q(xb, 0), Q(xb, D), Q(xa, D))); no += step; placed += 1
            while no in skip: no += step
            surf = lambda m, x0, z0, x1, z1, top=1: out('surf', m, top, P_(Q(x0, z0), Q(x1, z0), Q(x1, z1), Q(x0, z1))) if x1 - x0 > .1 and z1 - z0 > .1 else None; bd = lambda k, h, a, b: out('bound', k, h, n2(a), n2(b)) if dist(a, b) > .2 else None; it = lambda m, x, z, y=0, sc=1: out('item', m, n2(Q(x, z)), f'{y % 360:.0f}', f'{sc:.2f}') if .4 < x < w - .4 and z < D - .4 else None
            surf('grass', xa, 0, xb, hb, 0); surf('grass', xa, hb, xb, D, 0); mid = (xa + xb) / 2; x0, x1 = (xa, xb)
            # ---- the drive
            if pair: dv = (xa + .15, xa + 2.95) if hf == 1 else (xb - 2.95, xb - .15)
            elif garage is not None: dv = tuple(sorted((X(garage - gw / 2), X(garage + gw / 2))))
            elif room > 3.1: dv = (.15, room - .8) if driveL else (w - room + .8, w - .15)
            else: dv = None
            if style == 'vill' and rs[1] < .35 and garage is None: dv = None
            if dv: dv = (max(xa + .1, dv[0]), min(xb - .1, dv[1])); mat = Z['drive'][int(rs[2] * 2.99) % len(Z['drive'])]; surf(mat, dv[0], 0, dv[1], st + .2 if garage is not None else hb - .3); out('drop', n2(Q((dv[0] + dv[1]) / 2, 0)), f'{dv[1] - dv[0]:.2f}')
            dx = X(door[0] if not pair else door[0 if (X(door[0]) - mid) ** 2 < (X(door[1]) - mid) ** 2 else 1]); way = not (dv and dv[0] - .5 < dx < dv[1] + .5); pw = .8 if style == 'fine' else .5
            if way: surf(Z['path'] if not dv or style != 'new' or rs[3] < .5 else 'concrete', dx - pw, 0, dx + pw, st + .1)
            elif dv: surf(Z['path'], min(dx, dv[0]) - .1, st - 1.4, max(dx + .6, dv[1]), st + .1)
            # ---- what's along the front
            fk = Z['front'][int(rs[4] * 2.99)]; gaps = sorted(([(dv[0], dv[1], 'drive')] if dv else []) + ([(dx - pw, dx + pw, 'gate')] if way else [])); z0 = .14; gated = style == 'fine' and rs[5] < .75 and fk
            if fk:
                hh = {'hedge': 1.15, 'villa': 1.0, 'stone': 1.0}[fk]; e = xa
                for a, b, what in gaps:
                    bd(fk, hh, Q(e, z0), Q(a, z0)); e = b
                    if what == 'gate' and (fk != 'hedge' or rs[6] < .6): out('gate', IRON if style == 'fine' else GARDEN, n2(Q((a + b) / 2, z0)), f'{yaw:.1f}', f'{b - a:.2f}', 0)
                    if what == 'drive' and gated: out('gate', IRON, n2(Q((a + b) / 2, z0)), f'{yaw:.1f}', f'{b - a:.2f}', 0)
                bd(fk, hh, Q(e, z0), Q(xb, z0))
            # ---- down the sides, once for each line; round the back
            sk, sh = Z['side']; fr_ = st + .4
            for xx, end in ((xa, hf != 2), (xb, hf != 1)):
                if not end: bd(sk, sh, Q(xx, hb), Q(xx, D)); continue
                bd(sk, sh, Q(xx, fr_), Q(xx, D))
                if fk: bd('wall' if fk == 'villa' else fk, 1.05 if fk == 'villa' else {'hedge': 1.15, 'stone': 1.0}[fk], Q(xx, z0), Q(xx, fr_))
            bk, bh = Z['back']; bd(bk, bh, Q(xa, D), Q(xb, D))
            if style != 'vill':   # a gate down the side of the house
                for a, b, isdrive in ((xa, X(-sw / 2) if sg > 0 else X(sw / 2), dv and dv[0] < hx), (X(sw / 2) if sg > 0 else X(-sw / 2), xb, dv and dv[1] > hx)):
                    a, b = min(a, b), max(a, b); g = b - a
                    if pair and not (abs(a - xa) < .3 and hf == 1 or abs(b - xb) < .3 and hf == 2): continue
                    if g < .8 or g > 6: continue
                    wide = min(g - .1, 2.4 if isdrive and garage is None else 1.0); z = hb - .4 if isdrive and garage is None else st + .9; inner = b if abs(a - xa) < .3 else a; c = inner - wide / 2 - .05 if inner == b else inner + wide / 2 + .05; out('gate', YARD if wide > 1.5 else SIDE, n2(Q(c, z)), f'{yaw:.1f}', f'{wide:.2f}', 1.8)
                    if g - wide > .3: bd('fence' if style == 'new' else 'wall', 1.75, Q(a, z) if inner == b else Q(c + wide / 2, z), Q(c - wide / 2, z) if inner == b else Q(b, z))
            # ---- what people keep outside
            if dv and rs[7] < .7: out('car', n2(Q((dv[0] + dv[1]) / 2, max(3.0, st - 2.6))), f'{(yaw + (180 if rs[8] < .7 else 0)) % 360:.1f}', rnd.randrange(997), 1)
            RD = D - hb; pd = min(RD - 1, {'new': 2.6, 'fine': 4.6, 'vill': 2.4}[style] + rs[9]); w0, w1 = max(xa + .5, hx - sw / 2), min(xb - .5, hx + sw / 2); surf(Z['patio'] if rs[9] < .75 else 'flags', w0, hb - .2, w0 + (w1 - w0) * (.55 + .4 * rs[10]), hb + pd)
            corner = xa + 1.7 if rs[10] < .5 else xb - 1.7
            if RD > 5.5 and rs[11] < Z['shed']: it(I['shed'] if rs[3] < .6 else I['shed2'], corner, D - 1.7, yaw); surf('concrete', corner - 1.5, D - 3.1, corner + 1.5, D - .3)
            if style == 'fine' and dv and garage is None: pass
            bx = (xa + .7 if not dv or dv[0] > mid else xb - .8); it('bin.green', bx, st + 1.9, yaw + 90); it('bin.blue', bx, st + 2.6, yaw + 90)
            if RD > 4: it(rnd.choice([I['picnic'], I['bbq'], I['bbq2']] if style == 'new' else [I['picnic'], I['pergola'], I['olive']] if style == 'fine' else [I['picnic'], I['dryer'], I['bbq']]), (w0 + w1) / 2 + rs[1], hb + min(pd, 2.2), yaw + 90 + rs[2] * 30)
            if RD > 7 and rs[6] < .35 and style == 'new': it(I['swing'], mid, hb + RD * .62, yaw)
            if style == 'fine': it(I['bbq'], w0 + .9, hb + pd - .8, yaw); it(I['sunroom'], hx + 1.5, hb + 1.6, yaw + 180) if rs[8] < .3 else None
            for k in range(int(rnd.random() * 3) + (3 if style == 'fine' else 1)): it(rnd.choice([I['shrub'], 'made.pot.box', 'made.pot.lavender', 'made.pot.hydrangea'] if style != 'vill' else [I['shrub'], 'made.pot.rose', 'made.pot.lavender']), rnd.uniform(xa + .6, xb - .6), st - .55, rnd.random() * 360, rnd.uniform(.6, 1.0)) if not any(a - .6 < 0 for a in ()) else None
            for k in range(rnd.randrange(2, 5) if style != 'new' else rnd.randrange(0, 3)): it(I['shrub'], (xa + .8 if k % 2 else xb - .8), hb + rnd.uniform(3, max(3.1, RD - 3)), rnd.random() * 360, rnd.uniform(.7, 1.2))
            if rnd.random() < Z['trees']: it(rnd.choice([I['maple'], 'ntrowan1', 'ntbirch1'] if style == 'new' else ['ntbirch1', 'ntrowan1', 'nthawthorn1', I['maple']]), xb - 2.2 if corner < mid else xa + 2.2, D - 2.6, rnd.random() * 360, rnd.uniform(.5, .75) if style == 'new' else rnd.uniform(.7, 1.0))
            if style == 'fine' and st > 8 and dv: it(rnd.choice(['ntbirch1', 'ntlime1', I['maple']]), xa + 2.6 if dv[0] > mid else xb - 2.6, 3.4, rnd.random() * 360, rnd.uniform(.7, .95))
            if rnd.random() < Z['beds']:
                e = xa + .3
                for a, b, _ in gaps: surf('soil', e, st - .95, a - .25, st - .1); e = b + .25
                surf('soil', e, st - .95, xb - .3, st - .1)
        mine.append(Polygon(q)); print('   ', model, 'on', name, 'plot', round(s0), f'garden {D - hb:.0f} m')
    return placed
def street(name, cls, pts, end='head', sign=True, lamp=1):
    w, fw, mph = CLS[cls]; pts = [tuple(p) for p in pts]; out('street', name, 'Close' if cls == 'Lane' else cls, w, fw, mph, end, P_(*pts)); L = LineString(pts).length; h = w / 2
    mine.append(LineString(pts).buffer(h + fw + .05, cap_style=2)); heads.append(Point(pts[-1]).buffer(7.5 + fw)) if end == 'head' else None
    s = 9; k = 0
    while s < L - 4: p, u = at(pts, s); n = (-u[1] * lamp, u[0] * lamp); out('lamp', n2((p[0] + n[0] * (h + .5), p[1] + n[1] * (h + .5))), n2((-n[0], -n[1])), 0); s += 27
    if sign: p, u = at(pts, 9); n = (u[1], -u[0]); out('sign', name, n2((p[0] + n[0] * (h + fw - .25), p[1] + n[1] * (h + fw - .25))), f'{math.degrees(math.atan2(-n[0], -n[1])) % 360:.0f}')
    s = 6
    while s < L - 6:
        for g in (1, -1): p, u = at(pts, s); out('flat', '3a8aav1l', n2((p[0] - u[1] * g * (h - .24), p[1] + u[0] * g * (h - .24))), f'{math.degrees(math.atan2(u[0], u[1])):.0f}')
        s += 34
    return w / 2 + fw
def area(kind, wild, *pts): out('land', kind, wild, P_(*pts))
def finish():
    u = unary_union([m.buffer(.6) for m in mine]); G = list(u.geoms) if u.geom_type == 'MultiPolygon' else [u]
    head = [' | '.join(['clear', P_(*list(g.exterior.simplify(.4).coords)[:-1])]) for g in G] + [' | '.join(['land', 'none', '0', P_(*list(g.exterior.simplify(.4).coords)[:-1])]) for g in G]
    open(W + 'homesteads.txt', 'w').write('# New streets and homes, made by Tools/Town/homes.py (change it there): clear and land | the ground; street | name | class | wide | pavement | mph | how it ends | its line; plot | street | left | sort | model | half | number | house | way it faces | set back | seed | row | corners;\n# surf, bound, gate, item, car, lamp, sign, flat, drop: as in town.bytes\n' + '\n'.join(head + OUT) + '\n'); print(len(OUT), 'lines')
# ================================================================ off Enterprise Way: where the road stopped in a field, because the estate's still going up
LC = lambda t, o: (1000 + .873 * t + .488 * o, 704 + .488 * t - .873 * o)   # along the canal (east), and out from it (south)
NOT = []
def stand(id, p, yaw=0, up=0., s=1.): out('stand', id, n2(p), f'{yaw % 360:.1f}', f'{up:.3f}', f'{s:.3f}')
def side(dx, dz): return math.degrees(math.atan2(-dz, dx))   # the way a thing faces whose width runs that way
def row(ids, a, b, step=3.5, up=0., flip=False, jitter=0., seed=1):
    """panels end to end from a to b, the ids taken in turn"""
    l = dist(a, b); n = max(1, int(l / step + .25)); u = ((b[0] - a[0]) / l, (b[1] - a[1]) / l); r = random.Random(seed)
    for i in range(n): stand(ids[i % len(ids)], (a[0] + u[0] * step * (i + .5), a[1] + u[1] * step * (i + .5)), side(*u) + (180 if flip else 0) + r.uniform(-jitter, jitter), up)
def shell(st, m, p, yaw, pad=True):
    """a house that isn't finished: its ground kept, its slab of stone to work off"""
    w, d_ = {'a': (9.2, 11.4), 'c': (11.7, 11.6)}[m]; f, r_ = fr(yaw); Q = lambda x, z: (p[0] + r_[0] * x + f[0] * z, p[1] + r_[1] * x + f[1] * z); q = [Q(-w / 2, d_ / 2), Q(w / 2, d_ / 2), Q(w / 2, -d_ / 2), Q(-w / 2, -d_ / 2)]; me = Polygon(q); hit = [g for g in ALL + mine if g.intersection(me).area > .6]
    if hit: NOT.append((st, m, [round(v) for v in p], [round(sum(g.intersection(me).area for g in hit), 1)]))
    mine.append(me); stand(f'shell_{st}_{m}', p, yaw); pad and out('surf', 'type1', 0, P_(*[Q(x * 1.06, z * 1.06) for x, z in ((-w / 2, d_ / 2), (w / 2, d_ / 2), (w / 2, -d_ / 2), (-w / 2, -d_ / 2))])); return Q
def lay(pts, a, b, w, m, top, step=3.0):
    """a strip along a street from a to b metres, square at both ends"""
    n = max(1, int((b - a) / step)); e = []
    for i in range(n + 1): p, u = at(pts, a + (b - a) * i / n); e.append(((p[0] - u[1] * w / 2, p[1] + u[0] * w / 2), (p[0] + u[1] * w / 2, p[1] - u[0] * w / 2)))
    for x, y in zip(e, e[1:]): out('surf', m, top, P_(x[0], x[1], y[1], y[0]))
def by(pts, s, o): p, u = at(pts, s); return (p[0] - u[1] * o, p[1] + u[0] * o), math.degrees(math.atan2(u[0], u[1]))   # s metres along, o to the left; and the way the street runs there
def estate():
    R = random.Random(117); STYLE['new']['set'] = 5.0; out('stuff', 'binder type1 mud ruts', 'site')
    # ---- Keelman Drive: in from Enterprise Way, round, and along the canal
    k = bend([(1040, 700), LC(9, 37), LC(-88, 37)], 9); kl = LineString(k).length; h = street('Keelman Drive', 'Residential', k, lamp=-1); done = 84.5; print('Keelman Drive', round(kl), 'm, finished to', done); plots('Keelman Drive', k, -1, [('new.a', 9.9, 4), ('gap', 2.6, 0), ('new.c', 11.2, 3.3), ('new.b', 17.6, 7), ('new.a', 9.9, 7)], 'new', 31, 1, 1, h)
    out('raw', 'Keelman Drive', 1, done - 2)   # the layers of it, and what's been thrown up at the sides, are shaped by Town/TownGround.Raw.cs
    # the finished stretch is turfed to the back of its pavement, both sides, with a clean edge: it's what buyers see
    for sd in (1, -1):
        for s in range(3, int(done) - 3, 3):
            if (sd > 0 and s > 27) or (sd < 0 and s > 48): continue
            o0, o1 = sd * (h - .02), sd * (h + 2.3); out('surf', 'grass', 0, P_(by(k, s, o0)[0], by(k, s + 3, o0)[0], by(k, s + 3, o1)[0], by(k, s, o1)[0]))
    for g in (((1012.6, 694.5), (1020.6, 681.0), (1025.0, 686.0), (1020.0, 699.0)), ((1020.0, 699.0), (1025.0, 686.0), (1032.0, 698.5), (1030.5, 704.0))): out('surf', 'grass', 0, P_(*g))
    global OUT; OUT = [o for o in OUT if not (o.startswith('lamp') and min(((lambda q: dist(q, at(k, s)[0]))(tuple(float(v) for v in o.split(' | ')[1].split(','))) + (0 if s > done else 99)) for s in range(0, int(kl), 2)) < 6)]
    # the canal side, in the order it's being built: roofed, trusses on, first lift, dug
    Y0, Y1 = 150.8, 330.8
    for st, m, t in (('felt', 'c', -53.5), ('felt', 'a', -66.0), ('plate', 'a', -77.5)): shell(st, m, LC(t, 22.0), Y0)
    for st, m, t in (('plate', 'c', -19.5), ('lift', 'a', -33.0)): shell(st, m, LC(t, 50.6), Y1)
    # round the finished end: barriers across, a gate, a way through on foot
    p, y = by(k, done + .6, 0); stand('heras_gate', p, y + 180); [stand('water_r' if i % 2 else 'water_w', by(k, done - 1.2, o)[0], y + R.uniform(-3, 3)) for i, o in enumerate((-2.0, .2))]; [stand('cone', by(k, done - 2.6 + R.random() * .5, o)[0], R.uniform(0, 90)) for o in (-2.4, -.8, .9, 2.3)]; p, y = by(k, done - 1.0, 3.75); stand('sign_walk', p, y + 180); p, y = by(k, done + .6, 4.2); stand('heras_sign', p, y); p, y = by(k, done + .6, -4.2); stand('heras_sign', p, y + 180)
    # fencing round the working part: along the canal, round the end, back behind the houses on the other side
    row(['heras', 'heras', 'heras_net', 'heras'], LC(-45.5, 15.6), LC(-91, 15.6), seed=3, jitter=1.2); row(['heras', 'heras_net'], LC(-97.5, 17), LC(-97.5, 44.5), seed=4, jitter=1.2); row(['heras', 'heras_sign', 'heras', 'heras_net', 'heras'], LC(-96, 45.2), LC(-43, 56.6), seed=5, jitter=1.0); row(['heras', 'heras_net'], LC(-42.5, 57.0), LC(-11.5, 57.0), seed=6, jitter=.8); row(['heras', 'heras_sign'], LC(-11, 56.5), LC(-11, 42.5), seed=7)
    # the yard opposite: what's been delivered, in rows, off the road
    for id, t, o, y in (('bricks', -43, 45.5, 0), ('blocks', -48.5, 45.4, 2), ('trusses', -55.5, 46.0, 88), ('tiles', -62, 45.0, -2), ('windows', -66, 45.2, 180), ('insulation', -70, 44.8, 3), ('pipes', -77, 44.4, 0), ('kerbs', -83, 44.0, 4), ('rings', -87.5, 43.6, 10)): stand(id, LC(t, o), Y1 + y + R.uniform(-2, 2))
    for id, t, o, y in (('bricks2', -60.0, 31.2, 90), ('bulkbags', -71.5, 31.0, 0), ('joists', -83.5, 27.0, 8), ('scafrack', -87, 20.5, 90), ('barrow', -59.5, 33.2, 40), ('mixer', -72.0, 28.6, 200), ('sandheap', -47.2, 31.0, 30), ('lintels', -26.3, 45.0, 92), ('netty', -90.5, 29.5, 90), ('skip', -26.5, 47.5, 92), ('spoil2', -84.5, 21.5, 20)): (stand(id, LC(t, o), Y0 + y) if id not in ('spoil2', 'scafrack') else stand(id, LC(t - 1.5, o), Y0 + y))
    stand('telehandler', LC(-65.0, 37.2), 240.8 + 4, -.115); stand('dumper', LC(-80, 38.4), 60.8 + 185, -.115); stand('roller', LC(-40.0, 38.2), 240.8, -.085)
    for s in (): [out('surf', 'mud', 0, P_(by(k, s, o)[0], by(k, s + 3, o)[0], by(k, s + 3, o + sd * .5)[0], by(k, s, o + sd * .5)[0])) for sd in (1, -1) for o in (sd * (h - .06),)]
    for i, t in enumerate((-50, -62, -74, -86)): stand('manhole', LC(t, 37.6 if i % 2 else 36.6), 60.8 + 3 * i, .0 - .12); stand('gully', LC(t + 4, 34.6), 60.8, -.12); stand('gully', LC(t + 4, 39.4), 60.8, -.12)
    for id, t, o in (('mark1', -47, 35.8), ('mark4', -56, 38.6), ('mark3', -62, 37.0), ('mark2', -69, 35.4), ('mark5', -79, 38.3)): stand(id, LC(t, o), Y0 + R.uniform(-20, 20), -.108, 1.3)
    [stand('stub', LC(t, 42.1), Y1) for t in (-52, -78)]; [stand('ducts', LC(t, 32.0), Y0) for t in (-49, -60.5, -72.5)]; [stand('cone', LC(t, o), R.uniform(0, 90), -.12 if 34.3 < o < 39.7 else 0) for t, o in ((-51, 37.0), (-49.2, 36.5), (-61.2, 36.2), (-63.0, 36.9), (-73.0, 36.0), (-85.0, 37.0))]; stand('cone_down', LC(-76.4, 35.2), 70, -.12); [stand('barrier', LC(-86 + 2.05 * i, 34.9), Y0 + R.uniform(-4, 4), -.12) for i in range(3)]; stand('sign_heid', LC(-46.8, 32.3), Y0 + 90); stand('plank', LC(0, 0), 0) if False else None
    for t, o, w_ in ((-26.3, 50, 1.9),): a, b = LC(t, 31.8 if o < 37 else 42), LC(t, 15.8 if o < 37 else 56); out('surf', 'ruts', 1, P_(LC(t - w_ / 2, 31.8 if o < 37 else 42.2), LC(t + w_ / 2, 31.8 if o < 37 else 42.2), LC(t + w_ / 2, 16.5 if o < 37 else 56), LC(t - w_ / 2, 16.5 if o < 37 else 56)))
    for a, b in ((-92, -84), (-84, -76), (-76, -68), (-68, -60), (-60, -52), (-52, -44)): out('surf', 'type1', 0, P_(LC(a, 41.7), LC(b, 41.7), LC(b, 47.2), LC(a, 47.2)))
    # signs for who lives there and who might
    for i, s_ in enumerate((36.0, 49.0, 59.0, 67.5, 77.5)): p, y = by(k, s_, -(h + .55)); stand('plot_sold' if i % 2 == 0 else 'plot_sale', p, y + 90 + 180)
    # ---- Puddler Close: the next one, only stone so far
    q = bend([(1068.5, 700), (1070, 664), (1085, 618)], 12); ql = LineString(q).length; hq = street('Puddler Close', 'Close', q, sign=False, lamp=-1); OUT = [o for o in OUT if not (o.startswith('lamp') and float(o.split(' | ')[1].split(',')[0]) > 1062)]; OUT = [o for o in OUT if not (o.startswith('flat') and float(o.split(' | ')[2].split(',')[0]) > 1062)]; out('raw', 'Puddler Close', 2, 0)
    for st, m, s_, sd in (('lift', 'c', 52.5, 1), ('dig', 'a', 66.5, 1), ('dig', 'c', 80.5, 1)): p, y = by(q, s_, sd * (hq + 4.4 + 4.6)); shell(st, m, p, y + 90 if sd > 0 else y - 90)
    return k, q, h, hq, R
def compound(k, q, h, hq, R):
    # ---- the way in: the board, flags, printed hoarding along the front
    stand('monolith', (1046.0, 690.8), 28); stand('hoard_b', (1051.6, 693.2), 0); stand('hoard_a', (1058.95, 693.2), 0); [stand('flag' if i % 2 == 0 else 'flag2', p, -70 + R.uniform(-12, 12)) for i, p in enumerate(((1048.3, 694.0), (1055.25, 694.0), (1062.7, 694.0), (1030.4, 699.4), (1024.6, 689.6)))]; stand('salesboard', (1027.0, 695.6), 61); stand('safety', (1065.3 - .9, 690.6), 90); stand('sign_deliver', (1073.6, 693.2), 0); stand('roadworks', (1084, 695.3), 90); stand('roadworks', (1052, 704.9), 90); stand('sign_ten', (1073.6, 688.0), 0)
    # ---- the yard behind it
    for id, p, y in (('offices', (1054.2, 689.2), 180), ('store', (1061.6, 675.0), 90), ('store2', (1058.6, 674.6), 91), ('cabin', (1046.6, 672.0), 0), ('netty', (1047.3, 687.2), 180), ('netty', (1045.9, 687.0), 183), ('generator', (1061.4, 688.9), 180), ('silo', (1054.6, 672.4), 0), ('light_tower', (1040.0, 680.4), 20), ('bowser', (1061.3, 681.8), 95), ('skip', (1042.6, 676.6), 75), ('skip_empty', (1038.4, 673.0), 62), ('drum', (1051.4, 675.0), 30), ('rebar', (1049.5, 678.6), 4), ('barrow', (1052.4, 677.4), 120)): stand(id, p, y)
    [out('car', n2(p), f'{y:.1f}', R.randrange(997), f) for p, y, f in (((1048.0, 682.6), 182, 3), ((1051.0, 682.4), 179, 1), ((1054.2, 682.5), 1, 3), ((1057.0, 682.3), 181, 1))]; out('surf', 'type1', 0, P_((1036.5, 670), (1064.1, 670), (1064.1, 693.8), (1043.2, 693.8)))
    row(['heras', 'heras_net'], (1064.0, 682.6), (1064.0, 669.2), seed=8); stand('heras_gate', (1064.0, 685.4), 90); row(['heras', 'heras', 'heras_net'], (1063.6, 669.0), (1035.6, 669.0), seed=9); p0, p1 = by(k, 26.5, h + .5)[0], by(k, 10.5, h + .5)[0]; row(['heras_net', 'heras_sign', 'heras'], p0, p1, seed=10)
    # ---- Puddler Close: machines, heaps, what's gone in the ground
    f = lambda s_, o: by(q, s_, o); p, y = f(66, -9.5); stand('digger', f(71, -10.5)[0], f(71, 0)[1] + 60); stand('wheelwash', f(16, 0)[0], f(16, 0)[1] + 90, -.10); stand('topsoil', (1099, 634), 20); stand('spoil', (1071.5, 606.0), 12); stand('spoil2', f(58, -8.6)[0], 40); stand('stoneheap', f(44.5, 11.5)[0], 15); stand('pipes', f(42, -6.2)[0], f(42, 0)[1] + 90); stand('rings', f(50, -6.6)[0], 30); stand('dumper', f(50, -.6)[0], f(50, 0)[1] + 180, -.10); stand('blocks', f(44.5, 6.6)[0], f(44, 0)[1] + 90); stand('bricks2', f(60.0, 6.0)[0], f(60, 0)[1] + 92); stand('kerbs', f(36, 5.6)[0], f(36, 0)[1] + 90); stand('kerbs', f(32.5, 5.6)[0], f(32, 0)[1] + 88)
    for s_ in (30, 48, 64): stand('manhole', f(s_, .6)[0], f(s_, 0)[1], -.11); 
    for id, s_, o in (('mark3', 38, .5), ('mark1', 55, -1.0), ('mark2', 61, 1.0), ('mark5', 73, .2)): stand(id, f(s_, o)[0], f(s_, 0)[1] + R.uniform(-30, 30), -.108, 1.3)
    for i in range(7): stand('barrier', f(53 + 2.05 * i, -4.9)[0], f(53 + 2.05 * i, 0)[1] - 90 + R.uniform(-3, 3))
    for i in range(6): stand('barrier', f(56 + 2.05 * i, -11.5)[0], f(56 + 2.05 * i, 0)[1] + 90 + R.uniform(-4, 4)) if i < 2 else None
    [stand('cone', f(s_, o)[0], R.uniform(0, 90), -.12) for s_, o in ((5.5, -2.0), (5.8, 1.9), (24, 2.0), (49, 2.0), (52, 2.1))]; [stand('ducts', f(s_, 4.6)[0], f(s_, 0)[1] + 90) for s_ in (59.5, 73.5)]; stand('heras_gate', f(8.5, 0)[0], f(8.5, 0)[1] + 180, -.10)
    row(['heras', 'heras_sign', 'heras'], (1064.9, 668.4), (1064.9, 633.5), seed=11, flip=True, jitter=1); row(['heras', 'heras_net', 'heras'], (1064.6, 632), (1060.6, 600.5), seed=12, jitter=1); row(['heras', 'heras', 'heras_net'], (1061.6, 599.4), (1083.5, 597.4), seed=13, jitter=1); row(['heras', 'heras_net', 'heras'], (1084.6, 598.2), (1107.5, 615.5), seed=14, jitter=1); row(['heras', 'heras', 'heras_net'], (1108.2, 617), (1099.5, 657.4), seed=15, jitter=1); row(['heras', 'heras_net'], (1098.4, 658.6), (1077.6, 659.4), seed=16, jitter=1); row(['heras', 'heras'], (1077.2, 660.5), (1074.9, 692), seed=17)
def ends():
    """where the main roads leave the map: each one shut, for its own reason, with the work going on behind the fence"""
    for key, road, far in (('hsw', 'High Street West', (-1500, -108)), ('cw', 'Coast Road', (-1500, 770)), ('ce', 'Coast Road', (1420, 790)), ('tp', 'Saltmere Turnpike', (1420, -145)), ('by', 'Brack Bypass', (1288, -640))):
        st = min((t for t in d.streets if t.name == road and len(t.pts) > 1), key=lambda t: min(dist(t.pts[0], far), dist(t.pts[-1], far))); pts = [tuple(p) for p in st.pts]; pts = pts if dist(pts[0], far) < dist(pts[-1], far) else pts[::-1]; R = random.Random(sum(map(ord, key))); hw = st.w / 2; full = hw + st.fw; print('  end', key, road, 'from', [round(v) for v in pts[0]], 'width', st.w, '+', st.fw)
        W_ = lambda s, o: at(pts, s)[0] and by(pts, s, o)[0]; yaw = lambda s=6: by(pts, s, 0)[1]; lo = -.115
        S = lambda id, s, o, y=0, up=None: stand(id, W_(s, o), yaw(s) + y, (lo if abs(o) < hw - .1 else 0) if up is None else up)
        global OUT; L_ = 34 if key != 'by' else 30
        CUTS.append([W_(0.1, hw - .02), W_(L_, hw - .02), W_(L_, -hw + .02), W_(.1, -hw + .02)])
        n = int(2 * full / 3.5); [S('heras_net' if i % 2 else 'heras', 1.0, -full + (i + .5) * 2 * full / n, R.uniform(-.8, .8), 0 if abs(-full + (i + .5) * 2 * full / n) > hw else lo) for i in range(n)]
        m = int(st.w / 2.05); [S('water_r' if i % 2 else 'water_w', 2.5, (i - (m - 1) / 2) * 2.05, R.uniform(-3, 3)) for i in range(m)]
        # the front of it, as drivers meet it
        m = int((st.w + .2) / 2.05); [S('barrier', 20, (i - (m - 1) / 2) * 2.05, R.uniform(-3, 3)) for i in range(m)]; S('sign_closed', 21.2, .9, R.uniform(-4, 4)); S('sign_divert', 21.5, -1.5, R.uniform(-6, 6)); S('board_' + key, 22.0, hw + st.fw - 1.15, -6, 0); S('roadworks', 46, hw + .55, 0, 0); S('sign_ahead', 38, hw + .75, 3, 0); [S('cone', 22.5 + 1.6 * i, hw - .5 - .95 * (5 - i) * .55, R.uniform(0, 90)) for i in range(6)]
        # and what they're at
        X = lambda *q: [S(*t) for t in q]
        if key == 'hsw': X(('digger', 11.0, -1.3, 180 - 12), ('shoring', 6.2, .5, 90), ('pipes', 14.0, 2.2, 90), ('generator', 17.2, -2.2, 90), ('barrow', 16.6, .9, 30), ('drum', 9.0, 2.7, 10), ('light_tower', 4.6, -2.7, 20))
        if key == 'cw': lay(pts, 3.0, 17.5, st.w - .15, 'binder', 8); X(('roller', 8.5, 1.2, 180), ('dumper', 13.6, -1.5, 4), ('stoneheap', 5.0, -1.9, 40), ('light_tower', 17.6, 2.6, 200), ('cone', 11, 2.9, 10), ('cone', 14, 2.9, 60))
        if key == 'ce': X(('digger', 11.0, 1.3, 180 + 10), ('shoring', 6.2, -.6, 92), ('rings', 14.8, -2.2, 20), ('bowser', 17.2, 1.8, 92), ('spoil2', 16.9, -1.2, 60))
        if key == 'tp': lay(pts, 3.0, 12.0, st.w - .15, 'type1', 8); X(('telehandler', 13.0, 1.6, 184), ('kerbs', 7.0, -2.2, 90), ('kerbs', 9.6, -2.2, 88), ('bulkbags', 15.6, -2.0, 90), ('roller', 6.6, 1.0, 0), ('generator', 17.4, -1.6, 92))
        if key == 'by': [stand('heras_net' if i % 3 == 1 else 'heras', W_(2.7 + 3.5 * i, sd * (full - .12)), yaw(3) + (90 if sd > 0 else -90), 0) for sd in (1, -1) for i in range(14)]
        if key == 'by': X(('rebar', 7.0, -1.9, 90), ('scafrack', 11.5, 2.0, 92), ('generator', 16.0, -2.2, 90), ('light_tower', 5.0, 2.4, 160), ('drum', 13.2, -2.0, 0), ('netty', 16.6, 2.3, 180), ('lintels', 9.4, -1.9, 90))
def otter():
    """Otter Bank: a private road on past the dead end of Lock Road, under the trees by the canal. Six big houses, a pillar each side of the way in."""
    k = bend([(410, 225), (402.5, 258), (416, 290), (440, 309), (466, 333)], 16); h = street('Otter Bank', 'Lane', k, lamp=1); print('Otter Bank', round(LineString(k).length), 'm')
    plots('Otter Bank', k, 1, [('gap', 34, 0), ('fine.b', 21, 16)], 'fine', 20, 2, 2, h); plots('Otter Bank', k, -1, [('gap', 74, 0), ('fine.c', 20, 9), ('gap', 1, 0), ('fine.a', 25, 14)], 'fine', 0, 1, 2, h)
    AREA.append(('dene', 1, (399, 212), (421, 212), (423, 230), (414, 236), (399, 236)))
    for sd in (1, -1): p, y = by(k, 11.5, sd * (h + .42)); stand('pillar' if sd > 0 else 'pillar2', p, y + 180)
def village():
    """Nether Brack: a lane off the Coast Road, a green with a chapel looking over it, a pub, and a farm at the bottom end"""
    k = bend([(-1350, 781.5), (-1351, 742), (-1357, 700), (-1352, 655), (-1354, 622)], 14); h = street('Front Lane', 'Lane', k, lamp=1); g = bend([(-1352.6, 733.5), (-1322, 737), (-1306, 735)], 10); hg = street('Green Row', 'Lane', g, lamp=-1); print('Nether Brack', round(LineString(k).length), round(LineString(g).length))
    plots('Front Lane', k, -1, [('gap', 13, 0), ('vill.a', 10.5, 12), ('vill.a', 11, 14), ('gap', 2.5, 0), ('vill.b', 17, 15), ('gap', 1, 0), ('vill.a', 10, 12), ('vill.c', 19, 13), ('vill.a', 11, 14), ('gap', 1.5, 0), ('vill.a', 10.5, 10), ('gap', 3, 0), ('vill.b', 16, 16), ('gap', 4, 0), ('vill.c', 20, 15)], 'vill', 0, 1, 2, h)
    plots('Green Row', g, 1, [('gap', 7, 0), ('vill.a', 10.5, 9), ('vill.a', 10.5, 9), ('vill.a', 11, 9)], 'vill', 0, 1, 2, hg)
    plots('Front Lane', k, 1, [('gap', 90, 0), ('vill.a', 11, 13), ('gap', 3, 0), ('vill.b', 16, 16), ('gap', 6, 0), ('vill.c', 20, 18)], 'vill', 0, 2, 2, h)
    AREA.append(('common', 1, (-1384, 771), (-1300, 776), (-1299, 690), (-1297, 608), (-1384, 606)))
    CUTS.append([(-1384, 768), (-1301, 772), (-1299, 690), (-1299, 606), (-1384, 606)])
    # the chapel, across the green from the lane
    c, yaw = (-1306.5, 707.5), 270.0; f, r_ = fr(yaw); Q = lambda x, z: (c[0] + r_[0] * x + f[0] * z, c[1] + r_[1] * x + f[1] * z); q = [Q(-9.5, 17), Q(9.5, 17), Q(9.5, -14.5), Q(-9.5, -14.5)]; mine.append(Polygon(q)); out('plot', 'Green Row', 0, 'civic', 'church.chapel', 0, 2, n2(c), f'{yaw:.2f}', '5.10', 771, 0x50000000 + 900, P_(*q)); out('surf', 'grass', 0, P_(*q)); out('surf', 'flags', 1, P_(Q(-1.1, 17), Q(1.1, 17), Q(1.1, 11.8), Q(-1.1, 11.8)))
    for a, b in ((Q(-9.5, 17), Q(-1.1, 17)), (Q(1.1, 17), Q(9.5, 17)), (Q(-9.5, 17), Q(-9.5, -14.5)), (Q(9.5, 17), Q(9.5, -14.5)), (Q(-9.5, -14.5), Q(9.5, -14.5))): out('bound', 'stone', 1.1, n2(a), n2(b))
    # the green: mown, a path to the chapel, trees, benches, the cross
    G = [(-1351.5, 729.2), (-1324, 732.0), (-1324, 697.5), (-1353.2, 697.5)]; mine.append(Polygon(G)); out('surf', 'grass', 0, P_(*G)); out('surf', 'flags', 1, P_((-1352.6, 708.5), (-1323.4, 708.5), (-1323.4, 706.7), (-1352.9, 706.7))); stand('cross', (-1338.5, 714.5), 270)
    for m, x, z, y, s_ in (('ntoak1', -1331, 724, 40, .95), ('ntlime1', -1345.5, 722.5, 200, .8), ('ntbirch1', -1329.5, 701.5, 10, .9), ('made.pot.rose', -1340.4, 713.0, 0, 1), ('made.pot.lavender', -1336.6, 713.0, 0, 1), ('made.trough', -1349.2, 711.0, 90, 1), ('m7t9zavy', -1343.5, 701.5, 20, 1), ('m7t9zavy', -1337.5, 702.3, 75, 1)): out('item', m, f'{x:.2f},{z:.2f}', f'{y}', f'{s_:.2f}')
    # the third house down the lane is the pub
    pub = [o.split(' | ') for o in OUT if o.startswith('plot | Front Lane') and '| vill.b |' in o][0]; c = tuple(float(v) for v in pub[7].split(',')); yaw = float(pub[8]); f, r_ = fr(yaw); sl = d.sizes['vill.b'][2] / 2; stand('pub_board', (c[0] + f[0] * (sl + .04), c[1] + f[1] * (sl + .04)), yaw, 2.80); stand('inn_sign', (c[0] + f[0] * (sl + 3.4) + r_[0] * 5.2, c[1] + f[1] * (sl + 3.4) + r_[1] * 5.2), yaw + 90)
    [out('item', 'm7t9zavy', n2((c[0] + f[0] * (sl + 2.0) + r_[0] * x, c[1] + f[1] * (sl + 2.0) + r_[1] * x)), f'{yaw + 90 + x * 4:.0f}', '1.00') for x in (-3.9, 2.6)]
    # It's a real pub now (1 January): pub.d, which brings its own boards, lamps and benches. So no beds under its windows and none of the above.
    near = lambda o: any(o.startswith(k) for k in ('stand | pub_board', 'stand | inn_sign', 'item | m7t9zavy', 'item | made.pot')) or o.startswith('surf | soil'); at_ = lambda o: tuple(float(v) for v in re.search(r'(-?[\d.]+),(-?[\d.]+)', o).groups())
    OUT[:] = [o.replace('| vill.b |', '| pub.d |') if o.startswith('plot | Front Lane') else o for o in OUT if not (near(o) and math.dist(at_(o), c) < 11)]
CUTS = []; AREA = []
def depot(): [stand('buffer', (-1398.0, -386.5 + o), 90, .30) for o in (1.9, -1.9)]
SITE = [[LC(30, 14.2), LC(-98.5, 14.2), LC(-98.5, 45.8), LC(-43, 57.5), LC(-10.5, 57.5), LC(-9, 42), (1019, 668.5), (1064.5, 668.3), (1064.3, 632), (1060, 600), (1084, 596.6), (1109, 615), (1100, 659), (1078.3, 660.4), (1075.6, 694.1), (1043.6, 694.3), (1037.5, 695.2)]]
if __name__ == '__main__':
    out_ = estate(); compound(*out_); ends(); otter(); village(); depot()
    u = unary_union([m.buffer(.6) for m in mine]); S_ = Polygon(SITE[0]).buffer(0); roads_ = unary_union([LineString(s.pts).buffer(s.w / 2 + s.fw + .1) for s in d.streets if len(s.pts) > 1]); S_ = S_.difference(roads_).difference(unary_union([Polygon(p.q).buffer(0) for p in d.plots])); S_ = max(S_.geoms, key=lambda g: g.area) if S_.geom_type == 'MultiPolygon' else S_; print('the site', round(S_.area), 'square metres; in the way:', NOT)
    A = u.union(S_); A = [A] if A.geom_type == 'Polygon' else list(A.geoms); first = [o for o in OUT if o.startswith('stuff')]; rest = [o for o in OUT if not o.startswith('stuff')]; ring = lambda g: P_(*list(g.exterior.simplify(.3).coords)[:-1]); head = first + [' | '.join(['clear', ring(g)]) for g in A] + [' | '.join(['clear', P_(*q)]) for q in CUTS] + [' | '.join(['land', a[0], str(a[1]), P_(*a[2:])]) for a in AREA] + [' | '.join(['land', 'site', '0', ring(S_)])]
    gone = unary_union([Polygon([tuple(float(v) for v in q.split(',')) for q in o.split(' | ')[12].split()]) for o in rest if o.startswith('plot')]); G_ = [gone] if gone.geom_type == 'Polygon' else list(gone.geoms); head += [' | '.join(['land', 'none', '0', ring(b_)]) for g in G_ for b_ in (lambda m: [m] if m.geom_type == 'Polygon' else list(m.geoms))(g.buffer(-.9))] + ['land | green | 1 | 1030.5,698.5 1039,703.2 1047,704.5 1047,708.5 1033,708.5']
    open(W + 'homesteads.txt', 'w').write('# New streets and homes, and the site at the end of one. Made by Tools/Town/homes.py (change it there); read by Town/Homesteads.cs and Tools/Town/plan.py.\n# stuff | new surfaces | new kinds of land; clear and land | the ground; street | name | class | wide | pavement | mph | how it ends | its line; raw | street | 1 first coat, 2 stone | metres finished\n# plot | street | left | sort | model | half | number | house | way it faces | set back | seed | row | corners; stand | Resources/Plant | where | way it faces | up | size; the rest as in town.bytes\n' + '\n'.join(head + rest) + '\n'); print(len(rest), 'lines', len([1 for o in rest if o.startswith('stand')]), 'things standing')
