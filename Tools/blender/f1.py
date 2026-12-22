"""An open-wheel grand prix car (original livery, no logos). Front faces +X, Z up, meters.
Run: bvenv/bin/python f1.py out.blend      then render.py / export_fbx.py as for the road cars.
Paint, Stripe and Accent are recolored per team in the game; Band is the tire compound color;
DrsFlap is its own object so the rear wing can open."""
import bpy, bmesh, math, sys
from mathutils import Vector, Matrix
import carlib as C
from carlib import mat, mesh_obj, box, cyl, hull, smooth, join, MATS

FX, RX = 1.62, -1.72          # axles

def ring(x, yc, w, z0, z1, n=20, p=2.6):
    """A rounded-box cross section."""
    out = []
    for i in range(n):
        a = 2 * math.pi * i / n
        c, s = math.cos(a), math.sin(a)
        out.append((x, yc + w * math.copysign(abs(c) ** (2 / p), c), (z0 + z1) / 2 + (z1 - z0) / 2 * math.copysign(abs(s) ** (2 / p), s)))
    return out

def loft(name, rings, mats, pick, caps=(None, None), ang=40):
    bm = bmesh.new()
    vs = [[bm.verts.new(q) for q in r] for r in rings]
    n = len(rings[0])
    for i in range(len(vs) - 1):
        for j in range(n):
            k = (j + 1) % n
            f = bm.faces.new((vs[i][j], vs[i][k], vs[i + 1][k], vs[i + 1][j])); f.material_index = pick(i, j)
    a = bm.faces.new(vs[0]); a.material_index = caps[0] or 0
    b = bm.faces.new(vs[-1]); b.material_index = caps[1] or 0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = mesh_obj(name, bm, mats); smooth(o, ang); return o

def tube(name, pts, r, m, n=8):
    bm = bmesh.new(); pts = [Vector(p) for p in pts]; rs = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        u = d.cross(Vector((0, 0, 1)));  u = u.normalized() if u.length > 1e-3 else Vector((0, 1, 0)); v = d.cross(u)
        rs.append([bm.verts.new(p + (u * math.cos(2 * math.pi * k / n) + v * math.sin(2 * math.pi * k / n)) * r) for k in range(n)])
    for a, b in zip(rs, rs[1:]):
        for k in range(n): bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    bm.faces.new(rs[0]); bm.faces.new(rs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = mesh_obj(name, bm, [m]); smooth(o, 50); return o

def wing(name, x0, span, z0, chord, thick, tilt, m, y0=0.0, camber=0.02, tip_up=0.0, steps=8):
    """An airfoil from y0 to span on both sides (leading edge at x0, going back), rising to the back by tilt."""
    prof = [(0, 0), (0.12, 0.55), (0.35, 0.8), (0.7, 0.55), (1, 0.05), (0.7, -0.35), (0.35, -0.5), (0.12, -0.4)]
    parts = []
    for side in ((1, -1) if y0 > 0 else (0,)):
        bm = bmesh.new(); rs = []
        for i in range(steps + 1):
            t = i / steps
            y = (-span + 2 * span * t) if side == 0 else side * (y0 + (span - y0) * t)
            up = tip_up * (abs(y) / span) ** 2
            r = []
            for u, h in prof:
                x = x0 - u * chord * math.cos(tilt)
                z = z0 + up + u * chord * math.sin(tilt) + h * thick - camber * math.sin(math.pi * u)
                r.append(bm.verts.new((x, y, z)))
            rs.append(r)
        for a, b in zip(rs, rs[1:]):
            for k in range(8): bm.faces.new((a[k], a[(k + 1) % 8], b[(k + 1) % 8], b[k]))
        bm.faces.new(rs[0]); bm.faces.new(rs[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        o = mesh_obj(f"{name}{side}", bm, [m]); smooth(o, 40); parts.append(o)
    return parts

def plate(name, y, pts, m, t=0.014):
    return hull(name, [(x, y + s * t / 2, z) for x, z in pts for s in (-1, 1)], m)

def wheel(name, x, side, r, w):
    parts = []
    def lathe(n, prof, m, seg=36):
        bm = bmesh.new(); rs = []
        for rad, z in prof: rs.append([bm.verts.new((rad * math.cos(2 * math.pi * k / seg), rad * math.sin(2 * math.pi * k / seg), z)) for k in range(seg)])
        for a, b in zip(rs, rs[1:]):
            for k in range(seg): bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
        return bm
    h = w / 2
    # a closed tire body; +z is the outside face
    prof = [(0.05, -h), (r * .66, -h), (r * .9, -h), (r * .97, -h * .86), (r, -h * .6), (r, h * .6), (r * .97, h * .86), (r * .9, h), (r * .66, h), (r * .64, h - .03), (0.05, h - .03)]
    bm = lathe("t", prof, "Tire"); bmesh.ops.holes_fill(bm, edges=bm.edges, sides=0); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    parts.append(mesh_obj(name + "T", bm, ["Tire"]))
    def disc(n, r0, r1, z0, z1, m, seg=36):
        bm = bmesh.new()
        a = [bm.verts.new((r0 * math.cos(2 * math.pi * k / seg), r0 * math.sin(2 * math.pi * k / seg), z0)) for k in range(seg)]
        b = [bm.verts.new((r1 * math.cos(2 * math.pi * k / seg), r1 * math.sin(2 * math.pi * k / seg), z1)) for k in range(seg)]
        for k in range(seg): bm.faces.new((a[k], b[k], b[(k + 1) % seg], a[(k + 1) % seg]))
        parts.append(mesh_obj(name + n, bm, [m]))
    disc("Band", r * .74, r * .84, h + .003, h + .003, "Band")
    disc("Rim", r * .18, r * .63, h - .012, h - .022, "Rim")
    disc("Cap", .001, r * .19, h + .03, h + .012, "Accent")
    for k in range(9):          # turbine blades
        bmb = bmesh.new(); bmesh.ops.create_cube(bmb, size=1)
        bmesh.ops.scale(bmb, vec=(r * .40, .016, .016), verts=bmb.verts)
        bmesh.ops.translate(bmb, verts=bmb.verts, vec=(r * .41, 0, h - .006))
        bmesh.ops.rotate(bmb, verts=bmb.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(k * 2 * math.pi / 9, 3, 'Z'))
        parts.append(mesh_obj(f"{name}B{k}", bmb, ["Trim"]))
    o = join(name, parts); smooth(o, 35)
    o.rotation_euler = (-math.pi / 2 if side > 0 else math.pi / 2, 0, 0)
    o.location = (x, side * (0.985 - h), r)
    return o

def build(out):
    C.reset()
    kit = bpy.data.collections.new("Kit"); C.scene.collection.children.link(kit)
    C.materials({"paint": "#D3202A", "stripe": "#F4F3EF", "accent": "#F2C14E", "paint_metal": 0.35, "wheels": {"rim_color": "#26272B"}})
    mat("Band", C.hex3("#E8332E"), rough=.5); mat("Helmet", C.hex3("#F2C14E"), rough=.15, coat=1); mat("Visor", (0.01, 0.012, 0.02), metal=.6, rough=.05)
    # ---- nose, tub: paint with a stripe down the top and dark lower edges
    st = [(2.56, .075, .205, .285), (2.50, .10, .19, .315), (2.2, .135, .20, .385), (1.8, .175, .20, .475), (1.4, .225, .185, .555), (1.0, .285, .15, .615), (.62, .335, .10, .645), (.45, .35, .09, .60), (-.2, .36, .08, .60), (-.5, .34, .08, .62), (-1.0, .27, .08, .56), (-1.5, .19, .09, .47), (-1.95, .12, .12, .38), (-2.22, .08, .2, .34)]
    def tub(i, j):
        if 4 <= j <= 5 and i < 7: return 1      # stripe along the top
        if 12 <= j <= 17: return 2
        return 0
    loft("Tub0", [ring(x, 0, w, a, b) for x, w, a, b in st], ["Paint", "Stripe", "Carbon"], tub, (0, 2))
    # cockpit: a dark opening with padded edges, the driver, the wheel
    loft("Cock", [ring(x, 0, w, .50, .655, 16) for x, w in ((.52, .12), (.45, .22), (.1, .255), (-.2, .25), (-.3, .2))], ["Trim"], lambda i, j: 0)
    for s in (1, -1): tube("Pad", [(.56, s * .13, .655), (.4, s * .27, .675), (.05, s * .31, .685), (-.25, s * .29, .70), (-.36, s * .2, .73)], .042, "Paint")
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, radius=.142, location=(-.02, 0, .77)); h = bpy.context.active_object; h.name = "Lid"; h.scale = (1.12, .95, 1.0); h.data.materials.append(MATS["Helmet"]); smooth(h, 60)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, radius=.1445, location=(-.008, 0, .768)); v = bpy.context.active_object; v.name = "Vis"; v.scale = (1.12, .95, 1.0)
    bm = bmesh.new(); bm.from_mesh(v.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not (f.calc_center_median().x > .045 and -.035 < f.calc_center_median().z < .06)], context='FACES'); bm.to_mesh(v.data); bm.free(); v.data.materials.append(MATS["Visor"]); smooth(v, 60)
    for s in (1, -1): tube("Arm", [(-.1, s * .19, .60), (.18, s * .2, .60), (.34, s * .1, .655)], .045, "Accent")
    box("SWheel", (.03, .26, .13), (.38, 0, .665), "Carbon", (0, -.35, 0), .012)
    # airbox, engine cover, fin
    ab = [(-.28, .125, .74, .985), (-.36, .15, .60, 1.0), (-.7, .165, .5, .955), (-1.1, .125, .4, .82), (-1.5, .08, .33, .66), (-1.95, .04, .28, .5)]
    loft("Airbox", [ring(x, 0, w, a, b, 20, 2.3) for x, w, a, b in ab], ["Paint", "Stripe", "Trim"], lambda i, j: 1 if 4 <= j <= 5 else 0, (2, 0))
    plate("Fin", 0, [(-1.0, .8), (-1.35, .87), (-2.0, .80), (-2.0, .46), (-1.4, .6)], "Paint", .012)
    box("TCam", (.13, .1, .035), (-.42, 0, 1.03), "Accent", bevel=.01)
    # sidepods with inlets and an undercut
    for s in (1, -1):
        sp = [(.42, .50, .17, .37, .585), (.34, .52, .215, .33, .60), (-.1, .53, .24, .20, .60), (-.6, .49, .22, .14, .55), (-1.1, .38, .17, .12, .42), (-1.55, .25, .1, .12, .30), (-1.8, .17, .06, .12, .24)]
        def pod(i, j, s=s):
            return 1 if (j in (1, 2) if s > 0 else j in (7, 8)) and i < 5 else 2 if 12 <= j <= 17 else 0
        loft("Pod", [ring(x, s * y, w, a, b, 20, 3.2) for x, y, w, a, b in sp], ["Paint", "Accent", "Carbon", "Trim"], pod, (3, 0))
        box("Mirror", (.05, .17, .07), (.62, s * .52, .72), "Paint", (0, 0, 0), .015); tube("MStay", [(.6, s * .33, .60), (.62, s * .47, .70)], .012, "Carbon", 6)
        # floor edge fences
        for k in range(3): plate("Fence", s * (.52 + .1 * k), [(.62, .08), (.6, .25), (.25, .24), (.2, .08)], "Carbon", .01)
    hull("Floor", [(x, s * y, z) for x, y in ((.75, .3), (.6, .72), (-1.0, .75), (-1.25, .52), (-2.2, .45)) for s in (1, -1) for z in (.05, .075)], "Carbon")
    hull("Diff", [(x, s * .44, z) for x, z in ((-1.6, .06), (-2.3, .16), (-2.3, .26), (-1.6, .1)) for s in (1, -1)], "Carbon")
    # front wing: main plane and three flaps, end plates
    wing("FWa", 2.72, .94, .085, .30, .022, .10, "Carbon", 0, .02, .02, 12)
    for k, (x, z, c, t, m) in enumerate(((2.50, .135, .20, .28, "Paint"), (2.35, .20, .17, .42, "Paint"), (2.22, .275, .13, .55, "Accent"))):
        wing(f"FW{k}", x, .94, z, c, .014, t, m, .16, .012, -.015 * k, 6)
    for s in (1, -1):
        plate("FEnd", s * .945, [(2.76, .07), (2.70, .22), (2.10, .33), (2.05, .07)], "Paint", .016)
        plate("FCan", s * .985, [(2.6, .07), (2.5, .10), (2.1, .10), (2.1, .07)], "Carbon", .08)
        plate("Pyl", s * .07, [(2.62, .09), (2.55, .24), (2.4, .24), (2.42, .09)], "Paint", .012)
    # rear wing
    wing("RWm", -2.02, .50, .83, .30, .03, .16, "Carbon", 0, .035, .015, 8)
    fl = wing("DrsFlap", -2.30, .485, .905, .19, .018, .75, "Accent", 0, .015, .01, 8)[0]; fl.name = "DrsFlap"
    wing("RWb", -2.05, .40, .36, .16, .02, .3, "Carbon", 0, .02, 0, 4)
    for s in (1, -1): plate("REnd", s * .505, [(-1.95, .62), (-1.95, .95), (-2.05, 1.05), (-2.48, 1.06), (-2.48, .72), (-2.36, .30), (-2.15, .28)], "Paint", .016)
    for s in (1, -1): plate("RPyl", s * .06, [(-2.05, .30), (-2.12, .86), (-2.24, .86), (-2.2, .30)], "Carbon", .014)
    box("RainBox", (.05, .10, .13), (-2.33, 0, .31), "Trim", bevel=.01); box("Rain", (.02, .075, .10), (-2.36, 0, .31), "TailLens")
    cyl("Exh", .055, .22, (-2.28, 0, .455), "Titanium", 'X', 18)
    # halo
    pts = []
    for k in range(17):
        a = math.pi * (k / 16 - .5); pts.append((-.16 + .56 * math.cos(a), .275 * math.sin(a) * (1 if abs(math.sin(a)) < 1 else 1), .895 - .035 * abs(math.sin(a)) ** 3))
    pts = [(-.42, -.24, .74)] + pts + [(-.42, .24, .74)]
    tube("Halo", pts, .029, "Carbon", 10)
    tube("HaloP", [(.70, 0, .64), (.52, 0, .78), (.40, 0, .885)], .026, "Carbon", 10)
    # suspension
    for x, inx, y0, zz in ((FX, 1.35, .2, (.24, .50)), (RX, -1.45, .18, (.2, .42))):
        for s in (1, -1):
            for z in zz:
                for d in (-.22, .24): tube("Susp", [(x + d, s * y0, z + .02), (x, s * .72, .26 if z < .3 else .46)], .013, "Carbon", 6)
            tube("Push", [(x + .05, s * y0, .5), (x, s * .7, .24)], .014, "Carbon", 6)
            cyl("Hub", .15, .10, (x, s * .69, .36), "Carbon", 'Y', 20)
            if x > 0: plate("Duct", s * .665, [(x + .17, .26), (x + .15, .5), (x - .16, .52), (x - .16, .24)], "Carbon", .03)
    wheel("Wheel_FL", FX, 1, .36, .30); wheel("Wheel_FR", FX, -1, .36, .30)
    wheel("Wheel_RL", RX, 1, .36, .38); wheel("Wheel_RR", RX, -1, .36, .38)
    bpy.ops.wm.save_as_mainfile(filepath=out)

if __name__ == "__main__":
    build(sys.argv[1])
