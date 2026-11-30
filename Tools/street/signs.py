# 신오쿠보 거리의 가상 간판. 실제 가게 이름은 쓰지 않는다
import os,random
from PIL import Image,ImageDraw,ImageFont,ImageFilter
OUT=os.path.expanduser('~/Desktop/TokyoCorrespondent/Assets/Street/Tex');R=random.Random(4)
KO='/System/Library/Fonts/AppleSDGothicNeo.ttc';JP='/System/Library/Fonts/ヒラギノ角ゴシック W6.ttc';JP3='/System/Library/Fonts/ヒラギノ角ゴシック W3.ttc'
def F(p,s,i=0): return ImageFont.truetype(p,s,index=i)
def fit(d,text,font_path,w,h,idx=0):
    s=h
    while s>8:
        f=F(font_path,s,idx);b=d.textbbox((0,0),text,font=f)
        if b[2]-b[0]<=w and b[3]-b[1]<=h: return f,b
        s-=2
    return F(font_path,8,idx),d.textbbox((0,0),text,font=F(font_path,8,idx))
def wear(im,amt=.5):   # 바랜 색과 때
    px=im.load();w,h=im.size
    for _ in range(int(w*h*.002*amt)):
        x,y=R.randrange(w),R.randrange(h);c=px[x,y];k=R.uniform(.82,.95);px[x,y]=tuple(int(v*k) for v in c[:3])
    return im.filter(ImageFilter.GaussianBlur(.6))
FASCIA=[('서울식당','ソウル食堂',(178,32,32),(255,240,210)),('한식당 고향','韓国家庭料理',(24,60,40),(240,220,160)),('K-POP SHOP 별','韓流グッズ',(232,80,150),(255,255,255)),('화장품','韓国コスメ',(250,250,250),(220,60,110)),
        ('호떡','ホットク 100円',(250,190,40),(80,40,10)),('고기집','焼肉・サムギョプサル',(40,30,28),(250,200,60)),('마트','韓国食品スーパー',(30,90,170),(255,255,255)),('카페 하루','CAFE HARU',(90,70,55),(240,230,210)),
        ('부동산','不動産・賃貸',(20,90,60),(255,255,255)),('휴대폰','携帯ショップ',(255,120,20),(255,255,255)),('순두부','スンドゥブ専門店',(140,20,20),(255,230,200)),('치킨','韓国チキン',(250,210,30),(130,20,20)),
        ('노래방','カラオケ',(60,20,90),(255,220,80)),('미용실','ヘアサロン',(240,240,240),(30,30,30)),('여행사','旅行・航空券',(0,110,170),(255,255,255)),('떡볶이','トッポッキ',(220,60,40),(255,245,220))]
for i,(ko,jp,bg,fg) in enumerate(FASCIA):
    im=Image.new('RGB',(1024,256),bg);d=ImageDraw.Draw(im);d.rectangle([6,6,1017,249],outline=tuple(int(v*.7) for v in bg),width=6)
    f,b=fit(d,ko,KO,560,150,6);d.text((40-b[0],(256-(b[3]-b[1]))//2-b[1]-14),ko,font=f,fill=fg)
    f2,b2=fit(d,jp,JP,1024-40-560-60,110);d.text((1024-40-(b2[2]-b2[0])-b2[0],(256-(b2[3]-b2[1]))//2-b2[1]+30),jp,font=f2,fill=fg)
    wear(im).save(f'{OUT}/fascia_{i:02d}.png')
VERT=[('韓国料理','한식'),('焼肉','고기'),('ランチ','점심'),('コスメ','화장품'),('2F カラオケ','노래방'),('3F 美容室','미용실'),('ビル','빌딩'),('居酒屋','술집'),('マッサージ','마사지'),('歯科','치과')]
for i,(jp,ko) in enumerate(VERT):
    bg=R.choice([(250,250,245),(200,30,30),(30,40,90),(250,200,40),(20,20,20)]);fg=(255,255,255) if sum(bg)<400 else (20,20,20)
    im=Image.new('RGB',(256,1024),bg);d=ImageDraw.Draw(im);y=30
    for ch in jp:
        f,b=fit(d,ch,JP,190,120);d.text((128-(b[2]-b[0])//2-b[0],y-b[1]),ch,font=f,fill=fg);y+=132
    f,b=fit(d,ko,KO,200,90,6);d.text((128-(b[2]-b[0])//2-b[0],1024-120-b[1]),ko,font=f,fill=fg)
    wear(im).save(f'{OUT}/vert_{i:02d}.png')
# 공공 표지
im=Image.new('RGB',(1024,256),(20,70,150));d=ImageDraw.Draw(im);d.rectangle([8,8,1015,247],outline=(255,255,255),width=6)
f,b=fit(d,'大久保通り',JP,600,130);d.text((60-b[0],40-b[1]),'大久保通り',font=f,fill=(255,255,255));f,b=fit(d,'Okubo-dori Ave.',JP3,500,60);d.text((60-b[0],180-b[1]),'Okubo-dori Ave.',font=f,fill=(255,255,255));im.save(f'{OUT}/road_sign.png')
im=Image.new('RGB',(1024,256),(255,255,255));d=ImageDraw.Draw(im);d.rectangle([0,0,1023,40],fill=(40,140,60))
f,b=fit(d,'新大久保駅 →',JP,700,140);d.text((60-b[0],80-b[1]),'新大久保駅 →',font=f,fill=(20,20,20));im.save(f'{OUT}/station_sign.png')
# 아이돌 포스터처럼 보이는 추상 포스터 (실존 인물 없음)
for i in range(6):
    c1=tuple(R.randrange(60,255) for _ in range(3));c2=tuple(R.randrange(0,120) for _ in range(3))
    im=Image.new('RGB',(512,724),c1);d=ImageDraw.Draw(im)
    for k in range(R.randrange(3,6)):
        x=R.randrange(40,440);d.ellipse([x-50,260,x+50,360],fill=c2);d.rectangle([x-70,350,x+70,724],fill=c2)
    f,b=fit(d,R.choice(['NEW ALBUM','LIVE 2013','COMEBACK','FAN MEETING']),JP,440,80);d.text((36-b[0],60-b[1]),'',font=f)
    d.text((36,40),R.choice(['NEW ALBUM','LIVE 2013','COMEBACK','FAN MEETING']),font=f,fill=(255,255,255))
    wear(im,.3).save(f'{OUT}/poster_{i}.png')
# 손팻말: 양쪽 모두 글자를 읽을 수 없게 둔다(내용은 화면 설명으로 전한다)
for side,(bg,ink) in (('march',((245,245,240),(20,20,20))),('counter',((250,235,120),(30,30,30)))):
    for i in range(4):
        im=Image.new('RGB',(512,384),bg);d=ImageDraw.Draw(im);y=30;POOL='日本人国民会議通商政府主権歴史教育平和友好未来生活社会安全'
        for line in range(R.randrange(2,4)):
            s=''.join(R.choice(POOL) for _ in range(R.randrange(4,7)));f,b=fit(d,s,JP,440,95);d.text((256-(b[2]-b[0])//2-b[0],y-b[1]),s,font=f,fill=ink);y+=112
        im=im.filter(ImageFilter.GaussianBlur(4.2))   # 글씨로 보이되 읽히지 않는다. 손팻말 내용은 화면 설명으로 전한다
        wear(im,.2).save(f'{OUT}/placard_{side}_{i}.png')
# 일장기
im=Image.new('RGB',(600,400),(250,250,248));ImageDraw.Draw(im).ellipse([300-120,200-120,300+120,200+120],fill=(188,0,45));im.save(f'{OUT}/flag_jp.png')
print(len(os.listdir(OUT)),'files')
# 욱일기
import math
im=Image.new('RGB',(600,400),(250,250,248));d=ImageDraw.Draw(im);cx,cy=260,200
for k in range(16):
    a0=math.radians(k*22.5-5.6);a1=math.radians(k*22.5+5.6);r=900
    d.polygon([(cx,cy),(cx+r*math.cos(a0),cy+r*math.sin(a0)),(cx+r*math.cos(a1),cy+r*math.sin(a1))],fill=(188,0,45))
d.ellipse([cx-80,cy-80,cx+80,cy+80],fill=(188,0,45));im.save(f'{OUT}/flag_rs.png')
# 제한속도 30, 주차금지
im=Image.new('RGBA',(256,256),(0,0,0,0));d=ImageDraw.Draw(im);d.ellipse([4,4,252,252],fill=(200,20,30));d.ellipse([34,34,222,222],fill=(250,250,250))
f,b=fit(d,'30',JP,150,120);d.text((128-(b[2]-b[0])//2-b[0],128-(b[3]-b[1])//2-b[1]),'30',font=f,fill=(20,60,160));im.save(f'{OUT}/speed30.png')
im=Image.new('RGBA',(256,256),(0,0,0,0));d=ImageDraw.Draw(im);d.ellipse([4,4,252,252],fill=(200,20,30));d.ellipse([30,30,226,226],fill=(30,80,170));d.line([(60,60),(196,196)],fill=(200,20,30),width=26);im.save(f'{OUT}/noparking.png')
# 가로수 잎
im=Image.new('RGBA',(256,256),(0,0,0,0));d=ImageDraw.Draw(im)
for _ in range(1400):
    x,y=R.randrange(256),R.randrange(256);g=R.randrange(70,140);d.ellipse([x-6,y-4,x+6,y+4],fill=(int(g*.45),g,int(g*.35),255))
im.save(f'{OUT}/leaves.png')
print('extra signs')
