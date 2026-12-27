"""every wheel on one sheet, tyre on, at the size it's meant for"""
import sys, os, math, bpy, numpy as np; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import finish, assemble, rims, hatch_fit as F
from mathutils import Vector
L = [('split', 17, .19), ('five', 18, .20), ('multi', 18, .20), ('mesh', 18, .20), ('dish', 18, .215), ('concave', 19, .215), ('steel', 16, .165)]
which = sys.argv[1].split(',') if len(sys.argv) > 1 and sys.argv[1] != 'all' else [l[0] for l in L]; L = [l for l in L if l[0] in which]; P = []
for i, (s, d, w) in enumerate(L):
    x0 = (i % 4) * .74; y0 = .33 + .70 * (1 if len(L) > 4 and i < 4 else 0); T = rims.rot(1, -90); c = (x0, y0, 0)
    for m, nm, sub, sh in ((rims.wheel(s, d, w), 'w', 1, 0), (F.tyre(RIM=rims.flange(d), TW=w + .022), 't', 0, 38)): P.append(m.at(c, T).part(nm + s, sub=sub, sharp=sh))
assemble.save(P, '/tmp/rims.npz'); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; finish.HERE = '/tmp'; mats = finish.materials((.03, .06, .11)); assemble.assemble('/tmp/rims.npz', mats, sc=sc)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; nt = w.node_tree; e = nt.nodes.new('ShaderNodeTexSky'); e.sun_elevation = math.radians(38); e.sun_rotation = math.radians(150); nt.links.new(e.outputs[0], nt.nodes['Background'].inputs[0]); nt.nodes['Background'].inputs[1].default_value = .12
me = bpy.data.meshes.new('g'); me.from_pydata([(-9, -9, 0), (9, -9, 0), (9, 9, 0), (-9, 9, 0)], [], [(0, 1, 2, 3)]); o = bpy.data.objects.new('g', me); sc.collection.objects.link(o); me.materials.append(finish.node_mat('tar', (.07, .07, .072), .85))
n = min(4, len(L)); cx = (n - 1) * .37; hy = .68 if len(L) > 4 else .33; side = float(sys.argv[2]) if len(sys.argv) > 2 else .9; sg = np.sign(P[0].v[:, 2].mean()) or 1; c = bpy.data.objects.new('camera', bpy.data.cameras.new('camera')); sc.collection.objects.link(c); sc.camera = c; dist = 4.2 if len(L) > 4 else 1.05 * n + .5; c.location = (cx + side, sg * dist, hy + .25); c.rotation_euler = (Vector((cx, 0, hy)) - c.location).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(41)
sc.render.engine = 'CYCLES'; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'AgX'; sc.view_settings.exposure = .6; sc.cycles.samples = int(sys.argv[3]) if len(sys.argv) > 3 else 24; sc.render.resolution_x, sc.render.resolution_y = 1500, 780; sc.render.image_settings.file_format = 'JPEG'; sc.render.filepath = '/tmp/rims.jpg'; bpy.ops.render.render(write_still=True)
