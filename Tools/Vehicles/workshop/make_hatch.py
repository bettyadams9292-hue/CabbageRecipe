import sys, os, mods, engine, hatch_boot, hatch_body as B, hatch_fit as F, hatch_inside as I, assemble
W = os.environ.get('WHEEL')
if W: st, d, w = W.split(':'); F.WHEEL.update(style=st, dia=int(d), width=float(w), tw=float(w) + .020)
P = F.build(B.build()) + I.build(); hatch_boot.build(P); import hatch_doors; hatch_doors.doorways(P); P.append(engine.bay().part('Engine bay', sub=1)); mods.fit(P, **{k: v for k, v in (a.split('=') for a in os.environ.get('FIT', '').split(',') if a)}); no = ('Arch', 'Boot', 'Tailgate strut', 'Grab', 'Rear belt', 'Roof', 'Wheel', 'Hub', 'Brake', 'Seat', 'Sun', 'Tyre'); P = P + [p.mirrored(p.name[:-1] + 'L') for p in P if p.name.endswith(' R') and not p.name.startswith(no)]
for p in P:
    if p.name.endswith(' L') and p.parent and p.parent.endswith(' R'): p.parent = p.parent[:-1] + 'L'
mods.fixings(P); mods.ride(P, float(os.environ.get('DROP', 0))); out = sys.argv[1] if len(sys.argv) > 1 else '/tmp/parts.npz'; assemble.save(P, out); print(len(P), 'parts', sum(len(p.f) for p in P), 'faces')
