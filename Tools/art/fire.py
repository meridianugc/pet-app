"""Draws Tex/fire.png: four puffs of smoke (top row) and four tongues and balls of flame (bottom row), 4 x 2 tiles.
Smoke is gray, lit from above, so one picture works for any color; flame is drawn for adding light on top."""
import sys
import numpy as np
from PIL import Image

T = 256

def noise(n, octaves, seed):
    r = np.random.default_rng(seed); out = np.zeros((n, n)); amp = 1; total = 0
    for o in range(octaves):
        c = 3 * 2 ** o
        g = Image.fromarray(r.random((c + 1, c + 1)).astype(np.float32)).resize((n, n), Image.BICUBIC)
        out += np.asarray(g) * amp; total += amp; amp *= 0.55
    return out / total

y, x = np.mgrid[0:T, 0:T] / (T - 1) * 2 - 1
sheet = np.zeros((T * 2, T * 4, 4), np.float32)
for i in range(4):
    # Smoke: one ragged cloud, its billows lit from the top.
    big = noise(T, 7, 60 + i); warp = noise(T, 4, 70 + i) - 0.5
    puff = 1.02 - np.hypot(x + warp * 0.7, y + (noise(T, 4, 75 + i) - 0.5) * 0.7) * 1.18 + (big - 0.5) * 1.5
    billow = np.abs(noise(T, 6, 80 + i) - 0.5) * 2
    height = np.clip(puff, 0, 1) * 0.9 - billow * 0.55
    gy, gx = np.gradient(np.asarray(Image.fromarray(height.astype(np.float32)).resize((T // 2, T // 2), Image.BILINEAR).resize((T, T), Image.BICUBIC)) * T / 6)
    lit = np.clip(0.66 + gy * 0.16 + gx * 0.05, 0.25, 1)
    alpha = np.clip(puff * 1.5 - 0.12, 0, 1) ** 1.2 * np.clip((0.97 - np.hypot(x, y)) * 4, 0, 1)
    sheet[:T, i * T:(i + 1) * T] = np.dstack([lit] * 3 + [alpha])
    # Flame: hot core, orange, then dark red at ragged edges. The first two are tongues, the last two balls.
    n = noise(T, 6, 20 + i); m = noise(T, 5, 120 + i)
    if i < 2:
        up = (1 - y) / 2; wide = 0.52 * np.clip(1.1 - up, 0, 1) ** 0.8 * np.clip(up * 6, 0, 1) + 1e-3
        heat = 1 - np.abs(x + (m - 0.5) * 0.9 * up) / wide; heat = heat * 0.9 + (n - 0.5) * 1.5 * (0.3 + up) - up * 0.25 + 0.12
    else:
        heat = 1.12 - np.hypot(x, y) * 1.35 + (n - 0.5) * 1.7
    heat = np.clip(heat, 0, 1) * np.clip((0.97 - np.maximum(np.abs(x), np.abs(y))) * 8, 0, 1)
    rgb = np.dstack([np.clip(heat * 2.6, 0, 1), np.clip(heat * 1.75 - 0.28, 0, 1), np.clip(heat * 1.7 - 0.95, 0, 0.85)])
    sheet[T:, i * T:(i + 1) * T] = np.dstack([rgb, np.clip(heat * 2.2, 0, 1)])
Image.fromarray((sheet * 255).astype(np.uint8), "RGBA").save(sys.argv[1])
