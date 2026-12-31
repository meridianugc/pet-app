"""Where you can stand in the lab, and what's in the way of the camera: quarter meter squares for LabFloor.cs.
python3 walk.py <out folder>"""
import sys, struct, numpy as np, lab; from scipy import ndimage; from shapes import pieces
P = lab.build(); C = .25; X0, Y0, NX, NY = -48., -111., 352, 248; S = 4      # looked at in squares of 6 cm
gx, gy = np.meshgrid(X0 + (np.arange(NX * S) + .5) * C / S, Y0 + (np.arange(NY * S) + .5) * C / S); z0 = lab.floor_at(gx, gy); wall, tall = np.zeros(z0.shape, bool), np.zeros(z0.shape, bool)
for (m, g, _), L in P.items():
    if m == 'holo': continue
    for t in (q[0] for q in L):
        t = t[(t[..., 2].max(1) > 3.3) & (t[..., 2].min(1) < 9.2)]; e = np.maximum(np.linalg.norm(t[:, 1] - t[:, 0], axis=1), np.linalg.norm(t[:, 2] - t[:, 0], axis=1)); e = np.maximum(e, np.linalg.norm(t[:, 2] - t[:, 1], axis=1)); n = np.clip(np.ceil(e / .05), 1, 400).astype(int)
        for k in np.unique(n):
            a, b = np.meshgrid(np.linspace(0, 1, k + 1), np.linspace(0, 1, k + 1)); ok = a + b <= 1.0001; a, b = a[ok], b[ok]
            for q in np.array_split(t[n == k], max(1, (n == k).sum() * len(a) // 2000000)):
                p = q[:, None, 0] + a[None, :, None] * (q[:, None, 1] - q[:, None, 0]) + b[None, :, None] * (q[:, None, 2] - q[:, None, 0]); p = p.reshape(-1, 3); i, j = ((p[:, 0] - X0) / C * S).astype(int), ((p[:, 1] - Y0) / C * S).astype(int); on = (i >= 0) & (j >= 0) & (i < NX * S) & (j < NY * S); p, i, j = p[on], i[on], j[on]; h = p[:, 2] - z0[j, i]; w = (h > .42) & (h < 1.85); wall[j[w], i[w]] = True
                if m != 'glass': w = (h > 1.2) & (h < 2.3); tall[j[w], i[w]] = True
r = 4; disk = np.hypot(*np.mgrid[-r:r + 1, -r:r + 1]) <= r + .3; shut = ndimage.binary_dilation(wall | ~np.isfinite(z0), disk); block = lambda a: a.reshape(NY, S, NX, S)
open_ = ~(block(shut).mean((1, 3)) > .5); eye = block(ndimage.binary_dilation(tall, np.ones((5, 5)))).any((1, 3)) | ~block(np.isfinite(z0)).all((1, 3)); f = open_.astype('u1') | eye.astype('u1') << 1; open(sys.argv[1] + '/walk.bytes', 'wb').write(struct.pack('<iifff', NX, NY, X0, Y0, C) + f.tobytes())
from PIL import Image; Image.fromarray(np.stack([open_ * 200, eye * 160, np.isfinite(z0[::S, ::S]) * 90], 2).astype('u1')[::-1]).resize((NX * 3, NY * 3), 0).save('/tmp/walk.png'); lab_, k = ndimage.label(open_); print('rooms', k, np.bincount(lab_.ravel())[:8])
