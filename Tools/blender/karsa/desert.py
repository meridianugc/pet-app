"""The desert round Karsa, for whoever comes down out of the sky: sand that drifts in over the edge of the city's own ground, so
there's no straight line where one stops, low dunes, and higher ones further out (they stand over the game's own town, a kilometer
south). Open to the sky everywhere, so its light needs no working out. Puts itself in the packed mesh.bytes in place of the old one:
python3 desert.py <ground/mesh.bytes>      (after bake.py ground and pack.py)"""
import sys, struct, math, numpy as np
import city, pack
from geo import noise2, rgb, MATS
OUT = 64; W = city.SIZE

def unsplit(b, n, k): q = np.frombuffer(b, 'u1'); half = len(q) // 2; return (q[:half].astype('<u2') | (q[half:].astype('<u2') << 8)).reshape(k, n).T
def unzig(u): u = u.astype('i4'); return ((u >> 1) ^ -(u & 1))
def corners(p, nv):
    "position (0..1 of its half size), normal, tint and light of a packed piece that carries its own light"
    a = np.cumsum(unzig(unsplit(p[36:36 + nv * 8], nv, 4)), 0).astype('<i2'); r = np.frombuffer(p[36 + nv * 8:36 + nv * 20], 'u1').reshape(12, nv).T; return a[:, :3] / 32767, np.cumsum(r, 0).astype('u1')

def shape():
    o = np.concatenate([np.arange(38, 200, 6.), 200 * (3000 / 200) ** np.linspace(0, 1, 60)]); a = np.linspace(0, 2 * math.pi, 289); O, A = np.meshgrid(o, a, indexing='ij'); ca, sa = np.cos(A), np.sin(A)
    edge = W / 2 / np.maximum(np.abs(ca), np.abs(sa)); X, Z = W / 2 + ca * (edge + O), W / 2 + sa * (edge + O); off = np.hypot(np.maximum(np.maximum(-X, X - W), 0), np.maximum(np.maximum(-Z, Z - W), 0))      # how far outside the wall
    s = lambda v: np.clip(v, 0, 1) ** 2 * (3 - 2 * np.clip(v, 0, 1)); n = noise2(X * .03 + 90, Z * .03 + 90, 71, 4); m = noise2(X * .006 + 40, Z * .006 + 40, 72, 5); rid = 1 - np.abs(noise2(X * .0035 + 60, Z * .0035 + 60, 73, 4) * 2 - 1)
    drift = off + (noise2(X * .016 + 30, Z * .016 + 30, 74, 3) - .5) * 130 * np.clip(off / 60, 0, 1); Y = -1.0 + 2.1 * s((drift - 78) / 44) + (n - .5) * 1.7 * s((off - 70) / 40) + s((off - 260) / 700) * m * 14 + s((off - 550) / 900) * (12 + 44 * rid)
    k = noise2(X * .012 + 60, Z * .012 + 200, 12, 3); f = noise2(X * .06 + 60, Z * .06 + 200, 12, 3); c = np.array(rgb('#93816A')) * (.75 + .25 * k + .25 * f)[..., None] * (1 + (m[..., None] - .5) * np.array([.16, .1, .02]))
    for q in (Y, c): q[:, -1] = q[:, 0]
    P = np.stack([X, Y, Z], 2); gu = np.gradient(P, axis=0); gv = np.gradient(P, axis=1); gv[:, 0] = gv[:, -1] = (P[:, 1] - P[:, -2]) / 2; N = np.cross(gv, gu); N *= np.sign(N[..., 1:2]); N /= np.linalg.norm(N, axis=2)[..., None]; return P, N, c

def piece(light):
    P, N, c = shape(); h, w = P.shape[:2]; p = P.reshape(-1, 3); mid = (p.max(0) + p.min(0)) / 2; half = (p.max(0) - p.min(0)) / 2; r = np.zeros(len(p), dtype=[('p', '<i2', 4), ('n', 'i1', 4), ('c', 'u1', 4), ('l', 'u1', 4)])
    r['p'][:, :3] = np.round((p - mid) / half * 32767); r['n'][:, :3] = np.round(N.reshape(-1, 3) * 127); r['n'][:, 3] = 120; r['c'][:, :3] = np.round(np.clip(c, 0, 1).reshape(-1, 3) * 255); r['c'][:, 3] = 255; r['l'] = light
    i = (np.arange(h - 1)[:, None] * w + np.arange(w - 1)).ravel(); ix = np.stack([i, i + 1, i + w, i + 1, i + w + 1, i + w], 1).reshape(-1, 3)
    up = np.cross(p[ix[0, 1]] - p[ix[0, 0]], p[ix[0, 2]] - p[ix[0, 0]])[1]; ix = ix if up > 0 else ix[:, ::-1]        # the game shows the side it goes round clockwise: up, in its left-handed space
    raw = r.tobytes() + ix.astype('<u2').tobytes(); return struct.pack('<BBBB6fII', MATS.index('dirt'), OUT, 1, 0, *mid, *half, len(p), ix.size) + raw + b'\0' * (-len(raw) % 4)

if __name__ == '__main__':
    f = sys.argv[1]; d = open(f, 'rb').read(); assert d[:4] == b'KRS2'; n, squares, whole = struct.unpack_from('<III', d, 4); o = 16; keep = []; old = None
    for _ in range(n):
        nv, ni = struct.unpack_from('<II', d, o + 28); q = d[o:o + 36 + nv * 20 + ni * 3]; o += len(q); wide = q[3]; full = 36 + nv * 20 + ni * (4 if wide else 2); full += -full % 4
        if q[0] == MATS.index('dirt') and q[1] == OUT and q[2] == 1: old = q; gone = full
        else: keep.append(q)
    nv = struct.unpack_from('<I', old, 28)[0]; at, r = corners(old, nv); far = np.abs(at).max(1) > .5; light = np.median(r[far, 8:], 0).astype('u1'); print('old', nv, 'corners, light', light, 'normal', r[far][0, :4], 'halves', struct.unpack_from('<6f', old, 4))
    new = piece(light); p = pack.pack(b'KRS1' + struct.pack('<III', 1, 0, 0) + new)[16:]; print('new', struct.unpack_from('<II', new, 28))
    open(f, 'wb').write(b'KRS2' + struct.pack('<III', n, squares, whole - gone + len(new)) + b''.join(keep) + p + d[o:]); print('was', len(d) // 1024, 'KB, now', (len(d) - len(old) + len(p)) // 1024)
