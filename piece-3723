# What's behind the glass of the town's shops and offices: small lit rooms built and rendered here (Blender's Python, Cycles), one to a
# trade. Everything in them is made in this file: no outside pictures, no brands, no people. python3 windows.py <out folder> <font.ttf> [cells]
import bpy, sys, math, random, os
from mathutils import Vector, Matrix, Euler
OUT, FONT = sys.argv[1], sys.argv[2]; ONLY = [int(x) for x in sys.argv[3:]]
R = random.Random(1)
M = {}; G = {}
def mat(c, rough=.6, metal=0, glow=0, clear=0):
    k = (tuple(round(x, 3) for x in c), rough, metal, glow, clear)
    if k in M: return M[k]
    m = bpy.data.materials.new('m%d' % len(M)); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if glow: b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = glow
    if clear: b.inputs['Transmission Weight'].default_value = clear; b.inputs['IOR'].default_value = 1.2
    M[k] = m; return m
def add(verts, faces, m, smooth=False):
    v, f, s = G.setdefault((m.name, smooth), ([], [], m)); n = len(v); v += verts; f += [[i + n for i in q] for q in faces]
def box(x, y, z, w, d, h, m, rz=0, rx=0, ry=0):
    """centre x, y; foot z"""
    c = Matrix.Translation((x, y, z)) @ Euler((rx, ry, rz)).to_matrix().to_4x4(); b = min(w, d, h) * .08; b = min(b, .012)
    p = []
    for zz, i in ((0, b), (b, 0), (h - b, 0), (h, b)): p += [c @ Vector((sx * (w / 2 - i), sy * (d / 2 - i), zz)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    f = [(3, 2, 1, 0), (12, 13, 14, 15)]
    for r in range(3): f += [(r * 4 + i, r * 4 + (i + 1) % 4, r * 4 + 4 + (i + 1) % 4, r * 4 + 4 + i) for i in range(4)]
    add(p, f, m)
def lathe(x, y, z, prof, m, n=18, rx=0, ry=0, rz=0, sx=1, sy=1):
    c = Matrix.Translation((x, y, z)) @ Euler((rx, ry, rz)).to_matrix().to_4x4(); p = [c @ Vector((r * math.cos(a * 2 * math.pi / n) * sx, r * math.sin(a * 2 * math.pi / n) * sy, h)) for r, h in prof for a in range(n)]
    f = [(k * n + i, k * n + (i + 1) % n, k * n + n + (i + 1) % n, k * n + n + i) for k in range(len(prof) - 1) for i in range(n)]; f += [tuple(range(n))[::-1], tuple(range((len(prof) - 1) * n, len(prof) * n))]; add(p, f, m, True)
def ball(x, y, z, r, m, sx=1, sy=1, sz=1, n=14, rz=0, rx=0, ry=0): lathe(x, y, z, [(max(.001, r * math.sin(t * math.pi / 8)), -r * math.cos(t * math.pi / 8) * sz) for t in range(9)], m, n, rx, ry, rz, sx, sy)
def ring(x, y, z, r, t, m, rx=math.pi / 2, n=28, k=8, sx=1, sz=1):
    c = Matrix.Translation((x, y, z)) @ Euler((rx, 0, 0)).to_matrix().to_4x4(); p = [c @ Vector(((r + t * math.cos(b * 2 * math.pi / k)) * math.cos(a * 2 * math.pi / n) * sx, (r + t * math.cos(b * 2 * math.pi / k)) * math.sin(a * 2 * math.pi / n) * sz, t * math.sin(b * 2 * math.pi / k))) for a in range(n) for b in range(k)]
    add(p, [(a * k + b, ((a + 1) % n) * k + b, ((a + 1) % n) * k + (b + 1) % k, a * k + (b + 1) % k) for a in range(n) for b in range(k)], m, True)
def rod(a, b, r, m, n=10):
    a, b = Vector(a), Vector(b); q = (b - a).to_track_quat('Z', 'Y').to_euler(); lathe(*a, [(r, 0), (r, (b - a).length)], m, n, q.x, q.y, q.z)
font = None
def text(s, x, y, z, size, m, rx=math.pi / 2):
    global font
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = s; cu.size = size; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.extrude = .002; font = font if font and font.users >= 0 else bpy.data.fonts.load(FONT); cu.font = font; cu.materials.append(m); o = bpy.data.objects.new('t', cu); o.location = (x, y, z); o.rotation_euler = (rx, 0, 0); bpy.context.scene.collection.objects.link(o)
def sign(s, x, y, z, w, h, bg, fg, size=None, glow=0):
    box(x, y, z - h / 2, w, .012, h, mat(bg, .5, 0, glow)); lines = s.split('|'); size = size or min(h / len(lines) * .72, w / max(len(l) for l in lines) * 1.75)
    for i, l in enumerate(lines): text(l, x, y - .012, z + ((len(lines) - 1) / 2 - i) * size * 1.12, size, mat(fg, .5, 0, glow))
WHITE, GREY, DARK = (.78, .78, .75), (.35, .36, .37), (.03, .03, .033); PINE, OAK, WALNUT = (.55, .36, .19), (.33, .19, .09), (.12, .06, .03); STEEL = (.6, .61, .62)
steel = lambda: mat(STEEL, .28, 1)
def room(wall, floor, depth=4.6, tubes=3, warm=0, power=1.0, ceil=(.7, .7, .68)):
    """The window looks in over y = 0: 2.8 m across, from 0.9 m up to 3.0."""
    W, H = 6.4, 3.35; box(0, depth, 0, W, .05, H, mat(wall, .85)); box(-W / 2, depth / 2, 0, .05, depth, H, mat(wall, .85)); box(W / 2, depth / 2, 0, .05, depth, H, mat(wall, .85)); box(0, depth / 2, -.05, W, depth, .05, mat(floor, .45)); box(0, depth / 2, H, W, depth, .05, mat(ceil, .9))
    for i in range(tubes):
        y = .7 + i * (depth - 1.1) / max(1, tubes - 1); c = (1, .97 - warm * .10, .90 - warm * .28)
        for x in (-1.5, 1.5): box(x, y, H - .09, 1.3, .16, .05, mat(c, .5, 0, 9 * power)); box(x, y, H - .04, 1.36, .22, .04, mat(WHITE))
def bag(x, y, z, w, d, h, m, lab):
    """a paper or foil sack standing up: full in the middle, pinched along the top"""
    lv = [(0, .92, .86), (.06, 1, 1), (.45, 1.02, 1.05), (.78, .98, .80), (.92, .96, .16), (1, .97, .10)]; p = [Vector((x + sx * w / 2 * a, y + sy * d / 2 * b, z + t * h)) for t, a, b in lv for sx, sy in ((-1, -1), (0, -1.12), (1, -1), (1, 1), (0, 1.12), (-1, 1))]
    add(p, [(k * 6 + i, k * 6 + (i + 1) % 6, k * 6 + 6 + (i + 1) % 6, k * 6 + 6 + i) for k in range(5) for i in range(6)] + [tuple(range(30, 36))], m, True); box(x, y - d * .60, z + h * .28, w * .72, .008, h * .34, lab)
def shelf(y, z, w=4.6, d=.34, m=None, x=0): box(x, y, z - .025, w, d, .025, m or mat(WHITE, .4)); box(x, y - d / 2, z - .035, w, .012, .045, m or mat(WHITE, .4))
PACK = [(.62, .05, .04), (.05, .16, .45), (.75, .52, .03), (.06, .33, .12), (.80, .78, .72), (.45, .06, .28), (.85, .30, .03), (.04, .35, .45), (.25, .07, .35), (.70, .70, .72), (.08, .08, .09), (.55, .30, .12)]
def goods(y, z, x0, x1, kind='mix', pal=PACK, hi=.26, face=1):
    x = x0
    while x < x1:
        c = R.choice(pal); lab = R.choice(pal); k = kind if kind != 'mix' else R.choice(['box', 'box', 'can', 'bottle', 'bag']); n = R.randint(2, 5); h = hi * R.uniform(.62, 1)
        if k == 'box':
            w = R.uniform(.07, .16)
            for i in range(n):
                if x > x1: break
                box(x + w / 2, y, z, w * .96, .16, h, mat(c, .45), R.uniform(-.03, .03)); box(x + w / 2, y - .081, z + h * R.choice([.45, .55]), w * .82, .004, h * .30, mat(lab, .45)); box(x + w / 2, y - .082, z + h * .12, w * .5, .004, h * .10, mat(WHITE, .5)); x += w
        elif k == 'can':
            r = R.uniform(.035, .05); h = R.uniform(.11, .16)
            for i in range(n):
                if x > x1: break
                for lv in range(2 if hi > .24 else 1): lathe(x + r, y - .03, z + lv * h, [(r * .92, 0), (r, .008), (r, h * .2)], steel()); lathe(x + r, y - .03, z + lv * h, [(r, h * .1), (r, h * .9)], mat(c, .3)); lathe(x + r, y - .03, z + lv * h, [(r * 1.004, h * .35), (r * 1.004, h * .65)], mat(lab, .3)); lathe(x + r, y - .03, z + lv * h, [(r, h * .9), (r * .92, h * .97), (r * .85, h * .97)], steel())
                x += r * 2.1
        elif k == 'bottle':
            r = R.uniform(.03, .043)
            for i in range(n):
                if x > x1: break
                lathe(x + r, y - .02, z, [(r * .9, 0), (r, .01), (r, h * .62), (r * .4, h * .80), (r * .36, h * .94)], mat(c, .15)); lathe(x + r, y - .02, z, [(r * .42, h * .92), (r * .42, h)], mat(lab, .4)); lathe(x + r, y - .02, z, [(r * 1.01, h * .2), (r * 1.01, h * .5)], mat(R.choice([lab, WHITE]), .5)); x += r * 2.15
        else:
            w = R.uniform(.11, .17)
            for i in range(n):
                if x > x1: break
                bag(x + w / 2, y, z, w * .97, w * .5, h, mat(c, .28), mat(lab, .35)); x += w * 1.02
        x += R.uniform(.004, .03)
def shelves(y, zs, x0=-2.5, x1=2.5, kind='mix', pal=PACK, hi=.26, m=None, gap=.03):
    for z in zs: shelf(y, z, x1 - x0, .34, m, (x0 + x1) / 2); goods(y, z, x0 + .03, x1 - .03, kind, pal, hi)
def bench(h=.92, d=.55, m=None): box(0, .36, 0, 6, d, h, m or mat(WHITE, .35))   # the window's own display shelf
def tiles(y, x0, x1, z0, z1, c, s=.15, g=(.45, .45, .43)):
    box((x0 + x1) / 2, y, z0, x1 - x0, .02, z1 - z0, mat(g, .9)); m = [mat([min(1, v * k) for v in c], .12) for k in (.94, 1, 1.05)]
    for i in range(int((x1 - x0) / s)):
        for j in range(int((z1 - z0) / s)): box(x0 + (i + .5) * s, y - .012, z0 + j * s + .003, s - .007, .012, s - .007, R.choice(m))
def potplant(x, y, z, h=.6, pot=(.30, .12, .07)):
    lathe(x, y, z, [(.08, 0), (.11, .19), (.118, .19), (.118, .22), (.09, .22)], mat(pot, .7))
    for i in range(46):
        a, t, l = R.uniform(0, 6.28), R.uniform(.25, 1.1), R.uniform(.5, 1) * h; s = Vector((x, y, z + .2)); e = s + Vector((math.cos(a) * l * t * .5, math.sin(a) * l * t * .5, l * (1.15 - t * .5))); w = Vector((-math.sin(a), math.cos(a), 0)) * .028; mid = s.lerp(e, .55) + Vector((0, 0, .06)); add([s, mid - w, mid + w, e], [(0, 1, 2), (1, 3, 2)], mat(R.choice([(.05, .16, .04), (.08, .22, .05), (.04, .11, .04)]), .45))
def desk(x, y, m, w=1.5, scr=2):
    box(x, y, .70, w, .75, .035, m)
    for s in (-1, 1): box(x + s * (w / 2 - .05), y, 0, .05, .65, .70, mat(GREY, .4))
    for i in range(scr): q = x + (i - (scr - 1) / 2) * .58; box(q, y + .1, 1.12 - .30, .52, .035, .33, mat(DARK, .3), R.uniform(-.2, .2)); box(q, y + .12, .735, .05, .05, .16, mat(DARK, .3)); box(q, y + .12, .735, .22, .16, .012, mat(DARK, .3))
    for i in range(3): box(x + R.uniform(-.5, .5) * w * .8, y - .2, .737, .21, .30, R.uniform(.004, .06), mat(WHITE, .8), R.uniform(-.3, .3))
    lathe(x + w * .32, y - .1, .737, [(.035, 0), (.04, .09), (.036, .09), (.03, .01)], mat(R.choice(PACK), .3))
def vblinds(open_, x0=-1.7, x1=1.7, c=(.66, .64, .56)):
    x = x0
    while x < x1: box(x, .14, .5, .089, .002, 2.75, mat(c, .8), open_ + R.uniform(-.06, .06)); x += .082
    box(0, .14, 3.22, 3.6, .05, .04, mat(WHITE))
def chair(x, y, m, rz=0, h=.46):
    c, s = math.cos(rz), math.sin(rz); P = lambda a, b: (x + a * c - b * s, y + a * s + b * c)
    box(*P(0, 0), h, .40, .40, .035, m, rz); box(*P(0, .19), h + .18, .40, .03, .26, m, rz)
    for a in (-.17, .17):
        for b in (-.17, .17): box(*P(a, b), 0, .03, .03, h + (.40 if b > 0 else 0), m, rz)

def bakery():
    room((.62, .45, .26), OAK, warm=.8); tiles(4.5, -3, 3, 0, 2.2, (.75, .70, .58)); bench(.86, .7, mat(PINE, .5)); w = mat(PINE, .5); crust = [(.50, .24, .07), (.60, .33, .11), (.42, .18, .05), (.66, .40, .16)]
    for z in (1.35, 1.75, 2.15): shelf(4.2, z, 5.4, .36, w); [ball(-2.5 + i * .27, 4.15, z + .085, .12, mat(R.choice(crust), .65), 1, 1.25, .72) for i in range(19)]
    for k, (y, z) in enumerate(((.20, .87), (.52, 1.02))):
        for i in range(5):
            x = -1.32 + i * .66; box(x, y, z, .60, .31, .02, w); [box(x, y + s * .15, z, .60, .02, .05, w) for s in (-1, 1)]; t = (i + k * 2) % 5
            if t == 0: [ball(x - .18 + a * .18, y - .06 + b * .13, z + .05, .085, mat((.72, .50, .26), .7), 1, 1, .42) for a in range(3) for b in range(2)]          # stotties
            elif t == 1: [lathe(x - .22 + a * .11, y - .12, z + .06, [(.015, 0), (.045, .03), (.05, .13), (.045, .23), (.015, .26)], mat(R.choice(crust), .5), 12, -math.pi / 2) for a in range(5)]
            elif t == 2: [(lathe(x - .2 + a * .135, y - .06 + b * .13, z + .02, [(.045, 0), (.055, .04), (.05, .055)], mat(crust[1], .6)), lathe(x - .2 + a * .135, y - .06 + b * .13, z + .075, [(.052, 0), (.05, .012), (.02, .016)], mat(R.choice([(.80, .38, .48), (.86, .84, .78), (.16, .07, .04)]), .25)), ball(x - .2 + a * .135, y - .06 + b * .13, z + .097, .011, mat((.6, .02, .02), .2))) for a in range(4) for b in range(2)]
            elif t == 3: [(box(x - .2 + a * .2, y, z + .02, .17, .25, .035, mat(crust[1], .55)), [box(x - .2 + a * .2, y - .09 + q * .06, z + .056, .13, .008, .004, mat(crust[2], .6)) for q in range(4)]) for a in range(3)]
            else: [ball(x - .19 + a * .19, y, z + .08, .085, mat(R.choice(crust), .55), 1, 1.35, .8) for a in range(3)]
            sign(R.choice(['85p', '£1.20', '95p', '£1.60', '2 FOR £2']), x + .2, y - .17, z + .07, .15, .09, (.03, .03, .03), (.85, .83, .74))
    sign('STOTTIES|FRESH THIS MORNING', 0, 4.4, 2.75, 2.2, .5, (.03, .035, .03), (.88, .84, .70))
def butcher():
    room((.74, .75, .74), (.30, .13, .10)); tiles(4.5, -3, 3, 0, 3.1, (.78, .79, .77)); bench(.86, .72, steel()); red = [(.42, .035, .03), (.34, .025, .025), (.50, .06, .045)]; fat = mat((.80, .66, .56), .4)
    rod((-2.6, 3.6, 2.72), (2.6, 3.6, 2.72), .018, steel())
    for i in range(12):
        x = -2.4 + i * .43; l = R.uniform(.55, .95); rod((x, 3.6, 2.72), (x, 3.6, 2.6), .008, steel()); m = mat(R.choice(red), .4); lathe(x, 3.6, 2.6 - l, [(.03, 0), (.12, .10), (.14, l * .4), (.09, l * .75), (.03, l)], m, 14, 0, 0, 0, 1, .7); lathe(x + .05, 3.57, 2.6 - l * .8, [(.02, 0), (.07, .1), (.05, l * .5), (.01, l * .7)], fat, 10, 0, 0, 0, 1, .7)
    for i in range(6):
        x = -1.35 + i * .54
        for k, y in enumerate((.19, .52)):
            z = .87 + k * .10; box(x, y, z, .49, .31, .02, mat(WHITE, .2)); t = (i * 2 + k) % 5
            if t in (0, 3): [(ball(x - .15 + a * .15, y - .06 + b * .14, z + .035, .075, fat, 1, .72, .28, 12, .4), ball(x - .147 + a * .15, y - .066 + b * .14, z + .040, .066, mat(R.choice(red), .3), 1, .72, .30, 12, .4)) for a in range(3) for b in range(2)]
            elif t == 1: [lathe(x - .19 + a * .055, y - .13, z + .045, [(.008, 0), (.021, .015), (.023, .12), (.021, .235), (.008, .25)], mat((.62, .27, .19), .3), 10, -math.pi / 2) for a in range(8)]
            elif t == 2: ball(x, y, z + .09, .13, mat(red[2], .45), 1.35, .85, .75); [ring(x - .1 + a * .07, y, z + .09, .095, .004, mat(WHITE), 0 if 0 else math.pi / 2) for a in range(0)]
            else: [ball(x + R.uniform(-.17, .17), y + R.uniform(-.09, .09), z + .03 + R.uniform(0, .05), .035, mat((.45, .10, .07), .5)) for a in range(50)]
            box(x + .265, y, z, .02, .3, .07, mat((.03, .20, .05), .7)); sign(R.choice(['£4.50', '£7.99', '£3.20', '£5.75']), x, y - .17, z + .05, .15, .075, (.8, .78, .7), (.5, .02, .02))
    sign('SAVELOYS & PEASE PUDDING', 0, 4.4, 2.95, 2.6, .28, (.38, .03, .03), (.86, .82, .70))
def news():
    room((.55, .57, .58), GREY); shelves(4.2, (.5, .9, 1.3, 1.7, 2.1, 2.5)); shelves(2.6, (.3, .7, 1.1, 1.5), -2.9, -.8); shelves(2.6, (.3, .7, 1.1, 1.5), .8, 2.9); bench(.80, .4, mat((.10, .16, .26), .4)); cov = PACK + [(.80, .10, .30), (.10, .60, .65), (.85, .75, .15)]
    for r in range(3):
        for i in range(15):
            x, y, z = -1.5 + i * .215, .22 + r * .10, .83 + r * .22; c = R.choice(cov); box(x, y, z, .20, .012, .27, mat(c, .22), 0, -.22); box(x, y - .008, z + .19, .17, .012, .05, mat(R.choice([WHITE, (.8, .1, .05), (.85, .7, .1)]), .25), 0, -.22); ball(x + R.uniform(-.03, .03), y - .002, z + .10, .05, mat(R.choice(cov), .3), 1, .1, 1.2)
    sign('PAPERS|LOTTERY|PARCELS', 1.05, .12, 2.55, .62, .55, (.03, .22, .12), (.88, .86, .76)); sign('TOP UP HERE', -1.0, .12, 2.75, .75, .20, (.55, .05, .05), (.88, .86, .8))
def laundry():
    room((.60, .68, .70), (.22, .24, .25)); 
    for i in range(7):
        x = -2.55 + i * .85
        for z in (.12, 1.22):
            box(x, 3.6, z, .80, .75, 1.04, mat(STEEL if z < 1 else WHITE, .3, .7 if z < 1 else 0)); ring(x, 3.21, z + .52, .24, .035, steel()); ball(x, 3.23, z + .52, .22, mat((.05, .07, .09), .05), 1, .25, 1); box(x, 3.215, z + .87, .70, .02, .11, mat((.05, .07, .10), .3)); lathe(x + .26, 3.20, z + .925, [(.028, 0), (.028, .03)], steel(), 12, math.pi / 2)
            if R.random() < .6: [ball(x + R.uniform(-.1, .1), 3.24, z + .45 + R.uniform(-.08, .08), .07, mat(R.choice(PACK), .8), 1, .5, .8) for _ in range(5)]
    box(0, 1.9, .42, 3.4, .42, .05, mat(PINE, .5)); [box(s * 1.4, 1.9, 0, .06, .36, .42, mat(DARK)) for s in (-1, 0, 1)]
    for x in (-.9, .2): lathe(x, 1.85, .47, [(.16, 0), (.22, .27), (.225, .27), (.20, .02)], mat(R.choice([(.10, .28, .55), (.75, .75, .72)]), .4)); [ball(x + R.uniform(-.1, .1), 1.85 + R.uniform(-.1, .1), .70, .09, mat(R.choice(PACK + [WHITE] * 4), .9), 1, 1, .6) for _ in range(7)]
    sign('SERVICE WASH £9', 0, 3.2, 2.72, 2.0, .3, (.03, .14, .34), (.86, .88, .88)); sign('LAST WASH 7PM', -.95, .1, 1.45, .62, .22, WHITE, (.45, .03, .03))
PH = [(.80, .80, .78), (.80, .80, .78), (.10, .42, .50), (.05, .25, .50), (.70, .35, .45), (.12, .48, .28), (.85, .60, .20)]
def pharmacy():
    room((.72, .76, .75), (.45, .46, .45)); shelves(4.2, (.6, .95, 1.3, 1.65, 2.0, 2.35), pal=PH, hi=.24); shelves(2.3, (.3, .65, 1.0), -2.9, -.9, pal=PH, hi=.22); shelves(2.3, (.3, .65, 1.0), .9, 2.9, pal=PH, hi=.22); box(0, 3.1, 0, 1.6, .5, 1.05, mat((.10, .36, .25), .4)); bench(.86, .5)
    g = mat((.02, .55, .20), .4, 0, 5); box(0, 3.9, 2.70, .54, .06, .18, g); box(0, 3.9, 2.52, .18, .06, .54, g)
    for i in range(9): x = -1.3 + i * .325; c = R.choice(PH[2:]); [box(x + R.uniform(-.03, .03), .30 + k * .1, .865, .10, .06, R.uniform(.12, .26), mat(c if k else WHITE, .4), R.uniform(-.3, .3)) for k in range(2)]
    sign('PRESCRIPTIONS|READY IN 20 MINUTES', -.85, .1, 2.5, .95, .36, (.03, .32, .20), (.88, .9, .88)); sign('FLU JABS|ASK INSIDE', .95, .1, 2.45, .7, .36, WHITE, (.03, .22, .42))
def cafe():
    room((.36, .20, .12), OAK, warm=1, power=.7); tiles(4.5, -3, 3, .9, 2.0, (.70, .68, .60), .12); box(0, 3.5, 0, 4.6, .6, 1.05, mat((.10, .16, .15), .5)); box(0, 3.5, 1.05, 4.7, .68, .04, mat(OAK, .3)); sign('ALL DAY BREAKFAST 5.95|BACON STOTTIE 3.50|PIE & PEAS 5.50|TEA 1.50   COFFEE 2.20', 0, 4.4, 2.65, 2.7, .85, (.025, .03, .028), (.84, .82, .74)); shelves(4.3, (1.35,), -2.4, -1.5, 'bottle')
    lathe(-1.4, 3.45, 1.09, [(.22, 0), (.22, .02)], steel()); ball(-1.4, 3.45, 1.14, .14, mat((.30, .13, .06), .7), 1, 1, .5); box(1.3, 3.5, 1.09, .62, .42, .44, steel()); [lathe(1.1 + i * .13, 3.32, 1.53, [(.04, 0), (.045, .09), (.04, .09), (.03, .01)], mat(WHITE, .2)) for i in range(4)]
    for x in (-1.0, 1.0):
        lathe(x, .95, .74, [(.40, 0), (.40, .035)], mat(PINE, .35), 30); lathe(x, .95, 0, [(.22, 0), (.04, .04), (.035, .74)], mat(DARK, .4)); chair(x - .62, .95, mat(WALNUT, .4), math.pi / 2); chair(x + .62, 1.0, mat(WALNUT, .4), -math.pi / 2)
        lathe(x - .06, 1.12, .775, [(.026, 0), (.03, .10), (.012, .15), (.008, .18)], mat((.55, .02, .02), .3)); lathe(x + .03, 1.14, .775, [(.026, 0), (.03, .10), (.012, .15), (.008, .18)], mat((.22, .08, .03), .3)); lathe(x + .12, .85, .775, [(.035, 0), (.043, .09), (.038, .09), (.03, .01)], mat(WHITE, .2)); lathe(x - .12, .80, .775, [(.05, 0), (.12, .014), (.115, .016)], mat(WHITE, .2))
        rod((x, .95, 3.3), (x, .95, 2.45), .006, mat(DARK)); lathe(x, .95, 2.30, [(.16, 0), (.10, .10), (.03, .16)], mat((.10, .16, .15), .4)); ball(x, .95, 2.32, .05, mat((1, .75, .42), .5, 0, 30))
    x = -1.8
    while x < 1.8: box(x, .10, .9, .045, .006, .52, mat((.72, .68, .58), .9), R.uniform(-.7, .7)); x += .042
    rod((-1.8, .1, 1.43), (1.8, .1, 1.43), .008, mat((.5, .33, .1), .3, 1))
def hardware():
    room((.50, .46, .40), (.24, .20, .16), warm=.3); shelves(4.2, (.5, .95, 1.4, 1.85), kind='box'); bench(.84, .7, mat(PINE, .6))
    for i in range(16): x = -2.3 + i * .31; rod((x, 3.9, 2.15), (x, 3.9, 3.1), .013, mat(PINE)); box(x, 3.9, 2.0, .24, .05, .16, mat(R.choice([DARK, GREY, (.4, .05, .04), (.05, .18, .10)]), .5))
    for lv in range(3):
        for i in range(6 - lv): x = -1.38 + lv * .10 + i * .205; c = R.choice(PACK); lathe(x, .40, .85 + lv * .205, [(.095, 0), (.095, .20)], mat(WHITE, .35)); lathe(x, .40, .85 + lv * .205, [(.0965, .05), (.0965, .15)], mat(c, .4)); lathe(x, .40, .85 + lv * .205, [(.099, .19), (.099, .20), (.08, .202)], steel())
    for i in range(3): x = .25 + i * .36; lathe(x, .42, .85, [(.11, 0), (.155, .27), (.16, .27), (.14, .02)], mat([(.45, .04, .03), (.03, .14, .35), (.10, .10, .10)][i], .4)); ring(x, .42, 1.13, .15, .005, steel(), math.pi / 2)
    for i in range(6): box(-.05 + i * .28, .16, .85, .20, .07, .05, mat(R.choice([(.6, .05, .03), (.7, .5, .04), DARK]), .4), .3); rod((-.05 + i * .28, .16, .90), (.12 + i * .28, .20, .905), .012, steel())
    sign('KEYS CUT|WHILE YOU WAIT', 1.0, .1, 2.5, .8, .42, (.62, .42, .03), DARK); [lathe(-1.2 + i * .19, .5, 1.95, [(.055, 0), (.055, .02)], mat((.7, .45, .1), .3, 1), 20, math.pi / 2) for i in range(4)]
def drycleaner():
    room((.66, .68, .68), GREY); rod((-3, 3.0, 2.35), (3, 3.0, 2.35), .02, steel()); cl = PACK + [DARK, (.05, .06, .12), (.35, .33, .30), (.75, .73, .68)]
    for i in range(52): x = -2.8 + i * .108; c = R.choice(cl); l = R.uniform(.85, 1.25); lathe(x, 3.0, 2.24 - l, [(.20, 0), (.215, l * .5), (.24, l * .82), (.05, l)], mat(c, .85), 12, 0, 0, 0, .19, 1); lathe(x, 3.0, 2.23 - l, [(.21, 0), (.225, l * .5), (.25, l * .82), (.055, l * 1.01)], mat((.9, .92, .95), .08, 0, 0, .96), 12, 0, 0, 0, .24, 1) if i % 3 == 0 else 0
    box(0, 1.9, 0, 4.2, .6, 1.02, mat((.03, .12, .30), .4)); box(0, 1.9, 1.02, 4.3, .7, .04, mat(WHITE, .3)); box(1.0, 1.85, 1.06, .38, .36, .30, mat(DARK, .4)); [box(-.9 + R.uniform(-.02, .02), 1.85, 1.06 + i * .035, .34, .28, .03, mat(R.choice([WHITE, (.55, .65, .75), (.75, .60, .60)]), .8)) for i in range(7)]
    sign('2 SUITS £18', 0, 1.58, .62, 1.6, .30, (.03, .12, .30), (.88, .86, .5)); bench(.80, .4); [potplant(x, .35, .80, .55) for x in (-1.2, 1.25)]; sign('SAME DAY SERVICE|IN BY 10', -.2, .1, 2.6, 1.1, .36, WHITE, (.03, .12, .34))
def flowers():
    room((.42, .48, .42), (.20, .20, .19), power=.9); cols = [(.75, .04, .10), (.85, .35, .45), (.85, .60, .05), (.80, .80, .76), (.45, .12, .55), (.85, .28, .03), (.70, .10, .35), (.35, .25, .70)]
    for row, (y, z) in enumerate(((3.6, 1.45), (2.7, 1.05), (1.7, .72), (.85, .80), (.34, .86))):
        box(0, y, 0, 6, .5, z, mat((.06, .10, .07), .7)); n = 15 if row < 3 else 11
        for i in range(n):
            x = -2.4 + i * 4.8 / (n - 1) if row < 3 else -1.55 + i * 3.1 / (n - 1); x += R.uniform(-.03, .03); lathe(x, y, z, [(.075, 0), (.105, .24), (.11, .24), (.09, .02)], mat(R.choice([DARK, (.45, .46, .46), (.08, .12, .10)]), .35)); c = R.choice(cols); c2 = R.choice(cols)
            for k in range(26):
                a, t = R.uniform(0, 6.28), math.sqrt(R.random()) * .16; px, py, pz = x + math.cos(a) * t, y + math.sin(a) * t, z + .40 + R.uniform(-.06, .10) - t * .4; q = mat(c if R.random() < .75 else c2, .7)
                if k % 2: ball(px, py, pz, R.uniform(.022, .038), q, 1, 1, .75, 9)
                else:
                    for w in range(6): b = w * 1.047 + a; add([Vector((px, py, pz)), Vector((px + math.cos(b - .4) * .035, py + math.sin(b - .4) * .035, pz + .015)), Vector((px + math.cos(b) * .055, py + math.sin(b) * .055, pz + .012)), Vector((px + math.cos(b + .4) * .035, py + math.sin(b + .4) * .035, pz + .015))], [(0, 1, 2, 3)], q)
                    ball(px, py, pz + .01, .011, mat((.6, .40, .05), .8), 1, 1, 1, 8)
            for k in range(24): a, t = R.uniform(0, 6.28), R.uniform(.05, .2); s = Vector((x, y, z + .2)); e = s + Vector((math.cos(a) * t, math.sin(a) * t, R.uniform(.10, .26))); w = Vector((-math.sin(a), math.cos(a), 0)) * .016; md = s.lerp(e, .6); add([s, md - w, md + w, e], [(0, 1, 2), (1, 3, 2)], mat(R.choice([(.04, .17, .04), (.09, .24, .06), (.03, .10, .03)]), .5))
    sign('BUNCHES FROM £4', -.8, 4.4, 2.75, 1.8, .3, (.03, .035, .03), (.86, .84, .72))
def barber():
    room((.24, .28, .30), (.10, .09, .08), warm=.4)
    for i in range(4):
        x = -2.1 + i * 1.4; box(x, 4.46, 1.05, .98, .03, 1.35, mat(DARK, .4)); box(x, 4.44, 1.09, .90, .02, 1.27, mat((.9, .9, .9), .02, 1)); [ball(x + s * .53, 4.40, 1.25 + k * .28, .04, mat((1, .82, .58), .5, 0, 14)) for s in (-1, 1) for k in range(5)]; box(x, 4.28, .82, 1.2, .38, .04, mat(OAK, .4)); goods(4.32, .86, x - .5, x + .5, 'bottle', [(.06, .25, .30), (.7, .68, .6), DARK, (.45, .10, .05), (.55, .35, .08)], .2)
        y = 2.7; r = mat((.28, .02, .025), .35); box(x, y, .52, .56, .54, .12, r); box(x, y - .24 + .02, .64, .54, .11, .60, r, 0, -.12); box(x, y - .30, 1.27, .26, .08, .16, r); [box(x + s * .31, y, .60, .07, .46, .20, r) for s in (-1, 1)]; [box(x + s * .31, y, .56, .05, .48, .04, steel()) for s in (-1, 1)]; lathe(x, y, 0, [(.30, 0), (.29, .04), (.07, .07), (.06, .52)], steel()); box(x, y + .5, .24, .40, .22, .03, steel())
    lathe(-1.25, .30, 1.7, [(.075, 0), (.075, .75)], mat(WHITE, .15)); 
    for k in range(5):
        for s, c in ((0, (.55, .02, .03)), (math.pi, (.03, .08, .38))):
            p = []; f = []
            for i in range(13): a = s + i * math.pi / 6; z = 1.66 + k * .15 + i * .02; p += [Vector((-1.25 + .077 * math.cos(a), .30 + .077 * math.sin(a), max(1.7, min(2.45, z + h)))) for h in (0, .045)]
            f = [(i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1) for i in range(12)]; add(p, f, mat(c, .2), True)
    [lathe(-1.25, .30, z, [(.09, 0), (.09, .05), (.05, .09)], steel()) for z in (1.62, 2.44)]; sign('WALK INS WELCOME|OAPs £7 TUESDAYS', .75, .1, 2.55, 1.15, .42, (.02, .02, .022), (.75, .55, .25)); bench(.55, .35, mat(DARK)); 
def optician():
    room((.74, .75, .76), (.50, .48, .45), power=1.1); fr = [DARK, (.15, .06, .03), (.45, .04, .05), (.05, .10, .30), (.55, .40, .15), (.35, .36, .38)]
    def specs(x, y, z, s=1): c = mat(R.choice(fr), .25); [ring(x + q * .034 * s, y, z, .025 * s, .0035 * s, c, math.pi / 2, 18, 6, 1.1, .85) for q in (-1, 1)]; rod((x - .009 * s, y, z + .006), (x + .009 * s, y, z + .006), .003 * s, c, 6); [rod((x + q * .062 * s, y, z + .008), (x + q * .058 * s, y + .11 * s, z + .004), .0028 * s, c, 6) for q in (-1, 1)]
    for y, x0, x1 in ((4.35, -2.6, 2.6), (.45, -1.5, 1.5)):
        for z in ((1.0, 1.28, 1.56, 1.84, 2.12, 2.4) if y > 1 else (.90,)):
            box((x0 + x1) / 2, y, z - .012, x1 - x0, .24, .012, mat((.85, .87, .88), .1)); n = int((x1 - x0) / (.24 if y > 1 else .25)); [specs(x0 + (i + .5) * (x1 - x0) / n, y - .05, z + .045, 1.35 if y > 1 else 1.5) for i in range(n)]
            if y > 1: box(0, y + .10, z - .03, x1 - x0, .02, .012, mat((1, .97, .9), .5, 0, 5))
    bench(.80, .5); box(0, 2.6, .72, 1.5, .7, .04, mat(WHITE, .25)); [box(s * .7, 2.6, 0, .04, .6, .72, steel()) for s in (-1, 1)]; [chair(x, 2.0, mat((.05, .25, .28), .5), math.pi) for x in (-.4, .4)]; lathe(0, 2.6, .76, [(.09, 0), (.015, .02), (.012, .16)], steel()); lathe(0, 2.6, 1.05, [(.13, -.008), (.13, .008)], mat((.9, .9, .9), .02, 1), 24, math.pi / 2)
    sign('E|H N|T U X|P E T|EYE TESTS £20', 1.05, .1, 2.35, .66, .95, WHITE, DARK, .105)
def pets():
    room((.44, .52, .46), (.28, .25, .20)); shelves(4.2, (.5, .95, 1.4), -2.6, .4, 'bag', hi=.36); shelves(4.2, (1.85, 2.3), -2.6, .4, 'box', hi=.26); f = mat(DARK, .5)
    for i in range(2):
        for z in (.75, 1.45, 2.15):
            x = 1.05 + i * .95; box(x, 4.3, z - .06, .92, .48, .05, f); box(x, 4.44, z, .86, .02, .50, mat((.03, .22, .38), .4, 0, 1.5)); box(x, 4.3, z, .86, .40, .05, mat((.35, .28, .18), .9)); box(x, 4.3, z + .50, .90, .44, .07, f); [box(x + s * .43, 4.1, z, .02, .02, .52, f) for s in (-1, 1)]
            for k in range(9): px, pz = x + R.uniform(-.34, .34), z + R.uniform(.12, .42); c = mat(R.choice([(.9, .25, .02), (.85, .55, .05), (.8, .8, .8), (.1, .3, .7)]), .3, 0, .4); ball(px, 4.18, pz, .028, c, 1.5, .5, .8, 10); add([Vector((px + .035, 4.18, pz)), Vector((px + .07, 4.18, pz + .025)), Vector((px + .07, 4.18, pz - .025))], [(0, 1, 2)], c)
            for k in range(14): px = x + R.uniform(-.4, .4); h = R.uniform(.1, .34); w = Vector((.012, 0, 0)); b = Vector((px, 4.32, z + .05)); add([b - w, b + w, b + Vector((R.uniform(-.05, .05), 0, h))], [(0, 1, 2)], mat((.05, .30, .06), .5))
    bench(.84, .6, mat(PINE, .5))
    for i in range(5): x = -1.3 + i * .36; c = R.choice(PACK); bag(x, .42, .84, .32, .17, .50, mat(c, .45), mat(WHITE, .5)); ball(x, .311, 1.07, .045, mat(R.choice(PACK), .5), 1, .1, 1)
    x = .95; w = steel(); box(x, .42, .84, .72, .42, .07, mat((.05, .25, .45), .4)); [rod((x - .35 + i * .035, .22, .91), (x - .35 + i * .035, .22, 1.32), .0028, w, 5) for i in range(21)]; [rod((x - .35 + i * .035, .62, .91), (x - .35 + i * .035, .62, 1.32), .0028, w, 5) for i in range(21)]; [box(x, y, z, .72, .008, .008, w) for y in (.22, .62) for z in (.92, 1.12, 1.32)]; box(x, .42, .90, .66, .36, .02, mat((.62, .45, .22), 1)); ring(x + .18, .45, 1.06, .10, .008, mat((.7, .5, .05), .4)); box(x - .18, .45, .92, .16, .16, .12, mat((.55, .08, .06), .5))
    sign('HAMSTER BEDDING|2 FOR £5', -.75, .1, 2.45, .95, .36, (.60, .40, .03), DARK)
def gifts():
    room((.62, .52, .56), (.36, .30, .26), warm=.3); cov = PACK + [(.85, .45, .55), (.45, .70, .72), (.85, .78, .55), (.60, .52, .75)]
    for r in range(6):
        z = .72 + r * .31; shelf(4.3, z, 5.2, .10)
        for i in range(29): x = -2.5 + i * .18; c = R.choice(cov); box(x, 4.27, z, .15, .006, .21, mat(c, .4), 0, .12); ball(x, 4.262, z + .12, .038, mat(R.choice(cov), .4), 1, .1, 1); box(x, 4.258, z + .03, .09, .006, .014, mat(WHITE, .5), 0, .12)
    for x in (-1.9, 1.9): shelves(2.4, (.4, .8, 1.2), x - .8, x + .8, 'box', cov, .2)
    bench(.86, .7, mat(WHITE, .3))
    for i in range(5):
        x = -1.35 + i * .33; b = mat(R.choice([(.32, .17, .08), (.55, .38, .20), (.60, .55, .48)]), 1); ball(x, .5, .97, .10, b, 1, .85, 1.1); ball(x, .47, 1.13, .075, b); [ball(x + s * .055, .48, 1.195, .027, b) for s in (-1, 1)]; ball(x, .40, 1.115, .032, mat((.70, .55, .38), 1)); [ball(x + s * .028, .402, 1.145, .008, mat(DARK, .1)) for s in (-1, 1)]; [ball(x + s * .07, .40, .90, .04, b, 1, 1.4, 1) for s in (-1, 1)]; [ball(x + s * .10, .46, 1.00, .035, b, 1, 1, 1.6) for s in (-1, 1)]
    for i in range(7): x = .45 + (i % 4) * .28 + (i // 4) * .14; z = .87 + (i // 4) * .10; lathe(x, .40, z, [(.036, 0), (.042, .095), (.037, .095), (.03, .01)], mat(R.choice(cov), .25)); ring(x + .05, .40, z + .05, .025, .006, mat(WHITE, .3))
    for i in range(6): x = R.uniform(-1.2, 1.2); y = R.uniform(1, 1.8); z = R.uniform(2.1, 2.7); ball(x, y, z, .15, mat(R.choice([(.75, .05, .12), (.80, .55, .08), (.10, .35, .60), (.70, .30, .50)]), .12, .5), 1, 1, 1.15); rod((x, y, z - .16), (x * .9, y, .9), .002, mat(WHITE), 5)
    sign('SALE NOW ON', .9, .1, 2.65, .8, .22, (.60, .04, .05), (.9, .88, .8))
def clothes():
    room((.58, .57, .55), OAK, warm=.35); cl = [(.05, .07, .14), (.45, .06, .07), (.08, .20, .16), (.60, .52, .40), (.30, .31, .33), (.70, .68, .64), (.35, .15, .30), (.55, .32, .06), DARK]
    for z in (1.25, 2.35):
        rod((-2.6, 4.1, z), (2.6, 4.1, z), .015, steel()); [lathe(-2.5 + i * .075, 4.1, z - .05 - (l := R.uniform(.62, .85)), [(.18, 0), (.19, l * .5), (.21, l * .85), (.04, l)], mat(R.choice(cl), .9), 10, 0, 0, 0, .16, 1) for i in range(68)]
    box(0, 2.6, 0, 1.7, .8, .75, mat(PINE, .5)); [box(-.6 + (i % 4) * .4, 2.6, .75 + (i // 4) * .055, .32, .36, .05, mat(R.choice(cl), .9)) for i in range(16)]; bench(.42, .9, mat(WHITE, .4))
    for i, x in enumerate((-1.0, 0, 1.0)):
        c = mat(cl[(i * 2 + 1) % 9], .9); c2 = mat(cl[(i * 3 + 5) % 9], .9); y = .55; lathe(x, y, .42, [(.17, 0), (.16, .02), (.018, .03), (.018, .75)], steel()); 
        if i == 1: lathe(x, y, .82, [(.30, 0), (.27, .25), (.19, .55), (.135, .72), (.165, .90), (.19, 1.05), (.175, 1.17), (.07, 1.25)], c, 26, 0, 0, 0, 1, .72); ring(x, y, 1.55, .14, .012, mat(DARK, .4), 0, 24, 6, 1, .75)
        else:
            lathe(x, y, 1.32, [(.19, 0), (.175, .15), (.175, .3), (.21, .50), (.20, .62), (.08, .70)], c, 26, 0, 0, 0, 1, .66); lathe(x, y, .75, [(.17, 0), (.18, .3), (.185, .62)], c2, 24, 0, 0, 0, 1, .62); add([Vector((x - .06, y - .137, 2.0)), Vector((x + .06, y - .137, 2.0)), Vector((x, y - .145, 1.66))], [(0, 2, 1)], mat(WHITE, .7)); [ball(x, y - .142, 1.40 + k * .08, .009, mat(DARK, .3)) for k in range(3)]
            for s in (-1, 1): lathe(x + s * .235, y, 1.33, [(.035, 0), (.05, .30), (.065, .62), (.02, .68)], c, 12, 0, s * -.05)
        lathe(x, y, 2.05, [(.055, 0), (.05, .06), (.03, .07)], mat(OAK, .3))
    sign('ALTERATIONS|TROUSERS UP £8', 1.0, .1, 2.68, .85, .36, WHITE, (.05, .07, .14))
def takeaway():
    room((.55, .53, .50), (.32, .10, .07), warm=.2); tiles(4.5, -3, 3, 0, 2.1, (.62, .60, .56)); tiles(4.48, -3, 3, 1.35, 1.65, (.55, .05, .04)); 
    for i, (t, c) in enumerate((('KEBABS|DONER 6.50|SHISH 7.50|MIXED 9.00', (.50, .04, .03)), ('PIZZA|MARGHERITA 7|PEPPERONI 8|THE LOT 10', (.03, .18, .10)), ('PARMO|CHICKEN 8.00|HOT SHOT 9.00|HALF 5.50', (.50, .04, .03)), ('CHIPS 2.50|CHEESY 3.80|GARLIC 4.00|CURRY 3.50', (.03, .10, .26)))): sign(t, -1.95 + i * 1.3, 4.35, 2.6, 1.22, .72, c, (1, .90, .62), None, .9)
    box(0, 2.7, 0, 5.6, .75, .98, steel()); box(0, 2.62, .98, 3.6, .55, .05, steel()); box(0, 2.82, 1.40, 3.6, .16, .02, steel()); box(0, 2.80, 1.375, 3.4, .05, .02, mat((1, .86, .62), .5, 0, 12)); [box(s * 1.8, 2.8, 1.0, .03, .16, .42, steel()) for s in (-1, 1)]
    fill = [(.16, .38, .06), (.55, .05, .03), (.70, .62, .42), (.45, .25, .45), (.62, .42, .12), (.35, .15, .06)]
    for i in range(9): x = -1.6 + i * .4; box(x, 2.6, 1.03, .36, .42, .02, mat(DARK, .3)); [ball(x + R.uniform(-.14, .14), 2.6 + R.uniform(-.17, .17), 1.07 + R.uniform(0, .05), R.uniform(.02, .035), mat([min(1, v * R.uniform(.7, 1.2)) for v in fill[i % 6]], .5), 1, 1, .7, 8) for _ in range(60)]
    x = 2.2; box(x, 3.9, .9, .7, .5, .06, steel()); box(x, 4.15, .9, .6, .05, 1.0, steel()); [box(x - .2 + k * .13, 4.10, 1.05, .05, .03, .75, mat((1, .28, .04), .5, 0, 7)) for k in range(4)]; lathe(x, 3.85, .97, [(.09, 0)] + [(.10 + .012 * k + (.01 if k % 2 else 0), .05 + k * .075) for k in range(10)] + [(.05, .80)], mat((.33, .14, .05), .55), 20); rod((x, 3.85, .95), (x, 3.85, 1.95), .012, steel())
    bench(.50, .3, steel()); [lathe(-1.0 + k * .11, 2.80, 1.42, [(.025, 0), (.03, .13), (.01, .17)], mat(R.choice([(.6, .03, .02), (.75, .5, .03), (.8, .78, .7)]), .3)) for k in range(5)]; [box(1.2, 2.80, 1.42 + k * .045, .32, .32, .04, mat(WHITE, .8), R.uniform(-.05, .05)) for k in range(9)]; sign('OPEN', -.95, .1, 2.6, .55, .22, (.02, .02, .02), (1, .10, .05), None, 3)
def phones():
    room((.30, .30, .34), GREY, power=1.1); 
    for z in (1.0, 1.4, 1.8, 2.2, 2.6): box(0, 4.35, z - .02, 5.2, .26, .02, mat((.85, .87, .88), .15)); box(0, 4.46, z - .04, 5.2, .015, .015, mat((1, .98, .95), .5, 0, 9)); [(box(-2.45 + i * .21, 4.30, z, .078, .010, .16, mat(DARK, .15), 0, .16), box(-2.45 + i * .21, 4.293, z + .012, .068, .008, .135, mat(R.choice([(.10, .35, .75), (.75, .25, .45), (.15, .55, .45), (.80, .55, .15), (.45, .30, .75)]), .2, 0, .9), 0, .16)) for i in range(24)]
    bench(.84, .7, mat((.08, .08, .10), .3)); box(0, 2.7, 0, 3.6, .5, 1.0, mat((.35, .04, .30), .4))
    for i in range(4): x = -1.25 + i * .5; box(x, .50, .85, .34, .24, .015, mat(R.choice([STEEL, DARK]), .3, .5)); box(x, .62, .86, .34, .012, .22, mat(DARK, .2), 0, -.25); box(x, .612, .872, .31, .010, .19, mat((.08, .25, .50), .2, 0, .8), 0, -.25)
    c = mat((.50, .16, .04), .2); x = 1.05; ball(x, .5, 1.02, .17, c, 1, .28, 1.0); ball(x, .5, 1.24, .125, c, 1, .32, 1); lathe(x, .452, 1.11, [(.042, 0), (.042, .004)], mat(DARK), 18, math.pi / 2); box(x, .455, 1.25, .05, .02, .62, mat(WALNUT, .4)); box(x, .46, 1.86, .075, .02, .15, mat(WALNUT, .4))
    [ring(-1.35 + k * .1, .22, .857, .018, .003, mat((.8, .55, .12), .15, 1), 0, 16, 6) for k in range(26)]; sign('WE BUY GOLD', -.75, .1, 2.6, 1.05, .26, (.28, .04, .34), (.88, .72, .20)); sign('PHONES UNLOCKED', .75, .1, 2.6, 1.05, .26, (.66, .48, .03), DARK)

CARPET = (.10, .12, .15)
def office_base(warm=.1, wall=(.58, .56, .50), power=.75): room(wall, CARPET, 4.2, 2, warm, power)
def off_solicitor(): office_base(); vblinds(1.15); desk(-.7, 1.8, mat(WALNUT, .4)); desk(1.1, 2.6, mat(WALNUT, .4), 1.4, 1); [box(-2.4 + i * .5, 4.0, 0, .46, .5, 1.3, mat(GREY, .4)) for i in range(4)]; [(box(.4 + i * .06, 4.1, 1.2 + k * .38, .05, .22, R.uniform(.22, .30), mat(R.choice([(.25, .03, .03), (.04, .10, .06), (.20, .10, .04), (.04, .05, .12)]), .5))) for i in range(30) for k in range(3)]; [shelf(4.1, 1.2 + k * .38, 1.9, .28, mat(WALNUT, .5), 1.3) for k in range(3)]; potplant(-1.35, .45, .80, .8); bench(.80, .3)
def off_accounts():
    office_base(0, (.62, .64, .64)); [desk(x, y, mat((.62, .60, .55), .4)) for x in (-1.6, .3, 2.1) for y in (1.7, 3.1)]
    z = 3.25
    while z > 2.15: box(0, .10, z, 3.4, .024, .0015, mat((.72, .72, .70), .4), 0, .55); z -= .021
    [box(-2.6 + i * .5, 4.0, 0, .46, .5, 1.3, mat((.40, .42, .40), .4)) for i in range(10)]; bench(.80, .3); [box(-1.2 + i * .09, .34, .80, .07, .24, .31, mat(R.choice([DARK, (.05, .12, .35), (.40, .04, .04)]), .5)) for i in range(9)]; potplant(1.2, .36, .80, .6)
def off_reception(): office_base(.3, (.45, .52, .54)); box(.6, 2.9, 0, 2.4, .6, 1.1, mat(OAK, .4)); box(.6, 2.85, 1.1, 2.6, .75, .05, mat(WHITE, .3)); box(.9, 3.0, 1.15, .5, .04, .34, mat(DARK, .3)); s = mat((.06, .20, .26), .8); [(box(-1.6, y, .18, .8, .75, .26, s), box(-1.96, y, .2, .16, .75, .62, s)) for y in (1.2, 1.98)]; box(-.6, 1.5, .38, .55, .9, .04, mat(PINE, .4)); [box(-.6 + R.uniform(-.1, .1), 1.3 + i * .15, .42 + i * .009, .21, .29, .008, mat(R.choice(PACK), .3), R.uniform(-.5, .5)) for i in range(4)]; potplant(1.7, 1.0, 0, 1.6); potplant(-1.35, .4, .5, .7); bench(.5, .3); lathe(.6, 4.1, 2.1, [(.22, 0), (.22, .03)], mat(WHITE, .4), 30, math.pi / 2); box(.6, 4.05, 2.1, .012, .01, .16, mat(DARK)); box(.65, 4.05, 2.1, .11, .01, .012, mat(DARK)); sign('PLEASE RING FOR ATTENTION', .6, 2.58, .62, 1.3, .12, OAK, (.75, .65, .45))
def off_filing(): office_base(.1, (.55, .55, .50), .65); [desk(x, 2.0, mat(PINE, .5), 1.4, 1) for x in (-1.0, 1.0)]; [(box(-2.6 + i * .52, 3.95, 0, .48, .55, 1.32, mat((.22, .27, .22), .4)), [box(-2.6 + i * .52, 3.67, .08 + k * .32, .42, .01, .28, mat((.26, .31, .26), .4)) for k in range(4)], [box(-2.6 + i * .52 + R.uniform(-.1, .1), 3.95, 1.32, .33, .40, R.uniform(.12, .3), mat((.50, .36, .20), .8)) for _ in range(1)]) for i in range(11)]; box(0, .1, 2.35, 3.4, .01, .9, mat((.60, .55, .42), .9)); rod((-1.7, .1, 2.35), (1.7, .1, 2.35), .012, mat(WHITE)); bench(.80, .35); [box(-1.1 + i * .5 + R.uniform(-.1, .1), .38, .80, .34, .26, R.uniform(.05, .28), mat(R.choice([(.50, .36, .20), WHITE, (.45, .10, .08)]), .8), R.uniform(-.2, .2)) for i in range(5)]
def off_estate():
    office_base(.2, (.62, .60, .55), 1); [desk(x, 2.9, mat(WHITE, .3), 1.5, 1) for x in (-1.3, 1.3)]; hc = [(.42, .16, .09), (.55, .42, .28), (.62, .60, .55), (.30, .12, .08)]
    for c in range(6):
        x = -1.35 + c * .54; [rod((x + s * .2, .12, 3.3), (x + s * .2, .12, .9), .0025, steel(), 5) for s in (-1, 1)]
        for r in range(6): z = 2.66 - r * .34; box(x, .11, z, .46, .006, .30, mat(WHITE, .3, 0, .25)); box(x, .104, z + .10, .43, .006, .18, mat((.32, .48, .66), .5, 0, .25)); box(x, .101, z + .10, .43, .006, .05, mat((.12, .22, .07), .7)); w = R.uniform(.15, .30); box(x + R.uniform(-.05, .05), .098, z + .12, w, .006, .085, mat(R.choice(hc), .7)); box(x, .096, z + .205, w * 1.05, .006, .03, mat((.10, .10, .12), .7)); [box(x - w * .3 + k * w * .3, .094, z + .15, .022, .006, .028, mat(DARK, .2)) for k in range(3)]; box(x - .06, .104, z + .055, .28, .006, .022, mat((.45, .04, .10), .5)); [box(x - .05, .104, z + .015 + k * .016, .30, .006, .006, mat(GREY, .5)) for k in range(2)]
def off_empty(): room((.50, .48, .43), (.28, .22, .15), 4.2, 1, 0, .22); [box(R.uniform(-2, 2), R.uniform(1, 3.5), 0, .5, .4, .35, mat((.45, .32, .18), .9), R.uniform(0, 3)) for _ in range(5)]; rod((1.6, 3.9, 0), (1.3, 4.1, 2.4), .02, mat(PINE)); sign('TO LET|OFFICES 1,850 SQ FT|KIELDER COMMERCIAL', 0, .1, 2.2, 1.7, .80, (.62, .06, .05), (.88, .86, .80)); [box(-.6 + R.uniform(-.4, 1.6), R.uniform(.3, .9), 0, .22, .3, .003, mat(WHITE, .8), R.uniform(0, 3)) for _ in range(20)]; bench(.80, .25)
def off_clinic(): office_base(0, (.70, .75, .76), 1); [chair(-2 + i * .55, 3.6, mat((.05, .28, .32), .5)) for i in range(8)]; box(0, .10, .9, 3.4, .006, 1.05, mat((.86, .90, .90), .7, 0, .35)); g = mat((.05, .30, .36), .5); box(0, .092, 1.90, 3.4, .006, .03, g); box(0, .092, .94, 3.4, .006, .03, g); text('DENTAL PRACTICE', 0, .088, 1.52, .20, g); text('NEW PATIENTS WELCOME', 0, .088, 1.24, .10, g); potplant(1.6, 1.2, 0, 2.2); [box(-1.2 + i * 1.2, 4.15, 1.6, .7, .02, .9, mat(R.choice([(.55, .70, .75), (.70, .72, .55), (.75, .55, .50)]), .6)) for i in range(3)]
def off_council(): office_base(0, (.60, .62, .58), .85); vblinds(.95, -1.7, -.35, (.45, .52, .56)); desk(.9, 2.2, mat((.62, .60, .55), .4), 1.6, 2); desk(-1.2, 2.8, mat((.62, .60, .55), .4)); box(1.0, 4.14, 1.2, 2.4, .02, 1.2, mat((.20, .28, .42), .95)); [box(1.0 + R.uniform(-1.05, 1.05), 4.12 - k * .004, 1.3 + R.uniform(0, .85), .21, .003, .28, mat(R.choice([WHITE, WHITE, (.80, .72, .25), (.60, .75, .60)]), .8), 0, 0, R.uniform(-.05, .05)) for k in range(22)]; bench(.80, .3); potplant(.2, .38, .80, .5); sign('HOUSING ADVICE|MON TO FRI 9 - 4', .95, .1, 2.6, 1.05, .36, (.05, .12, .24), (.88, .88, .84))

def pub():
    """Public bar: dark wood, hand pumps, bottles behind, and etched glass along the bottom half. Its own picture (Resources/World/PubWindow.png), as the sheet is full."""
    room((.17, .045, .04), WALNUT, 4.4, 2, 1, .16, (.42, .33, .20)); wood = mat(WALNUT, .28); oak = mat(OAK, .3); br = mat((.72, .48, .16), .22, 1); cream = (1, .72, .40)
    # The back of the bar: a mirror between posts, shelves of bottles, a carved top.
    box(0, 4.28, 0, 4.4, .16, 1.0, wood); box(0, 4.33, 1.0, 3.9, .04, 1.55, mat((.42, .36, .28), .06, 1))
    for x in (-2.0, -.68, .68, 2.0): box(x, 4.24, 1.0, .12, .16, 1.62, wood)
    box(0, 4.20, 2.58, 4.5, .28, .12, wood); box(0, 4.23, 2.70, 4.2, .20, .16, oak)
    for z in (1.30, 1.72, 2.12):
        box(0, 4.18, z - .03, 3.9, .22, .03, wood)
        x = -1.88
        while x < 1.9:
            h = R.uniform(.20, .30); r = R.uniform(.030, .042); c = R.choice([(.30, .13, .03), (.05, .20, .06), (.55, .30, .06), (.70, .68, .60), (.12, .05, .02), (.35, .04, .03)])
            lathe(x, 4.16, z, [(r, 0), (r, h * .62), (r * .4, h * .80), (r * .4, h)], mat(c, .12), 10); box(x, 4.16 - r - .002, z + h * .18, r * 1.3, .004, h * .26, mat(R.choice([(.80, .76, .62), (.06, .06, .06), (.60, .10, .06)]), .7)); x += r * 2 + R.uniform(.015, .04)
    # The bar, its rail, pumps and glasses.
    box(0, 3.25, 0, 4.8, .55, 1.06, wood); box(0, 3.20, 1.06, 5.0, .72, .055, oak); rod((-2.5, 2.92, .22), (2.5, 2.92, .22), .022, br)
    for i in range(5): box(-1.9 + i * .95, 2.965, .16, .78, .02, .78, oak)
    for x in (-.75, -.52, -.29, .55, .78):
        box(x, 3.12, 1.115, .075, .09, .16, br); lathe(x, 3.12, 1.27, [(.014, 0), (.024, .10), (.018, .20), (.026, .29), (.010, .34)], mat((.03, .03, .03), .2)); box(x, 3.055, 1.29, .10, .012, .13, mat(R.choice([(.05, .20, .10), (.45, .05, .04), (.07, .12, .32), (.70, .50, .10)]), .4))
    for x, f in ((-1.45, .8), (-1.30, .3), (1.30, .9), (1.62, .6)): lathe(x, 3.0, 1.115, [(.032, 0), (.042, .14 * f)], mat((.42, .20, .04), .1), 14); lathe(x, 3.0, 1.115 + .14 * f, [(.043, 0), (.043, .012)], mat((.90, .85, .72), .7), 14)
    # Lamps low over the bar, wall lights, a round table each side.
    for x in (-1.5, 0, 1.5): rod((x, 3.1, 3.3), (x, 3.1, 2.40), .008, br); lathe(x, 3.1, 2.22, [(.17, 0), (.13, .10), (.04, .18)], mat((.04, .16, .08), .25), 24); ball(x, 3.1, 2.25, .06, mat(cream, .5, 0, 26))
    for x in (-2.75, 2.75): lathe(x, 4.15, 1.95, [(.05, 0), (.10, .16)], mat(cream, .6, 0, 7), 14)
    for x in (-1.15, 1.15):
        lathe(x, 1.35, .74, [(.38, 0), (.38, .04)], oak, 28); lathe(x, 1.35, 0, [(.22, 0), (.05, .06), (.04, .74)], mat(DARK, .4)); ball(x + .02, 1.35, 1.72, .001, br)
        for s in (-1, 1): box(x + s * .62, 1.35, 0, .34, .42, .46, mat((.30, .04, .04), .6)); box(x + s * .80, 1.35, .46, .06, .46, .62, wood)
        lathe(x - .1, 1.25, .78, [(.032, 0), (.042, .13)], mat((.42, .20, .04), .1), 14); lathe(x + .14, 1.42, .78, [(.032, 0), (.040, .06)], mat((.10, .05, .02), .1), 14)
    # Etched glass to above eye level sitting down, with a clear line round it and gold letters.
    frost = mat((.34, .31, .23), .6, 0, .10); clear_ = mat((.20, .16, .11), .3); gold = mat((.62, .40, .10), .35, .4, .05)
    box(0, .10, .55, 3.6, .006, .74, frost); box(0, .092, 1.235, 3.6, .006, .012, clear_); box(0, .092, .74, 3.6, .006, .012, clear_); box(0, .095, 1.29, 3.6, .02, .022, wood)
    text('FINE ALES & SPIRITS', 0, .088, .995, .20, gold)
    for s in (-1, 1): [box(s * (1.52 + i * .06), .088, .995 - .06 + abs(i - 1) * .03, .012, .004, .12 - abs(i - 1) * .06, clear_) for i in range(3)]

# ---- the second sheet (ShopDisplays2.png): python3 windows.py <out> <font> 25 26 ...
def screen(x, y, z, w, h, c, lines=5, tilt=0):
    box(x, y, z, w, .04, h, mat(DARK, .3), 0, tilt); box(x, y - .024, z + .02, w - .04, .006, h - .04, mat(c, .4, 0, 1.6), 0, tilt)
    for i in range(lines): box(x - w * .12 + R.uniform(-.02, .02), y - .030, z + h * .14 + i * (h * .74 / lines), w * R.uniform(.35, .58), .003, h * .055, mat((.9, .9, .85), .5, 0, 2.2), 0, tilt); box(x + w * .34, y - .030, z + h * .14 + i * (h * .74 / lines), w * .12, .003, h * .055, mat((.95, .75, .12), .5, 0, 2.4), 0, tilt)
def bookies():
    room((.10, .13, .18), (.05, .09, .07), depth=4.6, tubes=2, warm=0, power=.8)
    for i in range(4): screen(-1.95 + i * 1.30, 4.45, 1.95, 1.18, .72, [(.03, .16, .08), (.03, .08, .26), (.22, .03, .04), (.03, .16, .08)][i], 6)
    box(0, 4.0, 0, 5.6, .5, 1.05, mat((.35, .04, .05), .4)); box(0, 3.95, 1.05, 5.7, .6, .04, mat(WHITE, .3)); [box(-1.4 + i * 1.4, 4.1, 1.09, .03, .5, .8, mat(STEEL, .3, 1)) for i in range(3)]
    for x in (-1.7, -.75, .75, 1.7):
        box(x, 1.7, 0, .62, .5, 1.0, mat((.05, .05, .06), .35)); box(x, 1.46, 1.0, .60, .05, .75, mat(DARK, .3), 0, -.12); box(x, 1.42, 1.06, .52, .012, .62, mat(R.choice([(.08, .25, .75), (.7, .10, .10), (.10, .55, .25), (.65, .45, .05)]), .4, 0, 1.5), 0, -.12); [ball(x - .18 + k * .12, 1.36, 1.30, .035, mat(R.choice([(1, .85, .2), (1, .3, .2), (.4, 1, .5)]), .4, 0, 3)) for k in range(4)]; lathe(x, 1.05, 0, [(.18, 0), (.04, .03), (.04, .55), (.18, .58), (.18, .64)], mat((.35, .04, .05), .5))
    bench(.80, .2)
def gymfloor():
    room((.16, .17, .18), (.03, .03, .035), depth=4.8, tubes=3, warm=0, power=1); box(0, 4.7, .3, 5.8, .03, 2.0, mat((.55, .58, .60), .04, 1)); blk = mat((.02, .02, .022), .45); red = mat((.55, .05, .05), .4)
    for x in (-1.8, 0, 1.8): box(x, 3.9, 0, .9, .3, .35, blk); [(lathe(x - .32 + i * .21, 3.75, z, [(.075, 0), (.075, .05)], blk, 16, math.pi / 2), lathe(x - .32 + i * .21, 3.95, z, [(.075, 0), (.075, .05)], blk, 16, math.pi / 2), rod((x - .32 + i * .21, 3.7, z), (x - .32 + i * .21, 3.95, z), .016, steel())) for i in range(4) for z in (.45, .75)]
    for x in (-1.5, 1.3):
        box(x, 2.0, .10, .75, 1.6, .14, blk); box(x, 2.0, .24, .55, 1.5, .012, mat((.10, .10, .11), .8)); [rod((x + s * .36, 1.35, .2), (x + s * .36, 1.25, 1.35), .025, steel()) for s in (-1, 1)]; box(x, 1.25, 1.30, .74, .08, .34, blk); box(x, 1.20, 1.34, .4, .01, .24, mat((.1, .6, .9), .4, 0, 2))
    rod((-.75, 2.6, 1.05), (.85, 2.6, 1.05), .02, steel()); [lathe(s * .72 + .05, 2.6, 1.05, [(.225, -.03), (.225, .03)], red if k else blk, 26, 0, math.pi / 2) for k, s in enumerate((-1, 1))]; [box(s * .45 + .05, 2.6, 0, .07, .07, 1.05, red) for s in (-1, 1)]; box(.05, 2.2, .42, .30, 1.2, .08, red); sign('NO PAIN|NO GAIN', 0, 4.66, 2.72, 1.7, .5, (.55, .05, .05), (.9, .9, .88)); bench(.55, .15, blk)
def sofas():
    room((.55, .53, .47), OAK, depth=4.8, tubes=2, warm=.8, power=.9)
    def sofa(x, y, w, c, rz=0): f = mat(c, .85); [box(x + dx * math.cos(rz) - dy * math.sin(rz), y + dx * math.sin(rz) + dy * math.cos(rz), z, sw, sd, h, f, rz) for dx, dy, z, sw, sd, h in ((0, 0, .14, w, .85, .30), (0, .34, .40, w, .22, .48), (-w / 2 + .10, 0, .14, .22, .88, .52), (w / 2 - .10, 0, .14, .22, .88, .52), (-w * .2, -.05, .44, w * .37, .62, .13), (w * .2, -.05, .44, w * .37, .62, .13))]
    sofa(-1.15, 1.6, 1.9, (.10, .22, .20)); sofa(1.35, 1.9, 1.5, (.55, .30, .06), -.25); sofa(.1, 3.7, 2.0, (.32, .32, .36)); lathe(.25, 1.25, 0, [(.30, 0), (.04, .03), (.04, .38), (.42, .40), (.42, .43)], mat(PINE, .4), 28)
    for x, y in ((-2.35, 2.0), (2.45, 2.6)): lathe(x, y, 0, [(.16, 0), (.015, .03), (.015, 1.55)], mat(DARK, .4)); lathe(x, y, 1.5, [(.24, 0), (.16, .32)], mat((1, .85, .6), .8, 0, 5), 24)
    [box(x, 4.75, 1.4, .9, .03, .7, mat(R.choice([(.30, .45, .50), (.55, .35, .20), (.45, .50, .30)]), .8)) for x in (-1.5, 0, 1.5)]; sign('SALE|UP TO 50% OFF', 0, .1, 2.62, 1.6, .55, (.62, .05, .05), (.95, .93, .88)); box(-1.15, 1.25, .72, .34, .05, .20, mat((.62, .05, .05), .6)); text('£399', -1.15, 1.22, .82, .12, mat(WHITE, .5))
def booze():
    room((.42, .40, .36), (.22, .20, .18), depth=3.8, tubes=3, warm=.4); shelves(3.6, (.45, .85, 1.25, 1.65, 2.05), -2.6, 2.6, 'bottle', [(.05, .20, .06), (.30, .13, .03), (.55, .30, .06), (.70, .68, .60), (.12, .05, .02), (.35, .04, .03)], .30)
    for x in (-2.0, -1.0, 1.0, 2.0):
        n = R.randint(3, 5); c = R.choice([(.05, .22, .45), (.60, .08, .06), (.06, .35, .14), (.70, .50, .08)])
        for k in range(n): box(x, 1.0, k * .25, .62, .42, .24, mat(c, .6)); box(x, .785, k * .25 + .07, .44, .004, .10, mat((.88, .86, .78), .7))
    box(0, 2.2, 0, 1.3, .55, 1.0, mat((.05, .14, .08), .4)); box(0, 2.2, 1.0, 1.4, .62, .04, mat(WHITE, .3)); box(.3, 2.1, 1.04, .34, .3, .22, mat(DARK, .4)); sign('4 FOR £5|COLD BEERS', -1.0, .1, 2.64, 1.35, .52, (.75, .52, .03), (.05, .05, .05)); sign('WINES FROM £6', 1.0, .1, 2.60, 1.4, .30, (.30, .03, .08), (.92, .90, .84))
def nailbar():
    room((.72, .46, .56), (.70, .68, .64), depth=4.2, tubes=2, warm=.3, power=1); shelves(4.0, (1.35, 1.65, 1.95, 2.25), -2.2, 2.2, 'bottle', [(.80, .08, .25), (.90, .35, .55), (.55, .08, .45), (.95, .60, .65), (.35, .05, .20), (.95, .80, .82), (.15, .15, .45)], .13, mat(WHITE, .3), .02)
    for x in (-1.35, 1.35):
        box(x, 1.6, .70, 1.25, .55, .05, mat(WHITE, .2)); [box(x + s * .55, 1.6, 0, .06, .45, .70, mat(WHITE, .3)) for s in (-1, 1)]; chair(x, 2.35, mat((.65, .12, .35), .6), 0, .5); chair(x, .95, mat((.85, .75, .78), .6), math.pi, .5); rod((x + .4, 1.7, .75), (x + .3, 1.65, 1.10), .010, steel()); lathe(x + .26, 1.62, 1.06, [(.09, 0), (.05, .06)], mat((1, .95, .9), .5, 0, 6)); [lathe(x - .45 + i * .07, 1.5, .75, [(.016, 0), (.016, .05), (.007, .055), (.007, .09)], mat(R.choice([(.80, .08, .25), (.90, .35, .55), (.55, .08, .45)]), .2), 8) for i in range(6)]
    lathe(0, 4.1, 2.62, [(.001, 0), (.42, .01), (.42, .03)], mat((1, .55, .75), .5, 0, 2), 40, math.pi / 2); potplant(2.4, 3.4, 0, 1.2); potplant(-2.4, 3.4, 0, 1.2); sign('GEL · ACRYLIC · LASHES', 0, .1, 2.60, 1.9, .30, (.12, .03, .08), (.95, .70, .82))
def tattooist():
    room((.07, .07, .08), (.10, .09, .085), depth=4.4, tubes=2, warm=.3, power=.7); wood = mat(WALNUT, .4)
    for i in range(9): x = -2.2 + (i % 5) * 1.1 + (i // 5) * .55; z = 1.35 + (i // 5) * .72; box(x, 4.3, z, .52, .03, .62, mat(DARK, .4)); box(x, 4.28, z + .04, .44, .004, .54, mat((.80, .77, .68), .8)); c = mat(R.choice([(.08, .08, .10), (.55, .05, .06), (.06, .18, .22)]), .7); R.choice([lambda: ring(x, 4.27, z + .30, .13, .022, c), lambda: [box(x, 4.27, z + .12, .035, .004, .36, c), box(x, 4.27, z + .30, .22, .004, .035, c)], lambda: ball(x, 4.27, z + .31, .12, c, 1, .1, 1)])()
    for x in (-1.1, 1.2): box(x, 2.4, .48, .62, 1.7, .12, mat((.35, .03, .04), .35)); box(x, 3.15, .58, .60, .5, .12, mat((.35, .03, .04), .35), 0, .5); lathe(x, 2.4, 0, [(.30, 0), (.06, .05), (.06, .48)], steel()); rod((x + .55, 2.6, 0), (x + .55, 2.6, 1.6), .015, steel()); rod((x + .55, 2.6, 1.6), (x + .15, 2.3, 1.85), .015, steel()); lathe(x + .15, 2.3, 1.76, [(.13, 0), (.06, .10)], mat((1, .95, .85), .5, 0, 7))
    box(2.5, 3.0, 0, .5, .9, 1.0, wood); [lathe(2.35 + (i % 3) * .1, 2.7 + (i // 3) * .1, 1.0, [(.03, 0), (.03, .10), (.01, .12), (.01, .15)], mat(R.choice(PACK), .3), 10) for i in range(9)]; sign('CUSTOM WORK|NO UNDER 18s', -1.0, .1, 2.62, 1.3, .46, (.03, .03, .035), (.80, .10, .12)); bench(.62, .12, wood)
def jeweller():
    room((.05, .07, .13), (.08, .07, .07), depth=2.6, tubes=1, warm=.7, power=.5); vel = mat((.03, .05, .16), .9); gold = mat((.85, .60, .20), .2, 1); sil = mat((.85, .86, .88), .15, 1)
    for k, (z, y) in enumerate(((.92, .35), (1.18, .70), (1.44, 1.05))): box(0, y, z - .9, 3.6, .36, .9, vel)
    for k, (z, y) in enumerate(((.92, .33), (1.18, .68), (1.44, 1.03))):
        for i in range(7):
            x = -1.5 + i * .5; m = R.choice([gold, sil]); t = (i + k) % 3
            if t == 0: box(x, y, z, .16, .14, .05, mat((.75, .72, .66), .7)); ring(x, y - .02, z + .10, .035, .007, m, math.pi / 2); ball(x, y - .02, z + .145, .014, mat((.8, .95, 1), .02, 0, 3))
            elif t == 1: lathe(x, y + .03, z, [(.07, 0), (.075, .10), (.035, .17), (.03, .24)], vel, 16); ring(x, y - .015, z + .10, .065, .006, m, 1.25, sz=1.3); ball(x, y - .07, z + .03, .014, mat((.9, .3, .3) if R.random() < .4 else (.8, .95, 1), .02, 0, 2))
            else: box(x, y, z, .15, .15, .10, mat((.55, .52, .46), .8)); ring(x, y - .05, z + .10, .042, .010, m, .9); lathe(x, y - .06, z + .095, [(.034, 0), (.034, .012)], mat((.9, .9, .86), .3), 20, .9)
            if i % 2 == 0: box(x + .16, y - .12, z, .08, .01, .04, mat(WHITE, .7)); text('£%d' % R.choice((45, 95, 120, 250, 399, 750)), x + .16, y - .128, z + .02, .026, mat((.1, .1, .1), .6))
    [ball(x, .5, 2.75, .05, mat((1, .85, .6), .5, 0, 40)) for x in (-1.2, -.4, .4, 1.2)]; box(0, 1.6, 1.4, 5, .04, 1.9, mat((.10, .08, .14), .9)); text('WATCHES · RINGS · REPAIRS', 0, 1.55, 2.35, .16, gold)
def pounds():
    room((.72, .70, .66), (.55, .53, .50), depth=4.4, tubes=3, warm=0, power=1.1); shelves(4.2, (.35, .70, 1.05, 1.40, 1.75, 2.10), -2.7, 2.7, 'mix', PACK, .28)
    for x in (-1.7, 0, 1.7):
        lathe(x, 1.5, 0, [(.42, 0), (.55, .75), (.52, .75), (.40, .06)], mat(R.choice([(.62, .05, .04), (.75, .52, .03), (.05, .16, .45)]), .4), 26)
        for i in range(26): a = R.uniform(0, 6.28); r = R.uniform(0, .40); R.choice([lambda: ball(x + r * math.cos(a), 1.5 + r * math.sin(a), .72 + R.uniform(0, .16), R.uniform(.05, .09), mat(R.choice(PACK), .4)), lambda: box(x + r * math.cos(a), 1.5 + r * math.sin(a), .70 + R.uniform(0, .14), .12, .08, .16, mat(R.choice(PACK), .5), a, R.uniform(-.5, .5))])()
        lathe(x, 1.5, 1.85, [(.001, 0), (.24, .006), (.24, .02)], mat((.85, .70, .02), .4, 0, .7), 30, math.pi / 2); text('£1', x, 1.46, 1.85, .26, mat((.62, .04, .04), .5))
    sign('EVERYTHING £1', 0, .1, 2.62, 2.0, .42, (.62, .04, .04), (.95, .85, .05)); [rod((x, 3.0, 3.3), (x, 3.0, 2.8), .004, mat(DARK)) for x in (-2, 2)]; bench(.55, .2)

# ---- through the doors (ShopDoors.png): a clear way in from the mat to the counter, with what the shop has down either side. python3 windows.py <out> <font> 33 34 ...
def way(wall, floor, depth=6.5, warm=.2, power=1.0, wide=3.4, mat_=(.06, .055, .05), check=None):
    H = 3.0; box(0, depth, 0, wide, .05, H, mat(wall, .85)); [box(s * wide / 2, depth / 2, 0, .05, depth, H, mat(wall, .85)) for s in (-1, 1)]; box(0, depth / 2, -.05, wide, depth + .4, .05, mat(floor, .35)); box(0, depth / 2, H, wide, depth, .05, mat((.72, .71, .68), .9))
    if check: [box(-wide / 2 + .2 + i * .4, .2 + k * .4, .0, .39, .39, .004, mat(check, .3)) for i in range(int(wide / .4)) for k in range(int(depth / .4)) if (i + k) & 1]
    box(0, .55, .004, .95, .75, .014, mat(mat_, 1)); c = (1, .97 - warm * .10, .90 - warm * .28)
    for i in range(3): y = 1.0 + i * (depth - 1.8) / 2; box(0, y, H - .07, .16, 1.15, .05, mat(c, .5, 0, 8 * power)); box(0, y, H - .03, .24, 1.22, .03, mat(WHITE))
def staffdoor(x, y, c=(.42, .42, .40)): box(x, y - .03, 0, .84, .05, 2.05, mat(c, .5)); box(x + .30, y - .07, 1.0, .10, .04, .025, steel()); box(x, y - .06, 1.52, .30, .01, .10, mat(WHITE, .5)); text('STAFF', x, y - .068, 1.57, .06, mat(DARK, .5))
def side(s, y0, y1, zs, kind='mix', pal=PACK, hi=.24, m=None, wide=3.4, d=.36):
    """shelving down one wall, seen along its length"""
    x = s * (wide / 2 - d / 2 - .03); ml = m or mat(WHITE, .4); box(s * (wide / 2 - .03), (y0 + y1) / 2, 0, .03, y1 - y0, max(zs) + .35, ml)
    for z in zs:
        box(x, (y0 + y1) / 2, z - .025, d, y1 - y0, .025, ml); y = y0 + .06
        while y < y1 - .06:
            c = R.choice(pal); lab = R.choice(pal); w = R.uniform(.07, .15); h = hi * R.uniform(.65, 1)
            for k in range(2):
                xx = x - s * (d / 2 - .07) + s * k * .13
                if kind == 'bottle': lathe(xx, y + w / 2, z, [(.035, 0), (.035, h * .62), (.013, h * .8), (.013, h)], mat(c, .15), 9)
                elif kind == 'loaf': ball(xx, y + w / 2, z + .045, .075, mat(R.choice([(.55, .30, .10), (.68, .42, .17), (.42, .20, .07)]), .75), 1.2, 1, .7, 10)
                else: box(xx, y + w / 2, z, .10, w * .92, h, mat(c, .5)); box(xx - s * .052, y + w / 2, z + h * .3, .004, w * .7, h * .35, mat(lab, .6))
            y += w + .012
def till(y=5.2, w=1.9, c=(.35, .22, .12), top=(.75, .73, .68), x=.35): box(x, y, 0, w, .6, 1.0, mat(c, .5)); box(x, y - .02, 1.0, w + .08, .68, .04, mat(top, .3)); box(x - .3, y, 1.04, .32, .28, .12, mat(DARK, .4)); box(x - .3, y - .04, 1.16, .30, .03, .22, mat(DARK, .3), 0, -.25); box(x - .3, y - .065, 1.18, .26, .006, .17, mat((.3, .55, .8), .4, 0, 1.2), 0, -.25)
def d_shop(): way((.66, .65, .60), (.42, .41, .38)); [side(s, 1.2, 5.0, (.25, .62, .99, 1.36, 1.73)) for s in (-1, 1)]; till(5.6, 1.5); staffdoor(-.85, 6.5)
def d_food():
    way((.62, .60, .55), (.48, .46, .42), warm=.1, check=(.30, .06, .05)); tiles(6.4, -1.6, 1.6, .1, 2.0, (.78, .77, .72), .2); box(.2, 5.0, 0, 3.0, .7, 1.05, steel()); box(.2, 4.62, .15, 3.0, .02, .75, mat((.55, .05, .04), .4)); box(.2, 4.75, 1.05, 3.0, .03, .36, mat((.75, .85, .85), .05, 0, 0, .9)); box(.2, 4.95, 1.41, 3.0, .36, .02, steel())
    for i, c in enumerate(((.62, .05, .04), (.05, .30, .14), (.05, .12, .35))): sign(('KEBABS|DONER 6.50|SHISH 7.50', 'PIZZA|MARGHERITA 7|PEPPERONI 8', 'BURGERS|SINGLE 5|DOUBLE 7')[i], -1.0 + i * 1.0, 6.3, 2.35, .92, .66, c, (.95, .93, .86), None, .5)
    [box(-1.42, 1.6 + i * .9, .45, .40, .75, .05, mat((.55, .05, .04), .4)) for i in range(3)]; [box(-1.42, 1.6 + i * .9, 0, .06, .5, .45, steel()) for i in range(3)]; box(1.45, 2.2, 0, .42, .75, 1.95, mat((.05, .10, .35), .3)); box(1.23, 2.2, .25, .01, .62, 1.45, mat((.8, .9, 1), .2, 0, 2))
def d_clothes():
    way((.72, .71, .68), (.36, .27, .18), warm=.4)
    for s in (-1, 1):
        for z in (.95, 1.95):
            rod((s * 1.45, 1.4, z), (s * 1.45, 5.2, z), .015, steel()); y = 1.45
            while y < 5.15: box(s * 1.42, y, z - .85, .42, .028, .80, mat(R.choice([(.10, .12, .20), (.45, .06, .08), (.12, .25, .22), (.62, .58, .50), (.05, .05, .06), (.35, .30, .42)]), .85)); y += R.uniform(.05, .085)
    till(5.7, 1.4, WHITE); box(-.85, 6.42, 0, .9, .04, 2.1, mat((.25, .08, .12), .9)); text('FITTING ROOM', -.85, 6.38, 2.25, .11, mat(DARK, .5))
def d_salon():
    way((.55, .56, .55), (.16, .15, .15), warm=.2, power=1.1)
    for i in range(3): y = 1.7 + i * 1.45; box(-1.66, y, .95, .02, .75, 1.1, mat((.8, .82, .84), .04, 1)); [ball(-1.63, y + s * .43, 1.0 + k * .2, .028, mat((1, .9, .75), .5, 0, 9)) for s in (-1, 1) for k in range(6)]; box(-1.48, y, .82, .34, .8, .04, mat(DARK, .4)); ball(-.95, y, .62, .28, mat((.35, .05, .06), .4), 1, 1, .5); box(-.72, y, .75, .10, .46, .55, mat((.35, .05, .06), .4)); lathe(-.95, y, 0, [(.24, 0), (.05, .05), (.05, .45)], steel())
    [chair(1.35, 1.8 + i * .62, mat(DARK, .5), -math.pi / 2) for i in range(4)]; till(5.7, 1.3, (.10, .10, .11), x=.7); staffdoor(-.7, 6.5)
def d_tables():
    way((.38, .24, .15), (.30, .19, .10), warm=1, power=.55, wide=4.2)
    for x, y in ((-1.4, 1.9), (1.4, 2.2), (-1.4, 3.6), (1.4, 3.9)):
        lathe(x, y, .72, [(.36, 0), (.36, .035)], mat(PINE, .35), 26); lathe(x, y, 0, [(.2, 0), (.04, .04), (.035, .72)], mat(DARK, .4)); chair(x - .52, y, mat(WALNUT, .4), math.pi / 2); chair(x + .52, y, mat(WALNUT, .4), -math.pi / 2); rod((x, y, 3.0), (x, y, 2.3), .006, mat(DARK)); lathe(x, y, 2.15, [(.16, 0), (.10, .10), (.03, .16)], mat((.05, .14, .10), .4)); ball(x, y, 2.18, .05, mat((1, .75, .42), .5, 0, 26))
    box(0, 5.6, 0, 3.8, .55, 1.06, mat(WALNUT, .3)); box(0, 5.55, 1.06, 3.95, .65, .045, mat(OAK, .3)); shelves(6.35, (1.4, 1.8, 2.2), -1.8, 1.8, 'bottle', [(.30, .13, .03), (.05, .20, .06), (.70, .68, .60)], .26, mat(WALNUT, .4))
def d_office():
    way((.60, .60, .56), CARPET, warm=.1); till(5.0, 2.2, (.30, .33, .36), WHITE, .2); box(.2, 6.44, 1.5, 1.7, .03, .7, mat((.10, .20, .32), .6)); [chair(-1.35, 1.7 + i * .6, mat((.10, .22, .35), .6), math.pi / 2) for i in range(4)]; potplant(1.4, 1.6, 0, 1.4); box(1.62, 3.4, 1.2, .03, 1.2, .8, mat((.55, .45, .30), .9)); staffdoor(-1.1, 6.5, (.35, .24, .14))
def d_dark():
    way((.10, .11, .14), (.05, .06, .06), warm=0, power=.7)
    for s in (-1, 1):
        for i in range(3): y = 1.8 + i * 1.2; box(s * 1.38, y, 0, .5, .62, 1.75, mat((.05, .05, .06), .35)); box(s * 1.12, y, 1.02, .02, .50, .60, mat(R.choice([(.08, .25, .75), (.7, .10, .10), (.10, .55, .25), (.65, .45, .05)]), .4, 0, 2)); [ball(s * 1.12, y - .18 + k * .12, .90, .03, mat(R.choice([(1, .85, .2), (1, .3, .2), (.4, 1, .5)]), .4, 0, 4)) for k in range(4)]
    till(5.4, 2.4, (.35, .04, .05), WHITE, 0); [screen(-1.05 + i * 1.05, 6.4, 1.85, .95, .6, [(.03, .16, .08), (.03, .08, .26), (.22, .03, .04)][i], 5) for i in range(3)]
def d_bakery(): way((.62, .52, .38), (.34, .24, .15), warm=.9, power=.9); side(-1, 1.6, 5.0, (.35, .75, 1.15, 1.55), 'loaf', m=mat(PINE, .6)); box(1.0, 3.6, 0, .75, 3.0, .85, mat((.30, .18, .10), .5)); box(1.0, 3.6, .85, .70, 2.95, .32, mat((.85, .88, .88), .05, 0, 0, .9)); [ball(1.0 + R.uniform(-.2, .2), 2.2 + i * .13, .93, .06, mat(R.choice([(.55, .30, .10), (.72, .48, .20), (.45, .20, .08)]), .7), 1.2, 1, .7, 10) for i in range(22)]; till(5.8, 1.6, (.30, .18, .10)); sign('STOTTIES|PASTIES|CAKES', -.6, 6.45, 2.1, 1.0, .7, (.03, .035, .03), (.85, .82, .74)); staffdoor(.95, 6.5)

def shoe(x, y, z, c, c2, s=1.0, rz=0):
    """a trainer, side on: a thick sole, the upper rising to the ankle, a flash down the side, laces"""
    p = Matrix.Translation((x, y, z)) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Scale(s, 4); st = [(-.14, .034, .085, .030), (-.12, .040, .115, .034), (-.07, .042, .120, .036), (-.02, .042, .105, .036), (.04, .045, .078, .038), (.09, .046, .062, .036), (.13, .038, .050, .026), (.148, .018, .036, .010)]
    def skin(lo, hi, m, grow=0):
        v = []
        for X, w, top, tw in st:
            t0, t1 = (0, .030) if lo is None else (.028, top); a, b = (w + .004, w + .003) if lo is None else (w, tw * .72); v += [p @ Vector(q) for q in ((X, -a, t0), (X, -(a * .45 + b * .55), (t0 + t1) / 2 + .006), (X, -b, t1), (X, b, t1), (X, a * .45 + b * .55, (t0 + t1) / 2 + .006), (X, a, t0))]
        n = len(st); add(v, [(k * 6 + i, k * 6 + (i + 1) % 6, k * 6 + 6 + (i + 1) % 6, k * 6 + 6 + i) for k in range(n - 1) for i in range(6)] + [tuple(range(6))[::-1], tuple(range(n * 6 - 6, n * 6))], m, True)
    skin(None, None, mat(WHITE if sum(c) < 1.6 else (.55, .12, .10), .5)); skin(0, 0, mat(c, .55)); f = mat(c2, .45)
    for d in (0, .032): add([p @ Vector(q) for q in ((-.075 + d, -.0455, .034), (-.055 + d, -.0455, .034), (-.010 + d, -.0405, .084), (-.030 + d, -.0405, .088))], [(0, 1, 2, 3)], f)
    for k in range(4): add([p @ Vector(q) for q in ((.000 + k * .022, -.024, .098 - k * .009), (.010 + k * .022, -.024, .095 - k * .009), (.010 + k * .022, .024, .095 - k * .009), (.000 + k * .022, .024, .098 - k * .009))], [(0, 1, 2, 3)], mat(WHITE, .7))
def tracksuit(x, y, z, c, c2, shorts=False):
    """a headless shop dummy in a zipped top and bottoms, stripes down the arm and the leg"""
    a, b, sk = mat(c, .62), mat(c2, .6), mat((.10, .10, .11), .35); lathe(x, y, z + .80, [(.165, 0), (.175, .05), (.170, .12), (.185, .32), (.215, .50), (.205, .60), (.10, .67), (.075, .72), (.078, .74)], a, 28, 0, 0, 0, 1, .64); lathe(x, y, z + 1.50, [(.060, 0), (.055, .05), (.035, .07)], sk, 18)
    box(x, y - .140, z + .86, .012, .006, .56, b, 0, .03); box(x + .09, y - .132, z + 1.22, .045, .006, .035, b, .25)
    for s in (-1, 1):
        rod((x + s * .195, y, z + 1.375), (x + s * .265, y - .015, z + 1.10), .058, a, 14); rod((x + s * .265, y - .015, z + 1.12), (x + s * .235, y - .10, z + .86), .048, a, 14); ball(x + s * .232, y - .11, z + .835, .038, sk); rod((x + s * .243, y - .045, z + 1.36), (x + s * .312, y - .050, z + 1.12), .012, b, 6); ball(x + s * .188, y, z + 1.375, .062, a)
        q = x + s * .088
        if shorts: lathe(q, y, z + .50, [(.105, 0), (.100, .20), (.085, .36)], b, 18, 0, 0, 0, 1, .95); lathe(q, y, z + .05, [(.042, 0), (.062, .22), (.058, .42), (.070, .47)], sk, 16)
        else: lathe(q, y, z + .07, [(.058, 0), (.066, .05), (.074, .30), (.090, .58), (.098, .76)], a, 18, 0, 0, 0, 1, .95); rod((q + s * .052, y - .040, z + .12), (q + s * .076, y - .050, z + .76), .010, b, 6)
        shoe(q, y - .06, z, WHITE, c, .95, -math.pi / 2 + s * .12)
def sports():
    room((.20, .21, .23), (.30, .29, .28), 4.4, 3, 0, 1.15); cl = [(.03, .03, .035), (.72, .72, .70), (.55, .04, .05), (.04, .10, .34), (.30, .31, .33), (.80, .42, .02), (.05, .30, .16), (.50, .10, .30), (.10, .45, .55)]
    for k in range(6):   # the wall of trainers, one of each on its own little shelf
        z = .95 + k * .36; box(0, 4.34, z - .20, 5.4, .02, .34, mat((.72, .73, .74), .4)); box(0, 4.31, z + .145, 5.4, .02, .012, mat((1, .98, .94), .5, 0, 7))
        for i in range(15): x = -2.45 + i * .35; box(x, 4.20, z - .02, .30, .20, .012, mat((.85, .87, .88), .15)); shoe(x, 4.18, z - .008, R.choice(cl), R.choice(cl), .95, R.uniform(-.1, .1))
    for s in (-1, 1):   # tops on rails either side
        rod((s * 2.35, 1.6, 1.55), (s * 1.35, 3.3, 1.55), .015, steel()); [box(s * (2.35 - t / 22), 1.6 + t / 22 * 1.7, .78, .44, .03, .74, mat(R.choice(cl), .75), s * .95) for t in range(22)]
    bench(.34, .95, mat((.08, .08, .09), .35)); box(0, .885, .30, 6, .02, .04, mat((1, .98, .92), .5, 0, 5))
    tracksuit(-1.02, .52, .34, (.035, .035, .042), (.78, .78, .76)); tracksuit(-.36, .60, .34, (.05, .12, .36), (.80, .80, .78), True); tracksuit(1.05, .52, .34, (.34, .35, .37), (.80, .40, .02))
    for x, h, c, c2 in ((.10, .30, (.72, .72, .70), (.55, .04, .05)), (.42, .52, (.55, .04, .05), WHITE), (.74, .22, (.03, .03, .035), (.80, .42, .02))): box(x, .42, .34, .30, .30, h, mat((.80, .80, .78), .3)); shoe(x, .40, .34 + h, c, c2, 1.05, R.uniform(-.25, .1))
    sign('SALE|UP TO 50% OFF', .42, .1, 2.60, 1.05, .46, (.62, .03, .03), WHITE, None, .35)

ALL = [bakery, butcher, news, laundry, pharmacy, cafe, hardware, drycleaner, flowers, barber, optician, pets, gifts, clothes, takeaway, phones, off_solicitor, off_accounts, off_reception, off_filing, off_estate, off_empty, off_clinic, off_council, pub, bookies, gymfloor, sofas, booze, nailbar, tattooist, jeweller, pounds, d_shop, d_food, d_clothes, d_salon, d_tables, d_office, d_dark, d_bakery, sports]
for i, f in enumerate(ALL):
    if ONLY and i not in ONLY: continue
    bpy.ops.wm.read_factory_settings(use_empty=True); M.clear(); G.clear(); font = None; R.seed(100 + i); f()
    for (n, smooth), (v, q, m) in G.items():
        me = bpy.data.meshes.new(n); me.from_pydata([tuple(p) for p in v], [], q); me.materials.append(m); me.polygons.foreach_set('use_smooth', [smooth] * len(me.polygons)); o = bpy.data.objects.new(n, me); bpy.context.scene.collection.objects.link(o)
        if smooth: o.data.set_sharp_from_angle(angle=.7)
    s = bpy.context.scene; w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .65, .78, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam; cam.location = (0, -3.4, 1.62); cam.rotation_euler = (math.pi / 2, 0, 0); cam.data.sensor_width = 36; cam.data.lens = 36 * 3.4 / 2.8; cam.data.shift_y = (1.72 - 1.62) / 2.8
    if f.__name__.startswith('d_'): cam.location = (0, -2.6, 1.55); cam.data.lens = 36 * 2.6 / 2.62; cam.data.shift_y = (1.30 - 1.55) / 2.62   # the doorway: 1.12 m by 2.62
    s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = 28; s.cycles.use_denoising = True; s.cycles.max_bounces = 5; s.cycles.caustics_reflective = s.cycles.caustics_refractive = False; s.cycles.sample_clamp_indirect = 3; s.render.resolution_x, s.render.resolution_y = (384, 896) if f.__name__.startswith('d_') else (768, 576); s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = .1 if 'off_' not in f.__name__ else 0; s.render.image_settings.file_format = 'PNG'; s.render.filepath = f'{OUT}/{i:02d}.png'; bpy.ops.render.render(write_still=True); print('done', i, f.__name__, flush=True)
