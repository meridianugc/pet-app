"""The building blocks of the suit lab under Cliffside Manor. Meters, in the manor's own axes: x east, y north, z up.

Two kinds of surface. sheet(): walls, floors and ceilings, which get their light in one picture. Everything else (box,
tube, lathe, ...) carries its light at its corners. Shapes from ../karsa/geo.py."""
import sys, os, math, random, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
import importlib.util
_s = importlib.util.spec_from_file_location('karsageo', os.path.join(HERE, '..', 'karsa', 'geo.py')); K = importlib.util.module_from_spec(_s); _s.loader.exec_module(K)
rgb, rot, noise2 = K.rgb, K.rot, K.noise2
MATS = ['rock', 'concrete', 'floor', 'steel', 'paint', 'gloss', 'copper', 'timber', 'glow', 'rubber', 'glass', 'holo']
TILE = dict(rock=7.0, concrete=4.0, floor=4.0, steel=1.0, paint=1.0, gloss=1.0, copper=1.0, timber=1.0, glow=1.0, rubber=1.0, glass=1.0, holo=1.0)
ZONES = ['deck', 'hall', 'cars', 'tunnel']      # each looks at its own picture of the room for what it mirrors
parts = {}; charts = []; pieces = []             # parts: (kind, group, 'map'|'big') -> triangles. A group is a zone, or 100 + a piece that moves
now = dict(zone='hall', piece=None)
class zone:
    def __init__(s, z): s.z = z
    def __enter__(s): s.was = now['zone']; now['zone'] = s.z
    def __exit__(s, *a): now['zone'] = s.was
class piece:
    "a part that moves by itself, turning about this point"
    def __init__(s, name, at): s.i = len(pieces); pieces.append((name, tuple(map(float, at)), now['zone']))
    def __enter__(s): s.was = now['piece']; now['piece'] = s.i
    def __exit__(s, *a): now['piece'] = s.was
def group(m):
    if now['piece'] is not None: return 100 + now['piece']
    z = ZONES.index(now['zone']) * 8
    return z
def add(mat, size, tri, N, C, uv=None, ax=None):
    tri = np.asarray(tri, float).reshape(-1, 3, 3); n = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); l = np.linalg.norm(n, axis=1); ok = l > 1e-9
    if not ok.any(): return
    C = np.broadcast_to(np.asarray(C, float), tri.shape) if np.ndim(C) < 3 else np.asarray(C, float); n = n / np.maximum(l, 1e-9)[:, None]; N = np.repeat(n[:, None], 3, 1) if N is None else np.asarray(N, float).reshape(-1, 3, 3)
    a = np.abs(N.mean(1)); ax = np.where(a[:, 2] > .72, 2, np.where(a[:, 0] >= a[:, 1], 0, 1)); g = np.full(len(tri), group(None))
    if now['piece'] is None:      # a zone in up to eight slices round its middle, so what's behind you isn't drawn
        m = tri.mean(1); c = MIDDLE[now['zone']]; g = g + ((np.arctan2(m[:, 1] - c[1], m[:, 0] - c[0]) / (2 * math.pi) * 8) % 8).astype(int)
    for k in np.unique(g[ok]):
        q = ok & (g == k); parts.setdefault((mat, int(k), size), []).append((tri[q], N[q], ax[q], C[q], None if uv is None else uv[q]))
MIDDLE = dict(deck=(4, -95), hall=(4, -69), cars=(29.5, -67.5), tunnel=(-28, -69))
def put(mat, tri, col, nor=None, small=False, uv=None, shift=None):
    tri = np.asarray(tri, float).reshape(-1, 3, 3)
    if nor is not None:
        nor = np.asarray(nor, float).reshape(-1, 3, 3).copy(); n = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); w = (n * nor.mean(1)).sum(1) < 0; tri = tri.copy(); tri[w] = tri[w][:, ::-1]; nor[w] = nor[w][:, ::-1]
        if np.ndim(col) == 3: col = np.asarray(col).copy(); col[w] = col[w][:, ::-1]
    add(mat, 'big', tri, nor, col)
K.put = put
def H(h, k=1.0): return h if not isinstance(h, str) else rgb(h, k)
def box(c, s, mat, col, r=(0, 0, 0), ch=.012, skip=()): K.cbox(c, s, mat, H(col), r, ch, skip=skip)
def tube(pts, r, mat, col, n=8, caps=True):
    K.tube(pts, r, mat, H(col), n, True)
    if not caps: return
    pts = np.asarray(pts, float); q = np.broadcast_to(r, len(pts))
    for e, i in ((0, 1), (-1, -2)):
        d = pts[e] - pts[i]; d /= np.linalg.norm(d); u = np.cross(d, [0, 0, 1.] if abs(d[2]) < .9 else [1., 0, 0]); u /= np.linalg.norm(u); v = np.cross(d, u); a = np.arange(n + 1) * 2 * math.pi / n; c = pts[e] + (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v) * q[e]
        put(mat, np.stack([np.broadcast_to(pts[e], (n, 3)), c[:-1], c[1:]], 1), H(col), np.broadcast_to(d, (n, 3, 3)))
def lathe(c, prof, mat, col, a0=0, a1=360, n=48, inside=False, sharp=.5):
    "a profile (r, z) turned round an upright line. Corners of the profile stay sharp"
    a = np.radians(np.linspace(a0, a1, n + 1)); cs, sn = np.cos(a), np.sin(a)
    for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
        P = np.stack([np.stack([c[0] + r * cs, c[1] + r * sn, np.full(n + 1, z)], 1) for r, z in ((r0, z0), (r1, z1))]); nr, nz = z1 - z0, r0 - r1; l = math.hypot(nr, nz)
        if l < 1e-6: continue
        s = -1 if inside else 1; nn = np.stack([nr / l * cs * s, nr / l * sn * s, np.full(n + 1, nz / l * s)], 1); K.grid(P, mat, H(col), np.stack([nn, nn]))
def ribbon(path, w, up, mat, col, thick=.0):
    "a flat strip along a line: w across, looking 'up'"
    p = np.asarray(path, float); d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; up = np.broadcast_to(np.asarray(up, float), p.shape); s = np.cross(d, up); s /= np.linalg.norm(s, axis=1)[:, None]; K.grid(np.stack([p - s * w / 2, p + s * w / 2]), mat, H(col), np.stack([up, up]))
def beam(path, w, h, mat, col, up=(0, 0, 1)):
    "a square bar along a bent line: w across, h along 'up' (one direction, or one for each point)"
    p = np.asarray(path, float); d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; up = np.broadcast_to(np.asarray(up, float), p.shape); s = np.cross(d, up); s /= np.linalg.norm(s, axis=1)[:, None]; u = np.cross(s, d); c = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    Q = [p + s * a * w / 2 + u * b * h / 2 for a, b in c]
    for i, n in enumerate((-u, s, u, -s)): K.grid(np.stack([Q[i], Q[(i + 1) % 4]]), mat, H(col), np.stack([n, n]))
    for e, i in ((0, 1), (-1, -2)): q = [v[e] for v in Q]; n = p[e] - p[i]; put(mat, [[q[0], q[1], q[2]], [q[0], q[2], q[3]]], H(col), np.broadcast_to(n / np.linalg.norm(n), (2, 3, 3)))
def ring(c, r0, r1, z, mat, col, a0=0, a1=360, n=64, down=False): a = np.radians(np.linspace(a0, a1, n + 1)); P = np.stack([np.stack([c[0] + r * np.cos(a), c[1] + r * np.sin(a), np.full(n + 1, z)], 1) for r in (r0, r1)]); K.grid(P, mat, H(col), np.broadcast_to([0, 0, -1. if down else 1.], P.shape))
def sheet(P, mat, col, N=None, uv=None, mask=None, fine=1.0):
    "a grid of points lit in the picture. uv: meters across it; col: one colour or one for each point. mask: which squares are there"
    P = np.asarray(P, float); A, B = P.shape[:2]
    if N is None: du = np.gradient(P, axis=0); dv = np.gradient(P, axis=1); N = np.cross(du, dv); N /= np.linalg.norm(N, axis=2)[..., None] + 1e-9; N = -N if mat == 'rock' else N       # every rock face is laid out so that this one looks into the room
    N = np.broadcast_to(np.asarray(N, float), P.shape)
    if uv is None:
        u = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=2).max(1))]; v = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=1), axis=2).max(0))]; uv = np.stack(np.meshgrid(u, v, indexing='ij'), -1)
    C = np.broadcast_to(np.asarray(H(col) if isinstance(col, str) else col, float), P.shape); i, j = np.meshgrid(np.arange(A - 1), np.arange(B - 1), indexing='ij'); i, j = i.ravel(), j.ravel()
    if mask is not None: q = np.asarray(mask).ravel(); i, j = i[q], j[q]
    if not len(i): return
    I = np.stack([np.stack([i, i + 1, i + 1], 1), np.stack([i, i + 1, i], 1)], 1).reshape(-1, 3); J = np.stack([np.stack([j, j, j + 1], 1), np.stack([j, j + 1, j + 1], 1)], 1).reshape(-1, 3)
    t, n, c, w = P[I, J].copy(), N[I, J].copy(), C[I, J].copy(), np.asarray(uv, float)[I, J].copy(); f = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); s = (f * n.mean(1)).sum(1) < 0
    for q in (t, n, c, w): q[s] = q[s][:, ::-1]
    k = len(charts); lo = w.min((0, 1)); charts.append([w.max((0, 1)) - lo, fine]); add(mat, 'map', t, n, c, np.concatenate([w - lo, np.full(w.shape[:2] + (1,), k)], 2))
def flat(x0, x1, y0, y1, z, mat, col, up=True, step=.5, keep=None, fine=1.0, tint=None):
    "a level floor or ceiling. keep(x, y): where it is"
    xs = np.linspace(x0, x1, max(2, int(round((x1 - x0) / step)) + 1)); ys = np.linspace(y0, y1, max(2, int(round((y1 - y0) / step)) + 1)); X, Y = np.meshgrid(xs, ys, indexing='ij'); P = np.stack([X, Y, np.full(X.shape, z)], -1); m = None if keep is None else keep(X[:-1, :-1] / 2 + X[1:, 1:] / 2, Y[:-1, :-1] / 2 + Y[1:, 1:] / 2)
    c = H(col) if tint is None else np.asarray(H(col)) * tint(X, Y)[..., None]; sheet(P, mat, c, np.array([0, 0, 1. if up else -1.]), np.stack([X - x0, Y - y0], -1), m, fine)
def disc(c, r0, r1, z, mat, col, up=True, n=96, rows=6, a0=0, a1=360, fine=1.0, tint=None):
    a = np.radians(np.linspace(a0, a1, n + 1)); r = np.linspace(r0, r1, rows + 1); A, Rr = np.meshgrid(a, r, indexing='ij'); X, Y = c[0] + Rr * np.cos(A), c[1] + Rr * np.sin(A); P = np.stack([X, Y, np.full(X.shape, z)], -1); col = H(col) if tint is None else np.asarray(H(col)) * tint(X, Y)[..., None]
    sheet(P, mat, col, np.array([0, 0, 1. if up else -1.]), np.stack([X, Y], -1), None, fine)
def wall(p, q, z0, z1, mat, col, side=1, step=.5, fine=1.0, holes=()):
    "an upright wall from p to q, seen from its left (side 1) or right. holes: (from, to, low, high) along it"
    p, q = np.array(p, float), np.array(q, float); L = np.linalg.norm(q - p); cut = {0., L} | {float(h) for o in holes for h in o[:2]}; u = np.unique(np.concatenate([np.linspace(0, L, max(2, int(round(L / step)) + 1)), list(cut)])); v = np.unique(np.concatenate([np.linspace(z0, z1, max(2, int(round((z1 - z0) / step)) + 1)), [float(h) for o in holes for h in o[2:]]]))
    U, Vv = np.meshgrid(u, v, indexing='ij'); d = (q - p) / L; P = np.stack([p[0] + d[0] * U, p[1] + d[1] * U, Vv], -1); n = np.array([-d[1], d[0], 0]) * side; m = np.ones((len(u) - 1, len(v) - 1), bool); cu, cv = (u[1:] + u[:-1]) / 2, (v[1:] + v[:-1]) / 2
    for a, b, c, e in holes: m &= ~((cu[:, None] > a) & (cu[:, None] < b) & (cv[None] > c) & (cv[None] < e))
    sheet(P, mat, col, n, np.stack([U, Vv], -1), m, fine)
class Fr:
    "a place to build at: p(right, ahead, up). yaw in degrees, 0 looks north"
    def __init__(s, x, y, z=0, yaw=0): s.o = np.array([x, y, z], float); s.a = math.radians(yaw); s.f = np.array([-math.sin(s.a), math.cos(s.a), 0]); s.r = np.array([math.cos(s.a), math.sin(s.a), 0])
    def p(s, x, y, z=0): return s.o + s.r * x + s.f * y + np.array([0, 0, z])
    def box(s, c, size, mat, col, r=(0, 0, 0), ch=.012, skip=()): box(s.p(*c), size, mat, col, (r[0], r[1], r[2] + s.a), ch, skip)
    def tube(s, pts, r, mat, col, n=8, caps=True): tube([s.p(*q) for q in pts], r, mat, col, n, caps)
_text = {}
def text(s, fr, x, y, z, size, mat, col, flat_=False, align='CENTER'):
    "letters standing up (facing back at you) or lying on something"
    import bpy
    if s not in _text:
        c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.align_x = align; c.align_y = 'CENTER'; c.resolution_u = 3; o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.update(); m = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); m.calc_loop_triangles(); v = np.array([q.co[:] for q in m.vertices]); _text[s] = v[np.array([t.vertices[:] for t in m.loop_triangles])] if len(m.loop_triangles) else None; bpy.data.objects.remove(o)
    t = _text[s]
    if t is None: return
    q = fr.o + fr.r * x + fr.f * y + np.array([0, 0, z]) + t[..., :1] * size * fr.r + t[..., 1:2] * size * (fr.f if flat_ else np.array([0, 0, 1.])); n = np.array([0, 0, 1.]) if flat_ else -fr.f; put(mat, q, H(col), np.broadcast_to(n, q.shape))
