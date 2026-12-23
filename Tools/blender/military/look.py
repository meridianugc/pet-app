"""Quick preview: python look.py in.blend out_prefix  -> out_prefix-a.png (front 3/4), -b.png (rear 3/4)."""
import bpy, math, sys
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=sys.argv[1]); out = sys.argv[2]
sc = bpy.context.scene
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 24; sc.cycles.use_denoising = True
sc.render.resolution_x = 1000; sc.render.resolution_y = 600
sc.view_settings.view_transform = 'AgX'
P = [o.matrix_world @ v.co for o in sc.objects if o.type == 'MESH' for v in o.data.vertices]
lo = Vector([min(p[i] for p in P) for i in range(3)]); hi = Vector([max(p[i] for p in P) for i in range(3)])
c = (lo + hi) / 2; size = (hi - lo).length
bpy.ops.mesh.primitive_plane_add(size=200); fl = bpy.context.active_object
fm = bpy.data.materials.new("F"); fm.use_nodes = True; fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.45, 0.36, 0.24, 1); fl.data.materials.append(fm)
w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.55, 0.65, 0.8, 1); w.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.9
sd = bpy.data.lights.new("Sun", 'SUN'); sd.energy = 4; so = bpy.data.objects.new("Sun", sd); sc.collection.objects.link(so); so.rotation_euler = (math.radians(40), 0, math.radians(30))
cd = bpy.data.cameras.new("C"); cd.lens = 40; cam = bpy.data.objects.new("C", cd); sc.collection.objects.link(cam); sc.camera = cam
for tag, d in (("a", Vector((1.0, 0.75, 0.42))), ("b", Vector((-1.0, 0.8, 0.5))), ("c", Vector((0.05, 1.0, 0.2)))):
    cam.location = c + d.normalized() * size * 1.15
    cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = f"{out}-{tag}.png"; bpy.ops.render.render(write_still=True)
