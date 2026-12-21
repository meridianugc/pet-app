import bpy, sys, math
from mathutils import Vector
argv = sys.argv[sys.argv.index('--') + 1:]
blend, out = argv[0], argv[1]
shots = argv[2:]  # action:frame:yawdeg
bpy.ops.wm.open_mainfile(filepath=blend)
sc = bpy.context.scene
arm = bpy.data.objects['CharacterArmature']
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 60
for n, e, r in (('key', 4, (0.9, 0, 0.6)), ('fill', 1.2, (1.1, 0, -2.0))):
    l = bpy.data.objects.new(n, bpy.data.lights.new(n, 'SUN')); sc.collection.objects.link(l); l.rotation_euler = r; l.data.energy = e
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.55, 0.6, 0.68, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.5
bpy.ops.mesh.primitive_plane_add(size=20)
sc.render.engine = 'CYCLES'; sc.cycles.samples = int(dict(enumerate(argv)).get(99, 24)); sc.cycles.device = 'CPU'; sc.cycles.use_denoising = True
sc.render.resolution_x = 640; sc.render.resolution_y = 900
for i, s in enumerate(shots):
    act, fr, yaw, dist, h = s.split(':')
    arm.animation_data.action = bpy.data.actions[act]
    try: arm.animation_data.action_slot = bpy.data.actions[act].slots[0]
    except Exception: pass
    sc.frame_set(int(fr))
    yaw = math.radians(float(yaw)); d = float(dist); h = float(h)
    tgt = Vector((0, 0, h))
    cam.location = Vector((math.sin(yaw) * d, -math.cos(yaw) * d, h + 0.1))
    cam.rotation_euler = (tgt - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = out + '_%d.png' % i
    bpy.ops.render.render(write_still=True)
