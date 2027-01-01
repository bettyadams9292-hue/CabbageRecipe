"""Houses made from a plan. Each entry in PLANS is one library model: its walls, its roof, and what opens where, read off the old model square on (square.py)
and put right against photographs of the real thing (Docs/BUILDING_REGISTER.md). x runs to the right of someone looking out of the front, as in the game.
An opening is (kind, x0, y0, x1, y1): sash, case (casements with toplights over), pic, wc (frosted), door, bdoor (back door), plain (a planked door)."""
import math, numpy as np
from kit import *
from rebuild import CORNICE, quoins, surround, door, stack, soil, rainwater, flue, pipe, gully, WHITE, LEAD, BLACK, IRON
def arch(k, x0, x1, y, z, s, mat, rise=.055, h=.215):
    """A flat brick arch with a little camber, brick on end."""
    n = max(6, round((x1 - x0 + .16) / .077)); w = (x1 - x0 + .16) / n
    for i in range(n):
        u = (i + .5) / n * 2 - 1; up = rise * (1 - u * u); a = x0 - .08 + i * w; k.ink(mat, (.86, .80, .76) if i % 3 else (.72, .68, .66), 0); k.poly([(a + .004, y - .01 + up * .6, z + s * .007), (a + w - .004, y - .01 + up * .6, z + s * .007), (a + w - .004, y + h + up, z + s * .007), (a + .004, y + h + up, z + s * .007)], (0, 0, s), (0, 1, 0))
def fill(P, side, wall, up):
    """Openings through one wall, as Kit.wall wants them."""
    X = P['X']; o = [q for q in P.get(side, []) if q[0] != 'bay' and (P.get('split') is None or True)]; return [((q[1] + X, q[2], q[3] + X, q[4]) if side == 'front' else (X - q[3], q[2], X - q[1], q[4])) for q in o]
def dress(k, P, q, z, s, extra):
    """What goes in and round one opening."""
    kind, x0, y0, x1, y1 = q[:5]; o = q[5] if len(q) > 5 else {}; side = 'f' if s > 0 else 'b'; upper = y0 > (P.get('split') or 1e9) - .2; head = o.get('head', P.get('uhead' if upper else 'head', 'stone')); DR = P.get('dress', LINTEL); T = P.get('dtint', (.9, .9, .9))
    d = P.get('deep', .11)
    if kind == 'void': return
    if head in ('stone', 'key'): k.ink(DR, T, 1); k.box((x0 - .12, y1 - .004, z - s * d), (x1 + .12, y1 + .20, z + s * .016), .008)
    if head == 'key': m = (x0 + x1) / 2; k.ink(DR, T, 0); k.box((m - .075, y1 - .02, z), (m + .075, y1 + .235, z + s * .045), .012)
    if head == 'hood': k.ink(DR, T, 1); k.box((x0 - .12, y1 - .004, z - s * d), (x1 + .12, y1 + .20, z + s * .02), .008); k.box((x0 - .17, y1 + .20, z - s * .05), (x1 + .17, y1 + .27, z + s * .09), .015)
    if head == 'soldier': arch(k, x0, x1, y1, z, s, P.get('archmat', P['brick']), 0)
    if head == 'arch': arch(k, x0, x1, y1, z, s, P.get('archmat', P['brick']))
    if head == 'tile': k.ink(CLAY, (.8, .75, .7), 0); k.box((x0 - .1, y1, z - s * .02), (x1 + .1, y1 + .06, z + s * .03), .006)
    if kind not in ('door', 'bdoor', 'plain', 'steel', 'garage', 'void'):
        if o.get('sill', P.get('sill', 'stone')) == 'tile': k.ink(CLAY, (.72, .66, .62), 1); k.box((x0 - .05, y0 - .06, z - s * d), (x1 + .05, y0 + .010, z + s * .045), .008)
        else: k.ink(DR, T, 1); k.box((x0 - .07, y0 - .10, z - s * d), (x1 + .07, y0 + .012, z + s * .055), .010)
        zi = s * z - d + .025; a, b = (-x1, -x0) if s > 0 else (x0, x1); up, low = {'sash': (2, 0), 'case': (2, .70), 'pic': (1, 0), 'wc': (2, .68) if P.get('modern') else (2, 0)}.get(kind, (2, 0)); extra.append((side, a, y0, b, y1, zi, zi, up, low, o.get('n')))
        if o.get('surround'): 
            k.ink(DR, T, 1)
            for u0, u1 in ((x0 - .12, x0 + .004), (x1 - .004, x1 + .12)): k.box((u0, y0 - .1, z - s * d), (u1, y1, z + s * .014), .008)
        return
    if kind == 'void': return
    if kind == 'steel': # boarded up by the council: perforated steel sheet on battens, bolted through
        k.ink(METAL, (.50, .51, .53), 1); k.box((x0 - .03, y0 - .02, z - s * .05), (x1 + .03, y1 + .02, z + s * .012), .006); n = max(2, round((x1 - x0) / .55)); k.ink(METAL, (.36, .37, .39), 0)
        for i in range(n + 1): x = x0 + (x1 - x0) * i / n; k.box((x - .022, y0 - .02, z), (x + .022, y1 + .02, z + s * .030), .004)
        for y in (y0 + .02, y1 - .02): k.box((x0 - .03, y - .022, z), (x1 + .03, y + .022, z + s * .030), .004)
        return
    if kind == 'garage': # an up-and-over door in its frame
        k.ink(WOOD, WHITE, 1); [k.box((x - .05, y0, z - s * d), (x + .05, y1, z - s * .02), .005) for x in (x0 + .05, x1 - .05)]; k.box((x0, y1 - .09, z - s * d), (x1, y1, z - s * .02), .005); t = o.get('tint', (.80, .80, .78)); k.hang('g', ((x0 + x1) / 2, y1 - .09, z - s * d), (1, 0, 0), (0, 0, s), x1 - x0 - .2, y1 - y0 - .11); k.ink(PAINT, t, 2); k.box((x0 + .1, y0 + .02, z - s * d), (x1 - .1, y1 - .09, z - s * (d - .03)), .004); n = 14; w = (x1 - x0 - .2) / n; k.level = 1
        for i in range(n): k.box((x0 + .1 + w * (i + .12), y0 + .08, z - s * (d - .03)), (x0 + .1 + w * (i + .88), y1 - .16, z - s * (d - .046)), .006, 'xXyYzZ')
        k.ink(METAL, BLACK, 0); m = (x0 + x1) / 2; k.box((m - .06, y0 + .82, z - s * (d - .046)), (m + .06, y0 + .85, z - s * (d - .085)), .006); k.leaf = -1; return
    m = (x0 + x1) / 2; w = x1 - x0; h = y1 - y0; step = P.get('step', 1); fan = h > 2.25 and kind == 'door'
    if kind == 'plain': # a ledged and planked door
        k.ink(WOOD, WHITE, 1); k.box((x0, y0, z - s * d), (x0 + .06, y1, z - s * (d - .06)), .004); k.box((x1 - .06, y0, z - s * d), (x1, y1, z - s * (d - .06)), .004); k.box((x0, y1 - .06, z - s * d), (x1, y1, z - s * (d - .06)), .004); n = max(4, round((w - .12) / .14)); k.hang('s', (x0 + .06, y0 + .01, z - s * d), (1, 0, 0), (0, 0, s), w - .12, h - .07)
        for i in range(n): a = x0 + .06 + (w - .12) * i / n; b = x0 + .06 + (w - .12) * (i + 1) / n; k.ink(BACKDOOR, (.73, .73, .73), 2); k.box((a + .003, y0 + .01, z - s * d), (b - .003, y1 - .06, z - s * (d - .035)), .004, 'xXzZ')
        k.ink(METAL, BLACK, 0); k.box((x1 - .20, y0 + 1.02, z - s * (d - .035)), (x1 - .10, y0 + 1.05, z - s * (d - .055))); 
        for y in (.35, 1.65): k.box((x0 + .05, y0 + y, z - s * (d - .035)), (x0 + .48, y0 + y + .04, z - s * (d - .044)))
        k.leaf = -1
    else:
        door(k, m, y0, z - s * d, s, w, h, None, True, P.get('frame', (.72, .70, .65)), back=kind == 'bdoor' or P.get('modern') == 2, fan=fan)
        if fan: extra.append((side, *((-x1 + .06, y0 + 2.08, -x0 - .06, y1 - .06) if s > 0 else (x0 + .06, y0 + 2.08, x1 - .06, y1 - .06)), s * z - d - .05, s * z - d - .05, 1, 0, 1))
    k.ink(STONE, (.68, .67, .64), 1); n = max(1, round(y0 / .18))
    if o.get('nostep'): n = -9
    for i in [j for j in range(n + (3 if s < 0 else 0)) if j != n]: k.box((x0 - .06, -.62 if s < 0 else -.2, z - s * d), (x1 + .06, y0 - i * y0 / n, z + s * (.10 + (i + 1) * .24)), .014)
    c = o.get('canopy')
    if c == 'flat': k.ink(WOOD, (.72, .70, .65), 1); k.box((x0 - .28, y1 + .14, z - s * .02), (x1 + .28, y1 + .27, z + s * .62), .01); k.ink(PAINT, LEAD, 1); k.box((x0 - .30, y1 + .27, z - s * .02), (x1 + .30, y1 + .29, z + s * .64), .004); [k.ink(WOOD, (.72, .70, .65), 0) and k.box((x - .03, y1 - .35, z), (x + .03, y1 + .14, z + s * .06), .008) is None and k.box((x - .03, y1 + .08, z), (x + .03, y1 + .14, z + s * .5), .008) for x in (x0 - .16, x1 + .16)]
    if c == 'tile': tilehood(k, P, x0 - .30, x1 + .30, y1 + .18, z, s, o.get('out', .72))
    if c == 'gable': gablehood(k, P, x0 - .32, x1 + .32, y1 + .20, z, s, o.get('out', .80), o.get('posts', True))
    if c == 'round': # a rounded brick porch arch over it, as the thirties liked
        n = 13; r = w / 2 + .10; k.ink(P['brick'], (.80, .74, .70), 0)
        for i in range(n): a, b = math.pi * i / n, math.pi * (i + 1) / n; k.poly([(m + r * math.cos(t) * q, y1 - .02 + r * .72 * math.sin(t) * q, z + s * .008) for t, q in ((a + .015, 1), (b - .015, 1), (b - .015, 1.24), (a + .015, 1.24))], (0, 0, s), (math.cos((a + b) / 2), math.sin((a + b) / 2), 0))
def tilehood(k, P, x0, x1, y, z, s, out, rise=.42):
    """A little lean-to roof of tiles over a door, on timber brackets."""
    k.ink(P['tile'], P.get('ttint', (1, 1, 1)), 1); a, b = z + s * out, z; k.poly([(x0, y, a), (x1, y, a), (x1, y + rise, b), (x0, y + rise, b)], (0, out, s * rise), (1, 0, 0)); k.ink(WOOD, (.72, .70, .65), 1)
    k.box((x0 + .02, y - .15, a - s * .05), (x1 - .02, y - .01, a - s * .02), .005); k.poly([(x0, y - .12, a - s * .03), (x1, y - .12, a - s * .03), (x1, y - .12, b), (x0, y - .12, b)], (0, -1, 0))
    for x, sx in ((x0, -1), (x1, 1)): k.ink(WOOD, (.72, .70, .65), 1); k.poly([(x, y - .12, a), (x, y, a), (x, y + rise, b), (x, y - .12, b)], (sx, 0, 0), (0, 1, 0))
    k.ink(PAINT, LEAD, 1); k.box((x0, y + rise - .05, z - s * .01), (x1, y + rise + .09, z + s * .022), .004); k.ink(WOOD, (.72, .70, .65), 1)
    for x in (x0 + .10, x1 - .10): k.box((x - .035, y - .72, z), (x + .035, y - .12, z + s * .06), .006); k.tube([(x, y - .66, z + s * .05), (x, y - .15, z + s * out * .72)], .032, 6)
def gablehood(k, P, x0, x1, y, z, s, out, posts):
    """A small pitched porch over a door, standing on two posts or on brackets."""
    m = (x0 + x1) / 2; h = (x1 - x0) * .36; a = z + s * out; W = (.72, .70, .65)
    for sx, x in ((-1, x0), (1, x1)):
        k.ink(P['tile'], P.get('ttint', (1, 1, 1)), 1); k.poly([(x + sx * .06, y - .04, a + s * .06), (m, y + h, a + s * .06), (m, y + h, z), (x + sx * .06, y - .04, z)], (sx * h, (x1 - x0) / 2, 0), (0, 0, 1)); k.ink(WOOD, W, 1); k.poly([(x + sx * .06, y - .04, a + s * .065), (m, y + h, a + s * .065), (m, y + h - .13, a + s * .065), (x + sx * .06, y - .17, a + s * .065)], (0, 0, s)); k.box((x - .035, y - .13, z), (x + .035, y - .03, a), .005)
        if posts: k.box((x - .045, 0, a - s * .09), (x + .045, y - .1, a), .008); k.ink(STONE, (.68, .67, .64), 1); k.box((x - .09, -.2, a - s * .14), (x + .09, .12, a + s * .05), .012)
        else: k.box((x - .035, y - .75, z), (x + .035, y - .1, z + s * .06), .006); k.tube([(x, y - .70, z + s * .05), (x, y - .14, z + s * out * .75)], .032, 6)
    k.ink(RENDER, (.95, .94, .90), 1); k.poly([(x0, y - .05, a), (x1, y - .05, a), (m, y + h - .05, a)], (0, 0, s), (0, 1, 0)); k.ink(WOOD, W, 1); k.poly([(x0, y - .06, a), (x1, y - .06, a), (x1, y - .06, z), (x0, y - .06, z)], (0, -1, 0)); k.box((x0, y - .16, a - s * .07), (x1, y - .04, a + s * .012), .006); k.ink(CLAY, (.8, .76, .72), 1); k.tube([(m, y + h + .01, a + s * .06), (m, y + h + .01, z)], .055, 6)
def wing(k, P, extra, x0, x1, out, qs, split=None, upper=None, rise=None):
    """A gabled piece standing forward of the front, with its own roof running back into the main one."""
    F = P['F']; E = P['E']; z = F + out; D = P.get('deep', .11); RG = P.get('RG', (F + P['B']) / 2); sf = (P['YR'] - E) / (F - RG); w = x1 - x0; m = (x0 + x1) / 2; h = rise or w / 2 * sf; BR = P['brick']; H = [(q[1] - x0, q[2], q[3] - x0, q[4]) for q in qs]; G = [(w / 2, E + h)]; Q = dict(P, F=z); zb = lambda y: RG + (P['YR'] - y) / sf
    if split: k.ink(BR); k.wall((x0, 0, z), (1, 0, 0), (0, 0, 1), w, -.02, split, [q for q in H if q[1] < split], D); k.ink(upper, P.get('utint', (1, 1, 1))); k.wall((x0, 0, z + .02), (1, 0, 0), (0, 0, 1), w, split, E, [q for q in H if q[3] > split], D + .02, None, G)
    else: k.ink(BR); k.wall((x0, 0, z), (1, 0, 0), (0, 0, 1), w, -.02, E, H, D, None, G)
    for x, sx in ((x0, -1), (x1, 1)):
        if split: k.ink(BR); k.wall((x, 0, F), (0, 0, 1), (sx, 0, 0), out, -.02, split, (), 0); k.ink(upper, P.get('utint', (1, 1, 1))); k.wall((x, 0, F), (0, 0, 1), (sx, 0, 0), out + .02, split, E, (), 0)
        else: k.ink(BR); k.wall((x, 0, F), (0, 0, 1), (sx, 0, 0), out, -.02, E, (), 0)
    for q in qs: dress(k, Q, q, z, 1, extra)
    for sx in (-1, 1):
        e = m + sx * (w / 2 + .20); ye = E - .20 * h / (w / 2) + .06; ap = E + h + .06; f = z + .20; k.ink(P['tile'], P.get('ttint', (1, 1, 1))); k.poly([(e, ye, f), (m, ap, f), (m, ap, min(F, zb(ap)) - .1), (e, ye, F - .1), ], (sx * h, w / 2, 0), (0, 0, 1)); k.ink(WOOD, (.72, .70, .65), 1); k.poly([(e, ye, f + .004), (m, ap, f + .004), (m, ap - .2, f + .004), (e, ye - .2, f + .004)], (0, 0, 1)); k.poly([(e, ye - .19, f), (m, ap - .19, f), (m, ap - .19, z), (e, ye - .19, z)], (-sx * h, -w / 2, 0), (0, 0, 1)); k.poly([(e, ye - .01, f), (e, ye - .01, F), (e, ye - .19, F), (e, ye - .19, f)], (sx, 0, 0), (0, 1, 0)); k.poly([(e, ye - .19, f), (e, ye - .19, F), (m + sx * w / 2, ye - .19, F), (m + sx * w / 2, ye - .19, f)], (0, -1, 0))
        k.ink(METAL, BLACK, 1); k.gutter((e + sx * .05, ye - .04, F), (e + sx * .05, ye - .04, f - .02))
    k.ink(CLAY, P.get('ridge', (.86, .80, .76)), 1); k.tube([(m, E + h + .08, z + .2), (m, E + h + .08, min(F, zb(E + h)) - .1)], .075, 6)
def leanto(k, P, extra, x0, x1, z1, h0, h1, back):
    """A single storey across the back, its roof falling away from the house."""
    B = P['B']; BR = P.get('rear', P['brick']); D = P.get('deep', .11); w = x1 - x0; H = [(x1 - q[3], q[2], x1 - q[1], q[4]) for q in back]; k.ink(BR); k.wall((x1, 0, z1), (-1, 0, 0), (0, 0, -1), w, -.6, h0, H, D); dp = B - z1
    for x, sx in ((x0, -1), (x1, 1)): k.ink(BR); k.poly([(x, -.6, z1), (x, -.6, B), (x, h1, B), (x, h0, z1)], (sx, 0, 0), (0, 1, 0))
    for q in back: dress(k, dict(P, B=z1), q, z1, -1, extra)
    e = (h1 - h0) / dp * .16; k.ink(P['tile'], P.get('ttint', (1, 1, 1))); k.poly([(x0 - .03, h0 - e + .06, z1 - .16), (x1 + .03, h0 - e + .06, z1 - .16), (x1 + .03, h1 + .06, B), (x0 - .03, h1 + .06, B)], (0, dp, -(h1 - h0)), (1, 0, 0)); k.ink(WOOD, (.72, .70, .65), 1); k.box((x0, h0 - e - .12, z1 - .15), (x1, h0 - e + .04, z1 - .12), .004); k.ink(PAINT, LEAD, 1); k.box((x0, h1 + .02, B - .025), (x1, h1 + .18, B + .01), .004); k.ink(METAL, BLACK, 1); k.gutter((x0, h0 - e, z1 - .2), (x1, h0 - e, z1 - .2)); pipe(k, x1 - .12, z1 - .06, -.6, h0 - .2, .034, -1)
def bay(k, P, q, extra):
    """A bay: canted (three faces at 45 degrees) or square, one storey or two, with its own roof."""
    _, x0, x1, out, rows, o = q; F = P['F']; c = o.get('cant', out); X0, X1 = x0, x1; pts = [(X1, F), (X1 - c, F + out), (X0 + c, F + out), (X0, F)]; BR = o.get('brick', P['brick']); DR = P.get('dress', LINTEL); T = P.get('dtint', (.9, .9, .9)); W = o.get('wood'); top = o.get('top', rows[-1][1] + .30); up = o.get('up', (2, 0)); T = o.get('dt', T)
    if W: DR = WOOD; T = (.72, .70, .65)
    for f, (A, B) in enumerate(((pts[3], pts[2]), (pts[2], pts[1]), (pts[1], pts[0]))):
        a, b = V(A[0], 0, A[1]), V(B[0], 0, B[1]); d = b - a; l = np.linalg.norm(d); d /= l; n = V(-d[2], 0, d[0]); mid = f == 1; g = .11; nw = o.get('n', 1) if mid else 1; pier = o.get('pier', .13)
        cuts = [(g + (l - 2 * g + pier) * i / nw, g + (l - 2 * g + pier) * (i + 1) / nw - pier) for i in range(nw)]
        lo = 0
        for y0, y1 in rows:
            m = o.get('apron', BR) if y0 > 2.4 else BR; k.ink(m); k.wall(a, d, n, l, lo, y0, (), 0); k.ink(DR, T, 1); e = n * .02
            for i in range(nw + 1): # the piers, or posts
                u0 = 0 if i == 0 else cuts[i - 1][1]; u1 = l if i == nw else cuts[i][0]; k.poly([a + d * u0 + e + V(0, y0, 0), a + d * u1 + e + V(0, y0, 0), a + d * u1 + e + V(0, y1 + .04, 0), a + d * u0 + e + V(0, y1 + .04, 0)], n)
                for u, w in ((u0, -1), (u1, 1)):
                    if (i == 0 and w < 0) or (i == nw and w > 0): continue
                    r = a + d * u; k.poly([r + e + V(0, y0, 0), r - n * .09 + V(0, y0, 0), r - n * .09 + V(0, y1, 0), r + e + V(0, y1, 0)], d * w)
            for u0, u1 in cuts: p0, p1 = a + d * u0 - n * .06, a + d * u1 - n * .06; extra.append(('f', -p1[0], y0, -p0[0], y1, p1[2], p0[2], up[0], up[1], 1, 'bay%.1f' % ((x0 + x1) / 2)))
            lo = y1
        k.ink(o.get('apron', BR) if len(rows) > 1 else BR); k.wall(a, d, n, l, lo, top, (), 0)
    line = lambda y: [(p[0], y, p[1]) for p in pts[::-1]]
    for i in (1, 2): # the posts at the corners
        q0, q1, q2 = pts[i - 1], pts[i], pts[(i + 1)]; f = lambda a, b: V((b[1] - a[1]), 0, -(b[0] - a[0])) / math.hypot(b[0] - a[0], b[1] - a[1]); n0, n1 = f(q0, q1), f(q1, q2); at = V(q1[0], 0, q1[1]); k.ink(DR, T, 1)
        for y0, y1 in rows: k.poly([at + n0 * .02 + V(0, y0, 0), at + n1 * .02 + V(0, y0, 0), at + n1 * .02 + V(0, y1 + .04, 0), at + n0 * .02 + V(0, y1 + .04, 0)], n0 + n1)
    k.ink(DR, T)
    for y0, y1 in rows: k.run(line(y0 - .10), [(0, 0), (.06, 0), (.09, .03), (.09, .07), (.02, .10), (0, .10)]); k.run(line(y1), [(0, 0), (.03, 0), (.03, .16), (.09, .16), (.10, .21), (0, .25)])
    rf = o.get('roof', 'hip'); ov = .12; R0 = [(X0 - ov, top, F - .03), (X0 + c - ov * .5, top, F + out + ov), (X1 - c + ov * .5, top, F + out + ov), (X1 + ov, top, F - .03)]; tile = P['tile']
    if rf == 'hip':
        h = o.get('rise', .62); t0, t1 = (X0 + c * .75, top + h, F - .02), (X1 - c * .75, top + h, F - .02); k.ink(tile); k.poly([R0[1], R0[2], t1, t0], (0, 1, 1), (1, 0, 0)); k.poly([R0[0], R0[1], t0], (-1, 1.2, .8), (.7, 0, .7)); k.poly([R0[2], R0[3], t1], (1, 1.2, .8), (.7, 0, -.7)); k.ink(PAINT, LEAD, 0); k.box((X0 + c * .75 - .06, top + h - .03, F - .02), (X1 - c * .75 + .06, top + h + .08, F + .012), .004)
        for a, b in ((R0[1], t0), (R0[2], t1)): k.tube([V(*a) + V(0, .012, 0), V(*b) + V(0, .012, 0)], .035, 6)
    elif rf == 'gable': # its own little gable, half-timbered
        m = (X0 + X1) / 2; h = o.get('rise', 1.5); sf = (P['YR'] - P['E']) / (F - P.get('RG', (F + P['B']) / 2)); zb = lambda y: min(F, P.get('RG', (F + P['B']) / 2) + (P['YR'] - y) / sf); fz = F + out; k.ink(RENDER, (.95, .94, .90)); k.poly([(X0, top, fz + .01), (X1, top, fz + .01), (m, top + h, fz + .01)], (0, 0, 1), (0, 1, 0)); k.ink(WOOD, (.72, .70, .65)); k.poly([(X0, top, fz + .01), (X1, top, fz + .01), (X1, top, F), (X0, top, F)], (0, -1, 0)); [k.poly([(x, top, F), (x, top, fz + .01), (x, top + .02, fz), (x, top + .02, F)], (sx, 0, 0), (0, 1, 0)) for x, sx in ((X0, -1), (X1, 1))]
        k.ink(WOOD, o.get('timber', (.13, .11, .10)), 1); hh = h * (1 - c / (m - X0)); w = (X1 - X0) / 2 - c; k.box((X0 + c, top - .02, fz), (X1 - c, top + .13, fz + .045), .008)
        for i in range(-2, 3): x = m + i * w * .33; k.box((x - .05, top + .1, fz), (x + .05, top + hh * (1 - abs(i) * .33) - .08, fz + .035), .006)
        for sx in (1, -1):
            e = m + sx * ((X1 - X0) / 2 + .16); ye = top - .16; ap = V(m, top + h + .05, fz + .22); a = V(e, ye, fz + .22); k.ink(tile, P.get('ttint', (1, 1, 1))); k.poly([a, ap, (m, ap[1], zb(ap[1])), (e, ye, zb(max(ye, P['E'])))], (sx * h, w, 0), (0, 0, 1)); k.ink(WOOD, (.72, .70, .65)); d = V(0, -.20, 0); k.poly([a, ap, ap + d, a + d], (0, 0, 1)); k.poly([a - V(0, .03, 0), ap - V(0, .03, 0), ap - V(0, .03, .22), a - V(0, .03, .22)], (-sx * .5, -1, 0), (0, 0, 1))
        k.ink(CLAY, (.8, .76, .72), 1); k.tube([(m, top + h + .07, fz + .22), (m, top + h + .07, zb(top + h))], .065, 6)
    elif rf == 'flat': k.ink(PAINT, LEAD); k.poly([V(*p) + V(0, .04, 0) for p in R0], (0, 1, 0)); 
    k.ink(WOOD, (.72, .70, .65), 1); k.run([V(*p) - V(0, .11, 0) for p in R0], [(-.12, 0), (0, 0), (0, .15)], cap=False)
def gutters(k, P, z, s, spans, gy, out):
    gz = z + s * out; k.ink(METAL, BLACK, 1)
    for a, b in spans:
        k.ink(P.get('pipes', METAL), P.get('ptint', BLACK), 1); k.gutter((a, gy, gz), (b, gy, gz))
        for n in range(int((b - a) / .9) + 1): x = min(a + .2 + n * .9, b - .05); k.level = 0; k.box((x - .012, gy - .066, gz - s * .065), (x + .012, gy - .056, gz + s * .062)); k.box((x - .012, gy - .066, gz - s * .065), (x + .012, gy + .02, gz - s * .055))
def roof(k, P):
    """Slates or tiles with proper eaves, verges, hips and ridge."""
    X, F, B, E, YR = P['X'], P['F'], P['B'], P['E'], P['YR']; RG = P.get('RG', (F + B) / 2); ov = P.get('eaves', .24); vo = P.get('verge', .04); ti = P['tile']; tt = P.get('ttint', (1, 1, 1)); hip = P.get('hip'); fas = P.get('fascia', (.72, .70, .65)); sf = (YR - E) / (F - RG); sb = (YR - E) / (RG - B); top = YR + .06; yf = E - sf * ov + .06; yb = E - sb * ov + .06; XX = X + (ov if hip else vo); r = hip if hip else XX
    k.ink(ti, tt); k.poly([(-XX, yf, F + ov), (XX, yf, F + ov), (r, top, RG), (-r, top, RG)], (0, 1, sf), (1, 0, 0)); k.poly([(-XX, yb, B - ov), (XX, yb, B - ov), (r, top, RG), (-r, top, RG)], (0, 1, -sb), (1, 0, 0))
    if hip:
        for sx in (1, -1): k.ink(ti, tt); k.poly([(sx * XX, yf, F + ov), (sx * XX, yb, B - ov), (sx * r, top, RG)], (sx * (YR - E), X - r, 0), (0, 0, 1)); k.ink(CLAY, P.get('ridge', (.86, .80, .76)), 1); [k.tube([(sx * XX, y + .02, z), (sx * r, top + .03, RG)], .075, 6) for y, z in ((yf, F + ov), (yb, B - ov))]
    for e, s, y in ((F + ov, 1, yf), (B - ov, -1, yb)): k.ink(ti, tuple(.7 * c for c in tt)); k.poly([(-XX, y, e), (XX, y, e), (XX, y - .03, e), (-XX, y - .03, e)], (0, 0, s)); k.ink(WOOD, fas); k.poly([(-XX, y - .03, e - s * .03), (XX, y - .03, e - s * .03), (XX, y - .19, e - s * .03), (-XX, y - .19, e - s * .03)], (0, 0, s), (0, 1, 0)); k.poly([(-XX, y - .19, e - s * .03), (XX, y - .19, e - s * .03), (XX, y - .19, e - s * ov), (-XX, y - .19, e - s * ov)], (0, -1, 0))
    if hip:
        for sx in (1, -1): k.ink(WOOD, fas); x = sx * (XX - .03); k.poly([(x, yf - .03, F + ov), (x, yb - .03, B - ov), (x, yb - .19, B - ov), (x, yf - .19, F + ov)], (sx, 0, 0), (0, 1, 0)); k.poly([(x, yf - .19, F + ov), (x, yb - .19, B - ov), (sx * X, yb - .19, B - ov), (sx * X, yf - .19, F + ov)], (0, -1, 0))
    else:
        for sx in (1, -1):
            for e, y in ((F + ov, yf), (B - ov, yb)):
                k.ink(WOOD if P.get('barge') else PAINT, fas if P.get('barge') else (.50, .48, .45)); h = .20 if P.get('barge') else .07; k.poly([(sx * XX, y, e), (sx * XX, top, RG), (sx * XX, top - h, RG), (sx * XX, y - h, e)], (sx, 0, 0))
    k.ink(CLAY, P.get('ridge', (.86, .80, .76)), 1); n = max(4, round(2 * r / .45))
    for i in range(n):
        a, b = -r + 2 * r * i / n, -r + 2 * r * (i + 1) / n - .008
        for s in (1, -1): k.poly([(a, top - .06, RG + s * .15), (b, top - .06, RG + s * .15), (b, top + .055, RG + s * .03), (a, top + .055, RG + s * .03)], (0, 1, s))
        k.poly([(a, top + .055, RG + .03), (b, top + .055, RG + .03), (b, top + .055, RG - .03), (a, top + .055, RG - .03)], (0, 1, 0))
    return sf, sb, RG, yf, yb
def parapet(k, P):
    """A flat lead roof behind a parapet, moulded along the front, its coping weathered."""
    X, F, B, E = P['X'], P['F'], P['B'], P['E']; h = P['flat']; DR = P.get('dress', LINTEL); T = P.get('dtint', (.9, .9, .9)); w = .24; BR = P['brick']
    for a, b in (((-X, E, F - w), (X, E + h, F)), ((-X, E, B), (X, E + h * .55, B + w)), ((-X, E, B + w), (-X + w, E + h * .8, F - w)), ((X - w, E, B + w), (X, E + h * .8, F - w))): k.ink(BR if a[2] > 0 or a[1] else BR, P.get('btint', (1, 1, 1)), 2); k.box(a, b, 0, 'xXzZ'); k.ink(DR, T, 1); k.box((a[0] - .02, b[1], a[2] - .05), (b[0] + .02, b[1] + .09, b[2] + .05), .015)
    k.ink(DR, T, 1); k.run([(-X, E - .36, F), (X, E - .36, F)], CORNICE) if not P.get('plaincap') else None; k.ink(PAINT, LEAD); k.poly([(-X, E + .02, B), (X, E + .02, B), (X, E + .14, F), (-X, E + .14, F)], (0, 1, 0))
    for i in range(int(2 * X / .7)): x = -X + .5 + i * .7; k.level = 0; k.box((x - .02, E + .02, B + .3), (x + .02, E + .15, F - .3), 0, 'xXYzZ')
    return 0, 0, (F + B) / 2, E, E
def garden(k, P, G, g0, g1, rail=False):
    """A small front garden: low wall and coping, piers at the gate, a path to the door."""
    X, F = P['X'], P['F']; w = .115; m = P.get('gwall', P['brick']); DR = P.get('dress', LINTEL); T = P.get('dtint', (.9, .9, .9)); H = .55 if rail else .82
    for a, b in ((-X, g0 - .30), (g1 + .30, X)):
        if b - a < .08: continue
        k.ink(m); k.box((a, -.2, G - w), (b, H, G + w), 0, 'xXzZ'); k.ink(DR, T, 1); k.box((a, H, G - w - .04), (b, H + .08, G + w + .04), .018)
        if rail:
            k.ink(METAL, IRON, 1); k.box((a + .05, H + .50, G - .012), (b - .05, H + .535, G + .012)); k.level = 0
            for i in range(int((b - a - .1) / .12)): x = a + .1 + i * .12; k.box((x - .008, H + .08, G - .008), (x + .008, H + .62, G + .008))
    for sx in (1, -1): x = sx * (X - .06); k.ink(m); k.box((x - .06, -.2, F), (x + .06, H, G - w), 0, 'xXzZ'); k.ink(DR, T, 1); k.box((x - .10 if sx > 0 else x - .06, H, F), (x + .06 if sx > 0 else x + .10, H + .07, G - w - .04), .012)
    for x in (g0 - .15, g1 + .15): k.ink(m); k.box((x - .14, -.2, G - .15), (x + .14, 1.08, G + .15), 0, 'xXzZ'); k.ink(DR, T, 1); k.box((x - .19, 1.08, G - .20), (x + .19, 1.17, G + .20), .02)
    k.ink(CLAY, (.95, .90, .86)); k.poly([(g0 + .02, .035, F + .3), (g1 - .02, .035, F + .3), (g1 - .02, .035, G + w), (g0 + .02, .035, G + w)], (0, 1, 0)); k.ink(STONE, (.62, .61, .59)); k.poly([(g1 - .02, .028, F - .05), (X - .1, .028, F - .05), (X - .1, .028, G - w), (g1 - .02, .028, G - w)], (0, 1, 0)); k.poly([(-X + .1, .028, F - .05), (g0 + .02, .028, F - .05), (g0 + .02, .028, G - w), (-X + .1, .028, G - w)], (0, 1, 0))
def offshoot(k, P, extra, x0, x1, z1, h0, h1, back, left=()):
    """The scullery wing at the back: slates falling to the yard, its own windows. h0 the height of its wall at x0 (over the yard), h1 at x1 (the party wall)."""
    B = P['B']; BR = P.get('rear', P['brick']); D = P.get('deep', .11); w = x1 - x0; hl = min(h0, h1)
    for q in back: pass
    H = [(x1 - q[3], q[2], x1 - q[1], q[4]) for q in back]; k.ink(BR); k.wall((x1, 0, z1), (-1, 0, 0), (0, 0, -1), w, -.6, hl, H, D); k.poly([(x0, hl, z1), (x1, hl, z1), (x1 if h1 > h0 else x0, max(h0, h1), z1)], (0, 0, -1), (0, 1, 0))
    for x, h, sx in ((x0, h0, -1), (x1, h1, 1)): k.ink(BR); k.wall((x, 0, z1), (0, 0, 1), (sx, 0, 0), B - z1 + .02, -.6, h, [(q[1] - z1, q[2], q[3] - z1, q[4]) for q in left] if sx < 0 else [], D)
    Q = dict(P, B=z1)
    for q in back: dress(k, Q, q, z1, -1, extra)
    for q in left: # what opens on the yard
        z0, y0, z2, y1 = q[1:5]; DR = P.get('dress', LINTEL); T = P.get('dtint', (.9, .9, .9)); k.ink(DR, T, 1); sb = lambda a, b, c, d, i, o: k.box((x0 - o, b, a), (x0 + i, d, c), .008); sb(z0 - .12, y1 - .004, z2 + .12, y1 + .20, D, .016)
        if q[0] in ('plain', 'bdoor'):
            k.ink(WOOD, WHITE, 1); sb(z0, y0, z0 + .06, y1, D, -D + .06); sb(z2 - .06, y0, z2, y1, D, -D + .06); sb(z0, y1 - .06, z2, y1, D, -D + .06); n = 6
            for i in range(n): a = z0 + .06 + (z2 - z0 - .12) * i / n; k.ink(BACKDOOR, (.73, .73, .73), 2); sb(a + .003, y0 + .01, a + (z2 - z0 - .12) / n - .003, y1 - .06, D, -D + .035)
            k.ink(METAL, BLACK, 0); sb(z0 + .10, y0 + 1.02, z0 + .20, y0 + 1.05, D - .05, -D + .06); [sb(z2 - .48, y0 + y, z2 - .05, y0 + y + .04, D - .03, -D + .046) for y in (.35, 1.65)]; k.ink(STONE, (.68, .67, .64), 1); sb(z0 - .06, -.62, z2 + .06, y0, D, .30)
        else: sb(z0 - .07, y0 - .10, z2 + .07, y0 + .012, D, .055); extra.append(('l', -z2, y0, -z0, y1, -(x0 + D - .025), -(x0 + D - .025), 2, 0))
    k.ink(P['tile'], P.get('ttint', (1, 1, 1))); n = V(h0 - h1, w, 0); a = .14; e = (h1 - h0) / w * a; k.poly([(x0 - a, h0 - e + .05, z1 - .12), (x1, h1 + .05, z1 - .12), (x1, h1 + .05, B), (x0 - a, h0 - e + .05, B)], n, (0, 0, 1)); k.ink(WOOD, (.72, .70, .65)); k.poly([(x0 - a, h0 - e + .05, z1 - .121), (x1, h1 + .05, z1 - .121), (x1, h1 - .12, z1 - .121), (x0 - a, h0 - e - .12, z1 - .121)], (0, 0, -1)); k.poly([(x0 - a, h0 - e + .05, z1 - .12), (x0 - a, h0 - e + .05, B), (x0 - a, h0 - e - .10, B), (x0 - a, h0 - e - .10, z1 - .12)], (-1, 0, 0))
    k.ink(METAL, BLACK, 1); k.gutter((x0 - a - .05, h0 - e, B), (x0 - a - .05, h0 - e, z1 - .12)); pipe(k, x0 - .06, z1 + .12, -.6, h0 - .2, .034, -1)
def boards(k, at, along, n, width, y0, y1, holes, deep, tint, pitch=.15):
    """Weatherboarding: each board laps the one below."""
    at, along, n = V(*at), V(*along), V(*n); m = round((y1 - y0) / pitch); h = (y1 - y0) / m; k.ink(WOOD, tint)
    for i in range(m):
        a, b = y0 + i * h, y0 + (i + 1) * h; cut = sorted((u0, u1) for u0, v0, u1, v1 in holes if v0 < b - .01 and v1 > a + .01); u = 0
        for c, d in cut + [(width, width)]:
            if c - u > .02: p, q = at + along * u, at + along * c; k.poly([p + n * .034 + V(0, a, 0), q + n * .034 + V(0, a, 0), q + n * .012 + V(0, b, 0), p + n * .012 + V(0, b, 0)], n, (0, 1, 0)); k.level = 1; k.poly([p + n * .034 + V(0, a, 0), q + n * .034 + V(0, a, 0), q + n * .012 + V(0, a, 0), p + n * .012 + V(0, a, 0)], (0, -1, 0)); k.level = 2
            u = d
def deck(k, P):
    """The walkway: a concrete slab on brick piers, iron railings, and the roof carried out over it."""
    X, F = P['X'], P['F']; D = 2.68; k.ink(CONC, (.86, .85, .82), 1); k.box((-X, 2.66, F - .02), (X, 2.90, D), .015); k.box((-X, -.2, F - .02), (X, .10, D), .015)
    n = 5
    for i in range(n): x = -X + .18 + (2 * X - .36) * i / (n - 1); k.ink(P['brick']); k.box((x - .17, -.2, D - .36), (x + .17, 2.66, D - .02), 0, 'xXzZ'); k.ink(PAINT, (.20, .21, .22), 1); k.box((x - .045, 2.9, D - .13), (x + .045, 5.32, D - .04), .006)
    k.ink(METAL, IRON, 1); k.box((-X, 3.92, D - .11), (X, 3.97, D - .05), .008); k.box((-X, 3.02, D - .10), (X, 3.05, D - .06)); k.level = 0
    for i in range(int(2 * X / .115)): x = -X + .06 + i * .115; k.box((x - .008, 3.05, D - .088), (x + .008, 3.92, D - .072))
    k.ink(WOOD, (.72, .70, .65), 1); k.box((-X - .04, 5.20, F), (X + .04, 5.30, D + .16), .006); k.ink(PAINT, LEAD, 1); k.box((-X - .06, 5.30, F), (X + .06, 5.36, D + .20), .004); k.ink(METAL, BLACK, 1); k.gutter((-X, 5.28, D + .24), (X, 5.28, D + .24)); pipe(k, X - .02, D - .02, 0, 5.2, .034, 1)
def masonry(k, at, along, n, width, y0, y1, holes, tint, gab=None, seed=3):
    """Coursed sandstone: blocks of all lengths, no two quite one colour, standing a little proud of the pointing."""
    rng = np.random.default_rng(seed); at, along, n = V(*at), V(*along), V(*n); y = y0; top = gab[1] if gab else y1; k.level = 2; odd = 0
    while y < top - .05:
        h = min(rng.choice([.17, .20, .23, .26]), top - y); a, b = y, y + h; m = .5 * (a + b); lo, hi = 0, width
        if m > y1: t = (m - y1) / (gab[1] - y1); lo, hi = gab[0] * t, width - (width - gab[0]) * t
        cut = sorted((u0 - .02, u1 + .02) for u0, v0, u1, v1 in holes if v0 < b - .03 and v1 > a + .03); u = lo; odd ^= 1
        for c, d in cut + [(hi, hi)]:
            v = u; first = True
            while v < c - .06:
                w = min(rng.uniform(.26, .62) * (.6 if first and odd else 1), c - v); w = c - v if c - v - w < .14 else w; first = False; j = rng.uniform(.84, 1.10); wrm = rng.uniform(-.05, .05); k.ink(STONE, tuple(q * j * g for q, g in zip(tint, (1 + wrm, 1, 1 - wrm * 1.6))), 1); o = n * rng.uniform(.008, .020); p, q = at + along * (v + .006), at + along * (v + w - .006); k.poly([p + o + V(0, a + .006, 0), q + o + V(0, a + .006, 0), q + o + V(0, b - .006, 0), p + o + V(0, b - .006, 0)], n, (0, 1, 0)); v += w
            u = max(u, d)
        y += h
def turned(k, sub, at, deg):
    """Put a piece that was made square-on at the origin where it belongs, turned."""
    a = math.radians(deg); c, q = math.cos(a), math.sin(a); R = np.array([[c, 0, q], [0, 1, 0], [-q, 0, c]]); o = len(k.P); at = V(*at)
    for p, n, t in zip(sub.P, sub.N, sub.T): k.P.append(R @ p + at); k.N.append(R @ np.asarray(n, float)); u = R @ np.array(t[:3], float); k.T.append((*u, t[3]))
    k.U += sub.U; k.C += sub.C; k.S += sub.S; b = len(k.doors); k.of += [q + b if q >= 0 else -1 for q in sub.of]; k.doors += [[d[0], R @ d[1] + at, R @ d[2], R @ d[3], d[4], d[5]] for d in sub.doors]
    for l in k.tri: k.tri[l] += [tuple(i + o for i in f) for f in sub.tri[l]]
    return lambda x, z: tuple((R @ V(x, 0, z) + at)[[0, 2]])
def glazing(k, P, extra, x0, x1, cols, rows, z, tint=(.20, .21, .22)):
    """A wall of glass in an aluminium grid. rows: (y0, y1, solid?)."""
    k.ink(PAINT, tint, 1); ys = sorted({y for q in rows for y in q[:2]})
    for x in cols: k.box((x - .035, ys[0], z - .10), (x + .035, ys[-1], z + .045), .006)
    for y in ys: k.box((x0, y - .035, z - .10), (x1, y + .035, z + .035), .006)
    for y0, y1, solid in rows:
        for a, b in zip(cols, cols[1:]):
            if solid: k.ink(PAINT, (.16, .22, .26), 2); k.box((a + .03, y0 + .03, z - .06), (b - .03, y1 - .03, z - .035), 0, 'Z')
            else: extra.append(('f', -b + .03, y0 + .03, -a - .03, y1 - .03, z - .05, z - .05, 1, 0, 1))
def entrance(k, P, extra):
    """The way into an eighties office: two storeys of glass, a pair of doors, a flat canopy on two steel legs."""
    F = P['F']; z = F - .12; c = [-2.92, -2.10, -.50, .76]; glazing(k, P, extra, -2.92, .76, c, [(.14, 2.36, False), (2.36, 3.95, False), (3.95, 4.95, True), (4.95, 7.55, False)], z)
    k.ink(PAINT, (.20, .21, .22), 1); k.box((-1.34, .14, z - .08), (-1.26, 2.36, z + .02), .005); k.box((-2.08, .14, z - .06), (-.52, .36, z + .012), .004); k.ink(METAL, (.95, .96, .98), 0)
    for x in (-1.44, -1.16): k.tube([(x, .95, z + .02), (x, .95, z + .075), (x, 1.55, z + .075), (x, 1.55, z + .02)], .016, 6)
    k.ink(CONC, (.80, .79, .76), 1); k.box((-3.25, -.5, F - .05), (1.10, .14, F + 1.75), .015); k.box((-3.25, -.5, F + 1.75), (1.10, .0, F + 2.10), .015)
    k.ink(PAINT, (.24, .25, .27), 1); k.box((-3.30, 2.62, F - .05), (1.14, 2.86, F + 1.70), .012); k.ink(PAINT, LEAD, 1); k.box((-3.27, 2.86, F - .05), (1.11, 2.88, F + 1.67), .004); k.ink(METAL, (.60, .61, .63), 1)
    for x in (-3.10, .94): k.lathe((x, .14, F + 1.50), [(.05, 0), (.05, 2.5)], 8); k.box((x - .1, .14, F + 1.40), (x + .1, .16, F + 1.60), .004)
    for x in (-3.18, 1.02): k.tube([(x, .14, F + .3), (x, 1.05, F + .3), (x, 1.05, F + 1.30), (x, .14, F + 1.30)], .022, 6)
    bands(k, P)
def bands(k, P):
    """Two courses of darker brick at the sills and heads, as they did to cheer up a plain box."""
    X, F, B = P['X'], P['F'], P['B']; k.ink(SOOT, (.95, .92, .90), 1)
    for y in (1.40, 3.50, 5.16, 7.22):
        for a, b in ((-X, -2.95), (.80, X)): k.box((a, y, F - .02), (b, y + .15, F + .012), 0, 'ZyY')
        k.box((-X, y, B - .012), (X, y + .15, B + .02), 0, 'zyY'); [k.box((min(sx * X, sx * (X + .012)), y, B), (max(sx * X, sx * (X + .012)), y + .15, F), 0, 'xXyY') for sx in (1, -1)]
    k.ink(METAL, BLACK, 1); [pipe(k, x, B - .06, 0, 7.9, .05, -1) for x in (-8.6, 0, 8.6)]
    k.ink(PAINT, (.40, .41, .42), 1); y = P['E'] + .15; k.box((-6, y, -3), (-3.6, y + 1.05, -1.2), .03); k.box((2, y, -5), (4.2, y + .85, -3.4), .03)
def pub(P):
    """A corner house: the corners cut off for the doors, dressed windows above, a hipped slate roof with a big stack either side."""
    k = Kit(); extra = []; X, F, B, E, T0 = 4.20, 4.10, -4.15, 6.35, 3.60; c = X - 3.38; GR = (.10, .20, .14); BR = RED; D = .11; DR = (.92, .88, .80); Q = dict(P, X=X, brick=BR, dress=STONE, dtint=DR)
    ups = [(x - .42, 3.78, x + .42, 5.50) for x in (1.82, 0, -1.82)]; xf = X - c; k.ink(BR); k.wall((-xf, 0, F), (1, 0, 0), (0, 0, 1), 2 * xf, T0, E, [(a + xf, b, d + xf, e) for a, b, d, e in ups], D)
    for q in ups: dress(k, Q, ('sash', *q, dict(head='key')), F, 1, extra)
    w = c * math.sqrt(2)
    for sx in (1, -1): # the cut corners: a painted front with the door in it, a narrow window over
        s_ = Kit(); ex = []; s_.ink(BR); s_.wall((-w / 2, 0, 0), (1, 0, 0), (0, 0, 1), w, T0, E, [(w / 2 - .28, 3.78, w / 2 + .28, 5.50)], D); dress(s_, Q, ('sash', -.28, 3.78, .28, 5.50, dict(head='key')), 0, 1, ex)
        s_.ink(WOOD, GR); s_.wall((-w / 2, 0, 0), (1, 0, 0), (0, 0, 1), w, -.2, T0, [(w / 2 - .43, .14, w / 2 + .43, 2.62)], .16); dress(s_, dict(Q, deep=.16), ('door', -.43, .14, .43, 2.62, dict(head='none')), 0, 1, ex); s_.ink(WOOD, GR, 1)
        for x in (-w / 2 + .09, w / 2 - .09): s_.box((x - .085, 0, 0), (x + .085, 3.0, .07), .01); s_.box((x - .10, 0, 0), (x + .10, .34, .09), .01)
        s_.box((-w / 2, 2.98, 0), (w / 2, 3.46, .06), .006); s_.run([(-w / 2, 3.44, 0), (w / 2, 3.44, 0)], [(0, 0), (.06, 0), (.10, .05), (.17, .09), (.17, .14), (0, .18)])
        for x in (-.34, .34): s_.ink(METAL, (.55, .42, .20), 0); s_.tube([(x * 1.5, 2.86, .05), (x * 1.5, 2.94, .16), (x * 1.5, 2.88, .22)], .012, 5); s_.lathe((x * 1.5, 2.66, .22), [(.0, .0), (.055, .04), (.06, .16), (.02, .22)], 6)
        f = turned(k, s_, (sx * (X - c / 2), 0, F - c / 2), 45 * sx)
        for q in ex: (xa, za), (xb, zb) = f(-q[1], q[5]), f(-q[3], q[5]); extra.append(('f', -xa, q[2], -xb, q[4], za, zb, *q[7:10], f'corner{sx}{q[2]:.0f}'))
    side = [('sash', -3.05, 1.12, -1.85, 2.72, dict(n=2, head='key')), ('sash', .35, 1.12, 1.85, 2.72, dict(n=3, head='key')), ('sash', -2.90, 3.78, -2.06, 5.50, dict(head='key')), ('sash', .68, 3.78, 1.52, 5.50, dict(head='key'))]; z1 = F - c
    for sx in (1, -1):
        k.ink(BR); k.wall((sx * X, 0, B), (0, 0, 1), (sx, 0, 0), z1 - B, -.2, E, [(q[1] - B, q[2], q[3] - B, q[4]) for q in side], D)
        for q in side:
            s_ = Kit(); ex = []; dress(s_, Q, (q[0], -q[3] * sx if sx > 0 else q[1], q[2], -q[1] * sx if sx > 0 else q[3], q[4], q[5]), 0, 1, ex); turned(k, s_, (sx * X, 0, 0), 90 * sx); z0, y0, zz, y1 = q[1:5]; e = (z0, y0, zz, y1) if sx > 0 else (-zz, y0, -z0, y1); extra.append(('r' if sx > 0 else 'l', *e, X - D + .025, X - D + .025, 2, 0, q[5].get('n')))
        k.ink(STONE, DR, 1); k.box((min(sx * X, sx * (X + .04)), -.2, B), (max(sx * X, sx * (X + .04)), .62, z1), .012)
    back = [('bdoor', 1.60, .14, 2.56, 2.30, dict(head='stone')), ('wc', .20, 1.45, .80, 2.35, dict(head='stone')), ('wc', -.90, 1.45, -.30, 2.35, dict(head='stone')), ('sash', -3.20, 1.15, -2.05, 2.62, dict(n=2, head='stone')), ('sash', 1.75, 3.78, 2.60, 5.40, dict(head='stone')), ('wc', .22, 4.20, .80, 5.30, dict(head='stone')), ('sash', -2.75, 3.78, -1.90, 5.40, dict(head='stone'))]; k.ink(DARK); k.wall((X, 0, B), (-1, 0, 0), (0, 0, -1), 2 * X, -.2, E, [(X - q[3], q[2], X - q[1], q[4]) for q in back], D)
    for q in back: dress(k, Q, q, B, -1, extra)
    soil(k, -.10, B, E + .7, [(.5, 1.25, True), (-.6, 1.25, True), (.5, 4.0, True)]); flue(k, -1.55, 2.2, B); n = 9
    for i in range(n): x = -3.20 + 1.15 * (i + .5) / n; k.ink(PAINT, (.045, .045, .05), 0); k.box((x - .009, 1.17, B - .035), (x + .009, 2.60, B - .017))
    # Cornice, and the roof: seven slopes to a short ridge.
    ring_ = [(X, B), (-X, B), (-X, z1), (-xf, F), (xf, F), (X, z1)]; path = [(-X, E - .40, B), (-X, E - .40, z1), (-xf, E - .40, F), (xf, E - .40, F), (X, E - .40, z1), (X, E - .40, B)]; k.ink(STONE, DR, 1); k.run(path, CORNICE); ov = .32; e = E + .12; YR = 8.95; r0, r1 = V(-1.0, YR, 0), V(1.0, YR, 0)
    O = lambda p, a: V(p[0] + np.sign(p[0]) * a * (1 if abs(p[0]) > xf + .01 else .42), e, p[1] + (np.sign(p[1]) * a * (1 if abs(abs(p[1]) - F) < .06 else .42)))
    R = [O(p, ov) for p in ring_]; k.ink(SLATE); faces = [((0, 1), (r0, r1)), ((1, 2), (r0,)), ((2, 3), (r0,)), ((3, 4), (r1, r0)), ((4, 5), (r1,)), ((5, 0), (r1,))]
    for (a, b), top in faces:
        d = R[b] - R[a]; pts = [R[a], R[b], *top]; n_ = np.cross(R[b] - R[a], top[0] - R[a]); n_ = n_ if n_[1] > 0 else -n_; k.ink(SLATE); k.poly(pts, n_, d); out = V(n_[0], 0, n_[2]); k.ink(PAINT, LEAD); k.poly([R[a], R[b], R[b] - V(0, .07, 0), R[a] - V(0, .07, 0)], out)
    k.ink(CLAY, (.8, .75, .72), 1)
    for i, p in enumerate(R): k.tube([p + V(0, .03, 0), (r1 if p[0] > 0 else r0) + V(0, .04, 0)], .07, 6)
    k.tube([r0 + V(0, .04, 0), r1 + V(0, .04, 0)], .08, 6)
    for sx in (1, -1): stack(k, sx * 2.55, -.9, .36, .70, 7.1, 1.75, 5, BR); k.ink(PAINT, LEAD, 1); k.box((sx * 2.55 - .41, 7.0, -1.65), (sx * 2.55 + .41, 7.75, -.15), .01)
    return k, P['size'], extra
def smart(k, P):
    """Dressed stone for a front that was meant to impress: moulded surrounds and keystones to the windows, cut stones up the corners, a string between the floors."""
    X, F, E = P['X'], P['F'], P['E']; DR = P.get('dtint', (.9, .9, .9)); T0 = P['shop'][0]
    for q in P['front']: surround(k, (0, 0, F), (1, 0, 0), (0, 0, 1), q[1], q[2], q[3], q[4], tint=DR, stone=P.get('dress', STONE))
    k.ink(P.get('dress', STONE), DR, 1); ys = sorted({q[2] for q in P['front']}); k.run([(-X, ys[1] - .42, F), (X, ys[1] - .42, F)], [(0, 0), (.05, 0), (.05, .10), (.09, .13), (.09, .18), (0, .22)])
    n = round((E - .48 - T0 - .1) / .30); h = (E - .48 - T0 - .1) / n
    for sx in (1, -1):
        for i in range(n): w = (.46, .29)[i % 2]; y = T0 + .1 + i * h; k.box((min(sx * X, sx * (X - w)), y + .006, F - .02), (max(sx * X, sx * (X - w)), y + h - .006, F + .032), .012)
# Most of the old models were four metres from front wall to back: nobody could live in one (Leeko, 1 January 2027: "you enter too close to the stairs, the character is disproportionate to everything around him"). These go
# further back into their yards, as a real terrace does: the street front, the front slope, the chimney and every opening stay put, and the back slope runs on down. Metres added; Town/Deeper.cs and plan.py move the
# middle of each house back by half of it, and a house without the yard for it gets the shallow one still (its own id and an s: always shut).
DEEP = {'ns048': 2.6, 'dfcrutfw': 2.3, '1wziw98c': 2.3, 'ns051': 2.3, 'ns052': 2.3, 'qfn6cfjv': 2.1, 'o7qvar85': 1.8, 'tyeutkk8': 2.3, 'ns038': 2.2, 'wp616slp': 2.8, 'ji1y3hr1': 2.5, 'ns068': 1.0, 'ns031': .8, '38edw8ne': 1.9, 'kkm2fgkl': 2.6}
def deepen(k, extra, e):
    """the middle of it back in the middle"""
    if e:
        r = V(0, 0, e / 2); k.P = [p + r for p in k.P]; k.doors = [(a, h + r, *o) for a, h, *o in k.doors]; k.rooms = [(a, b, c + e / 2, d + e / 2, *o) for a, b, c, d, *o in k.rooms]
        for i, q in enumerate(extra):
            q = list(q)
            if q[0] in 'fb': o = e / 2 if q[0] == 'f' else -e / 2; q[5] += o; q[6:7] = [v + o for v in q[6:7]]
            else: o = e / 2 if q[0] == 'r' else -e / 2; q[1] += o; q[3] += o
            extra[i] = tuple(q)
    return True
def house(id):
    P = dict(PLANS[id]); base = P.pop('like', None)
    if base: q = dict(PLANS[base]); q.update(P); P = q
    if P['size'][0] < 7.5 and not P.get('alone'): P['X'] = P['size'][0] / 2   # a house in a row is exactly as wide as its plot, so neighbours meet: no gap, no overlap (team/widths.py)
    if P.get('build'): return P['build'](P)
    k = Kit(); extra = []; X, F, B, E, YR = P['X'], P['F'], P['B'], P['E'], P['YR']; BR = P['brick']; UP = P.get('upper', BR); sp = P.get('split'); D = P.get('deep', .11); RG = P.get('RG', (F + B) / 2)
    fd = sorted((q for q in P.get('front', []) if q[0] in ('door', 'plain')), key=lambda q: q[1]); nh = len(fd) if len(fd) > 1 and X > 3.7 else 1; fl = min([q[2] for q in fd + [q for q in P.get('back', []) if q[0] in ('bdoor', 'plain')]] or [.15]); k.rooms += [(-X + 2 * X * i / nh, -X + 2 * X * (i + 1) / nh, B, F, fl, E) for i in range(nh)]   # one home to each front door
    for side, z, s in (('front', F, 1), ('back', B, -1)):
        at, al, n = ((-X, 0, F), (1, 0, 0), (0, 0, 1)) if s > 0 else ((X, 0, B), (-1, 0, 0), (0, 0, -1)); H = fill(P, side, z, 0)
        for q in P.get(side, []):
            if q[0] == 'bay': r = q[4]; H.append((q[1] + X + .12, r[0][0], q[2] + X - .12, q[5].get('top', r[-1][1] + .3) - .05))
        bk = BR if s > 0 else P.get('rear', BR); ub = UP if s > 0 else P.get('urear', P.get('rear', UP))
        T0 = P.get('shop', (0, 0))[0] if s > 0 else 0
        if T0: k.ink(BR, P.get('btint', (1, 1, 1))); k.wall(at, al, n, 2 * X, T0, E, H, D); hf = P['shop'][1]; [k.box((min(x0, x1), -.2, F - .47), (max(x0, x1), T0, F), 0, 'xXzZ') for x0, x1 in ((-X, -hf - .005), (hf + .005, X)) if abs(x1 - x0) > .02]
        elif sp is None: k.ink(bk, P.get('btint', (1, 1, 1))); k.wall(at, al, n, 2 * X, -.02, E, H, D)
        else:
            k.ink(bk, P.get('btint', (1, 1, 1))); k.wall(at, al, n, 2 * X, -.02, sp, [h for h in H if h[1] < sp - .1], D); big = [h for h in H if h[3] > sp + .1]
            if ub == WOOD: k.ink(PAINT, (.4, .4, .4)); k.wall(at, al, n, 2 * X, sp, E, big, D); boards(k, at, al, n, 2 * X, sp, E, big, D, P.get('utint', (.80, .79, .74)))
            else: zz = P.get('jut', .03) if ub == RENDER else 0; k.ink(ub, P.get('utint', (1, 1, 1))); a2 = (at[0], 0, at[2] + s * zz); k.wall(a2, al, n, 2 * X, sp, E, big, D + zz)
            if P.get('band'): k.ink(P.get('dress', LINTEL), P.get('dtint', (.9, .9, .9)), 1); k.box((-X, sp - .07, z - s * .02), (X, sp + .07, z + s * .055), .012)
        P['_z'] = z
        if P.get('masonry'): masonry(k, at, al, n, 2 * X, 0, E, H, P['masonry'], None, 3 if s > 0 else 5)
        for q in P.get(side, []):
            if q[0] == 'bay': bay(k, P, q, extra)
            else: dress(k, P, q, z, s, extra)
    for sx, name in ((1, 'side+'), (-1, 'side-')):
        win = P.get(name, []); H = [(q[1] - B, q[2], q[3] - B, q[4]) for q in win]; gab = None if P.get('hip') or P.get('flat') else [(RG - B, YR)]; bk = P.get('rear', BR); at = (sx * X, 0, B)
        if P.get('shop'): T0 = P['shop'][0]; k.ink(bk, P.get('btint', (1, 1, 1))); k.wall(at, (0, 0, 1), (sx, 0, 0), F - B - .46, -.02, T0, [h for h in H if h[1] < T0 - .1], D); k.wall(at, (0, 0, 1), (sx, 0, 0), F - B, T0, E, [h for h in H if h[3] > T0 + .1], D, None, gab)
        elif sp is None or UP == BR: k.ink(bk, P.get('btint', (1, 1, 1))); k.wall(at, (0, 0, 1), (sx, 0, 0), F - B, -.02, E, H, D, None, gab)
        else: k.ink(bk, P.get('btint', (1, 1, 1))); k.wall(at, (0, 0, 1), (sx, 0, 0), F - B, -.02, sp, [h for h in H if h[1] < sp - .1], D); k.ink(UP if UP != WOOD else P.get('gable', bk), P.get('utint', (1, 1, 1)) if UP != WOOD else (1, 1, 1)); k.wall(at, (0, 0, 1), (sx, 0, 0), F - B, sp, E, [h for h in H if h[3] > sp + .1], D, None, gab)
        if P.get('masonry'): masonry(k, at, (0, 0, 1), (sx, 0, 0), F - B, 0, E, H, P['masonry'], (RG - B, YR), 7)
        for q in win:
            z0, y0, z1, y1 = q[1:5]; DR = P.get('dress', LINTEL); T = P.get('dtint', (.9, .9, .9)); k.ink(DR, T, 1); w = lambda a, b, c, d, i, o: k.box((sx * (X - i), b, a), (sx * (X + o), d, c), .008)
            w(z0 - .1, y1 - .004, z1 + .1, y1 + .18, D, .016); w(z0 - .06, y0 - .1, z1 + .06, y0 + .012, D, .05); e = (z0, y0, z1, y1) if sx > 0 else (-z1, y0, -z0, y1); u = {'case': (2, .7), 'pic': (1, 0)}.get(q[0], (2, 0)); extra.append(('r' if sx > 0 else 'l', *e, X - D + .025, X - D + .025, *u))
    sf, sb, RG, yf, yb = parapet(k, P) if P.get('flat') else roof(k, P); ov = P.get('eaves', .24)
    if P.get('cornice'): # a stone cornice on brackets
        k.ink(P.get('dress', LINTEL), P.get('dtint', (.9, .9, .9)), 1); k.run([(-X, E - .46, F), (X, E - .46, F)], CORNICE); n = round(2 * X / .36)
        for i in range(n): x = -X + 2 * X * (i + .5) / n; k.level = 0; k.box((x - .055, E - .40, F), (x + .055, E - .22, F + .19), .012)
    # corbelled brick under the eaves, where there is
    if P.get('corbel'):
        for z, s in ((F, 1), (B, -1)): k.ink(UP if UP < 4 or UP == LOCAL else BR, (.93, .92, .91), 1); k.box((-X, E - .15, z - s * .02), (X, E - .075, z + s * .035)); k.box((-X, E - .075, z - s * .02), (X, E + .045 - .075 * (sf if s > 0 else sb), z + s * .075)) if .075 * (sf if s > 0 else sb) < .115 else None
    for q in P.get('stacks', []): x, z, hx, hz, h, pots = q; y = min(YR - (abs(z - RG) * (sf if z > RG else sb)), YR - max(0, abs(x) - P['hip']) * (YR - E) / (X - P['hip']) if P.get('hip') else 99); b = y - max(hz, .3) * max(sf, sb) - .15; k_ = P.get('stackbrick', BR); stack(k, x, z, hx, hz, b, h + (y - b), pots, k_ if k_ != RENDER else RENDER); k.ink(PAINT, LEAD, 1); k.box((x - hx - .05, b + .05, z - hz - .05), (x + hx + .05, y + .10, z + hz + .05), .01) if not P.get('noapron') else None
    # rainwater and wastes
    sp_f = P.get('gutterf', [(-X, X)])
    if P.get('gutter', True):
        gy = yf - .045; gb = yb - .045; gutters(k, P, F, 1, sp_f, gy, ov + .045); gutters(k, P, B, -1, [(-X, X)], gb, ov + .045)
        for x in P.get('downf', [X - .14]): rainwater(k, x, F, E, F + ov + .045, gy, 1)
        for x in P.get('downb', [-X + .14]): rainwater(k, x, B, E, B - ov - .045, gb, -1, low=True)
    for x, br in P.get('soil', []): soil(k, x, B, E + .75, br) if not P.get('inside') else None
    for x, y in P.get('flue', []): flue(k, x, y, B)
    for x0, x1, y0, y1 in P.get('bars', []): # iron over a back window
        k.ink(PAINT, (.045, .045, .05), 1); n = round((x1 - x0) / .13); [k.box((x - .009, y0 + .02, B - .035), (x + .009, y1 - .02, B - .017)) for x in (x0 + (x1 - x0) * (i + .5) / n for i in range(n))]; [k.box((x0 - .06, y - .016, B - .040), (x1 + .06, y + .016, B - .012)) for y in (y0 + .22, y1 - .22)]
    for x0, x1, y0, y1, z0, w in P.get('dormers', []): # a gabled dormer on the front slope
        zb = lambda y: RG + (YR - y) / sf; ap = y1 + (x1 - x0) * .38; m = (x0 + x1) / 2; k.ink(RENDER, (.95, .94, .90)); k.wall((x0, 0, z0), (1, 0, 0), (0, 0, 1), x1 - x0, y0, y1, [(w[0] - x0, w[1], w[2] - x0, w[3])], .07, None, [((x1 - x0) / 2, ap)])
        for sx, x in ((-1, x0), (1, x1)): k.ink(RENDER, (.9, .9, .86)); k.poly([(x, y0 - .1, z0), (x, y1, z0), (x, y1, zb(y1)), (x, y0 - .1, zb(y0 - .1))], (sx, 0, 0)); k.ink(P['tile']); e = x + sx * .12; ye = y1 - .05; k.poly([(e, ye, z0 + .14), (m, ap + .05, z0 + .14), (m, ap + .05, zb(ap + .05) - .05), (e, ye, zb(ye) - .02)], (sx * .7, 1, 0), (0, 0, 1)); k.ink(WOOD, (.72, .70, .65), 1); k.poly([(e, ye, z0 + .145), (m, ap + .05, z0 + .145), (m, ap - .10, z0 + .145), (e, ye - .15, z0 + .145)], (0, 0, 1))
        k.ink(CLAY, (.8, .76, .72), 1); k.tube([(m, ap + .06, z0 + .14), (m, ap + .06, zb(ap + .06))], .06, 6); k.ink(P.get('dress', LINTEL), P.get('dtint', (.9, .9, .9)), 1); k.box((w[0] - .06, w[1] - .07, z0 - .06), (w[2] + .06, w[1] + .01, z0 + .04), .008); extra.append(('f', -w[2], w[1], -w[0], w[3], z0 - .05, z0 - .05, 2, 0, 2))
    if P.get('porch'): # an open porch across the front, on posts
        y, d = P['porch']; k.ink(WOOD, (.72, .70, .65), 1); k.box((-X + .02, y, F), (X - .02, y + .20, F + d), .01); k.ink(PAINT, LEAD, 1); k.box((-X, y + .20, F - .02), (X, y + .225, F + d + .02), .004); [k.ink(WOOD, (.72, .70, .65), 1) and k.box((x - .045, 0, F + d - .13), (x + .045, y, F + d - .04), .006) for x in (-X + .12, X - .12)]
    if P.get('more'): P['more'](k, P, extra)
    return deepen(k, extra, P.get('e', 0)) and (k, P['size'], extra)
mirror = lambda *q: [(o[0], *a, *o[5:]) for o in q for a in ((o[1], o[2], o[3], o[4]), (-o[3], o[2], -o[1], o[4]))]
PLANS = {
 # A pit cottage: one storey and an attic, as in the rows at Ashington and Pelton Fell.
 'ns063': dict(size=(5.2, 6.4, 7.0), X=2.6, F=3.33, B=-3.33, E=3.05, YR=5.5, brick=LOCAL, tile=SLATE, head='arch', corbel=True, step=1, eaves=.16,
   front=[('sash', .55, .82, 1.68, 2.18, dict(n=2)), ('door', -1.62, .12, -.70, 2.24)], back=[('plain', -1.55, .12, -.70, 2.10), ('sash', .62, .98, 1.62, 2.10, dict(n=2)), ('wc', -.28, 1.30, .16, 2.05)],
   dormers=[(-.72, .46, 3.55, 4.55, 2.62, (-.42, 3.68, .16, 4.48))], stacks=[(-2.12, 0, .44, .36, .55, 2)], downf=[2.44], downb=[2.44], soil=[(.36, [(-.06, 1.08, True)])], flue=[(1.98, 1.9)]),
 # A plain-fronted terrace with one canted bay.
 'ns048': dict(size=(5.26, 8.5, 5.49), X=2.6, F=1.86, B=-2.42, E=5.65, YR=7.45, brick=LOCAL, tile=SLATE, head='stone', corbel=True,
   front=[('sash', 1.18, 3.75, 1.98, 5.10), ('sash', -1.50, 3.75, -.52, 5.10), ('door', 1.24, .34, 2.18, 2.78, dict(head='hood')), ('bay', -1.72, .52, .62, [(.95, 2.58)], dict(cant=.52, top=2.86, rise=.55))],
   back=[('bdoor', -2.05, .34, -1.15, 2.66), ('sash', .35, 1.15, 1.45, 2.60, dict(n=2)), ('sash', .45, 3.75, 1.40, 5.10), ('wc', -1.75, 4.15, -1.20, 5.10)], stacks=[(2.24, -.28, .34, .46, .85, 3)], downf=[-2.44], soil=[(-.45, [(-1.35, 3.98, True), (-1.62, 3.78, False)])], flue=[(1.85, 1.95)]),
 # A pair of council semis of the twenties: brick, casements, a flat hood over each door.
 'ns003': dict(size=(13.2, 8.2, 7.5), X=6.45, F=3.21, B=-3.21, E=4.80, YR=7.25, brick=LOCAL, tile=SLATE, head='arch', sill='tile', modern=1, verge=.15, barge=True, eaves=.30,
   front=mirror(('case', 1.60, 1.00, 3.28, 2.12, dict(n=3)), ('case', 1.72, 3.24, 3.14, 4.36, dict(n=2)), ('wc', 5.10, 3.42, 5.66, 4.30), ('door', 4.92, .12, 5.86, 2.14, dict(canopy='flat', head='none'))),
   back=mirror(('case', 1.30, 1.10, 2.70, 2.10, dict(n=2)), ('case', 1.55, 3.30, 2.95, 4.36, dict(n=2)), ('bdoor', 4.50, .12, 5.36, 2.10), ('wc', 4.62, 3.42, 5.18, 4.30)), stacks=[(4.10, 0, .34, .42, .80, 2), (-4.10, 0, .34, .42, .80, 2)], downf=[6.30, -6.30], downb=[6.30, -6.30], soil=[(4.02, [(4.62, 3.22, True)]), (-4.02, [(-4.62, 3.22, True)])], flue=[(3.45, 1.85), (-3.45, 1.85)], **{'side+': [('case', .4, 3.35, 1.1, 4.3)], 'side-': [('case', .4, 3.35, 1.1, 4.3)]}),
 # Tyneside flats: a pair of doors, one flat over another, one window over both doors.
 'ns246': dict(size=(6.4, 8.75, 8.72), X=3.2, F=3.90, B=-3.90, E=5.38, YR=7.90, brick=LOCAL, tile=SLATE, head='stone', corbel=True,
   front=mirror(('door', .15, .12, 1.03, 2.56), ('sash', 1.55, .82, 2.62, 2.48), ('sash', 1.55, 3.50, 2.62, 5.02)) + [('sash', -.42, 3.50, .42, 5.02)],
   back=mirror(('plain', .12, .12, .98, 2.10), ('sash', 1.58, .98, 2.60, 2.46), ('sash', 1.58, 3.50, 2.60, 5.02)) + [('wc', -.62, 3.95, -.14, 4.85), ('wc', .14, 3.95, .62, 4.85)], stacks=[(2.62, 0, .40, .52, .85, 4)], downf=[-3.05], downb=[-3.05], soil=[(1.20, [(.45, 3.78, True)]), (-1.20, [(-.45, 3.78, True)])], flue=[(2.90, 1.7), (-2.90, 4.3)]),
 # A seventies terrace: brown brick below, painted boards above, big panes and a porch right across.
 'ns008': dict(size=(5.6, 7.4, 8.0), X=2.8, F=3.10, B=-3.80, E=4.98, YR=7.30, brick=DARK, upper=WOOD, split=2.62, tile=CONC, head='none', uhead='none', dress=WOOD, dtint=(.72, .70, .65), modern=2, deep=.08, eaves=.20, pipes=PAINT, ptint=(.07, .07, .075), ridge=(.7, .66, .62), corbel=False,
   front=[('pic', .05, .86, 2.30, 2.24, dict(n=2)), ('door', -2.12, .12, -1.20, 2.24), ('pic', .22, 3.32, 2.02, 4.42, dict(n=2)), ('pic', -1.98, 3.32, -.98, 4.42)],
   back=[('bdoor', -1.98, .12, -1.12, 2.24), ('pic', -.10, .90, 1.95, 2.24, dict(n=2)), ('pic', -1.92, 3.32, -.58, 4.42), ('pic', .42, 3.32, 1.88, 4.42, dict(n=2))], porch=(2.40, .85), stacks=[], soil=[(-.35, [])], flue=[(2.30, 1.6)], downf=[2.66], downb=[2.66]),
 # The thirties semi: two-storey bays, render above and brick below, a hipped roof, a round-headed porch.
 'ns001': dict(size=(13.2, 8.5, 8.37), X=6.15, F=3.05, B=-3.95, E=4.95, YR=7.55, hip=1.95, brick=DARK, rear=DARK, upper=RENDER, urear=DARK, split=2.78, tile=CLAY, head='none', uhead='none', sill='tile', modern=1, eaves=.38, band=False, dress=PAINT, dtint=(.72, .70, .65), gutterf=[(-6.4, -5.5), (-2.0, 2.0), (5.5, 6.4)],
   front=mirror(('door', .42, .12, 1.42, 2.16, dict(canopy='round')), ('case', .52, 3.55, 1.24, 4.62)) + [('bay', 2.02, 5.42, .72, [(.95, 2.40), (3.35, 4.62)], dict(cant=.55, n=3, wood=1, up=(2, .68), apron=RENDER, top=4.86, roof='flat', pier=.09)), ('bay', -5.42, -2.02, .72, [(.95, 2.40), (3.35, 4.62)], dict(cant=.55, n=3, wood=1, up=(2, .68), apron=RENDER, top=4.86, roof='flat', pier=.09))],
   back=mirror(('bdoor', 1.00, .12, 1.86, 2.10), ('case', 3.30, 1.10, 5.15, 2.40, dict(n=3)), ('case', 3.45, 3.35, 5.10, 4.60, dict(n=3)), ('wc', 1.02, 3.55, 1.72, 4.60)), stacks=[(0, -.45, .52, .42, .85, 4)], downf=[5.98, -5.98], downb=[5.98, -5.98], soil=[(2.35, [(1.30, 3.35, True), (1.6, 3.2, False)]), (-2.35, [(-1.30, 3.35, True), (-1.6, 3.2, False)])], flue=[(2.85, 1.9), (-2.85, 1.9)], **{'side+': [('case', -1.2, 3.35, -.4, 4.45)], 'side-': [('case', -1.2, 3.35, -.4, 4.45)]}),
 # Raised terraces with a garden and a stone bay under a slate cap.
 'tyeutkk8': dict(size=(5.34, 8.5, 6.88), F=1.40, B=-3.33, E=5.50, YR=7.30, brick=LOCAL, tile=SLATE, head='stone', corbel=True,
   front=[('sash', .62, 3.95, 1.52, 5.14), ('sash', -1.48, 3.95, -.58, 5.14), ('door', -2.05, .55, -1.15, 2.98, dict(head='hood')), ('bay', -.62, 2.02, .82, [(1.10, 2.80)], dict(cant=.55, top=3.10, rise=.62))],
   back=[('bdoor', -2.05, .55, -1.17, 2.90), ('sash', .30, 1.40, 1.45, 2.84, dict(n=2)), ('sash', .45, 3.95, 1.40, 5.14), ('wc', -1.70, 4.28, -1.15, 5.14)], stacks=[(-2.25, 0, .36, .50, .80, 3)], downf=[2.50], downb=[2.50], soil=[(-.42, [(-1.42, 4.10, True), (-1.62, 3.88, False)])], flue=[(1.95, 2.1)], more=lambda k, P, e: garden(k, P, 3.24, -2.06, -1.14, True)),
 'ns055': dict(like='tyeutkk8', brick=DARK, head='key', dress=STONE, dtint=(.92, .86, .80), back=[('bdoor', -2.05, .55, -1.17, 2.90), ('sash', .30, 1.40, 1.45, 2.84, dict(n=2)), ('sash', .45, 3.95, 1.40, 5.14), ('wc', -1.70, 4.28, -1.15, 5.14)], more=lambda k, P, e: garden(k, P, 3.24, -2.06, -1.14)),
 'ns056': dict(like='tyeutkk8', brick=BUFF, rear=DARK, head='arch', archmat=DARK, more=lambda k, P, e: garden(k, P, 3.24, -2.06, -1.14)),
 # A thirties pair with half-timbered gables over square bays.
 'ns002': dict(size=(13.2, 8.8, 8.5), X=6.45, F=3.64, B=-3.93, E=5.45, YR=7.55, brick=DARK, tile=CLAY, head='arch', sill='tile', modern=1, eaves=.28, verge=.12, barge=True, dress=PAINT, dtint=(.72, .70, .65), gutterf=[(-6.55, -3.55), (3.55, 6.55)],
   front=mirror(('door', 4.72, .12, 5.66, 2.42, dict(canopy='flat', head='none')), ('case', 4.70, 3.88, 5.60, 5.12)) + [('bay', .40, 3.34, .48, [(1.12, 2.92), (3.86, 5.16)], dict(cant=.02, n=3, wood=1, up=(2, .70), top=5.42, roof='gable', rise=1.55, pier=.09)), ('bay', -3.34, -.40, .48, [(1.12, 2.92), (3.86, 5.16)], dict(cant=.02, n=3, wood=1, up=(2, .70), top=5.42, roof='gable', rise=1.55, pier=.09))],
   back=mirror(('case', 2.70, 1.10, 4.50, 2.38, dict(n=3)), ('case', 2.85, 3.85, 4.45, 5.02, dict(n=3)), ('wc', .88, 3.95, 1.44, 4.95), ('bdoor', .78, .12, 1.64, 2.12)), stacks=[(5.72, -.14, .40, .44, .85, 2), (-5.72, -.14, .40, .44, .85, 2)], downf=[6.30, -6.30], downb=[6.30, -6.30], soil=[(1.95, [(1.16, 3.74, True)]), (-1.95, [(-1.16, 3.74, True)])], flue=[(4.95, 1.9), (-4.95, 1.9)], **{'side+': [('case', -1.2, 3.85, -.4, 5.0)], 'side-': [('case', -1.2, 3.85, -.4, 5.0)]}),
 # A tall plain terrace with a band between the floors.
 'o7qvar85': dict(size=(5.84, 9.5, 6.31), F=2.66, B=-2.67, E=6.15, YR=8.50, brick=LOCAL, tile=SLATE, head='stone', split=3.35, band=True, corbel=True,
   front=[('door', 1.28, .36, 2.22, 2.84, dict(head='hood')), ('sash', -.42, 1.10, .58, 2.74), ('sash', -1.84, 1.10, -.84, 2.74), ('sash', .90, 3.85, 1.88, 5.45), ('sash', -1.84, 3.85, -.84, 5.45)],
   back=[('bdoor', -2.25, .36, -1.36, 2.70), ('sash', .45, 1.25, 1.75, 2.70, dict(n=2)), ('sash', .75, 3.85, 1.72, 5.45), ('wc', -1.95, 4.45, -1.40, 5.45)], dormers=[(-1.75, -.55, 6.62, 7.35, 2.02, (-1.55, 6.72, -.75, 7.28))], stacks=[(-2.50, 0, .36, .50, .80, 3)], downf=[2.76], downb=[2.76], soil=[(-.55, [(-1.66, 4.28, True), (-1.86, 4.05, False)])], flue=[(2.20, 2.0)]),
 'ns045': dict(like='o7qvar85', brick=BUFF, rear=DARK, head='arch', archmat=DARK, dormers=[]),
 'ns046': dict(like='o7qvar85', brick=SOOT, head='key', dress=STONE, dtint=(.85, .82, .78), dormers=[]),
 'ns047': dict(like='o7qvar85', upper=RENDER, urear=LOCAL, utint=(.92, .91, .88), uhead='none', head='stone', dormers=[]),
 # Tyneside flats with a bay for the one downstairs and a scullery wing.
 'ns004': dict(size=(6.4, 8.6, 8.5), F=3.52, B=-1.62, E=5.55, YR=7.55, brick=LOCAL, tile=SLATE, head='stone', corbel=True,
   front=[('sash', 1.20, 3.42, 2.24, 5.08), ('sash', -2.10, 3.42, -1.06, 5.08), ('door', -1.18, .15, -.26, 2.76), ('door', -2.62, .15, -1.70, 2.76), ('bay', .52, 2.98, .62, [(.72, 2.66)], dict(cant=.50, top=2.98, rise=.5))],
   back=[('sash', -2.12, 3.42, -1.10, 5.08), ('bdoor', -2.80, .15, -1.92, 2.42), ('sash', -1.42, .98, -.40, 2.42)], stacks=[(2.68, 0.95, .42, .52, .75, 4)], downf=[-3.05], downb=[-3.05], more=lambda k, P, e: offshoot(k, P, e, 0, 3.2, -4.15, 4.25, 5.25, [('sash', 1.35, 2.92, 2.25, 4.08), ('plain', .22, .12, 1.02, 2.06), ('sash', 1.45, 1.02, 2.35, 2.10)])),
 # A narrow terrace with a gabled attic window and a bay.
 'qfn6cfjv': dict(size=(4.91, 9.5, 5.91), F=2.05, B=-2.88, E=6.15, YR=8.45, brick=LOCAL, tile=SLATE, head='arch', corbel=True,
   front=[('sash', .58, 4.02, 1.62, 5.54), ('sash', -1.58, 4.02, -.56, 5.54), ('door', 1.02, .40, 1.96, 2.86), ('bay', -2.08, .52, .64, [(1.06, 2.76)], dict(cant=.52, top=3.06, rise=.55))],
   back=[('bdoor', -2.02, .40, -1.14, 2.74), ('sash', .35, 1.25, 1.45, 2.72, dict(n=2)), ('sash', .42, 4.02, 1.40, 5.50), ('wc', -1.68, 4.55, -1.13, 5.50)], dormers=[(-.78, .50, 6.98, 7.86, 1.12, (-.58, 7.08, .30, 7.80))], stacks=[(-2.10, -.42, .34, .46, .80, 2)], downf=[-2.30], downb=[2.30], soil=[(-.42, [(-1.40, 4.38, True), (-1.60, 4.15, False)])], flue=[(1.92, 2.0)]),
 'ns042': dict(like='qfn6cfjv', brick=SOOT, head='stone', dress=STONE, dtint=(.80, .77, .72), dormers=[]),
 'ns043': dict(like='qfn6cfjv', brick=BUFF, rear=DARK, head='arch', archmat=DARK),
 'ns044': dict(like='qfn6cfjv', brick=RENDER, rear=LOCAL, head='stone', corbel=False, dress=PAINT, dtint=(.16, .17, .18)),
 # Council semis of the fifties: buff brick, wide casements, concrete tiles.
 'ns068': dict(size=(12.6, 8.75, 7.5), X=6.10, F=2.97, B=-2.97, E=4.90, YR=7.75, brick=BUFF, tile=CONC, head='soldier', sill='tile', modern=1, eaves=.42, verge=.15, barge=True, ridge=(.66, .58, .54), pipes=METAL,
   front=mirror(('case', 1.18, 1.02, 3.50, 2.26, dict(n=4)), ('case', 1.32, 3.20, 3.36, 4.32, dict(n=3)), ('case', 4.55, 3.30, 5.40, 4.22), ('door', 4.52, .12, 5.44, 2.12, dict(canopy='flat', head='none'))),
   back=mirror(('case', 1.45, 1.08, 3.20, 2.20, dict(n=3)), ('case', 1.36, 3.20, 3.12, 4.32, dict(n=3)), ('wc', 4.40, 3.36, 5.00, 4.26), ('bdoor', 4.46, .12, 5.34, 2.12)), stacks=[(0, 0, .52, .42, .85, 4)], downf=[5.95, -5.95], downb=[5.95, -5.95], soil=[(3.85, [(4.70, 3.16, True)]), (-3.85, [(-4.70, 3.16, True)])], flue=[(3.52, 1.9), (-3.52, 1.9)], **{'side+': [('case', .3, 3.3, 1.1, 4.3)], 'side-': [('case', .3, 3.3, 1.1, 4.3)]}),
 # A small double-fronted villa.
 'wp616slp': dict(size=(6.91, 8.5, 5.01), alone=True, X=3.28, F=1.76, B=-2.23, E=5.72, YR=7.42, brick=LOCAL, tile=SLATE, head='key', corbel=True, dress=STONE, dtint=(.88, .85, .80),
   front=[('sash', 1.22, 3.92, 2.12, 5.18), ('sash', -.42, 3.92, .42, 5.18), ('sash', -2.36, 3.92, -1.46, 5.18), ('door', -.98, .34, -.04, 2.76, dict(head='hood')), ('sash', -2.36, 1.38, -1.46, 2.72), ('bay', .36, 2.92, .54, [(1.06, 2.70)], dict(cant=.50, top=3.00, rise=.5))],
   back=[('sash', -2.32, 3.92, -1.50, 5.18), ('wc', -.32, 4.15, .32, 5.10), ('sash', 1.50, 3.92, 2.32, 5.18), ('sash', -2.42, 1.35, -1.36, 2.72), ('bdoor', -.46, .34, .44, 2.60), ('sash', 1.36, 1.35, 2.46, 2.72)], stacks=[(2.86, -.24, .34, .50, .80, 3), (-2.86, -.24, .34, .50, .80, 3)], downf=[3.14], downb=[-3.14], soil=[(.90, [(0, 3.98, True), (.12, 3.78, False)])], flue=[(-.95, 1.9)], **{'side+': [('sash', -1.0, 3.95, -.25, 5.1)], 'side-': [('sash', -1.0, 1.35, -.25, 2.6)]}),
 # Flat-fronted, straight on to the pavement.
 'ns062': dict(size=(5.0, 9.1, 8.64), F=3.92, B=-3.95, E=5.10, YR=8.18, brick=LOCAL, tile=SLATE, head='stone', corbel=True,
   front=[('sash', .72, 3.35, 1.66, 4.74), ('sash', -1.66, 3.35, -.72, 4.74), ('door', .76, .12, 1.68, 2.50), ('sash', -1.82, 1.02, -.62, 2.54)],
   back=[('bdoor', .84, .12, 1.72, 2.34), ('sash', -1.80, 1.02, -.60, 2.34, dict(n=2)), ('sash', -1.66, 3.40, -.72, 4.76), ('wc', .98, 3.80, 1.54, 4.74)], stacks=[(-2.08, 0, .38, .50, .75, 2)], downf=[2.34], downb=[-2.34], soil=[(.25, [(1.25, 3.62, True), (1.42, 3.42, False)])], flue=[(-2.12, 1.9)]),
 'k6ilm3yo': dict(like='ns048', brick=BUFF, rear=DARK, head='arch', archmat=DARK, dormers=[(-.62, .62, 6.20, 6.80, 1.10, (-.42, 6.28, .42, 6.74))]),
 'ns049': dict(like='ns048', brick=RED, head='key', dress=PAINT, dtint=(.17, .25, .20)),
 'ns050': dict(like='ns048', brick=RENDER, utint=(1, 1, 1), rear=LOCAL, corbel=False, dress=PAINT, dtint=(.86, .86, .83)),
 # Pebbledashed post-war terraces.
 'ns038': dict(size=(5.68, 8.5, 5.81), F=2.24, B=-2.62, E=5.30, YR=7.22, brick=RENDER, tile=CONC, head='none', sill='stone', dress=STONE, dtint=(.72, .71, .69), modern=1, stackbrick=RENDER, eaves=.26,
   front=[('case', .62, 1.22, 1.86, 2.60, dict(n=2)), ('case', .84, 3.75, 1.78, 4.92), ('case', -1.38, 3.75, -.44, 4.92), ('door', -1.52, .32, -.64, 2.42, dict(canopy='flat'))],
   back=[('case', -1.52, 1.22, -.40, 2.60, dict(n=2)), ('case', -1.50, 3.75, -.42, 4.92, dict(n=2)), ('bdoor', .22, .32, 1.08, 2.36), ('case', 1.42, 1.42, 2.40, 2.40), ('wc', 1.00, 3.90, 1.62, 4.90)], stacks=[(-2.40, .30, .38, .46, .80, 2)], downf=[2.68], downb=[2.68], soil=[(.20, [(1.30, 3.72, True)])], flue=[(1.22, 2.02)]),
 'ns039': dict(like='ns038', brick=DARK, head='soldier', uhead='soldier', dress=LINTEL, stackbrick=DARK),
 'ja6te2kh': dict(like='ns038', brick=BUFF, rear=BUFF, head='soldier', uhead='soldier', stackbrick=BUFF),
 'ns040': dict(like='ns038', brick=DARK, upper=RENDER, split=3.05, utint=(1, 1, .98), head='soldier', uhead='none', stackbrick=DARK),

 # Cottage flats: four homes that look like a pair of houses.
 'ns070': dict(size=(13.88, 9.25, 9.03), X=6.35, F=3.62, B=-3.98, E=5.05, YR=8.15, hip=4.35, brick=DARK, upper=RENDER, urear=RENDER, split=1.05, tile=CONC, head='none', uhead='none', sill='tile', modern=1, eaves=.36, dress=PAINT, dtint=(.72, .70, .65), utint=(.93, .91, .86), ridge=(.66, .58, .54),
   front=mirror(('door', .22, .12, 1.12, 2.16, dict(canopy='flat')), ('case', 1.62, 1.35, 3.18, 2.58, dict(n=3)), ('case', 3.72, 1.35, 5.28, 2.58, dict(n=3)), ('case', 1.62, 3.52, 3.18, 4.70, dict(n=3)), ('case', 3.72, 3.52, 5.28, 4.70, dict(n=3)), ('wc', .38, 3.70, 1.02, 4.62)),
   back=mirror(('case', .62, 1.30, 1.72, 2.45, dict(n=2)), ('bdoor', 2.30, .12, 3.16, 2.12), ('case', 3.80, 1.30, 5.20, 2.45, dict(n=2)), ('case', .62, 3.55, 1.72, 4.68, dict(n=2)), ('wc', 2.45, 3.72, 3.02, 4.62), ('case', 3.80, 3.55, 5.20, 4.68, dict(n=2))), stacks=[(3.2, 0, .42, .42, .75, 4), (-3.2, 0, .42, .42, .75, 4)], downf=[6.18, -6.18], downb=[6.18, -6.18], soil=[(2.05, [(2.60, 3.52, True)]), (-2.05, [(-2.60, 3.52, True)])], flue=[(3.45, 1.9), (-3.45, 4.2)], **{'side+': [('case', -.9, 1.35, .1, 2.5), ('case', -.9, 3.55, .1, 4.6)], 'side-': [('case', -.9, 1.35, .1, 2.5), ('case', -.9, 3.55, .1, 4.6)]}),
 # A fifties council terrace.
 'ns007': dict(size=(6.0, 7.8, 7.5), F=2.95, B=-3.42, E=4.92, YR=7.02, brick=BUFF, tile=CONC, head='soldier', sill='tile', modern=1, eaves=.26, ridge=(.66, .58, .54),
   front=[('case', .20, .95, 2.45, 2.20, dict(n=3)), ('case', .32, 3.35, 2.32, 4.48, dict(n=3)), ('case', -2.18, 3.35, -1.02, 4.48, dict(n=2)), ('wc', -1.22, 1.10, -.78, 2.05), ('door', -2.38, .12, -1.46, 2.12, dict(canopy='flat', head='none'))],
   back=[('bdoor', -2.05, .12, -1.17, 2.12), ('case', .20, 1.00, 2.25, 2.15, dict(n=3)), ('wc', -1.95, 3.52, -1.32, 4.46), ('case', .28, 3.40, 2.25, 4.48, dict(n=3))], stacks=[(1.75, 0, .40, .42, .80, 2)], downf=[2.86], downb=[2.86], soil=[(-.62, [(-1.62, 3.34, True)])], flue=[(-.35, 1.9)]),
 # An interwar bungalow.
 'ns011': dict(size=(10.0, 6.2, 8.5), X=4.62, F=3.50, B=-3.75, E=2.62, YR=5.32, hip=2.35, brick=DARK, rear=DARK, upper=RENDER, urear=RENDER, split=.95, tile=CLAY, head='none', uhead='none', sill='tile', modern=1, eaves=.36, dress=PAINT, dtint=(.72, .70, .65), utint=(.95, .93, .88),
   front=[('door', -.48, .14, .48, 2.16, dict(canopy='round')), ('case', -3.80, 1.05, -1.95, 2.18, dict(n=3)), ('bay', 1.55, 4.05, .62, [(1.05, 2.16)], dict(cant=.52, n=3, wood=1, up=(2, .70), top=2.44, roof='hip', rise=.42, pier=.09))],
   back=[('bdoor', -3.62, .14, -2.76, 2.14), ('case', -1.15, 1.08, .32, 2.12, dict(n=2)), ('wc', .98, 1.20, 1.62, 2.12), ('case', 2.20, 1.08, 3.92, 2.12, dict(n=3))], stacks=[(-1.25, 0, .46, .40, .75, 2)], downf=[4.46], downb=[-4.46], soil=[(1.95, [(1.30, 1.02, True)])], flue=[(-2.10, 1.9)], **{'side+': [('case', -.6, 1.15, .5, 2.12)], 'side-': [('case', .4, 1.15, 1.4, 2.12)]}),
 # A thirties council pair: brick below, pebbledash above, one tiled hood over both doors.
 'ns031': dict(size=(13.24, 9.0, 9.0), X=6.25, F=3.10, B=-3.10, E=5.45, YR=7.80, hip=3.05, brick=DARK, rear=DARK, upper=RENDER, urear=RENDER, split=2.98, tile=CONC, head='none', uhead='none', sill='tile', modern=1, eaves=.36, dress=PAINT, dtint=(.72, .70, .65), utint=(.96, .95, .92), ridge=(.55, .48, .45),
   front=mirror(('door', .62, .14, 1.56, 2.36), ('case', 3.42, 4.02, 5.08, 5.20, dict(n=3)), ('case', .62, 4.02, 1.78, 5.20, dict(n=2))) + [('bay', 2.95, 5.55, .92, [(1.12, 2.52)], dict(cant=.50, n=3, wood=1, up=(2, .70), top=2.72, roof='hip', rise=.60, pier=.09)), ('bay', -5.55, -2.95, .92, [(1.12, 2.52)], dict(cant=.50, n=3, wood=1, up=(2, .70), top=2.72, roof='hip', rise=.60, pier=.09))],
   back=mirror(('bdoor', .72, .14, 1.60, 2.16), ('case', 2.20, 1.12, 3.25, 2.36, dict(n=2)), ('case', 3.95, 1.05, 5.65, 2.36, dict(n=3)), ('wc', .72, 4.12, 1.38, 5.16), ('case', 3.60, 4.02, 5.30, 5.20, dict(n=3))), stacks=[(0, 0, .52, .42, .90, 4), (5.72, 0, .36, .36, 1.35, 1), (-5.72, 0, .36, .36, 1.35, 1)], downf=[6.08, -6.08], downb=[6.08, -6.08], soil=[(1.90, [(1.05, 3.92, True), (2.7, .95, False)]), (-1.90, [(-1.05, 3.92, True), (-2.7, .95, False)])], flue=[(3.60, 1.95), (-3.60, 1.95)],
   **{'side+': [('case', -.5, 4.05, .4, 5.15)], 'side-': [('case', -.5, 4.05, .4, 5.15)]}, more=lambda k, P, e: tilehood(k, P, -2.15, 2.15, 2.62, 3.10, 1, .85, .62)),
 'ns030': dict(like='ns031', brick=RED, rear=RED, tile=CLAY, utint=(.90, .85, .74), ridge=(.86, .80, .76)),
 'q5992fok': dict(like='ns031', brick=RENDER, rear=RENDER, split=None, utint=(1, 1, 1)),
 'u3y87se0': dict(like='ns031', brick=DARK, upper=DARK, rear=DARK, urear=DARK, split=None, head='soldier', sill='tile', tile=CLAY, ridge=(.86, .80, .76)),
 # A small hipped house on its own.
 'ji1y3hr1': dict(size=(6.42, 8.5, 6.2), alone=True, X=2.93, F=2.22, B=-2.06, E=5.25, YR=7.30, hip=1.0, brick=DARK, rear=DARK, upper=RENDER, urear=RENDER, split=2.82, tile=CLAY, head='none', uhead='none', sill='tile', modern=1, eaves=.26, dress=PAINT, dtint=(.72, .70, .65), utint=(.94, .92, .86),
   front=[('case', -.20, 1.12, 2.28, 2.60, dict(n=4)), ('case', -.05, 3.78, 2.18, 5.00, dict(n=4)), ('wc', -1.86, 3.95, -1.14, 5.00), ('door', -1.95, .14, -1.00, 2.20, dict(canopy='tile'))],
   back=[('case', -2.28, 1.15, -1.06, 2.45, dict(n=2)), ('bdoor', .55, .14, 1.42, 2.16), ('case', -2.18, 3.80, -1.10, 4.95, dict(n=2)), ('case', .36, 3.80, 1.88, 4.95, dict(n=3))], stacks=[(-1.85, 0, .40, .40, 1.0, 2)], downf=[2.78], downb=[2.78], soil=[(-.42, [(-1.62, 1.0, False), (-1.55, 3.70, False)])], flue=[(2.05, 1.95)], **{'side+': [('case', -.5, 3.85, .4, 4.9)]}),
 # A terrace with a bay and a single storey across the back.
 '103qu7uv': dict(size=(6.59, 8.5, 9.37), F=3.62, B=-2.05, E=5.20, YR=7.35, brick=LOCAL, tile=SLATE, head='stone', corbel=True,
   front=[('bay', .32, 2.78, .60, [(1.02, 2.46)], dict(cant=.50, top=2.80, rise=.55)), ('door', -2.38, .14, -1.44, 2.62), ('sash', 1.05, 3.62, 2.02, 4.88), ('sash', -2.38, 3.62, -1.42, 4.88)],
   back=[('sash', 1.25, 3.95, 2.15, 5.02), ('wc', -1.95, 4.05, -1.38, 5.00)], stacks=[(2.88, .78, .36, .48, .80, 3)], downf=[3.12], downb=[3.12], soil=[(-.80, [(-1.66, 3.88, True)])], more=lambda k, P, e: leanto(k, P, e, -3.295, 3.295, -4.20, 2.55, 3.45, [('bdoor', 1.40, .14, 2.28, 2.16), ('sash', -.55, 1.05, .62, 2.24, dict(n=2)), ('plain', -2.75, .14, -1.92, 2.10)])),
 # A stone terrace with a canted bay.
 'ns245': dict(size=(5.6, 9.1, 8.9), F=3.90, B=-4.05, E=5.50, YR=7.88, brick=STONE, btint=(.40, .36, .30), tile=SLATE, head='stone', dress=STONE, dtint=(.92, .86, .74), stackbrick=STONE, corbel=False, masonry=(.74, .69, .60),
   front=[('sash', .92, 3.55, 1.92, 5.10), ('sash', -1.80, 3.55, -.82, 5.10), ('door', -1.78, .14, -.84, 2.62, dict(head='hood')), ('bay', .15, 2.48, .48, [(.62, 2.52)], dict(cant=.42, top=2.86, rise=.45))],
   back=[('bdoor', -1.76, .14, -.88, 2.24), ('sash', .82, 1.15, 1.98, 2.24, dict(n=2)), ('sash', -1.80, 3.55, -.82, 5.10), ('wc', 1.12, 4.05, 1.72, 5.05)], stacks=[(-2.28, 0, .40, .52, .80, 4)], downf=[2.66], downb=[2.66], soil=[(.52, [(1.42, 3.88, True), (1.30, .98, False)])], flue=[(2.30, 1.9)]),
 # New houses in an old manner, as the builders do them now.
 'ns027': dict(size=(6.8, 10.11, 6.7), F=2.48, B=-2.48, E=5.30, YR=8.42, brick=RED, tile=SLATE, head='stone', modern=2, split=3.10, band=True, upper=RED, dress=STONE, dtint=(.90, .88, .82), eaves=.18, pipes=PAINT, ptint=(.07, .07, .075),
   front=[('sash', 1.15, 3.42, 2.12, 5.02, dict(n=1)), ('sash', -1.90, 3.42, -.90, 5.02), ('door', -1.86, .14, -.94, 2.24, dict(canopy='gable', head='none')), ('bay', .62, 2.40, .42, [(.86, 2.50)], dict(cant=.02, n=2, wood=1, top=2.72, roof='hip', rise=.32, pier=.09))],
   back=[('pic', -1.98, .14, -.42, 2.24, dict(n=2)), ('sash', -1.98, 3.42, -.98, 5.02), ('sash', 1.05, 3.42, 2.05, 5.02), ('bdoor', 1.10, .14, 1.98, 2.24)], dormers=[(1.05, 2.22, 5.85, 6.95, 1.92, (1.30, 6.02, 1.98, 6.85)), (-1.95, -.78, 5.85, 6.95, 1.92, (-1.70, 6.02, -1.02, 6.85))], stacks=[(-2.88, 0, .32, .40, 1.05, 2)], downf=[-3.22], downb=[-3.22], flue=[(2.55, 1.8)]),
 'ns010': dict(size=(10.6, 8.4, 9.2), X=5.15, F=3.99, B=-3.99, E=4.90, YR=8.30, brick=BUFF, tile=SLATE, head='soldier', sill='tile', archmat=RED, modern=2, deep=.08, eaves=.20, pipes=PAINT, ptint=(.07, .07, .075), dress=PAINT, dtint=(.72, .70, .65),
   front=mirror(('door', .26, .14, 1.18, 2.20, dict(canopy='gable', head='none', posts=False, out=.70)), ('case', 2.42, .80, 3.58, 2.18, dict(n=2)), ('case', .98, 3.25, 1.86, 4.58), ('case', 3.36, 3.25, 4.22, 4.58)),
   back=mirror(('pic', 1.52, .14, 3.25, 2.16, dict(n=2)), ('case', 3.92, 1.12, 4.55, 2.10), ('case', .96, 3.25, 1.84, 4.58), ('wc', 3.42, 3.55, 4.06, 4.55)), stacks=[], downf=[4.98, -4.98], downb=[4.98, -4.98], soil=[], flue=[(3.60, 1.9), (-3.60, 1.9)]),
 # Tyneside flats, the one downstairs with the bay.
 'ns247': dict(size=(6.79, 8.75, 8.97), F=3.85, B=-4.05, E=5.38, YR=7.86, brick=DARK, tile=SLATE, head='stone', corbel=True,
   front=[('door', .16, .14, 1.12, 2.62), ('door', -1.12, .14, -.16, 2.62), ('sash', 1.62, .82, 2.66, 2.48), ('sash', 1.62, 3.52, 2.66, 5.08), ('sash', -2.46, 3.52, -1.42, 5.08), ('bay', -3.20, -1.30, .46, [(.82, 2.48)], dict(cant=.40, top=2.80, rise=.42))],
   back=mirror(('plain', .14, .14, 1.00, 2.10), ('sash', 1.60, .92, 2.60, 2.48), ('sash', 1.60, 3.52, 2.60, 5.08)) + [('wc', -.66, 3.98, -.16, 4.88), ('wc', .16, 3.98, .66, 4.88)], stacks=[(-2.92, 0, .42, .52, .75, 4)], downf=[3.24], downb=[3.24], soil=[(1.26, [(.42, 3.80, True)]), (-1.26, [(-.42, 3.80, True)])], flue=[(2.95, 1.75), (-2.95, 4.25)]),
 # A bay-fronted terrace with a scullery wing.
 'ns005': dict(size=(5.6, 8.5, 8.5), F=3.42, B=-1.58, E=5.50, YR=7.45, brick=LOCAL, tile=SLATE, head='stone', corbel=True,
   front=[('sash', .90, 3.52, 1.82, 5.12), ('sash', -1.80, 3.52, -.88, 5.12), ('door', -1.98, .14, -1.06, 2.70), ('bay', .28, 2.40, .56, [(.78, 2.56)], dict(cant=.46, top=2.90, rise=.52))],
   back=[('sash', -1.80, .92, -.88, 2.42), ('sash', -1.80, 3.52, -.88, 5.02)], stacks=[(-2.38, .92, .40, .46, .75, 3)], downf=[-2.66], downb=[-2.66], more=lambda k, P, e: offshoot(k, P, e, 0, 2.8, -4.12, 4.35, 5.12, [('wc', .98, 3.10, 1.62, 4.02), ('sash', .95, 1.02, 2.05, 2.30, dict(n=2))], [('plain', -3.20, .14, -2.38, 2.12), ('sash', -3.10, 2.95, -2.30, 4.02)])),
 # A double-fronted end house with a bay each side of the door.
 'ns249': dict(size=(9.0, 8.83, 9.07), X=4.5, F=3.85, B=-4.08, E=5.45, YR=7.90, brick=BUFF, rear=DARK, tile=SLATE, head='stone', dress=STONE, dtint=(.92, .87, .78), corbel=True,
   front=mirror(('sash', 1.92, 3.72, 2.88, 5.22)) + [('sash', -.40, 3.72, .40, 5.22), ('door', -.50, .30, .50, 2.72, dict(head='hood')), ('bay', 1.30, 3.62, .52, [(.70, 2.42)], dict(cant=.46, top=2.80, rise=.50)), ('bay', -3.62, -1.30, .52, [(.70, 2.42)], dict(cant=.46, top=2.80, rise=.50))],
   back=mirror(('sash', 1.92, 3.72, 2.88, 5.22), ('sash', 1.85, .95, 2.95, 2.42, dict(n=2))) + [('wc', -.32, 4.00, .32, 5.10), ('bdoor', -.46, .30, .46, 2.52)], stacks=[(4.02, 0, .46, .50, .85, 4), (-4.02, 0, .46, .50, .85, 4)], downf=[4.30], downb=[4.30], soil=[(.95, [(0, 3.85, True), (1.70, .85, False)])], flue=[(-1.20, 1.9)]),
 # A detached house of the nineties: a garage under a rendered gable.
 'ns009': dict(size=(8.73, 8.4, 9.03), X=4.12, F=3.10, B=-4.22, E=4.88, YR=8.30, brick=RED, rear=RED, tile=CONC, head='soldier', sill='tile', modern=2, deep=.08, eaves=.20, verge=.10, barge=True, pipes=PAINT, ptint=(.07, .07, .075), dress=PAINT, dtint=(.72, .70, .65), utint=(.95, .92, .85), ttint=(.62, .64, .68), ridge=(.42, .42, .44),
   front=[('door', -.50, .14, .44, 2.20, dict(canopy='gable', head='none')), ('pic', -3.50, 1.05, -1.78, 2.46, dict(n=3)), ('case', -.98, 3.28, .26, 4.58, dict(n=2)), ('case', -3.60, 3.28, -2.28, 4.58, dict(n=2))],
   back=[('bdoor', -3.28, .14, -2.42, 2.16), ('case', -.72, 1.05, .56, 2.36, dict(n=2)), ('pic', 1.68, .14, 3.35, 2.12, dict(n=2)), ('case', -3.52, 3.28, -2.24, 4.58, dict(n=2)), ('wc', -.40, 3.50, .32, 4.55), ('case', 2.10, 3.28, 3.38, 4.58, dict(n=2))], stacks=[], gutterf=[(-4.12, .70)], downf=[-3.98], downb=[3.98], soil=[(.72, [(-.04, 3.38, True)])], flue=[(-1.60, 1.9)], more=lambda k, P, e: wing(k, P, e, .92, 4.12, 1.12, [('garage', 1.42, .04, 3.72, 2.08), ('case', 1.62, 3.30, 3.46, 4.58, dict(n=3, head='none'))], 3.02, RENDER, 2.35)),
 # A big Edwardian semi-villa.
 'ns012': dict(size=(9.5, 11.0, 9.5), X=4.62, F=3.62, B=-4.40, E=5.70, YR=9.45, brick=DARK, rear=DARK, tile=SLATE, head='soldier', uhead='soldier', split=3.00, upper=DARK, band=True, verge=.10, barge=True, eaves=.24, dress=STONE, dtint=(.90, .87, .80), gutterf=[(-4.62, .90)],
   front=[('sash', -4.02, .78, -2.22, 2.50, dict(n=3, head='stone')), ('sash', -4.02, 3.60, -2.22, 5.28, dict(n=3, head='stone')), ('sash', -.98, 3.70, -.18, 5.05, dict(head='stone')), ('door', -1.18, .30, -.02, 2.68, dict(canopy='gable', head='none', out=1.0)), ('bay', 1.02, 4.12, .58, [(.78, 2.54), (3.58, 5.26)], dict(cant=.48, n=2, top=5.55, roof='gable', rise=2.75))],
   back=[('sash', -3.62, .82, -2.60, 2.46), ('sash', -1.96, .82, -.62, 2.46, dict(n=2)), ('bdoor', 2.10, .30, 3.00, 2.46), ('sash', -4.02, 3.52, -2.76, 5.16, dict(n=2)), ('wc', -.40, 3.92, .28, 5.12), ('sash', 2.26, 3.52, 3.50, 5.16, dict(n=2))], stacks=[(3.98, -.39, .42, .52, .95, 4), (-3.98, -.39, .42, .52, .95, 4)], downf=[-4.44], downb=[4.44], soil=[(.88, [(-.06, 3.76, True), (.6, 3.4, False)])], flue=[(1.55, 1.95)], **{'side+': [('sash', -1.2, 3.62, -.4, 5.1)], 'side-': [('sash', -1.2, 3.62, -.4, 5.1)]}),
 'ns250': dict(size=(7.77, 8.72, 8.7), X=3.72, F=3.90, B=-3.90, E=5.50, YR=7.86, brick=BUFF, rear=DARK, tile=SLATE, head='stone', dress=STONE, dtint=(.90, .85, .76), split=3.02, upper=BUFF, band=True, corbel=True,
   front=[('sash', 1.92, 3.60, 2.86, 5.08), ('sash', -1.10, 3.60, -.14, 5.08), ('sash', -3.14, 3.60, -2.52, 5.08), ('sash', -.02, .90, 1.72, 2.44, dict(n=2)), ('door', -3.26, .14, -2.44, 2.60, dict(head='hood'))],
   back=[('sash', -2.32, 3.60, -1.36, 5.08), ('wc', 1.72, 4.05, 2.34, 5.05), ('sash', -2.32, .92, -1.36, 2.44), ('bdoor', 1.52, .14, 2.44, 2.44), ('sash', -.42, 1.12, .72, 2.44, dict(n=2))], stacks=[(3.24, 0, .42, .50, .80, 4)], downf=[3.56], downb=[3.56], soil=[(1.10, [(2.04, 3.88, True), (.3, .95, False)])], flue=[(2.98, 1.9)], **{'side-': [('sash', -.45, 3.62, .45, 5.06), ('sash', -.45, .95, .45, 2.4)]}),
 # Empty, and boarded up: steel over every opening.
 'ns251': dict(size=(5.0, 8.55, 8.5), F=4.02, B=-4.02, E=5.32, YR=7.84, brick=SOOT, tile=SLATE, head='stone', corbel=True, ttint=(.92, .93, .88),
   front=[('steel', .62, .92, 1.82, 2.62), ('steel', .62, 3.40, 1.82, 5.08), ('steel', -1.74, 3.40, -.66, 5.08), ('steel', -1.74, .14, -.76, 2.56)], back=[('steel', -1.66, .14, -.74, 2.12), ('steel', .60, .92, 1.80, 2.62), ('steel', .60, 3.40, 1.80, 5.08), ('steel', -1.74, 3.40, -.66, 5.08)], stacks=[(1.98, 0, .42, .50, .72, 3)], downf=[-2.36], downb=[-2.36], soil=[(.05, [(-1.2, 3.25, True)])]),
 'ypf7j95o': dict(size=(5.47, 7.5, 5.47), F=2.30, B=-2.25, E=4.52, YR=6.58, brick=RENDER, tile=CONC, head='none', sill='stone', dress=STONE, dtint=(.60, .59, .57), modern=1, eaves=.20,
   front=[('steel', .88, .16, 1.80, 2.26), ('steel', -1.78, 1.05, .02, 2.32), ('steel', .46, 3.28, 1.88, 4.30), ('steel', -1.78, 3.28, -.34, 4.30)], back=[('steel', -1.80, .16, -.88, 2.26), ('steel', -.02, 1.05, 1.82, 2.32), ('steel', .34, 3.28, 1.76, 4.30), ('steel', -1.86, 3.28, -.60, 4.30)], stacks=[(1.88, 0, .32, .36, .75, 2)], downf=[2.58], downb=[2.58], soil=[(-.35, [(-1.2, 3.12, True)])]),
 # A tall Georgian front with stone to it, gables carried up as parapets.
 'rx8tv15v': dict(size=(8.27, 10.5, 5.56), X=4.02, F=.98, B=-2.26, E=7.10, YR=8.72, brick=RED, rear=SOOT, tile=SLATE, head='key', dress=STONE, dtint=(.92, .88, .80), split=4.25, upper=RED, band=True, corbel=True, eaves=.14,
   front=[('door', 1.16, .88, 2.18, 3.62, dict(head='hood')), ('sash', -2.00, 1.55, -.86, 3.70), ('sash', 1.12, 4.95, 2.18, 6.62), ('sash', -2.00, 4.95, -.96, 6.62)],
   back=[('sash', -2.00, 1.35, -1.00, 3.60), ('sash', 1.18, 1.35, 2.58, 3.60, dict(n=2)), ('bdoor', -.42, .72, .50, 2.96), ('sash', -1.98, 4.90, -1.04, 6.50), ('sash', 1.35, 4.90, 2.28, 6.50), ('wc', -.28, 5.30, .34, 6.45)], dormers=[(-.75, .75, 7.45, 8.05, .62, (-.52, 7.52, .52, 8.0))], stacks=[(3.52, -.64, .46, .50, .90, 2), (-3.52, -.64, .46, .50, .90, 2)], downf=[3.86], downb=[3.86], soil=[(.78, [(.05, 5.12, True), (-.2, 4.9, False)])], flue=[(-2.72, 2.5)]),
 'kkm2fgkl': dict(size=(7.53, 8.5, 4.33), X=3.62, F=1.88, B=-1.88, E=5.60, YR=7.20, brick=DARK, tile=SLATE, head='arch', corbel=True, eaves=.16, split=3.60, upper=DARK, band=False,
   front=mirror(('sash', 1.55, 1.14, 2.52, 2.62), ('sash', 1.55, 3.80, 2.52, 5.16)) + [('door', -.48, .16, .48, 2.64)], back=mirror(('sash', 1.55, 1.14, 2.52, 2.62), ('sash', 1.55, 3.80, 2.52, 5.16)) + [('bdoor', -.46, .16, .46, 2.42), ('wc', -.32, 4.05, .32, 5.12)], stacks=[(3.20, 0, .32, .44, .85, 2), (-3.20, 0, .32, .44, .85, 2)], downf=[3.44], downb=[3.44], soil=[(.88, [(0, 3.88, True), (.4, 3.65, False)])], flue=[(-1.10, 1.9)]),
 '38edw8ne': dict(size=(6.74, 8.5, 6.07), F=2.58, B=-2.50, E=5.12, YR=7.38, brick=RED, rear=RED, tile=SLATE, head='arch', eaves=.20, dress=PAINT, dtint=(.80, .79, .75),
   front=mirror(('sash', 1.42, .98, 2.28, 2.38), ('sash', 1.42, 3.52, 2.28, 4.78)) + [('door', -.46, .14, .46, 2.44), ('sash', -.40, 3.52, .40, 4.78)], back=mirror(('sash', 1.42, 3.52, 2.28, 4.78)) + [('wc', -.32, 3.80, .32, 4.74), ('bdoor', -1.98, .14, -1.10, 2.24), ('sash', .60, .98, 2.10, 2.34, dict(n=2))], stacks=[(-3.02, 0, .32, .42, .75, 2)], downf=[3.22], downb=[3.22], soil=[(.90, [(0, 3.64, True)])], flue=[(-.72, 1.9)]),
 # Deck-access flats of the sixties: a walkway along the front, a stair at the end.
 '4yptulcz': dict(size=(14.74, 7.0, 5.91), X=7.05, F=1.55, B=-2.40, E=5.35, YR=6.92, brick=DARK, tile=CONC, head='soldier', sill='tile', modern=1, eaves=.30, gutterf=[], gutter=True, downf=[], ridge=(.55, .5, .48),
   front=[(kd, x + a, y0, x + b, y1, dict(o)) for x in (5.72, 1.98, -1.62, -5.05) for kd, a, b, y0, y1, o in (('door', .02, .92, .14, 2.16, dict(nostep=0)), ('case', -1.45, -.42, 1.12, 2.22, dict(n=2)), ('door', .02, .92, 2.92, 4.92, dict(nostep=1)), ('case', -1.45, -.42, 3.88, 4.96, dict(n=2)))],
   back=[(kd, x + a, y0, x + b, y1, dict(o)) for x in (5.30, 1.75, -1.85, -5.40) for kd, a, b, y0, y1, o in (('case', -.95, .35, 1.12, 2.20, dict(n=2)), ('wc', .72, 1.22, 1.45, 2.20, {}), ('case', -.95, .35, 3.86, 4.95, dict(n=2)), ('wc', .72, 1.22, 4.20, 4.95, {}))], stacks=[], downb=[6.9, 0, -6.9], soil=[(6.95 - .9, [(6.2, 4.02, True)]), (2.40 - 0, [(2.7, 4.02, True)]), (-.95, [(-.9, 4.02, True)]), (-4.75, [(-4.5, 4.02, True)])], flue=[(5.0, 2.5), (1.2, 5.2), (-2.4, 2.5), (-6.0, 5.2)], more=lambda k, P, e: deck(k, P)),

 # Shops: homes and stores over a shopfront. What's below `shop` at the front is the shopfront's own (ShopFit): (how high, half how wide).
 'ye9tf391': dict(size=(6.69, 11.75, 6.32), F=2.75, B=-2.86, E=8.95, YR=10.62, shop=(3.55, 3.20), brick=RED, rear=DARK, tile=SLATE, head='none', dress=STONE, dtint=(.94, .89, .80), cornice=True, eaves=.30, gutterf=[],
   front=[(a, x0, y0, x1, y1, dict(sill='stone')) for a, x0, y0, x1, y1 in (('sash', .78, 3.86, 1.72, 5.42), ('sash', -1.72, 3.86, -.78, 5.42), ('sash', .78, 6.47, 1.72, 7.94), ('sash', -1.72, 6.47, -.78, 7.94))],
   back=[('bdoor', 1.42, .14, 2.34, 2.30, dict(head='stone')), ('sash', -2.30, 1.10, -1.05, 2.34, dict(n=2, head='stone')), ('sash', .92, 3.86, 1.80, 5.42, dict(head='stone')), ('wc', -.52, 4.30, .04, 5.36, dict(head='stone')), ('sash', -2.20, 3.86, -1.32, 5.42, dict(head='stone')), ('sash', .92, 6.47, 1.80, 7.94, dict(head='stone')), ('wc', -.52, 6.85, .04, 7.90, dict(head='stone')), ('sash', -2.20, 6.47, -1.32, 7.94, dict(head='stone'))],
   bars=[(-2.30, -1.05, 1.10, 2.34)], stacks=[(-2.98, 0, .32, .55, .95, 4)], downf=[], downb=[3.16], soil=[(.40, [(-.24, 4.10, True), (-.24, 6.65, True)])], flue=[(-2.70, 2.6)], more=lambda k, P, e: smart(k, P)),
 'lj3vm7lz': dict(size=(6.26, 11.03, 4.89), F=2.24, B=-2.30, E=8.08, YR=9.92, shop=(3.35, 3.06), brick=BUFF, rear=DARK, tile=SLATE, head='stone', corbel=True, eaves=.16,
   front=[('sash', x - .43, y0, x + .43, y1) for x in (1.82, 0, -1.82) for y0, y1 in ((3.66, 5.12), (6.16, 7.56))],
   back=[('bdoor', -2.40, .14, -1.50, 2.28), ('sash', .50, 1.10, 1.85, 2.34, dict(n=2)), ('sash', 1.38, 3.66, 2.24, 5.12), ('wc', -.28, 4.05, .28, 5.06), ('sash', -2.24, 3.66, -1.38, 5.12), ('sash', 1.38, 6.16, 2.24, 7.56), ('wc', -.28, 6.45, .28, 7.50), ('sash', -2.24, 6.16, -1.38, 7.56)], bars=[(.50, 1.85, 1.10, 2.34)], stacks=[(2.69, 0, .34, .42, .80, 3), (-2.69, 0, .34, .42, .80, 3)], downf=[], downb=[-3.0], soil=[(-.70, [(0, 3.88, True), (0, 6.28, True)])], flue=[(2.45, 2.6)]),
 'uy0rfqr3': dict(size=(4.41, 8.04, 4.71), F=1.63, B=-1.97, E=5.60, YR=7.06, shop=(3.40, 2.08), brick=LOCAL, tile=SLATE, head='stone', corbel=True, eaves=.20,
   front=[('sash', -.50, 3.58, .46, 5.02)], back=[('bdoor', .78, .14, 1.64, 2.26), ('sash', -1.52, 1.12, -.52, 2.26), ('sash', -1.45, 3.62, -.60, 4.98), ('wc', .55, 3.98, 1.10, 4.94)], bars=[(-1.52, -.52, 1.12, 2.26)], stacks=[(-1.88, 0, .30, .40, .80, 2)], downf=[], downb=[2.06], soil=[(.14, [(.82, 3.80, True)])], flue=[(-1.72, 2.6)]),
 '1g4et8iu': dict(size=(5.28, 11.65, 5.74), F=2.06, B=-2.84, E=8.80, YR=10.92, shop=(3.60, 2.57), brick=DARK, tile=SLATE, head='key', dress=STONE, dtint=(.92, .88, .80), cornice=True, eaves=.30, gutterf=[],
   front=[('sash', x - .37, y0, x + .37, y1) for x in (1.52, 0, -1.52) for y0, y1 in ((4.02, 5.52), (6.56, 7.80))],
   back=[('bdoor', 1.05, .14, 1.95, 2.28), ('sash', -1.80, 1.10, -.65, 2.32, dict(n=2)), ('sash', .98, 4.02, 1.80, 5.50), ('wc', -.30, 4.44, .24, 5.46), ('sash', -1.80, 4.02, -.98, 5.50), ('sash', .98, 6.56, 1.80, 7.80), ('wc', -.30, 6.78, .24, 7.74), ('sash', -1.80, 6.56, -.98, 7.80)], bars=[(-1.80, -.65, 1.10, 2.32)], dormers=[(-.62, .62, 9.30, 10.20, 1.28, (-.40, 9.42, .40, 10.14))], stacks=[(-2.28, -.39, .32, .50, .90, 4)], downf=[], downb=[2.46], soil=[(.62, [(-.03, 4.26, True), (-.03, 6.60, True)])], flue=[(-2.25, 2.6)]),
 '21xr9lyi': dict(size=(6.82, 9.90, 5.73), F=2.57, B=-2.62, E=6.12, YR=9.10, shop=(3.50, 3.29), brick=DARK, tile=SLATE, head='stone', corbel=True, eaves=.20,
   front=[('sash', .68, 3.94, 2.00, 5.30, dict(n=2)), ('sash', -2.10, 3.94, -.78, 5.30, dict(n=2))], back=[('bdoor', 1.50, .14, 2.40, 2.28), ('sash', -2.35, 1.10, -1.00, 2.34, dict(n=2)), ('sash', 1.10, 3.94, 2.02, 5.30), ('wc', -.42, 4.30, .14, 5.26), ('sash', -2.26, 3.94, -1.30, 5.30)], bars=[(-2.35, -1.00, 1.10, 2.34)],
   dormers=[(.62, 1.82, 6.68, 7.62, 2.02, (.86, 6.80, 1.58, 7.54)), (-2.48, -1.28, 6.68, 7.62, 2.02, (-2.24, 6.80, -1.52, 7.54))], stacks=[(2.98, 0, .34, .48, .80, 4)], downf=[], downb=[-3.26], soil=[(.55, [(-.14, 4.10, True)])], flue=[(-2.80, 2.6)]),
 '4byg2qcs': dict(size=(6.16, 8.15, 6.56), F=2.97, B=-3.06, E=5.72, YR=7.18, shop=(3.40, 3.01), brick=SOOT, tile=SLATE, head='stone', dress=STONE, dtint=(.84, .80, .73), corbel=True, eaves=.18,
   front=[('sash', 1.02, 3.76, 1.92, 5.14), ('sash', -1.80, 3.76, -.88, 5.14)], back=[('bdoor', -2.12, .14, -1.20, 2.28), ('sash', .60, 1.10, 1.95, 2.30, dict(n=2)), ('sash', 1.05, 3.76, 1.92, 5.14), ('wc', -.38, 4.14, .20, 5.10), ('sash', -1.96, 3.76, -1.08, 5.14)], bars=[(.60, 1.95, 1.10, 2.30)], stacks=[(-2.68, .20, .34, .46, .85, 3)], downf=[], downb=[2.94], soil=[(-.66, [(-.1, 3.95, True)])], flue=[(2.45, 2.55)]),
 'vfkgffjv': dict(size=(8.37, 9.2, 8.09), X=4.10, F=2.96, B=-3.72, E=5.62, YR=8.12, shop=(3.45, 3.94), brick=LOCAL, tile=SLATE, head='stone', corbel=True, eaves=.20,
   front=[('sash', 1.92, 3.68, 2.78, 5.08), ('sash', -.42, 3.68, .42, 5.08), ('sash', -2.68, 3.68, -1.82, 5.08)], back=[('bdoor', 2.05, .14, 2.98, 2.28), ('sash', -.40, 1.10, .85, 2.32, dict(n=2)), ('sash', -3.10, 1.10, -1.85, 2.32, dict(n=2)), ('sash', 1.95, 3.68, 2.82, 5.08), ('wc', .22, 4.05, .80, 5.04), ('sash', -2.80, 3.68, -1.92, 5.08)], bars=[(-3.10, -1.85, 1.10, 2.32)],
   dormers=[(1.02, 2.22, 6.32, 7.22, 1.95, (1.26, 6.44, 1.98, 7.14)), (-2.42, -1.22, 6.32, 7.22, 1.95, (-2.18, 6.44, -1.46, 7.14))], stacks=[(3.68, -.38, .36, .50, .85, 3), (-3.68, -.38, .36, .50, .85, 3)], downf=[], downb=[-3.96], soil=[(1.30, [(.51, 3.86, True)])], flue=[(-3.45, 2.55)], **{'side+': [('sash', -1.6, 3.68, -.7, 5.05)], 'side-': [('sash', -1.6, 3.68, -.7, 5.05)]}),
 # Stucco, with a parapet; brick at the back, where nobody was meant to look.
 '1qjlcx68': dict(size=(6.53, 9.90, 5.41), F=2.44, B=-2.42, E=8.72, YR=8.72, flat=.80, shop=(3.55, 3.20), brick=PAINT, btint=(.74, .71, .62), rear=DARK, tile=SLATE, head='none', dress=PAINT, dtint=(.82, .79, .71), gutter=False,
   front=[('sash', x - .38, y0, x + .38, y1) for x in (1.58, 0, -1.58) for y0, y1 in ((4.02, 5.50), (6.62, 8.02))],
   back=[('bdoor', -2.42, .14, -1.50, 2.28), ('sash', .55, 1.10, 1.95, 2.34, dict(n=2, head='stone')), ('sash', 1.22, 4.02, 2.10, 5.50, dict(head='stone')), ('wc', -.32, 4.40, .26, 5.44, dict(head='stone')), ('sash', -2.14, 4.02, -1.26, 5.50, dict(head='stone')), ('sash', 1.22, 6.62, 2.10, 8.02, dict(head='stone')), ('wc', -.32, 6.92, .26, 7.96, dict(head='stone')), ('sash', -2.14, 6.62, -1.26, 8.02, dict(head='stone'))], bars=[(.55, 1.95, 1.10, 2.34)], stacks=[], soil=[(-.70, [(-.03, 4.22, True), (-.03, 6.74, True)])], flue=[(2.55, 2.6)], more=lambda k, P, e: (smart(k, P), stack(k, 2.86, -.6, .32, .60, 8.7, 1.25, 4, RENDER), stack(k, -2.86, -.6, .32, .60, 8.7, 1.25, 4, RENDER), pipe(k, 3.0, P['B'] - .06, 0, 8.6, .040, -1))),
 'ns006': dict(size=(7.0, 9.0, 9.0), F=4.35, B=-4.22, E=6.08, YR=7.92, shop=(3.38, 3.44), brick=LOCAL, tile=SLATE, head='stone', corbel=True, eaves=.16,
   front=[('sash', 1.22, 4.08, 2.42, 5.60, dict(n=2)), ('sash', -2.24, 4.08, -1.04, 5.60, dict(n=2))], back=[('sash', -2.28, .92, -1.10, 2.34, dict(n=2)), ('bdoor', .96, .14, 1.90, 2.28), ('sash', -2.24, 4.08, -1.10, 5.60), ('wc', -.20, 4.50, .36, 5.54), ('sash', 1.26, 4.08, 2.36, 5.60)], bars=[(-2.28, -1.10, .92, 2.34)], stacks=[(2.94, 0, .40, .50, .75, 3)], downf=[], downb=[-3.34], soil=[(.74, [(.08, 4.30, True)])], flue=[(-2.72, 2.6)]),

 # The pub on the corner.
 '22j4dcdp': dict(size=(9.18, 9.15, 9.16), build=pub),
 # An office block of the eighties: brick with darker bands, aluminium windows, a glass way in.
 'rl5wrk3s': dict(size=(18.61, 8.6, 16.34), X=9.15, F=4.15, B=-7.55, E=7.90, YR=7.90, flat=.55, plaincap=True, brick=DARK, rear=DARK, tile=SLATE, head='none', sill='tile', modern=2, deep=.09, dress=CONC, dtint=(.80, .79, .76), gutter=False,
   front=[('void', -2.92, .14, .76, 7.55)] + [('pic', x - .60, y0, x + .60, y1, dict(n=2)) for x in (7.86, 6.0, 4.25, 2.35, -4.25, -6.05, -7.85) for y0, y1 in ((1.62, 3.47), (5.38, 7.18))],
   back=[('pic', x - .58, y0, x + .58, y1, dict(n=2)) for x in (7.0, 5.1, 2.95, 1.1, -2.0, -4.2, -6.2) for y0, y1 in ((1.62, 3.47), (5.38, 7.18))] + [('bdoor', -.98, .14, -.02, 2.28)], stacks=[], flue=[(3.95, 2.6)],
   **{sd: [('pic', a, y0, b, y1) for a, b in ((-7.0, -5.6), (-3.45, -2.05), (-.95, .45), (1.55, 2.95)) for y0, y1 in ((1.62, 3.47), (5.38, 7.18))] for sd in ('side+', 'side-')}, more=entrance),
}
def whole_(id): P = dict(PLANS[id]); like = P.pop('like', None); return {**whole_(like), **P} if like else P
for id_ in [q for q in PLANS if (PLANS[q].get('like') or q) in DEEP]: PLANS[id_ + 's'] = whole_(id_)
for id_, e_ in DEEP.items():
    if id_ in PLANS: P_ = PLANS[id_]; P_.update(RG=P_.get('RG', (P_['F'] + P_['B']) / 2), B=P_['B'] - e_, size=(P_['size'][0], P_['size'][1], P_['size'][2] + e_), e=e_)
# The ones with a conservatory on the back (<id>c). Whoever put it up had the soil stack and the boiler's flue moved first, so nothing comes down the wall inside it: a door or a window under it is wholly inside or well clear of it.
# CONS[id]: which width (s 2.6, m 3.0, l 3.5, x 4.3 m) and where its middle is along the back wall. Tools/Town/conservatories.py says which houses have one; Town/Renewed.cs stands them there.
CONS_HALF = {'s': 1.30, 'm': 1.50, 'l': 1.75, 'x': 2.15}; CONS_WALL = .31; CONS_TOP = 3.04; CONS = {}
def conspan(P, order):
    """the widest that goes, where, and which windows had to be shifted along for it"""
    X = P['size'][0] / 2; low = [q for q in P['back'] if q[2] < 2.6]; ups = [q for q in P['back'] if q[2] >= 2.6]; dr = [q for q in low if q[0] in ('bdoor', 'plain')]; two = any(q[1] > 0 for q in dr) and any(q[3] < 0 for q in dr) and len(dr) > 1; down = P.get('downb', [-X + .14])
    if two: low = [q for q in low if q[1] > 0]; ups = [q for q in ups if q[1] > -.1]; dr = [q for q in dr if q[1] > 0]
    for code in order:
        h = CONS_HALF[code]; best = None
        for c in np.arange((h + .07) if two else -X + h + .16, X - h - .15, .01):
            a, b = c - h, c + h; cost = 0; moved = {}; now = []
            if any(a - .17 < x < b + .17 for x in down) or any(q[3] > a - .05 and q[1] < b + .05 and q[2] < CONS_TOP for q in ups): continue
            if not any(q[1] >= a + CONS_WALL and q[3] <= b - CONS_WALL for q in dr) or any(not (q[1] >= a + CONS_WALL and q[3] <= b - CONS_WALL or q[3] <= a - .13 or q[1] >= b + .13) for q in dr): continue
            now = [(q[1], q[3]) for q in dr]; ok = True
            for q in sorted((q for q in low if q not in dr), key=lambda q: abs((q[1] + q[3]) / 2 - c)):
                for d in [0] + [s * v for v in np.arange(.02, 1.01, .02) for s in (1, -1)]:
                    u, v = q[1] + d, q[3] + d
                    if (u >= a + CONS_WALL and v <= b - CONS_WALL or v <= a - .13 or u >= b + .13) and (.25 if two else -X + .3) < u and v < X - .35 and all(u > n + .16 or v < m - .16 for m, n in now) and not any(u - .1 < x < v + .1 for x in down): break
                else: ok = False; break
                now.append((u, v)); cost += abs(d)
                if d: moved[q[1:5]] = d
            if not ok: continue
            s = -3 * cost + min(min(u - a, b - v) for u, v in now[:len(dr)] if a < u < b)
            if best is None or s > best[0]: best = (s, code, float(round(c, 3)), two, moved)
        if best: return best[1:]
    return None
def consvariant(id, order):
    P = whole_(id)
    if 'back' not in P or P.get('build'): return
    s = conspan(P, order)
    if not s: return
    code, c, two, moved = s; P['back'] = [(q[0], q[1] + d, q[2], q[3] + d, *q[4:]) if (d := moved.get(tuple(q[1:5]), -moved.get((-q[3], q[2], -q[1], q[4]), 0) if two else 0)) else q for q in P['back']]; h = CONS_HALF[code]; X = P['size'][0] / 2 - .1; spans = [(c - h, c + h)] + ([(-c - h, -c + h)] if two else []); inside = lambda x, m: any(a - m < x < b + m for a, b in spans); clear = lambda x, m, y=99: not inside(x, m) and not any(q[1] - m < x < q[3] + m and q[2] < y for q in P['back']) and abs(x) < X
    def shift(x, m, y=99, more=()):
        if clear(x, m, y) and all(abs(x - o) > .3 for o in more): return x
        for d in np.arange(.05, 4, .05):
            for t in (x + d, x - d):
                if (not two or t * x > 0) and clear(t, m, y) and all(abs(t - o) > .3 for o in more): return float(round(t, 3))
    taken = list(P.get('downb', [-P['size'][0] / 2 + .14])); soil_, fl = [], []
    if any(inside(x, .16) for x in taken): return
    for x, br in P.get('soil', []):
        t = shift(x, .14, 99, taken)
        if t is None: continue   # nowhere outside for it: it was boxed in and taken up through the house
        taken.append(t); soil_.append((t, [q for q in br if q[1] > CONS_TOP + .05]))
    for x, y in P.get('flue', []):
        t = shift(x, .36, 2.6, taken)
        if t is not None: fl.append((t, y))
    P.update(soil=soil_, flue=fl); PLANS[id + 'c'] = P; CONS[id] = (code, c, two)
for n_, id_ in enumerate(['ns001', 'ns002', 'wp616slp', 'ns003', 'ns031', '103qu7uv', 'ns011', 'ns030', 'ji1y3hr1', 'q5992fok', 'ns027', 'ns038', 'u3y87se0', 'ns010', 'ja6te2kh', 'ns040', '38edw8ne', 'ns007', 'ns009', 'ns249', 'ns012', 'ns068', 'ns039']): id_ in PLANS and consvariant(id_, ('l', 'm', 'x', 's') if n_ % 3 else ('x', 'l', 'm', 's'))
