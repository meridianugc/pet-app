"""A suit in full detail for the game: python3 fine.py OUT [size]  (needs `pip install bpy`).
Builds it twice, every bolt and seam, then a light one, and bakes the first onto the second. Writes OUT/bl-saltfire.fbx (one
piece per bone, turning about its joint) and three sheets: saltfire.png (color with the dark in the seams), saltfire-n.png
(bumps) and saltfire-m.png (red: metal, alpha: shine). The right arm, leg and wing are the left ones turned over, so they share their part of the sheets."""
import sys, os, time; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import suitlib, fine_saltfire as suit; from suitlib import *
from mathutils.bvhtree import BVHTree
import numpy as np
OUT = os.path.abspath(sys.argv[1]); SIZE = int(sys.argv[2]) if len(sys.argv) > 2 and sys.argv[2].isdigit() else 2048; BIG = SIZE * 2; NAME = 'saltfire'; T0 = time.time()
def say(*a): print('%4d s' % (time.time() - T0), *a, flush=True)
P = dict(hip=(0, 0, .98), neck=(0, .01, 1.60), head=(0, -.008, 1.775), shL=(.235, 0, 1.50), shR=(-.235, 0, 1.50), elL=(.275, 0, 1.24), elR=(-.275, 0, 1.24), wrL=(.300, 0, .985), wrR=(-.300, 0, .985),
         hpL=(.105, 0, .96), hpR=(-.105, 0, .96), knL=(.125, 0, .53), knR=(-.125, 0, .53), anL=(.135, 0, .11), anR=(-.135, 0, .11), wingL=(1, 0, .55), wingR=(-1, 0, .55), wn=(0, 1, 0))
reset(); SC = bpy.context.scene; VL = bpy.context.view_layer
def pick(objs, act=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    VL.objects.active = act or objs[0]
def joined(tag, want):
    """one object per bone, as it looks with its edges rounded"""
    out = {}
    for bone, objs in PARTS.items():
        if not want(bone): 
            for o in objs: bpy.data.objects.remove(o)
            continue
        dg = bpy.context.evaluated_depsgraph_get(); new = []
        for o in objs:
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); q = bpy.data.objects.new('j', me); coll().objects.link(q); q['hub'] = o.get('hub', 0); new.append(q)
        for o in objs: bpy.data.objects.remove(o)
        hub = [o for o in new if o['hub']]; rest = [o for o in new if not o['hub']]; pick(rest)
        if len(rest) > 1: bpy.ops.object.join()
        o = rest[0]; o.name = tag + bone; out[bone] = o
        if hub: pick(hub); len(hub) > 1 and bpy.ops.object.join(); hub[0].name = tag + 'Hub'; out['Hub'] = hub[0]
    PARTS.clear(); return out
left = lambda b: not ((b.endswith('R') and b != 'R') or b.startswith('BladeR'))
# the shield's hub sits on the left arm only, so it's kept apart from the arm the right one is copied from
plain = suit.shield
def shield(P):
    n = len(PARTS['ForeArmL']); plain(P)
    for o in PARTS['ForeArmL'][n:]: o['hub'] = 1
suit.shield = shield
suitlib.LIGHT[0] = False; suit.HI[0] = True; suit.build(P); high = joined('H ', left); say('full model', sum(len(o.data.polygons) for o in high.values()), 'faces'); suit.BV.clear()
suitlib.LIGHT[0] = True; suit.HI[0] = False; suitlib.few = lambda n, k, lo: max(lo, int(round(n * KEEP(k)))); KEEP = lambda k: {.5: .55, .36: .42, .34: .5, .45: .6, .4: .5}.get(k, k); suit.few = suitlib.few
suitlib.OPEN[0] = True; suit.build(P); low = joined('L ', left); pivots = {k: v.copy() for k, v in PIVOT.items()}
# Take out what nobody can ever see: faces shut in by the rest of the same piece.
import random; rnd = random.Random(3); DIRS = []
while len(DIRS) < 90:
    v = V((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
    if .1 < v.length < 1: DIRS.append(v.normalized())
for b, o in low.items():
    me = o.data; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces); bm.normal_update(); tree = BVHTree.FromBMesh(bm); gone = []
    for f in bm.faces:
        seen = False; c = f.calc_center_median(); spots = [c] + [c.lerp(v.co, .8) for v in f.verts]
        for s_ in spots:
            for d in DIRS:
                if d.dot(f.normal) < .08: continue
                if tree.ray_cast(s_ + f.normal * .0004, d, .9)[0] is None: seen = True; break
            if seen: break
        if not seen: gone.append(f)
    n = len(bm.faces); bmesh.ops.delete(bm, geom=gone, context='FACES'); bm.to_mesh(me); bm.free(); pick([o]); bpy.ops.object.shade_smooth_by_angle(angle=R(40)); say('piece', b, n, 'to', len(me.polygons))
say('light model, left half', sum(len(o.data.polygons) for o in low.values()))
# One sheet for the lot.
pieces = list(low.values())
ROOM = {'Blade': .62, 'Fan': .38, 'Lance': .7, 'Head': 1.5, 'ForeArm': 1.15, 'Foot': .8, 'Wing': .5, 'Hips': .9}
for b, o in low.items():
    k = next((v for q, v in ROOM.items() if b.startswith(q)), 1); d = o.data.uv_layers.active.data; a = np.empty(len(d) * 2, np.float32); d.foreach_get('uv', a); d.foreach_set('uv', a * k)
pick(pieces); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.0012, shape_method='AABB'); bpy.ops.object.mode_set(mode='OBJECT')
tri = sum(abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(c, c[1:] + c[:1]))) / 2 for o in pieces for c in [[tuple(o.data.uv_layers.active.data[l].uv) for l in p.loop_indices] for p in o.data.polygons]); say('sheet used', round(tri, 3))
say('laid out')
# The full model's paints, each able to show its color, metal or roughness as plain light.
def wire(m):
    n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']; out = next(q for q in n if q.type == 'OUTPUT_MATERIAL'); e = n.new('ShaderNodeEmission'); keep = b.outputs[0]
    ao = n.new('ShaderNodeAmbientOcclusion'); ao.samples = 8; ao.inputs['Distance'].default_value = .022; g = n.new('ShaderNodeGamma'); g.inputs['Gamma'].default_value = 1.3; l.new(ao.outputs['AO'], g.inputs['Color'])
    mx = n.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs['Factor'].default_value = .85; c = b.inputs['Base Color']
    if c.links: l.new(c.links[0].from_socket, mx.inputs[6])
    else: mx.inputs[6].default_value = c.default_value
    l.new(g.outputs['Color'], mx.inputs[7])
    def show(what):
        for k in list(e.inputs['Color'].links): l.remove(k)
        if what == 'n': l.new(keep, out.inputs['Surface']); return
        if what == 'c': l.new(mx.outputs[2], e.inputs['Color'])
        else:
            s = b.inputs['Metallic' if what == 'metal' else 'Roughness']
            if s.links: l.new(s.links[0].from_socket, e.inputs['Color'])
            else: v = s.default_value; e.inputs['Color'].default_value = (v, v, v, 1)
        l.new(e.outputs[0], out.inputs['Surface'])
    return show
shows = [wire(m) for m in MATS.values()]
img = {k: bpy.data.images.new(k, BIG, BIG, float_buffer=False, is_data=k != 'c') for k in ('c', 'n', 'metal', 'rough')}; img['n'].generated_color = (.5, .5, 1, 1); img['c'].generated_color = (.03, .032, .036, 1)
# The light model's own copies of the paints, which hold the sheet being painted.
mine = {}
for o in pieces:
    for s in o.material_slots:
        k = s.material.name
        if k not in mine:
            m = mine[k] = bpy.data.materials.new('low ' + k); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); m.node_tree.nodes.active = t; m['t'] = t.name
        s.material = mine[k]
SC.render.engine = 'CYCLES'; SC.cycles.device = 'CPU'; SC.render.bake.use_selected_to_active = True; SC.render.bake.cage_extrusion = .010; SC.render.bake.max_ray_distance = .030; SC.render.bake.margin = 10; SC.render.bake.use_clear = False
for what, smp in (('n', 1), ('c', 3), ('metal', 1), ('rough', 1)):
    SC.cycles.samples = smp
    for f in shows: f(what)
    for m in mine.values(): m.node_tree.nodes[m['t']].image = img[what]
    for b, o in low.items(): pick([high[b], o], o); bpy.ops.object.bake(type='NORMAL' if what == 'n' else 'EMIT')
    say('baked', what)
import PIL.Image as I
# Painted at twice the size and halved, so thin lines stay whole.
def px(i): a = np.empty(BIG * BIG * 4, np.float32); i.pixels.foreach_get(a); a = a.reshape(SIZE, 2, SIZE, 2, 4).mean((1, 3))[::-1]; return a
def put(a, name): I.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, name + '.png'))
put(px(img['c'])[..., :3], NAME); n_ = px(img['n'])[..., :3] * 2 - 1; n_ /= np.maximum(np.linalg.norm(n_, axis=2, keepdims=True), 1e-5); put(n_ * .5 + .5, NAME + '-n')
m_, r_ = px(img['metal']), px(img['rough']); a = np.zeros((SIZE, SIZE, 4), np.float32); a[..., 0] = m_[..., 0]; a[..., 1] = 1; a[..., 3] = 1 - r_[..., 0]; put(a, NAME + '-m')
# Turn the left half over for the right.
FLIP = Matrix.Diagonal((-1, 1, 1, 1)); 
for b in list(low):
    if not (b.endswith('L') or b.startswith('BladeL')): continue
    o = low[b]; q = o.copy(); q.data = o.data.copy(); coll().objects.link(q); q.data.transform(FLIP); q.data.flip_normals(); r = b[:-1] + 'R' if b.endswith('L') else 'BladeR' + b[6:]; low[r] = q; pivots[r] = V((-pivots[b].x, pivots[b].y, pivots[b].z))
pick([low['Hub'], low['ForeArmL']], low['ForeArmL']); bpy.ops.object.join(); del low['Hub']
SHEET = {'white': 'Plate', 'graph': 'Trim', 'char': 'Trim', 'under': 'Paint', 'copper': 'Metal', 'steel': 'Metal', 'glow': 'Glow', 'hot': 'Hot', 'visor': 'Visor'}; names = {}
for b, o in low.items():
    o.name = o.data.name = b
    for s in o.material_slots:
        k = SHEET[s.material.name[4:]]; names.setdefault(k, None) or names.__setitem__(k, bpy.data.materials.new(k)); s.material = names[k]
    first = {}; remap = [first.setdefault(s.material.name, i) for i, s in enumerate(o.material_slots)]
    for q in o.data.polygons: q.material_index = remap[q.material_index]
    pick([o]); bpy.ops.object.material_slot_remove_unused(); p = pivots[b]; o.data.transform(Matrix.Translation(-p)); o.location = p
say('TRIANGLES', sum(len(o.data.polygons) for o in low.values()), len(low), 'pieces')
for o in high.values(): bpy.data.objects.remove(o)
if '--look' in sys.argv: bpy.ops.wm.save_as_mainfile(filepath='/tmp/' + NAME + '-game.blend')
root = bpy.data.objects.new('bl-' + NAME, None); coll().objects.link(root)
for o in low.values(): o.parent = root
pick(list(low.values()) + [root])
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'bl-' + NAME + '.fbx'), use_selection=True, object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                         bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_tspace=False, add_leaf_bones=False, path_mode='STRIP')
say('done')
