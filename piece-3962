"""The hatchback's dials and middle screen, our own artwork: top half the dials, bottom half the screen."""
import sys, numpy as np; sys.path.insert(0, '..'); from liveries import font
from PIL import Image, ImageDraw, ImageFilter
W, H = 2048, 1536; im = Image.new('RGB', (W, H), (3, 4, 6)); d = ImageDraw.Draw(im); w = (226, 232, 238); g = (120, 130, 142); a = (70, 170, 205)
def t(x, y, s, px, c=w, an='mm', f='oswald', wt=500): d.text((x, y), s, font=font(f, px, wt), fill=c, anchor=an)
def dial(cx, cy, r, n, step_, unit, red=None, val=0):
    for i in range(n * 5 + 1):
        q = np.radians(225 - 270 * i / (n * 5)); big = i % 5 == 0; r0 = r * (.86 if big else .92); c = (210, 50, 40) if red and i / 5 >= red else w if big else g; d.line((cx + r0 * np.cos(q), cy - r0 * np.sin(q), cx + r * np.cos(q), cy - r * np.sin(q)), fill=c, width=7 if big else 3)
        if big: t(cx + r * .72 * np.cos(q), cy - r * .72 * np.sin(q), str(i // 5 * step_), r * .15, c)
    q = np.radians(225 - 270 * val); d.arc((cx - r * 1.02, cy - r * 1.02, cx + r * 1.02, cy + r * 1.02), 135, 135 + 270 * val + 1, fill=a, width=9); d.line((cx + r * .30 * np.cos(q), cy - r * .30 * np.sin(q), cx + r * .84 * np.cos(q), cy - r * .84 * np.sin(q)), fill=(232, 84, 52), width=10); d.ellipse((cx - r * .30, cy - r * .30, cx + r * .30, cy + r * .30), outline=(60, 70, 80), width=4); t(cx, cy + r * .52, unit, r * .11, g)
dial(430, 390, 300, 8, 1, 'x1000 rpm', 6.5, .11); t(430, 390, 'N', 120, w, wt=600); dial(1618, 390, 300, 8, 20, 'mph', None, 0); t(1618, 390, '0', 130, w, wt=600)
t(1024, 120, '08:42', 84); t(1024, 205, '6 C', 56, g); d.line((800, 262, 1248, 262), fill=(50, 58, 66), width=3); t(1024, 340, 'Trip  12.4 miles', 54); t(1024, 420, '48,216 miles', 54, g); t(1024, 500, 'Range  310 miles', 54)
for i in range(10): d.rounded_rectangle((830 + i * 40, 590, 862 + i * 40, 622), 6, fill=w if i < 6 else (46, 52, 60))
t(790, 606, 'E', 44, g); t(1262, 606, 'F', 44, g); [d.ellipse((x - 16, 700 - 16, x + 16, 700 + 16), fill=c) for x, c in ((900, (200, 60, 40)), (984, (222, 160, 30)), (1066, (60, 170, 90)))]
y0 = 768; d.rectangle((0, y0, W, H), fill=(10, 13, 17)); d.rectangle((0, y0, 180, H), fill=(16, 20, 26)); rng = np.random.default_rng(4); d.rectangle((180, y0, 1330, H), fill=(24, 30, 36))
for _ in range(26): x, y, ang = rng.uniform(180, 1330), rng.uniform(y0, H), rng.choice([.15, 1.72]); L = rng.uniform(200, 900); d.line((x - L * np.cos(ang), y - L * np.sin(ang), x + L * np.cos(ang), y + L * np.sin(ang)), fill=(52, 62, 72), width=int(rng.choice([6, 10, 18])))
d.line([(180, 1450), (520, 1300), (760, 1290), (930, 1080), (1330, 940)], fill=(40, 110, 140), width=36); d.line([(330, 1386), (520, 1300), (760, 1290), (930, 1080), (1100, 1020)], fill=a, width=18); d.polygon([(330, 1350), (300, 1420), (330, 1402), (360, 1420)], fill=w); d.rectangle((1330, y0, W, H), fill=(14, 18, 23))
for i, s in enumerate(('Map', 'Radio', 'Phone', 'Car')): y = y0 + 100 + i * 180; d.rounded_rectangle((50, y - 44, 130, y + 24), 14, outline=a if i == 0 else g, width=6); t(90, y + 54, s, 34, w if i == 0 else g)
t(1390, y0 + 90, 'Tyne FM', 78, w, 'lm', wt=600); t(1390, y0 + 160, 'The Breakfast Shift', 48, g, 'lm'); d.rounded_rectangle((1390, y0 + 220, 1980, y0 + 232), 6, fill=(50, 58, 66)); d.rounded_rectangle((1390, y0 + 220, 1640, y0 + 232), 6, fill=a); d.line((1390, y0 + 320, 1980, y0 + 320), fill=(40, 47, 55), width=3); t(1390, y0 + 400, 'High Street', 62, w, 'lm', wt=600); t(1390, y0 + 470, '1.2 miles   5 min', 48, g, 'lm'); d.line((1390, y0 + 540, 1980, y0 + 540), fill=(40, 47, 55), width=3); t(1480, y0 + 640, '20.5', 92, w); t(1890, y0 + 640, '20.5', 92, w); t(1685, y0 + 640, 'Auto', 50, g)
im.crop((0, 0, W, H)).resize((2048, 1536)).filter(ImageFilter.GaussianBlur(.6)).save(sys.argv[1])
