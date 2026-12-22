# Renders the auto shop's part art: one transparent PNG per part, 3/4 studio view.
# python parts.py OUTDIR [names...]
import bpy, bmesh, math, sys, os
from mathutils import Vector, Euler

OUT = sys.argv[1]
ONLY = set(sys.argv[2:])
RES = 320

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 28; sc.cycles.use_denoising = True
    sc.render.resolution_x = sc.render.resolution_y = RES
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.5, 0.55, 0.65, 1)
    w.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.35
    for name, loc, size, e, col in (("Key", (3, -3, 4), 3, 500, (1, 0.97, 0.92)), ("Fill", (-4, -2, 2), 4, 180, (0.8, 0.88, 1)),
                                    ("Rim", (-2, 4, 3), 2.5, 500, (0.75, 0.85, 1)), ("Top", (0, 0, 6), 5, 150, (1, 1, 1))):
        ld = bpy.data.lights.new(name, 'AREA'); ld.size = size; ld.energy = e; ld.color = col
        o = bpy.data.objects.new(name, ld); sc.collection.objects.link(o); o.location = loc
        o.rotation_euler = (Vector((0, 0, 0)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    return sc

MATS = {}
def mat(name, color, metal=0.0, rough=0.4, emit=None, coat=0.0):
    key = (name, color, metal, rough, emit)
    if key in MATS: return MATS[key]
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1); b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = rough
    if coat: b.inputs["Coat Weight"].default_value = coat
    if emit: b.inputs["Emission Color"].default_value = (*emit, 1); b.inputs["Emission Strength"].default_value = 6
    MATS[key] = m
    return m

def srgb(h):
    h = h.lstrip('#'); c = [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)

STEEL = lambda: mat("Steel", (0.62, 0.63, 0.66), 1, 0.25)
ALU = lambda: mat("Alu", (0.8, 0.81, 0.83), 1, 0.18)
DARK = lambda: mat("Dark", (0.03, 0.03, 0.035), 0.3, 0.45)
RUBBER = lambda: mat("Rubber", (0.018, 0.018, 0.02), 0, 0.75)
CARBON = lambda: mat("Carbon", (0.02, 0.021, 0.025), 0.2, 0.15, coat=1)
CHROME = lambda: mat("Chrome", (0.9, 0.9, 0.92), 1, 0.05)
RED = lambda: mat("Red", srgb("#C41E1A"), 0, 0.3, coat=1)
BLUE = lambda: mat("Blue", srgb("#2B5BD7"), 0.3, 0.3, coat=1)
GOLD = lambda: mat("Gold", srgb("#C9A13B"), 1, 0.25)
PAINT = lambda: mat("Paint", srgb("#2F6FD6"), 0.5, 0.28, coat=1)

def put(o, m, loc=(0, 0, 0), rot=(0, 0, 0)):
    o.location = loc; o.rotation_euler = rot
    if m is not None: o.data.materials.append(m)
    bpy.ops.object.shade_smooth() if o.type == 'MESH' and len(o.data.polygons) > 40 else None
    return o

def cyl(r, d, m, loc=(0, 0, 0), rot=(0, 0, 0), v=48, r2=None):
    if r2 is None: bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=d, vertices=v)
    else: bpy.ops.mesh.primitive_cone_add(radius1=r, radius2=r2, depth=d, vertices=v)
    return put(bpy.context.active_object, m, loc, rot)

def box(s, m, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.02):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.active_object; o.scale = s
    bpy.ops.object.transform_apply(scale=True)
    if bevel:
        mod = o.modifiers.new("B", 'BEVEL'); mod.width = bevel; mod.segments = 3
    return put(o, m, loc, rot)

def torus(R, r, m, loc=(0, 0, 0), rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=64, minor_segments=20)
    return put(bpy.context.active_object, m, loc, rot)

def sphere(r, m, loc=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, segments=40, ring_count=20)
    o = bpy.context.active_object; o.scale = scale
    return put(o, m, loc)

def tube(points, r, m):
    cd = bpy.data.curves.new("T", 'CURVE'); cd.dimensions = '3D'; cd.bevel_depth = r; cd.bevel_resolution = 6
    sp = cd.splines.new('BEZIER'); sp.bezier_points.add(len(points) - 1)
    for p, c in zip(sp.bezier_points, points):
        p.co = c; p.handle_left_type = p.handle_right_type = 'AUTO'
    o = bpy.data.objects.new("T", cd); bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(m)
    return o

def frame(sc, yaw=35, pitch=22, lens=50, fill=0.82):
    objs = [o for o in sc.objects if o.type in ('MESH', 'CURVE')]
    bpy.context.view_layer.update()
    pts = []
    for o in objs:
        for c in o.bound_box: pts.append(o.matrix_world @ Vector(c))
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    ctr = (lo + hi) / 2; rad = (hi - lo).length / 2
    cd = bpy.data.cameras.new("C"); cd.lens = lens
    cam = bpy.data.objects.new("C", cd); sc.collection.objects.link(cam); sc.camera = cam
    d = Vector((math.cos(math.radians(pitch)) * math.sin(math.radians(yaw)), -math.cos(math.radians(pitch)) * math.cos(math.radians(yaw)), math.sin(math.radians(pitch))))
    fov = 2 * math.atan(18 / lens)
    dist = rad / math.sin(fov / 2) * (1 / fill) * 0.74
    cam.location = ctr + d * dist
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()

# ---------- Parts ----------

def turbo(x=0, y=0, s=1.0):
    # compressor scroll + turbine housing + center section + inlet
    cyl(0.34 * s, 0.26 * s, ALU(), (x, y, 0), (0, math.pi / 2, 0))
    torus(0.32 * s, 0.12 * s, ALU(), (x + 0.02 * s, y, 0), (0, math.pi / 2, 0))
    cyl(0.2 * s, 0.22 * s, ALU(), (x + 0.26 * s, y, 0), (0, math.pi / 2, 0))
    cyl(0.16 * s, 0.04 * s, CHROME(), (x + 0.38 * s, y, 0), (0, math.pi / 2, 0))
    cyl(0.12 * s, 0.03 * s, DARK(), (x + 0.395 * s, y, 0), (0, math.pi / 2, 0))
    cyl(0.14 * s, 0.22 * s, STEEL(), (x - 0.22 * s, y, 0), (0, math.pi / 2, 0))
    torus(0.27 * s, 0.11 * s, mat("Hot", (0.25, 0.2, 0.18), 1, 0.45), (x - 0.38 * s, y, 0), (0, math.pi / 2, 0))
    cyl(0.29 * s, 0.22 * s, mat("Hot", (0.25, 0.2, 0.18), 1, 0.45), (x - 0.38 * s, y, 0), (0, math.pi / 2, 0))
    cyl(0.1 * s, 0.34 * s, ALU(), (x + 0.02 * s, y + 0.22 * s, 0.4 * s))   # outlet
    cyl(0.13 * s, 0.04 * s, BLUE(), (x + 0.02 * s, y + 0.22 * s, 0.57 * s))

def p_turbo(): turbo()
def p_twin(): turbo(0, -0.55); turbo(0, 0.55)
def p_supercharger():
    box((1.3, 0.62, 0.42), ALU(), (0, 0, 0.22), bevel=0.12)
    for i in range(7): box((1.2, 0.03, 0.05), ALU(), (0, -0.27 + i * 0.09, 0.45), bevel=0.01)
    cyl(0.26, 0.24, ALU(), (0.75, 0, 0.18), (0, math.pi / 2, 0))
    cyl(0.22, 0.08, DARK(), (0.9, 0, 0.18), (0, math.pi / 2, 0))
    cyl(0.17, 0.06, STEEL(), (0.96, 0, 0.18), (0, math.pi / 2, 0))
    for i, z in enumerate((0.0,)):
        box((1.3, 0.7, 0.06), DARK(), (0, 0, -0.02), bevel=0.02)
    box((0.5, 0.2, 0.06), RED(), (-0.1, 0, 0.47), bevel=0.02)
def p_cam():
    cyl(0.07, 1.8, STEEL(), (0, 0, 0), (0, math.pi / 2, 0))
    for i in range(8):
        x = -0.75 + i * 0.21
        o = cyl(0.13, 0.08, STEEL(), (x, 0, 0), (0, math.pi / 2, 0))
        o.scale = (1, 1.3, 1); o.rotation_euler = (i * 0.9, math.pi / 2, 0)
    cyl(0.22, 0.05, GOLD(), (0.95, 0, 0), (0, math.pi / 2, 0), v=24)
def p_intake():
    cyl(0.28, 0.5, mat("Filter", (0.75, 0.08, 0.08), 0, 0.85), (0.55, 0, 0), (0, math.pi / 2, 0), r2=0.22)
    cyl(0.29, 0.05, CHROME(), (0.31, 0, 0), (0, math.pi / 2, 0))
    cyl(0.23, 0.05, CHROME(), (0.8, 0, 0), (0, math.pi / 2, 0))
    tube([(0.3, 0, 0), (-0.1, 0, 0), (-0.45, 0.3, 0.15), (-0.6, 0.7, 0.2)], 0.15, mat("Pipe", srgb("#2B5BD7"), 0.6, 0.25, coat=1))
def p_exhaust():
    tube([(-1.1, 0, 0), (-0.4, 0, 0)], 0.09, STEEL())
    box((0.7, 0.4, 0.3), STEEL(), (0, 0, 0), bevel=0.14)
    tube([(0.35, 0.08, 0), (0.85, 0.12, 0)], 0.07, STEEL()); tube([(0.35, -0.08, 0), (0.85, -0.12, 0)], 0.07, STEEL())
    for yy in (0.12, -0.12):
        cyl(0.1, 0.22, mat("Ti", (0.35, 0.3, 0.55), 1, 0.2), (0.95, yy, 0), (0, math.pi / 2, 0))
        cyl(0.08, 0.23, DARK(), (0.96, yy, 0), (0, math.pi / 2, 0))
def p_internals():
    cyl(0.26, 0.34, ALU(), (0, 0, 0.5))
    for z in (0.58, 0.52, 0.46): torus(0.26, 0.012, DARK(), (0, 0, z))
    cyl(0.04, 0.4, STEEL(), (0, 0, 0.38), (0, math.pi / 2, 0))
    box((0.1, 0.06, 0.85), STEEL(), (0, 0, 0.0), bevel=0.03)
    torus(0.15, 0.05, STEEL(), (0, 0, -0.42), (math.pi / 2, 0, 0))
def p_ecu():
    box((1.0, 0.7, 0.18), ALU(), (0, 0, 0), bevel=0.05)
    for i in range(9): box((0.03, 0.62, 0.06), ALU(), (-0.4 + i * 0.1, 0, 0.11), bevel=0.01)
    box((0.3, 0.22, 0.14), DARK(), (0.56, 0, 0), bevel=0.02)
    tube([(0.7, 0, 0), (0.95, 0.1, 0.05), (1.1, 0.35, 0.1)], 0.04, DARK())
    box((0.2, 0.1, 0.02), mat("Led", (0.1, 0.9, 0.5), emit=(0.1, 1, 0.5)), (-0.3, -0.25, 0.1), bevel=0)
def p_transmission():
    cyl(0.42, 0.25, ALU(), (-0.5, 0, 0), (0, math.pi / 2, 0))
    cyl(0.33, 0.9, ALU(), (0.05, 0, 0), (0, math.pi / 2, 0), r2=0.2)
    cyl(0.06, 0.5, STEEL(), (0.7, 0, 0), (0, math.pi / 2, 0))
    for i in range(4): torus(0.3 - i * 0.03, 0.02, ALU(), (-0.25 + i * 0.2, 0, 0), (0, math.pi / 2, 0))
    box((0.04, 0.04, 0.5), CHROME(), (0, 0, 0.5)); sphere(0.08, DARK(), (0, 0, 0.78))
def p_suspension():
    cyl(0.1, 1.2, mat("Body", srgb("#D92B2B"), 0.4, 0.25), (0, 0, 0))
    for i in range(10):
        torus(0.22, 0.03, mat("Spring", srgb("#F2C14E"), 0.3, 0.3), (0, 0, -0.25 + i * 0.075))
    cyl(0.25, 0.05, ALU(), (0, 0, -0.32)); cyl(0.25, 0.05, ALU(), (0, 0, 0.5))
    cyl(0.06, 0.4, CHROME(), (0, 0, 0.75)); torus(0.08, 0.03, STEEL(), (0, 0, -0.68), (math.pi / 2, 0, 0))
def tire(rad=0.62, width=0.34, rimcol=None, spokes=0, tread=True):
    bpy.ops.mesh.primitive_torus_add(major_radius=rad - 0.08, minor_radius=0.1, major_segments=80, minor_segments=24)
    t = bpy.context.active_object; t.scale = (1, 1, width / 0.2); t.data.materials.append(RUBBER()); bpy.ops.object.shade_smooth()
    t.rotation_euler = (math.pi / 2, 0, 0)
    if tread:
        for i in range(36):
            a = i / 36 * math.tau
            box((0.03, width * 0.9, 0.03), RUBBER(), (math.cos(a) * (rad + 0.02), 0, math.sin(a) * (rad + 0.02)), (0, -a, 0), bevel=0.005)
    return t
def p_tires():
    tire()
    cyl(0.44, 0.3, mat("Rim", (0.7, 0.71, 0.73), 1, 0.25), (0, 0.02, 0), (math.pi / 2, 0, 0))
    for i in range(5):
        a = i / 5 * math.tau; box((0.3, 0.06, 0.1), mat("Rim", (0.7, 0.71, 0.73), 1, 0.25), (math.cos(a) * 0.25, -0.15, math.sin(a) * 0.25), (0, -a, 0), bevel=0.02)
    box((0.22, 0.02, 0.05), mat("Wall", (0.9, 0.9, 0.9), 0, 0.6), (0, -0.19, 0.56), bevel=0.005)
def p_brakes():
    cyl(0.55, 0.06, mat("Rotor", (0.55, 0.55, 0.57), 1, 0.35), (0, 0, 0), (math.pi / 2, 0, 0))
    for i in range(24):
        a = i / 24 * math.tau
        box((0.12, 0.065, 0.012), DARK(), (math.cos(a) * 0.4, -0.001, math.sin(a) * 0.4), (0, -a + 0.4, 0), bevel=0)
    cyl(0.2, 0.09, DARK(), (0, 0, 0), (math.pi / 2, 0, 0))
    caliper(RED())
def caliper(m, alone=False):
    bpy.ops.mesh.primitive_torus_add(major_radius=0.5, minor_radius=0.1, major_segments=64, minor_segments=16)
    c = bpy.context.active_object
    bm = bmesh.new(); bm.from_mesh(c.data)
    for v in list(bm.verts):
        a = math.atan2(v.co.y, v.co.x)
        if not (0.35 < a < 1.75): bm.verts.remove(v)
    bm.to_mesh(c.data); bm.free()
    c.scale = (1, 1, 1.9); c.rotation_euler = (math.pi / 2, 0, 0); c.data.materials.append(m)
    bpy.ops.object.shade_smooth()
    mod = c.modifiers.new("S", 'SOLIDIFY'); mod.thickness = 0.02
    box((0.18, 0.012, 0.05), mat("Logo", (0.95, 0.95, 0.95), 0, 0.4), (0.3, -0.2, 0.36), (0, -1.0, 0), bevel=0)
def p_caliper(): caliper(mat("White", (0.85, 0.85, 0.85), 0, 0.3, coat=1), True)
def p_lightweight():
    box((1.4, 1.0, 0.06), CARBON(), (0, 0, 0), (0, 0.1, 0), bevel=0.08)
    box((0.5, 0.3, 0.05), CARBON(), (0.1, 0, 0.06), (0, 0.1, 0), bevel=0.06)
    for yy in (-0.3, 0.3):
        for i in range(4): box((0.04, 0.16, 0.02), DARK(), (-0.35 + i * 0.08, yy, 0.05), (0, 0.1, 0), bevel=0)
def p_nitrous():
    cyl(0.22, 1.2, BLUE(), (0, 0, 0))
    sphere(0.22, BLUE(), (0, 0, 0.6), (1, 1, 0.7)); sphere(0.22, BLUE(), (0, 0, -0.6), (1, 1, 0.5))
    cyl(0.06, 0.18, CHROME(), (0, 0, 0.8)); box((0.18, 0.06, 0.06), CHROME(), (0.06, 0, 0.9), bevel=0.01)
    box((0.02, 0.3, 0.35), mat("Label", (0.95, 0.95, 0.97), 0, 0.4), (0.0, -0.215, 0.05), (0, 0, 0), bevel=0)
    tube([(0.15, 0, 0.9), (0.45, 0, 0.95), (0.6, 0.2, 0.7)], 0.025, DARK())
def p_engine():
    box((1.1, 0.7, 0.6), ALU(), (0, 0, 0), bevel=0.06)
    for yy in (-0.22, 0.22): box((1.0, 0.22, 0.14), mat("Cover", srgb("#C41E1A"), 0.3, 0.3), (0, yy, 0.37), bevel=0.05)
    cyl(0.18, 0.08, DARK(), (0.6, 0, -0.1), (0, math.pi / 2, 0)); cyl(0.12, 0.08, STEEL(), (0.62, 0.2, 0.15), (0, math.pi / 2, 0))
def p_paint():
    cyl(0.25, 0.9, mat("Can", srgb("#D9302C"), 0.4, 0.3, coat=1), (0, 0, 0))
    sphere(0.25, mat("Can", srgb("#D9302C"), 0.4, 0.3, coat=1), (0, 0, 0.45), (1, 1, 0.45))
    cyl(0.07, 0.12, CHROME(), (0, 0, 0.62)); box((0.1, 0.06, 0.08), DARK(), (0, 0, 0.72))
    cyl(0.26, 0.2, mat("Label", (0.95, 0.95, 0.97), 0, 0.4), (0, 0, -0.05))
def p_underglow():
    box((1.6, 0.06, 0.04), DARK(), (0, 0, 0), bevel=0.01)
    box((1.55, 0.03, 0.02), mat("Neon", (0.2, 0.6, 1), emit=(0.2, 0.6, 1)), (0, -0.035, 0), bevel=0)
    box((1.6, 0.06, 0.04), DARK(), (0, 0.4, 0), bevel=0.01)
    box((1.55, 0.03, 0.02), mat("Neon", (0.2, 0.6, 1), emit=(0.2, 0.6, 1)), (0, 0.365, 0), bevel=0)
def p_tint():
    box((1.2, 0.03, 0.7), mat("Glass", (0.02, 0.02, 0.03), 0, 0.03), (0, 0, 0), (0, 0, 0), bevel=0.15)
    box((1.28, 0.02, 0.78), DARK(), (0, 0.02, 0), bevel=0.17)
def p_stage():
    p_engine()
    cyl(0.12, 0.3, CHROME(), (-0.35, -0.5, 0.3), (math.pi / 2, 0, 0))

def wheel(style, col):
    m = mat("Wheel" + style, srgb(col), 1, 0.25 if style != "vossen" else 0.12)
    tire(0.62, 0.34, tread=False)
    torus(0.47, 0.03, m, (0, -0.1, 0), (math.pi / 2, 0, 0))
    cyl(0.47, 0.06, mat("Barrel", (0.06, 0.06, 0.07), 0.5, 0.5), (0, 0.12, 0), (math.pi / 2, 0, 0))
    cyl(0.1, 0.06, mat("Barrel", (0.06, 0.06, 0.07), 0.5, 0.5), (0, 0.04, 0), (math.pi / 2, 0, 0))
    cyl(0.12, 0.12, m, (0, -0.1, 0), (math.pi / 2, 0, 0))
    cyl(0.05, 0.14, DARK(), (0, -0.12, 0), (math.pi / 2, 0, 0))
    def spoke(a, w=0.07, inner=0.1, outer=0.46, y=-0.12, tilt=0):
        L = outer - inner
        o = box((L, 0.09, w), m, (math.cos(a) * (inner + L / 2), y + 0.02, math.sin(a) * (inner + L / 2)), (0, -a, 0), bevel=0.025)
        if tilt: o.rotation_euler = Euler((0, -a, 0)); o.rotation_euler.rotate(Euler((0, 0, 0))); o.rotation_mode = 'XYZ'; o.rotation_euler.y += tilt
    if style == "bbs":       # mesh: 10 crossing pairs
        for i in range(10):
            a = i / 10 * math.tau
            spoke(a, 0.045, tilt=0.25); spoke(a, 0.045, tilt=-0.25)
        torus(0.27, 0.02, m, (0, -0.12, 0), (math.pi / 2, 0, 0))
    elif style == "te37":
        for i in range(6): spoke(i / 6 * math.tau, 0.13)
    elif style == "hre":
        for i in range(5): spoke(i / 5 * math.tau, 0.06, tilt=0.05); spoke(i / 5 * math.tau + 0.12, 0.06, tilt=-0.05)
    elif style == "vossen":
        for i in range(10): spoke(i / 10 * math.tau, 0.05, tilt=0.35)
    elif style == "work":
        for i in range(5): spoke(i / 5 * math.tau, 0.11)
        torus(0.5, 0.035, CHROME(), (0, -0.14, 0), (math.pi / 2, 0, 0))
        for i in range(30):
            a = i / 30 * math.tau; sphere(0.012, CHROME(), (math.cos(a) * 0.43, -0.15, math.sin(a) * 0.43))
    elif style == "enkei":
        for i in range(6): spoke(i / 6 * math.tau - 0.08, 0.045); spoke(i / 6 * math.tau + 0.08, 0.045)
    elif style == "forgeline":
        for i in range(5): spoke(i / 5 * math.tau - 0.1, 0.06, tilt=0.1); spoke(i / 5 * math.tau + 0.1, 0.06, tilt=-0.1)
    elif style == "rays":
        for i in range(6): spoke(i / 6 * math.tau, 0.1); spoke(i / 6 * math.tau + math.pi / 6, 0.04)
    else:   # factory: 5 plain
        for i in range(5): spoke(i / 5 * math.tau, 0.1)

WHEELS = {"w_factory": ("factory", "#B5B9BF"), "w_bbs": ("bbs", "#C9A13B"), "w_te37": ("te37", "#8C6A3C"), "w_hre": ("hre", "#C8CBD0"),
          "w_vossen": ("vossen", "#3A3B42"), "w_work": ("work", "#EDEDED"), "w_enkei": ("enkei", "#B5B9BF"), "w_forgeline": ("forgeline", "#4A4C52"), "w_rays": ("rays", "#2B5BD7")}

# ---------- Body kit pieces (shown on a generic car-panel stub) ----------
def k_front(level):
    box((0.5, 1.6, 0.35), PAINT(), (0, 0, 0.3), bevel=0.12)
    if level >= 1: box((0.62, 1.7, 0.03), CARBON(), (0.08, 0, 0.1), bevel=0.02)
    if level >= 2:
        for s in (-1, 1): box((0.25, 0.04, 0.12), CARBON(), (0.2, s * 0.74, 0.3), (0, 0, s * 0.4), bevel=0.01)
        box((0.02, 0.9, 0.12), DARK(), (0.26, 0, 0.3), bevel=0.01)
def k_skirts(level):
    box((2.4, 0.3, 0.25), PAINT(), (0, 0, 0.35), bevel=0.08)
    if level >= 1: box((2.2, 0.06, 0.1), CARBON(), (0, -0.17, 0.18), bevel=0.02)
    if level >= 2: box((2.2, 0.03, 0.02), RED(), (0, -0.2, 0.24), bevel=0)
def k_fenders(level):
    cyl(0.5, 0.5, PAINT(), (0, 0, 0.5), (math.pi / 2, 0, 0), r2=0.5)
    if level >= 1: torus(0.52, 0.06 if level == 1 else 0.11, CARBON() if level == 1 else PAINT(), (0, -0.25, 0.5), (math.pi / 2, 0, 0))
def k_hood(level):
    box((1.4, 1.1, 0.08), PAINT(), (0, 0, 0), (0, 0.08, 0), bevel=0.1)
    if level == 1: box((0.5, 0.35, 0.12), PAINT(), (0, 0, 0.09), (0, 0.08, 0), bevel=0.08); box((0.02, 0.3, 0.07), DARK(), (0.26, 0, 0.1), bevel=0)
    if level == 2:
        for yy in (-0.3, 0.3):
            for i in range(5): box((0.04, 0.25, 0.03), DARK(), (-0.1 + i * 0.08, yy, 0.05), (0, 0.08, 0), bevel=0)
def k_spoiler(level):
    box((0.6, 1.4, 0.1), PAINT(), (0, 0, 0.0), bevel=0.05)
    if level == 1: box((0.18, 1.3, 0.04), CARBON(), (-0.25, 0, 0.08), (0, 0.4, 0), bevel=0.02)
    if level >= 2:
        h = {2: 0.35, 3: 0.45, 4: 0.6}[level]; w = {2: 1.5, 3: 1.6, 4: 1.8}[level]
        for s in (-1, 1):
            if level == 3: box((0.12, 0.03, h), CARBON(), (-0.1, s * 0.4, h / 2 + 0.05), (0, -0.4, 0), bevel=0.01)
            else: box((0.1, 0.03, h), CARBON(), (-0.1, s * 0.45, h / 2 + 0.05), bevel=0.01)
        box((0.35 if level < 4 else 0.5, w, 0.03), CARBON(), (-0.18, 0, h + 0.07), (0, 0.12, 0), bevel=0.01)
        for s in (-1, 1): box((0.4 if level < 4 else 0.55, 0.02, 0.18), CARBON(), (-0.18, s * w / 2, h + 0.04), bevel=0.005)
def k_exhaust(level):
    box((0.4, 1.6, 0.4), PAINT(), (0, 0, 0.3), bevel=0.1)
    ys = {0: [0.5], 1: [0.4, 0.55], 2: [-0.5, -0.36, 0.36, 0.5], 3: [-0.07, 0.07], 4: [0.82]}[level]
    for yy in ys:
        if level == 4: cyl(0.06, 0.5, CHROME(), (0.05, yy, 0.1), (0, math.pi / 2, 0))
        else:
            cyl(0.06 if level < 3 else 0.08, 0.2, CHROME(), (-0.25, yy, 0.12 if level != 3 else 0.2), (0, math.pi / 2, 0))
            cyl(0.045 if level < 3 else 0.065, 0.21, DARK(), (-0.26, yy, 0.12 if level != 3 else 0.2), (0, math.pi / 2, 0))
def k_rear(level):
    box((0.4, 1.6, 0.4), PAINT(), (0, 0, 0.35), bevel=0.1)
    if level >= 1:
        box((0.5, 1.4, 0.03), CARBON(), (-0.25, 0, 0.12), (0, -0.15, 0), bevel=0.01)
        for i in range(5 if level == 1 else 7): box((0.4, 0.02, 0.12), CARBON(), (-0.3, -0.55 + i * (1.1 / (4 if level == 1 else 6)), 0.08), (0, -0.15, 0), bevel=0)
    if level >= 2: box((0.12, 0.04, 0.04), RED(), (-0.25, 0.6, 0.25), bevel=0.01)
def k_lights(level):
    box((0.3, 1.6, 0.35), PAINT(), (0, 0, 0.3), bevel=0.1)
    for s in (-1, 1):
        box((0.05, 0.4, 0.14), mat("Lamp", (0.9, 0.92, 0.95), 0.2, 0.05), (0.16, s * 0.55, 0.38), bevel=0.03)
        if level in (1, 3):
            for k in (-0.1, 0.1): torus(0.05, 0.01, mat("Halo", (0.7, 0.85, 1), emit=(0.7, 0.85, 1)), (0.19, s * 0.55 + k, 0.38), (0, math.pi / 2, 0))
    if level >= 2: box((0.04, 1.2, 0.04), mat("Bar", (0.9, 0.95, 1), emit=(0.9, 0.95, 1)), (0.16, 0, 0.18), bevel=0.01)
def k_stripes(level):
    box((2.0, 1.0, 0.1), PAINT(), (0, 0, 0), bevel=0.05)
    if level in (1, 3):
        for yy in (-0.12, 0.12): box((2.0, 0.14, 0.005), BLUE(), (0, yy, 0.055), bevel=0)
    if level in (2, 3): box((2.0, 0.005, 0.06), mat("Stripe", (0.05, 0.05, 0.06), 0, 0.4), (0, -0.505, 0.0), bevel=0)
def k_roof(level):
    box((1.2, 1.0, 0.08), PAINT(), (0, 0, 0), bevel=0.1)
    if level == 1: box((0.45, 0.3, 0.14), CARBON(), (0.1, 0, 0.1), bevel=0.06); box((0.02, 0.25, 0.08), DARK(), (0.33, 0, 0.11), bevel=0)
    if level == 2: box((0.25, 1.0, 0.03), CARBON(), (-0.6, 0, 0.05), (0, 0.3, 0), bevel=0.01)

# ---------- Customize screen pictures (paint finishes, liveries, stance, cabin) ----------
def text(s, size, m, loc, rot=(math.pi / 2, 0, 0)):
    cu = bpy.data.curves.new("T", 'FONT'); cu.body = s; cu.size = size; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.extrude = 0.012; cu.offset = 0.008
    o = bpy.data.objects.new("T", cu); bpy.context.scene.collection.objects.link(o); o.location = loc; o.rotation_euler = rot; cu.materials.append(m); return o
def p_finish():
    sphere(0.42, mat("Gloss", srgb("#C41E1A"), 0.2, 0.12, coat=1), (-0.45, 0, 0.1)); sphere(0.42, mat("Matte", srgb("#2B5BD7"), 0, 0.85), (0.45, 0.1, 0.1)); sphere(0.36, CHROME(), (0, -0.45, -0.3))
def p_livery():
    box((1.5, 0.06, 0.9), PAINT(), (0, 0, 0), bevel=0.02)
    for i, c in enumerate(("#F2F2F2", "#F06A1A", "#F2F2F2")): box((1.5, 0.02, 0.09), mat("S%d" % i, srgb(c), 0, 0.3), (0, -0.035, -0.3 + i * 0.11), bevel=0)
    cyl(0.3, 0.02, mat("W", (0.95, 0.95, 0.95), 0, 0.3), (0.2, -0.04, 0.12), (math.pi / 2, 0, 0)); text("23", 0.36, DARK(), (0.2, -0.06, 0.12))
def p_number():
    cyl(0.6, 0.06, mat("W", (0.95, 0.95, 0.95), 0, 0.3), (0, 0, 0), (math.pi / 2, 0, 0)); torus(0.6, 0.04, DARK(), rot=(math.pi / 2, 0, 0)); text("23", 0.75, DARK(), (0, -0.05, 0))
def lamp_unit(c, e):
    box((1.3, 0.3, 0.6), DARK(), (0, 0, 0), bevel=0.12); box((1.16, 0.1, 0.46), mat("Lens", c, 0.1, 0.08), (0, -0.13, 0), bevel=0.05)
    for x in (-0.3, 0.3): torus(0.17, 0.03, mat("L", e, emit=e), (x, -0.19, 0), (math.pi / 2, 0, 0)); sphere(0.11, CHROME(), (x, -0.15, 0))
def p_headlight(): lamp_unit((0.6, 0.65, 0.7), (0.75, 0.9, 1))
def p_taillight(): lamp_unit((0.12, 0.005, 0.005), (1, 0.03, 0.02))
def p_spacer():
    cyl(0.6, 0.16, ALU(), (0, 0, 0), (math.pi / 2, 0, 0)); cyl(0.2, 0.18, DARK(), (0, 0, 0), (math.pi / 2, 0, 0))
    for i in range(5):
        a = i / 5 * math.tau; cyl(0.05, 0.5, CHROME(), (math.cos(a) * 0.4, -0.15, math.sin(a) * 0.4), (math.pi / 2, 0, 0))
def p_camber():
    for s in (-1, 1):
        o = tire(0.5, 0.3, tread=False); o.rotation_euler = (math.pi / 2, 0, math.pi / 2); o.location = (s * 0.62, 0, 0)
        o.rotation_mode = 'XYZ'; o.rotation_euler = (0, math.pi / 2 - s * 0.32, 0)
    cyl(0.05, 1.1, STEEL(), (0, 0, 0), (0, math.pi / 2, 0)); cyl(0.12, 0.2, RED(), (0, 0, 0), (0, math.pi / 2, 0))
def p_seat():
    r = mat("Leather", srgb("#B3221E"), 0, 0.5)
    box((0.75, 0.8, 0.22), r, (0, -0.1, -0.45), bevel=0.09); box((0.7, 0.22, 1.05), r, (0, 0.32, 0.1), (-0.2, 0, 0), bevel=0.1); box((0.4, 0.18, 0.26), r, (0, 0.46, 0.75), (-0.2, 0, 0), bevel=0.08)
    for s in (-1, 1): box((0.14, 0.75, 0.3), DARK(), (s * 0.38, -0.1, -0.38), bevel=0.06); box((0.14, 0.3, 0.85), DARK(), (s * 0.36, 0.25, 0.1), (-0.2, 0, 0), bevel=0.06)
def p_plate():
    box((1.5, 0.05, 0.76), mat("Pl", (0.93, 0.93, 0.95), 0, 0.35), bevel=0.03); text("FAST 1", 0.4, mat("Ink", srgb("#1B3A8F"), 0, 0.4), (0, -0.04, -0.04)); box((1.4, 0.02, 0.1), mat("R", srgb("#C41E1A"), 0, 0.4), (0, -0.03, 0.27), bevel=0)
def p_smoke():
    o = tire(0.45, 0.3); o.location = (-0.45, 0, -0.1)
    for i, (x, z, r) in enumerate(((0.1, -0.25, 0.28), (0.45, -0.1, 0.36), (0.85, 0.1, 0.44), (0.5, 0.35, 0.3), (1.15, -0.2, 0.3))): sphere(r, mat("Sm", srgb("#D66BE0"), 0, 1), (x, 0, z))
def p_horn():
    for i in range(3):
        L = 1.1 - i * 0.22; z = 0.35 - i * 0.35
        bpy.ops.mesh.primitive_cone_add(vertices=48, radius1=0.17, radius2=0.04, depth=L); put(bpy.context.active_object, CHROME(), (0.5 - L / 2, 0, z), (0, -math.pi / 2, 0)); sphere(0.09, RED(), (0.5 - L - 0.05 + 0.02, 0, z))

# ---------- The real wheel designs (rims.py saves them to RIMS_BLEND) ----------
RIM_ART = {"w_bbs": ("bbs", "#C9A13B"), "w_te37": ("te37", "#8C6A3C"), "w_hre": ("ten", "#C8CBD0"), "w_vossen": ("five", "#26272C"), "w_work": ("meister", "#EDEDED"),
           "w_enkei": ("rpf1", "#B5B9BF"), "w_forgeline": ("split5", "#4A4C52"), "w_rays": ("star", "#2B5BD7"), "w_ce28": ("ce28", "#8C6A3C"), "w_torq": ("torq", "#C8CBD0"),
           "w_turbine": ("turbine", "#B5B9BF"), "w_wire": ("wire", "#E4E6EA"), "w_centerlock": ("centerlock", "#C9A13B"), "w_phonedial": ("phonedial", "#C8CBD0"), "w_blade": ("blade", "#26272C")}
def rim_art(design, col):
    tire(0.66, 0.3, tread=False)
    with bpy.data.libraries.load(os.environ["RIMS_BLEND"]) as (a, b): b.objects = ["Rim_" + design]
    o = b.objects[0]; bpy.context.scene.collection.objects.link(o); o.parent = None; o.location = (0, -0.17, 0); o.scale = (0.5, 1, 0.5)
    m = mat("Rim" + design, srgb(col), 0.6, 0.25, coat=0.6)
    for i, s in enumerate(o.data.materials):
        n = s.name.split("#")[0].split(".")[0]; o.data.materials[i] = m if n == "Rim" else CHROME() if n == "Chrome" else DARK()
    cyl(0.4, 0.02, STEEL(), (0, -0.1, 0), (math.pi / 2, 0, 0)); box((0.14, 0.03, 0.26), RED(), (0.3, -0.115, 0), bevel=0.02)

KIT = [("k_front", k_front, 3), ("k_skirts", k_skirts, 3), ("k_fenders", k_fenders, 3), ("k_hood", k_hood, 3), ("k_spoiler", k_spoiler, 5),
       ("k_exhaust", k_exhaust, 5), ("k_rear", k_rear, 3), ("k_lights", k_lights, 4), ("k_stripes", k_stripes, 4), ("k_roof", k_roof, 3)]

JOBS = {"turbo": p_turbo, "twin": p_twin, "supercharger": p_supercharger, "cam": p_cam, "intake": p_intake, "exhaust": p_exhaust,
        "internals": p_internals, "ecu": p_ecu, "transmission": p_transmission, "suspension": p_suspension, "tires": p_tires,
        "brakes": p_brakes, "caliper": p_caliper, "lightweight": p_lightweight, "nitrous": p_nitrous, "engine": p_engine,
        "paint": p_paint, "underglow": p_underglow, "tint": p_tint}
JOBS.update({n: globals()["p_" + n] for n in ("finish", "livery", "number", "headlight", "taillight", "spacer", "camber", "seat", "plate", "smoke", "horn")})
for k, (st, col) in WHEELS.items(): JOBS[k] = (lambda st=st, col=col: wheel(st, col))
if "RIMS_BLEND" in os.environ:
    for k, (st, col) in RIM_ART.items(): JOBS[k] = (lambda st=st, col=col: rim_art(st, col))
for name, fn, n in KIT:
    for lv in range(n): JOBS[f"{name}{lv}"] = (lambda fn=fn, lv=lv: fn(lv))

os.makedirs(OUT, exist_ok=True)
for name, fn in JOBS.items():
    if ONLY and name not in ONLY: continue
    MATS.clear()
    sc = reset()
    fn()
    yaw = 20 if name.startswith("w_") or name in ("tires", "brakes", "caliper") else 35
    pitch = 8 if name.startswith("w_") or name in ("tires", "brakes", "caliper") else 24
    if name.startswith("k_exhaust") or name.startswith("k_rear"):
        yaw, pitch = -40, 12
    frame(sc, yaw, pitch)
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("OK", name, flush=True)
