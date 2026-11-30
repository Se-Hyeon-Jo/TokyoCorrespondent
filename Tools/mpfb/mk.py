import bpy,os,sys,math,importlib
M='bl_ext.user_default.mpfb'
HS=importlib.import_module(M+'.services.humanservice').HumanService
TS=importlib.import_module(M+'.services.targetservice').TargetService
SRC=os.path.join(os.path.dirname(importlib.import_module(M).__file__),'data','targets')
U=os.path.expanduser('~/Library/Application Support/Blender/4.5/extensions/.user/user_default/mpfb/data')
OUT=os.path.dirname(os.path.abspath(__file__))
# 얼굴 조정: 양쪽 공통은 '*', 값 0~1
# 변형은 0.25를 넘기지 않는다. 크게 겹치면 얼굴이 무너진다
P={
 'kawaguchi':dict(age=.68,muscle=.5,weight=.46,height=.5,race=(.8,.2,0),skin='middleage_asian_male',hair='short04',brow='eyebrow012',tie=(.12,.14,.22),suit='male_elegantsuit01',tint=(.62,.64,.72),tone=(.80,.62,.50),
   t={'eyes/*-eye-bag-incr':.2,'head/head-rectangular':.15,'mouth/mouth-upperlip-height-decr':.15}),
 'morita':dict(age=.52,muscle=.5,weight=.62,height=.44,race=(.85,.15,0),skin='young_asian_male',hair='short01',brow='eyebrow009',tie=(.62,.2,.16),suit='male_elegantsuit01',tint=(1.25,1.05,.8),tone=(.84,.66,.54),
   t={'head/head-round':.25,'nose/nose-scale-horiz-incr':.2,'eyes/*-eye-epicanthus-in':.15}),
 'tanabe':dict(age=.86,muscle=.42,weight=.44,height=.46,race=(.75,.25,0),skin='old_asian_male',hair='short04',brow='eyebrow008',tie=(.2,.32,.24),suit='male_elegantsuit01',tint=(1.5,1.42,1.3),tone=(.78,.62,.52),grey=True,
   t={'head/head-oval':.2,'eyes/*-eye-bag-incr':.2,'nose/nose-scale-vert-incr':.15}),
 'sasaki':dict(age=.58,muscle=.55,weight=.36,height=.56,race=(.7,.3,0),skin='middleage_asian_male',hair='short04',brow='eyebrow012',tie=(.45,.36,.16),hat='fedora01',suit='male_elegantsuit01',tint=(1.0,.92,.78),tone=(.74,.56,.44),
   t={'head/head-oval':.2,'chin/chin-width-decr':.15,'nose/nose-hump-incr':.2}),
}
TEX=OUT+'/tex';os.makedirs(TEX,exist_ok=True)
def retex(o,tag,fn):
    import numpy as np
    for m in o.data.materials:
        for nd in (m.node_tree.nodes if m and m.use_nodes else []):
            if nd.type=='TEX_IMAGE' and nd.image and 'normal' not in nd.image.name.lower() and '_ao' not in nd.image.name.lower():   # 그림자 그림은 두고 색 그림만
                im=nd.image;w,h=im.size;a=np.empty(w*h*4,dtype=np.float32);im.pixels.foreach_get(a);a=a.reshape(-1,4);a[:,:3]=np.clip(fn(a[:,:3],w,h) if fn.__code__.co_argcount==3 else fn(a[:,:3]),0,1)
                n=bpy.data.images.new(tag,w,h,alpha=True);n.pixels.foreach_set(a.ravel());n.filepath_raw=f'{TEX}/{tag}.png';n.file_format='PNG';n.save();nd.image=n
                print('TEX',tag,w,h)
def recolor(a,w,h,p):
    """옷 그림의 위쪽(상의)과 아래쪽(바지)을 나눠, 바탕과 다른 무늬는 지우고 새 색을 입힌다. Blender 그림은 아래 줄부터 저장된다"""
    import numpy as np
    a=a.reshape(h,w,3).copy();L=lambda x:x@np.array([.3,.59,.11],dtype=np.float32)
    bg=np.median(np.concatenate([a[:8,:8].reshape(-1,3),a[-8:,-8:].reshape(-1,3)]),0)
    # 빈 바탕은 완전히 고른 색이다. 옷감은 결이 있어 조금씩 다르다
    d=(np.abs(a-bg).sum(2)>.012).astype(np.float32);k=9;c=np.pad(d,k).cumsum(0).cumsum(1);box=(c[2*k:,2*k:]-c[:-2*k,2*k:]-c[2*k:,:-2*k]+c[:-2*k,:-2*k])/(2*k)**2
    used=(box[:h,:w]>.25)|(np.abs(a-bg).sum(2)>.06)
    # 옷 그림에서 바지가 놓인 칸 (위에서부터 잰 x0, y0, x1, y1). 나머지는 상의다
    PANTS={'male_casualsuit01':[(.33,0,.67,1)],'male_casualsuit02':[(0,.44,.75,1)],'male_casualsuit03':[(0,0,.645,.61)],'male_casualsuit04':[(0,.44,.72,1)],
           'male_casualsuit05':[(0,.58,.64,1)],'male_casualsuit06':[(0,.42,.77,1)],'female_casualsuit01':[(0,.42,.72,1)],'female_casualsuit02':[(0,.5,.72,1)],'female_sportsuit01':[(0,.42,.72,1)]}
    TEE={'male_casualsuit02','male_casualsuit04','male_casualsuit06','female_casualsuit01','female_casualsuit02','female_sportsuit01'}   # 로고를 지울 티셔츠
    yy,xx=np.mgrid[0:h,0:w];X=xx/w;Y=1-yy/h;pants=np.zeros((h,w),bool)
    for x0,y0,x1,y1 in PANTS.get(p['suit'],[]): pants|=(X>=x0)&(X<x1)&(Y>=y0)&(Y<y1)
    for key,mask in (('shirt',used&~pants),('pants',used&pants)):
        if p.get(key) is None or not mask.any(): continue
        base=np.median(a[mask],0)
        if key=='shirt' and p['suit'] in TEE:   # 로고·테두리처럼 바탕색과 다른 곳을 바탕색으로 덮는다
            off=mask&(np.abs(a-base).sum(2)>.1);a[off]=base*(1+(np.random.rand(off.sum(),1)-.5)*.04)
        lum=L(a)/max(L(base[None])[0],.02);new=np.array(p[key])[None,None,:]*np.clip(lum,0,1.6)[...,None];a[mask]=new[mask]
    return a.reshape(-1,3)
def build(n,x0):
    p=P[n];d=TS.get_default_macro_info_dict()
    d.update(gender=p.get('gender',1.0),age=p['age'],muscle=p['muscle'],weight=p['weight'],height=p['height'],proportions=.55)
    r=p.get('race',(1,0,0));d['race']=dict(asian=r[0],caucasian=r[1],african=r[2])
    h=HS.create_human(macro_detail_dict=d)
    for k,v in p['t'].items():
        for s in (['l','r'] if '*' in k else ['']):
            f=os.path.join(SRC,k.replace('*',s)+'.target.gz')
            if os.path.exists(f): TS.load_target(h,f,weight=v)
            else: print('NO TARGET',k,s)
    rig=HS.add_builtin_rig(h,'game_engine')
    HS.set_character_skin(f"{U}/skins/{p['skin']}/{p['skin']}.mhmat",h,skin_type='GAMEENGINE',material_instances=False)
    def add(kind,name,f=None,t='Clothes'):
        q=f"{U}/{kind}/{name}/{f or name}.mhclo"
        if not os.path.exists(q):
            c=[z for z in os.listdir(f"{U}/{kind}/{name}") if z.endswith('.mhclo')];q=f"{U}/{kind}/{name}/{c[0]}"
        return HS.add_mhclo_asset(q,h,asset_type=t,subdiv_levels=0,material_type='GAMEENGINE')
    add('eyes','high-poly',t='Eyes');add('eyebrows',p['brow'],t='Eyebrows');add('eyelashes','eyelashes01',t='Eyelashes');add('teeth','teeth_base',t='Teeth');add('tongue','tongue01',t='Tongue')
    import numpy as np
    ha=add('hair',p['hair'],t='Hair');su=add('clothes',p['suit']);add('clothes',p.get('shoes','shoes02'))
    L=lambda a:(a@np.array([.3,.59,.11],dtype=np.float32))[:,None]
    g=p.get('grey');hc=np.array([.13,.085,.055]) if p.get('hair_brown') else np.array([.05,.046,.044]);hx=(lambda a:L(a)*np.array([.95,.95,.93])*1.25+.16) if g else (lambda a:(L(a)/max(L(a).mean(),.01))*hc)
    retex(ha,n+'_hair',hx)
    
    def suit(a):
        sat=(a.max(1)-a.min(1))/np.maximum(a.max(1),.02);tie=((sat>.22)&(a[:,2]>a[:,0]*1.12))[:,None]
        return np.where(tie,L(a)*2.2*np.array(p['tie'])+.02,np.where(L(a)>.55,a,a*np.array(p['tint'])*1.1))
    if 'tie' in p: retex(su,n+'_suit',suit)
    elif 'shirt' in p: retex(su,n+'_suit',lambda a,w,h:recolor(a,w,h,p))   # 로고를 지우고 위아래 색을 새로 입힌다
    else: retex(su,n+'_suit',lambda a:np.clip(a*np.array(p['tint']),0,1))
    if p.get('hat'):
        hat=add('clothes',p['hat']);retex(hat,n+'_hat',lambda a:L(a)*np.array([.5,.45,.4]))
    def tone(a):
        m=a[a.max(1)>.15].mean(0);g=L(a)
        return (a*.8+g*.2*np.array([1.08,1,.94]))*(np.array(p['tone'])/np.maximum((m*.8+L(m[None])[0]*.2*np.array([1.08,1,.94])),.05))
    retex(h,n+'_skin',tone)
    rig.location.x=x0
    return h,rig
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    import addon_utils;addon_utils.enable(M)
    names=list(P)
    hs=[build(n,i*1.2) for i,n in enumerate(names)]
    sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=48;sc.cycles.use_denoising=True;sc.render.resolution_x=1600;sc.render.resolution_y=800
    sc.view_settings.view_transform='AgX'
    w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.25,.27,.3,1);w.node_tree.nodes['Background'].inputs[1].default_value=.7
    def light(loc,rot,e,s):
        l=bpy.data.lights.new('l','AREA');l.energy=e;l.size=s;o=bpy.data.objects.new('l',l);o.location=loc;o.rotation_euler=rot;sc.collection.objects.link(o)
    light((-1,-3,3),(math.radians(50),0,math.radians(-20)),180,2);light((5,-2.5,2.5),(math.radians(55),0,math.radians(45)),80,2)
    c=bpy.data.cameras.new('c');co=bpy.data.objects.new('c',c);sc.collection.objects.link(co);sc.camera=co
    hz=[(r.matrix_world@r.pose.bones['head'].head).z if 'head' in r.pose.bones else 1.55 for _,r in hs]
    print('BONES',[b.name for b in hs[0][1].pose.bones][:70]);print('HEADZ',hz)
    for i,n in enumerate(names):
        c.lens=85;co.location=(i*1.2+.14,-1.0,hz[i]+.1);co.rotation_euler=(math.radians(90),0,math.radians(8));sc.render.resolution_x=700;sc.render.resolution_y=800
        sc.render.filepath=f'{OUT}/face_{n}.png';bpy.ops.render.render(write_still=True)
    c.lens=40;co.location=(1.8,-5.2,1.0);co.rotation_euler=(math.radians(90),0,0);sc.render.resolution_x=1400;sc.render.resolution_y=800;sc.render.filepath=f'{OUT}/full.png';bpy.ops.render.render(write_still=True)
    bpy.ops.wm.save_as_mainfile(filepath=f'{OUT}/cast.blend')
