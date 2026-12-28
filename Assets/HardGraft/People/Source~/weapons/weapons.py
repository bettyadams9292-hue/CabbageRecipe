"""blender -b --factory-startup -P weapons.py -- <surfaces folder> <scans folder> <out folder> <size> id id …
Every weapon in Hard Graft: where there's a good scan (Poly Haven, CC0) that, put in our hand; the rest made here, British."""
import bpy, bmesh, sys, os, math, random, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from mathutils import Matrix, Vector, noise
from shop import *

A = sys.argv[sys.argv.index('--') + 1:]; TX, SCANS, OUT, SIZE = A[0], A[1], A[2], int(A[3]); IDS = A[4:]; os.makedirs(OUT, exist_ok=True)
ASH, OAK, DARK, BLACK, CREAM = H('#c39a68'), H('#8a5a32'), H('#4a2e1a'), H('#18181b'), H('#d9d0ba')
def ring(r, y, z=0): return [(math.cos(a) * r, y + math.sin(a) * r) for a in (2 * math.pi * i / 72 for i in range(72))]

# ------------------------------------------------------------------ made here
def broken_bottle(s):
    g = bpy.data.materials.new('Glass'); r = random.Random(11); cuts = [(i / 13 + r.uniform(-.02, .02), r.choice((.148, .156, .166, .186, .205, .219)) + r.uniform(-.006, .006)) for i in range(13)]
    def top(u):
        for (a, h), (b, k) in zip(cuts, cuts[1:] + [(cuts[0][0] + 1, cuts[0][1])]):
            for q in (u, u + 1):
                if a <= q < b: t = (q - a) / (b - a); return h + (k - h) * t + .004 * math.sin(t * math.pi) * math.sin(a * 40)
        return .17
    out = Shop.spline([(x, y, 0) for x, y in ((.0148, -.0345), (.0162, -.030), (.0162, -.021), (.0140, -.0175), (.0136, .0), (.0140, .040), (.0158, .068), (.0220, .096), (.0308, .120), (.0352, .140), (.0361, .160))], 4); out = [v for i, v in enumerate(out) if i == 0 or (v - out[i - 1]).length > 2e-4]; n = 72; vs, fs, us = [], [], []; rows = []
    def add(rad, y, w): rows.append((rad, y, w))
    for v in out: add(v.x, v.y, 0)
    for k in range(1, 9): add(.0361, None, k / 8)
    for k in range(8, -1, -1): add(.0330, None, k / 8)
    for v in reversed(out): add(max(.0088, v.x - .0036), v.y, 0)
    for rad, y, w in rows:
        for j in range(n): u = j / n; a = u * 2 * math.pi; h = y if y is not None else .160 + (top(u) - .160) * w; vs.append((math.cos(a) * rad, h, math.sin(a) * rad))
    m = len(rows)
    for i in range(m):
        for j in range(n): k = (j + 1) % n; a, b = i * n, (i + 1) % m * n; fs.append((a + j, a + k, b + k, b + j)); us.append(((0, 0), (.01, 0), (.01, .01), (0, .01)))
    s.part(g, vs, fs, us, 0); s.lathe(s.plastic(H('#a87d28'), shine=.7), [0, -.0372, .0140, -.0370, .0166, -.0352, .0170, -.0330, .0170, -.0310, .0164, -.0305], 40, .0003)

def bat(s):
    w = s.wood(H('#d8bd8c'), varnish=.4, worn=.7, keep=.3); s.lathe(s.wrap(H('#8c2620'), .011, .12, .5, False), [0, -.016, .0150, -.016, .0192, -.012, .0196, -.006, .0180, .004, .0172, .05, .0172, .16, .0178, .255, .0170, .262, .0152, .264], 48, .0006); s.lathe(w, [.0150, .24, .0150, .29, .0150, .33], 40, 0)
    def B(hw, face, edg, spine):
        o = [(-hw + .003, -face), (-hw * .5, -face - .0016), (0, -face - .0022), (hw * .5, -face - .0016), (hw - .003, -face), (hw, -face + .004), (hw, (edg - face) * .5), (hw - .001, edg)]
        for t in (.8, .6, .4, .2, .08): o.append((hw * t, edg + (spine - edg) * (1 - t) ** 1.25))
        o.append((0, spine)); return o + [(-x, z) for x, z in reversed(o[5:-1])]
    s.loft(w, [(.270, B(.0135, .0115, .006, .0125)), (.300, B(.024, .0125, .008, .017)), (.325, B(.044, .013, .009, .021)), (.350, B(.0535, .013, .010, .024)), (.45, B(.054, .013, .011, .027)), (.58, B(.054, .013, .013, .034)), (.70, B(.054, .013, .015, .041)), (.77, B(.054, .013, .013, .038)), (.82, B(.053, .0125, .009, .026)), (.842, B(.050, .0115, .006, .016)), (.852, B(.043, .009, .003, .009))], .0012, 5, 3, 40)
    s.lathe(s.wrap(H('#d8d0bd'), .010, .05, .25, False), [.0540 * 0 + .0153, .292, .0158, .293, .0158, .318, .0153, .319], 40, .0003)
    for y, h, c in ((.455, .085, '#7d2a24'), (.400, .010, '#d9d2c0'), (.510, .010, '#d9d2c0')): s.skin(s.plastic(H(c), shine=.45, dirt=.55), lambda u, v, y=y, h=h: ((.5 - u) * .080, y - h / 2 + h * v, -.0154 + abs(u - .5) ** 2 * .0055), 12, 6, size=(.08, h))

def metal_bar(s):
    m = s.steel((.33, .31, .30), .5, .75, .2); s.lathe(m, [0, 0, .0100, 0, .0100, .46, .0100, .87, 0, .87], 32, .0012)
    y = .012
    while y < .80:
        for k in (0, 1): s.pipe(m, [(math.cos((k + .06 + u / 12 * .88) * math.pi) * .0103, y + u / 12 * .0085 * (1 - 2 * k), math.sin((k + .06 + u / 12 * .88) * math.pi) * .0103) for u in range(13)], .00125, 8, bevel=0, width=lambda t: .35 + .65 * min(1, math.sin(t * math.pi) * 2.2))
        y += .0122
    for k in (-1, 1): s.box(m, (.0104 * k, .41, 0), (.0020, .80, .0026), .0006)
    lump(s, s.mortar(), (0, .845, 0), (.036, .058, .034), .010, 3)
def lump(s, mat, at, size, rough, seed, cuts=26, flat=None):
    """Something broken off: a ball knocked about."""
    n = cuts * 2; vs, fs, us = [], [], []
    for i in range(cuts + 1):
        for j in range(n): t = math.pi * i / cuts; a = 2 * math.pi * j / n; v = Vector((math.sin(t) * math.cos(a), math.cos(t), math.sin(t) * math.sin(a))); q = 1 + .34 * noise.noise(v * 1.6 + Vector((seed, 0, 0))) + .14 * noise.noise(v * 4.2 + Vector((0, seed, 0))) + .05 * noise.noise(v * 11); vs.append(tuple(at[k] + v[k] * size[k] * q for k in range(3)))
    for i in range(cuts):
        for j in range(n): k = (j + 1) % n; fs.append((i * n + j, i * n + k, i * n + n + k, i * n + n + j)); us.append(tuple((b / n * .2, a / cuts * .1) for a, b in ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))))
    s.part(mat, vs, fs, us, 0)

def rivet(s, mat, x, y, z, r=.0035):
    for k in (-1, 1):
        with s.put((x, y, z * k), (90 * k, 0, 0)): s.lathe(mat, [0, .0010, r * .6, .0008, r, .0001, r, -.0015], 24, .0002)
def knife(s):
    h = s.plastic(BLACK, shine=.45, grain=.6); st = s.steel((.60, .61, .63), .22, 0, .8, .12, False)
    for k in (-1, 1): s.loft(h, [(y, [(x, z * k) for x, z in oval(cx, rx, rz, 32, .0042)]) for y, cx, rx, rz in ((-.016, .0045, .0085, .0030), (-.010, .0040, .0145, .0046), (.0, .0020, .0150, .0050), (.03, -.0002, .0128, .0050), (.06, .0004, .0140, .0052), (.09, .0012, .0128, .0048), (.106, .0018, .0136, .0040))], .0007, 5)
    s.plate(st, -.0013, .0013, curve((-.0115, -.006, 0), (-.013, .03, 0), (-.0135, .06, 0), (-.012, .11, 0), per=5) and [(-.0110, -.018), (.0125, -.020), (.0165, -.008), (.0128, .03), (.0146, .06), (.0140, .11), (-.0118, .11), (-.0136, .06), (-.0130, .03), (-.0118, -.005)], .0003)
    for y in (.002, .047, .090): rivet(s, st, .0012, y, .0088)
    s.loft(st, [(.106, rr(-.0125, .0150, -.0062, .0062, .003)), (.118, rr(-.0125, .0165, -.0060, .0060, .003)), (.126, rr(-.0122, .022, -.0030, .0030, .002)), (.129, rr(-.0120, .027, -.0014, .0014, .0010))], .0006, 3)
    s.loft(st, [(.122, edge(-.0120, .0290, .0012, .85)), (.17, edge(-.0120, .0280, .0012, .85)), (.215, edge(-.0118, .0235, .0011, .85)), (.255, edge(-.0110, .0155, .0009, .85)), (.285, edge(-.0092, .0060, .0007, .85)), (.300, edge(-.0070, -.0035, .0004, .85)), (.3055, edge(-.0060, -.0055, .0002, .85))], 0, 5)

PITCH = .0262
def link(s, i):
    a = s.steel((.40, .41, .43), .34, .22, .3); st = s.steel((.60, .61, .63), .25, .05, .2); z = .0058 if i % 2 == 0 else .0034; o = []
    for n in range(48): t = 2 * math.pi * n / 48; q, c = math.sin(t), math.cos(t); o.append((c * .0078 * (.76 + .24 * q * q), q * .0078 + math.copysign(1, q) * PITCH / 2 * min(1, abs(q) * 3)))
    for k in (-1, 1): s.plate(a, z * k - .0010, z * k + .0010, list(o), .0004, 2)
    if i % 2 == 0:
        for k in (-1, 1):
            with s.put((0, PITCH / 2 * k, 0), (90, 0, 0)): s.lathe(st, [0, -.0082, .0018, -.0081, .0027, -.0074, .0027, .0074, .0018, .0081, 0, .0082], 20, .0002, 2); s.lathe(a, [.0030, -.0024, .0051, -.0024, .0051, .0024, .0030, .0024], 28, .0003)
def chain_a(s): link(s, 0)
def chain_b(s): link(s, 1)
def chain(s):
    y = .05; a = 0
    for i in range(44):
        r = .040 + .0009 * i; a += PITCH / r * .985
        with s.put((math.cos(a) * r, math.sin(a) * r * .86, .0085 + .010 * (i // 15)), (0, 0, math.degrees(a))), s.put((0, 0, 0), (0, 82, 0)): link(s, i)

def club(s):
    w = s.wood(H('#6a4a2a'), 'wood_table_worn', .4, .4, .9, .3, .10); d = s.steel((.24, .24, .25), .5, .35, .2)
    def wob(a, y): return 1 + .030 * noise.noise(Vector((math.cos(a) * 1.3, y * 9, math.sin(a) * 1.3))) + .012 * noise.noise(Vector((math.cos(a) * 4, y * 26, math.sin(a) * 4)))
    s.lathe(w, [0, -.026, .016, -.025, .0235, -.018, .0248, -.012, .0225, -.003, .0185, .008, .0180, .06, .0182, .15, .0230, .28, .0328, .44, .0425, .56, .0468, .63, .0440, .672, .034, .692, .018, .701, 0, .703], 72, .0006, 5, 30, 3, wob); s.lathe(s.wrap(DARK, .015, .30, .9), [.0180, .004, .0205, .008, .0202, .08, .0208, .150, .0180, .156], 48, .0006)
    for y, r in ((.485, .0372), (.590, .0452)):
        s.lathe(d, [r - .003, y, r + .0016, y - .001, r + .0028, y + .017, r - .003, y + .018], 72, .0006)
        for k in range(5): a = k * 1.2566; s.screw(d, (math.cos(a) * (r + .002), y + .0085, math.sin(a) * (r + .002)), (0, -math.degrees(a), -90), .0042, False)
def pool_cue(s):
    s.lathe(s.plastic(BLACK, shine=.2), [0, -.014, .0095, -.014, .0142, -.010, .0150, -.004, .0153, .006], 40, .0006); s.lathe(s.wood(H('#3b2013'), 'rosewood_veneer1', .3, .75, .3, .25, .12), [.0153, .006, .0151, .05, .0149, .30, .0146, .40, .0143, .50], 40, 0); s.lathe(s.wrap(H('#22252b'), .0021, .02, .25, False), [.0148, .058, .0157, .060, .0155, .19, .0152, .318, .0144, .320], 40, .0003)
    b = s.steel((.72, .55, .25), .22, 0, .2); [s.lathe(b, [.0140, y, .0149 - q, y, .0149 - q, y + .010, .0140, y + .010], 40, .0004) for y, q in ((.046, -.0006), (.325, 0), (.500, .0003))]
    for k in range(4):
        with s.put((0, 0, 0), (0, 90 * k, 0)): s.plate(s.wood(H('#c79c5c'), varnish=.75, worn=.2), .0136, .01515, [(-.0052, .34), (.0052, .34), (0, .47)], 0)
    s.lathe(s.wood(H('#d8b070'), varnish=.7, worn=.35), [.0141, .510, .0135, .62, .0118, .85, .0085, 1.2, .0067, 1.425], 40, 0); s.lathe(s.plastic(CREAM, shine=.6, dirt=.2), [.0064, 1.425, .0068, 1.4255, .0067, 1.443, .0060, 1.4435], 32, .0003); s.lathe(s.cloth(H('#2f63a8')), [.0062, 1.443, .0066, 1.4435, .0065, 1.449, .0045, 1.4525, 0, 1.4535], 32, .0003)
def pole(s):
    z = s.zinc(.8); d = s.steel((.42, .42, .43), .45, .4, .2); s.lathe(z, [.0202, .20, .0202, -.05, .02415, -.05, .02415, .4, .02415, .9, .02415, 1.4, .02415, 1.70, .0202, 1.70, .0202, 1.45], 56, .0009)
    for y in (1.44, .30): s.lathe(s.plastic(BLACK, shine=.1), [0, y, .0203, y], 40, 0)
    # A swivel coupler left on it: two halves, their hinge and the bolts.
    def half(x, y, zed, r):
        with s.put((x, y, zed), r):
            s.lathe(d, [.0243, -.0245, .0300, -.0245, .0312, -.021, .0312, .021, .0300, .0245, .0243, .0245], 56, .0014)
            for k in (-1, 1): s.box(d, (.040 * k, 0, 0), (.024, .040, .017), .003)
            s.pipe(d, [(.044, 0, z0) for z0 in (-.030, -.01, .01, .040)], .0062, 24); s.pipe(d, [(-.044, y0, 0) for y0 in (-.024, 0, .024)], .0055, 24)
            with s.put((.044, 0, .010), (90, 0, 0)): s.lathe(d, [.006, 0, .0125, 0, .0125, .012, .006, .012], 6, .0012, 1)
            with s.put((.044, 0, -.026), (90, 0, 0)): s.lathe(d, [0, 0, .0118, 0, .0118, .008, 0, .0092], 6, .0012, 1)
    half(0, 1.5275, 0, (0, 0, 0)); half(0, 1.5275, -.066, (0, 0, 90)); s.pipe(d, [(0, 1.5275, q) for q in (-.040, -.033, -.026)], .012, 28)
def mop(s):
    s.lathe(s.steel((.70, .71, .73), .28, .10, .5), [.0112, 0, .0120, .001, .0120, .5, .0120, 1.0, .0112, 1.10], 40, 0); b = s.plastic(H('#2f62a0'), dirt=.5); s.lathe(b, [0, -.022, .010, -.021, .0140, -.014, .0146, -.006, .0144, .05, .0122, .053], 40, .0008)
    s.lathe(b, [.0122, 1.03, .0165, 1.032, .0172, 1.06, .0195, 1.085, .0325, 1.108, .0350, 1.118, .0350, 1.146, .0290, 1.150, 0, 1.150], 56, .0010)
    for k in range(12): a = k * math.pi / 6; s.box(b, (math.cos(a) * .0345, 1.131, math.sin(a) * .0345), (.004, .026, .006), .0014, (0, -math.degrees(a), 0))
    c = s.strands(H('#bdb49c')); r = random.Random(7)
    for i in range(110):
        a = i * 2.39996; o = math.sqrt((i + .5) / 110) * .031; sp = r.uniform(1.3, 3.0); l = r.uniform(.15, .215); b2 = a + r.uniform(-.5, .5); d, e = Vector((math.cos(a), 0, math.sin(a))), Vector((math.cos(b2), 0, math.sin(b2))); up = Vector((0, 1, 0)); w = Vector((r.uniform(-1, 1), 0, r.uniform(-1, 1))) * .006
        s.pipe(c, Shop.spline([d * o + up * 1.142, d * (o * 1.3) + up * (1.142 + l * .25) + w, d * (o * sp * .8 + .007) + up * (1.142 + l * .6) - w, e * (o * sp + .013) + up * (1.142 + l)], 4), r.uniform(.0028, .0040), 8, bevel=0)
def road_sign(s):
    z = s.zinc(.8); d = s.steel((.45, .46, .47), .45, .3, .2); s.lathe(z, [0, -.028, .0218, -.028, .0218, .3, .0218, .8, .0218, 1.445, 0, 1.445], 56, .0008); s.lathe(s.plastic(BLACK, shine=.2), [.0219, 1.43, .0246, 1.431, .0250, 1.45, .021, 1.462, 0, 1.464], 48, .0015); lump(s, s.mortar(), (0, -.022, 0), (.052, .034, .048), .01, 5)
    CY = 1.21; s.plate(z, .0310, .0332, ring(.272, CY), .0006); s.plate(s.sheeting(H('#b3141b')), .0331, .0337, ring(.2705, CY), 0); s.plate(s.sheeting(H('#e6e4dc')), .0333, .0341, rr(-.195, .195, CY - .046, CY + .046, .002), 0)
    for y in (CY - .135, CY + .135):
        s.plate(d, 0, .006, [(x, q + y) for x, q in rr(-.105, .105, -.019, .019, .003)], .0008) if False else s.box(d, (0, y, .0275), (.21, .038, .0060), .0012); s.lathe(d, [.0219, y - .015, .0243, y - .015, .0243, y + .015, .0219, y + .015], 48, .0008)
        for k in (-1, 1): s.box(d, (.034 * k, y, .012), (.022, .030, .028), .002); s.screw(d, (.034 * k, y, -.0025), (-90, 0, 0), .0075, False); s.screw(d, (.034 * k, y, .0341), (90, 0, 0), .0055, False)
def cone(s):
    o = s.plastic(H('#e04a10'), shine=.35, dirt=.75, grain=.6); w = s.sheeting(H('#dcdad2'), .9, False); R = lambda y: .0225 + y * .165; S = 80
    s.lathe(o, [.0165, .05, .0165, .002, .0190, -.004, .0225, -.003, .0245, .004, R(.03), .03, R(.3), .3, R(.60), .60, R(.62) + .004, .628, R(.62) + .020, .645], S, .0012); s.lathe(o, [0, .05, .0166, .05], S, 0)
    for a, b in ((.215, .325), (.415, .500)): s.lathe(w, [R(a) - .001, a, R(a) + .0010, a + .0004, R((a + b) / 2) + .0010, (a + b) / 2, R(b) + .0010, b - .0004, R(b) - .001, b], S, .0003)
    k = s.plastic(H('#1a1a1a'), shine=.18, dirt=1.0, grain=.9); s.loft(k, [(.638, rr(-.170, .170, -.170, .170, .03, 10)), (.646, rr(-.180, .180, -.180, .180, .035, 10)), (.670, rr(-.184, .184, -.184, .184, .036, 10)), (.676, rr(-.182, .182, -.182, .182, .035, 10))], .0025)
    for x in (-1, 1):
        for z in (-1, 1): s.box(k, (.140 * x, .678, .140 * z), (.05, .010, .05), .003)
def plank(s):
    w = s.wood(H('#a98a62'), 'rough_wood', .55, .05, .8, .55, .16); r = random.Random(6); n = steel_nail(s); top = []
    for i in range(23): x = .050 - i * .1 / 22; top.append((x, 1.045 + (.050 * r.random() if i % 2 else -.018 * r.random()) - abs(x) * .35))
    s.plate(w, -.0130, .0130, [(-.050, 0), (-.049, -.002), (.049, .003), (.0502, .006)] + [(.0503 + .0006 * math.sin(q), q * .06 + .06) for q in range(1, 16)] + top + [(-.0503 - .0006 * math.sin(q * 1.7), q * .06 + .06) for q in range(15, 0, -1)], .0014, 3)
    for i in range(16): x = r.uniform(-.044, .044); h = r.uniform(.03, .10); q = r.uniform(.0014, .0036); z = r.uniform(-.009, .009); s.loft(w, [(1.00, rr(x - q, x + q, z - q, z + q, q * .4, 2)), (1.03 + h * .5, rr(x - q * .7, x + q * .8, z - q * .6, z + q * .7, q * .3, 2)), (1.03 + h, rr(x - q * .1, x + q * .1, z - q * .1, z + q * .1, q * .04, 2))], 0)
    for x, y, a in ((.022, .76, 12), (-.018, .79, -16), (.016, .95, 24)): nail(s, n, (x, y, .006), (90 + a, 0, a), .042)
def steel_nail(s): return s.steel((.42, .40, .38), .42, .55, .2)
def nail(s, m, p, r, l):
    with s.put(p, r): s.lathe(m, [0, -.020, .0036, -.020, .0036, -.0188, .0017, -.0180, .0017, l * .5, .0017, l, 0, l + .006], 16, .0003, 2)
def splinter(s, m, r, y, tall, seed, n=26):
    q = random.Random(seed)
    for i in range(n): a = i * 2.39996; o = math.sqrt((i + .5) / n) * r * .82; h = tall * (.2 + .8 * q.random()); w = r * q.uniform(.16, .30); tx, tz = q.uniform(-.004, .004), q.uniform(-.004, .004); x, z = math.cos(a) * o, math.sin(a) * o; s.loft(m, [(y - .012, rr(x - w, x + w, z - w, z + w, w * .4, 2)), (y + h * .45, rr(x + tx * .4 - w * .8, x + tx * .4 + w * .6, z + tz * .4 - w * .7, z + tz * .4 + w * .7, w * .3, 2)), (y + h, rr(x + tx - w * .08, x + tx + w * .08, z + tz - w * .08, z + tz + w * .08, w * .03, 2))], 0)
def chair_leg(s):
    w = s.wood(H('#6d4b2c'), 'wood_table_worn', .4, .55, .8, .3, .10); s.lathe(w, [0, -.010, .0110, -.010, .0150, -.006, .0172, .004, .0180, .016, .0162, .034, .0168, .075, .0183, .110, .0188, .117, .0228, .120, .0236, .126, .0228, .132, .0188, .135, .0186, .142, .0200, .22, .0212, .298, .0216, .306, .0246, .310, .0256, .317, .0246, .324, .0214, .328, .0214, .336, .0218, .392], 64, .0007); splinter(s, w, .0215, .388, .085, 3); nail(s, steel_nail(s), (.012, .362, .002), (0, 0, -78), .030)
def table_leg(s):
    w = s.wood(H('#63431f'), 'wood_table_worn', .4, .6, .8, .3, .10); s.lathe(w, [0, -.014, .0140, -.014, .0195, -.009, .0225, .0, .0235, .012, .0195, .028, .0205, .07, .0235, .13, .0295, .20, .0342, .270, .0345, .300, .0325, .335, .0272, .372, .0272, .378, .0335, .382, .0352, .394, .0335, .406, .0265, .410, .0262, .420, .0300, .470, .0265, .515, .0265, .522, .0322, .527, .0336, .543, .0322, .558, .0282, .566], 72, .0007); s.box(w, (0, .631, 0), (.064, .142, .064), .0022)
    d = s.steel((.45, .45, .46), .4, .3, .2); s.lathe(d, [0, .725, .0036, .723, .0040, .719, .0040, .695], 24, .0004); [s.lathe(d, [.0036, .705 + i * .0018, .0047, .7059 + i * .0018, .0036, .7068 + i * .0018], 24, 0) for i in range(8)]
    s.box(d, (.0325, .655, 0), (.0022, .052, .038), .0005); [s.screw(d, (.0336, .655 + .016 * k, 0), (0, 0, -90), .0042) for k in (-1, 1)]; [s.box(w, (.0, .60, .0322 * k), (.010, .034, .0016), .0004) for k in (-1, 1)]
def chair(s):
    """A pub chair: bent top rail, turned spindles and legs, a padded seat. Held by its top rail, so its feet are at the far end."""
    w = s.wood(H('#50301a'), 'wood_table_worn', .4, .62, .85, .25, .10); s.pipe(w, curve((-.205, .032, .004), (-.196, .012, .002), (-.165, .002, 0), (-.10, 0, -.001), (0, 0, -.002), (.10, 0, -.001), (.165, .002, 0), (.196, .012, .002), (.205, .032, .004)), .0165, 32, lambda t: 1 - .12 * abs(t * 2 - 1) ** 3, .0025)
    for k in (-1, 1): s.pipe(w, curve((.200 * k, .018, .002), (.190 * k, .15, -.006), (.181 * k, .30, -.002), (.176 * k, .440, .014)), .0135, 28)
    for i in range(6): x = -.130 + i * .052; s.pipe(w, curve((x, .100, -.004), (x * .98, .25, -.006), (x * .95, .440, .014)), .0068, 20, lambda t: .85 + .60 * max(0, math.sin(t * math.pi)) ** 1.5)
    s.pipe(w, curve((-.194, .100, -.003), (-.10, .096, -.007), (0, .095, -.009), (.10, .096, -.007), (.194, .100, -.003)), .0118, 28)
    with s.put((0, .447, .195), (90, 0, 0)):
        s.plate(w, -.017, .017, squircle(.208, .203, 96, .42), .006, 5); c = s.cloth(H('#6d1f26')); sect = [(-.012, .97), (-.018, 1.0), (-.026, .995), (-.034, .96), (-.040, .86), (-.043, .66), (-.0445, .36), (-.045, .04)]
        with s.put((0, 0, 0), (90, 0, 0)): s.loft(c, [(-y - 0, [(a * k, b * k) for a, b in squircle(.186, .181, 96, .46)]) for y, k in sect] if False else [(y, [(a * k, b * k) for a, b in squircle(.186, .181, 96, .46)]) for y, k in sect], 0, 1)
        st = s.steel((.66, .50, .24), .3, .1, 0)
        for i in range(44):
            a, b = squircle(.186, .181, 44, .46)[i]
            with s.put((a, b, .0165), (90, 0, 0)): s.lathe(st, [0, .0030, .0022, .0026, .0040, .0008, .0042, -.001], 12, 0, 2)
    for kx in (-1, 1):
        for kz in (0, 1):
            with s.put((.158 * kx, .455, .035 if kz == 0 else .355), (-5 if kz == 0 else 4, 0, -4 * kx)): s.lathe(w, [.017, 0, .0190, .02, .0200, .032, .0232, .036, .0238, .044, .0230, .052, .0178, .056, .0172, .066, .0190, .13, .0205, .170, .0228, .176, .0236, .186, .0228, .196, .0175, .200, .0172, .212, .0160, .30, .0140, .420, .0125, .428, 0, .428], 40, .0007)
        s.pipe(w, [(.170 * kx, .70, z) for z in np.linspace(.020, .370, 13)], .0095, 24, lambda t: .8 + .45 * math.sin(t * math.pi))
    s.pipe(w, [(x, .70, .195) for x in np.linspace(-.170, .170, 13)], .0095, 24, lambda t: .8 + .45 * math.sin(t * math.pi))
def monitor(s):
    c = s.plastic(H('#17181b'), shine=.45, dirt=.15, grain=.5); s.loft(c, [(-.011, oval(0, .122, .092, 72)), (-.007, oval(0, .1300, .1000, 72)), (-.002, oval(0, .1305, .1005, 72)), (.003, oval(0, .122, .092, 72)), (.007, oval(0, .060, .046, 72)), (.012, oval(0, .032, .026, 72))], .001, 3); s.lathe(c, [.030, .008, .0205, .020, .0178, .030, .0172, .08, .0178, .16, .0195, .225, .026, .243], 48, .0008); s.box(c, (0, .335, .004), (.10, .19, .030), .006, seg=5)
    s.plate(c, .012, .040, [(x, y + .415) for x, y in rr(-.2735, .2735, -.166, .166, .007)], .0025, 4); s.loft
    with s.put((0, .415, .013), (-90, 0, 0)): s.loft(c, [(-.002, rr(-.235, .235, -.135, .135, .02)), (.010, rr(-.215, .215, -.118, .118, .025)), (.017, rr(-.180, .180, -.090, .090, .03))], .003)
    s.plate(c, .0398, .0412, [(x, y + .415) for x, y in rr(-.2725, .2725, -.165, .165, .006)], .0004); s.plate(s.screen(), .0405, .0416, [(x, y + .421) for x, y in rr(-.2610, .2610, -.1470, .1470, .001)], 0)
    for i in range(22): s.box(s.plastic(BLACK, shine=.1), (-.137 + i * .01305, .515, .0008), (.0042, .020, .0030), .0012) if False else s.box(s.plastic(BLACK, shine=.1), (-.137 + i * .01305, .490, -.0045), (.0050, .028, .0022), .0008)
    for i in range(5): s.box(c, (.16 + i * .014, .2475, .034), (.008, .003, .005), .0010)
    s.box(s.steel((.6, .6, .62), .3, 0, .2), (.250, .256, .0415), (.004, .004, .001), .0004); s.pipe(s.plastic(BLACK, shine=.3), curve((.05, .33, -.012), (.058, .27, -.030), (.045, .20, -.040), (.052, .13, -.048), (.040, .08, -.036)), .0032, 14)
def skateboard(s):
    """Held by its tail, on edge."""
    def D(u, w, off):
        y = -.055 + .80 * w; e = max(0, abs(w - .5) - .33) / .17; half = .1015 * math.sqrt(max(.0004, 1 - (max(0, abs(w - .5) - .375) / .125) ** 2)); x = u * 2 - 1
        return (x * half, y, .040 - .040 * e * e - .006 * x * x * (1 - e) + off)
    n, m = 28, 110; g = s.grit() if False else s.mortar((.030, .030, .032)); deck = s.painted(H('#b5301f'), .55, .55, tuple(H('#c79a62')), 0); ply = s.wood(H('#c79a62'), varnish=.3, worn=.4); T = .0108
    with s.put((0, 0, 0), (0, 0, 0)):
        s.skin(deck, lambda u, w: D(u, w, 0), n, m, size=(.2, .8)); s.skin(g, lambda u, w: D(u, w, T), n, m, size=(.2, .8)); o = [D(0, j / m, 0) for j in range(m + 1)] + [D(1, j / m, 0) for j in range(m, -1, -1)]; vs, fs, us = [], [], []; k = len(o)
        for x, y, z in o: vs += [(x, y, z), (x * 1.004, y, z + T * .5), (x, y, z + T)]
        for i in range(k): j = (i + 1) % k; fs += [(i * 3, j * 3, j * 3 + 1, i * 3 + 1), (i * 3 + 1, j * 3 + 1, j * 3 + 2, i * 3 + 2)]; us += [((0, i * .015), (0, i * .015 + .015), (.005, i * .015 + .015), (.005, i * .015)), ((.005, i * .015), (.005, i * .015 + .015), (.01, i * .015 + .015), (.01, i * .015))]
        s.part(ply, vs, fs, us, 0)
    z = s.steel((.60, .61, .63), .32, .12, .1); u = s.plastic(H('#d9d0b6'), shine=.45, dirt=.8); b = s.plastic(H('#a33a22'), shine=.3)
    for y, f in ((.145, 1), (.545, -1)):
        s.box(s.plastic(BLACK, shine=.2), (0, y, .0375), (.054, .080, .005), .001); s.box(z, (0, y, .0325), (.054, .080, .0055), .0018)
        with s.put((0, y - .012 * f, .031), (-90 - 28 * f, 0, 0)): s.lathe(b, [.004, 0, .0135, .001, .0145, .006, .0120, .0095, .0145, .013, .0135, .019, .004, .020], 32, .001); s.lathe(z, [0, .027, .0055, .0265, .0055, .021, .0125, .0205, .0125, .0190, .004, .019], 6, .0006, 1)
        s.pipe(z, curve((-.0665, y, -.012), (-.045, y, -.011), (-.022, y, -.005), (0, y, .004), (.022, y, -.005), (.045, y, -.011), (.0665, y, -.012)), .0088, 28, lambda t: 1 + .55 * math.exp(-((t - .5) / .13) ** 2)); s.pipe(z, curve((0, y + .002 * f, .004), (0, y + .016 * f, .014), (0, y + .028 * f, .027)), .0085, 24)
        s.bar(z, (-.113, y, -.012), (.113, y, -.012), .0040, 20)
        for k in (-1, 1):
            with s.put((.0905 * k, y, -.012), (0, 0, 90)): s.lathe(u, [.0110, -.0160, .0215, -.0172, .0248, -.0150, .0268, -.0095, .0270, 0, .0268, .0095, .0248, .0150, .0215, .0172, .0110, .0160], 56, .0008); s.lathe(z, [.0040, -.0150, .0108, -.0150, .0108, .0150, .0040, .0150], 40, .0008); s.lathe(z, [.0038, .0225, .0070, .0225, .0070, .0175, .0038, .0175] if k < 0 else [.0038, -.0225, .0070, -.0225, .0070, -.0175, .0038, -.0175], 6, .0006, 1)
            for q in (-1, 1): s.screw(z, (.0205 * k, y + .031 * q, .0400 + T), (90, 0, 0), .0042)
def umbrella(s):
    s.pipe(s.wood(H('#4a2a16'), 'rosewood_veneer1', .3, .75, .4, .2, .12), curve((.070, -.050, 0), (.0695, -.070, 0), (.058, -.090, 0), (.036, -.097, 0), (.014, -.086, 0), (.002, -.056, 0), (0, -.02, 0), (0, .04, 0), (0, .112, 0)), .0138, 32, bevel=.003); s.lathe(s.steel((.74, .57, .27), .22, .05, .1), [.0134, .106, .0148, .107, .0150, .123, .0070, .1245], 40, .0008); s.lathe(s.steel((.10, .10, .11), .4, .1, .2), [.0064, .12, .0064, .5, .0064, .96], 28, 0); s.lathe(s.steel((.7, .7, .72), .25, .1, .2), [.0064, .955, .0070, .957, .0062, .985, .0038, 1.002, 0, 1.004], 28, .0004)
    def F(a, y):
        w = (y - .215) / .735; tie = 1 - .16 * math.exp(-((y - .395) / .022) ** 2); body = (.0085 + .0225 * min(1, max(0, w * 6)) ** .6) * (1 - .66 * max(0, w) ** 1.5) * tie; k = a * 8 + w * 4.5; f = 1 + .26 * math.copysign(abs(math.sin(k * .5)) ** .55, math.sin(k * .5)) * tie * tie + .05 * noise.noise(Vector((math.cos(a) * 2, y * 14, math.sin(a) * 2))); return body * f / 1.0
    c = s.cloth(H('#16213c')); n, m = 160, 90; vs, fs, us = [], [], []
    for i in range(m + 1):
        for j in range(n): a = 2 * math.pi * j / n; y = .215 + .735 * i / m; q = F(a, y); vs.append((math.cos(a) * q, y - (.012 * math.sin(a * 4) ** 2 if i == 0 else 0), math.sin(a) * q))
    for i in range(m):
        for j in range(n): k = (j + 1) % n; fs.append((i * n + j, i * n + k, i * n + n + k, i * n + n + j)); us.append(((j * .0012, i * .008), (j * .0012 + .0012, i * .008), (j * .0012 + .0012, i * .008 + .008), (j * .0012, i * .008 + .008)))
    s.part(c, vs, fs, us, 0); s.lathe(s.cloth(H('#16213c'), .0011), [.0262, .386, .0282, .387, .0282, .404, .0262, .405], 56, .0005); s.screw(s.steel((.7, .7, .72), .25, 0, 0), (0, .3955, .0285), (90, 0, 0), .0052, False)
    for j in range(8): a = 2 * math.pi * (j + .5) / 8; s.lathe
def shelf_bar(s):
    """Slotted upright off a stockroom: an angle with its keyholes punched right through."""
    m = s.painted(H('#7f8890'), .35, .4, rust=.6); W, T = .040, .0020
    def flange(p, r):
        with s.put(p, r):
            o = s.box(m, (0, .5, 0), (W, 1.0, T), .0005, seg=2); cs = []
            for i in range(26): y = .025 + i * .038; cs.append(s.plate(m, -.01, .01, [(x + (-.006 if i % 2 else .006), q + y) for x, q in rr(-.0038, .0038, -.011, .011, .0037, 6)], 0))
            s.cut(o, cs)
    flange((0, 0, -.0190), (0, 0, 0)); flange((-.0190, 0, 0), (0, 90, 0)); flange((.0190, 0, 0), (0, 90, 0)); d = s.steel((.5, .5, .51), .35, .2, .2)
    for y in (.93,): s.pipe(d, [(-.030, y, .004), (0, y, .004), (.030, y, .004)], .0040, 20); [s.box(d, (.0235 * k, y, .004), (.0055, .013, .013), .0010) for k in (-1, 1)]
def garden_fork(s):
    g = s.wood(H('#b88f5c'), varnish=.3, worn=.9); st = s.steel((.24, .24, .235), .50, .48, .3); s.bar(g, (-.055, 0, 0), (.055, 0, 0), .0155, 32, .003)
    for k in (-1, 1): s.pipe(st, curve((.050 * k, -.004, 0), (.053 * k, .028, 0), (.038 * k, .076, 0), (.015 * k, .118, 0), (.013 * k, .165, 0)), .0088, 24, bevel=.002); s.lathe
    s.lathe(st, [.0165, .150, .0180, .151, .0180, .215, .0165, .216], 40, .0006); s.lathe(g, [0, .10, .0155, .102, .0162, .15, .0165, .3, .0170, .5, .0165, .7, .0160, .86], 40, .001); [rivet(s, st, 0, y, .0178, .0035) for y in (.165, .200, .835)]
    s.lathe(st, [.0166, .775, .0188, .776, .0200, .80, .0205, .86, .0160, .890, .0125, .908, .009, .915], 40, .0006); s.pipe(st, curve((-.078, .950, 0), (-.076, .928, 0), (-.060, .912, 0), (-.03, .908, 0), (0, .907, 0), (.03, .908, 0), (.060, .912, 0), (.076, .928, 0), (.078, .950, 0)), .0088, 20)
    for i in range(4): x = -.078 + i * .052; s.pipe(st, curve((x, .945 if i in (0, 3) else .905, 0), (x, .99, .004), (x, 1.07, .006), (x, 1.14, 0), (x, 1.185, -.007)), .0066, 4, lambda t: 1.25 if t < .72 else max(.05, 1.25 * (1 - t) / .28), .0011)
def rake(s):
    s.lathe(s.wood(ASH, varnish=.2, worn=.95), [0, -.012, .010, -.012, .0132, -.008, .0140, 0, .0140, .5, .0138, 1.0, .0135, 1.34], 40, .001); m = s.steel((.32, .33, .32), .5, .6, .3); s.lathe(m, [.0141, 1.255, .0160, 1.256, .0172, 1.30, .0175, 1.345, .0125, 1.372, .0085, 1.392], 40, .0006); rivet(s, m, 0, 1.29, .0168, .0032); s.box(m, (0, 1.394, 0), (.385, .021, .0075), .0020)
    for i in range(14): x = -.1855 + i * .02854; s.pipe(m, curve((x, 1.390, .002), (x, 1.398, .020), (x, 1.398, .045), (x, 1.388, .074)), .0040, 8, lambda t: 1.1 if t < .6 else max(.08, 1.1 * (1 - t) / .4), .0008)
def brick(s):
    """Half a house brick, as the game has always called it: 102 by 65, snapped across, so one end's square and the other's all break; its frog, a corner off, old mortar still skinned on the bed."""
    N = 34; hx, hy, hz = .051, .067, .0325; cut = Vector((.62, .70, .35)).normalized(); far = Vector((hx, hy, hz)).dot(cut) - .030; vs, fs, us = [], [], []; key = {}
    def pt(p):
        k = tuple(round(c, 5) for c in p)
        if k in key: return key[k]
        x, y, z = p; v = Vector(p); t = max(0, (y + hy) / (2 * hy)); r = .0030; q = Vector((max(-hx + r, min(hx - r, x)), max(-hy + r, min(hy - r, y)), max(-hz + r, min(hz - r, z)))); d = v - q
        if d.length > 1e-6: v = q + d.normalized() * min(r, d.length * 1.0)
        wide = noise.noise(v * 22) * .0010 + noise.noise(v * 70) * .0007 + noise.noise(v * 190) * .0004; chip = max(0, noise.noise(v * 34 + Vector((3, 1, 7))) - .22) * .0065 * (1 if sum(abs(abs(a) - b) < .004 for a, b in ((x, hx), (y, hy), (z, hz))) > 1 else 0); n = Vector((x / hx if abs(x) > hx - .0045 else 0, y / hy if abs(y) > hy - .0045 else 0, z / hz if abs(z) > hz - .0045 else 0)); v += n * (wide - chip)
        over = v.dot(cut) - far - noise.noise(v * 40 + Vector((5, 2, 8))) * .010 - noise.noise(v * 120) * .0035 - noise.noise(v * 300) * .0012
        if over > 0: v -= cut * over
        snap = v.y - (hy - .011 + v.x * .16 - v.z * .12) - noise.noise(Vector((v.x * 26, v.z * 34, 4))) * .015 - noise.noise(Vector((v.x * 80, v.z * 80, 9))) * .0060 - noise.noise(Vector((v.x * 230, v.z * 230, 2))) * .0022
        if snap > 0: v.y -= snap
        if z < 0 and abs(z + hz) < 1e-5:                       # the frog
            k2 = min(1, max(0, (.032 - abs(x)) / .008)) * min(1, max(0, (y + hy - .024) / .010)); v.z += .0100 * k2 * k2 * (3 - 2 * k2)
        key[k] = len(vs); vs.append(tuple(v)); return key[k]
    def face(o, a, b, na, nb):
        for i in range(na):
            for j in range(nb): q = [tuple(o[k] + a[k] * u / na + b[k] * w / nb for k in range(3)) for u, w in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]; fs.append(tuple(pt(p) for p in q)); la, lb = Vector(a).length, Vector(b).length; us.append(tuple((u / na * la, w / nb * lb) for u, w in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))))
    X, Y, Z = (2 * hx, 0, 0), (0, 2 * hy, 0), (0, 0, 2 * hz); n1, n2, n3 = 44, 58, 28
    for z in (-hz, hz): face((-hx, -hy, z), X, Y, n1, n2)
    for x in (-hx, hx): face((x, -hy, -hz), Y, Z, n2, n3)
    for y in (-hy, hy): face((-hx, y, -hz), X, Z, n1, n3)
    s.part(s.clay(), vs, fs, us, 0); m = s.mortar(); r = random.Random(3)
    n = 84
    def bed(u, w): x, y = (u - .5) * .094, -.060 + w * .098; d = min(u, 1 - u, w * 1.8, (1 - w) * 1.8) * 5; h = max(-.0025, min(1, d) * .0022 + noise.noise(Vector((x * 30, y * 30, 2))) * .0052 + noise.noise(Vector((x * 110, y * 110, 5))) * .0016 + noise.noise(Vector((x * 330, y * 330, 5))) * .0006 - .0014); return (x, y, hz + h - .0008)
    s.skin(m, bed, n, n, size=(.094, .098))
def frying_pan(s):
    m = s.steel((.060, .058, .058), .62, .16, 0); i_ = s.steel((.032, .031, .031), .46, .04, 0); h = m
    s.loft(h, [(y, oval(0, a, b, 32)) for y, a, b in ((-.022, .008, .006), (-.018, .0125, .0088), (-.008, .0152, .0105), (.03, .0138, .0112), (.08, .0128, .0112), (.13, .0135, .0108), (.165, .0145, .0095))], .001, 4); s.loft(m, [(.158, rr(-.0110, .0110, -.0050, .0050, .003)), (.19, rr(-.0105, .0105, -.0036, .0036, .002)), (.215, rr(-.0140, .0140, -.0030, .0030, .002)), (.236, rr(-.0240, .0240, -.0026, .0026, .002))], .0006, 4)
    with s.put((0, .365, .018), (-90, 0, 0)):
        s.lathe(m, [0, -.0030, .092, -.0030, .098, -.0020, .106, .002, .119, .020, .1315, .046, .1345, .0475, .1352, .0490, .1335, .0500, .1300, .0490], 96, .0006); s.lathe(i_, [.1302, .0490, .1170, .021, .104, .0045, .096, .0012, .088, .0006, 0, .0006], 96, 0); [s.lathe(m, [r, -.0032, r + .001, -.0038, r + .002, -.0032], 80, 0) for r in (.03, .05, .07, .086)]
        for k in (-1, 0, 1): a = math.radians(-90 + 6.5 * k); s.screw(s.steel((.6, .6, .62), .25, .05, .2), (math.cos(a) * .122, .036, math.sin(a) * .122), (0, -90 + 6.5 * -k, 62), .0045, False) if False else None
def golf_club(s):
    s.lathe(s.wrap(H('#1b1c20'), .0085, .10, .22, False), [0, -.016, .008, -.0155, .0128, -.012, .0138, -.005, .0134, .02, .0125, .12, .0105, .262, .0066, .266], 40, .0006); s.lathe(s.steel((.74, .75, .77), .16, .05, .1), [.0056, .25, .0056, .5, .0054, .7, .0052, .90], 28, 0); [s.lathe(s.steel((.74, .75, .77), .16, .05, .1), [.0055, y, .0058, y + .0004, .0058, y + .0012, .0055, y + .0016], 28, 0) for y in (.36, .41, .46, .51, .56, .61, .66, .71, .76, .81)]; s.lathe(s.plastic(BLACK, shine=.65), [.0054, .858, .0070, .861, .0078, .888, .0066, .892], 32, .0004)
    st = s.steel((.60, .61, .63), .27, .12, .5)
    with s.put((0, .892, 0), (0, 0, -7)):
        s.lathe(st, [.0058, -.004, .0066, -.003, .0070, .02, .0074, .036], 32, .0005); f = Shop.spline([(x, y, 0) for x, y in ((-.0065, .030), (-.002, .012), (.012, .006), (.040, .000), (.062, .000), (.076, .008), (.081, .024), (.077, .042), (.066, .054), (.045, .060), (.018, .060), (.0, .052), (-.0065, .040), (-.0065, .030))], 6)[:-1]
        with s.put((0, 0, 0), (24, 0, 0)): s.plate(st, -.0045, .0030, [(p.x, p.y) for p in f], .0014); s.plate(st, -.0085, -.0040, [(.040 + (p.x - .040) * .86, .046 + (p.y - .046) * .42) for p in f], .0016); [s.box(s.steel((.16, .16, .17), .5, .2, 0), (.042, .012 + i * .0048, .0029), (.046, .0008, .0006), 0) for i in range(9)]

# ------------------------------------------------------------------ scanned
def scan(name, want=None):
    """What's in a scan, as one mesh with its own sheets."""
    old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(SCANS, name, name + '.gltf')); new = [o for o in bpy.data.objects if o not in old]; got = [o for o in new if o.type == 'MESH' and (want is None or any(o.name == w or o.name.startswith(w + '.') for w in want))]
    for o in got: m = o.matrix_world.copy(); o.parent = None; o.data.transform(m); o.matrix_world = Matrix.Identity(4)
    for o in new:
        if o not in got: bpy.data.objects.remove(o)
    return got
def one(obs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name; ob.data.name = name; return ob
def place(ob, scale=1.0, turn=(0, 0, 0), shift=(0, 0, 0)):
    """Turned, sized and moved, all said in Unity's space."""
    C = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1))); ob.data.transform(C @ Matrix.Translation(Vector(shift)) @ Shop.rot(None, *turn) @ Matrix.Scale(scale, 4) @ C.inverted()); ob.data.update()
def place_m(ob, M): C = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1))); ob.data.transform(C @ M @ C.inverted()); ob.data.update()
def sheets(src, out, name, size=2048, fix=None):
    """The scan's own pictures, as ours are kept; `fix(colour, shape, arm)` paints over makers' names."""
    d = os.path.join(SCANS, src[0], 'textures', src[1]); a = {}
    for k, f in (('D', 'diff'), ('N', 'nor_gl'), ('X', 'arm')):
        im = bpy.data.images.load(f'{d}_{f}_2k.jpg'); im.colorspace_settings.name = 'sRGB' if k == 'D' else 'Non-Color'
        w, h = im.size; q = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(q); a[k] = (im, q.reshape(h, w, 4))
    if fix: fix(a['D'][1][::-1], a['N'][1][::-1], a['X'][1][::-1])
    for k in 'DN': im, q = a[k]; im.pixels.foreach_set(q.ravel()); save(im, os.path.join(out, f'{name}_{k}.jpg'), 93 if k == 'D' else 96)
    x = a['X'][1]; mask(x[..., 2], x[..., 0], x[..., 1], os.path.join(out, f'{name}_M.png'))
def blank(d, n, x, x0, x1, y0, y1, seed=2):
    """Fill a patch from the material round it (parts of 700, from the top left), so nothing's left of what was printed there."""
    h, w = d.shape[:2]; X0, X1, Y0, Y1 = (int(v / 700 * s) for v, s in ((x0, w), (x1, w), (y0, h), (y1, h))); m = 5; t = np.linspace(0, 1, X1 - X0, dtype=np.float32)[None, :, None]
    for a in (d, x):
        q = np.concatenate([a[Y0:Y1, max(0, X0 - m):X0, :3].reshape(-1, 3), a[Y0:Y1, X1:X1 + m, :3].reshape(-1, 3), a[max(0, Y0 - m):Y0, X0:X1, :3].reshape(-1, 3), a[Y1:Y1 + m, X0:X1, :3].reshape(-1, 3)]); q = q[np.argsort(q.sum(1))]; l = r = np.median(q[len(q) // 8:len(q) * 5 // 8] if a is d else q, 0); l = r = l if a is d else np.array((l[0], max(l[1], .55), min(l[2], .1)), np.float32); g = np.random.default_rng(seed).normal(0, .006, (Y1 - Y0, X1 - X0, 1)).astype(np.float32); a[Y0:Y1, X0:X1, :3] = np.clip(l * (1 - t) + r * t + g, 0, 1)
    n[Y0:Y1, X0:X1, :3] = (.5, .5, 1)
def low(ob, f): return min(f(v.co) for v in ob.data.vertices)
def ub(ob):
    v = np.array([(-p.co.x, p.co.z, -p.co.y) for p in ob.data.vertices]); return v.min(0), v.max(0), v
def mats(ob, names):
    """Which of its surfaces is which: `names` maps a bit of the old name to a slot, others go."""
    old = [m.name for m in ob.data.materials]; to = []; keep = []
    for n in old:
        k = next((v for a, v in names if a in n), None); to.append(k)
    order = []
    for k in to:
        if k and k not in order: order.append(k)
    bm = bmesh.new(); bm.from_mesh(ob.data); gone = [f for f in bm.faces if to[f.material_index] is None]; bmesh.ops.delete(bm, geom=gone, context='FACES')
    for f in bm.faces: f.material_index = order.index(to[f.material_index])
    bm.to_mesh(ob.data); bm.free(); ob.data.materials.clear()
    for k in order: ob.data.materials.append(bpy.data.materials.new(k))

def S_baseball_bat(): ob = one(scan('baseball_bat'), 'baseball_bat'); place(ob, .955, (0, 0, 0), (0, .2245, 0)); mats(ob, [('', 'baseball_bat')]); sheets(('baseball_bat', 'baseball_bat'), OUT, 'baseball_bat'); return ob
def S_crowbar(): ob = one(scan('crowbar_01'), 'crowbar'); place(ob, 1.28, (0, 90, 0), (0, .333, 0)); mats(ob, [('', 'crowbar')]); sheets(('crowbar_01', 'crowbar_01'), OUT, 'crowbar', fix=crowbar_red); return ob
def S_machete(): ob = one(scan('machete'), 'machete'); place(ob, .86, (0, 90, 0), (0, .160, 0)); mats(ob, [('', 'machete')]); sheets(('machete', 'machete'), OUT, 'machete'); return ob
def S_wrench(): ob = one(scan('pipe_wrench'), 'wrench'); place(ob, 1.14, (0, 0, 0), (0, .215, 0)); mats(ob, [('', 'wrench')]); sheets(('pipe_wrench', 'pipe_wrench'), OUT, 'wrench'); return ob
def S_hammer(): ob = one(scan('wooden_hammer_01'), 'hammer'); place(ob, 1.20, (0, 0, 0), (0, .130, 0)); mats(ob, [('', 'hammer')]); sheets(('wooden_hammer_01', 'wooden_hammer_01'), OUT, 'hammer'); return ob
def S_shovel(): ob = one(scan('rusted_spade_01'), 'shovel'); place(ob, 1.03, (180, 0, 0), (0, .600, 0)); mats(ob, [('', 'shovel')]); sheets(('rusted_spade_01', 'rusted_spade_01'), OUT, 'shovel'); return ob
def torch_steel(d, n, x):
    """The game's is steel-cased: black, worn bright at the edges, where the scan's is yellow plastic."""
    blank(d, n, x, 36, 216, 494, 546); r, g, b = d[..., 0], d[..., 1], d[..., 2]; k = np.clip(((r + g) / 2 - b - .10) / .12, 0, 1); l = (r + g) / 2; mid = np.median(l[k > .9]); v = np.clip(l / mid, .3, 1.6)
    worn = np.clip((v - 1.06) / .10, 0, 1) * .5
    for c, base in enumerate((.150, .155, .165)): d[..., c] = d[..., c] * (1 - k) + k * (base * v ** 1.6 + worn * .30)
    x[..., 2] = x[..., 2] * (1 - k) + k * .92; x[..., 1] = x[..., 1] * (1 - k) + k * np.clip(.36 + (1 - v) * .6, .22, .8)
def crowbar_red(d, n, x):
    """Red paint, as the game has it, where the scan's still has its paint; the rust and bare steel stay."""
    r, g, b = d[..., 0], d[..., 1], d[..., 2]; l = d[..., :3].mean(-1); k = np.clip((g - r * .97) / .02, 0, 1) * np.clip((l - .16) / .08, 0, 1); mid = np.median(l[k > .5]) if (k > .5).any() else .4; print('  paint', float((k > .5).mean()), float(mid)); v = np.clip(l / mid, .3, 1.5)
    for c, base in enumerate((.58, .105, .095)): d[..., c] = d[..., c] * (1 - k) + k * base * v
    x[..., 2] = x[..., 2] * (1 - k)
def S_torch():
    ob = one(scan('small_plastic_torch'), 'torch'); lo, hi, v = ub(ob); print('TORCH', lo, hi); body = v[v[:, 2] > hi[2] - .02]; print('  end', body.min(0), body.max(0)); body = v[v[:, 2] < lo[2] + .02]; print('  other', body.min(0), body.max(0)); mats(ob, [('glass', 'Glass'), ('', 'torch')]); sheets(('small_plastic_torch', 'small_plastic_torch'), OUT, 'torch', fix=torch_steel); place(ob, 1.15, (-90, 0, 0), (0, .1172, 0)); return ob
def S_tv():
    def fix(d, n, x):
        for b in ((258, 332, 483, 502), (350, 379, 503, 584), (580, 606, 30, 84), (447, 539, 512, 578), (486, 584, 186, 278)): blank(d, n, x, *b)
    ob = one(scan('Television_01'), 'tv'); lo, hi, v = ub(ob); k = .72; top = v[v[:, 1] > hi[1] - .012]; print('TV', lo, hi, 'handle', top.min(0), top.max(0)); place(ob, k, (0, 0, 180), (0, hi[1] * k + .050, 0)); mats(ob, [('', 'tv')]); s = Shop(TX); h = bpy.data.materials.new('Handle'); s.pipe(h, curve((-.100, .062, 0), (-.095, .030, 0), (-.080, .006, 0), (-.050, .0, 0), (0, -.001, 0), (.050, 0, 0), (.080, .006, 0), (.095, .030, 0), (.100, .062, 0)), .0110, 24, bevel=0); s.parts[0].data.uv_layers['src'].name = ob.data.uv_layers[0].name; ob = one([ob] + s.parts, 'tv'); sheets(('Television_01', 'Television_01'), OUT, 'tv', fix=fix); return ob
def galvanised(d, n, x):
    """The scan's bin is brown with years of dirt: most of that off, back to dull zinc."""
    g = d[..., :3].mean(2, keepdims=True); d[..., :3] = np.clip((d[..., :3] * .30 + g * .70) * 1.55 * np.array((.97, 1.0, 1.03), np.float32) + .02, 0, .82); x[..., 2] = np.clip(x[..., 2] * .4 + .55, 0, 1); x[..., 1] = np.clip(x[..., 1] * .85, .3, 1)
def S_dustbin_lid():
    ob = one(scan('metal_trash_can', ['metal_trash_can_lid']), 'dustbin_lid'); lo, hi, v = ub(ob); c = v.mean(0); w, e = np.linalg.eigh(np.cov((v - c).T)); print('LID', lo, hi, 'normal', e[:, 0], w); q = Vector(e[:, 0]); q = q if q.x > 0 else -q; place_m(ob, q.rotation_difference(Vector((0, 0, -1))).to_matrix().to_4x4() @ Matrix.Translation(Vector(-c))); lo, hi, v = ub(ob); g = v[v[:, 2] < lo[2] + .012]; w, e = np.linalg.eigh(np.cov((g - g.mean(0))[:, :2].T)); a = math.degrees(math.atan2(e[1, 1], e[0, 1])); g = g.mean(0); place_m(ob, Matrix.Rotation(math.radians(90 - a), 4, 'Z') @ Matrix.Translation((-g[0], -g[1], -g[2]))); print('LID handle', lo, w, a, ub(ob)[:2]); mats(ob, [('', 'dustbin_lid')]); sheets(('metal_trash_can', 'metal_trash_can'), OUT, 'dustbin_lid', fix=galvanised); return ob
def S_bottle():
    ob = one(scan('wine_bottles_01', ['wine_bottles_01_champagne']), 'bottle'); lo, hi, v = ub(ob); c = (lo + hi) / 2; place(ob, .96, (180, 0, 0), (0, 0, 0)); lo, hi, v = ub(ob); place(ob, 1, (0, 0, 0), (-(lo[0] + hi[0]) / 2, -lo[1] - .036, -(lo[2] + hi[2]) / 2)); print('SLOTS', [m.name for m in ob.data.materials]); mats(ob, [('glass', 'Glass'), ('seal', 'bottle'), ('ftero', 'Label')]); sheets(('wine_bottles_01', 'wine_bottles_01'), OUT, 'bottle')
    im = bpy.data.images.load(os.path.join(SCANS, 'wine_bottles_01', 'textures', 'wine_bottles_01_label_ftero_vinea_01_diff_2k.jpg')); im.scale(1024, 1024); save(im, os.path.join(OUT, 'bottle_label_D.jpg'), 92); return ob
def S_broom():
    """A yard brush: the scan's stale, stay and head, with bristles of its own."""
    k = .93; ob = one(scan('wooden_broom', ['wooden_broom', 'wooden_broom_handle']), 'broom'); mats(ob, [('bristles', None), ('', 'broom')]); place(ob, k, (180, 0, 0), (0, 1.331 * k, 0)); s = Shop(TX); h = bpy.data.materials.new('Bristle'); r = random.Random(5); top = (1.331 + .052) * k
    for i in range(38):
        for j in range(8):
            for n in range(3):
                x = -.212 + i * .01146 + r.uniform(-.0035, .0035); z = -.0305 + j * .0087 + r.uniform(-.003, .003); l = r.uniform(.060, .072); dx, dz = x * .12 + r.uniform(-.006, .006), z * .45 + r.uniform(-.006, .006)
                s.pipe(h, [(x, top - .010, z), (x + dx * .35, top + l * .5, z + dz * .35), (x + dx, top + l, z + dz)], .0017, 4, lambda t: 1.15 - .5 * t, 0)
    for p in s.parts: p.data.uv_layers['src'].name = ob.data.uv_layers[0].name
    sheets(('wooden_broom', 'wooden_broom'), OUT, 'broom'); return one([ob] + s.parts, 'broom')

SCANNED = {k[2:]: v for k, v in list(globals().items()) if k.startswith('S_')}
def pipe(s):
    """Iron water pipe with an elbow on the end, wrenched off something."""
    m = s.painted(H('#3b4247'), .55, .35, (.34, .33, .32), .9); d = s.steel((.36, .35, .34), .5, .55, .2); s.lathe(m, [.0150, .14, .0150, -.010, .0190, -.010, .0190, .2, .0190, .4, .0190, .60], 48, .0009); s.lathe(s.plastic(BLACK, shine=.1), [0, .12, .0151, .12], 32, 0)
    s.lathe(d, [.0188, .012, .0240, .013, .0250, .016, .0250, .040, .0240, .043, .0188, .044], 48, .0010)
    for i in range(9): s.lathe(d, [.0186, -.008 + i * .0020, .0197, -.007 + i * .0020, .0186, -.006 + i * .0020], 40, 0)
    s.pipe(m, curve(*[(.062 - .062 * math.cos(i * math.pi / 16), .612 + .062 * math.sin(i * math.pi / 16), 0) for i in range(9)], per=4), .0225, 40); s.lathe(m, [.0188, .585, .0262, .586, .0272, .592, .0272, .610, .0262, .617, .022, .618], 48, .0012)
    with s.put((.060, .674, 0), (0, 0, -90)): s.lathe(m, [.022, -.004, .0262, -.003, .0272, .003, .0272, .024, .0262, .030, .0190, .030, .0190, .004, 0, .004], 48, .0012)

# ---------------------------------------------------------------- the gym's own kit. Worn: +y to the fingers, +z out of the palm, nought at the middle of the palm.
def pillow(s, mat, o, deep, z=0, back=1.0, bend=0.0, n=96, m=40, square=.55):
    """A stuffed pad cut to an outline o(angle), fuller in front than behind, bent round whoever wears it."""
    vs, fs, us = [], [], []; run = [0.0]; ring_ = [o(2 * math.pi * j / n) for j in range(n)]; cx, cy = (sum(q[k] for q in ring_) / n for k in (0, 1)); big = sum(math.hypot(q[0] - cx, q[1] - cy) for q in ring_) / n
    def row(i): t = math.pi * i / m; return math.sin(t) ** square if 0 < i < m else 0.0, math.copysign(abs(math.cos(t)) ** .8, math.cos(t))
    for i in range(1, m + 1): a, b = row(i - 1), row(i); run.append(run[-1] + math.hypot((a[0] - b[0]) * big, (a[1] - b[1]) * deep))
    for i in range(m + 1):
        r, c = row(i)
        for j in range(n): x, y = ring_[j]; x = cx + (x - cx) * r; y = cy + (y - cy) * r; vs.append((x, y, z + c * deep * (1 if c > 0 else back) + bend * (x * x + .6 * y * y)))
    def at(i, j): a = 2 * math.pi * j / n; f = run[i] if i <= m / 2 else run[-1] - run[i]; return (math.cos(a) * f + (0 if i <= m / 2 else 1.3), math.sin(a) * f)
    for i in range(m):
        for j in range(n):
            k = (j + 1) % n; q = [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)]; side = i >= m / 2; uv = []
            for a, b in q: f = (run[-1] - run[a]) if side else run[a]; g = 2 * math.pi * b / n; uv.append((math.cos(g) * f + (1.3 if side else 0), math.sin(g) * f))
            fs.append((i * n + j, i * n + k, i * n + n + k, i * n + n + j)); us.append(tuple(uv))
    return s.part(mat, vs, fs, us, 0)
def puffed(o, x, y, mid, deep, z, bend, square, up=.0010):
    """How high the front of such a pad is there, and a hair more, for what's sewn on it."""
    a = math.atan2(y - mid[1], x - mid[0]); d = math.hypot(x - mid[0], y - mid[1]); ring_ = [o(2 * math.pi * i / 720) for i in range(720)]
    q = min(ring_, key=lambda p: abs(math.remainder(math.atan2(p[1] - mid[1], p[0] - mid[0]) - a, 2 * math.pi))); e = min(1, d / max(1e-6, math.hypot(q[0] - mid[0], q[1] - mid[1])))
    return z + deep * max(0, 1 - e ** (2 / square)) ** .4 + bend * (x * x + .6 * y * y) + up
def cord(s, mat, o, z, r, bend=0.0, k=1.0, n=96):
    p = [(o(2 * math.pi * j / n)[0] * k, o(2 * math.pi * j / n)[1] * k) for j in range(n)]; s.pipe(mat, [(x, y, z + bend * (x * x + .6 * y * y)) for x, y in p], r, 10, bevel=0, close=True)
def stitches(s, mat, pts, step=.0052, r=.00055):
    """Thread, in and out."""
    run = 0; last = Vector(pts[0]); nxt = 0
    for p in pts[1:]:
        p = Vector(p); d = (p - last).length; u = (p - last).normalized() if d > 1e-9 else Vector((1, 0, 0))
        while nxt < run + d: a = last + u * (nxt - run); s.pipe(mat, [a - u * step * .30, a, a + u * step * .30], r, 5, bevel=0); nxt += step
        run += d; last = p
def band(s, mat, y0, y1, rx, rz, cz, thick, n=56):
    s.loft(mat, [(y0, oval(0, rx, rz, n, cz)), (y0 + .004, oval(0, rx + thick, rz + thick, n, cz)), (y1 - .004, oval(0, rx + thick, rz + thick, n, cz)), (y1, oval(0, rx, rz, n, cz))], .0012)
def strap(s, mat, path, y, wide, thick, close=False, per=8):
    """Webbing: a flat strip that goes round something, open in the middle. path: (x, z) as it goes."""
    p = [Vector((x, 0, z)) for x, z in path]; p = s.spline(p + [p[0]] if close else p, per)
    if close: p = p[:-1]
    n = len(p); h, t = wide / 2, thick / 2; sec = [(-t, -h * .86), (-t, 0), (-t, h * .86), (-t * .5, h), (t * .5, h), (t, h * .86), (t, 0), (t, -h * .86), (t * .5, -h), (-t * .5, -h)]; q = len(sec); vs, fs, us = [], [], []; run = [0]; edge_ = [0]
    for i in range(1, n + 1): run.append(run[-1] + (p[i % n] - p[i - 1]).length)
    for i in range(q): a, b = sec[i], sec[(i + 1) % q]; edge_.append(edge_[-1] + math.hypot(a[0] - b[0], a[1] - b[1]))
    for i in range(n):
        d = (p[(i + 1) % n] - p[i - 1]) if close else (p[min(n - 1, i + 1)] - p[max(0, i - 1)]); d.normalize(); o = Vector((d.z, 0, -d.x))
        for a, b in sec: vs.append((p[i].x + o.x * a, y + b, p[i].z + o.z * a))
    for i in range(n if close else n - 1):
        for j in range(q): k = (j + 1) % q; m = (i + 1) % n; fs.append((i * q + j, i * q + k, m * q + k, m * q + j)); us.append(((edge_[j], run[i]), (edge_[j + 1], run[i]), (edge_[j + 1], run[i + 1]), (edge_[j], run[i + 1])))
    if not close:
        for e in (0, n - 1): fs.append(tuple(e * q + j for j in range(q))); us.append(tuple(sec[j] for j in range(q)))
    return s.part(mat, vs, fs, us, 0)
def focus_mitt(s):
    """A coach's hook-and-jab pad, curved like a catcher's mitt."""
    L = s.hide(H('#17181b'), .52, .55); R = s.hide(H('#a01a1c'), .50, .5); W = s.hide(H('#d8d2c4'), .42, .7, .2); T = s.cloth(H('#c9c2b2'), .0006); B = -1.9
    def o(a): c, q = math.cos(a), math.sin(a); return (.100 * math.copysign(abs(c) ** .82, c), .118 * math.copysign(abs(q) ** .86, q) + .022)
    def z(x, y, up): return up + B * (x * x + .6 * y * y)
    pillow(s, L, o, .024, .030, .9, B); cord(s, R, o, .030, .0034, B, .985)
    for k, m in ((.62, R), (.36, W)):
        def f(u, v, k=k): a = 2 * math.pi * u; x, y = o(a); x, y = x * k * v, .022 + (y - .022) * k * v; return (x, y, puffed(o, x, y, (0, .022), .024, .030, B, .55, .0020 if k < .5 else .0010))
        s.skin(m, f, 96, 14, size=(.45 * k * 1.4, .1 * k)); stitches(s, T, [f(i / 96, .955) for i in range(97)])
    def p(u, v): a = math.pi * u; x = (.036 + .016 * min(1, v * 2.2) ** .7) * math.cos(a) * (1 + .10 * math.sin(math.pi * v)); y = -.078 + .166 * v; return (x, y, z(x, y, .012) - .034 * math.sin(a) ** .75 * (1 - .45 * v ** 3))
    s.skin(L, p, 40, 26, solid=True, size=(.15, .12)); s.pipe(R, [p(i / 40, 0) for i in range(41)], .0030, 10, bevel=0)
    ring_ = [(math.cos(2 * math.pi * i / 16) * .0425, math.sin(2 * math.pi * i / 16) * .0350 - .006) for i in range(16)]; strap(s, L, ring_, -.092, .056, .0050, True, 5); strap(s, R, [(x * 1.075, (z_ + .006) * 1.09 - .006) for x, z_ in ring_], -.096, .030, .0030, True, 5)
    s.skin(L, lambda u, v: ((u - .5) * .040, -.118 + .060 * v, .0225 + .010 * v), 10, 10, solid=True, size=(.07, .06)); s.box(s.plastic(BLACK, shine=.3), (0, -.096, -.0465), (.040, .026, .0030), .001)
def thai_pad(s):
    """The long pad that takes a shin: strapped down the forearm, its handle in the fist. Nought's in the fist, and it runs back up the arm."""
    L = s.hide(H('#15161a'), .50, .55); R = s.hide(H('#b4231f'), .48, .55); T = s.cloth(H('#cfc8b8'), .0006); B = .5; my = -.115
    def o(a, k=1): c, q = math.cos(a), math.sin(a); return (.098 * math.copysign(abs(c) ** .42, c) * k, .200 * math.copysign(abs(q) ** .30, q) * k + my)
    pillow(s, L, o, .046, .092, .85, B, 120, 44, .34); cord(s, R, o, .092, .0036, B, .992, 120)
    for k, yy, h in ((.86, my + .095, .058), (.86, my - .095, .058)):
        def f(u, v, k=k, yy=yy, h=h): x = (u - .5) * 2 * .084; y = yy + (v - .5) * 2 * h; return (x, y, puffed(o, x, y, (0, my), .046, .092, B, .34, .0012))
        s.skin(R, f, 40, 30, size=(.17, .12)); e = [f(i / 40, .03) for i in range(41)] + [f(.985, i / 30) for i in range(1, 30)] + [f(1 - i / 40, .97) for i in range(41)] + [f(.015, 1 - i / 30) for i in range(1, 30)]; stitches(s, T, e)
    for y in (-.135, -.235): strap(s, L, [(-.064, .078), (-.0615, .050), (-.056, .014), (-.042, -.030), (-.020, -.0475), (0, -.0510), (.020, -.0475), (.042, -.030), (.056, .014), (.0615, .050), (.064, .078)], y, .042, .0050); s.box(s.plastic(BLACK, shine=.3), (0, y, -.0545), (.044, .032, .0034), .001)
    s.pipe(L, curve((-.052, .0, .052), (-.050, .0, .022), (-.040, .0, .004), (0, .0, .0), (.040, .0, .004), (.050, .0, .022), (.052, .0, .052), per=6), .0125, 28)
def boxing_glove(s):
    """Twelve ounces, a left. Pale, so the game can dye it. Nought's the middle of the fist; the knuckles go up, the palm's +z, the thumb's -x."""
    L = s.hide(H('#b9b4ac'), .62, .35, .8); D = s.hide(H('#8f8a84'), .5, .4, .5); T = s.cloth(H('#e6e0d4'), .0006)
    def r(cx, rx, rz, cz, p=.86, n=72): return [(cx + math.copysign(abs(math.cos(t)) ** p, math.cos(t)) * rx, cz + math.copysign(abs(math.sin(t)) ** p, math.sin(t)) * rz) for t in (2 * math.pi * i / n for i in range(n))]
    s.loft(L, [(-.150, r(0, .0450, .0400, .000)), (-.144, r(0, .0480, .0430, .000)), (-.105, r(0, .0455, .0405, .000)), (-.075, r(0, .0460, .0415, .001)), (-.045, r(.001, .0550, .0520, .004)), (-.010, r(.002, .0640, .0650, .008)), (.030, r(.003, .0680, .0730, .010)), (.062, r(.003, .0660, .0720, .009)), (.088, r(.002, .0580, .0620, .006)), (.104, r(.001, .0430, .0460, .003)), (.112, r(0, .0220, .0240, .001)), (.114, r(0, .0040, .0040, .0))], 0, 6, 3, 40)
    s.pipe(L, curve((-.046, -.052, .020), (-.066, -.020, .034), (-.072, .016, .046), (-.064, .046, .054), (-.052, .062, .056), per=7), .0245, 32, lambda t: .55 + .45 * math.sin(min(1, t * 1.7) * math.pi / 2) if t < .80 else (max(.02, 1 - ((t - .80) / .20) ** 2)) ** .5, 0)
    for y in (-.146, -.062): s.pipe(D, [(math.cos(2 * math.pi * i / 72) * (.0486 if y < -.1 else .0502), y, math.sin(2 * math.pi * i / 72) * (.0436 if y < -.1 else .0462) + .001) for i in range(72)], .0026, 10, bevel=0, close=True)
    band(s, D, -.128, -.082, .0462, .0412, .000, .0034); s.box(s.plastic(H('#2a2b2e'), shine=.3), (.012, -.105, -.0455), (.050, .034, .0034), .0012)
    stitches(s, T, [(math.cos(2 * math.pi * i / 90) * .0500, -.125, math.sin(2 * math.pi * i / 90) * .0450) for i in range(91)]); stitches(s, T, [(math.cos(2 * math.pi * i / 90) * .0500, -.085, math.sin(2 * math.pi * i / 90) * .0450) for i in range(91)])
def rope_handle(s):
    f = s.plastic(BLACK, shine=.18, grain=.7); r = s.plastic(H('#a01a1c'), shine=.55); st = s.steel(); s.lathe(f, [0, -.062, .0115, -.062, .0142, -.058, .0136, -.030, .0148, .0, .0136, .030, .0142, .054, .0120, .060], 40, .0012, 5)
    for y in (-.040, -.014, .012, .038): s.lathe(r, [.0132, y - .0022, .0150, y - .0014, .0150, y + .0014, .0132, y + .0022], 40, .0003)
    s.lathe(r, [.0118, .058, .0125, .061, .0095, .070, .0060, .074, 0, .074], 36, .0006); s.lathe(st, [.0030, .072, .0036, .073, .0036, .084, .0028, .087, 0, .087], 24, .0003)

# ---------------------------------------------------------------- the ring: a floor, a side and a corner, each used round again. Nought's the middle of the ring on the floor; +z is out.
HALF, HIGH, ROPE = 2.60, .55, 2.06
def ring_floor(s):
    """The canvas, laced down over its boards and pulled round the edge."""
    c = s.canvas(H('#7f8ea0')); s.loft(c, [(HIGH - .060, rr(-HALF, HALF, -HALF, HALF, .05, 8)), (HIGH - .018, rr(-HALF - .004, HALF + .004, -HALF - .004, HALF + .004, .055, 8)), (HIGH, rr(-HALF + .014, HALF - .014, -HALF + .014, HALF - .014, .045, 8))], .010, 1, 4)
def ring_side(s):
    """The skirt, and four ropes with a pair of ties holding them apart."""
    V = s.hide(H('#16181d'), .45, .6, .6); T = s.cloth(H('#cfc8b8'), .003); K = s.plastic(H('#d8d4ca'), shine=.4)
    def f(u, v): x = (u - .5) * 2 * (HALF - .01); y = .012 + v * (HIGH - .075); return (x, y, HALF - .012 + .010 * math.sin(x * 9) * math.sin(math.pi * v) + .006 * math.sin(x * 23 + 1) * (1 - v))
    s.skin(V, f, 160, 14, size=(5.2, .47)); s.pipe(V, [f(i / 160, 1) for i in range(161)], .012, 14, bevel=0); stitches(s, T, [(f(i / 80, .93)[0], f(i / 80, .93)[1], f(i / 80, .93)[2] + .0035) for i in range(81)], .030, .0016)
    for h, col in zip((.42, .74, 1.04, 1.32), ('#b01f22', '#d9d5cb', '#1f3f86', '#b01f22')):
        r = s.hide(H(col), .58, .5, .25); n = 48; s.pipe(r, [((i / n - .5) * 2 * (ROPE - .13), HIGH + h - .012 * math.sin(math.pi * i / n), ROPE) for i in range(n + 1)], .0185, 24, bevel=0)
        for k in (-1, 1): s.lathe_at(K, (k * (ROPE - .15), HIGH + h, ROPE), (0, 0, 90), [.0190, -.020, .0215, -.018, .0215, .018, .0190, .020])
    for x in (-.70, .70): strap(s, K, [(x - .021, ROPE), (x - .0149, ROPE + .0149), (x, ROPE + .021), (x + .0149, ROPE + .0149), (x + .021, ROPE), (x + .0149, ROPE - .0149), (x, ROPE - .021), (x - .0149, ROPE - .0149)], HIGH + .87, .94, .0030, True, 3)
def corner(s, col):
    """A steel post, a pad on every rope end and the big one down the front. Stood at +x +z."""
    st = s.painted(H('#23262b'), .25, .45, (.4, .4, .4), .35); P = s.hide(H(col), .52, .5, .8); T = s.cloth(H('#d9d5cb'), .003); m = s.steel((.55, .56, .57), .3, .1, .3); a = ROPE + .235
    with s.put((a, 0, a)): s.lathe(st, [0, 0, .11, 0, .11, .012, .052, .014, .052, 1.98, .046, 1.99, 0, 1.99], 48, .003)
    for h in (.42, .74, 1.04, 1.32):
        for q in ((ROPE - .09, 0, ROPE), (ROPE, 0, ROPE - .09)): d = Vector((a, 0, a)) - Vector(q); s.pipe(m, [(q[0], HIGH + h, q[2]), (q[0] + d.x * .55, HIGH + h, q[2] + d.z * .55), (a, HIGH + h, a)], .009, 16)
    with s.put((ROPE - .012, HIGH + .87, ROPE - .012), (0, -135, 0)):
        def o(t): c, q = math.cos(t), math.sin(t); return (.135 * math.copysign(abs(c) ** .45, c), .56 * math.copysign(abs(q) ** .22, q))
        pillow(s, P, o, .075, 0, .7, 0, 96, 32, .32); cord(s, P, o, 0, .006, 0, .99)
        for y in (-.28, 0, .28): stitches(s, T, [(x * .012, y, puffed(o, x * .012, y, (0, 0), .075, 0, 0, .32, .001)) for x in range(-9, 10)], .012, .0010)
def ring_red(s): corner(s, '#a81c20')
def ring_blue(s): corner(s, '#1c3c84')
def ring_white(s): corner(s, '#d4cfc4')
def ring_steps(s):
    """Three treads up to the apron. Nought's on the floor at the foot of the ring, going out +z."""
    st = s.painted(H('#2a2d32'), .35, .45, (.4, .4, .4), .5); g = s.plastic(H('#1a1b1d'), shine=.12, grain=.9)
    for i in range(3): y = .15 + i * .17; z = .62 - i * .25; s.box(st, (0, y, z), (.74, .024, .25), .004); s.box(g, (0, y + .0135, z), (.70, .004, .22), .0015)
    for x in (-.35, .35): s.pipe(st, [(x, .0, .76), (x, .17, .72), (x, .49, .12)], .019, 20); s.pipe(st, [(x, .0, .05), (x, .49, .05)], .019, 20); s.pipe(st, [(x, .17, .05), (x, .17, .70)], .014, 16)

MADE = {k: v for k, v in globals().items() if k in 'broken_bottle bat metal_bar knife chain chain_a chain_b club pool_cue pole mop road_sign cone plank chair_leg table_leg chair monitor skateboard umbrella shelf_bar garden_fork rake brick frying_pan golf_club pipe focus_mitt thai_pad boxing_glove rope_handle ring_floor ring_side ring_red ring_blue ring_white ring_steps'.split()}
for name in IDS:
    t = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True)
    try:
        if name in SCANNED: ob = SCANNED[name](); [setattr(p, 'use_smooth', True) for p in ob.data.polygons]
        elif name in MADE: s = Shop(TX); MADE[name](s); ob = s.join(name); bake(ob, OUT, name, SIZE * 2 if name in ('ring_floor', 'ring_side') else min(SIZE, 1024) if name in ('chain_a', 'chain_b', 'brick') and SIZE > 1024 and name != 'brick' else SIZE)
        lo, hi, _ = ub(ob); export(ob, os.path.join(OUT, name + '.fbx')); print('OK', name, len(ob.data.polygons), 'lo', [round(float(x), 3) for x in lo], 'hi', [round(float(x), 3) for x in hi], [m.name for m in ob.data.materials], f'{time.time() - t:.0f}s', flush=True)
    except Exception as e:
        import traceback; traceback.print_exc(); print('BAD', name, e, flush=True)
