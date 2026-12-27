"""Blender: a collar and a harness cut to fit a breed, as separate pieces on the same skeleton. The collar's leather: a roller buckle
with its pin and keeper, a tapered end with eyeleted holes, rivets, D rings held in their own tabs, a tag on a split ring. The rings
and the tag have bones of their own, so the game can let them swing. The harness is webbing with a woven face and rounded edges, a
padded back plate with piping, a chest plate, sliders to adjust it, a side clip and a grab handle."""
import bpy, bmesh, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
STRAP, METAL, PAD, TRIM = 0, 1, 2, 3
WEB = .10            # metres of webbing to one repeat of its picture

def fit(tree, c, n, up, half, seg=60, off=.005):
    """A closed strap round the body at c, square to n. Each edge follows the coat; smoothed so it lies like webbing."""
    n = n.normalized(); side = n.cross(up).normalized(); up = side.cross(n).normalized(); rows = []
    for w in (-half, 0, half):
        o = c + n * w; r = []
        for i in range(seg):
            a = math.tau * i / seg; d = side * math.sin(a) + up * math.cos(a); h = tree.ray_cast(o, d, .4)
            r.append(h[3] if h[0] else None)
        known = [x for x in r if x]; med = sorted(known)[len(known) // 2]; r = [min(x, med * 1.6) if x else med for x in r]
        for _ in range(4): r = [max(r[i], .25 * r[i - 1] + .5 * r[i] + .25 * r[(i + 1) % seg]) * .5 + (.25 * r[i - 1] + .5 * r[i] + .25 * r[(i + 1) % seg]) * .5 for i in range(seg)]
        rows.append([(o, side * math.sin(math.tau * i / seg) + up * math.cos(math.tau * i / seg), r[i] + off) for i in range(seg)])
    return rows


SECTION = [(-1, .30), (-.97, .74), (-.90, 1), (-.45, 1), (0, 1), (.45, 1), (.90, 1), (.97, .74), (1, .30), (.97, 0), (0, 0), (-.97, 0)]   # across a strap: rounded edges

def strip(bm, at, n, th, mat, closed=False, run=None, sect=SECTION):
    """A strap: at(i, w) gives the point under it and the way out, i along, w -1..1 across."""
    uv = bm.loops.layers.uv.verify(); g = []; d = [0]; m = len(sect)
    for i in range(n):
        g.append([bm.verts.new(p + o * (h * th)) for (w, h) in sect for p, o in [at(i, w)]])
        if i: d.append(d[-1] + (at(i, 0)[0] - at(i - 1, 0)[0]).length)
    total = d[-1] + ((at(0, 0)[0] - at(n - 1, 0)[0]).length if closed else 0); fit_ = max(1, round(total / WEB)) / total if closed else 1 / WEB
    for i in range(n if closed else n - 1):
        k = (i + 1) % n; u0, u1 = d[i] * fit_, (d[k] if k else total) * fit_
        for j in range(m):
            q = (j + 1) % m; f = bm.faces.new((g[i][j], g[i][q], g[k][q], g[k][j])); f.material_index = mat; f.smooth = j < 8; v0, v1 = (sect[j][0] + 1) / 2, (sect[q][0] + 1) / 2
            for l, c in zip(f.loops, ((u0, v0), (u0, v1), (u1, v1), (u1, v0))): l[uv].uv = c
    if not closed:
        for r in (g[0], g[-1]): f = bm.faces.new(r); f.material_index = mat

def band(bm, rows, th=.0030, mat=STRAP):
    n = len(rows[0])
    def at(i, w):
        a, b, c = (rows[j][i][0] + rows[j][i][1] * rows[j][i][2] for j in range(3)); p = b + (c - a) * (w / 2) + (a + c - b * 2) * (w * w / 2); return p, rows[1][i][1]
    strip(bm, at, n, th, mat, True); return at

def ribbon(bm, pts, nrm, half, th=.003, mat=STRAP):
    def at(i, w): t = (pts[min(i + 1, len(pts) - 1)] - pts[max(0, i - 1)]).normalized(); return pts[i] + nrm[i].cross(t).normalized() * (half * w), nrm[i]
    strip(bm, at, len(pts), th, mat); return at

def wire(bm, pts, r, mat=METAL, closed=True, m=8, flat=1):
    """Round bar bent along the points."""
    n = len(pts); g = []; up = None; uv = bm.loops.layers.uv.verify()
    for i in range(n):
        t = ((pts[(i + 1) % n] if closed or i < n - 1 else pts[i]) - (pts[i - 1] if closed or i else pts[i])).normalized()
        up = t.orthogonal().normalized() if up is None else (up - t * up.dot(t)).normalized(); s = t.cross(up)
        g.append([bm.verts.new(pts[i] + up * (r * math.cos(a)) + s * (r * flat * math.sin(a))) for a in [math.tau * j / m for j in range(m)]])
    for i in range(n if closed else n - 1):
        a, b = g[i], g[(i + 1) % n]; off = 0
        if closed and i == n - 1: off = min(range(m), key=lambda o: sum((a[j].co - b[(j + o) % m].co).length for j in range(m)))
        for j in range(m): f = bm.faces.new((a[j], a[(j + 1) % m], b[(j + 1 + off) % m], b[(j + off) % m])); f.material_index = mat; f.smooth = True
    if not closed: bm.faces.new(g[0][::-1]).material_index = mat; bm.faces.new(g[-1]).material_index = mat

def arc(c, x, y, r, a0, a1, n): return [c + x * (r * math.cos(a)) + y * (r * math.sin(a)) for a in [a0 + (a1 - a0) * i / (n - 1) for i in range(n)]]
def dring(bm, c, bar, out, w, r):
    """A D: its straight side along 'bar' at c, its bow standing 'out'."""
    pts = [c + bar * (w * (i / 4 - .5)) for i in range(5)]; pts += [c + bar * (w * .5) + out * (w * .12)] + arc(c + out * (w * .30), bar, out, w * .56, 0, math.pi, 13) + [c - bar * (w * .5) + out * (w * .12)]; wire(bm, pts, r, m=10); return c + out * (w * .86)
def rounded(c, x, y, a, b, r, n=4): return [p for q, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))) for p in arc(c + x * (sx * (a - r)) + y * (sy * (b - r)), x, y, r, math.pi / 2 * q, math.pi / 2 * (q + 1), n)]

def slab(bm, c, x, y, z, a, b, h, r, mat, bev=.25):
    """A flat piece with rounded corners and softened edges: tags, clips."""
    prof = [(1 - bev * .5, -1), (1, -.55), (1, .55), (1 - bev * .5, 1)]; rings = []
    for k, zz in prof: rings.append([bm.verts.new(p + z * (h * zz)) for p in rounded(c, x, y, a * k, b * k, r * k, 5)])
    n = len(rings[0])
    for i in range(3):
        for j in range(n): f = bm.faces.new((rings[i][j], rings[i][(j + 1) % n], rings[i + 1][(j + 1) % n], rings[i + 1][j])); f.material_index = mat; f.smooth = True
    for r_ in (rings[0][::-1], rings[-1]): bm.faces.new(r_).material_index = mat

def slider(bm, p, along, across, out, half, mat=METAL):
    wire(bm, rounded(p + out * .0030, across, along, half + .0045, .0105, .003), .0017, mat, m=8, flat=1); wire(bm, [p + out * .0044 + across * (half + .003) * s for s in (-1, 0, 1)], .0017, mat, False)

def buckle(bm, p, along, across, out, half):
    """A roller buckle: frame, roller, pin; and the keeper that holds the end down."""
    o = out * .0036; wire(bm, rounded(p + o, across, along, half + .0055, .0135, .0045), .0021, METAL, m=10)
    wire(bm, [p + o + along * .0125 + across * (half * .82) * s for s in (-1, -.5, 0, .5, 1)], .0029, METAL, False, 10)               # the roller
    wire(bm, [p + o * .9 - along * .0105 + across * (half + .004) * s for s in (-1, 0, 1)], .0018, METAL, False)
    wire(bm, [p + o * (1 + .55 * math.sin(math.pi * t)) + along * (-.0105 + .0255 * t) + out * .0022 for t in [i / 6 for i in range(7)]], .0015, METAL, False)
    q = p - along * .026; k = rounded(q + out * .0016, across, out, half + .0016, .0048, .0024, 5); m = sum(k, Vector()) / len(k); k.append(k[0].copy())
    ribbon(bm, k, [((p_ - q - out * .0016).normalized()) for p_ in k], .0042, .0014)

def tab(bm, at, i, n, th, half_n=3):
    """The bit of webbing sewn down over a ring's bar."""
    def a2(j, w): p, o = at((i - half_n + j) % n, w * .80); return p + o * (th * .9 + .0032 * math.exp(-((j - half_n) / 1.1) ** 2)), o
    strip(bm, a2, half_n * 2 + 1, .0018, STRAP)

def disc(bm, c, x, y, r, mat, n=12):
    f = bm.faces.new([bm.verts.new(c + x * (r * math.cos(a)) + y * (r * math.sin(a))) for a in [math.tau * i / n for i in range(n)]]); f.material_index = mat
def eyelet(bm, p, x, y, o, r=.0023):
    """A punched hole with a pressed metal rim."""
    disc(bm, p + o * .0003, x, y, r, TRIM); wire(bm, arc(p + o * .0004, x, y, r * 1.18, 0, math.tau * 13 / 14, 14), r * .30, METAL, m=6)
def rivet(bm, p, x, y, o, r=.0030):
    """A domed cap."""
    g = [[bm.verts.new(p + (x * math.cos(a) + y * math.sin(a)) * (r * c) + o * (r * s)) for a in [math.tau * i / 12 for i in range(12)]] for c, s in ((1, 0), (.96, .22), (.74, .44), (.38, .56))]
    for a, b in zip(g, g[1:]):
        for i in range(12): f = bm.faces.new((a[i], a[(i + 1) % 12], b[(i + 1) % 12], b[i])); f.material_index = METAL; f.smooth = True
    f = bm.faces.new(g[-1]); f.material_index = METAL; f.smooth = True

def bone(sk, n, a, b, z, parent):
    """A bone for something that swings: a its hinge, b its far end, z the way its pin lies."""
    for x in bpy.context.selected_objects: x.select_set(False)
    bpy.context.view_layer.objects.active = sk; sk.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); e = sk.data.edit_bones.new(n); e.head = a; e.tail = b; e.align_roll(z); e.parent = sk.data.edit_bones[parent]; bpy.ops.object.mode_set(mode='OBJECT')

def finish(bm, name, body, mats, bones=None, swings=(), held=None):
    uv = bm.loops.layers.uv.verify(); own = bm.faces.layers.int.get('own') or bm.faces.layers.int.new('own'); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.normal_update()
    # facing outward, piece by piece; and which bits are one stiff piece
    left = set(bm.faces); stiff = []
    while left:
        f0 = left.pop(); isl, q = [f0], [f0]
        while q:
            for e in q.pop().edges:
                for g in e.link_faces:
                    if g in left: left.remove(g); isl.append(g); q.append(g)
        bmesh.ops.recalc_face_normals(bm, faces=isl)
        if sum(f.calc_center_median().dot(f.normal) * f.calc_area() for f in isl) - sum((f.normal * f.calc_area() for f in isl), Vector()).dot(isl[0].verts[0].co) < 0: bmesh.ops.reverse_faces(bm, faces=isl)
        if all(f.material_index in (METAL, TRIM) for f in isl): stiff.append((isl[0][own], {v for f in isl for v in f.verts}))
    bm.verts.index_update(); stiff = [(k, [v.index for v in s]) for k, s in stiff]
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); me.uv_layers[0].name = 'UVMap'
    for m in mats: me.materials.append(m)
    names = {g.index: g.name for g in body.vertex_groups}; kd = KDTree(len(body.data.vertices))
    for v in body.data.vertices: kd.insert(v.co, v.index)
    kd.balance(); add = {}
    def weigh(c):
        w = {}
        # The nearest skin that moves with one of these bones: round the front legs that can be a little way off.
        for near in (6, 24, 96, 400):
            for _, i, _d in kd.find_n(c, near):
                for g in body.data.vertices[i].groups:
                    n = names[g.group]
                    if n in ('jaw', 'tongue') or bones and n not in bones: continue
                    w[n] = w.get(n, 0) + g.weight
            if sum(w.values()) > .5: break
        t = sum(w.values()) or 1; return {n: x / t for n, x in w.items()}
    # What's fixed to the leather goes as the leather under it does, not as the skin nearest itself might: a tag was left hanging in the air.
    hard = {i for _, s in stiff for i in s}; soft = [v.index for v in me.vertices if v.index not in hard]; own_ = {i: weigh(me.vertices[i].co) for i in soft}; near = KDTree(len(soft))
    for i in soft: near.insert(me.vertices[i].co, i)
    near.balance()
    def leather(c):
        w = {}; l = near.find_n(c, 8)
        for _, i, d in l:
            for n, x in own_[i].items(): w[n] = w.get(n, 0) + x / (d + .002)
        t = sum(w.values()) or 1; return {n: x / t for n, x in w.items()}
    whole = {}
    for k, s in stiff:
        w = leather(sum((me.vertices[i].co for i in s), Vector()) / len(s)) if not k else {swings[k - 1][0]: 1.0}
        for i in s: whole[i] = w
    for n, at in swings:                                                # what each hinge is fixed to
        w = sorted(leather(at).items(), key=lambda q: -q[1])[:4]; t = sum(x for _, x in w); held[n] = {a: round(x / t, 4) for a, x in w}
    for v in me.vertices:
        for n, x in (whole.get(v.index) or own_[v.index]).items(): add.setdefault(n, []).append((v.index, x))
    for n, l in add.items():
        g = o.vertex_groups.new(name=n)
        for i, x in l: g.add([i], x, 'REPLACE')
    return o

def under(body, collar, k):
    """The skin under the collar and just either side goes with the collar: an open jaw or a lifted head can't push the throat out through it.
    The lining of its mouth goes with the skin over it, or it shows through under the chin."""
    band = collar.data.materials.find('Leather'); vs = sorted({v for p in collar.data.polygons if p.material_index == band for v in p.vertices}); tree = KDTree(len(vs))
    for i in vs: tree.insert(collar.data.vertices[i].co, i)
    tree.balance(); cn = {g.index: g.name for g in collar.vertex_groups}; bn = {g.index: g.name for g in body.vertex_groups}; ci = {body.data.materials.find(m) for m in ('Coat', 'Mouth', 'Tongue')}; n = 0
    for i in {v for p in body.data.polygons if p.material_index in ci for v in p.vertices}:
        v = body.data.vertices[i]; near = tree.find_n(v.co, 6); d = near[0][2]; f = max(0, min(1, (.052 * k - d) / (.030 * k))); f = f * f * (3 - 2 * f)
        if f <= 0 or any(bn[g.group][:3] == 'ear' and g.weight > .02 for g in v.groups): continue
        w = {bn[g.group]: g.weight * (1 - f) for g in v.groups}; s = sum(1 / (q[2] + .002) for q in near)
        for _, j, e in near:
            for g in collar.data.vertices[j].groups: w[cn[g.group]] = w.get(cn[g.group], 0) + f * g.weight / (e + .002) / s
        for g in list(v.groups): body.vertex_groups[g.group].remove([i])
        for b, x in w.items():
            if x > .004: (body.vertex_groups.get(b) or body.vertex_groups.new(name=b)).add([i], x, 'REPLACE')
        n += 1
    print('UNDER', n)

def make(body, sk, S, D, fur=(0, 0)):
    """fur: how thick the coat stands on the neck and on the body, metres; the straps bed into it."""
    B = sk.data.bones; h = lambda n: B[n].head_local.copy(); K = B['pelvis'].head_local.z / .466; s_ = max(.82, min(1.15, K))
    ci = body.data.materials.find('Coat'); tree = BVHTree.FromPolygons([v.co for v in body.data.vertices], [tuple(p.vertices) for p in body.data.polygons if p.material_index == ci])
    mats = [D.new_mat('Strap', (.05, .05, .055), .55), D.new_mat('Metal', (.62, .60, .56), .28), D.new_mat('Pad', (.03, .03, .032), .8), D.new_mat('Trim', (.02, .02, .02), .4)]; swing = {}
    def begin(bm): return len(bm.faces)
    def owned(bm, n0, k):
        l = bm.faces.layers.int.get('own') or bm.faces.layers.int.new('own'); bm.faces.ensure_lookup_table()
        for f in bm.faces[n0:]: f[l] = k
    mats.append(D.new_mat('Leather', (.12, .06, .03), .5)); mats[1].node_tree.nodes['Principled BSDF'].inputs['Metallic'].default_value = 1
    # Collar: half way up the neck, square to it.
    n1, hd = h('neck1'), h('head'); ax = (hd - n1).normalized(); c = n1.lerp(hd, S.get('collar', .52)); c.x = 0; half = .0155 * s_; N = 60
    bm = bmesh.new(); rows = fit(tree, c, ax, Vector((0, 1, 1)), half, off=.0030 + fur[0] * .8); at = band(bm, rows, .0038)
    def spot(at, i, lift=0): p, o = at(i % N, 0); a = (at((i + 1) % N, 0)[0] - at((i - 1) % N, 0)[0]).normalized(); w = (at(i % N, 1)[0] - at(i % N, -1)[0]).normalized(); return p + o * lift, a, w, o
    p, a, w, o = spot(at, 0, .0056); n0 = begin(bm); ring = dring(bm, p, w, o, .026 * s_, .0021); owned(bm, n0, 1); hinge = p.copy(); bone(sk, 'ring', p, ring, w, 'neck1'); tab(bm, at, 0, N, .0038)      # the ring the lead clips to: on top
    for i in (4, N - 4): q, a, w, o = spot(at, i, .0037); rivet(bm, q, a, w, o)
    p, a, w, o = spot(at, 15); buckle(bm, p + o * .0032, a, w, o, half); q, a, w, o = spot(at, 11, .0037); rivet(bm, q + w * half * .45, a, w, o, .0025); rivet(bm, q - w * half * .45, a, w, o, .0025)
    END = 13                                                                                                                              # its loose end over the top, tapered, with the holes in it
    def over(j, w_): p, o = at((17 + j) % N, w_ * .94 * (1 if j < END - 3 else (.96, .80, .42)[j - END + 3])); return p + o * (.0033 * (1 if j < END - 4 else .92)), o
    strip(bm, over, END, .0030, STRAP)
    for j in (2, 5, 8): q, a, w, o = spot(at, 17 + j, .0033 + .0030); eyelet(bm, q, a, w, o)
    q, a, w, o = spot(at, 17 + END + 2, .0038); eyelet(bm, q, a, w, o)
    p, a, w, o = spot(at, N // 2, .0056); low = dring(bm, p, w, o, .018 * s_, .0015); tab(bm, at, N // 2, N, .0038, 2)
    dn = Vector((0, -.12, -1)).normalized(); n0 = begin(bm); wire(bm, arc(low + dn * .0035, a, dn, .0062, 0, math.tau * 15 / 16, 16), .0009, m=6); t = low + dn * .0235; slab(bm, t, a, dn, a.cross(dn).normalized(), .0135, .0135, .0009, .0134, METAL); owned(bm, n0, 2)
    bone(sk, 'tag', low, low + dn * .035, a, 'neck1')
    collar = finish(bm, body.name + '_collar', body, [mats[4]] + mats[1:4], ('neck1', 'neck2', 'head', 'chest'), (('ring', hinge), ('tag', low)), swing); mats.pop()
    # Harness: round the chest behind the front legs, round the base of the neck, joined along the back and the breastbone.
    ch, el = h('chest'), h('forearm_L'); gy = el.y + .075 * K; lift = .0035 + fur[1] * .8
    bm = bmesh.new(); mid = lambda y: (lambda a, b: (a[0].z + b[0].z) / 2)(tree.ray_cast(Vector((0, y, 2)), Vector((0, 0, -1))), tree.ray_cast(Vector((0, y, .12 * K)), Vector((0, 0, 1))))
    hw = .0170 * s_; girth = fit(tree, Vector((0, gy, mid(gy))), Vector((0, -1, 0)), Vector((0, 0, 1)), hw, off=lift); ga = band(bm, girth, .0036)
    nc = n1 + (ch - n1) * .10; nc.x = 0; neck = fit(tree, nc, Vector((0, -.80, .60)), Vector((0, .6, .8)), hw, off=lift); na = band(bm, neck, .0036)
    # the back plate: padded, wider at the shoulders, following the back
    y0, y1 = na(0, 0)[0].y, ga(0, 0)[0].y; nu, nv = 19, 17; top = {}; cz = mid((y0 + y1) / 2)
    def yat(at, a_): return min((at(i, 0)[0] for i in list(range(16)) + list(range(N - 15, N))), key=lambda p: abs(math.atan2(p.x, p.z - cz) - a_)).y
    fr = [[yat(at, math.radians(30) * (j / 8 - 1)) for j in range(17)] for at in (na, ga)]
    for q in fr:
        for _ in range(4): q[1:-1] = [(q[j - 1] + q[j] * 2 + q[j + 1]) / 4 for j in range(1, 16)]
    for i in range(nu):
        for j in range(nv):
            # a rectangle with well rounded corners, from the neck strap to the girth, over the top of both
            u, v = i / (nu - 1) * 2 - 1, j / (nv - 1) * 2 - 1; u, v = u * math.sqrt(1 - .30 * v ** 4), v * math.sqrt(1 - .30 * u ** 4)
            a_ = math.radians(28) * v; jj = (v + 1) * 8; j0 = min(15, int(jj)); f0, f1 = (q[j0] + (q[j0 + 1] - q[j0]) * (jj - j0) for q in fr)
            y = (f0 + f1) / 2 + (f1 - f0) / 2 * u * 1.10; d = Vector((math.sin(a_), 0, math.cos(a_))); q = tree.ray_cast(Vector((0, y, cz)), d); top[i, j] = [(q[0] if q[0] else Vector((0, y, cz)) + d * .1), d]
    for _ in range(3):
        old = {k: v[0].copy() for k, v in top.items()}
        for (i, j), v in top.items():
            nb = [old[k] for k in ((i - 1, j), (i + 1, j), (i, j - 1), (i, j + 1)) if k in old]
            if len(nb) == 4: v[0] = old[i, j] * .5 + sum(nb, Vector()) * .125
    uv = bm.loops.layers.uv.verify(); up, lo = {}, {}
    for (i, j), (q, d) in top.items():
        e = min(i, nu - 1 - i) / 2; f = min(j, nv - 1 - j) / 2; puff = min(1, e, f) if e and f else 0; seam = .55 if j in (5, 11) else 1
        up[i, j] = bm.verts.new(q + d * (lift + .0052 + .0050 * puff ** .5 * seam)); lo[i, j] = bm.verts.new(q + d * (lift + .0012))
    for i in range(nu - 1):
        for j in range(nv - 1):
            for g in (up, lo):
                f = bm.faces.new((g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1])); f.material_index = PAD; f.smooth = True
                for l, (a_, b_) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[uv].uv = (a_ / (nu - 1) * (y1 - y0) / .06, b_ / (nv - 1) * 2)
    rim = [(i, 0) for i in range(nu)] + [(nu - 1, j) for j in range(1, nv)] + [(i, nv - 1) for i in range(nu - 2, -1, -1)] + [(0, j) for j in range(nv - 2, 0, -1)]
    for a_, b_ in zip(rim, rim[1:] + rim[:1]): bm.faces.new((up[a_], up[b_], lo[b_], lo[a_])).material_index = PAD
    wire(bm, [up[k].co.copy() for k in rim], .0021, STRAP, True, 6)                                                                           # piping
    P = lambda i, j: (up[i, j].co.copy(), top[i, j][1])
    spine = [P(i, nv // 2) for i in range(nu)]
    # the grab handle over it, and the ring behind
    a_, b_ = spine[4], spine[nu - 6]; H = [(a_[0].lerp(b_[0], t) + Vector((0, 0, .026 * s_ * math.sin(math.pi * t) ** 1.15)), t) for t in [i / 14 for i in range(15)]]; hp = [q for q, _ in H]; hn = []
    for i in range(15): t = (hp[min(14, i + 1)] - hp[max(0, i - 1)]).normalized(); hn.append(Vector((1, 0, 0)).cross(t).normalized() * (1 if Vector((1, 0, 0)).cross(t).z > 0 else -1))
    ribbon(bm, hp, hn, .0105 * s_, .0050)
    for q, d in (a_, b_): slab(bm, q + d * .0012, Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)), .0125 * s_, .009, .0012, .0012, STRAP)
    q, d = spine[-2]; ribbon(bm, [spine[i][0] + spine[i][1] * .0012 for i in (nu - 5, nu - 4, nu - 3, nu - 2, nu - 1)], [spine[i][1] for i in range(nu - 5, nu)], .0125 * s_, .0026); n0 = begin(bm); hold = q + d * .0050; back = dring(bm, hold, Vector((1, 0, 0)), (d + Vector((0, .35, 0))).normalized(), .028 * s_, .0024); owned(bm, n0, 1); bone(sk, 'hring', hold, back, Vector((1, 0, 0)), 'chest')
    # the chest plate, from the neck strap down between the legs to the girth
    a0, b0 = na(N // 2, 0), ga(N // 2, 0); pts, nr = [], []; dr = Vector((0, .5, .8)).normalized()
    for i in range(15):
        q = a0[0].lerp(b0[0], i / 14); hit = tree.ray_cast(q - dr * .15, dr)
        if hit[0]: pts.append(hit[0] - dr * (lift + .001)); nr.append(-dr)
    for _ in range(4): pts = [pts[0]] + [(pts[i - 1] + pts[i] * 2 + pts[i + 1]) / 4 for i in range(1, len(pts) - 1)] + [pts[-1]]
    ribbon(bm, pts, nr, .021 * s_, .0060, PAD); ribbon(bm, [q + n_ * .0052 for q, n_ in zip(pts, nr)], nr, .011 * s_, .0022)
    q, n_ = pts[2], nr[2]; dring(bm, q + n_ * .0085, Vector((1, 0, 0)), (n_ + Vector((0, -.3, -.5))).normalized(), .022 * s_, .0019)
    for at_, i in ((ga, 13), (ga, N - 13), (na, 13), (na, N - 13)): p, a, w, o = spot(at_, i); slider(bm, p, a, w, o, hw)
    for i in (20, N - 20):                                                                                                                   # side clips
        p, a, w, o = spot(ga, i, .0052); slab(bm, p, a, w, o, .0200, hw * .98, .0042, .005, TRIM); slab(bm, p + a * .0215, a, w, o, .0060, hw * 1.08, .0036, .002, TRIM)
    harness = finish(bm, body.name + '_harness', body, mats, ('spine2', 'chest', 'neck1', 'spine1'), (('hring', hold),), swing)
    return collar, harness, dict(collarRing=ring, harnessRing=back, swing=swing)
