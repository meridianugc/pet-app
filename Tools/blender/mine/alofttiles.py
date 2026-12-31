"""Three surfaces for Dray's flying auction house: a scrubbed plank deck with its caulked seams, painted plate with rows of rivets, and
doped cloth over ribs. The game lays them mirrored, so edges needn't meet. python3 alofttiles.py <out folder>"""
import sys, numpy as np
from icetiles import fbm, save, N, r
from scipy import ndimage as nd
y, x = np.mgrid[0:N, 0:N] / N
# planks along z (up the picture): eight to two metres, each its own piece of wood, butted here and there
B = 8; i = np.floor(x * B).astype(int); u = x * B - i; tone = r.uniform(.78, 1.12, B)[i]; cut = r.random(B)[i]; joint = np.abs(y - cut) < .0016; seam = np.minimum(u, 1 - u) < .022; streak = nd.gaussian_filter(r.random((N, N)), (60, .8)); streak = (streak - streak.mean()) / streak.std(); f = fbm(9, 5)
c = np.stack([.52 + 0 * x, .40 + 0 * x, .29 + 0 * x], 2) * (tone * (1 + .055 * streak) * (.86 + .28 * f))[..., None]; c = np.where((seam | joint)[..., None], .06, c); h = np.where(seam | joint, 0, 1.) + .05 * streak
for k in range(B):
    for d in (-.022, .022):
        for e in (.28, .72): q = np.hypot(x - (k + e) / B, y - (cut[0, min(N - 1, int((k + .5) / B * N))] + d)) < .0032; c[q] = (.22, .17, .12)
save('saltfloor', c, h * 5, 1.4)
# plate: panels a metre and a half by one, lapped, with rivets down every lap
c = np.ones((N, N, 3)) * .60; f = fbm(5, 6); s = fbm(16, 5); h = .6 * s; gx, gy = (x * 4) % 1, (y * 6) % 1; lap = np.minimum(np.minimum(gx, 1 - gx) / 4, np.minimum(gy, 1 - gy) / 6); h = h + 3 * np.clip(lap / .003, 0, 1)
for a in np.arange(0, 1, 1 / 48): 
    for b in np.arange(0, 1, 1 / 4): 
        for px, py in ((b + .012, a), (a, round(b * 4) / 6 + .010 + (0 if b < .7 else 1 / 6))): yy, xx = int(py * N) % N, int(px * N) % N; h[max(0, yy - 2):yy + 3, max(0, xx - 2):xx + 3] += 3
c *= (.84 + .3 * f)[..., None]; c = np.where((lap < .0012)[..., None], c * .5, c); run = nd.gaussian_filter(r.random((N, N)), (50, 1.6)); run = (run - run.mean()) / run.std(); c *= (1 - .06 * np.clip(run, 0, 3))[..., None]; save('metal', c, h, .9)
# cloth: a tight weave, drum-taut, with a taped seam
w = np.sin(x * N * np.pi / 3) * np.sin(y * N * np.pi / 3); f = fbm(4, 5); c = np.ones((N, N, 3)) * .62 * (.90 + .18 * f + .035 * w)[..., None]; h = .5 * w + 1.5 * f; t = np.abs(y - .5) < .02; h = np.where(t, h + 2, h); c = np.where(t[..., None], c * .94, c); save('cloth', c, h, .5)
