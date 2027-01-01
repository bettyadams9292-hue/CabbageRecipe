"""Digs out the ground for anything a vehicle has to get into: works, sheds, trade units, retail sheds, depots, filling stations, the shops with yards (Leeko, 1 Jan 2027: no steps at a shutter).
A building's floor stands at its highest corner (World/Land.cs), so on a slope the doors downhill were left up a brick step. Each site is made level, three metres wider than the building all
round and seven in front, and eased back into the land over the next fourteen. Streets, water and the railway are never moved. Runs on the land as land.py left it, kept in land-natural.bytes:
  python3 Tools/Town/level.py"""
import os, sys, struct, math, zlib, numpy as np
from scipy import ndimage as nd
H_ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H_); import plan
W = os.path.join(H_, '../../Assets/HardGraft/Resources/World/'); F = W + 'land.bytes'; K = os.path.join(H_, 'land-natural.bytes')
b = open(F, 'rb').read(); kind, x0, z0, nx, nz, step, unit = struct.unpack_from('<iffiiff', b); head = 28; low = 0
if kind == 0x4C414E45: low = struct.unpack_from('<f', b, 28)[0]; head = 32
if not os.path.exists(K): open(K, 'wb').write(zlib.compress(b[head:head + nx * nz * 2], 9))
H = np.frombuffer(zlib.decompress(open(K, 'rb').read()), '<u2').reshape(nz, nx).astype(float) * unit + low; was = H.copy()
d = plan.Plan(corrections=W + 'corrections.txt'); X, Z = np.meshgrid(x0 + np.arange(nx) * step, z0 + np.arange(nz) * step)
def at(G, x, z): return float(nd.map_coordinates(G, [[(z - z0) / step], [(x - x0) / step]], order=1, mode='nearest')[0])
WHICH = ('unit.', 'shed.', 'trade.', 'retail.', 'pets.', 'motors.', 'grow.', 'tools.', 'bus.depot', 'fire.station', 'shop.petrol', 'shop.super', 'park.decks')
keep = np.full(H.shape, 1e9)   # how far from anything that mustn't move
def line(pts, half):
    for a, e in zip(pts, pts[1:]):
        r = half + 12; i0, i1 = [int(np.clip((v - x0) / step, 0, nx - 1)) for v in (min(a[0], e[0]) - r, max(a[0], e[0]) + r + step)]; j0, j1 = [int(np.clip((v - z0) / step, 0, nz - 1)) for v in (min(a[1], e[1]) - r, max(a[1], e[1]) + r + step)]; x, z = X[j0:j1 + 1, i0:i1 + 1], Z[j0:j1 + 1, i0:i1 + 1]; dx, dz = e[0] - a[0], e[1] - a[1]; t = np.clip(((x - a[0]) * dx + (z - a[1]) * dz) / max(1e-6, dx * dx + dz * dz), 0, 1); q = np.hypot(x - a[0] - t * dx, z - a[1] - t * dz) - half; keep[j0:j1 + 1, i0:i1 + 1] = np.minimum(keep[j0:j1 + 1, i0:i1 + 1], q)
for s in d.streets: line(s.pts, s.w / 2 + s.fw)
for l in (d.canal, d.burn): line(l, 14)
for l in (d.netro if isinstance(d.netro, list) else []):
    try: line(getattr(l, 'pts', l), 9)
    except Exception: pass
free = np.clip(keep / 5, 0, 1); free = free * free * (3 - 2 * free); top = np.zeros(H.shape); total = np.zeros(H.shape); sites = []
for p in d.plots:
    m = d.models[p.model]
    if not m.startswith(WHICH) or p.half == 2: continue
    w, _, l = d.sizes[m]; a = math.radians(p.yaw); f = (math.sin(a), math.cos(a)); r = (f[1], -f[0]); cs = [(p.house[0] + r[0] * u * (w / 2 - .3) + f[0] * v * (l / 2 - .3), p.house[1] + r[1] * u * (w / 2 - .3) + f[1] * v * (l / 2 - .3)) for u in (-1, 0, 1) for v in (-1, 0, 1)]; door = at(H, p.house[0] + f[0] * (l / 2 + 2), p.house[1] + f[1] * (l / 2 + 2))
    y = .35 * np.mean([at(H, *c) for c in cs]) + .65 * door; i, j = (p.house[0] - x0) / step, (p.house[1] - z0) / step; R = int((math.hypot(w, l) / 2 + 24) / step) + 1; s = np.s_[max(0, int(j) - R):int(j) + R + 2, max(0, int(i) - R):int(i) + R + 2]
    dx, dz = X[s] - p.house[0], Z[s] - p.house[1]; u, v = dx * r[0] + dz * r[1], dx * f[0] + dz * f[1]; ox = np.maximum(np.abs(u) - w / 2 - 3, 0); oz = np.where(v > 0, np.maximum(v - l / 2 - 7, 0), np.maximum(-v - l / 2 - 3, 0)); o = np.clip(1 - np.hypot(ox, oz) / 14, 0, 1); o = o * o * (3 - 2 * o); o = np.minimum(o, free[s]) ** 1.0; k = o ** 4; top[s] += k * (y * o + H[s] * (1 - o)); total[s] += k; sites.append((m, p, cs, f, l))
G = np.where(total > 1e-6, top / np.maximum(total, 1e-6), H); amount = np.clip(total ** .25, 0, 1); G = H + (G - H) * (amount > 0)
def steps(M): return np.array([max(at(M, *c) for c in cs) - at(M, p.house[0] + f[0] * (l / 2 + .6), p.house[1] + f[1] * (l / 2 + .6)) for m, p, cs, f, l in sites])
a_, c_ = steps(was), steps(G); print(len(sites), 'sites; step up at the front before: mean %.2f, worst %.2f, over 15 cm %d; after: mean %.2f, worst %.2f, over 15 cm %d' % (a_.mean(), a_.max(), (a_ > .15).sum(), c_.mean(), c_.max(), (c_ > .15).sum()))
for q in np.argsort(-c_)[:12]: print('  %.2f' % c_[q], sites[q][0], [round(v) for v in sites[q][1].house])
print('moved at most %.2f m; on streets %.3f' % (np.abs(G - was).max(), np.abs(G - was)[keep <= 0].max()))
open(F, 'wb').write(b[:head] + np.clip(np.round((G - low) / unit), 0, 65535).astype('<u2').tobytes() + b[head + nx * nz * 2:])
