"""Things you fit to a gun at the bench, and where each gun takes them.
python parts.py OUT.fbx MOUNTS.txt [--render DIR]     (needs bpy)
Every part is built round its own mount: a sight stands on z 0, a grip and a magazine hang from z 0, a light sits on the
side at y 0, a barrel starts at x 0. MOUNTS.txt has one line a gun, in millimetres, read by GunKit.cs."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gunlib as G, bpy, build_names as B, longguns
from gunlib import *
from mathutils import Vector
from mathutils.bvhtree import BVHTree

# ---------- The parts ----------
def clamp(x0, x1, w=24):      # the foot that grips the rail
    prof([(x0, 0), (x1, 0), (x1, 7), (x0, 7)], w, "Park", 1, 0.8); pin((x0 + x1) / 2, 3.5, w + 8, 4.5, "Worn"); box(x0 + 3, x1 - 3, -3, 1, w + 3, "Park", 0.6)
def frame(x0, x1, z0, z1, w, t, m="Park"):      # an open window you look through, along the barrel
    for s in (-1, 1): prof([(x0, z0), (x1, z0), (x1 - 3, z1), (x0 + 3, z1)], t, m, 2, 0.8, y=s * (w - t) / 2)
    box(x0 + 3, x1 - 3, z1 - t, z1, w, m, 0.9); box(x0, x1, z0, z0 + t, w, m, 0.8)
def reflex():
    clamp(-22, 24); prof([(-22, 7), (26, 7), (26, 14, 3), (-22, 12, 3)], 26, "Park", 0, 1); frame(12, 24, 12, 43, 32, 2.6)
    pin(-6, 10, 29, 4, "Worn"); post(-12, 12, 13.6, 4, "Worn"); ball(18, 0, 28, 0.55, "RedDot")
def holo():
    clamp(-34, 36, 26); prof([(-36, 7), (38, 7), (38, 18, 4), (4, 18), (0, 22, 3), (-36, 22, 4)], 32, "Park", 0, 1.4); frame(6, 34, 18, 55, 41, 4.2)
    for s in (-1, 1): prof([(4, 18), (36, 18), (30, 58), (10, 58)], 2, "Park", 3, 0.6, y=s * 22)
    box(-30, -8, 22, 24, 20, "Rubber", 0.6); pin(-22, 14, 35, 4, "Worn"); pin(-10, 14, 35, 4, "Worn"); ball(20, 0, 37, 0.5, "RedDot")
    for k in range(20):
        a = 2 * math.pi * k / 20; b = 2 * math.pi * (k + 0.6) / 20; rod((20, 4.2*math.cos(a), 37 + 4.2*math.sin(a)), (20, 4.2*math.cos(b), 37 + 4.2*math.sin(b)), 0.22, "RedDot", 5)
def grip_upright():
    box(-22, 22, -6, 2, 26, "Polymer", 1.2); prof([(-15, -4), (15, -4), (13, -30, 8), (15, -84, 8), (-13, -86, 8), (-13, -30, 8)], 30, "Polymer", 0, 8, seg=4)
    ribs(-11, 11, -76, -16, 30, 5, "Polymer", 0, 0.8); pin(0, -88, 24, 2, "Worn")
def grip_angled():
    box(-52, 44, -6, 2, 26, "Polymer", 1.2); prof([(-48, -4), (42, -4), (36, -14, 6), (4, -24, 14), (-34, -52, 10), (-50, -48, 8)], 28, "Polymer", 0, 7, seg=4); ribs(-38, 4, -30, -14, 28, 7, "Polymer", 0, 0.7)
def legs():
    box(-24, 18, -10, 2, 28, "Park", 1.2); bipod(0, -6, "Park", 200, 78, 26)
def legs_up():
    box(-24, 18, -10, 2, 28, "Park", 1.2); bipod(-8, -4, "Park", 170, 85, 10, True)
def laser():      # +y is away from the gun
    box(-32, 34, -13, 13, 5, "Park", 0.8, y=2.5); prof([(-34, -16), (32, -16), (36, -10), (36, 12), (32, 17), (-34, 17)], 25, "Tan", 2, 1.6, y=17)
    lathe([(34, 6.5), (40, 6.5), (40, 5)], 8, "Park", y=22); lathe([(38.5, 4), (40.3, 4)], 8, "RedDot", y=22); lathe([(34, 5), (39, 5)], -7, "Park", y=12); lathe([(37.8, 3.6), (39.3, 3.6)], -7, "Lens", y=12)
    box(-20, 6, 17, 19, 12, "Rubber", 0.6, y=17)
def torch():
    box(-22, 22, -10, 10, 6, "Park", 0.8, y=3); lathe([(-46, 11), (-44, 12.5), (-30, 12.5), (-28, 11.5), (24, 11.5), (34, 16), (54, 16), (56, 15)], 0, "Park", y=20, v=32); lathe([(52, 13.4), (56.4, 13.4)], 0, "White", y=20)
    lathe([(-48, 9), (-45, 9)], 0, "Rubber", y=20); [bar(-20 + k * 7, -16 + k * 7, 0, 12.2, "Park", y=20) for k in range(6)]
def barrel_long():
    lathe([(-8, 11), (0, 11), (2, 9), (128, 8.4), (130, 11.5), (134, 11.5)], 0, "Park"); [bar(18 + k * 9, 22 + k * 9, 0, 9.4, "Park") for k in range(11)]
    bar(134, 170, 0, 11, "Park"); [slot(142, 164, -2, 2, 21.3, side=s, t=1) for s in (-1, 1)]; lathe([(167, 4), (170.3, 4)], 0, "Dark")
def barrel_brake():
    bar(-6, 6, 0, 12, "Park"); prof([(4, -15), (62, -15), (62, 15), (4, 15)], 36, "Park", 3, 3); [slot(12 + k * 17, 22 + k * 17, -9, 9, 36) for k in range(3)]; lathe([(59, 5), (62.3, 5)], 0, "Dark")
def mag_more():
    prof([(-31, 4), (31, 4), (30, -46), (-32, -46)], 26, "Polymer", 1, 2); [box(-33, 32, -12 - k * 13, -7 - k * 13, 28, "Polymer", 1) for k in range(3)]; prof([(-35, -44), (33, -44), (31, -54, 3), (-36, -54, 3)], 31, "Rubber", 0, 2)
def mag_loop():      # a rubber boot with a loop to pull it by
    prof([(-34, 26), (33, 26), (32, -5), (-35, -5)], 29, "Rubber", 2, 2); [box(-35, 34, 4 + k * 8, 7 + k * 8, 30.5, "Rubber", 0.8) for k in range(3)]; strip([(-14, -4), (-16, -30), (14, -30), (12, -4)], 5, 16, "Rubber", 12)
def mag_more_small():
    prof([(-15, 3), (15, 3), (14, -26), (-17, -26)], 22, "Polymer", 1, 2.4); box(-19, 16, -33, -25, 25, "Rubber", 1.5)
RIGHT = {"laser", "torch"}      # built outward on +y, worn on the gun's right
PARTS_ = dict(reflex=reflex, holo=holo, upright=grip_upright, angled=grip_angled, legs=legs, legsup=legs_up, laser=laser, torch=torch, longbarrel=barrel_long, brake=barrel_brake, magmore=mag_more, magloop=mag_loop, magsmall=mag_more_small)

# ---------- Where they go ----------
OPTIC = {"g36", "aug", "p90"}            # sights of their own that stay on
NORAIL = {"thompson", "win94", "garand", "sks", "mosin", "doublebarrel"}
FIXEDMAG = {"garand", "win94", "sks", "mosin", "rem870", "moss500", "spas12", "benelli_m4", "doublebarrel", "p90", "m249", "m60", "pkm", "thompson", "rem700", "rpk"}
HAND = set(B.HAND)

def tree(ob):
    me = ob.data; me.calc_loop_triangles()
    return BVHTree.FromPolygons([v.co * 1000 for v in me.vertices], [tuple(t.vertices) for t in me.loop_triangles])
def down(t, x, y=0): h = t.ray_cast(Vector((x, y, 500)), Vector((0, 0, -1)))[0]; return h.z if h else None
def upw(t, x, y=0): h = t.ray_cast(Vector((x, y, -500)), Vector((0, 0, 1)))[0]; return h.z if h else None
def sidew(t, x, z): h = t.ray_cast(Vector((x, -300, z)), Vector((0, 1, 0)))[0]; return h.y if h else None

def flat(f, x0, x1, wide, want, low):
    """The flattest stretch of that length between x0 and x1, nearest the wanted spot."""
    best = None
    for x in range(int(x0), int(x1 - wide) + 1, 4):
        hs = [f(x + k * wide / 6) for k in range(7)]
        if any(h is None for h in hs): continue
        rough = max(hs) - min(hs); top = min(hs) if low else max(hs); cost = max(0, rough - 5) * 6 + abs(x + wide / 2 - want) * 0.3
        if best is None or cost < best[0]: best = (cost, x + wide / 2, top, rough)
    return best

def measure(name):
    G.reset(); (longguns.m4a1_bare if name == "m4a1" else B.NAMES[name])(); mz = tuple(G.BORE); ob, _, _ = G.finish(name); t = tree(ob); hand = name in HAND; out = dict(muzzle=mz)
    bb = [Vector(c) * 1000 for c in ob.bound_box]; back = min(c.x for c in bb)
    if name in B.REVOLVERS or name in NORAIL or name in OPTIC or name in B.SNIPERS: top = None
    elif hand: top = flat(lambda x: down(t, x), -40, 60, 40, -14, False)
    else: top = flat(lambda x: down(t, x), -70, 190, 56, 40, False)
    if top and top[3] < 14: out["top"] = (top[1], top[2])
    if not hand and name not in B.SNIPERS and name not in B.LMGS and name != "doublebarrel":
        small = name in B.SMGS; u = flat(lambda x: upw(t, x), 110 if small else 180, mz[0] - 30, 40, 170 if small else 262, True)
        if u and u[3] < 16: out["under"] = (u[1], u[2])
        zs = mz[1] - 4; s = flat(lambda x: sidew(t, x, zs), 110 if small else 190, mz[0] - 20, 40, (u[1] if u else 260) + 30, True)
        if s and s[3] < 10: out["side"] = (s[1], zs, s[2])
    elif hand and name not in B.REVOLVERS:
        u = flat(lambda x: upw(t, x), 62, mz[0] - 4, 30, 90, True)
        if u and u[3] < 6: out["under"] = (u[1], u[2])
    if name not in FIXEDMAG and name not in B.REVOLVERS:
        xs = list(range(-60, 20, 3) if hand or name in ("uzi", "mac10") else range(-200, -60, 3) if name in B.BULLPUP else range(50, 200, 3)); hs = [upw(t, x) for x in xs]
        i = j = min((k for k in range(len(xs)) if hs[k] is not None), key=lambda k: hs[k])
        while i > 0 and hs[i-1] is not None and abs(hs[i-1] - hs[i]) < 4: i -= 1
        while j < len(xs) - 1 and hs[j+1] is not None and abs(hs[j+1] - hs[j]) < 4: j += 1
        # How it leans at the bottom, so what goes on carries the same line.
        out["mag"] = ((xs[i] + xs[j]) / 2, (hs[i] + hs[j]) / 2, math.degrees(math.atan2(hs[j] - hs[i], max(1, xs[j] - xs[i]))), xs[j] - xs[i])
    return out

if __name__ == "__main__":
    out, mounts = sys.argv[1:3]; render = sys.argv[4] if len(sys.argv) > 4 else None
    lines = []
    for n in B.NAMES:
        m = measure(n); lines.append(n + "".join(" %s=%s" % (k, ",".join("%.1f" % v for v in vs)) for k, vs in m.items())); print(lines[-1], flush=True)
    open(mounts, "w").write("\n".join(lines) + "\n")
    keep = []; G.reset()
    for n, f in PARTS_.items():
        f(); G.BORE[0] = G.BORE[1] = 0; ob, mz, tris = G.finish(n); bpy.data.objects.remove(mz); ob.name = ob.data.name = n; keep.append(ob)
        if n in RIGHT:
            for v in ob.data.vertices: v.co.y *= -1
            ob.data.flip_normals()
        print("PART", n, tris, flush=True)
    longguns.m4a1_bare(); ob, mz, _ = G.finish("m4a1bare"); bpy.data.objects.remove(mz); ob.name = ob.data.name = "m4a1bare"; keep.append(ob)      # the one gun that comes with a sight and a grip
    if render:
        for i, ob in enumerate(keep):
            for o in keep: o.hide_render = o != ob
            B.studio(ob, f"{render}/part-{ob.name}.jpg")
    root = bpy.data.objects.new("parts", None); bpy.context.scene.collection.objects.link(root)
    for o in keep: o.parent = root; o.hide_render = False
    root.rotation_euler = (0, 0, -math.pi / 2); bpy.ops.object.select_all(action='DESELECT')
    for o in keep + [root]: o.select_set(True)
    bpy.context.view_layer.objects.active = root; bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
