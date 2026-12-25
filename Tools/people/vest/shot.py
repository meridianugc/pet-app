# Quick look:  python shot.py <name> <build folder> <out.png> <1|2> <clip> <frame> <angle> [zoom] [hits]
import sys, bpy, math
from mathutils import Vector
name, D, out, kind, clip, fr, ang = sys.argv[1:8]; zoom = float(sys.argv[8]) if len(sys.argv) > 8 else 1; hits = int(sys.argv[9]) if len(sys.argv) > 9 else 0
T = '/home/user/game/Unity/PocketPetWorld/Assets/Resources/Packs/People/Tex/'; bpy.ops.wm.open_mainfile(filepath=D + '/' + name + '.blend')
def lin(h): return [((int(h[i:i + 2], 16) / 255 + .055) / 1.055) ** 2.4 for i in (1, 3, 5)]
import os
def make(m):
    n = m.name.split('.')[0]; z, _, t = n.partition('_'); m.use_nodes = True; nt = m.node_tree; p = nt.nodes['Principled BSDF']; col, mul, rough, f, alpha = [1, 1, 1], 1.35, .85, T + t, False
    if z == 'Skin': f = T + ('skin_female' if 'Female' in name else 'skin_male'); col = lin('#EBC09A'); rough = .5
    elif z in ('Eyes', 'Teeth'): f = T + ('eye_brown' if z == 'Eyes' else 'teeth')
    elif z == 'Lashes': f = T + 'lashes'; alpha = True; col = [.02] * 3
    elif z == 'HairCards': col = lin('#7a4526'); alpha = True; mul = 2
    elif z == 'Top': col = lin('#2e8f56')
    elif z == 'Pants': col = lin('#2D3A52')
    elif z.startswith('Vest'): f = D + '/tex/vest' + kind; col = ([.55, .57, .62] if kind == '2' else [1.25, 1.0, .68]) if z == 'VestCloth' else [1, 1, 1]; mul = {'2': 1, '1': 1}[kind] * (.22 if z == 'VestCloth' and kind == '2' else 1); rough = .4 if z == 'VestHard' else .85
    i = nt.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f + '.png', check_existing=True); x = nt.nodes.new('ShaderNodeVectorMath'); x.operation = 'MULTIPLY'; x.inputs[1].default_value = [c * mul for c in col]
    nt.links.new(i.outputs[0], x.inputs[0]); nt.links.new(x.outputs[0], p.inputs['Base Color']); p.inputs['Roughness'].default_value = rough
    if alpha: nt.links.new(i.outputs[1], p.inputs['Alpha'])
    if os.path.exists(f + '_n.png'): j = nt.nodes.new('ShaderNodeTexImage'); j.image = bpy.data.images.load(f + '_n.png', check_existing=True); j.image.colorspace_settings.name = 'Non-Color'; k = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(j.outputs[0], k.inputs['Color']); nt.links.new(k.outputs[0], p.inputs['Normal'])
    if z != 'HairCards' and z != 'Lashes': m.use_backface_culling = True
for m in bpy.data.materials: make(m)
lod = os.environ.get('LOD', '0'); tuck = bpy.data.objects.get('Hair_LOD0') is not None
if tuck and kind != '0':
    import bmesh; me = bpy.data.objects['Person_LOD' + lod].data; h = next(i for i, m in enumerate(me.materials) if m.name.startswith('Hair')); b = bmesh.new(); b.from_mesh(me)      # the game hides it too
    bmesh.ops.delete(b, geom=[f for f in b.faces if f.material_index == h], context='FACES'); b.to_mesh(me)
for o in bpy.data.objects:
    if o.type == 'MESH': o.hide_render = not (o.name in ('Person_LOD' + lod, 'Vest%s_LOD%s' % (kind, lod), 'Hair_LOD' + lod) or o.name.startswith('Vest%s_Hit' % kind) and int(o.name[-1]) <= hits)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); act = next((a for a in bpy.data.actions if a.name.endswith('|' + clip) and not a.name.startswith('Key')), None)
if act: arm.animation_data_create(); arm.animation_data.action = act; arm.animation_data.action_slot = act.slots[0]
else: arm.data.pose_position = 'REST'
sc = bpy.context.scene; sc.frame_set(int(fr)); to = arm.matrix_world @ arm.pose.bones['Torso'].tail - Vector((0, 0, .07)); a = math.radians(float(ang)); at = to + Vector((math.sin(a) * 1.75, -math.cos(a) * 1.75, .22)) / zoom
c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); sc.collection.objects.link(co); co.location = at; co.rotation_euler = (to - at).to_track_quat('-Z', 'Y').to_euler(); c.lens = 50; c.clip_start = .01; sc.camera = co
s = bpy.data.lights.new('s', 'SUN'); s.energy = 3.4; s.angle = .05; so = bpy.data.objects.new('s', s); so.rotation_euler = (math.radians(48), 0, a + math.radians(35)); sc.collection.objects.link(so)
w = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.6, .7, .85, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9; sc.world = w
sc.render.engine = 'CYCLES'; sc.cycles.samples = 20; sc.cycles.max_bounces = 3; sc.cycles.transparent_max_bounces = 12; sc.render.threads_mode = 'FIXED'; sc.render.threads = 2; sc.render.resolution_x = 560; sc.render.resolution_y = 600; sc.view_settings.view_transform = 'Standard'; sc.render.filepath = out; bpy.ops.render.render(write_still=True)
