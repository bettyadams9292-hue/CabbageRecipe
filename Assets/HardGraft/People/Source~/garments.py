# What each garment is made of. Read by details.py, which has the tools. The uniforms are Brack's own: no real force,
# service or firm's badge or name is on any of them, only the plain words you'd read on anybody's.
CUTS = {k: ['hg_cut_'+k, 'hg_cut_'+k+'_f'] for k in ('low', 'crew', 'collar', 'short', 'armour', 'tabard', 'tall', 'hood')}
FEMALE = {v[1] for v in CUTS.values()} | {'hg_cut_jeans_f', 'hg_cut_chinos_f', 'hg_jacket_f', 'hg_tshirt_f', 'hg_hoodie_f_1', 'hg_jumper_f', 'hg_vest_f', 'hg_joggers_f', 'hg_leggings', 'hg_shorts_f'}
LEGS = {'hg_cut_jeans', 'hg_cut_jeans_f', 'hg_cut_chinos', 'hg_cut_chinos_f', 'hg_chinos', 'hg_cut_open', 'hg_joggers', 'hg_trackies', 'hg_joggers_f', 'hg_leggings', 'hg_shorts', 'hg_shorts_f'}
JK, TS, HD, VS = ['hg_jacket', 'hg_jacket_f'], ['hg_tshirt', 'hg_tshirt_f'], ['hg_hoodie', 'hg_hoodie_f_1'], ['hg_vest', 'hg_vest_f']
ORANGE_THREAD = (.72, .46, .18)
def T(p): return ~p.c.arm
def F(p): return ~p.c.arm & p.c.front
def B(p): return ~p.c.arm & ~p.c.front
def dz(p): return .06 if p.c.f else 0 # women's cuts sit that much higher on the page
def low(p): return p.c.lo[2]

def standing(p, rib=False, teeth=(.62, .62, .64), wide=.0055): # a zip-up collar: the seam it's sewn on by, its ribbing, a line of stitching along the top, and the last of the zip
    c = p.c; g = c.col.astype(np.float32); a, b = (c.uvx-.892)/.075, (c.uvy-.30)/.32; p.still = np.maximum(p.still, g); at = np.where(b < .5, b, b-1)*.46; h = a*.11
    if rib: p.rib(g*(np.abs(at) > .012), b*.46, .0040, .6)
    else: p.stitch(np.where(c.col, a-.40, 9)*.11, b*.46, c.col)
    p.shade(g*sat(1-np.abs(a-.02)/.05), .72); p.zip(np.where(c.col & (a < .56), at, 9), h, c.col & (a < .56), teeth=teeth, wide=wide)
def hood(p): # its two halves, the hem along its edge, and the eyelets for the cord
    c = p.c; g = c.col.astype(np.float32); a, b = (c.uvx-.888)/.109, (c.uvy-.64)/.355; p.still = np.maximum(p.still, g); x = a*.36; y = (b-.5)*1.1
    for q in (-1, 1): p.seam(np.where(c.col & (a > .30), y-q*.052*(1-sat(a-.3)*.35), 9), x, c.col & (a > .30), None, True)
    p.stitch(np.where(c.col, x-.36*.38, 9), y, c.col); p.shade(g*sat(1-np.abs(a-.32)/.03), .86); p.shade(g*sat(1-a/.28)*.8, .62)
# ---- everyday tops
def tracksuit(p):
    c = p.c; standing(p); common(p, 'rib', 'rib'); front_zip(p, low(p), 1.77)
    for k, w in ((0, .021), (.019, .004)): p.ink(p.line(np.where(c.arm & (c.ru > 0), c.ry-k, 9), w)*p.on(c.t < c.tmax-.06), WHITE)
    k = sat((c.sx-c.ax)/.09); d = np.where(T(p) & (c.z > c.shoulder+.02), c.y-(c.cy0*(1-k)+c.ym*k), 9) # over the shoulder, from the sleeve's line to the collar
    for k, w in ((0, .021), (.019, .004)): p.ink(p.line(d-k, w)*(c.ax > .08), WHITE)
    pockets(p, z=low(p)+.15)
def bomber(p):
    c = p.c; standing(p, True); common(p, 'rib', 'rib'); front_zip(p, low(p), 1.75, teeth=(.72, .66, .5)); pockets(p, z=low(p)+.16, zipped=None)
    a = np.where(c.arm & (c.x > 0), c.ry, 9); p.patch(a, c.t-.13, .075, .09, c.arm, 0, None, .006); p.zip(np.where(np.abs(a) < .034, c.t-.105, 9), c.ry, c.arm, teeth=(.72, .66, .5), wide=.004)
    return dict(deep=1.25)
def harrington(p):
    c = p.c; standing(p, True); common(p, 'rib', 'rib'); front_zip(p, low(p), 1.75, teeth=(.66, .62, .5)); g = F(p)
    for q in (-1, 1): p.slit(np.where(g, c.u*q-.118, 9), c.z-low(p)-.15, -.35, .15, g, .026); p.button(np.where(g, c.u*q-.118, 9), c.z-low(p)-.15, .006, (.25, .18, .12))
    v = c.shoulder-.03+.045*np.abs(np.cos(c.x*np.pi/.2)); p.seam(np.where(B(p), c.z-v, 9), c.x, B(p), None, True)
def puffer(p):
    c = p.c; p.quilt(np.where(T(p), c.z, 0), .062, T(p) & (c.z < c.shoulder+.17)); p.quilt(np.where(c.arm, c.t, 0), .058, c.arm); standing(p, wide=.007); common(p, 'none', 'none', False, True); front_zip(p, low(p), 1.77, wide=.007); pockets(p, z=low(p)+.15); return dict(deep=.5)
def gilet(p):
    c = p.c; p.quilt(np.where(T(p), c.z, 0), .055, T(p) & (c.z < c.shoulder+.17)); m = p.on(c.arm)*p.edge(c.t+.004-np.abs(c.ry)*.12); p.ink(m, (.10, .105, .12)); p.seam(np.where(c.ax > c.sx-.05, c.t+.004-np.abs(c.ry)*.12, 9), c.y, None); p.shade(sat(1-np.abs(c.t)/.012)*(c.ax > c.sx-.04), .8)
    standing(p, wide=.007); common(p, 'rib', 'none', False, False); front_zip(p, low(p), 1.77, wide=.007); pockets(p, z=low(p)+.15); return dict(deep=.7)
def leather(p):
    c = p.c; collar(p); common(p, 'none', 'hem'); front_zip(p, low(p), 1.73, teeth=(.8, .8, .82), wide=.007); g = F(p)
    for q in (-1, 1): p.slit(np.where(g, c.u*q-.11, 9), c.z-low(p)-.14, -.5, .14, g, .012, None, (.8, .8, .82))
    p.slit(np.where(g & (c.u > 0), c.u-.09, 9), c.z-c.shoulder+.05, -1.2, .10, g, .012, None, (.8, .8, .82)); p.seam(np.where(T(p), c.z-c.shoulder-.03, 9), c.x, g & (c.ax > .03), None, True)
    for q in (.14, .30): p.seam(np.where(c.arm, c.t-q, 9), c.ang*.05, c.arm)
    p.zip(np.where(c.arm & (c.t > c.tmax-.11), c.ang*.045+.07, 9), c.t, c.arm, teeth=(.8, .8, .82), wide=.005)
    m = sat(nz(30)-.6)*.5; p.shade(m, 1.18); return dict(deep=1.5)
def denim(p):
    c = p.c; o = ORANGE_THREAD; collar(p, None, o); common(p, 'shirt', 'none', thread=o, yoke=True); g = F(p); z = c.shoulder+.045; p.seam(np.where(T(p), c.z-low(p)-.05, 9), c.x, T(p), o, True); placket(p, low(p), 1.69, 6, (.62, .47, .30), .038, o)
    for q in (-1, 1):
        p.patch(np.where(g, c.u*q-.092, 9), c.z-(z-.075), .095, .125, g, .045, o, .012, (.62, .47, .30)); p.seam(np.where(g & (c.z < z-.14) & (c.z > low(p)+.05), c.u*q-.075+(c.z-low(p))*.05, 9), c.z, g, o); p.seam(np.where(g & (c.z < z-.14) & (c.z > low(p)+.05), c.u*q-.118-(c.z-low(p))*.03, 9), c.z, g, o)
        p.seam(np.where(B(p) & (c.z < c.shoulder+.055), c.u*q-.07-(c.z-low(p))*.06, 9), c.z, B(p), o)
    wear = sat(nz(40)*.5+.2); p.shade(wear, 1.13); p.shade(sat(1-np.abs(c.z-low(p)-.012)/.01)*T(p), 1.2)
def coat(p):
    c = p.c; collar(p); common(p, 'hem', 'hem'); g = F(p); flap_front(p, low(p), 1.70, .055, 5, (.10, .09, .08))
    for q in (-1, 1): p.patch(np.where(g, c.u*q-.115, 9), c.z-low(p)-.115, .125, .135, g, .05, None, .008)
    p.patch(np.where(g, c.u-.095, 9), c.z-c.shoulder+.045, .10, .024, g, 0, None, .003); p.seam(np.where(B(p) & (c.z < c.shoulder), c.x, 9), c.z, B(p))
    for q in (-1,): a = np.where(c.arm, c.ang*.045, 9); p.patch(a, c.tmax-c.t-.055, .12, .03, c.arm, 0, None, .01)
def windbreaker(p):
    c = p.c; standing(p, teeth=(.9, .9, .9)); common(p, 'cord', 'cord', yoke=False); k = c.shoulder-.03-.10*np.abs(c.x); m = p.on(T(p))*p.edge(c.z-k); p.ink(m*.94, (.10, .105, .13)); m2 = p.on(T(p))*p.line(c.z-k+.012, .018); p.ink(m2, WHITE); q = c.arm & (c.t < .10); p.ink(p.on(q)*.94, (.10, .105, .13)); front_zip(p, low(p), 1.77, teeth=(.9, .9, .9)); pockets(p, z=low(p)+.15); p.raise_(nz(3), .10); return dict(deep=1.4)
def quarter_zip(p):
    c = p.c; standing(p); common(p, 'rib', 'rib'); front_zip(p, c.shoulder-.10, 1.77); p.seam(np.where(T(p), c.z-c.shoulder-.02, 9), c.x, T(p) & (c.ax > .02)); p.stitch(np.where(F(p) & (np.abs(c.u) < .014), c.z-c.shoulder+.10, 9), c.x, F(p))
def jumper(p): # knitted by the shader (HardGraft/Cloth); here only its seams and its ribbed ends
    band(p); common(p, 'rib', 'rib')
def tshirt(p): common(p); crew(p)
def polo(p): c = p.c; collar(p); common(p, 'hem', 'hem'); placket(p, c.shoulder+.005, 1.70, 3); q = np.where(c.arm, c.tmax-c.t, 9); p.rib(p.on(c.arm)*p.edge(.022-q), c.ang*.05, .0034, .4)
def shirt(p): c = p.c; collar(p); common(p, 'shirt' if c.tmax > .3 else 'hem', 'hem', yoke=True); placket(p, low(p), 1.72, 7); p.patch(np.where(F(p), c.u-.088, 9), c.z-c.shoulder+.045, .10, .12, F(p), 0, None, .012)
def football(p):
    c = p.c; common(p); crew(p, WHITE); m = p.line(np.where(T(p) & (c.ax > .10), c.y-c.ym, 9), .05)*p.on(c.z < c.shoulder-.06); p.ink(m, WHITE); q = np.where(c.arm, c.tmax-c.t, 9); p.ink(p.on(c.arm)*p.edge(.018-q), WHITE); p.ink(p.line(q-.032, .008)*p.on(c.arm), WHITE)
    s = np.where(T(p), np.abs((c.u/.052 % 1)-.5)*2, 1); p.shade(p.on(T(p))*sat((.5-s)/.06), .80); p.words('10', np.where(B(p), c.u, 9), c.z-c.shoulder+.13, .19, WHITE, B(p), .22); p.words('BRACK', np.where(F(p), c.u, 9), c.z-c.shoulder+.10, .042, WHITE, F(p), .2)
def hoodie(p):
    c = p.c; hood(p); common(p, 'rib', 'rib'); g = F(p)
    if True:
        z0 = low(p)+.07; h = .20; w = np.where(g & (c.z > z0) & (c.z < z0+h), 1, 0); half = (.135 if c.f else .155)-.055*sat((c.z-z0-.05)/(h-.05)); d = half-np.abs(c.u); m = p.edge(np.where(w, d, -1)); p.raise_(m*p.on(g), 1.6); p.shade(p.line(np.where(w, d, 9), .003)*g, .5); p.stitch(np.where(w, d-.006, 9), c.z, g); p.stitch(np.where(w, d-.011, 9), c.z, g); p.seam(np.where(g & (np.abs(c.u) < .10), c.z-z0-h, 9), c.x, g, None, True)
        for q in (-1, 1): # the cords, hanging
            l = np.where(g & (c.z < c.shoulder+.15) & (c.z > c.shoulder-.07), c.u*q-.036-.004*np.sin(c.z*40), 9); m = p.line(l, .006); p.ink(m*p.on(), (.84, .83, .80)); p.raise_(m, 2); p.shade(sat(1-np.abs(l-.005)/.004)*(np.abs(l) > .003), .75); p.ink(p.line(l, .007)*p.on(np.abs(c.z-c.shoulder+.065) < .009), (.5, .5, .52))

# ---- everyday bottoms
def trackies(p):
    c = p.c; pants(p, 'track', None, False, 'elastic')
    for k, w in ((0, .021), (.019, .004)): p.ink(p.line(c.la*c.rad-k, w)*p.on(c.z < c.hi[2]-.05), WHITE)
    for q in (0,): p.slit(np.where(c.front, c.ax-.135, 9), c.z-c.hi[2]+.13, -.16, .15, None, .010, None, (.7, .7, .72))
    for q in (-1, 1): l = np.where(c.front & (c.z > c.hi[2]-.16) & (c.z < c.hi[2]-.03), c.u*q-.012-.003*np.sin(c.z*50), 9); p.ink(p.line(l, .005)*p.on(), WHITE); p.raise_(p.line(l, .005), 1.6)
def joggers(p):
    c = p.c; pants(p, 'jog', None, False, 'elastic'); p.slit(np.where(c.front, c.ax-.135, 9), c.z-c.hi[2]+.13, -.16, .15, None, .012)
    for q in (-1, 1): l = np.where(c.front & (c.z > c.hi[2]-.17) & (c.z < c.hi[2]-.03), c.u*q-.013-.003*np.sin(c.z*50), 9); p.ink(p.line(l, .006)*p.on(), (.84, .83, .8)); p.raise_(p.line(l, .006), 1.8)
    z = c.lo[2]+.05; w = p.on(c.z < z).astype(np.float32); p.rib(w, c.la*c.rad); p.seam(c.z-z, c.x); p.patch(np.where(~c.front & (c.x > 0), c.ax-.085, 9), c.z-c.hi[2]+.16, .12, .13)
def jeans(p):
    c = p.c; o = ORANGE_THREAD; z1, cr = pants(p, 'jeans', o); g = c.front
    q = np.where(g & (c.z < z1-.042), np.hypot((c.ax-.165)/.085, (c.z-z1+.042)/.075)-1, 9)*.08; p.shade(p.line(q, .002), .55); p.raise_(-p.line(q, .004), 1); p.stitch(q-.004, c.x+c.z, 1, o); p.stitch(q-.010, c.x+c.z, 1, o)
    for x in (.055, .115): p.button(np.where(g, c.ax-x-.01, 9), c.z-z1+.052, .003, (.62, .47, .30), 0)
    b = np.where(~g, c.ax-.082, 9); p.patch(b, c.z-z1+.155, .135, .15, ~g, 0, o, .016); p.stitch(np.where(np.abs(b) < .06, c.z-z1+.125+.03*np.abs(b)/.06, 9), b, ~g, o); p.stitch(np.where(np.abs(b) < .06, c.z-z1+.132+.03*np.abs(b)/.06, 9), b, ~g, o); p.seam(np.where(~g, c.z-z1+.075-.10*c.ax, 9), c.x, ~g, o, True)
    zk = .615 if 'jeans' in c.name else z1-.62; f = sat(1-((c.la+np.pi/2)/.95)**2)*c.hit; fade = f*np.exp(-((c.z-zk-.14)/.24)**2); p.shade(fade, 1.24); p.shade(f*sat(np.sin((c.z+np.abs(c.la+1.57)*.05+nz(40)*.004)*2*np.pi/.05)-.4)*np.exp(-((c.z-zk-.30)/.07)**2), 1.18); p.shade(sat(1-(c.z-c.lo[2])/.03), .84)
    p.stitch(c.z-c.lo[2]-.018, c.x, 1, o); p.shade(sat(1-np.abs(np.abs(c.la*c.rad)-.006)/.004), 1.1); return dict(tone=.98)
def chinos(p):
    c = p.c; z1, cr = pants(p, 'chino'); p.slit(np.where(c.front, c.ax-.125, 9), c.z-z1+.115, -.20, .15, None, .005); p.slit(np.where(~c.front, c.ax-.085, 9), c.z-z1+.11, np.pi/2, .125, ~c.front, .010); p.button(np.where(~c.front, c.ax-.085, 9), c.z-z1+.128, .005, (.2, .17, .13)); f = p.line(np.where(c.front & (c.z < z1-.2), c.la+np.pi/2, 9)*c.rad, .003); p.raise_(f, .8); p.shade(f, 1.07); p.stitch(c.z-c.lo[2]-.03, c.x)
def cargo(p, tape=False):
    c = p.c; z1, cr = pants(p, 'cargo'); p.slit(np.where(c.front, c.ax-.125, 9), c.z-z1+.115, -.20, .15, None, .006); b = np.where(~c.front, c.ax-.082, 9); p.patch(b, c.z-z1+.15, .125, .14, ~c.front, .045, None, .008, (.1, .1, .1))
    p.patch(np.where(np.abs(c.la) < 1.25, c.la*c.rad, 9), c.z-cr+.10, .145, .18, None, .055, None, .009, (.1, .1, .1), 2.0, True); zk = z1-.62; k = np.where(np.abs(c.la+np.pi/2) < 1.1, (c.la+np.pi/2)*c.rad, 9); p.patch(k, c.z-zk, .17, .24, None, 0, None, .02, None, .8); p.stitch(c.z-c.lo[2]-.03, c.x)
    if tape:
        for q in (c.lo[2]+.17, c.lo[2]+.29): p.band(c.z-q, .05, c.la*c.rad)
def cargos(p): cargo(p)
def workbottoms(p): cargo(p, True)
def leggings(p): c = p.c; z1 = c.hi[2]; p.seam(c.z-z1+.07, c.x); p.seam(np.where(c.z < z1-.07, c.la*c.rad-.03, 9), c.z, None, None, True); p.seam(np.where((np.abs(c.la) > 1.6) & (c.z < .97), (np.pi-np.abs(c.la))*c.rad, 9), c.z)
def shorts(p): c = p.c; pants(p, 'track', None, False, 'elastic'); p.ink(p.line(c.la*c.rad, .03)*p.on(c.z < c.hi[2]-.05), WHITE); p.stitch(c.z-c.lo[2]-.02, c.x)
def cargo_shorts(p): c = p.c; z1, cr = pants(p, 'cargo'); p.patch(np.where(np.abs(c.la) < 1.25, c.la*c.rad, 9), c.z-c.lo[2]-.13, .14, .15, None, .05, None, .009, (.1, .1, .1), 2.0, True); p.slit(np.where(c.front, c.ax-.125, 9), c.z-z1+.115, -.20, .14, None, .006); p.stitch(c.z-c.lo[2]-.025, c.x)
def denim_shorts(p): jeans(p); return dict(tone=.98)

# ---- at work
def hivis(p): c = p.c; standing(p, teeth=(.2, .2, .2)); common(p, 'tab', 'hem'); flap_front(p, low(p), 1.74, .05, 0); hiviz(p, (low(p)+.13, low(p)+.29)); pockets(p, z=low(p)+.07)
def lettered(word, back, ink, size=.05, cheq=None, chest=True):
    def go(p):
        c = p.c; hivis(p); z = c.shoulder-.015; p.words(word, np.where(B(p), c.u, 9), c.z-z, size, ink, B(p), .19, back, .32, .9 if len(word) > 7 else None)
        if chest: p.words(word, np.where(F(p), c.u-.10, 9), c.z-c.shoulder-.005, size*.36, ink, F(p), .18, back, .4, .9 if len(word) > 7 else None)
        if cheq:
            for zz in (low(p)+.13, low(p)+.29): p.cheq(np.where(T(p), c.u, 9), np.where(T(p), c.z-zz, 9), 2, .017, cheq[0], cheq[1], T(p))
    return go
NAVY, YEL, GREEN = (.03, .06, .20), (.82, .92, .08), (.02, .25, .12)
police_coat = lettered('POLICE', NAVY, (.95, .95, .95), .062, ((.93, .94, .95), (.03, .07, .30)))
warden_coat = lettered('PARKING', (.05, .05, .06), (.95, .95, .95), .05)
medic_coat = lettered('AMBULANCE', GREEN, (.95, .95, .95), .05)
council_coat = lettered('COUNCIL', (.05, .05, .06), (.95, .95, .95), .045)
def stab(p, word, back, ink, cheq=None): # body armour: panels, webbing, radio loop, zip at the side
    c = p.c; g = F(p); p.raise_(nz(1), .05); z1 = c.shoulder+.02
    for q in (-1, 1):
        p.patch(np.where(g, c.u*q-.078, 9), c.z-(c.shoulder-.20), .115, .12, g, .042, None, .008, None, 3.0); p.patch(np.where(g, c.u*q-.078, 9), c.z-(c.shoulder-.33), .115, .09, g, .035, None, .008, None, 3.0)
        p.shade(p.on(g)*p.line(np.where(c.z < z1, c.ax-.147, 9), .002), .6)
    for i in range(3): z = c.shoulder-.115-.028*0+i*.026; w = np.where(T(p), c.z-z, 9); m = p.line(w, .017)*p.on(T(p) & (c.ax < .15)); p.raise_(m, .9); p.shade(p.line(np.abs(w)-.0085, .0015)*p.on(T(p) & (c.ax < .15)), .6); s_ = np.where(m > 0, np.abs((c.x/.036 % 1)-.5)*.036, 9); p.stitch(s_-.0005, c.z, m)
    p.zip(np.where(g & (c.z < z1+.03), c.u, 9), c.z, g & (c.z < z1+.03), wide=.006)
    p.words(word, np.where(g, c.u-.075, 9), c.z-c.shoulder+(.045 if c.f else -.012), .021, ink, g, .18, back, .4); p.words(word, np.where(B(p), c.u, 9), c.z-c.shoulder+.03, .055, ink, B(p), .19, back, .32)
    if cheq is not None:
        z = low(p)+.09; p.cheq(np.where(T(p), c.u, 9), np.where(T(p), c.z-z, 9), 2, .02, cheq[0], cheq[1], T(p))
    e = neck(c); p.stitch(np.where(T(p), e-.006, 9), c.x+c.z, T(p)); p.stitch(np.where(T(p), e-.012, 9), c.x+c.z, T(p))
def police_vest(p): stab(p, 'POLICE', NAVY, (.95, .95, .95), ((.93, .94, .95), (.03, .07, .30)))
def guard_vest(p): stab(p, 'SECURITY', (.04, .04, .045), (.95, .95, .95))
def hivis_vest(p):
    c = p.c; hiviz(p, (low(p)+.14, low(p)+.29), sleeves=False); front_zip(p, low(p), c.shoulder+.06, teeth=(.2, .2, .2)); e = neck(c); m = p.line(np.where(F(p) & (c.z < c.shoulder), e, 9), .012); p.ink(m*p.on(T(p)), (.05, .05, .055)); p.ink(p.on(T(p))*p.edge(low(p)+.009-c.z), (.05, .05, .055))
def zip_top(p): # the black wicking top they all wear under the vest
    c = p.c; common(p); placket_z = c.shoulder-.06; front_zip(p, placket_z, 1.74, teeth=(.12, .12, .12))
    for q in (-1, 1): p.patch(np.where(T(p) & (c.z > c.shoulder+.02) & (c.x*q > 0), c.y-c.ym, 9), c.ax-.135, .045, .06, T(p), 0, None, .004)
    a = np.where(c.arm, c.ry, 9)
def police_top(p): c = p.c; zip_top(p); p.words('POLICE', np.where(c.arm & (c.x < 0), c.ry, 9), -(c.t-.06), .016, (.95, .95, .95), c.arm & (c.ru > 0), .18, NAVY, .4)
def medic_shirt(p):
    c = p.c; collar(p); common(p, 'hem', 'hem', yoke=True); front_zip(p, low(p), 1.72, teeth=(.1, .2, .14))
    for q in (-1, 1): p.patch(np.where(F(p), c.u*q-.09, 9), c.z-c.shoulder+.055, .105, .12, F(p), .04, None, .008); p.patch(np.where(T(p) & (c.z > c.shoulder+.02) & (c.x*q > 0), c.y-c.ym, 9), c.ax-.135, .05, .065, T(p), 0, None, .004)
    p.words('PARAMEDIC', np.where(B(p), c.u, 9), c.z-c.shoulder+.0, .046, (.95, .95, .95), B(p), .18, None, .3, .9); p.words('PARAMEDIC', np.where(F(p), c.u-.09, 9), c.z-c.shoulder-.022, .013, (.95, .95, .95), F(p), .18, GREEN, .5, .9)
def fire_coat(p): # turnout coat: heavy cloth, yellow and silver tape
    c = p.c; standing(p, teeth=(.7, .6, .3), wide=.007); common(p, 'hem', 'hem'); flap_front(p, low(p), 1.75, .06, 0); g = F(p)
    def two(d, along, w): m = p.on(w).astype(np.float32); p.shade(sat(1-np.maximum(np.abs(d)-.037, 0)/.004)*m, .85); p.ink(p.line(d, .075)*m, (.80, .90, .10)); p.tape(p.line(d, .034)*m); p.stitch(np.abs(d)-.0355, along, m, (.5, .55, .1))
    two(np.where(T(p), c.z-low(p)-.055, 9), c.x, T(p)); two(np.where(T(p), c.z-c.shoulder+.09, 9), c.x, T(p)); two(np.where(c.arm, c.tmax-c.t-.07, 9), c.ang*.05, c.arm); two(np.where(c.arm, c.t-.17, 9), c.ang*.05, c.arm)
    for q in (-1, 1): p.patch(np.where(g, c.u*q-.115, 9), c.z-low(p)-.19, .12, .13, g, .05, None, .008, None, 2.2)
    p.words('FIRE', np.where(B(p), c.u, 9), c.z-c.shoulder-.02, .062, (.92, .93, .94), B(p), .2, None); return dict(deep=1.2)
def fire_bottoms(p):
    c = p.c; z1, cr = pants(p, 'cargo'); z = c.lo[2]+.20; m = p.on().astype(np.float32); p.ink(p.line(c.z-z, .075)*m, (.80, .90, .10)); p.tape(p.line(c.z-z, .034)*m); p.stitch(np.abs(c.z-z)-.0355, c.la*c.rad, m, (.5, .55, .1)); p.patch(np.where(np.abs(c.la) < 1.25, c.la*c.rad, 9), c.z-cr+.10, .145, .18, None, .055, None, .009, None, 2.0); k = np.where(np.abs(c.la+np.pi/2) < 1.1, (c.la+np.pi/2)*c.rad, 9); p.patch(k, c.z-z1+.62, .18, .26, None, 0, None, .02, None, 1.4)
def post_polo(p): c = p.c; polo(p); m = p.on()*p.edge(c.z-c.shoulder-.055); p.ink(m, (.10, .12, .24)); p.words('POST', np.where(F(p), c.u-.085, 9), c.z-c.shoulder+.012, .022, (.97, .85, .2), F(p), .2); p.words('POST', np.where(B(p), c.u, 9), c.z-c.shoulder+.02, .06, (.97, .85, .2), B(p), .2)
def post_coat(p):
    c = p.c; p.ink(c.col*.97, (.10, .12, .24)); standing(p); common(p, 'tab', 'cord'); m = p.on(T(p))*p.edge(c.z-c.shoulder+.02); p.ink(m*.97, (.10, .12, .24)); m = p.on(c.arm & (c.t < .09)); p.ink(m*.97, (.10, .12, .24)); front_zip(p, low(p), 1.77); pockets(p, z=low(p)+.15)
    p.band(np.where(T(p), c.z-c.shoulder+.035, 9), .025, c.x, T(p)); p.band(np.where(c.arm, c.t-.105, 9), .025, c.ang*.05, c.arm); p.words('POST', np.where(B(p), c.u, 9), c.z-c.shoulder-.035, .055, (.97, .85, .2), B(p), .2); p.words('POST', np.where(F(p), c.u-.095, 9), c.z-c.shoulder-.02, .02, (.97, .85, .2), F(p), .2)
def courier_coat(p):
    c = p.c; standing(p); common(p, 'tab', 'cord'); front_zip(p, low(p), 1.77); pockets(p, z=low(p)+.15); k = c.shoulder-.10+c.ax*.45; p.band(np.where(T(p), c.z-k, 9), .025, c.x, T(p)); p.band(np.where(c.arm, c.t-.20, 9), .03, c.ang*.05, c.arm); p.words('COURIER', np.where(B(p), c.u, 9), c.z-c.shoulder-.03, .045, WHITE, B(p), .19); return dict(deep=1.3)
def courier_polo(p): c = p.c; polo(p); m = p.on(T(p) & (c.ax > .10) & (c.z < c.shoulder-.06))*p.edge(.045-np.abs(c.y-c.ym)); p.ink(m, (.08, .08, .09)); p.words('DELIVERIES', np.where(B(p), c.u, 9), c.z-c.shoulder+.0, .042, WHITE, B(p), .18, None, .3, .9)
def bus_shirt(p): c = p.c; shirt(p); [p.patch(np.where(T(p) & (c.z > c.shoulder+.02) & (c.x*q > 0), c.y-c.ym, 9), c.ax-.135, .05, .065, T(p), 0, None, .004) for q in (-1, 1)]; tie(p)
def tie(p, rgb=(.05, .06, .12)): c = p.c; z1 = c.shoulder+.165; z1 = c.shoulder+.150; dn = z1-c.z; L = z1-low(p)-.10; w = np.where(F(p) & (dn > 0) & (dn < L), np.where(dn < .034, .0185-.006*dn/.034, np.minimum(.0105+.024*sat((dn-.034)/.30), np.maximum(L-dn, 0)*.95)), -1); m = p.edge(w-np.abs(c.u)); p.shade(sat(1-np.abs(np.abs(c.u)-w)/.005)*(w > 0), .8); p.ink(m*p.on(F(p)), rgb); p.raise_(m*p.on(F(p)), 1.6); p.raise_(m*p.on(F(p) & (dn < .034)), 1.8); st = np.sin((c.z+c.u*.9)*2*np.pi/.03) > .75; p.ink(m*p.on(F(p))*st, (.30, .12, .14))

# Only for the quick look: what each is usually dyed.
DYE = dict(tracksuit='1d3a7a', bomber='3c4028', harrington='8f7a55', puffer='1c1c20', gilet='26354a', leather='2a201c', denim='40618c', coat='4a4038', windbreaker='2f8f8a', hivis='c8e020', police_coat='c8e020', medic_coat='c8e020', warden_coat='22242a', council_coat='f06a10', fire_coat='b8955a', post_coat='c01c1c', courier_coat='5a3a86', shirt='a9c4e0', jumper='7a2430', quarter_zip='4a5a50',
 hoodie='6f7278', tshirt='e0dcd4', polo='1f4a38', football='b01c24', police_top='17181c', medic_shirt='1d5a3a', post_polo='c01c1c', courier_polo='5a3a86', bus_shirt='c9d6e6', police_vest='1a1b20', guard_vest='1a1b1e', hivis_vest='f06a10', jeans='34507c', chinos='a88d62', cargos='4b4a38', workbottoms='22252e', fire_bottoms='b8955a', trackies='20242c', joggers='85888e', leggings='202228', shorts='1b2a52', cargo_shorts='6d6650', denim_shorts='4a6c9a')

GARMENTS = [
 ('tracksuit', 'shell', CUTS['low'], tracksuit), ('bomber', 'nylon', CUTS['low'], bomber), ('harrington', 'twill', CUTS['low'], harrington), ('puffer', 'nylon', CUTS['tall'], puffer), ('gilet', 'nylon', CUTS['low'], gilet), ('leather', 'leather', CUTS['collar'], leather), ('denim', 'denim', CUTS['collar'], denim), ('coat', 'wool', CUTS['collar'], coat), ('windbreaker', 'shell', CUTS['low'], windbreaker),
 ('hivis', 'shell', CUTS['tall'], hivis), ('police_coat', 'shell', CUTS['tall'], police_coat), ('medic_coat', 'shell', CUTS['tall'], medic_coat), ('warden_coat', 'shell', CUTS['tall'], warden_coat), ('council_coat', 'shell', CUTS['tall'], council_coat), ('fire_coat', 'twill', CUTS['tall'], fire_coat), ('post_coat', 'shell', CUTS['tall'], post_coat), ('courier_coat', 'shell', CUTS['tall'], courier_coat), ('shirt', 'jersey', CUTS['collar'], shirt),
 ('jumper', 'wool', CUTS['crew'], jumper), ('quarter_zip', 'fleece', CUTS['low'], quarter_zip),
 ('hoodie', 'fleece', CUTS['hood'], hoodie), ('tshirt', 'jersey', TS, tshirt), ('polo', 'pique', CUTS['short'], polo), ('football', 'pique', TS, football), ('police_top', 'pique', TS, police_top), ('medic_shirt', 'twill', CUTS['short'], medic_shirt), ('post_polo', 'pique', CUTS['short'], post_polo), ('courier_polo', 'pique', CUTS['short'], courier_polo), ('bus_shirt', 'jersey', CUTS['short'], bus_shirt),
 ('police_vest', 'nylon', CUTS['armour'], police_vest), ('guard_vest', 'nylon', CUTS['armour'], guard_vest), ('hivis_vest', 'shell', CUTS['tabard'], hivis_vest),
 ('jeans', 'denim', ['hg_cut_jeans', 'hg_cut_jeans_f'], jeans), ('chinos', 'twill', ['hg_cut_chinos', 'hg_cut_chinos_f'], chinos), ('cargos', 'twill', ['hg_cut_open', 'hg_joggers_f'], cargos), ('workbottoms', 'twill', ['hg_cut_open', 'hg_joggers_f'], workbottoms), ('fire_bottoms', 'twill', ['hg_cut_open', 'hg_joggers_f'], fire_bottoms),
 ('trackies', 'shell', ['hg_trackies', 'hg_joggers_f'], trackies), ('joggers', 'fleece', ['hg_joggers', 'hg_joggers_f'], joggers), ('leggings', 'jersey', ['hg_leggings'], leggings),
 ('shorts', 'nylon', ['hg_shorts', 'hg_shorts_f'], shorts), ('cargo_shorts', 'twill', ['hg_shorts', 'hg_shorts_f'], cargo_shorts), ('denim_shorts', 'denim', ['hg_shorts', 'hg_shorts_f'], denim_shorts),
]
