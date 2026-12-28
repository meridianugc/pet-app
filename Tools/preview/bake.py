# Surfaces and letters for the preview: bake.py <Assets folder> <out folder>
import sys,struct,glob,os
from PIL import Image,ImageFont,ImageDraw
A,O=sys.argv[1:3]; os.makedirs(O+"/surf",exist_ok=True)
for f in glob.glob(A+"/Resources/PocketPet/Surf/*_c.*")+glob.glob(A+"/PocketPet/Resources/PocketPet/Nature/*_c.png")+glob.glob(A+"/Resources/PocketPet/Tex/*")+glob.glob(A+"/PocketPet/Resources/PocketPet/Tex/*"):
    if f.endswith(".meta") or os.path.isdir(f): continue
    im=Image.open(f).convert("RGBA").resize((2048,1024) if "neon" in f else (512,512) if "Nature" in f else (256,256),Image.BOX).transpose(Image.FLIP_TOP_BOTTOM)
    open(O+"/surf/"+os.path.basename(f).rsplit(".",1)[0]+".raw","wb").write(struct.pack("<ii",*im.size)+im.tobytes())
fs=[ImageFont.truetype(p,26,layout_engine=ImageFont.Layout.BASIC) for p in ["/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"] if os.path.exists(p)] or [ImageFont.load_default(26)]
jp=glob.glob(A+"/PocketPet/Resources/PocketPet/Fonts/Kana.ttf")+[p for p in glob.glob("/usr/share/fonts/**/*",recursive=True) if any(k in p for k in("CJK","ipag","Gothic","unifont"))]
if jp: fs.append(ImageFont.truetype(jp[0],26,layout_engine=ImageFont.Layout.BASIC))
chars=set(range(32,0x250))|set(range(0x370,0x530))|{0x2019,0x2013,0x2014,0x2022,0x20ac}
for f in glob.glob(A+"/PocketPet/Scripts/**/*.cs",recursive=True): chars|={ord(c) for c in open(f,encoding="utf8").read() if 0x2e80<=ord(c)<0x10000}
out=[]
for c in sorted(chars):
    f=fs[1] if c>=0x2e80 and len(fs)>1 else fs[0]; w=max(6,int(f.getlength(chr(c))+0.5)); im=Image.new("L",(w,32)); ImageDraw.Draw(im).text((0,0),chr(c),font=f,fill=255); out.append(struct.pack("<ii",c,w)+im.tobytes())
open(O+"/font.bin","wb").write(struct.pack("<i",len(out))+b"".join(out))
