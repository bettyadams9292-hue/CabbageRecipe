"""Does the layout make sense? One list of findings, each: (kind, severity 1-3, x, z, words). Used by layout.py."""
import math, collections
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
from shapely.geometry import Polygon, LineString, Point, box
from shapely.strtree import STRtree
from plan import dist, segd, lerp, fr, rect, AWAY, HEADR, BIG
C = 0.25   # metres to a square
LOOSE = ('goal', 'grave')
BLOCKS = ('dkktgfjd', 'eiq97w2s', 'xxjwcyov', 'rl5wrk3s')
def poly(q): p = Polygon(q); return p if p.is_valid else p.buffer(0)

class World:
    """The plan as shapes and as a fine grid of where you can and can't go."""
    def __init__(w, d):
        w.d = d; W, H = int(d.gw / C), int(d.gh / C); w.W, w.H = W, H; w.T = lambda p: ((p[0] - d.gx) / C, (p[1] - d.gz) / C)
        T = w.T; new = lambda: Image.new('L', (W, H), 0)
        w.on = [p for p in d.plots if p.house[0] < AWAY - 9]; w.homes = [p for p in w.on if p.half != 2]; w.feet = [poly(d.foot(p)) for p in w.homes]; w.ftree = STRtree(w.feet)
        # A pair stands on two plots: its own ground is both.
        w.own = {}; 
        for p in w.on: w.own[p.id] = poly(p.q)
        w.ground = [w.own[p.id].union(w.own[p.id + 1]).buffer(.05) if p.half == 1 and p.id + 1 in w.own else w.own[p.id] for p in w.homes]
        w.plotlist = [w.own[p.id] for p in w.on]; w.ptree = STRtree(w.plotlist)
        cars = [s for s in d.streets if s.cls not in ('Footpath', 'BackLane')]; w.road = {s.id: LineString(s.pts) for s in d.streets}
        wall = new(); D = ImageDraw.Draw(wall)
        for b in d.bounds:
            if b.a[0] < AWAY - 9 and d.boundKinds[b.kind] not in LOOSE and dist(b.a, b.b) > .05: D.line([T(b.a), T(b.b)], fill=1, width=1)
        for g in d.gates:
            if g.w > .1: f, r = fr(g.yaw); a = max(.1, g.w / 2 - .12); D.line([T((g.p[0] - r[0] * a, g.p[1] - r[1] * a)), T((g.p[0] + r[0] * a, g.p[1] + r[1] * a))], fill=0, width=3)
        w.wall = np.array(wall, bool); w.wall |= np.roll(w.wall, 1, 0)   # no slipping through on the slant
        for g in d.gates:   # and the roll mustn't shut a gate
            if g.w > .1: x, y = T(g.p); x, y = int(x), int(y); w.wall[max(0, y - 1):y + 2, max(0, x - 1):x + 2] = False
        m = new(); D = ImageDraw.Draw(m); [D.polygon([T(q) for q in f.exterior.coords], fill=1) for f in w.feet]; w.house = np.array(m, bool)
        m = new(); D = ImageDraw.Draw(m); [D.polygon([T(q) for q in p.q], fill=1) for p in w.on if not p.fixed]; w.priv = np.array(m, bool)
        m = new(); D = ImageDraw.Draw(m)
        for s in cars: D.line([T(q) for q in s.pts], fill=1, width=int(2 * s.half / C), joint='curve')
        for n in d.nodes:
            if n.kind == 1: x, y = T(n.p); r = (HEADR(d, n) + 1.8) / C; D.ellipse([x - r, y - r, x + r, y + r], fill=1)
        w.pave = np.array(m, bool)
        m = new(); D = ImageDraw.Draw(m)
        for s in cars: D.line([T(q) for q in s.pts], fill=1, width=int(s.w / C), joint='curve')
        for n in d.nodes:
            if n.kind == 1: x, y = T(n.p); r = HEADR(d, n) / C; D.ellipse([x - r, y - r, x + r, y + r], fill=1)
        w.drive = np.array(m, bool)
        m = new(); D = ImageDraw.Draw(m)
        for s in d.streets:
            if s.cls in ('Footpath', 'BackLane'): D.line([T(q) for q in s.pts], fill=1, width=int(s.w / C), joint='curve')
        w.lane = np.array(m, bool)
        up = lambda a: np.repeat(np.repeat(a, int(1 / C), 0), int(1 / C), 1); K = d.kinds.index
        w.kind = up(d.land); w.game = (w.kind == K('game')) & ~w.pave
        m = new(); D = ImageDraw.Draw(m); D.line([T(q) for q in d.canal], fill=1, width=int(10 / C)); D.line([T(q) for q in d.burn], fill=1, width=int(4.4 / C)); w.wet = (np.array(m, bool) | (w.kind == K('water'))) & ~w.pave & ~w.lane
        m = new(); D = ImageDraw.Draw(m)
        for l in d.netro:
            for a, b in zip(l, l[1:]):
                if a[2] == 0: D.line([T(a), T(b)], fill=1, width=int(9 / C))
        w.rail = np.array(m, bool) & ~w.pave
        w.shut = w.wall | w.house | w.game | w.wet | w.rail
        lab, n = nd.label(~w.shut, output=np.int32); big = np.bincount(lab[w.pave & ~w.shut]).argmax(); w.foot = lab == big; del lab
        # Cars: made ground only (roads, lanes, car parks, yards, tarmac at least 2.8 m wide), nobody's garden.
        m = new(); D = ImageDraw.Draw(m)
        for q in d.surfs:
            if q.top >= 1 and q.q[0][0] < AWAY - 9 and d.surfaces[q.m] in ('tarmac', 'concrete', 'setts', 'block'): D.polygon([T(c) for c in q.q], fill=1)
        m2 = new(); D = ImageDraw.Draw(m2)
        for q in d.surfs:
            if q.top >= 1 and q.q[0][0] < AWAY - 9 and d.surfaces[q.m] in ('grass', 'meadow', 'soil'): D.polygon([T(c) for c in q.q], fill=1)
        made = np.array(m, bool) & ~np.array(m2, bool) | w.pave | w.lane | np.isin(w.kind, [K(k) for k in ('carpark', 'yard', 'service', 'garages', 'quay', 'alley')]) & ~np.array(m2, bool)
        ok = made & ~(w.wall | w.house | w.game | w.wet | w.rail | (w.priv & ~w.pave)) | w.drive; core = nd.binary_erosion(ok, iterations=5) | w.drive; lab, n = nd.label(core, output=np.int32); big = np.bincount(lab[w.drive]).argmax(); w.car = lab == big; w.ok = ok; w.made = made; w.soft = np.array(m2, bool); del lab, core
    def at(w, a, p): i, j = int((p[0] - w.d.gx) / C), int((p[1] - w.d.gz) / C); return bool(a[j, i]) if 0 <= i < w.W and 0 <= j < w.H else False
    def near(w, a, p, r): i, j = int((p[0] - w.d.gx) / C), int((p[1] - w.d.gz) / C); k = int(r / C); s = a[max(0, j - k):j + k + 1, max(0, i - k):i + k + 1]; return bool(s.any())

DOOR = {}
def doorx(d, p):
    m = d.models[p.model]; return d.doors[m] if m in d.doors else None
def find(d, w=None):
    w = w or World(d); F = []; add = lambda kind, sev, p, words: F.append((kind, sev, round(p[0], 1), round(p[1], 1), words)); nm = lambda s: d.streets[s].name; addr = lambda p: f'plot {p.id} {d.models[p.model]} on {nm(p.street)}'
    edgeof = lambda p: abs(p[0]) > 1390 or p[1] < -600 or p[1] > 830 or p[0] < -1420
    # ---- where roads stop
    deg = collections.Counter(); 
    for e in d.edges:
        if d.streets[e.street].cls != 'Footpath': deg[e.a] += 1; deg[e.b] += 1
    for i, n in enumerate(d.nodes):
        es = [e for e in d.edges if i in (e.a, e.b)]
        if deg[i] != 1 or edgeof(n.p): continue
        s = d.streets[[e for e in es if d.streets[e.street].cls != 'Footpath'][0].street]
        if s.cls == 'BackLane': continue
        if n.kind != 1: add('road stops with no turning head', 3, n.p, s.name); continue
        r = HEADR(d, n) + 1.8; c = Point(n.p).buffer(r)
        for k in w.ftree.query(c):
            g = w.feet[k].distance(Point(n.p)) - r
            if g < .1: add('building in the turning head', 3, n.p, f'{addr(w.homes[k])} {g:.1f} m from the pavement of {s.name}')
        for k in w.ptree.query(c):
            a = w.plotlist[k].intersection(c).area
            if a > 1.5: add('garden in the turning head', 2, n.p, f'{addr(w.on[k])}: {a:.0f} m2 of it, {s.name}')
        if HEADR(d, n) < 6: add('turning head too small', 3, n.p, s.name)
        if s.len - r > 25 and not any(dist(p.house, n.p) < 42 for p in w.homes): add('road runs on past its last building', 1, n.p, f'{s.name}: nothing within 42 m of the head')
    # ---- buildings
    street = {s.id: LineString(s.pts) for s in d.streets}
    for k, p in enumerate(w.homes):
        f = w.feet[k]; 
        for j in w.ftree.query(f):
            if j > k and f.intersection(w.feet[j]).area > 1.0: add('buildings overlap', 3, p.house, f'{addr(p)} and {addr(w.homes[j])}: {f.intersection(w.feet[j]).area:.0f} m2')
        for j in w.ptree.query(f):
            o = w.on[j]
            if o.id == p.id or p.half == 1 and o.id == p.id + 1: continue
            a = f.intersection(w.plotlist[j]).area
            if a > 2: add('building on somebody else\'s garden', 3, p.house, f'{addr(p)} on {addr(o)}: {a:.0f} m2')
        out = f.difference(w.ground[k]).area
        if out > 3: add('building outside its own plot', 2, p.house, f'{addr(p)}: {out:.0f} m2')
        # The game's roads and lanes, water, the line.
        x0, z0, x1, z1 = f.bounds; i0, j0, i1, j1 = [int(v) for v in ((x0 - d.gx) / C, (z0 - d.gz) / C, (x1 - d.gx) / C + 1, (z1 - d.gz) / C + 1)]; me = w.house[j0:j1, i0:i1]
        for what, m, sev in (('on a road or pavement', w.pave, 3), ('on a lane or path', w.lane, 3), ('in the water', w.wet, 3), ('on the railway', w.rail, 3), ('in a fight street\'s buildings', w.game, 3)):
            if me.shape != m[j0:j1, i0:i1].shape: continue
            a = (me & m[j0:j1, i0:i1]).sum() * C * C
            if a > 2.5: add('building ' + what, sev, p.house, f'{addr(p)}: {a:.0f} m2')
        ff, r = fr(p.yaw); W, D = d.size(p)
        s = d.streets[p.street]; q = street[p.street].interpolate(street[p.street].project(Point(p.house))); to = (q.x - p.house[0], q.y - p.house[1]); L = math.hypot(*to)
        if not p.fixed and L > .1 and (to[0] * ff[0] + to[1] * ff[1]) / L < .5 and not (s.pts and L > 45): add('front turned away from its street', 2, p.house, addr(p))
        o = doorx(d, p); fronts = [(p.house[0] + r[0] * x + ff[0] * (D / 2 + g), p.house[1] + r[1] * x + ff[1] * (D / 2 + g)) for x in ([o[0]] if o else (-W * .33, 0, W * .33)) for g in (.6, 1.2, 2)]
        if not any(w.near(w.foot, q, .3) for q in fronts): add('no way on foot to the front door', 3 if p.fixed else 2, p.house, addr(p))
        if p.fixed:
            pav = nearest(w, w.car, p.house, 90, C * 2)
            gap = min([w.feet[k].distance(Point(q)) for q in pav] or [99])
            if gap > 26: add('big building no vehicle can get to', 3, p.house, f'{addr(p)}: {"over 90" if gap > 90 else round(gap)} m from anywhere a car or an ambulance can stand')
    # ---- paths on foot: laid paths and the plan's lines
    lines = [('path', p.w, p.pts) for p in d.paths if len(p.pts) > 1 and p.pts[0][0] < AWAY - 9] + [('footpath ' + s.name, s.w, s.pts) for s in d.streets if s.cls == 'Footpath']; ls = [LineString(q[2]) for q in lines]; lt = STRtree(ls)
    btree_b = [b for b in d.bounds if b.a[0] < AWAY - 9 and d.boundKinds[b.kind] not in LOOSE and dist(b.a, b.b) > .3]; bl = [LineString([b.a, b.b]) for b in btree_b]; bt = STRtree(bl)
    seats = [q.p for q in d.items if d.names[q.m] in ('v61xpxen', 'zgd1clbw')]
    for k, (name, wd, pts) in enumerate(lines):
        l = ls[k]; 
        if l.length < 1.5: continue
        for j in w.ftree.query(l):
            x = l.intersection(w.feet[j]).length
            if x > (1.6 if w.homes[j].fixed else .7):   # a door can be set back in a porch
                add('path runs into a building', 3, l.intersection(w.feet[j]).centroid.coords[0], f'{name}, {x:.0f} m of it, {addr(w.homes[j])}')
        for j in w.ptree.query(l):
            o = w.on[j]
            if o.fixed: continue
            x = l.intersection(w.plotlist[j]).length
            if x > 1.2: add('path through a garden', 3, l.intersection(w.plotlist[j]).centroid.coords[0], f'{name}, {x:.0f} m of it, {addr(o)}')
        walled = sum(w.at(w.game, l.interpolate(t).coords[0]) for t in np.arange(0, l.length, .5)) * .5
        if walled > 2.5: add('path runs into a building', 3, l.interpolate(l.length / 2).coords[0], f'{name}: {walled:.0f} m of it is through the buildings of a fight street')
        for j in bt.query(l):
            b = btree_b[j]
            if l.crosses(bl[j]):
                x = l.intersection(bl[j]).centroid; end = min(dist((x.x, x.y), pts[0]), dist((x.x, x.y), pts[-1]))
                gate = any(g.w > .1 and dist(g.p, (x.x, x.y)) < g.w / 2 + .3 for g in d.gates)
                if not gate: add('path shut off by a fence', 3 if end > 1 else 2, (x.x, x.y), f'{name}: a {d.boundKinds[b.kind]} across it')
        # An end has to come out somewhere.
        if dist(pts[0], pts[-1]) < 1.5: continue
        for e, q in ((pts[0], pts[1]), (pts[-1], pts[-2])):
            if edgeof(e): continue
            ok = w.near(w.pave, e, 1.2) or w.near(w.lane & ~w.wet, e, 1.0) and name == 'path' or any(j != k and ls[j].distance(Point(e)) < (lines[j][1] + wd) / 2 + .6 for j in lt.query(Point(e).buffer(4)))
            if ok: continue
            what = 'grass'; sev = 2; ld = d.kind(*e)
            if ld in ('carpark', 'garages') or ld in ('allotments', 'quay') and name == 'path' and l.length > 60 or any(dist(b, e) < 2.6 for b in seats): continue
            pt = Point(e)
            surf = [d.surfaces[s.m] for s in d.surfs if s.top >= 1 and abs(s.q[0][0] - e[0]) < 60 and d.surfaces[s.m] != 'line' and poly(s.q).distance(pt) < .6 and (poly(s.q).area > 11 and d.surfaces[s.m] != 'grass' or d.surfaces[s.m] == 'flags' and name == 'path')]
            if surf: continue   # a court, a yard, a playground
            j = w.ftree.nearest(pt)
            if w.feet[j].distance(pt) < 1.5:
                h = w.homes[j]
                if h.fixed: 
                    ff, r = fr(h.yaw); a = (e[0] - h.house[0]) * ff[0] + (e[1] - h.house[1]) * ff[1]
                    o = doorx(d, h); b = (e[0] - h.house[0]) * r[0] + (e[1] - h.house[1]) * r[1]
                    if o and abs(b - o[0]) < 1.5 and a > 0 or not o and a > 0 and abs(b) < 2: continue
                what = 'wall of ' + addr(h); sev = 3
            elif w.near(w.priv, e, 1.2): what = 'garden fence'; sev = 3
            elif w.near(w.wall, e, .8): what = 'fence'; sev = 3
            elif w.near(w.wet, e, 6): continue
            if sev == 2 and ld in ('wood', 'field'): sev = 3
            add('path ends at nothing', sev, e, f'{name} ({l.length:.0f} m) stops at {what}, on {ld}')
    # ---- buildings that are only things in the plan: school blocks, lock-ups
    big = [q for q in d.items if d.names[q.m] in BLOCKS and q.p[0] < AWAY - 9]; bf = [Polygon(rect(q.p, q.yaw, BIG[d.names[q.m]][0] - .3, BIG[d.names[q.m]][1] - .3)) for q in big]
    for q, f in zip(big, bf):
        n = 'lock-ups' if d.names[q.m] in ('dkktgfjd', 'eiq97w2s') else 'school block'
        for j in w.ftree.query(f):
            if f.intersection(w.feet[j]).area > 1: add('buildings overlap', 3, q.p, f'{n} and {addr(w.homes[j])}')
        for j in lt.query(f):
            x = ls[j].intersection(f).length
            if x > 2 and not (f.contains(Point(lines[j][2][0])) or f.contains(Point(lines[j][2][-1]))): add('path runs into a building', 3, q.p, f'{lines[j][0]}, {x:.0f} m of it, {n}')
        x0, z0, x1, z1 = f.bounds
        if w.at(w.pave, q.p) or w.at(w.lane, q.p): add('building on a road or pavement', 3, q.p, n)
    # ---- a path that goes round a turning head just outside its pavement
    for n in d.nodes:
        if n.kind != 1: continue
        R = HEADR(d, n) + 1.8; ring = Point(n.p).buffer(R + 5.5); tot = 0; ang = set()
        for j in lt.query(ring):
            g = ls[j].intersection(ring)
            for part in getattr(g, 'geoms', [g]):
                if part.is_empty or part.geom_type != 'LineString': continue
                for t in np.arange(0, part.length, .7): q = part.interpolate(t); ang.add(int(math.degrees(math.atan2(q.y - n.p[1], q.x - n.p[0])) // 10))
        if len(ang) > 14: add('path hugs the turning head', 2, n.p, f'{len(ang) * 10} degrees round it')
    # ---- car parks
    K = d.kinds.index; lines_ = [s for s in d.surfs if d.surfaces[s.m] == 'line' and s.q[0][0] < AWAY - 9]
    lab, n = nd.label(d.land == K('carpark'))
    idx = nd.find_objects(lab)
    for k in range(1, n + 1):
        area = int((lab[idx[k - 1]] == k).sum())
        for s in d.surfs:   # planted strips aren't tarmac
            if d.surfaces[s.m] == 'grass' and s.top == 1 and s.q[0][0] < AWAY - 9:
                x, z = lerp(s.q[0], s.q[2], .5); i, j = int(x - d.gx), int(z - d.gz)
                if 0 <= i < d.gw and 0 <= j < d.gh and lab[j, i] == k: area -= poly(s.q).area
        for p in w.homes:
            i, j = int(p.house[0] - d.gx), int(p.house[1] - d.gz)
            if lab[j, i] == k: area -= d.size(p)[0] * d.size(p)[1]
        area = int(area)
        if area < 250: continue
        js, is_ = np.nonzero(lab == k); c = (is_.mean() + d.gx, js.mean() + d.gz); bays = []
        for s in lines_:
            m = lerp(s.q[0], s.q[2], .5); L = max(dist(s.q[0], s.q[1]), dist(s.q[1], s.q[2]))
            if 4.6 < L < 5: i, j = int(m[0] - d.gx), int(m[1] - d.gz); lab[j, i] == k and bays.append(m)
        reach = sum(w.near(w.car, m, 3.2) for m in bays); name = next((o.name for o in d.open if False), '')
        if bays and reach < .75 * len(bays): add('car park a car can\'t get to', 3, c, f'{area} m2, {reach} of {len(bays)} bay lines can be reached')
        if not bays: add('car park with no bays', 2, c, f'{area} m2')
        elif area / max(1, len(bays) / 2) > 75: add('car park mostly empty tarmac', 1, c, f'{area} m2 for about {len(bays) // 2} bays')
    for c in getattr(d, 'courts', []):
        if not w.near(w.car, c, 4.4): add('car park a car can\'t get to', 3, c, 'a new row of bays')
    for s in lines_:
        m = lerp(s.q[0], s.q[2], .5)
        if w.at(w.house, m) : add('bay or pitch line under a building', 1, m, d.kind(*m))
    # ---- anything a correction laid or stood: not on a garden, a building, a road or the water
    for s in d.surfs[d.after['surfs']:]:
        if s.q[0][0] > AWAY - 9 or s.top < 1 or d.surfaces[s.m] in ('line',): continue
        c = lerp(s.q[0], s.q[2], .5)
        for what, m in (('a garden', w.priv & ~w.pave), ('a building', w.house), ('the water', w.wet), ('the railway', w.rail), ('a fight street', w.game)):
            if w.at(m, c): add('new paving on ' + what, 3, c, d.surfaces[s.m])
    for q in d.items[d.after['items']:]:
        for what, m in (('a garden', w.priv), ('a building', w.house), ('a road', w.pave), ('a lane', w.lane), ('new tarmac', w.made & (w.kind != K('carpark')) & (w.kind != K('garages')))):
            if q.p[0] < AWAY - 9 and w.at(m, q.p) and not d.names[q.m].startswith('v61'): add('new thing in the way', 2, q.p, f'{d.names[q.m]} on {what}')
    for q in d.lamps[d.after['lamps']:]:
        if w.at(w.pave | w.house | w.priv | w.lane, q.p) or w.near(w.made & (w.kind != K('carpark')) & (w.kind != K('garages')), q.p, .1): add('new thing in the way', 2, q.p, 'lamp')
    for b in d.bounds[d.after['bounds']:]:
        if b.a[0] < AWAY - 9 and b.plot < 0:
            for t in np.linspace(.02, .98, max(3, int(dist(b.a, b.b) * 2))):
                q = lerp(b.a, b.b, t)
                if w.at(w.house, q) or w.at(w.pave, q) or w.at(w.drive, q): add('new fence in the way', 3, q, d.boundKinds[b.kind]); break
    # ---- a bit of paving joined to nothing: a gap in a path, or a scrap left behind
    m = Image.new('L', (w.W, w.H), 0); D = ImageDraw.Draw(m)
    for s in d.surfs:
        if s.top >= 1 and s.q[0][0] < AWAY - 9 and d.surfaces[s.m] in ('tarmac', 'flags', 'gravel'): D.polygon([w.T(c) for c in s.q], fill=1)
    hard = np.isin(w.kind, [K(k) for k in ('carpark', 'garages', 'yard', 'quay', 'service', 'alley', 'game')]); laid = np.array(m, bool) & ~w.priv; 
    for f in bf: D.polygon([w.T(c) for c in f.exterior.coords], fill=1)
    lab, n = nd.label(nd.binary_dilation(laid | np.array(m, bool) & ~w.priv | w.pave | w.lane | hard | w.house, iterations=1), output=np.int32); main = np.bincount(lab[w.pave]).argmax(); joined = np.zeros(n + 1, bool); joined[np.unique(lab[w.pave | w.lane | hard])] = True
    for k, sl in enumerate(nd.find_objects(lab), 1):
        if joined[k] or sl is None: continue
        sl = tuple(slice(max(0, q.start - 9), q.stop + 9) for q in sl); part = (lab[sl] == k) & laid[sl]; a = part.sum() * C * C
        if a < .5 or (nd.binary_dilation(part, iterations=5) & w.priv[sl]).any() or d.kinds[w.kind[sl][part][0]] == 'allotments': continue   # a sliver of somebody's drive; a hut's hard standing
        js, is_ = np.nonzero(part); add('paving joined to nothing', 2, (d.gx + (sl[1].start + is_.mean()) * C, d.gz + (sl[0].start + js.mean()) * C), f'{a:.0f} m2')
    # ---- schools: a way in on foot, somewhere for staff to park
    return F, w
def nearest(w, a, p, r, step):
    i, j = int((p[0] - w.d.gx) / C), int((p[1] - w.d.gz) / C); k = int(r / C); i0, j0 = max(0, i - k), max(0, j - k); s = a[j0:j + k, i0:i + k][::2, ::2]; js, is_ = np.nonzero(s); return [(w.d.gx + (i0 + 2 * x) * C, w.d.gz + (j0 + 2 * y) * C) for x, y in zip(is_[::7], js[::7])]
