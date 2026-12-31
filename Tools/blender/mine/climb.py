"""The way up out of the mine: levels eight to one, one climbing road from the cage that got stuck to the last gate.

Everything is laid out as if the floor were flat, and at the very end each point is lifted by how high the road is there
(rise()), so a hall is level and the tunnels between them climb. Tools and shapes come from geo.py; bake.py lights it."""
import math, random, numpy as np
import geo as G
from geo import (put, rgb, rot, hull, cbox, tube, grid, wire, beam, block, turned, lamp, frame, bulb, lampline, flood, rails, cart, stone, heap, scrap, pile, drum, bottle, bunk, table, bench, tin, shelf, plate, number, duct, bucket, helmet, pick, shovel, icicles, noise2, noise3, strata, tank, dome, MATS, TILE, RUST, STEEL, DARK, YELLOW, OLIVE)
K = G.K; W, D = 116, 120; G.W, G.D = W, D; lamps, spots, parts, solid = G.lamps, G.spots, G.parts, G.solid
bag = K.bag

# x0, x1, y0, y1, how high the roof is, how round it is, how high the floor is (or, for a climb: along which way, from where to where, and between which heights)
ROOMS = dict(
    cage=(5, 20, 8, 24, 6.4, 2.6, 0), way8=(18, 28, 13.2, 18.6, 4.2, 2.2, 0), eight=(26, 50, 8, 25, 5.4, 2.6, 0), up8=(48, 76, 13.6, 18.9, 4.4, 2.3, ('x', 53, 73, 0, 2.6)),
    seven=(74, 106, 8, 29, 7.6, 3.4, 2.6), up7=(95.4, 100.8, 27, 48, 4.4, 2.3, ('y', 31, 45, 2.6, 4.8)), six=(64, 108, 46, 70, 12.5, 6.0, 4.8), up6=(44, 66, 55, 60.4, 4.4, 2.3, ('x', 62, 48, 4.8, 7.0)),
    five=(14, 46, 47, 68, 5.2, 1.4, 7.0), up5=(17, 22.4, 66, 84, 4.3, 2.3, ('y', 70, 81, 7.0, 8.9)), four=(8, 36, 82, 102, 3.9, .5, 8.9), up4=(34, 54, 90, 95.4, 4.3, 2.3, ('x', 38, 51, 8.9, 11.0)),
    three=(52, 78, 79, 105, 14.0, 7.5, 11.0), up3=(76, 92, 89.4, 94.8, 4.3, 2.3, ('x', 79, 89, 11.0, 12.8)), two=(90, 113, 78, 104, 8.4, 3.2, 12.8), up2=(100, 105.4, 102, 116, 4.4, 2.3, ('y', 105, 111, 12.8, 14.2)),
    one=(58, 106, 111, 116.6, 4.7, 2.3, 14.2), out=(38, 60, 111, 116.6, 4.7, 2.3, ('x', 58, 45, 14.2, 16.2)))
PILLARS = [(33.5, 12.6, 1.9), (41.5, 20.2, 2.0), (77.5, 53.5, 2.6), (94.5, 62.5, 2.8)]
MADE = ('four',)
_box = {k: (np.array([(a + b) / 2, (c + d) / 2]), np.array([(b - a) / 2, (d - c) / 2])) for k, (a, b, c, d, *_) in ROOMS.items()}
def _floor(z, x, y):
    if not isinstance(z, tuple): return np.full(np.shape(x), float(z))
    ax, a, b, p, q = z; t = np.clip(((x if ax == 'x' else y) - a) / (b - a), 0, 1); return p + (q - p) * t * t * (3 - 2 * t) * .35 + (q - p) * t * .65
def rise(x, y):
    "how high the floor is here: that of whichever room or tunnel is nearest"
    x, y = np.asarray(x, float), np.asarray(y, float); best = np.full(x.shape, 1e9); out = np.zeros(x.shape)
    for k, (c, s) in _box.items():
        qx, qy = np.abs(x - c[0]) - s[0], np.abs(y - c[1]) - s[1]; d = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0); m = d < best; best = np.where(m, d, best); out = np.where(m, _floor(ROOMS[k][6], x, y), out)
    return out

def flat(p):
    "how far inside the rock a point is, before the floor is lifted"
    made = np.clip(1.6 - np.maximum(np.abs(p[..., 0] - 22) - 14, np.abs(p[..., 1] - 92) - 10), 0, 1)
    sway = np.stack([noise2(p[..., 0] * .085 + 13, p[..., 1] * .085 + 8, 171, 2) - .5, noise2(p[..., 0] * .085 + 60, p[..., 1] * .085 + 35, 172, 2) - .5, np.zeros(p.shape[:-1])], -1); p = p + sway * (1 - made)[..., None] * 2.2
    d = np.full(p.shape[:-1], 1e3)
    for name, (x0, x1, y0, y1, h, r, _) in ROOMS.items():
        r = min(r, (x1 - x0) / 2 - .05, (y1 - y0) / 2 - .05, h - .05); c, s = _box[name]; q = np.abs(p[..., :2] - c) - s; z = p[..., 2] - h; rc = min(r, 2.2)
        f = np.linalg.norm(np.maximum(q + rc, 0), axis=-1) + np.minimum((q + rc).max(-1), 0) - rc; a = np.maximum(f + r, 0); b = np.maximum(z + r, 0); e = np.sqrt(a * a + b * b) + np.minimum(np.maximum(f + r, z + r), 0) - r
        if name in MADE: d = np.minimum(d, e); continue
        k = .7; t = np.clip(.5 + .5 * (d - e) / k, 0, 1); d = d * (1 - t) + e * t - k * t * (1 - t)
    for x, y, r in PILLARS:
        z = p[..., 2]; w = r * (1 + .42 * (np.abs(z - (4.6 if y > 40 else 2.4)) / 6.5) ** 2.2); e = w - np.hypot(p[..., 0] - x, p[..., 1] - y); k = 1.1; t = np.clip(.5 - .5 * (d - e) / k, 0, 1); d = d * (1 - t) + e * t + k * t * (1 - t)
    rough = .5 * noise3(p * .34, 15) + .22 * noise3(p * 1.15, 19); chapel = np.clip(1.5 - np.maximum(np.abs(p[..., 0] - 65) - 13, np.abs(p[..., 1] - 92) - 13) / 2, 0, 1); rough = rough * (1 - .75 * chapel)
    z = p[..., 2]; ridge = .055 * np.abs(((z + .25 * noise2(p[..., 0] * .2, p[..., 1] * .2, 77, 2)) / .62) % 1 * 2 - 1)
    return d + (rough + ridge) * (1 - made)
def hollow(p): p = np.asarray(p, float); q = p.copy(); q[..., 2] -= rise(p[..., 0], p[..., 1]); return flat(q)
G.hollow = flat      # while it's being built

def rock():
    "the walls, a hall at a time so the air between them isn't worked out, and the floor"
    st = .55; xs, ys, zs = np.arange(1, W, st), np.arange(4, D + .5, st), np.arange(-1, 16, st); V = np.stack(np.meshgrid(xs, ys, zs, indexing='ij'), -1); f = flat(V); v, t, n, _ = G.measure.marching_cubes(f, 0)
    v = v * st + np.array([xs[0], ys[0], zs[0]]); T = v[t]; keep = T[..., 2].max(1) > -.05; T = T[keep]; t = t[keep]; e = .12; g = np.stack([flat(v + e * np.eye(3)[i]) - flat(v - e * np.eye(3)[i]) for i in range(3)], -1); g = -g / (np.linalg.norm(g, axis=1)[:, None] + 1e-9)
    N = g[t]; fl = (np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]) * N.mean(1)).sum(1) < 0; T[fl] = T[fl][:, ::-1]; N[fl] = N[fl][:, ::-1]; S = T.copy(); S[..., 2] += rise(T[..., 0], T[..., 1]); C = strata(S)
    q = np.clip(1.5 - np.maximum(np.abs(T[..., 0] - 22) - 14, np.abs(T[..., 1] - 92) - 10), 0, 1)[..., None]; C = C * (1 - q) + q * np.where(T[..., 2:3] < 1.25, np.array(rgb('#5C6A60')), np.array(rgb('#C9C3B4')))      # the guards' level is painted, green to the elbow
    put('salt', T, C, N)
    fx, fy = np.arange(1, W, 1.0), np.arange(4, D, 1.0); X, Y = np.meshgrid(fx, fy, indexing='ij'); o = flat(np.stack([X + .5, Y + .5, np.full(X.shape, .3)], -1)) < 1.3; X, Y = X[o], Y[o]; q = np.stack([np.stack([X, Y], -1), np.stack([X + 1, Y], -1), np.stack([X + 1, Y + 1], -1), np.stack([X, Y + 1], -1)], 1); q = np.concatenate([q, np.zeros(q.shape[:2] + (1,))], 2); P = np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]])
    a = noise2(P[..., 0] * .16, P[..., 1] * .16, 61, 4); b = noise2(P[..., 0] * .5 + 40, P[..., 1] * .5, 62, 3); C = np.array(rgb('#B9AEA4')) * (.72 + .5 * a)[..., None]; k = np.clip(b * 2.4 - 1.1, 0, 1)[..., None]; C = C * (1 - k * .5) + np.array(rgb('#5A4A3C')) * k * .5
    wet = np.clip(1.4 - np.hypot((P[..., 0] - 90) / 13, (P[..., 1] - 18) / 8), 0, 1)[..., None]; oil = np.clip(1.4 - np.hypot((P[..., 0] - 101) / 10, (P[..., 1] - 91) / 10), 0, 1)[..., None]; C = C * (1 - .5 * wet) + np.array(rgb('#3C403E')) * .5 * wet; C = C * (1 - .5 * oil) + np.array(rgb('#38302A')) * .5 * oil
    put('saltfloor', P, np.clip(C, 0, 1), np.broadcast_to([0, 0, 1.], P.shape))

CON = '#8C877E'
def big(c, s, mat, col, yaw=0, st=.65):
    "a big plain box in small squares: light is kept at corners, and the corners of a wall are in the rock"
    c, s = np.array(c, float), np.array(s, float) / 2; M = rot(0, 0, yaw)
    for i in range(3):
        j, k = (i + 1) % 3, (i + 2) % 3; a, b = [np.linspace(-s[q], s[q], max(2, int(math.ceil(2 * s[q] / st)) + 1)) for q in (j, k)]; A, B = np.meshgrid(a, b, indexing='ij')
        for e in (-1, 1):
            P = np.zeros(A.shape + (3,)); P[..., i], P[..., j], P[..., k] = e * s[i], A, B; P = P @ M.T + c; n = np.zeros(3); n[i] = e; q0 = np.stack([P[:-1, :-1], P[1:, :-1], P[1:, 1:], P[:-1, 1:]], 2).reshape(-1, 4, 3); q0 = q0 if e > 0 else q0[:, ::-1]; T = np.concatenate([q0[:, [0, 1, 2]], q0[:, [0, 2, 3]]]); put(mat, T, col, np.broadcast_to(M @ n, T.shape))
def portal(x, y, ax, wide, high, n, red=True):
    "a concrete wall across the tunnel, with a hole for a gate in it, the number of the level over it and a red lamp"
    a = wide / 2; R = 4.2; yaw = 0 if ax == 'y' else math.pi / 2; c, s = math.cos(yaw), math.sin(yaw); at = lambda u, v, z: (x + u * c - v * s, y + u * s + v * c, z)
    for q in (-1, 1): big(at(q * (a + R / 2), 0, 2.4), (R, .7, 5.2), 'concrete', rgb(CON), yaw); turned(*at(q * (a + R / 2), 0, 0)[:2], R, .7, yaw); cbox(at(q * (a - .06), 0, high / 2), (.14, .84, high), 'metal', rgb('#5E564A'), (0, 0, yaw), .015)
    big(at(0, 0, high + 1.0), (wide, .7, 2.0), 'concrete', rgb(CON, .95), yaw, .4); cbox(at(0, 0, high + .06), (wide + .3, .84, .16), 'metal', rgb('#5E564A'), (0, 0, yaw), .015)
    for e in (-1, 1):
        n_ = np.array([-s * e, c * e, 0]); U = np.array([c * -e, s * -e, 0]); g = 5
        if n: number(str(n), np.array(at(e * (.18) * (1 + .39 * (len(str(n)) - 1)), e * .355, high + .24)), U, .66, '#C9A23A', .2)
        for i in range(12):      # the stripes, yellow and black, up each side
            for q in (-1, 1): cbox(at(q * (a + .12), e * .37, .25 + i * high / 12), (.2, .03, high / 12 - .005), 'metal', rgb(YELLOW if i % 2 else DARK, .9), (0, 0, yaw), .003, True)
        p = at(a + .55, e * .45, high - .3); cbox(p, (.16, .16, .22), 'glow', rgb('#FF4A30' if red else '#FFD9A8'), (0, 0, yaw), .03, True); lamp(np.array(p) + n_ * .16, '#FF4A30' if red else '#FFD9A8', 3.2, .08)
    spots.setdefault('gates', []).append((x, y, yaw))

def cage(lx, ly):
    "the lift, stuck a hand below the floor"
    for u in (-1.5, 1.5):
        for v in (-1.7, 1.7): beam((lx + u, ly + v, 0), (lx + u, ly + v, 6.6), .2, .2, col='#5E564A'); block(lx + u - .12, lx + u + .12, ly + v - .12, ly + v + .12)
    for z in (2.7, 5.2):
        for v in (-1.7, 1.7): beam((lx - 1.5, ly + v, z), (lx + 1.5, ly + v, z), .12, .14, col='#5E564A'); tube([(lx - 1.5, ly + v, z), (lx + 1.5, ly + v, min(z + 2.4, 6.4))], .02, 'metal', rgb('#5E564A'), 5)
        for u in (-1.5, 1.5): beam((lx + u, ly - 1.7, z), (lx + u, ly + 1.7, z), .12, .14, col='#5E564A')
    cbox((lx, ly, .05), (2.7, 3.1, .1), 'metal', rgb('#4C4844'), ch=.01); cbox((lx, ly, 2.62), (2.7, 3.1, .08), 'metal', rgb(YELLOW, .8), (.03, .05, 0), ch=.01)
    for i in range(12): tube([(lx - 1.32, ly - 1.5 + i * .273, .1), (lx - 1.32, ly - 1.5 + i * .273, 2.6)], .014, 'metal', rgb(YELLOW, .7), 5)
    for v in (-1.52, 1.52):
        for i in range(11): tube([(lx - 1.3 + i * .26, ly + v, .1), (lx - 1.3 + i * .26, ly + v, 2.6)], .014, 'metal', rgb(YELLOW, .7), 5)
    block(lx - 1.45, lx - 1.2, ly - 1.6, ly + 1.6); block(lx - 1.4, lx + 1.4, ly - 1.62, ly - 1.42); block(lx - 1.4, lx + 1.4, ly + 1.42, ly + 1.62); bulb((lx, ly, 2.56), .25, power=6); wire((lx, ly, 2.7), (lx + .4, ly + .3, 6.4), .5, .025, 6); spots['cage'] = (lx, ly, 0)

def pipe(pts, r, col, n=12, rings=2.2):
    pts = [np.array(p, float) for p in pts]; tube(pts, r, 'metal', rgb(col), n, small=False)
    for a, b in zip(pts, pts[1:]):
        L = np.linalg.norm(b - a); d = (b - a) / L
        for i in range(1, int(L / rings) + 1): c = a + d * (i * rings - rings / 2); tube([c - d * .05, c + d * .05], r * 1.28, 'metal', rgb(col, .8), n, small=False, caps=True)
def valve(p, yaw, r=.24, col='#9A2E22'):
    p = np.array(p, float); u = np.linspace(0, 2 * math.pi, 17); a = np.array([math.cos(yaw), math.sin(yaw), 0]); q = np.array([-a[1], a[0], 0]); up = np.array([0, 0, 1.]); tube([p + (q * math.cos(k) + up * math.sin(k)) * r for k in u], .018, 'metal', rgb(col), 6); [tube([p, p + (q * math.cos(k) + up * math.sin(k)) * r], .012, 'metal', rgb(col), 5) for k in (0, 1.57, 3.14, 4.71)]; tube([p - a * .25, p + a * .03], .025, 'metal', rgb(STEEL), 6)
def tankup(x, y, rad, h, col, r):
    "a standing tank with hoops, a ladder and a gauge"
    tube([(x, y, .25), (x, y, h), (x, y, h + .35), (x, y, h + .5)], [rad, rad, rad * .72, rad * .1], 'metal', rgb(col), 28, small=False)
    for z in np.arange(.5, h, .95): tube([(x, y, z - .04), (x, y, z + .04)], rad * 1.018, 'metal', rgb(col, .7), 28, small=False)
    for i in range(4): u = i * 1.57 + .78; cbox((x + rad * .8 * math.cos(u), y + rad * .8 * math.sin(u), .15), (.3, .3, .32), 'concrete', rgb(CON), ch=.02)
    u = r.uniform(0, 6.28); c, s = math.cos(u), math.sin(u); a = np.array([x + (rad + .16) * c, y + (rad + .16) * s, 0]); q = np.array([-s, c, 0]) * .2
    for e in (-1, 1): tube([a + q * e + (0, 0, .1), a + q * e + (0, 0, h + .3)], .018, 'metal', rgb(STEEL), 5)
    for i in range(int(h / .3)): tube([a - q + (0, 0, .35 + i * .3), a + q + (0, 0, .35 + i * .3)], .012, 'metal', rgb(STEEL), 4)
    turned(x, y, rad * 1.72, rad * 1.72, 0); turned(x, y, rad * 1.5, rad * 1.5, .785)
def pump(x, y, yaw, r):
    R = rot(0, 0, yaw); at = lambda *p: np.array([x, y, 0]) + R @ np.array(p, float); cbox(at(0, 0, .12), (2.6, 1.1, .24), 'concrete', rgb(CON), (0, 0, yaw), .02); c = r.choice(['#4C5F55', '#5A6A72', '#6A5A3C'])
    tube([at(-1.05, 0, .72), at(.1, 0, .72)], .38, 'metal', rgb(c), 18, small=False, caps=True); [tube([at(-1.0 + i * .13, 0, .72), at(-.95 + i * .13, 0, .72)], .42, 'metal', rgb(c, .85), 18, caps=True) for i in range(8)]; tube([at(.1, 0, .72), at(.45, 0, .72)], .08, 'metal', rgb(STEEL), 10); tube([at(.45, 0, .72), at(.62, 0, .72), at(.98, 0, .72)], [.3, .52, .46], 'metal', rgb('#6E4630'), 20, small=False, caps=True); pipe([at(.78, 0, 1.1), at(.78, 0, 2.6)], .14, '#5E6E68'); valve(at(.55, .32, 1.9), yaw + 1.57); turned(x, y, 2.6, 1.1, yaw)
def crate(x, y, z, s, yaw, r, col='#7A6242'):
    # plain boards: a stack of them is mostly corners nobody looks at
    a, b, h = s; c = rgb(col, r.uniform(.75, 1.1)); big((x, y, z + h / 2), (a - .04, b - .04, h - .04), 'wood', c, yaw, .4); R = rot(0, 0, yaw); at = lambda *p: np.array([x, y, z]) + R @ np.array(p, float)
    for u in (-1, 1):
        for v in (-1, 1): cbox(at(u * (a / 2 - .04), v * (b / 2 - .04), h / 2), (.09, .09, h), 'wood', tuple(k * .85 for k in c), (0, 0, yaw), .004, True)
        for q in (.05, h - .05): cbox(at(0, u * (b / 2 - .01), q), (a, .04, .1), 'wood', tuple(k * .9 for k in c), (0, 0, yaw), .004, True); cbox(at(u * (a / 2 - .01), 0, q), (.04, b, .1), 'wood', tuple(k * .9 for k in c), (0, 0, yaw), .004, True)
def crates(x, y, yaw, r, n=5):
    "a stack to get behind"
    R = rot(0, 0, yaw)
    for i in range(n): k = i % 3; q = R @ np.array([(k - 1) * 1.02 + (.4 if i > 2 else 0), r.uniform(-.06, .06), 0]); crate(x + q[0], y + q[1], .8 * (i // 3), (1.0, .8, .8), yaw + r.uniform(-.05, .05), r)
    turned(x, y, 3.05, .84, yaw)
def bags(x, y, yaw, r, n=5, rows=5):
    "sandbags, chest high"
    for z in range(rows):
        for i in range(n - z % 2): u = (i - (n - 1 - z % 2) / 2) * .56; bag((x + u * math.cos(yaw), y + u * math.sin(yaw), .10 + z * .175), yaw + r.uniform(-.08, .08), rgb('#8A7C60', r.uniform(.8, 1.1)), r.randrange(999))
    turned(x, y, n * .56, .42, yaw)
def locker(x, y, yaw, n, r):
    R = rot(0, 0, yaw)
    for i in range(n):
        p = np.array([x, y, 0]) + R @ np.array([(i - (n - 1) / 2) * .42, 0, .95]); cbox(p, (.405, .5, 1.9), 'metal', rgb('#5C6A62', r.uniform(.85, 1.1)), (0, 0, yaw), .012); q = p + R @ np.array([0, -.255, 0]); [cbox(q + (0, 0, .62 + k * .05), (.24, .008, .015), 'metal', rgb(DARK), (0, 0, yaw), .001, True) for k in range(4)]; cbox(q + R @ np.array([.14, -.01, 0]), (.02, .03, .12), 'metal', rgb('#9A9A94'), (0, 0, yaw), .004, True)
    turned(x, y, n * .42, .5, yaw)
def engine(x, y, yaw, r, col='#5F6B58'):
    "a big old diesel with its generator on one bed"
    R = rot(0, 0, yaw); at = lambda *p: np.array([x, y, 0]) + R @ np.array(p, float); cbox(at(0, 0, .2), (6.6, 1.9, .4), 'concrete', rgb(CON), (0, 0, yaw), .03); c = rgb(col); cbox(at(-.7, 0, 1.05), (3.6, 1.15, 1.3), 'metal', c, (0, 0, yaw), .06); cbox(at(-.7, 0, 1.85), (3.5, .7, .34), 'metal', rgb(col, .8), (0, 0, yaw), .05)
    for i in range(6):
        u = -2.2 + i * .6; cbox(at(u, 0, 2.12), (.42, .62, .22), 'metal', rgb('#8A8378', .8), (0, 0, yaw), .04)
        for e in (-1, 1): cbox(at(u, e * .60, 1.0), (.4, .06, .5), 'metal', rgb(col, .7), (0, 0, yaw), .02); tube([at(u, .3 * e, 2.0), at(u, .74 * e, 1.9), at(u, .78 * e, 1.45)], .045 if e > 0 else .02, 'metal', rgb('#6E4630' if e > 0 else '#9A7A3C'), 7)
    pipe([at(-2.5, .8, 1.45), at(.9, .8, 1.45), at(1.0, .8, 3.0), at(1.0, .8, 7.2)], .15, '#6A4634'); tube([at(-2.62, 0, 1.2), at(-2.78, 0, 1.2)], .85, 'metal', rgb('#7A3A2C'), 28, small=False, caps=True); [tube([at(-2.70, 0, 1.2) + R @ np.array([-.09, .3 * math.cos(k), .3 * math.sin(k)]), at(-2.70, 0, 1.2) + R @ np.array([-.09, .74 * math.cos(k), .74 * math.sin(k)])], .05, 'metal', rgb('#5A2A20'), 6) for k in np.arange(6) * 1.047]
    tube([at(1.35, 0, 1.2), at(1.5, 0, 1.2), at(2.9, 0, 1.2), at(3.05, 0, 1.2)], [.5, .78, .78, .5], 'metal', rgb('#6E6A5E'), 26, small=False, caps=True); [tube([at(1.7 + i * .16, 0, 1.2), at(1.76 + i * .16, 0, 1.2)], .82, 'metal', rgb('#5A564C'), 26, small=False, caps=True) for i in range(8)]; tube([at(1.1, 0, 1.2), at(1.4, 0, 1.2)], .14, 'metal', rgb(STEEL), 12)
    turned(x, y, 6.4, 1.9, yaw)
def board(x, y, yaw, n, r):
    "a switchboard: dials, levers and small lights"
    R = rot(0, 0, yaw); at = lambda *p: np.array([x, y, 0]) + R @ np.array(p, float)
    for i in range(n):
        u = (i - (n - 1) / 2) * .92; cbox(at(u, 0, 1.1), (.9, .55, 2.2), 'metal', rgb('#66706A', r.uniform(.9, 1.05)), (0, 0, yaw), .012)
        for k in range(2): p = at(u - .2 + k * .4, -.285, 1.75); d = R @ np.array([0, -1., 0]); tube([p, p + d * .02], .11, 'metal', rgb(DARK), 16, caps=True); tube([p + d * .02, p + d * .024], .095, 'cloth', rgb('#E6E0CC'), 16, caps=True); cbox(p + d * .027 + (0, 0, .03), (.008, .002, .09), 'metal', rgb('#2A2826'), (0, r.uniform(-1, 1), yaw), .0005, True)
        for k in range(5): cbox(at(u - .3 + k * .15, -.285, 1.42), (.035, .03, .035), 'glow' if r.random() < .5 else 'metal', rgb(r.choice(['#7CFF9A', '#FF5A3C', '#FFC45A'])) , (0, 0, yaw), .008, True)
        for k in range(3): tube([at(u - .25 + k * .25, -.28, .95), at(u - .25 + k * .25, -.42, 1.02)], .018, 'metal', rgb('#8A3A2A'), 6, caps=True)
    turned(x, y, n * .92, .55, yaw); lamp(at(0, -.8, 1.5), '#C8FFD0', 1.6, .2)
def belt(a, b, w, r):
    "a conveyor from a to b, with salt on it"
    a, b = np.array(a, float), np.array(b, float); d = b - a; L = np.linalg.norm(d); d /= L; q = np.array([-d[1], d[0], 0]); q /= np.linalg.norm(q); up = np.cross(d, q); up = up if up[2] > 0 else -up
    for e in (-1, 1): beam(a + q * e * w / 2, b + q * e * w / 2, .1, .2, col='#6A5A48')
    n = int(L / .7)
    for i in range(n + 1): c = a + d * L * i / n; tube([c - q * w * .46, c + q * w * .46], .06, 'metal', rgb(STEEL), 8)
    v = np.linspace(-1, 1, 7); t = np.linspace(0, L, 40); grid(np.array([[a + d * s + q * k * w * .47 + up * (.07 + .09 * k * k) for k in v] for s in t]), 'cloth', rgb('#2C2927'), both=True)
    for _ in range(int(L * 6)): s = r.uniform(0, L); stone(a + d * s + q * r.gauss(0, .16) * w + up * .16, r.uniform(.07, .18), r)
    for i in range(int(L / 3.4) + 1):
        c = a + d * min(L, i * 3.4 + .3)
        for e in (-1, 1): p = c + q * e * w * .5; beam((p[0], p[1], 0), tuple(p), .1, .1, col='#6A5A48') if p[2] > .3 else None
        if c[2] < 2.3: block(c[0] - w * .55, c[0] + w * .55, c[1] - w * .55, c[1] + w * .55)

def chandelier(x, y, z, r, s=1.0):
    "salt crystals on brass hoops, the way miners made them"
    tube([(x, y, z), (x, y, z + 6)], .015, 'metal', rgb(DARK), 4)
    for rad, dz, n in ((1.15 * s, 0, 20), (.78 * s, .5, 14), (.40 * s, .95, 9)):
        a = np.linspace(0, 2 * math.pi, 25); tube([(x + rad * math.cos(u), y + rad * math.sin(u), z + dz) for u in a], .022, 'metal', rgb('#A8843A'), 6)
        for i in range(n):
            u = i * 2 * math.pi / n; p = np.array([x + rad * math.cos(u), y + rad * math.sin(u), z + dz]); hull([p + (0, 0, -.02), p + (.03, 0, -.08), p + (-.03, 0, -.08), p + (0, .03, -.08), p + (0, -.03, -.08), p + (0, 0, -.26 * s)], 'glow', rgb('#FFE9C4', r.uniform(.55, .9)), True) if i % 2 else tube([p, p + (0, 0, .13)], .02, 'cloth', rgb('#F2EAD6'), 7, caps=True)
            if not i % 2: tube([p + (0, 0, .13), p + (0, 0, .20)], [.018, .003], 'glow', rgb('#FFC46A'), 6)
        for i in range(3): u = i * 2.094; tube([(x + rad * math.cos(u), y + rad * math.sin(u), z + dz), (x, y, z + dz + .75)], .007, 'metal', rgb('#A8843A'), 4)
    lamp((x, y, z - .45), '#FFCF92', 75 * s * s, .5)
def saint(x, y, yaw, h, r):
    "somebody carved out of the wall: a robe, folded hands, a miner's lamp"
    R = rot(0, 0, yaw); at = lambda *p: np.array([x, y, 0]) + R @ np.array(p, float); c = rgb('#D9CFC4'); cbox(at(0, 0, .45), (1.1, 1.0, .9), 'salt', rgb('#C9BEB2'), (0, 0, yaw), .06); a = np.arange(26) * 2 * math.pi / 26
    prof = [(0, .42), (.25, .40), (.8, .33), (1.2, .30), (1.45, .34), (1.62, .28), (1.72, .13), (1.80, .10)]; P = np.array([[at((k * (1 + .07 * math.cos(u * 9 + z * 2) * max(0, 1 - z / 1.3))) * math.cos(u) * 1.08, k * (1 + .07 * math.sin(u * 8)) * math.sin(u) * .8, .9 + z * h / 2) for u in a] for z, k in prof]); grid(P[::-1], 'salt', c, wrap=True)
    b = np.linspace(-math.pi / 2, math.pi / 2, 9); grid(np.array([[at(.135 * math.cos(v) * math.cos(u), .15 * math.cos(v) * math.sin(u) - .02, .9 + (1.94 + .17 * math.sin(v)) * h / 2) for u in a] for v in b])[::-1], 'salt', c, wrap=True)
    for e in (-1, 1): tube([at(e * .33, 0, .9 + 1.42 * h / 2), at(e * .38, -.16, .9 + 1.08 * h / 2), at(e * .06, -.36, .9 + 1.12 * h / 2)], [.12, .10, .06], 'salt', c, 10, small=False)
    tube([at(0, -.4, .9 + 1.02 * h / 2), at(0, -.4, .9 + 1.2 * h / 2)], .07, 'glow', rgb('#FFC070'), 10, caps=True); lamp(at(0, -.75, .9 + 1.1 * h / 2), '#FFBE78', 7, .1); turned(x, y, 1.1, 1.0, yaw)
def column(x, y, r):
    a = np.arange(30) * 2 * math.pi / 30; prof = [(0, .95), (.35, .95), (.4, .78), (.7, .70), (1.0, .62), (5.6, .56), (5.9, .66), (6.2, .80), (6.5, .95), (7.4, 1.5), (9.0, 2.4)]; grid(np.array([[(x + k * (1 - (.045 if .7 < z < 5.7 else 0) * (math.cos(u * 15) > 0)) * math.cos(u), y + k * (1 - (.045 if .7 < z < 5.7 else 0) * (math.cos(u * 15) > 0)) * math.sin(u), z) for u in a] for z, k in prof])[::-1], 'salt', rgb('#D6CBBF'), wrap=True); turned(x, y, 1.7, 1.7, 0)
def pew(x, y, yaw, w, r):
    R = rot(0, 0, yaw); at = lambda *p: np.array([x, y, 0]) + R @ np.array(p, float); c = lambda: rgb('#5E4730', r.uniform(.8, 1.1)); cbox(at(0, 0, .44), (w, .42, .05), 'wood', c(), (0, 0, yaw), .008); cbox(at(0, .22, .78), (w, .05, .55), 'wood', c(), (-.12, 0, yaw), .008); [cbox(at(e * (w / 2 - .04), .02, .5), (.07, .52, 1.0), 'timber', c(), (0, 0, yaw), .015) for e in (-1, 1)]; turned(x, y, w, .5, yaw)

def furnish():
    r = random.Random(84); g = np.random.default_rng(8)
    # ---- eight: where the cage stops
    cage(9.4, 15.9); rails([(11, 16.2), (20, 16), (28, 15.7), (38, 15.6), (48, 16.2), (60, 16.3), (75, 16.3)], r); [frame(x, 15.9, math.pi / 2, 4.0, 3.15, r) for x in (21.5, 25)]; flood(14.4, 21.4, -.9, power=40, col='#FFE4BE'); drum(6.6, 21.4, '#6E4630', r); drum(7.4, 21.7, '#2F4A52', r); crates(16.6, 10.6, .2, r, 4)
    lampline([(12, 13.4, 5.0), (20, 14.0, 3.8), (28, 14.0, 4.0)], 2, .2, .3, 8); lampline([(28, 18.5, 4.6), (37, 16.6, 4.9), (49, 17.6, 4.4)], 3, .3, .5, 11)
    heap(29.4, 22.4, 1.9, 1.4, 60, r); heap(46.6, 10.6, 1.8, 1.3, 50, r); heap(38.0, 10.4, 1.2, .8, 30, r); bags(36.4, 17.6, 1.57, r, 5, 5); bags(44.6, 14.2, 1.57, r, 4, 5); crates(46.8, 21.6, 1.4, r, 5); belt((29.6, 10.0, .5), (37.2, 9.6, 2.7), .9, r); tank(33.6, 21.6, .12, r, turret=False, tracks=(True, False), col='#6A5F4A') if False else None
    for x in (39, 47.4): frame(x, 16.1, math.pi / 2, 5.6, 3.9, r)
    portal(51.4, 16.2, 'x', 3.4, 3.2, 8)
    [frame(x, 16.25, math.pi / 2, 4.0, 3.15, r) for x in (57, 62, 67)]; lampline([(53, 14.6, 3.8), (62, 14.5, 3.8), (74, 14.6, 3.9)], 2, .2, .3, 7); duct([(53, 18.0, 3.7), (64, 18.0, 3.7), (75, 17.8, 4.0)], .3, r)
    # ---- seven: the pumps that keep the water out
    tankup(83, 25.0, 1.7, 4.2, '#5B7068', r); tankup(87.6, 25.4, 1.7, 4.2, '#5B7068', r); tankup(79, 10.8, 1.4, 3.4, '#6E5A46', r); tankup(103.2, 12.0, 1.6, 4.4, '#6E5A46', r)
    pump(84.4, 12.6, 0, r); pump(89.4, 12.6, 0, r); pump(94.4, 12.6, 0, r); pump(91.8, 21.6, math.pi / 2, r)
    for z, y in ((3.0, 9.6), (3.5, 9.7), (4.0, 9.9)): pipe([(77.5, y, z), (102.5, y, z)], .16, r.choice(['#5E6E68', '#7A4A34', '#6A6A62']))
    for x in (85.2, 90.2, 95.2): pipe([(x, 12.6, 2.6), (x, 9.9, 3.0)], .13, '#5E6E68')
    pipe([(83, 25, 4.6), (83, 25, 5.6), (91.8, 25, 5.6), (91.8, 22.4, 2.4)], .16, '#7A4A34'); [valve((80.6 + i * 5.2, 9.98, 1.6), 1.57, .3) for i in range(5)]
    for i in range(8): cbox((81.2 + i * 1.02, 17.9, .035), (1.0, 1.6, .05), 'metal', rgb('#5A5650', r.uniform(.85, 1.1)), ch=.008)      # steel plates over the sump
    bags(80.6, 18.6, 1.57, r, 5, 5); bags(97.0, 17.4, 1.57, r, 4, 5); crates(100.6, 22.6, .1, r, 5); flood(76.4, 21.6, -.2, power=60); flood(103.4, 17.6, 2.9, power=50, col='#CFE4E8'); lampline([(76, 16.6, 6.2), (90, 17.4, 6.6), (104, 18, 6.0)], 2, .5, .6, 13)
    portal(98.1, 29.8, 'y', 3.4, 3.2, 7); [frame(98.1, y, 0, 4.0, 3.15, r) for y in (34, 38.5, 43)]; lampline([(96.4, 31, 3.8), (96.4, 46, 3.9)], 3, .2, .3, 7)
    # ---- six: the crusher
    cx, cy = 86.0, 57.0
    for u in (-2.6, 2.6):
        for v in (-2.6, 2.6): beam((cx + u, cy + v, 0), (cx + u * .9, cy + v * .9, 7.6), .3, .3, col='#6A4A34'); block(cx + u - .2, cx + u + .2, cy + v - .2, cy + v + .2)
    for z in (2.9, 5.3, 7.5):
        for e in (-1, 1): beam((cx - 2.5, cy + e * 2.5, z), (cx + 2.5, cy + e * 2.5, z), .2, .26, col='#6A4A34'); beam((cx + e * 2.5, cy - 2.5, z), (cx + e * 2.5, cy + 2.5, z), .2, .26, col='#6A4A34'); tube([(cx - 2.5, cy + e * 2.55, z), (cx + 2.5, cy + e * 2.55, z - 2.3)], .035, 'metal', rgb('#5E4A3E'), 5)
    a = np.array([-1, 1, 1, -1]) * 1.0; b = np.array([-1, -1, 1, 1]) * 1.0; grid(np.array([[(cx + a[i] * q, cy + b[i] * q, z) for i in range(4)] for q, z in ((.6, 3.3), (.7, 4.4), (2.5, 7.0), (2.6, 7.9))]), 'metal', rgb('#7A5236'), wrap=True, both=True); tube([(cx - 1.2, cy, 3.1), (cx + 1.2, cy, 3.1)], .72, 'metal', rgb('#4A4440'), 22, small=False, caps=True)
    [cbox((cx - 1.0 + i * .4, cy + .72 * math.cos(k), 3.1 + .72 * math.sin(k)), (.14, .16, .16), 'metal', rgb(STEEL), (k, 0, 0), .02) for i in range(6) for k in np.arange(8) * .785 + i * .3]
    belt((67.5, 49.2, .6), (83.8, 55.8, 8.2), 1.1, r); belt((88.8, 57.4, 2.2), (103.5, 61.6, 3.4), 1.0, r); heap(104.6, 62.4, 3.0, 2.6, 110, r); heap(86, 57, 1.9, .9, 60, r); heap(67.6, 65.6, 2.6, 2.0, 90, r); heap(103.6, 49.4, 2.0, 1.4, 60, r); heap(75, 67.6, 1.6, 1.1, 40, r)
    cart(90.4, 49.6, .2, 'salt', r); cart(72.0, 60.6, 1.3, 'scrap', r); rails([(98.2, 47), (96.5, 51.5), (90, 51.9), (80, 49.8), (72, 54), (66, 57.6), (55, 57.7), (45, 57.6)], r); tank(95.6, 55.2, 2.7, r, turret=True, tracks=(True, True)) if False else None
    bags(80.8, 62.4, .3, r, 6, 5); bags(91.6, 65.4, -.4, r, 5, 5); bags(71.4, 56.8, 1.57, r, 5, 5); crates(82.6, 67.0, 0, r, 6); crates(100.2, 54.2, 1.3, r, 5); pile(77.6, 48.4, 1.5, .8, 50, r)
    flood(98.8, 67.0, -2.2, power=70); flood(68.4, 52.8, .5, power=50); flood(79.6, 69.0 - .6, -1.1, power=70, col='#FFE0B4'); flood(106.0, 55.6, 2.9, power=70); lampline([(66, 58, 8.0), (77, 60, 10.0), (88, 62.5, 10.6), (100, 60, 10.0), (106.5, 56, 7.5)], 2, .7, .6, 17); wire((66, 50, 8), (106, 52, 8.5), 1.4, .014, 14)
    portal(62.3, 57.7, 'x', 3.4, 3.2, 6); [frame(x, 57.7, math.pi / 2, 4.0, 3.15, r) for x in (58.5, 54.5, 50)]; lampline([(61, 56, 3.8), (47, 56, 3.9)], 3, .2, .3, 7); duct([(62, 59.4, 3.8), (47, 59.4, 3.8)], .3, r)
    # ---- five: the stores
    for y in (50.4, 53.6, 61.4, 64.6):
        for x in (25.6, 30.4, 35.2, 40.0): shelf(x, y, 0, 3.6, r, 12)
    for x, y, a in ((21.6, 51.6, 1.57), (24.4, 57.9, .1), (33.4, 57.2, 1.5), (38.6, 58.4, .2), (27.0, 66.2, 0), (17.0, 60.0, 1.57)): crates(x, y, a, r, r.choice((4, 5, 6)))
    for i in range(12): bottle(16.2 + (i % 6) * .28, 48.7 + (i // 6) * .3, 1.45, r.choice(['#6E2E26', '#3E5A6A', '#7A7A74']))
    for i in range(9): drum(42.8 + (i % 3) * .62, 49.0 + (i // 3) * .62, r.choice(['#5B4A3A', '#2F4A52', '#6E4630', '#8A2E24']), r)
    for i in range(30): bag((42.2 + (i % 6) * .56, 65.6 + (i // 6 % 2) * .42, .10 + (i // 12) * .17), 0, rgb('#A89A7C', r.uniform(.8, 1.05)), i, (.5, .36, .18))
    block(41.9, 45.3, 65.3, 66.3); lampline([(45, 55.8, 4.6), (34, 55.6, 4.7), (22, 56.0, 4.7), (19.6, 65, 4.5)], 2, .2, .5, 11); lampline([(44, 63.0, 4.6), (24, 63.0, 4.6)], 3, .2, .4, 7); lampline([(44, 52.0, 4.6), (24, 52.0, 4.6)], 3, .2, .4, 7)
    portal(19.7, 68.4, 'y', 3.4, 3.2, 5); [frame(19.7, y, 0, 4.0, 3.15, r) for y in (72.5, 77)]; lampline([(18, 69.6, 3.8), (18, 82, 3.8)], 3, .2, .3, 7)
    # ---- four: where the guards live. Cut straight, painted, divided by plaster walls
    def wall(x0, y0, x1, y1): m = ((x0 + x1) / 2, (y0 + y1) / 2, 1.95); s = (max(abs(x1 - x0), .2), max(abs(y1 - y0), .2), 3.9); big(m, s, 'plaster', rgb('#B9B4A4')); [cbox((m[0], m[1], z), (s[0] + .03, s[1] + .03, h), 'wood', rgb('#4E5A50'), ch=.008) for z, h in ((.09, .18), (1.22, .07))]; block(m[0] - s[0] / 2, m[0] + s[0] / 2, m[1] - s[1] / 2, m[1] + s[1] / 2)
    wall(8, 89.0, 11.5, 89.0); wall(13.7, 89.0, 16.4, 89.0); wall(16.4, 82, 16.4, 85.6); wall(16.4, 87.6, 16.4, 89.0); wall(23.4, 82, 23.4, 84.4); wall(23.4, 86.6, 23.4, 89.0); wall(23.4, 89.0, 27, 89.0); wall(29.2, 89.0, 36, 89.0)
    wall(8, 96.4, 13, 96.4); wall(15.2, 96.4, 21, 96.4); wall(21, 96.4, 21, 102); wall(23.2, 96.4, 29.4, 96.4); wall(31.6, 96.4, 36, 96.4)
    for y in (83.6, 86.6): bunk(9.6, y, 0, r); 
    bunk(13.6, 83.2, math.pi / 2, r); bunk(26, 87.6, 0, r); bunk(31, 87.6, 0, r); bunk(34.4, 84.4, math.pi / 2, r); locker(28.6, 82.6, math.pi, 7, r); locker(9.0, 92.6, math.pi / 2, 6, r)
    table(14.0, 99.4, 0, 3.2, r); bench(14.0, 98.6, 0, 3.0, r); bench(14.0, 100.2, 0, 3.0, r); [tin(12.9 + i * .5, 99.4 + r.uniform(-.25, .25), .77, r) for i in range(5)]; table(27.5, 99.6, 0, 2.6, r); bench(27.5, 100.4, 0, 2.4, r); cbox((9.2, 101.0, 1.0), (1.0, .7, 2.0), 'metal', rgb('#C8C4B6'), ch=.04); block(8.7, 9.7, 100.6, 101.4); board(33.6, 101.4, 0, 3, r); bags(28.0, 92.6, 1.57, r, 4, 5); crates(22.0, 94.8, 0, r, 3); cbox((10.4, 95.4, .42), (2.0, .85, .84), 'cloth', rgb('#6A4A38'), ch=.08); block(9.4, 11.4, 95, 95.8)
    for x, y, p in ((19.7, 86, 11), (12, 86, 8), (28, 86, 8), (13, 92.7, 12), (20.5, 92.7, 12), (28.4, 92.7, 12), (34, 92.7, 9), (14, 99.4, 11), (27, 99.4, 10)): cbox((x, y, 3.84), (1.2, .22, .08), 'metal', rgb('#C8C4B6'), ch=.01); cbox((x, y, 3.79), (1.1, .12, .03), 'glow', rgb('#EAF2E2'), ch=.004); lamp((x, y, 3.6), '#EAF2DA', p, .3)
    portal(37.0, 92.7, 'x', 3.4, 3.1, 4); [frame(x, 92.7, math.pi / 2, 4.0, 3.15, r) for x in (42, 46.5)]; lampline([(38.4, 91, 3.8), (52, 91, 3.9)], 3, .2, .3, 7)
    # ---- three: the chapel the old miners cut, a wall at a time
    for x in (57.0, 73.0):
        for y in (84.4, 99.6): column(x, y, r)
    for i, (x, y, a) in enumerate(((54.2, 88.0, math.pi / 2), (54.2, 97.0, math.pi / 2), (60.6, 80.6, math.pi), (69.4, 80.6, math.pi), (76.0, 87.0, -math.pi / 2), (76.0, 97.4, -math.pi / 2))): saint(x, y, a, 2.3, r)
    for i in range(3): cbox((65, 102.0 + i * .5, .1 + i * .2), (9 - i * 1.2, 2.6 - i * .6, .2), 'salt', rgb('#D2C7BB'), ch=.03)
    block(60.5, 69.5, 100.7, 104); cbox((65, 102.6, 1.15), (3.0, 1.0, 1.1), 'salt', rgb('#E0D6CA'), ch=.04); cbox((65, 102.6, 1.74), (3.3, 1.25, .12), 'salt', rgb('#E6DCD0'), ch=.03); [tube([(65 + u, 102.6, 1.8), (65 + u, 102.6, 2.1 + .1 * (k % 2))], .035, 'cloth', rgb('#F2EAD6'), 8, caps=True) or tube([(65 + u, 102.6, 2.1 + .1 * (k % 2)), (65 + u, 102.6, 2.2 + .1 * (k % 2))], [.02, .003], 'glow', rgb('#FFC46A'), 6) for k, u in enumerate((-1.3, -1.0, -.7, .7, 1.0, 1.3))]; lamp((65, 102.0, 2.4), '#FFBE78', 22, .4)
    grid(np.array([[(65 + (1.7 + .5 * k) * math.cos(u), 104.2 - .3 * k, 2.4 + (2.1 + .55 * k) * math.sin(u)) for u in np.linspace(-.25, math.pi + .25, 26)] for k in (0, .5, 1)]), 'salt', rgb('#E6DCD0'), both=True); [hull([np.array([65, 103.72, 3.5]) + np.array([(u * math.cos(k) - v * math.sin(k)), w, (u * math.sin(k) + v * math.cos(k))]) for u in (-1.15, 1.15) for v in (-.07, .07) for w in (-.07, .07)], 'salt', rgb('#F2EADF')) for k in (.95, math.pi - .95)]; hull([np.array([65, 103.66, 3.5]) + np.array([(u * math.cos(.95) - v * math.sin(.95)), w, (u * math.sin(.95) + v * math.cos(.95))]) for u in (.95, 1.3) for v in (-.34, .34) for w in (-.12, .12)], 'salt', rgb('#F2EADF')); tube([np.array([65, 103.66, 3.5]) + np.array([-(u * math.cos(.95)) + v * math.sin(.95) * -1, 0, u * math.sin(.95) - v * math.cos(.95)]) for v, u in ((-.62, .86), (-.3, 1.08), (0, 1.16), (.3, 1.08), (.62, .86))], [.03, .08, .1, .08, .03], 'salt', rgb('#F2EADF'), 8)      # crossed hammer and pick
    for y in (86.0, 87.8, 97.4, 99.0): pew(61.2, y, 0, 3.6, r); pew(68.8, y, 0, 3.6, r)
    pew(61.6, 95.4, .5, 3.4, r); bags(70.6, 93.8, 1.57, r, 5, 5); bags(66.0, 89.8, 1.2, r, 4, 5); chandelier(65, 92.2, 7.4, r, 1.25); chandelier(58.6, 92.2, 6.4, r, .7); chandelier(71.4, 92.2, 6.4, r, .7)
    n = 13      # squares of dark and light salt laid on the floor
    for i in range(n):
        for j in range(3): cbox((55.4 + i * 1.62, 90.6 + j * 1.62, .012), (1.6, 1.6, .03), 'salt', rgb('#8E8B8C' if (i + j) % 2 else '#E6DED6', r.uniform(.9, 1.05)), ch=.008)
    portal(79.0, 92.1, 'x', 3.4, 3.2, 3); lampline([(80.4, 90.6, 3.8), (91, 90.6, 3.9)], 2, .2, .3, 8); [frame(x, 92.1, math.pi / 2, 4.0, 3.15, r) for x in (83, 87)]
    # ---- two: the engines
    engine(99.6, 82.6, 0, r); engine(99.6, 87.4, 0, r, '#6E5A3E'); board(109.6, 97.0, -math.pi / 2, 5, r); board(95.0, 102.2, 0, 4, r)
    for x, y in ((94.0, 98.0), (108.4, 90.2)):
        for k in range(2): R = .95 - .25 * k; [tube([(x + e - .06, y + k * 2.3, R), (x + e + .06, y + k * 2.3, R)], R, 'wood', rgb('#7A6242', r.uniform(.8, 1)), 24, small=False, caps=True) for e in (-.45, .45)]; tube([(x - .4, y + k * 2.3, R), (x + .4, y + k * 2.3, R)], R * .72, 'cloth', rgb('#1E1B19'), 20, small=False); turned(x, y + k * 2.3, 1.1, R * 1.8, 0)
    bags(99.6, 96.0, .1, r, 5, 5); bags(94.4, 92.6, 1.57, r, 4, 5); crates(106.0, 101.4, 0, r, 5); drum(92.4, 87.6, '#8A2E24', r); drum(92.5, 88.3, '#8A2E24', r); drum(93.1, 87.9, '#5B4A3A', r); flood(110.6, 81.4, 2.4, power=46); flood(92.6, 101.0, -.9, power=34); lampline([(92, 92, 6.8), (102, 91.6, 7.2), (111, 95, 6.6)], 2, .4, .6, 16)
    portal(102.7, 104.2, 'y', 3.4, 3.2, 2); bulb((102.7, 108.6, 4.1), .4, power=9)
    # ---- one: the long way to the last gate
    [frame(x, 113.8, math.pi / 2, 4.0, 3.15, r) for x in (97, 91.6, 86.2, 80.8, 75.4)]; lampline([(105, 112.2, 4.1), (94, 112.2, 4.1), (82, 112.2, 4.1), (70, 112.2, 4.2)], 2, .2, .3, 9); duct([(104, 115.4, 4.0), (88, 115.5, 4.0), (70, 115.4, 4.1)], .32, r); bags(88.6, 115.0, 1.57, r, 3, 5); bags(79.0, 112.5, 1.57, r, 3, 5); crates(73.6, 115.4, .1, r, 3); [bag((94 + i * .5, 115.9, .1 + .16 * (i % 2)), 0, rgb('#A89A7C'), i) for i in range(6)]
    G2 = 62.0      # a housing as thick as a man is tall, with a slot the gate drops down
    for e in (-1, 1): big((G2, 113.8 + e * 3.5, 2.6), (1.7, 3.2, 5.6), 'concrete', rgb(CON, .92)); block(G2 - .85, G2 + .85, 113.8 + e * 1.9, 113.8 + e * 5.1); beam((G2, 113.8 + e * 1.85, 0), (G2, 113.8 + e * 1.85, 3.7), .3, .22, col='#6A4A34')
    for d_ in (-.6, .6): big((G2 + d_, 113.8, 4.5), (.5, 3.8, 1.8), 'concrete', rgb(CON, .92), 0, .4)
    number('1', np.array([G2 + .86, 113.62, 3.86]), np.array([0, 1., 0]), .62, '#C9A23A', .2)
    for i in range(14):
        for e in (-1, 1): cbox((G2 + e * .87, 113.8 - 1.9 + i * .29, 3.66), (.03, .285, .22), 'metal', rgb(YELLOW if i % 2 else DARK), ch=.003, small=True)
    spots['last'] = (G2, 113.8, math.pi / 2); spots['wheel'] = (G2 + 1.5, 116.0, 0); [lamp((G2 + 1.3, 113.8 + e * 1.4, 3.4), '#FF4A30', 3, .1) or cbox((G2 + .95, 113.8 + e * 1.4, 3.4), (.12, .2, .2), 'glow', rgb('#FF4A30'), ch=.03, small=True) for e in (-1, 1)]; flood(67.6, 111.9, .35, power=9, col='#FFE0B4')
    # past it: cold air, and the night at the end
    [frame(x, 113.8, math.pi / 2, 4.0, 3.15, r) for x in (56, 51, 46.4)]; bulb((57.6, 113.8, 4.4), .5, power=5); cbox((39.4, 113.8, 2.2), (.1, 7, 5.6), 'glow', rgb('#060B14'), ch=.01); lamp((41.0, 113.8, 2.6), '#7FA6E8', 30, .9); spots['mouth'] = (45.0, 113.8, 0); [stone((40.6 + r.random() * 5, 113.8 + r.uniform(-2.6, 2.6), .04), r.uniform(.05, .25), r) for _ in range(40)]
    c = np.stack([g.uniform(3, W - 2, 12000), g.uniform(6, D - 2, 12000), np.full(12000, .3)], 1); d = flat(c); c = c[(d < -.12) & (d > -.7)]
    for p in c[:900]:
        if 8 < p[0] < 36 and 82 < p[1] < 102: continue
        stone((p[0], p[1], .02), r.uniform(.04, .15) if r.random() < .85 else r.uniform(.2, .4), r)

def dress():
    r = random.Random(81); icicles(130, r)
    for x, y, a in ((31, 24.0, -1.4), (22.6, 13.6, 1.4), (78.6, 26.6, -.6), (69.0, 48.2, .8), (106.4, 58, 3), (45.0, 61.0, 2.6), (90.6, 112.0, 1.6)): (pick if r.random() < .5 else shovel)((x, y, 0), a, r)
    for x, y in ((14, 12.6), (39.6, 23.6), (86, 20.8), (92.6, 9.9), (73.6, 63.6), (24, 59.4), (12, 94), (94, 95), (84.6, 115.6)): bucket(x + r.uniform(-.2, .2), y + r.uniform(-.2, .2), r)
    for p in ((15.9, 10.6, .82), (24.2, 57.9, .82), (14.6, 99.5, .775), (28.2, 99.6, .775)): helmet(p, r.choice([OLIVE, '#C4BFB4']), r)
    plate('8', (21.5, 15.9, 3.35), -math.pi / 2, .6, r)

_done = None
def build():
    global _done
    if _done is None:
        rock(); furnish(); dress(); s, _ = G.solids(); solid.extend(s)
        for v in parts.values():
            for t, *_ in v: t[..., 2] += rise(t[..., 0], t[..., 1])
        for i, (p, c, w, s) in enumerate(lamps): lamps[i] = (p + np.array([0, 0, float(rise(p[0], p[1]))]), c, w, s)
        G.hollow = hollow; _done = ({k: v for k, v in sorted(parts.items())}, solid)
    return _done
if __name__ == '__main__': P, S = build(); t = {}; [t.__setitem__(k[0], t.get(k[0], 0) + sum(len(q[0]) for q in v)) for k, v in P.items()]; print(t, sum(t.values()), 'triangles', len(S), 'solids', len(lamps), 'lamps')
