"""Vic's four knives, built with the gun tools (gunlib). Millimetres, side view: x = toward the tip, z = up, the edge
faces down. The hand holds the handle at the origin.
Run: python knives.py <out dir> [--fbx <dir>] [--render] [names]"""
import bpy, bmesh, math, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gunlib as G
from gunlib import prof, pin, rod, bar, box, strip, _add
G.MATERIALS.update({"Steel": ("#C4C7CB", 1.0, 0.24, "metal"), "Edge": ("#E3E5E8", 1.0, 0.12, None), "Black": ("#26272A", 0.7, 0.42, "metal"), "G10": ("#2B2E33", 0.0, 0.62, "polymer"), "Bone": ("#8A5A34", 0.0, 0.4, "wood")})

def blade(spine, edge, t, m="Steel", grind=0.55, shine=0.13):
    """Lofted from matching points along the spine and the edge: flat sides, a hollow grind, a bright sharpened edge."""
    bm = bmesh.new(); bright = bmesh.new(); rows = []; ends = []
    for (sx, sz), (ex, ez) in zip(spine, edge):
        def at(k): return ex + (sx - ex) * k, ez + (sz - ez) * k
        long = math.hypot(sx - ex, sz - ez); g, h = at(grind), at(min(shine, 0.5 * grind)); k = min(1, long / 9)
        rows.append([bm.verts.new((sx, y, sz)) for y in (-t / 2 * k, t / 2 * k)] + [bm.verts.new((g[0], y, g[1])) for y in (t / 2 * k, -t / 2 * k)] + [bm.verts.new((h[0], y, h[1])) for y in (t * 0.13 * k, -t * 0.13 * k)])
        ends.append([bright.verts.new((h[0], y, h[1])) for y in (t * 0.13 * k, -t * 0.13 * k)] + [bright.verts.new((ex, 0, ez))])
    for a, b in zip(rows, rows[1:]):
        for i, j in ((0, 1), (1, 2), (2, 4), (5, 3), (3, 0)): bm.faces.new((a[i], a[j], b[j], b[i]))
    bm.faces.new([rows[0][i] for i in (0, 1, 2, 4, 5, 3)])
    for a, b in zip(ends, ends[1:]):
        for i, j in ((0, 2), (2, 1)): bright.faces.new((a[i], a[j], b[j], b[i]))
    for q in (bm, bright): bmesh.ops.remove_doubles(q, verts=q.verts, dist=0.02)
    _add(bm, m, 0, smooth=28); _add(bright, "Edge", 0, smooth=20)

def curve(p, n=16):
    """Smooth line through points (Catmull-Rom), n pieces per stretch."""
    q = [p[0]] + list(p) + [p[-1]]; out = []
    for i in range(1, len(q) - 2):
        for k in range(n):
            t = k / n; out.append(tuple(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3) for a, b, c, d in zip(q[i - 1], q[i], q[i + 1], q[i + 2])))
    return out + [tuple(p[-1])]

def folding():
    blade(curve([(50, 8), (92, 10), (116, 6), (142, -4)]), curve([(56, -12), (92, -13.5), (122, -11), (142, -4)]), 3.2)
    for y in (-5.2, 5.2):
        prof([(-58, -8, 7), (-54, 11, 9), (-10, 10, 20), (40, 12, 9), (60, 9, 9), (60, -9, 9), (34, -11, 12), (12, -8, 16), (-14, -13, 18), (-46, -13, 10)], 3.6, "G10", 0, 1.1, y=y)
        for x, z in ((-46, 0), (-8, 1), (30, 0)): pin(x, z, 1.0, 2.6, "Worn", y=y + (2 if y > 0 else -2))
    for y in (-2.9, 2.9): prof([(-56, -7, 6), (-52, 10, 8), (-10, 9, 18), (40, 11, 8), (58, 8, 8), (58, -8, 8), (34, -10, 10), (12, -7, 14), (-14, -12, 16), (-46, -12, 9)], 1.2, "Steel", 0, 0.2, y=y)
    pin(50, 0, 15.4, 5.2, "Worn"); pin(50, 0, 15.9, 2.2, "Dark"); rod((66, -5, 3), (66, 5, 3), 2.2, "Worn")
    prof([(-52, 7), (-4, 8), (-4, 4.5), (-46, 3.5), (-52, 3.5)], 1.2, "Worn", 1.5, 0.3, y=9.0); box(-54, -48, 3, 8, 3, "Worn", 0.3, y=8.0)

def hunting():
    blade(curve([(62, 9), (130, 10), (176, 8), (214, 5)]), curve([(62, -15), (120, -17), (180, -15), (214, 5)]), 4.4, grind=0.6)
    prof([(56, -20, 4), (63, -20, 3), (63, 13, 3), (56, 13, 4)], 13, "Brass", 0, 2)
    prof([(56, 9, 3), (6, 12, 40), (-44, 11, 14), (-60, 15, 8), (-64, -6, 10), (-52, -17, 9), (-36, -12, 14), (-14, -14, 30), (18, -9, 26), (40, -14, 14), (56, -11, 3)], 21, "Bone", 0, 6.5, seg=4)
    for x in (-42, 2, 40): pin(x, 0, 21.4, 3, "Brass")
    prof([(56, 8), (-60, 13.6), (-62, 9), (56, 4)], 4.6, "Steel", 0, 0.3)

def karambit():
    blade(curve([(44, 10), (74, 13), (104, 4), (124, -20), (128, -40)]), curve([(46, -12), (68, -12), (88, -18), (106, -32), (128, -40)]), 3.6, "Black", 0.62)
    prof([(48, 11, 4), (10, 15, 26), (-30, 13, 24), (-52, 4, 10), (-50, -9, 8), (-34, -7, 12), (-20, -11, 9), (-6, -7, 9), (8, -11, 9), (22, -8, 9), (36, -15, 7), (50, -13, 4)], 15, "G10", 0, 4, seg=3)
    ring = [(-66 + 17 * math.cos(a * math.pi / 12), -4 + 17 * math.sin(a * math.pi / 12)) for a in range(25)]; strip(ring, 7, 7, "Black", 2, 1.6)
    for x, z in ((-34, 3), (4, 3), (36, 1)): pin(x, z, 15.4, 2.8, "Worn")

def machete():
    blade(curve([(64, 14), (200, 16), (340, 20), (430, 22), (470, 2)]), curve([(64, -18), (200, -24), (340, -38), (430, -36), (470, 2)]), 3.0, "Worn", 0.3, 0.09)
    prof([(66, 15, 4), (10, 14, 40), (-46, 16, 12), (-70, 10, 8), (-72, -18, 8), (-56, -24, 9), (-40, -13, 16), (0, -15, 30), (36, -12, 18), (56, -20, 7), (68, -19, 4)], 23, "WoodRed", 0, 7, seg=4)
    for x in (-44, 0, 44): pin(x, 0, 23.4, 4, "Brass")
    rod((-58, -12, -8), (-58, 12, -8), 3.4, "Dark")

NAMES = dict(folding=folding, hunting=hunting, karambit=karambit, machete=machete)
if __name__ == "__main__":
    a = sys.argv[1:]; out = a.pop(0); os.makedirs(out, exist_ok=True); render = "--render" in a; fbx = None
    if render: a.remove("--render")
    if "--fbx" in a: i = a.index("--fbx"); fbx = a[i + 1]; del a[i:i + 2]; os.makedirs(fbx, exist_ok=True)
    keep = sys.argv; sys.argv = [keep[0], out]
    src = open(os.path.join(G.HERE, "build.py")).read(); i = src.index("def studio"); j = src.index("\nfor n in a"); fast = False
    from mathutils import Vector
    exec(src[i:j]); sys.argv = keep           # the same photo studio the guns were shot in
    for n in a or NAMES:
        G.reset(); NAMES[n](); G.BORE[:] = [0, 0]; ob, mz, tris = G.finish(n)
        print("KNIFE", n, tris, [round(d * 1000) for d in ob.dimensions], flush=True)
        if render: studio(ob, f"{out}/{n}.jpg", 960, 480); continue
        if fbx:
            root = bpy.data.objects.new(n, None); bpy.context.scene.collection.objects.link(root)
            for o in (ob, mz): o.parent = root
            root.rotation_euler = (0, 0, -math.pi / 2); bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = root
            bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
            bpy.ops.export_scene.fbx(filepath=f"{fbx}/{n}.fbx", object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                                     axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
