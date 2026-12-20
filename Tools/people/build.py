import sys, os; sys.path.insert(0, '/root/rh')
import bpy, json, math, numpy as np, mhcore as mh
from mathutils import Vector, Matrix, Quaternion
from rig import *

PEOPLE = '/root/rh/orig/'
CLIPS = ['Idle', 'Walk', 'Run', 'SitDown', 'StandUp', 'PickUp', 'Victory', 'Punch', 'Walk_Carry', 'Defeat', 'Jump', 'Death', 'RecieveHit', 'Shoot_OneHanded', 'Roll']
KEEP = ['Bone', 'Body', 'Hips', 'Abdomen', 'Torso', 'Neck', 'Head', 'Shoulder.L', 'UpperArm.L', 'LowerArm.L', 'Fist.L', 'Shoulder.R', 'UpperArm.R', 'LowerArm.R', 'Fist.R',
        'UpperLeg.L', 'LowerLeg.L', 'Foot.L', 'UpperLeg.R', 'LowerLeg.R', 'Foot.R']
PARENT = {'Bone': None, 'Body': 'Bone', 'Hips': 'Body', 'Abdomen': 'Hips', 'Torso': 'Abdomen', 'Neck': 'Torso', 'Head': 'Neck',
          'UpperLeg.L': 'Body', 'LowerLeg.L': 'UpperLeg.L', 'Foot.L': 'LowerLeg.L', 'UpperLeg.R': 'Body', 'LowerLeg.R': 'UpperLeg.R', 'Foot.R': 'LowerLeg.R'}
for s in 'LR': PARENT.update({'Shoulder.' + s: 'Torso', 'UpperArm.' + s: 'Shoulder.' + s, 'LowerArm.' + s: 'UpperArm.' + s, 'Fist.' + s: 'LowerArm.' + s})

def group_map(n):
    """MakeHuman bone -> Quaternius bone."""
    if n == 'pelvis': return 'Hips'
    if n in ('spine_01', 'spine_02'): return 'Abdomen'
    if n == 'spine_03': return 'Torso'
    if n == 'neck_01': return 'Neck'
    if n == 'head': return 'Head'
    if n == 'Root': return 'Hips'
    s = 'L' if n.endswith('_l') else 'R'
    base = n[:-2]
    return {'clavicle': 'Shoulder', 'upperarm': 'UpperArm', 'lowerarm': 'LowerArm', 'thigh': 'UpperLeg', 'calf': 'LowerLeg', 'foot': 'Foot', 'ball': 'Foot'}.get(base, 'Fist') + '.' + s

def load_q(model):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=PEOPLE + model + '.fbx')
    new = [o for o in bpy.data.objects if o not in before]
    arm = [o for o in new if o.type == 'ARMATURE'][0]
    for o in new:
        if o.type == 'MESH': o.hide_render = True
    for m in list(bpy.data.materials):
        if not m.name.startswith('Q_'): m.name = 'Q_' + m.name
    return arm

def build(cfg):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    q = load_q(cfg['source'])
    qrest = {b.name: b.matrix_local.copy() for b in q.data.bones}
    # ---- body ----
    V, VT, F, FT, G = mh.base()
    Vmh = mh.body(**cfg['body'])
    Vb = mh.to_blender(Vmh)
    body_idx = [i for i, g in enumerate(G) if g == 'body']
    Vb[:, 2] -= Vb[mh.group_verts('body', GR)][:, 2].min() if False else 0
    ground = Vb[[v for i in body_idx for v in F[i]]][:, 2].min()
    Vb[:, 2] -= ground
    arm = mh_armature(Vb)
    W = mh.weights()
    parts = []
    body, used = make_mesh('Body', Vb, [F[i] for i in body_idx], [[VT[t] for t in FT[i]] for i in body_idx])
    skin(body, used, arm, W); parts.append(body)
    body['ground'] = float(ground)
    if cfg.get('dress'): parts += [o for o in cfg['dress'](Vb, Vmh, arm, body) if o is not None]
    # ---- pose MakeHuman's A-pose into the T-pose the clips were made for ----
    tgt = {}
    qd = lambda n: (qrest[n].to_3x3() @ Vector((0, 1, 0))).normalized()
    for s, m in (('L', 'l'), ('R', 'r')):
        tgt['upperarm_' + m] = qd('UpperArm.' + s); tgt['lowerarm_' + m] = qd('LowerArm.' + s); tgt['hand_' + m] = qd('Fist.' + s)
        tgt['thigh_' + m] = qd('UpperLeg.' + s); tgt['calf_' + m] = qd('LowerLeg.' + s)
    align_pose(arm, tgt)
    # relaxed fingers
    for pb in arm.pose.bones:
        n = pb.name
        if any(n.startswith(f) for f in ('index', 'middle', 'ring', 'pinky')):
            seg = int(n.split('_')[1]); ang = {1: 12, 2: 18, 3: 14}[seg] + (4 if n.startswith(('ring', 'pinky')) else 0)
            pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        elif n.startswith('thumb'):
            pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(8), 0, 0)
    bpy.context.view_layer.update()
    apply_rest(arm, parts)
    bpy.context.view_layer.update()
    J = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in arm.data.bones}
    # ---- the final skeleton, Quaternius names and axes ----
    ad = bpy.data.armatures.new('CharacterArmature'); fin = link(bpy.data.objects.new('CharacterArmature', ad))
    def H(n): return J[n][0]
    def T(n): return J[n][1]
    top = max(v[2] for v in (body.matrix_world @ vv.co for vv in body.data.vertices))
    place = {
        'Bone': (Vector((0, 0, 0)), Vector((0, 0, 0.45))),
        'Body': (H('pelvis'), H('pelvis') + Vector((0, 0, 0.11))),
        'Hips': (H('pelvis') - Vector((0, 0, 0.035)), H('spine_02')),
        'Abdomen': (H('spine_02'), H('spine_03')),
        'Torso': (H('spine_03'), H('neck_01') - Vector((0, 0, 0.05))),
        'Neck': (H('neck_01'), H('head')),
        'Head': (H('head'), Vector((H('head').x, H('head').y, top))),
    }
    for s, m in (('L', 'l'), ('R', 'r')):
        place['Shoulder.' + s] = (H('clavicle_' + m), H('upperarm_' + m))
        place['UpperArm.' + s] = (H('upperarm_' + m), H('lowerarm_' + m))
        place['LowerArm.' + s] = (H('lowerarm_' + m), H('hand_' + m))
        place['Fist.' + s] = (H('hand_' + m), T('middle_03_' + m))
        place['UpperLeg.' + s] = (H('thigh_' + m), H('calf_' + m))
        place['LowerLeg.' + s] = (H('calf_' + m), H('foot_' + m))
        place['Foot.' + s] = (H('foot_' + m), T('ball_' + m))
    bpy.context.view_layer.objects.active = fin
    bpy.ops.object.mode_set(mode='EDIT')
    for n in KEEP:
        h, t = place[n]
        eb = ad.edit_bones.new(n)
        R = qrest[n].to_3x3()
        eb.head = (0, 0, 0); eb.tail = (0, 1, 0)
        eb.matrix = Matrix.Translation(h) @ R.to_4x4()
        eb.length = max(0.03, (t - h).length)
    for n in KEEP:
        if PARENT[n]: ad.edit_bones[n].parent = ad.edit_bones[PARENT[n]]
    bpy.ops.object.mode_set(mode='OBJECT')
    frest = {b.name: b.matrix_local.copy() for b in ad.bones}
    # ---- weights onto the new bones ----
    for ob in parts:
        names = {g.index: group_map(g.name) for g in ob.vertex_groups}
        acc = {}
        for v in ob.data.vertices:
            d = {}
            for g in v.groups:
                tn = names[g.group]; d[tn] = d.get(tn, 0) + g.weight
            acc[v.index] = d
        for g in list(ob.vertex_groups): ob.vertex_groups.remove(g)
        vg = {n: ob.vertex_groups.new(name=n) for n in KEEP}
        for vi, d in acc.items():
            tot = sum(d.values()) or 1
            for n, w in d.items():
                if w > 1e-4: vg[n].add([vi], w / tot, 'REPLACE')
        for m in ob.modifiers:
            if m.type == 'ARMATURE': m.object = fin
        ob.parent = fin
    bpy.data.objects.remove(arm)
    # ---- clips ----
    k = frest['Body'].translation.z / qrest['Body'].translation.z
    fin.animation_data_create()
    order = KEEP
    for clip in CLIPS:
        src = bpy.data.actions.get('CharacterArmature|CharacterArmature|' + clip)
        if src is None: print('missing', clip); continue
        q.animation_data.action = src
        try: q.animation_data.action_slot = src.slots[0]
        except Exception: pass
        f0, f1 = [int(round(x)) for x in src.frame_range]
        act = bpy.data.actions.new(clip.lower()); act.use_fake_user = True
        fin.animation_data.action = act
        prev = {}
        for f in range(f0, f1 + 1):
            bpy.context.scene.frame_set(f)
            P = {}
            for n in order:
                S = q.pose.bones[n].matrix
                L = frest[n]
                par = PARENT[n]
                base = (P[par] @ frest[par].inverted() @ L) if par else L
                if n in ('Bone', 'Body'):
                    head = S.translation * k if n == 'Body' else S.translation
                else:
                    head = base.translation
                Pn = Matrix.Translation(head) @ S.to_quaternion().to_matrix().to_4x4()
                P[n] = Pn
                B = base.inverted() @ Pn
                pb = fin.pose.bones[n]
                pb.rotation_mode = 'QUATERNION'
                rq = B.to_quaternion()
                if n in prev and prev[n].dot(rq) < 0: rq.negate()
                prev[n] = rq
                pb.rotation_quaternion = rq
                pb.keyframe_insert('rotation_quaternion', frame=f - f0, group=n)
                if n in ('Bone', 'Body'):
                    pb.location = B.translation
                    pb.keyframe_insert('location', frame=f - f0, group=n)
    # drop the source
    for o in list(bpy.data.objects):
        if o == q or o.parent == q: bpy.data.objects.remove(o)
    for a in list(bpy.data.actions):
        if a.name.startswith('CharacterArmature|'): bpy.data.actions.remove(a)
    fin.name = 'CharacterArmature'; fin.data.name = 'CharacterArmature'
    fin.animation_data.action = bpy.data.actions['idle']
    return fin, parts

if __name__ == '__main__':
    cfg = dict(source='Casual_Male', body=dict(gender=1.0, muscle=0.6, weight=0.45, height=0.55, proportions=0.9))
    fin, parts = build(cfg)
    bpy.ops.wm.save_as_mainfile(filepath='/tmp/rh_test.blend')
    print('actions', [a.name for a in bpy.data.actions])
