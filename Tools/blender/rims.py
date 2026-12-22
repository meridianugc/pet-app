"""Swappable wheels: every rim design from legendlib as its own object in one FBX.
Run: python rims.py out.fbx [preview.png]
Each Rim_<design> has radius 1 and real depth (meters, for a 25 cm wide wheel), outer face at 0.
The game scales the radius to the car's own wheel and leaves the depth alone."""
import sys, math
sys.path.insert(0, '.')
import bpy
import legendlib as L
from legendlib import C, join, RIMS
C.reset(); C.materials({"paint": "#888888", "wheels": {"rim_color": "#C9CCD1"}})
root = bpy.data.objects.new("Rims", None); C.scene.collection.objects.link(root)
objs = []
for i, d in enumerate(RIMS):
    parts = L.rim_parts(d, .25, .25)
    o = join("Rim_" + d, parts); o.name = "Rim_" + d
    bpy.ops.object.select_all(action='DESELECT'); L.set_active(o)
    # bake: axis Z -> sideways, and drop the outer face to x = 0 so any wheel width works
    for v in o.data.vertices:
        x, y, z = v.co; v.co = (y * 4, -(z - .125), x * 4)
    o.data.shade_smooth(); o.data.set_sharp_from_angle(angle=math.radians(40))
    o.parent = root; objs.append(o)
    print(d, len(o.data.polygons))
bpy.ops.export_scene.fbx(filepath=sys.argv[1], use_selection=False, object_types={'EMPTY', 'MESH'}, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, axis_forward='-Z', axis_up='Y',
                         mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False, path_mode='STRIP')
if len(sys.argv) > 2:
    for i, o in enumerate(objs): o.location = ((i % 5) * 2.3 - 4.6, 0, 2.3 * (2 - i // 5) - 1.1)
    bpy.ops.wm.save_as_mainfile(filepath=sys.argv[2])
