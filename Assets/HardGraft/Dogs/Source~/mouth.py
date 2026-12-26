"""Blender: opens a closed mouth along the dog's own lips. The parting is the path round the muzzle that keeps to the crease
between the lips (near a line given by eye); the skin is split along it and a closed lining, gums, teeth and tongue put in."""
import bpy, bmesh, math, heapq
from mathutils import Vector
import dogmesh as D
from mathutils.bvhtree import BVHTree
sm = D.smooth
def mix(a, b, t): return a + (b - a) * t

def jawness(S, B):
    """How far a point behind the corner of the mouth goes with the jaw: the cheek and throat stretch, nothing tears."""
    hy, hz = S['hinge']; cy, k = S['corner_y'], S['k']; j = Vector((0, S['front_y'], S['line_z'] - .012 * k)); h = Vector((0, hy, hz - .012 * k))
    line = lambda y: S['line_z'] + (y - S['line_y']) * S['slope']
    def f(c):
        d = j - h; u = max(0, min(1, (Vector((0, c.y, c.z)) - h).dot(d) / d.length_squared)); far = (Vector((0, c.y, c.z)) - (h + d * u)).length
        return sm(hy + .035 * k, mix(hy, cy, .8), c.y) * sm(-.016 * k, .018 * k, line(c.y) - c.z) * sm(.085 * k, .032 * k, far)
    return f

def seam(bm, S):
    """Edges along the lips, corner to corner."""
    k = S['k']; cy = S['corner_y']; a = S['arch']; line = lambda y: S['line_z'] + (y - S['line_y']) * S['slope']
    off = lambda c: c.z - a(c) - line(c.y)
    for r in ((.030, 1), (.014, 1)):                                    # finer near the lips
        es = [e for e in bm.edges if all(v.co.y < cy + .020 * k and abs(off(v.co)) < r[0] * k for v in e.verts)]
        bmesh.ops.subdivide_edges(bm, edges=es, cuts=1, smooth=0); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.normal_update()
    zone = [v for v in bm.verts if v.co.y < cy + .015 * k and abs(off(v.co)) < .028 * k]; ok = set(zone)
    def hollow(e):
        """How folded in the skin is here, 0..1."""
        if len(e.link_faces) != 2: return 0
        f, g = e.link_faces; o = [v for v in g.verts if v not in e.verts][0]; return max(0, min(1, (o.co - e.verts[0].co).normalized().dot(f.normal) * 1.6))
    hv = {v: max([hollow(e) for e in v.link_edges] or [0]) for v in zone}
    cost = lambda u, v: (u.co - v.co).length * (1 + 14 * (off(v.co) / (.010 * k)) ** 2) * (1.15 - .95 * hv[v])
    def near(x, y): return min(zone, key=lambda v: (v.co.x - x) ** 2 + ((v.co.y - y) * 1.5) ** 2 + (off(v.co)) ** 2 * 4)
    side = lambda g: min((v for v in zone if v.co.x * g > .012 * k and abs(v.co.y - cy) < .010 * k), key=lambda v: abs(v.co.y - cy) + abs(off(v.co)) * 1.5 - .004 * k * hv[v])
    L, R = side(1), side(-1); mid = min((v for v in zone if abs(v.co.x) < .004 * k and v.co.y < mix(cy, S['front_y'], .5)), key=lambda v: abs(off(v.co)) - .005 * k * hv[v])
    def path(a, b):
        dist = {a: 0}; prev = {}; q = [(0, id(a), a)]
        while q:
            d, _, u = heapq.heappop(q)
            if u is b: break
            if d > dist[u]: continue
            for e in u.link_edges:
                v = e.other_vert(u)
                if v not in ok: continue
                n = d + cost(u, v)
                if n < dist.get(v, 1e9): dist[v] = n; prev[v] = (u, e); heapq.heappush(q, (n, id(v), v))
        vs, es = [b], []
        while vs[-1] is not a: u, e = prev[vs[-1]]; vs.append(u); es.append(e)
        return vs[::-1], es[::-1]
    v1, e1 = path(L, mid); v2, e2 = path(mid, R); vs = v1 + v2[1:]; es = e1 + e2
    for _ in range(6):                                                 # a clean curve, not a staircase
        q = [(vs[i - 1].co + vs[i].co * 2 + vs[i + 1].co) / 4 for i in range(1, len(vs) - 1)]
        for v, c in zip(vs[1:-1], q): v.co = c
    return vs, es

def zip_rows(bm, a, b, mat, flip, made):
    """Triangles between two chains that start and end together."""
    def run(c): s = [0]; [s.append(s[-1] + (c[i].co - c[i - 1].co).length + 1e-7) for i in range(1, len(c))]; return [x / s[-1] for x in s]
    A, B = run(a), run(b); i = j = 0
    while i < len(a) - 1 or j < len(b) - 1:
        if j >= len(b) - 1 or (i < len(a) - 1 and A[i + 1] <= B[j + 1]): t = (a[i], a[i + 1], b[j]); i += 1
        else: t = (a[i], b[j + 1], b[j]); j += 1
        if len(set(t)) < 3: continue
        try: f = bm.faces.new(t[::-1] if flip else t)
        except ValueError: continue
        f.material_index = mat; f.smooth = True; made.append(f)

def open_mouth(o, sk, S):
    me = o.data; k = S['k']; cy = S['corner_y']; bm = bmesh.new(); bm.from_mesh(me); dv = bm.verts.layers.deform.verify(); uv = bm.loops.layers.uv.active
    vs, es = seam(bm, S); ends = {vs[0], vs[-1]}; pts = [v.co.copy() for v in vs]
    # which side is the jaw: flood out from the chin over faces, never over the parting
    cutset = set(es); chin = min((f for f in bm.faces if abs(f.calc_center_median().x) < .010 * k and f.calc_center_median().y > S['front_y'] and f.normal.z < -.5), key=lambda f: abs(f.calc_center_median().y - mix(cy, S['front_y'], .45)))
    low = {chin}; q = [chin]; stop = min(v.co.y for v in ends) - .0004 * k
    while q:
        f = q.pop()
        for e in f.edges:
            if e in cutset: continue
            for g in e.link_faces:
                c = g.calc_center_median()
                if g not in low and c.y < stop: low.add(g); q.append(g)
    lowtop = max((f.calc_center_median().z for f in low), default=0)
    bmesh.ops.split_edges(bm, edges=es); chains = [[], []]
    for i, p in enumerate(pts):
        at = [v for v in bm.verts if (v.co - p).length < 1e-7]
        if len(at) == 1 or i in (0, len(pts) - 1): chains[0].append(at[0]); chains[1].append(at[0]); continue
        L = [v for v in at if any(f in low for f in v.link_faces)]; U = [v for v in at if v not in L]
        if not L or not U: print('SEAM?', i, len(at)); L = L or at[:1]; U = U or at[-1:]
        chains[0].append(U[0]); chains[1].append(L[0])
    lowv = {v for f in low for v in f.verts if v not in ends}; upv = set(chains[0]) - ends; lowv -= upv
    hj = o.vertex_groups.new(name='jaw').index; o.vertex_groups.new(name='tongue'); hh = o.vertex_groups['head'].index; J = jawness(S, sk.data.bones)
    for v in bm.verts:
        c = v.co
        if c.y > S['hinge'][0] + .04 * k: continue
        g = J(c); back = sm(cy - .022 * k, cy + .002 * k, c.y)
        w = mix(1, g, back) if v in lowv else g * back
        if w <= 0: continue
        for n in list(v[dv].keys()): v[dv][n] *= 1 - w
        v[dv][hj] = w
    bm.verts.index_update(); bm.normal_update()
    # the lining: the lip rolls in, then up to the roof (or down to the floor) of the mouth, both sides meeting along the middle
    cav = len(me.materials); [me.materials.append(m) for m in S['mats']]; made = []; N = 25; front = min(p.y for p in pts); wid = max(abs(p.x) for p in pts)
    def at(chain, u):
        s = [0]
        for i in range(1, len(chain)): s.append(s[-1] + (pts[i] - pts[i - 1]).length)
        t = u * s[-1]
        for i in range(1, len(s)):
            if s[i] >= t: return pts[i - 1].lerp(pts[i], (t - s[i - 1]) / max(1e-9, s[i] - s[i - 1]))
        return pts[-1]
    throat = [None, None]; skin = BVHTree.FromPolygons([v.co.copy() for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces])
    def within(c, d):
        """Never out through the skin."""
        h = skin.find_nearest(c)
        return h[0] - h[1] * d if h[0] and (c - h[0]).dot(h[1]) > -d and (c - h[0]).length < .03 * k else c
    for side, chain in enumerate(chains):
        up = 1 if side == 0 else -1; rows = []
        for depth, inx, dy, dz in ((0, .90, .0045, .0015), (1, .80, .008, .009), (2, .55, .012, .017)) if up > 0 else ((0, .88, .006, .0010), (1, .72, .013, .0022), (2, .44, .020, .0045)):
            row = []
            for i in range(N):
                u = i / (N - 1); p = at(chain, u); f = sm(cy, front, p.y); e = min(u, 1 - u) * 2
                c = Vector((p.x * inx * mix(.70 - .06 * depth, 1, sm(0, .22, e)), p.y + dy * k * f + (1 - sm(0, .25, e)) * .009 * k * (depth + 1), p.z + up * dz * k * sm(0, .22, e)))
                if up < 0: c.z = mix(c.z, S['line_z'] + (c.y - S['line_y']) * S['slope'] - .010 * k, (0, .55, 1)[depth] * sm(0, .3, e))
                if 0 < i < N - 1 or depth: c = within(c, (.0012 + .0008 * depth) * k)
                v = bm.verts.new(c); j = mix(chain[0][dv].get(hj, 0), 1.0 if up < 0 else 0.0, sm(0, .16, e)); v[dv][hj] = j; v[dv][hh] = 1 - j; row.append(v)
            rows.append(row)
        zip_rows(bm, chain, rows[0], 0, up < 0, made); lip = made[:]                          # the roll of the lip is skin
        zip_rows(bm, rows[0], rows[1], cav, up < 0, made); zip_rows(bm, rows[1], rows[2], cav, up < 0, made)
        r = rows[2]
        for i in range(N // 2):
            a, b, c, d = r[i], r[i + 1], r[N - 2 - i], r[N - 1 - i]
            try: f = bm.faces.new([x for x in ((a, b, c, d) if up > 0 else (d, c, b, a))] if b is not c else ((a, b, d) if up > 0 else (d, b, a)))
            except ValueError: continue
            f.material_index = cav; f.smooth = True; made.append(f)
        throat[side] = [rows[0][0], rows[1][0], rows[2][0], rows[2][-1], rows[1][-1], rows[0][-1]]
    # the back of the throat, from the roof's edge to the floor's
    for i in range(5):
        a, b = throat[0][i], throat[0][i + 1]; c, d = throat[1][i + 1], throat[1][i]
        try: f = bm.faces.new((a, b, c, d)); f.material_index = cav; f.smooth = True; made.append(f)
        except ValueError: pass
    for i in (0, -1):
        v = chains[0][i]; a, b = throat[0][i], throat[1][i]
        try: f = bm.faces.new((v, a, b)); f.material_index = cav; f.smooth = True; made.append(f)
        except ValueError: pass
    bmesh.ops.recalc_face_normals(bm, faces=made)
    mid = sum(pts, Vector()) / len(pts); 
    if sum((f.normal.dot(mid - f.calc_center_median())) * f.calc_area() for f in made if f.material_index == cav) < 0: bmesh.ops.reverse_faces(bm, faces=made)
    # lip skin on the roll: the same bit of the coat as the edge it leaves
    for f in made:
        if f.material_index: continue
        known = {}
        for l in f.loops:
            q = [x[uv].uv.copy() for x in l.vert.link_loops if x.face not in made and x.face.material_index == 0]
            if q: known[l] = q[0]
        base = next(iter(known.values()), None)
        for l in f.loops: l[uv].uv = known.get(l, base) if base is not None else l[uv].uv
        q = [l[uv].uv for l in f.loops]
        if max((x - y).length for x in q for y in q) > .03: 
            b = q[0].copy()
            for l in f.loops: l[uv].uv = b
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3]); bm.to_mesh(me); bm.free()
    hole = [p for p in pts if abs(p.x) > .55 * wid]; f0 = min(pts, key=lambda p: abs(p.x))
    n = len(hole); my = sum(p.y for p in hole) / n; mz = sum(p.z for p in hole) / n; sl = sum((p.y - my) * (p.z - mz) for p in hole) / max(1e-9, sum((p.y - my) ** 2 for p in hole))
    print('LIPS', o.name, 'front', round(f0.y, 3), round(f0.z, 3), 'corner', [round(x, 3) for x in pts[0]], 'slope', round(sl, 3), 'n', len(pts), 'jaw faces', len(low))
    T = dict(S); T.update(front_y=f0.y + .003 * k, corner_y=cy - .004 * k, half_width=wid * S.get('teeth_in', .84))
    rise = (f0.z - (mz + (f0.y - my) * sl))
    return T, (lambda y: mz + (y - my) * sl), rise, pts

def fit_teeth(o, S):
    pass
