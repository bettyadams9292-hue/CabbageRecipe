"""One vehicle from its drawing (vehicles.py): body, glass, lamps, cabin, mirrors, wipers and all, with less of each for further away."""
import numpy as np
from shape import *
from scipy.interpolate import LinearNDInterpolator, NearestNDInterpolator
# what things are made of: the shader's list (Traffic/Vehicle.shader) has the same numbers
PAINT, PLASTIC, GLOSS, RUBBER, CHROME, GLASS, CLEAR, RED, AMBER, HOUSING, HEAD, DRL, TAIL, BRAKE, TURN, REVERSE, CABIN, SEAT, ALLOY, TYRE, DISC, UNDER, PLATEF, PLATER, GAP, SIGN, MIRROR, BEACON, METAL, LIVERY = range(30)
SEE_THROUGH = (GLASS, CLEAR)

BLACKS = dict(mirrors=PAINT, handles=PAINT)
class Car:
    def __init__(self, **s):
        d = dict(kind='car', sect=[(.1, .10), (.2, .075), (.30, .035), (.42, .012), (.58, 0), (.72, .004), (.84, .018), (.93, .045), (1.02, .085)], rearwiper=True, aerial='fin', flap=(-1.62, .80), badge=True, badgeF=None, badgeR=None, aerialz=0, reflectors=None, exhaust=(-.42, .235), plan=[(-2.2, .10), (-1.6, .035), (-.6, 0), (.5, 0), (1.4, .025), (2.2, .10)], bowF=.20, bowR=.12, crown=.05, crownR=.075,
                 kSide=.05, kNose=.26, kTail=.22, kPillar=.055, kRoof=.09, kBelt=.035, ridges=[], flare=.012, flareW=.06, arch=.030, lift=0, dents=[], faces=17000, soft=.018, softCab=.03, inside=True, dlo=None, glasstop=9, sidew=.042, topw=.042, frit=RUBBER, fritw=.030, res=.012, heads=True, lined=False, boot=None, barn=None, slider=None, decals=[], bars=[], two=False, side=0, wheelz=None, dual=False, panes=[], cladding=0, livery=0, wheelL=None, trim=BLACKS, more=[], driver=.37, rows=[], bench=True, mirrorS=(1, 1), wheels=['five'], tyre=.205, cabinz=0, frontW=1.0)
        d.update(s); self.__dict__.update(d); self.LOW = Flat(outline(self.low, self.soft)); self.CAB = Flat(outline(self.cab, self.softCab)); self.sectF = curve(*self.sect); self.planF = curve(*self.plan); self.tumbleF = curve(*self.tumble)
    # ---- the skin
    def bent(self, x, z): return z + self.bowF * x * x * step(.0, 1.0, z) - self.bowR * x * x * step(.0, 1.0, -z)
    def halfwide(self, y, z):
        w = self.W / 2 - self.planF(z) - self.sectF(y)
        for yl, amp, soft, slope_ in self.ridges:                      # a crease along the side: its height along the car, how proud, how sharp, how far it fades
            t = y - (yl(z) if callable(yl) else yl); w = w + amp * (1 - np.sqrt(t * t + soft * soft) / slope_).clip(0)
        for ax in (self.wf, self.wr): r = np.hypot(z - ax, y - self.R - self.lift) - (self.R + self.arch); w = w + self.flare * np.exp(-(np.maximum(r, 0) / self.flareW) ** 2) * step(-.25, -.05, r)
        for zc, yc, a, b, depth in self.dents: w = w - depth * np.exp(-((z - zc) / a) ** 4 - ((y - yc) / b) ** 4)
        return w
    def cabwide(self, y, z): return self.W / 2 - self.planF(z) * 1.0 - self.tumbleF(y) - self.cabplan(z)
    def cabplan(self, z): return .02 * step(-.6, -2.0, z) * 0 + .045 * np.clip((-z - .6) / 1.4, 0, 1) ** 2 + .03 * np.clip((z - .3) / .9, 0, 1) ** 2
    def field(self, x, y, z):
        x = np.abs(x); zb = self.bent(x, z); w = self.halfwide(y, z); low = self.LOW(zb, y + self.crown * x * x * step(.55, .85, y)); e = step(self.L / 2 - .75, self.L / 2 - .25, z), step(self.L / 2 - .7, self.L / 2 - .2, -z); k = self.kSide + (self.kNose - self.kSide) * e[0] + (self.kTail - self.kSide) * e[1]; a = smax(low, x - w, k)
        c = smax(self.CAB(zb, y + self.crownR * x * x), x - self.cabwide(y, z), self.kPillar + (self.kRoof - self.kPillar) * step(-.02, .05, -np.abs(self.CAB(zb, y)) + .05)); return smin(a, c, self.kBelt)
    # ---- where things are, for cutting along
    def around(self, m, end):
        """how far round the front (1) or the back (-1) from the middle of the car, along the skin"""
        x = np.abs(m.v[:, 0]); z = m.v[:, 2] * end; b = self.bowF if end > 0 else self.bowR; tip = self.tipz(m.v[:, 1], end); return x + np.maximum(tip - (z + b * x * x), 0) * .9
    def tipz(self, y, end):
        if not hasattr(self, '_tip'):
            self._tip = {}
            for e in (1, -1):
                ys = np.linspace(.15, 1.6, 60); zs = np.linspace(0, self.L / 2 + .1, 700); o = []
                for q in ys: i = np.flatnonzero(self.LOW(zs * e, np.full(700, q)) < 0); o.append(zs[i[-1]] if len(i) else np.nan)
                o = np.array(o); g = ~np.isnan(o); self._tip[e] = (ys[g], o[g])
        return np.interp(y, *self._tip[end])
    def at(self, side_z=None, y=None):
        """the skin at a place on the side"""
        z = float(side_z); xs = np.linspace(0, 1.3, 1301); f = self.field(xs, np.full(1301, y), np.full(1301, z)); i = np.flatnonzero(f < 0); return xs[i[-1]] if len(i) else 0

def cut(m, F, where=None, at=0): return m.slice(F(m) - at, None if where is None else where(m))
def paint(m, F, c, where=None, below=0):
    s = m.side(F(m)) < below; s = s if where is None else s & where(m); m.c[s] = c; return s
def grid(m, F, where=None, step=.05):
    """smaller faces along where a line is about to be cut, so that it comes out as drawn: a flat panel's faces are as big as a corner is round"""
    for _ in range(9):
        T = m.f; v = m.v; E = np.stack([np.linalg.norm(v[T[:, i]] - v[T[:, (i + 1) % 3]], axis=1) for i in range(3)], 1); big = E.max(1); f = F(m)[T]; need = (big > step) & (np.where((f.min(1) < 0) & (f.max(1) > 0), 0, np.abs(f).min(1)) < np.minimum(big, .5) * .35)
        if where is not None: need &= where(m)
        if not need.any(): return
        n = len(v); lo = np.minimum(T, np.roll(T, -1, 1)).astype(np.int64); hi = np.maximum(T, np.roll(T, -1, 1)); key = lo * n + hi; w = E.argmax(1); r = np.arange(len(T)); u = np.unique(key[r[need], w[need]])
        for _ in range(4):      # a neighbour that has an edge split has its own longest split too, so none turn into slivers
            hit = np.isin(key, u).any(1); u2 = np.unique(np.r_[u, key[r[hit], w[hit]]]); 
            if len(u2) == len(u): break
            u = u2
        i, j = u // n, u % n; mid = lambda a: (a[i] + a[j]) / 2; nn = mid(m.n); m.v = np.vstack([v, mid(v)]); m.n = np.vstack([m.n, nn / (np.linalg.norm(nn, axis=1)[:, None] + 1e-12)]); m.a = np.vstack([m.a, mid(m.a)])
        at = np.searchsorted(u, key); at = np.minimum(at, len(u) - 1); has = u[at] == key; q = np.where(has, at + n, -1); k = has.sum(1); fs, cs = [T[k == 0]], [m.c[k == 0]]
        for turn_ in range(3):
            R = np.roll(T, -turn_, 1); Q = np.roll(q, -turn_, 1); H = np.roll(has, -turn_, 1)
            one = (k == 1) & H[:, 0]; t, p = R[one], Q[one, 0]; fs += [np.c_[t[:, 0], p, t[:, 2]], np.c_[p, t[:, 1], t[:, 2]]]; cs += [m.c[one]] * 2
            two = (k == 2) & ~H[:, 2]; t, p, o = R[two], Q[two, 0], Q[two, 1]; fs += [np.c_[p, t[:, 1], o], np.c_[t[:, 0], p, o], np.c_[t[:, 0], o, t[:, 2]]]; cs += [m.c[two]] * 3
        s3 = k == 3; t = T[s3]; a, b, c = q[s3].T if s3.any() else (np.zeros(0, int),) * 3; fs += [np.c_[t[:, 0], a, c], np.c_[a, t[:, 1], b], np.c_[c, b, t[:, 2]], np.c_[a, b, c]]; cs += [m.c[s3]] * 4
        m.f = np.vstack(fs).astype(int); m.c = np.concatenate(cs)
def groove(m, F, where, w=.0024, deep=.010, fine=True, round_=False):
    """a gap between two panels along a line: its lips turned in, black down inside"""
    if fine and round_: grid(m, F, where, .11)
    if not fine:
        for a in (-w * 1.5, w * 1.5): cut(m, F, where, a)
        s = (np.abs(m.side(F(m))) < w * 1.5) & where(m); m.c[s] = GAP; return
    for a in (-w - .003, -w, 0, w, w + .003): cut(m, F, where, a)
    f = F(m); w0 = where(m); s = (np.abs(m.side(f)) < w) & w0; m.c[s] = GAP; pts = np.unique(m.f[s]); mid = pts[np.abs(f[pts]) < 1e-4]; lip = pts[np.abs(np.abs(f[pts]) - w) < 1e-4]
    g = grad(m, f, lip); m.n[lip] -= g * np.sign(f[lip])[:, None] * .75; m.n[lip] /= np.linalg.norm(m.n[lip], axis=1)[:, None]; m.v[mid] -= m.n[mid] * deep; m.v[lip] -= m.n[lip] * .0008
def rbox2(a, b, w, h, r): p, q = np.abs(a) - w + r, np.abs(b) - h + r; return np.sqrt(np.maximum(p, 0) ** 2 + np.maximum(q, 0) ** 2) + np.minimum(np.maximum(p, q), 0) - r
def grad(m, f, pts):
    """which way a value a point grows, along the skin"""
    F = m.f; v = m.v; a, b, c = v[F[:, 0]], v[F[:, 1]], v[F[:, 2]]; n = np.cross(b - a, c - a); d = (n * n).sum(1)[:, None] + 1e-18; g = (f[F[:, 0]][:, None] * np.cross(n, c - b) + f[F[:, 1]][:, None] * np.cross(n, a - c) + f[F[:, 2]][:, None] * np.cross(n, b - a)) / d; o = np.zeros_like(v); ar = np.sqrt(d)
    for k in range(3): np.add.at(o, F[:, k], np.clip(g, -3, 3) * ar)
    o = o[pts]; return o / (np.linalg.norm(o, axis=1)[:, None] + 1e-12)
def flange(m, edges, step_, c, n=None):
    """the skin turned in along a rim: step_ is how far, a vector for all or one a point"""
    u, i = np.unique(edges, return_inverse=True); i = i.reshape(-1, 2); k = len(u); s = np.broadcast_to(step_, (k, 3)) if np.ndim(step_) < 2 else step_; v = np.vstack([m.v[u], m.v[u] + s]); f = np.vstack([np.c_[i[:, 1], i[:, 0], i[:, 0] + k], np.c_[i[:, 1], i[:, 0] + k, i[:, 1] + k]]); o = Mesh(v, f, c=c); fn = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); nn = np.zeros_like(v)
    for q in range(3): np.add.at(nn, f[:, q], fn)
    o.n = nn / (np.linalg.norm(nn, axis=1)[:, None] + 1e-12); return o

def many(a): return [] if not a else a if isinstance(a, list) else [a]
class On:
    """finds the place on some of the skin at two of its own measures (round the front and up, or along and up)"""
    def __init__(self, a, b, v, n): q = np.c_[a, b]; self.i = LinearNDInterpolator(q, np.c_[v, n]); self.j = NearestNDInterpolator(q, np.c_[v, n])
    def __call__(self, a, b): p = np.c_[np.atleast_1d(a), np.atleast_1d(b)]; o = self.i(p); bad = np.isnan(o[:, 0]); o[bad] = self.j(p[bad]) if bad.any() else 0; return o[:, :3], o[:, 3:] / np.linalg.norm(o[:, 3:], axis=1)[:, None]

def build(k: Car, level=0):
    """level 0 close to, 1 across the road, 2 down the street, 3 a long way off. Gives (solid, glass)."""
    fine = level == 0; faces = {0: k.faces, 1: 5200, 2: 1500, 3: 420}[level]; hi = k.H + .06; m = surface(k.field, (-.03, .08, -k.L / 2 - .06), (k.W / 2 + .12, hi, k.L / 2 + .06), k.res, faces); extra = Mesh(); V = lambda a: (lambda m: m.v[:, a]); C = lambda m, a: m.v[m.f][:, :, a].mean(1)
    up = lambda m: m.n[m.f][:, :, 1].mean(1); half = k.L / 2; is_ = lambda *c: (lambda m: np.isin(m.c, c)); painted = is_(PAINT); m.c[:] = PAINT
    belt = k.belt if callable(k.belt) else (lambda z: np.full_like(z, k.belt))
    # ---- underneath
    under = lambda m: m.v[:, 1] - k.under - .02 * 0; cut(m, under); paint(m, under, UNDER)
    # ---- wheel arches
    for ax in (k.wf, k.wr):
        ar = k.R + k.arch; xin = k.W / 2 - k.planF(ax) - .33; F = lambda m: np.maximum(np.hypot(m.v[:, 2] - ax, m.v[:, 1] - k.R - k.lift) - ar, xin - m.v[:, 0]); lipz = lambda m: np.hypot(m.v[:, 2] - ax, m.v[:, 1] - k.R - k.lift) - ar
        if k.cladding and level < 3: G = lambda m: np.maximum(lipz(m) - k.cladding, .3 - m.v[:, 0]); cut(m, G); paint(m, G, PLASTIC, painted)
        cut(m, F); s = m.side(F(m)) < 0; m = m.keep(~s); f = lipz(m); e = m.edge(np.ones(len(m.f), bool)); e = e[(np.abs(f[e]).max(1) < 1e-3) & (m.v[e][:, :, 0].min(1) > xin - .01)]
        if level < 2: extra += flange(m, e, (-.028, 0, 0), PAINT if not k.cladding else PLASTIC)
        r = ar + .012; dn = np.arcsin(np.clip((k.R + k.lift - k.under - .01) / r, 0, .9)); a = np.linspace(-dn, np.pi + dn, 25 if fine else 11 if level < 2 else 7); X = k.W / 2 - k.planF(ax) - .02; v = np.array([[x or max(xin, min(X, float(k.halfwide(k.R + k.lift + r * np.sin(q), ax + r * np.cos(q))) - .065)), k.R + k.lift + r * np.sin(q), ax + r * np.cos(q)] for x in (0, xin - .02) for q in a]); n_ = len(a); f = []
        for i in range(n_ - 1): f += [(i, i + 1, n_ + i + 1), (i, n_ + i + 1, n_ + i)]
        c0 = len(v); v = np.vstack([v, [[xin - .02, k.R + k.lift, ax]]]); f += [(n_ + i, n_ + i + 1, c0) for i in range(n_ - 1)]; lin = Mesh(v, f, c=UNDER).shade(30); t = lin.v[lin.f]; o = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); toward = np.array([X, k.R, ax]) - t.mean(1); lin.f[(o * toward).sum(1) < 0] = lin.f[(o * toward).sum(1) < 0][:, ::-1]; extra += lin.shade(30)
    side = lambda m: np.abs(m.n[m.f][:, :, 0].mean(1)) > .35
    # ---- windows: the cabin's outline drawn in, down to the waist
    cab = lambda m: k.CAB(k.bent(m.v[:, 0], m.v[:, 2]), m.v[:, 1]); above = lambda m: C(m, 1) > k.beltlow - .05; edge_ = lambda m: k.cabwide(C(m, 1), C(m, 2)); glass_side = lambda m: painted(m) & above(m) & (C(m, 0) > edge_(m) - k.sidew)
    dlo = k.dlo if k.dlo else lambda m: smax(smax(cab(m) + k.frame, belt(m.v[:, 2]) - m.v[:, 1], k.dloR), smax(k.cpillar(m.v[:, 1]) - m.v[:, 2], m.v[:, 1] - k.glasstop, .05), k.dloR)
    if level < 2 and k.sidewindows:
        for w_ in {k.sidew, k.topw}: cut(m, (lambda w_: lambda m: m.v[:, 0] - k.cabwide(m.v[:, 1], m.v[:, 2]) + w_)(w_), lambda m: painted(m) & above(m))
    ins = .012 if fine else .010; glass = []
    def pane(F, where, seal=ins, sink=.0045, c=RUBBER):
        nonlocal m
        if level < 2: grid(m, F, where, .05 if fine else .10)
        cut(m, F, where); s = paint(m, F, c, where); inside = lambda m: m.c == c if False else (m.side(F(m)) < 1e-6) & (m.c == c)
        if level < 3: cut(m, F, lambda m: m.c == c, -seal)
        g = (m.side(F(m)) < (-seal if level < 3 else 0)) & (m.c == c) & where_glass(m, F); m.c[g] = GLASS
        if fine: f = F(m); p = np.unique(m.f[g]); m.v[p] -= m.n[p] * sink
    where_glass = lambda m, F: np.ones(len(m.f), bool)
    if k.sidewindows: pane(dlo, glass_side)
    for z in k.pillars if k.sidewindows else []:                    # upright black bars between the panes
        P0 = lambda m: m.v[:, 2] - z[0] - z[2] * (m.v[:, 1] - k.beltlow); P = lambda m: np.abs(P0(m)) - z[1]; cut(m, P0, is_(GLASS), -z[1]); cut(m, P0, is_(GLASS), z[1]); s = (m.side(P(m)) < 1e-6) & (m.c == GLASS) & (m.n[m.f][:, :, 0].mean(1) > .35); m.c[s] = GLOSS
    top = lambda e: (lambda m: (m.c == PAINT) & above(m) & (C(m, 2) * e > k.screenz * (1 if e > 0 else 0)) & (m.n[m.f][:, :, 2].mean(1) * e > .10) & (C(m, 0) < edge_(m) - k.topw))
    if k.screenF: fs_ = k.screenF; ws = lambda m: smax(smax(np.abs(m.v[:, 0]) - (k.cabwide(m.v[:, 1], m.v[:, 2]) - fs_[2]), m.v[:, 1] - (fs_[1] - k.crownR * m.v[:, 0] ** 2), .06), fs_[0] + .05 * m.v[:, 0] ** 2 - m.v[:, 1], .05); pane(ws, top(1), k.fritw, c=k.frit)
    if k.screenR: r_ = k.screenR; rs = lambda m: smax(smax(np.abs(m.v[:, 0]) - (k.cabwide(m.v[:, 1], m.v[:, 2]) - r_[2]), m.v[:, 1] - (r_[1] - k.crownR * m.v[:, 0] ** 2), r_[3]), r_[0] - m.v[:, 1], r_[3]); pane(rs, top(-1), .026 if k.frit == RUBBER else .045, c=k.frit)
    for F_, w_, seal_ in (k.panes(k) if callable(k.panes) else k.panes): pane(F_, (lambda w_: lambda m: painted(m) & w_(m, C))(w_), seal_)      # any other windows, and the black bars across them
    for F_, h_, w_, c_ in (k.bars(k) if callable(k.bars) else k.bars):
        on_ = (lambda w_: lambda m: (m.c == GLASS) & w_(m, C))(w_); cut(m, F_, on_, -h_); cut(m, F_, on_, h_); m.c[(np.abs(m.side(F_(m))) < h_ + 1e-6) & on_(m) & (np.abs(F_(m)[m.f]).max(1) < h_ + 1e-5)] = c_
    lens = Mesh()
    # ---- lamps
    for end, spec in [(1, q) for q in many(k.lampF)] + [(-1, q) for q in many(k.lampR)]:
        O = Flat(outline(spec['line'], spec.get('soft', .010))); A = lambda m: k.around(m, end); L = lambda m: O(A(m), m.v[:, 1]); here = lambda m: (C(m, 2) * end > half - spec.get('reach', .95)) & painted(m); cut(m, L, here); paint(m, L, GAP, here)
        if level < 3: cut(m, L, lambda m: m.c == GAP, -.005)
        s = (m.side(L(m)) < (-.005 if level < 3 else 0)) & (m.c == GAP) & (C(m, 2) * end > half - spec.get('reach', .95)); s &= np.array(m.side(L(m))) < 0
        if end > 0 and level < 2:
            part = m.keep(s); m = m.keep(~s); part.c[:] = CLEAR; f = O(k.around(part, 1), part.v[:, 1]); lens += part; h = part.copy(); 
            for a in (-.016, -.034): h.slice(O(k.around(h, 1), h.v[:, 1]) - a)
            f = O(k.around(h, 1), h.v[:, 1]); q = step(-.004, -.034, f); deep = spec.get('deep', .055); h.v -= h.n * (q * .012)[:, None]; nz = np.clip(np.abs(h.n[:, 2]), 0, 1); h.v[:, 2] -= q * deep * (1 + 1.4 * (1 - nz)); h.v[:, 0] -= q * .012; h.c[:] = HOUSING; hs = h.shade(35); extra += hs; on = On(k.around(part, 1), part.v[:, 1], part.v, part.n)
            for kind, a, b, r in spec['parts']:
                p, nn = on(a, b); p = p[0] + np.array([-.010, 0, -.010 - deep * .52 * (1 + 1.4 * (1 - abs(nn[0][2])))]); n_ = 24 if fine else 12
                if kind == 'module':          # a square lens in a bright shroud
                    h_ = r * .62; sq = lambda s, z: np.array([[s * r * np.sign(np.cos(q)) * abs(np.cos(q)) ** .38, s * h_ * np.sign(np.sin(q)) * abs(np.sin(q)) ** .38, z] for q in np.linspace(0, 2 * np.pi, 28 if fine else 12, endpoint=False)])
                    def ringed(rs, c): v = np.vstack(rs); nn_ = len(rs[0]); i = np.arange(nn_); fs_x = [np.c_[j * nn_ + i, j * nn_ + (i + 1) % nn_, (j + 1) * nn_ + (i + 1) % nn_] for j in range(len(rs) - 1)] + [np.c_[j * nn_ + i, (j + 1) * nn_ + (i + 1) % nn_, (j + 1) * nn_ + i] for j in range(len(rs) - 1)]; return Mesh(v, np.vstack(fs_x), c=c).shade(35)
                    g = ringed([sq(1.30, -.004), sq(1.34, .020), sq(1.24, .021), sq(1.06, -.012)], CHROME); b_ = ringed([sq(1.06, -.012), sq(1.0, -.002), sq(.80, .006), sq(.45, .010), sq(.02, .011)], HEAD)
                    for q_ in (g, b_):
                        t_x = q_.v[q_.f]; up_ = np.cross(t_x[:, 1] - t_x[:, 0], t_x[:, 2] - t_x[:, 0])[:, 2].sum(); q_.f = q_.f[:, ::-1] if up_ < 0 else q_.f; q_.n = q_.shade(35).n if False else q_.n
                    g, b_ = g.shade(35), b_.shade(60)
                elif kind == 'proj': g = lathe([(-.03, r * .5), (-.02, r * .72), (.012, r * 1.02), (.018, r * 1.02), (.016, r * .94), (0, r * .80)], n_, 2, CHROME).shade(35); b_ = lathe([(-.004, r * .82), (.012, r * .72), (.022, r * .50), (.028, r * .22), (.029, 0)], n_, 2, HEAD).shade(60)
                else: g = lathe([(-.045, r * .16), (-.036, r * .45), (-.018, r * .78), (.012, r), (.016, r)], n_, 2, CHROME).shade(50); b_ = lathe([(-.04, r * .16), (-.012, r * .16), (-.004, r * .11), (0, 0)], 10, 2, HEAD if kind == 'refl' else TURN).shade(40)
                extra += g.move(p) + b_.move(p)
            for (c_, pts, r) in spec.get('strips', []): q_ = np.array(pts, float); t = np.linspace(0, 1, 14 if fine else 6); s_ = np.r_[0, np.cumsum(np.hypot(*np.diff(q_, axis=0).T))]; s_ /= s_[-1]; p, nn = on(np.interp(t, s_, q_[:, 0]), np.interp(t, s_, q_[:, 1])); extra += tube(p - nn * .010 + [0, 0, -.008], r, 6 if fine else 4, c_).shade(60)
        elif end > 0: m.c[s] = HEAD
        else:
            m.c[s] = RED
            if fine: p = np.unique(m.f[s]); f = L(m)[p]; m.v[p] += m.n[p] * (.006 * step(-.005, -.022, f))[:, None]      # the lens stands a little proud
            for c_, line in spec['parts']:
                if level > 2: continue
                Q = Flat(outline(line, .005)); B = lambda m: Q(A(m), m.v[:, 1]); w = lambda m: np.isin(m.c, (RED, BRAKE, TAIL)) & (C(m, 2) < 0); cut(m, B, w); paint(m, B, c_, w)
    # ---- openings in the nose: grilles, intakes
    for g in k.grilles if level < 3 else []:
        O = Flat(outline(g['line'], g.get('soft', .012))); e = g.get('end', 1); G = lambda m: O(k.around(m, e), m.v[:, 1]); here = lambda m: painted(m) & (C(m, 2) * e > half - .8); cut(m, G, here); s = (m.side(G(m)) < 0) & here(m)
        if level == 2: m.c[s] = PLASTIC; continue
        part = m.keep(s); rim = m.edge(s); back = part.copy(); back.v[:, 2] -= e * g.get('deep', .045); back.c[:] = GAP; u = np.unique(rim); extra += flange(m, rim, (0, 0, -e * g.get('deep', .045)), g.get('rim', PLASTIC)); m = m.keep(~s); extra += back; on = On(k.around(part, e), part.v[:, 1], part.v, part.n); ys = part.v[:, 1]; lo, hi_ = ys.min(), ys.max(); sm = O.line
        for i in range(g.get('bars', 0)):
            y = lo + (hi_ - lo) * (i + .5) / g['bars']; ln = O.line; xs = np.linspace(0, ln[:, 0].max(), 120); ok = O(xs, np.full(120, y)) < -.009
            if not ok.any(): continue
            xs = np.linspace(xs[ok].min(), xs[ok].min() + (xs[ok].max() - xs[ok].min()) * .985, 9 if fine else 5); p, nn = on(xs, np.full(len(xs), y)); extra += tube(p - np.array([0, 0, e * g.get('sink', .016)]), g.get('thick', .006), 6 if fine else 4, g.get('c', GLOSS), flat=g.get('flat', .6)).shade(50)
        if g.get('ring') and fine: ln = O.line; mid_ = np.array([ln[ln[:, 0] > 0][:, 0].mean() if g.get('ringed') else 0, (lo + hi_) / 2]); i0 = np.argmax(np.where(ln[:, 0] > .001, 0, 1)); pick = np.roll(ln, -i0, 0); pick = pick[pick[:, 0] > .001][::5]; pick = pick + (mid_ - pick) * .012; p, nn = on(pick[:, 0], pick[:, 1]); p[1:-1] = (p[:-2] + p[1:-1] * 2 + p[2:]) / 4; extra += tube(p + nn * .002, .005, 6, g['ring'], closed=False).shade(60)
    # ---- black lower parts and mouldings
    for g in k.black if level < 3 else []: G = lambda m: g[1](k, m); w = lambda m: painted(m); cut(m, G, w); paint(m, G, g[0], w)
    # ---- gaps between panels
    if level < 2:
        doors = k.doors
        for d in doors:
            D = lambda m: smax(smax(m.v[:, 2] - d['z1'](m.v[:, 1]), d['z0'](m.v[:, 1]) - m.v[:, 2], .05), k.sill - m.v[:, 1], .07); w = lambda m: painted(m) & side(m) & (C(m, 0) > .35) & (C(m, 1) < belt(C(m, 2)) + d.get('up', .02)); groove(m, D, lambda m: w(m) | ((m.c == PLASTIC) & side(m) & (C(m, 0) > .4)), fine=fine)
        if k.flap and fine:
            fl = lambda m: rbox2(m.v[:, 2] - k.flap[0], m.v[:, 1] - k.flap[1], .080, .075, .03); k._flap = fl
        for name, F, w in k.lines(k): groove(m, lambda m: F(m), lambda m: painted(m) & w(m, C, up), fine=fine, round_=name in ("sliding door", "door", "tailgate"))
    return m, lens, extra

def finish(k, level=0):
    """a whole vehicle, both sides: (solid, glass, wheel)"""
    import parts as P
    if k.two: return both_sides(k, level)
    m, lens, extra = build(k, level); g = np.isin(m.c, SEE_THROUGH); shell = m.copy(); half = m.keep(~g) + extra; clear = m.keep(g) + lens if level < 2 else Mesh()
    if level == 2: half = m + extra
    if level == 3: q = m + extra; q = q + q.mirror(); [q := q + f(k, 3) for f in k.more]; return q + stickers(k, q), Mesh(), None
    half = half + P.mirrors(k, level)
    if level < 2: half = half + P.handles(k, level)
    if (k.inside or k.lined) and level < 2:
        lin_ = shell.keep(~g)
        if level == 0: q_ = build(k, 1)[0]; lin_ = q_.keep(~np.isin(q_.c, SEE_THROUGH))      # the coarser skin, whose window edges are still cut clean
        half = half + P.lining(k, lin_, level == 0)
    other = half.mirror()
    if level == 0 and k.flap:      # the fuel filler's on one side only
        fl = lambda m: rbox2(m.v[:, 2] - k.flap[0], m.v[:, 1] - k.flap[1], .080, .075, .03); groove(half, fl, lambda m: (m.c == PAINT) & (m.v[m.f][:, :, 0].mean(1) > .5))
    both = half + other + P.plate(k, 1, level) + (Mesh() if getattr(k, 'noplate', False) else P.plate(k, -1, level))
    if k.inside and level < 2: both = both + P.cabin(k, level)
    if level == 0: both = both + (P.wipers(k) if k.screenF else Mesh()) + P.small(k)
    for f in k.more: both = both + f(k, level)
    both = both + stickers(k, both)
    return both, clear + clear.mirror() if len(clear.f) else clear, P.wheel(k.R, k.rim, k.tyre, k.wheels[0], level)

def stickers(k, m):
    """signwriting: patches of the paintwork taken off, put back a hair prouder with their place on the artwork (0 side, 1 back, 2 front, 3 the sign box) in the spare numbers; which artwork is up to the vehicle in the game"""
    o = Mesh()
    for slot, where, (a0, a1, b0, b1) in k.decals:
        t = m.n[m.f].mean(1); on = m.c == PAINT; ax = 2 if where in ('left', 'right') else 0; d, s = {'right': (0, 1), 'left': (0, -1), 'back': (2, -1), 'front': (2, 1)}[where]; mid = m.v[m.f].mean(1); on &= (t[:, d] * s > .30) & (mid[:, d] * s > (k.W / 2 - .26 if d == 0 else .3)); q = m.keep(on)
        if not len(q.f): continue
        for A, v in ((ax, a0), (ax, a1), (1, b0), (1, b1)): q.slice(q.v[:, A] - v)
        c = q.v[q.f].mean(1); q = q.keep((c[:, ax] > a0) & (c[:, ax] < a1) & (c[:, 1] > b0) & (c[:, 1] < b1))
        if not len(q.f): continue
        u = (q.v[:, ax] - a0) / (a1 - a0); u = 1 - u if where in ('left', 'front') else u; q.a = np.c_[np.clip(u, .0005, .9995) + slot, np.clip((q.v[:, 1] - b0) / (b1 - b0), .001, .999)]; q.v = q.v + q.n * .0025; q.c[:] = LIVERY; o = o + q
    return o
def both_sides(k, level):
    """where the two sides aren't alike (a bus has its doors on the left)"""
    import parts as P
    solid, clear = Mesh(), Mesh()
    for s in (1, -1):
        k.side = s; m, lens, extra = build(k, level); g = np.isin(m.c, SEE_THROUGH); half = m.keep(~g) + extra if level < 2 else m + extra
        if level < 3: half = half + P.mirrors(k, level)
        if k.lined and level < 2: half = half + P.lining(k, m.keep(~g))
        c = m.keep(g) + lens if level < 2 else Mesh(); solid = solid + (half if s > 0 else half.mirror()); clear = clear + (c if s > 0 else c.mirror())
    if level < 3: solid = solid + P.plate(k, 1, level) + P.plate(k, -1, level)
    if level == 0: solid = solid + P.small(k)
    for f in k.more: solid = solid + f(k, level)
    return solid + stickers(k, solid), clear, P.wheel(k.R, k.rim, k.tyre, k.wheels[0], level) if level < 3 else None
