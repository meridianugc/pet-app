"""Pocket Life car kit for Blender: build a stylized, crisp low-poly car from a spec dict.
Front faces +X, Z up, ground z=0, meters. Object/material names match BlenderCar.cs + export_fbx.py.

Spec keys (all lengths in meters):
  body:   list of (x, halfWidth, bottomZ, shoulderZ, topZ, crown) stations, front first
  cabin:  list of (x, beltHalfW, beltZ, roofHalfW, roofZ) stations, front first
  cabin_top:  per cabin segment 'g' (glass) or 'b' (body)            e.g. ['g','b','g']
  cabin_side: per cabin segment window group (0 = body, 1.. = window) e.g. [1,1,2]
  wheels: dict(x=[front, rear], r=0.33, track=0.79, width=0.24, rim='split5'|'mesh'|'steel'|'offroad'|'turbine'|'six',
               rim_color=(..), caliper=(..), arch=0.405)
  paint, stripe (None for none), stripe_kind 'side'|'twin'
  head: 'angular' | 'round' | 'slim' | 'square'   tail: 'round4' | 'bar' | 'slim' | 'vertical'
  grille: 'slot' | 'wide' | 'big'                   intake: 'big' | 'small' | 'none'
  extras: list of strings: 'hoodduct','wing','roofrack','lightbar','taxisign','bed','bullbar','snorkel', ...
  kit: True to add Kit_* parts (lip, skirts, ducktail, gt wing, diffuser, neon)
  rhd: right-hand drive
"""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

scene = None
MATS = {}

# ---------------------------------------------------------------- setup + materials
def reset():
    global scene
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    MATS.clear()

def mat(name, color, metal=0.0, rough=0.5, emit=None, emit_strength=0.0, coat=0.0, alpha=None):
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
    if alpha is not None:
        b.inputs["Alpha"].default_value = alpha
    MATS[name] = m
    return m

def hex3(h):
    h = h.lstrip('#')
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x ** 2.2 for x in c)   # sRGB -> linear

def materials(spec):
    paint = hex3(spec.get("paint", "#A9AEB5"))
    metal = spec.get("paint_metal", 0.6)
    mat("Paint", paint, metal=metal, rough=0.30, coat=0.8)
    sc = hex3(spec["stripe"]) if spec.get("stripe") else paint
    mat("Stripe", sc, metal=0.4, rough=0.30, coat=0.8)
    mat("StripeDark", tuple(c * 0.25 for c in sc) if spec.get("stripe") else paint, metal=0.4, rough=0.3, coat=0.8)
    mat("Accent", hex3(spec.get("accent", "#1A1B20")), metal=0.3, rough=0.35, coat=0.6)
    mat("Trim", (0.018, 0.018, 0.020), rough=0.55)
    mat("Slat", (0.045, 0.047, 0.052), rough=0.5)
    mat("Carbon", (0.03, 0.03, 0.035), metal=0.3, rough=0.25, coat=0.6)
    mat("Glass", (0.02, 0.03, 0.045), rough=0.02, coat=1.0, alpha=0.62)
    mat("Interior", hex3(spec.get("interior", "#141417")), rough=0.7)
    mat("Seat", hex3(spec.get("seat", "#18181C")), rough=0.85)
    mat("SeatAccent", hex3(spec.get("seat_accent", spec.get("stripe") or "#3A3D45")), rough=0.7)
    mat("Gauge", (0.3, 0.6, 1.0), emit=(0.2, 0.5, 1.0), emit_strength=2.0)
    mat("Chrome", (0.9, 0.9, 0.92), metal=1.0, rough=0.08)
    w = spec["wheels"]
    mat("Rim", hex3(w.get("rim_color", "#C8CBD0")), metal=0.55, rough=0.28, coat=0.5)
    mat("Tire", (0.012, 0.012, 0.013), rough=0.75)
    mat("Caliper", hex3(w.get("caliper", "#BF1E1A")), rough=0.35)
    mat("Disc", (0.35, 0.35, 0.36), metal=1.0, rough=0.4)
    mat("HeadLens", (0.85, 0.9, 1.0), rough=0.05, emit=(0.85, 0.92, 1.0), emit_strength=3.0)
    mat("HeadHousing", (0.42, 0.45, 0.5), metal=0.3, rough=0.08, coat=1.0)
    mat("HeadBezel", (0.01, 0.01, 0.012), rough=0.3)
    mat("TailLens", (0.5, 0.0, 0.0), rough=0.1, emit=(1.0, 0.0, 0.0), emit_strength=1.6)
    mat("Neon", (0.1, 0.3, 1.0), emit=(0.05, 0.35, 1.0), emit_strength=25.0)
    mat("Titanium", (0.45, 0.42, 0.55), metal=1.0, rough=0.2)
    mat("Indicator", (1.0, 0.45, 0.05), rough=0.1, emit=(1.0, 0.4, 0.02), emit_strength=1.5)
    mat("SirenRed", (0.8, 0.02, 0.02), rough=0.1, emit=(1.0, 0.02, 0.02), emit_strength=3)
    mat("SirenBlue", (0.02, 0.1, 0.9), rough=0.1, emit=(0.05, 0.2, 1.0), emit_strength=3)
    mat("Sign", hex3(spec.get("sign", "#F2C14E")), rough=0.3, emit=hex3(spec.get("sign", "#F2C14E")), emit_strength=0.6)
    mat("Wood", hex3("#8A6A4A"), rough=0.7)

# ---------------------------------------------------------------- helpers
def link(obj, coll=None):
    (coll or scene.collection).objects.link(obj)
    return obj

def mesh_obj(name, bm, mats, coll=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(MATS[m])
    o = bpy.data.objects.new(name, me)
    return link(o, coll)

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
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2, affect='EDGES', profile=0.5)
    o = mesh_obj(name, bm, [mat_name])
    o.location = loc
    o.rotation_euler = rot
    return o

def cyl(name, r, depth, loc, mat_name, axis='Y', verts=24, r2=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=verts, radius1=r, radius2=r if r2 is None else r2, depth=depth)
    o = mesh_obj(name, bm, [mat_name])
    o.location = loc
    o.rotation_euler = {'Y': (math.pi / 2, 0, 0), 'X': (0, math.pi / 2, 0), 'Z': (0, 0, 0)}[axis]
    return o

def hull(name, pts, mat_name):
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in pts]
    bmesh.ops.convex_hull(bm, input=vs)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_obj(name, bm, [mat_name])

def slab(name, x0, x1, y0, y1, z0, z1, mat_name):
    return hull(name, [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)], mat_name)

def mirror_pts(pts):
    return [(x, -y, z) for x, y, z in pts]

def join(name, objs):
    set_active(objs[0])
    for o in objs:
        o.select_set(True)
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = name
    return o

def interp(stations, x, idx):
    """Linear interpolation of column idx of body/cabin stations (sorted front->back by x desc)."""
    s = sorted(stations, key=lambda t: t[0])
    if x <= s[0][0]:
        return s[0][idx]
    for a, b in zip(s, s[1:]):
        if a[0] <= x <= b[0]:
            t = (x - a[0]) / (b[0] - a[0] + 1e-9)
            return a[idx] + (b[idx] - a[idx]) * t
    return s[-1][idx]

# ---------------------------------------------------------------- body
def body_ring(x, w, zb, zs, zt, cr, stripe):
    s1 = min(zb + 0.27, zs - 0.16)
    s2 = s1 + 0.075
    s3 = s2 + 0.022
    s4 = s3 + 0.018
    half = [(w - 0.07, zb), (w - 0.01, zb + 0.13), (w, s1), (w, s2), (w, s3), (w, s4), (w, zs), (w - 0.11, zt)]
    ring = [(x, 0, zb)] + [(x, y, z) for y, z in half] + [(x, 0, zt + cr)] + [(x, -y, z) for y, z in reversed(half)]
    return ring

def build_body(spec):
    ST = spec["body"]
    stripe = bool(spec.get("stripe")) and spec.get("side_stripe", True)
    def body_mat(seg, j):
        if not stripe and j in (3, 5, 12, 14):
            return 0
        if j in (3, 14):
            return 1
        if j in (5, 12):
            return 2
        if j in (0, 17):
            return 3
        return 0
    bm = bmesh.new()
    rings = [[bm.verts.new(p) for p in body_ring(*s, stripe)] for s in ST]
    n = len(rings[0])
    for s in range(len(rings) - 1):
        a, b = rings[s], rings[s + 1]
        for j in range(n):
            k = (j + 1) % n
            try:
                f = bm.faces.new((a[j], a[k], b[k], b[j]))
                f.material_index = body_mat(s, j)
            except ValueError:
                pass
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    body = mesh_obj("Body", bm, ["Paint", "Stripe", "StripeDark", "Trim"])
    w = spec["wheels"]
    WR, arch = w.get("r", 0.335), w.get("arch", 0.405)
    for i, wx in enumerate(w["x"]):
        # one cutter per side, so a low hood between the wheels is never cut through
        inner = max(0.25, w.get("track", 0.8) - 0.45)
        for side in (1, -1):
            c = cyl(f"cut{i}_{side}", arch, 1.6, (wx, side * (inner + 0.8), WR + 0.015), "Trim", verts=32)
            mod = body.modifiers.new("arch", 'BOOLEAN')
            mod.object = c; mod.operation = 'DIFFERENCE'; mod.solver = 'EXACT'
            set_active(body)
            bpy.ops.object.modifier_apply(modifier=mod.name)
            bpy.data.objects.remove(c)
        # dark wheel well
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=False, segments=28, radius1=arch - 0.005, radius2=arch - 0.005,
                              depth=2 * interp(ST, wx, 1) - 0.1)
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, 'X'))
        cap_z = min(interp(ST, x, 4) + min(0, interp(ST, x, 5)) for x in (wx + 0.4, wx, wx - 0.4)) - 0.035 - (WR + 0.015)
        for v in bm.verts:
            v.co.z = min(v.co.z, cap_z)   # never poke through the hood or fenders on low cars
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -0.12], context='VERTS')
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
        o = mesh_obj(f"WheelWell_{i}", bm, ["Trim"])
        o.location = (wx, 0, WR + 0.015)
        for side in (1, -1):
            arch_lip(f"ArchLip_{i}_{side}", wx, side, interp(ST, wx, 1) - 0.01, WR, arch,
                     spec.get("flare_mat", "Paint"), spec.get("flare", 0.02))
    return body

def arch_lip(name, wx, side, y, WR, arch, matname, out=0.02):
    bm = bmesh.new()
    segs = 20
    r_in, r_out = arch, arch + 0.04 + out
    t = 0.05
    y0 = side * y
    verts = []
    for i in range(segs + 1):
        a = math.radians(-8 + (196 * i / segs))
        ca, sa = math.cos(a), math.sin(a)
        ring = [(wx + ca * r_in, y0, WR + 0.015 + sa * r_in),
                (wx + ca * r_out, y0 + side * out, WR + 0.015 + sa * r_out),
                (wx + ca * r_out, y0 - side * t, WR + 0.015 + sa * r_out),
                (wx + ca * r_in, y0 - side * t, WR + 0.015 + sa * r_in)]
        verts.append([bm.verts.new(p) for p in ring])
    for i in range(segs):
        a, b = verts[i], verts[i + 1]
        for j in range(4):
            k = (j + 1) % 4
            bm.faces.new((a[j], a[k], b[k], b[j]))
    bm.faces.new(verts[0]); bm.faces.new(list(reversed(verts[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_obj(name, bm, [matname])

# ---------------------------------------------------------------- cabin
def build_cabin(spec):
    GH = spec["cabin"]
    tops, sides = spec["cabin_top"], spec["cabin_side"]
    bm = bmesh.new()
    R = [[bm.verts.new(p) for p in [(x, wb, zb), (x, wr, zr), (x, 0, zr + 0.02), (x, -wr, zr), (x, -wb, zb)]]
         for x, wb, zb, wr, zr in GH]
    faces = {}
    for s in range(len(GH) - 1):
        a, b = R[s], R[s + 1]
        for j in range(4):
            faces[(s, j)] = bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    if spec.get("cabin_cap_front", False):
        bm.faces.new(R[0])
    cap = None if spec.get("open") else bm.faces.new(list(reversed(R[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    def inset(region, thick):
        bmesh.ops.inset_region(bm, faces=region, thickness=thick, depth=-0.012, use_even_offset=True)
        for f in region:
            f.material_index = 1
    nseg = len(GH) - 1
    # top glass: contiguous runs
    s = 0
    while s < nseg:
        if tops[s] == 'g':
            e = s
            while e + 1 < nseg and tops[e + 1] == 'g':
                e += 1
            inset([faces[(k, j)] for k in range(s, e + 1) for j in (1, 2)], 0.05)
            s = e + 1
        else:
            s += 1
    for grp in sorted(set(g for g in sides if g)):
        segs = [k for k in range(nseg) if sides[k] == grp]
        for j in (0, 3):
            inset([faces[(k, j)] for k in segs], 0.04)
    if spec.get("cap_glass") and cap:
        cap.normal_update()
        inset([cap], 0.06)
    cab = mesh_obj("Cabin", bm, ["Paint", "Glass"])
    # pillars between side window groups
    for k in range(1, nseg):
        if sides[k] and sides[k - 1] and sides[k] != sides[k - 1]:
            x, wb, zb, wr, zr = GH[k]
            for side in (1, -1):
                ang = math.atan2(wb - wr, zr - zb)
                box(f"Pillar_{k}_{side}", (0.06, 0.02, (zr - zb) / math.cos(ang) - 0.04),
                    (x, side * ((wb + wr) / 2 + 0.012), (zb + zr) / 2), "Trim", rot=(side * ang, 0, 0))
    return cab

# ---------------------------------------------------------------- lamps
def front_x(spec):
    return spec["body"][0][0]

def rear_x(spec):
    return spec["body"][-1][0]

def headlights(spec):
    ST = spec["body"]
    fx = front_x(spec)
    w0 = ST[0][1]; zs0 = ST[0][3]; zt0 = ST[0][4]
    w1 = ST[1][1]; x1 = ST[1][0]; zt1 = ST[1][4]
    kind = spec.get("head", "angular")
    hz = zt0 - 0.07
    for side in (1, -1):
        if kind in ("angular", "slim", "square"):
            hh = {"angular": 0.09, "slim": 0.055, "square": 0.12}[kind]
            yi = w0 * (0.34 if kind != "square" else 0.45)
            face = [(fx + 0.017, yi, hz - hh * 0.55), (fx + 0.017, yi, hz + hh * 0.45),
                    (fx - 0.005, w0, zt0 + 0.005), (fx - 0.01, w0, hz - hh * 0.4)]
            if kind != "square":
                face += [(x1 - 0.03, w1 + 0.005, zt1 - 0.015), (x1 - 0.02, w1 + 0.005, zt1 - 0.015 - hh * 0.7)]
            back = [(p[0] - 0.07, p[1] * 0.93, p[2]) for p in face]
            pts = [(x, side * y, z) for x, y, z in face + back]
            cx = sum(p[0] for p in pts) / len(pts); cy = sum(p[1] for p in pts) / len(pts); cz = sum(p[2] for p in pts) / len(pts)
            bez = [(p[0] - 0.006, cy + (p[1] - cy) * 1.04, cz + (p[2] - cz) * (1.25 if kind == 'angular' else 1.12)) for p in pts]
            hull(f"HeadBezel_{side}", bez, "HeadBezel")
            hull(f"Headlight_{side}", pts, "HeadHousing")
            n = 2 if kind != "slim" else 3
            for k in range(n):
                yy = yi + (w0 - yi) * (0.3 + 0.45 * k / max(1, n - 1))
                r = min(0.04, hh * 0.4)
                cyl(f"ProjRing_{side}_{k}", r + 0.01, 0.02, (fx + 0.012, side * yy, hz), "Chrome", axis='X', verts=20)
                cyl(f"Projector_{side}_{k}", r, 0.024, (fx + 0.016, side * yy, hz), "HeadLens", axis='X', verts=20)
            box(f"Indicator_{side}", (0.012, (w0 - yi) * 0.4, 0.016), (fx + 0.018, side * (yi + 0.06), hz - hh * 0.62), "Indicator")
        elif kind == "tribar":
            # slim swept housing (S650-style) with three vertical LED bars at the outer corner
            hh = 0.095; yi = w0 * 0.34
            face = [(fx + 0.02, yi, hz - hh * 0.35), (fx + 0.02, yi, hz + hh * 0.55), (fx - 0.01, w0 + 0.005, zt0 + 0.008),
                    (fx - 0.03, w0, hz - hh * 0.6), (x1 - 0.06, w1 + 0.005, zt1 - 0.01), (x1 - 0.04, w1 + 0.005, zt1 - 0.01 - hh * 0.8)]
            back = [(p[0] - 0.08, p[1] * 0.93, p[2]) for p in face]
            pts = [(x, side * y, z) for x, y, z in face + back]
            hull(f"HeadBezel_{side}", [(p[0] - 0.006, p[1] * 1.01, p[2] + (0.012 if p[2] > hz else -0.012)) for p in pts], "HeadBezel")
            hull(f"Headlight_{side}", pts, "HeadHousing")
            for k in range(2):
                yy = yi + (w0 - yi) * (0.28 + 0.3 * k)
                cyl(f"ProjRing_{side}_{k}", 0.032, 0.02, (fx + 0.012 - 0.012 * k, side * yy, hz + 0.004), "Chrome", axis='X', verts=20)
                cyl(f"Projector_{side}_{k}", 0.024, 0.024, (fx + 0.016 - 0.012 * k, side * yy, hz + 0.004), "HeadLens", axis='X', verts=20)
            for k in range(3):
                yy = w0 * 0.86 + 0.028 * k
                box(f"DRL_{side}_{k}", (0.012, 0.012, 0.10), (fx - 0.045 - 0.018 * k, side * yy, hz - 0.005), "HeadLens", rot=(math.radians(-side * 8), 0, 0))
            box(f"Indicator_{side}", (0.012, (w0 - yi) * 0.5, 0.012), (fx + 0.012, side * (yi + (w0 - yi) * 0.45), hz - hh * 0.5), "Indicator")
        elif kind == "round":
            for k, yy in enumerate((w0 * 0.72,) if not spec.get("quad_round") else (w0 * 0.78, w0 * 0.56)):
                cyl(f"HeadBezel_{side}_{k}", 0.085, 0.04, (fx + 0.005, side * yy, hz), "Chrome", axis='X', verts=24)
                cyl(f"Projector_{side}_{k}", 0.07, 0.045, (fx + 0.01, side * yy, hz), "HeadLens", axis='X', verts=24)
            box(f"Indicator_{side}", (0.02, 0.10, 0.03), (fx + 0.01, side * w0 * 0.75, hz - 0.12), "Indicator")
        box(f"SideMarker_{side}", (0.07, 0.01, 0.02), (spec["wheels"]["x"][0] - 0.33, side * (interp(ST, spec["wheels"]["x"][0] - 0.33, 1) + 0.004), interp(ST, spec["wheels"]["x"][0], 3) - 0.08), "Indicator")

def grille(spec):
    ST = spec["body"]
    fx = front_x(spec); w0 = ST[0][1]; zt0 = ST[0][4]; zb0 = ST[0][2]
    kind = spec.get("grille", "slot")
    hz = zt0 - 0.07
    if kind == "pony":
        return pony_grille(spec)
    if kind == "slot":
        slab("Grille", fx - 0.06, fx + 0.02, -w0 * 0.3, w0 * 0.3, hz - 0.035, hz + 0.04, "Trim")
        for k in range(4):
            box(f"GrilleBar_{k}", (0.01, w0 * 0.58, 0.007), (fx + 0.022, 0, hz - 0.025 + k * 0.018), "Chrome")
    elif kind in ("wide", "big"):
        h = 0.10 if kind == "wide" else 0.22
        yw = w0 * (0.32 if kind == "wide" else 0.55)
        slab("Grille", fx - 0.06, fx + 0.025, -yw, yw, hz - h, hz + 0.03, "Trim")
        for k in range(int(h / 0.025)):
            box(f"GrilleBar_{k}", (0.012, yw * 2 - 0.02, 0.01), (fx + 0.028, 0, hz - h + 0.02 + k * 0.025), "Chrome")
        if kind == "big":
            for k in range(-2, 3):
                box(f"GrilleV_{k}", (0.012, 0.01, h), (fx + 0.03, k * yw / 2.5, hz - h / 2 + 0.015), "Chrome")

def pony_grille(spec):
    """Big trapezoid mouth with honeycomb-style mesh, two 'nostril' openings, pony emblem."""
    ST = spec["body"]
    fx = front_x(spec); w0 = ST[0][1]; zt0 = ST[0][4]; zb0 = ST[0][2]
    top, bot = zt0 - 0.07, zb0 + 0.17
    tw, bw = w0 * 0.62, w0 * 0.74
    pts = []
    for sy in (1, -1):
        pts += [(fx + 0.03, sy * tw, top), (fx + 0.035, sy * bw, bot), (fx - 0.06, sy * tw, top), (fx - 0.06, sy * bw, bot)]
    hull("Grille", pts, "Trim")
    rows = int((top - bot) / 0.03)
    for k in range(rows):
        z = bot + 0.015 + k * 0.03
        t = (z - bot) / (top - bot)
        hw = bw + (tw - bw) * t - 0.02
        box(f"GrilleMesh_{k}", (0.008, hw * 2, 0.006), (fx + 0.04, 0, z), "Carbon")
    for j in range(-9, 10):
        box(f"GrilleMeshV_{j}", (0.008, 0.006, top - bot - 0.02), (fx + 0.041, j * tw / 9.5, (top + bot) / 2), "Carbon")
    for side in (1, -1):   # Dark Horse 'nostrils' at the grille corners
        slab(f"Nostril_{side}", fx + 0.02, fx + 0.046, side * (tw - 0.13), side * (tw - 0.02), top - 0.075, top - 0.02, "HeadBezel")
    # pony emblem: running horse silhouette, extruded
    P = [(-0.10, 0.00), (-0.07, 0.03), (-0.03, 0.035), (0.02, 0.04), (0.05, 0.06), (0.07, 0.09), (0.09, 0.10), (0.11, 0.095), (0.10, 0.075),
         (0.085, 0.06), (0.075, 0.03), (0.06, 0.005), (0.08, -0.03), (0.10, -0.06), (0.085, -0.065), (0.05, -0.02), (0.02, -0.01), (-0.03, -0.015),
         (-0.06, -0.05), (-0.09, -0.07), (-0.10, -0.06), (-0.08, -0.03), (-0.11, 0.02), (-0.14, 0.04), (-0.12, 0.005)]
    bm = bmesh.new()
    sc = 0.55
    f0 = [bm.verts.new((fx + 0.052, y * sc, (top + bot) / 2 + z * sc)) for y, z in P]
    f1 = [bm.verts.new((fx + 0.062, y * sc, (top + bot) / 2 + z * sc)) for y, z in P]
    n = len(P)
    bm.faces.new(f1); bm.faces.new(list(reversed(f0)))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((f0[i], f0[j], f1[j], f1[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh_obj("PonyBadge", bm, ["Chrome"])

def bumper(spec):
    ST = spec["body"]
    fx = front_x(spec); w0 = ST[0][1]; zb0 = ST[0][2]
    top = spec.get("bumper_top", zb0 + min(0.36, (ST[0][4] - zb0) * 0.55))
    bp = []
    for sy in (1, -1):
        bp += [(fx + 0.055, sy * (w0 - 0.04), zb0 - 0.01), (fx + 0.06, sy * (w0 - 0.08), top - 0.04),
               (fx + 0.03, sy * (w0 + 0.03), top), (fx + 0.02, sy * (w0 + 0.05), zb0 + 0.01),
               (fx - 0.14, sy * (w0 + 0.07), zb0 - 0.01), (fx - 0.14, sy * (w0 + 0.07), top + 0.005)]
    hull("FrontBumper", bp, spec.get("bumper_mat", "Paint"))
    kind = spec.get("intake", "big")
    if kind != "none":
        iw = w0 * (0.6 if kind == "big" else 0.38)
        ih = (top - zb0) * (0.62 if kind == "big" else 0.35)
        z0 = zb0 + 0.05
        ip = []
        for sy in (1, -1):
            ip += [(fx + 0.066, sy * iw * 0.92, z0 + ih), (fx + 0.066, sy * iw, z0), (fx - 0.01, sy * iw * 0.92, z0 + ih), (fx - 0.01, sy * iw, z0)]
        hull("Intake", ip, "Trim")
        for k in range(int(ih / 0.03)):
            box(f"IntakeBar_{k}", (0.01, iw * 1.8, 0.007), (fx + 0.07, 0, z0 + 0.015 + k * 0.03), "Chrome" if kind == "big" else "Disc")
        if kind == "big":
            for side in (1, -1):
                slab(f"BrakeDuct_{side}", fx - 0.01, fx + 0.066, side * (iw + 0.08), side * (iw + 0.18), z0, z0 + ih * 0.8, "Trim")
    # rear bumper
    rx = rear_x(spec); wr = ST[-1][1]; zbr = ST[-1][2]
    rb = []
    for sy in (1, -1):
        rb += [(rx - 0.05, sy * (wr - 0.03), zbr - 0.06), (rx - 0.055, sy * (wr - 0.05), zbr + 0.22),
               (rx + 0.14, sy * (wr + 0.07), zbr - 0.06), (rx + 0.14, sy * (wr + 0.07), zbr + 0.23),
               (rx - 0.02, sy * (wr + 0.05), zbr - 0.06)]
    hull("RearBumper", rb, spec.get("bumper_mat", "Paint"))
    slab("RearBumperLower", rx - 0.06, rx + 0.05, -wr * 0.8, wr * 0.8, zbr - 0.08, zbr - 0.03, "Trim")

def taillights(spec):
    ST = spec["body"]
    rx = rear_x(spec); wr = ST[-1][1]; zsr = ST[-1][3]; zbr = ST[-1][2]; ztr = ST[-1][4]
    kind = spec.get("tail", "bar")
    tz = (zsr + ztr) / 2 - 0.02
    if kind == "round4":
        for side in (1, -1):
            for k, yy in enumerate((wr * 0.55, wr * 0.82)):
                cyl(f"TailRing_{side}_{k}", 0.098, 0.03, (rx - 0.005, side * yy, tz), "Chrome", axis='X')
                cyl(f"TailLens_{side}_{k}", 0.085, 0.034, (rx - 0.008, side * yy, tz), "TailLens", axis='X')
                cyl(f"TailInner_{side}_{k}", 0.035, 0.036, (rx - 0.01, side * yy, tz), "Trim", axis='X', verts=16)
    elif kind == "bar":
        slab("TailBar", rx - 0.03, rx + 0.02, -wr * 0.97, wr * 0.97, tz - 0.05, tz + 0.05, "HeadBezel")
        for side in (1, -1):
            slab(f"TailLens_{side}", rx - 0.035, rx, side * wr * 0.55, side * wr * 0.96, tz - 0.04, tz + 0.04, "TailLens")
        slab("TailLens_mid", rx - 0.033, rx, -wr * 0.5, wr * 0.5, tz - 0.012, tz + 0.012, "TailLens")
    elif kind == "tribar":
        slab("TailPanel", rx - 0.012, rx + 0.035, -wr * 0.97, wr * 0.97, tz - 0.075, tz + 0.06, "HeadBezel")
        for side in (1, -1):
            for k in range(3):
                yy = wr * (0.62 + 0.115 * k)
                box(f"TailLens_{side}_{k}", (0.03, 0.05, 0.12), (rx - 0.012, side * yy, tz - 0.008), "TailLens", rot=(math.radians(side * 10), 0, 0))
            slab(f"TailEdge_{side}", rx - 0.02, rx + 0.01, side * wr * 0.55, side * wr * 0.57, tz - 0.07, tz + 0.055, "Chrome")
        slab("TailLens_mid", rx - 0.02, rx + 0.01, -wr * 0.5, wr * 0.5, tz + 0.035, tz + 0.045, "TailLens")
    elif kind == "slim":
        for side in (1, -1):
            slab(f"TailLens_{side}", rx - 0.03, rx + 0.02, side * wr * 0.5, side * wr * 0.98, tz - 0.025, tz + 0.03, "TailLens")
    elif kind == "vertical":
        for side in (1, -1):
            slab(f"TailLens_{side}", rx - 0.03, rx + 0.03, side * wr * 0.82, side * wr * 0.99, zbr + 0.25, ztr - 0.03, "TailLens")
    for side in (1, -1):
        box(f"Reverse_{side}", (0.02, 0.10, 0.03), (rx - 0.02, side * wr * 0.4, tz - 0.09), "HeadLens")
    slab("PlateRecess", rx - 0.03, rx + 0.02, -0.18, 0.18, zbr + 0.12, zbr + 0.26, "Trim")
    # exhaust
    ex = spec.get("exhaust", "single")
    pts = {"single": [-0.55], "dual": [-0.55, 0.55], "quad": [-0.62, -0.45, 0.45, 0.62], "quadwide": [-0.80, -0.64, 0.64, 0.80], "center": [-0.07, 0.07], "none": []}[ex]
    for k, yy in enumerate(pts):
        cyl(f"Exhaust_{k}", 0.05, 0.22, (rx - 0.02, yy * wr, zbr - 0.02), "Titanium", axis='X', verts=20)
        cyl(f"ExhaustIn_{k}", 0.038, 0.23, (rx - 0.02, yy * wr, zbr - 0.02), "Trim", axis='X', verts=20)

# ---------------------------------------------------------------- small details
def details(spec):
    ST, GH = spec["body"], spec["cabin"]
    fx = front_x(spec)
    wx0 = GH[0][0]  # windshield base
    # mirrors on the door at the windshield base
    for side in (1, -1):
        wy = interp(ST, wx0 - 0.15, 1)
        zt = interp(ST, wx0 - 0.15, 4)
        box(f"MirrorStalk_{side}", (0.06, 0.08, 0.03), (wx0 - 0.15, side * (wy - 0.03), zt + 0.06), "Trim")
        box(f"Mirror_{side}", (0.10, 0.13, 0.08), (wx0 - 0.17, side * (wy + 0.04), zt + 0.09), "Paint", bevel=0.015)
    # door seams + handles (2 or 4 doors)
    doors = spec.get("doors", 2)
    xs = [wx0 - 0.05, GH[0][0] - (GH[0][0] - GH[-1][0]) * (0.55 if doors == 2 else 0.42)]
    if doors == 4:
        xs.append(GH[0][0] - (GH[0][0] - GH[-1][0]) * 0.86)
    for side in (1, -1):
        for k, x in enumerate(xs):
            y = interp(ST, x, 1) + 0.004
            zb, zs = interp(ST, x, 2), interp(ST, x, 3)
            box(f"DoorSeam_{k}_{side}", (0.006, 0.006, zs - zb - 0.14), (x, side * y, (zb + zs) / 2 + 0.05), "Trim")
        for k in range(len(xs) - 1):
            x = xs[k + 1] + 0.18
            box(f"DoorHandle_{k}_{side}", (0.10, 0.012, 0.022), (x, side * (interp(ST, x, 1) + 0.006), interp(ST, x, 3) - 0.03), "Trim")
    # hood seams + wipers
    hx0 = fx - 0.05
    for side in (1, -1):
        w = interp(ST, hx0, 1) - 0.15
        hull(f"HoodSeam_{side}", [(hx0, side * w, interp(ST, hx0, 4) + 0.004), (hx0, side * (w + 0.006), interp(ST, hx0, 4) + 0.004),
                                  (wx0 + 0.04, side * w, interp(ST, wx0, 4) + 0.004), (wx0 + 0.04, side * (w + 0.006), interp(ST, wx0, 4) + 0.004),
                                  (hx0, side * w, interp(ST, hx0, 4) + 0.009), (hx0, side * (w + 0.006), interp(ST, hx0, 4) + 0.009),
                                  (wx0 + 0.04, side * w, interp(ST, wx0, 4) + 0.009), (wx0 + 0.04, side * (w + 0.006), interp(ST, wx0, 4) + 0.009)], "Trim")
    for k, yy in enumerate((0.25, -0.40)):
        box(f"Wiper_{k}", (0.02, 0.55, 0.012), (wx0 + 0.02, yy, interp(ST, wx0, 4) + 0.015), "Trim", rot=(0, 0, math.radians(-8)))

def interior(spec):
    ST, GH = spec["body"], spec["cabin"]
    x0, x1 = spec.get("interior_x", (GH[0][0], GH[-1][0]))
    zf = ST[0][2] + 0.2
    W = interp(ST, (x0 + x1) / 2, 1)
    belt = interp(ST, x0 - 0.2, 4)
    slab("Tub", x1 + 0.05, x0 - 0.05, -W + 0.06, W - 0.06, zf, zf + 0.1, "Interior")
    slab("Dash", x0 - 0.36, x0 - 0.02, -W + 0.1, W - 0.1, belt - 0.12, belt + 0.03, "Interior")
    dy = -0.38 if spec.get("rhd") else 0.38
    slab("Cluster", x0 - 0.40, x0 - 0.34, dy - 0.15, dy + 0.15, belt - 0.02, belt + 0.06, "Interior")
    for k in range(3):
        cyl(f"Gauge_{k}", 0.033, 0.01, (x0 - 0.405, dy - 0.08 + k * 0.08, belt + 0.02), "Gauge", axis='X', verts=16)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=False, segments=20, radius1=0.17, radius2=0.17, depth=0.03)
    o = mesh_obj("SteerRing", bm, ["Seat"])
    o.location = (x0 - 0.62, dy, belt - 0.04); o.rotation_euler = (0, math.radians(65), 0)
    box("SteerHub", (0.04, 0.12, 0.08), (x0 - 0.61, dy, belt - 0.04), "Seat", rot=(0, math.radians(-25), 0))
    slab("Console", x0 - 0.95, x0 - 0.35, -0.1, 0.1, zf + 0.1, zf + 0.3, "Interior")
    rows = [x0 - 1.05] + ([x0 - 1.85] if spec.get("doors", 2) == 4 or spec.get("rear_seats") else [])
    for r, sx in enumerate(rows):
        if sx - 0.3 < x1:
            continue
        for side in (1, -1):
            yy = side * 0.38
            hull(f"SeatBase_{r}_{side}", [(x, yy + d, z) for x in (sx, sx + 0.45) for d in (-0.24, 0.24) for z in (zf + 0.08, zf + 0.2)], "Seat")
            hull(f"SeatBack_{r}_{side}", [(sx, yy + d, zf + 0.15) for d in (-0.25, 0.25)] + [(sx - 0.15, yy + d, zf + 0.78) for d in (-0.2, 0.2)]
                 + [(sx - 0.08, yy + d, zf + 0.15) for d in (-0.25, 0.25)] + [(sx - 0.22, yy + d, zf + 0.76) for d in (-0.2, 0.2)], "Seat")
            box(f"SeatStripe_{r}_{side}", (0.02, 0.10, 0.5), (sx - 0.07, yy, zf + 0.47), "SeatAccent", rot=(0, math.radians(-13), 0))

# ---------------------------------------------------------------- wheels
def wheel(name, spec, wx, side):
    w = spec["wheels"]
    WR, track, width = w.get("r", 0.335), w.get("track", 0.79), w.get("width", 0.245)
    style = w.get("rim", "split5")
    rr = WR * 0.76    # rim radius
    parts = []
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=WR, radius2=WR, depth=width)
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces) == 2 and any(len(f.verts) > 4 for f in e.link_faces)],
                    offset=min(0.045, width * 0.18), segments=3, affect='EDGES', profile=0.6)
    parts.append(mesh_obj(name + "_Tire", bm, ["Tire"]))
    if style == "offroad":
        for k in range(18):
            a = k * 2 * math.pi / 18 + (0.08 if k % 2 else 0)
            bmb = bmesh.new()
            bmesh.ops.create_cube(bmb, size=1)
            bmesh.ops.scale(bmb, vec=(0.05, 0.09, width * 0.42), verts=bmb.verts)
            bmesh.ops.translate(bmb, verts=bmb.verts, vec=(WR + 0.005, 0, (width * 0.24) * (1 if k % 2 else -1)))
            bmesh.ops.rotate(bmb, verts=bmb.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(a, 3, 'Z'))
            parts.append(mesh_obj(f"{name}_Lug{k}", bmb, ["Tire"]))
    zf = width / 2 + 0.006   # outer face z (just proud of the tire)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=rr, radius2=rr, depth=0.03)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, zf - 0.02))
    parts.append(mesh_obj(name + "_RimBarrel", bm, ["Disc"]))
    bm = bmesh.new()
    o_r = [bm.verts.new((math.cos(i * math.pi / 16) * (rr + 0.012), math.sin(i * math.pi / 16) * (rr + 0.012), zf + 0.006)) for i in range(32)]
    i_r = [bm.verts.new((math.cos(i * math.pi / 16) * (rr - 0.018), math.sin(i * math.pi / 16) * (rr - 0.018), zf)) for i in range(32)]
    for i in range(32):
        j = (i + 1) % 32
        bm.faces.new((o_r[i], o_r[j], i_r[j], i_r[i]))
    parts.append(mesh_obj(name + "_LipFace", bm, ["Rim"]))
    def spoke(k, a, off, wid, z_in, z_out, r0=0.05):
        bm = bmesh.new()
        pts = [(r0, -wid), (rr, -wid * 1.05), (rr, wid * 1.05), (r0, wid)]
        top = [bm.verts.new((x, y + off * (0.15 + 0.85 * x / rr), z_in + (z_out - z_in) * (x / rr))) for x, y in pts]
        bot = [bm.verts.new((x, y + off * (0.15 + 0.85 * x / rr), z_in - 0.035)) for x, y in pts]
        bm.faces.new(top); bm.faces.new(list(reversed(bot)))
        for j in range(4):
            q = (j + 1) % 4
            bm.faces.new((top[j], bot[j], bot[q], top[q]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(a, 3, 'Z'))
        parts.append(mesh_obj(f"{name}_Spoke{k}_{off}", bm, ["Rim"]))
    if style == "split5":
        for k in range(5):
            for off in (-0.032, 0.032):
                spoke(k, k * 2 * math.pi / 5, off, 0.016, zf + 0.028, zf + 0.006)
    elif style == "six":
        for k in range(6):
            spoke(k, k * math.pi / 3, 0, 0.03, zf + 0.03, zf + 0.004)
    elif style == "turbine":
        for k in range(10):
            spoke(k, k * math.pi / 5, 0.03, 0.022, zf + 0.022, zf + 0.004)
    elif style == "mesh":
        for k in range(10):
            spoke(k, k * math.pi / 5, 0.05, 0.01, zf + 0.02, zf + 0.004)
            spoke(k + 10, k * math.pi / 5, -0.05, 0.01, zf + 0.02, zf + 0.004)
    elif style in ("steel", "offroad"):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=rr - 0.01, radius2=rr * 0.55, depth=0.04)
        bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, zf - 0.005))
        parts.append(mesh_obj(name + "_Dish", bm, ["Rim"]))
        for k in range(6 if style == "steel" else 8):
            a = k * 2 * math.pi / (6 if style == "steel" else 8)
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.028, radius2=0.028, depth=0.05)
            bmesh.ops.translate(bm, verts=bm.verts, vec=(math.cos(a) * rr * 0.62, math.sin(a) * rr * 0.62, zf + 0.005))
            parts.append(mesh_obj(f"{name}_Hole{k}", bm, ["Trim"]))
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.055, radius2=0.045, depth=0.04)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, zf + 0.02))
    parts.append(mesh_obj(name + "_Hub", bm, ["Rim"]))
    for k in range(5):
        a = k * 2 * math.pi / 5
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.009, radius2=0.009, depth=0.02)
        bmesh.ops.translate(bm, verts=bm.verts, vec=(math.cos(a) * 0.035, math.sin(a) * 0.035, zf + 0.043))
        parts.append(mesh_obj(f"{name}_Nut{k}", bm, ["Chrome"]))
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=28, radius1=rr * 0.72, radius2=rr * 0.72, depth=0.025)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, zf - 0.06))
    parts.append(mesh_obj(name + "_Disc", bm, ["Disc"]))
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=(0.07, 0.14, 0.05), verts=bm.verts)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(-rr * 0.55 if wx > 0 else rr * 0.55, 0.05, zf - 0.05))
    parts.append(mesh_obj(name + "_Caliper", bm, ["Caliper"]))
    wo = join(name, parts)
    wo.rotation_euler = (-side * math.pi / 2, 0, 0)
    wo.location = (wx, side * track, WR)
    smooth(wo, 40)
    return wo

# ---------------------------------------------------------------- extras
def extras(spec):
    ST, GH = spec["body"], spec["cabin"]
    ex = spec.get("extras", [])
    roofz = max(g[4] for g in GH)
    rx0, rx1 = GH[min(1, len(GH) - 1)][0], (GH[-2][0] if len(GH) > 3 else GH[-1][0])
    if "hoodduct" in ex:
        hx = front_x(spec) - 0.45
        hz = interp(ST, hx, 4) + interp(ST, hx, 5)
        slab("HoodDuct", hx - 0.18, hx + 0.18, -0.16, 0.16, hz, hz + 0.012, "Carbon")
    if "hoodscoop" in ex:
        hx = front_x(spec) - 0.75
        hz = interp(ST, hx, 4) + interp(ST, hx, 5)
        hull("HoodScoop", [(hx - 0.3, -0.24, hz - 0.01), (hx - 0.3, 0.24, hz - 0.01), (hx + 0.25, -0.2, hz - 0.01), (hx + 0.25, 0.2, hz - 0.01),
                           (hx - 0.3, -0.22, hz + 0.09), (hx - 0.3, 0.22, hz + 0.09), (hx + 0.2, -0.18, hz + 0.02), (hx + 0.2, 0.18, hz + 0.02)], "Paint")
        slab("HoodScoopMouth", hx - 0.31, hx - 0.295, -0.19, 0.19, hz + 0.01, hz + 0.075, "Trim")
    if "roofrack" in ex:
        for side in (1, -1):
            slab(f"RoofRail_{side}", rx1, rx0, side * 0.56, side * 0.6, roofz + 0.02, roofz + 0.06, "Trim")
        for k in range(3):
            x = rx1 + (rx0 - rx1) * (0.2 + 0.3 * k)
            slab(f"RoofBar_{k}", x - 0.02, x + 0.02, -0.6, 0.6, roofz + 0.06, roofz + 0.085, "Trim")
    if "lightbar" in ex:
        x = (rx0 + rx1) / 2 + 0.2
        slab("LightBarBase", x - 0.1, x + 0.1, -0.55, 0.55, roofz + 0.02, roofz + 0.05, "Trim")
        slab("SirenR", x - 0.09, x + 0.09, 0.02, 0.53, roofz + 0.05, roofz + 0.12, "SirenRed")
        slab("SirenB", x - 0.09, x + 0.09, -0.53, -0.02, roofz + 0.05, roofz + 0.12, "SirenBlue")
    if "taxisign" in ex:
        x = (rx0 + rx1) / 2
        hull("TaxiSign", [(x - 0.12, -0.3, roofz + 0.02), (x + 0.12, -0.3, roofz + 0.02), (x - 0.12, 0.3, roofz + 0.02), (x + 0.12, 0.3, roofz + 0.02),
                          (x - 0.08, -0.28, roofz + 0.16), (x + 0.08, -0.28, roofz + 0.16), (x - 0.08, 0.28, roofz + 0.16), (x + 0.08, 0.28, roofz + 0.16)], "Sign")
    if "pushbar" in ex:
        fx = front_x(spec); zb = ST[0][2]
        for side in (1, -1):
            slab(f"PushPost_{side}", fx + 0.1, fx + 0.16, side * 0.28, side * 0.34, zb, zb + 0.55, "Trim")
        slab("PushBarH", fx + 0.1, fx + 0.16, -0.45, 0.45, zb + 0.4, zb + 0.46, "Trim")
        slab("PushBarL", fx + 0.1, fx + 0.16, -0.45, 0.45, zb + 0.12, zb + 0.18, "Trim")
    if "bed" in ex:
        bx0, bx1 = spec["bed"]
        W = interp(ST, (bx0 + bx1) / 2, 1)
        zt = interp(ST, (bx0 + bx1) / 2, 4)
        zf = zt - 0.38
        slab("BedFloor", bx1 + 0.04, bx0 - 0.03, -W + 0.06, W - 0.06, zf, zt + 0.003, "Trim")
        for side in (1, -1):
            slab(f"BedRail_{side}", bx1, bx0, side * (W - 0.07), side * (W - 0.0), zt - 0.01, zt + 0.04, "Paint")
        slab("BedHead", bx0 - 0.05, bx0, -W, W, zf, zt + 0.04, "Paint")
        slab("Tailgate", bx1, bx1 + 0.05, -W, W, zf, zt + 0.04, "Paint")
    if "spare" in ex:
        rx = rear_x(spec); z = (ST[-1][2] + ST[-1][4]) / 2 + 0.05
        o = cyl("Spare", 0.34, 0.22, (rx - 0.12, 0, z), "Tire", axis='X', verts=24)
        cyl("SpareCover", 0.27, 0.23, (rx - 0.12, 0, z), "Paint", axis='X', verts=24)
    if "snorkel" in ex:
        x = GH[0][0] - 0.05
        slab("Snorkel", x - 0.06, x + 0.02, 0.86, 0.93, interp(ST, x, 3) - 0.2, max(g[4] for g in GH) - 0.05, "Trim")
    if "ladder" in ex:
        rx = rear_x(spec); z0 = ST[-1][2] + 0.25
        for k in range(5):
            slab(f"Ladder{k}", rx - 0.03, rx + 0.0, 0.6, 0.75, z0 + k * 0.15, z0 + k * 0.15 + 0.02, "Chrome")
    if "hoops" in ex:
        x = spec.get("interior_x", (0, -1))[1] + 0.35
        zt = interp(ST, x, 4)
        for side in (1, -1):
            for k in range(5):
                a0 = math.radians(k * 45); a1 = math.radians((k + 1) * 45)
                r = 0.2; cy = side * 0.38
                p0 = (cy + math.cos(a0) * r, zt + math.sin(a0) * r * 1.6)
                p1 = (cy + math.cos(a1) * r, zt + math.sin(a1) * r * 1.6)
                pts = [(x + dx, p[0] + dy, p[1] + dz) for p in (p0, p1) for dx in (-0.025, 0.025) for dy, dz in ((0, -0.02), (0, 0.02))]
                hull(f"Hoop_{side}_{k}", pts, "Chrome")
        slab("Tonneau", x - 0.55, x + 0.05, -0.75, 0.75, zt - 0.02, zt + 0.03, "Paint")
    if "hoodstripes" in ex:
        for side in (1, -1):
            pts = []
            for st in spec["body"][1:]:
                if st[0] < spec["cabin"][0][0]:
                    break
                pts.append(st)
            for i in range(len(pts) - 1):
                a, b = pts[i], pts[i + 1]
                za, zb_ = a[4] + a[5] * 0.85 + 0.003, b[4] + b[5] * 0.85 + 0.003
                hull(f"HoodStripe_{side}_{i}", [(a[0], side * 0.08, za), (a[0], side * 0.26, za - 0.004), (b[0], side * 0.08, zb_), (b[0], side * 0.26, zb_ - 0.004),
                                                (a[0], side * 0.08, za + 0.004), (a[0], side * 0.26, za), (b[0], side * 0.08, zb_ + 0.004), (b[0], side * 0.26, zb_)], "Stripe")
    if "cargobox" in ex:
        bx0 = spec["cargo_x"]
        rx = rear_x(spec)
        W = interp(ST, (bx0 + rx) / 2, 1) + 0.04
        zb = interp(ST, (bx0 + rx) / 2, 4) - 0.02
        top = spec.get("cargo_top", 2.65)
        hull("CargoBox", [(x, y, z) for x in (bx0, rx - 0.03) for y in (-W, W) for z in (zb, top)], "Accent")
        slab("CargoRoofTrim", rx - 0.04, bx0 + 0.02, -W - 0.01, W + 0.01, top - 0.04, top + 0.01, "Trim")
        slab("CargoDoorL", rx - 0.05, rx - 0.025, -W + 0.05, -0.01, zb + 0.08, top - 0.08, "Paint")
        slab("CargoDoorR", rx - 0.05, rx - 0.025, 0.01, W - 0.05, zb + 0.08, top - 0.08, "Paint")
        for side in (1, -1):
            slab(f"CargoStripe_{side}", rx + 0.1, bx0 - 0.1, side * W, side * (W + 0.008), zb + 0.5, zb + 0.75, "Stripe")
    if "powerdome" in ex:
        # raised centre bulge running from the cowl forward, with two heat extractors either side
        hx0, hx1 = front_x(spec) - 0.45, GH[0][0] + 0.06
        pts = []
        for x, hw in ((hx0, 0.16), (hx1, 0.30)):
            z = interp(ST, x, 4) + interp(ST, x, 5)
            pts += [(x, -hw - 0.07, z - 0.012), (x, hw + 0.07, z - 0.012), (x, -hw, z + (0.012 if x == hx0 else 0.035)), (x, hw, z + (0.012 if x == hx0 else 0.035))]
        hull("PowerDome", pts, "Paint")
        if "extractors" in ex:
            for side in (1, -1):
                x = (hx0 + hx1) / 2 + 0.06
                z = interp(ST, x, 4) + interp(ST, x, 5)
                hull(f"Extractor_{side}", [(x + dx, side * yy, z + dz) for dx in (-0.17, 0.17) for yy in (0.40, 0.60) for dz in (-0.01, 0.012)], "HeadBezel")
                for k in range(6):
                    box(f"ExtractorFin_{side}_{k}", (0.012, 0.19, 0.02), (x - 0.14 + k * 0.056, side * 0.50, z + 0.014), "Carbon")
    if "splitter" in ex:
        fx = front_x(spec); zb0 = ST[0][2]
        slab("Splitter", fx - 0.25, fx + 0.12, -ST[0][1] - 0.02, ST[0][1] + 0.02, zb0 - 0.05, zb0 - 0.03, "Carbon")
        for side in (1, -1):
            slab(f"SplitterFence_{side}", fx - 0.05, fx + 0.12, side * (ST[0][1] - 0.04), side * (ST[0][1] - 0.02), zb0 - 0.05, zb0 + 0.03, "Carbon")
    if "rockers" in ex:
        w = spec["wheels"]
        x0, x1 = w["x"][1] + 0.45, w["x"][0] - 0.45
        for side in (1, -1):
            y = interp(ST, (x0 + x1) / 2, 1)
            slab(f"Rocker_{side}", x0, x1, side * (y - 0.03), side * (y + 0.03), ST[3][2] - 0.02, ST[3][2] + 0.06, "Carbon")
    if "diffuser" in ex:
        rx = rear_x(spec); zbr = ST[-1][2]; wr = ST[-1][1]
        slab("Diffuser", rx - 0.25, rx + 0.08, -wr * 0.55, wr * 0.55, zbr - 0.1, zbr - 0.07, "Carbon")
        for k in range(7):
            slab(f"DiffuserFin_{k}", rx - 0.2, rx + 0.08, (-0.5 + k / 6) * wr * 1.0 - 0.006, (-0.5 + k / 6) * wr * 1.0 + 0.006, zbr - 0.1, zbr - 0.06, "Carbon")
    if "fendervent" in ex:
        wx = spec["wheels"]["x"][0] - 0.55
        for side in (1, -1):
            y = interp(ST, wx, 1) + 0.004
            zs = interp(ST, wx, 3)
            slab(f"FenderVent_{side}", wx - 0.12, wx + 0.12, side * (y - 0.01), side * (y + 0.006), zs - 0.16, zs - 0.08, "HeadBezel")
            box(f"FenderVentBar_{side}", (0.22, 0.012, 0.012), (wx, side * (y + 0.008), zs - 0.12), "Chrome")
    if "eyesockets" in ex:
        fx = front_x(spec); w0 = ST[0][1]; zt0 = ST[0][4]; zb0 = ST[0][2]
        for side in (1, -1):
            pts = [(fx + 0.02, side * w0 * 0.55, zt0 - 0.02), (fx + 0.02, side * w0 * 0.97, zt0 - 0.02), (fx + 0.03, side * w0 * 0.80, zb0 + 0.06),
                   (fx - 0.12, side * w0 * 0.55, zt0 + 0.0), (fx - 0.12, side * (w0 + 0.02), zt0), (fx - 0.10, side * w0 * 0.82, zb0 + 0.05)]
            hull(f"EyeSocket_{side}", pts, "HeadBezel")
    if "airbrake" in ex:
        rx = rear_x(spec)
        x = rx + 0.22; z = interp(ST, x, 4)
        W = interp(ST, x, 1) - 0.08
        box("Airbrake", (0.34, 2 * W, 0.03), (x, 0, z + 0.02), "Carbon", rot=(0, math.radians(-6), 0), bevel=0.006)
        slab("AirbrakeLip", x - 0.18, x - 0.16, -W, W, z + 0.02, z + 0.06, "Paint")
    if "buttress" in ex:
        x0, x1 = GH[-1][0] - 0.05, rear_x(spec) + 0.35
        for side in (1, -1):
            for x, (yy, z) in ((x0, (GH[-1][1] - 0.04, GH[-1][2] + 0.12)),):
                pass
            zr = interp(ST, x1, 4)
            hull(f"Buttress_{side}", [(x0, side * (GH[-1][3] + 0.02), GH[-1][4] - 0.03), (x0, side * (GH[-1][3] + 0.1), GH[-1][4] - 0.03),
                                      (x1, side * (interp(ST, x1, 1) - 0.12), zr), (x1, side * (interp(ST, x1, 1) - 0.04), zr),
                                      (x0, side * (GH[-1][3] + 0.02), GH[-1][4] - 0.06), (x0, side * (GH[-1][3] + 0.1), GH[-1][4] - 0.06),
                                      (x1, side * (interp(ST, x1, 1) - 0.12), zr - 0.02), (x1, side * (interp(ST, x1, 1) - 0.04), zr - 0.02)], "Paint")
    if "wing" in ex:
        gt_wing(spec, "Wing", hidden=False)

def gt_wing(spec, name, hidden=True, coll=None):
    ST = spec["body"]
    rx = rear_x(spec) + 0.38
    deck = interp(ST, rx, 4)
    w = interp(ST, rx, 1) - 0.1
    h = spec.get("wing_h", 0.27)
    parts = []
    bm = bmesh.new()
    prof = [(0.0, 0.0), (0.06, 0.03), (0.18, 0.035), (0.30, 0.015), (0.32, 0.0), (0.18, 0.005), (0.06, -0.01)]
    L = [bm.verts.new((-px, w, pz)) for px, pz in prof]
    R = [bm.verts.new((-px, -w, pz)) for px, pz in prof]
    for j in range(len(prof)):
        k = (j + 1) % len(prof)
        bm.faces.new((L[j], L[k], R[k], R[j]))
    bm.faces.new(L); bm.faces.new(list(reversed(R)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    blade = mesh_obj(name + "Blade", bm, ["Carbon"])
    blade.location = (rx + 0.08, 0, deck + h)
    blade.rotation_euler = (0, math.radians(-7), 0)
    parts.append(blade)
    for side in (1, -1):
        parts.append(box(f"{name}End_{side}", (0.36, 0.012, 0.16), (rx - 0.06, side * (w + 0.005), deck + h), "Carbon"))
        parts.append(box(f"{name}Up_{side}", (0.12, 0.02, h + 0.02), (rx - 0.02, side * w * 0.6, deck + h / 2), "Trim", rot=(0, math.radians(12), 0)))
    return join(name, parts)

def kit_parts(spec):
    kit = bpy.data.collections.new("Kit"); scene.collection.children.link(kit)
    def to_kit(o):
        for c in o.users_collection:
            c.objects.unlink(o)
        kit.objects.link(o)
        return o
    ST = spec["body"]; w = spec["wheels"]
    fx, rx = front_x(spec), rear_x(spec)
    to_kit(gt_wing(spec, "Kit_Spoiler_GTWing"))
    dx = rx + 0.08
    to_kit(box("Kit_Spoiler_Ducktail", (0.16, 2 * interp(ST, dx, 1) - 0.25, 0.05), (dx, 0, interp(ST, dx, 4) + 0.02), "Paint",
               rot=(0, math.radians(-12), 0), bevel=0.01))
    zb0 = ST[0][2]
    to_kit(box("Kit_FrontLip", (0.14, 2 * ST[0][1] + 0.06, 0.025), (fx + 0.02, 0, zb0 - 0.035), "Carbon", bevel=0.006))
    x0, x1 = w["x"][1] + w.get("arch", 0.4) + 0.06, w["x"][0] - w.get("arch", 0.4) - 0.06
    sk = []
    for side in (1, -1):
        y = interp(ST, (x0 + x1) / 2, 1)
        sk.append(box(f"Skirt_{side}", (x1 - x0, 0.07, 0.07), ((x0 + x1) / 2, side * y, ST[3][2] + 0.035), "Paint", bevel=0.012))
        sk.append(box(f"SkirtLine_{side}", (x1 - x0 - 0.06, 0.01, 0.014), ((x0 + x1) / 2, side * (y + 0.037), ST[3][2] + 0.055), "Stripe"))
    to_kit(join("Kit_SideSkirts", sk))
    zbr = ST[-1][2]
    dif = [box("DiffBase", (0.30, 2 * ST[-1][1] - 0.3, 0.03), (rx + 0.1, 0, zbr - 0.09), "Carbon", rot=(0, math.radians(14), 0))]
    for k in range(5):
        dif.append(box(f"DiffFin{k}", (0.30, 0.012, 0.09), (rx + 0.08, (-0.5 + 0.25 * k) * (2 * ST[-1][1] - 0.4), zbr - 0.11), "Carbon",
                       rot=(0, math.radians(14), 0)))
    to_kit(join("Kit_RearDiffuser", dif))
    L = (w["x"][0] - w["x"][1]) - 0.2
    yy = interp(ST, 0, 1) - 0.09
    zn = ST[3][2] - 0.02
    neon = [box("NeonL", (L, 0.03, 0.02), ((w["x"][0] + w["x"][1]) / 2, yy, zn), "Neon"),
            box("NeonR", (L, 0.03, 0.02), ((w["x"][0] + w["x"][1]) / 2, -yy, zn), "Neon"),
            box("NeonF", (0.03, 1.2, 0.02), (w["x"][0] + 0.62, 0, zn), "Neon"),
            box("NeonB", (0.03, 1.2, 0.02), (w["x"][1] - 0.62, 0, zn), "Neon")]
    to_kit(join("Kit_Neon", neon))
    ld = bpy.data.lights.new("NeonGlow", 'AREA'); ld.shape = 'RECTANGLE'; ld.size = L + 1; ld.size_y = 1.6
    ld.energy = 140; ld.color = (0.1, 0.35, 1.0)
    lo = bpy.data.objects.new("Kit_NeonGlow", ld); lo.location = (0, 0, zn - 0.02); lo.rotation_euler = (math.pi, 0, 0)
    kit.objects.link(lo)
    for o in kit.objects:
        if o.type == 'MESH':
            smooth(o, 32)
    return kit

# ---------------------------------------------------------------- build
def build(spec, out_blend):
    reset()
    materials(spec)
    body = build_body(spec)
    cab = build_cabin(spec)
    headlights(spec); grille(spec); bumper(spec); taillights(spec)
    details(spec); interior(spec); extras(spec)
    w = spec["wheels"]
    for name, wx, side in (("Wheel_FL", w["x"][0], 1), ("Wheel_FR", w["x"][0], -1), ("Wheel_RL", w["x"][1], 1), ("Wheel_RR", w["x"][1], -1)):
        wheel(name, spec, wx, side)
    if spec.get("kit", True):
        kit = kit_parts(spec)
    else:
        kit = bpy.data.collections.new("Kit"); scene.collection.children.link(kit)
    for o in list(scene.collection.objects):
        if o.type == 'MESH' and not o.name.startswith("Wheel_"):
            smooth(o, 32)
    for o in (body, cab):
        m = o.modifiers.new("crisp", 'BEVEL')
        m.width = 0.012; m.segments = 2; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(25)
        m.harden_normals = True
    os.makedirs(os.path.dirname(out_blend), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=out_blend)
    return out_blend
