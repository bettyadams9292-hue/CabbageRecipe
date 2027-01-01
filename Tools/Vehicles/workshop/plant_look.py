"""A look at one machine on the cars' own stage: python3 plant_look.py digger views samples [width]. Writes /tmp/plant/<view>.jpg"""
import sys, os, math, importlib; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import bpy, numpy as np, finish, yard, plant_decals
from mathutils import Vector
class Tinted(dict):
    """a sort with a colour after it ('PAINT:.1,.2,.3'): that sort's own finish, in that colour"""
    def __missing__(s, k):
        b, c = (k.split(':') + [''])[:2]; m = (s[b] if dict.__contains__(s, b) else s['PAINT']).copy(); m.name = k; v = [float(q) for q in c.split(',')] if c else list(yard.LIKE.get(b, (.3, .3, .3)))[:3]; p = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if p: [m.node_tree.links.remove(l) for l in list(p.inputs['Base Color'].links)]; p.inputs['Base Color'].default_value = (*v, 1)
        s[k] = m; return m
who, views, n = sys.argv[1], sys.argv[2].split(','), int(sys.argv[3]); w = int(sys.argv[4]) if len(sys.argv) > 4 else 1100
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; finish.HERE = '/tmp'; plant_decals.sheet(); mod = importlib.import_module(who.split(':')[0]); make = getattr(mod, 'MAKES', {}).get(who.split(':')[-1]) or mod.build; Y = yard.Yard(who); Y.mats = yard.finishes(finish.materials((.3, .3, .3)), finish); Y.mats = Tinted(Y.mats); make(Y)
dg = bpy.context.evaluated_depsgraph_get(); t = 0; lo, hi = np.full(3, 9e9), np.full(3, -9e9)
for o in Y.col.objects: e = o.evaluated_get(dg); m = e.to_mesh(); t += sum(len(p.vertices) - 2 for p in m.polygons); co = np.zeros(len(m.vertices) * 3); m.vertices.foreach_get('co', co); co = co.reshape(-1, 3); lo, hi = np.minimum(lo, co.min(0)), np.maximum(hi, co.max(0)); e.to_mesh_clear()
print(who, len(Y.col.objects), 'parts', t, 'triangles; size', np.round(hi - lo, 2), 'low', round(float(lo[2]), 3))
finish.stage(sc); sc.cycles.device = 'CPU'; sc.cycles.max_bounces = 6; V_ = getattr(mod, 'VIEWS', {}) | {'q': ((-7.2, 2.3, 7.6), (0, 1.35, 1.1), 40), 'r': ((6.6, 2.4, -6.4), (0, 1.25, .5), 40), 'side': ((-11, 1.9, 1.2), (0, 1.5, 1.2), 42), 'cab': ((-3.4, 2.2, 2.9), (-.65, 1.85, .5), 42), 'under': ((-3.3, .75, 2.9), (-.9, .5, .4), 46), 'boom': ((-2.0, 2.9, 5.2), (.1, 2.5, 2.9), 50), 'bucket': ((-1.7, 1.0, 5.9), (.1, .5, 4.0), 40), 'tail': ((-3.0, 2.3, -4.0), (-.3, 1.5, -1.2), 46), 'right': ((3.6, 2.3, 2.9), (.8, 1.5, .2), 46)}
c = bpy.data.objects.new('camera', bpy.data.cameras.new('camera')); sc.collection.objects.link(c); sc.camera = c; os.makedirs('/tmp/plant', exist_ok=True)
for v in views:
    e, t, f = V_[v]; e, t = Vector((e[0], e[2], e[1])), Vector((t[0], t[2], t[1])); c.location = e; c.rotation_euler = (t - e).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(f); sc.cycles.samples = n; sc.render.resolution_x, sc.render.resolution_y = w, int(w * .66); sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 92; sc.render.filepath = f'/tmp/plant/{v}.jpg'; bpy.ops.render.render(write_still=True)
