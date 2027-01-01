"""The firms on the trading estates: thirty of them, each with a sign of its own. EMBLEM draws the trade; FIRMS says who they are and how they'd have had it done. Made-up names, original
artwork. A firm's finished board is LOGO-like: an Art a board high (bake.py writes it as 'firm.N'; Town/Estates.cs hangs it)."""
from studio import *
from brands import spark, flame
EMBLEM = {}
def e(n):
    def w(f): EMBLEM[n] = f; return f
    return w
W, K = '#ffffff', '#15171a'
@e('joinery')
def _(f, b, c):   # a hand saw across a dovetail
    a = Art(); a.add(fuse(rbox(-.46, .06, .46, .36, .02)).difference(fuse(*[poly((x - .05, .22), (x + .05, .22), (x + .09, .37), (x - .09, .37)) for x in (-.28, 0, .28)])), c, 0, .018, .5); a.add(fuse(*[poly((x - .045, .225), (x + .045, .225), (x + .083, .36), (x - .083, .36)) for x in (-.28, 0, .28)]), f, .004, .012, .6)
    s = poly((-.50, .60), (.22, .54), (.22, .84), (-.50, .70)); t = fuse(*[poly((-.50 + i * .048, .602 - i * .004), (-.452 + i * .048, .598 - i * .004), (-.476 + i * .048, .562 - i * .004)) for i in range(15)]); a.add(fuse(s, t), '#dfe3e6', .018, .012, .7, shine=.8); h = blob((.18, .50), (.20, .90), (.38, .96), (.50, .84), (.47, .58), (.34, .48)).difference(blob((.27, .62), (.28, .80), (.37, .83), (.40, .72), (.36, .62))); a.add(h, c, .022, .024, .7); a.add(fuse(disc(.235, .62, .02), disc(.245, .80, .02)), '#f0d27a', .046, .005, .8); return a
@e('tyres')
def _(f, b, c):
    a = Art(); t = fuse(disc(0, .5, .46), *[turn(rbox(-.045, .92, .045, 1.0, .01), i * 20, (0, .5)) for i in range(18)]).difference(disc(0, .5, .27)); a.add(t, '#1b1d20', 0, .030, 0, shine=.25); a.add(fuse(*[turn(poly((-.012, .80), (.012, .80), (.030, .93), (.006, .93)), i * 15, (0, .5)) for i in range(24)]), '#3a3d42', .030, .004)
    a.add(ring(0, .5, .285, .045), '#e6e9ec', .018, .020, .8, shine=.85); a.add(fuse(disc(0, .5, .07), *[turn(poly((-.035, .55), (.035, .55), (.055, .75), (-.055, .75)), i * 72, (0, .5)) for i in range(5)]), c, .020, .020, .9); a.add(fuse(*[turn(disc(0, .59, .012), 36 + i * 72, (0, .5)) for i in range(5)]), W, .040, .003); return a
@e('fabrication')
def _(f, b, c):   # an anvil, and the spark off it
    a = Art(); an = fuse(blob((-.52, .56), (-.20, .62), (.30, .62), (.44, .60), (.44, .50), (.20, .44), (-.10, .42), (-.34, .46), n=5), rbox(-.16, .18, .18, .50, .02), rbox(-.32, .06, .34, .20, .03)); an = an.difference(fuse(disc(-.20, .31, .09), disc(.22, .31, .09))); a.add(an, f, 0, .034, .5, shine=.6); a.add(rbox(-.18, .575, .42, .60, .004), b, .034, .003)
    a.add(fuse(spark(.06, .80, .22), spark(-.22, .84, .09), spark(.32, .78, .08), spark(.24, .98, .06)), c, .010, .016, 1.6); a.add(spark(.06, .80, .11), W, .026, .005, 1.8); return a
@e('pallets')
def _(f, b, c):
    a = Art()
    for i, y in enumerate((.06, .35, .64)):
        x = (-.02, .03, -.03)[i]; a.add(move(fuse(*[rbox(q, y + .05, q + .16, y + .16, .005) for q in (-.48, -.08, .32)]), x), mix(c, '#000', .35), 0, .020, .4); a.add(move(fuse(rbox(-.50, y, .50, y + .055, .006), rbox(-.50, y + .155, .50, y + .215, .006)), x), c, .012, .022, .7); a.add(move(fuse(*[rbox(q, y + .02, q + .012, y + .032, 0) for q in (-.41, -.01, .39)], *[rbox(q, y + .178, q + .012, y + .190, 0) for q in (-.41, -.01, .39)]), x), K, .034, .003)
    a.add(poly((-.10, .90), (.10, .90), (.10, .96), (.17, .96), (0, 1.10), (-.17, .96), (-.10, .96)), f, 0, .018, .9); return a
@e('mot')
def _(f, b, c):   # a spanner through a hex nut
    a = Art(); h = Polygon([(math.cos(math.radians(30 + 60 * i)) * .46, .5 + math.sin(math.radians(30 + 60 * i)) * .46) for i in range(6)]).buffer(.02); a.add(h.difference(disc(0, .5, .25)), c, 0, .024, .8); s = fuse(rbox(-.07, -.02, .07, .88, .03), disc(0, .94, .19), disc(0, 0, .17)).difference(fuse(rbox(-.085, .94, .085, 1.2, .02), disc(0, .93, .075), disc(0, 0, .085))); a.add(turn(s, -42, (0, .47)), f, .024, .024, .8, shine=.8); return a
@e('plastics')
def _(f, b, c):
    a = Art(); d = lambda x, y, r: blob((x, y + r * 1.9), (x + r * .55, y + r * .75), (x + r, y), (x + r * .7, y - r * .75), (x, y - r), (x - r * .7, y - r * .75), (x - r, y), (x - r * .55, y + r * .75)); a.add(d(-.12, .36, .31), f, 0, .030, .9, shine=.9); a.add(d(.28, .27, .20), c, .010, .030, 1.0, shine=.9); a.add(fuse(curve([(-.30, .34), (-.28, .22), (-.19, .14)], .04), curve([(.17, .25), (.18, .18), (.23, .13)], .028)), W, .040, .003, 1.2); return a
@e('scaffolding')
def _(f, b, c):
    a = Art(); a.add(fuse(line([(-.42, .06), (-.02, .94)], .045), line([(-.02, .06), (.42, .94)], .045)), mix(f, '#000', .35), 0, .018, .4); a.add(fuse(*[rbox(x - .032, 0, x + .032, 1.02, .01) for x in (-.42, 0, .42)]), f, .014, .026, .7, shine=.7); a.add(fuse(*[rbox(-.52, y - .03, .52, y + .03, .01) for y in (.24, .78)]), f, .024, .026, .7, shine=.7); a.add(rbox(-.56, .50, .56, .57, .008), c, .030, .020, .9); a.add(fuse(*[rbox(x - .05, y - .05, x + .05, y + .05, .012) for x in (-.42, 0, .42) for y in (.24, .78)]), c, .044, .014, .8); return a
@e('cold')
def _(f, b, c):
    a = Art(); arm = fuse(rbox(-.028, .5, .028, .98, .012), *[fuse(line([(0, y), (.13 * k, y + .11 * k)], .045), line([(0, y), (-.13 * k, y + .11 * k)], .045)) for y, k in ((.66, .8), (.79, 1.0))]); g = fuse(*[turn(arm, 60 * i, (0, .5)) for i in range(6)], Polygon([(math.cos(math.radians(60 * i)) * .11, .5 + math.sin(math.radians(60 * i)) * .11) for i in range(6)])); a.halo(g, c, .12, 1.4); a.add(g, f, 0, .026, 1.1, shine=.8); a.add(disc(0, .5, .045), c, .026, .006, 1.2); return a
@e('print')
def _(f, b, c):   # three inks and where they meet
    a = Art(); p = [(-.17, .62), (.17, .62), (0, .33)]; d = [disc(x, y, .28) for x, y in p]; [a.add(q, col, .004 * i, .012, .9) for i, (q, col) in enumerate(zip(d, ('#12a5d8', '#e0237a', '#f6cf14')))]; a.add(d[0].intersection(d[1]), '#4a3aa0', .020, .004, .7); a.add(d[1].intersection(d[2]), '#e8581c', .021, .004, .8); a.add(d[0].intersection(d[2]), '#2aa04a', .021, .004, .7); a.add(d[0].intersection(d[1]).intersection(d[2]), K, .026, .004); return a
@e('glass')
def _(f, b, c):
    a = Art(); o = rbox(-.40, .04, .40, .96, .02); a.add(o.difference(fuse(rbox(-.33, .11, -.03, .46, .005), rbox(.03, .11, .33, .46, .005), rbox(-.33, .54, -.03, .89, .005), rbox(.03, .54, .33, .89, .005))), f, .004, .030, .8); a.add(rbox(-.34, .10, .34, .90, .004), c, 0, .006, 1.0, shine=.95); a.add(fuse(poly((-.30, .56), (-.22, .56), (-.06, .86), (-.14, .86)), poly((-.18, .56), (-.15, .56), (-.04, .77), (-.04, .83)), poly((.06, .13), (.14, .13), (.30, .43), (.22, .43))), W, .006, .004, 1.3); a.add(spark(.36, .92, .15), W, .036, .008, 1.6); return a
@e('haulage')
def _(f, b, c):
    a = Art(); a.add(rbox(-.72, .28, .26, .92, .025), f, 0, .026, .8); a.add(fuse(blob((.30, .28), (.30, .78), (.34, .82), (.56, .80), (.66, .60), (.72, .54), (.74, .30), n=4), rbox(-.70, .21, .74, .30, .01)), c, .004, .030, .9); a.add(poly((.44, .56), (.63, .56), (.55, .74), (.44, .74)), '#bfe2f2', .034, .003, 1.0); a.add(fuse(*[rbox(-.64, y, .18, y + .055, .005) for y in (.48, .62)], poly((.02, .40), (.18, .545), (.02, .76), (-.02, .76), (.10, .545), (-.02, .40))), b, .026, .004)
    for x in (-.52, -.28, .48): a.add(disc(x, .17, .135), K, .020, .020, 0); a.add(disc(x, .17, .07), '#d8dbde', .040, .005, .7)
    return a
@e('plant')
def _(f, b, c):   # an excavator, side on
    a = Art(); a.add(rbox(-.58, .02, .18, .20, .09), K, 0, .030); a.add(fuse(*[disc(x, .11, .05) for x in (-.48, -.33, -.18, -.03, .08)]), '#8a8f94', .030, .004); a.add(fuse(blob((-.62, .24), (-.60, .50), (-.44, .56), (-.10, .54), (.14, .44), (.16, .24), n=4), rbox(-.22, .24, .12, .80, .03)), c, .006, .030, .9); a.add(poly((-.15, .50), (.06, .50), (.04, .74), (-.15, .74)), '#2a3a44', .036, .003, .3, shine=.9)
    a.add(fuse(line([(.10, .42), (.34, .98), (.70, .78)], .085), line([(.70, .78), (.66, .46)], .06)), c, .012, .026, .9); a.add(line([(.16, .36), (.40, .78)], .032), '#d8dbde', .038, .010, .7); a.add(blob((.54, .48), (.74, .46), (.72, .24), (.60, .16), (.46, .26), (.50, .34)), f if f != c else K, .016, .030, .6); a.add(fuse(*[poly((x, .22), (x + .035, .18), (x + .05, .24)) for x in (.44, .50, .56)]), '#d8dbde', .018, .026, .6); return a
@e('metals')
def _(f, b, c):   # a horseshoe magnet with the filings jumping to it
    a = Art(); m = disc(0, .58, .42).difference(fuse(disc(0, .58, .19), rbox(-.19, -.1, .19, .58, 0), rbox(-1, -1, 1, .44, 0))); legs = fuse(rbox(-.42, .28, -.19, .60, 0), rbox(.19, .28, .42, .60, 0)); a.add(fuse(m, legs), c, 0, .034, .9); a.add(fuse(rbox(-.43, .20, -.18, .36, .01), rbox(.18, .20, .43, .36, .01)), '#e4e7ea', .006, .034, .8, shine=.9)
    a.add(fuse(Polygon([(-.30 + math.cos(math.radians(60 * i)) * .09, .08 + math.sin(math.radians(60 * i)) * .09) for i in range(6)]).difference(disc(-.30, .08, .04)), turn(rbox(.19, .05, .41, .10, .01), 14, (.3, .08)), turn(rbox(-.08, .10, .06, .14, .01), -24, (0, .12))), f, 0, .016, .7); return a
@e('upholstery')
def _(f, b, c):
    a = Art(); a.add(blob((-.36, .40), (-.38, .82), (-.20, .98), (.20, .98), (.38, .82), (.36, .40), n=6), c, 0, .026, .8); a.add(fuse(*[disc(x, y, .020) for x, y in ((-.16, .82), (0, .84), (.16, .82), (-.08, .70), (.08, .70))]), mix(c, '#000', .5), .026, .004); a.add(rbox(-.32, .26, .32, .48, .07), mix(c, '#fff', .14), .018, .026, .8); a.add(fuse(blob((-.52, .18), (-.54, .52), (-.44, .62), (-.32, .54), (-.32, .18), n=5), blob((.52, .18), (.54, .52), (.44, .62), (.32, .54), (.32, .18), n=5), rbox(-.46, .14, .46, .27, .02)), c, .030, .026, .9); a.add(fuse(rbox(-.44, .0, -.36, .15, .01), rbox(.36, .0, .44, .15, .01)), f, .010, .020, .6); return a
@e('plumbing')
def _(f, b, c):
    a = Art(); a.add(fuse(rbox(-.52, .44, .16, .62, .02), curve([(.10, .53), (.34, .52), (.38, .30)], .17, cap='flat'), rbox(.27, .24, .49, .33, .02), rbox(-.17, .58, -.01, .78, .01)), f, 0, .034, .8, shine=.9); a.add(rbox(-.56, .38, -.46, .68, .02), f, .010, .034, .8, shine=.9); a.add(fuse(rbox(-.36, .76, .18, .86, .05), disc(-.09, .86, .07)), c, .012, .034, .9); a.add(blob((.38, .20), (.45, .08), (.43, -.01), (.38, -.04), (.33, -.01), (.31, .08)), '#39b6ee', .008, .022, 1.3); return a
def plate(a, x0, x1, col, y0=.03, y1=.215, r=.03, z=0): a.add(rbox(x0, y0, x1, y1, r), col, z, .010, .8)
def board(n, emblem, lines, tag, bg, fg, ac, em=None, style=0, side='l'):
    """lines: [(words, font, size, colour or None, extra)], top to bottom; the last of them sits over the tagline."""
    a = Art(); dark = mix(bg, '#000', .6) if sum(hexc(bg)) < 1.7 else mix(bg, '#000', .35); m = EMBLEM[emblem](*(em or (fg, bg, ac))); y = .30 if tag else .12; G = []
    for s, f, h, col, o in reversed(lines):
        g = text(s, f, h, 0, y, 'l', o.get('track', .01), slant=o.get('slant', 0), bold=o.get('bold', 0)); g = bend(g, o['bend']) if 'bend' in o else g; g = grow(g, o['grow']) if 'grow' in o else g; G.append((g, col or fg, o)); y = g.bounds[3] + o.get('gap', .07)
    lo = min(g.bounds[1] for g, *_ in G); hi = max(g.bounds[3] for g, *_ in G); foot = .27 if tag else .06; k = min(1, (.985 - foot) / (hi - lo)); G = [(move(size(g, k, (0, lo)), 0, max(0, foot - lo)), col, o) for g, col, o in G]   # all of it on the board, and the tails clear of the line below
    w = max(g.bounds[2] - g.bounds[0] for g, *_ in G)
    for g, col, o in G:
        x0, _, x1, _ = g.bounds; g = move(g, w / 2 - (x0 + x1) / 2 if o.get('at') != 'l' else -x0)
        if style == 0: a.sign(g, col, mix(col, '#000', .4), .045, edge=dark, edgew=.026, drop=(.026, -.032), dropc=dark, glow=1.0)
        elif style == 1: a.sign(g, col, mix(col, '#000', .45), .05, halo='#ffffff' if sum(hexc(bg)) < 1.7 else ac, glow=.95, far=.11)
        elif style == 2: a.sign(g, col, mix(col, '#000', .4), .016, drop=(.030, -.036), dropc=ac if col != ac else dark, glow=.3)
        else: a.sign(g, col, mix(col, '#000', .45), .030, glow=.7)
    if tag:
        u = text(tag, 'league-spartan:700', .105, w / 2, .068, 'c', .10, wide=max(1.7, w * .94)); b = u.bounds
        if style in (0, 3): plate(a, min(0, b[0] - .08), max(w, b[2] + .08), ac); a.add(u, bg if abs(sum(hexc(bg)) - sum(hexc(ac))) > .7 else K if sum(hexc(ac)) > 1.5 else W, .010, .005, .3)
        else: a.add(u, ac if abs(sum(hexc(bg)) - sum(hexc(ac))) > .8 else fg, 0, .012, .7)
    b = a.bounds(); k = .98 / max(.9, m.bounds()[3] - m.bounds()[1]); mb = m.bounds(); hw = (mb[2] - mb[0]) / 2 * k; a.put(m, k, (b[0] - .12 - hw if side == 'l' else b[2] + .12 + hw) - (mb[0] + mb[2]) / 2 * k, .5 - (mb[1] + mb[3]) / 2 * k); return a.centre()
L = lambda s, f, h, c=None, **o: (s, f, h, c, o)
# name, trade, the lettering, the line under it, ground, lettering, second colour, how it's made, which board
FIRMS = [
 ('Why Aye Joinery', 'joinery', [L('Why Aye', 'lobster', .50, '#ffe6b0'), ], 'JOINERY · STAIRS · SASH WINDOWS', '#3a2215', '#ffe6b0', '#d98f3c', 2, 'gilt'),
 ('R. Dodds & Son', 'joinery', [L('R. DODDS', 'playfair-display:900', .30), L('& SON', 'playfair-display:900', .20, '#d9b25c', track=.06)], 'JOINERS SINCE 1961', '#16302a', '#f4ead2', '#d9b25c', 2, 'gilt'),
 ('Wheely Canny Tyres', 'tyres', [L('WHEELY', 'racing-sans-one', .27, '#ffd21e'), L('CANNY TYRES', 'racing-sans-one', .30, W)], 'TYRES · EXHAUSTS · BATTERIES', '#15181c', W, '#ffd21e', 0, 'tray'),
 ('Stobbs Tyres', 'tyres', [L('STOBBS', 'kanit:800i', .46, W)], 'TYRES & EXHAUSTS WHILE YOU WAIT', '#b3141c', W, '#ffd84a', 0, 'box'),
 ('Sheet Happens', 'fabrication', [L('SHEET', 'black-ops-one', .28, '#ffb02e'), L('HAPPENS', 'black-ops-one', .28, W)], 'METAL FABRICATION & WELDING', '#22272c', W, '#ff8a1c', 0, 'tray'),
 ('Gantry Fabrication', 'fabrication', [L('GANTRY', 'league-spartan:800', .46)], 'STEELWORK · GATES · STAIRCASES', '#0e3a5c', W, '#58c0ee', 1, 'tray'),
 ('The Pallet Cleansers', 'pallets', [L('THE PALLET', 'alfa-slab-one', .22, '#ffe9bd'), L('CLEANSERS', 'alfa-slab-one', .30, W)], 'PALLETS BOUGHT · SOLD · MENDED', '#1f5a34', W, '#e9a94a', 0, 'tray'),
 ('Tanpit Pallets', 'pallets', [L('TANPIT', 'saira-stencil-one', .48, '#3a2414')], 'PALLETS & CRATES', '#e2c48c', '#3a2414', '#a8541c', 3, 'slat'),
 ('Brake Dancers', 'mot', [L('Brake', 'yellowtail', .36, '#ffd84a'), L('DANCERS', 'bungee', .26, W)], 'MOT · SERVICING · REPAIRS', '#3a1560', W, '#ff3d8a', 0, 'box'),
 ('Rutter Motors', 'mot', [L('RUTTER', 'audiowide', .40)], 'MOT & SERVICE CENTRE', '#0b5a86', W, '#ffd400', 0, 'tray'),
 ('Ferryside Plastics', 'plastics', [L('ferryside', 'fredoka:600', .50, '#0a7f8c')], 'INJECTION MOULDING', '#eef3f2', '#0a7f8c', '#ff7a3c', 3, 'box'),
 ('Mould Spice', 'plastics', [L('MOULD', 'titan-one', .30, '#ffffff'), L('SPICE', 'titan-one', .30, '#ffd23a')], 'PLASTIC MOULDINGS', '#c42a5a', W, '#ffd23a', 0, 'tray'),
 ('Pole Position', 'scaffolding', [L('POLE', 'russo-one', .29, '#ffc400', slant=.18), L('POSITION', 'russo-one', .29, W, slant=.18)], 'SCAFFOLDING · HIRE & ERECT', '#1a1d22', W, '#ffc400', 0, 'slat'),
 ('Collier Scaffolding', 'scaffolding', [L('COLLIER', 'archivo-black', .44)], 'SCAFFOLD · ROOFS · TEMPORARY WORKS', '#c8480e', W, '#1a1d22', 3, 'slat'),
 ('Staithes Cold Store', 'cold', [L('STAITHES', 'josefin-sans:700', .42, track=.05)], 'COLD STORE · FROZEN SINCE 1974', '#0d2f5a', W, '#7fd4ff', 1, 'box'),
 ('Chill, Man', 'cold', [L('Chill, Man', 'pacifico', .46, W)], 'CHILLED & FROZEN STORAGE', '#1a86b8', W, '#bff0ff', 1, 'box'),
 ('Ink & Disorderly', 'print', [L('INK &', 'bowlby-one', .24, '#f6cf14'), L('DISORDERLY', 'bowlby-one', .27, W)], 'PRINT · SIGNS · T-SHIRTS', '#17181c', W, '#e0237a', 0, 'tray'),
 ('Oxley Press', 'print', [L('Oxley Press', 'abril-fatface', .46, '#1b1c20')], 'LITHO & DIGITAL PRINTERS', '#f0e9d8', '#1b1c20', '#b82222', 3, 'tray'),
 ('Pane in the Glass', 'glass', [L('PANE', 'paytone-one', .30, W), L('IN THE GLASS', 'paytone-one', .22, '#c6f0ff')], 'GLAZIERS · 24 HOUR BOARDING UP', '#0c5a7a', W, '#7fe0ff', 0, 'box'),
 ('Heslop Glass', 'glass', [L('HESLOP', 'cinzel:700', .42)], 'GLASS · MIRRORS · LEADED LIGHTS', '#1c3a30', '#f2f0e6', '#9ad8c0', 2, 'gilt'),
 ('Haulway the Lads', 'haulage', [L('HAULWAY', 'passion-one:700', .36, '#ffd21e', slant=.14), L('THE LADS', 'passion-one:700', .30, W, slant=.14)], 'NATIONWIDE HAULAGE', '#8c1018', W, '#ffd21e', 0, 'tray'),
 ('Kielder Haulage', 'haulage', [L('KIELDER', 'fugaz-one', .46)], 'HAULAGE & STORAGE', '#123a22', W, '#f0b030', 0, 'tray'),
 ('Can You Dig It', 'plant', [L('CAN YOU', 'luckiest-guy', .26, '#1a1a1a'), L('DIG IT?', 'luckiest-guy', .36, '#1a1a1a')], 'PLANT & TOOL HIRE', '#f2a900', '#1a1a1a', '#1a1a1a', 3, 'tray', ('#3a3d42', '#f2a900', '#e8e4d8')),
 ('Dodds Plant Hire', 'plant', [L('DODDS', 'rubik-mono-one', .40)], 'DIGGERS · DUMPERS · ROLLERS', '#1d2b4a', W, '#ffb300', 0, 'slat'),
 ('Scrap Happy', 'metals', [L('SCRAP', 'sigmar-one', .28, W), L('HAPPY', 'sigmar-one', .28, '#ffe04a')], 'METALS BOUGHT & WEIGHED IN', '#2c5a2a', W, '#ff5a3c', 0, 'tray'),
 ('Basin Street Metals', 'metals', [L('BASIN STREET', 'staatliches', .46)], 'FERROUS & NON-FERROUS', '#3c4248', W, '#ff5a2a', 3, 'tray'),
 ('Sofa Surgery', 'upholstery', [L('Sofa', 'oleo-script:700', .34, '#ffe0c0'), L('SURGERY', 'limelight', .30, W)], 'UPHOLSTERY · REPAIRS · FOAM CUT', '#5a1a34', W, '#e88a6a', 2, 'gilt'),
 ('Brack Upholstery', 'upholstery', [L('Brack', 'berkshire-swash', .50)], 'UPHOLSTERERS TO THE TRADE', '#2a3a30', '#f2e6c8', '#c8903c', 2, 'gilt'),
 ('Pipe Dreams', 'plumbing', [L('PIPE', 'lilita-one', .30, W), L('DREAMS', 'lilita-one', .30, '#ffd84a')], 'PLUMBING SUPPLIES · BATHROOMS', '#0e6aa8', W, '#ffd84a', 0, 'tray', ('#f0c04a', '#0e6aa8', '#e8323c')),
 ('Ferryside Plumbing', 'plumbing', [L('FERRYSIDE', 'oswald:700', .42, track=.03)], 'PLUMBING & HEATING MERCHANTS', '#b85a14', W, '#1e2a36', 3, 'tray', ('#f4e0c0', '#b85a14', '#1e2a36')),
]
def firm(i): n, t, l, tag, bg, fg, ac, st, bd = FIRMS[i][:9]; return board(n, t, l, tag, bg, fg, ac, FIRMS[i][9] if len(FIRMS[i]) > 9 else None, st), bg, fg, ac, bd
def tolet():
    a = Art(); g = text('TO LET', 'anton', .50, 0, .34, 'l', .03); a.sign(g, '#b01020', d=.012, glow=.2); w = g.bounds[2]; a.add(rbox(0, .04, w, .24, .02), '#1c2a44', 0, .008, .2); a.add(text('ELLIOT COMMERCIAL', 'league-spartan:700', .105, w / 2, .088, 'c', .06, wide=w * .9), W, .008, .004, .2); k = fuse(poly((-.62, .34), (-.12, .34), (-.12, .62), (-.37, .86), (-.62, .62))).difference(rbox(-.45, .34, -.29, .58, 0)); a.add(k, '#1c2a44', 0, .012, .2); return a.centre()
# ---- big names that had only ever been spelled out: the supermarket, its garage, and the two banks
def stores(words='STORES', tag='FRESH TODAY. MOSTLY'):
    a = Art(); g = text('Dunne’s', 'oleo-script:700', .62, 0, .27, 'l'); a.sign(g, '#ffffff', '#b9c8b4', .05, edge='#0d3320', edgew=.03, drop=(.028, -.034), dropc='#0d3320', glow=1.0); w = g.bounds[2]; q = text(words, 'league-spartan:800', .30, w + .14, .42, 'l', .04); a.sign(q, '#ffd45a', '#8a6a14', .045, edge='#0d3320', edgew=.024, glow=1.0); u = text(tag, 'league-spartan:700', .10, (w + q.bounds[2] + .0) / 2 + .1, .09, 'c', .14); a.add(u, '#dff0d0', 0, .012, .7)
    m = Art(); m.add(disc(0, .5, .48), '#ffd45a', 0, .020, .9); m.add(blob((-.26, .44), (-.30, .66), (-.10, .74), (0, .66), (.10, .74), (.30, .66), (.26, .44), (.10, .20), (0, .24), (-.10, .20)), '#c8281e', .020, .020, .9); m.add(blob((.0, .68), (.06, .84), (.24, .88), (.18, .72)), '#2a8a3c', .026, .014, .9); m.add(curve([(0, .66), (-.02, .78), (-.07, .86)], .035), '#5a3414', .024, .014, .4); m.add(blob((-.20, .50), (-.20, .62), (-.12, .66), (-.14, .54)), W, .040, .003, 1.0); a.put(m, 1, -.66, 0); return a.centre()
def califax():
    a = Art(); g = text('califax', 'poppins:700', .56, 0, .26, 'l', -.01); a.sign(g, '#ffffff', '#9ab4d8', .05, halo='#ffffff', glow=1.0, far=.10); w = g.bounds[2]; a.add(text('YOUR OVERDRAFT MISSES YOU', 'league-spartan:700', .095, w / 2, .05, 'c', .08, wide=w * .98), '#9fd0ff', 0, .012, .8)
    m = Art(); [m.add(turn(poly((-.10, .5), (.10, .5), (.035, .98), (-.035, .98)), r, (0, .5)), c, .004 * i, .018, .9) for i, (r, c) in enumerate(((0, '#ffffff'), (90, '#ffffff'), (45, '#7cc4ff'), (135, '#7cc4ff'), (180, '#ffffff'), (270, '#ffffff'), (225, '#7cc4ff'), (315, '#7cc4ff')))]; m.add(disc(0, .5, .12), '#e0303a', .034, .014, 1.0); a.put(m, .95, -.60, .02); return a.centre()
def lloyds():
    a = Art(); g = text('LLOYD’S', 'playfair-display:800', .46, 0, .36, 'l', .02); q = text('THC', 'playfair-display:800', .46, g.bounds[2] + .16, .36, 'l', .02); a.sign(fuse(g), '#ffffff', '#a8c0b0', .045, halo='#dfffe4', glow=1.0, far=.10); a.sign(q, '#8fe07a', '#2c6a24', .045, halo='#8fe07a', glow=1.1, far=.10); w = q.bounds[2]; a.add(text('BY YOUR SIDE. RED-EYED', 'league-spartan:700', .10, w / 2, .12, 'c', .12), '#bfe8c0', 0, .012, .8)
    leaf = lambda r, h: turn(blob((0, .30), (.045, .30 + h * .4), (.03, .30 + h * .75), (0, .30 + h), (-.03, .30 + h * .75), (-.045, .30 + h * .4)), r, (0, .30)); m = Art(); m.add(disc(0, .5, .48), '#0c3a22', 0, .018, .3); m.add(ring(0, .5, .48, .035), '#8fe07a', .018, .012, .9); m.add(fuse(*[leaf(r, h) for r, h in ((0, .56), (38, .46), (-38, .46), (74, .32), (-74, .32), (108, .18), (-108, .18))], rbox(-.014, .12, .014, .34, .008)), '#8fe07a', .018, .018, 1.0); a.put(m, 1, -.68, 0); return a.centre()
# ---- the nine shops that climb: '.a' is how the first ones are signed (somebody's brother-in-law with a brush), '.b' the trading estate's, '.c' the one on the Neon Mile
def paw(c, p='#ffffff'):
    m = Art(); m.add(disc(0, .5, .48), p, 0, .020, .9); m.add(blob((-.22, .24), (-.25, .40), (-.10, .52), (0, .56), (.10, .52), (.25, .40), (.22, .24), (.08, .25), (0, .22), (-.08, .25)), c, .020, .020, .9); m.add(fuse(*[turn(blob((-.065, 0), (-.05, .12), (0, .16), (.05, .12), (.065, 0), (0, -.06)), r, (0, 0)).buffer(0) if False else move(turn(blob((-.07, 0), (-.05, .12), (0, .16), (.05, .12), (.07, 0), (0, -.06)), r, (0, 0)), x, y) for x, y, r in ((-.27, .53, 24), (-.10, .68, 8), (.10, .68, -8), (.27, .53, -24))]), c, .020, .020, .9); return m
def dog(c):   # a terrier sat waiting, side on
    return blob((-.34, .02), (-.40, .20), (-.33, .42), (-.20, .58), (-.10, .74), (-.14, .92), (-.07, 1.0), (.02, .90), (.14, .90), (.30, .80), (.31, .71), (.15, .68), (.11, .52), (.13, .30), (.14, .10), (.24, .07), (.24, .0), (.0, .0), (-.10, .03), n=6)
def pets(t):
    a = Art()
    if t == 'a':
        g = text('Pets at Hyem', 'pacifico', .46, 0, .46, 'l'); a.sign(g, '#f6ead0', '#8a7a5a', .022, drop=(.026, -.030), dropc='#7a2c18', glow=.1); w = g.bounds[2]; a.add(text('PUPS · FEED · LEADS & BEDS', 'league-spartan:700', .11, w / 2, .08, 'c', .10, wide=w * .9), '#f0c070', 0, .004, .1); a.add(move(dog(None), -.42, .03), '#f6ead0', 0, .008, .1); return a.centre()
    g = text('pets', 'fredoka:600', .62, 0, .38, 'l'); q = text('at', 'fredoka:500', .30, g.bounds[2] + .10, .38, 'l'); h = text('hyem', 'fredoka:600', .62, q.bounds[2] + .10, .38, 'l'); w = h.bounds[2]
    lit = t == 'c'; [a.sign(z, c, mix(c, '#000', .4), .055 if lit else .04, **(dict(halo=c, far=.12) if lit else dict(edge='#0a4a52', edgew=.024)), glow=1.2 if lit else .9) for z, c in ((g, '#ffffff'), (q, '#ffd45a'), (h, '#ffffff' if lit else '#ffd45a'))]
    a.add(text('EVERYTHING BUT THE KITCHEN STINK' if lit else 'LEADS · BEDS · FEED · TRAINING', 'league-spartan:700', .105, w / 2, .03, 'c', .08, wide=w * .96), '#ffd45a' if lit else '#dff6f4', 0, .012, .9); m = paw('#0e8a96' if not lit else '#ff7a3c'); m.add(move(fuse(dog(None)), 0, 0) if False else disc(0, .5, .001), W, .03, .002); a.put(m, 1.05, -.66, 0); return a.centre()
def fin(c, lit=1): m = Art(); m.add(blob((-.46, .10), (-.30, .52), (-.02, .86), (.34, 1.0), (.20, .74), (.20, .44), (.34, .10), n=8), c, 0, .034, lit); m.add(fuse(*[curve([(-.54 + i * .05, .02 - i * .07), (-.28, .10 - i * .07), (0, .01 - i * .07), (.24, .10 - i * .07), (.48 - i * .05, .02 - i * .07)], .035) for i in range(2)]), '#39b6ee', .010, .016, lit); return m
def arnold(t):
    a = Art(); f = {'a': 'permanent-marker', 'b': 'racing-sans-one', 'c': 'audiowide'}[t]
    if t == 'a': g = text('ARNOLD SHARK', 'graduate', .40, 0, .38, 'l', .03); a.sign(g, '#f2ead8', '#777', .022, drop=(.024, -.028), dropc='#5a1616', glow=.1); w = g.bounds[2]; a.add(text('MOTORS BOUGHT & SOLD · TYRES · NO TIMEWASTERS', 'league-spartan:700', .11, w / 2, .08, 'c', .06, wide=w * .98), '#f0c070', 0, .004, .1); a.put(fin('#9fb0ba', .1), .9, -.50, .08); return a.centre()
    L1 = text('ARNOLD', f, .30, 0, .62, 'l', slant=.12); L2 = text('SHARK', f, .46, 0, .10, 'l', slant=.12); L1 = move(L1, .04); lit = t == 'c'; c2 = '#ff2b3c' if lit else '#39b6ee'
    for g, c in ((L1, '#ffffff'), (L2, c2)): a.sign(g, c, mix(c, '#000', .45), .055 if lit else .04, **(dict(halo=c, far=.13) if lit else dict(edge='#07131c', edgew=.024)), glow=1.25 if lit else .9)
    w = max(L1.bounds[2], L2.bounds[2]); a.add(text('CARS · CUSTOMS · ALLOYS · TINTS' if lit else 'USED CARS · BODY KITS · WRAPS', 'league-spartan:700', .095, w / 2, -.06, 'c', .08, wide=w * .98), '#ffffff', 0, .010, .8); a.put(fin('#e8eef2' if not lit else '#ffffff', 1), 1.02, -.60, .02); return a.centre()
def bthc(t):
    leaf = lambda r, h: turn(blob((0, .30), (.045, .30 + h * .4), (.03, .30 + h * .75), (0, .30 + h), (-.03, .30 + h * .75), (-.045, .30 + h * .4)), r, (0, .30)); L_ = fuse(*[leaf(r, h) for r, h in ((0, .62), (38, .50), (-38, .50), (74, .35), (-74, .35), (108, .2), (-108, .2))], rbox(-.014, .06, .014, .34, .008)); a = Art(); lit = t == 'c'
    if t == 'a': g = text('B&THC', 'alfa-slab-one', .50, 0, .34, 'l', .02); a.sign(g, '#e8e0bc', '#666', .022, drop=(.026, -.030), dropc='#16301c', glow=.1); w = g.bounds[2]; a.add(text('GARDEN SUNDRIES, HONEST', 'league-spartan:700', .115, w / 2, .08, 'c', .04, wide=w * 1.02), '#c8d48a', 0, .004, .1); a.add(move(L_, -.44, 0), '#a8c46a', 0, .008, .1); return a.centre()
    g = text('B&THC', 'league-spartan:900', .62, 0, .28, 'l', .01); c = '#ffffff' if not lit else '#b8ff5a'; a.sign(g, c, mix(c, '#000', .45), .055 if lit else .04, **(dict(halo=c, far=.13) if lit else dict(edge='#0c3a18', edgew=.026)), glow=1.25 if lit else .9); w = g.bounds[2]; a.add(text('LIGHTS · TENTS · NUTRIENTS · FANS' if lit else 'HYDROPONICS · LIGHTING · AIR', 'league-spartan:700', .10, w / 2, .02, 'c', .06, wide=w * .98), '#ff8af0' if lit else '#c8f08a', 0, .012, 1.0)
    m = Art(); m.add(blob((0, 1.02), (.26, .92), (.36, .66), (.24, .40), (.13, .24), (-.13, .24), (-.24, .40), (-.36, .66), (-.26, .92)), '#ffe98a' if not lit else '#ff8af0', 0, .024, 1.1); m.add(fuse(rbox(-.13, .10, .13, .16, .02), rbox(-.13, .18, .13, .24, .02), rbox(-.07, .03, .07, .09, .02)), '#9aa2a8', 0, .030, .4, shine=.8); m.add(size(move(L_, 0, 0), .66, (0, .78)), '#1f7a34', .024, .014, .8); a.put(m, 1, -.46, 0); return a.centre()
def spannerhead(c, lit=.4):
    """a ring and open-ended spanner stood on its ring, with a bite out of the top"""
    m = Art(); body = fuse(rbox(-.075, .22, .075, .78, .02), disc(0, .16, .19), disc(0, .84, .22)); cut = fuse(disc(0, .16, .095), rbox(-.095, .84, .095, 1.2, .01), turn(rbox(-.095, .78, .095, .90, .01), 0, (0, .84))); m.add(body.difference(cut), c, 0, .030, lit, shine=.5); return m
def spanners(t):
    a = Art(); lit = t == 'c'
    if t == 'a': g = text('SPANNERS', 'graduate', .44, 0, .38, 'l', .04); a.sign(g, '#f2e6c4', '#7a6a44', .022, drop=(.026, -.030), dropc='#0e1a34', glow=.1); w = g.bounds[2]; a.add(text('IRONMONGERS · KEYS CUT · SAWS SHARPENED', 'league-spartan:700', .11, w / 2, .09, 'c', .08, wide=w * .98), '#e8b84a', 0, .004, .1); m = spannerhead('#e8b84a', .1); a.put(m, .92, -.34, .0); return a.centre()
    g = text('SPANNERS', 'archivo-black', .50, 0, .30, 'l', -.01); a.sign(g, '#ffffff' if not lit else '#ffc62a', '#8a94a8' if not lit else '#7a5a0a', .055 if lit else .04, **(dict(halo='#ffc62a', far=.12) if lit else dict(edge='#0a1630', edgew=.028)), glow=1.2 if lit else .9); w = g.bounds[2]; a.add(text('TOOLS · TIMBER · GARDEN · NEE DAFT QUESTIONS' if lit else 'HAND TOOLS · POWER TOOLS · FIXINGS', 'league-spartan:700', .105, w / 2, .06, 'c', .07, wide=w * .98), '#ffc62a' if not lit else '#ffffff', 0, .012, .9)
    m = Art(); m.add(fuse(rbox(-.46, .04, .46, .96, .12)), '#ffc62a', 0, .024, 1.0 if lit else .9); s_ = spannerhead('#10224a', .5); m.put(s_, .78, 0, .11); a.put(m, 1.02, -.62, 0); return a.centre()
CLIMB = {f'PETS AT HYEM.{t}': (lambda t=t: pets(t), c, b) for t, c, b in (('a', '#6a3a24', 'gilt'), ('b', '#0e8a96', 'tray'), ('c', '#0a5a66', 'tray'))} | {f'ARNOLD SHARK.{t}': (lambda t=t: arnold(t), c, b) for t, c, b in (('a', '#1c3a4a', 'gilt'), ('b', '#10283a', 'tray'), ('c', '#0a0c10', 'tray'))} | {f'B&THC.{t}': (lambda t=t: bthc(t), c, b) for t, c, b in (('a', '#22482c', 'gilt'), ('b', '#1f7a34', 'tray'), ('c', '#0c2414', 'tray'))} | {f'SPANNERS.{t}': (lambda t=t: spanners(t), c, b) for t, c, b in (('a', '#14244a', 'gilt'), ('b', '#12285c', 'tray'), ('c', '#0c1a3c', 'tray'))}
NAMED = {'DUNNE’S STORES': (stores, '#14503a'), 'DUNNE MOTORS': (lambda: stores('MOTORS', 'FUEL · CAR WASH · HOT PASTIES'), '#6e1216'), 'CALIFAX': (califax, '#0a3a86'), 'LLOYD’S THC': (lloyds, '#0a2c1c')}
if __name__ == '__main__':
    import cv2, numpy as np, sys
    P = []
    for i in range(len(FIRMS)): a, bg, *_ = firm(i); im = preview(a, bg, 90, w=4.6); P.append(im)
    P.append(preview(tolet(), '#f2f2ee', 90, w=4.6)); P += [preview(f(), bg, 90, w=4.6) for f, bg, *_ in [*NAMED.values(), *CLIMB.values()]]; P += [np.zeros_like(P[0])] * (-len(P) % 3); cv2.imwrite('/tmp/firms.jpg', np.vstack([np.hstack(P[i:i + 3]) for i in range(0, len(P), 3)]))
