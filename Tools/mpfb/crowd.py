# 신오쿠보 시위 장면의 군중. mk.P에 더해 ex.py로 내보낸다 (MK_EXTRA=crowd.py)
import random
R=random.Random(13)
POOL=[('head/head-round',.2),('head/head-oval',.2),('head/head-rectangular',.18),('nose/nose-scale-horiz-incr',.18),('eyes/*-eye-bag-incr',.2),('chin/chin-width-decr',.15),('nose/nose-hump-incr',.15),('mouth/mouth-upperlip-height-decr',.15),('eyes/*-eye-epicanthus-in',.15),('head/head-square',.15),('nose/nose-scale-vert-incr',.15)]
def face(): return {k:round(v*R.uniform(.4,1),2) for k,v in R.sample(POOL,3)}
C=dict(navy=(.08,.1,.18),black=(.06,.06,.065),grey=(.38,.39,.4),white=(.86,.86,.84),beige=(.62,.55,.43),olive=(.3,.32,.2),khaki=(.5,.45,.32),brown=(.28,.19,.13),wine=(.38,.09,.11),sky=(.45,.6,.75),green=(.18,.33,.25),mustard=(.66,.5,.16),charcoal=(.17,.17,.18),denim=(.16,.24,.38),cream=(.8,.76,.66))
def man(age,w,h,suit,hair,shirt,pants,grey=False,brow='eyebrow012',**k):
    sk='old_asian_male' if age>.8 else 'middleage_asian_male' if age>.55 else 'young_asian_male'
    d=dict(gender=1.0,age=age,muscle=R.uniform(.4,.6),weight=w,height=h,race=(R.uniform(.78,.92),0,0),skin=sk,hair=hair,brow=brow,suit=suit,shirt=C[shirt] if shirt else None,pants=C[pants] if pants else None,tint=(1,1,1),tone=(R.uniform(.74,.84),R.uniform(.58,.66),R.uniform(.46,.54)),t=face(),grey=grey);d.update(k);d['race']=(d['race'][0],1-d['race'][0],0);return d
def woman(age,w,h,suit,hair,shirt,pants,**k):
    sk='old_asian_female' if age>.8 else 'middleage_asian_female' if age>.55 else 'young_asian_female'
    d=dict(gender=0.0,age=age,muscle=R.uniform(.35,.5),weight=w,height=h,race=(R.uniform(.8,.92),0,0),skin=sk,hair=hair,brow=R.choice(['eyebrow001','eyebrow003','eyebrow006']),suit=suit,shirt=C[shirt] if shirt else None,pants=C[pants] if pants else None,tint=(1,1,1),tone=(R.uniform(.8,.86),R.uniform(.64,.7),R.uniform(.53,.58)),t=face(),shoes='shoes05');d.update(k);d['race']=(d['race'][0],1-d['race'][0],0);return d
CROWD={
 # 행진하는 쪽: 중장년 남성이 많다
 'm_ueno':man(.72,.62,.52,'male_casualsuit05','short04','olive','khaki'),
 'm_ishii':man(.82,.48,.44,'male_casualsuit01','short02',None,'charcoal',grey=True),
 'm_okada':man(.6,.7,.58,'male_casualsuit02','short01','white','black'),
 'm_kudo':man(.66,.42,.5,'male_casualsuit06','short03','white','beige'),
 'm_fujii':man(.52,.55,.62,'male_casualsuit04','short04','white','denim'),
 'm_sato':man(.88,.5,.42,'male_casualsuit05','short02','charcoal','grey',grey=True,hat='fedora01'),
 'm_noda':man(.58,.75,.5,'male_casualsuit04','short01','white','navy'),
 'm_hara':man(.45,.5,.66,'male_casualsuit02','short03','sky','khaki'),
 'm_kimura':woman(.66,.55,.45,'female_casualsuit01','bob01','beige','black'),
 'm_mori':woman(.78,.6,.4,'female_elegantsuit01','bob02',None,None,tint=(.55,.5,.48)),
 # 맞불 시위: 젊은 층과 여성이 섞인다
 'c_aoki':man(.32,.42,.6,'male_casualsuit06','short03','white','black'),
 'c_saito':man(.38,.5,.55,'male_casualsuit04','short01','white','denim'),
 'c_kato':man(.5,.6,.5,'male_casualsuit02','short04','cream','khaki'),
 'c_inoue':woman(.34,.42,.5,'female_casualsuit02','ponytail01','sky','denim'),
 'c_yoshida':woman(.42,.5,.46,'female_casualsuit01','long01','wine','black',hair_brown=True),
 'c_shimizu':woman(.3,.4,.52,'female_casualsuit01','braid01','cream','denim'),
 'c_ota':man(.44,.68,.6,'male_casualsuit03','short02',None,'charcoal'),
 # 경찰: 감색 제복에 넥타이
 'p_takagi':man(.5,.58,.6,'male_elegantsuit01','short01',None,None,tie=(.08,.1,.18),tint=(.36,.42,.62)),
 'p_yamada':man(.42,.6,.56,'male_elegantsuit01','short04',None,None,tie=(.08,.1,.18),tint=(.36,.42,.62)),
 'p_ono':man(.62,.65,.5,'male_elegantsuit01','short02',None,None,tie=(.08,.1,.18),tint=(.36,.42,.62)),
 'p_endo':man(.36,.52,.64,'male_elegantsuit01','short03',None,None,tie=(.08,.1,.18),tint=(.36,.42,.62)),
}
for k,v in CROWD.items():
    if v.get('hair_brown'): pass
mk.P.update(CROWD)
