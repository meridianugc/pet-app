"""The salt road through the hills of Varos: 168 metres of canyon that joins on to itself, so a convoy can drive it for as long
as somebody is talking. Its light is worked out by ../karsa/bake.py with the low moon where Karsa's sun stands:
    cd ../karsa && PYTHONPATH=../mine python3 bake.py <out> <tiles> road

Written in the game's own metres: x to the right, z the way the convoy drives, y up. g() turns that to Blender's space."""
import math, random, numpy as np
import geo
from geo import put, cbox, hull, tube, noise2, rgb, tyre, wire, parts, solid

L, MX = 168.0, 0.0; PERIOD = np.array([0, L, 0.]); SIZE = 1024
geo.MATS += [m for m in ('salt', 'saltfloor') if m not in geo.MATS]; geo.TILE.update(salt=8.4, saltfloor=6.0, road=7.0, dirt=6.0)
AIM = dict(salt=.30, saltfloor=.34, road=.16, dirt=.20, cloth=.11)
FRONT = lambda name, axis, c: 6
def g(x, z, y=0.): return np.stack(np.broadcast_arrays(MX - np.asarray(x, float), 24. - np.asarray(z, float), np.asarray(y, float)), -1)

def grid(P, mat, col, to=(0, 0, 1), both=False, small=False):
    "a sheet that shows its face to that side: the game doesn't draw backs"
    P = np.asarray(P, float); N = np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1)).sum((0, 1))
    if N @ np.asarray(to, float) < 0: P = P[:, ::-1]; col = col[:, ::-1] if np.ndim(col) == 3 else col
    geo.grid(P, mat, col, both=both, small=small)

def way(z):
    "the middle of the road: how far to the side, and how high"
    q = np.mod(np.asarray(z, float), L); a = q * 2 * math.pi / L; flat = np.clip((np.abs(q - 118) - 26) / 22, 0, 1); flat = flat * flat * (3 - 2 * flat)      # level where the convoy is stopped: people walk there
    return 6.5 * np.sin(a) + 1.9 * np.sin(2 * a + .8) - 1.9 * math.sin(.8), flat * (.8 * np.sin(a + 1) + .35 * np.sin(3 * a) - .8 * math.sin(1))
def join(f, z):
    "noise that comes round to where it began"
    z = np.mod(np.asarray(z, float), L); k = np.clip((z - (L - 26)) / 26, 0, 1); k = k * k * (3 - 2 * k); return f(z) * (1 - k) + f(z - L) * k
def n2(z, v, sz, sv, seed, oct=3): v = np.asarray(v, float); return join(lambda q: noise2(q * sz + 91, v * sv + 57 + 0 * q, seed, oct), z)

HALF = 3.5
def foot(z, s): return 7.0 + 6.5 * n2(z, s * 9, .035, 1, 41, 3) + 2.2 * n2(z, s * 5, .16, 1, 42, 2) - 3.0       # where the rock starts, from the middle of the road
def height(z, s): return 17 + 15 * n2(z, s * 7, .030, 1, 43, 3) + 3 * n2(z, s * 3, .13, 1, 44, 2)

def ground():
    geo.mapped = True; zs = np.linspace(0, L, 211); cx, cy = way(zs); r = np.random.default_rng(4)
    u = np.concatenate([np.linspace(-HALF, HALF, 15)]); Z, U = np.meshgrid(zs, u, indexing='ij'); n = n2(Z, U, .55, .55, 7, 4); m = n2(Z, U, .15, .22, 5, 3)
    rut = np.exp(-((np.abs(U) - .98) / .30) ** 2); Y = cy[:, None] + (n - .5) * .05 - .045 * rut + .05 * (1 - (U / HALF) ** 2); edge = np.clip((np.abs(U) - 2.7) / .8, 0, 1); Y -= edge * .05
    c = np.array(rgb('#8B8070')) * (.82 + .36 * n[..., None]) * (1 - .22 * rut[..., None]); c = c * (1 - edge[..., None] * .6) + np.array(rgb('#A08A68')) * edge[..., None] * .6; grid(g(cx[:, None] + U, Z, Y), 'road', c)
    geo.mapped = False
    # the shoulder and the fallen stuff at the foot of the rock
    for s in (-1, 1):
        t = np.linspace(0, 1, 12); f = foot(zs, s)[:, None] + 4.6; Z, T = np.meshgrid(zs, t, indexing='ij'); D = HALF - .25 + (f - HALF + .25) * T; n = n2(Z, D * s, .5, .5, 11, 4); m = n2(Z, D * s, .12, .15, 12, 3)
        Y = cy[:, None] - .06 + (n - .45) * .28 * np.minimum(1, T * 3) + T ** 2.4 * (2.4 + 2.2 * m); w = np.clip((m - .55) * 5, 0, 1)[..., None]
        c = np.array(rgb('#9A8468')) * (.72 + .5 * n[..., None]); c = c * (1 - w) + np.array(rgb('#D8CDBE')) * w * (.8 + .3 * n[..., None]); grid(g(cx[:, None] + D * s, Z, Y), 'dirt', c)

ROCK = [('#8C5F47', 0), ('#A87A58', .22), ('#CDB69A', .30), ('#96664C', .38), ('#7A4B3A', .55), ('#D9CDBC', .62), ('#A4714F', .70), ('#8A5A45', .86), ('#B58D69', 1.0)]
def strata(h): k = np.mod(h / 11.5, 1); return np.stack([np.interp(k, [q for _, q in ROCK], [rgb(c)[i] for c, _ in ROCK]) for i in range(3)], -1)

def cliffs():
    zs = np.linspace(0, L, 225); cx, cy = way(zs)
    for s in (-1, 1):
        H = height(zs, s); t = np.r_[np.linspace(0, .16, 6)[:-1], np.linspace(.16, 1, 27)]; Z, T = np.meshgrid(zs, t, indexing='ij'); h = T * H[:, None]
        lift = 1.6 * (n2(Z, 0 * Z + s, .03, 1, 51, 2) - .5) * 2; b = h + lift + .5 * (n2(Z, h, .2, .2, 52, 2) - .5)
        # hard beds stand out, soft ones are eaten back: a step every few metres, and deep grooves where water comes down
        bed = np.interp(np.mod(b / 5.4, 1), [0, .12, .30, .42, .60, .72, 1], [.0, 1, 1.05, .1, -.25, .1, 0]) * (.55 + .8 * n2(Z, np.floor(b / 5.4) * 3.1, .09, 1, 53, 2)); groove = np.clip(n2(Z, h * .05, .22, .4, 54, 3) - .56, 0, 1) * 7.5
        out = foot(zs, s)[:, None] + h * .20 + 1.5 * np.floor(b / 5.4) * .55 - bed * .95 + groove * np.minimum(1, h / 3) - 1.7 * (n2(Z, h, .10, .12, 55, 3) - .5) + .55 * (n2(Z, h, .75, .75, 56, 2) - .5)
        x = cx[:, None] + s * np.maximum(out, 3.9); Y = cy[:, None] - .9 + h
        n = n2(Z, h, .45, .8, 57, 3)[..., None]; c = strata(b) * (.70 + .55 * n) * (1 - .30 * np.clip(groove, 0, 1.4))[..., None]; dust = np.exp(-h / 1.5)[..., None] * .75; c = c * (1 - dust) + np.array(rgb('#A08C70')) * dust; grid(g(x, Z, Y), 'salt', c, (s, 0, 0))
        # over the edge, going back into the dark
        q = np.array([0, 1.8, 5, 12, 26]); top = cy + H - .9; Z2, Q = np.meshgrid(zs, q, indexing='ij'); Y2 = top[:, None] + .5 * np.minimum(Q, 3) * .4 + Q * .22 + 2.5 * (n2(Z2, Q, .06, .1, 58, 3) - .5) * np.minimum(1, Q / 5); grid(g(x[:, -1:] + s * Q, Z2, Y2), 'dirt', np.array(rgb('#8F7558')) * (.7 + .5 * n2(Z2, Q, .2, .2, 59, 3))[..., None])

def stone(p, size, r, col, mat='salt', flat=.7):
    k = np.random.default_rng(r.randrange(1 << 30)); q = k.normal(0, 1, (13, 3)); q /= np.linalg.norm(q, axis=1)[:, None]; hull(p + q * np.array([size, size * r.uniform(.7, 1.3), size * flat]) * k.uniform(.8, 1.1, (13, 1)), mat, np.array(col) * r.uniform(.75, 1.15), small=size < .7)

def loose():
    r = random.Random(8); at = lambda z, d, y=0.: g(way(z)[0] + d, z, way(z)[1] + y)
    for s in (-1, 1):      # what has come off the rock: a few as big as a car, many you'd trip on
        for _ in range(15): z = r.uniform(3, L - 3); f = float(foot(z, s)); w = r.uniform(.5, 1.35); stone(at(z, s * max(f - r.uniform(-.8, .9), HALF + w * 1.1), w * .28), w, r, strata(np.array(r.uniform(0, 11))))
        for _ in range(120): z = r.uniform(1, L - 1); f = float(foot(z, s)); w = abs(r.gauss(.12, .12)) + .06; d = f + .6 - abs(r.gauss(0, 1.5)); stone(at(z, s * max(d, HALF - .1), w * .3 + max(0, (d / f - .55)) * 1.2), w, r, rgb(r.choice(['#A57C5C', '#C9B69E', '#8A5D48', '#B79A7C'])))
        # white-washed stones along the edge, every few steps, some gone
        for z in np.arange(2, L - 1, 4.2):
            if r.random() < .8: stone(at(z + r.gauss(0, .15), s * (HALF - .02 + r.gauss(0, .06)), .07), r.uniform(.15, .21), r, rgb('#D9D5CB'), 'concrete', .8)
        # thorn bushes: dry, waist high at most
        for _ in range(26):
            z = r.uniform(2, L - 2); f = float(foot(z, s)); d = r.uniform(HALF + .35, max(HALF + .5, f - .1)); b = at(z, s * d, .06 + max(0, d / f - .55) * 1.2); k = r.uniform(.28, .75)
            for i in range(11): a = r.uniform(0, 6.28); e = np.array([math.cos(a) * r.uniform(.3, .9), math.sin(a) * r.uniform(.3, .9), r.uniform(.35, 1)]) * k; m = e * .5 + np.array([r.gauss(0, .07), r.gauss(0, .07), .08]) * k; tube([b, b + m, b + e], [.012, .008, .003], 'wood', rgb('#7D6A4C', r.uniform(.7, 1.1)), 3); q = b + m; e2 = np.array([r.gauss(0, .3), r.gauss(0, .3), r.uniform(.1, .5)]) * k; tube([q, q + e2], [.007, .002], 'wood', rgb('#8A7752'), 3)
    # the old power line to the mine: leaning poles, one wire down
    P = []; r = random.Random(3)
    for i in range(7):
        z = 9 + i * 24.0; s = 1; f = float(foot(z, s)); d = max(HALF + 1.0, min(f - .7, 5.4)); b = at(z, s * d, -.2); lean = np.array([r.gauss(0, .25), r.gauss(0, .25), 7.2]); e = b + lean; tube([b, b + lean * .25, b + lean * .5, b + lean * .75, e], [.13, .125, .115, .10, .09], 'cloth', rgb('#54463A'), 9); c = b + lean * .93; dx = way(z + 1)[0] - way(z - 1)[0]; ax = np.array([1, -dx * -.5, 0]); ax /= np.linalg.norm(ax)
        cbox(c, (1.7, .10, .12), 'wood', rgb('#54432F'), (0, r.gauss(0, .05), math.atan2(ax[1], ax[0])), ch=.01); W = []
        for q in (-.72, 0, .72): p = c + ax * q + np.array([0, 0, .06]); tube([p, p + [0, 0, .07], p + [0, 0, .16]], [.016, .045, .028], 'concrete', rgb('#8FA3A0'), 7); W.append(p + [0, 0, .15])
        tube([b + lean * .8, c + ax * .5], .018, 'metal', rgb('#4A423A'), 5); P.append(W)
    for i in range(7):
        a, b = P[i], P[(i + 1) % 7]; b = [q - (PERIOD if i == 6 else 0) for q in b]
        for k in range(3):
            if (i, k) == (3, 2): e = at(9 + 3 * 24 + 7, 4.9, .05); tube([a[k], a[k] * .6 + e * .4 - [0, 0, 2.2], e], .012, 'metal', rgb('#2A2622'), 4); continue
            t = np.linspace(0, 1, 11)[:, None]; tube(a[k] * (1 - t) + b[k] * t - np.array([0, 0, 1.0]) * (4 * t * (1 - t)) * (.8 + .15 * k), .011, 'metal', rgb('#2A2622'), 4)
    # a rail on the bends, bent where somebody didn't make it; reflector posts; what trucks lose
    for z0, z1, s in ((26, 50, -1), (112, 132, 1)):
        zs = np.arange(z0, z1 + .1, 2.0); hit = z0 + (z1 - z0) * .62
        for z in zs: b = at(z, s * (HALF + .28)); cbox(b + [0, 0, .33], (.09, .12, .8), 'metal', rgb('#6E655A'), (r.gauss(0, .05), r.gauss(0, .05), 0), ch=.008)
        Z = np.linspace(z0, z1, 40); D = HALF + .20 + .55 * np.exp(-((Z - hit) / 1.6) ** 2); base = np.stack([at(z, s * d, .52) for z, d in zip(Z, D)]); R = np.array([[0, -.15], [.035, -.11], [.035, -.05], [0, 0], [.035, .05], [.035, .11], [0, .15]]); grid(base[:, None] + np.stack([s * R[:, 0], 0 * R[:, 0], R[:, 1]], 1)[None], 'metal', rgb('#8D8478'), both=True)
    for z, d in ((62, 4.4), (63.1, 4.7), (141, -4.5)): p = at(z, d, -.05); tube([p + [0, 0, q] for q in (0, .28, .30, .32, .57, .59, .61, .88)], [.285, .285, .30, .285, .285, .30, .285, .285], 'metal', rgb(r.choice(['#7A3B22', '#4A5B52', '#8A6A3A'])), 16, caps=True)
    for z, d in ((88, -4.5), (88.8, -4.9), (20, 4.6)): tyre(*at(z, d, .12))
    # a grave of stones with a stick and a rag, the kind this road has
    c = at(100, -5.0, .1)
    for i in range(26): a = r.uniform(0, 6.28); q = abs(r.gauss(0, .34)); stone(c + [math.cos(a) * q * .7, math.sin(a) * q * 1.5, max(0, .30 - q * .5)], r.uniform(.09, .19), r, rgb('#B7A68E'), 'concrete')
    tube([c, c + [.05, .02, 1.5]], .022, 'wood', rgb('#6E5A40'), 6); U = np.linspace(0, 1, 7); V = np.linspace(0, 1, 4); grid(np.array([[c + [.05 + u * .5, .02 + .08 * math.sin(u * 7 + v), 1.45 - v * .28 - u * .16] for v in V] for u in U]), 'cloth', rgb('#8E2F2A'), both=True, small=True)

def build(): ground(); cliffs(); loose(); return parts, solid

def edges():
    "how far you can walk to each side, metre by metre, where the convoy is stopped: up to where the fallen stuff gets steep"
    out = []
    for z in range(90, 148):
        q = np.linspace(z - .5, z + .5, 5); cx = float(way(z)[0]); out += [f"left {cx - min(6.6, float(foot(q, -1).min()) - 1.9):.2f} {z} 0", f"right {cx + min(6.6, float(foot(q, 1).min()) - 1.9):.2f} {z} 0"]
    return '\n'.join(out) + '\n'

if __name__ == '__main__' and 'edges' in __import__('sys').argv: print(edges(), end='')      # from ../karsa: PYTHONPATH=.:../mine python3 ../mine/road.py edges > spots.txt
elif __name__ == '__main__':
    P, S = build()
    for k, v in P.items():
        if k[0] in ('road', 'dirt'): F = np.concatenate([np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]) for t, *_ in v]); assert (F[:, 2] > 0).mean() > .97, (k, 'faces down')
    print('triangles', sum(len(a[0]) for v in P.values() for a in v), {k: sum(len(a[0]) for v in [P[q] for q in P if q[0] == k] for a in v) for k in {q[0] for q in P}})
