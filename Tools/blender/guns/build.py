"""Builds guns. python build.py OUT [--render] [--fbx DIR] [names...]   (needs bpy; run textures.py once first)"""
import sys, os, math, json, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gunlib as G, bpy, build_names
from build_names import NAMES, studio
from mathutils import Vector
a = sys.argv[1:]; out = a.pop(0); render = "--render" in a; fbx = None
if render: a.remove("--render")
fast = "--fast" in a
if fast: a.remove("--fast"); build_names.fast = True
if "--fbx" in a: i = a.index("--fbx"); fbx = a[i+1]; del a[i:i+2]; os.makedirs(fbx, exist_ok=True)
os.makedirs(out, exist_ok=True)

for n in a or NAMES:
    t = time.time(); G.reset(); NAMES[n](); ob, mz, tris = G.finish(n)
    d = ob.dimensions * 1000
    print(f"GUN {n:12s} tris {tris:6d}  length {d.x:.0f}  height {d.z:.0f}  width {d.y:.0f}", flush=True)
    if fbx:
        root = bpy.data.objects.new(n, None); bpy.context.scene.collection.objects.link(root)
        for o in (ob, mz): o.parent = root
        root.rotation_euler = (0, 0, -math.pi / 2); bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = root
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
        bpy.ops.export_scene.fbx(filepath=f"{fbx}/{n}.fbx", object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                                 axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
        root.rotation_euler = (0, 0, 0)
    if render:
        if fbx: raise SystemExit("render and export in separate runs")
        studio(ob, f"{out}/{n}.jpg")
        print("  %.1fs" % (time.time() - t), flush=True)
