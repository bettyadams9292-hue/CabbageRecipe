"""What makes a shop a shop and not a room with shelves in it: offers clipped to the shelves, signs on chains, notices, mats, boxes half unpacked, cages waiting to be emptied, what's on the ceiling. And shelves
filled for the chains (trade.fill_*, on trade.py's labels) and for hardware (shop.fill_*). Fills stand in fittings.py's fittings. Labels: shop_art.py. Fronts at +z; wall things back at z = 0 at their real height; hung
things hang from y = 0 down."""
from trade import *
import trade as T1, shop_art, goods as Gd
rg = np.random.default_rng(909)
def on(sheet, fn):
    def f(*a, **k):
        old = Gd.A; Gd.A = sheet
        try: return fn(*a, **k)
        finally: Gd.A = old
    return f
pic, bottle, box, packet, around = [on(shop_art, q) for q in (Gd.face_, Gd.bottle, Gd.box, Gd.packet, Gd.around)]
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Signs/posters')); import posters as Post
CARD, KRAFT, WIRE = 'PADDING:.50,.49,.46', 'PADDING:.34,.21,.11', 'METAL:.55,.55,.55'
def board_(pic, n, c, w, h, t=.004, crop=(0, 0, 1, 1), back=True, mat=CARD, tilt=0):
    """a printed board, both sides of it"""
    m = bit(w, h, t, .001, mat) + pic(n, (0, 0, t / 2 + .0006), (1, 0, 0), (0, 1, 0), w, h, crop); m = m + pic(n, (0, 0, -t / 2 - .0006), (-1, 0, 0), (0, 1, 0), w, h, crop) if back else m; return m.at(c, rot(2, tilt) if tilt else None) if tilt else m.at(c)
board = lambda *a, **k: board_(pic, *a, **k)
def put(Y, m, name='stock', sharp=45): Y.mesh(m, name, fix=False, sharp=sharp)
# ------------------------------------------------------------------------------------------ shelves filled
def fill(rows, kinds, ys, zs, depth=.30, half=.478, sold=.07):
    """rows: what goes on each shelf, by name; kinds: how each is made and how many high it'll stack. Two or three facings of a thing, then the next, all the way back"""
    def f(Y):
        Gd.LOW[0] = True; o = M(); size = {}
        for names, y, z in zip(rows, ys, zs):
            x = -half; i = int(rg.integers(3)); stuck = 0
            while x < half - .03 and stuck < len(names) + 1:
                n = names[i % len(names)]; i += 1; mk, high = kinds[n]
                if n not in size: q = mk(); size[n] = (q, q.v.min(0), q.v.max(0))
                q, a, b = size[n]; w, d, h = b[0] - a[0], b[2] - a[2], b[1]
                if x + w > half + .004: stuck += 1; continue
                stuck = 0
                for _ in range(max(1, int(rg.integers(2, 4)) if w < .16 else 1 + int(rg.integers(2)))):
                    if x + w > half + .004: break
                    gone = rg.random() < sold
                    for j in range(max(1, int(depth / (d + .006)))):
                        if gone and j == 0: continue
                        for u in range(high if not (gone and j == 1) else 1): o = o + q.at((x - a[0] + rg.normal() * .0015, y + .001 + u * (h + .001), z - .006 - b[2] - j * (d + .006) - rg.random() * .006), rot(1, rg.normal() * 1.8))
                    x += w + .005 + rg.random() * .004
                x += .010
        put(Y, o); Gd.LOW[0] = False
    return f
t_ = lambda fn, *a, **k: (lambda: on(trade_art, fn)(*a, **k)); s_ = lambda fn, *a, **k: (lambda: on(shop_art, fn)(*a, **k))
PETS = dict(treats=(t_(Gd.packet, 'treats', .125, .185, .045), 1), dental=(t_(Gd.box, 'dental', .115, .15, .05), 1), squeak=(t_(Gd.box, 'squeak', .12, .15, .08), 1), flea=(t_(Gd.box, 'flea', .085, .115, .04), 2), poobags=(t_(Gd.box, 'poobags', .07, .085, .07), 2), muckypup=(t_(Gd.bottle, 'muckypup', .036, .22, lo=.08, hi=.66), 1), pup=(t_(Gd.packet, 'kib_pup', .20, .285, .085, .016, 7, 1), 1), adult=(t_(Gd.packet, 'kib_adult', .20, .285, .085, .016, 7, 1), 1), big=(t_(Gd.packet, 'kib_big', .235, .30, .10, .016, 7, 1), 1),
    ball=(lambda: soft(.068, .068, .068, .033, 'BAG:.42,.50,.03', 5).at((0, .034, 0)), 2), bowl=(lambda: lathe([(0, 0), (0, .10), (.006, .105), (.055, .082), (.055, .076), (.012, .072), (.012, 0)], 18, 1, 'POLY:.05,.20,.34'), 3), bowl2=(lambda: lathe([(0, 0), (0, .085), (.005, .09), (.046, .070), (.046, .065), (.010, .062), (.010, 0)], 18, 1, STEEL), 4), bone=(lambda: bit(.15, .022, .030, .010, 'PADDING:.42,.30,.16').at((0, .018, 0)) + sum((soft(.036, .030, .036, .015, 'PADDING:.42,.30,.16', 3).at((s * .075, .018, e * .014)) for s in (1, -1) for e in (1, -1)), M()), 3), rope=(lambda: rod((-.13, .018, 0), (.13, .018, 0), .016, 'BAG:.46,.40,.28', 8) + sum((soft(.05, .05, .05, .022, c, 4).at((s * .11, .024, 0)) for s, c in ((1, 'BAG:.34,.04,.05'), (-1, 'BAG:.04,.16,.34'))), M()), 2), blanket=(lambda: soft(.30, .075, .22, .03, 'BAG:%s' % ('.20,.06,.08'), 5, (0, .004, 0)).at((0, .038, 0)), 3), blanket2=(lambda: soft(.30, .075, .22, .03, 'BAG:.07,.13,.20', 5, (0, .004, 0)).at((0, .038, 0)), 3))
GROW = {**{n: (t_(Gd.bottle, n, .036, .235, lo=.08, hi=.66), 1) for n in ('grow', 'bloom', 'root', 'calmag', 'ph_up', 'ph_down', 'scour', 'bugs')}, **{n + 'L': (t_(Gd.box, n, .145, .26, .10), 1) for n in ('grow', 'bloom', 'root')}, 'traps': (t_(Gd.box, 'traps', .16, .10, .03), 2), 'meter': (t_(Gd.box, 'meter', .10, .17, .05), 1), 'rock': (t_(Gd.box, 'rockwool', .24, .16, .16), 1), 'coco': (t_(Gd.packet, 'coco', .25, .30, .11, .016, 7, 1), 1), 'clay': (t_(Gd.packet, 'clay', .24, .30, .11, .016, 7, 1), 1),
    'lamp': (lambda: bit(.10, .28, .10, .002, 'PADDING:.45,.30,.03').at((0, .14, 0)) + bit(.101, .07, .101, .001, 'PADDING:.10,.03,.20').at((0, .17, 0)), 1), 'lampb': (lambda: bit(.10, .28, .10, .002, 'PADDING:.10,.20,.30').at((0, .14, 0)) + bit(.101, .07, .101, .001, 'PADDING:.55,.54,.50').at((0, .17, 0)), 1), 'pots': (lambda: sum((lathe([(0, 0), (0, .070), (.150, .095), (.152, .103), (.170, .103), (.170, .094), (.004, .066)], 16, 1, BLK).at((0, .024 * i, 0)) for i in range(4)), M()), 1), 'terr': (lambda: sum((lathe([(0, 0), (0, .060), (.120, .083), (.122, .092), (.145, .092), (.145, .082), (.004, .056)], 16, 1, 'CLAY:.34,.12,.05' if False else 'PADDING:.34,.13,.06').at((0, .022 * i, 0)) for i in range(4)), M()), 1), 'duct': (lambda: lathe([(y, .078 + .007 * (i % 2)) for i, y in enumerate(np.linspace(0, .15, 13))] + [(.15, .060), (.002, .060)], 18, 1, MYL), 1), 'fan': (lambda: bit(.25, .24, .20, .003, 'PADDING:.50,.49,.46').at((0, .12, 0)) + lathe([(0, 0), (.001, .085), (.0015, .090), (0, .094)], 20, 1, BLK).at((0, .125, .1005), rot(0, 90)), 1)}
CARS = dict(wax=(t_(Gd.bottle, 'wax', .034, .21, lo=.08, hi=.66), 1), spray=(t_(Gd.can, 'spray', .033, .20), 1), fresh=(t_(Gd.box, 'fresh', .11, .15, .025), 1), brakes=(t_(Gd.box, 'brakes', .19, .13, .12), 1), alloys=(t_(Gd.box, 'alloys', .22, .22, .12), 1), neon=(t_(Gd.box, 'neon', .30, .10, .07), 2), tint=(t_(Gd.box, 'tint', .30, .075, .075, (0, .25, 1, .55)), 2), sub=(t_(Gd.box, 'sub', .26, .24, .20), 1), exhaust=(t_(Gd.box, 'exhaust', .30, .13, .14), 1), plates=(t_(Gd.box, 'plates', .24, .10, .02), 2), cloths=(lambda: sum((soft(.17, .020, .13, .009, c, 4).at((0, .011 + .019 * i, 0)) for i, c in enumerate(('BAG:.45,.34,.03', 'BAG:.04,.16,.34', 'BAG:.30,.03,.05', 'BAG:.45,.34,.03', 'BAG:.04,.16,.34'))), M()), 2), sponge=(lambda: soft(.14, .07, .09, .018, 'PADDING:.52,.34,.04', 4).at((0, .036, 0)), 2), bucket=(lambda: sum((lathe([(0, 0), (0, .10), (.22, .125), (.225, .132), (.235, .132), (.235, .122), (.004, .096)], 18, 1, 'POLY:.32,.02,.02').at((0, .03 * i, 0)) for i in range(2)), M()), 1))
def rolled(n, r=.055, h=.05): c = on(shop_art, Gd.col)(n); return lambda: lathe([(-h / 2, .038), (-h / 2, r), (h / 2, r), (h / 2, .038)], 20, 1, c, True).at((0, r, 0), rot(1, 90)) + pic(n, (0, r * .5, r * .80), (1, 0, 0), (0, 1, 0), .03, .03)
def blister(n, w, h, thing): return lambda: bit(w, h, .002, .0006, CARD).at((0, h / 2, 0)) + pic(n, (0, h / 2, .0016), (1, 0, 0), (0, 1, 0), w - .002, h - .002) + thing.at((0, h * .36, .012))
HARD = dict(screws=(s_(Gd.box, 'screws', .115, .085, .075), 3), nails=(s_(Gd.box, 'nails', .115, .085, .075), 3), plugs=(s_(Gd.box, 'plugs', .10, .10, .05), 2), bulbs=(s_(Gd.box, 'bulbs', .13, .11, .065), 2), drill=(s_(Gd.box, 'drillbox', .30, .26, .12), 1), padlock=(lambda: blister('padlock', .10, .17, bit(.045, .04, .018, .004, BRASS) + ring((0, .024, 0), .015, .004, CHROME, 2, 12, 6))(), 1), glove=(s_(Gd.packet, 'gloves', .12, .22, .03, .008, 7, 1), 1), seed=(s_(Gd.box, 'seed', .17, .24, .06), 1), slug=(s_(Gd.bottle, 'slug', .045, .22, lo=.08, hi=.72), 1), filler=(lambda: around([(.008, .068), (.145, .078)], 'filler') + lathe([(0, 0), (0, .064), (.008, .068)], 16, 1, WHT) + lathe([(.145, .078), (.147, .084), (.165, .084), (.166, 0)], 16, 1, WHT), 1),
    squirt=(s_(Gd.can, 'squirt', .030, .21), 1), glue=(s_(Gd.bottle, 'glue', .033, .20, lo=.06, hi=.70), 1), sealant=(lambda: around([(.01, .025), (.215, .025)], 'sealant') + lathe([(0, 0), (0, .023), (.01, .025)], 12, 1, WHT) + lathe([(.215, .025), (.22, .008), (.28, .003), (.28, 0)], 12, 1, WHT), 1), gaffer=(lambda: lathe([(0, .038), (0, .060), (.05, .060), (.05, .038)], 20, 1, BLK, True) + sum((lathe([(.051, .038), (.051, .060), (.101, .060), (.101, .038)], 20, 1, c, True).at((0, .051 * i, 0)) for i, c in enumerate(('METAL:.42,.42,.42', 'POLY:.03,.12,.30'))), M()), 1), weed=(s_(Gd.bottle, 'weed', .055, .26, lo=.08, hi=.66), 1),
    paint=(lambda: on(goods_art, Gd.around)([(.01, .083), (.165, .083)], 'paint' if 'paint' in goods_art.ALL else goods_art.NAMES[0]), 1), rope=(lambda: sum((ring((0, .020 + .030 * i, 0), .085, .016, c, 1, 20, 6) for i, c in enumerate(('BAG:.03,.15,.34',) * 4)), M()), 1), torch=(lambda: lathe([(0, 0), (0, .032), (.03, .034), (.045, .020), (.17, .019), (.18, .016), (.18, 0)], 16, 1, 'POLY:.42,.24,.01'), 1), tub=(lambda: bit(.28, .16, .20, .01, 'CLEAR' if False else 'POLY:.03,.09,.25').at((0, .08, 0)) + bit(.285, .02, .205, .006, 'POLY:.50,.22,.01').at((0, .17, 0)), 1))
HARD['paint'] = (lambda: lathe([(0, 0), (0, .083), (.17, .083), (.172, .087), (.180, .087), (.181, .070), (.176, .066), (.176, 0)], 20, 1, 'METAL:.48,.48,.48') + lathe([(.02, .0835), (.155, .0835)], 20, 1, 'PADDING:.50,.47,.38') + lathe([(.06, .0838), (.11, .0838)], 20, 1, 'PADDING:.05,.07,.15'), 1)
W, WZ, G, GZ = Gd.WAL, Gd.wz, Gd.GON, Gd.gz; E_, EZ = (.150, .503, .857, 1.204), (.465, .398, .398, .398)
wallf, gonf, endf = [lambda rows, kinds, ys=ys, zs=zs, d=d: fill(rows, kinds, ys, zs, d) for ys, zs, d in ((W, WZ, .32), (G, GZ, .30), (E_, EZ, .31))]
FILLS = {
    'trade.fill_pets_a': wallf((('big',), ('adult', 'pup'), ('pup', 'adult'), ('treats', 'dental'), ('treats', 'flea', 'dental'), ('poobags', 'muckypup')), PETS), 'trade.fill_pets_b': wallf((('blanket', 'blanket2'), ('bowl', 'bowl2'), ('rope', 'ball', 'bone'), ('squeak', 'rope'), ('squeak', 'ball', 'bowl2'), ('blanket2', 'blanket')), PETS), 'trade.fill_pets_c': wallf((('pup', 'adult'), ('muckypup', 'flea'), ('dental', 'muckypup'), ('bone', 'treats'), ('poobags', 'flea'), ('treats',)), PETS),
    'trade.fill_petsmid_a': gonf((('pup', 'adult') if False else ('bowl', 'bowl2'), ('treats', 'dental'), ('bone', 'rope'), ('squeak', 'ball'), ('treats', 'poobags')), PETS), 'trade.fill_petsmid_b': gonf((('blanket', 'blanket2'), ('muckypup', 'flea'), ('treats', 'bone'), ('dental', 'poobags'), ('ball', 'squeak')), PETS), 'trade.fill_petsend': endf((('big',), ('treats',), ('treats', 'bone'), ('squeak', 'ball')), PETS),
    'trade.fill_grow_a': wallf((('growL', 'bloomL'), ('grow', 'bloom', 'root'), ('calmag', 'ph_up', 'ph_down'), ('grow', 'bloom'), ('scour', 'bugs', 'root'), ('traps', 'meter')), GROW), 'trade.fill_grow_b': wallf((('coco', 'clay'), ('fan', 'rock'), ('lamp', 'lampb'), ('lampb', 'lamp', 'meter'), ('terr', 'pots'), ('duct',)), GROW), 'trade.fill_growmid_a': gonf((('pots', 'terr'), ('rock', 'traps'), ('grow', 'root') if False else ('traps', 'meter'), ('meter', 'traps'), ('bloom', 'grow', 'calmag')), GROW), 'trade.fill_growend': endf((('coco',), ('growL', 'bloomL'), ('growL', 'rootL'), ('bugs', 'scour')), GROW),
    'trade.fill_car_a': wallf((('sub',), ('alloys', 'brakes'), ('exhaust', 'neon'), ('wax', 'spray'), ('spray', 'wax', 'fresh'), ('fresh', 'cloths')), CARS), 'trade.fill_car_b': wallf((('bucket',), ('brakes', 'exhaust'), ('cloths', 'sponge', 'wax'), ('tint', 'plates'), ('neon', 'tint'), ('spray',)), CARS), 'trade.fill_carend': endf((('bucket',), ('wax', 'sponge'), ('spray', 'cloths'), ('fresh', 'wax')), CARS),
    'shop.fill_tool_a': wallf((('paint',), ('paint', 'filler'), ('sealant', 'glue', 'squirt'), ('squirt', 'gaffer'), ('filler', 'glue'), ('paint',)), HARD), 'shop.fill_tool_b': wallf((('tub', 'drill'), ('drill',), ('screws', 'nails', 'plugs'), ('plugs', 'bulbs', 'screws'), ('padlock', 'glove', 'torch'), ('bulbs',)), HARD), 'shop.fill_tool_c': wallf((('rope', 'weed'), ('weed', 'slug'), ('seed', 'slug'), ('glove', 'seed'), ('slug', 'weed'), ('rope',)), HARD), 'shop.fill_toolmid_a': gonf((('tub', 'rope'), ('screws', 'nails'), ('nails', 'plugs'), ('screws', 'bulbs'), ('sealant', 'glue') if False else ('glue', 'squirt')), HARD), 'shop.fill_toolmid_b': gonf((('paint', 'filler'), ('bulbs', 'gaffer'), ('glove', 'torch'), ('padlock', 'plugs'), ('squirt', 'glue')), HARD), 'shop.fill_toolend': endf((('drill',), ('weed', 'seed'), ('padlock', 'torch'), ('squirt',)), HARD)}
g_ = lambda n, high=1: (lambda: on(goods_art, Gd.G[n])(), high)
FOOD = {n: g_(n, h) for n, h in dict(cr_salt=1, cr_onion=1, cr_vin=1, cr_prawn=1, cola=2, cola_d=2, belta=2, limey=2, water=1, ale=1, lager=1, cider=1, energy=1, beans=2, soup=2, dogfood=2, bread=1, tea=2, biscuits=4, cereal=1, washing=1, bleach=1, looroll=1, washup=1, jelly=1, noodles=2, pasta=1, psauce=1, curry=1, ketchup=1, brown=1, sugar=1, flour=1, coffee=1, squash=1, crackers=2, shampoo=1, shower=1, tooth=4, plasters=3, marra=4, nutty=4, ducker=4).items()}
def both(k, f, a, b): FILLS['it.stock.' + k] = f(a, FOOD); FILLS['it.stock.' + k + '_b'] = f(b, FOOD)
both('tins', gonf, (('dogfood', 'flour'), ('beans', 'soup'), ('psauce', 'curry'), ('pasta', 'noodles'), ('ketchup', 'brown', 'coffee')), (('squash',), ('soup', 'beans', 'dogfood'), ('noodles', 'sugar'), ('curry', 'psauce', 'pasta'), ('brown', 'ketchup')))
both('cupboard', gonf, (('sugar', 'flour', 'squash'), ('tea', 'coffee'), ('biscuits', 'crackers'), ('psauce', 'pasta'), ('tea', 'biscuits')), (('cola', 'belta'), ('biscuits',), ('coffee', 'tea', 'sugar'), ('crackers', 'biscuits'), ('jelly', 'marra')))
both('crisps', gonf, (('cola', 'belta', 'limey'), ('cr_salt', 'cr_onion'), ('cr_vin', 'cr_prawn'), ('cr_onion', 'jelly'), ('marra', 'nutty', 'ducker')), (('water', 'cola_d'), ('cr_prawn', 'cr_vin', 'cr_salt'), ('jelly', 'cr_onion'), ('cr_salt', 'cr_vin'), ('ducker', 'jelly', 'marra')))
both('clean', gonf, (('bleach',), ('washup', 'shampoo'), ('shower', 'tooth'), ('plasters', 'tooth'), ('washup', 'shower')), (('bleach', 'washup'), ('tooth', 'plasters'), ('shampoo', 'shower'), ('washup',), ('plasters', 'shampoo')))
both('wall_food', wallf, (('squash', 'cereal'), ('cereal',), ('bread', 'sugar'), ('tea', 'coffee', 'biscuits'), ('pasta', 'psauce', 'curry'), ('beans', 'soup', 'noodles')), (('dogfood', 'flour'), ('bread',), ('cereal', 'crackers'), ('beans', 'soup'), ('cr_salt', 'cr_onion', 'cr_vin'), ('coffee', 'tea')))
both('wall_house', wallf, (('washing',), ('bleach', 'washing'), ('looroll', 'bleach'), ('washup', 'shampoo'), ('shower', 'tooth', 'plasters'), ('dogfood', 'plasters')), (('looroll',), ('washing',), ('washup', 'bleach'), ('tooth', 'shower'), ('shampoo', 'plasters'), ('looroll' if False else 'washup',)))
both('wall_booze', wallf, (('cider', 'ale'), ('cider',), ('ale', 'cider'), ('ale', 'lager'), ('lager', 'energy'), ('lager', 'cola')), (('lager',), ('ale',), ('cider', 'squash'), ('lager', 'ale'), ('ale',), ('energy', 'belta')))
FILLS['it.stock.end_a'] = endf((('cola',), ('cr_salt', 'cr_vin'), ('cr_onion', 'cr_prawn'), ('marra', 'ducker')), FOOD); FILLS['it.stock.end_b'] = endf((('beans', 'soup'), ('tea', 'biscuits'), ('coffee',), ('biscuits', 'crackers')), FOOD)
# ------------------------------------------------------------------------------------------ offers and signs
def offers(ns, n=3, ys=(.502, .854, 1.206, 1.558), z=.415):
    """cards clipped to the front of the shelves, sticking out where you'll catch them with your sleeve"""
    def f(Y):
        m = M()
        for i, k in enumerate(rg.choice(len(ys) * 4, n, False)):
            y, x = ys[k // 4], -.74 + .49 * (k % 4) + rg.uniform(-.08, .08); nm = ns[i % len(ns)]; w = rg.choice((.13, .16)); a = rg.uniform(-4, 4); m = m + bit(.018, .012, .020, .002, 'CLEAR' if False else WHT).at((x, y - .010, z + .006)) + bit(.010, .0015, .05, .0005, 'POLY:.55,.55,.55').at((x, y - .012, z + .03)) + board(nm, (0, 0, 0), w, w, .0015).at((x, y - .04, z + .052), rot(1, rg.uniform(-10, 10)) @ rot(2, a))
        put(Y, m, 'offers')
    return f
def topper(n):
    """a board along the top of a bay"""
    def f(Y): put(Y, sum((board(n, (-.66 + .66 * i, 2.345, .446), .24, .24, .004) for i in range(3)), M()) + bit(1.96, .02, .012, .003, BLK).at((0, 2.228, .446)), 'topper')
    return f
def hanging(n, k, w=1.25):
    """a sign over an aisle, on two chains"""
    def f(Y):
        h = w / 3; crop = (0, 1 - (k + 1) / 3, 1, 1 - k / 3); y = -.62 - h / 2; m = board(n, (0, y, 0), w, h, .016, crop, mat='POLY:.06,.06,.065') + bit(w + .02, .02, .026, .004, WIRE).at((0, y + h / 2 + .008, 0)); Y.mesh(m, 'sign', fix=False, sharp=40); ch = M()
        for s in (1, -1):
            for i in range(20): ch = ch + ring((0, 0, 0), .008, .0016, WIRE, 2, 8, 4).at((s * w * .42, -.015 - .030 * i, 0), rot(1, 90 * (i % 2)) @ np.diag([.7, 1.8, 1]))
            ch = ch + lathe([(0, .025), (-.004, .025), (-.010, .010), (-.014, 0)], 12, 1, WIRE).at((s * w * .42, 0, 0))
        put(Y, ch, 'chains')
    return f
def poster(n, w=.50, h=.50, y=1.62, frame=None):
    def f(Y):
        if frame: Y.box((-w / 2 - .02, y - h / 2 - .02, 0), (w / 2 + .02, y + h / 2 + .02, .014), frame, .004); put(Y, pic(n, (0, y, .0148), (1, 0, 0), (0, 1, 0), w, h), 'poster')
        else:   # paper, stuck up with tape, coming away at a corner
            c = V(0, y, .002); u = np.linspace(-.5, .5, 7); P = np.array([[(x * w, y + v * h, .0015 + .020 * max(0, x + v - .72) ** 1.2 * 8) for x in u] for v in u]); u0, v0, u1, v1 = shop_art.uv(n); U = np.array([[(u0 + (u1 - u0) * (x + .5), v0 + (v1 - v0) * (v + .5)) for x in u] for v in u]); m = Gd.grid(P, U); m = Gd.right(m, V(0, y, -5)); put(Y, m + sum((bit(.05, .018, .0006, .0002, 'POLY:.55,.50,.36').at((sx * w * .46, y + sy * h * .485, .0026), rot(2, 40 * sx * sy)) for sx, sy in ((-1, 1), (1, -1), (-1, -1))), M()), 'poster', 80)
    return f
ALU = 'METAL:.46,.47,.48'
def bill(n, w=.60, y=1.56, seed=0):
    """a poster stuck up: paper, a corner lifting, tape going yellow, never quite straight"""
    def f(Y):
        R = np.random.default_rng(len(n) * 7 + seed); h = w / .7074; u = np.linspace(-.5, .5, 11); lift = R.choice(4); sx, sy = (1, 1, -1, -1)[lift], (1, -1, 1, -1)[lift]; P = np.array([[(x * w, v * h, .0012 + .0016 * abs(math.sin(x * 7 + v * 5)) + .035 * max(0, x * sx + v * sy - .72) ** 1.3 * 6) for x in u] for v in u]); T_ = rot(2, R.uniform(-1.3, 1.3)); P = P @ T_.T + V(0, y, 0); a, b, c, d = Post.uv(n); U = np.array([[(a + (c - a) * (.5 - x), b + (d - b) * (v + .5)) for x in u] for v in u]); m = Gd.right(Gd.grid(P, U), V(0, y, -5)); put(Y, m, 'poster', 80)
        put(Y, sum((bit(.060, .019, .0005, .0002, 'POLY:.50,.44,.28').at(tuple(T_ @ V(x * w * .47, v * h * .485, .0045) + V(0, y, 0)), rot(2, 42 * x * v + R.uniform(-8, 8))) for x in (1, -1) for v in (1, -1) if (x, v) != (sx, sy)), M()), 'tape')
    return f
def framed(n, w=.60, y=1.58, mat=ALU, t=.022):
    """in a snap frame, mitred, behind a sheet of plastic"""
    def f(Y):
        h = w / .7074; a, b, c, d = Post.uv(n); Y.box((-w / 2 - t, y - h / 2 - t, 0), (w / 2 + t, y + h / 2 + t, .006), 'PLASTIC:.03,.03,.03', .002); Y.plate(box2(-w / 2 - t, -h / 2 - t, w / 2 + t, h / 2 + t, .002), .004, .017, mat, .004, 'xy', holes=[box2(-w / 2 + .003, -h / 2 + .003, w / 2 - .003, h / 2 - .003, .001)], seg=3, name='frame', move=lambda q: q + [0, y, 0]); put(Y, Gd.right(quad((0, y, .0066), V(-1, 0, 0), (0, 1, 0), w, h, 'POSTER', (a, b, c, d)), V(0, y, -5)), 'poster'); [Y.box((s * (w / 2 + t * .5) - .010, y + e * h * .3 - .012, .0165), (s * (w / 2 + t * .5) + .010, y + e * h * .3 + .012, .0195), 'METAL:.30,.30,.31', .001) for s in (1, -1) for e in (1, -1)]
    return f
def menu_(i, w=1.24, h=.826, y=2.34):
    def f(Y): a, b, c, d = Post.uvm(i); Y.box((-w / 2 - .03, y - h / 2 - .03, 0), (w / 2 + .03, y + h / 2 + .03, .055), BLK, .008); put(Y, Gd.right(quad((0, y, .0556), V(-1, 0, 0), (0, 1, 0), w, h, 'POSTER', (a, b, c, d)), V(0, y, -5)), 'menu')
    return f
def lightbox(n, w=.80, y=1.60): return framed(n, w, y, 'METAL:.05,.05,.055', .034)
def notices(ns, seed=1):
    """bits of paper by the door, put up by different people on different days"""
    R = np.random.default_rng(seed); at = [(-.26, 1.72), (.02, 1.76), (.25, 1.66), (-.22, 1.42), (.10, 1.44)]
    def f(Y): put(Y, sum((board(n, (0, 0, 0), s, s, .0012, back=False).at((x + R.uniform(-.01, .01), y + R.uniform(-.015, .015), .0015), rot(2, R.uniform(-3.5, 3.5))) for n, (x, y), s in zip(ns, at, (.21, .24, .19, .22, .25))), M()), 'notices')
    return f
# ------------------------------------------------------------------------------------------ on the floor
def mat(Y, w=1.35, d=.80, c='CARPET:.016,.016,.018', n=None):
    """a doormat: ribbed, with a rubber edge"""
    Y.plate(box2(-w / 2, -d / 2, w / 2, d / 2, .012), 0, .005, 'RUBBER', .002, 'xz', name='edge'); k = int(w / .022); Y.mesh(sum((bit(.014, .007, d - .07, .003, c).at((-w / 2 + .045 + (w - .09) * i / k, .0075, 0)) for i in range(k + 1)), M()), 'ribs', fix=False); n and None
def coir(Y): w, d = .90, .56; Y.plate(box2(-w / 2, -d / 2, w / 2, d / 2, .008), 0, .018, 'PADDING:.20,.13,.07', .005, 'xz', name='mat'); put(Y, pic('matty', (0, .0186, 0), (1, 0, 0), (0, 0, -1), w - .02, d - .02, (0, .19, 1, .81)), 'print')
def wetsign(Y):
    c = 'POLY:.52,.36,.01'; m = M()
    for s in (1, -1): R_ = rot(0, -14 * s); m = m + (bit(.28, .58, .010, .004, c).at((0, .30, 0)) + bit(.27, .05, .018, .006, c).at((0, .030, 0)) + pic('wet', (0, .33, .0056 * s), (s, 0, 0), (0, 1, 0), .25, .25)).at((0, 0, s * .145), R_)
    Y.mesh(m + rod((-.12, .575, 0), (.12, .575, 0), .010, c, 10), 'sign', fix=False, sharp=40)
def carton_(n, w, h, d, open=False, inside=None):
    """a box, taped; or with its flaps up and something in it"""
    if not open:
        m = bit(w, h, d, .004, KRAFT).at((0, h / 2, 0)); m = m + bit(.05, .0008, d + .002, .0003, 'POLY:.36,.25,.12').at((0, h + .0004, 0)); return m + sum((pic(n, c, r, (0, 1, 0), q - .01, h - .01, (0, .28, 1, .28 + .72 * min(1, h / q))) for c, r, q in (((0, h / 2, d / 2 + .0008), (1, 0, 0), w), ((0, h / 2, -d / 2 - .0008), (-1, 0, 0), w), ((w / 2 + .0008, h / 2, 0), (0, 0, -1), d), ((-w / 2 - .0008, h / 2, 0), (0, 0, 1), d))), M())
    t = .004; m = sum((bit(a, h, b, .001, KRAFT).at((x, h / 2, z)) for a, b, x, z in ((w, t, 0, d / 2), (w, t, 0, -d / 2), (t, d, w / 2, 0), (t, d, -w / 2, 0))), M()) + bit(w, t, d, .001, KRAFT).at((0, t / 2, 0)) + pic(n, (0, h / 2, d / 2 + .003), (1, 0, 0), (0, 1, 0), w - .01, h - .01, (0, .28, 1, .28 + .72 * min(1, h / w)))
    for s in (1, -1): a = rg.uniform(20, 60); L_ = d * .48; m = m + bit(w * .5, t * .8, d, .001, KRAFT).at((s * w * .25, 0, 0)).at((s * w / 2, h, 0), rot(2, s * -rg.uniform(20, 65))) + bit(w - .02, t * .8, L_, .001, KRAFT).at((0, 0, s * L_ / 2)).at((0, h, s * d / 2), rot(0, s * rg.uniform(15, 55)))
    return m + (inside(w, h, d) if inside else M())
def crisps_(w, h, d): Gd.LOW[0] = True; q = [on(goods_art, Gd.packet)(n) for n in ('cr_salt', 'cr_onion', 'cr_vin')]; Gd.LOW[0] = False; return sum((q[i % 3].at((-w / 2 + .11 + .17 * (i % 3), h - .17 + .01 * (i % 2), -d / 2 + .05 + .06 * (i // 3)), rot(2, rg.uniform(-8, 8))) for i in range(int(d / .065) * 3 - 2)), M())
def openbox(n, filler=None, w=.56, h=.34, d=.40):
    def f(Y): put(Y, carton_(n, w, h, d, True, filler), 'box')
    return f
def cartons(ns, seed=3):
    """a delivery nobody's put away"""
    def f(Y):
        R = np.random.default_rng(seed); put(Y, carton_(ns[0], .56, .36, .40).at((0, 0, 0), rot(1, 2)) + carton_(ns[1 % len(ns)], .50, .32, .38).at((.03, .362, .01), rot(1, -6)) + carton_(ns[2 % len(ns)], .44, .26, .34).at((-.05, .684, 0), rot(1, 9)) + carton_(ns[1 % len(ns)], .50, .32, .38).at((.60, 0, .02), rot(1, -4)) + carton_('ct_plain', .36, .24, .30).at((.58, .322, .02), rot(1, 14)), 'boxes')
    return f
def flat(Y):
    """flattened boxes, tied up for the bin"""
    m = sum((bit(.80 - .04 * i % .13, .62 + .03 * (i * 7 % 5), .007, .001, KRAFT).at((rg.normal() * .02, .34, .010 * i), rot(2, rg.normal() * 1.6)) for i in range(9)), M()); put(Y, (m + bit(.012, .70, .11, .001, WHT).at((.1, .345, .04)) + bit(.84, .012, .11, .001, WHT).at((0, .40, .04))).at((0, 0, .03), rot(0, -9)), 'cardboard')
def cage(ns):
    """a full delivery cage's load: stands in fit.rollcage"""
    def f(Y):
        o = M(); y = .205; k = 0
        while y < 1.50:
            h = float(rg.choice((.24, .28, .32))); x = -.33
            for w in ((.32, .32) if rg.random() < .6 else (.64,)): o = o + carton_(ns[k % len(ns)], w - .01, h, .66 - rg.random() * .08).at((x + w / 2, y, rg.normal() * .012), rot(1, rg.normal() * 1.5)); x += w + .008; k += 1
            y += h + .002
        put(Y, o, 'load')
    return f
def pallet(n, rows=3):
    """a pallet of it, in the middle of the floor because it's on offer"""
    def f(Y):
        P_ = WOODS['pine'][1]; [Y.box((-.50, .0, z - .05), (.50, .022, z + .05), P_, .003) for z in (-.34, 0, .34)]; [Y.box((x - .05, .022, z - .05), (x + .05, .10, z + .05), P_, .004) for x in (-.45, 0, .45) for z in (-.34, 0, .34)]; [Y.box((-.50, .10, -.39 + .157 * i - .048), (.50, .122, -.39 + .157 * i + .048), P_, .003) for i in range(6)]; o = M()
        for j in range(rows):
            for i in range(2):
                for k in range(2):
                    if j == rows - 1 and i == 1 and k == 1: continue
                    o = o + carton_(n, .47, .27, .37).at((-.24 + .48 * i, .124 + .272 * j, -.19 + .38 * k), rot(1, rg.normal() * 1.2))
        put(Y, o, 'boxes'); Y.mesh(rod((-.52, .0, .0), (-.52, 1.55, 0), .009, WIRE, 8), 'pole'); put(Y, board('three', (-.52 + .0, 1.50, .012), .34, .34, .004), 'card')
    return f
def dumpbin(n, things):
    """a wire bin of things at the end of the line"""
    def f(Y):
        m = M(); r = .30; h = .82
        for y in (.10, .36, .58, h): m = m + ring((0, y, 0), r, .005 if y < h else .008, WIRE, 1, 30, 6)
        for i in range(24): a = i * math.pi / 12; m = m + rod((r * math.cos(a), .0 if i % 6 == 0 else .10, r * math.sin(a)), (r * math.cos(a), h, r * math.sin(a)), .0026 if i % 6 else .007, WIRE, 5)
        Y.mesh(m, 'bin', fix=False); Gd.LOW[0] = True; q = [t() for t in things]; Gd.LOW[0] = False; o = lathe([(.40, 0), (.40, r * .97)], 20, 1, BLK)
        for i in range(46): a, e = rg.uniform(0, 6.28), math.sqrt(rg.random()) * .21; o = o + q[i % len(q)].at((e * math.cos(a), .44 + .30 * (i / 46) + .05 * (1 - e / .21), e * math.sin(a)), rot(1, rg.uniform(0, 360)) @ rot(0, rg.uniform(-80, 80)) @ rot(2, rg.uniform(-50, 50)))
        put(Y, o); put(Y, rod((0, h - .2, -r), (0, 1.28, -r), .006, WIRE, 8) + (lambda *a: board_(T1.pic if n == 'squeak' else pic, *a))(n, (0, 1.28, -r + .008), .30, .30, .004), 'card')
    return f
def aboard(n):
    """the board outside, chained to nothing"""
    def f(Y):
        m = M()
        for s in (1, -1): m = m + (bit(.62, 1.00, .018, .004, 'PLY:.05,.05,.055').at((0, .52, 0)) + pic(n, (0, .56, .0098 * s), (s, 0, 0), (0, 1, 0), .54, .54) + bit(.60, .05, .022, .004, WOODS['pine'][1]).at((0, .93, 0))).at((0, 0, s * .20), rot(0, -11.5 * s))
        Y.mesh(m, 'board', fix=False, sharp=40)
    return f
# ------------------------------------------------------------------------------------------ on the walls
def exitsign(Y): Y.box((-.17, 2.16, 0), (.17, 2.36, .045), WHT, .008); put(Y, pic('exit', (0, 2.26, .0458), (1, 0, 0), (0, 1, 0), .30, .17, (0, .22, 1, .80)), 'sign')
def extinguisher(Y):
    R_ = 'PAINT:.42,.012,.014'
    for x, k, r in ((-.11, R_, .080), (.13, 'GLOSS:.016,.016,.017', .066)): Y.turn([(0, 0), (0, r * .9), (.01, r), (.46, r), (.52, r * .7), (.55, .025), (.58, .022), (.58, 0)], (x, .10, .11), (0, 1, 0), R_, 28, 'bottle'); Y.turn([(.34, r + .0008), (.42, r + .0008)], (x, .10, .11), (0, 1, 0), k if k != R_ else CREAM, 28, 'band'); Y.mesh(bit(.03, .035, .14, .006, BLK).at((x, .705, .13)) + bit(.026, .010, .13, .003, CHROME).at((x, .735, .13), rot(0, -10)) + curve([(x + .01, .69, .15), (x + .06, .66, .19), (x + .085, .50, .16), (x + .080, .34, .14)], .010, BLK) + lathe([(0, .012), (.10, .022), (.10, 0)], 12, 1, BLK).at((x + .080, .24, .14)), 'head')
    Y.box((-.24, .02, .01), (.26, .10, .22), 'POLY:.30,.02,.02', .010); put(Y, board('fire', (0, 1.22, .003), .20, .28, .003, (.10, 0, .90, 1), back=False), 'sign')
def aidbox(Y): Y.box((-.15, 1.35, 0), (.15, 1.58, .10), 'POLY:.02,.24,.09', .016); put(Y, pic('aid', (0, 1.465, .1008), (1, 0, 0), (0, 1, 0), .18, .18), 'print')
def radiator(Y): pass
def flykiller(Y): Y.box((-.30, 2.05, 0), (.30, 2.36, .11), WHT, .012); Y.mesh(sum((rod((-.24, 2.14 + .12 * i, .085), (.24, 2.14 + .12 * i, .085), .013, 'BEACONB' if False else 'GLASSB' if False else 'POLY:.20,.30,.75', 12) for i in range(2)), M()) + sum((rod((-.27 + .03 * i, 2.08, .118), (-.27 + .03 * i, 2.33, .118), .0016, CHROME, 4) for i in range(19)), M()), 'bars', fix=False)
def pipes(Y):
    """what every shop's had added since it was built: conduit, a socket, a switch"""
    G_ = 'POLY:.52,.52,.50'; Y.mesh(rod((0, .32, .012), (0, 2.6, .012), .010, G_, 10) + rod((.10, 1.32, .012), (.10, 2.6, .012), .010, G_, 10) + sum((ring((x, y, .012), .012, .003, G_, 1, 12, 5) for x in (0, .10) for y in (.7, 1.5, 2.2) if not (x and y < 1)), M()), 'conduit', fix=False); Y.box((-.075, .26, 0), (.075, .346, .030), WHT, .005); [Y.box((x - .006, .315, .030), (x + .006, .330, .034), WHT, .001) for x in (-.03, .03)]; Y.box((.057, 1.24, 0), (.143, 1.326, .030), WHT, .005); Y.box((.088, 1.27, .030), (.112, 1.296, .036), WHT, .002)
# ------------------------------------------------------------------------------------------ on the ceiling
def smoke(Y): Y.turn([(0, 0), (0, .055), (-.012, .056), (-.016, .046), (-.034, .040), (-.040, .020), (-.041, 0)], (0, 0, 0), (0, 1, 0), WHT, 26, 'alarm'); Y.box((.024, -.030, -.003), (.030, -.026, .003), 'TAIL', .001)
def sprinkler(Y): Y.turn([(0, 0), (0, .035), (-.004, .034), (-.008, .012), (-.030, .010), (-.034, .016), (-.038, 0)], (0, 0, 0), (0, 1, 0), CHROME, 18); Y.turn([(-.050, .0), (-.050, .018), (-.052, .018), (-.052, 0)], (0, 0, 0), (0, 1, 0), BRASS, 14); Y.mesh(rod((-.010, -.036, 0), (-.010, -.052, 0), .002, BRASS, 5) + rod((.010, -.036, 0), (.010, -.052, 0), .002, BRASS, 5), 'frame', fix=False)
def vent(Y):
    """a square diffuser let into the ceiling, and the tiles round it gone grey"""
    for k, (r, y) in enumerate(((.298, -.006), (.235, -.014), (.170, -.020), (.105, -.025))): o_, i_ = box2(-r, -r, r, r, .004), box2(-r + .052, -r + .052, r - .052, r - .052, .004); Y.plate(o_, y - .003, y, WHT, .001, 'xz', holes=[i_], name='blade')
    Y.box((-.25, -.004, -.25), (.25, -.001, .25), BLK, .0005); Y.box((-.055, -.030, -.055), (.055, -.026, .055), WHT, .001)
def cassette(Y):
    """an air conditioner let into the ceiling, dripping or about to"""
    Y.plate(box2(-.42, -.42, .42, .42, .03), -.035, 0, WHT, .012, 'xz', seg=3, name='frame'); Y.plate(box2(-.24, -.24, .24, .24, .01), -.043, -.030, WHT, .004, 'xz', name='grille'); Y.mesh(sum((bit(.44, .002, .006, .0005, BLK).at((0, -.0438, -.21 + .030 * i)) for i in range(15)), M()), 'slots', fix=False); [Y.box((a - w / 2, -.042, b - d / 2), (a + w / 2, -.034, b + d / 2), 'POLY:.30,.31,.31', .003) for a, b, w, d in ((0, .33, .50, .07), (0, -.33, .50, .07), (.33, 0, .07, .50), (-.33, 0, .07, .50))]; Y.box((.30, -.040, .36), (.312, -.037, .372), 'HEAD', .001)
def duct(Y, r=.20, L=3.0):
    """spiral duct on its hangers, a grille in the side of it"""
    st = 'GALV'; n = 40; Y.mesh(tubeq([(0, -.42, -L / 2 + L * i / n) for i in range(n + 1)], np.array([r + (.004 if i % 3 == 0 else 0) for i in range(n + 1)]), 26, st), 'duct', sharp=60); [Y.mesh(lathe([(-.02, r + .002), (-.02, r + .012), (.02, r + .012), (.02, r + .002)], 30, 1, st, True).at((0, -.42, z), rot(1, 90)) + rod((r * .9, 0, z), (r * .9, -.34, z), .004, WIRE, 6) + rod((-r * .9, 0, z), (-r * .9, -.34, z), .004, WIRE, 6), 'hanger') for z in (-L / 2 + .25, L / 2 - .25)]; Y.box((r - .03, -.50, -.30), (r + .025, -.34, .30), WHT, .004); Y.mesh(sum((bit(.004, .010, .56, .001, BLK).at((r + .0262, -.486 + .022 * i, 0)) for i in range(7)), M()), 'slots', fix=False)
def speaker(Y): Y.turn([(0, 0), (0, .10), (-.006, .10), (-.010, .09), (-.008, .0)], (0, 0, 0), (0, 1, 0), WHT, 30); Y.mesh(sum((lathe([(-.0102, 0), (-.0102, .003)], 6, 0, BLK).at((.014 * i, 0, .014 * j)) for i in range(-5, 6) for j in range(-5, 6) if i * i + j * j < 30), M()), 'holes', fix=False)
def bunting(Y, L=3.2):
    """little flags on a string, left up since the jubilee"""
    cs = ('CARPET:.32,.02,.03', 'CARPET:.50,.49,.45', 'CARPET:.03,.08,.28', 'CARPET:.48,.34,.03'); P = [V(-L / 2 + L * t, -.06 - .22 * 4 * t * (1 - t), 0) for t in np.linspace(0, 1, 19)]; m = tubeq(P, .0025, 5, WHT)
    for i in range(18): a, b = P[i], P[i + 1]; c = (a + b) / 2 + V(0, -.17, .012 * math.sin(i * 2.3)); q = M([tuple(a + (b - a) * .08), tuple(b - (b - a) * .08), tuple(c)], [(0, 1, 2)], cs[i % 4]); m = m + q + M([tuple(v - V(0, 0, .0008)) for v in q.v], [(2, 1, 0)], cs[i % 4])
    Y.mesh(m, 'bunting', fix=False)
# ------------------------------------------------------------------------------------------ on the counter
def counterbits(k):
    def f(Y):
        if k == 'a':   # chews in tubs, a charity bear's box, a pen on a string
            for i, c in enumerate(('POLY:.45,.05,.08', 'POLY:.06,.28,.10', 'POLY:.45,.30,.03')): x = -.20 + .14 * i; Y.turn([(0, 0), (0, .055), (.13, .058), (.135, .050)], (x, 0, 0), (0, 1, 0), 'CLEAR', 24, 'tub'); Y.turn([(.004, 0), (.004, .050), (.09, .052), (.10, 0)], (x, 0, 0), (0, 1, 0), c, 20, 'sweets'); Y.turn([(.135, .060), (.155, .060), (.158, 0)], (x, 0, 0), (0, 1, 0), 'POLY:.35,.02,.03', 24, 'lid')
            put(Y, box('quid', .11, .15, .09).at((.24, 0, .01), rot(1, -14)), 'box')
        elif k == 'b':   # a spinner of lighters and keyrings
            Y.turn([(0, 0), (0, .09), (.012, .09), (.016, .012), (.40, .010), (.41, 0)], (0, 0, 0), (0, 1, 0), BLK, 26); m = M(); cs = ('GLOSS:.40,.02,.03', 'GLOSS:.03,.14,.40', 'GLOSS:.45,.32,.02', 'GLOSS:.03,.25,.08', 'GLOSS:.45,.45,.43')
            for j, y in enumerate((.10, .20, .30)):
                m = m + ring((0, y, 0), .075, .002, CHROME, 1, 24, 5)
                for i in range(10): a = i * .628 + j * .3; m = m + bit(.022, .060, .010, .004, cs[(i * 3 + j) % 5]).at((.080 * math.cos(a), y - .034, .080 * math.sin(a)), rot(1, 90 - math.degrees(a))) + bit(.018, .010, .009, .002, CHROME).at((.080 * math.cos(a), y + .001, .080 * math.sin(a)), rot(1, 90 - math.degrees(a)))
            Y.mesh(m, 'lighters', fix=False)
        else: put(Y, sum((board(n, (0, .13, 0), .17, .24, .003, (.15, 0, .85, 1)).at((x, 0, z), rot(1, a) @ rot(0, -12)) for n, x, z, a in (('newin', -.11, 0, 8), ('cards', .09, .02, -10))), M()) + bit(.40, .012, .14, .004, 'CLEAR' if False else BLK).at((0, .006, .0)), 'leaflets')
    return f
MAKES = {**FILLS, **{'shop.' + k: v for k, v in dict(offers_food=offers(('half', 'three', 'quid', 'twofer'), 4), offers_b=offers(('sale_wob', 'newin', 'clear'), 3), offers_mid=offers(('quid', 'twofer', 'half'), 3, (.415, .680, .945)), topper_half=topper('half'), topper_new=topper('newin'), topper_three=topper('three'),
    sign_scran=hanging('d_pet', 0), sign_treats=hanging('d_pet', 1), sign_beds=hanging('d_pet', 2), sign_food=hanging('d_food', 0), sign_house=hanging('d_food', 1), sign_booze=hanging('d_food', 2), sign_feed=hanging('d_grow', 0), sign_lights=hanging('d_grow', 1), sign_pots=hanging('d_grow', 2), sign_tyres=hanging('d_car', 0), sign_body=hanging('d_car', 1), sign_noise=hanging('d_car', 2), sign_hand=hanging('d_tool', 0), sign_power=hanging('d_tool', 1), sign_garden=hanging('d_tool', 2), sign_fixings=hanging('d_tool2', 0), sign_timber=hanging('d_tool2', 1), sign_keys=hanging('d_tool2', 2), sign_chilled=hanging('d_all', 0), sign_tills=hanging('d_all', 1), sign_offers=hanging('d_all', 2),
    **{'post_' + n: bill(n) for n in Post.NAMES}, **{'post_' + n + '_f': framed(n) for n in Post.NAMES}, **{'post_' + n + '_l': lightbox(n) for n in ('loud', 'cola', 'lamp', 'scran', 'graft')}, **{'post_' + n + '_x': framed(n, 1.35, 2.55, 'METAL:.05,.05,.055', .03) for n in ('scran', 'fetch', 'groom', 'loud', 'lamp', 'feed', 'graft')}, post_gnome_s=bill('gnome', .24, 1.5, 3), card_half=poster('half', .55, .55, 1.65), card_sale=poster('clear', .55, .55, 1.65), staffad=poster('staff', .34, .34, 1.6, WOODS['oak'][1]),
    notes_a=notices(('hours', 'licence', 'nocash', 'cards', 'cctv')), notes_b=notices(('hours', 'refund', 'cctv', 'cards'), 2), notes_c=notices(('hours', 'licence', 'nocash'), 4), staffonly=poster('staffonly', .26, .26, 1.62, WHT), cardsad=poster('cards', .62, .62, 1.5, WOODS['pine'][1]),
    mat=mat, coir=coir, wetsign=wetsign, open_crisp=openbox('ct_crisp', crisps_), open_pet=openbox('ct_pet'), open_tool=openbox('ct_tool'), open_grow=openbox('ct_grow'), boxes_food=cartons(('ct_cola', 'ct_bean', 'ct_crisp')), boxes_pet=cartons(('ct_pet',)), boxes_tool=cartons(('ct_tool', 'ct_plain')), boxes_grow=cartons(('ct_grow', 'ct_plain')), cardboard=flat, cage_food=cage(('ct_cola', 'ct_bean', 'ct_crisp', 'ct_plain')), cage_pet=cage(('ct_pet', 'ct_plain')), cage_tool=cage(('ct_tool', 'ct_plain')), cage_grow=cage(('ct_grow',)), pallet_cola=pallet('ct_cola'), pallet_bean=pallet('ct_bean', 4), pallet_pet=pallet('ct_pet'), pallet_tool=pallet('ct_tool'),
    aboard_open=aboard('hours'), aboard_sale=aboard('clear'), aboard_bean=aboard('twofer'), exit=exitsign, extinguisher=extinguisher, aidbox=aidbox, flykiller=flykiller, conduit=pipes, smoke=smoke, sprinkler=sprinkler, vent=vent, cassette=cassette, duct=duct, speaker=speaker, bunting=bunting, counter_a=counterbits('a'), counter_b=counterbits('b'), counter_c=counterbits('c')).items()},
    'trade.dump_toys': dumpbin('squeak', [PETS[k][0] for k in ('ball', 'bone', 'rope')]), 'shop.dump_tool': dumpbin('quid', [HARD[k][0] for k in ('torch', 'glove', 'gaffer')])}
MAKES.update({'home.post_box': bill('fight'), 'home.post_band': bill('gig'), 'home.post_car': bill('loud'), 'home.post_ball': bill('footy'), 'trade.pet_post': framed('scran', .62), 'trade.hydro_post': framed('lamp', .62), 'trade.menu_chippy': menu_(0), 'trade.menu_kebab': menu_(1), 'trade.menu_pizza': menu_(2)})
