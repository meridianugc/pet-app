"""Two surfaces for the place under the ice: a ship's plate that has lain in the sea (paint, rust, welds) and clear ice seen from
below (cracks, bubbles). The game lays them mirrored, so edges needn't meet. python3 icetiles.py <out folder>"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
out = sys.argv[1]; N = 1024; r = np.random.default_rng(5)
def fbm(k, oct=6, ro=.55, sq=1.):
    o = np.zeros((N, N)); a = 1; s = 0
    for _ in range(oct):
        ky, kx = max(2, int(k * sq)) + 3, int(k) + 3; g = r.random((ky, kx)); o += a * nd.map_coordinates(g, np.meshgrid(np.linspace(1, ky - 2, N), np.linspace(1, kx - 2, N), indexing='ij'), order=3, mode='mirror'); s += a; a *= ro; k *= 2.1
        if k > 420: break
    return o / s
def save(name, c, h, deep):
    Image.fromarray((np.clip(c, 0, 1) * 255).astype('u1')).save(f'{out}/{name}_c.png'); h = nd.gaussian_filter(h, .7); gy, gx = np.gradient(h); n = np.stack([-gx * deep, gy * deep, np.ones_like(h)], 2); n /= np.linalg.norm(n, axis=2)[..., None]; Image.fromarray(((n * .5 + .5) * 255).astype('u1')).save(f'{out}/{name}_n.png')
sm = lambda x, a, b: np.clip((x - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((x - a) / (b - a), 0, 1))
# steel: a six metre square, plates two metres high, welded and patched
a, b, c, f = fbm(4), fbm(14), fbm(60, 4), fbm(5, 5, .6, .25); weld = np.zeros((N, N)); im = Image.new('L', (N, N)); d = ImageDraw.Draw(im)
for y in (N // 3, 2 * N // 3): d.line((0, y, N, y), 255, 5)
for x, y0, y1 in ((190, 0, N // 3), (700, 0, N // 3), (430, N // 3, 2 * N // 3), (930, N // 3, 2 * N // 3), (120, 2 * N // 3, N), (610, 2 * N // 3, N)): d.line((x, y0, x, y1), 255, 5)
weld = np.asarray(im.filter(ImageFilter.GaussianBlur(1.6))) / 255.; near = np.asarray(im.filter(ImageFilter.GaussianBlur(16))) / 255.; near /= near.max()
rust = sm(a * .55 + b * .3 + f * .3 + near * .10, .53, .66); pit = sm(c, .58, .75) * rust; flake = sm(b, .56, .60) * (1 - rust) * .5; grow = sm(fbm(9), .60, .70) * .6
base = np.array([.62, .62, .60]) * (.82 + .36 * c[..., None]); col = base * (1 - rust[..., None]) + np.array([.46, .30, .20]) * (.6 + .8 * b[..., None]) * rust[..., None]; col = col * (1 - .35 * pit[..., None]) * (1 - .2 * flake[..., None]); col = col * (1 - .22 * near[..., None]) ; col = col * (1 - grow[..., None] * .5) + np.array([.40, .44, .34]) * grow[..., None] * .5
save('metal', col, weld * 5 * (.8 + .4 * c) + rust * 1.6 + b * rust * 5 - pit * 3 - flake * 2 + grow * 3 * fbm(120, 2), 1.0)
# ice: smooth and blue-white, cracks that run and fork, bubbles in strings
a, b, c = fbm(3), fbm(12), fbm(70, 3); im = Image.new('L', (N, N)); d = ImageDraw.Draw(im); q = np.random.default_rng(8)
def crack(x, y, t, L, w):
    while L > 0 and w > .6:
        t += q.normal(0, .12); s = q.uniform(8, 20); X, Y = x + np.cos(t) * s, y + np.sin(t) * s; d.line((x, y, X, Y), int(90 + 60 * w), max(1, int(w))); x, y = X, Y; L -= s
        if q.random() < .055: crack(x, y, t + q.choice((-1, 1)) * q.uniform(.5, 1.1), L * .5, w * .7)
for _ in range(11): crack(q.uniform(0, N), q.uniform(0, N), q.uniform(0, 6.3), q.uniform(500, 1300), q.uniform(1.4, 3.6))
cr = np.asarray(im.filter(ImageFilter.GaussianBlur(.8))) / 255.; halo = np.asarray(im.filter(ImageFilter.GaussianBlur(9))) / 255.; im = Image.new('L', (N, N)); d = ImageDraw.Draw(im)
for _ in range(70):
    x, y = q.uniform(0, N, 2)
    for _ in range(int(q.integers(3, 14))): R = abs(q.normal(2, 2.5)) + 1; d.ellipse((x - R, y - R, x + R, y + R), int(q.uniform(90, 230))); x += q.normal(0, 13); y += q.normal(0, 13)
bub = np.asarray(im.filter(ImageFilter.GaussianBlur(1))) / 255.; k = .50 + .40 * (a - .5) * 2 + .18 * (b - .5) * 2; col = k[..., None] * np.array([.80, 1.0, 1.05]) + (cr * .55 + halo * .7 + bub * .30)[..., None] + .05 * (c[..., None] - .5); save('salt', col, a * 26 + b * 9 + cr * 2.5 + bub * 1.5, .9)
