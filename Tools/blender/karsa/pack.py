"""Makes mesh.bytes smaller to download without losing a bit: every corner is written as its difference from the one
before, with like bytes side by side, which zips to nearly half. WarPack.cs puts it back.
Run after bake.py: python pack.py <mesh.bytes>. With --plain for places that open while you wait (drylake, mine, lab)"""
import struct, sys, zlib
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

def tight(d):
    """Version 3, for the big places that open in the background: colors as how far they are from each other, and all of it zipped."""
    assert d[:4]==b'KRS2'; n=struct.unpack_from('<I',d,4)[0]; o=16; out=[]
    for _ in range(n):
        head=d[o:o+36]; nv,ni=struct.unpack_from('<II',head,28); o+=36
        a=np.frombuffer(d,'u1',nv*20,o).reshape(20,nv).copy(); o+=nv*20
        a[13]-=a[12]; a[14]-=a[12]
        if head[2]: a[18]-=a[17]; a[17]-=a[16]
        out+=[head,a.tobytes(),d[o:o+ni*3]]; o+=ni*3
    body=b''.join(out)+d[o:]; z=zlib.compressobj(9,zlib.DEFLATED,-15,9); return b'KRS3'+d[4:16]+struct.pack('<I',len(body))+z.compress(body)+z.flush()

if __name__ == "__main__":
    f = sys.argv[1]; d = open(f, 'rb').read(); p = d if d[:4] == b'KRS2' else pack(d); p = p if '--plain' in sys.argv else tight(p); open(f, 'wb').write(p); print('zipped', len(zlib.compress(d, 9)) // 1024, 'KB, now', len(zlib.compress(p, 9)) // 1024, 'KB')
