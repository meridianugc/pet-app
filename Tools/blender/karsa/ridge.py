"""The Narrows, the road over the mountains (contractor month two): python3 bake.py <out> /tmp/ptiles ridge

360 by 360 metres, x east and z north like the city. A dry valley winds through it from Harrow's roadblock in the south to a
rockfall in the north, under cliffs that men can stand on: a mud village, an orchard in a side valley, a camp by some caves,
the bowl where the helicopter lies, and a gorge with a bridge. city.txt says what stops you, where ladders, ridges and spots
are; low.bytes how deep the wash lies and, in its second half, where the valley floor is."""
import math, random
import numpy as np
from scipy import ndimage
import geo, camp
from geo import cbox, tube, rgb, noise2, grid, hull, hesco, barrier, bags, drum, tyre, crate, wire, heap, solid, parts

if 'rock' not in geo.MATS: geo.MATS += ['salt', 'saltfloor', 'glow', 'timber', 'rock']; geo.TILE.update(salt=1, saltfloor=1, glow=1, timber=1, rock=7.0)
camp.MX = MX = 0.0; SIZE = 360; CELL = 45.; g, bx, wall, rect, table = camp.g, camp.bx, camp.wall, camp.rect, camp.table
FRONT = lambda name, axis, c: {'dirt': 5.5, 'rock': 4.2, 'road': 7, 'plaster': 9, 'concrete': 9}.get(name, 8)
AIM = dict(rock=.24)
def look(l): n, t, *q = l.split(); return '' if 'nan' in l or n in ('salt', 'saltfloor', 'glow', 'timber') else l
def at(x, z): geo.force = int(min(7, max(0, z // CELL)) * 8 + min(7, max(0, x // CELL)))

# ---------- how the land lies ----------
MAIN = [(64, -30, 20), (64, 30, 23), (78, 80, 29), (112, 118, 34), (162, 138, 45), (215, 150, 39), (262, 180, 35), (290, 224, 42), (278, 268, 30), (238, 293, 19), (200, 322, 25), (194, 390, 20)]
CAVES = [(112, 124, 20), (94, 166, 15), (86, 205, 17), (104, 250, 33)]
FARM = [(215, 150, 22), (230, 104, 17), (218, 62, 33)]
GOAT = [(108, 262, 9), (140, 291, 8), (170, 306, 8), (198, 322, 10)]
WASH = [(46, -30), (47, 30), (60, 74), (90, 112), (128, 108), (170, 101), (212, 122), (246, 146), (290, 176), (322, 214), (309, 262), (276, 288), (240, 293), (214, 312), (212, 390)]; WIDE = 3.1; DEEP = 1.7
ROAD = [(66, -30), (66, 30), (84, 78), (116, 122), (150, 139), (200, 143), (244, 163), (274, 196), (283, 226), (272, 262), (244, 300), (206, 328), (192, 390)]
SLOTS = [((88, 280), (84, 296), 2.6), ((130, 262), (145, 270), 2.5), ((312, 232), (336, 238), 2.6), ((226, 40), (232, 22), 2.6), ((55, 92), (39, 100), 2.4)]      # caves: a slot in the rock with a lid on it
def bend(pts, n=12):
    "a smooth line through the points"
    P = np.array(pts, float); q = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); out = []
    for i in range(1, len(q) - 2):
        t = np.linspace(0, 1, n, endpoint=False)[:, None]; a, b, c, d = q[i - 1:i + 3]; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.vstack(out + [P[-1:]])
def near(line, X, Z, wide=None):
    "distance to a line (less its half width there)"
    best = np.full(np.shape(X), 1e9)
    for i in range(len(line) - 1):
        a, b = line[i][:2], line[i + 1][:2]; f = b - a; t = np.clip(((X - a[0]) * f[0] + (Z - a[1]) * f[1]) / (f @ f + 1e-9), 0, 1); d = np.hypot(X - a[0] - f[0] * t, Z - a[1] - f[1] * t); best = np.minimum(best, d - (line[i][2] + (line[i + 1][2] - line[i][2]) * t if line.shape[1] > 2 else 0))
    return best
LINES = [bend(q) for q in (MAIN, CAVES, FARM, GOAT)]; ROADL = bend(ROAD); WASHL = bend(WASH)
def edge(X, Z):
    "how far outside the valley floor (less than nothing: on it)"
    d = np.minimum.reduce([near(l, X, Z) for l in LINES]); d = d + 7.5 * (noise2(X * .055 + 30, Z * .055 + 80, 41, 3) - .5) + 2.4 * (noise2(X * .33 + 30, Z * .33 + 80, 42, 3) - .5)
    for a, b, w in SLOTS: d = np.minimum(d, near(np.array([[*a, w + .5], [*b, w]], float), X, Z))
    return d
# where the road goes over the wash: the bridge, and two fords filled with stones
def crossings():
    out = []; q = np.vstack([ROADL[i] + (ROADL[i + 1] - ROADL[i]) * t for i in range(len(ROADL) - 1) for t in np.linspace(0, 1, 12, endpoint=False)]); w = near(WASHL, q[:, 0], q[:, 1]); i = 1
    while i < len(q) - 1:
        if w[i] < 1.2 and w[i] <= w[i - 1] and w[i] <= w[i + 1]: out.append((*q[i], *(q[i + 1] - q[i - 1]))); i += 30
        i += 1
    return out
CROSS = crossings(); FORDS = [c[:2] for c in CROSS if abs(c[0] - 252) > 9]; BR = next(c for c in CROSS if abs(c[0] - 252) < 9); BW = np.array(BR[2:]) / math.hypot(*BR[2:]); BRIDGE = BR[:2]; BRIDGEL = np.array([np.array(BRIDGE) - BW * 6.4, np.array(BRIDGE) + BW * 6.4])
LEDGES = []      # x, z, half size, how high: where somebody can stand up there
def height(X, Z, d=None):
    d = edge(X, Z) if d is None else d; o = np.clip(d, 0, None); n = noise2(X * .03 + 7, Z * .03 + 3, 43, 4); m = noise2(X * .11 + 60, Z * .11 + 20, 44, 4)
    face = 4.2 + 6.5 * noise2(X * .045 + 90, Z * .045 + 40, 45, 3); up = face * np.clip(o / 2.1, 0, 1) ** .8 + np.clip(o - 3.5 - 3 * m, 0, 70) * (.36 + .75 * n) + 2.6 * (m - .5) * np.clip(o / 4, 0, 1); S = 3.4; w = up + 1.6 * (noise2(X * .05 + 3, Z * .05 + 9, 46, 3) - .5); q = w / S; f = q - np.floor(q)
    up = np.where(o > .1, up * .35 + .65 * S * (np.floor(q) + np.clip((f - .25) / .4, 0, 1)) , up); up = np.maximum(up, 0) * np.clip(o / .7, 0, 1)
    for x, z, r, y in LEDGES: k = np.clip((np.maximum(np.abs(X - x), np.abs(Z - z)) - r) / 1.6, 0, 1); up = np.where(d > 0, y * (1 - k) + up * k, up)
    w = near(WASHL, X, Z) + 2.2 * (noise2(X * .12 + 5, Z * .12 + 60, 47, 3) - .5); low = -DEEP * np.clip((WIDE - w) / 2.2, 0, 1) ** .85
    for a, b in FORDS: low = low * np.clip((np.hypot(X - a, Z - b) - 3.6) / 3.4, 0, 1)
    return np.where(d > 0, up, low * np.clip(-d / 1.5, 0, 1))

def shelves():
    "ledges over the road, a ladder's height up, and the places on the ridges men fire down from"
    global LADDERS, RIDGES; LADDERS = []; RIDGES = []; r = random.Random(3); a = np.arange(0, SIZE + 1.); X, Z = np.meshgrid(a, a, indexing='ij'); D = edge(X, Z)
    for x, z in ((98, 92), (152, 184), (196, 192), (250, 146), (260, 232), (222, 86), (132, 238), (226, 318), (58, 62), (176, 94)):
        # the straight wall nearest to there: a shelf behind it, square to the world, so a ladder stands flat against it
        best = None
        for dx in range(-14, 15, 1):
            for dz in range(-14, 15, 1):
                p, q = x + dx, z + dz
                if not (4 < p < 356 and 4 < q < 356) or not -1.6 < D[p, q] < -.6 or near(WASHL, np.array(p * 1.), np.array(q * 1.)) < 5: continue
                for ix, iz, yaw in ((1, 0, 90), (-1, 0, 270), (0, 1, 0), (0, -1, 180)):
                    s = [D[min(359, max(0, p + ix * k)), min(359, max(0, q + iz * k))] for k in (2, 4, 6)]; f = [D[min(359, max(0, p - ix * k)), min(359, max(0, q - iz * k))] for k in (2, 5)]
                    if min(s) > .3 and s[2] > 3.5 and max(f) < -1.5: v = math.hypot(dx, dz); best = min(best or (1e9,), (v, p, q, ix, iz, yaw))
        if best is None: print('no shelf at', x, z); continue
        _, p, q, ix, iz, yaw = best; cx, cz = p + ix * 5.2, q + iz * 5.2; y = round(r.uniform(6.2, 8.8), 1); LEDGES.append((cx, cz, 3.0, y)); LADDERS.append((cx - 3, cx + 3, cz - 3, cz + 3, p + ix * 1.6, q + iz * 1.6, yaw, y))
    H = height(X, Z, D); road = ROADL[(ROADL[:, 0] > 5) & (ROADL[:, 0] < 355) & (ROADL[:, 1] > 25) & (ROADL[:, 1] < 340)]; side = np.vstack([LINES[1][:, :2], LINES[2][:, :2]]); aim = np.vstack([road[::2], side[::5]]); cand = []
    for _ in range(9000):
        x, z = r.uniform(6, 354), r.uniform(6, 354); i, j = int(x), int(z)
        if not 4 < D[i, j] < 24 or not 7 < H[i, j] < 21: continue
        e = np.array([x, z]); v = aim[(np.hypot(*(aim - e).T) < 62) & (np.hypot(*(aim - e).T) > 16)]; seen = 0
        for t in v:
            k = np.linspace(.02, .97, 40)[:, None]; w = e + (t - e) * k; hh = H[w[:, 0].astype(int).clip(0, 360), w[:, 1].astype(int).clip(0, 360)]; seen += bool(((H[i, j] + 1.5) * (1 - k[:, 0]) + 1.2 * k[:, 0] > hh - .1).all())
        if seen > 3: cand.append((seen + r.random() * 3, x, z, H[i, j]))
    for s, x, z, h in sorted(cand, reverse=True):
        if all(math.hypot(x - a, z - b) > 13 for a, b, c in RIDGES) and all(math.hypot(x - l[0], z - l[1]) > 8 for l in LEDGES): RIDGES.append((x, z, round(float(h), 2)))
        if len(RIDGES) >= 46: break
    for x, z, h in RIDGES: LEDGES.append((x, z, 1.1, h))
    print(len(LADDERS), 'ladders', len(RIDGES), 'ridges')

def land():
    step = 1.2; n = int(SIZE / step); a = np.linspace(0, SIZE, n + 1); X, Z = np.meshgrid(a, a, indexing='ij'); D = edge(X, Z); H = height(X, Z, D); out = D > 0
    fine = noise2(X * .7 + 20, Z * .7 + 50, 48, 3); Y = H + np.where(out, 1.1 * (fine - .5) * np.clip(D / 1.5, 0, 1), .10 * (fine - .5) - .02)
    gx, gz = np.gradient(ndimage.gaussian_filter(H, 1.6), step); s = np.hypot(gx, gz) + 1e-6; k = noise2(H * .9 + 40 + X * .02, X * .16 + Z * .16 + 10, 49, 3); push = np.where(out, 1.5 * (k - .35) * np.clip(s - .6, 0, 1.2) / 1.2 * np.clip(D / 2, 0, 1), 0); PX, PZ = X + gx / s * push, Z + gz / s * push; keep = (X < .1) | (X > SIZE - .1) | (Z < .1) | (Z > SIZE - .1); PX, PZ = np.where(keep, X, PX), np.where(keep, Z, PZ)
    P = np.stack([-PX, 24 - PZ, Y], 2); du, dv = np.gradient(P, axis=0), np.gradient(P, axis=1); N = np.cross(du, dv); N /= np.linalg.norm(N, axis=2)[..., None]; N *= np.sign(N[..., 2:]) ; steep = 1 - N[..., 2]
    n1 = noise2(X * .5 + 40, Z * .5 + 200, 7, 4)[..., None]; m = noise2(X * .06 + 9, Z * .06 + 90, 5, 3)[..., None]; dirt = np.array(rgb('#A58C6A')) * (.80 + .38 * n1) * (1 + (m - .5) * np.array([.30, .20, .06])); bed = np.clip(-H / DEEP, 0, 1)[..., None]; dirt = dirt * (1 - .5 * bed) + np.array(rgb('#B9AA8E')) * .5 * bed * (.8 + .4 * n1)
    rd = near(ROADL, X, Z)[..., None]; rut = np.exp(-((np.abs(rd) - 1.15) / .42) ** 2); on = np.clip((4.2 - np.abs(rd) + 1.4 * (n1 - .5)) / 1.2, 0, 1) * ~out[..., None]; dirt = dirt * (1 - on) + np.array(rgb('#C9B491')) * (.86 + .3 * n1) * (1 - .34 * rut) * on
    band = noise2(H * .33 + 4 * m[..., 0], X * .01 + Z * .01, 50, 3)[..., None]; rock = np.array(rgb('#A2896A')) * (.74 + .34 * band + .18 * n1) * (1 + (m - .5) * np.array([.26, .10, -.05])); scree = np.array(rgb('#9B866A')) * (.78 + .4 * n1)
    i, j = np.meshgrid(np.arange(n), np.arange(n), indexing='ij'); q = lambda F: (F[i, j] + F[i + 1, j] + F[i, j + 1] + F[i + 1, j + 1]) / 4; mD, mS, mX, mZ = q(D), q(steep), q(X), q(Z); isrock = (mD > .15) & ((mS > .17) | (mD < 2.4)); far = mD > 15
    for name, pick, col in (('dirt', ~isrock & (mD <= 0), dirt), ('dirt', ~isrock & (mD > 0), scree), ('rock', isrock, rock)):
        for f in (False, True):
            for cx in range(8):
                for cz in range(8):
                    w = pick & (far == f) & (mX // CELL == cx) & (mZ // CELL == cz); I, J = i[w], j[w]
                    if not len(I): continue
                    geo.force = cz * 8 + cx; geo.mapped = not f; c4 = [(I, J), (I + 1, J), (I + 1, J + 1), (I, J + 1)]; p, no, c = ([F[u] for u in c4] for F in (P, N, col))
                    geo.put(name, *(np.concatenate([np.stack([v[0], v[1], v[2]], 1), np.stack([v[0], v[2], v[3]], 1)]) for v in (p, c, no)))
    geo.mapped = False; globals().update(HX=H, AX_=a)

def beyond():
    "more mountains, out to where the haze has them"
    for lo, hi, st in ((-150, SIZE + 150, 6.), (-1290, SIZE + 1290, 36.)):
        a = np.arange(lo, hi + 1, st); a = np.unique(np.r_[a, 0., SIZE] if st < 10 else np.r_[a, -150., SIZE + 150.]); X, Z = np.meshgrid(a, a, indexing='ij'); inner = (0, SIZE) if st < 10 else (-150, SIZE + 150)
        def H(X, Z): h = height(X, Z); o = np.hypot(X - 180, Z - 180); big = noise2(X * .0042 + 40, Z * .0042 + 8, 61, 4, .40); return h + np.clip(o - 230, 0, 900) * np.clip(big * 1.7 - .45, 0, 1) * .55
        Y = H(X, Z); g1, g2 = np.gradient(Y, a, a); N = np.stack([g1, g2, np.ones_like(Y)], 2); N /= np.linalg.norm(N, axis=2)[..., None]; k = noise2(X * .03 + 6, Z * .03 + 2, 62, 4)[..., None]; col = np.where(N[..., 2:] < .84, np.array(rgb('#9A8264')) * (.75 + .5 * k), np.array(rgb('#A58F70')) * (.8 + .4 * k)); P = np.stack([-X, 24 - Z, Y - (4. if st < 10 else 14.) * ((X > inner[0] - 1) & (X < inner[1] + 1) & (Z > inner[0] - 1) & (Z < inner[1] + 1))], 2)
        i, j = np.meshgrid(np.arange(len(a) - 1), np.arange(len(a) - 1), indexing='ij'); mx, mz = (a[i] + a[i + 1]) / 2, (a[j] + a[j + 1]) / 2; v_ = 5 if st < 10 else 30; hole = (mx > inner[0] + v_) & (mx < inner[1] - v_) & (mz > inner[0] + v_) & (mz < inner[1] - v_); quad = np.where(mx < 180, 0, 1) + 2 * np.where(mz < 180, 0, 1)
        for b in range(4):
            w = ~hole & (quad == b); I, J = i[w], j[w]; geo.force = 64 + b + (4 if st > 10 else 0); c4 = [(I, J), (I + 1, J), (I + 1, J + 1), (I, J + 1)]; p, no, c = ([F[u] for u in c4] for F in (P, N, col)); geo.put('rock', *(np.concatenate([np.stack([v[0], v[1], v[2]], 1), np.stack([v[0], v[2], v[3]], 1)]) for v in (p, c, no)))
    geo.force = None

# ---------- what stands and lies there ----------
def lie(x, z):
    "how high the ground is there"
    i, j = min(299, max(0, x / 1.2)), min(299, max(0, z / 1.2)); return float(HX[int(round(i)), int(round(j))])
def boulder(x, z, e, seed, y=None, block=True, tall=.8, col='#A08A6C'):
    k = np.random.default_rng(seed); at(x, z); n = 30 if e > 1.5 else 20 if e > .8 else 14 if e > .3 else 9; p = k.normal(0, 1, (n, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; p = np.sign(p) * np.abs(p) ** .72; s = e * np.array([k.uniform(.8, 1.3), k.uniform(.8, 1.2), tall]) * k.uniform(.88, 1.06, (n, 1)); a = k.uniform(0, 6.3); y = lie(x, z) if y is None else y
    hull(p * s @ geo.rot(k.normal(0, .16), k.normal(0, .16), a).T + g(x, z, y + e * tall * .55), 'rock', rgb(col, k.uniform(.84, 1.12)), small=e < .45)
    if block and e > .5: q = e * .86; rect(x - q, x + q, z - q, z + q)
BUSY = []
def free(x, z, e, road=4.6): return near(ROADL, np.array(x), np.array(z)) > road + e and not any(a - e < x < b + e and c - e < z < d + e for a, b, c, d in BUSY)
def stones():
    r = random.Random(9); fx, fz = [], []
    # what has come down off the cliffs: big ones in the angle, smaller ones further out
    a = np.arange(1, SIZE - 1, .5); X, Z = np.meshgrid(a, a, indexing='ij'); D = edge(X, Z); I, J = np.nonzero((D > -1.2) & (D < .8)); o = np.random.default_rng(5).permutation(len(I)); got = []
    for i in o:
        x, z = a[I[i]], a[J[i]]
        if any(abs(x - p) < 2.3 and abs(z - q) < 2.3 for p, q in got[-900:]): continue
        got.append((x, z)); e = min(2.3, .55 + r.expovariate(2.0)); at(x, z)
        if any(near(np.array([p, q], float), np.array(x), np.array(z)) < w + 1.4 for p, q, w in SLOTS) or any(abs(x - l[4]) < 2.6 and abs(z - l[5]) < 2.6 for l in LADDERS) or near(ROADL, np.array(x), np.array(z)) < 4: continue
        boulder(x, z, e, len(got), y=-.1, block=D[I[i], J[i]] < 0)
    for i in range(2000):
        x, z = r.uniform(3, 357), r.uniform(3, 357); d = float(edge(np.array(x), np.array(z)))
        if d > -1 or not free(x, z, .4, 3.4 if i % 3 else 1.5): continue
        e = r.random()
        if e < .055 and d < -4 and free(x, z, 1.4) and near(WASHL, np.array(x), np.array(z)) > 5: boulder(x, z, r.uniform(.8, 1.7), 5000 + i, tall=.95)
        elif e < .42: camp_scrub(x, z, r.uniform(.25, .75), i)
        else: boulder(x, z, .06 + min(.35, r.expovariate(9)), 9000 + i, block=False, tall=.6)
    for i in range(320):      # bushes on the slopes
        x, z = r.uniform(3, 357), r.uniform(3, 357); d = float(edge(np.array(x), np.array(z)))
        if 2.5 < d < 30: camp_scrub(x, z, r.uniform(.4, .9), 7000 + i, lie(x, z) - .1)
def camp_scrub(x, z, s, seed, y=None):
    r = random.Random(seed); c = rgb(r.choice(('#7C7A4C', '#8C8250', '#6E6E48', '#9A8A5A'))); y = lie(x, z) if y is None else y; at(x, z); T = []
    for i in range(13):
        a = r.random() * 6.3; l = s * r.uniform(.5, 1.1); o = g(x, z, y); q = np.array([math.cos(a), math.sin(a), 0]); t = o + q * l * .55 + np.array([0, 0, l * r.uniform(.5, 1)]); w = np.cross(q, (0, 0, 1)) * s * .05; m = o + q * l * .16 + np.array([0, 0, l * .5]); T += [[o - w, m + w, t], [t, m + w, o - w][::1], [o + w, t, m - w]]
    geo.put('cloth', T, c, small=True)

def house(x0, x1, z0, z1, h, col, S=(), N=(), E=(), W=(), inner=(), seed=1, ladder=None):
    "mud brick, plastered by hand: thick walls, beams through them, a parapet, a hole where the roof gave way in some"
    at((x0 + x1) / 2, (z0 + z1) / 2); K = dict(edge='brick', ecol=rgb('#8E6A4C'), ragged=.22); c = rgb(col); BUSY.append((x0 - 1.2, x1 + 1.2, z0 - 1.2, z1 + 1.2)); r = random.Random(seed); geo.mapped = True
    for i, (a, gaps) in enumerate((((x0, z0, x1, z0), S), ((x0, z1, x1, z1), N), ((x0, z0, x0, z1), W), ((x1, z0, x1, z1), E))): wall(*a, h + .62, 'plaster', c, .46, gaps, **K, seed=seed * 4 + i)
    for a in (x0, x1):
        for b in (z0, z1): cbox(g(a, b, h / 2 + .24), (.52, .52, h + .56), 'plaster', c, ch=.10, jit=.012, rnd=r)
    for a in inner: wall(*a[:4], h, 'plaster', rgb('#C2AC88'), .26, a[4], edge='brick', ecol=rgb('#8E6A4C'))
    X, Z = np.meshgrid(np.linspace(x0, x1, 9), np.linspace(z0, z1, 9), indexing='ij'); n = noise2(X * .5, Z * .5, seed, 3)[..., None]; grid(np.stack([-X, 24 - Z, 0 * X + .05], 2), 'concrete', np.array(rgb('#9A8A6C')) * (.8 + .4 * n)); grid(np.stack([-X, 24 - Z, h + .16 + .05 * n[..., 0]], 2), 'plaster', np.array(rgb('#AD9470')) * (.8 + .4 * n)); geo.put('wood', [[g(x0, z0, h - .02), g(x1, z0, h - .02), g(x1, z1, h - .02)], [g(x0, z0, h - .02), g(x1, z1, h - .02), g(x0, z1, h - .02)]], rgb('#5E4A32')); geo.mapped = False
    n = max(3, int((x1 - x0) / .8))
    for i in range(1, n): X_ = x0 + i * (x1 - x0) / n; tube(np.array([g(X_, z0 - .5 - r.random() * .2, h - .1), g(X_, (z0 + z1) / 2, h - .1), g(X_, z1 + .5 + r.random() * .2, h - .1)]), .075, 'wood', rgb('#5A4630', r.uniform(.8, 1.15)), 7, small=False, caps=True)
    for a, b, q, d in ((x0, z0, x1, z0), (x0, z1, x1, z1), (x0, z0, x0, z1), (x1, z0, x1, z1)): bx((a + q) / 2, h + .60, (b + d) / 2, abs(q - a) + .56, .12, abs(d - b) + .56, 'plaster', rgb('#A88C66'), ch=.05, jit=.012, rnd=r)
    for m, w, lo, hi, x, z, al in [(*q, None, z, True) for q, z in [(q, z0) for q in S] + [(q, z1) for q in N]] + [(*q, x, None, False) for q, x in [(q, x0) for q in W] + [(q, x1) for q in E]]:      # a beam over every opening
        bx(m if al else x, hi + .1, z if al else m, w + .5 if al else .5, .16, .5 if al else w + .5, 'wood', rgb('#6E5638'), ch=.02); lo > 0 and bx(m if al else x, lo - .03, z if al else m, w + .1 if al else .56, .07, .56 if al else w + .1, 'wood', rgb('#6E5638'), ch=.01)
    if ladder: ix, iz, yaw = {'S': (0, 1, 0), 'N': (0, -1, 180), 'W': (1, 0, 90), 'E': (-1, 0, 270)}[ladder[0]]; e = ladder[1]; LADDERS.append((x0, x1, z0, z1, e if iz else (x0 if ix > 0 else x1) - ix * .65, e if ix else (z0 if iz > 0 else z1) - iz * .65, yaw, h + .72))

D_, W_ = camp.DOOR, lambda m, w=1.0: (m, w, 1.0, 1.9)
def yard(x0, z0, x1, z1, gaps=(), h=1.9, seed=1): at((x0 + x1) / 2, (z0 + z1) / 2); geo.mapped = True; wall(x0, z0, x1, z1, h, 'plaster', rgb('#B1956C'), .42, gaps, edge='brick', ecol=rgb('#8E6A4C'), ragged=.7, seed=seed); geo.mapped = False; BUSY.append((min(x0, x1) - .8, max(x0, x1) + .8, min(z0, z1) - .8, max(z0, z1) + .8))

def village():
    r = random.Random(21)
    house(134, 145, 150, 159, 3.1, '#BFA57E', [D_(137.5), W_(142)], [W_(139.5)], [W_(154.5)], [D_(155)], ((140, 150, 140, 159, [D_(156)]),), 1, ('E', 157.4)); house(149, 157, 153, 163, 3.3, '#B0966E', [D_(153)], [W_(153)], [D_(160)], [W_(158)], (), 2)
    house(162, 175, 151, 161, 3.4, '#C2AC88', [D_(165), W_(170.6)], [D_(172)], [W_(156)], [W_(154.5)], ((168.5, 151, 168.5, 161, [D_(158)]),), 3, ('E', 159)); house(180, 188, 152, 160, 3.0, '#A98E68', [D_(184)], [W_(184)], [], [D_(156.5)], (), 4); house(164, 172, 167, 175, 3.0, '#B79F7C', [D_(168)], [W_(168)], [D_(171)], [], (), 5, ('N', 165.6))
    house(139, 149, 118, 128, 3.2, '#B79A72', [W_(142)], [D_(146), W_(141.6)], [D_(121)], [W_(123.5)], ((139, 123, 149, 123, [D_(141.6)]),), 6); house(154, 163, 121, 129, 3.0, '#C2AC88', [D_(160.5)], [D_(157), W_(161)], [W_(125)], [], (), 7, ('S', 156)); house(168, 182, 118, 130, 3.6, '#BFA57E', [D_(171.4), W_(178)], [D_(174), W_(170), W_(179)], [D_(121.6), W_(127)], [W_(122.4), W_(127)], ((168, 124, 182, 124, [D_(179.6)]), (176, 124, 176, 130, [D_(127)])), 8, ('W', 125))
    house(188, 196, 124, 132, 3.0, '#A98E68', [W_(192)], [D_(190.6)], [D_(129)], [W_(128)], (), 9); house(146, 153, 170, 177, 2.9, '#B0966E', [D_(149.5)], [], [W_(173.5)], [W_(173.5)], (), 10)
    yard(133, 163.5, 146, 163.5, [(141, 1.6, 0, 9)], seed=11); yard(158.6, 146.6, 158.6, 152, seed=12, h=1.6); yard(176, 163, 189, 163, [(182, 2.2, 0, 9)], seed=13); yard(189, 152, 189, 163, seed=14); yard(150, 116, 150, 121, seed=15, h=1.5); yard(164.6, 110.6, 184, 110.6, [(174, 3, 0, 9)], seed=16); yard(184, 110.6, 184, 119, seed=17); yard(164.6, 110.6, 164.6, 117, seed=18); yard(176.4, 167, 176.4, 176, [(172, 1.6, 0, 9)], seed=19, h=1.5)
    # the well in the middle, a tree over it, washing, jars, wood stacks, a cart, an oven, a truck's bones
    x, z = 158.4, 141.6 + 5.2; at(x, z); a = np.linspace(0, 2 * math.pi, 21); grid(np.stack([np.stack([-x + np.cos(a) * q, 24 - z - np.sin(a) * q, 0 * a + y], 1) for q, y in ((1.05, 0), (1.05, .8), (.75, .82), (.72, .1))]), 'concrete', rgb('#A09078')); rect(x - 1, x + 1, z - 1, z + 1); BUSY.append((x - 1, x + 1, z - 1, z + 1)); tree(153.6, 147, 5.2, 3); tree(186, 148, 4.4, 4); tree(148, 132.4, 4.8, 5); tree(163.4, 178.6, 5.4, 6)
    for x, z, n in ((136, 148.6, 4), (165.6, 149.8, 3), (176.2, 131.4, 5), (190, 133.4, 3), (151.8, 151.6, 3)):
        for i in range(n): X = x + i * .52 + r.gauss(0, .05); at(X, z); k = r.uniform(.8, 1.2); p = np.array([(0, .10), (.07, .2), (.2, .21), (.36, .17), (.46, .09), (.52, .11)]) * k; tube(np.array([g(X, z, q[0]) for q in p]), p[:, 1], 'plaster', rgb(r.choice(('#A8653F', '#9A5C3C', '#B4764E')), r.uniform(.85, 1.1)), 14, small=False, caps=True)
    for x, z, s in ((146.6, 129.4, 1), (175.6, 150, 2), (183, 161.8, 3), (161, 164, 4)):
        for i in range(30): at(x, z); y = .09 + i // 7 * .15; tube(np.array([g(x + (i % 7) * .16 + r.gauss(0, .02), z - .6 + r.gauss(0, .06), y), g(x + (i % 7) * .16, z, y + r.gauss(0, .01)), g(x + (i % 7) * .16 + r.gauss(0, .02), z + .6 + r.gauss(0, .06), y)]), r.uniform(.05, .085), 'wood', rgb('#76603F', r.uniform(.75, 1.2)), 6, small=False, caps=True)
        rect(x - .1, x + 1.1, z - .6, z + .6)
    for x, z in ((179.6, 164.6), (143.4, 162), (171.4, 116.4)): at(x, z); u, v = np.meshgrid(np.linspace(0, 2 * math.pi, 19), np.linspace(.12, math.pi / 2, 8), indexing='ij'); grid(np.stack([-x + np.cos(u) * np.sin(v) * .85, 24 - z + np.sin(u) * np.sin(v) * .85, np.cos(v) * 1.05], 2), 'plaster', rgb('#A07A54')); rect(x - .8, x + .8, z - .8, z + .8)
    for x0, z0, x1, z1, n in ((149, 160, 146, 168, 5), (175.4, 156, 180, 156, 4), (163, 126, 168, 126, 4)):
        at(x0, z0); p, q = g(x0, z0, 2.7), g(x1, z1, 2.6); wire(p, q, .3)
        for i in range(n): t = (i + .7) / (n + .4); c = p + (q - p) * t - (0, 0, .3 * 4 * t * (1 - t)); w = r.uniform(.4, .6) * min(1, np.linalg.norm(q - p) / n / 1.2); u, v = np.meshgrid(np.linspace(-w, w, 7), np.linspace(0, 1, 6), indexing='ij'); d = (q - p) / np.linalg.norm(q - p); o = np.array([-d[1], d[0], 0]); L = r.uniform(.7, 1.2); grid(c + d * u[..., None] - np.array([0, 0, 1.]) * (v * L)[..., None] + o * (.06 * np.sin(u * 11 + i) * v)[..., None], 'cloth', rgb(r.choice(geo.CLOTH)), both=True)
    at(200, 137); camp.wreck(203.6, 136.6, .5, '#6A6048', 5); at(128, 131); camp.wreck(126.4, 131.6, 2.2, '#5E4636', 3); BUSY.extend([(200, 207, 133, 140), (123, 130, 128, 135)])
    for x, z, yaw in ((160, 133.4, .3), (187.4, 143.0 + 5, -.2)):      # carts
        at(x, z); R = lambda a, b: (x + a * math.cos(yaw) - b * math.sin(yaw), z + a * math.sin(yaw) + b * math.cos(yaw)); bx(x, .78, z, 2.4, .08, 1.3, 'wood', rgb('#7A664A'), -yaw)
        for s in (-1, 1): p = R(0, s * .75); a = np.linspace(0, 2 * math.pi, 19); q = np.stack([-(p[0]) - np.cos(a) * .55 * math.cos(yaw), 24 - p[1] - np.cos(a) * .55 * math.sin(yaw), .57 + np.sin(a) * .55], 1); tube(q, .04, 'wood', rgb('#5E4A30'), 6, small=False); [tube(np.array([q[i], (q[i] + q[i + 9]) / 2, q[i + 9]]), .022, 'wood', rgb('#6E5638'), 5) for i in (0, 3, 6)]; c, d = R(-1.1, s * .5), R(-2.7, s * .4); tube(np.array([g(*c, .78), g(*[(u + v) / 2 for u, v in zip(c, d)], .6), g(*d, .2)]), .04, 'wood', rgb('#6E5638'), 6, small=False); e = R(0, s * .62); bx(e[0], .98, e[1], 2.3, .32, .05, 'wood', rgb('#7E6848'), -yaw)
        rect(x - 1.2, x + 1.2, z - .8, z + .8); BUSY.append((x - 3, x + 2, z - 2, z + 2))
    for x, z in ((141.8, 152), (170.6, 153.4), (172, 126.6), (143.6, 120.6), (156.4, 123)): at(x, z); table(x, z, 1.3, .7, .42); [bx(x + e, .06, z + f, .7, .09, .7, 'cloth', rgb(r.choice(geo.CLOTH)), r.gauss(0, .2), ch=.03) for e, f in ((-1.1, 0), (1.1, .1))]

def tree(x, z, h, seed, leaves=True, y=None):
    "dry country trees: a twisted trunk, a crown you can see through"
    r = random.Random(seed); at(x, z); y = 0 if y is None else y; k = np.random.default_rng(seed); tips = []
    def limb(p, d, l, w, deep):
        q = [np.array(p, float)]; d = np.array(d, float)
        m = (5, 4, 2, 2)[deep]
        for i in range(m): d = d + k.normal(0, .17, 3); d[2] += .06; d /= np.linalg.norm(d); q.append(q[-1] + d * l / m)
        tube(np.array(q), np.linspace(w, w * .55, m + 1), 'wood', rgb('#77654C', r.uniform(.85, 1.1)), (8, 6, 4, 3)[deep], small=deep > 1)
        if deep == 3: tips.append(q[-1]); return
        for i in range(3 if deep else 4): a = r.random() * 6.3; e = d * .7 + np.array([math.cos(a), math.sin(a), .25]) * .75; limb(q[-1 - (i % 2)], e / np.linalg.norm(e), l * r.uniform(.55, .72), w * .52, deep + 1)
    limb(g(x, z, y - .1), (k.normal(0, .1), k.normal(0, .1), 1), h * .42, h * .034, 0); rect(x - .25, x + .25, z - .25, z + .25); T, C_, NN = [], [], []; c0 = g(x, z, y + h * .62)
    if not leaves: return
    for p in tips:
        for _ in range(30):
            c = p + k.normal(0, h * .058, 3); a, b = k.normal(0, 1, (2, 3)); a /= np.linalg.norm(a); b = np.cross(a, b); b /= np.linalg.norm(b); s = h * r.uniform(.012, .022); q = [c - a * s - b * s * .5, c + a * s * 1.3, c + b * s * .7]; n = c - c0; n /= np.linalg.norm(n) + 1e-9; n = n + (0, 0, .4); col = rgb('#7F8452', r.uniform(.72, 1.18))
            T += [[q[0], q[1], q[2]], [q[2], q[1], q[0]]]; C_ += [[col] * 3] * 2
    geo.put('cloth', T, np.array(C_), small=True)

def farm():
    "the side valley: rows of almond trees, stone terraces, a farmhouse, a pen"
    r = random.Random(5)
    for i, z in enumerate(np.arange(44, 88, 8.4)):
        for x in np.arange(198, 240, 8.0):
            X, Z = x + r.gauss(0, .5) + (i % 2) * 3.2, z + r.gauss(0, .5)
            if float(edge(np.array(X), np.array(Z))) < -3 and not (222 < X < 239 and 60 < Z < 78) and r.random() < .86: tree(X, Z, r.uniform(3.4, 4.6), 100 + i * 20 + int(x), r.random() < .8)
    house(225, 235, 64, 73, 3.1, '#B79F7C', [W_(228)], [D_(230)], [W_(70)], [D_(67)], ((230.5, 64, 230.5, 73, [D_(70.4)]),), 30, ('E', 66)); BUSY.append((221, 239, 60, 78))
    for x0, x1, z in ((190, 207, 51.4), (210, 220, 51.4), (192, 204, 73.2), (209, 219, 73.2)):      # stones without mortar, knee high
        n = int((x1 - x0) / .42); at((x0 + x1) / 2, z)
        for i in range(n):
            X = x0 + i * .42
            if float(edge(np.array(X), np.array(z))) > .5: continue
            for y in range(3): k = np.random.default_rng(i * 9 + y + int(z)); p = np.sign(q := k.normal(0, 1, (10, 3))) * np.abs(q / np.linalg.norm(q, axis=1)[:, None]) ** .7; hull(p * (.26, .24, .17) * k.uniform(.85, 1.1) + g(X + (y % 2) * .2, z + k.normal(0, .03), .14 + y * .26), 'rock', rgb('#A6947A', k.uniform(.8, 1.15)))
        rect(x0, x1, z - .25, z + .25); BUSY.append((x0, x1, z - .8, z + .8))
    for x0, z0, x1, z1 in ((212, 84, 221, 84), (212, 84, 212, 92), (221, 84, 221, 89)): L = math.hypot(x1 - x0, z1 - z0); at(x0, z0); [bx(x0 + (x1 - x0) * t, .6, z0 + (z1 - z0) * t, .09, 1.2, .09, 'wood', rgb('#6E5638'), ch=.01) for t in np.linspace(0, 1, int(L / 1.6) + 1)]; [bx((x0 + x1) / 2, y, (z0 + z1) / 2, max(.05, abs(x1 - x0)), .1, max(.05, abs(z1 - z0)), 'wood', rgb('#7E6848'), ch=.01) for y in (.45, .95)]; rect(min(x0, x1) - .1, max(x0, x1) + .1, min(z0, z1) - .1, max(z0, z1) + .1)

def caves():
    "a lid of rock on every slot, and the camp in front of the northern ones"
    for n, (a, b, w) in enumerate(SLOTS):
        a, b = np.array(a, float), np.array(b, float); L = np.linalg.norm(b - a); f = (b - a) / L; s = np.array([-f[1], f[0]])
        for i, t in enumerate(np.arange(2.2, L + 2.6, 1.9)):
            k = np.random.default_rng(700 + n * 40 + i); c = a + f * t; at(*c); m = 40; p = k.normal(0, 1, (m, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; p = np.sign(p) * np.abs(p) ** .6; q = p * np.array([w + 2.6, 1.9, 1.5]) * k.uniform(.9, 1.08, (m, 1)); q[:, 2] = np.maximum(q[:, 2], -1.0 + .25 * k.random(m)); P = np.stack([-(c[0] + s[0] * q[:, 0] + f[0] * q[:, 1]), 24 - (c[1] + s[1] * q[:, 0] + f[1] * q[:, 1]), 3.55 + q[:, 2]], 1); hull(P, 'rock', rgb('#94805F', k.uniform(.85, 1.05)), small=False)
        for e in (-1, 1):
            for t in np.arange(.6, L, 1.7): p = a + f * t + s * e * (w + .3); boulder(p[0], p[1], 1.5, 800 + n * 60 + int(t * 7 + e), y=.1, tall=1.5, block=False)
        e = b + f * .6; boulder(e[0], e[1], 2.6, 950 + n, y=.2, tall=1.1, block=False); SPOTS['cave%d' % n] = (*(b - f * 2.6), round(math.degrees(math.atan2(-f[0], -f[1]))) % 360); SPOTS['mouth%d' % n] = (*(a - f * 1.5), round(math.degrees(math.atan2(-f[0], -f[1]))) % 360); BUSY.append((a[0] - 3, a[0] + 3, a[1] - 3, a[1] + 3))
    # Corvus's friends have been here a while
    for x, z, w in ((94, 262, 6), (112, 244, 7)):      # brown tents, low and wide
        at(x, z); u, v = np.meshgrid(np.linspace(-1, 1, 15), np.linspace(-1, 1, 15), indexing='ij'); Y = 2.35 * np.clip(1 - np.maximum(np.abs(u), np.abs(v)) ** 1.6, 0, 1) ** .8 + .10 * np.sin(u * 9) * np.sin(v * 9) * (1 - np.abs(u)); Y = np.where(np.abs(v) > .93, np.maximum(0, Y), Y); keep = Y; grid(np.stack([-(x + u * w / 2), 24 - (z + v * 2.6), keep + .62 * (np.maximum(np.abs(u), np.abs(v)) < .99)], 2), 'cloth', np.array(rgb('#5E4A36')) * (.8 + .4 * noise2(u * 5 + 9, v * 5 + 9, 3, 3)[..., None]), both=True); [tube(np.array([g(x + a * w / 2, z + b * 2.6, 0), g(x + a * w / 2, z + b * 2.6, .4), g(x + a * w / 2, z + b * 2.6, .75)]), .04, 'wood', rgb('#6E5638'), 5) for a in (-1, 0, 1) for b in (-1, 1)]; rect(x - w / 2, x + w / 2, z - 2.6, z + 2.6); BUSY.append((x - w / 2 - 1, x + w / 2 + 1, z - 4, z + 4))
    for x, z, y in ((100, 268, 0), (101.1, 268.2, 0), (100.5, 268, .55), (118, 256, 0), (118.3, 257.2, 0), (90, 250, 0)): at(x, z); crate(-x, 24 - z, .2 * x, z=y); rect(x - .5, x + .5, z - .4, z + .4)
    for x, z, c in ((116, 262, '#4F5A3C'), (116.7, 262.3, '#7A3A2A'), (91, 252.4, '#3F5A66')): at(x, z); drum(-x, 24 - z, c)
    at(104, 254); a = np.linspace(0, 6.28, 12)[:-1]; [boulder(104 + math.cos(q) * .75, 254 + math.sin(q) * .75, .2, 990 + i, y=0, block=False) for i, q in enumerate(a)]; [bx(104 + math.cos(q) * 2.2, .22, 254 + math.sin(q) * 2.2, 1.3, .32, .4, 'wood', rgb('#6E5638'), -q + 1.57, ch=.1) for q in (.5, 2.4, 4.3)]; BUSY.append((101, 107, 251, 257))
    at(122, 236); camp.tower(121, 232, 4.6); LADDERS.append((119.4, 122.6, 230.3, 233.6, 121, 229.85, 0, 4.68)); BUSY.append((118, 124, 228, 235)); [bags(-x, 24 - z, a, l, 4, 90 + i) for i, (x, z, a, l) in enumerate(((96, 234, .1, 3.4), (110, 232, -.1, 3), (122, 246, 1.5, 3), (86, 262, 1.4, 3)))]; at(100, 240); camp.wreck(90.5, 238, 1.2, '#7A6A4A', 6); BUSY.append((87, 94, 234, 242))

def ends():
    "the roadblock in the south, the fallen mountain in the north"
    at(64, 6); r = random.Random(8)
    for x in np.arange(40, 90, 2.42):
        if 62 < x < 70: continue
        at(x, 3); hesco(-x, 24 - 3, 2.36, 1.3, 2.3, seed=600 + int(x)); hesco(-x, 24 - 3, 2.3, 1.1, 1.2, seed=650 + int(x)) if False else None
    rect(36, 62, 2.2, 3.8); rect(70, 94, 2.2, 3.8); rect(62, 70, -1.4, -.4); [bx(66 - 3.6 + i * .8, 1.05, -.9, .8, .11, .09, 'metal', rgb('#B23A2A' if i % 2 else '#D8D2C2'), ch=.01) for i in range(10)]; [bx(62.2 + e, .6, -.9, .35, 1.2, .35, 'metal', rgb('#55524A'), ch=.03) for e in (0, 7.6)]; barrier(-64.4, 24 - 7.2, .1, 3); barrier(-68.4, 24 - 12, .1, 4); bags(-60.4, 24 - 6.4, 0, 3, 5, 8); bags(-73, 24 - 6.4, 0, 3, 5, 9); camp.coil(42, 3, 61, 3, 2.2); camp.coil(71, 3, 88, 3, 2.2); at(78, 10); camp.tent(80, 16, 9, 5.4); BUSY.append((76, 84, 10, 22)); drum(-74.6, 24 - 9, '#4F5A3C'); drum(-75.3, 24 - 9.2, '#7A3A2A'); BUSY.append((56, 76, 0, 14)); camp.lamp(59.6, 9.4)
    for i in range(150):
        x, z = 196 + r.gauss(0, 13), 351 + r.gauss(0, 4.5) + abs(r.gauss(0, 2))
        if z > 341: e = r.uniform(.7, 2.9); boulder(x, min(z, 359), e, 1200 + i, y=max(0, (z - 345) * .42) + r.random(), tall=r.uniform(.7, 1), block=True)
    rect(170, 222, 349, 356)

def crash():
    "where it came down: a scar in the ground, scorched earth, what tore off"
    x0, z0 = 296, 222; at(x0, z0); geo.mapped = False; t, u = np.meshgrid(np.linspace(0, 1, 26), np.linspace(-1, 1, 9), indexing='ij'); X, Z = 279 + t * 17 - u * .6, 205 + t * 15 + u * 2.1 * (.6 + .5 * t); k = noise2(X * .8, Z * .8, 77, 3); Y = .05 + .42 * np.exp(-((np.abs(u) - .72) / .2) ** 2) * np.sin(t * math.pi) ** .5 + .1 * (k - .5); Y[[0, -1]] = -.05; Y[:, [0, -1]] = -.05; P = np.stack([-X, 24 - Z, Y], 2); N = np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1)); N /= np.linalg.norm(N, axis=2)[..., None] + 1e-9; N *= np.sign(N[..., 2:] + 1e-9); grid(P, 'dirt', np.array(rgb('#8A7252')) * (.8 + .5 * k[..., None]), N); geo.mapped = False; r = random.Random(4); BUSY.append((288, 305, 214, 230)); BUSY.append((277, 292, 203, 216))
    for i in range(60): a = r.random() * 6.3; q = r.uniform(3, 15); x, z = x0 - 3 + math.cos(a) * q, z0 - 3 + math.sin(a) * q; at(x, z); s = r.uniform(.12, .6); bx(x, .05 + s * .1, z, s, .03, s * r.uniform(.3, .9), 'metal', rgb(r.choice(('#4F5A3C', '#6A6C62', '#3E3B34', '#8E8A80'))), r.random() * 6.3, ch=0, small=True, jit=.03, rnd=r)
    SPOTS['crash'] = (x0, z0, 215)

SPOTS = dict(south=(66, 14, 0), town=(160, 142, 90), well=(158.4, 143.6, 0), bridge=(*BRIDGE, 0), camp=(104, 247, 0), farm=(220, 58, 0), farmdoor=(230, 76, 180), north=(206, 330, 315), bend=(118, 124, 45), pass1=(84, 80, 25), bowl=(284, 214, 30))
def build():
    parts.clear(); solid.clear(); camp.windows.clear(); geo.off = (0., 0.); shelves(); land(); village(); farm(); caves(); crash(); ends(); stones(); beyond(); return parts, []

def write(folder):
    D = lambda X, Z: edge(X, Z); s = 1.; out = []; a = np.arange(0, SIZE, s) + s / 2; X, Z = np.meshgrid(a, a, indexing='ij'); d = D(X, Z); H = height(X, Z, d); rim = (d > .15) & (d < 3.4); seen = np.zeros_like(rim)
    for i in range(len(a)):      # the foot of the cliffs, in strips a metre wide
        j = 0
        while j < len(a):
            if not rim[i, j]: j += 1; continue
            k = j
            while k < len(a) and rim[i, k] and k - j < 6 and abs(H[i, k] - H[i, j]) < 1.6: k += 1
            out.append((a[i] - s / 2, a[i] + s / 2, a[j] - s / 2, a[k - 1] + s / 2, max(2.6, float(H[i, j:k].min())))); j = k
    full = np.full((int(SIZE / .25), int(SIZE / .25)), 0.)
    import roofs; roofs.C = .25
    soup = [q[0] for (m, b, k), v in parts.items() if b < 64 and k != 'small' and m != 'dirt' for q in v]; T = np.concatenate(soup); T = np.stack([-T[..., 0], T[..., 2], 24 - T[..., 1]], 2); roofs.above(T[T[:, :, 1].max(1) < 6], full, 0, 0)
    for x0, x1, y0, y1 in solid:
        r = (-x1, -x0, 24 - y1, 24 - y0); c = full[max(0, int(r[2] * 4)):int(r[3] * 4) + 1, max(0, int(r[0] * 4)):int(r[1] * 4) + 1]; out.append((*r, float(np.percentile(c, 70)) if c.size else 2.))
    for wx, wy, al, wd in camp.windows: X_, Z_ = -wx, 24 - wy; out.append((X_ - wd / 2, X_ + wd / 2, Z_ - .23, Z_ + .23, 1.) if al == 'x' else (X_ - .23, X_ + .23, Z_ - wd / 2, Z_ + wd / 2, 1.))      # the wall left under a window
    lines = ['S %.2f %.2f %.2f %.2f %.2f' % q for q in out] + ['T %.2f %.2f %.2f %.2f %.2f %.2f %d %.2f' % q for q in LADDERS] + ['N %.2f %.2f %.2f' % (x, y, z) for x, z, y in RIDGES] + ['B %s %.2f %.2f %d' % (n, *v) for n, v in SPOTS.items()]
    for i in range(0, len(ROADL) - 3, 3): a_, b_ = ROADL[i], ROADL[i + 3]; q = (min(a_[0], b_[0]) - 3, max(a_[0], b_[0]) + 3, min(a_[1], b_[1]) - 3, max(a_[1], b_[1]) + 3); q[2] > 2 and q[3] < 346 and lines.append('R %.1f %.1f %.1f %.1f' % q)
    for L in LINES[1:]:
        for i in range(0, len(L) - 6, 6): a_, b_ = L[i], L[i + 6]; w = 3; lines.append('L %.1f %.1f %.1f %.1f' % (min(a_[0], b_[0]) - w, max(a_[0], b_[0]) + w, min(a_[1], b_[1]) - w, max(a_[1], b_[1]) + w))
    lines += ['P 130 200 108 178 The village', 'P 80 128 228 278 The caves', 'P 196 240 40 92 The farm', 'P 270 312 200 246 The bowl', 'P 226 262 276 306 The bridge']
    PAST = {(121, 127): (122.9, 124.3), (127, 130): (129.6, 126.8), (132, 133): (133.4, 130.8)}      # round the burnt truck, not through it
    for i in range(0, len(ROADL) - 1, 2): q = tuple(ROADL[i]); lines.append('W %.2f %.2f 0 0' % PAST.get((round(q[0]), round(q[1])), q))
    open(folder + '/city.txt', 'w').write('\n'.join(lines) + '\n'); a = np.arange(SIZE + 1.); X, Z = np.meshgrid(a, a); d = D(X, Z); Y = -np.minimum(height(X, Z, d), 0); 
    for x, z in FORDS: Y[np.hypot(X - x, Z - z) < 5.0] = 0
    gone = Y.copy(); Y[near(BRIDGEL, X, Z) < 2.6] = 0      # the third part: how it lies once the bridge is gone
    open(folder + '/low.bytes', 'wb').write((Y * 100).clip(0, 255).astype('u1').tobytes() + (d < 0).astype('u1').tobytes() + (gone * 100).clip(0, 255).astype('u1').tobytes()); print(len(lines), 'lines')
if __name__ == '__main__':
    print('crossings', CROSS); P, _ = build(); by = {}
    for (m, b, s), v in P.items(): k = m + ' ' + s; by[k] = by.get(k, 0) + sum(len(a[0]) for a in v)
    print(by, sum(by.values()), len(solid)); from PIL import Image
    a = np.arange(0, 360, .5); X, Z = np.meshgrid(a, a); d = edge(X, Z); H = height(X, Z, d); gy, gx = np.gradient(H, .5); sh = np.clip(.75 + .5 * (-gx * .6 + gy * .5) / np.sqrt(1 + gx * gx + gy * gy), .2, 1.3)[..., None]; c = np.where(d[..., None] < 0, np.array([190, 165, 125.]), np.array([150, 125, 95.])) * sh; c[(near(ROADL, X, Z) < 3) & (d < 0) & (H > -.5)] = (225, 205, 165); c[H < -.5] = (120, 110, 95)
    im = Image.fromarray(c.clip(0, 255).astype('u1')); from PIL import ImageDraw; dr = ImageDraw.Draw(im)
    for x0, x1, y0, y1 in solid: dr.rectangle([-x1 * 2, (24 - y1) * 2, -x0 * 2, (24 - y0) * 2], outline=(60, 40, 30))
    for l in LADDERS: dr.rectangle([l[0] * 2, l[2] * 2, l[1] * 2, l[3] * 2], outline=(0, 120, 255)); dr.ellipse([l[4] * 2 - 3, l[5] * 2 - 3, l[4] * 2 + 3, l[5] * 2 + 3], fill=(0, 120, 255))
    for x, z, y in RIDGES: dr.ellipse([x * 2 - 3, z * 2 - 3, x * 2 + 3, z * 2 + 3], fill=(230, 40, 30))
    for n, v in SPOTS.items(): dr.text((v[0] * 2, v[1] * 2), n, fill=(255, 255, 0))
    im.transpose(Image.FLIP_TOP_BOTTOM).save('/tmp/ridge.png')
