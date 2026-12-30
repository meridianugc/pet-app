"""Makes mesh.bytes smaller to download without losing a bit: every corner is written as its difference from the one
before, with like bytes side by side, which zips to nearly half. WarPack.cs puts it back.
Run after bake.py: python pack.py <mesh.bytes>"""
import struct, sys
import numpy as np

def zig(d): d = d.astype('<i2'); return ((d << 1) ^ (d >> 15)).astype('<u2')
def split(a):           # 16 bit numbers, one column after another: all the low bytes, then all the high ones
    b = np.ascontiguousarray(a.T).view('u1').reshape(-1, 2); return b[:, 0].tobytes() + b[:, 1].tobytes()
def step(a): return np.diff(a, axis=0, prepend=np.zeros((1, a.shape[1]), a.dtype))

def pack(d):
    assert d[:4] == b'KRS1'; n, squares, _ = struct.unpack_from('<III', d, 4); o = 16; out = [b'KRS2', d[4:12], struct.pack('<I', len(d))]
    for _ in range(n):
        head = d[o:o + 36]; size, wide = head[2], head[3]; nv, ni = struct.unpack_from('<II', head, 28); o += 36; v = np.frombuffer(d, 'u1', nv * 20, o).reshape(nv, 20); o += nv * 20
        ix = np.frombuffer(d, '<u4' if wide else '<u2', ni, o).astype('i8'); o += ni * (4 if wide else 2); o += -o % 4
        out += [head, split(zig(step(v[:, :8].copy().view('<u2').reshape(nv, 4))))]
        if size == 0: out += [step(v[:, 8:16]).T.tobytes(), split(zig(step(v[:, 16:].copy().view('<u2').reshape(nv, 2))))]
        else: out.append(step(v[:, 8:]).T.tobytes())
        top = np.maximum.accumulate(np.r_[-1, ix])[:-1]; c = top + 1 - ix; c = ((c << 1) ^ (c >> 63)).astype('<u4').view('u1').reshape(-1, 4); assert not c[:, 3].any()
        out += [c[:, 0].tobytes(), c[:, 1].tobytes(), c[:, 2].tobytes()]
    return b''.join(out) + d[o:]

if __name__ == "__main__":
    f = sys.argv[1]; d = open(f, 'rb').read(); p = pack(d); open(f, 'wb').write(p); import zlib; print('zipped', len(zlib.compress(d, 9)) // 1024, 'KB, now', len(zlib.compress(p, 9)) // 1024, 'KB')
