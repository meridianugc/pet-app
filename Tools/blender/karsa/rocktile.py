"""The rock of the mountains round the pass: beds of hard sandstone broken into blocks, with ledges, cracks and dust lying on
what faces up. Laid mirrored by the game, so its edges needn't meet. python3 rocktile.py <out folder>"""
import sys, numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree
out = sys.argv[1]; N = 1536; r = np.random.default_rng(23); hexc = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
def fbm(sx, sy, oct=6, ro=.55):
    o = np.zeros((N, N)); a = 1; s = 0
    for _ in range(oct):
        kx, ky = int(sx) + 4, int(sy) + 4; g = r.random((ky, kx)); o += a * nd.map_coordinates(g, np.meshgrid(np.linspace(1, ky - 3, N), np.linspace(1, kx - 3, N), indexing='ij'), order=3, mode='mirror'); s += a; sx *= 2; sy *= 2; a *= ro
        if max(sx, sy) > 700: break
    return o / s
y, x = np.mgrid[0:N, 0:N] / N         # y down, seven metres a side
def blocks(n, flat, warp, tilt):
    "broken faces: every block its own tilt and its own depth, flatter than tall"
    p = r.random((n, 2)); w = np.stack([y / flat + warp * (fbm(9, 9, 4) - .5), x + warp * (fbm(9, 9, 4) - .5)], -1).reshape(-1, 2); q = p * (1 / flat, 1); d, i = cKDTree(q).query(w, k=2); v = w - q[i[:, 0]]; t = r.normal(0, tilt, (n, 2)); dep = r.random(n)
    return (dep[i[:, 0]] + (v * t[i[:, 0]]).sum(1)).reshape(N, N), (d[:, 1] - d[:, 0]).reshape(N, N), r.random(n)[i[:, 0]].reshape(N, N)
fold = y + .06 * (fbm(1.6, 1.2, 4) - .5) + .014 * (fbm(8, 5, 4) - .5); e = np.cumsum(np.r_[-.1, r.gamma(2.2, .034, 60)]); e = e[e < 1.15]; k = np.searchsorted(e, fold); lo = fold - np.r_[-9, e][np.clip(k, 0, len(e))]; hi = np.r_[e, 9][np.clip(k, 0, len(e) - 1)] - fold
dep = r.random(len(e) + 2)[k]; under = np.exp(-np.clip(lo, 0, 1) / .010); lip = np.exp(-np.clip(hi, 0, 1) / .006)          # each bed stands out or lies back; the one above throws shade on it
b1, g1, v1 = blocks(170, .55, .05, 3.0); b2, g2, v2 = blocks(1500, .6, .03, 7); b3, g3, v3 = blocks(16000, .7, .012, 14)
crack = np.exp(-(g1 / .006) ** 2) * np.clip(fbm(5, 5, 4) * 3 - .7, 0, 1) + .28 * np.exp(-(g2 / .0035) ** 2) * np.clip(fbm(7, 7, 4) * 3.2 - 1.5, 0, 1); crack = np.clip(crack, 0, 1)
H = 46 * dep + 26 * b1 + 8 * b2 + 3 * b3 + 34 * fbm(6, 9, 7) - 26 * under - 34 * crack + r.normal(0, .5, (N, N)); H = nd.gaussian_filter(H, .8)
cav = np.clip((H - nd.gaussian_filter(H, 16)) / 26, -1, 1); fine = np.clip((H - nd.gaussian_filter(H, 3)) / 7, -1, 1)
cols = np.array([hexc(h) for h in ('#B49A78', '#A88B69', '#C0A886', '#967B5E', '#AD9578', '#8E7A64')]); c = cols[r.integers(0, 6, len(e) + 2)[k]]; c = nd.gaussian_filter(c, (4, 4, 0)) * (.78 + .30 * fbm(4, 4, 6) + .13 * v1 + .10 * v2 + .06 * v3)[..., None]
rust = np.clip(fbm(5, 2.4, 5) * 3.4 - 1.75, 0, 1)[..., None]; c = c * (1 - .45 * rust) + hexc('#8A5A3A') * .45 * rust; dark = np.clip(fbm(26, 2.2, 5) * 3.6 - 2.0, 0, 1)[..., None]; c = c * (1 - .42 * dark)      # water has run down it
c = c * (1 + .30 * cav + .16 * fine)[..., None] * (1 - .55 * crack - .38 * under)[..., None]; gy = np.gradient(nd.gaussian_filter(H, 2.0))[0]; dust = np.clip(gy * 1.0 - .35, 0, 1)[..., None] * .55; c = c * (1 - dust) + hexc('#C9B291') * dust
Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype('u1')).resize((1024, 1024), Image.LANCZOS).save(out + '/rock_c.png')
gy, gx = np.gradient(H); n = np.stack([-gx * .5, gy * .5, np.ones_like(gx)], 2); n /= np.linalg.norm(n, axis=2)[..., None]; print(c.reshape(-1, 3).mean(0), n.reshape(-1, 3).std(0)); Image.fromarray(((n * .5 + .5) * 255 + .5).astype('u1')).resize((1024, 1024), Image.BOX).save(out + '/rock_n.png')
