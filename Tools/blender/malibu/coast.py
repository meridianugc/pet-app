"""The sandstone bluffs behind the road, the west headland and the palms."""
from houselib import *
from manor import ROCK, SCRUB, ss
LOTS = [-454 + 34.8 * (i + .5) for i in range(10)]          # homes on top of the bluff
TOP = 10.5; X0, Z0 = -280.0, -590.0                           # chunk coordinates are world minus this
def nz(x, k=0): return math.sin(x * .11 + k) + .6 * math.sin(x * .27 + 1.7 * k) + .35 * math.sin(x * .71 + k * 3)
def foot(x): return -626.5 + 1.5 * nz(x, .4) + 1.6 * abs(math.sin(x * .085))
def top(x): e = min(ss((x + 455) / 16), ss((-105 - x) / 16)); return e * (TOP + .5 * nz(x, 2) * 0)
def H(x, z):
    """height of the back slope and the plateau"""
    return top(x) * ss((-551 - z) / 27.)
def bluff(b, xa, xb):
    st = 1.45; n = int(round((xb - xa) / st)); W = lambda x, z, h: (x - X0, z - Z0, h); rows = 13; crest = -613.5
    xs = [xa + (xb - xa) * i / n for i in range(n + 1)]
    def col(x):
        c = []; f = foot(x); t = top(x); gul = .5 + .5 * math.sin(x * .33 + 1.2 * math.sin(x * .09))
        for r in range(rows + 1):
            u = r / rows; h = t * u; ledge = math.floor(u * 4 + .3 * math.sin(x * .2)) / 4
            z = f + (crest - f) * (.35 * u + .65 * (ledge * .75 + .25 * u)) + (1 - abs(2 * u - 1)) * (gul * 1.5 + .5 * math.sin(x * 1.3 + h * 1.7) + .35 * math.sin(x * 2.3 - h * 2.9)) * min(1, t / 5)
            c.append((x, z, h - .02 if r else -.3))
        for k in range(1, 6): z = crest + (-588 - crest) * k / 5; c.append((x, z, t + (.12 * nz(x + z) if 0 < k < 5 else 0) - .03))
        for k in range(1, 14): z = -588 + 41 * k / 13; c.append((x, z, H(x, z) - .03))
        return c
    C = [col(x) for x in xs]; acc = [0]
    for i in range(n):
        for r in range(len(C[0]) - 1):
            a, d, e, g = C[i][r], C[i + 1][r], C[i + 1][r + 1], C[i][r + 1]; rock = r < rows
            uv = [(q[0], q[2] + (q[1] + 626) * .5) for q in (a, d, e, g)] if rock else None
            b.face(ROCK if rock else SCRUB, [W(q[0], q[1], q[2]) for q in (a, d, e, g)], uv, True)
    rng = random.Random(int(xa)); 
    for _ in range(int((xb - xa) * 3.2)):
        x = rng.uniform(xa + .5, xb - .5); t = rng.random(); south = rng.random() < .3
        if south:
            z = rng.uniform(-614, -611.4) if rng.random() < .45 else foot(x) - rng.uniform(.2, 1.4); h = top(x) if z > -615 else 0
        else: z = rng.uniform(-575, -551); h = H(x, z)
        if not south and any(abs(x - (l + (4 if i % 2 == 0 else -4))) < 4 for i, l in enumerate(LOTS)): continue
        p = W(x, z, h - .08)
        if t < .3: b.agave(*p, rng.uniform(.5, .9), rng.choice(("Plain#7FA08A", "Plain#8FB09A")))
        elif t < .55: b.grasses(*p, rng.uniform(.5, .8), rng.choice(("Plain#B9AE6E", "Plain#A9A766")))
        elif t < .8: b.shrub(*p, rng.uniform(.5, 1.1), rng.choice(("#6E8B50", "#5E7D48", "#8A9A5A")), rng.choice((None, "#E9C94F", "#C86FA8")))
        elif not south or h < 1: b.blob(ROCK, (p[0], p[1], p[2] + .25), rng.uniform(.5, 1.3), int(x * 9), 1, .28, .7)
    for i, l in enumerate(LOTS):              # a drive up from Sunset Boulevard to each garage
        if not xa <= l < xb: continue
        g = l + (4 if i % 2 == 0 else -4)
        for k in range(16):
            z0, z1 = -585.4 + (585.4 - 546.6) * k / 16, -585.4 + (585.4 - 546.6) * (k + 1) / 16; q = lambda x, z, u=.05: W(x, z, H(g, z) + u)
            b.face("Concrete#D8D2C6", [q(g - 2.7, z0), q(g + 2.7, z0), q(g + 2.7, z1), q(g - 2.7, z1)])
            for s in (-1, 1):
                a0, a1 = g + s * 2.7, g + s * 3.0; lo, hi = min(a0, a1), max(a0, a1); top4 = [q(lo, z0, .4), q(hi, z0, .4), q(hi, z1, .4), q(lo, z1, .4)]; b.face("Stone#C7B08C", top4)
                b.face("Stone#C7B08C", [q(lo, z1, -.8), q(lo, z0, -.8), q(lo, z0, .4), q(lo, z1, .4)]); b.face("Stone#C7B08C", [q(hi, z0, -.8), q(hi, z1, -.8), q(hi, z1, .4), q(hi, z0, .4)])
def headland(b):
    """rocks closing the west end of the beach, local origin (-479, -674)"""
    rng = random.Random(8)
    for i in range(16):
        y = -26 + i * 3.4; h = 3.2 + 4.2 * ss((y + 30) / 40) + rng.uniform(-.8, 1.2)
        for k in range(3): r = rng.uniform(3.4, 5.2) * (1 - .15 * k); b.blob(ROCK if (i + k) % 3 else "Rock#A58C66", (-3 + rng.uniform(-3, 3) - k * 2, y + rng.uniform(-1, 1), h * (.2 + .28 * k)), r, i * 9 + k, 2, .2, .8)
        if i % 2: b.blob(ROCK, (rng.uniform(4, 9), y + rng.uniform(-1, 1), .1), rng.uniform(.7, 1.8), i * 77, 1, .28, .75)
        if h > 4 and i % 2 == 0: b.shrub(-4 + rng.uniform(-2, 2), y, h * .95, .9, "#6E8B50"); b.grasses(-1, y + 1, h * .8, .7, "Plain#B9AE6E")
