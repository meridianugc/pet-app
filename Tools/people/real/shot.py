import sys, bpy, math, os
from mathutils import Vector
name, out, view = sys.argv[1:4]; skin, hair, top, pants, clip, fr, shape = (sys.argv[4:] + ['#EBC09A', '#4A2F1F', '#4F7CC7', '#2D3A52', 'idle', '8', ''][len(sys.argv) - 4:])
T = '/tmp/w/pe/tex/'
bpy.ops.wm.open_mainfile(filepath='/tmp/w/pe/out/%s.blend' % name)
def lin(h): return [((int(h[i:i + 2], 16) / 255 + .055) / 1.055) ** 2.4 if int(h[i:i + 2], 16) > 10 else 0 for i in (1, 3, 5)] + [1]
def make(m):
    n = m.name; z, _, t = n.partition('_'); m.use_nodes = True; nt = m.node_tree; p = nt.nodes['Principled BSDF']; col = [1, 1, 1, 1]; rough = .8; nm = None; mul = 1.35; alpha = False
    if z == 'Skin': t = 'skin_' + ('old' if name.startswith('Old') else 'male' if 'Female' not in name else 'female') + ('_dark' if skin in ('#7A4E33', '#5A3826', '#A8714B') else ''); col = lin(skin); rough = .5; nm = t + '_n'; mul = 1.6; p.inputs['Subsurface Weight'].default_value = .12; p.inputs['Subsurface Radius'].default_value = (.01, .004, .002)
    elif z == 'Eyes': t = 'eye_brownlight'; rough = .05; mul = 1
    elif z == 'Teeth': t = 'teeth'; rough = .25; mul = 1
    elif z == 'Lashes': t = 'lashes'; col = [c * .3 for c in lin(hair)]; alpha = True
    elif z == 'HairCards': col = lin(hair); alpha = True; rough = .45; mul = 1.8
    elif z == 'Top': col = lin(top); nm = t + '_n'
    elif z == 'Pants': col = lin(pants); nm = t + '_n'
    elif z == 'Under': col = [.9, .9, .88, 1]; nm = t + '_n'
    elif z == 'Shoes': col = [.6, .6, .6, 1]; nm = t + '_n'; rough = .5
    i = nt.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(T + t + '.png', check_existing=True)
    x = nt.nodes.new('ShaderNodeVectorMath'); x.operation = 'MULTIPLY'; x.inputs[1].default_value = [c * mul for c in col[:3]]
    nt.links.new(i.outputs[0], x.inputs[0]); nt.links.new(x.outputs[0], p.inputs['Base Color']); p.inputs['Roughness'].default_value = rough
    if alpha: nt.links.new(i.outputs[1], p.inputs['Alpha'])
    if nm and os.path.exists(T + nm + '.png'):
        j = nt.nodes.new('ShaderNodeTexImage'); j.image = bpy.data.images.load(T + nm + '.png', check_existing=True); j.image.colorspace_settings.name = 'Non-Color'
        k = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(j.outputs[0], k.inputs['Color']); nt.links.new(k.outputs[0], p.inputs['Normal'])
for m in bpy.data.materials: make(m)
lod = os.environ.get('LOD', '0')
for o in bpy.data.objects:
    if o.type == 'MESH':
        o.hide_render = o.name != 'Person_LOD' + lod
        if o.data.shape_keys and shape:
            for s in shape.split(','): o.data.shape_keys.key_blocks[s].value = 1
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]; arm.animation_data.action = bpy.data.actions[clip]
sc = bpy.context.scene; sc.frame_set(int(fr))
hd = arm.matrix_world @ arm.pose.bones['Head'].head
cams = {'face': (hd + Vector((.18, -.75, .12)), hd + Vector((0, 0, .06)), 50), 'side': (hd + Vector((.75, .05, .1)), hd + Vector((0, 0, .03)), 50), 'back': (hd + Vector((.3, 1.6, .1)), hd + Vector((0, 0, -.25)), 45), 'body': (Vector((.9, -3.2, 1.25)), Vector((0, 0, .85)), 45), 'bodyb': (Vector((-1.2, 3.1, 1.25)), Vector((0, 0, .85)), 45), 'hand': (arm.matrix_world @ arm.pose.bones['Fist.L'].head + Vector((.35, -.6, .1)), arm.matrix_world @ arm.pose.bones['Fist.L'].head + Vector((-.1, 0, -.05)), 45), 'half': (hd + Vector((.4, -1.5, 0)), hd + Vector((0, 0, -.25)), 45)}
at, to, lens = cams[view]
c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); sc.collection.objects.link(co); co.location = at; co.rotation_euler = (to - at).to_track_quat('-Z', 'Y').to_euler(); c.lens = lens; c.sensor_width = 36; c.sensor_fit = 'VERTICAL'; c.sensor_height = 24; c.clip_start = .01; sc.camera = co
s = bpy.data.lights.new('s', 'SUN'); s.energy = 3.2; s.angle = .05; s.color = (1, .95, .87); so = bpy.data.objects.new('s', s); so.rotation_euler = (math.radians(48), 0, math.radians(35)); sc.collection.objects.link(so)
w = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .68, .85, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .8; sc.world = w
sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = False; sc.cycles.transparent_max_bounces = 16; sc.cycles.max_bounces = 3
sc.render.resolution_x = 500; sc.render.resolution_y = 660; sc.view_settings.view_transform = 'Standard'; sc.render.filepath = out; sc.render.image_settings.file_format = 'PNG'; bpy.ops.render.render(write_still=True)
