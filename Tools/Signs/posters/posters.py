"""Brack's posters: type set over the photographs (shots.py), then printed: ink on paper, folds, scuffs, sun. python3 posters.py -> out/<name>.jpg (A proportions, 1024 x 1448), /tmp/posters_sheet.jpg to look at, and
Resources/Plant/posters.jpg, six across and four down, for the models (Tools/Vehicles/workshop/dress.py) . Names are ours and in Docs/CANON.md. Real ones to measure by: bus shelter six-sheets, quad crowns, gig bills, tear-offs."""
import os, sys, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops, ImageEnhance
import numpy as np
H = os.path.dirname(os.path.abspath(__file__)); W_, H_ = 1024, 1448; WHITE, INK, CREAM = (250, 248, 242), (22, 21, 22), (240, 232, 214)
def F(n, s, wt=None, wd=None):
    p = H + '/fonts/' + n; f = ImageFont.truetype(p + '.ttf' if os.path.exists(p + '.ttf') else p + '-Regular.ttf', int(s))
    if wt or wd:
        try: ax = f.get_variation_axes(); f.set_variation_by_axes([{'Weight': wt or 700, 'Width': wd or 100}.get((a['name'].decode() if isinstance(a['name'], bytes) else a['name']), a['default']) for a in ax])
        except Exception: pass
    return f
class P:
    def __init__(s, shot=None, bg=INK, zoom=1, dy=0, dx=0, sat=1.05, k=1.0):
        s.im = Image.new('RGB', (W_, H_), bg)
        if shot:
            f = '/tmp/shots/%s.png' % shot; q = Image.open(f).convert('RGB') if os.path.exists(f) else Image.new('RGB', (880, 1244), (90, 90, 90)); z = max(W_ / q.width, H_ / q.height) * max(zoom, 1 + 2 * abs(dy) / H_, 1 + 2 * abs(dx) / W_); q = q.resize((int(q.width * z), int(q.height * z)), Image.LANCZOS); q = ImageEnhance.Color(q).enhance(sat); q = ImageEnhance.Brightness(q).enhance(k); q = ImageEnhance.Contrast(q).enhance(1.05); s.im.paste(q, (int((W_ - q.width) / 2 + dx), int((H_ - q.height) / 2 + dy)))
        s.d = ImageDraw.Draw(s.im)
    def shade(s, y0, y1, a0, a1, c=(0, 0, 0)):
        """a band of dark for the type to stand on, from a0 to a1"""
        m = Image.new('L', (1, H_), 0); [m.putpixel((0, y), int(255 * (a0 + (a1 - a0) * (y - y0) / (y1 - y0)))) for y in range(max(0, int(y0)), min(H_, int(y1)))]; s.im.paste(Image.new('RGB', (W_, H_), c), (0, 0), m.resize((W_, H_))); s.d = ImageDraw.Draw(s.im); return s
    def t(s, x, y, t, f, c=WHITE, a='mm', track=0, fit=None, rot=0, glow=None, alpha=255, stroke=0, sc=None):
        if fit:
            while f.getlength(t) + track * (len(t) - 1) > fit: f = f.font_variant(size=f.size * .97) if not hasattr(f, '_ax') else f
        w = f.getlength(t) + track * max(0, len(t) - 1); up, dn = f.getmetrics(); pad = 40; im = Image.new('L', (int(w) + pad * 2, up + dn + pad * 2)); d = ImageDraw.Draw(im); q = pad
        if track:
            for ch in t: d.text((q, pad), ch, font=f, fill=255); q += f.getlength(ch) + track
        else: d.text((pad, pad), t, font=f, fill=255)
        bb = im.getbbox() or (0, 0, 1, 1); cap = ImageDraw.Draw(im).textbbox((pad, pad), 'H', font=f); cy = (cap[1] + cap[3]) / 2; ox = {'l': pad, 'm': pad + w / 2, 'r': pad + w}[a[0]]
        if rot: k = Image.new('L', (im.width, int(im.height * 1))); im2 = im.rotate(rot, Image.BICUBIC, expand=True); th = math.radians(rot); vx, vy = ox - im.width / 2, cy - im.height / 2; rx, ry = vx * math.cos(th) + vy * math.sin(th), -vx * math.sin(th) + vy * math.cos(th); px, py = x - (im2.width / 2 + rx), y - (im2.height / 2 + ry); im = im2
        else: px, py = x - ox, y - cy
        px, py = int(px), int(py)
        if stroke: o = im.filter(ImageFilter.MaxFilter(stroke * 2 + 1)); s.im.paste(Image.new('RGB', im.size, sc or INK), (px, py), o)
        if glow: o = Image.new('L', (im.width + 160, im.height + 160)); o.paste(im, (80, 80)); o = o.filter(ImageFilter.GaussianBlur(glow[1])); o = o.point(lambda v: min(255, int(v * glow[2]))); s.im.paste(Image.new('RGB', o.size, glow[0]), (px - 80, py - 80), o)
        s.im.paste(Image.new('RGB', im.size, c), (px, py), im.point(lambda v: v * alpha // 255) if alpha < 255 else im); s.d = ImageDraw.Draw(s.im); return s
    def rule(s, x0, x1, y, c=WHITE, w=3): s.d.rectangle((x0, y - w / 2, x1, y + w / 2), fill=c); return s
    def box(s, a, c, r=0, o=None, w=0): s.d.rounded_rectangle(a, r, fill=c, outline=o, width=w); return s
    def lines(s, x, y, ls, f, c=WHITE, a='mm', lead=1.3, **k): [s.t(x, y + i * f.size * lead, l, f, c, a, **k) for i, l in enumerate(ls)]; return s
    def steam(s, x, y, h, seed=1, a=.5):
        """drawn in after, as they do"""
        g = np.zeros((H_, W_), np.float32); yy, xx = np.mgrid[0:H_, 0:W_]; R = np.random.default_rng(seed)
        for k in range(3):
            p = R.uniform(0, 6, 3); t = np.clip((y - yy) / h, 0, 1); cx = x + (k - 1) * 46 + np.sin(t * 5 + p[0]) * 46 * t + np.sin(t * 11 + p[1]) * 14; w = 12 + 46 * t; g += np.exp(-((xx - cx) / w) ** 2) * np.clip(t * 6, 0, 1) * (1 - t) ** 1.2 * (yy < y) * (.6 + .4 * np.sin(t * 17 + p[2]))
        m = Image.fromarray((np.clip(g * a, 0, 1) * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(7)); s.im.paste(Image.new('RGB', (W_, H_), (255, 250, 240)), (0, 0), m); s.d = ImageDraw.Draw(s.im); return s
# ------------------------------------------------------------------------------------------ the presses
_n = {}
def noise(k, seed): 
    """cloudy noise, k clouds across"""
    if (k, seed) not in _n: R = np.random.default_rng(seed); q = Image.fromarray((R.random((int(k * 1.42) + 2, k + 2)) * 255).astype('uint8')).resize((W_, H_), Image.BICUBIC); _n[k, seed] = np.asarray(q).astype(np.float32) / 255
    return _n[k, seed]
def printed(im, seed, wear=.3, sun=0., folds=True, glossy=False, screen=0):
    """what a press and then a wall do to it: a dot you can nearly see, ink not quite in register, paper under it, folded to go through a letterbox, scuffed along the folds, gone pale where the sun gets it"""
    R = np.random.default_rng(seed); a = np.asarray(im).astype(np.float32) / 255
    a[..., 0] = np.roll(a[..., 0], 1, 1); a[..., 2] = np.roll(a[..., 2], 1, 0)
    if screen:   # silk screened: two or three inks and a coarse dot
        yy, xx = np.mgrid[0:H_, 0:W_]; d = (np.sin((xx + yy) * math.pi / screen) * np.sin((xx - yy) * math.pi / screen)) * .5 + .5; g = a.mean(2, keepdims=True); a = a * (1 - .18) + np.where(d[..., None] < g, a * 1.12, a * .55) * .18
    grain = noise(520, 1) - .5; pulp = noise(90, 2) - .5; a = a * (1 + grain[..., None] * .05) + pulp[..., None] * .018; paper = np.array((.955, .94, .90)); a = a * paper + .012
    scratch = np.zeros((H_, W_), np.float32); y, x = np.mgrid[0:H_, 0:W_].astype(np.float32)
    if folds:
        for c, ax in ((H_ / 2 + R.uniform(-6, 6), 'y'), (W_ / 2 + R.uniform(-6, 6), 'x')) + (((H_ / 4, 'y'), (H_ * .75, 'y')) if seed % 2 else ()):
            d = (y if ax == 'y' else x) - c - (noise(14, seed + 3) - .5) * 5; a *= (1 + .060 * np.exp(-((d - 7) / 9) ** 2) - .085 * np.exp(-((d + 5) / 8) ** 2))[..., None]; scratch = np.maximum(scratch, np.exp(-(d / 1.5) ** 2) * (noise(200, seed) > .58 - .2 * wear))
    for _ in range(int(10 * wear)):   # creases
        p, q = R.uniform(0, W_, 2), R.uniform(0, H_, 2); L = math.hypot(p[1] - p[0], q[1] - q[0]) + 1; dx, dy = (p[1] - p[0]) / L, (q[1] - q[0]) / L; d = (x - p[0]) * dy - (y - q[0]) * dx + (noise(9, seed + 5) - .5) * 40; al = (x - p[0]) * dx + (y - q[0]) * dy; on = np.clip(np.minimum(al, L * .5 - al) / 60, 0, 1); a *= (1 + on * (.07 * np.exp(-((d - 3) / 4) ** 2) - .08 * np.exp(-((d + 3) / 4) ** 2)))[..., None]; scratch = np.maximum(scratch, on * np.exp(-(d / 1.1) ** 2) * (noise(260, seed + 1) > .62))
    edge = np.minimum(np.minimum(x, W_ - x), np.minimum(y, H_ - y)); scratch = np.maximum(scratch, (edge < 7 + 16 * (noise(60, seed + 2) - .45)) * (noise(330, seed + 4) > .45) * wear * 1.6); scratch = np.maximum(scratch, (noise(420, seed + 7) > .985 - .03 * wear) * .7)
    a = a + (np.array((.86, .84, .79)) - a) * np.clip(scratch * (.35 + .6 * wear), 0, 1)[..., None]
    if sun: g = a.mean(2, keepdims=True); pale = a * (1 - .45 * sun) + (g * np.array((.92, 1.0, 1.06)) * .55 + .40) * .45 * sun; k = np.clip(.55 + .8 * (1 - y / H_) * 1 + (noise(5, seed + 8) - .5), 0, 1)[..., None]; a = a + (pale - a) * k
    damp = np.clip((noise(6, seed + 9) * .6 + noise(23, seed + 10) * .4 - .62) * 6, 0, 1) * wear; a *= 1 - damp[..., None] * np.array((.05, .09, .17))
    return Image.fromarray((np.clip(a, 0, 1) * 255).astype('uint8'))
# ------------------------------------------------------------------------------------------ the posters
ALL = {}
def poster(wear=.25, sun=0, folds=True, screen=0): return lambda f: ALL.setdefault(f.__name__.strip('_'), (f, wear, sun, folds, screen)) and f
B, BM, BI = 'BarlowCondensed-SemiBold', 'BarlowCondensed-Medium', 'BarlowCondensed-ExtraBoldItalic'
@poster(.15, folds=False)
def cola(): return P('cola', dy=60).shade(0, 620, .35, 0, (60, 0, 4)).t(512, 190, 'GET IT', F('Anton', 230), fit=900).t(512, 410, 'DOWN YER.', F('Anton', 230), fit=900).t(512, 1390, 'BRACK COLA  ·  THE ORIGINAL, LIKE', F(B, 40), track=7)
@poster(.2, folds=False)
def crisp(): return P('crisp').shade(0, 380, .25, 0, (120, 30, 0)).shade(1130, 1448, 0, .55, (90, 14, 0)).t(512, 138, 'Mostly air.', F('DMSerifDisplay-Italic', 168), glow=((90, 30, 0), 18, .8)).t(512, 1268, 'Worth it.', F('DMSerifDisplay-Italic', 168)).t(512, 1390, 'GANNIN CRISPY  ·  READY SALTED, NEVER READY LONG', F(B, 36), track=4)
@poster(.35)
def brew(): return P('brew', dy=90).shade(0, 560, .72, 0, (20, 14, 8)).shade(1200, 1448, 0, .7, (20, 14, 8)).steam(560, 640, 420, 4, .85).t(512, 150, 'There, there.', F('PlayfairDisplay-Italic', 158), (250, 236, 210)).t(512, 268, 'PUT THE KETTLE ON', F(B, 54), (236, 200, 140), track=14).t(512, 1372, 'PROPER BREW  ·  EIGHTY BAGS, NEE FAFF', F(B, 38), (250, 236, 210), track=6)
@poster(.12, folds=False)
def loud(): return P('loud', dy=70).t(512, 210, 'LOUDER.', F('Anton', 300), fit=900).t(512, 470, 'LOWER.', F('Anton', 300), (222, 28, 30), fit=900, alpha=235).shade(1180, 1448, 0, .8).t(70, 1330, 'ARNOLD SHARK', F('ArchivoBlack-Regular', 62), a='lm').t(70, 1392, 'WHEELS, BODY, NOISE. YOUR NEIGHBOURS WILL LOVE IT.', F(B, 34), (230, 120, 110), a='lm', track=2)
@poster(.3, folds=False)
def graft(): return P('graft', dy=110).shade(0, 540, .78, 0, (16, 24, 48)).t(64, 170, 'Do it', F('ArchivoBlack-Regular', 170), a='lm').t(64, 345, 'yersel.', F('ArchivoBlack-Regular', 200), (250, 184, 26), a='lm').box((0, 1290, 1024, 1448), (22, 40, 84)).box((0, 1282, 1024, 1292), (250, 184, 26)).t(64, 1370, 'SPANNERS', F('ArchivoBlack-Regular', 84), a='lm').t(960, 1352, 'Tools. Timber. Keys cut.', F(B, 40), a='rm').t(960, 1396, 'Advice whether you want it or not.', F(BM, 32), (250, 184, 26), a='rm')
@poster(.15, folds=False)
def lamp(): return P('lamp', dy=40).shade(0, 520, .55, 0).t(512, 180, 'Let there', F('DMSerifDisplay-Regular', 190), (255, 244, 250)).t(512, 350, 'be lamps.', F('DMSerifDisplay-Regular', 190), (190, 240, 130)).shade(1180, 1448, 0, .85).t(512, 1330, 'B&THC', F('ArchivoBlack-Regular', 92), (190, 240, 130)).t(512, 1402, 'Everything for the keen tomato grower', F(BM, 42))
@poster(.25)
def scran(): return P('scran', dy=40).shade(0, 520, .7, 0, (40, 12, 66)).t(512, 160, 'Gone in', F('ArchivoBlack-Regular', 150)).t(512, 320, 'nine seconds.', F('ArchivoBlack-Regular', 124), (252, 204, 60), fit=920).box((0, 1300, 1024, 1448), (64, 24, 104)).t(64, 1374, 'Pets at Hyem', F('DMSerifDisplay-Regular', 92), a='lm').t(960, 1374, 'He’s not even tasted it.', F(BM, 42), (252, 204, 60), a='rm')
@poster(.25)
def fetch(): return P('fetch', dy=60).shade(0, 420, .3, 0, (70, 40, 0)).t(512, 210, 'FETCH.', F('Anton', 330), fit=900, glow=((110, 60, 0), 26, .7)).t(512, 430, '(Good luck getting it back.)', F('PlayfairDisplay-Italic', 62)).shade(1220, 1448, 0, .6, (30, 20, 0)).t(512, 1374, 'PETS AT HYEM', F('ArchivoBlack-Regular', 66), track=4)
@poster(.2, folds=False)
def groom(): return P('groom', dy=70).shade(0, 470, .5, 0, (4, 50, 58)).t(512, 150, 'He’ll sulk.', F('DMSerifDisplay-Regular', 170)).t(512, 312, 'He’ll get over it.', F('DMSerifDisplay-Italic', 112), (252, 218, 110)).box((0, 1316, 1024, 1448), (64, 24, 104)).t(64, 1384, 'Full groom at Pets at Hyem', F('DMSerifDisplay-Regular', 58), a='lm').t(960, 1384, 'Ask at the till', F(B, 44), (252, 204, 60), a='rm')
@poster(.2, folds=False)
def feed(): return P('feed', dy=60).shade(0, 420, .45, 0, (0, 24, 8)).t(512, 180, 'Greedy', F('DMSerifDisplay-Regular', 210)).t(512, 350, 'little beggars.', F('DMSerifDisplay-Italic', 128), (190, 240, 130)).shade(1180, 1448, 0, .8, (0, 16, 6)).t(512, 1332, 'B&THC', F('ArchivoBlack-Regular', 92), (190, 240, 130)).t(512, 1402, 'Feed for plants. Not for lunch.', F(BM, 42))
@poster(.45, .25)
def chippy(): return P('chippy', dy=80).shade(0, 420, .62, 0, (10, 30, 40)).t(512, 190, 'FRIDAY', F('Limelight-Regular', 190), (252, 238, 200), fit=900).t(512, 330, 'IS SORTED', F('Limelight-Regular', 96), (250, 190, 70)).shade(1210, 1448, 0, .75, (10, 30, 40)).t(512, 1376, 'Scraps are free. Manners are extra.', F('PlayfairDisplay-Italic', 52), (252, 238, 200))
@poster(.4, .1)
def doner(): return P('doner', dy=60).shade(0, 560, .6, 0, (40, 4, 0)).t(512, 190, 'DONER', F('Anton', 270), (252, 200, 80), fit=900).t(512, 430, 'KNOW', F('Anton', 270), fit=900).shade(1160, 1448, 0, .85, (30, 2, 0)).t(512, 1320, 'Open till late, or till it’s gone', F('PlayfairDisplay-Italic', 58)).t(512, 1396, 'HIGH STREET, BRACK', F(B, 42), (252, 200, 80), track=10)
@poster(.45)
def ale(): return P('ale', dy=70).shade(0, 460, .5, 0, (20, 8, 0)).t(512, 190, 'The brown stuff', F('AbrilFatface-Regular', 136), (246, 214, 150), fit=920).t(512, 320, 'WARM HANDS. COLD NEET. BRACK BROWN.', F(B, 46), (240, 232, 214), track=5).shade(1230, 1448, 0, .7, (20, 8, 0)).t(512, 1380, 'Brewed on the river since anybody can remember', F('PlayfairDisplay-Italic', 44), (246, 214, 150))
@poster(.55, folds=True, screen=6)
def gig(): return P('gig', dy=40, sat=1.25).t(512, 190, 'THE CLARTY', F('RubikDirt-Regular', 150), (255, 226, 120), fit=940).t(512, 350, 'BOOTS', F('RubikDirt-Regular', 240), (255, 226, 120), fit=940).shade(1050, 1448, 0, .9, (8, 2, 14)).t(512, 1190, 'with Nee Bother  ·  The Wet Bank Holidays', F('BigShoulders', 50, 800), fit=920).t(512, 1290, 'SATURDAY  ·  DOORS WHEN WE’RE READY', F('Anton', 62), (255, 90, 130), fit=920).t(512, 1380, 'THE PIT, BESSEMER ROAD   £6   NEE GLASSES', F(B, 44), track=3)
@poster(.6, folds=True, screen=7)
def fight(): return P('fight', dy=30, sat=1.15).t(512, 230, 'FIGHT', F('Anton', 380), (236, 226, 204), fit=930).t(512, 1030, 'NIGHT', F('Anton', 380), (206, 26, 24), fit=930, alpha=235).shade(1160, 1448, 0, .9).t(512, 1250, 'EVERY FRIDAY. DOORS AT EIGHT.', F('Anton', 70), (236, 226, 204), fit=900).t(512, 1340, 'Bring your own teeth.', F('PlayfairDisplay-Italic', 62), (236, 226, 204)).t(512, 1410, 'THE PIT, BESSEMER ROAD', F(B, 40), (206, 60, 50), track=10)
@poster(.55, .3)
def footy(): return P('footy', dy=50).t(512, 200, 'NEEDS', F('Anton', 240), a='mm', fit=900).t(512, 410, 'A GOALIE', F('Anton', 240), (252, 214, 60), fit=900).shade(1100, 1448, 0, .85).t(512, 1230, 'Thursdays, seven o’clock, the cage behind the chippy', F(B, 46), fit=920).t(512, 1306, 'Any standard. We mean that.', F('PlayfairDisplay-Italic', 60), (252, 214, 60)).t(512, 1394, 'ASK FOR BIG DAZ', F(B, 42), track=8)
@poster(.2, folds=False)
def lotto(): return P('lotto', dy=90).t(512, 180, 'It could be', F('DMSerifDisplay-Italic', 150), (60, 24, 96)).t(512, 340, 'SOMEBODY ELSE', F('Anton', 170), (146, 24, 120), fit=920).shade(1240, 1448, 0, .6, (20, 4, 50)).t(512, 1384, 'Play responsibly. Or don’t play. Honestly, don’t.', F(BM, 42))
@poster(.25, folds=False)
def line(): return P('line', dy=40, k=1.1).shade(0, 620, .55, 0, (6, 14, 24)).t(64, 170, 'Behind', F('ArchivoBlack-Regular', 170), a='lm').t(64, 335, 'the line,', F('ArchivoBlack-Regular', 170), a='lm').t(64, 500, 'pet.', F('ArchivoBlack-Regular', 170), (252, 196, 40), a='lm').box((0, 1310, 1024, 1448), (20, 24, 34)).t(64, 1380, 'The train is bigger than you.', F(B, 54), a='lm').t(960, 1380, 'NETRO', F('ArchivoBlack-Regular', 62), (244, 122, 32), a='rm')
@poster(.25, folds=False)
def whose(): return P('whose', dy=40).t(64, 190, 'Whose', F('ArchivoBlack-Regular', 200), a='lm').t(64, 380, 'bag is it?', F('ArchivoBlack-Regular', 158), (252, 196, 40), a='lm').box((0, 1310, 1024, 1448), (20, 24, 34)).t(64, 1380, 'If you don’t know, tell us.', F(B, 54), a='lm').t(960, 1380, 'NETRO', F('ArchivoBlack-Regular', 62), (244, 122, 32), a='rm')
@poster(.35, .35)
def sun(): return P('sun', dy=60, sat=1.15).t(512, 180, 'Howay Holidays', F('Limelight-Regular', 128), (255, 246, 220), fit=920, glow=((120, 50, 10), 20, .7)).t(512, 310, 'Two weeks in the sun.', F('PlayfairDisplay-Italic', 84), (255, 246, 220), glow=((120, 50, 10), 16, .7)).shade(1180, 1448, 0, .7, (60, 26, 8)).t(512, 1320, 'One week, if it’s up the coast.', F('PlayfairDisplay-Italic', 66), (255, 246, 220)).t(512, 1400, 'KINGSBARROW ARCADE, FIRST FLOOR, PAST THE FISH', F(B, 38), (255, 214, 120), track=4)
@poster(.5)
def gnome():
    p = P(bg=(238, 235, 226)); q = Image.open('/tmp/shots/gnome.png').convert('RGB') if os.path.exists('/tmp/shots/gnome.png') else Image.new('RGB', (880, 1244), (120, 120, 120)); q = q.crop((40, 250, 840, 1060)).resize((800, 810), Image.LANCZOS); p.t(512, 130, 'MISSING', F('Anton', 210), INK, fit=900); p.im.paste(q, (112, 262)); p.d.rectangle((112, 262, 912, 1072), outline=INK, width=4); return p.t(512, 1140, 'Gary. Gnome. Red hat.', F('Oswald', 72, 600), INK).t(512, 1228, 'Last seen facing the bins on Coble Dene.', F('Oswald', 44, 400), INK).t(512, 1292, 'Not worth much. Worth a lot to wor lass.', F('Oswald', 44, 400), INK).t(512, 1382, 'NO QUESTIONS ASKED, GARY', F('Anton', 66), (190, 24, 24))
@poster(.3, .2)
def sofa(): return P('sofa', dy=70).t(512, 180, 'Sit down.', F('DMSerifDisplay-Regular', 190)).t(512, 330, 'Then look at the price.', F('DMSerifDisplay-Italic', 88), (250, 206, 120)).shade(1210, 1448, 0, .75, (10, 20, 24)).t(512, 1376, 'NOWT TO PAY TILL YOU’VE FORGOTTEN ABOUT IT', F(B, 46), track=4, fit=900)
@poster(.1, folds=False)
def time(): return P('time', dy=40).t(512, 200, 'Late again?', F('PlayfairDisplay-Italic', 150), (240, 236, 226)).t(512, 310, 'AT LEAST LOOK LIKE YOU KNOW', F(B, 48), (206, 176, 110), track=10).shade(1240, 1448, 0, .6).t(512, 1390, 'WATERPROOF. SWEARPROOF. NOT HAMMER PROOF.', F(B, 38), (206, 176, 110), track=6)
@poster(.3, .15)
def shave(): return P('shave', dy=80).shade(0, 460, .6, 0, (4, 24, 18)).t(512, 170, 'PEAKY', F('Limelight-Regular', 160), (246, 222, 170), fit=900).t(512, 320, 'BARBERS', F('Limelight-Regular', 160), (246, 222, 170), fit=900).shade(1200, 1448, 0, .8, (4, 24, 18)).t(512, 1336, 'Short back and sides. Long stories.', F('PlayfairDisplay-Italic', 56)).t(512, 1404, 'WALK IN. LIMP OUT TIDIER.', F(B, 40), (246, 222, 170), track=7)
@poster(.3)
def clarts(): return P('clarts', dy=70).t(512, 190, 'Mucky', F('DMSerifDisplay-Regular', 220)).t(512, 370, 'little article.', F('DMSerifDisplay-Italic', 130), (255, 226, 90)).shade(1220, 1448, 0, .65, (4, 30, 90)).t(512, 1382, 'CLARTS OFF  ·  GETS OWT OUT', F(B, 52), track=6)
@poster(.5, .1, screen=6)
def darts(): return P('darts', dy=60).shade(0, 430, .62, 0, (20, 4, 2)).t(512, 180, 'QUIZ', F('Anton', 250), (252, 214, 90), a='mm').t(512, 372, 'AND ARRERS', F('Anton', 140), fit=900).shade(1130, 1448, 0, .88, (16, 4, 2)).t(512, 1256, 'TUESDAYS, HALF SEVEN', F('Anton', 78), (252, 214, 90), fit=880).t(512, 1340, 'First prize: a meat tray. Second prize: two meat trays.', F(B, 44), fit=920).t(512, 1404, 'PHONES AWAY. WE CAN SEE YOU.', F(BM, 38), track=5)
@poster(.3, .1)
def gym(): return P('gym', dy=50).t(512, 220, 'NEE PAIN,', F('Anton', 250), fit=900).t(512, 440, 'NEE PAIN.', F('Anton', 250), (70, 190, 255), fit=900).shade(1180, 1448, 0, .8).t(512, 1330, 'JUST PAY THE DIRECT DEBIT AND STOP IN', F(B, 52), fit=900, track=2).t(512, 1400, 'First month half price', F('PlayfairDisplay-Italic', 46), (70, 190, 255))
MENUS = {}
def menu(name, shots, title, sub, cols, a, c):
    """a lit board over the counter: pictures along the left, two columns of scran, prices lined up"""
    im = Image.new('RGB', (1755, 1182), a); p = P.__new__(P); p.im = im; p.d = ImageDraw.Draw(im); h = 1182 // len(shots)
    for i, q in enumerate(shots):
        f = '/tmp/shots/%s.png' % q; k = Image.open(f).convert('RGB') if os.path.exists(f) else Image.new('RGB', (880, 1244), (90, 60, 40)); z = max(560 / k.width, h / k.height); k = k.resize((int(k.width * z) + 1, int(k.height * z) + 1), Image.LANCZOS); im.paste(k.crop(((k.width - 560) // 2, (k.height - h) * 55 // 100, (k.width - 560) // 2 + 560, (k.height - h) * 55 // 100 + h)), (0, i * h))
    p.d.rectangle((560, 0, 568, 1182), fill=c); p.t(620, 104, title, F('Limelight', 104), c, 'lm', fit=1090); p.t(620, 196, sub, F('PlayfairDisplay-Italic', 44), WHITE, 'lm'); p.rule(620, 1706, 242, c, 3)
    for j, col in enumerate(cols):
        x0, x1, y = 620 + j * 560, 1146 + j * 560, 300
        for it, pr in col:
            if pr is None: p.t(x0, y, it.upper(), F(B, 42), c, 'lm', track=4); y += 62; continue
            f = F(B, 41); p.t(x0, y, it, f, WHITE, 'lm'); p.t(x1, y, pr, f, c, 'rm'); w0, w1 = x0 + f.getlength(it) + 14, x1 - f.getlength(pr) - 14; [p.d.ellipse((x, y + 9, x + 3, y + 12), fill=(150, 146, 136)) for x in np.arange(w0, w1, 13)]; y += 57
    MENUS[name] = printed_wide(im, len(MENUS) + 5)
def printed_wide(im, seed):
    R = np.random.default_rng(seed); a = np.asarray(im).astype(np.float32) / 255; h, w = a.shape[:2]; g = np.asarray(Image.fromarray((R.random((9, 13)) * 255).astype('uint8')).resize((w, h), Image.BICUBIC)).astype(np.float32) / 255; a *= (.90 + .14 * g)[..., None]; a = a * np.array((1, .985, .945)); return Image.fromarray((np.clip(a, 0, 1) * 255).astype('uint8'))
def menus():
    menu('chippy', ('chippy',), 'FISH & CHIPS', 'Fried to order. Argued over for free.', ([('Fish', None), ('Cod', '8.20'), ('Big cod', '10.40'), ('Haddock', '8.40'), ('Fishcake', '2.60'), ('Scampi', '6.90'), ('Chips', None), ('Small', '2.80'), ('Large', '3.60'), ('Chip stottie', '3.90'), ('Scraps', 'free'), ('Cheesy chips', '4.40'), ('Curry chips', '4.60')], [('The rest', None), ('Battered sausage', '3.10'), ('Saveloy', '2.90'), ('Pattie', '2.40'), ('Pie', '3.60'), ('Mushy peas', '1.60'), ('Curry sauce', '1.70'), ('Gravy', '1.60'), ('Pickled egg', '1.10'), ('Pop', None), ('Can', '1.40'), ('Burn Water', '1.20'), ('Advice', '0.50')]), (14, 34, 62), (252, 204, 92))
    menu('kebab', ('doner', 'chippy'), 'KEBABS', 'Nee questions after midnight.', ([('Doner', None), ('Small', '6.20'), ('Large', '7.90'), ('Gadgie size', '9.90'), ('In a tray', '7.40'), ('Shish', None), ('Chicken', '8.50'), ('Lamb', '9.20'), ('Mixed', '10.80'), ('Parmo', None), ('Half', '6.50'), ('Full', '9.90')], [('Burgers', None), ('Cheeseburger', '4.90'), ('Double', '6.40'), ('Chicken', '5.60'), ('On the side', None), ('Chips', '2.90'), ('Chips and cheese', '4.20'), ('Garlic sauce', '0.70'), ('Chilli sauce', '0.70'), ('Salad', 'why'), ('Pop', None), ('Can', '1.40')]), (40, 8, 8), (252, 196, 70))
    menu('pizza', ('pizza',), 'PIZZA', 'Ten inch, twelve inch, or the daft one.', ([('Red ones', None), ('Plain', '7.50'), ('Pepperoni', '9.20'), ('The Gaffer', '10.90'), ('Hot as owt', '10.40'), ('Veg', '8.90'), ('The Lot', '12.50'), ('White ones', None), ('Garlic', '5.20'), ('Garlic and cheese', '6.40'), ('Chicken parmo', '11.50')], [('Bigger', None), ('Twelve inch', '+2.50'), ('The daft one', '+6.00'), ('Sides', None), ('Wedges', '3.40'), ('Wings', '5.80'), ('Dough balls', '4.20'), ('Dips', '0.80'), ('Afters', None), ('Cookie dough', '4.60'), ('Regret', 'free')]), (16, 40, 28), (250, 206, 110))
@poster(.35, .1)
def pizza(): return P('pizza', dy=70).shade(0, 470, .7, 0, (10, 24, 14)).t(512, 190, 'Eat it cold', F('DMSerifDisplay-Regular', 170)).t(512, 345, 'the morra.', F('DMSerifDisplay-Italic', 130), (250, 206, 110)).shade(1210, 1448, 0, .8, (10, 24, 14)).t(512, 1376, 'PIZZA. TEN INCH, TWELVE INCH, OR THE DAFT ONE', F(B, 46), fit=920, track=3)
NAMES = list(ALL)
def uv(n): """28 in 4096 x 4096, seven across and four down"""; i = NAMES.index(n); x, y = i % 7, i // 7; w, h = 585, 827; return ((x * w + 1) / 4096, 1 - ((y + 1) * h - 1) / 4096, ((x + 1) * w - 1) / 4096, 1 - (y * h + 1) / 4096)
def uvm(i): """a menu, along the foot of the sheet"""; return ((i * 1170 + 1) / 4096, 1 - 4095 / 4096, ((i + 1) * 1170 - 1) / 4096, 1 - 3309 / 4096)
if __name__ == '__main__':
    who = sys.argv[1:] or NAMES; os.makedirs(H + '/out', exist_ok=True)
    for i, n in enumerate(NAMES):
        if n not in who: continue
        f, w, s, fo, sc = ALL[n]; r = f(); printed(r.im, 11 + i * 7, w, s, fo, screen=sc).save(H + '/out/%s.jpg' % n, quality=93); r.im.save('/tmp/flat_%s.jpg' % n, quality=88)
    im = Image.new('RGB', (4096, 4096), (200, 196, 186)); [im.paste(Image.open(H + '/out/%s.jpg' % n).resize((585, 827), Image.LANCZOS), (i % 7 * 585, i // 7 * 827)) for i, n in enumerate(NAMES) if os.path.exists(H + '/out/%s.jpg' % n)]; menus(); [im.paste(q.resize((1170, 788), Image.LANCZOS), (i * 1170, 3308)) for i, q in enumerate(MENUS.values())]; im.save(H + '/../../../Assets/HardGraft/Resources/Plant/posters.jpg', quality=92); im.save('/tmp/posters.png'); im.resize((2048, 2048), Image.LANCZOS).save('/tmp/posters_sheet.jpg', quality=88); print(len(NAMES), NAMES)
