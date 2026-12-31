"""How tall each of the climb's walls is, in tens of centimetres (0: all the way up), so people can shoot over sandbags and
crates but not through pillars. Run after bake.py: PYTHONPATH=.:../karsa python tops.py <out>"""
import sys
import numpy as np
import climb, geo as G
climb.rock(); climb.furnish(); own = len(G.solid); s, _ = G.solids(); G.solid.extend(s)
P = np.concatenate([t.reshape(-1, 3) for k, v in climb.parts.items() if k[0] not in ('saltfloor',) for t, *_ in v]); rockp = P[:, 2] > 3.4
tops = np.zeros(len(G.solid), 'u1')
for i, (x0, x1, y0, y1) in enumerate(G.solid[:own]):
    m = (P[:, 0] > x0 - .05) & (P[:, 0] < x1 + .05) & (P[:, 1] > y0 - .05) & (P[:, 1] < y1 + .05); z = np.sort(P[m, 2]); h = 0
    # up from the floor as long as there's something there: what hangs from the roof doesn't count
    for q in z:
        if q > h + .75: break
        h = max(h, q)
    tops[i] = 0 if h > 2.0 or h < .35 else round(h * 10)
open(sys.argv[1] + '/tops.bytes', 'wb').write(tops.tobytes()); print(own, 'of', len(tops), 'low ones', int((tops > 0).sum()), np.bincount(tops))
