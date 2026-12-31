"""Cuts the "tile" renders down to the car and saves them where the dealership's picture picker looks.
python tiles.py <renders folder> <Resources/PocketPet/CarTiles> kit kit ..."""
import sys
from PIL import Image
src, dst = sys.argv[1:3]
for kit in sys.argv[3:]:
    im = Image.open(f"{src}/{kit}/tile.png").convert("RGBA")
    box = im.getchannel("A").point(lambda a: 255 if a > 200 else 0).getbbox()
    x0, y0, x1, y1 = box; w = max(x1 - x0, (y1 - y0) * 16 / 9) * 1.05; h = w * 9 / 16
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2 + h * .01
    im.crop((round(cx - w / 2), round(cy - h / 2), round(cx + w / 2), round(cy + h / 2))).resize((384, 216), Image.LANCZOS).save(f"{dst}/{kit[3:]}.png", optimize=True)
