"""The Skylark, the four-seat high-wing plane you fly from Eastgate Field, built from Python.

    pip install bpy==5.1.2
    python paint.py OUT             # paint.png (body, wings, tail) and dials.png (gauge faces, radios)
    python skylark.py OUT [--look]  # OUT/bl-skylark.fbx, and with --look pictures of it

Built with the nose toward +Y, right wing toward +X, Z up, meters, wheels on z = 0.
With --twin it builds the Kestrel instead (paint.py --twin first): the same cockpit in a longer body with six
seats behind the pilots, a low wing with an engine on each side and a T-tail. OUT/bl-kestrel.fbx.
In Unity it faces +Z. An original design: no real maker's shape, name or badge.

Game pieces (LifeSkylark.cs moves them by name): Body, Glass, Cabin, Panel, Dials, Screen, Lamps,
FlapL/R, AileronL/R (pivot on the hinge), Elevator, Rudder, Prop (the spinner), Blades (the still ones), Disc (what a
spinning one looks like), YokeL/R (pivot where the shaft meets the panel), WheelL/R/N.
"""
import bpy, bmesh, math, sys, os
from mathutils import Vector as V, Matrix

OUT = sys.argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
SC = bpy.context.scene
PI = math.pi
TWIN = '--twin' in sys.argv
EXT = 2.4 if TWIN else 0        # how much longer the twin's cabin is; everything behind it moves back this far
GROUPS, PIVOT = {}, {}
PLAIN = [.985, .985]          # a plain white spot on the paint sheet, for small parts

def mat(name, rgb, rough=.4, metal=0, alpha=1, tex=None):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*rgb, 1); b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal; b.inputs['Alpha'].default_value = alpha
    if tex and '--look' in sys.argv:
        t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(os.path.join(OUT, tex)))
        m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    m.diffuse_color = (*rgb, 1)
    return m

M = {n: mat(n, *a) for n, a in dict(
    Livery=((.86, .87, .88), .3, 0, 1, 'paint-twin.png' if TWIN else 'paint.png'), Glass=((.05, .07, .10), .05, 0, .35), Liner=((.50, .50, .49), .8), Leather=((.035, .032, .032), .6),
    Seat=((.30, .20, .13), .65), Panel=((.045, .049, .058), .6), Dials=((.1, .1, .1), .5, 0, 1, 'dials.png'), Screen=((.6, .75, .6), .5), Chrome=((.75, .77, .80), .2, .9),
    Alloy=((.42, .43, .45), .4, .7), Tire=((.012, .012, .013), .85), Dark=((.012, .013, .015), .5), Carpet=((.06, .065, .08), .95), RedKnob=((.55, .03, .02), .4),
    LensRed=((.8, .02, .02), .2), LensGreen=((.02, .7, .1), .2), LensWhite=((.9, .9, .85), .1), Disc=((.05, .05, .06), .5, 0, .12), Gold=((.8, .44, .03), .35)).items()}

def add(group, name, verts, faces, mats, idx=None, smooth=True, uv=None):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces)
    for m in (mats if isinstance(mats, (list, tuple)) else [mats]): me.materials.append(M[m])
    if idx: me.polygons.foreach_set('material_index', idx)
    me.polygons.foreach_set('use_smooth', [smooth] * len(me.polygons))
    l = me.uv_layers.new(name='UVMap')
    if uv:
        for p in me.polygons:
            for li in p.loop_indices: l.data[li].uv = uv(me.vertices[me.loops[li].vertex_index].co, p)
    else: l.data.foreach_set('uv', PLAIN * len(l.data))
    me.update(); o = bpy.data.objects.new(name, me); SC.collection.objects.link(o)
    GROUPS.setdefault(group, []).append(o)
    return o

def outward(o):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); return o

def use(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o

def apply(o):
    use(o)
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)

def box(g, c, s, m, rot=(0, 0, 0), bevel=.008, seg=2):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=s, verts=bm.verts)
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(s) * .45), segments=seg, profile=.5, affect='EDGES')
    from mathutils import Euler
    bmesh.ops.transform(bm, matrix=Matrix.Translation(c) @ Euler(rot).to_matrix().to_4x4(), verts=bm.verts)
    me = bpy.data.meshes.new('box'); bm.to_mesh(me); bm.free(); me.materials.append(M[m]); me.uv_layers.new(name='UVMap').data.foreach_set('uv', PLAIN * len(me.loops))
    for p in me.polygons: p.use_smooth = False
    o = bpy.data.objects.new('box', me); SC.collection.objects.link(o); GROUPS.setdefault(g, []).append(o); return o

def lathe(g, a, b, prof, m, n=20, squash=1, flat=None):
    """Rings of radius r at t along a->b. squash flattens it across 'flat'."""
    a, b = V(a), V(b); f = (b - a).normalized(); side = V(flat) if flat else (V((0, 0, 1)) if abs(f.z) < .9 else V((1, 0, 0)))
    x = side.cross(f).normalized(); y = f.cross(x); vs, fs = [], []
    for t, r in prof:
        c = a.lerp(b, t)
        for i in range(n): w = 2 * PI * i / n; vs.append(c + x * math.cos(w) * r + y * math.sin(w) * r * squash)
    for k in range(len(prof) - 1):
        for i in range(n): fs.append((k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i))
    fs += [tuple(reversed(range(n))), tuple(range((len(prof) - 1) * n, len(prof) * n))]
    o = outward(add(g, 'lathe', vs, fs, m))
    for p in o.data.polygons: p.use_smooth = len(p.vertices) == 4
    crease(o); return o

def crease(o, deg=38):
    """Hard edges where faces meet sharply, smooth elsewhere."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    for e in bm.edges: e.smooth = not (len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(deg))
    for f in bm.faces: f.smooth = True
    bm.to_mesh(o.data); bm.free(); return o

def tube(g, a, b, r, m, squash=1, n=14, flat=None): return lathe(g, a, b, [(0, r), (1, r)], m, n, squash, flat)

def ball(g, c, s, m, n=20, rot=None):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=n, v_segments=max(6, n // 2), radius=1)
    mt = Matrix.Translation(c) @ (rot.to_4x4() if rot else Matrix.Identity(4)) @ Matrix.Diagonal((*s, 1)); bmesh.ops.transform(bm, matrix=mt, verts=bm.verts)
    me = bpy.data.meshes.new('ball'); bm.to_mesh(me); bm.free(); me.materials.append(M[m]); me.uv_layers.new(name='UVMap').data.foreach_set('uv', PLAIN * len(me.loops))
    for p in me.polygons: p.use_smooth = True
    o = bpy.data.objects.new('ball', me); SC.collection.objects.link(o); GROUPS.setdefault(g, []).append(o); return o

# ---------------------------------------------------------------- the paint sheet (paint.py draws it)
# u, v: the body's left and right sides, then the wing's top and bottom, the tail and the fin.
def uv_body(x, y, z): return ((3.85 - y) / 11.1 if TWIN else (3.0 - y) / 7.9, (.75 if x < 0 else .5) + (z - .6) / 1.95 * .25)
def uv_wing(x, y, top): return (.5 + x / (14.4 if TWIN else 11.4), (.36 if top else .22) + (y + (1.2 if TWIN else .9)) / (2.3 if TWIN else 2.2) * .135)
def uv_stab(x, y): return (.02 + (x + 1.9) / 3.8 * .46, .02 + (y + EXT + (.32 if TWIN else 0) + 4.9) / 1.4 * .17)
def uv_fin(y, z, right): return (.52 + (y + EXT + 4.9) / 2.0 * .22 + (.23 if right else 0), .02 + (z - 1.5) / 1.7 * .18)

# ---------------------------------------------------------------- the body
# nose to tail: y, middle height, half width, half height
ST = [(2.84, 1.30, .28, .25), (2.74, 1.30, .40, .34), (2.45, 1.30, .48, .40), (2.0, 1.30, .515, .425), (1.5, 1.305, .54, .455), (1.12, 1.32, .555, .50), (.75, 1.46, .565, .66), (.42, 1.545, .57, .755),
      (0, 1.55, .575, .775), (-.8, 1.55, .565, .77), (-1.5, 1.53, .49, .65), (-2.0, 1.52, .41, .515), (-2.9, 1.52, .27, .345), (-3.8, 1.54, .155, .22), (-4.72, 1.58, .045, .10)]
if TWIN:
    # A pointed nose with the baggage and the radar in it instead of an engine, and the cabin drawn out.
    ST = [(3.76, 1.27, .03, .03), (3.70, 1.27, .085, .08), (3.45, 1.28, .20, .18), (3.0, 1.295, .33, .29), (2.4, 1.31, .45, .385), (1.8, 1.315, .52, .44)] + ST[5:9] + [(-.8, 1.55, .57, .775), (-2.0, 1.55, .57, .775)] + [(y - EXT, *q) for y, *q in ST[9:]]
Y0, Y1 = ST[0][0], ST[-1][0]
def station(y):
    """A smooth curve through the stations (Catmull-Rom that never overshoots much)."""
    for i in range(len(ST) - 1):
        a, b = ST[i], ST[i + 1]
        if a[0] >= y >= b[0]:
            t = (a[0] - y) / (a[0] - b[0]); p = ST[max(i - 1, 0)]; n = ST[min(i + 2, len(ST) - 1)]; r = []
            for k in (1, 2, 3):
                h = a[0] - b[0]
                m0 = (b[k] - p[k]) / max(p[0] - b[0], .01) * h if i > 0 else (b[k] - a[k]); m1 = (n[k] - a[k]) / max(a[0] - n[0], .01) * h if i < len(ST) - 2 else (b[k] - a[k])
                d = b[k] - a[k]
                m0 = 0 if m0 * d <= 0 else math.copysign(min(abs(m0), 3 * abs(d)), d); m1 = 0 if m1 * d <= 0 else math.copysign(min(abs(m1), 3 * abs(d)), d)
                r.append(a[k] * (2 * t**3 - 3 * t**2 + 1) + m0 * (t**3 - 2 * t**2 + t) + b[k] * (-2 * t**3 + 3 * t**2) + m1 * (t**3 - t**2))
            return r
    return list(ST[-1][1:]) if y < 0 else list(ST[0][1:])

RING = 72
def ring(y, shrink=0):
    z, w, h = station(y); w -= shrink; h -= shrink; p = .70 if y < 1.2 else .70 + min(1, (y - 1.2) / .8) * .12; out = []
    for j in range(RING):
        a = 2 * PI * j / RING; c, s = math.cos(a), math.sin(a)
        out.append(V((w * math.copysign(abs(c) ** p, c), y, z + h * math.copysign(abs(s) ** p, s))))
    return out
def loft(shrink=0, y0=Y0, y1=Y1, n=150 if TWIN else 104):
    vs, fs = [], []
    for i in range(n + 1): vs += ring(y0 + (y1 - y0) * i / n, shrink)
    for i in range(n):
        for j in range(RING): fs.append((i * RING + j, i * RING + (j + 1) % RING, (i + 1) * RING + (j + 1) % RING, (i + 1) * RING + j))
    return vs, fs, [tuple(range(RING)), tuple(reversed(range(n * RING, n * RING + RING)))]

def round_poly(pts, r=.06, n=6):
    """The outline in (y, z) with its corners rounded."""
    out = []; k = len(pts)
    for i in range(k):
        a, b, c = V(pts[i - 1]), V(pts[i]), V(pts[(i + 1) % k]); u = (a - b).normalized(); w = (c - b).normalized()
        q = min(r, (a - b).length * .45, (c - b).length * .45); p0, p1 = b + u * q, b + w * q
        for t in range(n + 1): t /= n; out.append(p0 * (1 - t)**2 + b * 2 * t * (1 - t) + p1 * t * t)
    return out
WINDOWS = {
    'shield': [(1.17, 1.845), (.77, 1.79), (.37, 2.17), (.27, 2.50), (.62, 2.50)],
    'door': [(.68, 1.70), (-.02, 1.70), (-.02, 2.13), (.30, 2.13)],
    'rear': [(-.14, 1.70), (-.92, 1.70), (-.92, 2.13), (-.14, 2.13)],
    'quarter': [(-1.05, 1.71), (-1.58, 1.76), (-1.46, 2.06), (-1.05, 2.12)],
    'back': [(-1.78, 1.86), (-2.20, 1.80), (-2.20, 2.30), (-1.70, 2.30)],
}
if TWIN:
    for k in ('rear', 'quarter', 'back'): del WINDOWS[k]
    for i in range(5): y = -.24 - i * .70; WINDOWS['cabin%d' % i] = [(y, 1.62), (y - .40, 1.62), (y - .40, 2.10), (y, 2.10)]
def cutter(pts, r):
    P = round_poly(pts, r); k = len(P); vs = [V((-1, p.x, p.y)) for p in P] + [V((1, p.x, p.y)) for p in P]
    fs = [tuple(range(k)), tuple(reversed(range(k, 2 * k)))] + [(i, k + i, k + (i + 1) % k, (i + 1) % k) for i in range(k)]
    return outward(add('cut', 'cut', vs, fs, 'Dark'))
def inside(pts, y, z, grow=.05):
    """Is (y, z) in the outline, or within grow of it?"""
    P = [V(p) for p in pts]; k = len(P); q = V((y, z)); odd = False; near = 9
    for i in range(k):
        a, b = P[i], P[(i + 1) % k]
        if (a.y > z) != (b.y > z) and y < (b.x - a.x) * (z - a.y) / (b.y - a.y) + a.x: odd = not odd
        t = max(0, min(1, (q - a).dot(b - a) / (b - a).length_squared)); near = min(near, (a + (b - a) * t - q).length)
    return odd or near < grow

body_uv = lambda c, p: uv_body(p.center.x if abs(p.center.x) > .004 else c.x, c.y, c.z)
vs, fs, caps = loft()
skin = outward(add('ref', 'skin', vs, fs + caps, 'Livery'))
# The shell: the outside, and an inside face 3 cm in, with the windows cut right through it.
iv, jf, _ = loft(.03); n0 = len(vs); both = vs + iv
shell_f = fs + [tuple(reversed([n0 + i for i in f])) for f in jf]
L = len(vs) - RING
shell_f += [(j, n0 + j, n0 + (j + 1) % RING, (j + 1) % RING) for j in range(RING)] + [(L + j, L + (j + 1) % RING, n0 + L + (j + 1) % RING, n0 + L + j) for j in range(RING)]
shell = outward(add('Body', 'shell', both, shell_f, ['Livery', 'Liner'], [0] * len(fs) + [1] * len(jf) + [0] * (2 * RING)))
for key, pts in WINDOWS.items():
    c = cutter(pts, .07); b = shell.modifiers.new('b', 'BOOLEAN'); b.object = c; b.operation = 'DIFFERENCE'; b.solver = 'EXACT'
apply(shell)
bm = bmesh.new(); bm.from_mesh(shell.data)
bm.faces.ensure_lookup_table(); drop = []
for f in bm.faces:
    c = f.calc_center_median(); z, w, h = station(c.y)
    if f.material_index == 1 and (c.y > 1.3 or c.y < -2.35 - EXT): drop.append(f)          # nobody ever sees in there
    elif f.material_index == 0 and abs(c.y - Y0) > .01 and abs(c.y - Y1) > .01:
        # The cut edges of the windows: rubber.
        d = f.normal.dot(V((c.x, 0, c.z - z)).normalized()) if (c.x or c.z != z) else 1
        if d < .35 and any(inside(p, c.y, c.z, .02) for p in WINDOWS.values()): f.material_index = 2
bmesh.ops.delete(bm, geom=drop, context='FACES')
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); bm.to_mesh(shell.data); bm.free()
shell.data.materials.append(M['Dark'])
l = shell.data.uv_layers[0]
for p in shell.data.polygons:
    p.use_smooth = True
    for li in p.loop_indices: l.data[li].uv = body_uv(shell.data.vertices[shell.data.loops[li].vertex_index].co, p)
# Its shine comes from the uncut skin, so the cuts leave no creases.
nrm = []; inv = skin.data
from mathutils.bvhtree import BVHTree
tree = BVHTree.FromPolygons([v.co for v in inv.vertices], [tuple(p.vertices) for p in inv.polygons]); inv.calc_loop_triangles()
cn = {}
for p in inv.polygons:
    for li in p.loop_indices: cn.setdefault(inv.loops[li].vertex_index, V()); cn[inv.loops[li].vertex_index] += p.normal * p.area
def smooth_normal(co):
    loc, n, i, d = tree.find_nearest(co); vsx = inv.polygons[i].vertices; s = V()
    for v in vsx: s += cn[v].normalized() / max((inv.vertices[v].co - loc).length, 1e-4)
    return s.normalized()
for p in shell.data.polygons:
    for li in p.loop_indices:
        co = shell.data.vertices[shell.data.loops[li].vertex_index].co
        nrm.append(p.normal if p.material_index == 2 or abs(p.center.y - Y0) < .02 else smooth_normal(co) * (1 if p.material_index == 0 else -1))
shell.data.normals_split_custom_set(nrm)
# The glass, one centimeter in.
gv, gf, _ = loft(.012)
keep = [f for f in gf if any(inside(p, sum(gv[i].y for i in f) / 4, sum(gv[i].z for i in f) / 4, .055) for p in WINDOWS.values())]
used = sorted({i for f in keep for i in f}); at = {i: k for k, i in enumerate(used)}
outward(add('Glass', 'glass', [gv[i] for i in used], [tuple(at[i] for i in f) for f in keep], 'Glass'))

# The nose: air intakes, the landing light under the spinner, a cowl seam, exhaust, steps.
if not TWIN:
    for e in (-1, 1):
        ball('Body', (e * .235, 2.80, 1.33), (.11, .055, .085), 'Dark'); ball('Body', (e * .235, 2.815, 1.33), (.125, .035, .10), 'Livery')
        tube('Body', (e * .57, .30, 1.0), (e * .66, .30, .92), .012, 'Alloy'); box('Body', (e * .69, .30, .915), (.12, .10, .012), 'Dark')
        box('Body', (e * .578, -.02, 1.56), (.018, .15, .028), 'Chrome')                      # door handles
        box('Body', (e * .30, 2.28, 1.665), (.10, .16, .02), 'Livery', (0, e * .35, 0))       # cowl latches
    ball('Lamps', (0, 2.83, 1.10), (.085, .03, .055), 'LensWhite')
    tube('Body', (-.24, 1.62, .95), (-.26, 1.46, .80), .035, 'Alloy'); tube('Body', (-.24, 1.61, .945), (-.262, 1.452, .795), .028, 'Dark')
    box('Body', (0, 1.30, .86), (.32, .22, .05), 'Livery', bevel=.02)                         # cooling flap
else:
    ball('Lamps', (0, 2.62, .945), (.10, .16, .03), 'LensWhite')
    for e in (-1, 1):
        box('Body', (e * .578, -.02, 1.56), (.018, .15, .028), 'Chrome'); tube('Body', (e * .30, 2.95, 1.12), (e * .37, 3.10, 1.11), .009, 'Alloy')
    # The passengers' door, with its steps folded under.
    box('Body', (-.585, -3.42, 1.42), (.018, .13, .028), 'Chrome'); box('Body', (-.57, -3.30, .93), (.06, .52, .02), 'Alloy')
tube('Body', (0, -.3, 2.36), (0, -.42, 2.78), .008, 'Chrome'); tube('Body', (.16, -1.1, 2.26), (.16, -1.22, 2.62), .006, 'Chrome')
box('Body', (0, -2.6 - EXT, 1.93), (.018, .22, .16), 'Livery', (-.35, 0, 0))

# ---------------------------------------------------------------- wings and tail
AIR = [(1, .002), (.9, .016), (.74, .036), (.58, .058), (.42, .077), (.30, .084), (.20, .080), (.11, .066), (.05, .046), (.015, .024), (0, 0), (.015, -.018), (.05, -.030), (.11, -.036), (.25, -.040), (.45, -.036), (.60, -.028), (.74, -.020), (.9, -.009), (1, -.002)]
HINGE = .74
LONG = 7.0 if TWIN else 5.6     # wing tip
def w_at(x):
    """Front edge y, chord and height of the wing at x from the middle."""
    a = abs(x); ch = 1.62 if a < 2.98 else 1.62 - (a - 2.98) / 2.2 * .50 if a < 5.18 else 1.12 * math.sqrt(max(0, 1 - ((a - 5.18) / .42) ** 2)) * .75 + 1.12 * .25
    return .92 - (1.62 - ch) * .42, ch, 2.335 + a * .024
def t_at(x):
    a = abs(x); ch = 1.98 if a < 2.7 else 1.98 - (a - 2.7) / 3.88 * .78 if a < 6.58 else 1.20 * math.sqrt(max(0, 1 - ((a - 6.58) / .42) ** 2)) * .75 + 1.20 * .25
    return .98 - (1.98 - ch) * .36, ch, .93 + a * .072
if TWIN: w_at = t_at
def foil(g, xs, m='Livery', part='all', thick=1.0, at=None, uvf=None, lift=0):
    if part == 'front': prof = [p for p in AIR if p[0] <= HINGE]
    elif part == 'back': prof = [p for p in AIR if p[0] > HINGE and p[1] > 0] + [(HINGE + .012, .034), (HINGE - .012, .022), (HINGE - .018, .008), (HINGE - .012, -.008), (HINGE + .012, -.019)] + [p for p in AIR if p[0] > HINGE and p[1] <= 0]
    else: prof = AIR
    k = len(prof); vs, fs = [], []; at = at or w_at
    for x in xs:
        y, ch, z = at(x)
        for u, t in prof: vs.append(V((x, y - u * ch, z + lift + t * ch * thick)))
    for i in range(len(xs) - 1):
        for j in range(k): fs.append((i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j))
    fs += [tuple(range(k)), tuple(reversed(range((len(xs) - 1) * k, len(xs) * k)))]
    o = outward(add(g, 'foil', vs, fs, m))
    l = o.data.uv_layers[0]; o.data.update()
    for p in o.data.polygons:
        for li in p.loop_indices: c = o.data.vertices[o.data.loops[li].vertex_index].co; l.data[li].uv = (uvf or (lambda c, p: uv_wing(c.x, c.y, p.normal.z > 0)))(c, p)
    return crease(o, 50)
def span(a, b, n): return [a + (b - a) * i / n for i in range(n + 1)]
F0, F1, A0, A1 = (2.74, 4.30, 4.35, 6.25) if TWIN else (.62, 2.94, 2.99, 4.86); MF, MA = (F0 + F1) / 2 + .02, (A0 + A1) / 2 - .025; BEND = LONG - .42
if not TWIN: foil('Body', span(-F0, F0, 4))
for e in (-1, 1):
    s = lambda a, b, n: sorted(e * x for x in span(a, b, n))
    if TWIN: foil('Body', s(.46, F0, 8))
    foil('Body', s(F0, F0 + .02, 1)); foil('Body', s(F0, A0, 8), part='front'); foil('Body', s(A0 - .035, A0 - .005, 1), part='all'); foil('Body', s(A0 - .005, A1 + .005, 8), part='front')
    foil('Body', s(A1 + .01, BEND, 2)); foil('Body', sorted(e * (BEND + .415 * math.sin(i / 9 * PI / 2)) for i in range(10)))
    side = 'L' if e < 0 else 'R'
    foil('Flap' + side, s(F0 + .03, F1, 6), part='back'); y, ch, z = w_at(MF); PIVOT['Flap' + side] = (e * MF, y - HINGE * ch, z - .012 * ch)
    foil('Aileron' + side, s(A0 + .01, A1, 6), part='back'); y, ch, z = w_at(MA); PIVOT['Aileron' + side] = (e * MA, y - HINGE * ch, z + .005)
    # Struts, their cuffs, the wing root fairing, pitot, tie-down ring, tip lights.
    if TWIN: ball('Lamps', (e * 6.97, .50, 1.435), (.035, .10, .03), 'LensRed' if e < 0 else 'LensGreen'); continue
    lathe('Body', (e * .52, .40, 1.02), (e * 2.80, .46, 2.37), [(0, .075), (.03, .060), (.97, .060), (1, .085)], 'Livery', 16, .42, (0, 1, 0))
    ball('Body', (e * .56, .40, 1.03), (.05, .11, .06), 'Livery'); ball('Body', (e * 2.80, .46, 2.385), (.09, .12, .03), 'Livery')
    tube('Body', (e * 2.95, .10, 2.35), (e * 2.95, .10, 2.29), .012, 'Alloy')
    for x in (1.0, 2.2, 3.3, 4.3): y, ch, z = w_at(x); box('Body', (e * x, y - HINGE * ch, z - .035), (.03, .14, .04), 'Livery', bevel=.01)
    ball('Lamps', (e * 5.565, .62, 2.475), (.035, .09, .03), 'LensRed' if e < 0 else 'LensGreen')
    for i in range(3): y, ch, z = w_at(4.0 + i * .35); tube('Body', (e * (4.0 + i * .35), y - ch, z), (e * (4.0 + i * .35), y - ch - .11, z - .005), .0035, 'Dark', n=6)
if not TWIN: tube('Body', (-3.4, .55, 2.36), (-3.4, .55, 2.26), .012, 'Alloy'); tube('Body', (-3.4, .53, 2.265), (-3.4, .78, 2.265), .009, 'Alloy'); ball('Lamps', (-2.2, .905, 2.385), (.16, .03, .045), 'LensWhite')
def s_at(x): a = abs(x); ch = 1.05 - a / 1.78 * .40; ch *= 1 if a < 1.6 else math.sqrt(max(.05, 1 - ((a - 1.6) / .185) ** 2)); return -3.62 - (1.05 - ch) * .45 - EXT - (.32 if TWIN else 0), ch, 3.05 if TWIN else 1.70
suv = lambda c, p: uv_stab(c.x, c.y); sx = [-1.78, -1.75, -1.68, -1.6, -1.1, -.55, 0, .55, 1.1, 1.6, 1.68, 1.75, 1.78]
HINGE = .60
foil('Body', sx, part='front', at=s_at, uvf=suv, thick=.75); foil('Elevator', sx, part='back', at=s_at, uvf=suv, thick=.75); PIVOT['Elevator'] = (0, s_at(0)[0] - .60 * 1.05, s_at(0)[2] + .005)
if TWIN: lathe('Body', (0, -6.05, 3.055), (0, -7.55, 3.055), [(0, .02), (.12, .085), (.45, .10), (1, .02)], 'Livery', 18)
# The fin: the same foil stood on its end, with a fillet running forward along the spine.
def fin(g, zs, part):
    prof = [p for p in AIR if p[0] <= HINGE] if part == 'front' else [p for p in AIR if p[0] > HINGE and p[1] > 0] + [(HINGE + .015, .035), (HINGE - .02, .0), (HINGE + .015, -.035)] + [(p[0], -p[1]) for p in reversed(AIR) if p[0] > HINGE and p[1] > 0]
    if part == 'front': up = [p for p in AIR if p[0] <= HINGE and p[1] >= 0]; prof = up + [(u, -t) for u, t in reversed(up) if t > 0]
    vs, fs, k = [], [], len(prof)
    for z in zs:
        t = (z - 1.62) / 1.42; y = -3.22 - t * .72 + (.42 * max(0, .20 - t) / .20) ** 1.0; back = -4.62 - t * .20; ch = y - back
        if t > .93: q = (t - .93) / .07; y -= q * q * .16; ch = y - back - q * q * .05 if False else y - back
        H = HINGE * (-3.22 - t * .72 - back); hy = -3.22 - t * .72 - H
        for u, w in prof:
            yy = y - u / HINGE * (y - hy) if u <= HINGE else hy - (u - HINGE) / (1 - HINGE) * (hy - back)
            vs.append(V((w * 1.05 * (1.0 if t < .93 or TWIN else 1 - .6 * (t - .93) / .07), yy - EXT, z)))
    for i in range(len(zs) - 1):
        for j in range(k): fs.append((i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j))
    fs += [tuple(range(k)), tuple(reversed(range((len(zs) - 1) * k, len(zs) * k)))]
    o = outward(add(g, 'fin', vs, fs, 'Livery')); l = o.data.uv_layers[0]; o.data.update()
    for p in o.data.polygons:
        for li in p.loop_indices: c = o.data.vertices[o.data.loops[li].vertex_index].co; l.data[li].uv = uv_fin(c.y, c.z, p.normal.x > 0)
    return crease(o, 50)
Z = [1.60, 1.66, 1.72, 1.78, 1.84, 1.92, 2.1, 2.3, 2.5, 2.7, 2.9, 2.96, 3.0, 3.03, 3.04]
fin('Body', Z, 'front'); fin('Rudder', [z for z in Z if z > 1.80], 'back'); PIVOT['Rudder'] = (0, -EXT - 3.22 - .4 * .72 - .60 * 1.10, 2.3)
ball('Lamps', (0, -1.6, 2.33) if TWIN else (0, -4.02, 3.07), (.03, .07, .045), 'LensRed'); ball('Lamps', (0, -4.74 - EXT, 1.60), (.03, .035, .035), 'LensWhite')
if not TWIN:
  for e in (-1, 1): tube('Body', (0, -4.0, 2.93), (e * .42, -4.32, 2.97), .006, 'Chrome', n=6)

# ---------------------------------------------------------------- wheels, spinner, propeller
def wheel(g, c, r, w):
    a, b = V(c) - V((w / 2, 0, 0)), V(c) + V((w / 2, 0, 0)); lathe(g, a, b, [(0, r * .55), (.0, r * .80), (.12, r * .95), (.32, r), (.68, r), (.88, r * .95), (1, r * .80), (1, r * .55)], 'Tire', 28)
    lathe(g, a - V((.004, 0, 0)), b + V((.004, 0, 0)), [(0, r * .16), (.02, r * .5), (.98, r * .5), (1, r * .16)], 'Alloy', 20); PIVOT[g] = c
def pant(c, L, W, Hh, m):
    """A teardrop over a wheel, open underneath."""
    vs, fs = [], []; n, k = 22, 24
    for i in range(n + 1):
        t = i / n; r = (math.sin(PI * min(1, t ** .62)) ** .62) if 0 < t < 1 else .02
        for j in range(k): a = 2 * PI * j / k; zz = math.sin(a) * Hh * r; vs.append(V((c[0] + math.cos(a) * W * r, c[1] + L * (.42 - t), c[2] + max(zz, -Hh * .62) + (t ** 2) * .05)))
    for i in range(n):
        for j in range(k): fs.append((i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j))
    o = outward(add('Body', 'pant', vs, fs, m)); l = o.data.uv_layers[0]
    for p in o.data.polygons:
        for li in p.loop_indices: l.data[li].uv = (.985, .985) if p.center.z > c[2] - .02 else (.985, .93)
    return crease(o, 60)
if not TWIN:
    for e in (-1, 1):
        c = (e * 1.18, .06, .205); wheel('Wheel' + ('L' if e < 0 else 'R'), c, .205, .15); pant((e * 1.18, .06, .30), 1.08, .125, .20, 'Livery')
        lathe('Body', (e * .40, .02, .90), (e * 1.14, .05, .36), [(0, .095), (.5, .075), (1, .06)], 'Livery', 14, .34, (0, 1, 0))
    wheel('WheelN', (0, 2.02, .185), .185, .14); pant((0, 2.02, .27), .94, .115, .18, 'Livery'); tube('Body', (0, 2.06, .98), (0, 2.03, .40), .034, 'Chrome'); tube('Body', (0, 2.06, .98), (0, 2.045, .66), .046, 'Livery'); PIVOT['WheelN'] = (0, 2.02, .185)
else:
    # An engine in a pod on each wing, the main wheels hanging from them.
    for e in (-1, 1):
        x = e * 2.2; o = lathe('Body', (x, 2.30, 1.24), (x, -1.62, 1.14), [(0, .20), (.012, .245), (.05, .295), (.16, .345), (.34, .355), (.55, .315), (.78, .19), (.94, .07), (1, .02)], 'Livery', 36, 1.06); l = o.data.uv_layers[0]
        for p in o.data.polygons:
            for li in p.loop_indices: l.data[li].uv = (.985, .985) if p.center.z > 1.13 else (.985, .93)
        ball('Body', (x, 2.285, 1.08), (.135, .05, .075), 'Dark'); ball('Body', (x, 2.292, 1.08), (.155, .035, .095), 'Livery')
        for k in (-1, 1): lathe('Body', (x + k * .30, 1.55, 1.12), (x + k * .43, 1.26, 1.10), [(0, .062), (1, .058)], 'Alloy', 16, .8); ball('Body', (x + k * .432, 1.256, 1.10), (.045, .02, .042), 'Dark')
        for y in (1.15, .35): lathe('Body', (x, y, 1.225), (x, y - .012, 1.225), [(0, .358), (1, .358)], 'Alloy', 36, 1.04)
        c = (x, -.05, .27); wheel('Wheel' + ('L' if e < 0 else 'R'), c, .27, .19); tube('Body', (x + e * .15, .02, 1.0), (x + e * .15, -.05, .30), .038, 'Chrome'); tube('Body', (x + e * .15, .02, 1.0), (x + e * .15, -.02, .60), .056, 'Alloy'); tube('Body', (x + e * .17, -.05, .27), (x, -.05, .27), .03, 'Alloy')
        for k in (-1, 1): box('Body', (x + k * .22, -.05, .80), (.012, .62, .26), 'Livery', (0, k * .12, 0), .005)
    wheel('WheelN', (0, 2.42, .21), .21, .15); tube('Body', (.105, 2.46, 1.0), (.105, 2.42, .24), .030, 'Chrome'); tube('Body', (.105, 2.46, 1.0), (.105, 2.44, .56), .045, 'Alloy'); tube('Body', (.105, 2.42, .21), (0, 2.42, .21), .022, 'Alloy')
    for k in (-1, 1): box('Body', (k * .17, 2.44, .86), (.012, .60, .18), 'Livery', (0, k * .10, 0), .005)
def propeller(tag, at):
    """Spinner, blades and the spinning disc, drawn round the Skylark's hub and moved to where this engine is."""
    H = V((0, 2.96, 1.30)); have = {g: len(o) for g, o in GROUPS.items()}
    vs, fs = [], []; prof = [(2.835, .205), (2.86, .21), (2.92, .205), (3.0, .185), (3.08, .148), (3.14, .10), (3.18, .05), (3.195, .008)]; n = 28
    for y, r in prof:
        for i in range(n): a = 2 * PI * i / n; vs.append(V((r * math.cos(a), y, 1.30 + r * math.sin(a))))
    for k in range(len(prof) - 1):
        for i in range(n): fs.append((k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i))
    fs += [tuple(range(n)), tuple(range((len(prof) - 1) * n, len(prof) * n))]
    o = outward(add('Prop' + tag, 'spinner', vs, fs, 'Chrome')); crease(o, 50)
    for s in ((0, 2 * PI / 3, 4 * PI / 3) if TWIN else (0, PI)):
        vs, fs = [], []; secs = 14; k = 12
        for i in range(secs + 1):
            r = .10 + .86 * i / secs; t = i / secs; ch = .055 + .085 * math.sin(PI * min(1, t * 1.05 + .12)) ** .7; ch *= 1 if t < .93 else math.sqrt(max(.03, 1 - ((t - .93) / .072) ** 2)); tw = math.radians(52 - 36 * t ** .7); th = .024 * (1 - t * .72)
            for j in range(k): a = 2 * PI * j / k; u, w = math.cos(a) * ch, math.sin(a) * th; p = V((u * math.cos(tw) - w * math.sin(tw), u * math.sin(tw) + w * math.cos(tw), r)); vs.append(Matrix.Rotation(s, 3, 'Y') @ p + V((0, 2.94, 1.30)))
        for i in range(secs):
            for j in range(k): fs.append((i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j))
        fs.append(tuple(range(secs * k, secs * k + k))); o = add('Blades' + tag, 'blade', vs, fs, ['Dark', 'Gold'], [1 if f[0] // k >= secs - 1 else 0 for f in fs]); outward(o)
    # What the blades look like at speed: a thin smoky ring with yellow tips.
    n = 48; vs, fs, ix = [], [], []
    for r in (.12, .88, .96):
        for i in range(n): a = 2 * PI * i / n; vs.append(V((r * math.cos(a), 2.945, 1.30 + r * math.sin(a))))
    for k in (0, 1):
        for i in range(n): fs.append((k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i)); ix.append(k)
    add('Disc' + tag, 'disc', vs, fs, ['Disc', 'Gold'], ix)
    for g in ('Prop' + tag, 'Blades' + tag, 'Disc' + tag):
        PIVOT[g] = at
        for o in GROUPS[g][have.get(g, 0):]: o.data.transform(Matrix.Translation(V(at) - H))
if TWIN: propeller('L', (-2.2, 2.43, 1.24)); propeller('R', (2.2, 2.43, 1.24))
else: propeller('', (0, 2.96, 1.30))

# ---------------------------------------------------------------- the cabin
def disc_faces(g, c, r, cell, tilt, n=40):
    """A gauge face: a round piece of dials.png. cell = (column, row, columns, rows) of the sheet."""
    q = Matrix.Rotation(-tilt, 3, 'X'); vs = [V(c)]; uv = [(.5, .5)]
    for i in range(n): a = 2 * PI * i / n; vs.append(V(c) + q @ V((r * math.cos(a), 0, r * math.sin(a)))); uv.append((.5 + math.cos(a) * .49, .5 + math.sin(a) * .49))
    o = add(g, 'dial', vs, [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)], 'Dials'); cx, cy, nx, ny = cell; l = o.data.uv_layers[0]
    for p in o.data.polygons:
        if p.normal.y > 0: p.flip()
    for p in o.data.polygons:
        for li in p.loop_indices: u, v = uv[o.data.loops[li].vertex_index]; l.data[li].uv = ((cx + u) / nx, 1 - (cy + 1 - v) / ny)
    return o
def flat_cell(g, c, w, h, rect, tilt, m='Dials'):
    q = Matrix.Rotation(-tilt, 3, 'X'); vs = [V(c) + q @ V((sx * w / 2, 0, sz * h / 2)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    o = add(g, 'cell', vs, [(0, 1, 2, 3)], m, smooth=False); l = o.data.uv_layers[0]; u0, v0, u1, v1 = rect; T = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
    if o.data.polygons[0].normal.y > 0: o.data.polygons[0].flip()
    for li in o.data.polygons[0].loop_indices: l.data[li].uv = T[o.data.loops[li].vertex_index]
    return o
TILT = math.radians(9)
def onpanel(x, z, out=0): return (x, .930 + (z - 1.44) * math.tan(TILT) - out, z)     # the panel leans away at the top
# The panel board, cut to the shape of the cabin, and the padded cover over it.
zt, zb = 1.735, 1.04; P = []
for i in range(25):
    a = PI * i / 24; P.append((.525 * math.copysign(abs(math.cos(a)) ** .45, math.cos(a)), 1.50 + (zt - 1.50) * math.sin(a) ** .5 if 0 < i < 24 else 1.50))
P += [(-.525, zb), (.525, zb)]; k = len(P)
vs = [V(onpanel(x, z)) for x, z in P] + [V(onpanel(x, z, -.05)) for x, z in P]
crease(outward(add('Panel', 'board', vs, [tuple(range(k)), tuple(reversed(range(k, 2 * k)))] + [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)], 'Panel')))
vs, fs = [], []; n = 24
for y, dz, wd in ((.875, -.012, .53), (.870, .012, .535), (.90, .030, .54), (1.0, .036, .54), (1.14, .030, .53)):
    for i in range(n + 1): x = (i / n * 2 - 1); vs.append(V((x * wd, y, 1.742 + dz - .10 * max(0, abs(x) - .72) ** 1.5 / .15)))
r = 5
for a in range(r - 1):
    for i in range(n): fs.append((a * (n + 1) + i, a * (n + 1) + i + 1, (a + 1) * (n + 1) + i + 1, (a + 1) * (n + 1) + i))
o = add('Panel', 'hood', vs, fs, 'Leather'); s = o.modifiers.new('s', 'SOLIDIFY'); s.thickness = -.022; apply(o); outward(o); crease(o, 45)
box('Panel', (0, 1.0, 1.12), (.98, .20, .30), 'Panel', bevel=.02)
# Six round gauges: speed, horizon, height; engine, compass, fuel and oil. C# turns the needles.
DIALS = []
for i in range(6):
    x = -.425 + (i % 3) * .162; z = 1.618 - (i // 3) * .164; DIALS.append((x, z)); r = .070
    disc_faces('Panel' if i not in (1, 4) else ('Horizon' if i == 1 else 'Card'), onpanel(x, z, .004), r, (i % 3, i // 3, 4, 4), TILT)
    # bezel
    vs, fs = [], []; n = 36; q = Matrix.Rotation(-TILT, 3, 'X'); pr = [(.0805, 0), (.0805, .010), (.0765, .014), (.0705, .012), (.0685, .004)]
    for rr, out in pr:
        for j in range(n): a = 2 * PI * j / n; vs.append(V(onpanel(x, z)) + q @ V((rr * math.cos(a), -out, rr * math.sin(a))))
    for u in range(len(pr) - 1):
        for j in range(n): fs.append((u * n + j, u * n + (j + 1) % n, (u + 1) * n + (j + 1) % n, (u + 1) * n + j))
    o = add('Panel', 'bezel', vs, fs, 'Alloy')
    for p in o.data.polygons: p.flip()
    crease(o)
    for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1)): ball('Panel', onpanel(x + sx * .0655, z + sz * .0655, .002), (.005, .003, .005), 'Alloy', 8)
    ball('Panel', onpanel(x + .055, z - .062, .012), (.008, .010, .008), 'Dark', 10)
PIVOT['Horizon'] = onpanel(*DIALS[1], .004); PIVOT['Card'] = onpanel(*DIALS[4], .004)
# The radio stack, the moving map, warning lights, switches, breakers, the key.
box('Panel', onpanel(.105, 1.545, .006), (.170, .024, .335), 'Dark', (-TILT, 0, 0), .006)
for i, z in enumerate((1.665, 1.590, 1.515, 1.440)):
    box('Panel', onpanel(.105, z, .016), (.160, .012, .066), 'Panel', (-TILT, 0, 0), .004); flat_cell('Panel', onpanel(.095, z, .0235), .118, .046, (0, .5 - (i + 1) * .125 * .98, .5, .5 - i * .125 * .98 - .01), TILT)
    for s in (.030, .166): lathe('Panel', onpanel(s, z - .008, .02), onpanel(s, z - .008, .036), [(0, .0085), (.7, .0085), (1, .006)], 'Alloy', 12)
box('Panel', onpanel(.365, 1.590, .008), (.285, .030, .225), 'Dark', (-TILT, 0, 0), .010); flat_cell('Screen', onpanel(.365, 1.594, .0245), .238, .178, (0, 0, 1, 1), TILT, 'Screen')
for i in range(6): box('Panel', onpanel(.365 - .1 + i * .04, 1.492, .024), (.026, .006, .010), 'Panel', (-TILT, 0, 0), .002)
box('Panel', onpanel(.365, 1.385, .004), (.285, .012, .125), 'Panel', (-TILT, 0, 0), .006)                       # glove box
box('Panel', onpanel(.365, 1.425, .014), (.05, .010, .012), 'Chrome', (-TILT, 0, 0), .003)
box('Panel', onpanel(-.262, 1.316, .002), (.50, .010, .044), 'Dark', (-TILT, 0, 0), .004)
for i in range(9): box('Panel', onpanel(-.40 + i * .034, 1.318, .012), (.014, .016, .024), 'RedKnob' if i < 2 else 'Liner', (-TILT + (.25 if i % 4 else -.25), 0, 0), .003)
lathe('Panel', onpanel(-.475, 1.318, .004), onpanel(-.475, 1.318, .020), [(0, .017), (1, .014)], 'Chrome', 16); box('Panel', onpanel(-.475, 1.318, .030), (.006, .026, .018), 'Chrome', bevel=.002)
for i in range(8): lathe('Panel', onpanel(.20 + i * .024, 1.30, .002), onpanel(.20 + i * .024, 1.30, .012), [(0, .007), (1, .006)], 'Dark', 10)
for i in range(3): flat_cell('Panel', onpanel(-.425 + i * .162, 1.7205, .0025), .05, .012, (.5, .5 - .13 - i * .03, .75, .5 - .105 - i * .03), TILT)
# Throttle (its knob moves), mixture, trim wheel, flap switch.
tube('Throttle', onpanel(.075, 1.262, 0), onpanel(.075, 1.262, .10), .007, 'Chrome'); lathe('Throttle', onpanel(.075, 1.262, .095), onpanel(.075, 1.262, .135), [(0, .012), (.25, .024), (.75, .026), (1, .018)], 'Dark', 18); PIVOT['Throttle'] = onpanel(.075, 1.262, 0)
tube('Panel', onpanel(.150, 1.262, 0), onpanel(.150, 1.262, .045), .006, 'Chrome'); lathe('Panel', onpanel(.150, 1.262, .04), onpanel(.150, 1.262, .075), [(0, .012), (.3, .021), (.8, .021), (1, .014)], 'RedKnob', 10)
lathe('Panel', (-.012, .90, 1.17), (.022, .90, 1.17), [(0, .062), (.2, .072), (.8, .072), (1, .062)], 'Dark', 26); box('FlapLever', onpanel(.232, 1.245, .03), (.012, .055, .030), 'Liner', bevel=.004); PIVOT['FlapLever'] = onpanel(.232, 1.245, 0)
box('Panel', onpanel(.232, 1.235, .002), (.035, .008, .085), 'Dark', (-TILT, 0, 0), .003)
# Yokes.
def yoke(g, x):
    c = V((x, .600, 1.395)); PIVOT[g] = onpanel(x, 1.395, 0); tube(g, onpanel(x, 1.395, -.03), c + V((0, .01, 0)), .0135, 'Chrome'); box(g, c, (.085, .034, .060), 'Dark', bevel=.012, seg=3)
    pts = [(.035, 0, -.004), (.085, 0, -.012), (.125, 0, .004), (.140, -.006, .040), (.142, -.014, .080), (.128, -.020, .108)]
    for e in (-1, 1):
        for a, b in zip(pts, pts[1:]):
            A, B = c + V((e * a[0], a[1], a[2])), c + V((e * b[0], b[1], b[2])); tube(g, A, B, .0125, 'Leather', n=12); ball(g, B, (.0128,) * 3, 'Leather', 12)
    ball(g, c + V((-.130, -.036, .100)), (.006, .005, .006), 'RedKnob', 8); box(g, c + V((0, -.019, 0)), (.045, .004, .022), 'Chrome', bevel=.002)
yoke('YokeL', -.262); yoke('YokeR', .262)
for x in (-.262, .262): lathe('Panel', onpanel(x, 1.395, -.004), onpanel(x, 1.395, .012), [(0, .032), (1, .024)], 'Dark', 18)
# Floor, pedals, seats, bulkhead, headliner, visors, compass, posts.
box('Cabin', (0, .22, .90), (.80, 1.56, .03), 'Carpet', bevel=0); box('Cabin', (0, -.88 - EXT / 2, .90), (.62 if not TWIN else .80, .64 + EXT, .03), 'Carpet', bevel=0)
box('Cabin', (0, .22, .90), (.15, .85, .13), 'Carpet', bevel=.03)
for x in (-.262, .262):
    for e in (-1, 1): box('Cabin', (x + e * .075, .98, 1.02), (.075, .02, .10), 'Alloy', (-.4, 0, 0), .006); tube('Cabin', (x + e * .075, 1.0, 1.0), (x + e * .075, 1.05, 1.18), .008, 'Alloy')
def seat(x, y, w):
    box('Cabin', (x, y, 1.12), (w, .46, .15), 'Seat', (.06, 0, 0), .05, 4); box('Cabin', (x, y - .27, 1.44), (w * .96, .13, .60), 'Seat', (-.16, 0, 0), .05, 4)
    for e in (-1, 1): box('Cabin', (x + e * (w * .42), y + .01, 1.175), (w * .14, .42, .09), 'Leather', (.06, 0, 0), .035, 3); box('Cabin', (x + e * (w * .40), y - .215, 1.44), (w * .14, .08, .50), 'Leather', (-.16, 0, 0), .03, 3)
    box('Cabin', (x, y - .335, 1.82), (w * .52, .09, .17), 'Leather', (-.16, 0, 0), .04, 4); [tube('Cabin', (x + e * .06, y - .325, 1.76), (x + e * .06, y - .31, 1.70), .007, 'Chrome', n=8) for e in (-1, 1)]
    box('Cabin', (x, y, .95), (w * .7, .36, .18), 'Alloy', bevel=.02)
for x in (-.262, .262): seat(x, -.02, .44); box('Cabin', (x + (-.215 if x < 0 else .215), -.30, 1.62), (.03, .02, .50), 'Dark', (-.2, 0, 0), .004)
for i in range(3 if TWIN else 1): seat(-.23 - .03 * TWIN, -1.02 - i * .92, .44 - .04 * TWIN); seat(.23 + .03 * TWIN, -1.02 - i * .92, .44 - .04 * TWIN)
rg = ring(-1.95 - EXT, .03); ce = V((0, -1.95 - EXT, station(-1.95 - EXT)[0])); add('Cabin', 'bulkhead', rg + [ce], [(RING, (j + 1) % RING, j) for j in range(RING)], 'Liner', smooth=False)
box('Cabin', (0, -1.50 - EXT, 1.13), (.60, .46, .26), 'Carpet', bevel=.03)
for e in (-1, 1):
    box('Cabin', (e * .515, .28, 1.36), (.035, .74, .30), 'Liner', bevel=.012, seg=3); box('Cabin', (e * .49, .22, 1.42), (.05, .36, .055), 'Leather', bevel=.02, seg=3); box('Cabin', (e * .485, .46, 1.50), (.02, .10, .022), 'Chrome', bevel=.006)
    box('Cabin', (e * .27, .47, 2.205), (.36, .13, .012), 'Leather', (.55, 0, 0), .005)
# The compass: a round body with a square window at the front, deep enough that the card sits inside its frame.
ball('Cabin', (0, .505, 2.125), (.040, .036, .034), 'Dark', 18); box('Cabin', (0, .483, 2.125), (.060, .040, .034), 'Dark', (0, 0, 0), .007); flat_cell('Cabin', (0, .4622, 2.125), .046, .022, (.5, .26, .75, .30), 0); tube('Cabin', (0, .51, 2.155), (0, .49, 2.23), .008, 'Dark')
box('Cabin', (0, .02, 2.27), (.13, .15, .025), 'Dark', bevel=.01)

# ---------------------------------------------------------------- join, measure, export
for g in ('cut', 'ref'):
    for o in GROUPS.pop(g): bpy.data.objects.remove(o)
root = bpy.data.objects.new('bl-kestrel' if TWIN else 'bl-skylark', None); SC.collection.objects.link(root); total = 0; pieces = []
for g, objs in GROUPS.items():
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = objs[0]; o.name = g; o.data.name = g; p = V(PIVOT.get(g, (0, 0, 0))); o.data.transform(Matrix.Translation(-p)); o.location = p
    use(o); bpy.ops.object.material_slot_remove_unused(); o.data.calc_loop_triangles(); t = len(o.data.loop_triangles); total += t; pieces.append(o)
    print('PIECE', g, t, [m.name for m in o.data.materials], [round(v, 4) for v in o.location])
print('TRIANGLES', total); print('DIALS', [[round(v, 4) for v in onpanel(*d, .004)] for d in DIALS], 'tilt', round(math.degrees(TILT), 2))
if '--look' in sys.argv: bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.path.join(OUT, 'kestrel.blend' if TWIN else 'skylark.blend')))
for o in pieces: o.parent = root
root.rotation_euler = (0, 0, PI)
bpy.ops.object.select_all(action='DESELECT')
for o in pieces + [root]: o.select_set(True)
bpy.context.view_layer.objects.active = root; bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, ('bl-kestrel' if TWIN else 'bl-skylark') + '.fbx'), use_selection=False, object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                         bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP')
