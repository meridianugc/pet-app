# Builds one person: MakeHuman body, photo clothes and hair on the skeleton and clips of the older model.
#   python build.py <name> <folder with the older fbx files> <out folder>
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np, mh2
from looks import LOOKS, BROWS, zones
from isl import islands
name, OLD, OUT = sys.argv[1:4]; L = LOOKS[name]
KEEP = ['Bone', 'Body', 'Hips', 'Abdomen', 'Torso', 'Neck', 'Head'] + [b + '.' + s for s in 'LR' for b in ('Shoulder', 'UpperArm', 'LowerArm', 'Fist', 'UpperLeg', 'LowerLeg', 'Foot')]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=OLD + '/' + name + '.fbx')
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
for o in list(bpy.data.objects):
    if o != arm: bpy.data.objects.remove(o)
for m in list(bpy.data.materials): bpy.data.materials.remove(m)
for a in bpy.data.actions: a.name = a.name.split('|')[-1]; a.use_fake_user = True
rest = {b.name: np.array(arm.matrix_world.to_3x3() @ b.matrix_local.to_3x3()) for b in arm.data.bones}
V = mh2.body(**L['body']); Vb = mh2.to_blender(V); skinf = mh2.FGROUP == 0; ground = Vb[np.unique(mh2.FACES[skinf])][:, 2].min()
want = {b + s.lower(): rest[a + '.' + s][:, 1] for s in 'LR' for a, b in (('UpperArm', 'upperarm_'), ('LowerArm', 'lowerarm_'), ('Fist', 'hand_'), ('UpperLeg', 'thigh_'), ('LowerLeg', 'calf_'))}
POSE = mh2.pose(V, want, 1.8)

# ---- faces: the body moved by its own face muscles ----
import json
FW = json.load(open(mh2.D + 'rigs/default_weights.mhw'))['weights']; DJ = json.load(open(mh2.D + 'rigs/default.mhskel'))['joints']
def fw(b):
    w = np.zeros(len(V))
    for v, k in FW.get(b, []): w[v] = k
    return w
def turn(X, w, at, deg):
    a = np.radians(deg) * w; y, z = X[:, 1] - at[1], X[:, 2] - at[2]; Y = X.copy()      # MakeHuman axes: y up, z front
    Y[:, 1] = at[1] + y * np.cos(a) - z * np.sin(a); Y[:, 2] = at[2] + y * np.sin(a) + z * np.cos(a); return Y
def jt(n): return V[DJ[n]].mean(0)
def blink():
    X = V
    for s in 'LR':
        e = jt('eye.%s____head' % s); X = turn(X, fw('orbicularis03.' + s), e, 27); X = turn(X, fw('orbicularis04.' + s), e, -7)
    return X
def talk(): return turn(V, fw('jaw') + sum(fw(b) for b in ('oris01', 'oris07.L', 'oris07.R', 'tongue00', 'tongue01', 'tongue02', 'tongue03', 'tongue04')).clip(0, 1), jt('jaw____head'), 8)
def smile():
    X = V.copy()
    for s, k in (('L', 1), ('R', -1)):
        w = fw('risorius03.' + s) + .5 * fw('risorius02.' + s) + .8 * fw('oris03.' + s) * 0 + .6 * fw('oris04.' + s) * 0 + .6 * fw('oris07.' + s)
        X += w.clip(0, 1)[:, None] * np.array([k * .05, .06, -.015]); X += fw('levator05.' + s)[:, None] * np.array([k * .02, .04, .02])
    return X
SHAPES = {'Blink': blink(), 'Talk': talk(), 'Smile': smile(), 'GripL': V, 'GripR': V, 'FistL': V, 'FistR': V}
GRIP = {'GripL': mh2.pose(V, want, 1.8, 'l'), 'GripR': mh2.pose(V, want, 1.8, 'r'),      # hands closed round something
        'FistL': mh2.pose(V, want, 1.8, 'l', mh2.PUNCH), 'FistR': mh2.pose(V, want, 1.8, 'r', mh2.PUNCH)}      # and to hit with

QN = [mh2.group_map(n) for n in mh2.GE]
def fit(p, X, pose=None):   # a piece hung on body X, in Blender axes, T-pose, feet on the ground
    P = mh2.to_blender(p.fit(X)) if p else mh2.to_blender(X)
    P = mh2.bend(P, p.weights() if p else mh2.W, pose or POSE); P[:, 2] -= ground; return P

parts = []   # (points, shapes, faces, uvs, material per face, weights, priority)
def add(p, faces, fuv, uv, mats, shapes=False):
    parts.append(dict(P=fit(p, V), S={k: fit(p, X, GRIP.get(k)) for k, X in SHAPES.items()} if shapes else None, f=faces, uv=uv[fuv], m=mats, w=p.weights() if p else mh2.W))
cut = np.zeros(len(V), bool); SK_NECK = mh2.SK['joints']['head____head']
suit = mh2.Proxy('clothes/' + L['suit'] + '/' + L['suit']); shoes = mh2.Proxy('clothes/' + L['shoes'] + '/' + L['shoes'])
if L.get('legs'):     # trousers from another outfit (skirts split open when a person sits)
    legs = mh2.Proxy('clothes/' + L['legs'] + '/' + L['legs']); I = islands(legs); P = mh2.to_blender(legs.fit(V)); P[:, 2] -= ground; LK = np.zeros(len(legs.f), bool)
    for i in np.unique(I):
        k = I == i; u = legs.uv[legs.fuv[k]].reshape(-1, 2); c = P[legs.f[k]].reshape(-1, 3)
        LK |= k & (zones(L['legs'], (u.min(0) + u.max(0)) / 2, (c[:, 2].min() + c[:, 2].max()) / 2) == 'Pants')
for p in (suit, shoes): cut[[c for c in p.cut if c < len(cut)]] = True
f = mh2.FACES[skinf]
# skin at the edge of the clothes sinks a little, so it never shows through
nv = np.zeros_like(V); q = V[f]; fn = np.cross(q[:, 2] - q[:, 0], q[:, 3] - q[:, 1])
for k in range(4): np.add.at(nv, f[:, k], fn)
nv /= np.maximum(np.linalg.norm(nv, axis=1, keepdims=True), 1e-9)
from mathutils.bvhtree import BVHTree
from mathutils import Vector
X = suit.fit(V); FF = [[int(v) for v in dict.fromkeys(q)] for q in suit.f]; X = X.tolist()
if L.get('legs'): FF += [[int(v) + len(X) for v in dict.fromkeys(q)] for q in legs.f[LK]]; X += legs.fit(V).tolist()
tree = BVHTree.FromPolygons(X, FF); body_v = np.unique(f); far = .35
cov = np.zeros(len(V), bool)
for v in body_v: cov[v] = tree.ray_cast(Vector(V[v] - nv[v] * .1), Vector(nv[v]), far + .1)[0] is not None
deep = cov.copy()
for _ in range(2):      # keep a rim of skin inside every sleeve, collar and hem
    bad = ~deep[f].all(1); deep[np.unique(f[bad])] = False
head = V[:, 1] > V[SK_NECK][:, 1].mean(); deep &= ~head; cut |= deep; keep = ~cut[f].all(1)
sink = ((cov | cut) & ~head)[:, None] * nv * .07; V0, S0 = V, SHAPES; V = V0 - sink; SHAPES = {k: x - sink for k, x in S0.items()}
add(None, f[keep], mh2.FUV[skinf][keep], mh2.TEX, ['Skin'] * int(keep.sum()), True); V, SHAPES = V0, S0
I = islands(suit); P = mh2.to_blender(suit.fit(V)); P[:, 2] -= ground; zs = {}
for i in np.unique(I):
    k = I == i; u = suit.uv[suit.fuv[k]].reshape(-1, 2); c = P[suit.f[k]].reshape(-1, 3)
    zs[i] = zones(L['suit'], (u.min(0) + u.max(0)) / 2, (c[:, 2].min() + c[:, 2].max()) / 2) + '_' + L['suit']
zf = [zs[i] for i in I]; k = np.array([not (L.get('legs') and z.startswith('Pants')) for z in zf])
add(suit, suit.f[k], suit.fuv[k], suit.uv, [z for z, on in zip(zf, k) if on])
if L.get('legs'):     # its waist goes away under the shirt
    hem = np.percentile(mh2.to_blender(suit.fit(V))[suit.f[k]][..., 2], 2); lz = mh2.to_blender(legs.fit(V))[:, 2]
    LF = LK & ~(lz[legs.f] > hem + .035).all(1); up = lz > hem - .02
    q = legs.fit(V); mid = q[up].mean(0)
    push = np.where(up[:, None], (mid - q) * np.array([.075, 0, .13]), 0)
    class Tucked:
        def fit(self, X): return legs.fit(X) + push
        def weights(self): return legs.weights()
    add(Tucked(), legs.f[LF], legs.fuv[LF], legs.uv, ['Pants_' + L['legs']] * int(LF.sum()))
k = (mh2.to_blender(shoes.fit(V))[shoes.f][..., 2] - ground).max(1) < .115     # socks end inside the trousers
add(shoes, shoes.f[k], shoes.fuv[k], shoes.uv, ['Shoes_' + L['shoes']] * int(k.sum()))
if L['hair']:
    h = mh2.Proxy('hair/%s/%s' % (L['hair'], L['hair'])); add(h, h.f, h.fuv, h.uv, ['HairCards_hair_' + L['hair']] * len(h.f))
e = mh2.Proxy('eyes/high-poly/high-poly'); uv = e.uv[e.fuv]; k = ~((uv[..., 0].min(1) > .8) & (uv[..., 1].max(1) < .2)); add(e, e.f[k], e.fuv[k], e.uv, ['Eyes'] * int(k.sum()))
b = mh2.Proxy('eyebrows/eyebrow%s/eyebrow%s' % (L['brow'], L['brow'])); i = BROWS.index(L['brow'])
add(b, b.f, b.fuv, np.stack([(b.uv[:, 0] + i % 4) / 4, 1 - (1 - b.uv[:, 1] + i // 4) / 4], 1), ['Lashes'] * len(b.f), True)
s = mh2.Proxy('eyelashes/eyelashes02/eyelashes02'); add(s, s.f, s.fuv, s.uv * .5, ['Lashes'] * len(s.f), True)
t = mh2.Proxy('teeth/teeth_base/teeth_base'); add(t, t.f, t.fuv, t.uv, ['Teeth'] * len(t.f), True)

def mat(n):
    m = bpy.data.materials.get(n) or bpy.data.materials.new(n); return m
def obj(nm, ps, ratio=1.0):
    P = np.concatenate([p['P'] for p in ps]); o0 = np.cumsum([0] + [len(p['P']) for p in ps]); mats = sorted({m for p in ps for m in p['m']})
    F = [[int(v) + o0[i] for v in dict.fromkeys(q)] for i, p in enumerate(ps) for q in p['f']]; UV = [p['uv'][j] for p in ps for j in range(len(p['f']))]
    MI = [mats.index(m) for p in ps for m in p['m']]; used = np.unique(np.concatenate([np.array(q) for q in F])); re = -np.ones(len(P), int); re[used] = np.arange(len(used))
    me = bpy.data.meshes.new(nm); me.from_pydata(P[used].tolist(), [], [[int(re[v]) for v in q] for q in F])
    ul = me.uv_layers.new(name='UVMap'); li = 0
    for pl, u, m in zip(me.polygons, UV, MI):
        pl.material_index = m; pl.use_smooth = True
        for c, t in zip(pl.loop_indices, u): ul.data[c].uv = t
    for m in mats: me.materials.append(mat(m))
    ob = bpy.data.objects.new(nm, me); bpy.context.scene.collection.objects.link(ob)
    W = np.concatenate([p['w'] for p in ps])[used]; Q = np.stack([W[:, [k for k, x in enumerate(QN) if x == n]].sum(1) for n in KEEP], 1); Q[Q < .02] = 0; Q /= np.maximum(Q.sum(1, keepdims=True), 1e-9)
    for k, n in enumerate(KEEP):
        g = ob.vertex_groups.new(name=n)
        for v in np.where(Q[:, k] > 0)[0]: g.add([int(v)], float(Q[v, k]), 'REPLACE')
    if ratio == 1 and any(p['S'] for p in ps):
        ob.shape_key_add(name='Basis')
        for sh in SHAPES:
            S = np.concatenate([p['S'][sh] if p['S'] else p['P'] for p in ps])[used]; kb = ob.shape_key_add(name=sh); kb.value = 0; kb.data.foreach_set('co', S.astype(np.float32).ravel())
    if ratio < 1:
        bpy.context.view_layer.objects.active = ob; d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = ratio; bpy.ops.object.modifier_apply(modifier='d')
    return ob
def join(nm, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); obs[0].name = nm; return obs[0]
body = parts[0]; hairp = [p for p in parts if p['m'][0].startswith('Hair')]; cloth = [p for p in parts if p['m'][0].split('_')[0] in ('Top', 'Under', 'Pants', 'Shoes')]
lods = [obj('Person_LOD0', parts)]
def low(i, r, rh): return join('Person_LOD%d' % i, [obj('t%d' % k, [p], x) for k, (p, x) in enumerate([(body, r), *[(p, r if len(p['f']) < 4000 else r * .6) for p in cloth]] + [(p, rh) for p in hairp] + ([(parts[-3], .3), (parts[-2], .9)] if i == 1 else [(parts[-3], .12)]))])
lods += [low(1, .34, .5), low(2, .1, .3)]
for o in lods:
    m = o.modifiers.new('arm', 'ARMATURE'); m.object = arm; o.parent = arm; o.matrix_parent_inverse = arm.matrix_world.inverted()
    o.data.calc_loop_triangles(); print(name, o.name, 'verts', len(o.data.vertices), 'tris', len(o.data.loop_triangles), [m.name for m in o.data.materials])

# ---- standing still: the old clip half crouches with the hands turned back; stand up straight, palms to the thighs ----
from mathutils import Matrix, Quaternion
def stand(act, legs=True):
    sc = bpy.context.scene; arm.animation_data.action = act; pb = arm.pose.bones; keys = []
    aw = arm.matrix_world; up = (aw.inverted().to_3x3() @ Vector((0, 0, 1))).normalized(); fwd = (aw.inverted().to_3x3() @ Vector((0, -1, 0))).normalized()
    def swing(b, a, c):      # turns a bone about its head so that direction a becomes c
        m = pb[b].matrix.copy(); h = m.to_translation(); q = a.rotation_difference(c).to_matrix().to_4x4()
        pb[b].matrix = Matrix.Translation(h) @ q @ Matrix.Translation(-h) @ m; bpy.context.view_layer.update()
    for fr in range(int(act.frame_range[0]), int(act.frame_range[1]) + 1):
        sc.frame_set(fr); feet = {s: pb['Foot.' + s].matrix.copy() for s in 'LR'}; body = pb['Body'].matrix.copy(); rise = 9
        for s in 'LR' if legs else '':
            h, k, a = pb['UpperLeg.' + s].head, pb['LowerLeg.' + s].head, pb['Foot.' + s].head; full = ((k - h).length + (a - k).length) * .9925; d = a - h; v = d.dot(up); flat = (d - up * v).length
            rise = min(rise, (max(full * full - flat * flat, 0)) ** .5 + v)
        if legs: pb['Body'].matrix = Matrix.Translation(up * rise) @ body; bpy.context.view_layer.update()
        for s in 'LR' if legs else '':
            u, l, f = 'UpperLeg.' + s, 'LowerLeg.' + s, 'Foot.' + s; h, k, a = pb[u].head.copy(), pb[l].head.copy(), pb[f].head.copy(); to = feet[s].to_translation()
            L1, L2 = (k - h).length, (a - k).length; d = to - h; n = min(d.length, (L1 + L2) * .9999); d.normalize(); x = (L1 * L1 - L2 * L2 + n * n) / (2 * n); y = max(L1 * L1 - x * x, 0) ** .5
            pole = (fwd - d * fwd.dot(d)).normalized(); knee = h + d * x + pole * y
            swing(u, k - h, knee - h); swing(l, pb[f].head - pb[l].head, to - pb[l].head); pb[f].matrix = feet[s]; bpy.context.view_layer.update()
        for s in 'LR':
            side = 1 if s == 'L' else -1; out = (aw.inverted().to_3x3() @ Vector((side, 0, 0))).normalized()
            for b, tw in (('LowerArm.' + s, 38), ('Fist.' + s, 30)):        # thumbs forward
                m = pb[b].matrix.copy(); p0 = m.to_translation(); ax = m.to_3x3().col[1].normalized()
                pb[b].matrix = Matrix.Translation(p0) @ Quaternion(ax, np.radians(tw * side * TWIST)).to_matrix().to_4x4() @ Matrix.Translation(-p0) @ m; bpy.context.view_layer.update()
        keys.append((fr, {b.name: (b.location.copy(), b.rotation_quaternion.copy()) for b in pb if b.name.split('.')[0] in (('Body', 'UpperLeg', 'LowerLeg', 'Foot', 'LowerArm', 'Fist') if legs else ('LowerArm', 'Fist'))}))
    for fr, ps in keys:
        for n, (lo, q) in ps.items():
            pb[n].location = lo; pb[n].rotation_quaternion = q; pb[n].keyframe_insert('location', frame=fr); pb[n].keyframe_insert('rotation_quaternion', frame=fr)
TWIST = float(os.environ.get('TWIST', '1')); stand(bpy.data.actions['idle'])
for a in ('walk', 'run'): stand(bpy.data.actions[a], False)
arm.animation_data.action = bpy.data.actions.get('idle')
bpy.ops.wm.save_as_mainfile(filepath=OUT + '/' + name + '.blend')
bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=OUT + '/' + name + '.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
                         bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.5, path_mode='STRIP', mesh_smooth_type='FACE', use_armature_deform_only=True)
