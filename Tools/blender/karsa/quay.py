"""Port Selka, where month three of the contractor's tour is fought: python3 bake.py <out> /tmp/ptiles quay

360 by 360 metres, x east and z north like the city, the sea on the west. In from the gate in the south: fishermen's houses,
customs, a truck park; then the container yard between the quay with its two cranes and the refinery behind its wall; the
sheds, the tank farm, and a mole with a light at the end of it. The Halcyon lies at the quay and can be boarded.
city.txt says what stops you and how tall it is, where ladders, high places and spots are; low.bytes only where the land is."""
import math, random
import numpy as np
from shapely.geometry import Polygon, box as sbox
from shapely.ops import unary_union
from shapely.affinity import scale as sscale, translate
import geo, camp, ridge
from geo import cbox, tube, rgb, noise2, grid, hull, hesco, barrier, bags, drum, tyre, crate, wire, heap, sheet, put, solid, parts, rot

MX = 0.0; SIZE = 360; CELL = 45.; g, bx, rect, table = camp.g, camp.bx, camp.rect, camp.table; at = ridge.at; EDGE = 99.0; SEA = -1.7
FRONT = lambda name, axis, c: {'dirt': 4.2, 'road': 5, 'plaster': 9, 'concrete': 4.6, 'metal': 5, 'brick': 6}.get(name, 6)
AIM = dict(metal=.24, concrete=.30, road=.14, dirt=.20)
def look(l): n, t, *q = l.split(); return '' if 'nan' in l or n in ('salt', 'saltfloor', 'glow', 'timber', 'rock') else l
STOPS, LADDERS, PERCH = [], ridge.LADDERS if hasattr(ridge, 'LADDERS') else [], []; ridge.LADDERS = LADDERS
def stop(x0, x1, z0, z1, top): STOPS.append((min(x0, x1), max(x0, x1), min(z0, z1), max(z0, z1), top))
def disc(x, z, r, top, n=0):
    "a round thing as strips"
    n = n or max(2, int(r * 1.6)); e = np.linspace(-r, r, n + 1)
    for a, b in zip(e, e[1:]): m = min(abs(a), abs(b)) if a * b > 0 else 0; w = math.sqrt(max(r * r - ((abs(a) + abs(b)) / 2 if a * b > 0 else m) ** 2, .04)); stop(x - w, x + w, z + a, z + b, top)
def wall(x0, z0, x1, z1, h, mat, col, th=.3, gaps=(), **k):
    "camp.wall, with how tall it is written down, and what's left under a window"
    n = len(solid); w = len(camp.windows); camp.wall(x0, z0, x1, z1, h, mat, col, th, gaps, **k)
    for a, b, c, d in solid[n:]: stop(-b, -a, 24 - d, 24 - c, h)
    del solid[n:]; al = z0 == z1
    for m, wide, lo, hi in gaps:
        if lo > .2: stop(m - wide / 2, m + wide / 2, z0 - th / 2, z0 + th / 2, lo) if al else stop(x0 - th / 2, x0 + th / 2, m - wide / 2, m + wide / 2, lo)
        if h - hi > .5 and lo <= .2 and False: pass
def cyl(x, z, y0, y1, r, mat, col, n=24, cap=True, small=False, seams=0, rust=.25):
    "a standing cylinder: a tank, a column, a pipe up"
    m = max(2, int((y1 - y0) / 2.2)) + 1; a = np.linspace(0, 2 * math.pi, n + 1); y = np.linspace(y0, y1, m); A, Y = np.meshgrid(a, y, indexing='ij'); P = np.stack([-x + np.cos(A) * r, 24 - z + np.sin(A) * r, Y], 2); N = np.stack([np.cos(A), np.sin(A), 0 * A], 2)
    k = noise2(A * r * .5 + x, Y * .35 + 9, int(x * 3 + z) % 97, 4)[..., None]; k[-1] = k[0]; s = np.clip(noise2(A * r * 1.6 + 20, Y * .08 + z, 12, 3) - .56, 0, 1)[..., None] * 4 * rust; s[-1] = s[0]; c = np.array(rgb(col)) * (.82 + .34 * k); c = c * (1 - np.clip(s, 0, 1)) + np.array(rgb('#7A4B30')) * np.clip(s, 0, 1); grid(P, mat, c, N, small=small)
    if cap: q = g(x, z, y1 + r * .06); v = P[:, -1]; put(mat, [[q, v[i + 1], v[i]] if np.cross(v[i + 1] - q, v[i] - q)[2] > 0 else [q, v[i], v[i + 1]] for i in range(n)], rgb(col, .95), small=small)
    for i in range(seams): t = y0 + (i + 1) * (y1 - y0) / (seams + 1); q = np.stack([-x + np.cos(a) * (r + .03), 24 - z + np.sin(a) * (r + .03), 0 * a + t], 1); tube(q, .045, mat, rgb(col, .8), 5, small=True)
def lying(x, z, y, r, L, along, mat, col, n=18):
    "a lying cylinder with round ends"
    f = np.array([-1., 0, 0]) if along == 'x' else np.array([0, -1., 0]); t = np.array([-1, -.985, -.95, -.88, 0, .88, .95, .985, 1]); w = np.array([.05, .5, .8, 1, 1, 1, .8, .5, .05]); c = g(x, z, y); tube(np.array([c + f * L / 2 * q for q in t]), w * r, mat, rgb(col), n, small=False)
def pipe(pts, r, col='#8E8A7E', n=8, mat='metal', small=True): tube(np.array([g(*p) for p in pts]), r, mat, rgb(col), n, small=small)
def rail(pts, h=1.05, col='#B79A3C', y=0., post=2.0):
    "a steel railing along points x z"
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        L = math.hypot(x1 - x0, z1 - z0); n = max(1, round(L / post)); at((x0 + x1) / 2, (z0 + z1) / 2)
        for i in range(n + 1): x, z = x0 + (x1 - x0) * i / n, z0 + (z1 - z0) * i / n; tube(np.array([g(x, z, y), g(x, z, y + h / 2), g(x, z, y + h)]), .024, 'metal', rgb(col), 5)
        for k in (.55, 1): tube(np.array([g(x0, z0, y + h * k), g((x0 + x1) / 2, (z0 + z1) / 2, y + h * k), g(x1, z1, y + h * k)]), .022, 'metal', rgb(col), 5)
def steps(x, z, y, way, wide=.62, cage=False, hoop=2.4):
    "an iron ladder on a wall that faces way"
    ix, iz = dict(S=(0, -1), N=(0, 1), E=(1, 0), W=(-1, 0))[way]; ax, az = abs(iz), abs(ix); at(x, z)
    for e in (-1, 1): pipe([(x + ax * e * wide / 2 + ix * .2, z + az * e * wide / 2 + iz * .2, q) for q in (0, y / 2, y + 1.0)], .026, '#6A675C', 5)
    for i in range(int(y / .32) + 1): q = .3 + i * .32; q < y + .2 and pipe([(x + ax * e * wide / 2 + ix * .2, z + az * e * wide / 2 + iz * .2, q) for e in (-1, 0, 1)], .015, '#6A675C', 4)
def ladder(x0, x1, z0, z1, x, z, way, top):
    "way: which side of it you stand on"
    ix, iz = dict(S=(0, -1), N=(0, 1), E=(1, 0), W=(-1, 0))[way]; LADDERS.append((x0, x1, z0, z1, x + ix * .62, z + iz * .62, {(0, -1): 0, (0, 1): 180, (1, 0): 270, (-1, 0): 90}[ix, iz], top)); steps(x, z, top, way)
_type = {}
def words(t, x, y, z, way, h=.8, col='#E4DCC6', mat='cloth', dx=.03):
    "painted letters, real ones"
    from matplotlib.textpath import TextPath; from matplotlib.font_manager import FontProperties
    if t not in _type:
        ps = [Polygon(q) for q in TextPath((0, 0), t, size=1, prop=FontProperties(family='DejaVu Sans', weight='bold', stretch='condensed')).to_polygons(closed_only=True) if len(q) > 3]; out = Polygon()
        for p in ps: out = out.symmetric_difference(p.buffer(0))
        b = out.bounds; _type[t] = translate(out, -(b[0] + b[2]) / 2, -(b[1] + b[3]) / 2)
    p = _type[t]; s = h / (p.bounds[3] - p.bounds[1]); p = sscale(p, s, s, origin=(0, 0)); ox, oz, ux, uz = dict(S=(0, -1, 1, 0), N=(0, 1, -1, 0), E=(1, 0, 0, 1), W=(-1, 0, 0, -1))[way]; was = geo.mapped; O = g(x + ox * dx, z + oz * dx, y); U = np.array([-ux, -uz, 0.]); T = geo.cut(p); f = O + T[..., :1] * U + T[..., 1:] * np.array([0, 0, 1.]); n = np.array([-ox, -oz, 0.]); put(mat, f, rgb(col), np.broadcast_to(n, f.shape), small=True); geo.mapped = was

# ---------- the land ----------
ROADS = [((192, -10), (208, 66)), ((134, 64), (244, 84)), ((227, 80), (244, 232)), ((101, 214), (244, 231)), ((227, 226), (244, 346)), ((244, 98), (346, 110)), ((290, 110), (297, 250)), ((250, 240), (346, 249))]
def isroad(X, Z):
    m = np.zeros(np.shape(X), bool)
    for (a, b), (c, d) in ROADS: m |= (X > a) & (X < c) & (Z > b) & (Z < d)
    return m
def land():
    geo.mapped = True; st = 2.0; a = np.arange(EDGE, SIZE + 1, st); a = np.unique(np.r_[a, SIZE]); b = np.arange(0, SIZE + 1, st); X, Z = np.meshgrid(a, b, indexing='ij'); n = noise2(X * .35 + 20, Z * .35 + 50, 7, 4); m = noise2(X * .045 + 9, Z * .045 + 90, 5, 4); Y = (n - .5) * .05 - .02; Y[(X < 101)] = 0
    con, tar, dirt = (np.array(rgb(c)) for c in ('#A79E8C', '#8A8272', '#AB9470')); oil = np.clip(noise2(X * .14 + 70, Z * .14 + 10, 21, 4) - .58, 0, 1)[..., None] * 3.2
    k = (.80 + .30 * n + .22 * (m - .5))[..., None]; i, j = np.meshgrid(np.arange(len(a) - 1), np.arange(len(b) - 1), indexing='ij'); mx, mz = (a[i] + a[i + 1]) / 2, (b[j] + b[j + 1]) / 2; road = isroad(mx, mz) | (mx > 134) & (mx < 244) & (mz > 84) & (mz < 216); quay = (mx < 134) & (mz > 60) | (mx > 128) & (mx < 236) & (mz > 230) & (mz < 290) | (mx > 292) & (mz > 140) & (mz < 162) & (mx < 322)
    P = np.stack([-X, 24 - Z, Y], 2); up = np.zeros_like(P); up[..., 2] = 1
    for name, pick, col in (('concrete', quay & ~road, con * k * (1 - .5 * np.clip(oil, 0, 1))), ('road', road, tar * (k * .5 + .45) * (1 - .22 * np.clip(oil, 0, 1))), ('dirt', ~road & ~quay, dirt * k * (1 - .75 * np.clip(oil, 0, 1)))):
        for cx in range(8):
            for cz in range(8):
                w = pick & (mx // CELL == cx) & (mz // CELL == cz); I, J = i[w], j[w]
                if len(I): geo.force = cz * 8 + cx; c4 = [(I, J), (I + 1, J), (I + 1, J + 1), (I, J + 1)]; p, no, c = ([F[u] for u in c4] for F in (P, up, col)); geo.put(name, *(np.concatenate([np.stack([v[0], v[1], v[2]], 1), np.stack([v[0], v[2], v[3]], 1)]) for v in (p, c, no)))
    geo.mapped = False
    # paint and rails in the ground, seams in the concrete, the puddles left by whatever leaked
    def strip(x0, z0, x1, z1, col='#C9BC94', y=.035, mat='cloth'):
        n = max(1, int(max(abs(x1 - x0), abs(z1 - z0)) / 9)); t = np.linspace(0, 1, n + 1)
        for p, q in zip(t, t[1:]):
            if abs(x1 - x0) > abs(z1 - z0): r = (x0 + (x1 - x0) * p, x0 + (x1 - x0) * q, z0, z1)
            else: r = (x0, x1, z0 + (z1 - z0) * p, z0 + (z1 - z0) * q)
            at((r[0] + r[1]) / 2, (r[2] + r[3]) / 2); A, B, C, D = (g(u, v, y) for u, v in ((r[0], r[2]), (r[1], r[2]), (r[1], r[3]), (r[0], r[3]))); f = np.array([[A, B, C], [A, C, D]]); put(mat, f, rgb(col), np.broadcast_to([0, 0, 1.], f.shape), small=True)
    for x in (104.2, 105.6, 123.2, 124.6): strip(x - .05, 62, x + .05, 340, '#5E5A50', .03, 'metal')
    for z in range(4, 64, 7): strip(199.8, z, 200.1, z + 3.4)
    for z in range(88, 344, 7): strip(235.4, z, 235.65, z + 3.4)
    for x in range(138, 240, 7): strip(x, 222.5, x + 3.4, 222.75); strip(x, 74, x + 3.4, 74.25)
    for z in (62, 214, 231): strip(109, z, 121, z + .35, '#C7A23A')
    for i in range(18): strip(109 + (i % 2) * .8, 90 + i * 6.8, 109.5 + (i % 2) * .8, 93 + i * 6.8, '#C7A23A')
    for x in range(139, 218, 11): strip(x - 1.35, 87, x - 1.2, 210, '#C9BC94')
    geo.force = None
    # the quay's own wall, down into the water, tyres hung along it, and iron posts for the ropes
    r = random.Random(4)
    for z in np.arange(0, 346, 6.0):
        at(100, z + 3); A, B, C, D = g(EDGE, z, -.05), g(EDGE, z + 6, -.05), g(EDGE, z + 6, -4), g(EDGE, z, -4); k = r.uniform(.8, 1); f = np.array([[A, B, C], [A, C, D]]); put('concrete', f, np.array([[rgb('#8A8272', k)] * 2 + [rgb('#3E4A40')], [rgb('#8A8272', k), rgb('#3E4A40'), rgb('#3E4A40')]]), np.broadcast_to([1., 0, 0], f.shape)); 306 < z + 3 < 318 or (tyre(-(EDGE - .14), 24 - z - 1.5, -.7, (0, math.pi / 2, 0)))
        bx(EDGE + .3, .14, z + 3, .6, .34, 5.98, 'concrete', rgb('#A8A08E', r.uniform(.9, 1.05)), ch=.04)
        if int(z / 6) % 3 == 1: p = np.array([(0, .22), (.1, .2), (.42, .16), (.5, .26), (.6, .27), (.68, .1)]); tube(np.array([g(EDGE + 1.6, z + 3, q[0]) for q in p]), p[:, 1], 'metal', rgb('#3A3C3A'), 12, small=False, caps=True); stop(EDGE + 1.35, EDGE + 1.85, z + 2.75, z + 3.25, .7)
    for a, b in ((0, 85.5), (224, 305), (317, 346)): rail([(EDGE + .5, a), (EDGE + .5, b)], 1.05, '#A08E50'); stop(EDGE + .2, EDGE + .8, a, b, 1.05)

def beyond():
    "the coast going on north and south, dry hills behind it, a town, ships waiting out there"
    r = random.Random(12)
    for lo, hi, st in ((-120, SIZE + 120, 8.), (-1240, SIZE + 1240, 40.)):
        a = np.arange(lo, hi + 1, st); a = np.unique(np.r_[a, 0., SIZE, EDGE] if st < 10 else np.r_[a, -120., SIZE + 120.]); X, Z = np.meshgrid(a, a, indexing='ij'); o = np.maximum(np.maximum(X - SIZE, np.maximum(-Z, Z - SIZE)), 0); big = noise2(X * .0042 + 40, Z * .0042 + 8, 61, 4, .4); n = noise2(X * .03 + 6, Z * .03 + 2, 62, 4)
        shore = X - EDGE - 26 * (noise2(Z * .02 + 3, 0 * Z + 4, 9, 3) - .5) * np.clip(o / 30, 0, 1); Y = np.clip(shore / 26, -1, 1) * np.where(shore < 0, 4, 1.4) - 1.5 + np.clip(o / 60, 0, 1) * 2.2 * n + np.clip((o - 90) / 420, 0, 1) ** 1.2 * np.clip(shore / 160, 0, 1) * (30 + 190 * np.clip(big * 1.6 - .4, 0, 1)); Y = np.where(o < 1, -.12, Y); Y = np.where((X < EDGE + 1), np.minimum(Y, -4 + 3.9 * np.clip(o / 40, 0, 1) * (X > EDGE - 14)), Y)
        g1, g2 = np.gradient(Y, a, a); N = np.stack([g1, g2, np.ones_like(Y)], 2); N /= np.linalg.norm(N, axis=2)[..., None]; col = np.where(N[..., 2:] < .9, np.array(rgb('#96805F')), np.array(rgb('#AD9A78'))) * (.76 + .46 * n[..., None]); P = np.stack([-X, 24 - Z, Y], 2)
        i, j = np.meshgrid(np.arange(len(a) - 1), np.arange(len(a) - 1), indexing='ij'); mx, mz = (a[i] + a[i + 1]) / 2, (a[j] + a[j + 1]) / 2; hole = ((mx > 0) & (mx < SIZE) & (mz > 0) & (mz < SIZE)) if st < 10 else ((mx > -120) & (mx < SIZE + 120) & (mz > -120) & (mz < SIZE + 120)); hole |= mx < EDGE - 60; q = np.where(mx < 180, 0, 1) + 2 * np.where(mz < 180, 0, 1)
        for b in range(4):
            w = ~hole & (q == b); I, J = i[w], j[w]; geo.force = 64 + b + (4 if st > 10 else 0); c4 = [(I, J), (I + 1, J), (I + 1, J + 1), (I, J + 1)]; p, no, c = ([F[u] for u in c4] for F in (P, N, col)); geo.put('dirt', *(np.concatenate([np.stack([v[0], v[1], v[2]], 1), np.stack([v[0], v[2], v[3]], 1)]) for v in (p, c, no)))
    geo.force = 72
    for i in range(170):      # Selka itself, up the slope behind the wall
        x, z = r.uniform(385, 640), r.uniform(-160, 420); h = r.uniform(4, 11); bx(x, h / 2 + (x - 360) * .045, z, r.uniform(8, 15), h + 6, r.uniform(8, 14), 'plaster', rgb(r.choice(('#B79F7C', '#C2AC88', '#A98E68', '#CDBFA2'))), r.gauss(0, .15), ch=0)
    for x, z, yaw, L, c in ((-170, 60, .3, 120, '#4A3A36'), (-330, 330, -.5, 150, '#2F3F4C'), (-90, 520, 1.1, 90, '#5E4A3A')): bx(x, 1.6, z, L * .14, 9, L, 'metal', rgb(c), yaw, ch=1.4); q = (x - math.sin(-yaw) * L * -.36, z + math.cos(yaw) * L * -.36); bx(q[0], 11, q[1], L * .12, 12, L * .1, 'metal', rgb('#B9B2A2'), yaw, ch=.2)
    geo.force = None

# ---------- containers ----------
BOX = dict(L=6.06, B=2.44, H=2.59); PAINT = ['#7E3A2E', '#31566A', '#44684C', '#A3813A', '#6E6A64', '#A39C8C', '#2E4470', '#8E5630', '#5A3038', '#3E5A58']
def tin(x, z, y, along, col, seed, hide=(), hollow=False, brand=None):
    "one container, its middle at x z. hide: sides that stand against another ('+x' ...)"
    L, B, H = BOX['L'], BOX['B'], BOX['H']; at(x, z); hx, hz = (L / 2, B / 2) if along == 'x' else (B / 2, L / 2); K = np.array(rgb(col)); r = np.random.default_rng(seed); K = K * r.uniform(.86, 1.1); dk = K * .78; ys = np.array([.13, 1.3, H - .12])
    def side(way):
        ox, oz, ux, uz = dict(S=(0, -1, 1, 0), N=(0, 1, -1, 0), E=(1, 0, 0, 1), W=(-1, 0, 0, -1))[way]; h = hx if ux else hz; o = hz if oz else hx; n = int(h * 2 / .30) * 4; t = np.arange(n + 1) / n * (2 * h - .16) - h + .08; dep = np.array([0, 0, .05, .05])[np.arange(n + 1) % 4] + .03
        P = np.stack([np.stack([-(x + ux * t + ox * (o - dep)), 24 - (z + uz * t + oz * (o - dep)), 0 * t + y + q], 1) for q in ys], 1); k = noise2(t[:, None] * 1.1 + seed % 50, ys[None] * .8 + 3, seed % 40, 3); c = K * (.80 + .38 * k[..., None]); ru = np.clip(k - .60, 0, 1)[..., None] * 3.4; c = c * (1 - ru) + np.array(rgb('#74452A')) * ru; f = np.gradient(P, axis=0); N = np.cross(f, (0, 0, 1.)); N /= np.linalg.norm(N, axis=2)[..., None]; N *= np.sign((N * np.array([-ox, -oz, 0])).sum(2, keepdims=True) + 1e-9); grid(P, 'metal', c, N * .55 + np.array([-ox, -oz, 0]) * .45)
    def doors(way):
        s = 1 if way in 'NE' else -1; o = (hx if way in 'EW' else hz) - .04
        for e in (-1, 1):
            if way in 'EW': bx(x + s * o, y + H / 2, z + e * B / 4, .06, H - .28, B / 2 - .07, 'metal', K * .96, ch=.012)
            else: bx(x + e * B / 4, y + H / 2, z + s * o, B / 2 - .07, H - .28, .06, 'metal', K * .96, ch=.012)
            for u in (.24, .76): q = e * B / 2 * u; pipe([((x + s * (o + .06), z + q, y + v) if way in 'EW' else (x + q, z + s * (o + .06), y + v)) for v in (.12, H / 2, H - .12)], .02, '#8E8A7E', 5)
    long_, ends = ('S', 'N') if along == 'x' else ('W', 'E'), ('W', 'E') if along == 'x' else ('S', 'N'); sg = dict(S='-z', N='+z', E='+x', W='-x')
    for w in long_: sg[w] in hide or side(w)
    if not hollow: d = r.integers(0, 2); sg[ends[d]] in hide or doors(ends[d]); sg[ends[1 - d]] in hide or side(ends[1 - d])
    for a in (-1, 1):
        for b in (-1, 1): bx(x + a * (hx - .06), y + H / 2, z + b * (hz - .06), .12, H, .12, 'metal', dk, ch=0)
    for v in (.07, H - .05):
        for a in (-1, 1): bx(x + a * (hx - .05), y + v, z, .1, .13, 2 * hz, 'metal', dk, ch=0); bx(x, y + v, z + a * (hz - .05), 2 * hx, .13, .1, 'metal', dk, ch=0)
    '+y' in hide or bx(x, y + H + .01, z, 2 * hx - .06, .05, 2 * hz - .06, 'metal', K * .9, ch=0)
    if hollow:
        bx(x, y + .15, z, 2 * hx - .1, .05, 2 * hz - .1, 'wood', rgb('#5A4630'), ch=0); e = hz - .05 if along == 'x' else hx - .05
        for s in (-1, 1): bx(x, y + H / 2, z + s * (e - .07), L - .1, H - .1, .03, 'metal', K * .6, ch=0) if along == 'x' else bx(x + s * (e - .07), y + H / 2, z, .03, H - .1, L - .1, 'metal', K * .6, ch=0); stop(x - L / 2, x + L / 2, z + s * e - .1, z + s * e + .1, y + H) if along == 'x' else stop(x + s * e - .1, x + s * e + .1, z - L / 2, z + L / 2, y + H)
        for q, s in ((-1, -1), (-1, 1), (1, -1), (1, 1)):      # doors swung right back against its sides
            bx(x + q * (L / 2 - .6), y + H / 2, z + s * (B / 2 + .06), 1.14, H - .2, .05, 'metal', K * .95, ch=.01) if along == 'x' else bx(x + s * (B / 2 + .06), y + H / 2, z + q * (L / 2 - .6), .05, H - .2, 1.14, 'metal', K * .95, ch=.01)
    elif y < .3: stop(x - hx, x + hx, z - hz, z + hz, y + H)
    if brand:
        for w in long_: sg[w] in hide or words(brand, x if along == 'x' else x + (hx if w == 'E' else -hx), y + H * .55, z if along == 'z' else z + (hz if w == 'N' else -hz), w, .62, '#E4DCC6' if sum(K) < 1.7 else '#4A4238')
BRANDS = ['SELMAR', 'HALCYON', 'VAROS LINE', 'NORDHAV', 'TRIDENT', 'KESTREL']
STACK = {}
def yard():
    r = random.Random(31); n = 0; X0 = [138 + 11 * i for i in range(8)]; hollow = {(1, 5, 0), (3, 9, 1), (4, 2, 0), (5, 13, 1), (6, 7, 0), (2, 15, 0)}
    for i, x in enumerate(X0):
        for j in range(18):
            z = 91.2 + j * 6.32 + (j // 6) * 6.4
            for k in (0, 1):
                f = noise2(np.array(x * .05 + k), np.array(z * .05), 5, 3); h = 0 if r.random() < .3 else 1 + int(r.random() * (1.2 + 2.6 * f)); h = 1 if (i, j, k) in hollow else min(h, 4); STACK[i, j, k] = (x + k * 2.52, z, h)
    # nothing in the way of the row you can walk straight through, and never a block so thick nobody gets round it
    for i in range(8):
        for j in (2, 8, 14): 
            if r.random() < .75: STACK[i, j, 0] = (*STACK[i, j, 0][:2], 0); STACK[i, j, 1] = (*STACK[i, j, 1][:2], 0)
    for (i, j, k), (x, z, h) in STACK.items():
        o = STACK[i, j, 1 - k][2]; up = STACK[i, j + 1, k][2] if j % 6 != 5 else 0; dn = STACK[i, j - 1, k][2] if j % 6 else 0
        for y in range(h):
            hide = set(); o > y and hide.add('+x' if k == 0 else '-x'); up > y and hide.add('+z'); dn > y and hide.add('-z'); y < h - 1 and hide.add('+y'); n += 1; col = r.choice(PAINT); tin(x + r.gauss(0, .03), z + r.gauss(0, .03), y * 2.62 + .02, 'z', col, 100 + n, hide, (i, j, k) in hollow, r.choice(BRANDS) if r.random() < .22 else None)
        if h: STOPS[-1] = (*STOPS[-1][:4], h * 2.62) if (i, j, k) not in hollow else STOPS[-1]
    for key in ((0, 4), (2, 10), (5, 3), (7, 9), (3, 16), (6, 14)):      # ways up: an iron ladder hooked on the end of a low one
        i, j = key; c = [(STACK[i, j, k][2], k) for k in (0, 1) if 0 < STACK[i, j, k][2] < 3]
        if not c: h = 2; k = 0
        else: h, k = c[0]
        x, z, _ = STACK[i, j, k]; w = 'W' if k == 0 else 'E'; H = h * 2.62
        if c: ladder(x - 1.22, x + 1.22, z - 3.03, z + 3.03, x + (-1.22 if w == 'W' else 1.22), z, w, H)
    print(n, 'containers')
    # a machine that lifts them, left with one in its arms; trucks waiting for theirs
    mover(230.5, 128, 0); lorry(131, 104, 0, '#8A7A4A'); lorry(131, 176, 0, '#6A3A30', None); lorry(239.8, 160, math.pi, '#4A5A66', '#31566A')
    for x, z in ((131.6, 92), (224.4, 214.8), (131.2, 150), (225, 86), (225.4, 146), (226, 186)): mast(x, z)
def mast(x, z, H=19):
    at(x, z); pipe([(x, z, 0), (x, z, H / 2), (x, z, H)], [.24, .19, .13], '#77746A', 10, small=False); bx(x, .4, z, 1.2, .8, 1.2, 'concrete', rgb('#A59C8A'), ch=.06); stop(x - .6, x + .6, z - .6, z + .6, .8)
    for a in np.linspace(0, 2 * math.pi, 7)[:-1]: bx(x + math.cos(a) * .8, H + .1, z + math.sin(a) * .8, .5, .4, .3, 'metal', rgb('#8A877C'), -a, ch=.03)
    a = np.linspace(0, 2 * math.pi, 17); tube(np.stack([-x + np.cos(a) * .8, 24 - z + np.sin(a) * .8, 0 * a + H - .1], 1), .04, 'metal', rgb('#6A675C'), 5)
def wheel(x, z, r, w, yaw=0, y=None): f = np.array([-math.cos(yaw), -math.sin(yaw), 0]); c = g(x, z, r if y is None else y); tube(np.array([c + f * w * q for q in (-.5, -.46, -.36, .36, .46, .5)]), np.array([.62, .92, 1, 1, .92, .62]) * r, 'cloth', rgb('#25231F'), 18, small=False, caps=True); tube(np.array([c + f * w * q for q in (-.52, 0, .52)]), r * .42, 'metal', rgb('#8A8474'), 10, caps=True)
def lorry(x, z, yaw, col, load='#A3813A', flat=False):
    "a truck and its trailer, nose toward +z before it's turned"
    at(x, z); c, s = math.cos(yaw), math.sin(yaw); R = lambda a, b: (x + a * c - b * s, z + a * s + b * c); B = lambda a, y, b, w, h, d, m, k, **q: bx(R(a, b)[0], y, R(a, b)[1], w, h, d, m, k if not isinstance(k, str) else rgb(k), -yaw, **q)
    B(0, 1.0, 5.2, 2.0, .3, 5.6, 'metal', '#3A3833'); 
    for y, w, h, d, b in ((1.62, 2.44, 1.0, 2.2, 6.6), (2.62, 2.4, 1.1, 1.9, 6.42), (3.28, 2.1, .3, 1.5, 6.3)): B(0, y, b, w, h, d, 'cloth', col, ch=.16)
    B(0, 2.62, 7.36, 2.1, .84, .06, 'metal', '#15181A', ch=.02); [B(e * 1.205, 2.6, 6.6, .03, .7, 1.0, 'metal', '#15181A', ch=.01) for e in (-1, 1)]; B(0, 1.5, 7.72, 1.5, .62, .06, 'metal', '#26241F', ch=.01); [B(0, 1.26 + i * .13, 7.76, 1.44, .03, .04, 'metal', '#8E8A7E', ch=0) for i in range(5)]; B(0, .72, 7.74, 2.44, .34, .24, 'metal', '#6A675C', ch=.05); [B(e * .95, 1.0, 7.74, .34, .2, .08, 'metal', '#D8D2C2', ch=.03) for e in (-1, 1)]; [B(e * 1.42, 2.6, 7.2, .1, .62, .28, 'metal', '#26241F', ch=.03) for e in (-1, 1)]; pipe([(*R(-.95, 5.3), .9), (*R(-.95, 5.3), 2.4), (*R(-.95, 5.3), 3.9)], .08, '#8E8A7E'); [lying(*R(e * 1.05, 4.9), .82, .3, 1.2, 'z', 'metal', '#8E8A7E', 12) for e in (-1, 1)] if abs(s) < .1 else None
    B(0, 1.14, -.6, 2.3, .22, 12.2, 'metal', '#3A3833'); [B(0, 1.0, b, 2.44, .16, .2, 'metal', '#3A3833', ch=0) for b in (-6, -3, 0, 3)]
    for b in (6.5, 3.6, 2.4, -4.0, -5.3): [wheel(*R(e * 1.02, b), .5, .34, yaw) for e in (-1, 1)]
    if load: q = R(0, -.6 - (0 if flat else 2.4)); tin(q[0], q[1], 1.26, 'z' if abs(s) < .5 else 'x', load, int(x * 7 + z)); q = R(0, 3.7); 
    a, b = R(-1.25, -6.8), R(1.25, 7.8); stop(a[0], b[0], a[1], b[1], 3.4 if load else 2.2)
def mover(x, z, yaw):
    "the big yellow thing that carries them"
    at(x, z); Y = '#B08A2E'; bx(x, 1.3, z, 2.6, 1.0, 6.4, 'cloth', rgb(Y), ch=.14); bx(x, 1.75, z - 2.6, 2.7, 1.3, 1.6, 'cloth', rgb(Y, .92), ch=.2); bx(x, 2.9, z - .3, 1.3, 1.7, 1.6, 'metal', rgb('#1C2022'), ch=.08); bx(x, 3.78, z - .3, 1.4, .08, 1.7, 'cloth', rgb(Y), ch=.02)
    [wheel(x + e * 1.35, z + b, .82, .7) for e in (-1, 1) for b in (-2.1, 2.2)]; pipe([(x, z - 2.6, 3.0), (x, z + 1, 4.6), (x, z + 4.9, 6.3)], .34, Y, 8, small=False); pipe([(x, z + 1, 1.8), (x, z + 1.2, 3.1), (x, z + 1.6, 4.4)], .14, '#8E8A7E'); pipe([(x, z + 4.9, 6.3), (x, z + 5.0, 5.7), (x, z + 5.0, 5.3)], .2, '#3A3833'); bx(x, 5.25, z + 5, 6.0, .22, .8, 'cloth', rgb(Y), ch=.03); tin(x, z + 5, 2.6, 'x', '#7E3A2E', 901, brand='HALCYON'); stop(x - 1.7, x + 1.7, z - 3.4, z + 3.2, 3.8)

# ---------- the quay: cranes and the ship ----------
def cranes():
    for n, c in enumerate((122, 188)):
        K = '#3E6078' if n else '#A8893C'; at(114, c)
        for x in (105, 124):
            for s in (-1, 1): bx(x, 8.6, c + s * 7.2, .95, 15.6, .95, 'metal', rgb(K), ch=.05); bx(x, .75, c + s * 7.2, 1.3, 1.0, 3.4, 'metal', rgb('#4A483F'), ch=.08); [wheel(x, c + s * 7.2 + q, .34, .3, 0) for q in (-1.2, -.4, .4, 1.2)]; stop(x - .7, x + .7, c + s * 7.2 - 1.7, c + s * 7.2 + 1.7, 3); pipe([(x, c + s * 7.2, 16), (114.5, c + s * 4.6, 25), (106, c + s * 3.4, 40)], .3, K, 8, small=False) if x > 110 else pipe([(x, c + s * 7.2, 16), (x + .4, c + s * 5, 28), (106, c + s * 3.4, 40)], .34, K, 8, small=False)
            bx(x, 16.2, c, .9, 1.1, 15.4, 'metal', rgb(K), ch=.05); pipe([(x, c - 7, 3), (x, c, 9.5), (x, c + 7, 16)], .16, K, 7, small=False); pipe([(x, c + 7, 3), (x, c, 9.5), (x, c - 7, 16)], .16, K, 7, small=False)
        for s in (-1, 1): bx(114.5, 16.2, c + s * 7.2, 19.4, 1.0, .8, 'metal', rgb(K), ch=.05); bx(101, 26, c + s * 1.7, 92, 1.3, .55, 'metal', rgb(K), ch=.04); pipe([(105, c + s * 7.2, 3.2), (114.5, c + s * 7.2, 9.6), (124, c + s * 7.2, 15.8)], .16, K, 7, small=False); [pipe([(106, c + s * 2.6, 40), ((106 + x) / 2, c + s * 2.2, 33.4), (x, c + s * 1.7, 26.7)], .09, '#6A675C', 6) for x in (62, 80, 140)]
        for x in np.arange(57, 146, 4.4): bx(x, 25.6, c, .22, .3, 3.4, 'metal', rgb(K), ch=0); bx(x, 26.9, c - 2.5, 4.3, .05, .9, 'metal', rgb('#7A766A'), ch=0)
        rail([(56, c - 2.95), (146, c - 2.95)], 1.0, K, 26.9, 4.4); bx(106, 40, c, .7, .7, 7.6, 'metal', rgb(K), ch=.04); bx(134, 28.6, c, 9, 3.8, 5.2, 'metal', rgb('#B9B2A2'), ch=.1); bx(121.5, 24.2, c + 1.9, 2.3, 2.2, 2.1, 'metal', rgb('#20262A'), ch=.12)      # where the winches are, and where he sits
        tx = 88 if n else 112; bx(tx, 25.0, c, 4.6, .9, 4.2, 'metal', rgb('#4A483F'), ch=.06); ty = 12.4 if n else 9.0; [pipe([(tx + a, c + b, 24.6), (tx + a, c + b, (24.6 + ty) / 2), (tx + a, c + b, ty + .3)], .03, '#26241F', 4) for a in (-1, 1) for b in (-.9, .9)]; bx(tx, ty, c, 2.3, .4, 6.0, 'metal', rgb('#B08A2E'), ch=.04); tin(tx, c, ty - 2.75, 'z', PAINT[n * 2 + 1], 880 + n, brand='KESTREL' if n else 'NORDHAV')
        # its switch house between the back legs: a roof with a rail round it, seven metres up
        x0, x1, z0, z1, H = 121.7, 126.3, c - 4, c + 4, 7.2; bx((x0 + x1) / 2, H / 2, c, x1 - x0, H, z1 - z0, 'metal', rgb('#A59F8E'), ch=.06); [bx(x1 + .02, 1.0 + q * 1.1, c + e, .06, .72, 1.5, 'metal', rgb('#7E796B'), ch=.01) for e in (-2.7, 2.7) for q in range(3)]; [bx(x0 - .03, 5.2, c + e, .06, 1.0, 1.3, 'metal', rgb('#23282A'), ch=.01) for e in (-2.6, 0, 2.6)]; stop(x0, x1, z0, z1, H); rail([(x0 + .1, z0 + .1), (x0 + .1, z1 - .1), (x1 - .1, z1 - .1), (x1 - .1, c + .7)], .95, '#B79A3C', H); rail([(x1 - .1, c - .7), (x1 - .1, z0 + .1), (x0 + .1, z0 + .1)], .95, '#B79A3C', H); ladder(x0, x1, z0, z1, x1, c, 'E', H + .05); words('SELKA %d' % (n + 1), 105 - .5, 13, c, 'W', .1, K) if False else words(str(n + 1), x1, 5.4, c + 2.7, 'E', 1.0, '#4A483F'); PERCH.extend([(x0 + 1, c - 2.6, H), (x0 + 1, c + 2.8, H)])
DECK = 4.2; S0, S1 = 88, 224; SX = 87.2
def beam_(z): return 11.2 * (1 - np.clip((z - 194) / 30.2, 0, 1) ** 2.3) * (1 - .22 * np.clip((92 - z) / 4, 0, 1) ** 2)
def ship():
    "the Halcyon, a hundred and thirty-six metres of her, light in the water"
    z = np.unique(np.r_[np.linspace(S0, 194, 54), np.linspace(194, S1, 26)]); ys = np.array([-3.2, -1.6, -.6, .5, 1.6, 2.8, DECK, DECK + 1.05]); b = beam_(z)
    for s in (-1, 1):
        for a in range(0, len(z) - 1, 13):
            I = slice(a, min(len(z), a + 14)); Zs, Bs = z[I], b[I]; at(94, Zs.mean()); flare = np.clip((Zs - 196) / 28, 0, 1)[:, None] * np.clip((ys - 1) / 4, 0, 1)[None] * 1.8; k = noise2(Zs[:, None] * .12 + 5 * s + 9, ys[None] * .9 + 7, 33, 4)[..., None]; low = (ys < -.5)[None, :, None]; c = np.where(low, np.array(rgb('#7A3A30')), np.array(rgb('#2E3A44'))) * (.74 + .5 * k); ru = np.clip(noise2(Zs[:, None] * .55, ys[None] * .12 + 20, 34, 3) - .60, 0, 1)[..., None] * 3; c = c * (1 - ru) + np.array(rgb('#80502F')) * ru; P = np.stack([-(SX + s * (Bs[:, None] + flare * (Bs[:, None] > .3))), 24 - np.broadcast_to(Zs[:, None], flare.shape), np.broadcast_to(ys[None], flare.shape)], 2); grid(P, 'metal', c, both=False); grid(P[:, -2:] + np.array([s * .1, 0, 0]), 'metal', c[:, -2:] * 1.2, np.broadcast_to([s * 1., 0, 0], (len(Zs), 2, 3)))
            tube(P[:, -1] + np.array([0, 0, .03]), .08, 'metal', rgb('#8E8A7E'), 6)
    at(88, 92); put('metal', [[g(SX - beam_(S0), S0, DECK + 1), g(SX + beam_(S0), S0, DECK + 1), g(SX + beam_(S0), S0, -3)], [g(SX - beam_(S0), S0, DECK + 1), g(SX + beam_(S0), S0, -3), g(SX - beam_(S0), S0, -3)]], rgb('#2E3A44')); words('HALCYON', SX, 3.2, S0, 'S', 1.1, '#D8D2C2'); words('SELKA', SX, 1.9, S0, 'S', .6, '#D8D2C2'); words('HALCYON', SX + 9.6 + .9, 3.7, 205, 'E', 1.0, '#D8D2C2', dx=1.0)
    for a in range(0, len(z) - 1, 6):      # the deck
        I = z[a:a + 7]; at(88, I.mean()); u = np.linspace(-1, 1, 9); P = np.stack([np.stack([-(SX + q * beam_(I)), 24 - I, 0 * I + DECK], 1) for q in u], 1); k = noise2(I[:, None] * .4, u[None] * 4 + 6, 35, 4)[..., None]; c = np.array(rgb('#5E4A3E')) * (.75 + .5 * k); geo.mapped = False; grid(P, 'metal', c, np.broadcast_to([0, 0, 1.], P.shape))
        q0, q1 = I[0], I[-1]; w = float(min(beam_(q0), beam_(q1), beam_((q0 + q1) / 2))); w > .5 and stop(SX - w, SX + w if w < 10.5 else EDGE + .2, q0, q1, DECK)
    # where they live, at the back
    x0, x1 = 78.4, 96.0
    for i, (a, c, e, f) in enumerate(((78.4, 96, 92, 110), (79.4, 95, 93, 109), (80.4, 94, 94, 108), (77, 97.4, 100, 108))):
        y = DECK + i * 2.75; at((a + c) / 2, (e + f) / 2); bx((a + c) / 2, y + 1.375, (e + f) / 2, c - a, 2.75, f - e, 'metal', rgb('#C9C2B2'), ch=.08); [bx(q, y + 1.6, f + .02, .62 if i < 3 else 1.5, .62 if i < 3 else 1.0, .06, 'metal', rgb('#1A2024'), ch=.05) for q in np.arange(a + 1.4, c - .8, 2.1)]; [bx(q, y + 1.6, e - .02, .62, .62, .06, 'metal', rgb('#1A2024'), ch=.05) for q in np.arange(a + 1.4, c - .8, 2.6)]
        for s, X in ((-1, a), (1, c)): [bx(X + s * .02, y + 1.6, q, .06, .62 if i < 3 else 1.0, .62 if i < 3 else 1.5, 'metal', rgb('#1A2024'), ch=.05) for q in np.arange(e + 1.2, f - .6, 2.1)]
        rail([(a, f - .05), (a, e + .05), (c, e + .05), (c, f - .05)], .95, '#D8D2C2', y + 2.75, 2.2); stop(a, c, e, f, y + 2.75) if i < 3 else None
    H = DECK + 11; pipe([(87, 97, H), (87, 97, H + 2.2), (87, 97, H + 4.2)], [1.6, 1.5, 1.35], '#23272B', 18, small=False); bx(87, H + 3.0, 97, 3.4, .7, 3.4, 'metal', rgb('#B5A04A'), ch=.3) if False else None; bird(88.56, H + 2.4, 97, .9); pipe([(87, 104, H), (87, 104, H + 3), (87, 104, H + 6)], .12, '#D8D2C2'); bx(87, H + 4.2, 104, 3.2, .16, .3, 'metal', rgb('#D8D2C2'), .3); [pipe([(87 + e, 104, H + 5), (87 + e * 1.6, 104, H + 5.1), (87 + e * 2, 104, H + 5.2)], .02) for e in (-1, 1)]
    for s, x in ((1, 97.0), (-1, 77.4)): at(x, 100); lying(x, 96.8, DECK + 4.2, .95, 5.2, 'z', 'cloth', '#B5552E', 14); [pipe([(x - s * 1.2, 96.8 + e, DECK + 2.8), (x - s * .8, 96.8 + e, DECK + 5.4), (x, 96.8 + e, DECK + 5.6)], .09, '#D8D2C2') for e in (-1.9, 1.9)]
    # hatches with boxes on them, two cranes of its own, winches, a chain
    for n, (a, b_) in enumerate(((116, 136), (143, 163), (170, 190))):
        at(87, (a + b_) / 2); bx(87, DECK + .7, (a + b_) / 2, 14.4, 1.4, b_ - a, 'metal', rgb('#6E4436'), ch=.05); [bx(87, DECK + 1.45, a + (i + .5) * (b_ - a) / 5, 14.2, .14, (b_ - a) / 5 - .1, 'metal', rgb('#7C5040', .9 + .1 * (i % 2)), ch=.03) for i in range(5)]; stop(79.8, 94.2, a, b_, DECK + 1.5)
        for i in range(5):
            for j in range(3):
                q = random.Random(n * 40 + i * 7 + j); X, Zz = 81.4 + i * 2.8, a + 3.4 + j * 6.4; 
                for y in range(q.choice((0, 1, 1, 2)) if n != 1 else (0 if i in (3, 4) else q.choice((0, 1)))): tin(X, Zz, DECK + 1.54 + y * 2.62, 'z', q.choice(PAINT), n * 40 + i * 7 + j + 500 + y, brand='KESTREL' if q.random() < .3 else None); stop(X - 1.22, X + 1.22, Zz - 3.03, Zz + 3.03, DECK + 1.54 + (y + 1) * 2.62)
    for q in (139.5, 166.5): at(87, q); cyl(87, q, DECK, DECK + 7.5, 1.1, 'metal', '#B08A2E', 14); bx(87, DECK + 8.4, q, 3, 1.9, 2.6, 'metal', rgb('#B08A2E'), ch=.1); pipe([(87, q, DECK + 8.6), (87, q + 9, DECK + 9.6), (87, q + 19, DECK + 10.4)], [.5, .42, .24], '#B08A2E', 8, small=False); stop(85.8, 88.2, q - 1.2, q + 1.2, DECK + 7.5)
    for x in (84, 90): at(x, 200); lying(x, 200, DECK + .7, .55, 1.8, 'x', 'metal', '#4A6048', 14); bx(x, DECK + .2, 200, 2.4, .4, 1.4, 'metal', rgb('#4A483F')); stop(x - 1.2, x + 1.2, 199.2, 200.8, DECK + 1.2); pipe([(x, 200.6, DECK + .8), (x + .1, 206, DECK + .5), (87 + (x - 87) * .7, 214, DECK + .3)], .09, '#4A3A30')
    pipe([(87, 217, DECK), (87, 217, DECK + 4), (87, 217, DECK + 8)], .16, '#D8D2C2')
    for a, b_ in ((91, 86), (109, 104), (191, 212), (212, 226)): at(100, b_); wire(g(SX + beam_(np.array(float(a))) + .2, a, DECK + .6), g(EDGE + 1.6, b_, .5), .6, .045)
    # the ways up: an iron ladder at each end of the gangway side, where the rail has a gap
    for q, a, b in ((113, 89, 140), (166.5, 140, 215)): ladder(80, EDGE + .2, a, b, EDGE + .2, q, 'E', DECK + 1.1)      # each its own half: one roof takes one ladder
    PERCH.extend([(97.2, 119, DECK), (97.2, 131, DECK), (97.2, 146, DECK), (97.2, 158, DECK), (97.2, 175, DECK), (97.0, 188, DECK), (92.6, 112.5, DECK), (95.0, 103.5, DECK + 5.5)])
def bird(x, y, z, s):
    "Corvus's mark: a bird with its wings up, in a ring"
    q = Polygon([(-.1, -.75), (.12, -.7), (.16, -.2), (.55, .05), (1.0, .62), (.62, .42), (.42, .5), (.2, .22), (.06, .42), (-.12, .5), (-.3, .4), (-.08, .24), (-.28, .2), (-.5, .52), (-.66, .4), (-1.0, .6), (-.6, .02), (-.2, -.2)]); T = geo.cut(q); O = g(x, z, y); f = O + T[..., :1] * s * np.array([0, -1., 0]) + T[..., 1:] * s * np.array([0, 0, 1.]); put('cloth', f, rgb('#E8E2D2'), np.broadcast_to([-1., 0, 0], f.shape), small=True)

# ---------- sheds, offices ----------
def shed(x0, x1, z0, z1, H, col, gaps, ruin=0., name='', seed=1):
    "a steel hall: corrugated walls, trusses, a roof with holes in it"
    r = random.Random(seed); cx, cz = (x0 + x1) / 2, (z0 + z1) / 2; rise = 3.0; ridge.BUSY.append((x0 - 1, x1 + 1, z0 - 1, z1 + 1)); ks = [((x0, z0, x1, z0), 'S', 'x'), ((x0, z1, x1, z1), 'N', 'x'), ((x0, z0, x0, z1), 'W', 'z'), ((x1, z0, x1, z1), 'E', 'z')]
    for (a, b, c, d), w, al in ks:
        lo, hi = (a, c) if al == 'x' else (b, d); gg = sorted((m, wd, h) for m, wd, h in gaps.get(w, ())); u = lo; runs = []
        for m, wd, h in gg: runs.append((u, m - wd / 2, 0)); runs.append((m - wd / 2, m + wd / 2, h)); u = m + wd / 2
        runs.append((u, hi, 0)); ox, oz = dict(S=(0, -1), N=(0, 1), W=(-1, 0), E=(1, 0))[w]
        for p, q, h in runs:
            n = max(1, int((q - p) / 5.5))
            for i in range(n):
                s, e = p + (q - p) * i / n, p + (q - p) * (i + 1) / n; m = (s + e) / 2; at(m if al == 'x' else a, b if al == 'x' else m); k = max(1, int((e - s) / .32)) * 4; t = np.arange(k + 1) / k * (e - s) + s; dep = np.array([0, 0, .06, .06])[np.arange(k + 1) % 4]; base = max(h, 1.1); ys = np.linspace(base, H, 5); X = a + ox * dep if al == 'z' else t; Z = b + oz * dep if al == 'x' else t; X, Z = np.broadcast_to(X, t.shape), np.broadcast_to(Z, t.shape); P = np.stack([np.stack([-X, 24 - Z, 0 * t + y], 1) for y in ys], 1); f = noise2(t[:, None] * .5 + seed, ys[None] * .4, 40 + seed, 4)[..., None]; c_ = np.array(rgb(col)) * (.78 + .42 * f); ru = np.clip(f - .56, 0, 1) * 3.2; c_ = c_ * (1 - ru) + np.array(rgb('#7A4A2E')) * ru; nn = np.array([-ox, -oz, 0.]); fw = np.gradient(P, axis=0); N = np.cross(fw, (0, 0, 1.)); N /= np.linalg.norm(N, axis=2)[..., None]; N *= np.sign((N * nn).sum(2, keepdims=True) + 1e-9)
                if r.random() > ruin * .5: grid(P, 'metal', c_, N * .6 + nn * .4, both=True)
                if h == 0: bx(m if al == 'x' else a, .55, b if al == 'x' else m, e - s if al == 'x' else .34, 1.1, .34 if al == 'x' else e - s, 'concrete', rgb('#9A917E', r.uniform(.9, 1.05)), ch=.03)
            if h == 0: stop(p, q, b - .2, b + .2, H) if al == 'x' else stop(a - .2, a + .2, p, q, H)
            else: [bx(v if al == 'x' else a, h / 2, b if al == 'x' else v, .3, h, .3, 'metal', rgb('#4A483F'), ch=.02) for v in (p, q)]; bx((p + q) / 2 if al == 'x' else a, h, b if al == 'x' else (p + q) / 2, q - p if al == 'x' else .32, .3, .32 if al == 'x' else q - p, 'metal', rgb('#4A483F'), ch=.02); h > 3.5 and [bx((p + q) / 2 if al == 'x' else a - ox * .3, h + .1 + j * .0, b - oz * .3 if al == 'x' else (p + q) / 2, q - p if al == 'x' else .4, .5, .4 if al == 'x' else q - p, 'metal', rgb('#6A675C'), ch=.08) for j in (0,)]
    n = round((z1 - z0) / 6.5); st = (z1 - z0) / n; gone = {i for i in range(n) if r.random() < ruin}
    for i in range(n + 1):      # trusses on their posts
        z = z0 + i * st; at(cx, z); down = i in gone and i - 1 in gone; [bx(x, H / 2, z, .3, H, .34, 'metal', rgb('#5E5A4E'), ch=.02) for x in (x0 + .35, x1 - .35)]
        if down: continue
        for s in (-1, 1):
            e = (x0 if s < 0 else x1) - s * .3; pipe([(e, z, H), ((e + cx) / 2, z, H + rise / 2), (cx, z, H + rise)], .09, '#5E5A4E', 6)
            for k in range(1, 5): X = e + (cx - e) * k / 5; pipe([(X, z, H), (X, z, H + rise * k / 10), (X, z, H + rise * k / 5)], .045, '#5E5A4E', 5); X2 = e + (cx - e) * (k + 1) / 5; pipe([(X, z, H), ((X + X2) / 2, z, H + rise * (k + 1) / 10), (X2, z, H + rise * (k + 1) / 5)], .04, '#5E5A4E', 5)
        pipe([(x0 + .3, z, H), (cx, z, H), (x1 - .3, z, H)], .08, '#5E5A4E', 6)
    for i in range(n):
        for s in (-1, 1):
            for j in range(3):
                if i in gone and r.random() < .8 or r.random() < ruin * .25: continue
                a, b = cx + s * (x1 - cx + .5) * j / 3, cx + s * (x1 - cx + .5) * (j + 1) / 3; u = np.linspace(0, 1, 5); k = 25; v = np.linspace(z0 + i * st - (.4 if i == 0 else 0), z0 + (i + 1) * st + (.4 if i == n - 1 else 0), k); X = a + (b - a) * u; at((a + b) / 2, v.mean()); Y = H + .12 + rise * (1 - np.abs(X - cx) / (x1 - cx)); P = np.stack([np.stack([-X, 0 * X + 24 - q, Y + .05 * (m % 2)], 1) for m, q in enumerate(v)], 0); f = noise2(v[:, None] * .35 + 7, X[None] * .35, 60 + seed, 4)[..., None]; clear = (i * 3 + j + (s > 0)) % 7 == 3; c_ = np.array(rgb('#C6C9BE' if clear else '#8E8878')) * (.72 + .5 * f); ru = np.clip(f - .52, 0, 1) * (0 if clear else 3.4); c_ = c_ * (1 - ru) + np.array(rgb('#7A4A2E')) * ru; grid(P, 'metal', c_, both=True)
    ladder(x0, x1, z0, z1, x0 if name == 'B' else x1, cz + 6, 'W' if name == 'B' else 'E', H + .1); words('SHED ' + name, cx if gaps.get('S', [(0, 0, 0)])[0][0] != cx else cx + 11, H - 1.1, z0, 'S', 1.0, '#3A3833', dx=.12)
    PERCH.extend([(x0 + 2.2, z0 + 2.2, H + .35 + 0.31), (x1 - 2.2, z0 + 2.4, H + .66)])
def rack(x, z, L, seed):
    r = random.Random(seed); at(x, z)
    for i in range(int(L / 2.8) + 1): [bx(x + s * .5, 2.2, z - L / 2 + i * 2.8, .1, 4.4, .08, 'metal', rgb('#3E5E78'), ch=0) for s in (-1, 1)]
    for y in (.2, 1.7, 3.2):
        for s in (-1, 1): bx(x + s * .5, y, z, .06, .12, L, 'metal', rgb('#B5602E'), ch=0)
        for i in range(int(L / 1.4)):
            if r.random() < .72: q = r.random(); Z = z - L / 2 + .7 + i * 1.4; bx(x, y + .14, Z, 1.0, .1, 1.1, 'wood', rgb('#7A664A'), ch=0); q < .5 and bx(x + r.gauss(0, .03), y + .19 + .38, Z, .9, .76 * r.uniform(.7, 1.1), .95, 'wood', rgb(r.choice(('#94774E', '#A38A60', '#6E5638'))), r.gauss(0, .04), ch=.015); .5 < q < .8 and [bx(x + a * .24, y + .19 + .14 + k * .26, Z + b * .24, .44, .25, .44, 'cloth', rgb(r.choice(('#C6B895', '#A79A78', '#7E8A78'))), r.gauss(0, .05), ch=.05) for a in (-1, 1) for b in (-1, 1) for k in range(r.randint(1, 3))]
    stop(x - .55, x + .55, z - L / 2, z + L / 2, 4.4)
def lifter(x, z, yaw):
    at(x, z); c, s = math.cos(yaw), math.sin(yaw); R = lambda a, b: (x + a * c - b * s, z + a * s + b * c); B = lambda a, y, b, w, h, d, m, k, **q: bx(R(a, b)[0], y, R(a, b)[1], w, h, d, m, rgb(k), -yaw, **q); B(0, .62, -.3, 1.1, .6, 1.7, 'cloth', '#B08A2E', ch=.1); B(0, 1.05, -.85, 1.05, .5, .6, 'cloth', '#B08A2E', ch=.12); B(0, 1.05, -.15, .5, .14, .5, 'cloth', '#26241F', ch=.05); [pipe([(*R(a * .5, b), .9), (*R(a * .48, b), 1.6), (*R(a * .45, b), 2.1)], .03, '#26241F') for a in (-1, 1) for b in (-.8, .45)]; B(0, 2.12, -.18, 1.04, .05, 1.4, 'metal', '#26241F'); [B(a * .35, 1.2, .72, .1, 2.3, .1, 'metal', '#3A3833', ch=0) for a in (-1, 1)]; [B(a * .28, .12, 1.3, .12, .05, 1.1, 'metal', '#8E8A7E', ch=0) for a in (-1, 1)]; [wheel(*R(a * .5, b), .28, .2, yaw) for a in (-1, 1) for b in (-.85, .42)]; stop(x - .8, x + .8, z - .9, z + .9, 2.1)
def sheds():
    ridge.BUSY.clear(); shed(136, 178, 236, 284, 7.0, '#7E8A82', dict(S=[(147, 6, 5), (167, 6, 5)], N=[(157, 6, 5)], E=[(262, 1.5, 2.3), (242, 1.5, 2.3)], W=[(256, 5, 4.6)]), .08, 'A', 2); shed(188, 224, 236, 284, 7.0, '#8A6A58', dict(S=[(206, 6, 5)], N=[(198, 1.5, 2.3), (214, 5, 4.6)], W=[(248, 1.5, 2.3), (270, 5, 4.6)], E=[(264, 1.5, 2.3)]), .5, 'B', 5)
    for x, z, L, s in ((142, 262, 28, 1), (147.5, 262, 28, 2), (172, 266, 22, 3), (165, 270, 14, 4), (221, 254, 22, 5)): rack(x, z, L, s)
    lifter(157, 252, .6); lifter(154, 241.4, 2.2); lifter(202, 256, -1.1); r = random.Random(8)
    for x, z, n in ((158, 262, 5), (153, 270, 4), (160, 244, 3), (196, 243, 5), (212, 262, 6), (205, 274, 5), (193, 262, 3), (169, 245, 4)):
        for i in range(n): X, Z = x + r.gauss(0, 1.2), z + r.gauss(0, 1.2); at(X, Z); k = r.uniform(.8, 1.25); bx(X, .5 * k + .02, Z, 1.2 * k, 1.0 * k, 1.0 * k, 'wood', rgb(r.choice(('#8A7250', '#6E5638', '#9A8258'))), r.random() * 3, ch=.02); [bx(X, .5 * k + e * .42 * k, Z, 1.24 * k, .08, 1.04 * k, 'wood', rgb('#5A4630'), 0, ch=0) for e in ()]; stop(X - .6 * k, X + .6 * k, Z - .55 * k, Z + .55 * k, 1.0 * k)
    for i in range(26): x, z = r.uniform(190, 222), r.uniform(240, 282); at(x, z); q = r.random() * 6.3; bx(x, .05 + r.random() * .06, z, r.uniform(2, 4), .03, r.uniform(1, 2), 'metal', rgb('#7E6A56', r.uniform(.7, 1.1)), q, ch=0, jit=.06, rnd=r)
    at(208, 266); heap(-208, 24 - 268, 5, 3.4, 1.5, 60, 9); [pipe([(200 + i * 4, 262, .4), (203 + i * 4, 267, 2.6 - i), (207 + i * 4, 272, 6.2 - i * 2)], .1, '#5E5A4E', 6) for i in range(3)]
    for x, z in ((157, 260), (206, 250)): tin(x, z, .02, 'x' if x > 200 else 'z', '#31566A', int(x), hollow=x < 200)
def office(x0, x1, z0, z1, h, col, S=(), N=(), E=(), W=(), inner=(), sign_=None, way='E', at_=None, seed=1):
    "concrete, one floor, a flat roof you can stand on"
    at((x0 + x1) / 2, (z0 + z1) / 2); r = random.Random(seed); geo.mapped = True; ridge.BUSY.append((x0 - 1, x1 + 1, z0 - 1, z1 + 1))
    for (a, gaps) in (((x0, z0, x1, z0), S), ((x0, z1, x1, z1), N), ((x0, z0, x0, z1), W), ((x1, z0, x1, z1), E)): wall(*a, h + .7, 'concrete', rgb(col), .34, gaps, edge='brick', ecol=rgb('#8C5A42'))
    for a in inner: wall(*a[:4], h, 'plaster', rgb('#B9B09A'), .2, a[4])
    X, Z = np.meshgrid(np.linspace(x0, x1, 9), np.linspace(z0, z1, 7), indexing='ij'); n = noise2(X * .4, Z * .4, seed, 3)[..., None]; up = np.broadcast_to([0, 0, 1.], (*X.shape, 3)); grid(np.stack([-X, 24 - Z, 0 * X + .06], 2), 'concrete', np.array(rgb('#8E8674')) * (.8 + .4 * n), up); grid(np.stack([-X, 24 - Z, 0 * X + h + .14], 2), 'concrete', np.array(rgb('#9A8E78')) * (.75 + .4 * n), up); grid(np.stack([-X, 24 - Z, 0 * X + h - .1], 2), 'plaster', np.array(rgb('#B9B09A')) * (.8 + .3 * n), -up); geo.mapped = False
    for a in (x0, x1):
        for b in (z0, z1): bx(a, h / 2 + .3, b, .5, h + .62, .5, 'concrete', rgb(col, .92), ch=.05)
    for a, b, q, d in ((x0, z0, x1, z0), (x0, z1, x1, z1), (x0, z0, x0, z1), (x1, z0, x1, z1)): bx((a + q) / 2, h + .74, (b + d) / 2, abs(q - a) + .56, .12, abs(d - b) + .56, 'concrete', rgb('#A8A08E'), ch=.03)
    for gaps, al, c in ((S, 1, z0), (N, 1, z1), (W, 0, x0), (E, 0, x1)):
        for m, w, lo, hi in gaps: bx(m if al else c, hi + .12, c if al else m, w + .4 if al else .5, .22, .5 if al else w + .4, 'concrete', rgb('#8E8674'), ch=.03); lo > .2 and bx(m if al else c, lo - .04, c if al else m, w + .2 if al else .6, .08, .6 if al else w + .2, 'concrete', rgb('#A8A08E'), ch=.02); lo > .2 and [bx(m + e if al else c, (lo + hi) / 2, c if al else m + e, .05, hi - lo, .05, 'metal', rgb('#4A483F'), ch=0) for e in (-w / 2 + .03, 0, w / 2 - .03)]
    for i in range(3): X_, Z_ = r.uniform(x0 + 2, x1 - 2), r.uniform(z0 + 2, z1 - 2); bx(X_, h + .6, Z_, 1.3, .9, 1.0, 'metal', rgb('#B9B2A2'), ch=.05)
    q = at_ if at_ is not None else (z0 + z1) / 2 if way in 'EW' else (x0 + x1) / 2; ladder(x0, x1, z0, z1, dict(E=x1 + .17, W=x0 - .17).get(way, q), dict(N=z1 + .17, S=z0 - .17).get(way, q), way, h + .8)
    if sign_: words(sign_, (x0 + x1) / 2, h + .1, z0, 'S', .7, '#3A4A56', dx=.2)
    PERCH.extend([(x0 + 1.4, z0 + 1.4, h + .15), (x1 - 1.5, z1 - 1.5, h + .15)])
DR = lambda m, w=1.4: (m, w, 0, 2.25)
WN = lambda m, w=1.6: (m, w, 1.0, 2.2)
def desk(x, z, yaw=0): at(x, z); table(x, z, 1.6, .8); bx(x + .3, 1.0, z, .5, .4, .06, 'metal', rgb('#26241F'), yaw, ch=.02); bx(x - .4, .81, z, .3, .03, .22, 'cloth', rgb('#E4DCC6'), .3, ch=0); bx(x, .45, z + .8, .5, .08, .5, 'cloth', rgb('#4A4E58'), .3, ch=.03); bx(x, .8, z + 1.02, .5, .6, .07, 'cloth', rgb('#4A4E58'), .3, ch=.03); pipe([(x, z + .8, .05), (x, z + .8, .25), (x, z + .8, .44)], .04)
def offices():
    office(150, 178, 32, 48, 3.7, '#B4A78E', [WN(155), DR(164, 2), WN(173)], [WN(156), DR(169)], [WN(37), DR(43.6)], [WN(40)], ((160, 32, 160, 48, [DR(41)]), (160, 40, 178, 40, [DR(166.4), DR(174)])), 'CUSTOMS   PORT OF SELKA', 'W', 44, 1)
    office(298, 318, 144, 159, 3.7, '#A9A190', [WN(303), DR(309)], [WN(302), WN(306), DR(313)], [WN(150)], [DR(151)], ((308, 151, 318, 151, [DR(312)]),), 'CONTROL', 'E', 155, 2); office(212, 222, 22, 32, 3.4, '#A89A80', [WN(217)], [DR(215)], [WN(27)], [WN(27, 2.4)], (), None, 'E', 30, 3)
    for x, z in ((154, 36), (154, 43), (165, 44.6), (172, 44.8), (170, 35.6), (303, 148.6), (302, 155), (313.4, 147.6), (217, 26.4)): desk(x, z)
    for i in range(4): at(300 + i, 157.4); bx(301.4 + i * 1.5, .9, 158.2, 1.4, 1.8, .6, 'metal', rgb('#9AA096'), ch=.03); [bx(301.0 + i * 1.5 + (k % 4) * .26, 1.1 + k // 4 * .2, 157.88, .12, .09, .04, 'cloth', rgb(random.Random(i * 9 + k).choice(('#B23A2A', '#3F9A6E', '#C7A23A', '#26241F'))), ch=0) for k in range(12)]; stop(300.7 + i * 1.5, 302.1 + i * 1.5, 157.9, 158.6, 1.8)
def quarter():
    "where the fishermen live, on the way to the quay"
    ridge.D_ = camp.DOOR; H = ridge.house; D_, W_ = camp.DOOR, ridge.W_
    def hs(*a, **k):
        n, w, d = len(solid), len(camp.windows), len(LADDERS); H(*a, **k)
        for p, q, u, v in solid[n:]: stop(-q, -p, 24 - v, 24 - u, a[4] + .7)
        del solid[n:]
        for x, z, al, wd in camp.windows[w:]: stop(x - wd / 2, x + wd / 2, z - .23, z + .23, 1.0) if al == 'x' else stop(x - .23, x + .23, z - wd / 2, z + wd / 2, 1.0)
        for l in LADDERS[d:]: ix, iz = {0: (0, 1), 180: (0, -1), 90: (1, 0), 270: (-1, 0)}[l[6]]; steps(l[4] + ix * .4, l[5] + iz * .4, l[7], {0: 'S', 180: 'N', 90: 'W', 270: 'E'}[l[6]])
    hs(108, 118, 14, 23, 3.1, '#C9C2B2', [D_(113)], [W_(113)], [D_(20)], [W_(18.5)], (), 41, ('N', 116)); hs(122, 133, 12, 22, 3.3, '#A9B4B0', [W_(127)], [D_(126), W_(131)], [D_(17)], [W_(17)], ((128, 12, 128, 22, [D_(18.6)]),), 42, ('S', 130)); hs(107, 116, 30, 40, 3.0, '#BFA57E', [D_(111)], [D_(112.4)], [W_(35)], [W_(35)], (), 43); hs(121, 134, 29, 39, 3.5, '#C9C2B2', [W_(125), D_(130)], [D_(125), W_(131)], [W_(34)], [D_(34)], ((127.6, 29, 127.6, 39, [D_(35.6)]),), 44, ('E', 37)); hs(108, 119, 46, 55, 3.2, '#B09A88', [D_(113)], [W_(113)], [D_(52.4)], [W_(50)], (), 45, ('W', 53)); hs(124, 134, 46, 56, 3.0, '#A9B4B0', [D_(129)], [W_(129)], [W_(51)], [D_(51)], (), 46)
    r = random.Random(14)
    for x, z, yaw, c in ((104.6, 26, .1, '#3E6A78'), (104.4, 42, -.1, '#8A4A3A'), (140, 20, 1.2, '#C2B48E'), (103.8, 58, .05, '#4A6048')):      # boats pulled up
        at(x, z); t = np.linspace(-1, 1, 13); w = 1.0 * (1 - np.clip(t, 0, 1) ** 2.4) * (1 - .25 * np.clip(-t, 0, 1) ** 4) + .03; prof = [(-1, 1.0), (-.92, .55), (-.55, .2), (0, .08), (.55, .2), (.92, .55), (1, 1.0)]; R = rot(0, 0, yaw); P = np.array([[R @ np.array([a * w[i], t[i] * 2.7, y + .35 * max(0, t[i]) ** 2]) + g(x, z, .1) for a, y in prof] for i in range(13)]); grid(P, 'wood', np.array(rgb(c)) * (.8 + .4 * noise2(P[..., 0], P[..., 1], 3, 3)[..., None]), both=True); [bx(x + R[0, 1] * -q, .72, z - R[1, 1] * q, 1.7, .05, .26, 'wood', rgb('#8A7250'), -yaw, ch=0) for q in (-1.4, 0, 1.2)]; [bx(x, .1, z + q, 1.4, .2, .2, 'wood', rgb('#5A4630'), ch=0) for q in (-1.2, 1.2)]; stop(x - 1, x + 1, z - 2.6, z + 2.6, 1.0)
    for x0, z0, x1, z1 in ((118.6, 26, 121.4, 26), (116.4, 43.4, 124, 44), (135.4, 30, 141, 30)): at(x0, z0); [pipe([(x, z, 0), (x, z, 1.1), (x, z, 2.1)], .05, '#6E5638') for x, z in ((x0, z0), (x1, z1))]; u, v = np.meshgrid(np.linspace(0, 1, 15), np.linspace(0, 1, 7), indexing='ij'); P = np.stack([-(x0 + (x1 - x0) * u), 24 - (z0 + (z1 - z0) * u) - .12 * np.sin(u * 17) * v, 2.05 - v * 1.35 - .25 * np.sin(u * math.pi) + .04 * np.sin(u * 31)], 2); grid(P, 'cloth', np.array(rgb('#54706A')) * (.7 + .6 * noise2(u * 9, v * 9, 6, 3)[..., None]), both=True)      # nets drying
    for i in range(30): x, z = r.uniform(104, 146), r.uniform(8, 60); ridge.free(x, z, .7, -99) and (at(x, z), (crate(-x, 24 - z, r.random() * 3, col='#6A7A80'), drum(-x, 24 - z, r.choice(('#31566A', '#7E3A2E'))), camp.scrub(x, z, .5, i))[0:0], [lambda: crate(-x, 24 - z, 0), lambda: drum(-x, 24 - z, r.choice(('#31566A', '#7E3A2E'))), lambda: camp.scrub(x, z, .5, i)][i % 3]())
def southside():
    "the gate, the wall, a park full of trucks nobody will ever drive again"
    r = random.Random(6)
    for x in np.arange(100.5, 352, 2.9):
        if 192 < x < 208: continue
        at(x, 4); bx(x, 1.42, 4, 2.6, 2.8, .2, 'concrete', rgb('#A59C8A', r.uniform(.86, 1.05)), ch=.03); bx(x + 1.45, 1.5, 4, .28, 3.0, .32, 'concrete', rgb('#8E8674'), ch=.03)
    stop(99, 192, 3.8, 4.2, 2.9); stop(208, 352, 3.8, 4.2, 2.9); camp.coil(100, 4, 191, 4, 2.9); camp.coil(209, 4, 350, 4, 2.9)
    for x in (191.4, 208.6): at(x, 4); bx(x, 2.4, 4, 1.0, 4.8, 1.0, 'concrete', rgb('#B4A78E'), ch=.06); stop(x - .5, x + .5, 3.5, 4.5, 4.8)
    at(200, 4); bx(200, 5.2, 4, 18, .9, .5, 'metal', rgb('#3E6078'), ch=.04); words('PORT OF SELKA', 200, 5.2, 3.75, 'S', .62); words('PORT OF SELKA', 200, 5.2, 4.25, 'N', .62); stop(192, 208, -4.4, -3.4, 1.2); [barrier(-(193 + i * 2.05), 24 + 3.9, math.pi / 2, 50 + i) for i in range(8)]
    for x, z, a, l in ((196, 16, 1.57, 5), (205, 22, 1.4, 4.4), (195, 58, 1.57, 5), (184, 70, .1, 4), (222, 92, 1.5, 3.4)): at(x, z); bags(-x, 24 - z, a, l, 5, int(x))
    cols = ('#8A7A4A', '#6A3A30', '#4A5A66', '#7E8A82'); 
    for i, (x, z) in enumerate(((228, 36), (234, 34), (246, 38), (258, 34), (264, 36), (276, 40), (292, 36), (298, 34))): lorry(x, z, 0 if i % 3 else math.pi, cols[i % 4], None if i in (2, 5) else PAINT[i], False)
    for x, z in ((318, 30), (330, 44), (308, 62), (252, 62), (284, 66), (222, 52)): at(x, z); camp.wreck(x, z, r.random() * 6, r.choice(('#6A4A34', '#5A5248', '#4A3A30')), int(x)); 
    for i in range(7): tank_wagon(262 + i * 12.6, 91.5, i)
    for z in (90.8, 92.2): bx(300, .06, z, 96, .12, .08, 'metal', rgb('#5E5A50'), ch=0)
    for x in np.arange(253, 348, 1.4): at(x, 91.5); bx(x, .02, 91.5, .24, .1, 2.3, 'wood', rgb('#5A4A3A'), ch=0, small=True)
    for x, z in ((214, 60), (244, 22), (270, 58), (304, 56), (336, 60), (150, 60), (188, 40)): mast(x, z, 14)
    for i in range(60): x, z = r.uniform(140, 346), r.uniform(8, 82); ridge.free(x, z, 1.5, -99) and not isroad(x, z) and not any(a - 1 < x < b + 1 and c - 1 < z < d + 1 for a, b, c, d, e in STOPS) and [lambda: camp.scrub(x, z, r.uniform(.3, .8), i), lambda: camp.tyres(x, z, r.randint(2, 5)), lambda: drum(-x, 24 - z, r.choice(('#31566A', '#7E3A2E', '#A3813A'))), lambda: crate(-x, 24 - z, r.random() * 3)][i % 4]() if True else 0
def tank_wagon(x, z, i):
    at(x, z); c = ('#2A2C2C', '#3A3430', '#4A4A44')[i % 3]; lying(x, z, 2.35, 1.35, 10.6, 'x', 'metal', c, 20); bx(x, .95, z, 11.4, .3, 1.6, 'metal', rgb('#26241F')); pipe([(x, z, 3.6), (x, z, 3.85), (x, z, 4.1)], .42, c, 12, small=False); [bx(x + e, 3.72, z + .7, .05, .05, .9, 'metal', rgb('#6A675C'), ch=0) for e in (-1, 1)]; words('SELKA OIL', x, 2.5, z - 1.36, 'S', .6, '#C9BC94', dx=.02)
    for a in (-4.4, -2.9, 2.9, 4.4):
        for s in (-1, 1): t = np.array([g(x + a, z + s * .74 + q, .46) for q in (-.07, 0, .07)]); tube(t, .46, 'metal', rgb('#4A3A30'), 16, small=False, caps=True)
    stop(x - 5.7, x + 5.7, z - 1.2, z + 1.2, 3.6)

# ---------- the refinery ----------
VALVES = [(256.0, 184.0), (307.0, 206.0), (331.0, 168.0)]
def fence():
    r = random.Random(3); H = 2.7
    for z0, z1 in ((112, 172), (186, 296), (308, 346)):
        for z in np.arange(z0 + 1.45, z1, 2.9): at(245, z); bx(245.4, H / 2 + .02, z, .2, H, 2.6, 'concrete', rgb('#A59C8A', r.uniform(.86, 1.05)), ch=.03); bx(245.4, H / 2 + .1, z + 1.45, .32, H + .2, .28, 'concrete', rgb('#8E8674'), ch=.03)
        stop(245.2, 245.6, z0, z1, H); camp.coil(245.4, z0, 245.4, z1, H)
    for z in np.arange(8, 346, 5.8): at(350, z); bx(351, 2, z + 2.9, .3, 4, 5.76, 'concrete', rgb('#A59C8A', r.uniform(.86, 1.05)), ch=.04)
    stop(350.7, 351.4, 4, 346, 4)
    for x in np.arange(101, 351, 5.8): at(x, 346); bx(x + 2.9, 2, 346.4, 5.76, 4, .3, 'concrete', rgb('#A59C8A', r.uniform(.86, 1.05)), ch=.04)
    stop(99, 352, 346, 346.8, 4); at(245, 179); words('SELKA OIL   NO SMOKING', 245.2, 2.0, 160, 'W', .62, '#8A2E22'); words('NO SMOKING', 245.2, 2.0, 200, 'W', .7, '#8A2E22')
def tanks():
    for n, (x, z, r, H) in enumerate(((268, 268, 11, 11), (296, 268, 11, 12.4), (325, 269, 11.5, 11), (268, 304, 11, 12.4), (296, 304, 11, 11), (326, 304, 10, 9.6))):
        at(x, z); dead = n == 4; col = '#3A332C' if dead else ('#C6BFAE', '#B9B2A2', '#C9C2B2')[n % 3]; cyl(x, z, 0, H, r, 'metal', col, 40, not dead, seams=3, rust=.9 if dead else .35)
        if dead:      # it burned from the inside until the top fell in
            a = np.linspace(0, 2 * math.pi, 41); u = np.linspace(0, 1, 7); A, U = np.meshgrid(a, u, indexing='ij'); k = noise2(np.cos(A) * U * 3 + 5, np.sin(A) * U * 3 + 5, 77, 3); grid(np.stack([-x + np.cos(A) * U * r, 24 - z + np.sin(A) * U * r, H - (1 - U) ** .6 * 5.5 * (.5 + k)], 2), 'metal', np.array(rgb('#4A3626')) * (.6 + .8 * k[..., None]), both=True); disc(x, z, r, H - 3)
        else:
            disc(x, z, r, H); a = np.linspace(0, 2 * math.pi, 33); [tube(np.stack([-x + np.cos(a) * (r - .1), 24 - z + np.sin(a) * (r - .1), 0 * a + H + q], 1), .025, 'metal', rgb('#A08E50'), 5) for q in (.55, 1.05)]; [pipe([(x + math.cos(q) * (r - .1), z + math.sin(q) * (r - .1), H + e) for e in (0, .5, 1.05)], .024, '#A08E50', 5) for q in a[:-1:1]]; bx(x, H + .6, z, 1.4, .5, 1.4, 'metal', rgb('#8E8A7E')); words('T%d' % (n + 1), x, H * .62, z - r - .02, 'S', 2.2, '#4A5A66', dx=.12)
            # the stairs that go round it
            m = int(H / .24); th = np.linspace(.4, .4 + H / r * 1.25, m); [bx(x + math.cos(q) * (r + .5), .2 + i * H / m, z + math.sin(q) * (r + .5), .8, .05, .32, 'metal', rgb('#7A766A'), -q, ch=0, small=True) for i, q in enumerate(th)]; [tube(np.stack([-(x + np.cos(th) * (r + .92)), 24 - (z + np.sin(th) * (r + .92)), .2 + np.arange(m) * H / m + e], 1)[::3], .026, 'metal', rgb('#A08E50'), 5) for e in (.5, 1.0)]
            w = 'W' if n in (0, 3) else 'S' if n < 3 else 'N'; q = dict(W=(x - r, z), S=(x, z - r), N=(x, z + r))[w]; ladder(x - r, x + r, z - r, z + r, *q, w, H + .1); PERCH.append((x - r * .62, z - r * .55, H)); n % 2 or PERCH.append((x - r * .3, z + r * .7, H))
    for x0, x1, z0, z1 in ((254, 311, 254, 283), (254, 311, 290, 318), (312.4, 340, 254, 283), (312.4, 340, 290, 318)):      # low walls that would hold the oil, with steps over nothing: a gap in each side
        cx, cz = (x0 + x1) / 2, (z0 + z1) / 2; c = rgb('#9A917E')
        for z in (z0, z1): [(at((a + b) / 2, z), bx((a + b) / 2, .45, z, b - a, .9, .35, 'concrete', c, ch=.03), stop(a, b, z - .18, z + .18, .9)) for a, b in ((x0, cx - 2), (cx + 2, x1))]
        for x in (x0, x1): [(at(x, (a + b) / 2), bx(x, .45, (a + b) / 2, .35, .9, b - a, 'concrete', c, ch=.03), stop(x - .18, x + .18, a, b, .9)) for a, b in ((z0, cz - 2), (cz + 2, z1))]
    for z in (286.5,): [pipe([(x, z + e, .5) for x in np.linspace(250, 344, 9)], .16, c, 8, small=False) for e, c in ((-.6, '#8E8A7E'), (0, '#7E3A2E'), (.6, '#A3813A'))]; [(at(x, z), bx(x, .2, z, .3, .4, 1.8, 'concrete', rgb('#A8A08E'))) for x in np.arange(252, 344, 6)]; stop(250, 280, z - .8, z + .8, .7); stop(284, 309, z - .8, z + .8, .7); stop(315, 344, z - .8, z + .8, .7)
def column(x, z, r, H, col, floors, seed):
    at(x, z); cyl(x, z, 0, H, r, 'metal', col, 22, True, seams=int(H / 5)); cyl(x, z, 0, 1.3, r + .35, 'concrete', '#A59C8A', 18); disc(x, z, r + .3, H, 3); a = np.linspace(0, 2 * math.pi, 21)
    for i in range(floors):
        y = 5 + i * (H - 6) / max(1, floors - .5); q = np.stack([np.stack([-x + np.cos(a) * w, 24 - z + np.sin(a) * w, 0 * a + y], 1) for w in (r, r + 1.15)], 1); grid(q, 'metal', rgb('#6A675C'), np.broadcast_to([0, 0, 1.], q.shape), both=True); [tube(np.stack([-x + np.cos(a) * (r + 1.1), 24 - z + np.sin(a) * (r + 1.1), 0 * a + y + e], 1), .026, 'metal', rgb('#B79A3C'), 5) for e in (.5, 1.0)]; [pipe([(x + math.cos(t) * (r + 1.1), z + math.sin(t) * (r + 1.1), y + e) for e in (0, .5, 1)], .024, '#B79A3C', 4) for t in a[:-1:2]]
    t = seed * 1.7; c, s = math.cos(t), math.sin(t); [pipe([(x + c * (r + .35) + e * -s, z + s * (r + .35) + e * c, q) for q in (.5, H / 2, H - .4)], .03, '#6A675C', 5) for e in (-.25, .25)]; [pipe([(x + c * (r + .35) + e * -s, z + s * (r + .35) + e * c, q) for e in (-.25, 0, .25)], .014, '#6A675C', 4) for q in np.arange(.8, H - .5, .42)]
    t += 2.2; c, s = math.cos(t), math.sin(t); pipe([(x, z, H), (x, z, H + .9), (x + c * .8, z + s * .8, H + 1.25), (x + c * (r + .7), z + s * (r + .7), H + .7), (x + c * (r + .7), z + s * (r + .7), H / 2), (x + c * (r + .7), z + s * (r + .7), 6.2)], .26, '#A8A08E', 10, small=False)
def portals():
    "racks of pipes on legs: you walk under them"
    r = random.Random(17); K = '#6E5A46'; cols = ['#8E8A7E', '#A8A08E', '#7E3A2E', '#A3813A', '#6A6C66', '#9AA096', '#4A6048', '#B9B2A2']
    for x0, x1, z in ((250, 342, 176), (250, 342, 214)):
        for x in np.arange(x0, x1 + 1, 7.6):
            at(x, z)
            for s in (-1, 1): bx(x, 3.6, z + s * 2.6, .26, 7.2, .26, 'metal', rgb(K), ch=.02); stop(x - .2, x + .2, z + s * 2.6 - .2, z + s * 2.6 + .2, 7.2)
            [bx(x, y, z, .24, .28, 5.6, 'metal', rgb(K), ch=.02) for y in (4.9, 6.9)]
        for y in (4.9, 6.9):
            e = -2.2
            while e < 2.2: q = r.choice((.09, .13, .2, .27)); e += q; at(300, z); n = 9; X = np.linspace(x0 - 1, x1 + 1, n); c = r.choice(cols); [(at((a + b) / 2, z), pipe([(a, z + e, y + .16 + q), ((a + b) / 2, z + e, y + .16 + q), (b, z + e, y + .16 + q)], q, c, 8, small=False)) for a, b in zip(X, X[1:])]; e += q + .1
    for x in (293.5,):
        for z in np.arange(120, 246, 7.8):
            if 172 < z < 180 or 210 < z < 218: continue
            at(x, z); [(bx(x + s * 2.6, 3.0, z, .26, 6.0, .26, 'metal', rgb(K), ch=.02), stop(x + s * 2.6 - .2, x + s * 2.6 + .2, z - .2, z + .2, 6)) for s in (-1, 1)]; bx(x, 5.9, z, 5.6, .28, .24, 'metal', rgb(K), ch=.02)
        for e, q, c in ((-1.9, .27, '#A8A08E'), (-1.1, .18, '#7E3A2E'), (-.4, .27, '#8E8A7E'), (.5, .13, '#A3813A'), (1.2, .3, '#B9B2A2'), (2.0, .16, '#6A6C66')): Zs = np.linspace(118, 247, 13); [(at(x, (a + b) / 2), pipe([(x + e, a, 6.05 + q), (x + e, (a + b) / 2, 6.05 + q), (x + e, b, 6.05 + q)], q, c, 8, small=False)) for a, b in zip(Zs, Zs[1:])]
def works():
    r = random.Random(23); portals(); ridge.BUSY.clear()
    for i, (x, z, w, H, col, f) in enumerate(((256, 164, 1.7, 26, '#B9B2A2', 4), (264, 163, 2.5, 34, '#A8A08E', 5), (273, 165, 1.5, 21, '#C9C2B2', 3), (281, 163, 1.9, 29, '#9AA096', 4), (258, 202, 1.4, 18, '#C9C2B2', 3), (266, 202, 2.1, 27, '#B9B2A2', 4), (276, 203, 1.6, 23, '#A8A08E', 3), (328, 226, 2.2, 30, '#B9B2A2', 4), (337, 224, 1.5, 22, '#C9C2B2', 3))): column(x, z, w, H, col, f, i)
    # furnaces with their chimneys
    for x, z in ((318, 190), (334, 190)): at(x, z); bx(x, 6.2, z, 9, 9, 12, 'metal', rgb('#8E7A64'), ch=.12); [bx(x + a * 4, .9, z + b * 5.4, .6, 1.8, .6, 'concrete', rgb('#A59C8A')) for a in (-1, 1) for b in (-1, 0, 1)]; bx(x, 1.0, z, 8, 1.6, 11, 'metal', rgb('#3A332C'), ch=.05); [bx(x + s * 4.55, 6.2, z + q, .12, 9, .2, 'metal', rgb('#6E5A46'), ch=0) for s in (-1, 1) for q in (-5, -2.5, 0, 2.5, 5)]; bx(x, 12, z, 5, 2.8, 8, 'metal', rgb('#8E7A64'), ch=.5); cyl(x, z, 13, 34, 1.3, 'metal', '#9A8E7C', 18, False, seams=5); stop(x - 4.5, x + 4.5, z - 6, z + 6, 10.7)
    # rows of lying vessels, pumps, the round ones on legs
    for x, z in ((258, 190.5), (258, 194.6), (274, 190.5), (274, 194.6), (304, 180.6), (304, 184.6), (304, 191), (303, 224), (303, 228.5), (320, 206), (320, 209.6)):
        at(x, z); lying(x, z, 1.35, .72, 7.6, 'x', 'metal', r.choice(('#A8A08E', '#B9B2A2', '#9AA096')), 16); [bx(x + a, .4, z, .4, .8, 1.3, 'concrete', rgb('#A59C8A'), ch=.03) for a in (-2.4, 2.4)]; pipe([(x - 1, z, 2.0), (x - 1, z, 2.6), (x - 1, z + .8, 2.9)], .12, '#8E8A7E'); [tube(np.array([g(x + a - .06, z, 1.35), g(x + a, z, 1.35), g(x + a + .06, z, 1.35)]), .86, 'metal', rgb('#6A675C'), 16, small=False, caps=True) for a in (-2.9, 2.9)]; stop(x - 3.8, x + 3.8, z - .75, z + .75, 2.1)
    for x, z in ((266, 234), (281, 233)):
        at(x, z); u, v = np.meshgrid(np.linspace(0, 2 * math.pi, 29), np.linspace(-math.pi / 2, math.pi / 2, 15), indexing='ij'); N = np.stack([np.cos(u) * np.cos(v), np.sin(u) * np.cos(v), np.sin(v)], 2); k = noise2(u * 3, v * 3 + 7, int(x), 3); k[-1] = k[0]; grid(N * 5.8 + g(x, z, 8.2), 'metal', np.array(rgb('#CFC9BA')) * (.84 + .25 * k[..., None]), N); [(pipe([(x + math.cos(t) * 5.5, z + math.sin(t) * 5.5, e) for e in (0, 4, 8.6)], .3, '#B9B2A2', 10, small=False), stop(x + math.cos(t) * 5.5 - .35, x + math.cos(t) * 5.5 + .35, z + math.sin(t) * 5.5 - .35, z + math.sin(t) * 5.5 + .35, 8)) for t in np.linspace(.3, .3 + 2 * math.pi, 9)[:-1]]; words('GAS', x, 8.4, z - 5.8, 'S', 1.8, '#8A2E22', dx=.06); a = np.linspace(0, 2 * math.pi, 25); tube(np.stack([-x + np.cos(a) * 5.86, 24 - z + np.sin(a) * 5.86, 0 * a + 8.2], 1), .1, 'metal', rgb('#A8A08E'), 6)
    for x in (306, 318, 330):      # towers that cool the water
        z = 126; at(x, z); bx(x, 4.2, z, 11, 6.8, 11, 'wood', rgb('#8E8068'), ch=.08); [bx(x, 1.0 + q * .0, z + s * 5.55, 10.6, .12, .1, 'metal', rgb('#5E5A4E')) for s in (-1, 1) for q in (0,)]; [bx(x + s * 5.54, 2.2 + q * .7, z, .1, .3, 10.4, 'wood', rgb('#6E6250'), ch=0) for s in (-1, 1) for q in range(7)]; [bx(x, 2.2 + q * .7, z + s * 5.54, 10.4, .3, .1, 'wood', rgb('#6E6250'), ch=0) for s in (-1, 1) for q in range(7)]; cyl(x, z, 7.6, 9.8, 3.6, 'metal', '#A8A08E', 26, False); bx(x, 9.0, z, 6.4, .1, .5, 'metal', rgb('#4A483F'), .4); bx(x, 9.0, z, .5, .1, 6.4, 'metal', rgb('#4A483F'), .4); bx(x, .4, z, 11.6, .8, 11.6, 'concrete', rgb('#9A917E'), ch=.05); stop(x - 5.8, x + 5.8, z - 5.8, z + 5.8, 7.6)
    ladder(300.2, 311.8, 120.2, 131.8, 300.2, 124, 'W', 7.7); PERCH.extend([(301.4, 121.6, 7.6), (301.4, 130.4, 7.6), (334, 131, 7.6)])
    # compressors under an open roof
    at(312, 238); [(bx(x, 2.6, z, .3, 5.2, .3, 'metal', rgb('#5E5A4E')), stop(x - .2, x + .2, z - .2, z + .2, 5)) for x in (303, 312, 321) for z in (233, 243)]; [(at(x, 238), bx(x, 5.4, 238, 4.7, .14, 12, 'metal', rgb('#8E8878', .9 + .05 * (i % 3)), ch=0)) for i, x in enumerate((304.4, 309.2, 314, 318.8))]; [(at(x, 238), bx(x, .9, 238, 2.0, 1.4, 4.6, 'cloth', rgb('#4A6048'), ch=.14), lying(x, 238, 1.9, .5, 3.4, 'z', 'metal', '#8E8A7E', 14), stop(x - 1.1, x + 1.1, 235.6, 240.4, 2.2)) for x in (307, 313, 318.6)]
    # the flare: what they can't sell goes up there and burns
    x, z = 343, 236; at(x, z); [pipe([(x + a * 1.5, z + b * 1.5, 0), (x + a * .9, z + b * .9, 21), (x + a * .45, z + b * .45, 42)], .12, '#8A4A3A', 7, small=False) for a in (-1, 1) for b in (-1, 1)]; [pipe([(x + a * (1.5 - y * .025), z + b * (1.5 - y * .025), y), (x, z + b * (1.5 - y * .025), y + 1.7), (x - a * (1.5 - (y + 3.5) * .025), z + b * (1.5 - (y + 3.5) * .025), y + 3.5)], .05, '#C9C2B2' if int(y / 7) % 2 else '#8A4A3A', 5) for y in np.arange(.3, 38, 3.5) for a in (-1, 1) for b in (-1, 1)]; pipe([(x, z, 0), (x, z, 22), (x, z, 44)], .34, '#6A675C', 12, small=False); pipe([(x, z, 44), (x, z, 44.8), (x, z, 45.4)], .6, '#3A332C', 12, small=False); stop(x - 1.7, x + 1.7, z - 1.7, z + 1.7, 8)
    for n, (x, z) in enumerate(VALVES):      # the three wheels that shut it all off
        at(x, z); bx(x, .15, z, 2.6, .3, 1.6, 'concrete', rgb('#A59C8A'), ch=.04); pipe([(x - 1.6, z, .1), (x - 1.6, z, .9), (x, z, .9), (x + 1.6, z, .9), (x + 1.6, z, .1)], .24, '#A3813A', 12, small=False); [tube(np.array([g(x + e - .05, z, .9), g(x + e, z, .9), g(x + e + .05, z, .9)]), .4, 'metal', rgb('#6A675C'), 16, small=False, caps=True) for e in (-.45, .45)]; bx(x, 1.2, z, .4, .5, .4, 'metal', rgb('#8A2E22'), ch=.05); stop(x - 1.4, x + 1.4, z - .4, z + .4, 1.2); pipe([(x, z, 1.4), (x, z, 1.55), (x, z, 1.7)], .05, '#6A675C')
        bx(x + 1.9, 1.3, z + .6, .06, 2.6, .06, 'metal', rgb('#6A675C')); bx(x + 1.9, 2.3, z + .55, .8, .6, .04, 'metal', rgb('#8A2E22')); words(str(n + 1), x + 1.9, 2.3, z + .53, 'S', .42)
    q = random.Random(9)
    for i in range(90):
        x, z = q.uniform(249, 346), q.uniform(113, 344)
        if any(a - 1.2 < x < b + 1.2 and c - 1.2 < z < d + 1.2 for a, b, c, d, e in STOPS) or isroad(x, z): continue
        at(x, z); [lambda: camp.scrub(x, z, q.uniform(.3, .7), i), lambda: drum(-x, 24 - z, q.choice(('#31566A', '#7E3A2E', '#A3813A'))), lambda: crate(-x, 24 - z, q.random() * 3), lambda: camp.tyres(x, z, q.randint(1, 4)), lambda: camp.rock(x, z, q.uniform(.2, .6), i)][i % 5]()
    for x, z, a, l in ((250, 180, 0, 4), (287, 200, 0, 3.4), (300, 168, 1.57, 4), (336, 206, 1.57, 4), (292, 252, 1.57, 5), (252, 300, 0, 4)): at(x, z); bags(-x, 24 - z, a, l, 5, int(x + z))
    for x, z in ((250, 150), (286, 186), (345, 200), (300, 246), (345, 286), (250, 326)): mast(x, z, 15)

def mole():
    "out into the sea, with a light at the end of it"
    r = random.Random(44); x0, x1, z0, z1 = 24, EDGE, 306, 317
    for i, x in enumerate(np.arange(x0, x1, 5.0)):
        at(max(1, x + 2.5), 311); bx(x + 2.5, -1.5, 311.5, 4.98, 2.98, z1 - z0, 'concrete', rgb('#A0988A', r.uniform(.88, 1.04)), ch=.05); bx(x + 2.5, .5, z1 - .4, 4.98, 1.0, .8, 'concrete', rgb('#A8A08E', r.uniform(.9, 1.04)), ch=.06)
    stop(x0, x1, z1 - .8, z1, 1.0); rail([(x0 + .3, z0 + .3), (x1, z0 + .3)], 1.05, '#A08E50'); stop(x0, x1, z0, z0 + .5, 1.05); rail([(x0 + .3, z0 + .3), (x0 + .3, z1 - .8)], 1.05, '#A08E50'); stop(x0, x0 + .5, z0, z1, 1.05)
    for i in range(210): x, z = r.uniform(x0 - 4, x1 - 1), z1 + abs(r.gauss(0, 2.6)) + .4; at(max(1, x), z); e = r.uniform(.7, 1.6); k = np.random.default_rng(i); p = k.normal(0, 1, (12, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; hull(p * e * np.array([1.2, 1, .8]) + g(x, z, .3 - (z - z1) * .5), 'concrete', rgb('#8A8272', k.uniform(.75, 1.05)), small=False)
    x, z = 30, 311.5; at(x, z); cyl(x, z, 0, 9, 2.2, 'concrete', '#CFC9BA', 24, False); cyl(x, z, 9, 9.3, 3.0, 'concrete', '#A8A08E', 24); cyl(x, z, 9.3, 11.2, 1.3, 'metal', '#26302E', 14, False); cyl(x, z, 11.2, 11.5, 1.7, 'metal', '#8A2E22', 16); tube(np.array([g(x, z, 11.5), g(x, z, 12.1), g(x, z, 12.7)]), [1.5, .8, .06], 'metal', rgb('#8A2E22'), 16, small=False); cyl(x, z, 3.4, 5.8, 2.23, 'metal', '#8A2E22', 24, False); disc(x, z, 2.2, 9.2)
    for a, b, c in ((46, 308.4, 0), (47.2, 308.6, .3), (46.5, 308.5, 0), (72, 314.6, .2), (73.2, 314.4, 0)): at(a, b); crate(-a, 24 - b, c); stop(a - .5, a + .5, b - .4, b + .4, .6)
    for x_, a in ((60, 0), (84, .05)): bags(-x_, 24 - 311, 0 + a, 4, 5, int(x_)); at(x_, 311)
    PERCH.append((52, 315.4, 0.05)) if False else None

SPOTS = dict(south=(200, 12, 0), gate=(200, 26, 0), customs=(164, 28, 0), yard=(181, 150, 0), yardin=(236, 100, 0), quay=(114, 100, 0), quay2=(114, 205, 0), ship=(97.4, 150, 90), hold=(91, 153, 0), bridge=(92, 104, 0), sheda=(157, 248, 0), shedb=(206, 248, 0), refgate=(248, 179, 90), valve0=(*VALVES[0], 0), valve1=(*VALVES[1], 0), valve2=(*VALVES[2], 0), control=(310, 148, 0), tanks=(282, 286, 0), flare=(343, 236, 0), mole=(92, 311, 270), light=(40, 311, 270), north=(236, 338, 180), fishers=(120, 26, 0), park=(280, 52, 0), missile=(146.8, 292, 0))
def north():
    "behind the sheds: what the Halcyon brought, and trucks waiting for it"
    r = random.Random(71)
    for x, z, y, a, c in ((112, 262, 0, 'z', '#2A2E30'), (112, 270, 0, 'z', '#2A2E30'), (112, 270, 2.62, 'z', '#2A2E30'), (118, 296, 0, 'x', '#2A2E30'), (126, 332, 0, 'x', '#44684C'), (178, 332, 0, 'x', '#7E3A2E'), (184.4, 332, 0, 'x', '#A3813A'), (184.4, 332, 2.62, 'x', '#6E6A64')): tin(x, z, y + .02, a, c, int(x + z + y), brand='CORVUS' if c == '#2A2E30' else None); y > 0 and stop(x - (3 if a == 'x' else 1.2), x + (3 if a == 'x' else 1.2), z - (3 if a == 'z' else 1.2), z + (3 if a == 'z' else 1.2), 5.2)
    lorry(146, 306, math.pi / 2 * 0, '#3A3E40', None); lorry(200, 312, math.pi, '#3A3E40', '#2A2E30'); lorry(212, 310, 0, '#3A3E40', None)
    for x, z in ((131, 236), (131, 300), (182, 300), (225.6, 296), (131, 340), (222, 340)): mast(x, z, 15)
    for x, z, a, l in ((106, 236, 1.57, 4), (120, 286, 1.57, 5), (170, 296, 1.5, 4), (232, 262, 1.57, 4), (112, 330, 1.57, 5)): at(x, z); bags(-x, 24 - z, a, l, 5, int(x + z))
    for i in range(46):
        x, z = r.uniform(103, 226), r.uniform(288, 343) if i % 3 else r.uniform(86, 300)
        if any(a - 1.2 < x < b + 1.2 and c - 1.2 < z < d + 1.2 for a, b, c, d, e in STOPS) or 226 < x or 134 < x < 226 and z < 288: continue
        at(x, z); [lambda: drum(-x, 24 - z, r.choice(('#31566A', '#7E3A2E'))), lambda: crate(-x, 24 - z, r.random() * 3), lambda: camp.tyres(x, z, r.randint(2, 5)), lambda: pallet(x, z, r.randint(2, 7))][i % 4]()
def pallet(x, z, n): [bx(x, .08 + i * .15, z, 1.2, .13, 1.0, 'wood', rgb('#8A7250', random.Random(i).uniform(.8, 1.1)), .05 * ((i * 7) % 5 - 2), ch=.01) for i in range(n)]; stop(x - .6, x + .6, z - .5, z + .5, n * .15)

def build():
    parts.clear(); solid.clear(); STOPS.clear(); LADDERS.clear(); PERCH.clear(); camp.windows.clear(); STACK.clear(); ridge.BUSY.clear(); geo.off = (0., 0.)
    for f in (land, quarter, southside, yard, cranes, ship, sheds, offices, fence, tanks, works, mole, north, beyond): n = sum(len(a[0]) for v in parts.values() for a in v); f(); print(f.__name__, sum(len(a[0]) for v in parts.values() for a in v) - n)
    return parts, []

ROADW = [(201.5, -30), (201.5, 13), (199.8, 23), (200.2, 56), (202, 66), (208, 73), (218, 75.5), (226, 77.5), (232, 81.5), (235, 87), (236, 94), (236, 150), (236, 206), (235, 214), (231, 220), (224, 223), (176, 223), (128, 223), (122, 225), (118.5, 230), (117, 238), (117, 274), (115, 280), (111.8, 286), (111.5, 292), (111.5, 298), (114, 306), (118, 316), (118.5, 324), (118.5, 344)]      # two meters and more from everything that stands there
def write(folder):
    import roofs; roofs.C = .25; full = np.full((1440, 1440), 0.); out = list(STOPS)
    if solid:
        T = np.concatenate([q[0] for (m, b, k), v in parts.items() if b < 64 and k != 'small' and m not in ('dirt', 'road') for q in v]); T = np.stack([-T[..., 0], T[..., 2], 24 - T[..., 1]], 2); roofs.above(T[T[:, :, 1].max(1) < 3.2], full, 0, 0)
    for x0, x1, y0, y1 in solid: r = (-x1, -x0, 24 - y1, 24 - y0); c = full[max(0, int(r[2] * 4)):int(r[3] * 4) + 1, max(0, int(r[0] * 4)):int(r[1] * 4) + 1]; out.append((*r, max(.4, float(np.percentile(c, 70))) if c.size else 1.5))
    lines = ['S %.2f %.2f %.2f %.2f %.2f' % q for q in out if q[1] - q[0] > .02 and q[3] - q[2] > .02] + ['T %.2f %.2f %.2f %.2f %.2f %.2f %d %.2f' % q for q in LADDERS]
    # high places men fire down from: everything listed, and the tops of the stacks that look out on a lane
    r = random.Random(2); tops = [(x + (-.5 if k == 0 else .5), z + r.uniform(-1.6, 1.6), h * 2.62) for (i, j, k), (x, z, h) in STACK.items() if 2 <= h <= 3 and (i in (0, 7) or j % 6 in (0, 5))]; r.shuffle(tops); P = list(PERCH)
    for t in tops:
        if len(P) >= 64: break
        if all(math.hypot(t[0] - q[0], t[1] - q[1]) > 11 for q in P): P.append(t)
    lines += ['N %.2f %.2f %.2f' % (x, y, z) for x, z, y in P] + ['B %s %.2f %.2f %d' % (n, *v) for n, v in SPOTS.items()] + ['R %.1f %.1f %.1f %.1f' % (a, c, max(0, b), d) for (a, b), (c, d) in ROADS] + ['R 101 134 62 344', 'L 134 226 126 133', 'L 134 226 170 177'] + ['L %d %d 88 214' % (143 + 11 * i, 148 + 11 * i) for i in range(7)]
    lines += ['P 146 226 10 62 The gate', 'P 104 136 10 58 The fishermen', 'P 136 220 88 212 The yard', 'P 101 130 90 210 The quay', 'P 136 224 236 290 The sheds', 'P 250 342 140 240 The refinery', 'P 252 342 252 322 The tanks', 'P 26 98 306 317 The mole']
    lines += ['W %.2f %.2f 0 0' % v for v in ROADW]; open(folder + '/city.txt', 'w').write('\n'.join(lines) + '\n')
    a = np.arange(SIZE + 1.); X, Z = np.meshgrid(a, a); land_ = ((X >= EDGE) & (Z >= 4) & (Z <= 346) & (X <= 351)) | ((X >= 24) & (X <= 100) & (Z >= 306) & (Z <= 317)) | ((X > 191) & (X < 209) & (Z >= 0) & (Z < 6)); zero = np.zeros((SIZE + 1) ** 2, 'u1').tobytes(); open(folder + '/low.bytes', 'wb').write(zero + land_.astype('u1').tobytes() + zero); print(len(lines), 'lines', len(P), 'high places', len(LADDERS), 'ladders', len(STOPS), len(solid))
if __name__ == '__main__':
    P, _ = build(); by = {}
    for (m, b, s), v in P.items(): k = m + ' ' + s; by[k] = by.get(k, 0) + sum(len(a[0]) for a in v)
    print(by, sum(by.values())); import os; os.makedirs('/tmp/qk', exist_ok=True); write('/tmp/qk')
