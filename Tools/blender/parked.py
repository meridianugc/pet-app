"""The light copies that stand in car parks, at curbs and on lots: python parked.py OUTDIR name.blend [name.blend ...]
Give it the -lo.blend files make.py saves with LITE=1; every car of the game goes through in ONE run, because they share
one small picture (CarPark.png: a square of flat color for every surface, and the face of a wheel).

A car becomes one mesh with three surfaces: Paint (recolored in the game), Glass (dark) and CarPark (everything else).
What nobody can see from outside is dropped first (seats, the inside of the shell, the backs of trim), the wheels get a
drawn face, and only then is the shell thinned. Result: about 6 thousand triangles that still look like the car.
NAME-parkfar is the same car for past 55 m: about 1,200 triangles and one surface, so one draw. NAME-parkdot is for past 130 m:
about 520 triangles, and the game joins a whole lot of them into one. CarPark.png holds the
picture 16 times, once for each paint in PAINTS (Life/ParkedCars.cs has the same list in the same order)."""
import bpy, bmesh, sys, os, math, json, random
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
out, files = sys.argv[1], sys.argv[2:]
HERE = os.path.dirname(os.path.abspath(__file__)); TABLE = os.path.join(HERE, "parked-colors.json")
colors = json.load(open(TABLE)) if os.path.exists(TABLE) else []
FIXED = {"Trim": "#141416", "Carbon": "#1C1D21", "Slat": "#33353A", "Chrome": "#C9CDD3", "Tire": "#19191A", "HeadLens": "#E9EEF5", "HeadHousing": "#A9B0BA", "HeadBezel": "#0B0B0D", "TailLens": "#8E1010",
         "Indicator": "#E58A25", "Disc": "#8A8B8E", "SirenRed": "#B3161A", "SirenBlue": "#1E3FB3", "Titanium": "#8F88B0", "Gauge": "#1C1D21", "Interior": "#141416", "Seat": "#141416", "SeatAccent": "#141416", "Badge": "#D9DCE0"}
PAINTS = ["#B9BEC4", "#1F2226", "#E9E8E4", "#8E1F24", "#23426B", "#5C6369", "#2F4A3C", "#C9A45C", "#E0702B", "#3B6E8F", "#F2B83A", "#1E2A50", "#E9A71E", "#7FB2B8", "#6E7B5A", "#C8322E"]
PAINT, GLASS = 158, 159
PICKUPS = {"bl-hauler", "bl-f150", "bl-f250", "bl-silverado", "bl-sierra", "bl-tacoma", "bl-c10"}      # flat-sided, so they need more of their trim to look right up close
N = 16      # squares across; the wheel face takes the 6x6 squares in the last corner

def srgb(v): return max(0, min(1, 12.92 * v if v <= .0031308 else 1.055 * v ** (1 / 2.4) - .055))
def tile(m):
    n = m.name.split(".")[0].split("#")[0]
    if n in FIXED: h = FIXED[n]
    else:
        c = m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value
        h = "#%02X%02X%02X" % tuple(round(srgb(c[i]) * 255) for i in range(3))
    if h not in colors: colors.append(h)
    i = colors.index(h); assert i < PAINT, "color table full"
    return cell(i)
def cell(i): return (i % N + .5) / N, 1 - (i // N + .5) / N

DIRS = []
for i in range(46):         # looks from everywhere but straight below
    z = 1 - (i + .5) / 46 * 1.22; a = i * 2.399963
    DIRS.append(Vector((math.cos(a) * math.sqrt(max(0, 1 - z * z)), math.sin(a) * math.sqrt(max(0, 1 - z * z)), z)))

def one(f):
    bpy.ops.wm.open_mainfile(filepath=f); sc = bpy.context.scene; name = os.path.basename(f).replace("-lo.blend", "")
    dg = bpy.context.evaluated_depsgraph_get()
    parts = {}; wheels = []; kit = set(bpy.data.collections["Kit"].objects) if "Kit" in bpy.data.collections else set()
    for o in sc.objects:
        if o.type != 'MESH' or o in kit or o.name.startswith(("Kit_", "Tub", "Dash", "Cluster", "Gauge", "Console", "Shifter", "Steer", "Seat", "Bolster", "RearShelf", "CabinFloor")): continue
        if o.name.startswith(("Wheel_", "AxleW")):
            P = [o.matrix_world @ v.co for v in o.data.vertices]; lo = [min(p[i] for p in P) for i in range(3)]; hi = [max(p[i] for p in P) for i in range(3)]
            wheels.append(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, (hi[2] - lo[2]) / 2, (hi[1] - lo[1]) / 2)); continue
        bm = bmesh.new(); bm.from_object(o, dg); bm.transform(o.matrix_world)
        if o.name.startswith("Shell"): bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        kind = "Shell" if o.name.startswith("Shell") else "Cabin" if o.name.startswith("Cabin") else "Glass" if o.name.startswith("GlassPane") else "Bits"
        g = parts.setdefault(kind, bmesh.new()); uv = g.loops.layers.uv.verify(); cl = g.faces.layers.int.get("s") or g.faces.layers.int.new("s"); vs = {}
        tiles = [(0 if m.name.split(".")[0] == "Paint" else 1 if m.name.split(".")[0] == "Glass" else 2, tile(m)) for m in o.data.materials]
        for v in bm.verts: vs[v] = g.verts.new(v.co)
        for fc in bm.faces:
            try: nf = g.faces.new([vs[v] for v in fc.verts])
            except ValueError: continue
            s, t = tiles[min(fc.material_index, len(tiles) - 1)]
            nf[cl] = s; nf.smooth = fc.smooth
            for lp in nf.loops: lp[uv].uv = t
        bm.free()
    # ---- drop what can't be seen from outside
    V = []; F = []
    for g in parts.values():
        g.verts.ensure_lookup_table(); g.verts.index_update(); b = len(V); V += [v.co.copy() for v in g.verts]; F += [[v.index + b for v in fc.verts] for fc in g.faces]
    tree = BVHTree.FromPolygons(V, F); before = len(F)
    for g in parts.values(): g.normal_update()
    for g in parts.values():
        kill = []
        for fc in g.faces:
            n = fc.normal; c = fc.calc_center_median(); pts = [c] + ([(c + v.co) / 2 for v in fc.verts][:4] if fc.calc_area() > .004 else [])
            if not any(d.dot(n) > .06 and tree.ray_cast(p + n * .0008, d)[0] is None for p in pts for d in DIRS): kill.append(fc)
        bmesh.ops.delete(g, geom=kill, context='FACES'); bmesh.ops.delete(g, geom=[v for v in g.verts if not v.link_faces], context='VERTS')
        bmesh.ops.remove_doubles(g, verts=g.verts, dist=.0004)
    # ---- thin each part, then put it all together
    far = {k: g.copy() for k, g in parts.items()}; objs = thin(sc, parts, dict(Shell=2600, Cabin=1000, Glass=400, Bits=6400) if name in PICKUPS else dict(Shell=1700, Cabin=900, Glass=360, Bits=4200), .003); objs.append(wheel_mesh(sc, wheels, 16))
    finish(sc, objs, name + "-park", before)
    keep = [o for o in sc.objects if o.name == name + "-park"]; [bpy.data.objects.remove(o) for o in keep]
    dot = {k: g.copy() for k, g in far.items()}
    trim_small(far["Bits"], .045, .13)
    objs = thin(sc, far, dict(Shell=420, Cabin=230, Glass=130, Bits=900 if name in ("bl-semi", "bl-tractor") else 620 if name in ("bl-taxi", "bl-police", "bl-delivery") else 380), .006); objs.append(wheel_mesh(sc, wheels, 8))
    one_surface(objs); finish(sc, objs, name + "-parkfar", before)
    keep = [o for o in sc.objects if o.name == name + "-parkfar"]; [bpy.data.objects.remove(o) for o in keep]
    trim_small(dot["Bits"], .10, .4)
    objs = thin(sc, dot, dict(Shell=150, Cabin=140, Glass=50, Bits=220 if name in ("bl-semi", "bl-tractor", "bl-delivery") else 100), .012); objs.append(wheel_dots(sc, wheels))
    one_surface(objs); finish(sc, objs, name + "-parkdot", before)

def one_surface(objs):
    for o in objs:
        uv = o.data.uv_layers.active.data
        for p, a in zip(o.data.polygons, o.data.attributes["s"].data):
            if a.value < 2:
                for li in p.loop_indices: uv[li].uv = cell(PAINT + a.value)
            a.value = 0

def wheel_dots(sc, wheels):
    """For the smallest copy: the drawn face on an eight-sided plate, and the tread."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.verify(); cl = bm.faces.layers.int.new("s"); T = tile(bpy.data.materials["Tire"]); q = 6 / N; S = 8
    for x, y, r, hw in wheels:
        s = 1 if y > 0 else -1; O, I = [[bm.verts.new((x + math.cos(2 * math.pi * i / S) * r, y + s * e * hw, r + math.sin(2 * math.pi * i / S) * r)) for i in range(S)] for e in (1, -1)]
        fc = bm.faces.new(O); fc[cl] = 2
        for lp in fc.loops: p = lp.vert.co; lp[uv].uv = (1 - q / 2 + (p.x - x) / r * q * .48, q / 2 + (p.z - r) / r * q * .48)
        fc.normal_update()
        if fc.normal.y * s < 0: fc.normal_flip()
        for i in range(S):
            j = (i + 1) % S; fc = bm.faces.new((O[i], O[j], I[j], I[i])); fc[cl] = 2; fc.normal_update()
            if fc.normal.dot(fc.calc_center_median() - Vector((x, y, r))) < 0: fc.normal_flip()
            for lp in fc.loops: lp[uv].uv = T
    bmesh.ops.triangulate(bm, faces=bm.faces); me = bpy.data.meshes.new("W"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("P_W", me); sc.collection.objects.link(o); return o

def trim_small(g, mid, long):      # far off, only the bits big enough to see
    g.verts.index_update(); seen = set(); kill = []
    for v0 in g.verts:
        if v0 in seen: continue
        isle = [v0]; seen.add(v0)
        for v in isle:
            for e in v.link_edges:
                w = e.other_vert(v)
                if w not in seen: seen.add(w); isle.append(w)
        d = sorted(max(v.co[i] for v in isle) - min(v.co[i] for v in isle) for i in range(3))
        if d[1] < mid or d[2] < long: kill += isle
    bmesh.ops.delete(g, geom=kill, context='VERTS')

def thin(sc, parts, wants, lift):
    objs = []
    for k, g in parts.items():
        me = bpy.data.meshes.new(k); bmesh.ops.triangulate(g, faces=g.faces); g.to_mesh(me); g.free(); o = bpy.data.objects.new("P_" + k, me); sc.collection.objects.link(o)
        n = len(me.polygons); want = wants[k] if k != "Bits" else min(wants[k], max(900, n * .8) if wants[k] > 999 else wants[k])
        for ob in sc.objects: ob.select_set(False)
        bpy.context.view_layer.objects.active = o; o.select_set(True)
        if n > want:
            m = o.modifiers.new("d", 'DECIMATE'); m.ratio = want / n; m.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier="d")
        if k == "Bits":     # trim rides a hair above the thinned shell
            for v in me.vertices: v.co += v.normal * lift
        if k == "Bits":     # thinning may drag a corner into the next color: each face goes back to one square
            uv = me.uv_layers.active.data
            for p in me.polygons:
                c = [((math.floor(uv[i].uv.x * N) + .5) / N, (math.floor(uv[i].uv.y * N) + .5) / N) for i in p.loop_indices]; b = max(c, key=c.count)
                for i in p.loop_indices: uv[i].uv = b
        objs.append(o)
    return objs

def wheel_mesh(sc, wheels, S):
    # ---- wheels: a tire with a round shoulder and the drawn face
    bm = bmesh.new(); uv = bm.loops.layers.uv.verify(); cl = bm.faces.layers.int.new("s"); T = tile(bpy.data.materials["Tire"]); D = tile(bpy.data.materials["Trim"]); q = 6 / N
    for x, y, r, hw in wheels:
        s = 1 if y > 0 else -1; R = []
        for rr, yy in ((r * .70, hw * .93), (r * .92, hw), (r, hw * .74), (r, -hw * .8), (r * .8, -hw)):
            R.append([bm.verts.new((x + math.cos(2 * math.pi * i / S) * rr, y + s * yy, r + math.sin(2 * math.pi * i / S) * rr)) for i in range(S)])
        for a, b in zip(R, R[1:]):
            for i in range(S):
                j = (i + 1) % S; fc = bm.faces.new((a[i], a[j], b[j], b[i])); fc[cl] = 2; fc.smooth = True
                for lp in fc.loops: lp[uv].uv = T
        hub = bm.verts.new((x, y + s * hw * .70, r)); rim = [bm.verts.new(v.co) for v in R[0]]
        for i in range(S):
            j = (i + 1) % S; fc = bm.faces.new((hub, rim[i], rim[j])); fc[cl] = 2; fc.smooth = True
            for lp in fc.loops:
                p = lp.vert.co; lp[uv].uv = (1 - q / 2 + (p.x - x) / (r * .70) * q * .48, q / 2 + (p.z - r) / (r * .70) * q * .48)
        fc = bm.faces.new(R[-1]); fc[cl] = 2
        for lp in fc.loops: lp[uv].uv = D
    bmesh.ops.triangulate(bm, faces=bm.faces)
    for fc in bm.faces:     # outward: away from the wheel's middle
        w = min(wheels, key=lambda w: (Vector((w[0], w[1], w[2])) - fc.calc_center_median()).length); d = fc.calc_center_median() - Vector((w[0], w[1] - .0, w[2]))
        if fc.normal.dot(d) < 0: fc.normal_flip()
    me = bpy.data.meshes.new("W"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("P_W", me); sc.collection.objects.link(o); return o

def finish(sc, objs, name, before):
    # ---- one mesh, three surfaces
    mats = [bpy.data.materials.new(n) for n in ("ParkPaint", "ParkGlass", "ParkRest")]
    pm = bpy.data.materials["Paint"].node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value
    for m, c in zip(mats, (tuple(pm), (.02, .025, .035, 1), (1, 1, 1, 1))): m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = c; m.diffuse_color = c
    for o in objs:
        me = o.data; me.materials.clear(); [me.materials.append(m) for m in mats]
        for p, a in zip(me.polygons, me.attributes["s"].data): p.material_index = a.value
    for ob in sc.objects: ob.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); car = bpy.context.view_layer.objects.active; car.name = name; car.data.name = name
    car.data.set_sharp_from_angle(angle=math.radians(38))
    if not name.endswith("-park"): car.data.materials.clear(); car.data.materials.append(mats[2])
    car.data.transform(Matrix.Rotation(-math.pi / 2, 4, 'Z')); car.data.attributes.remove(car.data.attributes["s"])
    P = [v.co for v in car.data.vertices]
    print("PARKED", name, before, "->", len(car.data.polygons), "tris", len(P), "verts", "size", *[round(max(p[i] for p in P) - min(p[i] for p in P), 2) for i in range(3)], "middle", round((max(p.y for p in P) + min(p.y for p in P)) / -2, 2))
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', path_mode='STRIP', use_selection=True)

for f in files: one(f)
json.dump(colors, open(TABLE, "w"), indent=0)

# ---- the shared picture
from PIL import Image, ImageDraw
PX = 256; t = PX // N; A = 6; im = Image.new("RGB", (PX, PX), "#808080"); d = ImageDraw.Draw(im)
for i, h in enumerate(colors): d.rectangle([i % N * t, i // N * t, i % N * t + t - 1, i // N * t + t - 1], fill=h)
W = 6 * t * A; w = Image.new("RGB", (W, W), "#19191A"); d = ImageDraw.Draw(w); c = W / 2
def ring(r, f): d.ellipse([c - r * c, c - r * c, c + r * c, c + r * c], fill=f)
ring(.96, "#8E939A"); ring(.93, "#D2D6DB"); ring(.87, "#17171A"); ring(.55, "#3B3D42")
for i in range(5):
    for e in (-.155, .155):
        a = i * 2 * math.pi / 5 + math.pi / 2; P = []
        for r, k in ((.10, -.12), (.90, e - .075), (.90, e + .075), (.10, .12)): P.append((c + c * (math.cos(a) * r - math.sin(a) * k), c + c * (math.sin(a) * r + math.cos(a) * k)))
        d.polygon(P, fill="#C3C8CE")
ring(.21, "#A6ABB2"); ring(.12, "#2A2B30")
im.paste(w.resize((6 * t, 6 * t), Image.LANCZOS), (PX - 6 * t, PX - 6 * t)); atlas = Image.new("RGB", (PX * 4, PX * 4))
for k, h in enumerate(PAINTS):
    one_ = im.copy(); d = ImageDraw.Draw(one_)
    for i, f in ((PAINT, h), (GLASS, "#1B242B")): d.rectangle([i % N * t, i // N * t, i % N * t + t - 1, i // N * t + t - 1], fill=f)
    atlas.paste(one_, (k % 4 * PX, k // 4 * PX))
atlas.save(os.path.join(out, "CarPark.png"))
