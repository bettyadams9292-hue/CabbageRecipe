"""Blender: quick pictures of a dog, for checking by eye."""
import bpy
from mathutils import Vector
def stage(size=(700, 560), samples=16):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.eevee.taa_render_samples = samples
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (.62, .68, .76, 1); bg.inputs[1].default_value = .8
    for e, r in ((3.2, (.8, .25, .7)), (1.0, (1.1, 0, -2.2))):
        l = bpy.data.lights.new('s', 'SUN'); l.energy = e; o = bpy.data.objects.new('s', l); o.rotation_euler = r; sc.collection.objects.link(o)
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); sc.collection.objects.link(o); sc.camera = o
    return o
def shot(cam, path, at, d, scale):
    d = Vector(d).normalized(); cam.data.type = 'ORTHO'; cam.data.ortho_scale = scale
    cam.location = Vector(at) + d * 4; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.render.filepath = path; bpy.ops.render.render(write_still=True)
