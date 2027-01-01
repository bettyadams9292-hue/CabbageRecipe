"""The plant workshop: site machines and steelwork made to sit beside the cars (Leeko, 1 Jan 2027: "too low poly, especially the vehicles, dont look nothing like the ones we are generating").
The cars are pressed from one skin (press.py); plant is cut, folded and welded plate, castings, pins, hoses. So: every plate is an outline with its own rolled edge, never a bare box, and everything that
opens has a gap round it, hinges and a catch. Same axes as the cars (x right, y up, z forward, metres), same paint, glass and rubber (finish.py), and its own wear: chipped edges, polished steel, clay."""
import os, sys, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
from turned import M, lathe, sweep, tubeq, round_, sq, rot, block, cushion, loft, sheet, quad, tidy, grid_faces
from press import smoothline
V = lambda *a: np.array(a, float)
SW = dict(zy=lambda a, b, c: (c, b, a), xy=lambda a, b, c: (a, b, c), xz=lambda a, b, c: (a, c, b))   # an outline drawn in that plane, and how far along the third
def fillet(pts, r, n=5):
    """corners rounded; a point may carry its own radius as a third number"""
    P = [tuple(p) + ((r,) if len(p) == 2 else ()) for p in pts]; o = []
    for i, (x, y, q) in enumerate(P):
        p = np.array((x, y)); a = np.array(P[i - 1][:2]); b = np.array(P[(i + 1) % len(P)][:2]); u, v = a - p, b - p; lu, lv = np.linalg.norm(u), np.linalg.norm(v)
        if q <= 1e-5 or lu < 1e-6 or lv < 1e-6: o.append((x, y)); continue
        u, v = u / lu, v / lv; h = math.acos(max(-1, min(1, u @ v))) / 2; t = min(q / max(math.tan(h), .02), lu * .49, lv * .49); R = t * math.tan(h)
        if math.pi / 2 - h < .03: o.append((x, y)); continue
        m = (u + v) / np.linalg.norm(u + v); c = p + m * (R / math.sin(h)); s, e = p + u * t - c, p + v * t - c; a0 = math.atan2(s[1], s[0]); d = (math.atan2(e[1], e[0]) - a0 + math.pi) % (2 * math.pi) - math.pi; k = max(1, int(round(abs(d) / (math.pi / 2) * n))); o += [tuple(c + R * np.array((math.cos(a0 + d * j / k), math.sin(a0 + d * j / k)))) for j in range(k + 1)]
    return o
def circle(x, y, r, n=28): return [(x + r * math.cos(a), y + r * math.sin(a)) for a in np.arange(n) * 2 * math.pi / n]
def box2(x0, y0, x1, y1, r=0, n=5): return fillet([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], r, n)
def inset(pts, d):
    from shapely.geometry import Polygon; q = Polygon(pts).buffer(-d, join_style=1, quad_segs=5); q = q if q.geom_type == 'Polygon' else max(q.geoms, key=lambda g: g.area); return list(q.exterior.coords)[:-1]
class Yard:
    def __init__(s, name):
        s.name = name; s.col = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(s.col); s.n = 0; s.mats = {}
    def _add(s, me, name, mat, bev=0, seg=2, ang=38):
        s.n += 1; o = bpy.data.objects.new(f'{s.n:04d} {name}', me); s.col.objects.link(o)
        if bev: m = o.modifiers.new('edge', 'BEVEL'); m.width = bev; m.segments = seg; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(ang); m.harden_normals = False; m.use_clamp_overlap = True
        return o
    def plate(s, out, a0, a1, mat='PAINT', bev=.004, plane='zy', holes=(), seg=2, name='plate', move=None):
        """flat plate cut to an outline, its edges rolled; holes have rolled edges too"""
        c = bpy.data.curves.new('c', 'CURVE'); c.dimensions = '2D'; c.fill_mode = 'BOTH'; a0, a1 = min(a0, a1), max(a0, a1); bev = min(bev, (a1 - a0) * .48); c.extrude = max(0, (a1 - a0) / 2 - bev); c.bevel_depth = bev; c.bevel_resolution = seg; c.offset = -bev
        for l in (out, *holes): sp = c.splines.new('POLY'); sp.points.add(len(l) - 1); [setattr(sp.points[i], 'co', (p[0], p[1], 0, 1)) for i, p in enumerate(l)]; sp.use_cyclic_u = True
        o = bpy.data.objects.new('t', c); me = bpy.data.meshes.new_from_object(o); bpy.data.objects.remove(o); n = len(me.vertices); co = np.zeros(n * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3); mid = (a0 + a1) / 2; f = [tuple(p.vertices) for p in me.polygons]; bpy.data.meshes.remove(me); bpy.data.curves.remove(c)
        v = np.array([SW[plane](p[0], p[1], p[2] + mid) for p in co]); v = v if move is None else move(v); m = M(v, f, mat); s.mesh(m, name, sharp=40, weld=True); return m
    def mesh(s, m, name='part', bev=0, seg=2, sharp=40, sub=0, weld=False, fix=True):
        me = bpy.data.meshes.new(name); me.from_pydata(m.v[:, [0, 2, 1]].tolist(), [], [q[::-1] for q in m.f]); names = sorted(set(m.m)); [me.materials.append(s.mats[a]) for a in names]; me.polygons.foreach_set('material_index', np.array([names.index(a) for a in m.m], np.int32))
        if np.abs(m.uv).any(): uv = me.uv_layers.new(name='UVMap'); li = np.zeros(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li); uv.data.foreach_set('uv', m.uv[li].ravel())
        if weld or fix:
            import bmesh; b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5) if weld else None; bmesh.ops.recalc_face_normals(b, faces=b.faces) if fix else None; b.to_mesh(me); b.free()
        me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); me.update(); me.set_sharp_from_angle(angle=math.radians(sharp)); o = s._add(me, name, None, bev, seg)
        if sub: q = o.modifiers.new('s', 'SUBSURF'); q.levels = q.render_levels = sub
        if not sub: w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 60
        return o
    def box(s, a, b, mat='PAINT', bev=.005, seg=2, name='box', r=0):
        a, b = np.minimum(a, b), np.maximum(a, b); d = b - a; i = int(np.argmin(d)); pl = ['zy', 'xz', 'xy'][i]; q = {'zy': (2, 1), 'xz': (0, 2), 'xy': (0, 1)}[pl]; s.plate(box2(a[q[0]], a[q[1]], b[q[0]], b[q[1]], r), a[i], b[i], mat, bev, pl, seg=seg, name=name)
    def tube(s, pts, r, mat='PAINT', n=14, smooth=0, name='tube', up=(0, 1, 0)):
        p = smoothline([V(*q) for q in pts], smooth) if smooth else np.array(pts, float); d = p[-1] - p[0]; up = (1, 0, 0) if abs(d[1]) > np.linalg.norm(d) * .8 else up; s.mesh(tubeq(p, r, n, mat, up=up), name, sharp=50)
    def bend(s, pts, r, R=.06, mat='PAINT', n=12, name='rail'):
        """tube bent round a former at each corner"""
        P = [V(*p) for p in pts]; o = [P[0]]
        for a, b, c in zip(P, P[1:], P[2:]):
            u, v = a - b, c - b; t = min(R, np.linalg.norm(u) * .45, np.linalg.norm(v) * .45); p, q = b + u / np.linalg.norm(u) * t, b + v / np.linalg.norm(v) * t; o += [p * (1 - k) ** 2 + 2 * b * k * (1 - k) + q * k * k for k in np.linspace(0, 1, 7)]
        o.append(P[-1]); s.tube(o, r, mat, n, name=name)
    def hose(s, pts, r=.014, n=26, name='hose', mat='HOSE', ends=True):
        p = smoothline([V(*q) for q in pts], n); s.mesh(tubeq(p, r, 9, mat, up=(.13, .9, .31)), name, sharp=60)
        if ends:
            for a, b in ((p[0], p[2]), (p[-1], p[-3])): d = (b - a) / np.linalg.norm(b - a); s.pin(a - d * .012, a + d * .05, r * 1.28, 'METAL', 10); s.pin(a - d * .012, a + d * .012, r * 1.7, 'METAL', 6)
    def pin(s, a, b, r, mat='METAL', n=24, ch=.12, name='pin'):
        """a turned pin or boss from a to b"""
        a, b = V(*a), V(*b); L = np.linalg.norm(b - a); w = (b - a) / L; u = np.cross(w, V(0, 1, 0) if abs(w[1]) < .9 else V(1, 0, 0)); u /= np.linalg.norm(u); R = np.array([w, u, np.cross(w, u)]).T; c = min(r * ch, L * .3); s.mesh(lathe([(0, 0), (0, r - c), (c, r), (L - c, r), (L, r - c), (L, 0)], n, 0, mat).at(a, R), name, sharp=35)
    def turn(s, prof, at, w, mat='METAL', n=40, name='turned', sharp=35):
        w = V(*w) / np.linalg.norm(w); u = np.cross(w, V(0, 1, 0) if abs(w[1]) < .9 else V(1, 0, 0)); u /= np.linalg.norm(u); s.mesh(lathe(prof, n, 0, mat).at(at, np.array([w, u, np.cross(w, u)]).T), name, sharp=sharp)
    def bolts(s, pts, w, r=.011, mat='METAL', h=.008):
        """hexagon heads on their washers"""
        w = V(*w) / np.linalg.norm(w); u = np.cross(w, V(0, 1, 0) if abs(w[1]) < .9 else V(1, 0, 0)); u /= np.linalg.norm(u); R = np.array([w, u, np.cross(w, u)]).T; one = lathe([(0, r * 1.5), (.0025, r * 1.5), (.0025, r * .9)], 12, 0, mat) + lathe([(.0025, r), (h, r), (h + r * .12, r * .82), (h + r * .12, 0)], 6, 0, mat); q = M()
        for i, p in enumerate(pts): q = q + one.at(p, R @ rot(0, (i * 37) % 60))
        s.mesh(q, 'bolts', sharp=30)
    def weld(s, pts, r=.006, mat='PAINT'):
        """a run of weld: a rippled bead"""
        p = np.array(pts, float); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; n = max(5, int(L[-1] / .030)); q = np.stack([np.interp(np.linspace(0, L[-1], n), L, p[:, i]) for i in range(3)], 1); s.mesh(tubeq(q, r * (1 + .16 * np.cos(np.arange(n) * 2.1)), 5, mat, up=(.3, .8, .2)), 'weld', sharp=80)
    def ram(s, a, b, r=.055, rod=.55, mat='DARK', eye=.05, w=.07, name='ram'):
        """a hydraulic ram between two pins: barrel, gland, chromed rod, an eye at each end"""
        a, b = V(*a), V(*b); L = np.linalg.norm(b - a); u = (b - a) / L; ax = V(1, 0, 0); g = a + u * L * rod
        for p in (a, b): s.pin(p - ax * w / 2, p + ax * w / 2, r * 1.05, mat, 24); s.pin(p - ax * (w / 2 + .028), p + ax * (w / 2 + .028), r * .52, 'METAL', 18)
        s.turn([(r * .8, 0), (r * .8, r * .9), (r * 1.0, r), (L * rod - .05, r), (L * rod - .05, r * 1.16), (L * rod - .005, r * 1.16), (L * rod, r * 1.08), (L * rod, r * .5)], a, u, mat, 28, name); s.turn([(L * rod - .002, r * .72), (L * rod + .012, r * .72), (L * rod + .016, r * .58)], a, u, 'RUBBER', 24); s.pin(g, b - u * r * .9, r * .55, 'ROD', 22, .02); up = np.cross(ax, u)
        for t in (.12, rod - .05 / L * 1.0 - .06): p = a + u * L * t + up * r; s.pin(p - up * .01, p + up * .028, r * .36, mat, 14)
        p, q = a + u * L * .12 + up * (r + .028), a + u * L * (rod - .05 / L - .06) + up * (r + .028); s.tube([p, q], .009, 'METAL', 8)
    def decal(s, c, right, up, w, h, uv): s.mesh(quad(c, -V(*right), up, w, h, 'DECAL', uv), 'decal', fix=False)
def finishes(mats, F, paint=(.62, .30, .012), dark=(.030, .032, .034)):
    """the cars' own materials, and what plant has that they don't"""
    P, W = F.node_mat, lambda m, a=1., **k: F.weather(m, a, dirt=(.150, .112, .072), low=1.15, **k); mud = dict(low=1.15)
    def worn(m, edge=.0035, show=(.20, .185, .17), rust=(.13, .045, .016), much=.5):
        """paint gone from the edges and in chips: primer and bright steel, rust round it"""
        nt = m.node_tree; N, L = nt.nodes.new, nt.links.new; o = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]; was = o.inputs[0].links[0].from_socket; bv = N('ShaderNodeBevel'); bv.samples = 6; bv.inputs[0].default_value = edge; g = N('ShaderNodeNewGeometry'); dt = N('ShaderNodeVectorMath'); dt.operation = 'DOT_PRODUCT'; L(bv.outputs[0], dt.inputs[0]); L(g.outputs['Normal'], dt.inputs[1]); ra = N('ShaderNodeMapRange'); ra.inputs[1].default_value = .995; ra.inputs[2].default_value = .93; L(dt.outputs['Value'], ra.inputs[0]); n = N('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 26; n.inputs['Detail'].default_value = 8; n.inputs['Roughness'].default_value = .68; L(g.outputs['Position'], n.inputs['Vector']); th = N('ShaderNodeMapRange'); th.inputs[1].default_value = .62 - .10 * much; th.inputs[2].default_value = .66 - .10 * much; L(n.outputs[0], th.inputs[0]); mu = N('ShaderNodeMath'); mu.operation = 'MULTIPLY'; L(ra.outputs[0], mu.inputs[0]); L(th.outputs[0], mu.inputs[1]); th2 = N('ShaderNodeMapRange'); th2.inputs[1].default_value = .745 - .03 * much; th2.inputs[2].default_value = .765 - .03 * much; L(n.outputs[0], th2.inputs[0]); mx = N('ShaderNodeMath'); mx.operation = 'MAXIMUM'; L(mu.outputs[0], mx.inputs[0]); L(th2.outputs[0], mx.inputs[1])
        b = N('ShaderNodeBsdfPrincipled'); c = N('ShaderNodeMix'); c.data_type = 'RGBA'; c.inputs[6].default_value = (*rust, 1); c.inputs[7].default_value = (*show, 1); n2 = N('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value = 90; L(g.outputs['Position'], n2.inputs['Vector']); q = N('ShaderNodeMapRange'); q.inputs[1].default_value = .42; q.inputs[2].default_value = .56; L(n2.outputs[0], q.inputs[0]); L(q.outputs[0], c.inputs[0]); L(c.outputs[2], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .55; b.inputs['Metallic'].default_value = .6; ms = N('ShaderNodeMixShader'); L(mx.outputs[0], ms.inputs[0]); L(was, ms.inputs[1]); L(b.outputs[0], ms.inputs[2]); L(ms.outputs[0], o.inputs[0]); return m
    def steel(nt, b):   # shoe and bucket steel: brown rust, polished where the ground rubs it
        N, L = nt.nodes.new, nt.links.new; g = N('ShaderNodeNewGeometry'); n = N('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 14; n.inputs['Detail'].default_value = 9; n.inputs['Roughness'].default_value = .7; L(g.outputs['Position'], n.inputs['Vector']); r = N('ShaderNodeValToRGB'); E = r.color_ramp.elements; E[0].position = .30; E[0].color = (.045, .026, .016, 1); E[1].position = .72; E[1].color = (.20, .175, .15, 1); e = E.new(.52); e.color = (.085, .056, .038, 1); L(n.outputs[0], r.inputs[0]); L(r.outputs[0], b.inputs['Base Color']); q = N('ShaderNodeMapRange'); q.inputs[1].default_value = .4; q.inputs[2].default_value = .75; q.inputs[3].default_value = .78; q.inputs[4].default_value = .34; L(n.outputs[0], q.inputs[0]); L(q.outputs[0], b.inputs['Roughness']); bp = N('ShaderNodeBump'); bp.inputs['Strength'].default_value = .35; bp.inputs['Distance'].default_value = .002; L(n.outputs[0], bp.inputs['Height']); L(bp.outputs[0], b.inputs['Normal'])
    def chequer(nt, b): F.bump(70, .8, .002)(nt, b)
    m = dict(mats); m.update(PAINT=W(worn(P('HG plant paint', paint, .38, 0, .55, spec=.5, extra=F.bump(5, .06, .004)), much=.55), .75, base=.10, streak=.22), DARK=W(worn(P('HG plant dark', dark, .46, 0, .25, extra=F.bump(400, .15, .0006)), much=.5), .8, base=.14), TRACK=W(P('HG track steel', (.08, .06, .045), .6, .75, extra=steel), 1.25, base=.30, crevice=1.0), CAST=W(worn(P('HG plant casting', dark, .60, 0, .1, extra=F.bump(160, .45, .0016)), much=.4), .8, base=.12), ROD=W(P('HG ram rod', (.72, .73, .74), .10, 1), .25, base=.03), HOSE=W(P('HG hose', (.016, .016, .017), .55, extra=F.bump(600, .25, .0006)), .8, base=.12), GRIP=W(P('HG grip tread', (.030, .030, .031), .9, extra=F.bump(330, 1.0, .002)), .9, base=.2), MESHY=P('HG void', (.004, .004, .004), .9), BEACON=P('HG beacon', (.75, .20, .008), .12, 0, .8, extra=F.lens(0)))
    d = F.node_mat('HG plant decals', (.8, .8, .8), .42, 0, .35); nt = d.node_tree; b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load('/tmp/plant_decals.png', check_existing=True); nt.links.new(t.outputs[0], b.inputs['Base Color']); nt.links.new(t.outputs[1], b.inputs['Alpha']); m['DECAL'] = d; return m
SORTS = 'PAINT DARK TRACK CAST ROD HOSE GRIP MESHY BEACON DECAL METAL RUBBER PLASTIC GLOSS LAMPCHROME HEAD TAIL MIRROR EXHAUST SEAT PADDING CARPET LINING SCREEN LAMPGLOSS WIPER GALV WOODX WOODY WOODZ PLY BRICKA BRICKB BLOCK CONCRETE WRAP SOIL STONE SAND BAG POLY TYRE REFLECT FOIL SLATE AMBER CABLE TILEC CLAYT POSTER NET CLOTH'.split()
LIKE = {'RUBBER': (.022, .022, .023), 'PLASTIC': (.045, .045, .046), 'ROD': (.72, .73, .74), 'TRACK': (.085, .060, .042), 'HOSE': (.016, .016, .017), 'GRIP': (.030, .030, .031), 'MESHY': (.004, .004, .004), 'BEACON': (.75, .20, .008), 'DECAL': (1, 1, 1), 'POSTER': (1, 1, 1), 'CLOTH': (1, 1, 1), 'METAL': (.28, .28, .28), 'GLOSS': (.007, .007, .008), 'LAMPCHROME': (.72, .73, .75), 'HEAD': (.62, .66, .70), 'TAIL': (.30, .006, .007), 'MIRROR': (.75, .76, .78), 'EXHAUST': (.006, .006, .006), 'SEAT': (.085, .086, .092), 'PADDING': (.040, .040, .042), 'CARPET': (.038, .037, .037), 'LINING': (.40, .39, .37), 'SCREEN': (.02, .05, .06), 'LAMPGLOSS': (.010, .010, .011), 'WIPER': (.014, .014, .0145), 'CAST': (.030, .032, .034), 'DARK': (.030, .032, .034), 'PAINT': (.62, .30, .012)}
