"""Military vehicles for the Army career, built from Python (front faces +X, Z up, meters, ground z=0).

    python vehicles.py OUT NAME          # NAME: bl-tank, bl-talontank, bl-ram, bl-technical
    -> OUT/NAME.blend and OUT/NAME.fbx (Unity: faces +Z, Y up)

Original designs (no real vehicle copied). Materials use the names BlenderCar.cs knows:
Matte (camo paint, recolored in game), Accent (markings), Trim, Tire, Rim, Disc (bare steel),
Glass, HeadLens, TailLens. Game pieces: Body, Turret (pivot = turret ring), Gun (pivot = trunnion),
Wheel_* (pivot = hub), Glass, HeadLamps, BrakeLights.
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
import carlib as C
from carlib import box, cyl, hull, slab, mat, hex3

GROUPS = {}          # game piece name -> list of objects
PIVOTS = {}

def put(group, o):
    GROUPS.setdefault(group, []).append(o)
    return o

def B(group, name, size, loc, m, rot=(0, 0, 0), bevel=0.0):
    return put(group, box(name, size, loc, m, rot, bevel))

def Cy(group, name, r, depth, loc, m, axis='Y', verts=20, r2=None, rot=None):
    o = cyl(name, r, depth, loc, m, axis, verts, r2)
    if rot: o.rotation_euler = rot
    return put(group, o)

def H(group, name, pts, m):
    return put(group, hull(name, pts, m))

def sym(pts):
    """Points given for +Y side; adds the mirror."""
    return pts + [(x, -y, z) for x, y, z in pts]

def materials(paint, accent="#1A1B20"):
    C.reset()
    mat("Matte", hex3(paint), metal=0.05, rough=0.82)
    mat("Accent", hex3(accent), rough=0.6)
    mat("Trim", (0.018, 0.018, 0.020), rough=0.6)
    mat("Tire", (0.014, 0.014, 0.015), rough=0.85)
    mat("Rim", hex3(paint), metal=0.1, rough=0.7)
    mat("Disc", (0.28, 0.28, 0.27), metal=0.9, rough=0.55)
    mat("Glass", (0.03, 0.05, 0.06), rough=0.05, alpha=0.8)
    mat("HeadLens", (0.85, 0.9, 1.0), rough=0.05, emit=(0.85, 0.92, 1.0), emit_strength=2.0)
    mat("TailLens", (0.5, 0.0, 0.0), rough=0.1, emit=(1.0, 0.0, 0.0), emit_strength=1.2)
    mat("Wood", hex3("#6E5236"), rough=0.8)
    mat("Canvas", hex3("#6B6A4A"), rough=0.95)

# ------------------------------------------------------------ shared parts

def track_side(side, x0, x1, wheels, wr, zc, width, y, sprocket_rear=True, return_rollers=3, skirt=True):
    """One track run: belt loop, grousers, road wheels, sprocket, idler, return rollers."""
    s = 1 if side > 0 else -1
    yc = s * y
    top = zc + wr + 0.32
    # The belt: a stadium hull made of two end discs and the flat runs.
    pts = []
    for cx, r in ((x0 + 0.35, 0.42), (x1 - 0.35, 0.42)):
        for i in range(16):
            a = i / 16 * math.tau
            for dy in (-width / 2, width / 2):
                pts.append((cx + math.cos(a) * r, yc + dy, 0.62 + math.sin(a) * r))
    for x in (x0 + 0.8, x1 - 0.8):
        for dy in (-width / 2, width / 2):
            pts.append((x, yc + dy, 0.0)); pts.append((x, yc + dy, top))
    H("Body", "Track", pts, "Tire")
    # Grousers: steel shoe edges along the bottom and over the top.
    n = int((x1 - x0) / 0.22)
    for i in range(n):
        x = x0 + 0.7 + i * ((x1 - x0 - 1.4) / max(1, n - 1))
        B("Body", "Shoe", (0.07, width + 0.04, 0.05), (x, yc, 0.02), "Disc")
        if not skirt: B("Body", "Shoe", (0.07, width + 0.04, 0.05), (x, yc, top + 0.01), "Disc")
    # Road wheels with hubs, sprocket with teeth, front idler.
    for i in range(wheels):
        x = x0 + 0.85 + i * ((x1 - x0 - 1.7) / max(1, wheels - 1))
        for dy in (-0.16, 0.16):
            Cy("Body", "Road wheel", wr, 0.2, (x, yc + dy, zc), "Rim", verts=22)
        Cy("Body", "Hub", wr * 0.36, width + 0.05, (x, yc, zc), "Disc", verts=12)
        Cy("Body", "Tyre band", wr * 1.02, 0.06, (x, yc + s * 0.27, zc), "Tire", verts=22)
    sx = x0 + 0.38 if sprocket_rear else x1 - 0.38
    ix = x1 - 0.38 if sprocket_rear else x0 + 0.38
    Cy("Body", "Sprocket", 0.4, 0.3, (sx, yc, 0.66), "Disc", verts=14)
    for k in range(12):
        a = k / 12 * math.tau
        B("Body", "Tooth", (0.1, 0.32, 0.1), (sx + math.cos(a) * 0.43, yc, 0.66 + math.sin(a) * 0.43), "Disc", rot=(0, -a, 0))
    Cy("Body", "Idler", 0.36, 0.34, (ix, yc, 0.62), "Rim", verts=20)
    if not skirt:
        for i in range(return_rollers):
            x = x0 + 1.6 + i * ((x1 - x0 - 3.2) / max(1, return_rollers - 1))
            Cy("Body", "Return roller", 0.12, 0.3, (x, yc, top - 0.14), "Disc", verts=12)

def headlamp(group, x, y, z, guard=True):
    Cy("HeadLamps", "Head lamp", 0.11, 0.08, (x, y, z), "HeadLens", axis='X', verts=16)
    Cy(group, "Lamp can", 0.13, 0.16, (x - 0.08, y, z), "Trim", axis='X', verts=16)
    if guard:
        for dz in (-0.12, 0.0, 0.12):
            B(group, "Lamp guard", (0.04, 0.3, 0.025), (x + 0.1, y, z + dz), "Disc")

def jerrycan(group, x, y, z, rot=0):
    B(group, "Jerry can", (0.17, 0.35, 0.46), (x, y, z + 0.23), "Accent", rot=(0, 0, rot), bevel=0.02)

def mg(group, x, y, z, yaw=0, length=1.6):
    """A roof machine gun: receiver, barrel with jacket, ammo can, spade grips."""
    ca, sa = math.cos(yaw), math.sin(yaw)
    def at(dx, dy=0, dz=0): return (x + dx * ca - dy * sa, y + dx * sa + dy * ca, z + dz)
    B(group, "MG body", (0.62, 0.14, 0.16), at(0), "Trim", rot=(0, 0, yaw))
    Cy(group, "MG jacket", 0.035, length * 0.55, at(0.31 + length * 0.27), "Trim", axis='X', verts=10, rot=(0, math.pi / 2, yaw))
    Cy(group, "MG barrel", 0.022, length, at(0.31 + length / 2), "Trim", axis='X', verts=8, rot=(0, math.pi / 2, yaw))
    B(group, "Ammo can", (0.28, 0.14, 0.2), at(0, -0.16, -0.04), "Accent", rot=(0, 0, yaw))
    B(group, "Grips", (0.08, 0.2, 0.05), at(-0.36, 0, 0.02), "Trim", rot=(0, 0, yaw))

# ------------------------------------------------------------ M9 Bulwark (our main battle tank)

def tank():
    materials("#B49A6C", "#4E5B3A")
    L, W = 7.6, 3.5
    # Lower hull between the tracks, upper hull over them, sloped glacis.
    H("Body", "Lower hull", sym([(3.5, 1.05, 0.45), (3.75, 1.05, 1.0), (-3.6, 1.05, 0.5), (-3.75, 1.05, 1.15)]), "Matte")
    H("Body", "Upper hull", sym([(3.9, 1.72, 1.08), (2.1, 1.72, 1.6), (-3.8, 1.72, 1.6), (-3.85, 1.72, 1.1), (3.6, 1.0, 1.02)]), "Matte")
    H("Body", "Glacis", sym([(3.95, 1.55, 1.04), (2.0, 1.55, 1.62), (3.7, 1.55, 0.78)]), "Matte")
    for side in (1, -1):
        track_side(side, -3.75, 3.65, 7, 0.36, 0.42, 0.64, 1.38)
        # Side skirts with armor block seams and bolts.
        s = side
        H("Body", "Skirt", [(3.65, s * 1.74, 0.62), (3.65, s * 1.8, 1.5), (-3.7, s * 1.74, 0.66), (-3.7, s * 1.8, 1.5), (3.6, s * 1.7, 0.62), (-3.65, s * 1.7, 0.66), (3.6, s * 1.7, 1.5), (-3.65, s * 1.7, 1.5)], "Matte")
        for i in range(8):
            x = 3.3 - i * 0.9
            B("Body", "Skirt seam", (0.03, 0.02, 0.84), (x, s * 1.815, 1.08), "Trim")
            for dz in (0.75, 1.42):
                Cy("Body", "Bolt", 0.025, 0.03, (x + 0.35, s * 1.82, dz), "Disc", verts=6)
        # Fender tool racks and stowage.
        B("Body", "Tool box", (1.1, 0.34, 0.32), (-1.4, s * 1.5, 1.76), "Matte", bevel=0.02)
        B("Body", "Tow cable", (2.4, 0.06, 0.06), (0.8, s * 1.62, 1.66), "Trim")
        jerrycan("Body", -3.5, s * 1.45, 1.6, 0)
    # Driver hatch, periscopes and headlights.
    Cy("Body", "Driver hatch", 0.34, 0.06, (2.75, 0, 1.66), "Matte", axis='Z', verts=18)
    for dy in (-0.26, 0, 0.26):
        B("Glass", "Periscope", (0.08, 0.16, 0.07), (2.95, dy, 1.67), "Glass")
    for s in (1, -1):
        headlamp("Body", 3.8, s * 1.35, 1.3)
        B("Body", "Tow hook", (0.12, 0.08, 0.2), (3.82, s * 0.7, 0.75), "Disc")
    # Rear: engine deck grilles, exhaust, tail lights, tow pintle.
    for i in range(7):
        B("Body", "Grille slat", (0.06, 2.6, 0.03), (-1.7 - i * 0.28, 0, 1.62), "Trim")
    B("Body", "Exhaust", (0.08, 2.4, 0.55), (-3.88, 0, 1.25), "Trim")
    for s in (1, -1):
        B("BrakeLights", "Tail lamp", (0.04, 0.16, 0.1), (-3.9, s * 1.45, 1.42), "TailLens")
    B("Body", "Pintle", (0.2, 0.18, 0.18), (-3.92, 0, 0.8), "Disc")
    # ---- Turret (pivot at the ring centre)
    tx, tz = -0.35, 1.6
    PIVOTS["Turret"] = (tx, 0, tz)
    H("Turret", "Turret", sym([(tx + 2.15, 0.7, tz + 0.12), (tx + 2.0, 0.86, tz + 0.78), (tx + 1.2, 1.68, tz + 0.08), (tx + 1.0, 1.68, tz + 0.88),
                               (tx - 2.1, 1.65, tz + 0.08), (tx - 2.1, 1.6, tz + 0.88), (tx - 2.85, 1.45, tz + 0.2), (tx - 2.85, 1.4, tz + 0.82)]), "Matte")
    B("Turret", "Turret ring", (2.6, 2.6, 0.1), (tx, 0, tz + 0.04), "Trim")
    # Commander's cupola with vision blocks and a roof MG; loader's hatch.
    Cy("Turret", "Cupola", 0.42, 0.28, (tx - 0.6, 0.6, tz + 1.02), "Matte", axis='Z', verts=20)
    for k in range(6):
        a = k / 6 * math.tau
        B("Glass", "Vision block", (0.1, 0.16, 0.08), (tx - 0.6 + math.cos(a) * 0.42, 0.6 + math.sin(a) * 0.42, tz + 1.05), "Glass", rot=(0, 0, a))
    Cy("Turret", "Hatch", 0.36, 0.06, (tx - 0.6, 0.6, tz + 1.18), "Matte", axis='Z', verts=20)
    mg("Turret", tx - 0.3, 0.6, tz + 1.4, 0, 1.4)
    Cy("Turret", "Loader hatch", 0.34, 0.06, (tx - 0.5, -0.65, tz + 0.92), "Matte", axis='Z', verts=18)
    # Gunner's sight box, the wind sensor mast, antennas.
    B("Turret", "Sight box", (0.6, 0.42, 0.36), (tx + 0.9, 0.95, tz + 1.04), "Matte", bevel=0.02)
    B("Glass", "Sight glass", (0.03, 0.34, 0.22), (tx + 1.21, 0.95, tz + 1.05), "Glass")
    Cy("Turret", "Sensor mast", 0.02, 0.5, (tx - 2.2, 0.0, tz + 1.12), "Trim", axis='Z', verts=6)
    for s in (1, -1):
        Cy("Turret", "Antenna", 0.012, 2.4, (tx - 2.4, s * 1.0, tz + 2.0), "Trim", axis='Z', verts=6)
        # Smoke launcher banks.
        for k in range(4):
            Cy("Turret", "Smoke tube", 0.06, 0.32, (tx + 1.25, s * (1.15 + k * 0.13), tz + 0.75), "Matte", axis='X', verts=10, rot=(0, math.radians(70), s * 0.35))
    # Rear bustle basket with gear in it.
    for s in (1, -1):
        B("Turret", "Basket rail", (1.2, 0.04, 0.04), (tx - 3.4, s * 1.3, tz + 0.75), "Trim")
        B("Turret", "Basket post", (0.04, 0.04, 0.55), (tx - 4.0, s * 1.3, tz + 0.5), "Trim")
    B("Turret", "Basket rail", (0.04, 2.6, 0.04), (tx - 4.0, 0, tz + 0.75), "Trim")
    B("Turret", "Basket floor", (1.2, 2.6, 0.04), (tx - 3.4, 0, tz + 0.25), "Trim")
    B("Turret", "Bedroll", (0.5, 1.1, 0.4), (tx - 3.5, 0.6, tz + 0.48), "Canvas", bevel=0.12)
    B("Turret", "Crate", (0.6, 0.6, 0.38), (tx - 3.5, -0.7, tz + 0.46), "Wood", bevel=0.02)
    jerrycan("Turret", -3.6 + tx + 0.0, 0.05, tz + 0.27, 0)
    # ---- Gun (pivot at the trunnion; points +X)
    gx, gz = tx + 1.55, tz + 0.48
    PIVOTS["Gun"] = (gx, 0, gz)
    B("Gun", "Mantlet", (0.62, 0.92, 0.6), (gx + 0.3, 0, gz), "Matte", bevel=0.04)
    Cy("Gun", "Barrel", 0.1, 5.3, (gx + 3.1, 0, gz), "Matte", axis='X', verts=18, r2=0.085)
    Cy("Gun", "Thermal sleeve", 0.125, 1.5, (gx + 1.4, 0, gz), "Matte", axis='X', verts=18)
    Cy("Gun", "Evacuator", 0.15, 0.6, (gx + 3.2, 0, gz), "Matte", axis='X', verts=18)
    Cy("Gun", "Muzzle", 0.11, 0.2, (gx + 5.7, 0, gz), "Trim", axis='X', verts=18)
    B("Gun", "Coax", (0.4, 0.06, 0.06), (gx + 0.72, 0.3, gz - 0.12), "Trim")
    return "Ironwood M9 Bulwark"

# ------------------------------------------------------------ Red Talon's old tank

def talontank():
    materials("#7C7458", "#8C1F1A")
    H("Body", "Lower hull", sym([(3.0, 1.0, 0.45), (3.25, 1.0, 1.0), (-3.0, 1.0, 0.5), (-3.2, 1.0, 1.1)]), "Matte")
    H("Body", "Upper hull", sym([(3.4, 1.62, 1.0), (2.2, 1.62, 1.42), (-3.2, 1.62, 1.42), (-3.3, 1.62, 1.0)]), "Matte")
    for side in (1, -1):
        track_side(side, -3.2, 3.15, 5, 0.42, 0.48, 0.58, 1.33, skirt=False, return_rollers=0)
        s = side
        B("Body", "Fender", (6.4, 0.6, 0.04), (0.0, s * 1.36, 1.4), "Matte")
        for i in range(2):
            Cy("Body", "Fuel drum", 0.3, 0.9, (-2.6 + i * 0.7, s * 1.35, 1.75), "Accent", axis='Y', verts=16)
        B("Body", "Stowage box", (0.9, 0.5, 0.35), (0.9, s * 1.35, 1.6), "Matte", bevel=0.03)
    headlamp("Body", 3.35, 1.25, 1.22, guard=False)
    headlamp("Body", 3.35, -1.25, 1.22, guard=False)
    for i in range(5):
        B("Body", "Deck slat", (0.06, 2.2, 0.03), (-1.6 - i * 0.3, 0, 1.44), "Trim")
    B("BrakeLights", "Tail lamp", (0.04, 0.14, 0.1), (-3.33, 1.3, 1.25), "TailLens")
    # Round cast turret (a squashed dome).
    tx, tz = 0.4, 1.42
    PIVOTS["Turret"] = (tx, 0, tz)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=12, radius=1.0)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -0.05], context='VERTS')
    bmesh.ops.scale(bm, vec=Vector((1.45, 1.3, 0.78)), verts=bm.verts)
    o = C.mesh_obj("Dome", bm, ["Matte"]); o.location = (tx - 0.2, 0, tz); put("Turret", o)
    Cy("Turret", "Cupola", 0.34, 0.22, (tx - 0.4, 0.5, tz + 0.82), "Matte", axis='Z', verts=16)
    mg("Turret", tx - 0.2, -0.5, tz + 0.98, 0, 1.3)
    Cy("Turret", "Searchlight", 0.15, 0.2, (tx + 0.9, 0.7, tz + 0.85), "HeadLens", axis='X', verts=14)
    B("Turret", "Talon mark", (0.02, 0.5, 0.36), (tx + 0.6, 1.24, tz + 0.38), "Accent", rot=(0, 0, 0.5))
    B("Turret", "Talon mark", (0.02, 0.5, 0.36), (tx + 0.6, -1.24, tz + 0.38), "Accent", rot=(0, 0, -0.5))
    gx, gz = tx + 1.15, tz + 0.42
    PIVOTS["Gun"] = (gx, 0, gz)
    Cy("Gun", "Mantlet", 0.36, 0.5, (gx + 0.1, 0, gz), "Matte", axis='X', verts=16)
    Cy("Gun", "Barrel", 0.085, 4.4, (gx + 2.4, 0, gz), "Matte", axis='X', verts=16, r2=0.075)
    Cy("Gun", "Fume extractor", 0.13, 0.4, (gx + 4.0, 0, gz), "Matte", axis='X', verts=16)
    Cy("Gun", "Muzzle", 0.09, 0.12, (gx + 4.6, 0, gz), "Trim", axis='X', verts=16)
    return "Red Talon tank"

# ------------------------------------------------------------ Ironwood Ram (armored truck)

def wheel4(prefix, x, y, r, w, rim="Rim"):
    Cy("Wheel_" + prefix, "Tyre", r, w, (x, y, r), "Tire", verts=28)
    PIVOTS["Wheel_" + prefix] = (x, y, r)
    s = 1 if y > 0 else -1
    Cy("Wheel_" + prefix, "Rim", r * 0.58, w + 0.02, (x, y + s * 0.01, r), rim, verts=16)
    Cy("Wheel_" + prefix, "Hub", r * 0.2, w + 0.08, (x, y + s * 0.03, r), "Disc", verts=10)
    for k in range(8):
        a = k / 8 * math.tau
        Cy("Wheel_" + prefix, "Lug", 0.025, w + 0.06, (x + math.cos(a) * r * 0.36, y + s * 0.02, r + math.sin(a) * r * 0.36), "Disc", verts=6)
    # Chunky tread blocks round the tyre.
    for k in range(22):
        a = k / 22 * math.tau
        B("Wheel_" + prefix, "Tread", (0.1, w * 0.9, 0.05), (x + math.cos(a) * r, y, r + math.sin(a) * r), "Tire", rot=(0, -a + math.pi / 2, 0))

def ram():
    materials("#B49A6C", "#4E5B3A")
    r = 0.6
    for (n, x, y) in (("FL", 2.05, 1.12), ("FR", 2.05, -1.12), ("RL", -1.75, 1.12), ("RR", -1.75, -1.12)):
        wheel4(n, x, y, r, 0.42)
    # V-shaped belly, armored body with a sloped nose, separate cab.
    H("Body", "Belly", sym([(2.8, 0.25, 0.42), (-2.9, 0.25, 0.42), (2.9, 1.25, 0.95), (-3.0, 1.25, 0.95)]), "Matte")
    H("Body", "Hood", sym([(3.3, 1.2, 0.95), (3.32, 1.12, 1.62), (2.1, 1.22, 1.82), (2.1, 1.25, 0.95)]), "Matte")
    H("Body", "Cab", sym([(2.16, 1.25, 0.95), (2.16, 1.22, 1.8), (1.72, 1.18, 2.66), (-3.05, 1.3, 0.95), (-3.05, 1.3, 2.7)]), "Matte")
    for s in (1, -1):
        B("Body", "Pillar", (0.1, 0.1, 0.95), (1.95, s * 1.17, 2.23), "Matte", rot=(0, math.radians(-27), 0))
    B("Body", "Pillar", (0.1, 0.1, 0.95), (1.97, 0, 2.23), "Matte", rot=(0, math.radians(-27), 0))
    # Wheel arches/fenders and steps.
    for (x, s) in ((2.05, 1), (2.05, -1), (-1.75, 1), (-1.75, -1)):
        H("Body", "Fender", [(x + 0.8, s * 1.28, 1.35), (x - 0.8, s * 1.28, 1.35), (x + 0.75, s * 1.38, 1.3), (x - 0.75, s * 1.38, 1.3), (x + 0.9, s * 1.28, 1.15), (x - 0.9, s * 1.28, 1.15)], "Matte")
    for s in (1, -1):
        B("Body", "Step", (0.5, 0.18, 0.05), (0.3, s * 1.35, 0.7), "Disc")
        # Thick armored windows: windshield halves and door glass in deep frames.
        B("Glass", "Windshield", (0.04, 1.0, 0.62), (1.985, s * 0.58, 2.23), "Glass", rot=(0, math.radians(-27), 0))
        B("Glass", "Door glass", (0.9, 0.04, 0.5), (1.2, s * 1.31, 2.1), "Glass")
        B("Glass", "Rear door glass", (0.6, 0.04, 0.45), (-0.4, s * 1.31, 2.1), "Glass")
        B("Body", "Door seam", (0.02, 0.02, 1.3), (0.55, s * 1.31, 1.75), "Trim")
        B("Body", "Door seam", (0.02, 0.02, 1.3), (-1.0, s * 1.31, 1.75), "Trim")
        B("Body", "Handle", (0.2, 0.05, 0.04), (0.9, s * 1.33, 1.75), "Disc")
        B("Body", "Mirror arm", (0.3, 0.04, 0.04), (2.1, s * 1.42, 2.25), "Trim")
        B("Body", "Mirror", (0.06, 0.24, 0.34), (2.2, s * 1.58, 2.25), "Trim")
        headlamp("Body", 3.32, s * 0.95, 1.38)
        B("BrakeLights", "Tail lamp", (0.04, 0.15, 0.15), (-3.08, s * 1.1, 1.3), "TailLens")
        jerrycan("Body", -2.7, s * 1.42, 1.15, 0)
    # Grille, bull bar, rear door and ladder, roof hatch with a gun shield and heavy MG.
    for i in range(6):
        B("Body", "Grille slat", (0.03, 1.6, 0.04), (3.31, 0, 1.0 + i * 0.09), "Trim")
    B("Body", "Bull bar", (0.08, 2.0, 0.08), (3.45, 0, 0.95), "Disc")
    for s in (1, -1): B("Body", "Bull bar post", (0.08, 0.08, 0.6), (3.42, s * 0.85, 0.75), "Disc")
    B("Body", "Rear door", (0.05, 1.1, 1.5), (-3.08, 0.3, 1.7), "Matte")
    for i in range(5): B("Body", "Ladder rung", (0.04, 0.4, 0.03), (-3.12, -0.75, 0.9 + i * 0.3), "Disc")
    B("Body", "Roof rack", (1.6, 2.2, 0.05), (-2.0, 0, 2.78), "Trim")
    B("Body", "Gear", (1.1, 1.4, 0.3), (-2.0, 0.2, 2.96), "Canvas", bevel=0.08)
    Cy("Body", "Antenna", 0.012, 2.2, (-2.8, 1.1, 3.8), "Trim", axis='Z', verts=6)
    tx, tz = -0.2, 2.7
    PIVOTS["Turret"] = (tx, 0, tz)
    Cy("Turret", "Ring", 0.7, 0.16, (tx, 0, tz + 0.08), "Matte", axis='Z', verts=24)
    H("Turret", "Gun shield", [(tx + 0.55, 0.65, tz + 0.15), (tx + 0.55, -0.65, tz + 0.15), (tx + 0.6, 0.6, tz + 0.95), (tx + 0.6, -0.6, tz + 0.95), (tx + 0.5, 0.65, tz + 0.15), (tx + 0.5, -0.65, tz + 0.15), (tx + 0.55, 0.6, tz + 0.95), (tx + 0.55, -0.6, tz + 0.95)], "Matte")
    for s in (1, -1):
        H("Turret", "Side shield", [(tx + 0.5, s * 0.66, tz + 0.15), (tx - 0.1, s * 0.75, tz + 0.15), (tx + 0.5, s * 0.66, tz + 0.75), (tx - 0.1, s * 0.75, tz + 0.6), (tx + 0.5, s * 0.62, tz + 0.15), (tx - 0.1, s * 0.71, tz + 0.15), (tx + 0.5, s * 0.62, tz + 0.75), (tx - 0.1, s * 0.71, tz + 0.6)], "Matte")
    B("Glass", "Shield window", (0.03, 0.3, 0.16), (tx + 0.62, 0, tz + 0.82), "Glass")
    PIVOTS["Gun"] = (tx + 0.3, 0, tz + 0.55)
    mg("Gun", tx + 0.3, 0, tz + 0.55, 0, 1.65)
    return "Ironwood Ram"

# ------------------------------------------------------------ Red Talon technical (pickup with a gun)

def technical():
    materials("#D9D3C4", "#8C1F1A")
    r = 0.38
    for (n, x, y) in (("FL", 1.6, 0.8), ("FR", 1.6, -0.8), ("RL", -1.45, 0.8), ("RR", -1.45, -0.8)):
        wheel4(n, x, y, r, 0.28, "Disc")
    H("Body", "Chassis", sym([(2.55, 0.9, 0.45), (-2.65, 0.9, 0.45), (2.6, 0.9, 0.95), (-2.65, 0.9, 1.05)]), "Matte")
    H("Body", "Hood", sym([(2.6, 0.86, 0.95), (2.55, 0.8, 1.15), (0.9, 0.9, 1.25), (0.9, 0.9, 0.95)]), "Matte")
    H("Body", "Cab", sym([(0.9, 0.9, 1.25), (0.35, 0.8, 1.85), (-0.55, 0.82, 1.85), (-0.7, 0.9, 1.25), (-0.7, 0.9, 1.05)]), "Matte")
    for s in (1, -1):
        B("Glass", "Side window", (0.75, 0.03, 0.42), (-0.05, s * 0.89, 1.55), "Glass")
        H("Body", "Bed side", [(-0.75, s * 0.9, 1.05), (-2.65, s * 0.9, 1.05), (-0.75, s * 0.9, 1.45), (-2.65, s * 0.9, 1.45), (-0.75, s * 0.84, 1.05), (-2.65, s * 0.84, 1.05), (-0.75, s * 0.84, 1.45), (-2.65, s * 0.84, 1.45)], "Matte")
        headlamp("Body", 2.6, s * 0.65, 1.02, guard=False)
        B("BrakeLights", "Tail lamp", (0.04, 0.12, 0.2), (-2.67, s * 0.78, 1.2), "TailLens")
        B("Body", "Rust", (0.6, 0.02, 0.25), (1.6, s * 0.91, 1.0), "Wood")
    B("Glass", "Windshield", (0.03, 1.5, 0.5), (0.62, 0, 1.55), "Glass", rot=(0, math.radians(-40), 0))
    B("Body", "Tailgate", (0.04, 1.75, 0.4), (-2.66, 0, 1.25), "Matte")
    B("Body", "Bumper", (0.12, 1.85, 0.16), (2.62, 0, 0.7), "Disc")
    B("Body", "Talon flag", (0.02, 0.5, 0.32), (-0.75, 0.6, 2.4), "Accent")
    Cy("Body", "Flag pole", 0.012, 1.3, (-0.75, 0.86, 2.0), "Trim", axis='Z', verts=6)
    # Gun on a pedestal in the bed.
    tx, tz = -1.75, 1.05
    PIVOTS["Turret"] = (tx, 0, tz)
    Cy("Turret", "Pedestal", 0.08, 1.0, (tx, 0, tz + 0.5), "Disc", axis='Z', verts=12)
    B("Turret", "Small shield", (0.04, 0.7, 0.42), (tx + 0.35, 0, tz + 1.12), "Disc")
    PIVOTS["Gun"] = (tx, 0, tz + 1.05)
    mg("Gun", tx, 0, tz + 1.05, 0, 1.7)
    return "Red Talon technical"

# ------------------------------------------------------------ Ironwood Kite (utility helicopter)

def heli():
    materials("#4E5440", "#1A1B20")
    # Fuselage: nose, cabin, tail boom, as hulls so the outline is smooth and real.
    H("Body", "Nose", sym([(4.1, 0.25, 1.35), (3.9, 0.55, 0.95), (3.9, 0.55, 1.9), (3.0, 0.95, 0.75), (3.0, 0.95, 2.35), (4.2, 0.15, 1.65)]), "Matte")
    H("Body", "Cabin floor", sym([(3.0, 1.0, 0.7), (-1.6, 1.05, 0.7), (3.0, 1.0, 0.95), (-1.6, 1.05, 0.95)]), "Matte")
    H("Body", "Cabin roof", sym([(2.6, 0.95, 2.35), (-1.6, 1.05, 2.45), (2.2, 0.8, 2.6), (-1.4, 0.85, 2.7)]), "Matte")
    H("Body", "Engine deck", sym([(1.6, 0.75, 2.6), (-2.6, 0.7, 2.5), (1.2, 0.6, 3.05), (-2.2, 0.55, 3.0)]), "Matte")
    H("Body", "Rear fuselage", sym([(-1.6, 1.05, 0.75), (-1.6, 1.05, 2.45), (-3.4, 0.5, 1.3), (-3.4, 0.5, 2.35)]), "Matte")
    H("Body", "Tail boom", sym([(-3.3, 0.45, 1.45), (-3.3, 0.45, 2.3), (-8.6, 0.16, 1.95), (-8.6, 0.16, 2.3)]), "Matte")
    H("Body", "Tail fin", [(-8.0, 0.08, 2.1), (-8.9, 0.08, 2.1), (-9.4, 0.08, 3.7), (-8.9, 0.08, 3.75), (-8.0, -0.08, 2.1), (-8.9, -0.08, 2.1), (-9.4, -0.08, 3.7), (-8.9, -0.08, 3.75)], "Matte")
    H("Body", "Stabilizer", [(-7.4, 1.4, 2.0), (-7.9, 1.4, 2.0), (-7.4, -1.4, 2.0), (-7.9, -1.4, 2.0), (-7.4, 1.4, 2.07), (-7.9, 1.4, 2.07), (-7.4, -1.4, 2.07), (-7.9, -1.4, 2.07)], "Matte")
    # Cabin posts so the doors read as open, cockpit glass, the windscreen frame.
    for s in (1, -1):
        B("Body", "Door post", (0.12, 0.08, 1.6), (0.3, s * 0.98, 1.6), "Matte")
        B("Body", "Door post", (0.12, 0.08, 1.6), (-1.55, s * 1.02, 1.6), "Matte")
        B("Body", "Door rail", (2.2, 0.06, 0.06), (-0.6, s * 1.06, 2.4), "Trim")
        H("Glass", "Cockpit side", [(3.0, s * 0.97, 1.05), (3.0, s * 0.97, 2.25), (1.0, s * 0.99, 1.2), (1.0, s * 0.99, 2.3), (3.0, s * 0.92, 1.05), (3.0, s * 0.92, 2.25), (1.0, s * 0.94, 1.2), (1.0, s * 0.94, 2.3)], "Glass")
        H("Glass", "Windscreen", [(3.92, s * 0.05, 1.95), (3.92, s * 0.55, 1.9), (3.05, s * 0.05, 2.45), (3.05, s * 0.9, 2.3), (3.88, s * 0.05, 1.95), (3.88, s * 0.52, 1.9), (3.02, s * 0.05, 2.41), (3.02, s * 0.86, 2.27)], "Glass")
        H("Glass", "Chin window", [(4.0, s * 0.05, 1.3), (3.9, s * 0.5, 1.05), (3.3, s * 0.05, 0.85), (3.3, s * 0.85, 0.85), (3.97, s * 0.05, 1.3), (3.87, s * 0.47, 1.05)], "Glass")
        # Skids on struts.
        B("Body", "Skid", (5.2, 0.1, 0.08), (0.6, s * 1.3, 0.06), "Trim")
        B("Body", "Skid tip", (0.5, 0.1, 0.08), (3.35, s * 1.3, 0.16), "Trim", rot=(0, math.radians(-25), 0))
        for x in (2.0, -0.8):
            B("Body", "Strut", (0.1, 0.42, 0.1), (x, s * 1.12, 0.38), "Trim", rot=(math.radians(s * 35), 0, 0))
        # Engine intakes and exhausts.
        Cy("Body", "Intake", 0.22, 0.2, (1.25, s * 0.6, 2.85), "Trim", axis='X', verts=16)
        Cy("Body", "Exhaust", 0.2, 0.5, (-2.4, s * 0.62, 2.75), "Disc", axis='X', verts=14, rot=(0, math.pi / 2, s * 0.35))
        # Stub wings with rocket pods; navigation lights.
        B("Body", "Stub wing", (0.6, 1.1, 0.1), (-0.6, s * 1.6, 1.0), "Matte")
        Cy("Body", "Rocket pod", 0.22, 1.5, (-0.4, s * 2.0, 0.82), "Matte", axis='X', verts=16)
        for k in range(7):
            a = k / 7 * math.tau
            Cy("Body", "Rocket tube", 0.04, 0.04, (0.36, s * 2.0 + math.cos(a) * 0.12, 0.82 + math.sin(a) * 0.12), "Trim", axis='X', verts=8)
        B("HeadLamps" if s > 0 else "BrakeLights", "Nav light", (0.08, 0.06, 0.06), (-0.6, s * 2.17, 1.0), "HeadLens" if s > 0 else "TailLens")
    # Inside the cabin: bench seats, the cockpit seats and panel.
    for s in (1, -1):
        B("Body", "Bench", (1.6, 0.4, 0.08), (-0.6, s * 0.4, 1.2), "Canvas")
        B("Body", "Bench back", (1.6, 0.06, 0.6), (-0.6, s * 0.08, 1.5), "Canvas")
        B("Body", "Pilot seat", (0.5, 0.5, 0.1), (2.2, s * 0.45, 1.25), "Trim")
        B("Body", "Pilot seat back", (0.1, 0.5, 0.7), (1.95, s * 0.45, 1.6), "Trim")
    B("Body", "Panel", (0.3, 1.4, 0.4), (3.3, 0, 1.75), "Trim")
    B("Body", "Hull number", (0.02, 0.6, 0.25), (1.6, 0.99, 2.05), "Accent")
    # Door gun (left door) on a pintle; the barrels are their own piece so they can spin.
    PIVOTS["DoorGun"] = (0.0, 1.05, 1.55)
    B("DoorGun", "Pintle", (0.08, 0.08, 0.6), (0.0, 1.05, 1.25), "Trim")
    B("DoorGun", "Gun body", (0.5, 0.18, 0.2), (0.15, 1.15, 1.6), "Trim")
    B("DoorGun", "Ammo chute", (0.08, 0.3, 0.08), (0.0, 1.0, 1.45), "Trim", rot=(0.5, 0, 0))
    for k in range(6):
        a = k / 6 * math.tau
        Cy("DoorGun", "Barrel", 0.018, 0.9, (0.85, 1.15 + math.cos(a) * 0.05, 1.6 + math.sin(a) * 0.05), "Trim", axis='X', verts=6)
    # Main rotor: hub, mast and four blades. Tail rotor: two blades.
    PIVOTS["Rotor"] = (0.2, 0, 3.4)
    Cy("Body", "Mast", 0.12, 0.45, (0.2, 0, 3.15), "Disc", axis='Z', verts=12)
    Cy("Rotor", "Hub", 0.28, 0.2, (0.2, 0, 3.4), "Disc", axis='Z', verts=14)
    for k in range(4):
        a = k / 4 * math.tau + 0.3
        B("Rotor", "Blade", (7.2, 0.42, 0.05), (0.2 + math.cos(a) * 3.8, math.sin(a) * 3.8, 3.42), "Trim", rot=(0, 0, a))
    PIVOTS["TailRotor"] = (-9.0, 0.22, 3.1)
    Cy("TailRotor", "Tail hub", 0.1, 0.12, (-9.0, 0.22, 3.1), "Disc", axis='Y', verts=10)
    for k in range(2):
        a = k * math.pi + 0.4
        B("TailRotor", "Tail blade", (0.18, 0.04, 1.5), (-9.0 + math.cos(a) * 0.0, 0.24, 3.1), "Trim", rot=(0, a, 0))
    return "Ironwood Kite"

# ------------------------------------------------------------ ships

def loft(group, name, stations, m, wl=0.0):
    """Ship hull from stations (x, halfBeam at deck, halfBeam at waterline, keelZ, deckZ), bow first.
    Each pair of stations becomes one convex piece, so the hull follows the curve of the bow."""
    for (a, b) in zip(stations, stations[1:]):
        pts = []
        for (x, bd, bw, kz, dz) in (a, b):
            for y in (bd, -bd): pts.append((x, y, dz))
            for y in (bw, -bw): pts.append((x, y, wl))
            for y in (bw * 0.55, -bw * 0.55): pts.append((x, y, kz))
            pts.append((x, 0, kz - 0.01))
        H(group, name, pts, m)

def destroyer():
    materials("#7D8790", "#1A1B20")
    mat("Hull", hex3("#6F7880"), metal=0.2, rough=0.6)
    mat("Boot", hex3("#5A2320"), rough=0.7)
    mat("Deck", hex3("#5B5F63"), rough=0.85)
    S = [(40, 0.2, 0.05, 1.5, 6.2), (36, 2.4, 1.2, -0.5, 6.0), (30, 4.2, 3.0, -2.5, 5.6), (20, 5.4, 4.6, -3.6, 5.2), (5, 5.8, 5.2, -3.9, 5.0),
         (-15, 5.8, 5.2, -3.9, 5.0), (-30, 5.4, 4.8, -3.6, 5.0), (-38, 4.8, 4.2, -2.6, 5.0), (-40, 4.4, 3.8, -1.4, 5.0)]
    loft("Body", "Hull", S, "Hull")
    loft("Body", "Boot top", [(x, bw * 1.01 + 0.02, bw * 1.01 + 0.02, -0.6, 0.35) for (x, bd, bw, kz, dz) in S[1:]], "Boot")
    # Deck plates on top of the hull.
    for (a, b) in zip(S, S[1:]):
        H("Body", "Deck", [(a[0], a[1] - 0.05, a[4] + 0.02), (a[0], -a[1] + 0.05, a[4] + 0.02), (b[0], b[1] - 0.05, b[4] + 0.02), (b[0], -b[1] + 0.05, b[4] + 0.02),
                           (a[0], a[1] - 0.05, a[4] - 0.1), (a[0], -a[1] + 0.05, a[4] - 0.1), (b[0], b[1] - 0.05, b[4] - 0.1), (b[0], -b[1] + 0.05, b[4] - 0.1)], "Deck")
    # Superstructure: forward block with the bridge, mast, funnel, hangar aft.
    H("Body", "Bridge block", sym([(18, 4.0, 5.0), (18, 3.4, 11.0), (6, 4.6, 5.0), (6, 4.6, 11.4), (16.5, 3.0, 13.2), (8, 3.6, 13.4)]), "Matte")
    for s_ in (1, -1):
        B("Glass", "Bridge windows", (0.1, 2.6, 0.9), (17.3, s_ * 1.6, 12.0), "Glass", rot=(0, math.radians(-18), s_ * 0.35))
        B("Body", "Bridge wing", (2.0, 1.4, 0.15), (13.5, s_ * 4.8, 11.3), "Matte")
        B("Body", "Lifeboat", (5.5, 1.3, 1.3), (-4, s_ * 4.6, 6.6), "Accent", bevel=0.4)
        for k in range(4):
            Cy("Body", "Life raft", 0.5, 1.4, (-12 - k * 1.5, s_ * 5.4, 5.8), "Accent", axis='X', verts=12)
    H("Body", "Mid block", sym([(6, 4.2, 5.0), (6, 4.2, 8.4), (-18, 4.4, 5.0), (-18, 4.4, 8.0)]), "Matte")
    H("Body", "Funnel", sym([(-2, 1.6, 8.0), (-2, 1.3, 12.6), (-8.5, 1.9, 8.0), (-8.2, 1.6, 12.6)]), "Matte")
    B("Body", "Funnel cap", (6.0, 2.6, 0.5), (-5.2, 0, 12.8), "Trim")
    H("Body", "Hangar", sym([(-18, 4.4, 5.0), (-18, 4.2, 9.2), (-26, 4.4, 5.0), (-26, 4.2, 9.2)]), "Matte")
    B("Body", "Hangar door", (0.1, 6.0, 3.6), (-26.05, 0, 7.0), "Trim")
    # Flight deck markings aft.
    B("Body", "Flight deck line", (12, 0.2, 0.02), (-33, 0, 5.05), "HeadLens")
    Cy("Body", "Flight deck circle", 3.2, 0.02, (-33, 0, 5.04), "Disc", axis='Z', verts=28)
    Cy("Body", "Flight deck circle", 3.0, 0.03, (-33, 0, 5.045), "Deck", axis='Z', verts=28)
    # Mast with yards and the radar (the radar is its own piece so it can turn).
    H("Body", "Mast", sym([(12.5, 1.2, 13.2), (9.5, 1.4, 13.2), (11.6, 0.4, 22.0), (10.2, 0.45, 22.0)]), "Matte")
    for z, w in ((16.5, 6.0), (19.5, 4.2)):
        B("Body", "Yard", (0.2, w, 0.2), (11.0, 0, z), "Trim")
    PIVOTS["Radar"] = (10.9, 0, 22.6)
    B("Radar", "Radar", (0.6, 4.4, 1.0), (10.9, 0, 22.8), "Disc")
    Cy("Radar", "Radar post", 0.2, 0.6, (10.9, 0, 22.3), "Trim", axis='Z', verts=10)
    # Phased-array panels on the bridge block, missile cells forward, close-in gun aft.
    for s_ in (1, -1):
        B("Body", "Array panel", (2.6, 0.12, 2.6), (12.5, s_ * 4.2, 9.6), "Trim", rot=(s_ * 0.2, 0, 0))
    for i in range(4):
        for j in range(2):
            B("Body", "Missile cell", (1.0, 1.0, 0.1), (24.5 - i * 1.1, -0.6 + j * 1.2, 5.32), "Trim")
    Cy("Body", "CIWS base", 0.9, 1.0, (-16.5, 0, 8.9), "Matte", axis='Z', verts=16)
    Cy("Body", "CIWS dome", 0.7, 1.4, (-16.5, 0, 10.0), "HeadLens", axis='Z', verts=16, r2=0.5)
    Cy("Body", "CIWS barrel", 0.12, 1.6, (-15.4, 0, 9.5), "Trim", axis='X', verts=10)
    # Railings round the deck edge.
    for (a, b) in zip(S[1:], S[2:]):
        for s_ in (1, -1):
            for x in range(int(b[0]), int(a[0]), 2):
                f = (x - b[0]) / (a[0] - b[0])
                y = (b[1] + (a[1] - b[1]) * f) - 0.1
                B("Body", "Stanchion", (0.05, 0.05, 1.0), (x, s_ * y, b[4] + 0.5), "Disc")
            B("Body", "Rail", (a[0] - b[0], 0.04, 0.04), ((a[0] + b[0]) / 2, s_ * ((a[1] + b[1]) / 2 - 0.1), b[4] + 1.0), "Disc")
    # Anchor, hull number, bow wave stripe.
    for s_ in (1, -1):
        B("Body", "Anchor", (1.0, 0.1, 1.2), (34.5, s_ * 2.0, 4.2), "Trim")
        for k, ch in enumerate((0, 1)):
            B("Body", "Hull number", (1.0, 0.05, 2.2), (31.5 - k * 1.4, s_ * 3.85, 3.0), "HeadLens")
    # Forward deck gun: turret + barrel.
    PIVOTS["Turret"] = (28.0, 0, 5.4)
    H("Turret", "Gun house", sym([(29.8, 1.0, 5.3), (29.4, 0.7, 7.1), (26.4, 1.5, 5.3), (26.2, 1.4, 7.4), (24.8, 1.5, 5.3), (24.8, 1.4, 7.2)]), "Matte")
    PIVOTS["Gun"] = (29.2, 0, 6.3)
    Cy("Gun", "Barrel", 0.18, 6.5, (32.3, 0, 6.3), "Matte", axis='X', verts=16, r2=0.14)
    Cy("Gun", "Muzzle", 0.17, 0.4, (35.5, 0, 6.3), "Trim", axis='X', verts=16)
    return "Destroyer Stalwart"

def patrolboat():
    materials("#7D8790", "#1A1B20")
    mat("Hull", hex3("#6F7880"), metal=0.2, rough=0.6)
    mat("Deck", hex3("#5B5F63"), rough=0.85)
    S = [(9.5, 0.1, 0.05, 0.9, 2.3), (8, 1.4, 0.7, -0.2, 2.2), (5, 2.4, 1.9, -0.9, 2.0), (0, 2.7, 2.4, -1.0, 1.9), (-8, 2.6, 2.4, -0.9, 1.8), (-9, 2.5, 2.3, -0.6, 1.8)]
    loft("Body", "Hull", S, "Hull")
    for (a, b) in zip(S, S[1:]):
        H("Body", "Deck", [(a[0], a[1] - 0.05, a[4] + 0.02), (a[0], -a[1] + 0.05, a[4] + 0.02), (b[0], b[1] - 0.05, b[4] + 0.02), (b[0], -b[1] + 0.05, b[4] + 0.02), (a[0], 0, a[4] - 0.1), (b[0], 0, b[4] - 0.1)], "Deck")
    H("Body", "Cabin", sym([(3.5, 1.6, 2.0), (3.0, 1.3, 4.0), (-3.0, 1.8, 1.9), (-3.0, 1.6, 4.1)]), "Matte")
    for s_ in (1, -1):
        B("Glass", "Window", (0.08, 1.2, 0.7), (3.2, s_ * 0.7, 3.3), "Glass", rot=(0, math.radians(-20), s_ * 0.3))
        B("Glass", "Side window", (1.6, 0.06, 0.6), (0.8, s_ * 1.56, 3.3), "Glass")
        for k in range(6):
            Cy("Body", "Fender", 0.22, 0.6, (5 - k * 2.4, s_ * 2.55, 1.6), "Tire", axis='Z', verts=10)
    B("Body", "Mast", (0.2, 0.2, 3.2), (-0.5, 0, 5.6), "Trim")
    B("Body", "Radar", (0.3, 1.6, 0.25), (-0.5, 0, 6.8), "Disc")
    PIVOTS["Turret"] = (6.2, 0, 2.2)
    Cy("Turret", "Gun ring", 0.5, 0.5, (6.2, 0, 2.45), "Matte", axis='Z', verts=14)
    B("Turret", "Shield", (0.06, 1.2, 0.7), (6.7, 0, 2.9), "Matte")
    PIVOTS["Gun"] = (6.2, 0, 2.9)
    mg("Gun", 6.2, 0, 2.9, 0, 1.7)
    mg("Body", -6.8, 0, 2.6, math.pi, 1.6)
    return "Patrol boat"

def skiff():
    materials("#D9D3C4", "#8C1F1A")
    mat("Hull", hex3("#C8C2B4"), rough=0.6)
    S = [(5.0, 0.1, 0.05, 0.6, 1.3), (4.0, 0.9, 0.5, -0.1, 1.2), (2.0, 1.3, 1.1, -0.45, 1.05), (-3.5, 1.3, 1.2, -0.4, 1.0), (-4.0, 1.25, 1.15, -0.2, 1.0)]
    loft("Body", "Hull", S, "Hull")
    B("Body", "Red stripe", (8.0, 2.7, 0.15), (0.2, 0, 0.85), "Accent")
    B("Body", "Console", (1.0, 0.9, 1.0), (0.2, 0, 1.5), "Matte")
    B("Glass", "Screen", (0.05, 0.8, 0.4), (0.75, 0, 2.15), "Glass", rot=(0, math.radians(-25), 0))
    B("Body", "Outboard", (0.6, 0.5, 1.1), (-4.2, 0.45, 1.0), "Trim")
    B("Body", "Outboard", (0.6, 0.5, 1.1), (-4.2, -0.45, 1.0), "Trim")
    PIVOTS["Turret"] = (2.8, 0, 1.2)
    Cy("Turret", "Post", 0.06, 0.6, (2.8, 0, 1.5), "Disc", axis='Z', verts=8)
    PIVOTS["Gun"] = (2.8, 0, 1.85)
    mg("Gun", 2.8, 0, 1.85, 0, 1.5)
    return "Red Talon skiff"

def gunboat():
    materials("#6E6A5E", "#8C1F1A")
    mat("Hull", hex3("#5E5B52"), rough=0.7)
    mat("Deck", hex3("#4E4A42"), rough=0.85)
    S = [(15, 0.1, 0.05, 1.0, 3.2), (13, 1.8, 0.9, -0.5, 3.0), (8, 3.4, 2.8, -1.6, 2.8), (0, 3.8, 3.4, -1.8, 2.6), (-12, 3.6, 3.3, -1.6, 2.6), (-14, 3.4, 3.1, -1.0, 2.6)]
    loft("Body", "Hull", S, "Hull")
    for (a, b) in zip(S, S[1:]):
        H("Body", "Deck", [(a[0], a[1] - 0.05, a[4] + 0.02), (a[0], -a[1] + 0.05, a[4] + 0.02), (b[0], b[1] - 0.05, b[4] + 0.02), (b[0], -b[1] + 0.05, b[4] + 0.02), (a[0], 0, a[4] - 0.1), (b[0], 0, b[4] - 0.1)], "Deck")
    H("Body", "Deckhouse", sym([(3, 2.4, 2.6), (2, 2.0, 6.0), (-6, 2.6, 2.6), (-6, 2.4, 6.0)]), "Matte")
    B("Glass", "Bridge glass", (0.1, 3.4, 0.8), (2.2, 0, 5.2), "Glass", rot=(0, math.radians(-15), 0))
    B("Body", "Mast", (0.3, 0.3, 5.0), (-2, 0, 8.4), "Trim")
    B("Body", "Talon banner", (0.05, 1.4, 0.9), (-2.1, 0, 10.0), "Accent")
    for s_ in (1, -1):
        Cy("Body", "Fuel drum", 0.35, 0.9, (-10, s_ * 2.2, 3.1), "Accent", axis='Z', verts=12)
    PIVOTS["Turret"] = (9.5, 0, 2.9)
    H("Turret", "Gun house", sym([(10.8, 0.7, 2.9), (10.5, 0.5, 4.1), (8.6, 1.0, 2.9), (8.6, 0.9, 4.2)]), "Matte")
    PIVOTS["Gun"] = (10.4, 0, 3.6)
    Cy("Gun", "Barrel", 0.1, 3.4, (12.1, 0, 3.6), "Matte", axis='X', verts=12)
    return "Red Talon gunboat"

def freighter():
    materials("#3E5A6E", "#8C1F1A")
    mat("Hull", hex3("#2E3A44"), rough=0.6)
    mat("Boot", hex3("#6A2420"), rough=0.7)
    mat("Deck", hex3("#5E4A3A"), rough=0.85)
    S = [(34, 0.2, 0.05, 1.5, 7.0), (31, 3.2, 1.6, -0.5, 6.8), (26, 5.6, 4.6, -3.0, 6.4), (10, 6.0, 5.8, -3.6, 6.2), (-24, 6.0, 5.8, -3.6, 6.2), (-32, 5.6, 5.2, -2.6, 6.4), (-35, 5.0, 4.6, -1.0, 6.6)]
    loft("Body", "Hull", S, "Hull")
    loft("Body", "Boot top", [(x, bw * 1.01 + 0.02, bw * 1.01 + 0.02, -0.6, 0.4) for (x, bd, bw, kz, dz) in S[1:]], "Boot")
    for (a, b) in zip(S, S[1:]):
        H("Body", "Deck", [(a[0], a[1] - 0.05, a[4] + 0.02), (a[0], -a[1] + 0.05, a[4] + 0.02), (b[0], b[1] - 0.05, b[4] + 0.02), (b[0], -b[1] + 0.05, b[4] + 0.02), (a[0], 0, a[4] - 0.1), (b[0], 0, b[4] - 0.1)], "Deck")
    # Stacked containers in bays, a crane, the accommodation block aft.
    cols = ["#B5462E", "#2F5E7A", "#C9A227", "#4E6B3A", "#7A3E6E", "#D9D3C4"]
    k = 0
    for bay in range(5):
        x = 22 - bay * 8.5
        for row in range(3):
            for tier in range(1 + (bay + row) % 3):
                c = cols[k % len(cols)]; k += 1
                mat("Box" + str(k), hex3(c), rough=0.7)
                B("Body", "Container", (6.0, 2.4, 2.5), (x, -2.6 + row * 2.6, 7.5 + tier * 2.55), "Box" + str(k))
                B("Body", "Container ribs", (6.05, 2.45, 0.08), (x, -2.6 + row * 2.6, 6.4 + tier * 2.55), "Trim")
    H("Body", "Accommodation", sym([(-24, 5.5, 6.2), (-24, 5.0, 15.0), (-32, 5.2, 6.4), (-32, 5.0, 15.0)]), "Matte")
    B("Glass", "Bridge glass", (0.1, 9.0, 1.2), (-23.95, 0, 13.6), "Glass")
    B("Body", "Bridge roof", (8.6, 11.6, 0.3), (-27.8, 0, 15.2), "Trim")
    H("Body", "Funnel", sym([(-29, 1.4, 15), (-29, 1.2, 19.5), (-33, 1.6, 15), (-33, 1.4, 19.5)]), "Accent")
    for s_ in (1, -1):
        B("Body", "Crane post", (0.6, 0.6, 7.0), (0, s_ * 5.2, 9.7), "Accent")
        B("Body", "Crane jib", (9.0, 0.4, 0.4), (3.5, s_ * 5.2, 13.0), "Accent", rot=(0, math.radians(-15), 0))
    return "Arms freighter"

def sub():
    materials("#1C1E21", "#5A2320")
    mat("Hull", hex3("#202326"), metal=0.2, rough=0.5)
    # A long rounded hull: lofted circular sections.
    secs = [(30, 0.3), (28.5, 2.2), (25, 3.4), (18, 3.9), (-14, 3.9), (-20, 3.4), (-25, 2.3), (-28, 1.0), (-29, 0.3)]
    for (a, b) in zip(secs, secs[1:]):
        pts = []
        for (x, r) in (a, b):
            for i in range(16):
                t = i / 16 * math.tau
                pts.append((x, math.cos(t) * r, math.sin(t) * r))
        H("Body", "Hull", pts, "Hull")
    # Sail (fin) with planes, the periscope and masts (the periscope is its own piece).
    H("Body", "Sail", sym([(14, 0.4, 3.0), (11, 1.2, 3.2), (6, 1.2, 3.2), (13.5, 0.4, 7.8), (11, 1.0, 8.0), (6.8, 1.0, 8.0)]), "Hull")
    for s_ in (1, -1):
        B("Body", "Sail plane", (1.8, 2.8, 0.12), (10.0, s_ * 2.6, 6.2), "Hull")
        B("Body", "Stern plane", (2.4, 3.2, 0.12), (-25.5, s_ * 3.4, 0), "Hull")
        B("Body", "Draft marks", (0.05, 0.03, 2.0), (26, s_ * 2.8, -0.4), "HeadLens")
    B("Body", "Rudder", (2.4, 0.12, 6.5), (-25.5, 0, 0), "Hull")
    Cy("Body", "Propeller", 1.8, 0.4, (-29.2, 0, 0), "Disc", axis='X', verts=7)
    for i in range(5):
        B("Body", "Hatch", (1.0, 1.0, 0.06), (20 - i * 7, 0, 3.92), "Trim")
    PIVOTS["Periscope"] = (11.5, 0, 8.0)
    Cy("Periscope", "Periscope", 0.13, 4.0, (11.5, 0, 10.0), "Disc", axis='Z', verts=12)
    B("Periscope", "Periscope head", (0.45, 0.32, 0.5), (11.6, 0, 12.1), "Disc")
    B("Glass", "Periscope glass", (0.05, 0.22, 0.22), (11.85, 0, 12.15), "Glass")
    Cy("Body", "Snorkel", 0.16, 2.0, (8.5, 0, 9.0), "Trim", axis='Z', verts=10)
    return "Submarine Ironwood Deep"

# ------------------------------------------------------------ jets

def fuselage(group, secs, m, sides=14, squash=1.0):
    """A round body lofted along x from (x, radius, centerZ) sections, nose first."""
    for (a, b) in zip(secs, secs[1:]):
        pts = []
        for (x, r, zc) in (a, b):
            for i in range(sides):
                t = i / sides * math.tau
                pts.append((x, math.cos(t) * r, zc + math.sin(t) * r * squash))
        H(group, "Fuselage", pts, m)

def wing(group, name, root_x0, root_x1, tip_x0, tip_x1, span, z, thick, m, dihedral=0.0, y0=0.0):
    pts = []
    for s in (1, -1):
        for (x, y, zz) in ((root_x0, y0, z), (root_x1, y0, z), (tip_x0, span, z + dihedral), (tip_x1, span, z + dihedral)):
            pts.append((x, s * y, zz + thick / 2)); pts.append((x, s * y, zz - thick / 2))
    # Two halves so the hull of each stays a real wing outline.
    H(group, name, [p for p in pts if p[1] >= 0], m)
    H(group, name, [p for p in pts if p[1] <= 0], m)

def jet():
    materials("#7E8790", "#1A1B20")
    # The Ironwood Shrike: a single-seat fighter, twin tails, intakes under the cockpit.
    fuselage("Body", [(8.6, 0.05, 1.9), (7.6, 0.38, 1.85), (5.6, 0.72, 1.85), (3.2, 0.95, 1.8), (0.0, 1.05, 1.7), (-3.5, 1.05, 1.65), (-6.0, 0.9, 1.6), (-7.2, 0.62, 1.6)], "Matte", squash=0.85)
    Cy("Body", "Nozzle", 0.62, 0.9, (-7.5, 0, 1.6), "Disc", axis='X', verts=18, r2=0.55)
    Cy("Body", "Nozzle inside", 0.5, 0.2, (-7.95, 0, 1.6), "Trim", axis='X', verts=18)
    # Canopy and the pilot's seat back.
    H("Glass", "Canopy", sym([(5.8, 0.05, 2.45), (5.0, 0.5, 2.4), (3.0, 0.55, 2.45), (2.0, 0.3, 2.4), (4.4, 0.05, 2.95), (3.0, 0.05, 2.9)]), "Glass")
    B("Body", "Seat", (0.3, 0.5, 0.7), (3.0, 0, 2.5), "Trim")
    # Intakes on both sides.
    for s in (1, -1):
        H("Body", "Intake", [(3.0, s * 0.9, 1.1), (3.0, s * 1.55, 1.1), (3.0, s * 0.9, 1.9), (3.0, s * 1.5, 1.9), (-1.5, s * 0.95, 1.2), (-1.5, s * 1.3, 1.2), (-1.5, s * 0.95, 1.85), (-1.5, s * 1.25, 1.85)], "Matte")
        B("Body", "Intake mouth", (0.05, 0.55, 0.7), (3.02, s * 1.22, 1.5), "Trim")
    wing("Body", "Wing", 1.0, -4.8, -4.2, -5.9, 5.4, 1.55, 0.18, "Matte")
    wing("Body", "Tailplane", -5.6, -7.6, -7.3, -8.2, 3.0, 1.55, 0.12, "Matte")
    for s in (1, -1):
        H("Body", "Tail fin", [(-4.6, s * 0.7, 2.2), (-7.3, s * 0.7, 2.2), (-6.8, s * 1.05, 4.4), (-7.7, s * 1.05, 4.4), (-4.6, s * 0.62, 2.2), (-7.3, s * 0.62, 2.2), (-6.8, s * 0.97, 4.4), (-7.7, s * 0.97, 4.4)], "Matte")
        B("Body", "Fin flash", (0.6, 0.02, 0.4), (-7.1, s * 1.02, 4.0), "Accent")
        # Missiles under the wings and a fuel tank.
        for k, y in enumerate((2.6, 4.0)):
            Cy("Body", "Missile", 0.11, 3.0, (-2.0, s * y, 1.25), "HeadLens" if k else "Disc", axis='X', verts=10)
            B("Body", "Missile fin", (0.4, 0.5, 0.02), (-3.3, s * y, 1.25), "Trim")
            B("Body", "Pylon", (1.2, 0.06, 0.25), (-2.0, s * y, 1.42), "Trim")
        B("Body", "Wing light", (0.15, 0.05, 0.06), (-4.5, s * 5.42, 1.55), "HeadLens" if s > 0 else "TailLens")
        # Landing gear.
        B("Gear", "Main gear", (0.1, 0.1, 1.2), (-1.2, s * 1.4, 0.75), "Trim")
        Cy("Gear", "Main wheel", 0.38, 0.25, (-1.2, s * 1.45, 0.38), "Tire", axis='Y', verts=14)
    B("Gear", "Nose gear", (0.1, 0.1, 1.2), (5.2, 0, 0.8), "Trim")
    Cy("Gear", "Nose wheel", 0.3, 0.2, (5.2, 0, 0.3), "Tire", axis='Y', verts=12)
    B("Body", "Gun port", (0.4, 0.05, 0.1), (4.8, 0.72, 2.0), "Trim")
    B("Body", "Roundel", (0.8, 0.02, 0.5), (-3.0, 1.02, 1.85), "Accent")
    return "Ironwood Shrike"

def talonjet():
    materials("#9C8A66", "#8C1F1A")
    # An old Red Talon fighter: a nose intake, a delta wing, one tall tail, desert paint.
    fuselage("Body", [(7.4, 0.55, 1.7), (6.6, 0.72, 1.7), (4.0, 0.85, 1.7), (0.0, 0.9, 1.7), (-4.4, 0.85, 1.7), (-6.4, 0.6, 1.7)], "Matte")
    Cy("Body", "Intake ring", 0.56, 0.2, (7.45, 0, 1.7), "Trim", axis='X', verts=16)
    Cy("Body", "Shock cone", 0.22, 0.8, (7.6, 0, 1.7), "Disc", axis='X', verts=12, r2=0.02)
    Cy("Body", "Nozzle", 0.55, 0.6, (-6.6, 0, 1.7), "Disc", axis='X', verts=16)
    H("Glass", "Canopy", sym([(4.8, 0.05, 2.4), (4.2, 0.4, 2.35), (2.4, 0.42, 2.4), (1.6, 0.2, 2.4), (3.6, 0.05, 2.85), (2.4, 0.05, 2.8)]), "Glass")
    wing("Body", "Wing", 1.5, -4.8, -4.3, -5.0, 3.9, 1.55, 0.16, "Matte")
    wing("Body", "Tailplane", -4.8, -6.4, -6.1, -6.7, 1.9, 1.7, 0.1, "Matte")
    H("Body", "Tail fin", [(-3.4, 0.08, 2.3), (-6.4, 0.08, 2.3), (-5.9, 0.08, 4.8), (-6.8, 0.08, 4.8), (-3.4, -0.08, 2.3), (-6.4, -0.08, 2.3), (-5.9, -0.08, 4.8), (-6.8, -0.08, 4.8)], "Matte")
    B("Body", "Talon mark", (0.9, 0.18, 0.7), (-5.8, 0, 3.8), "Accent")
    for s in (1, -1):
        Cy("Body", "Rocket pod", 0.18, 1.6, (-1.8, s * 2.6, 1.3), "Accent", axis='X', verts=10)
        Cy("Body", "Drop tank", 0.26, 2.6, (-1.0, s * 1.6, 1.2), "Matte", axis='X', verts=12)
    return "Red Talon fighter"

def bomber():
    materials("#7A7A6A", "#8C1F1A")
    # A Red Talon twin-engine bomber: high straight wing, glazed nose, two props.
    fuselage("Body", [(10.5, 0.4, 2.4), (9.6, 1.1, 2.4), (7.0, 1.4, 2.4), (-4.0, 1.4, 2.5), (-9.0, 0.7, 2.9), (-10.5, 0.3, 3.0)], "Matte")
    H("Glass", "Nose glazing", sym([(10.6, 0.05, 2.4), (10.0, 0.8, 2.2), (10.0, 0.8, 2.9), (9.0, 1.0, 3.1), (9.0, 0.05, 3.5)]), "Glass")
    wing("Body", "Wing", 3.0, -0.6, 2.0, 0.4, 11.0, 3.6, 0.3, "Matte")
    wing("Body", "Tailplane", -8.0, -10.2, -9.0, -10.3, 3.6, 3.0, 0.15, "Matte")
    H("Body", "Tail fin", [(-7.8, 0.1, 3.2), (-10.4, 0.1, 3.2), (-9.6, 0.1, 6.0), (-10.6, 0.1, 6.0), (-7.8, -0.1, 3.2), (-10.4, -0.1, 3.2), (-9.6, -0.1, 6.0), (-10.6, -0.1, 6.0)], "Matte")
    B("Body", "Talon mark", (1.0, 0.22, 0.8), (-9.8, 0, 5.2), "Accent")
    for s in (1, -1):
        Cy("Body", "Engine", 0.75, 4.2, (2.6, s * 3.8, 3.3), "Matte", axis='X', verts=14)
        Cy("Body", "Spinner", 0.3, 0.6, (4.9, s * 3.8, 3.3), "Disc", axis='X', verts=10, r2=0.05)
        for k in range(3):
            a = k / 3 * math.tau
            B("Body", "Prop blade", (0.05, 0.25, 1.6), (4.7, s * 3.8 + math.cos(a) * 0.8, 3.3 + math.sin(a) * 0.8), "Trim", rot=(a, 0, 0))
    B("Body", "Bomb bay", (4.0, 1.6, 0.05), (1.0, 0, 1.0), "Trim")
    return "Red Talon bomber"

# ------------------------------------------------------------ build + export

BUILDERS = {"bl-jet": jet, "bl-talonjet": talonjet, "bl-bomber": bomber, "bl-destroyer": destroyer, "bl-patrolboat": patrolboat, "bl-skiff": skiff, "bl-gunboat": gunboat, "bl-freighter": freighter, "bl-sub": sub, "bl-heli": heli, "bl-tank": tank, "bl-talontank": talontank, "bl-ram": ram, "bl-technical": technical}

def finish(out, name):
    sc = bpy.context.scene
    root = bpy.data.objects.new(name, None); sc.collection.objects.link(root)
    pieces = []
    for g, objs in GROUPS.items():
        objs = [o for o in objs if o.name in sc.objects]
        if not objs: continue
        o = C.join(g, objs) if len(objs) > 1 else objs[0]
        o.name = g
        C.set_active(o)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        piv = Vector(PIVOTS.get(g, (0, 0, 0)))
        o.data.transform(Matrix.Translation(-piv)); o.location = piv
        bpy.ops.object.material_slot_remove_unused()
        pieces.append(o)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, name + ".blend"))
    for o in pieces: o.parent = root
    root.rotation_euler = (0, 0, -math.pi / 2)
    C.set_active(root)
    for o in pieces: o.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    tris = 0
    for o in pieces:
        o.data.calc_loop_triangles(); tris += len(o.data.loop_triangles)
        print("OBJ", o.name, len(o.data.loop_triangles), [m.name for m in o.data.materials], tuple(round(v, 2) for v in o.location))
    print("TRIS", name, tris)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), use_selection=False, object_types={'EMPTY', 'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP')

if __name__ == "__main__":
    out, name = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    GROUPS.clear(); PIVOTS.clear()
    BUILDERS[name]()
    # Kit collection so render.py works on these too.
    if "Kit" not in bpy.data.collections:
        bpy.context.scene.collection.children.link(bpy.data.collections.new("Kit"))
    finish(out, name)
