"""The close-up surfaces of the mine: cut rock salt (beds of white, pink and grey, crystals, tool marks) and the trodden
floor. The game lays them mirrored, so edges needn't meet. python3 tiles.py <out folder>"""
import sys, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
out = sys.argv[1]; N = 2048; r = np.random.default_rng(11); hexc = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
def fbm(sx, sy, oct=5, ro=.55):
    o = np.zeros((N, N)); a = 1; s = 0
    for _ in range(oct):
        kx, ky = int(sx) + 4, int(sy) + 4; g = r.random((ky, kx)); o += a * nd.map_coordinates(g, np.meshgrid(np.linspace(1, ky - 3, N), np.linspace(1, kx - 3, N), indexing='ij'), order=3, mode='mirror'); s += a; sx *= 2; sy *= 2; a *= ro
        if max(sx, sy) > 700: break
    return o / s
def normal(H, k): gy, gx = np.gradient(H); n = np.stack([-gx * k, gy * k, np.ones_like(gx)], 2); return n / np.linalg.norm(n, axis=2)[..., None]
def save(name, c, H, k): Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype('u1')).save(f'{out}/{name}_c.png'); n = normal(H, k); print(name, c.reshape(-1, 3).mean(0), n.reshape(-1, 3).std(0)); Image.fromarray(((n * .5 + .5) * 255 + .5).astype('u1')).resize((1024, 1024), Image.BOX).save(f'{out}/{name}_n.png')
def crystals(cells):
    "broken faces of salt: every cell its own tilt"
    p = r.random((cells, 2)) * N; q = np.zeros((N, N), 'f'); from scipy.spatial import cKDTree
    yy, xx = np.mgrid[0:N, 0:N]; w = np.stack([yy + 26 * (fbm(24, 24, 3) - .5), xx + 26 * (fbm(24, 24, 3) - .5)], -1).reshape(-1, 2); d, i = cKDTree(p).query(w, k=2); t = r.normal(0, 1, (cells, 2)); v = w - p[i[:, 0]]; h = (v * t[i[:, 0]]).sum(1).reshape(N, N); return h, (d[:, 1] - d[:, 0]).reshape(N, N), r.random(cells)[i[:, 0]].reshape(N, N)
y, x = np.mgrid[0:N, 0:N] / N        # y down, 5 m a side
fold = y + .085 * (fbm(2.2, 1.4, 4) - .5) + .02 * (fbm(9, 5, 3) - .5)
# the beds: uneven thickness, each its own colour, thin dark clay between some
edges = np.cumsum(np.r_[-.1, r.gamma(1.7, .030, 60)]); edges = edges[edges < 1.15]; k = np.searchsorted(edges, fold); cols = np.array([hexc(h) for h in ('#EFE9E2', '#E4D6CB', '#DCC6BA', '#CDB0A3', '#D9CDC4', '#B4A9A4', '#EDE4DA', '#A89C97')]); pick = r.choice(8, len(edges) + 2, p=[.2, .17, .14, .09, .15, .1, .1, .05]); c = cols[pick[k]]
soft = nd.gaussian_filter(c, (5, 1.5, 0)); lo = np.clip(fold - np.r_[-9, edges][np.clip(k, 0, len(edges))], 0, 1); clay = np.exp(-(lo / .0022) ** 2) * (np.r_[0, r.random(len(edges) + 1)][k] > .62) * np.clip(fbm(14, 40, 3) * 3 - .9, 0, 1)
h1, e1, v1 = crystals(4200); h2, e2, v2 = crystals(26000); h1 = np.clip(h1 / 40, -1.6, 1.6); h2 = np.clip(h2 / 14, -1.5, 1.5)
# the cutting head: level rounds, each scored by its picks
g = (y * 8.06 + .10 * (fbm(5, 2, 3) - .5)) % 1; groove = np.abs(g * 2 - 1) ** 6; pick_ = np.sin((x * 118 + np.sin(g * 3) * 1.4 + 3 * np.floor(y * 8.06)) * 6.283) * np.clip(fbm(6, 9, 3) * 3 - 1.1, 0, 1) * (1 - groove)
crack = np.zeros((N, N)); im = Image.new('L', (N, N)); d = ImageDraw.Draw(im)
for _ in range(26):
    p = r.random(2) * N; a = r.uniform(0, 6.28)
    for i in range(r.integers(20, 90)): q = p + 9 * np.array([np.cos(a), np.sin(a)]); d.line([tuple(p), tuple(q)], fill=int(255 * min(1, .35 + r.random() * .6)), width=r.integers(1, 4)); p = q; a += r.normal(0, .33)
crack = nd.gaussian_filter(np.asarray(im) / 255., .9)
H = fbm(5, 7, 6) * 58 + h1 * 6.5 + h2 * 2.4 - groove * 11 + pick_ * 2.2 - crack * 15 - clay * 9 + r.normal(0, .5, (N, N)); cav = np.clip((H - nd.gaussian_filter(H, 14)) / 16, -1, 1)
big = fbm(3, 3, 4)[..., None]; c = soft * (.80 + .36 * big) * (1 + .13 * (v1 - .5) + .12 * (v2 - .5))[..., None]; c = c * (1 + .26 * cav)[..., None]; c = c * (1 - .55 * clay[..., None]) + hexc('#5A4840') * .55 * clay[..., None]; c = c * (1 - .5 * crack[..., None])
frost = np.clip(fbm(7, 5, 5) * 4 - 2.35, 0, 1)[..., None]; c = c * (1 - frost * .55) + hexc('#F4EFE8') * frost * .55        # salt grown back over it
run = np.clip(fbm(60, 3, 4) * 3.4 - 2.05, 0, 1)[..., None]; c = c * (1 - run * np.array([.13, .17, .21])); save('salt', c, nd.gaussian_filter(H, .8), .62)
# the floor: salt ground to grit, trodden dark, with chips, boot scuffs and wheel marks
H = fbm(7, 7, 6) * 34; tone = np.zeros((N, N)); m0 = np.zeros((N, N))
for s in np.sort(np.clip(3 * r.random(7000) ** -.50, 3, 30)):
    cx, cy = r.random(2) * N; k = int(s * 1.8) + 3; n = r.integers(5, 8); an = np.sort(r.random(n) * .7 + np.arange(n)) / n * 6.283; ra = s * (.7 + .5 * r.random(n)); t = r.random() * 6.28; sq = .5 + .5 * r.random(); px, py = np.cos(an) * ra, np.sin(an) * ra * sq; px, py = px * np.cos(t) - py * np.sin(t), px * np.sin(t) + py * np.cos(t)
    x0, y0 = int(cx) - k, int(cy) - k
    if x0 < 0 or y0 < 0 or x0 + 2 * k > N or y0 + 2 * k > N: continue
    im = Image.new('L', (4 * k, 4 * k)); ImageDraw.Draw(im).polygon([((a + k) * 2, (b + k) * 2) for a, b in zip(px, py)], fill=255); m = np.asarray(im.resize((2 * k, 2 * k), Image.BOX)) / 255.; sl = (slice(y0, y0 + 2 * k), slice(x0, x0 + 2 * k)); dd = nd.distance_transform_edt(m > .5); a = np.arange(2 * k) - k; H[sl] = H[sl] * (1 - m) + (H[sl].mean() + np.minimum(dd * 1.1, s * .4) + a * r.normal(0, .16) + a[:, None] * r.normal(0, .16)) * m; tone[sl] = tone[sl] * (1 - m) + (r.random() ** 1.6 * .9 + .1) * m; m0[sl] = np.maximum(m0[sl], m)
cav = np.clip((H - nd.gaussian_filter(H, 9)) / 10, -1, 1); c = hexc('#A69C92') * (.62 + .62 * fbm(5, 5, 6))[..., None]; dk = np.clip(fbm(4, 4, 5) * 3.4 - 1.5, 0, 1)[..., None]; c = c * (1 - .42 * dk) + hexc('#5C5048') * .42 * dk; c = c * (1 - m0[..., None] * .7) + (hexc('#8F857C') + (hexc('#EDE5DC') - hexc('#8F857C')) * tone[..., None]) * m0[..., None] * .7
c = c * (1 + .34 * cav + r.normal(0, .035, (N, N)))[..., None]; save('saltfloor', c, nd.gaussian_filter(H + r.normal(0, 1.2, (N, N)), .8), .55)

# steel that has lain outside and burned: old paint, rust eating in from the scratches, dents
H = fbm(4, 4, 6) * 20; ru = np.clip(fbm(6, 6, 6) * 3.6 - 1.55, 0, 1); im = Image.new('L', (N, N)); d = ImageDraw.Draw(im)
for _ in range(420): p = r.random(2) * N; a = r.normal(0, .5) + (1.57 if r.random() < .3 else 0); q = r.exponential(90) + 8; d.line([tuple(p), (p[0] + q * np.cos(a), p[1] + q * np.sin(a))], fill=int(r.uniform(60, 255)), width=1)
scr = nd.gaussian_filter(np.asarray(im) / 255., .7); pits = np.clip(fbm(160, 160, 2) * 5 - 3.0, 0, 1) * ru; streak = np.clip(fbm(50, 3, 4) * 3 - 1.5, 0, 1); c = hexc('#A8A6A0') * (.84 + .3 * fbm(9, 9, 5))[..., None]; c = c * (1 - ru[..., None] * .8) + (hexc('#8A5236') * (.6 + .8 * fbm(30, 30, 4))[..., None]) * ru[..., None] * .8; c = c * (1 - .45 * streak[..., None] * np.array([.6, .85, 1])); c = c + scr[..., None] * .22 * (1 - ru[..., None]); c = c * (1 - .45 * pits[..., None]); H = H - ru * 5 * fbm(40, 40, 4) - pits * 5 - scr * 2.0
save('metal', c[::2, ::2], nd.gaussian_filter(H, 1.2), .8)
# a pit prop, standing: grain running up it, splits, knots
g = fbm(90, 2.2, 4) * .6 + fbm(260, 5, 3) * .4; w = x + .02 * (fbm(3, 3, 3) - .5); sp = np.clip(fbm(46, 1.6, 3) * 6 - 4.1, 0, 1); c = hexc('#BFA684') * (.55 + .75 * g)[..., None]; c = c * (1 - .7 * sp[..., None]); c = c * (.8 + .4 * fbm(4, 4, 4))[..., None]; save('timber', c[::2, ::2], nd.gaussian_filter(g * 16 - sp * 22, .8), .8)
