"""Blender: the little textures every dog shares: the pattern of hairs the layers of fur are cut from, the eye, strap webbing.
  blender -b --python strands.py -- <out folder>"""
import bpy, sys, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from coat import write, ss, unit, F
out = sys.argv[-1]; rng = np.random.default_rng(11)
# R: how far up each hair reaches (tall in its middle, nothing between hairs); G: a tone of its own for each hair. Tiles.
N, M = 1024, 128; g = N // M; jx, jy = rng.random((M, M)), rng.random((M, M)); tall = .35 + .65 * rng.random((M, M)) ** .7; tone = rng.random((M, M)); ys, xs = np.mgrid[0:N, 0:N]; best = np.zeros((N, N)); col = np.zeros((N, N))
for dy in (-1, 0, 1):
    for dx in (-1, 0, 1):
        cy, cx = ys // g + dy, xs // g + dx; a, b = cy % M, cx % M; d = np.hypot((cx + jx[a, b]) * g - xs - .5, (cy + jy[a, b]) * g - ys - .5) / g; h = np.clip(1 - (d / .62) ** 1.6, 0, 1) * tall[a, b]; m = h > best; best[m] = h[m]; col[m] = tone[a, b][m]
write(np.stack([best, col, best * 0], 2).astype(F), os.path.join(out, 'fur_strands.png'))
# the eye, looked at straight on: r is the angle from the pupil / 1.62, half the picture wide
N = 1024; y, x = (np.mgrid[0:N, 0:N] + .5) / N * 2 - 1; r = np.hypot(x, y); a = np.arctan2(y, x)
def fibres(n, seed): q = np.random.default_rng(seed).random(n); t = (a / (2 * np.pi) + .5) * n; i = np.floor(t).astype(int); f = t - i; f = f * f * (3 - 2 * f); return q[i % n] * (1 - f) + q[(i + 1) % n] * f
fib = .5 * fibres(180, 1) + .3 * fibres(420, 2) + .2 * fibres(60, 3)
PU, IR = .205, .500
for name, inner, outer in (('brown', (.225, .120, .055), (.095, .047, .024)), ('amber', (.43, .275, .100), (.220, .120, .045)), ('grey', (.50, .47, .36), (.25, .235, .20))):
    t = ss(PU, IR, r)[..., None]; c = np.array(inner) * (1 - t) + np.array(outer) * t; c = c * (.55 + .9 * fib)[..., None]; c *= (1 - .75 * ss(IR * .86, IR, r))[..., None]
    white = np.array((.50, .41, .36)) * (1 - .55 * ss(.52, .85, r))[..., None]; w = ss(IR * .985, IR * 1.03, r)[..., None]; c = c * (1 - w) + white * w; p = ss(PU * 1.04, PU * .94, r + .006 * (fib - .5))[..., None]; c = c * (1 - p) + .012 * p; write(c.astype(F), os.path.join(out, 'eye_%s.jpg' % name), 94)
print('STRANDS')
