"""Surface textures for the Malibu houses (stucco, board concrete, wood, stone, clay tile, rock...).
Each is a tileable grey detail map (the colour comes from the material) plus a normal map.
Run: python textures.py <out folder>"""
import sys, os, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as gf, zoom
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
S = 512
R = np.random.default_rng(4)
def noise(sig, seed=None, s=S):
    r = R if seed is None else np.random.default_rng(seed)
    n = gf(r.standard_normal((s, s)), sig, mode='wrap'); n -= n.mean(); return n / (n.std() + 1e-9)
def fbm(base, octs=5):
    o = 0; a = 1; t = 0
    for i in range(octs): o = o + a * noise(base / 2 ** i); t += a; a *= .55
    return o / t
def save(name, shade, height, strength):
    """shade 0..1 (0.5..1 typical), height in arbitrary units -> normal"""
    Image.fromarray((np.clip(shade, 0, 1) * 255).astype(np.uint8)).convert("RGB").save(f"{OUT}/{name}.jpg", quality=90)
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.stack([-dx, dy, np.ones_like(dx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8)).save(f"{OUT}/{name}_n.png")
yy, xx = np.mgrid[0:S, 0:S]
# stucco: fine float marks and faint weathering (2 m tile)
f = noise(1.6) * .6 + noise(4) * .5; save("stucco", .94 + .018 * noise(40) + .012 * f, f, .22)
# board-formed concrete: horizontal boards, tie holes (2.4 m)
b = 12; row = yy * b // S; inr = (yy * b % S) / S
tone = np.random.default_rng(2).normal(0, 1, b)[row]
grain = gf(np.random.default_rng(3).standard_normal((S, S)), (1.0, 22), mode='wrap'); grain /= grain.std()
seam = np.minimum(inr, 1 - inr) < .035
h = tone * .5 + grain * .25 + noise(2) * .15 - seam * 2.2
sh = .84 + .03 * tone + .022 * grain + .03 * noise(30) - seam * .16
for cx in (128, 384):
    for cy in (150, 406):
        d = np.hypot(xx - cx, yy - cy); h = h - (d < 6) * 3; sh = sh - (d < 6) * .35
save("boardcrete", sh, h, .35)
# wood boards (2 m; 14 boards running along u)
def boards(name, n, gap, seed, st, contrast=.07):
    r = np.random.default_rng(seed); row = yy * n // S; inr = (yy * n % S) / S
    tone = r.normal(0, 1, n)[row]
    g = gf(r.standard_normal((S, S)), (.8, 34), mode='wrap'); g /= g.std()
    g2 = gf(r.standard_normal((S, S)), (3, 60), mode='wrap'); g2 /= g2.std()
    seam = np.minimum(inr, 1 - inr) < gap
    save(name, .86 + contrast * tone + .045 * g + .05 * g2 - seam * .5, g * .18 + tone * .12 - seam * 3, st)
boards("wood", 14, .05, 8, .5)
boards("deck", 12, .045, 9, .5, .05)
# lap siding / shingles
n = 12; row = yy * n // S; inr = (yy * n % S) / S
save("siding", .93 - .28 * (inr > .93) + .015 * noise(6), inr * 5 + noise(2) * .1, .35)
n = 14; row = yy * n // S; inr = (yy * n % S) / S; k = 18
off = np.random.default_rng(5).random(n)[row]; col = ((xx / S * k + off) % k).astype(int); inc = (xx / S * k + off) % 1
tone = np.random.default_rng(6).normal(0, 1, (n, k + 1))[row, col]
edge = (inc < .06) | (inr > .92)
save("shingle", .84 + .075 * tone - .34 * edge + .03 * noise(3), inr * 4 + tone * .5 - edge * 2, .35)
# stacked ledger stone
def stone():
    H = np.zeros((S, S)); T = np.ones((S, S)); r = np.random.default_rng(12); y = 0
    while y < S:
        hh = int(r.integers(20, 40)); hh = S - y if S - y - hh < 18 else hh
        x = int(r.integers(0, 60)); x0 = x
        while x < x0 + S:
            w = int(r.integers(50, 150)); w = min(w, x0 + S - x); w = x0 + S - x if x0 + S - x - w < 40 else w
            t = r.normal(.8, .085); hgt = r.uniform(1, 4)
            ix = np.arange(x + 2, x + w - 2) % S
            T[np.ix_(range(y + 2, y + hh - 2), ix)] = t; H[np.ix_(range(y + 2, y + hh - 2), ix)] = hgt
            T[np.ix_(range(y, y + 2), np.arange(x, x + w) % S)] = .4; T[np.ix_(range(y + hh - 2, y + hh), np.arange(x, x + w) % S)] = .4
            T[np.ix_(range(y, y + hh), np.r_[x:x + 2, x + w - 2:x + w] % S)] = .4
            x += w
        y += hh
    return T, H
T, H = stone(); nn = noise(3) * .5 + noise(8) * .6
save("stone", T + .035 * nn, gf(H, .8, mode='wrap') + nn * .4, .4)
# clay barrel tile (2 m wide: 8 barrels, 6 courses)
u = (xx / S * 8) % 1; v = (yy / S * 6) % 1; ci = (xx * 8 // S); ri = (yy * 6 // S)
bar = np.sqrt(np.clip(1 - (u * 2 - 1) ** 2, 0, 1)); tone = np.random.default_rng(3).normal(0, 1, (6, 8))[ri, ci]
save("tile", .6 + .33 * bar + .055 * tone - .3 * (v > .93) + .03 * noise(5), bar * 9 + v * 4, .45)
# rock / sandstone strata
st = fbm(26); wav = yy / S * 2 * np.pi * 9 + 1.4 * noise(50) * 1.2
h = st * 1.4 + np.sin(wav) * .55 + fbm(6, 4) * .7
save("rock", .74 + .075 * fbm(30) + .06 * np.sin(wav) + .06 * fbm(5, 4) - .10 * (gf(np.abs(noise(16)), 1) < .06), h, 1.6)
# marble / terrazzo
v1 = np.abs(fbm(34, 5)); save("marble", .97 - .16 * np.exp(-v1 * 16) + .01 * noise(20), np.zeros((S, S)), 0)
# large pavers
g = (np.minimum(xx % 256, 255 - xx % 256) < 3) | (np.minimum(yy % 256, 255 - yy % 256) < 3)
save("paver", .88 + .02 * noise(3) + .03 * noise(25) - .3 * g, -2.0 * g + .1 * noise(2), .4)
# leaves (hedge)
T = np.zeros((S, S)); H = np.zeros((S, S)); r = np.random.default_rng(8)
for i in range(2600):
    cx, cy = r.integers(0, S, 2); a = r.uniform(0, np.pi); L = r.uniform(9, 17); W = L * .42; t = .35 + .6 * i / 2600 + r.normal(0, .06)
    q = np.arange(-18, 19); X, Y = np.meshgrid(q, q); U = X * np.cos(a) + Y * np.sin(a); V = -X * np.sin(a) + Y * np.cos(a)
    m = (U / L) ** 2 + (V / W) ** 2 < 1; ys = (cy + Y[m]) % S; xs = (cx + X[m]) % S
    T[ys, xs] = t - .1 * (np.abs(V[m]) < 1); H[ys, xs] = i / 260 + V[m] / W
save("leaf", T, H, .25)
# sand
rip = np.sin((yy / S * 2 * np.pi * 14) + 1.6 * noise(28)); save("sand", .93 + .016 * rip + .03 * noise(1) + .03 * noise(50), rip * .7 + noise(1) * .4, .35)
print(sorted(os.listdir(OUT)))

# sea foam: a ragged bright front (top of the picture) breaking up into lace behind it; the alpha is the shape
r = np.random.default_rng(12); H2 = 256
def fn(sx, sy):
    n = gf(r.standard_normal((H2, S)), (sy, sx), mode='wrap'); return n / n.std()
v = 1 - np.mgrid[0:H2, 0:S][0] / H2
cells = 1 - np.minimum(np.abs(fn(9, 7)), np.abs(fn(6, 5))) * 2.6; edge = .9 + .045 * fn(26, 60) + .02 * fn(6, 30)
a = np.clip(cells, 0, 1) * np.clip(v * 1.5, 0, 1) + np.clip((v - edge + .3) * 3.2, 0, 1) * (.8 + .15 * fn(3, 3)); a *= np.clip((edge - v) * 22, 0, 1) * np.clip(v * 7, 0, 1)
Image.fromarray(np.dstack([np.full((H2, S, 3), 255, np.uint8), (np.clip(a, 0, 1) * 255).astype(np.uint8)])).save(f"{OUT}/foam.png")
