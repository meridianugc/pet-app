"""Level nine of the salt mine in Varos: every wall, pillar, rail and wreck as plain triangles.

Metres, x across, y the way the main tunnel runs off the hall, z up. The rock is one hollow (hollow()), cut out at half a
metre, so tunnels run into halls without a seam. bake.py lights it. Shapes come from ../karsa/geo.py."""
import sys, os, math, random, numpy as np
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'karsa'))
import importlib.util
_s = importlib.util.spec_from_file_location('karsageo', os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'karsa', 'geo.py')); K = importlib.util.module_from_spec(_s); _s.loader.exec_module(K)
from shapely.geometry import Polygon, box as sbox, Point
from shapely import affinity
from skimage import measure
rgb, rot, hull, cbox, _tube, grid, cut, noise2, wire = K.rgb, K.rot, K.hull, K.cbox, K.tube, K.grid, K.cut, K.noise2, K.wire

W, D, CELL, STEP = 104, 92, 24, .5
MATS = ['plaster', 'concrete', 'brick', 'road', 'dirt', 'metal', 'wood', 'cloth', 'salt', 'saltfloor', 'glow', 'timber']
TILE = dict(plaster=6.0, concrete=4.0, brick=1.6, road=7.0, dirt=5.0, metal=1.6, wood=1.6, cloth=1.0, salt=5.0, saltfloor=5.0, glow=1.0, timber=1.6)
parts = {}; solid = []; lamps = []; spots = {}      # lamps: (where, colour, power, how big); spots: places the game asks for by name

def put(mat, tri, col, nor=None, small=False, uv=None, shift=None):
    tri = np.asarray(tri, float).reshape(-1, 3, 3); n = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); l = np.linalg.norm(n, axis=1); ok = l > 1e-9; tri, n, l = tri[ok], n[ok], l[ok]
    if not len(tri): return
    n = n / l[:, None]; N = np.repeat(n[:, None], 3, 1) if nor is None else np.asarray(nor, float).reshape(-1, 3, 3)[ok]; a = np.abs(n)
    # round things are laid by their smooth side, so one strip doesn't change its way half way round
    a = np.abs(N.mean(1)) if mat == 'salt' else a
    ax = np.where(a[:, 2] > .72, 2, np.where(a[:, 0] >= a[:, 1], 0, 1)); c = np.broadcast_to(np.asarray(col, float), (len(tri), 3, 3)) if np.ndim(col) < 3 else np.asarray(col)[ok]
    m = tri.mean(1); b = np.clip(m[:, 0] // CELL, 0, 4).astype(int) * 5 + np.clip(m[:, 1] // CELL, 0, 4).astype(int); size = 'map' if mat == 'saltfloor' else 'small' if small else 'big'
    for k in np.unique(b): q = b == k; parts.setdefault((mat, int(k), size), []).append((tri[q], N[q], ax[q], c[q]))
K.put = put
def tube(pts, r, mat, col, n=6, small=True, caps=False):
    "round, with its ends closed the right way out"
    K.tube(pts, r, mat, col, n, small)
    if not caps: return
    pts = np.asarray(pts, float); q = np.broadcast_to(r, len(pts))
    for e, i in ((0, 1), (-1, -2)):
        d = pts[e] - pts[i]; d /= np.linalg.norm(d); u = np.cross(d, [0, 0, 1.] if abs(d[2]) < .9 else [1., 0, 0]); u /= np.linalg.norm(u); v = np.cross(d, u); a = np.arange(n + 1) * 2 * math.pi / n; c = pts[e] + (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v) * q[e]; put(mat, [[pts[e], c[j], c[j + 1]] for j in range(n)], col, small=small)
def block(x0, x1, y0, y1): solid.append((min(x0, x1), max(x0, x1), min(y0, y1), max(y0, y1)))
def turned(cx, cy, w, l, yaw):
    "a turned thing you can't walk through, as squares"
    c, s = math.cos(yaw), math.sin(yaw); n = max(1, int(round(max(w, l) / .5)))
    if abs(math.sin(2 * yaw)) < .05: q = abs(s) > .7; a, b = (l, w) if q else (w, l); return block(cx - a / 2, cx + a / 2, cy - b / 2, cy + b / 2)
    for i in range(n):
        t = (i + .5) / n - .5; d = min(w, l); px, py = (t * w, 0) if w > l else (0, t * l); block(cx + px * c - py * s - d * .42, cx + px * c - py * s + d * .42, cy + px * s + py * c - d * .42, cy + px * s + py * c + d * .42)
def lamp(p, col='#FFD0A0', power=9.0, size=.09): lamps.append((np.array(p, float), np.array(K.rgb(col)) ** 2.2, power, size))

# ---------- the hollow ----------
# x0, x1, y0, y1, how high, how round the roof is
ROOMS = dict(hall=(40, 84, 33, 65, 13.5, 6.5), main=(9, 44, 46, 52.4, 5.0, 2.7), lift=(3, 18, 41, 58, 9.5, 4), bunks=(23, 33, 14, 47.5, 4.6, 2.1), mess=(6, 20.5, 17, 31, 4.4, 1.7), messway=(18, 25, 21.5, 25.0, 3.1, 1.3),
    works=(47, 66, 71, 87, 7.0, 3), worksway=(54, 59.5, 62, 74, 4.4, 2.4), oldway=(64, 76, 77.4, 80.6, 3.0, 1.4), old=(74, 95, 70, 88, 6.4, 4.5), ore=(82, 97, 40, 46, 4.4, 2.3), oreside=(90.5, 97, 17, 46, 4.4, 2.3), oreback=(31, 97, 17, 22.6, 4.2, 2.2), guard=(46, 56, 25, 31.6, 3.2, .5), guardway=(49.6, 52.2, 21, 27, 2.6, .5), siding=(66, 78, 10, 19, 4.6, 2.2))
PILLARS = [(54.5, 47, 2.9), (69.5, 51, 3.2)]
def noise3(p, seed): return (noise2(p[..., 0] + p[..., 2] * .7, p[..., 1] - p[..., 2] * .55, seed, 3) + noise2(p[..., 1] + 31 + p[..., 0] * .3, p[..., 2] * 1.3 + 7, seed + 1, 3)) - 1.0
def hollow(p):
    "how far inside the rock (more than 0) or the air (less) a point is"
    made = np.exp(-np.maximum(0, np.maximum(np.abs(p[..., 0] - 51) - 5.3, np.abs(p[..., 1] - 26) - 5.8)) * 1.2)      # the guards' room was cut straight
    sway = np.stack([noise2(p[..., 0] * .085 + 3, p[..., 1] * .085 + 8, 71, 2) - .5, noise2(p[..., 0] * .085 + 60, p[..., 1] * .085 + 5, 72, 2) - .5, np.zeros(p.shape[:-1])], -1); p = p + sway * (1 - made)[..., None] * 5.2      # nothing down here runs straight
    d = np.full(p.shape[:-1], 1e3)
    for name, (x0, x1, y0, y1, h, r) in ROOMS.items():
        r = min(r, (x1 - x0) / 2 - .05, (y1 - y0) / 2 - .05, h - .05); c = np.array([(x0 + x1) / 2, (y0 + y1) / 2]); s = np.array([(x1 - x0) / 2, (y1 - y0) / 2]); q = np.abs(p[..., :2] - c) - s; z = p[..., 2] - h
        rc = min(r, 2.2); flat = np.linalg.norm(np.maximum(q + rc, 0), axis=-1) + np.minimum((q + rc).max(-1), 0) - rc      # the floor plan, corners rounded
        a = np.maximum(flat + r, 0); b = np.maximum(z + r, 0); e = np.sqrt(a * a + b * b) + np.minimum(np.maximum(flat + r, z + r), 0) - r
        if name == 'guard' or name == 'guardway': d = np.minimum(d, e); continue
        k = .9; t = np.clip(.5 + .5 * (d - e) / k, 0, 1); d = d * (1 - t) + e * t - k * t * (1 - t)
    for x, y, r in PILLARS:      # wider at the foot and the head, the way they're left standing
        z = p[..., 2]; w = r * (1 + .42 * (np.abs(z - 5.2) / 6.5) ** 2.2); e = w - np.hypot(p[..., 0] - x, p[..., 1] - y); k = 1.1; t = np.clip(.5 - .5 * (d - e) / k, 0, 1); d = d * (1 - t) + e * t + k * t * (1 - t)
    rough = .62 * noise3(p * .34, 5) + .24 * noise3(p * 1.15, 9)
    old = np.clip(1 - np.hypot(p[..., 0] - 85, p[..., 1] - 79) / 15, 0, 1); rough = rough + old * 1.1 * noise3(p * .22, 21)
    # what the cutting head left: level rounds, a hand deep, one over the other
    z = p[..., 2]; ridge = .055 * np.abs(((z + .25 * noise2(p[..., 0] * .2, p[..., 1] * .2, 77, 2)) / .62) % 1 * 2 - 1)
    return d + (rough + ridge) * (1 - made)

SALT = [('#E9E1D8', 0), ('#D9C3B8', .28), ('#C99A8C', .5), ('#B9B2AE', .68), ('#8E8B8C', .86), ('#E6DED6', 1.0)]
def strata(p):
    "beds of white, pink and grey, tilted and folded, right through every wall"
    t = p[..., 2] * .30 + p[..., 0] * .025 + p[..., 1] * .012 + .8 * noise2(p[..., 0] * .06 + 9, p[..., 1] * .06 + 3, 41, 3) + .16 * noise2(p[..., 0] * .5 + p[..., 1] * .5, p[..., 2] * 2.0, 42, 3); f = t % 1; band = .5 + .5 * np.sin(t * 2 * math.pi * 5.3 + 2 * np.sin(t * 9))
    c = np.stack([np.interp(f, [k for _, k in SALT], [rgb(h)[i] for h, _ in SALT]) for i in range(3)], -1); m = c.mean(-1, keepdims=True); c = np.clip((m + (c - m) * .5) / .84, 0, 1.0); c = c * (1 - .10 * band[..., None]); dirt = np.clip(1 - p[..., 2] / 1.3 - .5 * (noise2(p[..., 0] * .8, p[..., 1] * .8, 43, 3) - .3), 0, 1) * .45
    return np.clip(c * (1 - dirt[..., None]) + np.array(rgb('#4E4740')) * dirt[..., None], 0, 1)

def rock():
    xs, ys, zs = np.arange(-2, W + 2, STEP), np.arange(6, D + 2, STEP), np.arange(-1, 16, STEP); V = np.stack(np.meshgrid(xs, ys, zs, indexing='ij'), -1); f = hollow(V); v, t, n, _ = measure.marching_cubes(f, 0)
    v = v * STEP + np.array([xs[0], ys[0], zs[0]]); T = v[t]; keep = T[..., 2].max(1) > -.05; T = T[keep]; t = t[keep]
    e = .12; g = np.stack([hollow(v + e * np.eye(3)[i]) - hollow(v - e * np.eye(3)[i]) for i in range(3)], -1); g = -g / (np.linalg.norm(g, axis=1)[:, None] + 1e-9)      # out of the rock, into the air
    N = g[t]; fl = (np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]) * N.mean(1)).sum(1) < 0; T[fl] = T[fl][:, ::-1]; N[fl] = N[fl][:, ::-1]; put('salt', T, strata(T), N)
    # the floor: walked flat, a sheet that runs a little into the walls
    fx, fy = np.arange(-1, W + 1, 1.0), np.arange(6, D + 1, 1.0); X, Y = np.meshgrid(fx, fy, indexing='ij'); c = np.stack([X + .5, Y + .5, np.full(X.shape, .3)], -1); o = min_near(c) < 1.3; X, Y = X[o], Y[o]; q = np.stack([np.stack([X, Y], -1), np.stack([X + 1, Y], -1), np.stack([X + 1, Y + 1], -1), np.stack([X, Y + 1], -1)], 1); q = np.concatenate([q, np.zeros(q.shape[:2] + (1,))], 2); T = np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]]); P = T
    a = noise2(P[..., 0] * .16, P[..., 1] * .16, 61, 4); b = noise2(P[..., 0] * .5 + 40, P[..., 1] * .5, 62, 3); C = np.array(rgb('#B9AEA4')) * (.72 + .5 * a)[..., None]; k = np.clip(b * 2.4 - 1.1, 0, 1)[..., None]; hall = np.clip(1.4 - np.hypot((P[..., 0] - 62) / 20, (P[..., 1] - 49) / 13), 0, 1)[..., None]; C = C * (1 - k * .5) + np.array(rgb('#5A4A3C')) * k * .5; C = C * (1 - .42 * hall) + np.array(rgb('#4A3B31')) * .42 * hall; put('saltfloor', T, np.clip(C, 0, 1), np.broadcast_to([0, 0, 1.], T.shape))
def min_near(c): return hollow(c)

def solids():
    "the walls, as you'd feel them with a shoulder: squares of a quarter metre, joined into long ones"
    q = .25; xs, ys = np.arange(0, W, q) + q / 2, np.arange(6, D, q) + q / 2; X, Y = np.meshgrid(xs, ys, indexing='ij'); d = np.maximum.reduce([hollow(np.stack([X, Y, np.full(X.shape, z)], -1)) for z in (.35, .9, 1.5)]); full = d > 0
    from scipy import ndimage; edge = full & ndimage.binary_dilation(~full, iterations=5); done = ~edge; out = []
    for i in range(len(xs)):
        j = 0
        while j < len(ys):
            if done[i, j]: j += 1; continue
            e = j
            while e < len(ys) and not done[i, e]: e += 1
            k = i + 1
            while k < len(xs) and full[k, j:e].all() and not done[k, j:e].any(): k += 1
            done[i:k, j:e] = True; out.append((i * q, k * q, 6 + j * q, 6 + e * q)); j = e
    return out, full

# ---------- what stands in it ----------
RUST = ['#6E4630', '#5A3A2A', '#7C5234', '#4A342A']; STEEL = '#5C5E60'; DARK = '#2A2826'; YELLOW = '#B98A2C'; OLIVE = '#565A40'
def beam(a, b, w=.2, h=.2, mat='metal', col=STEEL, small=False):
    "an I beam from a to b"
    a, b = np.array(a, float), np.array(b, float); d = b - a; L = np.linalg.norm(d); m = (a + b) / 2; yaw = math.atan2(d[1], d[0]); pit = -math.asin(d[2] / L); R = rot(0, 0, yaw) @ rot(0, pit, 0); c = rgb(col)
    for o, s in (((0, 0, h / 2 - .012), (L, w, .024)), ((0, 0, -h / 2 + .012), (L, w, .024)), ((0, 0, 0), (L, .018, h - .04))): cbox(m + R @ np.array(o), s, mat, c, (0, pit, yaw), .004, small)
def post(x, y, h, w=.22, lean=0, col='#5E4A34', r=random.Random(1)): cbox((x, y, h / 2 - .05), (w, w, h + .1), 'timber', rgb(col, r.uniform(.8, 1.15)), (lean, r.uniform(-.02, .02), r.uniform(-.1, .1)), .025)
def frame(x, y, yaw, w, h, r):
    "pit props: two posts and a cap, wedged"
    c, s = math.cos(yaw), math.sin(yaw)
    for q in (-1, 1): post(x + c * q * w / 2, y + s * q * w / 2, h, .24, r.uniform(-.02, .02), r=r); block(x + c * q * w / 2 - .13, x + c * q * w / 2 + .13, y + s * q * w / 2 - .13, y + s * q * w / 2 + .13)
    cbox((x, y, h + .1), (w + .7, .26, .26), 'wood', rgb('#5E4A34', r.uniform(.8, 1.1)), (0, r.uniform(-.015, .015), yaw), .03)
    for q in (-.32, 0, .3): cbox((x + c * q * w, y + s * q * w, h + .3), (.3, 1.3, .06), 'wood', rgb('#6A563E', r.uniform(.7, 1.1)), (r.uniform(-.08, .08), 0, yaw + r.uniform(-.1, .1)), .01, True)
def bulb(p, drop=.5, col='#FFD0A0', power=9.0, cage=True):
    "a caged bulb on its flex"
    x, y, z = p; b = z - drop; tube([(x, y, z), (x, y, b + .14)], .008, 'cloth', rgb('#1C1A18'), 4); tube([(x, y, b + .16), (x, y, b + .06)], [.03, .035], 'metal', rgb(DARK), 8, caps=True)
    a = np.linspace(0, math.pi, 7); P = np.array([[(x + .048 * math.sin(t) * math.cos(u), y + .048 * math.sin(t) * math.sin(u), b + .05 * math.cos(t)) for u in np.linspace(0, 2 * math.pi, 9)[:-1]] for t in a]); grid(P, 'glow', rgb(col), small=True, wrap=True)
    if cage:
        for i in range(4): u = i * math.pi / 2 + .4; tube([(x + .035 * math.cos(u), y + .035 * math.sin(u), b + .1), (x + .078 * math.cos(u), y + .078 * math.sin(u), b + .02), (x + .07 * math.cos(u), y + .07 * math.sin(u), b - .06), (x, y, b - .1)], .004, 'metal', rgb(STEEL), 3)
    lamp((x, y, b - .02), col, power)
def lampline(pts, n, sag=.25, drop=.35, power=8.0, skip=()):
    pts = [np.array(p, float) for p in pts]
    for a, b in zip(pts, pts[1:]): wire(a, b, sag, .012, 8)
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        for k in range(n):
            t = (k + .5) / n; p = a + (b - a) * t; p[2] -= sag * 4 * t * (1 - t)
            if (i, k) not in skip: bulb(p, drop, power=power)
def flood(x, y, yaw, h=2.3, power=60, col='#DCE6F2', pit=.35):
    "two work lights on a stand"
    for i in range(3): u = yaw + i * 2.094; tube([(x, y, .75), (x + .55 * math.cos(u), y + .55 * math.sin(u), .02)], .016, 'metal', rgb(YELLOW), 5)
    tube([(x, y, .3), (x, y, h)], .022, 'metal', rgb(STEEL), 6); cbox((x, y, h), (.06, .8, .05), 'metal', rgb(YELLOW), (0, 0, yaw), .006, True); block(x - .2, x + .2, y - .2, y + .2)
    c, s = math.cos(yaw), math.sin(yaw)
    for q in (-.24, .24):
        p = np.array([x - s * q, y + c * q, h + .16]); cbox(p, (.12, .36, .26), 'metal', rgb(YELLOW), (0, pit, yaw), .02, True); f = np.array([c * math.cos(pit), s * math.cos(pit), -math.sin(pit)]); cbox(p + f * .063, (.008, .31, .21), 'glow', rgb(col), (0, pit, yaw), .002, True); lamp(p + f * .16, col, power, .13)
def rails(pts, r):
    "a narrow track with its sleepers"
    pts = np.array(pts, float); seg = np.linalg.norm(np.diff(pts, axis=0), axis=1); s = np.r_[0, np.cumsum(seg)]; n = int(s[-1] / .5); t = np.linspace(0, s[-1], n + 1); P = np.stack([np.interp(t, s, pts[:, i]) for i in (0, 1)], 1)
    for _ in range(6): P[1:-1] = (P[:-2] + P[1:-1] * 2 + P[2:]) / 4
    d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; q = np.stack([-d[:, 1], d[:, 0]], 1)
    for e in (-.32, .32):
        c = P + q * e
        for (o, z), (o2, z2) in (((-.028, .11), (.028, .11)), ((.028, .11), (.028, .075)), ((.028, .075), (.008, .06)), ((.008, .06), (.008, .02)), ((-.008, .02), (-.008, .06)), ((-.008, .06), (-.028, .075)), ((-.028, .075), (-.028, .11))):
            a = np.c_[c + q * o, np.full(len(c), z)]; b = np.c_[c + q * o2, np.full(len(c), z2)]; k = np.stack([a, b], 1); nn = np.cross(b - a, np.c_[d, np.zeros(len(d))]); nn = nn / (np.linalg.norm(nn, axis=1)[:, None] + 1e-9); grid(k, 'metal', rgb('#8A8683' if z == z2 else '#5B4A40'), np.stack([nn, nn], 1) * -1)
    for i in range(0, n, 1):
        if r.random() < .06: continue
        y = math.atan2(d[i, 1], d[i, 0]); cbox((P[i, 0], P[i, 1], .012), (.17, 1.0 + r.uniform(-.08, .1), .07), 'wood', rgb('#4E3E2E', r.uniform(.75, 1.15)), (0, 0, y + r.uniform(-.05, .05)), .012)
def cart(x, y, yaw, load, r, tip=0):
    "an ore tub. load: 'salt', 'scrap' or nothing"
    R = rot(0, 0, yaw) @ rot(tip, 0, 0); o = np.array([x, y, .46 if not tip else .7]); c = rgb(r.choice(RUST)); A = [(-.72, -.36), (.72, -.36), (.72, .36), (-.72, .36)]; B = [(-.92, -.5), (.92, -.5), (.92, .5), (-.92, .5)]
    a = np.array([(u, v, 0) for u, v in A]) @ R.T + o; b = np.array([(u, v, .78) for u, v in B]) @ R.T + o
    for i in range(4):
        j = (i + 1) % 4; q = np.array([[a[i], a[j], b[j]], [a[i], b[j], b[i]]]); n = np.cross(q[0, 1] - q[0, 0], q[0, 2] - q[0, 0]); q = q if n @ ((a[i] + a[j]) / 2 - a.mean(0)) > 0 else q[:, ::-1]; put('metal', q, c); inn = (q - o) * .97 + o + np.array([0, 0, .02]); put('metal', inn[:, ::-1], tuple(k * .7 for k in c)); tube([b[i], b[j]], .028, 'metal', c, 6); m0, m1 = (a[i] + a[j]) / 2, (b[i] + b[j]) / 2; tube([m0, m1], .022, 'metal', c, 5)
    put('metal', [[a[0], a[2], a[1]], [a[0], a[3], a[2]]], c); put('metal', np.array([[a[0], a[1], a[2]], [a[0], a[2], a[3]]]) + np.array([0, 0, .03]), c)
    for u in (-.5, .5):
        tube([o + R @ np.array([u, -.42, -.2]), o + R @ np.array([u, .42, -.2])], .03, 'metal', rgb(DARK), 6)
        for v in (-.32, .32): tube([o + R @ np.array([u, v - .03, -.2]), o + R @ np.array([u, v + .03, -.2])], .16, 'metal', rgb('#4A4440'), 14, caps=True)
    cbox(o + R @ np.array([0, 0, -.06]), (1.5, .5, .1), 'metal', rgb(DARK), (tip, 0, yaw), .01)
    if load and not tip:
        for _ in range(26 if load == 'salt' else 14):
            p = o + R @ np.array([r.uniform(-.72, .72), r.uniform(-.34, .34), r.uniform(.6, .82)])
            if load == 'salt': stone(p, r.uniform(.12, .24), r)
            else: scrap(p, r, .5)
    if not tip: turned(x, y, 1.9, 1.05, yaw)
def stone(p, s, r, col=None):
    g = np.random.default_rng(r.randrange(1 << 30)); q = g.normal(size=(11, 3)); q /= np.linalg.norm(q, axis=1)[:, None]; q *= g.uniform(.72, 1, (11, 1)) * np.array([1, r.uniform(.7, 1), r.uniform(.55, .9)]) * s; c = col or r.choice(['#DDD3CA', '#CDBDB3', '#C2A096', '#ABA5A1']); hull(q + np.asarray(p, float), 'salt', rgb(c, r.uniform(.8, 1.05)))
def heap(cx, cy, rad, h, n, r, col='#D8CEC5'):
    "loose salt, run out of a tub, with lumps on it"
    a = np.linspace(0, 2 * math.pi, 25)[:-1]; q = np.linspace(0, 1, 7); s = r.randrange(999); P = np.array([[(cx + rad * k * math.cos(u) * (1 + .3 * (noise2(np.array([u * 1.3 + 5]), np.array([k * 2 + 3]), s, 2)[0] - .5)), cy + rad * k * math.sin(u) * (1 + .3 * (noise2(np.array([u * 1.3 + 5]), np.array([k + 9]), s, 2)[0] - .5)), h * (1 - k) ** 1.15 * (.85 + .3 * noise2(np.array([u + 4]), np.array([k * 3]), s, 2)[0]) - .03) for u in a] for k in q]); grid(P, 'salt', rgb(col), wrap=True)
    for _ in range(n): u, k = r.uniform(0, 6.28), r.random() ** .6 * 1.12; stone((cx + rad * k * math.cos(u), cy + rad * k * math.sin(u), max(.03, h * max(0, 1 - k) ** 1.15)), r.uniform(.05, .2), r)
    turned(cx, cy, rad * 1.25, rad * 1.25, 0)
def scrap(p, r, s=1.0):
    k = r.random(); c = rgb(r.choice(RUST + [OLIVE, STEEL])); a = (r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(0, 6.3))
    if k < .5: cbox(p, (r.uniform(.3, 1.0) * s, r.uniform(.2, .6) * s, .03), 'metal', c, a, .004, True, .02, r)
    elif k < .8: R = rot(*a); L = r.uniform(.4, 1.2) * s; tube([np.asarray(p) + R @ np.array([-L / 2, 0, 0]), np.asarray(p) + R @ np.array([0, r.uniform(-.1, .1) * s, 0]), np.asarray(p) + R @ np.array([L / 2, 0, 0])], .03 * s + .01, 'metal', c, 7, caps=True)
    else: R = rot(*a); tube([np.asarray(p) + R @ np.array([0, 0, -.04 * s]), np.asarray(p) + R @ np.array([0, 0, .04 * s])], .22 * s, 'metal', c, 14, caps=True)
def pile(cx, cy, rad, h, n, r):
    for _ in range(n): u, k = r.uniform(0, 6.28), r.random() ** .7; scrap((cx + rad * k * math.cos(u), cy + rad * k * math.sin(u), .06 + h * (1 - k) * r.uniform(.5, 1)), r)
    turned(cx, cy, rad * 1.3, rad * 1.3, 0)

def wheel(o, R, x, y, z, rad, w, col, n=20):
    prof = [(-w / 2, .30), (-w / 2, .82), (-w / 2, 1), (w / 2, 1), (w / 2, .82), (w / 2 - .06, .78), (w / 2 - .09, .34), (w / 2, .30)]; a = np.arange(n) * 2 * math.pi / n
    P = np.array([[o + R @ np.array([x + rad * k * math.cos(u), y + e, z + rad * k * math.sin(u)]) for u in a] for e, k in prof])
    for i in range(len(prof) - 1): seg = P[i:i + 2]; d = np.cross(seg[1] - seg[0], np.roll(seg[0], -1, 0) - seg[0]); m = np.linalg.norm(d, axis=1).max(); mid = o + R @ np.array([x, y + (prof[i][0] + prof[i + 1][0]) / 2, z]); grid(seg, 'metal', rgb(col if i != 2 else '#2E2B29'), None, wrap=True) if m > 1e-9 else None
    tube([o + R @ np.array([x, y - w / 2 - .02, z]), o + R @ np.array([x, y + w / 2 + .03, z])], rad * .3, 'metal', rgb(col, .8), 12, caps=True)
def tank(x, y, yaw, r, turret=True, cutaway=False, tracks=(True, True), col=OLIVE, gun=True, z=0):
    "a dead tank: burnt, stripped, plates cut away. Its own shape, not any army's"
    R = rot(0, 0, yaw); o = np.array([x, y, z], float); c = rgb(col, .8); b = rgb(r.choice(RUST)); W2 = 1.05; at = lambda *p: o + R @ np.array(p, float)
    def slab(p, m='metal', k=None): hull([at(*q) for q in p], m, k or c, False)
    # the hull: a wedge nose, sides, a stepped deck
    if not cutaway: slab([(3.3, s * W2, 1.02) for s in (-1, 1)] + [(2.35, s * W2, 1.42) for s in (-1, 1)] + [(2.7, s * W2, .5) for s in (-1, 1)] + [(1.9, s * W2, .45) for s in (-1, 1)] + [(1.9, s * W2, 1.42) for s in (-1, 1)])
    else:
        for s in (-1, 1): slab([(1.9, s * W2, .45), (1.9, s * W2, 1.42), (1.9, s * (W2 - .09), .45), (1.9, s * (W2 - .09), 1.42), (2.6, s * W2, .55), (2.6, s * (W2 - .09), .55), (2.3, s * W2, 1.36), (2.3, s * (W2 - .09), 1.36)], k=b)
        for i in range(7): q = r.uniform(-.8, .8); tube([at(1.9, q, r.uniform(.6, 1.3)), at(2.2 + r.random() * .3, q + r.uniform(-.2, .2), r.uniform(.4, 1)), at(2.4 + r.random() * .3, q * .8, .15)], .018, 'cloth', rgb('#1E1B19'), 4)
        cbox(at(1.86, 0, .9), (.05, 1.9, .8), 'metal', rgb('#1A1715'), (0, 0, yaw), .01)
    slab([(x_, s * W2, z_) for s in (-1, 1) for x_, z_ in ((1.9, .45), (1.9, 1.42), (-3.0, .5), (-3.2, 1.0), (-3.0, 1.5), (1.0, 1.5))]); slab([(x_, s * 1.0, z_) for s in (-1, 1) for x_, z_ in ((-.9, 1.5), (-1.1, 1.72), (-2.9, 1.72), (-3.05, 1.5))])
    for i in range(5): cbox(at(-1.35 - i * .32, 0, 1.735), (.2, 1.5, .03), 'metal', rgb(DARK), (0, .25, yaw), .004)
    for s, on in zip((-1, 1), tracks):
        ys = s * 1.42; cbox(at(-.1, s * 1.42, 1.44), (6.3, .66, .035), 'metal', c if r.random() < .5 else b, (r.uniform(-.03, .03), r.uniform(-.01, .01), yaw), .006, jit=.02, rnd=r)
        for i in range(6): wheel(o, R, 2.05 - i * .86, ys, .42, .36, .42, col if r.random() < .6 else r.choice(RUST))
        wheel(o, R, 2.95, ys, .78, .30, .4, RUST[0]); wheel(o, R, -2.95, ys, .74, .32, .4, RUST[1])
        for i in range(3): wheel(o, R, 1.3 - i * 1.3, ys, 1.08, .13, .3, RUST[1], 12)
        for i in range(3 if s > 0 else 2): cbox(at(1.6 - i * 1.7, s * 1.77, 1.12), (1.5, .03, .55), 'metal', c if r.random() < .6 else b, (r.uniform(-.05, .05), 0, yaw + r.uniform(-.02, .02)), .006, jit=.02, rnd=r) if r.random() < .75 else None
        if on:
            L = [(2.95 + .34 * math.cos(u), .78 + .34 * math.sin(u)) for u in np.linspace(-.7, math.pi / 2, 6)] + [(q, 1.13 + .02 * math.sin(q * 9)) for q in np.linspace(2.6, -2.6, 24)] + [(-2.95 + .36 * math.cos(u), .74 + .36 * math.sin(u)) for u in np.linspace(math.pi / 2, math.pi + .75, 6)] + [(q, .05) for q in np.linspace(-2.45, 2.2, 22)] + [(2.95 + .34 * math.cos(-.7), .78 + .34 * math.sin(-.7))]
            L = np.array(L); g = np.r_[0, np.cumsum(np.linalg.norm(np.diff(L, axis=0), axis=1))]; n = int(g[-1] / .165); t = np.linspace(0, g[-1], n + 1)[:-1]; P = np.stack([np.interp(t, g, L[:, k]) for k in (0, 1)], 1); d = np.roll(P, -1, 0) - np.roll(P, 1, 0)
            for (px, pz), (dx, dz) in zip(P, d): cbox(at(px, ys, pz), (.145, .5, .045), 'metal', rgb('#4A3A30', r.uniform(.8, 1.2)), (0, -math.atan2(dz, dx), yaw), .008)
        else:
            for i in range(24): cbox(at(2.6 - i * .165, ys + s * .75 + .08 * math.sin(i * .5), .035), (.145, .5, .045), 'metal', rgb('#4A3A30', r.uniform(.8, 1.2)), (0, 0, yaw + .05 * math.cos(i * .5)), .008)
    if turret: dome(at(.35, 0, 1.5), yaw + .35, r, col, gun)
    else: tube([at(.35, 0, 1.46), at(.35, 0, 1.53)], .98, 'metal', b, 28); tube([at(.35, 0, 1.50), at(.35, 0, 1.51)], .86, 'metal', rgb('#141210'), 28, caps=True)
    turned(x, y, 6.6, 3.5, yaw)
def dome(p, yaw, r, col=OLIVE, gun=True, R=None):
    "a turret, round and low, with its hatches and the gun"
    R = rot(0, 0, yaw) if R is None else R; p = np.asarray(p, float); at = lambda *q: p + R @ np.array(q, float); a = np.arange(26) * 2 * math.pi / 26; prof = [(1.0, 0), (1.22, .10), (1.27, .26), (1.10, .52), (.78, .72), (.36, .80), (.02, .82)]
    P = np.array([[at(k * math.cos(u) * (1.22 if math.cos(u) > 0 else 1.08), k * math.sin(u), h) for u in a] for k, h in prof]); C = np.array([[rgb(col, .62 + .3 * h + .12 * math.sin(u * 3)) for u in a] for k, h in prof]); grid(P[::-1], 'metal', C[::-1], wrap=True)
    for s in (-.42, .42): tube([at(-.15, s, .70), at(-.15, s, .84)], [.30, .27], 'metal', rgb(col, .7), 16, caps=True)
    cbox(at(1.38, 0, .34), (.5, .62, .42), 'metal', rgb(col, .7), tuple(np.array([0, 0, yaw])), .06) if abs(R[2, 2]) > .95 else None
    if gun: tube([at(1.4, 0, .36), at(2.9, 0, .42), at(2.95, 0, .42), at(3.5, 0, .44), at(3.55, 0, .44), at(5.3, 0, .52)], [.12, .105, .15, .15, .095, .085], 'metal', rgb(col, .7), 14, caps=True)
    for q in range(5): u = 2.3 + q * .42; cbox(at(1.3 * math.cos(u), 1.25 * math.sin(u), .3), (.3, .16, .24), 'metal', rgb(r.choice(RUST + [OLIVE])), (0, 0, yaw + u), .02)

def bunk(x, y, yaw, r):
    "three high, welded from pipe"
    R = rot(0, 0, yaw); at = lambda *q: np.array([x, y, 0]) + R @ np.array(q, float); c = rgb(r.choice(['#5A5F5C', '#66554A', '#4E5652']))
    for u in (-.98, .98):
        for v in (-.42, .42): tube([at(u, v, 0), at(u, v, 2.35)], .022, 'metal', c, 6)
        for z in (.4, 1.15, 1.9, 2.3): tube([at(u, -.42, z), at(u, .42, z)], .016, 'metal', c, 5)
    for i, z in enumerate((.4, 1.15, 1.9)):
        for v in (-.42, .42): tube([at(-.98, v, z), at(.98, v, z)], .02, 'metal', c, 6)
        g = np.linspace(-.96, .96, 15); h = np.linspace(-.40, .40, 7); s = r.randrange(999); X, Y = np.meshgrid(g, h, indexing='ij'); Z = z + .03 + .10 * (np.clip(1 - np.abs(Y / .41) ** 5, 0, 1) * np.clip(1 - np.abs(X / .975) ** 12, 0, 1)) + .03 * noise2(X * 3 + 9, Y * 4 + 9, s, 3); grid(np.stack([X, Y, Z], -1) @ R.T + np.array([x, y, 0]), 'cloth', rgb(r.choice(['#7D7566', '#6B675C', '#8A8272'])))
        if r.random() < .8:      # a blanket, thrown back
            b = r.uniform(-.6, .1); g = np.linspace(b, .97, 14); h = np.linspace(-.52, .50, 13); X, Y = np.meshgrid(g, h, indexing='ij'); f = noise2(X * 5 + 3, Y * 5 + 3, s + 1, 3); Z = z + .15 + .09 * f; e = np.maximum(np.abs(Y) - .41, 0); Z = Z - e * 2.4; grid(np.stack([X, np.clip(Y, -.455, .455), Z], -1) @ R.T + np.array([x, y, 0]), 'cloth', rgb(r.choice(['#4B5359', '#5C4A3E', '#59604B', '#6A3E36'])), both=True)
        if r.random() < .8: hull([at(-.78 + dx * .16, dy * .28, z + .14 + dz * .06) for dx in (-1, 1) for dy in (-1, 1) for dz in (-1, .6)] + [at(-.78, 0, z + .24)], 'cloth', rgb('#8E877A'))
    for i in range(3): tube([at(1.0, -.2, .6 + i * .5), at(1.0, .2, .6 + i * .5)], .014, 'metal', c, 5)
    turned(x, y, 2.05, .95, yaw)
def table(x, y, yaw, l, r, w=.8):
    R = rot(0, 0, yaw); at = lambda *q: np.array([x, y, 0]) + R @ np.array(q, float)
    for i in range(4): cbox(at(0, -w / 2 + (i + .5) * w / 4, .75), (l, w / 4 - .01, .04), 'wood', rgb('#6B563C', r.uniform(.75, 1.1)), (0, 0, yaw), .006, jit=.004, rnd=r)
    for u in (-l / 2 + .15, l / 2 - .15): cbox(at(u, 0, .36), (.06, w - .1, .72), 'timber', rgb('#574630'), (0, 0, yaw), .01)
    turned(x, y, l, w, yaw)
def bench(x, y, yaw, l, r): cbox((x, y, .44), (l, .28, .045), 'wood', rgb('#64513A', r.uniform(.8, 1.1)), (0, 0, yaw), .008); R = rot(0, 0, yaw); [cbox(np.array([x, y, .21]) + R @ np.array([u, 0, 0]), (.05, .24, .42), 'timber', rgb('#54442F'), (0, 0, yaw), .008) for u in (-l / 2 + .2, l / 2 - .2)]; turned(x, y, l, .28, yaw)
def tin(x, y, z, r): tube([(x, y, z), (x, y, z + .055)], [.05, .055], 'metal', rgb('#8E8F8D', r.uniform(.6, 1)), 10); tube([(x, y, z + .01), (x, y, z + .012)], .05, 'metal', rgb('#4A3A2C'), 10, caps=True)
def drum(x, y, col, r): tube([(x, y, 0), (x, y, .28), (x, y, .30), (x, y, .33), (x, y, .58), (x, y, .60), (x, y, .63), (x, y, .88)], [.29, .29, .305, .29, .29, .305, .29, .29], 'metal', rgb(col, r.uniform(.8, 1.1)), 18, small=False); tube([(x, y, .86), (x, y, .865)], .285, 'metal', rgb(col, .7), 18, caps=True); block(x - .27, x + .27, y - .27, y + .27)
def bottle(x, y, h, col, lean=(0, 0)): p = lambda z: (x + lean[0] * z, y + lean[1] * z, z); tube([p(0), p(h * .82), p(h * .9), p(h * .95), p(h)], [.115, .115, .08, .035, .035], 'metal', rgb(col), 14, small=False, caps=True); block(x - .12, x + .12, y - .12, y + .12)
DIG = {'0': '1110111', '1': '0010010', '2': '1011101', '3': '1011011', '4': '0111010', '5': '1101011', '6': '1101111', '7': '1010010', '8': '1111111', '9': '1111011'}
def number(txt, O, U, h, col, w=.16):
    "stencilled figures, painted on"
    O, U = np.array(O, float), np.array(U, float); V = np.array([0, 0, 1.]); n = np.cross(U, V); b = h * .56
    for i, ch in enumerate(txt):
        x0 = i * h * .78; S = [(0, h, b, h), (0, h / 2, 0, h), (b, h / 2, b, h), (0, h / 2, b, h / 2), (0, 0, 0, h / 2), (b, 0, b, h / 2), (0, 0, b, 0)]
        for on, (a, c, d, e) in zip(DIG[ch], S):
            if on == '0': continue
            t = h * w / 2; g = .012 * h * 4; q = [(a - t, c - t + (g if d == a else 0)), (d + t, c - t + (g if d == a else 0)), (d + t, e + t - (g if d == a else 0)), (a - t, e + t - (g if d == a else 0))]; P = [O + U * (x0 + u) + V * v + n * .012 for u, v in q]; put('cloth', [[P[0], P[1], P[2]], [P[0], P[2], P[3]]], rgb(col), small=True)
def duct(pts, rad, r):
    "a canvas air pipe, ringed, slung from the roof"
    pts = np.array(pts, float); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]; n = int(s[-1] / .3); t = np.linspace(0, s[-1], n + 1); P = np.stack([np.interp(t, s, pts[:, i]) for i in range(3)], 1); P[:, 2] -= .07 * np.abs(np.sin(t * math.pi / 2.4)); q = np.where(np.arange(n + 1) % 2 == 0, rad, rad * .9); tube(P, q, 'cloth', rgb('#7C704A'), 12, small=False)
    for i in range(0, n, 8): tube([P[i] + (0, 0, rad), P[i] + (0, 0, rad + 1.6)], .008, 'metal', rgb(DARK), 3)

def furnish():
    r = random.Random(41)
    # ---- the hall where tanks are taken apart
    tank(52, 58.2, .18, r, turret=False, cutaway=True); tank(71.5, 41.2, math.pi - .28, r, tracks=(True, False)); tank(74, 59.2, 1.35, r, turret=False, tracks=(False, False), col='#6A5F4A')
    dome((61.2, 55.6, 5.4), 0, r, gun=True, R=rot(.10, .12, 2.4))      # hanging from the crane
    pile(47.5, 38.2, 2.3, 1.1, 90, r); pile(81, 50.2, 1.7, .9, 55, r); pile(63.5, 62.6, 1.6, .8, 45, r)
    dome((60.4, 38.0, .1), 1.0, r, col='#5E503C', gun=False, R=rot(.05, .16, 1.0)); turned(60.4, 38.0, 2.5, 2.5, 0)
    # the crane: two runways, a bridge, the hook
    for y in (52.7, 63.6):
        beam((42.5, y, 9.2), (81.5, y, 9.2), .3, .42, col='#7A6030')
        for x in (44.5, 53, 61.5, 70, 79):
            if hollow(np.array([[x, y, 6.0]]))[0] > -.4 or math.hypot(x - 69.5, y - 51) < 3.6: continue
            beam((x, y, 0), (x, y, 9.0), .26, .26, col='#6A5A48'); cbox((x, y, .03), (.6, .6, .06), 'metal', rgb(DARK), ch=.01); block(x - .2, x + .2, y - .2, y + .2)
    for x in (60.4, 62.0): beam((x, 52.4, 9.65), (x, 63.9, 9.65), .24, .44, col=YELLOW)
    cbox((61.2, 55.6, 9.95), (2.1, 1.1, .5), 'metal', rgb(YELLOW), ch=.04); tube([(60.7, 55.6, 9.7), (60.7, 55.6, 9.75)], .3, 'metal', rgb(DARK), 14)
    for q in (-.12, .12): tube([(61.2 + q, 55.6, 9.7), (61.2 + q, 55.6, 7.6)], .012, 'metal', rgb(DARK), 4)
    cbox((61.2, 55.6, 7.45), (.42, .2, .36), 'metal', rgb(YELLOW), ch=.05); 
    for u in range(3): a = u * 2.094 + .3; wire((61.2, 55.6, 7.25), (61.2 + 1.05 * math.cos(a), 55.6 + 1.05 * math.sin(a), 5.95), 0, .018, 2)
    flood(46.3, 55.0, .55, power=90); flood(66.3, 44.6, -.75, power=90); flood(78.0, 55.8, 2.5, power=80); flood(57.6, 41.6, 2.6, power=60, col='#FFE0B4')
    lampline([(41.5, 47.0, 6.2), (51.8, 47.2, 7.6), (58, 45.5, 8.2), (66.6, 50, 7.6), (74, 48, 7.8), (82.5, 43.5, 6.0)], 2, .5, .4, 14)
    for x, y in ((49.3, 60.8), (55.6, 55.2), (69.0, 44.0)): bottle(x, y, 1.45, '#6E2E26'); bottle(x + .28, y + .05, 1.45, '#3E5A6A'); tube([(x, y, 1.4), (x + .5, y - .4, .3), (x + 1.0, y - .9, .02), (x + 1.6, y - .4, .02), (x + 2.2, y - .9, .02)], .012, 'cloth', rgb('#6E2A22'), 5)
    for i in range(11): drum(42.0 + (i % 4) * .62 + r.uniform(-.05, .05), 61.6 + (i // 4) * .62, r.choice(['#5B4A3A', '#2F4A52', '#6E4630', '#4A4A46']), r)
    # ---- tracks and tubs
    rails([(10, 50.4), (24, 50.2), (36, 50.0), (45, 50.4), (57, 51.4), (64, 47.3), (72, 45.4), (80, 43.6), (90, 43.0), (93.4, 41), (94.3, 34), (94, 24), (91, 20.8), (80, 20.4), (60, 20.2), (36, 20.0)], r); rails([(57, 51.4), (57.4, 58), (56.8, 66), (56.8, 74), (56.4, 80)], r)
    spots['tub'] = [(30.0, 50.1, 0), (57.0, 69.5, math.pi / 2), (86.5, 43.2, 0), (72, 20.3, 0)]
    cart(20.6, 50.25, 0, 'salt', r); cart(18.6, 50.3, .02, 'salt', r); cart(94.25, 31, math.pi / 2, 'scrap', r); cart(94.2, 28.8, math.pi / 2, 'salt', r); cart(52.0, 20.15, 0, 'scrap', r); cart(88.6, 45.2, .5, None, r, tip=1.35); cart(70, 13.6, 1.2, None, r); cart(74.4, 14.6, .4, 'salt', r)
    heap(72.6, 11.6, 1.7, 1.3, 60, r); heap(67.6, 12.0, 1.2, .8, 40, r); heap(42.6, 43.2, 1.3, .8, 40, r); heap(82, 63, 1.6, 1.2, 50, r)
    # ---- the main tunnel, the lift up to daylight
    for x in (20.5, 25.0, 34.4, 38.6): frame(x, 49.2, math.pi / 2, 5.6, 3.9, r)
    lampline([(18, 47.6, 4.0), (25, 47.7, 3.9), (34.4, 47.8, 3.9), (41, 47.6, 4.6)], 2, .2, .3, 9); duct([(17, 51.6, 4.1), (30, 51.6, 3.75), (42, 51.6, 4.2), (50, 60, 8.0)], .32, r)
    lx, ly = 7.2, 49.6
    for u in (-1.5, 1.5):
        for v in (-1.7, 1.7): beam((lx + u, ly + v, 0), (lx + u, ly + v, 9.6), .2, .2, col='#5E564A'); block(lx + u - .12, lx + u + .12, ly + v - .12, ly + v + .12)
    for z in (2.7, 5.2, 7.7):
        for v in (-1.7, 1.7): beam((lx - 1.5, ly + v, z), (lx + 1.5, ly + v, z), .12, .14, col='#5E564A'); tube([(lx - 1.5, ly + v, z), (lx + 1.5, ly + v, z + 2.4)], .02, 'metal', rgb('#5E564A'), 5)
        for u in (-1.5, 1.5): beam((lx + u, ly - 1.7, z), (lx + u, ly + 1.7, z), .12, .14, col='#5E564A')
    spots['cage'] = (lx, ly, 0); cbox((lx, ly, .05), (2.7, 3.1, .1), 'metal', rgb('#4C4844'), ch=.01); cbox((lx, ly, 2.5), (2.7, 3.1, .08), 'metal', rgb(YELLOW, .8), ch=.01)
    for i in range(12): tube([(lx - 1.32, ly - 1.5 + i * .273, .1), (lx - 1.32, ly - 1.5 + i * .273, 2.5)], .014, 'metal', rgb(YELLOW, .7), 5)
    for v in (-1.52, 1.52):
        for i in range(11): tube([(lx - 1.3 + i * .26, ly + v, .1), (lx - 1.3 + i * .26, ly + v, 2.5)], .014, 'metal', rgb(YELLOW, .7), 5)
    block(lx - 1.45, lx - 1.2, ly - 1.6, ly + 1.6); block(lx - 1.4, lx + 1.4, ly - 1.62, ly - 1.42); block(lx - 1.4, lx + 1.4, ly + 1.42, ly + 1.62); bulb((lx, ly, 2.46), .25, power=7); wire((lx, ly, 2.6), (lx, ly, 9.6), 0, .025, 2)
    flood(13.4, 44.4, 2.6, power=45, col='#FFE4BE'); drum(5.0, 44.6, '#6E4630', r); drum(5.7, 44.5, '#2F4A52', r); [K.bag((14.9 + (i % 5) * .5 + (i // 5 % 2) * .22, 46.6, .09 + (i // 5) * .15), 0, rgb('#8A7C60', r.uniform(.85, 1.1)), i) for i in range(28)]; block(14.6, 17.4, 46.4, 46.85)
    # ---- where you sleep
    n = 0
    for y in (16.6, 25.6, 28.4, 31.2, 34.0, 36.8, 39.6):
        for x, s in ((24.5, 1), (31.6, -1)):
            if x > 30 and y < 23 or x < 26 and y < 26: continue
            bunk(x, y, math.pi / 2 if s > 0 else -math.pi / 2, r); n += 1
    spots['bunk'] = (30.4, 34.0, 0); lampline([(28, 15.5, 4.0), (28, 24, 4.0), (28, 33, 4.0), (28, 42, 4.0)], 1, .15, .5, 5)
    gx = 28.0      # bars across the end, with a gate
    for i in range(33):
        x = 23.0 + i * .31
        if not 27.0 < x < 29.0: tube([(x, 43.6, 0), (x, 43.6, 3.9)], .018, 'metal', rgb('#4C4A48'), 6)
    for z in (.12, 1.3, 2.4): [cbox(((a + b) / 2, 43.6, z), (b - a, .05, .08), 'metal', rgb('#4C4A48'), ch=.008) for a, b in ((22.6, 27.0), (29.0, 33.4))]
    for x in (27.0, 29.0): cbox((x, 43.6, 1.6), (.1, .1, 3.2), 'metal', rgb('#5E564A'), ch=.01)
    cbox((28, 43.6, 2.5), (2, .08, .1), 'metal', rgb('#5E564A'), ch=.01); block(22.4, 27.05, 43.5, 43.7); block(28.95, 33.6, 43.5, 43.7); spots['gate'] = (28, 43.6, 0)
    # ---- where you eat
    for y in (20.2, 23.2, 26.4): table(12.4, y, 0, 3.6, r); bench(12.4, y - .72, 0, 3.4, r); bench(12.4, y + .72, 0, 3.4, r); [tin(12.4 + r.uniform(-1.6, 1.6), y + r.uniform(-.28, .28), .77, r) for _ in range(7)]
    cbox((8.2, 28.9, .5), (2.4, .8, 1.0), 'metal', rgb('#6A6864'), ch=.02); [tube([(7.6 + i * .9, 28.9, 1.0), (7.6 + i * .9, 28.9, 1.42)], .3, 'metal', rgb('#77756F'), 18, small=False, caps=True) for i in (0, 1)]; block(7, 9.4, 28.5, 29.3); drum(17.6, 28.6, '#2F4A52', r); drum(18.0, 19.2, '#5B4A3A', r)
    lampline([(8, 24.6, 3.7), (18.6, 24.4, 3.7)], 2, .2, .4, 8)
    # ---- the salt works: a furnace, a crucible, Ines's bench
    fx, fy = 50.6, 81.6
    for k in range(9):      # brick courses round the fire
        z = .11 + k * .22; rad = 1.55 - .02 * k; m = 22
        for i in range(m):
            u = (i + .5 * (k % 2)) * 2 * math.pi / m; d = (u + .9 + math.pi) % (2 * math.pi) - math.pi
            if abs(d) < .34 and k < 5: continue
            cbox((fx + rad * math.cos(u), fy + rad * math.sin(u), z), (.26, .42, .2), 'brick', rgb('#8A4E38', r.uniform(.6, 1.1)), (0, 0, u), .015, jit=.006, rnd=r)
    tube([(fx, fy, 1.7), (fx, fy, 1.75)], 1.42, 'brick', rgb('#6B4232'), 24, caps=True); tube([(fx, fy, 1.76), (fx, fy, 1.9), (fx, fy, 2.35), (fx, fy, 2.40)], [.5, .74, .82, .74], 'metal', rgb('#4A3A34'), 22, small=False); tube([(fx, fy, 2.27), (fx, fy, 2.28)], .74, 'glow', rgb('#FFB058'), 20, caps=True); lamp((fx, fy, 2.62), '#FF9238', 55, .5); lamp((fx + 1.2 * math.cos(-.9), fy + 1.2 * math.sin(-.9), .55), '#FF7A28', 26, .3); cbox((fx + 1.05 * math.cos(-.9), fy + 1.05 * math.sin(-.9), .45), (.1, .8, .8), 'glow', rgb('#FF8A34'), (0, 0, -.9), .02); turned(fx, fy, 3.0, 3.0, 0)
    a = np.arange(20) * 2 * math.pi / 20; grid(np.array([[(fx + q * math.cos(u), fy + q * math.sin(u), z) for u in a] for q, z in ((1.6, 3.3), (1.55, 3.45), (.45, 4.6), (.4, 7.4))]), 'metal', rgb('#6A5444'), wrap=True, both=True)
    spots['crucible'] = (fx, fy, 2.3); spots['ines'] = (59.6, 83.0, math.pi / 2); table(59.6, 84.4, 0, 3.2, r, .95); bulb((59.6, 84.0, 4.6), 2.5, power=13)
    for i in range(6): cbox((58.4 + i * .42 + r.uniform(-.1, .1), 84.4 + r.uniform(-.25, .25), .785 + i * .0015), (.21, .297, .002), 'cloth', rgb('#CFC6B0', r.uniform(.8, 1)), (0, 0, r.uniform(-.8, .8)), .0005, True)
    for i in range(5): x = 60.6 + i * .13; tube([(x, 84.7, .77), (x, 84.7, .87 + .02 * i)], .035, 'glow' if i == 2 else 'metal', rgb('#FFAA50') if i == 2 else rgb('#9A9A94'), 10, caps=True)
    for x, y in ((63.6, 74.4), (64.2, 75.1), (63.4, 75.6)): heap(x, y, .8, .6, 16, r)
    for i in range(5): bottle(48.7 + i * .27, 75.0, 1.45, ['#6E2E26', '#3E5A6A', '#7A7A74'][i % 3])
    [tube([(48.2, 84.8 - i * .35, 0), (48.2, 84.8 - i * .35, 3.2 + i * .3), (50.0, 82.2, 3.6 + i * .3)], .05, 'metal', rgb('#6A5444'), 8, small=False) for i in range(3)]; lampline([(56.8, 63, 4.0), (56.8, 73, 4.0)], 2, .2, .3, 8); lampline([(56, 74, 6.0), (63, 82, 5.6)], 2, .3, .8, 8)
    # ---- the steel door nobody opens, and the old workings behind it
    for y in (77.75, 80.25): cbox((66.6, y, 1.35), (.5, .22, 2.9), 'metal', rgb('#5E564A'), ch=.02); block(66.35, 66.85, y - .5, y + .11) if y < 79 else block(66.35, 66.85, y - .11, y + .5)
    cbox((66.6, 79, 2.75), (.5, 2.72, .3), 'metal', rgb('#5E564A'), ch=.02); spots['door'] = (66.6, 79, 0); r2 = random.Random(9)
    for x in (69.6, 72.6): frame(x, 79, math.pi / 2, 2.3, 2.35, r2)
    table(85.5, 84.6, -.05, 4.2, r2, 1.0); table(91.0, 79.5, math.pi / 2 + .1, 2.8, r2, .9)
    for i in range(16): scrap((83.8 + r2.random() * 3.4, 84.5 + r2.uniform(-.3, .3), .8), r2, .25)
    spots['stand'] = (83.5, 78.0, math.pi); beam((82.2, 78.9, 0), (82.2, 78.9, 3.3), .14, .14, col='#6A5A48'); beam((84.8, 78.9, 0), (84.8, 78.9, 3.3), .14, .14, col='#6A5A48'); beam((82.0, 78.9, 3.35), (85.0, 78.9, 3.35), .14, .16, col='#6A5A48'); [block(x - .1, x + .1, 78.8, 79.0) for x in (82.2, 84.8)]
    for x in (82.9, 84.1): [tube([(x + .03 * math.cos(j * 1.57), 78.9 + .03 * math.sin(j * 1.57), 3.3 - j * .06), (x - .03 * math.cos(j * 1.57), 78.9 - .03 * math.sin(j * 1.57), 3.24 - j * .06)], .012, 'metal', rgb('#6E6A66'), 5) for j in range(16)]
    bulb((83.5, 77.4, 5.4), 2.2, power=16); bulb((85.5, 84.2, 4.6), 2.6, power=9); pile(77.8, 85, 1.4, .7, 34, r2); pile(90.6, 73.4, 1.3, .6, 26, r2); heap(78.0, 73.0, 1.8, 1.3, 46, r2); bottle(88.2, 84.9, 1.45, '#6E2E26'); bottle(88.5, 84.9, 1.45, '#3E5A6A'); drum(80.6, 85.4, '#5B4A3A', r2)
    for i in range(14): u, k = r2.uniform(0, 6.28), r2.uniform(5.5, 8.5); stone((84.5 + k * math.cos(u) * 1.05, 79 + k * math.sin(u) * .9, .1), r2.uniform(.2, .55), r2)
    # ---- the way round the back
    for x in (40, 47.4, 60, 67, 80, 87): frame(x, 19.8, math.pi / 2, 4.7, 3.2, r)
    for y in (27, 33, 38.5): frame(93.8, y, 0, 5.2, 3.4, r)
    lampline([(35, 21.6, 3.5), (47.4, 21.6, 3.4), (60, 21.6, 3.4), (72, 21.6, 3.5), (87, 21.6, 3.4)], 1, .3, .3, 6, skip=((1, 0),)); lampline([(91.8, 24, 3.6), (91.8, 33, 3.6), (90, 41, 3.8), (84, 42, 4.0)], 1, .3, .3, 6, skip=((1, 0),)); bulb((71, 13.5, 4.1), .8, power=6)
    # ---- the guards' room
    table(51.6, 29.6, 0, 2.2, r); cbox((48.0, 30.6, .95), (1.6, .5, 1.9), 'metal', rgb('#4F5A52'), ch=.02); block(47.2, 48.8, 30.3, 30.9); cbox((54.9, 28.4, .4), (.7, 2.0, .3), 'cloth', rgb('#59604B'), ch=.08); cbox((54.9, 28.4, .15), (.75, 2.05, .3), 'metal', rgb(STEEL), ch=.02); block(54.5, 55.3, 27.4, 29.4); bulb((51, 28.2, 3.15), .5, power=11, col='#FFE0B8')
    for i in range(6): cbox((47.45 + i * .22, 30.33, 1.0), (.012, .01, 1.7), 'metal', rgb(DARK), ch=.002, small=True)
    # grit and lumps along the walls everywhere
    g = np.random.default_rng(5); c = np.stack([g.uniform(2, W - 2, 9000), g.uniform(8, D - 2, 9000), np.full(9000, .3)], 1); d = hollow(c); c = c[(d < -.12) & (d > -.75)]
    for p in c[:900]: stone((p[0], p[1], .02), r.uniform(.04, .15) if r.random() < .85 else r.uniform(.2, .42), r)

def pick(p, yaw, r, lean=.25):
    "a pickaxe stood against something"
    p = np.array(p, float); d = np.array([math.cos(yaw) * lean, math.sin(yaw) * lean, 1.]); d /= np.linalg.norm(d); e = p + d * .92; q = np.array([-math.sin(yaw), math.cos(yaw), 0]); tube([p, e], .019, 'timber', rgb('#8A6A48', r.uniform(.7, 1.1)), 6, caps=True); t = np.linspace(-1, 1, 9)[:, None]; tube(e + q * t * .33 - d * .10 * t * t, .021 * (1 - .75 * np.abs(t[:, 0]) ** 1.5), 'metal', rgb('#6E6A66'), 5)
def shovel(p, yaw, r): p = np.array(p, float); d = np.array([math.cos(yaw) * .22, math.sin(yaw) * .22, 1.]); d /= np.linalg.norm(d); tube([p + d * .3, p + d * 1.35], .017, 'timber', rgb('#8A6A48', r.uniform(.7, 1.1)), 6, caps=True); q = np.array([-math.sin(yaw), math.cos(yaw), 0]); n = np.cross(q, d); grid(np.array([[p + d * v + q * u * (.13 if v > .06 else .07) + n * .03 * (u * u) for u in np.linspace(-1, 1, 6)] for v in (0, .08, .2, .31)]), 'metal', rgb('#6E6A66'), both=True, small=True)
def helmet(p, col, r): a = np.arange(14) * 2 * math.pi / 14; p = np.array(p, float); grid(np.array([[p + np.array([k * math.cos(u) * 1.15, k * math.sin(u), z]) for u in a] for k, z in ((.155, 0), (.125, .015), (.122, .05), (.095, .10), (.045, .127), (.004, .132))])[::-1], 'metal', rgb(col, r.uniform(.6, 1)), wrap=True, small=True)
def bucket(x, y, r, z=0): col = rgb(r.choice(['#6E6A66', '#5B4A3A', '#3E5A6A'])); tube([(x, y, z), (x, y, z + .30)], [.12, .155], 'metal', col, 14, caps=False); tube([(x, y, z + .02), (x, y, z + .021)], .12, 'metal', col, 14, caps=True); a = np.linspace(0, math.pi, 9); tube([(x + .155 * math.cos(u), y, z + .30 - .10 * math.sin(u)) for u in a], .005, 'metal', rgb(DARK), 4); grid(np.array([[(x + k * math.cos(u), y + k * math.sin(u), z + h) for u in np.arange(14) * 2 * math.pi / 14] for k, h in ((.15, .30), (.116, .03))]), 'metal', tuple(c * .6 for c in col), wrap=True, small=True)
def shelf(x, y, yaw, w, r, things=14):
    R = rot(0, 0, yaw); at = lambda *q: np.array([x, y, 0]) + R @ np.array(q, float)
    for u in (-w / 2, w / 2):
        for v in (-.2, .2): cbox(at(u, v, 1.0), (.05, .05, 2.0), 'metal', rgb('#55584F'), (0, 0, yaw), .006)
    for z in (.3, .85, 1.4, 1.95):
        cbox(at(0, 0, z), (w + .05, .46, .03), 'wood', rgb('#6A563E', r.uniform(.8, 1.1)), (0, 0, yaw), .005)
        for _ in range(things // 4): q = at(r.uniform(-w / 2 + .15, w / 2 - .15), r.uniform(-.1, .1), z + .09); k = r.random(); scrap(q, r, .32) if k < .55 else tube([q - (0, 0, .07), q + (0, 0, r.uniform(.05, .16))], r.uniform(.05, .10), 'metal', rgb(r.choice(['#6E2E26', '#3E5A6A', '#8E8B80', '#5B4A3A'])), 12, caps=True)
    turned(x, y, w + .1, .5, yaw)
def icicles(n, r):
    "salt that dripped and set, along the roofs"
    g = np.random.default_rng(17); c = np.stack([g.uniform(3, W - 3, 5000), g.uniform(9, D - 3, 5000)], 1); z = np.arange(2.2, 14, .25); f = np.stack([hollow(np.c_[c, np.full(len(c), h)]) for h in z], 1); air = f[:, 0] < -.4; top = np.where((f > 0).any(1), z[(f > 0).argmax(1)], 0); k = 0
    drift = noise2(c[:, 0] * .13, c[:, 1] * .13, 91, 2)
    for (x, y), a, h, q in zip(c, air, top, drift):
        if not a or h < 3 or q < .53 or 46 < x < 56 and 24 < y < 32: continue
        for _ in range(r.randint(2, 6)): u, v = x + r.gauss(0, .22), y + r.gauss(0, .22); L = r.uniform(.12, .55) * (1.5 if h > 6 else 1); s = r.uniform(.018, .05); tube([(u, v, h + .2), (u, v, h - L * .4), (u + r.uniform(-.02, .02), v, h - L)], [s * 1.8, s, .003], 'salt', rgb('#F0E8DF'), 6)
        k += 1
        if k > n: break
def plate(txt, c, yaw, h, r, col='#C9A23A', ink='#1E1A16'):
    "a steel sign: its level, or who sleeps here"
    U = np.array([math.cos(yaw), math.sin(yaw), 0]); w = len(txt) * h * .78 + h * .35; cbox(c, (w, .02, h * 1.4), 'metal', rgb(col, .8), (0, r.uniform(-.03, .03), yaw), .003); n = np.cross(U, [0, 0, 1.]); number(txt, np.array(c) - U * (w / 2 - h * .30) + n * .012 - np.array([0, 0, h / 2]), U, h, ink)
def dress():
    r = random.Random(77); icicles(170, r)
    # signs: which level this is, on both hands of the way in; the numbers over the beds
    plate('9', (20.5, 49.2, 3.5), -math.pi / 2, .62, r); plate('9', (38.6, 49.2, 3.5), -math.pi / 2, .62, r); plate('9', (40.2, 49.2, 4.2), math.pi / 2, .7, r); plate('09', (93.8, 38.4, 3.1), 0, .45, r)
    for i, y in enumerate((25.6, 28.4, 31.2, 34.0, 36.8, 39.6)): plate(str(12 + i * 3) if i != 3 else '41', (31.04, y, 2.2), -math.pi / 2, .16, r, '#8E8B80')
    # tools down where they were dropped
    for x, y, a in ((19.7, 47.3, 1.2), (25.4, 47.0, 1.4), (34.0, 46.9, 1.9), (66.2, 13.9, .4), (77.0, 17.6, 2.8), (96.0, 30.2, 0), (92.0, 26.0, 3.1)): pick((x, y, 0), a, r) if r.random() < .6 else shovel((x, y, 0), a, r)
    for x, y in ((47.0, 51.2), (59.5, 47.0), (75.0, 46.6), (16.0, 56.0), (31.5, 24.4), (24.6, 18.0), (18.2, 26.0), (53.0, 74.0), (62.2, 76.8), (87.8, 82.0), (79.0, 81.0)): bucket(x + r.uniform(-.2, .2), y + r.uniform(-.2, .2), r)
    for p in ((29.6, 26.2, .55), (26.0, 29.0, .02), (12.0, 23.0, .775), (13.2, 26.2, .775), (59.0, 84.7, .775), (86.2, 84.9, .775), (52.0, 29.7, .775)): helmet(p, r.choice([YELLOW, '#C4BFB4', '#8A3A2A']), r)
    # the salt works: moulds on racks, blocks of set salt, sacks, a quench trough, tongs
    shelf(49.2, 72.4, 0, 2.2, r); shelf(65.0, 85.0, math.pi / 2, 2.6, r); shelf(63.0, 72.3, 0, 2.4, r)
    for i in range(22): k = i % 4; cbox((61.6 + k * .52, 81.4 + (i // 4 % 2) * .4, .15 + (i // 8) * .30), (.48, .36, .28), 'salt', rgb('#EDE4DA', r.uniform(.85, 1)), (0, 0, r.uniform(-.06, .06)), .03, jit=.012, rnd=r)
    block(61.3, 63.5, 81.2, 82.1)
    for i in range(16): K.bag((52.2 + (i % 4) * .6, 85.7 + (i // 4 % 2) * .1, .10 + (i // 4) * .17), r.uniform(-.1, .1), rgb('#A89A7C', r.uniform(.8, 1.05)), i + 50, (.6, .4, .2))
    block(51.9, 54.4, 85.4, 86.1); cbox((54.6, 78.6, .32), (2.4, .75, .08), 'metal', rgb('#4C4844'), ch=.01)
    for v in (-.38, .38): cbox((54.6, 78.6 + v, .55), (2.4, .04, .5), 'metal', rgb('#5E4A3E'), ch=.01)
    for u in (-1.2, 1.2): cbox((54.6 + u, 78.6, .5), (.04, .75, .62), 'metal', rgb('#5E4A3E'), ch=.01)
    put('metal', [[(53.45, 78.25, .68), (55.75, 78.25, .68), (55.75, 78.95, .68)], [(53.45, 78.25, .68), (55.75, 78.95, .68), (53.45, 78.95, .68)]], rgb('#1C2426')); block(53.4, 55.8, 78.2, 79.0)
    for i in range(4): tube([(52.5 + i * .12, 83.6, .02), (52.5 + i * .12 + .1, 84.3, 1.7)], .014, 'metal', rgb('#4A4440'), 6)
    lamp((59.6, 84.0, 1.5), '#FFD9A8', 5, .2)
    # the hidden workshop: shelves, an anvil on a stump, sheets of cut plate against the rock, chains, a blanket over the way in
    shelf(79.0, 87.0 - 1.2, 0, 2.6, r); shelf(92.6, 84.0, 1.9, 2.2, r); tube([(86.6, 77.0, 0), (86.6, 77.0, .52)], .26, 'timber', rgb('#6A543A'), 14, small=False, caps=True); hull([(86.6 + sx * a, 77 + sy * b, z) for sx in (-1, 1) for sy in (-1, 1) for a, b, z in ((.16, .10, .52), (.10, .06, .62))], 'metal', rgb('#4A4643')); hull([(86.6 + a, 77 + sy * b, z) for sy in (-1, 1) for a, b, z in ((-.24, .075, .72), (-.24, .075, .84), (.18, .075, .84), (.18, .06, .70), (.42, .012, .82), (-.09, .05, .60), (.09, .05, .60))], 'metal', rgb('#6E6A66')); turned(86.6, 77.0, .6, .5, 0)
    for i in range(7): x = 86.4 + i * .42; cbox((x, 87.0 - .9 - .05 * (i % 2), .75), (r.uniform(.7, 1.2), .03, r.uniform(1.2, 1.7)), 'metal', rgb(r.choice([OLIVE, '#6A5F4A', RUST[0], STEEL])), (.24, r.uniform(-.1, .1), 0), .005, jit=.02, rnd=r)
    block(86.0, 89.6, 85.6, 86.6)
    for x, y, L in ((81.0, 76.2, 2.6), (88.0, 80.6, 2.2), (86.0, 74.0, 3.0)):
        for j in range(int(L / .07)): u = j * 1.57; tube([(x + .026 * math.cos(u), y + .026 * math.sin(u), 5.4 - j * .07), (x - .026 * math.cos(u), y - .026 * math.sin(u), 5.31 - j * .07)], .011, 'metal', rgb('#6E6A66'), 4)
        tube([(x + .10 * math.sin(t) , y, 5.4 - L - .1 + .10 * math.cos(t)) for t in np.linspace(0, 4.4, 9)], .018, 'metal', rgb('#6E6A66'), 6)
    g = np.linspace(-1.05, 1.05, 16); h = np.linspace(0, 1, 10); X, Z = np.meshgrid(g, h, indexing='ij'); grid(np.stack([75.6 + .10 * np.sin(X * 9) * (.3 + Z), 79 + .5 + X * .62 + .42 * Z * 0, 2.55 - Z * 2.2], -1), 'cloth', rgb('#59604B'), both=True); lamp((85.2, 84.2, 1.35), '#FFB870', 6, .15); lamp((90.6, 79.4, 1.6), '#FFB870', 8, .1); tube([(90.9, 79.4, .77), (90.9, 79.4, 1.02)], [.06, .05], 'glow', rgb('#FFC98A'), 10, caps=True)
    # planks laid over the wet, along the main way
    for i in range(20): cbox((21 + i * .55, 47.6, .03), (.5, 1.1 + r.uniform(-.1, .1), .045), 'wood', rgb('#5E4C36', r.uniform(.7, 1.1)), (0, 0, r.uniform(-.06, .06)), .008)

_done = None
def build():
    global _done
    if _done is None: rock(); furnish(); dress(); s, _ = solids(); solid.extend(s); _done = ({k: v for k, v in sorted(parts.items())}, solid)
    return _done
if __name__ == '__main__': P, S = build(); t = {}; [t.__setitem__(k[0], t.get(k[0], 0) + sum(len(q[0]) for q in v)) for k, v in P.items()]; print(t, sum(t.values()), 'triangles', len(S), 'solids', len(lamps), 'lamps')
