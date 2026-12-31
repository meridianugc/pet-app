"""Karsa's houses, each kind once for every way it can face, lit ahead of time: python3 bake.py <out> <tiles> houses

The sun never moves, so a lit house can stand anywhere as long as it isn't turned. Each gets neighbours, a row across the
street and ground of its own while it is lit; those are thrown away after (piece 255). houses.txt says what stops you."""
import math, random, os, sys
import numpy as np
import geo
from geo import building, cbox, rgb, BAY, FH

KINDS = [(4, 2, False), (4, 3, True), (5, 2, False), (5, 3, True), (5, 4, False), (6, 3, False), (6, 4, True), (7, 5, False)]      # bays, floors, a ground floor you can walk through
WAYS = 'ENWS'; MX = 0.0; GAP = 64.0; DEEP = 8.0; OUT = 255
WALL = ['#B79F7C', '#A7A08E', '#A98363', '#B79F7C', '#A7A08E', '#9E8A72', '#B79F7C', '#A7A08E']; SHUT = ['#4F6B6A', '#6B5A48', '#4F5A6B', '#6B5A48']
FRONT = lambda name, axis, c: {'brick': 9, 'plaster': 13, 'concrete': 7}.get(name, 7)
index = lambda kind, way: kind * 4 + WAYS.index(way)
spot = lambda i: (GAP * (i % 8), -GAP * (i // 8))          # blender's x, y of the middle of the house's front
houses = []

def look(l):
    "the same surfaces as the first street, to the letter"
    here = os.path.dirname(os.path.abspath(__file__)); f = os.path.join(here, 'street-looks.txt')
    return next(q for q in open(f).read().split('\n') if q.split(' ')[0] == l.split(' ')[0])

def turn(p, k):
    "quarter turns to the left"
    p = np.array(p, float); x, y = p[..., 0].copy(), p[..., 1].copy()
    for _ in range(k): x, y = -y, x
    p[..., 0], p[..., 1] = x, y; return p

def build():
    out = {}
    for kind, (n, floors, open_) in enumerate(KINDS):
        for w, way in enumerate(WAYS):
            i = index(kind, way); cx, cy = spot(i); L = n * BAY; geo.parts.clear(); geo.solid.clear(); seed = 5 + kind * 17 + w * 5
            geo.force = i; top = building(1, 0, L / 2, n, floors, WALL[(kind + w) % 8], seed=seed, ruin=(.3, .45, .5, .32, .4, .28, .38, .36)[(kind + w * 3) % 8], shut=SHUT[(kind + w) % 4], open_=open_, holes=2 + (kind + w) % 3)
            hb = max(3.0, float(np.percentile(top, 30))); r = random.Random(seed + 1); dk = rgb('#2B2622')          # the back: windows onto the yard
            geo.mapped = True; cbox((8.2, 0, hb / 2 - .1), (.22, L + .04, hb + .2), 'plaster', rgb(WALL[(kind + w) % 8]), ch=0); geo.mapped = False
            for b in range(n):
                for f in range(floors):
                    z = f * FH + 1.15; y = L / 2 - (b + .5) * BAY + r.uniform(-.25, .25)
                    if z + 1.5 > hb or r.random() < .22: continue
                    cbox((8.32, y, z + .65), (.03, 1.0, 1.3), 'wood', rgb('#17130F'), ch=0); cbox((8.36, y, z - .05), (.2, 1.3, .1), 'concrete', rgb('#A39A88'), ch=.015, small=True)
                    for e in (-.5, 0, .5): cbox((8.34, y + e, z + .65), (.05, .06, 1.34), 'wood', dk, ch=.005, small=True)
                    if r.random() < .4: cbox((8.37, y + .82, z + .65), (.045, .56, 1.3), 'wood', rgb(SHUT[(kind + w) % 4]), ch=.01, small=True)
                    if r.random() < .25: cbox((8.52, y - .95, z + .1), (.36, .82, .56), 'metal', rgb('#A8A394'), ch=.03, small=True)
                if r.random() < .4: y = L / 2 - b * BAY - .2; geo.tube([(8.37, y, .06), (8.37, y, hb * .5), (8.37, y, hb - .2)], .05, 'metal', rgb('#4A4640'), 6)
            solids = [turn(np.array([[a, c], [b, d]]), w) for a, b, c, d in geo.solid]
            # what stands round it while it is lit
            geo.force = OUT; r = random.Random(seed); geo.mapped = False
            for s in (-1, 1): h = r.uniform(5.5, 10.5); cbox((4, s * (L / 2 + 2.2 + 6), h / 2), (8, 12, h), 'plaster', rgb('#B79F7C'), ch=0)
            y = -34
            while y < 34: l = r.uniform(11, 19); h = r.uniform(7, 13); cbox((-12.4 - 4, y + l / 2, h / 2), (8, l, h), 'plaster', rgb(r.choice(WALL)), ch=0); y += l + r.choice((0, 0, 2.5))
            y = -26
            while y < 26: l = r.uniform(11, 17); h = r.uniform(4, 8); cbox((8 + 5.5 + 4, y + l / 2, h / 2), (8, l, h), 'plaster', rgb(r.choice(WALL)), ch=0); y += l + 3
            geo.put('dirt', [[(-30, -30, 0), (30, -30, 0), (30, 30, 0)], [(-30, -30, 0), (30, 30, 0), (-30, 30, 0)]], rgb('#93816A'))
            for key, v in geo.parts.items():
                for T, N, ax, C in v:
                    T = turn(T, w); T[..., 0] += cx; T[..., 1] += cy
                    if w % 2: ax = np.where(ax == 2, 2, 1 - ax)
                    out.setdefault(key, []).append((T, turn(N, w), ax, C))
            houses.append((i, kind, way, n, floors, open_, solids))
    geo.force = None
    return out, []

def write(folder):
    "one line a house: number, way, bays, floors, open, middle of its front (game x, z), then its walls round that point"
    f = lambda v: ('%.2f' % v).rstrip('0').rstrip('.')
    with open(folder + '/houses.txt', 'w') as o:
        for i, kind, way, n, floors, open_, solids in houses:
            x, y = spot(i); rows = []
            for q in solids: a, b = sorted((-q[0][0], -q[1][0])); c, d = sorted((-q[0][1], -q[1][1])); rows += [a, b, c, d]
            o.write(' '.join([str(i), way, str(n), str(floors), str(int(open_)), f(MX - x), f(24 - y)] + [f(v) for v in rows]) + '\n')

if __name__ == '__main__':
    P, _ = build(); by = {}; one = {}
    for (m, b, s), v in P.items():
        if b == OUT: continue
        n = sum(len(a[0]) for a in v); by[s] = by.get(s, 0) + n; one[b] = one.get(b, 0) + n
    print(by, sum(by.values()), sorted(one.values()))
