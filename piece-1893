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
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; o, mx, tr, gl, fr = N('ShaderNodeOutputMaterial'), N('ShaderNodeMixShader'), N('ShaderNodeBsdfTransparent'), N('ShaderNodeBsdfGlossy'), N('ShaderNodeFresnel'); fr.inputs[0].default_value = ior; gl.inputs['Roughness'].default_value = .0; tr.inputs[0].default_value = (*tint, 1)
    for a, b in ((fr.outputs[0], mx.inputs[0]), (tr.outputs[0], mx.inputs[1]), (gl.outputs[0], mx.inputs[2]), (mx.outputs[0], o.inputs[0])): nt.links.new(a, b)
    m.diffuse_color = (*tint, .3); return m
def lens(col):
    def f(nt, b): b.inputs['Transmission Weight'].default_value = .35; w = nt.nodes.new('ShaderNodeTexVoronoi'); w.inputs['Scale'].default_value = 170; c = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(c.outputs['Object'], w.inputs['Vector']); u = nt.nodes.new('ShaderNodeBump'); u.inputs['Strength'].default_value = .25; u.inputs['Distance'].default_value = .002; nt.links.new(w.outputs[0], u.inputs['Height']); nt.links.new(u.outputs[0], b.inputs['Normal'])
    return f
def weather(m, amount=1.0, dirt=(.120, .100, .078), low=.78, crevice=.7, streak=.16, base=.05, rough=.92, vary=.12):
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
    up = math_('POWER', ramp(sep.outputs[2], low, .10), 1.5); cloud = noise(2.6); spots = ramp(noise(95, detail=2), .50, .72); film = math_('MULTIPLY', up, math_('ADD', math_('MULTIPLY', ramp(cloud, .30, .72), .70), math_('MULTIPLY', spots, .55)))
    runs = math_('MULTIPLY', ramp(noise(1.0, (34, 34, 1.3), 4), .56, .78), streak); ao = N('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value = .035; ao.samples = 8; crev = math_('MULTIPLY', math_('SUBTRACT', 1.0, ramp(ao.outputs['AO'], .15, .80)), crevice); dust = math_('MULTIPLY', ramp(noise(7), .35, .75), base)
    f = math_('MULTIPLY', math_('ADD', math_('ADD', film, runs), math_('ADD', crev, dust)), amount, True); d = N('ShaderNodeBsdfPrincipled'); mixc = N('ShaderNodeMix'); mixc.data_type = 'RGBA'; mixc.inputs[6].default_value = (*[c * .62 for c in dirt], 1); mixc.inputs[7].default_value = (*[min(1, c * 1.5) for c in dirt], 1); L(noise(18), mixc.inputs[0]); L(mixc.outputs[2], d.inputs['Base Color']); d.inputs['Roughness'].default_value = rough; mx = N('ShaderNodeMixShader'); L(f, mx.inputs[0]); L(was, mx.inputs[1]); L(d.outputs[0], mx.inputs[2]); L(mx.outputs[0], o.inputs[0])
    b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED' and n != d]
    if b and vary: r0 = b[0].inputs['Roughness'].default_value; L(math_('ADD', r0 - vary * .4, math_('MULTIPLY', ramp(noise(5.5), .25, .75), vary)), b[0].inputs['Roughness']); c0 = b[0].inputs['Coat Roughness']; L(math_('ADD', .035, math_('MULTIPLY', ramp(noise(3.1), .3, .8), .10)), c0)
    return m
def materials(paint):
    P, W = node_mat, weather; return dict(PAINT=W(P('HG paint', paint, .42, .32, .85, spec=.5, extra=bump(2600, .06, .0004)), 1.0), PLASTIC=W(P('HG textured plastic', (.045, .045, .046), .70, spec=.35, extra=bump(900, .4, .0008)), 1.1, base=.16), GLOSS=W(P('HG gloss black', (.007, .007, .008), .16, 0, .6), .8, base=.05), RUBBER=W(P('HG seal', (.022, .022, .023), .72, spec=.3), .9, base=.14), CHROME=W(P('HG chrome', (.58, .59, .60), .16, 1), .9, base=.08), GLASS=W(clear('HG glass', (.60, .66, .64)), .55, crevice=.8, streak=.10, base=.05, vary=0), CLEAR=W(clear('HG lamp cover', (.90, .90, .87)), .7, streak=.10, base=.07, vary=0), RED=W(P('HG lens red', (.20, .004, .005), .10, 0, .8, extra=lens(0)), .8), AMBER=W(P('HG lens amber', (.48, .15, .012), .10, 0, .8, extra=lens(0)), .8), HOUSING=P('HG lamp housing', (.055, .056, .060), .34, .35), HEAD=P('HG headlamp', (.62, .66, .70), .06, .3, 1), DRL=P('HG daylight strip', (.82, .84, .86), .3, 0, 0, .25), TAIL=W(P('HG tail', (.30, .006, .007), .10, 0, .8, .05, extra=lens(0)), .8), BRAKE=W(P('HG brake', (.24, .004, .005), .10, 0, .8, extra=lens(0)), .8), TURN=W(P('HG indicator', (.42, .13, .012), .10, 0, .8, extra=lens(0)), .8), REVERSE=W(P('HG reverse', (.46, .47, .47), .12, 0, .8, extra=lens(0)), .8), CABIN=P('HG cabin', (.030, .030, .031), .82, spec=.3, extra=bump(700, .3, .0005)), SEAT=P('HG seat cloth', (.050, .050, .054), .95, spec=.2, extra=bump(1500, .6, .0008)), ALLOY=W(P('HG alloy', (.36, .36, .365), .36, .85, .3), 1.0, (.060, .046, .036), low=.9, base=.22, crevice=1.0), TYRE=W(P('HG tyre', (.030, .029, .028), .90, spec=.25, extra=bump(400, .35, .0009)), 1.0, (.115, .102, .086), low=.70, base=.16), DISC=W(P('HG brake disc', (.26, .25, .24), .42, .9), .8, (.12, .06, .03), base=.2), UNDER=W(P('HG underneath', (.014, .013, .012), .95, spec=.2), 1.0, base=.2), PLATEF=W(P('HG plate front', (.62, .62, .58), .42, 0, .3), .9, base=.08), PLATER=W(P('HG plate rear', (.62, .40, .03), .42, 0, .3), .9, base=.08), GAP=P('HG gap', (.004, .0035, .003), .98), SIGN=P('HG sign', (.8, .76, .5), .45), MIRROR=P('HG mirror', (.75, .76, .78), .02, 1), BEACON=P('HG beacon', (.01, .05, .4), .12, 0, 1), METAL=W(P('HG metal', (.28, .28, .28), .5, .9), 1.0, (.10, .065, .045), base=.2), LIVERY=W(P('HG livery', (.7, .7, .7), .4, 0, .7), 1.0))
def obj(name, v, f, n, c, cls, mats, col):
    me = bpy.data.meshes.new(name); me.from_pydata(v[:, [0, 2, 1]].tolist(), [], f[:, ::-1].tolist()); cs = sorted(set(c.tolist())); [me.materials.append(mats[cls[q]]) for q in cs]; me.polygons.foreach_set('material_index', np.searchsorted(cs, c).astype(np.int32)); me.polygons.foreach_set('use_smooth', np.ones(len(f), bool)); me.update(); me.normals_split_custom_set_from_vertices(n[:, [0, 2, 1]].tolist()); o = bpy.data.objects.new(name, me); col.objects.link(o); return o
def bring(npz, name='Hatchback'):
    sc = bpy.data.scenes.get('Hard Graft vehicles') or bpy.data.scenes.new('Hard Graft vehicles'); old = bpy.data.collections.get(name)
    if old:
        for o in list(old.objects): d = o.data; bpy.data.objects.remove(o); d and d.users == 0 and bpy.data.meshes.remove(d)
        bpy.data.collections.remove(old)
    col = bpy.data.collections.new(name); sc.collection.children.link(col); d = np.load(npz); cls = {int(a.split('=')[1]): a.split('=')[0] for a in d['names'].tolist()}; mats = materials(tuple(float(a) for a in d['paint'])); g = lambda a: (d[a + '_v'], d[a + '_f'], d[a + '_n'], d[a + '_c']); obj(name + ' body', *g('body'), cls, mats, col); obj(name + ' glass', *g('glass'), cls, mats, col); w = obj(name + ' wheel', *g('wheel'), cls, mats, col)
    for i, p in enumerate(d['wheels']):
        o = w if i == 0 else bpy.data.objects.new(name + ' wheel %d' % (i + 1), w.data); i and col.objects.link(o); o.location = (p[0], p[2], p[1]); o.rotation_euler = (0, 0, 0 if p[0] > 0 else math.pi)
    if 'ground' not in sc.objects:
        me = bpy.data.meshes.new('ground'); me.from_pydata([(-40, -40, 0), (40, -40, 0), (40, 40, 0), (-40, 40, 0)], [], [(0, 1, 2, 3)]); o = bpy.data.objects.new('ground', me); sc.collection.objects.link(o); me.materials.append(node_mat('HG tarmac', (.055, .055, .057), .85, extra=bump(120, .6, .004)))
    w_ = bpy.data.worlds.get('HG sky') or bpy.data.worlds.new('HG sky'); sc.world = w_; w_.use_nodes = True; nt = w_.node_tree; nt.nodes.clear(); o, b, e = nt.nodes.new('ShaderNodeOutputWorld'), nt.nodes.new('ShaderNodeBackground'), nt.nodes.new('ShaderNodeTexEnvironment'); f = os.path.join(bpy.utils.resource_path('LOCAL'), 'datafiles', 'studiolights', 'world', 'city.exr'); e.image = bpy.data.images.load(f, check_existing=True); nt.links.new(e.outputs[0], b.inputs[0]); nt.links.new(b.outputs[0], o.inputs[0]); b.inputs[1].default_value = 1.0
    if 'sun' not in sc.objects: l = bpy.data.lights.new('sun', 'SUN'); l.energy = 1.4; l.angle = .06; q = bpy.data.objects.new('sun', l); q.rotation_euler = (.75, .25, .9); sc.collection.objects.link(q)
    r = sc.render; r.engine = 'CYCLES'; sc.cycles.device = 'GPU'; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'AgX'; sc.view_settings.exposure = .55; bpy.context.window.scene = sc if bpy.context.window else sc; return sc
VIEWS = {'side': ((-7.6, 1.45, .05), (0, .70, .02), 33), 'front': ((3.6, 1.35, 5.1), (.05, .62, .25), 36), 'rear': ((3.5, 1.65, -4.9), (0, .66, -.25), 38), 'lamp': ((1.7, .95, 3.5), (.55, .62, 1.9), 32), 'tail': ((1.9, 1.15, -3.5), (.55, .85, -1.9), 32), 'wheel': ((2.6, .55, 1.9), (.8, .40, 1.25), 30), 'door': ((2.7, 1.35, .9), (.8, .85, -.1), 40), 'nose': ((0, .8, 6.2), (0, .6, 0), 30), 'stern': ((0, .9, -6.4), (0, .7, 0), 30)}
def shoot(sc, views, samples=96, w=1600, h=860):
    c = sc.objects.get('camera') 
    if not c: c = bpy.data.objects.new('camera', bpy.data.cameras.new('camera')); sc.collection.objects.link(c)
    sc.camera = c; out = []
    for v in views:
        e, t, fov = VIEWS[v]; e = Vector((e[0], e[2], e[1])); t = Vector((t[0], t[2], t[1])); c.location = e; c.rotation_euler = (t - e).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(fov); c.data.clip_start = .02; sc.cycles.samples = samples; sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 92; p = os.path.join(HERE, 'look', v + '.jpg'); sc.render.filepath = p; bpy.ops.render.render(write_still=True, scene=sc.name); out.append(p)
    return out
