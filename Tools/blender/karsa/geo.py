"""Karsa, one war street: every wall, stone and wire as plain triangles, light enough for a phone.

Blender's space here: the street runs toward -y, z is up, metres. bake.py lights it, pack.py writes it for the game.
Pieces are filed by material and by how far down the street they are, so what's behind you isn't drawn.
"""
import math, random, sys, numpy as np
from scipy.spatial import ConvexHull
from shapely.geometry import Polygon, box as sbox, Point
from shapely.ops import unary_union
from shapely import affinity
import mapbox_earcut as ec

Y0, Y1, BAND = 24.0, -120.0, 24.0          # the street's near and far ends, and how long one piece of it is
MATS = ['plaster', 'concrete', 'brick', 'road', 'dirt', 'metal', 'wood', 'cloth']
TILE = dict(plaster=6.0, concrete=4.0, brick=1.6, road=7.0, dirt=5.0, metal=1.6, wood=1.6, cloth=1.0)
parts = {}      # (material, band, small) -> list of (pos, normal, uv, colour)
solid = []      # rectangles you can't walk through: x0, x1, y0, y1
off = (0.0, 0.0)

def rgb(h, k=1.0): return tuple(min(1, int(h[i:i+2], 16) / 255 * k) for i in (1, 3, 5))

CITY = 'city' in sys.argv      # the same street standing in the whole city (city.py): the square, not a dead end, past its end
force = None        # a band of its own for what's far off, so what's near keeps its fine steps
mapped = False      # True while laying walls, floors and ground: those get light at 5 cm steps, the rest at their corners
def put(mat, tri, col, nor=None, small=False, uv=None, shift=None):
    "tri: n*3*3 corners. nor the same shape for round things, flat otherwise"
    tri = np.asarray(tri, float).reshape(-1, 3, 3)
    n = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); l = np.linalg.norm(n, axis=1); ok = l > 1e-9
    tri, n, l = tri[ok], n[ok], l[ok]; n = n / l[:, None]
    if nor is not None and uv is None:      # with its normals given, a corner the wrong way round is turned to face them
        nor = np.asarray(nor, float).reshape(-1, 3, 3).copy(); q = np.flatnonzero(ok)[(n * nor[ok].mean(1)).sum(1) < -.02]; w = (n * nor[ok].mean(1)).sum(1) < -.02; tri[w] = tri[w][:, ::-1]; n[w] *= -1; nor[q] = nor[q][:, ::-1]
        if np.ndim(col) == 3: col = np.asarray(col).copy(); col[q] = col[q][:, ::-1]
    if not len(tri): return
    N = np.repeat(n[:, None], 3, 1) if nor is None else np.asarray(nor, float).reshape(-1, 3, 3)[ok]
    a = np.abs(n); ax = np.where(a[:, 2] > .72, 2, np.where(a[:, 0] >= a[:, 1], 0, 1))      # which way the surface is laid on
    c = np.broadcast_to(np.asarray(col, float), (len(tri), 3, 3)) if np.ndim(col) < 3 else np.asarray(col)[ok]
    b = np.clip(((Y0 - tri[:, :, 1].mean(1)) // BAND).astype(int), 0, 6)
    if force is not None: b[:] = force
    for k in np.unique(b): m = b == k; parts.setdefault((mat, int(k), 'map' if mapped else 'small' if small else 'big'), []).append((tri[m], N[m], ax[m], c[m]))

# ---------- shapes ----------
def rot(rx=0, ry=0, rz=0):
    cx, sx, cy, sy, cz, sz = math.cos(rx), math.sin(rx), math.cos(ry), math.sin(ry), math.cos(rz), math.sin(rz)
    return np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]) @ np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])

def hull(pts, mat, col, small=True, shift=None):
    pts = np.asarray(pts, float); h = ConvexHull(pts); t = pts[h.simplices]; n = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); f = (n * h.equations[:, :3]).sum(1) < 0; t[f] = t[f][:, ::-1]; put(mat, t, col, small=small, shift=shift)

def cbox(c, s, mat, col, r=(0, 0, 0), ch=.02, small=False, jit=0, rnd=None, shift=None, skip=()):
    "a box with its edges taken off, so they catch the light. skip: sides nobody sees ('-x', '+z'...)"
    s = np.asarray(s, float) / 2; ch = min(ch, s.min() * .6); R = rot(*r); c = np.asarray(c, float)
    T = []; N = []
    sk = {('x', 'y', 'z').index(k[1]) * 2 + (k[0] == '+') for k in skip}
    def P(i, sg, j, a, k, b):
        v = np.zeros(3); v[i], v[j], v[k] = sg, a, b; return v
    q = {}
    for i in range(3):
        j, k = (i + 1) % 3, (i + 2) % 3
        for sg in (-1, 1):
            f = [P(i, sg * s[i], j, a * (s[j] - ch), k, b * (s[k] - ch)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            q[i, sg] = f
            if i * 2 + (sg > 0) in sk: continue
            f = f if sg > 0 else f[::-1]; n = np.zeros(3); n[i] = sg
            T += [[f[0], f[1], f[2]], [f[0], f[2], f[3]]]; N += [[n] * 3] * 2
    if ch > .004:
        for i in range(3):
            j, k = (i + 1) % 3, (i + 2) % 3
            for a in (-1, 1):
                for b in (-1, 1):
                    if j * 2 + (a > 0) in sk or k * 2 + (b > 0) in sk: continue
                    L = s[i] - ch; p = [P(i, -L, j, a * s[j], k, b * (s[k] - ch)), P(i, L, j, a * s[j], k, b * (s[k] - ch)), P(i, L, j, a * (s[j] - ch), k, b * s[k]), P(i, -L, j, a * (s[j] - ch), k, b * s[k])]
                    nj = np.zeros(3); nj[j] = a; nk = np.zeros(3); nk[k] = b; g = [nj, nj, nk, nk]
                    if np.dot(np.cross(p[1] - p[0], p[2] - p[0]), nj + nk) < 0: p, g = p[::-1], g[::-1]
                    T += [[p[0], p[1], p[2]], [p[0], p[2], p[3]]]; N += [[g[0], g[1], g[2]], [g[0], g[2], g[3]]]
    if ch > .0205:      # the corners themselves, once they're big enough to see through
        for e in np.array(np.meshgrid((-1, 1), (-1, 1), (-1, 1))).T.reshape(-1, 3):
            if any(i * 2 + (e[i] > 0) in sk for i in range(3)): continue
            p = [np.where(np.arange(3) == i, e * s, e * (s - ch)) for i in range(3)]; p = p if np.prod(e) > 0 else p[::-1]; T += [p]; N += [[e / 3 ** .5] * 3]
    T = np.array(T); N = np.array(N)
    if jit and rnd is not None:
        g = np.random.default_rng(rnd.randrange(1 << 30)); key = np.sign(T).astype(int); J = g.normal(0, jit, (3, 3, 3, 3)); T = T + J[key[..., 0] + 1, key[..., 1] + 1, key[..., 2] + 1]
    put(mat, T @ R.T + c, col, N @ R.T, small, shift=shift)

def tube(pts, r, mat, col, n=6, small=True, caps=False):
    pts = np.asarray(pts, float); m = len(pts); d = np.gradient(pts, axis=0); d /= np.linalg.norm(d, axis=1)[:, None] + 1e-9; r = np.broadcast_to(r, m)
    up = np.array([0, 0, 1.]) if abs(d[0][2]) < .9 else np.array([1., 0, 0]); V = []; NN = []
    for i in range(m):
        x = np.cross(d[i], up); x /= np.linalg.norm(x) + 1e-9; y = np.cross(x, d[i]); up = y; a = np.arange(n) * 2 * math.pi / n; k = np.cos(a)[:, None] * x + np.sin(a)[:, None] * y; V.append(pts[i] + k * r[i]); NN.append(k)
    grid(np.array(V), mat, col, np.array(NN), small, wrap=True)
    if caps:
        for e, s in ((0, 1), (m - 1, -1)): v = V[e]; put(mat, [[pts[e], v[(i + 1) % n], v[i]][::-s] for i in range(n)], col, small=small)

def grid(P, mat, col, N=None, small=False, wrap=False, both=False, uv=None):
    "a sheet of points a*b, smooth"
    P = np.asarray(P, float); A, B = P.shape[:2]
    if N is None:
        du = np.gradient(P, axis=0); dv = np.gradient(P, axis=1); N = np.cross(du, dv); N /= np.linalg.norm(N, axis=2)[..., None] + 1e-9
    W = B if wrap else B - 1; i, j = np.meshgrid(np.arange(A - 1), np.arange(W), indexing='ij'); i, j = i.ravel(), j.ravel(); k = (j + 1) % B
    I = np.stack([np.stack([i, i + 1, i + 1], 1), np.stack([i, i + 1, i], 1)], 1).reshape(-1, 3); J = np.stack([np.stack([j, j, k], 1), np.stack([j, k, k], 1)], 1).reshape(-1, 3)
    t = P[I, J]; n = N[I, J]; f = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); s = (f * n.mean(1)).sum(1) < 0; t[s] = t[s][:, ::-1]; n[s] = n[s][:, ::-1]
    c = col
    if np.ndim(col) == 3: c = np.asarray(col)[I, J].copy(); c[s] = c[s][:, ::-1]
    u = None
    if uv is not None: u = np.asarray(uv)[I, J].copy(); u[s] = u[s][:, ::-1]
    put(mat, t, c, n, small, u)
    if both: put(mat, t[:, ::-1] - n[:, ::-1] * .005, c if np.ndim(c) < 3 else c[:, ::-1], -n[:, ::-1], small, None if u is None else u[:, ::-1])

def cut(poly):
    "a flat shape as triangles"
    out = []
    for p in (poly.geoms if hasattr(poly, 'geoms') else [poly]):
        if p.geom_type != 'Polygon' or p.area < 1e-4: continue
        p = p.simplify(.004); 
        if p.is_empty or p.geom_type != 'Polygon': continue
        rings = [np.array(p.exterior.coords)[:-1]] + [np.array(r.coords)[:-1] for r in p.interiors]; v = np.concatenate(rings); e = np.cumsum([len(r) for r in rings]).astype(np.uint32); t = ec.triangulate_float64(v, e).reshape(-1, 3); q = v[t]
        a = (q[:, 1, 0] - q[:, 0, 0]) * (q[:, 2, 1] - q[:, 0, 1]) - (q[:, 1, 1] - q[:, 0, 1]) * (q[:, 2, 0] - q[:, 0, 0]); q[a < 0] = q[a < 0][:, ::-1]; out.append(q)
    return np.concatenate(out) if out else np.zeros((0, 3, 2))

def sheet(poly, O, U, W, mat, col, thick=0, edge=None, ecol=None, back=True, small=False, shift=None):
    "a flat shape standing in the world (U, W its axes), with its thickness going behind it"
    O, U, W = (np.asarray(q, float) for q in (O, U, W)); N = np.cross(U, W); t = cut(poly)
    global mapped
    if not len(t): return
    mapped = not small
    f = O + t[..., :1] * U + t[..., 1:] * W; put(mat, f, col, small=small, shift=shift)
    if thick:
        if back: put(mat, f[:, ::-1] - N * thick, col, small=small, shift=shift)
        mapped = False
        E = []
        for p in (poly.geoms if hasattr(poly, 'geoms') else [poly]):
            if p.geom_type != 'Polygon' or p.area < 1e-4: continue
            p = p.simplify(.004)
            from shapely.geometry.polygon import orient
            p = orient(p)
            for r in [p.exterior] + list(p.interiors):
                q = np.array(r.coords)
                for a, b in zip(q, q[1:]):
                    A = O + a[0] * U + a[1] * W; B = O + b[0] * U + b[1] * W; E += [[A, A - N * thick, B - N * thick], [A, B - N * thick, B]]
        put(edge or mat, E, ecol if ecol is not None else col, small=small, shift=shift)
    mapped = False

def noise1(x, seed):
    g = np.random.default_rng(seed); t = g.random(4096); i = np.floor(x).astype(int); f = x - i; f = f * f * (3 - 2 * f); return t[i % 4096] * (1 - f) + t[(i + 1) % 4096] * f
def noise2(x, y, seed=0, oct=4, gain=.5):
    out = 0; a = 1; s = 0; g = np.random.default_rng(seed); t = g.random((256, 256))
    for _ in range(oct):
        i, j = np.floor(x).astype(int), np.floor(y).astype(int); f, h = x - i, y - j; f = f * f * (3 - 2 * f); h = h * h * (3 - 2 * h); q = lambda p, r: t[p % 256, r % 256]
        out = out + a * ((q(i, j) * (1 - f) + q(i + 1, j) * f) * (1 - h) + (q(i, j + 1) * (1 - f) + q(i + 1, j + 1) * f) * h); s += a; a *= gain; x, y = x * 2.03 + 17.1, y * 2.03 + 9.7
    return out / s

def blob(r, x, z, rad, n=22, rough=.28):
    a = np.arange(n) * 2 * math.pi / n; g = [rad * (1 + r.uniform(-rough, rough)) for _ in a]; p = Polygon([(x + math.cos(t) * q, z + math.sin(t) * q * .9) for t, q in zip(a, g)]); return p.buffer(0)

# ---------- a building ----------
BAY, FH, TH = 3.1, 3.3, .32
CLOTH = ['#7A2F28', '#2F5963', '#8A7A52', '#57603F', '#6E6A64', '#A08A5C']
def building(side, x, y0, n, floors, wall, trim='#A39A88', seed=1, ruin=.3, shut='#4F6B6A', open_=False, gable=(True, True), holes=2, depth=8.0):
    """side -1: its front looks toward +x. n bays from y0 toward -y. The top is bitten off, shells went through it, and
    the ground floor can be open so you can walk along inside."""
    global off
    r = random.Random(seed); s = side; L = n * BAY; off = (r.uniform(0, 6), r.uniform(0, 4)); wc = rgb(wall); tc = rgb(trim); bk = rgb('#8C5A42'); dk = rgb('#2B2622'); sc = rgb(shut); full = floors * FH
    X = lambda d: x + s * d                   # d metres in behind the front
    # looking at the front, t runs toward -y; the shape's own axes keep its face outward
    if s < 0: O = np.array([x, y0, 0.]); U = np.array([0, -1., 0]); fl = lambda p: affinity.scale(p, -1, 1, origin=(0, 0)); U2 = np.array([0, 1., 0])
    else: O = np.array([x, y0, 0.]); U2 = np.array([0, -1., 0]); fl = lambda p: p
    W = np.array([0, 0, 1.])
    def face(p, d, *a, **k): sheet(fl(p), O + np.array([s * d, 0, 0]), U2, W, *a, **k)
    # the bitten top
    t = np.linspace(0, L, max(8, int(L / .33))); low = np.maximum(0, np.sin(t / BAY * .9 + seed)) ** 1.2 * ruin * full * 1.25; jag = (noise1(t * 1.9, seed) - .5) * 1.5 + (noise1(t * 5.3, seed + 9) - .5) * .5
    top = np.where(low > .35, np.clip(full - low + jag, 1.0, full), full); step = np.repeat(np.round(top * 6) / 6, 1)
    front = Polygon([(0, -.15), (L, -.15)] + [(a, b) for a, b in zip(t[::-1], step[::-1])]).buffer(0); T = lambda a: float(np.interp(a, t, top))
    wins = []; doors = []
    for i in range(n):
        c = (i + .5) * BAY
        for f in range(floors):
            z = f * FH; shop = f == 0; ww = 2.3 if shop else 1.25; a, b = c - ww / 2, c + ww / 2; z0, z1 = z + (-.2 if shop else .95), z + (2.72 if shop else 2.52)
            whole = min(T(a), T(b), T(c)) > z + FH - .3
            wins.append((i, f, a, b, z0, z1, whole))
    gap = unary_union([sbox(a, z0, b, z1) for _, _, a, b, z0, z1, _ in wins]); hit = []
    for _ in range(holes): hx = r.uniform(1, L - 1); hz = r.uniform(1.3, full * .8); hit.append(blob(r, hx, hz, r.uniform(.45, 1.15)))
    hit = unary_union(hit) if hit else Polygon(); torn = hit.buffer(.16, resolution=2)
    if not hit.is_empty: torn = unary_union([blob(r, *p.centroid.coords[0], math.sqrt(p.area / math.pi) * 1.5, 26, .3) for p in (hit.geoms if hasattr(hit, 'geoms') else [hit])]).union(torn)
    crown = front.difference(affinity.translate(front, 0, -.22).union(sbox(-1, -1, L + 1, .5))) if ruin > 0 else Polygon()       # brick shows along the broken top
    crown = unary_union([g for g in (crown.geoms if hasattr(crown, 'geoms') else [crown]) if g.geom_type == 'Polygon' and g.bounds[1] < full - .3]) if not crown.is_empty else crown
    bare = torn.union(crown.intersection(front)) if not crown.is_empty else torn
    body = front.difference(gap).difference(hit)
    skin = body.difference(bare); under = body.intersection(bare)
    face(skin, 0, 'plaster', wc, TH, 'brick', bk); face(under, .03, 'brick', bk, TH - .03, 'brick', rgb('#7A4C38'))
    # floors, ceilings, the back and the dividing walls: what you see through the holes
    dim = rgb(wall, .8); D = depth
    for f in range(1, floors + 1):
        z = f * FH
        up = top > z - .35; e = np.flatnonzero(np.diff(np.concatenate([[0], up.astype(int), [0]]))); runs = [(t[i], t[j - 1]) for i, j in zip(e[::2], e[1::2]) if t[j - 1] - t[i] > .8]
        for a0, a1 in runs:
            whole = a0 < .1 and a1 > L - .1; m = 9; g = lambda: r.uniform(0, .9)
            lft = [(a0 - (0 if a0 < .1 else r.uniform(-.7, .5)), D - (D - TH * .9) * q / m) for q in range(m + 1)]; rgt = [(a1 + (0 if a1 > L - .1 else r.uniform(-.7, .5)), TH * .9 + (D - TH * .9) * q / m) for q in range(m + 1)]
            q = Polygon(lft + rgt).buffer(0); A = np.array([0, -1., 0]); B = np.array([s * 1., 0, 0])
            if np.cross(A, B)[2] < 0: q = affinity.scale(q, -1, 1, origin=(0, 0)); A = -A
            sheet(q.intersection(sbox(.06, -9, L - .06, 99) if A[1] < 0 else sbox(.06 - L, -9, -.06, 99)), (x, y0, z), A, B, 'concrete', rgb(trim, .75), .2, 'concrete', tc)
        if not runs: continue
        a0, a1 = runs[0]
        for _ in range(3 if low.max() > .4 else 0):   # bars sticking out of it
            a = r.uniform(a0, a1); P = np.array([X(TH), y0 - a, z - .1]); d = np.array([-s * .5, r.gauss(0, .2), -.05]); pts = [P]
            for _ in range(3): P = P + d * r.uniform(.25, .5); d = d + np.array([0, r.gauss(0, .3), -.35]); pts.append(P)
            tube(pts, .011, 'metal', rgb('#5A3A28'), 4)
    hb = max(3.0, float(np.percentile(top, 30)))
    face(sbox(0, -.15, L, hb), D, 'plaster', dim)
    for i in range(0, n + 1):
        a = i * BAY; end = i in (0, n)
        if not end and (i % 2 or open_ and False): continue
        h = min(T(max(.05, min(L - .05, a))), hb if not end else 99); 
        # a wall going in from the front, broken down toward the back
        k = 9; prof = [(TH, -.15), (D, -.15)] + [(D - (D - TH) * q / k, max(1.2, h - (abs(noise1(np.array([q * .9]), seed + i)[0] - .5) * 2.6 if ruin > .2 else 0) * (1 if q < k else 0))) for q in range(k + 1)]
        p = Polygon(prof).buffer(0)
        if not end or not gable[0 if i == 0 else 1]:
            if open_ or not end: p = p.difference(sbox(2.6, 0, 6.2, 2.75).union(blob(r, 4.4, 1.7, 1.75)) if open_ else sbox(3.2, 0, 4.2, 2.1))
        elif open_: p = p.difference(blob(r, 4.4, .8, 1.9, 26, .2))      # blown through: the way out
        yy = y0 - a + (TH if i == n else 0) - (0 if end else -.1); A = np.array([s * 1., 0, 0])
        # faces +y (toward you) and back
        q = p; B = np.array([0, 0, 1.])
        if np.cross(A, B)[1] < 0: q = affinity.scale(p, -1, 1, origin=(0, 0)); A = -A
        sheet(q, (x, yy, 0), A, B, 'plaster', wc if end else dim, TH if end else .2, 'brick', bk)
    # dressings
    for i in range(n):
        for f in range(1, floors):
            z = f * FH; a, b = i * BAY, (i + 1) * BAY
            if min(T(a + .02), T((a + b) / 2), T(b - .02)) > z + .1 and not hit.intersects(sbox(a, z - .2, b, z + .1)): cbox((X(-.035), y0 - (a + b) / 2, z - .07), (.11, BAY, .17), 'concrete', tc, ch=.02, skip=('+x',) if s > 0 else ('-x',))
    if low.max() <= .4: cbox((X(-.08), y0 - L / 2, full + .06), (.62, L + .1, .2), 'concrete', tc, ch=.03)
    for i, f, a, b, z0, z1, whole in wins:
        w = sbox(a, z0, b, z1)
        if hit.intersects(w) or not whole and T((a + b) / 2) < z1 + .1: continue
        c = y0 - (a + b) / 2; ww = b - a; hh = z1 - z0
        if f:
            cbox((X(-.06), c, z0 - .04), (.2, ww + .22, .09), 'concrete', tc, ch=.018)
            # frame and what's left of the glass
            for yy in (-ww / 2 + .03, 0, ww / 2 - .03): cbox((X(.13), c + yy, (z0 + z1) / 2), (.06, .055, hh), 'wood', dk, ch=.006, small=True)
            for zz in (z0 + .03, z1 - .03): cbox((X(.13), c, zz), (.06, ww, .055), 'wood', dk, ch=.006, small=True)
            if r.random() < .5:      # shutters, one hanging crooked
                for sg in (-1, 1):
                    if r.random() < .3: continue
                    lean = r.gauss(0, .10) if r.random() < .4 else 0; cc = (X(-.03 - abs(lean) * .3), c + sg * (ww / 2 + .30), (z0 + z1) / 2 - abs(lean) * .8)
                    cbox(cc, (.045, .56, hh), 'wood', sc, (lean, 0, 0), ch=.01, small=True)
                    for q in range(7): cbox((cc[0] - s * .028, cc[1], cc[2] - hh / 2 + .14 + q * (hh - .25) / 6), (.03, .44, .035), 'wood', rgb(shut, .85), (lean, .5 * s, 0), ch=.004, small=True, skip=('+x',) if s > 0 else ('-x',))
            if r.random() < .42:     # curtain blowing out of an empty window
                h0 = r.uniform(.9, 1.5); wd = r.uniform(.5, 1.1); cl = rgb(r.choice(CLOTH)); u, v = np.meshgrid(np.linspace(0, 1, 13), np.linspace(0, 1, 7), indexing='ij'); fx = .2 + .05 * np.sin(u * 19 + i) - .22 * v * v * r.random(); P = np.stack([X(0) + s * fx, c + ww / 2 - .05 - wd * u + .03 * np.sin(v * 5 + u * 9), z1 - .03 - h0 * v - .03 * np.sin(u * 14)], 2); grid(P, 'cloth', cl, small=True, both=True)
            if r.random() < .33:     # air conditioner
                yy = c + r.choice((-1, 1)) * (ww / 2 + .55); zz = z0 + r.uniform(-.2, .5); cbox((X(-.2), yy, zz), (.36, .82, .56), 'metal', rgb('#A8A394'), ch=.03, small=True); cbox((X(-.385), yy, zz), (.02, .56, .44), 'metal', rgb('#2A2A28'), ch=.003, small=True)
                for q in range(6): cbox((X(-.40), yy, zz - .18 + q * .072), (.012, .54, .018), 'metal', rgb('#8E8A7E'), ch=.002, small=True)
                for e in (-.3, .3): cbox((X(-.19), yy + e, zz - .32), (.38, .04, .04), 'metal', dk, ch=.004, small=True)
            if r.random() < .34 and i:      # balcony
                cbox((X(-.5), c, f * FH + .02), (1.0, ww + .8, .15), 'concrete', tc, ch=.025, jit=.012, rnd=r); w2 = (ww + .74) / 2
                for q in range(10):
                    if r.random() < .15: continue
                    cbox((X(-.95), c - w2 + 2 * w2 * q / 9, f * FH + .58), (.025, .025, .98), 'metal', dk, (r.gauss(0, .03), r.gauss(0, .03), 0), ch=.0, small=True)
                for e in (-1, 1):
                    for q in range(4): cbox((X(-.2 - .24 * q), c + e * w2, f * FH + .58), (.025, .025, .98), 'metal', dk, ch=.0, small=True)
                    cbox((X(-.48), c + e * w2, f * FH + 1.08), (.96, .05, .05), 'metal', dk, ch=.006, small=True)
                cbox((X(-.95), c, f * FH + 1.08), (.05, 2 * w2, .05), 'metal', dk, ch=.006, small=True)
        elif not open_:
            k = r.random()
            if k < .62:              # rolled shutter, pulled part of the way or bent in
                h0 = r.choice((2.77, 2.77, 1.9, 1.2)); m = int(h0 / .085); v = np.linspace(0, 1, m * 2 + 1); z = z1 - h0 * v; bend = r.uniform(0, .22) if h0 > 2 else 0; u = np.linspace(-1, 1, 7)
                P = np.stack([X(.12) + s * (np.outer(np.exp(-((v - .6) / .25) ** 2), np.exp(-(u / .5) ** 2)) * bend + (.018 * (np.arange(len(v)) % 2))[:, None]), c + np.broadcast_to(u * ww / 2, (len(v), 7)), np.broadcast_to(z[:, None], (len(v), 7))], 2); Nn = np.broadcast_to(np.array([-s, 0, 0.]), P.shape); grid(P, 'metal', sc, Nn)
                solid.append((min(X(0), X(.4)), max(X(0), X(.4)), c - ww / 2, c + ww / 2))
            else:                    # an empty shop: shelves and whatever is left
                for q in range(3): cbox((X(3.0), c, .55 + q * .55), (.4, 2.4, .04), 'wood', rgb('#6A5138'), (r.gauss(0, .06), 0, 0), ch=.006, small=True)
                for q in range(9): e = r.uniform(.15, .4); cbox((X(r.uniform(.9, 3)), c + r.uniform(-1.1, 1.1), e / 2), (e, e * r.uniform(.6, 1.4), e), r.choice(('wood', 'cloth')), rgb(r.choice(('#6A5138', '#8A7A52', '#57603F', '#7A5A3A'))), (0, 0, r.random() * 3), ch=.015, small=True)
                cbox((X(1.6), c, 2.62), (.08, .5, .06), 'metal', rgb('#8A8A84'), ch=.01, small=True)
            if r.random() < .55:     # torn awning
                l = r.uniform(1.0, 1.55); cl = rgb(r.choice(CLOTH)); u, v = np.meshgrid(np.linspace(0, 1, 17), np.linspace(0, 1, 6), indexing='ij'); z = 2.98 - .7 * v - .10 * np.sin(u * math.pi * 3) ** 2 * v + .04 * np.sin(u * 23 + i) * v; P = np.stack([X(0) - s * l * v, c + (ww / 2 + .15) * (1 - 2 * u), z], 2); st = (np.floor(u * 8) % 2)[..., None]; grid(P, 'cloth', np.array(cl) * st + np.array(rgb('#B8AC90')) * (1 - st), both=True)
                for e in (-1, 1): yy = c + e * (ww / 2 + .13); tube([(X(0), yy, 2.96), (X(-l), yy, 2.25)], .016, 'metal', dk, 5); tube([(X(0), yy, 2.0), (X(-l), yy, 2.25)], .013, 'metal', dk, 5)
            if r.random() < .5: cbox((X(-.07), c, 3.0), (.09, ww + .3, .52), 'metal', rgb(r.choice(('#6E3B30', '#3C5560', '#7A6A3C', '#50583C'))), (r.gauss(0, .015), 0, 0), ch=.015)
        if f == 0 and r.random() < .5: py = c + ww / 2 + .25; h = T(max(0, y0 - py)) * .86; tube([(X(-.07), py, .06), (X(-.07), py, 1.6), (X(-.07), py, h)], .05, 'metal', rgb('#4A4640'), 7)
    if low.max() <= .4 and r.random() < .8:      # tanks and dishes on the roof
        yy = y0 - r.uniform(2, L - 2); tube([(X(2), yy, full), (X(2), yy, full + 1.3)], .55, 'metal', rgb('#8C8674'), 14, False, True)
        for q in range(4): a = q * 1.57 + .6; tube([(X(2) + .5 * math.cos(a), yy + .5 * math.sin(a), full - .1), (X(2) + .45 * math.cos(a), yy + .45 * math.sin(a), full + .4)], .03, 'metal', dk, 4)
    # what stops you: the front wall between its doors, the back, the ends
    a0, a1 = sorted((X(0), X(TH)))
    for i in range(n + 1):
        lo = 0 if i == 0 else (i - .5) * BAY + 1.15; hi = L if i == n else (i + .5) * BAY - 1.15; solid.append((a0, a1, y0 - hi, y0 - lo))
    b0, b1 = sorted((X(D - .1), X(D + .3))); solid.append((b0, b1, y0 - L, y0))
    for i in range(n + 1):
        end = i in (0, n); yy = y0 - i * BAY
        if not end and i % 2: continue
        for d0, d1 in ((0, 2.7), (6.1, D)) if open_ else ((0, D),): c0, c1 = sorted((X(d0), X(d1))); solid.append((c0, c1, yy - .2, yy + .2))
    return top

# ---------- things in the street ----------
def heap(cx, cy, rx, ry, h, n, seed=1, big=.55, col='#9C917C', block=True, yaw=0):
    "a building's worth of stone: a mound, blocks and bricks on it, bars sticking out"
    r = random.Random(seed); c, s = math.cos(yaw), math.sin(yaw); Rz = np.array([[c, -s], [s, c]])
    if h > .1:
        u, v = np.meshgrid(np.linspace(0, 1, 11), np.linspace(0, 2 * math.pi, 27), indexing='ij'); X = np.cos(v) * u; Y = np.sin(v) * u; k = 1 + .28 * (noise2(X * 1.7 + 5, Y * 1.7 + 5, seed, 3) - .5) * u; Z = h * .8 * np.clip(1 - u ** 1.6, 0, 1) * (.65 + .8 * noise2(X * 2.6 + 9, Y * 2.6, seed + 2, 4)) - .05 * u; xy = np.stack([X * rx * k, Y * ry * k], 2) @ Rz.T
        cc = np.array(rgb('#8B7D66')) * (.75 + .5 * noise2(X * 5 + 3, Y * 5, seed + 3, 3))[..., None]; grid(np.concatenate([xy + (cx, cy), Z[..., None]], 2), 'dirt', cc)
    for i in range(n):
        dx, dy = r.gauss(0, .42), r.gauss(0, .42); d = math.hypot(dx, dy)
        if d > 1.25: continue
        e = min(big, .07 + r.expovariate(6.5)); z = h * .72 * max(0, 1 - d ** 1.6) + e * .16; q = Rz @ (dx * rx, dy * ry); at = np.array([cx + q[0], cy + q[1], z]); k = r.uniform(.75, 1.15)
        if r.random() < .25: cbox(at, (.23, .11, .07), 'brick', rgb('#94604A', k), [r.uniform(-.7, .7), r.uniform(-.7, .7), r.random() * 6], ch=.006, small=True)
        elif r.random() < .3 and e > .16: cbox(at, (e * r.uniform(1.4, 2.6), e * r.uniform(.8, 1.3), .14), 'concrete', rgb(col, k), [r.uniform(-.6, .6), r.uniform(-.6, .6), r.random() * 6], ch=.02, small=e < .3, jit=.03, rnd=r)
        else: g = np.random.default_rng(r.randrange(1 << 30)); p = g.normal(0, 1, (11, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; p *= e * .62 * g.uniform(.7, 1.1, (11, 1)) * np.array([1.2, 1, .75]); hull(p @ rot(*g.uniform(0, 6, 3)).T + at, 'concrete', rgb(col, k), small=e < .3, shift=(r.random() * 4, r.random() * 4))
    if h > .4:
        for _ in range(7):
            P = np.array([cx + r.gauss(0, .3) * rx, cy + r.gauss(0, .3) * ry, h * .45]); d = np.array([r.gauss(0, .4), r.gauss(0, .4), .8]); pts = [P]
            for _ in range(4): P = P + d * .3; d = d + np.array([r.gauss(0, .3), r.gauss(0, .3), -.25]); pts.append(P)
            tube(pts, .012, 'metal', rgb('#5A3A28'), 4)
    if block and h > .5: solid.append((cx - rx * .72, cx + rx * .72, cy - ry * .72, cy + ry * .72)) if abs(yaw) < .1 else [solid.append((cx + (Rz @ (0, ry * q))[0] - rx * .5, cx + (Rz @ (0, ry * q))[0] + rx * .5, cy + (Rz @ (0, ry * q))[1] - ry * .22, cy + (Rz @ (0, ry * q))[1] + ry * .22)) for q in (-.5, -.17, .17, .5)]

def block(cx, cy, w, l, yaw):
    "file a turned thing as squares"
    c, s = math.cos(yaw), math.sin(yaw); k = max(1, round(l / max(w, .5)))
    for i in range(k): t = (i + .5) / k * l - l / 2; x, y = cx - s * t, cy + c * t; e = max(w * abs(c) + l / k * abs(s), .3) / 2; f = max(l / k * abs(c) + w * abs(s), .3) / 2; solid.append((x - e, x + e, y - f, y + f))

def barrier(x, y, yaw, seed=1):
    pr = np.array([(-.3, 0), (-.3, .1), (-.14, .32), (-.095, .83), (-.07, .86), (.07, .86), (.095, .83), (.14, .32), (.3, .1), (.3, 0)]); g = np.random.default_rng(seed); m = 13; t = np.linspace(-1, 1, m); R = rot(0, 0, yaw); P = np.zeros((m, len(pr), 3))
    for i, a in enumerate(t):
        chip = 1 - (abs(a) > .97) * .06; P[i, :, 0] = pr[:, 0] * chip + g.normal(0, .006, len(pr)); P[i, :, 1] = a; P[i, :, 2] = pr[:, 1] * (1 - (abs(a) > .97) * .02)
    b = g.integers(2, m - 2); P[b:b + 2, 3:7, 2] -= g.uniform(.05, .12); P[b, 5:8, 0] -= .05
    cc = np.ones((m, len(pr), 3)) * rgb('#A89D88'); N = None; grid(P[:, ::-1] @ R.T + (x, y, 0), 'concrete', cc, None)
    for e in (0, m - 1): v = P[e] @ R.T + (x, y, 0); q = v.mean(0); put('concrete', [[q, v[i + 1], v[i]] if e == 0 else [q, v[i], v[i + 1]] for i in range(len(pr) - 1)], rgb('#A89D88'))
    for a in (-.6, .6): tube(np.array([(0, a - .07, .84), (0, a - .06, .95), (0, a + .06, .95), (0, a + .07, .84)]) @ R.T + (x, y, 0), .011, 'metal', rgb('#5A3A28'), 5)
    block(x, y, .5, 2.0, yaw)

def bag(c, yaw, col, seed, s=(.56, .33, .17)):
    a = np.linspace(-math.pi / 2, math.pi / 2, 6); b = np.linspace(0, 2 * math.pi, 11); u, v = np.meshgrid(a, b, indexing='ij'); f = lambda q, e: np.sign(q) * np.abs(q) ** e; x = f(np.sin(u), .75) * s[0] / 2; y = f(np.cos(u), .5) * f(np.cos(v), .8) * s[1] / 2; z = f(np.cos(u), .6) * f(np.sin(v), .8) * s[2] / 2; g = np.random.default_rng(seed); P = np.stack([x, y, z], 2); P[..., 2] -= .03 * np.cos(x / s[0] * 5) * g.uniform(.2, 1); N = np.stack([x / s[0] ** 2, y / s[1] ** 2, z / s[2] ** 2], 2); N /= np.linalg.norm(N, axis=2)[..., None] + 1e-9; R = rot(g.normal(0, .05), g.normal(0, .05), yaw + g.normal(0, .07)); grid(P @ R.T + c, 'cloth', col, N @ R.T, uv=np.stack([u * .3, v * .09], 2))

def bags(x, y, yaw, l, rows=4, seed=1, curve=0):
    "a sandbag wall, one layer on the next"
    r = random.Random(seed); n = int(l / .52)
    for k in range(rows):
        for i in range(n - (k % 2)):
            t = (i + .5 + .5 * (k % 2)) * .52 - l / 2
            if k == rows - 1 and r.random() < .22: continue
            a = yaw + curve * t; bx = x - math.sin(yaw) * t + math.cos(yaw) * curve * t * t * .5; by = y + math.cos(yaw) * t + math.sin(yaw) * curve * t * t * .5
            for w in ((-.15, .15) if k < 2 else (0,)): bag((bx + math.cos(a) * w, by + math.sin(a) * w, .085 + k * .155), a + math.pi / 2, rgb(r.choice(('#A08B66', '#94815E', '#8C7A58')), r.uniform(.85, 1.05)), r.randrange(1 << 30))
    block(x, y, .6, l, yaw)

def hesco(x, y, w, d, h, seed=1):
    "wire baskets of dirt"
    r = random.Random(seed); n = max(1, round(w / 1.1))
    for i in range(n):
        cx = x - w / 2 + (i + .5) * w / n; cbox((cx, y, h / 2), (w / n - .02, d, h), 'cloth', rgb('#9A8864', r.uniform(.9, 1.05)), ch=.09, jit=.015, rnd=r)
        for q in range(5): z = .1 + q * (h - .2) / 4; [cbox((cx, y + e * (d / 2 + .012), z), (w / n, .014, .014), 'metal', rgb('#5E5A50'), ch=0, small=True) for e in (-1, 1)]
        for q in range(5): e = -w / n / 2 + (q + .5) * w / n / 5; [cbox((cx + e, y + g * (d / 2 + .012), h / 2), (.014, .014, h - .1), 'metal', rgb('#5E5A50'), ch=0, small=True) for g in (-1, 1)]
    u, v = np.meshgrid(np.linspace(-1, 1, 9), np.linspace(-1, 1, 5), indexing='ij'); z = h - .04 + .13 * (1 - np.maximum(np.abs(u), np.abs(v)) ** 3) + .05 * noise2(u * 4 + 5, v * 4 + 5, seed); grid(np.stack([x + u * w / 2 * .97, y + v * d / 2 * .92, z], 2), 'dirt', rgb('#8B7A5C')); solid.append((x - w / 2, x + w / 2, y - d / 2, y + d / 2))

def drum(x, y, col, lie=None, seed=1):
    pr = [(0, .02), (.27, 0), (.29, .02), (.285, .28), (.30, .30), (.285, .32), (.285, .57), (.30, .59), (.285, .61), (.29, .86), (.27, .88), (0, .86)]; a = np.linspace(0, 2 * math.pi, 17); P = np.array([[(q * math.cos(t), q * math.sin(t), z) for t in a[::-1]] for q, z in pr]); R = rot(0, math.pi / 2, lie) if lie is not None else np.eye(3); P = (P - (0, 0, .44 if lie is not None else 0)) @ R.T + (x, y, .29 if lie is not None else 0); grid(P, 'metal', rgb(col)); solid.append((x - .3, x + .3, y - .3, y + .3))

def tyre(x, y, z, r=(0, 0, 0)):
    a = np.linspace(0, 2 * math.pi, 19); b = np.linspace(0, 2 * math.pi, 9); u, v = np.meshgrid(a, b, indexing='ij'); R = rot(*r); P = np.stack([(.26 + .10 * np.cos(v)) * np.cos(u), (.26 + .10 * np.cos(v)) * np.sin(u), .11 * np.sin(v)], 2); grid(P @ R.T + (x, y, z), 'metal', rgb('#1E1D1B'))

def crate(x, y, yaw, s=(.9, .6, .55), z=0, col='#6E5638'):
    R = rot(0, 0, yaw); cbox((x, y, z + s[2] / 2), (s[0] - .04, s[1] - .04, s[2] - .04), 'wood', rgb(col, .8), (0, 0, yaw), ch=.01)
    for e in (-1, 1):
        for q in range(3): cbox(np.array([x, y, z + s[2] * (q + .5) / 3]) + R @ (0, e * (s[1] / 2 - .01), 0), (s[0], .03, s[2] / 3 - .02), 'wood', rgb(col), (0, 0, yaw), ch=.006, small=True)
        for g in (-1, 1): cbox(np.array([x, y, z + s[2] / 2]) + R @ (g * (s[0] / 2 - .05), e * (s[1] / 2 + .012), 0), (.08, .025, s[2]), 'wood', rgb(col, 1.1), (0, 0, yaw), ch=.006, small=True)

def wire(a, b, sag, r=.012, n=10): a, b = np.array(a, float), np.array(b, float); t = np.linspace(0, 1, n + 1)[:, None]; tube(a + (b - a) * t - np.array([0, 0, 1.]) * sag * 4 * t * (1 - t), r, 'metal', rgb('#0E0D0B'), 3)

# ---------- the place ----------
def ground():
    global mapped
    mapped = True
    ys = np.arange(Y0 - .1 if CITY else Y0 + 12, Y1 - (6 if CITY else 40), -.6); xs = np.concatenate([np.arange(-7.4, 7.41, .57)]); X, Y = np.meshgrid(xs, ys); 
    road = np.abs(X) < 5.2; n = noise2(X * .55 + 40, Y * .55 + 200, 7, 4); m = noise2(X * .16 + 9, Y * .16 + 90, 5, 3); Z = (n - .5) * .055; drift = np.clip((np.abs(X) - 5.6) / 1.7, 0, 1) ** 2; Z = Z + drift * .06 * m + np.where(road, 0, .03)
    sand = np.clip((m - .45) * 4, 0, 1) * .7 + drift * .6; c = np.array(rgb('#7E776A')) * (1 - .0) ; col = c * (.86 + .3 * n[..., None])
    grid(np.stack([X, Y, Z], 2), 'road', col)
    mapped = False
    # broken kerbs
    r = random.Random(3)
    for s in (-1, 1):
        y = Y0 + 10
        while y > Y1 - 30:
            if r.random() < .86 and not (s > 0 and -34.2 < y < -29.5) and not (s < 0 and -57 < y < -52): cbox((s * 5.25, y - .5, .035), (.22, .97, .15), 'concrete', rgb('#9A917E', r.uniform(.85, 1.05)), (r.gauss(0, .02), r.gauss(0, .03), r.gauss(0, .02)), ch=.03, jit=.008, rnd=r)
            y -= 1
    # dirt behind the houses, in the alleys and out to the hills
    mapped = True
    for x0, x1, k in ((-19.5, -7.4, 10), (7.4, 19.5, 10)) if CITY else ((-46, -19.5, 14), (-19.5, -7.4, 10), (7.4, 19.5, 10), (19.5, 46, 14)):
        X, Y = np.meshgrid(np.linspace(x0, x1, k), np.linspace(*((Y0 - .1, Y1 + 1.2) if CITY else (Y0 + 30, Y1 - 60)), 90)); Z = (noise2(X * .3 + 60, Y * .3 + 300, 11, 3) - .5) * .07; grid(np.stack([X, Y, Z], 2), 'dirt', np.array(rgb('#93816A')) * (.8 + .4 * noise2(X * .2 + 60, Y * .2 + 200, 12, 3))[..., None])

    mapped = False

def far():
    "what's past the end: blocks of the old city, the clock tower and the mountains"
    r = random.Random(8)
    for i in range(26):
        s = r.choice((-1, 1)); x = s * r.uniform(14, 60); y = Y1 - r.uniform(20, 95); w, d, h = r.uniform(9, 16), r.uniform(9, 14), r.uniform(7, 17); col = rgb(r.choice(('#A8916E', '#9A8A70', '#8E7A60', '#A79A84')))
        cbox((x, y, h / 2), (w, d, h), 'plaster', col, (0, 0, r.gauss(0, .1)), ch=.05)
        for f in range(int(h / 3.2)):
            for q in range(int(w / 2.6)): cbox((x - w / 2 + 1.5 + q * 2.6, y + d / 2 + .02, 1.9 + f * 3.2), (1.1, .1, 1.4), 'wood', rgb('#1A1714'), ch=0)
            for q in range(int(d / 2.6)): cbox((x - s * (w / 2 + .02), y - d / 2 + 1.5 + q * 2.6, 1.9 + f * 3.2), (.1, 1.1, 1.4), 'wood', rgb('#1A1714'), ch=0)
    c = rgb('#B79F7C'); y = Y1 - 32
    cbox((0, y, 9.5), (5.2, 5.2, 19), 'plaster', c, ch=.08); [cbox((0, y, z), (6.0, 6.0, .55), 'concrete', rgb('#A39A88'), ch=.08) for z in (5.5, 14.2, 19.2)]; cbox((0, y, 21.3), (3.9, 3.9, 3.8), 'plaster', c, ch=.06)
    for e in (-1, 0, 1): cbox((e * 1.15, y + 1.98, 21.4), (.75, .1, 2.6), 'wood', rgb('#16130F'), ch=0)
    top = np.array([0, y, 27.2]); q = [np.array([a * 2.4, y + b * 2.4, 23.2]) for a, b in ((-1, 1), (1, 1), (1, -1), (-1, -1))]; put('brick', [[q[(i + 1) % 4], q[i], top] for i in range(4)], rgb('#7A4A38'))
    a = np.linspace(0, 2 * math.pi, 25); p = np.stack([np.cos(a) * 1.35, np.full(25, y + 2.68), 16.9 + np.sin(a) * 1.35], 1); put('concrete', [[(0, y + 2.68, 16.9), p[i + 1], p[i]] for i in range(24)], rgb('#CFC6AE')); [cbox((x, y + 2.72, z), s, 'metal', rgb('#1A1815'), (0, g, 0), ch=0) for x, z, s, g in ((.0, 17.35, (.08, .03, .95), 0), (.28, 16.8, (.08, .03, .7), 1.75))]
    # the mountains, all the way round where you can see out
    A = np.radians(np.linspace(-78, 78, 150)); B = np.linspace(0, 1, 12); a, b = np.meshgrid(A, B, indexing='ij'); d = 420 + b * 190; e = noise2(a * 4 + 9, b * 1.3 + 4, 21, 6, .56); rid = 1 - np.abs(noise2(a * 9 + 3, b * 2.5, 22, 5) * 2 - 1); h = 92 * np.sin(b * math.pi / 2) ** .8 * (e * 1.25 - .1 + .35 * rid * b) * (.62 + .38 * np.abs(np.sin(a * 2.3 + .7))); P = np.stack([np.sin(a) * d, -40 - np.cos(a) * d, h - 4], 2)
    N_ = -np.stack([np.sin(a), -np.cos(a), -.25 * np.ones_like(a)], 2) * (.9 + .2 * noise2(a * 60, b * 9, 24, 3))[..., None] + np.stack([noise2(a * 45, b * 8, 25, 4) - .5, 0 * a, .8 * noise2(a * 45 + 7, b * 8, 26, 4)], 2) * 1.2; N_ /= np.linalg.norm(N_, axis=2)[..., None]; put_far = np.array(rgb('#7A6A56')) * (.75 + .5 * noise2(a * 40, b * 12, 23, 3))[..., None]; P = P[::-1]; grid(P, 'dirt', put_far[::-1], N_[::-1])

def street():
    A = dict(side=-1, shut='#4F6B6A'); 
    # left as you walk (blender's +x), then right; one alley in each side
    building(1, 7.4, 21.7, 6, 3, '#A7A08E', seed=21, ruin=.28, shut='#6B5A48', holes=2, gable=(True, True))                      # to y 3.1
    building(1, 7.4, 3.0, 5, 5, '#B79F7C', seed=26, ruin=.42, holes=3)                                                             # to -12.5
    building(1, 7.4, -12.6, 5, 4, '#A98363', seed=31, ruin=.34, open_=True, shut='#6B5A48', holes=3)                              # to -28.1, open
    building(1, 7.4, -34.6, 6, 3, '#A7A08E', seed=37, ruin=.46, holes=3)                                                           # alley -28.1..-34.6; to -53.2
    building(1, 7.4, -53.3, 6, 5, '#B79F7C', seed=41, ruin=.3, holes=3, shut='#4F5A6B')                                            # to -71.9
    building(1, 7.4, -72.0, 7, 4, '#9E8A72', seed=48, ruin=.5, holes=4)                                                            # to -93.7
    building(1, 7.4, -93.8, 7, 5, '#A7A08E', seed=52, ruin=.4, holes=3)
    building(-1, -7.4, 21.7, 7, 4, '#B79F7C', seed=3, ruin=.3, holes=2)                                                            # to 0
    building(-1, -7.4, -.1, 6, 3, '#A98363', seed=8, ruin=.5, holes=3, shut='#6B5A48')                                             # to -18.7
    building(-1, -7.4, -18.8, 5, 5, '#A7A08E', seed=5, ruin=.36, holes=3)                                                          # to -34.3
    building(-1, -7.4, -34.4, 6, 4, '#B79F7C', seed=14, ruin=.45, open_=True, holes=3, shut='#6B5A48')                             # to -53, open
    building(-1, -7.4, -59.0, 6, 4, '#A98363', seed=17, ruin=.4, holes=3)                                                          # alley -53..-59; to -77.6
    building(-1, -7.4, -77.7, 6, 5, '#A7A08E', seed=61, ruin=.32, holes=3, shut='#4F5A6B')
    building(-1, -7.4, -96.4, 6, 3, '#9E8A72', seed=66, ruin=.5, holes=3)
    # the ends of the alleys: a wall, a heap, a dead van's worth of junk
    for s, y0, y1 in ((1, -28.1, -34.6), (-1, -53.0, -59.0)):
        p = Polygon([(0, 0), (6.6, 0), (6.6, 3.1), (5.2, 3.2), (4.3, 2.5), (3.1, 2.7), (2.2, 3.3), (0, 3.4)]); w = abs(y1 - y0); q = affinity.scale(p, w / 6.6, 1, origin=(0, 0)); 
        if s > 0: sheet(q, (s * 19, y0, 0), (0, -1, 0), (0, 0, 1), 'plaster', rgb('#A08C6C'), .3, 'brick', rgb('#8C5A42'))
        else: sheet(affinity.scale(q, -1, 1, origin=(0, 0)), (s * 19, y0, 0), (0, 1, 0), (0, 0, 1), 'plaster', rgb('#A08C6C'), .3, 'brick', rgb('#8C5A42'))
        solid.append(tuple(sorted((s * 18.8, s * 19.5))) + (y1, y0)); heap(s * 17.6, (y0 + y1) / 2 - 1.2, 1.5, 1.7, .8, 60, 70 + s)
        drum(s * 9.6, y0 - .8, '#3F5A66', seed=1); drum(s * 10.3, y0 - .7, '#7A3A2A'); drum(s * 12.8, y1 + 1.1, '#5A5A50', lie=.4); crate(s * 14.5, y0 - .9, .1); crate(s * 14.6, y0 - .9, .25, (.7, .5, .45), .55); tyre(s * 11.8, y1 + .7, .11); tyre(s * 11.9, y1 + .75, .33); solid.append((s * 14.5 - .5, s * 14.5 + .5, y0 - 1.3, y0 - .5)); solid.append((s * 11.8 - .4, s * 11.8 + .4, y1 + .3, y1 + 1.1))
        for q in range(2): wire((s * (8 + q * 5), y0, 5.6 - q), (s * (10 + q * 5), y1, 6.0), .5)
    # behind you: baskets of dirt and T-walls, so the street plainly ends there
    for x in (-6.2, 6.2) if CITY else (-6.2, -3.4, 3.4, 6.2): hesco(x, 20.0, 2.3 if abs(x) > 4 else 2.5, 1.2, 2.1, seed=int(x * 10) + 99)
    for x in np.arange(-6.8, 7, 1.52):
        if CITY and abs(x) < 4.6: continue           # the way out to the base (base.py)
        R = random.Random(int(x * 7)); cbox((x, 22.6, 1.9), (1.46, .26, 3.8), 'concrete', rgb('#A59C8A', R.uniform(.9, 1.05)), (0, R.gauss(0, .008), 0), ch=.05); cbox((x, 22.6, .22), (1.46, 1.1, .44), 'concrete', rgb('#A59C8A'), ch=.08)
    solid.extend([(-8, -4, 22, 24), (4, 8, 22, 24)] if CITY else [(-8, 8, 22, 24)])
    # cover, near to far
    bags(-2.9, 9.3, math.pi / 2, 3.4, 4, 5); bags(4.2, 7.6, math.pi / 2, 2.8, 4, 6)
    barrier(1.9, -4.7, 1.5, 1); barrier(3.98, -4.55, 1.62, 2); barrier(-2.7, -8.3, 1.35, 3); barrier(-4.9, -8.0, 1.6, 4)
    heap(-5.8, -14.5, 2.5, 3.4, 1.15, 230, 2, .7); heap(6.0, -21.5, 1.9, 3.2, 1.05, 200, 5, .65); heap(-6.6, -1.8, .8, 1.6, .3, 40, 14, .25); heap(6.6, -2.4, .8, 1.5, .4, 50, 12, .3)
    barrier(2.6, -25.5, 1.4, 5); barrier(.4, -33.4, 1.66, 6); heap(-1.6, -39.5, 2.6, 1.7, .75, 130, 8, .5); bags(-5.0, -31.0, 1.45, 2.8, 4, 9)
    barrier(4.3, -41.5, 1.5, 7); crate(5.6, -45.6, .2); crate(5.7, -45.5, .1, (.7, .5, .4), .55); crate(6.4, -46.3, 1.1); solid.append((5.0, 6.9, -46.8, -45.2))
    heap(5.6, -54.0, 2.3, 3.2, 1.2, 210, 17, .7); barrier(-1.5, -52.6, 1.5, 8); barrier(-3.6, -52.9, 1.72, 9); barrier(.9, -62.5, 1.38, 10); heap(-5.9, -66.5, 2.0, 3.0, 1.0, 180, 19, .6)
    bags(3.4, -71.0, 1.7, 3.0, 4, 11); bags(-1.6, -77.8, 1.5, 3.4, 5, 12); barrier(-4.6, -78.4, 1.6, 11); barrier(5.2, -82.0, 1.5, 12); heap(6.0, -90.0, 2.2, 3.4, 1.1, 190, 23, .7)
    # the far end: a whole house came down across the street
    if CITY: heap(-4.6, -105.0, 3.4, 4.2, 2.6, 420, 31, 1.1)          # one side is open: on to the square
    else: heap(-3.6, -105.0, 5.2, 4.2, 3.0, 420, 31, 1.1); heap(3.9, -106.0, 5.0, 4.6, 3.6, 420, 32, 1.2); heap(0, -101.0, 7.0, 2.2, .8, 220, 33, .6, block=False); solid.append((-8, 8, -112, -102.4))
    for x, y, z, r_ in ((-4.5, -103.5, 1.7, (.5, .25, .3)),) if CITY else ((-2.5, -103.5, 1.9, (.5, .25, .3)), (3.2, -104, 2.4, (.42, -.3, -.5)), (.6, -105.5, 3.0, (.7, .1, 1.2))): cbox((x, y, z), (3.4, 2.7, .22), 'concrete', rgb('#A39A88'), r_, ch=.03, jit=.06, rnd=random.Random(int(x * 9)))
    # small stuff everywhere: stones, bricks, paper
    r = random.Random(77)
    for i in range(640):
        y = r.uniform(-100, 18); x = r.choice((-1, 1)) * (7.2 - abs(r.gauss(0, 1.9))); e = .03 + r.expovariate(17)
        if abs(x) > 7.2 or e > .3: continue
        g = np.random.default_rng(i); p = g.normal(0, 1, (8, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; hull(p * e * np.array([1.2, 1, .7]) + (x, y, e * .35 + .02), 'concrete', rgb('#978B76', r.uniform(.8, 1.15)))
    for i in range(110):
        y = r.uniform(-90, 16); x = r.uniform(-6.9, 6.9); a = r.random() * 6; w, h = r.uniform(.07, .16), r.uniform(.10, .24); u, v = np.meshgrid(np.linspace(-1, 1, 3), np.linspace(-1, 1, 3), indexing='ij'); P = np.stack([x + (u * math.cos(a) * w - v * math.sin(a) * h), y + (u * math.sin(a) * w + v * math.cos(a) * h), .055 + .03 * r.random() * u * u + .012 * v], 2); grid(P, 'cloth', rgb(r.choice(('#B8AD96', '#A89C80', '#8E8470'))), small=True, both=False)
    # lamp posts, one bent over, and the wires
    dk = rgb('#38352F')
    for x, y, lean in ((-5.6, 6, 0), (5.6, -9, 0), (-5.6, -28, .5), (5.6, -48, 0), (-5.6, -72, -.12), (5.6, -87, 0)):
        s = -1 if x > 0 else 1; k = math.sin(lean); tube([(x, y, 0), (x + s * k * 1, y + k, 2.6), (x + s * k * 2.4, y + k * 2.5, 6.2 * math.cos(lean))], [.09, .075, .055], 'metal', dk, 8); q = np.array((x + s * k * 2.4, y + k * 2.5, 6.2 * math.cos(lean))); tube([q, q + (s * .8, 0, .25), q + (s * 1.7, 0, .28)], .035, 'metal', dk, 6); cbox(q + (s * 1.8, 0, .24), (.5, .2, .1), 'metal', dk, ch=.02); cbox((x, y, .2), (.3, .3, .4), 'metal', dk, ch=.03); solid.append((x - .15, x + .15, y - .15, y + .15))
    for a, b, s in (((-7.4, 14, 8.6), (7.4, 10, 8.9), .9), ((-7.4, 13.8, 8.4), (7.4, 9.7, 8.7), 1.3), ((-7.4, -6, 8.4), (7.4, -9.5, 8.1), 1.1), ((-7.4, -6.1, 8.2), (7.4, -9.4, 7.9), 1.5), ((-7.4, -22, 9.0), (7.4, -19, 8.8), 1.2), ((-7.4, -22.1, 8.8), (7.4, -26, 8.6), 1.6), ((-7.4, -44, 9), (7.4, -40, 7.6), 1.3), ((-7.4, -62, 8.6), (7.4, -58, 9.4), 1.2), ((-7.4, -62.2, 8.4), (7.4, -66, 9.0), 1.6), ((-7.4, -84, 9), (7.4, -80, 9.2), 1.4), ((-7.5, 8, 6.6), (-7.5, -13, 6.5), .5), ((-7.5, 8, 6.4), (-7.5, -27, 6.3), .8), ((7.5, 8, 6.5), (7.5, -27, 6.6), .7), ((7.5, -36, 6.2), (7.5, -70, 6.3), .7), ((-7.5, -60, 6.3), (-7.5, -92, 6.4), .7)): wire(a, b, s)
    # washing left out between two windows
    a, b = np.array((-7.3, -47.0, 7.1)), np.array((7.3, -45.0, 7.3)); wire(a, b, .7); r = random.Random(4)
    for i in range(7):
        t = .12 + i * .11; p = a + (b - a) * t - (0, 0, .7 * 4 * t * (1 - t)); w = r.uniform(.6, 1.1); h = r.uniform(.7, 1.3); u, v = np.meshgrid(np.linspace(0, 1, 7), np.linspace(0, 1, 6), indexing='ij'); d = (b - a) / np.linalg.norm(b - a); P = p + d * (u * w)[..., None] + np.stack([0 * u, .10 * np.sin(u * 7 + i) * v + .12 * v * v, -h * v], 2); grid(P, 'cloth', rgb(r.choice(('#B9B09A', '#7A2F28', '#2F5963', '#8A7A52', '#A8A296'))), small=True, both=True)

def build():
    ground(); street()
    if not CITY: far()
    return parts, solid

if __name__ == '__main__':
    P, S = build(); tot = 0
    for k in sorted(P): n = sum(len(a[0]) for a in P[k]); tot += n
    by = {}
    for (m, b, s), v in P.items(): n = sum(len(a[0]) for a in v); by[m] = by.get(m, 0) + n; by['band%d' % b] = by.get('band%d' % b, 0) + n; by[s] = by.get(s, 0) + n
    print('triangles', tot, by, 'solids', len(S))
