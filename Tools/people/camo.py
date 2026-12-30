"""Printed camouflage for uniforms (Shaders/Person.shader, cloth). One picture for every palette:
red = the light patches, green = the dark ones, blue = the darkest flecks, alpha = dust. Repeats on all sides.
    python3 camo.py OUT.png"""
import sys, numpy as np
from PIL import Image
N = 1024; r = np.random.default_rng(12); f = np.fft.fftfreq(N) * N; fx, fy = np.meshgrid(f, f)
def noise(sc, rough=2.4, stretch=1.0):          # smooth noise that repeats, about sc patches across
    k = np.hypot(fx, fy * stretch); a = np.where(k > 0, 1 / (1 + (k / sc) ** rough), 0) * np.exp(-(k / (sc * 14)) ** 2)
    n = np.fft.ifft2(np.fft.fft2(r.standard_normal((N, N))) * a).real; return (n.argsort(axis=None).argsort() / N ** 2).reshape(N, N)   # evened out: the value is the share below it
def patch(n, share, soft=.012): return np.clip((n - (1 - share)) / soft + .5, 0, 1)
out = np.stack([patch(noise(6, 3.4, 1.9), .40), patch(noise(7, 3.2, 1.8), .27), patch(noise(13, 3.2, 1.6), .13), np.clip((noise(3, 1.7) - .45) / .55, 0, 1) ** 1.6 * .8], 2)
Image.fromarray((out * 255).astype('uint8')).resize((512, 512), Image.LANCZOS).save(sys.argv[1])
