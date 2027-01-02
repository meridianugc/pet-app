"""Takes the wings off the suits drawn in light in the lab, without baking the room again.
python nowings.py <mesh.bytes>   (a finished, packed file; written back in place)"""
import os, struct, sys
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../karsa'))
from pack import pack
HOLO = 11; WINGED = {100 + 17: 'ghost2', 100 + 22: 'ghost7', 100 + 23: 'tableghost'}      # Sunchaser, Daybreak and the Saltfire over the table

def zag(u): u = u.astype('<u2'); return ((u >> 1) ^ (0 - (u & 1)).astype('<u2')).astype('<u2')
def whole(d, o, n, k): a = np.frombuffer(d, 'u1', n * k * 2, o); return (a[:n * k].astype('<u2') | a[n * k:].astype('<u2') << 8).reshape(k, n).T
def add(a): return np.cumsum(a, axis=0, dtype=a.dtype)

def unpack(d):
    "KRS2 back to KRS1, piece by piece"
    assert d[:4] == b'KRS2'; n = struct.unpack_from('<I', d, 4)[0]; o = 16; out = []
    for _ in range(n):
        head = d[o:o + 36]; size, wide = head[2], head[3]; nv, ni = struct.unpack_from('<II', head, 28); o += 36; v = np.zeros((nv, 20), 'u1')
        v[:, :8] = add(zag(whole(d, o, nv, 4))).copy().view('u1').reshape(nv, 8); o += nv * 8
        if size == 0: v[:, 8:16] = add(np.frombuffer(d, 'u1', nv * 8, o).reshape(8, nv).T); o += nv * 8; v[:, 16:] = add(zag(whole(d, o, nv, 2))).copy().view('u1').reshape(nv, 4); o += nv * 4
        else: v[:, 8:] = add(np.frombuffer(d, 'u1', nv * 12, o).reshape(12, nv).T); o += nv * 12
        c = np.frombuffer(d, 'u1', ni * 3, o).reshape(3, ni).astype('i8'); o += ni * 3; c = c[0] | c[1] << 8 | c[2] << 16; c = (c >> 1) ^ -(c & 1); ix = np.empty(ni, 'i8'); top = -1
        for i, x in enumerate(c.tolist()):
            w = top + 1 - x; ix[i] = w; top = w if w > top else top
        out.append((head, v, ix))
    return out, d[o:]
def join(d, out, rest):
    b = [b'KRS1', d[4:12], b'\0\0\0\0']; o = 16
    for head, v, ix in out:
        p = head[:28] + struct.pack('<II', len(v), len(ix)) + v.tobytes() + ix.astype('<u4' if head[3] else '<u2').tobytes(); p += b'\0' * (-(o + len(p)) % 4); o += len(p); b.append(p)
    return b''.join(b) + rest
def loose(head, v, ix):
    "the separate bits of a drawing: each one's number for every triangle, and every corner's place in meters"
    p = v[:, :8].copy().view('<i2')[:, :3] / 32767 * np.array(struct.unpack_from('<3f', head, 16)); _, at = np.unique(np.round(p, 3), axis=0, return_inverse=True); at = at.ravel()
    t = at[ix.reshape(-1, 3)]; n = at.max() + 1; g = coo_matrix((np.ones(len(t) * 2), (np.r_[t[:, 0], t[:, 1]], np.r_[t[:, 1], t[:, 2]])), (n, n)); return connected_components(g, False)[1][t[:, 0]], p

if __name__ == '__main__':
    f = sys.argv[1]; d = open(f, 'rb').read(); out, rest = unpack(d); assert pack(join(d, out, rest)) == d, 'not read right'
    import pickle; pickle.dump([(h, v, ix) for h, v, ix in out if h[0] == HOLO], open('/tmp/lab/holo.pkl', 'wb')) if '--look' in sys.argv else None
    done = []
    for head, v, ix in out:
        name = WINGED.get(head[1]) if head[0] == HOLO else None
        if name:
            part, p = loose(head, v, ix); t = ix.reshape(-1, 3); keep = np.ones(len(t), bool); table = name == 'tableghost'
            for k in range(part.max() + 1):
                m = part == k; q = p[t[m]].reshape(-1, 3); s = np.ptp(q, axis=0).max(); c = q.mean(0); out_ = np.abs(q[:, 0]).max() if table else np.hypot(q[:, 0], q[:, 2]).max()
                if table: keep[m] = not (c[1] > .05 and (out_ > .47 and c[1] > .1 or m.sum() <= 24 and out_ > .38 and c[1] > .12 and s > .12))
                else: keep[m] = not (m.sum() <= 12 and c[1] > .08 and (s > .2 or m.sum() <= 2 and s > .08 or out_ > .47 or q[:, 1].max() > .62))
            print(name, len(t), 'to', keep.sum()); ix = t[keep].ravel(); used, ix = np.unique(ix, return_inverse=True); v = v[used]; ix = ix.ravel()
        done.append((head, v, ix))
    plain = join(d, done, rest); n = pack(plain); open(f, 'wb').write(n); print('was', len(d) // 1024, 'KB, now', len(n) // 1024)
    if '--look' in sys.argv: pickle.dump([(h, v, ix) for h, v, ix in done if h[0] == HOLO], open('/tmp/lab/holo.pkl', 'wb'))
