"""Karsa's landmarks, each its own piece (0..12), lit where it stands: python3 bake.py <out> <tiles> marks

You can walk into the ground floor of the big ones; solids.txt says what stops you."""
import math, random
import numpy as np
from shapely.geometry import Polygon, box as sbox, Point
import geo, city, ground
from geo import cbox, tube, rgb, noise2, grid, sheet, heap, drum, blob
from houses import look

MX, OUT = 0.0, 255
FRONT = lambda name, axis, c: {'plaster': 9, 'brick': 7, 'concrete': 6}.get(name, 6)
B = ground.B; AT = {n: g.bounds for n, g, h, k in city.PLACES_BY} if hasattr(city, 'PLACES_BY') else {n: q for n, q, h, k in city.PLACES}
stops = []; dk = rgb('#2B2622')

def bx(x, y, z, w, h, d, mat, col, yaw=0, tilt=(0, 0), **k): cbox(B(x, z, y), (w, d, h), mat, col, (tilt[0], tilt[1], yaw), **k)
def stop(x0, x1, z0, z1): stops.append((x0, x1, z0, z1))

def wall(x0, z0, x1, z1, h, mat, col, gaps=(), th=.36, base=0, edge='brick', ecol='#8C5A42', bites=(), hard=True):
    "x0,z0 -> x1,z1, its face to the left of that way. gaps: (along, width, bottom, top); one that starts at 0 lets you through"
    a, b = B(x0, z0, base), B(x1, z1, base); L = float(np.linalg.norm(b - a)); U = (b - a) / L; up = np.array([0, 0, 1.]); N = np.cross(U, up); p = sbox(0, 0, L, h)
    for m, w, lo, hi in gaps: p = p.difference(sbox(m - w / 2, lo - (.1 if lo <= 0 else 0), m + w / 2, hi))
    for q in bites: p = p.difference(q)
    sheet(p.buffer(0), a, U, up, mat, col, th, edge, rgb(ecol))
    if not hard: return
    s = 0; al = z0 == z1; t0, t1 = (x0, x1) if al else (z0, z1); f = 1 if t1 > t0 else -1
    for lo, hi in sorted((m - w / 2, m + w / 2) for m, w, l, _ in gaps if l <= 0) + [(L, L)]:
        if lo - s > .02:
            u, v = sorted((t0 + f * s, t0 + f * lo)); n = -N if False else N          # its thickness goes behind the face
            if al: d = n[1]; z = z0; stop(u, v, *sorted((z, z + d * th)))
            else: d = n[0]; x = x0; stop(*sorted((x, x + d * th)), u, v)
        s = hi

def hall(x0, z0, x1, z1, floors, fh, col, doors='SN', bay=3.6, win=(1.5, 1.5, .95), seed=1, trim='#A39A88', bites=0, slab=True, cornice=True, posts=True):
    "a big plain building: rows of windows, floors inside, pillars and doors on the ground floor"
    r = random.Random(seed); H = floors * fh + .9; c = rgb(col); tr = rgb(trim); sides = {'S': (x1, z0, x0, z0), 'N': (x0, z1, x1, z1), 'E': (x1, z1, x1, z0), 'W': (x0, z0, x0, z1)}
    for k, (a, b, d, e) in sides.items():
        L = abs(d - a) + abs(e - b); n = max(1, int(L / bay)); w = L / n; gaps = []; door = n // 2 if k in doors else -1; holes = []
        for i in range(n):
            for f in range(floors):
                m = (i + .5) * w
                if f == 0 and i == door: gaps.append((m, 2.4, 0, 2.6))
                else: gaps.append((m, win[0], f * fh + win[2], f * fh + win[2] + win[1]))
        for _ in range(bites): holes.append(blob(r, r.uniform(2, L - 2), r.uniform(fh * .8, H - 2), r.uniform(.8, 1.9)))
        wall(a, b, d, e, H, 'plaster', c, gaps, bites=holes)
        ax, az = (d - a) / L, (e - b) / L; ox, oz = -az, ax          # out of the wall
        ox, oz = {'S': (0, -1), 'N': (0, 1), 'E': (1, 0), 'W': (-1, 0)}[k]; yaw = 0 if k in 'SN' else math.pi / 2
        for m, q, lo, hi in gaps:
            x, z = a + ax * m, b + az * m
            if any(h.intersects(sbox(m - q / 2, lo, m + q / 2, hi)) for h in holes): continue
            if lo > 0:
                bx(x + ox * .06, lo - .05, z + oz * .06, q + .2, .1, .2, 'concrete', tr, yaw, ch=.015, small=True)
                for s in (-q / 2 + .03, 0, q / 2 - .03): bx(x + ax * s - ox * .14, (lo + hi) / 2, z + az * s - oz * .14, .055, hi - lo, .06, 'wood', dk, yaw, ch=.0, small=True)
                if r.random() < .30: bx(x - ox * .2, (lo + hi) / 2 + r.uniform(0, .5), z - oz * .2, q, (hi - lo) * r.uniform(.4, 1), .04, 'wood', rgb(r.choice(('#6A5138', '#5B5648'))), yaw, ch=0, small=True)
        for f in range(1, floors + (1 if cornice else 0)): bx((a + d) / 2 + ox * .05, f * fh, (b + e) / 2 + oz * .05, L + .1, .2, .14, 'concrete', tr, yaw, ch=.02)
        bx((a + d) / 2 + ox * .04 - ox * .15, H + .04, (b + e) / 2 + oz * .04 - oz * .15, L + .16, .12, .5, 'concrete', tr, yaw, ch=.02)
    if slab:
        for f in range(1, floors + 1): geo.mapped = f in (1, floors); bx((x0 + x1) / 2, f * fh - .12, (z0 + z1) / 2, x1 - x0 - .7, .24, z1 - z0 - .7, 'concrete', rgb('#8E8674'), ch=0)
        geo.mapped = True; X, Z = np.meshgrid(np.linspace(x0 + .3, x1 - .3, 10), np.linspace(z0 + .3, z1 - .3, 10), indexing='ij'); k = noise2(X * .5, Z * .5, seed, 3)[..., None]; grid(np.stack([-X, 24 - Z, 0 * X + .05], 2), 'concrete', np.array(rgb('#9A8A6C')) * (.75 + .45 * k)); geo.mapped = False
    if posts:
        for x in np.arange(x0 + 5, x1 - 3, 6):
            for z in np.arange(z0 + 5, z1 - 3, 6): bx(x, fh / 2, z, .45, fh, .45, 'concrete', rgb('#9A917E'), ch=.03); stop(x - .25, x + .25, z - .25, z + .25)
    # what is up on the roof
    for _ in range(int((x1 - x0) * (z1 - z0) / 90) + 1): x, z = r.uniform(x0 + 2, x1 - 2), r.uniform(z0 + 2, z1 - 2); bx(x, floors * fh + .55, z, r.uniform(1, 2), 1.1, r.uniform(1, 1.8), 'metal', rgb(r.choice(('#A8A394', '#8C8674'))), ch=.04)
    return H

FONT = dict(H='101101111101101', O='111101101101111', T='111010010010010', E='111100110100111', L='100100100100111', V='101101101101010', A='010101111101101', R='110101110101101', S='011100010001110', C='011100100100011', I='111010010010111', N='110101101101101', M='101111111101101', Z='111001010100111', K='101101110101101')
def sign(t, x, y, z, way, s=.32, col='#D8CDB0'):
    ax, az, ox, oz = {'S': (1, 0, 0, -1), 'N': (-1, 0, 0, 1), 'E': (0, 1, 1, 0), 'W': (0, -1, -1, 0)}[way]; w = len(t) * 4 * s; yaw = 0 if way in 'SN' else math.pi / 2
    bx(x + ox * .12, y, z + oz * .12, w + .5, s * 6.4, .14, 'metal', rgb('#4A3A30'), yaw, ch=.02)
    for i, c in enumerate(t):
        for q, on in enumerate(FONT.get(c, '0' * 15)):
            if on == '1': u = -w / 2 + (i * 4 + q % 3 + .9) * s; bx(x + ax * u + ox * .22, y + (2 - q // 3) * s, z + az * u + oz * .22, s * .96, s * .96, .08, 'metal', rgb(col), yaw, ch=0)

def tower():
    x, z = 180, 176; c = rgb('#B79F7C'); tr = rgb('#A39A88')
    for q, (w, h) in enumerate(((9.6, .2), (8.6, .4), (7.6, .6))): bx(x, h / 2, z, w, h, w, 'concrete', tr, ch=.03)
    geo.mapped = True; bx(x, 9.5, z, 5.2, 19, 5.2, 'plaster', c, ch=0); bx(x, 21.3, z, 3.9, 3.8, 3.9, 'plaster', c, ch=0); geo.mapped = False; stop(x - 3.8, x + 3.8, z - 3.8, z + 3.8)
    for y in (5.5, 14.2, 19.2): bx(x, y, z, 6, .55, 6, 'concrete', tr, ch=.08)
    for ox, oz, yaw in ((0, -1, 0), (0, 1, 0), (1, 0, math.pi / 2), (-1, 0, math.pi / 2)):
        for e in (-1, 0, 1): bx(x + ox * 1.98 + (e * 1.15 if oz else 0), 21.4, z + oz * 1.98 + (e * 1.15 if ox else 0), .75, 2.6, .1, 'wood', rgb('#16130F'), yaw, ch=0)
        for y in (3, 8.4, 11.6): bx(x + ox * 2.62, y, z + oz * 2.62, .8, 1.7, .08, 'wood', rgb('#16130F'), yaw, ch=0); bx(x + ox * 2.68, y - .95, z + oz * 2.68, 1.2, .14, .24, 'concrete', tr, yaw, ch=.02)
        a = np.linspace(0, 2 * math.pi, 33); P = [B(x + ox * 2.68 + (math.cos(q) * 1.35 if oz else 0), z + oz * 2.68 + (math.cos(q) * 1.35 if ox else 0), 16.9 + math.sin(q) * 1.35) for q in a]; m = B(x + ox * 2.68, z + oz * 2.68, 16.9); O = np.array([-ox, -oz, 0.])
        geo.put('concrete', [[m, P[i], P[i + 1]] if np.dot(np.cross(P[i] - m, P[i + 1] - m), O) > 0 else [m, P[i + 1], P[i]] for i in range(32)], rgb('#CFC6AE'))
        for q in range(12): t = q * math.pi / 6; u = math.sin(t) * 1.14; bx(x + ox * 2.7 + (u if oz else 0), 16.9 + math.cos(t) * 1.14, z + oz * 2.7 + (u if ox else 0), .09, .09 if q % 3 else .22, .06, 'metal', dk, yaw, ch=0)
        bx(x + ox * 2.74, 17.3, z + oz * 2.74, .09, .95, .04, 'metal', dk, yaw, ch=0); bx(x + ox * 2.74 + (.3 if oz else 0), 16.9, z + oz * 2.74 + (.3 if ox else 0), .7, .09, .04, 'metal', dk, yaw, ch=0)
    top = B(x, z, 27.2); q = [B(x + a * 2.4, z + b * 2.4, 23.2) for a, b in ((-1, 1), (1, 1), (1, -1), (-1, -1))]; geo.put('brick', [[q[i], q[(i + 1) % 4], top] for i in range(4)], rgb('#7A4A38'), np.array([[np.array([-(a + c) / 2, -(b + d) / 2, .6]) / math.hypot(1, .6)] * 3 for (a, b), (c, d) in (((-1, 1), (1, 1)), ((1, 1), (1, -1)), ((1, -1), (-1, -1)), ((-1, -1), (-1, 1)))]))
    r = random.Random(4)
    for x_, z_ in ((160, 158), (200, 158), (160, 190), (200, 190)): bx(x_, .3, z_, 4, .6, 1.1, 'concrete', tr, ch=.04); stop(x_ - 2, x_ + 2, z_ - .6, z_ + .6); tube(np.array([B(x_, z_ + 1.6, 0), B(x_ + .1, z_ + 1.6, 2.2), B(x_ + .5, z_ + 1.7, 3.8)]), [.16, .12, .06], 'wood', rgb('#4A3A2A'), 7); [tube(np.array([B(x_ + .1, z_ + 1.6, 2 + q * .3), B(x_ + math.cos(q * 2.1) * 1.3, z_ + 1.6 + math.sin(q * 2.1) * 1.3, 3.4 + q * .3)]), [.06, .02], 'wood', rgb('#4A3A2A'), 5) for q in range(5)]

def hotel():
    x0, z0, x1, z1 = AT['Hotel Varos']; H = hall(x0, z0, x1, z1, 10, 3.3, '#C2B394', 'SE', 3.6, (1.9, 1.9, .55), 11, bites=3); r = random.Random(5)
    for k in 'SN':
        n = int((x1 - x0) / 3.6); w = (x1 - x0) / n; s = -1 if k == 'S' else 1; z = z0 if s < 0 else z1
        for i in range(n):
            for f in range(1, 10):
                if r.random() < .2: continue
                x = x0 + (i + .5) * w; y = f * 3.3; bx(x, y + .02, z + s * .6, 2.9, .15, 1.2, 'concrete', rgb('#A39A88'), ch=.02); bx(x, y + .55, z + s * 1.17, 2.9, .9, .07, 'concrete', rgb('#B9AE96', r.uniform(.85, 1)), ch=.015, tilt=(0, 0) if r.random() < .9 else (.2, 0))
                for e in (-1.42, 1.42): bx(x + e, y + .55, z + s * .6, .06, .9, 1.1, 'concrete', rgb('#B9AE96'), ch=0, small=True)
    sign('HOTEL VAROS', (x0 + x1) / 2, H + 1.6, z0 + .6, 'S', .42, '#C8452F'); sign('HOTEL VAROS', x1 - .6, H + 1.6, (z0 + z1) / 2, 'E', .36, '#C8452F'); bx((x0 + x1) / 2 + 1.8, 3.1, z0 - 1.6, 6, .22, 3.2, 'concrete', rgb('#A39A88'), ch=.03)
    for e in (-1, 4.6): bx((x0 + x1) / 2 + e, 1.5, z0 - 2.9, .3, 3, .3, 'concrete', rgb('#A39A88'), ch=.02); stop((x0 + x1) / 2 + e - .2, (x0 + x1) / 2 + e + .2, z0 - 3.1, z0 - 2.7)

def market():
    x0, z0, x1, z1 = AT['Covered market']; r = random.Random(8); col = rgb('#A98363'); H = 4.6
    arch = [(5 + i * 10, 5.4, 0, 3.6) for i in range(6)]; ends = [(6.5, 4.4, 0, 3.6), (19.5, 4.4, 0, 3.6)]
    wall(x1, z0, x0, z0, H, 'plaster', col, arch); wall(x0, z1, x1, z1, H, 'plaster', col, arch); wall(x1, z1, x1, z0, H, 'plaster', col, ends); wall(x0, z0, x0, z1, H, 'plaster', col, ends)
    for x in np.arange(x0 + 10, x1 - 2, 10):
        for z in (z0 + 8.6, z1 - 8.6): bx(x, H / 2, z, .5, H, .5, 'concrete', rgb('#9A917E'), ch=.04); stop(x - .3, x + .3, z - .3, z + .3)
    for i in range(12):          # curved tin roof, sheets missing
        for j in range(8):
            if r.random() < .2: continue
            u = np.linspace(j / 8, (j + 1) / 8, 5); v = np.linspace(0, 1, 9); U, V = np.meshgrid(u, v, indexing='ij'); X = x0 + (i + V) * 5; Z = z0 - .5 + U * (z1 - z0 + 1); Y = H + .2 + np.sin(U * math.pi) * 3.6 + .03 * (np.arange(9) % 2)[None] - r.choice((0, 0, 0, .5)) * U; grid(np.stack([-X, 24 - Z, Y], 2), 'metal', rgb(r.choice(('#8C8674', '#7A6A56', '#7E7F78', '#8A5E44'))), both=True)
    for x in np.arange(x0, x1 + 1, 10): a = np.linspace(0, 1, 13); tube(np.array([B(x + (.2 if x == x0 else -.2 if x == x1 else 0), z0 + q * (z1 - z0), H + .1 + math.sin(q * math.pi) * 3.6) for q in a]), .09, 'metal', rgb('#4A4038'), 5, small=False)
    for x in np.arange(x0 + 5, x1 - 3, 5):
        for z in (z0 + 5, (z0 + z1) / 2, z1 - 5):
            if r.random() < .25: continue
            bx(x, .85, z, 2.6, .08, 1.2, 'wood', rgb('#6A5138'), r.gauss(0, .05), ch=.01); stop(x - 1.2, x + 1.2, z - .5, z + .5)
            for e in (-1.2, 1.2):
                for f in (-.5, .5): bx(x + e, 1.1, z + f, .07, 2.2, .07, 'wood', rgb('#5A4630'), ch=0, small=True)
            cl = rgb(r.choice(geo.CLOTH)); U, V = np.meshgrid(np.linspace(-1, 1, 9), np.linspace(-1, 1, 5), indexing='ij'); grid(np.stack([-(x + U * 1.4), 24 - (z + V * .9), 2.25 + .1 * U * U - .18 * V * V + .03 * np.sin(U * 9)], 2), 'cloth', cl, both=True)
            for q in range(5): e = r.uniform(.18, .4); bx(x + r.uniform(-1, 1), .89 + e / 2, z + r.uniform(-.4, .4), e, e, e, r.choice(('wood', 'cloth')), rgb(r.choice(('#8A7A52', '#7A5A3A', '#A08A5C', '#7A2F28'))), r.random(), ch=.02, small=True)
    sign('KARSA', (x0 + x1) / 2, H + .9, z0, 'S', .34)

def hospital():
    x0, z0, x1, z1 = AT['Hospital']; H = hall(x0, z0, x1, z1, 4, 3.5, '#C9C2AE', 'SW', 3.4, (1.9, 1.6, .9), 21, bites=2); bx((x0 + x1) / 2, 3.3, z0 - 2.2, 8, .25, 4.4, 'concrete', rgb('#A39A88'), ch=.03)
    for e in (-3.6, 3.6): bx((x0 + x1) / 2 + e, 1.6, z0 - 4, .35, 3.2, .35, 'concrete', rgb('#A39A88'), ch=.03); stop((x0 + x1) / 2 + e - .2, (x0 + x1) / 2 + e + .2, z0 - 4.2, z0 - 3.8)
    sign('H', (x0 + x1) / 2, H - 2.4, z0, 'S', .5, '#4F8A5B')

def embassy():
    x0, z0, x1, z1 = AT['Embassy']; r = random.Random(2)
    def twall(a, b, c, d, gap):
        L = math.hypot(c - a, d - b); n = int(L / 1.52); ux, uz = (c - a) / L, (d - b) / L; s = 0
        for i in range(n):
            t = (i + .5) * L / n
            if gap and abs(t - gap) < 3.2:
                if s < t: stop(*sorted((a + ux * s - (.3 if not ux else 0), a + ux * (t - .76) + (.3 if not ux else 0))), *sorted((b + uz * s - (.3 if not uz else 0), b + uz * (t - .76) + (.3 if not uz else 0)))) if abs(t - gap) > 2 and t < gap else None
                s = t + .76; continue
            x, z = a + ux * t, b + uz * t; yaw = 0 if ux else math.pi / 2; bx(x, 1.9, z, 1.46, 3.8, .26, 'concrete', rgb('#A59C8A', r.uniform(.9, 1.05)), yaw, (0, r.gauss(0, .008)), ch=.05); bx(x, .22, z, 1.46, .44, 1.1, 'concrete', rgb('#A59C8A'), yaw, ch=.08)
        stop(*sorted((a + ux * s - (.3 if not ux else 0), c + (.3 if not ux else 0))), *sorted((b + uz * s - (.3 if not uz else 0), d + (.3 if not uz else 0))))
    twall(x0, z0, x1, z0, 0); twall(x0, z1, x1, z1, 0); twall(x1, z0, x1, z1, 0); twall(x0, z0, x0, z1, 13)
    hall(x0 + 16, z0 + 6, x1 - 12, z1 - 6, 3, 3.6, '#CFC8B4', 'WS', 3.4, (1.5, 1.9, .8), 31); tube(np.array([B(x0 + 9, z0 + 13, 0), B(x0 + 9, z0 + 13, 12)]), [.09, .05], 'metal', rgb('#8A8A84'), 8, small=False); stop(x0 + 8.8, x0 + 9.2, z0 + 12.8, z0 + 13.2)
    for x, z in ((x0 + 3, z0 + 3), (x0 + 3, z1 - 3), (x1 - 3, z1 - 3), (x1 - 3, z0 + 3)):          # guard towers
        for a in (-1.2, 1.2):
            for b in (-1.2, 1.2): bx(x + a, 2.6, z + b, .16, 5.2, .16, 'wood', rgb('#5A4630'), ch=.01)
        bx(x, 5.2, z, 3, .16, 3, 'wood', rgb('#6A5138'), ch=.01); [bx(x + a * 1.4, 5.8, z + b * 1.4, 2.9 if b else .1, 1.1, .1 if b else 2.9, 'wood', rgb('#6A5138'), ch=0) for a, b in ((0, 1), (0, -1), (1, 0), (-1, 0))]; bx(x, 7.7, z, 3.4, .1, 3.4, 'metal', rgb('#7A6A56'), tilt=(.05, 0), ch=0); [bx(x + a, 6.8, z + b, .1, 1.8, .1, 'wood', rgb('#5A4630'), ch=0) for a in (-1.3, 1.3) for b in (-1.3, 1.3)]; stop(x - 1.35, x + 1.35, z - 1.35, z + 1.35)

def school():
    x0, z0, x1, z1 = AT['School']; hall(x0, z0, x1, z1, 2, 3.6, '#C6A47A', 'SEN', 3.8, (2.3, 1.7, .9), 41, bites=3)

def cinema():
    x0, z0, x1, z1 = AT['Cinema']; H = hall(x0, z0, x1, z1, 4, 3.6, '#A98363', 'EN', 5, (1.1, 1.8, .9), 51, bites=2, slab=True); sign('CINEMA', x1, 6.6, (z0 + z1) / 2, 'E', .42, '#D9A23C'); bx(x1 + 1.6, 4.1, (z0 + z1) / 2, 3.2, .6, 12, 'metal', rgb('#7A2F28'), ch=.05)

def power():
    x0, z0, x1, z1 = AT['Power station']; H = hall(x0, z0, x1, z1 - 10, 2, 5, '#A7A08E', 'SW', 4.2, (2.2, 3, 1.2), 61, bites=2, slab=False)
    geo.mapped = True; bx((x0 + x1) / 2, H - .3, (z0 + z1 - 10) / 2, x1 - x0 - .7, .24, z1 - z0 - 10.7, 'metal', rgb('#7E7F78'), ch=0); geo.mapped = False
    for x in (x0 + 5, x0 + 14): q = np.linspace(0, 1, 9); tube(np.array([B(x, z1 - 5, 26 * t) for t in q]), [2.0 - .7 * t for t in q], 'brick', rgb('#8C5A42'), 20, small=False); [tube(np.array([B(x, z1 - 5, h), B(x, z1 - 5, h + .5)]), 2.12 - .7 * h / 26, 'concrete', rgb('#A39A88'), 20, small=False, caps=True) for h in (2, 25.6)]; stop(x - 1.8, x + 1.8, z1 - 6.8, z1 - 3.2)

def water():
    x0, z0, x1, z1 = AT['Water tower']; x, z = (x0 + x1) / 2, (z0 + z1) / 2; m = rgb('#7A5A44')
    for a in (-1, 1):
        for b in (-1, 1): tube(np.array([B(x + a * 4.4, z + b * 4.4, 0), B(x + a * 2.9, z + b * 2.9, 18)]), .2, 'metal', m, 8, small=False); bx(x + a * 4.4, .3, z + b * 4.4, 1.1, .6, 1.1, 'concrete', rgb('#A39A88'), ch=.04); stop(x + a * 4.4 - .6, x + a * 4.4 + .6, z + b * 4.4 - .6, z + b * 4.4 + .6)
    for f in range(4):
        h0, h1 = f * 4.5, f * 4.5 + 4.5; w0, w1 = 4.4 - 1.5 * h0 / 18, 4.4 - 1.5 * h1 / 18
        for (a, b), (c, d) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))): tube(np.array([B(x + a * w0, z + b * w0, h0), B(x + c * w1, z + d * w1, h1)]), .05, 'metal', m, 5, small=False); tube(np.array([B(x + a * w1, z + b * w1, h1), B(x + c * w1, z + d * w1, h1)]), .09, 'metal', m, 6, small=False)
    q = [(18, .5), (18.6, 3.2), (19.4, 4.2), (24.4, 4.2), (24.6, 4.35), (26, .3)]; tube(np.array([B(x, z, h) for h, _ in q]), [w for _, w in q], 'metal', rgb('#8C7A66'), 24, small=False); tube(np.array([B(x, z, 0), B(x, z, 18.2)]), .35, 'metal', m, 10, small=False); stop(x - .4, x + .4, z - .4, z + .4)
    a = np.linspace(0, 2 * math.pi, 25); tube(np.array([B(x + math.cos(t) * 4.9, z + math.sin(t) * 4.9, 20.2) for t in a]), .04, 'metal', m, 5, small=False); [bx(x + math.cos(t) * 4.55, 19.2, z + math.sin(t) * 4.55, 1.35, .07, .8, 'metal', m, t + math.pi / 2, ch=0) for t in a[:-1]]
    for h in np.arange(.3, 19.2, .32): bx(x + 4.45 - 1.55 * h / 18 + .25, h, z - 4.0 + 1.4 * h / 18, .05, .04, .5, 'metal', dk, ch=0, small=True)

def mast():
    x0, z0, x1, z1 = AT['Radio mast']; x, z = (x0 + x1) / 2, (z0 + z1) / 2; m = rgb('#8A3A2E'); wt = rgb('#C8C3B2')
    for f in range(19):
        h0, h1 = f * 2, f * 2 + 2; w0, w1 = 1.3 - 1.0 * h0 / 38, 1.3 - 1.0 * h1 / 38; c = m if f // 3 % 2 else wt
        for (a, b), (e, d) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))): tube(np.array([B(x + a * w0, z + b * w0, h0), B(x + a * w1, z + b * w1, h1)]), .07, 'metal', c, 5, small=False); tube(np.array([B(x + a * w0, z + b * w0, h0), B(x + e * w1, z + d * w1, h1)]), .035, 'metal', c, 4, small=False)
    for a, b in ((-1, -1), (1, -1), (0, 1.3)): tube(np.array([B(x, z, 30), B(x + a * 6.4, z + b * 6.4, 0)]), .025, 'metal', dk, 4, small=False)
    stop(x - 1.4, x + 1.4, z - 1.4, z + 1.4); hall(x0 + .5, z0 + .5, x0 + 4.8, z0 + 4.6, 1, 2.9, '#B79F7C', 'N', 4.2, (1, 1, 1.1), 71, posts=False)
    for h, w in ((33, .7), (26, .9)): tube(np.array([B(x + 1, z, h), B(x + 1.35, z, h)]), [w, w * .9], 'metal', wt, 14, small=False, caps=True)

def fort():
    x0, z0, x1, z1 = AT['Old fort']; c = rgb('#B08F64'); H = 8; w = dict(th=1.5, edge='plaster', ecol='#9A7A56')
    wall(x1, z0, x0, z0, H, 'plaster', c, [(12, 3.6, 0, 4)], **w); wall(x0, z1, x1, z1, H, 'plaster', c, [(5, 2, 0, 2.6)], bites=[blob(random.Random(3), 17, 7.6, 3.2)], **w); wall(x1, z1, x1, z0, H, 'plaster', c, [], **w); wall(x0, z0, x0, z1, H, 'plaster', c, [], **w)
    for a, b, e, d in ((x0, z0, x1, z0), (x0, z1, x1, z1), (x0, z0, x0, z1), (x1, z0, x1, z1)):
        L = abs(e - a) + abs(d - b)
        for t in np.arange(3.4, L - 3, 1.8):
            x, z = a + (e - a) * t / L, b + (d - b) * t / L
            if not (z == z1 and x0 + 13 < x < x0 + 22): bx(x + (.35 if a == e == x0 else -.35 if a == e else 0), H + .45, z + (.35 if b == d == z0 else -.35 if b == d else 0), 1.0 if b == d else .6, .9, .6 if b == d else 1.0, 'plaster', c, ch=.04)
    for x in (x0, x1):
        for z in (z0, z1): h = [0, .4, 8.6, 9, 10.2]; tube(np.array([B(x, z, q) for q in h]), [3.2, 3.1, 2.7, 3.0, 3.0], 'plaster', c, 22, small=False); tube(np.array([B(x, z, 9.2), B(x, z, 9.3)]), 2.8, 'concrete', rgb('#9A8A6C'), 22, small=False, caps=True); stop(x - 2.9, x + 2.9, z - 2.9, z + 2.9)
    hall(x0 + 13, z0 + 14, x1 - 1.6, z1 - 1.6, 1, 3.4, '#B99A6E', 'S', 3.2, (1, 1.2, 1.1), 81, posts=False)

def field():
    x0, z0, x1, z1 = AT['Football field']; w = rgb('#D8D2C2'); mx = (x0 + x1) / 2
    for z, s in ((z0 + 2, -1), (z1 - 2, 1)):
        for e in (-2.6, 2.6): tube(np.array([B(mx + e, z, 0), B(mx + e, z, 2.3)]), .06, 'metal', w, 7, small=False); stop(mx + e - .1, mx + e + .1, z - .1, z + .1)
        tube(np.array([B(mx - 2.6, z, 2.3), B(mx + 2.6, z, 2.3)]), .06, 'metal', w, 7, small=False)
    for a in (x0 + 1, x1 - 1): bx(a, .012, (z0 + z1) / 2, .1, .02, z1 - z0 - 4, 'concrete', w, ch=0)
    for b in (z0 + 2, (z0 + z1) / 2, z1 - 2): bx(mx, .012, b, x1 - x0 - 2, .02, .1, 'concrete', w, ch=0)
    for i in range(3): bx(x1 + .2 + i * .7, .25 + i * .22, (z0 + z1) / 2, .7, .5 + i * .44, 16, 'concrete', rgb('#A39A88'), ch=.03)
    stop(x1 - .2, x1 + 2, (z0 + z1) / 2 - 8, (z0 + z1) / 2 + 8)

def buses():
    x0, z0, x1, z1 = AT['Bus yard']; r = random.Random(6)
    for i, (x, z, a, col) in enumerate(((x0 + 5, z0 + 8, .05, '#8A5A3A'), (x0 + 10, z0 + 9, -.04, '#6A6458'), (x0 + 16, z0 + 7.4, .16, '#5E6B66'), (x0 + 10, z1 - 5, 1.5, '#7A4030'))):
        ca, sa = math.cos(a), math.sin(a); P = lambda u, y, v: (x + u * ca - v * sa, y, z + u * sa + v * ca); L = 10.6; W = 2.45; c = rgb(col)
        def part(u, y, v, w, h, d, m='metal', k=c, **q): X, Y, Z = P(u, y, v); bx(X, Y, Z, w, h, d, m, k, a, **q)
        part(0, 1.0, 0, W, 1.15, L, ch=.1); part(0, 3.0, 0, W, .16, L, ch=.06); part(0, .52, 0, W * .8, .3, L * .96, k=rgb('#2A241E'))
        for s in (-1, 1):
            for q in range(9): part(s * (W / 2 - .05), 2.25, -L / 2 + .15 + q * (L - .3) / 8, .08, 1.45, .12, ch=.01)
            for v in (-3.1, 3.3): X, Y, Z = P(s * 1.02, .46, v); d = np.array([-ca, -sa, 0]) * .14; o = B(X, Z, .46); tube(np.array([o - d, o + d]), .46, 'metal', rgb('#33281F'), 16, small=False, caps=True)
        for q in range(8):
            for s in (-.62, .62): part(s, 1.75, -4.2 + q * 1.1, .85, .5, .1, 'metal', rgb('#4A3A2E'), ch=.02, small=True)
        u, v = (L, W) if abs(sa) > .5 else (W, L); stop(x - u / 2, x + u / 2, z - v / 2, z + v / 2)

ALL = [tower, hotel, market, hospital, embassy, school, field, buses, water, fort, mast, cinema, power]

def build():
    geo.parts.clear(); geo.solid.clear()
    for i, f in enumerate(ALL): geo.force = i; geo.mapped = False; f()
    mine = dict(geo.parts); geo.parts.clear(); ground.shade(False); geo.force = OUT; geo.put('dirt', [[(5, 29, -.02), (-365, 29, -.02), (-365, -341, -.02)], [(5, 29, -.02), (-365, -341, -.02), (5, -341, -.02)]], rgb('#93816A')); geo.force = None
    for k, v in mine.items(): geo.parts.setdefault(k, []).extend(v)
    return geo.parts, []

def write(folder): open(folder + '/solids.txt', 'w').write(''.join(' '.join('%.2f' % v for v in q) + '\n' for q in stops))

if __name__ == '__main__':
    P, _ = build(); by = {}
    for (m, b, s), v in P.items(): k = 'shade' if b == OUT else ALL[b].__name__; by[k] = by.get(k, 0) + sum(len(a[0]) for a in v)
    print(by, len(stops))
