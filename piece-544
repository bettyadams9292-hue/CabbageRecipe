"""Blender: real eyes (a ball in its lids, on a bone of its own, with a blink) and whiskers."""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import dogmesh as D
sm = D.smooth

class Eye:
    """One eye's own frame: s out to the side, t up, n out of the head. The lids are two curves meeting at the corners."""
    def __init__(self, at, n, side, k):
        self.side = side; self.n = n = n.normalized(); up = Vector((0, 0, 1)); t = (up - n * up.dot(n)).normalized(); s = t.cross(n).normalized(); s = s if s.x * side > 0 else -s
        a = math.radians(11); self.s = s * math.cos(a) + t * math.sin(a); self.t = t * math.cos(a) - s * math.sin(a)      # the outer corner a little higher
        self.a, self.hu, self.hl, self.R = .0104 * k, .0058 * k, .0044 * k, .0118 * k; self.at = at; self.c = at - n * (self.R - .0012 * k); self.k = k
    def st(self, p): d = p - self.at; return d.dot(self.s), d.dot(self.t), d.dot(self.n)
    def up(self, s): x = min(1, abs(s) / self.a); return self.hu * (1 - x ** 2.2) ** .8
    def lo(self, s): x = min(1, abs(s) / self.a); return -self.hl * (1 - x ** 2.0) ** .9
    def ball(self, s, t, off):
        """The point over (s, t) lying `off` above the eyeball."""
        q = self.at + self.s * s + self.t * t - self.c; q -= self.n * q.dot(self.n); R = self.R + off; h = math.sqrt(max((R * .18) ** 2, R * R - q.length_squared)); return self.c + q + self.n * h
    def inside(self, s, t): return abs(s) < self.a and self.lo(s) < t < self.up(s)
    def edge(self, s, t):
        """The nearest point of the lids' edge."""
        return min(((self.a * x, f(self.a * x)) for f in (self.up, self.lo) for x in [i / 24 for i in range(-24, 25)]), key=lambda q: (q[0] - s) ** 2 + (q[1] - t) ** 2)
    def blink(self, p):
        """Where this bit of lid goes when the eye's shut."""
        s, t, n = self.st(p); k = self.k
        if abs(s) > self.a * 1.25 or t > self.hu + .012 * k or t < -self.hl - .004 * k or n < -.012 * k or n > .012 * k: return p
        u, l = self.up(s), self.lo(s); shut = l + (u - l) * .12; w = sm(self.a * 1.25, self.a * .95, abs(s))
        if t >= u - .0012 * k: t2 = t + (shut - u) * sm(u + .012 * k, u + .0005 * k, t) * w
        elif t <= l + .0012 * k: t2 = t + (shut - l) * sm(l - .004 * k, l - .0002 * k, t) * w
        else: return p
        if abs(t2 - t) < 1e-6: return p
        q = self.ball(s, t2, .0012 * k); m = p + self.t * (t2 - t); d = (q - m).dot(self.n); near = sm(u + .008 * k, u, t)
        return m + self.n * (max(d, 0) if near < .5 else d) * near

def blinked(o, eyes):
    """Every point with both eyes shut: the lids slide over and the ball sinks a touch so it can't show through."""
    gs = {o.vertex_groups['eye_L'].index: 1, o.vertex_groups['eye_R'].index: -1}; out = []
    for v in o.data.vertices:
        ball = next((gs[g.group] for g in v.groups if g.group in gs and g.weight > .5), 0); p = v.co.copy()
        for e in eyes:
            if ball: p = e.c + (p - e.c) * .80 if ball == e.side else p
            else: p = e.blink(p)
        out.append(p)
    return out

def tuck_teeth(t, o, S):
    """No tooth or gum shows through a shut lip: from each point the skin must still lie outward. Teeth move whole."""
    k = S['k']; skin = [p for p in o.data.polygons if p.material_index == 0]; tree = BVHTree.FromPolygons([v.co for v in o.data.vertices], [tuple(p.vertices) for p in skin]); mid = Vector((0, S['corner_y'], 0)); co = t.data.vertices
    def out(c):
        d = Vector((c.x, min(-.001, c.y - mid.y), 0)).normalized(); p = c
        for _ in range(5):                                              # past the turned-in edge of the lip to the outside skin
            h = tree.ray_cast(p, d)
            if not h[0]: return True
            if h[1].dot(d) > 0: return (h[0] - c).length < .0010 * k
            p = h[0] + d * 1e-5
        return True
    up = list(range(len(co)))
    def root(a):
        while up[a] != a: a = up[a]
        return a
    tooth = t.data.materials.find('Teeth')
    for p in t.data.polygons:
        if p.material_index == tooth:
            for b in p.vertices[1:]: up[root(b)] = root(p.vertices[0])
    isl = {}
    for i in range(len(co)): isl.setdefault(root(i), []).append(i)
    moved = left = 0
    for vs in isl.values():
        was = [co[i].co.copy() for i in vs]
        for n in range(16):
            if not any(out(co[i].co) for i in vs): break
            m = sum((co[i].co for i in vs), Vector()) / len(vs); d = Vector((-m.x, mid.y - m.y, 0)).normalized() * .0010 * k; moved += n == 0
            for i in vs: co[i].co += d
        else:
            left += 1
            for i, c in zip(vs, was): co[i].co = c.lerp(co[i].co, .3)
    print('TEETH tucked', moved, 'still out', left)

def add(o, sk, S, places, mats):
    """places: the middle of each eye on the skin. Returns the eyes, for the blink."""
    me = o.data; k = S['k']; bm = bmesh.new(); bm.from_mesh(me); dv = bm.verts.layers.deform.verify(); uv = bm.loops.layers.uv.active; hh = o.vertex_groups['head'].index; out = []
    base = len(me.materials); [me.materials.append(m) for m in mats]
    for name, at in places.items():
        side = 1 if name == 'L' else -1; bm.normal_update()
        near = [v for v in bm.verts if (v.co - at).length < .013 * k]; n = sum((v.normal for v in near), Vector()).normalized()
        at = at + n * sum((v.co - at).dot(n) for v in near) / len(near) * .5; E = Eye(at, (n + Vector((0, -.22, .02))).normalized(), side, k)
        for r in (.026, .017, .0135):
            es = [e for e in bm.edges if all((v.co - at).length < r * k for v in e.verts)]; bmesh.ops.subdivide_edges(bm, edges=es, cuts=1); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
        bm.normal_update(); zone = [v for v in bm.verts if (v.co - at).length < .024 * k and v.normal.dot(E.n) > .1]; Z = set(zone); rim = set()
        flat = {v: E.st(v.co)[:2] for v in zone}
        for v in zone:                                             # points near the lids' edge go on to it
            s, t = flat[v]; q = E.edge(s, t); d = math.hypot(q[0] - s, q[1] - t)
            if d < .00085 * k: flat[v] = q; rim.add(v)
        gone = [f for f in bm.faces if all(v in Z for v in f.verts) and (lambda c: E.inside(c[0], c[1]))((sum(flat[v][0] for v in f.verts) / len(f.verts), sum(flat[v][1] for v in f.verts) / len(f.verts)))]
        keep = {v for v in zone if any(f not in set(gone) for f in v.link_faces)} if len(gone) < 4000 else Z
        gs = set(gone); bmesh.ops.delete(bm, geom=gone, context='FACES')
        zone = [v for v in zone if v.is_valid]
        loop = [e for e in bm.edges if e.is_boundary and all(v in Z and v.is_valid for v in e.verts)]; edge = {v for e in loop for v in e.verts}
        for v in edge: s, t = flat[v]; flat[v] = E.edge(s, t)
        for v in zone:
            s, t = flat[v]; q = E.edge(s, t); d = math.hypot(q[0] - s, q[1] - t); onball = E.ball(s, t, .0011 * k)
            w = sm(.0075 * k, 0, d); lift = .0007 * k * math.exp(-((d - .002 * k) / .0015 / k) ** 2)     # lids lie on the ball, a soft roll round them
            p = v.co + E.s * (s - E.st(v.co)[0]) + E.t * (t - E.st(v.co)[1]); v.co = p.lerp(onball, w) + E.n * lift
        # points that came to the same place on the edge are one point
        bmesh.ops.remove_doubles(bm, verts=[v for v in zone if v.is_valid], dist=.00007 * k); zone = [v for v in zone if v.is_valid]
        loop = [e for e in bm.edges if e.is_boundary and all(v in Z and v.is_valid for v in e.verts)]; edge = {v for e in loop for v in e.verts}
        # the lids' thickness, turned in on to the ball
        r = {}
        for v in edge:
            s, t = flat[v]; c = E.ball(s * .93, t * .86, -.0006 * k); q = bm.verts.new(c)
            for g, x in v[dv].items(): q[dv][g] = x
            r[v] = q
        for e in loop:
            a, b = e.verts; f0 = e.link_faces[0]
            try: f = bm.faces.new((a, b, r[b], r[a]))
            except ValueError: continue
            f.smooth = True; f.material_index = base + 1; f.normal_update(); mid = f.calc_center_median()
            if f.normal.dot(E.at + E.n * .02 * k - mid) < 0: f.normal_flip()
        # the ball: front half, its map looking straight at the pupil
        b = sk_bone(sk, 'eye_' + name, E.c, E.c + E.n * E.R * 1.6); gi = (o.vertex_groups.get('eye_' + name) or o.vertex_groups.new(name='eye_' + name)).index
        rings, seg, prev = 11, 28, None
        def pt(i, j):
            A = math.radians(92) * i / rings; h = math.tau * j / seg; d = E.n * math.cos(A) + (E.s * math.cos(h) + E.t * math.sin(h)) * math.sin(A)
            v = bm.verts.new(E.c + d * (E.R + (.00055 * k * sm(.62, .30, A)))); v[dv][gi] = 1; return v, (.5 + .5 * A / 1.62 * math.cos(h), .5 + .5 * A / 1.62 * math.sin(h))
        for i in range(rings + 1):
            row = [pt(0, 0)] if i == 0 else [pt(i, j) for j in range(seg)]
            if prev:
                for j in range(seg):
                    q = [prev[0], row[j], row[(j + 1) % seg]] if len(prev) == 1 else [prev[j], row[j], row[(j + 1) % seg], prev[(j + 1) % seg]]
                    f = bm.faces.new([x[0] for x in q]); f.smooth = True; f.material_index = base; f.normal_update()
                    if f.normal.dot(f.calc_center_median() - E.c) < 0: f.normal_flip()
                    m = {x[0]: x[1] for x in q}
                    for l in f.loops: l[uv].uv = m[l.vert]
            prev = row
        out.append(E)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3]); bm.to_mesh(me); bm.free()
    return out

def sk_bone(sk, n, a, b):
    for x in bpy.context.selected_objects: x.select_set(False)
    bpy.context.view_layer.objects.active = sk; sk.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); e = sk.data.edit_bones.new(n); e.head = a; e.tail = b; e.align_roll(Vector((1, 0, 0))); e.parent = sk.data.edit_bones['head']; bpy.ops.object.mode_set(mode='OBJECT'); return n

def whiskers(o, sk, S, eyes, mat):
    """Fine tapering hairs from the lips, over the eyes and under the chin."""
    k = S['k']; tree = BVHTree.FromPolygons([v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]); rnd = random.Random(5); bm = bmesh.new(); line = lambda y: S['line_z'] + (y - S['line_y']) * S['slope']
    f, cy = S['front_y'], S['corner_y']; jobs = []
    for r in range(4):
        for i in range(6): jobs.append((f + (cy - f) * (.10 + .11 * i + .02 * r), line(f) + (.010 + .0075 * r) * k, .034 + .006 * i, .1 - .18 * r))
    for side in (1, -1):
        for y, z, L, drop in jobs:
            h = tree.ray_cast(Vector((side * .3, y + rnd.uniform(-.002, .002) * k, z + rnd.uniform(-.0015, .0015) * k)), Vector((-side, 0, 0)))
            if h[0]: hair(bm, h[0], (h[1] * .9 + Vector((side * .5, .55, -.25 - drop * .3))).normalized(), L * k * rnd.uniform(.6, 1.25), .00016 * k, rnd)
        E = [e for e in eyes if e.side == side]
        for e in E:
            for i in range(3):
                h = tree.ray_cast(e.at + e.t * .017 * k + e.s * (-.004 + .004 * i) * k + e.n * .05, -e.n)
                if h[0]: hair(bm, h[0], (e.n * .7 + e.t * .6 + e.s * .6 + Vector((0, .5, 0))).normalized(), .017 * k * rnd.uniform(.7, 1.2), .00011 * k, rnd)
    me = bpy.data.meshes.new('whiskers'); bm.to_mesh(me); bm.free(); me.uv_layers.new(name=o.data.uv_layers[0].name); me.materials.append(mat); w = bpy.data.objects.new('whiskers', me); bpy.context.scene.collection.objects.link(w)
    w.vertex_groups.new(name='head').add(range(len(me.vertices)), 1, 'REPLACE'); return w

def hair(bm, p, d, L, r, rnd):
    u = d.orthogonal().normalized(); v = d.cross(u); prev = None; bend = Vector((0, .35, -.35)) + Vector((rnd.uniform(-.1, .1), 0, rnd.uniform(-.1, .1)))
    for i in range(6):
        t = i / 5; c = p - d * .002 + d * L * t + bend * L * t * t * .5; w = r * (1 - t * .85); ring = [bm.verts.new(c + u * w * math.cos(a) + v * w * math.sin(a)) for a in (0, 2.094, 4.189)]
        if prev:
            for j in range(3): q = bm.faces.new((prev[j], prev[(j + 1) % 3], ring[(j + 1) % 3], ring[j])); q.smooth = True
        prev = ring
