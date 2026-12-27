"""Bakes the game's real-looking surfaces: tiling color, bump and shine maps, all drawn from scratch.

    python bake.py OUT_DIR [name ...]

Every surface is one square that repeats without a seam. A function per surface returns its color,
its height (in meters, so bumps are the right depth for its real size) and how shiny it is; the
rest (normals, soft shading in the cracks, saving) is shared. Colors are near neutral where the
game tints them. Writes name_c.jpg (color), name_n.jpg (normal), name_m.png (R metal, G shading,
A shine) and prints the C# table of sizes and average colors for Surf.cs.
"""
import sys, os
import numpy as np
from scipy import ndimage as nd
from scipy.spatial import cKDTree
from PIL import Image

S = 1024
Y, X = np.mgrid[0:S, 0:S].astype(np.float32) / S      # Y goes down the image


# ---------- Building blocks (all wrap at the edges) ----------

def norm(a):
    lo, hi = np.percentile(a, [0.5, 99.5])
    return np.clip((a - lo) / (hi - lo + 1e-9), 0, 1).astype(np.float32)


def noise(seed, lo, hi, beta=1.0, sx=1.0, sy=1.0):
    """Cloudy noise with features between lo and hi per tile; sx/sy stretch it along an axis."""
    r = np.random.default_rng(seed)
    f = np.fft.rfft2(r.standard_normal((S, S)))
    fy = np.fft.fftfreq(S)[:, None] * S * sy
    fx = np.fft.rfftfreq(S)[None, :] * S * sx
    k = np.sqrt(fx * fx + fy * fy)
    amp = np.where((k >= lo) & (k <= hi), 1 / np.maximum(k, 1e-6) ** beta, 0)
    return norm(np.fft.irfft2(f * amp, s=(S, S)))


def warp(a, seed, amount, lo=2, hi=12):
    dx, dy = noise(seed, lo, hi, 1.5) - .5, noise(seed + 1, lo, hi, 1.5) - .5
    return nd.map_coordinates(a, [Y * S + dy * amount * S, X * S + dx * amount * S], order=1, mode='grid-wrap')


def cells(seed, n, jitter=1.0, aspect=1.0):
    """Voronoi: distance to the nearest and second point, and which one."""
    r = np.random.default_rng(seed)
    if jitter >= 1:
        p = r.random((n, 2))
    else:
        g = int(round(n ** .5)); a, b = np.mgrid[0:g, 0:g]
        p = (np.stack([a.ravel(), b.ravel()], 1) + .5 + (r.random((g * g, 2)) - .5) * jitter) / g
    p = p % 1.0
    p[:, 1] *= aspect
    d, i = cKDTree(p, boxsize=[1, aspect]).query(np.stack([Y.ravel(), (X * aspect).ravel()], 1), k=2, workers=-1)
    return d[:, 0].reshape(S, S).astype(np.float32), d[:, 1].reshape(S, S).astype(np.float32), i[:, 0].reshape(S, S)


def blur(a, px): return nd.gaussian_filter(a, px, mode='wrap')
def smooth(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t):
    t = np.asarray(t)
    if np.ndim(a) == 3 or np.ndim(b) == 3 or np.size(a) == 3 and np.ndim(a) == 1: t = t[..., None]
    return a * (1 - t) + b * t
def rgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)
def flat(h): return np.broadcast_to(rgb(h), (S, S, 3)).copy()
def pick(ids, seed, lo, hi):
    r = np.random.default_rng(seed); t = (lo + r.random(8192) * (hi - lo)).astype(np.float32); return t[ids % 8192]


def bricks(cols, rows, gap, shift=.5, wob=.0, seed=1, bevel=.35):
    """Laid units: 0..1 height that rounds off into the joints, and an id per unit. gap is in tile widths."""
    x, y = X, Y
    if wob > 0: x, y = X + (noise(seed, 8, 60, 1) - .5) * wob, Y + (noise(seed + 1, 8, 60, 1) - .5) * wob
    row = np.floor(y * rows).astype(int)
    u = x * cols + (row % 2) * shift
    col = np.floor(u).astype(int)
    fx, fy = u - col, y * rows - row
    ex = np.minimum(fx, 1 - fx) / cols; ey = np.minimum(fy, 1 - fy) / rows
    e = np.minimum(ex, ey)
    return smooth(e, gap * .5, gap * .5 + gap * bevel * 2), (row % rows) * 97 + (col % cols) * 13 + 5, fx, fy


def cracks(seed, n, width):
    a, b, _ = cells(seed, n)
    line = warp(b - a, seed + 7, .05, 3, 40)
    keep = smooth(noise(seed + 9, 1, 4, 1), .5, .7)
    return (1 - smooth(line, 0, width)) * keep


# ---------- The surfaces: return color, height in meters, shine 0..1, metal 0..1 ----------

def asphalt():      # 4 m of worn road: stones in tar, polished wheel paths, sealed cracks
    d, _, i = cells(1, 60000)
    stone = pick(i, 2, 0, 1); bump = 1 - smooth(d, 0, .0042)
    n = noise(3, 1, 8, 1.2); fine = noise(4, 60, 500, .3)
    c = mix(rgb('#3b3b3d'), rgb('#77756f'), stone ** 2.2 * .75 * bump)
    c = c * (.82 + .3 * n + .16 * (fine - .5))[..., None]
    cr = cracks(11, 14, .004); seal = smooth(blur(cracks(21, 5, .012), 1.5), .2, .6)
    c = mix(c, rgb('#1e1d1d'), np.maximum(cr * .85, seal * .8))
    oil = smooth(noise(8, 2, 14, 1.4), .74, .95); c = c * (1 - .3 * oil)[..., None]
    h = bump * (.35 + .65 * stone) * .0032 * (1 - seal) - cr * .006 + seal * .002 + n * .006
    return c, h, .16 + .1 * stone * bump + .28 * seal + .2 * oil, 0


def paving():       # 3 m of sidewalk: four slabs, tooled edges, broom marks, gum and stains
    g, i, fx, fy = bricks(2, 2, .004, 0, .0008, 5)
    edge = smooth(np.minimum(np.minimum(fx, 1 - fx), np.minimum(fy, 1 - fy)), .012, .03)
    broom = noise(6, 60, 420, .4, sx=.08); n = noise(7, 2, 30, 1.1); pits = smooth(noise(8, 90, 400, .2), .83, .93)
    c = flat('#b7b2a8') * (.84 + .2 * n + pick(i, 9, -.05, .05) + .06 * (broom - .5))[..., None]
    stain = smooth(noise(10, 1, 9, 1.3), .62, .95); c *= (1 - .2 * stain)[..., None]
    d, _, k = cells(12, 46); gum = (1 - smooth(warp(d, 14, .01, 6, 40), .005, .008)) * (pick(k, 13, 0, 1) > .45)
    c = mix(c, rgb('#5e5a56'), gum * .7); cr = cracks(31, 7, .0028)
    c = mix(c, rgb('#4f4b45'), np.maximum(cr * .8, (1 - g) * .8)); c *= (1 - .22 * pits)[..., None]
    h = g * .008 + edge * .0012 + broom * .0007 * edge - pits * .0012 - cr * .004 + n * .002
    return c, h, .2 + .08 * stain - .06 * pits, 0


def concrete():     # 4 m of poured wall: board seams, tie holes, bubbles, water streaks
    n = noise(1, 1, 24, 1.2); fine = noise(2, 40, 400, .5); pores = smooth(noise(3, 60, 260, .1), .86, .95)
    fx, fy = (X * 2) % 1, (Y * 2) % 1
    seam = 1 - smooth(np.minimum(np.minimum(fx, 1 - fx), np.minimum(fy, 1 - fy)), .0015, .006)
    hole = 1 - smooth(np.hypot(np.minimum(np.abs(fx - .2), np.abs(fx - .8)), np.minimum(np.abs(fy - .22), np.abs(fy - .78))), .012, .016)
    streak = smooth(noise(5, 3, 120, .9, sy=9), .55, .95) * smooth(noise(6, 1, 5, 1), .3, .8)
    c = flat('#aaa69e') * (.82 + .24 * n + .07 * (fine - .5) - .16 * streak)[..., None]
    c = mix(c, rgb('#55524d'), np.clip(seam * .55 + hole * .8 + pores * .45, 0, 1))
    return c, -seam * .003 - hole * .02 - pores * .002 + n * .003 + fine * .0004, .2 + .08 * n, 0


def brick():        # 2 m of running bond, 9 across and 26 courses
    g, i, fx, fy = bricks(9, 26, .0052, .5, .0016, 3)
    n = noise(4, 6, 80, .8); fine = noise(5, 80, 500, .3); chip = smooth(noise(6, 14, 120, .7), .8, .92)
    tone = pick(i, 7, 0, 1); dark = pick(i, 8, 0, 1) > .88
    c = mix(rgb('#b8705a'), rgb('#94503f'), tone); c = mix(c, rgb('#5d4038'), dark * .7)
    c = c * (.78 + .3 * n + .2 * (fine - .5))[..., None]
    m = flat('#b5aca0') * (.8 + .3 * noise(9, 30, 400, .5))[..., None]
    soot = smooth(noise(12, 1, 6, 1.2), .5, 1); lime = smooth(noise(13, 2, 20, 1.1), .78, 1)
    c = mix(m, c, g); c = mix(c, rgb('#d8d0c6'), lime * .35 * g) * (1 - .2 * soot)[..., None]
    h = g * (.0075 + pick(i, 10, -.0014, .0014) - chip * .003 + n * .0016) + (1 - g) * fine * .0012 + fine * .0005
    return c, h, .14 + .1 * g * (1 - n), 0


def stucco():       # 3 m of sand-finish render with trowel sweeps and hairlines
    sand = noise(1, 120, 500, .1); lump = noise(2, 30, 160, .7); sweep = warp(noise(3, 6, 50, 1, sx=.35), 4, .12)
    n = noise(5, 1, 8, 1.2); streak = smooth(noise(6, 3, 90, 1, sy=8), .62, 1) * .5; cr = cracks(41, 6, .0022)
    c = flat('#d9d4cb') * (.88 + .1 * n + .06 * (lump - .5) + .05 * (sand - .5) - .11 * streak)[..., None]
    c = mix(c, rgb('#8d867b'), cr * .55)
    return c, sand * .0015 + lump * .0024 + sweep * .003 - cr * .002, .1 + .05 * n, 0


def plaster():      # 2 m of rolled wall paint
    roll = noise(1, 70, 330, .2); wave = noise(2, 2, 10, 1.3)
    return flat('#dedbd6') * (.95 + .04 * wave + .025 * (roll - .5))[..., None], roll * .0005 + wave * .002, .2 + .05 * roll, 0


def grain(seed, knots=5):
    """Wood running along x: rings bent around knots, pores, soft bands."""
    v = Y + (noise(seed, 2, 9, 1.6, sx=4) - .5) * .06
    r = np.random.default_rng(seed + 3); pull = np.zeros_like(v); dark = np.zeros_like(v)
    for _ in range(knots):
        kx, ky, w = r.random(), r.random(), .006 + r.random() * .008
        dx = (X - kx + .5) % 1 - .5; dy = (Y - ky + .5) % 1 - .5
        e = np.exp(-((dx / (w * 5)) ** 2 + (dy / (w * 2.4)) ** 2)); pull += e * dy * 1.1; dark = np.maximum(dark, np.exp(-((dx / (w * 1.5)) ** 2 + (dy / w) ** 2)))
    ring = noise(seed + 1, 8, 260, .55, sx=26)
    ring = nd.map_coordinates(ring, [((v - pull) * S), X * S], order=1, mode='grid-wrap')
    pores = smooth(noise(seed + 2, 60, 512, .1, sx=22), .74, .9)
    return ring, pores, dark


def planks():       # 2 m of floor: ten boards, end joints, satin varnish
    rows = 10; r = np.random.default_rng(6); off = r.random(rows); row = np.floor(Y * rows).astype(int) % rows
    fy = Y * rows % 1; u = (X + off[row]) * 1.0; u2 = (u * 2) % 1; seg = np.floor(u * 2).astype(int) % 2
    i = row * 31 + seg * 7; ring, pores, knot = grain(8, 9)
    sh = pick(i, 9, 0, 1); shift = (pick(i, 10, 0, S)).astype(int)
    yy = (np.arange(S)[:, None] + shift) % S; ring, pores, knot = (a[yy, np.arange(S)[None, :]] for a in (ring, pores, knot))
    gap = np.minimum(smooth(np.minimum(fy, 1 - fy) / rows, .0006, .0024), smooth(np.minimum(u2, 1 - u2) / 2, .0005, .0018))
    c = mix(rgb('#c9ab86'), rgb('#94714f'), ring * .8) * (.82 + .3 * sh)[..., None]
    c = mix(c, rgb('#6b4c33'), np.clip(pores * .35 + knot * .8, 0, 1)); c = mix(rgb('#33241a') + 0 * c, c, gap)
    return c, gap * .003 + pick(i, 11, 0, .0004) - pores * .0003 + ring * .0002, (.52 + .12 * noise(12, 2, 30, 1) - .15 * pores) * (.3 + .7 * gap), 0


def siding():       # 2 m of painted clapboard: ten lapped boards with old brush marks
    rows = 10; fy = Y * rows % 1; row = np.floor(Y * rows).astype(int)
    brush = noise(2, 30, 500, .3, sx=18); n = noise(3, 2, 20, 1.2); peel = smooth(noise(4, 10, 120, .8), .9, .97) * smooth(fy, .55, .95)
    lap = smooth(fy, .0, .05)
    c = flat('#dcdad5') * (.9 + .08 * n + .05 * (brush - .5) + pick(row % rows, 5, -.03, .03))[..., None] * (.55 + .45 * lap)[..., None]
    c = mix(c, rgb('#9a8b78'), peel * .8)
    return c, fy * .013 + brush * .0003 - peel * .0006, .28 + .08 * n - .15 * peel, 0


def tile():         # 1.2 m: eight by eight glazed tiles
    g, i, fx, fy = bricks(8, 8, .004, 0, .0002, 3, .6)
    n = noise(4, 2, 20, 1.2); c = flat('#e6e4df') * (.92 + pick(i, 5, -.035, .035) + .06 * n)[..., None]
    c = mix(flat('#a9a39a') * (.85 + .25 * noise(6, 40, 400, .4))[..., None], c, g)
    dome = 1 - ((fx - .5) ** 4 + (fy - .5) ** 4) * 1.5
    return c, g * (.0022 + dome * .0008) + n * .0006, .18 + g * (.66 + .08 * n), 0


def mosaic():       # half a meter of small entry hexagons
    nx, ny = 16, 18; q = X * nx; r = Y * ny
    best = np.full((S, S), 9., np.float32); sec = best.copy(); ids = np.zeros((S, S), int)
    row0 = np.floor(r).astype(int)
    for dr in (-1, 0, 1):
        rr = row0 + dr; sh = (rr % 2) * .5; cc = np.floor(q - sh)
        for dc in (0, 1):
            cx, cy = cc + dc + sh, rr + .5; px, py = q - cx, (r - cy) * nx / ny * (ny / nx) * (1.1547 * .75) * 1.0
            d = np.maximum(np.abs(px), np.abs(px) * .5 + np.abs(py) * .866)
            m = d < best; sec = np.where(m, best, np.minimum(sec, d)); best = np.where(m, d, best); ids = np.where(m, (rr % ny) * 61 + ((cc + dc) % nx).astype(int) * 7, ids)
    g = smooth(sec - best, .05, .14); black = ids % 5 == 0
    c = mix(flat('#e3dfd6'), rgb('#33353a'), black * 1.) * (.92 + pick(ids, 3, -.05, .05))[..., None]
    return mix(flat('#8c867c'), c, g), g * .0014, .2 + g * .5, 0


def weave():        # quarter meter of upholstery / canvas
    n = 64; u, v = X * n, Y * n; over = (np.floor(u) + np.floor(v)) % 2 == 0
    fu, fv = np.abs(u % 1 - .5) * 2, np.abs(v % 1 - .5) * 2
    warpT = np.sqrt(1 - fu ** 2 * .96); weft = np.sqrt(1 - fv ** 2 * .96)
    h = np.where(over, warpT * (1 - .35 * fv ** 2), weft * (1 - .35 * fu ** 2))
    fuzz = noise(3, 100, 512, .1); n2 = noise(4, 2, 40, 1)
    return flat('#d2cec6') * (.6 + .36 * h + .12 * (fuzz - .5) + .08 * n2)[..., None], h * .0011 + fuzz * .0002, .08 + .05 * h, 0


def carpet():       # one meter of cut pile
    d, d2, i = cells(1, 26000); t = 1 - smooth(d, 0, .0065); n = noise(3, 2, 14, 1.2); lean = noise(4, 20, 120, .7)
    return flat('#d0cbc3') * (.5 + .4 * t + .13 * n + pick(i, 5, -.06, .06) + .1 * (lean - .5))[..., None], t * .004 + lean * .002, .03 + .03 * t, 0


def brushed():      # one meter of brushed steel, scuffed
    b = noise(1, 60, 512, .1, sx=60); n = noise(2, 1, 12, 1.2); s = smooth(noise(3, 30, 400, .3, sx=.15, sy=5), .9, .97)
    return flat('#c9cacc') * (.86 + .1 * b + .08 * n)[..., None], b * .00008 - s * .0002, .62 + .12 * n - .1 * b - .1 * s, 1


def corrugated():   # two meters of ribbed sheet with screws and a little rust
    w = .5 + .5 * np.sin(X * 2 * np.pi * 16); n = noise(2, 1, 20, 1.2); st = smooth(noise(3, 4, 90, 1, sy=9), .66, 1)
    fx, fy = (X * 8 + .25) % 1 - .5, (Y * 2 + .5) % 1 - .5; dd = np.hypot(fx / 8, fy / 2); screw = 1 - smooth(dd, .0032, .0044)
    seam = 1 - smooth(np.abs(fy + .08) / 2, .0008, .002); rust = np.clip(st * .8 + (1 - smooth(dd, .004, .016)) * .5, 0, 1) * smooth(noise(5, 10, 200, .7), .35, .8)
    c = flat('#c4c7c9') * (.8 + .1 * w + .14 * n)[..., None]; c = mix(c, rgb('#8a5230'), rust * .75) * (1 - .4 * seam)[..., None]
    return c, w * .017 + screw * .004 - seam * .003, .55 - .3 * rust + .08 * n, np.clip(.85 - rust, 0, 1)


def shingle():      # two meters of asphalt roof shingles
    g, i, fx, fy = bricks(6, 14, .0028, .5, .0008, 3, .2)
    d, _, k = cells(5, 90000); grit = pick(k, 6, 0, 1); n = noise(7, 1, 10, 1.2)
    c = flat('#8b8782') * (.62 + .28 * grit + pick(i, 8, -.14, .14) + .16 * n)[..., None] * (.45 + .55 * smooth(fy, 0, .1) * (.6 + .4 * g))[..., None]
    return c, fy * .006 + g * .003 + grit * .0007, .1 + .05 * grit, 0


def rooftile():     # two meters of barrel clay tiles: ten columns, six rows
    fx, fy = X * 10 % 1, Y * 6 % 1; i = np.floor(X * 10).astype(int) * 17 + np.floor(Y * 6).astype(int) * 5
    barrel = np.clip(np.sin(fx * np.pi), 0, 1) ** .7; pan = np.where(fx < .68, np.sin(np.clip(fx / .68, 0, 1) * np.pi).clip(0, 1) ** .6, -.45 * np.sin(np.clip((fx - .68) / .32, 0, 1) * np.pi))
    n = noise(3, 4, 60, .9); fine = noise(4, 70, 500, .3); moss = smooth(noise(5, 2, 30, 1), .7, .95) * (1 - barrel)
    c = mix(rgb('#c9775a'), rgb('#a15640'), pick(i, 6, 0, 1)) * (.7 + .22 * n + .12 * (fine - .5) + .16 * np.clip(pan, 0, 1))[..., None] * (.5 + .5 * smooth(fy, 0, .07))[..., None]
    c = mix(c, rgb('#5f6146'), moss * .5)
    return c, pan * .035 + fy * .014 + fine * .0006, .16 + .06 * n, 0


def cobble():       # two meters of small set stones
    d, d2, i = cells(2, 18 * 18, .42); g = smooth(d2 - d, .004, .02); n = noise(4, 20, 200, .6); t = pick(i, 5, 0, 1)
    c = mix(rgb('#8d8881'), rgb('#6a6763'), t) * (.78 + .3 * n + pick(i, 6, -.1, .1))[..., None]
    c = mix(flat('#4b463f') * (.8 + .4 * noise(7, 60, 400, .4))[..., None], c, g); dome = np.sqrt(np.clip(1 - (d / .036) ** 2, 0, 1))
    return c, g * (.008 + .007 * dome + pick(i, 8, 0, .003)) + n * .0015, .16 + .26 * g * dome * (1 - .4 * n), 0


def slabs():        # three meters of honed stone in a running bond
    g, i, fx, fy = bricks(3, 5, .0022, .5, .0004, 3)
    n = noise(4, 1, 30, 1.2); vein = 1 - smooth(np.abs(warp(noise(5, 1, 8, 1.4, sy=2.2), 6, .06) - .5), 0, .03); pit = smooth(noise(7, 40, 240, .3, sx=.4), .87, .95)
    c = flat('#cdc4b3') * (.84 + .16 * n + pick(i, 8, -.06, .06))[..., None]; c = mix(c, rgb('#a89a84'), np.clip(vein * .35 + pit * .5, 0, 1)); c = mix(rgb('#7c7467') + 0 * c, c, g)
    return c, g * .003 - pit * .0015 + n * .0006, .24 + .24 * g * (1 - pit), 0


def ashlar():       # three meters of cut stone wall blocks
    g, i, fx, fy = bricks(4, 8, .0045, .5, .001, 3, .8)
    n = noise(4, 3, 60, 1); fine = noise(5, 50, 500, .4); chis = noise(6, 40, 260, .3, sx=.3)
    c = flat('#c3b8a4') * (.74 + .22 * n + pick(i, 7, -.08, .08) + .1 * (fine - .5))[..., None]; st = smooth(noise(8, 3, 70, 1, sy=7), .6, 1)
    c = mix(rgb('#8a8173') + 0 * c, c, g) * (1 - .18 * st)[..., None]
    return c, g * (.011 + pick(i, 9, 0, .002)) + n * .004 + chis * .0012, .14 + .06 * n, 0


def sand():         # three meters of wind-rippled beach
    p = Y * 22 + (noise(1, 1, 6, 1.6) - .5) * 5; rip = (.5 + .5 * np.sin(p * 2 * np.pi)) ** 1.4 * smooth(noise(2, 1, 5, 1.2), .15, .6)
    g = noise(3, 200, 512, 0); n = noise(4, 1, 12, 1.3); d, _, k = cells(5, 900); sh = (1 - smooth(d, .002, .0034)) * (pick(k, 6, 0, 1) > .7)
    c = flat('#d9c39c') * (.82 + .12 * n + .1 * rip + .14 * (g - .5))[..., None]; c = mix(c, rgb('#efe6d6'), sh * .7)
    return c, rip * .009 + g * .0009 + n * .012 + sh * .002, .08 + .05 * g, 0


def snow():         # three meters of settled snow
    n = noise(1, 1, 14, 1.7); g = noise(2, 150, 512, .1); spark = smooth(noise(3, 300, 512, 0), .95, .99)
    return np.clip(flat('#e9eef4') * (.93 + .06 * n + .05 * (g - .5))[..., None] + spark[..., None] * .06, 0, 1), n * .05 + g * .0012, .22 + .5 * spark, 0


def terrazzo():     # one meter of polished chips
    d, d2, i = cells(1, 2600); g = smooth(d2 - d, .0015, .004) * (pick(i, 3, 0, 1) > .35); t = pick(i, 2, 0, 1)
    chip = np.where((t < .4)[..., None], rgb('#8f8a83'), np.where((t < .7)[..., None], rgb('#f4f1ea'), np.where((t < .88)[..., None], rgb('#b99a7c'), rgb('#4b4d52'))))
    c = mix(flat('#d9d4ca'), chip, g * .9) * (.95 + .06 * noise(4, 2, 20, 1))[..., None]
    return c, noise(5, 1, 6, 1.5) * .0004, .84 - .05 * g, 0


def marble():       # two meters, veined and polished
    a = warp(noise(1, 1, 10, 1.3), 2, .14); v = 1 - smooth(np.abs(a - .5), 0, .022); v2 = 1 - smooth(np.abs(warp(noise(5, 2, 24, 1.1), 6, .08) - .5), 0, .02)
    c = mix(flat('#eceae6') * (.92 + .08 * noise(7, 1, 12, 1.2))[..., None], rgb('#8c8f96'), np.clip(v * .6 + v2 * .22, 0, 1) * smooth(noise(8, 1, 6, 1), .2, .8))
    return c, noise(9, 1, 5, 1.6) * .0003, .88 - .06 * v, 0


def gravel():       # two meters of loose stone (flat roofs, rail beds)
    d, d2, i = cells(1, 9000); g = smooth(d2 - d, 0, .007); t = pick(i, 2, 0, 1); dome = np.clip(1 - d / .011, 0, 1) ** .6
    c = mix(rgb('#a7a097'), rgb('#77726b'), t) * (.55 + .4 * dome + .16 * (noise(3, 60, 400, .5) - .5))[..., None] * (.55 + .45 * g)[..., None]
    return c, dome * (.007 + .006 * t), .12 + .06 * t, 0


def leather():      # a quarter meter of hide
    d, d2, i = cells(1, 5200); g = smooth(d2 - d, 0, .005); n = noise(2, 1, 12, 1.3)
    return flat('#cfcac3') * (.7 + .2 * g + .12 * n)[..., None], g * .0005 + n * .001, .34 + .16 * g, 0


def marks():        # two meters of old road paint: worn through to the stones
    d, _, i = cells(1, 26000); st = pick(i, 2, 0, 1) * (1 - smooth(d, 0, .006)); wear = noise(3, 4, 90, .9)
    hole = smooth(wear * .75 + st * .4, .74, .9); c = flat('#e4e2da') * (.86 + .14 * noise(4, 2, 20, 1))[..., None]
    return mix(c, rgb('#8a8884'), hole * .75), (1 - hole) * .0012 + st * .002, .3 - .12 * hole, 0


def grass():        # three meters of mown lawn, drawn blade by blade
    r = np.random.default_rng(4); n = noise(1, 1, 14, 1.2); c = flat('#39481f') * (.7 + .5 * noise(2, 30, 300, .6))[..., None]; h = np.zeros((S, S), np.float32)
    dead = noise(5, 2, 24, 1.1)
    for layer in range(7):
        k = 26000; x, y, a = r.random(k) * S, r.random(k) * S, r.random(k) * 2 * np.pi; L = 7 + r.random(k) * 11
        base = np.where((r.random(k) < .12)[:, None], rgb('#a8a060'), rgb('#6d8f35') * (.72 + .55 * r.random(k)[:, None])) * (.62 + .09 * layer)
        bend = (r.random(k) - .5) * .9
        for t in np.linspace(0, 1, 18):
            aa = a + bend * t; ix, iy = (x + np.cos(aa) * L * t).astype(int) % S, (y + np.sin(aa) * L * t).astype(int) % S
            c[iy, ix] = base * (.72 + .5 * t); h[iy, ix] = (layer + t) / 8
    c = np.clip(c * (.82 + .36 * n)[..., None], 0, 1); c = mix(c, c * np.array([1.25, 1.08, .8], np.float32), smooth(dead, .6, 1) * .6)
    return c, blur(h, .6) * .012, .12 + .1 * h, 0


def dirt():         # three meters of packed earth with stones
    n = noise(1, 1, 40, 1.1); g = noise(2, 80, 500, .3); d, d2, i = cells(3, 1500); k = pick(i, 4, 0, 1)
    st = (1 - smooth(d, .003 + k * .005, .005 + k * .006)) * (k > .55)
    c = mix(rgb('#8f7558'), rgb('#675039'), n) * (.84 + .3 * (g - .5) + .1)[..., None]; c = mix(c, flat('#a69c8d') * (.7 + .4 * pick(i, 5, 0, 1))[..., None], st * .85)
    return c, n * .012 + g * .0018 + st * .006, .08 + .08 * st, 0


def water():        # six meters of small crossing waves (only its bumps are used)
    h = 0
    for s, lo, hi, a in ((1, 4, 14, .55), (2, 10, 40, .3), (3, 30, 110, .15)): h = h + noise(s, lo, hi, 1.4, sx=1.5) * a
    return flat('#ffffff'), h * .16, np.full((S, S), .95), 0


def boards():       # two meters of upright painted boards with battens
    n = 8; fx = X * n % 1; col = np.floor(X * n).astype(int); batten = smooth(np.minimum(fx, 1 - fx), .15, .17)
    r = noise(2, 30, 500, .3, sy=18); v = noise(3, 2, 20, 1.2); st = smooth(noise(4, 3, 60, 1, sy=8), .6, 1)
    edge = 1 - smooth(np.abs(np.minimum(fx, 1 - fx) - .16), 0, .018)
    c = flat('#d8d5cf') * (.86 + .1 * v + .09 * (r - .5) + pick(col, 5, -.04, .04) - .1 * st)[..., None] * (1 - .4 * edge)[..., None]
    return c, (1 - batten) * .012 + r * .0006, .18 + .06 * v, 0


def timber():       # one meter of solid wood, grain running along x
    ring, pores, knot = grain(31, 3); n = noise(12, 1, 10, 1.2)
    c = mix(rgb('#cbb08e'), rgb('#9a7854'), ring * .85) * (.86 + .18 * n)[..., None]
    c = mix(c, rgb('#6b4c33'), np.clip(pores * .3 + knot * .7, 0, 1))
    return c, ring * .0003 - pores * .0003, .42 + .1 * n - .12 * pores, 0


def rock():         # 10 m of mountain face: tilted beds of uneven thickness, split into blocks, worn and cracked
    r = np.random.default_rng(5)
    wavy = (noise(1, 1, 5, 1.4) - .5) * .13 + (noise(2, 5, 40, 1.2) - .5) * .035
    y = (Y + wavy) % 1.0
    # The beds: each has its own thickness, how far it stands out, its tone, and where it is split.
    t = np.cumsum(np.concatenate([[0], r.choice([.35, .5, .8, 1.3, 2.2], 17)])); t /= t[-1]
    bed = np.clip(np.searchsorted(t, y.ravel(), 'right') - 1, 0, 16).reshape(S, S)
    thick = np.diff(t)[bed]; v = (y - t[bed]) / thick
    out = r.random(17); tone = r.random(17); count = np.maximum(2, np.round(.42 / np.diff(t) * (.7 + .6 * r.random(17)))).clip(2, 9)
    u = X + (noise(3, 2, 20, 1.2) - .5) * .06 + (v - .5) * thick * .25
    k = u * count[bed] + r.random(17)[bed]; k = k + .22 * np.sin(k * 2 * np.pi + bed * 1.7)
    block = np.floor(k).astype(int) % count[bed].astype(int) + bed * 31; fu = k - np.floor(k)
    du = np.minimum(fu, 1 - fu) / count[bed]; dv = np.minimum(v, 1 - v) * thick
    ragged = (noise(4, 12, 160, .9) - .5) * .009
    joint = 1 - smooth(du + ragged, .0005, .007) * smooth(noise(6, 2, 12, 1) + pick(block, 8, -.2, .35), .2, .3) - (1 - smooth(noise(6, 2, 12, 1) + pick(block, 8, -.2, .35), .2, .3))
    part = 1 - smooth(dv + ragged, .0005, .008)
    rough = noise(9, 3, 60, 1.15); fine = noise(10, 40, 500, .6); chips = warp(noise(11, 8, 90, 1.0, sx=.5), 12, .05)
    facet, _, fi = cells(13, 900); face = pick(fi, 14, 0, 1)
    fr = cracks(53, 40, .004)
    n = noise(16, 1, 6, 1.2); streak = smooth(noise(17, 3, 90, .9, sy=6), .5, .95)
    c = mix(rgb('#8d8982'), rgb('#6e6a66'), tone[bed]); c = mix(c, rgb('#a59a8a'), pick(block, 18, 0, .3))
    c = c * (.62 + .3 * rough + .22 * chips + .16 * (fine - .5) + .08 * face)[..., None]
    c = mix(c, rgb('#8c6f52'), smooth(n, .62, .95) * .18)                                  # iron stain
    c = c * (1 - .28 * streak * smooth(v, .1, .9))[..., None]
    c = mix(c, rgb('#2f2d2c'), np.clip(np.maximum(np.maximum(joint * .75, part * .8), fr * .6), 0, 1))
    lum = c.mean(-1); c = c * (lum.mean() / blur(lum, 45))[..., None] ** .85              # no spot that stands out when it repeats
    h = out[bed] * .16 + pick(block, 19, 0, .09) + rough * .10 + chips * .05 + face * .025 + fine * .006 - joint * .07 - part * .09 - fr * .04
    return c, blur(h, .8), .1 + .08 * n, 0


def macro():        # big soft patches laid over tiled ground so the eye can't find the repeat
    a = noise(1, 2, 40, 1.1); b = noise(2, 1, 6, 1.3)
    return (np.stack([a * .6 + b * .4] * 3, -1) - .5) * .5 + .5, a * 0, a, 0


def sky():          # cloud shapes for the sky: big, medium and fine puffs in red, green and blue
    big = noise(1, 2, 9, 1.5); mid = noise(2, 6, 60, 1.35); fine = noise(3, 30, 400, 1.1)
    return np.stack([big, mid, fine], -1), big * 0, big, 0


def micro():        # half a meter of faint grain for everything that is just painted
    a = noise(1, 60, 420, .35); b = noise(2, 4, 40, 1.2)
    return flat('#ffffff'), a * .00028 + b * .0006, np.full((S, S), .4), 0


SIZE = dict(asphalt=4, paving=3, concrete=4, brick=2, stucco=3, plaster=2, planks=2, siding=2, tile=1.2, mosaic=.5, weave=.25, carpet=1,
            brushed=1, corrugated=2, shingle=2, rooftile=2, cobble=2, slabs=3, ashlar=3, sand=3, snow=3, terrazzo=1, marble=2, gravel=2,
            leather=.25, marks=2, grass=3, dirt=3, water=6, micro=.5, boards=2, timber=1, rock=10, macro=50, sky=1)


def bake(name, out):
    c, h, s, m = globals()[name]()
    if name in ('macro', 'sky'):
        Image.fromarray((np.clip(c, 0, 1) * 255).round().astype(np.uint8)).resize((512, 512) if name == 'macro' else (S, S), Image.BOX).save(f'{out}/{name}_l.jpg', quality=92, subsampling=0)
        return
    size = SIZE[name]; h = np.asarray(h, np.float32); px = size / S
    # Slope of the surface; the image's rows run down, so +green is up.
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * px); gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * px)
    cap = np.maximum(1, np.hypot(gx, gy) / 1.6); n = np.stack([-gx / cap, gy / cap, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    Image.fromarray((n * 127.5 + 127.5).round().clip(0, 255).astype(np.uint8)).save(f'{out}/{name}_n.jpg', quality=91, subsampling=0)
    if name in ('water', 'micro'): return
    ao = np.ones_like(h)
    for r_px in (3, 10, 28): ao -= np.clip((blur(h, r_px) - h) / (r_px * px * 1.6), 0, .5) * .5
    ao = np.clip(ao, .25, 1); c = np.clip(c, 0, 1)
    Image.fromarray((c * 255).round().astype(np.uint8)).save(f'{out}/{name}_c.jpg', quality=88, subsampling=1)
    s = np.clip(np.broadcast_to(s, (S, S)), 0, 1); m = np.broadcast_to(np.asarray(m, np.float32), (S, S))
    mask = np.stack([m, ao, np.zeros((S, S)), s], -1); mask = (mask * 31).round() / 31 * 255
    Image.fromarray(mask.astype(np.uint8), 'RGBA').resize((512, 512), Image.BOX).save(f'{out}/{name}_m.png')
    lin = np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4).mean((0, 1))
    print(f'            ["{name}"] = ({size}f, {lin[0]:.3f}f, {lin[1]:.3f}f, {lin[2]:.3f}f),', flush=True)


if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for name in sys.argv[2:] or SIZE: bake(name, out)
