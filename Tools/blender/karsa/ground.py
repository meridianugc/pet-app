"""The ground of the whole city, lit with every house standing on it: python3 bake.py <out> <tiles> ground

Streets, kerbs, yards, the square, the riverbed and its bridges. Filed in squares of 45 metres (0..63), so what's far off
or behind you isn't drawn. The houses throw their shade and are left out (255)."""
import math, random
import numpy as np
import shapely
from shapely.geometry import box
from shapely.ops import unary_union
import geo, city, houses
from geo import noise2, cbox, rgb
from houses import turn, look, spot

MX, OUT, CELL = 0.0, 255, 45.0
FRONT = lambda name, axis, c: 5.4
B = lambda x, z, y=0.: np.array([-x, 24. - z, y])           # the city's metres (x east, z north) to blender's
C = city.plan(); LIB = {}; DEPTH = 1.7

def inside(shape, X, Z): return shapely.contains_xy(shape, X, Z)
def away(shape, X, Z): return shapely.distance(shape, shapely.points(X, Z))
def height(X, Z):
    "how the ground lies: nearly flat, but for the riverbed"
    d = away(city.RIVER.boundary, X, Z); wet = inside(city.RIVER, X, Z); return np.where(wet, -DEPTH * np.clip(d / 3.2, 0, 1) ** .8, 0)

def floor():
    step = 1.5; n = int(city.SIZE / step); a = np.linspace(0, city.SIZE, n + 1); X, Z = np.meshgrid(a, a, indexing='ij')
    n1 = noise2(X * .55 + 40, Z * .55 + 200, 7, 4); m = noise2(X * .1 + 9, Z * .1 + 90, 5, 3); Y = height(X, Z) + (n1 - .5) * .05 - .01
    tar = unary_union([g for _, g in C['roads']] + [g for nm, g, h, k in C['places'] if nm in ('Clock Tower Square', 'Bus yard')]); lanes = unary_union(C['lanes']); edge = away(tar.boundary, X, Z)
    worn = np.clip((m - .5) * 5, 0, 1); road = rgb('#7E776A') * (.80 + .34 * n1[..., None]) * (1 - .10 * worn[..., None]); dirt = np.array(rgb('#93816A')) * (.78 + .44 * noise2(X * .2 + 60, Z * .2 + 200, 12, 3))[..., None]
    lane = inside(lanes, X, Z)[..., None]; dirt = np.where(lane, dirt * 1.08, dirt); bed = np.clip(-height(X, Z) / DEPTH, 0, 1)[..., None]; dirt = dirt * (1 - .3 * bed) + np.array(rgb('#6E6A4C')) * .3 * bed
    rim = np.clip(1 - edge / 1.6, 0, 1)[..., None]; road = road * (1 - .35 * rim) + np.array(rgb('#93816A')) * .35 * rim           # sand blown in along the kerbs
    P = np.stack([-X, 24 - Z, Y], 2); i, j = np.meshgrid(np.arange(n), np.arange(n), indexing='ij'); mx, mz = (i + .5) * step, (j + .5) * step; hard = inside(tar, mx, mz) & ~inside(city.RIVER, mx, mz)
    first = inside(box(160.5, .1, 199.5, 143.6), mx, mz)          # the first street brings its own ground
    for name, pick, col in (('road', hard & ~first, road), ('dirt', ~hard & ~first, dirt)):
        for cx in range(8):
            for cz in range(8):
                q = pick & (mx // CELL == cx) & (mz // CELL == cz); I, J = i[q], j[q]
                if not len(I): continue
                a_, b_, c_, d_ = P[I, J], P[I + 1, J], P[I + 1, J + 1], P[I, J + 1]; ca, cb, cc, cd = col[I, J], col[I + 1, J], col[I + 1, J + 1], col[I, J + 1]
                geo.force = cz * 8 + cx; geo.mapped = True; geo.put(name, np.concatenate([np.stack([a_, b_, c_], 1), np.stack([a_, c_, d_], 1)]), np.concatenate([np.stack([ca, cb, cc], 1), np.stack([ca, cc, cd], 1)]))
    geo.mapped = False

stops = []
def halt(x0, x1, z0, z1): stops.append((x0, x1, z0, z1))
def along(a, b, half):
    "a wall that runs any way, as small squares"
    n = max(1, round(math.hypot(b.x - a.x, b.y - a.y) / .5))
    for i in range(n): x, z = a.x + (b.x - a.x) * (i + .5) / n, a.y + (b.y - a.y) * (i + .5) / n; halt(x - max(half, .26), x + max(half, .26), z - max(half, .26), z + max(half, .26))

def ring():
    "the old city wall all the way round: the end of Karsa you can see, and the land outside"
    r = random.Random(12); W = city.SIZE; col = rgb('#A98F68')
    for k in range(4):
        t = 0
        while t < W:
            l = min(r.uniform(5, 8), W - t); m = t + l / 2; h = r.choice((5.2, 5.6, 5.6, 6.0, 4.4)); x, z = ((m, .5), (m, W - .5), (.5, m), (W - .5, m))[k]
            if k == 0 and t < 184 and t + l > 176:           # the south gate, open to the base
                if t < 175.9: l = 176 - t; m = t + l / 2; x = m
                else: t = 184; continue
            low = 2. if city.RIVER.buffer(2).contains(shapely.Point(x, z)) else .4; w, d = (l + .02, 1.) if k < 2 else (1., l + .02)
            at(x, z); geo.mapped = True; cbox(B(x, z, (h - low) / 2), (w, d, h + low), 'plaster', np.array(col) * r.uniform(.9, 1.06), ch=0); geo.mapped = False
            cbox(B(x, z, h + .08), (w + .1, d + .1, .2), 'concrete', rgb('#A39A88'), ch=.03); o = .62 if k in (0, 2) else -.62; px, pz = (t, z + o) if k < 2 else (x + o, t); cbox(B(px, pz, h / 2 - .3), (.8, .8, h), 'plaster', np.array(col) * .93, ch=.06); t += l
    halt(0, 176, 0, 1); halt(184, W, 0, 1); halt(0, W, W - 1, W); halt(0, 1, 0, W); halt(W - 1, W, 0, W)
    for x0, z0, x1, z1 in ((-160, -160, W + 160, 0), (-160, W, W + 160, W + 160), (-160, 0, 0, W), (W, 0, W + 160, W)):
        for a in np.arange(x0, x1, 40):
            for b in np.arange(z0, z1, 40):
                X, Z = np.meshgrid(np.linspace(a, min(a + 40, x1), 9), np.linspace(b, min(b + 40, z1), 9), indexing='ij'); k = noise2(X * .06 + 60, Z * .06 + 200, 12, 3); at(min(359, max(0, a)), min(359, max(0, b))); geo.mapped = True
                geo.grid(np.stack([-X, 24 - Z, (k - .5) * .5 - .15 - 2. * ((X > 139) & (X < 221) & (Z > -71) & (Z < 1))], 2), 'dirt', np.array(rgb('#93816A')) * (.75 + .5 * k)[..., None]); geo.mapped = False

def beyond():
    "the desert out to where the haze has it, for whoever comes down out of the sky: coarse, and a piece of its own"
    W = city.SIZE; far = np.array([0., 50, 110, 180, 260, 360, 500, 700, 950, 1300, 1750, 2300, 3000]); i0, i1 = -150., W + 150; mid = np.linspace(i0, i1, 11)
    ax = np.concatenate([i0 - far[:0:-1], mid, i1 + far[1:]]); n = len(far) - 1; m = len(mid) - 1; geo.force = 64; geo.mapped = False
    for a, b, c, d in ((0, len(ax) - 1, 0, n), (0, len(ax) - 1, n + m, len(ax) - 1), (0, n, n, n + m), (n + m, len(ax) - 1, n, n + m)):
        X, Z = np.meshgrid(ax[a:b + 1], ax[c:d + 1], indexing='ij'); k = noise2(X * .012 + 60, Z * .012 + 200, 12, 3)
        geo.grid(np.stack([-X, 24 - Z, (k - .5) * .3 - .7], 2), 'dirt', np.array(rgb('#93816A')) * (.75 + .5 * k)[..., None])
    geo.force = None

def at(x, z): geo.force = int(min(7, max(0, z // CELL)) * 8 + min(7, max(0, x // CELL)))

decks_ = []
def edges():
    "kerbs along the streets, walls along the river, the bridges"
    r = random.Random(3); tar = unary_union([g for _, g in C['roads']]); stop = unary_union(C['lanes'] + [city.RIVER.buffer(1), box(160, 0, 200, 144), box(150, 150, 210, 196)]).buffer(.3); line = tar.buffer(.12, join_style=2).boundary.difference(stop)
    for g in (line.geoms if hasattr(line, 'geoms') else [line]):
        t = 0
        while t < g.length - 1.9:
            a, b = g.interpolate(t), g.interpolate(t + 1.9); t += 2
            if r.random() < .1 or not (3 < a.x < 357 and 3 < a.y < 357): continue
            at(a.x, a.y); cbox(B((a.x + b.x) / 2, (a.y + b.y) / 2, .035), (1.95, .22, .15), 'concrete', rgb('#9A917E', r.uniform(.85, 1.05)), (r.gauss(0, .02), 0, math.atan2(b.y - a.y, -(b.x - a.x)) * -1 + math.pi), ch=0)
    decks = [g for _, g in city.bridges(C)] + [g.intersection(city.RIVER.buffer(2)) for n, g in C['roads'] if n in ('West Wall', 'East Wall')]
    bank = city.RIVER.buffer(.35).boundary.difference(unary_union(decks).buffer(.2))
    for g in (bank.geoms if hasattr(bank, 'geoms') else [bank]):
        t = 0
        while t < g.length - 3:
            a, b = g.interpolate(t), g.interpolate(t + 3); t += 3
            if not (0 < a.x < 360 and 0 < b.x < 360) or r.random() < .14: continue
            along(a, b, .2);
            at(a.x, a.y); h = .75 * r.choice((1, 1, 1, .6)); cbox(B((a.x + b.x) / 2, (a.y + b.y) / 2, h / 2 - .9), (math.hypot(b.x - a.x, b.y - a.y) + .03, .4, h + 1.8), 'concrete', rgb('#A39A88', r.uniform(.88, 1.04)), (0, 0, -math.atan2(b.y - a.y, b.x - a.x) * -1 if False else math.atan2(-(b.y - a.y), -(b.x - a.x))), ch=.03)
    for g in decks:
        x0, z0, x1, z1 = g.bounds; at((x0 + x1) / 2, (z0 + z1) / 2); geo.mapped = True; cbox(B((x0 + x1) / 2, (z0 + z1) / 2, -.28), (x1 - x0 + .5, z1 - z0, .62), 'road', rgb('#8A8374'), ch=0); geo.mapped = False
        halt(x0 - .2, x0 + .2, z0, z1); halt(x1 - .2, x1 + .2, z0, z1); decks_.append(g.bounds)
        for x in (x0, x1): cbox(B(x, (z0 + z1) / 2, .5), (.34, z1 - z0, 1.0), 'concrete', rgb('#A39A88'), ch=.04)
        for z in (z0 + (z1 - z0) * .33, z0 + (z1 - z0) * .67): cbox(B((x0 + x1) / 2, z, -1.3), (x1 - x0 - .6, 1.0, 2.0), 'concrete', rgb('#8E8674'), ch=.05)

def shade(places=True):
    "every house where it stands, plain: only what throws shade"
    kept = dict(geo.parts); P, _ = houses.build(); by = {}
    for (m, b, s), v in P.items():
        if b == OUT or s == 'small': continue
        for T, N, ax, c in v: by.setdefault(b, []).append((m, T - np.array([*spot(b), 0]), N, ax, c))
    geo.parts.clear(); geo.parts.update(kept)
    for h in C['houses']:
        if h['now']: continue
        o = B(*h['front'])
        for m, T, N, ax, c in by[h['id']]: geo.parts.setdefault((m, OUT, 'big'), []).append((T + o, N, ax, c))
    now = {}; geo.solid.clear(); keep = dict(geo.parts); geo.parts.clear(); geo.force = OUT; geo.off = (0., 0.); geo.street(); now = dict(geo.parts); geo.parts.clear(); geo.parts.update(keep)
    for (m, b, s), v in now.items():
        if s == 'small': continue
        for T, N, ax, c in v: geo.parts.setdefault((m, OUT, 'big'), []).append((T + np.array([-180., 0, 0]), N, ax, c))
    geo.force = OUT; geo.mapped = False
    if not places: geo.force = None; return
    for n, g, h, k in C['places']:
        if not h: continue
        x0, z0, x1, z1 = g.bounds
        if k == 'tall' and n != 'Hotel Varos': continue
        if k == 'compound': x0 += 16; z0 += 6; x1 -= 12; z1 -= 6
        cbox(B((x0 + x1) / 2, (z0 + z1) / 2, h / 2), (x1 - x0, z1 - z0, h), 'plaster', rgb('#B79F7C'), ch=0)
    cbox(B(180, 176, 11.5), (5.2, 5.2, 23), 'plaster', rgb('#B79F7C'), ch=0); geo.force = None

def build():
    floor(); edges(); ring(); beyond(); shade(); return geo.parts, []

def write(folder):
    open(folder + '/solids.txt', 'w').write(''.join(' '.join('%.2f' % v for v in q) + '\n' for q in stops))
    a = np.arange(city.SIZE + 1.); X, Z = np.meshgrid(a, a); Y = -height(X, Z)                    # rows of z, how deep the ground lies, in centimetres
    for x0, z0, x1, z1 in decks_: Y[(X > x0 - .3) & (X < x1 + .3) & (Z > z0 - .6) & (Z < z1 + .6)] = 0
    open(folder + '/low.bytes', 'wb').write((Y * 100).clip(0, 255).astype('u1').tobytes())

if __name__ == '__main__':
    P, _ = build(); by = {}
    for (m, b, s), v in P.items(): k = 'shade' if b == OUT else m + ' ' + s; by[k] = by.get(k, 0) + sum(len(a[0]) for a in v)
    print(by)
