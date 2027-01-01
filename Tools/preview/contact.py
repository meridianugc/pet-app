import sys,glob,os
from PIL import Image
land=sys.argv[1]; pre=sys.argv[2]
f=sorted(glob.glob(os.path.expanduser('~/pv/out/%s/[0-9][0-9]*-*.jpg'%land)))
W,H=800,450
for s in range(0,len(f),8):
  S=Image.new('RGB',(W*2,H*((len(f[s:s+8])+1)//2)))
  for i,g in enumerate(f[s:s+8]): S.paste(Image.open(g).resize((W,H)),((i%2)*W,(i//2)*H))
  S.save('/tmp/%s%d.jpg'%(pre,s//8),quality=85)
print(len(f))
