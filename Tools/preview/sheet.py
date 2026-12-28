# The pictures of a preview on sheets of six, and each as a jpg.
import sys,glob,os
from PIL import Image,ImageDraw
d=sys.argv[1]; fs=sorted(glob.glob(d+"/*.ppm")); n=0
for i in range(0,len(fs),6):
    s=Image.new("RGB",(1920,1656),"black")
    for j,f in enumerate(fs[i:i+6]):
        im=Image.open(f); im.save(f[:-4]+".jpg",quality=88); im=im.resize((960,540),Image.BILINEAR); x,y=j%2*960,j//2*552; s.paste(im,(x,y+12)); ImageDraw.Draw(s).text((x+4,y),os.path.basename(f)[:-4],fill="yellow"); os.remove(f)
    s.save(f"{d}/sheet{n}.jpg",quality=86); n+=1
