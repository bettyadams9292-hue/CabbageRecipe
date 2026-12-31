import bpy,sys,struct,numpy as np,math
import os
D=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/HardGraft/Resources/Greens/')
def read(name):
    b=open(D+name+'.bytes','rb').read(); o=4; two=b[:4]==b'GRN2'
    def st():
        nonlocal o; n=b[o]; s=b[o+1:o+1+n].decode(); o+=1+n; return s
    lv,bk=st(),st(); t=struct.unpack_from('<fff',b,o); o+=12; n=b[o]; o+=1; M=[]
    for _ in range(n):
        nv,nb,nl=struct.unpack_from('<iii',b,o); o+=12
        if two: q=np.frombuffer(b,CORNER,nv,o); o+=nv*28; v=q['p']; nn=q['n'][:,:3]/127.; u=q['u'].astype(np.float32); c=q['c'][:,0]/255.
        else: v=np.frombuffer(b,'<f4',nv*3,o).reshape(-1,3); o+=nv*12; nn=np.frombuffer(b,'i1',nv*4,o).reshape(-1,4)[:,:3]/127.; o+=nv*4; u=np.frombuffer(b,'<f4',nv*2,o).reshape(-1,2); o+=nv*8; c=np.frombuffer(b,'u1',nv*4,o).reshape(-1,4)[:,0]/255.; o+=nv*4
        fb=np.frombuffer(b,'<u2',nb,o).reshape(-1,3); o+=nb*2; fl=np.frombuffer(b,'<u2',nl,o).reshape(-1,3); o+=nl*2; M.append((v,nn,u,c,fb,fl))
    return lv,bk,M
mats={}
CORNER=np.dtype([('p','<f4',3),('n','i1',4),('t','i1',4),('c','u1',4),('u','<f2',2)])
def mat(kind,name,flat=False):
    k=(kind,name,flat)
    if k in mats: return mats[k]
    m=bpy.data.materials.new(kind+name); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); out=nt.nodes.new('ShaderNodeOutputMaterial'); im=nt.nodes.new('ShaderNodeTexImage'); im.image=bpy.data.images.load(D+(f'sprays/{name}/far.png' if kind=='leaf' and os.path.exists(D+f'sprays/{name}/far.png') else f'leaf.{name}.png' if kind=='leaf' else f'bark.{name}.jpg')); at=nt.nodes.new('ShaderNodeVertexColor'); at.layer_name='c'; mul=nt.nodes.new('ShaderNodeMixRGB'); mul.blend_type='MULTIPLY'; mul.inputs[0].default_value=1; nt.links.new(im.outputs[0],mul.inputs[1]); nt.links.new(at.outputs[0],mul.inputs[2])
    if flat: sh=nt.nodes.new('ShaderNodeEmission'); nt.links.new(mul.outputs[0],sh.inputs[0]); s=sh.outputs[0]
    else:
        sh=nt.nodes.new('ShaderNodeBsdfDiffuse'); nt.links.new(mul.outputs[0],sh.inputs[0]); s=sh.outputs[0]
        if kind=='leaf': tr=nt.nodes.new('ShaderNodeBsdfTranslucent'); nt.links.new(mul.outputs[0],tr.inputs[0]); mx=nt.nodes.new('ShaderNodeMixShader'); mx.inputs[0].default_value=.35; nt.links.new(s,mx.inputs[1]); nt.links.new(tr.outputs[0],mx.inputs[2]); s=mx.outputs[0]
    if kind=='leaf':
        cl=nt.nodes.new('ShaderNodeMath'); cl.operation='GREATER_THAN'; cl.inputs[1].default_value=.42; nt.links.new(im.outputs[1],cl.inputs[0]); tp=nt.nodes.new('ShaderNodeBsdfTransparent'); mx=nt.nodes.new('ShaderNodeMixShader'); nt.links.new(cl.outputs[0],mx.inputs[0]); nt.links.new(tp.outputs[0],mx.inputs[1]); nt.links.new(s,mx.inputs[2]); s=mx.outputs[0]
    nt.links.new(s,out.inputs[0]); mats[k]=m; return m
def add(name,lod,at=(0,0),flat=False,turn=0):
    lv,bk,M=read(name); v,n,u,c,fb,fl=M[lod]; me=bpy.data.meshes.new(name); f=np.vstack([fb,fl])[:,[0,2,1]]; vv=v[:,[0,2,1]]; me.from_pydata(vv.tolist(),[],f.tolist()); uv=me.uv_layers.new(name='UVMap'); li=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',li); uv.data.foreach_set('uv',u[li].astype('f4').ravel()); col=me.color_attributes.new('c','FLOAT_COLOR','POINT'); col.data.foreach_set('color',np.stack([c,c,c,c*0+1],1).astype('f4').ravel())
    me.materials.append(mat('bark',bk,flat)); me.materials.append(mat('leaf',lv,flat)); mi=np.r_[np.zeros(len(fb),int),np.ones(len(fl),int)]; me.polygons.foreach_set('material_index',mi); me.polygons.foreach_set('use_smooth',np.ones(len(mi),bool)); me.normals_split_custom_set_from_vertices(n[:,[0,2,1]].tolist())
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); o.location=(at[0],at[1],0); o.rotation_euler[2]=turn; return o,v
def start(w,h,samples=12,film=False):
    bpy.ops.wm.read_factory_settings(use_empty=True); mats.clear(); s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.samples=samples; s.cycles.use_denoising=False; s.cycles.transparent_max_bounces=40; s.render.resolution_x=w; s.render.resolution_y=h; s.render.film_transparent=film; s.view_settings.view_transform='Standard'; s.view_settings.exposure=.9; s.cycles.max_bounces=3; return s
def sky(s):
    w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.62,.72,.85,1); w.node_tree.nodes['Background'].inputs[1].default_value=.9; l=bpy.data.lights.new('s','SUN'); l.energy=4; l.angle=.02; o=bpy.data.objects.new('s',l); o.rotation_euler=(math.radians(52),0,math.radians(35)); s.collection.objects.link(o)
def cam(s,loc,look,fov=None,ortho=None):
    from mathutils import Vector
    c=bpy.data.cameras.new('c'); o=bpy.data.objects.new('c',c); s.collection.objects.link(o); o.location=loc; o.rotation_euler=(Vector(look)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); s.camera=o; c.clip_end=2000
    if ortho: c.type='ORTHO'; c.ortho_scale=ortho
    else: c.angle=math.radians(fov)
def ground(s,col=(.10,.14,.05)):
    me=bpy.data.meshes.new('g'); me.from_pydata([(-300,-300,0),(300,-300,0),(300,300,0),(-300,300,0)],[],[(0,1,2,3)]); m=bpy.data.materials.new('g'); m.use_nodes=True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value=(*col,1); me.materials.append(m); o=bpy.data.objects.new('g',me); s.collection.objects.link(o)
