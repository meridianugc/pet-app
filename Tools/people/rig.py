# Build a MakeHuman person rigged with the Quaternius bone names and rest pose, so every
# existing clip and every bit of game code that turns bones by name keeps working.
import sys; sys.path.insert(0, '/root/rh')
import bpy, bmesh, json, math, numpy as np, mhcore as mh
from mathutils import Vector, Matrix, Quaternion

RIG = json.load(open(mh.D + '/rigs/standard/rig.game_engine.json'))
GR = mh.groups()

def link(ob):
    bpy.context.scene.collection.objects.link(ob); return ob

def pos(Vb, spec):
    if spec['strategy'] == 'CUBE': return Vector(mh.joint(Vb, spec['cube_name'], GR))
    return Vector(Vb[spec['vertex_indices']].mean(0))

def make_mesh(name, Vb, faces, uvs=None, smooth=True):
    used = sorted({v for f in faces for v in f})
    remap = {v: k for k, v in enumerate(used)}
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(Vb[v]) for v in used], [], [[remap[v] for v in f] for f in faces])
    if uvs is not None:
        uvl = me.uv_layers.new(name='UVMap')
        k = 0
        for p, fuv in zip(me.polygons, uvs):
            for li, t in zip(p.loop_indices, fuv): uvl.data[li].uv = t
    for p in me.polygons: p.use_smooth = smooth
    ob = link(bpy.data.objects.new(name, me))
    return ob, used

def mh_armature(Vb):
    """The MakeHuman game-engine skeleton at this body's joints (temporary, for posing)."""
    ad = bpy.data.armatures.new('mhrig'); ob = link(bpy.data.objects.new('mhrig', ad))
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    for n, b in RIG.items():
        eb = ad.edit_bones.new(n); eb.head = pos(Vb, b['head']); eb.tail = pos(Vb, b['tail'])
        if (eb.tail - eb.head).length < 1e-4: eb.tail = eb.head + Vector((0, 0, 0.05))
        eb.roll = b['roll']
    for n, b in RIG.items():
        if b['parent']: ad.edit_bones[n].parent = ad.edit_bones[b['parent']]
    bpy.ops.object.mode_set(mode='OBJECT')
    return ob

def skin(ob, used, arm, W):
    inv = {v: k for k, v in enumerate(used)}
    for bone, lst in W.items():
        vg = None
        for vi, w in lst:
            k = inv.get(vi)
            if k is None: continue
            if vg is None: vg = ob.vertex_groups.get(bone) or ob.vertex_groups.new(name=bone)
            vg.add([k], w, 'REPLACE')
    m = ob.modifiers.new('arm', 'ARMATURE'); m.object = arm
    ob.parent = arm

def transfer_weights(src, dst, arm):
    for g in src.vertex_groups:
        if dst.vertex_groups.get(g.name) is None: dst.vertex_groups.new(name=g.name)
    m = dst.modifiers.new('dt', 'DATA_TRANSFER'); m.object = src
    m.use_vert_data = True; m.data_types_verts = {'VGROUP_WEIGHTS'}; m.vert_mapping = 'POLYINTERP_NEAREST'
    m.layers_vgroup_select_src = 'ALL'; m.layers_vgroup_select_dst = 'NAME'
    bpy.context.view_layer.objects.active = dst
    bpy.ops.object.modifier_apply(modifier=m.name)
    a = dst.modifiers.new('arm', 'ARMATURE'); a.object = arm
    dst.parent = arm

def align_pose(arm, targets):
    """Turn bones (parents first) so each points along a target direction (armature space)."""
    order = [b.name for b in arm.data.bones]  # bones come parents-first
    for n in order:
        if n not in targets: continue
        pb = arm.pose.bones[n]
        bpy.context.view_layer.update()
        M = pb.matrix.copy()
        cur = (M.to_3x3() @ Vector((0, 1, 0))).normalized()
        want = Vector(targets[n]).normalized()
        q = cur.rotation_difference(want)
        R = q.to_matrix().to_4x4()
        head = M.translation.copy()
        pb.matrix = Matrix.Translation(head) @ R @ Matrix.Translation(-head) @ M
    bpy.context.view_layer.update()

def apply_rest(arm, meshes):
    for ob in meshes:
        bpy.context.view_layer.objects.active = ob
        for m in list(ob.modifiers):
            if m.type == 'ARMATURE': bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='POSE'); bpy.ops.pose.armature_apply(selected=False); bpy.ops.object.mode_set(mode='OBJECT')
    for ob in meshes:
        a = ob.modifiers.new('arm', 'ARMATURE'); a.object = arm
