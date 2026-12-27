#!/usr/bin/env python3
"""The lie of the land (Assets/HardGraft/Resources/World/land.bytes), from the town plan (town.bytes).

Heights in metres every 4 m, river level = 0. The land climbs north from the river; the burn has cut a dene; the canal
runs in level pounds with a lock between each; the railway has an easy grade; the game's own streets are kept gentle.
Run: python3 Tools/Town/land.py   A picture goes to Logs/land.png and the steepest streets are printed.
"""
import os, struct, sys
import numpy as np
from scipy import ndimage as nd
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); W = ROOT + '/Assets/HardGraft/Resources/World/'

def town():
    b = open(W + 'town.bytes', 'rb').read(); o = [0]
    def R(f): v = struct.unpack_from('<' + f, b, o[0]); o[0] += struct.calcsize('<' + f); return v
    def S(): n = R('H')[0]; s = b[o[0]:o[0] + n].decode(); o[0] += n; return s
    def L(f): return [f() for _ in range(R('i')[0])]
    P = lambda: R('ff'); R('ii'); names = [L(S) for _ in range(7)]; S()
    st = L(lambda: (S(), R('Bff'), R('B'), S(), L(P))); L(lambda: (P(), R('B'))); L(lambda: (R('HHH'), L(P))); pl = L(lambda: (R('HBBBBHB'), P(), R('ffii'), R('8f')))
    L(lambda: R('BB8f')); L(lambda: R('BB4fi')); L(lambda: R('H5f')); L(lambda: R('H4f')); L(lambda: R('3fHB')); L(lambda: R('4fB')); L(lambda: (S(), R('3f'))); L(lambda: R('H3f')); L(lambda: R('H3fB')); L(lambda: R('3f')); L(lambda: R('H3f'))
    river, canal, burn, rail = L(P), L(P), L(P), L(P); opn = L(lambda: (S(), R('B')[0], L(P)))
    return dict(streets=st, plots=pl, river=river, canal=canal, burn=burn, rail=rail, open=opn)
T = town()
C = 4; X0, X1, Z0, Z1 = -2400, 2400, -1500, 1800
xs = np.arange(X0, X1 + 1, C, float); zs = np.arange(Z0, Z1 + 1, C, float); X, Z = np.meshgrid(xs, zs)
def near(line, ext=False):
    """Distance to a line, and how far along it the nearest point is."""
    p = np.array(line, float)
    if ext: p[0] += (p[0] - p[1]) / np.hypot(*(p[0] - p[1])) * 1500; p[-1] += (p[-1] - p[-2]) / np.hypot(*(p[-1] - p[-2])) * 1500
    best = np.full(X.shape, 1e9); at = np.zeros(X.shape); s = 0
    for a, b in zip(p, p[1:]):
        d = b - a; l = np.hypot(*d); t = np.clip(((X - a[0]) * d[0] + (Z - a[1]) * d[1]) / l / l, 0, 1); e = np.hypot(X - a[0] - t * d[0], Z - a[1] - t * d[1]); m = e < best; best[m] = e[m]; at[m] = (s + t * l)[m]; s += l
    return best, at, p, s
sm = lambda x: (lambda t: t * t * t * (t * (6 * t - 15) + 10))(np.clip(x, 0, 1))
def hill(x, z, h, rx, rz=None, turn=0):
    rz = rz or rx; a = np.radians(turn); u = (X - x) * np.cos(a) + (Z - z) * np.sin(a); v = -(X - x) * np.sin(a) + (Z - z) * np.cos(a); return h * np.exp(-(u * u / rx / rx + v * v / rz / rz))
def noise(size, seed):
    r = np.random.default_rng(seed); g = r.normal(size=(int((Z1 - Z0) / size) + 6, int((X1 - X0) / size) + 6)); q = nd.map_coordinates(g, [(Z - Z0) / size + 2, (X - X0) / size + 2], order=3); return q / q.std()
def sample(H, pts):
    p = np.atleast_2d(np.array(pts, float)); return nd.map_coordinates(H, [(p[:, 1] - Z0) / C, (p[:, 0] - X0) / C], order=1, mode='nearest')

# ---- the valley: how far north of the river's bank
rv = np.array([p for p in T['river'] if p[1] > -700]); bank = np.interp(X, rv[:, 0], rv[:, 1]); n = Z - bank
H = 5.5 * sm((n - 25) / 330) + 7.5 * sm((n - 260) / 620) + 15 * sm((n - 700) / 900)
# ---- hills and hollows
H += hill(120, 520, 7.5, 300, 210, 25) + hill(-300, 700, 5, 260) + hill(-1450, 300, 13, 420, 520) + hill(-700, 330, 6, 260, 200) + hill(1290, 330, 7, 330, 260) + hill(820, 60, 5.5, 170, 260) + hill(520, 190, 4.5, 170) + hill(-420, -210, 3.0, 230, 150) + hill(980, -330, 4.5, 240, 170) + hill(-560, -480, 2.4, 170, 70)
H -= hill(-60, 130, 3.5, 220, 160) + hill(330, -330, 2.0, 200)
H += (noise(340, 5) * 1.25 + noise(150, 9) * 0.32) * sm((n - 40) / 200)
H = np.maximum(H, 0) * sm((n - 12) / 60)
# the game's own streets are eased: their buildings are longer than a house
game = [s[4] for s in T['streets'] if s[3]]; soft = nd.gaussian_filter(H, 85 / C); g = np.min([near(l)[0] for l in game], 0); k = 1 - sm((g - 28) / 120); H = H * (1 - k) + soft * k
# ---- the burn: a dene, deepest in the middle of town, its bed always falling to the river
d, s, p, L = near(T['burn']); dep = 6.5 * sm(s / 260) * (1 - 0.55 * sm((s - (L - 420)) / 380)); H -= dep * np.exp(-(d / 74) ** 2)
bed = sample(H, [np.array(p[0]) + 0 for _ in range(1)])
S_ = np.arange(0, L + 1, 4); acc = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; pts = np.c_[np.interp(S_, acc, p[:, 0]), np.interp(S_, acc, p[:, 1])]
now = sample(H, pts); fall = np.minimum.accumulate(now); fall = nd.gaussian_filter1d(np.minimum.accumulate(nd.gaussian_filter1d(fall, 10)), 6); H += (np.interp(s, S_, fall) - np.interp(s, S_, now)) * (1 - sm((d - 5) / 75))
# ---- the canal: level pounds, a lock at each step
d, s, p, L = near(T['canal']); acc = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; S_ = np.arange(0, L + 1, 4); pts = np.c_[np.interp(S_, acc, p[:, 0]), np.interp(S_, acc, p[:, 1])]
low = np.minimum.accumulate(nd.gaussian_filter1d(sample(H, pts), 25)); DROP = 2.6; end = 0.0; top = low[0]; nl = max(1, int(round((top - end) / DROP))); DROP = (top - end) / nl
cross = []
for q in T['streets']:
    for a, b in zip(q[4], q[4][1:]):
        for i in range(0, len(pts) - 1, 2):
            u, v = pts[i], pts[min(i + 2, len(pts) - 1)]; f = lambda p, q, r: (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0])
            if f(a, b, u) * f(a, b, v) < 0 and f(u, v, a) * f(u, v, b) < 0: cross.append(S_[i])
locks = []
for i in range(nl):
    want = top - DROP * (i + .5); j = S_[np.argmin(np.abs(low - want))]
    ok = [q for q in np.arange(40, L - 60, 4) if all(abs(q - c) > 48 for c in cross) and all(abs(q - l) > 90 for l in locks)]; locks.append(min(ok, key=lambda q: abs(q - j)))
locks.sort(); LEN = 16.0
lev = np.full(S_.shape, top); 
for l in locks: lev -= DROP * np.clip((S_ - l + LEN / 2) / LEN, 0, 1)
easy = nd.gaussian_filter1d(lev, 22); w_ = sm((d - 11) / 34)   # the step is the lock's own: the land beside it slopes
H += (np.interp(s, S_, lev) * (1 - w_) + np.interp(s, S_, easy) * w_ - np.interp(s, S_, sample(H, pts))) * (1 - sm((d - 12) / 125))
# ---- the railway: an easy grade from the west, on the level at the forecourt
d, s, p, L = near(T['rail'], True); rx = np.clip(X, -2400, -60); base = nd.gaussian_filter(H, 260 / C); keep = 1 - np.exp(-(near(T['burn'])[0] / 95) ** 2)
line = lambda x: np.interp(x, xs, nd.gaussian_filter1d(sample(base, np.c_[xs, np.interp(xs, [-1500, -1000, -600, -400, -222], [-386, -384, -378, -374, -374])]), 40))
H += (line(rx) - H) * (1 - sm((d - 11) / 60)) * keep * (1 - sm((X + 200) / 120))
# ---- the pit heap, grassed over
heap = next(o for o in T['open'] if o[0] == 'Pit Heap Common')[2]; hc = np.mean(heap, 0); print('pit heap', np.round(heap), np.round(hc))
H += 15.5 * np.exp(-(((X - hc[0]) / 62) ** 2 + ((Z - hc[1]) / 95) ** 2) ** 1.35)
# ---- ponds: a level sheet of water in a hollow
import cv2
def kind(name): return np.array(next(o for o in T['open'] if o[0] == name)[2])
def inside(poly):
    m = np.zeros(X.shape, np.uint8); cv2.fillPoly(m, [np.round((poly - [X0, Z0]) / C).astype(np.int32)], 1); return cv2.distanceTransform(m, cv2.DIST_L2, 5) * C
ponds = []
H = nd.gaussian_filter(H, 1.6)
def pond(name, x, z, rx, rz, turn):
    global H
    a = np.radians(turn); u = (X - x) * np.cos(a) + (Z - z) * np.sin(a); v = -(X - x) * np.sin(a) + (Z - z) * np.cos(a); r = np.hypot(u / rx, v / rz); lev = float(sample(H, [(x, z)])[0]) - 0.2
    H += (lev - H) * (1 - sm((r - 1.12) / .75)); H -= 1.1 * (1 - sm((r - .55) / .5)); ponds.append((name, x, z, rx, rz, turn, lev))
for nm, rx, rz, t in (('Victoria Park', 30, 19, 20), ('Hale Park', 26, 34, 10)):
    e = inside(kind(nm)); i = np.unravel_index(np.argmax(e), e.shape); pond(nm, float(X[i]), float(Z[i]), min(rx, e.max() * .42), min(rz, e.max() * .42), t)
pond('Moor pond', -1330, -230, 34, 22, -15); pond('Far field pond', 1330, 250, 24, 17, 40)
H = np.maximum(H, 0); H[n < 6] = 0
open(W + 'land.bytes', 'wb').write(struct.pack('<iffiiff', 0x4C414E44, X0, Z0, len(xs), len(zs), C, 0.001) + np.round(H * 1000).astype('<u2').tobytes())
tx = ['# ponds: x z rx rz turn level'] + ['pond %.1f %.1f %.1f %.1f %.1f %.3f' % q[1:] for q in ponds]
ca = lambda q: np.array([np.interp(q, acc, 0 * acc), 0])
P2 = lambda q: (float(np.interp(q, S_, pts[:, 0])), float(np.interp(q, S_, pts[:, 1])))
for l in locks: a, b = P2(l - LEN / 2), P2(l + LEN / 2); tx.append('lock %.2f %.2f %.2f %.2f %.3f %.3f' % (*a, *b, float(np.interp(l - LEN / 2 - 1, S_, lev)), float(np.interp(l + LEN / 2 + 1, S_, lev))))
open(W + 'waters.txt', 'w').write('\n'.join(tx) + '\n'); print('\n'.join(tx))
# ---- how steep are the streets
def steep(line):
    a = np.array(line, float); q = np.r_[0, np.cumsum(np.hypot(*np.diff(a, axis=0).T))]; t = np.arange(0, q[-1], 8.0); h = sample(H, np.c_[np.interp(t, q, a[:, 0]), np.interp(t, q, a[:, 1])]); return (np.abs(np.diff(h)) / 8).max() if len(h) > 1 else 0, h.min(), h.max()
r = sorted(((*steep(s[4]), s[0], bool(s[3])) for s in T['streets']), reverse=True); G = np.array([q[0] for q in r])
print('range %.1f to %.1f m; steepest per street: median %.1f%%, over 8%%: %d of %d' % (H.min(), H[(X > -1500) & (X < 1420) & (Z < 830)].max(), np.median(G) * 100, (G > .08).sum(), len(G)))
for q in r[:14]: print('  %.1f%%  %s' % (q[0] * 100, q[3]))
print('game streets', ['%s %.1f%% %.1f' % (q[3], q[0] * 100, q[2]) for q in r if q[4]][:16])
gz, gx = np.gradient(H, C); sl = np.hypot(gz, gx); hp = np.array([p[1] for p in T['plots']]); print('slope at houses: median %.1f%% 95th %.1f%% worst %.1f%%' % tuple(100 * np.percentile(sample(sl, hp), q) for q in (50, 95, 100)))
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
f, a = plt.subplots(figsize=(17, 9)); m = (slice(np.searchsorted(zs, -700), np.searchsorted(zs, 900)), slice(np.searchsorted(xs, -1520), np.searchsorted(xs, 1440))); ls = matplotlib.colors.LightSource(315, 40)
a.imshow(ls.shade(H[m], plt.cm.gist_earth, vert_exag=6, dx=C, dy=C, vmin=-10, vmax=45), extent=(-1520, 1440, -700, 900), origin='lower'); c = a.contour(xs[m[1]], zs[m[0]], H[m], np.arange(0, 60, 2), colors='k', linewidths=.4); a.clabel(c, fontsize=7)
for s in T['streets']: a.plot(*zip(*s[4]), color='#c02020' if s[3] else '#444', lw=1.6 if s[3] else .8)
for k_, c_ in (('canal', 'b'), ('burn', 'c'), ('rail', 'm')): a.plot(*zip(*T[k_]), c_, lw=2)
for l in locks: a.plot(*P2(l), 'wo', ms=7, mec='k')
for q in ponds: a.plot(q[1], q[2], 'co', ms=9)
a.set_xlim(-1520, 1440); a.set_ylim(-700, 900); f.tight_layout(); os.makedirs(ROOT + '/Logs', exist_ok=True); f.savefig(ROOT + '/Logs/land.png', dpi=75)
