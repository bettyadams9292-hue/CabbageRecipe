"""Blender: the back legs' joints where a dog's are. The knee is just inside the front of the leg, level with the bottom of the flank, and the hip
well back under the rump, so thigh and shin come out about as long as each other and fold shut when it sits. Then the skin over them follows."""
import bpy
from mathutils import Vector

#                  hip (y, z)      knee (y, z)
JOINTS = dict(german_shepherd=((.272, .455), (.213, .276)), malinois=((.195, .445), (.150, .275)), rottweiler=((.290, .462), (.248, .283)), cane_corso=((.298, .487), (.262, .303)),
              staffie=((.179, .289), (.157, .178)), pit_bull=((.217, .372), (.190, .238)), xl_bully=((.266, .377), (.233, .216)))

def sm(a, b, x): t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t)

def fix(o, sk, breed):
    hip, knee = JOINTS[breed]; k = sk.data.bones['pelvis'].head_local.z / .466
    for x in bpy.context.selected_objects: x.select_set(False)
    hidden = sk.hide_get(); sk.hide_set(False); bpy.context.view_layer.objects.active = sk; sk.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); E = sk.data.edit_bones
    for s in 'LR':
        th, sh = E['thigh_' + s], E['shin_' + s]; th.use_connect = sh.use_connect = False
        th.head = Vector((th.head.x, hip[0], hip[1])); sh.head = Vector((sh.head.x, knee[0], knee[1])); th.tail = sh.head
    bpy.ops.object.mode_set(mode='OBJECT'); sk.select_set(False); sk.hide_set(hidden); weigh(o, sk, k)

def weigh(o, sk, k):
    me = o.data; B = sk.data.bones; G = {g.name: g.index for g in o.vertex_groups}; name = {i: n for n, i in G.items()}
    for n in ('pelvis',) + tuple(a + s for a in ('thigh_', 'shin_', 'hock_', 'hindpaw_') for s in 'LR'):
        if n not in G: g = o.vertex_groups.new(name=n); G[n] = g.index; name[g.index] = n
    W = [{name[g.group]: g.weight for g in v.groups if g.weight > 1e-4} for v in me.vertices]; new = {}
    hip, knee, hock = (B[n].head_local for n in ('thigh_L', 'shin_L', 'hock_L')); f, t = (knee - hip).normalized(), (hock - knee).normalized(); n = (f + t); n.x = 0; n.normalize()
    rump = max(v.co.y for v, w in zip(me.vertices, W) if abs(v.co.x) > .055 * k and hip.z - .12 * k < v.co.z < hip.z)
    for v, w in zip(me.vertices, W):
        c = v.co; s = 'L' if c.x > 0 else 'R'; low = ('shin_' + s, 'hock_' + s, 'hindpaw_' + s)
        hind = sum(w.get(a, 0) for a in ('thigh_' + s,) + low); tail = sum(x for a, x in w.items() if a[:4] == 'tail'); trunk = sum(w.get(a, 0) for a in ('pelvis', 'spine1', 'spine2'))
        if hind + trunk + tail < .5 or c.y < knee.y - .14 * k: continue
        if hind < .02 and c.z > hip.z + .10 * k: continue
        w = dict(w); x = abs(c.x)
        if tail and hind + trunk > .02:                                      # the rump isn't tail
            cut = tail * sm(.030 * k, .052 * k, x)
            for a in list(w):
                if a[:4] == 'tail': w[a] *= 1 - cut / tail
            tail -= cut
        rest = 1 - tail - sum(x_ for a, x_ in w.items() if a not in ('pelvis', 'spine1', 'spine2', 'thigh_' + s) + low and a[:4] != 'tail')
        # Off the trunk: from a line across the top of the thigh down; the flank in front of it and the groin between stay with the body.
        d = (hip.z + .035 * k + (c.y - hip.y) * -.25) - c.z
        leg = sm(-.045 * k, .085 * k, d) * sm(knee.y - .075 * k, knee.y + .02 * k, c.y + max(0, hip.z - .09 * k - c.z) * .9) * sm(.004 * k, .040 * k, x + max(0, knee.z - c.z) * 3)
        if c.z < knee.z - .05 * k: leg = max(leg, 1 if hind > .3 else leg)
        # Thigh to shin across the knee: a crisp cap in front, a wide soft fold behind.
        q = c - knee; q.x = 0; back = max(0, q.y); soft = .024 * k + .38 * back; shin = sm(-soft, soft, q.dot(n))
        old = sum(w.get(a, 0) for a in low); part = {a: w.get(a, 0) / old for a in low} if old > .02 else {low[0]: 1, low[1]: 0, low[2]: 0}
        body = {a: w.get(a, 0) for a in ('pelvis', 'spine1', 'spine2')}; tb = sum(body.values())
        if tb < .02: body = dict(pelvis=1, spine1=0, spine2=0); tb = 1
        for a in body: w[a] = rest * (1 - leg) * body[a] / tb
        w['thigh_' + s] = rest * leg * (1 - shin)
        for a in low: w[a] = rest * leg * shin * part[a]
        new[v.index] = w
    near = {i: [] for i in new}
    for e in me.edges:
        a, b = e.vertices
        if a in near: near[a].append(b)
        if b in near: near[b].append(a)
    for _ in range(4):                                                      # no hard lines
        out = {}
        for i, w in new.items():
            if not near[i]: out[i] = w; continue
            t = {a: x * .5 for a, x in w.items()}; m = .5 / len(near[i])
            for j in near[i]:
                for a, x in new.get(j, W[j]).items(): t[a] = t.get(a, 0) + x * m
            out[i] = t
        new = out
    for i, w in new.items():
        for g in list(me.vertices[i].groups):
            if name[g.group] not in w: o.vertex_groups[g.group].remove([i])
        top = sorted(w.items(), key=lambda x: -x[1])[:4]; s = sum(x for _, x in top)
        for a, x in w.items():
            if (a, x) in top and x > 1e-3: o.vertex_groups[G[a]].add([i], x / s, 'REPLACE')
            elif a in G: o.vertex_groups[G[a]].remove([i])

def folded(o, sk, solver, pose, apply, full=.014):
    """What the skin over a shut back leg should look like that bending it alone doesn't give: no pinches, the thigh kept full. Two shapes, fold_L
    and fold_R, which the game brings in as each knee shuts. Returns how open the knee is stood up and sat, in degrees."""
    import math, numpy as np
    from mathutils import Matrix
    me = o.data; k = solver.k; n = len(me.vertices); rest = np.empty(n * 3); me.vertices.foreach_get('co', rest); rest = rest.reshape(-1, 3)
    names = {g.index: g.name for g in o.vertex_groups}; idx = {b.name: i for i, b in enumerate(sk.data.bones)}; W = np.zeros((n, len(idx)))
    for v in me.vertices:
        for g in v.groups:
            if names[g.group] in idx: W[v.index, idx[names[g.group]]] = g.weight
    W /= np.maximum(1e-6, W.sum(1, keepdims=True))
    apply(sk, solver.solve(*pose)); M = np.array([np.array(solver._m[b.name] @ solver.rest[b.name].inverted() if b.name in solver._m else Matrix()) for b in sk.data.bones])
    T = np.einsum('vb,bij->vij', W, M); at = np.einsum('vij,vj->vi', T[:, :3, :3], rest) + T[:, :3, 3]
    # Smoothed as it's bent, with the bumps it has standing put back.
    E = np.array([e.vertices[:] for e in me.edges]); deg = np.bincount(E.ravel(), minlength=n).astype(float); deg[deg == 0] = 1
    def even(p, times):
        for _ in range(times):
            q = p[:, None] if p.ndim == 1 else p; s = np.stack([np.bincount(E[:, 0], q[E[:, 1], i], n) + np.bincount(E[:, 1], q[E[:, 0], i], n) for i in range(q.shape[1])], 1) / deg[:, None]; p = p * .45 + (s[:, 0] if p.ndim == 1 else s) * .55
        return p
    hind = sum(W[:, idx[a + s]] for a in ('thigh_', 'shin_') for s in 'LR'); hinge = np.zeros(n)
    for s in 'LR':
        a, b, c = W[:, idx['thigh_' + s]], W[:, idx['shin_' + s]], W[:, idx['pelvis']] + W[:, idx['spine1']] + W[:, idx['spine2']]; hinge += 4 * a * b + 3.2 * a * c
    hinge = np.clip(even(np.clip(hinge, 0, 1), 10) * 1.6, 0, 1)
    tiny = np.linalg.norm(rest[E[:, 0]] - rest[E[:, 1]], axis=1).mean(); times = int(min(60, max(14, (.022 * k / tiny) ** 2)))
    detail = rest - even(rest, times); D = np.einsum('vij,vj->vi', T[:, :3, :3], detail); L = np.linalg.norm(detail, axis=1, keepdims=True); D *= L / np.maximum(1e-9, np.linalg.norm(D, axis=1, keepdims=True))
    want = at + (even(at, times) + D - at) * hinge[:, None]
    # The thigh's muscle bunches as it shuts, the more towards its middle and its outside.
    for s, g in (('L', 1), ('R', -1)):
        a, b = solver.P['thigh_' + s], solver.P['shin_' + s]; d = np.array(b - a); u = np.clip(((want - np.array(a)) @ d) / (d @ d), -.4, 1.3); w = np.clip(W[:, idx['thigh_' + s]] * 1.15, 0, 1) * np.exp(-((u - .55) / .42) ** 2)
        out = want - (np.array(a) + np.clip(u, 0, 1)[:, None] * d); out /= np.maximum(1e-6, np.linalg.norm(out, axis=1, keepdims=True)); out[:, 0] = np.where(out[:, 0] * g > 0, out[:, 0] * 1.5, out[:, 0] * .2); want = want + even(out * (w * full * k)[:, None], 6)
    want[:, 2] = np.where((want[:, 2] < .002) & (at[:, 2] > want[:, 2]), np.minimum(at[:, 2], .002), want[:, 2])
    back = np.einsum('vij,vj->vi', np.linalg.inv(T[:, :3, :3] + np.eye(3) * 1e-6), want - at); far = np.linalg.norm(back, axis=1); back *= np.minimum(1, .05 * k / np.maximum(1e-9, far))[:, None]
    def knee(P): a, b, c = (P[x] for x in ('thigh_L', 'shin_L', 'hock_L')); return math.degrees((a - b).angle(c - b))
    return {s: np.where((rest[:, 0] * g > 0)[:, None], back, 0) for s, g in (('L', 1), ('R', -1))}, [round(knee(solver.h), 1), round(knee(solver.P), 1)]

# How each breed sits: how steep its back gets, how rounded it is against the shepherd's, how far ahead its front paws go.
SITS = dict(malinois=dict(steep=-60, hunch=-22, reach=.03), rottweiler=dict(steep=-52, hunch=0, reach=.008), cane_corso=dict(steep=-53, hunch=-5, reach=.012),
            staffie=dict(steep=-53, hunch=-5, reach=.012), pit_bull=dict(steep=-55, hunch=-7, reach=.013), xl_bully=dict(steep=-51, hunch=-2, reach=.008))

def midline(o):
    """Unity takes four bones a point. Down the middle, both shoulder blades pull alike and it was the neck that got dropped, which left a spike there when the
    neck moved. Where there are too many, the nearer blade takes both shares, as it does for the skin beside it."""
    G = {g.name: g.index for g in o.vertex_groups}; l, r = G['scapula_L'], G['scapula_R']; n = 0
    for v in o.data.vertices:
        w = {g.group: g.weight for g in v.groups if g.weight > 1e-4}
        if len(w) < 5 or l not in w or r not in w: continue
        a, b = (l, r) if w[l] >= w[r] else (r, l); o.vertex_groups[a].add([v.index], w[a] + w[b], 'REPLACE'); o.vertex_groups[b].remove([v.index]); n += 1
    print('MIDLINE', n)

def measure(o, sk, breed=''):
    """How far its seat is from its hip, sat up, and how low its breastbone hangs, for doganim."""
    from mathutils import Matrix; import math
    k = sk.data.bones['pelvis'].head_local.z / .466; hip = sk.data.bones['thigh_L'].head_local; name = {g.index: g.name for g in o.vertex_groups}; R = Matrix.Rotation(math.radians(-58), 3, 'X'); seat, keel = [], []
    for v in o.data.vertices:
        w = {name[g.group]: g.weight for g in v.groups}; tail = sum(x for a, x in w.items() if a[:4] == 'tail'); trunk = sum(w.get(a, 0) for a in ('pelvis', 'spine1', 'spine2', 'chest'))
        if tail < .1 and w.get('pelvis', 0) + w.get('thigh_L', 0) + w.get('thigh_R', 0) > .8 and v.co.z > hip.z - .11 * k and v.co.y > hip.y: seat.append((R @ (v.co - Vector((v.co.x, hip.y, hip.z)))).z)
        if abs(v.co.x) < .03 * k and hip.y - .46 * k < v.co.y < hip.y - .18 * k and trunk + sum(w.get('scapula_' + s, 0) for s in 'LR') > .5: keel.append(v.co.z)
    seat.sort(); keel.sort(); return dict(seat=-seat[len(seat) // 50], keel=keel[len(keel) // 100], **SITS.get(breed, {}))
