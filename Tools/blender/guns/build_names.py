"""The names of every gun and which kind it is, and the studio their pictures are taken in."""
import math, bpy, handguns, longguns
from mathutils import Vector
fast = False
NAMES = dict(
    glock17=handguns.glock17, m1911=handguns.m1911, m9=handguns.m9, p226=handguns.p226, usp45=handguns.usp45, cz75=handguns.cz75, deagle=handguns.deagle,
    hipower=handguns.hipower, ppk=handguns.ppk, fiveseven=handguns.fiveseven, mp9=handguns.mp9, makarov=handguns.makarov, luger=handguns.luger,
    python357=handguns.python357, model29=handguns.model29, saa=handguns.saa, model10=handguns.model10, **longguns.ALL)
HAND = [n for n in NAMES if hasattr(handguns, n)]
REVOLVERS = ["python357", "model29", "saa", "model10"]
SNIPERS = ["rem700", "mosin", "barrett", "awm", "svd"]
SMGS = ["mp5", "mac10", "uzi", "p90", "ump45", "thompson", "mp7", "scorpion"]
LMGS = ["m249", "m60", "pkm", "rpk"]
BULLPUP = ["aug", "famas"]

def studio(ob, path, W=960, H=480):
    sc = bpy.context.scene; r = sc.render; r.engine = 'CYCLES'; sc.cycles.samples = 8 if fast else 32; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4
    r.resolution_x, r.resolution_y = W, H; r.resolution_percentage = 67 if fast else 100; r.film_transparent = False; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.78, 0.8, 0.84, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.55
    bb = [Vector(c) for c in ob.bound_box]; lo = Vector([min(c[i] for c in bb) for i in range(3)]); hi = Vector([max(c[i] for c in bb) for i in range(3)]); c = (lo + hi) / 2
    S = max((hi.x - lo.x), (hi.z - lo.z) * W / H)
    pm = bpy.data.materials.new("Back"); pm.use_nodes = True; pm.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (0.62, 0.63, 0.65, 1); pm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
    bpy.ops.mesh.primitive_plane_add(size=S * 8, location=(c.x, hi.y + S * 0.12, c.z), rotation=(math.pi/2, 0, 0)); bpy.context.active_object.data.materials.append(pm)
    for loc, sz, e, col in (((-0.5, -1.1, 1.1), 0.9, 30, (1, .97, .93)), ((1.1, -0.9, 0.5), 0.7, 12, (.85, .92, 1)), ((0, -0.7, -0.9), 1.0, 5, (1, 1, 1))):
        l = bpy.data.lights.new("L", 'AREA'); l.size = sz * S; l.energy = e * S * S; l.color = col; o = bpy.data.objects.new("L", l); sc.collection.objects.link(o)
        o.location = c + Vector(loc) * S; o.rotation_euler = (c - o.location).to_track_quat('-Z', 'Y').to_euler()
    cd = bpy.data.cameras.new("C"); cd.lens = 90; cd.clip_start = 0.01; cam = bpy.data.objects.new("C", cd); sc.collection.objects.link(cam); sc.camera = cam
    d = Vector((0.10, -1, 0.10)).normalized(); cam.location = c + d * S * 90 / 36 * 1.12; cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    r.image_settings.file_format = 'JPEG'; r.image_settings.quality = 90; r.filepath = path; bpy.ops.render.render(write_still=True)

