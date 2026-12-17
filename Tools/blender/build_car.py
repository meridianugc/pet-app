"""Scripted stylized tuner coupe (late-90s twin-turbo coupe look) for Pocket Life.
Run: bvenv/bin/python build_car.py [outdir]
Front of the car faces +X, Z up, ground at z=0. Units = meters.
"""
import bpy, bmesh, math, sys, os
from mathutils import Vector, Matrix

OUT = sys.argv[1] if len(sys.argv) > 1 else "/home/user/car/out"
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# ---------------------------------------------------------------- materials
MATS = {}
def mat(name, color, metal=0.0, rough=0.5, emit=None, emit_strength=0.0, coat=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = rough
    if coat:
        b.inputs["Coat Weight"].default_value = coat
        b.inputs["Coat Roughness"].default_value = 0.03
    if emit:
        b.inputs["Emission Color"].default_value = (*emit, 1)
        b.inputs["Emission Strength"].default_value = emit_strength
    MATS[name] = m
    return m

mat("Paint", (0.60, 0.62, 0.65), metal=0.85, rough=0.30, coat=0.8)
mat("Stripe", (0.010, 0.10, 0.62), metal=0.4, rough=0.30, coat=0.8)
mat("StripeDark", (0.004, 0.025, 0.16), metal=0.4, rough=0.30, coat=0.8)
mat("Trim", (0.018, 0.018, 0.020), rough=0.55)
mat("Carbon", (0.03, 0.03, 0.035), metal=0.3, rough=0.25, coat=0.6)
mat("Glass", (0.02, 0.03, 0.045), rough=0.02, coat=1.0)
MATS["Glass"].node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 0.62
mat("Interior", (0.035, 0.035, 0.04), rough=0.7)
mat("Seat", (0.05, 0.05, 0.06), rough=0.85)
mat("SeatAccent", (0.02, 0.12, 0.6), rough=0.7)
mat("Gauge", (0.3, 0.6, 1.0), emit=(0.2, 0.5, 1.0), emit_strength=2.0)
mat("Chrome", (0.9, 0.9, 0.92), metal=1.0, rough=0.08)
mat("Rim", (0.80, 0.81, 0.83), metal=0.55, rough=0.28, coat=0.5)
mat("Tire", (0.012, 0.012, 0.013), rough=0.75)
mat("Caliper", (0.75, 0.04, 0.03), rough=0.35)
mat("Disc", (0.35, 0.35, 0.36), metal=1.0, rough=0.4)
mat("HeadLens", (0.85, 0.9, 1.0), rough=0.05, emit=(0.85, 0.92, 1.0), emit_strength=3.0)
mat("HeadHousing", (0.42, 0.45, 0.5), metal=0.3, rough=0.08, coat=1.0)
mat("HeadBezel", (0.01, 0.01, 0.012), rough=0.3)
mat("TailLens", (0.5, 0.0, 0.0), rough=0.1, emit=(1.0, 0.0, 0.0), emit_strength=1.6)
mat("Neon", (0.1, 0.3, 1.0), emit=(0.05, 0.35, 1.0), emit_strength=25.0)
mat("Titanium", (0.45, 0.42, 0.55), metal=1.0, rough=0.2)
mat("Indicator", (1.0, 0.45, 0.05), rough=0.1, emit=(1.0, 0.4, 0.02), emit_strength=1.5)

def link(obj, coll=None):
    (coll or scene.collection).objects.link(obj)
    return obj

def mesh_obj(name, bm, mats):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(MATS[m])
    o = bpy.data.objects.new(name, me)
    return link(o)

def set_active(o):
    for s in bpy.context.selected_objects:
        s.select_set(False)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)

def smooth(o, angle=32):
    set_active(o)
    bpy.ops.object.shade_auto_smooth(angle=math.radians(angle))

def box(name, size, loc, mat_name, rot=(0, 0, 0), bevel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    if bevel:
        bmesh.ops.bevel(bm, geom=bm.edges[:] , offset=bevel, segments=2, affect='EDGES', profile=0.5)
    o = mesh_obj(name, bm, [mat_name])
    o.location = loc
    o.rotation_euler = rot
    return o

def cyl(name, r, depth, loc, mat_name, axis='Y', verts=24, rot=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=verts, radius1=r, radius2=r, depth=depth)
    o = mesh_obj(name, bm, [mat_name])
    o.location = loc
    if rot:
        o.rotation_euler = rot
    elif axis == 'Y':
        o.rotation_euler = (math.pi / 2, 0, 0)
    elif axis == 'X':
        o.rotation_euler = (0, math.pi / 2, 0)
    return o

def apply_all(o):
    set_active(o)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

# ---------------------------------------------------------------- loft helper
def loft(name, sections, mat_for_face, cap_start=True, cap_end=True, mats=()):
    """sections: list of rings (list of (x,y,z)). Faces between consecutive rings.
    mat_for_face(seg_index, ring_face_index) -> material index."""
    bm = bmesh.new()
    rings = [[bm.verts.new(p) for p in ring] for ring in sections]
    n = len(sections[0])
    for s in range(len(rings) - 1):
        a, b = rings[s], rings[s + 1]
        for j in range(n):
            k = (j + 1) % n
            try:
                f = bm.faces.new((a[j], a[k], b[k], b[j]))
            except ValueError:
                continue
            f.material_index = mat_for_face(s, j)
    if cap_start:
        f = bm.faces.new(list(reversed(rings[0])))
        f.material_index = 0
    if cap_end:
        f = bm.faces.new(rings[-1])
        f.material_index = 0
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

# ---------------------------------------------------------------- lower body
# x, half width, bottom z, shoulder z, top z, crown
ST = [
    (2.34, 0.80, 0.25, 0.72, 0.785, 0.00),
    (2.29, 0.87, 0.21, 0.77, 0.825, 0.01),
    (2.08, 0.895, 0.20, 0.79, 0.850, 0.015),
    (1.70, 0.900, 0.20, 0.80, 0.865, 0.03),
    (1.33, 0.915, 0.20, 0.805, 0.875, 0.035),
    (0.75, 0.890, 0.20, 0.81, 0.890, 0.02),
    (-0.10, 0.885, 0.20, 0.815, 0.915, 0.01),
    (-0.95, 0.885, 0.20, 0.83, 0.935, 0.0),
    (-1.33, 0.925, 0.20, 0.84, 0.950, 0.0),
    (-1.65, 0.915, 0.20, 0.845, 0.967, 0.0),
    (-2.05, 0.890, 0.22, 0.85, 0.985, 0.0),
    (-2.24, 0.860, 0.28, 0.83, 0.960, 0.0),
    (-2.31, 0.800, 0.36, 0.76, 0.880, 0.0),
]

def body_ring(x, w, zb, zs, zt, cr):
    s1 = min(0.47, zs - 0.16)   # main stripe bottom
    s2 = s1 + 0.075             # main stripe top
    s3 = s2 + 0.022             # gap
    s4 = s3 + 0.018             # pin stripe top
    half = [
        (w - 0.07, zb),       # 1 bottom outer
        (w - 0.01, zb + 0.13),  # 2 rocker
        (w, s1), (w, s2), (w, s3), (w, s4),  # 3..6 stripes
        (w, zs),              # 7 shoulder
        (w - 0.11, zt),       # 8 top edge
    ]
    ring = [(x, 0, zb)]
    ring += [(x, y, z) for y, z in half]
    ring += [(x, 0, zt + cr)]
    ring += [(x, -y, z) for y, z in reversed(half)]
    return ring

# ring has 1 + 8 + 1 + 8 = 18 points; faces j: j->j+1
# left side faces: 0 bottom, 1 rocker-lower, 2 lower side, 3 stripe, 4 gap, 5 pin, 6 upper side, 7 shoulder-top edge, 8 top-left
# right side mirrored: 9 top-right, 10 edge, 11 upper, 12 pin, 13 gap, 14 stripe, 15 lower, 16 rocker, 17 bottom
def body_mat(seg, j):
    if j in (3, 14):
        return 1
    if j in (5, 12):
        return 2
    if j in (0, 17):
        return 3
    return 0

rings = [body_ring(*s) for s in ST]
bm = loft("Body", rings, body_mat)
body = mesh_obj("Body", bm, ["Paint", "Stripe", "StripeDark", "Trim"])

# wheel arch cutters
WX = (1.33, -1.33)
WR = 0.335          # tire radius
WZ = WR
for i, wx in enumerate(WX):
    c = cyl(f"cut{i}", 0.405, 2.4, (wx, 0, WZ + 0.015), "Trim", verts=32)
    mod = body.modifiers.new("arch", 'BOOLEAN')
    mod.object = c
    mod.operation = 'DIFFERENCE'
    mod.solver = 'EXACT'
    set_active(body)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.data.objects.remove(c)

# fender flares (wheel arch lips) - half torus shells
def arch_lip(name, wx, side):
    bm = bmesh.new()
    segs = 20
    r_in, r_out = 0.405, 0.445
    t = 0.05
    y0 = side * (0.905 if wx > 0 else 0.915)
    verts = []
    for i in range(segs + 1):
        a = math.radians(-8 + (196 * i / segs))
        ca, sa = math.cos(a), math.sin(a)
        ring = [
            (wx + ca * r_in, y0, WZ + 0.015 + sa * r_in),
            (wx + ca * r_out, y0 + side * 0.02, WZ + 0.015 + sa * r_out),
            (wx + ca * r_out, y0 - side * t, WZ + 0.015 + sa * r_out),
            (wx + ca * r_in, y0 - side * t, WZ + 0.015 + sa * r_in),
        ]
        verts.append([bm.verts.new(p) for p in ring])
    for i in range(segs):
        a, b = verts[i], verts[i + 1]
        for j in range(4):
            k = (j + 1) % 4
            bm.faces.new((a[j], a[k], b[k], b[j]))
    bm.faces.new(verts[0]); bm.faces.new(list(reversed(verts[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_obj(name, bm, ["Paint"])

# wheel wells (dark shells)
for i, wx in enumerate(WX):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=False, segments=28, radius1=0.40, radius2=0.40, depth=1.70)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, 'X'))
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -0.12], context='VERTS')
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    o = mesh_obj(f"WheelWell_{i}", bm, ["Trim"])
    o.location = (wx, 0, WZ + 0.015)
    for side in (1, -1):
        arch_lip(f"ArchLip_{i}_{side}", wx, side)

# ---------------------------------------------------------------- greenhouse
# x, belt half width, belt z, roof half width, roof z
GH = [
    (0.86, 0.79, 0.880, 0.775, 0.888),
    (0.02, 0.79, 0.908, 0.675, 1.36),
    (-0.92, 0.79, 0.932, 0.680, 1.365),
    (-1.62, 0.80, 0.963, 0.735, 1.005),
]
def gh_ring(x, wb, zb, wr, zr):
    return [(x, wb, zb), (x, wr, zr), (x, 0, zr + 0.02), (x, -wr, zr), (x, -wb, zb)]
ghr = [gh_ring(*g) for g in GH]
bm = bmesh.new()
R = [[bm.verts.new(p) for p in r] for r in ghr]
faces = {}
for s in range(3):
    a, b = R[s], R[s + 1]
    for j in range(4):
        f = bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
        faces[(s, j)] = f
# rear cap (small vertical face down to trunk)
bm.faces.new(list(reversed(R[-1])))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
for f in bm.faces:
    f.normal_update()
def inset(region, thick, depth=-0.012):
    res = bmesh.ops.inset_region(bm, faces=region, thickness=thick, depth=depth, use_even_offset=True)
    for f in region:
        f.material_index = 1
# windshield
inset([faces[(0, 1)], faces[(0, 2)]], 0.055)
# rear window
inset([faces[(2, 1)], faces[(2, 2)]], 0.05)
# side windows (seg 0 + seg 1 sides)
inset([faces[(0, 0)], faces[(1, 0)]], 0.04)
inset([faces[(0, 3)], faces[(1, 3)]], 0.04)
inset([faces[(2, 0)]], 0.05)
inset([faces[(2, 3)]], 0.05)
cabin = mesh_obj("Cabin", bm, ["Paint", "Glass"])

# B-pillar black trim + window seals
for side in (1, -1):
    box(f"BPillar_{side}", (0.06, 0.02, 0.44), (-0.50, side * 0.738, 1.14), "Trim",
        rot=(side * 0.25, 0, 0))

# ---------------------------------------------------------------- front details (v2)
def hull(name, pts, mat_name):
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in pts]
    bmesh.ops.convex_hull(bm, input=vs)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_obj(name, bm, [mat_name])

def grow(pts, k=1.06, back=0.008):
    cx = sum(p[0] for p in pts) / len(pts); cy = sum(p[1] for p in pts) / len(pts); cz = sum(p[2] for p in pts) / len(pts)
    return [(cx + (p[0] - cx) * 1.0 - back, cy + (p[1] - cy) * k, cz + (p[2] - cz) * (k + 0.1)) for p in pts]

# big angular headlights that wrap around the corner
for side in (1, -1):
    face = [(2.357, 0.27, 0.676), (2.357, 0.27, 0.770), (2.335, 0.80, 0.792), (2.330, 0.80, 0.700),
            (2.25, 0.885, 0.79), (2.25, 0.885, 0.73)]
    inner = [(2.27, 0.27, 0.68), (2.27, 0.27, 0.765), (2.25, 0.76, 0.785), (2.25, 0.76, 0.705),
             (2.20, 0.84, 0.785), (2.20, 0.84, 0.735)]
    pts = [(x, side * y, z) for x, y, z in face + inner]
    hull(f"HeadBezel_{side}", grow(pts), "HeadBezel")
    hull(f"Headlight_{side}", pts, "HeadHousing")
    for k, (yy, rr) in enumerate(((0.66, 0.040), (0.44, 0.036))):
        cyl(f"ProjRing_{side}_{k}", rr + 0.012, 0.02, (2.352, side * yy, 0.733), "Chrome", axis='X', verts=24)
        cyl(f"Projector_{side}_{k}", rr, 0.024, (2.356, side * yy, 0.733), "HeadLens", axis='X', verts=24)
    box(f"Indicator_{side}", (0.012, 0.13, 0.016), (2.358, side * 0.335, 0.694), "Indicator")
    # side marker on the front fender
    box(f"SideMarker_{side}", (0.07, 0.01, 0.02), (1.00, side * 0.913, 0.72), "Indicator")

# slim grille between the lamps
hull("Grille", [(2.36, -0.25, 0.69), (2.36, 0.25, 0.69), (2.36, -0.25, 0.765), (2.36, 0.25, 0.765),
                (2.28, -0.25, 0.69), (2.28, 0.25, 0.69), (2.28, -0.25, 0.765), (2.28, 0.25, 0.765)], "Trim")
for k in range(4):
    box(f"GrilleBar_{k}", (0.01, 0.48, 0.007), (2.362, 0, 0.70 + k * 0.018), "Chrome")

# sculpted front bumper
bp = []
for sy in (1, -1):
    bp += [(2.395, sy * 0.74, 0.24), (2.40, sy * 0.70, 0.60), (2.37, sy * 0.84, 0.645), (2.36, sy * 0.86, 0.26),
           (2.20, sy * 0.88, 0.24), (2.20, sy * 0.88, 0.65)]
bump = hull("FrontBumper", bp, "Paint")
# big centre intake (trapezoid, wider at the bottom)
ip = []
for sy in (1, -1):
    ip += [(2.405, sy * 0.47, 0.57), (2.405, sy * 0.53, 0.29), (2.33, sy * 0.47, 0.57), (2.33, sy * 0.53, 0.29)]
hull("Intake", ip, "Trim")
for k in range(9):
    z = 0.305 + k * 0.03
    w = 0.52 - (z - 0.29) / 0.28 * 0.06
    box(f"Intercooler_{k}", (0.01, 2 * w - 0.05, 0.008), (2.41, 0, z), "Chrome")
# brake ducts, angled
for side in (1, -1):
    dp = [(2.405, side * 0.61, 0.32), (2.405, side * 0.71, 0.32), (2.405, side * 0.63, 0.50), (2.40, side * 0.73, 0.50),
          (2.33, side * 0.61, 0.32), (2.33, side * 0.71, 0.32), (2.33, side * 0.63, 0.50), (2.33, side * 0.73, 0.50)]
    hull(f"BrakeDuct_{side}", dp, "Trim")
    for k in range(4):
        box(f"DuctFin_{side}_{k}", (0.01, 0.10, 0.006), (2.41, side * 0.67, 0.345 + k * 0.045), "Disc")
    box(f"Fog_{side}", (0.012, 0.09, 0.03), (2.40, side * 0.69, 0.575), "HeadLens")

# hood: NACA-style carbon duct + panel lines
hull("HoodDuct", [(2.05, -0.13, 0.857), (2.05, 0.13, 0.857), (1.70, -0.20, 0.875), (1.70, 0.20, 0.875),
                  (2.05, -0.13, 0.866), (2.05, 0.13, 0.866), (1.70, -0.20, 0.885), (1.70, 0.20, 0.885)], "Carbon")
for side in (1, -1):
    # hood seam following the hood edge
    hull(f"HoodSeam_{side}", [(2.30, side * 0.74, 0.826), (2.30, side * 0.746, 0.826),
                              (0.86, side * 0.765, 0.893), (0.86, side * 0.771, 0.893),
                              (2.30, side * 0.74, 0.831), (2.30, side * 0.746, 0.831),
                              (0.86, side * 0.765, 0.898), (0.86, side * 0.771, 0.898)], "Trim")
hull("HoodSeamBack", [(0.86, -0.77, 0.892), (0.86, 0.77, 0.892), (0.866, -0.77, 0.892), (0.866, 0.77, 0.892),
                      (0.86, -0.77, 0.899), (0.86, 0.77, 0.899), (0.866, -0.77, 0.899), (0.866, 0.77, 0.899)], "Trim")
# wipers
for k, yy in enumerate((0.25, -0.40)):
    box(f"Wiper_{k}", (0.02, 0.55, 0.012), (0.84, yy, 0.905), "Trim", rot=(0, 0, math.radians(-8)))

# ---------------------------------------------------------------- rear details
for side in (1, -1):
    for k, yy in enumerate((0.44, 0.66)):
        cyl(f"TailRing_{side}_{k}", 0.098, 0.03, (-2.315, side * yy, 0.70), "Chrome", axis='X', verts=24)
        cyl(f"TailLens_{side}_{k}", 0.085, 0.034, (-2.318, side * yy, 0.70), "TailLens", axis='X', verts=24)
        cyl(f"TailInner_{side}_{k}", 0.035, 0.036, (-2.32, side * yy, 0.70), "Trim", axis='X', verts=16)
box("PlateRecess", (0.02, 0.36, 0.14), (-2.315, 0, 0.53), "Trim")
box("RearBumperLower", (0.05, 1.30, 0.06), (-2.30, 0, 0.36), "Trim")
# exhaust
cyl("Exhaust", 0.055, 0.22, (-2.33, -0.52, 0.33), "Titanium", axis='X', verts=20)
cyl("ExhaustInner", 0.042, 0.23, (-2.33, -0.52, 0.33), "Trim", axis='X', verts=20)

# mirrors
for side in (1, -1):
    box(f"MirrorStalk_{side}", (0.06, 0.08, 0.03), (0.62, side * 0.86, 0.96), "Trim")
    box(f"Mirror_{side}", (0.10, 0.13, 0.08), (0.60, side * 0.93, 0.99), "Paint", bevel=0.015)
    # door handle
    box(f"DoorHandle_{side}", (0.10, 0.012, 0.022), (-0.40, side * 0.892, 0.79), "Trim")
# door seams
for side in (1, -1):
    box(f"DoorSeamF_{side}", (0.006, 0.006, 0.52), (0.72, side * 0.895, 0.55), "Trim")
    box(f"DoorSeamR_{side}", (0.006, 0.006, 0.52), (-0.80, side * 0.889, 0.56), "Trim",
        rot=(0, math.radians(-4), 0))
# antenna-free roof spoiler lip
box("RoofLip", (0.08, 1.20, 0.015), (-0.98, 0, 1.36), "Paint", rot=(0, math.radians(-8), 0))


# ---------------------------------------------------------------- interior (seen through the glass)
box("Tub", (2.3, 1.62, 0.12), (-0.40, 0, 0.42), "Interior")
box("Dash", (0.32, 1.50, 0.16), (0.60, 0, 0.86), "Interior", bevel=0.02)
box("DashTop", (0.30, 1.48, 0.02), (0.58, 0, 0.945), "Interior")
box("Cluster", (0.06, 0.32, 0.10), (0.48, -0.38, 0.93), "Interior", bevel=0.01)
for k, yy in enumerate((-0.30, -0.38, -0.46)):
    cyl(f"Gauge_{k}", 0.035, 0.01, (0.448, yy, 0.935), "Gauge", axis='X', verts=16)
box("Console", (0.60, 0.20, 0.22), (0.20, 0, 0.56), "Interior", bevel=0.02)
box("Shifter", (0.03, 0.03, 0.14), (0.15, 0, 0.72), "Chrome")
# steering wheel (right-hand drive)
bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=False, segments=20, radius1=0.175, radius2=0.175, depth=0.03)
wheel_ring = mesh_obj("SteerRing", bm, ["Seat"])
wheel_ring.location = (0.33, -0.38, 0.88); wheel_ring.rotation_euler = (0, math.radians(90 - 25), 0)
box("SteerHub", (0.04, 0.12, 0.08), (0.34, -0.38, 0.88), "Seat", rot=(0, math.radians(-25), 0))
box("SteerColumn", (0.30, 0.05, 0.05), (0.47, -0.38, 0.84), "Interior", rot=(0, math.radians(-25), 0))
for side, yy in ((1, 0.38), (-1, -0.38)):
    hull(f"SeatBase_{side}", [(x, yy + dy, z) for x in (-0.05, 0.40) for dy in (-0.24, 0.24) for z in (0.48, 0.60)], "Seat")
    hull(f"SeatBack_{side}", [(-0.05, yy + dy, 0.55) for dy in (-0.25, 0.25)] + [(-0.20, yy + dy, 1.20) for dy in (-0.20, 0.20)]
         + [(-0.13, yy + dy, 0.55) for dy in (-0.25, 0.25)] + [(-0.27, yy + dy, 1.18) for dy in (-0.20, 0.20)], "Seat")
    box(f"SeatStripe_{side}", (0.02, 0.10, 0.55), (-0.115, yy, 0.86), "SeatAccent", rot=(0, math.radians(-13), 0))
    for dy in (-0.21, 0.21):
        box(f"Bolster_{side}_{dy}", (0.10, 0.06, 0.50), (-0.08, yy + dy, 0.86), "Seat", rot=(0, math.radians(-13), 0))
box("RearShelf", (0.45, 1.40, 0.04), (-1.40, 0, 0.92), "Interior")

# ---------------------------------------------------------------- wheels
def wheel(name, wx, side):
    root = bpy.data.objects.new(name, None)
    link(root)
    root.location = (wx, side * 0.79, WZ)
    parts = []
    # tire
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=WR, radius2=WR, depth=0.245)
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if abs(e.verts[0].co.z) > 0.1 and abs(e.verts[1].co.z) > 0.1 and
                              e.verts[0].co.z * e.verts[1].co.z > 0 and len(e.link_faces) == 2 and
                              any(len(f.verts) > 4 for f in e.link_faces)],
                    offset=0.04, segments=3, affect='EDGES', profile=0.6)
    t = mesh_obj(name + "_Tire", bm, ["Tire"])
    parts.append(t)
    # rim: dish + spokes on outer face (+z local -> outward)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=0.25, radius2=0.25, depth=0.03)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, 0.1))
    rim = mesh_obj(name + "_RimBarrel", bm, ["Disc"])
    parts.append(rim)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=False, segments=32, radius1=0.258, radius2=0.258, depth=0.03)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, 0.112))
    parts.append(mesh_obj(name + "_RimLip", bm, ["Rim"]))
    # 5 split (double) spokes, tapered, slightly concave
    for k in range(5):
        base = k * 2 * math.pi / 5
        for off in (-0.032, 0.032):
            bm = bmesh.new()
            pts = [(0.05, -0.016), (0.245, -0.017), (0.245, 0.017), (0.05, 0.016)]
            top = [bm.verts.new((x, y + off * (0.15 + 0.85 * x / 0.235), 0.150 - 0.022 * (x / 0.245))) for x, y in pts]
            bot = [bm.verts.new((x, y + off * (0.15 + 0.85 * x / 0.235), 0.112 - 0.0 * (x / 0.245))) for x, y in pts]
            bm.faces.new(top); bm.faces.new(list(reversed(bot)))
            for j in range(4):
                q = (j + 1) % 4
                bm.faces.new((top[j], bot[j], bot[q], top[q]))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(base, 3, 'Z'))
            parts.append(mesh_obj(f"{name}_Spoke{k}{off}", bm, ["Rim"]))
    # polished outer lip face
    bm = bmesh.new()
    bmesh.ops.create_circle(bm, segments=32, radius=0.258)
    inner = bmesh.ops.create_circle(bm, segments=32, radius=0.232)
    bm.free()
    bm = bmesh.new()
    o_r = [bm.verts.new((math.cos(i * math.pi / 16) * 0.262, math.sin(i * math.pi / 16) * 0.262, 0.128)) for i in range(32)]
    i_r = [bm.verts.new((math.cos(i * math.pi / 16) * 0.232, math.sin(i * math.pi / 16) * 0.232, 0.122)) for i in range(32)]
    for i in range(32):
        j = (i + 1) % 32
        bm.faces.new((o_r[i], o_r[j], i_r[j], i_r[i]))
    parts.append(mesh_obj(name + "_LipFace", bm, ["Rim"]))
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.055, radius2=0.045, depth=0.04)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, 0.14))
    parts.append(mesh_obj(name + "_Hub", bm, ["Rim"]))
    for k in range(5):
        a = k * 2 * math.pi / 5
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.009, radius2=0.009, depth=0.02)
        bmesh.ops.translate(bm, verts=bm.verts, vec=(math.cos(a) * 0.035, math.sin(a) * 0.035, 0.158))
        parts.append(mesh_obj(f"{name}_Nut{k}", bm, ["Chrome"]))
    # brake disc + caliper (behind spokes)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=28, radius1=0.17, radius2=0.17, depth=0.025)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, 0.06))
    parts.append(mesh_obj(name + "_Disc", bm, ["Disc"]))
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=(0.07, 0.14, 0.05), verts=bm.verts)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0.0, 0.0, 0.07))
    bmesh.ops.translate(bm, verts=bm.verts, vec=(-0.13 if wx > 0 else 0.13, 0.05, 0))
    parts.append(mesh_obj(name + "_Caliper", bm, ["Caliper"]))
    # join, orient (local +Z -> +side Y)
    set_active(parts[0])
    for p in parts:
        p.select_set(True)
    bpy.ops.object.join()
    w = bpy.context.view_layer.objects.active
    w.name = name
    w.rotation_euler = (-side * math.pi / 2, 0, 0)
    w.location = (wx, side * 0.79, WZ)
    bpy.data.objects.remove(root)
    smooth(w, 40)
    return w

wheels = [wheel("Wheel_FL", WX[0], 1), wheel("Wheel_FR", WX[0], -1),
          wheel("Wheel_RL", WX[1], 1), wheel("Wheel_RR", WX[1], -1)]

# ---------------------------------------------------------------- KIT parts
kit = bpy.data.collections.new("Kit"); scene.collection.children.link(kit)
def to_kit(o):
    for c in o.users_collection:
        c.objects.unlink(o)
    kit.objects.link(o)
    return o

def join(name, objs):
    set_active(objs[0])
    for o in objs:
        o.select_set(True)
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = name
    return o

# GT wing (tall, carbon, on uprights)
wing_parts = []
bm = bmesh.new()
# airfoil profile extruded across Y
prof = [(0.0, 0.0), (0.06, 0.03), (0.18, 0.035), (0.30, 0.015), (0.32, 0.0), (0.18, 0.005), (0.06, -0.01)]
L = [bm.verts.new((-px, 0.78, pz)) for px, pz in prof]
Rr = [bm.verts.new((-px, -0.78, pz)) for px, pz in prof]
n = len(prof)
for j in range(n):
    k = (j + 1) % n
    bm.faces.new((L[j], L[k], Rr[k], Rr[j]))
bm.faces.new(L); bm.faces.new(list(reversed(Rr)))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
blade = mesh_obj("WingBlade", bm, ["Carbon"])
blade.location = (-1.90, 0, 1.24)
blade.rotation_euler = (0, math.radians(-7), 0)
wing_parts.append(blade)
for side in (1, -1):
    wing_parts.append(box(f"Endplate_{side}", (0.36, 0.012, 0.16), (-2.04, side * 0.785, 1.24), "Carbon"))
    wing_parts.append(box(f"Upright_{side}", (0.12, 0.02, 0.27), (-2.0, side * 0.48, 1.105), "Trim",
                          rot=(0, math.radians(12), 0)))
wing = to_kit(join("Kit_Spoiler_GTWing", wing_parts))
# trunk ducktail (stock-style lip, alternative spoiler)
duck = to_kit(box("Kit_Spoiler_Ducktail", (0.16, 1.55, 0.05), (-2.16, 0, 1.0), "Paint",
                  rot=(0, math.radians(-12), 0), bevel=0.01))
duck.hide_render = True

# front lip
lip = to_kit(box("Kit_FrontLip", (0.14, 1.66, 0.025), (2.34, 0, 0.215), "Carbon", bevel=0.006))
# side skirts
sk = []
for side in (1, -1):
    sk.append(box(f"Skirt_{side}", (1.86, 0.07, 0.07), (0.0, side * 0.885, 0.235), "Paint", bevel=0.012))
    sk.append(box(f"SkirtLine_{side}", (1.80, 0.01, 0.014), (0.0, side * 0.922, 0.255), "Stripe"))
to_kit(join("Kit_SideSkirts", sk))
# rear diffuser
dif = [box("DiffBase", (0.30, 1.30, 0.03), (-2.20, 0, 0.27), "Carbon", rot=(0, math.radians(14), 0))]
for k in range(5):
    dif.append(box(f"DiffFin{k}", (0.30, 0.012, 0.09), (-2.22, -0.52 + k * 0.26, 0.25), "Carbon",
                   rot=(0, math.radians(14), 0)))
to_kit(join("Kit_RearDiffuser", dif))
# underglow neon
neon = []
neon.append(box("NeonL", (2.6, 0.03, 0.02), (0, 0.80, 0.18), "Neon"))
neon.append(box("NeonR", (2.6, 0.03, 0.02), (0, -0.80, 0.18), "Neon"))
neon.append(box("NeonF", (0.03, 1.2, 0.02), (1.95, 0, 0.18), "Neon"))
neon.append(box("NeonB", (0.03, 1.2, 0.02), (-1.95, 0, 0.18), "Neon"))
neon_obj = to_kit(join("Kit_Neon", neon))
# neon light
ld = bpy.data.lights.new("NeonGlow", 'AREA'); ld.shape = 'RECTANGLE'; ld.size = 3.6; ld.size_y = 1.6
ld.energy = 140; ld.color = (0.1, 0.35, 1.0)
lo = bpy.data.objects.new("Kit_NeonGlow", ld); lo.location = (0, 0, 0.16); lo.rotation_euler = (math.pi, 0, 0)
kit.objects.link(lo)

for nm in ("Body", "Cabin"):
    o = bpy.data.objects[nm]
    m = o.modifiers.new("crisp", 'BEVEL')
    m.width = 0.012; m.segments = 2; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(25)
    m.harden_normals = True
# group body bits
for o in list(scene.collection.objects):
    if o.type == 'MESH' and not o.name.startswith("Wheel_"):
        smooth(o, 32)
for o in kit.objects:
    if o.type == 'MESH':
        smooth(o, 32)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "tuner_car.blend"))
print("BUILT")
