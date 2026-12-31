"""Run inside Blender: brings in a vehicle (.npz) as proper objects with real materials, in a scene of its own under a real sky photograph."""
import bpy, numpy as np, math, os
from mathutils import Vector
HERE = r"C:\Users\Kurt\Hard Graft\Tools\Vehicles\Blender"
def node_mat(name, col, rough, metal=0, coat=0, em=0, spec=.5, extra=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); o = nt.nodes.new('ShaderNodeOutputMaterial'); b = nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0], o.inputs[0]); S = b.inputs; S['Base Color'].default_value = (*col, 1); S['Roughness'].default_value = rough; S['Metallic'].default_value = metal; S['Coat Weight'].default_value = coat; S['Coat Roughness'].default_value = .02; S['Specular IOR Level'].default_value = spec
    if em: S['Emission Color'].default_value = (*col, 1); S['Emission Strength'].default_value = em
    if extra: extra(nt, b)
    m.diffuse_color = (*col, 1); return m
def bump(scale, strength, dist=.001):
    def f(nt, b): n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; c = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(c.outputs['Object'], n.inputs['Vector']); u = nt.nodes.new('ShaderNodeBump'); u.inputs['Strength'].default_value = strength; u.inputs['Distance'].default_value = dist; nt.links.new(n.outputs[0], u.inputs['Height']); nt.links.new(u.outputs[0], b.inputs['Normal'])
    return f
def clear(name, tint, ior=1.5):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; o, mx, tr, gl, fr = N('ShaderNodeOutputMaterial'), N('ShaderNodeMixShader'), N('ShaderNodeBsdfTransparent'), N('ShaderNodeBsdfGlossy'), N('ShaderNodeFresnel'); fr.inputs[0].default_value = ior; gb = N('ShaderNodeNewGeometry'); mr = N('ShaderNodeMapRange'); mr.inputs[3].default_value = ior; mr.inputs[4].default_value = 1 / ior; nt.links.new(gb.outputs['Backfacing'], mr.inputs[0]); nt.links.new(mr.outputs[0], fr.inputs[0]); gl.inputs['Roughness'].default_value = .0; tr.inputs[0].default_value = (*tint, 1)
    for a, b in ((fr.outputs[0], mx.inputs[0]), (tr.outputs[0], mx.inputs[1]), (gl.outputs[0], mx.inputs[2]), (mx.outputs[0], o.inputs[0])): nt.links.new(a, b)
    m.diffuse_color = (*tint, .3); return m
def flake(nt, b):
    """metallic flake under the lacquer: tiny facets, each tilted its own way"""
    c = nt.nodes.new('ShaderNodeTexCoord'); v = nt.nodes.new('ShaderNodeTexVoronoi'); v.inputs['Scale'].default_value = 3200; nt.links.new(c.outputs['Object'], v.inputs['Vector']); s = nt.nodes.new('ShaderNodeVectorMath'); s.operation = 'SUBTRACT'; s.inputs[1].default_value = (.5, .5, .5); nt.links.new(v.outputs['Color'], s.inputs[0]); k = nt.nodes.new('ShaderNodeVectorMath'); k.operation = 'SCALE'; k.inputs['Scale'].default_value = .11; nt.links.new(s.outputs[0], k.inputs[0]); g = nt.nodes.new('ShaderNodeNewGeometry'); a = nt.nodes.new('ShaderNodeVectorMath'); nt.links.new(g.outputs['Normal'], a.inputs[0]); nt.links.new(k.outputs[0], a.inputs[1]); n = nt.nodes.new('ShaderNodeVectorMath'); n.operation = 'NORMALIZE'; nt.links.new(a.outputs[0], n.inputs[0]); nt.links.new(n.outputs[0], b.inputs['Normal'])
def weave(nt, b):
    """twill carbon under lacquer"""
    c = nt.nodes.new('ShaderNodeTexCoord'); w = nt.nodes.new('ShaderNodeTexChecker'); w.inputs['Scale'].default_value = 260; m = nt.nodes.new('ShaderNodeMapping'); m.inputs['Rotation'].default_value = (.6, .5, .785); nt.links.new(c.outputs['Object'], m.inputs[0]); nt.links.new(m.outputs[0], w.inputs['Vector']); w.inputs['Color1'].default_value = (.010, .010, .011, 1); w.inputs['Color2'].default_value = (.040, .041, .043, 1); nt.links.new(w.outputs[0], b.inputs['Base Color'])
def picture(file):
    def g(nt, b):
        p = os.path.join(HERE, file)
        if os.path.exists(p): t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(p, check_existing=True); nt.links.new(t.outputs[0], b.inputs['Base Color'])
    return g
def moulded(nt, b):
    """rubber grain, and the maker's lettering stood up on the sidewall, from the wheel's own middle"""
    N, L = nt.nodes.new, nt.links.new; c = N('ShaderNodeTexCoord'); s = N('ShaderNodeSeparateXYZ'); L(c.outputs['Object'], s.inputs[0])
    def m(op, x, y=0., y2=None):
        n = N('ShaderNodeMath'); n.operation = op
        for i, q in enumerate((x, y) if y2 is None else (x, y, y2)): (L(q, n.inputs[i]) if hasattr(q, 'links') else setattr(n.inputs[i], 'default_value', q))
        return n.outputs[0]
    Y, Z = s.outputs[1], s.outputs[2]; r = m('SQRT', m('ADD', m('MULTIPLY', Y, Y), m('MULTIPLY', Z, Z))); a = m('ARCTAN2', Y, Z); sg = m('SIGN', s.outputs[0]); u = m('ADD', m('MULTIPLY', m('MULTIPLY', a, sg), 1 / (2 * math.pi)), .5); v = m('DIVIDE', m('SUBTRACT', r, .268), .026); xy = N('ShaderNodeCombineXYZ'); L(u, xy.inputs[0]); L(v, xy.inputs[1]); p = os.path.join(HERE, 'tyre_side.png'); g = N('ShaderNodeTexNoise'); g.inputs['Scale'].default_value = 420; L(c.outputs['Object'], g.inputs['Vector']); bp = N('ShaderNodeBump'); bp.inputs['Strength'].default_value = .30; bp.inputs['Distance'].default_value = .0008; L(g.outputs[0], bp.inputs['Height']); last = bp
    if os.path.exists(p):
        t = N('ShaderNodeTexImage'); t.image = bpy.data.images.load(p, check_existing=True); t.image.colorspace_settings.name = 'Non-Color'; t.extension = 'CLIP'; L(xy.outputs[0], t.inputs['Vector']); b2 = N('ShaderNodeBump'); b2.inputs['Strength'].default_value = 1; b2.inputs['Distance'].default_value = .0012; L(t.outputs[0], b2.inputs['Height']); L(bp.outputs[0], b2.inputs['Normal']); last = b2; mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.inputs[6].default_value = (.020, .020, .0205, 1); mx.inputs[7].default_value = (.050, .050, .051, 1); L(t.outputs[0], mx.inputs[0]); L(mx.outputs[2], b.inputs['Base Color'])
    L(last.outputs[0], b.inputs['Normal'])
def lens(col):
    def f(nt, b): b.inputs['Transmission Weight'].default_value = .35; w = nt.nodes.new('ShaderNodeTexVoronoi'); w.inputs['Scale'].default_value = 170; c = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(c.outputs['Object'], w.inputs['Vector']); u = nt.nodes.new('ShaderNodeBump'); u.inputs['Strength'].default_value = .25; u.inputs['Distance'].default_value = .002; nt.links.new(w.outputs[0], u.inputs['Height']); nt.links.new(u.outputs[0], b.inputs['Normal'])
    return f
GRIME = [1.0]                              # how lived-in: 1 a working car, .25 just washed
def weather(m, amount=1.0, dirt=(.078, .069, .058), low=.78, crevice=.7, streak=.16, base=.05, rough=.92, vary=.12):
    amount = amount * GRIME[0]
    """Hard Graft's world is lived in: road film up from the sills, dirt in the gaps, runs under the windows, nothing evenly shiny"""
    nt = m.node_tree; N, L = nt.nodes.new, nt.links.new; o = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]; was = o.inputs[0].links[0].from_socket; tc = N('ShaderNodeTexCoord'); geo = N('ShaderNodeNewGeometry'); sep = N('ShaderNodeSeparateXYZ'); L(geo.outputs['Position'], sep.inputs[0])
    def math_(op, x, y=None, clamp=False):
        n = N('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
        for i, q in enumerate((x, y)):
            if q is None: continue
            if isinstance(q, (int, float)): n.inputs[i].default_value = q
            else: L(q, n.inputs[i])
        return n.outputs[0]
    def noise(scale, stretch=(1, 1, 1), detail=6, rough_=.6):
        mp = N('ShaderNodeMapping'); mp.inputs['Scale'].default_value = stretch; L(geo.outputs['Position'], mp.inputs[0]); n = N('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail; n.inputs['Roughness'].default_value = rough_; L(mp.outputs[0], n.inputs['Vector']); return n.outputs[0]
    def ramp(x, a, b): n = N('ShaderNodeMapRange'); n.inputs[1].default_value = a; n.inputs[2].default_value = b; n.inputs[3].default_value = 0; n.inputs[4].default_value = 1; n.clamp = True; n.interpolation_type = 'SMOOTHSTEP'; L(x, n.inputs[0]); return n.outputs[0]
    up = math_('POWER', ramp(sep.outputs[2], low, .10), 1.5); cloud = noise(2.6); spots = ramp(noise(240, detail=3), .52, .78); film = math_('MULTIPLY', up, math_('ADD', math_('MULTIPLY', ramp(cloud, .30, .72), .70), math_('MULTIPLY', spots, .30)))
    runs = math_('MULTIPLY', ramp(noise(1.0, (34, 34, 1.3), 4), .56, .78), streak); ao = N('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value = .035; ao.samples = 8; crev = math_('MULTIPLY', math_('SUBTRACT', 1.0, ramp(ao.outputs['AO'], .15, .80)), crevice); dust = math_('MULTIPLY', ramp(noise(7), .35, .75), base)
    f = math_('MULTIPLY', math_('ADD', math_('ADD', film, runs), math_('ADD', crev, dust)), amount, True); d = N('ShaderNodeBsdfPrincipled'); mixc = N('ShaderNodeMix'); mixc.data_type = 'RGBA'; mixc.inputs[6].default_value = (*[c * .62 for c in dirt], 1); mixc.inputs[7].default_value = (*[min(1, c * 1.5) for c in dirt], 1); L(noise(18), mixc.inputs[0]); L(mixc.outputs[2], d.inputs['Base Color']); d.inputs['Roughness'].default_value = rough; mx = N('ShaderNodeMixShader'); L(f, mx.inputs[0]); L(was, mx.inputs[1]); L(d.outputs[0], mx.inputs[2]); L(mx.outputs[0], o.inputs[0])
    b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED' and n != d]
    if b and vary: r0 = b[0].inputs['Roughness'].default_value; L(math_('ADD', r0 - vary * .4, math_('MULTIPLY', ramp(noise(5.5), .25, .75), vary)), b[0].inputs['Roughness']); c0 = b[0].inputs['Coat Roughness']; L(math_('ADD', .035, math_('MULTIPLY', ramp(noise(3.1), .3, .8), .10)), c0)
    return m
def symbols_():
    """printed symbols: the sheet's white is the ink, the rest is clear. They glow with the side lights"""
    m = node_mat('HG switch symbols', (.70, .71, .70), .5); nt = m.node_tree; b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]; p = os.path.join(HERE, 'symbols.png')
    if os.path.exists(p): t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(p, check_existing=True); nt.links.new(t.outputs[0], b.inputs['Alpha'])
    return m
def screen():
    m = node_mat('HG screens', (.01, .01, .01), .12, 0, 1); nt = m.node_tree; b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]; p = os.path.join(HERE, 'screens.png')
    if os.path.exists(p): t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(p, check_existing=True); nt.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = .9
    return m
def materials(paint):
    P, W = node_mat, weather; return dict(PAINT=W(P('HG paint', paint, .34, .72, 1.0, spec=.5, extra=flake), .75, base=.02), PLASTIC=W(P('HG textured plastic', (.045, .045, .046), .70, spec=.35, extra=bump(900, .4, .0008)), .55, base=.05), GLOSS=W(P('HG gloss black', (.007, .007, .008), .16, 0, .6), .55, crevice=.45, base=.02), RUBBER=W(P('HG seal', (.022, .022, .023), .72, spec=.3), .9, base=.14), CHROME=W(P('HG chrome', (.58, .59, .60), .16, 1), .9, base=.08), GLASS=W(clear('HG glass', (.80, .85, .83)), .45, crevice=.6, streak=.08, base=.035, vary=0), CLEAR=W(clear('HG lamp cover', (.90, .90, .87)), .7, streak=.10, base=.07, vary=0), RED=W(P('HG lens red', (.20, .004, .005), .10, 0, .8, extra=lens(0)), .8), AMBER=W(P('HG lens amber', (.48, .15, .012), .10, 0, .8, extra=lens(0)), .8), CASTING=P('HG casting', (.22, .22, .215), .55, .8, extra=bump(260, .4, .001)), LAGGING=P('HG lagging', (.022, .022, .023), .95, extra=bump(180, .6, .002)), YELLOW=P('HG yellow cap', (.62, .36, .02), .45), BLUECAP=P('HG blue cap', (.02, .10, .42), .45), BOTTLE=P('HG bottle', (.52, .50, .42), .42, spec=.4), DOME=P('HG cabin lamp', (.62, .61, .58), .35, spec=.4), MAIN=P('HG main beam', (.62, .66, .70), .05, .3, 1), PLATELAMP=P('HG plate lamp', (.60, .60, .57), .25), STITCHLIGHT=P('HG lining stitch', (.30, .29, .27), .8), WIPER=P('HG wiper', (.014, .014, .0145), .55, spec=.3), STITCH=P('HG stitching', (.20, .20, .205), .7), STITCHED=P('HG marker', (.30, .03, .02), .6), CARBON=W(P('HG carbon', (.02, .02, .021), .35, .3, 1.0, extra=weave), .6, base=.04), BLUED=W(P('HG blued steel', (.33, .34, .50), .16, 1), .7, base=.05), EXHAUST=P('HG soot', (.006, .006, .006), .95), LAMPCHROME=P('HG lamp reflector', (.72, .73, .75), .07, 1), LAMPGLOSS=P('HG lamp black', (.010, .010, .011), .14, 0, .5), POLISHED=W(P('HG polished lip', (.70, .71, .72), .09, 1, .5), .55, base=.03), STEEL=W(P('HG wheel steel', (.030, .031, .033), .42, .2, .15), .9, base=.10), HOUSING=P('HG lamp housing', (.055, .056, .060), .34, .35), HEAD=P('HG headlamp', (.62, .66, .70), .06, .3, 1), DRL=P('HG daylight strip', (.82, .84, .86), .3, 0, 0, .25), TAIL=W(P('HG tail', (.30, .006, .007), .10, 0, .8, .05, extra=lens(0)), .8), BRAKE=W(P('HG brake', (.24, .004, .005), .10, 0, .8, extra=lens(0)), .8), TURN=W(P('HG indicator', (.42, .13, .012), .10, 0, .8, extra=lens(0)), .8), REVERSE=W(P('HG reverse', (.46, .47, .47), .12, 0, .8, extra=lens(0)), .8), CABIN=P('HG cabin', (.048, .048, .050), .82, spec=.3, extra=bump(700, .3, .0005)), SEAT=P('HG seat cloth', (.085, .086, .092), .95, spec=.2, extra=bump(1500, .6, .0008)), ALLOY=W(P('HG alloy', (.50, .50, .505), .28, .9, .4), .7, (.060, .046, .036), low=.7, base=.10, crevice=.9), TYRE=W(P('HG tyre', (.022, .022, .0225), .80, spec=.18, extra=moulded), .32, (.050, .047, .043), low=.45, base=.06), DISC=W(P('HG brake disc', (.26, .25, .24), .42, .9), .8, (.12, .06, .03), base=.2), UNDER=W(P('HG underneath', (.014, .013, .012), .95, spec=.2), 1.0, base=.2), PLATEF=W(P('HG plate front', (.62, .62, .58), .42, 0, .3, extra=picture('plate_front.png')), .9, base=.08), PLATER=W(P('HG plate rear', (.62, .40, .03), .42, 0, .3, extra=picture('plate_rear.png')), .9, base=.08), LAMPBLACK=P('HG lamp black', (.012, .010, .011), .18, 0, .5), CLEARRED=W(clear('HG red lamp cover', (.62, .10, .10)), .6, streak=.10, base=.05, vary=0), WHEELDARK=W(P('HG wheel dark', (.018, .018, .019), .30, .3, .5), .7, (.060, .046, .036), low=.7, base=.10), PADDING=P('HG dash top', (.040, .040, .042), .86, spec=.28, extra=bump(520, .55, .0007)), TRIM=P('HG trim', (.20, .20, .205), .34, .8), LEATHER=P('HG leather', (.034, .033, .033), .52, spec=.4, extra=bump(330, .35, .0008)), SEATTRIM=P('HG seat side', (.048, .048, .051), .80, spec=.25, extra=bump(420, .5, .0008)), CARPET=P('HG carpet', (.038, .037, .037), .98, spec=.1, extra=bump(900, .9, .002)), LINING=P('HG lining', (.40, .39, .37), .95, spec=.15, extra=bump(900, .3, .0006)), BELT=P('HG belt', (.030, .030, .031), .75, extra=bump(700, .5, .0005)), BUCKLE=P('HG buckle', (.35, .02, .02), .45), HAZARD=P('HG hazard', (.40, .03, .03), .4), SPEAKER=P('HG speaker', (.018, .018, .018), .7, extra=bump(420, .9, .0015)), SCREEN=screen(), SYMBOL=symbols_(), FOG=P('HG rear fog', (.30, .006, .006), .12, 0, .8), GAP=P('HG gap', (.004, .0035, .003), .98), SIGN=P('HG sign', (.8, .76, .5), .45), MIRROR=P('HG mirror', (.75, .76, .78), .02, 1), BEACON=P('HG beacon', (.01, .05, .4), .12, 0, 1), METAL=W(P('HG metal', (.28, .28, .28), .5, .9), 1.0, (.10, .065, .045), base=.2), LIVERY=W(P('HG livery', (.7, .7, .7), .4, 0, .7), 1.0))
def obj(name, v, f, n, c, cls, mats, col):
    me = bpy.data.meshes.new(name); me.from_pydata(v[:, [0, 2, 1]].tolist(), [], f[:, ::-1].tolist()); cs = sorted(set(c.tolist())); [me.materials.append(mats[cls[q]]) for q in cs]; me.polygons.foreach_set('material_index', np.searchsorted(cs, c).astype(np.int32)); me.polygons.foreach_set('use_smooth', np.ones(len(f), bool)); me.update(); me.normals_split_custom_set_from_vertices(n[:, [0, 2, 1]].tolist()); o = bpy.data.objects.new(name, me); col.objects.link(o); return o
LAMPS = dict(FOG=('HG rear fog', (1, .012, .008), 26), SYMBOL=('HG switch symbols', (.80, .90, 1), .55), PLATELAMP=('HG plate lamp', (1, .95, .86), 8), DOME=('HG cabin lamp', (1, .90, .74), 14), DRL=('HG daylight strip', (.86, .93, 1), 9), HEAD=('HG headlamp', (.86, .92, 1), 60), MAIN=('HG main beam', (.88, .93, 1), 60), TAIL=('HG tail', (1, .012, .010), 5), BRAKE=('HG brake', (1, .012, .008), 16), TURN=('HG indicator', (1, .30, .012), 14), REVERSE=('HG reverse', (1, .97, .92), 10))
CABIN_W = 9.
def lights(sc, on=('DRL', 'HEAD', 'TAIL'), side=0, dark=.012):
    """lamps lit as the driver would have them. side: -1 left, 1 right, 0 both, for the indicators. Dipped beam has a British cut-off, low on the right and kicked up to the left, so it doesn't dazzle"""
    for k, (n, c, e) in LAMPS.items():
        m = bpy.data.materials.get(n)
        if not m: continue
        nt = m.node_tree; b = [q for q in nt.nodes if q.type == 'BSDF_PRINCIPLED' and not q.inputs['Emission Color'].is_linked][0]; lit = k in on or k in ('PLATELAMP', 'SYMBOL') and 'TAIL' in on; b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = e if lit else 0
        if k == 'TURN' and lit and side: g = nt.nodes.new('ShaderNodeNewGeometry'); s = nt.nodes.new('ShaderNodeSeparateXYZ'); t = nt.nodes.new('ShaderNodeMath'); t.operation = 'GREATER_THAN' if side > 0 else 'LESS_THAN'; t.inputs[1].default_value = 0; u = nt.nodes.new('ShaderNodeMath'); u.operation = 'MULTIPLY'; u.inputs[1].default_value = e; nt.links.new(g.outputs['Position'], s.inputs[0]); nt.links.new(s.outputs[0], t.inputs[0]); nt.links.new(t.outputs[0], u.inputs[0]); nt.links.new(u.outputs[0], b.inputs['Emission Strength'])
    for n in ('Background',):
        q = sc.world.node_tree.nodes.get(n) or [a for a in sc.world.node_tree.nodes if a.type == 'BACKGROUND'][0]; q.inputs[1].default_value *= dark
    if 'sun' in sc.objects: sc.objects['sun'].data.energy = 0
    def spot(name, at, to, size, watts, col, beam=False, blend=.6, soft=.03):
        l = bpy.data.lights.new(name, 'SPOT'); l.energy = watts; l.color = col; l.spot_size = math.radians(size); l.spot_blend = blend; l.shadow_soft_size = soft; o = bpy.data.objects.new(name, l); sc.collection.objects.link(o); a, t = Vector((at[0], at[2], at[1])), Vector((to[0], to[2], to[1])); o.location = a; o.rotation_euler = (t - a).to_track_quat('-Z', 'Y').to_euler()
        if beam:
            l.use_nodes = True; nt = l.node_tree; e = [q for q in nt.nodes if q.type == 'EMISSION'][0]; tc = nt.nodes.new('ShaderNodeTexCoord'); s = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Normal'], s.inputs[0])
            def m(op, x, y=0., clamp=False):
                q = nt.nodes.new('ShaderNodeMath'); q.operation = op; q.use_clamp = clamp
                for i, v in enumerate((x, y)): nt.links.new(v, q.inputs[i]) if hasattr(v, 'links') else setattr(q.inputs[i], 'default_value', v)
                return q.outputs[0]
            fw = m('ABSOLUTE', s.outputs[2]); h = m('DIVIDE', s.outputs[0], fw); v = m('DIVIDE', s.outputs[1], fw); kick = m('MULTIPLY', m('MAXIMUM', m('MULTIPLY', h, -1.), 0.), .27); line = m('SUBTRACT', m('ADD', kick, .012), v); cut = m('MULTIPLY', line, 38., True); core = m('POWER', 2.718, m('MULTIPLY', m('ADD', m('MULTIPLY', h, h), m('MULTIPLY', m('MULTIPLY', m('ADD', v, .05), m('ADD', v, .05)), 26.)), -5.)); wide = m('POWER', 2.718, m('MULTIPLY', m('ADD', m('MULTIPLY', m('MULTIPLY', h, h), .9), m('MULTIPLY', m('MULTIPLY', v, v), 9.)), -1.4)); nt.links.new(m('MULTIPLY', cut, m('ADD', core, m('MULTIPLY', wide, .16))), e.inputs['Strength'])
        return o
    for s in (-1, 1):
        if 'HEAD' in on: spot('dip %d' % s, (s * .66, .685, 2.10), (s * .66, .685 - .0, 12), 130, 24000, (1, .96, .90), True)
        if 'MAIN' in on: spot('main %d' % s, (s * .60, .685, 2.10), (s * .55, .72, 14), 34, 26000, (1, .96, .90), blend=1)
        if 'REVERSE' in on: spot('rev %d' % s, (s * .50, .87, -2.10), (s * .6, .1, -4.2), 120, 26, (1, .95, .88), blend=1)
        if 'TURN' in on and (not side or side == s): spot('turn f %d' % s, (s * .80, .70, 2.02), (s * 2.4, .2, 3.6), 120, 14, (1, .33, .03), blend=1); spot('turn r %d' % s, (s * .78, .88, -2.02), (s * 2.0, .2, -3.6), 120, 14, (1, .33, .03), blend=1)
        if 'TAIL' in on or 'BRAKE' in on: spot('tail %d' % s, (s * .62, .90, -2.12), (s * .7, .1, -3.9), 140, 22 if 'BRAKE' in on else 6, (1, .02, .015), blend=1, soft=.12)
        if 'TAIL' in on: spot('plate %d' % s, (s * .14, .600, -2.165), (s * .11, .50, -2.135), 150, .22, (1, .95, .86), blend=1, soft=.01)
    if 'DOME' in on:                                         # courtesy lights: front pair, middle, boot
        for x, z, y in ((-.044, .050, 1.335), (.044, .050, 1.335), (0, -.80, 1.335)): spot('cabin %.2f %.2f' % (x, z), (x, y, z), (x * 4, .4, z - .02), 165, CABIN_W, (1, .90, .76), blend=1, soft=.02)
        spot('boot lamp', (-.61, .885, -1.52), (.2, .45, -1.5), 160, CABIN_W * .5, (1, .93, .82), blend=1, soft=.02)
    if 'FOG' in on: spot('fog', (.485, .452, -2.20), (.5, .1, -4), 140, 30, (1, .02, .015), blend=1, soft=.05)
def opened(sc, k=1.0):
    """everything that opens, opened on its own hinge"""
    for n, ax, d in (('Door front R', 2, 62), ('Door front L', 2, -62), ('Door rear R', 2, 60), ('Door rear L', 2, -60), ('Tailgate', 0, -72), ('Bonnet', 0, 48)):
        o = sc.objects.get(n); r = [0, 0, 0]; r[ax] = math.radians(d * k); o.rotation_euler = r
    # the gas struts follow: each end turns on its ball to face the other
    bpy.context.view_layer.update(); tg = sc.objects['Tailgate']; T_ = tg.matrix_local.to_3x3()
    for s in 'RL':
        a, b = sc.objects.get('Tailgate strut ' + s), sc.objects.get('Tailgate strut rod ' + s)
        if a and b: d0 = tg.location + b.location - a.location; d1 = tg.location + T_ @ b.location - a.location; a.rotation_euler = d0.rotation_difference(d1).to_euler(); b.rotation_euler = d0.rotation_difference(T_.inverted() @ d1).to_euler()
def stage(sc):
    if 'ground' not in sc.objects:
        me = bpy.data.meshes.new('ground'); me.from_pydata([(-40, -40, 0), (40, -40, 0), (40, 40, 0), (-40, 40, 0)], [], [(0, 1, 2, 3)]); o = bpy.data.objects.new('ground', me); sc.collection.objects.link(o); me.materials.append(node_mat('HG tarmac', (.055, .055, .057), .85, extra=bump(120, .6, .004)))
    w_ = bpy.data.worlds.get('HG sky') or bpy.data.worlds.new('HG sky'); sc.world = w_; w_.use_nodes = True; nt = w_.node_tree; nt.nodes.clear(); o, b, e = nt.nodes.new('ShaderNodeOutputWorld'), nt.nodes.new('ShaderNodeBackground'), nt.nodes.new('ShaderNodeTexEnvironment'); f = os.path.join(bpy.utils.resource_path('LOCAL'), 'datafiles', 'studiolights', 'world', 'city.exr'); f = f if os.path.exists(f) else os.path.join(os.path.dirname(bpy.__file__), '5.3', 'datafiles', 'studiolights', 'world', 'city.exr'); e.image = bpy.data.images.load(f, check_existing=True); nt.links.new(e.outputs[0], b.inputs[0]); nt.links.new(b.outputs[0], o.inputs[0]); b.inputs[1].default_value = 1.15
    if 'sun' not in sc.objects: l = bpy.data.lights.new('sun', 'SUN'); l.energy = 2.2; l.angle = .03; q = bpy.data.objects.new('sun', l); q.rotation_euler = (.75, .25, .9); sc.collection.objects.link(q)
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'AgX'; sc.view_settings.exposure = 0; sc.view_settings.look = 'AgX - Medium High Contrast'
VIEWS = {'entry': ((3.6, 1.45, -.75), (.55, .72, .12), 42), 'entryb': ((3.3, 1.45, -2.3), (.55, .72, -.65), 42), 'entrys': ((3.4, 1.0, .05), (.5, .75, -.05), 44), 'boot': ((.25, 1.42, -3.05), (.0, .68, -1.55), 38), 'bootin': ((-.30, 1.15, -2.05), (.35, .52, -1.45), 70), 'roofin': ((-.05, .98, -.62), (.06, 1.30, .22), 88), 'roofback': ((.0, .98, .05), (.10, 1.30, -.85), 88), 'nightf': ((2.6, 1.25, 5.6), (.15, .55, .6), 40), 'nightr': ((2.4, 1.30, -5.2), (.1, .65, -.6), 38), 'beam': ((1.6, 2.3, -4.6), (0, .3, 6), 62), 'cockn': ((.37, 1.17, -.30), (.12, .88, .8), 80), 'bay': ((.55, 1.95, 2.75), (.0, .66, 1.45), 44), 'archin': ((2.1, .60, -.3), (.88, .46, -1.0), 24), 'wiper': ((.30, 1.45, -3.0), (-.12, 1.13, -1.85), 26), 'corner': ((1.6, .70, 3.1), (.66, .48, 1.95), 32), 'mirrorin': ((2.0, 1.30, 1.55), (.86, .97, .62), 26), 'arch': ((2.9, .95, -.2), (.85, .62, -1.35), 32), 'q': ((3.9, 1.05, 3.6), (.2, .62, .1), 40), 'card': ((-.10, 1.02, .02), (.80, .66, .28), 62), 'driver': ((-.52, 1.16, .42), (.34, .74, -.16), 68), 'backseat': ((.0, 1.17, -.16), (.05, .74, -1.05), 88), 'steer': ((.33, 1.10, -.20), (.33, .84, .50), 66), 'screenr': ((1.5, 1.55, -3.0), (.35, 1.18, -1.8), 30), 'flank': ((3.4, 1.2, 1.9), (.8, .70, .0), 38), 'low': ((-1.3, .32, -3.5), (-.1, .36, -1.9), 40), 'cock': ((.37, 1.17, -.30), (.12, .88, .8), 80), 'dash': ((-.10, 1.25, -.62), (.12, .80, .75), 66), 'seats': ((-2.0, 1.45, 1.0), (.1, .75, -.35), 42), 'top': ((1.9, 3.4, 3.3), (0, .8, .2), 38), 'open': ((3.9, 1.7, 3.2), (.35, .70, -.05), 40), 'side': ((-7.6, 1.45, .05), (0, .70, .02), 33), 'front': ((3.6, 1.35, 5.1), (.05, .62, .25), 36), 'rear': ((3.5, 1.65, -4.9), (0, .66, -.25), 38), 'lamp': ((1.35, .92, 3.05), (.56, .66, 1.9), 28), 'tail': ((1.45, 1.10, -3.15), (.60, .86, -1.9), 28), 'wheel': ((2.6, .55, 1.9), (.8, .40, 1.25), 30), 'door': ((2.7, 1.35, .9), (.8, .85, -.1), 40), 'nose': ((0, .8, 6.2), (0, .6, 0), 30), 'stern': ((0, .9, -6.4), (0, .7, 0), 30)}
INSIDE = dict(bootin=.8, boot=.4, roofin=1.4, roofback=1.4, card=1.7, cock=1.0, dash=1.3, driver=1.5, backseat=1.9, steer=1.0)
def shoot(sc, views, samples=96, w=1600, h=860):
    c = sc.objects.get('camera') 
    if not c: c = bpy.data.objects.new('camera', bpy.data.cameras.new('camera')); sc.collection.objects.link(c)
    sc.camera = c; out = []
    for v in views:
        ex = sc.view_settings.exposure if v == views[0] else ex; sc.view_settings.exposure = ex + INSIDE.get(v, 0)
        e, t, fov = VIEWS[v]; e = Vector((e[0], e[2], e[1])); t = Vector((t[0], t[2], t[1])); c.location = e; c.rotation_euler = (t - e).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(fov); c.data.clip_start = .02; sc.cycles.samples = samples; sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 92; p = os.path.join(HERE, 'look', v + '.jpg'); sc.render.filepath = p; bpy.ops.render.render(write_still=True, scene=sc.name); out.append(p)
    return out
