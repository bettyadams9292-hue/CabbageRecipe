#!/usr/bin/env python3
"""Netro's own signs, in one picture: Assets/HardGraft/Resources/World/NetroSigns.png. Drawn from scratch: our name, letter shapes, colours and map.

The layout (pixels, 4096 square) is repeated in Scripts/Game/Netro/NetroSigns.cs. Type: Archivo (SIL Open Font Licence).
"""
import os, math
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..')
F = lambda w, s, n=False: ImageFont.truetype('%s/archivo%s-%d.ttf' % (HERE, '-narrow' if n else '', w), s)
ORANGE, INK, CREAM, TEAL, WHITE, GREY = (232, 96, 28), (19, 23, 36), (237, 231, 217), (15, 127, 134), (250, 248, 243), (107, 112, 120)
S = 4096; im = Image.new('RGB', (S, S), INK); d = ImageDraw.Draw(im)

def logo(x, y, s, disc=ORANGE, mark=WHITE):
    """The mark: a disc with an N whose slant runs on past both uprights, like a line through a station."""
    k = 4; q = Image.new('L', (s * k, s * k), 0); a = ImageDraw.Draw(q); a.ellipse([0, 0, s * k - 1, s * k - 1], fill=255); im.paste(disc, (x, y), q.resize((s, s), Image.LANCZOS))
    q = Image.new('L', (s * k, s * k), 0); a = ImageDraw.Draw(q); u = s * k / 100; w = 11 * u
    a.rectangle([27 * u, 27 * u, 27 * u + w, 75 * u], fill=255); a.rectangle([62 * u, 25 * u, 62 * u + w, 73 * u], fill=255)
    a.polygon([(15 * u, 20 * u), (30 * u, 20 * u), (85 * u, 80 * u), (70 * u, 80 * u)], fill=255); im.paste(mark, (x, y), q.resize((s, s), Image.LANCZOS))
def fit(t, w, s, wt=800, n=False):
    while F(wt, s, n).getlength(t) > w: s -= 2
    return F(wt, s, n)
def text(x, y, t, f, c, a='lm'): d.text((x, y), t, font=f, fill=c, anchor=a)

LOOP = ['Brack Central', 'Tanner Road', 'Market Square', 'Canal Docks', 'Ironbridge', 'Kingsbarrow', 'Hetton Heap', 'Enterprise Park', 'Crown Heights', 'Northgate', 'Kielder', 'Burn Dene', 'Kirk Lane']
CROSS = ['South Bank', 'Kirk Lane', 'Brack Central', 'High Street', 'Tanner Road', 'Riverside', 'Neon Mile', 'Deep Line']
# ---- name boards: 2048 x 176, two across, six down
NAMES = ['Ironbridge', 'Kingsbarrow', 'Hetton Heap', 'Enterprise Park', 'Crown Heights', 'Northgate', 'Kielder', 'Burn Dene', 'Kirk Lane', 'Brack Central', 'South Bank', 'Netro']
for i, n in enumerate(NAMES):
    x, y = (i % 2) * 2048, i // 2 * 176; d.rectangle([x, y, x + 2047, y + 175], fill=INK); both = n in CROSS and n in LOOP
    if both: d.rectangle([x, y + 150, x + 2047, y + 162], fill=ORANGE); d.rectangle([x, y + 163, x + 2047, y + 175], fill=TEAL)
    else: d.rectangle([x, y + 150, x + 2047, y + 175], fill=TEAL if n == 'South Bank' else ORANGE)
    logo(x + 34, y + 18, 114); text(x + 190, y + 76, n, F(800, 122), WHITE)
# ---- the network map: 2048 x 1280 at (0, 1056)
X0, Y0 = 0, 1056; d.rectangle([X0, Y0, X0 + 2047, Y0 + 1279], fill=WHITE); d.rectangle([X0, Y0, X0 + 2047, Y0 + 120], fill=INK); logo(X0 + 28, Y0 + 14, 92); text(X0 + 146, Y0 + 60, 'Netro network', F(800, 66), WHITE); text(X0 + 2016, Y0 + 60, 'Every train, every day, till late', F(500, 36), CREAM, 'rm')
def path(pts, c, w=26, r=70):
    """Lines with round corners, drawn big and brought down."""
    o = [pts[0]]
    for a, b, e in zip(pts, pts[1:], pts[2:]):
        u = ((a[0]-b[0]), (a[1]-b[1])); v = ((e[0]-b[0]), (e[1]-b[1])); lu, lv = math.hypot(*u), math.hypot(*v); q = min(r, lu / 2, lv / 2); p0 = (b[0]+u[0]/lu*q, b[1]+u[1]/lu*q); p1 = (b[0]+v[0]/lv*q, b[1]+v[1]/lv*q)
        for k in range(17): t = k / 16; o.append(((1-t)**2*p0[0]+2*t*(1-t)*b[0]+t*t*p1[0], (1-t)**2*p0[1]+2*t*(1-t)*b[1]+t*t*p1[1]))
    o.append(pts[-1]); k = 3; q = Image.new('L', (2048 * k, 1280 * k), 0); a = ImageDraw.Draw(q); P = [((x) * k, (y) * k) for x, y in o]; a.line(P, fill=255, width=w * k, joint='curve')
    for p in P: a.ellipse([p[0] - w * k / 2, p[1] - w * k / 2, p[0] + w * k / 2, p[1] + w * k / 2], fill=255)
    im.paste(c, (X0, Y0), q.resize((2048, 1280), Image.LANCZOS))
AT = {'Kirk Lane': (430, 800), 'Brack Central': (660, 800), 'High Street': (800, 610), 'Tanner Road': (960, 800), 'Market Square': (1040, 950), 'Canal Docks': (1150, 1060), 'Riverside': (1160, 800), 'Neon Mile': (1330, 700), 'Deep Line': (1480, 600), 'Ironbridge': (1680, 1060), 'Kingsbarrow': (1760, 780), 'Hetton Heap': (1760, 520), 'Enterprise Park': (1530, 270), 'Crown Heights': (1190, 270), 'Northgate': (870, 270), 'Kielder': (560, 270), 'Burn Dene': (290, 520), 'South Bank': (290, 1140)}
d.rounded_rectangle([X0 + 730, Y0 + 520, X0 + 1650, Y0 + 1130], 60, fill=(228, 226, 220)); text(X0 + 1300, Y0 + 556, 'Town centre: below ground', F(500, 27), GREY, 'rm')
d.polygon([(X0, Y0 + 1180), (X0 + 420, Y0 + 1168), (X0 + 900, Y0 + 1200), (X0 + 1300, Y0 + 1180), (X0 + 2047, Y0 + 1190), (X0 + 2047, Y0 + 1232), (X0 + 1300, Y0 + 1222), (X0 + 900, Y0 + 1242), (X0 + 420, Y0 + 1210), (X0, Y0 + 1222)], fill=(196, 219, 226)) if False else None
path([(230, 1010), (480, 985), (820, 1005), (980, 1150), (1300, 1160), (2040, 1150)], (199, 222, 229), 44); text(X0 + 1880, Y0 + 1150, 'River Brack', F(500, 26), (80, 130, 145), 'mm')
o = 13
path([(660, 800 - o), (960, 800 - o), (1000, 890), (1080, 1000), (1150, 1060), (1760, 1060), (1760, 270), (290, 270), (290, 800 - o), (660, 800 - o)], ORANGE)
path([(290, 1140), (290, 800 + o), (640, 800 + o), (800, 610), (960, 800 + o), (1230, 800 + o), (1480, 600)], TEAL)
INTER = ('Kirk Lane', 'Brack Central', 'Tanner Road'); f = F(700, 34)
LAB = {'Kirk Lane': (0, -52, 'mm'), 'Brack Central': (10, 62, 'mm'), 'High Street': (0, -44, 'mm'), 'Tanner Road': (34, -50, 'lm'), 'Market Square': (-34, 6, 'rm'), 'Canal Docks': (0, 48, 'mm'), 'Riverside': (30, 58, 'mm'), 'Neon Mile': (-30, -34, 'rm'), 'Deep Line': (36, 0, 'lm'), 'Ironbridge': (-10, 48, 'mm'), 'Kingsbarrow': (36, 0, 'lm'), 'Hetton Heap': (36, 0, 'lm'), 'Burn Dene': (38, 0, 'lm'), 'South Bank': (40, 0, 'lm')}
for n, (x, y) in AT.items():
    if n in ('Market Square',): x, y = 1040, 948
    r = 25 if n in INTER else 17; x += X0; y += Y0
    if n in INTER: d.rounded_rectangle([x - 22, y - 34, x + 22, y + 34], 22, fill=WHITE, outline=INK, width=8)
    else: c = AT[n]; yy = y - (0); d.ellipse([x - r, yy - r, x + r, yy + r], fill=WHITE, outline=INK, width=7)
    a = LAB.get(n, (0, -48, 'mm')); text(x + a[0], y + a[1], n, f, INK, a[2])
for k, (c, t) in enumerate([(ORANGE, 'Loop line: round the town, both ways'), (TEAL, 'Cross River line: South Bank to Deep Line')]): d.rounded_rectangle([X0 + 480, Y0 + 400 + k * 58, X0 + 560, Y0 + 424 + k * 58], 12, fill=c); text(X0 + 580, Y0 + 412 + k * 58, t, F(500, 32), INK)
# ---- marks and tall things
logo(2064, 1072, 480); d.rectangle([2560, 1056, 2815, 2079], fill=INK); logo(2588, 1080, 200)
t = Image.new('RGB', (740, 200), INK); ImageDraw.Draw(t).text((370, 96), 'Netro', font=F(900, 190), fill=WHITE, anchor='mm'); im.paste(t.rotate(90, expand=True), (2588, 1312)); d.rectangle([2560, 2056, 2815, 2079], fill=ORANGE)
# ticket machine: 512 x 1024 at (2816, 1056)
x, y = 2816, 1056; d.rectangle([x, y, x + 511, y + 1023], fill=ORANGE); d.rectangle([x, y, x + 511, y + 130], fill=INK); logo(x + 24, y + 20, 90); text(x + 134, y + 66, 'Tickets', F(800, 80), WHITE); d.rounded_rectangle([x + 40, y + 170, x + 471, y + 500], 14, fill=(24, 30, 44)); d.rounded_rectangle([x + 56, y + 186, x + 455, y + 484], 6, fill=(214, 232, 236)); text(x + 74, y + 222, 'Where to?', F(800, 44), INK)
for k, (a, b) in enumerate([('Single', '£2.60'), ('Day Rover', '£5.40'), ('Week', '£21.00'), ('Top up card', '')]): yy = y + 256 + k * 56; d.rounded_rectangle([x + 72, yy, x + 440, yy + 46], 8, fill=TEAL if k < 3 else INK); text(x + 90, yy + 23, a, F(700, 28), WHITE); text(x + 424, yy + 23, b, F(700, 28), WHITE, 'rm')
d.rounded_rectangle([x + 40, y + 540, x + 240, y + 760], 12, fill=(52, 56, 66)); [d.rounded_rectangle([x + 62 + c * 56, y + 562 + r * 48, x + 104 + c * 56, y + 600 + r * 48], 5, fill=(186, 190, 196)) for r in range(4) for c in range(3)]
d.rounded_rectangle([x + 280, y + 540, x + 471, y + 640], 12, fill=(52, 56, 66)); text(x + 375, y + 590, 'Cards', F(700, 34), WHITE, 'mm'); d.rectangle([x + 300, y + 690, x + 450, y + 706], fill=INK); text(x + 375, y + 736, 'Notes', F(700, 26), WHITE, 'mm'); d.rounded_rectangle([x + 100, y + 820, x + 411, y + 960], 16, fill=(24, 26, 34)); text(x + 256, y + 990, 'Tickets and change', F(700, 28), WHITE, 'mm')
# help point and validator: 256 x 512
x, y = 3328, 1056; d.rectangle([x, y, x + 255, y + 511], fill=TEAL); text(x + 128, y + 60, 'Help', F(900, 88), WHITE, 'mm')
for k, (c, t) in enumerate([((205, 40, 36), 'Emergency'), ((40, 160, 86), 'Information')]): d.ellipse([x + 78, y + 130 + k * 180, x + 178, y + 230 + k * 180], fill=c, outline=WHITE, width=8); text(x + 128, y + 258 + k * 180, t, F(700, 30), WHITE, 'mm')
x = 3584; d.rectangle([x, y, x + 255, y + 511], fill=INK); logo(x + 58, y + 24, 140); d.rounded_rectangle([x + 28, y + 190, x + 227, y + 330], 10, fill=(200, 226, 230)); text(x + 128, y + 236, 'Touch in', F(800, 40), INK, 'mm'); text(x + 128, y + 288, 'and out', F(800, 40), INK, 'mm'); d.ellipse([x + 58, y + 356, x + 198, y + 496], fill=ORANGE); [d.arc([x + 128 - r, y + 426 - r, x + 128 + r, y + 426 + r], -50, 50, fill=WHITE, width=9) for r in (18, 36, 54)]
x, y = 3328, 1568; d.rectangle([x, y, x + 511, y + 511], fill=(247, 205, 50)); text(x + 256, y + 80, 'Smile!', F(900, 100), INK, 'mm'); d.rounded_rectangle([x + 110, y + 170, x + 330, y + 270], 14, fill=INK); d.polygon([(x + 330, y + 200), (x + 400, y + 170), (x + 400, y + 270), (x + 330, y + 240)], fill=INK); text(x + 256, y + 340, 'CCTV is on and', F(700, 46), INK, 'mm'); text(x + 256, y + 394, 'somebody is watching it', F(700, 40), INK, 'mm'); text(x + 256, y + 464, 'Netro', F(900, 44), INK, 'mm')
# ---- strips: 1024 x 128 from (2048, 2080), two across, four down
ST = [('1', 'Loop: clockwise', ORANGE), ('2', 'Loop: anticlockwise', ORANGE), ('↗', 'Way out', INK), ('', 'Tickets and trains', INK), ('↕', 'Lift', TEAL), ('!', 'Mind the gap, pet', ORANGE), ('', 'Keep off the tracks. 1,500 volts', (190, 34, 30)), ('✕', 'No smoking, no vaping', INK)]
for i, (a, b, c) in enumerate(ST):
    x, y = 2048 + i % 2 * 1024, 2080 + i // 2 * 128; d.rectangle([x, y, x + 1023, y + 127], fill=c); tx = 44
    if a in ('1', '2'): d.ellipse([x + 20, y + 12, x + 124, y + 116], fill=WHITE); text(x + 72, y + 64, a, F(900, 88), INK, 'mm'); tx = 150
    elif a: # arrows and marks drawn, not typed
        w = dict(fill=WHITE, width=16); cx, cy = x + 72, y + 64
        if a == '↗': d.line([cx - 30, cy + 30, cx + 28, cy - 28], **w); d.line([cx - 14, cy - 30, cx + 32, cy - 30], **w); d.line([cx + 30, cy - 34, cx + 30, cy + 14], **w)
        if a == '↕': d.line([cx, cy - 36, cx, cy + 36], **w); d.polygon([(cx - 26, cy - 18), (cx, cy - 48), (cx + 26, cy - 18)], fill=WHITE); d.polygon([(cx - 26, cy + 18), (cx, cy + 48), (cx + 26, cy + 18)], fill=WHITE)
        if a == '!': d.polygon([(cx, cy - 48), (cx - 50, cy + 42), (cx + 50, cy + 42)], fill=WHITE); d.rectangle([cx - 6, cy - 18, cx + 6, cy + 14], fill=c); d.rectangle([cx - 6, cy + 22, cx + 6, cy + 33], fill=c)
        if a == '✕': d.ellipse([cx - 46, cy - 46, cx + 46, cy + 46], outline=(214, 48, 40), width=12); d.rectangle([cx - 28, cy - 6, cx + 26, cy + 6], fill=WHITE); d.line([cx - 32, cy - 32, cx + 32, cy + 32], fill=(214, 48, 40), width=12)
        tx = 150
    text(x + tx, y + 64, b, fit(b, 1024 - tx - 30, 76, 800), WHITE)
# ---- posters: 512 x 724, eight across, two rows from (0, 2592)
def poster(i, bg, big, small, foot='', fg=WHITE, band=None, art=None):
    x, y = i % 8 * 512, 2592 + i // 8 * 724; d.rectangle([x, y, x + 511, y + 723], fill=bg)
    if art: art(x, y)
    yy = y + 40
    for ln in big: f = fit(ln, 450, 104, 900); d.text((x + 32, yy), ln, font=f, fill=fg, anchor='lt'); yy += int(f.size * 1.0)
    yy += 14
    for ln in small: d.text((x + 32, yy), ln, font=F(500, 30), fill=fg, anchor='lt'); yy += 38
    if band: d.rectangle([x, y + 640, x + 511, y + 723], fill=band)
    if foot: text(x + 32, y + 682, foot, fit(foot, 450, 40, 800), WHITE if band else fg)
def a_line(x, y): d.rectangle([x, y + 470, x + 511, y + 490], fill=WHITE); d.rectangle([x, y + 510, x + 511, y + 640], fill=(60, 64, 74)); [d.ellipse([x + 60 + k * 90, y + 400, x + 110 + k * 90, y + 460], fill=WHITE) for k in range(3)]
def a_feet(x, y): d.rounded_rectangle([x + 70, y + 420, x + 440, y + 600], 30, fill=(25, 90, 96)); d.rounded_rectangle([x + 70, y + 340, x + 440, y + 440], 24, fill=(25, 90, 96)); d.rounded_rectangle([x + 180, y + 380, x + 330, y + 430], 20, fill=WHITE)
def a_bag(x, y): d.rounded_rectangle([x + 130, y + 400, x + 380, y + 600], 26, fill=INK); d.arc([x + 190, y + 330, x + 320, y + 470], 180, 360, fill=INK, width=18); text(x + 255, y + 500, '?', F(900, 150), WHITE, 'mm')
def a_sun(x, y): d.ellipse([x + 300, y + 330, x + 460, y + 490], fill=(250, 214, 90)); d.rectangle([x, y + 500, x + 511, y + 640], fill=(40, 120, 150)); [d.arc([x - 40 + k * 80, y + 520, x + 60 + k * 80, y + 560], 200, 340, fill=WHITE, width=6) for k in range(7)]
def a_kebab(x, y): d.rectangle([x + 248, y + 320, x + 264, y + 630], fill=(200, 200, 205)); [d.rounded_rectangle([x + 256 - w, y + 340 + k * 36, x + 256 + w, y + 372 + k * 36], 12, fill=(150 + k * 6, 84, 40)) for k, w in enumerate((120, 114, 106, 96, 84, 70, 54))]
def a_hands(x, y): d.rounded_rectangle([x + 60, y + 400, x + 452, y + 470], 30, fill=(150, 30, 34)); d.ellipse([x + 40, y + 380, x + 130, y + 490], fill=(190, 40, 44)); d.ellipse([x + 380, y + 380, x + 470, y + 490], fill=(190, 40, 44))
def times(i):
    x, y = i % 8 * 512, 2592 + i // 8 * 724; d.rectangle([x, y, x + 511, y + 723], fill=WHITE); d.rectangle([x, y, x + 511, y + 96], fill=INK); logo(x + 16, y + 12, 72); text(x + 104, y + 48, 'Train times', F(800, 52), WHITE); yy = y + 130
    for a, b in (('First train', '05:12'), ('Mondays to Fridays', 'every 8 minutes'), ('Evenings', 'every 12 minutes'), ('Saturdays', 'every 8 minutes'), ('Sundays', 'every 12 minutes'), ('Last train', '00:21')): text(x + 24, yy, a, F(500, 28), INK); text(x + 488, yy, b, F(700, 28), INK, 'rm'); d.line([x + 24, yy + 26, x + 488, yy + 26], fill=(210, 206, 198), width=2); yy += 56
    text(x + 24, yy + 16, 'From Brack Central', F(800, 32), ORANGE); yy += 60
    for a, b in (('Northgate', '9 min'), ('Ironbridge', '7 min'), ('Hetton Heap', '11 min'), ('Deep Line', '8 min')): text(x + 24, yy, a, F(500, 26), INK); text(x + 488, yy, b, F(700, 26), INK, 'rm'); yy += 40
times(0)
poster(1, ORANGE, ['Behind', 'the line,', 'pet.'], ['The train is bigger than you.'], 'Stay safe on Netro', art=a_line, band=INK)
poster(2, TEAL, ['Feet off', 'the seats.'], ['Your mam didn’t raise you', 'like that.'], 'Netro', art=a_feet, band=INK)
poster(3, (247, 205, 50), ['Whose', 'bag is it?'], ['If you don’t know, tell us.'], 'Call the help point', fg=INK, art=a_bag, band=INK)
poster(4, (150, 200, 214), ['Riverside', 'in 6 minutes'], ['Chips on the quay.', 'Seagulls at no extra cost.'], 'Day Rover £5.40', fg=INK, art=a_sun, band=ORANGE)
poster(5, (238, 196, 92), ['DONER', 'KNOW'], ['Open till late,', 'or till it’s gone.'], 'High Street, Brack', fg=(90, 24, 18), art=a_kebab, band=(150, 30, 34))
poster(6, (28, 28, 32), ['FIGHT', 'NIGHT'], ['Every Friday. Doors at eight.', 'Bring your own teeth.'], 'The Pit, Bessemer Road', art=a_hands, band=(150, 30, 34))
poster(7, (240, 236, 226), ['HOWAY', 'HOLIDAYS'], ['Two weeks in the sun.', 'One week if it’s Whitby.'], 'Kingsbarrow Arcade', fg=(20, 60, 110), art=a_sun, band=(20, 60, 110))
im.save(ROOT + '/Assets/HardGraft/Resources/World/NetroSigns.png')
