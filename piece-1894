#!/usr/bin/env python3
"""A picture for each station above ground, in enamel colours, with its name: Assets/HardGraft/Resources/World/NetroMurals.png, 4096 square, each 2048 x 768, two across, five down. All our own drawing."""
import math, random
import signs as s
from PIL import Image, ImageDraw
from signs import F, ORANGE, INK, CREAM, TEAL, WHITE, ROOT
W, H, K = 2048, 768, 2; out = Image.new('RGB', (4096, 4096), INK)
SKY, PALE, SUN, RUST, MOSS, LEAF, SLATE, NAVY, BRICK, SAND = (150, 196, 206), (206, 224, 222), (246, 198, 88), (168, 68, 40), (58, 98, 66), (104, 142, 74), (74, 86, 104), (30, 44, 74), (170, 84, 60), (222, 196, 146)
class Pic:
    def __init__(p, bg): p.im = Image.new('RGB', (W * K, H * K), bg); p.d = ImageDraw.Draw(p.im)
    def q(p, pts): return [(x * K, y * K) for x, y in pts]
    def poly(p, pts, c): p.d.polygon(p.q(pts), fill=c)
    def box(p, x0, y0, x1, y1, c): p.d.rectangle([x0 * K, y0 * K, x1 * K, y1 * K], fill=c)
    def disc(p, x, y, r, c): p.d.ellipse([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], fill=c)
    def line(p, pts, c, w): p.d.line(p.q(pts), fill=c, width=int(w * K), joint='curve')
    def arc(p, x, y, r, a, b, c, w): p.d.arc([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], a, b, fill=c, width=int(w * K))
def hills(p, base, amp, c, seed, step=8):
    r = random.Random(seed); ph = [r.random() * 6.28 for _ in range(3)]; p.poly([(0, H)] + [(x, base - amp * (math.sin(x / 260 + ph[0]) + .5 * math.sin(x / 110 + ph[1]) + .3 * math.sin(x / 61 + ph[2]))) for x in range(0, W + step, step)] + [(W, H)], c)
def terrace(p, x, y, n, w, h, c, roof=SLATE):
    for i in range(n): a = x + i * w; p.box(a, y - h, a + w - 2, y, c); p.poly([(a, y - h), (a + w - 2, y - h), (a + w - 12, y - h - 34), (a + 10, y - h - 34)], roof); p.box(a + w - 24, y - h - 56, a + w - 8, y - h - 26, c); p.box(a + 10, y - h + 14, a + 30, y - h + 44, CREAM); p.box(a + w - 38, y - 44, a + w - 20, y, INK); p.box(a + 10, y - 42, a + 32, y - 14, CREAM)
def tree(p, x, y, h, c): p.box(x - 5, y - h * .4, x + 5, y, INK); p.disc(x, y - h * .62, h * .34, c); p.disc(x - h * .2, y - h * .46, h * .24, c); p.disc(x + h * .22, y - h * .48, h * .25, c)
def pine(p, x, y, h, c):
    for k in range(4): b = y - h * .12 - k * h * .2; w = h * (.27 - k * .055); p.poly([(x - w, b), (x + w, b), (x, b - h * .32)], c)
    p.box(x - h * .02, y - h * .14, x + h * .02, y, INK)
def ironbridge():
    p = Pic(PALE); p.disc(1560, 250, 120, SUN); hills(p, 470, 34, SLATE, 1); p.box(0, 560, W, H, TEAL)
    for y in range(584, H, 30): [p.line([(x, y), (x + 90, y)], SKY, 4) for x in range((y * 7) % 170, W, 210)]
    p.arc(1024, 760, 520, 192, 348, RUST, 26); p.arc(1024, 760, 470, 196, 344, RUST, 12); p.box(240, 372, 1808, 398, RUST)
    for x in range(560, 1500, 58): y = 760 - math.sqrt(max(0, 520 ** 2 - (x - 1024) ** 2)); p.line([(x, 390), (x, y)] , RUST, 9)
    for x in (470, 1578): p.box(x - 34, 350, x + 34, 640, SAND)
    for i in range(5): p.box(700 + i * 118, 330, 812 + i * 118, 372, ORANGE); p.box(712 + i * 118, 338, 800 + i * 118, 354, INK)
    return p
def kingsbarrow():
    p = Pic((238, 214, 170)); p.disc(1024, 420, 250, ORANGE); p.box(0, 600, W, H, NAVY)
    for x in (300, 1340, 1720): p.box(x - 16, 200, x + 16, 610, SLATE); p.line([(x - 150, 236), (x + 330, 190)], SLATE, 20); p.line([(x, 110), (x + 330, 190)], SLATE, 6); p.line([(x, 110), (x - 150, 236)], SLATE, 6); p.line([(x, 200), (x, 110)], SLATE, 14); p.line([(x + 250, 200), (x + 250, 400)], INK, 4); [p.line([(x - 16, y), (x + 16, y + 40)], CREAM, 4) for y in range(230, 600, 40)]
    p.poly([(560, 440), (1290, 440), (1240, 630), (660, 630)], INK); p.poly([(584, 530), (1266, 530), (1240, 630), (660, 630)], RUST); p.box(980, 340, 1180, 440, CREAM); p.box(1040, 270, 1100, 340, ORANGE); [p.disc(720 + i * 60, 480, 11, CREAM) for i in range(4)]
    for y in range(650, H, 28): [p.line([(x, y), (x + 80, y)], TEAL, 5) for x in range((y * 5) % 190, W, 230)]
    return p
def hetton():
    p = Pic(SKY); hills(p, 600, 20, LEAF, 3); p.poly([(980, 640), (1420, 190), (1560, 170), (1980, 640)], SLATE); p.poly([(1230, 640), (1500, 240), (1980, 640)], (92, 104, 118)); x = 520
    for a, b in ((-120, -30), (120, 30), (330, 40)): p.line([(x + a, 650), (x + b, 240)], INK, 18)
    for y in (350, 460, 560): t = (650 - y) / 410; p.line([(x - 120 + 90 * t, y), (x + 120 - 90 * t, y)], INK, 11)
    for c in (x - 34, x + 62): p.arc(c, 214, 78, 0, 360, RUST, 13); [p.line([(c, 214), (c + 74 * math.cos(k * .785), 214 + 74 * math.sin(k * .785))], RUST, 5) for k in range(8)]; p.disc(c, 214, 13, RUST)
    p.box(120, 500, 400, 660, BRICK); p.poly([(100, 500), (420, 500), (260, 410)], SLATE); [p.box(150 + i * 62, 550, 186 + i * 62, 610, CREAM) for i in range(4)]; hills(p, 680, 14, MOSS, 4); return p
def enterprise():
    p = Pic(CREAM); p.disc(1640, 200, 96, ORANGE)
    for i in range(6): x = 160 + i * 270; p.poly([(x, 330), (x + 270, 230), (x + 270, 600), (x, 600)], (TEAL, SLATE)[i % 2]); p.poly([(x + 40, 340), (x + 236, 268), (x + 236, 330), (x + 40, 402)], PALE)
    p.box(0, 600, W, H, INK); [p.line([(x, 690), (x + 110, 690)], CREAM, 10) for x in range(40, W, 240)]
    for x, c in ((420, ORANGE), (1160, SUN)): p.box(x, 520, x + 300, 652, c); p.box(x + 308, 560, x + 398, 652, c); p.box(x + 340, 574, x + 390, 610, PALE); [p.disc(x + q, 656, 26, SLATE) for q in (60, 130, 350)]
    return p
def crown():
    p = Pic((236, 170, 128)); p.disc(1024, 330, 210, SUN); [p.poly([(1024 + 250 * math.cos(a - .05), 330 + 250 * math.sin(a - .05)), (1024 + 330 * math.cos(a), 330 + 330 * math.sin(a)), (1024 + 250 * math.cos(a + .05), 330 + 250 * math.sin(a + .05))], SUN) for a in [math.pi + k * math.pi / 10 for k in range(11)]]; r = random.Random(5)
    for x, w, h, c in ((180, 170, 380, SLATE), (420, 150, 480, NAVY), (640, 190, 330, BRICK), (1210, 190, 350, BRICK), (1440, 150, 500, NAVY), (1660, 180, 400, SLATE), (900, 250, 230, TEAL)):
        p.box(x, 660 - h, x + w, 660, c); [p.box(x + 18 + i * 34, y, x + 38 + i * 34, y + 20, SUN if r.random() < .35 else CREAM) for i in range(int((w - 24) / 34)) for y in range(int(684 - h), 640, 42)]
    hills(p, 690, 10, MOSS, 6); return p
def northgate():
    p = Pic(PALE); hills(p, 420, 22, LEAF, 8); terrace(p, 40, 640, 6, 112, 150, BRICK); terrace(p, 1340, 640, 6, 112, 150, BRICK); p.box(790, 210, 1260, 650, SAND); [p.box(780 + i * 84, 170, 832 + i * 84, 214, SAND) for i in range(6)]; p.disc(1025, 470, 140, INK); p.box(885, 470, 1165, 650, INK); [p.arc(1025, 470, 158, 180 + k * 20, 196 + k * 20, RUST, 30) for k in range(9)]; [p.box(x, 290, x + 26, 380, INK) for x in (836, 1190)]; p.box(0, 640, W, H, SLATE); p.poly([(960, 640), (1090, 640), (1240, H), (810, H)], CREAM); return p
def kielder():
    p = Pic(NAVY); r = random.Random(9); [p.disc(r.random() * W, r.random() * 430, 1.5 + r.random() * 3.5, CREAM) for _ in range(150)]; [p.line([(400 + k * 7 + q * 1.6, 40 + q), (400 + k * 7 + q * 1.6 + 1, 41 + q)], (70, 90, 124), 5) for k in range(3) for q in range(0, 1, 2)]; p.disc(1600, 170, 74, CREAM); p.disc(1632, 152, 70, NAVY); hills(p, 520, 40, (38, 62, 84), 10); r = random.Random(11)
    for x in range(20, W, 74): pine(p, x + r.randint(-16, 16), 660, r.randint(180, 330), (40, 84, 74))
    for x in range(-10, W, 120): pine(p, x + r.randint(-20, 20), 790, r.randint(230, 380), (22, 48, 48))
    return p
def dene():
    p = Pic((214, 226, 196)); hills(p, 380, 40, LEAF, 12); r = random.Random(13); [tree(p, x + r.randint(-20, 20), 500 + r.randint(-20, 40), r.randint(150, 240), r.choice((MOSS, (78, 120, 66), (130, 150, 70)))) for x in range(30, W, 120)]; hills(p, 610, 18, MOSS, 14); p.poly([(760, H), (1240, H), (1120, 640), (1190, 560), (1130, 520), (1080, 560), (980, 650)], TEAL); [p.line([(880 + k * 70, 740 - k * 26), (960 + k * 62, 736 - k * 26)], PALE, 5) for k in range(4)]; p.arc(1060, 760, 330, 218, 322, BRICK, 24); [p.line([(x, 440 + abs(x - 1060) ** 1.9 / 1000), (x, 400 + abs(x - 1060) ** 1.9 / 1000)], BRICK, 9) for x in range(830, 1300, 46)]; p.line([(x, 398 + abs(x - 1060) ** 1.9 / 1000) for x in range(820, 1304, 12)], BRICK, 11); return p
def kirk():
    p = Pic((196, 206, 224)); p.disc(420, 220, 90, CREAM); hills(p, 560, 16, LEAF, 15); terrace(p, 60, 650, 7, 104, 140, BRICK); terrace(p, 1260, 650, 7, 104, 140, (186, 104, 72)); p.box(930, 330, 1060, 650, SLATE); p.poly([(918, 334), (1072, 334), (995, 60)], INK); p.line([(995, 62), (995, 20)], ORANGE, 7); p.line([(978, 36), (1012, 36)], ORANGE, 7); p.box(1056, 460, 1230, 650, SLATE); p.poly([(1050, 462), (1240, 462), (1220, 390), (1060, 390)], INK); p.disc(995, 420, 34, CREAM); p.line([(995, 420), (995, 396)], INK, 5); p.line([(995, 420), (1012, 428)], INK, 5); [(p.box(x, 540, x + 26, 610, SUN), p.disc(x + 13, 540, 13, SUN)) for x in (1086, 1138, 1190)]; p.box(0, 646, W, H, SLATE); [p.line([(x, 710), (x + 100, 710)], CREAM, 8) for x in range(30, W, 220)]; return p
def central():
    p = Pic(INK); c = [ORANGE, TEAL, SUN, CREAM, RUST, SKY, LEAF]
    for k in range(14): a = k * math.pi / 7 + .12; x, y = 1024 + 300 * math.cos(a), 384 + 300 * math.sin(a); p.line([(1024, 384), (x, y), (x + (1400 if math.cos(a) > 0 else -1400), y)], c[k % 7], 22); p.disc(x + (180 if math.cos(a) > 0 else -180), y, 22, WHITE); p.disc(x + (180 if math.cos(a) > 0 else -180), y, 12, INK)
    p.disc(1024, 384, 236, CREAM); p.disc(1024, 384, 214, WHITE); [p.line([(1024 + r0 * math.cos(k * math.pi / 6), 384 + r0 * math.sin(k * math.pi / 6)), (1024 + 200 * math.cos(k * math.pi / 6), 384 + 200 * math.sin(k * math.pi / 6))], INK, 11) for k in range(12) for r0 in (170,)]; p.line([(1024, 384), (1024 + 92, 384 - 54)], INK, 20); p.line([(1024, 384), (1024 - 80, 384 - 138)], INK, 13); p.disc(1024, 384, 19, ORANGE); return p
LIST = [('Ironbridge', ironbridge), ('Kingsbarrow', kingsbarrow), ('Hetton Heap', hetton), ('Enterprise Park', enterprise), ('Crown Heights', crown), ('Northgate', northgate), ('Kielder', kielder), ('Burn Dene', dene), ('Kirk Lane', kirk), ('Brack Central', central)]
for i, (n, f) in enumerate(LIST):
    im = f().im.resize((W, H), Image.LANCZOS); d = ImageDraw.Draw(im)
    for x in range(512, W, 512): d.line([x, 0, x, H], fill=tuple(int(c * .5) for c in im.getpixel((x, 20))), width=3)   # enamel comes in sheets
    d.rectangle([0, H - 84, W, H], fill=INK); d.rectangle([0, H - 90, W, H - 84], fill=ORANGE); d.text((40, H - 42), n, font=F(800, 58), fill=WHITE, anchor='lm'); d.text((W - 40, H - 42), 'Netro', font=F(900, 50), fill=ORANGE, anchor='rm'); out.paste(im, (i % 2 * W, i // 2 * H))
out.save(ROOT + '/Assets/HardGraft/Resources/World/NetroMurals.png')
