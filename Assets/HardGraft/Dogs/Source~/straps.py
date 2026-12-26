"""Blender: a collar and a harness cut to fit a breed, as separate pieces on the same skeleton."""
import bpy, bmesh, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

def fit(tree, c, n, up, half, seg=44, off=.005):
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

def loop(bm, rows, thick=.0028, mat=0):
    seg = len(rows[0]); ring = []
    for i in range(seg):
        ins = [bm.verts.new(o + d * r) for o, d, r in (rows[0][i], rows[1][i], rows[2][i])]
        out = [bm.verts.new(o + d * (r + thick)) for o, d, r in (rows[2][i], rows[1][i], rows[0][i])]
        ring.append(ins + out)
    for i in range(seg):
        a, b = ring[i], ring[(i + 1) % seg]
        for j in range(6): f = bm.faces.new((a[j], a[(j + 1) % 6], b[(j + 1) % 6], b[j])); f.material_index = mat; f.smooth = j in (3, 4)

def ribbon(bm, pts, nrm, half, thick=.0028, mat=0):
    prev = None
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(0, i - 1)]).normalized(); s = t.cross(nrm[i]).normalized()
        q = [bm.verts.new(p + s * w + nrm[i] * h) for w, h in ((-half, 0), (half, 0), (half, thick), (-half, thick))]
        if prev:
            for j in range(4): f = bm.faces.new((prev[j], prev[(j + 1) % 4], q[(j + 1) % 4], q[j])); f.material_index = mat; f.smooth = True
        else: bm.faces.new(q[::-1])
        prev = q
    bm.faces.new(prev)

def torus(bm, c, axis, R, r, mat, n=18, m=7):
    axis = axis.normalized(); u = axis.orthogonal().normalized(); v = axis.cross(u); g = []
    for i in range(n):
        a = math.tau * i / n; d = u * math.cos(a) + v * math.sin(a)
        g.append([bm.verts.new(c + d * (R + r * math.cos(b)) + axis * r * math.sin(b)) for b in [math.tau * j / m for j in range(m)]])
    for i in range(n):
        for j in range(m): f = bm.faces.new((g[i][j], g[(i + 1) % n][j], g[(i + 1) % n][(j + 1) % m], g[i][(j + 1) % m])); f.material_index = mat; f.smooth = True

def box(bm, c, x, y, z, mat):
    vs = [bm.verts.new(c + x * a + y * b + z * d) for a in (-1, 1) for b in (-1, 1) for d in (-1, 1)]
    for q in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)): bm.faces.new([vs[i] for i in q]).material_index = mat

def finish(bm, name, body, mats, bones=None):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bmesh.ops.triangulate(bm, faces=bm.faces[:])
    uv = bm.loops.layers.uv.new('UVMap')
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x * 8 + l.vert.co.z * 8, l.vert.co.y * 8)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    for m in mats: me.materials.append(m)
    names = {g.index: g.name for g in body.vertex_groups}
    kd = KDTree(len(body.data.vertices))
    for v in body.data.vertices: kd.insert(v.co, v.index)
    kd.balance(); add = {}
    for v in me.vertices:
        w = {}
        # The nearest skin that moves with one of these bones: round the front legs that can be a little way off.
        for near in (6, 24, 96, 400):
            for _, i, _d in kd.find_n(v.co, near):
                for g in body.data.vertices[i].groups:
                    n = names[g.group]
                    if n in ('jaw', 'tongue') or bones and n not in bones: continue
                    w[n] = w.get(n, 0) + g.weight
            if sum(w.values()) > .5: break
        t = sum(w.values()) or 1
        for n, x in w.items(): add.setdefault(n, []).append((v.index, x / t))
    for n, l in add.items():
        g = o.vertex_groups.new(name=n)
        for i, x in l: g.add([i], x, 'REPLACE')
    return o

def make(body, sk, S, D):
    B = sk.data.bones; h = lambda n: B[n].head_local
    tree = BVHTree.FromPolygons([v.co for v in body.data.vertices], [tuple(p.vertices) for p in body.data.polygons])
    mats = [D.new_mat('Strap', (.05, .05, .055), .55), D.new_mat('Metal', (.62, .60, .56), .28)]; mats[1].node_tree.nodes['Principled BSDF'].inputs['Metallic'].default_value = 1
    # Collar: half way up the neck, square to it.
    n1, n2, hd = h('neck1'), h('neck2'), h('head'); ax = (hd - n1).normalized(); c = n1.lerp(hd, S.get('collar', .52)); c.x = 0
    bm = bmesh.new(); up = Vector((0, 1, 1)); rows = fit(tree, c, ax, up, .0145, off=.0055); loop(bm, rows)
    o, d, r = rows[1][0]; top = o + d * (r + .003); ring = top + d * .0135; torus(bm, ring, Vector((1, 0, 0)), .0115, .0021, 1)   # the ring the lead clips to: on top
    o2, d2, r2 = rows[1][22]; tag = o2 + d2 * (r2 + .017); torus(bm, o2 + d2 * (r2 + .006), Vector((1, 0, 0)), .005, .0011, 1, 12, 5); box(bm, tag, Vector((.0095, 0, 0)), d2 * .011, ax * .0009, 1)
    o3, d3, r3 = rows[1][11]; box(bm, o3 + d3 * (r3 + .004), ax * .017, ax.cross(d3) * .012, d3 * .0022, 1)
    collar = finish(bm, body.name + '_collar', body, mats, ('neck1', 'neck2', 'head', 'chest'))
    # Harness: round the chest behind the front legs, round the base of the neck, joined along the back and the breastbone.
    ch, el = h('chest'), h('forearm_L'); gy = el.y + .075 * S.get('k', 1)
    bm = bmesh.new(); mid = lambda y: (lambda a, b: (a[0].z + b[0].z) / 2)(tree.ray_cast(Vector((0, y, 2)), Vector((0, 0, -1))), tree.ray_cast(Vector((0, y, .12)), Vector((0, 0, 1))))
    girth = fit(tree, Vector((0, gy, mid(gy))), Vector((0, -1, 0)), Vector((0, 0, 1)), .019, off=.006); loop(bm, girth, .0035)
    nc = n1 + (ch - n1) * .10; nc.x = 0; neck = fit(tree, nc, Vector((0, -.80, .60)), Vector((0, .6, .8)), .017, off=.006); loop(bm, neck, .0035)
    def run(a, b, frm, dr, half):
        pts, nr = [], []
        for i in range(13):
            q = a.lerp(b, i / 12); hit = tree.ray_cast(Vector((0, q.y, q.z)) - dr * .5, dr)
            if hit[0] is None: continue
            pts.append(hit[0] - dr * .007); nr.append(-dr)
        for _ in range(3): pts = [pts[0]] + [(pts[i - 1] + pts[i] * 2 + pts[i + 1]) / 4 for i in range(1, len(pts) - 1)] + [pts[-1]]
        ribbon(bm, pts, nr, half, .0035)
        return pts
    P = lambda rows, i: rows[1][i][0] + rows[1][i][1] * rows[1][i][2]
    back = run(P(neck, 0), P(girth, 0), None, Vector((0, 0, -1)), .026)
    run(P(neck, 22), P(girth, 22), None, Vector((0, .5, .8)).normalized(), .017)
    hx = back[len(back) // 2]; box(bm, hx + Vector((0, 0, .022)), Vector((.011, 0, 0)), Vector((0, .040, 0)), Vector((0, 0, .003)), 0)          # the handle
    for s in (-1, 1): box(bm, hx + Vector((0, .040 * s, .012)), Vector((.011, 0, 0)), Vector((0, .003, 0)), Vector((0, 0, .012)), 0)
    p = back[-1]; torus(bm, p + Vector((0, 0, .016)), Vector((1, 0, 0)), .0125, .0024, 1)
    harness = finish(bm, body.name + '_harness', body, mats, ('spine2', 'chest', 'neck1', 'spine1'))
    return collar, harness, dict(collarRing=ring, harnessRing=p + Vector((0, 0, .026)))
