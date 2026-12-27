"""Blender: the sculpting of each breed's head, done on the mesh itself before the eyes go in: its proportions, the bones and muscles
under the skin, and a nose with real nostrils. Everything's measured from the dog's own eyes, nose and lips, M being eye to nose."""
import bpy, bmesh, math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def V3(*a): return np.array(a, float)

# nose: half its width, height above and below its middle (mm for a dog of size 1). The rest are shares of M.
# stop: the dip between the eyes. furrow: the groove up the forehead. cheek: the jaw muscle. zygo: cheekbone. brow: over the eyes. smooth: forehead wrinkles ironed out.
# flews: how far the hanging lips are drawn up (+) . wide: the muzzle's breadth. deep: the muzzle's depth. drop: the lip line's sag.
LOOK = {
    'german_shepherd': dict(nose=(17.5, 12.5, 12), stop=.014, furrow=.014, cheek=.0, zygo=.020, brow=.018, wide=1.0, jowl=.97, teeth=.045, bridge=.010, under=.010, pad=.012),
    'malinois': dict(nose=(16.5, 12, 11.5), stop=.014, furrow=.016, cheek=.0, zygo=.026, brow=.018, wide=1.05, jowl=.87, bridge=.012, under=.008, pad=.016),
    'rottweiler': dict(nose=(20.5, 14, 13), stop=.014, furrow=.022, cheek=.02, teeth=.03, zygo=.028, brow=.018, wide=1.0, bridge=.012, under=.012, pad=.012),
    'cane_corso': dict(nose=(21, 14.5, 13.5), stop=.0, furrow=.016, cheek=.0, zygo=.024, brow=.0, wide=1.0, smooth=.10, bridge=.012, under=.012, pad=.012),
    'pit_bull': dict(nose=(21, 14.5, 13.5), stop=.004, furrow=.018, cheek=.035, zygo=.026, brow=.012, wide=.86, jowl=.95, smooth=.6, flews=.42, bridge=.013, under=.012, pad=.014),
    'staffie': dict(nose=(22, 15, 14), stop=.012, furrow=.020, cheek=.080, zygo=.022, brow=.020, wide=.96, jowl=1.04, smooth=.5, flews=.50, bridge=.010, under=.012, pad=.018),
    'xl_bully': dict(nose=(22.5, 15, 14), stop=.006, furrow=.022, cheek=.060, zygo=.022, brow=.016, wide=1.06, jowl=1.03, smooth=.35, flews=.20, bridge=.010, under=.012, pad=.018),
}

def seg(P, a, b):
    d = b - a; t = np.clip(((P - a) @ d) / max(1e-12, d @ d), 0, 1); return np.linalg.norm(P - a - t[:, None] * d, axis=1), t

def tris(o, near, longest, rounds=3):
    """Finer where asked, but only where the mesh is coarse."""
    for _ in range(rounds):
        bm = bmesh.new(); bm.from_mesh(o.data); ed = {e for f in bm.faces if f.material_index == 0 and near(f.calc_center_median()) for e in f.edges if e.calc_length() > longest(f.calc_center_median())}
        if not ed: bm.free(); return
        bmesh.ops.subdivide_edges(bm, edges=list(ed), cuts=1, smooth=0); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
        bmesh.ops.beautify_fill(bm, faces=[f for f in bm.faces if f.material_index == 0 and near(f.calc_center_median())], edges=[e for e in bm.edges if len(e.link_faces) == 2 and all(f.material_index == 0 and near(f.calc_center_median()) for f in e.link_faces)])
        for f in bm.faces: f.smooth = True
        bm.to_mesh(o.data); bm.free(); o.data.update()

def grab(o):
    me = o.data; P = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', P); N = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('normal', N); return P.reshape(-1, 3), N.reshape(-1, 3)
def give(o, P): o.data.vertices.foreach_set('co', P.ravel()); o.data.update()
def coat_only(o):
    m = np.zeros(len(o.data.vertices), bool)
    for p in o.data.polygons:
        if p.material_index == 0: m[list(p.vertices)] = True
    return m
def edge_of(o, S): return [(np.array(a), np.array(b)) for a, b in zip(S['lip'], S['lip'][1:])] if S.get('lip') else lips(o)
def lips(o):
    """The edge where the skin turns in to the mouth: pairs of points."""
    me = o.data; skin, mouth = me.materials.find('Coat'), me.materials.find('Mouth'); seen = {}
    for p in me.polygons:
        if p.material_index in (skin, mouth):
            for e in p.edge_keys: seen.setdefault(e, set()).add(p.material_index)
    return [(np.array(me.vertices[a].co), np.array(me.vertices[b].co)) for (a, b), s in seen.items() if len(s) == 2]

def ironed(o, P, w, rounds):
    """Smoothed by its neighbours, where w says."""
    E = np.empty(len(o.data.edges) * 2, np.int32); o.data.edges.foreach_get('vertices', E); E = E.reshape(-1, 2); deg = np.maximum(np.bincount(E.ravel(), minlength=len(P)), 1)[:, None]; w = w[:, None]
    for i in range(rounds):
        z = np.zeros_like(P); np.add.at(z, E[:, 0], P[E[:, 1]]); np.add.at(z, E[:, 1], P[E[:, 0]]); P = P + (z / deg - P) * w * .5
    return P

def notears(o):
    g = {x.index for x in o.vertex_groups if x.name[:3] == 'ear'}; return np.array([1 - min(1, 3 * sum(x.weight for x in v.groups if x.group in g)) for v in o.data.vertices])

def marks(o, sk, S, where):
    """The places it's all measured from."""
    P, _ = grab(o); c = coat_only(o); k = S['k']; mid = c & (np.abs(P[:, 0]) < .012 * k) & (P[:, 2] > S['line_z'] + .012 * k); nose = P[mid][np.argmin(P[mid][:, 1])]
    e = (np.array(where['L']) + np.array(where['R']) * V3(-1, 1, 1)) / 2; L = [q for s in lips(o) for q in s if q[0] > 0]; corner = max(L, key=lambda q: q[1]) if L else V3(S['half_width'], S['corner_y'], S['line_z']); B = sk.data.bones
    return dict(M=e[1] - nose[1], eye=e, nose=nose, corner=corner, ear=np.array(B['ear1_L'].head_local), hinge=np.array(B['jaw'].head_local), head=np.array(B['head'].head_local))

def sculpt(o, sk, S, breed, where):
    L = LOOK[breed]; k = S['k']; A = marks(o, sk, S, where); M, e, n, c, ear, hinge = (A[x] for x in ('M', 'eye', 'nose', 'corner', 'ear', 'hinge')); print('HEAD', breed, {x: np.round(y, 4).tolist() if hasattr(y, 'tolist') else round(y, 4) for x, y in A.items()})
    hd = A['head']; inhead = lambda q: q[1] < hd[1] + .1 * M and q[2] > c[2] - .5 * M
    if L.get('smooth'):
        P, N = grab(o); eyes = np.min([np.linalg.norm(P - e * V3(s, 1, 1), axis=1) for s in (1, -1)], 0); give(o, ironed(o, P, L['smooth'] * ss(e[1] - .35 * M, e[1] + .02 * M, P[:, 1]) * ss(e[2] - .02 * M, e[2] + .14 * M, P[:, 2]) * ss(ear[1] + .02 * M, ear[1] - .20 * M, P[:, 1]) * coat_only(o) * ss(.12 * M, .26 * M, eyes) * notears(o), 22))
    tris(o, lambda q: inhead(q) and q[1] < e[1] + .9 * M and q[2] < e[2] + .8 * M, lambda q: (.080 if q[1] < e[1] + .3 * M else .11) * M, 1)
    P, N = grab(o); skin = coat_only(o); face = ss(hd[1] + .25 * M, hd[1] - .25 * M, P[:, 1]); notear = np.ones(len(P)); g = {x.index for x in o.vertex_groups if x.name[:3] == 'ear'}
    for v in o.data.vertices: notear[v.index] = 1 - min(1, sum(x.weight for x in v.groups if x.group in g))
    eyes = np.min([np.linalg.norm(P - e * V3(s, 1, 1), axis=1) for s in (1, -1)], 0); clear = ss(.13 * M, .24 * M, eyes)                 # the eyelids are made later: keep off them
    X = lambda P: P * V3(1, 1, 1) if False else np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1)

    # --- proportions: whole parts moved, teeth and all
    def warp(P):
        Q = P.copy(); q = X(P); mz = ss(e[1] - .10 * M, e[1] - .55 * M, q[:, 1])                                                        # 1 along the muzzle
        w = L.get('wide', 1); low = ss(n[2] + .05 * M, n[2] - .35 * M, q[:, 2]); Q[:, 0] *= 1 + (w - 1) * mz
        j = L.get('jowl', 1); Q[:, 0] *= 1 + (j - 1) * ss(e[1] - .15 * M, e[1] + .25 * M, q[:, 1]) * ss(hd[1] + .35 * M, hd[1] - .05 * M, q[:, 1]) * ss(e[2] + .15 * M, e[2] - .25 * M, q[:, 2]) * ss(c[2] - .8 * M, c[2] - .2 * M, q[:, 2])
        f = L.get('flews', 0)
        if f:                                                                                                                         # the lips' hanging corners drawn up, the line between them flatter
            side = ss(.10 * M, .34 * M, q[:, 0]); reach = ss(n[2] - .10 * M, c[2], q[:, 2]); at = np.exp(-((q[:, 1] - (c[1] - .30 * M)) / (.42 * M)) ** 2); Q[:, 2] += f * M * .55 * side * reach * at * ss(hinge[1] + .1 * M, c[1], q[:, 1])
        return Q
    P = warp(P); S['lip'] = [Vector(x) for x in warp(np.array([tuple(p) for p in S['lip']]))] if len(S.get('lip', [])) else []; c = warp(c[None])[0]
    at = [int(np.argmin(np.linalg.norm(P - np.array(x), axis=1))) for x in S['lip']]                                                    # the lips' own points, to follow them
    give(o, P); P, N = grab(o); T = BVHTree.FromPolygons([Vector(p) for p in P], [tuple(p.vertices) for p in o.data.polygons if p.material_index == 0]); on = lambda p: np.array(T.find_nearest(Vector(p))[0])
    E = lambda x, y, z: on(e + V3(x, y, z) * M)

    # --- what lies under the skin. Each: a line on the skin, how broad, how high
    lip = np.array([(P[a], P[b]) for a, b in zip(at, at[1:])] if at else [s for s in lips(o)]); dl = np.full(len(P), 9.)
    for a, b in lip: dl = np.minimum(dl, seg(P, a, b)[0])
    q = X(P); H = np.zeros(len(P))
    def stroke(a, b, r, h, ease=0):
        nonlocal H
        d, t = seg(q, a, b); H += h * np.exp(-(d / (r * M)) ** 2) * (1 - ease * t)
    ex = e[0] / M; arch = on(V3(ear[0] + .06 * M, ear[1] - .10 * M, e[2] - .10 * M)); stopz = on(V3(0, e[1] - .02 * M, e[2] + .05 * M)); top = on(V3(0, e[1] + .85 * M, ear[2]))
    stroke(stopz, top, .075, -L['furrow'], .7); stroke(on(V3(.05 * M, e[1] - .10 * M, e[2])), stopz, .14, -L['stop'])
    stroke(E(-.16, .02, .20), E(.05, .06, .21), .11, L['brow'])
    stroke(E(.10, .10, -.24), arch, .10, L['zygo']); stroke(E(.16, .34, .12), on(V3(ear[0], ear[1] - .30 * M, e[2] + .30 * M)), .17, -.022)
    stroke(E(-.10, -.30, -.26), E(.02, .02, -.36), .11, -L['under']); stroke(E(.0, .10, -.40), on(V3(ear[0], c[1] + .28 * M, c[2] + .40 * M)), .10, -.012)
    stroke(on(V3(.20 * M, n[1] + .22 * M, n[2] + .01 * M)), E(-.22, -.18, -.06), .065, L['bridge']); stroke(on(V3(.30 * M, n[1] + .25 * M, n[2] - .10 * M)), E(-.14, -.26, -.18), .075, -L['bridge'] * .9)
    jaw = on(V3(ear[0] + .1 * M, (hinge[1] + c[1]) / 2 + .02 * M, (hinge[2] + c[2]) / 2)); stroke(jaw, on(V3(ear[0] + .1 * M, hinge[1] + .05 * M, hinge[2])), .30, L['cheek'])
    side = on(V3(.6 * M, n[1] + .28 * M, c[2] + .20 * M)); stroke(side, on(V3(.6 * M, n[1] + .50 * M, c[2] + .22 * M)), .13, L['pad'])                      # where the whiskers grow
    back = on(c + V3(.05, .10, .05) * M); stroke(on(c + V3(.05, .03, .02) * M), on(c + V3(.05, .16, .10) * M), .040, -.016); stroke(on(c + V3(.05, .02, .13) * M), on(c + V3(.05, .20, .20) * M), .060, .010)   # the fold at the corner of the mouth
    # the lips: a rounded edge, and a shallow groove above and below it
    H += .010 * np.exp(-((dl - .035 * M) / (.022 * M)) ** 2) - .008 * np.exp(-((dl - .095 * M) / (.030 * M)) ** 2)
    P = P + N * (H * M * skin * face * notear * clear * ss(0, .03 * M, dl))[:, None]; give(o, P)
    S['lip'] = [Vector(P[i]) for i in at]; back = L.get('teeth', 0)
    if back:                                                                                                                        # teeth set back behind the lips
        P, _ = grab(o); m = np.zeros(len(P), bool)
        for p in o.data.polygons:
            if p.material_index in (2, 3): m[list(p.vertices)] = True
        w = m * ss(c[1], c[1] - .4 * M, P[:, 1]); P[:, 1] += w * back * M; P[:, 0] *= 1 - w * back * 1.6; give(o, P)
    tucked(o, M)

def tucked(o, M):
    """Nothing of the mouth's inside shows through the skin of the chin or cheeks."""
    P, N = grab(o); T = BVHTree.FromPolygons([Vector(p) for p in P], [tuple(p.vertices) for p in o.data.polygons if p.material_index == 0]); skin = coat_only(o); inner = sorted({v for p in o.data.polygons if p.material_index in (1, 2, 3) for v in p.vertices if not skin[v]}); n = 0
    for i in inner:
        c = Vector(P[i])
        for _ in range(3):
            h = T.find_nearest(c); d = (c - h[0]).dot(h[1])
            deep = .055 if h[1].z < -.3 else .020
            if d < -deep * .95 * M or (c - h[0]).length > .30 * M: break
            c = h[0] - h[1] * (deep * M)
        if (c - Vector(P[i])).length > 1e-6 and (h[1].z < -.3 or d > .001 * M): P[i] = c; n += 1
    give(o, P); print('HEAD tucked', n)

NOSE = {}
def pad_of(breed, S): w, up, dn = LOOK[breed]['nose']; k = S['muzzle'] / .085; return w / 1000 * k, up / 1000 * k, dn / 1000 * k

def nose_marks(x, z, W, up, dn):
    """At x across and z up from the nose's middle: how much of it's leather (0..1), how deep in a nostril (0..1), and the line down to the lip (0..1)."""
    a = np.abs(x) / W; b = np.where(z > 0, z / up, z / dn); low = ss(0, -1, b)
    d = (a / (1 - .34 * low ** 1.5)) ** 2.3 + np.abs(b) ** 2.3; leather = ss(1.10, .90, d)
    # a nostril: a round hole, its slit curling out and down round the wing
    pts = [(.40, .06, .200), (.50, -.12, .165), (.66, -.30, .110), (.84, -.36, .075), (.97, -.28, .055)]; hole = np.zeros_like(a)
    for (x0, y0, r0), (x1, y1, r1) in zip(pts, pts[1:]):
        t = np.clip(((a - x0) * (x1 - x0) + (b - y0) * (y1 - y0)) / ((x1 - x0) ** 2 + (y1 - y0) ** 2), 0, 1); r = r0 + (r1 - r0) * t; hole = np.maximum(hole, ss(1.35, .55, np.hypot(a - x0 - (x1 - x0) * t, b - y0 - (y1 - y0) * t) / r) * (1 - .45 * ss(.5, 1, a)))
    line = np.exp(-(a / .055) ** 2) * ss(.05, -.35, b) * ss(-3.4, -2.9, b); wing = np.exp(-((a - .70) / .22) ** 2 - ((b - .02) / .34) ** 2)
    return leather, hole, line, wing

def nose(o, S, breed):
    """The nose, cut into the end of the muzzle."""
    n = np.array(S['nose']); S['muzzle'] = M = S['eyes'][0].at.y - n[1]; W, up, dn = pad_of(breed, S); c = n + V3(0, .004, -.30 * dn); S['pad'] = [float(c[1]), float(c[2]), W, up, dn]; fr = c[1] + 1.05 * W
    ci = o.data.materials.find('Coat'); near = lambda q: abs(q[0]) < 1.35 * W and c[2] - 2.6 * dn < q[2] < c[2] + 1.9 * up and q[1] < fr
    # what nostrils it came with are filled first
    me = o.data; m = np.zeros(len(me.vertices), bool)
    for p in me.polygons:
        if p.material_index == ci: m[list(p.vertices)] = True
    lipd = edge_of(o, S)
    def dlip(P):
        d = np.full(len(P), 9.)
        for a, b in lipd: d = np.minimum(d, seg(P, a, b)[0])
        return d
    P, N = grab(o); w = m * ss(1.5 * W, 1.1 * W, np.abs(P[:, 0])) * ss(fr + .25 * W, fr - .15 * W, P[:, 1]) * ss(c[2] - 1.9 * dn, c[2] - 1.1 * dn, P[:, 2]) * ss(c[2] + 1.9 * up, c[2] + 1.0 * up, P[:, 2]) * ss(.002, .006, dlip(P)); E = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', E); E = E.reshape(-1, 2); deg = np.maximum(np.bincount(E.ravel(), minlength=len(P)), 1)[:, None]
    for _ in range(60): z = np.zeros_like(P); np.add.at(z, E[:, 0], P[E[:, 1]]); np.add.at(z, E[:, 1], P[E[:, 0]]); P = P + (z / deg - P) * (.5 * w)[:, None]
    P[:, 1] -= w * .06 * W; give(o, P)
    swap = o.data.materials.find('Coat')
    for r in (.13, .13, .085): finer(o, ci, (lambda q, r=r: near(q) and (r > .1 or (abs(q[0]) < 1.05 * W and c[2] - 1.1 * dn < q[2] < c[2] + .6 * up))), r * W)
    P, N = grab(o); m = np.zeros(len(P), bool)
    for p in o.data.polygons:
        if p.material_index == ci: m[list(p.vertices)] = True
    lipd = edge_of(o, S); x, z = P[:, 0], P[:, 2] - c[2]; leather, hole, line, wing = nose_marks(x, z, W, up, dn); ahead = ss(fr, fr - .95 * W, P[:, 1]) * m * ss(.0, .25, -N[:, 1] + .25 * (z > 0)); lp = ss(.0005, .004, dlip(P))
    out = leather * .11 + wing * leather * .085 - np.exp(-(np.abs(x) / W / .10) ** 2) * leather * ss(.3, -.3, z / up) * .05
    P = P + N * (out * W * ahead)[:, None] + V3(0, 1, .10) * ((hole * leather * .42 * W + line * .085 * W * lp) * ahead)[:, None]; give(o, P); unfolded(o, ci)

def unfolded(o, ci):
    """Any triangle turned over by all this is eased flat again."""
    me = o.data; E = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', E); E = E.reshape(-1, 2); deg = np.maximum(np.bincount(E.ravel(), minlength=len(me.vertices)), 1)[:, None]; edge = np.zeros(len(me.vertices), bool)
    for a, b in ((p.vertices, p.material_index) for p in me.polygons):
        if b != ci: edge[list(a)] = True
    for r in range(12):
        P, N = grab(o); w = np.zeros(len(P)); n = 0
        for p in me.polygons:
            if p.material_index != ci: continue
            v = list(p.vertices); m = N[v].sum(0); L = [np.linalg.norm(P[v[i]] - P[v[i - 1]]) for i in range(3)]
            if np.dot(np.array(p.normal), m) < .35 * np.linalg.norm(m) or p.area < .02 * max(L) ** 2: w[v] = 1; n += 1
        w[edge] = 0
        if not w.any(): break
        z = np.zeros_like(P); np.add.at(z, E[:, 0], P[E[:, 1]]); np.add.at(z, E[:, 1], P[E[:, 0]]); give(o, P + (z / deg - P) * .7 * w[:, None])
    print('HEAD folded', n)

def facts(o, S):
    """For the coat painter: the lids' edges, the lips' edge and where the nose is."""
    rnd = lambda q: [round(float(x), 6) for x in q]
    lids = [[rnd(e.ball(e.a * i / 12, f(e.a * i / 12), .0011 * e.k)) for i in range(-12, 13)] for e in S['eyes'] for f in (e.up, e.lo)]
    return dict(lids=lids, lipline=[[rnd(a), rnd(b)] for a, b in edge_of(o, S)], pad=S['pad'], M=S['muzzle'])

def finer(o, ci, near, longest):
    bm = bmesh.new(); bm.from_mesh(o.data); ed = {e for f in bm.faces if f.material_index == ci and near(f.calc_center_median()) for e in f.edges if e.calc_length() > longest}
    bmesh.ops.subdivide_edges(bm, edges=list(ed), cuts=1, smooth=0); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    ok = lambda f: f.material_index == ci and near(f.calc_center_median()); bmesh.ops.beautify_fill(bm, faces=[f for f in bm.faces if ok(f)], edges=[e for e in bm.edges if len(e.link_faces) == 2 and all(ok(f) for f in e.link_faces)])
    for f in bm.faces: f.smooth = True
    bm.to_mesh(o.data); bm.free(); o.data.update()
