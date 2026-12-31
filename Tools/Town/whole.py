"""Windows measured short: where only part of a window's glass was found, the new sash went in smaller than the window it stands in. The openings below were measured off the
square-on drawings (Hard Graft > Town > Draw front elevations). Each takes the place of whatever was measured inside it. Run after windows.py; running it twice changes nothing."""
import re
F = 'Assets/HardGraft/Resources/World/windows.txt'
# left, bottom, right, top, panes across and up
W = {'kkm2fgkl': [(-2.52, 3.77, -1.51, 5.22, 2, 2), (1.51, 3.77, 2.54, 5.22, 2, 2), (-2.52, 1.10, -1.51, 2.69, 2, 2), (1.51, 1.10, 2.54, 2.69, 2, 2)],
     'o7qvar85': [(-1.82, 3.80, -0.88, 5.43, 2, 2), (0.88, 3.80, 1.79, 5.43, 2, 2), (-0.52, 1.08, 0.38, 2.75, 2, 2), (0.90, 1.08, 1.81, 2.75, 2, 2)],
     'tyeutkk8': [(-1.50, 3.95, -0.64, 5.17, 1, 2), (0.62, 3.95, 1.48, 5.17, 1, 2)], 'dfcrutfw': [(1.25, 3.99, 1.97, 5.36, 1, 2)],
     'ns031': [(-4.95, 4.01, -3.40, 5.26, 3, 1), (-1.76, 4.01, -0.67, 5.26, 2, 1), (0.67, 4.01, 1.76, 5.26, 2, 1), (3.42, 4.01, 5.05, 5.26, 3, 1)],
     'rl5wrk3s': [(a, 1.64, c, 3.47, 1, 2) for a, c in ((-8.45, -7.24), (-6.59, -5.42), (-4.89, -3.63), (-2.97, -1.71), (3.64, 4.86), (5.44, 6.67), (7.25, 8.45))],
     'xxjwcyov': [(a, b, c, d, 1, 2) for b, d in ((5.89, 7.83), (9.05, 11.0)) for a, c in ((-3.41, -2.40), (-0.50, 0.55), (2.42, 3.45))]}
for a, l in {'o7qvar85': ['ns045', 'ns046', 'ns047'], 'tyeutkk8': ['ns055', 'ns056'], 'dfcrutfw': ['ns051', 'ns052', '1wziw98c'], 'ns031': ['ns030', 'q5992fok', 'u3y87se0']}.items():
    for b in l: W[b] = W[a]
# Openings nothing was found in: how far out they are as well.
NEW = {'2xcqk4jv': [(-2.71, 4.59, -1.62, 6.25, 1, 2, 2.13), (-0.55, 4.59, 0.53, 6.25, 1, 2, 2.13), (1.58, 4.59, 2.71, 6.25, 1, 2, 2.13)]}
DROP = {'ns012': [(-0.35, 0.0, 1.55, 2.6)]}   # the front door, measured as a window
rows = [l.rstrip('\n') for l in open(F)]; out = []; done = 0; room = {}
for l in rows:
    f = l.split()
    if len(f) > 8: room[f[0]] = max(room.get(f[0], 0), int(f[2]))
hit = {}
for l in rows:
    f = l.split()
    if len(f) < 9 or f[1] != 'f': out.append(l); continue
    u, v = (float(f[3]) + float(f[5])) / 2, (float(f[4]) + float(f[6])) / 2
    if any(a < u < c and b < v < d for a, b, c, d in DROP.get(f[0], [])): done += 1; continue
    k = next((i for i, w in enumerate(W.get(f[0], [])) if w[0] - 0.1 < u < w[2] + 0.1 and w[1] - 0.1 < v < w[3] + 0.1), None)
    if k is None: out.append(l); continue
    hit.setdefault((f[0], k), []).append((int(f[2]), max(float(f[7]), float(f[8]))))
for (m, k), l in hit.items():
    w = W[m][k]; r = l[0][0] if sum(1 for (a, b), q in hit.items() if a == m and b != k and q[0][0] == l[0][0]) == 0 else room[m] + 1 + k; z = max(z for _, z in l); out.append(f'{m} f {r} {w[0]} {w[1]} {w[2]} {w[3]} {z:.3f} {z:.3f} {w[4]} {w[5]}'); done += 1
for m, l in NEW.items(): out = [x for x in out if not x.startswith(m + ' f')] + [f'{m} f {i} {w[0]} {w[1]} {w[2]} {w[3]} {w[6]} {w[6]} {w[4]} {w[5]}' for i, w in enumerate(l)]
open(F, 'w').write('\n'.join(x for x in out if x.strip()) + '\n'); print(done, 'windows; missing:', [(m, k) for m in W for k in range(len(W[m])) if (m, k) not in hit])

# Whole sides made new: the deck flats' casements (a light over the top; the last figure is how much of the height the bottom one has), and the end walls of the
# plain offices, whose glass was only ever painted on (r and l: the walls to the model's +x and -x, measured across as you face them).
rows = [l for l in open(F).read().split('\n') if l.strip() and not l.startswith('4yptulcz f') and not l.startswith(('rl5wrk3s r', 'rl5wrk3s l'))]
for i, (a, c, b, d) in enumerate([(-5.05, -3.985, 1.08, 2.33), (-1.345, -0.265, 1.08, 2.33), (2.225, 3.36, 1.08, 2.33), (5.67, 6.71, 1.05, 2.30), (-5.03, -3.985, 3.90, 5.115), (-1.33, -0.24, 3.90, 5.115), (2.29, 3.365, 3.90, 5.115), (5.555, 6.72, 3.90, 5.115)]): rows.append(f'4yptulcz f {i} {a} {b} {c} {d} 1.884 1.884 1 2 0.72')
END = {'r': [(-3.45, -2.06, 8.985), (-7.30, -5.92, 8.955), (1.54, 2.91, 9.125), (-0.96, 0.46, 9.06)], 'l': [(-0.91, 0.58, 9.04), (4.07, 5.43, 9.115), (1.75, 3.14, 9.085), (-3.50, -2.04, 8.995)]}
for s, l in END.items():
    for i, (a, c, z) in enumerate(l): rows += [f'rl5wrk3s {s} {i} {a} 1.58 {c} 3.47 {z} {z} 1 2', f'rl5wrk3s {s} {i + 4} {a} 5.43 {c} 7.20 {z} {z} 1 2']
open(F, 'w').write('\n'.join(rows) + '\n')
