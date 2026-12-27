"""Every business in the brand book, its logo designed from scratch: a mark of its own, lettering that suits what it sells, and how the sign is made. Parody names, original artwork:
nothing here is traced from or modelled on a real company's logo."""
from studio import *
LOGO, MARK = {}, {}   # name -> Art for the fascia; name -> the mark by itself, about 1 across, middle at (0, .5)
def logo(*names):
    def w(f):
        for n in names: LOGO[n] = f
        return f
    return w
def mark(n):
    def w(f): MARK[n] = f; return f
    return w

# ---------------------------------------------------------------- food
def spit(a, x=0, y=0, k=1, meat=('#8a3c14', '#b85a20', '#d9853a'), steel='#d8d8d8', glow=.35):
    """A doner on its spit: slabs of meat, wide at the shoulder, browned at the edges."""
    f = lambda g: move(size(g, k), x, y); a.add(f(fuse(rbox(-.018, -.02, .018, 1.03, .015), rbox(-.17, .02, .17, .065, .02))), steel, 0, .020, 0, shine=.75); body = blob((-.13, .10), (.13, .10), (.21, .30), (.29, .55), (.33, .76), (.25, .88), (0, .92), (-.25, .88), (-.33, .76), (-.29, .55), (-.21, .30)); a.add(f(body), meat[0], .004, .028, glow * .5)
    for i, yy in enumerate((.16, .27, .38, .49, .60, .71, .81)):
        w = .30 * (0.42 + .72 * (yy / .81)) - (.03 if i == 6 else 0); s = blob((-w, yy + .015), (-w * .4, yy - .022), (w * .3, yy - .012), (w, yy + .02), (w * .95, yy + .062), (w * .2, yy + .045), (-w * .5, yy + .050), (-w * .96, yy + .070)); a.add(f(s), meat[1 + (i & 1)], .032, .010, glow)
    return a
def flame(x, y, h, w=None, lean=0):
    w = w or h * .5; return blob((x - w * .42, y + h * .18), (x - w * .30, y + h * .02), (x + w * .05, y - h * .01), (x + w * .40, y + h * .10), (x + w * .46, y + h * .34), (x + w * .24, y + h * .60), (x + w * .16 + lean, y + h * 1.0), (x - w * .02, y + h * .66), (x - w * .20, y + h * .52), (x - w * .34, y + h * .62), (x - w * .44, y + h * .42))
def spark(x, y, r): return Polygon([(x + math.cos(i * math.pi / 4) * (r if i % 2 == 0 else r * .28), y + math.sin(i * math.pi / 4) * (r if i % 2 == 0 else r * .28)) for i in range(8)])

@mark('ABRA KEBABRA')
def m():
    a = Art(); a.add(disc(0, .5, .5), '#2a1240', 0, .012, .15); a.add(ring(0, .5, .5, .035), '#ffd45a', .010, .016, .7); spit(a, 0, .06, .66, glow=.5)
    hat = fuse(poly((-.17, .66), (.17, .66), (.07, .88), (.13, 1.04), (-.02, .94)), disc(0, .66, .29, .055)); a.add(hat, '#6a35b8', .045, .022, .5); a.add(poly((-.155, .685), (.155, .685), (.13, .735), (-.13, .735)), '#ffd45a', .067, .006, .6); a.add(fuse(star(.02, .82, .045), spark(-.34, .72, .10), spark(.33, .50, .08), spark(-.30, .33, .055), spark(.27, .82, .05)), '#fff2b0', .067, .008, 1.4); return a
@logo('ABRA KEBABRA')
def l():
    a = Art(); k = text('Kebabra', 'shrikhand', .56, 0, .13, 'l'); b = text('Abra', 'shrikhand', .36, .02, .62, 'l'); g = fuse(k, b)
    a.sign(g, '#ffe08a', '#7a2a10', .05, edge='#3a1034', edgew=.055, drop=(.035, -.045), dropc='#24081c', glow=1.0); x = k.bounds[2]; a.add(fuse(spark(1.50, .86, .11), spark(1.70, .75, .05), spark(x + .03, .70, .10), spark(x - .16, .82, .05)), '#fff6cf', .02, .03, 1.5)
    a.put(MARK['ABRA KEBABRA'](), 1.12, -.72, -.06); return a

@mark('DONER DYNASTY')
def m():
    a = Art(); a.add(disc(0, .5, .5), '#1c1210', 0, .014, 0); a.add(ring(0, .5, .5, .04), '#ffc53a', .012, .018, .9)
    for s in (-1, 1): f = fuse(flame(.27, .10, .52, .24, .05), flame(.36, .16, .30, .14, .04)); a.add(f if s > 0 else flip(f), '#ff6a1a', .012, .014, 1.2); f = flame(.27, .12, .32, .13, .03); a.add(f if s > 0 else flip(f), '#ffd23a', .026, .008, 1.4)
    spit(a, 0, .08, .62, glow=.5); c = poly((-.20, .68), (.20, .68), (.25, .90), (.115, .79), (0, .97), (-.115, .79), (-.25, .90)); a.add(fuse(c, disc(-.25, .915, .028), disc(0, .985, .032), disc(.25, .915, .028)), '#ffc53a', .046, .022, .9); a.add(fuse(rbox(-.19, .69, .19, .735, .015)), '#c23a12', .068, .006, .4); a.add(fuse(disc(0, .80, .03), disc(-.12, .755, .02), disc(.12, .755, .02)), '#e8261a', .068, .008, .9); return a
@logo('DONER DYNASTY')
def l():
    a = Art(); d = grow(text('DONER', 'bowlby-one', .50, 0, .42, 'l', .02), 1.12); w = d.bounds[2]; y = text('DYNASTY', 'bowlby-one', .235, w / 2, .125, 'c', .16)
    a.sign(d, '#ffffff', '#b8b0a8', .055, edge='#1c1210', edgew=.045, drop=(.03, -.04), dropc='#1c1210', glow=1.05); a.sign(y, '#ffc53a', '#7a4a08', .035, edge='#1c1210', edgew=.032, glow=1.0); 
    a.put(MARK['DONER DYNASTY'](), 1.18, -.70, -.09); fl = fuse(*[flame(w + .20 + i * .17, .14, h, .20, .02) for i, h in enumerate((.72, .52, .34))]); a.add(fl.buffer(.03), '#1c1210', 0, .012); a.add(fl, '#ff6a1a', .012, .02, 1.2); a.add(fuse(*[flame(w + .20 + i * .17, .16, h * .55, .10) for i, h in enumerate((.72, .52, .34))]), '#ffd23a', .032, .01, 1.5); return a

@mark('THE CODFATHER')
def m():
    a = Art(); o = disc(0, .5, .5, .5); a.add(o, '#0d2747', 0, .014); a.add(ring(0, .5, .5, .03), '#e8c878', .012, .016, .5); a.add(ring(0, .5, .445, .010), '#e8c878', .012, .008, .4)
    fish = blob((-.36, .42), (-.22, .30), (.02, .27), (.20, .36), (.30, .43), (.42, .30), (.40, .46), (.44, .62), (.29, .51), (.14, .59), (-.06, .62), (-.24, .56), (-.34, .49)); a.add(fish, '#dfe8ec', .014, .020, .25, '#6f8796'); a.add(blob((-.33, .42), (-.2, .315), (.02, .285), (.19, .37), (.02, .40), (-.18, .40)), '#ffffff', .034, .004, .3)
    a.add(fuse(blob((-.06, .61), (.02, .70), (.12, .66), (.13, .59), (.03, .60)), curve([(-.15, .55), (-.12, .47), (-.15, .38)], .016), curve([(-.35, .425), (-.30, .405), (-.25, .42)], .014)), '#6f8796', .034, .008); a.add(disc(-.24, .485, .036), '#fff', .036, .006); a.add(disc(-.245, .485, .020), '#0d1a26', .042, .003)
    hat = fuse(turn(blob((-.44, .60), (-.24, .565), (-.02, .60), (.10, .67), (-.04, .665), (-.26, .635), (-.40, .655)), 0), blob((-.33, .63), (-.30, .80), (-.20, .86), (-.14, .82), (-.06, .87), (.00, .78), (.00, .65), (-.16, .625))); a.add(hat, '#14100e', .042, .022); a.add(blob((-.33, .635), (-.31, .69), (-.15, .685), (.00, .71), (.00, .655), (-.16, .63)), '#a01c22', .064, .004, .2)
    a.add(fuse(disc(.05, .40, .042), disc(.085, .435, .036), disc(.02, .435, .034)), '#c21d28', .036, .012, .3); return a
@logo('THE CODFATHER')
def l():
    a = Art(); g = text('Codfather', 'berkshire-swash', .56, 0, .20, 'l'); w = g.bounds[2]; a.sign(g, '#ffffff', '#9fb0bc', .04, edge='#0d2747', edgew=.03, drop=(.028, -.034), dropc='#07172c', glow=.9); a.sign(text('THE', 'cinzel:800', .15, .10, .80, 'l', .3), '#e8c878', '#7d6430', .022, glow=.7)
    a.add(fuse(curve([(.05, .075), (w * .3, .115), (w * .6, .06), (w * .97, .10)], .018), spark(w * .5, .085, .05)), '#e8c878', 0, .016, .6); a.put(MARK['THE CODFATHER'](), 1.16, -.68, -.08); return a

@mark('CLUCKIN’ HELL')
def m():
    a = Art(); comb = fuse(flame(-.12, .60, .34, .2), flame(.02, .62, .46, .24), flame(.17, .58, .32, .2)); a.add(comb.buffer(.03), '#1a0d08', 0, .014); a.add(comb, '#ff3a1a', .014, .018, 1.2); a.add(fuse(flame(-.12, .61, .20, .1), flame(.02, .63, .27, .12), flame(.17, .60, .18, .1)), '#ffc21a', .032, .008, 1.4)
    horn = blob((.24, .62), (.34, .74), (.36, .90), (.43, .72), (.36, .56)); h2 = fuse(horn, flip(horn, .02)); head = blob((-.30, .18), (-.34, .42), (-.24, .64), (.02, .72), (.28, .64), (.38, .42), (.34, .18), (.18, .05), (.02, .02), (-.14, .05)); a.add(fuse(head, h2).buffer(.032), '#1a0d08', .004, .014); a.add(h2, '#b3121a', .018, .02, .5); a.add(head, '#fff6e2', .018, .026, .5, '#b89a70')
    eye = poly((-.24, .50), (-.03, .40), (-.05, .33), (-.17, .33), (-.23, .40)); a.add(fuse(eye, flip(eye, .02)), '#1a0d08', .044, .006); a.add(fuse(disc(-.11, .385, .032), disc(.15, .385, .032)), '#ffe000', .050, .004, 1.2); a.add(fuse(line([(-.28, .545), (-.02, .425)], .035), line([(.32, .545), (.06, .425)], .035)), '#1a0d08', .050, .006)
    beak = blob((-.10, .30), (.02, .36), (.14, .30), (.10, .19), (.02, .13), (-.06, .19)); a.add(beak.buffer(.02), '#1a0d08', .044, .010); a.add(beak, '#ff9a0a', .054, .022, .6); a.add(curve([(-.07, .255), (.02, .225), (.11, .255)], .016), '#1a0d08', .076, .003); a.add(fuse(disc(-.02, .10, .045, .07), disc(.07, .10, .045, .07)), '#e0231a', .046, .014, .5); return a
@logo('CLUCKIN’ HELL')
def l():
    a = Art(); mv = lambda i, n: (0, .05 * math.sin(i * 2.1), 5 * math.sin(i * 1.7 + 1), 1 + .06 * math.cos(i * 1.9)); g = fuse(*letters('CLUCKIN’', 'luckiest-guy', .47, 0, .43, .02, mv)); h = fuse(*letters('HELL', 'luckiest-guy', .40, .45, .02, .06, lambda i, n: (0, .03 * math.cos(i * 2), 4 * math.cos(i * 2.3), 1.05)))
    w = g.bounds[2]; fl = fuse(*[flame(h.bounds[0] + .1 + i * .19, .26, .34 + .10 * (i % 2), .22) for i in range(6)]); a.sign(g, '#ffe600', '#a07800', .055, edge='#1a0d08', edgew=.055, drop=(.03, -.04), dropc='#1a0d08', glow=1.1); a.sign(h, '#ff3a1a', '#6a1008', .05, edge='#fff3c0', edgew=.045, glow=1.2, z=.03); a.put(MARK['CLUCKIN’ HELL'](), 1.05, -w - .55, .0); return a

@mark('THE MUNCH BOX')
def m():
    a = Art(); b = poly((-.34, .06), (.34, .06), (.44, .56), (-.44, .56)); a.add(b, '#fff', 0, .024, .4, '#b0a090'); a.add(poly((-.02, .06), (.34, .06), (.44, .56), (.0, .56)), '#ffe9d0', .024, .003, .3); f = fuse(poly((-.44, .56), (-.52, .70), (-.10, .64), (.0, .56)), poly((.44, .56), (.52, .70), (.10, .64), (0, .56))); a.add(f, '#ffd9b0', .010, .018, .4)
    a.add(fuse(*[rbox(-.26 + i * .115, .55, -.18 + i * .115, .80 + .07 * (i % 2), .012) for i in range(5)]), '#ffc21a', -.0, .012, .8); a.add(fuse(disc(-.13, .36, .045), disc(.13, .36, .045)), '#1a1a1a', .027, .006); mth = blob((-.21, .25), (0, .22), (.21, .25), (.15, .12), (0, .085), (-.15, .12)); a.add(mth, '#1a1a1a', .027, .005); a.add(poly((-.15, .236), (.15, .236), (.12, .20), (-.12, .20)), '#fff', .032, .004, .5); a.add(disc(0, .115, .07, .028), '#ff5a3a', .032, .004, .5); return a
@logo('THE MUNCH BOX')
def l():
    a = Art(); g = text('munch', 'chango', .50, 0, .34, 'l'); w = g.bounds[2]; top = g.bounds[3]; bite = fuse(disc(w - .02, .80, .12), disc(w - .17, .90, .09), disc(w + .06, .66, .09)); g = g.difference(bite); a.sign(g, '#ffffff', '#c8b8a8', .055, edge='#7a200a', edgew=.05, drop=(.03, -.04), dropc='#5a1606', glow=1.05)
    a.add(fuse(disc(w + .06, .83, .030), disc(w + .15, .76, .022), disc(w + .13, .90, .018)), '#ffffff', 0, .02, 1); r = rbox(w * .42, .04, w * .98, .27, .06); a.add(r, '#ffc21a', .012, .022, .9); a.add(text('BOX', 'chango', .135, w * .70, .088, 'c', .2), '#7a200a', .034, .012); a.sign(text('THE', 'chango', .14, .02, .09, 'l', .1), '#ffc21a', None, .02, glow=.9); a.put(MARK['THE MUNCH BOX'](), 1.12, -.66, -.02); return a

# ---------------------------------------------------------------- phones, vapes, cash
@mark('CURRUPTYS')
def m():
    a = Art(); b = rbox(-.30, .02, .30, .98, .08); sl = [(0, .24, 0), (.24, .40, .09), (.40, .66, -.05), (.66, .78, .07), (.78, 1.1, 0)]
    cut = lambda g, e=0: fuse(*[move(g.intersection(box(-2, y0, 2, y1)), dx + e) for y0, y1, dx in sl]); a.add(cut(b, -.035), '#22e0ff', 0, .008, 1.1); a.add(cut(b, .035), '#ffd200', .002, .010, 1.1); a.add(cut(b), '#1a0828', .010, .018, 0); a.add(cut(rbox(-.245, .13, .245, .90, .03)), '#7a35d0', .028, .004, .7)
    c = ring(0, .52, .185, .062).difference(box(.02, .44, .4, .60)); a.add(cut(c), '#fff', .032, .012, 1.3); a.add(fuse(rbox(-.05, .055, .05, .085, .012)), '#fff', .028, .004, .4); return a
@logo('CURRUPTYS')
def l():
    a = Art(); g = text('curruptys', 'russo-one', .62, 0, .16, 'l', .015); w = g.bounds[2]; sl = [(-1, .22, 0), (.22, .335, .055), (.335, .47, 0), (.47, .53, -.075), (.53, .69, 0), (.69, .755, .045), (.755, 2, 0)]; cut = lambda q, e=0: fuse(*[move(q.intersection(box(-2, y0, 20, y1)), dx * (1.8 if e else 1) + e) for y0, y1, dx in sl])
    a.add(cut(g, -.03), '#22e0ff', 0, .010, 1.3); a.add(cut(g, .03), '#ffd200', .002, .012, 1.3); a.add(cut(g), '#ffffff', .012, .045, 1.15, '#8a7aa0'); px = [(w + .10, .20, .06), (w + .20, .33, .045), (w + .12, .48, .035), (w + .30, .22, .03), (w + .25, .52, .05), (w + .36, .40, .022)]
    a.add(fuse(*[box(x, y, x + s, y + s) for x, y, s in px[::2]]), '#22e0ff', 0, .02, 1.3); a.add(fuse(*[box(x, y, x + s, y + s) for x, y, s in px[1::2]]), '#ffd200', 0, .02, 1.3); a.put(MARK['CURRUPTYS'](), 1.0, -.52, 0); return a

@mark('PUFF & CONNECT')
def m():
    a = Art(); c = fuse(disc(-.24, .30, .17), disc(.02, .38, .24), disc(.27, .28, .15), rbox(-.40, .13, .41, .33, .09)); a.add(c.buffer(.03), '#0a4448', 0, .012); a.add(c, '#ffffff', .012, .024, .9, '#a8c8c8')
    for i, r in enumerate((.12, .22, .32)): w = ring(.02, .52, r, .062).intersection(poly((.02, .52), (.02 - 1, 1.55), (.02 + 1, 1.55))); a.add(w, ('#ff3d6e', '#ff7a4a', '#ffc23a')[i], .012, .024, 1.3)
    a.add(disc(.02, .50, .05), '#ff3d6e', .036, .012, 1.3); a.add(curve([(-.22, .24), (-.12, .19), (0, .235), (.13, .19), (.26, .24)], .035), '#13a3a8', .036, .008, .7); return a
@logo('PUFF & CONNECT')
def l():
    a = Art(); p = text('puff', 'righteous', .52, 0, .27, 'l'); w = p.bounds[2]; am = text('&', 'pacifico', .40, w + .06, .28, 'l'); x = am.bounds[2]; c = text('connect', 'righteous', .52, x + .06, .27, 'l'); a.sign(fuse(p, c), '#ffffff', '#86b8ba', .05, halo='#ff9ab4', glow=1.1); a.sign(am, '#ff3d6e', '#7a1230', .05, glow=1.3)
    e = c.bounds[2]; a.add(fuse(line([(e - .02, .13), (.35, .13)], .022), disc(.33, .13, .035), line([(e - .5, .13), (e - .42, .06), (e - .1, .06)], .018), disc(e - .08, .06, .028)), '#ffc23a', 0, .014, 1.2); a.put(MARK['PUFF & CONNECT'](), 1.08, -.62, .02); return a

@mark('CASH DEGENERATOR')
def m():
    a = Art(); a.add(disc(0, .5, .40), '#1a1a1a', 0, .02); a.add(disc(0, .5, .335), '#ffd200', .02, .014, .7, '#8a7000'); a.add(text('£', 'archivo-black' if 0 else 'alfa-slab-one', .40, 0, .30), '#1a1a1a', .034, .014)
    for s in (0, 180): r = ring(0, .5, .50, .075); q = r.intersection(poly((0, .5), *[(2 * math.cos(math.radians(t)), .5 + 2 * math.sin(math.radians(t))) for t in range(18, 141, 10)])); h = poly((.36, .64), (.60, .70), (.52, .50)) ; h = turn(poly((.35, .52), (.585, .52), (.4675, .33)), 12, (0, .5)); a.add(turn(fuse(q, h), s, (0, .5)), '#d8141e', .004, .024, .7)
    drip = fuse(blob((-.16, .16), (-.12, .05), (-.08, .16)), blob((.0, .13), (.035, -.04), (.07, .13)), blob((.13, .17), (.16, .08), (.19, .19))); a.add(drip, '#ffd200', .018, .012, .7); return a
@logo('CASH DEGENERATOR')
def l():
    a = Art(); c = text('CASH', 'rubik-mono-one', .46, 0, .46, 'l', -.02); w = c.bounds[2]; d = text('DEGENERATOR', 'rubik-mono-one', .3, 0, .09, 'l', -.04); d = af.scale(d, w * 1.42 / d.bounds[2], 1, origin=(0, 0)); a.sign(c, '#1a1a1a', '#000', .05, glow=0, edge='#fff8d0', edgew=.034, halo='#fff2a0', far=.16); a.layers[1]['glow'] = 1.2; r = poly((-.06, .02), (d.bounds[2] + .10, .02), (d.bounds[2] + .02, .405), (-.06, .405)); a.add(r, '#d8141e', 0, .022, .9); a.add(d, '#ffffff', .022, .024, 1.1)
    x = w + .14; arrows = fuse(*[poly((x + i * .20, .50), (x + .10 + i * .20, .50), (x + .22 + i * .20, .69), (x + .10 + i * .20, .88), (x + i * .20, .88), (x + .12 + i * .20, .69)) for i in range(3)]); a.add(arrows, '#d8141e', 0, .024, .9); a.put(MARK['CASH DEGENERATOR'](), 1.06, -.66, -.03); return a

@mark('POUNDTOWN')
def m():
    a = Art(); sky = fuse(box(-.50, .10, -.32, .46), poly((-.54, .46), (-.28, .46), (-.41, .60)), box(.30, .10, .50, .52), poly((.26, .52), (.54, .52), (.40, .67)), box(-.30, .10, -.18, .70), box(.17, .10, .28, .60)); a.add(sky, '#8a0e12', 0, .012, .2); a.add(fuse(*[box(x, y, x + .035, y + .05) for x, y in ((-.46, .30), (-.39, .30), (-.46, .18), (-.27, .55), (-.27, .42), (.34, .36), (.42, .36), (.34, .22), (.42, .22), (.21, .45))]), '#ffe600', .012, .004, 1.2)
    a.add(disc(0, .48, .34), '#fff', .010, .012, .5); a.add(disc(0, .48, .31), '#ffe600', .022, .016, .9, '#a08800'); a.add(text('£1', 'bowlby-one', .30, -.005, .33, 'c', -.03), '#d81e1e', .038, .016, .5); a.add(rbox(-.56, .04, .56, .12, .02), '#ffe600', .0, .022, .9); return a
@logo('POUNDTOWN')
def l():
    a = Art(); p = text('P', 'bowlby-one', .60, 0, .20, 'l'); x = p.bounds[2] + .33; r = text('UNDTOWN', 'bowlby-one', .60, x + .32, .20, 'l', -.01); g = fuse(p, r); a.sign(g, '#ffe600', '#a08800', .06, edge='#8a0e12', edgew=.045, drop=(.03, -.04), dropc='#6a080c', glow=1.15); a.add(disc(x, .50, .355), '#8a0e12', .006, .016); a.add(disc(x, .50, .31), '#fff', .022, .03, 1.1, '#999'); a.add(ring(x, .50, .285, .025), '#d81e1e', .052, .004, .6); a.add(text('£1', 'bowlby-one', .25, x - .005, .375, 'c', -.03), '#d81e1e', .052, .014, .7)
    w = r.bounds[2]; roofs = fuse(*[poly((q, .04), (q, .10 + .03 * (i % 3)), (q + .11, .16 + .03 * (i % 3)), (q + .22, .10 + .03 * (i % 3)), (q + .22, .04)) for i, q in enumerate([k * .24 for k in range(int(w / .24))])]).intersection(box(0, 0, w, .19)); a.add(roofs, '#8a0e12', 0, .010); return a

# ---------------------------------------------------------------- clothes, homes, the rest of the high street
@mark('PRIMEARK')
def m():
    a = Art(); hull = blob((-.46, .36), (-.30, .33), (0, .315), (.30, .33), (.46, .36), (.36, .14), (.22, .07), (0, .05), (-.22, .07), (-.36, .14)); a.add(hull, '#fff', 0, .024, 1); a.add(fuse(box(-.24, .335, .24, .50), poly((-.30, .50), (.30, .50), (.19, .62), (-.19, .62))), '#fff', 0, .024, 1); a.add(fuse(box(-.17, .37, -.09, .46), box(-.04, .37, .04, .46), box(.09, .37, .17, .46)), '#0a7ac2', .024, .003)
    a.add(fuse(curve([(-.34, .20), (-.17, .23), (0, .20), (.17, .23), (.34, .20)], .022)), '#0a7ac2', .024, .003); hook = curve([(0, .70), (0, .755), (.055, .80), (.06, .865), (0, .90), (-.05, .865)], .034); a.add(fuse(hook, line([(-.30, .62), (0, .715), (.30, .62)], .034)), '#fff', 0, .024, 1); a.add(curve([(-.50, .02), (-.33, .05), (-.17, .0), (0, .04), (.17, .0), (.33, .05), (.50, .02)], .034), '#fff', 0, .02, .9); return a
@logo('PRIMEARK')
def l():
    a = Art(); g = text('primeark', 'poppins:700', .60, 0, .235, 'l', -.03); a.sign(g, '#ffffff', '#b8c8d4', .055, halo='#d8f0ff', glow=1.1, far=.16); a.put(MARK['PRIMEARK'](), .86, -.55, .08); return a

@mark('JD STREETS')
def m():
    a = Art(); s = blob((-.40, .90), (0, .96), (.40, .90), (.42, .50), (.30, .22), (0, .02), (-.30, .22), (-.42, .50)); s = poly((-.42, .92), (.42, .92), (.42, .42), (.26, .16), (0, .02), (-.26, .16), (-.42, .42)).buffer(.02); a.add(s, '#ffffff', 0, .02, .9, '#777'); a.add(s.buffer(-.045), '#101012', .02, .006); a.add(text('jd', 'racing-sans-one', .46, -.02, .20), '#ffffff', .026, .02, 1.1)
    a.add(fuse(line([(-.24, .70), (-.27, .86), (-.12, .765), (0, .90), (.12, .765), (.27, .86), (.24, .70), (-.24, .70)], .034)), '#f5c400', .026, .016, 1.3); return a
@logo('JD STREETS')
def l():
    a = Art(); j = text('jd', 'racing-sans-one', .60, 0, .22, 'l'); s = text('streets', 'racing-sans-one', .60, j.bounds[2] + .13, .22, 'l'); a.sign(j, '#f5c400', '#6a5400', .055, halo='#ffdf70', glow=1.2, far=.16); a.sign(s, '#ffffff', '#888', .055, halo='#e8f0ff', glow=1.15, far=.16); w = s.bounds[2]
    a.add(fuse(poly((-.06, .06), (w - .1, .06), (w - .05, .115), (-.02, .115)), poly((w - .04, .06), (w + .06, .06), (w + .11, .115), (w + .01, .115)), poly((w + .12, .06), (w + .16, .06), (w + .21, .115), (w + .17, .115))), '#f5c400', 0, .02, 1); a.put(MARK['JD STREETS'](), 1.04, -.60, -.02); return a

@mark('CARPETWRONG')
def m():
    a = Art(); run = poly((-.05, .10), (.52, .10), (.40, .34), (-.05, .34)); a.add(run, '#ffd200', 0, .014, .6); a.add(fuse(*[poly((x, .14), (x + .05, .14), (x + .02, .30), (x - .02, .30)) for x in (.10, .22, .34)]), '#fff', .014, .004, .6); a.add(fuse(*[rbox(.50 - .01 * i, .10 + i * .045, .57 - .01 * i, .122 + i * .045, .008) for i in range(5)]), '#ffd200', 0, .01, .6)
    a.add(disc(-.14, .40, .32), '#fff', .010, .03, .8, '#8a1010'); a.add(fuse(*[ring(-.14, .40, r, .038) for r in (.29, .215, .14, .065)]), '#b3000e', .04, .006, .4); a.add(fuse(line([(-.02, .80), (.12, .94)], .05), line([(.12, .80), (-.02, .94)], .05)), '#ffd200', .0, .02, 1); return a
@logo('CARPETWRONG')
def l():
    a = Art(); c = text('CARPET', 'lilita-one', .40, 0, .52, 'l', .02); w = c.bounds[2]; mv = lambda i, k: [(0, 0, -5, 1), (.02, -.04, 8, 1), (.03, .05, -14, 1), (.05, .0, 180, 1), (.09, -.08, 22, 1)][i]; ls = letters('WRONG', 'lilita-one', .42, w / 2, .05, .05, mv); st = dict(glow=1.1, drop=(.026, -.034), dropc='#8a0008', edge='#8a0008', edgew=.028)
    a.sign(c, '#ffffff', '#c0a0a0', .05, **st); a.sign(fuse(*ls), '#ffd200', '#8a7000', .05, **st); a.put(MARK['CARPETWRONG'](), 1.05, -.66, -.02); return a

@mark('WRONGMOVE')
def m():
    a = Art(); h = fuse(poly((-.42, .52), (0, .06), (.42, .52), (.32, .52), (.32, .92), (-.32, .92), (-.32, .52)), box(.14, .10, .26, .34)); a.add(h, '#f2c230', 0, .026, 1.1, '#6a5000'); a.add(fuse(box(-.085, .60, .085, .925), rbox(-.24, .60, -.14, .74, .01), rbox(.14, .60, .24, .74, .01)), '#24272c', .026, .004); arrow = fuse(curve([(-.50, .30), (-.40, .10), (-.18, .0)], .05), poly((-.20, .09), (-.20, -.10), (-.05, -.02))); a.add(arrow, '#ffffff', 0, .022, 1.1); return a
@logo('WRONGMOVE')
def l():
    a = Art(); g = text('wrong', 'fredoka:600', .58, 0, .24, 'l', -.01); w = g.bounds[2]; h = text('move', 'fredoka:600', .58, w + .04, .24, 'l', -.01); a.sign(g, '#f2c230', '#7a5c00', .05, halo='#ffe08a', glow=1.1, far=.15); a.sign(h, '#ffffff', '#8a8a8a', .05, halo='#ffffff', glow=1.1, far=.15); a.put(MARK['WRONGMOVE'](), .92, -.56, .05); return a

@mark('LADSBROKE')
def m():
    a = Art(); u = ring(0, .52, .42, .17).difference(poly((-.22, .0), (.22, .0), (.12, .5), (-.12, .5))); u = fuse(u, turn(rbox(-.36, .04, -.10, .15, .02), -8, (-.2, .1)), turn(rbox(.10, .04, .36, .15, .02), 8, (.2, .1))); a.add(u, '#ffffff', 0, .028, 1, '#999'); a.add(fuse(*[disc(math.cos(math.radians(t)) * .335, .52 + math.sin(math.radians(t)) * .335, .032) for t in (-30, 8, 48, 132, 172, 210)]), '#c8102e', .028, .003)
    c = disc(0, .50, .15); a.add(c.difference(line([(-.03, .68), (.03, .56), (-.04, .47), (.02, .32)], .03)), '#ffd200', .006, .02, 1); a.add(fuse(disc(.05, .24, .03), disc(-.03, .15, .022), disc(.03, .08, .016)), '#ffd200', 0, .014, 1); return a
@logo('LADSBROKE')
def l():
    a = Art(); g = text('LADSBROKE', 'fugaz-one', .56, 0, .27, 'l', -.01); w = g.bounds[2]; a.sign(g, '#ffffff', '#c89098', .055, glow=1.15, edge='#8a0a1e', edgew=.03); a.add(fuse(*[poly((x, .08), (x + L, .08), (x + L + .05, .17), (x + .05, .17)) for x, L in ((-.02, w * .74), (w * .77, .22), (w * .77 + .28, .12), (w * .77 + .46, .06))]), '#ffd200', 0, .02, 1); a.put(MARK['LADSBROKE'](), .98, -.56, .02); return a

@mark('DEBT365')
def m():
    a = Art(); a.add(disc(0, .5, .48), '#ffe600', 0, .022, .9, '#7a6e00'); a.add(disc(0, .5, .42), '#12401f', .022, .006); a.add(text('365', 'passion-one:700', .34, 0, .44), '#ffffff', .028, .018, 1.1); a.add(fuse(line([(-.28, .36), (-.12, .24), (-.02, .31), (.17, .15)], .042), poly((.10, .12), (.245, .10), (.20, .235))), '#ff3a2a', .028, .014, 1.2); return a
@logo('DEBT365')
def l():
    a = Art(); d = text('debt', 'passion-one:700', .66, 0, .20, 'l'); w = d.bounds[2]; t = text('365', 'passion-one:700', .66, w + .07, .20, 'l'); a.sign(d, '#ffffff', '#8ab09a', .055, glow=1.15, halo='#c8ffd8'); a.sign(t, '#ffe600', '#7a6e00', .055, glow=1.2, halo='#fff49a'); e = t.bounds[2]
    a.add(fuse(line([(e + .16, .84), (e + .40, .56), (e + .52, .66), (e + .84, .27)], .055, 'flat'), poly((e + .72, .24), (e + .95, .15), (e + .92, .40))), '#ff3a2a', .0, .026, 1.3); a.add(line([(-.02, .09), (e + .95, .09)], .025), '#ffe600', 0, .014, 1); return a

@mark('NAILED IT')
def m():
    a = Art(); b = fuse(rbox(-.20, .04, .20, .44, .09), rbox(-.09, .42, .09, .52, .01)); a.add(b.buffer(.028), '#ffffff', 0, .012, .7); a.add(b, '#ff2e92', .012, .026, .9); a.add(rbox(-.14, .10, -.08, .36, .03), '#ff9ccf', .038, .004, .9); a.add(blob((-.10, .50), (.10, .50), (.075, .92), (.0, .99), (-.075, .92)), '#1d1020', .012, .028, 0, shine=.8); a.add(rbox(-.05, .56, -.02, .88, .012), '#7a6a80', .040, .002); a.add(fuse(spark(.31, .74, .13), spark(-.29, .62, .09), spark(.27, .44, .06)), '#fff', 0, .016, 1.4); return a
@logo('NAILED IT')
def l():
    a = Art(); g = text('Nailed it', 'yellowtail', .66, 0, .22, 'l'); w = g.bounds[2]; a.halo(g, '#ff7ac0', .20, 1.8); a.add(g.buffer(.012), '#ff4fa8', .004, .012, 1.6); a.add(g.buffer(-.014), '#ffffff', .016, .022, 1.7); a.add(fuse(curve([(.10, .10), (w * .4, .15), (w * .8, .09), (w + .10, .17)], .026)), '#fff', 0, .014, 1.4); a.put(MARK['NAILED IT'](), 1.0, -.42, 0); return a

@mark('PEAKY BARBERS')
def m():
    a = Art(); gold = '#d9b65a'
    for s in (1, -1):
        hd = blob((-.045, -.02), (.045, -.02), (.055, .40), (.03, .46), (-.03, .46), (-.05, .40)); bl = poly((-.05, .44), (.05, .44), (.065, .84), (-.05, .76)); o = (0, .30); a.add(turn(bl, 44 * s, o), '#e8edf2', .008 * (s > 0), .014, .7, shine=.85); a.add(turn(hd, 44 * s, o), '#b3202c', .008 * (s > 0), .018, .5); a.add(fuse(turn(disc(0, .43, .02), 44 * s, o), turn(disc(0, .04, .02), 44 * s, o)), gold, .026, .004, .6)
    cap = blob((-.36, .70), (-.32, .82), (-.16, .92), (.08, .94), (.28, .85), (.37, .72), (.35, .63), (.10, .655), (-.16, .63), (-.32, .64)); a.add(cap.buffer(.018), gold, .024, .010, .8); a.add(cap, '#4a5570', .034, .024, .3); pk = blob((-.36, .66), (-.14, .65), (.06, .67), (.02, .585), (-.18, .54), (-.40, .565), (-.45, .61)); a.add(pk.buffer(.012), gold, .050, .006, .8); a.add(pk, '#2a3348', .056, .016, .2); a.add(fuse(curve([(-.02, .94), (-.10, .82), (-.10, .67)], .010), curve([(.02, .94), (.12, .82), (.13, .67)], .010), curve([(.0, .94), (.26, .83), (.32, .67)], .010), disc(.0, .945, .022)), gold, .058, .004, .6); return a
@logo('PEAKY BARBERS')
def l():
    a = Art(); p = text('PEAKY', 'rye', .44, 0, .48, 'c', .05); p = bend(p, .06); b = text('BARBERS', 'rye', .24, 0, .12, 'c', .22); a.sign(p, '#e8c878', '#6a4a14', .034, edge='#0e1626', edgew=.022, drop=(.02, -.028), dropc='#7a1620', glow=.85); a.sign(b, '#ffffff', '#8a8a92', .026, glow=.7); w = max(p.bounds[2], b.bounds[2]); q = b.bounds
    a.add(fuse(*[line([(s * (q[2] + .07), .24), (s * (w + .05), .24)], .016) for s in (1, -1) if w > q[2] + .1]), '#e8c878', 0, .012, .6)
    for s in (-1, 1):
        x = s * (w + .24); pole = rbox(x - .075, .14, x + .075, .86, .02); a.add(pole, '#fff', 0, .03, 1); st = fuse(*[poly((x - .2, y), (x + .2, y + .16), (x + .2, y + .23), (x - .2, y + .07)) for y in (0, .18, .36, .54, .72)]); a.add(st.intersection(pole), '#c8102e', .030, .003, 1.1); a.add(move(st, 0, .09).intersection(pole).difference(st), '#1f3a8a', .030, .003, 1.1); a.add(fuse(rbox(x - .10, .07, x + .10, .15, .03), rbox(x - .10, .85, x + .10, .93, .03), disc(x, .96, .05)), '#e8c878', 0, .036, .5, shine=.7)
    a.put(MARK['PEAKY BARBERS'](), .98, -w - .85, .0); return a

@mark('BOOZE BROTHERS')
def m():
    a = Art()
    for x, k, g in ((-.17, 1.0, '#1f5a2a'), (.17, .90, '#5a3210')):
        b = blob((-.13, .04), (.13, .04), (.135, .50), (.10, .62), (.045, .70), (.042, .93), (-.042, .93), (-.045, .70), (-.10, .62), (-.135, .50)); b = move(size(b, k, (0, .04)), x); a.add(b.buffer(.018), '#fff', 0, .010, .5); a.add(b, g, .010, .026, .5, shine=.8); a.add(move(size(rbox(-.115, .12, .115, .36, .01), k, (0, .04)), x), '#ffd200', .036, .004, .8); a.add(move(size(rbox(-.05, .90, .05, .985, .01), k, (0, .04)), x), '#c8102e', .012, .028, .4)
        s = fuse(rbox(-.135, .43, -.015, .53, .02), rbox(.015, .43, .135, .53, .02), rbox(-.15, .495, .15, .53, .006)); a.add(move(size(s, k, (0, .04)), x), '#0a0a0a', .040, .010, 0, shine=.9); a.add(move(size(curve([(-.05, .25), (0, .215), (.05, .25)], .016), k, (0, .04)), x), '#1a1a1a', .040, .003)
    return a
@logo('BOOZE BROTHERS')
def l():
    a = Art(); b = text('BOOZE', 'staatliches', .52, 0, .42, 'l', .02); w = b.bounds[2]; c = text('BROTHERS', 'staatliches', .30, 0, .06, 'l', .02); c = af.scale(c, w / c.bounds[2], 1, origin=(0, 0)); a.sign(b, '#ffd200', '#7a6400', .05, edge='#0d3018', edgew=.032, glow=1.15); a.sign(c, '#ffffff', '#8ab09a', .035, glow=1.0, edge='#0d3018', edgew=.022)
    st = disc(w + .52, .50, .43); a.add(Polygon([(w + .52 + math.cos(i * math.pi / 20) * (.47 if i % 2 else .42), .5 + math.sin(i * math.pi / 20) * (.47 if i % 2 else .42)) for i in range(40)]), '#c8102e', 0, .02, .9); a.add(text('BEERS', 'staatliches', .19, w + .52, .62), '#fff', .02, .012, 1); a.add(text('WINES', 'staatliches', .19, w + .52, .40), '#ffd200', .02, .012, 1); a.add(text('SPIRITS', 'staatliches', .15, w + .52, .22), '#fff', .02, .012, 1); a.put(MARK['BOOZE BROTHERS'](), 1.02, -.50, 0); return a

@mark('WEATHERSPOONS')
def m():
    a = Art(); g = '#e8c36a'; c = fuse(disc(-.20, .66, .15), disc(.03, .73, .20), disc(.24, .64, .14), rbox(-.34, .52, .37, .68, .07)); a.add(c, '#ffffff', 0, .022, .6)
    for x, t in ((-.20, 14), (.02, 0), (.24, -14)): s = fuse(disc(0, .10, .062, .085), rbox(-.014, .15, .014, .47, .01)); a.add(turn(move(s, x), t, (x, .47)), g, .0, .02, .7, shine=.8)
    a.add(poly((.03, .60), (-.09, .39), (.0, .40), (-.05, .24), (.12, .45), (.03, .44), (.10, .60)), '#ffd23a', .020, .016, 1.3); return a
@logo('WEATHERSPOONS')
def l():
    a = Art(); g = text('Weatherspoons', 'abril-fatface', .52, 0, .30, 'l', .01); w = g.bounds[2]; a.sign(g, '#e8c36a', '#5a4010', .034, edge='#0c1628', edgew=.02, drop=(.02, -.026), dropc='#0c1628', glow=.8); a.add(fuse(line([(0, .11), (w * .30, .11)], .014), line([(w * .70, .11), (w, .11)], .014)), '#e8c36a', 0, .012, .5); a.add(text('FREE HOUSE', 'cinzel:700', .10, w / 2, .06, 'c', .28), '#ffffff', 0, .014, .6); a.put(MARK['WEATHERSPOONS'](), 1.0, -.52, .04); return a

@mark('STASH CONVERTERS')
def m():
    a = Art(); a.add(disc(0, .5, .47), '#ffd200', 0, .024, .9, '#7a6400'); a.add(ring(0, .5, .42, .018), '#6b2d82', .024, .003); a.add(text('£', 'alfa-slab-one', .30, 0, .56), '#6b2d82', .024, .014); h = blob((0, .46), (.10, .50), (.22, .43), (.34, .50), (.30, .34), (.16, .30), (.04, .36), (0, .40)); a.add(fuse(h, flip(h)), '#2a0f34', .024, .020); return a
@logo('STASH CONVERTERS')
def l():
    a = Art(); g = text('stash', 'paytone-one', .50, 0, .42, 'l'); w = g.bounds[2]; c = text('CONVERTERS', 'league-spartan:800', .20, w / 2, .10, 'c', .04, wide=w); a.sign(g, '#ffffff', '#b0a0b8', .055, glow=1.15, edge='#2a0f34', edgew=.03); a.add(rbox(-.02, .05, w + .02, .345, .04), '#ffd200', 0, .018, .9); a.add(c, '#6b2d82', .018, .012); a.put(MARK['STASH CONVERTERS'](), 1.0, -.58, 0)
    ar = lambda x, y, s: fuse(line([(x, y), (x + s * .42, y)], .05), poly((x + s * .38, y + .11), (x + s * .38, y - .11), (x + s * .58, y))); a.add(fuse(ar(w + .14, .66, 1), ar(w + .72, .34, -1)), '#ffd200', 0, .024, 1); return a

@mark('SOFA SO GOOD')
def m():
    a = Art(); b = rbox(-.34, .34, .34, .74, .13); arms = fuse(rbox(-.48, .16, -.27, .54, .09), rbox(.27, .16, .48, .54, .09)); seat = rbox(-.32, .16, .32, .42, .05); a.add(fuse(rbox(-.36, .04, -.30, .20, .01), rbox(.30, .04, .36, .20, .01)), '#7a4a1a', 0, .014); a.add(b, '#f2b134', 0, .020, .8); a.add(arms, '#ffc85a', .008, .030, .9); a.add(seat, '#ffd98a', .006, .026, .9); a.add(fuse(disc(-.12, .60, .038), disc(.12, .60, .038)), '#2a4a3a', .020, .006); a.add(curve([(-.13, .33), (0, .255), (.13, .33)], .030), '#2a4a3a', .032, .005); return a
@logo('SOFA SO GOOD')
def l():
    a = Art(); g = text('sofa so good', 'paytone-one', .54, 0, .27, 'l', -.01); a.sign(g, '#f4efe0', '#8a9a88', .055, glow=1.1, halo='#ffe8b0', far=.16); w = g.bounds[2]; a.add(curve([(w * .20, .10), (w * .5, .02), (w * .80, .10)], .040), '#f2b134', 0, .022, 1.1); a.put(MARK['SOFA SO GOOD'](), 1.0, -.60, .05); return a

def hazard(x0, y0, x1, y1, n=9):
    b = box(x0, y0, x1, y1); s = (x1 - x0) / n; return b, fuse(*[poly((x0 + i * s, y0), (x0 + (i + .5) * s, y0), (x0 + (i + .5) * s + (y1 - y0), y1), (x0 + i * s + (y1 - y0), y1)) for i in range(-1, n + 1)]).intersection(b)
@mark('BODGIT & SONS')
def m():
    a = Art(); a.add(poly((0, 1.0), (.56, .02), (-.56, .02)).buffer(.03), '#1a1a1a', 0, .016); a.add(poly((0, .90), (.46, .09), (-.46, .09)).buffer(.02), '#ffd200', .016, .010, .8)
    n = fuse(curve([(-.10, .16), (-.09, .32), (-.02, .42), (.08, .46), (.10, .56)], .055), turn(rbox(.02, .55, .18, .60, .012), -14, (.1, .57)), poly((-.13, .18), (-.07, .18), (-.105, .09))); a.add(n, '#1a1a1a', .026, .014); a.add(fuse(line([(.20, .42), (.29, .46)], .025), line([(.18, .32), (.29, .30)], .025), line([(-.19, .42), (-.26, .47)], .025)), '#d8141e', .026, .008, .4); return a
def bodgit(second):
    a = Art(); b = text('BODGIT', 'black-ops-one', .50, 0, .42, 'l'); a.halo(b, '#fff0c0', .12, 1.4); w = b.bounds[2]; bx, hz = hazard(-.02, .04, w + .02, .31, 11); s = text(second, 'black-ops-one', .22, w / 2, .065, 'c', .06, wide=w * .92); a.add(b, '#1a1a1a', 0, .045, 0); a.add(rbox(-.02, .02, w + .02, .335, .02), '#1a1a1a', 0, .02); a.add(s, '#ffd200', .02, .014, 1.1); q, hz = hazard(w + .10, .04, w + .34, .92, 1); st = fuse(*[poly((w + .10, y), (w + .40, y + .20), (w + .40, y + .34), (w + .10, y + .14)) for y in (-.26, .02, .30, .58, .86)]).intersection(q); a.add(q, '#ffd200', 0, .014, .8); a.add(st, '#1a1a1a', .014, .003); a.put(MARK['BODGIT & SONS'](), .98, -.62, 0); return a
@logo('BODGIT & SONS')
def l(): return bodgit('& SONS')
@logo('BODGIT & SCARPER')
def l(): return bodgit('& SCARPER')

@mark('THE GRAND GAMBLE')
def m():
    a = Art(); g = '#ffd75a'
    for t, x, c, s in ((20, -.13, '#fff', 'A'), (-14, .10, '#fff', 'K')): r = turn(move(rbox(-.21, .10, .21, .74, .035), x), t, (x, .3)); a.add(r, c, .0 + .012 * (t < 0), .012, .8); a.add(turn(move(text(s, 'abril-fatface', .15, -.12, .54), x), t, (x, .3)), '#1a1a1a' if s == 'K' else '#c8102e', .013 + .012 * (t < 0), .003); p = fuse(blob((0, .24), (.11, .38), (.10, .47), (.04, .485), (0, .44), (-.04, .485), (-.10, .47), (-.11, .38))) if s == 'A' else fuse(blob((0, .56), (.12, .40), (.09, .32), (.02, .34), (.05, .24), (-.05, .24), (-.02, .34), (-.09, .32), (-.12, .40))); a.add(turn(move(p, x), t, (x, .3)), '#c8102e' if s == 'A' else '#1a1a1a', .013 + .012 * (t < 0), .003, .3)
    a.add(fuse(poly((-.24, .78), (.24, .78), (.30, 1.0), (.12, .88), (0, 1.05), (-.12, .88), (-.30, 1.0))), g, .02, .022, 1); return a
@logo('THE GRAND GAMBLE')
def l():
    a = Art(); g = text('GRAND', 'limelight', .33, 0, .45, 'l', .05); q = text('THE', 'limelight', .075, g.bounds[2] / 2, .825, 'c', .5); h = text('GAMBLE', 'limelight', .30, g.bounds[2] / 2, .11, 'c', .05); w = max(g.bounds[2], h.bounds[2]); f = rbox(min(0, h.bounds[0]) - .17, .01, w + .17, .99, .10); a.add(f, '#1a0508', 0, .012); a.add(f.difference(f.buffer(-.055)), '#c8102e', .012, .022, .9); a.sign(fuse(g, h, q), '#ffd75a', '#6a4a08', .045, z=.012, glow=1.3, halo='#ffb85a', far=.10); L = f.buffer(-.027).exterior; n = int(L.length / .115)
    a.add(fuse(*[Point(L.interpolate(i / n * L.length)).buffer(.022, quad_segs=2) for i in range(n)]), '#fff2c0', .034, .014, 2.0); a.put(MARK['THE GRAND GAMBLE'](), .98, f.bounds[0] - .46, 0); a.put(MARK['THE GRAND GAMBLE'](), .98, f.bounds[2] + .46, 0); return a

@mark('INK & IRON')
def m():
    a = Art(); an = fuse(ring(0, .88, .10, .045), rbox(-.035, .14, .035, .80, .01), rbox(-.20, .66, .20, .72, .02), ring(0, .40, .36, .075).intersection(box(-.5, .0, .5, .30)), *[flip(q, 0) if s < 0 else q for s in (1, -1) for q in [poly((.24, .30), (.44, .36), (.38, .14))]]); a.add(an.buffer(.018), '#c8102e', 0, .010, .5); a.add(an, '#e8e4d8', .010, .022, .7)
    rb = blob((-.46, .52), (-.20, .44), (.10, .50), (.46, .42), (.44, .56), (.10, .635), (-.20, .575), (-.44, .655)); a.add(rb.buffer(.015), '#141418', .030, .008); a.add(rb, '#c8102e', .038, .012, .7); a.add(turn(text('INK', 'pirata-one', .10, 0, .485, 'c', .15), 4, (0, .53)), '#fff', .050, .004, .9); return a
def ink(sub):
    a = Art(); g = text('Ink & Iron', 'pirata-one', .62, 0, .25 if sub else .19, 'l', .02); w = g.bounds[2]; a.sign(g, '#e8e4d8', '#5a5850', .045, edge='#c8102e', edgew=.018, glow=1.0); 
    if sub: a.add(text(sub, 'cinzel:800', .10, w / 2, .06, 'c', .5), '#c8102e', 0, .014, 1.2)
    a.put(MARK['INK & IRON'](), 1.04, -.56, -.02); return a
@logo('INK & IRON TATTOO')
def l(): return ink('TATTOO')
@logo('INK & IRON')
def l(): return ink('')

# ---------------------------------------------------------------- gyms, kit, motors, gardens
@mark('PUNCH & CRUNCH')
def m():
    a = Art(); g = blob((-.30, .52), (-.24, .78), (0, .90), (.26, .82), (.36, .58), (.30, .36), (.16, .27), (.14, .22), (-.16, .22), (-.18, .32), (-.28, .40)); a.add(g.buffer(.02), '#fff', 0, .012, .8); a.add(g, '#d8141e', .012, .034, .5, shine=.7); a.add(blob((-.30, .52), (-.38, .44), (-.36, .34), (-.24, .32), (-.10, .42), (-.12, .54), (-.22, .56)), '#f0323a', .040, .014, .5, shine=.7); a.add(rbox(-.18, .06, .16, .24, .02), '#fff', .012, .03, .7); a.add(fuse(line([(-.10, .20), (.08, .10)], .02), line([(.08, .20), (-.10, .10)], .02)), '#1a1a1a', .042, .003); a.add(curve([(.06, .80), (.22, .72), (.28, .58)], .03), '#ff9a90', .046, .003, .3); return a
@logo('PUNCH & CRUNCH')
def l():
    a = Art(); p = rise(text('PUNCH', 'sigmar-one', .35, 0, .54, 'l'), 1.15, 1.0); c = rise(text('CRUNCH', 'sigmar-one', .35, .34, .06, 'l'), 1.0, 1.15); a.sign(fuse(p, c), '#ffffff', '#b0a0a0', .055, edge='#2a0606', edgew=.04, drop=(.026, -.034), dropc='#2a0606', glow=1.0); a.sign(text('&', 'sigmar-one', .27, .12, .11), '#ffd200', None, .05, edge='#2a0606', edgew=.03, glow=1.1); a.put(MARK['PUNCH & CRUNCH'](), 1.02, -.50, .0); return a

@mark('PUREGRAFT')
def m():
    a = Art(); k = fuse(disc(0, .36, .34), ).difference(box(-1, -1, 1, .06)); hd = blob((-.24, .52), (-.21, .84), (-.10, .95), (.10, .95), (.21, .84), (.24, .52)).difference(blob((-.12, .60), (-.12, .79), (-.05, .85), (.05, .85), (.12, .79), (.12, .60))); a.add(fuse(k, hd), '#fff', 0, .034, .9, '#8a8a8a', .7); a.add(disc(0, .36, .235), '#9a1c1c', .034, .004, .3); a.add(text('24', 'anton', .22, 0, .25), '#fff', .038, .012, .9); return a
@logo('PUREGRAFT')
def l():
    a = Art(); p = text('PURE', 'league-spartan:800', .58, 0, .22, 'l'); w = p.bounds[2]; g = text('GRAFT', 'league-spartan:800', .58, w + .05, .22, 'l'); a.sign(p, '#ffffff', '#a88', .05, glow=1.1); b = rbox(w + .02, .10, g.bounds[2] + .06, .92, .04); a.add(b, '#fff', 0, .02, 1.0); a.add(g, '#9a1c1c', .02, .024, .3); a.put(MARK['PUREGRAFT'](), .96, -.46, .02); return a
@mark('FIRM DIRECT')
def m():
    a = Art(); s = poly((-.40, .94), (.40, .94), (.40, .44), (0, .02), (-.40, .44)).buffer(.03); a.add(s, '#fff', 0, .018, .8); a.add(s.buffer(-.045), '#b3121b', .018, .006, .4); f = fuse(rbox(-.23, .50, .23, .72, .05), *[rbox(-.23 + i * .118, .64, -.125 + i * .118, .82, .04) for i in range(4)], rbox(-.17, .30, .19, .56, .04), rbox(-.25, .46, .06, .565, .045)); a.add(f, '#fff', .024, .02, .9); a.add(fuse(*[line([(-.114 + i * .118, .60), (-.114 + i * .118, .80)], .014) for i in range(3)], curve([(-.24, .575), (.04, .578), (.08, .52)], .014)), '#b3121b', .044, .003); return a
@logo('FIRM DIRECT')
def l():
    a = Art(); f = text('FIRM', 'russo-one', .56, 0, .24, 'l', 0, slant=.18); w = f.bounds[2]; d = text('DIRECT', 'russo-one', .56, w + .12, .24, 'l', 0, slant=.18); a.sign(f, '#ffffff', '#c0a0a0', .055, glow=1.1); a.sign(d, '#1a1a1a', '#000', .05, glow=0, edge='#ffffff', edgew=.022); a.layers[-2]['glow'] = 1.0; a.add(fuse(*[poly((x, .08), (x + L, .08), (x + L + .02, .15), (x + .02, .15)) for x, L in ((0, d.bounds[2] * .8), (d.bounds[2] * .83, .25), (d.bounds[2] * .83 + .32, .12))]), '#fff', 0, .02, 1); a.put(MARK['FIRM DIRECT'](), 1.0, -.55, .01); return a
@mark('SHORTS DIRECT')
def m():
    a = Art(); s = poly((-.34, .90), (.34, .90), (.46, .18), (.10, .10), (0, .52), (-.10, .10), (-.46, .18)).buffer(.02); a.add(s, '#fff', 0, .024, .9); a.add(fuse(poly((-.34, .915), (.34, .915), (.36, .79), (-.36, .79)), poly((.35, .79), (.42, .79), (.475, .19), (.38, .17)), poly((-.35, .79), (-.42, .79), (-.475, .19), (-.38, .17))), '#d8141e', .024, .006, .7); a.add(fuse(curve([(-.02, .84), (-.07, .68), (-.05, .60)], .018), curve([(.02, .84), (.06, .70), (.04, .62)], .018)), '#1d1d6b', .030, .005); return a
@logo('SHORTS DIRECT')
def l():
    a = Art(); s = text('SHORTS', 'passion-one:700', .62, 0, .22, 'l', slant=.14); w = s.bounds[2]; d = text('DIRECT', 'passion-one:700', .40, w + .20, .40, 'l', slant=.14); r = poly((w + .10, .10), (d.bounds[2] + .08, .10), (d.bounds[2] + .21, .90), (w + .23, .90)); a.sign(s, '#ffffff', '#a0a0c8', .055, glow=1.15); a.add(r, '#d8141e', 0, .022, .9); a.add(move(d, .02, -.02), '#fff', .022, .024, 1.1); a.add(text('HUGE REDUCTIONS', 'passion-one:700', .10, (w + d.bounds[2]) / 2 + .10, .20, wide=d.bounds[2] - w - .06), '#ffd200', .022, .01, 1.1); a.put(MARK['SHORTS DIRECT'](), .96, -.54, .02); return a
@mark('HALFRAUDS')
def m():
    a = Art(); L = box(-1, -1, -.02, 2); w = fuse(ring(0, .5, .48, .10), disc(0, .5, .10), *[line([(0, .5), (.42 * math.cos(math.radians(t)), .5 + .42 * math.sin(math.radians(t)))], .035) for t in range(0, 360, 30)]); a.add(w.intersection(L), '#1a1a1a', 0, .028, 0); g = fuse(disc(0, .5, .38), *[turn(rbox(.33, .44, .49, .56, .02), t, (0, .5)) for t in range(0, 360, 45)]).difference(disc(0, .5, .16)); a.add(move(g.intersection(box(.02, -1, 1, 2)), .02), '#fff', 0, .028, 1); return a
@logo('HALFRAUDS')
def l():
    a = Art(); h = text('half', 'fredoka:700', .62, 0, .22, 'l'); w = h.bounds[2]; r = text('rauds', 'fredoka:700', .62, w + .05, .22, 'l'); a.sign(h, '#1a1a1a', '#000', .05, glow=0, edge='#fff', edgew=.026); a.layers[-2]['glow'] = 1.0; a.sign(r, '#ffffff', '#c8a080', .05, glow=1.15); t = box(-1, .10, 9, .14).intersection(box(0, 0, r.bounds[2], 1)); a.add(fuse(*[rbox(i * .16, .07, i * .16 + .10, .125, .01) for i in range(int(r.bounds[2] / .16))]), '#1a1a1a', 0, .014); a.put(MARK['HALFRAUDS'](), .98, -.58, .01); return a
@mark('B&THC')
def m():
    a = Art(); b = fuse(disc(0, .60, .32), poly((-.20, .38), (.20, .38), (.13, .20), (-.13, .20))); a.add(b.buffer(.022), '#fff', 0, .012, 1.1); a.add(b, '#ffe98a', .012, .020, 1.4); a.add(fuse(rbox(-.14, .125, .14, .185, .02), rbox(-.12, .055, .12, .115, .02), rbox(-.06, .0, .06, .05, .015)), '#cfd6da', 0, .028, .2, shine=.8)
    leaf = lambda t, L: turn(blob((0, .0), (.055, L * .45), (0, L), (-.055, L * .45)), t, (0, 0)); a.add(move(fuse(leaf(0, .38), leaf(42, .30), leaf(-42, .30), line([(0, -.12), (0, .1)], .028)), 0, .46), '#2a8a3a', .032, .010, .6); return a
@logo('B&THC')
def l():
    a = Art(); g = text('B&THC', 'lilita-one', .66, 0, .20, 'l', .02); w = g.bounds[2]; a.sign(g, '#ffffff', '#9ac0a0', .055, glow=1.15, edge='#0f4a1a', edgew=.04, drop=(.026, -.034), dropc='#0f4a1a'); r = rbox(w + .16, .16, w + 1.62, .86, .08); a.add(r, '#c8f06a', 0, .018, .9)
    for i, t in enumerate(('HYDROPONICS', 'LIGHTING', 'VENTILATION')): a.add(text(t, 'lilita-one', .135, w + .89, .66 - i * .205, 'c', .05), '#0f4a1a', .018, .008)
    a.put(MARK['B&THC'](), 1.0, -.46, 0); return a
@mark('ARNOLD SHARK')
def m():
    a = Art(); b = blob((-.50, .34), (-.40, .52), (-.16, .60), (.14, .60), (.38, .50), (.52, .40), (.50, .28), (.30, .22), (0, .20), (-.36, .22)); f = blob((-.08, .57), (.02, .82), (.18, .95), (.15, .72), (.18, .57)); a.add(fuse(b, f).buffer(.022), '#fff', 0, .012, .9); a.add(fuse(b, f), '#5a7a94', .012, .024, .4, shine=.7); a.add(blob((-.48, .33), (-.20, .36), (.10, .34), (.40, .32), (.30, .22), (0, .205), (-.36, .225)), '#eef4f8', .036, .003, .5); a.add(fuse(*[poly((-.44 + i * .062, .36), (-.40 + i * .062, .355), (-.42 + i * .062, .295)) for i in range(6)]), '#fff', .040, .006, .8); a.add(curve([(-.47, .37), (-.25, .37), (-.08, .40)], .016), '#1a2a3a', .040, .003); a.add(disc(-.22, .465, .025), '#0a0a0a', .038, .004)
    for x in (-.27, .27): a.add(disc(x, .19, .115), '#1a1a1a', .030, .022); a.add(ring(x, .19, .07, .03), '#d8d8d8', .052, .004, .3, shine=.8)
    return a
@logo('ARNOLD SHARK')
def l():
    a = Art(); g = text('ARNOLD', 'faster-one' if 0 else 'racing-sans-one', .30, .10, .62, 'l', .08); s = text('SHARK', 'racing-sans-one', .54, 0, .05, 'l', .04); a.sign(g, '#ffd200', '#7a6400', .04, glow=1.1); a.sign(s, '#ffffff', '#8aa0c8', .055, glow=1.15, edge='#0a2a60', edgew=.032); w = s.bounds[2]; a.add(fuse(*[poly((w + .16 + i * .10, .62 - .16 * i), (w + 1.2 - i * .28, .62 - .16 * i), (w + 1.17 - i * .28, .70 - .16 * i), (w + .20 + i * .10, .70 - .16 * i)) for i in range(4)]), '#ffd200', 0, .018, 1.0); a.put(MARK['ARNOLD SHARK'](), 1.12, -.70, -.02); return a
@mark('ROUGH & TUMBLE')
def m():
    a = Art(); h = blob((-.30, .66), (-.20, .90), (0, .98), (.20, .90), (.30, .66), (.27, .36), (.16, .12), (0, .04), (-.16, .12), (-.27, .36)); a.add(h.buffer(.022), '#fff', 0, .012, .8); a.add(h, '#c8102e', .012, .030, .5, shine=.6); e = blob((-.22, .60), (-.14, .69), (-.03, .56), (-.10, .48), (-.20, .50)); a.add(fuse(e, flip(e)).buffer(.03), '#e8c36a', .042, .004, .8); a.add(fuse(e, flip(e)), '#14141a', .046, .003); a.add(fuse(disc(-.11, .57, .022), disc(.11, .57, .022)), '#fff', .049, .003, 1); a.add(disc(0, .27, .12, .075).buffer(.025), '#e8c36a', .042, .004, .8); a.add(disc(0, .27, .12, .075), '#14141a', .046, .003); a.add(blob((0, .98), (.05, .84), (0, .72), (-.05, .84)), '#e8c36a', .042, .005, .8); return a
@logo('ROUGH & TUMBLE')
def l():
    a = Art(); r = fuse(*letters('ROUGH', 'bowlby-one', .40, 0, .53, .02, lambda i, n: (0, 0, (-7, 5, -4, 6, -5)[i], 1))); t = fuse(*letters('TUMBLE', 'bowlby-one', .36, .12, .06, .02, lambda i, n: (0, 0, (5, -7, 6, -4, 8, -6)[i], 1))); a.sign(fuse(r, t), '#ffffff', '#a0a0b0', .055, edge='#c8102e', edgew=.032, glow=1.1); b = fuse(r, t).bounds; a.add(text('&', 'bowlby-one', .26, b[2] - .02, .60, 'l'), '#e8c36a', 0, .03, 1); a.put(MARK['ROUGH & TUMBLE'](), .98, b[0] - .48, .01); return a

@mark('FISTS FIRST')
def m():
    a = Art(); a.add(disc(0, .5, .47), '#c8102e', 0, .016, .8); f = fuse(*[rbox(-.24 + i * .12, .50, -.13 + i * .12, .78 - .02 * abs(i - 1.5), .045) for i in range(4)], rbox(-.24, .34, .23, .66, .05), poly((-.16, .36), (.17, .36), (.15, .06), (-.14, .06))); a.add(f, '#fff', .016, .026, .9); a.add(fuse(*[line([(-.125 + i * .12, .56), (-.125 + i * .12, .76)], .014) for i in range(3)], curve([(-.23, .52), (.06, .53), (.10, .45), (-.02, .40), (-.22, .42)], .016)), '#1a1a1a', .042, .003); a.add(rbox(-.18, .10, .19, .20, .01), '#1a1a1a', .042, .004); return a
@logo('FISTS FIRST')
def l():
    a = Art(); g = text('FISTS FIRST', 'knewave', .62, 0, .22, 'l', .02); w = g.bounds[2]; a.sign(g, '#1a1a1a', '#000', .045, glow=0, halo='#ffffff', far=.12); a.add(blob((0, .13), (w * .4, .165), (w * .95, .14), (w + .12, .155), (w * .8, .10), (w * .3, .085)), '#c8102e', 0, .018, 1); a.put(MARK['FISTS FIRST'](), 1.0, -.56, .01); return a
@mark('H. STERLING')
def m():
    a = Art(); g = '#d9b65a'; d = poly((-.26, .74), (.26, .74), (.40, .56), (0, .10), (-.40, .56)); a.add(d.buffer(.018), g, 0, .012, .8); a.add(d, '#e8f4fa', .012, .018, 1, shine=.95); a.add(poly((-.12, .56), (.12, .56), (0, .12)), '#c4e0f0', .030, .002, .9); a.add(fuse(line([(-.40, .56), (.40, .56)], .012), line([(-.13, .56), (0, .10), (.13, .56)], .012), line([(-.26, .74), (-.13, .56), (0, .74), (.13, .56), (.26, .74)], .012)), '#7aa8c4', .032, .002, .4); a.add(fuse(spark(.30, .88, .12), spark(-.34, .84, .07), spark(.42, .72, .05)), '#fff', 0, .014, 1.6); return a
@logo('H. STERLING')
def l():
    a = Art(); g = text('H. Sterling', 'great-vibes', .72, 0, .28, 'l'); w = g.bounds[2]; a.sign(g.buffer(.006), '#e8c878', '#6a4a14', .030, glow=.9, halo='#ffdc90', far=.14); a.add(text('FINE JEWELLERS SINCE 1962', 'cinzel:700', .095, w / 2, .06, 'c', .32), '#e8c878', 0, .012, .7); a.put(MARK['H. STERLING'](), 1.0, -.56, .02); return a
@mark('DEBTENHAMS')
def m():
    a = Art(); t = poly((-.30, .06), (.30, .06), (.30, .68), (0, .96), (-.30, .68)).buffer(.02).difference(disc(0, .78, .05)); a.add(t, '#d8141e', 0, .02, .9); a.add(turn(text('%', 'abril-fatface', .40, 0, .20), 0), '#fff', .02, .014, 1); a.add(curve([(0, .80), (.10, .98), (.26, 1.0)], .016), '#fff', .02, .008, .6); return a
@logo('DEBTENHAMS')
def l():
    a = Art(); g = text('DEBTENHAMS', 'cinzel:600', .46, 0, .34, 'l', .03); a.sign(g, '#ffffff', '#8a8a8a', .045, glow=1.0, halo='#ffffff', far=.13); w = g.bounds[2]; a.add(rbox(w * .24, .07, w * .76, .24, .02), '#d8141e', 0, .014, .9); a.add(text('EVERYTHING MUST GO', 'cinzel:800', .09, w / 2, .11, 'c', .14, wide=w * .48), '#fff', .014, .006, .9); a.put(MARK['DEBTENHAMS'](), .90, w + .42, .04); return a

# How each one's front is made: the board (tray, box: the whole face lights up, slat: timber battens, gilt: painted), a line of LED along it, a pattern, and what glows in the window.
#                     board   LED        pattern   window signs
BUILD = {'ABRA KEBABRA': ('tray', '#c86aff', 'check', 'OPEN KEBABS'), 'DONER DYNASTY': ('slat', '#ff7a1a', '', 'KEBABS OPEN'), 'THE CODFATHER': ('tray', '#bfe4ff', 'wave', 'FISH OPEN'), 'CLUCKIN’ HELL': ('tray', '#ff3a1a', 'check', 'CHICKEN OPEN'), 'THE MUNCH BOX': ('slat', '#ffc21a', '', 'BURGERS OPEN'),
 'CURRUPTYS': ('tray', '#22e0ff', '', 'PHONES REPAIRS'), 'PUFF & CONNECT': ('tray', '#ff3d8e', '', 'VAPES PHONES'), 'CASH DEGENERATOR': ('box', '', 'chevron', 'CASH GOLD'), 'STASH CONVERTERS': ('box', '', '', 'GOLD CASH'), 'POUNDTOWN': ('box', '', '', ''), 'PRIMEARK': ('tray', '', '', ''), 'JD STREETS': ('tray', '#ffffff', '', ''),
 'CARPETWRONG': ('box', '', '', ''), 'WRONGMOVE': ('tray', '#ffd97a', '', ''), 'LADSBROKE': ('box', '', 'slash', 'BET'), 'DEBT365': ('box', '', '', 'BET'), 'NAILED IT': ('tray', '#ff7ac8', '', 'NAILS OPEN'), 'PEAKY BARBERS': ('gilt', '', '', 'HAIR'), 'BOOZE BROTHERS': ('box', '', '', 'BEERS OPEN'), 'WEATHERSPOONS': ('gilt', '', '', ''),
 'SOFA SO GOOD': ('slat', '', '', ''), 'BODGIT & SONS': ('tray', '', 'hazard', ''), 'BODGIT & SCARPER': ('tray', '', 'hazard', ''), 'THE GRAND GAMBLE': ('tray', '#ffb83a', '', '24HR BET'), 'INK & IRON TATTOO': ('tray', '#ff2a3a', '', 'TATTOO'), 'INK & IRON': ('tray', '#ff2a3a', '', 'TATTOO'), 'PUNCH & CRUNCH': ('tray', '', 'slash', ''), 'PUREGRAFT': ('tray', '#ffffff', '', '24HR'),
 'FIRM DIRECT': ('box', '', 'slash', ''), 'SHORTS DIRECT': ('box', '', '', ''), 'HALFRAUDS': ('box', '', '', ''), 'B&THC': ('tray', '#b8ff5a', '', 'OPEN'), 'ARNOLD SHARK': ('tray', '#6ac8ff', 'slash', ''), 'ROUGH & TUMBLE': ('tray', '', '', ''), 'FISTS FIRST': ('tray', '#ff3a3a', '', ''), 'H. STERLING': ('tray', '#ffdc90', '', ''), 'DEBTENHAMS': ('tray', '', '', '')}

if __name__ == '__main__':
    import sys, cv2, json, numpy as np; B = json.load(open('Assets/HardGraft/Resources/Data/brands.json'))['byLabel']; BG = {v['text']: v['bg'] for v in B.values()}; rows = []
    for n in sys.argv[2:] or list(LOGO): a = LOGO[n]().centre(); rows.append(np.hstack([preview(a, BG.get(n, '#333'), 130, q, w=6.6) for q in (False, True)]))
    cv2.imwrite(sys.argv[1], np.vstack(rows))
