"""Does the town make sense to somebody walking round it? Checks the plan's layout before and after Resources/World/corrections.txt, and draws it from above.
  python3 Tools/Town/layout.py check                 counts of every kind of fault, before and after; fails (exit 1) if there's a serious one that isn't on the list below, or one the corrections brought in
  python3 Tools/Town/layout.py list                  the same, every fault that's left, with its place
  python3 Tools/Town/layout.py changed               how much of the plan the corrections touch
  python3 Tools/Town/layout.py map x0 z0 x1 z1 [out.png] [before]     that part of town from above: fronts of buildings in blue, walls and fences as lines, gates in light blue, purple lines where people walk
  python3 Tools/Town/layout.py pictures folder       before and after, side by side, of every place in PLACES
  python3 Tools/Town/layout.py keep [file]           writes World/greens-keep.txt: the ground Tools/Town/greens.py must keep its trees and hedges off
Run it after a change to estates.txt, corrections.txt or the plan. plan.py reads the plan as the game does (Estates.cs, Corrections.cs); checks.py is what's looked for."""
import sys, os, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import plan, checks
from plan import dist, AWAY
HERE = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'))
FILE = os.path.join(HERE, 'Assets/HardGraft/Resources/World/corrections.txt')
# Looked at and left as they are: kind of fault, near where, why.
KNOWN = [
    ("building on somebody else's garden", -430, 142.9, 'a parade: three little shops shoulder to shoulder on Fairclough Road'),
    ("building on somebody else's garden", -430.8, 152.6, 'the same'),
    ("building on somebody else's garden", -430.8, 160.4, 'the same'),
    ('path hugs the turning head', 186, 149, 'the walk along the canal goes past the end of Narrowboat Close'),
    ('path hugs the turning head', 321, 117, 'the way through from Wilson Close to Wharf Drive goes past the end of Mooring Close'),
    ('garden in the turning head', 289, 371, 'a corner of a garden on Larch Close, under the back of the pavement'),
    ('road runs on past its last building', 1040, 700, 'Enterprise Way: a trading estate road with plots still to let'),
]
PLACES = [('kielder-green', -845, 465, -670, 560), ('coast-road-west', -1150, 685, -1070, 800), ('coast-road-middle', -425, 760, -340, 815), ('coast-road-east', 340, 750, 420, 805), ('rivet-close', 715, 415, 800, 512), ('trestle-close', 1005, 610, 1075, 675),
          ('points-close', 965, -258, 1055, -165), ('alleys-yard', -205, -170, -120, -90), ('health-centre', -860, 255, -775, 345), ('welfare-club', -1125, 150, -1040, 250), ('club-old-site', 960, -170, 1080, -95), ('churchyard', -890, -535, -770, -405), ('festival-school', 375, -15, 490, 70), ('crown-heights-school', 330, 470, 440, 715),
          ('kingsbarrow-car-park', 745, -175, 860, 100), ('saltmere-car-park', 20, 145, 145, 355), ('leisure-park-car-park', -525, -205, -415, -60), ('neon-lane-car-park', 495, -335, 610, -245), ('fire-station', 180, -345, 285, -295), ('library', 295, -320, 390, -245), ('riverside-flats', 400, -460, 520, -365), ('quayside-flats', 585, -430, 700, -330), ('old-market-flats', 100, -450, 195, -375), ('canal-docks-flats', 195, -600, 345, -440), ('factory-car-park', 590, -305, 735, -165), ('park-view-garages', -350, 300, -225, 440),
          ('garth-close', -400, -125, -330, -75), ('blandford-street', -660, -125, -540, -60), ('kiln-street', -185, 170, -115, 240), ('furnace-street', -70, 145, 0, 215), ('currier-street', -150, 0, -60, 60), ('heapstead-engine', 855, 115, 925, 225), ('signal-close', 765, -275, 835, -215), ('browning-close', -815, 65, -745, 135), ('byron-close', -790, 195, -685, 270), ('hawthorn-close', 175, 455, 245, 515), ('harbottle-close', -655, 415, -595, 460), ('cherry-close', 500, 465, 600, 590), ('hall-gardens', 755, 110, 815, 165),
          ('shambles-green', 180, -235, 285, -175), ('assembly-green', 300, -195, 400, -145), ('colliery-allotments', 985, 390, 1080, 530), ('canal-wharf', 45, -185, 110, -140)]
def known(f): return any(f[0] == k and dist((f[2], f[3]), (x, z)) < 6 for k, x, z, _ in KNOWN)
def both():
    a = plan.Plan(); fa, _ = checks.find(a); del a; b = plan.Plan(corrections=FILE); fb, _ = checks.find(b); return fa, fb, b
def main():
    do = sys.argv[1] if len(sys.argv) > 1 else 'check'
    if do in ('check', 'list'):
        fa, fb, d = both(); count = lambda l: collections.Counter((f[1], f[0]) for f in l); ca, cb = count(fa), count(fb); print(f'{"":44}{"before":>8}{"after":>8}')
        for s, k in sorted(set(ca) | set(cb), key=lambda q: (-q[0], q[1])): print(f'{["", "small    ", "worth it ", "serious  "][s]} {k:<34}{ca[s, k]:>8}{cb[s, k]:>8}')
        fresh = [f for f in fb if f[1] > 1 and not known(f) and not any(g[0] == f[0] and dist(f[2:4], g[2:4]) < 8 for g in fa)]; bad = [f for f in fb if f[1] == 3 and not known(f)]
        if do == 'list': [print(' ', f[1], f[0], (float(f[2]), float(f[3])), f[4], '' if not known(f) else '(known, left)') for f in sorted(fb, key=lambda f: (-f[1], f[0]))]
        for f in bad: print('SERIOUS', f[0], (float(f[2]), float(f[3])), f[4])
        for f in fresh: print('NEW', f[0], (float(f[2]), float(f[3])), f[4])
        print('fine' if not bad and not fresh else 'NOT fine'); sys.exit(1 if bad or fresh else 0)
    if do == 'changed':
        a = plan.Plan(); b = plan.Plan(corrections=FILE); gone = lambda p: p[0] > AWAY - 9; n = {}
        n['buildings moved or turned'] = (sum(p.house != q.house or p.yaw != q.yaw for p, q in zip(a.plots, b.plots)), len(a.plots)); n['gardens trimmed'] = (sum(p.q != q.q and p.house == q.house and p.yaw == q.yaw for p, q in zip(a.plots, b.plots)), len(a.plots))
        n['streets moved'] = (sum(s.pts != t.pts and s.cls != 'Footpath' for s, t in zip(a.streets, b.streets)), sum(s.cls != 'Footpath' for s in a.streets)); n['footpaths given a new line'] = (sum(s.pts != t.pts for s, t in zip(a.streets, b.streets)), sum(s.cls == 'Footpath' for s in a.streets))
        L = lambda d: sum(dist(p.pts[k - 1], p.pts[k]) for p in d.paths for k in range(1, len(p.pts))); n['metres of park and estate path'] = (round(L(b) - L(a)), round(L(a)))
        for k in ('surfs', 'bounds', 'items', 'cars', 'lamps'):
            x, y = getattr(a, k), getattr(b, k); at = (lambda s: s.q[0]) if k == 'surfs' else (lambda s: s.a) if k == 'bounds' else (lambda s: s.p); out = sum(not gone(at(p)) and gone(at(q)) for p, q in zip(x, y)); n[k + ' taken out, then put in'] = (f'{out} and {sum(not gone(at(q)) for q in y[len(x):])}', len(x))
        n['square metres of land changed'] = (int((a.land != b.land).sum()), a.gw * a.gh)
        for k, (v, t) in n.items(): print(f'{k:<40}{v!s:>14}  of {t}' + (f'  ({100 * v / t:.2f}%)' if isinstance(v, int) else ''))
    if do == 'keep':
        b = plan.Plan(corrections=FILE); out = ['# Ground the countryside must stay off: what corrections.txt has laid and built. Made by python3 Tools/Town/layout.py keep, read by Tools/Town/greens.py: run both again after a change to corrections.txt.']; P = lambda q: ' '.join(f'{x:.1f},{z:.1f}' for x, z in q)
        for n, v, f, why in b.touched:
            if v in ('path', 'road') and f[2] != 'grass': out.append(f'way {float(f[1]) + 1.2:.1f} | {f[3]}')
            elif v == 'bays': x, z = map(float, f[1].split(',')); out.append('area | ' + P(plan.rect((x, z), float(f[2]), int(f[3]) * 2.5 + 1.5, 6.6)))
            elif v == 'building': x, z = map(float, f[3].split()[0].split(',')); w = b.sizes.get(f[1], (8, 8, 8)); out.append('area | ' + P(plan.rect((x, z), float(f[3].split()[1]), w[0] + 4, w[2] + 4)))
            elif v == 'land' and f[1] == 'green' and 'flats' in why: out.append('area | ' + P([tuple(map(float, q.split(','))) for q in f[3].split()]))
        to = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(FILE), 'greens-keep.txt'); open(to, 'w', encoding='utf8').write('\n'.join(out) + '\n'); print(len(out) - 1, 'lines in', to)
    if do == 'map':
        q = [float(v) for v in sys.argv[2:6]]; out = sys.argv[6] if len(sys.argv) > 6 else 'map.png'; plan.draw(plan.Plan(corrections=None if 'before' in sys.argv else FILE), *q, max(1, min(12, int(1400 / max(q[2] - q[0], q[3] - q[1])))), out)
    if do == 'pictures':
        from PIL import Image, ImageDraw
        a = plan.Plan(); b = plan.Plan(corrections=FILE); os.makedirs(sys.argv[2], exist_ok=True)
        for nm, *q in PLACES:
            k = max(3, min(9, int(1000 / max(q[2] - q[0], q[3] - q[1])))); p, r = (plan.draw(d, *q, k) for d in (a, b)); im = Image.new('RGB', (p.width * 2 + 12, p.height + 18), (20, 20, 20)); im.paste(p, (0, 18)); im.paste(r, (p.width + 12, 18)); D = ImageDraw.Draw(im); D.text((4, 3), nm + ': before', fill=(255, 220, 90)); D.text((p.width + 16, 3), 'after', fill=(255, 220, 90)); im.save(os.path.join(sys.argv[2], nm + '.png'))
if __name__ == '__main__': main()
