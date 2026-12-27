"""
Where a place's draw calls go: everything, then with the people hidden, then without shadows too.
  python3 tools/perf/breakdown.py pub:15
"""
import json, sys
from playwright.sync_api import sync_playwright
ARGS=['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']
area,x=sys.argv[1].split(':')
with sync_playwright() as p:
    b=p.chromium.launch(args=ARGS); pg=b.new_page(viewport={'width':844,'height':390})
    pg.goto(f'http://127.0.0.1:8765/?shot=area&id={area}&x={x}&calm=1'); pg.wait_for_function('window.__shot && window.__shot.ready', timeout=240000)
    step="()=>{const g=window.__game; for(let k=0;k<4;k++){ g.last=g.manualTime; g.manualTime+=1000/60; g.frame(g.manualTime,true);} const r=window.__perf(); return [r.drawCalls, r.triangles]; }"
    print('all', pg.evaluate(step))
    print(pg.evaluate("""()=>{ const g=window.__game, R=g.renderer; const views=[...R.views.values()]; for (const v of views) v.root ? v.root.visible=false : (v.group && (v.group.visible=false)); return views.length; }"""))
    print('no people', pg.evaluate(step))
    print(pg.evaluate("""()=>{ const g=window.__game, R=g.renderer; R.renderer.shadowMap.enabled=false; return 1; }"""))
    print('no people no shadows', pg.evaluate(step))
    # count meshes by name/parent
    print(pg.evaluate("""()=>{ const R=window.__game.renderer; const c={}; R.scene.traverseVisible(o=>{ if(o.isMesh){ let p=o; let k=''; while(p && p.parent && p.parent!==R.scene){ p=p.parent; } k=(p&&p.name)||p.type; c[k]=(c[k]||0)+1; } }); return c; }"""))
    b.close()
