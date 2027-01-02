"""Trucks, SUVs and off-roaders for the big dealership, on top of legendlib.
rig() turns a vehicle's real measurements into a legendlib spec, and the helpers here return the
details for its face, tail and sides. Extra shapes trucks need (flat fenders, spare wheels on the
tailgate, racks, two-colour roofs) are added to legendlib as detail functions."""
import math
import bpy, bmesh
from mathutils import Vector
import legendlib as L
import carlib as C
from carlib import box, cyl, hull, slab, join
from legendlib import rrect as rr, circle


# ---------------------------------------------------------------- extra shapes
def detail(f): setattr(L, f.__name__, f); return f


@detail
def paint_roof(c, z, m="Stripe"):
    """The roof, down to height z, in another colour."""
    for o in C.scene.objects:
        if o.type == 'MESH' and o.name.split(".")[0] == "Cabin":
            o.data.materials.append(L.MATS[m]); k = len(o.data.materials) - 1
            for f in o.data.polygons:
                if f.center.z > z and f.material_index != 1 and f.normal.length: f.material_index = k


@detail
def fender(c, path, yin, yout, m="Trim", t=.035, lip=.05):
    """A plate that runs along the side over a wheel: path is (x, z), front to back."""
    for side in (1, -1):
        P = [Vector((x, z)) for x, z in path]; R = []
        for i, p in enumerate(P):
            d = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized(); n = Vector((d.y, -d.x))
            if n.y < 0 or (abs(n.y) < .02 and n.x * (p.x - sum(q.x for q in P) / len(P)) < 0): n = -n
            u = p + n * t
            R.append([(p.x, side * yin, p.y), (u.x, side * yin, u.y), (u.x, side * (yout - .02), u.y), (u.x - n.x * .012, side * yout, u.y - n.y * .012), (p.x - n.x * lip, side * yout, p.y - n.y * lip), (p.x - n.x * lip, side * (yout - .02), p.y - n.y * lip), (p.x, side * (yout - .025), p.y)])
        L.smooth_sharp(L.loft("Fender", R, [m]), 35)


@detail
def flares(c, out=.06, w=.09, m="Trim", square=.0, a0=-6, a1=186, bolts=False):
    """Wheel arch flares that stand out from the body. square 0 = round, 1 = nearly a box."""
    ar = c.s["wheels"].get("arch", c.WR + .055)
    for wx in c.wx:
        for side in (1, -1):
            n = 32 if not L.LITE else 12
            low = math.degrees(math.asin(max(-.12, min(.7, (c.bot(wx) + .03 - c.WR - .01) / (ar + w)))))      # stop where the body ends
            b0, b1 = max(a0, low), min(a1, 180 - low); e = 2 + square * 1.3
            def y(x, z):
                h = c.surf.hit('S', x, max(z, c.bot(x) + .05), side)[0]
                return abs(h[0].y) if h else c.width(wx)
            rows = []
            for i in range(n + 1):
                a = math.radians(b0 + (b1 - b0) * i / n); ca, sa = math.cos(a), math.sin(a)
                k = (abs(ca) ** e + abs(sa) ** e) ** (-1 / e)       # from round to a flat top with square shoulders, without a dip
                def at(r, u): k2 = 1 + (k - 1) * u; return wx + ca * r * k2, c.WR + .01 + sa * r * k2
                P = [at(ar - .004, .35), at(ar + .02, .5), at(ar + w * .8, 1), at(ar + w, 1)]
                rows.append((P, max(y(*at(ar + w * .4, 1)), c.width(wx) - .03), y(*P[3])))
            def even(v):       # the body under it ripples by a few millimetres; the flare doesn't
                for _ in range(6): v = [v[0]] + [(a + 2 * b + d) / 4 for a, b, d in zip(v, v[1:], v[2:])] + [v[-1]]
                return v
            YI = even([r[1] for r in rows]); YO = [max(a, b) if abs(a - b) < .004 else b for a, b in zip(even([r[2] for r in rows]), [r[2] for r in rows])]
            R = [[(P[0][0], side * (yi - .05), P[0][1]), (P[0][0], side * (yi + out), P[0][1]), (P[1][0], side * (yi + out + .006), P[1][1]), (P[2][0], side * (yo + out * .55), P[2][1]), (P[3][0], side * (yo - .01), P[3][1])] for (P, _, _), yi, yo in zip(rows, YI, YO)]
            o = L.loft("Flare", R, [m], cap=False, closed=False)
            bm = bmesh.new(); bm.from_mesh(o.data)
            if sum(f.normal.y * side for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
            bm.to_mesh(o.data); bm.free(); L.smooth_sharp(o, 40)
            if bolts:
                for i in range(1, 7):
                    q = R[int(i * n / 7)]; p = (Vector(q[3]) + Vector(q[2])) / 2
                    cyl("FlareBolt", .011, .012, (p.x, p.y + side * .004, p.z), "Chrome", axis='Y', verts=8)


@detail
def rear_spare(c, y=0, z=.95, r=None, cover=None, out=.0, text=None):
    """The spare wheel hung on the tailgate."""
    w = c.s["wheels"]; r = r or w["r"] * .97; wd = w["width"] * .92
    h = c.surf.hit('R', y, z)[0]; x = (h[0].x if h else c.rx) - wd / 2 - .05 - out
    parts = [L.tire(r, r * w.get("rim_size", .6), wd)] + (L.rim_parts(w["rim"], r * w.get("rim_size", .6), wd, detail=14 if L.LITE else 26) if not cover else [])
    o = join("RearSpare", parts); o.name = "BackSpare"
    o.rotation_euler = (0, -math.pi / 2, 0); o.location = (x, y, z); L.smooth_sharp(o, 40)
    if cover:
        cyl("SpareCover", r * .985, wd * 1.04, (x, y, z), cover, axis='X', verts=40)
        L._ring(x - wd * .53, y, z, r * .80, .006, "Trim", -1)
    box("SpareArm", (.16, .30, .10), (x + wd / 2 + .02, y, z), "Trim", bevel=.01)


@detail
def rack(c, xa, xb, y, lift=.09, m="Trim", slats=7, rail=.05):
    """A flat roof rack: side rails, slats and feet."""
    z = max(c.zr(xa), c.zr(xb), c.zr((xa + xb) / 2)) + lift
    for side in (1, -1): L.tube("RackRail", [(xa, side * y, z), (xb, side * y, z)], .018, m); L.tube("RackRail2", [(xa, side * y, z + rail), (xb, side * y, z + rail)], .014, m) if rail else None
    for i in range(slats):
        x = xa + (xb - xa) * (i + .0) / (slats - 1); box("RackSlat", (.06, y * 2, .016), (x, 0, z), m)
    if rail:
        for x in (xa, xb): L.tube("RackEnd", [(x, y, z + rail), (x, -y, z + rail)], .014, m)
    for x in (xa - .12, (xa + xb) / 2, xb + .12):
        for side in (1, -1): box("RackFoot", (.05, .03, lift + .06), (x, side * y * .97, z - lift / 2 - .02), m)


@detail
def gutter(c, xa, xb, m="Trim"):
    """A drip rail along the edge of an old-style roof."""
    k = c.s["cab"]
    for side in (1, -1):
        P = []
        for i in range(13):
            x = xa + (xb - xa) * i / 12; z = c.zr(x) - k.get("rr", .08) * .9
            h = c.surf.hit('S', x, z, side)[0]
            if h: P.append((x, h[0].y + side * .010, z))
        if len(P) > 2: L.tube("Gutter", P, .011, m, 6)


@detail
def hinges(c, xs, zs, m="Trim", w=.10):
    for x in xs:
        for z in zs:
            for side in (1, -1):
                h = c.surf.hit('S', x, z, side)[0]
                if h: box("Hinge", (w, .022, .045), (x, h[0].y + side * .010, z), m, bevel=.006)


@detail
def latches(c, x, y, m="Trim"):
    for side in (1, -1):
        h = c.surf.hit('T', x, side * y)[0]
        if h: box("Latch", (.05, .07, .05), (x, side * y, h[0].z + .008), m, bevel=.01)


@detail
def cage(c, x0, x1, x2, w, z, zb, m="Trim", r=.028):
    """A roll cage for an open truck: windshield top x0, middle hoop x1, back x2."""
    def hoop(x): L.tube("Cage", [(x, w, zb), (x, w * .98, z - .14), (x, w * .86, z - .02), (x, w * .7, z), (x, -w * .7, z), (x, -w * .86, z - .02), (x, -w * .98, z - .14), (x, -w, zb)], r, m, 10)
    hoop(x1)
    if x2 is not None: hoop(x2)
    for s in (1, -1):
        L.tube("CageBar", [(x0, s * w * .84, z - .03), (x1, s * w * .84, z - .015)] + ([(x2, s * w * .84, z - .015)] if x2 is not None else [(x1 - .55, s * w * .95, zb + .05)]), r, m, 10)


@detail
def rounded_box(c, size, at, m="Trim", bevel=.02, name="BoltOn"):
    L.smooth_sharp(box(name, size, at, m, bevel=bevel), 40)


@detail
def mirrored_box(c, size, at, m="Trim", bevel=.015):
    for s in (1, -1): L.smooth_sharp(box("BoltOn", size, (at[0], s * at[1], at[2]), m, bevel=bevel), 40)


@detail
def winch(c, z, out=.10):
    x = c.fx + out
    box("WinchBox", (.12, .50, .13), (x - .06, 0, z), "Trim", bevel=.015); cyl("WinchDrum", .045, .30, (x - .02, 0, z), "Disc", axis='Y', verts=16)
    box("Fairlead", (.02, .30, .08), (x + .015, 0, z), "Disc", bevel=.008); cyl("WinchHook", .022, .05, (x + .035, 0, z - .01), "Caliper", axis='X', verts=10)


@detail
def spots(c, x, y, z, r, m="HeadLens", shell="Trim", face=1):
    """Round lamps that stand on their own (fogs, roof lamps)."""
    for s in ((1, -1) if y else (1,)):
        cyl("SpotShell", r * 1.14, .06, (x, s * y, z), shell, axis='X', verts=22); cyl("SpotLens", r, .064, (x + face * .004, s * y, z), m, axis='X', verts=22)


@detail
def panel(c, plane, poly, m="Stripe", mirror=True, lift=.003): L.patch(c, plane, poly, m, mirror, lift, .010, .05, "Panel")


@detail
def bodyside(c, z0, z1, m="Stripe", xa=None, xb=None):
    """A band of another colour along the flank, cut around the wheels."""
    ar = c.s["wheels"].get("arch", c.WR + .055) + .012; zc = c.WR + .01
    xa = xa if xa is not None else c.fx - .10; xb = xb if xb is not None else c.rx + .06
    def cut(z): return math.sqrt(max(0, ar * ar - (z - zc) ** 2)) if z > zc - ar * .4 else ar
    E = [xa] + [None] * 2 + [xb]
    segs = [(xa, c.wx[0], 1, 0), (c.wx[0], c.wx[1], 0, 0), (c.wx[1], xb, 0, 1)]
    N = 6
    for a, b, openA, openB in segs:
        zs = [z0 + (z1 - z0) * i / N for i in range(N + 1)]
        A = [((a if openA else a - cut(z)), z) for z in zs]; B = [((b if openB else b + cut(z)), z) for z in zs]
        if A[0][0] - B[0][0] > .05: L.patch(c, 'S', A + B[::-1], m, True, .0035, .010, .05, "BodySide")
    if z1 > zc + ar:
        for wx in c.wx:
            pass


@detail
def hood_dome(c, x0, x1, w, h=.030, m="Paint"):
    """The raised middle of a truck's hood, with a shoulder down to each side and a front edge that comes down to the grille."""
    R = []; n = 8 if L.LITE else 20; prof = [(1.0, -.012), (.93, .35), (.86, .86), (.78, 1.0), (.40, 1.06), (0, 1.08)]
    for i in range(n + 1):
        t = i / n; x = x0 + (x1 - x0) * t; k = min(1, t / .10, (1 - t) / .14 + .02); k = math.sin(max(0, k) * math.pi / 2); ww = w * (.90 + .10 * t)
        def z(y): q = c.surf.hit('T', x, y)[0]; return q[0].z if q else c.top(x)
        half = [(y * ww, h * f * k if f > 0 else f) for y, f in prof]
        R.append([(x, y, z(y) + dz) for y, dz in half] + [(x, -y, z(-y) + dz) for y, dz in reversed(half[:-1])])
    o = L.loft("HoodDome", R, [m], cap=False, closed=False); bm = bmesh.new(); bm.from_mesh(o.data)
    if sum(f.normal.z for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free(); L.smooth_sharp(o, 32)


@detail
def tow_mirrors(c, x, m="Paint", size=(.13, .19, .25), out=.06):
    """Tall square mirrors on a wide arm, with a lamp in the edge and two glasses."""
    for side in (1, -1):
        h = c.surf.hit('S', x, c.top(x) - .04, side)[0]; y = abs(h[0].y) if h else c.width(x); z = c.top(x) + .02; yy = side * (y + out + size[1] * .36)
        box("MirrorArm", (.085, out + .12, .055), (x + .01, side * (y + out * .4), z + .035), "Trim", bevel=.015)
        L.smooth_sharp(box("Mirror", size, (x, yy, z + size[2] * .5), m, bevel=.034), 50); box("MirrorBack", (.02, size[1] * .90, size[2] * .92), (x - size[0] * .46, yy, z + size[2] * .5), "Trim", bevel=.008)
        box("MirrorGlass", (.006, size[1] * .78, size[2] * .54), (x - size[0] * .46 - .012, yy, z + size[2] * .62), "Chrome"); box("MirrorGlass2", (.006, size[1] * .78, size[2] * .20), (x - size[0] * .46 - .012, yy, z + size[2] * .20), "Chrome")
        box("MirrorLamp", (.05, .012, .02), (x + size[0] * .30, yy + side * size[1] * .50, z + size[2] * .34), "Indicator")


@detail
def under(c, flaps=True):
    """What you see beneath a truck that stands high: frame rails, axles, the round diff, shocks, leaf springs, the exhaust."""
    zb = c.bot(0); r = c.WR
    for s in (1, -1):
        box("Frame", (c.fx - c.rx - .70, .075, .14), ((c.fx + c.rx) / 2, s * .42, zb - .03), "Trim", bevel=.01)
        L.tube("Leaf", [(c.wx[1] + .62, s * .56, zb - .06), (c.wx[1], s * .56, r - .07), (c.wx[1] - .62, s * .56, zb - .05)], .024, "Trim", 6); L.tube("Shock", [(c.wx[1] + .10, s * .50, r - .03), (c.wx[1] + .22, s * .44, zb + .08)], .030, "Disc", 8)
        L.tube("Arm", [(c.wx[0] + .18, s * .36, zb - .05), (c.wx[0], s * .70, r - .05), (c.wx[0] - .18, s * .36, zb - .05)], .026, "Trim", 6)
        if flaps:
            for wx in c.wx: box("Flap", (.016, .27, .30), (wx - r - .085, s * (c.width(wx) - .165), zb - .05), "Trim", bevel=.006)
    cyl("AxleR", .045, c.width(c.wx[1]) * 1.5, (c.wx[1], 0, r), "Trim", axis='Y', verts=12); cyl("Diff", .15, .17, (c.wx[1], 0, r), "Trim", axis='X', verts=16); L.tube("Shaft", [(c.wx[1] + .1, 0, r + .02), (c.wx[0] - .8, 0, zb - .02)], .038, "Disc", 8)
    cyl("Muffler", .095, .62, ((c.wx[0] + c.wx[1]) / 2 - .5, -.18, zb - .04), "Disc", axis='X', verts=14)


@detail
def crease(c, z0, z1, xa, xb, out=.010, m="Paint"):
    """A pressed line along the flank: it catches the light, so that the side isn't one slab. Cut where the wheels are."""
    ar = c.s["wheels"].get("arch", c.WR + .055) + .10; zc = c.WR + .01; z = (z0 + z1) / 2
    cuts = [(wx + math.sqrt(ar * ar - (z - zc) ** 2), wx - math.sqrt(ar * ar - (z - zc) ** 2)) for wx in c.wx if abs(z - zc) < ar]; a = xa; runs = []
    for p, q in cuts: runs.append((a, p)); a = q
    for p, q in runs + [(a, xb)]:
        if p - q < .15: continue
        for s in (1, -1):
            R = []; n = 6 if L.LITE else 28
            for i in range(n + 1):
                x = p + (q - p) * i / n; k = min(1, i / n * 4, (1 - i / n) * 4); k = k * k * (3 - 2 * k)      # it rises out of the panel, never lies level with it
                def y(zz): h = c.surf.hit('S', x, zz, s)[0]; return abs(h[0].y) if h else c.width(x)
                R.append([(x, s * (y(z0) - .004), z0), (x, s * (y(z0 + .02) - .004 + (out + .004) * k), z0 + .02), (x, s * (y(z1 - .05) - .004 + (out * .7 + .004) * k), z1 - .05), (x, s * (y(z1) - .004), z1)])
            o = L.loft("Crease", R, [m], cap=False, closed=False); bm = bmesh.new(); bm.from_mesh(o.data)
            if sum(f.normal.y * s for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
            bm.to_mesh(o.data); bm.free(); L.smooth_sharp(o, 30)


# ---------------------------------------------------------------- detail shorthands
def B(poly, m="HeadBezel", pl="F", lift=.004, **k): return ("patch", pl, poly, m, dict(dict(lift=lift, grid=.035), **k))
def BB(poly, m="HeadBezel", pl="F", lift=.004, **k): return ("patch", pl, poly, m, dict(dict(lift=lift, mirror=False, grid=.035), **k))
def M(poly, m="Carbon", dz=.03, pl="F", **k): return ("mesh_fill", pl, poly, m, dict(mirror=False, dz=dz, **k))
def LED(path, w=.014, m="HeadLens", pl="F", lift=.012, mirror=True): return ("ribbon", pl, path, w, m, dict(lift=lift, mirror=mirror))
def LINE(path, w=.012, m="HeadBezel", pl="S", lift=.002): return ("ribbon", pl, path, w, m, dict(lift=lift))
def T(s, y, z, h, m="Chrome", pl="F", lift=None): return ("text", pl, s, y, z, h, m, dict(lift=lift if lift is not None else .034 if pl == "F" else .006))
def TS(s, x, z, h, m="Chrome"): return [("text", "S", s, x, z, h, m, dict(side=1)), ("text", "S", s, x, z, h, m, dict(side=-1))]


def grille(w, z0, z1, frame="Chrome", back="Trim", r=.03, rim=.022, bars=0, vbars=0, mesh=0, m=None, bar_h=.03, dy=None, lift=.010, shape=None):
    """An opening w wide each way: a frame, a dark back, and bars across, bars down or mesh."""
    P = shape or rr(-w, w, z0, z1, r); out = []
    zc = (z0 + z1) / 2; h = (z1 - z0) / 2
    if frame: out += [BB(P, frame, "F", lift)]; P = [(y * (1 - rim / w), zc + (z - zc) * (1 - rim / h)) for y, z in P]
    out += [BB(P, back, "F", lift + .008)]
    wi, zi, hi = w - rim - .004, z0 + rim, z1 - z0 - rim * 2
    # Slats stand well clear of the dark back and aren't hair-thin, or they flicker in and out from a few steps away.
    if mesh: out += [M(P, m if m and not (bars or vbars) else "Slat", max(mesh * 1.5, .048), dy=dy and max(dy * 1.5, .07), lift=lift + .024, w=.017)]
    m = m or "Chrome"
    for i in range(bars): z = zi + hi * (i + 1) / (bars + 1); out += [("ribbon", "F", [(-wi, z), (wi, z)], bar_h, m, dict(mirror=False, lift=lift + .018))]
    for i in range(vbars): y = -wi + 2 * wi * (i + .5) / vbars; out += [("ribbon", "F", [(y, zi + .004), (y, zi + hi - .004)], bar_h, m, dict(mirror=False, lift=lift + .018))]
    return out


def lamps(y0, y1, z0, z1, eyes=2, drl="C", r=.02, amber=True, ring="Chrome", lens=.036, dark=True, w=.016):
    """Modern headlamp box with projector eyes and a light signature."""
    P = rr(y0, y1, z0, z1, r); out = [B(P, "HeadBezel", lift=.006)]
    if not dark: out += [B(rr(y0 + .012, y1 - .012, z0 + .012, z1 - .012, r), "HeadHousing", lift=.010)]
    zc = (z0 + z1) / 2
    for i in range(eyes): y = y0 + (y1 - y0) * (i + .6) / (eyes + .2); out += [("lamp", "F", y, zc, min(lens, (z1 - z0) * .36), "HeadHousing", ring, dict(out=.008, inner="HeadLens"))]
    e = .012
    if drl == "C": out += [LED([(y0 + .02, z1 - e), (y1 - e, z1 - e), (y1 - e, z0 + e), (y0 + .02, z0 + e)], w)]
    elif drl == "in": out += [LED([(y1 - .02, z1 - e), (y0 + e, z1 - e), (y0 + e, z0 + e), (y1 - .02, z0 + e)], w)]
    elif drl == "L": out += [LED([(y0 + .02, z1 - e), (y1 - e, z1 - e), (y1 - e, z0 + e)], w)]
    elif drl == "top": out += [LED([(y0 + .01, z1 - e), (y1 - .01, z1 - e)], w)]
    elif drl == "bot": out += [LED([(y0 + .01, z0 + e), (y1 - .01, z0 + e)], w)]
    elif drl == "bars": out += [LED([(y0 + .02, z), (y1 - .02, z)], w * .8) for z in (z0 + (z1 - z0) * .2, z0 + (z1 - z0) * .8)]
    if amber: out += [B(rr(y1 - .035, y1 - .012, zc - .03, zc + .03, .006), "Indicator", lift=.014)]
    return out


def eye(y, z, r, ring="Chrome", inner="HeadHousing", halo=False, out=.016):
    o = [("lamp", "F", y, z, r, "HeadHousing" if halo else "HeadLens", ring, dict(out=out, inner=inner if not halo else "HeadLens"))]
    if halo: o += [LED([(y + math.cos(a * math.pi / 12) * r * .84, z + math.sin(a * math.pi / 12) * r * .84) for a in range(25)], .013, lift=.040)]
    return o


def tails(y0, y1, z0, z1, kind="block", r=.015, pl="R"):
    P = lambda a, b, e=0: rr(y0 + e, y1 - e, z0 + (z1 - z0) * a + e, z0 + (z1 - z0) * b - e, r)
    out = [B(rr(y0, y1, z0, z1, r), "HeadBezel", pl, .006)]
    if kind == "block": out += [B(P(.52, 1, .008), "TailLens", pl, .012), B(P(.30, .52, .008), "Indicator", pl, .012), B(P(0, .30, .008), "HeadHousing", pl, .012)]
    elif kind == "C": out += [LED([(y0 + .02, z1 - .02), (y1 - .02, z1 - .02), (y1 - .02, z0 + .02), (y0 + .02, z0 + .02)], .028, "TailLens", pl, .014), B(P(.35, .65, .02), "HeadHousing", pl, .012)]
    elif kind == "ring": out += [LED([(y0 + .018, z0 + .018), (y0 + .018, z1 - .018), (y1 - .018, z1 - .018), (y1 - .018, z0 + .018), (y0 + .018, z0 + .018)], .024, "TailLens", pl, .014), B(P(.35, .65, .035), "Indicator", pl, .012)]
    elif kind == "slim": out += [B(P(0, 1, .007), "TailLens", pl, .012)]
    elif kind == "three":
        for i in range(3): out += [B(P(i / 3 + .02, (i + 1) / 3 - .02, .006), "TailLens", pl, .012)]
    elif kind == "H": out += [B(P(.6, 1, .006), "TailLens", pl, .012), B(P(0, .4, .006), "TailLens", pl, .012), B(P(.42, .58, .004), "HeadHousing", pl, .012)]
    return out


PLATE = lambda z: BB(rr(-.24, .24, z - .065, z + .065, .012), "Trim", "R")


# ---------------------------------------------------------------- measurements to spec
class Rig:
    """Real measurements in metres. After making one, use its fields (fx, rx, ax, w, hood, belt ...) to place details."""
    def __init__(g, length, width, height, wb, fo, hood, belt, gc, r, tw, cowl=.50, rake=.62, tail=.10, kind="suv", doors=4,
                 cablen=2.35, box=(.045, .05, .075, 3.8, .025), nose=(.055, .09), rim="split5", rim_color="#8F949C", rim_size=.64, caliper="#2A2B30",
                 classic=False, paint="#8A8F96", metal=.5, nose_h=.05, tumble=.13, out=0.0, arch=None, hb=None, slope=0.0, grow=.0, cab=None, **more):
        g.fx, g.rx = length / 2, -length / 2; g.w = width / 2; g.H = height
        g.tough = kind == "pickup" and not classic
        if g.tough:
            hood += .045; belt += .045
            # A pickup stands on its frame: daylight under the sills, a tall blunt nose, square shoulders, room round the tires.
            gc = min(gc + .11, .58); g.gc = gc; arch = arch or r + .082; nose_h *= .5; nose = (min(nose[0], .045), nose[1] * .62); box = (box[0] * .7, box[1], box[2] * .72, box[3] + 1.0, .018); rake *= .90
        g.ax = g.fx - fo; g.bx = g.ax - wb; g.hood, g.belt, g.gc, g.r = hood, belt, gc, r
        fx, rx, w, ax, bx = g.fx, g.rx, g.w, g.ax, g.bx
        g.x0 = x0 = ax - cowl; g.x1 = x1 = x0 - rake
        if kind == "pickup": g.x3 = x3 = x0 - cablen; x2 = x3 + tail + .10
        else: g.x3 = x3 = rx + .075; x2 = x3 + tail
        g.x2 = x2
        tuck, low, rs, p, crown = box
        top = [(fx, hood - nose_h), (fx - .055, hood - nose_h * .3), (fx - .42, hood), (x0 + .02, belt - .005), (x0 - .9, belt + grow * .3), (rx + .3, belt + grow), (rx, belt + grow - .004)]
        sh = [(x, z - rs - crown - (.02 if i == 0 else .0)) for i, (x, z) in enumerate(top)]
        g.B = hw = w - out
        g.spec = s = dict(cockpit=True, paint=paint, paint_metal=metal, seat="#2A2B30", seat_accent="#5A5D64",
            top=top, sh=sh, wid=[(fx, hw - .075), (fx - .22, hw - .012), (ax, hw), (0, hw - .008), (bx, hw), (rx + .18, hw - .012), (rx, hw - .05)],
            bot=[(fx, gc + .10), (fx - .35, gc), (rx + .4, gc), (rx, gc + .12)],
            tuck=tuck, low=low, rs=rs, p=p, crown=crown, ff=(.012, 0, .44), rf=(.012, 0, .46), nose_r=nose[0], tail_r=.035, nose_bow=nose[1], tail_bow=.03, sharp=27,
            cab=dict(dict(x0=x0, x1=x1, xm=(x1 + x2) / 2 + .15, x2=x2, x3=x3, z=height, z1=height - .03 - slope * .1, z2=height - .035 - slope, hb=(hb or hw - .10), hr=(hb or hw - .10) - tumble, bow=.08, bow2=.02 if kind == "pickup" else .04, rr=.075, glass_curve=.012, dense=True,
                     win=dict(end=(x2 + .05, x2 - .02), pillars=[]), rail=.07, rear_side=.10, rear_in=.12, header2=min(.05, tail * .3)), **(cab or {})),
            interior_x=(x0 - .10, x3 + .10), hood=more.pop("hood_line", (fx - .20, x0 + .02)), trunk=None, lip=.018,
            wheels=dict(x=[ax, bx], r=r, width=tw, rim=rim, rim_color=rim_color, caliper=caliper, rim_size=rim_size, arch=arch or r + .055))
        if out: s["tuck_w"] = .025 - out
        s["cab"]["win"] = dict(s["cab"]["win"])
        a = x0 - .15; win = s["cab"]["win"]
        if doors == 4:
            pb = x0 - (1.22 if kind != "pickup" else 1.16); pc = pb - .88
            if kind == "pickup": pc = x3 + .16; s["door"] = [(a, pb + .02), (pb + .01, pc)]; win["pillars"] = [pb]
            else: s["door"] = [(a, pb + .02), (pb + .01, pc)]; win["pillars"] = [pb, pc] if pc - (x2) > .28 else [pb]
            s["doors"] = 4; s["rear_seats"] = True; g.pb, g.pc = pb, pc
        else:
            pb = max(x0 - 1.42, x3 + .12) if kind == "pickup" else x0 - 1.40
            s["door"] = (a, pb + .02); win["pillars"] = [pb] if kind != "pickup" else []; g.pb = g.pc = pb
            s["rear_seats"] = kind != "pickup" and pb - x2 > .5
        g.D = []; s["details"] = g.D
        if g.tough:
            s["cab"].update(rr=.055, bow=.055, hb=(hb or hw - .075)); s["cab"]["hr"] = s["cab"]["hb"] - tumble * .92
            g.D += [("under",), ("flares", .012, .050, "Paint", dict(square=.75)), ("hood_dome", x0 - .02, fx - .20, hw * .58), ("crease", belt - .27, belt - .145, ax + .36, rx + .14)] + ([("ribbon", "S", [(g.pb, belt + .02), (g.pb, height - .12)], .075, "Trim", dict(lift=.004))] if doors == 4 else [])
        for k, v in more.items():
            if isinstance(v, dict) and isinstance(s.get(k), dict): s[k].update(v)
            else: s[k] = v

    def add(g, *items):
        for i in items:
            if isinstance(i, list): g.D.extend(i)
            elif i: g.D.append(i)
        return g

    def finish(g):
        """Things that would hang off an edge are pulled back onto the bodywork."""
        top = g.spec["top"][-1][1] - .085; pickup = any(d[0] == "truck_bed" for d in g.D)
        if g.tough: g.D[:] = [("tow_mirrors", d[1], d[2] if len(d) > 2 and isinstance(d[2], str) else "Paint") if d[0] == "mirrors" else d for d in g.D]
        if g.tough:
            # The front bumper fills the whole space under the grille, with a dark chin below; boards and pipes hang close under the body.
            face = [min(q[1] for q in d[2]) for d in g.D if d[0] in ("patch", "mesh_fill") and d[1] == "F"]; low = min([z for z in face if z > g.gc + .24] or [g.gc + .40]) - .022; b = next((d for d in g.D if d[0] == "bumper" and d[1]), None)
            if b:
                lo = b[2] - b[3] / 2; k = g.D.index(b); hh = max(b[3], min(.33, low - lo)); g.D[k] = ("bumper", True, lo + hh / 2, hh, *b[4:]); g.D.insert(k, ("bumper", True, lo - .035, .12, b[4] * .55 if len(b) > 4 else .03, "Trim"))
            for i, d in enumerate(g.D):
                if d[0] == "steps": g.D[i] = ("steps", d[1], d[2], g.gc - .065, *d[4:])
                if d[0] == "tailpipe": g.D[i] = (d[0], d[1], max(d[2], g.gc - .02), *d[3:])
        for i, d in enumerate(g.D):
            if d[0] == "tow_hooks": g.D[i] = (d[0], d[1], max(d[2], g.gc + .11), *d[3:])
            if pickup and d[0] in ("patch", "ribbon") and d[1] == "R" and min(p[0] for p in d[2]) > .4 and max(p[1] for p in d[2]) > top:
                g.D[i] = (d[0], "R", [(y, min(z, top)) for y, z in d[2]], *d[3:])

    def bed(g, name=None, h=.52, handle=True, col="Chrome", th=.13, floor=None, gate=True):
        """An open bed behind the cab, with the seam to the cab and the tailgate."""
        z = g.spec["top"][-1][1] + .004; x = g.x3 - .055
        g.add(("truck_bed", x - .05, g.rx + .075, g.B - .155, floor or z - .46), LINE([(x, z - .03), (x, g.gc + .16)], .012, lift=.002))
        if gate: g.add(("tailgate", z - h, z - .01, g.B - .20, handle))
        if name: g.add(T(name, 0, z - h * .52, th, col, "R"))
        return g
