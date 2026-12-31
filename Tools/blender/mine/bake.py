"""Lights the mine once, for good, by its own lamps, and writes it for the game: python3 bake.py <out folder> <tiles folder> [quick] [climb]

The floor gets its light in one picture (map.png). Everything else carries it at its corners, with the way most of it
comes from packed beside the position, so bumps and wet salt catch the lamp that's really there. people.bytes says how
light it is on somebody standing anywhere. The file is the one WarGround.cs reads."""
import sys, os, math, struct, numpy as np
from multiprocessing import Pool
import embreex.rtcore_scene as rs, embreex.mesh_construction as mc
from scipy import ndimage
from PIL import Image
place = 'climb' if 'climb' in sys.argv else 'mine'
if place == 'climb': import climb as geo
else: import geo
from geo import MATS, TILE, W, D
rise = getattr(geo, 'rise', lambda x, y: np.zeros(np.shape(x)))      # how high the floor is, where it isn't flat
out, tiles = sys.argv[1:3]; quick = 'quick' in sys.argv; RAYS = 24 if quick else 96; SOFT = 3 if quick else 12; SIZE = 1024 if quick else 2048; AMAX = 4.0; EXPO = .30
lin = lambda c: np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92); enc = lambda c: np.where(c > .0031308, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055, c * 12.92); lum = lambda c: c @ np.array([.2126, .7152, .0722])
AIM = dict(plaster=.46, concrete=.33, brick=.13, road=.15, dirt=.21, metal=.17, wood=.16, cloth=.22, salt=.46, saltfloor=.27, glow=1, timber=.17)
P_, solid = geo.build(); keys = sorted(P_); T = []; N = []; AX = []; C = []; K = []
for i, k in enumerate(keys):
    for t, n, a, c in P_[k]: T.append(t); N.append(n); AX.append(a); C.append(np.broadcast_to(c, t.shape)); K.append(np.full(len(t), i))
T, N, AX, C, K = map(np.concatenate, (T, N, AX, C, K)); C = np.clip(C, 0, 1); isMap = np.array([k[2] == 'map' for k in keys])[K]; mats = np.array([MATS.index(k[0]) for k in keys])[K]; glow = mats == MATS.index('glow'); ALB = lin(C.mean(1)); FN = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); area = np.linalg.norm(FN, axis=1) / 2; FN /= area[:, None] * 2
looks = []
for i, name in enumerate(MATS):
    m = mats == i
    if not m.any(): continue
    f = f'{tiles}/{name}_c.png'; tile = lin(np.asarray(Image.open(f).convert('RGB').resize((256, 256), Image.BOX)) / 255.).reshape(-1, 3).mean(0) if os.path.exists(f) else np.ones(3)
    gain = np.ones(3) if name == 'glow' else (lum(tile) / tile) ** (.0 if name[:4] == 'salt' else .8); gain = gain if name == 'glow' else gain * AIM[name] / lum((ALB[m] * area[m, None]).sum(0) / area[m].sum() * tile * gain); ALB[m] = np.clip(ALB[m] * tile * gain, 0, .85); looks.append(f'{name} {TILE[name]} ' + ' '.join('%.3f' % q for q in gain))
os.makedirs(out, exist_ok=True); open(out + '/looks.txt', 'w').write('\n'.join(looks) + '\n'); print(looks, len(T), 'triangles', flush=True)
LP = np.array([l[0] for l in geo.lamps]); LC = np.array([l[1] / lum(l[1]) * l[2] for l in geo.lamps]); LR = np.array([l[3] for l in geo.lamps]); real = np.flatnonzero(~glow); scene = None
def start():
    global scene
    scene = rs.EmbreeScene(); mc.TriangleMesh(scene, T[real].astype('f'))
def basis(n):
    a = np.where(np.abs(n[:, 2:3]) < .9, [[0, 0, 1.]], [[1., 0, 0]]); x = np.cross(a, n); x /= np.linalg.norm(x, axis=1)[:, None]; return x, np.cross(n, x)
def trace(job):
    "points and which way they face -> light, and where most of it comes from. n of None: a person, lit from all round"
    p, n, seed, bounce, rays, soft = job; g = np.random.default_rng(seed); m = len(p); amb = np.zeros((m, 3)); way = np.zeros((m, 3)); body = n is None; o = p if body else p + n * .012
    for l in range(len(LP)):
        v = LP[l] - o; d2 = (v * v).sum(1); w = (np.full(m, .5) if body else (v * n).sum(1) / np.sqrt(d2)); i = np.flatnonzero((w > 0) & (lum(LC[l]) * w / d2 > .0035))
        if not len(i): continue
        see = np.zeros(len(i))
        for _ in range(soft):
            q = g.normal(size=(len(i), 3)); q *= LR[l] / np.linalg.norm(q, axis=1)[:, None]; e = v[i] + q; L = np.linalg.norm(e, axis=1); e /= L[:, None]; see += scene.run(o[i].astype('f'), e.astype('f'), np.maximum(L - max(.17, LR[l] * 1.05), .01).astype('f'), query='OCCLUDED') < 0
        k = (see / soft * w[i] / (d2[i] + .06))[:, None] * LC[l]; amb[i] += k; way[i] += v[i] / np.sqrt(d2[i])[:, None] * lum(k)[:, None]
    if bounce is not None:
        far = np.zeros((m, 3)); x, y = (None, None) if body else basis(n)
        for r in range(rays):
            u = (r + g.random(m)) / rays; a = (g.random(m) + r * .618034) % 1 * 2 * math.pi
            if body: z = 1 - 2 * u; q = np.sqrt(1 - z * z); d = np.stack([q * np.cos(a), q * np.sin(a), z], 1)
            else: q = np.sqrt(u); d = x * (q * np.cos(a))[:, None] + y * (q * np.sin(a))[:, None] + n * np.sqrt(1 - u)[:, None]
            d = d.astype('f'); h = scene.run(o.astype('f'), d, query='INTERSECT', output=True)['primID']; i = np.flatnonzero(h >= 0); t = real[h[i]]; ok = (FN[t] * d[i]).sum(1) < 0; e = bounce[t] * ok[:, None]; far[i] += e; way[i] += d[i] * (lum(e) / rays * .8)[:, None]
        amb += far / rays
    return amb.astype('f'), way.astype('f')
def run(P, Nn, bounce, rays=RAYS, soft=SOFT):
    s = 16000; J = [(P[i:i + s], None if Nn is None else Nn[i:i + s], i, bounce, rays, soft) for i in range(0, len(P), s)]
    with Pool(4, start) as p: R = p.map(trace, J, 1)
    return np.concatenate([r[0] for r in R]), np.concatenate([r[1] for r in R])
bounce = None
for turn in range(2 if quick else 3):
    g = np.random.default_rng(turn); q = 3; b = g.dirichlet((1, 1, 1), (len(T), q)); p = np.einsum('ijk,ikl->ijl', b, T).reshape(-1, 3); a, _ = run(p, np.repeat(FN, q, 0), bounce, 16, 2); bounce = ALB * a.reshape(-1, q, 3).mean(1); bounce *= np.minimum(1, 4 / (lum(bounce) + 1e-9))[:, None]; print('round', turn, bounce.mean(0), flush=True)
# corners: a touch in from the corner, so what stands against it doesn't blacken it
vi = np.flatnonzero(~isMap); VT = T[vi]; mid = VT.mean(1, keepdims=True); d = mid - VT; l = np.linalg.norm(d, axis=2, keepdims=True); VP = VT + d * np.minimum(.4, .06 / np.maximum(l, 1e-6)); VN = N[vi] * .7 + FN[vi][:, None] * .3; VN /= np.linalg.norm(VN, axis=2)[..., None]
row = np.concatenate([np.round(VT.reshape(-1, 3) * 500), np.round(N[vi].reshape(-1, 3) * 20)], 1).astype(np.int32); _, first, back = np.unique(row, axis=0, return_index=True, return_inverse=True); back = back.ravel(); VA, VW = run(VP.reshape(-1, 3)[first], VN.reshape(-1, 3)[first], bounce); print('corners', len(first), VA.mean(0), flush=True)
# the floor, dot by dot
s = max(W, D) / SIZE; Y, X = np.meshgrid((np.arange(SIZE) + .5) * s, (np.arange(SIZE) + .5) * s, indexing='ij'); q = np.stack([X, Y, rise(X, Y) + .25], -1).reshape(-1, 3); near = np.concatenate([geo.hollow(c) for c in np.array_split(q, 64)]) < .5; q[:, 2] -= .25; f = np.flatnonzero(near); FA, FW = run(q[f], np.broadcast_to([0, 0, 1.], (len(f), 3)).copy(), bounce); img = np.zeros((SIZE * SIZE, 3), 'f'); img[f] = FA; img = img.reshape(SIZE, SIZE, 3); have = near.reshape(SIZE, SIZE); i, j = ndimage.distance_transform_edt(~have, return_distances=False, return_indices=True); img = ndimage.gaussian_filter(img[i, j], (.7, .7, 0)); print('floor', len(f), flush=True)
px = np.concatenate([enc(np.clip(img * EXPO / AMAX, 0, 1)), np.ones(img.shape[:2] + (1,))], 2); Image.fromarray((px[::-1] * 255 + .5).astype('u1'), 'RGBA').convert('RGB').save(out + '/map.png')
light = np.zeros((len(T), 3, 4)); light[vi, :, :3] = enc(np.clip(VA * EXPO / AMAX, 0, 1))[back].reshape(-1, 3, 3); light[glow] = 1
def pack(v):
    "a direction as one 16 bit number: folded flat, 255 steps each way. In the game's axes"
    v = np.stack([v[:, 0], v[:, 2], v[:, 1]], 1); v = v / (np.abs(v).sum(1)[:, None] + 1e-9); a, b = v[:, 0].copy(), v[:, 2].copy(); lo = v[:, 1] < 0; a[lo], b[lo] = (1 - np.abs(v[lo, 2])) * np.where(v[lo, 0] >= 0, 1, -1), (1 - np.abs(v[lo, 0])) * np.where(v[lo, 2] >= 0, 1, -1); return (np.round((a * .5 + .5) * 254) * 255 + np.round((b * .5 + .5) * 254) - 32512).astype(int)
way = np.zeros((len(T), 3, 3)); way[vi] = VW[back].reshape(-1, 3, 3); fw = np.zeros((SIZE * SIZE, 3), 'f'); fw[f] = FW; fw = ndimage.gaussian_filter(fw.reshape(SIZE, SIZE, 3), (6, 6, 0)); m = T[isMap]; way[isMap] = fw[np.clip(m[..., 1] / s, 0, SIZE - 1).astype(int), np.clip(m[..., 0] / s, 0, SIZE - 1).astype(int)] + np.array([0, 0, 1e-4]); UV = np.stack([T[..., 0] / (SIZE * s), T[..., 1] / (SIZE * s)], 2)
# somebody standing there
gx, gy = np.meshgrid(np.arange(W) + .5, np.arange(D) + .5); q = np.stack([gx, gy, rise(gx, gy) + 1.25], -1).reshape(-1, 3); a, w = run(q, None, bounce, 64, 6); pr = np.concatenate([enc(np.clip(a * EXPO / AMAX, 0, 1)) * 255, np.clip(np.linalg.norm(w, axis=1) / (lum(a) + 1e-6), 0, 1)[:, None] * 255], 1).round().astype('u1'); code = (pack(w) + 32512).astype('<u2'); inside = geo.hollow(q) < 0; pr[~inside] = 0
open(out + '/people.bytes', 'wb').write(struct.pack('<ii', W, D) + np.concatenate([pr, code.view('u1').reshape(-1, 2)], 1).tobytes())
# ---------- for the game: x, z up, y ahead. The same corners in the same place, but the game counts a front clockwise ----------
pos = T[..., [0, 2, 1]]; nor = N[..., [0, 2, 1]]; blob = b''; V_ = I_ = 0
for i, key in enumerate(keys):
    m = np.flatnonzero(K == i); p = pos[m].reshape(-1, 3); c = (p.max(0) + p.min(0)) / 2; h = np.maximum((p.max(0) - p.min(0)) / 2, .01); mp = key[2] == 'map'; rec = np.zeros(len(p), dtype=[('p', '<i2', 4), ('n', 'i1', 4), ('c', 'u1', 4), ('l', 'u1', 4)])
    rec['p'][:, :3] = np.round((p - c) / h * 32767); rec['p'][:, 3] = pack(way[m].reshape(-1, 3)); rec['n'][:, :3] = np.round(nor[m].reshape(-1, 3) * 127); rec['n'][:, 3] = np.repeat(AX[m], 3) * 60; rec['c'][:, :3] = np.round(C[m].reshape(-1, 3) * 255); rec['c'][:, 3] = 255
    if mp: rec['l'] = np.round(UV[m].reshape(-1, 2).clip(0, 1) * 65535).astype('<u2').view('u1').reshape(-1, 4)
    else: rec['l'] = np.round(light[m].reshape(-1, 4).clip(0, 1) * 255)
    raw = rec.view(np.dtype((np.void, rec.dtype.itemsize))); _, fi, inv = np.unique(raw, return_index=True, return_inverse=True); o = np.argsort(fi); rank = np.empty(len(o), int); rank[o] = np.arange(len(o)); v = rec[fi[o]]; ix = rank[inv.ravel()].reshape(-1, 3)[:, ::-1]
    wide = len(v) > 65535; blob += struct.pack('<BBBB6fII', MATS.index(key[0]), key[1], ('map', 'big', 'small').index(key[2]), wide, *c, *h, len(v), ix.size) + v.tobytes() + ix.astype('<u4' if wide else '<u2').tobytes(); blob += b'\0' * (-len(blob) % 4); V_ += len(v); I_ += len(ix)
blob = struct.pack('<4sIII', b'KRS1', len(keys), len(solid), 0) + blob + np.array(solid, '<f4').tobytes(); open(out + '/mesh.bytes', 'wb').write(blob); print('written', len(blob) // 1024, 'KB', V_, 'corners', I_, 'triangles')
open(out + '/spots.txt', 'w').write('\n'.join(f"{k} " + ' '.join('%.3f' % x for x in q) for k, v in geo.spots.items() for q in (v if isinstance(v, list) else [v])) + '\n'); np.savez(f'/tmp/{place}_prev.npz', T=T.astype('f'), N=N.astype('f'), AX=AX, C=C.astype('f'), K=K, UV=UV.astype('f'), light=light.astype('f'), way=way.astype('f'), keys=np.array(['|'.join(map(str, k)) for k in keys]))
# how high the rock is over every half meter (0: rock), in 10 cm steps, so the camera behind you stays inside
def roof(where):
    cx, cy = np.meshgrid((np.arange(W * 2) + .5) / 2, (np.arange(D * 2) + .5) / 2); top = np.zeros(cx.shape); low = rise(cx, cy); going = np.ones(cx.shape, bool)
    for z in np.arange(.9, 14.5, .1): going &= geo.hollow(np.stack([cx, cy, low + z], -1)) < 0; top[going] = z
    top[top < 1.6] = 0; open(where + '/roof.bytes', 'wb').write(struct.pack('<ii', W * 2, D * 2) + np.clip(np.round(top * 10), 0, 255).astype('u1').tobytes())
roof(out)
if place == 'climb':      # the floor itself, a hand's breadth at a time: every half meter, in centimeters
    cx, cy = np.meshgrid(np.arange(W * 2 + 1) / 2, np.arange(D * 2 + 1) / 2); open(out + '/rise.bytes', 'wb').write(struct.pack('<ii', W * 2 + 1, D * 2 + 1) + np.round(rise(cx, cy) * 100).astype('<i2').tobytes())
