"""What's printed: the hoardings, the sales boards and the site's safety signs, each laid out as a sign maker would and not as words on a colour. Everything is drawn at twice its size and brought down.
Belter Homes' own hand: deep green, cream and a coral sun; Montserrat for saying it, a serif italic for meaning it; the picture is of their own houses (belter_art.py)."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance, ImageChops
import math, os, random, numpy as np
G = '/usr/share/fonts/truetype/google-fonts/ofl/'; K = 2; W, H = 2048, 4096
def mont(w):
    p = f'/tmp/mont{w}.ttf'
    if not os.path.exists(p): from fontTools.ttLib import TTFont; from fontTools.varLib import instancer; f = TTFont(G + 'montserrat/Montserrat[wght].ttf'); instancer.instantiateVariableFont(f, {'wght': w}, inplace=True); f.save(p)
    return p
SERIF = G + 'dmserifdisplay/DMSerifDisplay-Italic.ttf'; SERIF = SERIF if os.path.exists(SERIF) else G + 'bitter/Bitter-Italic[wght].ttf'; ANT = G + 'anton/Anton-Regular.ttf'
for g in ('gelasio', 'crimsontext', 'cardo'):
    c = [f for f in os.listdir(G + g) if 'Italic' in f and 'Semi' not in f and 'Medium' not in f]
    if c and 'bitter' in SERIF: SERIF = G + g + '/' + ([f for f in c if 'Bold' in f] or c)[0]
F = lambda p, s: ImageFont.truetype(p, int(s * K)); GREEN, DEEP, CREAM, CORAL, GOLD, INK = (18, 62, 50), (11, 42, 34), (241, 235, 219), (224, 92, 62), (233, 178, 92), (24, 28, 27)
BOX = dict(closed=(0, 3584, 512, 3840), divert=(512, 3584, 1024, 3840), w_hsw=(1024, 3584, 1536, 3840), w_cw=(1536, 3584, 2048, 3840), w_ce=(0, 3840, 512, 4096), w_tp=(512, 3840, 1024, 4096), w_by=(1024, 3840, 1536, 4096), ahead=(1536, 3840, 2048, 4096), hoarda=(0, 0, 2048, 617), hoardb=(0, 617, 2048, 1234), sales=(0, 1234, 1024, 1917), plan=(1024, 1234, 2048, 1917), safety=(0, 2048, 1024, 3072), deliver=(1024, 2048, 2048, 2560), heid=(1024, 2560, 2048, 3072), walk=(0, 3072, 1024, 3584), ten=(1024, 3072, 1536, 3584), works=(1536, 3072, 2048, 3512))
class C:
    def __init__(s, n, bg): x0, y0, x1, y1 = BOX[n]; s.n = n; s.w, s.h = x1 - x0, y1 - y0; s.im = Image.new('RGBA', (s.w * K, s.h * K), tuple(bg) + (255,)); s.d = ImageDraw.Draw(s.im)
    def t(s, x, y, t, p, size, c, a='ls', track=0):
        f = F(p, size)
        if not track: s.d.text((x * K, y * K), t, font=f, fill=c, anchor=a); return s.d.textlength(t, font=f) / K
        n = sum(s.d.textlength(q, font=f) + track * K for q in t) - track * K; x = x * K - (n / 2 if a[0] == 'm' else n if a[0] == 'r' else 0)
        for q in t: s.d.text((x, y * K), q, font=f, fill=c, anchor='l' + a[1]); x += s.d.textlength(q, font=f) + track * K
        return n / K
    def r(s, x0, y0, x1, y1, c, rad=0, line=None, w=0): s.d.rounded_rectangle((x0 * K, y0 * K, x1 * K, y1 * K), rad * K, fill=c, outline=line, width=int(w * K))
    def p(s, pts, c): s.d.polygon([(x * K, y * K) for x, y in pts], fill=c)
    def e(s, x, y, r, c, line=None, w=0, ry=None): ry = ry or r; s.d.ellipse(((x - r) * K, (y - ry) * K, (x + r) * K, (y + ry) * K), fill=c, outline=line, width=int(w * K))
    def l(s, pts, c, w, round_=True):
        s.d.line([(x * K, y * K) for x, y in pts], fill=c, width=int(w * K), joint='curve')
        if round_: [s.e(x, y, w / 2, c) for x, y in (pts[0], pts[-1])]
    def over(s, im, x, y): s.im.alpha_composite(im.convert('RGBA'), (int(x * K), int(y * K))); s.d = ImageDraw.Draw(s.im)
    def mark(s, x, y, k, c=CREAM, sun=CORAL, hole=GREEN):
        """two gables, one behind the other, with the sun coming up between: every line the same weight"""
        s.d.pieslice(((x + k * .31) * K, (y + k * .02) * K, (x + k * .97) * K, (y + k * .68) * K), 180, 360, fill=sun); s.p([(x + k * .52, y + k * .80), (x + k * .52, y + k * .50), (x + k * .80, y + k * .23), (x + k * 1.08, y + k * .50), (x + k * 1.08, y + k * .80)], c); s.p([(x - k * .03, y + k * .84), (x - k * .03, y + k * .40), (x + k * .30, y + k * .07), (x + k * .63, y + k * .40), (x + k * .63, y + k * .84)], hole); s.p([(x, y + k * .80), (x, y + k * .42), (x + k * .30, y + k * .12), (x + k * .60, y + k * .42), (x + k * .60, y + k * .80)], c); s.r(x + k * .22, y + k * .50, x + k * .38, y + k * .80, hole, k * .02); s.r(x + k * .74, y + k * .55, x + k * .86, y + k * .67, hole, k * .01)
    def logo(s, x, y, k, c=CREAM, sun=CORAL, hole=GREEN): s.mark(x, y, k, c, sun, hole); s.t(x + k * 1.26, y + k * .50, 'Belter', mont(800), k * .46, c); s.t(x + k * 1.27, y + k * .80, 'HOMES', mont(600), k * .215, c, track=k * .105)
    def end(s): return s.im.resize((s.w, s.h), Image.LANCZOS)
def photo(path, w, h, cx=.5, cy=.5, zoom=1.0, sat=1.12, bright=1.0):
    im = Image.open(path).convert('RGB'); W_, H_ = im.size; k = max(w / W_, h / H_) * zoom * K; im = im.resize((int(W_ * k), int(H_ * k)), Image.LANCZOS); x, y = int((im.width - w * K) * cx), int((im.height - h * K) * cy); im = im.crop((x, y, x + int(w * K), y + int(h * K))); im = ImageEnhance.Color(im).enhance(sat); im = ImageEnhance.Brightness(im).enhance(bright); return ImageEnhance.Contrast(im).enhance(1.05)
def fade(w, h, c, a0, a1, power=1.0, vert=False): g = np.linspace(0, 1, int((h if vert else w) * K)) ** power; a = (a0 + (a1 - a0) * g) * 255; a = np.tile(a[:, None], (1, int(w * K))) if vert else np.tile(a[None], (int(h * K), 1)); q = np.zeros((*a.shape, 4), np.uint8); q[..., :3] = c; q[..., 3] = a; return Image.fromarray(q, 'RGBA')
def hoarda():
    c = C('hoarda', GREEN); ph = photo('/tmp/belter_street.png', 1560, 617, .5, .55); c.over(ph, 488, 0)
    m = Image.new('L', c.im.size, 0); d = ImageDraw.Draw(m); d.ellipse((-900 * K, -520 * K, 640 * K, 1160 * K), fill=255); b = Image.new('RGBA', c.im.size, CORAL + (255,)); m2 = Image.new('L', c.im.size, 0); ImageDraw.Draw(m2).ellipse((-884 * K, -520 * K, 656 * K, 1160 * K), fill=255); c.im.paste(b, (0, 0), m2); c.im.paste(Image.new('RGBA', c.im.size, GREEN + (255,)), (0, 0), m); c.d = ImageDraw.Draw(c.im)
    for i in range(7): c.mark(-60 + i * 94, 500, 86, (22, 72, 58), (26, 80, 64), GREEN)
    c.logo(62, 52, 120); c.t(62, 262, "Keelman's", SERIF, 118, CREAM); c.t(62, 372, 'Reach', SERIF, 118, CREAM); c.t(64, 426, '2, 3 and 4 bedroom homes by the water', mont(600), 23.5, GOLD); c.r(64, 448, 330, 490, CORAL, 21); c.t(197, 477, 'First homes ready now', mont(700), 20, CREAM, 'ms')
    c.over(fade(700, 110, (8, 16, 14), 0, .62, 1.3, True), 1348, 507); c.t(2010, 566, 'Your street, but finished.', SERIF, 46, CREAM, 'rs'); c.t(2010, 594, 'Computer generated. Skies may vary. This is Brack.', mont(500), 15, CREAM, 'rs'); return c
def hoardb():
    c = C('hoardb', CREAM); ph = photo('/tmp/belter_home.png', 760, 617, .42, .5); c.over(ph, 1288, 0); c.p([(1288, 0), (1470, 0), (1288, 617)], CREAM); c.p([(1470, 0), (1486, 0), (1304, 617), (1288, 617)], CORAL)
    for j in range(4):
        for i in range(12):
            x, y = -30 + i * 124 - (j % 2) * 62, -40 + j * 176
            if x + 112 < 1470 - .295 * (y + 92) - 20: c.mark(x, y, 92, (234, 226, 207), (238, 217, 198), CREAM)
    c.p([(1470, 0), (1486, 0), (1304, 617), (1288, 617)], CORAL); c.t(74, 196, 'Howay home.', SERIF, 168, GREEN); c.t(78, 256, 'Nee chain. Nee damp. Nee surprises.', mont(700), 37, CORAL)
    for i, (a, b) in enumerate((('10 yr', 'warranty'), ('A', 'rated to run'), ('2', 'parking spaces'), ('5 min', 'to the Netro'))): x = 78 + i * 262; c.r(x, 306, x + 236, 424, GREEN, 16); c.t(x + 118, 366, a, mont(800), 46, CREAM, 'ms'); c.t(x + 118, 400, b, mont(600), 21, GOLD, 'ms')
    c.logo(78, 462, 112, GREEN, CORAL, CREAM); c.t(1126, 530, "Keelman's Reach", SERIF, 54, GREEN, 'rs'); c.t(1126, 562, 'Show home open Thursday to Monday, 10 to 5', mont(600), 20, INK, 'rs'); return c
def sales():
    c = C('sales', GREEN); c.over(photo('/tmp/belter_home.png', 1024, 683, .5, .4), 0, 0); c.over(fade(1024, 380, DEEP, 0, .94, .9, True), 0, 303); c.over(fade(1024, 150, DEEP, .55, 0, 1, True), 0, 0); c.t(44, 92, 'The Sandhopper', SERIF, 66, CREAM); c.t(46, 124, '3 bedrooms, garden, drive', mont(600), 21, CREAM); c.r(742, 40, 984, 150, CORAL, 14); c.t(863, 76, 'from', mont(600), 20, CREAM, 'ms'); c.t(863, 128, '£214,950', mont(800), 45, CREAM, 'ms')
    c.t(44, 560, 'Move in by spring.', SERIF, 78, CREAM); c.t(46, 602, 'Call in, have a cuppa, see what you think. There’s always a kettle on.', mont(500), 21, CREAM)
    for x, t in ((56, 'Turf laid'), (216, 'Kitchen of your choice'), (504, 'Carpets in')): c.e(x, 643, 11, CORAL); c.l([(x - 5, 643), (x - 1, 648), (x + 6, 638)], CREAM, 2.6); c.t(x + 20, 650, t, mont(600), 20, CREAM)
    return c
def plan():
    """the estate as it will be: drawn from the town's own plan once homes.py has laid it out"""
    c = C('plan', (226, 226, 200)); rg = random.Random(5); sh = (112, 156, 172); path = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/HardGraft/Resources/World/homesteads.txt'); L = [l.strip() for l in open(path)] if os.path.exists(path) else []; XY = lambda t: [tuple(float(v) for v in q.split(',')) for q in t.split()]; st = [XY(l.split('|')[7]) for l in L if l.startswith('street')]; pl = [(XY(l.split('|')[12]), l.split('|')[6].strip(), XY(l.split('|')[7])[0], l.split('|')[4].strip()) for l in L if l.startswith('plot')]; sl = [(l.split('|')[1].strip(), XY(l.split('|')[2])[0]) for l in L if l.startswith('stand | shell')]
    pts = [p for s in st for p in s] + [p for q in pl for p in q[0]] + [q[1] for q in sl]
    if pts:
        x0, x1, z0, z1 = min(p[0] for p in pts) - 8, max(p[0] for p in pts) + 8, min(p[1] for p in pts) - 8, max(p[1] for p in pts) + 14; k = min(984 / (x1 - x0), 560 / (z1 - z0)); T = lambda p: (20 + (984 - k * (x1 - x0)) / 2 + (p[0] - x0) * k, 100 + (560 - k * (z1 - z0)) / 2 + (z1 - p[1]) * k); cn = [(1000 + .873 * t, 704 + .488 * t) for t in (-140, 140)]; c.l([T(p) for p in cn], (150, 186, 190), 14 * k, False); c.l([T(p) for p in cn], sh, 10 * k, False); [c.l([T(p) for p in s], (196, 192, 180), 9.5 * k) for s in st]; [c.l([T(p) for p in s], (150, 150, 146), 5.5 * k) for s in st]
        for q, n, h, m in pl: c.p([T(p) for p in q], (150, 184, 122)); x, y = T(h); c.r(x - 3.4 * k, y - 3.4 * k, x + 3.4 * k, y + 3.4 * k, CORAL if int(n) % 3 else GOLD, 2, INK, 1); c.t(x, y + 5, n, mont(700), 15, CREAM if int(n) % 3 else INK, 'ms')
        for i, (n, h) in enumerate(sl): x, y = T(h); c.r(x - 3.4 * k, y - 3.4 * k, x + 3.4 * k, y + 3.4 * k, (236, 232, 218), 2, (120, 124, 116), 1)
        for _ in range(70): p = (rg.uniform(x0, x1), rg.uniform(z0, z1)); x, y = T(p); ok = all(abs(p[0] - q[1][0]) + abs(p[1] - q[1][1]) > 9 for q in sl) and all(abs(p[0] - q[2][0]) + abs(p[1] - q[2][1]) > 9 for q in pl); ok and c.im.getpixel((int(min(max(x, 0), 1023) * K), int(min(max(y, 0), 682) * K)))[:3] == (226, 226, 200) and (c.e(x + 2, y + 2, 2.0 * k, (168, 172, 138)), c.e(x, y, 2.0 * k, (104, 142, 84)), c.e(x - .5 * k, y - .5 * k, 1.1 * k, (132, 166, 102)))
    c.r(0, 0, 1024, 84, GREEN); c.mark(26, 12, 62); c.t(112, 56, "Keelman's Reach", SERIF, 48, CREAM); c.t(996, 52, 'Find your plot', mont(600), 24, GOLD, 'rs'); c.r(20, 630, 590, 668, CREAM, 10); [(c.r(34 + i * 185, 640, 52 + i * 185, 658, q, 3, INK, 1), c.t(60 + i * 185, 656, t, mont(600), 17, INK)) for i, (q, t) in enumerate(((CORAL, 'Sold'), (GOLD, 'For sale'), ((236, 232, 218), 'Coming soon')))]; return c
BLUE, YEL, RED, GRN, WH, BK = (0, 84, 159), (249, 191, 8), (196, 22, 28), (0, 128, 78), (250, 250, 247), (22, 22, 22)
def head(c, x, y, s, col): c.e(x, y, .30 * s, col, ry=.35 * s); c.p([(x - .46 * s, y + .78 * s), (x - .40 * s, y + .50 * s), (x - .14 * s, y + .40 * s), (x - .14 * s, y + .2 * s), (x + .14 * s, y + .2 * s), (x + .14 * s, y + .40 * s), (x + .40 * s, y + .50 * s), (x + .46 * s, y + .78 * s)], col)
def must(c, x, y, r, what):
    c.e(x, y, r, BLUE); s = r
    if what == 'hat': head(c, x, y + .02 * s, .80 * s, WH); c.d.pieslice(((x - .40 * s) * K, (y - .62 * s) * K, (x + .40 * s) * K, (y + .18 * s) * K), 180, 360, fill=WH); c.l([(x - .50 * s, y - .18 * s), (x + .50 * s, y - .18 * s)], BLUE, .05 * s, False); c.r(x - .50 * s, y - .25 * s, x + .50 * s, y - .17 * s, WH, .03 * s); c.r(x - .06 * s, y - .66 * s, x + .06 * s, y - .30 * s, WH, .05 * s)
    if what == 'boot':
        for dx in (-.10, .16): c.p([(x + (dx - .34) * s, y - .58 * s), (x + (dx + .0) * s, y - .58 * s), (x + (dx + .02) * s, y - .02 * s), (x + (dx + .30) * s, y + .18 * s), (x + (dx + .34) * s, y + .40 * s), (x + (dx - .34) * s, y + .40 * s)], BLUE); c.p([(x + (dx - .30) * s, y - .54 * s), (x + (dx - .04) * s, y - .54 * s), (x + (dx - .02) * s, y + .0 * s), (x + (dx + .26) * s, y + .20 * s), (x + (dx + .29) * s, y + .32 * s), (x + (dx - .30) * s, y + .32 * s)], WH); c.r(x + (dx - .32) * s, y + .36 * s, x + (dx + .31) * s, y + .45 * s, WH, .02 * s)
    if what == 'vest': c.p([(x - .46 * s, y - .46 * s), (x - .18 * s, y - .60 * s), (x, y - .30 * s), (x + .18 * s, y - .60 * s), (x + .46 * s, y - .46 * s), (x + .40 * s, y - .10 * s), (x + .42 * s, y + .56 * s), (x - .42 * s, y + .56 * s), (x - .40 * s, y - .10 * s)], WH); c.l([(x, y - .28 * s), (x, y + .56 * s)], BLUE, .05 * s, False); [c.r(x - .44 * s, y + q * s, x + .44 * s, y + (q + .11) * s, BLUE) for q in (.02, .26)]
    if what == 'glove': c.r(x - .24 * s, y - .12 * s, x + .26 * s, y + .36 * s, WH, .10 * s); [c.r(x + (-.24 + .128 * i) * s, y - (.50 + (.05, .11, .09, .0)[i]) * s, x + (-.24 + .128 * i + .112) * s, y + .1 * s, WH, .055 * s) for i in range(4)]; c.l([(x - .20 * s, y + .16 * s), (x - .42 * s, y - .12 * s)], WH, .13 * s); c.r(x - .22 * s, y + .42 * s, x + .24 * s, y + .60 * s, WH, .03 * s)
def tri(c, x, y, s, what):
    a = [(x, y - .62 * s), (x + .70 * s, y + .58 * s), (x - .70 * s, y + .58 * s)]; c.p(a, BK); c.p([(x, y - .47 * s), (x + .575 * s, y + .505 * s), (x - .575 * s, y + .505 * s)], YEL)
    if what == 'fall': c.p([(x - .52 * s, y + .44 * s), (x - .52 * s, y + .36 * s), (x - .12 * s, y + .36 * s), (x - .12 * s, y + .46 * s)], BK); c.e(x + .15 * s, y - .10 * s, .07 * s, BK); c.l([(x + .10 * s, y - .02 * s), (x - .03 * s, y + .16 * s)], BK, .11 * s); c.l([(x + .08 * s, y + .02 * s), (x + .25 * s, y + .10 * s)], BK, .055 * s); c.l([(x - .03 * s, y + .16 * s), (x - .15 * s, y + .05 * s), (x - .24 * s, y + .16 * s)], BK, .065 * s); c.l([(x - .03 * s, y + .17 * s), (x + .09 * s, y + .30 * s), (x + .02 * s, y + .42 * s)], BK, .065 * s)
    if what == 'truck': c.r(x - .06 * s, y + .0 * s, x + .14 * s, y + .30 * s, BK, .02 * s); c.r(x - .34 * s, y + .18 * s, x + .30 * s, y + .36 * s, BK, .03 * s); c.r(x - .02 * s, y + .04 * s, x + .09 * s, y + .14 * s, YEL); [(c.e(x + q * s, y + .38 * s, .085 * s, BK), c.e(x + q * s, y + .38 * s, .035 * s, YEL)) for q in (-.20, .16)]; c.l([(x + .30 * s, y + .40 * s), (x + .44 * s, y + .44 * s)], BK, .04 * s)
    if what == 'load': c.r(x - .17 * s, y + .06 * s, x + .17 * s, y + .30 * s, BK); c.l([(x, y - .28 * s), (x, y - .10 * s)], BK, .04 * s); c.p([(x - .16 * s, y + .06 * s), (x, y - .12 * s), (x + .16 * s, y + .06 * s), (x + .11 * s, y + .06 * s), (x, y - .05 * s), (x - .11 * s, y + .06 * s)], BK); c.r(x - .34 * s, y + .40 * s, x + .34 * s, y + .44 * s, BK)
def no(c, x, y, r):
    c.e(x, y, r, RED); c.e(x, y, r * .80, WH); c.e(x, y - r * .42, r * .13, BK); c.l([(x, y - r * .22), (x - r * .02, y + r * .14)], BK, r * .26); c.l([(x - r * .04, y + r * .14), (x - r * .20, y + r * .58)], BK, r * .13); c.l([(x + r * .02, y + r * .14), (x + r * .22, y + r * .34), (x + r * .22, y + r * .58)], BK, r * .13); c.l([(x, y - r * .18), (x + r * .28, y + r * .06)], BK, r * .09); c.l([(x, y - r * .18), (x - r * .28, y + r * .08)], BK, r * .09); a = r * .62; c.l([(x - a, y - a), (x + a, y + a)], RED, r * .17, False)
def safety():
    c = C('safety', WH); c.r(0, 0, 1024, 150, GREEN); c.mark(34, 24, 104); c.t(184, 76, 'Site safety', mont(800), 54, CREAM); c.t(186, 118, 'Everybody goes home for their tea', SERIF, 34, GOLD)
    for i, (k, a) in enumerate((('hat', 'Hard hat'), ('vest', 'Hi-vis'), ('boot', 'Safety boots'), ('glove', 'Gloves'))): x = 36 + i * 242; c.r(x, 176, x + 226, 418, BLUE, 16); c.r(x + 5, 181, x + 221, 368, WH, 12); must(c, x + 113, 275, 80, k); c.t(x + 113, 403, a, mont(700), 26, WH, 'ms')
    rows = ((YEL, BK, lambda x, y: tri(c, x, y, 78, 'fall'), 'Open trenches', 'Stay behind the barriers'), (YEL, BK, lambda x, y: tri(c, x, y, 78, 'truck'), 'Plant turning', 'Catch the driver’s eye first'), (YEL, BK, lambda x, y: tri(c, x, y, 78, 'load'), 'Loads overhead', 'Never stand under the hook'), (RED, WH, lambda x, y: no(c, x, y, 54), 'No way through', 'Keep out unless you work here'))
    for i, (bg, fg, pic, a, b) in enumerate(rows): x, y = 36 + (i % 2) * 484, 440 + (i // 2) * 164; c.r(x, y, x + 468, y + 148, bg, 16); c.r(x + 8, y + 8, x + 138, y + 140, WH, 10); pic(x + 73, y + 76); c.t(x + 156, y + 68, a, mont(800), 33, fg); [c.t(x + 156, y + 98 + 24 * j, q, mont(600), 19, fg) for j, q in enumerate([b] if len(b) < 29 else [b])]
    for i, (a, b) in enumerate((('First aid', 'Site office, ask for Denise'), ('Muster here', 'By the main gate'))): x = 36 + i * 484; c.r(x, 772, x + 468, 888, GRN, 16); c.r(x + 14, 786, x + 102, 874, WH, 10); (c.r(x + 48, 798, x + 68, 862, GRN), c.r(x + 26, 820, x + 90, 840, GRN)) if i == 0 else [(c.e(x + 58 + dx, 812, 8, GRN), c.r(x + 50 + dx, 822, x + 66 + dx, 856, GRN, 5)) for dx in (-22, 0, 22)]; c.t(x + 120, 830, a, mont(800), 31, WH); c.t(x + 120, 860, b, mont(600), 19, WH)
    c.r(0, 912, 1024, 1024, GREEN); c.t(36, 964, 'All visitors to the site office, please', mont(700), 32, CREAM); c.t(36, 1000, 'Out of hours 0191 498 0117', mont(600), 23, GOLD); c.t(988, 984, 'Wipe yer boots', SERIF, 42, CREAM, 'rs'); return c
def arrow(c, x, y, s, col, left=False): k = -1 if left else 1; c.l([(x, y), (x + k * s * .86, y)], col, s * .24, False); c.p([(x + k * s * .50, y - s * .44), (x + k * s * .66, y - s * .44), (x + k * s, y), (x + k * s * .66, y + s * .44), (x + k * s * .50, y + s * .44), (x + k * s * .74, y)], col)
def deliver():
    c = C('deliver', YEL); c.r(10, 10, 1014, 502, YEL, 20, BK, 7); c.r(34, 34, 330, 478, BK, 14); c.r(86, 120, 236, 250, YEL, 8); c.r(240, 160, 296, 250, YEL, 8); c.r(252, 172, 288, 206, BK, 3); [(c.e(q, 262, 25, BK), c.e(q, 262, 19, YEL), c.e(q, 262, 8, BK)) for q in (120, 166, 268)]; arrow(c, 90, 382, 180, YEL); c.t(366, 142, 'Deliveries', mont(800), 92, BK); c.t(370, 214, 'and site traffic', mont(700), 50, BK); c.r(366, 246, 984, 254, BK); c.t(370, 340, 'Gate 1', mont(800), 78, BK); c.t(370, 398, 'Report to the office. No reversing', mont(600), 31, BK); c.t(370, 438, 'without a banksman.', mont(600), 31, BK); c.mark(892, 62, 92, BK, BK, YEL); return c
def heid():
    c = C('heid', YEL); c.r(10, 10, 1014, 502, YEL, 20, BK, 7); c.r(34, 34, 390, 478, WH, 14); tri(c, 212, 262, 250, 'load'); c.t(424, 176, 'Mind', mont(800), 108, BK); c.t(424, 284, 'yer heid', mont(800), 108, BK); c.r(426, 318, 980, 326, BK); c.t(426, 378, 'Men working above', mont(700), 46, BK); c.t(426, 430, 'Hard hats past this point', mont(600), 34, BK); return c
def walk():
    c = C('walk', BLUE); c.r(10, 10, 1014, 502, BLUE, 20, WH, 7); x, y, s = 190, 250, 330; c.e(x + 6, y - s * .48, s * .085, WH); c.l([(x, y - s * .34), (x - 6, y + s * .02)], WH, s * .15); c.l([(x - 6, y + s * .02), (x + s * .13, y + s * .22), (x + s * .10, y + s * .50)], WH, s * .078); c.l([(x - 8, y + s * .02), (x - s * .07, y + s * .26), (x - s * .22, y + s * .48)], WH, s * .078); c.l([(x + 4, y - s * .32), (x + s * .20, y - s * .12), (x + s * .30, y - s * .15)], WH, s * .055); c.l([(x - 4, y - s * .32), (x - s * .17, y - s * .15), (x - s * .21, y + s * .03)], WH, s * .055); c.t(380, 170, 'Pedestrians', mont(800), 82, WH); c.t(384, 244, 'use this side', mont(600), 56, WH); arrow(c, 388, 378, 250, WH); return c
def ten(): c = C('ten', (120, 122, 120)); c.r(0, 0, 512, 512, (236, 236, 232), 40); c.e(256, 256, 244, RED); c.e(256, 256, 182, WH); c.t(256, 342, '10', mont(800), 236, BK, 'ms', -10); return c
def works():
    c = C('works', (110, 112, 110)); c.p([(256, 2), (510, 438), (2, 438)], RED); c.p([(256, 84), (436, 396), (76, 396)], WH); x, y = 226, 200; c.e(x, y, 19, BK); c.l([(x - 4, y + 32), (x - 20, y + 92)], BK, 33); c.l([(x - 20, y + 92), (x + 14, y + 128), (x + 6, y + 176)], BK, 21); c.l([(x - 22, y + 92), (x - 48, y + 134), (x - 78, y + 176)], BK, 21); c.l([(x, y + 32), (x + 42, y + 62), (x + 74, y + 72)], BK, 14); c.l([(x + 20, y + 40), (x + 126, y + 152)], BK, 8); c.d.pieslice(((x + 84) * K, (y + 122) * K, (x + 184) * K, (y + 244) * K), 180, 360, fill=BK); return c
NAVY, SKY = (20, 38, 74), (120, 190, 226)
def closed(): c = C('closed', RED); c.r(5, 5, 507, 251, RED, 14, WH, 6); c.t(256, 118, 'ROAD', mont(800), 96, WH, 'ms', 2); c.t(256, 214, 'CLOSED', mont(800), 96, WH, 'ms', 2); return c
def ahead(): c = C('ahead', RED); c.r(5, 5, 507, 251, RED, 14, WH, 6); c.t(256, 88, 'ROAD', mont(800), 66, WH, 'ms', 2); c.t(256, 158, 'AHEAD', mont(800), 66, WH, 'ms', 2); c.t(256, 224, 'CLOSED', mont(800), 62, WH, 'ms', 2); return c
def divert(): c = C('divert', YEL); c.r(5, 5, 507, 251, YEL, 14, BK, 6); c.t(256, 92, 'Diversion', mont(800), 78, BK, 'ms'); arrow(c, 176, 172, 130, BK); c.r(120, 156, 190, 188, BK); return c
def crest(c, x, y, s):
    """the council's mark: a bridge over two waves, in a shield"""
    c.p([(x, y), (x + s, y), (x + s, y + .62 * s), (x + .5 * s, y + 1.12 * s), (x, y + .62 * s)], WH); c.d.arc(((x + .14 * s) * K, (y + .20 * s) * K, (x + .86 * s) * K, (y + .92 * s) * K), 180, 360, fill=NAVY, width=int(.09 * s * K)); c.r(x + .08 * s, y + .48 * s, x + .92 * s, y + .55 * s, NAVY); [c.r(x + q * s, y + h * s, x + (q + .035) * s, y + .5 * s, NAVY) for q, h in ((.32, .28), (.48, .24), (.64, .28))]
    for k in (0, 1): c.l([(x + (.20 + .1 * k + t * (.60 - .2 * k)) * s, y + (.67 + .13 * k + .025 * math.sin(t * 14)) * s) for t in np.linspace(0, 1, 24)], SKY, .05 * s)
def job(n, road, what, when, line, struck=()):
    """who's dug it up, what for, and how long they said"""
    c = C(n, WH); c.r(0, 0, 512, 62, NAVY); crest(c, 14, 7, 40); c.t(66, 29, 'Brack Council', mont(800), 23, WH); c.t(66, 50, 'Highways', mont(600), 17, SKY); c.t(498, 40, road, mont(700), 18, WH, 'rs'); c.t(20, 118, what, mont(800), 42, NAVY); x = 20 + c.t(20, 160, when, mont(600), 25, BK) + 12
    for i, t in enumerate(struck): w = c.t(x, 160, t, mont(700), 25, BK if i == len(struck) - 1 else (120, 124, 130)); (c.l([(x - 4, 153), (x + w + 4, 149)], RED, 4) if i < len(struck) - 1 else None); x += w + 14
    c.r(0, 186, 512, 256, YEL); c.t(20, 229, line, mont(700), 21, BK); return c
def w_hsw(): return job('w_hsw', 'High Street West', 'New gas main', 'Finished by', 'Sorry for the bother. Bins as normal.', ('Easter', 'summer', 'Easter'))
def w_cw(): return job('w_cw', 'Coast Road', 'Resurfacing', 'For', 'Smooth as owt when it’s done.', ('6 days', '6 weeks', '6 months'))
def w_ce(): return job('w_ce', 'Coast Road', 'Burst culvert', 'Open again', 'We’ve found where the water goes.', ('Monday', 'soon'))
def w_tp(): return job('w_tp', 'Saltmere Turnpike', 'Road widening', 'Ready', 'One more lane should sort it.', ('2023', '2025', '2028'))
def w_by(): return job('w_by', 'Brack Bypass', 'New river bridge', 'Opens', 'Half a bridge is better than none.', ('2019', '2022', '2026', '2030'))
def sheet(path='/tmp/site_art.png'):
    S = Image.new('RGB', (W, H), (128, 128, 128))
    for f in (hoarda, hoardb, sales, plan, safety, deliver, heid, walk, ten, works, closed, ahead, divert, w_hsw, w_cw, w_ce, w_tp, w_by): c = f(); S.paste(c.end().convert('RGB'), BOX[c.n][:2])
    S.save(path); return path
def uv(n): x0, y0, x1, y1 = BOX[n]; return (x0 / W, 1 - y1 / H, x1 / W, 1 - y0 / H)
if __name__ == '__main__': sheet()
