"""Shop fittings: what every shop is furnished with (stage 5, batch 1). Real sizes: shelving bays a metre wide, 47 cm deep at the base, 1.4 m high down the middle and 2.1 m round the walls; a till counter
90 cm high; an open chiller two and a half metres wide. Made with yard.py's tools, each of it used: shelves knocked at the front edge, kick plates scuffed. +z is the side a customer stands."""
from yard import *
import sitekit as K
from sitekit import chip, letters, FB, FM, CREAM, quad, top
rg = np.random.default_rng(51)
SHELF, UPR, KICK, STRIP = 'METAL:.52,.50,.45', 'METAL:.36,.35,.32', 'METAL:.085,.085,.088', 'PLASTIC:.34,.018,.02'
LAM, EDGE, CHROME, GLOW = 'POLY:.36,.27,.17', 'PLASTIC:.06,.045,.035', 'ROD', 'HEAD'
def bit(a, b, c, r, mat): return chip(a / 2, b / 2, c / 2, min(r, a / 5, b / 5, c / 5), mat)   # a small bevelled block, whole sizes
def strip(Y, x0, x1, y, z, col=STRIP, tickets=True, n=None):
    """the strip the prices go in, along a shelf's front, and the tickets in it"""
    Y.mesh(loft([[(x, y - .019, z), (x, y - .019, z + .004), (x, y + .018, z + .010), (x, y + .018, z + .004)] for x in (x0, x1)], col), 'ticket strip', sharp=40)
    if tickets:
        m = M(); k = n or int((x1 - x0) / .16)
        for i in range(k):
            if rg.random() < .14: continue
            c = x0 + (x1 - x0) * (i + .5) / k + rg.uniform(-.02, .02); w, h = .026, .0135; col_ = 'PAINT:.62,.60,.54' if rg.random() < .8 else 'PAINT:.66,.50,.05'; m = m + M([(c - w, y - h, z + .0052), (c + w, y - h, z + .0052), (c + w, y + h, z + .0098), (c - w, y + h, z + .0098)], [(0, 1, 2, 3)], col_)
        Y.mesh(m, 'tickets', fix=False)
def shelf(Y, x0, x1, y, z0, z1, side=1, col=STRIP):
    """one pressed steel shelf: front edge folded down and back under, a lip at the back, on two brackets; z0 is the back"""
    s = 1 if z1 > z0 else -1; pr = [(z0, y), (z1 - s * .004, y), (z1, y - .004), (z1, y - .034), (z1 - s * .004, y - .038), (z1 - s * .018, y - .038), (z1 - s * .018, y - .035), (z1 - s * .005, y - .033), (z1 - s * .005, y - .006), (z0, y - .003)]; Y.plate(pr, x0 + .003, x1 - .003, SHELF, .0006, 'zy', name='shelf')
    for x in (x0 + .012, x1 - .012): Y.plate([(z0, y - .004), (z1 - s * .03, y - .006), (z1 - s * .03, y - .022), (z0, y - .075)], x - .002, x + .002, UPR, .0006, 'zy', name='bracket')
    if s > 0: strip(Y, x0 + .006, x1 - .006, y - .019, z1 + .001, col)
    else:   # the far side is the same thing turned round
        n0 = len(Y.col.objects); strip(Y, -x1 + .006, -x0 - .006, y - .019, -z1 + .001, col)
        for o in list(Y.col.objects)[n0:]:
            for v in o.data.vertices: v.co = (-v.co[0], -v.co[1], v.co[2])
def upright(Y, x, z, h, w=.030, d=.060):
    """a slotted post: the slots are real"""
    Y.plate(box2(-w / 2, 0, w / 2, h, .002), z - d / 2, z + d / 2, UPR, .002, 'xy', name='upright', move=lambda q: q + [x, 0, 0]); m = M()
    for s in (1, -1):
        for y in np.arange(.18, h - .05, .05):
            for e in (-.006, .006): m = m + M([(x + e - .002, y - .012, z + s * (d / 2 + .0004)), (x + e + .002, y - .012, z + s * (d / 2 + .0004)), (x + e + .002, y + .012, z + s * (d / 2 + .0004)), (x + e - .002, y + .012, z + s * (d / 2 + .0004))], [(0, 1, 2, 3) if s > 0 else (3, 2, 1, 0)], 'MESHY')
    Y.mesh(m, 'slots', fix=False); Y.box((x - w / 2 - .002, h, z - d / 2 - .002), (x + w / 2 + .002, h + .012, z + d / 2 + .002), 'PLASTIC', .003)
def backpanel(Y, x0, x1, y0, y1, z):
    Y.plate(box2(x0 + .016, y0, x1 - .016, y1, .002), z - .005, z + .005, SHELF, .001, 'xy', name='back panel'); m = M()
    for y in np.arange(y0 + .36, y1, .36): Y.box((x0 + .016, y - .003, z - .0062), (x1 - .016, y + .003, z + .0062), UPR, .001)
def bay(Y, x0, x1, h, sides=(1, -1), depth=.37, base=.47, shelves=4, col=STRIP, z=0, ends=(True, True)):
    for x, e in ((x0, ends[0]), (x1, ends[1])):
        if e: upright(Y, x, z, h)
    backpanel(Y, x0, x1, .13, h - .01, z)
    for s in sides:
        Y.plate([(z + s * .03, .0), (z + s * (base - .03), .0), (z + s * (base - .03), .115), (z + s * .03, .115)], x0 + .004, x1 - .004, KICK, .002, 'zy', name='kick'); shelf(Y, x0, x1, .150, z + s * .032, z + s * base, col=col)
        for k in range(shelves): y = .15 + (h - .34) * (k + 1) / shelves * (1.0 if k < shelves - 1 else .985) + rg.choice((-.0, .0)); shelf(Y, x0, x1, y, z + s * .032, z + s * (depth + .032 - .0 * k), col=col)
def gondola(Y):
    """shelving for the middle of the floor, both sides, two metres of it"""
    bay(Y, -1, 0, 1.40, ends=(True, False)); bay(Y, 0, 1, 1.40); Y.plate(box2(-1.015, -.035, 1.015, .035, .004), 1.412, 1.424, SHELF, .003, 'xz', name='cap')
def gondola_end(Y):
    """the bay across the end of a run, for whatever's on offer"""
    bay(Y, -.5, .5, 1.40, sides=(1,), depth=.37, shelves=3); Y.plate(box2(-.48, 1.44, .48, 1.68, .012), -.006, .006, 'PAINT:.66,.50,.05', .002, 'xy'); letters(Y, 'DEAL, MAN', (0, 1.56, .006), (1, 0, 0), (0, 1, 0), .15, FB, 'PAINT:.38,.02,.02', .005, .0008); [Y.box((x - .01, 1.40, -.008), (x + .01, 1.46, .008), UPR, .002) for x in (-.4, .4)]
def wallbay(Y):
    """shelving against a wall, two metres of it, higher than you can comfortably reach"""
    bay(Y, -1, 0, 2.10, sides=(1,), shelves=5, ends=(True, False)); bay(Y, 0, 1, 2.10, sides=(1,), shelves=5); Y.plate([(-.02, 2.02), (.44, 2.14), (.44, 2.15), (-.02, 2.035)], -1, 1, SHELF, .002, 'zy', name='canopy'); Y.box((-1, 2.10, .44), (1, 2.22, .452), STRIP, .003)
def drinks(Y, name='CHILLED, LIKE', col='PAINT:.018,.10,.26'):
    """an upright drinks fridge: a lit header, a glass door on a full-height handle, five wire shelves, grille at the foot"""
    w, d, h = .34, .33, 2.00; Y.plate(box2(-w, .10, w, h, .012), -d, -d + .03, col, .004, 'xy', name='back'); [Y.plate([(-d, .10), (d - .05, .10), (d - .05, h), (-d, h)], s * w, s * (w - .035), col, .006, 'zy', name='side') for s in (1, -1)]; Y.box((-w + .03, .10, -d + .02), (w - .03, .16, d - .05), 'POLY:.62,.62,.60', .004); Y.box((-w + .03, h - .30, -d + .02), (w - .03, h - .26, d - .05), 'POLY:.62,.62,.60', .004); Y.box((-w + .036, .16, -d + .030), (w - .036, h - .30, -d + .038), 'POLY:.62,.62,.60', .002); [Y.box((s * (w - .036) - .002, .16, -d + .03), (s * (w - .036) + .002, h - .30, d - .06), 'POLY:.62,.62,.60', .001) for s in (1, -1)]
    Y.box((-w, .0, -d + .04), (w, .10, d - .08), KICK, .006); [Y.box((-w + .03, .020 + .013 * i, d - .082), (w - .03, .026 + .013 * i, d - .074), 'PLASTIC', .001) for i in range(6)]
    Y.plate(box2(-w, h - .26, w, h, .015), d - .05, d + .012, 'POLY:.70,.70,.68', .008, 'xy', seg=3, name='header'); Y.plate(box2(-w + .02, h - .245, w - .02, h - .015, .012), d + .010, d + .0135, col, .001, 'xy'); letters(Y, name, (0, h - .13, d + .0135), (1, 0, 0), (0, 1, 0), .072, FB, CREAM, .003, .0006)
    Y.plate(box2(-w + .004, .11, w - .004, h - .268, .014), d - .045, d, 'PLASTIC:.035,.035,.036', .005, 'xy', holes=[box2(-w + .052, .162, w - .052, h - .318, .010)], name='door'); Y.plate(box2(-w + .048, .158, w - .048, h - .314, .010), d - .028, d - .018, 'GLASS', .0005, 'xy', name='glass'); Y.plate(box2(w - .050, .55, w - .018, 1.45, .012), d, d + .032, 'METAL:.40,.40,.41', .008, 'xy', seg=3, name='handle'); [Y.box((-w + .005, y - .03, d - .01), (-w + .035, y + .03, d + .006), 'PLASTIC', .003) for y in (.20, h - .36)]
    for y in np.linspace(.42, 1.42, 4):
        [Y.pin((-w + .04, y, z), (w - .04, y, z), .0028, 'METAL:.60,.60,.60') for z in (-d + .05, -.10, .06, d - .09)]; m = M()
        for x in np.linspace(-w + .05, w - .05, 20): m = m + bit(.0028, .0028, d * 2 - .14, .0008, 'METAL:.60,.60,.60').at((x, y + .004, -.02))
        Y.mesh(m, 'wires', fix=False); strip(Y, -w + .045, w - .045, y - .006, d - .086, 'PLASTIC:.45,.45,.44', n=5)
    [Y.pin((s * (w - .052), .20, d - .065), (s * (w - .052), h - .36, d - .065), .007, GLOW) for s in (1, -1)]; [Y.pin((s * (w - .06), 0, z), (s * (w - .06), .03, z), .02, 'RUBBER') for s in (1, -1) for z in (-d + .09, d - .13)]
def multideck(Y):
    """the open chiller for milk, butter and bait: curved ends, four decks stepping back, a lit canopy, a night blind rolled up in it, bumper rail, grille"""
    L, H = 1.25, 2.02; out = fillet([(-.38, .0, .01), (.38, .0, .02), (.42, .10, .03), (.42, .44, .04), (.34, .50, .05), (.02, .62, .20), (-.02, 1.70, .10), (.30, 1.80, .06), (.33, 1.90, .05), (.30, H, .05), (-.38, H, .01)], .02, 6); white = 'PAINT:.60,.59,.55'; inn = 'POLY:.64,.64,.62'
    for s in (1, -1): Y.plate(fillet([(-.38, 0), (.40, 0), (.44, .10), (.44, .50, .08), (.24, .80, .30), (.20, 1.55, .30), (.36, 1.80, .10), (.36, H, .06), (-.38, H)], .02, 8), s * L, s * (L + .045), white, .010, seg=3, holes=[fillet([(-.02, .78, .05), (.14, .82, .10), (.12, 1.58, .10), (-.02, 1.62, .05)], .05, 6)], name='end'); Y.plate(fillet([(-.03, .77, .05), (.15, .81, .10), (.13, 1.59, .10), (-.03, 1.63, .05)], .05, 6), s * (L + .018), s * (L + .024), 'GLASS', .0005)
    Y.box((-L, .10, -.38), (L, H, -.33), white, .004); Y.box((-L, .52, -.33), (L, H - .1, -.325), inn, .001); Y.plate([(-.33, .44), (.36, .44), (.36, .47), (-.33, .47)], -L, L, inn, .002, 'zy'); Y.plate(fillet([(.36, .12), (.42, .12), (.42, .46, .03), (.36, .46)], .012, 5), -L, L, white, .003, 'zy', name='front'); Y.box((-L, .0, -.34), (L, .12, .34), KICK, .004); m = M()
    for x in np.arange(-L + .05, L - .04, .022): m = m + bit(.006, .060, .004, .001, 'PLASTIC').at((x, .065, .343))
    Y.mesh(m, 'grille', fix=False); Y.plate(fillet([(.418, .33), (.452, .33), (.452, .39), (.418, .39)], .012, 6), -L - .01, L + .01, 'PLASTIC:.018,.10,.26', .003, 'zy', name='bumper')
    Y.plate(fillet([(-.33, H - .13), (.20, H - .15), (.33, H - .17), (.345, H - .02, .02), (-.33, H)], .01, 5), -L, L, white, .004, 'zy', name='canopy'); Y.plate(box2(-L + .03, H - .155, L - .03, H - .025, .01), .342, .346, 'PAINT:.018,.10,.26', .001, 'xy'); letters(Y, 'MILK  BUTTER  BAIT', (0, H - .09, .346), (1, 0, 0), (0, 1, 0), .085, FB, CREAM, .003, .0006); Y.pin((-L + .04, H - .175, .25), (L - .04, H - .175, .25), .012, GLOW); Y.pin((-L + .02, H - .19, .30), (L - .02, H - .19, .30), .022, 'METAL:.55,.55,.55')
    for y, z in ((.80, .22), (1.08, .17), (1.36, .12), (1.62, .07)):
        for k in (-1, 0): x0, x1 = k * L + (0 if k else 0), (k + 1) * L; x0 += .004; x1 -= .004; Y.plate([(-.32, y - .004), (z, y - .03), (z, y - .018), (-.32, y + .006)], x0, x1, inn, .0015, 'zy', name='deck'); strip(Y, x0, x1, y - .022, z + .002, 'PLASTIC:.50,.50,.48'); Y.box((x0, y - .012, z - .004), (x1, y + .022, z - .001), 'CLEAR', .0006)
    Y.plate([(-.32, .50), (.35, .47), (.35, .485), (-.32, .515)], -L, L, inn, .001, 'zy'); strip(Y, -L + .01, L - .01, .455, .425, 'PLASTIC:.50,.50,.48'); [Y.pin((x, .62, -.326), (x, H - .2, -.326), .008, 'METAL:.5,.5,.5') for x in (-L + .02, 0, L - .02)]
def icecream(Y):
    """the chest freezer by the door: a rounded tub, two curved lids that slide, a rubber rim, wire baskets inside, wheels"""
    w, d, h = .64, .33, .86; blue = 'PAINT:.03,.20,.40'; o = box2(-w, -d, w, d, .09); inn_ = box2(-w + .065, -d + .065, w - .065, d - .065, .05); Y.plate(o, .09, h - .05, 'PAINT:.64,.63,.60', .012, 'xz', holes=[inn_], seg=3, name='tub'); Y.plate(inset(inn_, -.01), .22, .24, 'POLY:.64,.64,.62', .002, 'xz'); Y.plate(o, h - .055, h, 'PLASTIC:.07,.07,.072', .010, 'xz', holes=[inset(inn_, .004)], seg=3, name='rim'); Y.plate(inset(o, -.003), .30, .58, blue, .002, 'xz', holes=[inset(o, .004)], name='band'); letters(Y, 'BAIRN’S TREATS', (0, .44, d + .004), (1, 0, 0), (0, 1, 0), .115, FB, 'PAINT:.66,.50,.05', .003, .0006)
    for k, (x0, x1, lift) in enumerate(((-w + .055, .02, .012), (-.02, w - .055, .028))): P = np.array([[(x, h + lift + .05 * (1 - (z / (d - .05)) ** 2), z) for x in np.linspace(x0 + .02, x1 - .02, 3)] for z in np.linspace(-d + .05, d - .05, 15)]); Y.mesh(top(P, 'GLASS'), 'lid', fix=False); [Y.mesh(tubeq([(x, h + lift + .05 * (1 - (z / (d - .05)) ** 2), z) for z in np.linspace(-d + .05, d - .05, 15)], .008, 8, 'PLASTIC:.07,.07,.072'), 'lid frame') for x in (x0 + .012, x1 - .012)]; [Y.pin((x0 + .01, h + lift, z), (x1 - .01, h + lift, z), .008, 'PLASTIC:.07,.07,.072') for z in (-d + .05, d - .05)]; Y.box(((x1 if k == 0 else x0) - .012, h + lift + .045, -.05), ((x1 if k == 0 else x0) + .012, h + lift + .068, .05), 'PLASTIC:.38,.02,.02', .005)
    for x in (-.37, 0, .37):
        m = M(); a, b = x - .165, x + .165
        for z in np.linspace(-.24, .24, 11): m = m + bit(.33, .003, .003, .0008, 'METAL:.60,.60,.60').at((x, .42, z))
        for q in np.linspace(a, b, 9): m = m + bit(.003, .003, .48, .0008, 'METAL:.60,.60,.60').at((q, .417, 0))
        for z in (-.24, .24): m = m + bit(.33, .30, .003, .0008, 'METAL:.60,.60,.60').at((x, .57, z)) if False else m
        for yy in (.42, .54, .66, .76): m = m + bit(.33, .004, .004, .001, 'METAL:.60,.60,.60').at((x, yy, -.24)) + bit(.33, .004, .004, .001, 'METAL:.60,.60,.60').at((x, yy, .24)) + bit(.004, .004, .48, .001, 'METAL:.60,.60,.60').at((a, yy, 0)) + bit(.004, .004, .48, .001, 'METAL:.60,.60,.60').at((b, yy, 0))
        Y.mesh(m, 'basket', fix=False)
    for x in (-w + .12, w - .12):
        for z in (-d + .08, d - .08): Y.turn([(-.014, 0), (-.014, .034), (.014, .034), (.014, 0)], (x, .036, z), (1, 0, 0), 'RUBBER', 20); Y.box((x - .022, .05, z - .022), (x + .022, .095, z + .022), 'METAL:.3,.3,.3', .003)
def counter(Y, L=.95, glass=True):
    """the till counter: laminate with a worn edge, sweets behind glass where a bairn can see them, a flap at one end"""
    h = .92; Y.plate(box2(-L, -.34, L, .36, .03), h - .038, h, LAM, .005, 'xz', seg=3, name='worktop'); Y.plate(box2(-L - .001, -.341, L + .001, .361, .03), h - .032, h - .006, EDGE, .002, 'xz', name='edging'); Y.box((-L + .02, .0, -.30), (L - .02, .09, .26), KICK, .004)
    for x in (-L + .02, 0, L - .02): Y.box((x - .010, .09, -.32), (x + .010, h - .038, .32), LAM, .002)
    Y.box((-L + .02, .09, .29), (L - .02, .30, .32), LAM, .003); Y.box((-L + .02, .09, -.02), (L - .02, h - .04, -.005), LAM, .002); [Y.plate(box2(x0 + .012, .30, x1 - .012, h - .045, .004), .305, .311 if glass else .319, 'GLASS' if glass else LAM, .0005 if glass else .003, 'xy') for x0, x1 in ((-L + .02, 0), (0, L - .02))]; [Y.box((-L + .03, y, .0), (L - .03, y + .006, .285 - .05 * k), 'CLEAR', .001) for k, y in enumerate((.30, .50, .70))]; [Y.pin((-L + .03, y, .300), (L - .03, y, .300), .006, 'METAL:.5,.5,.5') for y in (.305, h - .05)]
    for s in (-1, 0): Y.box((s * (L - .03) + .02, .55, -.315), ((s + 1) * (L - .03) - .01, .565, -.02), LAM, .002)
def till(Y):
    """a shop till: a drawer, a touch screen leaning back on its stand, the customer's own little screen, a receipt printer with a curl of paper, a card machine on its stalk, a scanner"""
    Y.plate(box2(-.205, -.21, .205, .21, .010), 0, .105, 'DARK', .006, 'xz', seg=3, name='drawer case'); Y.plate(box2(-.195, .012, .195, .094, .006), -.222, -.205, 'DARK', .004, 'xy', name='drawer'); Y.turn([(0, .0), (0, .012), (.004, .012), (.006, .008), (.006, 0)], (0, .055, -.222), (0, 0, -1), 'ROD', 20, 'lock'); R_ = rot(0, 24); mv = lambda q: q @ R_.T + V(-.04, .32, -.02); Y.plate(box2(-.165, -.115, .165, .115, .012), -.018, .018, 'PLASTIC:.03,.03,.032', .006, 'xy', seg=3, name='screen', move=lambda q: q * [1, 1, -1] @ R_.T * 1 + V(-.04, .32, -.02)) if False else None
    a = math.radians(22); n = V(0, math.sin(a), -math.cos(a)); up = V(0, math.cos(a), math.sin(a)); rt = V(-1, 0, 0); B = np.array([rt, up, n]).T; pos = V(-.05, .30, -.03); at = lambda q: q @ B.T + pos; Y.plate(box2(-.165, -.115, .165, .115, .012), -.018, .016, 'PLASTIC:.03,.03,.032', .006, 'xy', seg=3, name='screen', move=at); Y.plate(box2(-.150, -.100, .150, .100, .004), .0155, .0170, 'GLOSS', .0005, 'xy', move=at); m = M()
    for i in range(5):
        for j in range(4): c = ('PAINT:.05,.22,.42', 'PAINT:.30,.03,.03', 'PAINT:.06,.28,.10', 'PAINT:.55,.38,.03')[(i * 3 + j) % 4]; x, y = -.130 + .040 * i, -.085 + .036 * j; q = at(np.array([(x - .017, y - .014, .0176), (x + .017, y - .014, .0176), (x + .017, y + .014, .0176), (x - .017, y + .014, .0176)])); m = m + M([tuple(v) for v in q], [(0, 1, 2, 3)], c)
    Y.mesh(m, 'keys', fix=False); q = at(np.array([(.065, -.085, .0176), (.140, -.085, .0176), (.140, .09, .0176), (.065, .09, .0176)])); Y.mesh(M([tuple(v) for v in q], [(0, 1, 2, 3)], 'HEAD'), 'total', fix=False)
    Y.plate(box2(-.06, -.05, .06, .07, .01), .105, .118, 'PLASTIC:.03,.03,.032', .004, 'xz', move=lambda q: q + [-.05, 0, 0]); Y.tube([(-.05, .11, .01), (-.05, .22, .03), (-.05, .29, .00)], .022, 'PLASTIC:.03,.03,.032', 16); Y.plate(box2(-.07, .20, .07, .255, .006), .055, .080, 'PLASTIC:.03,.03,.032', .004, 'xy', move=lambda q: q + [-.05, 0, 0]); letters(Y, '£4.60', (.05, .228, .080), (1, 0, 0), (0, 1, 0), .030, FB, 'TAIL', .0008, .0002)
    Y.plate(box2(.10, -.08, .20, .09, .008), .105, .215, 'PLASTIC:.05,.05,.052', .008, 'xz', seg=3, name='printer'); P = np.array([[(x, .216 + .055 * math.sin(t * 2.0), .01 - .060 * t + .0 * x) for x in (.118, .182)] for t in np.linspace(0, 1.25, 12)]); Y.mesh(top(P, 'PAINT:.68,.67,.64') + top(P, 'PAINT:.68,.67,.64').flip(), 'receipt', fix=False, sharp=180)
    Y.tube([(.30, .0, .12), (.30, .11, .12)], .012, 'DARK', 14); Y.turn([(0, 0), (0, .045), (.008, .045), (.012, .012), (.012, 0)], (.30, 0, .12), (0, 1, 0), 'DARK', 28); b = math.radians(40); n = V(0, math.cos(b), math.sin(b)); up = V(0, math.sin(b), -math.cos(b)); B2 = np.array([V(1, 0, 0), up, n]).T; at2 = lambda q: q @ B2.T + V(.30, .135, .12); Y.plate(box2(-.037, -.085, .037, .085, .010), -.014, .012, 'PLASTIC:.06,.06,.063', .006, 'xy', seg=3, name='card machine', move=at2); Y.plate(box2(-.029, .022, .029, .070, .003), .0116, .0130, 'SCREEN', .0003, 'xy', move=at2); m = M()
    for i in range(3):
        for j in range(4): m = m + bit(.014, .010, .003, .0012, ('PLASTIC:.35,.35,.35', 'PLASTIC:.35,.35,.35', 'PLASTIC:.35,.35,.35', ('PAINT:.35,.02,.02', 'PAINT:.60,.42,.03', 'PAINT:.03,.28,.06')[i])[3 - j]).at((-.019 + .019 * i, -.062 + .0195 * j, .013))
    m.v = at2(np.array(m.v)); Y.mesh(m, 'pad', fix=False)
def tobacco(Y):
    """the cupboard behind the till, doors shut as the law has it, and a shelf of lighters nobody's tidied"""
    L, h = .95, 1.05; Y.box((-L, 0, -.20), (L, h, -.18), LAM, .002); [Y.box((x - .009, 0, -.18), (x + .009, h, .0), LAM, .002) for x in (-L + .009, 0, L - .009)]; [Y.box((-L, y, -.18), (L, y + .018, .0), LAM, .002) for y in (0, h - .018)]; m = 0
    for i in range(4):
        x0 = -L + .02 + i * (2 * L - .04) / 4; w = (2 * L - .04) / 4; z = .012 if i % 2 else .028; Y.plate(box2(x0 - (.01 if i else 0), .03, x0 + w + .01, h - .03, .004), z - .006, z + .006, 'PAINT:.17,.175,.18', .002, 'xy', name='door'); Y.box((x0 + (w - .05 if i % 2 == 0 else .03), .45, z + .006), (x0 + (w - .03 if i % 2 == 0 else .05), .60, z + .016), 'METAL:.45,.45,.45', .004)
    Y.plate(box2(-L, h, L, h + .16, .004), -.02, .03, 'PAINT:.17,.175,.18', .004, 'xy'); letters(Y, 'It’s illegal to sell tobacco to anyone under 18', (0, h + .08, .03), (1, 0, 0), (0, 1, 0), .060, FM, CREAM, .0015, .0003)
def racking(Y):
    """stockroom racking: orange beams hooked into blue posts, chipboard decks, all of it knocked about"""
    L, D, h = .90, .225, 1.98; blue, org = 'PAINT:.03,.09,.25', 'PAINT:.50,.13,.01'
    for x in (-L, L):
        for z in (-D, D): Y.plate([(-.022, -.022), (.022, -.022), (.022, -.018), (-.018, -.018), (-.018, .022), (-.022, .022)], 0, h, blue, .0008, 'xz', name='post', move=lambda q, x=x, z=z: q * [-1 if x > 0 else 1, 1, -1 if z > 0 else 1] + [x, 0, z]) if False else Y.box((x - .020, 0, z - .020), (x + .020, h, z + .020), blue, .003); Y.box((x - .028, -.0, z - .028), (x + .028, .012, z + .028), 'PLASTIC', .003)
        for a, b in ((.15, .75), (.75, 1.35), (1.35, 1.90)): Y.pin((x, a, -D), (x, b, D), .008, blue)
    for y in (.14, .72, 1.30, 1.86): [Y.plate([(-.0, -.032), (.014, -.032), (.014, .030), (.0, .030)], -L + .018, L - .018, org, .003, 'zy', name='beam', move=lambda q, y=y, s=s: q * [1, 1, s] + [0, y, s * (D + .004)]) for s in (1, -1)]; Y.box((-L + .02, y - .004, -D + .0), (L - .02, y + .012, D), 'PLY:.34,.24,.13', .002)
def rollcage(Y):
    """a delivery cage on four castors, one side off"""
    w, d, h = .36, .40, 1.66; gal = 'GALV'; Y.plate(box2(-w, -d, w, d, .02), .17, .20, gal, .004, 'xz'); m = M()
    for s in (1, -1):
        for z in (-d + .02, d - .02): Y.pin((s * w, .17, z), (s * w, h, z), .014, gal)
        Y.pin((s * w, h, -d + .02), (s * w, h, d - .02), .014, gal)
        for y in np.arange(.32, h - .05, .19): Y.pin((s * w, y, -d + .02), (s * w, y, d - .02), .004, gal)
        for z in np.linspace(-d + .09, d - .09, 6): Y.pin((s * w, .2, z), (s * w, h, z), .004, gal)
    for y in np.arange(.32, h, .22): Y.pin((-w, y, -d + .02), (w, y, -d + .02), .005, gal)
    for x in (-w + .07, w - .07):
        for z in (-d + .09, d - .09): Y.turn([(-.016, 0), (-.018, .054), (-.010, .062), (.010, .062), (.018, .054), (.016, 0)], (x, .062, z), (1, 0, 0), 'RUBBER', 24); [Y.box((x + s * .024 - .002, .05, z - .022), (x + s * .024 + .002, .17, z + .022), gal, .001) for s in (1, -1)]; Y.pin((x - .03, .062, z), (x + .03, .062, z), .007, 'METAL:.3,.3,.3')
def baskets(Y):
    """wire-handled plastic baskets in a stack, the top one never quite square"""
    for k in range(6):
        y = .03 + .042 * k; a = rg.uniform(-2, 2) * (k > 2) * (2.5 if k == 5 else 1); Rk = rot(1, a); red = 'PLASTIC:.32,.016,.018'; pr = lambda yy: (.155 + .030 * yy / .21, .115 + .025 * yy / .21); m = M(); rings = []
        for yy in (0, .07, .14, .205, .215): w, d = pr(yy); w += .012 * (yy > .2); d += .012 * (yy > .2); rings.append([(px, yy, pz) for px, pz in box2(-w, -d, w, d, .03)])
        b = loft(rings, red, caps=False); i_ = loft([[(px * .975, yy + .002, pz * .97) for px, yy, pz in r] for r in rings], red, caps=False).flip(); Y.mesh((b + i_).at((0, y, 0), Rk), 'basket', sharp=35, fix=False); w, d = pr(0); Y.mesh(top(np.array([[(x, .004, z) for x in np.linspace(-w, w, 3)] for z in np.linspace(-d, d, 3)]), red).at((0, y, 0), Rk), 'basket foot', fix=False)
        if k == 5: [Y.mesh(tubeq([tuple(Rk @ V(*q) + V(0, y, 0)) for q in smoothline([(-.19, .205, s * .01), (-.17, .24, s * .07), (0, .245, s * .115), (.17, .24, s * .07), (.19, .205, s * .01)], 18)], .0035, 8, 'METAL:.55,.55,.55'), 'handle') for s in (1, -1)]
MAKES = {'fit.gondola': gondola, 'fit.gondola_end': gondola_end, 'fit.wallbay': wallbay, 'fit.drinks': drinks, 'fit.multideck': multideck, 'fit.icecream': icecream, 'fit.counter': counter, 'fit.counter_plain': lambda Y: counter(Y, .95, False), 'fit.counter_small': lambda Y: counter(Y, .56), 'fit.counter_small_plain': lambda Y: counter(Y, .56, False), 'fit.till': till, 'fit.tobacco': tobacco, 'fit.racking': racking, 'fit.rollcage': rollcage, 'fit.baskets': baskets}
