"""The photographs on Brack's posters: our own made things, lit like an advert and shot in Blender. python3 shots.py <name…> [-n samples] -> /tmp/shots/<name>.png; posters.py sets the type and prints them.
Positions are as the camera sees them: (right, up, towards you), metres."""
import sys, os, math, random; W = os.path.dirname(os.path.abspath(__file__)) + '/../../Vehicles/workshop'; sys.path.insert(0, W); import bpy, numpy as np
from mathutils import Vector, Matrix, Euler
import finish, yard, goods as Gd, sheds, home, trade, trade2, dress, fittings, goods_art, trade_art
from yard import lathe, loft, tubeq, rot, V, M, box2
from trade import soft, bit, rod, ring, curve, smoothline, CHROME
ALL = {**fittings.MAKES, **Gd.MAKES, **sheds.MAKES, **home.MAKES, **trade.MAKES, **trade2.MAKES}
Gd.around.__defaults__ = (72, 'POSTER'); Gd.turnm.__defaults__ = (72,); Gd.packet.__defaults__ = (.15, .205, .055, .014, 34, 0)
class Tinted(dict):
    def __missing__(s, k):
        b, c = (k.split(':') + [''])[:2]; m = (s[b] if dict.__contains__(s, b) else s['PAINT']).copy(); m.name = k; v = [float(q) for q in c.split(',')] if c else list(yard.LIKE.get(b, (.3, .3, .3)))[:3]; p = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if p: [m.node_tree.links.remove(l) for l in list(p.inputs['Base Color'].links)]; p.inputs['Base Color'].default_value = (*v, 1)
        s[k] = m; return m
S = None
def node(name, col, rough=.5, metal=0, coat=0, sss=0, bump=None, em=0, trans=0, ior=1.45, vary=0):
    """a material: bump = (scale, strength, metres), vary = how blotchy its colour is"""
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; I = b.inputs; I['Base Color'].default_value = (*col, 1); I['Roughness'].default_value = rough; I['Metallic'].default_value = metal; I['Coat Weight'].default_value = coat; I['Coat Roughness'].default_value = .06; I['IOR'].default_value = ior; I['Transmission Weight'].default_value = trans; L = nt.links.new
    if sss: I['Subsurface Weight'].default_value = sss; I['Subsurface Radius'].default_value = (.02, .009, .004)
    if em: I['Emission Color'].default_value = (*col, 1); I['Emission Strength'].default_value = em
    tc = nt.nodes.new('ShaderNodeTexCoord')
    if vary: n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 9; n.inputs['Detail'].default_value = 8; L(tc.outputs['Object'], n.inputs['Vector']); h = nt.nodes.new('ShaderNodeValToRGB'); h.color_ramp.elements[0].position = .3; h.color_ramp.elements[1].position = .72; h.color_ramp.elements[0].color = (*[c * (1 - vary) for c in col], 1); h.color_ramp.elements[1].color = (*[min(1, c * (1 + vary * .5)) for c in col], 1); L(n.outputs[0], h.inputs[0]); L(h.outputs[0], I['Base Color'])
    if bump: n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = bump[0]; n.inputs['Detail'].default_value = 6; L(tc.outputs['Object'], n.inputs['Vector']); u = nt.nodes.new('ShaderNodeBump'); u.inputs['Strength'].default_value = bump[1]; u.inputs['Distance'].default_value = bump[2]; L(n.outputs[0], u.inputs['Height']); L(u.outputs[0], I['Normal'])
    return m
def label(sheet, kind='gloss'):
    """printed things: sharp ink under lacquer; foil creases, paper doesn't"""
    m = bpy.data.materials.new('print ' + sheet + kind); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; L = nt.links.new; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load('/tmp/%s.png' % sheet, check_existing=True); t.interpolation = 'Cubic'; L(t.outputs[0], b.inputs['Base Color']); I = b.inputs; I['Roughness'].default_value = dict(gloss=.26, foil=.30, can=.22, card=.45)[kind]; I['Metallic'].default_value = dict(gloss=0, foil=.35, can=.55, card=0)[kind]; I['Coat Weight'].default_value = .4 if kind != 'card' else .08
    if kind == 'foil': tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1, 1, .35); L(tc.outputs['Object'], mp.inputs[0]); n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 26; n.inputs['Detail'].default_value = 3; n.inputs['Distortion'].default_value = 1.2; L(mp.outputs[0], n.inputs['Vector']); u = nt.nodes.new('ShaderNodeBump'); u.inputs['Strength'].default_value = .55; u.inputs['Distance'].default_value = .012; L(n.outputs[0], u.inputs['Height']); L(u.outputs[0], I['Normal'])
    return m
class Shot:
    def __init__(s, w=880, h=1244):
        bpy.ops.wm.read_factory_settings(use_empty=True); s.sc = bpy.context.scene; finish.HERE = '/tmp'; s.base = Tinted(yard.finishes(finish.materials((.3, .3, .3)), finish)); s.w, s.h = w, h; s.k = 0; sc = s.sc; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 8; sc.cycles.caustics_reflective = sc.cycles.caustics_refractive = False; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; s.sky(0, 0, 0)
    def sky(s, r, g, b, k=1.): w = bpy.data.worlds.new('w'); s.sc.world = w; w.use_nodes = True; q = w.node_tree.nodes['Background']; q.inputs[0].default_value = (r, g, b, 1); q.inputs[1].default_value = k
    def hdri(s, name='studio', k=.3, turn=0):
        s.sky(1, 1, 1, k); nt = s.sc.world.node_tree; e = nt.nodes.new('ShaderNodeTexEnvironment'); d = '/usr/local/lib/python3.13/dist-packages/bpy/5.3/datafiles/studiolights/world'; e.image = bpy.data.images.load(os.path.join(d, name + '.exr')); mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Rotation'].default_value = (0, 0, math.radians(turn)); tc = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(tc.outputs['Generated'], mp.inputs[0]); nt.links.new(mp.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], nt.nodes['Background'].inputs[0])
    def put(s, what, at=(0, 0, 0), turn=0, k=1, sheet=None, kind=None, tip=0, roll=0, mats=None):
        """a made thing (its name) or a mesh; turn about its foot, tip towards you, roll to the right"""
        s.k += 1; Y = yard.Yard('y%d' % s.k); Y.mats = s.base; (ALL[what](Y) if isinstance(what, str) else what(Y) if callable(what) else Y.mesh(what, 'thing', fix=False, sharp=40)); sh = sheet or ('trade' if isinstance(what, str) and what.startswith('trade.') else 'home' if isinstance(what, str) and what.startswith('home.') else 'goods'); lb = label(sh, kind or 'gloss')
        R = Matrix.Translation(Vector((-at[0], at[2], at[1]))) @ Euler((math.radians(-tip), math.radians(roll), math.radians(-turn)), 'YXZ').to_matrix().to_4x4() @ Matrix.Scale(k, 4)
        for o in list(Y.col.objects):
            o.matrix_world = R @ o.matrix_world; me = o.data
            for i, m in enumerate(me.materials):
                n = m.name.split('.0')[0] if m else ''
                if m and m.name.startswith(('POSTER', 'CLOTH')): me.materials[i] = lb
                if mats and m: q = next((v for a, v in mats.items() if m.name.startswith(a)), None); q and me.materials.__setitem__(i, q)
        return Y
    def mesh(s, v, f, mat, smooth=True, sub=0): me = bpy.data.meshes.new('m'); me.from_pydata([(-x, z, y) for x, y, z in v], [], f); me.materials.append(mat); me.polygons.foreach_set('use_smooth', [smooth] * len(f)); o = bpy.data.objects.new('m', me); s.sc.collection.objects.link(o); me.update(); sub and setattr(o.modifiers.new('s', 'SUBSURF'), 'render_levels', sub); return o
    def floor(s, mat, y=0, r=12, back=None, bend=1.0):
        """a sweep: floor curving up into the backdrop"""
        if back is None: return s.mesh([(-r, y, r), (r, y, r), (r, y, -r), (-r, y, -r)], [(0, 1, 2, 3)], mat)
        P = [(r, 0)] + [(back + bend - bend * math.sin(a), bend - bend * math.cos(a)) for a in np.linspace(0, math.pi / 2, 16)] + [(back, r)]; v = [(x, y + h, z) for z, h in P for x in (-r, r)]; return s.mesh(v, [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(len(P) - 1)], mat)
    def wall(s, mat, z, r=12): return s.mesh([(-r, -r, z), (r, -r, z), (r, r, z), (-r, r, z)], [(0, 1, 2, 3)], mat)
    def aim(s, o, at, to): a, t = Vector((-at[0], at[2], at[1])), Vector((-to[0], to[2], to[1])); o.location = a; o.rotation_euler = (t - a).to_track_quat('-Z', 'Y').to_euler()
    def area(s, at, to, w, h, watts, col=(1, 1, 1), seen=False): l = bpy.data.lights.new('a', 'AREA'); l.shape = 'RECTANGLE'; l.size = w; l.size_y = h; l.energy = watts; l.color = col; o = bpy.data.objects.new('a', l); s.sc.collection.objects.link(o); s.aim(o, at, to); o.visible_camera = seen; return o
    def spot(s, at, to, deg, watts, col=(1, 1, 1), soft=.05, blend=.5): l = bpy.data.lights.new('s', 'SPOT'); l.energy = watts; l.color = col; l.spot_size = math.radians(deg); l.spot_blend = blend; l.shadow_soft_size = soft; o = bpy.data.objects.new('s', l); s.sc.collection.objects.link(o); s.aim(o, at, to); return o
    def sun(s, frm, k, col=(1, .95, .88), soft=1.5): l = bpy.data.lights.new('sun', 'SUN'); l.energy = k; l.color = col; l.angle = math.radians(soft); o = bpy.data.objects.new('sun', l); s.sc.collection.objects.link(o); s.aim(o, frm, (0, 0, 0))
    def haze(s, d=.03, col=(1, 1, 1), r=6):
        m = bpy.data.materials.new('haze'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); o = nt.nodes.new('ShaderNodeOutputMaterial'); v = nt.nodes.new('ShaderNodeVolumeScatter'); v.inputs['Density'].default_value = d; v.inputs['Color'].default_value = (*col, 1); v.inputs['Anisotropy'].default_value = .35; nt.links.new(v.outputs[0], o.inputs['Volume']); bpy.ops.mesh.primitive_cube_add(size=r * 2); bpy.context.object.data.materials.append(m)
    def shoot(s, name, at, to, fov, n=72, focus=None, f=None, exp=0):
        c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.sc.collection.objects.link(c); s.sc.camera = c; s.aim(c, at, to); c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(fov); c.data.clip_start = .005
        if f: c.data.dof.use_dof = True; c.data.dof.focus_distance = math.dist(at, focus or to); c.data.dof.aperture_fstop = f
        r = s.sc.render; r.resolution_x, r.resolution_y = s.w, s.h; s.sc.cycles.samples = n; s.sc.view_settings.exposure = exp; r.image_settings.file_format = 'PNG'; os.makedirs('/tmp/shots', exist_ok=True); r.filepath = '/tmp/shots/%s.png' % name; bpy.ops.render.render(write_still=True)
# ---- things only a photograph needs
def crisp_(R, r=.030):
    n = 13; a = R.uniform(.5, 1.1); P = []
    for i in range(n):
        for j in range(25): t = j * math.tau / 24; q = r * (i / (n - 1)) * (1 + .05 * math.sin(3 * t + a * 9)); x, z = q * math.cos(t) * 1.18, q * .86 * math.sin(t); P.append((x, 7.5 * a * (x * x - .8 * z * z) + .0005 * math.sin(x * 300 + 2 * math.sin(z * 90)), z))
    return P, [(i * 25 + j, i * 25 + j + 1, (i + 1) * 25 + j + 1, (i + 1) * 25 + j) for i in range(n - 1) for j in range(24)]
def crisps(s, pts, seed=4, k=1.0):
    R = random.Random(seed); mat = node('crisp', (.84, .42, .045), .36, coat=.15, sss=.08, bump=(420, .7, .0012), vary=.35); 
    for x, y, z in pts:
        P, F = crisp_(R); E = Euler([R.uniform(0, 6.3) for _ in range(3)]).to_matrix(); o = s.mesh([tuple(E @ Vector(p) * k + Vector((x, y, z))) for p in P], F, mat); q = o.modifiers.new('t', 'SOLIDIFY'); q.thickness = .0016
def beads(s, r, y0, y1, n=900, seed=2, at=(0, 0, 0)):
    """cold: drops of water on something round"""
    R = random.Random(seed); m = node('water', (1, 1, 1), .02, trans=1, ior=1.33); bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=8, radius=1); b = bpy.context.object; me = b.data; me.materials.append(m); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); bpy.data.objects.remove(b)
    for _ in range(n):
        a = R.uniform(-1.75, 1.75); y = R.uniform(y0, y1); q = R.random() ** 3.2 * .0013 + .0003; o = bpy.data.objects.new('bead', me); o.location = (-(at[0] + r * math.sin(a)), at[2] + r * math.cos(a), at[1] + y); o.scale = (q, q, q * R.uniform(1, 1.5)); o.rotation_euler = (0, 0, a); o.scale = (q, q * .55, q * 1.2); s.sc.collection.objects.link(o)
def boards(s, col=(.20, .105, .045), y=0, across=False, w=.16, wall=None, rough=.45):
    """planks, each its own"""
    R = random.Random(8)
    for i in range(-14, 15):
        m = bpy.data.materials.new('plank'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; L = nt.links.new; tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1.2, 14, 14) if across else (14, 1.2, 14); mp.inputs['Location'].default_value = (R.uniform(0, 9), R.uniform(0, 9), 0)
        if wall is not None: mp.inputs['Scale'].default_value = (14, 14, 1.2)
        n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 3.2; n.inputs['Detail'].default_value = 9; n.inputs['Distortion'].default_value = .9; h = nt.nodes.new('ShaderNodeValToRGB'); q = R.uniform(.75, 1.25); h.color_ramp.elements[0].position = .32; h.color_ramp.elements[1].position = .70; h.color_ramp.elements[0].color = (*[c * .28 * q for c in col], 1); h.color_ramp.elements[1].color = (*[c * 1.25 * q for c in col], 1); L(tc.outputs['Object'], mp.inputs[0]); L(mp.outputs[0], n.inputs['Vector']); L(n.outputs[0], h.inputs[0]); L(h.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = rough; u = nt.nodes.new('ShaderNodeBump'); u.inputs['Strength'].default_value = .5; u.inputs['Distance'].default_value = .002; L(n.outputs[0], u.inputs['Height']); L(u.outputs[0], b.inputs['Normal'])
        bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object; o.data.materials.append(m); d = w - .003; o.location, o.scale = ((0, i * w, y - .015), (8, d, .03)) if across else ((i * w, 0, y - .015), (d, 8, .03))
        if wall is not None: o.location, o.scale = (i * w, wall - .015, 1), (d, .03, 8)
        e = o.modifiers.new('e', 'BEVEL'); e.width = .003; e.segments = 2
def tyre(r=.33, w=.20, rim=.235):
    p = [(-w * .42, rim), (-w * .50, rim + .012), (-w * .54, (r + rim) / 2), (-w * .48, r - .016), (-w * .40, r - .003)]; g = [-w * .24, 0, w * .24]; mid = []
    for x in g: mid += [(x - .006, r), (x - .005, r - .008), (x + .005, r - .008), (x + .006, r)]
    return lathe(p + mid + [(-a, b) for a, b in p[::-1]], 110, 2, 'RUBBER', True)
def wheel_(st, c): return trade.alloy(st, .235, .18, c) + tyre() if False else (trade.alloy(st, .238, .19, c), tyre())
SHOTS = {}
def shot(f): SHOTS[f.__name__.rstrip('_')] = f; return f
@shot
def cola(n):
    s = Shot(); s.hdri('studio', .22); red = node('red', (.42, .004, .008), .5); s.floor(node('wet', (.30, .003, .006), .08, coat=1, bump=(38, .25, .004)), back=-1.1); s.put('it.cola', (0, 0, 0), turn=6, k=1, kind='can'); s.put('it.cola', (-.092, 0, -.13), turn=-22, kind='can'); s.put('it.cola', (.098, 0, -.16), turn=30, kind='can'); beads(s, .0333, .012, .102, 1100)
    ice = node('ice', (.93, .97, 1), .05, trans=1, ior=1.31, bump=(60, .5, .003)); R = random.Random(3)
    for x, y, z, k in ((-.062, .015, .050, .030), (.060, .016, .046, .032), (.022, .013, .075, .026), (-.100, .014, .012, .028), (.112, .014, -.015, .028), (-.028, .012, .082, .024), (.092, .040, .030, .024)):
        bpy.ops.mesh.primitive_cube_add(size=k); o = bpy.context.object; o.location = (-x, z, y); o.rotation_euler = [R.uniform(-.5, .5) for _ in range(2)] + [R.uniform(0, 3)]; o.data.materials.append(ice); e = o.modifiers.new('e', 'BEVEL'); e.width = .005; e.segments = 4
    s.area((-.5, .45, .35), (0, .06, 0), .25, .8, 9); s.area((.55, .35, .1), (0, .06, 0), .12, .7, 8, (1, .9, .85)); s.area((0, .7, -.7), (0, .1, 0), .9, .3, 10, (1, .35, .3)); s.spot((0, .9, -.3), (0, .25, -1.1), 90, 7, (1, .2, .15), .2); s.shoot('cola', (0, .085, .47), (0, .083, 0), 27, n, focus=(0, .06, .034), f=5.6)
@shot
def crisp(n):
    s = Shot(); s.hdri('studio', .35); s.floor(node('yel', (.92, .50, .002), .6), y=-.3, back=-.8); s.put('it.cr_salt', (0, .0, 0), turn=-10, roll=7, k=1, kind='foil'); R = random.Random(11); pts = []
    for i in range(46): a = R.uniform(0, 6.28); q = R.uniform(.125, .26); pts.append((q * .74 * math.cos(a), .105 + q * math.sin(a) * 1.02, R.uniform(-.16, .15)))
    pts = [p for p in pts if not (abs(p[0]) < .085 and .0 < p[1] < .215 and p[2] > -.03)]; crisps(s, pts); s.area((-.5, .6, .6), (0, .1, 0), .5, .5, 11); s.area((.6, .2, .35), (0, .1, 0), .25, .6, 5, (1, .85, .6)); s.area((0, .5, -.55), (0, .1, 0), .8, .3, 7); s.shoot('crisp', (.02, .10, .78), (0, .105, 0), 28, n, focus=(0, .1, .03), f=4)
@shot
def brew(n):
    s = Shot(); s.hdri('interior', .25, 90); boards(s, across=True); blue = node('glaze', (.030, .075, .16), .16, coat=1, bump=(30, .12, .002), vary=.25); s.put(home.mug('CHINA'), (0, 0, 0), turn=-148, mats={'CHINA': blue, 'POLY': blue, 'GLOSS': blue}); s.mesh([(.0355 * math.cos(a), .079, .0355 * math.sin(a)) for a in np.linspace(0, math.tau, 48, False)], [tuple(range(48))], node('tea', (.26, .085, .018), .04, coat=1), False); s.put('it.biscuits', (.10, 0, -.11), turn=-24, kind='foil'); s.put('it.tea', (-.13, 0, -.17), turn=14, kind='card'); bis = node('biscuit', (.48, .25, .085), .8, bump=(140, .6, .002), vary=.35)
    for x, y, z, tp in ((.092, .006, .055, 0), (.098, .0175, .050, 4), (.040, .012, .088, 14)): s.put(lathe([(-.0055, 0), (-.0055, .030), (-.003, .033), (.003, .033), (.0055, .030), (.0055, 0)], 40, 1, 'CLAY'), (x, y, z), mats={'CLAY': bis}, tip=tp)
    s.area((-1.0, .9, -.5), (0, .05, 0), .5, .8, 62, (1, .83, .60)); [s.mesh([(-.75 + .0, .55 + .1 * i, -.5), (-.55, .55 + .1 * i, -.2), (-.55, .565 + .1 * i, -.2), (-.75, .565 + .1 * i, -.5)], [(0, 1, 2, 3)], node('bar', (.01, .01, .01))) for i in range(4)]; s.area((.8, .5, .8), (0, .05, 0), .6, .6, 2.5, (.7, .82, 1)); s.wall(node('kit', (.16, .20, .19), .8), -2); s.shoot('brew', (.06, .21, .47), (0, .068, 0), 30, n, focus=(0, .07, .035), f=2.8, exp=.9)
@shot
def loud(n):
    s = Shot(); s.sky(.004, .004, .006); s.floor(node('wet', (.008, .008, .010), .10, coat=1, bump=(9, .28, .01))); a, t = wheel_('split', 'METAL:.55,.34,.13'); R_ = rot(0, 0); s.put(a, (0, .33, 0), turn=-26); s.put(t, (0, .33, 0), turn=-26); disc = lathe([(-.012, .07), (-.012, .165), (.012, .165), (.012, .07)], 90, 2, 'METAL:.35,.35,.35', True); s.put(disc.at((0, 0, -.03)), (0, .33, 0), turn=-26); s.put(soft(.10, .17, .09, .02, 'PAINT:.55,.01,.012', 8).at((.14, .02, -.02)), (0, .33, 0), turn=-26)
    s.area((-1.1, 1.0, .9), (0, .3, 0), .12, 1.6, 26); s.area((1.2, .8, -.1), (0, .3, 0), .10, 1.6, 26, (1, .03, .03)); s.area((0, 1.6, -.9), (0, .3, 0), 1.6, .12, 22, (1, .05, .05)); s.area((-.5, 1.3, 1.5), (0, .3, 0), .5, .25, 16); s.area((.3, .1, 1.6), (0, .3, 0), 1.2, .05, 3, (.6, .75, 1)); s.haze(0.006); s.shoot('loud', (.10, .36, 1.75), (0, .34, 0), 29, n, f=5.6, focus=(0, .33, .1), exp=.3)
@shot
def graft(n):
    s = Shot(); s.hdri('interior', .12, 40); boards(s, (.23, .13, .06), across=True, w=.19, rough=.6); s.put('furn.drill', (-.03, .0, .0), turn=38, k=1.0); R = random.Random(4); steel, brass = node('st', (.55, .55, .56), .25, 1), node('br', (.72, .46, .14), .28, 1)
    for i in range(34):
        x, z = R.uniform(-.22, .24), R.uniform(.03, .22); m = brass if i % 2 else steel; th = [(y, .0019 + .0007 * ((j % 2))) for j, y in enumerate(np.linspace(.004, .032, 30))]; s.put(lathe([(-.0035, 0), (-.0035, .0042), (-.001, .0042), (.004, .0019)] + th + [(.038, 0)], 14, 1, 'X').at((0, 0, 0), rot(2, 90)), (x, .0035, z), turn=R.uniform(0, 360), mats={'X': m})
    curl = node('shaving', (.50, .30, .13), .7)
    for i in range(16): x, z = R.uniform(-.2, .22), R.uniform(-.12, .2); q = R.uniform(.006, .012); P = [(x + q * math.cos(a) * (1 + a * .06), .004 + q + q * math.sin(a), z + .002 * a) for a in np.linspace(0, 9, 40)]; s.mesh([(a, b, c + d) for a, b, c in P for d in (0, .009)], [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(39)], curl)
    s.put('furn.toolbox', (.30, 0, -.46), turn=-18); s.area((-.9, .8, .1), (0, .1, 0), .35, .5, 26, (1, .80, .55)); s.area((.9, .6, -.6), (0, .1, 0), .3, .8, 20, (.5, .7, 1)); s.wall(node('w', (.03, .035, .04), .9), -2); s.shoot('graft', (.02, .30, .68), (0, .085, 0), 31, n, focus=(0, .09, .04), f=3.5, exp=.2)
@shot
def lamp(n):
    s = Shot(); s.sky(.002, .004, .004); s.floor(node('tray', (.02, .022, .022), .35), y=0); leaf = {}
    for x, z in ((-.42, -.1), (.02, .0), (.44, -.12), (-.2, -.5), (.25, -.55)): s.put('trade.plant_1', (x, 0, z), turn=x * 300)
    s.put('trade.light_bars', (0, 1.30, -.15), k=1.0, mats={'HEAD': node('led', (1, .86, .95), .5, em=26)}); s.area((0, 1.25, -.1), (0, 0, -.1), 1.1, .9, 46, (1, .80, .86)); s.area((-1.4, .9, .6), (0, .5, 0), .2, 1.2, 10, (.25, 1, .55)); s.area((1.4, .7, .2), (0, .5, 0), .2, 1.2, 14, (.9, .25, 1)); s.haze(0.018); s.shoot('lamp', (.06, .62, 2.1), (0, .66, -.1), 36, n, focus=(0, .5, .1), f=4)
def grass(s, r=1.6, n=9000, h=.055, seed=1, at=(0, 0), col=(.045, .12, .018), patch=0):
    """a lawn: a blade at a time"""
    R = random.Random(seed); mats = [node('g%d' % i, tuple(c * k for c in col), .55, sss=.1) for i, k in enumerate((.7, 1, 1.35))]; v = [[], [], []]; f = [[], [], []]
    for _ in range(n):
        x, z = at[0] + R.uniform(-r, r), at[1] + R.uniform(-r, r)
        if patch and math.hypot(x, z) < patch * R.uniform(.5, 1.1): continue
        a = R.uniform(0, 6.3); q = h * R.uniform(.5, 1.2); w = .0022; dx, dz = math.cos(a) * w, math.sin(a) * w; lx, lz = [R.uniform(-.5, .5) * q for _ in range(2)]; i = R.randrange(3); k = len(v[i]); v[i] += [(x - dx, 0, z - dz), (x + dx, 0, z + dz), (x + lx * .35 + dx * .8, q * .6, z + lz * .35 + dz * .8), (x + lx * .35 - dx * .8, q * .6, z + lz * .35 - dz * .8), (x + lx, q, z + lz)]; f[i] += [(k, k + 1, k + 2, k + 3), (k + 3, k + 2, k + 4)]
    [s.mesh(v[i], f[i], mats[i]) for i in range(3)]; s.floor(node('soil', (.045, .030, .016), .9, bump=(30, .8, .01)), y=-.001)
def ball(s, at, r, mat, seg=48): bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, radius=r); o = bpy.context.object; o.location = (-at[0], at[2], at[1]); o.data.materials.append(mat); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); return o
def suds(s, pts, seed=5, n=420):
    R = random.Random(seed); m = node('suds', (.95, .97, 1), .18, sss=.4, coat=.6)
    for _ in range(n): x, y, z, k = pts[R.randrange(len(pts))]; a, b = R.uniform(0, 6.3), R.uniform(-.2, 1.5); q = k * R.uniform(.75, 1); ball(s, (x + q * math.cos(a) * math.cos(b), y + q * math.sin(b) * .8, z + q * math.sin(a) * math.cos(b)), R.random() ** 2 * k * .30 + k * .06, m, 14)
@shot
def scran(n):
    s = Shot(); s.hdri('interior', .25, 200); boards(s, (.30, .19, .10), across=True, w=.12); R = random.Random(2); kib = node('kib', (.22, .085, .025), .75, bump=(160, .9, .002), vary=.4); kib2 = node('kib2', (.34, .13, .035), .75, bump=(160, .9, .002), vary=.4); s.put('trade.bowl_l', (0, 0, 0), k=1.15, mats={'PADDING': kib})
    me = []
    for m in (kib, kib2): ball(s, (0, -9, 0), 1, m, 12); o = bpy.context.object; me.append(o.data); bpy.data.objects.remove(o)
    for i in range(560):
        if i < 470: a, q = R.uniform(0, 6.3), math.sqrt(R.random()) * .098; x, z = q * math.cos(a), q * math.sin(a); y = .058 + .055 * (1 - (q / .1) ** 2) * R.uniform(.75, 1)
        else: a, q = R.uniform(0, 6.3), R.uniform(.15, .30); x, y, z = q * math.cos(a), .006, abs(q * math.sin(a)) * .8
        o = bpy.data.objects.new('k', me[i % 2]); k = .0088 * R.uniform(.85, 1.15); o.scale = (k, k * .95, k * .62); o.location = (-x, z, y); o.rotation_euler = [R.uniform(0, 3) for _ in range(3)]; s.sc.collection.objects.link(o)
    s.put('trade.kib_big', (.17, 0, -.62), turn=-14, kind='foil', k=.8); s.put('trade.dogtoys', (-.24, 0, -.06), turn=20); s.area((-.8, .8, -.3), (0, .05, 0), .5, .7, 22, (1, .86, .66)); s.area((.8, .6, .7), (0, .05, 0), .5, .5, 6, (.75, .85, 1)); s.wall(node('w', (.16, .07, .25), .85), -1.6); s.shoot('scran', (.03, .30, .74), (.02, .135, -.05), 34, n, focus=(0, .09, .06), f=3.2, exp=.1)
@shot
def fetch(n):
    s = Shot(); s.hdri('sunrise', .5, 130); grass(s, 1.1, 26000, .05); felt = node('felt', (.50, .66, .03), .95, bump=(420, 1, .004), vary=.12); ball(s, (0, .052, .05), .036, felt, 64); seam = [(.0362 * math.cos(t) * .72, .052 + .0362 * (.62 * math.cos(2 * t)) * .8, .05 + .0362 * math.sin(t) * .0) for t in np.linspace(0, math.tau, 60)]
    P = []; 
    for t in np.linspace(0, math.tau, 90): a = 1.05 * math.sin(2 * t) * .42; b = t + .44 * math.sin(2 * t) * 0; q = Vector((math.cos(a) * math.cos(b), math.sin(a) + 0, math.cos(a) * math.sin(b))); P.append(tuple(Vector((0, .052, .05)) + Euler((.5, .7, .2)).to_matrix() @ q * .0362))
    s.put(tubeq([( p[0], p[1], p[2]) for p in P], .0009, 6, 'X'), mats={'X': node('seam', (.85, .85, .80), .8)}); s.put('trade.tugrope', (-.22, .012, -.10), turn=35, k=.75); s.sun((-1, .55, -1.1), 5, (1, .80, .52), 3); s.area((.5, .5, .9), (0, .05, 0), .8, .8, 1.6, (.8, .9, 1)); s.shoot('fetch', (0, .085, .50), (0, .105, -.05), 30, n, focus=(0, .052, .08), f=2)
@shot
def groom(n):
    s = Shot(); s.hdri('studio', .25); tile = node('tile', (.10, .36, .40), .12, coat=1); [s.mesh([(x * .105 + .002, y * .105 + .002, -.62), (x * .105 + .103, y * .105 + .002, -.62), (x * .105 + .103, y * .105 + .103, -.62), (x * .105 + .002, y * .105 + .103, -.62)], [(0, 1, 2, 3)], tile, False) for x in range(-9, 9) for y in range(0, 15)]; s.wall(node('grout', (.45, .47, .46), .8), -.624); w = node('enamel', (.80, .80, .77), .10, coat=1)
    s.mesh(*[q for q in [[(x, y, z) for x, y, z in ((-2, .42, .10), (2, .42, .10), (2, .42, .16), (-2, .42, .16), (-2, -.5, .18), (2, -.5, .18), (-2, .0, .06), (2, .0, .06))], [(0, 1, 2, 3), (3, 2, 5, 4), (6, 7, 1, 0)]]], w, False); s.put(tubeq([(x, .425, .13) for x in np.linspace(-2, 2, 30)], .028, 20, 'X'), mats={'X': w}); R = random.Random(3); suds(s, [(x * .11 + R.uniform(-.03, .03), .44 + .10 * math.exp(-(x * .11) ** 2 * 9) * R.uniform(.5, 1), -.05 + R.uniform(-.12, .06), R.uniform(.05, .095)) for x in range(-7, 8) for _ in range(3)], n=1500)
    d = node('duck', (.85, .50, .01), .25, coat=.5, sss=.1); o = ball(s, (.0, .575, .02), .070, d); o.scale = (1.0, 1.15, .78); ball(s, (.0, .665, .055), .046, d); t = ball(s, (.0, .655, .102), .020, node('beak', (.80, .16, .01), .3, coat=.4)); t.scale = (1.3, 1.1, .5); [ball(s, (k * .024, .680, .089), .0075, node('eye', (.004, .004, .004), .05, coat=1)) for k in (1, -1)]; s.put('trade.brush', (-.16, .565, .08), turn=150, tip=10, k=1.1); s.area((-.8, 1.3, .7), (0, .55, 0), .5, .9, 26); s.area((.9, .9, .2), (0, .55, 0), .2, .9, 12, (.8, .95, 1)); s.shoot('groom', (.05, .66, .98), (0, .62, 0), 32, n, focus=(0, .6, .08), f=4)
@shot
def feed(n):
    s = Shot(); s.hdri('studio', .3); g = node('sweep', (.015, .10, .035), .45); s.floor(g, back=-.7); [s.put('trade.feed_' + k, (x, 0, z), turn=t) for k, x, z, t in (('grow', 0, .05, 0), ('bloom', -.115, -.02, 12), ('root', .115, -.02, -12), ('calmag', -.19, -.14, 18), ('scour', .19, -.14, -18), ('ph_up', -.06, -.20, 5), ('ph_down', .06, -.20, -5))]; R = random.Random(6); lf = node('leaf', (.06, .22, .02), .4, coat=.3, sss=.15, vary=.4)
    for i in range(26):
        a = R.uniform(-.3, 3.44); q = R.uniform(.30, .46); c = Vector((q * math.cos(a), .16 + q * math.sin(a) * .85, R.uniform(-.34, -.16))); E = Euler([R.uniform(-.6, .6), R.uniform(-.6, .6), a - math.pi / 2 + R.uniform(-.5, .5)]).to_matrix(); L_ = R.uniform(.16, .26); P = [(.5 * L_ * .42 * math.sin(math.pi * t ** .8) * u, L_ * t, .02 * (abs(u) - .3) + .05 * t * t) for t in np.linspace(0, 1, 15) for u in np.linspace(-1, 1, 7)]; s.mesh([tuple(c + E @ Vector(p)) for p in P], [(j * 7 + k, j * 7 + k + 1, j * 7 + k + 8, j * 7 + k + 7) for j in range(14) for k in range(6)], lf)
    s.area((-.7, .7, .6), (0, .12, 0), .2, .9, 9); s.area((.7, .5, .3), (0, .12, 0), .15, .9, 7, (.8, 1, .8)); s.area((0, 1, -.5), (0, .2, 0), .8, .3, 12, (.8, 1, .6)); s.shoot('feed', (0, .20, .98), (0, .175, 0), 30, n, focus=(0, .12, .1), f=5)
@shot
def chippy(n):
    s = Shot(); s.hdri('interior', .3, 30); boards(s, (.22, .26, .27), across=True, w=.14, rough=.6); R = random.Random(9); ch = node('chip', (.72, .38, .065), .5, sss=.35, bump=(90, .6, .002), vary=.35); batter = node('batter', (.56, .24, .035), .42, coat=.2, sss=.2, bump=(46, 1, .007), vary=.45); card = node('card', (.62, .58, .50), .85)
    s.put(loft([[(x * k, y, z * k) for x, z in box2(-.135, -.095, .135, .095, .02, 6)] for y, k in ((0, .86), (.045, 1.0), (.045, .985), (.003, .85))], 'X'), mats={'X': card})
    for i in range(120):
        q = math.sqrt(R.random()); a = R.uniform(0, 6.3); L_ = R.uniform(.05, .085); w = R.uniform(.010, .013); bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object; o.scale = (L_, w, w); o.location = (-q * .105 * math.cos(a), q * .070 * math.sin(a), .020 + .050 * (1 - q * .8) * R.uniform(.3, 1)); o.rotation_euler = (R.uniform(0, 3), R.uniform(-.55, .55), R.uniform(0, 6.3)); o.data.materials.append(ch); e = o.modifiers.new('e', 'BEVEL'); e.width = .18; e.segments = 3; bpy.ops.object.transform_apply(location=False, rotation=False); e.width = .0028
    P = [[(z, .030 * h * math.sin(t) * 1.0, w * math.cos(t)) for t in np.linspace(0, math.tau, 28, False)] for z, h, w in ((-.135, .25, .006), (-.12, .7, .022), (-.07, 1, .036), (0, 1.1, .042), (.06, .9, .034), (.10, .55, .020), (.118, .5, .030), (.135, .25, .034))]; f = s.put(loft(P, 'X'), (.01, .085, .01), turn=-32, mats={'X': batter}, roll=-6); [o.modifiers.new('s', 'SUBSURF') for o in f.col.objects]
    s.put(lathe([(0, 0), (0, .026), (.004, .030), (.028, .034), (.030, .032), (.024, .028), (.022, 0)], 40, 1, 'X'), (-.155, 0, .115), mats={'X': card}); s.mesh([(-.155 + .028 * math.cos(a), .0245 + .002 * math.sin(a * 3), .115 + .028 * math.sin(a)) for a in np.linspace(0, math.tau, 40, False)], [tuple(range(40))], node('peas', (.10, .24, .03), .4, bump=(200, 1, .004)))
    lem = node('lemon', (.80, .58, .03), .35, bump=(220, .4, .001)); [s.put(lathe([(-.025, 0), (-.022, .012), (-.008, .024), (.008, .024), (.008, 0)], 30, 1, 'X'), (.175, .020, .10 + .0 * i), turn=30, mats={'X': lem}, tip=60) for i in range(1)]
    s.area((-.7, .8, -.5), (0, .04, 0), .5, .6, 20, (1, .88, .70)); s.area((.7, .7, .5), (0, .04, 0), .4, .4, 5, (.8, .9, 1)); s.shoot('chippy', (.02, .44, .46), (0, .045, .012), 29, n, focus=(0, .09, .04), f=4)
@shot
def doner(n):
    """slice on slice on a spit, browned where it's been nearest the fire"""
    s = Shot(); s.sky(.01, .006, .004); R = random.Random(4); import mathutils.noise as N; P, F = [], []; J, K = 150, 300
    for j in range(J + 1):
        v = j / J; y = .28 + .62 * v; prof = (.085 + .085 * math.sin(min(1, v * 1.25) * math.pi * .5) - .11 * max(0, v - .88) ** .9 * 2.2) * (1 - .9 * max(0, .03 - v) / .03)
        for q in range(K): a = math.tau * q / K; lay = y * 46 + 1.3 * N.noise(Vector((math.cos(a) * 1.6, math.sin(a) * 1.6, y * 5))); rag = abs(math.sin(lay * math.pi)) ** .55; d = prof + .0085 * rag + .011 * N.noise(Vector((math.cos(a) * 3.2, math.sin(a) * 3.2, y * 12))) + .005 * N.noise(Vector((math.cos(a) * 14, math.sin(a) * 14, y * 70))); P.append((d * math.cos(a), y + .004 * N.noise(Vector((math.cos(a) * 5, math.sin(a) * 5, y * 30))), d * math.sin(a)))
    F = [(j * K + q, j * K + (q + 1) % K, (j + 1) * K + (q + 1) % K, (j + 1) * K + q) for j in range(J) for q in range(K)]; s.mesh(P, F, node('meat', (.34, .115, .030), .34, coat=.55, sss=.10, bump=(150, .8, .003), vary=.75))
    s.put(rod((0, .05, 0), (0, 1.15, 0), .009, 'ROD', 20)); st = node('steel', (.55, .55, .55), .32, 1, bump=(300, .2, .0006)); s.put(bit(.62, 1.15, .02, .004, 'X'), (0, .62, -.34), mats={'X': st}); [s.put(bit(.19, .24, .02, .003, 'X'), (x, y, -.315), mats={'X': node('fire%d%d' % (x > 0, y * 10), (1, .16, .015), .6, em=5.5)}) for x in (-.13, .13) for y in (.36, .64, .92)]; [s.put(rod((-.27, y, -.295), (.27, y, -.295), .003, 'X', 8), (0, 0, 0), mats={'X': st}) for y in np.arange(.24, 1.06, .045)]
    s.put(bit(.70, .03, .55, .004, 'X'), (0, .10, -.05), mats={'X': st}); s.area((-.9, 1.0, 1.1), (0, .6, 0), .5, .9, 24, (1, .86, .66)); s.area((.9, .7, .2), (0, .6, 0), .15, 1, 16, (1, .42, .12)); s.area((0, 1.6, .3), (0, .6, 0), .7, .2, 12, (1, .8, .6)); s.wall(node('w', (.09, .012, .010), .4), -.9); s.haze(0.010, r=3); s.shoot('doner', (.10, .64, 1.45), (0, .62, 0), 38, n, f=4, focus=(0, .6, .15))
@shot
def ale(n):
    s = Shot(); s.hdri('interior', .06, 60); boards(s, (.17, .075, .030), across=True, w=.22, rough=.18); gold = node('beer', (.60, .17, .006), .03, trans=.92, ior=1.33); gl = node('glass', (1, 1, 1), .01, trans=1, ior=1.5); foam = node('foam', (.84, .74, .55), .7, sss=.5, bump=(260, .8, .002))
    s.put(lathe([(0, 0), (0, .030), (.008, .031), (.09, .036), (.115, .043), (.150, .042), (.152, .0405), (.115, .0412), (.09, .0342), (.012, .0285), (.012, 0)], 80, 1, 'X'), (-.035, 0, .02), mats={'X': gl}); s.put(lathe([(.0125, 0), (.0125, .0280), (.09, .0337), (.115, .0407), (.132, .0403), (.132, 0)], 80, 1, 'X'), (-.035, 0, .02), mats={'X': gold}); s.put(lathe([(.1322, 0), (.1322, .0418), (.150, .0414), (.158, .036), (.161, .020), (.160, 0)], 80, 1, 'X'), (-.035, 0, .02), mats={'X': foam}); s.put('it.ale', (.062, 0, -.035), turn=-8); beads(s, .0427, .112, .146, 120, 7, (-.035, 0, .02))
    s.spot((.25, .55, -.55), (-.03, .07, 0), 50, 26, (1, .62, .26), .05); s.area((-.5, .35, .35), (0, .1, 0), .10, .6, 3.2, (1, .8, .6)); s.area((-.03, .10, -.30), (-.035, .08, .02), .22, .25, .55, (1, .46, .07)); R = random.Random(5); [ball(s, (R.uniform(-.9, .9), R.uniform(.05, .95), R.uniform(-2.2, -1.5)), .018, node('b%d' % i, ((1, .55, .18), (1, .35, .10), (1, .75, .4))[i % 3], .5, em=7), 10) for i in range(34)]; s.wall(node('w', (.05, .016, .010), .8), -2.6); s.shoot('ale', (0, .125, .56), (0, .110, 0), 29, n, focus=(0, .09, .04), f=2.0, exp=.15)
@shot
def gig(n):
    s = Shot(); s.sky(.004, .002, .010); gr = node('mesh', (.55, .55, .57), .28, 1, bump=(420, 1, .003)); blk = node('blk', (.012, .012, .014), .35, coat=.3); s.put(lathe([(-.085, 0), (-.085, .030), (-.08, .034), (-.01, .034), (-.01, .038), (.005, .038), (.005, 0)], 60, 1, 'X'), (0, 1.5, 0), mats={'X': blk}); P = [(.005, .036), (.02, .046), (.045, .050), (.07, .046), (.09, .034), (.10, .018), (.102, 0)]; s.put(lathe(P, 70, 1, 'X'), (0, 1.5, 0), mats={'X': gr}); s.put(ring((0, .044, 0), .0505, .0035, 'X', 1, 60, 8), (0, 1.5, 0), mats={'X': node('ch', (.7, .7, .7), .12, 1)}); s.put(tubeq([(0, 0, 0), (0, 1.42, 0)], .011, 20, 'X'), mats={'X': blk}); s.put(tubeq([(0, 1.25, .0), (.10, 1.0, .05), (.06, .7, .10), (.16, .3, .06)], .004, 8, 'X'), mats={'X': blk})
    for x, c, w in ((-1.5, (1, .12, .30), 900), (1.4, (.20, .22, 1), 1100), (-.35, (1, .45, .10), 700), (.5, (1, .2, .5), 600)): s.spot((x, 3.3, -3.0), (x * .15, 1.0, .3), 26, w, c, .05, .4)
    s.area((-.7, 1.9, .9), (0, 1.5, 0), .1, .6, 5, (1, .8, .65)); s.haze(0.011, r=5); R = random.Random(3); [ball(s, (R.uniform(-1.6, 1.6), R.uniform(.25, .62), R.uniform(-1.4, -.7)), R.uniform(.09, .12), node('head', (.005, .005, .006), .9), 14) for _ in range(16)]; s.shoot('gig', (.16, 1.44, .92), (0, 1.50, 0), 34, n, focus=(0, 1.55, .04), f=2.2, exp=.5)
@shot
def fight(n):
    s = Shot(); s.sky(.003, .003, .004); lea = node('leather', (.24, .010, .010), .38, coat=.25, bump=(70, .5, .004), vary=.3); s.put('trade.punchbag', (0, 0, 0), mats={'SEAT': lea}); s.floor(node('c', (.05, .048, .045), .55, bump=(9, .5, .01), vary=.3)); s.spot((.0, 4.2, .1), (0, 0, 0), 42, 900, (1, .86, .66), .08, .35); s.area((-2, 1.5, -.9), (0, 1.3, 0), .15, 1.6, 50, (.4, .6, 1)); s.area((2, 1.4, -.6), (0, 1.3, 0), .15, 1.6, 60, (1, .22, .10)); s.area((.8, 1.6, 2.4), (0, 1.4, 0), .5, .8, 7, (1, .85, .7)); s.haze(0.014, r=5); s.area((-1.2, 2.2, 1.8), (0, 1.5, 0), .6, .6, 46, (1, .9, .78)); s.shoot('fight', (.42, 1.02, 1.85), (0, 1.46, 0), 42, n, f=4, focus=(0, 1.4, .17), exp=.3)
@shot
def footy(n):
    s = Shot(); s.hdri('night', .25, 60); grass(s, 1.5, 26000, .045, col=(.040, .085, .014), patch=.20); import bmesh; bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1); bm.edges.ensure_lookup_table(); bmesh.ops.bevel(bm, geom=bm.verts[:], offset=1 / 3 * bm.edges[0].calc_length(), affect='VERTICES', segments=1); W_, B_ = node('w', (.60, .56, .48), .42, coat=.15, bump=(160, .35, .001), vary=.85), node('b', (.012, .012, .013), .35, coat=.2, bump=(160, .25, .001)); r = .11
    for f in bm.faces:
        V_ = [v.co.copy() for v in f.verts]; c = sum(V_, Vector()) / len(V_); m = B_ if len(V_) == 5 else W_; P, F = [], []; K = 9
        for i in range(len(V_)):
            a, b = V_[i], V_[(i + 1) % len(V_)]; k0 = len(P)
            for u in range(K + 1):
                for w in range(K + 1): t = u / K; q = c + ((a + (b - a) * w / K) - c) * t; e = 1 - .045 * max(0, t - .86) / .14; P.append(tuple(q.normalized() * r * e + Vector((0, .108, 0))))
            F += [(k0 + u * (K + 1) + w, k0 + u * (K + 1) + w + 1, k0 + (u + 1) * (K + 1) + w + 1, k0 + (u + 1) * (K + 1) + w) for u in range(K) for w in range(K)]
        s.mesh(P, F, m)
    for x in (-2.6, 2.6): [ball(s, (x + i * .18, 2.5 + j * .16, -6), .07, node('fl', (1, .96, .86), .5, em=60), 10) for i in range(3) for j in range(2)]
    s.spot((-2.6, 2.5, -4), (0, .1, 0), 30, 1000, (1, .95, .85), .1); s.spot((2.6, 2.5, -4), (0, .1, 0), 30, 1000, (1, .95, .85), .1); s.area((-.9, .7, 1.1), (0, .1, 0), .5, .5, 26, (.80, .88, 1)); s.area((.9, .25, .7), (0, .1, 0), .3, .3, 7, (1, .86, .66)); s.haze(0.006, r=8); s.shoot('footy', (.05, .13, .80), (0, .17, 0), 33, n, focus=(0, .11, .1), f=2.8)
def numbered(num, col):
    from PIL import Image, ImageDraw, ImageFont
    im = Image.new('RGB', (1024, 512), col); d = ImageDraw.Draw(im); F_ = ImageFont.truetype(os.path.dirname(os.path.abspath(__file__)) + '/fonts/Anton-Regular.ttf', 92)
    for cx in (256, 768): d.ellipse((cx - 84, 172, cx + 84, 340), fill=(246, 243, 232)); d.text((cx, 254), num, font=F_, fill=(20, 20, 22), anchor='mm')
    p = '/tmp/ball%s.png' % num; im.save(p); m = node('ball' + num, (1, 1, 1), .10, coat=1); nt = m.node_tree; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(p); nt.links.new(t.outputs[0], nt.nodes['Principled BSDF'].inputs['Base Color']); return m
@shot
def lotto(n):
    s = Shot(); s.hdri('studio', .4); s.floor(node('sw', (.035, .012, .14), .15, coat=.8), back=-.5); C = {'4': (196, 24, 30), '42': (236, 176, 14), '7': (20, 128, 60), '19': (224, 92, 16), '33': (20, 90, 190), '1': (120, 30, 140), '28': (200, 30, 110)}; R = random.Random(4); mats = {k: numbered(k, c) for k, c in C.items()}
    for (x, y, z, r), k in zip(((0, .034, .03, .034), (-.072, .034, -.012, .034), (.073, .034, -.008, .034), (-.036, .094, -.018, .034), (.037, .094, -.016, .034), (0, .153, -.022, .034), (-.145, .034, -.05, .034)), C): o = ball(s, (x, y, z), r, mats[k], 64); o.rotation_euler = (R.uniform(-.25, .15), R.uniform(-.35, .35), math.radians(R.uniform(-14, 14)) + math.pi / 2 * 0)
    s.area((-.5, .6, .4), (0, .08, 0), .35, .35, 6); s.area((.6, .3, .2), (0, .08, 0), .1, .6, 4, (1, .6, .9)); s.area((0, .7, -.35), (0, .1, 0), .7, .2, 7, (.7, .5, 1)); s.shoot('lotto', (.0, .13, .62), (0, .112, 0), 31, n, focus=(0, .07, .05), f=4)
@shot
def line(n):
    s = Shot(); s.sky(.004, .005, .008); con = node('slab', (.24, .235, .22), .5, bump=(40, .4, .004), vary=.35); yl = node('yl', (.80, .50, .02), .45, bump=(50, .3, .002), vary=.25); [s.mesh([(x + .003, 0, z + .003), (x + .397, 0, z + .003), (x + .397, 0, z + .397), (x + .003, 0, z + .397)], [(0, 1, 2, 3)], con, False) for x in np.arange(-3.6, -.55, .4) for z in np.arange(-16, 2, .4)]; s.mesh([(-.52, .002, -16), (-.40, .002, -16), (-.40, .002, 2), (-.52, .002, 2)], [(0, 1, 2, 3)], yl); s.mesh([(-.36, 0, -16), (.0, 0, -16), (.0, 0, 2), (-.36, 0, 2), (0, -1, -16), (0, -1, 2)], [(0, 1, 2, 3), (1, 4, 5, 2)], con, False)
    ball(s, (0, -9, 0), 1, yl, 12); me = bpy.context.object.data; [(lambda o: (setattr(o, 'scale', (.0125, .0125, .005)), setattr(o, 'location', (-x, z, .001)), s.sc.collection.objects.link(o)))(bpy.data.objects.new('stud', me)) for x in np.arange(-.60, -.56, .1) for z in ()]; [(lambda o: (setattr(o, 'scale', (.0125, .0125, .006)), setattr(o, 'location', (-x, z, .001)), s.sc.collection.objects.link(o)))(bpy.data.objects.new('stud', me)) for x in np.arange(-.34, -.02, .066) for z in np.arange(-7, .9, .066)]
    st = node('rail', (.5, .48, .46), .2, 1); dk = node('bal', (.03, .028, .026), .95, bump=(14, 1, .03)); s.mesh([(0, -1, -16), (4, -1, -16), (4, -1, 2), (0, -1, 2)], [(0, 1, 2, 3)], dk); [s.put(tubeq([(-x, -.90, 2), (-x, -.90, -16)], .035, 10, 'X'), mats={'X': st}) for x in (.75, 2.15)]; s.mesh([(4, -1, -16), (4, 4, -16), (4, 4, 2), (4, -1, 2)], [(0, 1, 2, 3)], node('wl', (.10, .20, .20), .25, coat=.4)); body = node('body', (.50, .14, .01), .3, coat=.5)
    z = -7.5; s.mesh([(.15, -.7, z), (2.75, -.7, z), (2.75, 2.3, z - .25), (.15, 2.3, z - .25)], [(0, 1, 2, 3)], body); s.mesh([(.35, .6, z + .02), (2.55, .6, z + .02), (2.55, 1.9, z - .16), (.35, 1.9, z - .16)], [(0, 1, 2, 3)], node('ws', (.01, .012, .016), .05, coat=1)); [ball(s, (x, .05, z + .06), .13, node('hl', (1, .95, .82), .5, em=90), 20) for x in (.55, 2.35)]; [s.spot((x, .05, z + .2), (x - .5, .1, 2), 46, 500, (1, .94, .80), .1, .7) for x in (.55, 2.35)]
    [s.area((-2, 2.9, zz), (-2, 0, zz), .12, 1.5, 22, (.85, .95, 1), True) for zz in (-1, -4, -7)]; s.haze(0.007, r=9); s.shoot('line', (-1.15, .62, 1.55), (-.30, .36, -3), 48, n, f=4, focus=(-.45, 0, .0), exp=.2)
@shot
def whose(n):
    s = Shot(); s.sky(.004, .005, .006); s.floor(node('terr', (.30, .29, .26), .28, coat=.25, bump=(300, .2, .0008), vary=.3), back=None); s.put('furn.holdall', (0, 0, 0), turn=-16, mats={'CARPET': node('canvas', (.020, .035, .060), .9, bump=(500, .8, .0012))}); s.spot((.25, 3.4, .5), (0, 0, 0), 15, 620, (1, .90, .72), .03, .12); s.area((-1.4, .8, -.8), (0, .2, 0), .15, 1, 7, (.5, .7, 1)); s.haze(0.009, r=4); s.shoot('whose', (.12, .62, 1.75), (0, .42, 0), 36, n, f=5.6, focus=(0, .15, .12), exp=.35)
@shot
def sun(n):
    s = Shot(); s.hdri('sunset', .7, 176); sand = node('sand', (.56, .40, .22), .95, bump=(26, .9, .02), vary=.2); R = random.Random(1); N = 90; P = [(x, .022 * math.sin(x * 5 + math.sin(z * 4)) + .012 * math.sin(z * 11 + x * 3) + R.uniform(-.003, .003) - max(0, -z - 2.2) * .05, z) for z in np.linspace(3, -6, N) for x in np.linspace(-5, 5, N)]; s.mesh(P, [(i * N + j, i * N + j + 1, (i + 1) * N + j + 1, (i + 1) * N + j) for i in range(N - 1) for j in range(N - 1)], sand); s.mesh([(-200, -.06, -3.0), (200, -.06, -3.0), (200, -.06, -400), (-200, -.06, -400)], [(0, 1, 2, 3)], node('sea', (.006, .07, .10), .08, bump=(1.6, .7, .25)))
    s.put('furn.deckchair', (.12, 0, 0), turn=-28); red = node('red', (.60, .02, .015), .35, coat=.3); s.put(lathe([(0, 0), (0, .060), (.16, .085), (.165, .092), (.172, .092), (.172, .084), (.004, .056)], 50, 1, 'X'), (-.46, .01, .42), mats={'X': red}, roll=8); s.put(soft(.12, .012, .15, .006, 'X', 6).at((0, .0, 0)) + rod((0, 0, -.07), (0, 0, -.34), .010, 'X', 12), (-.28, .05, .55), turn=40, tip=-24, mats={'X': node('yel', (.80, .50, .02), .35)}); s.sun((-1.3, .8, -.5), 3.2, (1, .86, .66), 1); s.area((1, 1.5, 2.5), (0, .4, 0), 1.5, 1.5, 24, (.8, .9, 1)); s.shoot('sun', (.1, .85, 3.1), (0, .66, 0), 38, n, f=5.6, focus=(.1, .5, .2))
@shot
def gnome(n):
    s = Shot(); s.hdri('forest', .7, 70); grass(s, 1.6, 30000, .05); red, blue, skin, wht, boot, tan = [node(k, c, .42, coat=.35, bump=(60, .25, .003), vary=.18) for k, c in (('r', (.52, .022, .016)), ('b', (.03, .09, .30)), ('s', (.66, .32, .20)), ('w', (.72, .70, .64)), ('k', (.03, .022, .018)), ('t', (.25, .12, .04)))]
    s.put(lathe([(.03, 0), (.03, .060), (.06, .075), (.12, .080), (.17, .066), (.19, .045), (.19, 0)], 44, 1, 'X'), mats={'X': blue}); s.put(lathe([(.10, .0805), (.10, .084), (.118, .084), (.118, .0805)], 44, 1, 'X', True), mats={'X': boot}); s.put(bit(.03, .024, .006, .002, 'X').at((0, .109, .085)), mats={'X': node('br', (.7, .46, .12), .25, 1)}); ball(s, (0, .225, 0), .055, skin); ball(s, (0, .222, .056), .017, skin); [ball(s, (k * .021, .240, .049), .0062, node('e', (.01, .01, .01), .1, coat=1)) for k in (1, -1)]; [ball(s, (k * .030, .222, .044), .013, node('ck', (.70, .20, .15), .5)) for k in (1, -1)]
    for i in range(70): R = random.Random(i); a = R.uniform(-1.25, 1.25); h = R.uniform(0, 1); o = ball(s, (.050 * math.sin(a) * (1 - h * .55), .212 - .085 * h, .030 + .040 * math.cos(a) * (1 - .1 * h)), .013, wht, 14); o.scale = (.75, .75, 1.6)
    [(lambda o: setattr(o, 'scale', (1.7, .8, .7)))(ball(s, (k * .020, .212, .062), .011, wht, 16)) for k in (1, -1)]; s.put(lathe([(.245, .060), (.252, .061), (.30, .044), (.35, .024), (.39, .008), (.395, 0)], 44, 1, 'X'), mats={'X': red}, roll=3); [(lambda o: setattr(o, 'scale', (1, 1.5, .75)))(ball(s, (k * .038, .024, .030), .030, boot, 24)) for k in (1, -1)]; [s.put(tubeq([(k * .070, .165, 0), (k * .098, .125, .020), (k * .070, .095, .062)], [.022, .020, .016], 18, 'X'), mats={'X': blue}) for k in (1, -1)]; [ball(s, (k * .066, .092, .070), .016, skin, 20) for k in (1, -1)]; s.put(rod((.066, 0, .075), (.066, .33, .060), .0045, 'X', 10), mats={'X': tan}); s.sun((-1, 1.2, .5), 3.4, (1, .92, .78), 2); s.shoot('gnome', (.04, .24, .92), (0, .205, 0), 30, n, focus=(0, .22, .05), f=2.4)
@shot
def sofa(n):
    s = Shot(); s.hdri('interior', .25, 20); boards(s, (.34, .20, .10), across=True, w=.14, rough=.35); wl = node('wall', (.030, .15, .16), .8, bump=(50, .2, .002)); s.wall(wl, -.62); s.mesh([(-5, 0, -.60), (5, 0, -.60), (5, .16, -.60), (-5, .16, -.60)], [(0, 1, 2, 3)], node('sk', (.55, .53, .48), .4)); s.put('home.settee2_b', (0, 0, 0), turn=-8); s.put('home.standardlamp', (-.98, 0, -.30)); s.put('home.rug_b', (.1, .002, .95), turn=4); s.put('home.plant', (.98, 0, -.25)); s.put('home.coffeetable_b', (.25, 0, 1.15), turn=-6, k=.9); s.spot((-.98, 1.42, -.30), (-.98, 0, -.2), 130, 30, (1, .72, .40), .1, 1); s.spot((-.98, 1.48, -.30), (-.98, 3, -.3), 120, 22, (1, .72, .40), .1, 1); s.area((2.4, 2.2, 2.2), (0, .4, 0), .9, 1.2, 70, (1, .93, .84)); s.shoot('sofa', (.15, 1.12, 3.6), (0, .96, 0), 39, n)
@shot
def time_(n):
    s = Shot(); s.hdri('studio', .18); s.floor(node('slate', (.018, .020, .024), .22, coat=.3, bump=(30, .7, .004)), back=-.7, bend=.4); s.put('trade.watch_diver', (0, .0, 0), turn=14, tip=0); s.area((-.2, .25, .1), (0, .03, 0), .06, .3, .9); s.area((.25, .18, -.1), (0, .03, 0), .05, .3, 1.1, (.6, .8, 1)); s.area((0, .4, -.2), (0, .03, 0), .3, .1, 1.3, (1, .8, .55)); s.shoot('time', (0, .15, .20), (0, .018, 0), 26, n, f=6)
@shot
def shave(n):
    s = Shot(); s.hdri('interior', .2, 140); tl = [node('t%d' % i, c, .12, coat=.8) for i, c in enumerate(((.62, .60, .54), (.018, .018, .020)))]; [s.mesh([(x * .3, 0, z * .3), (x * .3 + .298, 0, z * .3), (x * .3 + .298, 0, z * .3 + .298), (x * .3, 0, z * .3 + .298)], [(0, 1, 2, 3)], tl[(x + z) % 2], False) for x in range(-9, 9) for z in range(-6, 8)]; s.wall(node('w', (.05, .09, .075), .5), -1.3); s.put('trade.barberchair', (0, 0, 0), turn=-32); s.put('trade.barberpole', (-.82, -.55, -1.28)); s.put('home.mirror_hall', (.75, -.1, -1.28)); s.area((-1.4, 2.4, 1.4), (0, .6, 0), .8, .8, 60, (1, .88, .70)); s.area((1.6, 1.4, -.3), (0, .6, 0), .2, 1.4, 30, (.7, .85, 1)); s.shoot('shave', (.15, 1.12, 3.0), (0, .92, 0), 38, n, f=5.6)
@shot
def clarts(n):
    s = Shot(); s.hdri('studio', .4); s.floor(node('bl', (.02, .14, .46), .35), back=-.7); s.put('it.washing', (0, .0, 0), turn=-16, kind='card'); R = random.Random(8); suds(s, [(R.uniform(-.34, .34), -.02, R.uniform(-.10, .24), R.uniform(.04, .075)) for _ in range(44)], n=1500); bub = node('bub', (1, 1, 1), .0, trans=1, ior=1.02, coat=1); [ball(s, (R.choice((-1, 1)) * R.uniform(.19, .32), R.uniform(.10, .55), R.uniform(-.25, .0)), R.uniform(.008, .030), bub, 32) for _ in range(24)]; s.area((-.7, .8, .6), (0, .12, 0), .4, .6, 12); s.area((.7, .5, .2), (0, .12, 0), .2, .7, 7, (.8, .9, 1)); s.shoot('clarts', (.05, .24, .98), (0, .20, 0), 31, n, focus=(0, .13, .05), f=5)
@shot
def darts(n):
    s = Shot(); s.hdri('interior', .08, 20); s.wall(node('w', (.07, .022, .015), .7, bump=(40, .4, .003)), 0); s.put('trade.dartboard', (0, 0, 0)); br, fl = node('br', (.66, .44, .14), .2, 1, bump=(900, .6, .0005)), [node('f%d' % i, c, .35, coat=.4) for i, c in enumerate(((.55, .02, .03), (.02, .12, .42)))]; y0 = 1.73
    for i, (x, y, a, b) in enumerate(((.004, .003, 7, -6), (-.016, -.009, -5, -9), (.019, -.014, 12, -3))):
        D = lathe([(0, 0), (.022, .0012), (.024, .0032), (.030, .0036), (.072, .0036), (.076, .0026), (.078, .0018), (.120, .0018), (.120, 0)], 20, 2, 'X'); F = M([(0, 0, .112), (0, .019, .126), (0, .019, .146), (0, 0, .150)], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Z'); F = sum((F.at((0, 0, 0), rot(2, 90 * k)) for k in range(4)), M()); s.put(D + F, (x, y0 + y, .070), turn=a, tip=b, mats={'X': br, 'Z': fl[i % 2]})
    s.spot((-.5, 2.5, .9), (0, y0, 0), 40, 46, (1, .82, .58), .02, .5); s.area((.7, 1.6, .5), (0, y0, 0), .1, .6, 2, (.5, .65, 1)); s.shoot('darts', (.13, y0 + .05, .52), (.0, y0 + .03, .0), 34, n, focus=(0, y0, .09), f=2.8)
@shot
def gym(n):
    s = Shot(); s.sky(.004, .004, .005); s.floor(node('rub', (.022, .022, .024), .6, bump=(300, .6, .002))); s.put('trade.dumbbells', (0, 0, -.5), turn=0); R = random.Random(1); ir = node('ir', (.05, .05, .052), .35, .9, bump=(80, .5, .002)); st = node('st', (.6, .6, .6), .22, 1, bump=(700, .5, .0006)); s.put(rod((-.07, .085, 0), (.07, .085, 0), .015, 'Z', 24) + sum((lathe([(-.05, 0), (-.05, .070), (-.042, .083), (.042, .083), (.05, .070), (.05, 0)], 6, 0, 'X').at((k * .115, .083, 0)) for k in (1, -1)), M()), (0, 0, .30), turn=-26, mats={'X': ir, 'Z': st}); s.area((-1.1, 1.2, .2), (0, .2, 0), .15, 1.4, 130, (1, .78, .50)); s.area((1.2, .8, -.3), (0, .2, 0), .15, 1.3, 120, (.1, .6, 1)); s.area((.1, 1.6, .9), (0, .1, .3), .6, .3, 26, (1, .95, .9)); s.haze(0.005, r=4); s.shoot('gym', (.05, .34, 1.35), (0, .36, 0), 38, n, focus=(0, .09, .36), f=2.8, exp=.3)
@shot
def pizza(n):
    s = Shot(); s.hdri('interior', .28, 30); boards(s, (.16, .09, .045), across=True, w=.15, rough=.55); R = random.Random(5); crust = node('crust', (.55, .27, .07), .6, sss=.15, bump=(70, .9, .005), vary=.55); cheese = node('cheese', (.80, .46, .10), .32, coat=.25, sss=.3, bump=(26, 1, .006), vary=.45); sauce = node('sauce', (.46, .035, .012), .3, coat=.3); pep = node('pep', (.42, .045, .020), .35, coat=.35, sss=.1, bump=(120, .6, .002), vary=.35); basil = node('basil', (.04, .16, .02), .4, coat=.3); olive = node('ol', (.012, .010, .012), .2, coat=.6)
    s.put(lathe([(-.008, 0), (-.008, .185), (.008, .185), (.008, 0)], 90, 1, 'X'), mats={'X': node('brd', (.34, .18, .08), .5, vary=.3)}); N = 120; P = []
    for i, (y, r) in enumerate(((.009, .0), (.009, .160), (.016, .170), (.027, .168), (.030, .158), (.024, .148), (.019, .140), (.0185, .0))): P += [((r * (1 + .018 * math.sin(a * 5) + .010 * math.sin(a * 13 + 1))) * math.cos(a), y + (.004 * math.sin(a * 9) + .003 * math.sin(a * 21) if i in (3, 4) else 0), (r * (1 + .018 * math.sin(a * 5) + .010 * math.sin(a * 13 + 1))) * math.sin(a)) for a in np.linspace(0, math.tau, N, False)]
    s.mesh(P, [(i * N + j, i * N + (j + 1) % N, (i + 1) * N + (j + 1) % N, (i + 1) * N + j) for i in range(7) for j in range(N)], crust)
    for m, r, y, k in ((sauce, .147, .0195, .004), (cheese, .139, .0225, .010)): Q = [(0, y, 0)] + [(q * r * (1 + k * 4 * math.sin(a * 7 + k * 90) + k * 2 * math.sin(a * 17)) * math.cos(a), y + .0016 * math.sin(a * 6 + q * 20), q * r * (1 + k * 4 * math.sin(a * 7 + k * 90)) * math.sin(a)) for q in (.25, .5, .75, .95, 1) for a in np.linspace(0, math.tau, N, False)]; s.mesh(Q, [(0, 1 + j, 1 + (j + 1) % N) for j in range(N)] + [(1 + i * N + j, 1 + i * N + (j + 1) % N, 1 + (i + 1) * N + (j + 1) % N, 1 + (i + 1) * N + j) for i in range(4) for j in range(N)], m)
    at = [(0.02, .01)] + [(.062 * math.cos(a + .3), .062 * math.sin(a + .3)) for a in np.linspace(0, math.tau, 6)[:-1]] + [(.112 * math.cos(a), .112 * math.sin(a)) for a in np.linspace(0, math.tau, 11)[:-1]]
    for x, z in at: s.put(lathe([(0, 0), (0, .0185), (.0016, .0195), (.0034, .0190), (.0016, .013), (.0012, 0)], 36, 1, 'X'), (x + R.uniform(-.008, .008), .0235, z + R.uniform(-.008, .008)), mats={'X': pep}, tip=R.uniform(-7, 7), roll=R.uniform(-7, 7))
    for _ in range(16): a, q = R.uniform(0, 6.3), R.uniform(.02, .125); s.put(lathe([(-.003, .004), (-.003, .0075), (.003, .0075), (.003, .004)], 24, 1, 'X', True), (q * math.cos(a), .029, q * math.sin(a)), mats={'X': olive}, tip=R.uniform(-20, 20))
    for _ in range(9): a, q = R.uniform(0, 6.3), R.uniform(.0, .12); L_ = R.uniform(.024, .034); th = R.uniform(0, 6.3); G = [(L_ * (t - .5), .0285 + .008 * math.sin(math.pi * t) + .006 * abs(u), .011 * math.sin(math.pi * t ** .8) * u) for t in np.linspace(0, 1, 9) for u in (-1, -.5, 0, .5, 1)]; s.mesh([(q * math.cos(a) + x * math.cos(th) - z * math.sin(th), y, q * math.sin(a) + x * math.sin(th) + z * math.cos(th)) for x, y, z in G], [(j * 5 + k, j * 5 + k + 1, j * 5 + k + 6, j * 5 + k + 5) for j in range(8) for k in range(4)], basil)
    s.area((-.6, .7, -.5), (0, .02, 0), .5, .5, 17, (1, .86, .66)); s.area((.7, .6, .5), (0, .02, 0), .4, .4, 5, (.85, .9, 1)); s.shoot('pizza', (.0, .46, .40), (0, .01, .0), 33, n, focus=(0, .03, .05), f=4)
# ---- pictures for people's walls: painted over afterwards (posters.py, painted)
def sea(s, y=0, k=1., col=(.010, .055, .070), rough=.12): s.mesh([(-400, y, 60), (400, y, 60), (400, y, -900), (-400, y, -900)], [(0, 1, 2, 3)], node('sea', col, rough, bump=(.35 * k, 1, .9)), False)
@shot
def a_light(n):
    s = Shot(1000, 800); s.hdri('sunset', .9, 170); sea(s); R = random.Random(2); rk = node('rock', (.060, .048, .040), .85, bump=(.9, 1, .5), vary=.5); w, r, d = node('w', (.74, .71, .64), .6, bump=(3, .3, .02), vary=.15), node('r', (.50, .035, .025), .5, vary=.2), node('d', (.02, .02, .022), .4)
    for i in range(46): x = R.uniform(-9, 26); o = ball(s, (x + 4, R.uniform(-1.6, .6) + max(0, x) * .10, R.uniform(-5, 3)), R.uniform(1.2, 3.4), rk, 14); o.scale = (1.3, 1, .75); o.rotation_euler = [R.uniform(0, 3) for _ in range(3)]
    for i, (y0, y1, m) in enumerate(((1, 5, w), (5, 8, r), (8, 11, w), (11, 13.4, r))): a, b = [2.5 - (y - 1) * .075 for y in (y0, y1)]; s.put(lathe([(y0, a), (y1, b)], 48, 1, 'X'), (4, 0, 0), mats={'X': m})
    s.put(lathe([(13.4, 2.2), (13.7, 2.2), (13.7, 1.1), (15.4, 1.1), (15.4, 1.5), (16.6, .2), (16.9, 0)], 40, 1, 'X'), (4, 0, 0), mats={'X': d}); ball(s, (4, 14.5, 1.0), .5, node('l', (1, .75, .40), .5, em=40), 16); s.sun((-1.2, .35, -1), 3.2, (1, .68, .40), 1); s.area((-10, 12, 30), (4, 6, 0), 12, 12, 3500, (.6, .75, 1)); s.shoot('a_light', (-6, 3.2, 34), (-.5, 7.2, 0), 32, n)
@shot
def a_bridge(n):
    s = Shot(1000, 800); s.hdri('sunset', .8, 185); sea(s, 0, 1.6, (.020, .040, .045), .08); st, sn = node('st', (.035, .085, .070), .5, .2), node('sn', (.34, .24, .15), .85, bump=(1.5, .7, .1), vary=.35); L_ = 40
    for z in (-3, 3):
        up = [(x, 6 + 26 * (1 - (x / L_) ** 2), z) for x in np.linspace(-L_, L_, 41)]; lo = [(x, 1 + 27 * (1 - (x / L_) ** 2), z) for x in np.linspace(-L_, L_, 41)]; s.put(tubeq(up, .45, 6, 'X'), mats={'X': st}); s.put(tubeq(lo, .38, 6, 'X'), mats={'X': st}); [s.put(rod(up[i], lo[i + 1], .16, 'X', 5) + rod(lo[i], up[i], .16, 'X', 5), mats={'X': st}) for i in range(40)]; [s.put(rod((x, 12, z), (x, 1 + 27 * (1 - (x / L_) ** 2), z), .10, 'X', 5), mats={'X': st}) for x in np.linspace(-26, 26, 17)]
    s.put(bit(150, 1.2, 8, .1, 'X').at((0, 12, 0)), mats={'X': st}); [s.put(bit(7, 26, 11, .2, 'X').at((k * 43.5, 11, 0)) + bit(8, 1.2, 12, .2, 'X').at((k * 43.5, 24.4, 0)), mats={'X': sn}) for k in (1, -1)]; R = random.Random(4); wl = [node('h%d' % i, c, .9, vary=.3) for i, c in enumerate(((.20, .09, .05), (.26, .20, .13), (.12, .07, .05)))]; lit = node('lit', (1, .62, .25), .5, em=5)
    for i in range(70): x = R.choice((-1, 1)) * R.uniform(44, 130); z = R.uniform(-90, -12); h = R.uniform(7, 20); w = R.uniform(6, 11); s.put(bit(w, h, 8, .05, 'X').at((0, h / 2, 0)) + bit(w * .7, 3, 4, .05, 'X').at((0, h + 1, 0)), (x, 0, z), mats={'X': wl[i % 3]}); [s.put(bit(.9, 1.3, .1, .01, 'X'), (x + R.uniform(-w * .4, w * .4), R.uniform(2, h - 1), z + 4.1), mats={'X': lit}) for _ in range(4)]
    s.sun((-.5, .22, -1), 2.6, (1, .62, .36), 1); s.area((-20, 30, 90), (0, 12, 0), 40, 40, 30000, (.6, .72, 1)); s.shoot('a_bridge', (-16, 5, 92), (0, 14, 0), 34, n)
@shot
def a_fruit(n):
    s = Shot(1000, 800); s.hdri('interior', .10, 30); boards(s, (.10, .05, .025), across=True, w=.25, rough=.35); s.wall(node('w', (.030, .034, .028), .9, bump=(6, .5, .01), vary=.4), -.5); R = random.Random(2); bw = node('bowl', (.14, .20, .26), .18, coat=.8, bump=(20, .2, .002)); s.put(lathe([(0, 0), (0, .055), (.010, .058), (.035, .11), (.075, .150), (.080, .150), (.040, .105), (.018, .05), (.018, 0)], 60, 1, 'X'), (.02, 0, 0), mats={'X': bw}); ap = [node('a%d' % i, c, .25, coat=.4, sss=.1, bump=(30, .1, .001), vary=.35) for i, c in enumerate(((.42, .020, .015), (.30, .32, .03), (.50, .10, .02)))]; stem = node('stem', (.05, .025, .01), .8); A = [(.030 * 0, 0)]
    def apple(x, y, z, r, m, tip=0, turn=0): s.put(lathe([(-.78 * r, 0), (-.86 * r, .25 * r), (-.80 * r, .52 * r), (-.35 * r, .92 * r), (.15 * r, 1.0 * r), (.60 * r, .80 * r), (.82 * r, .42 * r), (.76 * r, .16 * r), (.60 * r, 0)], 40, 1, 'X') + rod((0, .62 * r, 0), (.12 * r, 1.15 * r, 0), .0016, 'Z', 6), (x, y, z), tip=tip, turn=turn, mats={'X': m, 'Z': stem})
    def pear(x, y, z, r, m, tip=0, roll=0): s.put(lathe([(-.9 * r, 0), (-.85 * r, .4 * r), (-.3 * r, .98 * r), (.1 * r, .95 * r), (.8 * r, .52 * r), (1.3 * r, .36 * r), (1.5 * r, .16 * r), (1.52 * r, 0)], 40, 1, 'X') + rod((0, 1.5 * r, 0), (.1 * r, 1.9 * r, 0), .0018, 'Z', 6), (x, y, z), tip=tip, roll=roll, mats={'X': m, 'Z': stem})
    apple(-.045, .085, .03, .040, ap[0], 14); apple(.055, .088, .045, .041, ap[2], -10, 40); apple(.09, .09, -.04, .039, ap[0], 20); apple(-.01, .135, -.01, .039, ap[1], -8); pear(-.075, .10, -.05, .038, ap[1], -10, -18); pear(.04, .15, -.055, .036, ap[1], 0, 14); apple(-.215, .035, .09, .040, ap[0], 30, 80); pear(.235, .034, .085, .036, ap[1], 84, 30)
    cl = node('cloth', (.55, .50, .40), .9, bump=(300, .5, .001)); G = 60; s.mesh([(x, .004 + .012 * abs(math.sin(x * 19 + z * 8)) * (z > .0) + .006 * math.sin(x * 41 + 1) ** 2, z) for z in np.linspace(.02, .30, G) for x in np.linspace(-.38, .02, G)], [(i * G + j, i * G + j + 1, (i + 1) * G + j + 1, (i + 1) * G + j) for i in range(G - 1) for j in range(G - 1)], cl); s.area((-.9, .8, .25), (0, .08, 0), .3, .4, 13, (1, .82, .58)); s.area((.8, .4, .6), (0, .08, 0), .4, .4, .7, (.6, .75, 1)); s.shoot('a_fruit', (0, .24, .78), (0, .098, 0), 27, n, f=5.6, focus=(0, .1, .05), exp=.2)
@shot
def a_ship(n):
    s = Shot(1000, 800); s.hdri('courtyard', .55, 60); sea(s, 0, 2.2, (.018, .045, .050), .18); h, rd, bf, bk = [node(k, c, .5, vary=.3) for k, c in (('h', (.018, .020, .024)), ('rd', (.30, .030, .020)), ('bf', (.56, .46, .28)), ('bk', (.02, .02, .02)))]; hull = lambda y0, y1, k0, k1: loft([[(x, y, w * k * max(0, 1 - abs(x / 21) ** 3.2) ** .7 + .02) for x in np.linspace(-20, 21, 30)] + [(x, y, -w * k * max(0, 1 - abs(x / 21) ** 3.2) ** .7 - .02) for x in np.linspace(21, -20, 30)] for y, k, w in ((y0, k0, 3.0), (y1, k1, 3.0))], 'X')
    s.put(hull(-.5, 1.0, .85, .95), (0, 0, 0), turn=-24, mats={'X': rd}); s.put(hull(1.0, 4.6, .95, 1.08), (0, 0, 0), turn=-24, mats={'X': h}); s.put(bit(16, 2.2, 4.4, .1, 'X').at((-1, 5.6, 0)) + bit(8, 1.9, 3.6, .1, 'X').at((1, 7.6, 0)) + bit(3.2, 1.7, 4.2, .1, 'X').at((4, 9.3, 0)), (0, 0, 0), turn=-24, mats={'X': bf}); s.put(lathe([(6, 1.05), (12.4, 1.0), (12.4, .8)], 30, 1, 'X').at((-1.5, 2, 0), rot(2, 5)), (0, 0, 0), turn=-24, mats={'X': rd}); s.put(lathe([(12.0, 1.06), (13.4, 1.05), (13.4, .8)], 30, 1, 'X').at((-1.5, 2, 0), rot(2, 5)), (0, 0, 0), turn=-24, mats={'X': bk}); s.put(rod((13, 4, 0), (13, 17, 0), .14, 'X', 8) + rod((-13, 4, 0), (-13, 16, 0), .14, 'X', 8) + rod((13, 16.6, 0), (-13, 15.6, 0), .03, 'X', 4) + rod((13, 16.6, 0), (20.5, 5, 0), .03, 'X', 4) + rod((-13, 15.6, 0), (-19.5, 5, 0), .03, 'X', 4), (0, 0, 0), turn=-24, mats={'X': bk})
    sm = node('smoke', (.10, .10, .105), 1, sss=.3); R = random.Random(3); [(lambda o: setattr(o, 'scale', (1.5, 1, .8)))(ball(s, (1.5 + i * .55 + R.uniform(-.8, .8), 16 + i * .16 + R.uniform(-.6, .6), -i * .3), 1.0 + i * .075, sm, 14)) for i in range(40)]; s.sun((-1, .8, .6), 1.8, (1, .90, .76), 3); s.shoot('a_ship', (4, 4, 62), (1, 8.6, 0), 31, n)
@shot
def a_tulips(n):
    s = Shot(800, 1000); s.hdri('interior', .22, 60); boards(s, (.30, .22, .15), across=True, w=.3, rough=.5); s.wall(node('w', (.24, .30, .28), .9, bump=(5, .4, .01), vary=.2), -.45); vz = node('vase', (.60, .57, .50), .25, coat=.6, bump=(18, .3, .002), vary=.12); s.put(lathe([(0, 0), (0, .045), (.02, .055), (.08, .068), (.14, .052), (.18, .034), (.205, .040), (.208, .036), (.18, .029), (.17, 0)], 60, 1, 'X'), mats={'X': vz}); R = random.Random(8); cs = [node('t%d' % i, c, .45, sss=.3, coat=.1, vary=.35) for i, c in enumerate(((.62, .05, .04), (.78, .40, .05), (.66, .18, .24), (.70, .62, .50)))]; gr = node('gr', (.08, .17, .04), .5, sss=.1, vary=.3)
    for i in range(13):
        a = i * 2.4; q = .03 + .012 * i; x, z = q * math.cos(a), q * math.sin(a) * .7; y = .44 - .010 * i + R.uniform(-.02, .02); s.put(tubeq(smoothline([(x * .12, .17, z * .12), (x * .5, .30, z * .5), (x, y, z)], 12), .0032, 8, 'X'), mats={'X': gr}); c = cs[R.randrange(4)]
        for k in range(6): b = k * math.tau / 6 + .5 * (k % 2); G = [(.018 * math.sin(math.pi * min(1, t * .92 + .05)) * u, .062 * t, .020 * math.sin(math.pi * t ** .7 * .86 + .25) + .004 * (k % 2) - .012 * (u * u) * math.sin(math.pi * t)) for t in np.linspace(0, 1, 9) for u in np.linspace(-1, 1, 7)]; s.mesh([(x + gx * math.cos(b) + gz * math.sin(b), y + gy, z - gx * math.sin(b) + gz * math.cos(b)) for gx, gy, gz in G], [(j * 7 + m, j * 7 + m + 1, j * 7 + m + 8, j * 7 + m + 7) for j in range(8) for m in range(6)], c)
    for i in range(12): a = i * 1.7; L_ = R.uniform(.18, .26); G = [(.014 * math.sin(math.pi * t ** .7) * u, .17 + L_ * t - .10 * t ** 3, .015 + .16 * t ** 1.6) for t in np.linspace(0, 1, 12) for u in (-1, -.4, .4, 1)]; s.mesh([(x * math.cos(a) + z * math.sin(a), y, -x * math.sin(a) + z * math.cos(a)) for x, y, z in G], [(j * 4 + m, j * 4 + m + 1, j * 4 + m + 5, j * 4 + m + 4) for j in range(11) for m in range(3)], gr)
    s.area((-.9, .8, .4), (0, .25, 0), .5, .6, 15, (1, .92, .78)); s.shoot('a_tulips', (0, .34, 1.05), (0, .27, 0), 36, n, f=5.6, focus=(0, .35, .05), exp=.2)
if __name__ == '__main__':
    a = sys.argv[1:]; n = 72
    if '-n' in a: i = a.index('-n'); n = int(a[i + 1]); a = a[:i] + a[i + 2:]
    for q in a or SHOTS: SHOTS[q](n); print('shot', q, flush=True)
