"""Blender: every movement a dog makes, worked out for the shared skeleton, so each breed's feet land where its own legs
reach. Pose = a dict of numbers; solve() turns it into bones (spine by angles, legs by two-bone IK to the paws)."""
import bpy, math
from mathutils import Vector, Matrix, Quaternion

pi, tau = math.pi, math.tau
rad = math.radians
def sm(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t
def Rx(a): return Matrix.Rotation(a, 3, 'X')   # + is nose down (the dog faces -Y)
def Ry(a): return Matrix.Rotation(a, 3, 'Y')
def Rz(a): return Matrix.Rotation(a, 3, 'Z')

LEGS = ('FL', 'FR', 'HL', 'HR')
REST = dict(dx=0, dy=0, dz=0, pitch=0, roll=0, yaw=0,          # the body, in metres and degrees; dy + is forward
            # earL, earR: that ear only; tw: the hips rolled against the shoulders
            sp=0, sy=0, neck=0, necky=0, head=0, heady=0, headr=0,   # spine arch, spine bend, neck and head down / round / tilt
            jaw=0, tongue=0, ear=0, earL=0, earR=0, tw=0, tail=0, taily=0, tailc=0, snarl=0,
            seat=0, keel=0, tlie=0, tcurl=0)    # sat on its rump, lying on its breastbone, tail along the ground (all 0..1); the tail's curl round to one side, degrees a joint
FOOT = dict(f=0, u=0, s=0, a=0, b=0, r=0, fl=0, o=0, ko=0)   # fl: the hock laid on the ground (0..1); o: toes turned out (deg); ko: knee or elbow out; forward, up, sideways (m); paw folded (deg); b: 1 = goes with the body, not the ground; r: carried round the body (deg)

class Solver:
    def __init__(self, sk, shape=None):
        self.shape = shape or dict(seat=.10, keel=.29)
        self.sk = sk; B = sk.data.bones
        self.h = {b.name: Vector(b.head_local) for b in B}; self.t = {b.name: Vector(b.tail_local) for b in B}
        self.order = [b.name for b in B if b.name not in ('ring', 'tag', 'hring')]; self.par = {b.name: b.parent.name if b.parent else None for b in B}
        self.rest = {b.name: b.matrix_local.copy() for b in B}
        self.c = Vector((0, (self.h['pelvis'].y + self.h['chest'].y) / 2, (self.h['pelvis'].z + self.h['chest'].z) / 2))
        self.legh = self.h['upperarm_L'].z + .1
        self.k = self.h['pelvis'].z / .466    # its size against the shepherd's
        self.last = {}

    def spine(self, p):
        """Where the hip and the top of the shoulder come out for a pose of the back."""
        h = self.h; body = Rz(rad(p['yaw'])) @ Ry(rad(p['roll'])) @ Rx(rad(p['pitch'])); a = rad(p['sp'])
        P = self.c + Vector((p['dx'], -p['dy'], p['dz'])) * self.k + body @ (h['pelvis'] - self.c); R = body @ Rx(-a * .5); hip = P + R @ (h['thigh_L'] - h['pelvis']); q = 'pelvis'
        for n, w in (('spine1', .3), ('spine2', .35), ('chest', .35)): P = P + R @ (h[n] - h[q]); R = R @ Rx(a * w); q = n
        self._chest = P; P = P + R @ (h['scapula_L'] - h['chest']); return hip, P + R @ Rx(-rad(p.get('sc', 0))) @ (h['upperarm_L'] - h['scapula_L'])

    def settle(self, p, feet):
        """Sat: its rump on the ground and its back as steep as its front legs are long. Lying: its breastbone on the ground."""
        k = self.k; h = self.h
        if p.get('seat', 0) > 0:
            w = p['seat']; p = {**p, 'sp': p['sp'] + self.shape.get('hunch', 0) * w}; q = dict(p); lo, hi = self.shape.get('steep', -80.0), 10.0
            for _ in range(18):
                q['pitch'] = (lo + hi) / 2; q['dz'] = 0; hip, top = self.spine(q)
                if top.z - hip.z + self.shape['seat'] > h['upperarm_L'].z - q.get('slump', .012) * k: lo = q['pitch']
                else: hi = q['pitch']
            # its shoulders come straight up over its front paws
            q['dz'] = (self.shape['seat'] - hip.z) / k; q['dy'] += (top.y - (h['toes_L'].y + (self.shape.get('reach', 0) - .004) * k - feet.get('FL', {}).get('f', 0) * k)) / k
            p = {**p, **{a: mix(p[a], q[a], w) for a in ('dz', 'dy', 'pitch')}}
        if p.get('keel', 0) > 0:                                        # its breastbone and its haunches both on the ground
            w = p['keel']; q = dict(p); lo, hi = -30.0, 15.0; low = h['chest'].z - self.shape['keel'] + p['dz'] * k; q['dz'] = 0
            for _ in range(16):
                q['pitch'] = (lo + hi) / 2; hip, _t = self.spine(q); c = self._chest.z
                if hip.z - c + low > self.shape['seat'] * q.get('haunch', .92): lo, hi = lo, q['pitch']
                else: lo = q['pitch']
            q['dz'] = (low - c) / k; p = {**p, **{a: mix(p[a], q[a], w) for a in ('dz', 'pitch')}}
        # A back leg folded under it goes by where its hip is: the hock a little in front of that, the paw flat out ahead.
        out = dict(feet); hip = None
        for l in ('HL', 'HR'):
            g = feet.get(l, {})
            if g.get('fl', 0) > 0:
                hip = hip or self.spine(p)[0]; s = l[1]; long = (h['hock_' + s] - h['hindpaw_' + s]).length + (self.t['hindpaw_' + s] - h['hindpaw_' + s]).length * .95
                at = hip.y - (.075 + g.get('under', 0)) * k - long; out[l] = {**g, 'f': mix(g.get('f', 0), (self.t['hindpaw_' + s].y - at) / k + g.get('ahead', 0), g['fl'])}
        return p, out

    def solve(self, p, feet):
        p, feet = self.settle(p, feet)
        """If the pose says how high its nose should be ('nose', m), it reaches down exactly that far."""
        if 'chin' in p:
            # Its chin on the ground: the neck goes down and out as far as that takes, sinking between its shoulders as it does, and the head stays level.
            lo, hi = 0.0, 1.9
            for _ in range(11):
                u = (lo + hi) / 2; q = dict(p); q['neck'] += 78 * min(u, 1); q['head'] -= 72 * min(u, 1); q['sink'] = .125 * u; out = self._solve(q, feet)
                if (self.P['jaw'] + self.R['jaw'] @ (self.t['jaw'] - self.h['jaw'])).z > p['chin'] * self.k: lo = u
                else: hi = u
            return out
        if 'nose' not in p: return self._solve(p, feet)
        lo, hi = 0.0, 1.0
        for _ in range(9):
            u = (lo + hi) / 2; q = dict(p); q['pitch'] += 20 * u; q['dz'] -= .10 * u; q['neck'] += 60 * u; q['head'] -= 44 * u
            out = self._solve(q, feet)
            tip = self.P['jaw'] + self.R['jaw'] @ (self.t['jaw'] - self.h['jaw'])
            if tip.z > p['nose']: lo = u
            else: hi = u
        return out

    def _solve(self, p, feet):
        h = self.h; R, P = {}, {}
        def child(n, rot=None):
            q = self.par[n]; P[n] = P[q] + R[q] @ (h[n] - h[q]); R[n] = R[q] @ rot if rot is not None else R[q].copy()
        k = self.k
        body = Rz(rad(p['yaw'])) @ Ry(rad(p['roll'])) @ Rx(rad(p['pitch']))
        off = Vector((p['dx'], -p['dy'], p['dz'])) * k
        R['root'] = Matrix.Identity(3); P['root'] = Vector((0, 0, 0))
        def onbody(v): return self.c + off + body @ (v - self.c)
        P['pelvis'] = onbody(h['pelvis']); arch = rad(p['sp']); bend = rad(p['sy'])
        tw = rad(p['tw']); R['pelvis'] = body @ Rz(-bend * .5) @ Rx(-arch * .5) @ Ry(-tw * .5)
        child('spine1', Rz(bend * .33) @ Rx(arch * .3) @ Ry(tw * .33)); child('spine2', Rz(bend * .33) @ Rx(arch * .35) @ Ry(tw * .33)); child('chest', Rz(bend * .34) @ Rx(arch * .35) @ Ry(tw * .34))
        n, ny = rad(p['neck']), rad(p['necky'])
        child('neck1', Ry(-tw * .5) @ Rz(ny * .5) @ Rx(n * .55)); P['neck1'] = P['neck1'] + Vector((0, -.35, -1)) * p.get('sink', 0) * k; child('neck2', Rz(ny * .5) @ Rx(n * .45))
        child('head', Rz(rad(p['heady'])) @ Ry(rad(p['headr'])) @ Rx(rad(p['head'])))
        for e in ('eye_L', 'eye_R'):
            if e in h: child(e)
        child('jaw', Rx(rad(p['jaw']))); child('tongue', Rx(rad(p['tongue'])))
        for s, g in (('L', 1), ('R', -1)):
            ea = p['ear'] + p['ear' + s]; e2 = p.get('_ear', p)['ear'] + p.get('_ear', p)['ear' + s]
            child('ear1_' + s, Rx(rad(-ea * .8)) @ Ry(rad(ea * .35 * g))); child('ear2_' + s, Rx(rad(-e2 * .3 - (e2 - ea) * .5)))
        for i in range(1, 5):
            q = p['_tail'][i - 1] if '_tail' in p else p      # the swing runs down it, root first
            child('tail%d' % i, Rz(rad(q['taily']) * (.3 + .2 * i)) @ Rx(-rad(q['tail'] * .7 if i == 1 else q['tail'] * .12 + q['tailc'])))   # - is up
            n = 'tail%d' % i; turn = rad(5)
            if p['tlie'] > 0:       # let go, along the ground behind it, curling to one side
                fall = min(.9, max(0, P[n].z - .038 * k) / max(.01, (self.t[n] - h[n]).length)); y = rad(q['tcurl'] * (i - .4) + q['taily'] * .3 * i)
                flat = R['pelvis'] @ Vector((0, 1, 0)); flat.z = 0; flat = Rz(y) @ (flat.normalized() if flat.length > .01 else Vector((0, 1, 0)))
                aim = Vector((flat.x, flat.y, -fall)); full = self.swing(Matrix.Identity(3) if i == 1 else R['tail%d' % (i - 1)], self.t[n] - h[n], aim)
                R[n] = R[n].to_quaternion().slerp(full.to_quaternion(), p['tlie']).to_matrix()
            # it lies along the ground, not through it
            for _ in range(34 if p['tlie'] < .5 else 0):
                if (P[n] + R[n] @ (self.t[n] - h[n])).z >= (.05 + .006 * i) * k: break
                R[n] = Rx(-turn) @ R[n] if abs((R[n] @ Vector((0, 1, 0))).x) < .8 else R[n] @ Rx(-turn)
        for leg in LEGS:
            s = leg[1]; q = {**FOOT, **feet.get(leg, {})}
            fo = Vector((q['s'] * (1 if s == 'L' else -1), -q['f'], q['u'])) * k
            wb = q['b']
            def place(v):   # a paw planted on the ground, or carried with the body
                g = (Rz(rad(q['r'])) @ v if q['r'] else v) + fo
                return g.lerp(onbody(g), wb) if wb else g
            br = Matrix.Identity(3) if not wb else Quaternion().slerp(body.to_quaternion(), wb).to_matrix()
            if leg[0] == 'F':
                sc, up, fa, pa, to = ('scapula_' + s, 'upperarm_' + s, 'forearm_' + s, 'pastern_' + s, 'toes_' + s)
                paw = br @ Rz(rad(q['r'] + q['o'] * (1 if s == 'L' else -1))) @ Rx(rad(q['a']))
                ball = place(h[to]); wrist = ball + paw @ (h[pa] - h[to])
                fwd = (h[pa].y + (0)) - (wrist.y if not wb else (body.inverted() @ (wrist - self.c - off) + self.c).y)
                child(sc, Rx(-math.atan2(fwd, .42 * k) * .55 - rad(q.get('sc', 0))))
                child(up); self.ik(P, R, up, fa, h[pa], wrist, Vector((0, 1, .1)).lerp(Vector((0, .5, -1)), q.get('pd', 0)), body)      # pd: elbow down on the ground, not back
                P[pa] = P[fa] + R[fa] @ (h[pa] - h[fa]); R[pa] = paw
                child(to, Rx(rad(-q['a'] * mix(.45, 1, q.get('pd', 0))) if q['u'] < .01 else rad(q['a'] * .15)))
            else:
                th, sh, ho, pa = ('thigh_' + s, 'shin_' + s, 'hock_' + s, 'hindpaw_' + s)
                out = Rz(rad(q['r'] + q['o'] * (1 if s == 'L' else -1)))
                paw = br @ out @ Rx(rad(q['a']))
                tip = place(self.t[pa]); ank = tip + paw @ (h[pa] - self.t[pa])
                bodyy = (P['pelvis'].y - h['pelvis'].y)
                fw = -(ank.y - h[pa].y - bodyy)
                hk = br @ Rz(rad(q['o'] * (1 if s == 'L' else -1))) @ Rx(rad(q['a'] * .75 + q.get('hk', 0) - 91 * q['fl']) - fw / k * 1.05 * (1 - wb) * (1 - q['fl']))
                top = ank + hk @ (h[ho] - h[pa])
                child(th); self.ik(P, R, th, sh, h[ho], top, Vector((q['ko'] * (1 if s == 'L' else -1), -1, .1 + q.get('kz', 0))), body)
                P[ho] = P[sh] + R[sh] @ (h[ho] - h[sh])
                aim = (ank - P[ho]); R[ho] = self.swing(R[sh], h[pa] - h[ho], aim)
                P[pa] = P[ho] + R[ho] @ (h[pa] - h[ho]); R[pa] = paw
        self.P, self.R = P, R
        out = {}
        for n in self.order:
            M = R[n].to_4x4(); M.translation = P[n]
            m = M @ Matrix.Translation(-h[n]) @ self.rest[n]
            q = self.par[n]
            if q is None: out[n] = self.rest[n].inverted() @ m
            else: out[n] = self.rest[n].inverted() @ self.rest[q] @ self._m[q].inverted() @ m
            self._m[n] = m
        return out
    _m = {}

    @staticmethod
    def swing(base, rest, aim):
        d = base @ rest
        return d.rotation_difference(aim).to_matrix() @ base

    def ik(self, P, R, a, b, end, target, pole, body):
        h = self.h; l1 = (h[b] - h[a]).length; l2 = (end - h[b]).length
        d = target - P[a]; L = max(abs(l1 - l2) * 1.05 + 1e-4, min((l1 + l2) * .998, d.length)); d = d.normalized()
        side = (body @ pole); side = (side - d * side.dot(d)).normalized()
        c = max(-1, min(1, (l1 * l1 + L * L - l2 * l2) / (2 * l1 * L))); knee = P[a] + d * l1 * c + side * l1 * math.sqrt(1 - c * c)
        R[a] = self.swing(R[self.par[a]], h[b] - h[a], knee - P[a]); P[b] = knee
        R[b] = self.swing(R[a], end - h[b], P[a] + d * L - knee)

# ---------------------------------------------------------------- how they move

def step(ph, duty, A, lift, fold, early=1.08):
    """One leg of a gait at phase ph: on the ground for `duty` of the stride, then up and forward."""
    ph %= 1
    if ph < duty: t = ph / duty; return dict(f=mix(A, -A, t), a=max(0, t - .8) / .2 * fold * .45)
    t = (ph - duty) / (1 - duty)
    return dict(f=mix(-A, A, t * t * (3 - 2 * t) * .75 + t * .25), u=lift * math.sin(pi * min(1, t * early) ** .8), a=fold * (math.sin(pi * min(1, t ** .65)) if t > .02 else .45) * (1 - .15 * t))

def gait(t, ph, duty, A, lift, fold, hA=None, hl=None, hf=None, early=1.08):
    o = {}
    for l in LEGS:
        hind = l[0] == 'H'
        o[l] = step(t + ph[l], duty, (hA or A) if hind else A, (hl or lift) if hind else lift, (hf or fold) if hind else fold, early)
    return o

WALK = dict(HL=0, FL=.75, HR=.5, FR=.25)
TROT = dict(HL=0, FR=0, HR=.5, FL=.5)
GALLOP = dict(HL=0, HR=.88, FL=.50, FR=.38)

def keys(t, *ks):
    """Between key poses [(time, {..})], eased."""
    if t <= ks[0][0]: return dict(ks[0][1])
    for (a, x), (b, y) in zip(ks, ks[1:]):
        if t <= b:
            w = sm((t - a) / (b - a)); return {k: mix(x.get(k, 0), y.get(k, 0), w) for k in set(x) | set(y)}
    return dict(ks[-1][1])

def allfeet(**k): return {l: dict(k) for l in LEGS}

def idle(t):
    """Eight seconds of standing about: breathing, a look one way and the other, its weight going from side to side and a back
    foot moved to suit, an ear twitching."""
    b = math.sin(tau * 3 * t); bump = lambda at, w: math.exp(-((t - at) / w) ** 2)
    look = keys(t, (0, dict(y=0)), (.08, dict(y=0)), (.15, dict(y=20)), (.32, dict(y=17)), (.40, dict(y=-4)), (.52, dict(y=-7)), (.59, dict(y=-22)), (.74, dict(y=-18)), (.86, dict(y=0)), (1, dict(y=0)))['y']
    tilt = 7 * bump(.24, .05); w = keys(t, (0, dict(x=0)), (.30, dict(x=0)), (.42, dict(x=1)), (.76, dict(x=1)), (.90, dict(x=0)), (1, dict(x=0)))['x']
    st = lambda a, e: max(0, math.sin(pi * max(0, min(1, (t - a) / (e - a)))))
    out = keys(t, (0, dict(f=0)), (.43, dict(f=0)), (.49, dict(f=1)), (.88, dict(f=1)), (.94, dict(f=0)), (1, dict(f=0)))['f']
    return dict(dz=.0015 * b - .004 - .003 * w, dx=.013 * w - .004, roll=1.6 * w, tw=2.5 * w, sp=1.0 * b, sy=look * .10, neck=-1.2 * b - 5 * bump(.62, .06), necky=look * .45, heady=look * .75, headr=tilt,
                earL=26 * bump(.21, .010) + 14 * bump(.235, .010), earR=24 * bump(.665, .010), taily=9 * math.sin(tau * 2 * t) + 5 * math.sin(tau * 5 * t) * bump(.24, .08), tail=-4 + 1.5 * b), dict(HR=dict(f=.035 * out, u=.030 * (st(.43, .49) + st(.88, .94)), a=22 * (st(.43, .49) + st(.88, .94))))

TURN = 48.0     # degrees round in one go of the 'turn' clip
def turn(t):
    """Stepping round to its left on the spot: planted paws stay put as it goes round over them. Backwards for the right."""
    F = {}; duty = .68; A = TURN * duty / 2; s = math.sin(tau * t)
    for l in LEGS:
        g = step(t + WALK[l], duty, 1, .048, 46); F[l] = {**g, 'f': 0, 'r': -g['f'] * A}
    return dict(dz=-.016 + .004 * math.cos(tau * 2 * t), dx=.006 * s, roll=1.5 * s, tw=3 * math.cos(tau * t), sy=11, necky=12, heady=10, neck=5, head=-2, taily=-13 + 5 * s, tail=-5), F

def walk(t):
    s = math.sin(tau * t); c2 = math.cos(tau * 2 * t)
    return dict(dz=-.018 + .006 * c2, dx=.009 * s, roll=1.4 * s, tw=6.5 * math.cos(tau * t + .5), yaw=1.5 * s, sy=4 * math.cos(tau * t), neck=5 + 3 * c2, head=-2 - 2 * c2, taily=9 * s, tail=-6), gait(t, WALK, .62, .165, .055, 52)

def trot(t):
    c2 = math.cos(tau * 2 * t + .6)
    return dict(dz=-.014 + .016 * c2, tw=5 * math.sin(tau * t + .4), pitch=.8 * math.sin(tau * 2 * t), sp=1.5 * c2, sy=2.5 * math.sin(tau * t), neck=6 - 1.5 * c2, head=-3, jaw=2, tail=-14, taily=5 * math.sin(tau * t), ear=8), gait(t, TROT, .38, .20, .085, 68)

def run(t):
    c = math.cos(tau * (t - .06))      # gathered at 0, stretched at .5
    ft = gait(t, GALLOP, .24, .25, .14, 82, hA=.27, hl=.13, hf=50, early=1.0)      # (at this pace a paw set down early scuffs)
    return dict(dz=.012 + .030 * math.sin(tau * (t + .12)), pitch=6 * math.sin(tau * (t + .05)), sp=6 + 17 * c, neck=32 - 9 * c, head=-22 + 5 * c, jaw=13, tongue=-5, ear=24, tail=-30 + 8 * c, tailc=6), ft

def flee(t):
    p, f = run(t); p.update(tail=48, tailc=24, ear=42, neck=p['neck'] + 9, jaw=9, dz=p['dz'] - .03); return p, f

def growl(t):
    v = math.sin(tau * 14 * t) * .35; b = math.sin(tau * t)
    return dict(dz=-.055 + .004 * b, dy=-.02, pitch=4, sp=3, neck=46 + b, head=-33 + v, heady=v, jaw=7 + 1.5 * b, snarl=1, ear=30, tail=-26, tailc=-4, taily=v * 4), dict(FL=dict(s=.02, f=.03), FR=dict(s=.02, f=-.02), HL=dict(s=.015, f=-.04), HR=dict(s=.015, f=0))

def stalk(t):
    p, f = walk(t); p.update(dz=p['dz'] - .05, pitch=3, neck=46, head=-33, jaw=7, snarl=1, ear=30, tail=-24); return p, f

def bark(t):
    e = math.exp(-((t - .30) / .10) ** 2); g = math.exp(-((t - .12) / .09) ** 2)
    return dict(dz=-.012 - .018 * g + .008 * e, dy=.022 * e - .012 * g, pitch=2 * g - 4 * e, neck=6 * g - 17 * e, head=5 * g - 9 * e, jaw=4 + 34 * e, tongue=4 * e, snarl=.75 * max(e, .4), ear=16, tail=-34, tailc=-8, taily=5 * math.sin(tau * t)), dict(FL=dict(u=.022 * e, f=.01 * e, a=8 * e), FR=dict(u=.022 * e, f=.01 * e, a=8 * e), HL=dict(f=-.02), HR=dict(f=-.02))

def lunge(t):
    """0..1; it's crouched to .22, off the ground to .62 (jaws shut at .60), down and gathered by 1."""
    p = keys(t, (0, dict(dz=-.055, neck=46, head=-33, jaw=6, snarl=1, ear=30, tail=-22)),
             (.20, dict(dz=-.115, dy=-.07, pitch=6, sp=16, neck=26, head=-19, jaw=10, snarl=1, ear=34, tail=-24)),
             (.40, dict(dz=.13, dy=.07, pitch=-27, sp=-9, neck=-3, head=9, jaw=36, snarl=1, ear=36, tail=10, tongue=6)),
             (.55, dict(dz=.23, dy=.10, pitch=-17, sp=-5, neck=-9, head=15, jaw=38, snarl=1, ear=36, tail=0, tongue=6)),
             (.62, dict(dz=.20, dy=.10, pitch=-6, sp=0, neck=0, head=13, jaw=5, snarl=1, ear=36, tail=-10)),
             (.80, dict(dz=-.05, dy=.02, pitch=9, sp=13, neck=8, head=-5, jaw=9, snarl=.8, ear=30, tail=-24)),
             (1, dict(dz=-.045, neck=20, head=-15, jaw=6, snarl=1, ear=30, tail=-22)))
    F = keys(t, (0, {}), (.20, dict(f=.03)), (.34, dict(f=.12, u=.16, a=58, b=1)), (.55, dict(f=.27, u=.10, a=12, b=1)), (.68, dict(f=.17, u=.03, a=-6, b=.4)), (.78, dict(f=.10)), (1, dict(f=.02)))
    H = keys(t, (0, {}), (.20, dict(f=.07)), (.36, dict(f=-.13, u=.0, a=34)), (.50, dict(f=-.25, u=.03, a=45, b=1)), (.68, dict(f=.02, u=.13, a=34, b=.7)), (.82, dict(f=.10)), (1, dict(f=0)))
    return p, dict(FL=F, FR={**F, 'f': F.get('f', 0) - .035}, HL=H, HR={**H, 'f': H.get('f', 0) + .03})

def hold(t):
    """Hanging on: braced back on its haunches, wrenching its head."""
    s = math.sin(tau * 3 * t); c = math.cos(tau * 3 * t)
    return dict(dz=-.075, dy=-.075, pitch=-16, sp=9, neck=-14, head=9 + 3 * c, heady=17 * s, necky=11 * s, headr=9 * c, sy=-7 * s, yaw=-3 * s, jaw=9, snarl=1, ear=36, tail=-60, tailc=-10, taily=11 * s), dict(FL=dict(f=.09, s=.03), FR=dict(f=.05, s=.03), HL=dict(f=.08, s=.03), HR=dict(f=.03, s=.03))

def hit(t):
    p = keys(t, (0, {}), (.18, dict(dz=-.055, dy=-.05, roll=9, sy=17, neck=15, head=11, heady=-26, jaw=22, ear=38, tail=26)), (.5, dict(dz=-.04, dy=-.03, roll=4, sy=7, neck=11, heady=-9, jaw=9, ear=32, tail=16)), (1, dict(ear=12)))
    return p, dict(FL=keys(t, (0, {}), (.2, dict(f=-.03, s=.05, u=.03)), (.4, dict(f=-.03, s=.05)), (1, {})), HR=keys(t, (0, {}), (.25, dict(s=.05, u=.03)), (.45, dict(s=.05)), (1, {})))

def down(t):
    """Bowled over on to its side."""
    p = keys(t, (0, {}), (.25, dict(dz=.03, roll=42, dx=.05, neck=-6, jaw=22, ear=30, sp=6)), (.55, dict(dz=-.352, roll=84, dx=.17, neck=4, head=-4, jaw=17, ear=26, sp=9)), (.70, dict(dz=-.340, roll=79, dx=.17, neck=9, jaw=13, ear=26, sp=8)), (1, dict(dz=-.352, roll=84, dx=.17, neck=5, jaw=9, ear=26, sp=8, tail=10)))
    w = sm(t / .4); k = math.sin(tau * 2.5 * t) * .04 * (1 - t)
    return p, dict(FL=dict(f=.07 + k, s=-.06 * w, u=.07 * w, a=34 * w, b=w), FR=dict(f=.01 - k, u=.04 * w, a=38 * w, b=w), HL=dict(f=-.02 - k, s=-.065 * w, u=.07 * w, a=26 * w, b=w), HR=dict(f=.05 + k, u=.05 * w, a=26 * w, b=w))

def getup(t):
    a, f = down(1); lie = lie_pose(0)
    p = keys(t, (0, a), (.42, lie[0]), (.70, dict(dz=-.12, pitch=-14, neck=6, jaw=6, ear=20)), (1, dict(ear=12)))
    o = {}
    for l in LEGS: o[l] = keys(t, (0, f[l]), (.42, lie[1][l]), (.72, dict(f=.02)), (1, {}))
    return p, o

def lie_pose(b, over=0):
    """Down on its breastbone, elbows by its chest, its back legs folded shut either side. over: let go on to its left hip, both back legs out to the right."""
    v = over
    return dict(keel=1, dz=.004 + .002 * b, sp=9 + b, sy=-9 * v, tw=-34 * v, neck=-2 - b, head=-1, tlie=1, tcurl=mix(16, -20, v)), dict(FL=dict(f=.205, a=-44, pd=1, s=.012), FR=dict(f=.185, a=-44, pd=1, s=.012),
        HL=HAUNCH(s=mix(.030, -.060, v), o=mix(13, -28, v), ko=mix(.32, -.25, v), ahead=mix(0, .05, v)), HR=HAUNCH(s=mix(.030, .095, v), o=mix(13, 34, v), ko=mix(.32, .9, v), ahead=mix(-.012, -.02, v)))
def HAUNCH(**k): return {**dict(s=.030, fl=1, o=13, ko=.32), **k}
def lie(t): return lie_pose(math.sin(tau * t))
def rest(t): return lie_pose(math.sin(tau * t), 1)
def sleep(t):
    b = math.sin(tau * t); p, f = lie_pose(b); p.update(chin=.042, neck=6, head=0, necky=14, heady=8, headr=5, jaw=0, tongue=0, sy=10, ear=12, tcurl=30); return p, f

def sit_pose(b=0, look=0):
    """Sat square: rump down, hocks flat, knees a little out, front legs straight up and down under its shoulders."""
    return dict(seat=1, sc=-26, sp=22 + b, neck=14, head=24, heady=look, necky=look * .4, tlie=1, tcurl=12), dict(FL=dict(f=-.075, sc=-26), FR=dict(f=-.075, sc=-26), HL=HAUNCH(), HR=HAUNCH())
def sit(t):
    b = math.sin(tau * t); p, f = sit_pose(b, math.sin(tau * t + .7) * 12); p.update(taily=9 * math.sin(tau * 3 * t)); return p, f

# ---- from one to the other: which foot goes when, and where its weight is
def span(t, a, b): return sm((t - a) / (b - a))
def both(a, b, w): return {k: mix(a.get(k, 0), b.get(k, 0), w) for k in set(a) | set(b)}
def tread(t, A, B, a, b, lift=.035, flat=None):
    """A foot from where A has it to where B does, picked up between a and b. flat: when its hock goes down or comes up."""
    w = span(t, a, b); o = both(A, B, w); up = math.sin(pi * max(0, min(1, (t - a) / (b - a))))
    if flat: o['fl'] = mix(A.get('fl', 0), B.get('fl', 0), span(t, *flat))
    o['u'] = o.get('u', 0) + lift * up; o['a'] = o.get('a', 0) + 26 * up * (0 if A.get('pd') or B.get('pd') else 1); return o

def sitdown(t):
    """Back feet stepped in under it one after the other, rump down behind them, front feet drawn back, and it settles."""
    A, FA = {}, {l: {} for l in LEGS}; B, FB = sit_pose(); w = span(t, .10, .80); p = both(A, B, w)
    p.update(seat=span(t, .14, .78), tlie=span(t, .10, .42), neck=mix(0, B['neck'], w) + 9 * math.sin(pi * span(t, .05, .75)), head=mix(0, B['head'], w) - 5 * math.sin(pi * span(t, .05, .75)), sp=p['sp'] + 4 * math.sin(pi * span(t, .55, 1)), dx=.010 * math.sin(tau * span(t, .08, .62)))
    p['dy'] = p.get('dy', 0) - .018 * math.sin(pi * span(t, .1, .8))
    ko = .32 * span(t, .55, .85); kz = -.75 * span(t, .15, .35) * (1 - span(t, .62, .86))      # its knees only go out once it's nearly down on them; its back tips up, and they still point ahead
    return p, dict(HL={**tread(t, FA['HL'], FB['HL'], .08, .36, .03, (.30, .78)), 'ko': ko, 'kz': kz}, HR={**tread(t, FA['HR'], FB['HR'], .32, .60, .03, (.40, .82)), 'ko': ko, 'kz': kz}, FL=tread(t, FA['FL'], FB['FL'], .46, .66, .025), FR=tread(t, FA['FR'], FB['FR'], .64, .84, .025))

def situp(t):
    """Weight forward over its front legs, heels up, and its back end lifts; then its back feet step out behind it."""
    A, FA = sit_pose(); B, FB = {}, {l: {} for l in LEGS}; w = span(t, .18, .72); p = both(A, B, w); f = math.sin(pi * span(t, 0, .7))
    p.update(seat=1 - span(t, .16, .66), tlie=1 - span(t, .45, .90), neck=mix(A['neck'], 0, w) + 16 * f, head=mix(A['head'], 0, w) - 8 * f, dy=.050 * f, dz=p.get('dz', 0) - .012 * math.sin(pi * span(t, .6, 1)))
    ko = .32 * (1 - span(t, .08, .36))
    return p, dict(HL={**tread(t, FA['HL'], FB['HL'], .54, .78, .04, (.17, .56)), 'ko': ko}, HR={**tread(t, FA['HR'], FB['HR'], .68, .92, .04, (.20, .60)), 'ko': ko}, FL=tread(t, FA['FL'], FB['FL'], .66, .84, .03), FR=tread(t, FA['FR'], FB['FR'], .82, 1, .03))

SATBY = .42     # how far through lying down it's sat, so it can start from there
def liedown(t):
    """Sat first, then its front feet walk out one after the other and it goes down on its elbows and its breastbone."""
    if t < SATBY: return sitdown(t / SATBY)
    t = (t - SATBY) / (1 - SATBY); A, FA = sit_pose(); B, FB = lie_pose(0); w = span(t, .08, .86); p = both(A, B, w); f = math.sin(pi * span(t, 0, .9))
    p.update(seat=1 - w, keel=w, neck=p['neck'] + 8 * f, head=p['head'] - 4 * f, dx=.012 * math.sin(tau * span(t, .05, .8)))
    F = {'HL': both(FA['HL'], FB['HL'], w), 'HR': both(FA['HR'], FB['HR'], w)}
    for l, a, b in (('FL', .04, .42), ('FR', .36, .74)):
        g = tread(t, FA[l], FB[l], a, b, .030); g['pd'] = span(t, .45, .85); g['a'] = FB[l]['a'] * span(t, .50, .90) + 16 * math.sin(pi * max(0, min(1, (t - a) / (b - a)))); F[l] = g
    return p, F

UPBY = .52      # how far through getting up it's sat
def lieup(t):
    """Elbows first: its front end pushed up into a sit, and on up from there."""
    if t > UPBY: return situp((t - UPBY) / (1 - UPBY))
    t = t / UPBY; A, FA = lie_pose(0); B, FB = sit_pose(); w = span(t, .06, .92); p = both(A, B, w); f = math.sin(pi * span(t, 0, .8))
    p.update(seat=w, keel=1 - w, neck=p['neck'] + 9 * f, head=p['head'] - 6 * f, dx=-.010 * math.sin(tau * span(t, .1, .9)))
    F = {'HL': both(FA['HL'], FB['HL'], w), 'HR': both(FA['HR'], FB['HR'], w)}
    for l, a, b in (('FR', .16, .50), ('FL', .48, .84)):
        g = tread(t, FA[l], FB[l], a, b, .030); g['pd'] = 1 - span(t, .05, .40); g['a'] = FA[l]['a'] * (1 - span(t, .05, .42)) + 18 * math.sin(pi * max(0, min(1, (t - a) / (b - a)))); F[l] = g
    return p, F

def scratch(t):
    """Sat, a back foot up at the side of its neck, going like the clappers."""
    st = span(t, 0, .16) * (1 - span(t, .84, 1)); s = math.sin(tau * 15 * t) * span(t, .14, .22) * (1 - span(t, .78, .86)); p, F = sit_pose()
    p.update(tw=17 * st, roll=8 * st, sy=-15 * st, neck=p['neck'] + 6 * st, necky=-24 * st, heady=-16 * st, headr=20 * st + 2 * s, ear=14 * st, taily=5 * s, sp=p['sp'] + 5 * st)
    H = F['HR']; F['HR'] = {**both(H, dict(f=.270, u=.400, s=.030, a=-48, ko=1.2, o=-14, fl=0, hk=-112), st)}; F['HR']['u'] += .020 * s; F['HR']['f'] += .014 * s; F['HR']['a'] += 9 * s; return p, F

def stretch(t):
    """Front feet out and its chest down, then forward on to its toes with its back legs left behind it."""
    a = span(t, .05, .28) * (1 - span(t, .46, .62)); b = span(t, .56, .72) * (1 - span(t, .84, 1))
    p = dict(dz=-.098 * a - .012 * b, dy=-.045 * a + .060 * b, pitch=21 * a - 5 * b, sp=-13 * a - 9 * b, neck=-20 * a - 12 * b, head=4 * a - 8 * b, jaw=30 * math.exp(-((t - .37) / .06) ** 2), tongue=-9 * math.exp(-((t - .37) / .06) ** 2), ear=16 * a + 10 * b, tail=-26 * a - 6 * b)
    g = tread(t, {}, dict(f=.15), .05, .18, .03); g2 = tread(t, {}, dict(f=.13), .14, .27, .03)
    if t > .5: g = tread(t, dict(f=.15), {}, .50, .60, .03); g2 = tread(t, dict(f=.13), {}, .58, .68, .03)
    return p, dict(FL=g, FR=g2, HL=dict(f=-.055 * b), HR=dict(f=-.080 * b))

def eat(t):
    c = math.sin(tau * 5 * t)
    return dict(nose=.075 + .012 * c, dz=-.03, pitch=4, sp=4, neck=36, head=-2 + 4 * c, jaw=9 + 9 * c, tongue=5 * c, ear=6, tail=2, taily=9 * math.sin(tau * 2 * t)), dict(FL=dict(f=.09, s=.03), FR=dict(f=.03, s=.03))
def drink(t):
    c = math.sin(tau * 7 * t)
    return dict(nose=.085 + .004 * c, dz=-.03, pitch=4, sp=4, neck=36, head=-4 + c, jaw=11 + 5 * c, tongue=16 * c, ear=6, tail=2, taily=4 * math.sin(tau * t)), dict(FL=dict(f=.09, s=.03), FR=dict(f=.03, s=.03))
def sniff(t):
    c = math.sin(tau * 6 * t); s = math.sin(tau * t)
    return dict(nose=.045 + .008 * c, dz=-.03, pitch=4, neck=36, necky=20 * s, head=-13 + 1.5 * c, heady=8 * s, ear=2, tail=-8, taily=10 * math.sin(tau * 2 * t)), dict(FL=dict(f=.05), FR=dict(f=-.01))

def poo(t):
    s = math.sin(tau * t); st = sm(t / .15) * sm((1 - t) / .15); q = math.sin(tau * 6 * t) * .4 * st
    return dict(dz=-.10 * st, dy=-.02 * st, pitch=-14 * st, sp=(30 + 2 * s) * st, neck=12 * st, head=5 * st, ear=22 * st, tail=-(58 + q) * st, tailc=-11 * st), dict(FL=dict(f=-.05 * st), FR=dict(f=-.06 * st), HL=dict(f=.14 * st, s=.035 * st, hk=-22 * st), HR=dict(f=.11 * st, s=.035 * st, hk=-22 * st))

def pee(t):
    """Leg up."""
    st = sm(t / .15) * sm((1 - t) / .15)
    return dict(dz=-.012 * st, dx=.035 * st, roll=-9 * st, sy=-7 * st, neck=-3 * st, heady=14 * st, ear=8, tail=-16 * st), dict(HR=dict(u=.20 * st, s=.17 * st, f=.03 * st, a=30 * st, b=0))
def squat(t):
    st = sm(t / .15) * sm((1 - t) / .15)
    return dict(dz=-.115 * st, dy=-.03 * st, pitch=-17 * st, sp=9 * st, neck=9 * st, ear=12 * st, tail=-64 * st, tailc=-12 * st), dict(HL=dict(f=.12 * st, s=.045 * st, hk=-24 * st), HR=dict(f=.12 * st, s=.045 * st, hk=-24 * st))

def happy(t):
    """Made a fuss of."""
    w = math.sin(tau * 4 * t)
    return dict(dz=-.02, dy=.01, sy=9 * w, yaw=-2 * w, neck=-9, head=-3, headr=8 * math.sin(tau * t), jaw=17, tongue=-6, ear=26, tail=-24, taily=36 * w), {}
def playbow(t):
    st = sm(t / .15) * sm((1 - t) / .15); w = math.sin(tau * 5 * t)
    return dict(dz=-.085 * st, pitch=22 * st, neck=-14 * st, head=-8 * st, jaw=15 * st, tongue=-4, tail=-40 * st, taily=30 * w * st, ear=6), dict(FL=dict(f=.13 * st), FR=dict(f=.13 * st))
def shake(t):
    st = sm(t / .12) * sm((1 - t) / .12); w = math.sin(tau * 9 * t)
    return dict(dz=-.02 * st, roll=13 * w * st, headr=-26 * w * st, neck=11 * st, ear=20 * w * st, taily=18 * w * st, tail=-9 * st), {k: dict(s=.02 * st) for k in LEGS}

# ---- being trained, and what it finds to do with itself

def tug(t):
    """On the end of a rope: sat back against it, front feet braced ahead, wrenching from side to side in bursts. Its mouth stays low and its back level."""
    g = .5 - .5 * math.cos(tau * t); s = math.sin(tau * 4 * t) * (.25 + .75 * g); c = math.cos(tau * 4 * t) * (.25 + .75 * g); h = math.sin(tau * 2 * t)
    return dict(dz=-.105 - .010 * g, dy=-.105 - .020 * g + .008 * h, pitch=-7 - 2 * g, sp=8 + 2 * g, neck=16 - 3 * g, head=-7 + 2 * c, heady=15 * s, necky=9 * s, headr=8 * c, sy=-5 * s, yaw=-2 * s, tw=3 * s, jaw=6, snarl=.35, ear=24, tail=-66, tailc=-8, taily=16 * math.sin(tau * 3 * t)), \
        dict(FL=dict(f=.125, s=.030), FR=dict(f=.085, s=.030), HL=dict(f=.095, s=.035), HR=dict(f=.040, s=.035))

def haul(t):
    """The same, going back a step at a time. (The game runs it backwards.)"""
    s = math.sin(tau * t); c2 = math.cos(tau * 2 * t)
    F = gait(t, WALK, .66, .105, .040, 34)
    for l in LEGS: F[l] = {**F[l], 'f': F[l]['f'] + (.085 if l[0] == 'F' else .055), 's': .03}
    return dict(dz=-.100 + .006 * c2, dy=-.095, pitch=-7, sp=8, neck=16, head=-7 + 2 * c2, heady=7 * s, necky=5 * s, headr=5 * c2, sy=-3 * s, tw=3 * s, jaw=6, snarl=.35, ear=24, tail=-64, tailc=-8, taily=12 * s), F

def pull(t):
    """In harness with a weight behind it: head down, shoulders into it, each back leg driving right out behind."""
    s = math.sin(tau * t); c2 = math.cos(tau * 2 * t)
    F = gait(t, WALK, .70, .150, .042, 46, hA=.170, hl=.038)
    for l in LEGS: F[l] = {**F[l], 'f': F[l]['f'] - (.045 if l[0] == 'F' else .060), 's': .012}
    return dict(dz=-.062 + .006 * c2, dy=.030 + .006 * c2, pitch=5, sp=5 + 1.5 * c2, dx=.012 * s, roll=2.2 * s, tw=7 * math.cos(tau * t + .5), sy=4 * math.cos(tau * t), neck=33 + 4 * c2, head=-20 - 2 * c2, jaw=15, tongue=-5, ear=18, tail=4, taily=6 * s), F

def strain(t):
    """It won't budge: leaning on the harness, back feet dug in behind, shoving."""
    g = .5 - .5 * math.cos(tau * 2 * t); s = math.sin(tau * t); q = math.sin(tau * 9 * t) * .4 * g
    return dict(dz=-.075 - .012 * g, dy=.045 + .022 * g, pitch=6 + g, sp=7 + 3 * g, dx=.008 * s, tw=3 * s, neck=38 + 4 * g + q, head=-24 - 2 * g, jaw=8 + 5 * g, ear=24, tail=6, taily=4 * s), \
        dict(FL=dict(f=-.045, s=.018), FR=dict(f=.020, s=.018), HL=dict(f=-.115, s=.022), HR=dict(f=-.050, s=.022))

def jump(t):
    """Over something, 0..1 from its front feet leaving the ground to its back ones coming down. The game carries it up and along."""
    p = keys(t, (0, dict(pitch=-13, dz=-.020, sp=-3, neck=12, head=-6, jaw=6, ear=18, tail=-6)),
             (.16, dict(pitch=-25, dz=.0, sp=-9, neck=14, head=2, jaw=6, ear=24, tail=6)),
             (.46, dict(pitch=-2, dz=.0, sp=9, neck=27, head=-13, jaw=7, ear=14, tail=-14)),
             (.76, dict(pitch=17, dz=.0, sp=3, neck=2, head=-9, jaw=7, ear=-4, tail=-32)),
             (.90, dict(pitch=15, dz=-.022, sp=10, neck=-6, head=-3, jaw=8, ear=8, tail=-30)),
             (1, dict(pitch=5, dz=-.026, sp=19, neck=14, head=-10, jaw=9, ear=16, tail=-26)))
    F = keys(t, (0, dict(f=.06, u=.05, a=50, b=1)), (.18, dict(f=.12, u=.190, a=78, b=1)), (.48, dict(f=.13, u=.200, a=80, b=1)), (.68, dict(f=.18, u=.085, a=24, b=1)), (.84, dict(f=.15, u=0, a=-4, b=.75)), (.93, dict(f=.02, u=0, a=6)), (1, dict(f=-.15, u=.02, a=34)))
    H = keys(t, (0, dict(f=.02)), (.14, dict(f=-.20, a=30)), (.24, dict(f=-.27, u=.02, a=48, b=1)), (.48, dict(f=-.13, u=.150, a=56, b=1)), (.72, dict(f=-.06, u=.200, a=42, b=1)), (.90, dict(f=.13, u=.110, a=12, b=.8)), (1, dict(f=.21, u=0, a=-4)))
    return p, dict(FL=F, FR={**F, 'f': F.get('f', 0) - .030}, HL=H, HR={**H, 'f': H.get('f', 0) + .025})

def creep(t):
    """Running with something just over its head: down on bent legs, its back flat and its nose out in front."""
    c2 = math.cos(tau * 2 * t + .6); s = math.sin(tau * t)
    return dict(dz=-.150 + .010 * c2, pitch=1.5, tw=5 * math.sin(tau * t + .4), sp=5 + 2 * c2, sy=3 * s, neck=43 - 2 * c2, head=-34, jaw=6, tail=16, taily=4 * s, ear=26), gait(t, TROT, .44, .185, .050, 60)

def pickup(t):
    """Something off the ground, in its front teeth, and up with it."""
    d = span(t, 0, .40) * (1 - span(t, .58, 1)); o = span(t, .16, .38) * (1 - span(t, .44, .54))
    p = dict(dz=-.03 * d, pitch=4 * d, neck=36 * d, head=-13 * d, jaw=26 * o + 5 * span(t, .5, .6), tongue=-4 * o, ear=8, tail=-10, taily=12 * math.sin(tau * 2 * t))
    if d > .02: p['nose'] = mix(.46, .035, d)
    return p, dict(FL=dict(f=.05 * d), FR=dict(f=-.01 * d))

def greet(t):
    """Somebody it wants to know: up on its toes, nose going over them, tail and back end wagging."""
    c = math.sin(tau * 5 * t); s = math.sin(tau * t); w = math.sin(tau * 4 * t)
    return dict(dz=.002, dy=.022, pitch=-2.5, sy=6 * w, neck=-9 + 5 * s, necky=9 * s, head=-13 + 1.6 * c + 4 * s, heady=8 * math.sin(tau * t + .6), headr=5 * math.sin(tau * 2 * t), jaw=2.5 + 1.5 * c, ear=22, tail=-20, taily=32 * w), dict(FL=dict(f=.02), FR=dict(f=.0), HL=dict(f=-.02), HR=dict(f=-.035))

def dig(t):
    """Both front paws going, one after the other, its nose at the hole."""
    F = {}
    for l, o in (('FL', 0), ('FR', .5)):
        x = (t * 3 + o) % 1; back = sm(x / .42); fwd = sm((x - .42) / .58)
        F[l] = dict(f=mix(.165, -.035, back) if x < .42 else mix(-.035, .165, fwd), u=0 if x < .42 else .085 * math.sin(pi * fwd), a=mix(-8, 40, back) if x < .42 else mix(40, -8, fwd))
    s = math.sin(tau * 3 * t)
    return dict(nose=.085 + .010 * math.sin(tau * 6 * t), dz=-.055, dy=-.012, pitch=9, sp=6, dx=.006 * s, roll=2.5 * s, tw=4 * s, neck=32, head=-8, ear=10, jaw=3, tail=-26, taily=12 * math.sin(tau * 2 * t)), {**F, 'HL': dict(f=.05, s=.035), 'HR': dict(f=.01, s=.035)}

def scuff(t):
    """Done its business: a few good kicks back with its back feet, head up."""
    st = sm(t / .10) * sm((1 - t) / .12); F = {}
    for l, o in (('HL', 0), ('HR', .5)):
        x = (t * 4 + o) % 1; back = sm(x / .34); fwd = sm((x - .34) / .66)
        F[l] = {k: v * st for k, v in dict(f=mix(.10, -.17, back) if x < .34 else mix(-.17, .10, fwd), u=(.010 + .045 * back * back) if x < .34 else mix(.055, 0, fwd) + .055 * math.sin(pi * fwd), a=mix(-6, 46, back) if x < .34 else mix(46, -6, fwd), s=.02).items()}
    s = math.sin(tau * 4 * t)
    return dict(dz=-.022 * st, dy=.030 * st, pitch=2.5 * st, roll=2 * s * st, tw=6 * s * st, neck=-8 * st, head=-4 * st, ear=10, tail=-32 * st, tailc=-5 * st, taily=6 * s * st), {**F, 'FL': dict(f=.045 * st), 'FR': dict(f=.015 * st)}

def yawn(t):
    """A great big one."""
    o = span(t, .10, .40) * (1 - span(t, .62, .80)); q = math.sin(tau * 11 * t) * .6 * span(t, .40, .48) * (1 - span(t, .56, .64))
    return dict(dz=-.006 * o, neck=-13 * o, head=-13 * o + q, headr=5 * o, jaw=42 * o + 3 * math.exp(-((t - .88) / .03) ** 2), tongue=-15 * o, ear=30 * o, tail=-4 - 6 * o, taily=5 * math.sin(tau * t)), {}

def roll(t):
    """Over on its back for a good wriggle, all four feet in the air, and down again the way it came."""
    A, FA = lie_pose(0); w = span(t, .05, .26) * (1 - span(t, .76, .95)); k = span(t, .24, .34) * (1 - span(t, .68, .78)); s = math.sin(tau * 5 * t) * k; c = math.cos(tau * 5 * t) * k
    B = dict(keel=0, dz=-.385, roll=168 + 9 * s, dx=.05, sp=7, sy=15 * s, tw=-9 * s, neck=62 + 6 * c, head=-26, heady=16 * s, headr=9 * s, jaw=15, tongue=5, ear=-14, tail=22, taily=20 * s, tlie=0)
    p = both(A, B, w); p['keel'] = 1 - span(w, 0, .35); up = math.sin(pi * w) * .025; p['dz'] = mix(-.31, -.385, w) * (1 - p['keel']) + A['dz'] * p['keel'] + up * (1 - p['keel']); p['tlie'] = 1 - span(w, .05, .5)
    def air(g, a, i): q = both(g, a, w); q['b'] = span(w, 0, .30); q['fl'] = g.get('fl', 0) * (1 - span(w, 0, .4)); q['pd'] = g.get('pd', 0) * (1 - span(w, 0, .4)); q['f'] = q.get('f', 0) + .030 * math.sin(tau * 5 * t + i) * k; q['u'] = q.get('u', 0) + .020 * math.cos(tau * 5 * t + i * 2) * k; return q
    return p, dict(FL=air(FA['FL'], dict(f=.07, u=.19, a=88, s=.03), 0), FR=air(FA['FR'], dict(f=.03, u=.16, a=84, s=.03), 2), HL=air(FA['HL'], dict(f=.03, u=.15, a=34, s=.09, ko=.5), 1), HR=air(FA['HR'], dict(f=-.02, u=.12, a=38, s=.09, ko=.5), 3))

def hang(t):
    """A spring pole: up on its back legs with its jaws round the rope, shaking it."""
    g = .5 - .5 * math.cos(tau * t); s = math.sin(tau * 4 * t) * (.3 + .7 * g); c = math.cos(tau * 4 * t) * (.3 + .7 * g)
    return dict(dz=-.030 - .020 * g, dy=.015 - .020 * g, pitch=-34 - 3 * g, sp=2 + 3 * g, neck=-6, head=8 + 2 * c, heady=15 * s, necky=9 * s, headr=9 * c, sy=-8 * s, yaw=-4 * s, tw=5 * s, jaw=7, snarl=.4, ear=26, tail=-100, tailc=-10, taily=16 * math.sin(tau * 3 * t)), \
        dict(FL=dict(f=.09, u=.07 + .02 * c, a=38, b=1), FR=dict(f=.05, u=.05 - .02 * c, a=44, b=1), HL=dict(f=.060, s=.045), HR=dict(f=.015, s=.045))

#        frames, loops, function, metres a second it's made for (0: on the spot)
CLIPS = dict(idle=(240, 1, idle, 0), turn=(22, 1, turn, 0), walk=(20, 1, walk, 0), trot=(15, 1, trot, 0), run=(13, 1, run, 0), flee=(13, 1, flee, 0),
             growl=(60, 1, growl, 0), stalk=(24, 1, stalk, 0), bark=(15, 0, bark, 0), lunge=(30, 0, lunge, 0), hold=(36, 1, hold, 0),
             hit=(16, 0, hit, 0), down=(24, 0, down, 0), getup=(26, 0, getup, 0), sit=(90, 1, sit, 0), lie=(90, 1, lie, 0), rest=(90, 1, rest, 0),
             sitdown=(29, 0, sitdown, 0), situp=(26, 0, situp, 0), liedown=(56, 0, liedown, 0), lieup=(46, 0, lieup, 0), scratch=(90, 0, scratch, 0), stretch=(105, 0, stretch, 0), sleep=(110, 1, sleep, 0),
             eat=(48, 1, eat, 0), drink=(48, 1, drink, 0), sniff=(50, 1, sniff, 0), poo=(110, 0, poo, 0), pee=(90, 0, pee, 0), squat=(90, 0, squat, 0),
             happy=(45, 1, happy, 0), playbow=(50, 0, playbow, 0), shake=(34, 0, shake, 0),
             tug=(66, 1, tug, 0), haul=(24, 1, haul, 0), pull=(27, 1, pull, 0), strain=(60, 1, strain, 0), jump=(18, 0, jump, 0), creep=(14, 1, creep, 0), pickup=(26, 0, pickup, 0),
             greet=(60, 1, greet, 0), dig=(36, 1, dig, 0), scuff=(48, 0, scuff, 0), yawn=(66, 0, yawn, 0), roll=(165, 0, roll, 0), hang=(60, 1, hang, 0))
FPS = 30
# How fast the ground goes by under a planted paw: 2 x reach / (share of the stride it's planted x how long a stride takes).
SPEED = dict(walk=2 * .165 / (.62 * 20 / FPS), stalk=2 * .165 / (.62 * 24 / FPS), trot=2 * .20 / (.38 * 15 / FPS), run=2 * .26 / (.24 * 13 / FPS), flee=2 * .26 / (.24 * 13 / FPS),
             haul=2 * .105 / (.66 * 24 / FPS), pull=2 * .16 / (.70 * 27 / FPS), creep=2 * .185 / (.44 * 14 / FPS))

def pose_at(name, t):
    p, f = CLIPS[name][2](t); return {**REST, **p}, f

def apply(sk, mats):
    for n, m in mats.items(): sk.pose.bones[n].matrix_basis = m

GAITS = ('walk', 'trot', 'run', 'flee', 'stalk', 'pull', 'creep')
def follow(name, t, p, floppy):
    """What trails behind: the tail's swing runs down it late, and hanging ears bounce as the body does."""
    n, loop = CLIPS[name][:2]; at = lambda s: pose_at(name, (t - s * FPS / n) % 1 if loop else max(0, min(1, t - s * FPS / n)))[0]
    p['_tail'] = [p] + [at(.042 * i) for i in (1, 2, 3)]
    def bounce(s): h = .034; a, b, c = (at(s + d)['dz'] for d in (h, 0, -h)); return max(-14, min(20, (a + c - 2 * b) / h / h * 1.5 * floppy))
    late = dict(at(.05)); late['ear'] += bounce(.10) if name in GAITS else 0; p['_ear'] = late
    if name in GAITS: p['ear'] += bounce(.05)
    return p

def points(): return dict(sat=SATBY, up=UPBY)
def bake(sk, floppy=1, shape=None):
    """One action a clip. Returns clip info for the game."""
    S = Solver(sk, shape); info = {}
    for b in sk.pose.bones: b.rotation_mode = 'QUATERNION'
    sk.animation_data_create()
    for name, (n, loop, fn, _) in CLIPS.items():
        act = bpy.data.actions.new(name); act.use_fake_user = True; sk.animation_data.action = act
        prev = {}; sn = []
        for i in range(n + 1):
            p, f = pose_at(name, i / n); sn.append(round(p['snarl'], 3)); p = follow(name, i / n, p, floppy)
            for bn, m in S.solve(p, f).items():
                pb = sk.pose.bones[bn]; loc, q, _s = m.decompose()
                if bn in prev and prev[bn].dot(q) < 0: q.negate()
                prev[bn] = q.copy(); pb.rotation_quaternion = q; pb.keyframe_insert('rotation_quaternion', frame=i)
                if bn in ('pelvis', 'neck1'): pb.location = loc; pb.keyframe_insert('location', frame=i)
        info[name] = dict(seconds=round(n / FPS, 4), loop=bool(loop), speed=round(SPEED.get(name, 0) * S.k, 3), snarl=sn[::3])
    sk.animation_data.action = None
    return info
