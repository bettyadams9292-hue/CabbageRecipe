"""Homes the town was short of (Docs/directives/residential-diversity-2026-12-31.txt), made by houses.house like the rest, so each has its doors, rooms, weather and ways of being done up.
  new.*   what the big builders put up on the edge of every North East town now: small detached, a three-storey pair, a four-bed with the garage let in
  fine.*  where there's money: a double-fronted house of the nineties with a portico and a double garage, a thirties one with tall chimneys and a sweep of tile, one in render, cedar and glass
  vill.*  the country side: a low stone cottage with dormers under pantiles, a farmhouse, a barn made into a house
Seen for it: new estates at Great Park and Killingworth; Darras Hall, Gosforth and Tynemouth; villages and steadings of south Northumberland."""
import houses, math
from kit import *
from houses import *
from rebuild import pipe, stack, LEAD, WHITE
FRAMES = (.10, .105, .11)
def column(k, x, z, h, r=.13): k.ink(STONE, (.92, .90, .84), 2); k.lathe((x, 0, z), [(r * 1.5, -.3), (r * 1.5, .16), (r * 1.25, .20), (r * 1.05, .28), (r, .34), (r * .88, h - .26), (r * 1.1, h - .22), (r * 1.1, h - .17), (r * 1.4, h - .08), (r * 1.4, h)], 18)
def portico(k, P, e, x0=-1.35, x1=1.35, out=1.25, h=2.95):
    """Two columns, an entablature and a pediment: on everything with five bedrooms since 1988."""
    F = P['F']; z = F + out; [column(k, x, z - .2, h) for x in (x0 + .2, x1 - .2)]; k.ink(STONE, (.92, .90, .84), 1); k.box((x0, h, F), (x1, h + .30, z), .01); k.box((x0 - .07, h + .30, F), (x1 + .07, h + .38, z + .07), .015); m = (x0 + x1) / 2; r = .62; y = h + .38; k.poly([(x0, y, z - .04), (x1, y, z - .04), (m, y + r, z - .04)], (0, 0, 1)); w = (x1 - x0) / 2
    for s in (1, -1): k.ink(P['tile'], P.get('ttint', (1, 1, 1))); k.poly([(m + s * (w + .12), y - .02, z + .06), (m, y + r + .05, z + .06), (m, y + r + .05, F), (m + s * (w + .12), y - .02, F)], (s * r, w, 0), (0, 0, 1)); k.ink(STONE, (.92, .90, .84), 1); k.poly([(m + s * (w + .12), y - .02, z + .065), (m, y + r + .05, z + .065), (m, y + r - .08, z + .065), (m + s * (w - .05), y - .02, z + .065)], (0, 0, 1))
    k.ink(STONE, (.80, .78, .73), 1); k.box((x0 - .1, -.4, F), (x1 + .1, .14, z + .15), .015); k.box((x0 - .1, -.4, z + .15), (x1 + .1, .05, z + .45), .012)
def cedar(k, P, x0, x1, y0, y1, z, holes=()):
    """Boards on end, gone silver down the bottom."""
    k.ink(WOOD, (.56, .40, .27), 2); n = round((x1 - x0) / .13)
    for i in range(n):
        a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n; y = y0
        for h0, h1 in sorted((q[1], q[3]) for q in holes if q[0] < b and q[2] > a) + [(y1, y1)]:
            if h0 > y + .03: k.ink(WOOD, tuple(c * (1 + .14 * math.sin(i * 7.3)) for c in (.56, .40, .27)), 1); k.box((a + .004, y, z), (b - .004, h0, z + .028), .004, 'xXZyY')
            y = max(y, h1)
def garage2(k, P, e):
    """A double garage at the side, under a roof of its own that runs front to back."""
    X, F, D = P['X'], P['F'], .11; x0, x1 = X, X + 5.5; z1 = F + .9; z0 = F - 5.2; E = 2.55; R = 4.5; m = (x0 + x1) / 2; br = P['brick']; H = [(.42, .04, 2.66, 2.16), (2.90, .04, 5.14, 2.16)]
    k.ink(br, P.get('btint', (1, 1, 1))); k.wall((x0, 0, z1), (1, 0, 0), (0, 0, 1), 5.5, -.5, E, H, D, None, [(2.75, R)]); k.wall((x1, 0, z0), (0, 0, 1), (1, 0, 0), z1 - z0, -.5, E, [(2.4, 1.1, 3.4, 2.0)], D); k.wall((x1, 0, z0), (-1, 0, 0), (0, 0, -1), 5.5, -.5, E, [(1.0, .14, 1.9, 2.14)], D, None, [(2.75, R)]); k.wall((x0, 0, F), (0, 0, 1), (-1, 0, 0), z1 - F, -.5, E, (), 0)
    for a, _, b, t in H: dress(k, dict(P, F=z1), ('garage', x0 + a, .04, x0 + b, t, dict(tint=P.get('gtint', (.30, .32, .34)))), z1, 1, e)
    dress(k, dict(P, B=z0), ('bdoor', x1 - 1.9, .14, x1 - 1.0, 2.14), z0, -1, e); e.append(('r', z0 + 2.4, 1.1, z0 + 3.4, 2.0, x1 - D + .025, x1 - D + .025, 2, .7)); k.ink(br, P.get('btint', (1, 1, 1)))
    for s in (1, -1):
        ex = m + s * 2.95; ye = E - .2 * (R - E) / 2.75 + .06; k.ink(P['tile'], P.get('ttint', (1, 1, 1))); k.poly([(ex, ye, z0 - .15), (ex, ye, z1 + .2), (m, R + .06, z1 + .2), (m, R + .06, z0 - .15)], (s * (R - E), 2.75, 0), (0, 0, 1))
        for z, t in ((z1 + .2, 1), (z0 - .15, -1)): k.ink(WOOD, (.72, .70, .65), 1); k.poly([(ex, ye, z + t * .004), (m, R + .06, z + t * .004), (m, R - .14, z + t * .004), (ex, ye - .2, z + t * .004)], (0, 0, t))
        if s > 0: k.ink(METAL, (.05, .05, .055), 1); k.gutter((ex + .05, ye - .04, z0), (ex + .05, ye - .04, z1 + .15))
    k.ink(CLAY, P.get('ridge', (.5, .48, .46)), 1); k.tube([(m, R + .08, z0 - .15), (m, R + .08, z1 + .2)], .075, 6); k.rooms.append((x0, x1, z0, z1, .04, E))
def both(*fs): return lambda k, P, e: [f(k, P, e) for f in fs]
def quoin(k, P, e):
    from rebuild import quoins
    for sx in (1, -1):
        for z, sz in ((P['F'], 1), (P['B'], -1)): k.ink(STONE, P.get('dtint', (.9, .88, .82)), 1); quoins(k, sx * P['X'], z, sx, sz, .0, P['E'] - .35)
NOW = dict(modern=2, deep=.08, eaves=.18, pipes=PAINT, ptint=(.07, .07, .075), dress=STONE, dtint=(.84, .82, .76), stacks=[], soil=[])
PLANS = {
 # A three-bed on its own, about six metres wide, its gable to the street.
 'new.a': dict(NOW, size=(6.4, 8.9, 9.2), alone=True, X=2.95, F=3.9, B=-4.1, E=4.95, YR=8.25, brick=RED, rear=RED, tile=CONC, ttint=(.58, .58, .60), ridge=(.40, .40, .42), head='stone', sill='stone', split=2.75, band=True, upper=RED, gutterf=[(-2.95, -.15)],
   front=[('door', -2.15, .14, -1.18, 2.22, dict(canopy='flat', head='none')), ('case', -2.25, 3.3, -1.25, 4.5, dict(n=2))],
   back=[('pic', -2.3, .14, -.3, 2.2, dict(n=3)), ('case', .8, 1.05, 2.0, 2.2, dict(n=2)), ('case', -2.1, 3.3, -.9, 4.5, dict(n=2)), ('wc', .9, 3.5, 1.5, 4.5)], downf=[-2.8], downb=[2.8], flue=[(.4, 1.9)], more=lambda k, P, e: wing(k, P, e, -.15, 2.95, .55, [('case', .55, .78, 2.25, 2.30, dict(n=3)), ('case', .65, 3.3, 2.15, 4.55, dict(n=2))], None, None, 1.75), **{'side+': [('wc', -1.5, 3.5, -1.0, 4.4)], 'side-': [('wc', .6, 1.3, 1.1, 2.1)]}),
 # A pair of three storeys: the top one in the roof.
 'new.b': dict(NOW, size=(10.2, 10.6, 9.0), X=4.85, F=3.85, B=-3.85, E=5.35, YR=9.15, brick=BUFF, rear=BUFF, upper=RED, urear=BUFF, split=2.80, band=True, tile=SLATE, ttint=(.85, .86, .88), head='soldier', archmat=RED, uhead='stone', sill='stone',
   front=mirror(('door', 3.35, .14, 4.32, 2.22, dict(canopy='gable', head='none', posts=False, out=.75)), ('case', .75, .80, 2.35, 2.28, dict(n=3)), ('case', .70, 3.25, 1.75, 4.72, dict(n=2)), ('case', 2.95, 3.25, 4.0, 4.72, dict(n=2))),
   back=mirror(('pic', .6, .14, 2.5, 2.2, dict(n=3)), ('bdoor', 3.5, .14, 4.35, 2.2), ('case', .8, 3.3, 2.0, 4.6, dict(n=2)), ('wc', 3.2, 3.5, 3.85, 4.55)), dormers=[(s * 2.35 - .62, s * 2.35 + .62, 5.95, 7.05, 2.85, (s * 2.35 - .42, 6.08, s * 2.35 + .42, 6.95)) for s in (1, -1)], downf=[4.7, -4.7], downb=[4.7, -4.7], flue=[(2.95, 1.9), (-2.95, 1.9)], **{'side+': [('wc', -.3, 3.4, .3, 4.4)], 'side-': [('wc', -.3, 3.4, .3, 4.4)]}),
 # Four beds, the garage let into the front, a rendered gable over the sitting room.
 'new.c': dict(NOW, size=(9.0, 8.9, 9.6), alone=True, X=4.2, F=3.5, B=-4.6, E=4.95, YR=8.45, brick=BUFF, rear=BUFF, btint=(.96, .93, .90), tile=CONC, ttint=(.50, .50, .53), ridge=(.40, .40, .42), head='stone', sill='stone', utint=(.90, .88, .82), gutterf=[(-.35, 4.2)],
   front=[('garage', 1.35, .04, 3.75, 2.16, dict(tint=(.26, .28, .30))), ('door', .05, .14, 1.02, 2.22, dict(canopy='flat', head='none')), ('case', .25, 3.3, 1.05, 4.5), ('case', 2.0, 3.3, 3.4, 4.5, dict(n=2))],
   back=[('pic', -3.5, .14, -.9, 2.2, dict(n=4)), ('case', .4, 1.05, 1.6, 2.2, dict(n=2)), ('bdoor', 2.5, .14, 3.35, 2.2), ('case', -3.3, 3.3, -2.1, 4.5, dict(n=2)), ('wc', -.9, 3.5, -.2, 4.5), ('case', 1.9, 3.3, 3.2, 4.5, dict(n=2))], downf=[4.05], downb=[-4.05], flue=[(1.95, 1.9)], more=lambda k, P, e: wing(k, P, e, -4.2, -.35, .75, [('case', -3.3, .70, -1.25, 2.30, dict(n=3)), ('case', -3.1, 3.25, -1.45, 4.55, dict(n=3, head='none'))], 2.72, RENDER, 2.05), **{'side+': [('wc', -1.0, 3.5, -.4, 4.4)]}),
 # Five bedrooms, a portico, and the garage nearly as big as the house.
 'fine.a': dict(NOW, size=(18.3, 9.6, 12.6), alone=True, X=6.1, F=4.3, B=-4.6, E=5.35, YR=9.05, hip=2.4, brick=BUFF, rear=BUFF, btint=(.97, .93, .88), tile=SLATE, ttint=(.92, .92, .95), head='key', uhead='key', sill='stone', dtint=(.92, .89, .82), eaves=.34, split=2.95, band=True, upper=BUFF, gtint=(.62, .61, .56),
   front=mirror(('sash', 2.25, .62, 3.45, 2.40), ('sash', 4.15, .62, 5.35, 2.40), ('sash', 2.25, 3.45, 3.35, 5.0), ('sash', 4.15, 3.45, 5.25, 5.0)) + [('door', -.58, .14, .58, 2.62, dict(head='none')), ('pic', -.75, 3.45, .75, 5.0, dict(n=2))],
   back=[('pic', -5.2, .14, -2.4, 2.35, dict(n=4)), ('pic', -1.6, .14, .6, 2.35, dict(n=3)), ('bdoor', 1.6, .14, 2.5, 2.3), ('case', 3.2, 1.05, 5.0, 2.35, dict(n=3))] + mirror(('case', 3.4, 3.5, 5.0, 4.95, dict(n=2)), ('wc', .8, 3.8, 1.5, 4.9)), stacks=[(-4.6, -.15, .52, .42, .95, 3)], downf=[5.95, -5.95], downb=[5.95, -5.95], flue=[(2.9, 1.9)], more=both(portico, garage2, quoin), **{'side-': [('sash', -2.0, .62, -1.0, 2.4), ('sash', 1.4, .62, 2.4, 2.4), ('sash', -.4, 3.45, .5, 5.0)]}),
 # Nineteen-thirty: brick to the sill and roughcast over, a big gable swept down over the porch, chimneys you can see from the road.
 'fine.b': dict(size=(13.2, 9.8, 10.6), alone=True, X=6.0, F=3.7, B=-4.7, E=5.05, YR=8.75, hip=2.6, brick=DARK, rear=DARK, upper=RENDER, urear=RENDER, split=1.0, tile=CLAY, ttint=(.86, .78, .74), head='none', uhead='none', sill='tile', modern=1, eaves=.42, dress=PAINT, dtint=(.13, .11, .10), utint=(.94, .91, .84), gutterf=[(-1.3, 6.0)],
   front=[('door', -.95, .30, .25, 2.42, dict(canopy='round')), ('case', .95, 3.35, 2.75, 4.65, dict(n=4)), ('case', 3.9, 3.35, 5.3, 4.65, dict(n=3)), ('bay', 1.1, 4.7, .75, [(.85, 2.45)], dict(cant=.55, n=5, wood=1, up=(2, .70), top=2.72, roof='hip', rise=.55, pier=.09))],
   back=[('pic', -5.0, .30, -2.6, 2.4, dict(n=4)), ('bdoor', -.6, .30, .3, 2.4), ('case', 1.3, 1.15, 2.9, 2.4, dict(n=3)), ('case', 3.9, 1.15, 5.3, 2.4, dict(n=3)), ('case', -4.8, 3.35, -2.9, 4.65, dict(n=4)), ('wc', -.6, 3.55, .1, 4.65), ('case', 2.0, 3.35, 3.9, 4.65, dict(n=4))], stacks=[(5.0, -.5, .44, .62, 1.75, 4), (-3.0, -1.2, .44, .62, 1.6, 4)], downf=[5.85], downb=[5.85, -5.85], soil=[(-1.1, [(-.25, 3.45, True)])], flue=[(.9, 1.95)],
   more=lambda k, P, e: wing(k, P, e, -6.0, -1.3, 1.5, [('case', -4.9, .95, -2.4, 2.45, dict(n=5)), ('case', -4.6, 3.3, -2.7, 4.65, dict(n=4))], 1.0, RENDER, 2.55), **{'side+': [('case', -2.9, 1.15, -1.9, 2.4), ('case', .6, 3.35, 1.6, 4.6)], 'side-': [('case', -2.5, 3.35, -1.5, 4.6)]}),
 # Built by somebody with a footballer's money: white render, cedar, slabs of glass, a flat roof.
 'fine.c': dict(size=(14.6, 7.4, 11.0), alone=True, X=6.9, F=4.0, B=-4.9, E=6.15, YR=6.15, flat=.42, plaincap=True, brick=RENDER, rear=RENDER, btint=(.97, .96, .93), tile=SLATE, head='none', uhead='none', sill='tile', modern=2, deep=.14, eaves=.05, dress=PAINT, dtint=(.13, .135, .14), frame=FRAMES, pipes=PAINT, ptint=(.10, .105, .11), stacks=[], soil=[], gutter=False,
   front=[('garage', -6.3, .04, -3.9, 2.25, dict(tint=(.13, .135, .14))), ('garage', -3.6, .04, -1.2, 2.25, dict(tint=(.13, .135, .14))), ('door', .1, .14, 1.25, 2.5, dict(head='none')), ('pic', 1.95, .25, 6.2, 2.6, dict(n=4)), ('pic', -5.7, 3.6, -2.2, 5.3, dict(n=3)), ('pic', .0, 3.3, 1.35, 5.6, dict(n=1)), ('pic', 2.5, 3.5, 6.2, 5.6, dict(n=3))],
   back=[('pic', -6.2, .14, -1.2, 2.6, dict(n=6)), ('pic', -.2, .14, 3.8, 2.6, dict(n=5)), ('bdoor', 4.8, .14, 5.75, 2.4), ('pic', -6.0, 3.4, -2.6, 5.5, dict(n=3)), ('wc', -.4, 4.2, .5, 5.2), ('pic', 2.0, 3.4, 5.6, 5.5, dict(n=3))], flue=[],
   more=lambda k, P, e: [cedar(k, P, -1.05, 1.9, .05, 6.10, 4.0, [(.04, 0, 1.31, 2.56), (-.06, 3.24, 1.41, 5.66)]), k.ink(PAINT, (.13, .135, .14), 1), k.box((-6.9, 2.72, 4.0), (1.95, 2.95, 5.35), .012), k.box((1.95, 5.85, 4.0), (6.9, 6.05, 4.95), .012), [k.box((x - .05, 0, 5.2), (x + .05, 2.72, 5.3), .006) for x in (-6.75, -3.75)], k.ink(METAL, (.7, .72, .74), 1), [k.tube([(x, 2.95, 5.28), (x, 3.95, 5.28)], .018, 6) for x in np.linspace(-6.8, 1.85, 8)], k.tube([(-6.8, 3.97, 5.28), (1.85, 3.97, 5.28)], .024, 8), k.ink(STONE, (.80, .79, .76), 1), k.box((-.3, -.4, 4.0), (1.95, .12, 5.5), .012)], **{'side+': [('pic', .6, .25, 3.2, 2.6)], 'side-': [('wc', -1.2, 4.0, -.2, 5.2)]}),
 # A cottage at the roadside, its bedrooms half in the roof.
 'vill.a': dict(size=(7.6, 6.6, 6.9), alone=True, X=3.65, F=2.75, B=-2.75, E=2.95, YR=5.75, brick=STONE, rear=STONE, btint=(.40, .36, .30), tile=CLAY, ttint=(.96, .82, .74), head='stone', dress=STONE, dtint=(.90, .84, .72), stackbrick=STONE, masonry=(.76, .69, .57), eaves=.14, verge=.06,
   front=[('door', -.50, .16, .46, 2.24, dict(canopy='gable', head='none', out=.7)), ('sash', -2.75, .85, -1.70, 2.15, dict(n=2)), ('sash', 1.70, .85, 2.75, 2.15, dict(n=2))],
   back=[('bdoor', -.45, .16, .45, 2.2), ('sash', 1.5, .95, 2.6, 2.15, dict(n=2)), ('wc', -2.2, 1.15, -1.55, 2.1)], dormers=[(s * 2.1 - .62, s * 2.1 + .62, 3.05, 4.05, 2.18, (s * 2.1 - .42, 3.18, s * 2.1 + .42, 3.96)) for s in (1, -1)], stacks=[(3.25, 0, .36, .44, .85, 2), (-3.25, 0, .36, .44, .85, 2)], downf=[3.5], downb=[3.5], soil=[(-2.6, [(-1.9, 1.05, False)])], flue=[(2.95, 1.8)]),
 # The farmhouse: square, plain and there before anything else was.
 'vill.b': dict(size=(11.4, 9.0, 8.6), alone=True, X=5.3, F=3.5, B=-3.5, E=5.35, YR=7.85, brick=STONE, rear=STONE, btint=(.40, .36, .30), tile=SLATE, ttint=(.96, .96, .96), head='stone', dress=STONE, dtint=(.90, .84, .72), stackbrick=STONE, masonry=(.72, .66, .55), eaves=.16, verge=.08,
   front=mirror(('sash', 2.55, .95, 3.65, 2.60), ('sash', 2.60, 3.55, 3.60, 5.0)) + [('door', -.55, .30, .55, 2.66, dict(head='hood')), ('sash', -.48, 3.55, .48, 5.0)],
   back=[('bdoor', -2.9, .30, -1.95, 2.42), ('sash', .2, 1.1, 1.2, 2.5), ('sash', 2.9, 1.1, 3.9, 2.5), ('sash', -3.4, 3.6, -2.5, 4.95), ('wc', -.3, 3.9, .35, 4.95), ('sash', 2.6, 3.6, 3.5, 4.95)], stacks=[(4.75, 0, .48, .52, .95, 4), (-4.75, 0, .48, .52, .95, 4)], downf=[5.15], downb=[-5.15], soil=[(.9, [(.05, 3.8, True)])], flue=[(-1.2, 1.9)], more=lambda k, P, e: leanto(k, P, e, -5.3, .6, -5.7, 2.3, 3.1, [('plain', -3.6, .2, -2.6, 2.1), ('sash', -1.5, 1.0, -.5, 2.0)])),
 # A barn nobody keeps anything in now but people: the cart door glazed, slits where the hay was aired, lights in the roof.
 'vill.c': dict(size=(14.4, 7.0, 7.4), alone=True, X=6.9, F=3.0, B=-3.0, E=3.75, YR=6.35, brick=STONE, rear=STONE, btint=(.40, .36, .30), tile=CLAY, ttint=(.92, .78, .70), head='stone', dress=STONE, dtint=(.90, .84, .72), stackbrick=STONE, masonry=(.70, .63, .52), eaves=.14, verge=.06, modern=2, frame=(.30, .34, .32),
   front=[('pic', -1.55, .14, 1.55, 3.25, dict(n=4)), ('door', -3.9, .14, -2.9, 2.3, dict(head='stone')), ('case', 2.9, 1.0, 4.1, 2.2, dict(n=2)), ('wc', 5.1, 1.3, 5.45, 2.5), ('wc', -5.7, 1.3, -5.35, 2.5)],
   back=[('pic', -1.2, .14, 1.2, 2.3, dict(n=3)), ('bdoor', 3.4, .14, 4.3, 2.25), ('case', -4.6, 1.0, -3.4, 2.2, dict(n=2)), ('wc', 5.6, 1.3, 5.95, 2.4)], stacks=[], downf=[6.75, -6.75], downb=[6.75], flue=[(2.3, 1.9)], more=None, **{'side+': [('case', -.6, 4.0, .6, 5.0)], 'side-': [('case', -.6, 1.0, .6, 2.2)]}),
}
def add():
    from variants import extras
    V_ = PLANS['vill.c']; V_['more'] = lambda k, P, e: [extras([(True, -.55, .25), (True, .5, .25), (False, -.3, .3), (False, .4, .3)])(k, P, e, None), k.ink(METAL, (.12, .12, .125), 1), k.lathe((4.6, 5.0, -.9), [(.10, 0), (.10, 1.75), (.17, 1.78), (.17, 1.9), (0, 2.0)], 12)]
    houses.PLANS.update(PLANS); O = houses.PLANS
    def more(id, n, **over): O[f'{id}~{n}'] = dict({**O[id], **over})
    more('new.a', 1, brick=BUFF, rear=BUFF, upper=BUFF, ttint=(.80, .70, .66)); more('new.a', 2, upper=RENDER, urear=RED, utint=(.92, .90, .84), ttint=(.50, .50, .52)); more('new.a', 3, brick=DARK, rear=DARK, upper=DARK, dtint=(.92, .90, .84))
    more('new.b', 1, brick=RED, rear=RED, upper=RENDER, urear=RED, utint=(.90, .88, .82)); more('new.b', 2, brick=RED, rear=RED, upper=BUFF, urear=RED, archmat=BUFF); more('new.b', 3, brick=DARK, rear=DARK, upper=DARK, urear=DARK, tile=CONC, ttint=(.60, .56, .54))
    more('new.c', 1, brick=RED, rear=RED, btint=(1, 1, 1)); more('new.c', 2, brick=DARK, rear=DARK, btint=(.95, .92, .90), utint=(.82, .82, .80), tile=SLATE, ttint=(.9, .9, .92)); more('new.c', 3, brick=RED, rear=RED, btint=(.94, .90, .88), utint=(.84, .78, .66), ttint=(.80, .68, .62))
    more('fine.a', 1, brick=RED, rear=RED, upper=RED, btint=(.96, .94, .92), gtint=(.12, .18, .15)); more('fine.a', 2, brick=RENDER, rear=RENDER, upper=RENDER, btint=(.95, .92, .84), utint=(.95, .92, .84), gtint=(.20, .22, .24)); more('fine.a', 3, brick=STONE, rear=BUFF, upper=STONE, btint=(.80, .74, .62))
    more('fine.b', 1, brick=RED, rear=RED, utint=(.98, .97, .94), ttint=(.74, .66, .64)); more('fine.b', 2, upper=DARK, urear=DARK, split=None, head='soldier', uhead='soldier'); more('fine.b', 3, tile=SLATE, ttint=(.9, .9, .9), utint=(.84, .80, .70))
    more('vill.a', 1, brick=RENDER, rear=RENDER, btint=(.95, .93, .88), masonry=None, tile=SLATE, ttint=(1, 1, 1)); more('vill.a', 2, tile=SLATE, ttint=(.95, .95, .95), masonry=(.68, .64, .57)); more('vill.a', 3, ttint=(.86, .72, .64), masonry=(.80, .72, .58), dtint=(.16, .24, .20), dress=PAINT)
