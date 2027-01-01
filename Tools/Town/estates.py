"""Finds room on the estates' open grass for tower blocks and flats, and writes Resources/World/estates.txt (read by Town/Estates.cs).
Nothing is knocked down: a block only goes where there's clear ground for it, a path to the street and somewhere to leave a car.   python3 Tools/Town/estates.py"""
import struct, math, os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/HardGraft/Resources/'); b = open(R + 'World/town.bytes', 'rb').read(); o = 0
def u(f):
    global o; v = struct.unpack_from('<' + f, b, o); o += struct.calcsize('<' + f); return v if len(v) > 1 else v[0]
def S():
    global o; n = u('H'); s = b[o:o + n].decode(); o += n; return s
def L(f): return [f() for _ in range(u('i'))]
P = lambda: u('ff')
assert u('i') == 0x48475431; u('i'); cls = L(S); profs = L(S); models = L(S); L(S); L(S); kinds = L(S); names = L(S); S()
streets = L(lambda: (S(), u('B'), u('f'), u('f'), u('B'), S(), L(P))); L(lambda: (P(), u('B'))); L(lambda: (u('HHH'), L(P)))
plots = L(lambda: (u('H'), u('B'), u('B'), u('B'), u('B'), u('H'), u('B'), P(), u('f'), u('f'), u('i'), u('i'), (P(), P(), P(), P())))
surfs = L(lambda: (u('B'), u('B'), P(), P(), P(), P())); bounds = L(lambda: (u('B'), u('B'), P(), P(), u('i'))); L(lambda: (u('H'), P(), u('f'), u('f'), u('f'))); items = L(lambda: (u('H'), P(), u('f'), u('f'))); L(lambda: (P(), u('f'), u('H'), u('B'))); lamps = L(lambda: (P(), P(), u('B'))); L(lambda: (S(), P(), u('f'))); L(lambda: (u('H'), P(), u('f'))); L(lambda: (u('H'), P(), u('f'), u('B'))); L(lambda: (P(), u('f'))); L(lambda: (u('H'), P(), u('f')))
river, canal, burn, rail = L(P), L(P), L(P), L(P); opens = L(lambda: (S(), u('B'), L(P))); gx, gz = u('ff'); gw, gh = u('ii')
def grid():
    a = []
    for _ in range(u('i')): v = u('B'); a += [v] * u('H')
    return np.array(a, np.uint8).reshape(gh, gw)
land = grid(); wild = grid(); paths = L(lambda: (u('f'), L(P)))
T = lambda p: (p[0] - gx, p[1] - gz)
im = Image.new('L', (gw, gh), 0); D = ImageDraw.Draw(im); road = Image.new('L', (gw, gh), 0); DR = ImageDraw.Draw(road)
for p in plots: D.polygon([T(q) for q in p[-1]], fill=1)
for q in surfs: D.polygon([T(c) for c in q[2:]], fill=1)
for g in bounds: D.line([T(g[2]), T(g[3])], fill=1, width=1)
for l in (river, canal, burn, rail):
    if len(l) > 1: D.line([T(q) for q in l], fill=1, width=34)
for w, l in paths: DR.line([T(q) for q in l], fill=1, width=int(w + 1))   # a path will do to come out on
for n, k, p in opens:
    if n.endswith('School') or 'Cemetery' in n or 'Church' in n or 'Allot' in n or 'Car Park' in n:
        if len(p) > 2: D.polygon([T(q) for q in p], fill=1)
        else: x, z = T(p[0]); D.ellipse([x - 32, z - 32, x + 32, z + 32], fill=1)
for s in streets:
    if len(s[-1]) > 1: DR.line([T(q) for q in s[-1]], fill=1, width=int(s[2] + 2 * s[3] + 1))
# The Netro (Resources/World/netro.txt): keep clear of the line.
for l in open(R + 'World/netro.txt'):
    f = l.split()
    try: q = [float(v) for v in f[:4]]
    except ValueError: continue
    if len(q) >= 3 and gx < q[0] < gx + gw and gz < q[2 if len(q) > 2 else 1] < gz + gh: x, z = T((q[0], q[2])); D.ellipse([x - 12, z - 12, x + 12, z + 12], fill=1)
# Marked ground (a school's, a churchyard, a car park) that one kind of building may stand on: nothing of the plan's but the grass or the tarmac.
im2 = Image.new('L', (gw, gh), 0); D2 = ImageDraw.Draw(im2)
for p in plots: D2.polygon([T(q) for q in p[-1]], fill=1)
for g in bounds: D2.line([T(g[2]), T(g[3])], fill=1, width=1)
for l in (river, canal, burn, rail):
    if len(l) > 1: D2.line([T(q) for q in l], fill=1, width=34)
hard2 = (np.array(im2) > 0)
im3 = Image.new('L', (gw, gh), 0); D3 = ImageDraw.Draw(im3); [D3.polygon([T(q) for q in p[-1]], fill=1) for p in plots]; yards = np.array(im3) > 0   # nobody's garden is walked through; a fence round open ground gets a gap (Estates.Gaps)
lb = open(R + 'World/land.bytes', 'rb').read(); lk, lx, lz, ln, lm, ls, lu = struct.unpack_from('<iffiiff', lb, 0); lo = struct.unpack_from('<f', lb, 28)[0] if lk == 0x4C414E45 else 0; LH = np.frombuffer(lb, '<u2', ln * lm, 32 if lk == 0x4C414E45 else 28).reshape(lm, ln)
def drop(x, z, yaw, w, d):
    """How much the ground falls under a building, corner to corner: a big one wants it nearly level."""
    v = [LH[min(lm - 1, max(0, round((b - lz) / ls))), min(ln - 1, max(0, round((a - lx) / ls)))] * lu for a, b in [(x + u * w / 2 * math.cos(yaw) + q * d / 2 * math.sin(yaw), z - u * w / 2 * math.sin(yaw) + q * d / 2 * math.cos(yaw)) for u in (-1, 0, 1) for q in (-1, 0, 1)]]; return max(v) - min(v)
lane = Image.new('L', (gw, gh), 0); DL = ImageDraw.Draw(lane)   # the same without footpaths
for s in streets:
    if len(s[-1]) > 1 and s[2] > 3.2: DL.line([T(q) for q in s[-1]], fill=1, width=int(s[2] + 2 * s[3] + 1))
lane = np.array(lane) > 0
def site(id, x, z, r, on, clear=3, gap=(3, 60), step=2, over=False, steep=2.0):
    """The best place for it within r metres on one of these kinds of ground, its front to the nearest road."""
    global hard2
    w, h, d = SIZE[id]; street = lane if over else np.array(road) > 0; walk = np.array(road) > 0; full = hard2 | street | ~np.isin(land, [kinds.index(k) for k in on]); near = nd.distance_transform_edt(~street); best = None
    for dx in range(-r, r + 1, step):
        for dz in range(-r, r + 1, step):
            px, pz = x + dx, z + dz; i, j = int(px - gx), int(pz - gz)
            if not (0 <= i < gw and 0 <= j < gh) or full[j, i]: continue
            for a in range(0, 360, 5 if step == 1 else 10):
                yaw = math.radians(a); s, c = math.sin(yaw), math.cos(yaw); f = [near[min(gh - 1, max(0, int(pz + c * (d / 2) - s * u - gz))), min(gw - 1, max(0, int(px + s * (d / 2) + c * u - gx)))] for u in (-w * .4, 0, w * .4)]
                if min(f) < gap[0] or max(f) > gap[1] + 25: continue
                fall = drop(px, pz, yaw, w, d); score = -abs(f[1] - (gap[0] + 6)) - 1.5 * (max(f) - min(f)) - math.hypot(dx, dz) * .05 - 12 * max(0, fall - .5)
                if fall > steep: continue
                if over: q_ = Image.new('L', (gw, gh), 0) if best is None or score > best[0] else None; score -= .15 * int((walk & (np.array(q_) > 0)).sum()) if q_ is not None and not ImageDraw.Draw(q_).polygon([T(k) for k in rect(px, pz, yaw, w, d)], fill=1) else 0
                if best and score <= best[0] or not free(rect(px, pz, yaw, w + 2 * clear, d + 2 * clear), full): continue
                best = (score, px, pz, a)
    if best: q = Image.fromarray(hard2.astype(np.uint8)); ImageDraw.Draw(q).polygon([T(k) for k in rect(best[1], best[2], math.radians(best[3]), w + 4, d + 4)], fill=1); hard2 = np.array(q) > 0
    return best
GRASS = ('green', 'common', 'field', 'none', 'verge', 'gap')
SITES = [('school.new', 350, 649, 4, ('school',), 'grass', dict(steep=3.4, gap=(3, 95))), ('school.board', 440, 45, 80, ('school',), 'grass'), ('church.parish', -800, -456, 4, ('churchyard',), 'grass', dict(over=True, clear=1, gap=(3, 90))), ('shop.super', 802, -62, 100, ('carpark',), 'yard'), ('park.decks', 213, -151, 40, ('carpark',), 'yard'), ('park.decks', 672, -245, 60, ('carpark',), 'yard'), ('fire.station', 230, -326, 50, ('carpark',), 'yard'), ('club.social', 1020, -135, 6, GRASS + ('riverside', 'canalside'), 'grass', dict(gap=(3, 12))), ('health.centre', -808, 327, 12, GRASS, 'grass', dict(gap=(3, 12))), ('library.town', 342, -288, 45, ('carpark',), 'yard'),
         ('bus.depot', 76, 220, 40, ('carpark',), 'yard'), ('shop.petrol', 802, 20, 90, ('carpark',), 'yard'), ('flats.river.a', 490, -400, 70, ('carpark', 'riverside'), 'yard'), ('flats.river.b', 646, -380, 70, ('carpark', 'riverside'), 'yard'), ('flats.store.a', 306, -470, 60, ('carpark', 'yard'), 'yard'), ('flats.store.b', 122, -474, 60, ('carpark', 'yard'), 'yard'), ('flats.store.b', 241, -535, 60, ('carpark', 'yard', 'quay'), 'yard')]
# put there by hand: what, x, z, which way, metres of path from its door
SET = [('flats.deck', -164, -135, 90), ('flats.deck', 1015, -203, 0)]
SWAPS = ['swap | ns011 | home.prefab home.prefab.b | 100 | Moor Lane | *', 'swap | xxjwcyov | office.slab | 34 | * | offices', 'swap | xxjwcyov | bank.a bank.b | 34 | * | highstreet', 'swap | rl5wrk3s | office.glass office.concrete office.concrete | 60 | * | *', 'swap | shed | retail.a retail.b retail.c retail.d retail.e | 100 | Bypass Trade Park,Enterprise Way | *', 'swap | shed | shed.a1 shed.a2 shed.a3 shed.b1 shed.b2 shed.b3 shed.c1 shed.c2 shed.c3 shed.d1 shed.d2 shed.d3 | 100 | * | *', 'swap | unit | unit.a1 unit.a2 unit.a3 unit.b1 unit.b2 unit.b3 unit.c1 unit.c2 unit.c3 trade.a trade.b | 100 | * | *']
no = {kinds.index(k) for k in kinds if k in ('park', 'allotments', 'carpark', 'yard', 'garages', 'cemetery', 'pitch', 'churchyard', 'water', 'rail', 'school', 'dene', 'wood', 'game', 'quay')}
block = (np.array(im) > 0) | np.isin(land, list(no)); street = np.array(road) > 0; full = block | street
def rect(x, z, yaw, w, d, dz=0):
    s, c = math.sin(yaw), math.cos(yaw); return [(x + a * c + (e + dz) * s, z - a * s + (e + dz) * c) for a, e in ((-w / 2, d / 2), (w / 2, d / 2), (w / 2, -d / 2), (-w / 2, -d / 2))]
def free(q, m):
    i = Image.new('L', (gw, gh), 0) if False else None; xs = [T(p)[0] for p in q]; zs = [T(p)[1] for p in q]; x0, x1, z0, z1 = int(min(xs)) - 1, int(max(xs)) + 2, int(min(zs)) - 1, int(max(zs)) + 2
    if x0 < 0 or z0 < 0 or x1 >= gw or z1 >= gh: return False
    i = Image.new('L', (x1 - x0, z1 - z0), 0); ImageDraw.Draw(i).polygon([(x - x0, z - z0) for x, z in zip(xs, zs)], fill=1); return not (np.array(i) > 0)[...].__and__(m[z0:z1, x0:x1]).any()
SIZE = {}
for f in os.listdir(R + 'Rebuilt'):
    if f.endswith('.bytes'): SIZE[f[:-6]] = struct.unpack_from('<3f', open(R + 'Rebuilt/' + f, 'rb').read(24), 12)
from collections import deque
def reach():
    """How far on foot from a pavement to anywhere, over open ground, and the way back."""
    hard = block & ~nd.binary_dilation(street, iterations=3); ok = nd.distance_transform_edt(~hard) >= 1.6; far = np.full((gh, gw), 9999, np.int32); q = deque(); js, is_ = np.nonzero(street & ok & ~nd.binary_erosion(street)); far[js, is_] = 0; q.extend(zip(js, is_))
    while q:
        j, i = q.popleft(); f = far[j, i] + 1
        if f > 95: continue
        for a, b_ in ((j + 1, i), (j - 1, i), (j, i + 1), (j, i - 1)):
            if 0 <= a < gh and 0 <= b_ < gw and ok[a, b_] and not street[a, b_] and far[a, b_] > f: far[a, b_] = f; q.append((a, b_))
    return far
def back(far, x, z):
    """The path from a door to the street, straightened out."""
    j, i = int(z - gz), int(x - gx); p = [(x, z)]
    while far[j, i] > 0:
        a, b_ = min(((j + 1, i), (j - 1, i), (j, i + 1), (j, i - 1), (j + 1, i + 1), (j - 1, i - 1), (j + 1, i - 1), (j - 1, i + 1)), key=lambda c: far[c]); 
        if far[a, b_] >= far[j, i]: return None
        j, i = a, b_; p.append((i + gx + .5, j + gz + .5))
    hard = block & ~nd.binary_dilation(street, iterations=3); clear = nd.distance_transform_edt(~hard[max(0, int(z - gz) - 110):int(z - gz) + 110, max(0, int(x - gx) - 110):int(x - gx) + 110]); oz, ox = max(0, int(z - gz) - 110), max(0, int(x - gx) - 110)
    def see(a, b_): n = max(2, int(math.dist(a, b_) * 2)); return all(clear[int(a[1] + (b_[1] - a[1]) * k / n - gz) - oz, int(a[0] + (b_[0] - a[0]) * k / n - gx) - ox] >= 1.4 for k in range(n + 1))
    out = [p[0]]; k = 0
    while k < len(p) - 1:
        m = len(p) - 1
        while m > k + 1 and not see(p[k], p[m]): m -= 1
        out.append(p[m]); k = m
    return out
def seek(id, x, z, r, clear=4):
    w, h, d = SIZE[id]; best = None; far = reach(); H = np.array([p[7] for p in plots])
    for dx in range(-r, r + 1, 2):
        for dz in range(-r, r + 1, 2):
            px, pz = x + dx, z + dz; i, j = int(px - gx), int(pz - gz)
            if not (0 <= i < gw and 0 <= j < gh) or full[j, i]: continue
            near = (np.hypot(H[:, 0] - px, H[:, 1] - pz) < 80).sum()
            for a in range(0, 360, 15):
                yaw = math.radians(a); s, c = math.sin(yaw), math.cos(yaw); ex, ez = px + s * (d / 2 + 4), pz + c * (d / 2 + 4); f = far[min(gh - 1, max(0, int(ez - gz))), min(gw - 1, max(0, int(ex - gx)))]
                if f > 90: continue
                score = near * .5 - f * .3 - 6 * max(0, drop(px, pz, yaw, w, d) - 1.2)
                if best and score <= best[0] or not free(rect(px, pz, yaw, w + 2 * clear, d + 2 * clear), full): continue
                way = back(far, ex, ez)
                if way: best = (score, px, pz, a, way)
    return best
WANT = [('tower.clad', -775, 520, 40), ('tower.clad', -790, 480, 45), ('tower.brick', -733, 214, 30), ('tower.brick', -700, 190, 45), ('tower.frame', -1050, 665, 50), ('tower.frame', 805, 540, 50), ('flats.walkup', 760, 480, 45), ('flats.walkup', 420, 790, 55), ('flats.walkup', 1088, 634, 45), ('flats.walkup', 692, 470, 45), ('flats.walkup', -1070, 720, 60), ('flats.walkup', 420, 40, 70), ('tower.frame', 470, 20, 60), ('flats.walkup', -330, 700, 90), ('flats.walkup', 90, -230, 60), ('church.chapel', -725, 512, 80)]
if __name__ == '__main__':
    out = ['# what | x z yaw | which street | its path, door to pavement.   Made by Tools/Town/estates.py']; M = ImageDraw.Draw(im)
    # estates.py id id: only those marked places are looked for again, everything else stays as it is in the file
    again = sys.argv[1:]
    if again:
        WANT = []; SITES = [s for s in SITES if s[0] in again]
        for l in open(R + 'World/estates.txt').read().split('\n')[1:]:
            f = [q.strip() for q in l.split('|')]
            if not l or f[0] == 'swap' or f[0] in again: continue
            out.append(l); px, pz, a = map(float, f[1].split()); w, h, d = SIZE[f[0]]; D2.polygon([T(k) for k in rect(px, pz, math.radians(a), w + 12, d + 12)], fill=1)
        hard2 = np.array(im2) > 0
    for id, x, z, r in WANT:
        q = seek(id, x, z, r)
        if not q: print('no room for', id, 'near', x, z); continue
        sc, px, pz, a, way = q; yaw = math.radians(a); w, h, d = SIZE[id]; e = way[-1]; mid = lambda st_: min(math.hypot(p[0] - e[0], p[1] - e[1]) - st_[2] / 2 for m, n in zip(st_[-1], st_[-1][1:]) for p in np.linspace(m, n, max(2, int(math.dist(m, n) / 2)))) if len(st_[-1]) > 1 else 1e9
        st = min(range(len(streets)), key=lambda i: mid(streets[i])); out.append(f'{id} | {px:.1f} {pz:.1f} {a} | {st} | ' + ' '.join(f'{p[0]:.1f},{p[1]:.1f}' for p in way)); print(out[-1], streets[st][0], 'score', round(sc, 1), kinds[land[int(pz - gz), int(px - gx)]])
        M.polygon([T(k) for k in rect(px, pz, yaw, w + 16, d + 16)], fill=1); D2.polygon([T(k) for k in rect(px, pz, yaw, w + 16, d + 16)], fill=1); hard2 = np.array(im2) > 0; block = (np.array(im) > 0) | np.isin(land, list(no)); full = block | street
    for id, x, z, r, on, how, *kw in SITES:
        for x, z in (x if isinstance(x, tuple) else ((x, z),)):
            q = site(id, x, z, r, on, **(kw[0] if kw else {}))
            if q: break
        if not q: print('NO ROOM for', id, x, z); continue
        sc, px, pz, a = q; yaw = math.radians(a); w, h, d = SIZE[id]; e = (px + math.sin(yaw) * d / 2, pz + math.cos(yaw) * d / 2); mid = lambda st_: min(math.dist(p, e) for m, n in zip(st_[-1], st_[-1][1:]) for p in np.linspace(m, n, max(2, int(math.dist(m, n) / 2)))) if len(st_[-1]) > 1 else 1e9
        st = min(range(len(streets)), key=lambda i: mid(streets[i])); s_ = streets[st][-1]; near_ = min((tuple(p) for m, n in zip(s_, s_[1:]) for p in np.linspace(m, n, max(2, int(math.dist(m, n))))), key=lambda p: math.dist(p, e)); L_ = math.dist(near_, e); t_ = max(0, 1 - (streets[st][2] / 2 + 1) / max(L_, .1)); end = (e[0] + (near_[0] - e[0]) * t_, e[1] + (near_[1] - e[1]) * t_)
        if how == 'grass': # to the nearest road, or a path that's there already, with nothing in the way
            def open_(q): return all(not yards[int(e[1] + (q[1] - e[1]) * u_ - gz), int(e[0] + (q[0] - e[0]) * u_ - gx)] for u_ in np.linspace(min(.9, 3.5 / max(3.6, math.dist(e, q))), .97, 90))
            ends = sorted((q for l in [end] + [[p for m, n in zip(w_[1], w_[1][1:]) for p in np.linspace(m, n, max(2, int(math.dist(m, n) / 2)))] for w_ in paths + [(s_2[2], s_2[-1]) for s_2 in streets if s_2[2] <= 3.2]] for q in ([l] if l is end else l) if math.dist(q, e) < 90), key=lambda q: math.dist(q, e)); end = next((q for q in ends if math.sin(yaw) * (q[0] - e[0]) + math.cos(yaw) * (q[1] - e[1]) > .3 * math.dist(q, e) and open_(q)), None)
            if end is None:
                b0 = block; block = yards | np.isin(land, [kinds.index('water'), kinds.index('rail')]); q0 = (px + math.sin(yaw) * (d / 2 + 4), pz + math.cos(yaw) * (d / 2 + 4)); way = back(reach(), *q0); block = b0; print('  round about:' if way else '  no way at all from', id)
                if way: end = way
        out.append(f'{id} | {px:.1f} {pz:.1f} {a} | {st} | ' + (('' if end is None else ' '.join(f'{q[0]:.1f},{q[1]:.1f}' for q in (end if isinstance(end, list) else [end]))) if how == 'grass' else '') + f' | {how}'); print(out[-1], streets[st][0], round(sc, 1), 'falls', round(drop(px, pz, yaw, w, d), 1))
    for id, px, pz, a in SET if not again or 'flats.deck' in again else ():
        yaw = math.radians(a); w, h, d = SIZE[id]; s, c = math.sin(yaw), math.cos(yaw); door = w / 2 - 2.7; at = lambda k: (px + door * c + s * (d / 2 + k), pz - door * s + c * (d / 2 + k)); n = next((k for k in range(1, 40) if (lane | (np.array(road) > 0))[int(at(k)[1] - gz), int(at(k)[0] - gx)]), 6); e = at(n); mid = lambda st_: min(math.dist(p, e) for m, q in zip(st_[-1], st_[-1][1:]) for p in np.linspace(m, q, max(2, int(math.dist(m, q) / 2)))) if len(st_[-1]) > 1 else 1e9
        st = min(range(len(streets)), key=lambda i: mid(streets[i])); out.append(f'{id} | {px:.1f} {pz:.1f} {a} | {st} | {e[0]:.1f},{e[1]:.1f} | grass'); print(out[-1], streets[st][0], 'path', n)
    out += SWAPS
    open(R + 'World/estates.txt', 'w').write('\n'.join(out) + '\n')
