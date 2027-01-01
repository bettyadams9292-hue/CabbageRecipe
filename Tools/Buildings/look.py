"""Photograph a rebuilt building in Blender: python3 look.py <id> <out.jpg> [turn] [level]"""
import bpy, sys; sys.path.insert(0, __import__('os').path.dirname(__file__))
import sys, struct, numpy as np, math, os
from mathutils import Vector
R = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../Assets/HardGraft/Resources')); id, out = sys.argv[1:3]; turn = float(sys.argv[3]) if len(sys.argv) > 3 else -35; lv = int(sys.argv[4]) if len(sys.argv) > 4 else 0; near = float(sys.argv[5]) if len(sys.argv) > 5 else 1
b = open(f'{R}/Rebuilt/{id}.bytes', 'rb').read(); _, _, n, *size = struct.unpack_from('<4sii3f', b); o = 24
def A(t, w):
    global o; a = np.frombuffer(b, t, n * w, o).reshape(n, w); o += a.nbytes; return a
P, N, T, U, C = A('<f4', 3), A('<f4', 3), A('<f4', 4), A('<f4', 2), A('u1', 4); L = struct.unpack_from('<i', b, o)[0]; o += 4; I = []
for _ in range(L): c = struct.unpack_from('<i', b, o)[0]; o += 4; t = '<u4' if n > 65000 else '<u2'; I.append(np.frombuffer(b, t, c, o).reshape(-1, 3)); o += c * int(t[2])
if os.environ.get('OPEN') and b[o:o + 4] == b'ROOM':   # OPEN=90: its doors stood open that far
    o += 8 + 24 * struct.unpack_from('<i', b, o + 4)[0]; P, N = P.copy(), N.copy(); nd = struct.unpack_from('<i', b, o + 4)[0]; o += 8; J = I[lv].reshape(-1)
    for d in range(nd):
        kind = b[o:o + 1]; q = struct.unpack_from('<11f', b, o + 1); cut = struct.unpack_from('<6i', b, o + 45); o += 69; h, al, out_ = (np.array(q[i:i + 3]) for i in (0, 3, 6)); who = np.unique(J[cut[2 * lv]:cut[2 * lv] + cut[2 * lv + 1]]); w_ = math.radians(float(os.environ['OPEN'])) * (1 if kind != b's' and kind != b'g' or len(id) != 8 else -1)
        ax = (al, -out_) if kind not in (b'g', b'r') else (np.array((0, -1., 0)), -out_); c_, s_ = math.cos(w_), math.sin(w_)
        for M, sub in ((P, h), (N, 0)): v = M[who] - sub; u = v @ ax[0]; t_ = v @ ax[1]; M[who] = v + np.outer(u * c_ - t_ * s_ - u, ax[0]) + np.outer(u * s_ + t_ * c_ - t_, ax[1]) + sub
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; tri = I[lv]; LB = int(os.environ.get('BRICK', 1)); sc = {0: 1.05, 1: 1.05, 2: 1.65, 3: 1.2}[LB]; U = U.copy(); U[C[:, 3] == 14] /= sc; U[C[:, 3] == 15] /= 1.5; me = bpy.data.meshes.new(id); me.from_pydata(P[:, [0, 2, 1]].tolist(), [], tri[:, ::-1].tolist()); uv = me.uv_layers.new(); li = np.array([l.vertex_index for l in me.loops]); uv.data.foreach_set('uv', U[li].reshape(-1).astype('f4')); ca = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); q = np.ones((len(li), 4), 'f4'); q[:, :3] = (C[li, :3] / 255.) ** 2.2; ca.data.foreach_set('color', q.reshape(-1))
me.normals_split_custom_set_from_vertices(N[:, [0, 2, 1]].tolist()); mats = {}
for k in range(12):
    m = bpy.data.materials.new(str(k)); m.use_nodes = True; t = m.node_tree; bs = t.nodes['Principled BSDF']; im = t.nodes.new('ShaderNodeTexImage'); im.image = bpy.data.images.load(f'{R}/Kit/k{k}_a.jpg'); nm = t.nodes.new('ShaderNodeTexImage'); nm.image = bpy.data.images.load(f'{R}/Kit/k{k}_n.jpg'); nm.image.colorspace_settings.name = 'Non-Color'; nn = t.nodes.new('ShaderNodeNormalMap'); vc = t.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'c'; mx = t.nodes.new('ShaderNodeMixRGB'); mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1
    t.links.new(im.outputs[0], mx.inputs[1]); t.links.new(vc.outputs[0], mx.inputs[2]); t.links.new(mx.outputs[0], bs.inputs['Base Color']); t.links.new(nm.outputs[0], nn.inputs['Color']); t.links.new(nn.outputs[0], bs.inputs['Normal']); bs.inputs['Roughness'].default_value = .85; me.materials.append(m)
me.polygons.foreach_set('material_index', np.array(list(range(12)) + [10, 10, LB, 4])[C[tri[:, 0], 3]]); ob = bpy.data.objects.new(id, me); s.collection.objects.link(ob)
import rebuild as RB
Yf = RB.heights(RB.HEIGHTS[id]) if id in RB.HEIGHTS else (lambda y: y); gl = bpy.data.materials.new('glass'); gl.use_nodes = True; q = gl.node_tree.nodes['Principled BSDF']; q.inputs['Base Color'].default_value = (.02, .025, .03, 1); q.inputs['Roughness'].default_value = .05; fr = bpy.data.materials.new('frame'); fr.use_nodes = True; fr.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.60, .58, .53, 1); fr.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .4
SPL = RB
def pane(P0, P1, y0, y1, nrm, across, up=2, low=0):
    """The sashes as TownWindows.Window makes them."""
    P0, P1, N = Vector(P0), Vector(P1), Vector(nrm).normalized(); D = (P1 - P0); wide = D.length; D /= wide; N = Vector((-D.y, D.x, 0)) if Vector((-D.y, D.x, 0)).dot(N) > 0 else Vector((D.y, -D.x, 0)); vs, fs, ms = [], [], []
    def Bar(a, b, c, d, z0, z1, m=1):
        i = len(vs)
        for z in (z0, z1):
            for x, y in ((a, c), (b, c), (b, d), (a, d)): q = P0 + D * x + N * z; vs.append((q.x, q.y, y))
        for f in ((0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)): fs.append(tuple(i + v for v in f)); ms.append(m)
    f = min(.055, wide * .12); sash = min(.042, wide * .10); rail = .045
    Bar(-.012, f, y0 - .012, y1 + .012, -.05, .048); Bar(wide - f, wide + .012, y0 - .012, y1 + .012, -.05, .048); Bar(f, wide - f, y1 - f, y1 + .012, -.05, .048); Bar(f - .03, wide - f + .03, y0 - .02, y0 + .032, -.05, .07)
    x0, x1, b0, t1 = f - .004, wide - f + .004, y0 + .028, y1 - f + .004; each = (t1 - b0) / 2
    cutat = b0 + (t1 - b0) * (low or .5)
    for j in range(up):
        lo = b0 if j == 0 else cutat; hi = t1 if j == up - 1 else cutat; z = .012 if j == 0 else .022; foot = .062 if j == 0 else rail * .6; head = sash if j else rail * .6
        Bar(x0, x0 + sash, lo, hi, -.03, z); Bar(x1 - sash, x1, lo, hi, -.03, z); Bar(x0 + sash, x1 - sash, lo, lo + foot, -.03, z); Bar(x0 + sash, x1 - sash, hi - head, hi, -.03, z)
        for c in range(1, across): x = x0 + sash + (x1 - x0 - 2 * sash) * c / across; Bar(x - .011, x + .011, lo, hi, -.01, z - .006)
    Bar(x0, x1, b0, t1, -.022, -.014, 0); cw = (x1 - x0) * .24
    if y1 - y0 > 1.15: Bar(x0, x0 + cw, b0, t1, -.013, -.0125, 2); Bar(x1 - cw, x1, b0, t1, -.013, -.0125, 2)
    m = bpy.data.meshes.new('w'); m.from_pydata(vs, [], fs); [m.materials.append(q) for q in (gl, fr, cu)]; m.polygons.foreach_set('material_index', ms); s.collection.objects.link(bpy.data.objects.new('w', m))
cu = bpy.data.materials.new('curtain'); cu.use_nodes = True; cu.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.11, .10, .085, 1); cu.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .12
# Weather, in the manner of Building.shader: soot in clouds, runs down the wall, damp and green at the foot, dirt on whatever faces up.
import random; random.seed(id); off = random.random() * 50
for m in me.materials:
    t = m.node_tree; bs = t.nodes['Principled BSDF']; src = bs.inputs['Base Color'].links[0].from_socket; geo = t.nodes.new('ShaderNodeNewGeometry')
    def noise(scale, sz=1, det=3):
        mp = t.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1, 1, sz); mp.inputs['Location'].default_value = (off, off * 2, off); t.links.new(geo.outputs['Position'], mp.inputs[0]); q = t.nodes.new('ShaderNodeTexNoise'); q.inputs['Scale'].default_value = scale; q.inputs['Detail'].default_value = det; t.links.new(mp.outputs[0], q.inputs['Vector']); return q.outputs[0]
    def ramp(v, a, b, lo, hi): r = t.nodes.new('ShaderNodeMapRange'); r.inputs[1].default_value, r.inputs[2].default_value, r.inputs[3].default_value, r.inputs[4].default_value = a, b, lo, hi; t.links.new(v, r.inputs[0]); return r.outputs[0]
    def dirty(c, f, tint): x = t.nodes.new('ShaderNodeMixRGB'); x.blend_type = 'MULTIPLY'; t.links.new(f, x.inputs[0]); t.links.new(c, x.inputs[1]); x.inputs[2].default_value = (*tint, 1); return x.outputs[0]
    c = dirty(src, ramp(noise(.35), .42, .68, 0, .75), (.52, .49, .46)); c = dirty(c, ramp(noise(3.2, .07), .52, .72, 0, .65), (.55, .53, .50)); c = dirty(c, ramp(noise(6), .45, .75, 0, .35), (.70, .68, .64))
    z = t.nodes.new('ShaderNodeSeparateXYZ'); t.links.new(geo.outputs['Position'], z.inputs[0]); c = dirty(c, ramp(z.outputs[2], .0, 1.1, .85, 0), (.50, .52, .42)); t.links.new(c, bs.inputs['Base Color'])
for l in open(f'{R}/World/windows.txt'):
    f = l.split()
    if len(f) < 11 or f[0] != id: continue
    a, y0, b_, y1, z0, z1 = [float(x) for x in f[3:9]]; y0, y1 = Yf(y0), Yf(y1); at = {'f': lambda u, z: (-u, z), 'b': lambda u, z: (u, -z), 'r': lambda u, z: (z, u), 'l': lambda u, z: (-z, -u)}[f[1]]; p, q2 = at(a, z0), at(b_, z1); c0 = at(0, 1); c1 = at(0, 0); pane((p[0], p[1], 0), (q2[0], q2[1], 0), y0, y1, (c0[0] - c1[0], c0[1] - c1[1], 0), int(f[9]), int(f[10]), float(f[11]) if len(f) > 11 else 0)
s.render.engine = 'CYCLES'; s.cycles.samples = int(os.environ.get('SAMPLES', 24)); s.cycles.use_denoising = True; s.cycles.max_bounces = 3; s.render.resolution_x = int(os.environ.get('RES', 1100)); s.render.resolution_y = s.render.resolution_x * 9 // 11; w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.75, .82, .95, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
g = bpy.data.objects.new('g', bpy.data.meshes.new('g')); g.data.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)]); s.collection.objects.link(g)
sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 3.2; sun.data.angle = .01; s.collection.objects.link(sun); c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera = c; c.data.lens = 35
lo, hi = P.min(0), P.max(0); mid = Vector(((lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2, (lo[1] + hi[1]) / 2)); r = float(np.linalg.norm(hi - lo)) * 1.02 * near; a = math.radians(90 + turn); at = mid + Vector((math.cos(a) * r, math.sin(a) * r, r * .12)); c.location = at; c.rotation_euler = (mid - at).to_track_quat('-Z', 'Y').to_euler(); d = Vector((math.cos(a + .7), math.sin(a + .7), 1.0)); sun.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
s.render.filepath = out; s.render.image_settings.file_format = 'JPEG'; bpy.ops.render.render(write_still=True)
