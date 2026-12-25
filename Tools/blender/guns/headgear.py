"""A police cap and a ballistic helmet, built with the gun tools (gunlib). Millimetres from the head bone: x = the way
the face looks, y = left, z = up. Both clear the biggest hairdo of the 12 bodies (measured at 1.72 m tall).
Run: python headgear.py <fbx dir> [names]"""
import bpy, bmesh, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gunlib as G
from gunlib import _add, rod
G.MATERIALS.update({"Navy": ("#1B2338", 0.0, 0.85, "polymer"), "Patent": ("#0B0C0E", 0.0, 0.16, None), "Shell": ("#1D1F21", 0.0, 0.7, "polymer"), "Web": ("#17181A", 0.0, 0.9, "polymer")})
N = 56

def rings(rows, m, smooth=50, close=True, a0=0, a1=2 * math.pi):
    """rows: functions of the angle (0 = front) giving a point."""
    bm = bmesh.new(); full = abs(a1 - a0 - 2 * math.pi) < 1e-6; n = N if full else N // 2; A = [a0 + (a1 - a0) * k / n for k in range(n if full else n + 1)]
    V = [[bm.verts.new(r(a)) for a in A] for r in rows]
    for p, q in zip(V, V[1:]):
        for k in range(len(A) if full else len(A) - 1):
            j = (k + 1) % len(A); bm.faces.new((p[k], p[j], q[j], q[k]))
    if close and full: bm.faces.new(V[-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.05)
    return _add(bm, m, 0, smooth=smooth)

def step(x, a, b):
    t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t)

def helmet(shell="Shell"):
    cx = -4
    def edge(a):
        d = abs((a + math.pi) % (2 * math.pi) - math.pi)
        return 104 - 14 * step(d, 0.5, 0.95) + 12 * step(d, 1.05, 1.35) - 58 * step(d, 1.75, 2.5)      # brow, temples, over the ears, nape
    def at(grow, down):
        def f(a):
            X, Y, Z = (132 if math.cos(a) > 0 else 139) + grow, 112 + grow, 128 + grow; base = 57; e = edge(a) - 5
            low = math.asin(max(-0.45, min(0.95, (e - base) / Z))); t = math.pi / 2 + (low - math.pi / 2) * down
            c = max(0.0, math.cos(t)) ** 0.86; flare = 5 * step(down, 0.86, 1) * step(abs(math.sin(a / 2)), 0.5, 0.9)
            return (cx + (X * c + flare) * math.cos(a), (Y * c + flare * 0.6) * math.sin(a), base + Z * math.sin(t))
        return f
    outer = [at(0, 1 - k / 14) for k in range(14)] + [lambda a: (cx, 0, 185)]
    rings([at(-9, 0.6), at(-9, 0.96), at(-6, 1.0), at(-1, 1.008)] + outer, shell, 60, False)
    # The rubber edge all the way round.
    rings([at(-9, 0.985), at(-9.5, 1.012), at(-4, 1.03), at(1.6, 1.014), at(1.6, 0.975)], "Rubber", 60, False)
    # Rails over the ears, a mount on the forehead, velcro on top and at the sides.
    for s in (1, -1):
        lo, hi = (0.95, 2.05) if s > 0 else (2 * math.pi - 2.05, 2 * math.pi - 0.95)
        rings([at(0.5, 0.93), at(8, 0.92), at(8, 0.76), at(0.5, 0.75)], "Polymer", 30, False, lo, hi)
        rings([at(7.6, 0.865), at(9.6, 0.86), at(9.6, 0.82), at(7.6, 0.815)], "Dark", 30, False, lo + 0.1, hi - 0.1)
        for a in (lo + 0.08, hi - 0.08):
            p = at(8, 0.84)(a); q = at(11, 0.84)(a); rod(p, q, 3.4, "Worn")
        rings([at(1.2, 0.6), at(2.2, 0.59), at(2.2, 0.36), at(1.2, 0.35)], "Web", 40, False, lo + 0.25, hi - 0.2)
    rings([at(0.5, 0.86), at(7, 0.85), at(9, 0.78), at(9, 0.62), at(5, 0.55), at(0.5, 0.54)], "Polymer", 30, False, -0.17, 0.17)
    rings([at(8.8, 0.76), at(11, 0.75), at(11, 0.66), at(8.8, 0.65)], "Dark", 30, False, -0.09, 0.09)
    # Straps down to a cup under the chin.
    for s in (1, -1):
        for a in ((8, 95), (-52, 72)):
            band([(a[0], s * 93, a[1]), (a[0] * 0.5 + 14, s * 86, 45), (30, s * 74, 0)], 15, "Web")
        band([(30, s * 74, 0), (50, s * 62, -44), (78, s * 34, -74), (92, 0, -82)], 15, "Web")

def band(p, wide, m, thick=2.4):
    """A strap through points, lying flat against the head."""
    from mathutils import Vector
    q = [Vector(p[0])] + [Vector(v) for v in p] + [Vector(p[-1])]; path = []
    for i in range(1, len(q) - 2):
        for k in range(6):
            t = k / 6; a, b, c, d = q[i - 1:i + 3]; path.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    path.append(q[-1]); bm = bmesh.new(); rows = []
    for i, v in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized(); out = Vector((v.x * 0.6, v.y, 0)); out = (out - d * out.dot(d)).normalized(); side = d.cross(out) * wide / 2; o = out * thick / 2
        rows.append([bm.verts.new(v + side - o), bm.verts.new(v + side + o), bm.verts.new(v - side + o), bm.verts.new(v - side - o)])
    for a, b in zip(rows, rows[1:]):
        for k in range(4): bm.faces.new((a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1]); return _add(bm, m, 0, smooth=30)

def cap():
    X, Y, cx = 126, 101, -3
    def at(gx, gy, z, tilt=0.16, lift=0.0):
        return lambda a: (cx + (X + gx) * math.cos(a), (Y + gy) * math.sin(a), z + tilt * -8 + (6 + lift * 22) * math.cos(a) + lift * 6)
    # The band, the flared crown with a seam round it, and the soft top.
    rings([at(-5, -5, 108), at(-3, -3, 98), at(0, 0, 97), at(1, 1, 99), at(0.5, 0.5, 134), at(-2, -2, 136)], "Navy", 40, False)
    rings([at(1.2, 1.2, 103), at(2.6, 2.6, 104), at(2.6, 2.6, 131), at(1.2, 1.2, 132)], "Web", 40, False)
    rings([at(-2, -2, 134), at(3, 4, 142, lift=0.2), at(15, 17, 157, lift=0.7), at(20, 22, 164, lift=0.95), at(21, 23, 167, lift=1), at(19, 21, 170, lift=1), at(8, 9, 173, lift=0.95), at(-30, -24, 174, lift=0.7), at(-80, -60, 172, lift=0.45), at(-X, -Y, 171, lift=0.4)], "Navy", 60, False)
    rings([at(21, 23, 165.4, lift=1), at(23, 25, 167, lift=1), at(21, 23, 168.6, lift=1)], "Navy", 60, False)
    # The visor: patent leather, longest in the middle, dipping down over the brow.
    def visor(grow, k, up):
        def f(a):
            w = math.cos(a / 1.06 * math.pi / 2) if abs(a) < 1.06 else 0; w = max(0, w) ** 0.72; out = 58 * w * k
            return (cx + (X + 1 + grow + out) * math.cos(a), (Y + 1 + grow * 0.6 + out * 0.55) * math.sin(a), 101 + 6 * math.cos(a) - (26 * k ** 1.25) * w - 9 * (abs(a) / 1.06) ** 2 * k + up)
        return f
    rings([visor(0, 0, -1.4)] + [visor(0, k / 6, -1.4) for k in range(1, 7)] + [visor(1.4, 1, 0)] + [visor(0, k / 6, 1.4) for k in range(6, 0, -1)] + [visor(0, 0, 1.4)], "Patent", 50, False, -1.06, 1.06)
    # A gold strap over it and the badge up front.
    rings([at(3, 3, 106), at(5, 5, 107), at(5, 5, 114), at(3, 3, 115)], "Brass", 40, False, -1.15, 1.15)
    for s in (1.15, -1.15): p, q = at(1, 1, 110.5)(s), at(8, 8, 110.5)(s); rod(p, q, 6, "Brass")
    shield = [(0, 21), (9, 17), (17, 19), (16, 3), (10, -12), (0, -20), (-10, -12), (-16, 3), (-17, 19), (-9, 17)]
    for k, (scale, x0, mm) in enumerate(((1, 0, "Brass"), (0.66, 1.6, "Worn"), (0.36, 2.8, "Brass"))):
        bm = bmesh.new(); base = at(8, 0, 151, lift=0.35)(0); lean = 0.42
        A = [[bm.verts.new((base[0] + x0 + d + z * scale * lean - (y * scale) ** 2 / 260, y * scale, base[2] + z * scale)) for y, z in shield] for d in (-4, 1.6)]
        bm.faces.new(A[0]); bm.faces.new(reversed(A[1]))
        for i in range(len(shield)): j = (i + 1) % len(shield); bm.faces.new((A[0][i], A[1][i], A[1][j], A[0][j]))
        _add(bm, mm, 0.7, 2)

NAMES = dict(policecap=cap, helmet=helmet)
def build(n):
    NAMES[n](); G.BORE[:] = [0, 0]; return G.finish(n)
if __name__ == "__main__":
    a = sys.argv[1:]; out = a.pop(0); os.makedirs(out, exist_ok=True)
    for n in a or NAMES:
        G.reset(); ob, mz, tris = build(n); print("GEAR", n, tris, [round(d * 1000) for d in ob.dimensions], flush=True)
        root = bpy.data.objects.new(n, None); bpy.context.scene.collection.objects.link(root); bpy.data.objects.remove(mz)
        ob.parent = root; root.rotation_euler = (0, 0, -math.pi / 2); bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = root
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
        bpy.ops.export_scene.fbx(filepath=f"{out}/{n}.fbx", object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                                 axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
