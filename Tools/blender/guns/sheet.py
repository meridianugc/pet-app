"""Contact sheet: python sheet.py OUT.jpg cols image..."""
import sys
from PIL import Image, ImageDraw
import os
dst, cols, files = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
W, H = 640, 320; rows = -(-len(files)//cols); s = Image.new("RGB", (W*cols, H*rows))
for i, f in enumerate(files):
    s.paste(Image.open(f).convert("RGB").resize((W, H)), (i % cols*W, i//cols*H)); ImageDraw.Draw(s).text((i % cols*W+8, i//cols*H+6), os.path.basename(f), fill=(0, 0, 0))
s.save(dst, quality=88)
