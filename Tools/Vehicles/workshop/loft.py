"""What's up a loft and down a basement (1 January 2027, stage 6): cistern in its jacket, wool between the joists, the hatch and its ladder, Christmas, a trunk, old pictures, an old back boiler. Same rules as home.py."""
from trade import *
from trade2 import S_, TILE, DK, DKV, GOLD, SILV, glass_
from counters import CARD
from home import soft
from machines import GRY, knobs
PINE, PINEV = WOODS['pine'] [:2] if 'pine' in WOODS else WOODS['oak'][:2]; COP = 'METAL:.48,.22,.11'; WOOL = ('CARPET:.52,.40,.16', 'CARPET:.50,.37,.15', 'CARPET:.46,.35,.16'); BOX_ = 'PADDING:.36,.24,.13'; TAPE = 'GLOSS:.40,.28,.15'; BLKP = 'POLY:.022,.023,.024'
def tank(Y):
    """the cold water cistern, in the jacket somebody cut out of an old quilt"""
    [Y.box((x - .04, 0, -.42), (x + .04, .10, .42), PINEV, .004) for x in (-.36, 0, .36)]; Y.box((-.50, .10, -.40), (.50, .118, .40), 'POLY:.34,.25,.15', .003)
    Y.mesh(loft([[(a * w, y, b * d) for a, b in ((-1, -.86), (-.9, -1), (.9, -1), (1, -.86), (1, .86), (.9, 1), (-.9, 1), (-1, .86))] for y, w, d in ((.12, .40, .29), (.14, .415, .305), (.56, .445, .335), (.565, .47, .36), (.60, .47, .36), (.605, .455, .345))], BLKP).out(), 'tank', bev=.006)
    Y.mesh(loft([[(a * w, y, b * d) for a, b in ((-1, -.9), (-.93, -1), (.93, -1), (1, -.9), (1, .9), (.93, 1), (-.93, 1), (-1, .9))] for y, w, d in ((.605, .475, .365), (.63, .475, .365), (.640, .44, .33))], BLKP).out(), 'lid', bev=.005); Y.mesh(soft(.70, .09, .50, .04, 'CARPET:.24,.25,.34', 9, (.01, .03, .01), .01, lump=.006).at((-.03, .675, .0), rot(1, 4)), 'quilt', fix=False)
    Y.mesh(curve([(.44, .50, .10), (.56, .50, .10), (.60, .46, .10), (.60, .03, .10), (.60, .0, .16), (.60, -.0, .9)], .011, COP, 9, 20) + curve([(-.44, .17, .05), (-.54, .17, .05), (-.57, .14, .05), (-.57, .03, .05), (-.57, .02, .9)], .014, COP, 9, 20) + curve([(.44, .44, -.12), (.54, .44, -.12), (.57, .40, -.12), (.57, .03, -.30)], .016, 'POLY:.50,.49,.45', 9, 16), 'pipes')
    Y.mesh(rod((-.57, .08, .05), (-.57, .135, .05), .019, 'METAL:.44,.33,.12', 10) + rod((-.57, .11, .05), (-.53, .11, .05), .006, 'METAL:.44,.33,.12', 8) + lathe([(0, .0), (.0, .024), (.008, .026), (.012, .0)], 12, 0, 'PAINT:.42,.03,.02').at((-.530, .11, .05)) + sum((ring((x, .12 + .11 * i, z), .018, .004, 'POLY:.03,.03,.03', 1, 14, 6) for i, (x, z) in enumerate(((.60, .10), (.60, .10), (.60, .10)))), M()), 'valve')
def wool(Y):
    """a metre of it, between two joists, never quite filling the gap"""
    nx, nz = 12, 26; X = np.linspace(-.185, .185, nx + 1); Z = np.linspace(-.5, .5, nz + 1); q = rg.normal(size=(nz + 1, nx + 1)); from scipy.ndimage import gaussian_filter as gf; a = gf(q, (2.2, 1.4), mode=('wrap', 'nearest')) * .055 + gf(q, .7, mode=('wrap', 'nearest')) * .016
    P = np.zeros((nz + 1, nx + 1, 3)); P[..., 0] = X[None, :]; P[..., 2] = Z[:, None]; P[..., 1] = .085 + a - .030 * np.abs(X[None, :] / .185) ** 6; P[0, :, 1] = P[-1, :, 1]; Y.mesh(sheet(P[:, ::-1], WOOL[0]), 'wool', fix=False, sharp=180)
    m = M()
    for i in range(40): x, z = rg.uniform(-.17, .17), rg.uniform(-.47, .47); y = .088; c = rg.normal(size=3) * .03; m = m + curve([(x, y, z), (x + c[0], y + .012, z + c[1]), (x + c[2], y + .004, z + c[0] + .02)], .0007, WOOL[i % 3], 4, 5)
    Y.mesh(m, 'wisps', fix=False)
def woolroll(Y):
    """two rolls left over from when the council did it"""
    def roll(r, l): a = np.linspace(.6, 15.5, 120); k = a / a[-1]; out = [(r * q * math.cos(t), r * q * math.sin(t)) for q, t in zip(k, a)]; return sum((ring((0, 0, 0), r * q, .012, 'CARPET:.40,.30,.13', 0, 40, 6).at((s * l / 2, 0, 0)) for q in np.linspace(.18, .92, 7) for s in (1, -1)), M()) + lathe([(-l / 2, 0), (-l / 2, r * .97), (-l / 2 + .015, r), (l / 2 - .015, r), (l / 2, r * .97), (l / 2, 0)], 44, 0, WOOL[1]) + sum((lathe([(x - .035, r + .002), (x + .035, r + .002)], 44, 0, 'GLOSS:.46,.46,.44') for x in (-l * .26, l * .26)), M())
    Y.mesh(roll(.23, 1.10).at((0, .23, 0), rot(1, 5)), 'roll', fix=False); Y.mesh(roll(.20, 1.10).at((.10, .20, .46), rot(1, -4)), 'roll', fix=False)
def hatch(Y):
    """from up there: the hole, its lining, the trapdoor hung down open and the top of the ladder. The hole runs along x, the ladder's head at +x"""
    A, B = .38, .30; [Y.box((-A - .03, -.16, s * B - (.0 if s > 0 else .022)), (A + .03, .012, s * B + (.022 if s > 0 else 0)), PINE, .003) for s in (1, -1)]; [Y.box((s * A - (.0 if s > 0 else .022), -.16, -B), (s * A + (.022 if s > 0 else 0), .012, B), PINE, .003) for s in (1, -1)]
    Y.mesh(bit(.76, .018, .58, .003, 'GLOSS:.56,.54,.48').at((-.37, -.50, 0), rot(2, 84)), 'door'); AL = 'METAL:.46,.47,.48'
    up = V(.34, .62, 0); dn = V(-.52, -2.30, 0); d = up - dn
    for s in (1, -1): Y.mesh(tubeq([tuple(dn + V(0, 0, s * .19)), tuple(up + V(0, 0, s * .19))], .018, 8, AL, up=(0, 0, 1)) + tubeq([tuple(up + V(0, 0, s * .19)), tuple(up + V(.05, .02, s * .19))], .019, 8, 'POLY:.03,.03,.03', up=(0, 0, 1)), 'stile')
    Y.mesh(sum((rod(tuple(dn + d * k + V(0, 0, -.19)), tuple(dn + d * k + V(0, 0, .19)), .014, AL, 9) for k in np.linspace(.06, .97, 11)), M()) + sum((bit(.05, .004, .36, .001, 'METAL:.36,.37,.38').at(tuple(dn + d * k + V(0, .014, 0))) for k in np.linspace(.06, .97, 11)), M()), 'rungs')
    Y.mesh(bit(.05, .05, .44, .004, 'METAL:.30,.31,.31').at((.345, .02, 0)) + sum((rod((.345, .02, s * .215), (.16, -.12, s * .28), .007, 'METAL:.30,.31,.31', 8) for s in (1, -1)), M()), 'bracket'); Y.box((.10, .0, -.50), (.16, .9, -.44), PINE, .004); Y.mesh(rod((.13, .86, -.47), (.13, .86, -.30), .012, 'METAL:.20,.20,.20', 8), 'grab')
def hatchshut(Y):
    """from the landing: painted in with the ceiling, and a ring you can never find the pole for"""
    W_ = 'GLOSS:.62,.60,.54'; [Y.box((-.44, -.018, s * .33 - .03), (.44, 0, s * .33 + .03), W_, .005) for s in (1, -1)]; [Y.box((s * .41 - .03, -.018, -.298), (s * .41 + .03, 0, .298), W_, .005) for s in (1, -1)]; Y.box((-.375, -.008, -.295), (.375, 0, .295), W_, .002); Y.mesh(door_(.60, .46, 'shaker', W_).at((0, -.008, -.23), rot(0, 90)), 'panel')
    Y.mesh(lathe([(0, .016), (.003, .016), (.005, .006), (.02, .005)], 14, 1, SILV).at((.27, -.030, 0)) + ring((.27, -.045, 0), .014, .0026, SILV, 2, 18, 7) + rod((.27, -.055, 0), (.275, -.42, .0), .0022, 'CARPET:.45,.42,.35', 6) + lathe([(0, .0), (.0, .006), (.012, .012), (.030, .010), (.040, .003)], 12, 1, 'PAINT:.28,.14,.06').at((.275, -.46, 0)), 'ring'); Y.mesh(sum((bit(.05, .004, .028, .001, SILV).at((-.395, -.012, z)) for z in (-.18, .18)), M()), 'hinges')
def xmas(Y):
    """down in December, up in March"""
    def box(w, h, d): m = sum((bit(w, h, .005, .001, BOX_).at((0, h / 2, s * d / 2)) + bit(.005, h, d, .001, BOX_).at((s * w / 2, h / 2, 0)) for s in (1, -1)), M()) + bit(w, .005, d, .001, BOX_).at((0, .003, 0)); return m
    def flap(w, d, at, ax, a): return bit(w, .004, d, .001, BOX_).at((0, 0, d / 2) if ax == 0 else (0, 0, 0), rot(0, a) if ax == 0 else None).at(at)
    Y.mesh(box(.56, .34, .40), 'box'); Y.mesh(bit(.56, .004, .18, .001, BOX_).at((0, .30, .275), rot(0, 62)) + bit(.56, .004, .18, .001, BOX_).at((0, .29, -.27), rot(0, -70)), 'flaps'); letters(Y, 'XMAS', (-.02, .12, .205), (1, 0, 0), (0, 1, 0), .11, FM, 'PADDING:.02,.02,.02', .0006, 0, res=2); letters(Y, 'DO NOT SIT ON', (0, .06, .205), (1, 0, 0), (0, 1, 0), .032, FM, 'PADDING:.02,.02,.02', .0005, 0, res=2)
    m = M()
    for k, c in enumerate(('GLOSS:.42,.03,.03', 'METAL:.50,.36,.10', 'GLOSS:.04,.20,.08')):
        t = np.linspace(0, 1, 90); q = [(-.20 + .40 * a + .02 * math.sin(a * 40 + k), .31 + .05 * math.sin(a * 9 + k * 2) + .02 * k, .12 * math.sin(a * 13 + k * 1.7)) for a in t]
        for i in range(0, 89): p = V(*q[i]); m = m + sum((bit(.040, .0006, .004, .0001, c).at((0, 0, 0), rot(2, 30 * j)).at(tuple(p), rot(1, 40 * i + 120 * j)) for j in range(2)), M())
    Y.mesh(m, 'tinsel', fix=False); Y.mesh(sum((lathe([(r * math.cos(a), r * math.sin(a)) for a in np.linspace(math.pi, 0, 13)], 20, 1, c).at((x, .33, z)) + lathe([(0, .007), (.010, .007), (.012, 0)], 10, 1, GOLD).at((x, .33 + r, z)) for x, z, r, c in ((-.18, .10, .040, 'GLOSS:.40,.02,.03'), (.02, .13, .036, 'METAL:.55,.42,.14'), (.19, .06, .042, 'GLOSS:.03,.12,.34'), (.12, -.10, .038, 'GLOSS:.40,.02,.03'))), M()), 'baubles', fix=False)
    # the tree, in the box it came in, which it no longer fits
    Y.mesh(bit(1.15, .20, .24, .004, 'PADDING:.10,.22,.13').at((.12, .10, -.42), rot(1, 3)), 'tree box'); letters(Y, 'NORDIC SPRUICE 6FT', (.12, .08, -.296), (1, 0, .0), (0, 1, 0), .050, FB, 'PADDING:.55,.53,.46', .0005, 0, res=2); m = M()
    for i in range(70): a = rg.uniform(0, 6.28); r = rg.uniform(.02, .085); x0 = .69; m = m + rod((x0, .10 + r * math.cos(a), -.45 + r * math.sin(a)), (x0 + rg.uniform(.06, .20), .10 + 1.5 * r * math.cos(a), -.45 + 1.5 * r * math.sin(a)), .0022, 'POLY:.03,.13,.045', 5)
    Y.mesh(m, 'tree', fix=False)
def trunk(Y):
    """your granda's, and it's locked"""
    C_ = 'PADDING:.055,.075,.05'; w, d, h = .92, .50, .34; Y.box((-w / 2, 0, -d / 2), (w / 2, h, d / 2), C_, .010, 2); Y.mesh(loft([[(x, h + .006 + y, z) for z, y in ((-d / 2, 0), (d / 2, 0), (d / 2, .09), (d / 4, .135), (0, .150), (-d / 4, .135), (-d / 2, .09))] for x in (-w / 2, w / 2)], C_).out(), 'lid', bev=.008)
    for x in (-w * .36, 0, w * .36): Y.box((x - .028, .0, d / 2), (x + .028, h, d / 2 + .010), PINEV, .003); Y.box((x - .028, h + .012, d / 2 - .012), (x + .028, h + .086, d / 2 + .010), PINEV, .003)
    BR = 'METAL:.34,.25,.10'; Y.mesh(sum((bit(.06, .06, .06, .006, BR).at((a * (w / 2 - .024), y, b * (d / 2 - .024))) for a in (1, -1) for b in (1, -1) for y in (.030, h - .030)), M()) + bit(.085, .10, .012, .003, BR).at((0, h - .02, d / 2 + .016)) + lathe([(0, .012), (.006, .012), (.008, .007)], 14, 2, BR).at((0, h - .03, d / 2 + .020)) + sum((bit(.035, .07, .014, .003, BR).at((x, h, d / 2 + .010)) for x in (-.20, .20)), M()), 'brass')
    [Y.mesh(curve([(s * (w / 2 + .004), .20, -.07), (s * (w / 2 + .045), .17, -.05), (s * (w / 2 + .050), .165, 0), (s * (w / 2 + .045), .17, .05), (s * (w / 2 + .004), .20, .07)], .011, 'PADDING:.10,.05,.025', 8, 14), 'handle') for s in (1, -1)]
def scene(w, h, i):
    """somebody's Sunday painting: sky, hills, water, and a boat, a tree or a cottage"""
    sky, far, near, low = (('.30,.36,.40', '.15,.20,.22', '.10,.15,.07', '.16,.21,.24'), ('.44,.32,.18', '.24,.15,.10', '.13,.10,.05', '.20,.13,.07'), ('.34,.42,.50', '.20,.25,.33', '.14,.20,.10', '.10,.17,.28'))[i]; n = 22; m = bit(w, h, .004, .0005, 'PADDING:' + sky)
    for k, (c, y, a, f) in enumerate(((far, .58, .07, 5), (near, .42, .05, 8), (low, .25, .008, 20))):
        X = np.linspace(-w / 2, w / 2, n); top = [-h / 2 + h * (y + a * math.sin(f * x / w + i * 2 + k) + a * .5 * math.sin(2.7 * f * x / w + i)) for x in X]; z = .0024 + .0006 * k; m = m + sheet(np.array([[(x, -h / 2, z) for x in X], [(x, q, z) for x, q in zip(X, top)]]), 'PADDING:' + c)
    z = .0046; B_ = 'PADDING:.05,.045,.04'; P = lambda x, y: (x * w, -h / 2 + y * h, z)
    if i == 1: m = m + sum((bit(.012 * w, .24 * h, .0008, .0002, B_).at(P(.2, .46)), lathe([(0, .11 * w), (.0008, 0)], 18, 2, 'PADDING:.10,.11,.045').at(P(.2, .66)), lathe([(0, .08 * w), (.0008, 0)], 18, 2, 'PADDING:.13,.13,.05').at(P(.27, .60))), M())
    else: m = m + bit(.16 * w, .035 * h, .0008, .0002, B_).at(P(-.12 + .2 * (i == 2), .24)) + bit(.008 * w, .22 * h, .0008, .0002, B_).at(P(-.12 + .2 * (i == 2), .36)) + bit(.07 * w, .15 * h, .0008, .0002, 'PADDING:.50,.46,.38').at(P(-.075 + .2 * (i == 2), .37))
    return m
def frames(Y):
    """pictures nobody would hang and nobody would throw out"""
    for i, (w, h, c, f) in enumerate(((.78, .58, 'PADDING:.10,.16,.14', DKV), (.58, .74, 'PADDING:.28,.20,.12', 'METAL:.42,.31,.10'), (.50, .40, 'PADDING:.12,.15,.24', PINEV))):
        m = sum((bit(w, .05, .022, .004, f).at((0, s * (h / 2 - .025), 0)) + bit(.05, h - .102, .020, .004, f).at((s * (w / 2 - .025), 0, 0)) for s in (1, -1)), M()) + bit(w - .08, h - .08, .004, .0005, 'PADDING:.50,.47,.38').at((0, 0, -.003)) + scene(w - .20, h - .20, i)
        Y.mesh(m.at((0, h / 2, 0), rot(0, -12 - 2 * i)).at((-.12 + .13 * i, .0, -.06 + .055 * i)), 'picture', fix=False)
def boiler(Y):
    """the old floor-standing boiler, condemned in 1998 and still going"""
    W_ = 'PAINT:.50,.49,.44'; Y.box((-.27, .05, -.27), (.27, .90, .24), W_, .010, 2); Y.box((-.25, 0, -.25), (.25, .05, .21), 'PAINT:.03,.03,.03', .004); Y.box((-.28, .90, -.28), (.28, .925, .25), W_, .006); Y.box((-.255, .10, .24), (.255, .62, .252), W_, .005); Y.box((-.255, .64, .24), (.255, .86, .252), 'PAINT:.16,.17,.17', .004)
    Y.mesh(sum((bit(.36, .006, .004, .001, 'PAINT:.02,.02,.02').at((0, .14 + .016 * i, .254)) for i in range(6)), M()) + lathe([(0, .034), (.012, .032), (.020, .026), (.022, 0)], 22, 2, 'POLY:.04,.04,.04').at((-.15, .75, .252)) + lathe([(0, .042), (.010, .042), (.012, .036), (.006, 0)], 26, 2, SILV).at((.06, .75, .252)) + lathe([(.006, .035), (.0065, 0)], 26, 2, CARD).at((.06, .75, .252)) + bit(.004, .030, .002, .0003, 'PADDING:.35,.03,.02').at((.066, .76, .260), rot(2, -38)) + bit(.03, .014, .008, .002, 'GLOSS:.45,.13,.02').at((.18, .75, .254)), 'front')
    letters(Y, 'GLOWARM', (0, .665, .252), (1, 0, 0), (0, 1, 0), .030, FB, SILV, .001, 0, res=2); Y.mesh(lathe([(.925, .075), (.96, .075), (.97, .065), (2.10, .065)], 22, 1, 'CAST:.16,.16,.155').at((-.05, 0, -.10)) + sum((lathe([(y, .078), (y + .05, .078)], 22, 1, 'CAST:.14,.14,.135').at((-.05, 0, -.10)) for y in (1.45, 1.95)), M()), 'flue')
    Y.mesh(curve([(.18, .925, -.18), (.18, 1.6, -.18), (.18, 1.66, -.18), (.24, 1.70, -.20), (.9, 1.70, -.22)], .011, COP, 9, 24) + curve([(.10, .925, -.20), (.10, 1.78, -.20), (.14, 1.84, -.21), (.9, 1.84, -.22)], .011, COP, 9, 24) + lathe([(-.05, .0), (-.05, .035), (-.02, .050), (.05, .050), (.07, .030), (.07, 0)], 18, 2, 'PAINT:.42,.04,.03').at((.18, 1.25, -.16)) + lathe([(-.03, .022), (.03, .022)], 12, 1, 'METAL:.44,.33,.12').at((.18, 1.18, -.18)) + lathe([(-.03, .022), (.03, .022)], 12, 1, 'METAL:.44,.33,.12').at((.18, 1.32, -.18)), 'pipes')
MAKES = {'home.loft_tank': tank, 'home.loft_wool': wool, 'home.loft_woolroll': woolroll, 'home.loft_hatch': hatch, 'home.loft_hatchshut': hatchshut, 'home.loft_xmas': xmas, 'home.loft_trunk': trunk, 'home.loft_frames': frames, 'home.old_boiler': boiler}
