#!/usr/bin/env python3
"""The underground stations in Resources/Data/levels.json: how big they are, where the doors of a standing train come, who's waiting. The room itself is Scripts/Game/Netro/NetroBelow.cs."""
import json, os, random
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/HardGraft/Resources/Data/levels.json')
t = open(P, encoding='utf-8').read(); d = json.loads(t); assert json.dumps(d, separators=(',', ':'), ensure_ascii=False) == t.rstrip('\n'), 'the file is written another way'
DOORS = [-25.33, -19.93, -11.05, -2.9, 2.9, 11.05, 19.93, 25.33]; BUSY = dict(metro_high_street=9, metro_market_square=8, metro_tanner_road=7, metro_neon_mile=8, metro_riverside=6, metro_canal_docks=4, metro_deep_line=3)
for k, n in BUSY.items():
    l = d['levels'][k]; r = random.Random(k); l['bounds'] = dict(minX=0, maxX=84, minZ=-1.6, maxZ=3.3)
    l['entries'] = [dict(id='street', x=2.2, z=0.8, facing=1), dict(id='platform', x=54.9, z=-1.0, facing=-1)]
    e = l['exits'][0]; e['x'], e['z'] = 0.6, 0.8; l['facades'][0]['x1'] = 84
    for p, x in zip(l['props'], (39.2, 64.4)): p['x'], p['z'] = x, 3.2
    l['stations'] = [dict(id='metro_board', x=44, z=0.9, label='Departures')] + [dict(id='metro_train', x=round(52 + q, 2), z=-1.4, label='Board the train') for q in DOORS]
    # People: some on the seats under the names, some standing about facing the track, a pair talking.
    seats = [x0 + s + i for x0 in (20, 36, 52, 68) for s in (3.2, 12.4) for i in (-0.96, -0.32, 0.32, 0.96)]; r.shuffle(seats); w = []; stood = []
    for i in range(n):
        if i % 3 == 0: x, z, rot, pose = round(seats.pop(), 2), 3.3, 2, 'sit'
        else:
            while True:
                x, z = round(r.uniform(24, 80), 2), round(r.uniform(-0.5, 1.4), 2)
                if all(abs(x - q) > 1.6 for q in stood + [44]): break
            stood.append(x); rot, pose = r.choice((2, 2, 2, 1, 3)), 'stand'
        w.append(dict(x=x, z=z, npc=dict(name=f'Passenger {i + 1}', seed=r.randrange(1, 9999), body=r.choice(('male', 'female')), dx=0, dz=0, rot=rot, pose=pose)))
    l['waiting'] = w
open(P, 'w', encoding='utf-8').write(json.dumps(d, separators=(',', ':'), ensure_ascii=False) + ('\n' if t.endswith('\n') else ''))
