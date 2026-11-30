import bpy,os,sys,json,shutil,bmesh
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import addon_utils
bpy.ops.wm.read_factory_settings(use_empty=True);addon_utils.enable('bl_ext.user_default.mpfb')
import mk
import numpy as np
from mathutils import Vector
def mouth(o):
    # 입안: 입술 꼭짓점을 빼면 몸에서 떨어져 나오는 작은 덩어리. 입술 쪽 두 줄까지 점점 어둡게
    m=o.data;gi={g.name:g.index for g in o.vertex_groups}
    G=lambda n:{v.index for v in m.vertices if any(g.group==gi[n] for g in v.groups)}
    body,lips=G('body'),G('lips');F=[p for p in m.polygons if all(i in body for i in p.vertices)];adj={}
    for p in F:
        for i in p.vertices: adj.setdefault(i,set()).update(p.vertices)
    best=None;left=set(adj)-lips
    while left:
        st=[left.pop()];c=set(st)
        while st:
            for k in adj[st.pop()]&left: left.discard(k);c.add(k);st.append(k)
        if best is None or len(c)<len(best): best=c
    assert 100<len(best)<1000,len(best)
    d={i:0 for i in best};fr=best
    for r in (1,2,3):
        fr={k for i in fr for k in adj[i]}-set(d);d.update({k:r for k in fr})
    uv=m.uv_layers.active.data;f=[.05,.5,.85,1.]
    return [[(uv[l].uv.x,uv[l].uv.y,f[d[m.loops[l].vertex_index]]) for l in p.loop_indices] for p in F if all(i in d for i in p.vertices)]
def darken(path,polys):
    im=bpy.data.images.load(path,check_existing=False);W,H=im.size;a=np.empty(W*H*4,dtype=np.float32);im.pixels.foreach_get(a);a=a.reshape(H,W,4);k=np.ones((H,W),dtype=np.float32)
    for q in polys:
        for j in range(1,len(q)-1):
            P=np.array([q[0],q[j],q[j+1]]);x,y=P[:,0]*W,P[:,1]*H
            x0,x1,y0,y1=int(x.min())-1,int(x.max())+2,int(y.min())-1,int(y.max())+2;X,Y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5)
            den=(y[1]-y[2])*(x[0]-x[2])+(x[2]-x[1])*(y[0]-y[2])
            if abs(den)<1e-9: continue
            A=((y[1]-y[2])*(X-x[2])+(x[2]-x[1])*(Y-y[2]))/den;B=((y[2]-y[0])*(X-x[2])+(x[0]-x[2])*(Y-y[2]))/den;C=1-A-B
            e=-.06;In=(A>e)&(B>e)&(C>e);v=np.clip(A*P[0,2]+B*P[1,2]+C*P[2,2],.05,1)
            for yy,xx in zip(*np.nonzero(In)):
                Yi,Xi=y0+yy,x0+xx
                if 0<=Yi<H and 0<=Xi<W: k[Yi,Xi]=min(k[Yi,Xi],v[yy,xx])
    a[...,:3]*=k[...,None];im.pixels.foreach_set(a.ravel());im.filepath_raw=path;im.file_format='PNG';im.save();print('MOUTH',path,len(polys),int((k<1).sum()))
D=os.environ.get('MK_OUT',os.path.expanduser('~/Desktop/TokyoCorrespondent/Assets/Characters'))
if os.environ.get('MK_EXTRA'): exec(open(os.environ['MK_EXTRA']).read())   # 군중 인물 정의를 mk.P에 더한다
for n in (os.environ['MK_NAMES'].split(',') if os.environ.get('MK_NAMES') else ('kawaguchi','morita','tanabe','sasaki')):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    h,rig=mk.build(n,0)
    mk.TS.bake_targets(h)
    if h.data.shape_keys: h.shape_key_clear()
    base=[v.co.copy() for v in h.data.vertices]
    UN=os.path.join(mk.SRC,'expression','units','asian')
    for f in sorted(os.listdir(UN)):
        if f.endswith('.target.gz'): mk.TS.load_target(h,os.path.join(UN,f),weight=0.0,name=f[:-10])
    keys={k.name:[k.data[i].co-base[i] for i in range(len(base))] for k in h.data.shape_keys.key_blocks if k.name!='Basis'}
    from mathutils.kdtree import KDTree
    kd=KDTree(len(base))
    for i,c in enumerate(base): kd.insert(c,i)
    kd.balance()
    shutil.rmtree(f'{D}/{n}',ignore_errors=True);os.makedirs(f'{D}/{n}',exist_ok=True)
    for o in [o for o in bpy.data.objects if 'tongue' in o.name]: bpy.data.objects.remove(o)
    objs=[o for o in bpy.data.objects if o.type=='MESH'];info=[]
    for o in objs:
        bpy.context.view_layer.objects.active=o
        mo=mouth(o) if o==h else None
        if o!=h and o.data.shape_keys: o.shape_key_clear()
        if 'teeth' in o.name or 'tongue' in o.name:
            # 윗니는 그대로 두고 아랫니와 혀만 턱을 따라 내린다
            for v in o.data.vertices: v.co.y+=.005;v.co.x*=.93   # 입술 밖으로 비치지 않게 안쪽으로
            zs=sorted(v.co.z for v in o.data.vertices);mid=zs[len(zs)//2];yf=min(v.co.y for v in o.data.vertices)
            chin=kd.find_n((0,yf-.01,zs[0]-.03),12);dv=sum((keys['mouth-open'][i] for _,i,_ in chin),keys['mouth-open'][0]*0)/12
            o.shape_key_add(name='Basis');sk=o.shape_key_add(name='mouth-open')
            for j,v in enumerate(o.data.vertices):
                if 'tongue' in o.name or v.co.z<mid: sk.data[j].co=(v.co.x,v.co.y+.004,v.co.z+dv.z*.55)
        if any(s in o.name for s in ('eyebrow','eyelash')):
            near=[kd.find_n(v.co,4) for v in o.data.vertices]
            if not o.data.shape_keys: o.shape_key_add(name='Basis')
            for kn,ds in keys.items():
                mv=[sum((ds[i]*(1/(d+1e-5)) for _,i,d in nn),ds[0]*0)/sum(1/(d+1e-5) for _,i,d in nn) for nn in near]
                if max(m.length for m in mv)<.0004: continue
                sk=o.shape_key_add(name=kn)
                for j,m in enumerate(mv): sk.data[j].co=o.data.vertices[j].co+m
        # 보이지 않는 꼭짓점(도우미, 옷 속)을 지운다
        keep=set(range(len(o.data.vertices)))
        for m in list(o.modifiers):
            if m.type=='MASK':
                gi=o.vertex_groups[m.vertex_group].index if m.vertex_group in o.vertex_groups else None
                if gi is not None:
                    ins={v.index for v in o.data.vertices if any(g.group==gi and g.weight>0 for g in v.groups)}
                    keep&= (set(range(len(o.data.vertices)))-ins) if m.invert_vertex_group else ins
                o.modifiers.remove(m)
            elif m.type=='SUBSURF': o.modifiers.remove(m)
        bm=bmesh.new();bm.from_mesh(o.data);bm.verts.ensure_lookup_table();bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.index not in keep],context='VERTS');bm.to_mesh(o.data);bm.free()
        for p in o.data.polygons: p.use_smooth=True
        bones={b.name for b in rig.data.bones}
        for g in list(o.vertex_groups):
            if g.name not in bones: o.vertex_groups.remove(g)
        tex=None
        for m in o.data.materials:
            for nd in (m.node_tree.nodes if m and m.use_nodes else []):
                if nd.type=='TEX_IMAGE' and nd.image and 'normal' not in nd.image.name.lower() and not tex: tex=bpy.path.abspath(nd.image.filepath_raw or nd.image.filepath)
        if o.name.endswith('high-poly'): eyes=o
        kind=o.name.split('.')[-1] if '.' in o.name else 'body'
        o.name='body' if o==h else kind;nm=o.name
        dst=f'{nm}.png'
        if tex and os.path.exists(tex):
            shutil.copyfile(tex,f'{D}/{n}/{dst}')
            if mo: darken(f'{D}/{n}/{dst}',mo)
        o.data.materials.clear();o.data.materials.append(bpy.data.materials.new(nm))
        info.append((nm,len(o.data.vertices),bool(tex)))
    # 모자를 눈썹까지 눌러쓴다: 앞을 더 많이 내리고, 모자 안의 머리카락과 정수리는 안으로 좁힌다
    hat=[o for o in objs if 'fedora' in o.name]
    if hat:
        o=hat[0];M=o.matrix_world;pts=[M@v.co for v in o.data.vertices];zb=sorted(p.z for p in pts)[len(pts)//10]
        ys=[p.y for p in pts];yf,yb=min(ys),max(ys);yc=(yf+yb)/2
        down=lambda y:mk.P[n].get('hatdown',(.03,.012))[0]*(yb-y)/(yb-yf)+mk.P[n].get('hatdown',(.03,.012))[1]*(y-yf)/(yb-yf)
        for v,p in zip(o.data.vertices,pts):
            p.x*=1.045;p.y=yc+(p.y-yc)*1.03;p.z-=down(p.y);v.co=M.inverted()@p
        for q,st,am in [(x,.004,.13) for x in objs if 'short' in x.name]+[(x,.004,.15) for x in objs if x.name=='body']:
            W=q.matrix_world;I=W.inverted().to_3x3();ks=q.data.shape_keys.key_blocks if q.data.shape_keys else []
            for v in q.data.vertices:
                p=W@v.co;pl=zb-down(p.y);s=min(max((p.z-pl-st)/.02,0),1)
                if s<=0 or p.z<1.5: continue
                s=s*s*(3-2*s);z1=pl+st;e=I@Vector((-p.x*am*s,(yc-p.y)*am*s,-(p.z-z1)*.42*s))
                for k in ks: k.data[v.index].co=k.data[v.index].co+e
                v.co=v.co+e
    # 눈알을 좌우로 나눠 따로 돌릴 수 있게 한다
    er=eyes.copy();er.data=eyes.data.copy();bpy.context.collection.objects.link(er);er.name='eye_r';eyes.name='eye_l'
    for o,s in ((eyes,1),(er,-1)):
        bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.x*s<0],context='VERTS');bm.to_mesh(o.data);bm.free()
    if os.path.exists(f'{D}/{n}/high-poly.png'): shutil.move(f'{D}/{n}/high-poly.png',f'{D}/{n}/eye.png')
    objs.append(er)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs+[rig]: o.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=f'{D}/{n}/{n}.fbx',use_selection=True,use_mesh_modifiers=False,add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE',path_mode='STRIP',axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL')
    print('EXPORT',n,info,{o.name:len(o.data.shape_keys.key_blocks)-1 for o in objs if o.data.shape_keys})
