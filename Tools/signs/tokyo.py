# Draws Tokyo's sign sheet and the small Japanese font: tokyo.py <MPLUS1p-Black.ttf> <Assets/PocketPet folder>
# The font is M PLUS 1p (SIL Open Font License), cut down to the letters the game uses.
import sys,glob,os
from PIL import Image,ImageDraw,ImageFont,ImageFilter
F,A=sys.argv[1:3]; W=2048; H=1024; im=Image.new("RGB",(W,H),"#101014"); 
def font(s): return ImageFont.truetype(F,s)
def fit(text,w,h):
    s=8
    while True:
        b=font(s+2).getbbox(text)
        if b[2]-b[0]>w or b[3]-b[1]>h or s>400: return font(s)
        s+=2
def put(d,text,box,fill,glow=None,base=None):
    x0,y0,x1,y1=box; f=fit(text,x1-x0,y1-y0); b=f.getbbox(text); at=((x0+x1-b[0]-b[2])/2,(y0+y1-b[1]-b[3])/2)
    if glow:
        m=Image.new("L",base.size,0); ImageDraw.Draw(m).text(at,text,font=f,fill=255); m=m.filter(ImageFilter.GaussianBlur(9)); base.paste(Image.new("RGB",base.size,glow),(0,0),m.point(lambda v:min(255,int(v*0.9))))
        ImageDraw.Draw(base).text(at,text,font=f,fill=fill,stroke_width=1,stroke_fill=glow)
    else: d.text(at,text,font=f,fill=fill)
# vertical: text, back, ink, trim, small line, neon?
V=[("居酒屋","#C3201F","#FFF3D8","#FFD24A","3F",0),("カラオケ","#17104A","#FFFFFF","#FF3FA0","24H",1),("らーめん","#F5C518","#B3140F","#B3140F","営業中",0),("焼肉","#1A1210","#FF5A36","#FF5A36","2F",1),
("ホテル","#F4F6F8","#1E4FA3","#1E4FA3","空室有",0),("寿司","#0F3D66","#FFFFFF","#E84A3C","地下1F",0),("ゲーム","#0B0B16","#53F0FF","#FF3FA0","1-7F",1),("薬","#0E8A48","#FFFFFF","#FFE24A","くすり",0),
("喫茶店","#5B3A22","#F6E6C6","#D9A95A","珈琲",0),("酒場","#14100E","#FFC24A","#FF7A2E","B1",1),("電気街","#F0F0F0","#D3171E","#1E4FA3","免税",0),("麻雀","#0C4A30","#F4FFF2","#F4D23A","4F",0),
("歯科","#FFFFFF","#1492C7","#1492C7","5F",0),("バー","#120A1E","#C58BFF","#7A4CFF","夜",1),("漫画","#FF7A1A","#FFFFFF","#17191C","6F",0),("餃子","#A81616","#FFE9B0","#FFE9B0","にんにく",0)]
for i,(t,bg,ink,trim,small,neon) in enumerate(V):
    s=Image.new("RGB",(128,512),bg); d=ImageDraw.Draw(s)
    if neon:
        for w,c in((9,0.35),(5,1)): d.rounded_rectangle((8,8,119,503),14,outline=tuple(int(int(trim[j:j+2],16)*c) for j in(1,3,5)),width=w)
    else: d.rectangle((0,0,127,511),outline=trim,width=7); d.rectangle((14,426,113,430),fill=trim)
    n=len(t); top,bot=22,412; step=(bot-top)/n
    for j,c in enumerate(t):
        c={"ー":"｜"}.get(c,c); put(d,c,(18,top+j*step+4,110,top+(j+1)*step-4),ink,trim if neon else None,s)
    put(d,small,(20,440,108,490),ink if neon else trim,None,s)
    im.paste(s,((i%8)*128,(i//8)*512))
Hz=[("ドン・モール","#F7D417","#D3171E","激安 24時間","#17191C",0),("パチンコ","#D3171E","#FFFFFF","新台入替","#FFE24A",0),("ネオン横丁","#120A1E","#FF4FB0","のれん街","#53F0FF",1),("回転寿司","#0F3D66","#FFFFFF","一皿百円","#FFD24A",0),
("大型書店","#F4F1E6","#1C5A3C","本と文具","#D3171E",0),("電器館","#E8101C","#FFFFFF","家電・ゲーム・模型","#FFE24A",0),("牛丼","#F47A1A","#FFFFFF","並・大盛・特盛","#17191C",0),("銭湯","#1E4FA3","#FFFFFF","ゆ","#BFE3FF",0),
("立ち食いそば","#23201C","#F2E3C0","天ぷら うどん","#E84A3C",0),("アニメの城","#FF5FA8","#FFFFFF","フィギュア 5F","#FFF07A",0),("薬局 ひまわり","#0E8A48","#FFFFFF","化粧品・免税","#FFE24A",0),("ゲームセンター","#0B0B16","#53F0FF","UFO CATCHER","#FF3FA0",1),
("串カツ","#B8330F","#FFE9B0","二度づけ禁止","#FFFFFF",0),("レコード","#17191C","#FFB02E","中古・新譜","#FFFFFF",1),("カプセル","#0A2A3A","#8FF0E0","ホテル 一泊","#FFFFFF",1),("おでん","#6B2A14","#FFE2B0","熱燗","#FFB02E",0)]
for i,(t,bg,ink,small,si,neon) in enumerate(Hz):
    s=Image.new("RGB",(512,128),bg); d=ImageDraw.Draw(s)
    if neon: d.rounded_rectangle((6,6,505,121),16,outline=si,width=5)
    else: d.rectangle((0,0,511,127),outline=si,width=6)
    put(d,t,(24,14,488,84),ink,ink if neon else None,s); put(d,small,(60,90,452,116),si,None,s)
    im.paste(s,(1024+(i%2)*512,(i//2)*128))
os.makedirs(A+"/Resources/PocketPet/Tex",exist_ok=True); im.save(A+"/Resources/PocketPet/Tex/neon.png")
from fontTools import subset
chars={chr(c) for c in range(32,127)}|set("・·ー｜「」、。！？々〒¥")
for f in glob.glob(A+"/Scripts/**/*.cs",recursive=True): chars|={c for c in open(f,encoding="utf8").read() if 0x2e80<=ord(c)<0x10000}
o=subset.Options(); o.layout_features=[]; o.hinting=False; f=subset.load_font(F,o); s=subset.Subsetter(o); s.populate(text="".join(chars)); s.subset(f); os.makedirs(A+"/Resources/PocketPet/Fonts",exist_ok=True); subset.save_font(f,A+"/Resources/PocketPet/Fonts/Kana.ttf",o)
