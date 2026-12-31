"""The markings on the switches, and the small signs on the screens: drawn here from scratch after the usual road-car symbols. python3 symbols.py out.png makes the sheet, 8 across and 5 down."""
import sys, numpy as np; sys.path.insert(0, '..'); from liveries import font
from PIL import Image, ImageDraw
NAMES = 'plus minus next prev phone voice cruise res set limit ok menu hazard front rear lock recirc park hold stop window windows mirror child lamp lamps boot gears mode grip dipped sos fogrear side main belt oil battery engine brake'.split(); COLS, ROWS = 8, 5
def uv(n): i = NAMES.index(n); c, r = i % COLS, i // COLS; return c / COLS, 1 - (r + 1) / ROWS, (c + 1) / COLS, 1 - r / ROWS
class Pen:
    def __init__(s, d, x, y, k, c, w=.13): s.d, s.x, s.y, s.k, s.c, s.w = d, x, y, k, c, max(1, int(round(w * k)))
    def p(s, *q): return [(s.x + a * s.k, s.y - b * s.k) for a, b in q]
    def line(s, *q, w=None):
        r = s.p(*q); w = int(w * s.k) if w else s.w; s.d.line(r, fill=s.c, width=w, joint='curve')
        for a, b in (r[0], r[-1]): s.d.ellipse((a - w / 2, b - w / 2, a + w / 2, b + w / 2), fill=s.c)
    def fill(s, *q, c=None): s.d.polygon(s.p(*q), fill=c or s.c)
    def arc(s, x, y, r, a0, a1, ry=None, w=None): t = np.radians(np.linspace(a0, a1, 40)); s.line(*[(x + r * np.cos(q), y + (ry or r) * np.sin(q)) for q in t], w=w)
    def dot(s, x, y, r): s.fill(*[(x + r * np.cos(q), y + r * np.sin(q)) for q in np.linspace(0, 2 * np.pi, 30)])
    def word(s, t, h=.8, x=0, y=0): a, b = s.p((x, y))[0]; s.d.text((a, b), t, font=font('oswald', h * 1.35 * s.k, 600), fill=s.c, anchor='mm')
def wavy(p, x0, x1, y0, y1, n):
    """hot air rising up a window"""
    for x in np.linspace(x0, x1, n): t = np.linspace(0, 1, 24); p.line(*[(x + .07 * np.sin(q * 9), y0 + (y1 - y0) * q) for q in t], w=.085); p.fill((x - .11, y1 - .02), (x + .13, y1 - .02), (x + .02, y1 + .17))
def beam(p, tilt, n=4, waves=False):
    p.fill(*([(.05, .62)] + [(.05 + .72 * np.cos(q), .62 * np.sin(q)) for q in np.linspace(np.pi / 2, -np.pi / 2, 20)] + [(.05, -.62)]))
    for y in np.linspace(-.48, .48, n): p.line((-.16, y), (-.92, y - tilt))
    if waves: t = np.linspace(-.75, .75, 24); p.line(*[(-.54 + .08 * np.sin(q * 9), q) for q in t], w=.09)
def draw(p, n):
    if n == 'plus': p.line((-.55, 0), (.55, 0)); p.line((0, -.55), (0, .55))
    elif n == 'minus': p.line((-.55, 0), (.55, 0))
    elif n in ('next', 'prev'): s = 1 if n == 'next' else -1; [p.fill((s * x, .48), (s * (x + .55), 0), (s * x, -.48)) for x in (-.68, -.10)]; p.line((s * .58, .44), (s * .58, -.44))
    elif n == 'phone': t = np.radians(np.linspace(205, 335, 24)); p.line(*[(.72 * np.cos(q) * .95 - .02, .62 + .98 * np.sin(q)) for q in t], w=.24); [p.line((s * .66 - .02, .17), (s * .50 - .02, -.02), w=.36) for s in (-1, 1)]
    elif n == 'voice': p.line((0, .62), (0, .10), w=.42); p.arc(0, .10, .46, 180, 360, w=.11); p.line((0, -.38), (0, -.72)); p.line((-.30, -.74), (.30, -.74))
    elif n in ('cruise', 'limit'): p.arc(0, -.22, .74, -10, 190); p.line((0, -.22), (.32, .22)); p.dot(0, -.22, .13); [p.line((.56 * np.cos(q), -.22 + .56 * np.sin(q)), (.60 * np.cos(q), -.22 + .60 * np.sin(q)), w=.09) for q in np.radians((30, 90, 150))]; n == 'cruise' and p.fill((.42, .80), (.88, .74), (.60, .38)); n == 'limit' and p.word('LIM', .38, 0, -.72)
    elif n in ('res', 'set', 'ok', 'mode', 'sos'): p.word(n.upper(), {'ok': .85, 'mode': .52}.get(n, .70))
    elif n == 'menu': [p.line((-.55, y), (.55, y)) for y in (-.42, 0, .42)]
    elif n == 'hazard': p.line((-.80, -.55), (.80, -.55), (0, .82), (-.80, -.55)); p.line((-.36, -.27), (.36, -.27), (0, .34), (-.36, -.27), w=.10)
    elif n == 'front': p.line((-.86, .42), (-.62, -.55), (.62, -.55), (.86, .42)); p.arc(0, -.10, 1.05, 35, 145, .76); wavy(p, -.36, .36, -.34, .28, 3)
    elif n == 'rear': p.line((-.80, -.55), (.80, -.55), (.80, .55), (-.80, .55), (-.80, -.55)); wavy(p, -.40, .40, -.34, .20, 3)
    elif n == 'lock': p.fill((-.56, -.68), (.56, -.68), (.56, .12), (-.56, .12)); p.line((-.34, .10), (-.34, .34)); p.line((.34, .10), (.34, .34)); p.arc(0, .34, .34, 0, 180)
    elif n == 'recirc': p.line((-.95, -.36), (-.90, .06), (-.55, .14), (-.24, .52), (.34, .52), (.64, .12), (.95, .02), (.95, -.36), (-.95, -.36), w=.10); p.arc(.02, .02, .27, -30, 200, w=.09); p.fill((-.40, .02), (-.08, .02), (-.25, -.22))
    elif n == 'park': p.arc(0, 0, .56, 0, 360); p.arc(0, 0, .88, 125, 235); p.arc(0, 0, .88, -55, 55); p.word('P', .66)
    elif n == 'brake': p.arc(0, 0, .56, 0, 360); p.arc(0, 0, .88, 125, 235); p.arc(0, 0, .88, -55, 55); p.line((0, .28), (0, -.06)); p.dot(0, -.30, .08)
    elif n == 'hold': p.word('AUTO', .42, 0, .30); p.word('HOLD', .42, 0, -.34)
    elif n == 'stop': p.arc(0, 0, .62, 100, 400); p.fill((.02, .86), (.02, .36), (-.38, .62)); p.word('A', .62)
    elif n == 'window': p.line((-.72, -.55), (.72, -.55), (.72, .55), (-.30, .55), (-.72, .10), (-.72, -.55)); p.line((0, .28), (0, -.28), w=.10); p.fill((-.18, .14), (.18, .14), (0, .36)); p.fill((-.18, -.14), (.18, -.14), (0, -.36))
    elif n == 'windows': [p.line((x - .40, -.42), (x + .40, -.42), (x + .40, .42), (x - .16, .42), (x - .40, .14), (x - .40, -.42), w=.10) for x in (-.48, .48)]
    elif n == 'mirror': p.line((-.72, -.34), (.40, -.34), (.56, -.10), (.56, .28), (.36, .46), (-.52, .46), (-.72, .24), (-.72, -.34)); p.line((.30, -.34), (.70, -.66))
    elif n == 'child': p.dot(-.20, .52, .20); p.line((-.20, .22), (-.20, -.28), w=.34); p.line((-.20, -.30), (-.42, -.72)); p.line((-.20, -.30), (.04, -.72)); p.line((-.18, .16), (.28, -.06)); p.fill((.30, -.30), (.82, -.30), (.82, .06), (.30, .06)); p.arc(.56, .08, .17, 0, 180, w=.09)
    elif n in ('lamp', 'lamps'): p.arc(0, .16, .42, -60, 240); p.line((-.20, -.22), (-.18, -.52), (.18, -.52), (.20, -.22)); [p.line((.62 * np.cos(q), .16 + .62 * np.sin(q)), (.84 * np.cos(q), .16 + .84 * np.sin(q)), w=.09) for q in np.radians((0, 45, 90, 135, 180))] if n == 'lamps' else None
    elif n == 'boot': p.line((-.95, -.36), (-.90, .06), (-.55, .14), (-.24, .52), (.30, .52), (.50, .30), w=.10); p.line((-.95, -.36), (.78, -.36), (.78, .10), (.50, .26), w=.10); p.line((.46, .34), (.95, .66)); p.dot(-.52, -.42, .20); p.dot(.42, -.42, .20)
    elif n == 'gears': [p.line((x, .34), (x, -.34), w=.10) for x in (-.26, .10, .46)]; p.line((-.62, 0), (.46, 0), w=.10); p.line((-.62, 0), (-.62, .34), w=.10); [p.word(t, .34, x, y) for t, x, y in (('R', -.62, .64), ('1', -.26, .64), ('3', .10, .64), ('5', .46, .64), ('2', -.26, -.64), ('4', .10, -.64), ('6', .46, -.64))]
    elif n == 'grip': p.line((-.52, .10), (-.36, .62), (.36, .62), (.52, .10), w=.10); p.line((-.70, .10), (.70, .10), (.70, -.18), (-.70, -.18), (-.70, .10), w=.10); [p.line(*[(x + .10 * np.sin(q * 9), -.36 - q * .5) for q in np.linspace(0, 1, 16)], w=.10) for x in (-.42, .42)]
    elif n == 'dipped': beam(p, .24)
    elif n == 'main': beam(p, 0)
    elif n == 'fogrear': p.fill(*([(-.05, .62)] + [(-.05 - .72 * np.cos(q), .62 * np.sin(q)) for q in np.linspace(np.pi / 2, -np.pi / 2, 20)] + [(-.05, -.62)])); [p.line((.16, y), (.92, y)) for y in (-.40, 0, .40)]; t = np.linspace(-.75, .75, 24); p.line(*[(.54 + .08 * np.sin(q * 9), q) for q in t], w=.09)
    elif n == 'side': [(p.arc(s * .22, 0, .26, 90, 270) if s < 0 else p.arc(.22, 0, .26, -90, 90), [p.line((s * (.62), y), (s * .92, y * 1.7), w=.09) for y in (-.26, 0, .26)]) for s in (-1, 1)]; p.line((-.22, .26), (-.22, -.26)); p.line((.22, .26), (.22, -.26))
    elif n == 'belt': p.dot(-.06, .58, .22); p.line((-.06, .16), (-.06, -.62), w=.50); p.line((-.36, .30), (.52, -.56), w=.13); p.arc(.42, -.10, .22, 0, 360, w=.09)
    elif n == 'oil': p.line((-.50, .10), (.30, .10), (.86, .34), (.44, -.38), (-.50, -.38), (-.50, .10)); p.line((-.50, .02), (-.86, .16), (-.80, .34)); p.line((-.08, .10), (-.08, .34)); p.line((-.28, .36), (.12, .36)); p.dot(.86, -.02, .09)
    elif n == 'battery': p.line((-.78, -.46), (.78, -.46), (.78, .34), (-.78, .34), (-.78, -.46)); [p.line((x - .12, .50), (x + .12, .50), w=.16) for x in (-.44, .44)]; p.line((-.56, -.04), (-.24, -.04), w=.09); p.line((.24, -.04), (.56, -.04), w=.09); p.line((.40, -.20), (.40, .12), w=.09)
    elif n == 'engine': p.line((-.48, .30), (.22, .30), (.40, .10), (.62, .10), (.62, .28), (.84, .28), (.84, -.44), (.62, -.44), (.62, -.26), (.44, -.52), (-.24, -.52), (-.48, -.28), (-.48, .30)); p.line((-.12, .30), (-.12, .54)); p.line((-.36, .56), (.12, .56)); p.line((-.48, 0), (-.76, 0)); p.line((-.78, .24), (-.78, -.24))
def icon(d, n, x, y, k, c): draw(Pen(d, x, y, k, c), n)
if __name__ == '__main__':
    q = 768; im = Image.new('L', (COLS * q, ROWS * q), 0); d = ImageDraw.Draw(im)
    for i, n in enumerate(NAMES): draw(Pen(d, (i % COLS + .5) * q, (i // COLS + .5) * q, q * .40, 255), n)
    im.resize((COLS * 256, ROWS * 256), Image.LANCZOS).save(sys.argv[1])
