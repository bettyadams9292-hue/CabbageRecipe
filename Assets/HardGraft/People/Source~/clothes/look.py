import bpy, sys, os, math, numpy as np
from mathutils import Vector
A = sys.argv[sys.argv.index('--')+1:]; out, name = A[0], A[1]
bpy.ops.wm.open_mainfile(filepath=os.path.join(out, name+'.blend')); s = bpy.context.scene
bpy.data.objects.remove(bpy.data.objects['body'], do_unlink=True); ob = bpy.data.objects['cut']; z = np.load(os.path.join(out, name+'.npz')); obs = [ob]
def add(n, v, f): m = bpy.data.meshes.new(n); m.from_pydata([tuple(x) for x in v], [], [tuple(int(k) for k in t) for t in f]); m.validate(); o = bpy.data.objects.new(n, m); s.collection.objects.link(o); obs.append(o); return o
if len(z['rest']): add('rest', z['V'], z['rest'])
m = bpy.data.materials.new('c'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.12, .17, .14, 1); b.inputs['Roughness'].default_value = .9
was = ob.copy(); was.data = ob.data.copy(); s.collection.objects.link(was); was.data.vertices.foreach_set('co', z['before'].ravel()); was.location.x = 1.35; obs.append(was)
for o in obs: o.data.materials.clear(); o.data.materials.append(m); o.data.polygons.foreach_set('use_smooth', [True]*len(o.data.polygons))
s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = 24; s.render.resolution_x = 1100; s.render.resolution_y = 640
w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.4, .42, .46, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .6
l = bpy.data.lights.new('l', 'SUN'); l.energy = 3.5; l.angle = .06; lo = bpy.data.objects.new('l', l); lo.rotation_euler = (math.radians(50), 0, math.radians(-45)); s.collection.objects.link(lo)
c = bpy.data.cameras.new('c'); c.angle = math.radians(30); co = bpy.data.objects.new('c', c); s.collection.objects.link(co); s.camera = co
v = np.array([q.co[:] for q in ob.data.vertices]); mid = Vector((.68, float(v[:, 1].mean()), float((v[:, 2].min()+v[:, 2].max())/2)))
for tag, a in (('front', 0), ('back', 180)):
    r = math.radians(a); co.location = mid+Vector((-math.sin(r)*5.2, -math.cos(r)*5.2, .25)); co.rotation_euler = (mid-co.location).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = os.path.join(out, name+'-'+tag+'.png'); bpy.ops.render.render(write_still=True)
