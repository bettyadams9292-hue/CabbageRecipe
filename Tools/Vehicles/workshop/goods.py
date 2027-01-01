"""What's on the shelves (stage 5): every packet, tin and bottle as a thing of its own (it.<label>), and shelves ready filled to stand in fittings.py's fittings (it.stock.*), some of it sold, none of it
quite straight. Labels from goods_art.py. Fronts face +z."""
from yard import *
from fittings import bit
import goods_art as A
rg = np.random.default_rng(77)
col = lambda n: 'POLY:%.3f,%.3f,%.3f' % A.tint(n)
CAPS = dict(cola='POLY:.35,.01,.015', water='POLY:.05,.16,.40', limey='POLY:.03,.22,.08', belta='POLY:.55,.20,.01', squash='POLY:.12,.01,.08', bleach='POLY:.45,.02,.02', washup='POLY:.45,.12,.01', ketchup='POLY:.60,.60,.58', brown='POLY:.45,.30,.06', shampoo='POLY:.60,.60,.58', shower='POLY:.03,.03,.035')
def grid(P, uvs, m='POSTER'):
    """a printed surface: rows of points and where each is on the label"""
    h, w = P.shape[:2]; return M(P.reshape(-1, 3), [(i * w + j, i * w + j + 1, (i + 1) * w + j + 1, (i + 1) * w + j) for i in range(h - 1) for j in range(w - 1)], m, uvs.reshape(-1, 2))
def right(m, out):
    """faces turned to face away from a point"""
    f = []
    for q in m.f: a, b, c = (m.v[i] for i in q[:3]); n = np.cross(b - a, c - a); f.append(q if n @ (m.v[list(q)].mean(0) - out) > 0 else q[::-1])
    return M(m.v, f, m.m, m.uv)
LOW = [False]   # packed on a shelf, things are made lighter than the one you pick up
def around(prof, lab, n=16, mat='POSTER'):
    """a label right round something turned, twice; prof is (height, radius) up the part that's printed"""
    u0, v0, u1, v1 = A.uv(lab); p = np.array(prof, float); y0, y1 = p[0, 0], p[-1, 0]; o = M()
    if LOW[0]: n = 10
    for half in (0, 1):
        t = np.linspace(0, 1, n // 2 + 1); a = math.pi * (t - .5) + math.pi * half; P = np.stack([np.stack([-r * np.sin(a), np.full_like(a, y), r * np.cos(a)], 1) for y, r in p]); U = np.stack([np.stack([u0 + (u1 - u0) * (.5 * t + .25 * (1 + np.sin(math.pi * (t - .5)))), np.full_like(t, v0 + (v1 - v0) * (y - y0) / (y1 - y0))], 1) for y, r in p]); o = o + grid(P, U)
    return right(o, V(0, (y0 + y1) / 2, 0))
def turnm(prof, mat, n=16): return lathe([(y, r) for y, r in prof], 10 if LOW[0] else n, 1, mat)
def face_(lab, c, right_, up, w, h, crop=(0, 0, 1, 1)):
    u0, v0, u1, v1 = A.uv(lab); a, b, c_, d = crop; q = quad(c, -V(*right_), up, w, h, 'POSTER', (u0 + (u1 - u0) * a, v0 + (v1 - v0) * b, u0 + (u1 - u0) * c_, v0 + (v1 - v0) * d)); n = np.cross(V(*right_), V(*up)); return right(q, V(*c) - n)
def can(lab, r=.033, h=.115): return around([(.010, r * .985), (.013, r), (h - .013, r), (h - .010, r * .985)], lab) + turnm([(0, 0), (0, r * .78), (.004, r * .84), (.010, r * .985)], 'METAL:.50,.50,.51') + turnm([(h - .010, r * .985), (h - .003, r * .84), (h, r * .80), (h - .003, r * .76), (h - .003, 0)], 'METAL:.50,.50,.51') + bit(.010, .002, .022, .0006, 'METAL:.50,.50,.51').at((0, h - .0015, .006))
def tin(lab, r=.037, h=.110): return around([(.006, r), (h * .5, r * .997), (h - .006, r)], lab) + turnm([(0, 0), (.003, r * .92), (0, r * .97), (.001, r * 1.02), (.006, r)], 'METAL:.48,.48,.48', 18) + turnm([(h - .006, r), (h - .001, r * 1.02), (h, r * .97), (h - .004, r * .92), (h - .004, 0)], 'METAL:.48,.48,.48', 18)
def bottle(lab, r=.032, h=.235, liquid=None, neck=.55, lo=.34, hi=.64):
    c = liquid or col(lab); cap = CAPS.get(lab, 'POLY:.05,.05,.05'); k = r * .40
    return turnm([(0, 0), (0, r * .72), (.006, r * .94), (.014, r), (h * lo, r * .985)], c) + around([(h * lo, r * 1.005), (h * hi, r * 1.005)], lab) + turnm([(h * hi, r * .985), (h * (hi + .05), r * .97), (h * (hi + .15), r * .74), (h * (hi + .23), k), (h - .018, k)], c) + turnm([(h - .018, k * 1.12), (h - .017, k * 1.2), (h - .001, k * 1.16), (h, k * 1.0), (h, 0)], cap, 14)
def jar(lab, r=.036, h=.145, food='POLY:.30,.03,.015', lid='METAL:.45,.32,.08'): return turnm([(0, 0), (0, r * .9), (.005, r), (h * .22, r)], food, 18) + around([(h * .22, r * 1.006), (h * .74, r * 1.006)], lab) + turnm([(h * .74, r), (h * .80, r * .96), (h * .86, r * .82), (h * .875, r * .82)], food, 18) + turnm([(h * .865, r * .86), (h * .87, r * .89), (h * .985, r * .89), (h, r * .85), (h, 0)], lid, 18)
def box(lab, w, h, d, crop=(0, 0, 1, 1), c=None, top=False):
    c = c or col(lab); b = bit(w, h, d, .0015, c).at((0, h / 2, 0)); o = b + face_(lab, (0, h / 2, d / 2 + .0003), (1, 0, 0), (0, 1, 0), w - .003, h - .003, crop) + face_(lab, (0, h / 2, -d / 2 - .0003), (-1, 0, 0), (0, 1, 0), w - .003, h - .003, crop)
    return o + face_(lab, (0, h + .0003, 0), (1, 0, 0), (0, 0, -1), w - .003, d - .003, (0, .5, 1, min(1, .5 + d / w))) if top else o
def packet(lab, w=.15, h=.205, d=.055, crimp=.014, n=9, flat=0):
    """a bag of something: fat in the middle, crimped top and bottom, puckered where it's sealed"""
    if LOW[0]: n = 6
    u0, v0, u1, v1 = A.uv(lab); o = M(); X = np.linspace(-1, 1, n); Y = np.r_[0, crimp / h, np.linspace(crimp / h, 1 - crimp / h, n)[1:-1], 1 - crimp / h, 1]
    for s in (1, -1):
        P = np.zeros((len(Y), n, 3)); U = np.zeros((len(Y), n, 2))
        for i, y in enumerate(Y):
            t = np.clip((y - crimp / h) / (1 - 2 * crimp / h), 0, 1); k = (4 * t * (1 - t)) ** (.45 if not flat else .30)
            for j, x in enumerate(X): z = d / 2 * k * (1 - abs(x) ** 2.6) ** .6 + .0010 * math.sin(x * 17 + y * 9) * (1 - k) * (0 < t < 1); P[i, j] = (-x * w / 2 * (1 - .05 * k), y * h, s * (z + .0006)); q = (x if s > 0 else -x) * .5 + .5; U[i, j] = (u0 + (u1 - u0) * q, v0 + (v1 - v0) * y)
        o = o + right(grid(P, U), V(0, h / 2, 0))
    return o
def bar(lab, w=.150, h=.040, d=.016): return packet(lab, w, h, d, .004, 7, 1).at((0, 0, 0))
def milk(lab):
    """two pints: square shoulders, a handle blown into it, a green top"""
    white = 'POLY:.62,.62,.60'; sec = lambda w, d, y, r=.35: [(a, y, b) for a, b in sq(w, d, r, 12 if LOW[0] else 20)]; b = loft([sec(.030, .030, 0), sec(.042, .042, .004), sec(.045, .045, .012), sec(.045, .045, .150), sec(.038, .040, .175), sec(.020, .020, .200), sec(.017, .017, .208)], white); hd = tubeq(smoothline([(.030, .120, -.010), (.058, .140, -.010), (.056, .185, -.010), (.022, .196, -.004)], 5 if LOW[0] else 12), .008, 5 if LOW[0] else 8, white); cap = turnm([(.206, .019), (.207, .020), (.222, .0195), (.223, 0)], col(lab), 16)
    return b + hd + cap + sum((face_(lab, V(*c), r_, (0, 1, 0), .078, .078) for c, r_ in (((0, .072, .0458), (1, 0, 0)), ((0, .072, -.0458), (-1, 0, 0)))), M())
def bread_(lab):
    """a loaf in a bag, the neck twisted and taped"""
    w, h, d = .115, .118, .25; u0, v0, u1, v1 = A.uv(lab); o = M(); prof = [(-1, 0), (-1, .70), (-.96, .90), (-.72, 1), (.72, 1), (.96, .90), (1, .70), (1, 0)]
    P = np.array([[(x * w / 2 * k, y * h * k2 + (h * .35 if k < .3 else 0), z) for x, y in prof] for z, k, k2 in ((-d / 2, .94, .96), (-d * .48, 1, 1), (d * .44, 1, 1), (d * .5, .92, .94), (d * .56, .25, .3), (d * .66, .34, .36))]); o = loft([list(map(tuple, r)) for r in P], 'POLY:.52,.36,.14'); return (o + face_(lab, (w / 2 + .0008, h * .48, 0), (0, 0, -1), (0, 1, 0), .20, .098) + face_(lab, (-w / 2 - .0008, h * .48, 0), (0, 0, 1), (0, 1, 0), .20, .098) + face_(lab, (0, h + .0008, 0), (0, 0, -1), (1, 0, 0), .20, .08)).at((0, 0, 0), rot(1, 90))
def eggbox(lab):
    w, d, h = .155, .105, .070; grey = 'PADDING:.20,.19,.17'; b = loft([[(x, y, z) for x, z in box2(-w / 2 * k, -d / 2 * k, w / 2 * k, d / 2 * k, .014, 3)] for y, k in ((0, .88), (.034, 1), (.036, 1.03), (.039, 1.03), (.041, 1), (h, .90))], grey); return b + face_(lab, (0, h + .0006, 0), (1, 0, 0), (0, 0, -1), .125, .078, (0, .1, 1, .9)) + face_(lab, (0, .055, d * .482), (1, 0, 0), (0, 1, .18), .115, .024, (.05, .45, .95, .80))
def rolls(lab):
    o = M(); r = .054
    for i in range(3):
        for j in range(3): x, y = (i - 1) * r * 1.96, r + j * r * 1.94; c = lathe([(-.05, .018), (-.05, r * .97), (-.046, r), (.046, r), (.05, r * .97), (.05, .018)], 16, 2, 'PADDING:.55,.54,.52').at((x, y, 0)); o = o + c
    w, h = r * 6, r * 5.95; return o + face_(lab, (0, h * .50, .0525), (1, 0, 0), (0, 1, 0), w * .96, h * .62)
def pouch(lab): return box(lab, .105, .018, .15, c=col(lab)).at((0, 0, 0)) 
def trigger(lab, r=.040, h=.27): return bottle(lab, r, h, lo=.16, hi=.66)
def pot(lab): return around([(.004, .036), (.088, .046)], lab) + turnm([(0, 0), (0, .034), (.004, .036)], col(lab)) + turnm([(.088, .046), (.090, .0485), (.0935, .0485), (.0935, 0)], 'FOIL:.55,.55,.55')
def paper_(lab, n=1):
    t = .006 * n; return bit(.28, t, .20, .0015, 'PADDING:.50,.49,.45').at((0, t / 2, 0)) + face_(lab, (0, t + .0005, 0), (1, 0, 0), (0, 0, -1), .278, .198, (0, .28, 1, 1))
def flatpack(lab, w, h, d):   # a tray or a block lying back, label on top and front
    return bit(w, h, d, .003, col(lab)).at((0, h / 2, 0)) + face_(lab, (0, h + .0006, 0), (1, 0, 0), (0, 0, -1), w - .006, d - .006) + face_(lab, (0, h / 2, d / 2 + .0006), (1, 0, 0), (0, 1, 0), w - .006, h - .004, (0, .30, 1, .30 + .7 * h / w))
G = dict(cr_salt=lambda: packet('cr_salt'), cr_onion=lambda: packet('cr_onion'), cr_vin=lambda: packet('cr_vin'), cr_prawn=lambda: packet('cr_prawn'), cola=lambda: can('cola'), cola_d=lambda: can('cola_d'), energy=lambda: can('energy', .033, .168), belta=lambda: can('belta'), limey=lambda: can('limey'), water=lambda: bottle('water', .032, .215, 'CLEAR' if False else 'POLY:.45,.58,.66'), ale=lambda: bottle('ale', .034, .26, 'GLOSS:.10,.035,.008', lo=.16, hi=.56), lager=lambda: can('lager', .033, .168), cider=lambda: bottle('cider', .046, .31, 'GLOSS:.30,.12,.02', lo=.22, hi=.62),
    beans=lambda: tin('beans'), soup=lambda: tin('soup'), dogfood=lambda: tin('dogfood'), bread=lambda: bread_('bread'), tea=lambda: box('tea', .165, .125, .085), biscuits=lambda: packet('biscuits', .062, .225, .060, .008, 7, 1).at((0, 0, 0)) if False else box('biscuits', .20, .065, .065, (0, .30, 1, .625)), cereal=lambda: box('cereal', .195, .29, .068), milk=lambda: milk('milk'), milk_b=lambda: milk('milk_b'), butter=lambda: flatpack('butter', .115, .042, .068), cheese=lambda: flatpack('cheese', .125, .038, .085), bacon=lambda: flatpack('bacon', .175, .018, .20), eggs=lambda: eggbox('eggs'), washing=lambda: box('washing', .19, .25, .095), bleach=lambda: trigger('bleach'), looroll=lambda: rolls('looroll'), washup=lambda: bottle('washup', .031, .225, lo=.12, hi=.68),
    marra=lambda: bar('marra'), ducker=lambda: bar('ducker'), nutty=lambda: bar('nutty'), jelly=lambda: packet('jelly', .13, .175, .034), noodles=lambda: pot('noodles'), pasta=lambda: packet('pasta', .13, .215, .060, .010, 9, 1), psauce=lambda: jar('psauce'), curry=lambda: jar('curry', food='POLY:.36,.12,.02'), ketchup=lambda: bottle('ketchup', .032, .215, lo=.14, hi=.66), brown=lambda: bottle('brown', .030, .205, 'GLOSS:.035,.012,.006', lo=.18, hi=.60), sugar=lambda: packet('sugar', .095, .145, .062, .006, 7, 1), flour=lambda: packet('flour', .110, .185, .075, .006, 7, 1), coffee=lambda: jar('coffee', .038, .150, 'GLOSS:.035,.014,.006', 'POLY:.03,.02,.018'), squash=lambda: bottle('squash', .042, .285, lo=.20, hi=.62), crackers=lambda: box('crackers', .145, .145, .055), peas=lambda: packet('peas', .17, .22, .050, .010, 7, 1), chips=lambda: packet('chips', .21, .28, .070, .012, 7, 1),
    shampoo=lambda: bottle('shampoo', .032, .21, lo=.14, hi=.70), shower=lambda: bottle('shower', .030, .20, lo=.14, hi=.70), tooth=lambda: box('tooth', .185, .045, .040, (0, .34, 1, .62)), plasters=lambda: box('plasters', .095, .065, .030, (0, .0, 1, .68)), scratch_a=lambda: bit(.10, .004, .10, .0008, 'PADDING:.5,.5,.5').at((0, .002, 0)) + face_('scratch_a', (0, .0045, 0), (1, 0, 0), (0, 0, -1), .1, .1), echo=lambda: paper_('echo'), daily=lambda: paper_('daily'), racing=lambda: paper_('racing'), mag_car=lambda: box('mag_car', .21, .285, .004), mag_dog=lambda: box('mag_dog', .21, .285, .004), mag_tv=lambda: box('mag_tv', .21, .285, .004))
_m = {}
def item(n):
    k = (n, LOW[0])
    if k not in _m: _m[k] = G[n]()
    return _m[k]
WIDE = lambda m: (m.v[:, 0].max() - m.v[:, 0].min(), m.v[:, 2].max() - m.v[:, 2].min(), m.v[:, 1].max())
def row(names, x0, x1, y, zfront, deep=2, room=None, sold=.12, pair=True, lay=False):
    """a shelf filled from a list: each thing in a few facings, some sold, set back a bit where somebody's taken the front one"""
    LOW[0] = True; o = M(); x = x0; names = list(names); i = 0; width = sum(WIDE(item(n))[0] + .006 for n in names); f = max(1, int((x1 - x0) / width)); left = (x1 - x0) - 0
    seq = [(n, max(1, int(round(f * rg.uniform(.8, 1.25))))) for n in names]
    while x < x1 - .02:
        n, k = seq[i % len(seq)]; i += 1; m = item(n); w, d, h = WIDE(m); up = 1 if room is None or not pair else max(1, min(3, int(room / (h + .002)))); up = up if n in ('beans', 'soup', 'dogfood', 'butter', 'cheese', 'cola', 'belta', 'limey', 'tea', 'biscuits', 'crackers', 'plasters', 'tooth', 'noodles', 'eggs', 'sugar') else 1
        if x + w > x1: break
        for _ in range(k):
            if x + w > x1: break
            gone = rg.random() < sold; cx = x + w / 2
            for j in range(deep):
                if gone and j == 0: continue
                for u in range(up if not (gone and j == 1) else 1): o = o + m.at((cx + rg.normal() * .0012, y + .001 + u * (h + .0008), zfront - d / 2 - .004 - j * (d + .004) - (rg.random() * .006)), rot(1, rg.normal() * 2.2))
            x += w + .005 + rg.random() * .003
        x += .006
    LOW[0] = False; return o
def put(Y, m, name='stock'): Y.mesh(m, name, fix=False, sharp=38)
GON = (.150, .415, .680, .945, 1.194); WAL = (.150, .502, .854, 1.206, 1.558, 1.884)
def bayfull(ys, zs, lists, rooms, sides=(1,), **k):
    def f(Y):
        for s in sides:
            o = M()
            for y, z, l, r in zip(ys, zs, lists, rooms): o = o + row(l, -.478, .478, y, z, room=r, **k)
            put(Y, o if s > 0 else o.at((0, 0, 0), rot(1, 180)))
    return f
gz = (.465, .398, .398, .398, .398); gr = (.23, .23, .23, .215, .24); wz = (.465,) + (.398,) * 5; wr = (.31, .31, .31, .31, .29, .24)
STOCK = {'it.stock.tins': bayfull(GON, gz, (('dogfood', 'flour', 'sugar'), ('beans', 'soup'), ('psauce', 'curry', 'beans'), ('pasta', 'noodles', 'soup'), ('ketchup', 'brown', 'coffee')), gr), 'it.stock.cupboard': bayfull(GON, gz, (('sugar', 'flour', 'squash'), ('tea', 'coffee', 'crackers'), ('biscuits', 'crackers', 'noodles'), ('psauce', 'curry', 'pasta'), ('tea', 'biscuits', 'coffee')), gr),
    'it.stock.crisps': bayfull(GON, gz, (('cola', 'belta', 'limey'), ('cr_salt', 'cr_onion', 'cr_vin', 'cr_prawn'), ('cr_onion', 'cr_salt', 'jelly'), ('cr_vin', 'cr_prawn', 'cr_salt'), ('jelly', 'marra', 'nutty', 'ducker')), gr), 'it.stock.clean': bayfull(GON, gz, (('washing', 'bleach') if False else ('sugar', 'dogfood'), ('washup', 'shampoo'), ('shampoo', 'shower', 'tooth'), ('plasters', 'tooth', 'shower'), ('washup', 'shower', 'plasters')), gr),
    'it.stock.wall_food': bayfull(WAL, wz, (('squash', 'cereal'), ('cereal',), ('bread', 'cereal'), ('tea', 'coffee', 'biscuits', 'sugar'), ('pasta', 'psauce', 'curry', 'flour'), ('beans', 'soup', 'noodles')), wr), 'it.stock.wall_house': bayfull(WAL, wz, (('washing',), ('bleach', 'washing'), ('looroll', 'bleach'), ('washup', 'bleach', 'shampoo'), ('shampoo', 'shower', 'tooth', 'plasters'), ('dogfood', 'plasters', 'tooth')), wr),
    'it.stock.wall_booze': bayfull(WAL, wz, (('cider', 'ale'), ('cider', 'squash'), ('ale', 'cider'), ('ale', 'lager'), ('lager', 'energy', 'ale'), ('lager', 'cola')), wr)}
def chiller(Y):
    o = M()
    for x0, x1 in ((-1.24, -.01), (.01, 1.24)): o = o + row(('milk', 'milk_b'), x0, x1, .497, .335, deep=2) + row(('butter', 'cheese', 'bacon') if x0 < 0 else ('bacon', 'eggs'), x0, x1, .785, .212, room=.20) + row(('cheese', 'butter') if x0 < 0 else ('cola', 'water', 'cola_d'), x0, x1, 1.062, .162, room=.20) + row(('energy', 'belta', 'limey') if x0 < 0 else ('water', 'cola'), x0, x1, 1.342, .112, room=.19) + row(('water', 'cola') if x0 < 0 else ('limey', 'belta', 'cola_d'), x0, x1, 1.603, .060, room=.16)
    put(Y, o)
def fridge(Y): put(Y, sum((row(l, -.285, .285, y, .215, deep=3, room=.0, sold=.18) for y, l in zip((.162, .427, .760, 1.094, 1.427), (('squash', 'cider') if False else ('water',), ('water', 'squash') if False else ('water', 'cola'), ('energy', 'lager'), ('cola', 'belta', 'limey'), ('cola_d', 'energy')))), M()))
def sweets(Y): put(Y, sum((row(l, x0, x1, y, z, deep=3, sold=.1, room=.06) for y, z in ((.307, .27), (.507, .22), (.707, .17)) for x0, x1, l in ((-.90, -.02, ('marra', 'nutty', 'jelly')), (.02, .90, ('ducker', 'marra', 'jelly')))), M()))
def frozen(Y):
    o = M()
    for cx in (-.37, 0, .37):
        for k in range(16): n = ('peas', 'chips')[int(rg.integers(2))]; o = o + item(n).at((cx + rg.uniform(-.05, .05), .43 + .016 * k + .01, -.20 + .055 * (k % 8) + .02), rot(0, -78 + rg.uniform(-8, 8)) @ rot(2, rg.uniform(-9, 9)), .86 if n == 'chips' else 1)
    put(Y, o)
def newsrack(Y):
    """a stepped rack of papers and magazines by the door"""
    steel = 'METAL:.16,.16,.17'
    for s in (1, -1): Y.plate(fillet([(-.20, 0), (.24, 0), (.24, .30), (-.02, 1.38), (-.20, 1.38)], .02), s * .46, s * .44, steel, .003, 'zy', name='side')
    Y.box((-.44, .0, -.20), (.44, 1.38, -.185), steel, .002)
    for k, (y, z) in enumerate(((.20, .22), (.46, .155), (.72, .09))): Y.plate([(z - .22, y + .10), (z, y - .02), (z + .004, y + .04), (z, y + .042), (z - .005, y - .010), (z - .22, y + .108)], -.44, .44, steel, .0015, 'zy', name='tray'); o = M(); R = rot(0, 28.6); [o.__iadd__(0) if False else None for _ in ()]; ls = ('echo', 'daily', 'racing'); o = sum((paper_(ls[(i + k) % 3], int(rg.integers(4, 11))).at(((i - 1) * .292, y + .048, z - .112), R) for i in range(3)), M()); put(Y, o, 'papers')
    for y, z in ((.92, .075), (1.10, .030)): Y.plate([(z - .02, y), (z + .016, y), (z + .016, y + .05), (z + .013, y + .05), (z + .013, y + .004), (z - .02, y + .004)], -.44, .44, steel, .001, 'zy'); ls = ('mag_car', 'mag_dog', 'mag_tv', 'mag_car'); put(Y, sum((item(ls[(i + int(y * 10)) % 4]).at((-.33 + .22 * i, y + .006, z - .012 + j * .006), rot(0, -14)) for i in range(4) for j in range(2)), M()), 'magazines')
MAKES = {**{'it.' + n: (lambda Y, n=n: put(Y, item(n), n)) for n in G}, **STOCK, 'it.stock.chiller': chiller, 'it.stock.fridge': fridge, 'it.stock.sweets': sweets, 'it.stock.frozen': frozen, 'fit.newsrack': newsrack}
