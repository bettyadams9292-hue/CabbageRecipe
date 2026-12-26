"""Blender: a dog's skin laid out flat again: a few big pieces cut where the coat hides it (middle of the back and belly, inside
of the legs), so hair can be painted along the way it lies. The layout it came with is kept as 'Old' to read its colours from."""
import bpy, bmesh, math
from mathutils import Vector

PART = {}
for n in ('pelvis', 'spine1', 'spine2', 'chest', 'root'): PART[n] = 'trunk'
for n in ('neck1', 'neck2'): PART[n] = 'neck'
for n in ('tail1', 'tail2', 'tail3', 'tail4'): PART[n] = 'tail'
PART.update(head='head', jaw='jaw', tongue='jaw')
for s in 'LR':
    PART['scapula_' + s] = 'trunk'; PART['eye_' + s] = 'head'
    for n in ('ear1_', 'ear2_'): PART[n + s] = 'ear_' + s
    for n in ('upperarm_', 'forearm_', 'pastern_', 'toes_'): PART[n + s] = 'fore_' + s
    for n in ('thigh_', 'shin_', 'hock_', 'hindpaw_'): PART[n + s] = 'hind_' + s

def lay_out(o, sk, S, coat=0, size=4096):
    me = o.data; bm = bmesh.new(); bm.from_mesh(me); n = len(bm.faces)
    bmesh.ops.dissolve_degenerate(bm, dist=4e-5, edges=[e for e in bm.edges if all(f.material_index == coat for f in e.link_faces)])
    for _ in range(3):                                                  # slivers can't be laid flat: their short side goes
        thin = [min(f.edges, key=lambda e: e.calc_length()) for f in bm.faces if f.material_index == coat and f.calc_area() < .02 * max(e.calc_length() for e in f.edges) ** 2]
        if not thin: break
        bmesh.ops.collapse(bm, edges=list({e for e in thin if e.is_valid and not e.is_boundary and e.calc_length() < .0012}), uvs=False)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3]); print('THIN', o.name, n - len(bm.faces)); bm.to_mesh(me); bm.free(); me.uv_layers[0].name = 'Old'; me.uv_layers.new(name='UVMap', do_init=True); me.uv_layers.active = me.uv_layers['UVMap']; me.uv_layers['UVMap'].active_render = True
    names = {g.index: g.name for g in o.vertex_groups}; B = sk.data.bones; W = [{names[g.group]: g.weight for g in v.groups} for v in me.vertices]
    def axis_x(part, z):
        """Where the middle of this leg is at a height."""
        s = part[-1]; m = mids[part].get(round(z / .006))
        if m and z < B['pastern_' + s if part[0] == 'f' else 'hock_' + s].head_local.z + .02: return (m[0] + m[1]) / 2
        js = [B[n + s].head_local for n in (('upperarm_', 'forearm_', 'pastern_', 'toes_') if part[0] == 'f' else ('thigh_', 'shin_', 'hock_', 'hindpaw_'))]
        for a, b in zip(js, js[1:]):
            if a.z >= z >= b.z: return a.x + (b.x - a.x) * (a.z - z) / max(1e-6, a.z - b.z)
        return js[0].x if z > js[0].z else js[-1].x
    reg = {}; mids = {a + s: {} for a in ('fore_', 'hind_') for s in 'LR'}
    for v, w in zip(me.vertices, W):                                    # the middle of each foot, measured
        for part, m in mids.items():
            if sum(x for n, x in w.items() if PART[n] == part) > .5:
                q = m.setdefault(round(v.co.z / .006), [9, -9]); q[0] = min(q[0], v.co.x); q[1] = max(q[1], v.co.x)
    for p in me.polygons:
        if p.material_index != coat: continue
        t = {}
        for i in p.vertices:
            for n, w in W[i].items(): t[PART[n]] = t.get(PART[n], 0) + w
        r = max(t, key=t.get); c = p.center
        if r in ('trunk', 'neck', 'head'): r += '+' if c.x > 0 else '-'
        elif r == 'tail': r += '+' if p.normal.x > 0 else '-'
        elif r[:3] == 'ear': r += 'f' if p.normal.y < 0 else 'b'
        elif r[:4] in ('fore', 'hind') and c.z < .022 * S['k'] and p.normal.z < -.55: r += 'u'
        elif r[:4] in ('fore', 'hind'): r += 'o' if (c.x - axis_x(r, c.z)) * (1 if r[5] == 'L' else -1) > 0 else 'i'
        reg[p.index] = r
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); fs = [f for f in bm.faces if f.index in reg]
    for _ in range(12):                                                 # the edges between pieces: straightened, no strays
        new = {}
        for f in fs:
            n = [(reg[g.index], e.calc_length()) for e in f.edges for g in e.link_faces if g is not f and g.index in reg]; t = {}
            for r, l in n: t[r] = t.get(r, 0) + l
            if t:
                b = max(t, key=t.get)
                if b != reg[f.index] and t[b] > t.get(reg[f.index], 0) * 1.05 and not (b[-1] in '+-' and reg[f.index][:-1] == b[:-1]): new[f.index] = b
        reg.update(new)
    for _ in range(6):
        seen = set(); moved = 0
        for f in fs:
            if f.index in seen: continue
            isl, q = [f], [f]; seen.add(f.index)
            while q:
                for e in q.pop().edges:
                    for g in e.link_faces:
                        if g.index in reg and g.index not in seen and reg[g.index] == reg[f.index]: seen.add(g.index); isl.append(g); q.append(g)
            if len(isl) < 60:
                t = {}
                for x in isl:
                    for e in x.edges:
                        for g in e.link_faces:
                            if g.index in reg and reg[g.index] != reg[f.index]: t[reg[g.index]] = t.get(reg[g.index], 0) + e.calc_length()
                if t:
                    b = max(t, key=t.get); moved += 1
                    for x in isl: reg[x.index] = b
        if not moved: break
    for e in bm.edges:
        r = {reg.get(f.index) for f in e.link_faces}; e.seam = len(r) > 1
    for f in bm.faces: f.select_set(f.index in reg)
    bm.to_mesh(me); bm.free()
    for x in bpy.context.selected_objects: x.select_set(False)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE')
    bpy.ops.uv.select_all(action='SELECT')
    def bad():
        """The worst piece's spread against its real size: a piece that failed to lie flat is hundreds of times too long."""
        bpy.ops.object.mode_set(mode='OBJECT'); uv = me.uv_layers['UVMap'].data; box, area = {}, {}
        for p in me.polygons:
            if p.index not in reg: continue
            r = reg[p.index]; b = box.setdefault(r, [9e9, 9e9, -9e9, -9e9]); area[r] = area.get(r, 0) + p.area
            for l in p.loop_indices: q = uv[l].uv; b[0] = min(b[0], q.x); b[1] = min(b[1], q.y); b[2] = max(b[2], q.x); b[3] = max(b[3], q.y)
        k = {r: max(b[2] - b[0], b[3] - b[1]) / math.sqrt(area[r]) for r, b in box.items()}; m = sorted(k.values())[len(k) // 2]; bpy.ops.object.mode_set(mode='EDIT'); return max(k.values()) / m
    for how in ('ANGLE_BASED', 'CONFORMAL', 'MINIMUM_STRETCH'):
        bpy.ops.uv.unwrap(method=how, margin=.002)
        if how != 'MINIMUM_STRETCH': bpy.ops.uv.minimize_stretch(iterations=40)
        crumpled = {}
        bpy.ops.object.mode_set(mode='OBJECT'); uv = me.uv_layers['UVMap'].data
        for p in me.polygons:
            if p.index in reg: q = [uv[l].uv for l in p.loop_indices]; t = crumpled.setdefault(reg[p.index], [0, 0, []]); a = abs((q[1] - q[0]).cross(q[2] - q[0])) / 2; t[0] += a; t[1] += p.area; t[2].append((p.index, a, p.area))
        again = False
        for r, (a, b, l) in crumpled.items():                           # a piece shut like a sock: slit front from back
            if sum(x[2] for x in l if x[1] < x[2] * a / b * .03) > .05 * b and r[:4] in ('fore', 'hind') and r[-1] != 'x':
                ys = {}
                for i, _, _ in l: c = me.polygons[i].center; q = ys.setdefault(round(c.z / .008), [9, -9]); q[0] = min(q[0], c.y); q[1] = max(q[1], c.y)
                for i, _, _ in l:
                    c = me.polygons[i].center; q = ys[round(c.z / .008)]
                    if c.y > (q[0] + q[1]) / 2: reg[i] = r + 'x'
                again = True
        if again:
            by = {}
            for p in me.polygons:
                for e in p.edge_keys: by.setdefault(e, set()).add(reg.get(p.index))
            for e in me.edges: e.use_seam = len(by.get(e.key, ())) > 1
        bpy.ops.object.mode_set(mode='EDIT')
        if again: bpy.ops.uv.unwrap(method=how, margin=.002); bpy.ops.uv.minimize_stretch(iterations=40)
        bpy.ops.uv.average_islands_scale(); w = bad(); print('FLAT', o.name, how, round(w, 1))
        if w < 6: break
    bpy.ops.object.mode_set(mode='OBJECT')
    # the face gets more of the picture than the belly
    uv = me.uv_layers['UVMap'].data
    for p in me.polygons:
        if p.index in reg:
            r = reg[p.index]; k = 1.45 if r[:4] == 'head' or r[:3] == 'jaw' else 1.2 if r[:3] == 'ear' else 1.0
            for l in p.loop_indices: uv[l].uv = uv[l].uv * k
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, margin_method='FRACTION', margin=.0025, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
    A = {}
    for p in me.polygons:
        if p.index in reg:
            q = [uv2.uv for uv2 in (me.uv_layers['UVMap'].data[l] for l in p.loop_indices)]; a = abs((q[1] - q[0]).cross(q[2] - q[0])) / 2; t = A.setdefault(reg[p.index], [0, 0, 0]); t[0] += a; t[1] += p.area; t[2] += p.area * (a < p.area * .02)
    print('FLATNESS', o.name, {r: (round(a / b, 3), round(c / b, 2)) for r, (a, b, c) in sorted(A.items()) if c / b > .01 or a / b < .06})
    print('LAID', o.name, len(set(reg.values())), 'pieces')
    return reg
