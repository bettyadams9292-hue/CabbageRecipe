"""The artist's impression on the hoardings, as a builder has one made: their own houses (the game's: Tools/Buildings new.*), better weather than there's ever been, and a car on the drive. Writes /tmp/belter_*.png"""
import bpy, sys, os, math, random, numpy as np
from mathutils import Vector
H = os.path.dirname(os.path.abspath(__file__)); B = os.path.join(H, '../../Buildings'); sys.path[:0] = [B, H]
def house(id, path):
    src = open(B + '/look.py').read(); src = src[:src.index("s.render.engine = 'CYCLES'")]; a = src.index('# Weather, in the manner'); b = src.index("for l in open(f'{R}/World/windows.txt')"); src = src[:a] + src[b:]; sys.argv = ['look.py', id, 'x.jpg']; exec(compile(src.replace('__file__', repr(B + '/look.py')), 'look', 'exec'), {'__name__': 'look'})
    bpy.context.view_layer.update(); obs = list(bpy.context.scene.objects); bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); bpy.context.active_object.name = 'H'; bpy.context.active_object.data.name = 'H'; bpy.ops.wm.save_as_mainfile(filepath=path)
if sys.argv[1] == 'house': house(sys.argv[2], sys.argv[3]); sys.exit()
import finish, assemble
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; random.seed(4); rg = np.random.default_rng(4); finish.HERE = '/tmp'; finish.GRIME[0] = .1
def mat(n, c, r=.9, bump=None, vary=None):
    def ex(nt, b):
        if bump: finish.bump(*bump)(nt, b)
        if vary: N, L = nt.nodes.new, nt.links.new; t = N('ShaderNodeTexNoise'); t.inputs['Scale'].default_value = vary[0]; t.inputs['Detail'].default_value = 8; g = N('ShaderNodeNewGeometry'); L(g.outputs['Position'], t.inputs['Vector']); q = N('ShaderNodeValToRGB'); q.color_ramp.elements[0].position = .32; q.color_ramp.elements[1].position = .70; q.color_ramp.elements[0].color = (*vary[1], 1); q.color_ramp.elements[1].color = (*vary[2], 1); L(t.outputs[0], q.inputs[0]); L(q.outputs[0], b.inputs['Base Color'])
    return finish.node_mat(n, c, r, extra=ex)
grass = mat('grass', (.10, .18, .04), .95, (160, .9, .02), (9, (.060, .125, .020), (.135, .215, .050))); leafs = [mat('leaf%d' % i, c, .8, None, (26, tuple(.55 * k for k in c), c)) for i, c in enumerate(((.10, .20, .035), (.17, .24, .045), (.075, .16, .04), (.26, .22, .05)))]; bark = mat('bark', (.13, .095, .065)); road = mat('road', (.085, .085, .09), .8, (300, .4, .003)); foot = mat('foot', (.17, .17, .172), .85, (240, .4, .003)); kerb = mat('kerb', (.42, .41, .39)); drive = mat('drive', (.24, .13, .095), .85, None, (30, (.17, .095, .07), (.30, .18, .135)))
def add(n, v, f, m): me = bpy.data.meshes.new(n); me.from_pydata(v, [], f); me.materials.append(m); o = bpy.data.objects.new(n, me); sc.collection.objects.link(o); return o
def slab(x0, y0, x1, y1, z, m, h=.0): return add('s', [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z), (x0, y0, z - .2), (x1, y0, z - .2), (x1, y1, z - .2), (x0, y1, z - .2)], [(0, 1, 2, 3), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], m)
def leaves(pts, size, m, n):
    """a cloud of real leaves round some points: each a folded pair of triangles, facing where the light is"""
    P = np.array(pts); k = rg.integers(0, len(P), n); d = rg.normal(size=(n, 3)); d /= np.linalg.norm(d, axis=1)[:, None]; c = P[k, :3] + d * (P[k, 3:4] * (rg.random((n, 1)) ** .35)) * [1, 1, .85]; a = rg.normal(size=(n, 3)) + d * 1.2; a /= np.linalg.norm(a, axis=1)[:, None]; u = np.cross(a, rg.normal(size=(n, 3))); u /= np.linalg.norm(u, axis=1)[:, None]; w = np.cross(a, u); s = size * rg.uniform(.6, 1.25, (n, 1)); V = np.stack([c - u * s, c + w * s * .42 + a * s * .12, c + u * s, c - w * s * .42 + a * s * .12], 1).reshape(-1, 3); me = bpy.data.meshes.new('l'); me.vertices.add(n * 4); me.vertices.foreach_set('co', V.ravel()); me.loops.add(n * 4); me.loops.foreach_set('vertex_index', np.arange(n * 4, dtype=np.int32)); me.polygons.add(n); me.polygons.foreach_set('loop_start', np.arange(0, n * 4, 4, dtype=np.int32)); me.update(calc_edges=True); me.materials.append(m); o = bpy.data.objects.new('l', me); sc.collection.objects.link(o)
def tree(x, y, h, m):
    pts = [(x + rg.normal() * h * .13, y + rg.normal() * h * .13, h * rg.uniform(.45, .92), h * rg.uniform(.12, .19)) for _ in range(16)]; leaves(pts, .075, m, 26000)
    for p in pts[:9]: c = bpy.data.curves.new('b', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = h * .010; sp = c.splines.new('POLY'); sp.points.add(2); sp.points[0].co = (x, y, 0, 1); sp.points[1].co = (x + (p[0] - x) * .2, y + (p[1] - y) * .2, h * .34, 1); sp.points[2].co = (*p[:3], 1); sp.points[0].radius = 2.2; sp.points[1].radius = 1.3; sp.points[2].radius = .3; c.materials.append(bark); sc.collection.objects.link(bpy.data.objects.new('b', c))
def hedge(x0, x1, y, h=.75, m=None): leaves([(x, y + rg.normal() * .05, z, .22) for x in np.arange(x0 + .2, x1 - .15, .13) for z in np.arange(.18, h, .17)], .026, m or leafs[2], int((x1 - x0) * 9000 * h))
def flowers(x0, x1, y):
    leaves([(x, y + rg.normal() * .16, .12 + rg.random() * .1, .15) for x in np.arange(x0, x1, .12)], .035, leafs[1], int((x1 - x0) * 1500))
    for c in ((.55, .05, .12), (.80, .72, .60), (.28, .10, .42)): leaves([(x, y + rg.normal() * .16, .30 + rg.random() * .08, .10) for x in np.arange(x0, x1, .2)], .022, finish.node_mat('f%.2f' % c[0], c, .7), int((x1 - x0) * 160))
slab(-60, -14.5, 60, -9, -.0, road); slab(-60, -9.0, 60, -8.85, .10, kerb); slab(-60, -8.85, 60, -7.0, .095, foot); slab(-60, -24, 60, -14.5, .1, grass); slab(-60, -7.0, 60, 40, .09, grass)
def put(path, x, flip=False):
    with bpy.data.libraries.load(path) as (a, b): b.objects = ['H']
    o = b.objects[0]; sc.collection.objects.link(o); o.rotation_euler = (0, 0, math.pi); o.location = (x, 0, .1); return o
# the houses' own front is +z in the game, +y once it's in Blender: turned to face the road at -y
X = 0; row = [('new.c', 11.4), ('new.a', 9.8), ('new.b', 12.4), ('new.a', 9.8), ('new.c', 11.4)]; x = -sum(w for _, w in row) / 2; cols = [(.012, .03, .07), (.30, .31, .33), (.20, .015, .012)]; cars = 0
for i, (id, w) in enumerate(row):
    c = x + w / 2; put(f'/tmp/h_{id}.blend', c); g0 = -3.9
    if id == 'new.c': slab(c - 4.1, -7.0, c - .9, g0 + .2, .105, drive); flowers(c - .2, c + 4.0, g0 - .25); hedge(c - .5, x + w - .2, -6.7); dx = c - 2.5
    elif id == 'new.a': slab(x + .1, -7.0, x + 3.0, 3, .105, drive); flowers(c - .4, c + 2.6, g0 - .3); hedge(x + 3.4, x + w - .2, -6.7); dx = x + 1.55
    else: slab(x + .2, -7.0, x + 3.1, g0, .105, drive); slab(x + w - 3.1, -7.0, x + w - .2, g0, .105, drive); flowers(c - 2.6, c + 2.6, g0 - .25); hedge(x + 3.5, x + w - 3.5, -6.7); dx = x + w - 1.65
    if i in (1, 3):
        col = assemble.assemble('/tmp/hatch_parts.npz', finish.materials(cols[cars]), name=f'car{cars}', sc=sc); cars += 1; r = [o for o in col.objects if o.parent is None]
        for o in r: o.location = (dx, -4.6 if i == 1 else -3.4, .11); o.rotation_euler = (0, 0, math.pi if i == 1 else 0)
    if i % 2 == 0: tree(x + w - .6, -5.6, 4.2 + rg.random() * 1.2, leafs[i % 4])
    x += w
for i in range(26): a = -58 + i * 4.6 + rg.normal(); leaves([(a + rg.normal() * 1.3, 19 + rg.random() * 6, 2 + rg.random() * 7, 1.9) for _ in range(6)], .22, leafs[i % 3], 5000)
for px in (-17.5, 18.5): tree(px, -17.5, 6.5, leafs[1]) if False else None
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; nt = w.node_tree; e = nt.nodes.new('ShaderNodeTexSky'); e.sun_elevation = math.radians(27); e.sun_rotation = math.radians(218); e.sun_intensity = .75; bg = nt.nodes['Background']; bg.inputs[1].default_value = .12; N, L = nt.nodes.new, nt.links.new
tc = N('ShaderNodeTexCoord'); mp = N('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1, 1, 3.4); cn = N('ShaderNodeTexNoise'); cn.inputs['Scale'].default_value = 2.6; cn.inputs['Detail'].default_value = 11; cn.inputs['Roughness'].default_value = .58; L(tc.outputs['Generated'], mp.inputs[0]); L(mp.outputs[0], cn.inputs['Vector']); rr = N('ShaderNodeMapRange'); rr.inputs[1].default_value = .50; rr.inputs[2].default_value = .72; L(cn.outputs[0], rr.inputs[0]); mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; L(rr.outputs[0], mx.inputs[0]); L(e.outputs[0], mx.inputs[6]); mx.inputs[7].default_value = (7.5, 7.2, 6.9, 1); L(mx.outputs[2], bg.inputs[0])
sc.render.engine = 'CYCLES'; sc.cycles.samples = int(os.environ.get('SAMPLES', 32)); sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Punchy'; sc.view_settings.exposure = float(os.environ.get('EXP', .1)); c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c
for n, p, t, f, rw, rh in (('street', (-17, -27.5, 2.9), (.6, -2, 3.4), 62, 2048, 683), ('home', (-15.6, -18.5, 1.75), (-9.0, 0, 3.5), 47, 1024, 683)):
    if len(sys.argv) > 1 and n not in sys.argv[1].split(','): continue
    k = float(os.environ.get('K', 1)); c.location = p; c.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(f); sc.render.resolution_x, sc.render.resolution_y = int(rw * k), int(rh * k); sc.render.filepath = f'/tmp/belter_{n}.png'; bpy.ops.render.render(write_still=True)
