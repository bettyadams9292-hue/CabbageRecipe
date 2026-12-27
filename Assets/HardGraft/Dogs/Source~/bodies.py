"""Blender: the short-coated breeds, each from a body of its own (bodies/*.glb, CC0). Puts them on the shared skeleton: joints
placed by hand from measured drawings, skin weights, a mouth that opens along that breed's own lips, tail and ears set to the
shared resting pose. Gives build.py what the shepherd gives it. Lengths are metres; a dog faces -Y."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
import dogmesh as D, mouth as MO, face, head

HERE = os.path.dirname(os.path.abspath(__file__)); sm = D.smooth
def mix(a, b, t): return a + (b - a) * t

# k: the file's units to metres. spine: pelvis to the base of the neck, two neck joints, the head's joint and its end (y, z).
# fore: shoulder blade top, shoulder, elbow, wrist, foot, toe end; hind: hip, knee, hock, foot, toe end (x, y, z). tail: five points.
# mouth: where the lips part at the back, the line of the lips, and how high (arch) and wide they rise to the nose at the front.
BASE = {
    'pit_bull': dict(k=.384, spine=[(.205, .365), (.12, .375), (.03, .378), (-.06, .380), (-.145, .405), (-.19, .465), (-.225, .525), (-.33, .52)],
        fore=[(.060, -.085, .405), (.092, -.165, .290), (.112, -.100, .212), (.115, -.133, .072), (.119, -.150, .024), (.128, -.190, .012)],
        hind=[(.062, .185, .335), (.085, .140, .218), (.092, .246, .118), (.098, .236, .036), (.104, .190, .012)],
        tail=[(.240, .378), (.278, .366), (.308, .361), (.338, .366), (.366, .373)], hinge=(-.232, .502), jawtip=(-.335, .452), ear=(-.205, .590),
        mouth=dict(corner_y=-.283, line_y=-.330, line_z=.467, slope=.42, front_y=-.348, half_width=.042, arch=.020, arch_w=.030, open=True)),
    'rottweiler': dict(k=.4372, spine=[(.275, .455), (.17, .465), (.06, .465), (-.06, .470), (-.175, .505), (-.225, .575), (-.270, .650), (-.375, .645)],
        fore=[(.058, -.115, .500), (.082, -.200, .350), (.092, -.140, .262), (.093, -.153, .095), (.099, -.178, .028), (.104, -.224, .013)],
        hind=[(.065, .255, .410), (.085, .200, .270), (.088, .324, .148), (.096, .311, .045), (.101, .259, .014)],
        tail=[(.330, .450), (.365, .385), (.378, .320), (.390, .255), (.415, .195)], hinge=(-.285, .640), jawtip=(-.392, .588), ear=(-.262, .715),
        mouth=dict(corner_y=-.322, line_y=-.393, line_z=.597, slope=-.11, front_y=-.402, half_width=.046, arch=.024, arch_w=.026)),
    'cane_corso': dict(k=.4703, spine=[(.285, .490), (.175, .500), (.06, .495), (-.06, .500), (-.165, .540), (-.21, .610), (-.255, .690), (-.400, .665)],
        fore=[(.060, -.100, .520), (.090, -.195, .370), (.104, -.128, .285), (.102, -.145, .100), (.108, -.175, .028), (.114, -.222, .013)],
        hind=[(.070, .260, .440), (.092, .205, .300), (.100, .342, .157), (.109, .330, .046), (.118, .258, .014)],
        tail=[(.345, .480), (.385, .400), (.402, .310), (.420, .220), (.445, .135)], hinge=(-.295, .655), jawtip=(-.425, .596), ear=(-.262, .765),
        mouth=dict(corner_y=-.360, line_y=-.4207, line_z=.598, slope=-.10, front_y=-.432, half_width=.050, arch=.042, arch_w=.033)),
    'malinois': dict(k=.5218, spine=[(.185, .480), (.09, .495), (-.02, .500), (-.125, .508), (-.230, .550), (-.285, .625), (-.325, .700), (-.460, .665)],
        fore=[(.055, -.175, .530), (.075, -.262, .385), (.088, -.202, .290), (.086, -.212, .098), (.090, -.240, .027), (.094, -.288, .013)],
        hind=[(.066, .170, .430), (.085, .122, .292), (.092, .264, .170), (.093, .254, .046), (.097, .195, .013)],
        tail=[(.245, .465), (.300, .375), (.365, .305), (.430, .275), (.496, .272)], hinge=(-.345, .672), jawtip=(-.470, .624), ear=(-.330, .775),
        mouth=dict(corner_y=-.402, line_y=-.471, line_z=.6297, slope=.163, front_y=-.478, half_width=.038, arch=0, arch_w=.03)),
}
# Which body each breed is made on, its height, and how it's reshaped. wide: trunk; leg: length; head: size; muzzle: length;
# ear: (length, bend of the tip in degrees forward and out): British dogs keep their ears, so the bull breeds' fold over.
BREEDS = {
    'xl_bully': dict(base='cane_corso', size=.98, wide=1.28, leg=.80, head=1.06, muzzle=.86, ear=(1.0, 75, 40), tail=.8, jaw_back=.013),
    'pit_bull': dict(base='cane_corso', size=.80, wide=1.02, leg=1.08, head=.93, muzzle=1.0, ear=(1.0, 75, 40), tuck=.020, tail=.85, jaw_back=.013),
    'staffie': dict(base='cane_corso', size=.66, wide=1.16, leg=.98, head=1.05, muzzle=.84, ear=(1.0, 75, 40), tuck=.012, tail=.85, jaw_back=.013),
    'rottweiler': dict(base='rottweiler', size=1.12),
    'cane_corso': dict(base='cane_corso', size=1.10, jaw_back=.013),
    'malinois': dict(base='malinois', size=1.02),
}
TAIL = [Vector((0, .071, -.091)), Vector((0, .054, -.110)), Vector((0, .041, -.111)), Vector((0, .037, -.097))]   # how the shepherd's hangs: the shared rest

EYES = {'pit_bull': (.047, -.303, .568), 'rottweiler': (.044, -.342, .683), 'cane_corso': (.047, -.363, .714), 'malinois': (.044, -.409, .7195)}   # on the skin, in the file's own size

def mode(o, m):
    for x in bpy.context.selected_objects: x.select_set(False)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode=m)

def body(base):
    """The mesh, welded, in metres, feet on the floor."""
    G = BASE[base]; bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(HERE, 'bodies', base + '.glb')); o = [x for x in bpy.data.objects if x.type == 'MESH'][0]
    o.data.transform(o.matrix_world); o.parent = None; o.matrix_world.identity(); me = o.data; lo = min(v.co.z for v in me.vertices)
    for v in me.vertices: v.co = Vector((v.co.x, v.co.y, v.co.z - lo)) * G['k']
    if me.has_custom_normals: mode(o, 'OBJECT'); bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=2e-5)
    for f in bm.faces: f.smooth = True
    for e in bm.edges: e.smooth = True
    bm.to_mesh(me); bm.free()
    # one coat material: the maps are ours
    me.materials.clear(); m = bpy.data.materials.new('Coat'); m.use_nodes = True; me.materials.append(m)
    me.uv_layers[0].name = 'UVMap'; o.name = base
    return o, G

def skeleton(o, G):
    arm = bpy.data.armatures.new('Dog'); sk = bpy.data.objects.new('Dog', arm); bpy.context.scene.collection.objects.link(sk); mode(sk, 'EDIT'); eb = arm.edit_bones
    def B(n, a, b, p):
        e = eb.new(n); e.head = a; e.tail = b; e.align_roll(Vector((1, 0, 0)))
        if p: e.parent = eb[p]
        return e
    r = B('root', Vector((0, 0, 0)), Vector((0, -.12, 0)), None); r.use_deform = False
    s = [Vector((0, y, z)) for y, z in G['spine']]
    for i, n in enumerate(('pelvis', 'spine1', 'spine2', 'chest', 'neck1', 'neck2', 'head')): B(n, s[i], s[i + 1], ['root', 'pelvis', 'spine1', 'spine2', 'chest', 'neck1', 'neck2'][i])
    # each ear: its tip is the highest point of that side of the head, or the furthest out if it hangs
    ey, ez = G['ear']
    for t, g in (('L', 1), ('R', -1)):
        near = [v.co for v in o.data.vertices if v.co.x * g > .02 and v.co.z > ez - .055 and abs(v.co.y - ey) < .09]
        base = G.get('earbase_' + t); tip = G.get('eartip_' + t)
        if not tip:
            top = max(near, key=lambda c: c.z); tip = top.copy()
        root = [c for c in near if abs(c.z - ez) < .012]
        base = Vector((sum(c.x for c in root) / len(root), ey, ez)) if not base else Vector(base)
        if 'earx' in G: base.x = G['earx'] * g
        tip = Vector(tip); m = base.lerp(tip, .5); B('ear1_' + t, base, m, 'head'); B('ear2_' + t, m, tip, 'ear1_' + t)
        F = [Vector((x * g, y, z)) for x, y, z in G['fore']]; H = [Vector((x * g, y, z)) for x, y, z in G['hind']]
        for i, n in enumerate(('scapula', 'upperarm', 'forearm', 'pastern', 'toes')): B(n + '_' + t, F[i], F[i + 1], 'chest' if i == 0 else ('scapula', 'upperarm', 'forearm', 'pastern')[i - 1] + '_' + t)
        for i, n in enumerate(('thigh', 'shin', 'hock', 'hindpaw')): B(n + '_' + t, H[i], H[i + 1], 'pelvis' if i == 0 else ('thigh', 'shin', 'hock')[i - 1] + '_' + t)
    T = [Vector((0, y, z)) for y, z in G['tail']]
    for i in range(4): B('tail%d' % (i + 1), T[i], T[i + 1], 'pelvis' if i == 0 else 'tail%d' % i)
    M = G['mouth']; h = Vector((0, *G['hinge'])); j = Vector((0, *G['jawtip'])); B('jaw', h, j, 'head')
    ty = M['corner_y'] + (M['front_y'] - M['corner_y']) * .3; B('tongue', Vector((0, ty, h.lerp(j, (ty - h.y) / (j.y - h.y)).z)), j + Vector((0, .012, .003)), 'jaw')
    mode(sk, 'OBJECT'); return sk

def weights(o, sk):
    """Blender's heat weights, then tidied: a leg can't pull the other leg, nor the head a paw."""
    for n in ('jaw', 'tongue'): sk.data.bones[n].use_deform = False
    mode(o, 'OBJECT'); o.select_set(True); sk.select_set(True); bpy.context.view_layer.objects.active = sk; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    for m in list(o.modifiers): o.modifiers.remove(m)
    o.parent = None; names = [g.name for g in o.vertex_groups]; none = 0
    for v in o.data.vertices:
        w = {names[g.group]: g.weight for g in v.groups if g.weight > .004}
        for n in list(w):
            if n[-2:] in ('_L', '_R') and (n[-1] == 'L') != (v.co.x > 0) and abs(v.co.x) > .004: del w[n]
            elif n in ('scapula_L', 'scapula_R'): w[n] *= .8        # the blade slides under the skin
        t = sum(w.values())
        if t < 1e-4: none += 1; b = min((b for b in sk.data.bones if b.use_deform), key=lambda b: ((b.head_local + b.tail_local) / 2 - v.co).length); w = {b.name: 1.0}; t = 1
        for g in o.vertex_groups: g.remove([v.index])
        for n, x in w.items(): o.vertex_groups[n].add([v.index], x / t, 'REPLACE')
    print('WEIGHTS none', none)
    for n in ('jaw', 'tongue'): sk.data.bones[n].use_deform = True

def W(o): names = [g.name for g in o.vertex_groups]; return [{names[g.group]: g.weight for g in v.groups} for v in o.data.vertices]
def put(o, ws):
    for n in {n for w in ws for n in w}:
        if n not in o.vertex_groups: o.vertex_groups.new(name=n)
    for g in o.vertex_groups: g.remove(range(len(o.data.vertices)))
    for i, w in enumerate(ws):
        t = sum(w.values()) or 1
        for n, x in w.items():
            if x > 1e-4: o.vertex_groups[n].add([i], x / t, 'REPLACE')

def arch(M):
    return lambda c: M['arch'] * math.exp(-(c.x / M['arch_w']) ** 2) * sm(M['corner_y'], mix(M['corner_y'], M['front_y'], .7), c.y)

def rest(o, sk, turns):
    """Turn these bones ({name: (axis, degrees) or a matrix}) and make that how the dog stands."""
    mode(sk, 'POSE')
    for n, R in turns.items():
        b = sk.data.bones[n]; pb = sk.pose.bones[n]; pb.rotation_mode = 'QUATERNION'; r = b.matrix_local.to_3x3(); pb.rotation_quaternion = (r.inverted() @ R @ r).to_quaternion()
    bpy.context.view_layer.update(); m = o.modifiers.new('a', 'ARMATURE'); m.object = sk; mode(o, 'OBJECT'); bpy.ops.object.modifier_apply(modifier='a')
    mode(sk, 'POSE'); bpy.ops.pose.armature_apply(selected=False); mode(sk, 'OBJECT')

def close_mouth(o, G):
    """The pit bull was made with its mouth open: its own lower jaw, teeth and tongue go on the jaw bone, ready to be shut."""
    M = G['mouth']; a = arch(M); hy, hz = G['hinge']; ws = W(o); line = lambda y: M['line_z'] + (y - M['line_y']) * M['slope']; J = MO.jawness(dict(M, hinge=G['hinge'], k=1.0), None)
    for v, w in zip(o.data.vertices, ws):
        c = v.co
        if c.y > hy + .04: continue
        d = line(c.y) + a(c) - c.z                                 # how far below the parting of the lips
        g = J(c); back = sm(M['corner_y'] - .012, M['corner_y'] + .004, c.y); k = mix(sm(-.0015, .0015, d), g, back)
        if k <= 0: continue
        for n in w: w[n] *= 1 - k
        w['jaw'] = k
    put(o, ws)

def reshape(o, sk, P, G):
    """A breed made on another's body: height off the ground, breadth, head and muzzle, belly drawn up. Mesh and bones alike."""
    if 'wide' not in P: return
    h = {b.name: Vector(b.head_local) for b in sk.data.bones}; el = h['forearm_L'].z; hd = h['head'].copy(); nose = min(v.co.y for v in o.data.vertices); eye = mix(hd.y, nose, .52)
    def go(c, hw, leg):
        p = c.copy(); wide = P['wide']; p.x *= mix(mix(wide, 1, .15), 1, hw) if not leg else 1
        if leg:                                                     # legs slimmer or stouter about their own middle, standing as wide as the body
            cx = math.copysign(G['fore'][3][0] if c.y < .02 else G['hind'][2][0], c.x); low = sm(el + .06, el - .05, c.z); q = cx * mix(wide, 1, .25) + (c.x - cx) * mix(wide, 1, .45); p.x = mix(c.x * wide, q, low)
        if 'tuck' in P: p.z += P['tuck'] * math.exp(-((c.y - .10) / .10) ** 2) * sm(el + .13, el - .02, c.z) * sm(.05, .02, abs(c.x) - .06) * (not leg)
        if hw > 0:
            q = c.copy()
            if q.y < eye: q.y = eye + (q.y - eye) * P['muzzle']
            q = hd + (q - hd) * P['head']; p = p.lerp(q, hw)
        p.z = p.z * P['leg'] if p.z < el else p.z + el * (P['leg'] - 1)
        return p
    ws = W(o); LEG = ('forearm', 'pastern', 'toes', 'shin', 'hock', 'hindpaw', 'thigh', 'upperarm')
    HEAD = ('head', 'jaw', 'tongue', 'ear1_L', 'ear1_R', 'ear2_L', 'ear2_R')
    for v, w in zip(o.data.vertices, ws):
        hw = min(1, sum(w.get(n, 0) for n in HEAD)); lw = min(1, sum(x for n, x in w.items() if n[:-2] in LEG)); v.co = go(v.co, hw, False).lerp(go(v.co, hw, True), lw)
    mode(sk, 'EDIT')
    for e in sk.data.edit_bones:
        if e.name == 'root': continue
        hw = float(e.name in HEAD); lg = e.name[:-2] in LEG
        a, b = go(e.head, hw, lg), go(e.tail, float(e.name in HEAD or e.name == 'neck2'), lg); e.head = a; e.tail = b; e.align_roll(Vector((1, 0, 0)))
    mode(sk, 'OBJECT')
    for k in ('mouth',):                                            # the mouth's measurements go with it
        M = G[k]; c = go(Vector((0, M['corner_y'], M['line_z'] + (M['corner_y'] - M['line_y']) * M['slope'])), 1, False); f = go(Vector((0, M['front_y'], M['line_z'] + (M['front_y'] - M['line_y']) * M['slope'])), 1, False)
        M.update(corner_y=c.y, front_y=f.y, line_y=f.y, line_z=f.z, slope=(c.z - f.z) / (c.y - f.y), half_width=M['half_width'] * P['head'], arch=M['arch'] * P['head'], arch_w=M['arch_w'] * P['head'])

def shut(o, sk, G, deg):
    """Jaw up until the lips meet, and the lip in the middle let down to it."""
    rest(o, sk, {'jaw': Matrix.Rotation(math.radians(-deg), 3, 'X')}); M = G['mouth']; f = M['front_y']; hw = M['half_width']; ws = W(o); q = M['half_width'] / .042
    for v, w in zip(o.data.vertices, ws):
        c = v.co
        if c.y > f + .075 * q or w.get('jaw', 0) > .4: continue
        c.z -= .027 * q * math.exp(-(c.x / (.030 * q)) ** 2) * sm(M['line_z'] + .075 * q, M['line_z'] + .030 * q, c.z) * sm(f + .070 * q, f + .030 * q, c.y)

def longer_tail(o, sk, f):
    """The tail drawn out along itself."""
    B = sk.data.bones; js = [B['tail%d' % i].head_local.copy() for i in range(1, 5)] + [B['tail4'].tail_local.copy()]; run = [0]
    for a, b in zip(js, js[1:]): run.append(run[-1] + (b - a).length)
    new = [js[0]]
    for i in range(4): new.append(new[-1] + (js[i + 1] - js[i]) * f)
    for v, w in zip(o.data.vertices, W(o)):
        t = min(1, sum(x for n, x in w.items() if n[:4] == 'tail'))
        if t <= 0: continue
        best = None
        for i in range(4):
            d = js[i + 1] - js[i]; u = (v.co - js[i]).dot(d) / d.length_squared; u = max(0, u if i == 3 else min(1, u)); q = js[i] + d * u; L = (v.co - q).length
            if best is None or L < best[0]: best = (L, new[i] + (new[i + 1] - new[i]) * u - q)
        v.co += best[1] * t
    mode(sk, 'EDIT')
    for i in range(4): e = sk.data.edit_bones['tail%d' % (i + 1)]; e.head, e.tail = new[i], new[i + 1]; e.align_roll(Vector((1, 0, 0)))
    mode(sk, 'OBJECT')

def load(breed):
    import copy
    P = BREEDS[breed]; o, G = body(P['base']); G = copy.deepcopy(G); M = G['mouth']; sk = skeleton(o, G); weights(o, sk)
    from mathutils.bvhtree import BVHTree
    tree = BVHTree.FromPolygons([v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]); marks = {}
    for t, g in (('L', 1), ('R', -1)):
        x, y, z = EYES[P['base']]; h = tree.find_nearest(Vector((x * g, y, z))); vs = list(o.data.polygons[h[2]].vertices); marks[t] = (vs, bary(h[0], [o.data.vertices[i].co for i in vs]))
    mats = [D.new_mat('Mouth', (.10, .022, .022), .35), D.new_mat('Teeth', (.72, .66, .52), .3), D.new_mat('Tongue', (.52, .17, .17), .35)]
    if M.get('open'): close_mouth(o, G)
    reshape(o, sk, P, G)
    # the tail hangs as the shepherd's does, so the shared movements fit
    turns = {}; B = sk.data.bones; done = Matrix.Identity(3)
    for i in range(4):
        b = B['tail%d' % (i + 1)]; d = done @ (b.tail_local - b.head_local); r = d.rotation_difference(TAIL[i]).to_matrix(); turns[b.name] = done.inverted() @ r @ done; done = r @ done
    for t, g in (('L', 1), ('R', -1)):
        l, fwd, out = P.get('ear', (1, 0, 0))
        if fwd or out:
            for n, k in (('ear1_', .25), ('ear2_', .75)): turns[n + t] = Matrix.Rotation(math.radians(out * k * g), 3, 'Y') @ Matrix.Rotation(math.radians(fwd * k), 3, 'X')
    rest(o, sk, turns)
    if P.get('tail', 1) != 1: longer_tail(o, sk, P['tail'])
    if M.get('open'): shut(o, sk, G, P.get('shut', 11))
    k = P['size']
    if k != 1:
        for v in o.data.vertices: v.co *= k
        mode(sk, 'EDIT')
        for e in sk.data.edit_bones:
            if e.name != 'root': e.head, e.tail = e.head * k, e.tail * k
        for e in sk.data.edit_bones: e.align_roll(Vector((1, 0, 0)))
        mode(sk, 'OBJECT')
        for n in ('corner_y', 'line_y', 'line_z', 'front_y', 'half_width', 'arch', 'arch_w'): M[n] *= k
    S = {**{n: M[n] for n in ('corner_y', 'line_y', 'line_z', 'slope', 'front_y', 'half_width')}, 'hinge': (B['jaw'].head_local.y, B['jaw'].head_local.z), 'mats': mats, 'k': k, 'tooth': k * M['half_width'] / k / .042, 'arch': arch(M), 'open': M.get('open', False), 'plain_jaw': True}
    o.name = breed
    where = {t: sum((o.data.vertices[i].co * w for i, w in zip(vs, ws)), Vector()) for t, (vs, ws) in marks.items()}
    if S['open']:
        line = lambda y: S['line_z'] + (y - S['line_y']) * S['slope']
        for m in mats: o.data.materials.append(m)
        T = dict(S, front_y=S['front_y'] - .004 * k, half_width=S['half_width'] * .93); t = D.teeth_and_tongue(o, T, lambda y: line(y) + .30 * S['half_width']); keep_bone(t, 'head')
        for v in t.data.vertices: v.co.z += S['arch'](v.co) * .25
    else:
        T, line, rise, pts = MO.open_mouth(o, sk, S); S['front_y'] = T['front_y']; S['half_width'] = T['half_width']; S['lip'] = pts; w = M['arch_w']
        t = D.teeth_and_tongue(o, T, line)
        jw = t.vertex_groups['jaw'].index; low = [v for v in t.data.vertices if any(g.group == jw and g.weight > .5 for g in v.groups)]
        for v in low: v.co.y += P.get('jaw_back', 0) * k * sm(S['corner_y'] - .02 * k, S['front_y'], v.co.y)
        for v in t.data.vertices: v.co.z += rise * .45 * math.exp(-(v.co.x / w) ** 2) * sm(S['corner_y'], S['front_y'], v.co.y)
    if not S['open']: face.tuck_teeth(t, o, S)
    D.join(o, [t]); finish_face(o, sk, S, where)
    return o, sk, S, line

def finish_face(o, sk, S, where):
    head.sculpt(o, sk, S, o.name, where)
    S['eyes'] = face.add(o, sk, S, where, [D.new_mat('Eye', (.25, .12, .04), .05), D.new_mat('Lid', (.03, .022, .02), .3)])
    D.join(o, [face.whiskers(o, sk, S, S['eyes'], D.new_mat('Whisker', (.05, .045, .04), .5))])

def bary(p, t):
    a, b, c = t; n = (b - a).cross(c - a); A = n.length_squared; u = (c - b).cross(p - b).dot(n) / A; v = (a - c).cross(p - c).dot(n) / A; return (u, v, 1 - u - v)

def keep_bone(t, bone):
    """Only the teeth and gums on this bone."""
    g = t.vertex_groups[bone].index; bm = bmesh.new(); bm.from_mesh(t.data); dv = bm.verts.layers.deform.verify()
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v[dv].get(g, 0) < .5 or v.co.y > t.get('back', 9)], context='VERTS'); bm.to_mesh(t.data); bm.free()
