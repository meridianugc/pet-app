"""Makes a finished car lighter without a change you can see.
1. Drops faces nobody can see: paint under trim and badges, backs of things sunk into the body, the inside of the shell.
   A face stays if any point on it can be seen from outside through open air or glass, drawing only fronts, as the game does.
2. Joins the fine grids on nearly flat panels: no surface moves more than `off` meters, and the shine (normals) is held too.
3. Left wheels share one shape and right wheels share one.
Needs: pip install meshoptimizer embreex"""
import math

import numpy as np
np.seterr(all="ignore")          # slivers without area
import bpy
import ctypes as ct
import meshoptimizer as mo
from meshoptimizer._loader import lib
from embreex import rtcore_scene as rtcs
from embreex.mesh_construction import TriangleMesh

# The Python wrapper leaves this one undeclared, and then can't pass it a decimal number.
_f, _u, _z = ct.POINTER(ct.c_float), ct.POINTER(ct.c_uint), ct.c_size_t
lib.meshopt_simplifyWithAttributes.argtypes = [_u, _u, _z, _f, _z, _z, _f, _z, _f, _z, ct.POINTER(ct.c_ubyte), _z, ct.c_float, ct.c_uint, _f]
lib.meshopt_simplifyWithAttributes.restype = _z

def steady(spot, no, angle=3):
    """Directions that meet at one spot and differ by a hair become one: the game keeps a copy of the spot for each."""
    _, at = np.unique(spot, axis=0, return_inverse=True); at = at.reshape(-1); order = np.argsort(at, kind='stable'); cut = np.where(np.diff(at[order]))[0] + 1; near = math.cos(math.radians(angle)); out = no.copy()
    for g in np.split(order, cut):
        if len(g) < 2: continue
        n = no[g]
        if (n @ n[0]).min() > .9999999: out[g] = n[0]; continue
        left = np.ones(len(g), bool)
        while left.any():
            i = np.argmax(left); same = left & (n @ n[i] > near); same[i] = True; m = n[same].mean(0); out[g[same]] = m / max(np.linalg.norm(m), 1e-9); left &= ~same
    return out

def grab(o):
    """Corners welded where place, normal and material agree. Returns V, N, tris, material of each tri."""
    m = o.data; m.calc_loop_triangles(); L = len(m.loops); T = len(m.loop_triangles)
    co = np.empty(len(m.vertices) * 3, 'f'); m.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    vi = np.empty(L, 'i'); m.loops.foreach_get('vertex_index', vi)
    no = np.empty(L * 3, 'f'); m.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3)
    tl = np.empty(T * 3, 'i'); m.loop_triangles.foreach_get('loops', tl)
    tm = np.empty(T, 'i'); m.loop_triangles.foreach_get('material_index', tm)
    lm = np.zeros(L, 'i'); lm[tl] = np.repeat(tm, 3)
    P = co[vi]; no = steady(np.round(P * 20000), no); key = np.c_[np.round(P * 20000), np.round(no * 1e5), lm]
    _, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True); back = back.reshape(-1)
    # One exact place for all corners that meet, or the simplifier sees cracks.
    _, pf, pb = np.unique(key[first][:, :3], axis=0, return_index=True, return_inverse=True)
    V = P[first][pf][pb.reshape(-1)]; F = back[tl].reshape(-1, 3)
    ok = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])
    a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]; ok &= np.linalg.norm(np.cross(b - a, c - a), axis=1) > 1e-10
    return V.astype('f'), no[first].astype('f'), F[ok], tm[ok]

def put(o, V, N, F, M):
    used, F2 = np.unique(F, return_inverse=True); F2 = F2.reshape(-1, 3); V, N = V[used], N[used]
    # Weld places again; the normals go on the corners.
    P, back = np.unique(V, axis=0, return_inverse=True); back = back.reshape(-1)
    G = back[F2]; ok = (G[:, 0] != G[:, 1]) & (G[:, 1] != G[:, 2]) & (G[:, 0] != G[:, 2]); G, F2, M = G[ok], F2[ok], M[ok]
    _, once = np.unique(np.sort(G, axis=1), axis=0, return_index=True); two = np.setdiff1d(np.arange(len(G)), once)
    # Two faces on the same three corners (back to back): Blender keeps only one, so the second gets corners of its own.
    if len(two): n = len(P); P = np.vstack([P, P[G[two]].reshape(-1, 3)]); G = G.copy(); G[two] = n + np.arange(len(two) * 3).reshape(-1, 3)
    old = o.data; new = bpy.data.meshes.new(old.name); new.from_pydata(P.tolist(), [], G.tolist())
    for m in old.materials: new.materials.append(m)
    new.polygons.foreach_set('material_index', M.astype('i')); new.polygons.foreach_set('use_smooth', np.ones(len(G), bool)); new.update()
    # Kept as they are (Blender's own way of storing them would shift each by a hair, and the game would keep every one apart).
    new.attributes.new('custom_normal', 'FLOAT_VECTOR', 'CORNER').data.foreach_set('vector', N[F2].reshape(-1).astype('f'))
    o.data = new

def directions(n):
    i = np.arange(n) + .5; z = 1 - 2 * i / n; a = math.pi * (1 + 5 ** .5) * i; r = np.sqrt(1 - z * z)
    return np.c_[r * np.cos(a), r * np.sin(a), z].astype('f')

def seen(V, F, wall, gap=.012, rays=160):
    """Which faces can be seen from outside past `wall` (V, F), whose faces only block the side they're drawn on."""
    a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]; n = np.cross(b - a, c - a); n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
    side = np.maximum(np.maximum(np.linalg.norm(b - a, axis=1), np.linalg.norm(c - b, axis=1)), np.linalg.norm(a - c, axis=1))
    grid = np.clip(np.ceil(side / gap), 2, 14).astype(int); who, at = [], []
    for g in np.unique(grid):
        f = np.where(grid == g)[0]; uv = [((i + 1 / 3) / g, (j + 1 / 3) / g) for i in range(g) for j in range(g - i)] + [((i + 2 / 3) / g, (j + 2 / 3) / g) for i in range(g - 1) for j in range(g - 1 - i)]
        # and right in the corners, where a sliver peeks out
        uv += [(.01, .01), (.98, .01), (.01, .98)]
        for u, v in uv: who.append(f); at.append(a[f] + (b[f] - a[f]) * u + (c[f] - a[f]) * v)
    who = np.concatenate(who); at = np.concatenate(at).astype('f'); at = at + (n[who] * 2e-4).astype('f')
    W, G = wall; scene = rtcs.EmbreeScene(); TriangleMesh(scene, W[G].astype('f')); wn = np.cross(W[G[:, 1]] - W[G[:, 0]], W[G[:, 2]] - W[G[:, 0]])
    out = np.zeros(len(F), bool)
    D = directions(rays); D = D[np.argsort(np.random.default_rng(1).random(len(D)))]
    for d in D:
        k = np.where(~out[who])[0]
        if not len(k): break
        k = k[n[who[k]] @ d > .02]; o = at[k].copy(); live = np.arange(len(k))
        for _ in range(24):
            if not len(live): break
            dd = np.repeat(d[None], len(live), 0).astype('f'); r = scene.run(o[live], dd, query='INTERSECT', output=1); p = r['primID']
            miss = p < 0; out[who[k[live[miss]]]] = True
            go = ~miss; through = wn[p[go]] @ d < 0          # we come up behind it: from out there it isn't drawn
            live = live[go][through]; o[live] += d * (r['tfar'][go][through][:, None] + 1e-4)
    return out

def light(V, N, F, M, off, shine, lock=None):
    """Fewer triangles, nothing further than `off` from where it was. shine: meters that a full turn of the normal counts as."""
    if len(F) < 60: return F, M
    of = np.zeros(len(V), int); of[F.reshape(-1)] = np.repeat(M, 3)
    idx = F.reshape(-1).astype(np.uint32); dst = np.zeros_like(idx)
    n = mo.simplify_with_attributes(dst, idx, V.astype(np.float32), N.astype(np.float32), np.full(3, shine, np.float32), vertex_lock=lock, target_index_count=3, target_error=off, options=mo.SIMPLIFY_ERROR_ABSOLUTE)
    G = dst[:n].reshape(-1, 3).astype(int)
    return G, of[G[:, 0]]

def points(V, F, gap):
    a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]; side = np.maximum(np.maximum(np.linalg.norm(b - a, axis=1), np.linalg.norm(c - b, axis=1)), np.linalg.norm(a - c, axis=1))
    grid = np.clip(np.ceil(side / gap), 1, 24).astype(int); who, at = [], []
    for g in np.unique(grid):
        f = np.where(grid == g)[0]
        for u, v in [((i + 1 / 3) / g, (j + 1 / 3) / g) for i in range(g) for j in range(g - i)] + [((i + 2 / 3) / g, (j + 2 / 3) / g) for i in range(g - 1) for j in range(g - 1 - i)]:
            who.append(f); at.append(a[f] + (b[f] - a[f]) * u + (c[f] - a[f]) * v)
    return np.concatenate(who), np.concatenate(at)

class Skin:
    """What you'd see looking straight at a spot on the car: which material, and which way its shine points."""
    def __init__(self, V, N, F, M):
        self.V, self.N, self.F, self.M = V, N, F, M; self.s = rtcs.EmbreeScene(); TriangleMesh(self.s, V[F].astype('f'))
        self.g = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    def look(self, at, n):
        o = (at + n * .004).astype('f'); d = (-n).astype('f'); r = self.s.run(o, d, query='INTERSECT', output=1); p = r['primID']; t = r['tfar']
        hit = (p >= 0) & (t < .02); front = hit & (np.einsum('ij,ij->i', self.g[p], n) > 0); mat = np.where(front, self.M[p], -1)
        f = self.F[p]; a, b, c = self.V[f[:, 0]], self.V[f[:, 1]], self.V[f[:, 2]]; q = o + d * t[:, None]; g = self.g[p]; k = np.maximum(np.einsum('ij,ij->i', g, g), 1e-20); q[~hit] = 0
        u = np.einsum('ij,ij->i', np.cross(c - b, q - b), g) / k; v = np.einsum('ij,ij->i', np.cross(a - c, q - c), g) / k; w = 1 - u - v
        s = self.N[f[:, 0]] * u[:, None] + self.N[f[:, 1]] * v[:, None] + self.N[f[:, 2]] * w[:, None]; return mat, s / np.maximum(np.linalg.norm(s, axis=1), 1e-9)[:, None]

def careful(V, N, F, M, off, shine, glossy, log, cell=.008, bend=3.5):
    """light(), then every spot is looked at before and after. Where another material shows or the shine turned,
    the grid around it is kept as it was, and it goes again."""
    old = Skin(V, N, F, M); who, at = points(V, F, .008); n = old.g[who]; n = n / np.linalg.norm(n, axis=1)[:, None]
    mat, sh = old.look(at, n); x = np.cross(n, np.where(np.abs(n[:, :1]) > .8, [[0, 1, 0]], [[1, 0, 0]])); x /= np.linalg.norm(x, axis=1)[:, None]; y = np.cross(n, x)
    ok = mat == M[who]                      # not the ones under something else, nor right on an edge
    for e in (x, -x, y, -y): ok &= old.look(at + e * .0008, n)[0] == mat
    at, n, mat, sh, who = at[ok], n[ok], mat[ok], sh[ok], who[ok]; turn = np.where(np.isin(mat, glossy), math.cos(math.radians(bend)), math.cos(math.radians(12)))
    key = lambda q: (q[:, 0] + 512) * 1048576 + (q[:, 1] + 512) * 1024 + q[:, 2] + 512
    vk = key(np.floor(V / cell).astype(np.int64)); lock = np.zeros(len(V), np.uint8); last = -1
    for step in range(7):
        G, K = light(V, N, F, M, off, shine, lock); m2, s2 = Skin(V, N, G, K).look(at, n)
        wrong = m2 != mat; dull = ~wrong & (np.einsum('ij,ij->i', sh, s2) < turn); bad = wrong | dull
        log('SLIM   look', step, len(G), 'wrong', int(wrong.sum()), 'shine', int(dull.sum()), 'of', len(at))
        if step == 6 or bad.sum() < 5 or bad.sum() == last: break
        last = bad.sum()
        q = np.floor(at[bad] / cell).astype(np.int64); near = np.unique(np.concatenate([key(q + [i, j, k]) for i in (-1, 0, 1) for j in (-1, 0, 1) for k in (-1, 0, 1)])); lock |= np.isin(vk, near).astype(np.uint8); lock[F[who[bad]].reshape(-1)] = 1
    return G, K

def wide(o):
    a = np.array([v.co for v in o.data.vertices]); return tuple(np.round((a.max(0) - a.min(0)) * 500).astype(int)) + (len(o.data.materials),)

def weight(objs):
    """About how many KB it adds to the game: measured on 32 cars, 9.4 bytes a corner and 12.6 a triangle with its lighter versions."""
    kb = 0
    for d in {o.data for o in objs}:
        m = d; m.calc_loop_triangles(); L = len(m.loops); vi = np.empty(L, 'i'); m.loops.foreach_get('vertex_index', vi); no = np.empty(L * 3, 'f'); m.corner_normals.foreach_get('vector', no)
        kb += len(np.unique(np.c_[vi, np.round(no.reshape(-1, 3) * 100)], axis=0)) * 9.4 + len(m.loop_triangles) * 12.6
    return kb / 1024

def slim(objs, off=.0008, shine=.02, log=print):
    kb = weight(objs); by = {o.name: o for o in objs}; body = by['Body']; before = after = 0
    B = grab(body); wall = (B[0], B[2])
    for o in objs:
        if o.name.startswith('Wheel_'): continue
        V, N, F, M = B if o is body else grab(o); t0 = len(o.data.loop_triangles)
        # Things the shop can take off (a wing, bolt-on kits) are left whole, and they hide nothing.
        if o.name in ('Body', 'Interior', 'HeadLamps', 'BrakeLights', 'Glass'):
            own = wall if o is body or o.name != 'Interior' else (np.vstack([wall[0], V]), np.vstack([wall[1], F + len(wall[0])]))
            keep = seen(V, F, own); t1 = int(keep.sum()); F, M = F[keep], M[keep]
        else: t1 = t0
        if o.name in ('Body', 'Glass'): F, M = careful(V, N, F, M, off, shine, [i for i, m in enumerate(o.data.materials) if m and m.name.split('.')[0] in ('Paint', 'Glass')], log)
        else: F, M = light(V, N, F, M, off, shine)
        put(o, V, N, F, M); before += t0; after += len(F)
        log('SLIM', o.name, t0, '->', t1, 'seen ->', len(F))
    for side in 'LR':
        f, r = by.get('Wheel_F' + side), by.get('Wheel_R' + side)
        for o in (f, r):
            if o is None: continue
            V, N, F, M = grab(o); t0 = len(o.data.loop_triangles); F, M = light(V, N, F, M, off * .8, shine); put(o, V, N, F, M); before += t0; after += len(F)
        log('SLIM wheel', side, t0, '->', len(F))
        if f and r and t0 and wide(f) == wide(r): r.data = f.data; after -= len(F); log('SLIM wheels shared', side)
    log('SLIM all', before, '->', after, 'triangles, about', round(kb), '->', round(weight(objs)), 'KB')
