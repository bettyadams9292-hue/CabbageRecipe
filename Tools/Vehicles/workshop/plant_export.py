"""Into the game: python3 plant_export.py digger [more]. Every part of a machine becomes one mesh: what each point is made of and its colour, how much light reaches it (baked) and whether it's on an edge that
would wear; then four lighter versions of the same points for further off. Written to Resources/Plant/<id>.bytes, read by Town/Plant.cs, drawn by Look/Machine.shader."""
import sys, os, math, struct, ctypes, importlib, collections; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import bpy, numpy as np, meshoptimizer as mo, yard, plant_decals
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/HardGraft/Resources/Plant/')
class Any(dict):
    def __missing__(s, k): m = bpy.data.materials.new(k); s[k] = m; return m
def gather(Y, glass=('GLASS', 'CLEAR')):
    dg = bpy.context.evaluated_depsgraph_get(); P, N, S, U, C, G, K = [], [], [], [], [], [], []; n = 0; per = collections.Counter()
    for o in Y.col.objects:
        e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); T = len(me.loop_triangles)
        if not T: e.to_mesh_clear(); continue
        li = np.zeros(T * 3, np.int32); me.loop_triangles.foreach_get('loops', li); vi = np.zeros(T * 3, np.int32); me.loop_triangles.foreach_get('vertices', vi); mi = np.zeros(T, np.int32); me.loop_triangles.foreach_get('material_index', mi); co = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3); nn = np.zeros(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', nn); nn = nn.reshape(-1, 3); mats = [m.name for m in me.materials]; uv = np.zeros((T * 3, 2))
        if me.uv_layers: u = np.zeros(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', u); uv = u.reshape(-1, 2)[li]
        P.append(co[vi][:, [0, 2, 1]]); N.append(nn[li][:, [0, 2, 1]]); S.append(np.array([mats[i] for i in mi])); U.append(uv); turn = (np.arange(T * 3).reshape(-1, 3)[:, [0, 2, 1]]).ravel(); P[-1], N[-1], U[-1] = P[-1][turn], N[-1][turn], U[-1][turn]; K.append(np.full(T, n)); n += 1; per[o.name.split(' ', 1)[1].split('.')[0]] += T; e.to_mesh_clear()
    P, N, S, U, K = np.vstack(P), np.vstack(N), np.concatenate(S), np.vstack(U), np.concatenate(K); return P, N, S, U, K, per
def edges(P, N, S, K):
    """a corner of a face worth chipping: a thin face that turns from its neighbours within about a centimetre"""
    T = P.reshape(-1, 3, 3); f = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); a = np.linalg.norm(f, axis=1); f = f / (a[:, None] + 1e-12); L = np.stack([np.linalg.norm(T[:, (i + 1) % 3] - T[:, i], axis=1) for i in range(3)], 1); thin = a / (L.max(1) + 1e-9); spread = np.stack([(N.reshape(-1, 3, 3)[:, i] * N.reshape(-1, 3, 3)[:, (i + 1) % 3]).sum(1) for i in range(3)], 1).min(1); # a sliver of a flat face isn't an edge: a way of facing that has a good share of its part's whole area
    key = np.c_[K, np.round(f * 40)].astype(np.int64); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.reshape(-1); own = np.bincount(inv, a)[inv]; whole = np.bincount(K, a)[K]; return np.repeat(((thin < .0085) & (spread < .985) & (own < whole * .05)).astype(float), 3)
def light(P, keep, samples=40, dist=.55):
    """how much sky each corner sees, baked here so the game needn't work it out"""
    if not keep.any(): return np.ones(len(P))
    me = bpy.data.meshes.new('ao'); q = P[keep][:, [0, 2, 1]]; r, inv = np.unique(np.round(q, 4), axis=0, return_inverse=True); inv = inv.reshape(-1, 3); good = (inv[:, 0] != inv[:, 1]) & (inv[:, 1] != inv[:, 2]) & (inv[:, 0] != inv[:, 2]); me.vertices.add(len(r)); me.vertices.foreach_set('co', r.ravel().astype(np.float32)); t = inv[good][:, ::-1]; me.loops.add(len(t) * 3); me.loops.foreach_set('vertex_index', t.ravel().astype(np.int32)); me.polygons.add(len(t)); me.polygons.foreach_set('loop_start', np.arange(0, len(t) * 3, 3, dtype=np.int32)); me.update(calc_edges=True); ca = me.color_attributes.new('ao', 'FLOAT_COLOR', 'CORNER'); me.color_attributes.active_color = ca; sc = bpy.context.scene; o = bpy.data.objects.new('ao', me); sc.collection.objects.link(o); m = bpy.data.materials.new('ao'); m.use_nodes = True; me.materials.append(m)
    g = bpy.data.meshes.new('floor'); g.from_pydata([(-30, -30, -.004), (30, -30, -.004), (30, 30, -.004), (-30, 30, -.004)], [], [(0, 1, 2, 3)]); go = bpy.data.objects.new('floor', g); sc.collection.objects.link(go); w = bpy.data.worlds.new('w'); sc.world = w; w.light_settings.distance = dist
    for q_ in bpy.data.objects: q_.hide_render = q_ not in (o, go); q_.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o; sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.render.bake.target = 'VERTEX_COLORS'; bpy.ops.object.bake(type='AO'); c = np.zeros(len(t) * 12, np.float32); ca.data.foreach_get('color', c); c = c.reshape(-1, 3, 4)[:, ::-1, 0]; full = np.ones((len(inv), 3)); full[good] = c; out = np.ones(len(P)); out[keep] = full.ravel(); [bpy.data.objects.remove(x) for x in (o, go)]; return out
def write(id, Y, size=None, levels=(1, .42, .14, .035, .010), tint=None):
    P, N, S, U, K, per = gather(Y); indoor = id.split('.')[0] in ('it', 'fit', 'furn', 'home', 'trade', 'shop', 'works', 'hall'); stock = id.startswith(('it.', 'home.', 'trade.', 'shop.', 'works.', 'hall.')); dd = np.where(np.isin(S, ('DECAL',) if stock else ('DECAL', 'POSTER', 'CLOTH')))[0]; dt = (dd[:, None] * 3 + [0, 2, 1]).ravel(); P, N, U, S, K = np.vstack([P, P[dt]]), np.vstack([N, -N[dt]]), np.vstack([U, U[dt]]), np.r_[S, S[dd]], np.r_[K, K[dd]]; T = len(S); print(T, 'triangles'); gl = np.isin(S, ('GLASS', 'CLEAR')); dec = np.isin(S, ('DECAL', 'POSTER', 'CLOTH')); solid = np.repeat(~gl & ~dec, 3); ao = light(P, solid | np.repeat(np.isin(S, ('POSTER', 'CLOTH')), 3) if indoor else solid); ed = edges(P, N, S, K); ed[~solid] = 0
    so = np.array([yard.SORTS.index(s) if s in yard.SORTS else {'GLASS': 0, 'CLEAR': 1}[s] if s in ('GLASS', 'CLEAR') else yard.SORTS.index(s.split(':')[0]) for s in S]); tc = {**yard.LIKE, **(tint or {})}; col = np.array([tc.get(s, tc.get(s.split(':')[0], (.5, .5, .5))) if ':' not in s or s in tc else tuple(float(x) for x in s.split(':')[1].split(',')) for s in S]); col = np.repeat(col, 3, 0); pr = np.repeat(np.isin(S, ('POSTER', 'CLOTH')), 3); col[pr] = np.clip(ao[pr], 0, 1)[:, None] if indoor else col[pr]; so = np.repeat(so, 3); uv = np.where(np.repeat(dec, 3)[:, None] | np.isin(np.repeat(S, 3), ('SCREEN',))[:, None], U, np.c_[ao, ed])
    F = np.c_[P, N, np.clip(col, 0, 1) ** (1 / 2.2), so / 255., uv]; small = min(1, float(np.linalg.norm(P.max(0) - P.min(0)))) if indoor else 1; key = np.round(np.c_[P * (4000 if small > .12 else 40000), N * 60, col * 255, so, np.where(np.repeat(dec, 3)[:, None], U * 4096, np.c_[ao * 24, ed * 2])]).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.reshape(-1).astype(np.uint32); V_ = F[first]
    def sets(mask):
        idx = inv[np.repeat(mask, 3)]; out = []
        if not len(idx): return [idx] * len(levels)
        pos = V_[:, :3].astype(np.float32).copy(order='C'); tri = idx.reshape(-1, 3); part = K[mask]; ext = {}
        for k in np.unique(part): q = pos[tri[part == k].ravel()]; ext[k] = np.linalg.norm(q.max(0) - q.min(0))
        big = np.array([ext[k] for k in part]); dc = np.isin(S[mask], ('DECAL', 'POSTER', 'CLOTH')); attr = np.c_[V_[:, 3:6] * .35, V_[:, 6:9] * .6, V_[:, 9:10] * 40].astype(np.float32).copy(order='C')
        for l, share in enumerate(levels):
            if l == 0: out.append(mo_order(idx, len(V_))); continue
            least = (0, .035, .10, .30, .8)[l] * small; k = (big > least) & (~dc | (l < 4) | stock); src = tri[k & ~dc].ravel().astype(np.uint32).copy(); want = int(len(tri) * share) * 3; dst = np.zeros_like(src); n = len(src)
            if n > want: n = simplify(dst, src, pos, attr, want, ((0, .0012, .005, .018, .06) if indoor else (0, .004, .015, .05, .15))[l])
            else: dst = src
            res = dst[:n]
            if n > want * 1.35 and l >= 2:   # many small separate pieces won't thin politely: then just as few as asked, near enough from there
                d2 = np.zeros_like(src); m = sloppy(d2, src, pos, want, (0, 0, .012, .03, .08)[l]); res = d2[:m] if 0 < m < n else res
            out.append(mo_order(np.r_[res, tri[k & dc].ravel()].astype(np.uint32), len(V_)))
        return out
    A, B = sets(~gl), sets(gl); n = len(V_); size = size or tuple(P.max(0) - P.min(0)); os.makedirs(OUT, exist_ok=True)
    with open(OUT + id + '.bytes', 'wb') as f:
        f.write(struct.pack('<4sii3fi', b'HGPL', 1, n, *size, len(levels))); rec = np.zeros(n, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('u', '<f2', 2)])); rec['p'] = V_[:, :3]; rec['n'][:, :3] = np.round(V_[:, 3:6] * 127); rec['c'] = np.round(V_[:, 6:10] * 255); rec['u'] = V_[:, 10:12]; f.write(rec.tobytes()); wide = n > 65535
        for s in (A, B):
            for t in s: f.write(struct.pack('<i', len(t))); f.write(t.astype('<u4' if wide else '<u2').tobytes())
    print(id, n, 'points', [len(t) // 3 for t in A], 'glass', [len(t) // 3 for t in B], 'size', np.round(size, 2), os.path.getsize(OUT + id + '.bytes') // 1024, 'KB', 'edge', round(float(ed.mean()), 2), 'light', round(float(ao[solid].mean()), 2)); return per
def sloppy(d, src, pos, want, err): return mo.simplify_sloppy(d, src, pos, target_index_count=want, target_error=err)
def simplify(d, src, pos, attr, want, err):
    from meshoptimizer._loader import lib; p = lambda a, t: a.ctypes.data_as(ctypes.POINTER(t)); z = ctypes.c_size_t; w = np.ones(attr.shape[1], np.float32); fl = ctypes.c_float; lib.meshopt_simplifyWithAttributes.restype = z; lib.meshopt_simplifySloppy.restype = z; return lib.meshopt_simplifyWithAttributes(p(d, ctypes.c_uint), p(src, ctypes.c_uint), z(len(src)), p(pos, fl), z(len(pos)), z(12), p(attr, fl), z(attr.strides[0]), p(w, fl), z(len(w)), ctypes.c_void_p(None), z(want), fl(err), ctypes.c_uint(32 | 8), ctypes.c_void_p(None))
def mo_order(idx, n): idx = np.ascontiguousarray(idx, np.uint32); d = np.zeros_like(idx); len(idx) and mo.optimize_vertex_cache(d, idx, len(idx), n); return d if len(idx) else idx
def fresh(name): bpy.ops.wm.read_factory_settings(use_empty=True); Y = yard.Yard(name); Y.mats = Any(); return Y
if __name__ == '__main__':
    plant_decals.sheet()
    import sitekit, shells, plant3, fittings, goods, sheds, home, trade, trade2, dress, ironmongery, pubfit, beergarden, carpark, pubroom, garden, security, street, counters, counters2, machines, halls, loft; sitekit.MAKES.update({**loft.MAKES, **shells.MAKES, **plant3.MAKES, **fittings.MAKES, **goods.MAKES, **sheds.MAKES, **home.MAKES, **trade.MAKES, **trade2.MAKES, **dress.MAKES, **ironmongery.MAKES, **pubfit.MAKES, **beergarden.MAKES, **carpark.MAKES, **pubroom.MAKES, **garden.MAKES, **security.MAKES, **street.MAKES, **counters.MAKES, **counters2.MAKES, **machines.MAKES, **halls.MAKES})
    for who in sys.argv[1:]:
        if who in sitekit.MAKES: Y = fresh(who); sitekit.MAKES[who](Y); per = write(who, Y)
        else: Y = fresh(who); importlib.import_module(who).build(Y); per = write(who, Y); print(per.most_common(22))
