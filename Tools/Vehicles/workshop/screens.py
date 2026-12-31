"""The hatchback's dials and middle screen, our own artwork: top half the dials, bottom half the screen."""
import sys, numpy as np; sys.path.insert(0, '..'); from liveries import font; from symbols import icon
from PIL import Image, ImageDraw, ImageFilter
W, H = 2048, 1536; im = Image.new('RGB', (W, H), (3, 4, 6)); d = ImageDraw.Draw(im); w = (226, 232, 238); g = (120, 130, 142); a = (70, 170, 205); dim = (40, 47, 55)
def t(x, y, s, px, c=w, an='mm', f='oswald', wt=500, on=None): (on or d).text((x, y), s, font=font(f, px, wt), fill=c, anchor=an)
def dial(cx, cy, r, n, step_, unit, red=None, val=0):
    d.ellipse((cx - r * 1.06, cy - r * 1.06, cx + r * 1.06, cy + r * 1.06), fill=(8, 10, 13), outline=(34, 40, 47), width=3)
    for i in range(n * 5 + 1):
        q = np.radians(225 - 270 * i / (n * 5)); big = i % 5 == 0; r0 = r * (.86 if big else .92); c = (210, 50, 40) if red and i / 5 >= red else w if big else g; d.line((cx + r0 * np.cos(q), cy - r0 * np.sin(q), cx + r * np.cos(q), cy - r * np.sin(q)), fill=c, width=7 if big else 3)
        if big: t(cx + r * .72 * np.cos(q), cy - r * .72 * np.sin(q), str(i // 5 * step_), r * .15, c)
    q = np.radians(225 - 270 * val); val and d.arc((cx - r * 1.02, cy - r * 1.02, cx + r * 1.02, cy + r * 1.02), 135, 135 + 270 * val, fill=a, width=9); d.line((cx + r * .30 * np.cos(q), cy - r * .30 * np.sin(q), cx + r * .60 * np.cos(q), cy - r * .60 * np.sin(q)), fill=(232, 84, 52), width=10); d.ellipse((cx - r * .30, cy - r * .30, cx + r * .30, cy + r * .30), outline=(60, 70, 80), width=4); t(cx, cy + r * .56, unit, r * .11, g)
dial(400, 390, 300, 8, 1, 'x1000 rpm', 6.5, .11); t(400, 390, 'N', 120, w, wt=600); dial(1648, 390, 300, 8, 20, 'mph'); t(1648, 390, '0', 130, w, wt=600)
t(1024, 116, '08:42', 84); t(1024, 208, '6 °C', 52, g); d.line((800, 268, 1248, 268), fill=dim, width=3); t(1024, 336, '48,216', 60); t(1024, 392, 'miles', 34, g)
for x, k, v in ((912, 'Trip', '12.4'), (1136, 'Range', '310')): t(x, 462, k, 38, g); t(x, 520, v, 58)
for i in range(10): d.rounded_rectangle((830 + i * 40, 590, 862 + i * 40, 618), 6, fill=w if i < 6 else (46, 52, 60))
t(792, 604, 'E', 40, g); t(1260, 604, 'F', 40, g)
for x, n, c in ((904, 'park', (214, 52, 40)), (1024, 'belt', (214, 52, 40)), (1144, 'dipped', (62, 178, 96))): icon(d, n, x, 694, 36, c)
# the map: the game's own town, from its own file, north at the top; a real route along its roads
import brack; T = brack.town(); mw, mh = 1150, 768; CX, CY, K = 185., 95., 1.06
m = Image.new('RGB', (mw * 2, mh * 2), (22, 27, 33)); e = ImageDraw.Draw(m); road, main_, water = (62, 73, 84), (104, 117, 130), (28, 74, 100)
def P(pts): return [((x - CX) * K * 2 + mw, mh - (y - CY) * K * 2) for x, y in pts]
def way(pts, wd, c): q = P(pts); e.line(q, fill=c, width=max(1, int(wd * 2)), joint='curve'); r = wd - .5; [e.ellipse((x - r, y - r, x + r, y + r), fill=c) for x, y in (q[0], q[-1])]
for n, k, p in T['open']:
    if 'Car Park' not in n and 'car park' not in n and 'Garages' not in n and 'Forecourt' not in n and len(p) > 2: e.polygon(P(p), fill=(26, 46, 38) if 'School' not in n and 'Quay' not in n and 'Wharf' not in n else (32, 37, 43))
way(T['river'], 86 * K, water) if len(T['river']) and np.array(T['river'])[0][0] != np.array(T['river'])[-1][0] else e.polygon(P(T['river']), fill=water); way(T['canal'], 8, water); way(T['burn'], 3, water)
for a_, b_ in zip(P(T['rail'])[:-1], P(T['rail'])[1:]): e.line((a_, b_), fill=(70, 66, 74), width=6)
WD = dict(Main=9., Avenue=6.5, Residential=4.2, Close=3.4, Game=4.2, BackLane=1.6)
for c in ('BackLane', 'Close', 'Residential', 'Game', 'Avenue', 'Main'):
    for q in T['streets']:
        if q['cls'] == c: way(q['pts'], WD[c], (40, 48, 56) if c == 'BackLane' else main_ if c == 'Main' else (72, 83, 94) if c == 'Avenue' else road)
R = brack.route(T, (-262, -190), (625, 130)); legs = [np.array(p) for _, _, p in R]; far = int(round(sum(l for _, l, _ in R)))
for wd, c in ((10.5, (30, 92, 120)), (6.6, a)): [way(p, wd, c) for p in legs]
taken = []
def label(txt, x, y, px, c, ang=0):
    f = font('oswald', px, 500); l, tp, r_, bt = f.getbbox(txt); g_ = Image.new('L', (r_ + 16, bt + 16), 0); ImageDraw.Draw(g_).text((8, 4), txt, font=f, fill=255); g_ = g_.rotate(ang, expand=True, resample=Image.BICUBIC); w_, h_ = g_.size; bx = (x - w_ / 2, y - h_ / 2, x + w_ / 2, y + h_ / 2)
    if bx[0] < 30 or bx[1] < 30 or bx[2] > mw * 2 - 30 or bx[3] > mh * 2 - 30 or any(bx[0] < q[2] and bx[2] > q[0] and bx[1] < q[3] and bx[3] > q[1] for q in taken): return False
    taken.append(bx); halo = g_.filter(ImageFilter.MaxFilter(9)); m.paste((18, 22, 27), (int(bx[0]), int(bx[1])), halo); m.paste(c, (int(bx[0]), int(bx[1])), g_); return True
taken.append((40, 40, 1130, 330))                                        # the next turn sits over this corner
for n in ('Hale Park', 'Victoria Park', 'Burn Dene', 'Saltmere Wood'):
    for q in T['open']:
        if q[0] == n: x, y = P([np.mean(q[2], 0)])[0]; label(n, x, y, 44, (112, 152, 128))
done = set()
for c, px in (('Main', 50), ('Avenue', 46), ('Residential', 38)):
    for q in sorted([q for q in T['streets'] if q['cls'] == c], key=lambda q: -np.linalg.norm(np.diff(np.array(q['pts']), axis=0), axis=1).sum()):
        if q['name'] in done: continue
        p = np.array(P(q['pts'])); s_ = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]
        if s_[-1] < 9 * px: continue
        for f_ in (.5, .35, .65, .2, .8):
            at = np.array([np.interp(s_[-1] * f_ + k, s_, p[:, i]) for k in (-90, 0, 90) for i in (0, 1)]).reshape(3, 2); v = at[2] - at[0]; ang = -np.degrees(np.arctan2(v[1], v[0])); ang = (ang + 90) % 180 - 90
            if label(q['name'], *at[1], px, (196, 204, 212) if c == 'Main' else (160, 170, 180), ang): done.add(q['name']); break
x, y = P([legs[0][0]])[0]; x1, y1 = P([legs[0][min(3, len(legs[0]) - 1)]])[0]; hd = np.arctan2(y1 - y, x1 - x); e.ellipse((x - 56, y - 56, x + 56, y + 56), fill=(30, 74, 94)); rt = lambda f_, r_: (x + f_ * np.cos(hd) - r_ * np.sin(hd), y + f_ * np.sin(hd) + r_ * np.cos(hd)); e.polygon([rt(42, 0), rt(-32, 30), rt(-14, 0), rt(-32, -30)], fill=w)
x, y = P([legs[-1][-1]])[0]; e.ellipse((x - 26, y - 26, x + 26, y + 26), fill=(214, 74, 52), outline=w, width=8)
first = R[0][0]; k = next(i for i, q in enumerate(R) if q[0] != first); yards = max(50, int(round(sum(q[1] for q in R[:k]) * 1.094 / 50) * 50)); u, v = legs[k - 1][-1] - legs[k - 1][-2], legs[k][1] - legs[k][0]; right = u[0] * v[1] - u[1] * v[0] < 0
y0 = 768; im.paste(m.resize((mw, mh), Image.LANCZOS), (180, y0)); d.rectangle((0, y0, 180, H), fill=(16, 20, 26)); d.rectangle((1330, y0, W, H), fill=(14, 18, 23))
d.rounded_rectangle((210, y0 + 28, 720, y0 + 148), 18, fill=(12, 16, 21)); fx = lambda q: [(284 + (1 if right else -1) * (a_ - 284 + 6), y0 + b_) for a_, b_ in q]; d.line(fx([(262, 118), (262, 72), (300, 72)]), fill=a, width=12, joint='curve'); d.polygon(fx([(296, 50), (296, 94), (330, 72)]), fill=a); t(360, y0 + 62, '%d yards' % yards, 48, w, 'lm', wt=600); t(360, y0 + 116, R[k][0], 40, g, 'lm')
for i, s in enumerate(('Map', 'Radio', 'Phone', 'Car')):
    x, y = 90, y0 + 88 + i * 186; c = a if i == 0 else g
    if i == 0: d.rounded_rectangle((0, y - 78, 8, y + 92), 4, fill=a); d.polygon([(x, y + 38), (x - 28, y - 14), (x + 28, y - 14)], fill=c); d.ellipse((x - 32, y - 46, x + 32, y + 18), fill=c); d.ellipse((x - 12, y - 26, x + 12, y - 2), fill=(16, 20, 26))
    if i == 1: d.rounded_rectangle((x - 42, y - 22, x + 42, y + 34), 8, outline=c, width=6); d.line((x - 30, y - 22, x + 26, y - 48), fill=c, width=6); d.ellipse((x + 8, y - 6, x + 30, y + 16), outline=c, width=5); d.line((x - 28, y + 4, x - 4, y + 4), fill=c, width=5)
    if i == 2: icon(d, 'phone', x, y + 2, 44, c)
    if i == 3: icon(d, 'boot', x, y, 46, c)
    t(x, y + 68, s, 36, w if i == 0 else g)
# the game's station never changes: Cali Labs FM 42.0 with DJ Kilowatt, Leeko's songs and covers (from the original game's library)
import os; cv = Image.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'hard_graft.webp')).convert('RGB').resize((196, 196), Image.LANCZOS); im.paste(cv, (1390, y0 + 36)); t(1616, y0 + 66, 'Cali Labs FM', 56, w, 'lm', wt=600); t(1980, y0 + 66, '42.0', 48, a, 'rm', wt=600) if False else t(1616, y0 + 124, '42.0', 46, a, 'lm', wt=600); t(1722, y0 + 124, 'DJ Kilowatt', 42, g, 'lm'); t(1616, y0 + 192, 'Hard Graft', 46, w, 'lm'); t(1812, y0 + 192, 'Leeko', 42, g, 'lm')
icon(d, 'prev', 1540, y0 + 280, 32, w); icon(d, 'next', 1830, y0 + 280, 32, w); d.rounded_rectangle((1667, y0 + 257, 1681, y0 + 303), 4, fill=w); d.rounded_rectangle((1693, y0 + 257, 1707, y0 + 303), 4, fill=w); d.line((1390, y0 + 336, 1980, y0 + 336), fill=dim, width=3)
t(1390, y0 + 396, 'Hale Park', 62, w, 'lm', wt=600); t(1390, y0 + 466, '%.1f miles   %d min' % (far / 1609, round(far / 1609 / 18 * 60)), 48, g, 'lm'); d.line((1390, y0 + 536, 1980, y0 + 536), fill=dim, width=3); t(1480, y0 + 640, '20.5°', 86, w); t(1890, y0 + 640, '20.5°', 86, w); t(1685, y0 + 640, 'Auto', 50, a)
im.filter(ImageFilter.GaussianBlur(.6)).save(sys.argv[1])
