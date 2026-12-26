"""Blender: a scanned or sculpted dog into a game dog: a mouth that opens (teeth, tongue, gums), one shared skeleton,
a puppy shape and a snarl, and lower-detail versions. Used by build.py."""
import bpy, bmesh, math
from mathutils import Vector, Matrix

# What the shared skeleton is called in the game, from the names in 3dskillup's rig.
NAMES = {'DEF-pelvis': 'pelvis', 'DEF-spine.01': 'spine1', 'DEF-spine.02': 'spine2', 'DEF-chest': 'chest', 'DEF-neck.01': 'neck1', 'DEF-neck.02': 'neck2', 'DEF-head': 'head'}
for s in 'LR':
    for a, b in (('ear.01', 'ear1'), ('ear.02', 'ear2'), ('scapula', 'scapula'), ('front_upper', 'upperarm'), ('front_forearm', 'forearm'), ('front_paw', 'pastern'), ('front_toes', 'toes'),
                 ('hind_thigh', 'thigh'), ('hind_shin', 'shin'), ('hind_hock', 'hock'), ('hind_paw', 'hindpaw')):
        NAMES['DEF-%s.%s' % (a, s)] = '%s_%s' % (b, s)
for i in range(1, 5): NAMES['DEF-tail.0%d' % i] = 'tail%d' % i

def smooth(a, b, v):
    t = max(0.0, min(1.0, (v - a) / (b - a))) if a != b else float(v >= a)
    return t * t * (3 - 2 * t)

def new_mat(name, colour, rough):
    m = bpy.data.materials.new(name); m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value = (*colour, 1); p.inputs['Roughness'].default_value = rough
    return m

def shape_jaw(bm, low, line, S):
    """Scans leave the lower jaw thin and lopsided. This gives it one shape worked out from the middle line, so both sides match:
    narrower than the top lip and tucked in behind it, with a rounded chin. Its skin is taken from the muzzle just above."""
    from mathutils.bvhtree import BVHTree
    cy = S['corner_y']; yc = cy - .006; N = 24
    old = {v: v.co.copy() for v in low}
    lipv = [v for v in low if abs(old[v].z - line(old[v].y)) < 3e-4 and old[v].y < yc]
    # how far the lip is from the middle, by the angle round from straight ahead; left and right averaged
    ang = lambda c: math.atan2(abs(c.x), max(1e-6, yc - c.y))
    got = sorted((ang(old[v]), math.hypot(old[v].x, yc - old[v].y)) for v in lipv)
    def radius(a):
        w = s = 0
        for b, q in got:
            k = math.exp(-((a - b) / .07) ** 2); w += k; s += k * q
        return s / w if w > 1e-9 else got[-1][1]
    table = [radius(i / N * math.pi / 2) for i in range(N + 1)]
    def R(a):
        f = min(N - 1e-6, a / (math.pi / 2) * N); i = int(f); return mix2(table[i], table[i + 1], f - i)
    deep = max(line(c.y) - c.z for c in old.values() if c.y < yc) or .005
    side, tuck, d0, d1 = S.get('jaw_width', .84), S.get('jaw_tuck', .92), S.get('jaw_front', .016), S.get('jaw_back', .025)
    for v, c in old.items():
        d = max(0, line(c.y) - c.z); a = ang(c); rho = min(1.0, math.hypot(c.x, yc - c.y) / R(a)); lip = d < 3e-4
        th = 0 if lip else math.atan2(d / deep, rho)
        out, dn = (1 if lip else math.cos(th) ** .62), math.sin(th) ** .8
        q = R(a) * out; x = math.sin(a) * q * side; y = yc - math.cos(a) * q * tuck
        D = mix2(d1, d0, smooth(yc, S['front_y'], y))
        new = Vector((math.copysign(x, c.x) if abs(c.x) > 1e-5 else 0, y, line(y) - D * dn))
        keep = c.copy(); keep.z -= .012 * smooth(.0005, .010, d)
        v.co = keep.lerp(new, smooth(cy + .001, cy - .024, c.y))
    # skin from the muzzle straight above, as if folded down along the lips
    uv = bm.loops.layers.uv.active
    up = [f for f in bm.faces if not any(v in low for v in f.verts) and f.calc_center_median().y < cy + .02 and all(-.002 < v.co.z - line(v.co.y) < .045 for v in f.verts) and len(f.verts) == 3]
    vs, fs = [], []
    for f in up:
        fs.append(tuple(range(len(vs), len(vs) + 3))); vs += [v.co.copy() for v in f.verts]
    tree = BVHTree.FromPolygons(vs, fs)
    def bary(p, f):
        from mathutils.geometry import barycentric_transform
        A, B, C = [l[uv].uv.to_3d() for l in f.loops]
        return barycentric_transform(p, *[l.vert.co for l in f.loops], A, B, C).to_2d()
    for f in {f for v in low for f in v.link_faces if all(w in low for w in f.verts)}:
        if f.calc_center_median().y > cy - .004: continue
        pts = []
        for l in f.loops:
            c = l.vert.co; d = line(c.y) - c.z
            pts.append(Vector((c.x / side, yc - (yc - c.y) / tuck, line(c.y) + .001 + d * .8)))
        hits = [tree.find_nearest(p) for p in pts]; uvs = [bary(h[0], up[h[2]]) for h in hits]
        if max((a - b).length for a in uvs for b in uvs) > .05:      # across a seam in the skin: stay on one side of it
            m = tree.find_nearest(sum(pts, Vector()) / 3); g = up[m[2]]; uvs = [bary(m[0] + (h[0] - m[0]) * .3, g) for h in hits]
        for l, q in zip(f.loops, uvs): l[uv].uv = q

def mix2(a, b, t): return a + (b - a) * t

def cut_mouth(o, S):
    """S: corner_y (how far back the lips part), line (z of the lips at a y), hinge (y, z)."""
    me = o.data; bm = bmesh.new(); bm.from_mesh(me)
    dv = bm.verts.layers.deform.verify()
    cy, z0, y0, slope = S['corner_y'], S['line_z'], S['line_y'], S['slope']
    line = lambda y: z0 + (y - y0) * slope
    # Finer round the lips, so they part in a clean curve.
    near = [e for e in bm.edges if all(v.co.y < cy + .012 and abs(v.co.z - line(v.co.y)) < .03 for v in e.verts)]
    bmesh.ops.subdivide_edges(bm, edges=near, cuts=1, use_grid_fill=True, smooth=0.0)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    faces = [f for f in bm.faces if f.calc_center_median().y < cy + .004 and all(v.co.z < line(v.co.y) + .06 for v in f.verts)]
    geom = set(faces) | {e for f in faces for e in f.edges} | {v for f in faces for v in f.verts}
    n = Vector((0, -slope, 1)).normalized()
    r = bmesh.ops.bisect_plane(bm, geom=list(geom), dist=1e-5, plane_co=(0, y0, z0), plane_no=n)
    cut = [e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge) and all(v.co.y < cy + .002 for v in e.verts)]
    bmesh.ops.split_edges(bm, edges=cut)
    bm.verts.ensure_lookup_table(); bm.normal_update()
    # Everything joined to the lower lip but not through the cut, in front of the hinge, moves with the jaw.
    low = {v for v in bm.verts if v.co.y < cy + .001 and all((f.calc_center_median() - Vector((0, y0, z0))).dot(n) < 0 for f in v.link_faces)}
    web = [f for f in bm.faces if f.calc_center_median().y < cy - .008 and any(v in low for v in f.verts) and any(v not in low for v in f.verts)]
    if web: print('WEBS', len(web), [tuple(round(x, 4) for x in f.calc_center_median()) + (round(f.calc_area() * 1e6, 2),) for f in web][:8])
    bmesh.ops.delete(bm, geom=web, context='FACES')
    shape_jaw(bm, low, line, S)
    lips = [[], []]
    for e in bm.edges:
        if e.is_boundary and all(abs((v.co - Vector((0, y0, z0))).dot(n)) < 2e-4 and v.co.y < cy + .003 for v in e.verts):
            lips[1 if all(v in low for v in e.verts) else 0].append(e)
    skin_vg = {g.index: g.name for g in o.vertex_groups}
    hv = o.vertex_groups['head'].index
    jv = o.vertex_groups.new(name='jaw').index; tv = o.vertex_groups.new(name='tongue').index
    hy, hz = S['hinge']
    for v in bm.verts:
        if v.co.y > hy + .01 or v.co.z > line(v.co.y) + .0005: continue
        if v.co.z < z0 - .05: continue
        w = 1.0 if v in low else smooth(hy + .006, cy, v.co.y) * smooth(line(v.co.y) + .001, line(v.co.y) - .012, v.co.z) * .8
        if w <= 0: continue
        for k in list(v[dv].keys()): v[dv][k] *= 1 - w
        v[dv][jv] = v[dv].get(jv, 0) + w
    # The inside: each lip rolls in to a dark cavity.
    cav = len(me.materials); me.materials.append(S['mats'][0])
    uv = bm.loops.layers.uv.active; inside = []
    for side, es in enumerate(lips):
        up = 1 if side == 0 else -1
        ring = {v for e in es for v in e.verts}
        prev = es; pv = {v: v for v in ring}
        for step, (inx, dz) in enumerate(((.86, .0015), (.62, .010 if side == 0 else .006), (.30, .013 if side == 0 else .0075))):
            nv = {}
            for v0 in ring:
                c = v0.co; back = (cy - c.y)
                q = bm.verts.new((c.x * inx, c.y + min(.010, back * .25) * (step + 1) * .6, c.z + up * dz * smooth(0, .03, back + .004)))
                for k, w in v0[dv].items(): q[dv][k] = w
                nv[v0] = q
            for e in es:
                a, b = e.verts; f0 = e.link_faces[0]
                try: f = bm.faces.new((pv[a], pv[b], nv[b], nv[a]))
                except ValueError: continue
                f.smooth = True
                if step == 0:      # the rolled edge is lip, as dark as the skin beside it
                    f.material_index = f0.material_index; at = {l.vert: l[uv].uv.copy() for l in f0.loops}
                    for l, v0 in zip(f.loops, (a, b, b, a)): l[uv].uv = at[v0]
                else: f.material_index = cav
                inside.append(f)
            pv = nv
        # close the middle
        pts = sorted(pv.values(), key=lambda v: v.co.y)
        L = sorted([v for v in pts if v.co.x >= 0], key=lambda v: v.co.y); R = sorted([v for v in pts if v.co.x < 0], key=lambda v: v.co.y)
        i = j = 0
        while i < len(L) - 1 or j < len(R) - 1:
            if j >= len(R) - 1 or (i < len(L) - 1 and L[i + 1].co.y <= R[j + 1].co.y): tri = (L[i], L[i + 1], R[j]); i += 1
            else: tri = (L[i], R[j + 1], R[j]); j += 1
            try: f = bm.faces.new(tri); f.material_index = cav; f.smooth = True; inside.append(f)
            except ValueError: pass
    inner = inside
    bmesh.ops.recalc_face_normals(bm, faces=inner)
    mid = Vector((0, (y0 + cy) / 2, line((y0 + cy) / 2)))
    if sum((f.normal.dot(mid - f.calc_center_median())) * f.calc_area() for f in inner) < 0: bmesh.ops.reverse_faces(bm, faces=inner)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.to_mesh(me); bm.free()
    return line

def teeth_and_tongue(o, S, line):
    """Separate little meshes joined on: they ride on the head and the jaw."""
    y0, cy = S['front_y'], S['corner_y']; wid = S['half_width']; k = S.get('tooth', 1.0)
    bm = bmesh.new(); tags = []
    def cone(c, h, r, up, bone, lean=0.0, flat=1.0):
        q = Matrix.Translation(c) @ Matrix.Rotation(lean, 4, 'X')
        vs = []
        for ring, (t, w) in enumerate(((0, 1), (.45, .8), (.8, .42))):
            vs.append([bm.verts.new(q @ Vector((math.cos(a) * r * w * flat, math.sin(a) * r * w + (t * t * h * .22), up * t * h))) for a in [i * math.tau / 7 for i in range(7)]])
        tip = bm.verts.new(q @ Vector((0, h * .24, up * h)))
        fs = []
        for a, b in zip(vs, vs[1:]):
            for i in range(7): fs.append(bm.faces.new((a[i], a[(i + 1) % 7], b[(i + 1) % 7], b[i])))
        for i in range(7): fs.append(bm.faces.new((vs[-1][i], vs[-1][(i + 1) % 7], tip)))
        for f in fs: f.smooth = True; f.material_index = 0
        for v in sum(vs, []) + [tip]: tags.append((v, bone))
    # width of the tooth row: narrow at the front, wider to the back
    W = lambda y: wid * (.42 + .58 * smooth(y0, cy, y)) * .80
    for sx in (1, -1):
        for i in range(3):   # incisors
            cone(Vector((sx * wid * (.07 + .15 * i), y0 + .006 + i * i * .0010, line(y0) + .0015)), .0055 * k, .0021 * k, -1, 'head')
            cone(Vector((sx * wid * (.05 + .11 * i), y0 + .0125 + i * i * .0010, line(y0) - .0025)), .0050 * k, .0019 * k, 1, 'jaw')
        cone(Vector((sx * W(y0 + .018), y0 + .020, line(y0 + .020) + .002)), .0165 * k, .0038 * k, -1, 'head')
        cone(Vector((sx * W(y0 + .010) * .80, y0 + .0155, line(y0 + .015) - .003)), .0145 * k, .0034 * k, 1, 'jaw')
        n = 5
        for i in range(n):   # premolars and the carnassials, bigger to the back
            t = i / (n - 1); y = y0 + .031 + t * (cy - y0 - .043); s = .55 + .45 * t
            cone(Vector((sx * W(y), y, line(y) + .0025)), .0085 * k * s, .0040 * k * s, -1, 'head', flat=.6)
            cone(Vector((sx * W(y) * .80, y - .002, line(y) - .003)), .0075 * k * s, .0038 * k * s, 1, 'jaw', flat=.6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    # gums: a rounded ridge the teeth stand in, top and bottom
    gum = []
    for bone, up, k0, ins in (('head', 1, 1.0, .004), ('jaw', -1, .78, .0110)):
        arch = [Vector((W(y0 + .012 + q * (cy - y0 - .020)) * k0, y0 + ins + .004 + q * (cy - y0 - .020 - ins), 0)) for q in [i / 9 for i in range(10)]]
        front = [Vector((arch[0].x * f, y0 + ins + .004 * f * f, 0)) for f in (0, .35, .7)]
        path = front + arch[0:]; path = [Vector((-p.x, p.y, 0)) for p in reversed(path[1:])] + path; prev = None
        for i, p in enumerate(path):
            a, b = path[max(0, i - 1)], path[min(len(path) - 1, i + 1)]; d = (b - a).normalized(); nrm = Vector((-d.y, d.x, 0))
            z = line(p.y) + up * .0035; ring = []
            deep = .013 if up > 0 else .0015
            for u, h in ((-.0042, deep), (-.0040, .002), (-.0018, -.0012), (.0018, -.0012), (.0040, .002), (.0042, deep)):
                v = bm.verts.new((p.x + nrm.x * u, p.y + nrm.y * u, z + up * h)); ring.append(v); tags.append((v, bone))
            if prev: gum += [bm.faces.new((prev[j], prev[j + 1], ring[j + 1], ring[j])) for j in range(5)]
            prev = ring
    for f in gum: f.smooth = True; f.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=gum)
    # the back of the throat, stretching as the jaw drops
    prev = None; wall = []
    for j in range(7):
        a = -1 + j / 3; y = cy + .010 - .014 * abs(a) ** 3; col = []
        for bone, z in (('head', .016), ('head', .004), ('jaw', -.004), ('jaw', -.014)):
            v = bm.verts.new((wid * 1.12 * a, y, line(cy) + z)); col.append(v); tags.append((v, bone))
        if prev: wall += [bm.faces.new((prev[i], col[i], col[i + 1], prev[i + 1])) for i in range(3)]
        prev = col
    for f in wall:
        f.smooth = True; f.material_index = 2; f.normal_update()
        if f.normal.y > 0: f.normal_flip()
    # tongue: a cupped strip, thin at the tip
    rows = 9; prev = None; tf = []
    for r in range(rows):
        t = r / (rows - 1); y = cy + .004 + (y0 + .016 - cy) * t; hw = wid * (.60 - .16 * t) * (1 if t < .85 else .72); z = line(y) - .0035 + .0035 * math.sin(t * math.pi)
        top = [bm.verts.new((hw * a, y + (abs(a) * .004 if t > .9 else 0), z + (.0022 * a * a) - .0008 * (1 - abs(a)))) for a in (-1, -.5, 0, .5, 1)]
        bot = [bm.verts.new((hw * a * .85, y + .001, z - .0040 * (1 - .5 * t))) for a in (1, 0, -1)]
        ring = top + bot
        for v in ring: tags.append((v, 'tongue' if t > .3 else 'jaw'))
        if prev:
            for i in range(len(ring)): f = bm.faces.new((prev[i], prev[(i + 1) % len(ring)], ring[(i + 1) % len(ring)], ring[i])); tf.append(f)
        prev = ring
    tf.append(bm.faces.new(prev))
    for f in tf: f.smooth = True; f.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=tf)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.verts.index_update(); idx = [(v.index, b) for v, b in tags]
    me = bpy.data.meshes.new('mouth'); bm.to_mesh(me); bm.free()
    me.uv_layers.new(name=o.data.uv_layers[0].name)
    for m in S['mats'][1:] + S['mats'][:1]: me.materials.append(m)
    t = bpy.data.objects.new('mouth', me); bpy.context.scene.collection.objects.link(t)
    for b in ('head', 'jaw', 'tongue'): t.vertex_groups.new(name=b)
    for i, b in idx: t.vertex_groups[b].add([i], 1, 'REPLACE')
    return t

def join(o, others):
    for x in bpy.context.selected_objects: x.select_set(False)
    for x in others: x.select_set(True)
    o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.join()

def skeleton(src, S):
    """A clean copy of the deform bones, with a root, a jaw and a tongue."""
    arm = bpy.data.armatures.new('Dog'); o = bpy.data.objects.new('Dog', arm); bpy.context.scene.collection.objects.link(o)
    for x in bpy.context.selected_objects: x.select_set(False)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.edit_bones; r = eb.new('root'); r.head = (0, 0, 0); r.tail = (0, -.12, 0); r.use_deform = False
    for b in src.data.bones:
        if b.name not in NAMES: continue
        n = eb.new(NAMES[b.name]); n.head = b.head_local; n.tail = b.tail_local; n.use_connect = False
        n.align_roll(Vector((1, 0, 0)))
        n.parent = eb[NAMES[b.parent.name]] if b.parent and b.parent.name in NAMES else r
    hy, hz = S['hinge']; j = eb.new('jaw'); j.head = (0, hy, hz); j.tail = (0, S['front_y'] + .01, S['line_z'] - .004); j.parent = eb['head']; j.align_roll(Vector((1, 0, 0)))
    t = eb.new('tongue'); ty = S['corner_y'] + (S['front_y'] - S['corner_y']) * .3; tz = S['line_z'] + (ty - S['line_y']) * S['slope'] - .003
    t.head = (0, ty, tz); t.tail = (0, S['front_y'] + .016, S['line_z'] - .003); t.parent = j; t.align_roll(Vector((1, 0, 0)))
    bpy.ops.object.mode_set(mode='OBJECT')
    return o
