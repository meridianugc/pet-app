"""Outside the mine, at night: 190 metres of hard salt between two pans of black brine, from the mouth of the mine to the border
wire. Light by ../karsa/bake.py, with the moon where Karsa's sun stands:
    cd ../karsa && PYTHONPATH=../mine python3 bake.py <out> <tiles> saltflat

Written in the game's own metres: x to the right, z the way you walk, y up. g() turns that to Blender's space."""
import math, random, numpy as np
from scipy.spatial import Voronoi
import geo
from geo import put, cbox, hull, tube, noise2, rgb, wire, parts, solid

MX, END, SIZE = 0.0, 190.0, 1024
geo.MATS += [m for m in ('salt', 'saltfloor') if m not in geo.MATS]; geo.TILE.update(salt=8.4, saltfloor=6.0, dirt=6.0)
AIM = dict(salt=.52, saltfloor=.50, dirt=.16, road=.03, cloth=.14, concrete=.24)
FRONT = lambda name, axis, c: 6
def g(x, z, y=0.): return np.stack(np.broadcast_arrays(MX - np.asarray(x, float), 24. - np.asarray(z, float), np.asarray(y, float)), -1)
def grid(P, mat, col, to=(0, 0, 1), both=False, small=False):
    "a sheet that shows its face to that side: the game doesn't draw backs"
    P = np.asarray(P, float); N = np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1)).sum((0, 1))
    if N @ np.asarray(to, float) < 0: P = P[:, ::-1]; col = col[:, ::-1] if np.ndim(col) == 3 else col
    geo.grid(P, mat, col, both=both, small=small)
def way(z): z = np.asarray(z, float); return 5.2 * np.sin(z / 33.) + 1.6 * np.sin(z / 12. + 1) - 1.6 * math.sin(1)
def half(z, s): z = np.asarray(z, float); return 6.6 + 3.4 * noise2(z * .07 + 40, 0 * z + s * 9 + 20, 5, 3) + 1.1 * noise2(z * .5 + 11, 0 * z + s * 4 + 30, 6, 2) - 1.6 + 6 * np.exp(-((z - 0) / 9.) ** 2) + 9 * np.clip((z - 172) / 10, 0, 1)      # how wide the hard salt is on that side
def crust(x, z): return .05 * (noise2(x * .5 + 60, z * .5 + 60, 7, 3) - .5) + .02 * (noise2(x * 2.2 + 60, z * 2.2 + 60, 8, 2) - .5)

def ground():
    geo.mapped = True      # shadows of the fence, the poles and the heaps lie on it
    zs = np.arange(-12, END + 8.1, 1.0); t = np.linspace(-1, 1, 25); Z, T = np.meshgrid(zs, t, indexing='ij'); lo, hi = half(Z, -1), half(Z, 1); X = way(Z) + np.where(T < 0, T * lo, T * hi); X = way(Z) + (X - way(Z)) * 1.0; n = noise2(X * .5 + 50, Z * .5 + 50, 9, 4); m = noise2(X * .09 + 50, Z * .09 + 50, 10, 3); e = np.clip((np.abs(T) - .86) / .14, 0, 1)
    c = np.array(rgb('#DAD6CE')) * (.74 + .34 * n[..., None]) * (1 - .16 * np.clip(m - .5, 0, 1)[..., None] * 3); c = c * (1 - .4 * e[..., None]) + np.array(rgb('#8E8A84')) * .4 * e[..., None]; grid(g(X, Z, crust(X, Z) - .16 * e ** 2), 'saltfloor', c); geo.mapped = False
    # the brine: black, flat, a hand below you, and the white rim it leaves
    for s in (-1, 1):
        q = np.array([0, 2, 5, 10, 20, 38]); Z, Q = np.meshgrid(np.arange(-12, END + 8.1, 4.), q, indexing='ij'); grid(g(way(Z) + s * (half(Z, s) - .5 + Q), Z, -.10 + 0 * Z), 'road', np.array(rgb('#1A2028')))
        # past the brine the salt goes on, as far as there's any light
        q = np.array([0, 3, 9, 20, 40, 75, 130]); Z, Q = np.meshgrid(np.arange(-40, END + 121, 8.), q, indexing='ij'); n = noise2(Q * .1 + 9, Z * .08 + 40, 12, 3)[..., None]; grid(g(way(np.clip(Z, -12, END + 8)) + s * (half(np.clip(Z, -12, END + 8), s) + 27 + 5 * noise2(Z * .05 + 40, 0 * Z + s + 5, 13, 2) + Q), Z, .02 + .0 * Q), 'saltfloor', np.array(rgb('#D2CEC8')) * (.7 + .4 * n))
    Z, X = np.meshgrid(np.array([END + 7, END + 20, END + 45, END + 80, END + 130]), np.linspace(-60, 60, 13), indexing='ij'); grid(g(X, Z, 0 * X), 'saltfloor', np.array(rgb('#CFCBC4')))
def ridges():
    "the crust breaks into plates, and salt pushes up along the cracks"
    r = np.random.default_rng(6); P = []
    for z in np.arange(-10, END + 6, 2.3):
        for x in np.arange(-17, 17, 2.3): P.append((way(z) + x + r.uniform(-.8, .8), z + r.uniform(-.8, .8)))
    P = np.array(P); V = Voronoi(P); T = []; col = []
    for a, b in V.ridge_vertices:
        if a < 0 or b < 0: continue
        a, b = V.vertices[a], V.vertices[b]; m = (a + b) / 2; s = 1 if m[0] > way(m[1]) else -1
        if not -9 < m[1] < END + 5 or abs(m[0] - way(m[1])) > half(m[1], s) - .7 or np.hypot(*(a - b)) < .25: continue
        L = np.hypot(*(b - a)); n = max(1, int(L / .8)); d = (b - a) / L; o = np.array([-d[1], d[0]]); t = np.linspace(0, 1, n + 1); w = .10 + .07 * r.random(n + 1); h = (.035 + .06 * r.random(n + 1)) * np.minimum(1, 4 * np.minimum(t, 1 - t) + .55); C = a + (b - a) * t[:, None] + o * r.normal(0, .035, (n + 1, 1)); y = crust(C[:, 0], C[:, 1])
        l, k, q = g(*(C - o * w[:, None]).T, y - .012), g(*C.T, y + h), g(*(C + o * w[:, None]).T, y - .012); c = np.array(rgb('#F2EFEA')) * r.uniform(.85, 1.05); grid(np.stack([l, k, q], 1), 'saltfloor', np.clip(c, 0, 1))
def cone(x, z, rad, h, r):
    a = np.arange(22) * 2 * math.pi / 22; q = np.linspace(0, 1, 7); s = r.randrange(99); P = np.array([[g(x + rad * k * math.cos(u) * (1 + .16 * (noise2(np.array([u + 3]), np.array([k * 3]), s, 2)[0] - .5)), z + rad * k * math.sin(u) * (1 + .16 * (noise2(np.array([u + 3]), np.array([k * 3 + 5]), s, 2)[0] - .5)), h * (1 - k) ** 1.08 - .05) for u in a] for k in q]); geo.grid(P, 'salt', rgb('#EFEBE5', r.uniform(.9, 1)), wrap=True); F = parts_last('salt')
    if F < 0: raise SystemExit('a heap is inside out')
def parts_last(mat): k = [v for q, v in parts.items() if q[0] == mat][-1][-1]; t = k[0]; return np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])[:, 2].sum()
def stone(p, size, r, col, mat='salt', flat=.7): k = np.random.default_rng(r.randrange(1 << 30)); q = k.normal(0, 1, (13, 3)); q /= np.linalg.norm(q, axis=1)[:, None]; hull(p + q * np.array([size, size * r.uniform(.7, 1.3), size * flat]) * k.uniform(.8, 1.1, (13, 1)), mat, np.clip(np.array(col) * r.uniform(.75, 1.05), 0, 1))
def beam(a, b, w, col='#5E5650'): a, b = np.array(a, float), np.array(b, float); tube([a, b], w, 'metal', rgb(col), 6)

def mouth():
    "the hill the mine goes into, its concrete mouth, and the tower over the shaft"
    r = random.Random(3); th = np.linspace(-1.35, 1.35, 41); q = np.linspace(0, 1, 11); A, Q = np.meshgrid(th, q, indexing='ij'); n = noise2(A * 3 + 9, Q * 4 + 9, 21, 4); open_ = np.exp(-(A / .13) ** 4)
    R = 13.5 + 26 * Q + 3 * (n - .5); X = np.sin(A) * R * 1.5; Z = 5.5 - np.cos(A) * R - 1.8 * open_ * (Q < .16); Y = -.3 + 13 * Q ** .75 * (.75 + .5 * n) * (1 - .25 * np.abs(A)); hole = (np.abs(A) < .15) & (Q < .32)
    c = np.array(rgb('#9A8C7A')) * (.7 + .6 * n[..., None]); w = np.clip((noise2(X * .2 + 40, Y * .8 + 40, 23, 3) - .5) * 4, 0, 1)[..., None]; c = c * (1 - w) + np.array(rgb('#DAD2C6')) * w; P = g(X, Z, Y)
    i0 = np.flatnonzero(np.abs(th) < .15); a, b = i0[0], i0[-1]; to = g(0, 1) - g(0, 0) + np.array([0, 0, .4]); grid(P[:a + 1], 'dirt', c[:a + 1], to); grid(P[b:], 'dirt', c[b:], to); grid(P[a:b + 1, 3:], 'dirt', c[a:b + 1, 3:], to)
    z0 = -8.0
    for s in (-1, 1): cbox(g(s * 4.6, z0 - 1.5, 2.6), (4.6, 5.0, 5.6), 'concrete', rgb('#8C877E'), ch=.05); cbox(g(s * 2.42, z0 + 1.0, 1.9), (.22, .3, 3.8), 'metal', rgb('#5E564A'), ch=.02)
    cbox(g(0, z0 - 1.5, 4.9), (4.8, 5.0, 1.9), 'concrete', rgb('#8C877E', .95), ch=.05); cbox(g(0, z0 + 1.12, 4.9), (3.2, .06, .9), 'metal', rgb('#9A7A30'), (0, .02, 0), ch=.01); cbox(g(0, z0 - 3.9, 2), (4.9, .1, 4.4), 'road', rgb('#14100E'), ch=.01)
    for i in range(7): cbox(g(-2.2 + i * .74, z0 + 1.16, 3.78), (.36, .05, .28), 'metal', rgb('#C9A23A' if i % 2 else '#2A2826'), ch=.004, small=True)
    # the headframe: four legs, two braces, the wheels at the top
    b = g(-15, -20, 6.5); T = b + np.array([0, 0, 19.])
    for u in (-3, 3):
        for v in (-3, 3): beam(b + (u, v, -4), T + (u * .35, v * .35, 0), .17)
        beam(T + (u * .35, 0, -1), g(-15, -6, 1.5) + (u * 1.2, 0, 0), .16)
    for k in np.linspace(.12, .92, 6):
        w = 3 * (1 - k) + 1.05 * k; z = (T - b)[2] * k; w2 = 3 * (1 - k - .16) + 1.05 * (k + .16)
        for e in (-1, 1): beam(b + (-w, e * w, z), b + (w, e * w, z), .08); beam(b + (e * w, -w, z), b + (e * w, w, z), .08); beam(b + (-w, e * w, z), b + (w2, e * w2, z + 3.04), .05); beam(b + (e * w, w, z), b + (e * w2, -w2, z + 3.04), .05)
    for e in (-.6, .6): u = np.linspace(0, 2 * math.pi, 27); tube([T + (e, 1.7 * math.cos(k), 1.4 + 1.7 * math.sin(k)) for k in u], .10, 'metal', rgb('#4A443E'), 6); [tube([T + (e, 0, 1.4), T + (e, 1.7 * math.cos(k), 1.4 + 1.7 * math.sin(k))], .04, 'metal', rgb('#4A443E'), 5) for k in np.arange(8) * .785]
    cbox(T + (0, 0, .0), (3.2, 3.4, .25), 'metal', rgb('#5E564A'), ch=.03); tube([T + (0, 1.7, 1.4), g(-15, 8, 2.5)], .02, 'metal', rgb('#2A2622'), 4)
    cbox(g(-17, 8, 1.7), (7, 5, 3.4), 'concrete', rgb('#837C70'), ch=.04); cbox(g(-17, 8, 3.7), (7.8, 5.8, .12), 'metal', rgb('#6E4A36'), (0, .10, 0), ch=.02); solid.append((14, 20.5, 13.5, 18.5)) if False else None
    for i in range(46): a = r.uniform(-1.2, 1.2); q = r.uniform(12.2, 14); x = math.sin(a) * q * 1.5; z = 5.5 - math.cos(a) * q; stone(g(x, z, .1), abs(r.gauss(.2, .3)) + .1, r, rgb(r.choice(['#A5927C', '#D9D0C4']))) if abs(x) > 3.2 else None

def hills():
    "the range the mine is under, behind it and falling away to both sides"
    x = np.linspace(-190, 190, 77); q = np.linspace(0, 1, 9); X, Q = np.meshgrid(x, q, indexing='ij'); n = noise2(X * .028 + 40, Q * 3 + 20, 31, 5); H = (10 + 34 * noise2(X * .016 + 40, 0 * X + 5, 32, 4)) * np.clip(1.25 - np.abs(X) / 210, .2, 1)
    Z = -16 - 62 * Q + .0011 * X ** 2 - 14 * (n - .5); Y = -1 + H * Q ** .8 * (.7 + .6 * n); c = np.array(rgb('#85786A')) * (.6 + .8 * n[..., None]); k = np.clip((noise2(X * .05 + 40, Y * .4 + 40, 33, 3) - .52) * 5, 0, 1)[..., None]; grid(g(X, Z, Y), 'dirt', np.clip(c * (1 - k) + np.array(rgb('#CFC6BA')) * k, 0, 1), g(0, 1) - g(0, 0) + np.array([0, 0, .4]))
def works():
    r = random.Random(12)
    # heaps somebody raked up in rows and never came back for
    for z in range(22, 160, 9):
        for s in (-1, 1):
            if r.random() < .28: continue
            zz = z + r.uniform(-1.4, 1.4); d = float(half(zz, s)); x = float(way(zz)) + s * (d - 2.0 - r.random() * .5); cone(x, zz, 1.25, r.uniform(1.0, 1.5), r); spots.append((x, zz, 1.05))
    for z in range(14, 176, 13):      # and more of them standing in the brine
        for s in (-1, 1): cone(float(way(z)) + s * (float(half(z, s)) + r.uniform(4, 20)), z + r.uniform(-4, 4), r.uniform(1.2, 2.0), r.uniform(1.0, 1.9), r)
    # stakes with rope between them, along the edge on the left; half are down
    last = None
    for z in np.arange(12, 168, 4.6):
        x = float(way(z)) - float(half(z, -1)) + .35; h = r.uniform(.8, 1.15); lean = np.array([r.gauss(0, .12), r.gauss(0, .12), h])
        if r.random() < .22: last = None; continue
        b = g(x, z, -.2); tube([b, b + lean * .5, b + lean + (0, 0, .2)], [.045, .042, .035], 'wood', rgb('#7A6A54', r.uniform(.7, 1.1)), 6); stone(g(x, z, -.02), .13, r, rgb('#EFEBE5')); top = b + lean + (0, 0, .1)
        if last is not None: wire(last, top, .35, .009, 7)
        last = top
    # the line to the pumps: leaning poles
    P = []
    for i in range(8):
        z = 4 + i * 26.0; x = float(way(z)) + float(half(z, 1)) + 2.2; b = g(x, z, -.3); e = b + np.array([r.gauss(0, .35), r.gauss(0, .3), 7.0]); tube([b, (b + e) / 2, e], [.13, .115, .09], 'wood', rgb('#5E5140'), 8); c = e - (0, 0, .4); cbox(c, (1.7, .10, .12), 'wood', rgb('#54432F'), (0, r.gauss(0, .06), 0), ch=.01); P.append([c + (q, 0, .12) for q in (-.72, .72)])
    for a, b in zip(P, P[1:]): [wire(a[k], b[k], .9, .011, 9) for k in (0, 1)]
    # a pump that stopped, and a barge on its side
    x, z = float(way(64)) + 14, 64; cbox(g(x, z, .2), (2.6, 1.6, .5), 'concrete', rgb('#837C70'), ch=.04); tube([g(x - .8, z, .9), g(x + .5, z, .9)], .38, 'metal', rgb('#7A4A34'), 14); [tube([g(x + .5, z, .9), g(x + 1.6, z, .9), g(x + 3, z, -.2)], .12, 'metal', rgb('#6E5A46'), 8)]
    b = g(float(way(118)) - 15, 118, .1); hull([b + (sx * a, y, z) for sx in (-1, 1) for a, y, z in ((1.5, -3, 1.0), (1.5, 3.2, 1.0), (1.0, -2.6, -.3), (1.0, 2.6, -.3), (.3, 4.2, 1.2))], 'wood', rgb('#5E4C38'))
def border():
    "a wire fence somebody drove a truck through, once; a hut and a lamp on the other side"
    r = random.Random(5); z = 181.0; pts = []
    for i in range(-15, 16):
        x = i * 2.6 + float(way(z)); gap = abs(i) == 0; b = g(x, z + r.uniform(-.05, .05), -.2)
        if i in (0,): continue
        lean = r.uniform(.4, .9) if abs(i) == 1 else r.gauss(0, .04); e = b + np.array([-math.copysign(lean, i) * -1.2, r.gauss(0, .05), 2.35 - lean * .4]); tube([b, e], .035, 'metal', rgb('#6E655A'), 6); pts.append((i, b, e))
    for (i, b, e), (j, b2, e2) in zip(pts, pts[1:]):
        if i < 0 < j: continue
        for k in (.18, .36, .54, .72, .9): a, c = b + (e - b) * k, b2 + (e2 - b2) * k; wire(a, c, .06, .006, 4); [tube([a + (c - a) * t + (0, 0, -.05), a + (c - a) * t + (.03, .02, .05)], .005, 'metal', rgb('#8A8378'), 3) for t in (.2, .4, .6, .8)]
        x0, x1 = sorted((24 * 0 - b[0], -b2[0])); solid.append((min(b[0], b2[0]), max(b[0], b2[0]), 24 - z - .15, 24 - z + .15))
    for s in (-1, 1): wire(pts[14][2] if s < 0 else pts[15][2], g(float(way(z)) + s * 1.0, z + 3 * s, .02), .1, .006, 6)
    x = float(way(188)) + 8; cbox(g(x, 193, 1.35), (3.4, 2.8, 2.7), 'plaster', rgb('#B9B4A8'), ch=.03); cbox(g(x, 193, 2.8), (4.0, 3.4, .14), 'metal', rgb('#6E4A36'), (0, .07, 0), ch=.02); cbox(g(x - 1.72, 193, 1.5), (.05, .9, .7), 'cloth', rgb('#E8D8A8'), ch=.01); cbox(g(x, 191.58, 1.05), (.9, .05, 2.0), 'wood', rgb('#4E5A50'), ch=.01); solid.append((-x - 1.8, -x + 1.8, 24 - 194.5, 24 - 191.5))
    b = g(x - 3.6, 189.5, -.2); tube([b, b + (0, 0, 6)], .07, 'metal', rgb('#6E655A'), 8); cbox(b + (.35, 0, 6), (.8, .22, .14), 'metal', rgb('#5E564A'), ch=.02); cbox(g(x - 5.4, 189.4, 1.4), (1.5, .05, 1.0), 'metal', rgb('#D6D2C6'), ch=.01); [tube([g(x - 5.4 + u, 189.4, -.1), g(x - 5.4 + u, 189.4, 1.9)], .03, 'metal', rgb('#6E655A'), 6) for u in (-.6, .6)]
spots = []
def build(): ground(); ridges(); mouth(); hills(); works(); border(); return parts, solid
def edges():
    "how far you can walk to each side, metre by metre, and the heaps in the way"
    out = []
    for z in range(-6, 189): q = np.linspace(z, z + 1, 5); m = z < 1; out += [f"left {max(float((way(q) - half(q, -1)).max()) + .75, -6.5 if m else -99):.2f} {z} 0", f"right {min(float((way(q) + half(q, 1)).min()) - .75, 6.5 if m else 99):.2f} {z} 0"]
    r = random.Random(12); works() if not spots else None; return '\n'.join(out + [f"heap {x:.2f} {z:.2f} 0" for x, z, _ in spots]) + '\n'
if __name__ == '__main__' and 'edges' in __import__('sys').argv: print(edges(), end='')      # from ../karsa: PYTHONPATH=.:../mine python3 ../mine/saltflat.py edges > spots.txt
elif __name__ == '__main__':
    P, S = build(); print('triangles', sum(len(a[0]) for v in P.values() for a in v), {m: sum(len(a[0]) for q in P if q[0] == m for a in P[q]) for m in {q[0] for q in P}}, len(S))
