# What cloth is made of, close to: ten weaves, each a tile that repeats, one under another in one picture (fabric.png), and four
# ways cloth creases (creases.png). Red and green the surface, blue how sunk it is, alpha how light or dark the yarn.
#   blender -b --factory-startup -P fabric.py -- <out folder>
import bpy, sys, os, numpy as np
out = sys.argv[sys.argv.index('--')+1]; N = 512; rng = np.random.default_rng(5)
X, Y = np.meshgrid(np.arange(N, dtype=np.float32), np.arange(N, dtype=np.float32))
fx, fy = np.meshgrid(np.fft.fftfreq(N), np.fft.fftfreq(N))
def nz(sx, sy=None): # soft noise that wraps: one is one point across
    sy = sx if sy is None else sy; g = np.exp(-2*np.pi**2*((fx*sx)**2+(fy*sy)**2)); a = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N)))*g)); return ((a-a.mean())/a.std()).astype(np.float32)
def blur(a, s): g = np.exp(-2*np.pi**2*((fx*s)**2+(fy*s)**2)); return np.real(np.fft.ifft2(np.fft.fft2(a)*g)).astype(np.float32)
def fr(a): return a-np.floor(a)
def sat(a): return np.clip(a, 0, 1)
def cells(n, jit=.9): # how far to the nearest and next nearest of scattered points
    p = [((i+.5+jit*(rng.random()-.5))*N/n, (j+.5+jit*(rng.random()-.5))*N/n) for i in range(n) for j in range(n)]
    a = np.full((N, N), 1e9, np.float32); b = a.copy(); r = 1.9*N/n
    for px, py in p:
        dx = np.abs(X-px); dy = np.abs(Y-py); dx = np.minimum(dx, N-dx); dy = np.minimum(dy, N-dy); d = np.hypot(dx, dy); m = d < a; b = np.where(m, a, np.minimum(b, d)); a = np.where(m, d, a)
    return a*n/N, b*n/N
def thread(count, seed=0): # each thread's own shade, and how it changes along it
    r = np.random.default_rng(seed).standard_normal(count); return r
def knit(cols, rows, lean=1.1):
    u = fr(X*cols/N)-.5; v = fr(Y*rows/N+np.abs(u)*lean); leg = sat(1-(np.abs(u)*4-1)**2); return (np.sin(np.pi*v)**.8)*np.sqrt(leg)*.9+.1*leg
def weave(pitch, over): # over(i, j): is the up-and-down thread on top here
    i = np.floor(X/pitch).astype(int); j = np.floor(Y/pitch).astype(int); u = fr(X/pitch)-.5; v = fr(Y/pitch)-.5; o = over(i, j)
    warp = np.sqrt(sat(1-(u*2.05)**2))*(.75+.25*np.cos(v*np.pi)); weft = np.sqrt(sat(1-(v*2.05)**2))*(.75+.25*np.cos(u*np.pi)); return np.where(o, warp, weft*.8), o, i, j
def pack(h, tone, deep, cav=2.5):
    h = h.astype(np.float32); gx = (np.roll(h, -1, 1)-np.roll(h, 1, 1))*deep; gy = (np.roll(h, -1, 0)-np.roll(h, 1, 0))*deep; l = np.sqrt(gx*gx+gy*gy+1)
    low = sat(.5+(h-blur(h, 14))/(h.std()*cav*2+1e-6)); t = np.clip(.5+tone, 0, 1); return np.stack([-gx/l/2+.5, gy/l/2+.5, low, t], -1)
def fibre(k=1.0): return (nz(.6, 3)+nz(3, .6)+nz(1))*.33*k
L = []
# 0 jersey: a T-shirt's fine knit
h = knit(32, 40)+.10*fibre(); L.append(pack(h, .05*nz(1)+.035*nz(.8, 30)+.05*(knit(32, 40)-.5), 2.2))
# 1 fleece: brushed up on the face, the knit only just there under the nap
h = .25*knit(20, 26)+.22*nz(1.2)+.25*nz(2.6)+.16*nz(6); L.append(pack(h, .07*nz(1)+.06*nz(3)+.04*nz(9), 2.4))
# 2 denim: three over, one under, on the slant; the blue thread slubbed, the white one showing through
def tw(n, m): return lambda i, j: (i+j) % (n+m) >= m
h, o, i, j = weave(8, tw(3, 1)); w = thread(64, 3); slub = .5*w[i % 64]+.55*nz(1.4, 26); h = h+.12*slub*o+.08*fibre(); L.append(pack(h, np.where(o, -.10+.085*slub, .30+.05*nz(1))*1.0+.04*nz(1), 2.6))
# 3 twill: chinos and work trousers
h, o, i, j = weave(8, tw(2, 1)); w = thread(64, 4); h = h+.05*w[i % 64]*o+.06*fibre(); L.append(pack(h, .035*w[i % 64]*o+.05*(h-h.mean())+.03*nz(1)+.02*nz(1.4, 22), 2.4))
# 4 rib: a jumper's heavy knit, standing up in columns
c = fr(X*8/N)-.5; h = .9*np.sqrt(sat(1-(c*2.02)**2))+.55*knit(16, 22, 1.2)+.12*nz(1.2)+.1*nz(3); L.append(pack(h, .08*nz(1.2)+.05*nz(3)+.10*(h-h.mean()), 3.4))
# 5 ripstop: shell jackets, a grid of heavier thread
h, o, i, j = weave(4, lambda i, j: (i+j) % 2 == 0); g = np.maximum(sat(1-np.abs(fr(X/64)-.5)*64/3), sat(1-np.abs(fr(Y/64)-.5)*64/3)); h = .35*h+.55*g+.05*nz(8); L.append(pack(h, .02*nz(1)+.05*g+.02*nz(10), 1.8))
# 6 leather: pebbles with creases between
a, b = cells(26); a2, b2 = cells(52); h = np.tanh((b-a)*3.2)*.8+np.tanh((b2-a2)*3)*.28+.05*nz(1)+.12*nz(12); pores = sat((nz(1.1)-1.9)*2); h -= pores*.35; L.append(pack(h, .05*nz(18)+.03*nz(2)+.10*(np.tanh((b-a)*3.2)-.7)-.1*pores, 3.0))
# 7 wool: a heavy coat's felted cloth, fibres every way
h = .30*nz(.7, 4)+.30*nz(4, .7)+.30*nz(1.5)+.2*nz(5)+.18*np.sin((X+Y)*2*np.pi*20/N); L.append(pack(h, .10*nz(.8, 5)+.08*nz(4, .8)+.06*nz(2), 2.2))
# 8 mesh: football shirts and running shoes, open holes
u = fr(X/32)-.5; v = fr(Y/32)-.5; u2 = fr(X/32+.5)-.5; v2 = fr(Y/32+.5)-.5; d = np.minimum(np.hypot(u, v), np.hypot(u2, v2)); hole = sat((.20-d)*9); h = (1-hole)*(.8+.2*knit(32, 32))+.04*nz(1); L.append(pack(h, -.32*hole+.03*nz(1), 2.6))
# 9 plain: shirts, canvas shoes, webbing
h, o, i, j = weave(8, lambda i, j: (i+j) % 2 == 0); w = thread(64, 7); q = thread(64, 8); s = np.where(o, w[i % 64], q[j % 64]); h = h+.06*s+.05*fibre(); L.append(pack(h, .04*s+.03*nz(1)+.05*(h-h.mean()), 2.4))
def bend(x, y, lean, sharp=1.0): # folds: long, leaning one way, round on top and tighter underneath, coming and going
    c, s_ = np.cos(lean), np.sin(lean); u, v = fx*c+fy*s_, -fx*s_+fy*c; g = np.exp(-2*np.pi**2*((u*x)**2+(v*y)**2)); a = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N)))*g)); a = (a/a.std()).astype(np.float32)
    return (np.log1p(np.exp(-a*2.2*sharp))/(1.1*sharp))*-1*sat(.55+.5*nz(60))
def crease(h, deep, tone): return pack(h, tone, deep, 2.2)
C = []
# 0 cotton: soft folds dragging downwards and across, and the small rumples of a day's wear
h = 4.2*bend(11, 55, .25)+3.4*bend(10, 46, -.45)+1.6*bend(6, 24, .9)+.5*nz(6, 9); C.append(crease(h*.36, 1.0, .10*nz(40)+.05*nz(12)))
# 1 shell: crisp little breaks every way
h = sum(k*bend(x, y, l, 1.8) for k, x, y, l in ((2.6, 6, 34, .3), (2.6, 6, 30, -.6), (2.2, 5, 26, 1.2), (1.3, 3.2, 15, -1.3), (1.2, 3, 13, .7)))+1.2*nz(18); C.append(crease(h*.34, 1.0, .05*nz(40)+.04*nz(8)))
# 2 heavy: coats and thick knits only bend, broadly
h = 5.5*nz(34, 52)+3.0*bend(18, 60, .3, .7)+.5*nz(6); C.append(crease(h*.30, 1.0, .09*nz(46)+.06*nz(14)))
# 3 leather: long soft bends with fine cracks along them
k = bend(9, 52, .2, 2.2)+bend(8, 44, -.5, 2.2); h = 3*nz(28, 40)+3.2*k+1.2*bend(3, 15, .5, 2.5)+.3*nz(3); C.append(crease(h*.32, 1.0, .10*nz(36)+.07*k+.05))
def save(name, layers):
    a = np.concatenate(layers, 0).astype(np.float32); h, w = a.shape[:2]; im = bpy.data.images.new(name, w, h, alpha=True, float_buffer=False); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'
    im.pixels.foreach_set(a[::-1].ravel()); im.filepath_raw = os.path.join(out, name+'.png'); im.file_format = 'PNG'; im.save(); print('made', name, a.shape, a.reshape(-1, 4).mean(0))
save('fabric', L); save('creases', C)
