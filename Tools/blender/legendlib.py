"""Smooth car bodies for the Legends dealership (carlib.py builds the boxier everyday cars).

A car is a spec dict of side-view and plan-view curves. The body is a dense loft through those
curves, the greenhouse is a second loft with the windows cut out of a thin shell, and every
detail (lamps, grilles, seams, stripes, badges) is a flat outline projected onto the real
surface, so it always sits flush. Front faces +X, Z up, ground z=0, meters.

Curves are lists of (x, value), front or rear first, smoothed without overshoot:
  top   body height along the centre line      sh    shoulder height (where the side turns over)
  wid   half width                             bot   underside height
Shape: tuck, low (upper/lower side tuck), rs (shoulder radius), p (2 round .. 5 boxy), crown.
  ff / rf  fender bulge (extra width, extra height, length) over the front / rear wheels.
cab: x0 cowl, x1 header, xm highest point, x2 rear header, x3 rear glass base, z (highest), z1, z2,
     hb belt half width, hr roof half width, bow, win=dict(a=front offset, end=(x top, x bottom), pillars=[x])
details: list of (kind, ...) calls, see DETAILS at the bottom.
"""
import bpy, bmesh, math, os
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import carlib as C
from carlib import box, cyl, hull, slab, mesh_obj, join, set_active, MATS, mat, hex3


# LITE=1 builds the same car with a coarser mesh, for traffic and parked cars
LITE = bool(os.environ.get("LITE"))


# ---------------------------------------------------------------- curves
def curve(pts):
    """Monotone cubic through points: smooth, never overshoots."""
    P = sorted(pts)
    xs = np.array([p[0] for p in P], float); ys = np.array([p[1] for p in P], float)
    if len(xs) == 1:
        return lambda x: float(ys[0])
    h = np.diff(xs); d = np.diff(ys) / h
    m = np.zeros(len(xs)); m[0] = d[0]; m[-1] = d[-1]
    for i in range(1, len(xs) - 1):
        if d[i - 1] * d[i] > 0:
            w1 = 2 * h[i] + h[i - 1]; w2 = h[i] + 2 * h[i - 1]
            m[i] = (w1 + w2) / (w1 / d[i - 1] + w2 / d[i])
    def f(x):
        if x <= xs[0]: return float(ys[0])
        if x >= xs[-1]: return float(ys[-1])
        i = int(np.searchsorted(xs, x) - 1); i = max(0, min(i, len(h) - 1))
        t = (x - xs[i]) / h[i]
        return float((1 + 2 * t) * (1 - t) ** 2 * ys[i] + t * (1 - t) ** 2 * h[i] * m[i] + t * t * (3 - 2 * t) * ys[i + 1] + t * t * (t - 1) * h[i] * m[i + 1])
    return f


class Car:
    def __init__(self, s):
        self.s = s
        self.top, self.sh, self.wid, self.bot = (curve(s[k]) for k in ("top", "sh", "wid", "bot"))
        self.fx = max(p[0] for p in s["top"]); self.rx = min(p[0] for p in s["top"])
        self.wx = s["wheels"]["x"]; self.WR = s["wheels"]["r"]
        w = s["wheels"]; w.setdefault("arch", self.WR + .042)
        self.inner = [max(.50, self.width(x) - wd - .07) for x, wd in zip(self.wx, (w["width"], w.get("width2", w["width"])))]
        # raise a fender that is lower than its own wheel opening
        for key, x, inn in (("ff", self.wx[0], self.inner[0]), ("rf", self.wx[1], self.inner[1])):
            need = self.WR + .01 + w["arch"] + .022
            for _ in range(40):
                W = self.width(x)
                if min([z for y, z in self.half(x)[12:] if inn - .02 <= y <= W * .86] or [9]) >= need: break
                b = s.get(key, (0, 0, .42)); s[key] = (b[0], b[1] + .005, b[2])
            else: print("LOW FENDER", key)

    def bump(self, x):
        dw = dh = 0
        for key, wx in (("ff", self.wx[0]), ("rf", self.wx[1])):
            b = self.s.get(key)
            if b:
                g = math.exp(-((x - wx) / b[2]) ** 2)
                dw += b[0] * g; dh += b[1] * g
        return dw, dh

    def width(self, x):
        return self.wid(x) + self.bump(x)[0]

    def half(self, x):
        """Half cross-section, bottom centre round to top centre: (y, z)."""
        s = self.s
        w, zb, zs, zt = self.wid(x), self.bot(x), self.sh(x), self.top(x)
        dw, dh = self.bump(x)
        w += dw
        tuck, low, rs, p, crown = s.get("tuck", .05), s.get("low", .05), s.get("rs", .14), s.get("p", 2.4), s.get("crown", .03)
        zs = min(zs, zt - crown - 0.01)
        pts = [(0, zb), (w * .5, zb), (w - low - .06, zb), (w - low, zb + .035)]
        z0 = zb + .035; mid = s.get("belly", .5)
        for k in range(1, 9):
            t = k / 8
            y = w - low * ((mid - t) / mid) ** 2 if t < mid else w - tuck * ((t - mid) / (1 - mid)) ** 2
            pts.append((y, z0 + (zs - z0) * t))
        ys = w - tuck; ye = ys - rs; ze = zt - crown
        for k in range(1, 7):
            a = k / 6 * math.pi / 2
            pts.append((ye + rs * math.cos(a) ** (2 / p), zs + (ze - zs) * math.sin(a) ** (2 / p)))
        for k in range(1, 9):
            y = ye * (1 - k / 8)
            pts.append((y, zt - crown * (y / ye) ** 2))
        if dh:
            yf, sy = s.get("fy", .78) * w, s.get("fs", .17)
            pts = [(y, z + (dh * math.exp(-((y - yf) / sy) ** 2) * min(1, max(0, (z - zs + .10) / .12)) if z > zs - .10 else 0)) for y, z in pts]
        return pts


def smooth_sharp(o, angle):
    o.data.shade_smooth()
    o.data.set_sharp_from_angle(angle=math.radians(angle))


def loft(name, rings, mats, cap=True, closed=True):
    bm = bmesh.new()
    R = [[bm.verts.new(p) for p in r] for r in rings]
    n = len(R[0])
    for a, b in zip(R, R[1:]):
        for j in range(n if closed else n - 1):
            k = (j + 1) % n
            bm.faces.new((a[j], a[k], b[k], b[j]))
    if cap:
        bm.faces.new(list(reversed(R[0]))); bm.faces.new(R[-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=2e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_obj(name, bm, mats)


def _area(o): return sum(p.area for p in o.data.polygons)


def boolean(o, cutter, op):
    """Exact boolean that checks its own work: a cut that eats the part is retried with the cutter nudged a hair."""
    before = o.data.copy(); a0 = _area(o)
    for k in range(7):
        m = o.modifiers.new("b", 'BOOLEAN')
        m.object = cutter; m.operation = op; m.solver = 'EXACT' if k % 2 == 0 else 'FLOAT'
        try: m.material_mode = 'TRANSFER'
        except Exception: pass
        set_active(o)
        bpy.ops.object.modifier_apply(modifier=m.name)
        a1 = _area(o)
        if (op == 'INTERSECT' and .004 < a1 < a0 * .8) or (op == 'DIFFERENCE' and a0 * .55 < a1 < a0 * 2.2): break
        o.data = before.copy()
        cutter.location.x += .0013 * (k + 1); cutter.location.z += .0007 * (1 if k % 2 else -1) * (k + 1)
        bpy.context.view_layer.update()
    else: print("ERROR boolean gave up:", o.name, op, round(a0, 2), round(a1, 2))


def keep_normals(o, src):
    m = o.modifiers.new("n", 'DATA_TRANSFER')
    m.object = src; m.use_loop_data = True; m.data_types_loops = {'CUSTOM_NORMAL'}; m.loop_mapping = 'NEAREST_POLYNOR'
    m.use_max_distance = True; m.max_distance = 0.004
    set_active(o)
    bpy.ops.object.modifier_apply(modifier=m.name)


# ---------------------------------------------------------------- body + greenhouse
def build_body(c):
    s = c.s
    r = s.get("nose_r", .09), s.get("tail_r", .07)
    xs = []
    L = c.fx - c.rx
    nx = 24 if LITE else 64
    for i in range(1, nx):
        xs.append(c.rx + L * i / nx)
    rings = []
    def ring(x, shrink=0, at=None):
        h = c.half(x)
        zc = (h[0][1] + h[-1][1]) / 2
        W = max(p[0] for p in h); H = (h[-1][1] - h[0][1]) / 2
        shrink = min(shrink, shrink / max(r) * H * .82)      # thin tails must not fold inside out
        out = [(max(0, y - shrink * y / W), zc + (z - zc) * (1 - shrink / H)) for y, z in h]
        X = x if at is None else at
        nb = s.get("nose_bow", .16) if x > 0 else s.get("tail_bow", .08)
        end = c.fx if x > 0 else c.rx
        k = max(0, 1 - abs(x - end) / .75)
        sg = 1 if x > 0 else -1
        def px(y): return X - sg * nb * k * (y / W) ** 2.5
        return [(px(y), y, z) for y, z in out] + [(px(y), -y, z) for y, z in reversed(out[1:-1])]
    for k in range(6):     # rounded tail
        a = k / 6 * math.pi / 2
        rings.append(ring(c.rx + r[1] * (1 - math.cos(a)), r[1] * (1 - math.sin(a)) * .9))
    rings += [ring(x) for x in xs if c.rx + r[1] < x < c.fx - r[0]]
    for k in range(6):     # rounded nose
        a = (5 - k) / 6 * math.pi / 2
        rings.append(ring(c.fx - r[0] * (1 - math.cos(a)), r[0] * (1 - math.sin(a)) * .9))
    # close both ends with rings that shrink to a point and keep the bow, so bumpers stay smooth
    def cap(rg, sg):
        W = max(abs(p[1]) for p in rg); x0 = max(p[0] * sg for p in rg) * sg
        zc = (min(p[2] for p in rg) + max(p[2] for p in rg)) / 2
        nb = max(abs(p[0] - x0) for p in rg)       # the bow this last ring really has, so the cap meets it without a fold
        out = []
        for q in ((.90, .72, .5, .25, 0) if LITE else (.96, .91, .85, .78, .70, .60, .48, .34, .18, 0)):
            out.append([(x0 - sg * nb * (abs(y) * q / W) ** 2.5, y * q, zc + (z - zc) * q) for _, y, z in rg])
        return out
    rings = list(reversed(cap(rings[0], -1))) + rings + cap(rings[-1], 1)
    body = loft("Shell", rings, ["Paint", "Trim"], cap=False)
    smooth_sharp(body, s.get("sharp", 38))
    whole = body.copy(); whole.data = body.data.copy(); C.link(whole); whole.name = "Whole"
    ar = s["wheels"].get("arch", c.WR + .055)
    for wx, inn in zip(c.wx, c.inner):
        for side in (1, -1):
            k = cyl("cut", ar, 1.0, (wx, side * (inn + .5), c.WR + .01), "Trim", verts=48)
            boolean(body, k, 'DIFFERENCE')
            bpy.data.objects.remove(k)
    keep_normals(body, whole)
    return body, whole


def roofline(c):
    k = c.s["cab"]
    z0, z3 = c.top(k["x0"]) - .03, c.top(k["x3"]) - .03
    pts = [(k["x0"], z0), (k["x1"], k.get("z1", k["z"] - .04)), (k["xm"], k["z"]), (k["x2"], k.get("z2", k["z"] - .04)), (k["x3"], z3)] + list(k.get("more", []))
    # straight glass: add points along windshield and rear glass so only the roof corners round off
    a = k.get("glass_curve", .035)
    for (xa, za), (xb, zb) in ((pts[0], pts[1]), (pts[4], pts[3])):
        for t in (.35, .7):
            pts.append((xa + (xb - xa) * t, za + (zb - za) * t + a * math.sin(t * math.pi)))
    return curve(pts)


def open_screen(c):
    """Roadsters: just a windshield in a frame."""
    k = c.s["cab"]
    xb, xt, zt = k["x0"], k["x1"], k["z"]
    c.zr = lambda x: zt
    zb = c.top(xb) - .015
    def P(t, u, d=0):       # t bottom to top, u -1..1 across
        w = k["hb"] + (k["hr"] - k["hb"]) * t
        x = xb + (xt - xb) * t - k.get("bow", .14) * abs(u) ** 2 - d
        zlow = min(zb, (c.surf0(x, u * w) or zb) - .015)
        return (x, u * w, zlow + (zt - .03 * u * u - zlow) * t)
    n, m = 14, 5
    bm = bmesh.new()
    G = [[[bm.verts.new(P(j / m, -1 + 2 * i / n, d)) for i in range(n + 1)] for j in range(m + 1)] for d in (0, .008)]
    for d in (0, 1):
        for j in range(m):
            for i in range(n):
                q = (G[d][j][i], G[d][j][i + 1], G[d][j + 1][i + 1], G[d][j + 1][i])
                bm.faces.new(q if d == 0 else q[::-1])
    glass = mesh_obj("GlassPane", bm, ["Glass"]); glass.data.shade_smooth()
    path = [P(j / 4, -1) for j in range(5)] + [P(1, -1 + 2 * i / 12) for i in range(1, 12)] + [P(1 - j / 4, 1) for j in range(5)]
    e = .013
    ring = lambda p: [(p[0] + a, p[1] + b, p[2] + g) for a, b, g in ((e, e, 0), (e, -e, e), (-e * 1.6, -e, e), (-e * 1.6, e, 0))]
    frame = loft("WindFrame", [ring(p) for p in path], [c.s.get("frame_m", "Trim")])
    whole = glass.copy(); whole.data = glass.data.copy(); C.link(whole)
    return frame, whole


def build_cabin(c):
    if c.s.get("open"): return open_screen(c)
    s = c.s; k = s["cab"]
    zr = roofline(c)
    c.zr = zr
    zmax = k["z"]
    hb, hr, bow = k["hb"], k["hr"], k.get("bow", .14)
    hb2 = k.get("hb2", hb)          # belt half width at the back
    x0, x3 = k["x0"], k["x3"]
    def belt(x): return min(c.top(x) - .035, c.sh(x) + .02) - k.get("sink", .02)
    def hw(x, z):
        t = (x0 - x) / (x0 - x3)
        b = hb + (hb2 - hb) * t
        u = max(0, min(1, (z - c.top(x)) / max(.01, zmax - c.top(x))))
        return b + (hr - b) * u ** 1.12
    def rings(inset):
        out = []
        N = 15 if LITE else 44
        xa, xb = x0, x3
        if inset:       # the inner shells stop short of the ends and hang lower, so no faces touch
            while zr(xa) - inset - belt(xa) < .035 and xa > xb: xa -= .004
            while zr(xb) - inset - belt(xb) < .035 and xb < xa: xb += .004
        X = [xa + (xb - xa) * i / N for i in range(N + 1)]
        if k.get("dense"):      # upright glass: enough rings on the steep ends to give it a smooth face
            X = sorted(set(X + [xa + (k["x1"] - xa) * i / 7 for i in range(1, 8)] + [xb + (k["x2"] - xb) * i / 7 for i in range(1, 8)]), reverse=True)
            X = [x for i, x in enumerate(X) if i == 0 or X[i - 1] - x > .004 or x == xb]
        N = len(X) - 1
        for i, x in enumerate(X):
            z = zr(x) - inset
            zb = belt(x) - inset * 2.5
            r = min(k.get("rr", .10), max(.004, (z - zb) * .45))
            W = hw(x, z) - inset
            half = []
            for j in range(7):
                zz = zb + (z - r - zb) * j / 6
                half.append((hw(x, zz) - inset if inset else hw(x, zz), zz))
            ybase = half[-1][0]
            for j in range(1, 6):
                a = j / 5 * math.pi / 2
                half.append((ybase - r * 1.3 * (1 - math.cos(a)), z - r + r * math.sin(a) - .012))
            ye = half[-1][0]
            for j in range(1, 7):
                y = ye * (1 - j / 6)
                half.append((y, z - .012 * (y / ye) ** 2))
            half = [(max(0, y - (.04 if i == 0 else 0)), zz) for i, (y, zz) in enumerate(half)]
            f = max(0, 1 - (x0 - x) / (x0 - k["x1"] + .25)); g = max(0, 1 - (x - x3) / (k["x2"] - x3 + .2))
            def px(y): return x - bow * f * (abs(y) / hb) ** 2 + k.get("bow2", .08) * g * (abs(y) / hb) ** 2
            out.append([(px(y), y, zz) for y, zz in half] + [(px(y), -y, zz) for y, zz in reversed(half[:-1])])
        return out
    solid = loft("Cabin", rings(0), [s.get("roof_m", "Paint"), "Trim"])
    smooth_sharp(solid, 40)
    whole = solid.copy(); whole.data = solid.data.copy(); C.link(whole); whole.name = "WholeCab"
    inner = loft("CabIn", rings(.028), ["Trim"])
    boolean(solid, inner, 'DIFFERENCE'); bpy.data.objects.remove(inner)
    glass = loft("GlassOut", rings(.010), ["Glass"])
    gin = loft("GlassIn", rings(.016), ["Glass"])
    smooth_sharp(glass, 40)
    gw = glass.copy(); gw.data = glass.data.copy(); C.link(gw)
    boolean(glass, gin, 'DIFFERENCE'); bpy.data.objects.remove(gin)
    cutters = []
    def prism(poly, axis, lo, hi):
        bm = bmesh.new()
        def P(a, b, d): return (a, d, b) if axis == 'Y' else (d, a, b)
        A = [bm.verts.new(P(a, b, lo)) for a, b in poly]; B = [bm.verts.new(P(a, b, hi)) for a, b in poly]
        n = len(poly)
        bm.faces.new(A); bm.faces.new(list(reversed(B)))
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((A[i], B[i], B[j], A[j]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        cutters.append(mesh_obj("cutter", bm, ["Trim"]))
    rail = k.get("rail", .062)
    xm0 = (k["x1"] + k["x2"]) / 2
    # windshield and rear glass, seen from the front / back
    def screen(xb, xt, lo, hi, side_in=.055):
        zb0, zt0 = zr(xb) + .03, zr(xt) - .012
        zb0 = c.top(xb) + .025
        P = []
        for t in (0, .33, .66, 1):
            z = zb0 + (zt0 - zb0) * t
            x = xb + (xt - xb) * t
            P.append((hw(x, z) - side_in - .015 * t, z))
        poly = P + [(-y, z) for y, z in reversed(P)]
        prism(poly, 'X', lo, hi)
    if not k.get("no_front"):
        screen(x0, k["x1"] + k.get("header", .05), k["x1"] - .10, x0 + .4)
    if not s.get("open") and not k.get("no_rear"):
        screen(x3 + k.get("rear_up", 0), k["x2"] - k.get("header2", .05), x3 - .4, k["x2"] + k.get("rear_in", .02), k.get("rear_side", .07))
    # side windows follow the roofline
    w = k["win"]
    if not s.get("open"):
        def sidepoly(xa_t, xa_b, xb_t, xb_b):
            lo = lambda x: c.top(x) + w.get("lift", .015)
            P = [(xa_b, lo(xa_b))]
            for i in range(13):
                x = xa_t + (xb_t - xa_t) * i / 12
                P.append((x, max(lo(x) + .02, zr(x) - rail)))
            P += [(xb_b, lo(xb_b))]
            m = 6
            for i in range(1, m):
                x = xb_b + (xa_b - xb_b) * i / m
                P.append((x, lo(x)))
            return P
        a = w.get("a", .13)
        start_b = x0 - a - bow * .8
        # where the rail line meets the belt at the front: walk back until there's room for glass
        x = start_b
        while zr(x) - rail < c.top(x) + .05 and x > x3: x -= .01
        start_t = x
        edges = [(start_t, min(start_b, start_t + .05))] + [(p, p) for p in w.get("pillars", [])] + [w["end"]]
        pw = w.get("pw", .045) / 2
        for i in range(len(edges) - 1):
            (t0, b0), (t1, b1) = edges[i], edges[i + 1]
            if i: t0, b0 = t0 - pw, b0 - pw
            if i + 1 < len(edges) - 1: t1, b1 = t1 + pw, b1 + pw
            P = sidepoly(t0, b0, t1, b1)
            prism(P, 'Y', .30, 1.4); prism([(a_, b_) for a_, b_ in P], 'Y', -1.4, -.30)
    allcut = join("cutters", cutters) if len(cutters) > 1 else cutters[0]
    pieces = []
    # cut one at a time (they may overlap at the corners)
    bpy.ops.object.select_all(action='DESELECT'); set_active(allcut)
    bpy.ops.mesh.separate(type='LOOSE')
    parts = [o for o in bpy.context.scene.objects if o.name.startswith("cutters")]
    for o in parts:
        g = glass.copy(); g.data = glass.data.copy(); C.link(g); g.name = "GlassPane"
        boolean(g, o, 'INTERSECT')
        g.data.materials.clear(); g.data.materials.append(MATS["Glass"])
        keep_normals(g, gw)
        pieces.append(g)
        boolean(solid, o, 'DIFFERENCE')
        bpy.data.objects.remove(o)
    bpy.data.objects.remove(glass); bpy.data.objects.remove(gw)
    if s.get("open"):
        k0 = slab("chop", k["x1"] - 3, k["x1"] - .035, -2, 2, 0, 3, "Trim")
        boolean(solid, k0, 'DIFFERENCE'); bpy.data.objects.remove(k0)
    keep_normals(solid, whole)
    return solid, whole


# ---------------------------------------------------------------- projected details
class Surface:
    def __init__(self, objs):
        self.trees = [BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get()) for o in objs]

    def hit(self, plane, a, b, side=1):
        """plane F/R: (y,z); S: (x,z) on +-y; T: (x,y) from above."""
        if plane == 'F': o, d = Vector((6, a, b)), Vector((-1, 0, 0))
        elif plane == 'R': o, d = Vector((-6, a, b)), Vector((1, 0, 0))
        elif plane == 'S': o, d = Vector((a, 6 * side, b)), Vector((0, -side, 0))
        else: o, d = Vector((a, b, 6)), Vector((0, 0, -1))
        best = None
        for t in self.trees:
            loc, n, _, dist = t.ray_cast(o, d)
            if loc is not None and (best is None or dist < best[2]):
                best = (loc, n if n.dot(d) < 0 else -n, dist)
        return best, d


def project(c, name, bm, plane, side, m, lift, depth):
    """Drop every vertex of a flat mesh (its x,y hold the 2D outline) on the car, then thicken it."""
    surf = c.surf
    if lift >= .06 and plane in 'FR' and getattr(c, "on_bumper", None): surf, lift = c.on_bumper, .006      # meant for the bumper: lie on it, wherever it is
    # split any edge the car bulges through, so flat pieces follow the curve
    ax = {'F': 0, 'R': 0, 'S': 1, 'T': 2}[plane]
    for _ in range(3):
        memo = {}
        def at(co):
            k = (round(co.x, 4), round(co.y, 4))
            if k not in memo: memo[k] = surf.hit(plane, co.x, co.y, side)[0]
            return memo[k]
        bad = []
        for e in bm.edges:
            a, b = e.verts
            if (a.co - b.co).length < .02: continue
            h = at(a.co), at(b.co), at((a.co + b.co) / 2)
            if all(h) and .002 + lift * .3 < abs(h[2][0][ax] - (h[0][0][ax] + h[1][0][ax]) / 2) < .08: bad.append(e)
        if not bad: break
        bmesh.ops.subdivide_edges(bm, edges=bad, cuts=1)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bm.verts.ensure_lookup_table()
    hits = []
    for v in bm.verts:
        h, d = surf.hit(plane, v.co.x, v.co.y, side)
        hits.append(h)
    known = [(v.co.copy(), h) for v, h in zip(bm.verts, hits) if h]
    if not known:
        bm.free(); return None
    base = []
    for v, h in zip(list(bm.verts), hits):
        if h is None:     # off the edge of the car: borrow the depth of the nearest point that landed
            q, near = min(known, key=lambda k: (k[0] - v.co).length)
            loc = near[0].copy(); n = near[1]
            if plane in 'FR': loc.y, loc.z = v.co.x, v.co.y
            elif plane == 'S': loc.x, loc.z = v.co.x, v.co.y
            else: loc.x, loc.y = v.co.x, v.co.y
            h = (loc, n, 0)
        base.append((h[0] + h[1] * lift, h[1]))
    for v, (p, n) in zip(bm.verts, base):
        v.co = p
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    out = sum((f.normal * f.calc_area() for f in bm.faces), Vector())
    if out.dot(d) > 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    # skirt around the outline so the piece reads as solid
    edge = [e for e in bm.edges if e.is_boundary]
    ex = bmesh.ops.extrude_edge_only(bm, edges=edge)
    for v in [g for g in ex["geom"] if isinstance(g, bmesh.types.BMVert)]:
        v.co += d * depth
    o = mesh_obj(name, bm, [m])
    o.data.shade_smooth(); o.data.set_sharp_from_angle(angle=math.radians(42))
    return o


def patch(c, plane, poly, m, mirror=True, lift=.004, depth=.02, grid=.05, name="Patch"):
    out = []
    if LITE: grid *= 2
    for side in ((1, -1) if mirror else (1,)):
        bm = bmesh.new()
        pts = poly if (side == 1 or plane == 'S') else ([(-a, b) for a, b in poly] if plane in 'FR' else [(a, -b) for a, b in poly])
        f = bm.faces.new([bm.verts.new((a, b, 0)) for a, b in pts])
        for ax in (0, 1):
            lo, hi = min(p[ax] for p in pts), max(p[ax] for p in pts)
            n = int((hi - lo) / grid)
            for i in range(1, n + 1):
                co = Vector((0, 0, 0)); co[ax] = lo + (hi - lo) * i / (n + 1)
                no = Vector((0, 0, 0)); no[ax] = 1
                bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        o = project(c, f"{name}_{side}", bm, plane, side, m, lift, depth)
        if o: out.append(o)
    return out


def ribbon(c, plane, path, w, m="Trim", mirror=True, lift=.003, depth=.012, step=.05, name="Ribbon", closed=False):
    """A strip of width w along a 2D path."""
    if LITE: step *= 2
    P = [Vector((a, b)) for a, b in path]
    Q = [P[0]]
    for a, b in zip(P, P[1:]):
        n = max(1, int((b - a).length / step))
        Q += [a + (b - a) * i / n for i in range(1, n + 1)]
    for side in ((1, -1) if mirror else (1,)):
        bm = bmesh.new(); prev = None
        for i, q in enumerate(Q):
            t = (Q[min(i + 1, len(Q) - 1)] - Q[max(i - 1, 0)]).normalized()
            n = Vector((-t.y, t.x)) * w / 2
            ab = [q + n, q - n]
            if side == -1 and plane in 'FR': ab = [Vector((-v.x, v.y)) for v in ab]
            if side == -1 and plane == 'T': ab = [Vector((v.x, -v.y)) for v in ab]
            cur = [bm.verts.new((v.x, v.y, 0)) for v in ab]
            if prev: bm.faces.new((prev[0], prev[1], cur[1], cur[0]))
            prev = cur
        project(c, f"{name}_{side}", bm, plane, side, m, lift, depth)


def rrect(y0, y1, z0, z1, r=.02, n=3):
    r = min(r, abs(y1 - y0) / 2 - 1e-4, abs(z1 - z0) / 2 - 1e-4)
    P = []
    for cx, cz, a0 in ((y1 - r, z1 - r, 0), (y0 + r, z1 - r, 90), (y0 + r, z0 + r, 180), (y1 - r, z0 + r, 270)):
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            P.append((cx + r * math.cos(a), cz + r * math.sin(a)))
    return P


def circle(y, z, r, n=20):
    return [(y + r * math.cos(2 * math.pi * i / n), z + r * math.sin(2 * math.pi * i / n)) for i in range(n)]


def lamp(c, plane, y, z, r, m="HeadLens", ring="Chrome", out=.012, deep=.05, mirror=True, inner=None):
    """A round lamp that lies in the slope of the bodywork, so no edge of it sinks in."""
    d = 1 if plane == 'F' else -1
    for side in ((1, -1) if mirror else (1,)):
        h, _ = c.surf.hit(plane, side * y, z)
        if h is None: continue
        ax = (h[1].normalized() * .8 + Vector((d, 0, 0)) * .2).normalized()
        def disc(name, rad, back, front, mt, n):
            bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=rad, radius2=rad, depth=front - back)
            o = mesh_obj(name, bm, [mt]); smooth_sharp(o, 40)
            o.matrix_world = Matrix.Translation(h[0] + ax * (front + back) / 2) @ ax.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        f = out + .010
        n = 18 if LITE else 28
        if ring: disc(f"LampRing_{side}", r * 1.17, -deep * .6, f - .004, ring, n)
        disc(f"Lamp_{side}", r, -deep * .6, f, m, n)
        if inner: disc(f"LampIn_{side}", r * .42, 0, f + .003, inner, 16)


def mesh_fill(c, plane, poly, m="Carbon", dz=.03, dy=None, mirror=True, lift=.010, w=.007):
    """Horizontal (and vertical) bars across a grille outline."""
    zs = [p[1] for p in poly]
    def span(v, ax):
        hits = []
        n = len(poly)
        for i in range(n):
            a, b = poly[i], poly[(i + 1) % n]
            if (a[ax] - v) * (b[ax] - v) < 0:
                t = (v - a[ax]) / (b[ax] - a[ax]); hits.append(a[1 - ax] + (b[1 - ax] - a[1 - ax]) * t)
        return (min(hits), max(hits)) if len(hits) >= 2 else None
    z = min(zs) + dz * .7
    while z < max(zs) - .006:
        q = span(z, 1)
        if q and q[1] - q[0] > .03: ribbon(c, plane, [(q[0] + .008, z), (q[1] - .008, z)], w, m, mirror, lift, .008, .12, "Bar")
        z += dz
    if dy:
        y = min(p[0] for p in poly) + dy * .7
        while y < max(p[0] for p in poly):
            q = span(y, 0)
            if q and q[1] - q[0] > .03: ribbon(c, plane, [(y, q[0] + .008), (y, q[1] - .008)], w * .86, m, mirror, lift, .008, .12, "BarV")
            y += dy


def text(c, plane, s, a, b, h, m="Chrome", side=1, lift=.004):
    cu = bpy.data.curves.new("txt", 'FONT'); cu.body = s; cu.size = h; cu.extrude = .003; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'
    cu.resolution_u = 2; cu.space_character = 1.12
    o = C.link(bpy.data.objects.new("Text", cu))
    set_active(o); bpy.ops.object.convert(target='MESH'); o = bpy.context.view_layer.objects.active
    o.data.materials.clear(); o.data.materials.append(MATS[m])
    hit, _ = c.surf.hit(plane, a, b, side)
    if hit is None: bpy.data.objects.remove(o); return
    n = hit[1]
    right = {'R': Vector((0, -1, 0)), 'F': Vector((0, 1, 0)), 'S': Vector((-side, 0, 0))}[plane]
    up = n.cross(right).normalized(); right = up.cross(n).normalized()
    M = Matrix((right, up, n)).transposed().to_4x4(); M.translation = hit[0] + n * lift
    o.matrix_world = M
    o.name = "Badge"


def exhaust(c, ys, z, r=.045, m="Chrome", x=None, slant=0):
    for y in ys:
        for side in ((1, -1) if y else (1,)):
            h, _ = c.surf.hit('R', side * y, max(z, c.bot(c.rx) + .03))
            X = x if x is not None else (h[0].x if h else c.rx)
            cyl("Tip", r, .20, (X + .055, side * y, z), m, axis='X', verts=20)
            cyl("TipIn", r * .78, .204, (X + .055, side * y, z), "Trim", axis='X', verts=20)


def wing(c, x, h, w, chord=.28, m="Carbon", posts=.55, end=.16, swan=False, tilt=-8, post_m="Trim", y_end=None, post_x=0):
    """A wing: blade over the deck at x, h above it."""
    deck = c.top(x)
    prof = [(.5, 0), (.36, .10), (0, .13), (-.36, .08), (-.5, .01), (-.36, .02), (0, .02), (.36, -.03)]
    rings = []
    for i in range(9):
        y = -w + 2 * w * i / 8
        rings.append([(px * chord, y, pz * chord) for px, pz in prof])
    b = loft("WingBlade", rings, [m]); smooth_sharp(b, 40)
    b.location = (x, 0, deck + h); b.rotation_euler = (0, math.radians(-tilt * -1), 0)
    if end:
        for side in (1, -1): box("WingEnd", (chord * 1.15, .012, end), (x, side * (w + .006), deck + h - end * .1), m, bevel=.004)
    if posts:
        for side in (1, -1):
            y = side * w * posts
            hd = c.surf.hit('T', x + post_x, y)[0]
            z0 = (hd[0].z if hd else deck) - .02
            top = deck + h + (.05 if swan else 0)
            hull("WingPost", [(x + post_x + dx, y + dy, z0) for dx in (-.07, .07) for dy in (-.01, .01)] + [(x + dx, y + dy, top) for dx in (-.05, .05) for dy in (-.01, .01)], post_m)


def ducktail(c, x0, x1, w, h, m="Paint", sweep=.10):
    """A lip spoiler growing out of the deck between x0 (front) and x1 (trailing edge)."""
    R = []
    for i in range(13):
        y = -w + 2 * w * i / 12
        u = abs(y) / w; sw = sweep * u ** 2; f = 1 - .75 * u ** 4
        za = c.surf.hit('T', x0 + sw, y)[0]; zb = c.surf.hit('T', x1 + sw + .03, y)[0]
        za = za[0].z if za else c.top(x0); zb = zb[0].z if zb else za - .02
        R.append([(x0 + sw, y, za - .015), (x0 + sw - (x0 - x1) * .5, y, (za + zb) / 2 + h * .35 * f), (x1 + sw, y, zb + h * f), (x1 + sw - .012, y, zb + h * f - .018), (x1 + sw + .05, y, zb - .02)])
    o = loft("Lip", R, [m]); smooth_sharp(o, 40)


def splitter(c, out=.05, z=None, m="Carbon", back=.30, w=None):
    """A flat blade under the nose that follows its shape in plan."""
    z = z if z is not None else c.bot(c.fx) - .012
    P = []
    for i in range(17):
        t = -1 + 2 * i / 16
        W = w or c.width(c.fx - .25) - .02
        y = t * W
        h, _ = c.surf.hit('F', y, c.bot(c.fx) + .06)
        x = (h[0].x if h else c.fx - .3) + out * (1 - .5 * t * t)
        P.append((x, y))
    P = [(c.fx - back - .25, -P[-1][1])] + P + [(c.fx - back - .25, P[-1][1])]
    bm = bmesh.new()
    A = [bm.verts.new((x, y, z)) for x, y in P]; B = [bm.verts.new((x, y, z + .018)) for x, y in P]
    bm.faces.new(A); bm.faces.new(list(reversed(B)))
    for i in range(len(P)):
        j = (i + 1) % len(P); bm.faces.new((A[i], B[i], B[j], A[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh_obj("Splitter", bm, [m])


def diffuser(c, w=.55, fins=6, z=None, m="Carbon", out=.03):
    z = z if z is not None else c.bot(c.rx) - .04
    slab("Diffuser", c.rx - out, c.rx + .32, -w, w, z, z + .02, m)
    for i in range(fins):
        y = -w + 2 * w * i / (fins - 1)
        slab("DiffFin", c.rx - out, c.rx + .28, y - .006, y + .006, z - .05, z + .06, m)


def bumper_bar(c, front, z, h=.10, out=.05, m="Chrome", w=None, wrap=.35, thick=.03):
    """A separate bumper blade that follows the nose or tail in plan."""
    pl = 'F' if front else 'R'; d = 1 if front else -1
    end = c.fx if front else c.rx
    W = w or c.width(end - d * .22)
    rows = []
    N = 18
    for i in range(N + 1):
        y = -W + 2 * W * i / N
        hh, _ = c.surf.hit(pl, y * .985, z)
        x = (hh[0].x if hh else end - d * wrap) + d * out
        if abs(hh[0].x - end if hh else 9) > wrap: x = end - d * wrap + d * out
        rows.append([(x - d * thick, y, z - h / 2), (x, y, z - h * .36), (x + d * .012, y, z), (x, y, z + h * .36), (x - d * thick, y, z + h / 2)])
    o = loft("BumperBar", rows, [m]); smooth_sharp(o, 45)


def vents(c, plane, a0, a1, b0, b1, n, m="HeadBezel", vertical=False, mirror=True, w=.012, slant=0):
    for i in range(n):
        t = (i + .5) / n
        if vertical:
            a = a0 + (a1 - a0) * t; ribbon(c, plane, [(a, b0), (a + slant, b1)], w, m, mirror, .004, .01, .06, "Vent")
        else:
            b = b0 + (b1 - b0) * t; ribbon(c, plane, [(a0, b), (a1, b + slant)], w, m, mirror, .004, .01, .06, "Vent")


def scoop(c, x0, x1, hw, h, m="Paint", mouth="F", y=0):
    """A raised hood or roof scoop, open at the front (F) or back (R)."""
    R = []
    for i in range(9):
        t = i / 8; x = x0 + (x1 - x0) * t
        g = (min(1, t / .12) ** .5 * (1 - t ** 2.5)) if mouth == 'F' else (min(1, (1 - t) / .1) ** .5 * t ** 1.3 if mouth == 'R' else math.sin(math.pi * t) ** .6)
        row = []
        for j in range(9):
            u = -1 + j / 4
            zz = c.surf.hit('T', x, y + u * hw)[0]
            z = zz[0].z if zz else c.top(x)
            row.append((x, y + u * hw, z - .01 + (h * g + .01) * (1 - abs(u) ** 4)))
        R.append(row)
    o = loft("Scoop", R, [m], cap=False, closed=False)
    bm = bmesh.new(); bm.from_mesh(o.data)
    if sum(f.normal.z for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free()
    smooth_sharp(o, 45)
    if mouth in 'FR':
        x = x0 - (.045 if mouth == 'F' else 0) if mouth == 'F' else x1 + .035
        z = c.top(x)
        d = 1 if mouth == 'F' else -1
        hull("ScoopMouth", [(x + d * dx, y + s * hw * .82, z + zz) for dx in (0, .018) for s in (1, -1) for zz in (.012, h * .86)], "HeadBezel")


def mirrors(c, x, m="Paint", z=None, out=.13, kind="modern"):
    for side in (1, -1):
        h = c.surf.hit('S', x, c.top(x) - .04, side)[0]
        y = abs(h[0].y) if h else c.width(x)
        z0 = c.top(x) + .02 if z is None else z
        if kind == "bullet":
            cyl("Mirror", .055, .10, (x, side * (y - .02), z0 + .09), m, axis='X', verts=20, r2=.03)
            cyl("MirrorStalk", .010, .10, (x, side * (y - .03), z0 + .03), "Chrome", axis='Z', verts=8)
        else:
            box("MirrorStalk", (.05, out + .06, .02), (x, side * (y - .03 + out * .3), z0 + .045), "Trim")
            o = box("Mirror", (.10, .16, .095), (x - .01, side * (y + out * .75), z0 + .085), m, bevel=.028); smooth_sharp(o, 50)
            box("MirrorGlass", (.004, .13, .07), (x - .062, side * (y + out * .75), z0 + .085), "Chrome")


def seams(c):
    """Doors, hood and trunk lines, handles, arch lips, sills and the cabin floor."""
    s = c.s; k = s["cab"]
    d = s.get("door")
    if d:
        for a, b in (d if isinstance(d[0], (tuple, list)) else [d]):   # (front x, rear x)
            zb = c.bot((a + b) / 2) + .10
            za, zc = c.top(a) - .03, c.top(b) - .03
            ribbon(c, 'S', [(a, za), (a + .015, (za + zb) / 2), (a, zb + .04), (a - .04, zb), (b + .10, zb), (b + .02, zb + .06), (b, zc - .15), (b, zc)], .008, "HeadBezel", step=.04, name="DoorSeam", lift=.0015)
            hz = s.get("handle_z", c.sh(b) - .02)
            if s.get("handle", True):
                ribbon(c, 'S', [(b + .07, hz), (b + .20, hz)], .022, s.get("handle_m", "Trim"), lift=.010, name="Handle")
    if s.get("hood_seam", True):
        x0, x1 = s.get("hood", (c.fx - .16, k["x0"] + .02))
        f = s.get("hood_w", .78)
        path = [(x1, c.width(x1) * f), ((x0 + x1) / 2, c.width((x0 + x1) / 2) * f), (x0 + .02, c.width(x0) * f * .97), (x0, c.width(x0) * f * .9), (x0 + .01, 0)]
        ribbon(c, 'T', path, .008, "HeadBezel", lift=.0015, name="HoodSeam", step=.06)
    t = s.get("trunk")
    if t:   # (front x, rear x, half width)
        ribbon(c, 'T', [(t[0], t[2]), (t[1] + .03, t[2]), (t[1], t[2] - .03), (t[1], 0)], .008, "HeadBezel", lift=.0015, name="TrunkSeam", step=.06)
    ar = s["wheels"].get("arch", c.WR + .055)
    lw = s.get("lip", .022)
    for wx in c.wx:
        zc = c.WR + .01
        path = []
        for i in range(25):
            a = math.radians(-14 + 208 * i / 24)
            z = zc + math.sin(a) * (ar + lw / 2)
            if z > c.bot(wx) + .02: path.append((wx + math.cos(a) * (ar + lw / 2 - .006), z))
        ribbon(c, 'S', path, lw, s.get("lip_m", "Paint"), lift=s.get("lip_out", .007), depth=.03, step=.2, name="ArchLip")
    # dark floor of the cabin, seen through the glass
    F = []
    for i in range(9):
        x = k["x0"] - .10 + (k["x3"] + .10 - k["x0"] + .10) * i / 8
        F.append((x, k["hb"] - .07))
    F += [(x, -y) for x, y in reversed(F)]
    keep = c.surf; c.surf = c.body_surf
    if not s.get("tub"): patch(c, 'T', F, "Interior", mirror=False, lift=.004, name="CabinFloor", grid=.12)
    c.surf = keep
    for i, yy in enumerate((.22, -.30)):
        h = c.surf.hit('T', k["x0"] - .05, yy)[0]
        if h: ribbon(c, 'T', [(k["x0"] - .02, yy + .30), (k["x0"] - .06, yy - .22)], .014, "Trim", mirror=False, lift=.012, name="Wiper")


# ---------------------------------------------------------------- wheels
RIMS = {}
def rim(f): RIMS[f.__name__] = f; return f

def _spoke(parts, a, pts, zin, zout, thick=.03, m="Rim"):
    """One spoke: outline pts (radius, sideways) with height going from zin at the hub to zout at the lip."""
    bm = bmesh.new()
    R = max(p[0] for p in pts); r0 = min(p[0] for p in pts)
    zf = lambda r: zin + (zout - zin) * ((r - r0) / (R - r0)) ** 1.4
    T = [bm.verts.new((r, y, zf(r))) for r, y in pts]; B = [bm.verts.new((r, y * 1.25, zf(r) - thick)) for r, y in pts]
    n = len(pts)
    bm.faces.new(T); bm.faces.new(list(reversed(B)))
    for i in range(n):
        j = (i + 1) % n; bm.faces.new((T[i], B[i], B[j], T[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(a, 3, 'Z'))
    parts.append(mesh_obj("sp", bm, [m]))

def bar(w0, w1, off=0, r0=.10, r1=.97, lean=0):
    return [(r0, off - w0 / 2), (r1, off + lean - w1 / 2), (r1, off + lean + w1 / 2), (r0, off + w0 / 2)]

# designs: list of (angle, outline) for a rim of radius 1; z is depth in rim radii
@rim
def te37(): return [(i * math.pi / 3, bar(.24, .20)) for i in range(6)], .10, .02            # six fat spokes
@rim
def ce28(): return [(i * math.pi / 5, bar(.09, .10)) for i in range(10)], .06, .02
@rim
def bbs(): return [(i * math.pi / 8 + e, bar(.035, .035, lean=l, r0=.22)) for i in range(16) for l, e in ((.19, 0), (-.19, 0))], .02, .0   # cross lace
@rim
def rpf1(): return [(i * math.pi / 3 + e, bar(.07, .09, lean=l)) for i in range(6) for l, e in ((.09, .0), (-.09, .0))], .05, .02
@rim
def five(): return [(i * 2 * math.pi / 5, bar(.34, .22)) for i in range(5)], .04, .02            # five wide
@rim
def split5(): return [(i * 2 * math.pi / 5 + e, bar(.09, .10, lean=l)) for i in range(5) for l, e in ((.17, 0), (-.17, 0))], .06, .01
@rim
def meister(): return [(i * 2 * math.pi / 3 + e, bar(.11, .11, lean=l, r1=.96)) for i in range(3) for l, e in ((.13, 0), (-.13, 0))], -.10, -.16   # deep dish three
@rim
def star(): return [(i * 2 * math.pi / 5, [(.08, -.16), (.55, -.13), (.97, -.10), (.97, .10), (.55, .13), (.08, .16)]) for i in range(5)], .10, .0
@rim
def torq(): return [(i * 2 * math.pi / 5, [(.1, -.20), (.45, -.15), (.95, -.17), (.95, .17), (.45, .15), (.1, .20)]) for i in range(5)], -.06, -.10   # classic mag
@rim
def turbine(): return [(i * math.pi / 9, bar(.05, .07, lean=.22)) for i in range(18)], .03, .01
@rim
def ten(): return [(i * math.pi / 5 + e, bar(.05, .06, lean=l)) for i in range(10) for l, e in ((.05, 0), (-.05, 0))], .05, .01
@rim
def wire(): return [(i * math.pi / 14, bar(.018, .018, lean=l, r0=.16)) for i in range(28) for l in (.24, -.24)], .10, -.06
@rim
def centerlock(): return [(i * 2 * math.pi / 7 + e, bar(.07, .08, lean=l)) for i in range(7) for l, e in ((.11, 0), (-.11, 0))], .02, .02
@rim
def phonedial(): return "dial", .02, .0
@rim
def blade(): return [(i * 2 * math.pi / 6, [(.1, -.10), (.97, -.02), (.97, .26), (.6, .12), (.1, .10)]) for i in range(6)], .08, .0


def rim_parts(design, rr, width, deep=0.0, detail=36):
    """Rim only (no tire), axis Z, outer face up, hub at z=0. rr = rim radius."""
    parts = []
    zf = width / 2
    spec, zin, zout = RIMS[design]()
    dish = design in ("meister", "torq", "wire")
    back = zf - (.10 if dish else .055)
    n = detail
    def ringband(r0, z0, r1, z1, m):
        bm = bmesh.new()
        A = [bm.verts.new((math.cos(2 * math.pi * i / n) * r0, math.sin(2 * math.pi * i / n) * r0, z0)) for i in range(n)]
        B = [bm.verts.new((math.cos(2 * math.pi * i / n) * r1, math.sin(2 * math.pi * i / n) * r1, z1)) for i in range(n)]
        for i in range(n):
            j = (i + 1) % n; bm.faces.new((A[i], A[j], B[j], B[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        # rings are seen from outside: point them at +Z / inward
        for f in bm.faces:
            f.normal_update()
        if sum(f.normal.z - .5 * (f.normal.x * f.calc_center_median().x + f.normal.y * f.calc_center_median().y) / max(r0, r1) for f in bm.faces) < 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
        parts.append(mesh_obj("band", bm, [m]))
    ringband(rr * 1.02, zf - .004, rr * 1.0, zf + .008, "Rim")
    ringband(rr * 1.0, zf + .008, rr * .93, zf + .004, "Rim")
    ringband(rr * .93, zf + .004, rr * .90, back - .05, "Rim")
    bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, segments=n, radius=rr * .92)
    for v in bm.verts: v.co.z = back - .05
    parts.append(mesh_obj("back", bm, ["Trim"]))
    if spec == "dial":
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=rr * .93, radius2=rr * .62, depth=.03)
        bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, zf - .012)); parts.append(mesh_obj("dish", bm, ["Rim"]))
        for i in range(5):
            a = i * 2 * math.pi / 5
            bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=14, radius1=rr * .15, radius2=rr * .15, depth=.006)
            bmesh.ops.translate(bm, verts=bm.verts, vec=(math.cos(a) * rr * .68, math.sin(a) * rr * .68, zf + .003)); parts.append(mesh_obj("hole", bm, ["Trim"]))
    else:
        for a, pts in spec:
            _spoke(parts, a, [(r * rr, y * rr) for r, y in pts], zf + zin * rr - .012, zf + zout * rr - .010 + (0 if not dish else 0), thick=.028)
    hz = zf + (zin if spec != "dial" else .02) * rr - .012
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=rr * .24, radius2=rr * .20, depth=.045)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, hz - .010)); parts.append(mesh_obj("hub", bm, ["Rim"]))
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=rr * .105, radius2=rr * .09, depth=.02)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, hz + .018)); parts.append(mesh_obj("cap", bm, ["Chrome" if design in ("wire", "centerlock") else "Trim"]))
    for i in range(5):
        a = i * 2 * math.pi / 5 + .3
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=rr * .032, radius2=rr * .032, depth=.012)
        bmesh.ops.translate(bm, verts=bm.verts, vec=(math.cos(a) * rr * .155, math.sin(a) * rr * .155, hz + .016)); parts.append(mesh_obj("nut", bm, ["Chrome"]))
    return parts


def tire(WR, rr, width, letters=None):
    """Tire with a rounded shoulder and an open middle where the rim sits."""
    prof = [(rr * .985, width / 2 - .012), (rr + (WR - rr) * .25, width / 2 + .003), (rr + (WR - rr) * .62, width / 2 + .004), (WR - .016, width / 2 - .012), (WR, width / 2 - .036)]
    prof = prof + [(r, -z) for r, z in reversed(prof)]
    n = 18 if LITE else 36
    bm = bmesh.new()
    R = [[bm.verts.new((math.cos(2 * math.pi * i / n) * r, math.sin(2 * math.pi * i / n) * r, z)) for r, z in prof] for i in range(n)]
    for i in range(n):
        a, b = R[i], R[(i + 1) % n]
        for j in range(len(prof) - 1):
            f = bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
            if letters and j == 1: f.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.faces.ensure_lookup_table()
    f = max(bm.faces, key=lambda f: f.calc_center_median().xy.length)
    if f.normal.xy.dot(f.calc_center_median().xy) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    return mesh_obj("tire", bm, ["Tire", "Accent"])


def wheel(c, name, wx, side):
    w = c.s["wheels"]
    front = wx > 0
    r = w["r"]; width = w.get("width", .25) if front else w.get("width2", w.get("width", .25))
    rr = r * w.get("rim_size", .74)
    parts = [tire(r, rr, width, w.get("letters"))] + rim_parts(w.get("rim", "split5"), rr, width, detail=16 if LITE else 36)
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=rr * .74, radius2=rr * .74, depth=.02)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, width / 2 - .075)); parts.append(mesh_obj("disc", bm, ["Disc"]))
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(rr * .28, rr * .55, .04), verts=bm.verts)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(-rr * .62 if front else rr * .62, 0, width / 2 - .068)); parts.append(mesh_obj("cal", bm, ["Caliper"]))
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=rr * .95, radius2=rr * 1.03, depth=.03)      # closes the wheel to whoever looks under the car
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, -width / 2 + .032)); parts.append(mesh_obj("inner", bm, ["Trim"]))
    o = join(name, parts); o.name = name
    o.rotation_euler = (-side * math.pi / 2, 0, 0)
    y = c.width(wx) - c.s.get("tuck_w", .025) - width / 2 - w.get("in", .0)
    o.location = (wx, side * y, r)
    o.data.shade_smooth(); o.data.set_sharp_from_angle(angle=math.radians(40))
    return o


# ---------------------------------------------------------------- build
def stations(c):
    """carlib-style stations, for its interior and bolt-on kit parts."""
    out = []
    for i in range(13):
        x = c.fx - .02 - (c.fx - c.rx - .04) * i / 12
        out.append((x, c.width(x), c.bot(x), c.sh(x), c.top(x), 0))
    return out


def build(spec, out_blend):
    C.reset(); C.materials(spec)
    mat("Badge", (.9, .9, .92), metal=1, rough=.1)
    c = Car(spec); s = spec; k = s["cab"]
    body, whole = build_body(c)
    c.body = body
    c.body_surf = Surface([whole])
    def top_at(x, y):
        h = c.body_surf.hit('T', x, y)[0]
        return h[0].z if h else None
    c.surf0 = top_at
    cabin, wcab = build_cabin(c)
    c.surf = Surface([whole, wcab])
    if s.get("open"): c.surf = c.body_surf
    seams(c)
    for d in s.get("details", []):
        fn, args = d[0], list(d[1:])
        kw = args.pop() if args and isinstance(args[-1], dict) else {}
        globals()[fn](c, *args, **kw)
    for o in (whole, wcab): bpy.data.objects.remove(o)
    # interior + bolt-ons from the everyday-car library
    cs = dict(s); cs["body"] = stations(c)
    cs["cabin"] = [(k["x0"] - .02, k["hb"], c.top(k["x0"]), k["hb"], c.top(k["x0"])), (k["x3"] + .12, k["hb"], c.top(k["x3"]), k["hb"], c.top(k["x3"]))]
    cs["interior_x"] = s.get("interior_x", (k["x0"] - .12, k["x3"] + .1))
    C.interior(cs)
    if s.get("cockpit") and not LITE: cockpit(c, cs)
    for o in C.scene.objects:      # the dash has to stay under the curved windshield
        if o.name.startswith("Dash"):
            for v in o.data.vertices:
                v.co.y *= (k["hb"] - .12) / max(.01, max(abs(q.co.y) for q in o.data.vertices)) if abs(v.co.y) > k["hb"] - .12 else 1
                v.co.x -= k.get("bow", .14) * .75
        elif o.name.startswith(("Cluster", "Gauge", "Steer")): o.location.x -= .03
    lim = [(o, o.name) for o in C.scene.objects if o.name.startswith(("SeatBack", "SeatStripe"))]
    roof = k["z"] - .10
    for o, _ in lim:          # low roofs: seats must stay under them
        top = max((o.matrix_world @ v.co).z for v in o.data.vertices)
        if top > roof:
            for v in o.data.vertices:
                if v.co.z > 0 or True: v.co.z -= max(0, (top - roof)) if o.name.startswith("SeatBack") else 0
            if o.name.startswith("SeatStripe"): o.location.z -= (top - roof)
    for o in C.scene.objects:
        if o.type == 'MESH' and o.name.startswith(("Tub", "Dash")):
            for v in o.data.vertices:
                lim = c.width(v.co.x) - s.get("tuck", .05) - .13
                v.co.y = max(-lim, min(lim, v.co.y))
    if not s.get("open"):      # nothing inside may poke through the roof or glass
        for o in C.scene.objects:
            if o.type == 'MESH' and o.name.startswith(("Seat", "Steer")):
                bpy.context.view_layer.update()
                M = o.matrix_world; I = M.inverted()
                for v in o.data.vertices:
                    q = M @ v.co
                    lim = (c.zr(q.x) if k["x3"] < q.x < k["x0"] else c.top(q.x)) - .09
                    if q.z > lim: q.z = lim; v.co = I @ q
                    if s.get("narrow"):      # small cars: nor through the side windows
                        u = max(0, min(1, (q.z - c.top(q.x)) / max(.01, k["z"] - c.top(q.x)))); bk = k["hb"] + (k.get("hb2", k["hb"]) - k["hb"]) * max(0, min(1, (k["x0"] - q.x) / (k["x0"] - k["x3"]))); side = bk + (k["hr"] - bk) * u ** 1.12 - .055
                        if abs(q.y) > side: q.y = math.copysign(side, q.y); v.co = I @ q
    else:
        for o in C.scene.objects:
            if o.type == 'MESH' and o.name.startswith("Seat"):
                bpy.context.view_layer.update(); M = o.matrix_world; I = M.inverted()
                for v in o.data.vertices:
                    q = M @ v.co
                    lid = c.top(q.x) + (.24 if s.get("tub") else .13)
                    if q.z > lid: q.z = lid; v.co = I @ q
    for name, wx, side in (("Wheel_FL", c.wx[0], 1), ("Wheel_FR", c.wx[0], -1), ("Wheel_RL", c.wx[1], 1), ("Wheel_RR", c.wx[1], -1)):
        wheel(c, name, wx, side)
    kit = C.kit_parts(cs)
    # where the shop bolts turbos and blowers on (LifeVisibleMods)
    a = bpy.data.objects.new("Anchor_MidEngine" if s.get("mid") else "Anchor_EngineBay", None)
    C.scene.collection.objects.link(a); a.empty_display_size = .1
    ex = s.get("engine_x", c.wx[1] + .12 if s.get("mid") else (c.wx[0] + k["x0"]) / 2 + .06)
    a.location = (ex, 0, c.top(ex))
    for d in s.get("details", []):      # the license plate: the small dark panel in the middle of the tail
        if d[0] == "patch" and d[1] == "R" and d[3] == "Trim":
            ys, zs = [q[0] for q in d[2]], [q[1] for q in d[2]]
            if .3 < max(ys) - min(ys) < .5 and min(ys) < -.15:
                zc = (min(zs) + max(zs)) / 2; h = c.surf.hit('R', 0, zc)[0]
                pl = bpy.data.objects.new("Anchor_Plate", None); C.scene.collection.objects.link(pl)
                pl.location = (h[0].x - .012, 0, zc); break
    for o in list(C.scene.collection.objects):
        if o.type == 'MESH' and o.name.startswith(("Tub", "Dash", "Seat", "Steer", "Cluster", "Console", "Gauge")):
            smooth_sharp(o, 32)
    tris = 0
    for o in C.scene.objects:
        if o.type == 'MESH':
            o.data.calc_loop_triangles(); tris += len(o.data.loop_triangles)
    os.makedirs(os.path.dirname(out_blend), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=out_blend)
    print("TRIS", tris)
    return out_blend


# ---------------------------------------------------------------- one-car details
def roof_panel(c):
    k = c.s["cab"]
    patch(c, 'T', [(k["x1"] - .03, k["hr"] * .86), (k["x2"] - .06, k["hr"] * .86), (k["x2"] - .06, -k["hr"] * .86), (k["x1"] - .03, -k["hr"] * .86)], "Trim", False, .003, .01, .08, "RoofPanel")


def engine_cover(c, x0, x1, w):
    """Dark louvres over a mid engine."""
    patch(c, 'T', [(x0, w), (x1, w * .9), (x1, -w * .9), (x0, -w)], "HeadBezel", False, .003, .01, .08, "EngineCover")
    n = 5
    for i in range(n):
        x = x0 + (x1 - x0) * (i + .6) / n
        ribbon(c, 'T', [(x, w * .9), (x, -w * .9)], .035, "Carbon", False, .016, .012, .1, "Louvre")


def louvers(c, x0, x1, w):
    for i in range(9):
        x = x0 + (x1 - x0) * i / 8
        ribbon(c, 'T', [(x, w), (x, -w)], .045, "Paint", False, .012, .010, .1, "Louvre")


def stripes(c, y0, w, gap=0):
    """Twin racing stripes, nose to tail over the roof (y0 = centre of each stripe)."""
    x1, x0 = c.fx - .06, c.rx + .05
    k = c.s["cab"]
    spans = [(x1, k["x0"] + .02), (k["x1"] - .02, k["x2"] + .02), (k["x3"] - .02, x0)] if not c.s.get("open") else [(x1, k["x0"] + .06), (k["x3"] - .08, x0)]
    for a, b in spans:
        if a - b > .08: ribbon(c, 'T', [(a, y0), (b, y0)], w * .8, "Stripe", True, .0035, .008, .06, "RaceStripe")


def two_tone(c, z):
    """Lower body in the stripe colour."""
    P = []
    x0, x1 = c.rx + .04, c.fx - .04
    ar = c.s["wheels"].get("arch", c.WR + .055) + .02
    edges = [x0, c.wx[1] - ar, c.wx[1] + ar, c.wx[0] - ar, c.wx[0] + ar, x1]
    for a, b in ((edges[0], edges[1]), (edges[2], edges[3]), (edges[4], edges[5])):
        zb = max(c.bot(a), c.bot(b), c.bot((a + b) / 2)) + .04
        patch(c, 'S', [(a, zb), (b, zb), (b, z), (a, z)], "StripeDark", True, .004, .01, .08, "TwoTone")


def side_pipes(c, x0, x1, z, r=.045):
    for side in (1, -1):
        y = c.width((x0 + x1) / 2) + r * .4
        cyl("SidePipe", r, x0 - x1, ((x0 + x1) / 2, side * y, z), "Chrome", axis='X', verts=16)
        cyl("SidePipeIn", r * .8, .01, (x1 - .003, side * y, z), "Trim", axis='X', verts=16)
        for i in range(4): cyl("PipeFeed", r * .7, .16, (x0 - .05 - i * .09, side * (y - .06), z + .04), "Chrome", axis='Y', verts=10)


def scoop_side(c, x0, x1, z, h, out=.05, m="Paint"):
    """A scoop on the flank, open to the front."""
    for side in (1, -1):
        def y(x, zz):
            q = c.surf.hit('S', x, zz, side)[0]
            return abs(q[0].y) if q else c.width(x)
        pts = [(x0, side * (y(x0, z + s * h / 2) - .01), z + s * h / 2) for s in (1, -1)] + [(x0 - .02, side * (y(x0, z + s * h / 2) + out), z + s * h * .42) for s in (1, -1)] + [(x1, side * (y(x1, z + s * h / 2) - .01), z + s * h * .5) for s in (1, -1)] + [(x1, side * (y(x1, z) + .004), z)]
        smooth_sharp(hull("SideScoop", pts, m), 40)
        hull("SideScoopMouth", [(x0 + dx, side * (y(x0, z) + o), z + s * h * .36) for dx in (-.02, .006) for o in (-.01, out * .82) for s in (1, -1)], "HeadBezel")


def bubbles(c, x, y, h):
    for side in (1, -1): scoop(c, x + .42, x - .42, .22, h, "Paint", "N", side * y)


def roll_hoops(c, x, ys=(.38, -.38), both=True, r=.20):
    zt = c.top(x) - .02
    for cy in ys:
        n = 12; pr = None
        for i in range(n + 1):
            a = math.pi * i / n
            p = (x, cy + math.cos(a) * r, zt + math.sin(a) * r * 1.55)
            if pr: hull("Hoop", [(q[0] + dx, q[1] + dy, q[2] + dz) for q in (pr, p) for dx, dy, dz in ((.018, 0, 0), (-.018, 0, 0), (0, .018, 0), (0, -.018, 0), (0, 0, .018), (0, 0, -.018))], "Chrome")
            pr = p


def oval_lamp(c, y, z, ry, rz):
    """911 lamps: tall ovals lying on the fender tops."""
    for m, k, l in (("HeadBezel", 1.06, .004), ("HeadHousing", 1.0, .012)):
        patch(c, 'F', [(y + math.cos(i * math.pi / 14) * ry * k, z + math.sin(i * math.pi / 14) * rz * k) for i in range(28)], m, True, l, .02, .04, "OvalLamp")
    for dy, dz in ((.036, .036), (-.036, .036), (.036, -.036), (-.036, -.036)):
        patch(c, 'F', circle(y + dy, z + dz, .026, 14), "HeadLens", True, .020, .02, .1, "LampDot")


def horseshoe(c, w, z0, z1):
    def shape(k): 
        P = [(-w * .62 * k, z0 + (1 - k) * .1), (w * .62 * k, z0 + (1 - k) * .1)]
        for i in range(13):
            a = math.pi * i / 12
            P.append((math.cos(a) * w * k * (1 if True else 1), (z0 + z1) / 2 + .04 + math.sin(a) * ((z1 - z0) / 2 - .04) * k))
        return P
    patch(c, 'F', shape(1.0), "Chrome", False, .010, .04, .05, "Horseshoe")
    patch(c, 'F', shape(.90), "Trim", False, .018, .04, .05, "HorseshoeIn")
    mesh_fill(c, 'F', shape(.88), "Disc", .03, .05, False, .024)


def cline(c):
    """The Chiron's C-shaped sweep round the door."""
    P = [(.62, .24), (.10, .20), (-.45, .24), (-.80, .42), (-.92, .66), (-.84, .90), (-.60, 1.05), (-.28, 1.13), (.10, 1.145)]
    ribbon(c, 'S', P, .038, "Chrome", True, .010, .015, .04, "CLine")
    patch(c, 'S', [(-.50, .30), (-.78, .46), (-.88, .66), (-.82, .84), (-.68, .88), (-.60, .66), (-.46, .44)], "HeadBezel", True, .003, .01, .05, "CLineIntake")


def rear_half(c, x):
    """Second body colour behind the doors."""
    ar = c.s["wheels"].get("arch", c.WR + .055) + .025
    x0 = c.rx + .04
    patch(c, 'S', [(-.95, .26), (c.wx[1] + ar, .26), (c.wx[1] + ar * .72, c.WR + ar * .72), (c.wx[1], c.WR + ar + .01), (c.wx[1], .86), (-.96, .90), (-1.0, .66)], "StripeDark", True, .0035, .01, .05, "RearHalf")


def spine(c):
    k = c.s["cab"]
    ribbon(c, 'T', [(k["x1"] - .02, 0), (c.rx + .3, 0)], .018, "Chrome", False, .010, .02, .06, "Spine")


def naca(c, x, y):
    patch(c, 'T', [(x + .24, y), (x + .10, y + .03), (x, y + .10), (x, y - .10), (x + .10, y - .03)], "HeadBezel", True, .003, .01, .05, "Naca")


def naca_side(c, x, z, L=.42, h=.13):
    patch(c, 'S', [(x + L / 2, z), (x, z + h * .28), (x - L / 2, z + h * .5), (x - L / 2 - .03, z), (x - L / 2, z - h * .5), (x, z - h * .28)], "HeadBezel", True, .003, .01, .05, "NacaSide")


def side_fins(c, x0, x1, h):
    for side in (1, -1):
        y = c.width(x1) - .035
        hull("SideFin", [(x, side * (y + dy), z) for dy in (-.012, .012) for x, z in ((x0 + .10, c.top(x0) - .06), (x1 + .02, c.top(x1) - .10), (x0 - .10, c.top(x0) + h), (x1 - .02, c.top(x1) + h + .03))], "Paint")


def eyebrow(c, wx):
    """300 SL spears over the wheel arches."""
    z = c.WR + c.s["wheels"].get("arch", c.WR + .055) + .05
    for side in (1, -1):
        row = []
        for i in range(9):
            t = -1 + i / 4; x = wx + t * .36
            h = c.surf.hit('S', x, z, side)[0]; y = abs(h[0].y) if h else c.width(x)
            o = .045 * (1 - t * t) ** .5 if abs(t) < 1 else 0
            row.append([(x, side * (y - .01), z + .018), (x, side * (y + o), z + .004), (x, side * (y + o), z - .006), (x, side * (y - .01), z - .018)])
        smooth_sharp(loft("Eyebrow", row, ["Paint"]), 40)


def star_badge(c, z, r):
    h = c.surf.hit('F', 0, z)[0]
    x = h[0].x + .045
    for i in range(3):
        a = math.pi / 2 + i * 2 * math.pi / 3
        hull("Star", [(x, math.cos(a) * r, z + math.sin(a) * r)] + [(x + dx, math.cos(a + s * math.pi / 2) * r * .14, z + math.sin(a + s * math.pi / 2) * r * .14) for s in (1, -1) for dx in (0, .012)], "Chrome")
    _ring(x, 0, z, r, .008, "Chrome")


def _ring(x, y, z, r, w, m, d=1):
    bm = bmesh.new(); n = 24
    A = [bm.verts.new((x + d * .008, y + math.cos(2 * math.pi * i / n) * (r + w), z + math.sin(2 * math.pi * i / n) * (r + w))) for i in range(n)]
    B = [bm.verts.new((x + d * .008, y + math.cos(2 * math.pi * i / n) * (r - w), z + math.sin(2 * math.pi * i / n) * (r - w))) for i in range(n)]
    for i in range(n):
        j = (i + 1) % n; f = bm.faces.new((A[i], A[j], B[j], B[i]))
        f.normal_update()
        if f.normal.x * d < 0: f.normal_flip()
    mesh_obj("Ring", bm, [m])


def rings_badge(c, z):
    x = c.surf.hit('F', 0, z)[0][0].x + .016
    for i in range(4): _ring(x + i * .001, -.105 + i * .07, z, .042, .006, "Chrome")


def rally_lamps(c, z):
    x = c.fx + .03
    for y in (.17, .42):
        lamp(c, 'F', y, z - .04, .085, "HeadLens", "Trim", .12, .10)


# ---------------------------------------------------------------- everyday-car pieces (Row Motors)
def cockpit(c, cs):
    """Headrests, side bolsters, a centre screen, steering spokes, a shifter and door cards."""
    x0 = cs["interior_x"][0]
    zf = cs["body"][0][2] + .2
    belt = C.interp(cs["body"], x0 - .2, 4)
    dy = -.38 if c.s.get("rhd") else .38
    box("DashScreen", (.012, .26, .12), (x0 - .385, 0, belt - .02), "Trim", bevel=.004)
    box("GaugeScreen", (.006, .235, .10), (x0 - .394, 0, belt - .02), "Gauge")
    for y in (.58, .20, -.20, -.58): cyl("DashVent", .032, .012, (x0 - .366, y, belt - .035), "Chrome", axis='X', verts=16)
    for a in (90, 210, 330):
        r = math.radians(a)
        box("SteerSpoke", (.012, .035, .15), (x0 - .615 - math.sin(r) * .035, dy + math.cos(r) * .085, belt - .04 + math.sin(r) * .075), "Trim", rot=(math.radians(90 - a), 0, 0))
    cyl("ConsoleShift", .012, .12, (x0 - .62, 0, zf + .35), "Chrome", axis='Z', verts=10)
    box("ConsoleKnob", (.045, .045, .05), (x0 - .62, 0, zf + .42), "Seat", bevel=.014)
    for y in (.045, -.045): cyl("ConsoleCup", .036, .01, (x0 - .82, y, zf + .302), "Trim", axis='Z', verts=16)
    for o in [o for o in C.scene.objects if o.name.startswith("SeatBase")]:
        bpy.context.view_layer.update()
        P = [o.matrix_world @ v.co for v in o.data.vertices]
        xa, xb = min(p.x for p in P), max(p.x for p in P); yc = sum(p.y for p in P) / len(P)
        box("SeatHead", (.08, .24, .15), (xa - .235, yc, zf + .84), "Seat", rot=(0, math.radians(-10), 0), bevel=.03)
        for d in (-.235, .235):
            hull("SeatBolster", [(x, yc + d + e, z) for x, z in ((xa + .04, zf + .12), (xb - .04, zf + .12), (xb - .10, zf + .245), (xa + .02, zf + .255)) for e in (-.035, .035)], "Seat")
            hull("SeatWing", [(xa + .04, yc + d + e, zf + .20) for e in (-.03, .03)] + [(xa - .13, yc + d * .85 + e, zf + .70) for e in (-.03, .03)] + [(xa - .06, yc + d + e, zf + .20) for e in (-.03, .03)] + [(xa - .20, yc + d * .85 + e, zf + .70) for e in (-.03, .03)], "Seat")


def tube(name, P, r, m, n=8):
    """A round bar through 3D points."""
    P = [Vector(p) for p in P]; R = []
    for i, p in enumerate(P):
        t = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized()
        u = t.cross(Vector((0, 0, 1)) if abs(t.z) < .9 else Vector((1, 0, 0))).normalized(); v = t.cross(u)
        R.append([p + (u * math.cos(2 * math.pi * k / n) + v * math.sin(2 * math.pi * k / n)) * r for k in range(n)])
    o = loft(name, R, [m]); smooth_sharp(o, 50)
    return o


def roof_rails(c, xa, xb, y, m="Trim", bars=(), lift=.055):
    for side in (1, -1):
        P = [(xa - (xa - xb) * i / 10, side * y) for i in range(11)]
        Z = [c.surf.hit('T', x, yy)[0] for x, yy in P]
        tube("RoofRail", [(x, yy, (h[0].z if h else c.zr(x)) + (lift if 0 < i < 10 else .0)) for i, ((x, yy), h) in enumerate(zip(P, Z))], .014, m)
        for i in (3, 7):
            x = P[i][0]; box("RailFoot", (.09, .03, lift), (x, side * y, Z[i][0].z + lift / 2 - .004), m, bevel=.006)
    for x in bars:
        h = c.surf.hit('T', x, y)[0]
        box("CrossBar", (.055, y * 2 + .10, .022), (x, 0, h[0].z + lift + .024), m, bevel=.008)


def cladding(c, z, m="Trim", arch=.05):
    """Dark plastic along the sills and round the wheel openings."""
    ar = c.s["wheels"].get("arch", c.WR + .055)
    for a, b in ((c.rx + .05, c.wx[1] - ar - .01), (c.wx[1] + ar + .01, c.wx[0] - ar - .01), (c.wx[0] + ar + .01, c.fx - .05)):
        zb = max(c.bot(a), c.bot(b), c.bot((a + b) / 2)) + .04
        if b - a > .12: patch(c, 'S', [(a, zb), (b, zb), (b, z), (a, z)], m, True, .010, .02, .08, "Cladding")
    for wx in c.wx:
        P = [(wx + math.cos(math.radians(a)) * (ar + arch / 2), c.WR + .01 + math.sin(math.radians(a)) * (ar + arch / 2)) for a in np.linspace(-8, 188, 25)]
        ribbon(c, 'S', [p for p in P if p[1] > c.bot(wx) + .05], arch, m, True, .016, .035, .2, "CladArch")


def steps(c, x0, x1, z, m="Trim", out=.07):
    for side in (1, -1):
        y = c.width((x0 + x1) / 2) - .03
        box("Step", (x0 - x1, .15, .035), ((x0 + x1) / 2, side * (y + out - .04), z), m, bevel=.012)
        for i in range(4): box("StepArm", (.05, out + .16, .03), (x1 + (x0 - x1) * (i + .5) / 4, side * (y - .06), z + .012), m)
        for i in range(5): box("StepGrip", ((x0 - x1) * .16, .085, .004), (x1 + (x0 - x1) * (i + .5) / 5, side * (y + out - .035), z + .019), "Rim")


def truck_bed(c, x0, x1, w, floor, wall=.05):
    """Hollow out the body behind the cab: a real open bed with a liner, ribs and rails."""
    k = slab("bedcut", x1, x0, -w, w, floor, 3, "Trim")
    boolean(c.body, k, 'DIFFERENCE'); bpy.data.objects.remove(k)
    n = 9
    for i in range(n):
        y = -w + .08 + (2 * w - .16) * i / (n - 1)
        box("BedRib", (x0 - x1 - .06, .05, .016), ((x0 + x1) / 2, y, floor + .008), "Trim", bevel=.004)
    for side in (1, -1):
        wx = c.wx[1]
        a = c.WR + .12
        hull("BedTub", [(wx + dx * a, side * (w - e), z) for dx in (-1, 1) for e in (0, .20) for z in (floor,)] + [(wx + dx * a * .72, side * (w - e), max(floor + .10, c.WR * 2 + .10)) for dx in (-1, 1) for e in (0, .19)], "Trim")
        P = [(x0 - (x0 - x1) * i / 6, side * (w + wall * .55)) for i in range(7)]
        ribbon(c, 'T', [(x, w + wall * .55) for x, _ in P], .075, "Trim", True, .008, .02, .15, "BedCap") if side == 1 else None
    ribbon(c, 'T', [(x1 - .035, w), (x1 - .035, -w)], .06, "Trim", False, .008, .02, .12, "GateCap")


def tailgate(c, z0, z1, w, handle=True, m="HeadBezel"):
    ribbon(c, 'R', [(w, z1), (w, z0 + .03), (w - .03, z0), (-w + .03, z0), (-w, z0 + .03), (-w, z1)], .009, m, False, .002, .01, .05, "GateSeam")
    if handle:
        patch(c, 'R', rrect(-.13, .13, z1 - .10, z1 - .045, .02), "Trim", False, .010, .02, .06, "GateHandle")


def bull_bar(c, z0, z1, w, out=.10, m="Trim", lights=True):
    x = c.fx + out
    for y in (w * .55, -w * .55): tube("BullPost", [(c.fx - .10, y, z0), (x, y, z0 + .02), (x + .01, y, z1 - .05), (x - .04, y * .92, z1)], .028, m, 10)
    tube("BullTop", [(x - .04, w * .55 * .92, z1), (x - .03, 0, z1 + .01), (x - .04, -w * .55 * .92, z1)], .028, m, 10)
    tube("BullMid", [(c.fx - .22, w, z0 + .06), (x - .01, w * .72, z0 + .09), (x, 0, z0 + .09), (x - .01, -w * .72, z0 + .09), (c.fx - .22, -w, z0 + .06)], .030, m, 10)
    if lights:
        for y in (w * .26, -w * .26):
            cyl("BullLamp", .085, .07, (x + .01, y, z1 - .13), "Trim", axis='X', verts=24)
            cyl("BullLens", .072, .072, (x + .014, y, z1 - .13), "HeadLens", axis='X', verts=24)


def light_bar(c, x, w, z=None):
    """A row of LED lamps on the roof edge."""
    h = c.surf.hit('T', x, 0)[0]; z = z if z is not None else h[0].z + .065
    box("RoofBar", (.075, w * 2, .075), (x, 0, z), "Trim", bevel=.014)
    n = 10
    for i in range(n): box("RoofLed", (.012, w * 2 / n * .8, .048), (x + .036, -w + w * 2 * (i + .5) / n, z), "HeadLens", bevel=.004)
    for y in (w * .8, -w * .8): box("RoofBarFoot", (.05, .03, .07), (x - .01, y, z - .055), "Trim")


def snorkel(c, x, y):
    zt = c.s["cab"]["z"] + .04
    h = c.surf.hit('S', x, c.sh(x) - .06, 1 if y > 0 else -1)[0]
    s = 1 if y > 0 else -1; yo = h[0].y + s * .035
    xr = c.s["cab"]["x1"] + .06; yr = s * (c.s["cab"]["hr"] + .055)
    tube("Snorkel", [(x + .16, yo - s * .03, h[0].z), (x, yo, h[0].z + .03), (c.s["cab"]["x0"] - .08, s * (c.s["cab"]["hb"] + .07), c.top(x) + .10), (xr, yr, zt - .08), (xr + .01, yr, zt + .06)], .036, "Trim", 12)
    box("SnorkelHead", (.12, .10, .12), (xr + .035, yr, zt + .09), "Trim", bevel=.02)


def tow_hooks(c, y, z, m="Caliper"):
    for side in (1, -1): tube("TowHook", [(c.fx - .06, side * (y - .035), z), (c.fx + .045, side * (y - .03), z), (c.fx + .06, side * y, z), (c.fx + .045, side * (y + .03), z), (c.fx - .06, side * (y + .035), z)], .014, m)


def antenna(c, x):
    h = c.surf.hit('T', x, 0)[0]
    hull("Fin", [(x + .09, .004, h[0].z), (x + .09, -.004, h[0].z), (x - .07, .024, h[0].z), (x - .07, -.024, h[0].z), (x - .065, .004, h[0].z + .062), (x - .065, -.004, h[0].z + .062)], "Paint")


def rear_wiper(c, z, y=.0, L=.34):
    ribbon(c, 'R', [(y, z), (y + L * .5, z + .05), (y + L, z + .07)], .014, "Trim", False, .014, .012, .06, "RearWiper")


def roof_spoiler(c, x, w, chord=.24, m="Paint"):
    """The lip over a hatchback's rear glass."""
    R = []
    for i in range(13):
        y = -w + 2 * w * i / 12
        h = c.surf.hit('T', x + .05, y)[0]; z = h[0].z if h else c.zr(x)
        d = .05 * (y / w) ** 2
        R.append([(x + .06 - d, y, z - .012), (x - chord * .5 - d * .4, y, z + .012), (x - chord + d, y, z - .012), (x - chord + d, y, z - .034), (x - .02 - d, y, z - .05)])
    smooth_sharp(loft("RoofSpoiler", R, [m]), 40)
    zz = c.surf.hit('T', x + .05, 0)[0][0].z
    box("TailLensTop", (.012, .26, .014), (x - chord - .002, 0, zz - .024), "TailLens")


def side_line(c, z0, z1, xa, xb, m="HeadBezel", w=.010):
    """A crease or trim line along the flank, broken at the wheel openings."""
    ar = c.s["wheels"].get("arch", c.WR + .055) + .012
    run = []; runs = []
    for i in range(61):
        t = i / 60; x = xa + (xb - xa) * t; z = z0 + (z1 - z0) * t + .01 * math.sin(math.pi * t)
        if any((x - wx) ** 2 + (z - c.WR - .01) ** 2 < (ar + w / 2) ** 2 for wx in c.wx):
            if len(run) > 1: runs.append(run)
            run = []
        else: run.append((x, z))
    if len(run) > 1: runs.append(run)
    for q in runs: ribbon(c, 'S', q[::3] + ([q[-1]] if (len(q) - 1) % 3 else []), w, m, True, .003 + min(.006, w * .1), .012, .08, "SideLine")


def window_trim(c, m="Chrome"):
    """Bright strip along the bottom of the side windows."""
    k = c.s["cab"]; w = k["win"]; xa = k["x0"] - w.get("a", .13) - k.get("bow", .14) * .8; xb = w["end"][1]
    ribbon(c, 'S', [(xa - (xa - xb) * i / 8, c.top(xa - (xa - xb) * i / 8) + w.get("lift", .015) - .008) for i in range(9)], .013, m, True, .004, .01, .1, "WinTrim")


def plate(c, front, z, hw=.17, hh=.075):
    pl = 'F' if front else 'R'
    patch(c, pl, rrect(-hw - .012, hw + .012, z - hh - .012, z + hh + .012, .012), "Trim", False, .008, .02, .06, "PlateFrame")
    patch(c, pl, rrect(-hw, hw, z - hh, z + hh, .008), "Badge", False, .014, .012, .06, "Plate")


def spare(c, x, z):
    """A full-size spare strapped down in the bed."""
    w = c.s["wheels"]; r = w["r"] * .92; wd = w["width"] * .85
    o = join("SpareWheel", [tire(r, r * .62, wd)] + rim_parts(w["rim"], r * .62, wd, detail=20 if LITE else 28))
    o.name = "BedSpare"; o.location = (x - r + .10, 0, z + wd / 2 + .02); smooth_sharp(o, 40)
    box("SpareStrap", (.05, r * 2.1, .012), (x - r + .10, 0, z + wd + .045), "Caliper")


def roll_bar(c, x, w, m="Trim"):
    z0 = c.top(x) - .30; zt = c.s["cab"]["z"] - .06
    for dx in (0, -.11):
        tube("RollBar", [(x + dx, w, z0), (x + dx, w * .97, zt - .16), (x + dx, w * .88, zt - .03), (x + dx, w * .74, zt), (x + dx, -w * .74, zt), (x + dx, -w * .88, zt - .03), (x + dx, -w * .97, zt - .16), (x + dx, -w, z0)], .026, m, 10)
    for s in (1, -1): tube("RollStay", [(x - .11, s * w * .9, zt - .08), (x - .85, s * w * .98, c.top(x) + .0)], .022, m, 10)
    for y in (.45, .15, -.15, -.45): cyl("RollLamp", .062, .06, (x + .05, y, zt + .085), "Trim", axis='X', verts=20); cyl("RollLens", .052, .062, (x + .054, y, zt + .085), "HeadLens", axis='X', verts=20)


def rear_louvres(c, n):
    """Slats over the fastback glass."""
    k = c.s["cab"]
    for i in range(n):
        x = k["x2"] - .10 + (k["x3"] - k["x2"] + .16) * i / (n - 1)
        ribbon(c, 'T', [(x, k["hr"] * .84), (x, -k["hr"] * .84)], .075, "Trim", False, .028, .012, .1, "RearLouvre")
    for y in (.30,): ribbon(c, 'T', [(k["x2"] - .08, y), (k["x3"] + .08, y)], .025, "Trim", True, .018, .012, .06, "LouvreRail")


def pony(c, z, h):
    """The running horse in the grille, as a flat silhouette."""
    S = [(-.98, .28), (-.93, .20), (-.80, .24), (-.70, .22), (-.62, .10), (-.60, -.02), (-.78, -.08), (-.98, -.02), (-1.02, -.08), (-.80, -.17), (-.58, -.14), (-.62, -.26), (-.84, -.30), (-.84, -.36), (-.56, -.34), (-.42, -.14), (-.05, -.10), (.25, -.08), (.42, -.18), (.62, -.22), (.86, -.38), (.92, -.32), (.72, -.14), (.62, -.04), (.80, -.06), (1.02, -.16), (1.06, -.09), (.86, .04), (.68, .10), (.62, .20), (.80, .26), (1.05, .20), (1.10, .26), (.84, .36), (.60, .32), (.30, .28), (-.10, .24), (-.32, .30), (-.42, .46), (-.60, .56), (-.66, .66), (-.72, .54), (-.84, .42)]
    patch(c, 'F', [(y * h, z + q * h) for y, q in S], "Chrome", False, .026, .014, .2, "Pony")


def flat(c, plane, at, polys, side=1, name="Badge"):
    """Small flat pieces (badges) on one plate square to the bodywork. polys: [(outline, material, height)]."""
    h, _ = c.surf.hit(plane, at[0], at[1], side)
    if h is None: return
    n = h[1]
    right = {'R': Vector((0, -1, 0)), 'F': Vector((0, 1, 0)), 'S': Vector((-side, 0, 0))}[plane]
    up = n.cross(right).normalized(); right = up.cross(n).normalized()
    M = Matrix((right, up, n)).transposed().to_4x4(); M.translation = h[0]
    for P, m, z in polys:
        bm = bmesh.new()
        T = [bm.verts.new((a, b, z)) for a, b in P]; K = [bm.verts.new((a, b, -.012)) for a, b in P]
        bm.faces.new(T); L = len(P)
        for i in range(L): bm.faces.new((T[i], K[i], K[(i + 1) % L], T[(i + 1) % L]))
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if sum(f.normal.z * f.calc_area() for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        o = mesh_obj(name + "Plate", bm, [m]); o.matrix_world = M


def stars(c, plane, z, r):
    """Oval badge with six stars."""
    E = lambda k: [(math.cos(2 * math.pi * i / 28) * r * 1.7 * k, math.sin(2 * math.pi * i / 28) * r * .85 * k) for i in range(28)]
    L = [(E(1.0), "Chrome", .024), (E(.88), "Paint", .028)]
    for y, q, k in ((-.8, .12, .30), (-.1, .36, .17), (.40, .34, .17), (.85, .05, .17), (.42, -.34, .17), (-.08, -.32, .17)):
        P = []
        for i in range(10):
            a = math.pi / 2 + i * math.pi / 5; q_ = r * k * (1 if i % 2 == 0 else .42)
            P.append((y * r + math.cos(a) * q_, q * r + math.sin(a) * q_))
        L.append((P, "Badge", .032))
    flat(c, plane, (0, z), L)


def circle_badge(c, plane, at, r, s):
    a, z = at if isinstance(at, tuple) else (0, at)
    k = r
    Z = [(-.45, .55), (.55, .55), (.55, .30), (-.10, -.30), (.55, -.30), (.55, -.55), (-.55, -.55), (-.55, -.30), (.10, .30), (-.45, .30)]
    for side in ((1, -1) if plane == 'S' else (1,)):
        flat(c, plane, (a, z), [(circle(0, 0, r, 28), "Chrome", .010), (circle(0, 0, r * .84, 28), "Trim", .012), ([(y * k, q * k) for y, q in Z], "Chrome", .017)], side)


def bumper(c, front, z, h=.18, out=.045, m="Trim", wrap=.42, bulge=.014):
    """A full bumper that turns the corner and runs back along the side to the wheel opening."""
    d = 1 if front else -1; end = c.fx if front else c.rx; pl = 'F' if front else 'R'
    side = []
    n = 6
    for i in range(n):
        x = end - d * (wrap - (wrap - .16) * i / (n - 1))
        q = c.surf.hit('S', x, z, 1)[0]
        side.append(Vector((x, q[0].y if q else c.width(x))))
    W = side[-1].y - .07; face = []
    for i in range(9):
        y = W * (1 - i / 8)
        q = c.surf.hit(pl, y, z)[0]; x = q[0].x if q else end - d * .12
        face.append(Vector((x, y)))
    half = side + face
    P = half + [Vector((p.x, -p.y)) for p in reversed(half[:-1])]
    for _ in range(3): P = [P[0]] + [(a + b * 2 + e) / 4 for a, b, e in zip(P, P[1:], P[2:])] + [P[-1]]
    rows = []; N = []
    for i, p in enumerate(P):
        t = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized()
        nn = Vector((t.y, -t.x))
        N.append(-nn if nn.dot(p - Vector((end - d * .8, 0))) < 0 else nn)
    # Where the body's corner is squarer than the bumper's, the bumper goes round it: nothing may poke through.
    far = []
    for p, nn in zip(P, N):
        o = 0
        for zz in (z - h * .45, z, z + h * .45):
            for t in c.surf.trees:
                q = t.ray_cast(Vector((p.x + nn.x * .5, p.y + nn.y * .5, zz)), Vector((-nn.x, -nn.y, 0)), .7)[0]
                if q is not None: o = max(o, min(.14, (Vector((q.x, q.y)) - p).dot(nn)))
        far.append(o)
    far = [max(far[max(0, i - 1):i + 2]) for i in range(len(far))]
    for _ in range(2): far = [far[0]] + [(a + b * 2 + e) / 4 for a, b, e in zip(far, far[1:], far[2:])] + [far[-1]]
    P = [p + nn * o for p, nn, o in zip(P, N, far)]
    for i, (p, nn) in enumerate(zip(P, N)):
        e = min(1, min(i, len(P) - 1 - i) / 1.5)       # thin where it meets the wheel opening
        o = out * (.35 + .65 * e)
        prof = [(-.03, -h / 2), (o * .75, -h / 2), (o, -h * .42), (o + bulge, -h * .1), (o + bulge, h * .2), (o, h * .42), (o * .7, h / 2), (-.03, h / 2)]
        rows.append([(p.x + nn.x * a, p.y + nn.y * a, z + b) for a, b in prof])
    b = loft("Bumper", rows, [m]); smooth_sharp(b, 45)
    if getattr(c, "on_bumper", None) is None: c.on_bumper = Surface([]); c.on_bumper.trees = list(c.surf.trees)
    bpy.context.view_layer.update(); c.on_bumper.trees.append(BVHTree.FromObject(b, bpy.context.evaluated_depsgraph_get()))


def tailpipe(c, y, z, r, m="Chrome"):
    """One pipe, on one side."""
    h, _ = c.surf.hit('R', y, max(z, c.bot(c.rx) + .03)); X = h[0].x if h else c.rx
    cyl("Tip", r, .22, (X + .06, y, z), m, axis='X', verts=22); cyl("TipIn", r * .8, .224, (X + .06, y, z), "Trim", axis='X', verts=22)


def cabin_tub(c, xa, xb):
    """An open car's cockpit, hollowed out of the body with door cards and a padded edge."""
    w = c.s["cab"]["hb"] - .065; z = c.bot(c.fx) + .24
    r_ = .14
    P = [(xa, w - r_), (xa - r_, w), (xb + r_, w), (xb, w - r_), (xb, -w + r_), (xb + r_, -w), (xa - r_, -w), (xa, -w + r_)]
    bm = bmesh.new()
    A = [bm.verts.new((x, y, z)) for x, y in P]; T = [bm.verts.new((x, y, 3)) for x, y in P]
    bm.faces.new(A); bm.faces.new(T)
    for i in range(8): bm.faces.new((A[i], A[(i + 1) % 8], T[(i + 1) % 8], T[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    k = mesh_obj("tubcut", bm, ["Interior"])
    boolean(c.body, k, 'DIFFERENCE'); bpy.data.objects.remove(k)
    e = .006                                                  # a padded roll around the opening
    R = [(xa - r_, w + e), (xb + r_, w + e), (xb + r_ * .3, w - r_ * .3 + e), (xb - e, w - r_), (xb - e, 0)]
    R += [(x, -y) for x, y in R[-2::-1]]
    P = []
    for (x0, y0), (x1, y1) in zip(R, R[1:]):
        n = max(1, int(math.dist((x0, y0), (x1, y1)) / .12))
        P += [(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n) for i in range(n)]
    P.append(R[-1])
    tube("TubEdge", [(x, y, c.body_surf.hit('T', x, y)[0][0].z + .002) for x, y in P], .019, "Seat", 6 if LITE else 10)
    for side in (1, -1):
        slab("DoorCard", xb + .28, xa - .16, side * w - .028, side * w + .0, z + .16, c.top((xa + xb) / 2) - .10, "Seat")
        box("DoorPull", (.30, .05, .04), ((xa + xb) / 2 + .05, side * (w - .045), c.top(0) - .20), "SeatAccent", bevel=.012)
