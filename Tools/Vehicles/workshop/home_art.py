"""The printed things in a house: rugs, bedding, cushions, pictures, posters, book spines, clock faces, the panels on cookers and washers. Eight by eight, like goods_art.py; saved as Resources/Plant/home.jpg."""
import math, random, sys
from PIL import Image, ImageDraw, ImageFilter
from goods_art import *
import goods_art as G
T = math.tau
def pattern(bg, f):
    def g(): c = L(bg); f(c); return c
    return g
def persian(a, b, d):
    def g():
        c = L(a)
        for i, (q, col) in enumerate(((0, b), (20, d), (28, a), (70, d), (78, b))): c.r(q, q, 512 - q, 512 - q, col)
        for k in range(18): x = 49 + k * 24.4; [(c.p([(u - 9, v), (u, v - 9), (u + 9, v), (u, v + 9)], d), c.e(u, v, 3, b)) for u, v in ((x, 49), (x, 463), (49, x), (463, x))]
        c.p([(256, 100), (400, 256), (256, 412), (112, 256)], a); c.p([(256, 130), (372, 256), (256, 382), (140, 256)], d); c.p([(256, 142), (360, 256), (256, 370), (152, 256)], b); c.e(256, 256, 56, a)
        for i in range(12): a_ = i * T / 12; leaf(c, 256 + 20 * math.cos(a_), 256 + 20 * math.sin(a_), 50, a_, d)
        c.e(256, 256, 14, b)
        for sx in (1, -1):
            for sy in (1, -1):
                for i in range(6): a_ = i * T / 6; leaf(c, 256 + sx * 128, 256 + sy * 128, 30, a_, a if i % 2 else d)
                c.e(256 + sx * 128, 256 + sy * 128, 8, d); [c.e(256 + sx * (90 + 40 * j), 256 + sy * (150 - 48 * j + 20), 5, d) for j in range(2)]
        return c
    return g
def stripe(cols, ws, way=0):
    def g():
        c = L(cols[0]); x = 0; i = 0
        while x < 512: w = ws[i % len(ws)]; c.r(*((x, 0, x + w, 512) if not way else (0, x, 512, x + w)), cols[i % len(cols)]); x += w; i += 1
        return c
    return g
def floral(bg, cols, leafc, n=34, s=1.0, seed=4):
    def g():
        c = L(bg); R = random.Random(seed); P = []
        for _ in range(4000):
            x, y = R.uniform(0, 512), R.uniform(0, 512)
            if all((x - a) ** 2 + (y - b) ** 2 > (58 * s) ** 2 for a, b in P): P.append((x, y))
            if len(P) >= n: break
        for x, y in P:
            for w in [(0, 0)] + [(dx, 0) for dx in (-512, 512)] + [(0, dy) for dy in (-512, 512)]:
                X, Y = x + w[0], y + w[1]; a = (x * 7 + y * 3) % T; [leaf(c, X, Y, 42 * s, a + q, leafc) for q in (0, 2.3, 4.2)]; col = cols[int(x + y) % len(cols)]; [c.e(X + 15 * s * math.cos(a + i * T / 5), Y + 15 * s * math.sin(a + i * T / 5), 12 * s, mix(col, bg, .12 * (i % 2))) for i in range(5)]; c.e(X, Y, 7 * s, mix(cols[-1], (120, 80, 20), .6))
        return c
    return g
def check(a, b, n=8):
    def f(c):
        w = 512 / n; m = mix(a, b, .5); [c.r(i * w, j * w, (i + 1) * w, (j + 1) * w, (a, m, m, b)[(i % 2) * 2 + j % 2]) for i in range(n) for j in range(n)]
    return pattern(a, f)
def geo(a, b, d): return pattern(a, lambda c: [c.p([(x + 64 * (j % 2), y), (x + 64 * (j % 2) + 64, y + 36), (x + 64 * (j % 2) + 64, y + 72), (x + 64 * (j % 2), y + 36)], b) and None or c.p([(x + 64 * (j % 2), y), (x + 64 * (j % 2) - 64, y + 36), (x + 64 * (j % 2) - 64, y + 72), (x + 64 * (j % 2), y + 36)], d) for j in range(-1, 9) for y in [j * 72] for x in range(-128, 640, 128)])
def stars(bg, cols): return pattern(bg, lambda c: [star(c, 32 + 64 * i + 32 * (j % 2), 32 + 64 * j, 18, cols[(i + j * 2) % len(cols)], a=(i * 3 + j) % 6) for i in range(-1, 9) for j in range(8)])
def dino(): c = L((110, 170, 200)); [(c.e(x, y, 26, k, ry=18), c.e(x + 30, y - 24, 12, k, ry=9), c.l([(x + 14, y - 8), (x + 28, y - 22)], k, 11), c.l([(x - 20, y), (x - 46, y + 6)], k, 8), [c.l([(x + d, y + 10), (x + d, y + 30)], k, 7) for d in (-12, 10)], [c.p([(x - 16 + q * 10, y - 16), (x - 11 + q * 10, y - 27), (x - 6 + q * 10, y - 16)], YEL) for q in range(3)], c.e(x + 33, y - 27, 2, BK)) for i in range(5) for j in range(5) for x, y, k in [(54 + i * 102 + (j % 2) * 40 - 20, 54 + j * 102, ((70, 150, 70), (210, 90, 60), (110, 80, 160))[(i + j) % 3])]]; return c
def sea(): c = L((196, 210, 214), (150, 176, 190)); c.r(0, 260, 512, 512, (70, 108, 120)); [c.swoosh(280 + i * 26, mix((70, 108, 120), WH, .10 + .05 * (i % 3)), 9, 5, i, 2 + i % 3) for i in range(8)]; c.p([(0, 512), (0, 440), (200, 410), (512, 470), (512, 512)], (176, 154, 112)); c.r(376, 150, 400, 268, WH); c.r(376, 180, 400, 200, RED); c.r(376, 226, 400, 246, RED); c.r(370, 138, 406, 152, (60, 60, 66)); c.p([(370, 138), (388, 118), (406, 138)], RED); c.p([(330, 272), (350, 260), (430, 260), (460, 274)], (90, 84, 74)); [c.l([(x, y), (x + 9, y + 6), (x + 18, y)], (60, 60, 66), 2.5) for x, y in ((100, 90), (140, 120), (210, 76))]; return c
def town_pic(): c = L((236, 190, 130), (150, 110, 120)); [c.r(x, y, x + 60, 420, k) for x, y, k in ((0, 300, (90, 60, 56)), (62, 280, (110, 66, 56)), (124, 310, (84, 58, 56)), (360, 290, (100, 62, 54)), (422, 306, (84, 58, 56)), (470, 276, (110, 70, 60)))]; c.d.arc([130 * 2, 180 * 2, 382 * 2, 440 * 2], 180, 360, fill=(50, 70, 66), width=22); c.l([(90, 310), (430, 310)], (50, 70, 66), 11); [c.l([(x, 310), (x, 310 - 125 * math.sqrt(max(0, 1 - ((x - 256) / 126) ** 2)))], (50, 70, 66), 4) for x in range(146, 380, 20)]; c.r(0, 400, 512, 512, (84, 76, 90)); [c.swoosh(415 + i * 20, mix((84, 76, 90), (236, 190, 130), .35), 6, 3, i * 2, 3) for i in range(5)]; return c
def dogpic(): c = L((70, 86, 76), (36, 46, 42)); c.e(256, 520, 190, (150, 100, 54), ry=170); c.e(256, 250, 130, (176, 120, 66), ry=136); [c.p([(256 + k * 66, 150), (256 + k * 150, 90), (256 + k * 128, 220)], (110, 68, 36)) for k in (1, -1)]; c.e(256, 306, 70, (236, 206, 166), ry=62); c.e(256, 274, 25, BK, ry=17); [(c.e(256 + k * 50, 220, 15, BK), c.e(256 + k * 50 - 4, 215, 5, WH)) for k in (1, -1)]; c.e(256, 350, 18, (226, 96, 106), ry=28); c.r(160, 396, 352, 420, RED, 8); c.e(256, 428, 16, YEL); return c
def ship(): c = L((210, 200, 176), (160, 150, 130)); c.r(0, 340, 512, 512, (90, 100, 96)); c.p([(70, 300), (450, 290), (410, 370), (110, 370)], (60, 40, 34)); c.r(180, 220, 330, 300, (220, 212, 190)); c.r(230, 130, 270, 222, (40, 36, 36)); c.r(230, 150, 270, 166, RED); [c.e(258 + i * 26, 112 - i * 10, 16 + i * 6, mix((110, 104, 98), (210, 200, 176), i / 7)) for i in range(7)]; c.l([(110, 290), (110, 150)], (60, 40, 34), 6); c.l([(390, 290), (390, 160)], (60, 40, 34), 6); [c.swoosh(360 + i * 30, mix((90, 100, 96), WH, .2), 8, 6, i, 3) for i in range(5)]; return c
def abstract(a, b, d): return pattern((232, 226, 212), lambda c: (c.e(190, 200, 120, a), c.e(320, 300, 140, b), c.r(60, 360, 300, 400, d), c.l([(40, 470), (230, 250), (470, 440)], BK, 5), c.e(390, 110, 40, d)))
def livelaff(): c = L((238, 232, 220)); c.t(256, 130, 'Live.', 'kaushan-script', 110, (60, 60, 66)); c.t(256, 250, 'Laugh.', 'kaushan-script', 110, (60, 60, 66)); c.t(256, 370, 'Hadaway.', 'kaushan-script', 100, (60, 60, 66)); c.l([(120, 450), (392, 450)], (180, 150, 120), 4); return c
def family(seed, n=3):
    def g():
        c = L((150, 176, 190), (120, 140, 100)); R = random.Random(seed)
        for i in range(n): x = 256 + (i - (n - 1) / 2) * 130; y = 230 + R.uniform(-30, 50); hair = R.choice(((60, 40, 24), (30, 24, 22), (200, 160, 90), (150, 70, 30), (190, 190, 190))); c.e(x, y + 210, 84, R.choice(((60, 80, 130), (150, 50, 60), (70, 110, 80), (200, 180, 90))), ry=130); c.e(x, y - 14, 62, hair, ry=64); face(c, x, y, 54, R.choice(((240, 196, 160), (250, 208, 176), (196, 140, 100))))
        return c
    return g
def poster(t1, t2, a, b, sub, pic=None):
    def g(): c = L(a, b); c.rays(256, 300, mix(a, WH, .12), 14); pic and pic(c); c.t(256, 92, t1, 'bangers', 120, YEL, BK, 7, rot=3, fit=460, sh=(6, 7, BK)); c.t(256, 196 if pic is None else 412, t2, 'bangers', 96, WH, BK, 7, rot=3, fit=460, sh=(5, 6, BK)); c.t(256, 480, sub, 'lilita-one', 26, WH, BK, 3, fit=480); return c
    return g
def clock(): c = L((60, 40, 30)); c.e(256, 256, 250, (70, 44, 28)); c.e(256, 256, 226, (244, 240, 226)); [c.t(256 + 182 * math.sin(i * T / 12), 256 - 182 * math.cos(i * T / 12), str(i or 12), 'abril-fatface', 46, BK) for i in range(12)]; [c.l([(256 + r * math.sin(i * T / 60), 256 - r * math.cos(i * T / 60)) for r in (212, 220)], BK, 3) for i in range(60)]; c.l([(256, 256), (256 - 80, 256 - 60)], BK, 12); c.l([(256, 256), (256 + 40, 256 - 150)], BK, 8); c.e(256, 256, 12, BK); c.t(256, 330, 'Tick & Son', 'oleo-script', 28, (110, 90, 70)); return c
def calendar(): c = L((246, 244, 238)); c.im.paste(sea().im.resize((1024, 560)), (0, 0)); c.d = ImageDraw.Draw(c.im); c.t(256, 310, 'JANUARY', 'bebas-neue', 54, RED); [c.t(46 + (d + 4) % 7 * 70, 358 + (d + 4) // 7 * 28, str(d + 1), 'lilita-one', 22, RED if (d + 4) % 7 > 4 else BK) for d in range(31)]; c.e(46 + 70 * 2, 358 + 28 * 2, 16, None, o=(30, 60, 180), w=3); return c
def books(seed):
    def g():
        c = L((30, 24, 20)); R = random.Random(seed); cols = ((120, 24, 24), (24, 50, 90), (30, 80, 50), (190, 150, 60), (60, 40, 70), (220, 210, 190), (30, 30, 34), (170, 80, 30), (90, 120, 130)); names = ['HARD TIMES', 'PROPER PIES', 'DOGS', 'MINED OUT', 'A BRIDGE', 'FISHING', 'WOR GAME', 'KNIT ONE', 'FERRETS', 'THE TYKE', 'PIGEONS', 'RECIPES', 'RAIN', 'LOVE & CLARTS', 'ATLAS', 'BREAD', 'NETTIES', 'SHIPS']
        for row in range(2):
            x = 2; y0, y1 = row * 256, row * 256 + 256
            while x < 508: w = R.uniform(20, 46); col = R.choice(cols); ht = R.uniform(0, 46); c.r(x, y0 + ht, min(x + w - 2, 511), y1, col, 2); k = mix(col, WH if sum(col) < 400 else BK, .7); c.r(x, y0 + ht + 14, min(x + w - 2, 511), y0 + ht + 18, k); c.r(x, y1 - 22, min(x + w - 2, 511), y1 - 18, k); c.t(x + w / 2 - 1, (y0 + ht + y1) / 2, R.choice(names), R.choice(('bebas-neue', 'abril-fatface', 'lilita-one')), w * .55, k, rot=-90, fit=165) ; x += w
        return c
    return g
def tv(): c = L((20, 40, 110), (10, 16, 60)); c.rays(256, 200, (34, 60, 140), 18); c.e(256, 210, 60, (236, 190, 150)); face(c, 256, 210, 56); c.e(256, 400, 120, (60, 60, 70), ry=120); c.p([(236, 280), (276, 280), (262, 360), (250, 360)], RED); c.r(0, 380, 512, 440, RED); c.t(256, 410, 'BRIDGE CLOSED (AGAIN)', 'lilita-one', 38, WH, fit=490); c.r(0, 440, 512, 476, WH); c.t(256, 458, 'RAIN LATER. RAIN NOW, AS IT GOES.', 'lilita-one', 22, BK); c.t(90, 50, 'NE TELLY', 'bowlby-one', 26, WH); return c
def laptop(): c = L((40, 90, 120), (20, 40, 70)); c.r(60, 60, 452, 400, WH, 8); c.r(60, 60, 452, 92, (210, 214, 220), 8); c.t(256, 130, 'Gis A Job', 'pacifico', 46, (40, 90, 120)); [c.r(90, 180 + i * 44, 90 + w, 200 + i * 44, (200, 206, 214)) for i, w in enumerate((320, 290, 330, 210))]; c.r(320, 356, 430, 386, (60, 160, 90), 6); c.t(375, 371, 'APPLY', 'lilita-one', 18, WH); return c
def game(): c = L((120, 180, 220), (70, 110, 70)); c.r(0, 330, 512, 512, (90, 90, 96)); [c.r(x, 200, x + 70, 340, k) for x, k in ((0, (130, 70, 56)), (74, (150, 84, 62)), (360, (120, 66, 54)), (434, (146, 80, 60)))]; c.r(180, 370, 330, 440, (200, 30, 30), 16); c.r(206, 340, 304, 376, (40, 50, 60), 12); c.r(16, 16, 180, 30, BK); c.r(18, 18, 140, 28, (60, 200, 80)); c.t(430, 30, '£42.00', 'bebas-neue', 36, WH, BK, 3); return c
def tiles(a, b, n=8, off=0, rat=1, seed=1):
    def g():
        c = L(b); R = random.Random(seed); w = 512 / n; h = w * rat
        for j in range(int(512 / h)):
            for i in range(-1, n + 1): x = i * w + (w * off if j % 2 else 0); k = mix(a, (120, 120, 110), R.uniform(0, .10)); c.r(x + 2, j * h + 2, x + w - 2, (j + 1) * h - 2, k, 2)
        return c
    return g
def speckle(a, cols, n=3600, seed=3, big=3): return pattern(a, lambda c: (lambda R: [c.e(R.uniform(0, 512), R.uniform(0, 512), R.uniform(.6, big), R.choice(cols)) for _ in range(n)])(random.Random(seed)))
def lino(): c = L((196, 182, 150)); [(c.r(i * 128 + 3, j * 128 + 3, i * 128 + 125, j * 128 + 125, mix((196, 182, 150), (150, 130, 96), .25 * ((i + j) % 2))), c.p([(i * 128, j * 128 - 18), (i * 128 + 18, j * 128), (i * 128, j * 128 + 18), (i * 128 - 18, j * 128)], (120, 60, 44))) for i in range(5) for j in range(5)]; return c
def panel(name, f): 
    def g(): c = L((232, 232, 228)); f(c); c.t(100, 256, name, 'righteous', 34, (40, 40, 46), fit=170); return c
    return g
def washp(c): c.e(330, 256, 46, (210, 210, 206), o=(150, 150, 150), w=3); [c.t(330 + 64 * math.cos(i * T / 10), 256 + 62 * math.sin(i * T / 10), t, 'righteous', 11, (60, 60, 66)) for i, t in enumerate(('30', '40', '60', '90', 'WOOL', 'SPIN', 'RINSE', 'MUCK', 'KIT', 'OFF'))]; c.l([(330, 256), (330, 220)], RED, 5); c.r(420, 236, 492, 274, (20, 30, 24), 4); c.t(456, 255, '1:42', 'bebas-neue', 32, (120, 240, 120))
def ovenp(c): c.r(0, 190, 512, 322, (24, 24, 26)); c.r(206, 226, 306, 286, (6, 10, 8), 4); c.t(256, 256, '12:00', 'bebas-neue', 46, (240, 70, 40)); [(c.e(x, 256, 7, WH), [c.t(x + 48 * math.cos(a), 256 + 46 * math.sin(a), t, 'righteous', 12, WH) for a, t in ((-2.3, '1'), (-1.57, '3'), (-.8, '6'), (.6, '9'))]) for x in (350, 440)]
def microp(c): c.r(0, 0, 512, 512, (28, 28, 30)); c.r(60, 40, 452, 130, (6, 10, 8), 6); c.t(256, 85, '0:07', 'bebas-neue', 80, (90, 230, 180)); [(c.r(70 + i * 130, 170 + j * 74, 180 + i * 130, 230 + j * 74, (60, 60, 64), 6), c.t(125 + i * 130, 200 + j * 74, t, 'righteous', 30, WH, fit=90)) for (i, j), t in zip([(i, j) for j in range(4) for i in range(3)], ('1', '2', '3', '4', '5', '6', '7', '8', '9', 'PIE', '0', 'GAN'))]
def doormat(): c = L((120, 86, 50), (104, 74, 42)); R = random.Random(2); [c.l([(x, y), (x + R.uniform(-4, 4), y + R.uniform(-4, 4))], mix((120, 86, 50), (60, 40, 20), R.random() * .5), 2) for x, y in [(R.uniform(0, 512), R.uniform(0, 512)) for _ in range(3000)]]; c.r(20, 120, 492, 392, None, 4, (30, 24, 20), 9); c.t(256, 256, 'HOWAY IN', 'bowlby-one', 92, (30, 24, 20), fit=430); return c
def boxart(t, a, b, sub): return lambda: L(a, b, 'r').rays(256, 256, mix(a, WH, .15), 14).t(256, 210, t, 'chango', 90, WH, BK, 6, rot=5, fit=460, sh=(6, 7, BK)).t(256, 420, sub, 'lilita-one', 36, YEL, BK, 4, fit=460)
def keys(): c = L((26, 26, 28)); [c.r(8 + i * 36 + (j % 2) * 10, 150 + j * 44, 40 + i * 36 + (j % 2) * 10, 190 + j * 44, (52, 52, 56), 5) for i in range(14) for j in range(4)]; c.r(150, 326, 370, 362, (52, 52, 56), 5); return c
def phone(): c = L((30, 60, 120), (120, 40, 110)); c.t(256, 120, '04:20', 'bebas-neue', 130, WH); [c.r(70 + i * 100, 260 + j * 100, 140 + i * 100, 330 + j * 100, k, 16) for (i, j), k in zip([(i, j) for j in range(2) for i in range(4)], ((60, 180, 90), (230, 70, 60), (240, 180, 40), (60, 130, 230), (150, 80, 200), (240, 120, 60), (40, 40, 46), (230, 230, 230)))]; return c
def album(t, a, b): return lambda: L(a, b).e(256, 256, 170, mix(a, BK, .5)).e(256, 256, 120, b).e(256, 256, 60, a).t(256, 90, t, 'shrikhand', 64, WH, BK, 4, rot=-4, fit=460).t(256, 470, 'LIVE AT THE WELFARE CLUB', 'lilita-one', 24, WH)
def fusebox(): c = L((226, 226, 220)); c.r(40, 180, 472, 330, (40, 40, 44), 6); [(c.r(56 + i * 50, 196, 98 + i * 50, 314, (230, 230, 226), 3), c.r(66 + i * 50, 226 if i != 4 else 262, 88 + i * 50, 262 if i != 4 else 298, (30, 30, 34) if i else RED, 2), c.t(77 + i * 50, 362, t, 'lilita-one', 14, BK, fit=46)) for i, t in enumerate(('MAIN', 'LIGHTS', 'PLUGS', 'COOKER', '???', 'SHOWER', 'SHED', 'LOFT'))]; c.t(256, 120, 'DIVVENT TOUCH', 'bowlby-one', 40, RED); return c
ALL = dict(rug_a=persian((110, 22, 26), (28, 34, 60), (214, 184, 130)), rug_b=persian((30, 54, 66), (150, 60, 36), (222, 206, 168)), rug_c=stripe(((196, 188, 170), (120, 60, 50), (196, 188, 170), (60, 70, 80), (210, 160, 80)), (60, 16, 30, 22, 12), 1), rug_d=geo((60, 62, 66), (180, 176, 168), (120, 118, 114)),
    mat=doormat, cush_a=floral((226, 214, 186), ((170, 50, 60), (200, 110, 110), (220, 170, 60)), (80, 110, 70)), cush_b=check((180, 40, 40), (236, 228, 210)), cush_c=stripe(((40, 60, 90), (226, 220, 204)), (26, 26)), cush_d=geo((190, 150, 50), (230, 200, 110), (90, 80, 70)),
    bed_a=stripe(((70, 90, 120), (214, 214, 208), (110, 130, 156), (214, 214, 208)), (40, 20, 12, 20)), bed_b=floral((232, 222, 226), ((200, 90, 120), (170, 120, 170), (230, 180, 90)), (120, 150, 110), 40, .8, 7), bed_c=stars((30, 36, 70), ((240, 210, 90), (230, 230, 240), (110, 140, 220))), bed_d=check((90, 96, 104), (210, 208, 200), 10), bed_e=dino, bed_f=stripe(((24, 24, 26), (226, 226, 222)), (64, 64)), bed_g=geo((120, 150, 140), (200, 212, 200), (80, 110, 106)),
    sea=sea, bridge=town_pic, dog=dogpic, ship=ship, abst_a=abstract((190, 90, 60), (70, 110, 120), (220, 170, 70)), abst_b=abstract((60, 70, 90), (200, 190, 170), (150, 60, 50)), laugh=livelaff, fam_a=family(1), fam_b=family(5, 2), fam_c=family(9, 4), fam_d=family(12, 1),
    post_box=poster('RADGE NIGHT', 'KNUCKLES v THE VICAR', (150, 20, 20), (40, 8, 8), 'SAT 8PM. BRACK SPORTS HALL. NEE REFUNDS.', lambda c: [(c.e(180 + k * 150, 260, 66, RED if k else (30, 60, 160)), c.r(150 + k * 150, 300, 210 + k * 150, 350, WH, 8), c.e(180 + k * 150 + (40 if not k else -40), 240, 26, RED if k else (30, 60, 160))) for k in (0, 1)]), post_band=poster('THE MINGIN’', 'SPLIT UP TOUR', (40, 120, 110), (20, 30, 60), 'Supported by the one from the other band'), post_car=poster('MODDED', 'LOUD PIPES, CHEAP INSURANCE', (230, 120, 20), (90, 20, 20), 'Free poster. Cost us 40p.', lambda c: (c.r(90, 250, 420, 330, (20, 60, 160), 30), c.r(160, 200, 340, 270, (20, 30, 50), 24), [c.e(x, 332, 34, BK) for x in (160, 350)], [c.e(x, 332, 18, (180, 180, 184)) for x in (160, 350)])), post_ball=poster('BRACK TOON', 'WE ARE STAYING UP', (24, 24, 28), (80, 80, 86), 'Probably', lambda c: (c.e(256, 270, 80, WH), [c.p([(256 + 80 * .9 * math.cos(a + q) * k, 270 + 80 * .9 * math.sin(a + q) * k) for q, k in ((-.25, .8), (0, 1), (.25, .8), (.15, .5), (-.15, .5))], BK) for a in [i * T / 5 for i in range(5)]], c.e(256, 270, 20, BK))),
    clock=clock, calendar=calendar, books_a=books(1), books_b=books(2), tv=tv, laptop=laptop, game=game, tile_w=tiles((232, 230, 222), (170, 166, 156), 4, .5, .5), tile_g=tiles((96, 130, 116), (200, 196, 184), 8), tile_sq=tiles((226, 220, 200), (160, 150, 136), 4), lino=lino, work_a=speckle((60, 58, 56), ((110, 106, 100), (30, 30, 30), (150, 140, 130))), work_b=speckle((206, 196, 176), ((170, 150, 120), (230, 224, 210), (140, 120, 100))),
    wash=panel('Clattern', washp), oven=panel('Het Up', ovenp), micro=panel('', microp), jigsaw=boxart('1000 BITS', (60, 130, 180), (30, 60, 110), 'One’s missing'), board=boxart('FLATTEN!', (210, 60, 40), (110, 20, 30), 'The falling-out game'), keys=keys, phone=phone, album_a=album('Mackem Mick', (200, 120, 40), (90, 30, 40)) if False else album('Coal Porter', (200, 120, 40), (90, 30, 40)), album_b=album('Ethel & the Stotts', (70, 60, 140), (30, 130, 130)), fusebox=fusebox)
NAMES = list(ALL); assert len(NAMES) <= 64, len(NAMES)
def uv(n): i = NAMES.index(n); x, y = i % N, i // N; e = .5 / (N * Z); return (x / N + e, 1 - (y + 1) / N + e, (x + 1) / N - e, 1 - y / N - e)
if __name__ == '__main__':
    print(len(NAMES)); im = Image.new('RGB', (N * Z, N * Z), (128, 128, 128))
    for i, n in enumerate(NAMES): im.paste(ALL[n]().im.resize((Z, Z), Image.LANCZOS), (i % N * Z, i // N * Z))
    im.save('/tmp/home.png'); im.save('../../../Assets/HardGraft/Resources/Plant/home.jpg', quality=92); im.resize((2048, 2048), Image.LANCZOS).save('/tmp/home_s.jpg', quality=90)
