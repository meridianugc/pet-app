"""The Saltfire's sheet after a fight: scratches down to bare metal, soot and burnt patches.
Usage: worn.py saltfire.png saltfire-worn.png"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

im = Image.open(sys.argv[1]).convert("RGB"); S = im.size[0]; rng = np.random.default_rng(7); Q = S // 4

def noise(cells):
    return np.asarray(Image.fromarray((rng.random((cells, cells)) * 255).astype(np.uint8)).resize((Q, Q), Image.BICUBIC), np.float32) / 255

# Soot in clouds, with a few round burns where something went off.
soot = np.clip((noise(9) * 0.55 + noise(30) * 0.3 + noise(90) * 0.15 - 0.455) * 5.5, 0, 0.8)
y, x = np.mgrid[0:Q, 0:Q]
for _ in range(90):
    cx, cy, r = rng.random() * Q, rng.random() * Q, Q * rng.uniform(0.014, 0.05); d = np.hypot(x - cx, y - cy) / r * (0.8 + 0.4 * noise(60)); soot = np.maximum(soot, np.clip(1.25 - d, 0, 0.9))
soot = Image.fromarray((soot * 255).astype(np.uint8)).resize((S, S), Image.BICUBIC)
out = Image.composite(Image.new("RGB", (S, S), (24, 21, 19)), im, soot)

# Scratches: a dark groove beside a bright edge.
cut = Image.new("L", (S, S), 0); edge = Image.new("L", (S, S), 0); a, b = ImageDraw.Draw(cut), ImageDraw.Draw(edge)
for _ in range(2200):
    px, py, t, l = rng.random() * S, rng.random() * S, rng.normal(0.7, 0.5), S * rng.uniform(0.006, 0.05); w = 2 + int(rng.random() * 4); qx, qy = px + np.cos(t) * l, py + np.sin(t) * l
    a.line([px, py, qx, qy], fill=int(rng.uniform(120, 230)), width=w); b.line([px + w, py - w, qx + w, qy - w], fill=int(rng.uniform(90, 200)), width=1)
# Chips: paint gone in flakes.
for _ in range(900):
    px, py, r = rng.random() * S, rng.random() * S, S * rng.uniform(0.0012, 0.005); n = 7; pts = [(px + np.cos(k * 6.283 / n) * r * rng.uniform(0.5, 1.3), py + np.sin(k * 6.283 / n) * r * rng.uniform(0.5, 1.3)) for k in range(n)]; b.polygon(pts, fill=170); a.line(pts + pts[:1], fill=200, width=1)
out = Image.composite(Image.new("RGB", (S, S), (38, 34, 31)), out, cut.filter(ImageFilter.GaussianBlur(0.6)))
out = Image.composite(Image.new("RGB", (S, S), (150, 146, 140)), out, edge.filter(ImageFilter.GaussianBlur(0.5)))
out.save(sys.argv[2])
