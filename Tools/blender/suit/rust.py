"""A square of burnt, rusted car body that repeats without a seam. Usage: rust.py rust.png"""
import sys
import numpy as np
from PIL import Image

S = 512; rng = np.random.default_rng(3); f = np.hypot(np.fft.fftfreq(S)[:, None], np.fft.fftfreq(S)[None, :]) * S

def cloud(low, high, power=1.6):
    """Noise that wraps round, with features between S/high and S/low pixels wide."""
    n = np.fft.fft2(rng.standard_normal((S, S))) * np.where((f >= low) & (f <= high), 1 / np.maximum(f, 1) ** power, 0); n = np.fft.ifft2(n).real; lo, hi = np.percentile(n, (2, 98)); return np.clip((n - lo) / (hi - lo), 0, 1)

def step(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return (t * t * (3 - 2 * t))[..., None]

def mix(a, b, k): return a * (1 - k) + np.array(b, float) * k

big, mid, fine, grain = cloud(1, 24), cloud(4, 70), cloud(20, 200, 0.8), cloud(60, 256, 0.2)
c = np.ones((S, S, 3)) * (92, 54, 36); c = mix(c, (140, 78, 40), step(mid, 0.45, 0.8)); c = mix(c, (172, 104, 56), step(fine * 0.6 + mid * 0.4, 0.66, 0.85) * 0.8)
c = mix(c, (44, 34, 30), step(big * 0.7 + fine * 0.3, 0.52, 0.72) * 0.9)          # soot
c = mix(c, (122, 122, 116), step(cloud(2, 40) * 0.75 + fine * 0.25, 0.74, 0.79))   # what's left of the paint
c = mix(c, (28, 20, 17), step(cloud(24, 120, 0.6), 0.86, 0.95) * 0.8)              # pits
Image.fromarray(np.clip(c * (0.82 + 0.36 * grain[..., None]), 0, 255).astype(np.uint8)).save(sys.argv[1])
