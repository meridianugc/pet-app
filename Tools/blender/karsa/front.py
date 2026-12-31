"""Sorvin, the winter front, where your own company fights (contractor build 8): python3 bake.py <out> /tmp/ftiles front

360 by 360 metres, x east and z north like the city. A small town in the snow: the checkpoint and the station in the south,
flats round a square with a bread line, a school, a church, a grain elevator that sees everything. Then our trench, two
hundred paces of craters and wire, their trench, a farm with a cellar and three big guns behind it. Birches on both sides.
city.txt says what stops you and how tall it is; low.bytes how deep the trenches and craters are, and where the floor is.
The ground pictures are its own (snowtile.py): 'dirt' is snow here and 'rock' is frozen earth."""
import math, random
import numpy as np
import geo, camp, ridge, quay
from geo import cbox, tube, rgb, noise2, grid, hull, barrier, bags, drum, crate, wire, heap, put, solid, parts, rot
from quay import cyl, lying, pipe, rail, ladder, words, stop, wall, office, desk, lorry, wheel, STOPS, LADDERS, PERCH, DR, WN
MX = 0.0; SIZE = 360; CELL = 45.; g, bx, rect, table = camp.g, camp.bx, camp.rect, camp.table; at = ridge.at
geo.TILE['rock'] = 3.4; geo.TILE['dirt'] = 5.0
FRONT = lambda name, axis, c: {'dirt': 3.6, 'rock': 6, 'road': 4.6, 'plaster': 6, 'concrete': 4.6, 'metal': 5, 'brick': 6}.get(name, 6)
AIM = dict(dirt=.56, rock=.19, road=.15, concrete=.33)
SUNC = np.array([1, .84, .66]) * 1.9
LEAST = np.array([.13, .14, .155])      # a room with snow outside is never black
def sky(d):
    "a white winter sky with the sun behind thin cloud"
    up = np.clip(d[:, 2], 0, 1)[:, None]; h = np.array([.80, .84, .90]); z = np.array([.52, .60, .72]); return 1.25 * (h + (z - h) * up ** .8)
def look(l): n, t, *q = l.split(); return '' if 'nan' in l or n in ('salt', 'saltfloor', 'glow', 'timber') else l

# ---------- how the ground lies ----------
DEEP = 1.75
def zig(x0, x1, z, step, jog, up=0):
    "a trench that never runs straight: floor two metres wide, on whole metres"
    R = []; x = x0; k = up
    while x < x1:
        e = min(x + step, x1); zz = z + jog * (k % 2); R.append((x, e, zz, zz + 2)); 
        if e < x1: R.append((e - 2, e, min(z, z + jog), max(z, z + jog) + 2))
        x = e - 2 if e < x1 else x1; k += 1
    return R
OURS = zig(18, 336, 204, 14, 5) + [(96, 98, 178, 204), (96, 98, 204, 211), (236, 238, 184, 211), (158, 160, 190, 209), (96, 104, 178, 180), (228, 238, 184, 186)]
THEIRS = zig(30, 340, 284, 13, -5, 1) + [(128, 130, 279, 312), (128, 140, 310, 312), (246, 248, 279, 306), (246, 262, 304, 306), (196, 198, 279, 298), (62, 64, 279, 300)]
SAP = [(196, 198, 209, 232), (186, 198, 230, 232), (186, 188, 230, 244)]      # one that was dug toward them and given up
DUG = [(110, 116, 212, 216), (222, 228, 212, 216), (166, 172, 197, 201), (150, 156, 273, 277), (270, 276, 287, 291)]      # dugouts: log roofs at ground level
r_ = random.Random(31); CRATERS = [(r_.uniform(20, 340), r_.uniform(216, 276), r_.uniform(1.6, 4.2)) for _ in range(64)] + [(150, 176, 3.2), (206, 188, 2.6), (62, 192, 3.6), (300, 190, 3), (184, 150, 2.2), (128, 142, 2.4), (236, 128, 2.0), (92, 74, 2.2), (270, 100, 2.6), (300, 300, 2.6), (90, 308, 3), (210, 316, 2.6)]
ROADS = [((176, -10), (185, 262)), ((20, 48), (345, 56)), ((56, 118), (330, 125)), ((246, 56), (253, 118)), ((92, 125), (98, 172)), ((176, 262), (184, 346)), ((184, 324), (330, 331))]
LINES_ = [np.array(q, float) for q in ([(180, -30), (180, 262)], [(20, 52), (345, 52)], [(56, 121.5), (330, 121.5)])]
def box_d(X, Z, a, b, c, d): return np.maximum(np.maximum(a - X, X - b), np.maximum(c - Z, Z - d))
def trench(X, Z):
    "how far from a trench floor"
    d = np.full(np.shape(X), 1e9)
    for q in OURS + THEIRS + SAP: d = np.minimum(d, box_d(X, Z, *q))
    return d
def low(X, Z):
    "how deep, at whole metres: the game lays the same numbers under everybody's feet"
    d = trench(X, Z); y = DEEP * np.clip(1 - np.clip(d, 0, None), 0, 1)
    for x, z, r in CRATERS: q = np.hypot(X - x, Z - z) / r; y = np.maximum(y, .30 * r * .72 * np.clip(1 - q * q, 0, 1))
    return np.where(y < .06, 0, y)
def isroad(X, Z):
    m = np.zeros(np.shape(X), bool)
    for (a, b), (c, d) in ROADS: m |= (X >= a) & (X <= c) & (Z >= b) & (Z <= d)
    return m
SQUARE = (150, 214, 92, 118)
BUSY = ridge.BUSY
def busy(x, z, e): return any(a - e < x < b + e and c - e < z < d + e for a, b, c, d in BUSY)

def land():
    "a metre at a time, so what you see is what you stand on"
    n = SIZE; a = np.arange(0, SIZE + 1.); X, Z = np.meshgrid(a, a, indexing='ij'); L = low(X, Z); T = trench(X, Z); f = noise2(X * .21 + 4, Z * .21 + 9, 3, 4); m = noise2(X * .04 + 8, Z * .04 + 1, 4, 4); fine = noise2(X * .8 + 3, Z * .8 + 5, 5, 3)
    rim = np.zeros_like(X); soot = np.zeros_like(X)
    for x, z, r in CRATERS: q = np.hypot(X - x, Z - z) / r; k = .7 + .6 * noise2(np.arctan2(Z - z, X - x) * 1.7 + x, q * 1.4 + z, 6, 3); rim = np.maximum(rim, .16 * np.exp(-((q - 1.15) / .22) ** 2)); soot = np.maximum(soot, np.clip(1.75 * k - q, 0, 1))
    Y = np.where(L > 0, -L, .045 * (f - .5) - .02 + np.where(isroad(X, Z), 0, np.minimum(rim, .10)))
    P = np.stack([-X, 24 - Z, Y], 2); gx, gz = np.gradient(Y); N = np.stack([gx, gz, np.ones_like(Y)], 2); N /= np.linalg.norm(N, axis=2)[..., None]
    # colours: snow, trodden snow, earth thrown out of the trenches, tar with slush on it
    churn = np.clip(1.25 - T / 3.4 + 1.1 * (fine - .5), 0, 1) * (T > 0); nomans = np.clip(1 - np.abs(Z - 246) / 44, 0, 1) * np.clip(2.6 * (m - .42) + 1.3 * (f - .5), 0, .75)
    town = np.clip(1 - np.abs(Z - 90) / 90, 0, 1) * np.clip((X - 40) / 40, 0, 1) * np.clip(2.4 * (f - .5) + .9 * (fine - .5), 0, .5); mud = np.clip(np.maximum.reduce([churn, soot * .95, nomans, town * .5]), 0, 1)[..., None]
    white = np.array(rgb('#F4F6FA')) * (.90 + .10 * f + .10 * (m - .5))[..., None]; earth = np.array(rgb('#8E7C68')) * (.7 + .5 * fine)[..., None]; snow = white * (1 - mud * .82) + earth * mud * .82
    tar = np.array(rgb('#8A8880')); rut = np.zeros_like(X)
    for l in LINES_: d = ridge.near(l, X, Z); rut = np.maximum(rut, np.exp(-((np.abs(np.abs(d) - 1.6)) / .7) ** 2) * (np.abs(d) < 4.6))
    sl = np.clip(.62 * noise2(X * .32 + 60, Z * .32 + 2, 8, 4) + .34 - .5 * rut, 0, .85)[..., None]; street = tar * .62 * (.75 + .35 * fine)[..., None] * (1 - sl) + np.array(rgb('#DADDE2')) * sl
    i, j = np.meshgrid(np.arange(n), np.arange(n), indexing='ij'); q = lambda F: (F[i, j] + F[i + 1, j] + F[i, j + 1] + F[i + 1, j + 1]) / 4; mL = np.maximum.reduce([L[i, j], L[i + 1, j], L[i, j + 1], L[i + 1, j + 1]]); mm = q(mud[..., 0]); mx, mz = i + .5, j + .5
    sq = (mx > SQUARE[0]) & (mx < SQUARE[1]) & (mz > SQUARE[2]) & (mz < SQUARE[3]); road = (isroad(mx, mz) | sq) & (mL < .05) & ~((mz > 200) & (mm > .55)); bare = (mL > .3) | (mm > .72); bare &= ~road; earthc = np.array(rgb('#A89684')) * (.72 + .5 * fine)[..., None] * (1 - .25 * np.clip(L / DEEP, 0, 1))[..., None]
    # where nothing happens four squares are one
    flat = np.zeros((n, n), bool); e = [mL < .001, np.abs(gx[:-1, :-1]) < .2]; quiet = (mL < .001) & ~road & ~bare & (mm < .12); quiet &= (np.maximum.reduce([rim[i, j], rim[i + 1, j + 1], rim[i + 1, j], rim[i, j + 1]]) < .01); b = quiet.reshape(n // 4, 4, n // 4, 4).all((1, 3)); flat = np.repeat(np.repeat(b, 4, 0), 4, 1)
    edge = np.zeros((n // 4 + 2, n // 4 + 2), bool); edge[1:-1, 1:-1] = b; Y4 = Y.copy()
    # along the edge of a big square the small ones lie exactly on it
    for bi, bj in zip(*np.nonzero(b)):
        x0, z0 = bi * 4, bj * 4; s = np.linspace(0, 1, 5); A, B, C, D = Y[x0, z0], Y[x0 + 4, z0], Y[x0, z0 + 4], Y[x0 + 4, z0 + 4]; Y4[x0:x0 + 5, z0] = A + (B - A) * s; Y4[x0:x0 + 5, z0 + 4] = C + (D - C) * s; Y4[x0, z0:z0 + 5] = A + (C - A) * s; Y4[x0 + 4, z0:z0 + 5] = B + (D - B) * s
    P[..., 2] = Y4; geo.mapped = True
    def lay(name, I, J, s, col):
        for cx in range(8):
            for cz in range(8):
                w = (I // CELL == cx) & (J // CELL == cz); u, v = I[w], J[w]
                if len(u): geo.force = cz * 8 + cx; c4 = [(u, v), (u + s, v), (u + s, v + s), (u, v + s)]; p, no, c = ([F[k] for k in c4] for F in (P, N, col)); geo.put(name, *(np.concatenate([np.stack([h[0], h[1], h[2]], 1), np.stack([h[0], h[2], h[3]], 1)]) for h in (p, c, no)))
    bi, bj = np.nonzero(b); lay('dirt', bi * 4, bj * 4, 4, snow)
    for name, pick, col in (('road', road, street), ('rock', bare & ~road & (mL <= .3), earthc), ('dirt', ~bare & ~road & ~flat, snow)): lay(name, i[pick], j[pick], 1, col)
    geo.mapped = False; w = bare & ~road & (mL > .3); lay('rock', i[w], j[w], 1, earthc)      # trench walls carry their light at the corners: the logs in front would black out a coarse picture
    banks(); geo.force = None

def banks():
    "what the plough threw aside: snow with a wandering edge along every road, so no road is a ruled line"
    r = random.Random(9)
    for q, ((x0, z0), (x1, z1)) in enumerate(ROADS + [((SQUARE[0], SQUARE[2]), (SQUARE[1], SQUARE[3]))]):
        along = x1 - x0 > z1 - z0; a, b = (x0, x1) if along else (max(z0, -10), min(z1, 199 if q == 0 else z1))
        for e, o in ((-1, z0), (1, z1)) if along else ((-1, x0), (1, x1)):
            t = np.arange(a, b + .01, 1.); mx, mz = (t, 0 * t + o + e * .6) if along else (0 * t + o + e * .6, t); ok = ~isroad(mx, mz) & ~((mx > SQUARE[0]) & (mx < SQUARE[1]) & (mz > SQUARE[2]) & (mz < SQUARE[3])) & (low(mx, mz) < .02) & (low(mx + 1, mz) < .02) & (low(mx - 1, mz) < .02)
            for m in range(0, len(t) - 1, 9):
                u = t[m:m + 10]; k = ok[m:m + 10]
                if len(u) < 3 or not k.all(): 
                    n = int(k.argmin()) if len(k) else 0
                    if n < 3: continue
                    u = u[:n]
                f = noise2(u * .7 + q * 9, u * 0 + e * 3 + q, 21, 3); w = .25 + 1.5 * f; h = .05 + .30 * noise2(u * .5 + 4, u * 0 + q + e, 22, 3); W = np.stack([-w, -w * .55, 0 * w + .15, .9 + .4 * f, 1.8 + f], 1); Y = np.stack([0 * h - .03, h * .65, h, h * .6, 0 * h - .05], 1); O = o + e * W; U = np.repeat(u[:, None], 5, 1); X, Z = (U, O) if along else (O, U); at(float(X.mean()), float(Z.mean())); c = np.array(rgb('#E6E9EE')) * (.80 + .2 * noise2(X * 1.3, Z * 1.3, 23, 3))[..., None]; P_ = np.stack([-X, 24 - Z, Y], 2); N_ = np.cross(np.gradient(P_, axis=0), np.gradient(P_, axis=1)); N_ /= np.linalg.norm(N_, axis=2)[..., None] + 1e-9; grid(P_, 'dirt', c, N_ * np.where(N_[..., 2:] < 0, -1, 1))

def beyond():
    "the same white fields going on for ever, tree lines, a works with cold chimneys, slag heaps"
    r = random.Random(12); H = lambda X, Z: np.clip((np.maximum(np.abs(X - 180), np.abs(Z - 180)) - 190) / 160, 0, 1) * 16 * (noise2(X * .006 + 4, Z * .006 + 8, 61, 4) - .42)
    for lo, hi, st in ((-120, SIZE + 120, 10.), (-1300, SIZE + 1300, 50.)):
        a = np.arange(lo, hi + 1, st); a = np.unique(np.r_[a, 0., SIZE] if st < 20 else np.r_[a, -120., SIZE + 120.]); X, Z = np.meshgrid(a, a, indexing='ij'); Y = H(X, Z) - .03; g1, g2 = np.gradient(Y, a, a); N = np.stack([g1, g2, np.ones_like(Y)], 2); N /= np.linalg.norm(N, axis=2)[..., None]; f = noise2(X * .02 + 3, Z * .02, 7, 4)[..., None]; col = np.array(rgb('#EEF1F6')) * (.80 + .28 * f); P = np.stack([-X, 24 - Z, Y], 2)
        i, j = np.meshgrid(np.arange(len(a) - 1), np.arange(len(a) - 1), indexing='ij'); mx, mz = (a[i] + a[i + 1]) / 2, (a[j] + a[j + 1]) / 2; hole = ((mx > 0) & (mx < SIZE) & (mz > 0) & (mz < SIZE)) if st < 20 else ((mx > -120) & (mx < SIZE + 120) & (mz > -120) & (mz < SIZE + 120)); k = np.where(mx < 180, 0, 1) + 2 * np.where(mz < 180, 0, 1)
        for b in range(4): w = ~hole & (k == b); I, J = i[w], j[w]; geo.force = 64 + b + (4 if st > 20 else 0); c4 = [(I, J), (I + 1, J), (I + 1, J + 1), (I, J + 1)]; p, no, c = ([F[u] for u in c4] for F in (P, N, col)); geo.put('dirt', *(np.concatenate([np.stack([v[0], v[1], v[2]], 1), np.stack([v[0], v[2], v[3]], 1)]) for v in (p, c, no)))
    geo.force = 72; k = np.random.default_rng(4)
    for x0, z0, x1, z1, n in ((-60, 470, 460, 500, 90), (430, -60, 470, 430, 80), (-110, -80, -80, 400, 80), (-200, 640, 700, 690, 90), (620, -300, 660, 600, 90), (0, -160, 330, -150, 46), (-420, -200, -400, 500, 70)):      # tree lines, as gray combs
        for i in range(n):
            t = (i + k.random()) / n; x, z = x0 + (x1 - x0) * t + k.normal(0, 5), z0 + (z1 - z0) * t + k.normal(0, 5); h = k.uniform(8, 14); y = float(H(np.array(x), np.array(z))) - .3; w = h * k.uniform(.14, .26); c = rgb('#5C5852', k.uniform(.75, 1.15)); o = g(x, z, y); s = k.random() * 3.1
            for q in (s, s + 1.57): d = np.array([math.cos(q), math.sin(q), 0]) * w; T = [[o - d * .12, o + d * .12, o + d * .5 + (0, 0, h * .7)], [o - d * .12, o + d * .1 + (0, 0, h), o - d * .6 + (0, 0, h * .62)], [o - d * .2 + (0, 0, h * .3), o + d + (0, 0, h * .55), o + (0, 0, h * .9)], [o + d * .2 + (0, 0, h * .3), o - d * .9 + (0, 0, h * .5), o + (0, 0, h * .85)]]; put('wood', T + [t[::-1] for t in T], c)
    for x, z, h, r0 in ((520, 700, 62, 4), (548, 712, 74, 4.4), (580, 690, 56, 3.6)): cyl(x, z, -2, h, r0, 'concrete', '#8E8A84', 18); cyl(x, z, h * .8, h * .86, r0 + .1, 'concrete', '#8A4A40', 18, cap=False)
    for x, z, w, h, d in ((545, 660, 120, 24, 40), (470, 690, 50, 34, 36), (620, 680, 44, 18, 60)): bx(x, h / 2 - 2, z, w, h, d, 'concrete', rgb('#87857F'), ch=0)
    for x, z, w, h in ((-420, 620, 150, 66), (-300, 690, 120, 48), (760, 300, 140, 58)): a = np.linspace(0, 6.283, 25); q = np.linspace(1, .05, 6); grid(np.stack([np.stack([-(x + np.cos(a) * w * e * (1 + .12 * np.sin(a * 3))), 24 - (z + np.sin(a) * w * e), 0 * a + h * (1 - e) ** 1.05 - 3], 1) for e in q]), 'rock', np.array(rgb('#8A8078')))
    geo.force = None

# ---------- trenches ----------
def works():
    "boards, logs, sandbags, wire, what people leave where they live in the ground"
    r = random.Random(8); all_ = OURS + THEIRS + SAP; k = np.random.default_rng(3); inside = lambda x, z: float(trench(np.array(x * 1.), np.array(z * 1.))) <= .02
    for q, (x0, x1, z0, z1) in enumerate(all_):
        own = q < len(OURS); along = x1 - x0 >= z1 - z0; L = max(x1 - x0, z1 - z0); cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
        for i in range(int(L / .5)):      # duckboards down the middle
            t = (x0 if along else z0) + .25 + i * .5
            if r.random() < .08: continue
            X, Z = (t, cz) if along else (cx, t); at(X, Z); bx(X, -DEEP + .07, Z, .13 if along else .92, .04, .92 if along else .13, 'wood', rgb('#7A664C', r.uniform(.7, 1.1)), r.gauss(0, .04), ch=0, small=True)
        for e in (-1, 1):      # logs lying along the slope, stakes holding them
            n = max(1, int(L / 2.6))
            for i in range(n):
                t0, t1 = [(x0 if along else z0) + L * (i + u) / n for u in (.02, .98)]; o = (z0 - .02 if e < 0 else z1 + .02) if along else (x0 - .02 if e < 0 else x1 + .02); m = (t0 + t1) / 2
                X, Z = (m, o + e * .5) if along else (o + e * .5, m)
                if inside(X, Z) or inside(*((m, o + e * 1.2) if along else (o + e * 1.2, m))): continue
                at(X, Z)
                for h in range(4):
                    s = .12 + h * .23; y = -DEEP + (s) * DEEP + .05; P = [(u, o + e * s + r.gauss(0, .015)) if along else (o + e * s + r.gauss(0, .015), u) for u in (t0, m, t1)]; tube(np.array([g(p[0], p[1], y + r.gauss(0, .015)) for p in P]), .062, 'wood', rgb('#6E5C46', r.uniform(.75, 1.15)), 5)
                for u in (t0 + .3, t1 - .3): p = [(u, o + e * .04), (u, o + e * .9)] if along else [(o + e * .04, u), (o + e * .9, u)]; tube(np.array([g(*p[0], -DEEP + .1), g(*((np.array(p[0]) + p[1]) / 2), -DEEP / 2 + .16), g(*p[1], .16)]), .045, 'wood', rgb('#5E4C38'), 5)
                front = (e > 0) == own
                if along and r.random() < (.92 if front else .3): X, Z = m, o + e * 1.28; not inside(X, Z + e * .5) and (brow(-X, 24 - Z, t1 - t0 + .3, 3 if front else 2, int(X * 7 + Z)), SILL.append((t0, t1, Z)))
    solid[:] = [s for s in solid if s not in []]
    for x0, x1, z0, z1 in DUG:      # a roof of logs and earth, a black doorway: they stand beside the trench
        cx, cz = (x0 + x1) / 2, (z0 + z1) / 2; at(cx, cz); w, d = x1 - x0, z1 - z0; BUSY.append((x0 - 1, x1 + 1, z0 - 1, z1 + 1))
        u, v = np.meshgrid(np.linspace(-1, 1, 15), np.linspace(-1, 1, 11), indexing='ij'); Y = 1.15 * np.clip(1 - np.maximum(np.abs(u), np.abs(v)) ** 2.6, 0, 1) ** .6 + .12 * (noise2(u * 3 + cx, v * 3 + cz, 5, 3) - .5) - .06; f = noise2(u * 2 + cx, v * 2, 6, 3)[..., None]; grid(np.stack([-(cx + u * w / 2), 24 - (cz + v * d / 2), Y], 2), 'dirt', np.array(rgb('#EEF1F5')) * (.72 + .4 * f)); stop(x0 + .5, x1 - .5, z0 + .5, z1 - .5, 1.0)
        s = -1 if cz > 205 and cz < 240 or cz > 285 else 1; o = z0 if s < 0 else z1
        for i in range(8): X = x0 + .6 + i * (w - 1.2) / 7; tube(np.array([g(X, o - s * 1.2, .82), g(X, o, .72), g(X, o + s * .5, .66)]), .12, 'wood', rgb('#6E5C46', r.uniform(.8, 1.1)), 8, small=False, caps=True)
        bx(cx, .3, o + s * .02, w - 1.4, .74, .1, 'wood', rgb('#5A4A38'), ch=.01); bx(cx, .2, o + s * .08, .9, .8, .05, 'cloth', rgb('#3E4436'), ch=.02); pipe([(cx + 1.6, cz, .8), (cx + 1.6, cz, 1.5), (cx + 1.6, cz, 2.0)], .07, '#3A3833', 8); pipe([(cx + 1.6, cz, 2.0), (cx + 1.6, cz, 2.06), (cx + 1.6, cz, 2.12)], .13, '#3A3833', 8)
    # wire in front of both, stakes, hedgehogs, stoves, boxes
    for z, s in ((222, 1), (267, -1)):
        x = 24
        while x < 336:
            L = r.uniform(8, 14)
            if not 172 < x + L / 2 < 204 and r.random() < .88:
                for row in (0, 1.4):
                    Z = z + row + r.gauss(0, .2); at(x + L / 2, Z); camp.coil(x, Z, x + L, Z + r.gauss(0, .4), .02, .42); [pipe([(x + e, Z, -.1), (x + e + .04, Z, .5), (x + e, Z, 1.05)], .022, '#5E4A3A', 4) for e in np.arange(.3, L, 2.6)]
                stop(x, x + L, z - .4, z + 1.8, .2)      # nobody walks through it, a bullet does
            x += L + r.uniform(2.4, 5)
    for x, z in ((172, 188), (189, 188.6), (171, 226), (190, 226.5), (176, 270), (187, 271), (180, 30), (171.6, 30.4)): hedgehog(x, z, r.random() * 3)
    for x, z in ((120, 205), (200, 205.6), (264, 210), (60, 210), (300, 205), (150, 280), (230, 285), (90, 284)): at(x, z); crate(-x, 24 - z, r.random() * 3, z=-DEEP); crate(-x - 1.0, 24 - z - .1, r.random() * 3, (.7, .4, .3), z=-DEEP, col='#4F5A3C')
SILL = []
def brow(x, y, l, rows, seed):
    "bags on a parapet: one deep, some slid off, snow on top"
    r = random.Random(seed); n = int(l / .56)
    for k in range(rows):
        for i in range(n - k % 2):
            if k == rows - 1 and r.random() < .3: continue
            t = (i + .5 + .5 * (k % 2)) * .56 - l / 2; geo.bag((x + t, y + r.gauss(0, .03), .085 + k * .15), r.gauss(0, .09), rgb(r.choice(('#A08B66', '#94815E', '#8C7A58', '#8A8468')), r.uniform(.8, 1.0)), r.randrange(1 << 30))
    solid.append((x - l / 2, x + l / 2, y - .3, y + .3))
def hedgehog(x, z, a, s=1.15):
    at(x, z); R = rot(0, 0, a)
    for d in ((1, 1, 1), (-1, 1, 1), (0, -1.35, 1)): d = np.array(d, float); d /= np.linalg.norm(d); d = R @ d; c = g(x, z, s * .56); q = np.array([c - d * s, c, c + d * s]); tube(q, .075, 'metal', rgb('#6A4C3A'), 4, small=False, caps=True)
    stop(x - .5, x + .5, z - .5, z + .5, .9)

# ---------- trees ----------
def birch(x, z, h, seed, broken=False):
    k = np.random.default_rng(seed); at(x, z); m = 9; y = np.linspace(-.1, h, m); lean = k.normal(0, .035, 2); cx = x + lean[0] * y + k.normal(0, .02, m) * np.arange(m) * .5; cz = z + lean[1] * y + k.normal(0, .02, m) * np.arange(m) * .5; w = np.linspace(.055, .012, m) * (h / 4.6)
    if broken: m = 5; y, cx, cz, w = y[:m] * .7, cx[:m], cz[:m], w[:m]
    a = np.arange(7) * 2 * math.pi / 7; Q = np.stack([np.stack([-(cx[i] + np.cos(a) * w[i]), 24 - (cz[i] + np.sin(a) * w[i]), 0 * a + y[i]], 1) for i in range(m)]); c = np.array([[rgb('#D9D6CE', k.uniform(.8, 1.1)) if k.random() > .30 - .02 * i else rgb('#3A3632') for _ in range(7)] for i in range(m)]); c[0] = rgb('#4A443C'); grid(Q, 'plaster', c, wrap=True)
    T, C = [], []
    for i in range(3 if broken else 24):
        t = k.uniform(.34, .98) if not broken else k.uniform(.5, .9); j = t * (m - 1); a_ = k.random() * 6.3; o = np.array([-np.interp(j, range(m), cx), 24 - np.interp(j, range(m), cz), np.interp(j, range(m), y)]); l = h * .22 * (1.15 - t) + .25; d = np.array([math.cos(a_), math.sin(a_), 1.0]) * l * .7; s = np.cross(d, (0, 0, 1)); s /= np.linalg.norm(s) + 1e-9; b = .014 * h / 6
        tip = o + d + (0, 0, -.12 * l); mid = o + d * .55 + (0, 0, .05 * l); T += [[o - s * b, o + s * b, mid], [mid - s * b * .7, mid + s * b * .7, tip]]; C += [rgb('#5A4A40')] * 2
        for _ in range(3): e = mid + (tip - mid) * k.random(); f = np.array([k.normal(0, .3), k.normal(0, .3), k.uniform(-.55, .25)]) * l * .7; T.append([e - s * b * .6, e + s * b * .6, e + f]); C.append(rgb('#4A3A34'))
    T = np.array(T); C = np.repeat(np.array(C)[:, None], 3, 1); put('wood', np.concatenate([T, T[:, ::-1]]), np.concatenate([C, C]), small=True); stop(x - .14, x + .14, z - .14, z + .14, 2.4 if not broken else 1.6)
def fir(x, z, h, seed):
    k = np.random.default_rng(seed); at(x, z); tube(np.array([g(x, z, -.1), g(x, z, h * .5), g(x, z, h)]), [.12, .08, .02], 'wood', rgb('#4A3A2E'), 6, small=False); n = int(h * 1.5)
    for i in range(n):
        t = i / n; y = h * (.14 + .84 * t); w = h * .23 * (1 - t) ** .85 + .12; m = 11; a = np.arange(m + 1) * 2 * math.pi / m + k.random() * 6; q = w * (.62 + .38 * (np.arange(m + 1) % 2)) * k.uniform(.85, 1.1, m + 1); q[-1] = q[0]; R = np.stack([-(x + np.cos(a) * q), 24 - (z + np.sin(a) * q), 0 * a + y - w * .34], 1); o = g(x, z, y + w * .28); T = np.array([[o, R[j], R[j + 1]] for j in range(m)]); c = rgb('#2F4236', k.uniform(.8, 1.15)); put('cloth', T, np.array([[rgb('#E8ECF2') if k.random() < .75 else c, c, c]] * m)); put('cloth', T[:, ::-1], rgb('#1E2A24'))
    stop(x - .2, x + .2, z - .2, z + .2, 2.4)
def woods():
    r = random.Random(6); n = 0; got = []
    for x0, x1, z0, z1, c in ((6, 52, 222, 352, 170), (308, 354, 222, 312, 110), (60, 120, 316, 354, 70), (196, 290, 336, 354, 44), (6, 40, 130, 196, 46), (316, 354, 134, 196, 50), (8, 50, 62, 112, 28), (120, 150, 126, 150, 7), (212, 240, 96, 116, 7), (330, 354, 60, 118, 26)):
        for _ in range(c * 3):
            if c <= 0: break
            x, z = r.uniform(x0, x1), r.uniform(z0, z1)
            if busy(x, z, .8) or isroad(np.array(x), np.array(z)) or float(trench(np.array(x), np.array(z))) < 2.6 or any(abs(x - a) + abs(z - b) < 2.6 for a, b in got) or any(math.hypot(x - a, z - b) < q + .4 for a, b, q in CRATERS): continue
            got.append((x, z)); c -= 1; n += 1; front = 215 < z < 330; (fir(x, z, r.uniform(5, 9), n) if r.random() < .16 and not front else birch(x, z, r.uniform(6, 10.5), n, front and r.random() < .33))
    for i in range(60):      # what's left of the shelter belt in the middle
        x, z = 30 + i * 5.2 + r.gauss(0, 1), 247 + r.gauss(0, 2.4)
        if 172 < x < 200 or float(trench(np.array(x), np.array(z))) < 2 or r.random() < .35: continue
        birch(x, z, r.uniform(4, 8), 900 + i, r.random() < .7)
    for i in range(260):      # dead grass through the snow
        x, z = r.uniform(5, 355), r.uniform(150, 355); float(trench(np.array(x), np.array(z))) > 2 and not isroad(np.array(x), np.array(z)) and not busy(x, z, .5) and straw(x, z, r.uniform(.3, .7), i)
def straw(x, z, s, seed):
    r = random.Random(seed); at(x, z); T = []
    for i in range(9): a = r.random() * 6.3; o = g(x + r.gauss(0, .12), z + r.gauss(0, .12), -.02); l = s * r.uniform(.6, 1.1); t = o + np.array([math.cos(a) * l * .35, math.sin(a) * l * .35, l]); w = np.array([-math.sin(a), math.cos(a), 0]) * .012; T += [[o - w, o + w, t], [t, o + w, o - w]]
    put('cloth', T, rgb('#A8946A', r.uniform(.8, 1.1)), small=True)

# ---------- the town ----------
SNOW = '#F0F3F8'
def cap(x0, x1, z0, z1, y, seed=1, th=.16):
    "snow lying on something flat"
    m, n = max(3, min(14, int((x1 - x0) / 1.6) + 2)), max(3, min(14, int((z1 - z0) / 1.6) + 2)); u, v = np.meshgrid(np.linspace(0, 1, m), np.linspace(0, 1, n), indexing='ij'); e = np.minimum(np.minimum(u, 1 - u) * (x1 - x0), np.minimum(v, 1 - v) * (z1 - z0)); f = noise2(u * (x1 - x0) * .5 + seed, v * (z1 - z0) * .5, seed, 3); Y = y + th * np.clip(e / .25, 0, 1) * (.5 + .9 * f); grid(np.stack([-(x0 + u * (x1 - x0)), 24 - (z0 + v * (z1 - z0)), Y], 2), 'dirt', np.array(rgb(SNOW)) * (.88 + .16 * f[..., None]), None)
def flats(x0, x1, z0, z1, floors, tint, holes=(), ends=(), doors=(), seed=1, name=''):
    "panel flats: every flat its own window, balconies, some of it gone. holes: (face, bay from, bay to, floor from, floor to). The ground floor can be walked through"
    r = random.Random(seed); H = 2.9; at((x0 + x1) / 2, (z0 + z1) / 2); lon = x1 - x0 > z1 - z0; L = x1 - x0 if lon else z1 - z0; n = int(L / 3.1); W = L / n; c0 = np.array(rgb(tint)); BUSY.append((x0 - 2, x1 + 2, z0 - 2, z1 + 2)); top = floors * H
    faces = [('S', z0), ('N', z1)] if lon else [('W', x0), ('E', x1)]
    cut = lambda f, i, k: any(q[0] in (f, '*') and q[1] <= i <= q[2] and q[3] <= k <= q[4] for q in holes); gone = lambda i, k: any(q[0] == '*' and q[1] <= i <= q[2] and q[3] <= k <= q[4] for q in holes)
    P = lambda i, o, a=0.: ((x0 + (i + .5) * W + a, o) if lon else (o, z0 + (i + .5) * W + a))
    for f, o in faces:
        s = -1 if f in 'SW' else 1
        for i in range(n):
            for k in range(1, floors):
                y = k * H; X, Z = P(i, o); col = c0 * r.uniform(.88, 1.06)
                if gone(i, k): continue
                if cut(f, i, k):      # blown open: the slab's edge, a wall inside with paper on it
                    X2, Z2 = P(i, o - s * 3.2); bx(X2, y + H / 2, Z2, W if lon else .12, H, .12 if lon else W, 'plaster', rgb(r.choice(('#A8B49A', '#C2A88E', '#9AA8B4', '#C4B48A')), r.uniform(.6, .95)), ch=0); X3, Z3 = P(i, o - s * 1.6); bx(X3, y + .02, Z3, W if lon else 3.3, .18, 3.3 if lon else W, 'concrete', rgb('#8E8A82'), r.gauss(0, .01), ch=.02)
                    for _ in range(3): a = r.uniform(-W / 2, W / 2); p = P(i, o + s * .02, a); q = P(i, o + s * r.uniform(.2, .8), a + r.gauss(0, .2)); pipe([(*p, y), ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, y - .1), (*q, y - r.uniform(.2, .7))], .012, '#5A3A28', 4)
                    continue
                # a panel with a window in it: four strips round a hole, the frame, the dark behind, a sill
                w, a0, b0 = W * r.choice((.52, .52, .60)), .85, 2.25; F = lambda dx, yy, sx, sy, th=.18, m='concrete', cc=None, off=0., **q: bx(*(lambda p: (p[0], y + yy, p[1]))(P(i, o + s * off, dx)), sx if lon else th, sy, th if lon else sx, m, cc if cc is not None else col, **q)
                F(0, a0 / 2, W - .02, a0, ch=.02); F(0, (b0 + H) / 2, W - .02, H - b0, ch=.02); [F(e * (W + w) / 4, (a0 + b0) / 2, (W - w) / 2, b0 - a0, ch=0) for e in (-1, 1)]
                burnt = r.random() < .16; dead = r.random() < .5; F(0, (a0 + b0) / 2, w, b0 - a0, .04, 'cloth', rgb('#0E0F11' if dead or burnt else '#1C242C'), -.10, ch=0); [F(e, (a0 + b0) / 2, .06, b0 - a0, .07, 'cloth', rgb('#D8DAD6'), -.03, ch=0, small=True) for e in (-w / 2 + .03, w * .1, w / 2 - .03)]; [F(0, yy, w, .06, .07, 'cloth', rgb('#D8DAD6'), -.03, ch=0, small=True) for yy in (a0 + .03, b0 - .03)]
                if burnt: F(0, b0 + .30, w * 1.1, .62, .02, 'cloth', rgb('#26241F'), .095, ch=0, small=True)
                elif r.random() < .22: F(0, (a0 + b0) / 2, w * 1.02, b0 - a0, .03, 'wood', rgb('#9A7E58', r.uniform(.8, 1.1)), .06, ch=0)      # boarded up
                if (i + (0 if f in 'SW' else 1)) % 4 == 1 and not dead and k < floors:      # a balcony
                    F(0, .02, W * .9, .14, 1.1, 'concrete', rgb('#8E8A82'), .62, ch=.02); F(0, .55, W * .9, .95, .05, r.choice(('metal', 'cloth')), rgb(r.choice(('#7E93A0', '#8A9A7E', '#B0A48E', '#A06E5A')), r.uniform(.8, 1)), 1.14, ch=0); [F(e * W * .45, .55, .05, .95, 1.05, 'cloth', rgb('#9AA0A0', .8), .62, ch=0) for e in (-1, 1)]; F(0, 1.05, W * .9, .05, .10, 'dirt', rgb(SNOW), 1.14, ch=.02, small=True)
    # the ground floor stands on its own walls, with doors through it
    K = dict(edge='concrete', ecol=rgb('#8E8A82')); geo.mapped = True; dg = lambda f: [q[1:] for q in doors if q[0] == f]; wg = lambda a, b, D: [WN(m, 1.7) for m in np.arange(a + 2.2, b - 1.5, 3.1) if all(abs(m - d[0]) > 1.9 for d in D)]
    for f, (a, b, c, d) in dict(S=(x0, z0, x1, z0), N=(x0, z1, x1, z1), W=(x0, z0, x0, z1), E=(x1, z0, x1, z1)).items(): D = dg(f); wall(a, b, c, d, H, 'concrete', c0 * .86, .3, D + (wg(a, c, D) if f in 'SN' else wg(b, d, D)), **K)
    mid = (z0 + z1) / 2 if lon else (x0 + x1) / 2; gaps = [DR((x0 if lon else z0) + 3 + i * 6.2) for i in range(int((L - 4) / 6.2) + 1)]; (wall(x0, mid, x1, mid, H, 'plaster', rgb('#C6CFC0'), .16, gaps) if lon else wall(mid, z0, mid, z1, H, 'plaster', rgb('#C6CFC0'), .16, gaps))
    for i in range(1, int(L / 6.2)):
        q = (x0 if lon else z0) + i * L / int(L / 6.2)
        if lon: wall(q, z0, q, mid, H, 'plaster', rgb('#D8D0BA'), .14, [DR(z0 + 2.0)]); wall(q, mid, q, z1, H, 'plaster', rgb('#CCD2D4'), .14, [DR(z1 - 2.0)])
        else: wall(x0, q, mid, q, H, 'plaster', rgb('#D8D0BA'), .14, [DR(x0 + 2.0)]); wall(mid, q, x1, q, H, 'plaster', rgb('#CCD2D4'), .14, [DR(x1 - 2.0)])
    X, Z = np.meshgrid(np.linspace(x0, x1, 12 if lon else 6), np.linspace(z0, z1, 6 if lon else 12), indexing='ij'); f = noise2(X * .4, Z * .4, seed, 3)[..., None]; up = np.broadcast_to([0, 0, 1.], (*X.shape, 3)); grid(np.stack([-X, 24 - Z, 0 * X + .05], 2), 'concrete', np.array(rgb('#8A867C')) * (.7 + .5 * f), up); grid(np.stack([-X, 24 - Z, 0 * X + H - .1], 2), 'plaster', np.array(rgb('#B8B4A8')) * (.7 + .4 * f), -up); geo.mapped = False
    # slabs, end walls, roof with snow, a parapet, vents, an aerial
    keep = [i for i in range(n) if not gone(i, floors - 1)]; runs = []; 
    for i in keep: runs[-1].append(i) if runs and runs[-1][-1] == i - 1 else runs.append([i])
    for run in runs:
        a, b = run[0] * W, (run[-1] + 1) * W; q = (x0 + a, x0 + b, z0, z1) if lon else (x0, x1, z0 + a, z0 + b); cx, cz, w, d = (q[0] + q[1]) / 2, (q[2] + q[3]) / 2, q[1] - q[0], q[3] - q[2]; bx(cx, top + .08, cz, w + .3, .2, d + .3, 'concrete', rgb('#9A968C'), ch=.03); cap(q[0] + .1, q[1] - .1, q[2] + .1, q[3] - .1, top + .17, seed)
        for e in (-1, 1): (bx(cx, top + .5, cz + e * d / 2, w + .3, .7, .22, 'concrete', c0 * .9, ch=.03), bx(cx, top + .9, cz + e * d / 2, w + .34, .1, .3, 'dirt', rgb(SNOW), ch=.04)) if lon else (bx(cx + e * w / 2, top + .5, cz, .22, .7, d + .3, 'concrete', c0 * .9, ch=.03), bx(cx + e * w / 2, top + .9, cz, .3, .1, d + .34, 'dirt', rgb(SNOW), ch=.04))
        for e in range(2): X, Z = r.uniform(q[0] + 2, q[1] - 2), r.uniform(q[2] + 2, q[3] - 2); bx(X, top + .75, Z, 1.2, 1.2, 1.0, 'brick', rgb('#8E6250'), ch=.03); bx(X, top + 1.4, Z, 1.4, .12, 1.2, 'dirt', rgb(SNOW), ch=.04)
        X, Z = cx + .5, cz; pipe([(X, Z, top), (X, Z, top + 2.4), (X, Z, top + 4.6)], .03, '#6A6C6E', 5); [pipe([(X - .7 + i * .1, Z, top + 3.2 + i * .35), (X, Z, top + 3.2 + i * .35), (X + .7 - i * .1, Z, top + 3.2 + i * .35)], .012, '#6A6C6E', 3) for i in range(4)]
    for k in range(1, floors):
        lo, hi = [i for i in range(n) if not gone(i, k)][:1], [i for i in range(n) if not gone(i, k)][-1:]
        for i, e in ((lo[0], 0), (hi[0] + 1, 1)):
            q = (x0 if lon else z0) + i * W; cc = c0 * r.uniform(.88, 1.0)
            if 0 < i < n: cc = np.array(rgb(r.choice(('#A8B49A', '#C2A88E', '#9AA8B4')), .8))
            (bx(q, k * H + H / 2, (z0 + z1) / 2, .2, H - .02, z1 - z0, 'concrete', cc, ch=.02) if lon else bx((x0 + x1) / 2, k * H + H / 2, q, x1 - x0, H - .02, .2, 'concrete', cc, ch=.02))
        for i in range(n):      # floors sticking out where the rest is gone
            L_, R_ = i > 0 and not gone(i - 1, k), i < n - 1 and not gone(i + 1, k)
            if not gone(i, k) or not (L_ or R_): continue
            e = r.uniform(.4, .9) * W; q = (x0 if lon else z0) + (i * W + e / 2 if L_ else (i + 1) * W - e / 2); (bx(q, k * H, (z0 + z1) / 2 + r.gauss(0, .3), e, .2, (z1 - z0) * r.uniform(.6, .95), 'concrete', rgb('#8E8A82'), ch=.04, jit=.05, rnd=r) if lon else bx((x0 + x1) / 2 + r.gauss(0, .3), k * H, q, (x1 - x0) * r.uniform(.6, .95), .2, e, 'concrete', rgb('#8E8A82'), ch=.04, jit=.05, rnd=r))
    for i in range(n):      # what's left standing has a floor for a roof, with rubble and snow on it
        low_ = [k for k in range(1, floors) if gone(i, k)]
        if low_: q = (x0 if lon else z0) + i * W; y = low_[0] * H; R4 = (q, q + W, z0, z1) if lon else (x0, x1, q, q + W); bx((R4[0] + R4[1]) / 2, y - .02, (R4[2] + R4[3]) / 2, R4[1] - R4[0], .2, R4[3] - R4[2], 'concrete', rgb('#8E8A82'), ch=.02); cap(*R4, y + .07, seed + i, .3); [bx(r.uniform(*R4[:2]), y + .3, r.uniform(*R4[2:]), r.uniform(.4, 1.6), r.uniform(.3, .8), r.uniform(.2, .9), 'concrete', c0 * r.uniform(.8, 1), r.random() * 3, ch=.04, jit=.05, rnd=r) for _ in range(5)]
    HIGH.append((x0, x1, z0, z1, top)); stairs = ends[0] if ends else None
    if stairs: way, q = stairs; ladder(x0, x1, z0, z1, *((q, z0 - .16) if way == 'S' else (q, z1 + .16) if way == 'N' else (x0 - .16, q) if way == 'W' else (x1 + .16, q)), way, top + .16)
    for i in keep[1::5]: p = P(i, z0 + 1.0 if lon else x0 + 1.0); q = P(i, z1 - 1.0 if lon else x1 - 1.0); PERCH.extend([(*p, top + .2), (*q, top + .2)])
HIGH = []
def cottage(x0, x1, z0, z1, h, col, S=(), N=(), E=(), W=(), inner=(), seed=1, ruin=False, frame='#5E87A8'):
    "a village house: brick or boards, blue window frames, a steep roof with snow on it"
    r = random.Random(seed); at((x0 + x1) / 2, (z0 + z1) / 2); BUSY.append((x0 - 1.6, x1 + 1.6, z0 - 1.6, z1 + 1.6)); mat = r.choice(('brick', 'plaster', 'wood', 'brick')); geo.mapped = True; K = dict(edge='brick', ecol=rgb('#8E5A48'), ragged=1.6 if ruin else 0, seed=seed)
    for (a, gaps) in (((x0, z0, x1, z0), S), ((x0, z1, x1, z1), N), ((x0, z0, x0, z1), W), ((x1, z0, x1, z1), E)): wall(*a, h, mat, rgb(col), .32, gaps, **K)
    for a in inner: wall(*a[:4], h, 'plaster', rgb('#B8C0B4'), .16, a[4])
    X, Z = np.meshgrid(np.linspace(x0, x1, 7), np.linspace(z0, z1, 7), indexing='ij'); f = noise2(X * .6, Z * .6, seed, 3)[..., None]; up = np.broadcast_to([0, 0, 1.], (*X.shape, 3)); grid(np.stack([-X, 24 - Z, 0 * X + .06], 2), 'wood', np.array(rgb('#8A7252')) * (.7 + .5 * f), up)
    if not ruin: grid(np.stack([-X, 24 - Z, 0 * X + h - .06], 2), 'plaster', np.array(rgb('#C4C0B0')) * (.75 + .35 * f), -up)
    geo.mapped = False
    for gaps, al, c in ((S, 1, z0), (N, 1, z1), (W, 0, x0), (E, 0, x1)):
        for m, w, lo, hi in gaps:
            for e, q in ((-w / 2 - .05, 0), (w / 2 + .05, 0)): bx(m + e if al else c, (max(lo, 0) + hi) / 2, c if al else m + e, .12 if al else .42, hi - max(lo, 0) + .2, .42 if al else .12, 'cloth', rgb(frame), ch=.01)
            for y in ((hi + .08, lo - .05) if lo > 0 else (hi + .08,)): bx(m if al else c, y, c if al else m, w + .34 if al else .46, .13, .46 if al else w + .34, 'cloth', rgb(frame, 1.08), ch=.02)
            lo > 0 and bx(m if al else c, lo + .02, c if al else m, w + .2 if al else .5, .06, .5 if al else w + .2, 'dirt', rgb(SNOW), ch=.02, small=True)
    along = x1 - x0 >= z1 - z0; ov = .45; rise = (z1 - z0 if along else x1 - x0) * .36; cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    for e in (-1, 1):
        if along: A, B, C, D = g(x0 - ov, cz + e * ((z1 - z0) / 2 + ov), h - .12), g(x1 + ov, cz + e * ((z1 - z0) / 2 + ov), h - .12), g(x1 + ov, cz, h + rise), g(x0 - ov, cz, h + rise)
        else: A, B, C, D = g(cx + e * ((x1 - x0) / 2 + ov), z0 - ov, h - .12), g(cx + e * ((x1 - x0) / 2 + ov), z1 + ov, h - .12), g(cx, z1 + ov, h + rise), g(cx, z0 - ov, h + rise)
        m, n = 13, 8; u, v = np.meshgrid(np.linspace(0, 1, m), np.linspace(0, 1, n), indexing='ij'); Q = (A[None, None] * (1 - u[..., None]) + B * u[..., None]) * (1 - v[..., None]) + (D * (1 - u[..., None]) + C * u[..., None]) * v[..., None]; f = noise2(u * 4 + seed, v * 4 + e, seed, 3)
        S_ = Q.copy(); S_[..., 2] += .05 + .20 * np.clip(np.minimum(np.minimum(u, 1 - u) * 14, (v + .02) * 10), 0, 1) * (.45 + .9 * f); hole = (noise2(u[:-1, :-1] * 3 + seed * 3, v[:-1, :-1] * 3 + e * 2, 9, 3) > (.44 if ruin else 9)); 
        for i in range(m - 1):
            for j in range(n - 1):
                if hole[i, j]: continue
                q = [S_[i, j], S_[i + 1, j], S_[i + 1, j + 1], S_[i, j + 1]]; t = [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]; t = t if np.cross(q[1] - q[0], q[2] - q[0])[2] > 0 else [w[::-1] for w in t]; k = .86 + .16 * f[i, j]; bare = f[i, j] < .34; put('metal' if bare else 'dirt', t, rgb('#7E5A4C' if bare else SNOW, k)); p = [Q[i, j], Q[i + 1, j], Q[i + 1, j + 1], Q[i, j + 1]]; t = [[p[0], p[1], p[2]], [p[0], p[2], p[3]]]; put('wood', t if np.cross(p[1] - p[0], p[2] - p[0])[2] < 0 else [w[::-1] for w in t], rgb('#5E4C3A'))
        for a, b in ((A, B), (A, D), (B, C)): tube(np.array([a, (a + b) / 2, b]), .06, 'wood', rgb(frame, .9), 5)
    for e in (0, 1):      # the gable ends
        if ruin and e: continue
        q = ([g(x0 if e == 0 else x1, z0, h), g(x0 if e == 0 else x1, z1, h), g(x0 if e == 0 else x1, cz, h + rise)] if along else [g(x0, z0 if e == 0 else z1, h), g(x1, z0 if e == 0 else z1, h), g(cx, z0 if e == 0 else z1, h + rise)]); put('wood', [q, q[::-1]], rgb('#8A7A62' if seed % 2 else frame, .9))
    X, Z = (cx + (x1 - x0) * .2, cz + .5) if along else (cx + .5, cz + (z1 - z0) * .2); bx(X, h + rise * .9, Z, .62, 1.9, .62, 'brick', rgb('#8E5A48'), ch=.03); bx(X, h + rise * .9 + 1.0, Z, .74, .14, .74, 'dirt', rgb(SNOW), ch=.05)
    if ruin: heap(-(x1 - 1.5), 24 - cz, 2.2, 2.2, .9, 60, seed + 50)
def fence(x0, z0, x1, z1, seed=1, col='#7A8E8A', h=1.15):
    r = random.Random(seed); L = math.hypot(x1 - x0, z1 - z0); n = int(L / .2); at((x0 + x1) / 2, (z0 + z1) / 2); yaw = 0 if z0 == z1 else math.pi / 2; run = None
    for i in range(n):
        t = (i + .5) / n; x, z = x0 + (x1 - x0) * t, z0 + (z1 - z0) * t
        if noise2(np.array(t * L * .3 + seed), np.array(seed * 1.), 3, 2) > .72: continue
        bx(x, h / 2 + r.gauss(0, .03), z, .13, h, .025, 'wood', rgb(col, r.uniform(.75, 1.1)), yaw + r.gauss(0, .02), ch=0, small=True); i % 3 == 0 and bx(x, h + .06, z, .16, .06, .08, 'dirt', rgb(SNOW), yaw, ch=.02, small=True)
    for y in (.3, .9): bx((x0 + x1) / 2, y, (z0 + z1) / 2, L, .07, .05, 'wood', rgb(col, .7), yaw, ch=0)
    stop(min(x0, x1) - .06, max(x0, x1) + .06, min(z0, z1) - .06, max(z0, z1) + .06, h)
def pole(x, z, h=7.6, arm=True, lean=0.): at(x, z); tube(np.array([g(x, z, -.2), g(x + lean * .5, z, h / 2), g(x + lean, z, h)]), [.12, .10, .08], 'wood', rgb('#6E6254'), 7, small=False); arm and bx(x + lean, h - .4, z, 1.5, .1, .1, 'wood', rgb('#5E5244'), ch=.01); [cyl(x + lean + e, z, h - .34, h - .16, .05, 'cloth', '#C8CCD0', 6, small=True) for e in (-.6, 0, .6)]; stop(x - .14, x + .14, z - .14, z + .14, h)

def town():
    r = random.Random(17)
    flats(198, 244, 62, 74, 5, '#A9B0B2', [('S', 9, 11, 2, 4), ('N', 3, 5, 3, 4), ('N', 10, 11, 1, 2)], [('N', 221)], [('S', *DR(209)), ('N', *DR(215)), ('S', *DR(235)), ('N', *DR(237))], 1)
    flats(222, 234, 132, 170, 5, '#B4AEA0', [('*', 0, 3, 3, 4), ('*', 0, 1, 2, 2), ('W', 6, 7, 2, 3), ('E', 8, 9, 1, 3)], [('W', 164)], [('W', *DR(144)), ('E', *DR(150)), ('E', *DR(163)), ('S', *DR(228))], 2)
    flats(118, 166, 62, 74, 5, '#A2AAB0', [('*', 11, 14, 2, 4), ('S', 5, 7, 2, 3), ('N', 2, 3, 1, 1), ('N', 8, 9, 3, 4)], [('N', 131)], [('S', *DR(126)), ('N', *DR(139)), ('S', *DR(152)), ('N', *DR(158))], 3)
    flats(262, 274, 66, 110, 4, '#B0A698', [('E', 3, 5, 1, 3), ('W', 9, 10, 2, 3)], [('W', 98)], [('W', *DR(78)), ('E', *DR(90)), ('W', *DR(104))], 4)
    for x, z, w, d, h, s in ((161, 78.5, 6, 3.6, 1.5, 1), (222, 128, 6.5, 4, 1.7, 2), (239, 137, 4, 6, 1.4, 3), (229, 58, 4, 2.6, 1.0, 4), (111, 68, 4, 4, 1.0, 5)): at(x, z); heap(-x, 24 - z, w, d, h, 210, 300 + s)
    # the school: two wings and a yard with a slide in it
    office(118, 146, 92, 104, 3.8, '#B8A890', [WN(122), WN(126), DR(132, 2), WN(138), WN(142)], [WN(123), DR(129), WN(135), WN(141)], [DR(98)], [WN(98)], ((127, 92, 127, 104, [DR(98)]), (137, 92, 137, 104, [DR(101)])), None, 'W', 101.6, 11); words('SCHOOL No. 4', 132, 3.9, 92, 'S', .62, '#4A5E74', dx=.2); cap(118.4, 145.6, 92.4, 103.6, 3.95, 3)
    office(100, 112, 90, 108, 3.6, '#A89C8A', [WN(106)], [DR(106)], [WN(95), WN(103)], [DR(98), WN(104)], ((100, 99, 112, 99, [DR(103)]),), None, 'E', 93, 12); cap(100.4, 111.6, 90.4, 107.6, 3.75, 4)
    for x, z in ((121, 95.5), (121, 99), (124, 95.5), (124, 99), (131, 96), (134, 96), (131, 101), (140, 95.6), (143, 95.6), (140, 100), (103, 93.6), (107, 93.6), (103, 103), (108, 104)): at(x, z); table(x, z, 1.2, .55, .72); bx(x, .42, z + .62, .8, .05, .4, 'wood', rgb('#8A6E4A'), ch=.01); bx(x, .7, z + .8, .8, .4, .04, 'wood', rgb('#8A6E4A'), ch=.01)
    at(126, 84); pipe([(124, 84, 0), (124, 84, 1.1), (124, 84, 2.2)], .04, '#B0503E'); pipe([(125, 84, 0), (125, 84, 1.1), (125, 84, 2.2)], .04, '#B0503E'); pipe([(125, 84.0, 1.9), (126.2, 84, 1.0), (127.6, 84, .3)], .16, '#C2A23E', 8, small=False); stop(123.8, 126, 83.7, 84.3, 1.2); [pipe([(130 + e, 84, 0), (130 + e, 84, 1.2), (130 + e, 84, 2.3)], .04, '#3E7A9A') for e in (0, 3)]; pipe([(130, 84, 2.3), (131.5, 84, 2.3), (133, 84, 2.3)], .04, '#3E7A9A'); [pipe([(131 + e, 84, 2.3), (131 + e, 84.1, 1.4), (131 + e, 84.2, .6)], .012, '#6A6C6E', 4) for e in (0, .5)]; bx(131.25, .6, 84.2, .56, .04, .24, 'wood', rgb('#8A6E4A'), ch=.01)
    # the church, white with a blue dome: nobody has hit it yet
    x, z = 84, 92; at(x, z); geo.mapped = True; W_ = rgb('#D8D6CE')
    wall(76, 84, 92, 84, 6.2, 'plaster', W_, .5, [DR(84, 1.8), (79, .9, 1.7, 4.3), (89, .9, 1.7, 4.3)]); wall(76, 104, 92, 104, 6.2, 'plaster', W_, .5, [(80, .9, 1.7, 4.3), (88, .9, 1.7, 4.3)]); wall(76, 84, 76, 104, 6.2, 'plaster', W_, .5, [(89, .9, 1.7, 4.3), (95, .9, 1.7, 4.3), (101, .9, 1.7, 4.3)]); wall(92, 84, 92, 104, 6.2, 'plaster', W_, .5, [(89, .9, 1.7, 4.3), DR(95), (101, .9, 1.7, 4.3)])
    X, Z = np.meshgrid(np.linspace(76, 92, 8), np.linspace(84, 104, 8), indexing='ij'); up = np.broadcast_to([0, 0, 1.], (8, 8, 3)); grid(np.stack([-X, 24 - Z, 0 * X + .06], 2), 'concrete', rgb('#9A948A'), up); grid(np.stack([-X, 24 - Z, 0 * X + 6.1], 2), 'plaster', rgb('#C8C6BE'), -up); geo.mapped = False; BUSY.append((74, 94, 82, 106)); bx(84, 6.3, 94, 17, .3, 21, 'plaster', W_, ch=.06); cap(75.8, 92.2, 83.8, 104.2, 6.45, 9, .3); cyl(84, 95, 6.3, 11.4, 3.3, 'plaster', '#D8D6CE', 24, seams=2, rust=0); cyl(84, 86.5, 6.3, 12.6, 1.7, 'plaster', '#D8D6CE', 18, seams=2, rust=0)
    for cx, cz, y, q in ((84, 95, 11.4, 3.6), (84, 86.5, 12.6, 1.9)): p = np.array([(.92, 0), (1.05, .25), (1.08, .5), (.98, .8), (.74, 1.1), (.44, 1.34), (.2, 1.55), (.07, 1.8), (.02, 2.1)]); a = np.linspace(0, 6.2832, 25); f = lambda i: rgb('#3E68A0', .9 + .2 * noise2(np.array(i * .7), np.array(cx), 4, 2)); P_ = np.stack([np.stack([-(cx + np.cos(a) * w * q), 24 - (cz + np.sin(a) * w * q), 0 * a + y + h * q], 1) for w, h in p]); N_ = np.stack([np.stack([-np.cos(a), -np.sin(a), 0 * a + (.9 if h > .8 else .1 if h > .3 else -.3)], 1) for w, h in p]); grid(P_, 'cloth', rgb('#5E92D2'), N_ / np.linalg.norm(N_, axis=2)[..., None]); t = y + 2.1 * q; pipe([(cx, cz, t - .3), (cx, cz, t + .5), (cx, cz, t + 1.3)], .05, '#C8A24A', 6); pipe([(cx - .4, cz, t + .8), (cx, cz, t + .8), (cx + .4, cz, t + .8)], .04, '#C8A24A', 6)
    [bx(84 + e, .45, 90 + i * 2.2, 2.6, .07, .4, 'wood', rgb('#7A5E3E'), ch=.01) or bx(84 + e, .22, 90 + i * 2.2, 2.4, .4, .06, 'wood', rgb('#6E5236'), ch=0) or stop(84 + e - 1.3, 84 + e + 1.3, 89.8 + i * 2.2, 90.2 + i * 2.2, .5) for e in (-3, 3) for i in range(5)]; [cyl(82 + i, 102.6, 0, 1.1, .03, 'metal', '#C8A24A', 6, small=True) for i in range(5)]
    # the station, two tracks, a night train that got this far
    office(64, 88, 32, 43, 4.2, '#B49A7A', [WN(68), DR(74, 2), WN(80), WN(84)], [WN(68), DR(76, 2), WN(83)], [DR(38)], [WN(38)], ((72, 32, 72, 43, [DR(38)]),), None, 'E', 41, 13); words('SORVIN', 76, 4.4, 32, 'S', .95, '#2E4A6A', dx=.2); cap(64.4, 87.6, 32.4, 42.6, 4.35, 6)
    for i in range(3): at(80 + i * 2.6, 35.6); bx(80 + i * 2.6, .45, 35.6, 2.0, .08, .5, 'wood', rgb('#7A5E3E'), ch=.02); bx(80 + i * 2.6, .75, 35.9, 2.0, .5, .06, 'wood', rgb('#7A5E3E'), ch=.02); stop(79 + i * 2.6, 81 + i * 2.6, 35.3, 36, .8)
    for z in (22.4, 15.4):
        for q in (-.76, .76): [(at(x, z), bx(x + 5, .07, z + q, 10, .14, .07, 'metal', rgb('#6A5A4E'), ch=.01)) for x in range(4, 170, 10)]
        for i in range(248): x = 4.4 + i * .67; at(x, z); bx(x, -.0, z, .24, .1, 2.5, 'wood', rgb('#5E5042', r.uniform(.8, 1.1)), ch=.01, small=True)
    at(76, 28); bx(76, .0, 27.6, 60, .16, 5.6, 'concrete', rgb('#A8A49A'), ch=.03); [bx(48 + i * 7, 1.6, 29.6, .16, 3.2, .16, 'metal', rgb('#5E6E6A'), ch=.02) or stop(47.9 + i * 7, 48.1 + i * 7, 29.5, 29.7, 3.2) for i in range(9)]; bx(76, 3.3, 28.4, 60, .12, 3.6, 'metal', rgb('#6E7E7A'), ch=.02); cap(46, 106, 26.7, 30.1, 3.36, 7)
    for i in range(3): coach(62 + i * 25.4, 22.4, i)
    # the grain elevator: six silos and a tower, the tallest thing for thirty kilometres
    for i in range(3):
        for j in range(2): x, z = 56 + i * 7.6, 146 + j * 7.6; cyl(x, z, 0, 21, 3.75, 'concrete', '#B4B0A6', 26, seams=5, rust=.18); quay.disc(x, z, 3.75, 21, 5)
    at(82, 150); bx(82.4, 14, 149.8, 8, 28, 11, 'concrete', rgb('#A8A49A'), ch=.08); stop(78.4, 86.4, 144.3, 155.3, 28); [bx(82.4 + s * 4.02 if al else 82.4 + q, y, 149.8 + q if al else 149.8 + s * 5.52, .06 if al else 1.4, 1.1, 1.4 if al else .06, 'cloth', rgb('#14171A'), ch=0) for y in range(5, 27, 4) for q in (-2, 2) for s in (-1, 1) for al in (0, 1)]; bx(66, 22.4, 149.8, 26, 2.9, 5, 'metal', rgb('#8E8A7E'), ch=.04); bx(66, 21.1, 149.8, 24, .2, 15.4, 'concrete', rgb('#9A968C'), ch=.04); cap(54.2, 77.8, 142.4, 147.1, 21.2, 8); cap(54.2, 77.8, 152.5, 157.2, 21.2, 9); BUSY.append((50, 88, 140, 160)); HIGH.append((54, 78, 142, 157.4, 21.2)); [rail([(54.2, z), (77.8, z)], 1.0, '#6A6C6A', 21.2) for z in (142.3, 157.3)]; words('GRAIN', 82.4, 23, 144.3, 'S', 1.9, '#3E5A78', dx=.08)
    ladder(54, 78, 142.1, 157.5, 63.6, 141.94, 'S', 21.3); PERCH.extend([(58, 144, 21.25), (70, 155.6, 21.25)]); quay.shed(98, 116, 144, 162, 6, '#7E8A8E', [('S', 107, 4)], 0, '', 5) if False else None; office(94, 110, 146, 160, 4.0, '#9AA09A', [DR(102, 3)], [WN(98), WN(106)], [WN(152)], [DR(156)], (), None, 'N', 98, 14); cap(94.4, 109.6, 146.4, 159.6, 4.15, 10)
    # the village east of the flats
    D_ = lambda m: (math.floor(m) + .5, 1.15, 0, 2.05); V = lambda m: (m, 1.1, .9, 1.95); C = ['#A8644E', '#B8B4A4', '#8A7A60', '#9E5E4C', '#C4BCA8', '#7E8E80']
    for i, (x0, x1, z0, z1, q) in enumerate(((286, 296, 72, 80, 0), (304, 313, 74, 83, 0), (286, 295, 92, 100, 1), (304, 315, 96, 104, 0), (286, 296, 134, 143, 0), (302, 311, 132, 140, 1), (258, 268, 136, 144, 0), (258, 267, 156, 164, 1), (286, 296, 158, 166, 0), (304, 313, 154, 163, 0), (196, 205, 140, 148, 1), (196, 206, 160, 168, 0), (128, 137, 156, 164, 0), (142, 151, 158, 166, 1), (26, 36, 34, 42, 0), (40, 49, 72, 80, 0), (300, 309, 34, 42, 0), (318, 328, 32, 41, 0), (268, 277, 32, 41, 0))):
        m, n = (x0 + x1) / 2, (z0 + z1) / 2; cottage(x0, x1, z0, z1, 2.7, C[i % 6], [V(x0 + 2.4), V(x1 - 2.4)] if i % 2 else [V(x0 + 2.4), D_(x1 - 2.6)], [D_(m)] if i % 2 else [V(m)], [V(n)] if i % 3 else [D_(n)], [D_(n + 1.4)] if i % 3 else [V(n)], ((m, z0, m, z1, [D_(n)]),), 40 + i, q == 1, ('#5E87A8', '#6E8E6A', '#8E9AA0')[i % 3])
        if i < 14 and i % 4 != 3: fence(x0 - 4, z0 - 3.4, x1 + 1, z0 - 3.4, i); fence(x0 - 4, z0 - 3.4, x0 - 4, z1 + 1, i + 40)
        X, Z = x1 + 2.6, z0 + 1; not isroad(np.array(X), np.array(Z)) and (at(X, Z), [tube(np.array([g(X + k * .16, Z - .5, .09 + j * .15), g(X + k * .16, Z, .09 + j * .15), g(X + k * .16, Z + .5, .09 + j * .15)]), r.uniform(.06, .085), 'wood', rgb('#9A8A74', r.uniform(.75, 1.15)), 6, caps=True) for j in range(5) for k in range(8 - j % 2)], cap(X - .2, X + 1.4, Z - .5, Z + .5, .82, i), stop(X - .1, X + 1.3, Z - .5, Z + .5, .85))
    # the square: a kiosk where the bread comes, a stopped clock, benches, lamps, a dead tram? no: a bus
    office(178, 188, 106, 113, 3.0, '#C2B08A', [(183, 3.4, 1.0, 2.3)], [DR(181)], [WN(109.5)], [], (), None, 'E', 111, 15); words('BREAD', 183, 3.0, 106, 'S', .62, '#7A3A2A', dx=.2); cap(178.3, 187.7, 106.3, 112.7, 3.15, 12); bus(200, 99, .35)
    at(164, 104); cyl(164, 104, 0, 4.2, .16, 'metal', '#3E4A4E', 10); bx(164, 4.7, 104, 1.1, 1.1, .4, 'cloth', rgb('#E4E2DA'), ch=.1); [bx(164 + .13 * s, 4.7 + q, 104 + e * .21, .06, .42, .02, 'cloth', rgb('#1A1C1E'), ch=0, small=True) for e in (-1, 1) for s, q in ((0, .14), (.6, -.1))]; stop(163.8, 164.2, 103.8, 104.2, 4)
    for x in (156, 172, 196, 210): at(x, 116); camp.lamp(x, 116.8)
    for x, z in ((156, 95), (168, 95), (208, 112)): at(x, z); bx(x, .45, z, 1.9, .08, .5, 'wood', rgb('#7A5E3E'), ch=.02); [bx(x + e, .22, z, .1, .44, .44, 'concrete', rgb('#8E8A82'), ch=.02) for e in (-.7, .7)]; bx(x, .52, z, 1.7, .08, .4, 'dirt', rgb(SNOW), ch=.03, small=True); stop(x - .95, x + .95, z - .25, z + .25, .5)
    # the checkpoint
    at(180, 12); [barrier(-x, 24 - z, a, i) for i, (x, z, a) in enumerate(((174.2, 10, .1), (175.6, 16, 1.5), (186.4, 13, .1), (184.6, 20, 1.5), (174, 23, .1), (186.4, 25, 0)))]; bags(-171.5, 24 - 12, 0, 5, 6, 3); bags(-189, 24 - 16, 0, 5, 6, 4); office(188.6, 195, 4, 10, 2.8, '#8E9490', [WN(192, 1.2)], [DR(192)], [WN(7, 1.2)], [], (), None, 'E', 6, 16); cap(188.8, 194.8, 4.2, 9.8, 2.95, 13); [bx(176.4 + i * .8, 1.05, 6, .8, .11, .09, 'metal', rgb('#B23A2A' if i % 2 else '#E4E2DA'), ch=.01) for i in range(9)]; stop(175.8, 176.5, 5.7, 6.3, 1.2)
    # what's parked and what's burnt
    for i, (x, z, a, c) in enumerate(((168, 58.6, .1, '#5E4636'), (212, 47, 1.4, '#6A6E72'), (190, 86, .9, '#4E4440'), (248, 90, 1.6, '#5E4636'), (272, 121, .2, '#6A5E50'), (108, 128, 1.2, '#4E4440'), (184, 176, .5, '#5E4636'), (300, 116, 2.8, '#6E4A3A'))): at(x, z); camp.wreck(x, z, a, c, 20 + i)
    tank(204, 238, .7, '#4E5046', True); tank(150, 252, 2.6, '#5A4A3E', True); tank(186, 258, -.4, '#4A4C44', True); tank(240, 178, .1, '#5E6456', False); lorry(192, 36, math.pi, '#5A6450', None); lorry(292, 316, 1.57, '#4A4C44', None)
    for x in range(30, 340, 34): pole(x, 58.4, lean=r.gauss(0, .3)); x < 300 and wire(g(x, 58.4, 7.2), g(x + 34, 58.4, 7.2), .9)
    for z in (134, 160, 186, 216, 240): pole(172.6, z, r.uniform(5, 7.6), z < 200, r.gauss(0, .5))
def coach(x, z, i):
    "one car of the night train: blue, with a white band"
    at(x, z); c = '#2F4E86'; L = 24.0; bx(x, 1.05, z, L - .4, .5, 2.7, 'metal', rgb('#2A2C2E'), ch=.05); bx(x, 1.95, z, L, 1.3, 2.96, 'cloth', rgb(c), ch=.08); bx(x, 3.0, z, L, .85, 2.94, 'cloth', rgb('#DADCDC'), ch=.02); bx(x, 3.62, z, L, .4, 2.9, 'cloth', rgb(c), ch=.08); lying(x, z, 3.55, 1.36, L - .1, 'x', 'metal', '#8E9498', 18); cap(x - L / 2 + .4, x + L / 2 - .4, z - .9, z + .9, 4.72, i + 60, .14)
    for s in (-1, 1): [bx(x - L / 2 + 2.6 + k * 2.1, 3.0, z + s * 1.475, 1.3, .8, .04, 'cloth', rgb('#1A2026' if (k * 7 + i) % 5 else '#D8B878'), ch=.02) for k in range(10)]; [bx(x + e * (L / 2 - .9), 2.5, z + s * 1.49, .8, 2.0, .04, 'cloth', rgb('#24406E'), ch=.02) for e in (-1, 1)]
    for e in (-1, 1):
        for q in (-1.2, 1.2): f = np.array([0, 1., 0]); [tube(np.array([g(x + e * 8.4 + q, z + s * .76, .5) + f * w for w in (-.06, 0, .06)]), .46, 'metal', rgb('#4A3E36'), 16, small=False, caps=True) for s in (-1, 1)]
    stop(x - L / 2, x + L / 2, z - 1.5, z + 1.5, 4.8)
def bus(x, z, yaw):
    at(x, z); B = lambda a, y, b, w, h, d, m, c, **q: bx(x + a * math.cos(yaw) - b * math.sin(yaw), y, z + a * math.sin(yaw) + b * math.cos(yaw), w, h, d, m, rgb(c), -yaw, **q); B(0, .95, 0, 9.4, .9, 2.4, 'cloth', '#C29A3E', ch=.12); B(0, 1.9, 0, 9.3, 1.0, 2.34, 'cloth', '#1A1E22', ch=.05); B(0, 2.6, 0, 9.4, .5, 2.4, 'cloth', '#D8D4C6', ch=.16); [B(-4.2 + i * 1.4, 1.9, s * 1.18, .12, 1.0, .06, 'cloth', '#D8D4C6', ch=0) for i in range(7) for s in (-1, 1)]; B(0, 2.9, 0, 9.0, .12, 2.1, 'dirt', SNOW, ch=.05)
    for a in (-2.9, 2.9): [wheel(x + a * math.cos(yaw) - s * math.sin(yaw), z + a * math.sin(yaw) + s * math.cos(yaw), .46, .28, yaw + math.pi / 2) for s in (-1.05, 1.05)]
    for t in np.linspace(-3.8, 3.8, 7): X, Z = x + t * math.cos(yaw), z + t * math.sin(yaw); stop(X - .95, X + .95, Z - 1.25, Z + 1.25, 2.9)
def tank(x, z, yaw, col, dead):
    "a tank, or what's left of one"
    at(x, z); c, s = math.cos(yaw), math.sin(yaw); r = random.Random(int(x)); R = lambda a, b: (x + a * c - b * s, z + a * s + b * c)
    def B(a, y, b, w, h, d, m='metal', k=col, **q): p = R(a, b); bx(p[0], y, p[1], w, h, d, m, rgb(k), -yaw, **q)
    B(0, .95, 0, 2.2, .7, 6.2, 'cloth', ch=.12); B(0, 1.32, -.3, 3.3, .24, 5.6, 'cloth', ch=.08); B(0, 1.1, 2.9, 2.1, .7, .8, 'cloth', ch=.3)
    for e in (-1, 1):
        B(e * 1.38, .55, 0, .56, .2, 6.0, k='#2E2C28', ch=.06); B(e * 1.38, .1, 0, .56, .12, 5.2, k='#2E2C28', ch=.04); [B(e * 1.38, .33, q, .57, .5, .16, k='#2E2C28', ch=.03) for q in (-2.9, 2.9)]
        for i in range(6): p = R(e * 1.38, -2.3 + i * .92); f = np.array([-c, -s, 0]); q = g(*p, .42); tube(np.array([q - f * .2, q, q + f * .2]), .34, 'metal', rgb('#4A3E34' if dead else '#4A4C44'), 14, small=False, caps=True)
        B(e * 1.7, .95, -.2, .05, .5, 5.2, 'cloth', '#3E4038', ch=.01)
    o = (.5, .5) if dead else (0, 0); T = rot(0, .14 if dead else 0, -yaw + (.7 if dead else 0)); q = g(*R(o[0], o[1]), 1.45); a = np.linspace(0, 6.2832, 15)[:-1]; P = np.concatenate([np.stack([np.cos(a) * 1.35, np.sin(a) * 1.55, 0 * a], 1), np.stack([np.cos(a) * .95, np.sin(a) * 1.05, 0 * a + .72], 1)]); hull(P @ T.T + q, 'cloth', rgb(col, .95), small=False); d = T @ np.array([0, -1., 0]); d[2] = -.10 if dead else .05; tube(np.array([q + (0, 0, .36) + d * u for u in (1.2, 3.4, 5.6)]), [.12, .1, .085], 'metal', rgb(col, .9), 10, small=False, caps=True); tube(np.array([q + (0, 0, .36) + d * u for u in (3.0, 3.4, 3.8)]), .15, 'metal', rgb(col, .85), 10, small=False)
    not dead and cbox(q + (0, 0, .82), (.7, .7, .2), 'cloth', rgb(col), ch=.05); cap(x - .8, x + .8, z - .8, z + .8, 2.12 if not dead else 2.05, int(x), .1)
    for t in np.linspace(-2.6, 2.6, 5): X, Z = R(0, t); e = 1.6 * abs(c) + .8 * abs(s); f = 1.6 * abs(s) + .8 * abs(c); stop(X - e, X + e, Z - f, Z + f, 1.9)

def behind():
    "their side: a farm with a cellar, three big guns, a tent and trucks"
    D_ = lambda m: (math.floor(m) + .5, 1.15, 0, 2.05); V = lambda m: (m, 1.1, .9, 1.95)
    cottage(262, 275, 312, 321, 2.8, '#9E5E4C', [V(265), D_(268.5), V(272.4)], [D_(270)], [V(316)], [V(316)], ((269, 312, 269, 321, [D_(318)]),), 90, False, '#8E9AA0'); cottage(150, 160, 318, 327, 2.7, '#B8B4A4', [D_(153), V(157)], [V(155)], [D_(322)], [V(322)], (), 91, False); cottage(100, 109, 326, 334, 2.7, '#8A7A60', [V(104)], [D_(104)], [], [D_(330)], (), 92, True)
    for i, (x, z) in enumerate(GUNS): howitzer(x, z, 0 if i != 1 else .06)
    for x, z in ((286, 302), (292, 322), (322, 322), (252, 300)): at(x, z); [crate(-x - q % 2 * 1.0, 24 - z, .1 * q, (.95, .5, .34), z=q // 2 * .34, col='#4F5A3C') for q in range(6)]; stop(x - .5, x + 1.6, z - .4, z + .4, 1.0)
    at(328, 336); camp.tent(316, 341, 10, 6, '#8E968A', False) if False else None; [drum(-x, 24 - z, '#4F5A3C') for x, z in ((284, 334), (284.7, 334.3), (246, 322))]; stop(283.6, 285.1, 333.6, 334.7, .9)
    hedgehog(172, 300, .3); hedgehog(188, 300, 1.2); hedgehog(172, 340, .4); hedgehog(188, 341, 2)
    for x, z, a, l in ((180, 306, 1.57, 6), (262, 308, 1.57, 5), (300, 296, 1.57, 5), (242, 330, 0, 4)): at(x, z); bags(-x, 24 - z, a, l, 5, int(x + z))
GUNS = [(296, 306), (308, 304), (320, 307)]
def howitzer(x, z, yaw):
    "a big gun on its legs, pointing at the town"
    at(x, z); c = '#565C4C'; P = lambda *p: np.array([g(x + a, z + b, y) for a, y, b in p]); tube(P((0, 1.5, .8), (0, 2.6, -1.6), (0, 4.0, -4.6)), [.17, .13, .10], 'metal', rgb(c), 12, small=False, caps=True); tube(P((0, 3.8, -4.2), (0, 4.0, -4.6), (0, 4.2, -5.0)), .17, 'metal', rgb(c, .8), 10, small=False, caps=True); bx(x, 1.4, z + .4, .8, .9, 1.6, 'cloth', rgb(c), ch=.1); bx(x, 1.45, z - .7, 2.4, 1.3, .07, 'cloth', rgb(c, 1.1), ch=.02)
    for e in (-1, 1): wheel(x + e * 1.15, z, .62, .3); tube(P((e * .4, .8, .4), (e * 1.2, .5, 2.6), (e * 2.0, .16, 4.8)), .12, 'metal', rgb(c, .9), 8, small=False, caps=True); bx(x + e * 2.05, .2, z + 4.9, .5, .4, .2, 'metal', rgb('#4A4C44'), ch=.03)
    for a, b, l in ((math.pi / 2, -3.4, 4.6), (0, .6, 5.2), (0.0001, .6, 5.2)): pass
    bags(-(x + 3.4), 24 - z - .6, 0, 5, 5, int(x)); bags(-(x - 3.4), 24 - z - .6, 0, 5, 5, int(x) + 7); stop(x - 1.4, x + 1.4, z - 1, z + 1.6, 2.0); stop(x - 1.9, x + 1.9, z + 1.6, z + 4.9, .5); [cyl(x + 2.3 + i * .22, z + 3.0, 0, .62, .08, 'metal', '#B09A5A', 8, small=True) for i in range(4)]

SPOTS = dict(south=(180, 14, 0), gate=(180, 24, 0), station=(76, 46, 180), platform=(80, 28, 180), hall=(80, 39, 180), square=(182, 98, 0), bread=(183, 103.4, 0), school=(132, 88, 0), class_=(132, 98, 0), church=(84, 80, 0), nave=(84, 98, 0), elevator=(63.6, 138, 0), top=(66, 144.4, 0), t1=(98, 212, 0), t2=(160, 205, 0), t3=(238, 211, 0), t4=(300, 205, 0), back=(97, 176, 0), sap=(187, 243, 0), h1=(64, 285, 180), h2=(130, 280, 180), h3=(197, 285, 180), h4=(247, 280, 180), farm=(268, 309, 0), cellar=(272, 317, 0), guns=(308, 312, 180), north=(180, 338, 180), west=(10, 121, 90), elev_yard=(100, 140, 0), village=(300, 90, 0), wood=(28, 260, 90))
def build():
    global HX
    parts.clear(); solid.clear(); STOPS.clear(); LADDERS.clear(); PERCH.clear(); camp.windows.clear(); BUSY.clear(); SILL.clear(); HIGH.clear(); geo.off = (0., 0.); ridge.HX = np.zeros((301, 301))
    for f in (land, works, town, behind, woods, beyond): n = sum(len(a[0]) for v in parts.values() for a in v); f(); print(f.__name__, sum(len(a[0]) for v in parts.values() for a in v) - n, flush=True)
    return parts, []
def write(folder):
    out = list(STOPS)
    # everything geo files itself is a wreck, a heap, a barrier, a table or bags; bags on a parapet are knee high
    for x0, x1, y0, y1 in solid:
        r = (-x1, -x0, 24 - y1, 24 - y0); m = ((r[0] + r[1]) / 2, (r[2] + r[3]) / 2); par = any(a - .3 < m[0] < b + .3 and abs(z - m[1]) < .3 for a, b, z in SILL); out.append((*r, .46 if par else .95))
    out = [q for q in out if q[1] - q[0] > .02 and q[3] - q[2] > .02]; lines = ['S %.2f %.2f %.2f %.2f %.2f' % q for q in out] + ['T %.2f %.2f %.2f %.2f %.2f %.2f %d %.2f' % q for q in LADDERS] + ['N %.2f %.2f %.2f' % (x, y, z) for x, z, y in PERCH] + ['B %s %.2f %.2f %d' % (n, *v) for n, v in SPOTS.items()] + ['R %.1f %.1f %.1f %.1f' % (a, c, max(0, b), d) for (a, b), (c, d) in ROADS] + ['R %d %d %d %d' % SQUARE]
    lines += ['P 60 110 30 48 The station', 'P 150 214 88 118 The square', 'P 98 148 82 110 The school', 'P 50 112 138 162 The elevator', 'P 256 316 66 168 The village', 'P 20 336 200 214 Our line', 'P 30 340 276 290 Their line', 'P 244 330 296 330 The guns']
    lines += ['W 180.00 %.2f 0 0' % z for z in range(-30, 346, 6)]; open(folder + '/city.txt', 'w').write('\n'.join(lines) + '\n'); a = np.arange(SIZE + 1.); X, Z = np.meshgrid(a, a); Y = low(X, Z); land_ = (X >= 3) & (X <= 357) & (Z >= 1) & (Z <= 357); b = (Y * 100).clip(0, 255).astype('u1').tobytes(); open(folder + '/low.bytes', 'wb').write(b + land_.astype('u1').tobytes() + b); print(len(lines), 'lines', len(PERCH), 'high places', len(LADDERS), 'ladders', len(STOPS), len(solid))
if __name__ == '__main__':
    P, _ = build(); by = {}
    for (m, b, s), v in P.items(): k = m + ' ' + s; by[k] = by.get(k, 0) + sum(len(a[0]) for a in v)
    print(by, sum(by.values())); import os; os.makedirs('/tmp/fk', exist_ok=True); write('/tmp/fk')
