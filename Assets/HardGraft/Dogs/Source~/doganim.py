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
            jaw=0, tongue=0, ear=0, earL=0, earR=0, tw=0, tail=0, taily=0, tailc=0, snarl=0)
FOOT = dict(f=0, u=0, s=0, a=0, b=0, r=0)   # forward, up, sideways (m); paw folded (deg); b: 1 = goes with the body, not the ground; r: carried round the body (deg)

class Solver:
    def __init__(self, sk):
        self.sk = sk; B = sk.data.bones
        self.h = {b.name: Vector(b.head_local) for b in B}; self.t = {b.name: Vector(b.tail_local) for b in B}
        self.order = [b.name for b in B]; self.par = {b.name: b.parent.name if b.parent else None for b in B}
        self.rest = {b.name: b.matrix_local.copy() for b in B}
        self.c = Vector((0, (self.h['pelvis'].y + self.h['chest'].y) / 2, (self.h['pelvis'].z + self.h['chest'].z) / 2))
        self.legh = self.h['upperarm_L'].z + .1
        self.k = self.h['pelvis'].z / .466    # its size against the shepherd's
        self.last = {}

    def solve(self, p, feet):
        """If the pose says how high its nose should be ('nose', m), it reaches down exactly that far."""
        if 'chin' in p:
            # Its chin on the ground: the neck goes down as far as that takes, and the head stays level.
            lo, hi = 0.0, 110.0
            for _ in range(10):
                u = (lo + hi) / 2; q = dict(p); q['neck'] += u; q['head'] -= u * .92; out = self._solve(q, feet)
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
        child('neck1', Ry(-tw * .5) @ Rz(ny * .5) @ Rx(n * .55)); child('neck2', Rz(ny * .5) @ Rx(n * .45))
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
            # it lies along the ground, not through it
            n = 'tail%d' % i; turn = rad(5)
            for _ in range(34):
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
                paw = br @ Rz(rad(q['r'])) @ Rx(rad(q['a']))
                ball = place(h[to]); wrist = ball + paw @ (h[pa] - h[to])
                fwd = (h[pa].y + (0)) - (wrist.y if not wb else (body.inverted() @ (wrist - self.c - off) + self.c).y)
                child(sc, Rx(-math.atan2(fwd, .42 * k) * .55 - rad(q.get('sc', 0))))
                child(up); self.ik(P, R, up, fa, h[pa], wrist, Vector((0, 1, .1)).lerp(Vector((0, .5, -1)), q.get('pd', 0)), body)      # pd: elbow down on the ground, not back
                P[pa] = P[fa] + R[fa] @ (h[pa] - h[fa]); R[pa] = paw
                child(to, Rx(rad(-q['a'] * mix(.45, 1, q.get('pd', 0))) if q['u'] < .01 else rad(q['a'] * .15)))
            else:
                th, sh, ho, pa = ('thigh_' + s, 'shin_' + s, 'hock_' + s, 'hindpaw_' + s)
                paw = br @ Rz(rad(q['r'])) @ Rx(rad(q['a']))
                tip = place(self.t[pa]); ank = tip + paw @ (h[pa] - self.t[pa])
                bodyy = (P['pelvis'].y - h['pelvis'].y)
                fw = -(ank.y - h[pa].y - bodyy)
                hk = br @ Rx(rad(q['a'] * .75 + q.get('hk', 0)) - fw / k * 1.05 * (1 - wb))
                top = ank + hk @ (h[ho] - h[pa])
                child(th); self.ik(P, R, th, sh, h[ho], top, Vector((0, -1, .1)), body)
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

def step(ph, duty, A, lift, fold):
    """One leg of a gait at phase ph: on the ground for `duty` of the stride, then up and forward."""
    ph %= 1
    if ph < duty: t = ph / duty; return dict(f=mix(A, -A, t), a=max(0, t - .8) / .2 * fold * .45)
    t = (ph - duty) / (1 - duty)
    return dict(f=mix(-A, A, t * t * (3 - 2 * t) * .75 + t * .25), u=lift * math.sin(pi * min(1, t * 1.08) ** .8), a=fold * (math.sin(pi * min(1, t ** .65)) if t > .02 else .45) * (1 - .15 * t))

def gait(t, ph, duty, A, lift, fold, hA=None, hl=None, hf=None):
    o = {}
    for l in LEGS:
        hind = l[0] == 'H'
        o[l] = step(t + ph[l], duty, (hA or A) if hind else A, (hl or lift) if hind else lift, (hf or fold) if hind else fold)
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
    ft = gait(t, GALLOP, .24, .25, .13, 82, hA=.27, hl=.12, hf=50)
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
    return dict(dz=-.075, dy=-.075, pitch=-16, sp=9, neck=-14, head=9 + 3 * c, heady=17 * s, necky=11 * s, headr=9 * c, sy=-7 * s, yaw=-3 * s, jaw=9, snarl=1, ear=36, tail=-38, taily=11 * s), dict(FL=dict(f=.09, s=.03), FR=dict(f=.05, s=.03), HL=dict(f=.08, s=.03), HR=dict(f=.03, s=.03))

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

def lie_pose(b):
    return dict(dz=-.292 + .002 * b, sp=3 + b, neck=4 - b, head=-3, tail=-58, tailc=9), dict(FL=dict(f=.235, a=-44, pd=1, s=.01), FR=dict(f=.215, a=-44, pd=1, s=.01), HL=dict(f=.17, s=.045, hk=-76), HR=dict(f=.17, s=.045, hk=-76))
def lie(t): return lie_pose(math.sin(tau * t))
def sleep(t):
    b = math.sin(tau * t); p, f = lie_pose(b); p.update(chin=.042, neck=6, head=0, necky=14, heady=8, headr=5, jaw=0, tongue=0, sy=10, ear=12, taily=24); return p, f

def sit(t):
    b = math.sin(tau * t); look = math.sin(tau * t + .7) * 12
    return dict(dz=-.158 + .0015 * b, dy=-.06, pitch=-42, sp=8 + b, neck=5, head=33, heady=look, necky=look * .4, tail=-42, tailc=6, taily=14 * math.sin(tau * 3 * t)), dict(FL=dict(f=-.035), FR=dict(f=-.035), HL=dict(f=.16, s=.04, hk=-68), HR=dict(f=.16, s=.04, hk=-68))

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
    return dict(dz=-.10 * st, dy=-.02 * st, pitch=-14 * st, sp=(30 + 2 * s) * st, neck=12 * st, head=5 * st, ear=22 * st, tail=-(48 + q) * st, tailc=-9 * st), dict(FL=dict(f=-.05 * st), FR=dict(f=-.06 * st), HL=dict(f=.14 * st, s=.035 * st, hk=-22 * st), HR=dict(f=.11 * st, s=.035 * st, hk=-22 * st))

def pee(t):
    """Leg up."""
    st = sm(t / .15) * sm((1 - t) / .15)
    return dict(dz=-.012 * st, dx=.035 * st, roll=-9 * st, sy=-7 * st, neck=-3 * st, heady=14 * st, ear=8, tail=-16 * st), dict(HR=dict(u=.20 * st, s=.17 * st, f=.03 * st, a=30 * st, b=0))
def squat(t):
    st = sm(t / .15) * sm((1 - t) / .15)
    return dict(dz=-.115 * st, dy=-.03 * st, pitch=-17 * st, sp=9 * st, neck=9 * st, ear=12 * st, tail=-44 * st), dict(HL=dict(f=.12 * st, s=.045 * st, hk=-24 * st), HR=dict(f=.12 * st, s=.045 * st, hk=-24 * st))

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

#        frames, loops, function, metres a second it's made for (0: on the spot)
CLIPS = dict(idle=(240, 1, idle, 0), turn=(22, 1, turn, 0), walk=(20, 1, walk, 0), trot=(15, 1, trot, 0), run=(13, 1, run, 0), flee=(13, 1, flee, 0),
             growl=(60, 1, growl, 0), stalk=(24, 1, stalk, 0), bark=(15, 0, bark, 0), lunge=(30, 0, lunge, 0), hold=(36, 1, hold, 0),
             hit=(16, 0, hit, 0), down=(24, 0, down, 0), getup=(26, 0, getup, 0), sit=(90, 1, sit, 0), lie=(90, 1, lie, 0), sleep=(110, 1, sleep, 0),
             eat=(48, 1, eat, 0), drink=(48, 1, drink, 0), sniff=(50, 1, sniff, 0), poo=(110, 0, poo, 0), pee=(90, 0, pee, 0), squat=(90, 0, squat, 0),
             happy=(45, 1, happy, 0), playbow=(50, 0, playbow, 0), shake=(34, 0, shake, 0))
FPS = 30
# How fast the ground goes by under a planted paw: 2 x reach / (share of the stride it's planted x how long a stride takes).
SPEED = dict(walk=2 * .165 / (.62 * 20 / FPS), stalk=2 * .165 / (.62 * 24 / FPS), trot=2 * .20 / (.38 * 15 / FPS), run=2 * .26 / (.24 * 13 / FPS), flee=2 * .26 / (.24 * 13 / FPS))

def pose_at(name, t):
    p, f = CLIPS[name][2](t); return {**REST, **p}, f

def apply(sk, mats):
    for n, m in mats.items(): sk.pose.bones[n].matrix_basis = m

GAITS = ('walk', 'trot', 'run', 'flee', 'stalk')
def follow(name, t, p, floppy):
    """What trails behind: the tail's swing runs down it late, and hanging ears bounce as the body does."""
    n, loop = CLIPS[name][:2]; at = lambda s: pose_at(name, (t - s * FPS / n) % 1 if loop else max(0, min(1, t - s * FPS / n)))[0]
    p['_tail'] = [p] + [at(.042 * i) for i in (1, 2, 3)]
    def bounce(s): h = .034; a, b, c = (at(s + d)['dz'] for d in (h, 0, -h)); return max(-14, min(20, (a + c - 2 * b) / h / h * 1.5 * floppy))
    late = dict(at(.05)); late['ear'] += bounce(.10) if name in GAITS else 0; p['_ear'] = late
    if name in GAITS: p['ear'] += bounce(.05)
    return p

def bake(sk, floppy=1):
    """One action a clip. Returns clip info for the game."""
    S = Solver(sk); info = {}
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
                if bn == 'pelvis': pb.location = loc; pb.keyframe_insert('location', frame=i)
        info[name] = dict(seconds=round(n / FPS, 4), loop=bool(loop), speed=round(SPEED.get(name, 0) * S.k, 3), snarl=sn[::3])
    sk.animation_data.action = None
    return info
