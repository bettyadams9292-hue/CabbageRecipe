"""The colours each breed comes in, painted hair by hair. s is coat.Skin: where every texel is on the dog, the hairs and locks there.
own is the colour the body came with, softened; base the same as it came."""
import numpy as np
from functools import partial
F = np.float32
def C(*a): return np.array(a, F)
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return (t * t * (3 - 2 * t)).astype(F)
DARK, NOSE, GUM, WHITE, TAN = C(.085, .076, .074), C(.075, .070, .072), C(.46, .235, .235), C(.83, .81, .78), C(.50, .285, .150)

class Paint:
    def __init__(self, s, c):
        self.s = s; p = s.pos; k = s.k; self.c = np.broadcast_to(np.asarray(c, F), p.shape).copy(); self.x, self.y, self.z = np.abs(p[:, 0]) / k, p[:, 1] / k, p[:, 2] / k
        from coat import Noise
        n = Noise(7); q = p / k; self.big, self.mid, self.fine = n(q, 13) - .5, n(q, 38) - .5, n(q, 150) - .5; self.noise = n; self.q = q; self.up = s.n[:, 2]; self.edge = .030 * self.big + .016 * self.mid + .010 * (s.lock - .5) + .006 * (s.hair - .5)
        B = s.B; j = lambda n: B[n][0] / k; self.hd, self.wi, self.ch, self.pe, self.el, self.wr, self.hk = j('head'), j('scapula_L'), j('chest'), j('pelvis'), j('forearm_L'), j('pastern_L'), j('hock_L')
        self.head = np.clip(s.w['head'] + s.w['jaw'], 0, 1); self.nosey = s.nose / k; self.belly = float(self.el[2])
    def lay(self, a, to): a = np.clip(a, 0, 1)[:, None]; self.c = self.c * (1 - a) + np.asarray(to, F) * a; return self
    def short(self, a=1):
        """What a one-coloured short coat really does: deeper down the spine and on the tail, creamy under the belly, inside the legs, on the
        throat and the backs of the thighs, and smoky round the muzzle."""
        s = self.s; n = s.n; w, e, b = float(self.wi[2]), self.belly, 1 - self.head; soft = .5 * self.edge; col = self.c; m = np.mean(np.median(col[::101], 0))
        deep = ss(w * .80, w * 1.02, self.z + soft) * ss(.25, .95, n[:, 2]) * b; self.c = self.c * (1 - .30 * a * deep)[:, None] * (1 - .16 * a * s.w['tail'] * ss(-.2, .7, n[:, 2]))[:, None]
        cream = col * .62 + C(.33, .285, .23) * (.45 + .9 * min(m, .6)); inside = ss(.25, .8, -n[:, 0] * np.sign(s.pos[:, 0])) * ss(e * 1.25, e * .9, self.z); under = ss(-.25, -.85, n[:, 2]) * ss(e * 1.7, e * 1.2, self.z) * ss(e * .55, e * .8, self.z)
        rear = ss(.35, .85, n[:, 1]) * ss(float(self.pe[1]) - .02, float(self.pe[1]) + .05, self.y) * ss(float(self.pe[2]) * 1.02, float(self.pe[2]) * .80, self.z) * ss(float(self.hk[2]) * .9, float(self.hk[2]) * 1.5, self.z)
        throat = ss(-.1, -.8, n[:, 2]) * ss(w * .95, w * 1.1, self.z) * ss(self.nosey[1] + .10, self.nosey[1] + .16, self.y)
        self.lay(np.clip(np.maximum.reduce([.75 * inside, .85 * under, .60 * rear, .35 * throat]) + soft * 2, 0, 1) * np.maximum.reduce([inside, under, rear, throat]) ** .5 * .62 * a, cream)
        y0 = float(self.nosey[1]); smoke = ss(y0 + .085, y0 + .030, self.y + self.edge * .6) * self.head; self.lay(smoke * .34 * a, self.c * .42 + .02)
        return self
    def under(self, a=.16):
        """Paler below, deeper along the back, and never quite even."""
        w, e = float(self.wi[2]), self.belly; self.c = self.c * (1 + a * (ss(w * .92, e * .95, self.z) - .4) + .05 * self.big + .07 * self.fine)[:, None]; return self
    def tips(self, amount, dark=C(.075, .062, .055)):
        """Dark-tipped hairs over the back and sides."""
        s = self.s; w = float(self.wi[2]); return self.lay(ss(w * .72, w * 1.0, self.z + .03 * self.big) * (1 - self.head) * amount * ss(.42, .82, .62 * s.hair + .42 * s.lock + .06 * self.mid), dark)
    def stripes(self, amount, col, dark=None):
        """Brindle: thin, broken, uneven streaks of darker hair down the ribs. The streaks are hairs, never solid bars."""
        s = self.s; n = self.noise; q = self.q + np.stack([0 * self.x, .016 * self.big + .007 * self.mid, 0 * self.x], 1)
        streak = (n(q * C(.6, 1, .20), 150) - .5) * 1.5 + (n(q * C(.7, 1, .26) + .37, 260) - .5) * 1.2 + .45 * self.big; mix = 1.15 * (s.hair - .5) + .55 * (s.lock - .5)
        k = ss(-.75, .85, streak + mix) * (.75 + .5 * self.mid); return self.lay(k * amount * (1 - .35 * self.head), col * .36 + C(.020, .017, .015))
    def chest(self, a=1, wide=.058):
        t = float(self.ch[2]); return self.lay(ss(wide, wide * .55, self.x + self.edge) * ss(self.ch[1] - .015, self.ch[1] - .055, self.y + self.edge) * ss(self.belly * .75, self.belly * .92, self.z) * ss(t * 1.13, t * 1.03, self.z + self.edge) * ss(.3, -.2, self.s.n[:, 1]) * a, WHITE)
    def toes(self, a=1, h=1.0): return self.lay(ss(float(self.wr[2]) * 1.0 * h, float(self.wr[2]) * .72 * h, self.z + self.edge) * a, WHITE)
    def blaze(self, a=1, wide=.016):
        y0, y1 = float(self.nosey[1]), float(self.hd[1]); return self.lay(ss(wide, wide * .55, self.x + self.edge * .35 - .012 * ss(y0 + .07, y0 + .02, self.y)) * ss(y1 + .03, y1 - .01, self.y) * ss(float(self.nosey[2]) - .035, float(self.nosey[2]) - .012, self.z) * self.head * a, WHITE)
    def mask(self, a=1, back=.10):
        y0 = float(self.nosey[1]); self.lay(ss(y0 + back + .02, y0 + back * .62, self.y + self.edge * .7) * self.head * a, C(.080, .068, .062)); self.lay(ss(.030, .017, self.s.eye / self.s.k + self.edge * .2) * .75 * a, C(.085, .072, .066)); return self.lay(self.s.w['ear'] * .8 * a, C(.085, .072, .068))
    def done(self, contrast=.42, gum=GUM, nose=NOSE, ears=C(.40, .270, .245), lips=DARK, rim=(.0150, .0120, .85)):
        s = self.s; L = self.c.mean(1); big = np.clip(s.len / 14, .2, 1); contrast *= .58 + .42 * float(ss(3.5, 9, np.array(np.median(s.len))));  shade = 1 + contrast * ((s.hair - .52) * (.95 + .25 * big) + (s.lock - .52) * (.30 + .75 * big)) * s.furry
        self.c = self.c * np.clip(shade, .35, 1.6)[:, None]; glint = (ss(.72, 1, s.hair) * .030 * s.furry)[:, None]; self.c += glint * C(1, .93, .84)                     # the odd hair catching the light
        self.lay(s.inner * .62 * (1 - .5 * s.hair), ears * (.55 + .7 * min(1, float(np.median(L)) * 2)))
        self.lay(s.gob, gum * (1 + .22 * self.fine[:, None])); self.lay(s.lip * .85, lips); self.lay(s.leather, nose * (1 + .35 * self.fine[:, None]) * s.nostril[:, None]); self.lay(s.pads * .9, C(.10, .088, .086)); self.lay(ss(rim[0], rim[1], s.eye / s.k) * rim[2], C(.060, .050, .046))
        return np.clip(self.c, .012, .95)

def even(own, on, to, keep=.35):
    """The body's own light and shade, on another colour."""
    L = own @ C(.3, .59, .11); m = np.maximum(np.median(L[on]), .02); return np.asarray(to, F) * np.clip(1 + (L / m - 1) * keep, .6, 1.5)[:, None]

def bull(col, s, own, base, white=1, stripes=0, blaze=0, toes=0, collar=0, belly=0, gum=GUM, nose=NOSE):
    L = own @ C(.3, .59, .11); red = own[:, 0] - own[:, 1:].mean(1); w = ss(.40, .62, L) * ss(.12, .05, red); body = (L < .40) & (red < .06)
    P = Paint(s, even(own, body, col, .30)); P.under(.10 if np.mean(col) < .2 else .16)
    if np.mean(col) > .12: P.short(.85)
    if stripes: P.stripes(stripes, np.asarray(col, F))
    if belly: P.lay(ss(P.belly * 1.25, P.belly * .95, P.z) * ss(P.el[1] - .01, P.el[1] + .06, P.y) * belly, C(.74, .64, .54))
    w = s.blur(w, max(2, round(.005 / s.texel))); P.lay(ss(.22, .80, w + .28 * (s.hair - .5) + .2 * (s.lock - .5) + 2.5 * P.edge) * white, WHITE * (1 + .10 * P.fine[:, None]))
    if toes: P.toes(toes)
    if collar: P.lay(ss(.030, .016, np.abs(P.y - (P.wi[1] + P.hd[1]) * .5 - .015 - (P.z - P.wi[2]) * -.35) + P.edge) * collar * ss(.35, .05, P.head + s.w['ear']), WHITE)
    if blaze: P.blaze(blaze)
    return P.done(gum=gum, nose=nose, lips=DARK if np.mean(col) < .5 else C(.16, .11, .10), rim=(.0136, .0112, .72))

def corso(col, s, own, base, stripes=0, mask=0, chest=0, belly=0):
    P = Paint(s, even(own, np.ones(len(own), bool), col, .14)); P.under(.08 if np.mean(col) < .2 else .16)
    if np.mean(col) > .12: P.short(.8)
    if stripes: P.stripes(stripes, np.asarray(col, F))
    if belly: P.lay(ss(P.belly * 1.25, P.belly * .95, P.z) * belly, C(.74, .64, .52))
    if mask: P.mask(mask, .125)
    if chest: P.chest(chest, .030)
    return P.done()

def rottweiler(s, own, base):
    L = own @ C(.3, .59, .11); red = own[:, 0] - own[:, 2]; t = ss(.14, .26, red + .5 * 0); P = Paint(s, C(.088, .080, .078)); P.under(.06); t = s.blur(t, max(3, round(.004 / s.texel))); P.lay(ss(.02, .55, t + 1.5 * (s.hair - .5) * .25 + P.edge) * .7, C(.20, .115, .065)); return P.lay(ss(.22, .92, t + .30 * (s.hair - .5) + .25 * (s.lock - .5) + 1.5 * P.edge), TAN * (1 + .5 * (L / max(1e-3, float(np.median(L[t > .8]))) - 1))[:, None] * (1 + .25 * P.big)[:, None]).done()

def malinois(col, tips, s, own, base):
    L = own @ C(.3, .59, .11); red = own[:, 0] - own[:, 2]; fawn = ss(.06, .20, red) * ss(.10, .30, L); pale = ss(.62, .80, L); P = Paint(s, even(s.blur(own, max(4, round(.022 / s.texel))) * .6 + own * .4, fawn > .9, col, .14)); P.under(.12); P.short(.7); P.lay(pale * .7, np.asarray(col, F) * .45 + C(.42, .36, .29)); P.tips(tips)
    y0 = float(P.nosey[1]); r = max(3, round(.006 / s.texel)); dark = s.blur((1 - fawn) * ss(.5, .9, P.head) * ss(y0 + .175, y0 + .115, P.y + .5 * P.edge), r); P.lay(ss(.12, .95, dark + .35 * (s.hair - .5) + .3 * (s.lock - .5) + 1.5 * P.edge), C(.085, .072, .066)); P.lay(ss(.3, .9, s.w['ear']) * .92, C(.085, .072, .066)); P.lay(ss(.45, .95, s.w['tail']) * ss(P.pe[2] * .75, P.pe[2] * .50, P.z) * .75, C(.085, .070, .062)); return P.done(.50)

def shepherd(kind, s, own, base):
    rgb = base; L = rgb @ C(.3, .59, .11); mx, mn = rgb.max(1), rgb.min(1); sat = (mx - mn) / (mx + 1e-4); tan = ss(.30, .55, sat) * ss(.12, .30, L); g = L[:, None]; t = tan[:, None]
    if kind == 'black': c = np.concatenate([g * .94, g * .97, g * 1.03], 1) ** 1.05 * .40 * (1 - .32 * t) + .012
    elif kind == 'dark_red': c = rgb * (1 - t) + rgb * C(.88, .74, .60) * t
    elif kind == 'sable': sad = ((1 - ss(.10, .30, L)) * (1 - tan))[:, None]; grey = np.concatenate([g * 1.06, g * .97, g * .86], 1); c = (rgb * .45 + grey * .55) * (1 - sad) + (rgb * 1.55 + C(.045, .038, .028)) * sad
    else: c = rgb
    # stray black specks on its pale buttocks go the colour of the hair round them
    k = s.k; pe = s.B['pelvis'][0]; light = np.maximum(tan, ss(.28, .45, L)); lt = light[:, None]; back = ss(pe[1] - .01 * k, pe[1] + .04 * k, s.pos[:, 1]) * ss(pe[2] * 1.02, pe[2] * .92, s.pos[:, 2]) * (1 - ss(.3, .7, s.w['tail'])); r = max(4, round(.014 / s.texel)); pale = ss(.40, .62, s.blur(light, r)); near = s.blur(c * lt, r) / np.maximum(s.blur(light, r), .05)[:, None]; lm = near @ C(.3, .59, .11)
    fix = back * pale * ss(.86, .62, c @ C(.3, .59, .11) / np.maximum(lm, .02)); c = c * (1 - fix[:, None]) + near * fix[:, None]
    P = Paint(s, c)
    if kind == 'sable': P.tips(.8)
    s.leather = s.leather * .5; return P.done(.46)

B = lambda *c, **k: partial(bull, C(*c), **k)
COLOURS = {
    'pit_bull': dict(blue=B(.330, .352, .388), red=B(.415, .262, .172, blaze=.6, toes=.5), brindle=B(.350, .250, .165, stripes=.80, white=.9), black_white=B(.085, .080, .082, toes=1, blaze=1)),
    'xl_bully': dict(grey_white=B(.390, .402, .430, toes=1, blaze=.95), fawn=B(.660, .480, .310, belly=.4, blaze=.3), black=B(.088, .083, .085, white=.9), chocolate=B(.290, .175, .115, white=.8, nose=C(.20, .125, .10))),
    'staffie': dict(blue=B(.350, .372, .408, white=.8), brindle=B(.300, .205, .135, stripes=.85, white=.5), red=B(.400, .245, .160, white=.7), black=B(.085, .080, .082, white=.8, toes=.5)),
    'cane_corso': dict(black=partial(corso, C(.092, .086, .086)), grey=partial(corso, C(.330, .338, .355), chest=.4), fawn=partial(corso, C(.650, .490, .325), mask=.95, belly=.3), brindle=partial(corso, C(.335, .240, .160), stripes=.80, mask=.75)),
    'rottweiler': dict(black_tan=rottweiler),
    'malinois': dict(fawn=partial(malinois, C(.640, .440, .255), .60), mahogany=partial(malinois, C(.420, .262, .160), .80)),
    'german_shepherd': {n: partial(shepherd, n) for n in ('black_tan', 'sable', 'black', 'dark_red')},
}
