"""The Saltfire for the game: python3 export.py OUT  (needs `pip install bpy`). Add --hound for Dray's walking machine instead.
Writes OUT/bl-saltfire.fbx (one light piece per bone, each turning about its own joint) and OUT/saltfire.png, the
painted sheet every piece shares: color, worn edges and the dark in the seams, drawn from the full materials."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import suitlib; suitlib.LIGHT[0] = True
NAME = 'midnight' if '--midnight' in sys.argv else 'hound' if '--hound' in sys.argv else 'mule' if '--mule' in sys.argv else 'sunchaser' if '--sunchaser' in sys.argv else 'suitparts' if '--extras' in sys.argv else 'blackout' if '--blackout' in sys.argv else 'frostline' if '--frostline' in sys.argv else 'anvil' if '--anvil' in sys.argv else 'hollow' if '--hollow' in sys.argv else 'undertow' if '--undertow' in sys.argv else 'daybreak' if '--daybreak' in sys.argv else 'saltfire'
import saltfire, hound, mule, sunchaser, extras, blackout, frostline, anvil, hollow, undertow, daybreak, midnight; from suitlib import *
OUT = os.path.abspath(sys.argv[1]); SIZE = int(sys.argv[2]) if len(sys.argv) > 2 and sys.argv[2].isdigit() else 2048
reset(); SC = bpy.context.scene
P = dict(hip=(0, 0, .98), neck=(0, .01, 1.60), head=(0, -.005, 1.80), shL=(.235, 0, 1.50), shR=(-.235, 0, 1.50), elL=(.275, 0, 1.24), elR=(-.275, 0, 1.24), wrL=(.300, 0, .985), wrR=(-.300, 0, .985),
         hpL=(.105, 0, .96), hpR=(-.105, 0, .96), knL=(.125, 0, .53), knR=(-.125, 0, .53), anL=(.135, 0, .11), anR=(-.135, 0, .11), wingL=(1, 0, .55), wingR=(-1, 0, .55), wn=(0, 1, 0))
# The Mule hangs from its stand: arms a little out, feet flat.
Q = dict(hip=(0, .02, 1.02), neck=(0, -.04, 1.68), head=(0, -.09, 1.83), face=(0, -1, -.08), shL=(.40, -.02, 1.57), shR=(-.40, -.02, 1.57), elL=(.56, .02, 1.22), elR=(-.56, .02, 1.22), wrL=(.58, -.08, .92), wrR=(-.60, -.08, .90), afL=(.1, -1, .1), afR=(-.1, -1, .1),
         hpL=(.165, 0, 1.0), hpR=(-.165, 0, 1.0), knL=(.20, -.04, .60), knR=(-.20, -.04, .60), anL=(.21, 0, .17), anR=(-.21, 0, .17), toeL=(.10, -1, 0), toeR=(-.10, -1, 0), lfL=(.06, -1, 0), lfR=(-.06, -1, 0))
# The Anvil is drawn half size; the game stands it up twice as big (SuitKind.Big).
B = dict(P, neck=(0, .02, 1.57), head=(0, -.075, 1.70), shL=(.400, 0, 1.45), shR=(-.400, 0, 1.45), elL=(.480, .01, 1.12), elR=(-.480, .01, 1.12), wrL=(.490, -.02, .76), wrR=(-.490, -.02, .76), hpL=(.165, 0, .94), hpR=(-.165, 0, .94), knL=(.200, -.01, .53), knR=(-.200, -.01, .53), anL=(.210, 0, .13), anR=(-.210, 0, .13))
midnight.build() if NAME == 'midnight' else hound.build() if NAME == 'hound' else mule.build(Q) if NAME == 'mule' else sunchaser.build(P) if NAME == 'sunchaser' else extras.build(P) if NAME == 'suitparts' else blackout.build(P) if NAME == 'blackout' else frostline.build(P) if NAME == 'frostline' else anvil.build(B) if NAME == 'anvil' else hollow.build(P) if NAME == 'hollow' else undertow.build(P) if NAME == 'undertow' else daybreak.build(P) if NAME == 'daybreak' else saltfire.build(P)
SHEET = {'white': 'Paint', 'char': 'Paint', 'under': 'Paint', 'copper': 'Metal', 'steel': 'Metal', 'hull': 'Paint', 'plate': 'Paint', 'black': 'Paint', 'worn': 'Metal', 'olive': 'Paint', 'tan': 'Paint', 'grey': 'Metal', 'rusty': 'Paint', 'dark': 'Paint', 'weld': 'Metal', 'rubber': 'Paint', 'lamp': 'Hot'}
if NAME in ('saltfire', 'sunchaser', 'suitparts', 'blackout', 'frostline', 'anvil', 'hollow', 'undertow', 'daybreak'): SHEET.update(white='Plate', char='Trim')      # these two can be painted
pieces = []; bpy.ops.object.select_all(action='DESELECT')
for bone, objs in PARTS.items():
    for o in objs:
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = objs[0]; o.name = o.data.name = bone; o.data.calc_loop_triangles(); pieces.append(o); print('PIECE', bone, len(o.data.loop_triangles), [m.name for m in o.data.materials])
print('TRIANGLES', sum(len(o.data.loop_triangles) for o in pieces))
# One sheet for the lot.
bpy.ops.object.select_all(action='DESELECT')
for o in pieces: o.select_set(True)
bpy.context.view_layer.objects.active = pieces[0]
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=R(60), island_margin=.0015, area_weight=.3); bpy.ops.object.mode_set(mode='OBJECT')
img = bpy.data.images.new(NAME, SIZE, SIZE); img.generated_color = (.035, .037, .042, 1)
for m in MATS.values():
    n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']; t = n.new('ShaderNodeTexImage'); t.image = img; n.active = t
    ao = n.new('ShaderNodeAmbientOcclusion'); ao.samples = 12; ao.inputs['Distance'].default_value = .12 if NAME in ('hound', 'midnight') else .035; c = b.inputs['Base Color']
    if c.links: l.new(c.links[0].from_socket, ao.inputs['Color'])
    else: ao.inputs['Color'].default_value = c.default_value
    g = n.new('ShaderNodeGamma'); g.inputs['Gamma'].default_value = 1.25; mx = n.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs['Factor'].default_value = .8
    l.new(ao.outputs['AO'], g.inputs['Color']); src = c.links[0].from_socket if c.links else None
    if src: l.new(src, mx.inputs[6])
    else: mx.inputs[6].default_value = c.default_value
    l.new(g.outputs['Color'], mx.inputs[7]); e = n.new('ShaderNodeEmission'); l.new(mx.outputs[2], e.inputs['Color']); out = next(q for q in n if q.type == 'OUTPUT_MATERIAL'); l.new(e.outputs[0], out.inputs['Surface'])
SC.render.engine = 'CYCLES'; SC.cycles.samples = 12; SC.cycles.device = 'CPU'; SC.render.bake.margin = 6
bpy.ops.object.bake(type='EMIT'); img.filepath_raw = os.path.join(OUT, NAME + '.png'); img.file_format = 'PNG'; img.save()
# Name the paints the way the game knows them, and put every piece on its joint.
names = {}
for o in pieces:
    for s in o.material_slots:
        k = s.material.name; g = SHEET.get(k, {'glow': 'Glow', 'hot': 'Hot', 'visor': 'Visor'}.get(k, k))
        if g not in names: names[g] = bpy.data.materials.new(g)
        s.material = names[g]
    bpy.context.view_layer.objects.active = o
    # Same paint in two slots: keep the first.
    first = {}; remap = []
    for i, s in enumerate(o.material_slots): remap.append(first.setdefault(s.material.name, i))
    for q in o.data.polygons: q.material_index = remap[q.material_index]
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.material_slot_remove_unused()
    p = PIVOT[o.name]; o.data.transform(Matrix.Translation(-p)); o.location = p; print('PIVOT', o.name, [round(v, 4) for v in p], [m.name for m in o.data.materials])
if '--look' in sys.argv: bpy.ops.wm.save_as_mainfile(filepath='/tmp/' + NAME + '-game.blend')
root = bpy.data.objects.new('bl-' + NAME, None); SC.collection.objects.link(root)
for o in pieces: o.parent = root
bpy.ops.object.select_all(action='DESELECT')
for o in pieces + [root]: o.select_set(True)
# Faces -y here; the exporter's axes turn that into +z in the game.
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'bl-' + NAME + '.fbx'), use_selection=True, object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                         bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP')
