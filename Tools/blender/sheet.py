import sys
from PIL import Image, ImageDraw
out, files = sys.argv[1], sys.argv[2:]
ims = [Image.open(f) for f in files]
w, h = ims[0].size
cols = 2
rows = (len(ims) + cols - 1) // cols
S = Image.new("RGB", (w * cols, h * rows), (20, 20, 24))
for i, im in enumerate(ims):
    S.paste(im, ((i % cols) * w, (i // cols) * h))
    ImageDraw.Draw(S).text(((i % cols) * w + 10, (i // cols) * h + 10), files[i].split('/')[-2], fill=(255, 255, 0))
S.save(out)
