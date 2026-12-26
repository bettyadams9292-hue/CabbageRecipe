"""Blender: builds a breed's game model.
  blender -b --python build.py -- <breed> <source .blend> <out folder>
Writes <breed>.fbx (LOD0-2 on the shared skeleton, every clip, a puppy and a snarl shape) and <breed>_clips.json."""
import bpy, sys, os, json, math
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dogmesh as D, doganim as A, straps, breeds
from mathutils import Vector

BREEDS = {
    'german_shepherd': dict(corner_y=-.374, line_y=-.4417, line_z=.6215, slope=.24, front_y=-.452, half_width=.040, hinge=(-.335, .655), mesh='GermanShepherd_Mesh', rig='001_GermanShepherd_Rig'),
}

def load(breed, src):
    S = dict(BREEDS[breed]); bpy.ops.wm.open_mainfile(filepath=src, use_scripts=False)
    for x in list(bpy.data.objects):
        if x.name.startswith('WGT') or x.type in ('CAMERA', 'LIGHT'): bpy.data.objects.remove(x)
    o = bpy.data.objects[S['mesh']]; rig = bpy.data.objects[S['rig']]
    for g in o.vertex_groups: g.name = D.NAMES.get(g.name, g.name)
    for m in list(o.modifiers): o.modifiers.remove(m)
    o.parent = None
    S['mats'] = [D.new_mat('Mouth', (.10, .022, .022), .35), D.new_mat('Teeth', (.72, .66, .52), .3), D.new_mat('Tongue', (.52, .17, .17), .35)]
    o.data.materials[0].name = 'Coat'
    sk = D.skeleton(rig, S)
    line = D.cut_mouth(o, S); D.join(o, [D.teeth_and_tongue(o, S, line)])
    bpy.data.objects.remove(rig)
    o.name = breed
    return o, sk, S, line

def puppy(v, S, B):
    """Where a point of the grown dog goes on a puppy: short muzzle, round head, pot belly, thick legs, big soft paws."""
    p = v.copy(); hb = B['head'].head_local; sm = D.smooth
    front, cy = S['front_y'], hb.y - .035
    ear = sm(.018, .055, abs(p.x)) * sm(hb.z + .035, hb.z + .055, p.z) * (p.y < hb.y + .06)
    inhead = sm(hb.y + .02, hb.y - .03, p.y) * sm(.02, .0, hb.z - .20 - p.z)
    if inhead > 0:
        t = max(0, cy - p.y); p.y += t * .34 * inhead                      # muzzle drawn in
        mz = sm(cy, cy - .05, v.y); p.x *= 1 + .16 * mz * inhead; p.z += (hb.z - .055 - p.z) * -.06 * mz * inhead
        dome = sm(hb.z - .01, hb.z + .03, v.z) * sm(cy - .03, cy + .02, v.y) * (1 - ear) * inhead
        p.z += .014 * dome; p.x *= 1 + .07 * inhead * (1 - mz)
    if ear > 0:                                                            # soft ears
        e = p.z - (hb.z + .045)
        if e > 0: p.z -= e * .24 * ear; p.y -= e * e * 2.2 * ear
    cx = (B['pelvis'].head_local.y + B['chest'].head_local.y) / 2
    belly = math.exp(-((p.y - cx) / .16) ** 2) * sm(.52, .40, v.z) * sm(.22, .30, v.z)
    p.z -= .028 * belly; p.x *= 1 + .16 * belly
    if v.z < .30:                                                          # legs: thicker, more so lower down
        k = sm(.31, .20, v.z) * .24 + sm(.07, .03, v.z) * .14
        s = 1 if v.x > 0 else -1; hind = v.y > cx
        bones = [('thigh', 'shin', 'hock', 'hindpaw') if hind else ('upperarm', 'forearm', 'pastern', 'toes')][0]
        best = None
        for b in bones:
            bb = B[b + ('_L' if s > 0 else '_R')]; a, c = bb.head_local, bb.tail_local; d = c - a
            u = max(0, min(1, (v - a).dot(d) / d.length_squared)); q = a + d * u; L = (v - q).length
            if best is None or L < best[0]: best = (L, q)
        q = best[1]; p.x += (v.x - q.x) * k; p.y += (v.y - q.y) * k
    return p

def snarl(v, S, line, B):
    """The lip lifted off the teeth, the nose wrinkled."""
    p = v.copy(); d = v.z - line(v.y)
    if d < -.0004 or d > .045 or v.y > S['corner_y'] + .02 or v.y < S['front_y'] - .02: return p
    k = D.smooth(.034, .004, d) * D.smooth(S['corner_y'] + .015, S['corner_y'] - .02, v.y) * D.smooth(S['front_y'] - .012, S['front_y'] + .014, v.y)
    p.z += .0105 * k * (1 - .4 * D.smooth(0, 1, abs(v.x) / (S['half_width'] * 1.4) < .25)); p.x *= 1 + .05 * k
    return p

def shapes(o, S, line, B):
    o.shape_key_add(name='Basis')
    skin = o.data.materials.find('Coat'); ins = set()
    for f in o.data.polygons:
        if f.material_index != skin and o.data.materials[f.material_index].name in ('Teeth', 'Tongue'): ins.update(f.vertices)
    jaw = o.vertex_groups['jaw'].index; low = {v.index for v in o.data.vertices for g in v.groups if g.group == jaw and g.weight > .3}
    for name, fn in (('puppy', lambda v: puppy(v, S, B)), ('snarl', lambda v: snarl(v, S, line, B))):
        k = o.shape_key_add(name=name, from_mix=False); k.value = 0
        for i, v in enumerate(o.data.vertices):
            if name == 'snarl' and (i in ins or i in low): continue
            k.data[i].co = fn(v.co)

def lods(o, sk):
    out = [o]
    for i, r in ((1, .36), (2, .11)):
        c = o.copy(); c.data = o.data.copy(); bpy.context.scene.collection.objects.link(c)
        m = c.modifiers.new('d', 'DECIMATE'); m.ratio = r; m.use_symmetry = True; m.symmetry_axis = 'X'
        for x in bpy.context.selected_objects: x.select_set(False)
        bpy.context.view_layer.objects.active = c; c.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
        c.name = o.name + '_LOD%d' % i; out.append(c)
    o.name = o.name + '_LOD0'
    return out

def main():
    breed, src, out = sys.argv[sys.argv.index('--') + 1:][:3]
    made = breed in breeds.SHAPES                       # out of the shepherd: see breeds.py
    o, sk, S, line = load('german_shepherd' if made else breed, src); B = sk.data.bones; o.name = breed; mouth = Vector((0, S['front_y'], S['line_z']))
    collar, harness, rings = straps.make(o, sk, S, D)
    all_ = lods(o, sk)
    for x in all_:
        shapes(x, S, line, B)
        # At most four bones a point, adding up to one.
        for y in bpy.context.selected_objects: y.select_set(False)
        bpy.context.view_layer.objects.active = x; x.select_set(True)
        bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
        m = x.modifiers.new('a', 'ARMATURE'); m.object = sk; x.parent = sk
    for x in (collar, harness):
        x.shape_key_add(name='Basis'); k = x.shape_key_add(name='puppy', from_mix=False); k.value = 0
        for i, v in enumerate(x.data.vertices): k.data[i].co = puppy(v.co, S, B)
        m = x.modifiers.new('a', 'ARMATURE'); m.object = sk; x.parent = sk
    if made:
        M = breeds.Morph(breed, sk, S, line)
        for x in all_ + [collar, harness]: M.mesh(x)
        rings = {'collarRing': M(rings['collarRing'], {'neck1': 1.0}), 'harnessRing': M(rings['harnessRing'], {'chest': 1.0})}; mouth = M(mouth, {'head': 1.0})
        M.bones(sk); B = sk.data.bones
    info = A.bake(sk)
    sc = bpy.context.scene; sc.render.fps = A.FPS
    for x in bpy.context.selected_objects: x.select_set(False)
    for x in all_ + [sk, collar, harness]: x.select_set(True)
    bpy.context.view_layer.objects.active = sk
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, breed + '.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        use_armature_deform_only=False, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=.3,
        mesh_smooth_type='OFF', use_mesh_modifiers=False, path_mode='STRIP')
    h = {b.name: b.head_local for b in B}
    json.dump(dict(breed=breed, triangles=[sum(len(p.vertices) - 2 for p in x.data.polygons) for x in all_], withers=round(h['scapula_L'].z + .05, 3), legs=round(h['upperarm_L'].z, 3),
                   nose=[round(-mouth.y, 3), round(mouth.z, 3)], thigh=round(h['thigh_L'].z, 3), collarRing=[round(-rings['collarRing'].y, 4), round(rings['collarRing'].z, 4)], harnessRing=[round(-rings['harnessRing'].y, 4), round(rings['harnessRing'].z, 4)], neck=[round(-h['neck1'].y, 3), round(h['neck1'].z, 3)], clips=info), open(os.path.join(out, breed + '_clips.json'), 'w'), indent=1)
    print('BUILT', breed, [sum(len(p.vertices) - 2 for p in x.data.polygons) for x in all_], 'clips', len(info))

if __name__ == '__main__': main()
