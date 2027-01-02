# Paints what makes a garment that garment: zips, plackets, pockets, ribbing, seams, quilting, reflective tape, lettering.
# Everything is placed in metres on the body (Logs/flat/*.bin, written by {"do":"flat"}), so a zip runs down the middle of
# the chest and a band goes level round it, whatever way the pieces lie on the cloth.
#   blender -b --factory-startup -P details.py -- <flat folder> <UMA texture folder> <out folder> [names]
# For each: _D.jpg (pale, takes the dye), _N.png (surface), _T.png (what keeps its own colour, see-through elsewhere).
import bpy, sys, os, time, numpy as np
flat, src, out = sys.argv[sys.argv.index('--')+1:][:3]; only = sys.argv[sys.argv.index('--')+4:]
R = int(os.environ.get('CLOTH', 2048)); SEE = os.environ.get('SEE'); rng = np.random.default_rng(11)
def rd(p):
    b = open(p, 'rb').read(); n, k = np.frombuffer(b, '<i4', 2); f = np.frombuffer(b, '<f4', 5*n, 8)
    return f[:3*n].reshape(-1, 3).copy(), f[3*n:].reshape(-1, 2) % 1.00001, np.frombuffer(b, '<i4', k, 8+20*n).reshape(-1, 3)
def load(p):
    i = bpy.data.images.load(p); i.colorspace_settings.name = 'Non-Color'; w, h = i.size; a = np.empty(w*h*4, np.float32); i.pixels.foreach_get(a); bpy.data.images.remove(i); return a.reshape(h, w, 4)
def save(a, n, jpg=False):
    h, w = a.shape[:2]; c = a.shape[2]; p = np.ones((h, w, 4), np.float32); p[..., :c] = np.clip(a, 0, 1)
    i = bpy.data.images.new('o', w, h, alpha=c == 4); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'STRAIGHT'; i.pixels.foreach_set(p.ravel()); i.filepath_raw = os.path.join(out, n)
    i.file_format = 'JPEG' if jpg else 'PNG'
    if jpg: i.save(quality=91)
    else: i.save()
    bpy.data.images.remove(i)
def blur(a, r):
    if r < 1: return a
    for ax in (0, 1):
        c = np.cumsum(np.concatenate([np.take(a, range(-r-1, 0), ax), a, np.take(a, range(0, r), ax)], ax), ax, dtype=np.float64)
        n = a.shape[ax]; a = ((np.take(c, range(2*r+1, 2*r+1+n), ax) - np.take(c, range(0, n), ax)) / (2*r+1)).astype(np.float32)
    return a
def noise(r): n = blur(rng.standard_normal((R, R)).astype(np.float32), r); return n / n.std()
NOISE = {}
def nz(r):
    if r not in NOISE: NOISE[r] = noise(r)
    return NOISE[r]
sat = lambda a: np.clip(a, 0, 1)

class Cloth:
    """One garment laid flat: for every point of the cloth, where on the body it lies."""
    def __init__(s, name):
        P, U, T = rd(os.path.join(flat, name+'.bin')); s.name = name; s.f = name.endswith('_f') or name.endswith('_f_1') or name == 'hg_leggings'
        pos = np.zeros((R, R, 3), np.float32); hit = np.zeros((R, R), bool); Q = U*(R-1)
        for t in T:
            q = Q[t]; a, b, d = q; ar = (b[0]-a[0])*(d[1]-a[1])-(b[1]-a[1])*(d[0]-a[0])
            if abs(ar) < 1e-6: continue
            x0, x1 = int(max(0, q[:, 0].min()-1)), int(min(R-1, q[:, 0].max()+2)); y0, y1 = int(max(0, q[:, 1].min()-1)), int(min(R-1, q[:, 1].max()+2))
            y, x = np.mgrid[y0:y1+1, x0:x1+1]; w1 = ((x-a[0])*(d[1]-a[1])-(y-a[1])*(d[0]-a[0]))/ar; w2 = ((b[0]-a[0])*(y-a[1])-(b[1]-a[1])*(x-a[0]))/ar; w0 = 1-w1-w2
            m = (w0 >= -.02) & (w1 >= -.02) & (w2 >= -.02)
            if m.any(): pos[y0:y1+1, x0:x1+1][m] = (w0[..., None]*P[t[0]]+w1[..., None]*P[t[1]]+w2[..., None]*P[t[2]])[m]; hit[y0:y1+1, x0:x1+1] |= m
        for k in (1, 2, 4, 6): # a margin round every piece, so nothing bleeds in at the seams
            for ax, st in ((0, k), (0, -k), (1, k), (1, -k)):
                g = np.roll(hit, st, ax) & ~hit; pos[g] = np.roll(pos, st, ax)[g]; hit |= g
        s.uvx, s.uvy = np.meshgrid((np.arange(R)+.5)/R, (np.arange(R)+.5)/R); s.col = hit & (s.uvx > .884) & any('cut_'+k in name for k in ('collar', 'short', 'crew', 'low', 'tall', 'hood')); pos[s.col] = 5 # a sewn-on collar is painted by its own measure
        s.hit = hit; s.x, s.y, s.z = pos[..., 0], pos[..., 1], pos[..., 2]; s.P, s.T = P, T; s.ax = np.abs(s.x)
        s.lo, s.hi = P.min(0), P.max(0)
    def top(s):
        # The arms: which cloth is sleeve, how far down the arm it is, and which way round.
        f = s.f; x0, z0 = (.165, 1.425) if f else (.19, 1.36); s.sx, s.arm = x0, ~s.col & (s.ax > x0) & (s.z > z0-(s.ax-x0)*.9)
        A, W = (np.array([.165, 1.555]), np.array([.61, 1.21])) if f else (np.array([.195, 1.525]), np.array([.595, 1.215])); d = (W-A)/np.linalg.norm(W-A)
        s.t = (s.ax-A[0])*d[0]+(s.z-A[1])*d[1]; s.up = -(s.ax-A[0])*d[1]+(s.z-A[1])*d[0]; m = s.arm & s.hit
        s.tmax = float(np.percentile(s.t[m], 99.6)) if m.sum() > 100 else 0
        b = np.clip((s.t*40).astype(int), 0, 40); n = np.bincount(b[m], minlength=41); cy = np.bincount(b[m], s.y[m], 41)/np.maximum(n, 1); cu = np.bincount(b[m], s.up[m], 41)/np.maximum(n, 1)
        have = n > 0; at = (np.arange(41)+.5)/40
        def line(v): w = np.exp(-((at[:, None]-at[None])/.05)**2)*have; v = (w*v).sum(1)/np.maximum(w.sum(1), 1e-9); return np.interp(s.t, at[have], v[have]).astype(np.float32) if have.any() else np.zeros((R, R), np.float32)
        cy, cu = line(cy), line(cu); s.cy0 = float(np.median(cy[m & (s.t < .04)])) if (m & (s.t < .04)).any() else 0; s.ry = s.y-cy; s.ru = s.up-cu; s.ang = np.arctan2(s.ry, s.ru) # 0 on the outside of the sleeve
        s.arm &= ~s.col; s.torso(); s.shoulder = z0+.13; return s
    def torso(s):
        m = s.hit & ~getattr(s, 'arm', np.zeros((R, R), bool)); b = np.clip((s.z*50).astype(int), 0, 100); lo = np.full(101, 9.); hi = np.full(101, -9.)
        np.minimum.at(lo, b[m], s.y[m]); np.maximum.at(hi, b[m], s.y[m]); mid = (lo+hi)/2; mid[~np.isfinite(mid) | (np.abs(mid) > 1)] = 0; mid = np.convolve(np.pad(mid, 2, 'edge'), np.ones(5)/5, 'valid')
        s.ym = mid[b].astype(np.float32); s.front = s.y < s.ym; s.u = np.where(s.front, -s.x, s.x) # u runs left to right as you look at it
    def leg(s):
        # How far round each leg you are, 0 at the outside.
        m = s.hit; b = np.clip((s.z*50).astype(int), 0, 100); n = np.maximum(np.bincount(b[m], minlength=101), 1); cx = np.bincount(b[m], s.ax[m], 101)/n; cy = np.bincount(b[m], s.y[m], 101)/n
        s.torso(); have = np.bincount(b[m], minlength=101) > 0; at = (np.arange(101)+.5)/50 # a smooth line down the leg, or anything drawn by it goes in steps
        def line(v): w = np.exp(-((at[:, None]-at[None])/.035)**2)*have; v = (w*v).sum(1)/np.maximum(w.sum(1), 1e-9); return np.interp(s.z, at[have], v[have]).astype(np.float32)
        cx, cy = line(cx), line(cy); s.la = np.arctan2(s.y-cy, s.ax-cx); s.rad = np.hypot(s.y-cy, s.ax-cx); s.cx = cx; s.arm = np.zeros((R, R), bool); return s

PX = .00075*2048/R # metres to a point of the cloth, near enough: how soft an edge is
class Paint:
    def __init__(s, c, weave='jersey', deep=1.0):
        s.c = c; s.weave = weave; s.h = np.zeros((R, R), np.float32); s.d = np.full((R, R), .86, np.float32); s.t = np.zeros((R, R, 3), np.float32); s.a = np.zeros((R, R), np.float32); s.deep = deep; s.still = np.zeros((R, R), np.float32)
    def on(s, where=None): return s.c.hit if where is None else s.c.hit & where
    def line(s, d, w): return sat((w/2-np.abs(d))/PX+.5)
    def edge(s, d): return sat(d/PX+.5) # 1 where d > 0
    def box(s, u, v, w, h, r=.004): # rounded box round 0,0
        a, b = np.abs(u)-w/2+r, np.abs(v)-h/2+r; return r-(np.hypot(np.maximum(a, 0), np.maximum(b, 0))+np.minimum(np.maximum(a, b), 0))
    def shade(s, m, k): s.d *= 1+(k-1)*m # k under 1 darkens
    def raise_(s, m, mm): s.h += m*mm
    def ink(s, m, rgb, keep=1): # its own colour, undyed
        m = m*keep*s.c.hit; s.t = s.t*(1-m[..., None])+np.asarray(rgb, np.float32)*m[..., None]; s.a = np.maximum(s.a, m) if keep == 1 else s.a+m*(1-s.a)
    def seam(s, d, along, where=None, thread=None, twin=False, gap=.0032): # cloth meeting cloth, with a row of stitches beside it
        w = s.on(where).astype(np.float32); s.raise_(-s.line(d, .0016)*w, .7); s.shade(s.line(d, .0014)*w, .72)
        s.stitch(d-gap, along, w, thread)
        if twin: s.stitch(d-gap*2.4, along, w, thread)
    def stitch(s, d, along, w=1, thread=None):
        dash = sat(np.sin(along*2*np.pi/.0036)*2.2+1.1); m = s.line(d, .0011)*dash*w; s.raise_(m, .25); s.raise_(-s.line(d, .004)*w*.25, .6)
        if thread is None: s.shade(m, .8); s.shade(s.line(d, .004)*w, .955)
        else: s.ink(m, thread)
    def rib(s, w, along, pitch=.0042, mm=.55):
        q = np.cos(along*2*np.pi/pitch); s.raise_(q*w, mm); s.shade(w*(q < -.2), .87)
    def zip(s, d, along, w, tape=(.05, .05, .055), teeth=(.62, .62, .64), wide=.0055, cover=0):
        w = s.on(w).astype(np.float32) if w is not None else s.c.hit.astype(np.float32); s.raise_(-s.line(d, wide*2.6)*w, .8); s.shade(s.line(d, wide*3.4)*w, .84)
        s.ink(s.line(d, wide*1.9)*w, tape); side = np.where(along*1000/2.4 % 1 < .5, 1, -1); m = s.line(d-side*.0007, wide*.62)*w*(np.abs((along*1000/1.2 % 1)-.5) < .36); s.ink(m, teeth); s.raise_(m, .5)
        for q in (-1, 1): s.stitch(d+q*wide*1.9, along, w)
    def pull(s, u, v, metal=(.7, .7, .72)): # the zip's tab
        m = s.edge(s.box(u, v, .006, .009, .002)); s.ink(m, metal); s.raise_(m, 1.2); m = s.edge(s.box(u, v+.016, .0045, .022, .002)); s.ink(m, [c*.55 for c in metal]); s.raise_(m, 1)
    def button(s, u, v, r=.0055, rgb=(.82, .8, .76), rim=1):
        q = np.hypot(u, v)*s.c.hit+(~s.c.hit)*9; m = s.edge(r-q); s.shade(sat(1-np.maximum(q-r, 0)/.004)*(q > r), .8); s.ink(m, rgb); s.ink(m*(q > r*.72)*rim, [c*.8 for c in rgb]); s.raise_(m, 1.1)
        for a in (-1, 1):
            for b in (-1, 1): s.ink(s.edge(r*.13-np.hypot(u-a*r*.24, v-b*r*.24)), [c*.3 for c in rgb])
    def patch(s, u, v, w, h, where=None, flap=0, thread=None, r=.007, button=None, bulge=1.0, pleat=False):
        g = s.on(where).astype(np.float32); q = s.box(u, v, w, h, r); inn = s.edge(q)*g; s.raise_(sat(q/.012)*inn, bulge); s.shade(sat(1-np.abs(np.minimum(q, 0))/.005)*(q < 0)*g, .84); s.shade(s.line(q, .0016)*g, .72)
        along = np.where(np.abs(np.abs(u)-w/2) < np.abs(np.abs(v)-h/2), v, u); s.stitch(q-.003, along, g, thread); s.stitch(q-.009, along, g, thread)
        if pleat: s.shade(s.line(np.abs(u)-w*.1, .0015)*inn, .7); s.raise_(-s.line(np.abs(u)-w*.1, .003)*inn, .8)
        if flap:
            fq = s.box(u, v-(h/2-flap/2+.006), w+.008, flap, .006); k = s.edge(fq)*g; s.shade(sat(1-np.abs(np.minimum(fq, 0))/.007)*(fq < 0)*g*(v < h/2), .74); s.raise_(k, 1.1); s.shade(s.line(fq, .0015)*g, .7); s.stitch(fq-.003, along, g, thread)
            if button is not None: s.button(np.where(g > 0, u, 9), v-(h/2-flap+.016), .0058, button)
    def slit(s, u, v, ang, length, where=None, wide=.012, thread=None, zipped=None): # a welt pocket, tipped over by ang
        ca, sa = np.cos(ang), np.sin(ang); a, b = u*ca+v*sa, -u*sa+v*ca; g = s.on(where).astype(np.float32); q = s.box(a, b, wide, length, .003); s.raise_(s.edge(q)*g, .9); s.shade(s.line(q, .0015)*g, .72); s.stitch(q-.0025, b, g, thread); s.shade(sat(1-np.abs(np.minimum(q, 0))/.006)*(q < 0)*g, .87)
        m = s.line(a, .0022)*(np.abs(b) < length/2-.004)*g; s.shade(m, .4); s.raise_(-m, 1.3)
        if zipped is not None: s.zip(np.where(g > 0, a, 9), b, np.abs(b) < length/2-.004, teeth=zipped, wide=.004)
    def tape(s, m, rgb=(.80, .82, .84)): # reflective tape: glass beads and a hatched face
        c = s.c; g = m*c.hit; k = .97+.03*np.sin((c.x+c.z)*2*np.pi/.004)*np.sin((c.x-c.z)*2*np.pi/.004); s.t = s.t*(1-g[..., None])+(np.asarray(rgb, np.float32)*k[..., None])*g[..., None]; s.a = np.maximum(s.a, g); s.raise_(m, .45)
    def band(s, d, w, along, where=None, **k):
        g = s.on(where).astype(np.float32); s.shade(sat(1-np.maximum(np.abs(d)-w/2, 0)/.004)*g, .88); s.tape(s.line(d, w)*g, **k); s.stitch(np.abs(d)-w/2+.002, along, g, (.55, .57, .6))
    def cheq(s, u, v, n, cell, a=(.95, .95, .95), b=(.03, .05, .16), where=None): # chequers n rows high
        g = s.on(where)*s.edge(n*cell/2-np.abs(v)); q = (np.floor(u/cell)+np.floor(v/cell+n/2)) % 2 < .5; s.ink(g*q, a); s.ink(g*~q, b); s.raise_(g, .3)
    def words(s, text, u, v, size, rgb, where=None, weight=.17, back=None, pad=.35, wide=None):
        L = [LET[c] for c in text]; W = sum(l[0] for l in L)+1.3*(len(L)-1); k = size/6; g = s.on(where).astype(np.float32); W *= k*(wide or 1)
        near = (np.abs(u) < W/2+size) & (np.abs(v) < size*1.2) & (g > 0)
        if back is not None: q = s.box(u, v, W+size*pad*2, size*(1+pad*1.6), .004); m = s.edge(q)*g; s.shade(s.line(q, .003)*g, .8); s.tape(m, back) if back[0] > .6 else s.ink(m, back); s.raise_(m, .4); s.stitch(q-.002, u, g, [c*.8 for c in back])
        if not near.any(): return
        iu, iv = u[near]/(k*(wide or 1)), v[near]/k+3; d = np.full(iu.shape, 9., np.float32); x = -W/(k*(wide or 1))/2
        for w, paths in L:
            for p in paths:
                p = np.asarray(p, np.float32)+[x, 0]
                for a, b in zip(p[:-1], p[1:]): e = b-a; t = sat(((iu-a[0])*e[0]+(iv-a[1])*e[1])/max(e@e, 1e-9)); d = np.minimum(d, np.hypot(iu-a[0]-t*e[0], iv-a[1]-t*e[1]))
            x += w+1.3
        m = np.zeros((R, R), np.float32); m[near] = sat((weight*3.3-d)*k/PX+.5); s.ink(m*g, rgb); s.raise_(m*g, .2)
    def quilt(s, v, pitch, where=None, mm=3.2, wob=.0025):
        c = s.c; g = s.on(where).astype(np.float32); q = (v+nz(60)*wob)/pitch; r = np.abs((q % 1)-.5)*2; s.raise_(np.sqrt(np.maximum(1-r**3, 0))*g, mm); s.shade(sat((r-.8)/.2)*g, .7); s.shade(s.line((r-1)*pitch/2, .0018)*g, .7)
        pk = nz(4)*sat((r-.45)*1.6); s.raise_(pk*g, .22); s.shade(sat(-pk)*g*.5, .85)
    def finish(s, name, nm, tone=1.0):
        c = s.c; x, y = np.meshgrid(np.arange(R, dtype=np.float32), np.arange(R, dtype=np.float32)); k = s.weave; f = 1.0
        if k == 'jersey': f = 1+.014*np.sin(x*np.pi/2)+.010*nz(1)+.012*nz(24)
        elif k == 'pique': f = 1+.03*np.sin(x*np.pi/3)*np.sin(y*np.pi/3)+.012*nz(1)+.01*nz(24)
        elif k == 'fleece': f = 1+.03*nz(1)+.02*nz(3)+.018*nz(30)
        elif k == 'nylon': f = 1+.008*np.sin((x+y)*np.pi/2)+.006*nz(1)+.012*nz(40)
        elif k == 'shell': f = 1+.010*np.sin(x*np.pi/2)*np.sin(y*np.pi/2)+.008*nz(1)+.02*nz(30)
        elif k == 'twill': f = 1+.035*np.sin((x+y)*np.pi/2.5)+.02*nz(1)+.018*nz(26)
        elif k == 'wool': f = 1+.05*nz(1)+.035*nz(2)+.02*nz(24)
        elif k == 'denim': f = 1+.10*np.sin((x+2*y)*np.pi/3)+.06*nz(1)+.05*nz(28)
        elif k == 'leather':
            g = nz(2)*.6+nz(4)*.5; s.h += g*.10; f = 1+.02*g+.05*nz(36)
        d = s.d*f
        # Creases already in the cut, and what's been stood up or sunk, both taken off the surface map.
        base = load(os.path.join(src, nm)); 
        if base.shape[0] != R: q = base.shape[0]; ii = (np.arange(R)*q//R); base = base[ii][:, ii]
        al = base[..., 3].std() > .005; gx = (base[..., 3] if al else base[..., 0]).copy(); gy = base[..., 1].copy(); mx, my = np.median(gx), np.median(gy); gx = (gx-mx)*2*(1-s.still); gy = (gy-my)*2*(1-s.still)
        cav = np.zeros((R, R), np.float32)
        for q in (2, 5, 11): g, v = blur(gx, q), blur(gy, q); cav -= (np.roll(g, q, 1)-np.roll(g, -q, 1))+(np.roll(v, q, 0)-np.roll(v, -q, 0))
        d = d*(1+.06*np.tanh(blur(cav, 1)*.7)*s.deep)
        h = blur(s.h, 1); px = 1.35*R/2048 # points to a millimetre
        gx = gx*s.deep-(np.roll(h, -1, 1)-np.roll(h, 1, 1))/2*px; gy = gy*s.deep-(np.roll(h, -1, 0)-np.roll(h, 1, 0))/2*px
        l = np.sqrt(gx*gx+gy*gy+1); gx, gy, gz = gx/l, gy/l, 1/l
        n = np.stack([gx/2+mx, gy/2+my, gz/2+.5], -1) if not al else np.stack([np.ones_like(gx), gy/2+my, gy/2+my, gx/2+mx], -1)
        if SEE: (see_shoe(s, name, d, n, al) if isinstance(c, Shoe) else s.see(name, d, n, al)); return
        n = (n[0::2, 0::2]+n[1::2, 0::2]+n[0::2, 1::2]+n[1::2, 1::2])/4
        d[~c.hit] = .8; save(np.repeat((d*tone)[..., None], 3, -1), 'hg_'+name+'_D.jpg', True); save(n, 'hg_'+name+'_N.png')
        if s.a.max() > .02:
            t = s.t*np.clip(f, .9, 1.1)[..., None] if not np.isscalar(f) else s.t
            a = s.a; e = t*a[..., None]; w = a.copy(); 
            for r in (1, 2, 4): bl = np.stack([blur(e[..., i], r) for i in range(3)], -1); bw = blur(w, r); fill = (a < .004); t[fill & (bw > 1e-3)] = (bl/np.maximum(bw, 1e-3)[..., None])[fill & (bw > 1e-3)]
            save(np.concatenate([t, a[..., None]], -1), 'hg_'+name+'_T.png')
        print('made', name, 'relief %.1f..%.1f' % (s.h.min(), s.h.max()), 'own colour %.1f%%' % (s.a[c.hit].mean()*100))

    def see(s, name, d, n, al): # a quick look, front and back, without Unity
        c = s.c; W = 560; dye = np.array([int(DYE.get(name.replace('_f', ''), '7a2f2a')[i:i+2], 16)/255 for i in (0, 2, 4)]); a = s.a[..., None]; col = (d[..., None]*dye)*(1-a)+s.t*a; gx = (n[..., 3] if al else n[..., 0])-.5; col = col*(1+(gx*.9+(n[..., 1]-.5)*1.3)[..., None])
        z0, z1 = c.lo[2]-.02, c.hi[2]+.02; sc = min(W/(z1-z0), W/(2*max(-c.lo[0], c.hi[0])+.04)); im = np.full((W, W*2, 3), .30, np.float32); m = c.hit; mid = c.ym
        for k, g in ((0, c.front), (1, ~c.front)):
            q = m & g; X = ((-c.x if k == 0 else c.x)[q]*sc+W/2).astype(int); Y = ((c.z[q]-z0)*sc).astype(int); D = np.abs(c.y[q]-mid[q]); o = np.argsort(D); X, Y, v = X[o], Y[o], col[q][o]; ok = (X >= 1) & (X < W-1) & (Y >= 1) & (Y < W-1); X, Y, v = X[ok], Y[ok], v[ok]
            im[Y+1, X+k*W] = v; im[Y, X+1+k*W] = v; im[Y, X+k*W] = v
        save(im, os.path.join(SEE, name+'.png')); print('seen', name)

def arc(cx, cy, rx, ry, a, b, n=9): t = np.radians(np.linspace(a, b, n)); return [(cx+rx*np.cos(q), cy+ry*np.sin(q)) for q in t]
LET = {'A': (4, [[(0, 0), (2, 6), (4, 0)], [(.7, 2), (3.3, 2)]]), 'B': (3.6, [[(0, 0), (0, 6)], [(0, 6)]+arc(2, 4.6, 1.5, 1.4, 90, -90)+[(0, 3.2)], [(0, 3.2)]+arc(2, 1.6, 1.6, 1.6, 90, -90)+[(0, 0)]]),
 'C': (3.8, [arc(2.1, 3, 2.1, 3, 50, 310, 15)]), 'D': (3.8, [[(0, 0), (0, 6)]+arc(1.4, 3, 2.4, 3, 90, -90)+[(0, 0)]]), 'E': (3.2, [[(3.2, 6), (0, 6), (0, 0), (3.2, 0)], [(0, 3.1), (2.8, 3.1)]]), 'F': (3.2, [[(3.2, 6), (0, 6), (0, 0)], [(0, 3), (2.7, 3)]]),
 'G': (4, [arc(2.1, 3, 2.1, 3, 50, 340, 15)+[(4, 2.7), (2.4, 2.7)]]), 'H': (3.8, [[(0, 0), (0, 6)], [(3.8, 0), (3.8, 6)], [(0, 3.1), (3.8, 3.1)]]), 'I': (.1, [[(0, 0), (0, 6)]]), 'K': (3.8, [[(0, 0), (0, 6)], [(3.6, 6), (0, 2.6)], [(1.3, 3.7), (3.8, 0)]]),
 'L': (3, [[(0, 6), (0, 0), (3, 0)]]), 'M': (4.8, [[(0, 0), (0, 6), (2.4, 1.8), (4.8, 6), (4.8, 0)]]), 'N': (3.9, [[(0, 0), (0, 6), (3.9, 0), (3.9, 6)]]), 'O': (4.2, [arc(2.1, 3, 2.1, 3, 0, 360, 21)]), 'P': (3.6, [[(0, 0), (0, 6)]+arc(2, 4.4, 1.6, 1.6, 90, -90)+[(0, 2.8)]]),
 'R': (3.8, [[(0, 0), (0, 6)]+arc(2, 4.5, 1.6, 1.5, 90, -90)+[(0, 3)], [(1.9, 3), (3.8, 0)]]), 'S': (3.6, [arc(1.8, 4.5, 1.7, 1.5, 35, 250, 12)+arc(1.8, 1.6, 1.8, 1.6, 75, -145, 12)]), 'T': (3.8, [[(0, 6), (3.8, 6)], [(1.9, 6), (1.9, 0)]]), 'U': (3.8, [[(0, 6)]+arc(1.9, 1.9, 1.9, 1.9, 180, 360, 11)+[(3.8, 6)]]),
 'V': (4, [[(0, 6), (2, 0), (4, 6)]]), 'W': (5.6, [[(0, 6), (1.4, 0), (2.8, 5), (4.2, 0), (5.6, 6)]]), 'X': (3.8, [[(0, 0), (3.8, 6)], [(0, 6), (3.8, 0)]]), 'Y': (4, [[(0, 6), (2, 3), (4, 6)], [(2, 3), (2, 0)]]), 'Z': (3.6, [[(0, 6), (3.6, 6), (0, 0), (3.6, 0)]]), ' ': (2, [])}
for i, p in enumerate([[arc(1.9, 3, 1.9, 3, 0, 360, 21)], [[(0, 4.8), (1.4, 6), (1.4, 0)]], [arc(1.8, 4.3, 1.7, 1.7, 170, -30, 11)+[(0, 0), (3.6, 0)]], [arc(1.7, 4.5, 1.6, 1.5, 150, -80, 11)+arc(1.7, 1.6, 1.8, 1.6, 80, -150, 11)]]): LET[str(i)] = (3.8 if i != 1 else 1.4, p)
WHITE, BLACK, SILVER = (.93, .93, .92), (.03, .03, .035), (.8, .82, .84)

# ------------------------------------------------------------------------------------------------ what every top or bottom has
def neckline(c): return 1.70 if not c.f else 1.72
def common(p, cuffs='hem', hem='hem', side=True, armhole=True, yoke=False, thread=None):
    c = p.c; T = ~c.arm
    if side: p.seam(np.where((c.ax > .1) & T, c.y-c.ym, 9), c.z, T & (c.z < c.shoulder-.06), thread)
    if armhole and c.tmax: p.seam(c.t+.004-np.abs(c.ry)*.12, c.y+c.up, (c.ax > c.sx-.05) & (c.z > c.shoulder-.16), thread)
    if armhole and c.tmax: p.seam(np.where((c.ru < 0) & c.arm, c.ry, 9), c.t, c.arm & (c.t > .06), thread)
    p.seam(np.where((c.z > c.shoulder) & T, c.y-c.ym-.004, 9), c.x, T & (c.ax > .075), thread) # over the shoulder
    if yoke: p.seam(np.where(T, c.z-(c.shoulder+.055), 9), c.x, T & ~c.front, thread, True); p.seam(np.where(T, c.z-(c.shoulder+.045), 9), c.x, T & c.front & (c.ax > .03), thread, True)
    z0 = c.lo[2]
    if hem == 'hem': p.stitch(np.where(T, c.z-z0-.022, 9), c.x, T, thread); p.stitch(np.where(T, c.z-z0-.026, 9), c.x, T, thread)
    if hem == 'rib': w = p.on(T)*p.edge(z0+.062-c.z); p.rib(w, c.u); p.seam(np.where(T, c.z-z0-.062, 9), c.x, T); p.raise_(-w, .6)
    if hem == 'cord': p.stitch(np.where(T, c.z-z0-.03, 9), c.x, T); p.shade(p.on(T)*p.line(c.z-z0-.016, .014), .93); p.raise_(p.on(T)*np.sin(c.u*2*np.pi/.016+nz(40))*p.edge(z0+.034-c.z), .7)
    if c.tmax:
        q = c.tmax-c.t
        if cuffs == 'hem': p.stitch(np.where(c.arm, q-.02, 9), c.ang*.05, c.arm, thread); p.stitch(np.where(c.arm, q-.024, 9), c.ang*.05, c.arm, thread)
        if cuffs == 'rib': w = p.on(c.arm)*p.edge(.06-q); p.rib(w, c.ang*.045); p.seam(np.where(c.arm, q-.06, 9), c.ang*.05, c.arm); p.raise_(-w, .6)
        if cuffs == 'shirt':
            p.seam(np.where(c.arm, q-.062, 9), c.ang*.05, c.arm, thread, True); p.stitch(np.where(c.arm, q-.006, 9), c.ang*.05, c.arm, thread); p.shade(p.on(c.arm)*p.line(np.where(q < .15, c.ang-2.2, 9)*.045, .0016), .5)
            p.button(np.where(c.arm, (c.ang-2.0)*.045, 9), q-.03, .0048)
        if cuffs == 'tab': p.stitch(np.where(c.arm, q-.02, 9), c.ang*.05, c.arm, thread); m = np.where(c.arm, 1, 0); a = np.where(c.arm, c.ang*.045, 9); p.patch(a, q-.035, .07, .026, c.arm, 0, thread, .008, None, .8)
def crew(p, rgb=None, wide=.018, v=False): # the ribbed ring round the neck: found as the cloth's own top edge
    c = p.c; d = neck(c); w = p.on(~c.arm)*p.edge(wide-d); ang = np.arctan2(c.x, -(c.y-c.ym)); p.rib(w, ang*.075, .0034, .35); p.seam(np.where(~c.arm, d-wide, 9), ang*.075, ~c.arm); p.raise_(w, .5)
    if rgb is not None: p.ink(w, rgb)
EDGE = {}
def neck(c): # how far each point is from the neck's edge
    if c.name in EDGE: return EDGE[c.name]
    if c.name.startswith('hg_cut_') and 'open' not in c.name: # cut to a rule (Editor/Tailor.cs), so measured by the same rule
        k = c.name[7:].replace('_f', ''); f = c.f; M = c.z-(1.705 if f else 1.690)-(c.y-.02)*.42; s = 1.085
        if k == 'low': M = c.z-(1.752 if f else 1.742)-(c.y-.02)*.12; s = 1.01
        if k == 'armour': M = M+np.where(c.y < 0, .035, .012)
        if k == 'tabard': V = c.y < .01; M = np.where(V, (c.z-(1.52 if f else 1.50)-c.ax*2.0)/2.06, M+.012); s = 1
        o = np.where(c.hit & ~c.arm & (c.z > c.shoulder-.16), np.maximum(-M, 0)/s, 9).astype(np.float32); o[(k == 'low') & (np.hypot(c.x, c.y-.03) > .115)] = 9; EDGE[c.name] = o; return o
    from collections import Counter
    key = {}; ids = np.array([key.setdefault(tuple(np.round(q, 4)), len(key)) for q in c.P]); inv = np.zeros((len(key), 3)); inv[ids] = c.P; n = Counter()
    for t in ids[c.T]:
        for a, b in ((0, 1), (1, 2), (2, 0)): n[tuple(sorted((t[a], t[b])))] += 1
    segs = [(inv[a], inv[b]) for (a, b), k in n.items() if k == 1 and a != b]; hi = c.hi[2]; segs = [(a, b) for a, b in segs if min(a[2], b[2]) > c.shoulder+(-.10 if c.f else .02) and max(abs(a[0]), abs(b[0])) < .125]
    m = c.hit & ~c.arm & (c.z > c.shoulder-.16); q = np.stack([c.x[m], c.y[m], c.z[m]], -1); d = np.full(len(q), 9., np.float32)
    for a, b in segs: e = b-a; t = sat(((q-a)@e)/max(e@e, 1e-12)); d = np.minimum(d, np.linalg.norm(q-a-t[:, None]*e, axis=1))
    o = np.full((R, R), 9., np.float32); o[m] = d; EDGE[c.name] = o; print(c.name, 'neck edge', len(segs)); return o
def collar(p, rgb=None, thread=None): # along the edges of a folded collar, and the crease where it turns over
    c = p.c; g = c.col.astype(np.float32); a, b = (c.uvx-.892)/.075, (c.uvy-.30)/.32; e = np.minimum(np.minimum(1-a, 9)*.085, np.minimum(b, 1-b)*.42); d = np.where(c.col, e, 9)
    p.still = np.maximum(p.still, g); p.stitch(d-.005, np.where(e == (1-a)*.085, b*.42, a*.085), c.col, thread); p.shade(g*sat(1-np.abs(a-.45)/.05), .9); p.shade(g*sat(1-a/.12)*.6, .75)
    if rgb is not None: p.ink(g, rgb)
def band(p): # the ribbing of a band round the neck, and the seam it's sewn on by
    c = p.c; g = c.col.astype(np.float32); a, b = (c.uvx-.892)/.075, (c.uvy-.30)/.32; p.still = np.maximum(p.still, g); p.rib(g, b*.44, .0052, .8); p.shade(g*sat(1-np.abs(a-.16)/.05), .7)
def front_zip(p, z0, z1, **k): c = p.c; w = ~c.arm & c.front & (c.z > z0) & (c.z < z1); p.zip(np.where(w, c.u, 9), c.z, w, **k); p.pull(np.where(~c.arm & c.front, c.u, 9), c.z-(z1-.012))
def flap_front(p, z0, z1, w=.045, studs=0, rgb=(.1, .1, .1), thread=None): # a storm flap over the zip
    c = p.c; g = ~c.arm & c.front & (c.z > z0) & (c.z < z1); d = np.where(g, c.u, 9); m = p.edge(w/2-np.abs(d)); p.raise_(m*p.on(g), 1.3); p.shade(p.line(d-w/2, .002)*g, .6); p.shade(sat(1-np.abs(d-w/2-.003)/.005)*(d > w/2)*g, .82); p.stitch(d-w/2+.004, c.z, g, thread); p.stitch(d+w/2-.001, c.z, g, thread)
    for i in range(studs): z = z1-.03-(z1-z0-.06)*i/max(studs-1, 1); p.button(np.where(g, c.u, 9), c.z-z, .0065, rgb)
def placket(p, z0, z1, n, rgb=WHITE, w=.032, thread=None): # a buttoned front
    c = p.c; g = ~c.arm & c.front & (c.z > z0) & (c.z < z1); d = np.where(g, c.u, 9); m = p.edge(w/2-np.abs(d)); p.raise_(m*p.on(g), .7); p.shade(p.line(d-w/2, .0016)*g, .68)
    for q in (-1, 1): p.stitch(d+q*(w/2-.004), c.z, g, thread)
    if z1-z0 < .3: p.stitch(np.where(np.abs(d) < w/2, c.z-z0-.003, 9), c.x, ~c.arm & c.front, thread)
    for i in range(n): p.button(np.where(g, c.u, 9), c.z-(z1-.018-(z1-z0-.05)*i/max(n-1, 1)), .0052, rgb)
def hiviz(p, belly=(1.13, 1.27), braces=True, sleeves=True, w=.05): # tape round the body, over the shoulders and round the arms
    c = p.c; T = ~c.arm
    if braces: p.band(np.where(T & (c.z > belly[-1]), c.ax-.10, 9), w, c.z, T)
    for z in belly: p.band(np.where(T, c.z-z, 9), w, c.x, T)
    if sleeves and c.tmax > .3:
        for t in (.16, .30): p.band(np.where(c.arm, c.t-t, 9), w, c.ang*.055, c.arm)
    elif sleeves and c.tmax: p.band(np.where(c.arm, c.t-c.tmax+.06, 9), w, c.ang*.055, c.arm)
def pockets(p, kind='slit', z=1.09, **k):
    c = p.c; g = ~c.arm & c.front
    for q in (-1, 1): p.slit(np.where(g, c.u*q-.125, 9), c.z-z, -.32 if q else 0, .15, g, **k)
def pants(p, kind, thread=None, fly=True, waist='band'):
    c = p.c; z1 = c.hi[2]; g = np.ones((R, R), bool); crotch = .955 if c.name in ('hg_cut_jeans', 'hg_cut_chinos') else .84 if not c.f else .97
    p.seam(np.where(c.z < z1-.05, c.la*c.rad, 9), c.z, None, thread, kind == 'jeans')
    p.seam(np.where((c.z < crotch) & (np.abs(c.la) > 1.6), (np.pi-np.abs(c.la))*c.rad, 9), c.z, None, thread)
    p.seam(np.where(c.z > crotch-.01, c.x, 9), c.z, (c.z < z1-.045), thread, kind == 'jeans')
    if waist == 'band': p.seam(z1-.042-c.z, c.x, None, thread); p.stitch(z1-.004-c.z, c.x, 1, thread); p.raise_((c.z > z1-.042)*1., .8)
    if waist == 'band': p.still = np.maximum(p.still, sat((c.z-(z1-.13))/.05)*.9)
    if waist == 'elastic': w = p.on(c.z > z1-.045).astype(np.float32); p.raise_(w*np.sin(c.u*2*np.pi/.009+nz(16)*.8), .9); p.shade(w*(np.sin(c.u*2*np.pi/.009+nz(16)*.8) < -.3), .86); p.seam(z1-.045-c.z, c.x)
    if waist == 'band':
        for x in (.055, .125): p.patch(np.where(c.front, c.ax-x, 9), c.z-z1+.021, .011, .05, None, 0, thread, .002, None, 1.0)
        p.patch(np.where(~c.front, c.ax-.07, 9), c.z-z1+.021, .011, .05, None, 0, thread, .002, None, 1.0)
    if waist == 'band': p.still = np.maximum(p.still, sat((c.lo[2]+.12-c.z)/.03)*.95)
    if fly:
        d = np.where(c.front & (c.z > z1-.20) & (c.z < z1-.042), c.u, 9); cur = .035*np.sqrt(sat((c.z-(z1-.20))/.05)); p.stitch(np.where(d < 8, d-cur, 9), c.z, 1, thread); p.stitch(np.where(d < 8, d-cur+.005, 9), c.z, 1, thread); p.button(np.where(c.front, c.u, 9), c.z-z1+.021, .0085, (.55, .42, .28) if kind == 'jeans' else (.12, .12, .12))
    return z1, crotch

def J(cut, weave, fn, nm, **k): return dict(cut=cut, weave=weave, fn=fn, nm=nm, **k)
NM = {**{'hg_cut_'+k: 'jacket_hive_NM 1.png' for k in ('low', 'crew', 'collar', 'short', 'armour', 'tabard', 'tall', 'hood')}, **{'hg_cut_'+k+'_f': 'jacket_hive_NM.png' for k in ('low', 'crew', 'collar', 'short', 'armour', 'tabard', 'tall', 'hood')}, 'hg_cut_open': 'sportpants_alt_black_NM.png', 'hg_cut_jeans': 'sportpants_alt_black_NM.png', 'hg_cut_jeans_f': 'tights_gray_NM.png', 'hg_cut_chinos': 'sportpants_alt_black_NM.png', 'hg_cut_chinos_f': 'tights_gray_NM.png', 'hg_jacket': 'jacket_hive_NM 1.png', 'hg_jacket_f': 'jacket_hive_NM.png', 'hg_tshirt': 'tshirt_white_NM.png', 'hg_tshirt_f': 'tshirt_turquoise_NM.png', 'hg_hoodie': 'hoodie_grey_NM.png', 'hg_hoodie_f_1': 'Hoodie_turquoise_NM.png', 'hg_jumper_f': 'sportswear_sweater_granit_NM.png', 'hg_vest': 'male_tanktop_yellow_NM.png', 'hg_vest_f': 'tanktop_yellow_NM.png',
      'hg_chinos': 'sportpants_alt_black_NM.png', 'hg_joggers': 'sweatpants_black_NM.png', 'hg_trackies': 'sportpants_grey_NM.png', 'hg_joggers_f': 'sportwear_pants_granit_NM.png', 'hg_leggings': 'tights_gray_NM.png', 'hg_shorts': 'shorts_white_NM.png', 'hg_shorts_f': 'shorts_turquoise_NM.png'}
exec(open(os.path.join(os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('-P')+1])), 'garments.py'), encoding='utf8').read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('-P')+1])), 'shoes.py'), encoding='utf8').read())
cache = {}
for name, weave, cuts, fn in GARMENTS:
    for cut in cuts:
        n = name+('_f' if cut in FEMALE else '')
        if only and name not in only and n not in only: continue
        if cut not in SHOES and not os.path.exists(os.path.join(flat, cut+'.bin')): continue
        t0 = time.time()
        if cut not in cache: cache.clear(); c = Shoe(cut) if cut in SHOES else Cloth(cut); cache[cut] = c if cut in SHOES else c.leg() if cut in LEGS else c.top()
        p = Paint(cache[cut], weave); r = fn(p) or {}; p.deep = 0. if os.path.exists(os.path.join(flat, cut+'.new')) else r.get('deep', 1.0); # cut by clothes/pattern.py: its folds are in the cloth, and UMA's creases would land anywhere
        p.finish(n, NM[cut], r.get('tone', 1.0)); print('  %.1fs' % (time.time()-t0))
