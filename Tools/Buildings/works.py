"""Works units: what stands on a North East trading estate, from the nursery factories of the thirties to last year's sheds. Taken from agents' particulars and the record of
Team Valley (Docs/BUILDING_REGISTER.md): brick to 1.8 or 2 m with profiled sheet over it, 4 m to the eaves on a small one and 6 on a big one, shutters 3 x 3 and 3.5 x 4.8, rooflights
in strips, the older ones brick with flat roofs, long steel windows and a raised lantern of glass. Small ones stand on 13 x 9.5 m, big ones on 22 x 16."""
from public import *
import public
DARKGLASS = (.16, .20, .23); STEELW = (.20, .22, .23)
def skirt(k, Fs, qs, top, br, bt, D=.07):
    """Brick up to a height over a sheeted wall, stopping at every door."""
    k.ink(br, bt, 2)
    for n, S in Fs.items():
        u = 0
        for a, b in sorted((q[1], q[3]) for q in qs.get(n, ()) if q[2] < top) + [(S.w, S.w)]:
            if a > u + .02: S.box(k, u if u else (-D if n in 'fb' else 0), -.6, -.02, a if a < S.w else (S.w + D if n in 'fb' else S.w), top, D, 0)
            u = max(u, b)
        for q in qs.get(n, ()):
            if .5 < q[2] < top: S.box(k, q[1], -.6, -.02, q[3], q[2] - .09, D, 0)
    k.ink(CONC, (.86, .84, .80), 1)
    for n, S in Fs.items():
        u = 0
        for a, b in sorted((q[1], q[3]) for q in qs.get(n, ()) if q[2] < top) + [(S.w, S.w)]:
            if a > u + .02: S.box(k, u if u else -D, top, -.02, a if a < S.w else S.w + D, top + .06, D + .025, .006)
            u = max(u, b)
def clad(k, Fs, qs, y0, y1, t, step=.33, gable=None, h=0):
    for n, S in Fs.items(): sheet(k, S, 0, S.w, y0, y1, t, step, [(q[1], q[2], q[3], q[4] + .4) for q in qs.get(n, ())])
def corners(k, X, B, F, y0, y1, c): k.ink(PAINT, c, 1); [k.box((x - .10, y0, z - .10), (x + .10, y1, z + .10), .01) for x in (-X, X) for z in (B, F)]
def rooflights(k, X, B, F, top, h, xs, w=1.0):
    """Strips of clear sheet let into a roof whose ridge runs across."""
    m = (F + B) / 2; half = (F - B) / 2; k.ink(PAINT, (.66, .71, .71), 1); y = lambda z: top + h * (1 - abs(z - m) / half) + .085
    for x in xs:
        for s in (1, -1): a, b = m + s * half * .18, m + s * half * .82; k.poly([(x - w / 2, y(a), a), (x + w / 2, y(a), a), (x + w / 2, y(b), b), (x - w / 2, y(b), b)], (0, half, s * h))
def bollards(k, xs, z): [(k.ink(PAINT, (.60, .44, .06), 2), k.lathe((x, -.1, z), [(.08, 0), (.08, 1.05), (.05, 1.10), (0, 1.11)], 10), k.ink(PAINT, (.06, .06, .06), 1), k.lathe((x, .62, z), [(.083, 0), (.083, .14)], 10)) for x in xs]
def lampbox(k, S, u, y): k.ink(METAL, (.30, .31, .32), 1); S.box(k, u - .16, y, 0, u + .16, y + .14, .24, .01); k.ink(PAINT, (.92, .92, .86), 0); S.box(k, u - .13, y - .01, .04, u + .13, y + .004, .21)
def firmboard(id, x, y, z, high, wide): sign(id, '*board0', x, y, z, high, wide)   # the firm's own sign (Tools/Signs/firms.py), hung by Town/Estates.cs
def meter(k, S, u): k.ink(PAINT, (.72, .72, .69), 1); S.box(k, u, .5, 0, u + .55, 1.35, .22, .015)
SMALL = {'unit.a1': (DARK, (.95, .92, .90), (.44, .50, .53), (.12, .20, .34)), 'unit.a2': (RED, (.95, .92, .90), (.62, .61, .55), (.10, .24, .17)), 'unit.a3': (BUFF, (.98, .95, .90), (.34, .41, .36), (.45, .10, .08))}
def starter(id):
    """A starter unit of the eighties: brick to the chest, sheet above it, one shutter, an office with a window."""
    br, bt, t, c = SMALL[id]; k = Kit(); E = []; X, F, B = 6.45, 4.6, -4.6; top, h = 4.0, .85
    f = [('shutter', 1.1, 0, 4.3, 3.1, dict(tint=c)), ('door', 5.35, .12, 6.35, 2.2, dict(tint=c)), ('win', 7.1, 1.0, 9.0, 2.25, dict(n=2, up=1)), ('win', 9.8, 1.0, 11.7, 2.25, dict(n=2, up=1))]; b = [('door', 2.0, .12, 3.0, 2.2, dict(tint=c)), ('louvre', 8.6, 2.6, 9.8, 3.3)]; q = {'f': f, 'b': b}
    Fs = vol(k, E, -X, X, B, F, 0, top, PAINT, t, f=f, b=b, gable='x', h=h); S = Fs['f']; clad(k, Fs, q, 1.96, top, t); skirt(k, Fs, q, 1.9, br, bt); corners(k, X, B, F, 1.96, top, c); pitched(k, -X, X, B, F, top, h, 'x', METAL, (.56, .58, .58), .22, .10, PAINT, c, cap=(PAINT, c)); rooflights(k, X, B, F, top, h, (-3.4, 0, 3.4))
    firmboard(id, -X + 8.6, 3.13, F + .035, 1.14, 7.2); bollards(k, (-X + .75, -X + 4.65), F + .45); lampbox(k, S, 2.7, 3.62); meter(k, S, 12.2); pipe(k, X - .2, F + .15, 0, top - .1, .05, 1); return k, (13, 5.4, 9.5), E
OLD = {'unit.b1': (RED, (.94, .90, .88), (.14, .25, .20)), 'unit.b2': (DARK, (1, .97, .94), (.16, .22, .34)), 'unit.b3': (BUFF, (.94, .90, .84), (.36, .11, .09))}
def nursery(id):
    """A nursery factory of the thirties: long and low, streamlined, steel windows from end to end and a lantern of glass along a flat roof."""
    br, bt, c = OLD[id]; k = Kit(); E = []; X, F, B = 6.45, 4.6, -4.6; top = 3.75; w = dict(n=4, up=3, sill=True)
    f = [('shutter', .9, 0, 3.7, 2.9, dict(tint=c)), ('win', 4.5, 1.15, 7.6, 2.75, w), ('door', 8.35, .30, 9.45, 2.45, dict(tint=c)), ('win', 10.0, 1.15, 12.2, 2.75, dict(n=3, up=3))]
    Fs = vol(k, E, -X, X, B, F, 0, top, br, bt, f=f, b=[('win', 1.2, 1.3, 4.2, 2.75, w), ('win', 5.4, 1.3, 8.4, 2.75, w), ('door', 9.6, .12, 10.6, 2.2, dict(tint=c))], r=[('win', 1.4, 1.3, 4.0, 2.75, w), ('win', 5.2, 1.3, 7.8, 2.75, w)], l=[('win', 3.2, 1.3, 6.0, 2.75, w)], plinth=(DARK, (.8, .76, .74), .42)); S = Fs['f']
    k.ink(RENDER, (.80, .79, .74), 1); [S.box(k, a, y, 0, b, y + .16, .05, .01) for y in (2.78,) for a, b in ((4.3, 7.8), (9.8, 12.4))]; flat(k, -X, X, B, F, top, .42, br, bt); k.ink(RENDER, (.82, .81, .77), 1); S.box(k, 7.9, 2.62, 0, 9.9, 2.78, 1.0, .03); S.box(k, 8.15, 2.78, 0, 8.35, top + .95, .16, .02); S.box(k, 9.45, 2.78, 0, 9.65, top + .95, .16, .02); k.ink(br, bt, 1); S.box(k, 8.35, 3.0, 0, 9.45, top + .9, .12)
    k.ink(PAINT, (.60, .62, .60), 2); k.box((-5.2, top + .05, -1.5), (5.2, top + .35, 1.7), 0, 'xXzZ'); k.ink(PAINT, DARKGLASS, 2); k.box((-5.15, top + .35, -1.45), (5.15, top + 1.15, 1.65), 0, 'xXzZ'); k.ink(PAINT, (.62, .64, .62), 1); [k.box((x - .03, top + .35, z0), (x + .03, top + 1.15, z1)) for x in np.linspace(-5.2, 5.2, 14) for z0, z1 in ((1.65, 1.70), (-1.50, -1.45))]; k.ink(PAINT, (.25, .255, .26), 2); k.box((-5.45, top + 1.15, -1.75), (5.45, top + 1.30, 1.95), .02)
    firmboard(id, -X + 5.95, 3.50, F + .005, .98, 3.7); pipe(k, -X + .35, F + .1, 0, top, .05, 1); lampbox(k, S, 8.9, 2.48); return k, (13, 5.4, 9.5), E
SHOP = {'unit.c1': (RED, (.90, .86, .84), (.13, .17, .21)), 'unit.c2': (DARK, (.96, .92, .90), (.12, .26, .30)), 'unit.c3': (RED, (1.0, .95, .92), (.30, .31, .32))}
def workshop(id):
    """A backstreet workshop: two brick gables to the road, one with a big door and one with the office, asbestos sheet on the roofs."""
    br, bt, c = SHOP[id]; k = Kit(); E = []; X, F, B = 6.45, 4.6, -4.6; top = 3.35; g = X - .01
    f1 = [('shutter', 1.55, 0, 4.9, 3.0, dict(tint=c))]; f2 = [('door', .8, .12, 1.8, 2.2, dict(tint=c)), ('win', 2.5, 1.0, 3.6, 2.4, dict(lintel=STONE)), ('win', 4.5, 1.0, 5.6, 2.4, dict(lintel=STONE))]
    A = vol(k, E, -X, 0, B, F, 0, top, br, bt, f=f1, b=[('win', 2.4, 1.4, 4.0, 2.6, dict(n=3, up=2))], l=[('win', 2.0, 1.3, 3.4, 2.6, dict(n=3, up=2)), ('win', 5.6, 1.3, 7.0, 2.6, dict(n=3, up=2))], gable='z', h=1.95, skip='r'); k.rooms.pop(); C = vol(k, E, 0, X, B, F, 0, top, br, bt, f=f2, b=[('door', 1.2, .12, 2.2, 2.2, dict(tint=c)), ('win', 3.6, 1.3, 5.0, 2.5)], gable='z', h=1.95, skip='l'); k.rooms[-1] = (-X, X, B, F, .12, top)
    for S in (A['f'], C['f']):
        m = S.w / 2; k.ink(PAINT, DARKGLASS, 2); ring = [(m + .42 * math.cos(a), top + .72 + .42 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 13)[:-1]]; S.poly(k, ring, .004); k.ink(STONE, (.72, .70, .66), 1); [S.poly(k, [(m + r0 * math.cos(a), top + .72 + r0 * math.sin(a)) for r0, a in ((.42, a0), (.42, a1), (.60, a1), (.60, a0))], .03) for a0, a1 in zip(np.linspace(0, 2 * math.pi, 13), np.linspace(0, 2 * math.pi, 13)[1:])]; k.ink(WOOD, WHITE, 1); S.box(k, m - .42, top + .70, 0, m + .42, top + .74, .03); S.box(k, m - .02, top + .30, 0, m + .02, top + 1.14, .03)
    for x0, x1 in ((-X, 0), (0, X)): pitched(k, x0, x1, B, F, top, 1.95, 'z', CONC, (.74, .73, .70), .05, .18, WOOD, (.30, .30, .29), gut=False, cap=(CONC, (.66, .65, .62)))
    k.ink(LEADC if False else PAINT, (.34, .35, .36), 1); k.box((-.18, top - .02, B), (.18, top + .10, F)); pipe(k, 0, F + .1, 0, top, .05, 1); firmboard(id, 3.2, 3.02, F + .025, .84, 5.0); stack(k, X - 1.4, B + 1.2, top + 1.0, top + 3.1, .28, .28, 1, br) if False else None; lampbox(k, A['f'], 3.2, 3.42); return k, (13, 5.4, 9.5), E
BIG = {'shed.a1': (DARK, (.95, .92, .90), (.46, .52, .56), (.10, .20, .38)), 'shed.a2': (BUFF, (.97, .94, .88), (.30, .38, .34), (.80, .80, .76)), 'shed.a3': (RED, (.95, .90, .88), (.60, .58, .52), (.34, .09, .08))}
def portal(id):
    """A steel-framed factory unit with its gable to the road: two tall shutters, two floors of office in the corner, brick to 2 m."""
    br, bt, t, c = BIG[id]; k = Kit(); E = []; X, F, B = 10.9, 7.9, -7.9; top, h = 5.9, 1.6; tr = c if sum(c) < 1.6 else (.42, .44, .45)
    f = [('shutter', 1.5, 0, 5.3, 4.8, dict(tint=tr)), ('shutter', 7.0, 0, 10.8, 4.8, dict(tint=tr)), ('door', 12.3, .12, 13.4, 2.3, dict(tint=tr)), ('win', 14.3, 1.0, 16.9, 2.3, dict(n=3, up=1)), ('win', 17.9, 1.0, 20.5, 2.3, dict(n=3, up=1)), ('win', 12.3, 3.7, 14.9, 4.9, dict(n=3, up=1)), ('win', 15.6, 3.7, 18.2, 4.9, dict(n=3, up=1)), ('win', 18.9, 3.7, 20.9, 4.9, dict(n=2, up=1))]
    b = [('shutter', 3.2, 0, 7.0, 4.5, dict(tint=tr)), ('door', 9.5, .12, 10.5, 2.2, dict(tint=tr))]; r = [('win', 11.3, 1.0, 13.9, 2.3, dict(n=3, up=1)), ('win', 11.3, 3.7, 13.9, 4.9, dict(n=3, up=1))]; l = [('door', 5.0, .12, 6.0, 2.2, dict(tint=tr))]; q = {'f': f, 'b': b, 'r': r, 'l': l}
    Fs = vol(k, E, -X, X, B, F, 0, top, PAINT, t, f=f, b=b, r=r, l=l, gable='z', h=h); S = Fs['f']; clad(k, Fs, q, 2.06, top, t); skirt(k, Fs, q, 2.0, br, bt); corners(k, X, B, F, 2.06, top, tr); pitched(k, -X, X, B, F, top, h, 'z', METAL, (.58, .60, .61), .25, .25, PAINT, tr, cap=(METAL, (.50, .52, .53)))
    k.ink(PAINT, (.66, .71, .71), 1); [k.poly([(s * X * a, top + h * (1 - a) + .09, z - .6), (s * X * b_, top + h * (1 - b_) + .09, z - .6), (s * X * b_, top + h * (1 - b_) + .09, z + .6), (s * X * a, top + h * (1 - a) + .09, z + .6)], (s * h, X, 0)) for s in (1, -1) for a, b_ in ((.15, .85),) for z in (-5.2, -1.7, 1.8, 5.3)]
    firmboard(id, -X + 17.3, 3.05, F + .035, 1.14, 7.4); bollards(k, [-X + u for u in (1.15, 5.65, 6.65, 11.15)], F + .5); [lampbox(k, S, u, 5.35) for u in (3.4, 8.9)]; k.ink(METAL, (.55, .56, .57), 1); S.box(k, 11.95, 2.44, 0, 13.75, 2.56, .9, .01); pipe(k, X - .25, F + .16, 0, top - .1, .06, 1); pipe(k, -X + .25, F + .16, 0, top - .1, .06, 1); meter(k, Fs['l'], 12); return k, (22, 7.6, 16), E
SAW = {'shed.b1': (RED, (.90, .86, .84), (.13, .24, .20)), 'shed.b2': (DARK, (.98, .94, .92), (.15, .20, .30)), 'shed.b3': (RED, (1.0, .93, .88), (.28, .29, .30))}
def northlight(id):
    """An engineering works of between the wars: brick, with a saw-toothed roof that lets the north light in along every ridge."""
    br, bt, c = SAW[id]; k = Kit(); E = []; X, F, B = 10.9, 7.9, -7.9; top, h = 4.9, 2.1; n = 4; w = 2 * X / n; ow = dict(n=4, up=4, lintel=CONC, lt=(.86, .84, .8))
    f = [('shutter', .95, 0, 4.5, 4.2, dict(tint=c)), ('win', w + .8, 1.25, w + 4.6, 3.9, ow), ('win', 2 * w + .8, 1.25, 2 * w + 4.6, 3.9, ow), ('door', 3 * w + .8, .12, 3 * w + 1.9, 2.35, dict(tint=c)), ('win', 3 * w + 2.7, 1.25, 3 * w + 4.7, 3.9, dict(n=2, up=4, lintel=CONC, lt=(.86, .84, .8)))]
    Fs = vol(k, E, -X, X, B, F, 0, top, br, bt, f=f, b=[('win', w * i + .9, 1.4, w * i + 4.5, 3.9, ow) for i in (0, 1, 3)] + [('shutter', 2 * w + .9, 0, 2 * w + 4.5, 4.2, dict(tint=c))], r=[('win', 1.2 + 3.7 * i, 1.4, 3.9 + 3.7 * i, 3.9, dict(n=3, up=4)) for i in range(4)], l=[('win', 1.2 + 3.7 * i, 1.4, 3.9 + 3.7 * i, 3.9, dict(n=3, up=4)) for i in range(4)], plinth=(DARK, (.78, .74, .72), .6)); S = Fs['f']
    k.ink(br, bt, 1); [S.box(k, w * i - .22, -.5, 0, w * i + .22, top, .11) for i in range(1, n)]
    for i in range(n):
        x0, x1 = -X + w * i, -X + w * (i + 1)   # the glass stands up on the left of each tooth, the slates fall away to the right of it
        for z, s in ((F, 1), (B, -1)): k.ink(br, bt); k.poly([(x0, top, z), (x1, top, z), (x0, top + h, z)], (0, 0, s), (1, 0, 0)); k.ink(CONC, (.84, .82, .78), 1); a, b_ = V(x0 - .05, top + h + .10, z), V(x1, top + .06, z); k.poly([a, b_, b_ - V(0, .20, 0), a - V(0, .20, 0)], (0, 0, s)) if False else k.tube([tuple(a + V(0, 0, s * .02)), tuple(b_ + V(0, 0, s * .02))], .09, 6)
        k.ink(SLATE, (.92, .92, .94)); k.poly([(x0, top + h + .06, B), (x1, top + .06, B), (x1, top + .06, F), (x0, top + h + .06, F)], (h, w, 0), (0, 0, 1)); k.ink(PAINT, (.30, .31, .32), 2); k.poly([(x0, top - .02, B), (x0, top + .35, B), (x0, top + .35, F), (x0, top - .02, F)], (-1, 0, 0)); k.ink(PAINT, DARKGLASS, 2); k.poly([(x0 - .01, top + .35, B + .1), (x0 - .01, top + h - .1, B + .1), (x0 - .01, top + h - .1, F - .1), (x0 - .01, top + .35, F - .1)], (-1, 0, 0)); k.ink(WOOD, (.62, .61, .57), 1); [k.box((x0 - .05, top + .35, z - .025), (x0 - .005, top + h - .05, z + .025)) for z in np.linspace(B + .1, F - .1, 20)]; k.ink(WOOD, (.62, .61, .57), 2); k.box((x0 - .07, top + h - .14, B), (x0 + .05, top + h + .08, F)); k.box((x0 - .07, top + .28, B), (x0 - .005, top + .36, F))
    firmboard(id, -X + 2 * w, 4.56, F + .115, .80, 6.0); k.ink(br, bt); stack(k, X - 1.2, B + 1.6, top, top + 4.6, .42, .42, 0, br) if False else k.box((X - 1.9, top - .1, B + .5), (X - 1.0, top + 2.6, B + 1.4), .01); k.ink(CONC, (.8, .78, .74), 1); k.box((X - 1.98, top + 2.6, B + .42), (X - .92, top + 2.74, B + 1.48), .01); [pipe(k, -X + w * i + .34, F + .12, 0, top, .055, 1) for i in range(1, n)]; bollards(k, (-X + .6, -X + 4.85), F + .5); return k, (22, 7.6, 16), E
SIX = {'shed.c1': (BUFF, (.96, .93, .88), (.16, .28, .34)), 'shed.c2': (RED, (.96, .91, .89), (.12, .26, .20)), 'shed.c3': (DARK, (1, .97, .95), (.38, .13, .09))}
def sixties(id):
    """A factory of the sixties: a two-storey office across the front with its windows in bands, and the shop floor behind it under a low asbestos roof."""
    br, bt, c = SIX[id]; k = Kit(); E = []; X, F, B, M = 10.9, 7.9, -7.9, 3.1; top = 6.3; hall, h = 5.3, 1.7; pan = dict(tint=(.74, .75, .73), panel=c)
    f = [('glass', .7, .95, 8.6, 2.75, dict(n=7, rows=[1.5], solid=(0,), **pan)), ('glass', 9.4, .12, 12.4, 2.95, dict(n=3, rows=[2.35], doors=[10.9], **pan)), ('glass', 13.2, .95, 21.1, 2.75, dict(n=7, rows=[1.5], solid=(0,), **pan)), ('glass', .7, 3.85, 21.1, 5.55, dict(n=18, rows=[4.45], solid=(0,), **pan))]
    Fs = vol(k, E, -X, X, M, F, 0, top, br, bt, f=f, r=[('win', 1.4, 1.2, 3.4, 2.5, dict(n=2, up=1)), ('win', 1.4, 4.2, 3.4, 5.4, dict(n=2, up=1))], l=[('win', 1.4, 4.2, 3.4, 5.4, dict(n=2, up=1))]); S = Fs['f']; front = k.rooms[-1] if k.rooms else None; flat(k, -X, X, M, F, top, .28, PAINT, c, RENDER, (.86, .86, .83))
    Hs = vol(k, E, -X + .1, X - .1, B, M, 0, hall, br, bt, b=[('shutter', 2.2, 0, 5.8, 4.3, dict(tint=c)), ('shutter', 8.0, 0, 11.6, 4.3, dict(tint=c)), ('door', 13.6, .12, 14.7, 2.3, dict(tint=c)), ('win', 16.0, 2.4, 20.0, 3.6, dict(n=4, up=2))], r=[('win', 1.5, 2.6, 9.5, 3.9, dict(n=6, up=2))], l=[('win', 1.5, 2.6, 9.5, 3.9, dict(n=6, up=2))], gable='z', h=h, skip='f'); pitched(k, -X + .1, X - .1, B, M, hall, h, 'z', CONC, (.70, .70, .67), .15, .12, PAINT, (.32, .33, .33), cap=(CONC, (.62, .62, .59))); k.rooms[:] = [(-X + .1, X - .1, B, M, .12, hall)] + ([front] if front else [])
    k.ink(RENDER, (.84, .84, .80), 1); S.box(k, 8.9, 2.98, 0, 12.9, 3.20, 1.5, .03); k.ink(METAL, (.5, .52, .54), 1); [k.lathe((-X + u, 0, F + 1.3), [(.05, 0), (.05, 2.98)], 8) for u in (9.2, 12.6)]; k.ink(STONE, (.68, .67, .64), 1); S.box(k, 9.2, -.3, 0, 12.6, .11, 1.2, .02); firmboard(id, 0, 6.02, F + .005, .92, 6.4); plant(k, -6, 5.4, top, 2.2, 1.6, 1.2); return k, (22, 7.6, 16), E
NEW = {'shed.d1': ((.30, .33, .36), (.72, .74, .75), (.07, .32, .52)), 'shed.d2': ((.58, .60, .61), (.24, .26, .28), (.70, .36, .05)), 'shed.d3': ((.20, .25, .29), (.66, .69, .70), (.20, .46, .22))}
def modern(id):
    """This century's: flat composite panels behind a level parapet, a glazed corner for the office, a stripe in the firm's colour."""
    t, t2, c = NEW[id]; k = Kit(); E = []; X, F, B = 10.9, 7.9, -7.9; top = 6.9; g = dict(tint=(.13, .14, .15)); steel = (.50, .52, .54)
    f = [('glass', .5, .12, 5.6, 6.0, dict(n=4, rows=[2.4, 3.2, 4.6], solid=(1,), doors=[3.05], panel=c, **g)), ('shutter', 8.0, 0, 11.7, 4.8, dict(tint=steel)), ('shutter', 13.2, 0, 16.9, 4.8, dict(tint=steel)), ('door', 18.4, .12, 19.5, 2.3, dict(tint=steel))]
    l = [('glass', 11.0, .12, 15.3, 6.0, dict(n=3, rows=[2.4, 3.2, 4.6], solid=(1,), panel=c, **g))]; b = [('shutter', 4.0, 0, 7.7, 4.6, dict(tint=steel)), ('door', 10.0, .12, 11.1, 2.3, dict(tint=steel))]; r = [('door', 7.0, .12, 8.1, 2.3, dict(tint=steel))]; q = {'f': f, 'b': b, 'r': r, 'l': l}
    Fs = vol(k, E, -X, X, B, F, 0, top, PAINT, t, f=f, b=b, r=r, l=l); flat(k, -X, X, B, F, top, .45, PAINT, t, PAINT, t2)
    for n, S in Fs.items():
        k.ink(PAINT, tuple(x * .55 for x in t), 1)
        for y in (1.15, 2.3, 3.45, 4.6, 5.75):
            u = 0
            for a, e in sorted((o[1], o[3]) for o in q[n] if o[2] < y < o[4] + .4) + [(S.w, S.w)]:
                if a > u + .05: S.box(k, u, y - .012, 0, a, y + .012, .004)
                u = max(u, e)
        k.ink(PAINT, c, 2); u = 0
        for a, e in sorted((o[1], o[3]) for o in q[n] if o[4] > 5.9) + [(S.w, S.w)]:
            if a > u + .05: S.box(k, u, 6.1, 0, a, 6.55, .03, .004)
            u = max(u, e)
        k.ink(RENDER, (.60, .60, .58), 2); u = 0
        for a, e in sorted((o[1], o[3]) for o in q[n] if o[2] < .5) + [(S.w, S.w)]:
            if a > u + .05: S.box(k, u, -.6, -.02, a, .42, .03, .006)
            u = max(u, e)
    S = Fs['f']; k.ink(METAL, (.55, .57, .59), 1); S.box(k, .4, 2.62, 0, 5.8, 2.78, 1.3, .02); bollards(k, [-X + u for u in (7.6, 12.1, 12.8, 17.3)], F + .5); [lampbox(k, S, u, 5.35) for u in (9.85, 15.05, 18.95)]; firmboard(id, 3.3, 6.02, F + .035, 1.36, 8.6); [plant(k, x, z, top, 2.6, 1.8, 1.3) for x, z in ((-5, 2), (4, -3))]; return k, (22, 7.6, 16), E
MAKES = {**{q: starter for q in SMALL}, **{q: nursery for q in OLD}, **{q: workshop for q in SHOP}, **{q: portal for q in BIG}, **{q: northlight for q in SAW}, **{q: sixties for q in SIX}, **{q: modern for q in NEW}}
public.FIXED = public.FIXED + ('unit.', 'shed.'); MAKES = {id: middle(f) for id, f in MAKES.items()}; public.MAKES.update(MAKES)
