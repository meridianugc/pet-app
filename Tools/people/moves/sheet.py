"""Pictures of the movements: python3 sheet.py <moves.blend> <out.jpg> <view: side|front|quarter> clip clip ...   One row per clip, eight moments across."""
import bpy, sys, math, os
from mathutils import Matrix, Vector
blend, out, view = sys.argv[1:4]; names = sys.argv[4:]; bpy.ops.wm.open_mainfile(filepath=blend); sc = bpy.context.scene; COLS = 8
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]; meshes = [o for o in bpy.data.objects if o.type == 'MESH' and 'LOD1' not in o.name and 'LOD2' not in o.name]
turn = {'side': 90, 'front': 0, 'quarter': 40, 'back': 180}[view]; mats = {}
def mat(c):
    if c not in mats:
        m = bpy.data.materials.new('c'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*c, 1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .8; mats[c] = m
    return mats[c]
def color(n):
    n = n.lower()
    return (.62, .4, .3) if 'skin' in n or 'eye' in n else (.09, .06, .04) if 'hair' in n or 'lash' in n else (.08, .1, .16) if 'bottom' in n or 'pant' in n else (.05, .05, .05) if 'shoe' in n else (.45, .5, .42)
made = []
for r, n in enumerate(names):
    act = bpy.data.actions[n]; arm.animation_data.action = act
    if act.slots: arm.animation_data.action_slot = act.slots[0]
    f0, f1 = act.frame_range
    for c in range(COLS):
        sc.frame_set(round(f0 + (f1 - f0) * c / (COLS - 1))); dg = bpy.context.evaluated_depsgraph_get()
        for o in meshes:
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world)
            for i, m in enumerate(me.materials): me.materials[i] = mat(color(m.name if m else ''))
            k = bpy.data.objects.new('f', me); k.matrix_world = Matrix.Translation(((c - (COLS - 1) / 2) * 1.75, 0, -r * 2.5)) @ Matrix.Rotation(math.radians(turn), 4, 'Z'); made.append(k)
        fl = bpy.data.meshes.new('p'); fl.from_pydata([(-.8, -.8, 0), (.8, -.8, 0), (.8, .8, 0), (-.8, .8, 0)], [], [(0, 1, 2, 3)]); fl.materials.append(mat((.3, .32, .35))); k = bpy.data.objects.new('p', fl); k.location = ((c - (COLS - 1) / 2) * 1.75, 0, -r * 2.5); made.append(k)
for o in list(sc.objects): o.hide_render = True
for k in made: sc.collection.objects.link(k)
rows = len(names); cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; W, H = COLS * 1.75, rows * 2.5; cam.ortho_scale = max(W, H); co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); mid = Vector((0, 0, -(rows - 1) * 1.25 + .95)); co.location = mid + Vector((0, -30, 5)); co.rotation_euler = (mid - co.location).to_track_quat('-Z', 'Y').to_euler(); sc.camera = co
sun = bpy.data.lights.new('s', 'SUN'); sun.energy = 3; sun.angle = .3; so = bpy.data.objects.new('s', sun); so.rotation_euler = (.7, .3, .4); sc.collection.objects.link(so)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.75, .8, .9, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .6
sc.render.engine = 'CYCLES'; sc.cycles.samples = 6; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 2; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = 1300; sc.render.resolution_y = int(1300 * H / W); sc.render.resolution_percentage = 100; sc.render.image_settings.file_format = 'JPEG'; sc.render.filepath = os.path.abspath(out); bpy.ops.render.render(write_still=True)
