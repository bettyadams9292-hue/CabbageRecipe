#!/usr/bin/env python3
"""The underground stations' own signs: Assets/HardGraft/Resources/World/NetroBelow.png, 2048 square. Uses signs.py's marks, letters and colours (which it runs first)."""
import signs as s
from PIL import Image, ImageDraw
from signs import F, logo, ORANGE, INK, CREAM, TEAL, WHITE, GREY, LOOP, CROSS, ROOT
im = Image.new('RGB', (2048, 2048), INK); d = ImageDraw.Draw(im); s.im, s.d = im, d; text = s.text
NAMES = ['High Street', 'Tanner Road', 'Market Square', 'Canal Docks', 'Riverside', 'Neon Mile', 'Deep Line']
for i, n in enumerate(NAMES):
    y = i * 176; d.rectangle([0, y, 2047, y + 175], fill=INK)
    if n in LOOP and n in CROSS: d.rectangle([0, y + 150, 2047, y + 162], fill=ORANGE); d.rectangle([0, y + 163, 2047, y + 175], fill=TEAL)
    else: d.rectangle([0, y + 150, 2047, y + 175], fill=ORANGE if n in LOOP else TEAL)
    logo(34, y + 18, 114); text(190, y + 76, n, F(800, 122), WHITE)
def line(y, stops, c, name, ends):
    """The line's stops in a row, names on a slant."""
    d.rectangle([0, y, 2047, y + 255], fill=WHITE); d.rectangle([0, y, 330, y + 255], fill=c); logo(20, y + 20, 70, WHITE, c); text(20, y + 130, name, s.fit(name, 292, 52, 900), WHITE); text(20, y + 186, ends, s.fit(ends, 292, 28, 500), WHITE); n = len(stops); x0, x1 = 400, 1830; d.line([x0 - (60 if name == 'Loop' else 0), y + 214, x1 + (60 if name == 'Loop' else 0), y + 214], fill=c, width=20)
    for k, t in enumerate(stops):
        x = x0 + (x1 - x0) * k / (n - 1); both = t in LOOP and t in CROSS; r = 15; d.ellipse([x - r, y + 214 - r, x + r, y + 214 + r], fill=WHITE, outline=INK, width=6)
        if both: d.ellipse([x - 6, y + 208, x + 6, y + 220], fill=TEAL if c == ORANGE else ORANGE)
        q = Image.new('L', (330, 44), 0); ImageDraw.Draw(q).text((4, 22), t, font=F(700, 29), fill=255, anchor='lm'); q = q.rotate(32, expand=True, resample=Image.BICUBIC); im.paste(INK, (int(x - 14), int(y + 200 - q.size[1] + 6)), q)
line(1232, LOOP, ORANGE, 'Loop', 'Round the town'); line(1488, CROSS, TEAL, 'Cross River', 'South Bank to Deep Line')
def arrow(cx, cy, up=True, c=WHITE):
    k = 1 if up else -1; d.line([cx, cy - 36 * k, cx, cy + 38 * k], fill=c, width=16); d.line([cx - 30, cy - 8 * k, cx, cy - 40 * k, cx + 30, cy - 8 * k], fill=c, width=16, joint='curve')
for i, (t, c, a) in enumerate([('Trains', ORANGE, 1), ('Way out', INK, 1), ('Tickets', INK, 0), ('Staff only', (190, 34, 30), 0)]):
    x, y = i % 2 * 1024, 1744 + i // 2 * 128; d.rectangle([x, y, x + 1023, y + 127], fill=c); tx = 44
    if a: arrow(x + 72, y + 64); tx = 150
    text(x + tx, y + 64, t, F(800, 84), WHITE)
im.save(ROOT + '/Assets/HardGraft/Resources/World/NetroBelow.png')
