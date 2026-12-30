"""The broken ground under the rubble and in the alleys: earth, grit and chips of every size, none of them round.
    python3 gravel.py TILES     # rewrites TILES/dirt_c.png and dirt_n.png, as bright on average as the ones it replaces"""
import sys, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
N = 1024; S = 2; T = sys.argv[1]; r = np.random.default_rng(7)
def fbm(sc, oct=6, ro=.55):
    out = np.zeros((N, N)); a = 1
    for _ in range(oct):
        k = int(sc) + 3; g = r.random((k, k)); out += a * nd.zoom(g, (N / (k - 3)) , order=3, mode='mirror')[:N, :N]; sc *= 2; a *= ro
        if sc > 400: break
    out -= out.min(); return out / out.max()
H = fbm(5) * 26 + fbm(60, 3) * 7; tone = np.zeros((N, N)); mask = np.zeros((N, N))
sizes = np.clip(2.1 * r.random(5200) ** -.52, 2, 25); sizes.sort()
where = fbm(4, 3)                                                # chips gather in drifts
yy, xx = np.mgrid[0:N, 0:N]
for s in sizes:
    for _ in range(4):
        x, y = r.random(2) * N
        if where[int(y), int(x)] > r.random() * .9: break
    k = int(s * 1.9) + 3; n = r.integers(5, 8); an = np.sort(r.random(n) * .7 + np.arange(n)) / n * 2 * np.pi; ra = s * (.72 + .5 * r.random(n)); sq = .5 + .5 * r.random(); tu = r.random() * 6.28
    px, py = np.cos(an) * ra, np.sin(an) * ra * sq; px, py = px * np.cos(tu) - py * np.sin(tu), px * np.sin(tu) + py * np.cos(tu)
    im = Image.new('L', (2 * k * S, 2 * k * S)); ImageDraw.Draw(im).polygon([((a + k) * S, (b + k) * S) for a, b in zip(px, py)], fill=255); m = np.asarray(im.resize((2 * k, 2 * k), Image.BOX)) / 255.
    x0, y0 = int(x) - k, int(y) - k; a0, b0 = max(0, -x0), max(0, -y0); a1, b1 = min(2 * k, N - x0), min(2 * k, N - y0)
    if a1 <= a0 or b1 <= b0: continue
    sl = (slice(y0 + b0, y0 + b1), slice(x0 + a0, x0 + a1)); m = m[b0:b1, a0:a1]; d = nd.distance_transform_edt(m > .5); tilt = ((np.arange(a0, a1) - k) * r.normal(0, .22) + (np.arange(b0, b1) - k)[:, None] * r.normal(0, .22))
    h = H[sl] * .35 + np.median(H[sl]) * .65 + np.minimum(d * 1.3, s * .55) + tilt; H[sl] = H[sl] * (1 - m) + h * m; tone[sl] = tone[sl] * (1 - m) + (r.normal(0, .17) + .10) * m; mask[sl] = np.maximum(mask[sl] * (1 - m * .5), m)
cav = np.clip((H - nd.gaussian_filter(H, 7)) / 9, -1, 1); grit = r.normal(0, 1, (N, N)); grit = nd.gaussian_filter(grit, .7) * 1.6
earth = np.array([.150, .098, .058]) * (.72 + .56 * fbm(6))[..., None]; pale = np.array([.215, .178, .135]); c = earth + (pale - earth) * (np.clip(fbm(9) * 1.8 - .8, 0, 1) * .6)[..., None]
st = pale * (1 + 1.1 * tone)[..., None] * np.stack([1 + .05 * tone * 0, 1 + 0 * tone, 1 + 0 * tone], 2); c = c * (1 - mask[..., None] * .75) + st * mask[..., None] * .75
c = c * (1 + .42 * cav + .07 * grit)[..., None]
old = np.asarray(Image.open(T + '/dirt_c.png').convert('RGB')).astype('f') / 255; lin = lambda v: np.where(v <= .04045, v / 12.92, ((v + .055) / 1.055) ** 2.4)
c = np.clip(c, 0, 1); c *= lin(old).reshape(-1, 3).mean(0) / c.reshape(-1, 3).mean(0); c = np.clip(c, 0, 1); out = np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
Image.fromarray((out * 255 + .5).astype('uint8')).save(T + '/dirt_c.png')
H2 = nd.gaussian_filter(H + grit * .5, .8); on = Image.open(T + '/dirt_n.png'); gy, gx = np.gradient(H2); n = np.stack([-gx * .8, gy * .8, np.ones_like(gx)], 2); n /= np.linalg.norm(n, axis=2)[..., None]
Image.fromarray(((n * .5 + .5) * 255 + .5).astype('uint8')).resize(on.size, Image.BOX).save(T + '/dirt_n.png')
