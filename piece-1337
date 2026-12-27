"""
Production benchmark (docs/production/BENCHMARKS.md): the representative scenes of the production audit, one after
another in one page, with what each costs.

Build first and serve the folder on http://127.0.0.1:8765, then:
  python3 tools/perf/bench.py > /tmp/bench.json

Per scene it records draw calls, triangles, geometries, textures, people and the JS heap (counts: these mean the same
on any machine), and the main-thread time of the area change and of a game frame (CPU milliseconds on this machine).

Under SwiftShader (no GPU here) the GPU work runs on the CPU as well, so the frame times are NOT game frame rates:
compare them only with other runs of this script on the same machine. Real frame pacing needs a real phone and PC.
"""
import json, sys, time
from playwright.sync_api import sync_playwright

ARGS = ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--enable-precise-memory-info']
BASE = 'http://127.0.0.1:8765/'
# `&stream=real` leaves the districts next door to the background budget, as in play; `&lazy=1` loads model sets as
# play does. Pass other query text as the first argument (e.g. '&park=0' to measure without keeping the street).
EXTRA = '&stream=real' + (sys.argv[1] if len(sys.argv) > 1 else '')

# (name, area, x or None, extra JS run after arriving)
SCENES = [
    ('starter property', 'home', 'start', None),
    ('busy high street', 'high_street', 'left', 40),
    ('crowded pub', 'pub', 'door', None),
    ('casino', 'casino', 'door', None),
    ('gym', 'boxing_gym', 'door', None),
    ('police station', 'police_station', 'door', None),
    ('subway station', 'metro_high_street', 'street', None),
    ('generated town', 't1d1', 'left', None),
    ('estate (back home)', 'estate', 'home', 20),
]

STEP = """(n)=>{ const g=window.__game, now=window.__realNow; const t0=now();
  for(let k=0;k<n;k++){ g.last=g.manualTime; g.manualTime+=1000/60; g.frame(g.manualTime,true); }
  return (now()-t0)/n; }"""
STATS = """()=>{ const g=window.__game, r=window.__perf(); const w=g.world;
  return {area: w?.level.id, drawCalls:r.drawCalls, triangles:r.triangles, geometries:r.geometries, textures:r.textures,
    people:r.people, heapMB:r.heapMB, enemies: w? w.enemies.filter(e=>!e.isKO).length:0,
    civilians: w? w.civilians.length:0, domNodes: document.getElementsByTagName('*').length}; }"""
ENTER = """([a,e,x])=>{ const g=window.__game, now=window.__realNow; const opts = x===null ? {} : {at:{x, z:0}};
  const t0=now(); g.enterArea(a, e, opts); return now()-t0; }"""


def settle(pg, area, timeout=120):
    """Wait (real time) until the area is up, stepping frames so background work runs."""
    end = time.time() + timeout
    while time.time() < end:
        pg.evaluate(STEP, 2)
        if pg.evaluate("(a)=>{const g=window.__game; return g.state==='playing' && g.world && g.world.level.id===a}", area):
            return True
        pg.wait_for_timeout(100)
    return False


def main():
    out = {'note': 'SwiftShader software rendering: counts are comparable anywhere; ms are this machine only', 'scenes': []}
    with sync_playwright() as p:
        b = p.chromium.launch(args=ARGS)
        ctx = b.new_context(viewport={'width': 844, 'height': 390}, has_touch=True, is_mobile=True)
        pg = ctx.new_page()
        errs = []
        pg.on('pageerror', lambda e: errs.append(str(e)))
        sent = {'n': 0, 'bytes': 0}

        def on_resp(r):
            try:
                l = r.headers.get('content-length')
                sent['n'] += 1
                sent['bytes'] += int(l) if l else 0
            except Exception:
                pass
        pg.on('response', on_resp)

        # 1. Fresh start: the real menu (not a shot page), then what it has fetched once idle.
        t0 = time.time()
        pg.goto(BASE + '?perf')
        pg.wait_for_selector('.hg-menu', timeout=120000)
        menu_s = time.time() - t0
        pg.wait_for_timeout(15000)
        out['startup'] = {'menu_seconds_wall': round(menu_s, 1), 'requests_first_15s': sent['n'], 'mb_first_15s': round(sent['bytes'] / 1048576, 1)}

        # Shot page from here: deterministic, fights calmed, every model set loaded (as shot pages do).
        pg.goto(BASE + '?shot=area&id=estate&x=20&calm=1' + EXTRA)
        pg.wait_for_function('window.__shot && window.__shot.ready', timeout=240000)
        pg.evaluate("()=>{ const s=window.__game.progress.save; s.tutorial.active=null; for (const k of Object.keys(s.flags)) if(k.startsWith('cleared:')) delete s.flags[k]; }")
        for name, area, entry, x in SCENES:
            ms = pg.evaluate(ENTER, [area, entry, x])
            ok = settle(pg, area)
            pg.evaluate(STEP, 30)
            frame = pg.evaluate(STEP, 60)
            s = pg.evaluate(STATS)
            s.update({'scene': name, 'ok': ok, 'enter_main_thread_ms': round(ms, 1), 'frame_ms_cpu': round(frame, 1)})
            out['scenes'].append(s)
            print(json.dumps(s), file=sys.stderr, flush=True)

        # Large combat: eight lads on the high street.
        pg.evaluate(ENTER, ['high_street', 'left', 40])
        settle(pg, 'high_street')
        pg.evaluate("()=>{ const w=window.__game.world; w.ambush(8,true); }")
        pg.evaluate(STEP, 30)
        frame = pg.evaluate(STEP, 60)
        s = pg.evaluate(STATS)
        s.update({'scene': 'large fight', 'frame_ms_cpu': round(frame, 1)})
        out['scenes'].append(s)

        # Moving train: on the platform with the train running in.
        pg.evaluate(ENTER, ['metro_high_street', 'street', None])
        settle(pg, 'metro_high_street')
        frame = pg.evaluate(STEP, 90)
        s = pg.evaluate(STATS)
        s.update({'scene': 'subway, train moving', 'frame_ms_cpu': round(frame, 1)})
        out['scenes'].append(s)

        # The phone open on Maps.
        pg.evaluate(ENTER, ['high_street', 'left', 40])
        settle(pg, 'high_street')
        t = pg.evaluate("()=>{ const g=window.__game, now=window.__realNow; const t0=now(); g.togglePhone(); g.phone.go?.('map'); return now()-t0; }")
        pg.wait_for_timeout(1500)
        frame = pg.evaluate(STEP, 60)
        s = pg.evaluate(STATS)
        s.update({'scene': 'phone open on Maps', 'open_ms': round(t, 1), 'frame_ms_cpu': round(frame, 1)})
        out['scenes'].append(s)
        pg.evaluate("()=>{ const g=window.__game; g.togglePhone(); }")

        # District transitions: five round trips, to see what stays behind.
        trips = []
        for i in range(5):
            for a, e, x in (('high_street', 'left', 20), ('pub', 'door', None), ('estate', 'home', 20)):
                ms = pg.evaluate(ENTER, [a, e, x])
                settle(pg, a)
                pg.evaluate(STEP, 20)
                st = pg.evaluate(STATS)
                trips.append({'lap': i, 'area': a, 'enter_ms': round(ms, 1), 'geometries': st['geometries'], 'textures': st['textures'], 'heapMB': st['heapMB']})
        out['transitions'] = trips
        out['errors'] = errs[:10]
        b.close()
    print(json.dumps(out, indent=1))


if __name__ == '__main__':
    main()
