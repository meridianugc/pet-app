"""Pictures of the gun parts for the bench: python partpics.py OUTDIR   (see-through background, needs bpy)"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gunlib as G, bpy, parts as P
from mathutils import Vector
out = sys.argv[1]; os.makedirs(out, exist_ok=True)
P.PARTS_["silencer"] = lambda: (G.lathe([(0, 13), (3, 21), (232, 21), (236, 19)], 0, "Park", v=36), [G.bar(14 + k * 16, 18 + k * 16, 0, 21.8, "Park") for k in range(6)], G.lathe([(234, 7), (236.4, 7)], 0, "Dark"))
for n in ("reflex", "holo", "longbarrel", "brake", "silencer", "upright", "angled", "legs", "laser", "torch", "magmore", "magloop"):
    G.reset(); P.PARTS_[n](); G.BORE[0] = G.BORE[1] = 0; ob, _, _ = G.finish(n)
    if n in P.RIGHT:
        for v in ob.data.vertices: v.co.y *= -1
        ob.data.flip_normals()
    sc = bpy.context.scene; r = sc.render; r.engine = 'CYCLES'; sc.cycles.samples = 48; sc.cycles.use_denoising = True; r.resolution_x = r.resolution_y = 192; r.film_transparent = True; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (0.8, 0.85, 0.95, 1); b.inputs[1].default_value = 1.1
    bb = [Vector(c) for c in ob.bound_box]; lo = Vector([min(c[i] for c in bb) for i in range(3)]); hi = Vector([max(c[i] for c in bb) for i in range(3)]); c = (lo + hi) / 2; S = (hi - lo).length
    for loc, e, col in (((0.4, -1.1, 1.2), 34, (1, .95, .88)), ((1.2, -0.5, 0.2), 22, (.8, .9, 1)), ((-0.9, 0.6, 0.9), 30, (1, 1, 1))):
        l = bpy.data.lights.new("L", 'AREA'); l.size = 0.7 * S; l.energy = e * S * S; l.color = col; o = bpy.data.objects.new("L", l); sc.collection.objects.link(o); o.location = c + Vector(loc) * S; o.rotation_euler = (c - o.location).to_track_quat('-Z', 'Y').to_euler()
    cd = bpy.data.cameras.new("C"); cd.lens = 85; cd.clip_start = 0.001; cam = bpy.data.objects.new("C", cd); sc.collection.objects.link(cam); sc.camera = cam
    d = Vector((0.75, -1, 0.5)).normalized(); cam.location = c + d * S * 85 / 36 * 1.12; cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGBA'; r.filepath = f"{out}/{n}.png"; bpy.ops.render.render(write_still=True)
