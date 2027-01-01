"""Print for the insides of shops, and for SPANNERS the hardware chain: offers, posters, notices, hanging signs, cartons, packets. Eight by eight like goods_art.py; saved as Resources/Plant/shop.jpg.
All our own names and jokes (Docs/CANON.md)."""
import math, random
from PIL import Image
from goods_art import *
NAVY, ORG, TEAL, PUR, GRN = (18, 30, 62), (236, 110, 20), (20, 120, 126), (74, 30, 110), (24, 104, 56)
INK = (38, 34, 32)
def offer(a, b, top, big, foot, ink=WH, fo='alfa-slab-one'):
    def f():
        c = L(a, mix(a, BK, .18)); c.rays(256, 236, mix(a, WH, .10), 18); c.r(0, 0, 512, 86, b); c.t(256, 44, top, 'lilita-one', 48, mix(a, BK, .55) if sum(b) > 420 else WH, fit=460); c.t(256, 244, big, fo, 210, ink, mix(a, BK, .6), 8, rot=5, sh=(7, 9, mix(a, BK, .6)), fit=462); c.r(0, 418, 512, 512, mix(a, BK, .55)); c.t(256, 464, foot, 'lilita-one', 36, WH, fit=470); return c
    return f
def paperpage(c=(238, 235, 224)):
    q = L(c, mix(c, (190, 180, 150), .22)); return q
def notice(head, lines, a=RED, foot=None):
    def f():
        c = paperpage(); c.r(0, 0, 512, 104, a); c.t(256, 54, head, 'bowlby-one', 56, WH, fit=470); n = len(lines)
        for i, t in enumerate(lines): c.t(256, 150 + (i + .5) * (300 / n), t, 'lilita-one', min(58, 250 / n), INK, fit=460)
        foot and c.t(256, 484, foot, 'righteous', 22, INK, fit=470); return c
    return f
def hours():
    c = L((24, 26, 30)); c.r(14, 14, 498, 498, None, 14, (214, 190, 120), 5); c.t(256, 74, "We’re open", 'pacifico', 72, (236, 214, 150))
    for i, (d, h) in enumerate((('Monday', '8 - 6'), ('Tuesday', '8 - 6'), ('Wednesday', 'half day'), ('Thursday', '8 - 6'), ('Friday', '8 - 7'), ('Saturday', '9 - 5'), ('Sunday', 'knock'))): c.t(150, 158 + i * 44, d, 'righteous', 30, WH); c.t(376, 158 + i * 44, h, 'righteous', 30, (236, 214, 150))
    c.t(256, 474, 'or when the match is off', 'kaushan-script', 28, (180, 176, 166)); return c
def cards():
    c = L((150, 108, 66), (132, 92, 54)); R = random.Random(5)
    for i, (t, u) in enumerate((('MAN & VAN', 'nee stairs'), ('LOST: FERRET', 'answers to Keith'), ('PIANO', 'you shift it'), ('ROOM TO LET', 'bring a bed'), ('DOG WALKER', 'big ones extra'), ('SOFA, FREE', 'dinnit ask'))):
        x, y = 135 + (i % 2) * 242, 92 + (i // 2) * 164; col = ((246, 242, 226), (250, 226, 120), (206, 228, 244), (244, 206, 214))[i % 4]; a = R.uniform(-4, 4); k = L(col); im = k.im.crop((0, 0, 216 * K, 142 * K)).convert('RGBA').rotate(a, Image.BICUBIC, expand=True); c.im.paste(im, (int(x * K - im.width / 2), int(y * K - im.height / 2)), im); c.t(x, y - 24, t, 'lilita-one', 34, INK, rot=a, fit=196); c.t(x, y + 26, u, 'kaushan-script', 30, (60, 60, 110), rot=a, fit=190); c.e(x, y - 62, 7, RED)
    return c
def staff():
    c = L((30, 60, 120), (16, 34, 78)); c.t(256, 58, 'STAFF MEMBER', 'bowlby-one', 46, WH, fit=440); c.t(256, 112, 'of the month', 'pacifico', 44, YEL); c.r(126, 158, 386, 406, CRM, 6, (214, 180, 90), 10); face(c, 256, 290, 84); c.p([(176, 236), (256, 180), (340, 236), (330, 222), (256, 168), (184, 222)], (90, 60, 30)); c.t(256, 456, 'Nobody', 'kaushan-script', 52, WH); return c
def man(c, x, y, s, col, run=True):
    """somebody going the other way in a hurry"""
    c.e(x + s * .16, y - s * .40, s * .095, col); w = s * .12; [c.l([(x + a * s, y + b * s) for a, b in p], col, w) for p in (((.08, -.26), (-.04, .04)), ((-.04, .04), (.16, .20), (.10, .44)), ((-.04, .04), (-.18, .22), (-.38, .24)), ((.07, -.22), (.26, -.10), (.38, -.20)), ((.06, -.22), (-.16, -.20), (-.24, -.02)))]
def exit_(): c = L((10, 116, 66)); c.r(300, 90, 470, 440, (240, 250, 244), 4); c.r(330, 120, 470, 440, (10, 116, 66)); man(c, 208, 270, 330, (240, 250, 244)); return c
def wet():
    c = L((250, 204, 20), (240, 184, 10)); c.p([(256, 60), (440, 372), (72, 372)], BK); c.p([(256, 100), (406, 354), (106, 354)], (250, 204, 20)); c.e(262, 190, 20, BK); [c.l(p, BK, 20) for p in ([(254, 216), (230, 272)], [(230, 272), (290, 296), (330, 262)], [(230, 272), (200, 320)], [(250, 226), (300, 222), (322, 196)])]; c.l([(170, 338), (340, 338)], BK, 8); c.t(256, 428, 'WET FLOOR', 'bowlby-one', 62, BK, fit=470); c.t(256, 484, 'aye, still', 'lilita-one', 30, BK); return c
def fire(): c = L((196, 20, 24)); c.r(200, 150, 300, 420, WH, 34); c.r(226, 108, 274, 156, WH); c.l([(250, 116), (330, 120), (344, 220)], WH, 14); c.p([(330, 220), (360, 220), (372, 270), (318, 270)], WH); [c.p([(x, 470), (x - 24, 420), (x, 360), (x + 24, 420)], WH) for x in (110, 146, 400, 436)]; c.t(256, 52, 'FIRE', 'bowlby-one', 60, WH); return c
def aid(): c = L((20, 122, 62)); c.r(206, 90, 306, 400, WH); c.r(101, 195, 411, 295, WH); c.t(256, 460, 'FIRST AID', 'lilita-one', 50, WH); return c
def dept(rows, a, b=WH):
    """three hanging signs to a square, one over another"""
    def f():
        c = L(a)
        for i, t in enumerate(rows): y = 170.67 * i; c.r(0, y, 512, y + 170.67, mix(a, BK, .10 * (i % 2))); c.r(0, y + 150, 512, y + 170.67, b if sum(b) < 700 else YEL); c.t(256, y + 76, t, 'bowlby-one', 82, WH, fit=460)
        return c
    return f
# ---- posters
def p_bean(): c = L((246, 190, 60), (230, 120, 30)); c.rays(256, 320, (250, 206, 96), 18); mug(c, 250, 330, 230, (40, 80, 150)); c.t(256, 74, 'PUT THE', 'chango', 54, WH, (120, 40, 10), 6); c.t(256, 146, 'KETTLE ON', 'chango', 76, WH, (120, 40, 10), 7, fit=470); return c
def p_fest(): c = L((40, 20, 70), (190, 60, 90)); [star(c, x, y, 7, (250, 230, 160)) for x, y in ((60, 60), (440, 90), (120, 150), (400, 190), (300, 40))]; c.p([(0, 400), (120, 330), (220, 390), (330, 310), (430, 370), (512, 330), (512, 512), (0, 512)], (16, 10, 30)); c.t(256, 120, 'BRACK', 'rammetto-one', 100, (250, 220, 120)); c.t(256, 212, 'FOLK NEET', 'rammetto-one', 62, WH, fit=460); c.t(256, 290, 'Accordions. Loads of them.', 'kaushan-script', 36, WH, fit=440); c.t(256, 456, 'SAT, THE GREEN, IF DRY', 'bebas-neue', 46, (250, 220, 120)); return c
def p_lost(): c = paperpage(); c.t(256, 62, 'LOST CAT', 'bowlby-one', 78, INK, fit=470); c.r(96, 116, 416, 356, (120, 130, 130)); c.e(256, 262, 74, (220, 130, 50), ry=66); [c.p([(256 + k * 66, 236), (256 + k * 54, 158), (256 + k * 14, 206)], (220, 130, 50)) for k in (1, -1)]; [c.e(256 + k * 28, 250, 11, (190, 220, 90)) for k in (1, -1)]; c.e(256, 276, 7, (90, 40, 40)); [c.l([(256 + k * 18, 284), (256 + k * 92, 276 + j * 12)], WH, 2) for k in (1, -1) for j in range(3)]; c.t(256, 402, 'Gary. Ginger. Bites.', 'lilita-one', 42, INK, fit=470); c.t(256, 458, 'No reward, just warning you', 'kaushan-script', 30, (150, 20, 20), fit=460); return c
def dog(c, x, y, r, a=(176, 116, 62), b=(110, 66, 34)): c.e(x, y, r, a, ry=r * .94); [c.e(x + k * r * .95, y - r * .06, r * .30, b, ry=r * .62) for k in (1, -1)]; c.e(x, y + r * .38, r * .50, (236, 204, 160), ry=r * .39); c.e(x, y + r * .15, r * .18, BK, ry=r * .12); [c.e(x + k * r * .36, y - r * .20, r * .10, BK) for k in (1, -1)]; c.e(x, y + r * .72, r * .15, (226, 90, 100), ry=r * .20)
def p_dog(): c = L((60, 30, 100), (130, 50, 130)); c.e(256, 300, 190, (246, 200, 70)); dog(c, 256, 300, 138); c.t(256, 72, 'WHO’S A GOOD', 'titan-one', 56, WH, fit=470); c.t(256, 472, 'CUSTOMER?', 'titan-one', 72, YEL, (60, 20, 80), 6, fit=470); return c
def p_wash(): c = L((20, 130, 140), (10, 80, 96)); bubbles(c, 40, 8, (120, 200, 204), y0=170, y1=430, r1=30); dog(c, 256, 310, 120); [c.e(x, y, r, WH) for x, y, r in ((180, 210, 40), (236, 184, 50), (300, 190, 46), (344, 222, 36))]; c.t(256, 70, 'FULL GROOM', 'bowlby-one', 62, WH, fit=470); c.t(256, 126, 'he’ll sulk, he’ll get over it', 'kaushan-script', 32, YEL, fit=470); c.t(256, 474, 'BOOK AT THE TILL', 'righteous', 36, WH); return c
def p_grow(): c = L((14, 50, 30), (40, 110, 50)); c.rays(256, 90, (60, 130, 60), 16); c.e(256, 90, 54, (250, 230, 140)); [leaf(c, 256, 400, 150, a, (110, 190, 80)) for a in (-.5, -1.05, -1.57, -2.09, -2.64)]; c.l([(256, 400), (256, 460)], (110, 190, 80), 10); c.t(256, 206, 'LET THERE', 'alfa-slab-one', 62, WH, fit=440); c.t(256, 266, 'BE LAMPS', 'alfa-slab-one', 72, YEL, fit=460); c.t(256, 484, 'Tomatoes love them', 'lilita-one', 30, WH); return c
def p_car(): c = L((20, 22, 28), (70, 10, 16)); c.p([(0, 330), (512, 290), (512, 340), (0, 384)], RED); c.e(150, 360, 54, BK); c.e(150, 360, 34, (190, 194, 200)); c.e(370, 360, 54, BK); c.e(370, 360, 34, (190, 194, 200)); c.p([(50, 350), (70, 296), (160, 280), (216, 232), (330, 232), (390, 284), (462, 300), (470, 352)], (220, 226, 232)); c.p([(182, 282), (224, 246), (264, 246), (264, 284)], (30, 40, 56)); c.p([(276, 284), (276, 246), (324, 246), (364, 286)], (30, 40, 56)); c.t(256, 86, 'LOUDER.', 'bungee', 100, WH, fit=460); c.t(256, 160, 'LOWER.', 'bungee', 72, RED); c.t(256, 458, 'Your neighbours will love it', 'kaushan-script', 36, WH, fit=470); return c
def p_tool(): c = L((246, 186, 20), (236, 150, 10)); c.p([(70, 380), (300, 150), (340, 190), (110, 420)], (120, 70, 30)); c.p([(270, 120), (330, 80), (420, 170), (380, 230), (340, 190), (300, 150)], (70, 74, 80)); c.l([(150, 130), (380, 400)], (150, 156, 164), 34); c.e(140, 118, 46, (150, 156, 164)); c.e(120, 98, 26, (244, 180, 20)); c.t(256, 52, 'DO IT', 'bowlby-one', 60, BK); c.t(256, 470, 'YERSEL', 'bowlby-one', 90, BK, fit=460); return c
def p_lotto(): c = L((30, 60, 170), (110, 30, 140)); c.t(256, 90, 'It could be', 'pacifico', 66, WH); [(c.e(x, y, 52, col), c.e(x, y, 34, WH), c.t(x, y, str(n), 'bowlby-one', 40, BK)) for x, y, n, col in ((110, 240, 4, RED), (256, 210, 42, YEL), (402, 240, 7, (60, 180, 80)), (180, 346, 19, (240, 120, 30)), (332, 346, 33, (60, 160, 230)))]; c.t(256, 456, 'SOMEBODY ELSE', 'bowlby-one', 56, YEL, fit=470); return c
# ---- cartons: one colour of ink on brown board
def carton(name, sub, ink=(60, 40, 24), up=True):
    def f():
        c = L((178, 134, 88), (166, 122, 76)); c.r(26, 110, 486, 300, None, 6, ink, 7); c.t(256, 180, name, 'bowlby-one', 78, ink, fit=430); c.t(256, 256, sub, 'lilita-one', 40, ink, fit=420)
        if up: [(c.l([(x, 470), (x, 372)], ink, 12), c.p([(x - 30, 388), (x, 340), (x + 30, 388)], ink)) for x in (90, 160)]; c.l([(50, 486), (200, 486)], ink, 10); c.p([(360, 350), (440, 350), (424, 420), (408, 436), (408, 470), (430, 482), (370, 482), (392, 470), (392, 436), (376, 420)], ink)
        return c
    return f
# ---- hardware
def pack(a, b, name, name2, sub, pic=None, fo='bowlby-one', ink=WH):
    def f(): c = L(a, mix(a, BK, .25)); c.r(0, 0, 512, 18, b); c.t(256, 92, name, fo, 92, ink, fit=456); c.t(256, 182, name2, fo, 92, b, fit=456); pic and pic(c); c.r(0, 440, 512, 512, b); c.t(256, 477, sub, 'lilita-one', 38, mix(a, BK, .5), fit=470); return c
    return f
def screw(c, x, y, s, a, col=(214, 186, 110)):
    ca, sa = math.cos(a), math.sin(a); R = lambda u, v: (x + u * ca - v * sa, y + u * sa + v * ca); c.p([R(-s, -.11 * s), R(s * .7, -.07 * s), R(s, 0), R(s * .7, .07 * s), R(-s, .11 * s)], col); c.p([R(-s * 1.16, -.26 * s), R(-s * .9, -.11 * s), R(-s * .9, .11 * s), R(-s * 1.16, .26 * s)], mix(col, WH, .3)); [c.l([R(-s * .8 + i * s * .16, -.14 * s), R(-s * .72 + i * s * .16, .14 * s)], mix(col, BK, .4), s * .035) for i in range(10)]
def screws(c): [screw(c, x, y, 54, a) for x, y, a in ((120, 300, .3), (256, 330, -.5), (390, 300, .8), (180, 388, -.2), (330, 396, .4))]
def nails(c): [(c.l([(x, y), (x + 90 * math.cos(a), y + 90 * math.sin(a))], (190, 194, 200), 9), c.e(x, y, 13, (214, 218, 222))) for x, y, a in ((90, 270, .6), (200, 260, 1.1), (300, 380, -.7), (370, 260, .9), (150, 400, -.3), (420, 400, -2.4))]
def lock(c): c.r(176, 300, 336, 420, (214, 176, 70), 18); c.d.arc([200 * K, 226 * K, 312 * K, 374 * K], 180, 360, fill=(190, 194, 200), width=20 * K); c.e(256, 350, 16, BK); c.r(249, 352, 263, 390, BK)
def bulb(c): [c.l([(256 + 92 * math.cos(a), 326 + 92 * math.sin(a)), (256 + 116 * math.cos(a), 326 + 116 * math.sin(a))], (255, 236, 150), 9) for a in (2.6, 3.0, 3.4, .5, .1, -.3)]; c.e(256, 320, 66, (255, 244, 190)); c.r(228, 374, 284, 426, (170, 174, 180), 6)
def tool(kind):
    def f(c):
        g, o = (160, 166, 174), ORG
        if kind == 'drill': c.r(130, 250, 330, 320, o, 24); c.r(330, 268, 380, 302, BK); c.l([(380, 285), (440, 285)], g, 12); c.p([(190, 310), (262, 310), (246, 400), (174, 400)], BK); c.r(150, 392, 270, 430, o, 10)
        if kind == 'saw': c.p([(190, 260), (460, 330), (460, 350), (190, 400)], g); [c.p([(190 + i * 18, 400 - i * 3.3), (199 + i * 18, 410 - i * 3.3), (208 + i * 18, 397 - i * 3.3)], (244, 246, 250)) for i in range(15)]; c.r(70, 250, 200, 410, o, 30); c.r(108, 290, 166, 370, NAVY, 20)
        if kind == 'glove': c.r(190, 300, 330, 430, YEL, 30); [c.r(192 + i * 35, 230, 222 + i * 35, 330, YEL, 14) for i in range(4)]; c.l([(186, 380), (140, 320)], YEL, 30)
        if kind == 'grass': c.r(0, 380, 512, 440, (60, 40, 24)); [c.p([(i * 13, 384), (i * 13 + 5, 384 - 60 - 50 * math.sin(i * 1.7) ** 2), (i * 13 + 11, 384)], (70, 160 + i % 4 * 14, 50)) for i in range(40)]
        if kind == 'slug': c.e(256, 350, 130, (120, 130, 60), ry=36); c.e(366, 326, 40, (120, 130, 60)); [(c.l([(374 + k * 14, 300), (384 + k * 26, 260)], (120, 130, 60), 7), c.e(384 + k * 26, 258, 9, WH)) for k in (-1, 1)]; c.l([(150, 260), (360, 430)], RED, 20)
        if kind == 'brick': [c.r(40 + (j % 2) * 50 + i * 108, 250 + j * 46, 40 + (j % 2) * 50 + i * 108 + 98, 288 + j * 46, (186, 86, 56), 3) for j in range(4) for i in range(-1, 5)]; c.e(256, 330, 50, (210, 208, 200), ry=42)
    return f
ALL = dict(
    half=offer(RED, YEL, 'DEAD GOOD', '½ PRICE', 'While it lasts, which it won’t', YEL), three=offer((20, 90, 190), YEL, 'FILL YER BOOTS', '3 FOR 2', 'Cheapest one’s on us', WH), quid=offer((250, 200, 20), RED, 'A QUID A POP', '£1', 'Aye, really', RED), newin=offer((20, 140, 80), WH, 'JUST LANDED', 'NEW!', 'Ask us owt about it', WH), clear=offer((230, 90, 20), BK, 'GOT TO GAN', 'SALE', 'Last few. Nee swaps.', WH), twofer=offer((150, 30, 110), YEL, 'DEAL, MAN', '2 FOR £3', 'Mix and match', YEL),
    hours=hours, licence=notice('LICENSED', ('No ID', 'No sale', 'No crying'), NAVY, 'Brack Council ref. lost in the post'), cctv=notice('SMILE', ('You’re on', 'the telly'), (20, 20, 24), 'Cameras in use. Some of them work.'), nocash=notice('BE NICE', ('Our staff are', 'somebody’s bairns'), TEAL), cards=cards, staff=staff, exit=exit_, wet=wet, fire=fire, aid=aid, staffonly=notice('STAFF ONLY', ('Unless you’re', 'carrying cake'), BK), refund=notice('REFUNDS', ('Receipt,', 'a good story,', 'or both'), PUR),
    d_pet=dept(('SCRAN', 'TREATS', 'BEDS'), PUR), d_food=dept(('FOOD', 'HOUSE', 'BOOZE'), (160, 20, 26)), d_grow=dept(('FEED', 'LIGHTS', 'POTS'), (20, 70, 42)), d_car=dept(('TYRES', 'BODY', 'NOISE'), (20, 22, 28), RED), d_tool=dept(('HAND TOOLS', 'POWER TOOLS', 'GARDEN'), (20, 40, 84), (246, 180, 20)), d_tool2=dept(('FIXINGS', 'TIMBER', 'KEYS CUT'), (20, 40, 84), (246, 180, 20)), d_all=dept(('CHILLED', 'TILLS', 'OFFERS'), (160, 20, 26)),
    p_bean=p_bean, p_fest=p_fest, p_lost=p_lost, p_dog=p_dog, p_wash=p_wash, p_grow=p_grow, p_car=p_car, p_tool=p_tool, p_lotto=p_lotto,
    ct_crisp=carton('GANNIN CRISPY', '48 BAGS, MOSTLY AIR', (150, 20, 30)), ct_cola=carton('BRACK COLA', '24 CANS', (150, 20, 30)), ct_bean=carton('HADAWAY BEANS', '24 TINS', (14, 90, 100)), ct_pet=carton('BARK & SCRAN', 'HEAVY. LIFT WITH YER KNEES', (70, 30, 100)), ct_tool=carton('SPANNERS', 'MIXED BITS', (20, 40, 84)), ct_grow=carton('B&THC', 'KEEP DRY. EVENTUALLY WET.', (20, 80, 40)), ct_plain=carton('FRAGILE', 'OH WELL', (60, 40, 24)),
    screws=pack((20, 40, 84), YEL, 'SCREW', 'LOOSE', '200 wood screws', screws), nails=pack((20, 40, 84), YEL, 'TOUGH', 'AS NAILS', '1 kg, they’re nails', nails), plugs=pack((150, 26, 24), WH, 'WALL', 'PLUGS', '100, you’ll need two', screws), padlock=pack((24, 26, 30), YEL, 'NOT THE DAY', 'PAL', 'Heavy padlock', lock), bulbs=pack((30, 100, 160), YEL, 'BRIGHT', 'IDEA', '2 x bulbs, bayonet', bulb), drillbox=pack((28, 30, 34), ORG, 'BODGERS', '18V', 'Cordless drill, one battery', tool('drill')), sawcard=pack(NAVY, ORG, 'SEE', 'SAW', 'Hand saw, 22 inch', tool('saw')), gloves=pack((40, 90, 50), YEL, 'GIZ', 'A HAND', 'Rigger gloves', tool('glove')), seed=pack((60, 140, 70), YEL, 'GREENER', 'OWER HERE', 'Grass seed, covers a bit', tool('grass')), slug=pack((220, 110, 30), WH, 'SLUG', 'OFF', 'Keep off bairns and dogs', tool('slug')), filler=pack((220, 216, 204), RED, 'FILL', 'YER BOOTS', 'Ready mixed filler', tool('brick'), ink=NAVY),
    squirt=pack((16, 50, 130), YEL, 'SHIFT', 'YA BUGGA', 'Frees owt that’s stuck'), glue=pack((196, 30, 30), YEL, 'STUCK', 'FAST', 'Not for fingers'), sealant=pack((236, 236, 230), (30, 110, 180), 'BATHROOM', 'CAULK', 'White, for now', ink=NAVY), gaffer=pack((40, 42, 46), YEL, 'GAFFER’S', 'ORDERS', '50 m of tape'), weed=pack((30, 90, 40), (250, 120, 20), 'WEEDS?', 'NEE WEEDS', 'Makes up 30 litres'), matty=lambda: (lambda c: (c.r(16, 16, 496, 496, None, 4, (70, 52, 34), 12), c.t(256, 190, 'WIPE', 'bowlby-one', 130, (44, 34, 26)), c.t(256, 330, 'YER FEET', 'bowlby-one', 92, (44, 34, 26), fit=430))[-1])(L((126, 94, 58))), sale_wob=offer((250, 210, 30), RED, 'PSST', 'LOOK!', 'This one. Here.', RED))
NAMES = list(ALL); assert len(NAMES) <= 64, len(NAMES)
def tint(n, _c={}):
    if n not in _c: import numpy as np; a = np.asarray(ALL[n]().im.resize((32, 32)))[26:31, 1:31].reshape(-1, 3); _c[n] = tuple(round(float((np.median(a, 0)[i] / 255) ** 2.2), 4) for i in range(3))
    return _c[n]
def uv(n): i = NAMES.index(n); x, y = i % N, i // N; e = .5 / (N * Z); return (x / N + e, 1 - (y + 1) / N + e, (x + 1) / N - e, 1 - y / N - e)
if __name__ == '__main__':
    print(len(NAMES)); im = Image.new('RGB', (N * Z, N * Z), (128, 128, 128))
    for i, n in enumerate(NAMES): q = ALL[n](); q = q if hasattr(q, 'im') else print('not a label', n) or L(BK); im.paste(q.im.resize((Z, Z), Image.LANCZOS), (i % N * Z, i // N * Z))
    im.save('/tmp/shop.png'); im.save('../../../Assets/HardGraft/Resources/Plant/shop.jpg', quality=92); im.resize((2048, 2048), Image.LANCZOS).save('/tmp/shop_s.jpg', quality=88)
