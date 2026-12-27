"""Blender: toes, claws and nostrils, for the bodies that came with mitts for paws and a blank nose."""
import bpy, bmesh, math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

def dip(x, z, k):
    """How deep the nose is cut at x across and z up from its middle: two nostrils, the slits out from them, the line between. 0..1. (Works on arrays.)"""
    a = np.abs(x) / k; b = z / k; g = lambda u, v, r, q: np.exp(-((a - u) / r) ** 2 - ((b - v) / q) ** 2)
    hole = g(.0092, -.0008, .0036, .0034); slit = g(.0140, -.0038, .0030, .0017); line = np.exp(-(a / .0011) ** 2) * np.clip((-.0015 - b) / .004, 0, 1) * np.clip((b + .034) / .008, 0, 1)
    return np.maximum(np.maximum(hole, slit * .75), line * .38)

def finer(o, pick, cuts=1):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); ci = o.data.materials.find('Coat')
    ed = {e for f in bm.faces if f.material_index == ci and pick(f.calc_center_median(), f.normal) for e in f.edges}
    bmesh.ops.subdivide_edges(bm, edges=list(ed), cuts=cuts, use_grid_fill=True, smooth=0)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    for f in bm.faces: f.smooth = True
    bm.to_mesh(o.data); bm.free(); o.data.update()

def rounder(o, pick, longest, even=0):
    """Longer edges split in two, each new point set out on the curve the two ends' own slopes make, so big flat faces come out round."""
    me = o.data; bm = bmesh.new(); bm.from_mesh(me); bm.normal_update(); ci = me.materials.find('Coat'); to = {}; key = lambda p: (round(p.x, 6), round(p.y, 6), round(p.z, 6))
    ed = [e for e in bm.edges if e.link_faces and all(f.material_index == ci for f in e.link_faces) and not e.is_boundary and e.calc_length() > longest and all(pick(v.co) for v in e.verts)]
    for e in ed:
        a, b = e.verts; d = b.co - a.co; to[key((a.co + b.co) / 2)] = (a.co + b.co) / 2 - (a.normal * d.dot(a.normal) - b.normal * d.dot(b.normal)) / 8
    r = bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True, smooth=0)
    for v in [x for x in r['geom_inner'] if isinstance(x, bmesh.types.BMVert)]:
        c = to.get(key(v.co))
        if c is not None: v.co = c
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    vs = [v for v in bm.verts if v.link_faces and not v.is_boundary and all(f.material_index == ci for f in v.link_faces) and pick(v.co)]
    for i in range(even * 2):                           # little dents evened out, and out again by as much so nothing shrinks
        for v, c in [(v, sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges)) for v in vs]: v.co = v.co.lerp(c, .5 if i % 2 == 0 else -.52)
    for f in bm.faces: f.smooth = True
    bm.to_mesh(me); bm.free(); me.update(); print('ROUNDER', len(ed), len(me.polygons))

def move(o, fn):
    """Each point of the coat to fn(place, way out)."""
    me = o.data; ci = me.materials.find('Coat'); vs = {v for p in me.polygons if p.material_index == ci for v in p.vertices}; new = {i: fn(me.vertices[i].co.copy(), me.vertices[i].normal.copy()) for i in vs}
    for i, c in new.items():
        if c is not None: me.vertices[i].co = c
    me.update()

def nose(o, S):
    k = S['k']; c = Vector(S['nose']) + Vector((0, .009, -.001)) * k
    near = lambda p, n: abs(p.x) < .030 * k and abs(p.z - c.z) < .030 * k and p.y < c.y + .012 * k
    for _ in range(2): finer(o, near)
    def f(p, n):
        if not near(p, n): return None
        e = math.sqrt((p.x / .0205) ** 2 + ((p.y - c.y) / .0160) ** 2 + ((p.z - c.z) / .0150) ** 2) / k; pad = 1 / (1 + math.exp((e - .97) * 22)); front = max(0, min(1, (-n.y - .05) / .4))
        return p + n * (.0026 * k * pad) - n * (.0062 * k * float(dip(np.float64(p.x), np.float64(p.z - c.z), k)) * front)
    move(o, f)

def paws(o, sk, S, toes=True, back=.034):
    """Three grooves down the front of each paw to make four toes, and a claw on each."""
    B = sk.data.bones; k = B['pelvis'].head_local.z / .466; claws = []
    names = {g.index: g.name for g in o.vertex_groups}; me = o.data; ci = me.materials.find('Coat')
    for bone in ('toes_L', 'toes_R', 'hindpaw_L', 'hindpaw_R'):
        cv = {v for p in o.data.polygons if p.material_index == ci for v in p.vertices}; P = [v.co.copy() for v in o.data.vertices if v.index in cv and v.groups and names[max(v.groups, key=lambda g: g.weight).group] == bone]
        y0 = min(p.y for p in P); ahead = [p for p in P if p.y < y0 + back * k and p.z < .036 * k]; x0, x1 = min(p.x for p in ahead), max(p.x for p in ahead); mx, W = (x0 + x1) / 2, (x1 - x0) / 2
        inpaw = lambda p, n=None: y0 - .01 < p.y < y0 + .052 * k and x0 - .004 < p.x < x1 + .004 and p.z < .046 * k
        if toes:
            finer(o, inpaw)
            def f(p, n):
                if not inpaw(p): return None
                u = (p.x - mx) / W; t = max(0, min(1, (y0 + .046 * k - p.y) / (.020 * k))); t *= t * (3 - 2 * t) ; top = max(0, min(1, (n.z + .75) / .5))
                g = max(math.exp(-((u - c) / .085) ** 2) for c in (-.48, 0, .48)); tip = max(math.exp(-((u - c) / .17) ** 2) for c in (-.73, -.24, .24, .73))
                ahead = max(0, min(1, (y0 + .016 * k - p.y) / (.012 * k)))
                return p + (-Vector((n.x * .35, n.y, n.z)) * (.0050 * g) + Vector((n.x * .3, n.y, n.z)) * (.0016 * tip)) * (k * t * top) + Vector((0, -.0035 * k * ahead * (1 if abs(u) < .5 else -.5), 0))
            move(o, f)
        me = o.data; tree = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons if p.material_index == ci])
        at_ = (-.73, -.24, .24, .73)
        if not toes:                                    # where its own toes come furthest forward
            # (the front of the paw as a line, its own round taken off it: the toes stand out and the creases go in; a toe's middle is halfway between its creases)
            us = np.linspace(-1, 1, 81); prof = np.full(81, np.nan)
            for i, u in enumerate(us):
                hits = [h[0].y for h in (tree.ray_cast(Vector((mx + W * u, y0 - .05, z * k)), Vector((0, 1, 0))) for z in (.012, .016, .020, .024)) if h[0] and h[0].y < y0 + (back + .011) * k]
                if hits: prof[i] = np.mean(hits)
            ok = np.isfinite(prof); lo, hi = us[ok][0], us[ok][-1]; prof = np.interp(us, us[ok], prof[ok]); prof = np.convolve(np.pad(prof, 3, mode='edge'), np.ones(7) / 7, 'valid'); fit = np.polyfit(us[ok], prof[ok], 2); out = prof - np.polyval(fit, us)
            dips = sorted(((out[i] - max(min(out[max(0, i - 12):i + 1]), min(out[i:i + 13])), us[i]) for i in range(4, 77) if ok[i] and out[i] >= max(out[i - 4:i + 5]) and lo + .22 < us[i] < hi - .22), reverse=True); cr = []
            for _, u in dips:
                if all(abs(u - c) > .28 for c in cr) and len(cr) < 3: cr.append(float(u))
            cr = [float(lo)] + sorted(cr) + [float(hi)]; at_ = [(a + b) / 2 for a, b in zip(cr, cr[1:])]; at_[0] += .05; at_[-1] -= .05
            while len(at_) < 4:                          # one that doesn't stand out: in the widest gap
                e = [-1.25] + at_ + [1.25]; g = max(range(len(e) - 1), key=lambda i: e[i + 1] - e[i]); at_ = sorted(at_ + [(e[g] + e[g + 1]) / 2])
            if back > .05 and bone[:4] == 'toes': at_ = (-.71, -.17, .42, .86) if bone[-1] == 'L' else (-.86, -.42, .17, .71)      # (the shepherd's front toes overlap: measured by eye)
            print('TOES', bone, [round(u, 2) for u in at_])
        for c in at_:
            for hz in (.0135, .011, .017, .009):
                a = tree.ray_cast(Vector((mx + W * c, y0 - .05, hz * k)), Vector((0, 1, 0)))
                if a[0] and a[0].y < y0 + (back + .001) * k: claws.append((bone, a[0], Vector((c * .22, -1, 0)).normalized(), k)); break
    # the claws: curved, a little flat at the sides, down to a blunt point
    bm = bmesh.new(); bm.from_mesh(me); lay = bm.verts.layers.deform.verify(); lid = me.materials.find('Lid'); idx = {g.name: g.index for g in o.vertex_groups}; n = 8
    for bone, at, way, k in claws:
        side = way.cross(Vector((0, 0, 1))); rings = []
        for i in range(6):
            t = i / 5; a = .15 + 1.0 * t; r = .0037 * k * (1 - t ** 1.9 * .80); L = .0135 * k * t; c = at - way * (.0042 * k) + way * (L * (1 - .22 * t)) + Vector((0, 0, .0010 - .0074 * t * t)) * k; c.z = max(c.z, r * .9); up = (Vector((0, 0, 1)) + way * (.9 * t)).normalized()
            ring = [bm.verts.new(c + side * (r * .78 * math.cos(q)) + up * (r * math.sin(q))) for q in [math.tau * j / n for j in range(n)]]; rings.append(ring)
            for v in ring: v[lay][idx[bone]] = 1
        fs = [bm.faces.new((rings[i][j], rings[i][(j + 1) % n], rings[i + 1][(j + 1) % n], rings[i + 1][j])) for i in range(5) for j in range(n)] + [bm.faces.new(rings[-1])]
        for f in fs: f.material_index = lid; f.smooth = True
        bmesh.ops.recalc_face_normals(bm, faces=fs)
        if sum((f.calc_center_median() - (rings[2][0].co + rings[2][4].co) / 2).dot(f.normal) for f in fs) < 0: bmesh.ops.reverse_faces(bm, faces=fs)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); bm.to_mesh(me); bm.free(); me.update(); print('CLAWS', o.name, len(claws))
