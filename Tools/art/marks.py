"""Draws the shared picture every bullet mark comes from (Resources/PocketPet/Tex/marks.png, 512x512) and the
shape a pool of blood spreads by (bloodpool.png). Run: python3 Tools/art/marks.py [out folder]

marks.png, from the top left:
  row 1  four chips in concrete, brick or stone   (128 px each; grey 0.5 = leave the wall alone, darker or lighter = shade it)
  row 2  four holes through sheet metal            (the same shading rule)
  below left   cracked glass, 256 px               (white cracks, see-through between them)
  below right  four muzzle flashes, 128 px each    (glow color on black)
"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter

out = sys.argv[1] if len(sys.argv) > 1 else 'Unity/PocketPetWorld/Assets/Resources/PocketPet/Tex'
rng = np.random.default_rng(7)

def noise(n, octaves, seed):
    r = np.random.default_rng(seed); a = np.zeros((n, n), 'f'); amp = 1; tot = 0
    for o in octaves:
        g = r.random((o + 1, o + 1)).astype('f')
        a += amp * np.asarray(Image.fromarray(g).resize((n, n), Image.BICUBIC)); tot += amp; amp *= .55
    return a / tot

def ragged(n, ang, k, seed, rough):
    """A radius for every direction: round-ish with teeth."""
    r = np.random.default_rng(seed); f = np.zeros_like(ang)
    for i in (2, 3, 5, 8, 13): f += np.sin(ang * i + r.random() * 6.28) / i ** .7
    return k * (1 + rough * f / 1.6)

def chip(seed):
    n = 256; y, x = np.mgrid[0:n, 0:n] / (n / 2) - 1 + 1 / n; r = np.hypot(x, y); a = np.arctan2(y, x)
    grain = noise(n, (12, 26, 60), seed)
    edge = ragged(n, a, .50, seed, .34) + (grain - .5) * .22; pit = ragged(n, a, .15, seed + 9, .3)
    inside = np.clip((edge - r) * 14, 0, 1)
    depth = np.clip(1 - r / np.maximum(edge, .05), 0, 1) ** .7 + (grain - .5) * .35
    gy, gx = np.gradient(depth); light = np.clip(-gy * 9 - gx * 3, -.35, .35)          # lit from above
    v = .5 + inside * (.13 + light + (grain - .5) * .22)
    v = v * (1 - .55 * np.clip((pit * 1.9 - r) * 6, 0, 1)); v = np.where(r < pit, .05 + .08 * grain, v)
    # hairline cracks running out of it, and a smudge of dust
    im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im); q = np.random.default_rng(seed)
    for _ in range(5):
        t = q.random() * 6.28; p = [n / 2 + np.cos(t) * n * .2, n / 2 + np.sin(t) * n * .2]
        for _ in range(6):
            t += q.normal(0, .45); s = q.uniform(8, 15); e = [p[0] + np.cos(t) * s, p[1] + np.sin(t) * s]; d.line(p + e, 200, 2); p = e
    crack = np.asarray(im.filter(ImageFilter.GaussianBlur(.7)), 'f') / 255 * np.clip((.93 - r) * 5, 0, 1)
    v = v * (1 - crack * .55 * (1 - inside)); dust = np.clip(1 - r / .92, 0, 1) ** 1.6 * .10 * (1 - inside)
    return np.clip(v - dust * (grain * 1.4), 0, 1)

def hole(seed):
    n = 256; y, x = np.mgrid[0:n, 0:n] / (n / 2) - 1 + 1 / n; r = np.hypot(x, y); a = np.arctan2(y, x)
    grain = noise(n, (20, 50, 90), seed); core = ragged(n, a, .20, seed, .12); bare = ragged(n, a, .43, seed + 4, .22) + (grain - .5) * .1
    lit = np.sin(-a) * .5 + .5                                                            # top of the dent dark, bottom bright
    v = np.full((n, n), .5, 'f'); dent = np.clip((.85 - r) / .45, 0, 1); v += dent * (.5 - lit) * .30
    paint = np.clip((bare - r) * 16, 0, 1); v = v * (1 - paint) + paint * (.72 + (grain - .5) * .35 + (.5 - lit) * .3)
    rim = np.clip(1 - np.abs(r - core * 1.18) / .05, 0, 1); v += rim * (.28 - lit * .35)
    return np.clip(np.where(r < core, .02, v), 0, 1)

def cracks():
    n = 512; im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im); q = np.random.default_rng(3); c = n / 2; rays = []
    for i in range(19):
        t = i / 19 * 6.283 + q.normal(0, .09); R = q.uniform(.55, .98) * c; p = (c + np.cos(t) * 14, c + np.sin(t) * 14); pts = [(14, p)]; s = 14
        while s < R:
            s += q.uniform(14, 30); t += q.normal(0, .035); e = (c + np.cos(t) * s, c + np.sin(t) * s)
            d.line(p + e, int(235 * (1 - s / c * .62)), 3 if s < 110 else 2); p = e; pts.append((s, p))
        rays.append(pts)
    at = lambda pts, s: min(pts, key=lambda k: abs(k[0] - s))
    for s in (26, 44, 70, 104, 150, 200):                                                # rings between the rays, each a little off
        for i in range(19):
            if q.random() < .24: continue
            a, b = at(rays[i], s + q.normal(0, 7)), at(rays[(i + 1) % 19], s + q.normal(0, 7))
            if abs(a[0] - s) < 24 and abs(b[0] - s) < 24: d.line(a[1] + b[1], int(210 * (1 - s / c * .7)), 2)
    y, x = np.mgrid[0:n, 0:n] - c; r = np.hypot(x, y); g = noise(n, (30, 80, 170), 5)
    al = np.asarray(im, 'f') / 255; frost = np.clip(1 - r / 62, 0, 1) * (.55 + g * .6); al = np.maximum(al, np.clip(frost, 0, 1) * .85)
    dark = r < 11 + g * 5; rgb = np.where(dark, .02, .92); al = np.where(dark, .95, al)
    return rgb, al

def flash(seed):
    n = 256; y, x = np.mgrid[0:n, 0:n] / (n / 2) - 1 + 1 / n; r = np.hypot(x, y); a = np.arctan2(y, x); q = np.random.default_rng(seed); arms = np.zeros((n, n))
    k = 5 + seed % 3; off = q.random() * 6.28
    for i in range(k):
        t = off + i * 6.283 / k + q.normal(0, .16); L = q.uniform(.55, .95); da = np.abs((a - t + np.pi) % (2 * np.pi) - np.pi)
        arms = np.maximum(arms, np.clip(1 - r / L, 0, 1) ** .8 * np.exp(-(da * r / (.045 + .07 * (1 - r / L).clip(0))) ** 2))
    core = np.exp(-(r / .2) ** 2); smoke = noise(n, (6, 14, 30), seed); v = np.clip(arms * (.6 + smoke * .7) + core * 1.2, 0, 1.4) * np.clip((1 - r) * 6, 0, 1)
    return np.stack([np.clip(v * 1.15, 0, 1), np.clip(v ** 1.35 * .86, 0, 1), np.clip(v ** 2.4 * .6, 0, 1)], -1)

half = lambda a: np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype('u1')).resize((a.shape[1] // 2, a.shape[0] // 2), Image.LANCZOS))
A = np.zeros((512, 512, 4), 'u1'); A[..., 3] = 255
for i in range(4):
    A[0:128, i * 128:i * 128 + 128, :3] = half(chip(11 + i * 5))[..., None]; A[128:256, i * 128:i * 128 + 128, :3] = half(hole(41 + i * 3))[..., None]
    A[256 + i // 2 * 128:384 + i // 2 * 128, 256 + i % 2 * 128:384 + i % 2 * 128, :3] = half(flash(3 + i))
c, al = cracks(); A[256:, :256, :3] = half(c)[..., None]; A[256:, :256, 3] = half(al)
Image.fromarray(A, 'RGBA').save(out + '/marks.png')

# The pool: how long until the blood gets there (dark = first). Lobes and fingers, never a circle.
n = 256; y, x = np.mgrid[0:n, 0:n] / (n / 2) - 1 + 1 / n
warp = noise(n, (4, 9, 20), 21) - .5; warp2 = noise(n, (4, 9, 20), 22) - .5
f = np.full((n, n), 9.)
for cx, cy, s, late in ((0, 0, .62, 0), (.34, -.12, .42, .12), (-.27, .24, .46, .08), (.08, .42, .30, .25), (-.42, -.22, .26, .32), (.5, .22, .22, .4)):
    f = np.minimum(f, np.hypot(x + warp * .5 - cx, y + warp2 * .5 - cy) / s * .78 + late)
f = np.maximum(f, np.clip((np.hypot(x, y) - .8) * 6, 0, 2)); Image.fromarray((np.clip(f * .8 + .02, 0, 1) * 255).astype('u1')).save(out + '/bloodpool.png')
