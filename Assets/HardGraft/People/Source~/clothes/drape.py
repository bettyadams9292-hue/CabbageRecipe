# Lets a cut fall over the body as cloth: blender -b --factory-startup -P drape.py -- <shape folder> <out folder> <cut,cut>
# In: what the "dump" job writes. Out: <cut>.drape, the same garment (same uv, same bones) rounder, hanging, and drawn in where it's ribbed.
# The body is only ever something to hang it on: it's never drawn.
import bpy, bmesh, sys, os, math, struct, time, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
A = sys.argv[sys.argv.index('--')+1:]; shape, out, names = A[0], A[1], A[2].split(',')
def read(n):
    v, t, f, w = [], [], [], []
    for l in open(os.path.join(shape, n+'.obj')):
        a = l.split()
        if not a: continue
        if a[0] == 'v': v.append([float(x) for x in a[1:4]])
        elif a[0] == 'vt': t.append([float(x) for x in a[1:3]])
        elif a[0] == 'f': f.append([int(x)-1 for x in a[1:4]])
        elif a[0] == '#w': w.append({k.rsplit(':', 1)[0]: float(k.rsplit(':', 1)[1]) for k in a[1:]})
    return np.array(v), np.array(t), np.array(f), w
def flesh(who):
    bv, bf = [], []
    for k in ('1001', '1002', '1003', '1004', '1005'): v, _, f, _ = read(who+'_'+k); bf += [tuple(int(x)+len(bv) for x in q) for q in f]; bv += [tuple(x) for x in v]
    return bv, bf
def smooth(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
# who: whose body. grow: cloth to spare. ribs: how far up from the cuffs and the bottom it's drawn in, and how much. pin: what holds it up.
CUTS = {
    'hg_cut_hood_slot': dict(who='man', grow=.045, cuff=(.065, .24), wrist=.040, hug=.012, hem=(.065, .13), pin='neck', stiff=9, heavy=.38, tris=11500),
    'hg_cut_crew_f_slot': dict(who='base', grow=.035, cuff=(.06, .16), wrist=.033, hug=.010, hem=(.055, .06), pin='neck', stiff=5, heavy=.32, tris=8500),
    'hg_cut_open_slot': dict(who='man', grow=.022, cuff=None, hem=None, pin='waist', stiff=22, heavy=.5, tris=8000),
    'tights_gray_slot': dict(who='base', grow=.012, cuff=None, hem=None, pin='waist', stiff=20, heavy=.45, tris=7000)}
ARM = {'man': (Vector((.175, .063, 1.621)), Vector((.590, .073, 1.232))), 'base': (Vector((.175, .063, 1.621)), Vector((.590, .073, 1.232)))}

def go(name):
    c = CUTS[name]; t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    V, T, F, W = read(name); key = {}; weld = np.array([key.setdefault(tuple(np.round(p, 5)), len(key)) for p in V]); pos = np.zeros((len(key), 3)); pos[weld] = V; first = {int(w): i for i, w in reversed(list(enumerate(weld)))}
    # Shells: the big one's cloth; the rest (collar, hood, made by the Tailor) is kept as it is.
    par = list(range(len(key)))
    def find(x):
        while par[x] != x: par[x] = par[par[x]]; x = par[x]
        return x
    for a, b, d in weld[F]: par[find(a)] = find(b); par[find(b)] = find(d)
    shell = np.array([find(a) for a in weld[F][:, 0]]); big = max(set(shell.tolist()), key=lambda s: (shell == s).sum()); main = F[shell == big]; rest = F[shell != big]
    used = sorted(set(weld[main].ravel().tolist())); at = {w: i for i, w in enumerate(used)}; tri = [tuple(at[int(weld[k])] for k in t) for t in main]; ok = [i for i, t in enumerate(tri) if len(set(t)) == 3]
    me = bpy.data.meshes.new('cut'); me.from_pydata([tuple(pos[w]) for w in used], [], [tri[i] for i in ok]); ob = bpy.data.objects.new('cut', me); sc.collection.objects.link(ob)
    if len(me.polygons) != len(ok): raise Exception('faces lost')
    uv = me.uv_layers.new(name='uv'); uv.data.foreach_set('uv', T[main[ok].ravel()].ravel().astype(np.float32))
    for i, w in enumerate(used):
        for b, k in W[first[w]].items(): (ob.vertex_groups.get(b) or ob.vertex_groups.new(name=b)).add([i], k, 'REPLACE')
    bones = [g.name for g in ob.vertex_groups]
    # Little holes left in UMA's cut under the arms are drawn shut.
    bm = bmesh.new(); bm.from_mesh(me); seen = set()
    for v in [v for v in bm.verts if v.is_boundary]:
        if v in seen: continue
        ring, stack = [], [v]; seen.add(v)
        while stack:
            x = stack.pop(); ring.append(x)
            for e in x.link_edges:
                if e.is_boundary:
                    y = e.other_vert(x)
                    if y not in seen: seen.add(y); stack.append(y)
        mid = sum((x.co for x in ring), Vector())/len(ring)
        if max((x.co-mid).length for x in ring) < .03: print('  closed a hole of', len(ring), 'at', [round(k, 2) for k in mid]); bmesh.ops.pointmerge(bm, verts=ring, merge_co=mid)
    bm.to_mesh(me); bm.free()
    bpy.context.view_layer.objects.active = ob; ob.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.tris_convert_to_quads(face_threshold=.7, shape_threshold=.7, uvs=True); bpy.ops.object.mode_set(mode='OBJECT')
    m = ob.modifiers.new('round', 'SUBSURF'); m.levels = m.render_levels = 1; m.boundary_smooth = 'PRESERVE_CORNERS'; m.uv_smooth = 'PRESERVE_BOUNDARIES'; bpy.ops.object.modifier_apply(modifier='round'); me = ob.data
    n = len(me.vertices); P = np.empty(n*3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3); before = P.copy()
    # what holds it and what draws it in
    a, b = ARM[c['who']]; d = (b-a).normalized(); ax = np.abs(P[:, 0]); along = (ax-a.x)*d.x+(P[:, 2]-a.z)*d.z; arm = (along > .12) & (P[:, 2] > 1.16) if c['pin'] == 'neck' else np.zeros(n, bool); end = along[arm].max() if arm.any() else 0
    pin = np.zeros(n); rib = np.zeros(n); edge = set()
    bm = bmesh.new(); bm.from_mesh(me); edge = {v.index for v in bm.verts if v.is_boundary}; bm.free()
    if c['pin'] == 'neck':
        ring = np.array([P[i] for i in edge if P[i][2] > 1.5 and abs(P[i][0]) < .2]); near = np.array([np.sqrt(((ring-p)**2).sum(1)).min() if p[2] > 1.45 and abs(p[0]) < .25 else 9 for p in P]); pin = 1-smooth(.012, .055, near)
        for i in range(n):
            if arm[i] and c['cuff']: rib[i] = 1-smooth(c['cuff'][0]-.012, c['cuff'][0]+.006, end-along[i])
        low = P[~arm][:, 2].min()
        if c['hem']: rib = np.maximum(rib, np.where(arm, 0, (1-smooth(c['hem'][0]-.012, c['hem'][0]+.006, P[:, 2]-low))*c['hem'][1]/c['cuff'][1]))
    else: top = P[:, 2].max(); pin = 1-smooth(.03, .09, top-P[:, 2])
    link = [[] for _ in range(n)]
    for e in me.edges: x, y = e.vertices; link[x].append(y); link[y].append(x)
    if c['pin'] == 'neck':
        # The jacket this was cut from had a zip: its ridge is smoothed away.
        front = (np.abs(P[:, 0]) < .055) & (P[:, 1] < .03) & (P[:, 2] < 1.62) & ~arm; many = [i for i in range(n) if front[i] and i not in edge]; k = 1-smooth(.03, .055, np.abs(P[:, 0]))
        for _ in range(60):
            y = P[:, 1].copy()
            for i in many: y[i] = P[i, 1]*(1-k[i]*.6)+k[i]*.6*np.mean(P[link[i], 1])
            P[:, 1] = y
        # Cuffs grip the wrist and the bottom grips the hips, each at its own width; what's between has the cloth to spare.
        skin = BVHTree.FromPolygons(*(lambda q: (q[0], q[1]))(flesh(c['who'])))
        for side in (-1, 1):
            o = Vector((a.x*side, a.y, a.z)); w = Vector((b.x*side, b.y, b.z)); dd = (w-o).normalized(); mine = [i for i in range(n) if arm[i] and P[i, 0]*side > 0]; grip = c['cuff'][0]
            ends = [i for i in mine if end-along[i] < grip]; mid = Vector(P[ends].mean(0))
            for i in mine:
                t = 1-smooth(grip-.004, grip+.030, end-along[i])
                if t <= 0: continue
                p = Vector(P[i]); q = mid+dd*(p-mid).dot(dd); rad = (p-q); h = skin.find_nearest(q)[0]; want = c['wrist']; p2 = q+rad.normalized()*(rad.length*(1-t)+want*t); P[i] = p2-dd*.016*t
                if end-along[i] < grip: pin[i] = 1
        if c['hem']:
            up = c['hem'][0]
            for i in range(n):
                t = 0 if arm[i] else 1-smooth(up-.004, up+.03, P[i, 2]-low)
                if t <= 0: continue
                o = Vector((0, .03, P[i, 2])); w = Vector((P[i, 0], P[i, 1]-.03, 0)); L = w.length; w.normalize(); h = skin.ray_cast(o+w*.6, -w, .6)[0]; want = (h-o).length+c['hug'] if h else L; P[i, :2] = [o.x+w.x*(L*(1-t)+min(L, want)*t), o.y+w.y*(L*(1-t)+min(L, want)*t)]; P[i, 2] += .018*t
                if P[i, 2]-.018*t-low < up: pin[i] = 1
        me.vertices.foreach_set('co', P.ravel()); me.update(); rib[:] = 0
    for g, w in (('_pin', pin), ('_rib', rib)):
        vg = ob.vertex_groups.new(name=g)
        for i in range(n):
            if w[i] > 0: vg.add([i], float(w[i]), 'REPLACE')
    # the body
    bv, bf = flesh(c['who'])
    bm_ = bpy.data.meshes.new('body'); bm_.from_pydata(bv, [], bf); body = bpy.data.objects.new('body', bm_); sc.collection.objects.link(body); body.hide_render = True
    bmb = bmesh.new(); bmb.from_mesh(bm_); bmesh.ops.remove_doubles(bmb, verts=bmb.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bmb, faces=bmb.faces); bmb.to_mesh(bm_); bmb.free()
    body.modifiers.new('c', 'COLLISION'); body.collision.thickness_outer = .0035; body.collision.cloth_friction = 12; body.collision.use_culling = False
    cl = ob.modifiers.new('cloth', 'CLOTH'); s = cl.settings; s.quality = 8; s.mass = c['heavy']; s.tension_stiffness = s.compression_stiffness = c['stiff']; s.shear_stiffness = c['stiff']*.5; s.bending_model = 'ANGULAR'; s.bending_stiffness = c['stiff']*.06; s.air_damping = 3; s.tension_damping = s.compression_damping = 12; s.bending_damping = .8
    s.vertex_group_mass = '_pin'; s.pin_stiffness = 2; s.vertex_group_shrink = '_rib'; s.shrink_min = -c['grow']; s.shrink_max = -c['grow']
    k = cl.collision_settings; k.collision_quality = 4; k.distance_min = .0035; k.use_self_collision = True; k.self_distance_min = .002; k.self_friction = 6
    N = 46; sc.frame_start = 1; sc.frame_end = N; cl.point_cache.frame_start = 1; cl.point_cache.frame_end = N
    for f in range(1, N+1): sc.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get(); em = ob.evaluated_get(dg).to_mesh(); Q = np.empty(n*3); em.vertices.foreach_get('co', Q); Q = Q.reshape(-1, 3).copy(); ob.evaluated_get(dg).to_mesh_clear()
    if not np.isfinite(Q).all(): raise Exception('blew up')
    ob.modifiers.remove(cl); me.vertices.foreach_set('co', Q.ravel()); me.update(); mv = np.sqrt(((Q-before)**2).sum(1)); print(f'{name}: {n} points, moved {mv.mean()*1000:.1f} mm, most {mv.max()*1000:.0f}, {time.time()-t0:.0f} s', flush=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, name+'.blend')); np.savez(os.path.join(out, name+'.npz'), before=before, rest=rest, V=V)
for n in names:
    try: go(n)
    except Exception as e: import traceback; traceback.print_exc()
