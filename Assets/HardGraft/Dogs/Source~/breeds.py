"""Blender: other breeds out of the shepherd (its licence, CC BY 4.0, allows it): where every point of the shepherd goes on
each one. Everything is built on the shepherd first (mouth, teeth, puppy and snarl shapes, straps), then moved over, so a
breed keeps the lot. Distances are the shepherd's own metres; `size` is applied last."""
import math
from mathutils import Vector, Matrix

def sm(a, b, v):
    t = max(0.0, min(1.0, (v - a) / (b - a))) if a != b else float(v >= a)
    return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t

# muzzle: how much shorter, wider and deeper. skull / cheek: wider. neck, chest, loin, rump: wider. deep: chest lower.
# leg: length; bone: thickness; level: the back end lifted (a shepherd slopes); hock: back legs brought in under it.
# ear: length, and bend (0 up, about 2.4 hanging). tail: thickness and length.
SHAPES = {
    'cane_corso': dict(muzzle=(.32, 1.18, 1.34), skull=1.20, cheek=.012, neck=1.16, chest=1.22, loin=1.16, rump=1.16, deep=.012, leg=1.02, bone=1.28, level=.040, hock=.035, ear=(.70, 3.0), tail=(.60, .85), size=1.06),
    'rottweiler': dict(muzzle=(.34, 1.16, 1.28), skull=1.24, cheek=.015, neck=1.20, chest=1.28, loin=1.24, rump=1.22, deep=.020, leg=.94, bone=1.30, level=.036, hock=.030, ear=(.68, 3.1), tail=(.62, .80), size=1.02),
    'pit_bull': dict(muzzle=(.34, 1.16, 1.26), skull=1.30, cheek=.018, neck=1.10, chest=1.24, loin=1.02, rump=1.10, deep=.006, leg=.94, bone=1.16, level=.040, hock=.030, ear=(.42, .25), tail=(.48, .74), size=.80),
    'xl_bully': dict(muzzle=(.40, 1.30, 1.36), skull=1.46, cheek=.026, neck=1.36, chest=1.56, loin=1.34, rump=1.34, deep=.026, leg=.76, bone=1.52, level=.036, hock=.028, ear=(.40, .30), tail=(.58, .72), size=.94),
    'malinois': dict(muzzle=(.02, .94, .96), skull=.98, cheek=0, neck=.86, chest=.96, loin=.96, rump=.92, deep=-.012, leg=1.05, bone=.92, level=.040, hock=.032, ear=(.96, 0), tail=(.62, .95), size=.97),
    'staffie': dict(muzzle=(.42, 1.22, 1.28), skull=1.42, cheek=.026, neck=1.22, chest=1.42, loin=1.14, rump=1.20, deep=.016, leg=.80, bone=1.28, level=.038, hock=.028, ear=(.52, 2.3), tail=(.48, .72), size=.72),
}
FORE = ('upperarm', 'forearm', 'pastern', 'toes'); HIND = ('thigh', 'shin', 'hock', 'hindpaw')

class Morph:
    def __init__(self, breed, sk, S, line):
        self.P = SHAPES[breed]; self.S = S; self.line = line
        self.h = {b.name: Vector(b.head_local) for b in sk.data.bones}; self.t = {b.name: Vector(b.tail_local) for b in sk.data.bones}
        self.low = 0; self.low = min(self(Vector((s * .1, y, 0)), {'toes_L' if s > 0 else 'toes_R': 1.0}, False).z for s in (1, -1) for y in (-.25,))

    def bodywide(self, y):
        P = self.P
        w = mix(P['neck'], P['chest'], sm(-.30, -.20, y)); w = mix(w, P['loin'], sm(-.10, .06, y)); return mix(w, P['rump'], sm(.10, .20, y))

    def height(self, z):
        """Legs longer or shorter under the elbow; the trunk rides on them."""
        k = self.P['leg']; top = .30
        return z * k if z < top else z + top * (k - 1)

    def seg(self, v, names, s):
        best = None
        for b in names:
            a, c = self.h[b + s], self.t[b + s]; d = c - a; u = max(0, min(1, (v - a).dot(d) / d.length_squared)); q = a + d * u; L = (v - q).length
            if best is None or L < best[0]: best = (L, q)
        return best[1]

    def __call__(self, v, w=None, scaled=True):
        P = self.P; w = w or {}; p = v.copy(); h = self.h; s = '_L' if v.x >= 0 else '_R'; side = 1 if v.x >= 0 else -1
        head = max(w.get('head', 0) + w.get('jaw', 0) + w.get('tongue', 0) + w.get('ear1' + s, 0) + w.get('ear2' + s, 0), 0)
        if not w: head = sm(-.30, -.34, v.y) * sm(.60, .64, v.z)
        ear = min(1, w.get('ear1' + s, 0) + w.get('ear2' + s, 0))
        # ---- the head
        if head > 0:
            q = v.copy(); cy = self.S['corner_y'] + .012; short, wide, deep = P['muzzle']
            t = max(0, cy - v.y); mz = sm(cy + .012, cy - .035, v.y)
            q.y += t * short
            f = sm(cy - .03, self.S['front_y'], v.y); q.x *= mix(mix(1, P['skull'], sm(-.29, -.33, v.y)), wide * (1 + (wide - 1) * .35 * f), mz)      # squarer to the nose
            l = self.line(max(v.y, self.S['front_y'] - .03)); q.z = v.z + (v.z - l) * (deep * (1 + (deep - 1) * .55 * f) - 1) * mz + mz * t * -.10 * (P['muzzle'][0] > .1)
            # jaw muscle, and a skull that's flatter on top
            ck = math.exp(-((v.y + .350) / .030) ** 2 - ((v.z - .672) / .034) ** 2) * sm(.012, .045, abs(v.x)); q.x += side * P['cheek'] * ck
            top = sm(.745, .775, v.z) * (1 - ear) * (P['skull'] > 1.05); q.z -= .010 * top
            # ears: shorter, then rolled over from half way up, out and down beside the cheek
            if ear > 0:
                a = h['ear1' + s]; ax = (self.t['ear2' + s] - a).normalized(); d = (v - a).dot(ax)
                k, bend = P['ear']
                if d > 0:
                    base = a + (q - v).dot(Vector((1, 0, 0))) * Vector((1, 0, 0)); off = (v - a) - ax * d; d2 = d * k; n = 24; pos = Vector(); cur = ax.copy(); L = .115 * k
                    out = Vector((0, 1, 0)) * side           # turning about front-to-back tips it outwards
                    R = Matrix.Identity(3); step = d2 / n
                    for i in range(n):
                        u = step * (i + .5) / L; ang = bend * sm(.05, .50, u) * 1.0
                        R = Matrix.Rotation(ang, 3, out); pos += (R @ ax) * step
                    fwd = Vector((0, -.030 * sm(.3, 1, d2 / L), 0)) if bend > 1 else Vector()
                    e = a + pos + R @ (off * mix(1, (.9 + .1 * k), ear)) + fwd; e.x += side * (P['skull'] - 1) * abs(a.x) ; e.z -= .008 * (P['skull'] > 1.05)
                    q = q.lerp(e, sm(0, .012, d) * ear)
            p = p.lerp(q, min(1, head))
        # ---- the trunk and neck
        trunk = 1 - min(1, head); lw = 0
        if trunk > 0:
            q = v.copy(); q.x *= self.bodywide(v.y)
            q.z -= P['deep'] * sm(.44, .34, v.z) * math.exp(-((v.y + .12) / .13) ** 2)
            hind = v.y > .02; names = HIND if hind else FORE
            lw = min(1, sum(w.get(n + s, 0) for n in names)); lw *= sm(.44, .26, v.z) if hind else sm(.42, .27, v.z)      # fading out up the shoulder and thigh, so no ledge
            if lw > 0:                                            # legs: thicker about the bone, stood as wide as the body
                c = self.seg(v, names, s); g = c.copy(); g.x *= mix(self.bodywide(v.y), 1 + (self.bodywide(v.y) - 1) * 1.15, sm(.3, .1, v.z))
                bone = P['bone']; e = g + Vector(((v.x - c.x) * bone, (v.y - c.y) * mix(1, bone, .8), v.z - c.z)); q = q.lerp(e, lw)
            p = p.lerp(q, trunk)
        tw = sum(w.get('tail%d' % i, 0) for i in range(1, 5))
        if tw > 0:
            best = None; run = 0; total = sum((self.t['tail%d' % i] - h['tail%d' % i]).length for i in range(1, 5))
            for i in range(1, 5):
                a, c = h['tail%d' % i], self.t['tail%d' % i]; d = c - a; u = max(0, min(1, (v - a).dot(d) / d.length_squared)); r = a + d * u; L = (v - r).length
                if best is None or L < best[0]: best = (L, r, (run + d.length * u) / total)
                run += d.length
            r, f = best[1], best[2]; thin = P['tail'][0] * mix(1.25, .55, f); q = r + (v - r) * mix(1, thin, sm(0, .15, f))
            q = h['tail1'] + (q - h['tail1']) * P['tail'][1]; p = p.lerp(q, min(1, tw))
        # ---- stood up level, hocks in under it, on its own length of leg
        p.y -= P['hock'] * sm(.20, .34, v.y) * sm(.36, .18, v.z) * (1 - min(1, tw))
        z = self.height(p.z); up = P['level'] * sm(-.08, .20, v.y); p.z = z + up * sm(.02, .40, v.z) if tw < .5 else z + P['level'] - (1 - P['leg']) * 0
        p.z -= self.low
        return p * P['size'] if scaled else p

    def bones(self, sk):
        """The skeleton moved the same way: each joint goes where the flesh round it went."""
        import bpy
        new = {}
        for b in sk.data.bones:
            n = b.name; w = {n: 1.0}
            if n in ('root', ): new[n] = (Vector(b.head_local), Vector(b.tail_local)); continue
            pn = b.parent.name if b.parent else n
            hw = {pn: .5, n: .5} if pn != 'root' else w
            new[n] = (self(Vector(b.head_local), hw if not n.startswith('ear1') else {'head': 1.0}), self(Vector(b.tail_local), w))
        # a child starts where its parent ends if it did before
        for b in sk.data.bones:
            if b.parent and (Vector(b.head_local) - Vector(b.parent.tail_local)).length < 1e-4 and b.parent.name in new and b.name != 'root': new[b.parent.name] = (new[b.parent.name][0], new[b.name][0])
        for x in bpy.context.selected_objects: x.select_set(False)
        bpy.context.view_layer.objects.active = sk; sk.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
        for n, (a, c) in new.items():
            e = sk.data.edit_bones[n]; e.head = a; e.tail = c; e.align_roll(Vector((1, 0, 0)))
        bpy.ops.object.mode_set(mode='OBJECT')

    def settle(self, o, ws):
        """Short hair: the shepherd's ruff, feathering and ear tufts smoothed away. How far each point goes, the same for every shape."""
        import numpy as np
        me = o.data; n = len(me.vertices); co = np.empty(n * 3); me.vertices.foreach_get('co', co); co = co.reshape(n, 3)
        e = np.empty(len(me.edges) * 2, int); me.edges.foreach_get('vertices', e); e = e.reshape(-1, 2)
        # Points split along a skin seam or the lips are one point here, or the seams would open.
        _, one = np.unique(np.round(co * 2e4).astype(int), axis=0, return_inverse=True); one = one.ravel(); m = one.max() + 1
        c = np.zeros((m, 3)); c[one] = co; k = np.zeros(m)
        for i, w in enumerate(ws):
            head = w.get('head', 0) + w.get('jaw', 0) + w.get('tongue', 0); ear = sum(w.get('ear%d_%s' % (a, b), 0) for a in (1, 2) for b in 'LR'); feet = sum(w.get(a + b, 0) for a in ('toes', 'hindpaw', 'pastern', 'hock') for b in ('_L', '_R'))
            k[one[i]] = max(0, 1 - head * 1.6 - ear - feet) + ear * .30 * (self.P['ear'][1] > 1)
        a, b = one[e[:, 0]], one[e[:, 1]]; good = a != b; a, b = a[good], b[good]; cnt = np.bincount(a, minlength=m) + np.bincount(b, minlength=m); cnt[cnt == 0] = 1
        q = c.copy()
        for step in range(28):
            for lam in (.55, -.50 if step % 2 else 0):          # smoothed, and most of the lost bulk given back
                if not lam: continue
                s = np.stack([np.bincount(a, q[b, j], m) + np.bincount(b, q[a, j], m) for j in range(3)], 1) / cnt[:, None]
                q = q + (s - q) * (lam * k)[:, None]
        return (q - c)[one]

    def mesh(self, o):
        """Every shape of a mesh (its plain one, puppy and snarl) moved over."""
        names = [g.name for g in o.vertex_groups]; ws = [{names[g.group]: g.weight for g in v.groups} for v in o.data.vertices]
        strap = 'jaw' not in names
        keys = o.data.shape_keys
        base = [v.co.copy() for v in o.data.vertices]
        for k in (keys.key_blocks if keys else []):
            co = [d.co.copy() for d in k.data]
            for d, c, w in zip(k.data, co, ws): d.co = self(c, w)
        for v, c, w in zip(o.data.vertices, base, ws): v.co = self(c, w)
        if strap: return
        d = self.settle(o, ws)
        for k in (keys.key_blocks if keys else []):
            for p, x in zip(k.data, d): p.co = p.co + Vector(x)
        for v, x in zip(o.data.vertices, d): v.co = v.co + Vector(x)
