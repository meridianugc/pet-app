import numpy as np
from PIL import Image, ImageFilter
rng = np.random.default_rng(7)
OUT = '/root/rh/tex/'

def blur(a, r):
    im = Image.fromarray(np.uint8(np.clip(a, 0, 1) * 255)); return np.asarray(im.filter(ImageFilter.GaussianBlur(r))) / 255.0

def tile_noise(n, scale):
    # tileable value noise via FFT-filtered white noise
    w = rng.standard_normal((n, n))
    fx = np.fft.fftfreq(n)[:, None]; fy = np.fft.fftfreq(n)[None, :]
    f = np.sqrt(fx ** 2 + fy ** 2)
    filt = np.exp(-(f * n / scale) ** 2)
    a = np.real(np.fft.ifft2(np.fft.fft2(w) * filt))
    return (a - a.mean()) / (a.std() + 1e-9)

def save(a, name, rgb=None):
    a = np.clip(a, 0, 1)
    if rgb is None: img = np.stack([a] * 3, -1)
    else: img = a[..., None] * np.array(rgb)[None, None, :]
    Image.fromarray(np.uint8(np.clip(img, 0, 1) * 255)).save(OUT + name)

N = 512
x = np.arange(N)
X, Y = np.meshgrid(x, x)
# knit jersey (tees, hoodies): fine vertical rib + soft mottling
rib = 0.5 + 0.5 * np.sin(X / N * 2 * np.pi * 96)
knit = 0.93 + 0.035 * rib + 0.012 * tile_noise(N, 40) + 0.012 * tile_noise(N, 6)
save(knit, 'knit.png')
# denim: diagonal twill + fading
tw = 0.5 + 0.5 * np.sin((X + Y) / N * 2 * np.pi * 110)
den = 0.86 + 0.07 * tw + 0.025 * tile_noise(N, 20) + 0.03 * tile_noise(N, 3)
save(den, 'denim.png')
# wool suiting: very fine weave + subtle herringbone
wv = 0.5 + 0.5 * np.sin(X / N * 2 * np.pi * 150) * np.sin(Y / N * 2 * np.pi * 150)
wool = 0.88 + 0.04 * wv + 0.035 * tile_noise(N, 12) + 0.025 * tile_noise(N, 60)
save(wool, 'wool.png')
# canvas/cotton twill (work wear, chef, lab coat)
cv = 0.5 + 0.25 * np.sin(X / N * 2 * np.pi * 120) + 0.25 * np.sin(Y / N * 2 * np.pi * 120)
canvas = 0.88 + 0.06 * cv + 0.03 * tile_noise(N, 10)
save(canvas, 'canvas.png')
# leather / sneaker
leather = 0.86 + 0.05 * tile_noise(N, 70) + 0.03 * tile_noise(N, 25)
save(leather, 'leather.png')
# scalp hair: strands running along V
s = rng.standard_normal((N, N))
s = np.asarray(Image.fromarray(np.uint8(np.clip((s * 0.25 + 0.5), 0, 1) * 255)).resize((N, N)))
strand = tile_noise(N, 3)
# stretch along Y: average many rows shifted
acc = np.zeros((N, N))
for k in range(40): acc += np.roll(strand, k, axis=0)
acc /= 40
acc = (acc - acc.mean()) / acc.std()
hair = 0.75 + 0.2 * acc + 0.03 * tile_noise(N, 30)
save(hair, 'hair_cap.png')
# hair cards: strands with alpha, root at top (v=1), tips at bottom
H, Wd = 1024, 512
img = np.zeros((H, Wd, 4))
xs = np.arange(Wd)
for i in range(4200):
    cx = rng.uniform(0, Wd); w = rng.uniform(1.0, 2.6); length = rng.uniform(0.55, 1.0) * H
    b = rng.uniform(0.55, 1.0)
    ys = np.arange(int(length))
    wob = cx + np.sin(ys / H * rng.uniform(2, 6) + rng.uniform(0, 6)) * rng.uniform(1, 6)
    for y, cxx in zip(ys[::1], wob):
        x0 = int(cxx - 2); x1 = int(cxx + 3)
        for xx in range(x0, x1):
            d = abs(xx - cxx) / w
            if d < 1 and 0 <= xx < Wd:
                a = (1 - d) * min(1, (length - y) / (0.15 * H))
                img[y, xx, 0] = max(img[y, xx, 0], b * (0.85 + 0.15 * (y / H)))
                img[y, xx, 3] = max(img[y, xx, 3], a)
img[..., 1] = img[..., 0]; img[..., 2] = img[..., 0]
# fill under strands so cards read solid near the root
base = np.clip(1.6 - np.linspace(0, 1, H)[:, None] * 1.0, 0, 1) * np.ones((1, Wd))
img[..., 3] = np.clip(np.maximum(img[..., 3], base * 0.97), 0, 1)
img[..., 0] = np.where(img[..., 0] == 0, 0.6, img[..., 0]); img[..., 1] = img[..., 0]; img[..., 2] = img[..., 0]
Image.fromarray(np.uint8(np.clip(img, 0, 1) * 255), 'RGBA').save(OUT + 'hair_cards.png')
print('ok')
