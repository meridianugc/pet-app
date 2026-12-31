"""Dry Lake, the desert camp where Harrow's company picks its people: range, shoot house, driving course, medic field, a
mud-brick compound to raid and land on, and a march trail round it all. Built with Karsa's shapes (geo.py) and lit by bake.py.

Written in the game's own metres: x 0..136 to the right, z 0..168 away from the gate, y up. g() turns that to Blender's space.
"""
import math, random, numpy as np
from shapely.geometry import Polygon, box as sbox
import geo
from geo import put, cbox, hull, tube, grid, sheet, noise2, rgb, rot, barrier, bags, hesco, drum, tyre, crate, wire, heap, solid, parts

MX, W, D = 68.0, 136, 168
FRONT = lambda name, axis, c: {'road': 9, 'dirt': 7 if abs(c[0]) < 68 and -146 < c[1] < 26 else .25, 'brick': 10, 'plaster': 15, 'wood': 15, 'concrete': 8}.get(name, 8)      # light dots per metre
def g(x, z, y=0.): return np.array([MX - x, 24. - z, y])
def rect(x0, x1, z0, z1): solid.append((MX - x1, MX - x0, 24. - z1, 24. - z0))
doors, windows = [], []

def bx(x, y, z, w, h, d, mat, col, yaw=0, **k): cbox(g(x, z, y), (w, d, h), mat, col, (0, 0, yaw), **k)

def wall(x0, z0, x1, z1, h, mat, col, th=.3, gaps=(), edge=None, ecol=None, ragged=0, seed=1, base=0):
    "straight along x or z. gaps: (middle, width, bottom, top), a door when it starts at the floor"
    a, b = g(x0, z0, base), g(x1, z1, base); L = float(np.linalg.norm(b - a)); U = (b - a) / L; up = np.array([0, 0, 1.]); N = np.cross(U, up); n = max(2, int(L / .45)) if ragged else 1
    top = [(L * i / n, h + (ragged * (noise2(np.array(L * i / n * .7 + seed * 9), np.array(seed * 3.), seed, 3) - .55) if ragged else 0)) for i in range(n, -1, -1)]; p = Polygon([(0, 0), (L, 0)] + [(float(t), float(q)) for t, q in top]); run = []; al = z0 == z1
    for m, w, lo, hi in gaps:
        s = m - (x0 if al else z0); s = s if (x1 if al else z1) > (x0 if al else z0) else -s; p = p.difference(sbox(s - w / 2, lo - (.1 if lo <= 0 else 0), s + w / 2, hi)); run.append((s - w / 2, s + w / 2, lo)); at = (m, z0) if al else (x0, m)
        (doors if lo <= 0 else windows).append((round(at[0], 2), round(at[1], 2), 'x' if al else 'z', w))
    sheet(p, a + N * th / 2, U, up, mat, col, th, edge or mat, ecol or col); s = 0
    for lo, hi, b_ in sorted(run) + [(L, L, 0)]:
        if lo - s > .02: q0, q1 = a + U * s, a + U * lo; solid.append((min(q0[0], q1[0]) - (th / 2 if not al else 0), max(q0[0], q1[0]) + (th / 2 if not al else 0), min(q0[1], q1[1]) - (th / 2 if al else 0), max(q0[1], q1[1]) + (th / 2 if al else 0)))
        s = hi

# ---------- ground ----------
def ground():
    geo.mapped = True; xs, zs = np.linspace(-6, W + 6, 100), np.linspace(-8, D + 6, 122); X, Z = np.meshgrid(xs, zs, indexing='ij'); n = noise2(X * .22 + 60, Z * .22 + 300, 11, 4); m = noise2(X * .05 + 10, Z * .05 + 20, 12, 3); Y = (n - .5) * .07 - .02
    c = np.array(rgb('#B49A74')) * (.84 + .32 * n[..., None]) * (1 + (m[..., None] - .5) * np.array([.25, .16, .05])); grid(np.stack([MX - X, 24 - Z, Y], 2), 'dirt', c)
    # roads: the way in, the driving course, and the crossing half way down it
    def road(pts, w, col='#8D806A', seed=1):
        P = np.array(pts, float); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; t = np.linspace(0, d[-1], max(2, int(d[-1] / 1.1))); q = np.stack([np.interp(t, d, P[:, i]) for i in (0, 1)], 1)
        for _ in range(5): q[1:-1] = (q[:-2] + q[1:-1] * 2 + q[2:]) / 4
        f = np.gradient(q, axis=0); f /= np.linalg.norm(f, axis=1)[:, None]; r = np.stack([-f[:, 1], f[:, 0]], 1); u = np.linspace(-1, 1, 9); S = q[:, None] + r[:, None] * u[None, :, None] * (w / 2 + .35 * (noise2(t * .4 + 7, 0 * t + seed, seed, 3) - .5)[:, None, None]); k = noise2(S[..., 0] * .5 + 40, S[..., 1] * .5 + 40, 6, 4); tr = np.exp(-((np.abs(u) - .45) / .13) ** 2)[None]
        Y = .035 + .03 * (k - .5) - .02 * tr; Y[:, [0, -1]] = -.06; cc = np.array(rgb(col)) * (.86 + .3 * k[..., None]) * (1 - .16 * tr[..., None]); grid(np.stack([MX - S[..., 0], 24 - S[..., 1], Y], 2), 'road', cc)
    road(COURSE, 7.5); road([(96, 92), (122, 92)], 7, seed=3); road([(68, -8), (68, 26), (92, 30), (96, 36)], 6.5, seed=5); geo.mapped = False
    # the trail: beaten earth between white-washed stones
    r = random.Random(5); P = np.array(TRAIL, float); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    for t in np.arange(0, d[-1], 3.4):
        x, z = (np.interp(t, d, P[:, i]) for i in (0, 1)); x2, z2 = (np.interp(t + .5, d, P[:, i]) for i in (0, 1)); f = np.array([x2 - x, z2 - z]); f /= np.linalg.norm(f) + 1e-9
        for s in (-1, 1):
            q = g(x - f[1] * s * 1.5 + r.gauss(0, .08), z + f[0] * s * 1.5 + r.gauss(0, .08), .06); k = np.random.default_rng(r.randrange(1 << 30)); p = k.normal(0, 1, (9, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; hull(p * (.15, .13, .11) + q, 'concrete', rgb('#D8D2C2', r.uniform(.85, 1)))

COURSE = [(96, 32), (96, 60), (96, 100), (96, 140), (98, 150), (106, 156), (114, 156), (120, 150), (122, 140), (122, 100), (122, 60), (122, 40), (118, 33), (108, 31), (96, 32)]
TRAIL = [(60, 17), (30, 26), (9, 27), (5.8, 38), (5.8, 90), (5.8, 150), (12, 161.6), (40, 161.8), (84, 161.8), (118, 162), (129.6, 156), (130.4, 120), (130.4, 60), (129, 34), (112, 25), (84, 24), (62, 17)]

def bank(pts, w, h, seed, block=True):
    "a pushed-up bank of earth"
    P = np.array(pts, float); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; t = np.linspace(0, d[-1], max(2, int(d[-1] / (1.1 if h > 2 else 1.6)))); q = np.stack([np.interp(t, d, P[:, i]) for i in (0, 1)], 1); f = np.gradient(q, axis=0); f /= np.linalg.norm(f, axis=1)[:, None]; r = np.stack([-f[:, 1], f[:, 0]], 1); u = np.linspace(-1, 1, 9); S = q[:, None] + r[:, None] * u[None, :, None] * w / 2; k = noise2(S[..., 0] * .5 + 200, S[..., 1] * .5 + 90, seed, 4); e = np.clip(np.minimum(t, d[-1] - t) / 2, 0, 1)[:, None]
    Y = h * (1 - u ** 2)[None] ** .8 * (.75 + .5 * k) * e - .08; grid(np.stack([MX - S[..., 0], 24 - S[..., 1], Y], 2), 'dirt', np.array(rgb('#A58B66')) * (.8 + .4 * k[..., None]))
    if block:
        for i in range(0, len(q) - 1): a, b = q[i], q[i + 1]; s = w * .33; rect(min(a[0], b[0]) - (s if abs(f[i][1]) > .5 else 0), max(a[0], b[0]) + (s if abs(f[i][1]) > .5 else 0), min(a[1], b[1]) - (s if abs(f[i][0]) > .5 else 0), max(a[1], b[1]) + (s if abs(f[i][0]) > .5 else 0))

def coil(x0, z0, x1, z1, y, r=.42):
    "razor wire on top of a bank"
    a, b = g(x0, z0, y), g(x1, z1, y); L = np.linalg.norm(b - a); n = int(L * 9); t = np.linspace(0, 1, n); f = (b - a) / L; s = np.array([-f[1], f[0], 0]); w = t * L * 2 * math.pi / .62; tube(a + (b - a) * t[:, None] + s * np.cos(w)[:, None] * r + np.array([0, 0, 1.]) * (np.sin(w)[:, None] * r + r), .011, 'metal', rgb('#6A665C'), 3)

# ---------- things ----------
def container(x, z, yaw, col, y=0, open_=False, block=True):
    R = rot(0, 0, yaw); c = g(x, z, y); L, B, H = 6.06, 2.44, 2.59; at = lambda p: np.asarray(p, float) @ R.T + c; K = rgb(col); dk = rgb(col, .8)
    def rib(o, u, l, seed):
        n = int(l / .28) * 4; t = np.arange(n + 1) / n * l; dep = np.array([0, 0, .045, .045])[np.arange(n + 1) % 4]; u = np.array(u, float); nn = np.cross(u, (0, 0, 1)); zz = np.array([.14, .5, 1.3, 2.1, H - .12]); P = np.stack([np.array(o) + u * t[i] - nn * dep[i] + np.array([0, 0, 1.]) * zz[:, None] for i in range(n + 1)]); k = noise2(t[:, None] * 1.5 + seed, zz[None] * 1.2 + 3, 40 + seed, 3); cc = np.array(K) * (.82 + .36 * k[..., None]); rust = np.clip(k - .62, 0, 1)[..., None] * 3; cc = cc * (1 - rust) + np.array(rgb('#7A4A2E')) * rust; grid(at(P), 'metal', cc)
    rib((L / 2 - .05, -B / 2, 0)[:3], (-1, 0, 0), L - .1, 3) if False else None
    rib((-L / 2 + .05, -B / 2 + .02, 0), (1, 0, 0), L - .1, 1); rib((L / 2 - .05, B / 2 - .02, 0), (-1, 0, 0), L - .1, 2); rib((-L / 2 + .02, B / 2 - .05, 0), (0, -1, 0), B - .1, 4)
    for sx in (-1, 1):
        for sy in (-1, 1): cbox(at((sx * (L / 2 - .06), sy * (B / 2 - .06), H / 2)), (.13, .13, H), 'metal', dk, (0, 0, yaw), ch=.01)
        for zz in (.07, H - .06): cbox(at((sx * (L / 2 - .06), 0, zz)), (.12, B, .14), 'metal', dk, (0, 0, yaw), ch=.01); cbox(at((0, sx * (B / 2 - .05), zz)), (L, .1, .14), 'metal', dk, (0, 0, yaw), ch=.01)
    cbox(at((0, 0, H - .03)), (L - .1, B - .1, .04), 'metal', K, (0, 0, yaw), ch=0); cbox(at((0, 0, .12)), (L - .1, B - .1, .04), 'wood', rgb('#5A4630'), (0, 0, yaw), ch=0)
    for s in (-1, 1):
        cbox(at((L / 2 + .02, s * B / 4, H / 2)), (.05, B / 2 - .06, H - .3), 'metal', K, (0, 0, yaw), ch=.01)
        for e in (.25, .75): p = [at((L / 2 + .075, s * B / 2 * e, .15)), at((L / 2 + .075, s * B / 2 * e, H - .15))]; tube(np.array([p[0] + (p[1] - p[0]) * k for k in (0, .5, 1)]), .02, 'metal', rgb('#8E8A80'), 6)
    if block: geo.block(c[0], c[1], B, L, yaw + math.pi / 2)

def tent(x, z, l=11, w=6.4, col='#A39570', cots=True):
    "long side along z, open at both ends, a walk-through"
    r = random.Random(int(x * 7 + z)); H = 3.1; prof = [(-w / 2, 0), (-w / 2, .9), (-w / 2 + .15, 1.75), (-w / 4, 2.65), (0, H), (w / 4, 2.65), (w / 2 - .15, 1.75), (w / 2, .9), (w / 2, 0)]; n = 21; P = np.zeros((n, len(prof), 3)); cc = np.zeros((n, len(prof), 3))
    for i in range(n):
        t = i / (n - 1); sag = .09 * math.sin((t * 4 % 1) * math.pi)
        for j, (a, y) in enumerate(prof): P[i, j] = g(x + a * (1 - sag * .35), z - l / 2 + t * l, max(0, y - sag * (y > .5))); cc[i, j] = rgb(col, .88 + .2 * noise2(np.array(t * 6. + x), np.array(j * .8), 3, 3))
    grid(P, 'cloth', cc, both=True)
    for i in range(5):
        zz = z - l / 2 + i * l / 4; tube(np.array([g(x + a * .985, zz, y * .985) for a, y in prof]), .03, 'metal', rgb('#4A473E'), 5)
    for s in (-1, 1): rect(x + s * w / 2 - .15, x + s * w / 2 + .15, z - l / 2, z + l / 2)
    for i in range(6):
        for s in (-1, 1): zz = z - l / 2 + i * l / 5; a = g(x + s * (w / 2 - .1), zz, 1.7); b = g(x + s * (w / 2 + 1.1), zz, .03); tube(np.array([a, (a + b) / 2, b]), .008, 'cloth', rgb('#C8BE9E'), 3); bx(x + s * (w / 2 + 1.12), .06, zz, .05, .22, .05, 'wood', rgb('#5A4630'), ch=0, small=True)
    bx(x, .02, z, w - .3, .04, l, 'wood', rgb('#7A664A'), ch=0)
    if cots:
        for i in range(4):
            for s in (-1, 1):
                cx, cz = x + s * (w / 2 - .75), z - l / 2 + 1.4 + i * 2.6; bx(cx, .42, cz, .72, .05, 1.95, 'cloth', rgb('#5E6245'), ch=.01); bx(cx, .5, cz + .72, .5, .12, .36, 'cloth', rgb('#8E8668'), ch=.05); bx(cx, .47, cz - .25, .68, .06, 1.2, 'cloth', rgb(r.choice(('#6E5A3C', '#4E5440', '#7A7058'))), ch=.02, jit=.015, rnd=r)
                for e in (-.85, 0, .85): bx(cx, .21, cz + e, .7, .03, .03, 'metal', rgb('#6A665C'), ch=0, small=True); [bx(cx + q * .33, .21, cz + e, .03, .42, .03, 'metal', rgb('#6A665C'), ch=0, small=True) for q in (-1, 1)]
                bx(cx - s * .1, .19, cz - 1.25, .55, .34, .34, 'cloth', rgb('#4A4E38'), ch=.08); rect(cx - .36, cx + .36, cz - 1, cz + 1)

def tower(x, z, H=6.2):
    for sx in (-1, 1):
        for sz in (-1, 1): tube(np.array([g(x + sx * 1.5, z + sz * 1.5, 0), g(x + sx * 1.3, z + sz * 1.3, H / 2), g(x + sx * 1.15, z + sz * 1.15, H + 2.3)]), .09, 'wood', rgb('#6E5638'), 6, small=False)
        for k in range(3): y0, y1 = k * 2 + .2, k * 2 + 2; f = lambda y: 1.5 - .35 * y / (H + 2.3) * 1.3; [tube(np.array([a, (a + b) / 2, b]), .04, 'wood', rgb('#7A6242'), 5) for a, b in ((g(x + sx * f(y0), z - f(y0), y0), g(x + sx * f(y1), z + f(y1), y1)), (g(x - f(y0), z + sx * f(y0), y0), g(x + f(y1), z + sx * f(y1), y1)))]
    bx(x, H, z, 3.1, .12, 3.1, 'wood', rgb('#7A6242'))
    for s in (-1, 1):
        for i in range(4): bx(x + s * 1.5, H + .28 + i * .24, z, .04, .21, 3.0, 'wood', rgb('#7E6848', .9 + .05 * i)); bx(x, H + .28 + i * .24, z + s * 1.5, 3.0, .21, .04, 'wood', rgb('#7E6848', .9 + .05 * i))
    a = [g(x - 1.9, z - 1.9, H + 2.2), g(x + 1.9, z - 1.9, H + 2.2), g(x + 1.9, z + 1.9, H + 2.2), g(x - 1.9, z + 1.9, H + 2.2)]; t = g(x, z, H + 3.0)
    for i in range(4): p, q = a[i], a[(i + 1) % 4]; put('metal', [[p, q, t], [q, p, t - (0, 0, .03)]], rgb('#8A8272'))
    for i in range(14): bx(x, .3 + i * .43, z - 1.62 + i * .012, .5, .04, .05, 'wood', rgb('#6E5638'), ch=0, small=True)
    for e in (-.27, .27): tube(np.array([g(x + e, z - 1.62, 0), g(x + e, z - 1.55, 3), g(x + e, z - 1.45, H + .9)]), .035, 'wood', rgb('#6E5638'), 5)
    rect(x - 1.6, x + 1.6, z - 1.7, z + 1.6)

def lamp(x, z, s=1):
    dk = rgb('#3E3B34'); tube(np.array([g(x, z, 0), g(x, z, 3), g(x, z, 6.4)]), [.09, .075, .06], 'metal', dk, 8, small=False); bx(x, 6.4, z, 1.5, .08, .08, 'metal', dk); [bx(x + e, 6.52, z, .42, .3, .16, 'metal', rgb('#8A877C')) for e in (-.55, 0, .55)]; bx(x, .3, z, .5, .6, .5, 'concrete', rgb('#A59C8A'), ch=.05); rect(x - .22, x + .22, z - .22, z + .22)

def tyres(x, z, n=5, col=None):
    for i in range(n): tyre(MX - x + .02 * math.sin(i * 7), 24 - z + .02 * math.cos(i * 5), .11 + i * .215)
    rect(x - .34, x + .34, z - .34, z + .34)

def table(x, z, w=1.6, d=.8, h=.76):
    bx(x, h, z, w, .05, d, 'wood', rgb('#8A7250')); [bx(x + a * (w / 2 - .06), h / 2, z + b * (d / 2 - .06), .07, h, .07, 'wood', rgb('#6E5638'), ch=.008) for a in (-1, 1) for b in (-1, 1)]; rect(x - w / 2, x + w / 2, z - d / 2, z + d / 2)

def scrub(x, z, s, seed):
    r = random.Random(seed); c = rgb(r.choice(('#7C7A4C', '#8C8250', '#6E6E48', '#9A8A5A')))
    for i in range(15): a = r.random() * 6.3; l = s * r.uniform(.5, 1.1); o = g(x, z, 0); q = np.array([math.cos(a), math.sin(a), 0]); t = o + q * l * .55 + np.array([0, 0, l * r.uniform(.5, 1)]); w = np.cross(q, (0, 0, 1)) * s * .045; m = o + q * l * .16 + np.array([0, 0, l * .5]); put('cloth', [[o - w, m + w, m - w], [o - w, o + w, m + w], [m - w, m + w, t], [m + w, m - w, t]], [q_ * r.uniform(.8, 1.2) for q_ in c], small=True)

def rock(x, z, e, seed):
    k = np.random.default_rng(seed); p = k.normal(0, 1, (16, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; hull(p * e * np.array([1.25, 1, .72]) * k.uniform(.8, 1.1, (16, 1)) + g(x, z, e * .3), 'concrete', rgb('#A08A6A', k.uniform(.8, 1.1)), small=e < .4)
    if e > .55: rect(x - e * .8, x + e * .8, z - e * .75, z + e * .75)

# ---------- the camp's own corners ----------
def gate():
    r = random.Random(2)
    for x in np.arange(.8, W, 1.52):
        if 63.5 < x < 72.5: continue
        bx(x, 1.9, 1.2, 1.46, 3.8, .26, 'concrete', rgb('#A59C8A', r.uniform(.88, 1.05)), ch=.05); bx(x, .22, 1.2, 1.46, .44, 1.1, 'concrete', rgb('#A59C8A'), ch=.08)
    rect(0, 63.6, .6, 1.8); rect(72.4, W, .6, 1.8); rect(63.6, 72.4, -.5, .4)
    for s in (-1, 1): hesco(MX - 68 - s * 6.6, 24 - 4.5, 4.4, 1.2, 2.2, seed=5 + s); barrier(MX - 68 - s * 3.9, 24 - 3, 0, 3 + s)
    for i in range(9): bx(68 - 3.2 + i * .8, 1.05, 1.6, .8, .11, .09, 'metal', rgb('#B23A2A' if i % 2 else '#D8D2C2'), ch=.01)
    bx(64.4, .6, 1.6, .35, 1.2, .35, 'metal', rgb('#55524A'), ch=.03); bags(MX - 61, 24 - 5.4, math.pi / 2, 3, 5, 8)
    tower(56, 6); tower(82, 6); tent(12, 13); tent(22, 13); tent(34, 12.5, 11, 7, '#8E8A66', cots=False); table(34, 14, 2.4, 1.1); bx(34, .82, 14, 1.7, .03, .8, 'cloth', rgb('#B9AE8C'), ch=0)
    for i in range(6): bx(32 + i % 3 * 2, .45, 9 + i // 3 * 1.5, .45, .05, .45, 'wood', rgb('#7A664A')); bx(32 + i % 3 * 2, .22, 9 + i // 3 * 1.5, .06, .44, .4, 'wood', rgb('#6E5638'), ch=0)
    container(46, 9, 0, '#5B6B4C'); container(46, 12.2, 0, '#8C7A56'); container(46.4, 9.6, .05, '#6B5A48', y=2.6, block=False)
    for i in range(6): drum(MX - 50.6 - i % 3 * .66, 24 - 14 - i // 3 * .68, ('#4F5A3C', '#4F5A3C', '#7A3A2A')[i % 3])
    # water tank on legs, a generator, masts
    tube(np.array([g(40, 18.4, 2.6), g(41.5, 18.4, 2.6), g(43, 18.4, 2.6)]), .85, 'metal', rgb('#B8B09A'), 18, small=False, caps=True); [bx(40.4 + i * 2.2, .9, 18.4 + s * .6, .1, 1.8, .1, 'metal', rgb('#55524A')) for i in range(2) for s in (-1, 1)]; rect(39.8, 43.2, 17.6, 19.2)
    bx(52, .7, 18, 2.2, 1.3, 1.1, 'metal', rgb('#6C7058'), ch=.05); bx(52, 1.5, 18, .3, .35, .3, 'metal', rgb('#3A372F')); rect(50.8, 53.2, 17.4, 18.6); tube(np.array([g(37.9, 7, 0), g(37.9, 7, 5), g(37.9, 7, 10)]), .035, 'metal', rgb('#55524A'), 6); [wire(g(37.9, 7, 9.5), g(37.9 + a * 4, 7 + b * 4, .1), .0, .006, 2) for a, b in ((1, .6), (-.3, 1), (.2, -1))]
    # the helicopter's square
    geo.mapped = True; X, Z = np.meshgrid(np.linspace(100, 122, 9), np.linspace(6, 22, 7), indexing='ij'); n = noise2(X * .3, Z * .3, 4, 3); grid(np.stack([MX - X, 24 - Z, .05 + 0 * X], 2), 'concrete', np.array(rgb('#9E9684')) * (.85 + .3 * n[..., None])); geo.mapped = False
    a = np.linspace(0, 2 * math.pi, 49); P = np.stack([np.stack([MX - 111 + np.cos(a) * q, 10 + np.sin(a) * q, 0 * a + .062], 1) for q in (5.4, 5.8)]); grid(P, 'concrete', rgb('#D8D2C2')); [bx(111 + e, .064, 14, .5, .01, 5, 'concrete', rgb('#D8D2C2'), ch=0) for e in (-1.4, 1.4)]; bx(111, .064, 14, 2.4, .01, .5, 'concrete', rgb('#D8D2C2'), ch=0)
    for x, z in ((99, 5), (123, 5), (99, 23), (123, 23)): bx(x, .12, z, .3, .24, .3, 'metal', rgb('#B23A2A'), ch=.03)

def shooting_range():
    # firing line: seven stalls under a tin roof
    for i in range(8):
        x = 10 + i * 3.6; [tube(np.array([g(x, z, 0), g(x, z, 1.5), g(x, z, h)]), .06, 'wood', rgb('#6E5638'), 6, small=False) for z, h in ((31, 3.0), (35, 2.6))]; bx(x, 2.86, 33, .1, .14, 4.6, 'wood', rgb('#7A6242')); rect(x - .1, x + .1, 34.9, 35.1)
        if i < 7: table(x + 1.8, 35.4, 1.9, .55, .95); [bag((MX - x - 1.8 + e, 24 - 35.35, 1.06), 0, rgb('#94815E'), i * 3 + int(e * 10) + 9) for e in (-.45, .1)]
    n = 129; t = np.linspace(9, 36.2, n); z = np.array([30.4, 33, 35.8]); X, Z = np.meshgrid(t, z, indexing='ij'); Y = 3.12 - (Z - 30.4) * .09 + .022 * np.cos(X * 2 * math.pi / .21)[..., ] ; k = noise2(X * .5, Z * .5, 8, 3)[..., None]; grid(np.stack([MX - X, 24 - Z, Y], 2), 'metal', np.array(rgb('#9A8E78')) * (.8 + .4 * k), both=True)
    for x in (10.4, 38.5): bank([(x, 38), (x, 87)], 3.8, 2.3, int(x))
    bank([(9.4, 88), (40, 88)], 9, 4.6, 7)
    # posts that say how far: one bar, two, three
    for q, z in enumerate((50, 60, 75)):
        for x in (12.9, 35.4): bx(x, .7, z, .12, 1.4, .12, 'wood', rgb('#6E5638')); [bx(x, 1.0 + j * .16, z - .07, .5, .1, .02, 'wood', rgb('#D8C23A'), ch=0) for j in range(q + 1)]
    for x, z, s in ((14, 50, 1), (31, 50, 2), (20, 60, 3), (27, 75, 4), (15, 75, 5)): tyres(x, z, 3) if s % 2 else bags(MX - x, 24 - z, math.pi / 2, 2.2, 3, s)
    for i in range(3): crate(MX - 38 + i * .1, 24 - 31.5 - i * .95, .1 * i)

bag = geo.bag
def ply(x0, z0, x1, z1, gaps=(), H=2.7, seed=1):
    wall(x0, z0, x1, z1, H, 'wood', rgb('#A88A5E', .9 + .2 * (seed * 37 % 10) / 10), .16, gaps, 'wood', rgb('#7A6242')); al = z0 == z1; L = abs(x1 - x0) + abs(z1 - z0); s = np.sign((x1 - x0) + (z1 - z0))
    for i in range(int(L / 1.22) + 1):
        t = min(L, i * 1.22); x, z = (x0 + s * t, z0) if al else (x0, z0 + s * t); q = x if al else z
        if any(abs(q - m) < w / 2 + .02 and lo <= 0 for m, w, lo, hi in gaps): continue
        for e in (-1, 1):
            if any(abs(q - m) < w / 2 + .02 for m, w, lo, hi in gaps): bx(x + (0 if al else e * .1), .45, z + (e * .1 if al else 0), .09 if al else .04, .9, .04 if al else .09, 'wood', rgb('#8E7450'), ch=.006, small=True)
            else: bx(x + (0 if al else e * .1), H / 2, z + (e * .1 if al else 0), .09 if al else .04, H, .04 if al else .09, 'wood', rgb('#8E7450'), ch=.006, small=True)
    for m, w, lo, hi in gaps:
        for e in (-1, 1): x, z = (m + e * w / 2, z0) if al else (x0, m + e * w / 2); bx(x, hi / 2 if lo <= 0 else (lo + hi) / 2, z, .07 if al else .26, hi - lo, .26 if al else .07, 'wood', rgb('#6E5638'), ch=.008)
        x, z = (m, z0) if al else (x0, m); bx(x, hi + .03, z, w + .1 if al else .26, .07, .26 if al else w + .1, 'wood', rgb('#6E5638'), ch=.008)
        if lo > 0: bx(x, lo - .02, z, w + .1 if al else .26, .05, .26 if al else w + .1, 'wood', rgb('#6E5638'), ch=.008)

DOOR = lambda m: (m, 1.2, 0, 2.15)
WIN = lambda m: (m, 1.4, 1.0, 1.95)
def shoot_house():
    ply(44, 40, 72, 40, [DOOR(50.5), WIN(66)], seed=1); ply(44, 68, 72, 68, [DOOR(48.5), WIN(68)], seed=2); ply(44, 40, 44, 68, [WIN(45), WIN(63)], seed=3); ply(72, 40, 72, 68, [WIN(54.5), DOOR(45.5)], seed=4)
    ply(44, 50, 72, 50, [DOOR(47.5), DOOR(66.5)], seed=5); ply(44, 59, 72, 59, [DOOR(58.5), DOOR(69.5)], seed=6); ply(58, 40, 58, 50, [DOOR(45.5)], seed=7); ply(54, 50, 54, 59, [DOOR(54.5)], seed=8); ply(64, 59, 64, 68, [DOOR(63.5)], seed=9)
    geo.mapped = True; X, Z = np.meshgrid(np.linspace(43.6, 72.4, 25), np.linspace(39.6, 68.4, 25), indexing='ij'); n = noise2(X * .6, Z * .6, 14, 3); grid(np.stack([MX - X, 24 - Z, 0 * X + .052], 2), 'concrete', np.array(rgb('#A2947A')) * (.8 + .4 * n[..., None])); geo.mapped = False
    table(55.6, 42.2); table(68.5, 46.8); crate(MX - 46, 24 - 48, .2); solid.append((MX - 46.5, MX - 45.5, 24 - 48.4, 24 - 47.6)); tyres(61, 48.6); tyres(60.4, 48.0, 4); table(48, 57.2, 1.4); tyres(52.9, 57.8); crate(MX - 63, 24 - 57.4, .3, (1.1, .7, .8)); rect(62.4, 63.6, 57, 57.8); table(58, 53, 1.8, .9); tyres(70.6, 51.2, 4); table(53, 65.6); tyres(46, 61, 5); tyres(46.7, 61.1, 3); crate(MX - 69.6, 24 - 66.4, 0); rect(69.1, 70.1, 66, 66.8); drum(MX - 45.2, 24 - 41.4, '#4F5A3C')
    # the walkway over the top, where the instructors stand
    for z in (47, 54.5, 63.5):
        for x in (42.4, 73.6): [tube(np.array([g(x + e, z, 0), g(x + e, z, 2), g(x + e, z, 4.4)]), .06, 'metal', rgb('#6A665C'), 6, small=False) for e in (-.0,)]; rect(x - .1, x + .1, z - .1, z + .1)
        bx(58, 3.45, z, 31.6, .1, 1.1, 'metal', rgb('#7E7868')); [bx(58, y, z + s * .55, 31.6, .04, .04, 'metal', rgb('#C8B43A' if y > 4 else '#8A8272'), ch=0) for s in (-1, 1) for y in (4.0, 4.45)]; [bx(43 + i * 2.5, 3.95, z + s * .55, .05, 1.0, .05, 'metal', rgb('#8A8272'), ch=0, small=True) for i in range(13) for s in (-1, 1)]
    for i in range(12): bx(74.6, .25 + i * .28, 47 + 3.6 - i * .3, .9, .05, .3, 'metal', rgb('#7E7868'), ch=0)
    [tube(np.array([g(74.6 + e, 50.8, .1), g(74.6 + e, 49, 1.8), g(74.6 + e, 47.1, 3.5)]), .04, 'metal', rgb('#6A665C'), 5) for e in (-.45, .45)]; bx(74, 3.45, 47, 2.2, .1, 1.1, 'metal', rgb('#7E7868')); rect(74.1, 75.1, 46.4, 50.9)

def wreck(x, z, yaw, col='#6A4A34', seed=1, over=False, block=True):
    "a burnt-out saloon car, rust and bare rims"
    R = rot(0, 0, yaw) @ (rot(math.pi, 0, 0) if over else np.eye(3)); c = g(x, z, 1.32 if over else 0); at = lambda p: np.asarray(p, float) @ R.T + c; L = [(-2.15, .35), (-2.2, .78), (-1.95, .92), (-1.2, .97), (-.62, 1.38), (.72, 1.4), (1.35, 1.0), (2.05, .95), (2.2, .72), (2.15, .35)]; r = np.random.default_rng(seed)
    side = Polygon(L).difference(Polygon([(-1.0, .98), (-.56, 1.32), (.02, 1.33), (.02, .98)])).difference(Polygon([(.1, .98), (.1, 1.33), (.66, 1.33), (1.12, .98)]))
    for q in (-1.38, 1.36): side = side.difference(Polygon([(q + .38 * math.cos(a), .36 + .38 * math.sin(a)) for a in np.linspace(0, 6.28, 17)]))
    for s in (-1, 1): sheet(side if s > 0 else side, at((0, s * -.84, 0)) if False else at((0, -s * .84, 0)), R @ np.array([1., 0, 0]), R @ np.array([0, 0, 1.]), 'metal', rgb(col, .9 + .1 * s), .05, 'metal', rgb(col, .7)) if s > 0 else sheet(Polygon([(-a, b) for a, b in side.exterior.coords], [[(-a, b) for a, b in h.coords] for h in side.interiors]), at((0, .84, 0)), R @ np.array([-1., 0, 0]), R @ np.array([0, 0, 1.]), 'metal', rgb(col, .85), .05, 'metal', rgb(col, .7))
    geo.mapped = False
    for (a, b), (d, e) in zip(L[1:-1], L[2:]):
        if (a, d) in ((-1.2, -.62), (.72, 1.35)): continue
        n = 7; u = np.linspace(-.82, .82, n); P = np.array([[(a + (d - a) * t, v, b + (e - b) * t + r.normal(0, .012) - .03 * (1 - (v / .8) ** 2)) for v in u] for t in np.linspace(0, 1, 5)]); k = noise2(P[..., 0] * 2 + 9, P[..., 1] * 2 + seed, 5, 3)[..., None]; cc = np.array(rgb(col)) * (.6 + .7 * k); grid(at(P), 'metal', cc, both=True)
    for sx in (-1.38, 1.36):
        for sy in (-1, 1): tube(at([(sx, sy * .84, .33), (sx, sy * .75, .33), (sx, sy * .66, .33)]), .25, 'metal', rgb('#4A3A2E'), 14, small=False, caps=True)
    cbox(at((0, 0, .32)), (3.9, 1.5, .08), 'metal', rgb('#2A241E'), (0, 0, yaw)); [cbox(at((q, s * .4, .62)), (.5, .55, .5), 'metal', rgb('#2E2822'), (0, 0, yaw), ch=.05, jit=.03, rnd=random.Random(seed)) for q in (-.35, .65) for s in (-1, 1)]
    if block: geo.block(c[0], c[1], 1.7, 4.3, yaw + math.pi / 2)

def driving():
    r = random.Random(9)
    for z in np.arange(36, 152, 9):      # tyre stacks along the edges
        for x in (91.2, 100.8, 119.2, 128.8):
            if 86 < z < 98 and 95 < x < 125 or r.random() < .25 or x == 100.8 and 98 < z < 142 or x == 91.2 and 98 < z < 142: continue
            tyres(x, z + r.uniform(-1, 1), r.choice((2, 3, 3)))
    # ambush alley: containers either side, one on top here and there
    cl = ('#5B6B4C', '#8C7A56', '#7A4A38', '#4F5F6B', '#8E8672')
    for i, z in enumerate((103, 109.6, 116.2, 126.5, 133.1, 139.7)):
        container(90.2, z, math.pi / 2, cl[i % 5]); container(101.8, z + .4, math.pi / 2, cl[(i + 2) % 5])
        if i % 3 != 1: container(90.0 if i % 2 else 102.0, z + .3, math.pi / 2, cl[(i + 3) % 5], y=2.6, block=False)
    barrier(MX - 92.6, 24 - 86, .5, 4); barrier(MX - 99.6, 24 - 99, .2, 6); wreck(110, 97.6, .4, '#5E4636', 3); wreck(110, 40.6, 1.9, '#6A5A42', 5); wreck(107, 128, .2, '#6A4A34', 7, over=True); wreck(113.5, 146, 2.2, '#4E463A', 8)
    for z in (66, 112, 130): bags(MX - 118.6, 24 - z, .1, 3.2, 4, z)
    for z in (52, 74): barrier(MX - 119.6, 24 - z, .06, int(z))
    heap(MX - 109, 24 - 112, 2.6, 3.2, 1.2, 150, 41); heap(MX - 112, 24 - 70, 2.4, 3, 1.0, 120, 42)

def medic():
    # a little battlefield of its own: a wall with a hole in it, two wrecks, craters, a landing square for the helicopter
    wall(46, 78, 58, 78, 2.6, 'plaster', rgb('#B79F7C'), .32, [DOOR(50.5), WIN(55)], 'brick', rgb('#8C5A42'), 1.3, 5); wall(46, 78, 46, 88, 2.1, 'plaster', rgb('#B79F7C'), .32, [], 'brick', rgb('#8C5A42'), 1.5, 6); heap(MX - 57.4, 24 - 79.6, 1.7, 1.6, .8, 90, 51); heap(MX - 47.4, 24 - 87.4, 1.5, 1.6, .7, 80, 52); wreck(66, 81, .9, '#5E4636', 11); wreck(52, 95, 2.5, '#6A4A34', 12, over=True); bags(MX - 62, 24 - 90, math.pi / 2, 3.2, 4, 21); bags(MX - 70, 24 - 92, 1.1, 2.6, 3, 22); barrier(MX - 58, 24 - 86, 1.5, 23)
    for x, z, s in ((54, 84, 1.4), (62, 85.6, 1.7), (67.5, 94, 1.3), (58, 92, 1.1)):
        u, v = np.meshgrid(np.linspace(0, 1, 9), np.linspace(0, 2 * math.pi, 25), indexing='ij'); q = u * s * 1.5; Y = .11 * np.exp(-((u - .62) / .16) ** 2) + .02 - .015 * (u < .3) + .03 * (1 - u) * 0; Y[-1] = -.05; grid(np.stack([MX - x + np.cos(v) * q, 24 - z + np.sin(v) * q, Y], 2), 'dirt', np.array(rgb('#6E5C44')) * (.55 + .6 * u[..., None]))
    crate(MX - 74, 24 - 77, .2); crate(MX - 74.1, 24 - 77, .3, z=.55); rect(73.4, 74.7, 76.5, 77.5)

def compound():
    mud, br = rgb('#B79A72'), rgb('#9A7A56'); K = dict(edge='brick', ecol=rgb('#8E6A4C'))
    wall(36, 110, 78, 110, 2.7, 'plaster', mud, .4, [(56.5, 3.4, 0, 3.6)], **K, ragged=.35, seed=11); wall(36, 152, 78, 152, 2.7, 'plaster', mud, .4, [], **K, ragged=.5, seed=12); wall(36, 110, 36, 152, 2.7, 'plaster', mud, .4, [DOOR(141.5)], **K, ragged=.4, seed=13); wall(78, 110, 78, 152, 2.7, 'plaster', mud, .4, [DOOR(124.5)], **K, ragged=.4, seed=14)
    def house(x0, x1, z0, z1, h, col, S, N, E, W_, inner=(), seed=1, roof=True):
        wall(x0, z0, x1, z0, h + .75, 'plaster', col, .36, S, **K); wall(x0, z1, x1, z1, h + .75, 'plaster', col, .36, N, **K); wall(x0, z0, x0, z1, h + .75, 'plaster', col, .36, W_, **K); wall(x1, z0, x1, z1, h + .75, 'plaster', col, .36, E, **K)
        for a in inner: wall(*a[:4], h, 'plaster', rgb('#C2AC88'), .24, a[4], **K)
        geo.mapped = True; X, Z = np.meshgrid(np.linspace(x0, x1, 12), np.linspace(z0, z1, 10), indexing='ij'); n = noise2(X * .5, Z * .5, seed, 3)[..., None]; grid(np.stack([MX - X, 24 - Z, 0 * X + .05], 2), 'concrete', np.array(rgb('#9A8A6C')) * (.8 + .4 * n)); hole = Polygon([(x1 - 6.2, z0 + 1.6), (x1 - 3.0, z0 + 1.3), (x1 - 2.7, z0 + 3.4), (x1 - 4.4, z0 + 4.0), (x1 - 5.9, z0 + 3.5)]) if x1 - x0 > 12 else Polygon([(x0 + 3, z0 + 2), (x0 + 5.2, z0 + 2.3), (x0 + 5, z0 + 4), (x0 + 3.2, z0 + 3.8)]); slab = sbox(x0, z0, x1, z1).difference(hole); fl = Polygon([(x1 - a, z1 - b) for a, b in slab.exterior.coords], [[(x1 - a, z1 - b) for a, b in q.coords] for q in slab.interiors]); sheet(fl, g(x1, z1, h + .22), (1, 0, 0), (0, 1, 0), 'plaster', rgb('#A8906A'), .22, 'wood', rgb('#6E5638')); geo.mapped = False
        n = int((x1 - x0) / .9)
        for i in range(1, n): tube(np.array([g(x0 + i * (x1 - x0) / n, z0 - .45, h - .1), g(x0 + i * (x1 - x0) / n, (z0 + z1) / 2, h - .1), g(x0 + i * (x1 - x0) / n, z1 + .4, h - .1)]), .075, 'wood', rgb('#5A4630'), 7, small=False, caps=True)
        for a, b, c_, d in ((x0, z0, x1, z0), (x0, z1, x1, z1), (x0, z0, x0, z1), (x1, z0, x1, z1)): bx((a + c_) / 2, h + .78, (b + d) / 2, abs(c_ - a) + .46, .08, abs(d - b) + .46, 'plaster', rgb('#A88C66'), ch=.03)
    house(46, 66, 132, 146, 3.3, rgb('#BFA57E'), [DOOR(56.5), WIN(50), WIN(62.5)], [WIN(60), WIN(49)], [DOOR(136.5)], [WIN(141), WIN(135)], ((56, 137.8, 66, 137.8, [DOOR(63.5)]), (52.5, 132, 52.5, 146, [DOOR(139.5)])), 3)
    house(66.5, 75.5, 113, 121, 2.9, rgb('#A98E68'), [], [DOOR(71.5)], [], [WIN(117)], (), 4); house(38.5, 46, 114, 122, 2.9, rgb('#B0966E'), [WIN(42)], [DOOR(43.5)], [DOOR(116.5)], [], (), 5)
    # outside stairs to the big roof
    for i in range(14): bx(67.1 + .0, (i + 1) * .125, 145.4 - i * .32, 1.5, (i + 1) * .25, .33, 'concrete', rgb('#A8946E'), ch=.02)
    rect(66.3, 67.9, 141, 145.7); crate(MX - 64.6, 24 - 133.4, 0); rect(64.1, 65.1, 133, 133.8); table(59.5, 135, 1.5); table(49.4, 144, 1.8); bx(48, .28, 134.2, .9, .16, 1.9, 'cloth', rgb('#7A5A48'), ch=.05); bx(50, .28, 134.2, .9, .16, 1.9, 'cloth', rgb('#5E6245'), ch=.05); X = rgb('#7A2F28'); bx(61, .062, 142, 3.2, .02, 2.2, 'cloth', X, ch=0); tyres(77, 112, 4)
    # courtyard: a well, a cart's worth of crates, a drum to burn, washing, a truck's bones
    a = np.linspace(0, 2 * math.pi, 21); P = np.stack([np.stack([MX - 57 + np.cos(a) * q, -100. + np.sin(a) * q, 0 * a + y], 1) for q, y in ((1.05, 0), (1.05, .8), (.75, .82), (.72, .1))]); grid(P, 'concrete', rgb('#A09078')); rect(56, 58, 123, 125); put('metal', [[(MX - 57, -100, .3), (*(P[3, i + 1, :2]), .3), (*(P[3, i, :2]), .3)][::-1] for i in range(20)], rgb('#14181A')); wreck(68, 127, .3, '#6A5A42', 15)
    for x, z in ((49.5, 126.6), (50.6, 126.2)): crate(MX - x, 24 - z, .2 * x); rect(49, 51.2, 125.8, 127.1); drum(MX - 62, 24 - 119, '#5A3A2A'); drum(MX - 40, 24 - 125, '#4F5A3C'); drum(MX - 40.8, 24 - 125.2, '#4F5A3C', lie=.5); heap(MX - 39, 24 - 149, 1.8, 1.7, .8, 90, 61); wire(g(47, 122, 3.2), g(66.6, 119, 3.1), .5); bags(MX - 60.6, 24 - 113.6, math.pi / 2, 2.4, 4, 31); bags(MX - 52.4, 24 - 113.6, math.pi / 2, 2.4, 4, 32)
    p0, p1 = g(47, 130.6, 2.9), g(66.4, 122.2, 2.7); wire(p0, p1, .5); r = random.Random(4)
    for i in range(5): t = .2 + i * .13; p = p0 + (p1 - p0) * t - (0, 0, .5 * 4 * t * (1 - t)); w = r.uniform(.7, 1.1); u, v = np.meshgrid(np.linspace(0, 1, 7), np.linspace(0, 1, 6), indexing='ij'); d = (p1 - p0) / np.linalg.norm(p1 - p0); grid(p + d * (u * w)[..., None] + np.stack([0 * u, .1 * np.sin(u * 7 + i) * v, -1.1 * v], 2), 'cloth', rgb(r.choice(('#B9B09A', '#7A2F28', '#2F5963', '#8A7A52'))), small=True, both=True)

def rim():
    for p in ([(1.2, 3), (1.2, 166)], [(1, 166.6), (135, 166.6)], [(134.8, 166), (134.8, 3)]): bank(p, 4.2, 1.9, int(p[0][0]) + 60, block=False); (x0, z0), (x1, z1) = p; coil(x0 if x0 != x1 else x0 + (.0), z0, x1, z1, 1.5)
    rect(0, 2.2, 0, D); rect(133.8, W, 0, D); rect(0, W, 165.6, D)
    r = random.Random(12); busy = [(x0, x1, z0, z1) for x0, x1, z0, z1 in ((MX - b, MX - a, 24 - d, 24 - c) for a, b, c, d in solid)]; T = np.array(TRAIL, float); C = np.array(COURSE + [(96, 92), (122, 92)], float)
    def clear(x, z, e): 
        if any(a - e < x < b + e and c - e < z < d + e for a, b, c, d in busy) or 43 < x < 73 and 39 < z < 69 or 45 < x < 67 and 131 < z < 147 or 98 < x < 124 and 4 < z < 24 or 8 < x < 37 and z < 86 or x < 48 and z < 20 or 64 < x < 73 and z < 30: return False
        for Q, w in ((T, 2.0), (C[:-2], 5), (C[-2:], 5)):
            a, b = Q[:-1], Q[1:]; f = b - a; t = np.clip(((np.array([x, z]) - a) * f).sum(1) / (f * f).sum(1), 0, 1); 
            if np.linalg.norm(a + f * t[:, None] - (x, z), axis=1).min() < w: return False
        return True
    for i in range(900):
        x, z = r.uniform(3, W - 3), r.uniform(3, D - 4)
        if not clear(x, z, .5): continue
        if i % 5 < 2: scrub(x, z, r.uniform(.25, .6), i)
        elif i % 5 < 4: rock(x, z, .05 + r.expovariate(11), i)
        elif r.random() < .22: rock(x, z, r.uniform(.6, 1.0), i)
    for x, z in ((42, 30), (76, 32), (42, 72), (76, 72), (44, 106), (84, 106), (106, 104), (106, 60), (60, 27), (30, 24)): lamp(x, z)

def look(l):
    "finer stones than the street's dirt, and a little darker"
    n, t, *g = l.split(); return ' '.join([n, '3.0'] + ['%.3f' % (float(q) * .85) for q in g]) if n == 'dirt' else l

def far():
    "the dry lake and the hills round it, wide enough to fall towards from three thousand feet"
    geo.force = 7; geo.mapped = False; cx, cz = W / 2, D / 2; a = np.linspace(2 * math.pi, 0, 193)      # this way round it faces up
    t = np.linspace(0, 1, 78); A, S = np.meshgrid(a, t, indexing='ij'); ca, sa = np.cos(A), np.sin(A); edge = np.minimum((W / 2 + 5) / np.maximum(np.abs(ca), 1e-6), (D / 2 + 5) / np.maximum(np.abs(sa), 1e-6)); R = edge * (1500 / edge) ** S;      # squares all the way out: long thin ones smear when you fall towards them
    X, Z = cx + ca * R, cz + sa * R; o = R - edge
    n = noise2(X * .012 + 90, Z * .012 + 90, 71, 5); m = noise2(X * .003 + 30, Z * .003 + 30, 72, 5); rid = 1 - np.abs(noise2(X * .0045 + 60, Z * .0045 + 60, 73, 5) * 2 - 1); Y = -.12 + np.clip(o / 60, 0, 1) * (n - .35) * 3.5 + np.clip((o - 420) / 700, 0, 1) ** 1.3 * (60 + 330 * rid * (.4 + m)); strip = (np.abs(X + 190) < 46) & (np.abs(Z - 90) < 560); Y = np.where(strip, -.1, Y); Y[:, 0] = -.4; Y[-1] = Y[0]
    k = noise2(X * .03 + 8, Z * .03 + 8, 74, 5)[..., None]; hill = np.clip(Y / 120, 0, 1)[..., None]; c = np.array(rgb('#B49A74')) * (.8 + .4 * k) * (1 - hill) + np.array(rgb('#86694E')) * (.6 + .8 * k) * hill; c = c * (1 + (m[..., None] - .5) * np.array([.3, .2, .05])); grid(np.stack([MX - X, 24 - Z, Y], 2), 'dirt', c)
    # the long runway beside the camp, its hangars, the road out and a village by it
    def flat(x0, x1, z0, z1, y, mat, col): put(mat, [[g(x0, z0, y), g(x1, z0, y), g(x1, z1, y)], [g(x0, z0, y), g(x1, z1, y), g(x0, z1, y)]], rgb(col))
    for i in range(20): flat(-206, -174, -410 + i * 50, -360 + i * 50, .25, 'road', '#77705F')
    for i in range(24): flat(-190.5, -189.5, -396 + i * 41, -376 + i * 41, .3, 'concrete', '#D8D2C2')
    for i in range(8): [flat(-203 + i * 4, -200.8 + i * 4, z, z + 30, .3, 'concrete', '#D8D2C2') for z in (-405, 552)]
    flat(-174, -100, 70, 86, .24, 'road', '#77705F'); flat(-120, -78, 30, 130, .24, 'concrete', '#9E9684')
    for z in (44, 80, 116):
        u = np.linspace(0, math.pi, 13); P = np.stack([np.stack([MX - (-72 - np.cos(u) * 0 + q), 24 - (z + np.cos(u) * 14), np.sin(u) * 11], 1) for q in (0, 9, 18, 27)]); grid(P, 'metal', rgb('#A39C88'), both=True)
    t = np.linspace(0, 1, 48); xr = 68 + 90 * np.sin(t * 3) * t; grid(np.stack([np.stack([MX - xr + e, 24 + 8 + t * 700, 0 * t + .5], 1) for e in (3.2, 0, -3.2)]), 'road', rgb('#8D806A'))
    r = random.Random(6)
    for i in range(46): x, z = 250 + r.gauss(0, 60), 330 + r.gauss(0, 50); h = r.uniform(3, 7.5); bx(x, h / 2 + .5, z, r.uniform(7, 14), h + 3, r.uniform(7, 13), 'plaster', rgb(r.choice(('#B79F7C', '#A98363', '#C2AC88'))), yaw=r.gauss(0, .2), ch=0)
    for i in range(700):
        q = 75 + 260 * r.random() ** 1.5; b = r.random() * 6.283; x, z = cx + math.cos(b) * q * 1.1, cz + math.sin(b) * q * 1.2
        if -8 < x < W + 8 and -10 < z < D + 8 or -212 < x < -40: continue
        k = np.random.default_rng(i); p = k.normal(0, 1, (8, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; e = r.uniform(.4, 1.8); hull(p * (e, e, e * .6) + g(x, z, .4), 'concrete' if i % 3 else 'cloth', rgb('#8E7A5C' if i % 3 else '#74704A'))
    geo.force = None

def build():
    ground(); gate(); shooting_range(); shoot_house(); driving(); medic(); compound(); rim(); far(); return parts, solid

if __name__ == '__main__':
    P, S = build(); by = {}
    for (m, b, s), v in P.items():
        n = sum(len(a[0]) for a in v)
        for k in (m, 'band%d' % b, s, 'all'): by[k] = by.get(k, 0) + n
    print(by, len(S)); print('doors', doors); print('windows', windows)
