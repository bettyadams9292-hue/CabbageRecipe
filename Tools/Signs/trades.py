"""The local shops: an emblem for each trade, colours that suit it, and how a signwriter round here would set its name. mark(t, fg, bg, ac) draws the emblem; OWN has a finished board for
each of the town's named shops (TownShopSigns.Own, in the same order); a family's shop is put together in the game from the emblem and the family's name."""
from studio import *
from brands import spit, flame, spark, MARK
M = []
def m(f): M.append(f); return f
W = '#ffffff'
@m
def bakery(f, b, c):
    a = Art(); l = blob((-.44, .20), (-.46, .42), (-.30, .60), (0, .66), (.30, .60), (.46, .42), (.44, .20), (0, .14)); a.add(l, f, 0, .022, .6); a.add(fuse(*[blob((x - .02, .30), (x + .05, .54), (x + .12, .55), (x + .05, .31)) for x in (-.27, -.07, .13)]), b, .022, .003)
    for s in (1, -1): g = fuse(curve([(.10, .68), (.24, .80), (.36, .98)], .018), *[turn(blob((x, y), (x + .035, y + .05), (x, y + .11), (x - .035, y + .05)), r, (x, y)) for x, y, r in ((.20, .76, 10), (.20, .76, -80), (.28, .85, 10), (.28, .85, -80), (.35, .95, -30))]); a.add(g if s > 0 else flip(g), c, 0, .014, .6)
    return a
@m
def butcher(f, b, c):
    a = Art(); p = fuse(blob((-.40, .46), (-.34, .64), (-.10, .72), (.18, .70), (.36, .60), (.40, .42), (.30, .28), (0, .24), (-.28, .28)), blob((-.52, .40), (-.50, .54), (-.36, .62), (-.26, .50), (-.34, .34)), poly((-.40, .58), (-.36, .74), (-.26, .62)), *[rbox(x, .08, x + .10, .34, .02) for x in (-.28, -.12, .12, .26)]); a.add(p, f, 0, .022, .6); a.add(curve([(.39, .54), (.47, .60), (.46, .50), (.53, .55)], .024), f, 0, .016, .6); a.add(fuse(curve([(-.18, .68), (-.20, .46), (-.16, .28)], .014), curve([(.12, .69), (.10, .48), (.14, .27)], .014), curve([(-.19, .47), (.0, .45), (.11, .48)], .014)), b, .022, .003); a.add(disc(-.40, .53, .018), b, .022, .003); return a
@m
def news(f, b, c):
    a = Art(); a.add(turn(rbox(-.36, .10, .36, .90, .02), -6, (0, .5)), c, 0, .012, .6); a.add(rbox(-.38, .10, .32, .88, .02), f, .012, .014, .7); a.add(fuse(text('NEWS', 'anton', .16, -.03, .69, 'c', .04), rbox(-.32, .62, .26, .645, 0), rbox(-.32, .34, -.06, .57, 0), *[rbox(-.01, .54 - i * .055, .26, .565 - i * .055, 0) for i in range(5)], *[rbox(-.32, .25 - i * .055, .26, .275 - i * .055, 0) for i in range(3)]), b, .026, .003); return a
@m
def wash(f, b, c):
    a = Art(); a.add(rbox(-.34, .06, .34, .86, .06), f, 0, .024, .7); a.add(fuse(rbox(-.29, .72, .10, .80, .02), disc(.24, .76, .035)), b, .024, .003); a.add(disc(0, .39, .245), b, .024, .006); a.add(disc(0, .39, .20), c, .030, .006, .9); a.add(blob((-.20, .40), (-.08, .46), (.05, .38), (.20, .44), (.14, .24), (0, .19), (-.14, .24)), W, .036, .004, .8); a.add(fuse(disc(.36, .95, .06), disc(.22, .99, .035), disc(.46, .84, .03)), c, 0, .016, 1); return a
@m
def chemist(f, b, c):
    a = Art(); x = fuse(rbox(-.15, .04, .15, .96, .05), rbox(-.46, .35, .46, .65, .05)); a.add(x.buffer(.035), W, 0, .014, 1.1); a.add(x, '#12a04a', .014, .024, 1.5); a.add(x.buffer(-.05).difference(x.buffer(-.075)), W, .038, .003, 1.5); return a
@m
def cafe(f, b, c):
    a = Art(); a.add(fuse(blob((-.32, .52), (.28, .52), (.22, .20), (.08, .12), (-.12, .12), (-.26, .20)), ring(.32, .37, .13, .05), rbox(-.42, .05, .40, .11, .03)), f, 0, .024, .7); a.add(fuse(*[curve([(x, .60), (x + .05, .70), (x - .03, .80), (x + .03, .92)], .034) for x in (-.18, -.02, .14)]), c, 0, .014, .9); a.add(text('T', 'abril-fatface', .18, -.02, .24), b, .024, .003); return a
@m
def tools(f, b, c):
    a = Art(); h = fuse(rbox(-.04, .02, .04, .70, .02), blob((-.24, .72), (-.20, .86), (.0, .90), (.14, .88), (.24, .92), (.24, .70), (.06, .68))); a.add(turn(h, 40, (0, .45)), f, 0, .020, .7); s = fuse(rbox(-.05, .10, .05, .76, .02), disc(0, .84, .15), disc(0, .10, .11)).difference(fuse(turn(rbox(-.065, .82, .065, 1.1, .01), 0), disc(0, .10, .05))); a.add(turn(s, -40, (0, .45)), c, .010, .020, .7); return a
@m
def cleaners(f, b, c):
    a = Art(); a.add(fuse(curve([(0, .76), (0, .82), (.055, .86), (.05, .94), (-.01, .96), (-.05, .92)], .03), line([(-.40, .58), (0, .76), (.40, .58)], .035)), c, 0, .016, .8); s = poly((-.14, .72), (.14, .72), (.40, .60), (.50, .30), (.36, .26), (.29, .42), (.29, .02), (-.29, .02), (-.29, .42), (-.36, .26), (-.50, .30), (-.40, .60)).buffer(.012); a.add(s, f, .004, .020, .7); a.add(fuse(line([(0, .60), (0, .04)], .012), poly((0, .60), (-.13, .74), (-.09, .56)), poly((0, .60), (.13, .74), (.09, .56)), *[disc(.03, y, .014) for y in (.48, .34, .20)]), b, .024, .003); a.add(spark(.34, .84, .12), W, 0, .014, 1.2); return a
@m
def florist(f, b, c):
    a = Art(); a.add(fuse(curve([(0, .50), (.02, .30), (-.03, .02)], .035), blob((0, .16), (.14, .30), (.32, .30), (.18, .14)), blob((-.01, .24), (-.14, .38), (-.30, .36), (-.17, .22))), '#6ab04a', 0, .014, .6); a.add(fuse(*[turn(blob((0, .68), (.085, .80), (0, 1.0), (-.085, .80)), t, (0, .62)) for t in range(0, 360, 45)]), f, .010, .018, .8); a.add(disc(0, .62, .115), c, .028, .014, .9); return a
@m
def barber(f, b, c):
    a = Art()
    for s in (1, -1): g = turn(fuse(blob((-.025, .42), (.035, .42), (.03, .80), (.0, .98), (-.03, .78)), ring(-.075, .16, .13, .045), line([(-.02, .27), (0, .44)], .045)), 22 * s, (0, .46)); g = g if s > 0 else flip(turn(fuse(blob((-.025, .42), (.035, .42), (.03, .80), (.0, .98), (-.03, .78)), ring(-.075, .16, .13, .045), line([(-.02, .27), (0, .44)], .045)), 22, (0, .46))); a.add(g, f if s > 0 else c, .010 * (s > 0), .014, .7, shine=.8)
    a.add(disc(0, .46, .03), b, .024, .004); return a
@m
def optician(f, b, c):
    a = Art(); a.add(fuse(ring(-.25, .48, .235, .055), ring(.25, .48, .235, .055), curve([(-.05, .55), (0, .59), (.05, .55)], .05), line([(-.48, .54), (-.56, .60)], .05), line([(.48, .54), (.56, .60)], .05)), f, 0, .026, .8); a.add(fuse(disc(-.25, .48, .18), disc(.25, .48, .18)), c, 0, .008, .7, shine=.95); a.add(fuse(line([(-.33, .46), (-.22, .57)], .028), line([(.17, .46), (.28, .57)], .028)), W, .008, .003, .9); return a
@m
def pets(f, b, c):
    a = Art(); a.add(blob((0, .56), (.16, .46), (.30, .26), (.22, .10), (.08, .13), (0, .15), (-.08, .13), (-.22, .10), (-.30, .26), (-.16, .46)), f, 0, .024, .7); a.add(fuse(*[turn(disc(x, y, .095, .13), r, (x, y)) for x, y, r in ((-.36, .56, 24), (-.14, .78, 8), (.14, .78, -8), (.36, .56, -24))]), c, 0, .022, .8); return a
@m
def shoes(f, b, c):
    a = Art(); s = blob((-.42, .22), (-.42, .60), (-.38, .82), (-.12, .84), (-.08, .60), (.10, .46), (.36, .38), (.48, .26), (.46, .18), (-.40, .18)); a.add(s, f, 0, .024, .7, shine=.7); a.add(fuse(poly((-.44, .19), (.50, .19), (.49, .11), (-.12, .11), (-.16, .06), (-.44, .04))), c, 0, .028, .7); a.add(fuse(*[line([(-.10 + i * .055, .60 - i * .055), (-.22 + i * .055, .55 - i * .06)], .020) for i in range(4)], curve([(-.42, .74), (-.24, .72), (-.10, .76)], .014)), b, .024, .003); return a
@m
def greengrocer(f, b, c):
    a = Art(); a.add(blob((0, .70), (.18, .76), (.38, .64), (.38, .36), (.22, .10), (.06, .07), (0, .10), (-.06, .07), (-.22, .10), (-.38, .36), (-.38, .64), (-.18, .76)), c, 0, .026, .7, shine=.7); a.add(blob((-.27, .60), (-.18, .66), (-.22, .46), (-.29, .42)), W, .026, .003, .6); a.add(curve([(0, .68), (.02, .82), (.09, .93)], .038), '#6a4420', 0, .018); a.add(blob((.03, .78), (.14, .93), (.36, .95), (.24, .79)), '#6ab04a', .004, .016, .7); return a
@m
def tailor(f, b, c):
    a = Art(); a.add(fuse(rbox(-.26, .72, .26, .84, .03), rbox(-.26, .08, .26, .20, .03)), f, 0, .026, .6); a.add(rbox(-.18, .20, .18, .72, .01), c, .0, .020, .8); a.add(fuse(*[line([(-.18, .27 + i * .085), (.18, .31 + i * .085)], .012) for i in range(5)]), b, .020, .002); a.add(turn(fuse(blob((-.016, .10), (.016, .10), (.020, .90), (0, .98), (-.020, .90))), -26, (.2, .5)).difference(disc(.40, .87, .012)), W, .024, .012, .8, shine=.9); a.add(curve([(.18, .60), (.34, .66), (.40, .50), (.30, .36), (.44, .22)], .014), c, .022, .006, .8); return a
@m
def gifts(f, b, c):
    a = Art(); a.add(rbox(-.34, .06, .34, .54, .02), f, 0, .022, .7); a.add(rbox(-.40, .52, .40, .68, .02), f, .004, .026, .8); a.add(fuse(box(-.07, .06, .07, .68)), c, .030, .004, .9); bw = blob((0, .68), (.10, .80), (.28, .92), (.36, .80), (.24, .69)).difference(blob((.08, .71), (.16, .79), (.26, .83), (.27, .76), (.20, .72))); a.add(fuse(bw, flip(bw), disc(0, .71, .06)), c, .010, .022, .9); return a
@m
def travel(f, b, c):
    a = Art(); a.add(disc(0, .48, .40), c, 0, .016, .8); a.add(fuse(ring(0, .48, .40, .018), disc(0, .48, .18, .40).difference(disc(0, .48, .162, .382)), line([(-.38, .48), (.38, .48)], .016), line([(-.33, .68), (.33, .68)], .014), line([(-.33, .28), (.33, .28)], .014)), W, .016, .003, .8); p = fuse(blob((-.36, -.03), (.30, -.045), (.40, .0), (.30, .045), (-.36, .03)), poly((-.02, .02), (-.17, .30), (-.08, .30), (.14, .02)), poly((-.02, -.02), (-.17, -.30), (-.08, -.30), (.14, -.02)), poly((-.34, .0), (-.44, .14), (-.36, .14), (-.24, .0)), poly((-.34, .0), (-.44, -.14), (-.36, -.14), (-.24, .0))); a.add(move(turn(p, 32), .06, .56).buffer(.02), b, .018, .006); a.add(move(turn(p, 32), .06, .56), f, .024, .018, 1); return a
@m
def kebab(f, b, c):
    a = Art(); fl = fuse(flame(.32, .06, .60, .26, .05), flame(.42, .10, .34, .15)); a.add(fuse(fl, flip(fl)), '#ff6a1a', 0, .014, 1.3); f2 = flame(.32, .08, .34, .14, .03); a.add(fuse(f2, flip(f2)), '#ffd23a', .014, .008, 1.5); return spit(a, 0, .04, .90, glow=.6)
@m
def pizza(f, b, c):
    a = Art(); a.add(turn(poly((-.40, .74), (.40, .74), (0, .0)).buffer(.02), 0), '#ffcf4a', 0, .020, .8); a.add(blob((-.46, .74), (-.42, .86), (-.20, .92), (.20, .92), (.42, .86), (.46, .74), (.20, .77), (-.20, .77)), '#c87a2a', .0, .034, .6); a.add(fuse(blob((-.10, .22), (-.06, .06), (-.02, .20)), blob((.12, .34), (.16, .14), (.20, .34))), '#ffcf4a', 0, .018, .8); a.add(fuse(disc(-.17, .62, .085), disc(.15, .60, .08), disc(0, .38, .075)), '#d8281a', .020, .008, .8); a.add(fuse(blob((.0, .68), (.05, .73), (.03, .64)), blob((-.08, .48), (-.13, .44), (-.09, .42)), blob((.10, .46), (.15, .44), (.12, .40))), '#3a8a3a', .020, .006, .7); return a
@m
def sewing(f, b, c):
    a = Art(); a.add(disc(0, .5, .42).difference(fuse(*[disc(x, y, .055) for x in (-.11, .11) for y in (.39, .61)])), f, 0, .026, .7); a.add(ring(0, .5, .33, .022), b, .026, .003); a.add(fuse(line([(-.11, .39), (.11, .61)], .030), line([(.11, .39), (-.11, .61)], .030), curve([(.11, .61), (.34, .86), (.50, .80), (.52, .98)], .022)), c, .028, .010, .9); return a
# ---- the rest of the high street, for places with no logo of their own (ShopSigns' kinds)
@m
def chicken(f, b, c):
    a = Art(); a.add(turn(fuse(rbox(-.05, .02, .05, .42, .03), disc(-.05, .05, .065), disc(.05, .05, .065)), -32, (0, .5)), W, 0, .020, .9); d = turn(blob((-.07, .34), (.07, .34), (.24, .58), (.25, .80), (.10, .96), (-.10, .96), (-.25, .80), (-.24, .58)), -32, (0, .5)); a.add(d, c if c != b else '#c8661a', .008, .030, .8); a.add(d, '#c8661a', .010, .030, .7); a.add(turn(fuse(blob((-.15, .70), (-.13, .84), (-.04, .90), (-.08, .72)), disc(.10, .70, .03), disc(.02, .60, .022), disc(.13, .56, .02)), -32, (0, .5)), '#ffb04a', .040, .004, .8); return a
@m
def gym(f, b, c):
    a = Art(); a.add(turn(fuse(rbox(-.40, .47, .40, .53, .01), *[rbox(s * x - .045, .5 - h, s * x + .045, .5 + h, .02) for s in (1, -1) for x, h in ((.24, .30), (.345, .22), (.44, .10))]), 24, (0, .5)), f, 0, .030, .8, shine=.7); return a
@m
def bet(f, b, c):
    a = Art(); u = ring(0, .54, .42, .16).difference(poly((-.20, .0), (.20, .0), (.11, .5), (-.11, .5))); u = turn(u, 180, (0, .5)); a.add(u, f, 0, .026, .9); a.add(fuse(*[disc(math.cos(math.radians(t)) * .34, .46 + math.sin(math.radians(t)) * .34, .030) for t in (150, 190, 230, 310, 350, 30)]), b, .026, .003); a.add(star(0, .52, .17), c, 0, .02, 1.1); return a
@m
def phone(f, b, c):
    a = Art(); a.add(turn(rbox(-.24, .04, .24, .96, .07), -10, (0, .5)), f, 0, .026, .9); a.add(turn(rbox(-.19, .13, .19, .88, .03), -10, (0, .5)), b, .026, .004); a.add(turn(poly((.03, .78), (-.12, .46), (-.01, .48), (-.05, .24), (.12, .55), (.01, .53), (.09, .78)), -10, (0, .5)), c, .030, .010, 1.3); return a
@m
def drink(f, b, c):
    a = Art(); bt = blob((-.30, .06), (-.08, .06), (-.075, .50), (-.10, .60), (-.145, .68), (-.148, .92), (-.232, .92), (-.235, .68), (-.28, .60), (-.305, .50)); a.add(bt, f, 0, .026, .7, shine=.8); a.add(rbox(-.285, .18, -.095, .42, .01), c, .026, .004, .9); a.add(fuse(blob((.02, .92), (.38, .92), (.36, .66), (.25, .52), (.15, .52), (.04, .66)), rbox(.185, .12, .215, .54, 0), rbox(.07, .06, .33, .11, .02)), f, 0, .020, .7, shine=.9); a.add(blob((.06, .78), (.34, .78), (.32, .66), (.24, .57), (.16, .57), (.08, .66)), '#c02040', .020, .004, .9); return a
@m
def beauty(f, b, c): return Art().put(MARK['NAILED IT']())
@m
def plants(f, b, c):
    a = Art(); lf = lambda t, L, w: turn(blob((0, 0), (w, L * .45), (0, L), (-w, L * .45)), t, (0, 0)); a.add(move(fuse(lf(0, .54, .10), lf(38, .46, .09), lf(-38, .46, .09), lf(72, .34, .07), lf(-72, .34, .07)), 0, .40), '#6ab04a', 0, .018, .7); a.add(fuse(poly((-.24, .36), (.24, .36), (.17, .04), (-.17, .04)), rbox(-.28, .33, .28, .43, .02)), f, .006, .026, .7); return a
@m
def furniture(f, b, c): return Art().put(MARK['SOFA SO GOOD']())
@m
def bikes(f, b, c):
    a = Art(); a.add(fuse(ring(-.28, .30, .20, .055), ring(.30, .30, .20, .055)), f, 0, .022, .8); a.add(fuse(blob((-.32, .36), (-.24, .50), (-.02, .48), (.10, .56), (.22, .60), (.24, .52), (.14, .34), (-.08, .28)), line([(.30, .30), (.19, .72)], .045), line([(.19, .72), (.06, .76)], .04), blob((-.42, .52), (-.30, .58), (-.06, .54), (-.10, .48), (-.30, .49))), c, .010, .022, .9); a.add(fuse(disc(-.28, .30, .05), disc(.30, .30, .05)), f, .022, .010, .8); return a
@m
def cars(f, b, c):
    a = Art(); a.add(blob((-.52, .28), (-.50, .44), (-.32, .50), (-.16, .70), (.14, .72), (.32, .52), (.50, .46), (.53, .30), (.46, .24), (-.46, .24)), f, 0, .026, .8, shine=.8); a.add(fuse(blob((-.24, .50), (-.12, .65), (-.01, .66), (-.01, .50)), blob((.03, .50), (.03, .66), (.12, .66), (.25, .50))), b, .026, .004)
    for x in (-.29, .30): a.add(disc(x, .25, .125), '#141414', .010, .026); a.add(disc(x, .25, .06), W, .036, .004, .6)
    return a
@m
def jewels(f, b, c): return Art().put(MARK['H. STERLING']())
@m
def fashion(f, b, c):
    a = Art(); a.add(fuse(curve([(0, .60), (0, .68), (.09, .74), (.09, .86), (-.01, .90), (-.09, .84)], .055), line([(-.46, .34), (0, .60), (.46, .34)], .06), line([(-.46, .34), (.46, .34)], .06)), f, 0, .024, .9, shine=.8); a.add(poly((.10, .34), (.34, .34), (.34, .04), (.22, .0), (.10, .04)), c, .004, .018, .9); a.add(text('%', 'anton', .13, .22, .13), b, .022, .004); return a
@m
def pawn(f, b, c):
    a = Art(); a.add(fuse(rbox(-.42, .84, .42, .90, .02), *[line([(x, .86), (x, y)], .03) for x, y in ((-.28, .60), (.28, .60), (0, .34))]), f, 0, .020, .7); a.add(fuse(disc(-.28, .50, .17), disc(.28, .50, .17), disc(0, .24, .17)), '#ffc53a', 0, .034, .9, '#8a6410', .85); a.add(fuse(disc(-.33, .56, .04), disc(.23, .56, .04), disc(-.05, .30, .04)), '#fff2b8', .034, .003, .9); return a
@m
def night(f, b, c):
    a = Art(); a.neon(LineString(spline([(-.34, .92), (0, .46), (.34, .92), (-.34, .92)][:-1], False, 1) + [(-.34, .92)]), f, .05); a.neon(LineString([(0, .46), (0, .08)]), f, .05); a.neon(LineString([(-.18, .08), (.18, .08)]), f, .05); a.neon(LineString([(-.02, .60), (.30, 1.06)]), c, .035); a.neon(disc(.20, .90, .07).exterior, '#7aff6a', .035); return a
@m
def pound(f, b, c):
    a = Art(); a.add(disc(0, .5, .46), f, 0, .026, 1); a.add(ring(0, .5, .41, .02), b, .026, .003); a.add(text('£1', 'bowlby-one', .40, -.005, .30, 'c', -.04), b, .026, .012, .4); return a
@m
def general(f, b, c):
    a = Art(); a.add(fuse(poly((-.34, .56), (.34, .56), (.24, .10), (-.24, .10)).buffer(.02)), f, 0, .024, .7); a.add(fuse(*[line([(x, .50), (x * .74, .15)], .022) for x in (-.24, -.08, .08, .24)], line([(-.29, .33), (.29, .33)], .022)), b, .024, .003); a.add(fuse(curve([(-.30, .60), (-.22, .86), (0, .94), (.22, .86), (.30, .60)], .04), rbox(-.40, .53, .40, .61, .02)), c, 0, .022, .8); return a
KINDS = ['chicken', 'gym', 'bet', 'phone', 'drink', 'beauty', 'plants', 'furniture', 'bikes', 'cars', 'jewels', 'fashion', 'pawn', 'night', 'pound', 'general']   # after the twenty trades

# Colours a shop of the kind would really paint itself: board, lettering, second colour. Three to a trade.
P = [[('#3a2214', '#f4e2bd', '#e0a83a'), ('#7a1a1e', '#fff1d6', '#e8b84a'), ('#23443a', '#f6ead0', '#e0b050')], [('#7a1418', '#ffffff', '#e8c070'), ('#141d33', '#f7efe0', '#d8323a'), ('#f0e6d2', '#8a1a1e', '#2a2a2a')], [('#1a2f6a', '#ffffff', '#ffd23a'), ('#c01e26', '#ffffff', '#ffe45a'), ('#1f1f22', '#f2f2ee', '#e0323a')],
     [('#1377a8', '#ffffff', '#9fe4ff'), ('#f2f5f7', '#1a5a9a', '#4ac0f0'), ('#e0508a', '#ffffff', '#ffd0e4')], [('#0f6a3a', '#ffffff', '#a8f0c0'), ('#f2f6f3', '#0f6a3a', '#12a04a'), ('#0c3f5a', '#ffffff', '#7ad8c0')], [('#1f4a3a', '#f6ead0', '#e8b04a'), ('#8a2a1a', '#fff0d8', '#ffc85a'), ('#e8dcc0', '#3a2a1c', '#b8502a')],
     [('#1c3a6a', '#ffd23a', '#ffffff'), ('#b8321a', '#ffffff', '#ffd23a'), ('#2a2d30', '#ff9a2a', '#ffffff')], [('#0f5a7a', '#ffffff', '#ffd86a'), ('#5a2a6a', '#ffffff', '#e8c0f0'), ('#f0f4f6', '#1a4a7a', '#3aa0d8')], [('#234a2e', '#fbe6ee', '#ffd23a'), ('#f3e2e6', '#7a2a4a', '#e8a03a'), ('#4a2a4a', '#ffd8e6', '#f0c04a')], [('#16181d', '#f0ece0', '#c8322e'), ('#1a2c4a', '#ffffff', '#d8b45a'), ('#5a1218', '#f4e6c8', '#d8b45a')],
     [('#12324a', '#ffffff', '#6ad0e8'), ('#f4f4f2', '#1a1a1c', '#2a9ab0'), ('#20706a', '#ffffff', '#c8f4ec')], [('#2a6a8a', '#ffffff', '#ffc84a'), ('#e8872a', '#ffffff', '#5a2a10'), ('#3a6a2a', '#fff6d8', '#ffd04a')], [('#3a2015', '#f0dcb8', '#c8823a'), ('#7a1c1c', '#fff0d8', '#e8b050'), ('#1c3428', '#f0e2c0', '#c89a4a')], [('#1f5a2a', '#ffffff', '#e0342a'), ('#f2ead2', '#2a5a26', '#d83a2a'), ('#6a1f3a', '#fff0d8', '#8ac04a')],
     [('#14161c', '#e8d8b0', '#a02a3a'), ('#22304a', '#f0e8d8', '#c8a050'), ('#4a1a24', '#f4e4c8', '#c89a50')], [('#b02a5a', '#ffffff', '#ffd86a'), ('#3a2a6a', '#ffffff', '#ff8ab8'), ('#f6e8d8', '#a02a4a', '#2a8a8a')], [('#0f4f8f', '#ffffff', '#4ac8f0'), ('#f0a81a', '#1a2a4a', '#1a7ac0'), ('#0e6a72', '#ffffff', '#ffb84a')], [('#b01c1c', '#ffe45a', '#ffffff'), ('#17150f', '#ffc53a', '#ff5a1a'), ('#0e5a2e', '#ffffff', '#ffd23a')],
     [('#1a6a34', '#ffffff', '#ff4a3a'), ('#a81c1c', '#ffffff', '#ffd23a'), ('#1b1b1b', '#fff0d0', '#ff5a2a')], [('#5a3a7a', '#ffffff', '#ffc8e0'), ('#e6d8c4', '#5a2a4a', '#2a8a8a'), ('#1f5a62', '#fff4e0', '#ff9a7a')]]
OLD = {0, 1, 2, 5, 6, 8, 9, 11, 12, 13, 14, 19}; FACE = ['shrikhand', 'alfa-slab-one', 'staatliches', 'fredoka:600', 'poppins:700', 'oleo-script:700', 'black-ops-one', 'racing-sans-one', 'berkshire-swash', 'rye', 'league-spartan:700', 'lilita-one', 'abril-fatface', 'alfa-slab-one', 'limelight', 'pacifico', 'kaushan-script', 'bowlby-one', 'luckiest-guy', 'satisfy']
SUB = [['FRESH BREAD · STOTTIES · PASTIES', 'BAKED ON THE PREMISES', 'BREAD · CAKES · PIES', 'BAKERS'], ['FAMILY BUTCHERS', 'QUALITY MEATS · PIES · SAUSAGES', 'LOCAL BEEF, PORK & LAMB', 'HIGH CLASS BUTCHERS'], ['PAPERS · SWEETS · LOTTERY', 'NEWSAGENT & CONVENIENCE', 'NEWS · DRINKS · SNACKS', 'NEWS · CARDS · TOP-UPS'], ['LAUNDERETTE · SERVICE WASH', 'WASH · DRY · FOLD', 'SELF SERVICE LAUNDERETTE', 'LAUNDERETTE'],
       ['PRESCRIPTIONS · HEALTH · BEAUTY', 'DISPENSING CHEMIST', 'YOUR LOCAL PHARMACY', 'PHARMACY'], ['BREAKFASTS · SANDWICHES · TEAS', 'HOT FOOD ALL DAY', 'TEAS · COFFEES · BACON STOTTIES', 'CAFE & TAKEAWAY'], ['TOOLS · PAINT · KEYS CUT', 'HARDWARE & IRONMONGERY', 'EVERYTHING FOR THE HOME', 'DIY · TIMBER · FIXINGS'], ['DRY CLEANING · ALTERATIONS', 'SAME DAY DRY CLEANERS', 'SUITS · DRESSES · CURTAINS', 'DRY CLEANERS'],
       ['FLOWERS FOR EVERY OCCASION', 'BOUQUETS · WREATHS · PLANTS', 'FLORIST', 'WEDDINGS · FUNERALS · GIFTS'], ['TRADITIONAL BARBERS', 'CUTS · SHAVES · FADES', 'GENTLEMEN’S BARBERS', 'WALK-INS WELCOME'], ['OPTICIANS · EYE TESTS', 'GLASSES & CONTACT LENSES', 'FREE EYE TESTS', 'OPTICIANS'], ['PET FOOD · TOYS · AQUATICS', 'EVERYTHING FOR YOUR PET', 'PET SUPPLIES', 'FOOD · BEDDING · TREATS'],
       ['SHOE REPAIRS · KEYS CUT', 'COBBLERS · ENGRAVING', 'HEELS WHILE YOU WAIT', 'SHOE REPAIRS'], ['FRUIT · VEG · FLOWERS', 'FRESH EVERY MORNING', 'GREENGROCERS', 'LOCAL FRUIT & VEG'], ['BESPOKE TAILORS', 'SUITS · ALTERATIONS', 'TAILORING & REPAIRS', 'SUIT HIRE · ALTERATIONS'], ['CARDS · GIFTS · BALLOONS', 'CARDS & GIFTS', 'SOMETHING FOR EVERYONE', 'PARTY · CARDS · WRAP'],
       ['HOLIDAYS · FLIGHTS · CRUISES', 'YOUR LOCAL TRAVEL AGENT', 'CITY BREAKS · CURRENCY', 'TRAVEL AGENTS'], ['KEBABS · BURGERS · PIZZA', 'CHARCOAL GRILL', 'DONER · SHISH · WRAPS', 'KEBAB HOUSE'], ['STONE BAKED PIZZA', 'PIZZA · PARMOS · CHIPS', 'PIZZA & PASTA', 'PIZZERIA'], ['FABRIC · WOOL · HABERDASHERY', 'SEWING MACHINES & REPAIRS', 'WOOL · PATTERNS · BUTTONS', 'SEWING CENTRE']]
OWN = [["STOTTIE & SONS", "THE PROVING DRAWER", "CANNY BAKES", "THE UPPER CRUST"], ["THE CHOP SHOP", "MEAT YOUR MAKER", "PRIME SUSPECTS", "OFFAL GOOD"], ["READ ALL ABOUT IT", "THE PAPER ROUND", "CORNER NEWS", "EXTRA! EXTRA!"], ["SOAP OPERA", "DUDS & SUDS", "THE SPIN CYCLE", "WISHY WASHY"], ["QUAY PHARMACY", "THE GOOD CHEMIST", "BRACK PHARMACY", "THE PILL BOX"], ["THE PIT PONY CAFE", "CANNY CUPPA", "THE BAIT CABIN", "PET’S CAFE"], ["A SCREW LOOSE", "NUTS & BOLTS", "KNOBS & KNOCKERS", "THE TOOL SHED"], ["PRESS HERE", "STAIN ALIVE", "CLEAN GETAWAY", "THE CREASE"],
       ["PETAL PUSHERS", "FLORIST GUMP", "THE DAISY CHAIN", "BLOOMIN’ LOVELY"], ["FADE AWAY", "SHORT BACK & SIDES", "HAIR FORCE ONE", "A CUT BELOW"], ["EYE EYE PET", "FOR EYES", "SEE HERE", "THE SPEC SHOP"], ["PAWS FOR THOUGHT", "FINS & FEATHERS", "THE HAPPY HAMSTER", "SCALES & TAILS"], ["SOLE TRADER", "WELL HEELED", "COBBLERS!", "THE LAST RESORT"], ["LEEK & SONS", "THE TOP BANANA", "PLOT 14 VEG", "TATIES & THAT"], ["INSIDE LEG", "STITCHED UP", "TAILOR MAID", "THE CUTTING ROOM"], ["THINKING OF YOUSE", "BITS & BOBS", "CARD SHARPS", "PRESENT COMPANY"],
       ["GANNIN’ PLACES", "HOWAY HOLIDAYS", "TYNE TO GO", "AWAY WI’ YE"], ["DONER KNOW", "SHISH HAPPENS", "LAMB OF HOPE", "WRAP STAR"], ["PIZZA THE ACTION", "PARMO PALACE", "CRUST ALMIGHTY", "THE DOUGH BRO"], ["KNIT WITS", "THE BOBBIN BOX", "THE REEL THING", "SEW WHAT"]]
CASED = {'shrikhand', 'fredoka:600', 'poppins:700', 'oleo-script:700', 'berkshire-swash', 'pacifico', 'kaushan-script', 'satisfy', 'abril-fatface', 'league-spartan:700', 'racing-sans-one'}
SMALL = {'OF', 'THE', 'IT', 'TO', 'THAT', 'AND', 'ALL', 'ABOUT'}
def cased(n, font): return n if font not in CASED else ' '.join(w if w in ('&',) or w[0].isdigit() else w.lower() if i and w in SMALL else w[0] + w[1:].lower() for i, w in enumerate(n.split()))
def lum(c): return sum(k * (v / 12.92 if v <= .04 else ((v + .055) / 1.055) ** 2.4) for k, v in zip((.2126, .7152, .0722), hexc(c)))
def clear(a, b): x, y = sorted((lum(a), lum(b))); return (y + .05) / (x + .05)
def own(t, i):
    """A finished board. Painted and shaded for an old trade; built up and lit for a newer one."""
    name = OWN[t][i]; bg, fg, ac = P[t][i % 3]; sc = ac if clear(ac, bg) > 2.6 else fg; f = FACE[t]; old = t in OLD; a = Art(); the = name.startswith('THE ') and len(name) > 12; s = cased(name[4:] if the else name, f); tall = {'staatliches': .50, 'rye': .42, 'satisfy': .56, 'kaushan-script': .54, 'pacifico': .46}.get(f, .46); low = .335
    g = text(s, f, tall, 0, low, 'l', .01, wide=4.3); 
    if i == 1 and t not in (2, 10): g = bend(g, .05)
    if i == 3 and old: g = grow(g, 1.10)
    if g.bounds[1] < .225: hi = .97; k = min(1, (hi - .225) / (g.bounds[3] - g.bounds[1])); g = af.scale(g, k, k, origin=(0, g.bounds[1])); g = move(g, 0, .225 - g.bounds[1]); low = low + .08   # tails clear of the line below
    w = g.bounds[2]; x0 = 0
    if the: q = text('the' if f in CASED else 'THE', f, .17, -.05, low + .16, 'r'); g = fuse(g, q); x0 = q.bounds[0]
    dark = mix(bg, '#000', .55) if sum(hexc(bg)) < 1.6 else mix(bg, '#000', .25)
    if old: a.sign(g, fg, ac, .018, drop=(.030, -.036), dropc=ac if sum(hexc(bg)) < 1.6 else mix(ac, '#fff', .35), glow=.25)
    elif i == 0 or t in (17, 18): a.sign(g, fg, mix(fg, '#000', .4), .045, edge=dark, edgew=.03, drop=(.024, -.03), dropc=dark, glow=1.1)
    else: a.sign(g, fg, mix(fg, '#000', .4), .045, halo=mix(ac, '#fff', .5) if 0 else '#ffffff', glow=1.0, far=.12)
    u = text(SUB[t][i], 'oswald:600' if old else 'league-spartan:700', .115, (x0 + w) / 2, .085, 'c', .14, wide=max(1.9, (w - x0) * .92)); u = move(u, 0, -.02); b = u.bounds
    if i == 2 and not old: a.add(rbox(b[0] - .09, .035, b[2] + .09, .25, .06), ac, 0, .012, .9); a.add(u, bg, .012, .008, .2)
    else:
        a.add(u, sc if i != 2 else fg, 0, .010 if old else .016, .3 if old else .9)
        if b[0] - x0 > .16: a.add(fuse(line([(x0, .14), (b[0] - .08, .14)], .014), line([(b[2] + .08, .14), (w, .14)], .014)), sc, 0, .008, .3)
    a.put(M[t](fg, bg, ac), .92, x0 - .56, .04)
    if i == 1 and w - x0 < 3.0: a.put(M[t](fg, bg, ac), .92, w + .56, .04)
    return a.centre(), bg, fg, ac
PUBS = ["THE LAST SHIFT", "THE KEELMAN’S REST", "THE WHIPPET & CAP", "THE PIT PROP", "THE HOLLINS ARMS", "THE FERRY INN", "THE CANNY LAD", "THE LAMP ROOM"]
def led(s, col, font='righteous', border=None, sub=None):
    """A lit sign to hang in a window: coloured tube letters, some with a tube round them."""
    a = Art(); g = text(s, font, .5, 0, .25, 'c', .06); w = g.bounds[2] - g.bounds[0]; a.halo(g, col, .16, 1.6, .004); a.add(g.buffer(.012), col, .006, .012, 2.4); a.add(g.buffer(-.018), mix(col, '#fff', .8), .018, .005, 3.0)
    if border: a.neon(rbox(-w / 2 - .20, .02, w / 2 + .20, .98, .24).exterior, border, .05)
    return a
WORDS = {'OPEN': ('#ff2a2a', '#2a7aff'), 'KEBABS': ('#ff5a1a', '#ffd23a'), 'PIZZA': ('#ff3a2a', '#3aff6a'), 'CHICKEN': ('#ffd21a', '#ff3a1a'), 'BURGERS': ('#ff8a1a', '#ff3a3a'), 'FISH': ('#4ac8ff', '#ffffff'), 'VAPES': ('#c84aff', '#3affd8'), 'PHONES': ('#2ab8ff', '#ff3a9a'), 'REPAIRS': ('#3affa0', None), 'CASH': ('#ffe03a', '#ff3a2a'), 'GOLD': ('#ffc02a', '#ffffff'), 'BET': ('#3aff5a', None), 'NAILS': ('#ff5ab8', '#c87aff'), 'HAIR': ('#ff3a4a', '#4a8aff'), 'COFFEE': ('#ffb45a', None), 'BEERS': ('#ffc83a', '#3aff7a'), 'TATTOO': ('#ff2a4a', None), '24HR': ('#ff3a2a', '#ffe03a')}
if __name__ == '__main__':
    import sys, cv2, numpy as np; rows = []
    if sys.argv[2] == 'marks':
        for k in range(0, len(M), 7):
            row = []
            for t in range(k, min(k + 7, len(M))): bg, fg, ac = P[t][0] if t < 20 else ('#24344a', '#ffffff', '#ffc83a'); row.append(preview(M[t](fg, bg, ac), bg, 190, False, w=1.3, h=1.25))
            while len(row) < 7: row.append(row[0] * 0)
            rows.append(np.hstack(row))
    elif sys.argv[2] == 'leds':
        l = list(WORDS); 
        for k in range(0, 18, 3): rows.append(np.hstack([preview(led(s, *([WORDS[s][0]] + ['righteous', WORDS[s][1]])), '#101014', 130, True, w=4) for s in l[k:k + 3]]))
    else:
        for t in range(int(sys.argv[2]), int(sys.argv[3])):
            for k in (0, 2): rows.append(np.hstack([preview(o[0], o[1], 125, False, w=6.8) for o in (own(t, k), own(t, k + 1))]))
    cv2.imwrite(sys.argv[1], np.vstack(rows))
