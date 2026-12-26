"""Renders one bike: look.py <blend> <out.jpg> <yaw> <pitch> <parts "exhaust=1,bars=2,wheels=1"> [width] [samples]"""
import bpy, sys, math
from mathutils import Vector
bl, out, yaw, pitch = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4]); parts = dict(p.split("=") for p in (sys.argv[5] if len(sys.argv) > 5 else "").split(",") if p); W = int(sys.argv[6]) if len(sys.argv) > 6 else 900
bpy.ops.wm.open_mainfile(filepath=bl); sc = bpy.context.scene
for o in sc.objects:
    n = o.name.split("."[0])[0]; k = n.split("_")
    if n.startswith("Opt_"): o.hide_render = int(k[2].rstrip("b")) != int(parts.get(k[1], 0))
    if k[0] in ("WF", "WR"): o.hide_render = int(k[1]) != int(parts.get("wheels", 0))
    if k[0] in ("DF", "DR"): o.hide_render = int(k[1]) != int(parts.get("brakes", 0))
for m in bpy.data.materials:      # like the game: faces pointing away can't be seen
    nt = m.node_tree; o = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'); s = o.inputs[0].links[0].from_socket; mx = nt.nodes.new("ShaderNodeMixShader"); t = nt.nodes.new("ShaderNodeBsdfTransparent"); g = nt.nodes.new("ShaderNodeNewGeometry")
    nt.links.new(g.outputs["Backfacing"], mx.inputs[0]); nt.links.new(s, mx.inputs[1]); nt.links.new(t.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], o.inputs[0])
bpy.ops.mesh.primitive_plane_add(size=40); fl = bpy.context.active_object; fm = bpy.data.materials.new("F"); fm.use_nodes = True; fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.16, .165, .18, 1); fm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .6; fl.data.materials.append(fm)
w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.55, .62, .72, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .55
def area(l, s, e):
    d = bpy.data.lights.new("A", 'AREA'); d.size = s; d.energy = e; o = bpy.data.objects.new("A", d); sc.collection.objects.link(o); o.location = l; o.rotation_euler = (Vector((0, 0, .5)) - Vector(l)).to_track_quat('-Z', 'Y').to_euler()
area((3, 4, 4), 3, 260); area((-3, -4, 3), 3, 200); area((0, 0, 5), 4, 120)
zoom = float(parts.get("zoom", 1)); at = Vector((float(parts.get("x", .02)), 0, float(parts.get("z", .56)))); a, p = math.radians(yaw), math.radians(pitch); cd = bpy.data.cameras.new("C"); cd.lens = 70; c = bpy.data.objects.new("C", cd); sc.collection.objects.link(c); sc.camera = c
c.location = at + Vector((math.cos(a) * math.cos(p), math.sin(a) * math.cos(p), math.sin(p))) * 5.2 / zoom; c.rotation_euler = (at - c.location).to_track_quat('-Z', 'Y').to_euler()
r = sc.render; r.engine = 'CYCLES'; sc.cycles.samples = int(sys.argv[7]) if len(sys.argv) > 7 else 16; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; r.resolution_x = W; r.resolution_y = int(W * .64); r.image_settings.file_format = 'JPEG'; r.filepath = out; bpy.ops.render.render(write_still=True)
