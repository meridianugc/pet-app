import bpy, math, sys, os
from mathutils import Vector
blend, out, res, samples = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
shots = sys.argv[5].split(",") if len(sys.argv) > 5 else None
bpy.ops.wm.open_mainfile(filepath=blend)
sc = bpy.context.scene
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = samples
sc.cycles.use_denoising = True
sc.render.resolution_x = res
sc.render.resolution_y = int(res * 9 / 16)
sc.view_settings.view_transform = 'AgX'
sc.view_settings.look = 'AgX - Medium High Contrast'

if os.environ.get("STOCK"):
    for o in bpy.data.collections["Kit"].objects:
        o.hide_render = True
# studio floor + sweep
bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, 0))
floor = bpy.context.active_object
fm = bpy.data.materials.new("Floor"); fm.use_nodes = True
b = fm.node_tree.nodes["Principled BSDF"]
b.inputs["Base Color"].default_value = (0.035, 0.037, 0.042, 1); b.inputs["Roughness"].default_value = 0.35
floor.data.materials.append(fm)
if os.environ.get("CUT"):      # the car alone with its shadow, on nothing: the pictures on the dealership's tiles
    sc.render.film_transparent = True; floor.is_shadow_catcher = True

w = sc.world or bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True
nt = w.node_tree
bg = nt.nodes["Background"]
sky = nt.nodes.new("ShaderNodeTexSky")
try:
    sky.sky_type = 'NISHITA'
except Exception:
    pass
sky.sun_elevation = math.radians(25); sky.sun_rotation = math.radians(60)
nt.links.new(sky.outputs[0], bg.inputs["Color"])
bg.inputs["Strength"].default_value = 0.035

if os.environ.get("DAY"): bg.inputs["Strength"].default_value = .16; b.inputs["Base Color"].default_value = (.5, .5, .52, 1); b.inputs["Roughness"].default_value = .6
def area(name, loc, size, energy, color=(1, 1, 1)):
    ld = bpy.data.lights.new(name, 'AREA'); ld.size = size; ld.energy = energy; ld.color = color
    o = bpy.data.objects.new(name, ld); sc.collection.objects.link(o); o.location = loc
    d = Vector((0, 0, 0.6)) - Vector(loc)
    o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
area("Key", (4, 5, 6), 6, 900)
area("Fill", (-3, -6, 3), 8, 300, (0.8, 0.88, 1.0))
area("Rim", (-6, 3, 4), 4, 900, (0.7, 0.8, 1.0))
area("Top", (0, 0, 8), 10, 350)
area("Strip", (2, -7, 2.0), 3, 500)

if os.environ.get("CULL"):      # see it the way the game does: faces pointing away are invisible
    for m in bpy.data.materials:
        if not m.use_nodes or m.name == "Floor": continue
        nt2 = m.node_tree; out_n = next((n for n in nt2.nodes if n.type == 'OUTPUT_MATERIAL'), None)
        if not out_n or not out_n.inputs[0].links: continue
        src_s = out_n.inputs[0].links[0].from_socket
        mix = nt2.nodes.new("ShaderNodeMixShader"); tr = nt2.nodes.new("ShaderNodeBsdfTransparent"); g = nt2.nodes.new("ShaderNodeNewGeometry")
        nt2.links.new(g.outputs["Backfacing"], mix.inputs[0]); nt2.links.new(src_s, mix.inputs[1]); nt2.links.new(tr.outputs[0], mix.inputs[2]); nt2.links.new(mix.outputs[0], out_n.inputs[0])

if os.environ.get("NIGHT"):
    bg.inputs["Strength"].default_value = 0.004
    for o in sc.objects:
        if o.type == 'LIGHT' and not o.name.startswith("Kit_"):
            o.data.energy *= 0.06
    for nm, k in (("HeadLens", 6.0), ("TailLens", 3.0), ("Gauge", 2.0)):
        m = bpy.data.materials.get(nm)
        if m: m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value *= k
    for side in (1, -1):
        sd = bpy.data.lights.new("Beam", 'SPOT'); sd.energy = 900; sd.spot_size = math.radians(55); sd.color = (0.85, 0.92, 1.0)
        so = bpy.data.objects.new("Beam", sd); sc.collection.objects.link(so)
        so.location = (2.45, side * 0.55, 0.73); so.rotation_euler = (0, math.radians(98), 0)
cam_d = bpy.data.cameras.new("Cam"); cam_d.lens = 50
cam = bpy.data.objects.new("Cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam
SHOTS = {
    "front34": ((6.4, 4.6, 1.9), (0.1, 0, 0.55), 50),
    "big34": ((8.0, 5.2, 2.3), (0, 0, 0.8), 50),
    "tile": ((8.0, 5.6, 2.1), (0.2, 0, 0.82), 42),
    "bigr34": ((-7.8, 5.0, 2.5), (0, 0, 0.8), 50),
    "bigside": ((0, 10.5, 1.2), (0, 0, 0.85), 50),
    "rear34": ((-6.2, 4.2, 2.2), (-0.2, 0, 0.6), 50),
    "side": ((0, 8.6, 1.0), (0, 0, 0.6), 50),
    "front": ((8.5, 0, 1.0), (0, 0, 0.6), 60),
    "rear": ((-8.5, 0, 1.2), (0, 0, 0.6), 60),
    "low": ((4.2, 3.0, 0.45), (0, 0, 0.7), 28),
    "top": ((3.5, 3.0, 6.5), (0, 0, 0.5), 45),
    "nose": ((4.6, 1.5, 1.0), (1.6, 0, .55), 60),
    "tail": ((-4.9, 1.5, 1.2), (-1.6, 0, .62), 60),
    "cabin": ((.6, 3.2, 1.75), (-.2, 0, .85), 60),
    "game": ((5.6, 2.9, .75), (.6, 0, .72), 50),      # as the showroom's and the street's camera sees it; with DAY=1 in its light
    "corner": ((4.6, 2.6, 1.15), (2.2, .75, .85), 75),
    "arch": ((3.0, 2.2, .75), (1.4, .8, .55), 85),
    "wheel": ((2.4, 2.4, 0.5), (1.33, 0.8, 0.35), 50),
}
for name in (shots or SHOTS):
    loc, tgt, lens = SHOTS[name]
    cam.location = loc; cam_d.lens = lens
    cam.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(out, f"{name}.png")
    bpy.ops.render.render(write_still=True)
print("RENDERED")
