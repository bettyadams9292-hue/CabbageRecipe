"""Old models drawn square on, front and back, a line every metre, with the door and window places the game has: python3 square.py <library.asset> <root of Assets> <out dir> id..."""
import bpy, sys, os, re, glob, math, numpy as np
from mathutils import Vector
from PIL import Image, ImageDraw
lib, root, out, *ids = sys.argv[1:]; T = open(lib).read(); os.makedirs(out, exist_ok=True); RES = os.path.join(os.path.dirname(__file__), '../../Assets/HardGraft/Resources/World')
def entry(id):
    m = re.search(r'- id: %s\n(.*?)(?=\n  - id: |\Z)' % re.escape(id), T, re.S).group(1); g = lambda k: float(re.search(k + r': ([-\d.eE]+)', m).group(1)); s = re.search(r'size: \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)', m); return g('yaw'), [float(x) for x in s.groups()], g('scale')
W = {}
for l in open(RES + '/windows.txt'):
    f = l.split()
    if len(f) >= 11: W.setdefault(f[0], []).append((f[1], *map(float, f[3:9])))
for id in ids:
    f = [p for p in glob.glob(root + '/**/' + id + '_*/*.fbx', recursive=True)]
    if not f: print(id, 'no model here'); continue
    yaw, size, sc = entry(id); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f[0]); ms = [o for o in bpy.data.objects if o.type == 'MESH']; keep = [o for o in ms if 'LOD' not in o.name.upper() or 'LOD0' in o.name.upper()]
    P = np.array([o.matrix_world @ v.co for o in keep for v in o.data.vertices]); lo, hi = P.min(0), P.max(0); k = size[1] / (hi[2] - lo[2])
    e = bpy.data.objects.new('e', None); bpy.context.scene.collection.objects.link(e)
    for o in ms:
        if o not in keep: o.hide_render = True
    # to the game's measure: middle at 0, feet at 0, front to -y here (game x = -x here), turned by the library's yaw
    from mathutils import Matrix
    M = Matrix.Rotation(math.radians(-yaw), 4, 'Z') @ Matrix.Scale(k, 4) @ Matrix.Translation(Vector((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2])))
    for o in keep: mw = M @ o.matrix_world; o.parent = None; o.matrix_world = mw
    bpy.context.view_layer.update(); P = np.array([o.matrix_world @ v.co for o in keep for v in o.data.vertices]); X, Y, Z = -P[:, 0], P[:, 2], -P[:, 1]
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 6; s.cycles.use_denoising = True; s.cycles.max_bounces = 1; w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 1.1; w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1)
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera = c; c.data.type = 'ORTHO'; R = max(size[0] * 1.08, size[1] * 1.06); c.data.ortho_scale = R; s.render.resolution_x = s.render.resolution_y = 620; ims = []
    for back in (0, 1):
        d = 1 if back else -1; c.location = (0, d * 40, R / 2 - .2); c.rotation_euler = (math.radians(90), 0, math.radians(180 if back else 0)); p = f'{out}/{id}_{back}.png'; s.render.filepath = p; bpy.ops.render.render(write_still=True); im = Image.open(p).convert('RGB'); dr = ImageDraw.Draw(im); px = 620 / R
        # seen from in front, game x runs to the left; from behind, to the right
        U = lambda x: 310 + (x if back else -x) * px; V = lambda y: 620 - (y + .2) * px
        for i in range(-8, 9): dr.line([(U(i), 0), (U(i), 620)], fill=(0, 90, 255) if i == 0 else (120, 170, 255), width=1); dr.text((U(i) + 2, 606), str(i), fill=(0, 0, 160))
        for i in range(0, 14): dr.line([(0, V(i)), (620, V(i))], fill=(120, 170, 255), width=1); dr.text((2, V(i) - 11), str(i), fill=(0, 0, 160))
        for side, a, y0, b, y1, z0, z1 in W.get(id, []):
            if side == ('b' if back else 'f'): q = (lambda u: u) if back else (lambda u: -u); xs = sorted((U(q(a)), U(q(b)))); dr.rectangle([xs[0], V(y1), xs[1], V(y0)], outline=(255, 0, 0), width=2)
        ims.append(im)
    # the outline: how far out the walls stand at each height, and the roof
    o = Image.new('RGB', (1240, 640), 'white'); o.paste(ims[0], (0, 20)); o.paste(ims[1], (620, 20)); ImageDraw.Draw(o).text((4, 4), f'{id}  size {size[0]:.2f} x {size[1]:.2f} x {size[2]:.2f}', fill=(0, 0, 0)); o.save(f'{out}/{id}.jpg', quality=85); print(id, 'size', [round(v, 2) for v in size], 'yaw', yaw)
    for y in (1.5, 2.2, 4.0, 5.0, 5.6, 6.2, 7.0, 8.0):
        m = abs(Y - y) < .15
        if m.any(): zz = np.sort(Z[m]); print(f'   y{y}: x {X[m].min():.2f}..{X[m].max():.2f}  z {zz[0]:.2f}..{zz[-1]:.2f}  (most of front {np.percentile(zz[zz > 0], 60) if (zz > 0).any() else 0:.2f}, back {np.percentile(zz[zz < 0], 40) if (zz < 0).any() else 0:.2f})')
