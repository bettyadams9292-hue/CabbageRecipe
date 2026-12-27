# Footwear: soles, toe caps, stitched panels, eyelets and laces. Read by details.py after garments.py.
import types
class Shoe(Cloth):
    """A shoe laid flat (both feet share the page). a: metres from heel to toe; b: across, + to the outside; h: up from the ground."""
    def __init__(s, name):
        super().__init__(name); s.f = name.endswith('_f'); P, U, T = rd(os.path.join(flat, name+'.bin')); Q = U*(R-1); n3 = np.zeros((R, R, 3), np.float32)
        keep = P[T].mean(1)[:, 0] > 0; T = T[keep]; key = {}; at = np.array([key.setdefault(tuple(np.round(q, 4)), len(key)) for q in P]); VN = np.zeros((len(key), 3)); fn = np.cross(P[T[:, 1]]-P[T[:, 0]], P[T[:, 2]]-P[T[:, 0]]); [np.add.at(VN, at[T[:, k]], fn) for k in range(3)]; VN = (VN/(np.linalg.norm(VN, axis=1, keepdims=True)+1e-12))[at]; pos = np.zeros((R, R, 3), np.float32); hit = np.zeros((R, R), bool)
        for t in T: # one foot only: the other's its mirror
            q = Q[t]; a, b, d = q; ar = (b[0]-a[0])*(d[1]-a[1])-(b[1]-a[1])*(d[0]-a[0])
            if abs(ar) < 1e-6: continue
            x0, x1 = int(max(0, q[:, 0].min()-1)), int(min(R-1, q[:, 0].max()+2)); y0, y1 = int(max(0, q[:, 1].min()-1)), int(min(R-1, q[:, 1].max()+2)); y, x = np.mgrid[y0:y1+1, x0:x1+1]
            w1 = ((x-a[0])*(d[1]-a[1])-(y-a[1])*(d[0]-a[0]))/ar; w2 = ((b[0]-a[0])*(y-a[1])-(b[1]-a[1])*(x-a[0]))/ar; w0 = 1-w1-w2; m = (w0 >= -.02) & (w1 >= -.02) & (w2 >= -.02)
            if m.any(): v = P[t]; pos[y0:y1+1, x0:x1+1][m] = (w0[..., None]*v[0]+w1[..., None]*v[1]+w2[..., None]*v[2])[m]; hit[y0:y1+1, x0:x1+1] |= m; n3[y0:y1+1, x0:x1+1][m] = (w0[..., None]*VN[t[0]]+w1[..., None]*VN[t[1]]+w2[..., None]*VN[t[2]])[m]
        for k in (1, 2, 4, 6):
            for ax, st in ((0, k), (0, -k), (1, k), (1, -k)): g = np.roll(hit, st, ax) & ~hit; pos[g] = np.roll(pos, st, ax)[g]; n3[g] = np.roll(n3, st, ax)[g]; hit |= g
        s.hit = hit; s.x, s.y, s.z = pos[..., 0], pos[..., 1], pos[..., 2]; F = P[P[:, 0] > 0]; s.h = s.z-F[:, 2].min(); sole = F[F[:, 2] < F[:, 2].min()+.03][:, :2]; mid = sole.mean(0); w, v = np.linalg.eigh(np.cov((sole-mid).T)); ax = v[:, 1]*(-1 if v[1, 1] > 0 else 1); out_ = np.array([-ax[1], ax[0]]); out_ *= np.sign(out_[0])
        al = (sole-mid)@ax; s.long = al.max()-al.min(); s.a = (s.x-mid[0])*ax[0]+(s.y-mid[1])*ax[1]-al.min(); s.b = (s.x-mid[0])*out_[0]+(s.y-mid[1])*out_[1]; s.high = F[:, 2].max()-F[:, 2].min()
        fa = (F[:, :2]-mid)@ax-al.min(); fb = (F[:, :2]-mid)@out_; fh = F[:, 2]-F[:, 2].min()
        # which way is out, so the lining can be told from the outside: the winding's checked on the sole's edge.
        lowpart = s.h < .03; o = np.sign(np.nansum((n3[..., 0]*s.b*out_[0]+n3[..., 1]*s.b*out_[1])[hit & lowpart])) or 1; n3 *= o; s.nx = n3[..., 0]*out_[0]+n3[..., 1]*out_[1]; s.na = n3[..., 0]*ax[0]+n3[..., 1]*ax[1]; s.nz = n3[..., 2]
        s.under = hit & (s.nz < -.75) & (s.h < .03)
        # the middle of the leg hole, and the line over the instep from the toe to the top of the tongue
        rim = fh > s.high*.86; ca, cb = fa[rim].mean(), fb[rim].mean(); s.inside = hit & (s.h > .055) & ((s.na*(s.a-ca)+s.nx*(s.b-cb)) < -.002); s.ca = ca
        top = []
        for q in np.linspace(.99, .0, 60):
            A = s.long*q; m = (np.abs(fa-A) < .012) & (np.abs(fb-cb*(1-q)) < .02)
            if m.any() and A > ca-.01: top.append((A, fh[m].max()))
        top = np.array(top); hh = np.maximum.accumulate(top[:, 1]); s.line_ = np.stack([top[:, 0], hh], 1); seg = np.concatenate([[0], np.cumsum(np.hypot(np.diff(top[:, 0]), np.diff(hh)))])
        m = hit & ~s.under; best = np.full((R, R), 9., np.float32); s.s = np.zeros((R, R), np.float32) # how far up over the instep, from the toe
        for i in range(len(top)-1):
            p0, p1 = s.line_[i], s.line_[i+1]; e = p1-p0; l2 = max(e@e, 1e-9); t = sat(((s.a-p0[0])*e[0]+(s.h-p0[1])*e[1])/l2); d = np.hypot(s.a-p0[0]-t*e[0], s.h-p0[1]-t*e[1]); g = m & (d < best); best[g] = d[g]; s.s[g] = (seg[i]+t*(seg[i+1]-seg[i]))[g]
        s.over = best; s.S = seg[-1]; s.arm = np.zeros((R, R), bool); s.front = s.b > 0; s.ym = 0; s.cb = cb; print(name, 'long %.3f high %.3f instep %.3f under %.2f inside %.2f' % (s.long, s.high, s.S, s.under[hit].mean(), s.inside[hit].mean()))
def rubber(p, high, rgb, line=None, tread=True): # the sole's edge and what's underneath
    c = p.c; e = high+.010*sat((c.long*.22-c.a)/.05)*0; m = p.on(~c.inside)*p.edge(e-c.h); m = np.maximum(m, p.on(c.under)); p.ink(m, rgb); p.raise_(m, 1.6); p.shade(sat(1-np.abs(c.h-e-.0015)/.0025)*p.on(~c.under & ~c.inside), .55); p.ink(p.line(c.h-high*.42, .0012)*m*~c.under, [v*.6 for v in rgb])
    if line is not None: p.ink(p.line(c.h-high*.72, .0028)*m*~c.under, line)
    if tread: q = np.abs(((c.a+np.abs(c.b)*.6)/.011 % 1)-.5)*2; g = p.on(c.under).astype(np.float32); p.raise_((q > .45)*g, 1.8); p.ink(g*(q < .4), [v*.55 for v in rgb])
def laces(p, s0, s1, n, rgb, half=.017, metal=None, stay=.030):
    # Tongue between the two stays, eyelets down each, laces straight across the top and crossing under.
    c = p.c; g = ~c.inside & ~c.under & (c.nz+c.na*.6 > .1) & (c.over < .03); b = c.b-c.cb*sat(c.s/c.S); q = np.where(g & (c.s > s0-.004), b, 9); inn = p.edge(half*.62-np.abs(q)); p.shade(inn*p.on(g & (c.s > s0)), .78); p.raise_(-inn*p.on(g & (c.s > s0)), 1.4); p.shade(p.line(np.abs(q)-half*.62, .0018)*p.on(g & (c.s > s0) & (c.s < s1+.012)), .55); p.stitch(np.where(g & (c.s < s1+.012), np.abs(q)-half*.62-.003, 9), c.s, g & (c.s > s0))
    p.seam(np.where(g & (c.s > s0-.004) & (c.s < s1+.012), np.abs(q)-stay, 9), c.s, g); e = np.where(g & (np.abs(b) < stay), c.s-s0+.004, 9); p.seam(e, b, g)
    step = (s1-s0)/(n-1)
    for i in range(n):
        z = s0+.004+i*step
        for k in (-1, 1): r = np.hypot(np.where(g, b*k-half-.003, 9), c.s-z); p.ink(p.edge(.0033-r), metal or (.04, .04, .045)); p.raise_(p.edge(.0033-r)-p.edge(.0016-r)*1.5, .8); p.ink(p.edge(.0015-r), (.02, .02, .02))
        if i < n-1:
            for k in (-1, 1): d = np.where(g & (np.abs(b) < half+.002) & (c.s > z) & (c.s < z+step), (c.s-z-step/2)-k*b*step/(2*half), 9); m = p.line(d, .0042); p.shade(sat(1-np.maximum(np.abs(d)-.002, 0)/.002)*(d < 8)*(m < .5), .7); p.ink(m, [v*(.94 if k > 0 else .86) for v in rgb]); p.raise_(m*np.sqrt(sat(1-(d/.0024)**2)), 2.0); p.ink(m*(np.sin((b+c.s*k)*2*np.pi/.0021) > .4)*.5, [v*.72 for v in rgb], .5)
    z = s0+.004+(n-1)*step; bow = np.where(g, c.s-z, 9)
    for k in (-1, 1): # the bow, lying across the top
        u, v = np.where(g, b*k, 9), bow; r = np.abs(np.hypot((u-.0135)/.0125, (v-.004)/.0062)-1)*.0075; m = p.edge(.0022-r); p.ink(m, rgb); p.raise_(m, 2); d = np.where((u > 0) & (u < .021), v+.004+u*.55, 9); m = p.line(d, .0042); p.ink(m, rgb); p.raise_(m, 1.8)
    m = p.edge(.0042-np.hypot(np.where(g, b, 9), bow)); p.ink(m, [v*.9 for v in rgb]); p.raise_(m, 2.6)
def lining(p, rgb=(.10, .10, .11), pad=.012):
    c = p.c; p.ink(p.on(c.inside), rgb); d = np.where(~c.inside & ~c.under & (c.over > .004), c.high-c.h, 9)
def panel(p, d, along, where, mm=.9, dark=.92, thread=None): # a piece laid on over the rest: d > 0 is on it
    g = p.on(where); m = p.edge(np.where(where, d, -1)); p.raise_(m*g, mm); p.shade(m*g, dark); p.shade(sat(1-np.abs(np.minimum(np.where(where, d, 9), 0))/.004)*(d < 0)*g, .78); p.stitch(np.where(where, d-.0028, 9), along, g, thread); p.stitch(np.where(where, d-.0056, 9), along, g, thread)
def upper(c): return ~c.inside & ~c.under
def trainers(p):
    c = p.c; g = upper(c); rub = .030; p.still[:] = .92; panel(p, c.long*.30+(c.h-rub)*.5-c.a, c.h, g & (c.h > rub)); toe = c.a-c.long*.80+.02*np.cos(c.b*30); panel(p, np.where(c.h < .062-(np.abs(c.b)*.1), toe, -1), c.b, g, .8, .95)
    v = g & (c.a > c.long*.74) & (np.abs(c.b) < .028) & (c.h > rub+.012); r = np.hypot(((c.a/.0075) % 1-.5)*.0075, ((c.b/.0075) % 1-.5)*.0075); p.shade(p.edge(.0013-r)*p.on(v), .35); p.raise_(-p.edge(.0013-r)*p.on(v), .8)
    side = g & (c.h > rub+.002) & (np.abs(c.b-c.cb) > .018) & (c.a > c.long*.36) & (c.a < c.long*.66); d = (c.a-c.long*.50)+(c.h-.055)*.75
    m = p.line(np.where(side, d, 9), .030); p.ink(m*p.on(side), (.16, .17, .20)); p.raise_(m*p.on(side), .7); p.stitch(np.where(side, np.abs(d)-.0125, 9), c.h, side, (.55, .56, .58))
    p.ink(p.on(g & (c.h > rub+.016))*p.edge(.018-c.a), (.16, .17, .20)); lining(p, (.62, .62, .63)); laces(p, c.S*.40, c.S*.80, 6, (.93, .93, .92)); rubber(p, rub, (.90, .90, .88)); return dict(deep=.35)
def runners(p):
    c = p.c; g = upper(c); wave = .034+.006*np.cos(c.a/c.long*np.pi*2)+.010*sat(1-c.a/.07); p.still[:] = .95; k = np.sin((c.a+c.b)*2*np.pi/.0042)*np.sin((c.a-c.b+c.h)*2*np.pi/.0042); w = p.on(g & (c.h > .03)); p.raise_(k*w, .35); p.shade(w*(k < -.35), .84)
    panel(p, c.long*.26-(c.h-.05)*.35-c.a, c.h, g, .9, .96); panel(p, np.where(g, .058+.018*sat((c.a-c.long*.7)/.08)-c.h, -1), c.a, g & (c.a > c.long*.62), .7, .94)
    s = g & (np.abs(c.b-c.cb) > .016) & (c.a > c.long*.30) & (c.a < c.long*.62); u = c.a+(c.h-.05)*.6; j = np.floor(u/.015); m = p.line(np.where(s & (np.abs(c.h-.058) < .016-(j-7)*.0011), (u/.015-j-.5)*.015, 9), .0055); p.ink(m, (.92, .93, .93)); p.raise_(m, .5); q = p.on(g & (c.h > .05))*p.edge(.026-c.a); p.ink(q, (.92, .93, .93)); lining(p, (.12, .12, .13)); laces(p, c.S*.42, c.S*.80, 6, (.14, .14, .15))
    low_ = p.on(g | c.under)*p.edge(wave-c.h); p.ink(low_, (.93, .93, .92)); p.raise_(low_, 2); p.shade(sat(1-np.abs(c.h-wave-.001)/.002)*g, .5)
    for q in (.35, .55, .75): p.ink(p.line(c.h-wave*q-.002*np.sin(c.a*60), .0014)*low_*g, (.72, .73, .74))
    m = p.on(g | c.under)*p.edge(.009-c.h); p.ink(np.maximum(m, p.on(c.under)), (.10, .10, .11)); q = np.abs(((c.a+np.abs(c.b)*.8)/.014 % 1)-.5)*2; p.raise_((q > .4)*p.on(c.under), 1.8); return dict(deep=.3)
def hitops(p):
    c = p.c; g = upper(c); p.still[:] = .9; rub = .030; panel(p, .040+(c.h-rub)*.12-c.a, c.h, g & (c.h > rub)); panel(p, np.where(c.h > .118, .012-np.abs(c.h-.135), -1), c.a, g & (np.abs(c.b-c.cb) > .012), .6, .95)
    toe = np.where(g, c.a-c.long*.79+.35*np.abs(c.b)*0, -1); m = p.edge(toe)*p.on(g); p.ink(m, (.90, .90, .87)); p.raise_(m, 1.2); p.shade(p.line(toe, .003)*p.on(g), .6); q = p.on(g & (c.h > rub))*p.edge(.009-np.abs(c.b-c.cb*.5))*(c.a < c.ca); p.ink(q, (.90, .90, .87)); p.raise_(q, .6)
    lining(p, (.16, .16, .17)); laces(p, c.S*.34, c.S*.90, 9, (.93, .93, .91), metal=(.66, .66, .67)); rubber(p, rub, (.92, .92, .89), (.14, .15, .20)); return dict(deep=.4)
def boots(p):
    c = p.c; g = upper(c); p.still[:] = .85; sole = .032; gr = nz(2)*.6+nz(5)*.5; p.raise_(gr*p.on(g), .16); p.shade(sat(gr-.5)*p.on(g)*.5, 1.12); panel(p, np.where(g, c.a-c.long*.76, -1), c.b, g & (c.h > sole), .9, 1.0); panel(p, .046-(c.h-.05)*.10-c.a, c.h, g & (c.h > sole) & (c.h < .13), .9, .97)
    q = c.high-.030-c.h; w = p.on(g & (np.abs(c.b-c.cb)+sat(c.ca-c.a)*2 > .012)); m = p.edge(.030-np.abs(q-.012)*2.2)*w; p.raise_(m*(1+np.cos(q*2*np.pi/.013)), .9); p.seam(np.where(g, c.h-c.high+.052, 9), c.a, g); lining(p, (.07, .07, .075)); laces(p, c.S*.36, c.S*.92, 9, (.05, .05, .055), metal=(.36, .35, .33))
    bend = g & (c.a > c.long*.60) & (c.a < c.long*.76); p.shade(sat(np.sin((c.a+nz(30)*.0015)*2*np.pi/.011)-.3)*p.on(bend)*.7, 1.16); lug = (c.a/.016 % 1 < .28) & (c.h < .014); rubber(p, sole, (.045, .045, .048), None, False); p.raise_(-(p.on(g & lug)*1.), 2.5)
    p.stitch(np.where(g, c.h-sole+.004, 9), c.a+c.b, g, (.42, .36, .22)); u = p.on(c.under).astype(np.float32); t = np.maximum(np.abs(((c.a+c.b)/.02 % 1)-.5), np.abs(((c.a-c.b)/.02 % 1)-.5))*2; p.raise_(u*(t > .6), 2.5); p.shade(p.on(c.under & (np.abs(c.a-c.long*.34) < .006)), .4); return dict(deep=.6)
DYE.update(trainers='e6e6e2', runners='2b4a8c', hitops='1b1c20', boots='1a1a1c')
NM.update({'hg_trainers': 'shoe_low_white_NM.png', 'hg_trainers_f': 'shoe_low_white_NM.png', 'hg_hitops': 'shoes_tall_black_NM.png', 'hg_hitops_f': 'shoes_tall_black_NM.png'}); FEMALE |= {'hg_trainers_f', 'hg_hitops_f'}; SHOES = {'hg_trainers', 'hg_trainers_f', 'hg_hitops', 'hg_hitops_f'}
GARMENTS += [('trainers', 'leather', ['hg_trainers', 'hg_trainers_f'], trainers), ('runners', 'plain', ['hg_trainers', 'hg_trainers_f'], runners), ('hitops', 'twill', ['hg_hitops', 'hg_hitops_f'], hitops), ('boots', 'plain', ['hg_hitops', 'hg_hitops_f'], boots)]
def see_shoe(p, name, d, n, al): # both sides, from above, and the sole
    c = p.c; W = 420; dye = np.array([int(DYE[name.replace('_f', '')][i:i+2], 16)/255 for i in (0, 2, 4)]); a = p.a[..., None]; col = (d[..., None]*dye)*(1-a)+p.t*a; gx = (n[..., 3] if al else n[..., 0])-.5; gy = n[..., 1]-.5; col = col*(1+(gx*.9+gy*.6)[..., None]); im = np.full((W, W*4, 3), .42, np.float32); sc = W*.9/c.long; H = 60
    for k, (X, Y, D, g) in enumerate(((c.a, c.h, c.b, c.hit & (c.nx > -.2) & ~c.inside), (c.long-c.a, c.h, -c.b, c.hit & (c.nx < .2) & ~c.inside), (c.a, c.b+.10, c.h, c.hit & (c.nz > -.3)), (c.a, .10-c.b, -c.h, c.under))):
        x = (X[g]*sc+W*.05).astype(int); y = (Y[g]*sc+(H if k < 2 else 40)).astype(int); o = np.argsort(D[g]); x, y, v = x[o], y[o], col[g][o]; ok = (x >= 1) & (x < W-1) & (y >= 1) & (y < W-1); x, y, v = x[ok], y[ok], v[ok]
        for q in (0, 1):
            for r in (0, 1): im[y+q, x+r+k*W] = v
    save(im, os.path.join(SEE, name+'.png')); print('seen', name)
