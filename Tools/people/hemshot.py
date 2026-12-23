# close renders of the waist from the back, side and front, in rest pose and mid-walk; Top green, Pants dark
import sys, math; sys.path.insert(0, '/root/rh')
import bpy
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
f, out = a[0], a[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=f)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
col = {'Top': (0.1, 0.6, 0.2, 1), 'Pants': (0.08, 0.08, 0.1, 1), 'Under': (0.95, 0.95, 0.95, 1), 'Skin': (0.85, 0.6, 0.5, 1)}
for o in bpy.data.objects:
    if o.type != 'MESH': continue
    m = o.data.materials[0].name if o.data.materials else ''; o['zone'] = m
    c = next((v for k, v in col.items() if m.startswith(k)), (0.5, 0.5, 0.5, 1))
    mt = bpy.data.materials.new('flat_' + o.name); mt.use_nodes = True
    mt.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = c
    for i in range(len(o.data.materials)): o.data.materials[i] = mt
sc = bpy.context.scene
sc.render.engine = 'CYCLES'; sc.cycles.samples = 8; sc.cycles.device = 'CPU'; sc.cycles.use_denoising = True
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs['Strength'].default_value = 1.0
sc.render.resolution_x = 360; sc.render.resolution_y = 360
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 50
top = next(o for o in bpy.data.objects if o.type == 'MESH' and o.get('zone', '').startswith('Top'))
zs = [ (top.matrix_world @ v.co).z for v in top.data.vertices]; hz = min(zs) + 0.05
walk = next((x for x in bpy.data.actions if 'walk' in x.name.lower()), None)
import os
tiles = []
for pose in ('rest', 'walk'):
    if pose == 'walk' and walk:
        arm.animation_data_create(); arm.animation_data.action = walk; sc.frame_set(int(sum(walk.frame_range) / 2))
    for i, ang in enumerate((90, 0, 180, -90)):
        r = math.radians(ang); d = 0.9
        cam.location = Vector((math.cos(r) * d, math.sin(r) * d, hz + 0.05))
        dirv = Vector((0, 0, hz)) - cam.location
        cam.rotation_euler = dirv.to_track_quat('-Z', 'Y').to_euler()
        p = out + '_%s_%d.png' % (pose, i); sc.render.filepath = p; bpy.ops.render.render(write_still=True); tiles.append(p)
os.system('python3 -c "from PIL import Image; import sys; ims=[Image.open(p) for p in sys.argv[2:]]; W=Image.new(\'RGB\',(360*4,360*2)); [W.paste(im,(360*(i%4),360*(i//4))) for i,im in enumerate(ims)]; W.save(sys.argv[1])" ' + out + ' ' + ' '.join(tiles))
