# Cuts a garment from scratch to fit a body: blender -b --factory-startup -P pattern.py -- <shape folder> <out folder> <garment>
# The body is only measured. It's taken out of the file before anything is drawn or saved.
import mathutils, mathutils.geometry, bpy, bmesh, sys, os, math, time, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
A = sys.argv[sys.argv.index('--')+1:]; shape, out, name = A[:3]; t0 = time.time()
CUT = {
 'hoodie': dict(who='man', kind='top', ease=.011, hem=.975, cuff=.014, neck=(1.690, 1.625), loose=(.0095, .015), slack=.009, under='hg_cut_open_slot', wrist=.0065, grip=(.065, .065), stiff=7, heavy=.38, faces=5200),
 'jumper': dict(who='man', kind='top', ease=.009, hem=1.000, cuff=.014, neck=(1.690, 1.625), loose=(.006, .009), slack=.006, under='hg_cut_open_slot', wrist=.005, grip=(.055, .055), stiff=4, heavy=.32, faces=4800),
 'jumper_f': dict(who='base', kind='top', ease=.009, hem=1.000, cuff=.014, neck=(1.685, 1.612), loose=(.006, .009), slack=.006, under='tights_gray_slot', wrist=.005, grip=(.055, .055), stiff=4, heavy=.32, faces=4600),
 'jeans': dict(who='man', kind='legs', ease=.011, top=1.165, ankle=.170, hem=.040, leg=.066, straight=.9, loose=(.022, .013), spare=.002, grip=(.04, 0), stiff=20, heavy=.5, faces=4600),
 'jeans_f': dict(who='base', kind='legs', ease=.007, top=1.190, ankle=.170, hem=.034, leg=.058, straight=.8, loose=(.010, .005), spare=.0, grip=(.04, 0), stiff=18, heavy=.45, faces=4600),
 'chinos': dict(who='man', kind='legs', ease=.010, top=1.165, ankle=.170, hem=.046, leg=.066, straight=.78, loose=(.018, .010), spare=.002, grip=(.04, 0), stiff=14, heavy=.42, faces=4600, fold=.72, seed=23),
 'chinos_f': dict(who='base', kind='legs', ease=.007, top=1.190, ankle=.170, hem=.042, leg=.058, straight=.68, loose=(.009, .004), spare=.0, grip=(.04, 0), stiff=13, heavy=.38, faces=4600, fold=.72, seed=29)}[name]
def say(*a): print('>>', *a, f'{time.time()-t0:.0f}s', flush=True)
def read(n):
    v, f, w, b = [], [], [], {}
    for l in open(os.path.join(shape, n+'.obj')):
        a = l.split()
        if not a: continue
        if a[0] == 'v': v.append([float(x) for x in a[1:4]])
        elif a[0] == 'f': f.append([int(x.split('/')[0])-1 for x in a[1:4]])
        elif a[0] == '#w': w.append({k.rsplit(':', 1)[0]: float(k.rsplit(':', 1)[1]) for k in a[1:]})
        elif a[0] == '#b': b[a[1]] = Vector([float(x) for x in a[2:5]])
    return v, f, w, b
V, F, W, B = [], [], [], {}
for k in ('1001', '1002', '1003', '1004', '1005'): v, f, w, b = read(CUT['who']+'_'+k); F += [[i+len(V) for i in t] for t in f]; V += v; W += w; B.update(b)
SV, SF = list(V), [list(t) for t in F]
if CUT.get('under'): v, f, _, _ = read(CUT['under']); SF += [[i+len(SV) for i in t] for t in f]; SV += v
say('bones', {k: [round(x, 3) for x in B[k]] for k in ('RightArm', 'RightForeArm', 'RightHand', 'RightUpLeg', 'RightLeg', 'RightFoot') if k in B})
sc = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def obj(n, v, f): m = bpy.data.meshes.new(n); m.from_pydata([tuple(x) for x in v], [], [tuple(t) for t in f]); m.update(); o = bpy.data.objects.new(n, m); sc.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True); return o
def only(o):
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
def weld(o, d=1e-5): b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=d); bmesh.ops.holes_fill(b, edges=[e for e in b.edges if e.is_boundary], sides=0); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free()
top = CUT['kind'] == 'top'
# 1. the body, a little bigger, and smoothed till only what cloth would follow is left
ob = obj('cloth', SV, SF); weld(ob)
def mod(o, t, **k):
    m = o.modifiers.new(t, t)
    for a, b in k.items(): setattr(m, a, b)
    only(o); bpy.ops.object.modifier_apply(modifier=m.name)
mod(ob, 'REMESH', mode='VOXEL', voxel_size=.009); mod(ob, 'DISPLACE', strength=CUT['ease'], mid_level=0); mod(ob, 'REMESH', mode='VOXEL', voxel_size=.009); mod(ob, 'SMOOTH', factor=.5, iterations=28 if top else 16); mod(ob, 'DISPLACE', strength=CUT['ease']*.35, mid_level=0); say('block', len(ob.data.vertices))
# 2. cut to length
SEWN = []
if top and name in ('hoodie', 'jumper', 'jumper_f'):
    q_, u_ = [], []
    for l in open(os.path.join(shape, {'hoodie': 'hg_cut_hood_slot', 'jumper': 'hg_cut_crew_slot', 'jumper_f': 'hg_cut_crew_f_slot'}[name]+'.obj')):
        a = l.split()
        if a and a[0] == 'v': q_.append(Vector([float(x) for x in a[1:4]]))
        elif a and a[0] == 'vt': u_.append(float(a[1]))
    lo_ = min((u for u in u_ if u > .884), default=None)
    if lo_ is not None: SEWN = [q for q, u in zip(q_, u_) if .884 < u < lo_+.0015]; SEWN = sorted({tuple(round(x, 4) for x in q) for q in SEWN}, key=lambda q: math.atan2(q[0], -(q[1]-.04))); SEWN = [Vector(q) for q in SEWN]
    say('sewn on by', len(SEWN), 'points, front', [round(x, 3) for x in min(SEWN, key=lambda q: q.y)] if SEWN else '', 'back', [round(x, 3) for x in max(SEWN, key=lambda q: q.y)] if SEWN else '')
def slice_(o, at, no):
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.bisect_plane(b, geom=b.verts[:]+b.edges[:]+b.faces[:], dist=1e-6, plane_co=at, plane_no=no, clear_outer=True); b.to_mesh(o.data); b.free()
if top:
    sh, el, wr = B['RightArm'], B['RightForeArm'], B['RightHand']; d = (wr-el).normalized()
    for s in (1, -1): slice_(ob, Vector((wr.x*s, wr.y, wr.z))+Vector((d.x*s, d.y, d.z))*CUT['cuff'], Vector((d.x*s, d.y, d.z)))
    b = bmesh.new(); b.from_mesh(ob.data); bmesh.ops.bisect_plane(b, geom=b.verts[:]+b.edges[:]+b.faces[:], dist=1e-6, plane_co=(0, 0, CUT['hem']), plane_no=(0, 0, -1)); bmesh.ops.delete(b, geom=[f for f in b.faces if f.calc_center_median().z < CUT['hem'] and abs(f.calc_center_median().x) < .40], context='FACES'); b.to_mesh(ob.data); b.free()
    zb, zf = CUT['neck']; bend = 9.; yb, yf = .1, -.03
    if SEWN: a, b = max(SEWN, key=lambda q: q.y), min(SEWN, key=lambda q: q.y); zb, zf, yb, yf = a.z+.004, b.z+.004, a.y, b.y; bend = 3.
    co = ob.data.vertices
    for v in co: v.co.z -= bend*v.co.x**2 # a collar's a curve: bent flat, cut straight, bent back
    slice_(ob, Vector((0, (yb+yf)/2, (zb+zf)/2)), Vector((0, -(zb-zf), yb-yf)).normalized())
    for v in ob.data.vertices: v.co.z += bend*v.co.x**2
else: slice_(ob, Vector((0, 0, CUT['top'])), Vector((0, 0, 1))); slice_(ob, Vector((0, 0, CUT['ankle'])), Vector((0, 0, -1)))
b = bmesh.new(); b.from_mesh(ob.data); left = set(b.verts); best = []
while left:
    st = [left.pop()]; g = [st[0]]
    while st:
        for e in st.pop().link_edges:
            for q in e.verts:
                if q in left: left.remove(q); st.append(q); g.append(q)
    if len(g) > len(best): best = g
keep = set(best); bmesh.ops.delete(b, geom=[q for q in b.verts if q not in keep], context='VERTS'); b.to_mesh(ob.data); b.free(); say('cut', len(ob.data.vertices))
# 3. even squares, the same both sides
only(ob); m = bmesh.new(); m.from_mesh(ob.data); bmesh.ops.remove_doubles(m, verts=m.verts, dist=.0015); bmesh.ops.triangulate(m, faces=m.faces); m.to_mesh(ob.data); m.free()
mod(ob, 'DECIMATE', decimate_type='COLLAPSE', ratio=CUT['faces']*2/len(ob.data.polygons), use_symmetry=True, symmetry_axis='X', use_collapse_triangulate=True)
for _ in range(6): # every point to the middle of its neighbours, kept on the surface: what makes the triangles one size
    m = bmesh.new(); m.from_mesh(ob.data); m.normal_update(); to = {}
    for v in m.verts:
        if v.is_boundary: q = [e.other_vert(v).co for e in v.link_edges if e.is_boundary]
        else: q = [e.other_vert(v).co for e in v.link_edges]
        if not q: continue
        d_ = (sum(q, Vector())/len(q)-v.co)*.5; to[v] = v.co+(d_ if v.is_boundary else d_-v.normal*d_.dot(v.normal))
    for v, p in to.items(): v.co = p
    bmesh.ops.beautify_fill(m, faces=m.faces, edges=[e for e in m.edges if not e.is_boundary]); m.to_mesh(ob.data); m.free()
# the shins carried on down past the foot, once the rest is even
if not top:
    b = bmesh.new(); b.from_mesh(ob.data)
    for k in range(8): es = [e for e in b.edges if e.is_boundary and max(v.co.z for v in e.verts) < .3]; g_ = bmesh.ops.extrude_edge_only(b, edges=es)['geom']; [setattr(v.co, 'z', v.co.z-(CUT['ankle']-CUT['hem'])/8) for v in g_ if isinstance(v, bmesh.types.BMVert)]
    bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 3]); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(ob.data); b.free()
r = 'evened'; me = ob.data
b = bmesh.new(); b.from_mesh(me); loops = []; seen = set()
for e in b.edges:
    if e.is_boundary and e not in seen:
        st = [e]; seen.add(e); g = []
        while st:
            x = st.pop(); g.append(x)
            for q in x.verts:
                for y in q.link_edges:
                    if y.is_boundary and y not in seen: seen.add(y); st.append(y)
        c = sum(((x.verts[0].co+x.verts[1].co)/2 for x in g), Vector())/len(g); loops.append((len(g), [round(k, 2) for k in c], round(sum(x.calc_length() for x in g), 2)))
say(r, 'points', len(b.verts), 'faces', len(b.faces), 'thin ones', sum(min(e.calc_length() for e in f.edges) < .35*max(e.calc_length() for e in f.edges) for f in b.faces), 'bad edges', sum(len(e.link_faces) > 2 for e in b.edges), 'edge mm', round(1000*sum(e.calc_length() for e in b.edges)/len(b.edges), 1)); say('openings', loops); b.free()

def smooth_(a, b, x): t = min(1, max(0, (x-a)/(b-a))); return t*t*(3-2*t)
# 4. which piece of cloth each bit belongs to, and the seams between them
def ground(p): return Vector((abs(p.x), p.y, p.z))
if top:
    d1, d2 = (el-sh).normalized(), (wr-el).normalized(); L1 = (el-sh).length; L = L1+(wr-el).length+CUT['cuff']
    def arm(p):
        q = ground(p); t1 = (q-sh).dot(d1); return (t1, sh+d1*t1, d1) if t1 < L1 else (L1+(q-el).dot(d2), el+d2*(q-el).dot(d2), d2)
    def sleeve(p): return arm(p)[0] > .055+.25*max(0, 1.60-p.z)*0 and abs(p.x) > .205 and p.z > 1.14
    def under(p): # round the sleeve, 0 along the top, half a turn underneath
        _, c_, d_ = arm(p); q = ground(p)-c_; side = Vector((0, 1, 0)); up = d_.cross(side); up = up if up.z > 0 else -up; return math.atan2(q.dot(side), q.dot(up))
    def piece(p): return (2 if p.x > 0 else 3) if sleeve(p) else (0 if p.y < side_y(p.z) else 1)
else:
    def piece(p): return (0 if p.y < side_y(p.z) else 1)+(2 if p.x > 0 else 0)
P = np.array([v.co for v in me.vertices]); mid = {}
for k in range(0, 200):
    q = P[(np.abs(P[:, 2]-k*.01) < .03) & ((np.abs(P[:, 0]) < .20) if top else True)]
    if len(q): mid[k] = (q[:, 1].min()+q[:, 1].max())/2
def side_y(z): return mid.get(int(round(z*100)), mid[min(mid, key=lambda k: abs(k-z*100))])
m = bmesh.new(); m.from_mesh(me); m.faces.ensure_lookup_table(); which = [piece(f.calc_center_median()) for f in m.faces]
for _ in range(4): # no stray teeth along a seam
    which = [max(set(g), key=g.count) if g.count(which[f.index]) < 2 else which[f.index] for f in m.faces for g in [[which[e.link_faces[0].index if e.link_faces[1] is f else e.link_faces[1].index] for e in f.edges if len(e.link_faces) == 2]+[which[f.index]]]]
for e in m.edges:
    if len(e.link_faces) < 2: continue
    a_, b_ = e.link_faces; e.seam = which[a_.index] != which[b_.index]
    if top and not e.seam and which[a_.index] > 1: e.seam = abs(under(a_.calc_center_median())-under(b_.calc_center_median())) > math.pi
say('pieces', [which.count(k) for k in range(4)], 'seam edges', sum(e.seam for e in m.edges)); m.to_mesh(me); m.free()
only(ob); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=.006); bpy.ops.uv.minimize_stretch(iterations=40); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=.008, rotate=True); bpy.ops.object.mode_set(mode='OBJECT'); uv = np.empty(len(me.loops)*2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2); uv[:, 0] *= .875 if top else 1; me.uv_layers[0].data.foreach_set('uv', uv.ravel()) # the strip at the right's kept for a hood or collar
# 5. it moves with the body: each point with the skin nearest to it
kd = KDTree(len(V))
for i, v in enumerate(V): kd.insert(v, i)
kd.balance(); ww = []
for v in me.vertices:
    g = {}
    at_ = v.co.copy() # a hem hangs from the shin: it doesn't bend with the foot
    if not top and at_.z < .21: at_ = Vector((at_.x, min(at_.y, .09), .21))
    for co, i, dist in kd.find_n(at_, 6):
        for k, x in W[i].items(): k = k[:k.index('HandFinger')]+'Hand' if top and 'HandFinger' in k else k; g[k] = g.get(k, 0)+x/(dist+.004) # a cuff goes with the hand, never with the thumb
    s = sum(g.values()); ww.append({k: x/s for k, x in g.items()})
link = [[] for _ in me.vertices]
for e in me.edges: a_, b_ = e.vertices; link[a_].append(b_); link[b_].append(a_)
for _ in range(4):
    nw = []
    for i, g in enumerate(ww):
        h = {k: x*.5 for k, x in g.items()}
        for j in link[i]:
            for k, x in ww[j].items(): h[k] = h.get(k, 0)+x*.5/len(link[i])
        nw.append(h)
    ww = nw
for i, g in enumerate(ww):
    g = sorted(g.items(), key=lambda q: -q[1])[:4]; s = sum(x for _, x in g)
    for k, x in g: (ob.vertex_groups.get(k) or ob.vertex_groups.new(name=k)).add([i], x/s, 'REPLACE')
# A top hangs from wherever it's widest above, and comes in again only slowly: it bridges, it doesn't cling.
if top:
    A_, Z0 = 48, .9; tab = np.zeros((A_, 80)); torso_ = [i for i in range(len(P)) if not sleeve(Vector(P[i])) and P[i][2] < 1.50 and abs(P[i][0]) < .24]
    for i in torso_: x, y, z = P[i][0], P[i][1]-.03, P[i][2]; a_ = int((math.atan2(x, -y)/math.tau+.5)*A_) % A_; k = int((z-Z0)*100); tab[a_, k] = max(tab[a_, k], math.hypot(x, y)) if 0 <= k < 80 else 0
    for _ in range(3): tab = np.where(tab > 0, tab, np.maximum.reduce([np.roll(tab, 1, 0), np.roll(tab, -1, 0), np.pad(tab, ((0, 0), (1, 0)))[:, :-1], np.pad(tab, ((0, 0), (0, 1)))[:, 1:]])) # gaps
    hang = tab.copy()
    for k in range(80):
        for q in range(k+1, min(80, k+46)): hang[:, k] = np.maximum(hang[:, k], tab[:, q]-CUT.get('fall', .16)*(q-k)*.01)
        for q in range(max(0, k-14), k): hang[:, k] = np.maximum(hang[:, k], tab[:, q]-.55*(k-q)*.01)
    for _ in range(4): hang = (np.roll(hang, 1, 0)+np.roll(hang, -1, 0)+2*hang)/4; hang[:, 1:-1] = (hang[:, :-2]+hang[:, 2:]+2*hang[:, 1:-1])/4
    for i in torso_:
        x, y, z = P[i][0], P[i][1]-.03, P[i][2]; r_ = math.hypot(x, y); af = (math.atan2(x, -y)/math.tau+.5)*A_-.5; kf = min(78.9, max(0, (z-Z0)*100-.5)); a0, k0 = int(math.floor(af)), int(kf); fa, fk = af-a0, kf-k0
        want = sum(hang[(a0+da) % A_, k0+dk]*(fa if da else 1-fa)*(fk if dk else 1-fk) for da in (0, 1) for dk in (0, 1)); w = (1-smooth_(1.38, 1.50, z))*(1-smooth_(.17, .23, abs(x))*smooth_(1.30, 1.40, z)); s_ = 1+max(0, want-r_)/max(r_, .01)*w; P[i][0] = x*s_; P[i][1] = y*s_+.03
    me.vertices.foreach_set('co', P.ravel()); me.update()
# Trousers fall straight from wherever the leg's widest to the next place it touches, and on to a hem as wide as it's cut: they don't follow the calf.
if not top:
    skin_ = BVHTree.FromPolygons([tuple(v) for v in V], [tuple(t) for t in F]); A_, NZ = 48, 96; z1_, z0_ = .90, CUT['hem']; zs = np.linspace(z0_, z1_, NZ); kz = (NZ-1)/(z1_-z0_); ht = np.array([v.normal[:] for v in me.vertices])
    rg = np.random.default_rng(CUT.get('seed', 7 if CUT['who'] == 'man' else 11)); FOLDS = {1: [], -1: []} # angle round the leg (0 in front), height, slope, how far round, how thick, how deep
    for sg in (1, -1):
        for _ in range(7): FOLDS[sg].append((math.pi+rg.normal(0, .55), .61+rg.uniform(-.085, .085), rg.choice((-1, 1))*rg.uniform(.015, .05), rg.uniform(.45, .9), rg.uniform(.011, .017), rg.uniform(.0025, .0048)))
        for _ in range(9): FOLDS[sg].append((rg.normal(0, 1.1), rg.uniform(.085, .25), rg.choice((-1, 1))*rg.uniform(.010, .045), rg.uniform(.5, 1.1), rg.uniform(.011, .017), rg.uniform(.0025, .0052)))
        for _ in range(4): FOLDS[sg].append((rg.uniform(-1.0, .5), rg.uniform(.76, .87), rg.uniform(.03, .08), rg.uniform(.35, .7), rg.uniform(.012, .018), rg.uniform(.002, .0036)))
        for _ in range(4): FOLDS[sg].append((rg.normal(0, .7), rg.uniform(.50, .58), rg.choice((-1, 1))*rg.uniform(.02, .05), rg.uniform(.35, .7), rg.uniform(.012, .018), rg.uniform(.0015, .003)))
    def mid_at(sg, z): q = P[(P[:, 0]*sg > 0) & (np.abs(P[:, 2]-z) < .02)]; return np.array([(q[:, 0].min()+q[:, 0].max())/2, (q[:, 1].min()+q[:, 1].max())/2])
    for sg in (1, -1):
        c1, c0 = mid_at(sg, .76), mid_at(sg, .19); ax_ = lambda z, c0=c0, c1=c1: c0+(c1-c0)*((z-.19)/.57); tab = np.zeros((A_, NZ)); mine = [i for i in range(len(P)) if P[i][0]*sg > 0 and P[i][2] < z1_]
        for i in mine:
            o = P[i][:2]-ax_(P[i][2]); a_ = int((math.atan2(o[0]*sg, -o[1])/math.tau+.5)*A_) % A_; k = min(NZ-1, max(0, int(round((P[i][2]-z0_)*kz)))); tab[a_, k] = max(tab[a_, k], math.hypot(*o))
        for _ in range(8): tab = np.where(tab > 0, tab, np.maximum.reduce([np.roll(tab, 1, 0), np.roll(tab, -1, 0), np.pad(tab, ((0, 0), (1, 0)))[:, :-1], np.pad(tab, ((0, 0), (0, 1)))[:, 1:]]))
        foot = zs < .165; tab[:, foot] = (CUT['leg']*(1+.42*np.maximum(0, np.cos((np.arange(A_)+.5)/A_*math.tau-math.pi))**1.4))[:, None]; hull = tab.copy() # wider in front, to sit on the shoe
        for a_ in range(A_):
            h = []
            for k in range(NZ): # the line a string would take, pulled tight down the outside
                while len(h) > 1 and (tab[a_, h[-1]]-tab[a_, h[-2]])*(k-h[-2]) <= (tab[a_, k]-tab[a_, h[-2]])*(h[-1]-h[-2]): h.pop()
                h.append(k)
            hull[a_] = np.interp(np.arange(NZ), h, tab[a_, h])
        want = tab+(hull-tab)*CUT['straight']
        for _ in range(5): want = (np.roll(want, 1, 0)+np.roll(want, -1, 0)+2*want)/4; want[:, 1:-1] = (want[:, :-2]+want[:, 2:]+2*want[:, 1:-1])/4
        for i in mine:
            x, y, z = P[i]; c_ = ax_(z); o = P[i][:2]-c_; r_ = math.hypot(*o); th = math.atan2(o[0]*sg, -o[1]); af = (th/math.tau+.5)*A_-.5; a0 = int(math.floor(af)); fa = af-a0; kf = min(NZ-1.001, max(0, (z-z0_)*kz)); k0 = int(kf); fk = kf-k0
            R = sum(want[(a0+da) % A_, k0+dk]*(fa if da else 1-fa)*(fk if dk else 1-fk) for da in (0, 1) for dk in (0, 1)); w = 1-smooth_(.78, z1_, z); R = r_+(R-r_)*w
            for ta, zf, tilt, half, thick, deep in FOLDS[sg]:
                dt = (th-ta+math.pi)%math.tau-math.pi; R += deep*CUT.get('fold', 1)*math.exp(-(dt/half)**2)*math.exp(-((z-zf-tilt*dt)/thick)**2)*w*smooth_(z0_, z0_+.03, z)
            lim = (abs(c_[0])-.004)/max(.05, -o[0]*sg/max(r_, 1e-6)) if o[0]*sg < 0 else 9; R = min(R, lim); P[i][:2] = c_+o*(R/max(r_, 1e-6)); P[i][2] += .030*(.5+.5*math.cos(th))**3*(1-smooth_(z0_, .20, z)) # and shorter there, by what the instep takes up
    for i in range(len(P)): # close at the waist, so a shirt goes over it
        k_ = smooth_(1.06, 1.13, P[i][2])
        if k_ > 0: h_, n_, _, _ = skin_.find_nearest(Vector(P[i])); n_ = n_ if (Vector(P[i])-h_).dot(n_) >= 0 else -n_; P[i] = P[i]*(1-k_)+np.array(h_+n_*.0035)*k_
    me.vertices.foreach_set('co', P.ravel()); me.update()
# 6. looser between the ribs than at them, then let it hang
smooth = lambda a, b, x: (lambda t: t*t*(3-2*t))(min(1, max(0, (x-a)/(b-a)))); me.update(); nor = [v.normal.copy() for v in me.vertices]; n = len(me.vertices); pin = [0.]*n; lo = P[:, 2].min() if not top else CUT['hem']; edge = set()
m = bmesh.new(); m.from_mesh(me); edge = {v.index for v in m.verts if v.is_boundary}; m.free(); neck = [Vector(P[i]) for i in edge if P[i][2] > 1.5 and abs(P[i][0]) < .2] if top else []
for i, v in enumerate(me.vertices):
    p = Vector(P[i])
    if top:
        if sleeve(p): e_ = L-arm(p)[0]; g = CUT['grip'][0]; out_ = smooth(g, g+.05, e_)*CUT['loose'][0]*smooth(-.02, .22, arm(p)[0]); pin[i] = 1-smooth(g-.004, g+.006, e_); v.co = p+nor[i]*out_-Vector((arm(p)[2].x*(1 if p.x > 0 else -1), 0, arm(p)[2].z))*CUT.get('slack', .016)*(1-smooth(g, g+.10, e_))
        else:
            e_ = p.z-lo; g = CUT['grip'][1]; out_ = smooth(g, g+.06, e_)*CUT['loose'][1]; near = min((p-q).length for q in neck); out_ *= smooth(.10, .32, near); pin[i] = max(1-smooth(g-.004, g+.006, e_), 1-smooth(.015, .05, near)); v.co = p+nor[i]*out_+Vector((0, 0, .012*(1-smooth(g, g+.12, e_))))
    else: e_ = P[:, 2].max()-p.z; g = CUT['grip'][0]; pin[i] = 1-smooth(g-.01, g+.03, e_)
me.update(); vg = ob.vertex_groups.new(name='_pin')
for i, x in enumerate(pin):
    if x > 0: vg.add([i], x, 'REPLACE')
me.update()
if top:
    skin_ = BVHTree.FromPolygons([tuple(v) for v in V], [tuple(t) for t in F]); nb = [[] for _ in range(n)]
    for e in me.edges: a_, b_ = e.vertices; nb[a_].append(b_); nb[b_].append(a_)
    for i, v in enumerate(me.vertices): # the ribbing grips the wrist
        p = Vector(P[i])
        if sleeve(p):
            t = 1-smooth(CUT['grip'][0]-.002, CUT['grip'][0]+.022, L-arm(p)[0])
            if t > 0: h_, n_, _, _ = skin_.find_nearest(v.co); n_ = n_ if (v.co-h_).dot(n_) >= 0 else -n_; v.co = v.co.lerp(h_+n_*CUT['wrist'], t)
    cuffs = [i for i in range(n) if sleeve(Vector(P[i])) and i not in edge and L-arm(Vector(P[i]))[0] < CUT['grip'][0]+.02]
    for _ in range(3):
        new_ = {i: sum((me.vertices[j].co for j in nb[i]), Vector())/len(nb[i]) for i in cuffs}
        for i, q in new_.items(): me.vertices[i].co = me.vertices[i].co.lerp(q, .5)
    if SEWN: # the neck's edge goes exactly where the hood's does, a hair under it, and what's near it follows
        ring = [i for i in edge if P[i][2] > 1.5 and abs(P[i][0]) < .2]; go_ = {}
        for i in ring:
            p = me.vertices[i].co; best = min((mathutils.geometry.intersect_point_line(p, a, b) + (a, b) for a, b in zip(SEWN, SEWN[1:]+SEWN[:1]) if (a-b).length > 1e-5), key=lambda q: (p-(q[2] if q[1] < 0 else q[3] if q[1] > 1 else q[0])).length); go_[i] = (best[2] if best[1] < 0 else best[3] if best[1] > 1 else best[0])-p
        k2 = KDTree(len(ring)); [k2.insert(me.vertices[i].co, j) for j, i in enumerate(ring)]; k2.balance(); put = {}
        for i, v in enumerate(me.vertices):
            if v.co.z > 1.5 and abs(v.co.x) < .25: _, j, d = k2.find(v.co); w = 1-smooth(0, .055, d); put[i] = v.co+go_[ring[j]]*w
        for i, q in put.items(): me.vertices[i].co = q
        say('neck moved up to', round(1000*max(q.length for q in go_.values())), 'mm')
    me.update()
before = np.array([v.co for v in me.vertices]); BF = SF if top else [t for t in SF if min(SV[i][2] for i in t) > .11] # a leg hangs past the foot, not on it
body = obj('body', SV, BF); weld(body); mod(body, 'REMESH', mode='VOXEL', voxel_size=.007); mod(body, 'SMOOTH', factor=.5, iterations=3)
inside = BVHTree.FromPolygons([v.co.copy() for v in body.data.vertices], [tuple(p.vertices) for p in body.data.polygons]); moved_ = 0
for v in me.vertices: # nothing starts inside what it's to hang on
    if not top and v.co.z < .25: continue
    h_, n_, _, d_ = inside.find_nearest(v.co)
    if h_ is not None and (v.co-h_).dot(n_) < .0045 and d_ < .05: v.co = h_+n_*.0045; moved_ += 1
me.update(); before = np.array([v.co for v in me.vertices]); say('let out', moved_); body.hide_render = True; body.modifiers.new('c', 'COLLISION'); body.collision.thickness_outer = .0035; body.collision.cloth_friction = 12
cl = ob.modifiers.new('cloth', 'CLOTH'); s = cl.settings; s.quality = 8; s.mass = CUT['heavy']; s.tension_stiffness = s.compression_stiffness = CUT['stiff']; s.shear_stiffness = CUT['stiff']*.5; s.bending_model = 'ANGULAR'; s.bending_stiffness = CUT['stiff']*.06; s.air_damping = 3; s.tension_damping = s.compression_damping = 12; s.bending_damping = .8; s.vertex_group_mass = '_pin'; s.pin_stiffness = 2; s.shrink_min = s.shrink_max = -CUT.get('spare', .015)
k = cl.collision_settings; k.collision_quality = 4; k.distance_min = .0035; k.use_self_collision = True; k.self_distance_min = .002; k.self_friction = 6; N = 40; sc.frame_start = 1; sc.frame_end = N; cl.point_cache.frame_start = 1; cl.point_cache.frame_end = N
for f in range(1, (N if top else 1)+1): sc.frame_set(f)
dg = bpy.context.evaluated_depsgraph_get(); em = ob.evaluated_get(dg).to_mesh(); Q = np.empty(n*3); em.vertices.foreach_get('co', Q); Q = Q.reshape(-1, 3).copy()
if not np.isfinite(Q).all(): raise Exception('blew up')
ob.modifiers.remove(cl)
# The cut edges come off the hanging uneven: each is made one clean ring again, and what's near it goes with it.
if top:
    nx = {}
    for e in me.edges:
        a_, b_ = e.vertices
        if a_ in edge and b_ in edge: nx.setdefault(a_, []).append(b_); nx.setdefault(b_, []).append(a_)
    left = set(nx)
    while left:
        ring = [left.pop()]
        while True:
            q = [j for j in nx[ring[-1]] if j in left]
            if not q: break
            ring.append(q[0]); left.discard(q[0])
        R0 = Q[ring]; c_ = R0.mean(0)
        if len(ring) < 12 or (c_[2] > 1.5 and abs(c_[0]) < .15): continue
        arm_ = abs(c_[0]) > .3; ax = np.array((d2.x*(1 if c_[0] > 0 else -1), d2.y, d2.z)) if arm_ else np.array((0., 0., 1.)); t_ = (R0-c_)@ax; flat_ = R0-c_-t_[:, None]*ax; size = np.linalg.norm(flat_, axis=1).mean()
        for _ in range(14 if arm_ else 5): flat_ = flat_*.5+(np.roll(flat_, 1, 0)+np.roll(flat_, -1, 0))*.25; t_ = t_*.5+(np.roll(t_, 1)+np.roll(t_, -1))*.25
        flat_ *= size/np.linalg.norm(flat_, axis=1).mean(); R1 = c_+flat_+(t_*(.0 if arm_ else .35))[:, None]*ax; go_ = R1-R0; kr = KDTree(len(ring)); [kr.insert(R0[j], j) for j in range(len(ring))]; kr.balance(); far_ = .030
        for i in range(n):
            _, j, d_ = kr.find(Q[i]); d_ < far_ and Q.__setitem__(i, Q[i]+go_[j]*(1-smooth(0, far_, d_)))
        say('edge made even', 'cuff' if arm_ else 'hem', len(ring), 'points, most', round(1000*np.abs(go_).max()), 'mm')
me.vertices.foreach_set('co', Q.ravel()); me.update()
for v in me.vertices:
    if not top and v.co.z < .25: continue
    h_, n_, _, d_ = inside.find_nearest(v.co)
    if h_ is not None and (v.co-h_).dot(n_) < .0035 and d_ < .04: v.co = h_+n_*.0035
me.update(); Q = np.array([v.co for v in me.vertices]); mv = np.sqrt(((Q-before)**2).sum(1)); say('hung: moved', round(mv.mean()*1000, 1), 'mm, most', round(mv.max()*1000))
bpy.data.objects.remove(body, do_unlink=True); bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, name+'.blend'))

# 7. a turned-in hem wherever there's an edge to see, and out to a file Unity can sew up
FILE = {'hoodie': 'hg_cut_hood', 'jumper': 'hg_cut_crew', 'jumper_f': 'hg_cut_crew_f', 'jeans': 'hg_cut_jeans', 'jeans_f': 'hg_cut_jeans_f', 'chinos': 'hg_cut_chinos', 'chinos_f': 'hg_cut_chinos_f'}[name]; DONOR = {'hoodie': 'hg_cut_hood_slot', 'jumper': 'hg_cut_crew_slot', 'jumper_f': 'hg_cut_crew_f_slot'}.get(name)
m = bmesh.new(); m.from_mesh(me); m.normal_update(); uvl = m.loops.layers.uv.active
inward = {} # which way is up the cloth, and which way is out of it, as they were at the edge itself
for deep_, back_ in ((.0005, .0022), (.014, .0010)): # over the edge, then up inside
    es = [e for e in m.edges if e.is_boundary and not (SEWN and top and min(v.co.z for v in e.verts) > 1.5)]; at = {}
    for e in es:
        f = e.link_faces[0]
        for v in e.verts: at.setdefault(v, [Vector(), v.normal.copy()]); mid_ = f.calc_center_median(); d_ = mid_-v.co; at[v][0] += d_
    luv = {(e, v): next(l[uvl].uv.copy() for l in e.link_faces[0].loops if l.vert is v) for e in es for v in e.verts}; new = {}
    for v, (d_, n_) in at.items(): d_ = (d_-n_*d_.dot(n_)); d_ = d_.normalized() if d_.length > 1e-6 else Vector((0, 0, 1)); d_, n_ = inward.get(v, (d_, n_)); q = m.verts.new(v.co+d_*deep_-n_*back_, v); q.normal = -n_ if deep_ > .01 else n_; new[v] = q; inward[q] = (d_, n_)
    for e in es:
        lp = next(l for l in e.link_faces[0].loops if l.edge is e); a_, b_ = lp.vert, lp.link_loop_next.vert; f = m.faces.new((b_, a_, new[a_], new[b_])); f.smooth = True
        for l in f.loops: src_ = l.vert if l.vert in (a_, b_) else (a_ if l.vert is new[a_] else b_); l[uvl].uv = luv[(e, src_)]
    m.normal_update()
bmesh.ops.triangulate(m, faces=m.faces); m.to_mesh(me); m.free(); me.update()
names_ = [g.name for g in ob.vertex_groups]; uvd = me.uv_layers[0].data; key, P2, N2, U2, W2, T2 = {}, [], [], [], [], []
for poly in me.polygons:
    tri_ = []
    for li in poly.loop_indices:
        vi = me.loops[li].vertex_index; u_ = tuple(round(x, 5) for x in uvd[li].uv); k_ = (vi, u_)
        if k_ not in key:
            key[k_] = len(P2); v = me.vertices[vi]; P2.append(tuple(v.co)); N2.append(tuple(v.normal)); U2.append(u_); g = sorted(((names_[q.group], q.weight) for q in v.groups if names_[q.group] != '_pin'), key=lambda q: -q[1])[:4]; s_ = sum(x for _, x in g); W2.append([(b_, x/s_) for b_, x in g])
        tri_.append(key[k_])
    T2.append(tri_)
def outward(P_, T_): P_ = np.array(P_); T_ = np.array(T_); c_ = np.cross(P_[T_[:, 1]]-P_[T_[:, 0]], P_[T_[:, 2]]-P_[T_[:, 0]]); mid_ = P_[T_].mean(1); o_ = mid_-np.stack([np.zeros(len(mid_)), np.full(len(mid_), .03), mid_[:, 2]], 1); torso_ = np.abs(mid_[:, 0]) < .2; return (c_*o_).sum(1)[torso_].sum() > 0
if DONOR: # what UMA's shape and our Tailor made of the neck (hood, collar) stays, and sits on top of it
    v_, t_, f_, w_ = [], [], [], []
    for l in open(os.path.join(shape, DONOR+'.obj')):
        a = l.split()
        if not a: continue
        if a[0] == 'v': v_.append([float(x) for x in a[1:4]])
        elif a[0] == 'vt': t_.append([float(x) for x in a[1:3]])
        elif a[0] == 'f': f_.append([int(x.split('/')[0])-1 for x in a[1:4]])
        elif a[0] == '#w': w_.append([(q.rsplit(':', 1)[0], float(q.rsplit(':', 1)[1])) for q in a[1:]])
    want = outward(v_, f_); 
    if outward(P2, T2) != want: T2 = [[a, c, b] for a, b, c in T2]
    keep_ = [f for f in f_ if t_[f[0]][0] > .884]; nn = np.zeros((len(v_), 3)); V_ = np.array(v_); weld_ = {}; idx = [weld_.setdefault(tuple(np.round(q, 5))+(0,), i) for i, q in enumerate(v_)]
    shell = {}; par = list(range(len(v_)))
    def find(x):
        while par[x] != x: par[x] = par[par[x]]; x = par[x]
        return x
    for a, b, c in keep_: par[find(a)] = find(b); par[find(b)] = find(c)
    fn = {}
    for f in keep_: c_ = np.cross(V_[f[1]]-V_[f[0]], V_[f[2]]-V_[f[0]])*(1 if want else -1); [fn.__setitem__((find(i), tuple(np.round(V_[i], 5))), fn.get((find(i), tuple(np.round(V_[i], 5))), 0)+c_) for i in f]
    off = {}
    for f in keep_:
        tri_ = []
        for i in f:
            if i not in off: off[i] = len(P2); q = fn[(find(i), tuple(np.round(V_[i], 5)))]; P2.append(tuple(v_[i])); N2.append(tuple(q/max(1e-9, np.linalg.norm(q)))); U2.append(tuple(t_[i])); W2.append(w_[i][:4])
            tri_.append(off[i])
        T2.append(tri_)
bones_ = sorted({b for w in W2 for b, _ in w}); at_ = {b: i for i, b in enumerate(bones_)}
import struct
with open(os.path.join(out, FILE+'.cut'), 'wb') as h:
    h.write(struct.pack('<ii', len(P2), len(T2)*3))
    for A_ in (P2, N2, U2): h.write(np.array(A_, '<f4').tobytes())
    h.write(np.array(T2, '<i4').tobytes()); h.write(struct.pack('<i', len(bones_)))
    for b in bones_: q = b.encode(); h.write(bytes([len(q)])+q)
    for w in W2: h.write(bytes([len(w)])); [h.write(struct.pack('<if', at_[b], x)) for b, x in w]
with open(os.path.join(out, 'flat', FILE+'.bin'), 'wb') as h: h.write(struct.pack('<ii', len(P2), len(T2)*3)); [h.write(np.array(A_, '<f4').tobytes()) for A_ in (P2, U2)]; h.write(np.array(T2, '<i4').tobytes())
say('sewn', FILE, len(P2), 'points', len(T2), 'triangles', len(bones_), 'bones')
