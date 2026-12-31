"""Cliffside Manor: a sweeping concrete and glass mansion on its own rock point, in the spirit of
the famous movie-billionaire house on the Malibu cliffs. Built in site coordinates: X = world x + 150,
Y = world z + 650, Z up from street level. Shore Boulevard runs along the north edge (Y 3)."""
from houselib import *
from houses import arc, curvewall
HP = 12.0                               # the plateau
K = (4.0, -60.0)                        # the motor court, and the centre of the curved wings
R = (4.0, -93.0)                        # the rotunda (living room)
WHITE = "Stucco#EFEBE3"; CONC = "Concrete#CFCAC0"; DARK = "Metal#2B2D31"; CEDAR = "Wood#A4703F"; FLOOR = "Marble#E9E4DA"; ROCK = "Rock#C2A67C"; SCRUB = "Leaf#8F9A62"

def chaikin(p, it=3, closed=False):
    for _ in range(it):
        q = []; n = len(p)
        for i in range(n if closed else n - 1):
            a, b = np.array(p[i], float), np.array(p[(i + 1) % n], float); q += [a * .75 + b * .25, a * .25 + b * .75]
        p = q if closed else [np.array(p[0], float)] + q + [np.array(p[-1], float)]
    return p
DRIVE = chaikin([(36, 4.2, 0), (36, -12, .6), (30, -27, 2.6), (8, -31, 5.2), (-18, -31, 8.1), (-36, -36, 10.6), (-35, -52, 12), (-20, -60, 12), (-6, -60, 12)], 3)
HALF = 3.3
OUT = chaikin([(-46, 2.6), (-46.5, -20), (-46, -40), (-44, -58), (-42, -78), (-35, -96), (-20, -106), (4, -108.5), (24, -106), (37, -95), (42, -76), (43.5, -56), (45, -38), (45.5, -18), (45, 2.6)], 3)
OUT = [tuple(p[:2]) for p in OUT]
_d = np.array(DRIVE); _seg = _d[1:] - _d[:-1]
def drive(x, y):
    """distance from the centre line of the driveway, and its height there"""
    q = np.array([x, y]); a = _d[:-1, :2]; ab = _seg[:, :2]; t = np.clip(((q - a) * ab).sum(1) / (ab ** 2).sum(1), 0, 1); d = np.hypot(*(q - (a + ab * t[:, None])).T); i = int(d.argmin()); return float(d[i]), float(_d[i, 2] + _seg[i, 2] * t[i])
def ss(t): t = max(0., min(1., t)); return t * t * (3 - 2 * t)
def terrain(x, y):
    n = HP * ss((-5 - y) / 40.)
    n += .5 * math.sin(x * .31 + y * .17) * math.sin(y * .23) * ss((-8 - y) / 8.) * ss((y + 47) / 8.)
    if y > 0: n = 0
    d, h = drive(x, y); w = ss((d - HALF - 1.0) / 6.0)
    return h * (1 - w) + n * w if w < 1 else n
def inside(x, y, poly=OUT):
    c = False; n = len(poly); j = n - 1
    for i in range(n):
        a, b = poly[i], poly[j]
        if (a[1] > y) != (b[1] > y) and x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]: c = not c
        j = i
    return c
def lathe(b, m, c, prof, a0=0, a1=360, n=48):
    for i in range(n):
        t0, t1 = math.radians(a0 + (a1 - a0) * i / n), math.radians(a0 + (a1 - a0) * (i + 1) / n); v = 0
        for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
            L = math.hypot(r1 - r0, z1 - z0); rr = max(r0, r1); u0, u1 = rr * t0, rr * t1
            p = [(c[0] + r0 * math.cos(t0), c[1] + r0 * math.sin(t0), z0), (c[0] + r0 * math.cos(t1), c[1] + r0 * math.sin(t1), z0), (c[0] + r1 * math.cos(t1), c[1] + r1 * math.sin(t1), z1), (c[0] + r1 * math.cos(t0), c[1] + r1 * math.sin(t0), z1)]
            q = [(u0, v), (u1, v), (u1, v + L), (u0, v + L)]
            if r0 < 1e-6: p, q = p[1:] if False else [p[0], p[2], p[3]], [q[0], q[2], q[3]]
            elif r1 < 1e-6: p, q = p[:3], q[:3]
            b.face(m, p, q, True); v += L
def ring(b, m, c, ri, ro, a0, a1, z, n=40, up=True):
    """flat ring sector; ri / ro may be functions of the angle"""
    fi = ri if callable(ri) else (lambda a: ri); fo = ro if callable(ro) else (lambda a: ro); P = lambda r, a: (c[0] + r * math.cos(math.radians(a)), c[1] + r * math.sin(math.radians(a)), z)
    for i in range(n):
        s, t = a0 + (a1 - a0) * i / n, a0 + (a1 - a0) * (i + 1) / n; q = [P(fi(s), s), P(fo(s), s), P(fo(t), t), P(fi(t), t)]; b.face(m, q if up else q[::-1])
def blade(b, c, ri, ro, a0, a1, z, th, m=WHITE, soffit=CEDAR, n=44):
    """a roof slab with rounded lips all round, swept round a centre"""
    fi = ri if callable(ri) else (lambda a: ri); fo = ro if callable(ro) else (lambda a: ro)
    P = lambda r, a, zz: (c[0] + r * math.cos(math.radians(a)), c[1] + r * math.sin(math.radians(a)), zz)
    lip = [(.0, 0), (.32, .16), (.5, .42), (.5, .62), (.3, .88), (0, 1)]
    for i in range(n):
        s, t = a0 + (a1 - a0) * i / n, a0 + (a1 - a0) * (i + 1) / n; k = .5
        b.face(soffit, [P(fi(s) + k, s, z), P(fi(t) + k, t, z), P(fo(t) - k, t, z), P(fo(s) - k, s, z)]); b.face(m, [P(fi(s) + k, s, z + th), P(fo(s) - k, s, z + th), P(fo(t) - k, t, z + th), P(fi(t) + k, t, z + th)])
        for (d0, h0), (d1, h1) in zip(lip, lip[1:]):
            b.face(m, [P(fo(s) - k + d0, s, z + th * h0), P(fo(t) - k + d0, t, z + th * h0), P(fo(t) - k + d1, t, z + th * h1), P(fo(s) - k + d1, s, z + th * h1)], None, True)
            b.face(m, [P(fi(t) + k - d0, t, z + th * h0), P(fi(s) + k - d0, s, z + th * h0), P(fi(s) + k - d1, s, z + th * h1), P(fi(t) + k - d1, t, z + th * h1)], None, True)
    for a, f in ((a0, 1), (a1, -1)):
        q = [P(fi(a) + .2, a, z), P(fo(a) - .2, a, z), P(fo(a) - .2, a, z + th), P(fi(a) + .2, a, z + th)]; b.face(m, q if f > 0 else q[::-1])
def pt(c, r, a): return (c[0] + r * math.cos(math.radians(a)), c[1] + r * math.sin(math.radians(a)))
def railseg(b, s, t):
    b.quad(RAIL, (*s[:2], s[2] + .02), (*t[:2], t[2] + .02), (*t[:2], t[2] + 1.02), (*s[:2], s[2] + 1.02)); b.quad(RAIL, (*t[:2], t[2] + .02), (*s[:2], s[2] + .02), (*s[:2], s[2] + 1.02), (*t[:2], t[2] + 1.02)); b.bar("Metal#D5D8DB", (*s[:2], s[2] + 1.05), (*t[:2], t[2] + 1.05), .05); b.bar("Metal#D5D8DB", (*s[:2], s[2] - .1), (*s[:2], s[2] + 1.05), .05)
def edge(b, c, r, z, ok, n=84):
    p = arc(*c, r, 0, 360, n)
    for i in range(n):
        s, t = p[i], p[i + 1]
        if ok((s[0] + t[0]) / 2, (s[1] + t[1]) / 2): railseg(b, (*s, z), (*t, z))
def inset(d):
    n = len(OUT); q = []
    for i in range(n): a, e = np.array(OUT[max(0, i - 1)]), np.array(OUT[min(n - 1, i + 1)]); t = (e - a) / np.linalg.norm(e - a); q.append(tuple(np.array(OUT[i]) - np.array([t[1], -t[0]]) * d))
    return q
def arcrail(b, c, r, a0, a1, z, n): 
    p = arc(*c, r, a0, a1, n)
    for i in range(n):
        s, t = p[i], p[i + 1]; b.quad(RAIL, (*s, z + .06), (*t, z + .06), (*t, z + 1.02), (*s, z + 1.02)); b.bar("Metal#D5D8DB", (*s, z + 1.05), (*t, z + 1.05), .05); b.bar("Metal#D5D8DB", (*s, z + .05), (*t, z + .05), .07)

IN = inset(1.3)
MOUTH = (-73.2, -72.0, -66.0, -64.8)      # along the west cliff: where the lab's tunnel comes out
def rocks(b):
    """the point itself: planted hillside, cliffs all round, boulders in the surf"""
    n = len(OUT); rng = random.Random(3); st = 1.5
    x0, x1, y0, y1 = -48, 47, -111, 3; nx, ny = int((x1 - x0) / st), int((y1 - y0) / st)
    ok = {}
    def corner(i, j):
        if (i, j) not in ok: x, y = x0 + i * st, y0 + j * st; ok[i, j] = (x, y, terrain(x, y) - .03, inside(x, y))
        return ok[i, j]
    for i in range(nx):
        for j in range(ny):
            q = [corner(i, j), corner(i + 1, j), corner(i + 1, j + 1), corner(i, j + 1)]
            if all(c[3] for c in q):
                if all(math.hypot(c[0] - R[0], c[1] - R[1]) < 18.8 for c in q): continue      # under the living room and its terrace: that's the lab's roof
                m = "Paver#DAD3C5" if max(c[1] for c in q) < -48 else SCRUB; b.face(m, [c[:3] for c in q], None, m == SCRUB)
    # cliffs: a skirt from just inside the outline, over a soft shoulder and down into the sea
    c0 = np.array([0, -52.]); rows = 15; acc = 0; ph = [rng.uniform(0, 6) for _ in range(8)]
    def disp(s, z): return 1.5 * math.sin(s * .19 + ph[0] + z * .12) + 1.0 * math.sin(s * .47 + ph[1] - z * .3) + .55 * math.sin(s * 1.1 + z * .9 + ph[2]) + .35 * math.sin(s * 2.1 - z * 1.7 + ph[3])
    pts = []; N = []; shore = [np.array(p) for p in OUT]
    for i, p in enumerate(shore):          # the tunnel mouth wants its corners exactly here
        pts.append(p)
        if i + 1 < n and p[0] < 0: q = shore[i + 1]; pts += [p + (q - p) * t for t in sorted((y - p[1]) / (q[1] - p[1]) for y in MOUTH if (y - p[1]) * (y - q[1]) < 0)]
    n = len(pts)
    for i in range(n):
        a, d = pts[max(0, i - 1)], pts[min(n - 1, i + 1)]; t = (d - a) / np.linalg.norm(d - a); N.append(np.array([t[1], -t[0]]))
    grid = []
    L = 0
    for i in range(n):
        if i: L += float(np.linalg.norm(pts[i] - pts[i - 1]))
        p = pts[i]; k = N[i]; zt = terrain(*(p - k * 1.5)) ; col = [((p - k * 3.4)[0], (p - k * 3.4)[1], terrain(*(p - k * 3.4)) - .06, L, -3.4), (*(p - k * .5), zt + .02, L, -.5)]
        H = zt + 4.
        for r in range(1, rows + 1):
            f = r / rows; z = zt - H * f; ledge = .8 * math.floor(f * 4.2 + .4 * math.sin(L * .13)); o = f * 2.6 + ledge * .55 + disp(L, z) * min(1, f * 3) * min(1, H / 9)
            m = ss((4.6 - abs(p[1] + 69)) / 1.1) if p[0] < 0 else 0
            if m > 0: z += (8.0 - z if r == 4 else 2.35 - z if r == 9 else 0) * m; o += ((-45.5 - p[0]) / k[0] - o) * m * ss((r - 2) / 2.) * ss((13 - r) / 2.)
            q = p + k * o; col.append((q[0], q[1], z, L, H * f))
        # a long window cut in the cliff in front of the lab: in under a roof of rock to the glass, and out again over a ledge
        a = math.degrees(math.atan2(p[1] - R[1], p[0] - R[0])) % 360; w = ss((a - 200) / 11.) * ss((340 - a) / 11.); hi, lo = 11.35 - 2.4 * (1 - w), 6.45 + 2.4 * (1 - w)
        def at(zz):
            for u, v in zip(col[1:], col[2:]):
                if v[2] <= zz <= u[2]: t = (u[2] - zz) / max(1e-6, u[2] - v[2]); return tuple(u[j] + (v[j] - u[j]) * t for j in range(5))
            return col[-1]
        def deep(c, zz, g): d = np.array(c[:2]) - np.array(R); l = np.linalg.norm(d); d = np.array(R) + d / l * (l + (17.0 - l) * w); return (d[0], d[1], zz, c[3], c[4] + g * (l - 17.) * w)
        if w > 0: top, bot = at(hi), at(lo); up = [c for c in col if c[2] > hi]; dn = [c for c in col if c[2] < lo]; mid = [c for c in col if lo <= c[2] <= hi]; slot = [top, deep(top, hi, 1), deep(bot, lo, 1), bot]
        else: up = [c for c in col if c[2] > 8.95]; dn = [c for c in col if c[2] <= 8.95]; slot = [at(8.95)] * 4 if len(up) < len(col) and up else [col[-1]] * 4
        def many(q, k):      # the same number of rows in every column
            q = list(q)
            while len(q) < k: i = max(range(len(q) - 1), key=lambda i: q[i][2] - q[i + 1][2]) if len(q) > 1 else 0; q.insert(i + 1, tuple((q[i][j] + q[min(i + 1, len(q) - 1)][j]) / 2 for j in range(5)))
            while len(q) > k: i = min(range(1, len(q) - 1), key=lambda i: q[i - 1][2] - q[i + 1][2]); q.pop(i)
            return q
        grid.append((col, many(up, 5) + slot + many(dn, 12), w, L) if a > 188 and a < 352 else (col, None, 0, L))
    for i in range(n - 1):
        A, D = grid[i], grid[i + 1]; cut = A[1] is not None and D[1] is not None; ga, gd = (A[1], D[1]) if cut else (A[0], D[0]); y0, y1 = sorted((pts[i][1], pts[i + 1][1]))
        for r in range(len(ga) - 1):
            if cut and r == 6 and A[2] > .999 and D[2] > .999: continue                              # the glass is there
            if pts[i][0] < 0 and y0 > MOUTH[1] - .01 and y1 < MOUTH[2] + .01 and 5 <= r < 10: continue      # the way out for the suit
            a, d, e, g = ga[r], ga[r + 1], gd[r + 1], gd[r]; b.face(ROCK if r > 0 else SCRUB, [a[:3], d[:3], e[:3], g[:3]], [(q[3], q[4]) for q in (a, d, e, g)], True)
    N = []
    for i in range(len(shore)): a, d = shore[max(0, i - 1)], shore[min(len(shore) - 1, i + 1)]; t = (d - a) / np.linalg.norm(d - a); N.append(np.array([t[1], -t[0]]))
    for i in range(0, len(shore) - 1, 3):
        p, k = shore[i], N[i]
        if p[1] > -26: continue
        for _ in range(3): r = rng.uniform(1.2, 3.4); o = rng.uniform(4, 9); s = rng.uniform(-2, 2); b.blob(ROCK if rng.random() < .6 else "Rock#A58C66", (p[0] + k[0] * o - k[1] * s, p[1] + k[1] * o + k[0] * s, -1.6 + rng.uniform(-.4, .8)), r, rng.randrange(999), 1, .28, .75)
    for x, y, r, h in ((-56, -84, 4.2, 9), (-61, -96, 2.6, 5), (50, -106, 3.4, 7)):      # sea stacks
        for f in range(4): b.blob(ROCK, (x + f * .3, y - f * .2, -2 + h * f / 4), r * (1 - f * .19), f + int(x), 1, .22, .95)
    # planting on the slopes
    k = 0; tries = 0
    while k < 300 and tries < 8000:
        tries += 1; x, y = rng.uniform(-43, 42), rng.uniform(-46, -3); d, _ = drive(x, y)
        if d < HALF + 1.4 or not inside(x, y): continue
        z = terrain(x, y) - .05; t = rng.random(); k += 1
        if k % 15 == 0:
            for q in range(3):               # half buried, clear of the driveway, low near the top so the house shows
                u, v, r = x + rng.uniform(-1.6, 1.6), y + rng.uniform(-1, 1), rng.uniform(.8, 1.9) * (.6 if y < -30 else 1)
                if drive(u, v)[0] > HALF + 1.2 + r * 1.3: b.blob(ROCK, (u, v, terrain(u, v) - r * .15), r, k * 5 + q, 1, .28, .7)
            continue
        if t < .4: b.agave(x, y, z, rng.uniform(.5, 1.0), rng.choice(("Plain#7FA08A", "Plain#8FB09A", "Plain#6F927C")))
        elif t < .7: b.grasses(x, y, z, rng.uniform(.5, .8), rng.choice(("Plain#B9AE6E", "Plain#A9A766")))
        elif t < .95: b.shrub(x, y, z - .1, rng.uniform(.5, 1.0), rng.choice(("#6E8B50", "#5E7D48", "#8A9A5A")), rng.choice((None, "#E9C94F", "#C86FA8", None)))
        elif d > HALF + 3: b.blob(ROCK, (x, y, z + .1), rng.uniform(.5, 1.0), k, 1, .25, .7)

def driveway(b):
    p = [np.array(q) for q in DRIVE]; n = len(p); L = 0; E = []
    for i in range(n):
        t = p[min(n - 1, i + 1)][:2] - p[max(0, i - 1)][:2]; t /= np.linalg.norm(t); E.append(np.array([t[1], -t[0]]))
    m = "Paver#DDD6C9"
    for i in range(n - 1):
        d = float(np.linalg.norm(p[i + 1] - p[i])); q = lambda j, s, u=.03: (p[j][0] + E[j][0] * s, p[j][1] + E[j][1] * s, p[j][2] + u)
        if p[i][1] > -53: 
            b.face(m, [q(i, HALF), q(i + 1, HALF), q(i + 1, -HALF), q(i, -HALF)], [(L, HALF), (L + d, HALF), (L + d, -HALF), (L, -HALF)])
            for s in (HALF, -HALF):          # low walls with a cap and lights
                if p[i][1] > -4: continue
                sg = 1 if s > 0 else -1; a, c = q(i, s + sg * .1), q(i + 1, s + sg * .1); 
                for (o0, o1, z0, z1, mm) in ((0, .3, -.6, .55, "Stone#C7B08C"), (-.05, .35, .55, .63, WHITE)):
                    A = [q(i, s + sg * (.1 + o0), z0), q(i + 1, s + sg * (.1 + o0), z0), q(i + 1, s + sg * (.1 + o0), z1), q(i, s + sg * (.1 + o0), z1)]; C = [q(i, s + sg * (.1 + o1), z0), q(i + 1, s + sg * (.1 + o1), z0), q(i + 1, s + sg * (.1 + o1), z1), q(i, s + sg * (.1 + o1), z1)]
                    b.face(mm, A if sg < 0 else A[::-1]); b.face(mm, C[::-1] if sg < 0 else C); T = [A[3], A[2], C[2], C[3]]; b.face(mm, T if sg < 0 else T[::-1])
                if i % 5 == 0: c = q(i, s + sg * .08, .3); b.cbox(LAMP, c, (.18, .06, .1), math.degrees(math.atan2(E[i][0], -E[i][1])) if 0 else math.degrees(math.atan2(E[i][1], E[i][0])) + 90)
        L += d
    # gate portal
    for x in (31.4, 40.6): b.box(WHITE, x - .5, x + .5, -4.6, -3.4, -.2, 3.2); b.box("Stone#C7B08C", x - .55, x + .55, -4.65, -3.35, -.2, .9); b.box(LAMP, x - .12, x + .12, -3.38, -3.3, 1.6, 2.4)
    for x0, x1 in ((25, 30.9), (41.1, 44.5)): b.box(WHITE, x0, x1, -4.3, -3.8, -.4, 1.9)
    b.box(DARK, 26, 30.4, -3.8, -3.74, .7, 1.5)

def house(b):
    z = HP; H = 4.5
    # ---- motor court ----
    for r0, r1, m in ((0, 3.2, "Paver#B9AF9E"), (3.2, 3.7, WHITE), (3.7, 9.6, "Paver#CFC7B8"), (9.6, 10.1, WHITE), (10.1, 16.5, "Paver#DDD6C9")): ring(b, m, K, r0, r1, 0, 360, z + .03, 64)
    lathe(b, WHITE, K, [(3.0, z), (3.0, z + .55), (2.6, z + .6), (2.6, z + .42)], n=40); lathe(b, WATER, K, [(2.62, z + .45), (.8, z + .47), (0, z + .47)], n=32); lathe(b, WHITE, K, [(.5, z + .4), (.42, z + 1.3), (1.2, z + 1.55), (1.25, z + 1.65), (0, z + 1.66)], n=28); lathe(b, WATER, K, [(1.2, z + 1.67), (.3, z + 1.72), (0, z + 2.0)], n=24)
    # ---- wings ----
    r_in, r_out = 20.0, 31.0
    for (a0, a1) in ((200, 251), (289, 334)):
        west = a0 < 240; nn = 26
        ring(b, FLOOR if not west else "Marble#E3DED4", K, r_in, r_out, a0, a1, z + .04, nn); ring(b, "Stucco#F6F3EC", K, r_in, r_out, a0, a1, z + H - .02, nn, False)
        curvewall(b, arc(*K, r_out, a0, a1, nn), z, z + H, WHITE, .06, H - .5, DARK, every=2, t=.24)
        inn = [pt(K, r_in, a) for a in np.linspace(a1, a0, nn + 1)]                         # court side: solid with a high ribbon window
        curvewall(b, inn, z, z + H, WHITE, 2.6, 3.7, DARK, every=3, t=.3)
        for a, f in ((a0, 1), (a1, -1)):
            p, q = pt(K, r_in, a), pt(K, r_out, a)
            outer = (a0 == 200 and f > 0) or (a1 == 334 and f < 0)
            if outer: 
                L = math.dist(p, q); s, e = (p, q) if f > 0 else (q, p); b.wall(s, e, z, z + H, WHITE, [("hole", .8, L - .8, 0, 3.7)] if west else [("slide", 1.2, L - 1.2, .05, 3.6, 4, 1)], frame=DARK, t=.3)
        # the roof runs past the end of the wing and tapers to a tip
        if west: ro = lambda a: 33.6 - 9 * ss((206 - a) / 20.) ; ri = lambda a: 18.6 + 3.2 * ss((206 - a) / 20.); blade(b, K, ri, ro, 187, 252, z + H, 1.0)
        else: ro = lambda a: 33.6 - 9 * ss((a - 328) / 20.); ri = lambda a: 18.6 + 3.2 * ss((a - 328) / 20.); blade(b, K, ri, ro, 288, 347, z + H, 1.0)
        for a in ((193, 189.5) if west else (341, 344.5)): p = pt(K, 27.2, a); b.cyl(WHITE, p, .28, z, z + H + .1, 14, .4, cap=False)
    # ---- entry hall, tall, with doors to the court ----
    hz = 6.2
    L = [pt(K, 20, a) for a in np.linspace(289, 251, 13)]
    for i in range(12):
        s, e = L[i], L[i + 1]; w = math.dist(s, e)
        if i in (5, 6): b.wall(s, e, z, z + hz, WHITE, [("hole", 0.001, w - .001, 0, 3.6)], t=.3, caps=False); 
        elif i in (4, 7): b.wall(s, e, z, z + hz, WHITE, [("win", .1, w - .1, .05, 5.6, 1, 3)], frame=DARK, t=.3, caps=False)
        elif i in (3, 8): b.wall(s, e, z, z + hz, CEDAR.replace("Wood", "WoodV"), t=.3, caps=False)
        else: b.wall(s, e, z, z + hz, WHITE, t=.3, caps=False)
    ring(b, FLOOR, K, 20, 31, 251, 289, z + .04, 20); ring(b, "Stucco#F6F3EC", K, 20, 31, 251, 289, z + hz, 20, False)
    for a, f in ((251, 1), (289, -1)):           # openings through to the wings
        p, q = pt(K, 20, a), pt(K, 31, a); s, e = (p, q) if f > 0 else (q, p); LL = math.dist(p, q); b.wall(s, e, z, z + hz, WHITE, [("hole", 5.2, 9.2, 0, 3.3)], t=.3)
    blade(b, K, 16.6, 33, 250, 290, z + hz, .9)      # canopy over the front doors
    for a in (258, 282): p = pt(K, 17.6, a); b.cyl(WHITE, p, .22, z, z + hz + .1, 14, .3, cap=False)
    ring(b, "Paver#C9C0B0", K, 16.5, 20, 262, 278, z + .06, 10)
    for a in (255.5, 284.5): p = pt(K, 18.8, a); lathe(b, CONC, p, [(.7, z), (.95, z + .8), (.85, z + .82), (0, z + .74)], n=18); b.agave(*p, z + .74, .95)
    # ---- the rotunda ----
    r = 13.0; a0, a1 = 162, 378; ring(b, FLOOR, R, 0, 9.28, 0, 360, z + .05, 56); ring(b, FLOOR, R, 12.02, r, 0, 360, z + .05, 56); ring(b, FLOOR, R, 9.28, 12.02, -8, 303.4, z + .05, 48)      # open where the stair goes down to the lab (../lab)
    for s0, s1, k in ((a0, 260, 24), (280, a1, 24)): curvewall(b, arc(*R, r, s0, s1, k), z, z + 5.0, WHITE, .06, 4.7, DARK, every=3, t=.26)
    curvewall(b, arc(*R, r, 260, 280, 5), z + 3.4, z + 5.0, WHITE, glass=False, t=.26)        # the open slider out to the terrace
    # north side of the drum: solid, except where the hall comes through
    for s, e in ((18, 30), (150, 162)): curvewall(b, arc(*R, r, s, e, 10), z, z + 5.0, WHITE, glass=False, t=.3, inner="Stone#CBB796")
    curvewall(b, arc(*R, r, 30, 150, 30), z + 3.9, z + 5.0, WHITE, glass=False, t=.3); 
    lathe(b, "Stucco#F6F3EC", R, [(13, z + 4.98), (8.6, z + 4.98)][::-1] and [(8.6, z + 4.98), (13, z + 4.98)], n=56) if 0 else ring(b, "Stucco#F6F3EC", R, 0, 13, 0, 360, z + 4.97, 56, False)
    for rr in (5.2, 9.4): 
        for i in range(48): a = 360 * i / 48; p, q = pt(R, rr, a), pt(R, rr, a + 7.5); b.bar(LAMP, (*p, z + 4.95), (*q, z + 4.95), .09)
    # the great saucer roof
    lathe(b, CEDAR, R, [(13, z + 5.0), (15.6, z + 5.12)][::1], n=72) if 0 else ring(b, CEDAR, R, 13, 16.2, 0, 360, z + 5.0, 72, False)
    lathe(b, WHITE, R, [(16.2, z + 5.0), (17.6, z + 5.18), (18.25, z + 5.5), (18.3, z + 5.75), (17.9, z + 6.0), (17.2, z + 6.12), (0, z + 6.16)], n=72)
    # upper drum: the master suite, set back, with its own saucer
    U = (2.0, -87.0); zu = z + 6.16; ring(b, "Wood#C6A57C", U, 0, 8.6, 0, 360, zu + .05, 44); curvewall(b, arc(*U, 8.6, 176, 364, 40), zu, zu + 3.6, WHITE, .06, 3.3, DARK, every=3, t=.24); curvewall(b, arc(*U, 8.6, 4, 176, 28), zu, zu + 3.6, WHITE, glass=False, t=.3)
    ring(b, CEDAR, U, 0, 11.0, 0, 360, zu + 3.6, 56, False); lathe(b, WHITE, U, [(11, zu + 3.6), (12.1, zu + 3.75), (12.6, zu + 4.02), (12.6, zu + 4.2), (12.1, zu + 4.42), (0, zu + 4.5)], n=60)
    b.bed(U[0], U[1] + 2.6, zu + .06, 0, th="Fabric#3B4A55"); b.sofa(U[0] - 4, U[1] - 3, zu + .06, 2.2, 30, "Fabric#D9D2C4"); b.box("Stucco#E9E3D7", U[0] - 5, U[0] + 5, U[1] + 4, U[1] + 4.2, zu, zu + 3.6); b.pendant(U[0] - 1.6, U[1] + 2, zu + 3.5, 1.4, .2); b.pendant(U[0] + 1.6, U[1] + 2, zu + 3.5, 1.4, .2)
    arcrail(b, R, 16.6, 168, 372, zu, 40); b.lounger(9, -100, zu, 15); b.lounger(10.6, -99.4, zu, 15); b.umbrella(12, -97.6, zu); b.firepit(-4, -102, zu, .8, CONC); b.sofa(-4, -99.6, zu, 2.6, 0, "Fabric#D9D2C4")
    # the core: a tall concrete fin and chimney rising through everything
    C = (-6.2, -80.2); lathe(b, CONC, C, [(2.3, z), (2.3, z + 15.2), (2.0, z + 15.4), (0, z + 15.4)], n=36); lathe(b, WHITE, C, [(2.32, z + 14.2), (2.42, z + 14.3), (2.42, z + 14.9), (2.32, z + 15.0)], n=36)
    # landing disc on the upper roof
    ur = zu + 4.5; ring(b, "Concrete#BDB8AE", U, 0, 5.2, 0, 360, ur + .06, 44); lathe(b, DARK, U, [(5.2, ur), (5.35, ur + .12), (5.2, ur + .12)], n=44); ring(b, WHITE, U, 3.6, 4.0, 0, 360, ur + .075, 44); ring(b, WHITE, U, 1.2, 1.5, 0, 360, ur + .075, 32)
    for i in range(16): p = pt(U, 5.0, i * 22.5); b.cyl("Glow#BFE9FF", p, .09, ur + .06, ur + .16, 6)
    # ---- the terrace round the rotunda and the level under it, hanging off the cliff ----
    TR = 19.0; ring(b, "Paver#E2DBCE", R, 13, TR, 168, 372, z + .05, 60); lathe(b, WHITE, R, [(TR - .3, z - .5), (TR + .15, z - .4), (TR + .2, z - .1), (TR, z + .06)], 168, 372, 60); edge(b, R, TR - .15, z + .05, lambda x, y: not inside(x, y, IN) and math.hypot(x - 28, y + 88) > 11.7)
    zl = z - 5.0; rl = 16.8; ring(b, WHITE, R, rl - .15, TR, 160, 380, z - .5, 60, False)
    curvewall(b, arc(*R, rl, 180, 360, 48), zl, z - .5, WHITE, .06, 4.2, DARK, every=3, t=.26)
    ring(b, WHITE, R, rl - .4, TR - .4, 176, 364, zl + .05, 56); lathe(b, WHITE, R, [(TR - 1.4, zl - .75), (TR - .5, zl - .6), (TR - .3, zl - .2), (TR - .45, zl + .06)], 176, 364, 56); arcrail(b, R, TR - .6, 178, 362, zl + .05, 40)
    lathe(b, WHITE, R, [(9.0, zl - 7.5), (11.6, zl - 4.6), (15.0, zl - 2.1), (TR - 1.4, zl - .75)], 170, 370, 56)
    # ---- infinity pool terrace to the east ----
    E = (28.0, -88.0); er = 12.0; ring(b, "Paver#E2DBCE", E, 0, er, 0, 360, z + .045, 52) if 0 else None
    pr = 7.4; ring(b, "Paver#E2DBCE", E, pr, er, 0, 360, z + .066, 56); lathe(b, "Plain#2389A6", E, [(0, z - .6), (pr, z - .5), (pr, z + .06)][::-1], n=48) if 0 else ring(b, "Plain#2389A6", E, 0, pr, 0, 360, z - .35, 48); lathe(b, "Plain#2F9BB8", E, [(pr, z + .06), (pr, z - .35)], n=48)
    ring(b, WATER, E, 0, pr, 0, 360, z + .02, 48); lathe(b, WHITE, E, [(5, z - 6.5), (8, z - 3), (er - .6, z - .7), (er, z - .45), (er + .05, z - .1), (er - .1, z + .06)], 175, 400, 60)
    edge(b, E, er - .2, z + .05, lambda x, y: not inside(x, y, IN) and math.hypot(x - R[0], y - R[1]) > 18.7); 
    q = [np.array(p) for p in IN]
    for i in range(len(q) - 1):                 # glass rail along the cliff top
        for k in (0, .5):
            s, t = q[i] * (1 - k) + q[i + 1] * k, q[i] * (.5 - k) + q[i + 1] * (.5 + k); m = (s + t) / 2; h0, h1 = terrain(*s), terrain(*t)
            if min(h0, h1) < 1.5 or math.hypot(m[0] - 28, m[1] + 88) < 11.7 or math.hypot(m[0] - R[0], m[1] - R[1]) < 18.7: continue
            railseg(b, (*s, h0), (*t, h1))
    for i in range(4): a = 62 + i * 17; p = pt(E, 9.4, a); b.lounger(*p, z + .05, a - 90 + 180 if 0 else a - 90); 
    for a in (70, 104): b.umbrella(*pt(E, 10.8, a), z + .05)
    b.cyl(WHITE, pt(E, 9.6, 150), 1.5, z, z + .5, 28); b.cyl(WATER, pt(E, 9.6, 150), 1.25, z + .5, z + .52, 28)
    # west terrace with a round pad and fire
    Wt = (-27.0, -86.0); ring(b, "Paver#D6CEC0", Wt, 0, 7, 0, 360, z + .05, 44); ring(b, WHITE, Wt, 5.6, 5.9, 0, 360, z + .06, 44); b.firepit(*Wt, z + .05, .9, CONC); 
    for a in (30, 90, 150): p = pt(Wt, 3.0, a); b.sofa(*p, z + .05, 2.2, a - 90, "Fabric#E4DDCF")
    # ---- interior: rotunda ----
    for i in range(9):                         # curved sofa facing the sea
        a = 48 + i * 10.5; p = pt((R[0], R[1] - 1.5), 4.4, a); b.cbox("Fabric#EFE9DD", (*p, z + .32), (.86, 1.0, .34), a - 90); p2 = pt((R[0], R[1] - 1.5), 4.85, a); b.cbox("Fabric#EFE9DD", (*p2, z + .68), (.9, .24, .56), a - 90, -8)
        if i in (0, 3, 6, 8): b.cbox(("Fabric#A8442F", "Fabric#3F5E6B", "Fabric#C99A4A", "Fabric#A8442F")[(0, 3, 6, 8).index(i)], (*pt((R[0], R[1] - 1.5), 4.5, a), z + .66), (.46, .16, .42), a - 90, -18)
    ring(b, "Fabric#BDB3A0", (R[0], R[1] - 1.5), 0, 3.6, 0, 360, z + .06, 40); lathe(b, CONC, (R[0], R[1] - 1.5), [(1.1, z + .06), (1.25, z + .42), (1.1, z + .44), (0, z + .42)], n=28)
    for i in range(6): p = pt((R[0], R[1] - 1.5), .5, i * 60); b.cyl("Glow#FF9A3C", p, .12, z + .42, z + .78 + .12 * (i % 2), 6, .01)
    P = (12.0, -88.4); top = [(P[0] + x, P[1] + y) for x, y in ((-.8, -.95), (.8, -.95), (.8, .1), (.55, .75), (.1, 1.25), (-.45, 1.35), (-.8, 1.0))]      # a grand piano
    b.poly("Gloss#121214", top, z + .78, z + 1.05); b.box("Gloss#121214", P[0] - .8, P[0] + .8, P[1] - 1.2, P[1] - .95, z + .72, z + .85); b.box("Plain#F5F2EA", P[0] - .7, P[0] + .7, P[1] - 1.18, P[1] - 1.0, z + .85, z + .87); b.bar("Gloss#121214", (P[0] - .8, P[1], z + 1.08), (P[0] + .15, P[1], z + 1.7), .05); [b.bar("Gloss#121214", (P[0] - .8, P[1] - .7 + k * .1, z + 1.08), (P[0] + .15, P[1] - .7 + k * .1, z + 1.7), .1) for k in range(17)]
    for x, y in ((-.65, -.8), (.65, -.8), (-.3, 1.0)): b.cyl("Gloss#121214", (P[0] + x, P[1] + y), .05, z, z + .8, 8)
    b.box("Gloss#1A1A1C", P[0] - .45, P[0] + .45, P[1] - 2.0, P[1] - 1.6, z + .42, z + .5); [b.cyl("Gloss#1A1A1C", (P[0] + x, P[1] - 1.8), .03, z, z + .42, 6) for x in (-.4, .4)]
    # bar along the west wall, art and a water wall on the core
    for i in range(7): a = 176 + i * 5.2; p = pt(R, 10.2, a); b.cbox("WoodV#6E4A30", (*p, z + .53), (1.0, .62, 1.0), a + 90); b.cbox("Marble#F2EFE8", (*p, z + 1.06), (1.04, .74, .06), a + 90); q = pt(R, 9.2, a); b.cyl("Fabric#C9A15B", q, .2, z + .66, z + .76, 12); b.cyl("Metal#C9A86A", q, .03, z, z + .66, 6)
    lathe(b, "Water#BFE8F2", C, [(2.42, z + .3), (2.42, z + 4.6)], 230, 330, 20); lathe(b, WHITE, C, [(3.4, z), (3.4, z + .35), (3.2, z + .35), (3.2, z + .25)], 200, 360, 24); lathe(b, WATER, C, [(3.2, z + .28), (2.3, z + .28)], 200, 360, 24)
    # a sweeping stair up the east side of the hall (looks up to the suite)
    for i in range(24):
        a = 60 - i * 6.0; h = z + .26 * (i + 1); c = (12.6, -80.6); p = [pt(c, 1.0, a), pt(c, 2.7, a), pt(c, 2.7, a - 6.4), pt(c, 1.0, a - 6.4)][::-1]; b.poly("Marble#F0EDE6", p, h - .09, h); s = pt(c, 2.68, a); b.bar("Metal#D5D8DB", (*s, h), (*s, h + .95), .035)
        if i < 23: t = pt(c, 2.68, a - 6.0); b.bar("Metal#C9A86A", (*s, h + .95), (*t, h + 1.21), .05)
    b.cyl(WHITE, (12.6, -80.6), .55, z, z + hz, 20)
    b.box("Plain#C2542F", -1.2, 1.2, -80.45, -80.4, z + 1.4, z + 3.2) if 0 else None
    # ---- west wing: dining and kitchen; the far end is the glass garage ----
    p = pt(K, 26, 243); b.dining(p[0], p[1], z + .05, 3.6, 1.2, "Wood#7A5233", "Fabric#E4DDCF", 4); [b.pendant(p[0] + x, p[1], z + H, 1.5, .2) for x in (-1.1, 0, 1.1)]
    for i in range(5): a = 229 + i * 2.4; q = pt(K, 26.3, a); b.cbox("Marble#F4F1EA", (*q, z + .5), (1.12, 1.1, .92), a + 90); q = pt(K, 21.0, a); b.cbox("WoodV#5E4330", (*q, z + .5), (1.12, .7, .92), a + 90); b.cbox("Marble#F4F1EA", (*q, z + .98), (1.12, .74, .05), a + 90); b.cbox("WoodV#5E4330", (*q, z + 1.95), (1.12, .5, .7), a + 90)
    s, e = pt(K, 20.3, 223), pt(K, 30.8, 223); b.wall(s, e, z, z + H - .05, WHITE, [("win", 1.2, 9.2, .05, 3.6, 5, 1)], frame=DARK, t=.2)
    for i in range(6): q, w = pt(K, 21.5, 203 + i * 3.6), pt(K, 30, 203 + i * 3.6); b.bar(LAMP, (*q, z + H - .06), (*w, z + H - .06), .09)
    # ---- east wing: lounge / cinema and a bedroom ----
    p = pt(K, 26.4, 297); b.sofa(p[0], p[1], z + .05, 3.0, 27, "Fabric#4A5158", pil=("Fabric#C99A4A", "Fabric#D9D2C4")); q = pt(K, 20.55, 298); b.cbox("Gloss#0C0D10", (*q, z + 1.75), (2.6, .08, 1.3), 208)
    s, e = pt(K, 20.3, 310), pt(K, 30.8, 310); b.wall(s, e, z, z + H - .05, "Stone#CBB796", [("hole", 7.4, 9.6, 0, 2.8)], t=.25); p = pt(K, 23.6, 321); b.bed(p[0], p[1], z + .05, 51, th="Fabric#8C5A3C"); b.pendant(*pt(K, 24.6, 316), z + H, 2.2, .18)
    # ---- planting round the court and terraces ----
    rng = random.Random(9)
    for a in list(range(8, 62, 9)) + list(range(118, 158, 9)):
        q = pt(K, 14.6 if 62 > a or a > 118 else 14, a)
        if drive(*q)[0] < 5: continue
        (b.agave(*q, z, .9) if rng.random() < .5 else b.shrub(*q, z - .1, .75, "#5E7D48", rng.choice((None, "#C8327E", "#F2EFE6"))))
    for x, y, h in ((22, -52, 9), (27.5, -56, 7.8), (-14.5, -47.8, 8.6), (31, -64, 8.4), (-34.5, -72, 8.8), (-30.5, -76.5, 7.4), (36, -72, 7.8), (18.2, -47.8, 8)): b.palm(x, y, z, h, int(x * 7), .7); lathe(b, WHITE, (x, y), [(1.0, z), (1.0, z + .42), (.8, z + .42), (.8, z + .3)], n=20); b.grasses(x + .4, y, z + .28, .5); b.grasses(x - .4, y + .2, z + .28, .45)
    for x, y in ((-33, -62), (30, -72)): b.hedge(x - 2, x + 2, y - .4, y + .4, z, .9)

def doors(b, side):
    """the two front door leaves: separate objects, so the game can slide them open"""
    L = [pt(K, 19.85, a) for a in np.linspace(289, 251, 13)]; i = 5 if side == 0 else 6; s, e = L[i], L[i + 1]; w = math.dist(s, e)
    b.wall(s, e, HP + .06, HP + 3.55, "WoodV#7A4A2B", t=.1, inner="WoodV#7A4A2B"); f = .9 if side == 0 else .1; p = (s[0] + (e[0] - s[0]) * f, s[1] + (e[1] - s[1]) * f + .1); b.box("Metal#C9A86A", p[0] - .04, p[0] + .04, p[1] - .02, p[1] + .06, HP + .7, HP + 2.6)

def far(b):
    f = B(); lathe(f, WHITE, R, [(17.6, HP + 5), (18.2, HP + 5.6), (0, HP + 6.1)], n=24); lathe(f, "Plain#46606C", R, [(13, HP), (13, HP + 5)], n=24); lathe(f, WHITE, R, [(9, HP - 12), (18, HP - 5.6), (18, HP - 5)], n=24); lathe(f, "Plain#46606C", R, [(16.8, HP - 5), (16.8, HP - .5)], n=24); lathe(f, WHITE, R, [(19, HP - .5), (19, HP)], n=24); ring(f, WHITE, R, 0, 19, 0, 360, HP, 24)
    U = (2., -87.); lathe(f, "Plain#46606C", U, [(8.6, HP + 6.1), (8.6, HP + 9.8)], n=20); lathe(f, WHITE, U, [(11, HP + 9.7), (12.6, HP + 10.2), (0, HP + 10.6)], n=20); lathe(f, WHITE, (-6.2, -80.2), [(2.3, HP), (2.3, HP + 15.4), (0, HP + 15.4)], n=10)
    for a0, a1 in ((190, 252), (288, 344)): blade(f, K, 19, 33, a0, a1, HP + 4.5, 1, soffit=WHITE, n=10); curvewall(f, arc(*K, 31, a0 + 10 if a0 < 200 else a0, a1 - 10 if a1 > 300 else a1, 10), HP, HP + 4.5, "Plain#46606C", glass=False); curvewall(f, arc(*K, 20, a1, a0, 10), HP, HP + 4.5, WHITE, glass=False)
    lathe(f, WHITE, (28., -88.), [(5, HP - 6.5), (11.6, HP - .6), (12, HP)], n=24); ring(f, WATER, (28., -88.), 0, 11.8, 0, 360, HP, 24)
    return f
