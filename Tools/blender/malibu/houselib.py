"""A kit for building detailed houses from code: walls with real openings, framed windows,
sliding glass, roofs, railings, stairs, pools, furniture and planting. Everything goes into one
mesh per material, so a whole house is one object with about a dozen materials.

Local axes: +X east, +Y north, Z up, metres. Material names are "Kind#HEX": the kind picks the
surface texture (see TEX) and the hex its colour. Houses.cs reads the same names in Unity."""
import math, random
from collections import OrderedDict
import numpy as np

# kind: (texture, metres per tile, smoothness)
TEX = {
 "Stucco": ("stucco", 2.0, .12), "Concrete": ("boardcrete", 2.4, .22), "Wood": ("wood", 2.0, .30), "WoodV": ("wood", 2.0, .30),
 "Deck": ("deck", 1.8, .22), "Siding": ("siding", 2.0, .2), "SidingV": ("siding", 2.6, .2), "Shingle": ("shingle", 2.2, .08), "Stone": ("stone", 1.8, .15),
 "Tile": ("tile", 2.0, .2), "Rock": ("rock", 7.0, .06), "Marble": ("marble", 2.5, .75), "Paver": ("paver", 2.4, .2),
 "Leaf": ("leaf", 1.1, .12), "Sand": ("sand", 3.0, .05), "Plain": (None, 1, .3), "Metal": (None, 1, .55), "Gloss": (None, 1, .85),
 "Fabric": (None, 1, .05), "Glass": (None, 1, .95), "Rail": (None, 1, .95), "Water": (None, 1, .96), "Glow": (None, 1, 0), "Lamp": (None, 1, 0),
 "Flat": (None, 1, .15), "Shine": (None, 1, .7), "GlowP": (None, 1, 0), "LampP": (None, 1, 0),
}
GLASS = "Glass#7FA9B8"; RAIL = "Rail#CFE6EA"; WATER = "Water#3FC3DC"; LAMP = "Lamp#FFD9A0"

class B:
    def __init__(s, seed=1):
        s.q = OrderedDict(); s.far = []; s.r = random.Random(seed); s.stack = [(1, 0, 0, 0, 0)]; s.solids = []
    # ---- raw faces ----
    def face(s, m, pts, uv=None, smooth=False):
        s.q.setdefault(m, []).append((pts, uv, smooth))
    def quad(s, m, a, b, c, d, uv=None): s.face(m, [a, b, c, d], uv)
    def box(s, m, x0, x1, y0, y1, z0, z1, skip=""):
        if x1 < x0: x0, x1 = x1, x0
        if y1 < y0: y0, y1 = y1, y0
        if z1 < z0: z0, z1 = z1, z0
        P = lambda x, y, z: (x, y, z)
        if "S" not in skip: s.quad(m, P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1))
        if "N" not in skip: s.quad(m, P(x1, y1, z0), P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1))
        if "W" not in skip: s.quad(m, P(x0, y1, z0), P(x0, y0, z0), P(x0, y0, z1), P(x0, y1, z1))
        if "E" not in skip: s.quad(m, P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1))
        if "T" not in skip: s.quad(m, P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1))
        if "B" not in skip: s.quad(m, P(x0, y1, z0), P(x1, y1, z0), P(x1, y0, z0), P(x0, y0, z0))
    def cbox(s, m, c, size, yaw=0, tilt=0, skip=""):
        """box from centre and size, turned by yaw (about z) and tilt (about its own x), degrees"""
        cy, sy = math.cos(math.radians(yaw)), math.sin(math.radians(yaw)); ct, st = math.cos(math.radians(tilt)), math.sin(math.radians(tilt))
        hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
        def P(x, y, z):
            y, z = y * ct - z * st, y * st + z * ct
            return (c[0] + x * cy - y * sy, c[1] + x * sy + y * cy, c[2] + z)
        for k, q in dict(S=((-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)), N=((1, 1, -1), (-1, 1, -1), (-1, 1, 1), (1, 1, 1)),
                         W=((-1, 1, -1), (-1, -1, -1), (-1, -1, 1), (-1, 1, 1)), E=((1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)),
                         T=((-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)), B=((-1, 1, -1), (1, 1, -1), (1, -1, -1), (-1, -1, -1))).items():
            if k not in skip: s.quad(m, *[P(x * hx, y * hy, z * hz) for x, y, z in q])
    def bar(s, m, a, b, t, t2=None):
        """square bar from a to b"""
        a = np.array(a, float); b = np.array(b, float); d = b - a; L = np.linalg.norm(d)
        if L < 1e-5: return
        d /= L; up = np.array([0, 0, 1.]) if abs(d[2]) < .95 else np.array([1., 0, 0])
        x = np.cross(d, up); x /= np.linalg.norm(x); y = np.cross(x, d); h = t / 2; h2 = (t2 or t) / 2
        c = [a - x * h - y * h2, a + x * h - y * h2, a + x * h + y * h2, a - x * h + y * h2]; e = [p + d * L for p in c]
        T = lambda p: tuple(p)
        for i in range(4):
            j = (i + 1) % 4; s.quad(m, T(c[j]), T(c[i]), T(e[i]), T(e[j]))
        s.quad(m, *map(T, c)); s.quad(m, *map(T, reversed(e)))
    def cyl(s, m, c, r, z0, z1, n=16, r2=None, cap=True, bottom=False):
        r2 = r if r2 is None else r2; a = [2 * math.pi * i / n for i in range(n + 1)]; per = 2 * math.pi * r
        for i in range(n):
            p = [(c[0] + r * math.cos(a[i]), c[1] + r * math.sin(a[i]), z0), (c[0] + r * math.cos(a[i + 1]), c[1] + r * math.sin(a[i + 1]), z0),
                 (c[0] + r2 * math.cos(a[i + 1]), c[1] + r2 * math.sin(a[i + 1]), z1), (c[0] + r2 * math.cos(a[i]), c[1] + r2 * math.sin(a[i]), z1)]
            u0, u1 = per * i / n, per * (i + 1) / n
            s.face(m, p, [(u0, z0), (u1, z0), (u1, z1), (u0, z1)], True)
        if cap: s.face(m, [(c[0] + r2 * math.cos(t), c[1] + r2 * math.sin(t), z1) for t in a[:-1]])
        if bottom: s.face(m, [(c[0] + r * math.cos(t), c[1] + r * math.sin(t), z0) for t in reversed(a[:-1])])
    def blob(s, m, c, r, seed=0, n=2, rough=.18, squash=1):
        """a lumpy ball (shrub cores, boulders, coconuts)"""
        rr = random.Random(seed * 7919 + 13); ph = [rr.uniform(0, 6.28) for _ in range(6)]; N, M = 5 + n * 2, 7 + n * 3
        def P(i, j):
            th = math.pi * i / N; f = 2 * math.pi * (j % M) / M
            d = (math.sin(th) * math.cos(f), math.sin(th) * math.sin(f), math.cos(th))
            k = 1 + rough * (math.sin(3 * d[0] + ph[0]) + math.sin(4 * d[1] + ph[1]) + math.sin(3 * d[2] + ph[2]) + .6 * math.sin(7 * d[0] + 5 * d[1] + ph[3])) / 2
            return (c[0] + d[0] * r * k, c[1] + d[1] * r * k, c[2] + d[2] * r * k * squash)
        for i in range(N):
            for j in range(M):
                a, b_, c_, d = P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)
                if i == 0: s.face(m, [a, b_, c_], None, True)
                elif i == N - 1: s.face(m, [a, b_, d], None, True)
                else: s.face(m, [a, b_, c_, d], None, True)
    def poly(s, m, pts, z0, z1, top=None, sidesmooth=False, bottom=True):
        """extruded outline (counterclockwise list of x, y)"""
        n = len(pts); u = 0
        for i in range(n):
            a, b = pts[i], pts[(i + 1) % n]; L = math.dist(a, b)
            s.face(m, [(a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), (a[0], a[1], z1)], [(u, z0), (u + L, z0), (u + L, z1), (u, z1)], sidesmooth); u += L
        s.face(top or m, [(p[0], p[1], z1) for p in pts])
        if bottom: s.face(m, [(p[0], p[1], z0) for p in reversed(pts)])
    # ---- walls ----
    def wall(s, a, b, z0, z1, m, ops=(), inner="Stucco#EFEAE0", t=.22, frame="Metal#2A2B2E", caps=True):
        """Wall from a to b (x, y), outside on the right hand side as you go a to b.
        ops: (kind, u0, u1, v0, v1[, nx, ny]) in metres along the wall and up from z0."""
        L = math.dist(a, b); ux, uy = (b[0] - a[0]) / L, (b[1] - a[1]) / L; nx, ny = uy, -ux
        H = z1 - z0
        def P(u, v, d=0): return (a[0] + ux * u + nx * d, a[1] + uy * u + ny * d, z0 + v)
        def F(mat, u0, u1, v0, v1, d, out=True):
            if u1 - u0 < 1e-4 or v1 - v0 < 1e-4: return
            q = [P(u0, v0, d), P(u1, v0, d), P(u1, v1, d), P(u0, v1, d)]
            s.quad(mat, *(q if out else q[::-1]))
        ops = [o for o in ops]
        us = sorted({0, L, *[max(0, min(L, x)) for o in ops for x in (o[1], o[2])]})
        for i in range(len(us) - 1):
            u0, u1 = us[i], us[i + 1]; mid = (u0 + u1) / 2
            holes = sorted([(o[3], o[4]) for o in ops if o[1] < mid < o[2]]); v = 0
            for h0, h1 in holes + [(H, H)]:
                F(m, u0, u1, v, h0, 0); F(inner, u0, u1, v, h0, -t, False); v = max(v, h1)
        F_ = lambda q: s.quad(m, *q)
        F_([P(0, H, 0), P(L, H, 0), P(L, H, -t), P(0, H, -t)])
        if caps:
            F_([P(0, 0, -t), P(0, 0, 0), P(0, H, 0), P(0, H, -t)]); F_([P(L, 0, 0), P(L, 0, -t), P(L, H, -t), P(L, H, 0)])
        for o in ops:
            k, u0, u1, v0, v1 = o[:5]; nxp = o[5] if len(o) > 5 else 1; nyp = o[6] if len(o) > 6 else 1
            F_([P(u0, v0, 0), P(u0, v0, -t), P(u0, v1, -t), P(u0, v1, 0)][::-1]); F_([P(u1, v0, 0), P(u1, v0, -t), P(u1, v1, -t), P(u1, v1, 0)])
            F_([P(u0, v0, 0), P(u1, v0, 0), P(u1, v0, -t), P(u0, v0, -t)]); F_([P(u0, v1, 0), P(u1, v1, 0), P(u1, v1, -t), P(u0, v1, -t)][::-1])
            s.opening(P, k, u0, u1, v0, v1, nxp, nyp, frame, t)
    def lbox(s, P, m, u0, u1, v0, v1, d0, d1):
        """box in wall space (u along, v up, d out)"""
        c = lambda u, v, d: P(u, v, d)
        s.quad(m, c(u0, v0, d1), c(u1, v0, d1), c(u1, v1, d1), c(u0, v1, d1)); s.quad(m, c(u1, v0, d0), c(u0, v0, d0), c(u0, v1, d0), c(u1, v1, d0))
        s.quad(m, c(u0, v0, d0), c(u0, v0, d1), c(u0, v1, d1), c(u0, v1, d0)); s.quad(m, c(u1, v0, d1), c(u1, v0, d0), c(u1, v1, d0), c(u1, v1, d1))
        s.quad(m, c(u0, v1, d1), c(u1, v1, d1), c(u1, v1, d0), c(u0, v1, d0)); s.quad(m, c(u0, v0, d0), c(u1, v0, d0), c(u1, v0, d1), c(u0, v0, d1))
    def opening(s, P, k, u0, u1, v0, v1, nx, ny, fr, t):
        f = .07; D0, D1 = -t * .75, -t * .3; mid = (D0 + D1) / 2; W = u1 - u0; H = v1 - v0
        if k in ("win", "slide", "trim"):
            f = .06 if k != "slide" else .05
            for (a, b, c, d) in ((u0, u1, v0, v0 + f), (u0, u1, v1 - f, v1), (u0, u0 + f, v0 + f, v1 - f), (u1 - f, u1, v0 + f, v1 - f)): s.lbox(P, fr, a, b, c, d, D0, D1)
            for i in range(1, nx):
                x = u0 + W * i / nx; s.lbox(P, fr, x - f / 2, x + f / 2, v0 + f, v1 - f, D0, D1)
            for j in range(1, ny):
                y = v0 + H * j / ny; s.lbox(P, fr, u0 + f, u1 - f, y - f / 2, y + f / 2, D0, D1)
            s.quad(GLASS, P(u0 + f, v0 + f, mid), P(u1 - f, v0 + f, mid), P(u1 - f, v1 - f, mid), P(u0 + f, v1 - f, mid))
            if k == "trim":      # painted casing and a sill
                w = .11; T = s.trim
                for (a, b, c, d) in ((u0 - w, u0, v0, v1), (u1, u1 + w, v0, v1), (u0 - w * 1.4, u1 + w * 1.4, v1, v1 + w * 1.3)): s.lbox(P, T, a, b, c, d, -.01, .035)
                s.lbox(P, T, u0 - w * 1.4, u1 + w * 1.4, v0 - .08, v0, -.01, .08)
        elif k == "door":
            m = s.door
            s.lbox(P, fr, u0, u0 + f, v0, v1, D0, D1); s.lbox(P, fr, u1 - f, u1, v0, v1, D0, D1); s.lbox(P, fr, u0, u1, v1 - f, v1, D0, D1)
            s.lbox(P, m, u0 + f, u1 - f, v0, v1 - f, D0 + .02, D1 - .02)
            s.lbox(P, "Metal#C9A86A", u1 - f - .16, u1 - f - .12, v0 + .7, v0 + 1.7, D1 - .02, D1 + .05)
            for i in range(1, 4): s.lbox(P, fr, u0 + f + .12, u1 - f - .3, v0 + H * i / 4 - .012, v0 + H * i / 4 + .012, D1 - .03, D1 - .012)
        elif k == "garage":
            m = s.garage; n = 5; hh = H / n
            for i in range(n): s.lbox(P, m, u0 + .03, u1 - .03, v0 + i * hh + .015, v0 + (i + 1) * hh - .015, D0, D1 - (.0 if i % 2 else .0))
            s.quad("Plain#202124", P(u0, v0, D0 + .03), P(u1, v0, D0 + .03), P(u1, v1, D0 + .03), P(u0, v1, D0 + .03))
            if nx > 1:
                for i in range(nx): s.lbox(P, GLASS.replace("Glass", "Gloss"), u0 + W * (i + .12) / nx, u0 + W * (i + .88) / nx, v0 + 3 * hh + .08, v0 + 4 * hh - .08, D1 - .02, D1 + .012)
        elif k == "arch":        # square opening closed at the top corners into an arch; open (no glass)
            r = W / 2; cy = v1 - r; N = 10
            for side in (0, 1):
                for i in range(N // 2 * 2):
                    a0 = math.pi * i / (N // 2 * 2); a1 = math.pi * (i + 1) / (N // 2 * 2)
                    x0, x1 = u0 + r - r * math.cos(a0), u0 + r - r * math.cos(a1); y0, y1 = cy + r * math.sin(a0), cy + r * math.sin(a1)
                    if side == 0:
                        s.quad(s.wallm, P(x0, y0, 0), P(x1, y1, 0), P(x1, v1, 0), P(x0, v1, 0)); s.quad(s.wallm, P(x1, y1, -t), P(x0, y0, -t), P(x0, v1, -t), P(x1, v1, -t))
                        s.quad(s.wallm, P(x0, y0, -t), P(x1, y1, -t), P(x1, y1, 0), P(x0, y0, 0))
            if ny > 1: s.quad(GLASS, P(u0, v0, -t * .6), P(u1, v0, -t * .6), P(u1, v1, -t * .6), P(u0, v1, -t * .6)); s.lbox(P, fr, u0 + W / 2 - .03, u0 + W / 2 + .03, v0, v1, -t * .7, -t * .4); s.lbox(P, fr, u0, u1, cy - .03, cy + .03, -t * .7, -t * .4)
    trim = "Plain#F7F5EF"; door = "WoodV#7A4A2B"; garage = "Wood#8A5B38"; wallm = "Stucco#F4F1EA"
    def room(s, x0, x1, y0, y1, z0, z1, m, S=(), E=(), N=(), W=(), inner="Stucco#EFEAE0", floor="Wood#B98F62", frame="Metal#2A2B2E", ceil=True, t=.22, skip=""):
        """four walls (openings measured from the left as seen from outside), a floor and a ceiling"""
        kw = dict(inner=inner, frame=frame, t=t, caps=False)
        if "S" not in skip: s.wall((x0, y0), (x1, y0), z0, z1, m, S, **kw)
        if "E" not in skip: s.wall((x1, y0), (x1, y1), z0, z1, m, E, **kw)
        if "N" not in skip: s.wall((x1, y1), (x0, y1), z0, z1, m, N, **kw)
        if "W" not in skip: s.wall((x0, y1), (x0, y0), z0, z1, m, W, **kw)
        if floor: s.quad(floor, (x0 + .02, y0 + .02, z0 + .02), (x1 - .02, y0 + .02, z0 + .02), (x1 - .02, y1 - .02, z0 + .02), (x0 + .02, y1 - .02, z0 + .02))
        if ceil: s.quad("Stucco#F7F4EC", (x0, y1, z1 - .02), (x1, y1, z1 - .02), (x1, y0, z1 - .02), (x0, y0, z1 - .02))
    # ---- roofs ----
    def flat(s, x0, x1, y0, y1, z, m, over=.6, th=.28, soffit=None, gravel="Sand#CFCabf".upper().replace("SAND", "Sand")):
        x0 -= over; x1 += over; y0 -= over; y1 += over
        s.box(m, x0, x1, y0, y1, z, z + th, skip="TB")
        s.quad(soffit or m, (x0, y1, z), (x1, y1, z), (x1, y0, z), (x0, y0, z))
        e = .16
        for (a, b, c, d) in ((x0, x1, y0, y0 + e), (x0, x1, y1 - e, y1), (x0, x0 + e, y0 + e, y1 - e), (x1 - e, x1, y0 + e, y1 - e)): s.quad(m, (a, c, z + th), (b, c, z + th), (b, d, z + th), (a, d, z + th))
        s.quad(gravel, (x0 + e, y0 + e, z + th - .04), (x1 - e, y0 + e, z + th - .04), (x1 - e, y1 - e, z + th - .04), (x0 + e, y1 - e, z + th - .04))
    def slope(s, m, a, b, c, d, th=.14, edge=None):
        """a roof plane a b (eave) c d (ridge), with thickness; UVs run up the slope"""
        a, b, c, d = [np.array(p, float) for p in (a, b, c, d)]; e = (b - a) / np.linalg.norm(b - a)
        n = np.cross(b - a, d - a); n /= np.linalg.norm(n); up = np.cross(n, e)
        uv = lambda p: (float(np.dot(p - a, e)), float(np.dot(p - a, up)))
        s.face(m, [tuple(a), tuple(b), tuple(c), tuple(d)], [uv(a), uv(b), uv(c), uv(d)])
        E = edge or m; o = n * th; q = [a, b, c, d]
        s.face(E, [tuple(p - o) for p in reversed(q)])
        for i in range(4):
            j = (i + 1) % 4; s.quad(E, tuple(q[i] - o), tuple(q[j] - o), tuple(q[j]), tuple(q[i]))
    def gable(s, x0, x1, y0, y1, z, rise, m, wallm, axis="x", over=.45, edge="Plain#F7F5EF"):
        if axis == "x":
            ym = (y0 + y1) / 2; k = rise / (ym - y0); dz = over * k
            s.slope(m, (x0 - over, y0 - over, z - dz), (x1 + over, y0 - over, z - dz), (x1 + over, ym, z + rise), (x0 - over, ym, z + rise), edge=edge)
            s.slope(m, (x1 + over, y1 + over, z - dz), (x0 - over, y1 + over, z - dz), (x0 - over, ym, z + rise), (x1 + over, ym, z + rise), edge=edge)
            s.face(wallm, [(x0, y1, z), (x0, y0, z), (x0, ym, z + rise - .1)]); s.face(wallm, [(x1, y0, z), (x1, y1, z), (x1, ym, z + rise - .1)])
            s.box(m, x0 - over, x1 + over, ym - .12, ym + .12, z + rise - .04, z + rise + .06)
        else:
            xm = (x0 + x1) / 2; k = rise / (xm - x0); dz = over * k
            s.slope(m, (x0 - over, y1 + over, z - dz), (x0 - over, y0 - over, z - dz), (xm, y0 - over, z + rise), (xm, y1 + over, z + rise), edge=edge)
            s.slope(m, (x1 + over, y0 - over, z - dz), (x1 + over, y1 + over, z - dz), (xm, y1 + over, z + rise), (xm, y0 - over, z + rise), edge=edge)
            s.face(wallm, [(x0, y0, z), (x1, y0, z), (xm, y0, z + rise - .1)]); s.face(wallm, [(x1, y1, z), (x0, y1, z), (xm, y1, z + rise - .1)])
            s.box(m, xm - .12, xm + .12, y0 - over, y1 + over, z + rise - .04, z + rise + .06)
    def hip(s, x0, x1, y0, y1, z, rise, m, over=.6, edge="Wood#6B4630"):
        x0 -= over; x1 += over; y0 -= over; y1 += over; w, d = x1 - x0, y1 - y0; i = min(w, d) / 2
        if w >= d: p, q = (x0 + i, (y0 + y1) / 2, z + rise), (x1 - i, (y0 + y1) / 2, z + rise)
        else: p, q = ((x0 + x1) / 2, y0 + i, z + rise), ((x0 + x1) / 2, y1 - i, z + rise)
        c = [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)]
        def pl(pts):
            pts = [np.array(t, float) for t in pts]; e = (pts[1] - pts[0]); e /= np.linalg.norm(e); n = np.cross(pts[1] - pts[0], pts[-1] - pts[0]); n /= np.linalg.norm(n); u = np.cross(n, e)
            s.face(m, [tuple(t) for t in pts], [(float(np.dot(t - pts[0], e)), float(np.dot(t - pts[0], u))) for t in pts])
        if w >= d: pl([c[0], c[1], q, p]); pl([c[1], c[2], q]); pl([c[2], c[3], p, q]); pl([c[3], c[0], p])
        else: pl([c[0], c[1], p]); pl([c[1], c[2], q, p]); pl([c[2], c[3], q]); pl([c[3], c[0], p, q])
        s.box(edge, x0, x1, y0, y1, z - .16, z + .01, skip="T")
        for a, b in ((c[0], p), (c[1], q if w >= d else p), (c[2], q), (c[3], p if w >= d else q), (p, q)): s.bar(m, a, b, .2, .16)
        n = int(w / .8)
        for j in range(n):          # rafter tails
            x = x0 + (j + .5) * w / n
            for y, dy in ((y0, .35), (y1, -.35)): s.box(edge, x - .05, x + .05, y, y + dy, z - .28, z - .14)
    # ---- outdoor parts ----
    def rail(s, a, b, z, kind="glass", h=1.05, m="Metal#C8CBCF"):
        L = math.dist(a, b); n = max(1, round(L / 1.5)); ux, uy = (b[0] - a[0]) / L, (b[1] - a[1]) / L
        if kind == "glass":
            s.bar(m, (a[0], a[1], z + h), (b[0], b[1], z + h), .05); s.bar(m, (a[0], a[1], z + .06), (b[0], b[1], z + .06), .06)
            for i in range(n):
                g = .03; p = (a[0] + ux * (L * i / n + g), a[1] + uy * (L * i / n + g)); q = (a[0] + ux * (L * (i + 1) / n - g), a[1] + uy * (L * (i + 1) / n - g))
                s.quad(RAIL, (p[0], p[1], z + .08), (q[0], q[1], z + .08), (q[0], q[1], z + h - .03), (p[0], p[1], z + h - .03))
        elif kind == "cable":
            s.bar(m, (a[0], a[1], z + h), (b[0], b[1], z + h), .07, .05)
            for i in range(n + 1): s.bar(m, (a[0] + ux * L * i / n, a[1] + uy * L * i / n, z), (a[0] + ux * L * i / n, a[1] + uy * L * i / n, z + h), .05)
            for k in range(1, 6): s.bar("Metal#B9BDC2", (a[0], a[1], z + h * k / 6), (b[0], b[1], z + h * k / 6), .018)
        else:                        # painted pickets / wrought iron
            t = .035 if kind == "picket" else .022
            s.bar(m, (a[0], a[1], z + h), (b[0], b[1], z + h), .09 if kind == "picket" else .05, .05); s.bar(m, (a[0], a[1], z + .1), (b[0], b[1], z + .1), .05, .04)
            for i in range(n + 1): s.bar(m, (a[0] + ux * L * i / n, a[1] + uy * L * i / n, z), (a[0] + ux * L * i / n, a[1] + uy * L * i / n, z + h + (.08 if kind == "picket" else 0)), .09 if kind == "picket" else .04)
            k = int(L / .16)
            for i in range(1, k): s.bar(m, (a[0] + ux * L * i / k, a[1] + uy * L * i / k, z + .1), (a[0] + ux * L * i / k, a[1] + uy * L * i / k, z + h), t)
    def deck(s, x0, x1, y0, y1, z, m="Deck#A98A66", fascia="Wood#7C5C40", th=.3):
        s.box(m, x0, x1, y0, y1, z - .06, z, skip="B"); s.box(fascia, x0 + .06, x1 - .06, y0 + .06, y1 - .06, z - th, z - .06, skip="T")
    def pilings(s, x0, x1, y0, y1, z, nx, ny, m="Wood#6B563F", t=.34, brace=True):
        X = [x0 + (x1 - x0) * i / (nx - 1) for i in range(nx)]; Y = [y0 + (y1 - y0) * i / (ny - 1) for i in range(ny)]
        for x in X:
            for y in Y: s.cyl(m, (x, y), t / 2, -1.2, z, 9, cap=False)
        for y in Y: s.box(m, x0 - .3, x1 + .3, y - .13, y + .13, z - .34, z)
        if brace:
            for i in range(nx - 1):
                if i % 2 == 0: s.bar(m, (X[i], Y[0], .3), (X[i + 1], Y[0], z - .3), .09, .2); s.bar(m, (X[i + 1], Y[0] + .1, .3), (X[i], Y[0] + .1, z - .3), .09, .2)
    def stairs(s, x0, x1, y0, z0, z1, dy, m="Deck#A98A66", side="Wood#7C5C40", rail=None):
        """steps from (y0, z1) going down along dy (+1 north / -1 south) to z0"""
        n = max(2, round((z1 - z0) / .18)); h = (z1 - z0) / n; g = .3
        for i in range(n):
            y = y0 + dy * g * i; z = z1 - h * (i + 1)
            s.box(m, x0, x1, y, y + dy * (g + .03), z - .02, z + .05); 
        for x in (x0 + .04, x1 - .04): s.bar(side, (x, y0, z1 - .12), (x, y0 + dy * g * n, z0), .08, .26)
        if rail:
            for x in (x0, x1):
                s.bar(rail, (x, y0, z1 + .95), (x, y0 + dy * g * n, z0 + .95), .06); s.bar(rail, (x, y0 + dy * g * n, z0), (x, y0 + dy * g * n, z0 + .95), .07); s.bar(rail, (x, y0, z1), (x, y0, z1 + .95), .07)
        return y0 + dy * g * n
    def pool(s, x0, x1, y0, y1, z, cop="Paver#E7E0D2", rim=.35, tile="Plain#2E93AE"):
        s.box(cop, x0 - rim, x1 + rim, y0 - rim, y0, z - .3, z + .06); s.box(cop, x0 - rim, x1 + rim, y1, y1 + rim, z - .3, z + .06); s.box(cop, x0 - rim, x0, y0, y1, z - .3, z + .06); s.box(cop, x1, x1 + rim, y0, y1, z - .3, z + .06)
        s.quad(tile, (x0, y0, z - .28), (x1, y0, z - .28), (x1, y1, z - .28), (x0, y1, z - .28)); s.quad(WATER, (x0, y0, z - .03), (x1, y0, z - .03), (x1, y1, z - .03), (x0, y1, z - .03))
    def lounger(s, x, y, z, yaw=0, c="Fabric#F3EFE6", fr="Wood#8F6B47"):
        def L(px, py): a = math.radians(yaw); return (x + px * math.cos(a) - py * math.sin(a), y + px * math.sin(a) + py * math.cos(a))
        p = L(0, 0); s.cbox(fr, (p[0], p[1], z + .22), (.66, 1.9, .07), yaw); p = L(0, -.28); s.cbox(c, (p[0], p[1], z + .31), (.6, 1.3, .12), yaw); p = L(0, .62); s.cbox(c, (p[0], p[1], z + .52), (.6, .8, .11), yaw, 38)
        for a, b in ((-.27, -.85), (.27, -.85), (-.27, .75), (.27, .75)): q = L(a, b); s.cbox(fr, (q[0], q[1], z + .1), (.06, .06, .2), yaw)
    def umbrella(s, x, y, z, c="Fabric#F3EFE6", r=1.5, h=2.4):
        s.cyl("Wood#8F6B47", (x, y), .035, z, z + h + .2, 6); n = 8
        for i in range(n):
            a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n; p = (x + r * math.cos(a0), y + r * math.sin(a0), z + h - .25); q = (x + r * math.cos(a1), y + r * math.sin(a1), z + h - .25); t = (x, y, z + h + .25)
            s.face(c, [p, q, t]); s.face(c, [q, p, t]); lo = lambda w: (w[0], w[1], w[2] - .14); s.quad(c, lo(p), lo(q), q, p); s.quad(c, q, lo(q), lo(p), p) if False else s.quad(c, lo(q), lo(p), p, q)
    def sofa(s, x, y, z, w=2.2, yaw=0, c="Fabric#EDE7DA", base="Wood#8F6B47", pil=("Fabric#3F7F95", "Fabric#D9A15B")):
        a = math.radians(yaw)
        def L(px, py, pz): return (x + px * math.cos(a) - py * math.sin(a), y + px * math.sin(a) + py * math.cos(a), z + pz)
        s.cbox(base, L(0, 0, .12), (w, .9, .14), yaw); n = max(1, round(w / .8))
        for i in range(n): s.cbox(c, L(-w / 2 + w * (i + .5) / n, -.05, .31), (w / n - .03, .82, .24), yaw)
        for i in range(n): s.cbox(c, L(-w / 2 + w * (i + .5) / n, .36, .6), (w / n - .03, .2, .46), yaw, -8)
        for sx in (-1, 1): s.cbox(c, L(sx * (w / 2 + .08), 0, .34), (.17, .92, .5), yaw)
        for i, p in enumerate(pil): s.cbox(p, L((-1 if i == 0 else 1) * (w / 2 - .3), .17, .6), (.42, .14, .38), yaw, -18)
    def table(s, x, y, z, w, d, h, m="Wood#9B6E47", leg="Metal#2A2B2E"):
        s.box(m, x - w / 2, x + w / 2, y - d / 2, y + d / 2, z + h - .06, z + h)
        for a in (-1, 1):
            for b in (-1, 1): s.box(leg, x + a * (w / 2 - .06) - .025, x + a * (w / 2 - .06) + .025, y + b * (d / 2 - .06) - .025, y + b * (d / 2 - .06) + .025, z, z + h - .06)
    def chair(s, x, y, z, yaw=0, c="Fabric#D8CFBE", leg="Wood#8F6B47"):
        a = math.radians(yaw); L = lambda px, py, pz: (x + px * math.cos(a) - py * math.sin(a), y + px * math.sin(a) + py * math.cos(a), z + pz)
        s.cbox(c, L(0, 0, .45), (.46, .46, .07), yaw); s.cbox(c, L(0, .22, .72), (.44, .05, .42), yaw, -6)
        for u in (-1, 1):
            for v in (-1, 1): s.cbox(leg, L(u * .19, v * .19, .21), (.04, .04, .42), yaw)
    def dining(s, x, y, z, w=2, d=.95, m="Wood#9B6E47", c="Fabric#D8CFBE", n=3):
        s.table(x, y, z, w, d, .75, m)
        for i in range(n): px = x - w / 2 + w * (i + .5) / n; s.chair(px, y - d / 2 - .22, z, 180, c); s.chair(px, y + d / 2 + .22, z, 0, c)
    def firepit(s, x, y, z, r=.55, m="Concrete#A8A49B"):
        s.cyl(m, (x, y), r, z, z + .38, 18); s.cyl("Plain#2A2522", (x, y), r * .78, z + .3, z + .385, 18)
        for i in range(5): a = i * 1.257; s.cyl("Glow#FF9A3C", (x + .16 * math.cos(a), y + .16 * math.sin(a)), .09, z + .38, z + .62 + .1 * (i % 2), 6, .01)
    def pendant(s, x, y, z, drop=1.0, r=.18): s.cyl("Metal#2A2B2E", (x, y), .012, z - drop, z, 4, cap=False); s.blob(LAMP, (x, y, z - drop - r * .6), r, 0, 1, 0)
    def curtain(s, x0, x1, y, z0, z1, c="Fabric#F4EFE4"):
        n = max(3, int((x1 - x0) / .16)); pts = [(x0 + (x1 - x0) * i / n, y + (.05 if i % 2 else -.05)) for i in range(n + 1)]
        for i in range(n): a, b = pts[i], pts[i + 1]; s.quad(c, (a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), (a[0], a[1], z1)); s.quad(c, (b[0], b[1], z0), (a[0], a[1], z0), (a[0], a[1], z1), (b[0], b[1], z1))
    def bed(s, x, y, z, yaw=0, c="Fabric#F2EEE5", th="Fabric#7A93A0"):
        a = math.radians(yaw); L = lambda px, py, pz: (x + px * math.cos(a) - py * math.sin(a), y + px * math.sin(a) + py * math.cos(a), z + pz)
        s.cbox("Wood#8F6B47", L(0, 0, .16), (1.9, 2.1, .2), yaw); s.cbox(c, L(0, 0, .4), (1.8, 2.05, .28), yaw); s.cbox(th, L(0, -.55, .56), (1.84, .8, .06), yaw); s.cbox("Wood#6E4A30", L(0, 1.08, .65), (2.1, .08, 1.1), yaw)
        for u in (-.45, .45): s.cbox("Fabric#FFFFFF", L(u, .72, .62), (.7, .42, .16), yaw, -12)
    def living(s, x0, x1, y0, y1, z, h, c="Fabric#EDE7DA", art="Plain#2F7C93", rug="Fabric#C9BDA6"):
        """furnishes a room that opens to the south (the ocean): seen through the glass"""
        x = (x0 + x1) / 2; w = x1 - x0; yb = y1 - .3
        s.box(rug, x - min(1.9, w * .3), x + min(1.9, w * .3), y0 + 1.0, y0 + 3.4, z + .02, z + .045)
        s.sofa(x, y0 + 3.1, z + .02, min(2.6, w * .45), 0, c); s.table(x, y0 + 1.75, z + .02, 1.2, .6, .36)
        s.box(art, x - .8, x + .8, yb - .05, yb, z + 1.3, z + 2.3); s.box("Wood#5E4330", x - .86, x + .86, yb - .02, yb + .02, z + 1.24, z + 2.36)
        if w > 6: s.dining(x0 + 1.9, y0 + 2.6, z + .02, 1.8, .9, n=2); s.pendant(x0 + 1.9, y0 + 2.6, z + h - .05, .9)
        s.pendant(x, y0 + 2, z + h - .05, .55, .22); s.curtain(x0 + .35, x0 + .95, y0 + .45, z + .03, z + h - .1); s.curtain(x1 - .95, x1 - .35, y0 + .45, z + .03, z + h - .1)
    def bedroom(s, x0, x1, y0, y1, z, h, th="Fabric#7A93A0"):
        x = (x0 + x1) / 2; s.bed(x, y1 - 1.5, z + .02, 0, th=th)
        for u in (-1.35, 1.35): s.box("Wood#8F6B47", x + u - .25, x + u + .25, y1 - .75, y1 - .3, z + .02, z + .5); s.cyl(LAMP, (x + u, y1 - .52), .14, z + .62, z + .9, 10); s.cyl("Metal#C9A86A", (x + u, y1 - .52), .02, z + .5, z + .62, 5)
        s.curtain(x0 + .35, x0 + 1.0, y0 + .45, z + .03, z + h - .1); s.curtain(x1 - 1.0, x1 - .35, y0 + .45, z + .03, z + h - .1)
    # ---- planting ----
    def leaves(s, c, r, n, m, size=.14, squash=1, up=.3):
        R = s.r
        for _ in range(n):
            f = R.uniform(0, 6.283); w = R.uniform(-.25, 1); q = math.sqrt(max(0, 1 - w * w)); d = np.array([q * math.cos(f), q * math.sin(f), w]); p = np.array(c) + d * r * R.uniform(.86, 1.1) * np.array([1, 1, squash])
            t = np.cross(d, [0, 0, 1.]); t = t / (np.linalg.norm(t) + 1e-6); t = t * math.cos(f * 3) + np.cross(d, t) * math.sin(f * 3); o = d * up + t; o /= np.linalg.norm(o); sd = np.cross(o, d); sd /= np.linalg.norm(sd) + 1e-6; k = size * R.uniform(.7, 1.35)
            a, b, e, g = p - o * k * .2, p + o * k * .5 + sd * k * .32, p + o * k * 1.2, p + o * k * .5 - sd * k * .32
            s.quad(m, *map(tuple, (a, b, e, g)))
    def shrub(s, x, y, z, r=.6, m="#5E8A45", fl=None, sq=.85):
        k = int(x * 31 + y * 17); s.blob("Leaf" + m, (x, y, z + r * sq * .75), r, k, 1, .2, sq); s.leaves((x, y, z + r * sq * .75), r, int(34 * r / .6), "Plain" + m, .17, sq)
        if fl: s.leaves((x, y, z + r * sq * .75), r * 1.04, int(30 * r / .6), "Plain" + fl, .11, sq, .8)
    def hedge(s, x0, x1, y0, y1, z, h, m="#4E7A3C"): s.box("Leaf" + m, x0, x1, y0, y1, z, z + h, skip="B")
    def agave(s, x, y, z, r=.6, m="Plain#7FA08A"):
        for ring, (n, t, l) in enumerate(((9, .35, 1), (7, .8, .9), (5, 1.2, .75))):
            for i in range(n):
                a = 2 * math.pi * i / n + ring * .5; d = np.array([math.cos(a) * math.cos(t), math.sin(a) * math.cos(t), math.sin(t)]); sd = np.array([-math.sin(a), math.cos(a), 0]); o = np.array([x, y, z + .04]); k = r * l
                b = o + d * k * .45; L, R_, T = b + sd * k * .13, b - sd * k * .13, o + d * k
                s.face(m, [tuple(o), tuple(R_), tuple(T)][::1]); s.face(m, [tuple(o), tuple(T), tuple(L)]); s.face(m, [tuple(T), tuple(R_), tuple(o)]); s.face(m, [tuple(L), tuple(T), tuple(o)])
    def grasses(s, x, y, z, r=.5, m="Plain#A9A766"):
        for i in range(26):
            a = s.r.uniform(0, 6.283); l = r * s.r.uniform(.8, 1.5); o = np.array([x + .1 * math.cos(a), y + .1 * math.sin(a), z]); d = np.array([math.cos(a), math.sin(a), 0]); sd = np.array([-d[1], d[0], 0]) * .025; mi = o + d * l * .3 + [0, 0, l * .75]; t = o + d * l * .75 + [0, 0, l * .8]
            s.quad(m, tuple(o - sd), tuple(o + sd), tuple(mi + sd), tuple(mi - sd)); s.quad(m, tuple(o + sd), tuple(o - sd), tuple(mi - sd), tuple(mi + sd)); s.face(m, [tuple(mi - sd), tuple(mi + sd), tuple(t)]); s.face(m, [tuple(mi + sd), tuple(mi - sd), tuple(t)])
    def bougain(s, x0, x1, y, z0, z1, d=.35, m="#C8327E"):
        n = int((x1 - x0) * (z1 - z0) * 1.2) + 2
        for i in range(n): x = s.r.uniform(x0, x1); z = s.r.uniform(z0, z1); r = s.r.uniform(.28, .5); s.blob("Leaf#4F7B3B", (x, y, z), r * .8, i, 0, .2, .9); s.leaves((x, y, z), r, 24, "Plain" + m, .16, .95, .7)
    def planter(s, x0, x1, y0, y1, z, h=.5, m="Concrete#BDB8AD", kind="mix"):
        s.box(m, x0, x1, y0, y1, z, z + h); w = max(x1 - x0, y1 - y0); n = max(1, int(w / .7)); lx = x1 - x0 > y1 - y0
        for i in range(n):
            t = (i + .5) / n; x = x0 + (x1 - x0) * (t if lx else .5); y = y0 + (y1 - y0) * (.5 if lx else t); k = i % 3
            if kind == "agave" or k == 0: s.agave(x, y, z + h, .45)
            elif k == 1: s.grasses(x, y, z + h, .45)
            else: s.shrub(x, y, z + h - .1, .32)
    def palm(s, x, y, z, h=7.5, seed=0, lean=.6):
        r = random.Random(seed); a = r.uniform(0, 6.283); dx, dy = math.cos(a) * lean, math.sin(a) * lean; n = 9; pr = None; m = "Wood#9A8468"
        P = lambda t: (x + dx * t * t, y + dy * t * t, z + h * t)
        for i in range(n):
            p, q = P(i / n), P((i + 1) / n); r0 = .2 - .075 * i / n + (.06 if i == 0 else 0); r1 = .2 - .075 * (i + 1) / n
            for j in range(8):
                f0, f1 = j * math.pi / 4, (j + 1) * math.pi / 4
                s.face(m, [(p[0] + r0 * math.cos(f0), p[1] + r0 * math.sin(f0), p[2]), (p[0] + r0 * math.cos(f1), p[1] + r0 * math.sin(f1), p[2]), (q[0] + r1 * math.cos(f1), q[1] + r1 * math.sin(f1), q[2]), (q[0] + r1 * math.cos(f0), q[1] + r1 * math.sin(f0), q[2])], [(p[2], j * .2), (p[2], j * .2 + .2), (q[2], j * .2 + .2), (q[2], j * .2)], True)
        T = np.array(P(1)); s.blob("Wood#8A6A48", tuple(T + [0, 0, -.1]), .26, 1, 0, .1)
        for i in range(17):
            az = i * 2.39996; el = .95 - i * .085; L = r.uniform(2.3, 2.9); d = np.array([math.cos(az), math.sin(az), 0]); sd = np.array([-d[1], d[0], 0]); K = 9; g = "Plain#5C8F3F" if i % 3 else "Plain#76A24C"
            if i > 14: g = "Plain#A99A5B"
            pts = []; p = T.copy(); e = el
            for k in range(K + 1): pts.append(p.copy()); p = p + (d * math.cos(e) + np.array([0, 0, math.sin(e)])) * L / K; e -= .21
            for k in range(K):
                a_, b_ = pts[k], pts[k + 1]; w = .62 * math.sin(math.pi * min(1, (k + 1.2) / (K + 1.2))) + .06; f = (b_ - a_)
                for sg in (-1, 1):
                    for hh in (0, .5):
                        o = a_ + f * hh; tip = o + sd * sg * w + f * 1.0 + np.array([0, 0, -.32 * w - .05]); w0 = f * .42
                        s.face(g, [tuple(o), tuple(o + w0), tuple(tip)][::sg]); s.face(g, [tuple(o), tuple(tip), tuple(o + w0)][::sg])
    # ---- far shell ----
    def shell(s, m, x0, x1, y0, y1, z0, z1): s.far.append((m, x0, x1, y0, y1, z0, z1))

DEFAULT = B.palm
