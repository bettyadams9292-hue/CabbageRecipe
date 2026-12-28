"""Shapes, surfaces and the baking of them. Everything's said in Unity's space, metres: +y up the weapon, +x the side that strikes."""
import bpy, bmesh, math, random, os, time
import numpy as np
from mathutils import Matrix, Vector, noise

def U(p): return Vector((-p[0], -p[2], p[1]))            # Unity's space to Blender's, as its FBX writer turns it back

class Shop:
    def __init__(s, tx): s.tx = tx; s.m = Matrix.Identity(4); s.parts = []; s.mats = {}; s.rnd = random.Random(4)
    # ---------------------------------------------------------------- placing
    def rot(s, x=0, y=0, z=0): r = math.radians; return Matrix.Rotation(r(y), 4, 'Y') @ Matrix.Rotation(r(x), 4, 'X') @ Matrix.Rotation(r(z), 4, 'Z')
    def put(s, p, r=(0, 0, 0)):
        class Ctx:
            def __enter__(c): c.was = s.m.copy(); s.m = s.m @ Matrix.Translation(Vector(p)) @ s.rot(*r)
            def __exit__(c, *a): s.m = c.was
        return Ctx()
    def part(s, mat, verts, faces, uvs, bevel=0.0, seg=3, angle=32, solid=True):
        """One piece: its edges rounded if they're sharper than `angle`."""
        me = bpy.data.meshes.new('p'); me.from_pydata([U(s.m @ Vector(v)) for v in verts], [], faces); uv = me.uv_layers.new(name='src'); ou, ov = s.rnd.random() * 3, s.rnd.random() * 3; k = 0
        for f, fu in zip(faces, uvs):
            for q in fu: uv.data[k].uv = (q[0] + ou, q[1] + ov); k += 1
        ob = bpy.data.objects.new('p', me); bpy.context.collection.objects.link(ob); me.materials.append(mat)
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); bmesh.ops.dissolve_degenerate(bm, dist=1e-7, edges=bm.edges)
        if solid: bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me); bm.free()
        if bevel > 0:
            b = ob.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = seg; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(angle); b.use_clamp_overlap = True; s.apply(ob)
        s.parts.append(ob); return ob
    def apply(s, ob):
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
        for m in list(ob.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
    def cut(s, ob, cutters):
        """Holes through it."""
        for c in cutters: s.parts.remove(c)
        bpy.ops.object.select_all(action='DESELECT')
        for c in cutters: c.select_set(True)
        bpy.context.view_layer.objects.active = cutters[0]
        if len(cutters) > 1: bpy.ops.object.join()
        c = bpy.context.view_layer.objects.active; m = ob.modifiers.new('c', 'BOOLEAN'); m.object = c; m.operation = 'DIFFERENCE'; m.solver = 'EXACT'; s.apply(ob); bpy.data.objects.remove(c)
    # ---------------------------------------------------------------- shapes
    @staticmethod
    def spline(p, per):
        """Through the points, smoothly."""
        p = [Vector(x) for x in p]; o = []
        for i in range(len(p) - 1):
            a, b, c, d = p[max(0, i - 1)], p[i], p[i + 1], p[min(len(p) - 1, i + 2)]
            for k in range(per): t = k / per; o.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
        o.append(p[-1]); return o
    def lathe(s, mat, rh, seg=48, bevel=0.0008, per=5, corner=26, bseg=3, wob=None):
        """Turned round y from radius, height, radius, height… Runs that bend gently are made smooth; corners are kept and eased."""
        p = [Vector((rh[i], rh[i + 1], 0)) for i in range(0, len(rh), 2)]; runs = [[p[0]]]
        for i in range(1, len(p)):
            runs[-1].append(p[i])
            if i < len(p) - 1 and math.degrees((p[i] - p[i - 1]).angle(p[i + 1] - p[i], 0)) > corner: runs.append([p[i]])
        q = []
        for r in runs: c = s.spline(r, per) if len(r) > 2 else r; q += c if not q else c[1:]
        wide = max(v.x for v in q); around = 2 * math.pi * wide; run = [0]
        for i in range(1, len(q)): run.append(run[-1] + (q[i] - q[i - 1]).length)
        vs, fs, us = [], [], []
        for i, v in enumerate(q):
            for j in range(seg): a = 2 * math.pi * j / seg; r = max(0, v.x) * (wob(a, v.y) if wob else 1); vs.append((math.cos(a) * r, v.y, math.sin(a) * r))
        for i in range(len(q) - 1):
            for j in range(seg):
                k = (j + 1) % seg; u0, u1 = j / seg * around, (j + 1) / seg * around; a, b = i * seg, i * seg + seg
                if q[i].x < 1e-7 and q[i + 1].x < 1e-7: continue
                if q[i].x < 1e-7: fs.append((a, b + k, b + j)); us.append(((u0, run[i]), (u1, run[i + 1]), (u0, run[i + 1])))
                elif q[i + 1].x < 1e-7: fs.append((a + j, a + k, b)); us.append(((u0, run[i]), (u1, run[i]), (u0, run[i + 1])))
                else: fs.append((a + j, a + k, b + k, b + j)); us.append(((u0, run[i]), (u1, run[i]), (u1, run[i + 1]), (u0, run[i + 1])))
        return s.part(mat, vs, fs, us, bevel, bseg)
    def pipe(s, mat, pts, r, seg=24, width=None, bevel=0.0008, flat=1.0, close=False):
        """A bar along points; `width(0..1)` swells it, `flat` squashes it across."""
        p = [Vector(x) for x in pts]; n = len(p); up = Vector((0, 1, 0)); d0 = (p[1] - p[0]).normalized()
        if abs(d0.dot(up)) > 0.95: up = Vector((0, 0, 1))
        vs, fs, us, run = [], [], [], 0; runs = []
        for i in range(n):
            d = (p[(i + 1) % n] - p[i - 1]) if close else (p[min(n - 1, i + 1)] - p[max(0, i - 1)]); d.normalize(); up = (up - d * up.dot(d)).normalized(); side = d.cross(up)
            if i: run += (p[i] - p[i - 1]).length
            runs.append(run); q = r * (width(i / (n - 1)) if width else 1)
            for j in range(seg): a = 2 * math.pi * j / seg; vs.append(p[i] + up * math.cos(a) * q * flat + side * math.sin(a) * q)
        runs.append(run + (p[0] - p[-1]).length); c = 2 * math.pi * r
        for i in range(n if close else n - 1):
            for j in range(seg): k = (j + 1) % seg; a, b = i * seg, (i + 1) % n * seg; u0, u1 = j / seg * c, (j + 1) / seg * c; fs.append((a + j, a + k, b + k, b + j)); us.append(((u0, runs[i]), (u1, runs[i]), (u1, runs[i + 1]), (u0, runs[i + 1])))
        if not close:
            for e in (0, n - 1): fs.append(tuple(e * seg + j for j in range(seg))); us.append(tuple((r * math.cos(2 * math.pi * j / seg), r * math.sin(2 * math.pi * j / seg)) for j in range(seg)))
        return s.part(mat, vs, fs, us, bevel)
    def bar(s, mat, a, b, r, seg=24, bevel=0.0008): a, b = Vector(a), Vector(b); return s.pipe(mat, [a.lerp(b, i / 8) for i in range(9)], r, seg, bevel=bevel)
    def loft(s, mat, sect, bevel=0.0006, per=1, seg=3, angle=32):
        """Up y through rings of (x, z)."""
        if per > 1:
            n = len(sect[0][1]); flat = [[Vector((r[j][0], y, r[j][1])) for y, r in sect] for j in range(n)]; c = [s.spline(f, per) for f in flat]; sect = [(c[0][i].y, [(c[j][i].x, c[j][i].z) for j in range(n)]) for i in range(len(c[0]))]
        n = len(sect[0][1]); vs, fs, us = [], [], []; big = max(sect, key=lambda q: sum((Vector(q[1][j]) - Vector(q[1][j - 1])).length for j in range(n)))[1]; run = [0]
        for j in range(n): run.append(run[-1] + (Vector(big[(j + 1) % n]) - Vector(big[j])).length)
        for y, r in sect: vs += [(x, y, z) for x, z in r]
        for i in range(len(sect) - 1):
            for j in range(n): k = (j + 1) % n; fs.append((i * n + j, i * n + k, i * n + n + k, i * n + n + j)); us.append(((run[j], sect[i][0]), (run[j + 1], sect[i][0]), (run[j + 1], sect[i + 1][0]), (run[j], sect[i + 1][0])))
        for e in (0, len(sect) - 1): fs.append(tuple(e * n + j for j in range(n))); us.append(tuple(sect[e][1][j] for j in range(n)))
        return s.part(mat, vs, fs, us, bevel, seg, angle)
    def lathe_at(s, mat, p, r, rh, seg=36):
        with s.put(p, r): return s.lathe(mat, rh, seg, .0008, 3)
    def plate(s, mat, z0, z1, o, bevel=0.0008, seg=3, angle=32):
        """Cut from an outline in x and y."""
        n = len(o); vs = [(x, y, z0) for x, y in o] + [(x, y, z1) for x, y in o]; fs = [tuple(range(n)), tuple(range(n, 2 * n))]; us = [tuple(o), tuple(o)]; run = 0
        for j in range(n): k = (j + 1) % n; w = math.hypot(o[k][0] - o[j][0], o[k][1] - o[j][1]); fs.append((j, k, n + k, n + j)); us.append(((z0, run), (z0, run + w), (z1, run + w), (z1, run))); run += w
        return s.part(mat, vs, fs, us, bevel, seg, angle)
    def box(s, mat, mid, size, bevel=0.002, r=(0, 0, 0), seg=3):
        with s.put(mid, r): x, y, z = size[0] / 2, size[1] / 2, size[2] / 2; return s.plate(mat, -z, z, [(-x, -y), (x, -y), (x, y), (-x, y)], bevel, seg)
    def skin(s, mat, f, nu, nw, solid=False, size=(1, 1)):
        vs = [f(i / nu, j / nw) for i in range(nu + 1) for j in range(nw + 1)]; q = nw + 1; fs, us = [], []
        for i in range(nu):
            for j in range(nw): fs.append((i * q + j, i * q + j + 1, i * q + q + j + 1, i * q + q + j)); us.append(tuple((a / nu * size[0], b / nw * size[1]) for a, b in ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))))
        return s.part(mat, vs, fs, us, 0, solid=solid)
    def screw(s, mat, p, r=(0, 0, 0), size=0.004, slot=True):
        with s.put(p, r): s.lathe(mat, [0, 0.0007 if slot else 0.0016, size * .55, 0.0007 if slot else 0.0014, size * .62, 0.0012, size * .9, 0.0010, size, 0.0002, size, -0.001], 20, 0.0002, 2)
    # ---------------------------------------------------------------- finishing
    def join(s, name):
        bpy.ops.object.select_all(action='DESELECT')
        for o in s.parts: o.select_set(True)
        bpy.context.view_layer.objects.active = s.parts[0]
        if len(s.parts) > 1: bpy.ops.object.join()
        ob = bpy.context.view_layer.objects.active; ob.name = name; ob.data.name = name; return smooth(ob)

def smooth(ob, sharp=48):
    ob.data.polygons.foreach_set('use_smooth', [True] * len(ob.data.polygons)); ob.data.set_sharp_from_angle(angle=math.radians(sharp)); w = ob.modifiers.new('w', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 80
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.ops.object.modifier_apply(modifier='w'); return ob

# -------------------------------------------------------------------- outlines
def rr(x0, x1, z0, z1, r, n=5):
    """A rectangle with round corners."""
    r = min(r, (x1 - x0) / 2 - 1e-5, (z1 - z0) / 2 - 1e-5); o = []
    for cx, cz, a in ((x1 - r, z1 - r, 0), (x0 + r, z1 - r, 90), (x0 + r, z0 + r, 180), (x1 - r, z0 + r, 270)):
        for i in range(n + 1): t = math.radians(a + 90 * i / n); o.append((cx + math.cos(t) * r, cz + math.sin(t) * r))
    return o
def oval(cx, rx, rz, n=32, cz=0): return [(cx + math.cos(2 * math.pi * i / n) * rx, cz + math.sin(2 * math.pi * i / n) * rz) for i in range(n)]
def edge(back, edg, thick, ground=0.45):
    """A blade: thick at its back, ground down to an edge on +x."""
    g = edg + (back - edg) * ground; return [(back, -thick), ((back + g) / 2, -thick), (g, -thick), (g + (edg - g) * .5, -thick * .52), (edg, -0.00012), (edg, 0.00012), (g + (edg - g) * .5, thick * .52), (g, thick), ((back + g) / 2, thick), (back, thick)]
def squircle(a, b, n=64, p=0.5): return [(math.copysign(abs(math.cos(t)) ** p, math.cos(t)) * a, math.copysign(abs(math.sin(t)) ** p, math.sin(t)) * b) for t in (2 * math.pi * i / n for i in range(n))]
def curve(*p, per=10): return Shop.spline(p, per)

# -------------------------------------------------------------------- surfaces
class Nodes:
    def __init__(n, shop, name): n.shop = shop; n.mat = bpy.data.materials.new(name); n.mat.use_nodes = True; n.t = n.mat.node_tree; n.t.nodes.clear(); n.pos = n.add('ShaderNodeNewGeometry').outputs['Position']; n.uv = n.add('ShaderNodeUVMap'); n.uv.uv_map = 'src'; n.uv = n.uv.outputs[0]
    def add(n, kind, **k):
        x = n.t.nodes.new(kind)
        for a, v in k.items(): setattr(x, a, v)
        return x
    def link(n, x, sock):
        if hasattr(x, 'is_output'): n.t.links.new(x, sock)
        else: sock.default_value = (*x, 1) if isinstance(x, tuple) and len(x) == 3 and sock.type == 'RGBA' else x
    def math(n, op, a, b=0.0, c=None, clamp=False):
        x = n.add('ShaderNodeMath', operation=op, use_clamp=clamp); n.link(a, x.inputs[0]); n.link(b, x.inputs[1])
        if c is not None: n.link(c, x.inputs[2])
        return x.outputs[0]
    def mul(n, a, b): return n.math('MULTIPLY', a, b)
    def plus(n, a, b): return n.math('ADD', a, b)
    def ramp(n, v, lo, hi, a=0.0, b=1.0): x = n.add('ShaderNodeMapRange', clamp=True, interpolation_type='SMOOTHSTEP'); n.link(v, x.inputs[0]); n.link(lo, x.inputs[1]); n.link(hi, x.inputs[2]); n.link(a, x.inputs[3]); n.link(b, x.inputs[4]); return x.outputs[0]
    def mix(n, k, a, b, how='MIX'): x = n.add('ShaderNodeMix', data_type='RGBA', blend_type=how); n.link(k, x.inputs[0]); n.link(a, x.inputs[6]); n.link(b, x.inputs[7]); return x.outputs[2]
    def blend(n, k, a, b): x = n.add('ShaderNodeMix', data_type='FLOAT'); n.link(k, x.inputs[0]); n.link(a, x.inputs[2]); n.link(b, x.inputs[3]); return x.outputs[0]
    def noise(n, size, detail=4, rough=0.55, on=None, stretch=None):
        """Lumps `size` metres across; `stretch` as (u, v) sizes runs them along the piece."""
        x = n.add('ShaderNodeTexNoise'); x.inputs['Detail'].default_value = detail; x.inputs['Roughness'].default_value = rough
        if stretch: q = n.add('ShaderNodeMapping'); n.link(n.uv, q.inputs[0]); q.inputs['Scale'].default_value = (1 / stretch[0], 1 / stretch[1], 1); n.link(q.outputs[0], x.inputs['Vector']); x.inputs['Scale'].default_value = 1
        else: n.link(n.pos, x.inputs['Vector']); x.inputs['Scale'].default_value = 1 / size
        return x.outputs[0]
    def image(n, name, ch, tile, turn=0):
        x = n.add('ShaderNodeTexImage'); x.image = bpy.data.images.load(os.path.join(n.shop.tx, f'{name}_{ch}.jpg'), check_existing=True); x.image.colorspace_settings.name = 'sRGB' if ch == 'D' else 'Non-Color'
        q = n.add('ShaderNodeMapping'); n.link(n.uv, q.inputs[0]); q.inputs['Scale'].default_value = (1 / tile, 1 / tile, 1); q.inputs['Rotation'].default_value = (0, 0, math.radians(turn)); n.link(q.outputs[0], x.inputs[0]); return x.outputs[0]
    def grey(n, c): x = n.add('ShaderNodeRGBToBW'); n.link(c, x.inputs[0]); return x.outputs[0]
    def tint(n, img, col, keep=0.35, mean=0.25):
        """A photograph's light and dark laid over a colour, with some of its own colour left in."""
        k = n.math('DIVIDE', n.grey(img), mean); own = n.mix(1.0, img, (col[0] / mean,) * 3 if False else (1, 1, 1), 'MULTIPLY'); c = n.add('ShaderNodeVectorMath', operation='SCALE'); n.link(col, c.inputs[0]); n.link(k, c.inputs['Scale']); return n.mix(keep, c.outputs[0], own)
    def edges(n, r=0.0016):
        """1 along edges that'd get knocked."""
        b = n.add('ShaderNodeBevel', samples=6); b.inputs[0].default_value = r; g = n.add('ShaderNodeNewGeometry'); d = n.add('ShaderNodeVectorMath', operation='DOT_PRODUCT'); n.link(b.outputs[0], d.inputs[0]); n.link(g.outputs['Normal'], d.inputs[1]); return n.ramp(d.outputs['Value'], 0.995, 0.90)
    def nooks(n, r=0.012): a = n.add('ShaderNodeAmbientOcclusion', samples=8, only_local=False); a.inputs['Distance'].default_value = r; return n.ramp(a.outputs['AO'], 0.85, 0.35)
    def done(n, base, rough, metal, height, depth=0.0004):
        b = n.add('ShaderNodeBsdfPrincipled', name='B'); n.link(base, b.inputs['Base Color']); n.link(rough, b.inputs['Roughness']); n.link(metal, b.inputs['Metallic'])
        if height is not None: h = n.add('ShaderNodeBump'); h.inputs['Strength'].default_value = 1; h.inputs['Distance'].default_value = depth; n.link(height, h.inputs['Height']); n.link(h.outputs[0], b.inputs['Normal'])
        o = n.add('ShaderNodeOutputMaterial', name='O'); n.t.links.new(b.outputs[0], o.inputs[0])
        e = n.add('ShaderNodeEmission', name='E1'); n.link(base, e.inputs[0]); c = n.add('ShaderNodeCombineColor'); n.link(metal, c.inputs[0]); n.link(rough, c.inputs[1]); a = n.add('ShaderNodeAmbientOcclusion', samples=10, only_local=False); a.inputs['Distance'].default_value = .05; n.link(a.outputs['AO'], c.inputs[2]); e = n.add('ShaderNodeEmission', name='E2'); n.link(c.outputs[0], e.inputs[0]); return n.mat

def H(h): h = h.lstrip('#'); return tuple((lambda c: c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4)(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4))
GRIME = H('#2a231b'); RUST = H('#6e3a1c')

def made(f):
    def go(s, *a, **k):
        key = f.__name__ + repr(a) + repr(sorted(k.items()))
        if key not in s.mats: s.mats[key] = f(Nodes(s, f.__name__), *a, **k)
        return s.mats[key]
    setattr(Shop, f.__name__, go); return go

@made
def wood(n, col, tex='plywood', tile=0.45, varnish=0.45, worn=0.5, keep=0.25, mean=0.33):
    img = n.image(tex, 'D', tile, 90 if tex == 'plywood' else 0); hi = n.image(tex, 'H', tile, 90 if tex == 'plywood' else 0); c = n.tint(img, col, keep, mean); c = n.mix(n.ramp(n.noise(0, 5, .6, stretch=(0.0035, 0.16)), 0.42, 0.66, 0, .5), c, tuple(x * .52 for x in col))
    blot = n.ramp(n.noise(0.05), 0.45, 0.75); hands = n.ramp(n.noise(0.018, 6), 0.5, 0.72); e = n.mul(n.edges(0.002), n.ramp(n.noise(0.006, 5), 0.42, 0.6)); nk = n.nooks()
    c = n.mix(n.mul(blot, .35 * worn), c, tuple(x * .45 for x in col)); c = n.mix(n.mul(e, min(1, worn * 1.1)), c, tuple(min(1, x * 1.5 + .05) for x in col)); scr = n.mul(n.ramp(n.noise(0, 3, .6, stretch=(0.0016, 0.09)), 0.66, 0.72), worn); c = n.mix(n.mul(scr, .45), c, tuple(min(1, x * 1.45 + .03) for x in col)); c = n.mix(n.mul(nk, .7), c, GRIME); c = n.mix(n.mul(hands, .28 * worn), c, GRIME)
    r = n.blend(n.mul(blot, .5), 1 - varnish, min(.92, 1.18 - varnish)); r = n.blend(e, r, .78); r = n.blend(nk, r, .9)
    return n.done(c, r, 0.0, n.plus(n.mul(hi, .8), n.plus(n.mul(scr, -.5), n.mul(n.noise(0, 4, .6, stretch=(.0012, .05)), .45))), 0.0005)
@made
def steel(n, col=(.56, .57, .58), rough=0.32, rust=0.15, brushed=0.5, cloud=1.0, grime=True):
    fine = n.noise(0, 4, .7, stretch=(0.0007, 0.12)); cross = n.ramp(n.noise(0, 2, .5, stretch=(0.05, 0.0011)), 0.68, 0.74); lump = n.noise(0.035, 6); grain = n.noise(0.0016, 5); nk = n.nooks() if grime else 0.0; e = n.edges() if grime else 0.0
    spot = n.ramp(n.plus(n.mul(lump, .62), n.plus(n.mul(grain, .38), n.mul(nk, .14))), .78 - rust * .52, .84 - rust * .38) if rust > 0 else 0.0; img = n.image('rusty_metal', 'D', 0.22)
    c = n.mix(n.mul(fine, .5 * brushed), col, tuple(x * .55 for x in col)); c = n.mix(n.ramp(n.noise(.02, 5), .4, .7, 0, .4 * cloud), c, tuple(x * .62 for x in col)); c = n.mix(n.mul(e, .6), c, tuple(min(1, x * 1.35) for x in col)); c = n.mix(n.mul(nk, .55), c, GRIME); c = n.mix(spot, c, n.mix(.45, img, RUST))
    r = n.plus(rough, n.plus(n.mul(fine, .20 * brushed), n.mul(n.ramp(n.noise(.012, 5), .4, .7), .14 * min(1, cloud * 1.5)))); r = n.blend(n.mul(cross, .4), r, rough + .25); r = n.blend(spot, r, .88)
    return n.done(c, r, n.blend(spot, 1.0, 0.05), n.plus(n.mul(fine, .22 * brushed), n.plus(n.mul(spot, n.plus(.35, n.mul(grain, .9))), n.plus(n.mul(cross, -.10), n.mul(n.noise(.009, 4), .25)))), 0.0004)
@made
def painted(n, col, gone=0.35, shine=0.5, under=(.36, .35, .34), rust=0.5):
    big = n.noise(0.045, 7, .62); small = n.noise(0.006, 5, .6); e = n.edges(0.0022); v = n.plus(n.plus(n.mul(big, .60), n.mul(small, .40)), n.mul(e, .16 + gone * .30)); lip = .80 - gone * .30; bare = n.ramp(v, lip, lip + .012); rim = n.math('SUBTRACT', n.ramp(v, lip - .035, lip), bare, clamp=True); nk = n.nooks(); fade = n.noise(.09, 3); scr = n.ramp(n.noise(0, 2, .5, stretch=(.002, .06)), .70, .74)
    c = n.mix(n.ramp(fade, .35, .7), col, tuple(min(1, x * .72 + .012) for x in col)); c = n.mix(n.ramp(n.noise(.004, 5), .5, .75, 0, .25), c, tuple(x * .6 for x in col)); c = n.mix(n.mul(scr, .3), c, tuple(min(1, x * 1.3 + .05) for x in col)); c = n.mix(n.mul(rim, rust), c, RUST); img = n.image('rusty_metal', 'D', .2); c = n.mix(bare, c, n.mix(n.ramp(n.noise(.008, 5), .62 - rust * .3, .8 - rust * .3), under, n.mix(.4, img, RUST))); c = n.mix(n.mul(nk, .75), c, GRIME)
    r = n.plus(1 - shine, n.mul(n.ramp(n.noise(.01, 5), .4, .7), .16)); r = n.blend(bare, r, .5); r = n.blend(nk, r, .9)
    return n.done(c, r, n.mul(bare, .75), n.plus(n.mul(bare, -.7), n.plus(n.mul(n.noise(.003, 3), .10), n.plus(n.mul(scr, -.12), n.mul(n.mul(bare, small), .5)))), 0.00045)
@made
def zinc(n, dull=0.5):
    v = n.add('ShaderNodeTexVoronoi', feature='F1'); v.inputs['Scale'].default_value = 95; n.link(n.pos, v.inputs['Vector']); sp = n.grey(v.outputs['Color']); grime = n.ramp(n.noise(.05, 6), .42, .72); nk = n.nooks(); white = n.ramp(n.noise(.02, 6), .58, .74); e = n.edges()
    c = n.mix(n.mul(sp, .55), (.52, .54, .56), (.36, .38, .40)); c = n.mix(n.mul(white, .5 * dull), c, (.62, .63, .62)); c = n.mix(n.mul(grime, .55 * dull), c, H('#4a443a')); c = n.mix(n.mul(nk, .7), c, GRIME); c = n.mix(n.mul(e, .35), c, (.66, .67, .68)); drip = n.ramp(n.noise(.009, 6), .74, .80); c = n.mix(n.mul(drip, .6), c, RUST)
    r = n.plus(.42, n.plus(n.mul(sp, .10), n.mul(white, .22 * dull))); r = n.blend(n.mul(grime, .5), r, .8); return n.done(c, r, n.blend(n.mul(n.plus(n.mul(grime, .4), n.mul(white, .3)), dull), .95, .2), n.plus(n.mul(sp, .10), n.plus(n.mul(n.noise(.014, 5), .5), n.mul(n.noise(.002, 3), .10))), .0004)
@made
def plastic(n, col, shine=0.55, dirt=0.35, grain=0.25):
    e = n.edges(.0018); nk = n.nooks(); scuff = n.ramp(n.noise(.012, 7, .65), .56, .74); scr = n.ramp(n.noise(0, 2, .5, stretch=(.0016, .05)), .69, .73); scr2 = n.ramp(n.noise(0, 2, .5, stretch=(.04, .0014)), .71, .75); s = n.math('MAXIMUM', scr, scr2)
    c = n.mix(n.ramp(n.noise(.07, 3), .35, .7, 0, .3), col, tuple(x * .74 for x in col)); c = n.mix(n.mul(e, .4), c, tuple(min(1, x * 1.25 + .035) for x in col)); c = n.mix(n.mul(s, .30), c, tuple(min(1, x * 1.2 + .06) for x in col)); c = n.mix(n.mul(scuff, dirt), c, GRIME); c = n.mix(n.mul(nk, .5 + dirt * .5), c, GRIME)
    r = n.plus(1 - shine, n.plus(n.mul(scuff, .25), n.mul(s, .15))); r = n.blend(n.mul(nk, .7), r, .92); return n.done(c, r, 0.0, n.plus(n.mul(n.noise(.0009, 2), grain), n.mul(s, -.3)), .00025)
@made
def wrap(n, col, wide=0.018, slant=0.35, lip=0.7, leather=True):
    """Tape or hide wound round and round."""
    q = n.add('ShaderNodeSeparateXYZ'); n.link(n.uv, q.inputs[0]); t = n.math('FRACT', n.math('DIVIDE', n.plus(q.outputs[1], n.mul(q.outputs[0], slant)), wide)); up = n.ramp(t, 0, .10); down = n.ramp(t, .97, 1.0, 1, 0); step = n.mul(up, down); gap = n.math('SUBTRACT', 1.0, step); img = n.image('brown_leather', 'D', .25); hi = n.image('brown_leather', 'H', .25)
    c = n.tint(img, col, .08, .12) if leather else n.mix(n.noise(.002, 3), col, tuple(x * .72 for x in col)); shine = n.ramp(n.noise(.02, 5), .42, .66); c = n.mix(n.mul(shine, .35), c, tuple(min(1, x * 1.5 + .012) for x in col)); c = n.mix(n.mul(gap, .75), c, GRIME); c = n.mix(n.mul(n.edges(), .25), c, tuple(min(1, x * 1.6 + .02) for x in col))
    r = n.blend(shine, .82, .55); return n.done(c, r, 0.0, n.plus(n.mul(n.plus(n.mul(t, .55), n.mul(step, .6)), lip), n.plus(n.mul(hi, .3 if leather else 0.0), n.mul(n.noise(.0007, 2), .10))), .0011)
@made
def hide(n, col, shine=0.5, worn=0.45, puff=0.5):
    """Sewn leather over padding: grain, creases, and the polish gone where it's hit."""
    img = n.image('brown_leather', 'D', .16); hi = n.image('brown_leather', 'H', .16); cr = n.ramp(n.noise(0, 5, .6, stretch=(.030, .009)), .50, .72); sc = n.ramp(n.noise(.018, 7, .66), .55, .74); e = n.edges(.0022); nk = n.nooks(.010); big = n.noise(.05, 3)
    c = n.tint(img, col, .06, .12); c = n.mix(n.mul(big, .22), c, tuple(x * .62 for x in col)); c = n.mix(n.mul(sc, worn * .55), c, tuple(min(1, x * 1.45 + .030) for x in col)); c = n.mix(n.mul(e, worn), c, tuple(min(1, x * 1.6 + .05) for x in col)); c = n.mix(n.mul(cr, .22), c, tuple(x * .45 for x in col)); c = n.mix(n.mul(nk, .70), c, GRIME)
    r = n.plus(n.blend(sc, 1 - shine, .80), n.mul(cr, .08)); return n.done(c, n.blend(n.mul(nk, .7), r, .9), 0.0, n.plus(n.mul(hi, .50), n.plus(n.mul(cr, -.9 * puff), n.mul(big, .8 * puff))), .0010)
@made
def clay(n):
    img = n.image('rust_coarse_01', 'D', .5); hi = n.image('rust_coarse_01', 'H', .5); c = n.tint(img, H('#a4553a'), .1, .10); burn = n.ramp(n.noise(.045, 5), .52, .72); salt = n.ramp(n.noise(.03, 7), .60, .72); sand = n.noise(.0012, 4); grog = n.ramp(n.noise(.004, 3), .66, .70); e = n.mul(n.edges(.003), n.ramp(n.noise(.008, 5), .4, .6))
    c = n.mix(n.mul(burn, .55), c, H('#5a2f28')); c = n.mix(n.mul(salt, .34), c, H('#c9b8a4')); c = n.mix(n.mul(grog, .5), c, H('#c08a66')); c = n.mix(n.mul(sand, .25), c, H('#6d3525')); c = n.mix(n.mul(e, .6), c, H('#c0714e')); c = n.mix(n.mul(n.nooks(.006), .45), c, GRIME)
    return n.done(c, .93, 0.0, n.plus(n.mul(hi, .8), n.plus(n.mul(sand, .55), n.plus(n.mul(n.noise(.007, 5), .7), n.mul(n.ramp(n.noise(.0045, 3), .66, .74), -1.1)))), .0011)
@made
def mortar(n, col=(.215, .200, .172)):
    g = n.noise(.0014, 4); b = n.noise(.02, 6); c = n.mix(n.mul(g, .55), col, tuple(x * .5 for x in col)); c = n.mix(n.ramp(b, .5, .7, 0, .5), c, tuple(x * .62 for x in col)); c = n.mix(n.ramp(n.noise(.0055, 3), .66, .69, 0, .7), c, (.13, .115, .095) if col[0] > .1 else tuple(x * 1.5 for x in col)); return n.done(c, .95, 0.0, n.plus(n.mul(g, .6), n.plus(n.mul(n.noise(.006, 5), .8), n.mul(n.ramp(n.noise(.005, 3), .68, .74), -1.2))), .0012)
@made
def cloth(n, col, thread=0.0009, shine=0.35):
    q = n.add('ShaderNodeSeparateXYZ'); n.link(n.uv, q.inputs[0]); k = 2 * math.pi / thread; w = n.mul(n.math('SINE', n.mul(q.outputs[0], k)), n.math('SINE', n.mul(q.outputs[1], k))); cr = n.noise(0, 6, .6, stretch=(.012, .05)); c = n.mix(n.ramp(w, -1, 1, 0, .35), col, tuple(x * .5 for x in col)); c = n.mix(n.ramp(cr, .4, .7, 0, .4), c, tuple(min(1, x * 1.5 + .01) for x in col)); c = n.mix(n.mul(n.nooks(.006), .6), c, tuple(x * .3 for x in col)); return n.done(c, 1 - shine, 0.0, n.plus(n.mul(w, .10), n.mul(cr, .9)), .0008)
@made
def canvas(n, col):
    """A ring's floor: painted duck, scuffed by boots, sweated on and mopped."""
    big = n.noise(.9, 5, .6); mid = n.noise(.16, 6, .62); fine = n.noise(.0045, 3); drag = n.ramp(n.noise(0, 5, .6, stretch=(.030, .34)), .60, .74); drag2 = n.ramp(n.noise(0, 5, .6, stretch=(.30, .026)), .62, .76); drip = n.ramp(n.noise(.055, 3, .4), .73, .75); d = n.math('MAXIMUM', drag, drag2)
    c = n.mix(n.ramp(big, .35, .7, 0, .45), col, tuple(x * .66 for x in col)); c = n.mix(n.ramp(mid, .5, .75, 0, .35), c, tuple(min(1, x * 1.35 + .03) for x in col)); c = n.mix(n.mul(fine, .25), c, tuple(x * .55 for x in col)); c = n.mix(n.mul(d, .50), c, (.030, .031, .034)); c = n.mix(n.mul(drip, .38), c, (.10, .035, .024))
    return n.done(c, n.plus(.78, n.mul(d, -.12)), 0.0, n.plus(n.mul(fine, .5), n.mul(mid, .8)), .0016)
@made
def strands(n, col):
    a = n.noise(0, 4, .6, stretch=(.0006, .03)); c = n.mix(a, tuple(x * .35 for x in col), tuple(min(1, x * 1.25) for x in col)); c = n.mix(n.mul(n.nooks(.01), .75), c, tuple(x * .2 for x in col)); return n.done(c, .92, 0.0, a, .0006)
@made
def screen(n):
    d = n.ramp(n.noise(.09, 7), .45, .8); return n.done(n.mix(n.mul(d, .25), (.006, .007, .008), (.018, .017, .016)), n.plus(.09, n.mul(d, .12)), 0.0, None)
@made
def sheeting(n, col, worn=0.4, cells=True):
    """Road-sign facing: tiny honeycomb under a skin that scuffs."""
    v = n.add('ShaderNodeTexVoronoi', feature='DISTANCE_TO_EDGE'); v.inputs['Scale'].default_value = 330; v.inputs['Randomness'].default_value = .12; n.link(n.pos, v.inputs['Vector']); cell = n.ramp(v.outputs['Distance'], .02, .10) if cells else 1.0; big = n.noise(.05, 7, .64); peel = n.ramp(big, .74 - worn * .10, .755 - worn * .10); algae = n.ramp(n.noise(.07, 6), .5, .75); scr = n.ramp(n.noise(0, 2, .5, stretch=(.0024, .08)), .68, .72); nk = n.nooks()
    c = n.mix(cell, tuple(x * .72 for x in col), col); c = n.mix(n.mul(algae, .30), c, H('#4b4a34')); c = n.mix(n.mul(scr, .4), c, (.42, .41, .40)); c = n.mix(peel, c, (.40, .41, .42)); c = n.mix(n.mul(nk, .6), c, GRIME); r = n.blend(n.mul(algae, .6), .34, .72); return n.done(c, n.blend(peel, r, .5), n.mul(peel, .7), n.plus(n.mul(peel, -.6), n.plus(n.mul(cell, .05), n.mul(scr, -.2))), .0004)

# -------------------------------------------------------------------- baking
def unwrap(ob):
    """Each piece is already laid out flat, in metres. Long ones are cut into lengths so it all packs tight, then packed."""
    me = ob.data; n = len(me.loops); src = np.empty(n * 2, np.float32); me.uv_layers['src'].data.foreach_get('uv', src); q = src.reshape(n, 2).copy(); start = np.empty(len(me.polygons), np.int32); tot = start.copy(); area = np.empty(len(start), np.float32); me.polygons.foreach_get('loop_start', start); me.polygons.foreach_get('loop_total', tot); me.polygons.foreach_get('area', area)
    face = np.repeat(np.arange(len(start)), tot); mid = np.stack([np.bincount(face, q[:, k]) / tot for k in (0, 1)], 1); L = max(.03, math.sqrt(area.sum()) * .62); cell = np.floor(mid / L)
    q += (cell * 7.0 % 97)[face]; uv = me.uv_layers.new(name='bake'); uv.data.foreach_set('uv', q.ravel().astype(np.float32)); me.uv_layers.active = uv; uv.active_render = False; me.uv_layers['src'].active_render = True
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(shape_method='AABB', rotate=True, rotate_method='CARDINAL', margin_method='FRACTION', margin=0.0028); bpy.ops.object.mode_set(mode='OBJECT')
    n = len(me.loops); q = np.empty(n * 2, np.float32); me.uv_layers['bake'].data.foreach_get('uv', q); q = q.reshape(n, 2); print('  sheet used to', q.min(0), q.max(0), 'metres across', L)
def bake(ob, out, name, size):
    """Everything on one sheet: colour, shape, and metal with light and polish."""
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.use_denoising = False; sc.render.bake.margin = 10; sc.render.bake.use_clear = True; sc.world = sc.world or bpy.data.worlds.new('w')
    try:
        p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
        for d in p.devices: d.use = d.type == 'OPTIX'
        sc.cycles.device = 'GPU'
    except Exception as e: print('no gpu', e)
    me = ob.data; unwrap(ob); print('  laid out', flush=True)
    mats = [m for m in me.materials if 'E1' in m.node_tree.nodes]; got = {}; t0 = time.time(); print('  on', sc.cycles.device, [d.name for d in p.devices if d.use], flush=True)
    for key, how, samples in (('D', 'EMIT', 14), ('X', 'EMIT', 10), ('N', 'NORMAL', 4)):
        im = bpy.data.images.new(key, size, size, float_buffer=key != 'D'); im.colorspace_settings.name = 'sRGB' if key == 'D' else 'Non-Color'
        for m in mats:
            t = m.node_tree; x = t.nodes.get('T') or t.nodes.new('ShaderNodeTexImage'); x.name = 'T'; x.image = im; t.nodes.active = x; t.links.new(t.nodes['E1' if key == 'D' else 'E2' if key == 'X' else 'B'].outputs[0], t.nodes['O'].inputs[0])
        sc.cycles.samples = samples; bpy.ops.object.bake(type=how); print('  baked', key, f'{time.time() - t0:.0f}s', flush=True); a = np.empty(size * size * 4, np.float32); im.pixels.foreach_get(a); got[key] = a.reshape(size, size, 4)
        if key in 'DN': save(im, os.path.join(out, f'{name}_{key}.jpg'), 93 if key == 'D' else 96)
    mask(got['X'][..., 0], got['X'][..., 2], got['X'][..., 1], os.path.join(out, f'{name}_M.png'))
    me.uv_layers.remove(me.uv_layers['src']); keep = [m for m in me.materials if m not in mats]
    one = bpy.data.materials.new(name); old = list(me.materials); idx = [0 if old[p.material_index] in mats else 1 + keep.index(old[p.material_index]) for p in me.polygons]; me.materials.clear(); me.materials.append(one)
    for m in keep: me.materials.append(m)
    me.polygons.foreach_set('material_index', idx); me.update()
def save(im, path, q): im.filepath_raw = path; im.file_format = 'JPEG'; bpy.context.scene.render.image_settings.quality = q; im.save(filepath=path, quality=q)
def mask(metal, light, rough, path):
    if metal.shape[0] > 1024: k = metal.shape[0] // 1024; metal, light, rough = (a.reshape(1024, k, 1024, k).mean((1, 3)) for a in (metal, light, rough))
    h, w = metal.shape; im = bpy.data.images.new('m', w, h, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; a = np.ones((h, w, 4), np.float32); a[..., 0] = metal; a[..., 1] = light; a[..., 2] = 0; a[..., 3] = 1 - np.clip(rough, 0.04, 1); im.pixels.foreach_set(a.ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
def export(ob, path):
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', object_types={'MESH'}, mesh_smooth_type='OFF', use_mesh_modifiers=True, add_leaf_bones=False, path_mode='STRIP', use_tspace=False)
