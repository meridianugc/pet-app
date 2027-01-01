"""Lights Karsa once, for good, and writes it for the game: python3 bake.py <out folder> <tiles folder> [quick] [camp]
("camp" does Dry Lake, camp.py, instead of the street; "road" the canyon in ../mine, which joins on to itself; "saltflat" the way out of the mine, there too; "houses" the houses the whole city is made of, houses.py)

Walls, floors and ground get their light in one picture (map.png: colour = light from the sky and off other walls, alpha =
how much of the sun arrives). Everything else carries the same four numbers at its corners. The game adds the sun itself,
so bumps and people's shadows work. mesh.bytes holds the shapes and the squares nobody can walk through."""
import sys, os, math, struct, numpy as np
from multiprocessing import Pool
import embreex.rtcore_scene as rs, embreex.mesh_construction as mc
from scipy import ndimage
from PIL import Image
import geo
from geo import noise2, MATS
place = next((__import__('ice' if q == 'icetop' else q) for q in ('camp', 'houses', 'ground', 'marks', 'base', 'ridge', 'quay', 'front', 'road', 'saltflat', 'icetop', 'ice', 'aloft') if q in sys.argv), geo); build = place.build; MX = getattr(place, 'MX', 40)      # the game's x = MX - x
out = sys.argv[1]; quick = 'quick' in sys.argv; RAYS = 24 if quick else 128; SIZE = 1024 if quick else getattr(place, 'SIZE', 2048); DENS = .5 if quick else 1
SUN = getattr(place, 'SUN', np.array([-.62, -.55, .36])); SUN = SUN / np.linalg.norm(SUN); SUNC = getattr(place, 'SUNC', np.array([1, .72, .45]) * 3.4); AMAX = 3.2      # AMAX: what white means in the picture
lin = lambda c: np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92); enc = lambda c: np.where(c > .0031308, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055, c * 12.92)
AIM = dict(plaster=.46, concrete=.33, brick=.13, road=.15, dirt=.21, metal=.26, wood=.20, cloth=.42)      # how light each surface ends up on average, over tile and tint
AIM.update(getattr(place, 'AIM', {}))
lum = lambda c: c @ np.array([.2126, .7152, .0722])

parts, solid = build(); keys = sorted(parts); T = []; N = []; AX = []; C = []; K = []
for i, k in enumerate(keys):
    for t, n, a, c in parts[k]: T.append(t); N.append(n); AX.append(a); C.append(np.broadcast_to(c, t.shape)); K.append(np.full(len(t), i))
T, N, AX, C, K = map(np.concatenate, (T, N, AX, C, K)); C = np.clip(C, 0, 1); isMap = np.array([k[2] == 'map' for k in keys])[K]; mats = np.array([MATS.index(k[0]) for k in keys])[K]; ALB = lin(C.mean(1)); FN = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); FN /= np.linalg.norm(FN, axis=1)[:, None]
# How much each tile has to be brightened to get there (looks.txt), and the colour each surface throws back.
tiles = sys.argv[2]; area = np.linalg.norm(np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]), axis=1); looks = []
for i, name in enumerate(MATS):
    f = f'{tiles}/{name}_c.png'; tile = lin(np.asarray(Image.open(f).convert('RGB').resize((256, 256), Image.BOX)) / 255.).reshape(-1, 3).mean(0) if os.path.exists(f) else np.ones(3)
    m = mats == i; gain = (lum(tile) / tile) ** (.45 if name == 'road' else .8); gain = gain * AIM.get(name, .3) / lum((ALB[m] * area[m, None]).sum(0) / area[m].sum() * tile * gain); ALB[m] = np.clip(ALB[m] * tile * gain, 0, .85); looks.append(f'{name} {geo.TILE[name]} ' + ' '.join('%.3f' % q for q in gain))      # most of the tile's own cast comes off: the tint has the colour
os.makedirs(out, exist_ok=True); looks = [getattr(place, 'look', lambda l: l)(l) for l in looks if 'nan' not in l]; open(out + '/looks.txt', 'w').write('\n'.join(looks) + '\n'); print(looks)
print('triangles', len(T), 'mapped', isMap.sum(), flush=True)

def sky(d):
    up = np.clip(d[:, 2], 0, 1)[:, None]; s = np.clip(d @ SUN, 0, 1)[:, None]; h = np.array([.86, .70, .52]); z = np.array([.36, .43, .54])
    return 1.95 * (h + (z - h) * (1 - (1 - up) ** 2.4)) + np.array([1.2, .75, .42]) * s ** 6 * 1.2
sky = getattr(place, 'sky', sky)
scene = None
def start():
    global scene
    scene = rs.EmbreeScene(); mc.TriangleMesh(scene, np.concatenate([T] + ([T + P, T - P] if (P := getattr(place, 'PERIOD', None)) is not None else [])).astype('f'))
def basis(n):
    a = np.where(np.abs(n[:, 2:3]) < .9, [[0, 0, 1.]], [[1., 0, 0]]); x = np.cross(a, n); x /= np.linalg.norm(x, axis=1)[:, None]; return x, np.cross(n, x)
lit = None      # after the first round: light on every triangle's corners / map
def trace(job):
    "p, n: points and which way they face -> light from all round (1st: sky only; 2nd: and off the walls), and the sun's share"
    p, n, seed, bounce = job; g = np.random.default_rng(seed); m = len(p); x, y = basis(n); amb = np.zeros((m, 3)); o = p + n * .012
    for r in range(RAYS):
        u = (r + g.random(m)) / RAYS; v = (g.random(m) + r * .618034) % 1; q = np.sqrt(u); a = v * 2 * math.pi; d = x * (q * np.cos(a))[:, None] + y * (q * np.sin(a))[:, None] + n * np.sqrt(1 - u)[:, None]; d = d.astype('f')
        h = scene.run(o.astype('f'), d, query='INTERSECT', output=True); pid = h['primID']; miss = pid < 0; amb[miss] += sky(d[miss])
        if bounce is not None:
            i = np.flatnonzero(~miss); t = pid[i] % len(T); back = (FN[t] * d[i]).sum(1) > 0; amb[i] += bounce[t] * (~back)[:, None] 
    amb /= RAYS
    for at, col, reach in getattr(place, 'LAMPS', ()):      # what hangs, stands and burns there: each lights what it can see
        q = at - p; far = np.linalg.norm(q, axis=1); q /= far[:, None] + 1e-6; face = (n * q).sum(1); i = np.flatnonzero((far < reach) & (face > -.1))
        if len(i) == 0: continue
        see = np.ones(len(i)); hid = scene.run(o[i].astype('f'), q[i].astype('f'), query='INTERSECT', output=True); see = (hid['primID'] < 0) | (hid['tfar'] > far[i] - .55); amb[i] += col * (see * np.clip(face[i] * .85 + .15, 0, 1) * (1 - (far[i] / reach) ** 2) ** 2 / (1.2 + far[i] ** 2))[:, None]
    w = n @ SUN; sun = np.zeros(m); f = np.flatnonzero(w > -.35); S = 4 if quick else 12
    sx, sy = basis(SUN[None])
    for r in range(S): a = g.random(len(f)) * 2 * math.pi; q = np.sqrt(g.random(len(f))) * .012; d = SUN + sx * (np.cos(a) * q)[:, None] + sy * (np.sin(a) * q)[:, None]; sun[f] += scene.run((p[f] + n[f] * .02).astype('f'), d.astype('f'), query='OCCLUDED') < 0
    return amb.astype('f'), (sun / S).astype('f')

# ---------- where each flat piece goes in the picture ----------
def charts():
    idx = np.flatnonzero(isMap); f = FN[idx]; hf = np.isin(np.array([keys[k][0] for k in K[idx]]), ['road', 'dirt', 'rock', 'saltfloor']); ax = np.where(hf, 2, AX[idx]); sg = np.sign(np.take_along_axis(f, ax[:, None], 1)[:, 0])
    off = np.where(hf, 0, np.round((T[idx].mean(1) * f).sum(1) * 50)); key = np.stack([K[idx], ax, sg, off, *(np.round(f * 40).T * ~hf)], 1); _, grp = np.unique(key, axis=0, return_inverse=True); L = []
    for g in range(grp.max() + 1):
        t = idx[grp == g]; a = ax[grp == g][0]; e = [(1, 2), (0, 2), (0, 1)][a]; P = T[t][:, :, e]
        # pieces that touch stay together; the rest go their own ways
        lo = P.min((0, 1)); c = np.floor((P.mean(1) - lo) / 12).astype(int); _, s = np.unique(c, axis=0, return_inverse=True)
        for q in range(s.max() + 1):
            m = t[s == q]; p = T[m][:, :, e]; name = keys[K[m[0]]][0]; cy = T[m].mean((0, 1)); front = name == 'plaster' and a == 0 and 7.2 < abs(cy[0]) < 7.5 and FN[m[0]][0] * cy[0] < 0
            d = 20 if name == 'road' else 17 if front else 13 if name == 'brick' else (9 if abs(cy[0]) < 19.4 else 2) if name == 'dirt' else 8 if name == 'plaster' and abs(cy[0]) < 12 else 5
            if hasattr(place, 'FRONT'): d = place.FRONT(name, a, cy)
            L.append([m, e, p.min((0, 1)), p.max((0, 1)), d * DENS])
    return L
def pack(L, k):
    "tall ones first, along shelves"
    z = [np.ceil((c[3] - c[2]) * c[4] * k).astype(int) + 5 for c in L]; o = sorted(range(len(L)), key=lambda i: -z[i][1]); x = y = h = 0; at = {}
    for i in o:
        w, q = z[i]
        if w > SIZE: return None
        if x + w > SIZE: x = 0; y += h; h = 0
        if h == 0: h = q
        if y + q > SIZE: return None
        at[i] = (x, y, w, q); x += w
    return at
L = charts(); k = 1.3
while (at := pack(L, k)) is None: k *= .97
print('pieces', len(L), 'light every %.1f cm on the street' % (100 / (20 * DENS * k)), flush=True)
UV = np.zeros((len(T), 3, 2)); PX = []; PP = []; PN = []
for i, (m, e, lo, hi, d) in enumerate(L):
    x, y, w, h = at[i]; d *= k; p = (T[m][:, :, e] - lo) * d + 2.5; UV[m] = (p + (x, y)) / SIZE
    for t, q in zip(m, p):
        a = np.floor(q.min(0) - .5).astype(int).clip(0); b = np.ceil(q.max(0) + .5).astype(int); X, Y = np.meshgrid(np.arange(a[0], min(b[0], w)) + .5, np.arange(a[1], min(b[1], h)) + .5); X, Y = X.ravel(), Y.ravel(); D = (q[1, 0] - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (q[1, 1] - q[0, 1])
        if abs(D) < 1e-9: continue
        v = ((X - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (Y - q[0, 1])) / D; u = ((q[1, 0] - q[0, 0]) * (Y - q[0, 1]) - (X - q[0, 0]) * (q[1, 1] - q[0, 1])) / D; s = (v >= -1e-6) & (u >= -1e-6) & (u + v <= 1 + 1e-6)
        if not s.any(): continue
        B = np.stack([1 - u - v, v, u], 1)[s]; PX.append(((Y[s] - .5).astype(int) + y) * SIZE + (X[s] - .5).astype(int) + x); PP.append(B @ T[t]); n = B @ N[t]; PN.append(n / np.linalg.norm(n, axis=1)[:, None])
PX, PP, PN = map(np.concatenate, (PX, PP, PN)); _, u = np.unique(PX, return_index=True); PX, PP, PN = PX[u], PP[u], PN[u]; print('dots', len(PX), flush=True)
# corners of the rest: a touch in from the corner, so a wall doesn't blacken it
vi = np.flatnonzero(~isMap & (np.array([q[1] for q in keys])[K] != 255)); VT = T[vi]; mid = VT.mean(1, keepdims=True); d = mid - VT; l = np.linalg.norm(d, axis=2, keepdims=True); VP = VT + d * np.minimum(.4, .06 / np.maximum(l, 1e-6)); VN = N[vi] * .6 + FN[vi][:, None] * .4; VN /= np.linalg.norm(VN, axis=2)[..., None]
row = np.concatenate([np.round(VT.reshape(-1, 3) * 500), np.round(N[vi].reshape(-1, 3) * 20)], 1).astype(np.int32); _, first, back = np.unique(row, axis=0, return_index=True, return_inverse=True); back = back.ravel(); VP, VN = VP.reshape(-1, 3)[first], VN.reshape(-1, 3)[first]; print('corners', len(VP), flush=True)

def run(P_, N_, bounce):
    n = 20000; J = [(P_[i:i + n], N_[i:i + n], i, bounce) for i in range(0, len(P_), n)]
    with Pool(4, start) as p: R = p.map(trace, J, 1)
    return np.concatenate([r[0] for r in R]), np.concatenate([r[1] for r in R])
bounce = None
for turn in range(1 if quick else 2):
    # light on each triangle, coarse: big ones by a few points, enough for what they throw back
    g = np.random.default_rng(1); q = 4; b = g.dirichlet((1, 1, 1), (len(T), q)); p = np.einsum('ijk,ikl->ijl', b, T).reshape(-1, 3); save = RAYS; RAYS = 12
    a, s = run(p, np.repeat(FN, q, 0), bounce); RAYS = save; a = a.reshape(-1, q, 3).mean(1); s = s.reshape(-1, q).mean(1); bounce = ALB * (a + SUNC * (s * np.clip(FN @ SUN, 0, 1))[:, None]); print('round', turn, bounce.mean(0), flush=True)
A, S = run(PP, PN, bounce); VA, VS = run(VP, VN, bounce); A, VA = [np.sqrt(q * q + getattr(place, 'LEAST', 0.) ** 2) for q in (A, VA)]; print('traced', A.mean(0), S.mean(), flush=True)
# years of dirt: runs under the sills, soot over the holes, a dark band where the wall meets the street
x, y, z = PP.T; wall = np.abs(PN[:, 2]) < .5; along = np.where(np.abs(PN[:, 0]) > .5, y, x); big = noise2(along * .35 + 90, z * .35 + 50, 31, 5); run_ = noise2(along * 5 + 50, z * .30 + 70, 32, 4); low = np.clip(1 - (z + .5 * noise2(along * 1.6 + 90, z * .4 + 9, 33, 3) - .1) / 1.5, 0, 1) ** 1.4
dirt = np.where(wall, (1 - .42 * np.clip(big * 2.2 - .95, 0, 1)) * (1 - .38 * np.clip(run_ * 3 - 1.45, 0, 1)) * (1 - .5 * low), 1 - .30 * np.clip(noise2(x * .3 + 70, y * .3 + 200, 34, 5) * 2.4 - 1.0, 0, 1))
A *= dirt[:, None]; S = S * dirt
img = np.zeros((SIZE * SIZE, 4), 'f'); img[PX, :3] = A; img[PX, 3] = S; have = np.zeros(SIZE * SIZE, bool); have[PX] = True; img = img.reshape(SIZE, SIZE, 4); have = have.reshape(SIZE, SIZE)
i, j = ndimage.distance_transform_edt(~have, return_distances=False, return_indices=True); img = img[i, j]
soft = ndimage.gaussian_filter(img, (.6, .6, 0)); img[..., :3] = np.where(have[..., None], soft[..., :3], img[..., :3])
os.makedirs(out, exist_ok=True); px = np.concatenate([enc(np.clip(img[..., :3] / AMAX, 0, 1)), np.clip(img[..., 3:], 0, 1)], 2); Image.fromarray((px[::-1] * 255 + .5).astype('u1'), 'RGBA').save(out + '/map.png')
L4 = np.concatenate([enc(np.clip(VA / AMAX, 0, 1)), VS[:, None]], 1)[back].reshape(-1, 3, 4); light = np.zeros((len(T), 3, 4)); light[vi] = L4
if hasattr(place, 'GLOW'): light[mats == MATS.index('glow'), :, :3] = enc(np.array(place.GLOW / AMAX)); light[mats == MATS.index('glow'), :, 3] = 0

# ---------- for the game: x = MX - x, y = z, z = 24 - y (the street runs along +z) ----------
pos = np.stack([MX - T[..., 0], T[..., 2], 24 - T[..., 1]], 2); nor = np.stack([-N[..., 0], N[..., 2], -N[..., 1]], 2); blob = b''; V_ = I_ = 0
shown = [i for i, q in enumerate(keys) if q[1] != 255]          # 255: only there to throw shade
for i in shown:
    key = keys[i]; m = np.flatnonzero(K == i); p = pos[m].reshape(-1, 3); c = (p.max(0) + p.min(0)) / 2; s = np.maximum((p.max(0) - p.min(0)) / 2, .01); mp = key[2] == 'map'
    rec = np.zeros(len(p), dtype=[('p', '<i2', 4), ('n', 'i1', 4), ('c', 'u1', 4), ('l', 'u1', 4)])
    rec['p'][:, :3] = np.round((p - c) / s * 32767); rec['n'][:, :3] = np.round(nor[m].reshape(-1, 3) * 127); rec['n'][:, 3] = np.repeat(AX[m], 3) * 60; rec['c'][:, :3] = np.round(C[m].reshape(-1, 3) * 255); rec['c'][:, 3] = 255
    if mp: rec['l'] = np.round(UV[m].reshape(-1, 2).clip(0, 1) * 65535).astype('<u2').view('u1').reshape(-1, 4)
    else: rec['l'] = np.round(light[m].reshape(-1, 4).clip(0, 1) * 255)
    raw = rec.view(np.dtype((np.void, rec.dtype.itemsize))); _, fi, inv = np.unique(raw, return_index=True, return_inverse=True); o = np.argsort(fi); rank = np.empty(len(o), int); rank[o] = np.arange(len(o)); v = rec[fi[o]]; ix = rank[inv.ravel()].reshape(-1, 3)
    # the mirror of x and z leaves the winding as it was seen from outside; the game wants it the other way round
    ix = ix[:, ::-1] if np.einsum('i,i', np.cross(pos[m[0], 1] - pos[m[0], 0], pos[m[0], 2] - pos[m[0], 0]), nor[m[0]].mean(0)) < 0 else ix
    wide = len(v) > 65535; blob += struct.pack('<BBBB6fII', MATS.index(key[0]), key[1], ('map', 'big', 'small').index(key[2]), wide, *c, *s, len(v), ix.size) + v.tobytes() + ix.astype('<u4' if wide else '<u2').tobytes(); blob += b'\0' * (-len(blob) % 4); V_ += len(v); I_ += len(ix)
sq = [(MX - b, MX - a, 24 - d, 24 - c) for a, b, c, d in solid]
blob = struct.pack('<4sIII', b'KRS1', len(shown), len(sq), 0) + blob + np.array(sq, '<f4').tobytes(); open(out + '/mesh.bytes', 'wb').write(blob); print('written', len(blob) // 1024, 'KB', V_, 'corners', I_, 'triangles')
np.savez('/tmp/karsa_prev.npz', T=T.astype('f'), N=N.astype('f'), AX=AX, C=C.astype('f'), K=K, UV=UV.astype('f'), light=light.astype('f'), keys=np.array(['|'.join(map(str, k)) for k in keys]))
if hasattr(place, 'write'): place.write(out)
