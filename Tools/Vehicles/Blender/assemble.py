"""Puts pressed and turned parts together in Blender: every part its own object, on its own hinge, smoothed by a subdivision modifier you can still edit. Works here and in the desktop Blender."""
import bpy, json, math, os, numpy as np
from mathutils import Vector
def save(parts, path):
    d = {}; m = []
    for i, p in enumerate(parts):
        d['v%d' % i] = np.asarray(p.v, np.float32); q = np.array([tuple(f) + ((-1,) if len(f) == 3 else ()) for f in p.f], np.int32); d['f%d' % i] = q; fm = getattr(p, 'fm', None); m.append(dict(name=p.name, mat=p.mat, pivot=[float(a) for a in p.pivot], parent=p.parent, sub=p.sub, fm=fm is not None, sharp=getattr(p, 'sharp', 0), uv=getattr(p, 'uv', None) is not None)); fm is not None and d.__setitem__('m%d' % i, np.array(fm))
        if getattr(p, 'uv', None) is not None: d['u%d' % i] = np.asarray(p.uv, np.float32)
    d['meta'] = np.array(json.dumps(m)); np.savez_compressed(path, **d)
def assemble(path, mats, name='Family hatchback', sc=None):
    sc = sc or bpy.context.scene; old = bpy.data.collections.get(name)
    if old:
        for o in list(old.objects): dd = o.data; bpy.data.objects.remove(o); dd and dd.users == 0 and isinstance(dd, bpy.types.Mesh) and bpy.data.meshes.remove(dd)
        bpy.data.collections.remove(old)
    col = bpy.data.collections.new(name); sc.collection.children.link(col); d = np.load(path); meta = json.loads(str(d['meta'])); done = {}; root = bpy.data.objects.new('Body', None); root.empty_display_size = .2; col.objects.link(root); done['Body'] = (root, np.zeros(3))
    for i, m in enumerate(meta):
        pv = np.array(m['pivot']); v = (d['v%d' % i] - pv)[:, [0, 2, 1]]; f = [tuple(int(a) for a in q if a >= 0)[::-1] for q in d['f%d' % i]]
        if not len(f): o = bpy.data.objects.new(m['name'], None); o.empty_display_size = .1
        else:
            me = bpy.data.meshes.new(m['name']); me.from_pydata(v.tolist(), [], f); names = m['mat'].split('|'); [me.materials.append(mats[a]) for a in names]
            if m['fm']: me.polygons.foreach_set('material_index', d['m%d' % i].astype(np.int32))
            if m['uv']:
                uv = me.uv_layers.new(name='UVMap'); u = d['u%d' % i]; li = np.zeros(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li); uv.data.foreach_set('uv', u[li].ravel())
            me.polygons.foreach_set('use_smooth', np.ones(len(f), bool)); me.update()
            if m['sharp']: me.set_sharp_from_angle(angle=math.radians(m['sharp']))
            o = bpy.data.objects.new(m['name'], me)
            if m['sub']: s = o.modifiers.new('Subdivision', 'SUBSURF'); s.levels = s.render_levels = m['sub']; s.boundary_smooth = 'PRESERVE_CORNERS'
        col.objects.link(o); done[m['name']] = (o, pv)
    for m in meta:
        o, pv = done[m['name']]; p, pp = done.get(m['parent'] or 'Body', done['Body']); o.parent = p; q = pv - pp; o.location = (q[0], q[2], q[1])
    return col
