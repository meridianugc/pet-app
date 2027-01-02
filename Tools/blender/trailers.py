"""The car trailers (an open 18-footer and an enclosed 24-footer), built from scratch to real measurements.
Run: python trailers.py OUTDIR [NAME]   -> OUTDIR/NAME.fbx (and NAME.blend for pictures)
Everything is written in the game's own directions: f forward to the truck, s to the right, u up, meters, with the middle of
the two axles at 0,0 on the ground. Life/Trailer.cs knows the same numbers (deck, rear edge, coupler): change both.
Objects: Body, Wheel_*, Ramp (turns on its hinge), Jack (the leg that goes up when it's hitched), Lid (enclosed: nothing),
BrakeLights, Lights."""
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix

out = sys.argv[1]; only = sys.argv[2] if len(sys.argv) > 2 else None
LOOK = {  # name: (color, metal, rough)
    "Paint": ("#15171B", .5, .25), "Trim": ("#101012", 0, .6), "Chrome": ("#E4E6EA", 1, .1), "Tire": ("#141415", 0, .8),
    "Rim#D9DCE0": ("#D9DCE0", .7, .3), "TailLens": ("#9A0E0E", 0, .2), "Indicator": ("#FF9A2E", 0, .3), "HeadLens": ("#E9EEF5", 0, .1),
    "Wood#9A7650": ("#9A7650", 0, .85), "Wood.001": ("#866340", 0, .85), "Wood.002": ("#AC8760", 0, .85), "Steel": ("#9DA2A8", .9, .35), "Cast": ("#B9BEC4", .8, .45),
    "CastDark": ("#26282C", .5, .55), "Deck": ("#2B2D31", 0, .85), "Deck.001": ("#D5D2CA", 0, .8), "Hull": ("#F1F0EC", .05, .6), "Hull.001": ("#C9CDD2", .1, .5),
    "Accent": ("#C8231E", .2, .35), "Accent.001": ("#F3F3F0", .2, .4), "Accent.002": ("#1F55C4", .2, .35), "Spring": ("#D8A51E", .2, .3), "Canvas": ("#C9551C", 0, .9), "Gold": ("#D9B23C", .9, .25),
}
MATS = {}
def hex3(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c]
def mat(n):
    if n in MATS: return MATS[n]
    c, me, ro = LOOK[n]; m = bpy.data.materials.new(n); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*hex3(c), 1); b.inputs["Metallic"].default_value = me; b.inputs["Roughness"].default_value = ro
    m.diffuse_color = (*hex3(c), 1); MATS[n] = m; return m

P = {}     # object name -> list of pieces
def W(f, s, u): return Vector((-s, -f, u))
def keep(bm, m, to, smooth=False):
    me = bpy.data.meshes.new("x"); bm.normal_update(); bm.to_mesh(me); bm.free(); me.materials.append(mat(m))
    for p in me.polygons: p.use_smooth = smooth
    o = bpy.data.objects.new("x", me); bpy.context.scene.collection.objects.link(o); P.setdefault(to, []).append(o); return o

def box(m, f0, f1, s0, s1, u0, u1, b=.006, to="Body", both=False, rot=None):
    """A box between two corners, its edges taken off by b. both: the same again on the other side."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    c = Vector(((f0 + f1) / 2, (s0 + s1) / 2, (u0 + u1) / 2)); d = Vector((abs(f1 - f0), abs(s1 - s0), abs(u1 - u0)))
    for v in bm.verts:
        l = Vector((v.co.x * d.x, v.co.y * d.y, v.co.z * d.z))
        if rot: l = rot @ l
        v.co = W(*(c + l))
    b = min(b, min(d) * .45)
    if b > .0005: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=1, affect='EDGES', clamp_overlap=True)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); keep(bm, m, to)
    if both: box(m, f0, f1, -s1, -s0, u0, u1, b, to, False, None)

def beam(m, a, b, w, h, be=.005, to="Body"):
    """A square tube from a to b (f, s, u), w wide and h high."""
    a, b = Vector(a), Vector(b); d = (b - a); L = d.length; x = d.normalized(); up = Vector((0, 0, 1)) if abs(x.z) < .95 else Vector((1, 0, 0))
    y = up.cross(x).normalized(); z = x.cross(y); R = Matrix((x, y, z)).transposed(); c = (a + b) / 2
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co = W(*(c + R @ Vector((v.co.x * L, v.co.y * w, v.co.z * h))))
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(be, w * .4, h * .4), segments=1, affect='EDGES', clamp_overlap=True)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); keep(bm, m, to)

def rod(m, a, b, r, n=12, to="Body", r2=None):
    a, b = Vector(a), Vector(b); x = (b - a).normalized(); up = Vector((0, 0, 1)) if abs(x.z) < .95 else Vector((1, 0, 0)); y = up.cross(x).normalized(); z = x.cross(y)
    bm = bmesh.new(); r2 = r if r2 is None else r2
    A = [bm.verts.new(W(*(a + (y * math.cos(t) + z * math.sin(t)) * r))) for t in [i * 2 * math.pi / n for i in range(n)]]
    B = [bm.verts.new(W(*(b + (y * math.cos(t) + z * math.sin(t)) * r2))) for t in [i * 2 * math.pi / n for i in range(n)]]
    for i in range(n): bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i]))
    bm.faces.new(A); bm.faces.new(B); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); o = keep(bm, m, to)
    for p in o.data.polygons: p.use_smooth = len(p.vertices) == 4
    return o

def ring(m, c, axis, R, r, n=18, k=6, to="Body", a0=0, a1=360):
    """A ring or part of one (D-rings, chain links, tires' beads) round axis."""
    c, x = Vector(c), Vector(axis).normalized(); up = Vector((0, 0, 1)) if abs(x.z) < .95 else Vector((1, 0, 0)); y = up.cross(x).normalized(); z = x.cross(y)
    full = a1 - a0 >= 360; bm = bmesh.new(); rows = []
    for i in range(n if full else n + 1):
        t = math.radians(a0 + (a1 - a0) * i / n); d = y * math.cos(t) + z * math.sin(t)
        rows.append([bm.verts.new(W(*(c + d * (R + r * math.cos(q)) + x * r * math.sin(q)))) for q in [j * 2 * math.pi / k for j in range(k)]])
    for i in range(n):
        A, B = rows[i], rows[(i + 1) % len(rows)]
        for j in range(k): bm.faces.new((A[j], A[(j + 1) % k], B[(j + 1) % k], B[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); keep(bm, m, to, True)

def lathe(m, c, prof, n=36, to="Body", side=1, smooth=True):
    """Round about the left-right axis through c: prof = [(out, radius)], out counted away from the trailer."""
    c = Vector(c); bm = bmesh.new(); rows = []
    for o, r in prof: rows.append([bm.verts.new(W(c.x + r * math.cos(t), c.y + side * o, c.z + r * math.sin(t))) for t in [i * 2 * math.pi / n for i in range(n)]])
    for A, B in zip(rows, rows[1:]):
        for i in range(n): bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); o = keep(bm, m, to, smooth); return o

def plate(m, pts, s0, s1, to="Body", b=.004):
    """A flat shape drawn in side view [(f, u)], s0 to s1 thick."""
    bm = bmesh.new(); A = [bm.verts.new(W(f, s0, u)) for f, u in pts]; B = [bm.verts.new(W(f, s1, u)) for f, u in pts]; n = len(pts)
    bm.faces.new(A); bm.faces.new(B)
    for i in range(n): bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if b > 0: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=1, affect='EDGES', clamp_overlap=True)
    keep(bm, m, to)

def sheet(m, pts, to="Body"):
    """One flat panel."""
    bm = bmesh.new()
    for q in (pts, pts[::-1]): bm.faces.new([bm.verts.new(W(*p)) for p in q])      # seen from both sides
    keep(bm, m, to)

def tread(f0, f1, s0, s1, u, m="Cast", to="Body", step=.085):
    """The raised diamonds of treadplate, as little crossed ribs."""
    bm = bmesh.new(); i = 0; f = f0 + step / 2
    while f < f1 - .02:
        s = s0 + step / 2; j = 0
        while s < s1 - .02:
            a = math.radians(45 if (i + j) % 2 else -45); d = Vector((math.cos(a), math.sin(a), 0)) * .026; n = Vector((-d.y, d.x, 0)).normalized() * .006; c = Vector((f, s, u))
            v = [bm.verts.new(W(*(c + q))) for q in (d, n, -d, -n)]; t = bm.verts.new(W(*(c + Vector((0, 0, .004)))))
            for k in range(4): bm.faces.new((v[k], v[(k + 1) % 4], t))
            s += step; j += 1
        f += step; i += 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for fc in bm.faces:
        if fc.normal.z < 0: fc.normal_flip()
    keep(bm, m, to)

R, TW = .335, .215          # a 225/75R15 trailer tire
def wheel(name, f, s, side):
    """A trailer tire on a steel spoke wheel: hub, bolts, grease cap."""
    c = (f, s, R); h = TW / 2
    lathe("Tire", c, [(-h * .78, .205), (-h * .98, .24), (-h, .285), (-h * .86, .322), (-h * .66, .334)], to=name, side=side)
    lathe("Tire", c, [(h * .66, .334), (h * .86, .322), (h, .285), (h * .98, .24), (h * .78, .205)], to=name, side=side)
    for a, b in ((-.66, -.36), (-.30, -.03), (.03, .30), (.36, .66)): lathe("Tire", c, [(h * a, .322), (h * a, .335), (h * b, .335), (h * b, .322)], to=name, side=side, smooth=False)
    lathe("Tire", c, [(-h * .66, .324), (h * .66, .324)], to=name, side=side)
    lathe("Rim#D9DCE0", c, [(h * .80, .212), (h * .86, .205), (h * .72, .190), (h * .30, .182), (-h * .8, .178)], to=name, side=side)
    lathe("CastDark", c, [(-h * .1, .182), (-h * .1, .02)], to=name, side=side, smooth=False)
    for i in range(8):                                   # eight white spokes
        a = i * math.pi / 4; d = Vector((math.cos(a), 0, math.sin(a))); t = Vector((-d.z, 0, d.x))
        bm = bmesh.new(); pts = []
        for r, w, o in ((.055, .030, h * .34), (.120, .024, h * .44), (.188, .034, h * .36)):
            p = Vector((f, s + side * o, R)) + d * r; pts.append([bm.verts.new(W(*(p + t * w))), bm.verts.new(W(*(p - t * w))), bm.verts.new(W(*(p - t * w * .8 - Vector((0, side * .022, 0))))), bm.verts.new(W(*(p + t * w * .8 - Vector((0, side * .022, 0)))))])
        for A, B in zip(pts, pts[1:]):
            for k in range(4): bm.faces.new((A[k], A[(k + 1) % 4], B[(k + 1) % 4], B[k]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); keep(bm, "Rim#D9DCE0", name)
    lathe("Rim#D9DCE0", c, [(h * .30, .085), (h * .42, .080), (h * .46, .040)], 24, name, side)
    lathe("Chrome", c, [(h * .42, .040), (h * .80, .038), (h * .92, .026), (h * .95, .001)], 20, name, side)
    for i in range(6):
        a = i * math.pi / 3 + .3; rod("Chrome", (f + math.cos(a) * .062, s + side * h * .40, R + math.sin(a) * .062), (f + math.cos(a) * .062, s + side * h * .62, R + math.sin(a) * .062), .010, 6, name)

def axles(s, spread, u=.42):
    """Two axles on leaf springs, brake drums behind the wheels."""
    for f in (spread / 2, -spread / 2):
        rod("CastDark", (f, -s + .05, R), (f, s - .05, R), .038, 10)
        for e in (1, -1):
            rod("CastDark", (f, e * (s - .16), R), (f, e * (s - .10), R), .13, 20)
            for i in range(4): L = .33 - i * .06; beam("CastDark", (f - L, e * (s - .26), R + .065 + i * .011 + .03), (f, e * (s - .26), R + .035 + i * .011), .05, .009, .001); beam("CastDark", (f, e * (s - .26), R + .035 + i * .011), (f + L, e * (s - .26), R + .065 + i * .011 + .03), .05, .009, .001)
            box("CastDark", f - .05, f + .05, e * (s - .29), e * (s - .23), R - .05, R + .06)
    for e in (1, -1): box("CastDark", -.07, .07, e * (s - .29), e * (s - .23), R + .02, u + .08)

def coupler(f, deckf, half, u=.46):
    """The A-frame tongue, the ball coupler and its latch, chains, the breakaway cable box. f: where the ball sits."""
    for e in (1, -1):
        beam("Trim", (deckf - .5, e * half, u), (f - .30, e * .055, u), .055, .125)
    box("Trim", f - .46, f - .22, -.085, .085, u - .062, u + .062)
    plate("CastDark", [(f - .30, u + .02), (f - .30, u + .105), (f - .06, u + .115), (f + .045, u + .10), (f + .075, u + .05), (f + .06, u - .005), (f - .06, u - .01)], -.062, .062)
    rod("CastDark", (f, 0, u - .03), (f, 0, u + .125), .068, 18)
    plate("Chrome", [(f - .22, u + .115), (f - .20, u + .165), (f - .07, u + .155), (f - .03, u + .125)], -.022, .022)
    rod("Gold", (f - .12, -.075, u + .135), (f - .12, .075, u + .135), .007, 8)
    box("Trim", f - .78, f - .56, .10, .24, u + .03, u + .17, .012); box("Accent", f - .70, f - .64, .24, .243, u + .08, u + .13, 0)
    rod("Trim", (f - .56, .14, u + .05), (f - .10, .075, u + .03), .006, 6)

def jack(f, u=.46, to="Jack"):
    """The drop-leg jack in the A of the tongue. Its leg is a part of its own."""
    box("CastDark", f - .06, f + .06, -.06, .06, u - .05, u + .07)
    rod("Steel", (f, 0, u - .10), (f, 0, u + .46), .036, 16); rod("CastDark", (f, 0, u + .46), (f, 0, u + .52), .042, 16)
    rod("Steel", (f, 0, u + .49), (f, .13, u + .49), .009, 8); rod("Steel", (f, .13, u + .49), (f - .10, .13, u + .49), .009, 8); rod("Trim", (f - .10, .125, u + .49), (f - .10, .21, u + .49), .015, 10)
    rod("Cast", (f, 0, .02), (f, 0, u - .05), .028, 14, to); box("Cast", f - .09, f + .09, -.09, .09, 0, .016, .003, to)

def chain(a, b, sag, to="Body", n=13):
    """A hanging chain of real links."""
    a, b = Vector(a), Vector(b)
    def at(t): p = a.lerp(b, t); p.z -= sag * 4 * t * (1 - t); return p
    for i in range(n):
        p, q = at(i / n), at((i + 1) / n); d = (q - p).normalized(); side = Vector((0, 0, 1)).cross(d).normalized(); nn = side if i % 2 else d.cross(side)
        bm = bmesh.new(); rows = []; L = (q - p).length * .66; w = .013; c = (p + q) / 2; k = 10
        for j in range(k):
            t = j * 2 * math.pi / k; l = math.cos(t); m = math.sin(t); off = d * (l * L) + nn.cross(d) * (m * w); x = (d * l + nn.cross(d) * m).normalized()
            rows.append([bm.verts.new(W(*(c + off + x * .0042 * math.cos(r) + nn * .0042 * math.sin(r)))) for r in (0, math.pi / 2, math.pi, 3 * math.pi / 2)])
        for j in range(k):
            for r in range(4): bm.faces.new((rows[j][r], rows[j][(r + 1) % 4], rows[(j + 1) % k][(r + 1) % 4], rows[(j + 1) % k][r]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); keep(bm, "Steel", to, True)

def dring(f, s, u, m="Steel"):
    box("CastDark", f - .05, f + .05, s - .04, s + .04, u - .004, u + .008, .002); rod(m, (f, s - .034, u + .014), (f, s + .034, u + .014), .008, 8); ring(m, (f + .02, s, u + .018), (0.25, 0, 1), .036, .007, 14, 6)

def tape(f0, f1, s, u, side):
    """Red and white reflective tape."""
    n = max(2, round((f1 - f0) / .28)); L = (f1 - f0) / n
    for i in range(n): box("Accent" if i % 2 else "Accent.001", f0 + i * L, f0 + (i + 1) * L, s, s + side * .002, u - .022, u + .022, 0)

# ---------------------------------------------------------------- the open 18-footer
def open18():
    D, r0, dove, f1, H = .55, -2.75, -2.05, 2.75, 1.12; rear = .45; fb = 4.10
    # the frame: channel sides, crossmembers, tongue
    for e in (1, -1):
        for a, b, ua, ub in ((dove, f1, D - .10, D - .10), (r0, dove, rear - .10, D - .10)): beam("Paint", (a, e * (H - .03), ua), (b, e * (H - .03), ub), .06, .13)
        for a, b in ((r0 + .06, -.98), (.98, f1)):
            n = 5
            for i in range(n):                                                           # stake pockets and the rub rail they carry
                f = a + (b - a) * (i + .5) / n; uu = D if f > dove else rear + (D - rear) * (f - r0) / (dove - r0); box("Trim", f - .035, f + .035, e * H, e * (H + .05), uu - .13, uu - .02)
            ua = rear + .01 if a < dove else D; beam("Paint", (max(a, dove), e * (H + .055), D - .045), (b, e * (H + .055), D - .045), .012, .075, .002)
    x = dove + .25
    while x < f1: box("CastDark", x - .025, x + .025, -H + .05, H - .05, D - .13, D - .05, .003); x += .42
    box("Paint", f1 - .03, f1 + .05, -H - .03, H + .03, D - .17, D + .005)
    # the bump rail at the front
    for e in (1, -1): box("Paint", f1 - .02, f1 + .03, e * .98 - .025, e * .98 + .025, D, D + .30)
    box("Paint", f1 - .02, f1 + .03, -1.02, 1.02, D + .25, D + .30)
    # planks, each its own shade, and steel runners where the tires go
    n = 14; w = 2 * (H - .065) / n
    for i in range(n):
        s = -H + .065 + i * w; box(("Wood#9A7650", "Wood.001", "Wood.002")[(i * 7 + i // 3) % 3], dove, f1 - .035, s + .003, s + w - .003, D - .045, D, .004)
    for f in (-1.2, .1, 1.4, 2.4):
        for i in range(n): s = -H + .065 + (i + .5) * w; rod("Steel", (f, s, D - .002), (f, s, D + .002), .008, 8)
    # the dovetail, treadplate
    bm = None; dz = (D - rear) / (dove - r0)
    plate("Steel", [(r0, rear - .03), (r0, rear), (dove, D), (dove, D - .03)], -H + .05, H - .05, b=.002)
    for k in range(7):
        f = r0 + .07 + k * .095; u = rear + (f - r0) * dz; box("Steel", f - .008, f + .008, -H + .08, H - .08, u, u + .010, .002)
    # fenders: treadplate teardrops over both wheels
    for e in (1, -1):
        s0, s1 = H + .005, H + .29; prof = [(-1.00, .47), (-.86, .66), (-.66, .755), (.66, .755), (.86, .66), (1.00, .47)]
        for (a, ua), (b, ub) in zip(prof, prof[1:]):
            plate("Steel", [(a, ua), (b, ub), (b, ub + .008), (a, ua + .008)], e * s0, e * s1, b=0)
            plate("Steel", [(a, ua), (b, ub), (b, ub - .045), (a, ua - .045)], e * (s1 - .006), e * s1, b=0)
        tread(-.66, .66, min(e * s0, e * s1), max(e * s0, e * s1), .764)
        plate("Steel", [(-1.00, .42), (-1.00, .47), (-.86, .66), (-.66, .755), (.66, .755), (.86, .66), (1.00, .47), (1.00, .42)], e * H, e * (H + .006), b=0)
        for f in (-1.01, 1.01): box("Trim", f - .03, f + .03, e * H, e * (H + .27), .40, .46)
    axles(H + .17, .87); dr = H - .11
    for f in (-1.55, 2.45, .2): dring(f, dr, D); dring(f, -dr, D)
    for e in (1, -1): dring(-2.35, e * dr, rear + .4 * dz + .004)
    # tongue, winch on its post, toolbox, spare
    coupler(fb, f1 + .05, .80); jack(f1 + .62)
    box("CastDark", f1 + .02, f1 + .30, -.10, .10, D - .04, D + .06); rod("Steel", (f1 + .14, -.13, D + .13), (f1 + .14, .13, D + .13), .050, 18); rod("Steel", (f1 + .14, -.10, D + .13), (f1 + .14, .10, D + .13), .064, 18)
    for e in (1, -1): box("Accent", f1 + .05, f1 + .24, e * .13, e * .145, D + .05, D + .215, .010)
    box("CastDark", f1 + .07, f1 + .21, .145, .30, D + .07, D + .20, .02)
    box("Steel", f1 + .10, f1 + .46, -.66, -.22, .52, .82, .012); box("Steel", f1 + .085, f1 + .475, -.675, -.205, .82, .845, .006); box("CastDark", f1 + .475, f1 + .485, -.49, -.39, .74, .80, .003)
    rod("Trim", (f1 + .02, .66, .78), (f1 + .02, .66, .86), .03, 10)
    # lights: LED bars in the rear corners, ambers on the fenders, tape down the sides
    for e in (1, -1):
        box("Trim", r0 - .03, r0 + .01, e * .80, e * 1.13, rear - .135, rear - .02, .006); box("TailLens", r0 - .036, r0 - .028, e * .83, e * 1.02, rear - .11, rear - .045, .003, "BrakeLights"); box("HeadLens", r0 - .036, r0 - .028, e * 1.03, e * 1.10, rear - .11, rear - .045, .003)
        box("Indicator", -.05, .05, e * (H + .29), e * (H + .297), .715, .74, .002); box("Indicator", f1 - .30, f1 - .22, e * (H + .060), e * (H + .068), D - .06, D - .03, .002)
        tape(r0 + .75, -1.05, e * (H + .062), D - .045, e); tape(1.05, f1 - .35, e * (H + .062), D - .045, e)
    box("Trim", r0 - .03, r0 + .01, -.80, .80, rear - .12, rear - .03, .006)
    for i in (-1, 0, 1): box("TailLens", r0 - .036, r0 - .028, i * .09 - .03, i * .09 + .03, rear - .09, rear - .06, .002, "BrakeLights")
    box("Accent.001", r0 - .037, r0 - .028, -.62, -.32, rear - .18, rear - .03, .002)
    # the ramps: two ladders of angle iron joined by a bar, on a hinge at the rear edge, drawn lying down behind it
    L = 1.75; drop = math.asin((rear - .02) / L); ca, sa = math.cos(drop), math.sin(drop)
    def rp(l, u=0): return (r0 - .02 - l * ca + u * sa * -1, rear - .025 - l * sa + u * ca)
    for e in (1, -1):
        for s in (e * .42, e * 1.02):
            a, b = rp(0), rp(L); beam("Trim", (a[0], s, a[1]), (b[0], s, b[1]), .04, .05, .004, "Ramp")
        for i in range(12):
            a = rp(.07 + i * .147, .012); beam("Steel", (a[0], e * .44, a[1]), (a[0], e * 1.00, a[1]), .045, .022, .004, "Ramp")
        a = rp(.9, -.05); rod("Trim", (a[0], e * .42, a[1]), (a[0], e * 1.02, a[1]), .014, 8, "Ramp")
    rod("Steel", (r0 - .02, -1.06, rear - .025), (r0 - .02, 1.06, rear - .025), .016, 10, "Ramp")
    for e in (1, -1): ring("Spring", (r0 - .02, e * .22, rear - .025), (0, 1, 0), .035, .007, 14, 5, "Ramp"); ring("Spring", (r0 - .02, e * .25, rear - .025), (0, 1, 0), .035, .007, 14, 5, "Ramp"); ring("Spring", (r0 - .02, e * .28, rear - .025), (0, 1, 0), .035, .007, 14, 5, "Ramp")
    for i, f in enumerate((.435, -.435)):
        for e in (1, -1): wheel("Wheel_" + "FR"[i] + ("R" if e > 0 else "L"), f, e * (H + .15), e)
    chain((fb - .32, .06, .42), (fb + .20, .16, .40), .11, "Chains"); chain((fb - .32, -.06, .42), (fb + .20, -.16, .40), .11, "Chains")
    return dict(hinge=(r0 - .02, rear - .025))

# ---------------------------------------------------------------- the enclosed 24-footer
def enclosed24():
    D, r0, f1, nose, H, I, T = .50, -3.70, 3.60, 4.25, 1.295, 1.20, 2.66; fb = 5.45; C = T - .06; WB = (-.95, .95)
    # floor and frame
    box("CastDark", r0, f1, -H + .02, H - .02, D - .14, D - .03, .004)
    sheet("Deck", [(r0, -I, D), (f1, -I, D), (f1, I, D), (r0, I, D)]); sheet("Deck", [(f1, -I, D), (nose - .05, -.42, D), (nose - .05, .42, D), (f1, I, D)])
    q = .61                                                     # race-shop checkers, black and white
    for i in range(12):
        for j in range(4):
            if (i + j) % 2: f = r0 + .01 + i * q; g = min(f + q, f1 - .01); s = -I + .005 + j * (2 * I - .01) / 4; sheet("Deck.001", [(f, s, D + .002), (g, s, D + .002), (g, s + (2 * I - .01) / 4, D + .002), (f, s + (2 * I - .01) / 4, D + .002)])
    door = (2.35, 3.20)                                          # the walk-in door, on the curb side
    for e in (1, -1):
        out_ = e * H; cuts = [(r0, WB[0], D - .14, T), (WB[0], WB[1], .80, T), (WB[1], f1, D - .14, T)]
        for a, b, u0, u1 in cuts: box("Paint", a, b, out_ - e * .035, out_, u0, u1, .001)
        sheet("Hull", [(r0 + .03, e * I, D), (f1, e * I, D), (f1, e * I, C), (r0 + .03, e * I, C)][::e])
        k = r0 + .61
        while k < f1:                                            # panel seams with their screws
            if not WB[0] < k < WB[1] or True:
                u0 = .82 if WB[0] < k < WB[1] else D - .12; box("Paint", k - .022, k + .022, out_, out_ + e * .004, u0, T - .05, .001)
                for i in range(15):
                    u = u0 + .06 + i * (T - .14 - u0) / 14; rod("Chrome", (k, out_, u), (k, out_ + e * .008, u), .007, 6)
            k += .61
        box("Cast", r0, f1, out_ - e * .005, out_ + e * .016, T - .07, T + .015, .005); box("Cast", r0, WB[0], out_ - e * .005, out_ + e * .014, D - .155, D - .05, .004); box("Cast", WB[1], f1, out_ - e * .005, out_ + e * .014, D - .155, D - .05, .004)
        # wheel arch: a bright flare outside, a box inside
        prof = [(-.99, .36), (-.90, .62), (-.70, .80), (.70, .80), (.90, .62), (.99, .36)]
        for (a, ua), (b, ub) in zip(prof, prof[1:]): plate("Cast", [(a, ua), (b, ub), (b * .955, ub + .055 if ub > .5 else ub), (a * .955, ua + .055 if ua > .5 else ua)][::1], out_ - e * .01, out_ + e * .10, b=.003)
        for a, b, u0, u1 in ((WB[0], -.90, D - .14, .80), (.90, WB[1], D - .14, .80)): box("Paint", a, b, out_ - e * .03, out_ - e * .002, u0, u1, 0)
        box("Trim", -.94, .94, e * .98, e * (I + .03), D, .80, .012); box("CastDark", -.94, .94, e * .99, e * 1.0, .1, D, 0)
        # logistics track on both walls
        for u in (D + .42, D + 1.25):
            box("Steel", r0 + .15, f1 - .9, e * (I - .010), e * I, u - .055, u + .055, .002)
            g = r0 + .25
            while g < f1 - 1.0: box("Trim", g, g + .012, e * (I - .012), e * (I - .009), u - .034, u + .034, 0); g += .115
        box("HeadLens", r0 + .2, f1 - .2, e * (I - .16), e * (I - .12), C - .025, C - .008, .003, "Lights")
        # clearance lights and the tape
        for g in (r0 + .35, 0, f1 - .2): box("Indicator" if g > r0 + .5 else "TailLens", g - .05, g + .05, out_ + e * .016, out_ + e * .026, T - .045, T - .012, .003)
        tape(r0 + .05, WB[0] - .1, out_ + e * .015, D - .10, e); tape(WB[1] + .1, f1 - .05, out_ + e * .015, D - .10, e)
        # the V of the nose: panels, the treadplate stone guard
        A, B = (f1, e * H), (nose, e * .46)
        def vp(u0, u1, m, lift=0):
            n = Vector((A[1] - B[1], B[0] - A[0], 0)).normalized() * e; n = Vector((abs(n.x), e * abs(n.y), 0)) * lift
            pts = [(A[0] + n.x, A[1] + n.y, u0), (B[0] + n.x, B[1] + n.y, u0), (B[0] + n.x, B[1] + n.y, u1), (A[0] + n.x, A[1] + n.y, u1)]; sheet(m, pts[::-e])
        vp(D - .14, T, "Paint"); vp(D - .14, D + .60, "Cast", .004); beam("Cast", (f1, out_, D - .14), (f1, out_, T), .05, .05); beam("Cast", (nose, e * .46, D - .14), (nose, e * .46, T), .05, .05)
        sheet("Hull", [(f1, e * I, D), (nose - .05, e * .42, D), (nose - .05, e * .42, C), (f1, e * I, C)][::e])
        beam("Cast", (f1, out_, T - .03), (nose, e * .46, T - .03), .03, .08); beam("Cast", (f1, out_, D - .10), (nose, e * .46, D - .10), .03, .10)
    sheet("Paint", [(nose, .46, D - .14), (nose, -.46, D - .14), (nose, -.46, T), (nose, .46, T)][::-1]); sheet("Cast", [(nose + .004, .46, D - .14), (nose + .004, -.46, D - .14), (nose + .004, -.46, D + .60), (nose + .004, .46, D + .60)][::-1])
    sheet("Hull", [(nose - .05, -.42, D), (nose - .05, .42, D), (nose - .05, .42, C), (nose - .05, -.42, C)][::-1]); beam("Cast", (nose, -.46, T - .03), (nose, .46, T - .03), .03, .08)
    for s in (-.3, 0, .3): box("Indicator", nose + .01, nose + .024, s - .05, s + .05, T - .045, T - .012, .003)
    # roof, one piece with a slight bow, a vent, the ceiling
    N = 8; bow = [(-H + 2 * H * i / N, T + .045 * math.sin(math.pi * i / N)) for i in range(N + 1)]
    for (a, ua), (b, ub) in zip(bow, bow[1:]): sheet("Hull", [(r0, a, ua), (f1, a, ua), (f1, b, ub), (r0, b, ub)])
    for (a, ua), (b, ub) in zip(bow, bow[1:]): sheet("Hull", [(f1, a, ua), (nose, a * .46 / H, T + .002), (nose, b * .46 / H, T + .002), (f1, b, ub)])
    sheet("Hull", [(r0, -I, C), (r0, I, C), (f1, I, C), (f1, -I, C)]); sheet("Hull", [(f1, -I, C), (f1, I, C), (nose - .05, .42, C), (nose - .05, -.42, C)])
    box("Hull.001", .2, .62, -.21, .21, T + .03, T + .12, .02); box("Trim", .24, .58, -.17, .17, C - .02, C - .001, .004)
    # the rear frame and the ramp door, drawn lying down behind it
    for e in (1, -1): box("Cast", r0 - .03, r0 + .03, e * (I - .01), e * (H + .016), D - .155, T + .015, .006)
    box("Cast", r0 - .03, r0 + .03, -H, H, T - .17, T + .03, .006); box("CastDark", r0 - .03, r0 + .03, -H, H, D - .155, D - .005, .004)
    for e in (1, -1):
        for u in (D + .55, D + .70, D + .85): rod("TailLens", (r0 - .030, e * (I + .045), u), (r0 - .040, e * (I + .045), u), .035, 16, "BrakeLights")
        rod("HeadLens", (r0 - .030, e * (I + .045), D + .40), (r0 - .038, e * (I + .045), D + .40), .033, 16)
    for s in (-.9, -.1, 0, .1, .9): box("TailLens", r0 - .04, r0 - .028, s - .04, s + .04, T - .09, T - .06, .002)
    L = T - .18 - D; drop = math.asin((D - .02) / (L + .32)); ca, sa = math.cos(drop), math.sin(drop)
    def rp(l, u): return (r0 - .035 - l * ca - u * sa, D - .02 - l * sa + u * ca)
    def slab(m, l0, l1, s0, s1, u0, u1, b=.004, to="Ramp"):
        pts = [rp(l0, u0), rp(l1, u0), rp(l1, u1), rp(l0, u1)]; plate(m, pts, s0, s1, to, b)
    slab("Paint", 0, L, -I + .02, I - .02, -.045, -.004); slab("Wood#9A7650", .01, L - .01, -I + .05, I - .05, -.004, .004, 0); slab("Deck", .02, L - .02, -I + .07, I - .07, .004, .007, 0)
    for i in range(14): slab("Steel", .10 + i * .135, .115 + i * .135, -I + .09, I - .09, .007, .017, .002)
    slab("Steel", L, L + .32, -I + .06, I - .06, -.018, -.006, .002, "Flap")                                   # the flap at its end
    for e in (1, -1):
        slab("Cast", 0, L, e * (I - .05), e * (I - .015), -.052, .008)
        slab("Steel", .15, L - .1, e * .72 - .012, e * .72 + .012, -.075, -.050); slab("Chrome", L * .42, L * .46, e * .72 - .16 * (e > 0), e * .72 + .16 * (e < 0), -.085, -.07)
    rod("Steel", (r0 - .035, -I + .05, D - .02), (r0 - .035, I - .05, D - .02), .018, 10, "Ramp")
    a = rp(L * .62, -.047); b = rp(L * .30, -.047)
    for n, w in (("Accent", .46), ("Accent.001", .40)): slab(n, L * .55, L * .62, -w, w, -.048, -.045, 0)
    # the walk-in door on the right: frame, hinges, a bar latch, a step
    a, b = door; s = H
    for f0, f2, u0, u1 in ((a - .03, a, D - .05, 2.45), (b, b + .03, D - .05, 2.45), (a - .03, b + .03, 2.45, 2.48), (a - .03, b + .03, D - .08, D - .05)): box("Cast", f0, f2, s, s + .014, u0, u1, .003)
    box("Paint", a + .005, b - .005, s + .002, s + .012, D - .045, 2.445, .004)
    for u in (D + .2, 1.5, 2.25): rod("Cast", (b + .005, s + .018, u - .06), (b + .005, s + .018, u + .06), .012, 10)
    rod("Chrome", (a + .07, s + .030, D + .25), (a + .07, s + .030, 2.2), .010, 10); box("CastDark", a + .03, a + .11, s + .012, s + .034, 1.30, 1.44, .006); box("Chrome", a + .05, a + .30, s + .036, s + .046, 1.35, 1.38, .003)
    box("Steel", a + .1, b - .1, s - .05, s + .20, .30, .325, .004); [box("CastDark", f - .012, f + .012, s - .04, s + .0, .32, D - .05, .002) for f in (a + .15, b - .15)]
    # inside, up front: the race cabinets, a bench with a vise, four slicks on the rack, fuel jugs, the jack
    s0 = -I + .02; box("Accent", 2.55, 3.58, s0, s0 + .46, D + .01, D + .84, .012); box("Steel", 2.53, 3.60, s0, s0 + .49, D + .84, D + .88, .006)
    for i in range(3):
        for j in range(4): f = 2.58 + i * .33; u = D + .05 + j * .195; box("Accent", f, f + .31, s0 + .46, s0 + .474, u, u + .18, .005); box("Chrome", f + .03, f + .28, s0 + .474, s0 + .490, u + .145, u + .160, .003)
    box("Accent", 2.55, 3.58, s0, s0 + .32, D + 1.42, D + 1.95, .012)
    for i in range(3): f = 2.58 + i * .33; box("Accent", f, f + .31, s0 + .32, s0 + .334, D + 1.44, D + 1.93, .005); box("Chrome", f + .26, f + .275, s0 + .334, s0 + .350, D + 1.50, D + 1.62, .003)
    box("CastDark", 2.60, 2.82, s0 + .22, s0 + .40, D + .88, D + .97, .01); box("Accent.002", 2.63, 2.79, s0 + .26, s0 + .36, D + .97, D + 1.06, .01)
    rod("Steel", (2.71, s0 + .36, D + 1.0), (2.71, s0 + .52, D + 1.0), .012, 8)
    for i in range(7): f = 2.66 + i * .13; rod("Chrome", (f, s0 + .012, D + 1.02), (f, s0 + .012, D + 1.02 + .12 + .02 * (i % 3)), .008, 6); rod("Chrome", (f, s0 + .012, D + 1.14 + .02 * (i % 3)), (f, s0 + .022, D + 1.17 + .02 * (i % 3)), .016, 8)
    for i in range(4):
        for k in (0,):
            c = (3.22, -.62 + i * .42, C - .36)
            pr = [(-.13, .17), (-.145, .22), (-.14, .30), (-.12, .325), (.12, .325), (.14, .30), (.145, .22), (.13, .17)]; lathe("Tire", c, pr, 30); lathe("Cast", c, [(.10, .17), (.02, .15), (.02, .05), (.05, .03)], 20); lathe("Cast", c, [(-.10, .17), (-.05, .03)], 20)
    for f in (3.0, 3.44): rod("Steel", (f, -I, C - .66), (f, I, C - .66), .018, 8)
    for i, m in enumerate(("Accent", "Accent", "Accent.001")):
        f = nose - .55 + 0; s = .10 + i * .25 - .1; box(m, f, f + .28, s, s + .20, D + .005, D + .50, .03); rod("Trim", (f + .07, s + .10, D + .50), (f + .07, s + .10, D + .55), .028, 12); ring("Trim", (f + .18, s + .10, D + .50), (0, 1, 0), .06, .012, 10, 6, a0=0, a1=180)
    box("Accent.002", 3.05, 3.55, .55, .80, D + .07, D + .15, .02); rod("CastDark", (3.10, .5, D + .05), (3.10, .85, D + .05), .05, 14); rod("CastDark", (3.50, .5, D + .05), (3.50, .85, D + .05), .035, 14); rod("Chrome", (3.10, .675, D + .12), (2.75, .675, D + .95), .014, 8)
    for f in (-2.9, -1.3, 1.3, 2.3):
        for e in (1, -1): dring(f, e * .86, D + .002)
    axles(H + .0, .87, .38); coupler(fb, f1 + .2, .90); jack(fb - .75)
    for i, f in enumerate((.435, -.435)):
        for e in (1, -1): wheel("Wheel_" + "FR"[i] + ("R" if e > 0 else "L"), f, e * (H - .045), e)
    chain((fb - .32, .06, .42), (fb + .20, .16, .40), .11, "Chains"); chain((fb - .32, -.06, .42), (fb + .20, -.16, .40), .11, "Chains")
    return dict(hinge=(r0 - .035, D - .02))

def finish(name, d):
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root); tris = 0
    for n, objs in P.items():
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        if len(objs) > 1: bpy.ops.object.join()
        o = bpy.context.active_object; o.name = o.data.name = n; o.parent = root
        at = None
        if n.startswith("Wheel_"):
            b = [v.co for v in o.data.vertices]; at = Vector([(min(q[i] for q in b) + max(q[i] for q in b)) / 2 for i in range(3)])
        if n == "Ramp": at = W(d["hinge"][0], 0, d["hinge"][1])
        if at is not None: o.data.transform(Matrix.Translation(-at)); o.location = at
        o.data.calc_loop_triangles(); tris += len(o.data.loop_triangles); print("OBJ", n, len(o.data.loop_triangles), [m.name for m in o.data.materials])
    print("TRIS", name, tris)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, name + ".blend"))
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), use_selection=False, object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False, path_mode='STRIP')

for name, make in (("bl-tr-open", open18), ("bl-tr-enclosed", enclosed24)):
    if only and only != name: continue
    bpy.ops.wm.read_factory_settings(use_empty=True); MATS.clear(); P.clear(); finish(name, make())
