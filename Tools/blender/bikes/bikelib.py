"""Building blocks for the motorcycles. Meters. x = forward, y = left, z = up, ground at z 0.
Every shape goes into the group named by into("..."); each group becomes one object with its own pivot."""
import bpy, bmesh, math
from mathutils import Vector, Matrix

def srgb(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)

# name: color, metallic, roughness. The names are what the game turns into its own surfaces (BlenderCar.cs).
MATS = {
    "Paint": ("#B3121B", .5, .22), "Stripe": ("#F2F1EC", .2, .25), "Accent": ("#16181C", .3, .35), "Trim": ("#101012", 0, .6),
    "Carbon": ("#17181C", .2, .28), "Chrome": ("#E4E6EA", 1, .08), "Rim": ("#1B1C20", .7, .3), "Tire": ("#141415", 0, .85),
    "Caliper": ("#C9A13B", .3, .4), "Disc": ("#8A8B8E", .9, .4), "Glass": ("#101820", 0, .05), "HeadLens": ("#E9EEF5", 0, .05),
    "HeadHousing": ("#B5BCC6", .7, .15), "HeadBezel": ("#08080A", 0, .5), "TailLens": ("#7A0A0A", 0, .15), "Indicator": ("#FF9A2E", 0, .3),
    "Titanium": ("#8F88B0", 1, .2), "Leather": ("#1B1512", 0, .55), "Cast": ("#8D9096", .85, .42), "CastDark": ("#26282C", .6, .5),
    "Gold": ("#C9A24A", 1, .22), "Steel": ("#A9ADB3", 1, .25), "Gauge": ("#6FB6FF", 0, .3), "Copper": ("#A8653A", .9, .3), "Spring": ("#D8B400", .2, .4),
    "Blue": ("#2F6FD8", .5, .3),
}
_m = {}
def mat(n):
    if n in _m: return _m[n]
    base = n.split('#')[0]; col, metal, rough = MATS[base]
    if '#' in n: col = '#' + n.split('#')[1]
    m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; c = (*srgb(col), 1)
    b.inputs["Base Color"].default_value = c; b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = rough; m.diffuse_color = c
    if base in ("HeadLens", "TailLens", "Gauge", "Indicator"): b.inputs["Emission Color"].default_value = c; b.inputs["Emission Strength"].default_value = .6
    _m[n] = m; return m

GROUPS = {}; PIVOT = {}; NOW = ["Body"]; MOVE = [Matrix.Identity(4)]
def reset(): bpy.ops.wm.read_factory_settings(use_empty=True); _m.clear(); GROUPS.clear(); PIVOT.clear(); NOW[0] = "Body"; MOVE[0] = Matrix.Identity(4)
def into(g, pivot=None):
    NOW[0] = g
    if pivot is not None: PIVOT[g] = Vector(pivot)
class moved:
    """with moved(matrix): everything built inside is moved by it."""
    def __init__(s, m): s.m = m
    def __enter__(s): s.old = MOVE[0]; MOVE[0] = MOVE[0] @ s.m
    def __exit__(s, *a): MOVE[0] = s.old
class mirrored:
    """for s in mirrored(): built on both sides."""
def both(f):
    f(1); f(-1)

def _add(bm, m, bevel=0, seg=2, smooth=35, angle=30):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("p"); bm.to_mesh(me); bm.free(); me.materials.append(mat(m))
    o = bpy.data.objects.new("p", me); bpy.context.scene.collection.objects.link(o)
    if bevel > 0:
        b = o.modifiers.new("B", 'BEVEL'); b.width = bevel; b.segments = seg; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(angle); b.use_clamp_overlap = True
    o["smooth"] = smooth; o.matrix_world = MOVE[0].copy()
    GROUPS.setdefault(NOW[0], []).append(o); return o

# ---------- Lines ----------
def smooth(P, k=6, closed=False):
    """A rounded line through the points."""
    P = [Vector(p) for p in P]; n = len(P)
    if n < 3: return P
    out = []
    g = (lambda i: P[i % n]) if closed else (lambda i: P[max(0, min(n - 1, i))] if 0 <= i < n else (P[0] * 2 - P[1] if i < 0 else P[-1] * 2 - P[-2]))
    for i in range(n if closed else n - 1):
        a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2)
        for j in range(k):
            t = j / k; out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    if not closed: out.append(P[-1])
    return out

def lerp(vals, t):
    if not isinstance(vals, (list, tuple)): return vals
    f = t * (len(vals) - 1); i = min(int(f), len(vals) - 2); return vals[i] + (vals[i + 1] - vals[i]) * (f - i)

def tube(P, r, m, n=12, k=4, closed=False, curve=True, flat=1, cap=True):
    """A pipe along a line. r may be a list, spread along it."""
    Q = smooth(P, k, closed) if curve else [Vector(p) for p in P]
    n = max(5, n * 3 // 4); N = len(Q); bm = bmesh.new(); rings = []; up = None
    for i, q in enumerate(Q):
        a = Q[(i - 1) % N] if closed or i > 0 else q; b = Q[(i + 1) % N] if closed or i < N - 1 else q
        d = (b - a).normalized()
        if up is None: up = Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((1, 0, 0))
        s = d.cross(up).normalized(); up = s.cross(d).normalized(); rr = lerp(r, i / max(1, N - 1))
        rings.append([bm.verts.new(q + s * (rr * math.cos(2 * math.pi * j / n)) + up * (rr * flat * math.sin(2 * math.pi * j / n))) for j in range(n)])
    for i in range(N if closed else N - 1):
        A, B = rings[i], rings[(i + 1) % N]
        for j in range(n): bm.faces.new((A[j], A[(j + 1) % n], B[(j + 1) % n], B[j]))
    if not closed and cap: bm.faces.new(rings[0]); bm.faces.new(rings[-1])
    return _add(bm, m)

def rod(a, b, r, m, n=12, r2=None): return tube([a, b], [r, r if r2 is None else r2], m, n, curve=False)

def spin(c, axis, prof, m, n=32, smooth=35, closed=False, a0=0, a1=2 * math.pi):
    """Turned shape: [(along, radius), ...] about an axis through c."""
    c = Vector(c); ax = Vector(axis).normalized(); q = ax.to_track_quat('Z', 'Y').to_matrix()
    full = abs(a1 - a0 - 2 * math.pi) < 1e-6; bm = bmesh.new(); rings = []; cnt = n if full else n + 1
    for al, r in prof:
        rings.append([bm.verts.new(c + q @ Vector((max(r, 1e-5) * math.cos(a0 + (a1 - a0) * j / n), max(r, 1e-5) * math.sin(a0 + (a1 - a0) * j / n), al))) for j in range(cnt)])
    L = len(rings)
    for i in range(L if closed else L - 1):
        A, B = rings[i], rings[(i + 1) % L]
        for j in range(n): bm.faces.new((A[j], A[(j + 1) % cnt], B[(j + 1) % cnt], B[j]))
    if not closed:
        if prof[0][1] > 1e-4 and full: bm.faces.new(rings[0])
        if prof[-1][1] > 1e-4 and full: bm.faces.new(rings[-1])
    return _add(bm, m, smooth=smooth)

def disc(c, axis, r, w, m, n=24, bevel=.003): return spin(c, axis, [(-w / 2, r - bevel), (-w / 2 + bevel, r), (w / 2 - bevel, r), (w / 2, r - bevel)], m, n)
def ball(c, r, m, n=16, flat=(1, 1, 1)):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=n, v_segments=max(6, n * 2 // 3), radius=1)
    for v in bm.verts: v.co = Vector(c) + Vector((v.co.x * r * flat[0], v.co.y * r * flat[1], v.co.z * r * flat[2]))
    return _add(bm, m, smooth=60)
def bolt(c, axis, r=.008, h=.006, m="Steel"): return spin(c, axis, [(0, r), (h * .7, r), (h, r * .75)], m, 6, smooth=20)

def box(c, s, m, bevel=.004, rot=None, seg=2):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    R = Matrix.Identity(3) if rot is None else rot
    for v in bm.verts: v.co = Vector(c) + R @ Vector((v.co.x * s[0], v.co.y * s[1], v.co.z * s[2]))
    return _add(bm, m, bevel, seg)

def rounded(pts, r=0, n=5):
    out = []; N = len(pts)
    for i, p in enumerate(pts):
        rad = p[2] if len(p) > 2 else r; P = Vector(p[:2]); a = Vector(pts[i - 1][:2]) - P; b = Vector(pts[(i + 1) % N][:2]) - P; la, lb = a.length, b.length
        if rad <= 0 or la < 1e-6 or lb < 1e-6: out.append(P); continue
        a /= la; b /= lb; ang = math.acos(max(-1, min(1, a.dot(b))))
        if ang > math.radians(174): out.append(P); continue
        d = min(rad / math.tan(ang / 2), la * .48, lb * .48); s, e = P + a * d, P + b * d
        for k in range(n + 1): t = k / n; out.append((1 - t) ** 2 * s + 2 * t * (1 - t) * P + t * t * e)
    return out

def plate(pts, y0, y1, m, r=.01, bevel=.003, holes=(), n=5):
    """A side outline (x, z) with thickness from y0 to y1."""
    p = rounded(pts, r, n); bm = bmesh.new()
    a = [bm.verts.new((q[0], y0, q[1])) for q in p]; b = [bm.verts.new((q[0], y1, q[1])) for q in p]
    bm.faces.new(a); bm.faces.new(list(reversed(b)))
    for i in range(len(p)): j = (i + 1) % len(p); bm.faces.new((a[i], b[i], b[j], a[j]))
    return _add(bm, m, bevel, 2)

def loft(st, m, n=28, k=5, cap=True, axis='x', y=0, smooth_deg=50):
    """Skin over cross sections along x: (x, z middle, half width, up, down, squareness above, below)."""
    st = [tuple(s) + (2.4,) * (7 - len(s)) for s in st]
    V = [Vector(s[:3]) for s in st]; W = [Vector((s[3], s[4], 0)) for s in st]; E = [Vector((s[5], s[6], 0)) for s in st]
    A, B, C = smooth(V, k), smooth(W, k), smooth(E, k); bm = bmesh.new(); rings = []
    for a, b, e in zip(A, B, C):
        ring = []
        for j in range(n):
            t = 2 * math.pi * j / n; c, s = math.cos(t), math.sin(t); p = max(1.2, e.x if s > 0 else e.y)
            ring.append(bm.verts.new((a.x, y + max(.0005, a.z) * math.copysign(abs(c) ** (2 / p), c), a.y + (max(.0005, b.x) if s > 0 else max(.0005, b.y)) * math.copysign(abs(s) ** (2 / p), s))))
        rings.append(ring)
    for P, Q in zip(rings, rings[1:]):
        for j in range(n): bm.faces.new((P[j], P[(j + 1) % n], Q[(j + 1) % n], Q[j]))
    if cap: bm.faces.new(rings[0]); bm.faces.new(rings[-1])
    return _add(bm, m, smooth=smooth_deg)

def shell(rows, m, thick=.004, k=4, side=None, smooth_deg=50):
    """A curved panel through a grid of points (rows of the same length), with real thickness."""
    G = [smooth(r, k) for r in rows]; cols = [smooth([g[i] for g in G], k) for i in range(len(G[0]))]; bm = bmesh.new()
    v = [[bm.verts.new(p) for p in c] for c in cols]
    for i in range(len(v) - 1):
        for j in range(len(v[0]) - 1): bm.faces.new((v[i][j], v[i + 1][j], v[i + 1][j + 1], v[i][j + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = _add(bm, m, smooth=smooth_deg); s = o.modifiers.new("S", 'SOLIDIFY'); s.thickness = thick; s.offset = 0; return o

def fender(c, r, a0, a1, w, m, drop=.03, steps=22, thick=.005, crown=.35, n=11, tip=None):
    """A mudguard over a wheel: arc from a0 to a1 degrees (0 = ahead, 90 = up)."""
    rows = []
    for i in range(steps + 1):
        a = math.radians(a0 + (a1 - a0) * i / steps); hw = w / 2 * (1 if tip is None else lerp(tip, i / steps)); row = []
        for j in range(n):
            t = -1 + 2 * j / (n - 1); rr = r - drop * abs(t) ** 2.6 * (1 if abs(t) < .99 else 1.25); row.append(Vector((c[0] + rr * math.cos(a), hw * math.sin(t * math.pi / 2) if True else hw * t, c[1] + rr * math.sin(a))))
        rows.append(row)
    return shell(rows, m, thick, k=1)

def decal(on, outline, side, m, lift=.0016, k=5, nx=16, nz=5):
    """Paintwork laid onto a skin from the side. outline: top edge and bottom edge, both as (x, z) front to back."""
    from mathutils.bvhtree import BVHTree
    bpy.context.view_layer.update(); dep = bpy.context.evaluated_depsgraph_get(); trees = []
    for o in (on if isinstance(on, (list, tuple)) else [on]):
        e = o.evaluated_get(dep); me = e.to_mesh(); me.transform(o.matrix_world); trees.append(BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(q.vertices) for q in me.polygons])); e.to_mesh_clear()
    top, bot = [smooth([Vector((p[0], 0, p[1])) for p in e], k) for e in outline]
    def along(E, t): f = t * (len(E) - 1); i = min(int(f), len(E) - 2); return E[i].lerp(E[i + 1], f - i)
    bm = bmesh.new(); grid = []
    for i in range(nx + 1):
        row = []
        for j in range(nz + 1):
            q = along(top, i / nx).lerp(along(bot, i / nx), j / nz); best = None
            for t in trees:
                h = t.ray_cast(Vector((q.x, side * 2, q.z)), Vector((0, -side, 0)))
                if h[0] is not None and (best is None or h[0].y * side > best.y * side): best = h[0]
            row.append(bm.verts.new((q.x, best.y + side * lift, q.z)) if best is not None and best.y * side > .02 else None)
        grid.append(row)
    for i in range(nx):
        for j in range(nz):
            v = [grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]]
            if all(v): f = bm.faces.new(v if side < 0 else v[::-1]); f.normal_update(); (f.normal.y * side < 0) and f.normal_flip()
    me = bpy.data.meshes.new("d"); bm.to_mesh(me); bm.free(); me.materials.append(mat(m)); o = bpy.data.objects.new("d", me); bpy.context.scene.collection.objects.link(o); o["smooth"] = 60; GROUPS.setdefault(NOW[0], []).append(o); return o

# ---------- Wheels ----------
def tire(c, R, rr, w, grooves=True, m="Tire", square=.75):
    """Rounded bike tire, with tread cuts drawn as darker grooves pressed in."""
    c = Vector(c); N = 60; prof = []
    h = R - rr
    for i in range(13):
        t = -1 + 2 * i / 12; a = t * math.pi * .62
        prof.append((math.sin(a) / math.sin(math.pi * .62) * w * .43 if abs(t) > .8 else math.sin(a) * w / 2, R - h * (1 - math.cos(a)) / (1 - math.cos(math.pi * .62)) * 1.0))
    prof += [(w * .36, rr - .004), (-w * .36, rr - .004)]
    o = spin(c, (0, 1, 0), prof, m, N, closed=True, smooth=60)
    if grooves:
        for i in range(18):
            for s in (1, -1):
                a = 2 * math.pi * (i + (.5 if s < 0 else 0)) / 18; P = []
                for q in range(5):
                    u = q / 4; yy = s * w * (.06 + .36 * u); b = a + .16 * u; ry = R - h * (1 - math.sqrt(max(0, 1 - (yy / (w / 2)) ** 2))) * .72 + .0006
                    P.append(c + Vector((ry * math.cos(b), yy, ry * math.sin(b))))
                tube(P, [.0012, .0032, .0032, .0012], "HeadBezel", 5, 2, flat=.35)
    return o

def rim_ring(c, rr, w, m="Rim"):
    c = Vector(c); t = .012
    return spin(c, (0, 1, 0), [(-w / 2, rr), (-w / 2, rr - .009), (-w * .38, rr - .016), (-w * .3, rr - .034), (w * .3, rr - .034), (w * .38, rr - .016), (w / 2, rr - .009), (w / 2, rr), (w * .4, rr + .004), (-w * .4, rr + .004)], m, 56, closed=True)

def cast_wheel(c, rr, w, m, spokes=5, split=.0, hub=.045, r0=.03, r1=None, thick=.026, lean=0.0, taper=(.05, .026)):
    """Cast or forged spokes from the hub to the rim."""
    c = Vector(c); r1 = rr - .028 if r1 is None else r1
    for i in range(spokes):
        for s in ((1, -1) if split else (0,)):
            a = 2 * math.pi * i / spokes; bm = bmesh.new(); rows = []
            for q in range(6):
                u = q / 5; r = r0 + (r1 - r0) * u; off = s * split * u + lean * u; hw = taper[0] / 2 + (taper[1] - taper[0]) / 2 * u; th = thick * (1.25 - .45 * u)
                d = Vector((math.cos(a + off / max(.12, 1)), 0, math.sin(a + off))); d = Vector((math.cos(a + off), 0, math.sin(a + off))); t = Vector((-d.z, 0, d.x))
                p = c + d * r; rows.append([bm.verts.new(p + t * (hw * x) + Vector((0, th * y, 0))) for x, y in ((-1, -.55), (-.55, -1), (.55, -1), (1, -.55), (1, .55), (.55, 1), (-.55, 1), (-1, .55))])
            for A, B in zip(rows, rows[1:]):
                for j in range(8): bm.faces.new((A[j], A[(j + 1) % 8], B[(j + 1) % 8], B[j]))
            bm.faces.new(rows[0]); bm.faces.new(rows[-1]); _add(bm, m)
    spin(c, (0, 1, 0), [(-w * .42, hub * .6), (-w * .42, hub * .9), (-w * .25, hub), (w * .25, hub), (w * .42, hub * .9), (w * .42, hub * .6)], m, 28)

def wire_wheel(c, rr, w, n=40, m="Chrome", hub=.034, wide=None, r=.0021):
    c = Vector(c); wide = w * .42 if wide is None else wide
    spin(c, (0, 1, 0), [(-wide, hub * .6), (-wide, hub * 1.35), (-wide * .82, hub * 1.4), (-wide * .7, hub), (wide * .7, hub), (wide * .82, hub * 1.4), (wide, hub * 1.35), (wide, hub * .6)], m, 28)
    for i in range(n):
        s = 1 if i % 2 else -1; a = 2 * math.pi * i / n; lean = .42 * (1 if (i // 2) % 2 else -1)
        p = c + Vector((math.cos(a - lean) * hub * 1.25, s * wide * .8, math.sin(a - lean) * hub * 1.25)); q = c + Vector((math.cos(a) * (rr - .03), s * w * .06, math.sin(a) * (rr - .03)))
        rod(p, q, r, m, 5); rod(q + (p - q).normalized() * .018, q, r * 1.7, "Steel", 6)

def brake_disc(c, y, r, m="Disc", petal=False, hub="Accent", r_in=.6, holes=24, t=.005):
    c = Vector(c); c.y = y; N = 64; bm = bmesh.new(); rings = []
    for yy, inner in ((-t / 2, 0), (-t / 2, 1), (t / 2, 1), (t / 2, 0)):
        ring = []
        for j in range(N):
            a = 2 * math.pi * j / N; R = (r * r_in if inner else r) + (petal and .007 * (1 if (j // 4) % 2 else -1) or 0) * (.6 if inner else 1)
            ring.append(bm.verts.new((c.x + R * math.cos(a), c.y + yy, c.z + R * math.sin(a))))
        rings.append(ring)
    for i in range(4):
        A, B = rings[i], rings[(i + 1) % 4]
        for j in range(N): bm.faces.new((A[j], A[(j + 1) % N], B[(j + 1) % N], B[j]))
    _add(bm, m)
    for j in range(holes):
        a = 2 * math.pi * j / holes; R = r * (.72 + .09 * (j % 3)); disc((c.x + R * math.cos(a), c.y, c.z + R * math.sin(a)), (0, 1, 0), .0055, t + .0012, "HeadBezel", 8, .0003)
    for j in range(8):
        a = 2 * math.pi * j / 8
        rod((c.x + .045 * math.cos(a), c.y, c.z + .045 * math.sin(a)), (c.x + r * (r_in + .03) * math.cos(a + .12), c.y, c.z + r * (r_in + .03) * math.sin(a + .12)), .007, hub, 8)
        disc((c.x + r * (r_in + .02) * math.cos(a + .12), c.y, c.z + r * (r_in + .02) * math.sin(a + .12)), (0, 1, 0), .010, t + .006, "Steel", 12)
    spin(c, (0, 1, 0), [(-.007, .052), (.007, .052)], hub, 24)

def caliper(c, r, y, ang, m="Caliper", L=.115, w=.034, H=.052):
    """Sits over the edge of a disc at an angle (degrees, 0 = ahead of the hub)."""
    a = math.radians(ang); d = Vector((math.cos(a), 0, math.sin(a))); p = Vector((c[0], y, c[2])) + d * (r - .022); R = Matrix(((d.z, 0, d.x), (0, 1, 0), (-d.x, 0, d.z)))
    for s in (1, -1): box(p + Vector((0, s * (w * .5 + .001), 0)), (L, w * .55, H), m, .008, R, 3)
    box(p + d * (H * .42), (L * .9, w * 1.5, H * .32), m, .006, R, 3)
    for q in (-.3, .3):
        bolt(p + R @ Vector((q * L, (w + .002) * (1 if y > 0 else -1), 0)), (0, 1 if y > 0 else -1, 0), .011, .005, "Steel")

def chain(a, ra, b, rb, y, m="Steel"):
    """Chain round two sprockets in the x-z plane."""
    a, b = Vector(a), Vector(b); d = (b - a); L = d.length; u = d / L; n = Vector((-u.z, 0, u.x))
    P = []
    for s in (1, -1):
        p, q = (a + n * ra, b + n * rb) if s > 0 else (b - n * rb, a - n * ra); k = int((q - p).length / .0165); P += [p + (q - p) * (i / k) for i in range(k)]
        c, r, f = (b, rb, n) if s > 0 else (a, ra, -n); e = u if s > 0 else -u; k = int(math.pi * r / .0165)
        P += [c + f * (r * math.cos(math.pi * i / k)) + e * (r * math.sin(math.pi * i / k)) for i in range(k)]
    N = len(P)
    for i in range(N):
        p, q = P[i], P[(i + 1) % N]; w = .0065 if i % 2 else .0045
        for s in (1, -1):
            o = Vector((0, y + s * w, 0)); dd = (q - p).normalized(); nn = Vector((-dd.z, 0, dd.x)) * .0052; bm = bmesh.new()
            vs = [bm.verts.new(x + o + Vector((0, yy, 0))) for yy in (-.0009, .0009) for x in (p - nn - dd * .003, q - nn + dd * .003, q + nn + dd * .003, p + nn - dd * .003)]
            for f in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)): bm.faces.new([vs[z] for z in f])
            _add(bm, m)
def sprocket(c, r, y, m="Gold", teeth=42, w=.006):
    c = Vector(c); c.y = y; bm = bmesh.new(); N = teeth * 2; R = []
    for yy, inn in ((-w / 2, 0), (-w / 2, 1), (w / 2, 1), (w / 2, 0)): R.append([bm.verts.new((c.x + ((r * .55 if inn else r + (.004 if j % 2 else -.003)) * math.cos(2 * math.pi * j / N)), c.y + yy, c.z + ((r * .55 if inn else r + (.004 if j % 2 else -.003)) * math.sin(2 * math.pi * j / N)))) for j in range(N)])
    for i in range(4):
        for j in range(N): bm.faces.new((R[i][j], R[i][(j + 1) % N], R[(i + 1) % 4][(j + 1) % N], R[(i + 1) % 4][j]))
    _add(bm, m)
    for j in range(5): a = 2 * math.pi * j / 5; rod((c.x + .03 * math.cos(a), c.y, c.z + .03 * math.sin(a)), (c.x + r * .62 * math.cos(a), c.y, c.z + r * .62 * math.sin(a)), .008, m, 8); bolt((c.x + r * .62 * math.cos(a), c.y + w / 2, c.z + r * .62 * math.sin(a)), (0, 1, 0))

def coil(a, b, r, wire, turns, m="Spring", n=8):
    a, b = Vector(a), Vector(b); d = b - a; q = d.normalized().to_track_quat('Z', 'Y').to_matrix(); N = int(turns * 10)
    return tube([a + d * (i / N) + q @ Vector((r * math.cos(2 * math.pi * turns * i / N), r * math.sin(2 * math.pi * turns * i / N), 0)) for i in range(N + 1)], wire, m, n, curve=False)
def shock(a, b, r=.026, m="Spring", body="Gold", turns=7):
    a, b = Vector(a), Vector(b); rod(a, a + (b - a) * .55, r * .62, body, 16); rod(a + (b - a) * .5, b, r * .35, "Steel", 12)
    coil(a + (b - a) * .16, a + (b - a) * .86, r, r * .2, turns, m)
    for p in (.13, .89): disc(a + (b - a) * p, b - a, r * 1.2, .008, "Accent", 20)
    for p in (a, b): disc(p, (0, 1, 0), r * .55, .03, "Accent", 16)

def hollow(p, d, r, m, inner="HeadBezel", L=.05, lip=.004):
    """The open end of a pipe."""
    p, d = Vector(p), Vector(d).normalized()
    spin(p, d, [(-L, r), (0, r), (lip * .5, r - lip * .3), (0, r - lip), (-L * .9, r - lip)], m, 24); disc(p - d * (L * .8), d, r - lip, .002, inner, 20, .0003)

def finish(out_fbx=None, blend=None, scale=1):
    """Joins every group into one object with its pivot, faced for the game, and writes the file."""
    sc = bpy.context.scene; dep = bpy.context.evaluated_depsgraph_get(); total = 0; res = []
    for g, objs in GROUPS.items():
        bm = bmesh.new(); mats = []
        for o in objs:
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dep)); me.transform(o.matrix_world)
            if o.matrix_world.determinant() < 0: me.flip_normals()
            nm = o.data.materials[0].name
            if nm not in mats: mats.append(nm)
            k = mats.index(nm); f0 = len(bm.faces); bm.from_mesh(me); bm.faces.ensure_lookup_table(); lim = math.radians(o["smooth"])
            new = bm.faces[f0:]
            for f in new: f.material_index = k; f.smooth = True
            es = {e for f in new for e in f.edges}
            for e in es: e.smooth = len(e.link_faces) == 2 and e.calc_face_angle(0) < lim
            bpy.data.meshes.remove(me)
        pv = PIVOT.get(g, Vector((0, 0, 0)))
        for v in bm.verts: p = v.co - pv; v.co = Vector((p.y, -p.x, p.z)) if out_fbx else p
        bmesh.ops.triangulate(bm, faces=bm.faces); total += len(bm.faces)
        me = bpy.data.meshes.new(g); bm.to_mesh(me); bm.free()
        for nm in mats: me.materials.append(mat(nm))
        ob = bpy.data.objects.new(g, me); ob.location = Vector((pv.y, -pv.x, pv.z)) if out_fbx else pv; res.append(ob)
    for objs in GROUPS.values():
        for o in objs: bpy.data.objects.remove(o)
    for ob in res: ob.name = ob.data.name; sc.collection.objects.link(ob)
    print("TRIS", total, {o.name: len(o.data.polygons) for o in res})
    if out_fbx:
        bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=False, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                                 axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', use_mesh_modifiers=False, add_leaf_bones=False, path_mode='STRIP')
    if blend: bpy.ops.wm.save_as_mainfile(filepath=blend)
    return res
