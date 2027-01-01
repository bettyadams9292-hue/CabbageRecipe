"""Every sign, cut out: python3 Tools/Signs/bake.py  ->  Resources/World/logos.bytes (read by Scripts/Game/Town/Logos.cs)."""
import struct, sys, os, numpy as np, mapbox_earcut as ec
sys.path.insert(0, os.path.dirname(__file__)); from studio import *; import brands, trades, firms, pubs
from shapely import prepare, contains_xy
BOARD = ['tray', 'box', 'slat', 'gilt']; PAT = ['', 'check', 'wave', 'chevron', 'slash', 'hazard']
def polys(g): return [p for p in (g.geoms if hasattr(g, 'geoms') else [g]) if p.geom_type == 'Polygon' and p.area > 1e-6]
def ringsof(p):   # outline with the inside on its left, holes the other way
    from shapely.geometry.polygon import orient; p = orient(p, 1); return [list(p.exterior.coords)[:-1]] + [list(q.coords)[:-1] for q in p.interiors]
def inset(c, d):
    c = np.array(c); a, e = np.roll(c, 1, 0), np.roll(c, -1, 0); u = c - a; v = e - c; u /= np.linalg.norm(u, axis=1)[:, None] + 1e-9; v /= np.linalg.norm(v, axis=1)[:, None] + 1e-9; n = np.c_[-u[:, 1] - v[:, 1], u[:, 0] + v[:, 0]]; l = np.linalg.norm(n, axis=1)[:, None]; n = np.where(l < 1e-3, np.c_[-u[:, 1], u[:, 0]], n / np.maximum(l, 1e-9)); m = d / np.maximum(.5, (n * np.c_[-u[:, 1], u[:, 0]]).sum(1)); return c + n * m[:, None]
q = lambda a: np.clip(np.round(np.asarray(a) * 4000), -32767, 32767).astype('<i2').tobytes()
rgb = lambda c: bytes(int(round(max(0, min(1, x)) * 255)) for x in (hexc(c) if isinstance(c, str) else c))
s8 = lambda s: struct.pack('<B', len(s.encode())) + s.encode()
total = 0
def layer(l):
    global total; out = b''
    if l['kind'] == 0:
        edge, face, tri, ends = [], [], [], []
        for p in polys(l['g']):
            rs = ringsof(p); st = len(edge); idx = [];
            for r in rs: edge += r; face += list(map(tuple, inset(r, min(.006, l['d'] * .5)))); ends.append(len(edge)); idx.append(len(edge) - st)
            t = ec.triangulate_float64(np.array(edge[st:], np.float64), np.array(idx, np.uint32)); tri += [int(x) + st for x in t]
        total += len(edge); return struct.pack('<B', 0) + rgb(l['col']) + rgb(l['side']) + struct.pack('<4f', l['z'], l['d'], l['glow'], l['shine']) + struct.pack('<3H', len(ends), len(edge), len(tri)) + np.array(ends, '<u2').tobytes() + q(edge) + q(face) + np.array(tri, '<u2').tobytes()
    v, t_, tri = [], [], []; far = l['far']; steps = [(0, 1), (.14, .74), (.32, .46), (.58, .19), (1, 0)]; g = l['g'].simplify(.0025); g = unary_union([Polygon(p.exterior, [h for h in p.interiors]) for p in polys(g)]); bufs = [g.buffer(far * a, quad_segs=4).simplify(.0015 + .003 * a) for a, _ in steps]
    for i in range(len(steps) - 1):
        b = bufs[i + 1].union(bufs[i]).difference(bufs[i]); inn = bufs[i].buffer(2e-4); prepare(inn)
        for p in polys(b):
            rs = ringsof(p); st = len(v); idx = []
            for r in rs: v += r; idx.append(len(v) - st)
            pts = np.array(v[st:]); near = contains_xy(inn, pts[:, 0], pts[:, 1]); t_ += [steps[i][1] if k else steps[i + 1][1] for k in near]; tri += [int(x) + st for x in ec.triangulate_float64(pts, np.array(idx, np.uint32))]
    total += len(v); return struct.pack('<B', 1) + rgb(l['col']) + struct.pack('<2f', l['z'], l['glow']) + struct.pack('<2H', len(v), len(tri)) + q(v) + bytes(int(x * 255) for x in t_) + np.array(tri, '<u2').tobytes()
def entry(name, a, board='tray', led='', pat='', words='', bg=None, fg=None, ac=None):
    x0, y0, x1, y1 = a.bounds(); ls = [layer(l) for l in a.layers]; cols = b'\1' + rgb(bg) + rgb(fg) + rgb(ac) if bg else b'\0'
    return s8(name) + struct.pack('<2B', BOARD.index(board), PAT.index(pat)) + (b'\1' + rgb(led) if led else b'\0') + s8(words) + cols + struct.pack('<4f', x0, y0, x1, y1) + struct.pack('<H', len(ls)) + b''.join(ls)
E = []
for n, f in brands.LOGO.items(): b = brands.BUILD[n]; E.append(entry(n, f().centre(), *b))
for n, f in brands.MARK.items(): E.append(entry('@' + n, f()))
WIN = {3: 'OPEN', 5: 'COFFEE', 9: 'HAIR OPEN', 17: 'KEBABS OPEN', 18: 'PIZZA OPEN'}; LED = {17: ('#ff7a1a', '#ffc53a', '#ffe45a'), 18: ('#ffffff', '#ffd23a', '#ff5a2a'), 3: ('#9fe4ff', '', '#ffd0e4'), 4: ('#7affa0', '', '#7ad8c0'), 16: ('', '#ffffff', '')}
for t in range(20):
    old = t in trades.OLD; fast = t in (17, 18); pat = 'check' if fast else ''
    for i in range(4): a, bg, fg, ac = trades.own(t, i); E.append(entry(trades.OWN[t][i], a, 'gilt' if old else 'box' if i == 3 and not fast else 'tray', LED.get(t, ('', '', ''))[i % 3], pat, WIN.get(t, ''), bg, fg, ac)); E.append(entry('@' + trades.OWN[t][i], trades.M[t](fg, bg, ac)))
    for p in range(3): bg, fg, ac = trades.P[t][p]; E.append(entry(f'@t{t}.{p}', trades.M[t](fg, bg, ac), 'gilt' if old else 'tray', LED.get(t, ('', '', ''))[p], pat, trades.SUB[t][p], bg, fg, ac))
KW = {'chicken': 'CHICKEN OPEN', 'phone': 'PHONES REPAIRS', 'drink': 'BEERS OPEN', 'beauty': 'NAILS', 'pawn': 'GOLD CASH', 'bet': 'BET', 'night': 'OPEN', 'gym': '24HR'}
for k, n in enumerate(trades.KINDS):
    for v, c in (('d', ('#ffffff', '#1c2230', '#ffc83a')), ('l', ('#1a1c20', '#ffffff', '#c8321e'))): E.append(entry(f'@k:{n}.{v}', trades.M[20 + k](*c), 'tray', '', 'check' if n == 'chicken' else '', KW.get(n, '')))
for w, (c, b) in trades.WORDS.items(): E.append(entry('led:' + w, trades.led(w, c, 'righteous', b)))
for i in range(len(firms.FIRMS)): a, bg, fg, ac, bd = firms.firm(i); E.append(entry(f'firm.{i}', a, bd, '', '', '', bg, fg, ac))
E.append(entry('firm.let', firms.tolet(), 'tray', '', '', '', '#f2f2ee', '#b01020', '#1c2a44'))
for n, (f, bg) in firms.NAMED.items(): E.append(entry(n, f(), 'tray', '', '', '', bg, '#ffffff', '#ffffff'))
for n, (f, bg, bd) in firms.CLIMB.items(): E.append(entry(n, f(), bd, '', '', '', bg, '#ffffff', {'P': '#ffd45a', 'A': '#c83a2a', 'B': '#a8c46a', 'S': '#ffc62a'}[n[0]]))
for n, v in pubs.NAMES.items(): E.append(entry('PUB.' + n, pubs.board(n), 'gilt', '', '', '', v[2], v[3], v[3])); E.append(entry('PUBPIC.' + n, pubs.picture(n), 'tray', '', '', '', v[2], v[3], v[3]))
# Opening hours, on the glass by the door.
for i, rows in enumerate(([('MON - FRI', '9.00 - 5.30'), ('SATURDAY', '9.00 - 5.00'), ('SUNDAY', 'CLOSED')], [('MON - SAT', '8.00 - 6.00'), ('SUNDAY', '10.00 - 4.00')], [('MON - THU', '4PM - MIDNIGHT'), ('FRI & SAT', '4PM - 3AM'), ('SUNDAY', '4PM - 11PM')])):
    a = Art(); n = len(rows); a.add(fuse(text('OPENING HOURS', 'league-spartan:700', .13, 0, n * .20 + .06), rbox(-.92, n * .20, .92, n * .20 + .012, .001), *[text(l, 'league-spartan:600', .095, -.92, (n - 1 - k) * .20 + .03, 'l') for k, (l, r) in enumerate(rows)], *[text(r, 'league-spartan:600', .095, .92, (n - 1 - k) * .20 + .03, 'r') for k, (l, r) in enumerate(rows)]), '#f4f4f0', 0, .0008); E.append(entry(f'hours.{i}', a))
open('Assets/HardGraft/Resources/World/logos.bytes', 'wb').write(struct.pack('<i', len(E)) + b''.join(E)); print(len(E), 'signs', sum(map(len, E)) // 1024, 'KB', total, 'points')
