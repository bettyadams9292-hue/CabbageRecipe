"""The ground round each pub (Leeko, 1 January 2027, 14:14: "we can't just have a pub sat by itself on a plot of land as it just looks placed"): a beer garden with something to sit at, smoke under and look at, the keg yard, a
strip of its own out the front, somewhere to leave a car, and planting that's been there years. Every pub's is worked out from the room there really is round it, so no two are alike.
python3 Tools/Town/pubgrounds.py -> Resources/World/grounds.txt, in homesteads.txt's words (read by Town/Homesteads.cs and plan.py). What stands in them: Tools/Vehicles/workshop/beergarden.py and the town's own planting."""
import math, os, random, re, struct, sys
H_ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H_); import plan
from shapely.geometry import Polygon, LineString, Point, box
from shapely.strtree import STRtree
from shapely.ops import unary_union
R_ = os.path.join(H_, '../../Assets/HardGraft/Resources/'); W = R_ + 'World/'; d = plan.Plan(grounds=False); fr, dist = plan.fr, plan.dist; n2 = lambda p: f'{p[0]:.2f},{p[1]:.2f}'; P_ = lambda *q: ' '.join(n2(p) for p in q); OUT = []
def out(*f): OUT.append(' | '.join(str(x) for x in f))
SHRUB = ['ns126', 'ns127', 'ns128', 'ns129', 'ns131', 'ns132', 'lfdzx988', 'ns126', 'ns127']; TREE = ['ntbirch1', 'ntrowan1', 'nthawthorn1', 'ntplum1', 'ntbirch2']
#        ground of the garden, its second ground, what's round it and how high, out the front, parasols, tables and chairs, gate
STYLE = {'a': (['setts', 'flags'], 'flags', [('wall', 1.5)], ['setts', 'flags'], ['r', 'g'], 'ab', 'en1eynqt'), 'b': (['patio', 'flags'], 'grass', [('hedge', 1.4), ('wall', 1.2)], ['patio', 'block'], ['g', 'c'], 'bc', 'kzxy3mgg'),
         'c': (['concrete', 'block'], 'grass', [('fence', 1.5), ('wall', 1.3)], ['concrete', 'flags'], ['r', 'c'], 'ca', 'en1eynqt'), 'd': (['gravel', 'flags'], 'grass', [('stone', 1.1)], ['flags', 'setts'], ['c', 'g'], 'cb', 'kzxy3mgg'), 'e': (['block', 'patio'], 'flags', [('wall', 1.7)], ['block', 'flags'], ['c', 'r'], 'ba', 'en1eynqt')}
SORT = dict(a='a', f='a', g='a', h='a', b='b', l='b', c='c', i='c', k='c', d='d', e='e', j='e')
# ---- what's in the way
pubs = [p for p in d.plots if d.models[p.model].startswith('pub.')] if isinstance(d.plots[0].model, int) else [p for p in d.plots if str(p.model).startswith('pub.')]
name = lambda p: d.models[p.model] if isinstance(p.model, int) else p.model
roads = [LineString(s.pts).buffer(s.w / 2 + s.fw + .15, cap_style=2) for s in d.streets if len(s.pts) > 1] + [Point(n.p).buffer(9.3) for n in d.nodes if n.kind == 1]; water = [LineString(l).buffer(r) for l, r in ((d.canal, 13), (d.burn, 8), (d.rail, 9)) if len(l) > 1]
line = []
for l in open(W + 'netro.txt'):
    f = l.split()
    try: q = [float(v) for v in f[:4]]
    except ValueError: continue
    if len(q) >= 3: line.append(Point(q[0], q[2]).buffer(9))
mine = {id(p) for p in pubs}; ALL = [Polygon(p.q).buffer(0) for p in d.plots if id(p) not in mine] + [Polygon(d.foot(p)).buffer(.4) for p in d.plots if id(p) not in mine] + roads + water + line + [LineString([b.a, b.b]).buffer(.25) for b in d.bounds if b.a[0] < 9e4 and dist(b.a, b.b) > .1]
tree = STRtree(ALL); done = [Polygon(d.foot(p)) for p in pubs]
def free(q, me=None):
    g = Polygon(q).buffer(-.05); x0, y0, x1, y1 = g.bounds
    if any(ALL[i].intersection(g).area > .25 for i in tree.query(g)) or any(o is not me and o.intersects(g) for o in done): return False
    return not any(d.kind(x, y) in ('game', 'water', 'rail', 'school', 'cemetery', 'pitch', 'allotments') for x in [x0 + (x1 - x0) * i / 9 for i in range(10)] for y in [y0 + (y1 - y0) * i / 9 for i in range(10)] if g.contains(Point(x, y)))
def ground(p, me):
    id_ = name(p); st = STYLE[SORT[id_[4]]]; rnd = random.Random(f'{p.house[0]:.0f},{p.house[1]:.0f}'); f, r = fr(p.yaw); c = p.house; G = lambda x, z: (c[0] + r[0] * x + f[0] * z, c[1] + r[1] * x + f[1] * z); w, l = d.size(p); hx, hz = w / 2, l / 2; village = p.q and dist(c, (-1364, 735)) < 5
    R = lambda x0, z0, x1, z1: [G(x0, z0), G(x1, z0), G(x1, z1), G(x0, z1)]; area = []; put = []
    surf = lambda m, x0, z0, x1, z1, top=1: out('surf', m, top, P_(*R(x0, z0, x1, z1))); bd = lambda k, h, a, b: out('bound', k, f'{h:.1f}', n2(G(*a)), n2(G(*b))) if math.dist(a, b) > .25 else None; yaw = lambda a=0: f'{(p.yaw + a) % 360:.0f}'
    it = lambda m, x, z, a=0, s=1.: out('item', m, n2(G(x, z)), yaw(a), f'{s:.2f}'); sd = lambda m, x, z, a=0, up=0., s=1.: out('stand', m, n2(G(x, z)), yaw(a), f'{up:.2f}', f'{s:.2f}'); head = len(OUT)
    def room(x, z, a, b):   # will a thing a by b go here with everything else?
        q = (x - a / 2, z - b / 2, x + a / 2, z + b / 2)
        if any(q[0] < o[2] and q[2] > o[0] and q[1] < o[3] and q[3] > o[1] for o in put): return False
        put.append(q); return True
    # how far to the pavement
    gap = 0
    while gap < 12 and free(R(-hx + .5, hz, hx - .5, hz + gap + .5), me): gap += .5
    # a fence or a wall of somebody else's between us and the pavement: opened up where we need to get through
    street = unary_union([roads[i] for i in STRtree(roads).query(Point(G(0, hz + gap)).buffer(12))] or [Point(0, 0)]); reach = lambda x: next((q * .25 for q in range(1, 13) if street.contains(Point(G(x, hz + gap + q * .25)))), None); over = []
    # the garden: whichever side there's most room, up to a good size
    best = None; wide, deep = rnd.choice((14, 12.5, 11, 9.5)), rnd.choice((16, 14, 12, 10.5))
    for side in (1, -1, 0):
        for a in (q for q in (14, 12.5, 11, 9.5, 8, 6.8, 5.6) if q <= wide):
            for b in (q for q in (16, 14, 12, 10.5, 9, 7.5, 6) if q <= deep):
                for push in (0, 1.5, 3, 5):
                    if side: x0, x1, z1 = side * (hx - .1), side * (hx - .1 + a), hz - 1.2 - push; z0 = z1 - b; x0, x1 = min(x0, x1), max(x0, x1)
                    else: x0, x1, z0, z1 = -a / 2, a / 2, -hz - b, -hz + .1
                    if (best is None or a * b * (1 if side else .7) > best[0]) and free(R(x0, z0, x1, z1), me): best = (a * b * (1 if side else .7), side, x0, z0, x1, z1)
    used = []
    if best:
        _, side, x0, z0, x1, z1 = best; used.append(side); done.append(Polygon(R(x0, z0, x1, z1))); area.append((x0 - .3, z0 - .3, x1 + .3, z1 + .3)); g1 = rnd.choice(st[0]); k, h = rnd.choice(st[2]); W_, L_ = x1 - x0, z1 - z0; lawn = st[1] == 'grass' and L_ > 9.5
        cut = z0 + L_ * .42 if lawn else z0; surf(g1, x0, cut, x1, z1); lawn and surf('grass', x0, z0, x1, cut, 0); far = x1 if side >= 0 else x0; near = x0 if side >= 0 else x1; sg = 1 if side >= 0 else -1
        # round it: wall, hedge or fence, and the way in from the front
        gx = near + sg * 1.35
        if side: bd(k, h, (far, z1), (gx + sg * .6, z1)); bd(k, h, (gx - sg * .6, z1), (near, z1)); out('gate', st[6], n2(G(gx, z1)), f'{p.yaw % 360:.1f}', '1.20', h if st[6] != 'kzxy3mgg' else 0); bd(k, h, (far, z0), (far, z1)); bd(k, h, (near, z0), (far, z0)); (z0 < -hz) and bd(k, h, (near, z0), (near, -hz))
        else: bd(k, h, (x0, z0), (x1, z0)); bd(k, h, (x0, z0), (x0, z1)); bd(k, h, (x1, z0), (x1, z1 - 1.5)); out('gate', st[6], n2(G(x1, z1 - .8)), f'{(p.yaw + 90) % 360:.1f}', '1.30', h if st[6] != 'kzxy3mgg' else 0)
        put.append((gx - .9, z1 - 2.0, gx + .9, z1)) if side else put.append((x1 - 2, z1 - 1.8, x1, z1)); put.append((near - .9, z1 - 3.2, near + .9, z1))
        # planting down the far side and along the back: a bed, dug and dressed
        fb = (far - sg * .95, far) if side else (x0, x0 + .95); a_, b_ = min(fb), max(fb); surf('soil', a_ + .05, z0 + .1, b_ - .05, z1 - .4); surf('soil', x0 + .1, z0 + .05, x1 - .1, z0 + .9); put += [(a_, z0, b_, z1), (x0, z0, x1, z0 + .95)]; z = z0 + 1.3
        while z < z1 - .8: it(rnd.choice(SHRUB), (a_ + b_) / 2 + rnd.uniform(-.12, .12), z, rnd.random() * 360, rnd.uniform(.55, 1.0)); z += rnd.uniform(.75, 1.25)
        x = x0 + .8
        while x < x1 - .6: it(rnd.choice(SHRUB), x, z0 + .48 + rnd.uniform(-.1, .1), rnd.random() * 360, rnd.uniform(.55, 1.0)); x += rnd.uniform(.75, 1.25)
        for q in ((far - sg * .9, z0 + .9), (far - sg * .9, z1 - 2.6)) + (((near + sg * 1.4, z0 + .9),) if W_ > 9 else ()): rnd.random() < .85 and it(rnd.choice(TREE), q[0], q[1], rnd.random() * 360, rnd.uniform(.50, .78))
        # what there is to sit at, biggest first, each tried all over till it goes in
        def find(a, b, prefer, m=.25):
            spots = [(x0 + a / 2 + .15 + (W_ - a - .3) * i / 14, z0 + b / 2 + .15 + (L_ - b - .3) * j / 14) for i in range(15) for j in range(15)] if W_ > a + .3 and L_ > b + .3 else []
            for q in sorted(spots, key=prefer):
                if room(q[0], q[1], a + m, b + m): return q
        perg = find(5.1, 3.95, lambda q: -abs(q[0] - near) * .8 + (q[1] - z0) * .6)
        if perg: sd('bg_pergola', perg[0], perg[1], 0); s_ = st[5]; [sd('bg_set_' + rnd.choice(s_), perg[0] + o, perg[1] + rnd.uniform(-.15, .15), rnd.uniform(0, 360)) for o in (-1.05, 1.1)]
        turn = 90 if side > 0 else -90; sm = find(2.0, 3.8, lambda q: abs(q[0] - near) * 2 + abs(q[1] - (z0 + 2.9)) * .5) if side else None
        if sm: sd('bg_smoke', sm[0], sm[1], turn); it('bin.trade', sm[0] + sg * .0, sm[1] + 2.9, turn) if room(sm[0], sm[1] + 2.9, 1.3, 1.4) else None; ab = find(.5, .5, lambda q: abs(q[0] - sm[0] - sg * 1.5) + abs(q[1] - sm[1] - 1.9), .05); ab and sd('bg_ashbin', *ab, rnd.random() * 360)
        else:
            sm = find(3.8, 2.0, lambda q: (q[1] - z0) + abs(q[0] - near) * .3); sm and sd('bg_smoke', sm[0], sm[1], 0)
        n = 0; cols = st[4]
        for i in range(9):
            kind = ('pic', 'pic', 'set', 'pic', 'barrel', 'set', 'pic', 'set', 'pic')[i] if st[5] != 'ba' else ('set', 'set', 'barrel', 'set', 'pic', 'set', 'set', 'barrel', 'set')[i]; a, b = dict(pic=(1.9, 1.75), set=(2.05, 2.05), barrel=(1.7, 1.7))[kind]; ang = 90 * rnd.randrange(2) if kind == 'pic' else 0; q = find(*((b, a) if ang else (a, b)), lambda q: rnd.random(), .42)
            if not q: continue
            n += 1
            if kind == 'pic': it('made.pub.table', q[0], q[1], ang + rnd.uniform(-5, 5)); (rnd.random() < .6) and sd('bg_parasol_' + rnd.choice(cols), q[0], q[1], rnd.random() * 90)
            elif kind == 'set': sd('bg_set_' + rnd.choice(st[5]), q[0], q[1], rnd.random() * 360); (rnd.random() < .5) and sd('bg_parasol_' + rnd.choice(cols), q[0], q[1], rnd.random() * 90)
            else: sd('bg_barrel', q[0], q[1], rnd.random() * 360)
        for what, a in (('bg_heater', .9), ('bg_heater', .9), ('bg_parasol_shut', .7), ('bg_ashbin', .5), ('made.pub.tub', .7), ('made.pub.laurel', .7), ('bg_ashbin', .5)):
            q = find(a, a, lambda q: rnd.random(), .05)
            if q: (it if what.startswith('made') else sd)(what, q[0], q[1], rnd.random() * 360)
        q = find(1.95, .7, lambda q: (z1 - q[1]) + abs(q[0] - far) * .5, .05); q and (sd('bg_trellis', q[0], q[1], 180), [it(rnd.choice(SHRUB), q[0] + o, q[1], rnd.random() * 360, rnd.uniform(.35, .5)) for o in (-.55, .05, .6)])
        # bulbs from post to post, over everybody's heads
        m = (z0 + z1) / 2 + .6; W_ > 6.6 and sd('bg_festoon', (x0 + x1) / 2, m, 0); L_ > 8 and W_ > 6.6 and sd('bg_festoon', (x0 + x1) / 2, m - 2.9, 180)
    # the yard out the back: kegs, crates, the bins
    for a, b in ((7.5, 4), (6, 3.6), (5, 3.2), (4, 2.8)):
        if 0 in used or village: break
        for s in (-1, 1):
            x0, x1 = (-hx + .2, -hx + .2 + a) if s < 0 else (hx - .2 - a, hx - .2); z0, z1 = -hz - b, -hz + .1
            if not free(R(x0, z0, x1, z1), me): continue
            done.append(Polygon(R(x0, z0, x1, z1))); area.append((x0 - .3, z0 - .3, x1 + .3, z1)); surf('concrete', x0, z0, x1, z1); gx = x1 if s < 0 else x0; bd('fence', 1.8, (x0, z0), (x1, z0)); bd('fence', 1.8, (x0 if s < 0 else x1, z0), (x0 if s < 0 else x1, z1)); bd('fence', 1.8, (gx, z0), (gx, z1 - 1.9)); out('gate', 'com85t0r', n2(G(gx, z1 - 1.05)), f'{(p.yaw + 90) % 360:.1f}', '1.50', 1.8)
            e = -s; sd('bg_kegs', (x0 if s < 0 else x1) + e * 1.55, z0 + .85, 0); a > 4.6 and sd('bg_crates', (x0 if s < 0 else x1) + e * 3.75, z0 + .65, rnd.uniform(-8, 8)); it('bin.trade', (x0 if s < 0 else x1) + e * .85, z1 - .75, 180); a > 5.5 and it('made.yard.gas', (x0 if s < 0 else x1) + e * 5.4, z0 + .8, 0); it('bin.green', gx - e * .6, z0 + .6, 0); it('bin.blue', gx - e * 1.25, z0 + .6, 0); used.append('yard'); break
        if 'yard' in used: break
    # somewhere to leave the car, straight in off the road, where there's a side to spare
    for side in (-1, 1):
        if side in used or gap < 1 or village: continue
        for n in (4, 3, 2):
            a = 2.7 * n + .4; x0, x1 = sorted((side * (hx + .9), side * (hx + .9 + a))); z1 = hz + gap - .1; z0 = z1 - 6.2
            to = reach((x0 + x1) / 2)
            if to is None or not free(R(x0, z0, x1, z1), me): continue
            if to > .5: over.append((x0, z1 - .2, x1, z1 + to)); surf('tarmac', x0, z1 - .1, x1, z1 + to)
            done.append(Polygon(R(x0, z0, x1, z1))); area.append((x0 - .9, z0 - .9, x1 + .9, z1 + .2)); surf('tarmac', x0, z0, x1, z1); [surf('line', x0 + .2 + 2.7 * i - .05, z0 + .5, x0 + .2 + 2.7 * i + .05, z0 + 5.2) for i in range(n + 1)]; out('drop', n2(G((x0 + x1) / 2, hz + gap + .1)), f'{a - .4:.1f}')
            [out('car', n2(G(x0 + .2 + 2.7 * (i + .5) + rnd.uniform(-.1, .1), z0 + 2.85 + rnd.uniform(-.2, .25))), yaw(rnd.choice((0, 180)) + rnd.uniform(-2, 2)), rnd.randrange(1000), 1) for i in range(n) if rnd.random() < .62]; e = x1 if side > 0 else x0; bd('hedge' if rnd.random() < .5 else 'knee', 1.1 if False else .9, (x0, z0 - .35), (x1, z0 - .35)); out('lamp', n2(G(e, z0 - .1)), f'{f[0]:.2f},{f[1]:.2f}', 0); [it(rnd.choice(SHRUB), x, z0 - .7, rnd.random() * 360, rnd.uniform(.6, 1)) for x in [x0 + .5 + 1.1 * i for i in range(int(a / 1.1))]]; used.append(side); break
    # out the front: its own paving as far as the pavement, something to lean on, planting at either end
    if gap >= 1.5 and not village:
        g3 = rnd.choice(st[3]); z0, z1 = hz - 2.2, hz + gap; surf(g3, -hx - .4, z0, hx + .4, z1); to = reach(0); to and to > .5 and (over.append((-hx - .4, z1 - .2, hx + .4, z1 + to)), surf(g3, -hx - .4, z1 - .1, hx + .4, z1 + to)); area.append((-hx - .6, z0, hx + .6, z1)); dx = dict(a=-1.65, g=-1.65, f=1.65, h=1.65, c=-.4, i=-.4, k=-.4, d=-.4).get(id_[4], 0)
        for s in (1, -1):
            x = s * (hx - .5)
            if gap >= 2.5: bd('dwarf' if SORT[id_[4]] in 'ac' else 'hedge' if SORT[id_[4]] in 'bd' else 'rail', .6 if SORT[id_[4]] in 'ac' else .9, (s * (hx + .3), z0 + 1.6), (s * (hx + .3), z1 - .3)); surf('soil', min(x - s * .1, x + s * .7), z0 + 1.7, max(x - s * .1, x + s * .7), z1 - .5); [it(rnd.choice(SHRUB), x + s * .3, z, rnd.random() * 360, rnd.uniform(.5, .85)) for z in [z0 + 2.1 + .85 * i for i in range(int((z1 - z0 - 2.4) / .85))]]
        spots = [x for x in (-hx + 1.7, -hx + 3.9, hx - 1.7, hx - 3.9) if abs(x - dx) > 1.9]; rnd.shuffle(spots); kit = ['barrel', 'bench', 'trough', 'cycles']; rnd.shuffle(kit)
        for x, what in zip(spots, kit if gap >= 2.5 else ['trough', 'cycles', 'trough']):
            z = hz + gap - .75 if what in ('trough', 'cycles') else hz + min(gap - 1.1, 1.0)
            if what == 'barrel': gap >= 3 and sd('bg_barrel', x, z, rnd.random() * 360)
            elif what == 'bench': gap >= 2.6 and it('made.pub.table', x, z, 0)
            else: it('made.' + what, x, z, 0 if what == 'trough' else 90)
        sd('bg_ashbin', dx + rnd.choice((-1, 1)) * 1.5, hz + .15, 0)
    # the ground it takes: nothing wild left on it, and no old car park lines
    lot = unary_union([Polygon(R(*a)) for a in area] + [Polygon(R(-hx - 1.2, -hz - 1.2, hx + 1.2, hz + max(gap, .5)))]).buffer(.35, join_style=2).simplify(.2); lot = max(lot.geoms, key=lambda g: g.area) if lot.geom_type != 'Polygon' else lot; q = P_(*list(lot.exterior.coords)[:-1]); here = [f'clear | {P_(*R(*o))}' for o in over] + [f'clear | {q}', f'strip | {q}'] + ([f'land | green | 0 | {q}'] if d.kind(*G(0, hz + .5)) in ('green', 'field', 'common', 'verge', 'gap', 'none', 'park', 'canalside', 'riverside', 'railside') else [])
    OUT[head:head] = here; print(f'{id_} {c[0]:.0f},{c[1]:.0f}', 'front', gap, 'garden', best and (best[1], round(best[4] - best[2], 1), round(best[5] - best[3], 1)), 'also', used[1:], len(OUT) - head)
if __name__ == '__main__':
    for p in sorted(pubs, key=lambda p: p.house): ground(p, next(o for o in done if o.contains(Point(p.house)) or o.distance(Point(p.house)) < .1))
    open(W + 'grounds.txt', 'w').write("# What's round the pubs. Made by Tools/Town/pubgrounds.py (change it there); read after homesteads.txt, in the same words; strip | the ground painted lines are taken off.\n" + '\n'.join(OUT) + '\n'); print(len(OUT), 'things')
