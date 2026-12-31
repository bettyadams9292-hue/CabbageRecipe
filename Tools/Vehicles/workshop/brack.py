"""The game's own town for the cars' sat navs: streets, water, railway and open land read out of town.bytes, so a screen can only ever show places that are in the game."""
import os, struct
def find():
    d = os.path.dirname(os.path.abspath(__file__))
    for _ in range(6):
        p = os.path.join(d, 'Assets', 'HardGraft', 'Resources', 'World', 'town.bytes')
        if os.path.exists(p): return p
        d = os.path.dirname(d)
def town(path=None):
    b = open(path or find(), 'rb').read(); o = [0]
    def R(f): v = struct.unpack_from('<' + f, b, o[0]); o[0] += struct.calcsize('<' + f); return v
    def S(): n = R('H')[0]; s = b[o[0]:o[0] + n].decode(); o[0] += n; return s
    def L(f): return [f() for _ in range(R('i')[0])]
    P = lambda: R('ff'); skip = lambda f: (lambda: R(f)); assert R('i')[0] == 0x48475431; R('i'); T = {}
    T['cls'] = L(S); [L(S) for _ in range(5)]; L(S); S()
    def street(): n = S(); c = R('B')[0]; w, fw = R('ff'); m = R('B')[0]; g = S(); return dict(name=n, cls=T['cls'][c], w=w, game=g, pts=L(P))
    T['streets'] = L(street); T['nodes'] = L(skip('ffB')); T['edges'] = L(lambda: (R('HHH'), L(P))); L(skip('HBBBBHB2f2fii8f')); L(skip('BB8f')); L(skip('BB4fi')); L(skip('H5f')); L(skip('H4f')); L(skip('3fHB')); L(skip('4fB')); L(lambda: (S(), R('3f'))); L(skip('H3f')); L(skip('H3fB')); L(skip('3f')); L(skip('H3f'))
    for k in ('river', 'canal', 'burn', 'rail'): T[k] = L(P)
    T['open'] = L(lambda: (S(), R('B')[0], L(P))); return T
def route(T, a, b):
    """the quickest way by road between two places, and the streets it takes"""
    import heapq, numpy as np; speed = dict(Main=1.0, Avenue=.8, Residential=.55, Close=.35); G = {}
    for (st, i, j), p in T['edges']:
        c = T['streets'][st]['cls']
        if c not in speed: continue
        l = float(np.linalg.norm(np.diff(np.array(p), axis=0), axis=1).sum()); G.setdefault(i, []).append((j, l / speed[c], l, p, st)); G.setdefault(j, []).append((i, l / speed[c], l, p[::-1], st))
    near = lambda q: min(G, key=lambda n: (T['nodes'][n][0] - q[0]) ** 2 + (T['nodes'][n][1] - q[1]) ** 2); s, e = near(a), near(b); best = {s: (0, None)}; h = [(0, s)]
    while h:
        d, n = heapq.heappop(h)
        if n == e: break
        if d > best[n][0]: continue
        for m, t, l, p, st in G[n]:
            if m not in best or d + t < best[m][0]: best[m] = (d + t, (n, l, p, st)); heapq.heappush(h, (d + t, m))
    legs = []; n = e
    while best[n][1]: n, l, p, st = best[n][1]; legs.append((T['streets'][st]['name'], l, p))
    return legs[::-1]
if __name__ == '__main__':
    import numpy as np, collections; T = town(); print(T['cls']); print(len(T['streets']), 'streets'); c = collections.defaultdict(float)
    for s in T['streets']: c[(s['cls'], s['name'])] += np.linalg.norm(np.diff(np.array(s['pts']), axis=0), axis=1).sum()
    for (k, n), l in sorted(c.items(), key=lambda q: -q[1])[:45]: print(k, n, int(l))
    print([(n, len(p), tuple(int(v) for v in np.mean(p, 0))) for n, _, p in T['open']][:60]); print({k: (len(T[k]), T[k][:1], T[k][-1:]) for k in ('river', 'canal', 'burn', 'rail')}); q = np.vstack([s['pts'] for s in T['streets']]); print(q.min(0), q.max(0)); print([(s['name'], s['game']) for s in T['streets'] if s['game']][:60])
