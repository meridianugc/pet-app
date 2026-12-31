"""Post Nine: Harrow's base outside Karsa's south gate, lit where it stands: python3 bake.py <out> <tiles> base

In the city's own metres (x 144..216, z -66..0), built from the desert camp's shapes (camp.py). solids.txt says what stops
you, spots.txt where things and people go: the map table, your bunk, the bench, where the truck stands."""
import math, random
import numpy as np
import geo, city, ground, camp
from geo import cbox, tube, rgb, noise2, grid, hesco, barrier, bags, drum, tyre, crate, wire, sheet
from houses import look

camp.MX = MX = 0.0; OUT = 255
FRONT = lambda name, axis, c: {'dirt': 7, 'road': 8, 'concrete': 7, 'wood': 13}.get(name, 8)
g, bx, tent, table = camp.g, camp.bx, camp.tent, camp.table; dk = rgb('#3E3B34'); T = '#A59C8A'
X0, X1, Z0 = 145., 215., -65.
SPOTS = dict(table=(199, -17.2, 0), bunk=(152.6, -50.4, 180), mortar=(160.6, -56.6, 215), fire=(164.6, -30.4, 300), bench=(206.6, -38.2, 90), truck=(186.5, -34, 0), bay=(173, -56, 90), helipad=(200, -54, 0), gate=(180, -6, 0), mess=(168.4, -36, 90), radio=(203.6, -23.4, 90), sami=(195.4, -13.4, 120), door=(152.6, -46.6, 0))

def floor():
    geo.mapped = True; a, b = np.linspace(X0 - 6, X1 + 6, 72), np.linspace(Z0 - 6, .4, 66); X, Z = np.meshgrid(a, b, indexing='ij'); n = noise2(X * .3 + 60, Z * .3 + 300, 21, 4); m = noise2(X * .07 + 10, Z * .07 + 90, 22, 3)
    grid(np.stack([-X, 24 - Z, (n - .5) * .06 - .01], 2), 'dirt', np.array(rgb('#A08A68')) * (.8 + .36 * n[..., None]) * (1 + (m[..., None] - .5) * .2))
    # the way in, worn by trucks: from the gate down to the turning place
    t = np.linspace(.6, -42, 40); u = np.linspace(-1, 1, 9); Q, U = np.meshgrid(t, u, indexing='ij'); w = 4.2 + 2.6 * np.clip((-Q - 26) / 10, 0, 1); k = noise2(U * 3 + 40, Q * .5 + 80, 23, 4); Y = .035 + .03 * (k - .5) - .03 * np.exp(-((np.abs(U) * w - 1.1) / .4) ** 2); Y[:, [0, -1]] = -.06
    grid(np.stack([-(181 + U * w), 24 - Q, Y], 2), 'road', np.array(rgb('#8D806A')) * (.84 + .3 * k[..., None]))
    # duckboards between the tents, and the helicopter's square
    X, Z = np.meshgrid(np.linspace(190, 211, 9), np.linspace(-63, -45, 7), indexing='ij'); n = noise2(X * .3, Z * .3, 4, 3); grid(np.stack([-X, 24 - Z, .05 + 0 * X], 2), 'concrete', np.array(rgb('#9E9684')) * (.85 + .3 * n[..., None])); geo.mapped = False
    q = np.linspace(0, 2 * math.pi, 49); grid(np.stack([np.stack([-200.5 + np.cos(q) * r, 24 + 54 + np.sin(q) * r, 0 * q + .062], 1) for r in (5.4, 5.8)]), 'concrete', rgb('#D8D2C2')); [bx(200.5 + e, .064, -54, .5, .01, 5, 'concrete', rgb('#D8D2C2'), ch=0) for e in (-1.4, 1.4)]; bx(200.5, .064, -54, 2.4, .01, .5, 'concrete', rgb('#D8D2C2'), ch=0)
    for x, z in ((190.6, -62.4), (210.4, -62.4), (190.6, -45.6), (210.4, -45.6)): bx(x, .12, z, .3, .24, .3, 'metal', rgb('#B23A2A'), ch=.03)
    for x0, z0, x1, z1 in ((165.6, -10, 165.6, -44), (165.6, -30, 177, -30), (186, -17, 192.4, -17), (155, -46, 165.6, -46)):
        L = math.hypot(x1 - x0, z1 - z0); n = int(L / .24); r = random.Random(int(x0 + z0))
        for i in range(n): t = i / n; ax = x0 == x1; bx(x0 + (x1 - x0) * t, .05, z0 + (z1 - z0) * t, 1.2 if ax else .2, .04, .2 if ax else 1.2, 'wood', rgb('#7A664A', r.uniform(.8, 1.15)), r.gauss(0, .02), ch=0, small=True)

def edge():
    "baskets of earth all round, wire on top, a tower in two corners"
    k = 0
    for x in np.arange(X0 + 1.2, X1, 2.42):
        k += 1; hesco(-x, 24 - Z0, 2.36, 1.3, 2.3, seed=300 + k)
        if k % 2: hesco(-x, 24 - Z0, 2.36, 1.1, 1.3, seed=500 + k) if False else None
    for z in np.arange(Z0 + 1.9, -2, 2.42):
        for x in (X0, X1): k += 1; hesco(-x, 24 - z, 1.3, 2.36, 2.3, seed=300 + k)
    camp.rect(X0 - .7, X1 + .7, Z0 - .7, Z0 + .7); camp.rect(X0 - .7, X0 + .7, Z0, 0); camp.rect(X1 - .7, X1 + .7, Z0, 0); camp.rect(X0, 176.4, -1.2, 0); camp.rect(183.8, X1, -1.2, 0)
    for a in ((X0, Z0, X1, Z0), (X0, Z0, X0, -2), (X1, Z0, X1, -2)): camp.coil(*a, 2.2)
    r = random.Random(4)
    for x in np.arange(X0 + .8, X1, 1.52):
        if 176.6 < x < 183.6: continue
        bx(x, 1.9, -.7, 1.46, 3.8, .26, 'concrete', rgb(T, r.uniform(.88, 1.05)), ch=.05); bx(x, .22, -.7, 1.46, .44, 1.0, 'concrete', rgb(T), ch=.08)
    camp.tower(149.2, -5.2); camp.tower(210.8, -60.6)
    # the gate: a drop bar standing open, a guard's box of sandbags, blocks you have to weave round
    bx(176.2, .6, -2.2, .4, 1.2, .4, 'metal', rgb('#55524A'), ch=.03); [bx(176.2, 1.3 + i * .62, -2.2, .1, .6, .1, 'metal', rgb('#B23A2A' if i % 2 else '#D8D2C2'), ch=.01) for i in range(9)]; camp.rect(176, 176.4, -2.4, -2)
    bags(-173.6, 24 + 4.4, 0, 2.6, 5, 8); bags(-175, 24 + 3.2, math.pi / 2, 2.2, 5, 9); sheet_roof(173.6, -3.6, 3.2, 2.8, 2.5); barrier(-183.4, 24 + 7.5, .1, 3); barrier(-178.4, 24 + 13, .1, 4)
    for s in (-1, 1): bags(-(180 + s * 4.6), 24 + 1.9, 0, 2.2, 4, 20 + s)

def sheet_roof(x, z, w, d, h):
    "a tin roof on four posts"
    for a in (-1, 1):
        for b in (-1, 1): tube(np.array([g(x + a * w / 2, z + b * d / 2, 0), g(x + a * w / 2, z + b * d / 2, h / 2), g(x + a * w / 2, z + b * d / 2, h + .1 * b)]), .05, 'wood', rgb('#6E5638'), 6, small=False)
    n = int(w / .06); t = np.linspace(-w / 2 - .3, w / 2 + .3, n); q = np.array([-d / 2 - .3, 0, d / 2 + .3]); X, Z = np.meshgrid(t, q, indexing='ij'); Y = h + .13 + Z * .07 + .02 * np.cos(X * 2 * math.pi / .21); k = noise2(X * .8 + x, Z * .8 + 50, 8, 3)[..., None]; grid(np.stack([-(x + X), 24 - (z + Z), Y], 2), 'metal', np.array(rgb('#9A8E78')) * (.8 + .4 * k), both=True)

def headquarters():
    "a plywood hall with the map table in the middle, open to the road"
    x0, x1, z0, z1 = 192.4, 206, -25, -9.6; D = camp.DOOR; W = camp.WIN
    camp.ply(x0, z0, x0, z1, [(-17.2, 2.2, 0, 2.3), W(-22.2), W(-12.2)], 2.9, 3); camp.ply(x1, z0, x1, z1, [W(-21), W(-13.4)], 2.9, 4); camp.ply(x0, z1, x1, z1, [W(196.6), W(202)], 2.9, 5); camp.ply(x0, z0, x1, z0, [D(204.2)], 2.9, 6)
    geo.mapped = True; X, Z = np.meshgrid(np.linspace(x0 - .3, x1 + .3, 15), np.linspace(z0 - .3, z1 + .3, 17), indexing='ij'); n = noise2(X * .6, Z * .6, 14, 3); grid(np.stack([-X, 24 - Z, 0 * X + .055], 2), 'wood', np.array(rgb('#8A7250')) * (.8 + .4 * n[..., None])); geo.mapped = False
    # beams and a tin roof with a strip left open over the table, so there's daylight on it
    for z in np.arange(z0, z1 + .1, 2.2): bx((x0 + x1) / 2, 3.0, z, x1 - x0 + .5, .16, .09, 'wood', rgb('#7A6242'))
    for a, b in ((x0 - .4, 197.2), (200.8, x1 + .4)):
        t = np.linspace(a, b, int((b - a) / .06)); q = np.linspace(z0 - .4, z1 + .4, 5); X, Z = np.meshgrid(t, q, indexing='ij'); Y = 3.12 + .02 * np.cos(X * 2 * math.pi / .21); k = noise2(X * .5, Z * .5, 9, 3)[..., None]; grid(np.stack([-X, 24 - Z, Y], 2), 'metal', np.array(rgb('#8E8572')) * (.8 + .4 * k), both=True)
    grid(np.stack(np.broadcast_arrays(-np.linspace(197, 201, 5)[:, None], 24 - np.linspace(z0 - .3, z1 + .3, 9)[None], 3.35 + .12 * np.cos(np.linspace(-1.5, 1.5, 5))[:, None] - .1 * np.sin(np.linspace(0, 12, 9))[None] ** 2), 2), 'cloth', rgb('#8E8A66'), both=True) if False else None
    # the table itself: a frame round a tray of sand two and a half metres square. The game puts the model on it.
    X, Z = 199., -17.2
    for a in (-1, 1):
        for b in (-1, 1): bx(X + a * 1.24, .42, Z + b * 1.24, .12, .84, .12, 'wood', rgb('#5E4A30'), ch=.01)
        bx(X + a * 1.32, .86, Z, .1, .16, 2.74, 'wood', rgb('#6E5638'), ch=.012); bx(X, .86, Z + a * 1.32, 2.54, .16, .1, 'wood', rgb('#6E5638'), ch=.012); bx(X, .5, Z + a * 1.24, 2.4, .08, .06, 'wood', rgb('#5E4A30'))
    bx(X, .8, Z, 2.56, .06, 2.56, 'wood', rgb('#8A7250')); camp.rect(X - 1.38, X + 1.38, Z - 1.38, Z + 1.38)
    # radios along the back, a map wall, chairs, a fan, a coffee corner
    camp.table(204.9, -22.2, 1.0, 3.4, .74)
    for i, (z, w, h) in enumerate(((-23.4, .5, .34), (-22.8, .42, .5), (-22.1, .6, .3), (-21.2, .46, .42))): bx(205.0, .78 + h / 2, z, .4, h, w, 'metal', rgb(('#4F5A3C', '#3E3F3A', '#5B5F48', '#4A4C44')[i]), ch=.02); bx(204.79, .78 + h * .6, z, .02, h * .4, w * .7, 'metal', rgb('#2B2A26'), ch=0, small=True); [bx(204.78, .78 + h * .22, z + (q - 1) * w * .22, .03, .05, .05, 'metal', rgb('#8E8A80'), ch=.01, small=True) for q in range(3)]
    tube(np.array([g(205.4, -20.6, .8), g(205.4, -20.6, 3), g(205.4, -20.6, 6.5)]), .02, 'metal', dk, 5)
    bx(199.4, 1.6, z0 + .14, 4.2, 1.5, .04, 'wood', rgb('#6E5638'), ch=.006); bx(199.4, 1.6, z0 + .175, 4.0, 1.34, .02, 'cloth', rgb('#B9AE8C'), ch=0); r = random.Random(8)
    for i in range(15): bx(199.4 + r.uniform(-1.8, 1.8), 1.6 + r.uniform(-.55, .55), z0 + .19, r.uniform(.12, .3), r.uniform(.14, .24), .006, 'cloth', rgb(r.choice(('#D8D2C2', '#C7B98E', '#A7B0A0', '#C8A88E'))), 0, ch=0, small=True)
    for x, z in ((196.2, -21.5), (197.6, -21.9), (200.6, -21.7), (202.4, -13.2)): chair(x, z, r.uniform(-.6, .6))
    camp.table(195.2, -10.6, 2.0, .7, .8); bx(194.6, .98, -10.6, .3, .36, .26, 'metal', rgb('#8E8A80'), ch=.03); [tube(np.array([g(195.2 + i * .14, -10.5, .8), g(195.2 + i * .14, -10.5, .85), g(195.2 + i * .14, -10.5, .9)]), .035, 'concrete', rgb('#D8D2C2'), 8, caps=True) for i in range(4)]
    crate(-204.8, 24 + 11, .1); crate(-204.9, 24 + 11.9, .05); crate(-204.8, 24 + 11.4, .2, (.7, .5, .45), .55); camp.rect(204.2, 205.6, -12.4, -10.5)
    for x, z in ((191.2, -21.6), (191.2, -13), (207.2, -17.6)): bags(-x, 24 - z, math.pi / 2, 4.2, 4, int(x + z)) if False else bags(-x, 24 - z, 0, 4.0, 4, int(x - z))

def chair(x, z, yaw=0):
    bx(x, .45, z, .44, .04, .42, 'wood', rgb('#6E5638'), yaw); bx(x - math.sin(yaw) * .2, .75, z - math.cos(yaw) * .2, .44, .34, .03, 'wood', rgb('#6E5638'), yaw)
    for a in (-1, 1):
        for b in (-1, 1): tall = .92 if b < 0 else .44; bx(x + (a * math.cos(yaw) + b * math.sin(yaw)) * .19, tall / 2, z + (b * math.cos(yaw) - a * math.sin(yaw)) * .19, .035, tall, .035, 'metal', dk, yaw, ch=0)      # the back legs go on up and carry the back

def tents():
    tent(153, -15); tent(161, -15); tent(171.4, -36, 12, 7.4, '#8E8A66', cots=False)
    # the mess: three long tables with benches, crates of water
    for z in (-39.6, -36, -32.4):
        camp.table(171.4, z, 3.4, .8); bx(171.4, .8, z, 3.2, .015, .5, 'cloth', rgb('#8E3A2A' if z == -36 else '#6A7A5A'), ch=0)
        for s in (-1, 1): bx(171.4, .45, z + s * .75, 3.2, .05, .28, 'wood', rgb('#7A664A')); [bx(171.4 + e, .22, z + s * .75, .06, .44, .24, 'wood', rgb('#6E5638'), ch=0) for e in (-1.4, 1.4)]
        for e in (-1.1, .2, 1.2): bx(171.4 + e, .815, z + .1, .3, .02, .22, 'metal', rgb('#8E8A80'), .2 * e, ch=0, small=True)
    # your own hut: a plywood box with a bunk, a shelf, a locker, one window
    x0, x1, z0, z1 = 149, 156.2, -54.4, -47.6; camp.ply(x0, z1, x1, z1, [camp.DOOR(152.6)], 2.6, 7); camp.ply(x0, z0, x1, z0, [camp.WIN(152.6)], 2.6, 8); camp.ply(x0, z0, x0, z1, [camp.WIN(-49.4)], 2.6, 9); camp.ply(x1, z0, x1, z1, [camp.WIN(-51)], 2.6, 10)
    geo.mapped = True; X, Z = np.meshgrid(np.linspace(x0 - .2, x1 + .2, 9), np.linspace(z0 - .2, z1 + .2, 9), indexing='ij'); n = noise2(X * .6, Z * .6, 15, 3); grid(np.stack([-X, 24 - Z, 0 * X + .055], 2), 'wood', np.array(rgb('#7E6848')) * (.8 + .4 * n[..., None])); geo.mapped = False
    t = np.linspace(x0 - .3, x1 + .3, 130); X, Z = np.meshgrid(t, np.linspace(z0 - .3, z1 + .3, 4), indexing='ij'); k = noise2(X * .5, Z * .5, 10, 3)[..., None]; grid(np.stack([-X, 24 - Z, 2.8 + .02 * np.cos(X * 2 * math.pi / .21)], 2), 'metal', np.array(rgb('#94896F')) * (.8 + .4 * k), both=True)
    r = random.Random(5); cx, cz = 150.1, -52.2
    bx(cx, .42, cz, 1.0, .1, 2.0, 'cloth', rgb('#A2A282'), ch=.03); bx(cx, .5, cz - .72, .62, .13, .4, 'cloth', rgb('#EFE6CC'), ch=.05); bx(cx, .49, cz + .3, .98, .07, 1.3, 'cloth', rgb('#A8553A'), ch=.02, jit=.012, rnd=r); [bx(cx + a * .46, .3, cz + b * .96, .06, .6, .06, 'metal', dk, ch=0) for a in (-1, 1) for b in (-1, 1)]; camp.rect(cx - .5, cx + .5, cz - 1, cz + 1)
    bx(155.6, .95, -53.4, .7, 1.9, .9, 'metal', rgb('#5B6B4C'), ch=.02); camp.rect(155.2, 156, -53.9, -52.9); camp.table(155.5, -49.2, .7, 1.3); bx(155.6, .84, -49.4, .3, .12, .4, 'metal', rgb('#4A4C44'), ch=.02); bx(151.6, 1.5, z0 + .16, 1.1, .04, .22, 'wood', rgb('#6E5638')); [bx(151.2 + i * .12, 1.62, z0 + .16, .05, .2, .15, 'cloth', rgb(c), .05 * i, ch=0, small=True) for i, c in enumerate(('#7A3A2A', '#3F5A66', '#8A7A4A', '#4F5A3C', '#5A4A5A'))]

def ward():
    "the second tent is the hospital: clean sheets, drips on stands, a screen, boxes with a red cross, and a sign you can see from the gate"
    red, white = rgb('#B23A2A'), rgb('#DCD6C6'); r = random.Random(4)
    for i in range(4):
        for s in (-1, 1):
            x, z = 161 + s * 2.45, -19.1 + i * 2.6; bx(x, .455, z, .74, .05, 1.96, 'cloth', white, ch=.012, jit=.004, rnd=r); bx(x, .53, z + .74, .5, .1, .34, 'cloth', rgb('#EDE8DA'), ch=.045); bx(x, .50, z - .5, .72, .05, .86, 'cloth', rgb('#8FA3A0'), r.gauss(0, .03), ch=.018, jit=.01, rnd=r)
            if (i + (s > 0)) % 2: a = x - s * .52; tube(np.array([g(a, z + .8, 0), g(a, z + .8, .9), g(a, z + .8, 1.75)]), .012, 'metal', rgb('#B8B4A8'), 6); bx(a, 1.6, z + .74, .11, .2, .03, 'cloth', rgb('#CFE0E2'), ch=.01); wire(g(a, z + .74, 1.5), g(x, z + .1, .6), .2, .004, 8); [bx(a, .02, z + .8, *q, 'metal', rgb('#8E8A80'), ch=0) for q in ((.4, .03, .03), (.03, .03, .4))]
    def cross(x, y, z, k, way, deep=.02):       # way: which way it faces along z
        bx(x, y, z, k, k, .03, 'cloth', white, ch=.004); [bx(x, y, z + way * .02, *q, deep, 'cloth', red, ch=0) for q in ((k * .62, k * .2), (k * .2, k * .62))]
    for z, way in ((-9.36, 1), (-20.62, -1)): cross(161, 2.42, z, .8, way)
    tube(np.array([g(157.0, -8.6, 0), g(157.0, -8.6, 1.2), g(157.0, -8.6, 2.3)]), .035, 'wood', rgb('#6E5638'), 6); cross(157.0, 1.95, -8.55, .66, 1)
    for x, z, y in ((163.4, -21.4, 0), (163.4, -21.4, .42), (162.6, -21.5, 0)): bx(x, y + .21, z, .7, .4, .5, 'metal', rgb('#C9C4B2'), .05 * (y + 1), ch=.02); [bx(x, y + .22, z + .262, *q, .006, 'cloth', red, .05 * (y + 1), ch=0) for q in ((.2, .06), (.06, .2))]
    camp.rect(162.2, 163.8, -21.8, -21.1); u, v = np.meshgrid(np.linspace(0, 1, 26), np.linspace(0, 1, 6), indexing='ij'); grid(np.stack([-(159.4 + u * 1.5), 24 + 15.2 + .05 * np.sin(u * 26), .25 + v * 1.5], 2), 'cloth', rgb('#C8D2C8'), both=True); [tube(np.array([g(159.4 + e, -15.2, 0), g(159.4 + e, -15.2, .9), g(159.4 + e, -15.2, 1.78)]), .014, 'metal', rgb('#B8B4A8'), 6) for e in (0, 1.5)]

def yard():
    "the armory box with its bench, fuel, water, a workshop corner, a gym under a net, lamps, masts"
    camp.container(211, -34, math.pi / 2, '#5B6B4C'); camp.container(211, -41.4, math.pi / 2, '#8C7A56'); camp.container(211, -33.8, math.pi / 2 + .03, '#6B5A48', y=2.6, block=False); sheet_roof(207.2, -38, 4.0, 6.6, 2.7); camp.table(207.8, -38.2, .9, 3.4, .92); bags(-205.2, 24 + 42.4, math.pi / 2, 3, 3, 40)
    [bx(209.2, 1.0 + i * .5, -38.2, .04, .06, 3.2, 'wood', rgb('#6E5638')) for i in range(3)]; bx(207.8, 1.0, -39.4, .5, .12, .36, 'metal', rgb('#4F5A3C'), ch=.02); crate(-207.9, 24 + 41, .1)
    for i in range(9): drum(-(191.4 + i % 3 * .66), 24 + 40 + i // 3 * .68, ('#4F5A3C', '#7A3A2A', '#4F5A3C', '#3F5A66')[i % 4])
    camp.rect(191, 193.2, -41.8, -39.6)
    tube(np.array([g(149, -26, 2.6), g(150.5, -26, 2.6), g(152, -26, 2.6)]), .85, 'metal', rgb('#B8B09A'), 18, small=False, caps=True); [bx(149.4 + i * 2.2, .9, -26 + s * .6, .1, 1.8, .1, 'metal', dk) for i in range(2) for s in (-1, 1)]; camp.rect(148.8, 152.2, -26.8, -25.2)
    bx(158, .7, -27, 2.2, 1.3, 1.1, 'metal', rgb('#6C7058'), ch=.05); bx(158, 1.5, -27, .3, .35, .3, 'metal', dk); camp.rect(156.8, 159.2, -27.6, -26.4); [wire(g(158, -27, 1.2), g(160, -20, 3), .5), wire(g(159, -27, 1.2), g(192.4, -20, 3.3), 1.2)]
    # iron and tyres: the gym
    for i in range(3): camp.tyres(147.8 + i * 1.1, -33.4 - i * .4, 2 + i)
    bx(152, .42, -36, .4, .1, 1.3, 'cloth', rgb('#4A3A30'), ch=.03); [bx(152, .2, -36 + e, .3, .4, .08, 'metal', dk) for e in (-.5, .5)]; tube(np.array([g(150.9, -36.6, 1.05), g(152, -36.6, 1.05), g(153.1, -36.6, 1.05)]), .02, 'metal', rgb('#8E8A80'), 6); [tube(np.array([g(152 + s * (.8 + q * .07), -36.6, 1.05), g(152 + s * (.83 + q * .07), -36.6, 1.05), g(152 + s * (.86 + q * .07), -36.6, 1.05)]), .22, 'metal', rgb('#3E3B34'), 14, caps=True) for s in (-1, 1) for q in range(2)]; [bx(152 + s * .6, .52, -36.6, .06, 1.04, .06, 'metal', dk) for s in (-1, 1)]; camp.rect(151.2, 152.8, -36.8, -35.3)
    camp.table(148.6, -40.4, 2.2, .7, .5); [bx(148 + i * .3, .6, -40.4, .1, .1, .32, 'metal', dk, ch=.02) for i in range(5)]
    for x, z in ((188.4, -28), (167.4, -24), (164, -52), (190, -44)): camp.lamp(x, z)
    camp.wreck(186, -58, .5, '#6A6048', 5) if hasattr(camp, 'wreck') else None; camp.tyres(182, -56, 3); camp.tyres(181.4, -57.2, 5)
    tube(np.array([g(188.6, -26.4, 0), g(188.6, -26.4, 5), g(188.6, -26.4, 10.5)]), .035, 'metal', dk, 6); [wire(g(188.6, -26.4, 9.8), g(188.6 + a * 3.4, -26.4 + b * 3.4, .1), 0, .006, 2) for a, b in ((1, .3), (-.7, .7), (-.3, -1))]
    r = random.Random(17)
    for i in range(70):
        x, z = r.uniform(X0 + 2, X1 - 2), r.uniform(Z0 + 2, -2)
        if 174 < x < 189 or r.random() < .4: continue
        e = .05 + r.expovariate(14); q = np.random.default_rng(i); p = q.normal(0, 1, (8, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; geo.hull(p * min(e, .2) * np.array([1.2, 1, .7]) + g(x, z, .03), 'concrete', rgb('#978B76', r.uniform(.8, 1.15)))

def net(x0, x1, z0, z1, h, seed, col='#7C7A50'):
    "a camouflage net on poles, sagging between them, full of holes"
    a, b = np.linspace(x0, x1, int((x1 - x0) / .17)), np.linspace(z0, z1, int((z1 - z0) / .17)); X, Z = np.meshgrid(a, b, indexing='ij'); nx, nz = max(1, round((x1 - x0) / 4)), max(1, round((z1 - z0) / 4)); u, v = (X - x0) / (x1 - x0) * nx % 1, (Z - z0) / (z1 - z0) * nz % 1
    Y = h - .5 * np.sqrt(np.clip(np.sin(u * math.pi) + np.sin(v * math.pi), 0, 2)) * .8 + .12 * (noise2(X * 1.3, Z * 1.3, seed, 3) - .5); n = noise2(X * 1.1 + 9, Z * 1.1 + 70, seed + 1, 3)[..., None]; c = np.where(n > .52, np.array(rgb(col)), np.array(rgb('#A08A5C'))) * (.8 + .4 * noise2(X * 4, Z * 4, seed + 2, 2)[..., None]); P = np.stack([-X, 24 - Z, Y], 2); keep = np.random.default_rng(seed).random((len(a) - 1, len(b) - 1)) > .2
    i, j = np.nonzero(keep); q = [P[i, j], P[i + 1, j], P[i + 1, j + 1], P[i, j + 1]]; k = [c[i, j], c[i + 1, j], c[i + 1, j + 1], c[i, j + 1]]
    for t in ((0, 1, 2), (0, 2, 3)): A = np.stack([q[m] for m in t], 1); C_ = np.stack([k[m] for m in t], 1); geo.put('cloth', A, C_, small=True); geo.put('cloth', A[:, ::-1] - (0, 0, .004), C_[:, ::-1], small=True)
    for i in range(nx + 1):
        for j in range(nz + 1): x, z = x0 + (x1 - x0) * i / nx, z0 + (z1 - z0) * j / nz; tube(np.array([g(x, z, 0), g(x, z, h / 2), g(x, z, h + .06)]), .035, 'metal', dk, 6)

def lived_in():
    "what months of people leave: a mortar pit, a truck bay under a net, pallets of water, washing, a fire drum with seats, a flag"
    q = np.linspace(0, 2 * math.pi, 9)[:-1]; [bags(-(158 + math.cos(a) * 2.7), 24 + 59.5 + math.sin(a) * 2.7, -a, 2.0, 5, 60 + i) for i, a in enumerate(q) if i != 2]
    tube(np.array([g(158, -59.5, .1), g(158.25, -59.3, .7), g(158.5, -59.1, 1.3)]), .06, 'metal', rgb('#4F5A3C'), 10, caps=True); [tube(np.array([g(158.35, -59.2, .95), g(158.7 + e, -58.9 - e, .5), g(158.9 + e * 1.4, -58.7 - e * 1.4, .05)]), .02, 'metal', dk, 5) for e in (-.3, .3)]; bx(158, .06, -59.5, .5, .08, .5, 'metal', dk); crate(-160, 24 + 58.4, .3); crate(-159.8, 24 + 60.6, 1.0); camp.rect(157.7, 158.7, -59.8, -58.8)
    net(168, 178, -61, -51, 3.9, 5); [crate(-(168.8 + i * .75), 24 + 60, .05 * i, z=0) if False else crate(-(168.8 + i * .75), 24 + 60, .05 * i) for i in range(4)]; drum(-177.2, 24 + 60.2, '#7A3A2A'); drum(-177.3, 24 + 59.5, '#4F5A3C'); camp.tyres(177, -52.4, 4); camp.table(170, -52, 2.4, .8); bx(169.6, .9, -52, .5, .2, .3, 'metal', rgb('#8E3A2A'), .2); bx(170.6, .84, -52.1, .3, .06, .1, 'metal', rgb('#8E8A80'), .7); camp.rect(168.4, 171.6, -60.5, -59.5)
    r = random.Random(12)
    for x, z, n, c in ((189, -12.5, 3, '#B9C6C8'), (190.6, -12.4, 2, '#B9C6C8'), (163.4, -38, 3, '#9A8E6E'), (163.4, -40, 2, '#B9C6C8')):       # pallets, shrink-wrapped water and ration boxes
        bx(x, .07, z, 1.2, .14, 1.1, 'wood', rgb('#7A664A')); camp.rect(x - .6, x + .6, z - .55, z + .55)
        for k in range(n):
            for i in range(3):
                for j in range(2): bx(x - .38 + i * .38, .28 + k * .27, z - .25 + j * .5, .36, .25, .47, 'cloth', rgb(c, r.uniform(.88, 1.08)), r.gauss(0, .02), ch=.03)
    tube(np.array([g(154, -43.6, 0), g(154, -43.6, 1), g(154, -43.6, 2)]), .04, 'wood', rgb('#6E5638'), 6); tube(np.array([g(161, -43.6, 0), g(161, -43.6, 1), g(161, -43.6, 2)]), .04, 'wood', rgb('#6E5638'), 6); wire(g(154, -43.6, 1.95), g(161, -43.6, 1.95), .12)
    for i, c in enumerate(('#6A7A5A', '#A89A74', '#D8D2C2', '#6A7A5A', '#7A8A92', '#A89A74')):
        x = 154.8 + i * 1.0; w = .35; u, v = np.meshgrid(np.linspace(-w, w, 6), np.linspace(0, 1, 5), indexing='ij'); H = r.uniform(.6, .95); grid(np.stack([-(x + u), 24 + 43.6 + .05 * np.sin(u * 12 + i) * v, 1.86 - v * H], 2), 'cloth', rgb(c), both=True)
    drum(-162.5, 24 + 28.6, '#5A5A50'); [crate(-(162.5 + math.cos(a) * 1.7), 24 + 28.6 + math.sin(a) * 1.7, a) for a in (.4, 1.9, 3.3, 5.0)]
    tube(np.array([g(188.4, -9, 0), g(188.4, -9, 4), g(188.4, -9, 8.4)]), .05, 'metal', rgb('#B8B09A'), 8); u, v = np.meshgrid(np.linspace(0, 1, 10), np.linspace(0, 1, 6), indexing='ij'); grid(np.stack([-(188.5 + u * 1.9), 24 + 9 + .16 * np.sin(u * 7) * u, 8.2 - v * 1.15 - .2 * u * u], 2), 'cloth', np.where((np.abs(v - .5) < .17)[..., None], np.array(rgb('#C9A24A')), np.array(rgb('#35424F'))), both=True)
    for x, z, w, d, seed in ((184.6, -46, 1.6, 2.2, 70), (147.6, -22, 1.4, 1.6, 71), (212.6, -20, 1.6, 2.4, 72), (212.4, -27, 1.4, 1.6, 73)): heap = geo.heap(-x, 24 - z, w, d, .5, 70, seed, .25)
    bags(-208.6, 24 + 8, math.pi / 2, 4, 5, 80); bags(-164.8, 24 + 6.4, math.pi / 2, 5, 5, 81)

def build():
    geo.parts.clear(); geo.solid.clear(); geo.off = (0., 0.); geo.force = 0
    for f in (floor, edge, headquarters, tents, ward, yard, lived_in): f()
    mine, stops = dict(geo.parts), list(geo.solid); geo.parts.clear(); geo.solid.clear()
    # filed in nine squares, so what's behind you isn't drawn
    cut = {}
    for (m, b, k), v in mine.items():
        for T_, N, ax, c in v:
            q = T_.mean(1); cell = np.clip((-q[:, 0] - X0) // 23.4, 0, 2).astype(int) + 3 * np.clip((24 - q[:, 1] - Z0) // 21.7, 0, 2).astype(int)
            for i in np.unique(cell): w = cell == i; cut.setdefault((m, int(i), k), []).append((T_[w], N[w], ax[w] if np.ndim(ax) else ax, c[w] if np.ndim(c) == 3 else c))
    mine = cut
    # the first houses inside the gate, only for their shade
    ground.shade(False); near = {}
    for k, v in geo.parts.items():
        for T_, N, ax, c in v:
            m = T_.mean(1); keep = (m[:, 1] > -30) & (m[:, 0] < -120) & (m[:, 0] > -240)
            if keep.any(): near.setdefault(k, []).append((T_[keep], N[keep], ax[keep] if np.ndim(ax) else ax, c[keep] if np.ndim(c) == 3 else c))
    geo.parts.clear(); geo.parts.update(near); geo.force = OUT; geo.put('dirt', [[(5, 109, -.1), (-365, 109, -.1), (-365, -60, -.1)], [(5, 109, -.1), (-365, -60, -.1), (5, -60, -.1)]], rgb('#93816A')); geo.force = None
    for k, v in mine.items(): geo.parts.setdefault(k, []).extend(v)
    global STOPS; STOPS = [(-b, -a, 24 - d, 24 - c) for a, b, c, d in stops]
    return geo.parts, []

def write(folder):
    open(folder + '/solids.txt', 'w').write(''.join(' '.join('%.2f' % v for v in q) + '\n' for q in STOPS)); open(folder + '/spots.txt', 'w').write(''.join('B %s %.2f %.2f %d\n' % (n, *v) for n, v in SPOTS.items()))

if __name__ == '__main__':
    P, _ = build(); by = {}
    for (m, b, s), v in P.items(): k = 'shade' if b == OUT else m + ' ' + s; by[k] = by.get(k, 0) + sum(len(a[0]) for a in v)
    print(by, len(STOPS))
