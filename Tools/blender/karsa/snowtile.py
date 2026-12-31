"""Snow and frozen earth for the winter front (front.py): python3 snowtile.py <folder with the other tiles> <out folder>
Snow that has been blown, trodden and frozen again; earth out of a trench, with roots, stones and snow in the cracks."""
import sys, os, shutil, numpy as np
from PIL import Image
from scipy import ndimage as nd
src, out = sys.argv[1:3]; os.makedirs(out, exist_ok=True); N = 1024; r = np.random.default_rng(7)
for f in os.listdir(src): shutil.copy(f'{src}/{f}', f'{out}/{f}')
def fbm(sx, sy, oct=7, ro=.55, seed=0):
    k = np.random.default_rng(seed); o = np.zeros((N, N)); a = 1; s = 0
    for _ in range(oct):
        kx, ky = int(sx) + 4, int(sy) + 4; g = k.random((ky, kx)); o += a * nd.map_coordinates(g, np.meshgrid(np.linspace(1, ky - 3, N), np.linspace(1, kx - 3, N), indexing='ij'), order=3, mode='mirror'); s += a; sx *= 2; sy *= 2; a *= ro
        if max(sx, sy) > 500: break
    return o / s
def save(name, c, H, k):
    Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype('u1')).save(f'{out}/{name}_c.png'); gy, gx = np.gradient(H); n = np.stack([-gx * k, gy * k, np.ones_like(gx)], 2); n /= np.linalg.norm(n, axis=2)[..., None]; print(name, c.reshape(-1, 3).mean(0), n.reshape(-1, 3).std(0)); Image.fromarray(((n * .5 + .5) * 255 + .5).astype('u1')).resize((512, 512), Image.BOX).save(f'{out}/{name}_n.png')
yy, xx = np.mgrid[0:N, 0:N]
# snow: wind ripples, soft lumps, a crust that broke in places, a few prints
w = fbm(3, 9, 5, seed=1); rip = np.sin((yy / N * 34 + 9 * fbm(4, 3, 4, seed=2)) * 2 * np.pi) * np.clip(fbm(3, 3, 3, seed=3) * 3 - 1.1, 0, 1); H = 30 * w + 1.5 * rip + 14 * fbm(22, 22, 5, seed=4) + 1.2 * r.normal(0, 1, (N, N))
crust = np.clip(fbm(9, 9, 6, seed=5) * 9 - 4.9, 0, 1); H = H - 5 * nd.gaussian_filter(crust, 1.2)
for i in range(16):      # where boots went, already half blown over
    cx, cy, a = r.uniform(60, N - 60), r.uniform(60, N - 60), r.uniform(0, 6.3); u = (xx - cx) * np.cos(a) + (yy - cy) * np.sin(a); v = -(xx - cx) * np.sin(a) + (yy - cy) * np.cos(a); d = np.sqrt((u / 34) ** 2 + (v / 14) ** 2); H -= 9 * np.clip(1.25 - d, 0, 1) ** .6 * r.uniform(.4, 1); H += 2.4 * np.exp(-((d - 1.35) / .2) ** 2)
H = nd.gaussian_filter(H, .9); cav = np.clip((H - nd.gaussian_filter(H, 14)) / 9, -1, 1); c = np.array([.86, .885, .92]) * (1 + .10 * cav + .11 * (fbm(5, 5, 6, seed=6) - .5) + .012 * r.normal(0, 1, (N, N)))[..., None]; grit = (nd.gaussian_filter(r.random((N, N)), .8) > .715)[..., None]; c = c * (1 - .22 * grit); save('dirt', c, H, .30)
# frozen earth
H = 46 * fbm(5, 5, 7, .62, seed=11) + 20 * fbm(26, 26, 5, .6, seed=12); stones = np.zeros((N, N))
for i in range(260): cx, cy, s = r.uniform(0, N), r.uniform(0, N), 2 + r.exponential(3.4); x0, x1, y0, y1 = [int(np.clip(q, 0, N)) for q in (cx - s * 2, cx + s * 2, cy - s * 2, cy + s * 2)]; q = np.clip(1 - ((xx[y0:y1, x0:x1] - cx) / s) ** 2 - ((yy[y0:y1, x0:x1] - cy) / (s * r.uniform(.6, 1))) ** 2, 0, 1) ** .5; H[y0:y1, x0:x1] += q * s * .8; stones[y0:y1, x0:x1] = np.maximum(stones[y0:y1, x0:x1], q)
H = nd.gaussian_filter(H, .8); cav = np.clip((H - nd.gaussian_filter(H, 12)) / 9, -1, 1)[..., None]; k = fbm(6, 6, 6, seed=13)[..., None]; c = np.array([.33, .265, .205]) * (.72 + .6 * k) * (1 + .34 * cav); c = c * (1 - .6 * stones[..., None]) + np.array([.34, .31, .27]) * .6 * stones[..., None]; sn = np.clip(-cav * 1.8 + 1.4 * (fbm(8, 8, 5, seed=14)[..., None] - .62), 0, 1) * .55; c = c * (1 - sn) + np.array([.80, .83, .87]) * sn; save('rock', c, H, .34)
# the road, with snow where the desert's had sand blown over it
t = np.asarray(Image.open(f'{src}/road_c.png').convert('RGB').resize((N, N), Image.BOX)) / 255.; m = nd.gaussian_filter(np.clip((t[..., 0] - t[..., 2] - .035) / .16, 0, 1), .8)[..., None]; tar = np.array([.135, .138, .145]) * (.45 + .55 * t.mean(2, keepdims=True) / .125).clip(.4, 1.5); c = tar * (1 - m) + np.array([.60, .625, .66]) * (.86 + .22 * fbm(9, 9, 6, seed=21)[..., None]) * m; Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype('u1')).save(f'{out}/road_c.png'); print('road', c.reshape(-1, 3).mean(0))
