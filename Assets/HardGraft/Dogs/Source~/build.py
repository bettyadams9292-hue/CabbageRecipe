"""Blender: builds a breed's game model.
  blender -b --python build.py -- <breed> <source .blend for the shepherd> <out folder> <folder to keep the .blend for coat.py>
Writes <breed>.fbx (LOD0-2 on the shared skeleton, every clip, a puppy and a snarl shape) and <breed>_clips.json."""
import bpy, bmesh, sys, os, json, math
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dogmesh as D, doganim as A, straps, bodies, face, skin, detail, head, hind
from coat import FUR
from mathutils import Vector
import numpy as np

BREEDS = {
    'german_shepherd': dict(corner_y=-.374, line_y=-.4417, line_z=.6215, slope=.24, front_y=-.452, half_width=.040, hinge=(-.335, .655), mesh='GermanShepherd_Mesh', rig='001_GermanShepherd_Rig'),
}

def load(breed, src):
    if breed not in BREEDS: return bodies.load(breed)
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
    o.name = breed; o.data.uv_layers[0].name = 'UVMap'; S.update(k=1.0, open=False); bodies.finish_face(o, sk, S, {'L': Vector((.041, -.373, .7206)), 'R': Vector((-.041, -.373, .7206))})
    return o, sk, S, line

ORDER = ['Mouth', 'Teeth', 'Tongue', 'Eye', 'Lid', 'Whisker', 'Coat']
def order(o):
    """The coat last: the game draws the layers of fur on the last piece."""
    me = o.data; old = [m.name.split('.')[0] for m in me.materials]; now = [ORDER.index(n) for n in old]; idx = [now[p.material_index] for p in me.polygons]; mats = {n: m for n, m in zip(old, me.materials)}
    me.materials.clear()
    for n in ORDER: me.materials.append(mats[n])
    me.polygons.foreach_set('material_index', idx); me.update()

def nose_tip(o, S):
    me = o.data; i = me.materials.find('Coat'); near = [me.vertices[a].co for p in me.polygons if p.material_index == i for a in p.vertices if abs(me.vertices[a].co.x) < .012 * S['k'] and me.vertices[a].co.z > S['line_z'] + .012 * S['k']]
    return list(min(near, key=lambda c: c.y))

def facts(o, sk, S, breed):
    """What the coat painter needs to know, kept on the object."""
    o['skin'] = json.dumps(dict(k=S['k'], body='german_shepherd' if breed in BREEDS else bodies.BREEDS[breed]['base'], nose=S['nose'], eyes=[list(e.at) for e in S['eyes']], lip=[list(p) for p in S.get('lip', [])],
        corner_y=S['corner_y'], line_y=S['line_y'], line_z=S['line_z'], slope=S['slope'], open=S['open'], **head.facts(o, S)))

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

class Scaled:
    """A breed's bones at the shepherd's size, for puppy(), which is written in the shepherd's measurements."""
    def __init__(self, B, K): self.B, self.K = B, K
    def __getitem__(self, n): b = self.B[n]; return type('b', (), dict(head_local=b.head_local / self.K, tail_local=b.tail_local / self.K))

def puppy_of(S, B):
    K = B['pelvis'].head_local.z / .466; T = dict(S, front_y=S['front_y'] / K); C = Scaled(B, K); return lambda v: puppy(v / K, T, C) * K

def breath(v, S, B):
    """Chest full: the ribs out to the sides and a little down."""
    c, p = B['chest'].head_local, B['pelvis'].head_local; t = (v.y - (c.y - .02)) / (p.y - c.y); k = B['pelvis'].head_local.z / .466
    w = D.smooth(-.12, .18, t) * (1 - D.smooth(.50, .95, t)) * D.smooth(.24 * k, .34 * k, v.z); q = v.copy(); x = abs(v.x) / (.09 * k)
    side = min(1, x) * (1 - D.smooth(1.25, 1.7, x)); q.x += math.copysign(.0075 * k * w * side, v.x); q.z -= .005 * k * w * (1 - D.smooth(c.z - .16 * k, c.z - .02 * k, v.z)); return q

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
    k = o.shape_key_add(name='blink', from_mix=False); k.value = 0
    for i, c in enumerate(face.blinked(o, S['eyes'])): k.data[i].co = c
    # a whisker goes with the skin it grows from, whole
    root = {}; near = {i: [] for f in o.data.polygons if o.data.materials[f.material_index].name.startswith('Whisker') for i in f.vertices}
    for e in o.data.edges:
        a, b = e.vertices
        if a in near and b in near: near[a].append(b); near[b].append(a)
    for i in sorted(near):
        if i in root: continue
        isl, todo = {i}, [i]
        while todo:
            for n in near[todo.pop()]:
                if n not in isl: isl.add(n); todo.append(n)
        for j in isl: root[j] = min(isl)
    for name, fn in (('puppy', puppy_of(S, B)), ('breath', lambda v: breath(v, S, B)), ('snarl', lambda v: snarl(v, S, line, B))):
        k = o.shape_key_add(name=name, from_mix=False); k.value = 0
        for i, v in enumerate(o.data.vertices):
            if name == 'snarl' and (i in ins or i in low): continue
            if i in root: q = o.data.vertices[root[i]].co; k.data[i].co = v.co + fn(q) - q
            else: k.data[i].co = fn(v.co)

KNEE = []
def fold(o, sk, shape, breed):
    """The two shapes that put right a shut back leg."""
    for b in sk.pose.bones: b.rotation_mode = 'QUATERNION'
    F, knee = hind.folded(o, sk, A.Solver(sk, shape), A.pose_at('sit', 0), A.apply, .026 if breed == 'german_shepherd' else .014); KNEE[:] = knee
    for b in sk.pose.bones: b.matrix_basis.identity()
    co = np.array([v.co[:] for v in o.data.vertices])
    for s in 'LR': k = o.shape_key_add(name='fold_' + s, from_mix=False); k.value = 0; k.data.foreach_set('co', (co + F[s]).ravel())

def lods(o, sk):
    out = [o]
    for i, r in ((1, .36), (2, .11)):
        c = o.copy(); c.data = o.data.copy(); bpy.context.scene.collection.objects.link(c)
        # no whiskers or lid edges from further off
        bm = bmesh.new(); bm.from_mesh(c.data); w = c.data.materials.find('Whisker'); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == w], context='FACES'); bm.to_mesh(c.data); bm.free()
        m = c.modifiers.new('d', 'DECIMATE'); m.ratio = r; m.use_symmetry = True; m.symmetry_axis = 'X'
        for x in bpy.context.selected_objects: x.select_set(False)
        bpy.context.view_layer.objects.active = c; c.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
        c.name = o.name + '_LOD%d' % i; out.append(c)
    o.name = o.name + '_LOD0'
    return out

def main():
    breed, src, out, keep = sys.argv[sys.argv.index('--') + 1:][:4]
    o, sk, S, line = load(breed, src); order(o)
    if breed == 'german_shepherd':                      # its body came with the biggest faces of them all, and it's the one you're nearest to
        hd = sk.data.bones['head'].head_local; paw = lambda c: c.z < .10; behind = lambda c: c.y > hd.y + .01 or c.z < hd.z - .13
        detail.rounder(o, behind, .0115); detail.rounder(o, paw, .0055, 3)
    S['nose'] = nose_tip(o, S); head.nose(o, S, breed); S['nose'] = nose_tip(o, S); facts(o, sk, S, breed)
    detail.paws(o, sk, S, breed != 'german_shepherd' and bodies.BREEDS[breed]['base'] not in ('cane_corso', 'rottweiler'), .056 if breed == 'german_shepherd' else .034)      # (theirs and the shepherd's came with toes)
    skin.lay_out(o, sk, S, o.data.materials.find('Coat'))
    ci = o.data.materials.find('Coat'); new, old = o.data.uv_layers['UVMap'].data, o.data.uv_layers['Old'].data       # only the coat's laid out afresh
    for p in o.data.polygons:
        if p.material_index != ci:
            for l in p.loop_indices: new[l].uv = old[l].uv
    # the coat painter works from this very mesh and layout
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(keep, breed + '.blend'), compress=True, copy=True)
    if os.environ.get('SKIN_ONLY'): return
    hind.midline(o); hind.fix(o, sk, breed); shape = hind.measure(o, sk, breed)
    o.data.uv_layers.remove(o.data.uv_layers['Old']); B = sk.data.bones; o.name = breed; mouth = Vector((0, S['front_y'], S['line_z']))
    collar, harness, rings = straps.make(o, sk, S, D, [FUR[breed][n] / 1000 * (1 - FUR[breed]['flat']) for n in ('neck', 'body')])
    straps.under(o, collar, S['k']); all_ = lods(o, sk)
    for x in all_:
        shapes(x, S, line, B)
        # At most four bones a point, adding up to one.
        for y in bpy.context.selected_objects: y.select_set(False)
        bpy.context.view_layer.objects.active = x; x.select_set(True)
        bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
        m = x.modifiers.new('a', 'ARMATURE'); m.object = sk; x.parent = sk
        fold(x, sk, shape, breed)
    small = puppy_of(S, B)
    for x in (collar, harness):
        x.shape_key_add(name='Basis'); k = x.shape_key_add(name='puppy', from_mix=False); k.value = 0
        for i, v in enumerate(x.data.vertices): k.data[i].co = small(v.co)
        if x is harness:
            k = x.shape_key_add(name='breath', from_mix=False); k.value = 0
            for i, v in enumerate(x.data.vertices): k.data[i].co = breath(v.co, S, B)
        m = x.modifiers.new('a', 'ARMATURE'); m.object = sk; x.parent = sk
    info = A.bake(sk, .3 if breed in ('german_shepherd', 'malinois') else 1, shape); info['turn']['degrees'] = A.TURN
    sc = bpy.context.scene; sc.render.fps = A.FPS
    for x in bpy.context.selected_objects: x.select_set(False)
    for x in all_ + [sk, collar, harness]: x.select_set(True)
    bpy.context.view_layer.objects.active = sk
    # Unity numbers a mesh's pieces in the order it meets them: put them in the order of its materials
    for x in all_ + [collar, harness]:
        bpy.ops.object.select_all(action='DESELECT'); x.hide_set(False); x.select_set(True); bpy.context.view_layer.objects.active = x
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.sort_elements(type='MATERIAL', elements={'FACE'}); bpy.ops.object.mode_set(mode='OBJECT')
        m = [p.material_index for p in x.data.polygons]; assert m == sorted(m), x.name
    for x in [sk, collar, harness] + all_: x.hide_set(False); x.select_set(True)
    bpy.context.view_layer.objects.active = sk
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, breed + '.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        use_armature_deform_only=False, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=.3,
        mesh_smooth_type='OFF', use_mesh_modifiers=False, path_mode='STRIP')
    h = {b.name: b.head_local for b in B}; tip = B['hindpaw_L'].tail_local - B['hindpaw_L'].head_local
    json.dump(dict(breed=breed, triangles=[sum(len(p.vertices) - 2 for p in x.data.polygons) for x in all_], withers=round(h['scapula_L'].z + .05, 3), legs=round(h['upperarm_L'].z, 3),
                   nose=[round(-mouth.y, 3), round(mouth.z, 3)], thigh=round(h['thigh_L'].z, 3), collarRing=[round(-rings['collarRing'].y, 4), round(rings['collarRing'].z, 4)], swing=rings['swing'], harnessRing=[round(-rings['harnessRing'].y, 4), round(rings['harnessRing'].z, 4)], neck=[round(-h['neck1'].y, 3), round(h['neck1'].z, 3)],
                   hindTip=[round(tip.x, 4), round(tip.z, 4), round(-tip.y, 4)], knee=KNEE, sat=A.SATBY, up=A.UPBY, clips=info, parts=[[x.data.materials[i].name.split('.')[0] for i in sorted({p.material_index for p in x.data.polygons})] for x in all_],
                   gear=[[x.data.materials[i].name.split('.')[0] for i in sorted({p.material_index for p in x.data.polygons})] for x in (collar, harness)]), open(os.path.join(out, breed + '_clips.json'), 'w'), indent=1)
    print('BUILT', breed, [sum(len(p.vertices) - 2 for p in x.data.polygons) for x in all_], 'clips', len(info))

if __name__ == '__main__': main()
