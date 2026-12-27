"""
Long-session soak (Living World, Stage F): walk the game round a list of areas, lap after lap, and print draw
calls, triangles, geometries, textures, heap and people in each. A leak shows as geometries or textures still
climbing on the second and later laps (the first lap warms the caches).

Build first, serve the folder (http://127.0.0.1:8765), then:
  python3 tools/perf/soak.py estate:boxing,high_street:left,pub:door,casino:door 3
Each item is area:entry (the entry id the area is entered by). Slow under SwiftShader: a lap of ten areas is about
four minutes.
"""
import json, sys
from playwright.sync_api import sync_playwright
ARGS=['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist','--enable-precise-memory-info']
AREAS=sys.argv[1].split(',')
LAPS=int(sys.argv[2]) if len(sys.argv)>2 else 2
with sync_playwright() as p:
    b=p.chromium.launch(args=ARGS); pg=b.new_page(viewport={'width':844,'height':390})
    errs=[]; pg.on('pageerror', lambda e: errs.append(str(e)))
    pg.goto('http://127.0.0.1:8765/?shot=area&id=estate&x=20&calm=1'); pg.wait_for_function('window.__shot && window.__shot.ready', timeout=240000)
    for lap in range(LAPS):
        for a in AREAS:
            area,entry=a.split(":"); pg.evaluate("([a,e])=>{ window.__game.enterArea(a, e); }", [area,entry])
            for i in range(12):
                pg.evaluate("()=>{const g=window.__game; for(let k=0;k<6;k++){ g.last=g.manualTime; g.manualTime+=1000/60; g.frame(g.manualTime,true);} }")
                pg.wait_for_timeout(60)
            r=pg.evaluate("()=>{ const g=window.__game; const r=window.__perf(); return {area:g.world?.level.id, calls:r.drawCalls, tris:r.triangles, geos:r.geometries, tex:r.textures, heap:r.heapMB, people:r.people}; }")
            print(lap, json.dumps(r), flush=True)
    print('errors', errs[:5])
    b.close()
