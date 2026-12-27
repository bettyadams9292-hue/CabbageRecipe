#!/usr/bin/env python3
"""The pub, shops, gyms, casino, police station and cellars as real floor plans (Resources/Data/public_plans.json).

Same format as houses.py: x along the shopfront, z from the street wall back, metres. Each place is laid out by hand: a
sales floor or bar, somewhere for the staff, and the way out where the street has it. Every station, till, pickup and
entry the game had is kept by name; only where it stands changes. Run: python3 Tools/Interiors/places.py [names]
"""
import copy, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import houses as H
from houses import Plan, Furnisher, SIZE, hit, IN
import numpy as np
LV = H.LEVELS['levels']
SIZE.update({'furniture:storage_bench': (.5, .22), 'bar': (3.0, .42), 'bar_flap': (.05, .95), 'fruit_machine': (.35, .3), 'slot_machine': (.36, .3), 'jukebox': (.42, .3), 'dj_booth': (1.0, .4), 'pub_table': (.42, .42), 'furniture:round_table': (.42, .42), 'furniture:wall_light': (.12, .08), 'furniture:trophy_cab': (.45, .22),
  'pool_table': (1.15, .65), 'decor:pubBooth': (.77, .38), 'decor:highTable': (.36, .36), 'decor:pubStool': (.18, .18), 'decor:pubDartboard': (.34, .05), 'decor:wallClock': (.25, .05), 'decor:chalkboardMenu': (.4, .22), 'decor:kegRack': (.6, .34), 'drum': (.3, .3), 'decor:milkCrate': (.22, .18), 'crates': (.5, .5), 'pallets': (.6, .5),
  'shop_counter': (1.1, .36), 'shop_shelf': (1.0, .22), 'grow_shelf': (1.0, .24), 'shop_rail': (.75, .28), 'mannequin': (.22, .22), 'changing_booth': (.6, .6), 'barber_station': (.55, .18), 'barber_chair': (.32, .36), 'decor:gymMirror': (.75, .05), 'decor:waitingSofa': (.88, .4), 'tattoo_bed': (.9, .35), 'flash_wall': (1.3, .05),
  'display_cabinet': (.8, .25), 'glass_counter': (1.1, .3), 'tv': (.5, .22), 'decor:arcadeCabinet': (.34, .4), 'decor:poorSafe': (.42, .4), 'decor:safeMedium': (.42, .4), 'bag': (.25, .25), 'boxing_ring': (2.6, 2.6), 'dojo_mat': (3.6, 2.6), 'wrestling_mat': (3.6, 2.6), 'bench': (.9, .2), 'gym_rack': (.8, .28), 'gym_prop:flat_bench': (.6, .25), 'gym_prop:incline_bench': (.55, .3),
  'gym_prop:plate_stack': (.22, .22), 'gym_prop:dumbbell_large': (.17, .17), 'gym_kit:speed_ball': (.3, .2), 'decor:squatRack': (.8, .6), 'decor:dumbbellRack': (.85, .28), 'equipment:tent_d': (.8, .6), 'equipment:led_array': (.6, .3), 'equipment:air_handler': (.5, .4), 'equipment:monitors': (.6, .3), 'equipment:cctv': (.14, .1), 'equipment:control': (.3, .08),
  'hydro_prop:vertical_tower': (.3, .3), 'hydro_prop:cannabis_plant': (.28, .28), 'hydro_prop:dwc_bucket': (.25, .25), 'casino_cage': (1.4, .4), 'prize_podium': (2.3, 1.15), 'roulette_table': (1.2, .6), 'blackjack_table': (1.05, .55), 'decor:pottedTree': (.4, .4), 'decor:f05_12': (1.0, .42), 'jewel_bust': (.2, .2), 'agent_window': (1.0, .15), 'agent_board': (.4, .06),
  'decor:policeCustodyDesk': (1.4, .5), 'decor:policeFingerprintStation': (.7, .36), 'decor:policePropertyStorage': (1.2, .3), 'decor:policeCustodyBench': (1.0, .24), 'decor:policeEvidenceTrolley': (.5, .32), 'decor:policeStaffLockers': (1.2, .28), 'decor:policeFilingCabinet': (.45, .33), 'decor:policeChargeDesk': (1.5, .5), 'decor:policeNoticeboard': (.8, .05), 'decor:policeCorridorBench': (1.1, .26),
  'vending': (.42, .36), 'cell_bunk': (.98, .36), 'plain_desk': (.7, .4), 'terminal_desk': (.7, .34), 'junk': (.7, .5), 'bike_stand': (.85, .3), 'cloak_rail': (.8, .2)})
for k, v in dict(corvo=(2.1, .95), regent=(2.35, 1.0), phantom=(2.3, 1.0), warden=(2.4, 1.0), b23_mini_e_mx=(.75, .3), b24_petrol_mx=(.95, .35), b25_supermoto=(.95, .35), b26_sportbike=(.95, .35), b27_cruiser=(1.05, .38), b28_delivery_moped=(.9, .33), b07_road_racer=(.85, .25), b10_mtb_hardtail=(.85, .25), b12_bmx=(.75, .25), b05_city_stepthrough=(.85, .25), b17_city_ebike=(.85, .25), b20_e_mtb=(.85, .25), b29_standup_escooter=(.55, .2), b30_seated_escooter=(.7, .25)).items(): SIZE['vehicle:' + k] = v
NOT_SOLID = {'decor:pubStool', 'cloak_rail', 'dojo_mat', 'wrestling_mat'}
HANG = dict(H.HANG, **{'decor:pubDartboard': 1.6, 'decor:wallClock': 2.25, 'furniture:wall_light': 2.0, 'decor:gymMirror': .3, 'flash_wall': None, 'agent_board': None, 'decor:policeNoticeboard': 1.0, 'equipment:cctv': 2.35, 'equipment:control': 1.5, 'gym_kit:speed_ball': None, 'cloak_rail': None})

class Place(Plan):
    def __init__(s, key, W, D, ceil=3.0, top='tiles', trim='#f1efe8'):
        super().__init__(key, W); s.D = D; s.base = LV[key]; s.ceil, s.top, s.trim = ceil, top, trim; s.signs, s.lamps, s.cell = [], [], None; s.used = set(); s.R = None; s.extra = {}
    def add(s, label, a, b, c, d, floor, wall, fix='panel', grid=4.5):
        r = s.room(label, 0, (a, b, c, d), floor=floor, wall=wall); r['fix'], r['grid'] = fix, grid; s.R = (a, b, c, d); s.room_ = r; return r
    def M(s, key, x, z, rot=0, **o):
        k, _, item = key.partition(':'); hw, hd = SIZE[key]; h = key in HANG
        q = dict(kind=k, x=round(x, 3), z=round(z, 3), rot=rot, size=[hw, hd], f=0, solid=not h and key not in H.FLAT and key not in NOT_SOLID)
        if item: q['item'] = item
        if h and HANG[key] is not None: q['wallY'] = HANG[key]
        q.update(o); s.props.append(q); return q
    def L(s, key, z, **o): return s.M(key, s.R[0] + IN + SIZE[key][1] + (0 if key in HANG else .02), z, 3, **o)
    def r(s, key, z, **o): return s.M(key, s.R[1] - IN - SIZE[key][1] - (0 if key in HANG else .02), z, 1, **o)
    def F(s, key, x, **o): return s.M(key, x, s.R[2] + IN + SIZE[key][1] + (0 if key in HANG else .02), 0, **o)
    def B(s, key, x, **o): return s.M(key, x, s.R[3] - IN - SIZE[key][1] - (0 if key in HANG else .02), 2, **o)
    def use(s, id, x, z, tab=None, who=None, n=0, **k):
        """Stand here to use it; who = (x, z, rot): where its keeper stands and which way they face."""
        same = [q for q in s.base['stations'] if q['id'] == id and (tab is None or q.get('tab') == tab)]; q = copy.deepcopy(same[n]); s.used.add(next(i for i, q0 in enumerate(s.base['stations']) if q0 is same[n]))
        q.update(x=x, z=z, f=0)
        if 'npc' in q:
            wx, wz, rot = who; q['npc'].update(dx=round(wx - x, 3), dz=round(wz - z, 3), rot=rot, **k)
        s.stations.append(q)
    def out(s, id, x, z, dx, dz, entry):
        e = next(e for e in s.base['exits'] if e['id'] == id); s.exits.append((e, x, z, dx, dz)); s.entries.append((entry, x + dx * .8, z + dz * .8, {(0, 1): 180, (0, -1): 0, (1, 0): 90, (-1, 0): -90}[(dx, dz)]))
    def shopfront(s, door, wd=1.0, hi=2.5, lo=.45, edge=.35):
        """Plate glass either side of the door, wall to wall."""
        s.door(0, 'x', 0, door, wd, 'shop', y1=2.25)
        for a, b in ((edge, door - wd / 2 - .16), (door + wd / 2 + .16, s.R[1] - edge)):
            if b - a > .7: s.window(0, 'x', 0, (a + b) / 2, b - a, lo, hi, 'shopfront')
        s.out('out', door, 0, 0, 1, s.base['entries'][0]['id'])
    def sign(s, text, x, z, rot, y=2.5, w=3.0, h=.42, bg='#101012', fg='#ffffff', glow=True): s.signs.append(dict(text=text, x=x, z=z, rot=rot, y=y, w=w, h=h, bg=bg, fg=fg, glow=glow))
    def staff(s, a, b, c, d, door, floor='concrete', kind='Stock room'):
        """Behind the shop: shelves of stock, boxes, a kettle's worth of desk."""
        keep = s.R, s.room_; s.add(kind, a, b, c, d, floor, 'w_white', 'strip'); s.door(0, 'x', c, door)
        for x in np.arange(a + 1.05, b - .9, 2.0):
            if abs(x - door) < 1.6 and d - c < 2.4: continue
            s.B('decor:storageRack', round(float(x), 2))
        far = b - .4 if door < (a + b) / 2 else a + .4
        s.M('decor:cardboardBox', far, c + .4, 0); s.R, s.room_ = keep

def f2(x): return round(float(x), 3)
def finish(p):
    b = p.base; lv = copy.deepcopy(b); left = [q['id'] + str(q.get('tab') or '') for i, q in enumerate(b.get('stations') or []) if i not in p.used]; assert not left, (p.key, 'stations left out', left)
    gone = {e['id'] for e in b['exits']} - {e[0]['id'] for e in p.exits}; assert not gone, (p.key, 'exits', gone); gone = {e['id'] for e in b['entries']} - {e[0] for e in p.entries}; assert not gone, (p.key, 'entries', gone)
    clean = lambda o: dict({k: v for k, v in o.items() if k != 'f'}, y=0)
    lv['bounds'] = dict(minX=-.3, maxX=f2(p.W + .3), minZ=-.3, maxZ=f2(p.D + .3)); lv['walls'] = []; lv['props'] = [clean(o) for o in p.props]; lv['stations'] = [clean(o) for o in p.stations]
    lv['entries'] = [dict(id=i, x=f2(x), z=f2(z), yaw=y, y=0, facing=1) for i, x, z, y in p.entries]; lv['exits'] = [dict(e, x=f2(x + dx * .5), z=f2(z + dz * .5), y=0, spot=True) for e, x, z, dx, dz in p.exits]
    for kind in ('containers', 'pickups', 'breakables'):
        for q in lv.get(kind) or []:
            assert (kind, q['id']) in p.extra, (p.key, kind, q['id']); q['x'], q['z'] = p.extra[(kind, q['id'])]
    for q in lv.get('encounters') or []: q['triggerX'] = p.extra[('encounters', q['id'])]
    lights = []; n = 0
    for r in p.rooms:
        a, bb, c, d = r['rects'][0]; nx, nz = max(1, round((bb - a) / r['grid'])), max(1, round((d - c) / r['grid']))
        for i in range(nx):
            for j in range(nz):
                w, dd = (bb - a) / nx, (d - c) / nz; warm = r['fix'] in ('pendant', 'chandelier', 'bulb')
                lights.append(dict(x=f2(a + w * (i + .5)), z=f2(c + dd * (j + .5)), y=0, f=0, room=r['label'], fix=r['fix'], colour=0xffd9a8 if warm else 0xfff4e6, intensity=10, range=round(min(9.5, np.hypot(w, dd) + 2.2), 1), shade=(i + j) % 2 == 0))
    lv['lights'] = lights
    lv['house'] = dict(H=p.ceil, rise=p.ceil + .3, public=True, top=p.top, trim=p.trim, signs=p.signs, rooms=[{k: r[k] for k in ('id', 'label', 'f', 'rects', 'floor', 'wall')} for r in p.rooms],
                       walls=[{k: (f2(v) if isinstance(v, float) else v) for k, v in w.items()} for w in p.walls()], doors=p.doors, windows=p.windows, stairs=[])
    if p.cell: lv['house']['cell'] = p.cell
    return lv

def check(p):
    F = Furnisher(p, 0, {}); bad = []
    boxes = []; seats = []
    for o in p.props:
        hw, hd = o['size']; hw, hd = (hd, hw) if o['rot'] & 1 else (hw, hd); b = (o['x'] - hw, o['x'] + hw, o['z'] - hd, o['z'] + hd); name = o.get('item') or o['kind']; rid = p.at(0, o['x'], o['z'])
        if rid is None: bad.append(f'{name} outside'); continue
        r = next(r for r in p.rooms if r['id'] == rid)
        if not F.inside(r, b): bad.append(f"{name} through a wall at {o['x']},{o['z']}")
        if o['solid']:
            for n2, b2 in boxes:
                if hit(b, b2, .015): bad.append(f'{name} in {n2} at {o["x"]},{o["z"]}')
            boxes.append((name, b)); F.solid[rid].append(b)
            seat = H.ownseat(o)
            if seat: seats.append((name + "'s own chair", seat, o))
            for k in F.keep[rid]:
                if hit(b, k, .3): bad.append(f'{name} in a doorway at {o["x"]},{o["z"]}')
    for n1, b1, o1 in seats:
        for n2, b2 in boxes:
            if hit(b1, b2, .02) and not hit(b2, (o1['x'] - .01, o1['x'] + .01, o1['z'] - .01, o1['z'] + .01)): bad.append(f"{n1} in {n2} at {o1['x']},{o1['z']}")
    for r in p.rooms: F.pts[r['id']] = [q for q in F.pts[r['id']] if not any(d['kind'] == 'plain' and abs(q[0] - (d['a'] if d['ax'] == 'x' else d['c'])) < .6 and abs(q[1] - (d['c'] if d['ax'] == 'x' else d['a'])) < .6 for d in p.doors)]
    for q in p.stations:
        rid = p.at(0, q['x'], q['z'])
        if rid is None: bad.append('use ' + q['id'] + ' outside'); continue
        F.pts[rid].append((q['x'], q['z']))
    for r in p.rooms:
        if F.pts[r['id']] and not F.walkable(r):
            one = [q for q in F.pts[r['id']] if not F.walkable(r, pts=[F.pts[r['id']][0], q])]; bad.append(f"{r['label']}: can't get to {[(f2(a), f2(b)) for a, b in one]}")
    return bad

# ------------------------------------------------------------------------------------------------ the places
def pub():
    p = Place('pub', 15, 18, 3.3, 'plaster', '#3a2416'); wall = 'paint|#8e5244|#7a4438'
    p.add('Bar', 0, 15, 0, 12.2, 'pubcarpet', wall, 'pendant', 3.9); p.door(0, 'x', 0, 7.5, 1.0, 'front', y1=2.1); p.out('out', 7.5, 0, 0, 1, 'door')
    for x in (2.2, 4.9, 10.1, 12.8): p.window(0, 'x', 0, x, 1.7, .95, 2.6)
    p.M('bar', 7.4, 9.9, 2, toWall=2.25); p.M('bar_flap', 4.36, 11.2, 0); p.M('bar_flap', 10.44, 11.2, 0); p.use('bar', 7.4, 8.95, who=(7.4, 10.85, 2)); p.extra[('containers', 'pub_till')] = (9.4, 8.95)
    p.sign('WEATHERSPOONS', 7.4, 12.15, 2, 2.95, 3.6, .4, '#1a0a04', '#e8c040')
    for z in (2.4, 5.4): p.L('decor:pubBooth', z); p.M('pub_table', 1.55, z)
    p.L('furniture:armchair', 8.0); p.use('contact', 2.0, 9.3, 'terry', (1.05, 9.3, 3))
    def table(x, z, n=2):
        p.M('furniture:round_table', x, z, colour='#4a2e1a'); p.M('furniture:dining_chair', x - .7, z, 3); p.M('furniture:dining_chair', x + .7, z, 1)
        if n == 4: p.M('furniture:dining_chair', x, z - .7, 0); p.M('furniture:dining_chair', x, z + .7, 2)
    table(4.6, 2.6, 4); table(4.6, 5.9); table(8.3, 4.2, 4); table(8.2, 7.0)
    for x in (10.2, 12.7): p.M('decor:highTable', x, 1.0); p.M('decor:pubStool', x - .55, 1.0, 3); p.M('decor:pubStool', x + .55, 1.0, 1)
    p.M('pool_table', 12.4, 5.0, 1); p.use('pub_pool', 11.2, 5.0); p.r('decor:pubDartboard', 8.2); p.use('pub_darts', 12.6, 8.2); p.r('furniture:neon_sign', 5.0, colour='#ffb030')
    p.r('fruit_machine', 10.2); p.r('fruit_machine', 11.1); p.use('pub_fruit', 13.6, 10.2); p.extra[('containers', 'fruit')] = (13.6, 10.7); p.B('jukebox', 11.4)
    p.F('decor:chalkboardMenu', 6.4); p.L('furniture:painting', 3.9); p.L('furniture:poster_frame', 7.0); p.L('decor:wallClock', 10.6); p.r('furniture:painting', 3.0); p.r('furniture:wall_light', 6.6); p.L('furniture:wall_light', 11.4)
    p.extra.update({('pickups', 'cue'): (13.6, 6.6), ('pickups', 'cue2'): (11.2, 6.6), ('breakables', 'chair1'): (3.2, 7.4), ('breakables', 'chair2'): (10.2, 8.2), ('breakables', 'table3'): (6.4, 7.9), ('encounters', 'lock_in'): 10.6})
    p.add('Passage', 0, 3.6, 12.2, 18, 'f_check_tiles', wall, 'pendant'); p.door(0, 'x', 12.2, 2.4, 1.0, 'arch'); p.door(0, 'z', 0, 13.9, 1.1, 'down', y1=2.1); p.door(0, 'z', 0, 16.3, 1.1, 'up', y1=2.1); p.out('cellar_stairs', 0, 13.9, 1, 0, 'cellar'); p.out('upstairs_stairs', 0, 16.3, 1, 0, 'upstairs')
    p.door(0, 'x', 18, 1.0, .8, 'plain'); p.door(0, 'x', 18, 2.6, .8, 'plain'); p.sign('LADIES', 1.0, 17.95, 2, 2.3, .5, .13, '#1a0a04', '#e8c040', False); p.sign('GENTS', 2.6, 17.95, 2, 2.3, .5, .13, '#1a0a04', '#e8c040', False)
    p.sign('CELLAR: STAFF', .05, 13.9, 3, 2.4, .9, .13, '#1a0a04', '#e8c040', False); p.sign('ROOM', .05, 16.3, 3, 2.4, .5, .13, '#1a0a04', '#e8c040', False); p.r('furniture:painting', 15.2)
    p.add('The Firm', 3.6, 15, 12.2, 18, 'boards|#5a3a22|#1a0e06', 'paint|#5c4a3e|#4a3a30', 'pendant', 3.9); p.door(0, 'x', 12.2, 13.0, 1.4, 'arch', y1=2.1); p.sign('THE FIRM: FIGHTERS FOR HIRE', 9.3, 17.95, 2, 2.85, 4.4, .36, '#2a1410', '#e8c040')
    seats = [(6.0, 14.9, 'shaz', 'danny'), (9.3, 14.9, 'jonno', 'tank'), (12.6, 15.6, 'paddy', 'dean')]
    for x, z, a, b in seats:
        p.M('pub_table', x, z); p.M('furniture:dining_chair', x - .75, z, 3); p.M('furniture:dining_chair', x + .75, z, 1); p.use('recruit', x - .75, z - .85, a, (x - .75, z, 3)); p.use('recruit', x + .75, z - .85, b, (x + .75, z, 1))
    for x, who, rot in ((7.3, 'mia', 3), (8.2, 'leah', 1), (10.5, 'reg', 3), (11.3, 'kay', 1)): p.use('recruit', x, 16.35, who, (x, 17.15, rot))
    p.B('dj_booth', 4.9); p.r('furniture:trophy_cab', 16.9); p.r('furniture:armchair', 13.9); p.L('furniture:canvas_art', 14.0)
    return p

def pub_cellar():
    p = Place('pub_cellar', 9, 6.6, 2.4, 'joists', '#3a2416'); p.add('Cellar', 0, 9, 0, 6.6, 'concrete', 'brick|#8a7a6a|#6a665e', 'bulb', 4)
    p.door(0, 'z', 0, 1.2, 1.1, 'up', y1=2.0); p.out('up_stairs', 0, 1.2, 1, 0, 'stairs')
    for x in (1.2, 2.9, 4.6): p.B('decor:kegRack', x)
    p.F('decor:kegRack', 3.6); p.B('drum', 5.8); p.r('decor:storageRack', 4.6); p.r('decor:milkCrate', 3.2); p.M('crates', 4.9, 3.4); p.F('pallets', 6.6); p.M('decor:cardboardBox', 7.9, .5, 0); p.L('furniture:open_shelves', 4.0)
    p.extra.update({('containers', 'stock'): (7.6, 1.4), ('pickups', 'float'): (8.4, 5.9), ('pickups', 'crisps'): (4.9, 2.6), ('encounters', 'cellar_thieves'): 3.6}); return p

def pub_room():
    p = Place('pub_room', 4.8, 4.8, 2.6, 'plaster'); p.add('Ray’s spare room', 0, 4.8, 0, 4.8, 'f_brown_carpet', 'stripes|#d8ccb0|#b8a880', 'pendant', 5); p.door(0, 'z', 0, .85, 1.0, 'down', y1=2.03); p.out('down_stairs', 0, .85, 1, 0, 'stairs')
    p.window(0, 'x', 0, 3.2, 1.2); p.B('furniture:bed_double', 2.8, colour='#6a2a24'); p.B('furniture:bedside', 3.8); p.use('pub_room', 2.8, 2.3); p.L('furniture:wardrobe2', 3.0); p.r('tv', 1.6); p.r('furniture:armchair', 2.8); p.M('furniture:rug_long', 2.6, 1.6); p.B('furniture:painting', 2.8); p.r('furniture:wall_light', 3.8); return p

def clothes():
    p = Place('clothes_shop', 9, 12.5, 3.1); p.add('Shop', 0, 9, 0, 9.5, 'boards|#b9a88e|#7a6a52', 'w_white', 'panel', 3.4); p.shopfront(4.5, 1.4)
    for x in (1.0, 1.8, 7.2, 8.0): p.M('mannequin', x, .7, 0)
    for z in (2.6, 4.6, 6.6): p.L('shop_shelf', z); p.r('shop_shelf', z)
    for x in (3.0, 6.0):
        for z in (3.0, 4.6): p.M('shop_rail', x, z, 0)
    p.M('mannequin', 4.5, 3.8, 2); p.M('bench', 4.5, 6.0, 0)
    p.M('shop_counter', 3.0, 7.9, 2); p.use('clothes_counter', 3.0, 7.1, who=(3.0, 8.75, 2)); p.extra[('containers', 'till')] = (3.9, 7.1); p.sign('JD STREETS', 3.0, 9.45, 2, 2.4, 2.8, .5, '#101012', '#ffffff')
    p.B('changing_booth', 6.4); p.B('changing_booth', 7.7); p.use('changing', 7.0, 7.8); p.r('furniture:neon_sign', 4.6, colour='#ff3a5a')
    p.staff(0, 9, 9.5, 12.5, 1.0); return p

def barber():
    p = Place('barber_shop', 5.6, 10.5, 2.9, 'plaster'); p.add('Shop', 0, 5.6, 0, 7.8, 'f_check_tiles', 'paint|#e6dfd0|#cfc6b4', 'panel', 3.2); p.shopfront(4.4)
    for z in (2.0, 3.8, 5.6): p.L('barber_station', z); p.M('barber_chair', 1.15, z, 1); p.L('decor:gymMirror', z, wallY=.95)
    p.use('barber_chair', 2.1, 3.8, who=(1.2, 4.75, 2)); p.r('decor:waitingSofa', 2.6); p.r('decor:waitingSofa', 4.6); p.r('furniture:poster_frame', 2.6); p.r('furniture:poster_frame', 4.6); p.r('decor:wallClock', 3.6)
    p.M('shop_counter', 4.35, 6.7, 2, size=[.9, .33]); p.sign('PEAKY BARBERS', 3.2, 7.75, 2, 2.35, 2.6, .42, '#1a1a1c', '#e8c040'); p.F('furniture:plant_tall', 1.0); p.F('decor:chalkboardMenu', 2.5)
    p.add('Back room', 0, 5.6, 7.8, 10.5, 'f_stone_tiles', 'w_white', 'panel'); p.door(0, 'x', 7.8, 1.2); p.r('basin', 9.0); p.r('toilet', 9.9); p.B('shop_shelf', 2.6); p.L('furniture:washer', 9.6); return p

def tattoo():
    p = Place('tattoo_studio', 5.8, 11, 3.0, 'plaster', '#1c1c1e'); w = 'paint|#4a4648|#3a3638'; p.add('Reception', 0, 5.8, 0, 4.4, 'boards|#6a4a30|#2a180c', w, 'pendant', 3.4); p.shopfront(1.2)
    p.r('decor:waitingSofa', 2.6); p.M('shop_counter', 3.0, 3.2, 2, size=[.9, .33]); p.r('furniture:poster_frame', 2.6); p.F('decor:chalkboardMenu', 2.4); p.F('furniture:plant_tall', 5.2); p.M('furniture:rug_long', 3.0, 1.9, colour='#3a1418')
    p.add('Studio', 0, 5.8, 4.4, 9.0, 'check|#2a2a2a|#b8b4ac', w, 'panel', 3); p.door(0, 'x', 4.4, 1.1, 1.0, 'arch'); p.r('flash_wall', 6.9)
    p.M('tattoo_bed', 4.1, 5.6, 0, colour='#5a1418'); p.M('tattoo_bed', 4.1, 8.0, 0); p.L('barber_station', 6.4, colour='#2a2522'); p.L('barber_station', 7.8, colour='#2a2522'); p.L('decor:gymMirror', 7.1, wallY=.95); p.use('tattoo_chair', 3.2, 6.6, who=(4.5, 6.55, 0)); p.sign('INK & IRON', 2.6, 8.95, 2, 2.5, 2.4, .44, '#141214', '#d8483a')
    p.add('Back room', 0, 5.8, 9.0, 11, 'f_slate_tiles', 'w_white', 'panel'); p.door(0, 'x', 9.0, 1.1); p.r('basin', 9.6); p.r('toilet', 10.4); p.B('shop_shelf', 3.2); return p

def pawn():
    p = Place('pawn_shop', 6.4, 12, 3.0, 'tiles', '#2a2620'); p.add('Shop', 0, 6.4, 0, 9.0, 'carpet|#4e2a2c|#4e2a2c', 'paint|#c9b98a|#b0a070', 'panel', 3.2); p.shopfront(5.3)
    for z in (2.0, 3.8, 5.6): p.L('display_cabinet', z)
    p.r('shop_shelf', 3.0); p.r('shop_shelf', 5.2); p.M('glass_counter', 3.0, 3.4, 1); p.M('glass_counter', 3.0, 5.7, 1); p.F('decor:arcadeCabinet', 3.9); p.F('tv', 1.2)
    p.M('glass_counter', 2.0, 7.4, 2); p.M('glass_counter', 4.25, 7.4, 2); p.use('pawn_counter', 3.4, 6.75, who=(3.4, 8.2, 2)); p.extra[('containers', 'pawn_till')] = (4.6, 6.8); p.sign('WE BUY GOLD', 3.2, 8.95, 2, 2.4, 3.0, .48, '#1a1a1a', '#ffd23d')
    p.staff(0, 6.4, 9.0, 12, 5.6, 'concrete', 'Office'); p.R = (0, 6.4, 9.0, 12); p.L('decor:poorSafe', 10.2); return p

def gym_store():
    p = Place('gym_store', 11, 13, 4.0, 'steel', '#1a1a1c'); p.add('Shop', 0, 11, 0, 10.3, 'resin|#4a4c50|#3a3c40', 'paint|#d8dadc|#c4c6c8', 'strip', 3.6); p.shopfront(5.5, 1.6, 2.8)
    P = dict(plinth=True); T = lambda t, x, z, **k: p.use('gym_counter', x, z, t, **k)
    p.L('gym_kit:dumbbells', 2.4); T('dumbbells', 1.5, 2.4); p.L('gym_prop:plate_stack', 3.6); p.M('gym_kit:barbell', 1.1, 5.2, 3, **P); T('barbell', 2.4, 5.2); p.L('gym_prop:incline_bench', 7.0); p.L('decor:dumbbellRack', 8.4)
    p.M('gym_kit:treadmill', 4.0, 3.4, 0, **P); p.M('gym_kit:treadmill', 5.4, 3.4, 0, **P); T('treadmill', 4.0, 4.75); p.M('gym_kit:exercise_bike', 4.0, 6.6, 0, **P); p.M('gym_kit:exercise_bike', 5.4, 6.6, 0, **P); T('exercise_bike', 4.0, 7.55)
    p.M('gym_kit:bag', 9.9, 2.6, 1); T('bag', 9.0, 2.6); p.M('gym_kit:mat', 7.9, 5.2, 0); T('mat', 7.9, 6.3); p.r('gym_kit:speed_ball', 4.4); T('speed_ball', 10.0, 4.4); p.r('decor:gymMirror', 6.6); p.r('decor:squatRack', 7.7)
    p.M('shop_counter', 8.4, 9.0, 2); q = [i for i, s in enumerate(p.base['stations']) if s.get('tab') == 'dumbbells']; p.use('gym_counter', 8.4, 8.2, 'dumbbells', (8.4, 9.75, 2), 1); p.sign('PUREGRAFT', 5.5, 10.25, 2, 3.2, 4.2, .6, '#101012', '#7ad03a')
    p.r('decor:safeMedium', 9.3); p.staff(0, 11, 10.3, 13, 1.2); return p

def fight_gym(key, mat, W, D, floor, wall, sign, bg, fg):
    p = Place(key, W, D, 4.0, 'steel', '#2a2420'); m = D - 3.4; p.add('Gym', 0, W, 0, m, floor, wall, 'strip', 4.2); p.door(0, 'x', 0, 1.5, 1.0, 'front', y1=2.1); p.out('out', 1.5, 0, 0, 1, 'door')
    for x in np.arange(4.2, W - 1, 3.0): p.window(0, 'x', 0, float(x), 2.0, 2.4, 3.4, 'frosted')
    cx, cz = W / 2 + .3, m / 2 + .3; p.M(mat, cx, cz, 0); ring = mat == 'boxing_ring'
    p.use('style_drill', cx, cz + 1.0, key) if not ring else p.use('style_drill', cx + 3.3, cz, key)
    p.use('style_coach', 1.9, 3.0, key, (.9, 3.0, 3)); p.L('bench', 5.0); p.L('gym_rack', 7.2) if m > 8.2 else None
    for z in (2.0, 3.7, 5.4): p.M('bag', W - .9, z, 1)
    p.r('gym_prop:flat_bench', 7.4); p.r('gym_prop:plate_stack', 8.4); p.F('bench', 5.6); p.F('bench', 9.0); p.r('gym_prop:dumbbell_large', 9.0) if m > 9.4 else None
    p.sign(sign, W / 2, m - .05, 2, 3.1, 5.4, .55, bg, fg)
    p.add('Changing room', 0, W * .55, m, D, 'f_stone_tiles', 'w_tiles', 'panel'); p.door(0, 'x', m, 1.4); p.B('decor:policeStaffLockers', 2.2); p.B('decor:policeStaffLockers', 4.8); p.M('bench', 3.4, m + 1.6, 0); p.L('basin', D - 1.2)
    a = W * .55; p.add('Office', a, W, m, D, 'f_grey_carpet', 'w_white', 'panel'); p.door(0, 'x', m, W - 1.2); p.B('desk', a + 1.6); p.M('furniture:dining_chair', a + 1.6, D - .95, 0); p.B('furniture:trophy_cab', a + 3.0); p.L('decor:policeFilingCabinet', m + 1.0); return p

def boxing(): return fight_gym('boxing_gym', 'boxing_ring', 13, 14.4, 'boards|#a08060|#4a3a2a', 'brick|#9a6a58|#8a8478', 'PUNCH & CRUNCH', '#1a1a1c', '#e83a2a')
def dojo(): return fight_gym('karate_dojo', 'dojo_mat', 12.5, 12.6, 'boards|#d8bf90|#9a8060', 'paint|#ece6d8|#d8d0be', 'FISTS FIRST', '#f0eee8', '#7a1414')
def wrestling(): return fight_gym('wrestling_club', 'wrestling_mat', 12.5, 12.6, 'resin|#3a3c40|#2a2c30', 'paint|#5a6a7a|#4a5a6a', 'ROUGH & TUMBLE', '#101012', '#e8c040')

def grow():
    p = Place('grow_shop', 9.5, 13, 3.3); p.add('Shop', 0, 9.5, 0, 10, 'tiles|#d8dcd4|#b8bcb4', 'w_white', 'panel', 3.4); p.shopfront(1.4); U = lambda t, x, z, **k: p.use('grow_display', x, z, t, **k); P = dict(label='ok|0|on')
    p.L('grow_shelf', 3.0, label='room'); p.L('grow_shelf', 5.2, label='environment'); p.L('grow_shelf', 7.4, label='room'); U('room', 1.4, 3.0); U('lights', 1.4, 5.2)
    p.M('grow_shelf', 4.0, 4.0, 1, island=True, label='room'); p.M('grow_shelf', 4.0, 6.3, 1, island=True, label='environment')
    p.r('equipment:tent_d', 2.4, plinth=True, **P); p.r('equipment:led_array', 4.2, plinth=True, **P); U('tents', 7.4, 2.4); p.r('equipment:air_handler', 5.7, plinth=True, **P); U('air', 7.8, 5.7); p.r('equipment:monitors', 7.3, plinth=True, **P); p.r('equipment:cctv', 7.3, **P); U('security', 7.9, 7.3)
    for x, k in ((4.2, 'vertical_tower'), (5.2, 'cannabis_plant'), (6.0, 'dwc_bucket')): p.F('hydro_prop:' + k, x)
    p.M('shop_counter', 5.0, 8.7, 2); p.use('grow_counter', 5.0, 7.95, 'upgrades', (5.0, 9.45, 2)); p.sign('B&THC HYDROPONICS', 5.0, 9.95, 2, 2.6, 4.2, .5, '#1f6a2e', '#ffffff'); p.staff(0, 9.5, 10, 13, 1.4); return p

def furniture():
    p = Place('furniture_shop', 15, 16, 3.5, 'tiles', '#2a4a3a'); p.add('Showroom', 0, 15, 0, 13, 'boards|#b0906c|#6a5038', 'w_white', 'pendant', 4.2); p.shopfront(7.5, 1.6, 2.7)
    def lounge(x, z, col, rot=0): s = 1 if rot == 0 else -1; p.M('furniture:rug_long', x, z + s * 1.2); p.M('furniture:sofa_3', x, z, rot, colour=col); p.M('furniture:coffee_table', x, z + s * 1.25); p.M('furniture:armchair', x + 1.9, z + s * 1.2, 1, colour=col); p.M('furniture:floor_lamp', x - 1.4, z)
    def bed(x, wall=True): p.B('furniture:bed_double', x) ; p.B('furniture:bedside', x - 1.0); p.B('furniture:bedside', x + 1.0)
    lounge(2.6, 1.4, '#3a4a6a'); lounge(2.6, 5.2, '#4a5a3a'); lounge(11.4, 1.4, '#7a2a2a')
    p.M('furniture:dining_table', 11.0, 5.8); [p.M('furniture:dining_chair', 11.0 + a, 5.8 + b, r) for a, b, r in ((-.72, 0, 3), (.72, 0, 1), (0, -.72, 0), (0, .72, 2))]
    p.r('furniture:sideboard', 5.6); p.r('furniture:bookcase', 7.4); p.r('furniture:trophy_cab', 8.6); p.L('furniture:wardrobe2', 8.0); p.L('furniture:drawers', 9.4); p.L('furniture:painting', 5.2); p.r('furniture:canvas_art', 3.6)
    bed(2.6); bed(6.0); p.M('furniture:dressing_table', 4.5, 9.6, 0); p.M('shop_counter', 11.5, 11.3, 2); p.use('furniture_counter', 11.5, 10.5, who=(11.5, 12.1, 2)); p.sign('SOFA SO GOOD', 11.5, 12.95, 2, 2.7, 4.0, .55, '#2a4a3a', '#f0eee8'); p.F('furniture:plant_tall', 9.0); p.F('furniture:plant_tall', 6.0)
    p.staff(0, 15, 13, 16, 8.6, 'concrete', 'Warehouse'); return p

def cars():
    p = Place('car_dealer', 21, 14.5, 4.4, 'tiles', '#2a2c30'); p.add('Showroom', 0, 21, 0, 11.5, 'bigtiles|#d0d2d4|#b0b2b4', 'w_white', 'panel', 4.4); p.shopfront(10.5, 1.8, 3.2, .2)
    for k, x, z, rot, c in (('corvo', 3.4, 3.0, 0, '#7a1414'), ('regent', 3.6, 7.4, 0, '#1a1a1a'), ('phantom', 16.6, 3.0, 2, '#e8c020'), ('warden', 16.6, 7.4, 2, '#3a4a2a')): p.M('vehicle:' + k, x, z, rot, colour=c, plinth=True)
    p.M('decor:waitingSofa', 10.0, 5.2, 2); p.M('furniture:coffee_table', 10.0, 4.1); p.M('furniture:plant_tall', 8.6, 5.2); p.M('furniture:plant_tall', 11.4, 5.2)
    p.M('shop_counter', 10.5, 9.2, 2); p.use('car_counter', 10.5, 8.4, who=(10.5, 10.0, 2)); p.sign('ARNOLD SHARK', 10.5, 11.45, 2, 3.4, 5.0, .7, '#1f4fa8', '#ffffff'); p.M('furniture:desk2', 7.4, 9.6, 0); p.M('furniture:dining_chair', 7.4, 9.0, 0); p.M('furniture:dining_chair', 7.4, 10.25, 2)
    p.staff(0, 9, 11.5, 14.5, 7.6, 'concrete', 'Workshop'); p.add('Office', 9, 21, 11.5, 14.5, 'f_grey_carpet', 'w_white', 'panel'); p.door(0, 'x', 11.5, 13.2)
    for x in (15.4, 18.4): p.B('computer_desk', x)
    p.L('decor:policeFilingCabinet', 13.4); p.r('furniture:bookcase', 13.0); return p

def bikes():
    p = Place('bike_shop', 13.5, 14, 3.9, 'steel', '#1a1a1c'); p.add('Shop', 0, 13.5, 0, 11, 'resin|#5a5c60|#4a4c50', 'paint|#d0d2d2|#b8baba', 'strip', 3.8); p.shopfront(6.7, 1.6, 2.8)
    for i, k in enumerate(('b23_mini_e_mx', 'b24_petrol_mx', 'b25_supermoto', 'b26_sportbike', 'b27_cruiser')): p.M('vehicle:' + k, 1.35, 2.0 + i * 1.35, 0, colour=['#3a9a3a', '#1f4fa8', '#e8e4dc', '#c82a2a', '#1a1a1a'][i], plinth=False)
    for i, k in enumerate(('b07_road_racer', 'b10_mtb_hardtail', 'b12_bmx', 'b05_city_stepthrough', 'b17_city_ebike', 'b20_e_mtb')): p.M('vehicle:' + k, 12.2, 1.9 + i * 1.05, 2, colour='', plinth=False)
    for k, x, z in (('b29_standup_escooter', 5.0, 4.4), ('b30_seated_escooter', 5.0, 5.8), ('b28_delivery_moped', 8.4, 5.0)): p.M('vehicle:' + k, x, z, 0, colour='', plinth=False)
    p.M('shop_shelf', 4.4, 8.0, 0, island=True); p.M('shop_counter', 6.7, 9.6, 2); p.use('bike_counter', 6.7, 8.8, who=(6.7, 10.35, 2)); p.sign('HALFRAUDS', 6.7, 10.95, 2, 3.1, 4.0, .6, '#e86a10', '#111111')
    p.r('garage_bench', 9.4); p.B('tyre_stack', 1.0); p.B('tyre_stack', 1.9); p.L('shop_shelf', 9.0); p.staff(0, 13.5, 11, 14, 11.6, 'concrete', 'Workshop'); return p

def casino():
    p = Place('casino', 18, 16.5, 4.0, 'plaster', '#2a0a0e'); w = 'paint|#6e303a|#5a2630'; p.add('Floor', 0, 18, 0, 13.5, 'casino|#5a1a2a|#3a0e18', w, 'chandelier', 4.4); p.door(0, 'x', 0, 9, 1.6, 'shop', y1=2.4); p.out('out', 9, 0, 0, 1, 'door')
    p.M('prize_podium', 9.0, 4.4, 0); p.M('casino_cage', 3.2, 12.4, 2); p.use('casino_cashier', 3.2, 11.6, who=(3.2, 13.05, 2)); p.F('decor:pottedTree', 7.2); p.F('decor:pottedTree', 10.8)
    for z in (1.6, 2.4, 3.2, 4.0, 4.8): p.L('slot_machine', z)
    for x in (3.0, 3.8, 4.6): p.M('slot_machine', x, 7.0, 0); p.M('slot_machine', x, 6.35, 2)
    p.r('slot_machine', 2.0); p.r('slot_machine', 2.8); p.r('slot_machine', 3.6); p.use('casino_slots', 1.7, 3.2)
    p.M('roulette_table', 13.6, 7.2, 2); p.use('casino_roulette', 13.6, 6.1, who=(13.6, 8.35, 2)); p.M('blackjack_table', 9.0, 9.6, 2); p.use('casino_blackjack', 9.0, 8.55, who=(9.0, 10.65, 2)); p.M('blackjack_table', 13.6, 10.8, 2); p.M('roulette_table', 13.6, 3.6, 0)
    p.B('decor:f05_12', 8.6); p.B('decor:f05_12', 16.2); p.sign('THE GRAND GAMBLE', 10.8, 13.45, 2, 3.2, 5.2, .6, '#1a0408', '#e8c040'); p.L('furniture:painting', 9.4); p.r('furniture:painting', 9.0)
    p.add('Counting room', 0, 7, 13.5, 16.5, 'f_grey_carpet', 'w_white', 'panel'); p.door(0, 'x', 13.5, 6.0); p.B('desk', 2.4); p.L('decor:safeMedium', 14.6); p.add('Cloakroom', 7, 18, 13.5, 16.5, 'casino|#5a1a2a|#3a0e18', w, 'chandelier'); p.door(0, 'x', 13.5, 11.8, 1.4, 'arch'); p.door(0, 'x', 16.5, 14.2, .8, 'plain'); p.door(0, 'x', 16.5, 16.4, .8, 'plain'); p.sign('LADIES', 14.2, 16.45, 2, 2.35, .5, .13, '#1a0408', '#e8c040', False); p.sign('GENTS', 16.4, 16.45, 2, 2.35, .5, .13, '#1a0408', '#e8c040', False); p.B('decor:f05_12', 9.6); return p

def jeweller():
    p = Place('jeweller', 7.4, 12, 3.0, 'plaster', '#1a1a1e'); p.add('Shop', 0, 7.4, 0, 9.2, 'carpet|#2a3350|#2a3350', 'paint|#d8d2c4|#c4bca8', 'chandelier', 4.4); p.shopfront(3.7, 1.0, 2.4, .7); J = lambda t, x, z: p.use('jeweller_case', x, z, t)
    p.L('display_cabinet', 2.4, label='rings'); J('ring', 1.4, 2.4); p.L('display_cabinet', 5.0, label='watches'); J('watch', 1.4, 5.0); p.r('display_cabinet', 5.0, label='grills'); J('grill', 6.0, 5.0)
    for z in (1.8, 2.4, 3.0): p.r('jewel_bust', z)
    J('necklace', 6.2, 2.4); p.M('glass_counter', 3.7, 3.4, 1); p.M('glass_counter', 3.7, 5.8, 1); p.M('glass_counter', 1.5, 7.6, 2); p.M('shop_counter', 4.0, 7.6, 2); p.use('jeweller_counter', 4.6, 6.85, who=(4.0, 8.35, 2))
    p.L('furniture:wall_light', 3.7); p.r('furniture:wall_light', 3.7); p.B('decor:safeMedium', 6.8); p.sign('H. STERLING', 3.7, 9.15, 2, 2.45, 2.6, .42, '#0c0c10', '#e8c040'); p.staff(0, 7.4, 9.2, 12, 5.8, 'f_grey_carpet', 'Workroom'); return p

def agent():
    p = Place('estate_agent', 7, 11, 2.9); p.add('Shop', 0, 7, 0, 8.4, 'f_grey_carpet', 'w_white', 'panel', 3.2); p.shopfront(5.9); p.F('agent_window', 2.4); p.use('agent_window', 2.4, 1.2)
    for x, cs in ((1.7, (1.3, 2.1)), (4.3, (4.3,))): p.M('computer_desk', x, 3.8, 2); [p.M('furniture:visitor_chair', c, 4.45, 2) for c in cs]   # they sit with their backs to the window, you sit across from them
    p.use('agent_desk', 1.7, 5.1, who=(1.7, 3.18, 0), pose='sit'); p.use('agent_desk', 4.3, 5.1, 'rentals', (4.3, 3.18, 0), pose='sit'); p.B('computer_desk', 1.3)
    p.r('furniture:sofa_2', 5.4); p.M('furniture:coffee_table', 5.3, 5.4, 1); p.r('agent_board', 2.4, label='FOR SALE'); p.r('agent_board', 3.4, label='SOLD'); p.L('furniture:canvas_art', 5.4); p.L('furniture:wall_clock', 4.2); p.r('furniture:plant_tall', 7.0); p.B('furniture:bookcase', 3.2)
    p.sign('WRONGMOVE', 3.5, 8.35, 2, 2.35, 2.8, .42, '#0f6a5a', '#ffffff'); p.staff(0, 7, 8.4, 11, 5.4, 'f_grey_carpet', 'Kitchen and files'); return p

def police():
    p = Place('police_station', 16, 14.5, 3.0, 'tiles', '#e8e8e4'); w = 'paint|#c9d2d8|#b4bec6'; fl = 'tiles|#9a9c98|#7a7c78'
    p.add('Reception', 0, 8, 0, 5.4, fl, w, 'panel', 3.6); p.door(0, 'x', 0, 2.0, 1.0, 'shop', y1=2.2); p.out('out', 2.0, 0, 0, 1, 'door'); p.window(0, 'x', 0, 5.2, 2.6, 1.0, 2.2, 'frosted')
    p.M('decor:policeChargeDesk', 4.6, 3.5, 2); p.use('front_desk', 4.6, 2.55, who=(4.6, 4.45, 2)); p.F('decor:policeCorridorBench', 4.4); p.L('vending', 3.0); p.r('decor:policeNoticeboard', 2.4); p.sign('KIRKGATE CONSTABULARY', 4.4, 5.35, 2, 2.45, 3.8, .36, '#16243f', '#ffffff')
    p.add('Office', 8, 16, 0, 5.4, 'f_grey_carpet', w, 'panel', 3.6); p.window(0, 'x', 0, 10, 1.6); p.window(0, 'x', 0, 13.6, 1.6); [p.M('computer_desk', x, z, r) for x, z, r in ((10.2, 2.6, 0), (12.8, 2.6, 0))]; p.r('decor:policeFilingCabinet', 1.2); p.r('decor:policeFilingCabinet', 2.2); p.r('furniture:bookcase', 3.8); p.L('decor:policeNoticeboard', 3.0)
    p.add('Custody', 0, 16, 5.4, 9.6, fl, w, 'panel', 4); p.door(0, 'x', 5.4, 1.0); p.door(0, 'x', 5.4, 14.6); p.M('decor:policeCustodyDesk', 7.4, 6.6, 0); p.F('decor:policeFingerprintStation', 10.6); p.F('decor:policePropertyStorage', 12.6); p.M('decor:policeEvidenceTrolley', 4.4, 6.0, 0); p.L('decor:policeCustodyBench', 7.7)
    for i in range(3):
        a = i * 3.0; p.add('Cell', a, a + 3.0, 9.6, 14.5, 'resin|#8a8c88|#7a7c78', 'metro|#d8d8ce|#b8b8ae', 'panel'); p.door(0, 'x', 9.6, a + 1.0, .9, 'cell', y1=2.05); p.B('cell_bunk', a + 1.7); p.r('toilet', 11.0); p.window(0, 'x', 14.5, a + 1.5, .8, 2.1, 2.6, 'frosted'); p.sign('CELL %d' % (i + 1), a + 1.0, 9.55, 2, 2.35, .5, .16, '#16243f', '#ffffff', False)
    p.cell = dict(x=4.5, z=12.05, hw=1.45, hd=2.4); p.entries.append(('cell', 4.4, 11.6, 0))
    p.add('Interview', 9.0, 12.4, 9.6, 14.5, 'f_grey_carpet', 'paint|#8a9aa8|#7a8a98', 'panel'); p.door(0, 'x', 9.6, 10.0); p.M('plain_desk', 10.7, 12.4, 0); p.M('furniture:dining_chair', 10.7, 11.75, 0); p.M('furniture:dining_chair', 10.7, 13.05, 2); p.sign('INTERVIEW', 10.0, 9.55, 2, 2.35, .7, .16, '#16243f', '#ffffff', False)
    p.add('Lockers', 12.4, 16, 9.6, 14.5, fl, w, 'panel'); p.door(0, 'x', 9.6, 13.4); p.r('decor:policeStaffLockers', 11.4); p.L('decor:policeStaffLockers', 12.6); p.B('bench', 13.8); return p

def fight_club():
    p = Place('fight_club', 15, 12.5, 3.6, 'steel', '#3a3630'); p.add('The yard', 0, 15, 0, 12.5, 'concrete', 'brick|#6a5a4e|#5a564e', 'bulb', 3.8); p.door(0, 'x', 0, 1.6, 1.2, 'up', y1=2.1); p.out('out', 1.6, 0, 0, 1, 'door')
    p.M('wrestling_mat', 8.0, 6.6, 0, colour='#3a1616'); p.use('fight_club', 2.6, 4.2, who=(1.5, 4.2, 3)); p.sign('THE SCRAP YARD', 8.0, 12.45, 2, 2.9, 5.0, .6, '#1a1a1a', '#e8c020')
    for x in (5.4, 8.0, 10.6): p.B('bench', x)
    for z in (4.6, 7.0): p.r('bench', z)
    p.F('crates', 5.0); p.F('crates', 6.2); p.F('drum', 7.4); p.F('drum', 11.6); p.F('pallets', 13.4); p.B('drum', 13.8); p.L('vending', 7.4); p.L('pallets', 9.6); p.M('crates', 1.2, 11.4); p.F('decor:storageRack', 9.4); return p

def basement():
    p = Place('basement', 5.7, 8.7, 2.25, 'joists', '#3a3630'); p.add('Basement', 0, 5.7, 0, 8.7, 'concrete', 'brick|#8a7a6a|#6a665e', 'bulb', 4.4); p.door(0, 'z', 0, 3.6, 1.1, 'up', y1=2.0); p.out('upstairs', 0, 3.6, 1, 0, 'stairs')
    p.F('terminal_desk', 3.6); p.use('terminal', 3.6, 1.25); p.B('decor:storageRack', 1.3); p.B('crates', 3.0); p.r('furniture:washer', 7.9); p.r('decor:cardboardBox', 6.9); p.L('pallets', 6.6); p.r('drum', 5.9); p.r('furniture:open_shelves', 3.0); return p

ALL = [pub, pub_cellar, pub_room, clothes, barber, tattoo, pawn, gym_store, boxing, dojo, wrestling, grow, furniture, cars, bikes, casino, jeweller, agent, police, fight_club, basement]
if __name__ == '__main__':
    path = H.DATA + 'public_plans.json'; out = json.load(open(path)) if sys.argv[1:] and os.path.exists(path) else {}; n = 0
    for f in ALL:
        if sys.argv[1:] and f.__name__ not in sys.argv[1:]: continue
        p = f(); bad = check(p); n += len(bad); out[p.key] = finish(p); H.draw(p, p.key); print(p.key, f'{p.W} x {p.D} m', len(p.rooms), 'rooms', len(p.props), 'things'); [print('    ', b) for b in bad]
    json.dump(out, open(path, 'w'), separators=(',', ':'), default=float, ensure_ascii=False); print(n, 'faults', os.path.getsize(path) // 1024, 'KB')
