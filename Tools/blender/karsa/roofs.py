"""How high everything that stops you in Karsa is, and a ladder up the back of whatever has a roof left.
python3 roofs.py <city.txt without heights> <out> <houses> <marks> <first street>      (the last three are mesh.bytes from bake.py, not packed)
python3 roofs.py street <first street's mesh.bytes> <out> before it; python3 roofs.py yard <base mesh.bytes> <solids.txt> <spots.txt> <city.txt> after it
Adds a height to every S line, and T lines: footprint x0 x1 z0 z1, the ladder's foot x z, the way it faces, the edge."""
import struct, sys, math
import numpy as np
import city
C = .125

def tris(path):
    d = open(path, 'rb').read(); k, _, _ = struct.unpack_from('<III', d, 4); o = 16; out = {}
    for _ in range(k):
        kind, band, size, wide = d[o:o + 4]; f = np.array(struct.unpack_from('<6f', d, o + 4)); nv, ni = struct.unpack_from('<II', d, o + 28); o += 36
        v = np.frombuffer(d, 'u1', nv * 20, o).reshape(nv, 20)[:, :6].copy().view('<i2') / 32767 * f[3:] + f[:3]; o += nv * 20
        ix = np.frombuffer(d, '<u4' if wide else '<u2', ni, o).astype(int); o += ni * (4 if wide else 2); o += -o % 4
        if size < 2: out.setdefault(band, []).append(v[ix].reshape(-1, 3, 3))
    return {b: np.concatenate(v) for b, v in out.items()}

def above(T, h, x0, z0):
    "the highest thing over every square of h"
    H, W = h.shape
    for t in T:
        x, y = (t[:, 0] - x0) / C, (t[:, 2] - z0) / C; i0, i1 = int(max(0, math.floor(x.min()))), int(min(W - 1, math.ceil(x.max()))); j0, j1 = int(max(0, math.floor(y.min()))), int(min(H - 1, math.ceil(y.max())))
        if i1 < i0 or j1 < j0: continue
        D = (y[1] - y[2]) * (x[0] - x[2]) + (x[2] - x[1]) * (y[0] - y[2]); s = h[j0:j1 + 1, i0:i1 + 1]
        if abs(D) < 1e-6:          # a wall seen edge on
            for a, b in ((0, 1), (1, 2), (2, 0)):
                n = int(max(abs(x[a] - x[b]), abs(y[a] - y[b]))) + 1; k = np.linspace(0, 1, n + 1); I = np.clip((x[a] + (x[b] - x[a]) * k).astype(int), 0, W - 1); J = np.clip((y[a] + (y[b] - y[a]) * k).astype(int), 0, H - 1); np.maximum.at(h, (J, I), t[a, 1] + (t[b, 1] - t[a, 1]) * k)
            continue
        X, Y = np.meshgrid(np.arange(i0, i1 + 1) + .5, np.arange(j0, j1 + 1) + .5); u = ((y[1] - y[2]) * (X - x[2]) + (x[2] - x[1]) * (Y - y[2])) / D; w = ((y[2] - y[0]) * (X - x[2]) + (x[0] - x[2]) * (Y - y[2])) / D; q = 1 - u - w; m = (u >= -.02) & (w >= -.02) & (q >= -.02); z = u * t[0, 1] + w * t[1, 1] + q * t[2, 1]; s[m] = np.maximum(s[m], z[m])
    return h

def main(src, dst, houses, marks, street):
    M = 12; N = int((city.SIZE + 2 * M) / C); full = np.full((N, N), -9.); lib = tris(houses); rows = [t.split() for t in open(src) if t.strip()]; shapes = {}
    for i, T in lib.items(): sx, sz = -64 * (i % 8), 24 + 64 * (i // 8); shapes[i] = above(T, np.full((200, 200), -9.), sx - 12.5, sz - 12.5)
    H = [(int(w[1]), float(w[2]), float(w[3])) for w in rows if w[0] == 'H']
    for i, x, z in H: a, b = round((x - 12.5 + M) / C), round((z - 12.5 + M) / C); s = full[b:b + 200, a:a + 200]; np.maximum(s, shapes[i], out=s)
    for T in tris(marks).values(): above(T, full, -M, -M)
    for T in tris(street).values(): above(T + np.array([city.SIZE * 0 + 140., 0, 0]), full, -M, -M)
    at = lambda v: int((v + M) / C); shut = np.zeros((N, N), bool); out = []
    for w in rows:
        if w[0] != 'S': out.append(' '.join(w)); continue
        x0, x1, z0, z1 = map(float, w[1:5]); s = full[at(z0):at(z1) + 1, at(x0):at(x1) + 1]; h = float(np.percentile(s, 70)); out.append('S %.2f %.2f %.2f %.2f %.2f' % (x0, x1, z0, z1, h if h > .2 else .75)); shut[at(z0 - .3):at(z1 + .3) + 1, at(x0 - .3):at(x1 + .3) + 1] = True
    def ladder(foot, x, z, ix, iz, least=5.):
        "at x z on a wall, going into it along ix iz: is there room at the bottom, and a roof at the top?"
        for d in np.arange(.45, 1.3, .1):
            if shut[at(z - iz * (d + .12)), at(x - ix * (d + .12))] and d > .55: return None
        inside = np.array([full[at(z + iz * d + ix * e), at(x + ix * d + iz * e)] for d in np.arange(.7, 1.9, .15) for e in (-.3, 0, .3)]); roof = float(np.median(inside))
        if roof < least or np.abs(inside - roof).max() > .3: return None
        edge = max(roof, float(max(full[at(z + iz * d), at(x + ix * d)] for d in (0, .1, .2, .3))))
        return None if edge > roof + 1.6 else (edge, 'T %.2f %.2f %.2f %.2f %.2f %.2f %d %.2f' % (*foot, x - ix * .42, z - iz * .42, round(math.degrees(math.atan2(ix, iz))) % 360, edge + .05))
    n = 0; into = dict(E=(1, 0), W=(-1, 0), N=(0, 1), S=(0, -1))
    for i, x, z in H:
        bays, way = city.KINDS[i // 4][0], city.WAYS[i % 4]; ix, iz = into[way]; half = bays * city.BAY / 2; bx, bz = x - ix * 8.31, z - iz * 8.31; foot = (min(x, bx) - (half if iz else 0), max(x, bx) + (half if iz else 0), min(z, bz) - (half if ix else 0), max(z, bz) + (half if ix else 0)); got = []
        for k in range(1, bays): e = k * city.BAY - half; l = ladder(foot, bx + iz * e, bz + ix * e, ix, iz); got += [(l[0] - abs(e) * .02, l[1])] if l else []
        if got: out.append(max(got)[1]); n += 1
    big = 0
    for name, (x0, z0, x1, z1), h, kind in city.PLACES:
        if name == 'Embassy': x0, z0, x1, z1 = x0 + 16, z0 + 6, x1 - 12, z1 - 6
        if name == 'Power station': z1 -= 10
        if name not in ('Hotel Varos', 'Hospital', 'School', 'Cinema', 'Embassy', 'Power station'): continue
        got = []
        for ix, iz, a, b, wx, wz in ((1, 0, z0, z1, x0, None), (-1, 0, z0, z1, x1, None), (0, 1, x0, x1, None, z0), (0, -1, x0, x1, None, z1)):
            for bay in np.arange(3.2, 5.3, .1):
                m = max(1, int((b - a) / bay)); w = (b - a) / m
                for k in range(1, m):
                    e = a + k * w; l = ladder((x0, x1, z0, z1), wx if wx is not None else e, wz if wz is not None else e, ix, iz)
                    if l and abs(bay - dict(zip(('Hotel Varos', 'Hospital', 'School', 'Cinema', 'Embassy', 'Power station'), (3.6, 3.4, 3.8, 5, 3.4, 4.2)))[name]) < .05: got.append((abs(e - (a + b) / 2), l[1]))
        if got: out.append(max(got)[1]); big += 1; print(name, max(got)[1])
        else: print(name, 'no ladder')
    open(dst, 'w').write('\n'.join(out) + '\n'); print(n, 'houses of', len(H), 'and', big, 'landmarks have a way up'); return full

def yard(mesh, solids, spots, dst):
    "the base outside the gate, with the same heights, onto the end of the city: tables stay low though there's a roof over them"
    T = np.concatenate(list(tris(mesh).values())); x0, z0 = 140., -70.; both = [above(q, np.full((int(72 / C), int(80 / C)), -9.), x0, z0) for q in (T, T[T[:, :, 1].max(1) < 2.45])]; out = []
    for t in open(solids):
        a, b, c, d = map(float, t.split()); all_, low = (float(np.percentile(h[max(0, int((c - z0) / C)):int((d - z0) / C) + 1, max(0, int((a - x0) / C)):int((b - x0) / C) + 1], 70)) for h in both)
        h = low if min(b - a, d - c) > .35 and (b - a) * (d - c) < 8 and low > .3 else all_; out.append('S %.2f %.2f %.2f %.2f %.2f' % (a, b, c, d, h if h > .2 else .75))
    open(dst, 'a').write('\n'.join(out) + '\n' + open(spots).read()); print(len(out), 'in the yard')

def street(mesh, dst):
    "what stops you in the first street, from its mesh.bytes, as the city writes it"
    d = open(mesh, 'rb').read(); n = struct.unpack_from('<I', d, 8)[0]; q = np.frombuffer(d[-n * 16:], '<f4').reshape(-1, 4); open(dst, 'w').write(''.join('S %.2f %.2f %.2f %.2f\n' % (a + 140, b + 140, c, e) for a, b, c, e in q)); print(n, 'in the first street')

if __name__ == '__main__':
    if sys.argv[1] == 'street': street(*sys.argv[2:]); sys.exit()
    if sys.argv[1] == 'yard': yard(*sys.argv[2:]); sys.exit()
    f = main(*sys.argv[1:])
    from PIL import Image
    Image.fromarray(np.clip(f[::-3, ::3] * 12, 0, 255).astype('u1')).save('/tmp/heights.png')
