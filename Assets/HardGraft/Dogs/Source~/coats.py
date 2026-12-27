"""The colours each breed comes in, painted hair by hair. s is coat.Skin: where every texel is on the dog, the hairs and locks there.
own is the colour the body came with, softened; base the same as it came."""
import numpy as np
from functools import partial
F = np.float32
def C(*a): return np.array(a, F)
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return (t * t * (3 - 2 * t)).astype(F)
DARK, NOSE, GUM, WHITE, TAN = C(.085, .076, .074), C(.075, .070, .072), C(.46, .235, .235), C(.83, .81, .78), C(.430, .222, .108)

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
    def done(self, contrast=.42, gum=GUM, nose=NOSE, ears=C(.40, .270, .245), lips=DARK, rim=1):
        s = self.s; g = s.furry[:, None]
        # no two hairs quite alike: broad drifts of tone, tufts that part and show the paler down below, odd dark and pale hairs, grease and shadow in the folds
        drift = .11 * self.big + .10 * self.mid + .16 * (s.clump - .5); self.c = self.c * (1 + (drift * C(1.0, .94, .84)[:, None]).T * g)
        m = self.c.mean(1, keepdims=True); down = ss(.30, .06, s.lock) * ss(2.5, 9, s.len); self.c = self.c * (1 - .45 * down[:, None]) + (m * .75 + C(.13, .118, .10)) * .45 * down[:, None]
        dk, lt = ss(.16, .02, s.odd)[:, None] * g, ss(.86, .99, s.odd)[:, None] * g; self.c = self.c * (1 - .30 * dk) + (self.c * .55 + C(.075, .068, .058)) * lt * .26
        h = (np.clip(s.hollow, 0, 1) * (1 - .7 * ss(.50, .72, m[:, 0])))[:, None]; self.c = self.c * (1 - .34 * h) * (1 + .10 * np.clip(-s.hollow, 0, 1))[:, None]
        pale = ss(.10, .35, m[:, 0]); self.lay(s.dots * .75 * pale, C(.09, .075, .068)); self.lay(ss(.0085, .0015, s.lid / s.k) * .50 * pale, self.c * .42 + .012); self.lay(ss(.0100, .0020, s.lipd / s.k) * .45 * pale, self.c * .5 + .015)
        L = self.c.mean(1); big = np.clip(s.len / 14, .2, 1); contrast *= .58 + .42 * float(ss(3.5, 9, np.array(np.median(s.len))));  shade = 1 + contrast * ((s.hair - .52) * (.95 + .25 * big) + (s.lock - .52) * (.30 + .75 * big)) * s.furry
        self.c = self.c * np.clip(shade, .35, 1.6)[:, None]; glint = (ss(.72, 1, s.hair) * .030 * s.furry)[:, None]; self.c += glint * C(1, .93, .84)                     # the odd hair catching the light
        self.lay(s.inner * .62 * (1 - .5 * s.hair), ears * (.55 + .7 * min(1, float(np.median(L)) * 2)))
        self.lay(s.gob, gum * (1 + .22 * self.fine[:, None])); self.lay(np.clip(s.low + .5 * s.low * (1 - s.low) * (self.fine + self.mid), 0, 1) * .86, lips * (1.15 + .5 * self.fine[:, None])); self.lay(s.lip * .92, lips * .72 * (1 + .5 * self.fine[:, None])); self.lay(s.leather, nose * (1 + .35 * self.fine[:, None]) * s.nostril[:, None]); self.lay(s.pads * .9, C(.10, .088, .086)); self.lay(s.philtrum * .55, C(.07, .058, .054)); self.lay(s.rim * .94 * rim, C(.055, .046, .043))
        return np.clip(self.c, .012, .95)

def even(own, on, to, keep=.35):
    """The body's own light and shade, on another colour."""
    L = own @ C(.3, .59, .11); m = np.maximum(np.median(L[on]), .02); return np.asarray(to, F) * np.clip(1 + (L / m - 1) * keep, .6, 1.5)[:, None]

def bull(col, s, own, base, stripes=0, chest=0, wide=.05, blaze=0, stripe=.016, toes=0, collar=0, belly=0, chin=0, nose=NOSE):
    """The bull breeds: one colour with white where they get it (chest, toes, a blaze, the chin), each with a ragged, unmatched edge."""
    P = Paint(s, even(own, np.ones(len(own), bool), col, .12)); P.under(.10 if np.mean(col) < .2 else .16); P.edge = P.edge * 1.5 + .010 * np.sign(s.pos[:, 0]) * P.big * 2
    if np.mean(col) > .12: P.short(.85)
    if stripes: P.stripes(stripes, np.asarray(col, F))
    if belly: P.lay(ss(P.belly * 1.25, P.belly * .95, P.z) * ss(P.el[1] - .01, P.el[1] + .06, P.y) * belly, C(.74, .64, .54))
    if chest: P.chest(chest, wide)
    if chin: P.lay(ss(.4, .8, s.w['jaw']) * ss(float(P.nosey[1]) + .075, float(P.nosey[1]) + .045, P.y + P.edge) * chin, WHITE)
    if toes: P.toes(toes)
    if collar: P.lay(ss(.030, .016, np.abs(P.y - (P.wi[1] + P.hd[1]) * .5 - .015 - (P.z - P.wi[2]) * -.35) + P.edge) * collar * ss(.35, .05, P.head + s.w['ear']), WHITE)
    if blaze: P.blaze(blaze, stripe)
    return P.done(nose=nose)

def corso(col, s, own, base, stripes=0, mask=0, chest=0, belly=0):
    P = Paint(s, even(own, np.ones(len(own), bool), col, .14)); P.under(.08 if np.mean(col) < .2 else .16)
    if np.mean(col) > .12: P.short(.8)
    if stripes: P.stripes(stripes, np.asarray(col, F))
    if belly: P.lay(ss(P.belly * 1.25, P.belly * .95, P.z) * belly, C(.74, .64, .52))
    if mask: P.mask(mask, .125)
    if chest: P.chest(chest, .030)
    return P.done()

def rottweiler(s, own, base):
    L = own @ C(.3, .59, .11); red = own[:, 0] - own[:, 2]; t = ss(.14, .26, red + .5 * 0); P = Paint(s, C(.088, .080, .078)); P.under(.06); t = s.blur(t, max(3, round(.004 / s.texel)))
    # its skin picture cuts the black off square half way down each foreleg: there it's the leg that says, with a ragged edge, lower on the outside
    top = float(P.wr[2]) + .66 * float(P.el[2] - P.wr[2]); fore = ss(.03, -.03, P.y - float(P.el[1] + P.hk[1]) / 2); outer = np.clip(s.n[:, 0] * np.sign(s.pos[:, 0]), -1, 1); t = np.maximum(t, fore * ss(top + .045, top - .045, P.z + .040 * outer + 2.4 * P.edge)); P.lay(ss(.02, .50, t + 1.5 * (s.hair - .5) * .25 + P.edge) * .8, C(.20, .115, .065)); return P.lay(ss(.22, .92, t + .30 * (s.hair - .5) + .25 * (s.lock - .5) + 1.5 * P.edge), TAN * (1 + .5 * (L / max(1e-3, float(np.median(L[t > .8]))) - 1))[:, None] * (1 + .25 * P.big)[:, None]).done()

def malinois(col, tips, s, own, base):
    s.hollow = np.where(s.hollow > 0, s.hollow * .35, s.hollow)       # its chest is deeply cut: at full strength two smudges either side of the breastbone
    L = own @ C(.3, .59, .11); red = own[:, 0] - own[:, 2]; fawn = ss(.06, .20, red) * ss(.10, .30, L); pale = ss(.62, .80, L); P = Paint(s, even(s.blur(own, max(4, round(.022 / s.texel))) * .6 + own * .4, fawn > .9, col, .14)); P.under(.12); P.short(.7); P.lay(pale * .7, np.asarray(col, F) * .45 + C(.42, .36, .29)); P.tips(tips)
    brow = float(np.mean([e[2] for e in s.info['eyes']])) / s.k; y0 = float(P.nosey[1]); r = max(3, round(.006 / s.texel)); dark = s.blur((1 - fawn) * ss(.5, .9, P.head) * ss(y0 + .175, y0 + .115, P.y + .5 * P.edge) * ss(brow + .058, brow - .004, P.z + 1.1 * P.edge + .010 * P.big + .012 * ss(.030, .008, np.abs(s.pos[:, 0] / s.k))), r); P.lay(ss(.12, .95, dark + .35 * (s.hair - .5) + .3 * (s.lock - .5) + 1.5 * P.edge), C(.085, .072, .066)); P.lay(ss(.3, .9, s.w['ear']) * .92, C(.085, .072, .066)); P.lay(ss(.45, .95, s.w['tail']) * ss(P.pe[2] * .75, P.pe[2] * .50, P.z) * .75, C(.085, .070, .062)); return P.done(.50)

def shepherd(kind, s, own, base):
    rgb = base; L = rgb @ C(.3, .59, .11); mx, mn = rgb.max(1), rgb.min(1); sat = (mx - mn) / (mx + 1e-4); tan = ss(.30, .55, sat) * ss(.12, .30, L); g = L[:, None]; t = tan[:, None]
    if kind == 'black': c = np.concatenate([g * .94, g * .97, g * 1.03], 1) ** 1.05 * .40 * (1 - .32 * t) + .012
    elif kind == 'dark_red': c = rgb * (1 - t) + rgb * C(.88, .74, .60) * t
    elif kind == 'sable': sad = ((1 - ss(.10, .30, L)) * (1 - tan))[:, None]; grey = np.concatenate([g * 1.06, g * .97, g * .86], 1); c = (rgb * .45 + grey * .55) * (1 - sad) + (rgb * 1.55 + C(.045, .038, .028)) * sad
    else: c = rgb
    # stray black specks on its pale buttocks go the colour of the hair round them
    k = s.k; pe = s.B['pelvis'][0]; light = np.maximum(tan, ss(.28, .45, L)); lt = light[:, None]; back = ss(pe[1] - .01 * k, pe[1] + .04 * k, s.pos[:, 1]) * ss(pe[2] * 1.02, pe[2] * .92, s.pos[:, 2]) * (1 - ss(.3, .7, s.w['tail'])); r = max(4, round(.014 / s.texel)); pale = ss(.40, .62, s.blur(light, r)); near = s.blur(c * lt, r) / np.maximum(s.blur(light, r), .05)[:, None]; lm = near @ C(.3, .59, .11)
    fix = back * pale * ss(.86, .62, c @ C(.3, .59, .11) / np.maximum(lm, .02)); c = c * (1 - fix[:, None]) + near * fix[:, None]
    if kind != 'black':                                 # its photo had the hollow by the eye nearly black: let the hair's own colour through
        r2 = max(4, round(.016 / s.texel)); near = s.blur(c * lt, r2) / np.maximum(s.blur(light, r2), .06)[:, None]; e = (ss(.052 * k, .030 * k, s.eye) * ss(.0105 * k, .0165 * k, s.eye) * np.clip(s.w['head'], 0, 1) * ss(.30, .10, c @ C(.3, .59, .11)) * .42)[:, None]; c = c * (1 - e) + near * (.55 + .5 * s.hair[:, None]) * e
    nm = ss(.02, .30, s.leather)[:, None]; c = c * (1 - nm) + np.minimum(g, .15) * C(1, .95, .97) * nm      # its nose is its own photo, less a tan fleck on top of it
    P = Paint(s, c)
    if kind == 'sable': P.tips(.8)
    whole = s.leather; s.leather = whole * .5; out = P.done(.46); s.leather = whole; return out      # put back, or each coat after the first has less nose

B = lambda *c, **k: partial(bull, C(*c), **k)
COLOURS = {
    'pit_bull': dict(blue=B(.300, .322, .356, chest=.95, wide=.040, toes=.6), red=B(.500, .300, .165, chest=.95, wide=.046, blaze=.75, stripe=.011, toes=.8, chin=.8, nose=C(.26, .150, .125)), brindle=B(.330, .232, .150, stripes=.80, chest=.9, wide=.034), black_white=B(.078, .073, .074, chest=1, wide=.070, toes=1, blaze=1, stripe=.018, chin=1, collar=.9)),
    'xl_bully': dict(grey_white=B(.345, .362, .392, chest=1, wide=.080, toes=1, blaze=.95, chin=1), fawn=B(.600, .425, .265, belly=.4, chest=.95, wide=.050, blaze=.5, stripe=.010, toes=.7), black=B(.080, .075, .077, chest=.95, wide=.055, toes=.7), chocolate=B(.250, .150, .100, chest=.9, wide=.045, nose=C(.20, .125, .10))),
    'staffie': dict(blue=B(.315, .335, .368, chest=.95, wide=.050), brindle=B(.275, .188, .122, stripes=.85, chest=.9, wide=.036), red=B(.455, .245, .130, chest=.95, wide=.050, toes=.6), black=B(.078, .073, .075, chest=.95, wide=.046, toes=.5)),
    'cane_corso': dict(black=partial(corso, C(.092, .086, .086)), grey=partial(corso, C(.330, .338, .355), chest=.4), fawn=partial(corso, C(.650, .490, .325), mask=.95, belly=.3), brindle=partial(corso, C(.335, .240, .160), stripes=.80, mask=.75)),
    'rottweiler': dict(black_tan=rottweiler),
    'malinois': dict(fawn=partial(malinois, C(.640, .440, .255), .60), mahogany=partial(malinois, C(.420, .262, .160), .80)),
    'german_shepherd': {n: partial(shepherd, n) for n in ('black_tan', 'sable', 'black', 'dark_red')},
}
