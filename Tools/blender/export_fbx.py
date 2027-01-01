"""Join car parts into game pieces and export an FBX for Unity.
Run: bvenv/bin/python export_fbx.py in.blend out.fbx
Result (Unity, after import): car faces +Z, Y up, meters, ground at y=0.
Objects: Body (paint/stripe/... sub-materials), Glass, Interior, Wheel_FL/FR/RL/RR (pivot = hub),
Kit_* parts (GT wing, ducktail, front lip, side skirts, rear diffuser, neon)."""
import bpy, sys, math, os
src, dst = sys.argv[1], sys.argv[2]
bpy.ops.wm.open_mainfile(filepath=src)
sc = bpy.context.scene

def sel(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]

# drop render-only lights
for o in list(sc.objects):
    if o.type == 'LIGHT':
        bpy.data.objects.remove(o)

# apply modifiers everywhere
for o in sc.objects:
    if o.type == 'MESH' and o.modifiers:
        sel([o])
        for m in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)

# The body shell's boolean arch cuts can flip faces; game engines cull back faces, so
# point every face of the shell outward again (the shell is closed, so this is reliable).
import bmesh
for o in sc.objects:
    if o.type == 'MESH' and o.name.split(".")[0] in ("Body",):
        bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data); bm.free(); o.data.update()

kit = set(bpy.data.collections["Kit"].objects)
wheels = [o for o in sc.objects if o.name.startswith("Wheel_")]
for w in wheels:
    w.name = w.name.split(".")[0]
INTERIOR = ("Tub", "Dash", "Cluster", "Gauge", "Console", "Shifter", "Steer", "Seat", "Bolster", "RearShelf")
interior = [o for o in sc.objects if o.type == 'MESH' and o.name.startswith(INTERIOR) and o not in kit]
# siren lenses and the F1 rear flap stay their own objects so the game can flash / move them
sirens = [o for o in sc.objects if o.type == 'MESH' and o.name.split(".")[0] in ("SirenR", "SirenB", "DrsFlap")]
for o in sirens: o.name = o.name.split(".")[0]
# a factory wing stays its own object, so the shop can take it off when a new one goes on
wing = [o for o in sc.objects if o.type == 'MESH' and o.name.startswith(("WingBlade", "WingEnd", "WingPost", "SideFin")) and o not in kit]
rest = [o for o in sc.objects if o.type == 'MESH' and o not in kit and o not in wheels and o not in interior and o not in sirens and o not in wing]
if wing:
    sel(wing); bpy.ops.object.join(); bpy.context.active_object.name = "StockWing"
if interior:
    sel(interior); bpy.ops.object.join(); bpy.context.active_object.name = "Interior"
sel(rest); bpy.ops.object.join(); body = bpy.context.active_object; body.name = "Body"

# split glass and the lamp lenses out of the body: Unity swaps their materials
def split(matname, newname):
    if body.data.materials.find(matname) < 0:
        return
    sel([body])
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='DESELECT')
    body.active_material_index = body.data.materials.find(matname)
    bpy.ops.object.material_slot_select()
    bpy.ops.mesh.separate(type='SELECTED')
    bpy.ops.object.mode_set(mode='OBJECT')
    for o in list(sc.objects):
        if o.name.startswith("Body.") and o.type == 'MESH':
            o.name = newname
split("Glass", "Glass")
split("HeadLens", "HeadLamps")
split("TailLens", "BrakeLights")
# clean empty material slots
for o in sc.objects:
    if o.type == 'MESH':
        sel([o])
        bpy.ops.object.material_slot_remove_unused()

# origin of each wheel at its hub, everything else at world origin
for w in wheels:
    sel([w])
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.origin_set(type='ORIGIN_GEOMETRY', center='BOUNDS')
for o in sc.objects:
    if o.type == 'MESH' and o not in wheels:
        sel([o])
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# root: rotate car so its front faces Blender -Y (Unity +Z after export)
root = bpy.data.objects.new("TunerR", None)
sc.collection.objects.link(root)
for o in sc.objects:
    if o.type == 'MESH':
        o.parent = root
        o.hide_render = False
root.rotation_euler = (0, 0, -math.pi / 2)
sel([root] + [o for o in sc.objects if o.type == 'MESH'])
bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)

# empties that mark where shop parts go turn with the car
for o in list(sc.objects):
    if o.type == 'EMPTY' and o.name.startswith("Anchor_"):
        x, y, z = o.location; o.parent = root; o.location = (y, -x, z)

P = [o.matrix_world @ v.co for o in sc.objects if o.type == 'MESH' and not o.name.startswith("Kit_") for v in o.data.vertices]
print("SIZE", dst.split("/")[-1], *[round(max(p[i] for p in P) - min(p[i] for p in P), 2) for i in range(3)])

# Auto World sells over a hundred cars: those (and any with SLIM=1) are made lighter first (slim.py), or they'd double the download.
here = os.path.dirname(os.path.abspath(__file__)); kit = os.path.basename(dst)[3:-4]
if os.environ.get("SLIM") or os.path.exists(os.path.join(here, "../../Unity/PocketPetWorld/Assets/Resources/PocketPet/CarTiles", kit + ".png")):
    sys.path.insert(0, here); import slim
    slim.slim([o for o in sc.objects if o.type == 'MESH'])

tris = 0
for o in sc.objects:
    if o.type == 'MESH':
        o.data.calc_loop_triangles()
        tris += len(o.data.loop_triangles)
        print("OBJ", o.name, len(o.data.loop_triangles), [m.name for m in o.data.materials])
print("TRIS", tris)

bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, object_types={'EMPTY', 'MESH'},
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                         axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_mesh_modifiers=True,
                         add_leaf_bones=False, path_mode='STRIP')
print("EXPORTED", dst)
