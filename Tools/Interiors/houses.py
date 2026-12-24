#!/usr/bin/env python3
"""House and flat interiors as real floor plans (Assets/HardGraft/Resources/Data/house_plans.json).

Every home is laid out on its own footprint, x along its front, z from the front wall back, metres. Rooms are
rectangles that share walls; the walls, doorways and faces are worked out from them, then each room is furnished
against its own walls with its doors, windows and the way through left clear. Run: python3 Tools/Interiors/houses.py
A picture of every plan goes to Logs/interiors/.
"""
import json, os, sys, zlib, random
import numpy as np
from scipy import ndimage
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
DATA = ROOT + '/Assets/HardGraft/Resources/Data/'
LEVELS = json.load(open(DATA + 'levels.json'))
PROPS = json.load(open(DATA + 'property_interiors.json'))
H, SLAB, STEPS, GOING = 2.5, 0.22, 13, 0.225
RISE = H + SLAB
BODY = 0.30          # the player's 0.28 m and a little
IN, OUT = 0.05, 0.28  # half an inside wall; an outside wall's thickness beyond its line
DOOR = 0.86

class Plan:
    def __init__(s, key, W):
        s.key, s.W = key, W
        s.rooms, s.doors, s.windows, s.stairs, s.props, s.stations, s.containers = [], [], [], [], [], [], []
        s.exits, s.entries = [], []
        s.rnd = random.Random(zlib.crc32(key.encode()))
    def room(s, label, f, *rects, floor=None, wall=None, id=None):
        r = dict(id=id or f'{label}{f}{len(s.rooms)}', label=label, f=f, rects=[list(map(float, q)) for q in rects], floor=floor, wall=wall)
        s.rooms.append(r); return r
    # a doorway in the wall at c: ax 'x' = the wall runs along x (at z = c), a = its middle along the wall
    def door(s, f, ax, c, a, w=DOOR, kind='door', **k): s.doors.append(dict(f=f, ax=ax, c=c, a=a, w=w, y1=k.pop('y1', 2.03), kind=kind, **k))
    def window(s, f, ax, c, a, w, y0=0.9, y1=2.15, kind='window'): s.windows.append(dict(f=f, ax=ax, c=c, a=a, w=w, y0=y0, y1=y1, kind=kind))
    def mirror(s):
        W = s.W
        for r in s.rooms: r['rects'] = [[W - b, W - a, c, d] for a, b, c, d in r['rects']]
        for o in s.doors + s.windows:
            if o['ax'] == 'x': o['a'] = W - o['a']
            else: o['c'] = W - o['c']
        for t in s.stairs: t['x0'], t['x1'] = W - t['x1'], W - t['x0']; t['open'] = -t['open']
        for e in s.exits + s.entries:
            e['x'] = W - e['x']
            if 'dx' in e: e['dx'] = -e['dx']
            if 'yaw' in e: e['yaw'] = -e['yaw']

    # ---------------------------------------------------------------- walls from rooms
    def at(s, f, x, z):
        for r in s.rooms:
            if r['f'] == f:
                for a, b, c, d in r['rects']:
                    if a < x < b and c < z < d: return r['id']
        return None
    def walls(s):
        out = []
        for f in sorted({r['f'] for r in s.rooms}):
            xs = sorted({round(v, 4) for r in s.rooms if r['f'] == f for q in r['rects'] for v in q[:2]})
            zs = sorted({round(v, 4) for r in s.rooms if r['f'] == f for q in r['rects'] for v in q[2:]})
            def run(ax, lines, cells):
                for c in lines:
                    cur = None
                    for p, q in zip(cells, cells[1:]):
                        m = (p + q) / 2
                        A, B = (s.at(f, c - .01, m), s.at(f, c + .01, m)) if ax == 'z' else (s.at(f, m, c - .01), s.at(f, m, c + .01))
                        if A == B: cur = None; continue
                        if cur and cur['A'] == A and cur['B'] == B: cur['a1'] = q
                        else: cur = dict(f=f, ax=ax, c=c, a0=p, a1=q, A=A, B=B); out.append(cur)
            run('z', xs, zs); run('x', zs, xs)
        return out

# -------------------------------------------------------------------- the shapes of home
def stair(p, x0, z0, open_, w=0.86):
    """A straight flight from z0 towards the back, against one wall; open_ = +1 if its open side is +x."""
    p.stairs.append(dict(f=0, x0=x0, x1=x0 + w, z0=z0, z1=z0 + (STEPS - 1) * GOING, n=STEPS, open=open_))
    return z0 + (STEPS - 1) * GOING

def terrace(key, small, names):
    """A two-up two-down: hall and stairs, front room, back room, kitchen in the offshoot; bathroom over the hall's back end."""
    W, h, d = 5.7, 1.98, 8.7
    p = Plan(key, W)
    p.room('Hallway', 0, (0, h, 0, 5.2)); p.room('Living room', 0, (h, W, 0, 5.2))
    p.room(names['back'], 0, (0, W, 5.2, d)); p.room('Kitchen', 0, (0, 3.0, d, d + 3.7))
    top = stair(p, 0.05, 1.45, 1)
    fr = 2.1
    p.room(names['front bed'], 1, (h, W, 0, 4.5), (0, h, 0, fr)); p.room('Landing', 1, (0, h, fr, 5.2))
    p.room(names['rear bed'], 1, (h, W, 4.5, d)); p.room('Bathroom', 1, (0, h, 5.2, d))
    p.door(0, 'x', 0, 1.42, .92, 'front'); p.door(0, 'z', h, 4.6); p.door(0, 'x', 5.2, 1.42)
    p.door(0, 'x', d, 2.4); p.window(0, 'x', 0, 3.85, 1.9, .75, 2.2); p.window(0, 'x', d, 4.35, 1.3)
    p.window(0, 'z', 3.0, d + 1.9, 1.2, 1.05)
    p.door(1, 'z', h, 3.0); p.door(1, 'z', h, 4.95); p.door(1, 'x', 5.2, 1.42)
    p.window(1, 'x', 0, 2.95, 1.0); p.window(1, 'x', 0, 4.75, 1.0); p.window(1, 'x', d, 3.85, 1.3); p.window(1, 'x', d, 1.0, .7, 1.25, 2.1, 'frosted')
    p.exits.append(dict(x=1.42, z=0, dx=0, dz=1, f=0)); p.entries.append(dict(x=1.42, z=.75, yaw=180, f=0))
    p.D = d + 3.7; p.door_side = d
    return p

def semi(key, names):
    """A 1930s semi: hall and stairs, front room through to the dining room, kitchen behind the hall, three bedrooms."""
    W, h, m, d = 6.8, 2.1, 4.8, 8.6
    p = Plan(key, W)
    p.room('Hallway', 0, (0, h, 0, m)); p.room('Living room', 0, (h, W, 0, m)); p.room('Kitchen', 0, (0, 3.0, m, d)); p.room('Dining room', 0, (3.0, W, m, d))
    stair(p, 0.05, 1.3, 1)
    p.room('Landing', 1, (0, h, 1.95, 5.2), (h, 3.7, 4.2, 5.2)); p.room('Bathroom', 1, (0, h, 5.2, d))
    p.room('Master bedroom', 1, (h, W, 0, 4.2), (0, h, 0, 1.95)); p.room('Bedroom', 1, (h, 4.3, 5.2, d)); p.room('Bedroom', 1, (4.3, W, 5.2, d), (3.7, W, 4.2, 5.2))
    p.door(0, 'x', 0, 1.5, .92, 'front'); p.door(0, 'z', h, .85); p.door(0, 'x', m, 1.5); p.door(0, 'x', m, 4.9, 1.5, 'arch'); p.door(0, 'z', 3.0, 7.3)
    p.door(0, 'x', d, .75, DOOR, 'back')
    p.window(0, 'x', 0, 4.5, 2.4, .7, 2.2); p.window(0, 'x', d, 2.0, 1.1, 1.05); p.window(0, 'x', d, 4.9, 1.8, .5)
    p.door(1, 'z', h, 3.0); p.door(1, 'x', 5.2, 1.5); p.door(1, 'x', 5.2, 3.1); p.door(1, 'z', 3.7, 4.7)
    p.window(1, 'x', 0, 4.5, 2.0); p.window(1, 'x', d, 1.0, .8, 1.25, 2.1, 'frosted'); p.window(1, 'x', d, 3.3, 1.0); p.window(1, 'x', d, 5.5, 1.3)
    p.exits.append(dict(x=1.5, z=0, dx=0, dz=1, f=0)); p.entries.append(dict(x=1.5, z=.75, yaw=180, f=0))
    p.D = d
    return p

WIDTH = {'Living room': 5.4, 'Dining room': 4.0, 'Kitchen': 4.2, 'Study': 3.2, 'Bathroom': 2.3, 'En-suite': 2.0, 'Bedroom': 3.6, 'Master bedroom': 4.6, 'Dressing room': 2.6,
         'Conservatory': 4.6, 'Garden room': 5.2, 'Cinema room': 5.0, 'Home gym': 5.0, 'Bar': 4.6, 'Games room': 6.0, 'Pool room': 11.0, 'Store': 1.4, 'Hallway': 2.7, 'Landing': 2.7}
UP = ('Bedroom', 'Master bedroom', 'Bathroom', 'En-suite', 'Dressing room')

def corridor(key, labels, flat):
    """Rooms either side of a passage. A house has a stair hall at its front door; a flat is on one level, entered from the shared stairs."""
    fd, cw, bd = (4.3, 1.3, 3.9) if flat else (4.8, 1.5, 4.5)
    if 'mansion' in key: fd, cw, bd = 5.4, 1.8, 5.2
    labels = ['Garden room' if l == 'Roof terrace' else l for l in labels if l != 'Hallway']
    storeys = [labels] if flat else [[l for l in labels if l not in UP], [l for l in labels if l in UP]]
    def groups(ls):
        g = []
        for l in ls:
            if l in ('En-suite', 'Dressing room') and g and g[-1][0] == 'Master bedroom': g[-1].append(l)
            else: g.append([l])
        return g
    wid = lambda g: sum(WIDTH[l] for l in g)
    rows = []
    for f, ls in enumerate(storeys):
        front, back = ([] if flat else [['Landing' if f else 'Hallway']]), []
        gs = groups(ls)
        FRONT = ('Living room', 'Master bedroom', 'Dining room', 'Study')
        for g in sorted(gs, key=lambda g: (g[0] not in FRONT, -wid(g))):
            tgt = front if g[0] in FRONT and sum(map(wid, front)) <= sum(map(wid, back)) + 5 else (front if sum(map(wid, front)) < sum(map(wid, back)) and g[0] not in ('Kitchen', 'Conservatory', 'Garden room', 'Pool room') else back)
            tgt.append(g)
        if not flat and len(front) > 2:   # the stair hall sits between rooms
            front.insert(len(front) // 2, front.pop(0))
        rows.append([front, back])
    W = max(sum(map(wid, r)) for two in rows for r in two); W = round(max(W, 7.4 if flat else 9.0), 1)
    p = Plan(key, W); D = fd + cw + bd; p.D = D
    hall_x = None
    for f, (front, back) in enumerate(rows):
        # the stair hall stands in the same place upstairs and down
        passage = p.room('Landing' if f else 'Hallway', f, (0, W, fd, fd + cw))
        if f and hall_x is not None:   # upstairs, share the rooms out round the stair hall so each gets a fair width
            gs = [g for g in front + back if g[0] != 'Landing']; hw = WIDTH['Hallway']; caps = [hall_x, W - hw - hall_x, W]; best = None
            for n in range(3 ** len(gs)):
                t = [0, 0, 0]; c = [0, 0, 0]; k = n
                for g in gs: t[k % 3] += wid(g); c[k % 3] += 1; k //= 3
                cost = sum((8 if not c[i] else max(0, t[i] / caps[i] - 1) * 12 + max(0, caps[i] / t[i] - 1.25)) if caps[i] > .1 else 50 * c[i] for i in range(3))
                if best is None or cost < best[0]: best = (cost, n)
            k = best[1]; slot = [[], [], []]
            for g in gs: slot[k % 3].append(g); k //= 3
            front, back = slot[0] + [['Landing']] + slot[1], slot[2]
        for row, (z0, z1) in ((front, (0, fd)), (back, (fd + cw, D))):
            spare = W - sum(map(wid, row))
            if flat and spare > 1.2: row.append(['Store']); spare = W - sum(map(wid, row))
            hall = next((i for i, g in enumerate(row) if g[0] in ('Hallway', 'Landing')), None)
            def lay(gs, x0, x1):
                ls = [(l, g) for g in gs for l in g]
                tot = sum(WIDTH[l] for l, _ in ls)
                if not ls: return
                grow = [0 if l in ('Bathroom', 'En-suite', 'Store') and tot > WIDTH[l] else WIDTH[l] for l, _ in ls]
                gt = sum(grow) or 1; x = x0; master = None; first = {}
                for ix, ((l, g), gr) in enumerate(zip(ls, grow)):
                    w = WIDTH[l] + (x1 - x0 - tot) * (gr / gt if sum(grow) else 1 / len(ls))
                    a, b = round(x, 2), round(x + w, 2) if ix < len(ls) - 1 else x1
                    x = b
                    p.room(l, f, (a, b, z0, z1))
                    line = fd if z0 == 0 else fd + cw; outer = 0 if z0 == 0 else D
                    if l in ('En-suite', 'Dressing room') and l != g[0]:
                        p.door(f, 'z', a, (z0 + z1) / 2 + (.9 if z0 == 0 else -.9))
                    else: p.door(f, 'x', line, a + .8 if b - a > 1.7 else (a + b) / 2, 1.5 if l in ('Living room', 'Pool room') and not flat else DOOR, 'arch' if l in ('Living room', 'Pool room') and not flat else 'door')
                    if l == 'Store' or l == 'Cinema room': continue
                    if l in ('Bathroom', 'En-suite'): p.window(f, 'x', outer, (a + b) / 2, .8, 1.3, 2.1, 'frosted'); continue
                    big = l in ('Conservatory', 'Garden room', 'Pool room')
                    if l == 'Kitchen' and not flat:
                        p.door(f, 'x', outer, a + .75, DOOR, 'back'); a += 1.3
                    n = 2 if b - a > 5.2 and not big else 1
                    for i in range(n): p.window(f, 'x', outer, a + (b - a) * (2 * i + 1) / (2 * n), min(b - a - .5, 9) if big else min(1.8, (b - a) / n - 1.2), .3 if big else .9 if l != 'Kitchen' else 1.05, 2.25 if big else 2.15)
            if hall is None: lay(row, 0, W); continue
            hw = WIDTH['Hallway']; left, right = row[:hall], row[hall + 1:]
            if hall_x is None:
                tl, tr = sum(map(wid, left)), sum(map(wid, right))
                hall_x = round((W - hw) * (tl / (tl + tr) if tl + tr else 0), 2)
            if hall_x > 0 and not left and right: left, right = right[:1], right[1:]
            if hall_x + hw < W - .1 and not right and left: right, left = left[-1:], left[:-1]
            if not left and hall_x > .1: left = [['Study' if f == 0 else 'Bedroom']]
            if not right and hall_x + hw < W - .1: right = [['Study' if f == 0 else 'Bedroom']]
            lay(left, 0, hall_x); lay(right, hall_x + hw, W)
            passage['rects'].append([hall_x, hall_x + hw, 0, fd])
            if f == 0:
                stair(p, hall_x + .05, fd - (STEPS - 1) * GOING, 1, .95)
                p.door(0, 'x', 0, hall_x + 1.75, .95, 'front')
                p.exits.append(dict(x=hall_x + 1.75, z=0, dx=0, dz=1, f=0)); p.entries.append(dict(x=hall_x + 1.75, z=.8, yaw=180, f=0))
            else: p.window(1, 'x', 0, hall_x + hw / 2, 1.2)
    if flat:
        z = fd + cw / 2
        p.door(0, 'z', 0, z, .92, 'front'); p.exits.append(dict(x=0, z=z, dx=1, dz=0, f=0)); p.entries.append(dict(x=.75, z=z, yaw=90, f=0))
    return p

def studio(key):
    p = Plan(key, 4.6); p.D = 6.6
    p.room('Hallway', 0, (0, 1.5, 0, 2.2)); p.room('Bathroom', 0, (1.5, 4.6, 0, 2.2)); p.room('Studio', 0, (0, 4.6, 2.2, 6.6))
    p.door(0, 'x', 0, .75, .92, 'front'); p.door(0, 'z', 1.5, 1.45); p.door(0, 'x', 2.2, .75); p.window(0, 'x', 6.6, 2.5, 1.9)
    p.exits.append(dict(x=.75, z=0, dx=0, dz=1, f=0)); p.entries.append(dict(x=.75, z=.75, yaw=180, f=0))
    return p

# the number on the door, next door's, and the floor it's on (a_ blocks have a lift; the penthouse has its own lobby)
BLOCK = {'f_lowry_3': ('3', '4', 1), 'f_hollins_41': ('41', '42', 8), 'f_fairclough_12': ('12', '11', 2), 'f_kirkgate_58b': ('B', 'A', 1), 'f_kingsway_7': ('7', '8', 2),
         'a_bonded_4': ('4', '5', 1), 'a_shaws_9': ('9', '10', 3), 'a_ashcombe_tower': ('1806', '1805', 18), 'a_belgrave_2': ('2', '3', 1), 'a_pinnacle_ph': ('PH', None, 24)}
def shared(p):
    """The landing outside a flat: its door, next door's, a window, and the stairs or the lift down to the street."""
    no, nb, level = BLOCK[p.key]; lift = p.key[0] == 'a'; d = next(q for q in p.doors if q['kind'] == 'front'); L = 3.0; d.update(kind='flat', no=no)
    p.sale = (p.entries[0], p.exits[0]); p.level = level; p.exits, p.entries = [], []
    def shift(dx, dz):
        for r in p.rooms: r['rects'] = [[a + dx, b + dx, c + dz, e + dz] for a, b, c, e in r['rects']]
        for o in p.doors + p.windows:
            o['a'] += dx if o['ax'] == 'x' else dz; o['c'] += dz if o['ax'] == 'x' else dx
        for e in p.sale: e['x'] += dx; e['z'] += dz
    kinds = ('lift', 'plain') if lift else ('down', 'up')
    if d['ax'] == 'z':        # the flat's door is in its end wall: the landing runs along that end
        left = d['c'] == 0; back = max(q[3] for r in p.rooms if r['label'] == 'Hallway' for q in r['rects'])
        if left: shift(L, 0); x0 = 0
        else: x0 = p.W
        p.W += L; far = x0 if left else x0 + L; at = lambda t: x0 + (t if left else L - t)
        p.room('Shared landing', 0, (x0, x0 + L, 0, back)); p.window(0, 'x', 0, x0 + L / 2, 1.5)
        for k, t in zip(kinds, (.75, 2.05) if not lift else (.95, 2.25)): p.door(0, 'x', back, at(t), 1.0, k, y1=2.05)
        if nb: p.door(0, 'z', far, 1.6, .92, 'front', no=nb)
        x, z, n, yaw = at(.75 if not lift else .95), back, (0, -1), 0
    else:                     # it's in the front wall: the landing lies across the front
        right = d['a'] < p.W / 2; shift(0, L); p.D += L; c = p.W if right else 0
        p.room('Shared landing', 0, (0, p.W, 0, L)); p.window(0, 'z', 0 if right else p.W, L / 2, 1.3)
        for k, t in zip(kinds, (.75, 2.05)): p.door(0, 'z', c, t, 1.0, k, y1=2.05)
        if nb: p.door(0, 'x', 0, p.W / 2 - (.5 if right else -.5), .92, 'front', no=nb)
        x, z, n, yaw = c, .75, (-1, 0) if right else (1, 0), -90 if right else 90
    p.exits.append(dict(x=x, z=z, dx=n[0], dz=n[1], f=0)); p.entries.append(dict(x=x + n[0] * .8, z=z + n[1] * .8, yaw=yaw, f=0))

# -------------------------------------------------------------------- furniture
#        kind:item                half w, half d, y of a wall piece
SIZE = {'furniture:sofa_3': (1.05, .45), 'furniture:sofa_2': (.8, .43), 'furniture:armchair': (.42, .42), 'furniture:club_chair': (.42, .42), 'furniture:coffee_table': (.5, .3), 'furniture:side_table': (.24, .24),
        'furniture:tv_43': (.6, .22), 'furniture:tv_65': (.75, .05), 'furniture:tv_unit': (.8, .22), 'furniture:bookcase': (.45, .18), 'furniture:shelf_low': (.45, .18), 'furniture:cube_shelves': (.5, .2), 'furniture:rug_long': (1.1, .7), 'furniture:rug_round': (.8, .6),
        'furniture:bath_mat': (.35, .25), 'furniture:bed_double': (.72, 1.0), 'furniture:bed_single': (.48, .98), 'furniture:wardrobe2': (.6, .31), 'wardrobe': (.6, .33), 'furniture:bedside': (.22, .2), 'furniture:drawers': (.45, .23),
        'furniture:mirror_stand': (.25, .2), 'furniture:desk2': (.6, .3), 'desk': (.6, .32), 'furniture:dining_table': (.45, .45), 'furniture:dining_chair': (.22, .24), 'furniture:visitor_chair': (.24, .26), 'furniture:fridge2': (.35, .34), 'fridge': (.33, .34),
        'counter': (1.2, .31), 'furniture:worktop': (.6, .31), 'cooker': (.3, .32), 'furniture:washer': (.3, .3), 'furniture:pantry': (.35, .25), 'wall_units': (.6, .16), 'wash_mirror': (.28, .07), 'coach_wall': (.5, .04), 'garage_bench': (.9, .33), 'furniture:wall_cupboards': (.6, .16), 'furniture:bath_cabinet': (.25, .08), 'furniture:bath_mirror': (.3, .04),
        'furniture:towel_rail': (.27, .06), 'furniture:laundry': (.2, .18), 'furniture:airer': (.35, .28), 'furniture:painting': (.45, .03), 'furniture:canvas_art': (.45, .03), 'furniture:poster_frame': (.3, .03), 'furniture:wall_clock': (.17, .04),
        'furniture:wall_shelf': (.4, .1), 'furniture:plant_tall': (.25, .25), 'furniture:plant_small': (.15, .15), 'furniture:sideboard': (.7, .22), 'furniture:coat_stand': (.2, .2), 'furniture:shoe_bench': (.38, .21), 'furniture:floor_lamp': (.17, .17),
        'furniture:arc_lamp': (.2, .2), 'furniture:dressing_table': (.45, .22), 'furniture:trophy_cab': (.45, .2), 'bath': (.85, .38), 'toilet': (.22, .33), 'basin': (.27, .22), 'table': (.35, .3), 'computer_desk': (.6, .32), 'coach_board': (.35, .06),
        'gym_kit:dumbbells': (.6, .28), 'gym_kit:bag': (.25, .25), 'gym_kit:mat': (.9, .55), 'gym_kit:barbell': (.75, .7), 'gym_kit:treadmill': (.42, .85), 'gym_kit:exercise_bike': (.28, .5), 'pool_table': (1.2, .68), 'jukebox': (.4, .3), 'fruit_machine': (.33, .3),
        'pub_table': (.4, .4), 'decor:pubStool': (.18, .18), 'decor:pubDartboard': (.23, .05), 'decor:cardboardBox': (.28, .24), 'cinema_screen': (1.5, .06), 'pool_basin': (3.6, 1.35), 'home_bar': (1.1, .3), 'furniture:neon_sign': (.5, .04), 'furniture:island': (.8, .42),
        'workbench': (.9, .35), 'chest': (.28, .26), 'tyre_stack': (.33, .33), 'decor:storageRack': (.9, .3), 'furniture:open_shelves': (.45, .2)}
HANG = {'furniture:tv_65': 1.35, 'wall_units': 1.85, 'wash_mirror': 1.6, 'coach_wall': 1.5, 'furniture:wall_cupboards': 1.85, 'furniture:bath_cabinet': 1.6, 'furniture:bath_mirror': 1.55, 'furniture:towel_rail': 1.0, 'furniture:painting': 1.6, 'furniture:canvas_art': 1.6, 'furniture:poster_frame': 1.6,
        'furniture:wall_clock': 2.0, 'furniture:wall_shelf': 1.5, 'decor:pubDartboard': 1.73, 'cinema_screen': 1.45, 'furniture:neon_sign': 1.85, 'coach_board': 1.5}
FLAT = {'furniture:rug_long', 'furniture:rug_round', 'furniture:bath_mat', 'gym_kit:mat'}
TALL = {'furniture:wardrobe2', 'wardrobe', 'furniture:bookcase', 'furniture:cube_shelves', 'furniture:fridge2', 'fridge', 'furniture:pantry', 'furniture:mirror_stand', 'furniture:trophy_cab', 'furniture:open_shelves', 'decor:storageRack', 'jukebox', 'fruit_machine', 'gym_kit:barbell', 'furniture:tv_43', 'cooker', 'furniture:dressing_table', 'garage_bench'}
ROT = {(0, 1): 0, (-1, 0): 1, (0, -1): 2, (1, 0): 3}

def recipe(label, area, tier, r):
    """What stands in a room: (what, how, station)."""
    big = area > 17
    if label in ('Living room', 'Studio'):
        o = [('furniture:tv_65' if tier > 1 else 'furniture:tv_43', 'tv')]
        if label == 'Studio': o = [('furniture:bed_single', 'bed'), ('furniture:tv_43', 'tv'), ('furniture:sofa_2', 'sofa'), ('counter', 'wall'), ('cooker', 'beside counter'), ('fridge', 'beside counter'), ('wall_units', 'over counter')]
        else: o += [('furniture:sofa_3' if area > 14 else 'furniture:sofa_2', 'sofa'), ('furniture:rug_long', 'rug'), ('furniture:coffee_table', 'coffee'), ('furniture:armchair', 'tv side'), ('furniture:bookcase', 'wall'), ('furniture:arc_lamp' if tier > 1 else 'furniture:floor_lamp', 'corner'), ('furniture:canvas_art' if tier > 1 else 'furniture:painting', 'hang')]
        if big: o += [('furniture:armchair', 'tv side'), ('furniture:sideboard', 'wall'), ('furniture:plant_tall', 'corner')]
        return o
    if label == 'Kitchen':
        o = [('counter', 'sink'), ('cooker', 'beside counter'), ('fridge' if tier < 2 else 'furniture:fridge2', 'beside cooker'), ('furniture:washer', 'beside counter'), ('wall_units', 'hang low'), ('wall_units', 'hang low')]
        if area > 12: o += [('furniture:dining_table', 'table 4' if area > 14 else 'table 2')]
        if tier > 2 and area > 20: o += [('furniture:pantry', 'wall')]
        return o + [('furniture:wall_clock', 'hang')]
    if label in ('Dining room', 'Back room'): return [('furniture:dining_table', 'table 4'), ('furniture:sideboard', 'wall'), ('furniture:painting', 'hang'), ('furniture:wall_clock', 'hang'), ('furniture:plant_tall', 'corner')]
    if label in ('Bedroom', 'Master bedroom'):
        dbl = area > 9.5
        o = [('furniture:bed_double' if dbl else 'furniture:bed_single', 'bed'), ('furniture:bedside', 'bedside'), ('furniture:wardrobe2', 'wall')]
        if dbl: o.insert(2, ('furniture:bedside', 'bedside'))
        o += [('furniture:drawers', 'wall')] if area > 8 else []
        if label == 'Master bedroom': o += [('furniture:dressing_table', 'wall'), ('furniture:mirror_stand', 'corner')] + ([('furniture:armchair', 'corner')] if big else [])
        elif r.random() < .5: o += [('furniture:desk2', 'wall')]
        if area > 26: o += [('furniture:wardrobe2', 'wall'), ('furniture:sofa_2', 'wall'), ('furniture:coffee_table', 'before sofa_2'), ('furniture:bookcase', 'wall'), ('furniture:sideboard', 'wall'), ('furniture:plant_tall', 'corner'), ('furniture:floor_lamp', 'corner')]
        return o + [('furniture:rug_long', 'rug'), (r.choice(['furniture:poster_frame', 'furniture:canvas_art', 'furniture:painting']), 'hang')]
    if label in ('Bathroom', 'En-suite'): return [('bath', 'bath'), ('toilet', 'wall'), ('basin', 'wall'), ('wash_mirror', 'over basin'), ('furniture:towel_rail', 'hang'), ('furniture:bath_mat', 'before bath')] + ([('furniture:laundry', 'corner')] if area > 5 else [])
    if label == 'Hallway': return [('furniture:coat_stand', 'corner'), ('furniture:shoe_bench', 'wall'), ('furniture:painting', 'hang'), ('furniture:wall_clock', 'hang')] + ([('furniture:sideboard', 'wall'), ('furniture:plant_tall', 'corner')] if area > 18 else [])
    if label == 'Landing': return [('furniture:poster_frame', 'hang')] + ([('furniture:shelf_low', 'wall'), ('furniture:plant_tall', 'corner')] if area > 12 else [])
    if label == 'Study': return [('furniture:desk2', 'wall'), ('furniture:dining_chair', 'before desk2'), ('furniture:bookcase', 'wall'), ('furniture:bookcase', 'wall'), ('furniture:armchair', 'corner'), ('furniture:rug_round', 'rug'), ('furniture:wall_clock', 'hang')]
    if label in ('Conservatory', 'Garden room'): return [('furniture:sofa_2', 'wall'), ('furniture:coffee_table', 'before sofa_2'), ('furniture:armchair', 'corner'), ('furniture:armchair', 'corner'), ('furniture:plant_tall', 'corner'), ('furniture:plant_tall', 'corner')]
    if label == 'Cinema room': return [('cinema_screen', 'tv'), ('furniture:sofa_3', 'sofa'), ('furniture:sofa_2', 'tv side'), ('furniture:sofa_2', 'tv side'), ('furniture:rug_long', 'rug'), ('furniture:neon_sign', 'hang')]
    if label == 'Home gym': return [('gym_kit:barbell', 'wall'), ('gym_kit:treadmill', 'wall'), ('gym_kit:dumbbells', 'wall'), ('gym_kit:exercise_bike', 'wall'), ('gym_kit:bag', 'open'), ('gym_kit:mat', 'rug')]
    if label == 'Bar': return [('home_bar', 'open'), ('furniture:wall_shelf', 'hang'), ('furniture:wall_shelf', 'hang'), ('furniture:neon_sign', 'hang'), ('pub_table', 'open'), ('decor:pubStool', 'beside pub_table'), ('decor:pubStool', 'beside pub_table')]
    if label == 'Games room': return [('pool_table', 'open'), ('jukebox', 'wall'), ('fruit_machine', 'wall'), ('decor:pubDartboard', 'hang'), ('furniture:sofa_2', 'wall'), ('furniture:neon_sign', 'hang')]
    if label == 'Dressing room': return [('furniture:wardrobe2', 'wall'), ('furniture:wardrobe2', 'wall'), ('furniture:drawers', 'wall'), ('furniture:mirror_stand', 'corner'), ('furniture:wardrobe2', 'wall')]
    if label == 'Pool room': return [('pool_basin', 'open'), ('furniture:armchair', 'corner'), ('furniture:armchair', 'corner'), ('furniture:plant_tall', 'corner'), ('furniture:plant_tall', 'corner')]
    if label == 'Shared landing': return [('furniture:plant_tall', 'corner')] if tier > 1 else []
    if label == 'Store': return [('furniture:open_shelves', 'wall'), ('decor:cardboardBox', 'corner')]
    return []

LOW = {'furniture:tv_43', 'furniture:drawers', 'furniture:sideboard', 'furniture:shelf_low', 'furniture:sofa_2', 'furniture:sofa_3', 'furniture:bed_double', 'furniture:bed_single', 'counter', 'basin', 'toilet', 'furniture:shoe_bench', 'furniture:desk2', 'furniture:washer', 'desk', 'table', 'home_bar', 'workbench'}

class Furnisher:
    def __init__(s, p, tier, colours):
        s.p, s.tier, s.col = p, tier, colours
        s.W = p.walls()
        s.solid = {r['id']: [] for r in p.rooms}; s.hung = {r['id']: [] for r in p.rooms}; s.got = {r['id']: [] for r in p.rooms}
        s.keep = {r['id']: [] for r in p.rooms}; s.pts = {r['id']: [] for r in p.rooms}
        for d in p.doors:
            for sd in (-1, 1):
                x, z = (d['a'], d['c'] + sd * .02) if d['ax'] == 'x' else (d['c'] + sd * .02, d['a'])
                rid = p.at(d['f'], x, z)
                if not rid: continue
                g, w = .95, d['w'] / 2 + .06
                if d['ax'] == 'x': b = (d['a'] - w, d['a'] + w, min(d['c'], d['c'] + sd * g), max(d['c'], d['c'] + sd * g))
                else: b = (min(d['c'], d['c'] + sd * g), max(d['c'], d['c'] + sd * g), d['a'] - w, d['a'] + w)
                s.keep[rid].append(b)
                s.pts[rid].append((x + (sd * .45 if d['ax'] == 'z' else 0), z + (sd * .45 if d['ax'] == 'x' else 0)))
        for t in p.stairs:
            a = p.at(0, (t['x0'] + t['x1']) / 2, (t['z0'] + t['z1']) / 2); b = p.at(1, (t['x0'] + t['x1']) / 2, t['z1'] - .3)
            s.solid[a].append((t['x0'] - .1, t['x1'] + .04, t['z0'], t['z1'])); s.solid[b].append((t['x0'] - .1, t['x1'] + .06, t['z0'] + .6, t['z1']))
            s.keep[a].append((t['x0'], t['x1'], t['z0'] - .9, t['z0'])); s.keep[b].append((t['x0'], t['x1'] + .1, t['z1'], t['z1'] + .95))
            s.pts[a].append(((t['x0'] + t['x1']) / 2, t['z0'] - .4)); s.pts[b].append(((t['x0'] + t['x1']) / 2, t['z1'] + .45))
            if s.p.key == 'home': s.keep[a].append((t['x1'], t['x1'] + .9, t['z1'] - 1.0, t['z1']))
    def inside(s, r, b, m=.05):
        # every part of the box is in the room, off its walls
        for x in np.linspace(b[0], b[1], 4):
            for z in np.linspace(b[2], b[3], 4):
                if s.p.at(r['f'], x, z) != r['id']: return False
        for w in s.W:
            if w['f'] != r['f'] or r['id'] not in (w['A'], w['B']): continue
            if w['ax'] == 'x': t = (w['a0'], w['a1'], w['c'] - IN, w['c'] + IN)
            else: t = (w['c'] - IN, w['c'] + IN, w['a0'], w['a1'])
            if hit(b, t, .001): return False
        return True
    def walkable(s, r, extra=(), pts=None):
        q = r['rects']; x0, x1 = min(a[0] for a in q), max(a[1] for a in q); z0, z1 = min(a[2] for a in q), max(a[3] for a in q)
        st = .08; xs = np.arange(x0 + st / 2, x1, st); zs = np.arange(z0 + st / 2, z1, st)
        ok = np.zeros((len(xs), len(zs)), bool); X, Z = np.meshgrid(xs, zs, indexing='ij')
        for a, b, c, d in q: ok |= (X > a - 1e-6) & (X < b + 1e-6) & (Z > c - 1e-6) & (Z < d + 1e-6)
        def block(b, m):
            dx = np.maximum(np.maximum(b[0] - X, X - b[1]), 0); dz = np.maximum(np.maximum(b[2] - Z, Z - b[3]), 0)
            ok[(dx * dx + dz * dz) < m * m] = False
        for w in s.W:
            if w['f'] == r['f'] and r['id'] in (w['A'], w['B']):
                block((w['a0'], w['a1'], w['c'], w['c']) if w['ax'] == 'x' else (w['c'], w['c'], w['a0'], w['a1']), IN + BODY)
        for b in list(s.solid[r['id']]) + list(extra): block(b, BODY)
        lab, _ = ndimage.label(ok)
        got = set()
        for x, z in (pts if pts is not None else s.pts[r['id']]):
            i, j = int((x - x0) / st), int((z - z0) / st)
            near = lab[max(0, i - 3):i + 4, max(0, j - 3):j + 4]; near = near[near > 0]
            if near.size == 0: return False
            got.add(np.bincount(near).argmax())
        return len(got) <= 1
    def segs(s, r):
        for w in s.W:
            if w['f'] != r['f'] or r['id'] not in (w['A'], w['B']): continue
            sd = 1 if w['B'] == r['id'] else -1
            yield w, ((0, sd) if w['ax'] == 'x' else (sd, 0))
    def gaps(s, r, w, tall):
        o = [(d['a'] - d['w'] / 2 - .08, d['a'] + d['w'] / 2 + .08) for d in s.p.doors if d['f'] == r['f'] and d['ax'] == w['ax'] and abs(d['c'] - w['c']) < .01]
        if tall: o += [(d['a'] - d['w'] / 2 - .05, d['a'] + d['w'] / 2 + .05) for d in s.p.windows if d['f'] == r['f'] and d['ax'] == w['ax'] and abs(d['c'] - w['c']) < .01]
        return o
    def cands(s, r, key, tall, step=.1, off=.02):
        hw, hd = SIZE[key]
        for w, n in s.segs(r):
            g = s.gaps(r, w, tall)
            lo, hi = w['a0'] + IN + hw + .01, w['a1'] - IN - hw - .01
            if hi < lo: continue
            for a in sorted(set(np.round(np.append(np.arange(lo, hi, step), [hi, (lo + hi) / 2]), 3))):
                if any(a + hw > q0 and a - hw < q1 for q0, q1 in g): continue
                c = w['c'] + (IN + hd + off) * (n[0] + n[1])
                x, z = (a, c) if w['ax'] == 'x' else (c, a)
                yield x, z, n, w, a, min(a - lo, hi - a)
    def box(s, key, x, z, n):
        hw, hd = SIZE[key]
        if n[0]: hw, hd = hd, hw
        return (x - hw, x + hw, z - hd, z + hd)
    def put(s, r, key, x, z, n, hang=None, colour=None, solid=True, y=None):
        k, _, item = key.partition(':'); hw, hd = SIZE[key]
        o = dict(kind=k, x=round(float(x), 3), z=round(float(z), 3), rot=ROT[tuple(n)], size=[hw, hd], f=r['f'], solid=bool(solid and hang is None and key not in FLAT))
        if item: o['item'] = item
        if colour or s.col.get(key): o['colour'] = colour or s.col[key]
        if hang is not None: o['wallY'] = hang
        s.p.props.append(o)
        b = s.box(key, x, z, n)
        (s.solid if o['solid'] else s.hung)[r['id']].append(b); s.got[r['id']].append((key, x, z, n, b))
        return o
    def free(s, r, key, b, stand=None):
        if not s.inside(r, b): return False
        if any(hit(b, q) for q in s.solid[r['id']]): return False
        if any(hit(b, q) for q in s.keep[r['id']]): return False
        return s.walkable(r, [b], s.pts[r['id']] + ([stand] if stand else []))
    def last(s, r, name):
        for g in reversed(s.got[r['id']]):
            if g[0].split(':')[-1] == name or g[0] == name: return g
    def place(s, r, key, how, stand=False, along=0):
        p, R = s.p, r['id']; hw, hd = SIZE[key]; doors = s.pts[R]
        far = lambda x, z: min([np.hypot(x - a, z - b) for a, b in doors] or [2])
        if how.startswith('hang') or how == 'tv' and key in HANG:
            best = None
            for x, z, n, w, a, e in s.cands(r, key, True, .1, .0):
                b = s.box(key, x, z, n); y = HANG[key]
                if not s.inside(r, b): continue
                if any(hit(b, q, -.05) for q in s.hung[R] if q not in [g[4] for g in s.got[R] if g[0] in FLAT]): continue
                f = [g for g in s.got[R] if hit((b[0] - .1, b[1] + .1, b[2] - .1, b[3] + .1), g[4]) and g[0] not in FLAT]
                if any(g[0] not in LOW for g in f): continue
                if any(hit(b, q, 0) for q in s.stairbox(r)): continue
                sc = min(e, 1.2) + (1.5 if f else 0) * (1 if how != 'tv' else -1) + s.p.rnd.random() * .5
                if how == 'hang low': sc = 5 if any(g[0] in ('counter', 'furniture:washer') for g in f) else -9
                if how == 'tv': sc += min(e, 1.5) * 2 + s.depth(r, x, z, n) * .5
                if best is None or sc > best[0]: best = (sc, x, z, n)
            if best and best[0] > -5: return s.put(r, key, *best[1:], hang=HANG[key])
            return None
        if how.startswith('over '):
            g = s.last(r, how[5:])
            if not g: return None
            _, x, z, n, b = g; gd = SIZE[g[0]][1]; back = gd + .02 - hd
            return s.put(r, key, x - n[0] * back, z - n[1] * back, n, hang=HANG[key])
        opts = []
        if how.startswith('before '):
            g = s.last(r, how[7:])
            if not g: return None
            _, x, z, n, b = g; dd = SIZE[g[0]][1] + hd + (.02 if key in FLAT or 'chair' in key else .4)
            fx, fz = x + n[0] * dd, z + n[1] * dd; face = (-n[0], -n[1]) if 'chair' in key else n
            if key in FLAT: return s.put(r, key, fx, fz, n) if s.inside(r, s.box(key, fx, fz, n)) else None
            opts = [(0, fx, fz, face)]
        elif how == 'coffee':
            g = s.last(r, 'sofa_3') or s.last(r, 'sofa_2')
            if g: _, x, z, n, b = g; dd = .45 + hd + .38; opts = [(0, x + n[0] * dd, z + n[1] * dd, n)]
        elif how == 'rug':
            g = s.last(r, 'sofa_3') or s.last(r, 'sofa_2') or s.last(r, 'bed_double')
            if g:
                _, x, z, n, b = g; dd = SIZE[g[0]][1] + .55
                cand = [(x + n[0] * dd, z + n[1] * dd, n)]
            else:
                q = max(r['rects'], key=lambda q: (q[1] - q[0]) * (q[3] - q[2])); cand = [((q[0] + q[1]) / 2, (q[2] + q[3]) / 2, (0, 1))]
            for x, z, n in cand:
                for sh in (0, .15, .3, .45):
                    xx, zz = x - n[0] * sh, z - n[1] * sh
                    if s.inside(r, s.box(key, xx, zz, n)): return s.put(r, key, xx, zz, n)
            return None
        elif how.startswith('table'):
            k = int(how[6:]); q = max(r['rects'], key=lambda q: (q[1] - q[0]) * (q[3] - q[2])); cx, cz = (q[0] + q[1]) / 2, (q[2] + q[3]) / 2; best = None
            ch = 'furniture:dining_chair'; dd = hd + .22
            sides = [((0, 1), (0, -dd)), ((0, -1), (0, dd)), ((1, 0), (-dd, 0)), ((-1, 0), (dd, 0))]
            for x in np.arange(q[0] + hw, q[1] - hw, .15):
                for z in np.arange(q[2] + hd, q[3] - hd, .15):
                    sc = -np.hypot(x - cx, z - cz)
                    for use in ([sides] if k == 4 else [sides[:2], sides[2:]]):
                        if best and sc <= best[0]: continue
                        bs = [s.box(key, x, z, (0, 1))] + [s.box(ch, x + o[0], z + o[1], n) for n, o in use]
                        if all(s.inside(r, b) and not any(hit(b, t, .02) for t in s.solid[R] + s.keep[R]) for b in bs) and s.walkable(r, bs): best = (sc, x, z, use)
            if not best: return s.place(r, key, 'table 2') if k == 4 else None
            _, x, z, use = best; o = s.put(r, key, x, z, (0, 1))
            for n, q in use: s.put(r, ch, x + q[0], z + q[1], n)
            return o
        elif how == 'open':
            q = max(r['rects'], key=lambda q: (q[1] - q[0]) * (q[3] - q[2])); cx, cz = (q[0] + q[1]) / 2, (q[2] + q[3]) / 2
            for x in np.arange(q[0] + .3, q[1] - .3, .2):
                for z in np.arange(q[2] + .3, q[3] - .3, .2):
                    for n in ((0, 1), (1, 0)): opts.append((-np.hypot(x - cx, z - cz), x, z, n))
        elif how == 'tv side':
            t = s.last(r, 'tv_43') or s.last(r, 'tv_65') or s.last(r, 'cinema_screen'); so = s.last(r, 'sofa_3') or s.last(r, 'sofa_2')
            if not t: return None
            mx, mz = ((t[1] + so[1]) / 2, (t[2] + so[2]) / 2) if so else (t[1] + t[3][0] * 1.6, t[2] + t[3][1] * 1.6)
            for x, z, n, w, a, e in s.cands(r, key, False):
                dx, dz = mx - x, mz - z; L = np.hypot(dx, dz) or 1; look = (dx * n[0] + dz * n[1]) / L
                opts.append((look * 2 - abs(L - 1.9) - (3 if n == t[3] else 0), x, z, n))
        else:
            for x, z, n, w, a, e in s.cands(r, key, key in TALL):
                sc = s.p.rnd.random() * .15
                if how == 'bed': sc += min(e, .7) * 1.5 + min(far(x, z), 2.5) * .8 + s.depth(r, x, z, n) * .25 - (1.0 if s.overwin(r, w, a, hw) else 0)
                elif how == 'bedside':
                    g = s.last(r, 'bed_double') or s.last(r, 'bed_single')
                    if not g or g[3] != n: continue
                    gap = abs((x - g[1]) * n[1] + (z - g[2]) * n[0]) if True else 0
                    want = SIZE[g[0]][0] + hw + .04; t = abs(x - g[1]) if n[1] else abs(z - g[2])
                    if abs(t - want) > .12: continue
                    if abs((z - g[2]) if n[1] else (x - g[1])) > 1.1: continue
                    sc -= abs(t - want)
                elif how == 'sofa':
                    t = s.last(r, 'tv_43') or s.last(r, 'tv_65') or s.last(r, 'cinema_screen')
                    if t:
                        if n != (-t[3][0], -t[3][1]): continue
                        lat = abs(x - t[1]) if n[1] else abs(z - t[2]); L = abs(z - t[2]) if n[1] else abs(x - t[1])
                        sc -= lat + max(0, L - 4) + max(0, 2 - L)
                elif how == 'tv': sc += min(e, 1.5) * 1.5 + min(s.depth(r, x, z, n), 4) * .8 + min(far(x, z), 2) * .3 - (2 if s.overwin(r, w, a, hw) else 0)
                elif how == 'sink': sc += (2.5 if s.overwin(r, w, a, .5) else 0) - min(e, 2) * .4
                elif how == 'bath': sc += -min(e, 1) - (0 if (w['ax'] == 'x') == (len(r['rects']) and (r['rects'][0][1] - r['rects'][0][0]) < 2 * hw + .4) else .3) + min(far(x, z), 2) * .5
                elif how == 'corner': sc += -min(e, 1.5) * 2 + min(far(x, z), 2) * .4
                elif how.startswith('beside '):
                    g = s.last(r, how[7:]) or s.last(r, 'counter')
                    if not g: continue
                    bb = s.box(key, x, z, n); gx = max(g[4][0] - bb[1], bb[0] - g[4][1], 0) + max(g[4][2] - bb[3], bb[2] - g[4][3], 0)
                    sc -= gx * 2 + (0 if n == g[3] else 1.0)
                else: sc += -min(e, 1.5) * .8 + min(far(x, z), 2) * .3
                opts.append((sc, x, z, n))
            if how.startswith('beside pub') and s.last(r, 'pub_table'):
                g = s.last(r, 'pub_table'); opts = [(0, g[1] + q * (SIZE[g[0]][0] + hw + .08), g[2], (-q, 0)) for q in (-1, 1)]
            if how == 'sofa' and s.tier > 1:
                t = s.last(r, 'tv_65') or s.last(r, 'cinema_screen')
                if t and s.depth(r, t[1], t[2], t[3]) > 4.4: opts += [(1, t[1] + t[3][0] * q, t[2] + t[3][1] * q, (-t[3][0], -t[3][1])) for q in (3.0, 2.7, 3.3)]
        for sc, x, z, n in sorted(opts, key=lambda o: -o[0]):
            b = s.box(key, x, z, n)
            st = (x + n[0] * (hd + .42) + n[1] * along * hw, z + n[1] * (hd + .42) - n[0] * along * hw) if stand or key in ('counter', 'cooker', 'fridge', 'toilet', 'basin', 'bath', 'wardrobe', 'furniture:wardrobe2', 'furniture:fridge2') else None
            if key.endswith('bag'): st = None
            if s.free(r, key, b, st):
                o = s.put(r, key, x, z, n)
                if st: s.pts[R].append(st); o['_st'] = st
                return o
        return None
    def stairbox(s, r): return [(t['x0'] - .1, t['x1'] + .05, t['z0'], t['z1']) for t in s.p.stairs if s.p.at(r['f'], (t['x0'] + t['x1']) / 2, t['z1'] - .3) == r['id']]
    def overwin(s, r, w, a, hw): return any(d['f'] == r['f'] and d['ax'] == w['ax'] and abs(d['c'] - w['c']) < .01 and a + hw > d['a'] - d['w'] / 2 and a - hw < d['a'] + d['w'] / 2 for d in s.p.windows)
    def depth(s, r, x, z, n):
        t = .2
        while t < 9 and s.p.at(r['f'], x + n[0] * t, z + n[1] * t) == r['id']: t += .1
        return t
    def furnish(s, r, items=None):
        area = sum((q[1] - q[0]) * (q[3] - q[2]) for q in r['rects']); miss = []
        for it in items if items is not None else recipe(r['label'], area, s.tier, s.p.rnd):
            o = s.place(r, it[0], it[1], len(it) > 2, it[2].get('along', 0) if len(it) > 2 and isinstance(it[2], dict) else 0)
            if o is None: miss.append(it[0])
            elif len(it) > 2:
                for st in (it[2] if isinstance(it[2], list) else [it[2]]):
                    q = dict(st); n = {0: (0, 1), 1: (-1, 0), 2: (0, -1), 3: (1, 0)}[o['rot']]; hw = o['size'][0]
                    sh = q.pop('along', 0) * hw; x, z = o['x'] + n[1] * sh + n[0] * (o['size'][1] + .4), o['z'] - n[0] * sh + n[1] * (o['size'][1] + .4)
                    if o.get('wallY') is not None: x, z = o['x'] + n[0] * .5, o['z'] + n[1] * .5
                    box = q.pop('_box', None); q.update(x=round(x, 3), z=round(z, 3), f=r['f'])
                    (s.p.containers if box else s.p.stations).append(q)
        if miss: print('   ', s.p.key, r['label'], r['f'], 'no room for', ', '.join(miss))

def ownseat(o):
    """The chair a computer desk brings with it: nothing else may stand there."""
    if (o.get('item') or o['kind']) not in ('computer_desk', 'terminal_desk'): return None
    n = {0: (0, 1), 1: (-1, 0), 2: (0, -1), 3: (1, 0)}[o['rot']]; hd = max(.31, o['size'][1]); x, z = o['x'] + n[0] * (hd + .36), o['z'] + n[1] * (hd + .36)
    return (x - .25, x + .25, z - .25, z + .25)

def hit(a, b, m=0): return a[0] < b[1] - m and a[1] > b[0] + m and a[2] < b[3] - m and a[3] > b[2] + m

# -------------------------------------------------------------------- finishes
FIN = {0: dict(floor=['f_grey_carpet', 'f_cream_carpet', 'f_red_carpet'], wall=['w_magnolia', 'w_white', 'w_sage', 'w_blush'], hard='f_stone_tiles', kwall='w_white', bwall='w_tiles', hall='f_brown_carpet'),
       1: dict(floor=['f_cream_carpet', 'f_oak', 'f_oat_carpet'], wall=['w_magnolia', 'w_sage', 'w_slate_blue', 'w_white'], hard='f_stone_tiles', kwall='w_magnolia', bwall='w_tiles', hall='f_oak'),
       2: dict(floor=['f_oak', 'f_grey_carpet', 'f_cream_carpet'], wall=['w_white', 'w_sage', 'w_navy', 'w_stone'], hard='f_slate_tiles', kwall='w_white', bwall='w_tiles', hall='f_oak'),
       3: dict(floor=['f_walnut', 'f_oak', 'f_cream_carpet'], wall=['w_white', 'w_stone', 'w_navy', 'w_sage'], hard='f_slate_tiles', kwall='w_white', bwall='w_tiles', hall='f_check_tiles')}
def finish(p, tier):
    F = FIN[tier]; r = p.rnd
    for q in p.rooms:
        l = q['label']
        if q['floor'] is None: q['floor'] = F['hard'] if l in ('Kitchen', 'Bathroom', 'En-suite', 'Conservatory', 'Pool room', 'Garden room') else F['hall'] if l in ('Hallway',) else ('f_brown_carpet' if tier < 2 else 'f_oat_carpet') if l == 'Landing' else 'f_grey_carpet' if l in ( 'Cinema room', 'Store') else 'gym' if l == 'Home gym' else r.choice([f for f in F['floor'] if 'carpet' in f] if 'edroom' in l else F['floor'])
        if l == 'Shared landing': q['floor'], q['wall'] = ('f_oat_carpet', 'w_stone') if p.key[0] == 'a' else ('f_slate_tiles', 'paint|#dedacb|#cfcaba') if tier > 1 else ('concrete', 'paint|#dcd8c6|#c8c3b0')
        if q['wall'] is None: q['wall'] = F['bwall'] if l in ('Bathroom', 'En-suite', 'Pool room') else 'w_white' if l in ('Conservatory', 'Garden room') else F['kwall'] if l in ('Kitchen', 'Store') else 'w_magnolia' if tier < 2 and l in ('Hallway', 'Landing') else 'w_white' if l in ('Hallway', 'Landing') else 'w_charcoal' if l in ('Cinema room',) else r.choice(F['wall'])

def pack(p, base, name=None, objective=None):
    walls = p.walls()
    lv = {k: base[k] for k in ('id', 'district', 'theme', 'weather') if k in base}
    lv['name'] = name or base['name']; lv['objective'] = objective or base.get('objective')
    lv['bounds'] = dict(minX=-.3, maxX=round(p.W + .3, 2), minZ=-.3, maxZ=round(p.D + .3, 2)); lv['deep'] = True
    lv['pickups'], lv['encounters'], lv['breakables'], lv['facades'], lv['walls'] = [], [], [], [], []
    up = lambda f: round(f * RISE, 3)
    def fy(o): o = {k: v for k, v in o.items() if k != '_st'}; o['y'] = up(o.pop('f')); return o
    lv['props'] = [fy(o) for o in p.props]; lv['stations'] = [fy(o) for o in p.stations]; lv['containers'] = [fy(o) for o in p.containers]
    lights = []
    for r in p.rooms:
        for q in r['rects']:
            a, b, c, d = q
            if (b - a) * (d - c) < 5 and q is not r['rects'][0]: continue
            nx = max(1, round((b - a) / 5.5))
            for i in range(nx):
                x, z = a + (b - a) * (2 * i + 1) / (2 * nx), (c + d) / 2
                for t in p.stairs:
                    if t['x0'] < x < t['x1'] + .1 and t['z0'] < z < t['z1']: x = t['x1'] + .5
                cold = r['label'] in ('Kitchen', 'Bathroom', 'En-suite', 'Home gym', 'Garage', 'Store')
                lights.append(dict(x=round(x, 2), z=round(z, 2), y=up(r['f']), f=r['f'], room=r['label'], colour=0xfff2e0 if cold else 0xffd9a8, intensity=10, range=round(min(9, np.hypot((b - a) / nx, d - c) + 1.5), 1)))
    lv['lights'] = lights
    lv['house'] = dict(H=H, rise=RISE, rooms=[{k: r[k] for k in ('id', 'label', 'f', 'rects', 'floor', 'wall')} for r in p.rooms],
                       walls=[{k: (round(v, 3) if isinstance(v, float) else v) for k, v in w.items()} for w in walls], doors=p.doors, windows=p.windows, stairs=p.stairs)
    return lv

def draw(p, name):
    import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt; from matplotlib.patches import Rectangle as R
    fs = sorted({r['f'] for r in p.rooms}); fig, ax = plt.subplots(1, len(fs), figsize=(max(5, p.W * .75) * len(fs), max(4, p.D * .75)), squeeze=False)
    for f, a in zip(fs, ax[0]):
        for r in p.rooms:
            if r['f'] == f:
                for q in r['rects']: a.add_patch(R((q[0], q[2]), q[1] - q[0], q[3] - q[2], fc='#f4efe2'))
                q = r['rects'][0]; a.text((q[0] + q[1]) / 2, (q[2] + q[3]) / 2, r['label'], ha='center', color='#a04020', fontsize=8)
        for w in p.walls():
            if w['f'] == f: a.plot(*(([w['a0'], w['a1']], [w['c']] * 2) if w['ax'] == 'x' else ([w['c']] * 2, [w['a0'], w['a1']])), 'k', lw=3 if w['A'] and w['B'] else 6)
        for d, c in [(d, 'w') for d in p.doors] + [(d, '#58a0e0') for d in p.windows]:
            if d['f'] == f: s = [d['a'] - d['w'] / 2, d['a'] + d['w'] / 2]; a.plot(*((s, [d['c']] * 2) if d['ax'] == 'x' else ([d['c']] * 2, s)), color=c, lw=3)
        for t in p.stairs:
            for i in range(t['n'] - 1): a.add_patch(R((t['x0'], t['z0'] + i * GOING), t['x1'] - t['x0'], GOING, fc='#d8c8a8' if f == 0 else 'w', ec='#806040', lw=.6))
        for o in p.props:
            if o['f'] == f:
                hw, hd = o['size']; hw, hd = (hd, hw) if o['rot'] & 1 else (hw, hd); n = {0: (0, 1), 1: (-1, 0), 2: (0, -1), 3: (1, 0)}[o['rot']]
                a.add_patch(R((o['x'] - hw, o['z'] - hd), 2 * hw, 2 * hd, fc='none' if not o['solid'] else '#9ab08a', ec='#405030', lw=.8)); a.plot([o['x'], o['x'] + n[0] * hd * .9], [o['z'], o['z'] + n[1] * hd * .9], color='#c03020', lw=.8)
                a.text(o['x'], o['z'], (o.get('item') or o['kind'])[:9], fontsize=5, ha='center')
        for q in p.stations + p.containers:
            if q['f'] == f: a.plot(q['x'], q['z'], 'b.', ms=4)
        a.set_xlim(-.4, p.W + .4); a.set_ylim(p.D + .4, -.4); a.set_aspect('equal'); a.set_title(f'{name} floor {f}', fontsize=8)
    os.makedirs(ROOT + '/Logs/interiors', exist_ok=True); fig.tight_layout(); fig.savefig(f'{ROOT}/Logs/interiors/{name}.png', dpi=70); plt.close(fig)

# -------------------------------------------------------------------- your own house, 14 Tanner Road
def home():
    base = LEVELS['levels']['home']; S = {}
    for s in base['stations']: S.setdefault(s['id'], []).append({k: v for k, v in s.items() if k not in 'xz'})
    one = lambda i: S[i][0]; train = {s['tab']: s for s in S['train']}
    p = terrace('home', True, {'back': 'Dining room', 'front bed': 'Bedroom', 'rear bed': 'Gym'})
    d = p.D
    p.room('Garage', 0, (0, p.W, d, d + 5.4)); p.door(0, 'x', d, 2.35); p.door(0, 'x', d + 5.4, 3.5, 2.9, 'shutter', y1=2.25); p.D = d + 5.4
    t = p.stairs[0]; t['cellar'] = True
    p.exits.append(dict(x=t['x1'], z=t['z1'] - .5, dx=1, dz=0, f=0, cellar=True)); p.entries.append(dict(x=t['x1'] + .55, z=t['z1'] - .5, yaw=90, f=0))
    look = dict(Hallway=('f_brown_carpet', 'w_magnolia'), **{'Living room': ('f_red_carpet', 'w_stone'), 'Dining room': ('f_oak', 'w_magnolia'), 'Kitchen': ('f_stone_tiles', 'w_tiles'), 'Garage': ('concrete', 'w_brick'), 'Bedroom': ('f_oat_carpet', 'w_slate_blue'), 'Gym': ('gym', 'w_white'), 'Landing': ('f_brown_carpet', 'w_magnolia'), 'Bathroom': ('f_stone_tiles', 'w_tiles')})
    for r in p.rooms: r['floor'], r['wall'] = look[r['label']]
    col = {'furniture:sofa_3': '#4a5a3a', 'furniture:coffee_table': '#8a5a32', 'furniture:bed_double': '#3a4a6a', 'furniture:armchair': '#4a5a3a'}
    F = Furnisher(p, 0, col); by = {r['label']: r for r in p.rooms}
    def al(st, a): return dict(st, along=a)
    F.furnish(by['Hallway'], [('furniture:shoe_bench', 'wall'), ('furniture:wall_clock', 'hang'), ('furniture:painting', 'hang')])
    F.furnish(by['Living room'], [('furniture:tv_43', 'tv', one('tv')), ('furniture:sofa_3', 'sofa', al(one('sofa'), .95)), ('furniture:rug_long', 'rug'), ('furniture:coffee_table', 'coffee'), ('furniture:armchair', 'tv side'), ('furniture:bookcase', 'wall'), ('furniture:floor_lamp', 'corner'), ('furniture:painting', 'hang')])
    F.furnish(by['Dining room'], [('computer_desk', 'wall', one('computer')), ('table', 'wall', one('contacts')), ('furniture:dining_table', 'table 4'), ('furniture:sideboard', 'wall'), ('furniture:poster_frame', 'hang')])
    F.furnish(by['Kitchen'], [('counter', 'sink', [al(one('kitchen'), 0), al(one('cupboard'), -.8), al(one('sink'), .55)]), ('cooker', 'beside counter', one('cooker')), ('fridge', 'beside cooker', one('fridge')), ('wall_units', 'hang low'), ('furniture:wall_clock', 'hang')])
    F.furnish(by['Garage'], [('garage_bench', 'wall', one('garage')), ('chest', 'corner', one('storage')), ('decor:storageRack', 'wall', one('bike_rack')), ('tyre_stack', 'corner'), ('furniture:washer', 'wall'), ('decor:cardboardBox', 'corner')])
    F.furnish(by['Bedroom'], [('furniture:bed_double', 'bed', al(one('bed'), 1.35)), ('furniture:bedside', 'bedside', dict({k: v for k, v in base['containers'][0].items() if k not in 'xz'}, _box=True)), ('wardrobe', 'wall', one('wardrobe')), ('desk', 'wall', one('tin')), ('furniture:mirror_stand', 'corner', one('mirror')), ('furniture:rug_long', 'rug'), ('furniture:poster_frame', 'hang')])
    F.furnish(by['Bathroom'], [('bath', 'bath', one('shower')), ('toilet', 'wall', one('toilet')), ('basin', 'wall', one('basin')), ('wash_mirror', 'over basin'), ('furniture:towel_rail', 'hang'), ('furniture:bath_mat', 'before bath')])
    F.furnish(by['Gym'], [('gym_kit:dumbbells', 'wall', train['dumbbells']), ('gym_kit:bag', 'open', train['bag']), ('coach_wall', 'hang', one('gym'))])
    # the spaces for kit he can still buy, and Mo's sparring, stand clear round the room
    r = by['Gym']; q = r['rects'][0]; spots = []
    for x in np.arange(q[0] + .55, q[1] - .4, .35):
        for z in np.arange(q[2] + .55, q[3] - .4, .35):
            if F.walkable(r, pts=F.pts[r['id']] + [(x, z)]): spots.append((x, z))
    used = [(s['x'], s['z']) for s in p.stations if s['f'] == 1 and p.at(1, s['x'], s['z']) == r['id']]
    for st in [train[k] for k in train if k not in ('dumbbells', 'bag')] + S['sparring']:
        x, z = max(spots, key=lambda c: min([np.hypot(c[0] - a, c[1] - b) for a, b in used] or [9])); used.append((x, z))
        p.stations.append(dict(st, x=round(float(x), 3), z=round(float(z), 3), f=1))
    F.furnish(by['Landing'], [('furniture:poster_frame', 'hang')])
    want = {(s['id'], s.get('tab')) for s in base['stations']}; have = {(s['id'], s.get('tab')) for s in p.stations}
    assert want == have, want - have
    lv = pack(p, base); e, x = p.entries, p.exits
    lv['entries'] = [dict(id='start', x=float(by['Bedroom']['rects'][0][0] + .75), z=3.0, yaw=0, y=round(RISE, 3), facing=1), dict(id='door', x=e[0]['x'], z=e[0]['z'], yaw=e[0]['yaw'], y=0, facing=1), dict(id='basement', x=e[1]['x'], z=e[1]['z'], yaw=e[1]['yaw'], y=0, facing=1)]
    lv['exits'] = []
    for o, q in zip(base['exits'], x): lv['exits'].append(dict({k: v for k, v in o.items() if k not in 'xz'}, x=round(q['x'] + q['dx'] * .5, 3), z=round(q['z'] + q['dz'] * .5, 3), y=0, spot=True))
    return p, lv

TIER = {'h_tanner_9': 1, 'h_hollins_27': 1, 'h_parkside_6': 2, 'f_lowry_3': 0, 'f_hollins_41': 0, 'f_fairclough_12': 1, 'f_kirkgate_58b': 1, 'f_kingsway_7': 2}
SOFA = ['#3a4a6a', '#5a5a5e', '#6a4a3a', '#4a5a4a', '#7a6a58', '#2f3f3c']
def prop(key):
    src = PROPS[key]; base = src['viewing']; tier = TIER.get(key, 3); labels = [f['label'] for f in base['facades']]
    if key == 'h_tanner_9': p = terrace(key, True, {'back': 'Dining room', 'front bed': 'Bedroom', 'rear bed': 'Bedroom'}); p.mirror()
    elif key == 'h_hollins_27': p = semi(key, None)
    elif key == 'f_lowry_3': p = studio(key)
    else: p = corridor(key + (' mansion' if key[0] == 'm' else ''), labels, key[:2] in ('f_', 'a_')); p.key = key
    if key not in ('h_tanner_9', 'h_hollins_27') and p.rnd.random() < .5: p.mirror()
    if key in BLOCK: shared(p)
    finish(p, tier)
    c = p.rnd.choice(SOFA); wood = p.rnd.choice(['#8a5a32', '#c8a070', '#5a3a22'])
    F = Furnisher(p, tier, {k: c for k in ('furniture:sofa_3', 'furniture:sofa_2', 'furniture:armchair', 'furniture:bed_double', 'furniture:bed_single')} | {k: wood for k in ('furniture:coffee_table', 'furniture:dining_table', 'furniture:dining_chair')})
    for r in p.rooms: F.furnish(r)
    lv = pack(p, base, src['viewing']['name'], base.get('objective'))
    e, x = getattr(p, 'sale', None) or (p.entries[0], p.exits[0])
    info = dict(LEVELS['levels']['property']['stations'][0] if key == 'h_tanner_9' else base['stations'][0]); info['label'] = info['label'].replace(', {PRICE}', '')
    hall = next(r for r in p.rooms if r['label'] == 'Hallway')
    info.update(x=round(e['x'] + x['dx'] * .55, 3), z=round(e['z'] + x['dz'] * .55, 3), y=0); lv['stations'].append(info); e, x = p.entries[0], p.exits[0]
    lv['entries'] = [dict(id=key, x=e['x'], z=e['z'], yaw=e['yaw'], y=0, facing=1)]
    lv['exits'] = [dict({k: v for k, v in base['exits'][0].items() if k not in 'xz'}, x=round(x['x'] + x['dx'] * .45, 3), z=round(x['z'] + x['dz'] * .45, 3), y=0, spot=True)]
    if key in BLOCK: lv['house']['shared'] = dict(level=p.level, lift=key[0] == 'a'); lv['exits'][0]['label'] = 'Take the lift down' if key[0] == 'a' else 'Go down to the street'
    return p, lv

if __name__ == '__main__':
    only = sys.argv[1:]; out = {}
    path = DATA + 'house_plans.json'
    if only and os.path.exists(path): out = json.load(open(path))
    for k in ['home'] + list(PROPS):
        if only and k not in only: continue
        p, lv = home() if k == 'home' else prop(k)
        # can you get everywhere? every doorway, stair and thing to use, in every room
        F = Furnisher(p, 0, {})
        for o in p.props:
            if o['solid']:
                rid = p.at(o['f'], o['x'], o['z']); hw, hd = o['size']; hw, hd = (hd, hw) if o['rot'] & 1 else (hw, hd); F.solid[rid].append((o['x'] - hw, o['x'] + hw, o['z'] - hd, o['z'] + hd))
        for q in p.stations + p.containers: F.pts[p.at(q['f'], q['x'], q['z'])].append((q['x'], q['z']))
        bad = [r['label'] + str(r['f']) for r in p.rooms if not F.walkable(r)]
        for o in p.props:
            s = ownseat(o)
            if s: bad += [f"{q.get('item') or q['kind']} in the desk's own chair" for q in p.props if q is not o and q['solid'] and q['f'] == o['f'] and hit(s, F.box((q['kind'] + ':' + q['item']) if q.get('item') else q['kind'], q['x'], q['z'], {0: (0, 1), 1: (-1, 0), 2: (0, -1), 3: (1, 0)}[q['rot']]), .02)]
        thin = [f"{r['label']}{r['f']} {min(r['rects'][0][1] - r['rects'][0][0], r['rects'][0][3] - r['rects'][0][2]):.1f}" for r in p.rooms if min(r['rects'][0][1] - r['rects'][0][0], r['rects'][0][3] - r['rects'][0][2]) < {'Bathroom': 1.7, 'En-suite': 1.6, 'Hallway': 1, 'Landing': 1, 'Store': .9}.get(r['label'], 2.0)]
        if thin: print('   THIN', thin)
        print(k, f'{p.W:.1f} x {p.D:.1f} m', len(p.rooms), 'rooms', len(p.props), 'things', len(p.stations), 'uses', 'BLOCKED ' + ', '.join(bad) if bad else 'all reachable')
        out[k] = lv; draw(p, k)
    json.dump(out, open(path, 'w'), separators=(',', ':'), default=float)
    print(os.path.getsize(path) // 1024, 'KB')
