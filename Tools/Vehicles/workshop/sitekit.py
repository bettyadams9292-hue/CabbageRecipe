"""Everything else that makes a building site (Leeko, 1 Jan 2027: "same workflow, design and directive for everything that makes up a real new build site"). Each is a function here, made with yard.py's tools and
worn by the same rules as the digger. Sizes are the trade's own: a mesh panel is 3.5 x 2.0, a pack of bricks about 1030 x 660 x 980, a welfare cabin 32 x 10 ft, an eight-yard skip 3.66 long."""
from yard import *
from plant_decals import uv
from site_art import uv as auv, mont
rg = np.random.default_rng(11); GREEN, CREAM, CORAL = 'PAINT:.018,.078,.056', 'PAINT:.78,.72,.60', 'PAINT:.70,.115,.055'; ORANGE, RED, WHITE, BLUE, GREY = 'POLY:.80,.16,.012', 'POLY:.50,.016,.014', 'POLY:.72,.72,.69', 'PAINT:.014,.072,.20', 'PAINT:.20,.21,.215'
PINE, OLDPINE, OAK = '.46,.30,.155', '.34,.235,.135', '.26,.155,.075'; W = lambda ax, c=PINE: f'WOOD{ax}:{c}'
def timber(Y, a, b, c=PINE, bev=.003):
    """a length of sawn wood between two corners, its grain running the long way"""
    d = np.abs(np.array(b, float) - np.array(a, float)); Y.box(a, b, W('XYZ'[int(np.argmax(d))], c), bev, seg=1, name='timber')
def chip(a, b, c, r, m):
    """a box with its edges taken off and nothing more: for when there are hundreds"""
    v = []; f = []
    for s in (1, -1):
        for ax in range(3): h = (a, b, c); u, w = (ax + 1) % 3, (ax + 2) % 3; n = len(v); [v.append(tuple(np.eye(3)[ax] * s * h[ax] + np.eye(3)[u] * p * (h[u] - r) + np.eye(3)[w] * q * (h[w] - r))) for p, q in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; f.append((n, n + 1, n + 2, n + 3) if s > 0 else (n + 3, n + 2, n + 1, n))
    V_ = np.array(v); mid = np.round(np.sign(V_)).astype(int); fi = np.arange(len(v)) // 4; ax_ = fi % 3
    for i in range(6):
        for j in range(i + 1, 6):
            if i % 3 == j % 3: continue
            e = [k for k in range(len(v)) if fi[k] == i and mid[k][j % 3] == (1 if j < 3 else -1)]; g = [k for k in range(len(v)) if fi[k] == j and mid[k][i % 3] == (1 if i < 3 else -1)]; o = 3 - i % 3 - j % 3; e.sort(key=lambda k: V_[k][o]); g.sort(key=lambda k: V_[k][o]); q = [e[0], e[1], g[1], g[0]]; nn = np.cross(V_[q[1]] - V_[q[0]], V_[q[2]] - V_[q[0]]); f.append(tuple(q) if nn @ V_[q].mean(0) > 0 else tuple(q[::-1]))
    if r > .0022:   # the corners themselves, where they're big enough to see
        for cs in [(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]: q = [k for k in range(len(v)) if tuple(mid[k]) == cs]; nn = np.cross(V_[q[1]] - V_[q[0]], V_[q[2]] - V_[q[0]]); f.append(tuple(q) if nn @ V_[q].mean(0) > 0 else tuple(q[::-1]))
    return M(V_, f, m)
def top(P, mat):
    """a sheet that's seen from above, whichever way its rows run"""
    m = sheet(P, mat); n = np.cross(P[1, 0] - P[0, 0], P[0, 1] - P[0, 0]); q = m.f[0]; n = np.cross(m.v[q[1]] - m.v[q[0]], m.v[q[2]] - m.v[q[0]]); return m if n[1] > 0 else m.flip()
def boxes(Y, L, mat, bev=.003, name='boxes'):
    """many boxes as one part: (centre, half sizes, turn about y)"""
    m = M()
    for c, h, t in L: m = m + block(*h, r=bev, m=mat).at(c, rot(1, t))
    Y.mesh(m, name, sharp=50, fix=False)
def letters(Y, t, at, right, up, h, font, mat, deep=.022, bev=.003, mid=True, track=1.0, res=5):
    """fret-cut lettering: each letter a solid of its own, stood off the board. Across is as you read it, standing in front"""
    at = (-at[0], *at[1:]); right = tuple(-q for q in right)
    c = bpy.data.curves.new('t', 'FONT'); c.body = t; c.font = bpy.data.fonts.load(font, check_existing=True); c.size = 1; c.align_x = 'CENTER' if mid else 'LEFT'; c.space_character = track; c.extrude = deep / h * .5 - bev / h; c.bevel_depth = bev / h; c.bevel_resolution = 1; c.offset = -bev / h; c.resolution_u = res; o = bpy.data.objects.new('t', c); me = bpy.data.meshes.new_from_object(o); n = len(me.vertices); co = np.zeros(n * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3) * h; r, u = V(*right), V(*up); w = np.cross(u, r); w = w / np.linalg.norm(w); v = V(*at) + co[:, :1] * r + co[:, 1:2] * u + (co[:, 2:] + deep / 2) * (-w if False else w); Y.mesh(M(v, [tuple(p.vertices) for p in me.polygons], mat), 'letters', sharp=35, weld=True); bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
FB, FM = mont(800), mont(600); FLIP = lambda q: q * [-1, 1, 1]   # from how it reads to how it stands
def print_(Y, c, right, up, w, h, box): Y.mesh(quad(c, -V(*right), up, w, h, 'POSTER', auv(box)), 'print', fix=False)
def sandbag(Y, c, yaw=0, k=1.0, mat='BAG:.34,.26,.15'):
    P = []
    for t in np.linspace(-1, 1, 11): q = (1 - abs(t) ** 3.2) ** .42; P.append([(.26 * t * k, .012 + (.062 + .058 * b_) * q * k + .004, .16 * a_ * (.72 + .28 * q) * k) for a_, b_ in sq(1, 1, .75, 18)])
    Y.mesh(loft(P, mat).at(c, rot(1, yaw)), 'sandbag', sub=1)
# ------------------------------------------------------------------------------------------------------------------ fencing and barriers
def foot(Y, x, z=0, mat='RUBBER:.030,.029,.028'):
    """the recycled rubber block a mesh panel stands in"""
    p = fillet([(-.36, 0), (.36, 0), (.36, .045), (.27, .125), (-.27, .125), (-.36, .045)], .018, 3); Y.plate(p, x - .115, x + .115, mat, .012, 'zy', seg=2, name='foot'); [Y.turn([(0, .030), (.001, .022), (.0015, 0)], (x + d, .1255, z + e), (0, 1, 0), 'MESHY', 14) for d in (-.045, .045) for e in (-.13, 0, .13)]
def mesh_panel(Y, x0=-1.75, x1=1.75, clips=True, feet=True, net=None):
    r = .0195; Y.bend([(x0 + r, .10, 0), (x0 + r, 2.0, 0), (x1 - r, 2.0, 0), (x1 - r, .10, 0)], r, .07, 'GALV', 12, 'fence frame'); Y.tube([(x0 + r, .22, 0), (x1 - r, .22, 0)], .0135, 'GALV', 10); m = M(); n = int((x1 - x0 - .1) / .1)
    for i in range(n + 1): x = x0 + .05 + (x1 - x0 - .1) * i / n; m = m + tubeq([(x, .215, .004), (x, .60, .004), (x, .625, .018), (x, .65, .004), (x, 1.50, .004), (x, 1.525, .018), (x, 1.55, .004), (x, 1.99, .004)], .0017, 4, 'GALV', up=(1, 0, 0))
    for y in np.r_[np.arange(.30, 1.95, .235)]: m = m + tubeq([(x0 + .03, y, .0015), (x1 - .03, y, .0015)], .0017, 4, 'GALV')
    Y.mesh(m, 'fence wire', sharp=80, fix=False)
    if feet: foot(Y, x0 + r); 
    if clips: [(Y.box((x0 - .034, y - .020, -.030), (x0 + .050, y + .020, .030), 'GALV', .006), Y.bolts([(x0 + .005, y, .030)], (0, 0, 1), .007)) for y in (.55, 1.62)]
    if net:   # debris netting, tied on and pulled by the wind
        P = np.array([[(x, y, .022 + .018 * math.sin(x * 2.6 + 1.3) * math.sin((y - .2) * 1.75) + .006 * math.sin(x * 13 + y * 5)) for x in np.linspace(x0 + .04, x1 - .04, 26)] for y in np.linspace(.20, 1.97, 14)]); Y.mesh(sheet(P, net) + sheet(P - [0, 0, .003], net).flip(), 'netting', fix=False, sharp=80); [Y.mesh(tubeq([(x, y, -.022), (x, y + .012, .030), (x + .02, y + .012, .030)], .0022, 5, 'PLASTIC'), 'tie') for x in np.linspace(x0 + .06, x1 - .06, 8) for y in (1.985,)]
def heras(Y): mesh_panel(Y)
def heras_sign(Y): mesh_panel(Y); Y.plate(box2(-.30, 1.15, .30, 1.45, .012), .018, .0215, 'POLY:.75,.75,.72', .001, 'xy'); Y.decal((0, 1.30, .0222), (1, 0, 0), (0, 1, 0), .59, .295, uv('danger')); [Y.mesh(tubeq([(x, y, -.005), (x + .01, y + .006, .024), (x + .02, y, -.005)], .002, 5, 'PLASTIC'), 'tie') for x in (-.28, .26) for y in (1.17, 1.43)]
def heras_net(Y): mesh_panel(Y, net='NET:.016,.070,.036')
def heras_gate(Y):
    """a pair of panels hung as gates, one standing a bit open, on wheels, chain through the middle"""
    for s in (1, -1): mesh_panel(Y, *( (.02, 2.5) if s > 0 else (-2.5, -.02)), clips=False, feet=False); foot(Y, s * 2.52); [Y.box((s * 2.47 - .03, y - .03, -.032), (s * 2.47 + .05, y + .03, .032), 'GALV', .008) for y in (.45, 1.75)]; x = s * .28; Y.turn([(-.022, 0), (-.022, .030), (-.030, .060), (-.026, .098), (-.012, .105), (.012, .105), (.026, .098), (.030, .060), (.022, .030), (.022, 0)], (x, .105, 0), (0, 0, 1), 'RUBBER', 28); Y.plate(fillet([(-.03, .09), (.03, .09), (.03, .25), (-.03, .25)], .01), .030, .036, 'GALV', .002, 'xy', move=lambda q, x=x: q + [x, 0, 0]); Y.pin((x, .105, -.04), (x, .105, .04), .008)
    for i in range(13): a = i / 12; p = V(-.07 + .14 * a, 1.10 - .10 * math.sin(a * math.pi), .03); Y.mesh(tubeq([p + V(*q) for q in ([(.016 * math.cos(t), .010 * math.sin(t), 0) if i % 2 else (.016 * math.cos(t), 0, .010 * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 11)])], .0032, 5, 'GALV'), 'chain')
    Y.box((-.025, .955, .018), (.025, 1.005, .042), 'CAST:.35,.22,.04', .006); Y.plate(box2(.75, 1.05, 1.75, 1.55, .012), .018, .0215, 'POLY:.75,.75,.72', .001, 'xy'); Y.decal((1.25, 1.30, .0222), (1, 0, 0), (0, 1, 0), .98, .49, uv('deliver'))
def barrier(Y):
    """the orange plastic barrier that goes round a hole in the road"""
    o = fillet([(-.98, .16), (.98, .16), (1.0, .20), (1.0, .96), (.94, 1.02), (-.94, 1.02), (-1.0, .96), (-1.0, .20)], .03, 4); holes = [box2(x0, y0, x1, y1, .035, 4) for y0, y1 in ((.26, .40), (.66, .76)) for x0, x1 in ((-.88, -.33), (-.27, .27), (.33, .88))]; Y.plate(o, -.022, .022, ORANGE, .010, 'xy', holes=holes, seg=3, name='barrier'); Y.plate(box2(-.95, .97, .95, 1.005, .012), -.030, .030, ORANGE, .008, 'xy', seg=3)
    for s in (1, -1):
        for y0, y1, n in ((.44, .62, 10), (.80, .935, 10)):
            for i in range(n): a, b = -.95 + 1.9 * i / n, -.95 + 1.9 * (i + 1) / n; Y.plate([(a, y0), (b, y0), (b, y1), (a, y1)], s * .0215, s * .0232, 'REFLECT:.62,.018,.014' if i % 2 else 'REFLECT:.78,.78,.76', .0004, 'xy')
    for x in (-.72, .72): Y.plate(fillet([(-.28, 0), (.28, 0), (.28, .03), (.05, .09), (.035, .20), (-.035, .20), (-.05, .09), (-.28, .03)], .012, 3), x - .035, x + .035, 'RUBBER:.05,.05,.05', .010, 'zy', seg=3, name='barrier foot')
    for s in (1, -1): Y.turn([(-.03, .012), (-.03, .024), (.03, .024), (.03, .012), (-.03, .012)], (s * 1.022, .86 if s > 0 else .80, 0), (0, 1, 0), ORANGE, 16); Y.turn([(-.03, .012), (-.03, .024), (.03, .024), (.03, .012), (-.03, .012)], (s * 1.022, .34 if s > 0 else .28, 0), (0, 1, 0), ORANGE, 16)
def waterwall(Y, mat=RED):
    """a water-filled block, two metres of it"""
    e = []
    for y, w in ((0, .235), (.03, .245), (.20, .245), (.27, .17), (.34, .145), (.74, .115), (.79, .105)): e.append((y, w))
    L = 1.0; P = [[(x * (1 - .012 * (y > .7)), y, z) for x, z in sq(L - .01, w, .10, 40)] for y, w in e]; Y.mesh(loft(P, mat), 'water barrier', sub=1)
    for s in (1, -1): [Y.plate(box2(x - .13, .36, x + .13, .70, .05), s * .10, s * .139, mat, .010, 'xy', seg=3) for x in (-.62, 0, .62)]; [Y.plate(box2(x - .16, .008, x + .16, .11, .03), s * .20, s * .2475, 'MESHY', .004, 'xy') for x in (-.5, .5)]
    for x in (-.45, .45): Y.turn([(0, 0), (0, .048), (.012, .050), (.020, .044), (.020, 0)], (x, .785, 0), (0, 1, 0), 'PLASTIC', 24)
    Y.turn([(0, 0), (0, .024), (.018, .024), (.018, 0)], (.85, .06, .244), (0, 0, 1), 'PLASTIC', 18)
def waterwall_w(Y): waterwall(Y, WHITE)
def cone(Y, tip=False):
    Y_ = Y.mesh; R = rot(0, 84) if tip else np.eye(3); k = V(0, .20, 0) if tip else V(0, 0, 0); put = lambda m, **a: Y.mesh(m.at(k, R), 'cone', **a); b = lathe([(0, .0), (.0, .05), (.030, .05)], 8, 1, 'RUBBER'); base = fillet([(-.21, -.21), (.21, -.21), (.21, .21), (-.21, .21)], .05, 4)
    Y.plate(base, 0, .035, 'RUBBER:.034,.033,.032', .010, 'xz', seg=3, name='cone base', move=lambda q: q @ R.T + k); put(lathe([(.030, .165), (.040, .150), (.055, .142), (.20, .118), (.205, .1165), (.33, .0955), (.335, .0945), (.46, .0735), (.465, .0725), (.735, .029), (.752, .024), (.755, .016), (.745, .0)], 40, 1, ORANGE), sharp=50); [put(lathe([(a, ra + .0016), (b_, rb + .0016)], 40, 1, 'REFLECT:.80,.80,.78')) for a, ra, b_, rb in ((.22, .1146, .44, .0770),)]; put(lathe([(.50, .0690), (.56, .0592)], 40, 1, 'REFLECT:.80,.80,.78'))
def cone_down(Y): cone(Y, True)
def hoarding(Y, art=None, text=True):
    """7.32 m of painted board on posts and rails, kicker and capping, printed the whole way along; braced behind"""
    L = 3.66
    for i in range(7): x = -L + .05 + (2 * L - .1) * i / 6; timber(Y, (x - .05, 0, -.20), (x + .05, 2.42, -.10), OLDPINE); (timber(Y, (x - .05, 0, -1.22), (x + .05, .5, -1.12), OLDPINE), Y.mesh(sweep([(x, .42, -1.16), (x, 1.75, -.16)], [(-.047, -.022), (.047, -.022), (.047, .022), (-.047, .022)], W('Y', OLDPINE), up=(0, 0, 1)), 'brace', sharp=40), Y.box((x - .30, 0, -1.42), (x + .30, .40, -1.06), 'CONCRETE:.36,.355,.34', .015)) if i % 2 == 0 else None
    for y in (.28, 1.15, 2.15): timber(Y, (-L, y, -.10), (L, y + .10, -.055), OLDPINE)
    for i in range(6): a = -L + 1.22 * i; Y.plate([(a + .0015, .22), (a + 1.2185, .22), (a + 1.2185, 2.44), (a + .0015, 2.44)], -.055, -.037, GREEN, .0015, 'xy', name='board'); Y.bolts([(a + dx, y, -.037) for dx in (.05, .61, 1.17) for y in (.33, 1.20, 2.20)], (0, 0, 1), .0042, 'METAL', .0015)
    timber(Y, (-L, .0, -.055), (L, .225, -.022), '.30,.20,.11'); Y.box((-L, .0, -.0225), (L, .222, -.0195), GREEN, .001); Y.plate([(-.135, 2.44), (.020, 2.44), (.020, 2.452), (-.135, 2.478)], -L, L, GREEN, .004, 'zy', name='capping')
    if art: print_(Y, (0, 1.33, -.0358), (1, 0, 0), (0, 1, 0), 7.30, 2.20, art)
def hoard_a(Y): hoarding(Y, 'hoarda')
def hoard_b(Y): hoarding(Y, 'hoardb')
# ------------------------------------------------------------------------------------------------------------------ signs, made as signs are
def spot(Y, c, aim, mat='DARK'): c, aim = V(*c), V(*aim); w = (aim - c) / np.linalg.norm(aim - c); Y.turn([(-.07, 0), (-.07, .030), (-.05, .042), (.0, .046), (.03, .050), (.03, .044), (.018, .040)], c, w, mat, 24); Y.turn([(.019, .041), (.021, .02), (.021, 0)], c, w, 'HEAD', 24); Y.bend([(c[0] - .055, c[1], c[2]), (c[0] - .055, c[1] - .09, c[2]), (c[0] + .055, c[1] - .09, c[2]), (c[0] + .055, c[1], c[2])], .005, .02, mat, 8); Y.tube([(c[0], c[1] - .09, c[2]), (c[0], max(0, c[1] - .30), c[2])], .009, mat)
def monolith(Y):
    """the way in: a clad oak frame with a painted panel let into it, the name cut out of acrylic and stood off it, the mark in three layers, lights at its foot, planting round it"""
    w, h = 1.75, 2.75
    for s in (1, -1): timber(Y, (s * w - .10, 0, -.10), (s * w + .10, h + .12, .10), OAK, .010); Y.plate([(s * w - .12, -.12), (s * w + .12, -.12), (s * w + .12, .12), (s * w - .12, .12)], h + .12, h + .14, 'METAL:.10,.10,.10', .004, 'xz'); Y.mesh(loft([[(s * w + a * .07, y, b * .07) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for y in (h + .14, h + .17)] , 'METAL:.10,.10,.10'), 'cap') if False else None
    for k in range(5): y0 = .28 + .125 * k; timber(Y, (-w + .10, y0, -.045), (w - .10, y0 + .117, .035), OAK, .006)
    Y.plate([(-w + .10, .925), (w - .10, .925), (w - .10, h), (-w + .10, h)], -.03, .03, GREEN, .004, 'xy', name='panel'); Y.plate([(-w + .10, .925), (w - .10, .925), (w - .10, h), (-w + .10, h)], .028, .034, GREEN, .002, 'xy', holes=[[(-w + .135, .96), (w - .135, .96), (w - .135, h - .035), (-w + .135, h - .035)]]); Y.plate([(-w - .02, h - .0), (w + .02, h - .0), (w + .02, h + .05), (-w - .02, h + .05)], -.09, .09, W('X', OAK), .008, 'xy')
    g = lambda x, y, s, z: (Y.plate([(x + s * (.64 + .34 * math.cos(a)), y + s * (.36 + .34 * math.sin(a))) for a in np.linspace(0, math.pi, 30)], z, z + .014, CORAL, .002, 'xy', name='sun', move=FLIP), Y.plate([(x, y), (x + s * .60, y), (x + s * .60, y + s * .36), (x + s * .30, y + s * .68), (x, y + s * .36)], z + .014, z + .034, CREAM, .003, 'xy', holes=[[(x + s * .22, y + s * .005), (x + s * .38, y + s * .005), (x + s * .38, y + s * .30), (x + s * .22, y + s * .30)]], name='gable', move=FLIP), Y.plate([(x + s * .52, y), (x + s * 1.08, y), (x + s * 1.08, y + s * .28), (x + s * .80, y + s * .54), (x + s * .52, y + s * .28)], z + .024, z + .044, CREAM, .003, 'xy', holes=[[(x + s * .74, y + s * .12), (x + s * .86, y + s * .12), (x + s * .86, y + s * .24), (x + s * .74, y + s * .24)]], name='gable', move=FLIP))
    fx, fy = np.linspace(-w + .136, w - .136, 22), np.linspace(.962, h - .036, 13); m = sheet(np.array([[(x, y, .0315) for x in fx] for y in fy]), GREEN); q = m.f[0]; m = m if np.cross(m.v[q[1]] - m.v[q[0]], m.v[q[2]] - m.v[q[0]])[2] > 0 else m.flip(); Y.mesh(m, 'panel face', fix=False)   # (many points, so the light baked into it isn't just what its four corners see)
    g(-1.42, 2.02, .62, .034); letters(Y, 'Belter Homes', (.22, 2.10, .034), (1, 0, 0), (0, 1, 0), .40, FB, CREAM, .026, .003); letters(Y, "Keelman's Reach", (0, 1.46, .034), (1, 0, 0), (0, 1, 0), .345, FB, CORAL, .030, .0035); letters(Y, '2, 3 and 4 bedroom homes by the water', (0, 1.19, .034), (1, 0, 0), (0, 1, 0), .135, FM, CREAM, .010, .001); Y.plate(box2(-1.45, 1.355, 1.45, 1.366, 0), .034, .040, CREAM, .001, 'xy')
    Y.plate(box2(-w - .35, -.75, w + .35, .95, .10), 0, .16, 'CONCRETE:.34,.33,.31', .012, 'xz', holes=[box2(-w - .22, -.62, w + .22, .82, .06)], name='planter'); n = 30; P = np.array([[(x, .10 + .03 * math.sin(x * 9 + z * 7) + .02 * rg.random(), z) for x in np.linspace(-w - .22, w + .22, n)] for z in np.linspace(-.62, .82, 10)]); Y.mesh(top(P, 'SOIL:.060,.040,.026'), 'bed', fix=False, sharp=80); [spot(Y, (x, .36, .72), (x * .8, 1.9, .03)) for x in (-1.0, 0, 1.0)]
def post_sign(Y, box, w, h, y, twin=True, print__=False):
    """a composite panel in a folded edge, on channels, clipped to galvanised posts"""
    for x in ((-w * .32, w * .32) if twin else (0,)): Y.turn([(0, 0), (0, .038), (y + h / 2 + .08, .038), (y + h / 2 + .084, .040), (y + h / 2 + .10, .036), (y + h / 2 + .104, 0)], (x, 0, -.055), (0, 1, 0), 'GALV', 24); [(Y.box((x - .060, yy - .018, -.100), (x + .060, yy + .018, -.092), 'GALV', .002), Y.bolts([(x + s * .050, yy, -.100) for s in (1, -1)], (0, 0, -1), .007)) for yy in (y - h * .28, y + h * .28)]; Y.box((x - .16, 0, -.215), (x + .16, .05, .105), 'CONCRETE:.33,.32,.30', .012)
    for yy in (y - h * .28, y + h * .28): Y.plate([(yy - .022, -.018), (yy + .022, -.018), (yy + .022, -.002), (yy - .022, -.002)], -w / 2 + .03, w / 2 - .03, 'GALV', .002, 'zy', move=lambda q: q[:, [0, 2, 1]])
    Y.plate(box2(-w / 2, y - h / 2, w / 2, y + h / 2, .022), -.003, .003, 'PAINT:.55,.55,.54', .0012, 'xy', name='sign'); (print_ if print__ else lambda Y, *a: Y.decal(*a[:-1], uv(a[-1])))(Y, (0, y, .0040), (1, 0, 0), (0, 1, 0), w - .004, h - .004, box)
def safety(Y): post_sign(Y, 'safety', 1.55, 1.55, 1.45, print__=True)
def sign_deliver(Y): post_sign(Y, 'deliver', 1.0, .5, 1.45, print__=True)
def sign_heid(Y): post_sign(Y, 'heid', .9, .45, 1.35, False, True)
def sign_walk(Y): post_sign(Y, 'walk', .9, .45, 1.35, False, True)
def sign_ten(Y): post_sign(Y, 'ten', .60, .60, 1.75, False, True)
def salesboard(Y):
    """the big one: the picture of what it'll be like, and the plan of where you'd live"""
    for x in (-2.45, 0, 2.45): timber(Y, (x - .07, 0, -.17), (x + .07, 3.72, -.03), OLDPINE, .005); Y.mesh(sweep([(x, .1, -1.35), (x, 2.3, -.12)], [(-.045, -.025), (.045, -.025), (.045, .025), (-.045, .025)], W('Y', OLDPINE), up=(0, 0, 1)), 'brace', sharp=40)
    for y in (1.0, 1.9, 3.2): timber(Y, (-2.6, y, -.03), (2.6, y + .10, .012), OLDPINE)
    for x in (-1.30, 1.30): Y.plate(box2(x - 1.28, .80, x + 1.28, 2.51, .012), .012, .020, 'PAINT:.6,.6,.58', .002, 'xy')
    print_(Y, (1.30, 1.655, .0210), (1, 0, 0), (0, 1, 0), 2.55, 1.70, 'sales'); print_(Y, (-1.30, 1.655, .0210), (1, 0, 0), (0, 1, 0), 2.55, 1.70, 'plan'); Y.plate(box2(-2.58, 2.54, 2.58, 3.62, .012), .012, .055, GREEN, .004, 'xy'); letters(Y, 'Belter Homes', (.42, 3.06, .055), (1, 0, 0), (0, 1, 0), .56, FB, CREAM, .030, .0035); letters(Y, 'Show home open Thursday to Monday, 10 to 5', (0, 2.70, .055), (1, 0, 0), (0, 1, 0), .165, FM, CORAL, .010, .001)
    x, y, s, z = -2.30, 2.96, .60, .055; Y.plate([(x + s * (.64 + .34 * math.cos(a)), y + s * (.36 + .34 * math.sin(a))) for a in np.linspace(0, math.pi, 26)], z, z + .012, CORAL, .002, 'xy', move=FLIP); Y.plate([(x, y), (x + s * .60, y), (x + s * .60, y + s * .36), (x + s * .30, y + s * .68), (x, y + s * .36)], z + .012, z + .030, CREAM, .003, 'xy', move=FLIP); Y.plate([(x + s * .52, y), (x + s * 1.08, y), (x + s * 1.08, y + s * .28), (x + s * .80, y + s * .54), (x + s * .52, y + s * .28)], z + .018, z + .038, CREAM, .003, 'xy', move=FLIP); Y.plate([(-.06, 3.62), (.10, 3.62), (.10, 3.635), (-.06, 3.655)], -2.62, 2.62, 'METAL:.12,.12,.12', .003, 'zy')
def flag(Y, col=GREEN, mark='flaga', ph=0):
    """a feather of cloth on a tall pole, slack in a light wind"""
    Y.turn([(0, 0), (0, .060), (.5, .058), (.52, .040), (.53, .036), (6.15, .024), (6.16, .034), (6.20, .034), (6.23, .018), (6.235, 0)], (0, 0, 0), (0, 1, 0), 'PAINT:.66,.66,.65', 24); Y.turn([(0, 0), (0, .24), (.03, .24), (.05, .20), (.07, .07), (.07, 0)], (0, 0, 0), (0, 1, 0), 'CAST', 32); nu, nv = 22, 34; P = np.zeros((nv, nu, 3)); U_ = np.zeros((nv, nu, 2)); u0, v0, u1, v1 = uv(mark)
    for j in range(nv):
        for i in range(nu): u, v = i / (nu - 1), j / (nv - 1); P[j, i] = (.045 + 1.00 * u * (.93 + .05 * math.sin(v * 5 + ph)), 3.55 + 2.50 * v - .16 * u * u * (1 - .4 * v), (.10 * math.sin(u * 5.2 + v * 2.3 + ph) + .045 * math.sin(u * 11 - v * 4.1 + ph)) * (.15 + u)); U_[j, i] = (u0 + (u1 - u0) * u, v0 + (v1 - v0) * v)
    m = sheet(P, 'DECAL', U_.reshape(-1, 2)); Y.mesh(m, 'flag', fix=False, sharp=180); [Y.turn([(-.01, .020), (-.01, .032), (.01, .032), (.01, .020), (-.01, .020)], (0, y, 0), (0, 1, 0), 'PLASTIC', 16) for y in (3.60, 4.8, 6.0)]
def flag2(Y): flag(Y, CORAL, 'flagb', 1.7)
def plotpost(Y, mark='sold'):
    """the number at the front of a plot"""
    timber(Y, (-.045, 0, -.045), (.045, 1.30, .045), '.55,.52,.45', .006); Y.plate(box2(-.23, .80, .23, 1.26, .03), .045, .055, 'PAINT:.6,.6,.58', .002, 'xy'); Y.decal((0, 1.03, .0562), (1, 0, 0), (0, 1, 0), .45, .45, uv(mark)); Y.bolts([(x, y, .055) for x in (-.19, .19) for y in (.84, 1.22)], (0, 0, 1), .005); Y.plate([(-.055, -.055), (.055, -.055), (.055, .055), (-.055, .055)], 1.30, 1.315, 'PAINT:.55,.52,.45', .004, 'xz')
def plotsale(Y): plotpost(Y, 'sale')
def shoring(Y):
    """a hole in the road, held open: trench sheets driven down both sides and standing proud, walings and screw struts across, a ladder out of it, the old road broken up round it"""
    L, w = 1.9, .62
    for s in (1, -1):
        pr = []; n = 11; st = 2 * L / n
        for i in range(n): x = -L + st * i; pr += [(x, 0), (x + st * .30, 0), (x + st * .42, .055), (x + st * .80, .055), (x + st * .92, 0)]
        pr.append((L, 0)); o = pr + [(x, z + .009) for x, z in pr[::-1]]
        for i in range(n): a, b = i * 5, min(i * 5 + 6, len(pr)); q = pr[a:b]; h = .92 + .07 * rg.random() * (1 if i % 3 else 2); Y.plate([(x, s * (w + z)) for x, z in q] + [(x, s * (w + z + .009)) for x, z in q[::-1]], -.02, h, 'TRACK:.11,.075,.05', .002, 'xz', name='trench sheet')
        Y.box((-L + .05, .58, s * (w - .09)), (L - .05, .70, s * w), 'PAINT:.34,.035,.02', .008)
    for s in (1, -1): [Y.plate(box2(-w + .004 + .248 * i, -.02, -w + .242 + .248 * i, .80 + .10 * rg.random(), .008), s * (L - .035), s * (L - .012), 'TRACK:.11,.075,.05', .003, 'zy', move=lambda q: q, name='end sheet') for i in range(5)]; Y.box((s * (L - .09) - .04, .40, -w + .01), (s * (L - .09) + .04, .50, w - .01), 'WOODY:.30,.20,.11' if False else 'PAINT:.34,.035,.02', .008)
    for x in (-1.45, 0, 1.45): Y.pin((x, .64, -w + .09), (x, .64, w - .09), .026, 'GALV'); Y.pin((x, .64, -.16), (x, .64, .20), .038, 'PAINT:.34,.035,.02'); [Y.plate(box2(x - .07, .57, x + .07, .71, .01), s * (w - .105), s * (w - .09), 'GALV', .003, 'xy') for s in (1, -1)]
    Y.box((-L, .0, -w), (L, .014, w), 'MESHY', 0); [Y.mesh(top(np.array([[(x, .012 + .10 * (abs(z) / w) ** 3 * 1.6 + .03 * rg.random(), z) for z in np.linspace(-w, w, 9)] for x in np.linspace(-L, L, 24)]), 'SOIL:.022,.016,.012'), 'bottom', fix=False, sharp=180)]; Y.turn([(-L + .05, .085), (L - .05, .085)], (0, .09, .06), (1, 0, 0), 'POLY:.62,.42,.02', 28, 'gas main')
    for z in (-.20, .20): Y.tube([(L - .42, .05, z), (L + .06, 1.55, z)], .019, 'METAL:.55,.56,.57', 14)
    for k in range(1, 6): t = k / 6; Y.tube([(L - .42 + .48 * t, .05 + 1.5 * t, -.2), (L - .42 + .48 * t, .05 + 1.5 * t, .2)], .013, 'METAL:.55,.56,.57', 10)
    m = M()
    for _ in range(46): s = rg.choice((1, -1)); k = rg.uniform(.06, .24); m = m + chip(k, k * .32, k * .8, .02, 'GRIP:.060,.060,.062' if rg.random() < .7 else 'STONE:.27,.23,.18').at((rg.uniform(-L - .2, L + .2), k * .13 + .01, s * (w + .16 + abs(rg.normal()) * .34)), rot(1, rg.uniform(0, 180)) @ rot(0, rg.uniform(-22, 22)))
    Y.mesh(m, 'broken road', sharp=40)
STONEY = 'CONCRETE:.30,.265,.205'
def pillar(Y, name='Otter Bank', line='Private road'):
    """a dressed stone gate pillar: a base, courses with their joints raked, a cap with a ball on it, the road's name cast in iron and let in"""
    o = lambda w: fillet([(-w, -w), (w, -w), (w, w), (-w, w)], .012, 3); Y.plate(o(.40), -.3, .16, STONEY, .014, 'xz', name='base'); y = .16
    for i, h in enumerate((.30, .27, .30, .27, .30, .27)): Y.plate(o(.325 if i % 2 else .318), y + .006, y + h, STONEY, .012, 'xz', name='course'); Y.plate(o(.300), y - .004, y + .010, 'CONCRETE:.20,.19,.17', .001, 'xz', name='joint'); y += h
    Y.plate(o(.39), y, y + .09, STONEY, .020, 'xz', name='cap'); Y.plate(o(.30), y + .09, y + .15, STONEY, .015, 'xz'); Y.turn([(0, 0), (0, .10), (.03, .105), (.06, .075)] + [(.06 + .15 * (1 - math.cos(a)), .15 * math.sin(a) + 1e-4) for a in np.linspace(.35, math.pi, 22)], (0, y + .15, 0), (0, 1, 0), STONEY, 32, 'ball')
    Y.plate(box2(-.27, 1.15, .27, 1.45, .02), .318, .336, 'DARK:.012,.013,.014', .004, 'xy', holes=[]); Y.plate(box2(-.255, 1.165, .255, 1.435, .015), .334, .340, 'GOLDY:.42,.30,.09' if False else 'PAINT:.42,.30,.09', .002, 'xy', holes=[box2(-.247, 1.173, .247, 1.427, .012)]); letters(Y, name, (0, 1.325, .336), (1, 0, 0), (0, 1, 0), .088, FB, 'PAINT:.42,.30,.09', .006, .001); letters(Y, line, (0, 1.225, .336), (1, 0, 0), (0, 1, 0), .052, FM, CREAM, .004, .0006)
def cross(Y):
    """the cross on the green: three worn steps, a shaft that tapers, a head carved like a wheel"""
    for i, (w, h) in enumerate(((1.15, .20), (.82, .20), (.52, .20))): Y.plate(fillet([(w * math.cos(a), w * math.sin(a)) for a in np.arange(8) * math.pi / 4 + math.pi / 8], .03, 3), i * .20 - (.25 if i == 0 else 0), (i + 1) * .20, STONEY, .025, 'xz', seg=3, name='step')
    Y.plate(box2(-.24, -.24, .24, .24, .03), .60, .98, STONEY, .03, 'xz'); Y.mesh(loft([[(a, y, b) for a, b in sq(w, w, .35, 24)] for y, w in ((.96, .15), (1.0, .145), (2.9, .105), (2.98, .12), (3.04, .12))], STONEY), 'shaft', sharp=50); c = (0, 3.36); arm = []
    for k in range(4): a = k * math.pi / 2; R = np.array([[math.cos(a), -math.sin(a)], [math.sin(a), math.cos(a)]]); arm += [tuple(R @ q) for q in ((.075, .10), (.10, .33), (-.10, .33), (-.075, .10))]
    Y.plate([(x, y + c[1]) for x, y in arm], -.065, .065, STONEY, .018, 'xy', seg=3, name='head'); Y.plate([(x, y + c[1]) for x, y in circle(0, 0, .245, 40)], -.040, .040, STONEY, .012, 'xy', holes=[[(x, y + c[1]) for x, y in circle(0, 0, .185, 36)]]); Y.plate([(x, y + c[1]) for x, y in circle(0, 0, .07, 24)], -.085, .085, STONEY, .015, 'xy')
def ewe(Y, x, y, s, z, k=1):
    """a sheep, cut out in layers, looking rather pleased"""
    e = lambda cx, cy, rx, ry, n=30, a=0: [(x + k * s * (cx + rx * math.cos(t) * math.cos(a) - ry * math.sin(t) * math.sin(a)), y + s * (cy + rx * math.cos(t) * math.sin(a) + ry * math.sin(t) * math.cos(a))) for t in np.arange(n) * 2 * math.pi / n]; f = (lambda q: q) if k > 0 else (lambda q: q)
    for lx in (-.26, -.14, .12, .24): Y.plate(e(lx, -.34, .032, .17, 16), z, z + .006, 'PAINT:.02,.02,.021', .0015, 'xy', name='leg')
    w = [(x + k * s * (.40 + .035 * math.cos(9 * t)) * math.cos(t), y + s * (.27 + .03 * math.cos(9 * t)) * math.sin(t)) for t in np.arange(90) * 2 * math.pi / 90]; Y.plate(w, z + .002, z + .014, CREAM, .004, 'xy', name='fleece'); Y.plate(e(.43, .17, .135, .095, 26, -.45), z + .010, z + .020, 'PAINT:.02,.02,.021', .003, 'xy', name='face'); Y.plate(e(.31, .24, .085, .030, 18, .35), z + .018, z + .024, 'PAINT:.02,.02,.021', .002, 'xy', name='ear'); Y.plate(e(.43, .20, .018, .018, 14), z + .0195, z + .022, CREAM, .0006, 'xy', name='eye'); [Y.plate(e(a, b, .055, .045, 18), z + .012, z + .017, 'PAINT:.50,.47,.38', .002, 'xy', name='curl') for a, b in ((-.20, .06), (-.05, .12), (.10, .05), (-.12, -.08), (.05, -.09))]
RUBY = 'PAINT:.105,.014,.018'
def pub_board(Y):
    """The Canny Ewe's name along its front: a painted board in a moulding, gilt letters stood off it, two brass swan necks over"""
    w, h = 1.30, .235; Y.plate(box2(-w, -h, w, h, .01), 0, .035, RUBY, .004, 'xy', name='board'); Y.plate(box2(-w - .05, -h - .05, w + .05, h + .05, .012), .0, .055, 'PAINT:.03,.03,.031', .012, 'xy', seg=3, holes=[box2(-w, -h, w, h, .01)], name='moulding'); letters(Y, 'The Canny Ewe', (.0, .01, .035), (1, 0, 0), (0, 1, 0), .29, FB, 'PAINT:.50,.36,.10', .018, .003)
    for x in (-.85, .85): Y.mesh(tubeq(smoothline([(x, h + .05, .03), (x, h + .24, .08), (x, h + .30, .28), (x, h + .20, .42)], 18), .011, 10, 'BRASS:.45,.30,.09' if False else 'METAL:.45,.30,.09'), 'neck'); Y.turn([(0, .0), (0, .022), (.03, .03), (.09, .075), (.10, .078), (.085, .07), (.03, .024)], (x, h + .23, .41), (0, -1, -.25), 'METAL:.45,.30,.09', 28, 'shade'); Y.turn([(.03, 0), (.03, .03), (.07, .03), (.085, .0)], (x, h + .23, .41), (0, -1, -.25), 'HEAD', 16)
def inn_sign(Y):
    """a swinging sign on an oak post: the ewe on a green hill, both sides"""
    timber(Y, (-.09, -.2, -.09), (.09, 3.95, .09), OAK, .012); Y.plate(box2(-.13, -.13, .13, .13, .02), 3.95, 4.02, 'METAL:.10,.10,.10', .01, 'xz'); Y.plate(box2(-.16, -.16, .16, .16, .02), -.1, .30, STONEY, .02, 'xz'); Y.pin((.05, 3.72, 0), (1.25, 3.72, 0), .020, 'METAL:.03,.03,.032'); Y.mesh(tubeq(smoothline([(.09, 3.05, 0), (.34, 3.18, 0), (.52, 3.45, 0), (.60, 3.70, 0)], 20), .013, 10, 'METAL:.03,.03,.032'), 'scroll'); Y.turn([(0, 0), (0, .03), (.03, .035), (.06, .02), (.07, 0)], (1.25, 3.72, 0), (1, 0, 0), 'METAL:.50,.36,.10', 18)
    cx, y0, y1, w = .72, 2.28, 3.52, .44; [Y.pin((cx + s * .30, y1 + .03, 0), (cx + s * .30, 3.71, 0), .007, 'METAL:.03,.03,.032') for s in (1, -1)]; o = [(cx - w, y0), (cx + w, y0), (cx + w, y1 - .12)] + [(cx + w * math.cos(a), y1 - .12 + .16 * math.sin(a)) for a in np.linspace(.15, math.pi - .15, 14)] + [(cx - w, y1 - .12)]; Y.plate(o, -.028, .028, 'PAINT:.03,.03,.031', .010, 'xy', seg=3, name='frame')
    for s in (1, -1):
        mv = (lambda q: q) if s > 0 else (lambda q: np.c_[2 * cx - q[:, 0], q[:, 1], -q[:, 2]]); n0 = len(Y.col.objects) if hasattr(Y, 'col') else 0
        old = Y.plate
        def plate(out, a0, a1, mat='PAINT', bev=.004, plane='zy', holes=(), seg=2, name='plate', move=None): return old(out, a0, a1, mat, bev, plane, holes, seg, name, (lambda q: mv(move(q))) if move else mv)
        Y.plate = plate; Y.plate([(cx + (x - cx) * .92, y0 + .05 + (y - y0) * .925) for x, y in o], .028, .033, 'PAINT:.20,.36,.44', .001, 'xy', name='sky'); Y.plate([(cx - .40, y0 + .36)] + [(cx - .40 + .80 * t, y0 + .44 + .10 * math.sin(t * math.pi)) for t in np.linspace(0, 1, 16)] + [(cx + .40, y0 + .36)], .031, .036, 'PAINT:.10,.20,.045', .0008, 'xy', name='hill'); Y.plate(box2(cx - .40, y0 + .055, cx + .40, y0 + .37, .01), .033, .037, RUBY, .001, 'xy', name='panel'); ewe(Y, cx - .03, y0 + .74, .56, .035); Y.plate = old
        for t, yy, hh in (('The Canny', y0 + .285, .135), ('Ewe', y0 + .135, .165)): letters(Y, t, (-cx, yy, s * .037), (s, 0, 0), (0, 1, 0), hh, FB, 'PAINT:.50,.36,.10', .005, .001)
def buffer(Y):
    """the end of the line: bent rails bolted to the ones they stop, a beam across in red and white, a lamp, and a drag of ballast behind"""
    g = .7175; rail = [(-.036, 0), (.036, 0), (.036, .012), (.009, .030), (.009, .110), (.034, .125), (.034, .150), (-.034, .150), (-.034, .125), (-.009, .110), (-.009, .030), (-.036, .012)]
    for s in (1, -1):
        Y.mesh(sweep(smoothline([(s * g, .02, 1.6), (s * g, .02, .9), (s * g, .18, .35), (s * g, .95, -.25), (s * g, 1.22, -.42)], 26), [(a, b) for a, b in rail], 'TRACK:.16,.075,.040', up=(0, 1, 0)), 'bent rail', sharp=35); Y.mesh(sweep([(s * g, .05, -1.7), (s * g, 1.02, -.34)], [(-.05, -.05), (.05, -.05), (.05, .05), (-.05, .05)], 'TRACK:.16,.075,.040'), 'strut', sharp=40); Y.bolts([(s * (g + .012), .10, z) for z in (1.1, 1.3, 1.5)], (s, 0, 0), .018); Y.plate(circle(-.02, 1.08, .165, 32), s * 0, .001, 'DARK', .0004) if False else None
        Y.turn([(0, 0), (0, .17), (.05, .18), (.075, .16), (.08, 0)], (s * .87, 1.06, -.02), (0, 0, 1), 'DARK', 32, 'buffer head'); Y.turn([(-.20, .07), (0, .07)], (s * .87, 1.06, -.02), (0, 0, 1), 'CAST', 24)
    Y.box((-1.35, .88, -.38), (1.35, 1.22, -.20), 'PAINT:.42,.020,.018', .010)
    for x in (-.95, -.32, .32, .95): Y.plate(box2(x - .15, .875, x + .15, 1.225, .004), -.205, -.196, 'PAINT:.68,.68,.65', .002, 'xy')
    Y.turn([(0, 0), (0, .06), (.02, .07), (.16, .07), (.18, .05), (.22, .05), (.24, 0)], (0, 1.22, -.29), (0, 1, 0), 'DARK', 24, 'lamp'); Y.turn([(0, .0), (0, .05), (.02, .052), (.03, .04), (.034, 0)], (0, 1.31, -.225), (0, 0, 1), 'TAIL', 24)
    for z in (1.2, .45, -.3, -1.05, -1.75): Y.box((-1.25, -.16, z - .12), (1.25, .005, z + .12), 'CONCRETE:.30,.29,.27', .015)
def floorsign(Y, box, w=1.05, h=.525):
    """a plate on a folding steel stand, low, as the road gangs carry them, a sandbag across its foot"""
    a = .14; up = V(0, math.cos(a), -math.sin(a)); n = V(0, math.sin(a), math.cos(a)); R = np.array([[1, 0, 0], up, n]).T; mv = lambda q: q @ R.T + V(0, .24, .12); Y.plate(box2(-w / 2, 0, w / 2, h, .025), -.003, .003, 'METAL:.35,.35,.35', .0012, 'xy', move=mv); Y.mesh(quad(V(0, h / 2, .0045) @ R.T + V(0, .24, .12), (-1, 0, 0), up, w - .006, h - .006, 'POSTER', auv(box)), 'face', fix=False); at = lambda x, y, z=-.016: tuple(mv(np.array([[x, y, z]]))[0])
    for s in (1, -1): Y.tube([at(s * w * .40, h - .03), (s * w * .40, .025, .155)], .013, 'GALV', 12); Y.tube([at(s * w * .34, h * .8), (s * w * .36, .025, -.42)], .013, 'GALV', 12); Y.tube([(s * w * .40, .025, .24), (s * w * .40, .025, -.44)], .013, 'GALV', 12)
    for z in (.155, -.42): Y.tube([(-w * .42, .025, z), (w * .42, .025, z)], .013, 'GALV', 12)
    sandbag(Y, V(.02, .03, -.40), 90 * 0 + 4)
def roadworks(Y):
    """the folding steel frame sign, with a bag on its feet"""
    a = .20; n = V(0, math.sin(a), math.cos(a)); up = V(0, math.cos(a), -math.sin(a)); R = np.array([[1, 0, 0], up, n]).T; mv = lambda q: q @ R.T + V(0, .32, .16); s3 = .866; T = fillet([(-.43, 0), (.43, 0), (0, .74)], .05, 5); Y.plate(T, -.004, .004, 'METAL:.35,.35,.35', .0015, 'xy', move=mv); Y.mesh(quad(V(0, .37, .0052) @ R.T + V(0, .32, .16), (-1, 0, 0), up, .86, .74, 'POSTER', auv('works')), 'face', fix=False)
    for s in (1, -1): Y.tube([mv(np.array([[s * .30, .25, -.018]]))[0], (s * .34, .03, .285)], .012, 'GALV', 10); Y.tube([mv(np.array([[s * .20, .45, -.018]]))[0], (s * .34, .03, -.36)], .012, 'GALV', 10)
    for z in (.285, -.36): Y.tube([(-.36, .025, z), (.36, .025, z)], .012, 'GALV', 10)
    sandbag(Y, (.05, .025, -.33), 6)
# ------------------------------------------------------------------------------------------------------------------ cabins and containers
def cabin(Y, y=0, col=BLUE, door=.2, lit=True, L=4.88, sign=None, legs=True):
    """an anti-vandal cabin: pressed steel sides between corner posts, lifting eyes, shutters that drop, a steel door on three hinges, glass and a desk behind it"""
    Z, H = 1.50, 2.62; y0 = y + .14; wins = [(-L * .56, -L * .56 + 1.25), (L * .42, L * .42 + 1.25)]
    for s in (1, -1):   # the ribs: trapezoids, as a press makes them
        n = int(2 * L / .22); hole = []
        prof = []; x = -L + .09; step_ = (2 * L - .18) / n
        for i in range(n): prof += [(x, 0), (x + step_ * .30, 0), (x + step_ * .42, .026), (x + step_ * .86, .026), (x + step_ * .98, 0)]; x += step_
        prof.append((L - .09, 0)); z = s * Z; cuts = [(a, b, y0 + .86, y0 + 1.96) for a, b in wins] + [(door - .47, door + .47, y0 + .02, y0 + 2.08)] if s > 0 else [(-L * .5, -L * .5 + 1.25, y0 + .86, y0 + 1.96)]
        xs = [p[0] for p in prof]; rows = sorted({y0 + .06, y0 + H - .12, *[c for q in cuts for c in q[2:]]}); m = M()
        for ya, yb in zip(rows, rows[1:]):
            for (xa, da), (xb, db) in zip(prof, prof[1:]):
                xm = (xa + xb) / 2
                if any(a < xm < b and c <= (ya + yb) / 2 <= d for a, b, c, d in cuts): continue
                q = [(xa, ya, z - s * da), (xb, ya, z - s * db), (xb, yb, z - s * db), (xa, yb, z - s * da)]; m = m + M(q if s > 0 else q[::-1], [(0, 1, 2, 3)], col)
        Y.mesh(m, 'cabin side', fix=False, weld=True, sharp=30)
        for a, b, c, d in cuts:
            if d - c > 1.5: continue
            o = box2(a - .03, c - .03, b + .03, d + .03, .01); f = lambda q: q; Y.plate(o, s * (Z - .04), s * (Z + .022), col, .005, 'xy', holes=[box2(a + .035, c + .035, b - .035, d - .035, .012)], name='window frame'); Y.plate(box2(a + .03, c + .03, b - .03, d - .03, .01), s * (Z - .030), s * (Z - .012), 'PAINT:.70,.70,.68', .004, 'xy', holes=[box2(a + .075, c + .075, (a + b) / 2 - .02, d - .075, .008), box2((a + b) / 2 + .02, c + .075, b - .075, d - .075, .008)]); Y.plate(box2(a + .06, c + .06, b - .06, d - .06), s * (Z - .024), s * (Z - .020), 'GLASS', .0006, 'xy'); [Y.box((a + .01 + (b - a - .02) * i / 9 - .007, c + .01, s * (Z + .006) - .007), (a + .01 + (b - a - .02) * i / 9 + .007, d - .01, s * (Z + .006) + .007), 'DARK', .002, seg=1) for i in range(1, 9)]; Y.box((a - .05, d + .05, s * Z - .0), (b + .05, d + .17, s * (Z + .085)), col, .012); [Y.box((x - .02, c - .02, s * Z), (x + .02, d + .06, s * (Z + .035)), 'GALV', .004) for x in (a - .05, b + .05)]; Y.plate([(a + .05, c + .05), (b - .05, c + .05), (b - .05, d - .05), (a + .05, d - .05)], s * (Z - .30), s * (Z - .298), 'LINING:.30,.29,.26', .0005, 'xy') if not lit else None
    for s in (1, -1):
        m = M(); n = 13; x = s * L; st = (2 * Z - .18) / n
        for i in range(n):
            z = -Z + .09 + st * i; pr = [(z, 0), (z + st * .3, 0), (z + st * .42, .026), (z + st * .86, .026), (z + st, 0)]
            for (za, da), (zb, db) in zip(pr, pr[1:]): q = [(x - s * da, y0 + .06, za), (x - s * db, y0 + .06, zb), (x - s * db, y0 + H - .12, zb), (x - s * da, y0 + H - .12, za)]; m = m + M(q[::-1] if s > 0 else q, [(0, 1, 2, 3)], col)
        Y.mesh(m, 'cabin end', fix=False, weld=True, sharp=30)
        for t in (1, -1): Y.plate(fillet([(s * (L - .11), t * (Z - .11)), (s * (L + .01), t * (Z - .11)), (s * (L + .01), t * (Z + .01)), (s * (L - .11), t * (Z + .01))], .022), y0 - .02, y0 + H, 'PAINT:.05,.05,.052', .004, 'xz', name='corner post'); [Y.box((s * (L - .09) - .075, yy, t * (Z - .09) - .075), (s * (L - .09) + .075, yy + .11, t * (Z - .09) + .075), 'CAST', .012) for yy in (y0 - .04, y0 + H - .04)]; Y.turn([(-.012, .018), (-.012, .038), (.012, .038), (.012, .018), (-.012, .018)], (s * (L - .09), y0 + H + .095, t * (Z - .09)), (1, 0, 0), 'CAST', 18); (Y.turn([(0, 0), (0, .09), (.012, .09), (.016, .030), (.10, .030), (.10, 0)], (s * (L - .25), 0, t * (Z - .12)), (0, 1, 0), 'GALV', 20) if legs else None)
    for s in (1, -1): Y.box((-L + .02, y0 - .02, s * Z - .06), (L - .02, y0 + .085, s * Z + .008), 'PAINT:.05,.05,.052', .008); Y.box((-L + .02, y0 + H - .13, s * Z - .06), (L - .02, y0 + H - .005, s * Z + .010), 'PAINT:.05,.05,.052', .008); Y.box((s * L - .06, y0 - .02, -Z), (s * L + .008, y0 + .085, Z), 'PAINT:.05,.05,.052', .008); Y.box((s * L - .06, y0 + H - .13, -Z), (s * L + .010, y0 + H - .005, Z), 'PAINT:.05,.05,.052', .008)
    Y.plate(box2(-L + .02, -Z + .02, L - .02, Z - .02, .02), y0 + H - .035, y0 + H + .002, 'GALV', .004, 'xz'); m = [((-L + .25 + (2 * L - .5) * i / 21, y0 + H + .010, 0), (.045, .010, Z - .08), 0) for i in range(22)]; boxes(Y, m, 'GALV', .006, 'roof ribs')
    if door is not None:   # the door and what's round it
        a, b, c, d = door - .47, door + .47, y0 + .02, y0 + 2.08; Y.plate(box2(a - .03, c - .02, b + .03, d + .03, .01), Z - .05, Z + .026, 'PAINT:.05,.05,.052', .005, 'xy', holes=[box2(a + .02, c + .03, b - .02, d - .02, .006)]); Y.plate(box2(a + .026, c + .036, b - .026, d - .026, .006), Z - .030, Z + .012, 'PAINT:.42,.43,.42', .005, 'xy', holes=[box2(door - .14, c + 1.35, door + .14, c + 1.78, .02)], name='cabin door'); Y.plate(box2(door - .135, c + 1.355, door + .135, c + 1.775), Z - .012, Z - .008, 'GLASS', .0006, 'xy'); [(Y.pin((b - .014, yy - .05, Z + .022), (b - .014, yy + .05, Z + .022), .011, 'GALV', 14), Y.box((b - .14, yy - .022, Z + .011), (b - .02, yy + .022, Z + .018), 'GALV', .002)) for yy in (c + .25, c + 1.05, c + 1.85)]; Y.plate(box2(a + .05, c + .95, a + .11, c + 1.17, .02), Z + .010, Z + .022, 'GALV', .003, 'xy'); Y.bend([(a + .08, c + 1.10, Z + .020), (a + .08, c + 1.10, Z + .060), (a + .20, c + 1.10, Z + .060)], .0095, .015, 'GALV'); Y.turn([(0, 0), (0, .019), (.012, .018), (.012, 0)], (a + .08, c + 1.00, Z + .020), (0, 0, 1), 'METAL', 18); Y.decal((door, c + .72, Z + .0128), (1, 0, 0), (0, 1, 0), .50, .25, uv('office')) if sign else None; Y.decal((door, c + 1.95, Z + .0128), (1, 0, 0), (0, 1, 0), .11, .11, uv('ppeb')) if False else None
        Y.box((b + .12, d - .06, Z), (b + .40, d + .06, Z + .10), 'PLASTIC:.10,.10,.10', .018, seg=3); Y.box((b + .14, d - .055, Z + .03), (b + .38, d + .0, Z + .108), 'POLY:.80,.80,.76', .016, seg=3)
    Y.box((-L + .06, y0 + .02, -Z + .06), (L - .06, y0 + .05, Z - .06), 'CARPET', .004); Y.box((-L + .06, y0 + .05, -Z + .045), (L - .06, y0 + H - .15, -Z + .060), 'LINING:.34,.32,.28', .003); Y.box((-L + .06, y0 + H - .16, -Z + .05), (L - .06, y0 + H - .14, Z - .05), 'LINING:.42,.42,.40', .003)
    for a, b in wins: x = (a + b) / 2; Y.box((x - .75, y0 + .70, -Z + .1), (x + .75, y0 + .74, -Z + .80), 'WOODX:.38,.27,.16', .006); [Y.box((x + s * .70 - .02, y0 + .05, -Z + .15), (x + s * .70 + .02, y0 + .70, -Z + .75), 'DARK', .004) for s in (1, -1)]; Y.box((x - .30, y0 + .90, -Z + .25), (x + .20, y0 + 1.22, -Z + .28), 'PLASTIC', .008); Y.plate(box2(x + .28, y0 + 1.15, x + .95, y0 + 1.95, .01), -Z + .062, -Z + .066, 'PAINT:.62,.60,.52', .001, 'xy'); Y.box((x - .5, y0 + H - .20, -.1), (x + .5, y0 + H - .16, .1), 'POLY:.80,.80,.76', .01)
def offices(Y):
    cabin(Y, 0, BLUE, .2, sign=True); cabin(Y, 2.86, BLUE, -1.35, legs=False); Y.plate([(-4.86, 2.96), (4.86, 2.96), (4.86, 3.02), (-4.86, 3.02)], 1.505, 1.53, 'PAINT:.05,.05,.052', .003, 'xy') if False else None
    top = 3.02; z0, z1 = 1.60, 2.55; n = 14; xs, ys = 2.75, 0; xe = -.35
    for i in range(n): t = (i + 1) / (n + 1); x = xs + (xe - xs) * t; y = top * t; Y.plate(box2(x - .135, z0 + .035, x + .135, z1 - .035, .008), y - .030, y, 'GRIP:.14,.145,.15', .004, 'xz', name='tread'); Y.box((x + .125, y - .032, z0 + .035), (x + .137, y + .002, z1 - .035), 'PAINT:.60,.34,.02', .002)
    for z in (z0, z1): Y.mesh(sweep([(xs + .12, 0, z), (xe, top, z)], [(-.014, -.11), (.014, -.11), (.014, .11), (-.014, .11)], 'GALV', up=(0, 1, 0)), 'stringer', sharp=40); Y.bend([(xs + .05, .05, z), (xs + .05, 1.02, z), (xe, top + 1.05, z), (-2.0, top + 1.05, z)] if z == z1 else [(xs + .05, .05, z), (xs + .05, 1.02, z), (xe + .25, top + .83, z)], .021, .10, 'GALV', 14); Y.tube([(xs + .05, .55, z), (xe, top + .55, z)] + ([(-2.0, top + .55, z)] if z == z1 else []), .017, 'GALV', 12)
    Y.plate(box2(-2.0, z0 - .04, xe + .1, z1 + .02, .01), top - .03, top, 'GRIP:.14,.145,.15', .004, 'xz'); [Y.box((-2.0, top - .13, z - .03), (xe + .1, top - .03, z + .03), 'GALV', .005) for z in (z0, z1)]; [Y.box((x - .04, 0, z1 - .04), (x + .04, top - .05, z1 + .04), 'GALV', .008) for x in (-1.95, xe)]; [Y.tube([(x, top, z1), (x, top + 1.05, z1)], .019, 'GALV') for x in (-2.0, -1.2, xe)]; Y.bend([(-2.0, top + 1.05, z1), (-2.0, top + 1.05, z0 + .05)], .021, .05, 'GALV'); Y.tube([(-2.0, top + .55, z1), (-2.0, top + .55, z0 + .05)], .017, 'GALV'); Y.mesh(sweep([(-1.95, .15, z1), (xe, top - .2, z1)], sq(.018, .018, .3, 12), 'GALV'), 'brace')
    Y.plate(box2(-.95, 3.80, 4.5, 5.20, .02), -1.555, -1.535, GREEN, .004, 'xy'); Y.mesh(quad((1.775, 4.5, -1.5565), (1, 0, 0), (0, 1, 0), 5.3, 1.325, 'DECAL', uv('belter')), 'board', fix=False)
    Y.plate(box2(2.35, 4.15, 4.55, 5.05, .02), 1.535, 1.550, 'PAINT:.6,.6,.58', .003, 'xy'); Y.decal((3.45, 4.60, 1.5512), (1, 0, 0), (0, 1, 0), 2.18, .545, uv('belter')); Y.plate(box2(2.35, 4.15, 4.55, 5.05, .02), 1.5495, 1.5505, GREEN, .0004, 'xy'); [Y.hose([(-4.6, .35, -1.55), (-4.75, .12, -1.75), (-4.5, .03, -2.0)], .014, mat='CABLE:.02,.02,.02')]
def store(Y, col='PAINT:.16,.040,.025'):
    """a twenty-foot box: thirty-odd corrugations a side, two doors, four lock rods"""
    L, Z, H = 3.03, 1.22, 2.59; n = 21
    for s in (1, -1):
        m = M(); st = (2 * L - .24) / n
        for i in range(n):
            x = -L + .12 + st * i
            for (xa, da), (xb, db) in zip([(0, 0), (.25, 0), (.5, .036), (.75, .036), (1, 0)], [(.25, 0), (.5, .036), (.75, .036), (1, 0)]): q = [(x + st * xa, .16, s * (Z - da)), (x + st * xb, .16, s * (Z - db)), (x + st * xb, H - .10, s * (Z - db)), (x + st * xa, H - .10, s * (Z - da))]; m = m + M(q if s > 0 else q[::-1], [(0, 1, 2, 3)], col)
        Y.mesh(m, 'side', fix=False, weld=True, sharp=25); Y.box((-L, 0.02, s * Z - .05), (L, .17, s * Z + .006), col, .010); Y.box((-L, H - .11, s * Z - .05), (L, H - .0, s * Z + .006), col, .010)
        for t in (1, -1): Y.plate(fillet([(s * (L - .16), t * (Z - .10)), (s * L, t * (Z - .10)), (s * L, t * Z), (s * (L - .16), t * Z)], .015), .05, H - .05, col, .005, 'xz'); [Y.box((s * (L - .088) - .090, yy, t * (Z - .080) - .083), (s * (L - .088) + .090, yy + .118, t * (Z - .080) + .083), 'CAST:.09,.035,.022', .012) for yy in (0, H - .112)]; [Y.turn([(0, 0), (.0012, .030), (.0012, .0)], (s * (L - .088), yy + .06, t * (Z + .0035)), (0, 0, t), 'MESHY', 18) for yy in (0, H - .112)]
    m = M(); st = (2 * Z - .2) / 9
    for i in range(9):
        z = -Z + .1 + st * i
        for (za, da), (zb, db) in zip([(0, 0), (.25, 0), (.5, .036), (.75, .036), (1, 0)], [(.25, 0), (.5, .036), (.75, .036), (1, 0)]): q = [(-L + da, .16, z + st * za), (-L + db, .16, z + st * zb), (-L + db, H - .10, z + st * zb), (-L + da, H - .10, z + st * za)]; m = m + M(q, [(0, 1, 2, 3)], col)
    Y.mesh(m, 'end', fix=False, weld=True, sharp=25); [Y.box((x - .0, yy, -Z), (x + .05 if x < 0 else x - .05, yy + .12, Z), col, .008) for x in (-L, L) for yy in (.03, H - .12)]; Y.plate(box2(-L + .04, -Z + .03, L - .04, Z - .03, .02), H - .05, H - .028, col, .004, 'xz'); boxes(Y, [((-L + .3 + .30 * i, H - .024, 0), (.10, .008, Z - .12), 0) for i in range(20)], col, .005)
    for s in (1, -1):
        zz = sorted((s * .012, s * (Z - .10))); Y.plate(box2(zz[0], .16, zz[1], H - .13, .008), L - .05, L - .012, col, .005, 'zy', name='container door'); [Y.plate(box2(zz[0] + .07, y0, zz[1] - .07, y1, .02), L - .014, L + .006, col, .008, 'zy') for y0, y1 in ((.24, .70), (.78, 1.24), (1.32, 1.78), (1.86, 2.36))]
        for z in (s * .28, s * .80): Y.tube([(L + .035, .08, z), (L + .035, H - .05, z)], .017, 'GALV', 14); [Y.box((L - .01, y - .035, z - .045), (L + .058, y + .035, z + .045), 'GALV', .007) for y in (.25, .75, 1.55, 2.30)]; [Y.box((L - .03, y - .045, z - .05), (L + .062, y + .045, z + .05), 'CAST', .010) for y in (.10, H - .075)]; Y.mesh(sweep([(L + .060, 1.10, z), (L + .066, 1.10, z + s * .18), (L + .060, 1.10, z + s * .30)], [(-.006, -.018), (.006, -.018), (.006, .018), (-.006, .018)], 'GALV'), 'handle', bev=.002); Y.box((L + .0, 1.05, z + s * .24), (L + .07, 1.15, z + s * .31), 'GALV', .006)
        for y in (.35, 1.0, 1.65, 2.25): Y.pin((L - .01, y - .05, s * (Z - .065)), (L - .01, y + .05, s * (Z - .065)), .017, col, 14)
    Y.box((L + .03, .98, -.10), (L + .10, 1.16, .10), 'GALV', .012); [Y.plate([(x - .8, 1.10), (x + .8, 1.10), (x + .8, 1.50), (x - .8, 1.50)], s * (Z + .002), s * (Z + .004), GREEN, .0008, 'xy') for x, s in ()]; Y.decal((0, 1.62, Z + .0030), (1, 0, 0), (0, 1, 0), 2.5, .55, uv('hire'))
def store2(Y): store(Y, 'PAINT:.012,.075,.055')
def skip(Y, fill=1):
    """eight yards: folded plate, ribs pressed in, a rolled rim, lugs for the chains, bashed about"""
    col = 'PAINT:.66,.36,.010'; w = .86; y0, y1 = .13, 1.28; o = [(-1.06, y0), (1.06, y0), (1.83, y1), (-1.83, y1)]
    dent = lambda q: q + np.c_[np.zeros(len(q)), np.zeros(len(q)), .018 * np.sin(q[:, 0] * 3.1 + .7) * np.sin((q[:, 1] - .1) * 2.7) * np.sign(q[:, 2])]
    for s in (1, -1):
        nx, ny = 30, 9; P = np.array([[((-1.06 - .77 * v) * (1 - u) + (1.06 + .77 * v) * u, y0 + (y1 - y0) * v, s * (w + .020 * v)) for u in np.linspace(0, 1, nx)] for v in np.linspace(0, 1, ny)]); q = dent(P.reshape(-1, 3)).reshape(P.shape); m = sheet(q, col); Y.mesh((m if s < 0 else m.flip()).flip(), 'skip side', fix=False, sharp=50); Y.mesh((sheet(q - [0, 0, s * .006], col) if s > 0 else sheet(q - [0, 0, s * .006], col).flip()).flip(), 'skip side in', fix=False, sharp=50)
        for x in (-.92, -.46, 0, .46, .92): k = 1 + .10 * abs(x); Y.mesh(loft([[(x * (1 + .55 * v) + a, y0 + .05 + (y1 - y0 - .10) * v, s * (w + .020 * v + d)) for a, d in ((-.060, -.002), (-.035, .034), (.035, .034), (.060, -.002))] for v in np.linspace(0, 1, 7)], col), 'rib', bev=.006, sharp=30)
        Y.mesh(sweep([(-1.90, y1, s * (w + .028)), (0, y1, s * (w + .034)), (1.90, y1, s * (w + .028))], sq(.030, .040, .35, 20), col), 'rim', sharp=40)
        for x in (-.78, .78): Y.plate(circle(x, .74, .105, 30), s * (w + .01), s * (w + .034), col, .004, 'xy'); Y.turn([(0, 0), (0, .048), (.10, .046), (.104, .066), (.130, .066), (.136, .058), (.136, 0)], (x, .74, s * (w + .03)), (0, 0, s), col, 28); Y.weld([(x + .050 * math.cos(a), .74 + .050 * math.sin(a), s * (w + .037)) for a in np.linspace(0, 2 * math.pi, 20)], .006, col)
        xb = [(s * 1.06, y0), (s * 1.83, y1)]; P = np.array([[(s * (1.06 + .77 * v), y0 + (y1 - y0) * v, z) for z in np.linspace(-w, w, 12)] for v in np.linspace(0, 1, 9)]); P[..., 0] += .014 * np.sin(P[..., 2] * 4 + s) * np.sin((P[..., 1] - .1) * 2.7); m = sheet(P, col); Y.mesh(m.flip() if s < 0 else m, 'skip end', fix=False, sharp=50); Y.mesh(sheet(P - [s * .006, 0, 0], col) if s < 0 else sheet(P - [s * .006, 0, 0], col).flip(), 'skip end in', fix=False, sharp=50); [Y.mesh(loft([[(s * (1.06 + .77 * v + d), y0 + (y1 - y0) * v - d * .6, z + a) for a, d in ((-.055, 0), (-.030, .034), (.030, .034), (.055, 0))] for v in (.08, .5, .92)], col), 'rib', bev=.005, sharp=30) for z in (-.45, 0, .45)]; Y.mesh(sweep([(s * 1.885, y1, -w - .03), (s * 1.885, y1, w + .03)], sq(.030, .040, .35, 20), col), 'rim', sharp=40); Y.pin((s * 1.30, .30, -.50), (s * 1.30, .30, .50), .030, col, 18); [Y.plate(fillet([(s * 1.10, .17), (s * 1.34, .22), (s * 1.36, .34), (s * 1.24, .42)], .02), z - .01, z + .01, col, .004, 'xy') for z in (-.5, .5)]
    Y.plate([(-1.07, -w), (1.07, -w), (1.07, w), (-1.07, w)], y0 - .010, y0 + .004, col, .003, 'xz'); [Y.box((-1.15, .03, z - .05), (1.15, .13, z + .05), col, .012) for z in (-.55, .55)]; [Y.decal((0, 1.0, s * (w + .056)), (s, 0, 0), (0, 1, 0), 1.0, .25, uv('bbskip')) for s in ()]
    for s in (1, -1): Y.plate(box2(-.42, .30, .42, .52, .01), s * (w + .034), s * (w + .037), 'PAINT:.03,.03,.03', .001, 'xy'); Y.decal((0, .41, s * (w + .0382)), (s, 0, 0), (0, 1, 0), .82, .205, uv('bbskip')); [Y.decal((x, 1.17, s * (w + .0225)), (s, 0, 0), (0, 1, 0), .34, .085, uv('chev')) for x in (-1.45, 1.45)]
    if not fill: return
    nx, nz = 34, 18; P = np.array([[(x, .86 + .20 * math.cos(x * 1.05) * math.cos(z * 1.3) + .05 * math.sin(x * 7 + z * 3) + .05 * rg.random(), z) for x in np.linspace(-1.62, 1.62, nx)] for z in np.linspace(-w + .01, w - .01, nz)]); Y.mesh(top(P, 'STONE:.27,.23,.18'), 'rubble', fix=False, sharp=180)
    L = [((rg.uniform(-1.3, 1.3), 1.05 + rg.uniform(-.04, .10), rg.uniform(-.65, .65)), (.1075, .0325, .051), rg.uniform(0, 180)) for _ in range(46)]
    for c, h, t in L: Y.mesh(block(*h, r=.004, m='BRICKA:1,1,1' if rg.random() < .6 else 'BRICKB:.95,.92,.88').at(c, rot(1, t) @ rot(0, rg.uniform(-35, 35)) @ rot(2, rg.uniform(-30, 30))), 'brick', sharp=40)
    for _ in range(11): a = V(rg.uniform(-1.2, 1.2), .95, rg.uniform(-.6, .6)); d = V(rg.normal(), rg.uniform(.15, .55), rg.normal() * .5); d /= np.linalg.norm(d); L_ = rg.uniform(.6, 1.5); Y.mesh(sweep([a, a + d * L_], [(-.022, -.045), (.022, -.045), (.022, .045), (-.022, .045)], W('X', OLDPINE if rg.random() < .5 else PINE), up=(.1, .9, .3)), 'offcut', bev=.002)
    for _ in range(5): c = V(rg.uniform(-1.1, 1.1), 1.15 + rg.random() * .08, rg.uniform(-.5, .5)); Y.mesh(block(.28, .006, .22, r=.003, m='LINING:.50,.48,.44').at(c, rot(1, rg.uniform(0, 180)) @ rot(0, rg.uniform(-28, 28))), 'board')
    P = np.array([[(-.55 + .7 * u + .05 * math.sin(v * 9), 1.20 + .10 * math.sin(u * 7 + v * 5) + .07 * math.sin(v * 11) - .08 * u, .1 + .6 * v) for u in np.linspace(0, 1, 16)] for v in np.linspace(0, 1, 16)]); Y.mesh(sheet(P, 'WRAP:.10,.20,.42') + sheet(P - [0, .003, 0], 'WRAP:.10,.20,.42').flip(), 'sheeting', fix=False, sharp=180)
def netty(Y):
    """the site toilet: two skins of moulded plastic, vents, a spring hinge, a white roof that lets the light in"""
    c = 'POLY:.014,.095,.25'; Y.plate(box2(-.58, -.60, .58, .60, .06), .0, .13, 'PLASTIC:.03,.03,.03', .025, 'xz', seg=3); [Y.box((x - .07, 0, -.66), (x + .07, .09, .66), 'PLASTIC:.03,.03,.03', .015) for x in (-.38, .38)]
    for s in (1, -1): Y.plate(box2(-.55, .13, .55, 2.08, .03), s * .530, s * .555, c, .010, 'zy', seg=3, name='loo side'); [Y.plate(box2(z - .125, .30, z + .125, 1.52, .05), s * .553, s * .568, c, .007, 'zy', seg=3) for z in (-.34, 0, .34)]; [Y.box((s * .548, 1.66 + .048 * i, -.40), (s * .572, 1.684 + .048 * i, .40), c, .006) for i in range(6)]
    Y.plate(box2(-.55, .13, .55, 2.08, .03), -.555, -.53, c, .010, 'xy', seg=3); Y.plate(box2(-.57, .11, .57, 2.10, .04), .50, .565, c, .014, 'xy', holes=[box2(-.43, .17, .43, 1.98, .05)], seg=3); Y.plate(box2(-.42, .18, .42, 1.97, .045), .535, .572, c, .010, 'xy', seg=3, name='loo door'); Y.plate(box2(-.33, .30, .33, 1.02, .05), .570, .582, c, .006, 'xy', seg=3); [Y.box((-.30, 1.74 + .042 * i, .568), (.30, 1.762 + .042 * i, .590), c, .005) for i in range(5)]
    Y.decal((0, 1.40, .5728), (1, 0, 0), (0, 1, 0), .46, .46, uv('loo')); Y.box((.28, 1.06, .568), (.40, 1.20, .590), 'PLASTIC', .010, seg=3); Y.turn([(0, 0), (0, .030), (.016, .028), (.016, 0)], (.34, 1.15, .588), (0, 0, 1), 'PLASTIC', 20); Y.plate(box2(.315, 1.085, .365, 1.105, .005), .589, .591, 'PAINT:.02,.30,.06', .0005, 'xy'); [Y.pin((-.425, y - .06, .568), (-.425, y + .06, .568), .013, 'GALV', 14) for y in (.45, 1.05, 1.65)]
    P = [[(x, y, z) for x, z in sq(a, b, .16, 44)] for y, a, b in ((2.075, .575, .580), (2.10, .600, .610), (2.14, .600, .610), (2.19, .560, .570), (2.235, .42, .43), (2.25, .20, .20))]; Y.mesh(loft(P, 'POLY:.70,.71,.69'), 'loo roof', sharp=40); Y.turn([(0, 0), (0, .055), (.17, .055), (.18, .066), (.21, .062), (.215, 0)], (-.36, 2.18, -.36), (0, 1, 0), 'PLASTIC', 24)
def generator(Y):
    """a silenced set on its bunded skid, feeding the cabins"""
    c = 'PAINT:.58,.58,.55'; Y.plate(box2(-1.15, .10, 1.15, .36, .03), -.50, .50, 'DARK', .012, 'xy'); [Y.box((-1.2, 0, z - .06), (1.2, .11, z + .06), 'DARK', .012) for z in (-.38, .38)]; [Y.plate(box2(x - .15, .015, x + .15, .09, .015), s * .438, s * .442, 'MESHY', .001, 'xy') for x in (-.5, .5) for s in (1, -1)]
    Y.plate(box2(-1.10, .36, 1.10, 1.38, .05), -.47, .47, c, .035, 'xy', seg=4, name='canopy')
    for s in (1, -1): [(Y.plate(box2(a, .44, b, 1.28, .03), s * .466, s * .486, c, .007, 'xy', seg=3), Y.box((b - .10 if s > 0 else a + .03, .80, s * .484), (b - .03 if s > 0 else a + .10, .94, s * .500), 'PLASTIC', .006)) for a, b in ((-.98, -.02), (.02, .98))]; [Y.box((-.88, .60 + .045 * i, s * .482), (-.20, .618 + .045 * i, s * .496), c, .004) for i in range(11)]
    Y.decal((.50, 1.06, .4868), (1, 0, 0), (0, 1, 0), .56, .28, uv('gen')); Y.decal((.50, .66, .4868), (1, 0, 0), (0, 1, 0), .70, .154, uv('hire')); Y.turn([(0, 0), (0, .05), (.02, .05), (.02, .035), (.14, .035), (.15, .045), (.17, .045), (.17, 0)], (-.75, 1.37, 0), (0, 1, 0), 'EXHAUST', 24); Y.box((1.09, .55, -.28), (1.13, 1.10, .28), 'PLASTIC', .012); [Y.turn([(0, 0), (0, .038), (.05, .036), (.05, 0)], (1.125, .66, z), (1, 0, 0), m, 20) for z, m in ((-.16, 'POLY:.02,.10,.50'), (0, 'POLY:.02,.10,.50'), (.16, 'POLY:.60,.03,.02'))]; Y.plate(fillet([(-.08, 1.36), (.08, 1.36), (.05, 1.46), (-.05, 1.46)], .03), -.01, .01, 'DARK', .004, 'xy', holes=[circle(0, 1.415, .022, 14)]); Y.hose([(1.16, .66, 0), (1.35, .50, .02), (1.50, .06, .10), (1.9, .02, .35), (2.4, .02, .30)], .016, mat='CABLE:.45,.18,.01', ends=False)
def bowser(Y):
    c = 'PAINT:.010,.12,.055'; Y.plate(box2(-.95, .30, .95, 1.15, .07), -.58, .58, c, .04, 'xy', seg=4); Y.plate(box2(-.98, .24, .98, .34, .02), -.61, .61, 'DARK', .01, 'xy'); [Y.turn([(-.09, 0), (-.09, .15), (-.10, .20), (-.085, .285), (-.05, .30), (.05, .30), (.085, .285), (.10, .20), (.09, .15), (.09, 0)], (0, .30, s * .70), (0, 0, 1), 'TYRE:.022,.022,.023', 40) for s in (1, -1)]; [Y.turn([(.02, .145), (.07, .14), (.075, .05), (.10, .045), (.10, 0)], (0, .30, s * .70), (0, 0, s), 'GALV', 24) for s in (1, -1)]; [Y.plate([(.36 * math.cos(a), .32 + .36 * math.sin(a)) for a in np.linspace(.15, math.pi - .15, 20)] + [(.345 * math.cos(a), .32 + .345 * math.sin(a)) for a in np.linspace(math.pi - .15, .15, 20)], s * .60, s * .82, 'DARK', .003, 'xy') for s in (1, -1)]; [Y.mesh(sweep([(.95, .30, s * .40), (1.85, .42, 0)], sq(.035, .04, .3, 14), 'GALV'), 'drawbar') for s in (1, -1)]; Y.box((1.78, .36, -.06), (2.02, .50, .06), 'CAST', .02); Y.tube([(1.55, .05, 0), (1.55, .75, 0)], .025, 'GALV'); Y.turn([(-.03, 0), (-.03, .085), (.03, .085), (.03, 0)], (1.55, .085, 0), (0, 0, 1), 'RUBBER', 24); Y.box((-.30, 1.14, -.30), (.35, 1.34, .30), 'DARK', .02, seg=3); Y.decal((0, .80, .5815), (1, 0, 0), (0, 1, 0), .42, .42, uv('diesel')); Y.decal((-.60, .80, .5815), (1, 0, 0), (0, 1, 0), .3, .3, uv('hot')); Y.decal((0, .80, -.5815), (-1, 0, 0), (0, 1, 0), .42, .42, uv('diesel'))
def light_tower(Y):
    c = 'PAINT:.60,.33,.015'; Y.plate(box2(-.62, .34, .62, 1.18, .05), -.42, .42, c, .03, 'xy', seg=3); Y.plate(box2(-.70, .26, .70, .36, .02), -.48, .48, 'DARK', .01, 'xy'); [Y.plate(box2(-.5, .46, .5, 1.05, .03), s * .416, s * .432, c, .006, 'xy') for s in (1, -1)]; [Y.box((-.4, .56 + .04 * i, s * .428), (.4, .574 + .04 * i, s * .442), c, .003) for i in range(11) for s in (1, -1)]; [(Y.bend([(x * .7, .30, z * .45), (x * 1.15, .30, z * 1.05), (x * 1.15, .03, z * 1.05)], .022, .05, 'GALV'), Y.turn([(0, 0), (0, .10), (.01, .10), (.014, .03), (.014, 0)], (x * 1.15, 0, z * 1.05), (0, 1, 0), 'GALV', 20)) for x in (1, -1) for z in (1, -1)]
    for i, (w, a, b) in enumerate(((.055, .4, 3.0), (.045, 1.2, 5.0), (.036, 3.2, 6.9))): Y.box((-w, a, -w), (w, b, w), 'GALV', .006)
    Y.box((-.85, 6.85, -.04), (.85, 6.93, .04), 'GALV', .006)
    for x in (-.64, -.22, .22, .64): Y.plate(box2(x - .17, 6.94, x + .17, 7.24, .03), -.02, .06, 'DARK', .012, 'xy', seg=3); Y.plate(box2(x - .145, 6.965, x + .145, 7.215, .015), .058, .064, 'HEAD', .002, 'xy'); [Y.box((x - .15 + .038 * k, 6.96, -.055), (x - .142 + .038 * k, 7.22, -.018), 'DARK', .002, seg=1) for k in range(9)]
    Y.hose([(.05, 6.8, -.06), (.10, 5.0, -.09), (.08, 3.0, -.12), (.12, 1.2, -.12)], .011, mat='CABLE:.02,.02,.02', ends=False)
# ------------------------------------------------------------------------------------------------------------------ stock
def pallet(Y, x=0, z=0, w=1.2, d=1.0, y=0, c=OLDPINE, turn_=0):
    L = []; p = V(x, y, z); R = rot(1, turn_); add = lambda a, b, ax: Y.mesh(block(*((np.array(b) - a) / 2), r=.003, m=W(ax, c)).at(p + R @ ((np.array(a) + b) / 2), R), 'pallet', sharp=40)
    for i in range(7): z0 = -d / 2 + (d - .095) * i / 6; add((-w / 2, .118, z0), (w / 2, .136, z0 + .095), 'X' if not turn_ % 180 else 'Z')
    for i in range(3): x0 = -w / 2 + (w - .095) * i / 2; add((x0, .100, -d / 2), (x0 + .095, .118, d / 2), 'Z'); add((x0, 0, -d / 2), (x0 + .095, .018, d / 2), 'Z'); [add((x0, .018, z0), (x0 + .095, .100, z0 + .12), 'X') for z0 in (-d / 2, -.06, d / 2 - .12)]
def brickpack(Y, c=(0, 0, 0), kind='BRICKA:1,1,1', gone=0, wrap=True, turn_=0, seed=1):
    """four hundred and odd bricks strapped on edge: every brick you can see is one, a few chipped, one face out of line"""
    rs = np.random.default_rng(seed); R = rot(1, turn_); p = V(*c); m = M(); L, H, T = .215, .1025, .065; nx, ny, nz = 16, 9, 3
    for iy in range(ny):
        for iz in range(nz):
            for ix in range(nx):
                if not (ix in (0, nx - 1) or iz in (0, nz - 1) or iy >= ny - 2): continue
                if iy * nx * nz + iz * nx + ix >= nx * ny * nz - gone: continue
                j = rs.normal(size=3) * .0016; m = m + chip(T / 2 - .0006, H / 2 - .0006, L / 2 - .0008, .003, kind).at(p + R @ (V(-.52 + T * (ix + .5), .012 + H * (iy + .5), -.3225 + L * (iz + .5)) + j), R @ rot(1, rs.normal() * .5))
    Y.mesh(m, 'bricks', sharp=50, fix=False)
    for x in (-.33, 0, .33): h = .014 + H * (ny if not gone else ny); [Y.mesh(block(*b, r=.0006, m='PLASTIC:.015,.015,.016').at(p + R @ V(*a), R), 'strap') for a, b in (((x, h / 2, .3255), (.008, h / 2, .0006)), ((x, h / 2, -.3255), (.008, h / 2, .0006)), ((x, h + .0008, 0), (.008, .0006, .3255)))] if not gone else None
    if wrap and not gone:
        h = .014 + H * ny; P = []
        for j, (dy, out) in enumerate(((h * .58, .004), (h * .80, .007), (h - .02, .005), (h + .004, -.002))): P.append([tuple(p + R @ V(a * (1 + .006 * math.sin(i * 2.3 + j)), dy + .016 * math.sin(i * 1.7 + j * 2) * (j < 1), b * (1 + .006 * math.cos(i * 1.9 + j)))) for i, (a, b) in enumerate(sq(.522 + out, .3245 + out, .06, 52))])
        Y.mesh(loft(P, 'WRAP:.42,.45,.46', caps=False), 'hood', fix=False, sharp=180) if False else None
def bricks(Y): brickpack(Y, (-1.25, 0, 0)); brickpack(Y, (-.12, 0, .03), 'BRICKB:.95,.92,.88', turn_=2, seed=2); brickpack(Y, (1.05, 0, -.02), seed=3, turn_=-1); brickpack(Y, (-1.22, .95, .01), seed=4, turn_=1); brickpack(Y, (1.06, .95, 0), 'BRICKA:1,1,1', gone=78, seed=5); [Y.mesh(block(.1065, .032, .050, r=.0035, m='BRICKA:1,1,1').at((1.9 + rg.normal() * .25, .033 + .066 * (i % 3 == 2), .1 + rg.normal() * .22), rot(1, rg.uniform(0, 180))), 'loose brick') for i in range(14)]
def bricks2(Y): brickpack(Y, (-.58, 0, 0), 'BRICKB:.95,.92,.88', seed=6); brickpack(Y, (.58, 0, .02), 'BRICKB:.95,.92,.88', gone=170, seed=7, turn_=2)
def blocks(Y):
    for k, (x, top) in enumerate(((-.72, 5), (.72, 3.5))):
        pallet(Y, x, 0, 1.2, 1.0); m = M(); n = 0
        for iy in range(5):
            for iz in range(2):
                for ix in range(10):
                    if iy + (ix / 10 if iz else 0) >= top: continue
                    m = m + chip(.0495, .1065, .2185, .003, 'BLOCK:.40,.405,.40').at((x - .505 + .1015 * (ix + .5) + rg.normal() * .001, .137 + .2155 * (iy + .5), -.221 + .443 * iz + rg.normal() * .002), rot(1, rg.normal() * .3))
        Y.mesh(m, 'blocks', sharp=50, fix=False)
    [Y.mesh(block(.0495, .1065, .2185, r=.004, m='BLOCK:.40,.405,.40').at((1.62 + .1 * i, .050, .25 - .3 * i), rot(1, 20 * i) @ rot(2, 90)), 'loose block') for i in range(2)]
def lintels(Y): [timber(Y, (-1.3, 0, z), (1.3, .07, z + .07), OLDPINE) for z in ()]; [timber(Y, (x - .04, 0, -.4), (x + .04, .075, .4), OLDPINE) for x in (-.8, .8)]; [Y.plate([(-.14, 0), (-.05, 0), (-.05, .09), (.05, .15), (.05, .006), (.14, .006), (.14, 0), (.044, 0), (.044, .143), (-.044, .083), (-.044, -.0), (-.14, -.006)], -L_ / 2, L_ / 2, 'GALV', .001, 'zy', move=lambda q, a=a, y=y: q + [a * .03, y, a * .30 - .30]) for a, y, L_ in ((0, .085, 2.4), (1, .085, 2.4), (2, .085, 2.1), (.5, .250, 1.8), (1.5, .250, 1.5))]
def truss(Y, x, span=7.9, rise=3.3, y=0, tilt=0, c=PINE):
    h = span / 2; d, t = .097, .0175; s = math.hypot(h, rise); mv = (lambda q: q) if not tilt else (lambda q: q)
    def bar(a, b, off=0): a, b = V(*a), V(*b); u = (b - a) / np.linalg.norm(b - a); n = V(-u[1], u[0]); Y.plate([tuple(a - n * d / 2), tuple(b - n * d / 2), tuple(b + n * d / 2), tuple(a + n * d / 2)], x - t, x + t, W('Z' if abs(u[0]) > .6 else 'Y', c), .002, 'zy', seg=1, name='truss')
    o = .45 / h; bar((-h, y + .05), (h, y + .05)); [bar((g * (h + .45), y + .05 - rise * o), (g * .0, y + rise + .05)) for g in (1, -1)]; q = h / 3; [(bar((g * q, y + .09), (g * h * .5, y + rise * .5)), bar((g * q, y + .09), (g * .03, y + rise - .02))) for g in (1, -1)]
    for z, yy, w, hh in ((h * .97, .09, .17, .10), (-h * .97, .09, .17, .10), (0, rise, .15, .12), (q, .07, .15, .09), (-q, .07, .15, .09), (h * .5, rise * .5, .12, .09), (-h * .5, rise * .5, .12, .09)): [Y.plate(box2(z - w / 2, y + yy - hh / 2, z + w / 2, y + yy + hh / 2), x + s_ * t, x + s_ * (t + .0016), 'GALV', .0005, 'zy') for s_ in (1, -1)]
def trusses(Y): [truss(Y, -.36 + .040 * i, c=PINE if i % 3 else '.50,.34,.18', y=.16) for i in range(13)]; [timber(Y, (-.55, 0, z - .05), (.35, .15, z + .05), OLDPINE) for z in (-3.1, 0, 3.1)]; [Y.mesh(sweep([(-.45, .17, z), (.20, .17, z), (.20, .30, z)], [(-.008, -.001), (.008, -.001), (.008, .001), (-.008, .001)], 'PLASTIC'), 'strap') for z in (-2.2, 2.2)]; [Y.mesh(sweep([(.30, 2.1, g * 1.2), (1.3, .05, g * 1.35)], [(-.022, -.045), (.022, -.045), (.022, .045), (-.022, .045)], W('Y', OLDPINE), up=(0, 0, 1)), 'prop', bev=.002) for g in (1, -1)]
def joists(Y):
    [timber(Y, (x - .045, 0, -.55), (x + .045, .08, 1.35), OLDPINE) for x in (-1.5, 0, 1.5)]
    for j in range(6):
        for i in range(9): e = rg.normal() * .05; k = rg.uniform(.88, 1.14); Y.mesh(block(2.1 + rg.choice((0, 0, .15)), .046, .0225, r=.002, m=W('X', ','.join(f'{float(q) * k:.3f}' for q in PINE.split(',')))).at((e, .127 + .0945 * j, -.50 + .0485 * i), rot(1, rg.normal() * .12)), 'joist', sharp=40)
    for j in range(13): Y.mesh(block(1.21, .0088, .60, r=.001, m='PLY:.50,.35,.19').at((rg.normal() * .012, .089 + .0182 * j, .70 + rg.normal() * .01), rot(1, rg.normal() * .25)), 'board', sharp=40)
    Y.decal((.4, .20, 1.3106), (1, 0, 0), (0, 1, 0), .55, .22, uv('ply')) if False else None; [Y.mesh(block(.008, .30, .0008, r=.0004, m='GALV').at((x, .39, -.525)), 'band') for x in (-1.2, 1.2)]; [Y.mesh(block(.008, .0008, .215, r=.0004, m='GALV').at((x, .6475, -.308)), 'band') for x in (-1.2, 1.2)]
def insulation(Y):
    for i, (x, y, z, t) in enumerate(((-.62, 0, 0, 0), (.62, 0, .02, 1), (-.60, .46, .02, 1), (.64, .46, -.01, -1), (-.05, .92, 0, 2))): Y.mesh(block(.600, .215, .235, r=.022, m='WRAP:.38,.40,.40').at((x, y + .24, z), rot(1, t)), 'insulation', sub=1); [Y.decal((x, y + .24, z + s * .238), (s, 0, 0), (0, 1, 0), .80, .40, uv('wrapb')) for s in (1, -1)] if t == 0 or abs(t) == 1 else None
    pallet(Y, -.62, .0, 1.2, .9); pallet(Y, .62, 0, 1.2, .9)
    for o in list(Y.col.objects): 
        if 'insulation' in o.name or 'decal' in o.name: o.location.z += .137
def tiles(Y):
    for x, h in ((-.60, 4), (.60, 3)):
        pallet(Y, x, 0, 1.1, 1.1); m = M()
        for iy in range(h):
            for iz in range(3):
                for ix in range(13 if iy < h - 1 or x < 0 else 7): m = m + chip(.0095, .165, .205, .002, 'TILEC:.52,.52,.55').at((x - .48 + .076 * ix, .305 + .335 * iy, -.36 + .36 * iz), rot(2, 4 + rg.normal()))
                for ix in range(0): pass
        Y.mesh(m, 'tiles', sharp=50, fix=False)
def windows(Y):
    """frames on their stillage, still in their corner guards and tape"""
    [timber(Y, (x - .045, 0, -.5), (x + .045, .09, .55), OLDPINE) for x in (-.8, .8)]; [Y.mesh(sweep([(x, .05, -.42), (x, 1.75, -.06)], [(-.045, -.022), (.045, -.022), (.045, .022), (-.045, .022)], W('Y', OLDPINE), up=(0, 0, 1)), 'stillage', bev=.002) for x in (-.8, .8)]
    for i, (x, w, h) in enumerate(((0, 1.72, 1.34), (.05, 1.20, 1.05), (-.1, 1.20, 1.05), (.25, .62, 1.05))):
        a = math.radians(-9); R = rot(0, math.degrees(-a) * -1); z0 = .02 + .082 * i; mv = lambda q: q @ rot(0, -9).T + V(x, .095, z0 + .10); wh = 'PAINT:.72,.73,.72'; n = 2 if w > 1 else 1; hl = [box2(-w / 2 + .062 + (w / n) * k, .062, -w / 2 - .062 + (w / n) * (k + 1), h - .062, .004) for k in range(n)]; Y.plate(box2(-w / 2, 0, w / 2, h, .003), -.035, .035, wh, .004, 'xy', holes=hl, move=mv, name='upvc frame'); [Y.plate(inset(q, -.006), -.014, .014, 'GLASS', .001, 'xy', move=mv) for q in hl]; [Y.plate(box2(sx * (w / 2 - .05) - .055, yy, sx * (w / 2 - .05) + .055, yy + .11, .01), -.040, .040, 'FOIL:.50,.38,.22', .004, 'xy', move=mv) for sx in (1, -1) for yy in (-.004, h - .106)]; [Y.plate([(-w / 2 + .062, h * k), (w / 2 - .062, h * k), (w / 2 - .062, h * k + .045), (-w / 2 + .062, h * k + .045)], .0150, .0156, 'POLY:.02,.12,.42', .0002, 'xy', move=mv) for k in (.4,)]
def pipes(Y):
    """drainage, in the timber frames it comes in"""
    r = .055; c = 'POLY:.42,.115,.030'; L = 3.0; m = M()
    for j in range(5):
        for i in range(8 - (j % 2)): z = (i - (7 - j % 2) / 2) * .118; y = .12 + .104 * j; f = 1 if (i + j) % 2 else -1; e = rg.normal() * .02; m = m + lathe([(-L, r - .004), (-L, r), (L - .16, r), (L - .14, r + .006), (L - .10, r + .008), (L - .09, r + .011), (L - .06, r + .011), (L - .05, r + .007), (L, r + .007), (L, r - .001)], 20, 0, c).at((e, y, z), rot(1, 0 if f > 0 else 180)) + lathe([(-L + .001, 0), (-L + .001, r - .004)], 20, 0, 'MESHY').at((e, y, z), rot(1, 0 if f > 0 else 180)) + lathe([(L - .10, 0), (L - .10, r - .001)], 20, 0, 'MESHY').flip().at((e, y, z), rot(1, 0 if f > 0 else 180))
    Y.mesh(m, 'pipes', sharp=40, fix=False)
    for x in (-2.2, 0, 2.2): timber(Y, (x - .035, 0, -.56), (x + .035, .055, .56), OLDPINE); timber(Y, (x - .035, .62, -.56), (x + .035, .675, .56), OLDPINE); [timber(Y, (x - .035, .05, s * .535 - .02), (x + .035, .63, s * .535 + .02), OLDPINE) for s in (1, -1)]
def rings(Y):
    for x, z, n in ((-.85, 0, 3), (.65, .15, 1), (.75, -1.35, 2)):
        for i in range(n): Y.turn([(0, .525), (0, .60), (.012, .612), (.47, .612), (.488, .60), (.488, .585), (.505, .575), (.505, .537), (.49, .525), (0, .525)], (x + rg.normal() * .01, .505 * i, z), (0, 1, 0), 'CONCRETE:.38,.375,.355', 56); [Y.bend([(x + .53 * math.cos(a) - .15 * math.sin(a), .505 * i + .26, z + .53 * math.sin(a) + .15 * math.cos(a)), (x + .40 * math.cos(a) - .15 * math.sin(a), .505 * i + .26, z + .40 * math.sin(a) + .15 * math.cos(a)), (x + .40 * math.cos(a) + .15 * math.sin(a), .505 * i + .26, z + .40 * math.sin(a) - .15 * math.cos(a)), (x + .53 * math.cos(a) + .15 * math.sin(a), .505 * i + .26, z + .53 * math.sin(a) - .15 * math.cos(a))], .0125, .04, 'POLY:.70,.42,.02') for a in (.6,)]
    Y.plate(circle(-1.9, .7, .58, 48), .0, .16, 'CONCRETE:.38,.375,.355', .012, 'xz', holes=[box2(-2.15, .45, -1.60, 1.0, .02)])
def kerbs(Y):
    for x, h in ((-.60, 4), (.60, 2)):
        pallet(Y, x, 0, 1.0, .95); prof = fillet([(0, 0), (.125, 0), (.125, .255), (.016, .255, .016), (0, .235, .01)], .004, 3)
        for iy in range(h):
            for iz in range(6): Y.plate([(a - .375 + .147 * iz + rg.normal() * .003, b + .137 + .258 * iy) for a, b in prof], x - .457 + rg.normal() * .004, x + .457, 'CONCRETE:.42,.415,.395', .004, 'zy', seg=1, name='kerb')
def bulkbags(Y):
    for x, z, col, f in ((-1.0, 0, 'SAND:.46,.33,.17', .9), (0, .06, 'STONE:.33,.32,.30', .8), (1.02, -.03, 'SAND:.46,.33,.17', .45)):
        h = .80 * f + .12; P = []
        for y, w, k in ((.0, .40, .30), (.03, .455, .32), (h * .35, .485, .40), (h * .7, .480, .36), (h, .452, .25), (h + .015, .440, .22)): P.append([(x + a + .010 * math.sin(i * 1.9 + y * 9), y, z + b + .010 * math.cos(i * 2.3 + y * 7)) for i, (a, b) in enumerate(sq(w, w, k, 40))])
        o = loft(P, 'BAG:.66,.65,.60', caps=False); Y.mesh(o, 'bag', fix=False, sharp=180); Y.mesh(loft([[(x + (a - x) * .975, b, z + (c_ - z) * .975) for a, b, c_ in r] for r in P[3:]], 'BAG:.60,.59,.55', caps=False).flip(), 'bag inside', fix=False, sharp=180); g = np.linspace(-.44, .44, 18); S_ = np.array([[(x + a, h - .10 + .17 * f * math.exp(-(a * a + b * b) * 7) + .014 * rg.random(), z + b) for a in g] for b in g]); Y.mesh(top(S_, col), 'fill', fix=False, sharp=180)
        for sx in (1, -1):
            for sz in (1, -1): c = V(x + sx * .41, h, z + sz * .41); Y.mesh(sweep(smoothline([c + V(sx * .01, -.10, 0), c + V(sx * .03, .10, 0), c + V(-sx * .02, .24, sz * .03), c + V(-sx * .10, .12, sz * .02), c + V(-sx * .12, -.06, 0)], 16), [(-.024, -.0016), (.024, -.0016), (.024, .0016), (-.024, .0016)], 'BAG:.05,.13,.34', up=(0, 0, sz)), 'bag handle')
def heap(Y, w, d, h, mat, seed, rocks=40, rock='STONE:.24,.20,.15', n=44):
    """tipped from a dumper: a few cones run together, slumped, rills down it, lumps rolled to the foot"""
    rs = np.random.default_rng(seed); cs = [(rs.uniform(-.55, .55) * w, rs.uniform(-.35, .35) * d, rs.uniform(.65, 1.0) * h) for _ in range(4 if h > 1 else 2)]; nz = max(16, int(n * d / w)); from scipy.ndimage import gaussian_filter as gf; N1 = gf(rs.normal(size=(nz, n)), 1.1); N1 /= N1.std(); N2 = gf(rs.normal(size=(nz, n)), 3.0); N2 /= N2.std(); xs, zs = np.linspace(-w * 1.15, w * 1.15, n), np.linspace(-d * 1.15, d * 1.15, nz); Gx, Gz = np.meshgrid(xs, zs); H = np.zeros_like(Gx); sl = .70
    for cx, cz, ch in cs: r = np.hypot(Gx - cx, (Gz - cz) * 1.05) + .10 * h * N2; q = ch - r * sl; H = np.logaddexp(H * 7 / h, q * 7 / h) * h / 7
    edge = np.minimum(1, np.minimum(1.15 - np.abs(Gx) / w, 1.15 - np.abs(Gz) / d) / .22).clip(0, 1); H = (H - H[0, 0]) * edge + .030 * h ** .5 * N1 * (H > .05) * edge - .03 * (1 - (H > .04)); P = np.stack([Gx + .02 * N2 * edge, H, Gz + .02 * N1 * edge], -1); Y.mesh(top(P, mat), 'heap', fix=False, sharp=180); m = M()
    for _ in range(rocks): a = rs.uniform(0, 6.283); k = rs.uniform(.72, 1.12); x, z = w * k * math.cos(a), d * k * math.sin(a); i, j = int(np.clip((x / w / 1.15 + 1) / 2 * (n - 1), 0, n - 1)), int(np.clip((z / d / 1.15 + 1) / 2 * (nz - 1), 0, nz - 1)); s = rs.uniform(.03, .11) * (1.4 if h > 1.5 else .8); q = block(s, s * rs.uniform(.5, .8), s * rs.uniform(.6, 1), r=s * .35, m=rock); q.v = q.v * (1 + .18 * rs.normal(size=q.v.shape)); m = m + q.at((x, max(0, H[j, i]) + s * .25, z), rot(1, rs.uniform(0, 360)) @ rot(0, rs.uniform(-40, 40)))
    Y.mesh(m, 'lumps', sharp=45)
def spoil(Y): heap(Y, 6.2, 3.8, 2.7, 'SOIL:.115,.074,.045', 3, 90, 'SOIL:.13,.085,.052', 76)
def spoil2(Y): heap(Y, 2.6, 1.6, 1.0, 'SOIL:.120,.078,.048', 8, 46, 'SOIL:.13,.085,.052', 46)
def topsoil(Y): heap(Y, 4.6, 3.0, 1.9, 'SOIL:.062,.042,.028', 14, 50, 'SOIL:.07,.048,.032', 60)
def stoneheap(Y): heap(Y, 2.9, 2.2, 1.35, 'STONE:.33,.315,.285', 5, 90, 'STONE:.33,.315,.285', 54)
def sandheap(Y): heap(Y, 1.9, 1.6, .85, 'SAND:.46,.33,.17', 21, 0, n=44); Y.mesh(block(.13, .012, .15, r=.006, m='METAL').at((.9, .62, .6), rot(1, 30) @ rot(0, 58)), 'shovel'); a = V(.86, .75, .52); Y.tube([a, a + V(-.16, .88, -.28)], .016, W('Y'), 12); Y.bend([a + V(-.16, .88, -.28), a + V(-.24, .96, -.24), a + V(-.10, 1.0, -.33), a + V(-.16, .88, -.28)], .012, .03, 'PLASTIC')
def drum(Y): [Y.turn([(-.03, .05), (-.03, .62), (.0, .62), (.0, .05), (-.03, .05)], (s * .30, .62, 0), (1, 0, 0), 'WOODY:.36,.25,.14', 40) for s in (1, -1)]; Y.turn([(-.29, 0), (-.29, .28), (.29, .28), (.29, 0)], (0, .62, 0), (1, 0, 0), W('X', OLDPINE), 28); Y.mesh(sum((lathe([(x - .019, r), (x - .013, r + .013), (x, r + .019), (x + .013, r + .013), (x + .019, r)], 44, 0, 'CABLE:.018,.018,.019') for r in (.28,) for x in np.arange(-.27, .28, .0385)), M()).at((0, .62, 0)), 'cable', sharp=70); [Y.bolts([(s * .30 + s * .001, .62 + .20 * math.sin(a), .20 * math.cos(a)) for a in np.arange(6) * 1.047], (s, 0, 0), .011) for s in (1, -1)]; [Y.turn([(0, .0), (0, .05), (.004, .05), (.004, .0)], (s * .30, .62, 0), (s, 0, 0), 'MESHY', 20) for s in (1, -1)]
def rebar(Y): [timber(Y, (x - .045, 0, -.5), (x + .045, .08, .5), OLDPINE) for x in (-1.6, 1.6)]; Y.mesh(sum((tubeq([(-2.4, .09 + .009 * j + .004, z), (2.4, .09 + .009 * j + .004, z)], .004, 5, 'TRACK') for j in range(5) for z in np.linspace(-.9, .9, 10)), M()), 'mesh sheet', sharp=80); Y.mesh(sum((tubeq([(x, .098 + .009 * j + .004, -1.0), (x, .098 + .009 * j + .004, 1.0)], .004, 5, 'TRACK') for j in range(5) for x in np.linspace(-2.3, 2.3, 24)), M()), 'mesh sheet', sharp=80)
def scafrack(Y):
    for x in (-1.5, 1.5): Y.bend([(x, 1.15, -.55), (x, .10, -.55), (x, .10, .55), (x, 1.15, .55)], .024, .03, 'PAINT:.50,.05,.03'); Y.box((x - .05, 0, -.58), (x + .05, .08, .58), 'PAINT:.50,.05,.03', .006)
    Y.mesh(sum((lathe([(-3 + e, .020), (-3 + e, .0242), (3 + e, .0242), (3 + e, .020)], 12, 0, 'GALV').at((0, .15 + .0455 * j, (i - 9.5 + .5 * (j % 2)) * .0505)) for j in range(13) for i in range(20) for e in (rg.normal() * .05,)), M()), 'tubes', sharp=50); Y.box((1.9, 0, .7), (2.5, .42, 1.2), 'PAINT:.05,.05,.05', .01) if False else None
def barrow(Y):
    c = 'PAINT:.02,.16,.07'; P = [[(x, y, z) for x, z in [(a + cx, b) for a, b in sq(w, d, .28, 32)]] for y, w, d, cx in ((.33, .20, .17, .02), (.345, .23, .20, .03), (.62, .44, .31, .06), (.63, .455, .325, .06))]; Y.mesh(loft(P, c, caps=False), 'tray', fix=False, sharp=60); Y.mesh(loft([[(x * .985 + .001, y + .004, z * .985) for x, y, z in r] for r in P], c, caps=False).flip(), 'tray in', fix=False, sharp=60); Y.mesh(M([tuple(p) for p in P[0]], [tuple(range(32))], c) + M([(x, y + .004, z) for x, y, z in P[0]], [tuple(range(32))[::-1]], c), 'tray floor', fix=False); Y.tube([P[3][i % 32] for i in range(33)], .011, c, 10)
    for s in (1, -1): Y.bend([(-.95, .62, s * .27), (-.35, .31, s * .22), (.50, .27, s * .09), (.78, .19, s * .06)], .017, .10, 'PAINT:.03,.03,.03'); Y.bend([(-.36, .32, s * .22), (-.40, .02, s * .25), (-.18, .02, s * .25), (-.10, .31, s * .20)], .015, .05, 'PAINT:.03,.03,.03'); Y.tube([(-.95, .62, s * .27), (-.83, .558, s * .26)], .022, 'RUBBER')
    Y.turn([(-.045, 0), (-.045, .09), (-.052, .13), (-.045, .18), (-.02, .195), (.02, .195), (.045, .18), (.052, .13), (.045, .09), (.045, 0)], (.78, .195, 0), (0, 0, 1), 'TYRE:.022,.022,.023', 36); Y.turn([(-.047, 0), (-.047, .09), (-.030, .085), (-.030, .02), (-.06, .02), (-.06, 0)], (.78, .195, 0), (0, 0, 1), 'PAINT:.50,.05,.03', 24); g = np.linspace(-1, 1, 14); Y.mesh(top(np.array([[(.06 + .40 * a, .53 + .10 * (1 - a * a) * (1 - b * b) + .02 * rg.random(), .28 * b) for a in g] for b in g]), 'CONCRETE:.30,.285,.255'), 'muck', fix=False, sharp=180)
def mixer(Y):
    """a little diesel site mixer, its drum crusted"""
    c = 'PAINT:.66,.20,.012'; a = math.radians(28); w = V(math.cos(a), math.sin(a), 0); Y.turn([(-.42, 0), (-.42, .20), (-.34, .34), (-.10, .40), (.12, .40), (.16, .405), (.40, .27), (.47, .22), (.48, .225), (.47, .205), (.30, .29), (.10, .37)], (0, 1.02, 0), w, c, 44); Y.turn([(.12, .395), (.14, .42), (.18, .42), (.20, .385)], (0, 1.02, 0), w, 'CAST', 44); Y.turn([(.12, .36), (-.10, .36), (-.30, .2), (-.30, 0)], (0, 1.02, 0), w, 'CONCRETE:.34,.32,.29', 32); [Y.mesh(block(.016, .022, .02, r=.004, m='CAST').at(V(0, 1.02, 0) + w * .16 + .425 * (math.cos(t) * V(-math.sin(a), math.cos(a), 0) + math.sin(t) * V(0, 0, 1)), rot(2, math.degrees(a))), 'tooth') for t in np.arange(40) * math.pi / 20]
    for s in (1, -1): Y.bend([(-.62, .18, s * .34), (-.30, .28, s * .40), (.0, .95, s * .46), (.35, .22, s * .42), (.62, .05, s * .42)], .026, .10, c); Y.turn([(-.035, 0), (-.035, .05), (.035, .05), (.035, 0)], (0, 1.0, s * .46), (0, 0, 1), 'CAST', 20); Y.turn([(-.05, 0), (-.05, .12), (-.058, .17), (-.05, .225), (-.02, .24), (.02, .24), (.05, .225), (.058, .17), (.05, .12), (.05, 0)], (-.62, .24, s * .44), (0, 0, 1), 'RUBBER', 34); Y.turn([(-.052, 0), (-.052, .115), (.052, .115), (.052, 0)], (-.62, .24, s * .44), (0, 0, 1), c, 20)
    Y.plate(box2(-.95, .42, -.40, .92, .06), -.26, .26, c, .03, 'xy', seg=3); [Y.box((-.955, .50 + .05 * i, -.18), (-.945, .525 + .05 * i, .18), 'MESHY', .002) for i in range(7)]; Y.turn([(-.02, .0), (-.02, .20), (.0, .21), (.02, .20), (.02, .19), (.005, .19), (.005, .02), (-.005, .02)], (.02, 1.0, .58), (0, 0, 1), 'PAINT:.05,.05,.05', 36); Y.turn([(0, 0), (0, .032), (.10, .032), (.11, 0)], (-.55, .92, .12), (0, 1, 0), 'EXHAUST', 18)
def silo(Y):
    """dry mortar: a steel silo on its frame, the mixer underneath, a pipe up for the tanker"""
    g = 'PAINT:.56,.57,.55'; Y.turn([(0, 0), (0, .14), (.10, .15), (1.30, 1.16), (1.36, 1.20), (1.40, 1.20), (1.43, 1.225), (1.47, 1.20), (3.0, 1.20), (3.03, 1.225), (3.07, 1.20), (4.5, 1.20), (4.53, 1.225), (4.57, 1.20), (4.72, 1.14), (4.90, .55), (4.95, 0)], (0, 1.75, 0), (0, 1, 0), g, 64, sharp=28)
    for a in (1, -1):
        for b in (1, -1): Y.box((a * 1.02 - .07, .02, b * 1.02 - .07), (a * 1.02 + .07, 4.0, b * 1.02 + .07), 'GALV', .010); Y.plate(box2(a * 1.02 - .22, b * 1.02 - .22, a * 1.02 + .22, b * 1.02 + .22, .02), 0, .025, 'GALV', .005, 'xz'); Y.bolts([(a * 1.02 + s * .15, .025, b * 1.02 + t * .15) for s in (1, -1) for t in (1, -1)], (0, 1, 0), .014); Y.plate(fillet([(.86, 3.5), (1.10, 3.2), (1.10, 4.0), (.95, 4.0)], .03), b * 1.02 - .01, b * 1.02 + .01, 'GALV', .003, 'xy', move=lambda q, a=a: q * [a, 1, 1])
        for y in (.55, 1.75): Y.box((-1.02, y, a * 1.02 - .04), (1.02, y + .10, a * 1.02 + .04), 'GALV', .006); Y.box((a * 1.02 - .04, y, -1.02), (a * 1.02 + .04, y + .10, 1.02), 'GALV', .006)
        Y.mesh(sweep([(-1.0, .65, a * 1.02), (1.0, 1.75, a * 1.02)], sq(.022, .022, .3, 12), 'GALV'), 'brace'); Y.mesh(sweep([(a * 1.02, .65, 1.0), (a * 1.02, 1.75, -1.0)], sq(.022, .022, .3, 12), 'GALV'), 'brace')
    c = 'PAINT:.62,.045,.022'; Y.turn([(-.45, 0), (-.45, .20), (.95, .20), (.95, 0)], (0, 1.22, 0), (1, 0, 0), c, 32); Y.box((-.20, 1.38, -.16), (.20, 1.80, .16), c, .02); Y.turn([(0, 0), (0, .15), (.36, .15), (.38, .12), (.38, 0)], (.95, 1.22, 0), (1, 0, 0), 'PAINT:.03,.10,.20', 28); boxes(Y, [((1.14, 1.22 + .152 * math.sin(t), .152 * math.cos(t)), (.16, .004, .004), 0) for t in np.arange(16) * .3927], 'PAINT:.03,.10,.20', .001); Y.turn([(0, .0), (0, .085), (.28, .075), (.28, .0)], (-.33, 1.06, 0), (0, -1, 0), 'RUBBER', 24); Y.box((1.02 - .09, 1.95, 1.10), (1.02 + .09, 2.35, 1.22), 'PAINT:.50,.50,.48', .012); Y.turn([(0, .0), (0, .022), (.02, .022), (.02, 0)], (1.02, 2.24, 1.22), (0, 0, 1), 'PAINT:.02,.30,.06', 16)
    Y.bend([(-1.30, .9, .30), (-1.30, 6.35, .30), (-.55, 6.62, .12)], .050, .28, 'GALV', 16); [Y.box((-1.34, y, .24), (-1.14, y + .05, .36), 'GALV', .005) for y in (2.9, 4.4, 5.9)]; Y.turn([(0, 0), (0, .068), (.05, .068), (.05, 0)], (-1.30, .88, .30), (0, -1, 0), 'CAST:.35,.24,.06', 20); [Y.bend([(x, 3.4, -1.22), (x, 6.3, -1.22), (x, 6.55, -.95)], .016, .1, 'GALV', 10) for x in (-.20, .20)]; [Y.tube([(-.20, y, -1.22), (.20, y, -1.22)], .012, 'GALV', 8) for y in np.arange(3.5, 6.3, .28)]; Y.box((1.0, .62, -.35), (1.75, .66, .35), 'GALV', .01) if False else None
def plank_path(Y): Y.plate(box2(-1.22, -.61, 1.22, .61, .01), 0, .018, 'PLY:.36,.27,.17', .002, 'xz')
def manhole(Y):
    """an access cover set to the height the road will be: brick collar, iron, a ramp of tarmac round it"""
    n = 40; P = [[((.95 if k == 0 else .60 if k == 1 else .46) * math.cos(a) * (1 + .05 * math.sin(a * 5 + k)), (0, .030, .052)[k], (.95 if k == 0 else .60 if k == 1 else .46) * math.sin(a) * (1 + .05 * math.cos(a * 4 + k))) for a in np.arange(n) * 2 * math.pi / n] for k in range(3)]; Y.mesh(loft(P, 'GRIP:.050,.050,.052', caps=False).flip(), 'ramp', fix=False, sharp=180); Y.plate(box2(-.375, -.375, .375, .375, .02), .0, .056, 'CAST:.040,.035,.031', .006, 'xz', holes=[circle(0, 0, .305, 40)]); Y.turn([(0, 0), (0, .298), (.050, .298), (.054, .294), (.054, 0)], (0, 0, 0), (0, 1, 0), 'CAST:.040,.035,.031', 48); Y.mesh(sum((block(.026, .0035, .009, r=.002, m='CAST:.055,.048,.042').at((a * .062, .0555, b * .062), rot(1, 90 * ((a + b) % 2))) for a in range(-4, 5) for b in range(-4, 5) if math.hypot(a, b) * .062 < .265), M()), 'studs'); [Y.turn([(0, 0), (.0005, .016), (.001, 0)], (s * .215, .0545, 0), (0, 1, 0), 'MESHY', 12) for s in (1, -1)]
def gully(Y): Y.plate(box2(-.235, -.25, .235, .25, .015), 0, .045, 'CAST:.040,.035,.031', .006, 'xz', holes=[box2(-.175 + .088 * i, -.19, -.175 + .088 * i + .052, .19, .012) for i in range(4)]); Y.box((-.2, -.03, -.21), (.2, .006, .21), 'MESHY', .002); P = [[(a * (1.55 - .5 * k), .038 * k, b * (1.55 - .5 * k)) for a, b in sq(.30, .32, .3, 32)] for k in (0, 1)]; Y.mesh(loft(P, 'GRIP:.050,.050,.052', caps=False).flip(), 'ramp', fix=False)
def ducts(Y):
    for x, c, h in ((-.18, 'POLY:.45,.03,.02', .62), (-.06, 'POLY:.03,.10,.42', .50), (.06, 'POLY:.62,.42,.02', .58), (.19, 'POLY:.05,.05,.05', .44), (.30, 'POLY:.03,.28,.09', .55)): Y.turn([(0, 0), (0, .034), (h, .034), (h, .029), (h - .06, .028), (h - .06, 0)], (x, 0, rg.normal() * .03), (rg.normal() * .05, 1, rg.normal() * .05), c, 20); Y.mesh(tubeq(smoothline([(x, h - .05, 0), (x + .02, h + .10, .02), (x + .09, h + .12, .05), (x + .12, h - .05, .07)], 12), .003, 5, 'POLY:.10,.25,.55'), 'draw cord')
def stub(Y): Y.turn([(0, 0), (0, .068), (.95, .068), (1.0, .05), (5.0, .034), (5.02, .034), (5.02, 0)], (0, 0, 0), (0, 1, 0), 'GALV', 24); Y.plate(box2(-.035, .45, .035, .80, .01), .060, .071, 'GALV', .003, 'xy'); P = []; [P.append([(a * (1 + .25 * math.sin(i * 2.1 + y * 5)), 4.55 + y, b * (1 + .25 * math.cos(i * 1.7 + y * 4))) for i, (a, b) in enumerate(round_(r, 22))]) for y, r in ((0, .045), (.06, .09), (.30, .11), (.52, .085), (.62, .03))]; Y.mesh(loft(P, 'WRAP:.03,.03,.035'), 'bag', sharp=180)
def marks(n):
    def f(Y): Y.mesh(quad((0, .003, 0), (-1, 0, 0), (0, 0, 1), .62, .62, 'DECAL', uv(n)), 'mark', fix=False)
    return f
def wheelwash(Y):
    """where the wagons get hosed: a grid in a tray, a washer on a trolley"""
    for s in (1, -1): Y.box((-2.6, 0, s * 1.35 - .08), (2.6, .16, s * 1.35 + .08), 'CONCRETE:.34,.33,.31', .015)
    Y.box((-2.6, 0, -1.3), (2.6, .05, 1.3), 'CONCRETE:.24,.225,.20', .01); boxes(Y, [((-2.5 + .125 * i, .085, 0), (.030, .030, 1.25), 0) for i in range(41)], 'GALV', .005); Y.plate(box2(-.30, .30, .35, .78, .05), 1.75, 2.25, 'PAINT:.62,.36,.01', .03, 'xy', seg=3); [Y.turn([(-.04, 0), (-.04, .11), (-.03, .15), (.03, .15), (.04, .11), (.04, 0)], (x, .15, 2.0 + s * .30), (0, 0, 1), 'RUBBER', 26) for x in (-.20,) for s in (1, -1)]; Y.bend([(.30, .35, 1.80), (.55, .95, 1.80), (.55, .95, 2.20), (.30, .35, 2.20)], .016, .06, 'DARK'); Y.hose([(-.30, .5, 2.0), (-.7, .25, 2.1), (-1.0, .03, 2.3), (-.5, .03, 2.6), (.2, .03, 2.5), (.0, .03, 2.9), (-.9, .03, 2.8), (-1.5, .03, 2.2), (-1.7, .05, 1.7)], .012); Y.tube([(-1.7, .05, 1.7), (-2.35, .10, 1.55)], .011, 'METAL')
MAKES = dict(pillar=pillar, pillar2=lambda Y: pillar(Y, 'Otter Bank', 'Residents only'), cross=cross, pub_board=pub_board, inn_sign=inn_sign, buffer=buffer, shoring=shoring, sign_closed=lambda Y: floorsign(Y, 'closed'), sign_ahead=lambda Y: floorsign(Y, 'ahead'), sign_divert=lambda Y: floorsign(Y, 'divert'), **{'board_' + k: (lambda Y, k=k: post_sign(Y, 'w_' + k, 1.8, .9, 1.55, print__=True)) for k in ('hsw', 'cw', 'ce', 'tp', 'by')}, heras=heras, heras_sign=heras_sign, heras_net=heras_net, heras_gate=heras_gate, barrier=barrier, water_r=waterwall, water_w=waterwall_w, cone=cone, cone_down=cone_down, hoard_a=hoard_a, hoard_b=hoard_b, hoard=hoarding, monolith=monolith, safety=safety, sign_deliver=sign_deliver, sign_heid=sign_heid, sign_walk=sign_walk, sign_ten=sign_ten, salesboard=salesboard, flag=flag, flag2=flag2, plot_sold=plotpost, plot_sale=plotsale, roadworks=roadworks, offices=offices, cabin=lambda Y: cabin(Y, 0, 'PAINT:.10,.11,.11', .2), store=store, store2=store2, skip=skip, skip_empty=lambda Y: skip(Y, 0), netty=netty, generator=generator, bowser=bowser, light_tower=light_tower, bricks=bricks, bricks2=bricks2, blocks=blocks, lintels=lintels, trusses=trusses, joists=joists, insulation=insulation, tiles=tiles, windows=windows, pipes=pipes, rings=rings, kerbs=kerbs, bulkbags=bulkbags, spoil=spoil, spoil2=spoil2, topsoil=topsoil, stoneheap=stoneheap, sandheap=sandheap, drum=drum, rebar=rebar, scafrack=scafrack, barrow=barrow, mixer=mixer, silo=silo, manhole=manhole, gully=gully, ducts=ducts, stub=stub, wheelwash=wheelwash, mark1=marks('m1'), mark2=marks('m2'), mark3=marks('m3'), mark4=marks('m4'), mark5=marks('m5'))
