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

# Tire lettering and sidewall rings, middle of the sidewall at radius 1, facing the same way as the rims.
TIRES = {"michelin": "MICHELIN", "bfg": "BFGOODRICH", "toyo": "TOYO TIRES", "yokohama": "YOKOHAMA", "pirelli": "PIRELLI", "goodyear": "GOODYEAR"}
from mathutils import Matrix
white = bpy.data.materials.new("TireInk")
for key, word in TIRES.items():
    parts = []
    size, step = .175, .125
    widths = [.055 if ch in "I " else .13 if ch in "MOCGDQ" else .115 for ch in word]
    total = sum(widths) + .018 * (len(word) - 1)
    for half in (0, 1):
        a = -total / 2
        for ch, w in zip(word, widths):
            mid = a + w / 2; a += w + .018
            if ch == " ": continue
            cu = bpy.data.curves.new("L", 'FONT'); cu.body = ch; cu.size = size; cu.align_x = 'CENTER'; cu.offset = .004; cu.resolution_u = 3
            o = bpy.data.objects.new("L", cu); C.scene.collection.objects.link(o)
            L.set_active(o); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.convert(target='MESH'); o = bpy.context.active_object
            ang = -mid + half * math.pi
            M = Matrix.Rotation(ang, 4, 'Z') @ Matrix.Translation((0, 1 - size * .36, 0))
            for v in o.data.vertices: v.co = M @ v.co
            o.data.materials.clear(); o.data.materials.append(white); parts.append(o)
    o = join("Tire_" + key, parts); o.name = "Tire_" + key
    for v in o.data.vertices: x, y, z = v.co; v.co = (x, -z, y)
    o.parent = root; objs.append(o)
import bmesh
for key, (r0, r1) in {"wide": (.90, 1.06), "thin": (.985, 1.015)}.items():
    bm = bmesh.new(); n = 72
    A = [bm.verts.new((math.cos(2 * math.pi * i / n) * r0, 0, math.sin(2 * math.pi * i / n) * r0)) for i in range(n)]
    B = [bm.verts.new((math.cos(2 * math.pi * i / n) * r1, 0, math.sin(2 * math.pi * i / n) * r1)) for i in range(n)]
    for i in range(n): j = (i + 1) % n; bm.faces.new((A[i], B[i], B[j], A[j]))
    bm.normal_update()
    if bm.faces[:][0].normal.y > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new("Tire_" + key); bm.to_mesh(me); me.materials.append(white)
    o = bpy.data.objects.new("Tire_" + key, me); C.scene.collection.objects.link(o); o.parent = root; objs.append(o)
for o in objs[15:]:
    o.data.calc_loop_triangles(); print(o.name, len(o.data.loop_triangles), [round(d, 2) for d in o.dimensions], "normal y", round(sum(f.normal.y for f in o.data.polygons) / len(o.data.polygons), 2))
bpy.ops.export_scene.fbx(filepath=sys.argv[1], use_selection=False, object_types={'EMPTY', 'MESH'}, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, axis_forward='-Z', axis_up='Y',
                         mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False, path_mode='STRIP')
if len(sys.argv) > 2:
    for i, o in enumerate(objs): o.location = ((i % 5) * 2.3 - 4.6, 0, 2.3 * (2 - i // 5) - 1.1 + (-6.9 if i > 14 else 0) + (6.9 if i > 14 else 0))
    bpy.ops.wm.save_as_mainfile(filepath=sys.argv[2])
