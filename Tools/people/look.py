# Looks for the realistic people: skin paint, eyes, lashes, hair and clothes.
import sys; sys.path.insert(0, '/root/rh')
import bpy, bmesh, math, numpy as np, mhcore as mh
from mathutils import Vector
from rig import make_mesh, link, transfer_weights, RIG, pos, GR
TEX = '/root/rh/tex/'
EYES = '/tmp/ext/mh/makehuman/data/eyes/'

def img(path):
    for i in bpy.data.images:
        if i.filepath == path: return i
    return bpy.data.images.load(path)

def material(name, color=(0.8, 0.8, 0.8), tex=None, rough=0.7, alpha=False, uv='UVMap'):
    m = bpy.data.materials.get(name)
    if m: return m
    if tex and not alpha:
        i = img(tex); i.alpha_mode = 'NONE'
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; p = nt.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = (*color, 1); p.inputs['Roughness'].default_value = rough
    if tex:
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = img(tex)
        if alpha: t.image.alpha_mode = 'STRAIGHT'
        mul = nt.nodes.new('ShaderNodeMixRGB'); mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1
        mul.inputs[1].default_value = (*color, 1)
        nt.links.new(t.outputs['Color'], mul.inputs[2]); nt.links.new(mul.outputs[0], p.inputs['Base Color'])
        if alpha:
            nt.links.new(t.outputs['Alpha'], p.inputs['Alpha'])
            try: m.blend_method = 'CLIP'
            except Exception: pass
    return m

def J(Vb, name): return Vector(mh.joint(Vb, name, GR))
def bonepos(Vb, b): return pos(Vb, RIG[b]['head'])

class Frame:
    """Key heights and points of this body (A-pose, meters, feet at 0)."""
    def __init__(self, Vb):
        self.pelvis = bonepos(Vb, 'pelvis'); self.spine2 = bonepos(Vb, 'spine_02'); self.spine3 = bonepos(Vb, 'spine_03')
        self.neck = bonepos(Vb, 'neck_01'); self.head = bonepos(Vb, 'head'); self.head2 = J(Vb, 'joint-head-2')
        self.eyeL = J(Vb, 'joint-l-eye'); self.eyeR = J(Vb, 'joint-r-eye'); self.mouth = J(Vb, 'joint-mouth'); self.jaw = J(Vb, 'joint-jaw')
        self.sh = {s: bonepos(Vb, 'upperarm_' + s) for s in 'lr'}
        self.el = {s: bonepos(Vb, 'lowerarm_' + s) for s in 'lr'}
        self.wr = {s: bonepos(Vb, 'hand_' + s) for s in 'lr'}
        self.hip = {s: bonepos(Vb, 'thigh_' + s) for s in 'lr'}
        self.knee = {s: bonepos(Vb, 'calf_' + s) for s in 'lr'}
        self.ank = {s: bonepos(Vb, 'foot_' + s) for s in 'lr'}
        self.waist = self.pelvis.z + 0.6 * (self.spine2.z - self.pelvis.z)

    kd = None
    def set_body(self, body):
        from mathutils import kdtree
        me = body.data
        Frame.kd = kdtree.KDTree(len(me.vertices)); Frame.dom = []
        names = {g.index: g.name for g in body.vertex_groups}
        for v in me.vertices:
            Frame.kd.insert(v.co, v.index)
            best = max(v.groups, key=lambda g: g.weight, default=None)
            Frame.dom.append(names[best.group] if best else '')
        Frame.kd.balance()
    def bone(self, c):
        co, i, d = Frame.kd.find(c); return Frame.dom[i]

    def arm_t(self, c):
        s = 'l' if c.x > 0 else 'r'
        if Frame.kd is not None and not self.bone(c).startswith(('upperarm', 'lowerarm', 'hand', 'thumb', 'index', 'middle', 'ring', 'pinky')): return -1
        a, b = self.sh[s], self.wr[s]
        if abs(c.x) < abs(a.x) - 0.02: return -1
        d = b - a; t = (c - a).dot(d) / d.length_squared
        if t > 0 and (c - (a + d * min(t, 1.0))).length > 0.11: return -1
        return t
    def leg_s(self, c):
        s = 'l' if c.x > 0 else 'r'
        return (self.hip[s].z - c.z) / (self.hip[s].z - self.ank[s].z)

def face_centroids(ob):
    return [ob.matrix_world @ p.center for p in ob.data.polygons]

def keep_faces(ob, pred):
    bm = bmesh.new(); bm.from_mesh(ob.data)
    kill = [f for f in bm.faces if not pred(f.calc_center_median())]
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    bm.to_mesh(ob.data); bm.free()

def inflate(ob, d, fn=None):
    me = ob.data
    me.update()
    for v in me.vertices:
        k = d if fn is None else fn(v.co, d)
        v.co = v.co + v.normal * k

def solidify(ob, t):
    m = ob.modifiers.new('sol', 'SOLIDIFY'); m.thickness = t; m.offset = -1; m.use_rim = True
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier=m.name)

def smooth(ob, n=1, f=0.5):
    m = ob.modifiers.new('sm', 'SMOOTH'); m.iterations = n; m.factor = f
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier=m.name)

def cube_uv(ob, scale=1.0):
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True)
    if not ob.data.uv_layers: ob.data.uv_layers.new(name='UVMap')
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.cube_project(cube_size=scale, correct_aspect=False)
    bpy.ops.object.mode_set(mode='OBJECT')

def group_mesh(name, Vb, group):
    V, VT, F, FT, G = mh.base()
    idx = [i for i, g in enumerate(G) if g == group]
    ob, used = make_mesh(name, Vb, [F[i] for i in idx], [[VT[t] for t in FT[i]] for i in idx])
    return ob

def body_copy(name, body):
    me = body.data.copy(); ob = link(bpy.data.objects.new(name, me))
    for g in list(ob.vertex_groups): ob.vertex_groups.remove(g)
    for m in list(ob.modifiers): ob.modifiers.remove(m)
    ob.parent = None
    return ob

def finish(ob, arm, body, mat, head_only=False):
    ob.data.materials.clear(); ob.data.materials.append(mat)
    if head_only:
        vg = ob.vertex_groups.new(name='head'); vg.add(list(range(len(ob.data.vertices))), 1.0, 'REPLACE')
        a = ob.modifiers.new('arm', 'ARMATURE'); a.object = arm; ob.parent = arm
    else:
        transfer_weights(body, ob, arm)
    return ob

def cut_body(body, pred):
    """Hide the skin under clothes (stops it poking through)."""
    keep_faces(body, lambda c: not pred(c))

# ---------------- skin ----------------
def paint_skin(body, Vb, look):
    fr = Frame(Vb)
    me = body.data
    col = me.color_attributes.new('paint', 'FLOAT_COLOR', 'POINT')
    male = look.get('male', True)
    for v in me.vertices:
        c = v.co
        r, g, b = 1.0, 1.0, 1.0
        # warmth on cheeks, nose, ears, knuckles
        for e in (fr.eyeL, fr.eyeR):
            ch = e + Vector((0.0 if False else (0.01 if e.x > 0 else -0.01), -0.01, -0.035))
            d = (c - ch).length
            k = max(0, 1 - d / 0.03) * 0.10
            r -= k * 0.1; g -= k * 0.9; b -= k * 0.7
        nose = (fr.eyeL + fr.eyeR) / 2 + Vector((0, -0.035, -0.035))
        k = max(0, 1 - (c - nose).length / 0.022) * 0.08; g -= k; b -= k * 0.8
        # brows: an arc above each eye
        for e in (fr.eyeL, fr.eyeR):
            sgn = 1 if e.x > 0 else -1
            u = (c.x - e.x) * sgn          # + outward
            front = c.y < e.y + 0.02
            inner = -0.016 if male else -0.013
            if front and inner < u < 0.034:
                arc = e.z + 0.021 + 0.006 * math.cos((u - 0.004) / 0.03 * 1.4) - (0.003 if u > 0.022 else 0)
                thick = (0.0068 if male else 0.0052) * (1.15 - max(0, u) / 0.05) + (0.0022 if male else 0)
                dz = abs(c.z - arc)
                if dz < thick:
                    k = min(1, (1 - dz / thick) ** 0.45 * 1.25) * (0.95 if male else 0.8) * min(1, (u - inner) / 0.01) * min(1, (0.034 - u) / 0.008)
                    r -= k * 0.78; g -= k * 0.81; b -= k * 0.82
        # stubble shadow for men: upper lip, chin, jaw line
        if male and look.get('stubble', 0.0) > 0:
            ez = fr.eyeL.z
            front = c.y < fr.eyeL.y + 0.03
            if front and ez - 0.118 < c.z < ez - 0.047 and abs(c.x) < 0.07:
                lips = abs(c.z - (ez - 0.068)) < 0.009 and abs(c.x) < 0.026
                nose = c.z > ez - 0.058 and abs(c.x) < 0.017 and c.y < fr.eyeL.y - 0.035
                if not lips and not nose:
                    k = look['stubble'] * min(1, (0.07 - abs(c.x)) / 0.02) * min(1, (c.z - (ez - 0.118)) / 0.015)
                    r -= k * 0.5; g -= k * 0.5; b -= k * 0.48
        hs = look.get('hair')
        if hs and hs != 'bald' and hair_on(fr, c, hs, slack=0.012):
            k = 0.55 if hair_on(fr, c, hs) else 0.3
            hc = look.get('hair_color', (0.1, 0.07, 0.05))
            r = r * (1 - k) + k * min(1, hc[0] * 3); g = g * (1 - k) + k * min(1, hc[1] * 3); b = b * (1 - k) + k * min(1, hc[2] * 3)
        col.data[v.index].color = (max(r, 0), max(g, 0), max(b, 0), 1)
    return col

def bake_skin(body, size, out):
    """Bakes painted vertex colours + UV masks (lips, eyelids, nails) + pores into one texture."""
    m = bpy.data.materials.new('bake'); m.use_nodes = True; nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    o = nt.nodes.new('ShaderNodeOutputMaterial'); em = nt.nodes.new('ShaderNodeEmission')
    vc = nt.nodes.new('ShaderNodeAttribute'); vc.attribute_name = 'paint'
    def mask(name):
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = img(mh.D + '/textures/' + name); t.image.colorspace_settings.name = 'Non-Color'; return t
    lips, lids, nails = mask('mpfb_lips.jpg'), mask('mpfb_eyelids.jpg'), mask('mpfb_fingernails.jpg')
    noise = nt.nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 900; noise.inputs['Detail'].default_value = 4
    noise2 = nt.nodes.new('ShaderNodeTexNoise'); noise2.inputs['Scale'].default_value = 60
    tc = nt.nodes.new('ShaderNodeTexCoord')
    nt.links.new(tc.outputs['Object'], noise.inputs['Vector']); nt.links.new(tc.outputs['Object'], noise2.inputs['Vector'])
    def mix(a, b, fac, mode='MIX'):
        mx = nt.nodes.new('ShaderNodeMixRGB'); mx.blend_type = mode
        if isinstance(fac, float): mx.inputs[0].default_value = fac
        else: nt.links.new(fac, mx.inputs[0])
        for i, x in ((1, a), (2, b)):
            if isinstance(x, tuple): mx.inputs[i].default_value = x
            else: nt.links.new(x, mx.inputs[i])
        return mx.outputs[0]
    c = vc.outputs['Color']
    c = mix(c, (0.80, 0.52, 0.52, 1), lips.outputs['Color'], 'MULTIPLY')
    c = mix(c, (0.86, 0.78, 0.76, 1), lids.outputs['Color'], 'MULTIPLY')
    c = mix(c, (1.0, 0.88, 0.86, 1), nails.outputs['Color'], 'MIX')
    # pores and blotches, very subtle
    nz = nt.nodes.new('ShaderNodeMapRange'); nz.inputs['To Min'].default_value = 0.955; nz.inputs['To Max'].default_value = 1.0
    nt.links.new(noise.outputs['Fac'], nz.inputs['Value'])
    c = mix(c, nz.outputs[0], 1.0, 'MULTIPLY')
    nz2 = nt.nodes.new('ShaderNodeMapRange'); nz2.inputs['To Min'].default_value = 0.96; nz2.inputs['To Max'].default_value = 1.0
    nt.links.new(noise2.outputs['Fac'], nz2.inputs['Value'])
    c = mix(c, nz2.outputs[0], 1.0, 'MULTIPLY')
    nt.links.new(c, em.inputs['Color']); nt.links.new(em.outputs[0], o.inputs['Surface'])
    im = bpy.data.images.new('skinbake', size, size)
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; nt.nodes.active = t
    body.data.materials.clear(); body.data.materials.append(m)
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 4; sc.cycles.bake_type = 'EMIT'
    sc.render.bake.margin = 8
    for ob in bpy.context.selected_objects: ob.select_set(False)
    body.select_set(True); bpy.context.view_layer.objects.active = body
    bpy.ops.object.bake(type='EMIT')
    im.filepath_raw = out; im.file_format = 'PNG'; im.save()
    bpy.data.images.remove(im)
    body.data.materials.clear()
    bpy.data.materials.remove(m)
    return out

# ---------------- eyes & lashes ----------------
def eyes(Vmh, arm, body, iris=None):
    V0, VT, F, FT, G = mh.base()
    lines = open(EYES + 'high-poly/high-poly.mhclo').read().split('\n')
    sc = {}
    refs = []; started = False
    for ln in lines:
        s = ln.split()
        if not s: continue
        if s[0] in ('x_scale', 'y_scale', 'z_scale'): sc[s[0][0]] = (int(s[1]), int(s[2]), float(s[3]))
        elif s[0] == 'verts': started = True
        elif started and len(s) == 9: refs.append(s)
        elif started and len(s) == 1:
            refs.append([s[0]] + ['0'] * 2 + ['1', '0', '0'] + ['0'] * 3)
    def scale(ax, i):
        a, b, d = sc[ax]; return abs(Vmh[a][i] - Vmh[b][i]) / d
    sx, sy, sz = scale('x', 0), scale('y', 1), scale('z', 2)
    P = []
    for s in refs:
        v = [int(s[0]), int(s[1]), int(s[2])]; w = [float(x) for x in s[3:6]]; o = [float(x) for x in s[6:9]]
        p = Vmh[v[0]] * w[0] + Vmh[v[1]] * w[1] + Vmh[v[2]] * w[2] + np.array([o[0] * sx, o[1] * sy, o[2] * sz])
        P.append(p)
    P = mh.to_blender(np.array(P))
    gnd = body.matrix_world.translation.z
    Ve, VTe, Fe, FTe, Ge = mh.load_obj(EYES + 'high-poly/high-poly.obj')
    shift = body.get('ground', 0.0)
    P[:, 2] -= shift
    keepf = [i for i, ft in enumerate(FTe) if not (min(VTe[t][0] for t in ft) > 0.8 and max(VTe[t][1] for t in ft) < 0.2)]   # drop the clear cornea shell
    print('eye refs', len(refs), len(P), 'faces', len(Fe), len(keepf))
    ob, used = make_mesh('Eyes', P, [Fe[i] for i in keepf], [[VTe[t] for t in FTe[i]] for i in keepf])
    m = material('Eyes', (1, 1, 1), EYES + 'materials/brown_eye.png', rough=0.15)
    return finish(ob, arm, body, m, head_only=True)

def lashes(Vb, arm, body):
    obs = []
    for g in ('helper-l-eyelashes-1', 'helper-l-eyelashes-2', 'helper-r-eyelashes-1', 'helper-r-eyelashes-2'):
        obs.append(group_mesh('Lashes', Vb, g))
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join()
    ob = obs[0]
    for p in ob.data.polygons: p.use_smooth = False
    return finish(ob, arm, body, material('Lashes', (0.05, 0.04, 0.04), rough=0.6), head_only=True)

# ---------------- hair ----------------
def head_local(fr, c):
    """Head-centred coords: x right, y forward(-Y in Blender is front), z up; origin mid-head."""
    o = (fr.eyeL + fr.eyeR) / 2 + Vector((0, 0.045, 0.0))
    return c - o

def hair_on(fr, c, style, slack=0.0):
    """Is this point of the head under the hair? A hairline that runs round the head by angle."""
    if style in (None, 'bald'): return False
    if c.z < fr.neck.z + 0.01: return False
    o = (fr.eyeL + fr.eyeR) / 2 + Vector((0, 0.075, 0.0))
    h = c - o
    phi = abs(math.degrees(math.atan2(h.x, -h.y)))   # 0 front, 90 side, 180 back
    ez = fr.eyeL.z
    lift = {'buzz': 0.006, 'short': 0.0, 'long': -0.004, 'bun': -0.002}.get(style, 0)
    pts = [(0, ez + 0.058), (28, ez + 0.056), (45, ez + 0.040), (62, ez + 0.030), (75, ez + 0.022), (95, ez + 0.026), (118, ez + 0.0), (140, fr.neck.z + 0.065), (180, fr.neck.z + (0.05 if style in ('short', 'buzz') else 0.03))]
    for (a0, z0), (a1, z1) in zip(pts, pts[1:]):
        if a0 <= phi <= a1:
            line = z0 + (z1 - z0) * (phi - a0) / (a1 - a0); break
    # ears stick out: leave them bare
    if 60 < phi < 125 and ez - 0.045 < c.z < ez + 0.022 and abs(h.x) > 0.072: return False
    return c.z > line + lift - slack

def hair_cap(Vb, arm, body, style='short', color=(0.2, 0.15, 0.1)):
    fr = Frame(Vb)
    ob = body_copy('HairCap', body)
    eyez = fr.eyeL.z
    on = lambda c: hair_on(fr, c, style)
    keep_faces(ob, on)
    bm = bmesh.new(); bm.from_mesh(ob.data); relax_boundary(bm, 10); bm.to_mesh(ob.data); bm.free()
    if style == 'buzz': d = lambda co, d: 0.0025
    elif style == 'short':
        def d(co, dd):
            h = head_local(fr, co); top = max(0, (co.z - eyez - 0.04) / 0.09)
            return 0.004 + 0.012 * top + (0.004 if h.y < -0.04 and co.z > eyez + 0.07 else 0)
    else:
        def d(co, dd):
            top = max(0, (co.z - eyez - 0.03) / 0.1); return 0.006 + 0.01 * top
    inflate(ob, 0, d)
    smooth(ob, 2, 0.5)
    # strands run from the crown down: spherical UVs
    me = ob.data
    if not me.uv_layers: me.uv_layers.new(name='UVMap')
    uvl = me.uv_layers[0]
    o = (fr.eyeL + fr.eyeR) / 2 + Vector((0, 0.045, 0.0))
    for p in me.polygons:
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co - o
            u = (math.atan2(co.x, -co.y) / math.pi + 1) * 1.5
            v = co.z * 4.0
            uvl.data[li].uv = (u, v)
    solidify(ob, 0.002)
    m = material('Hair', color, TEX + 'hair_cap.png', rough=0.45)
    return finish(ob, arm, body, m, head_only=True)

def hair_long(Vb, arm, body, color=(0.2, 0.15, 0.1), length=1.0):
    fr = Frame(Vb)
    ob = group_mesh('HairCards', Vb, 'helper-hair')
    ez = fr.eyeL.z
    def keep(c):
        if c.y < fr.eyeL.y + 0.035 and abs(c.x) < 0.085 and c.z < ez + 0.04: return False   # never over the face
        if c.z < fr.mouth.z - 0.02 and c.y < fr.neck.y - 0.01: return False                 # nothing hanging over the chest
        return True
    keep_faces(ob, keep)
    if length < 1.0:
        top = max(v.co.z for v in ob.data.vertices)
        keep_faces(ob, lambda c: c.z > top - (top - fr.spine3.z) * length)
    # lie on top of the shoulders and back, never inside them
    for v in ob.data.vertices:
        drop = fr.neck.z + 0.03 - v.co.z
        if drop > 0: v.co.y += min(0.045, drop * 0.5); v.co.z += min(0.015, drop * 0.2) if abs(v.co.x) > 0.08 else 0
    # a second, slightly smaller and turned layer underneath fills the gaps between the cards
    o = (fr.eyeL + fr.eyeR) / 2 + Vector((0, 0.075, 0.0))
    bm = bmesh.new(); bm.from_mesh(ob.data)
    geo = bmesh.ops.duplicate(bm, geom=list(bm.faces))['geom']
    from mathutils import Matrix
    R = Matrix.Translation(o) @ Matrix.Rotation(math.radians(5), 4, 'Z') @ Matrix.Diagonal((0.95, 0.95, 1.0, 1.0)) @ Matrix.Translation(-o)
    for v in [g for g in geo if isinstance(g, bmesh.types.BMVert)]: v.co = R @ v.co
    bm.to_mesh(ob.data); bm.free()
    m = material('HairCards', color, TEX + 'hair_cards.png', rough=0.45, alpha=True)
    return finish(ob, arm, body, m, head_only=True)

def hair_bun(Vb, arm, body, color):
    fr = Frame(Vb)
    o = (fr.eyeL + fr.eyeR) / 2 + Vector((0, 0.045, 0.0))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=0.045, location=o + Vector((0, 0.085, 0.07)))
    ob = bpy.context.active_object; ob.name = 'HairBun'; ob.scale = (1.15, 0.85, 0.9)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for p in ob.data.polygons: p.use_smooth = True
    m = material('Hair', color, TEX + 'hair_cap.png', rough=0.45)
    return finish(ob, arm, body, m, head_only=True)

# ---------------- clothes ----------------
def snap_edges(ob, snaps, reach=0.08):
    bm = bmesh.new(); bm.from_mesh(ob.data)
    for _ in range(2):
        for v in bm.verts:
            if not v.is_boundary: continue
            best = None
            for f in snaps:
                p = f(Vector(v.co))
                if p is None: continue
                d = (p - v.co).length
                if d < reach and (best is None or d < best[0]): best = (d, p)
            if best: v.co = best[1]
    relax_boundary(bm)
    bm.to_mesh(ob.data); bm.free()

def relax_boundary(bm, n=6):
    for _ in range(n):
        new = {}
        for v in bm.verts:
            if not v.is_boundary: continue
            nb = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
            if len(nb) == 2: new[v] = v.co * 0.5 + (nb[0].co + nb[1].co) * 0.25
        for v, c in new.items(): v.co = c

def piece(name, Vb, body, arm, mat, pred, offset, solid=0.004, src='helper-tights', uvscale=0.35, smooth_n=1, fn=None, snaps=()):
    ob = group_mesh(name, Vb, src)
    keep_faces(ob, pred)
    if snaps: snap_edges(ob, snaps)
    inflate(ob, offset, fn)
    if smooth_n: smooth(ob, smooth_n, 0.4)
    cube_uv(ob, uvscale)
    if solid: solidify(ob, solid)
    return finish(ob, arm, body, mat)

def shoes(Vb, arm, body, mat, boot=False):
    fr = Frame(Vb)
    ob = group_mesh('Shoes', Vb, 'helper-tights')
    top = lambda c: fr.ank['l' if c.x > 0 else 'r'].z + (0.06 if boot else 0.005)
    keep_faces(ob, lambda c: c.z < top(c))
    snap_edges(ob, [lambda p: Vector((p.x, p.y, top(p)))])
    for v in ob.data.vertices:
        pass
    inflate(ob, 0.006)
    smooth(ob, 3, 0.5)
    for v in ob.data.vertices:
        s = 'l' if v.co.x > 0 else 'r'
        a = fr.ank[s]
        # a little longer and wider, with a flat sole
        v.co.x = a.x + (v.co.x - a.x) * 1.12
        if v.co.y < a.y: v.co.y = a.y + (v.co.y - a.y) * 1.08
        if v.co.z < 0.028: v.co.z = 0.0 if v.co.z < 0.014 else 0.028
    cube_uv(ob, 0.3)
    solidify(ob, 0.003)
    ob = finish(ob, arm, body, mat)
    sole = material('Sole', (0.92, 0.92, 0.9), TEX + 'leather.png', 0.6)
    ob.data.materials.append(sole)
    for p in ob.data.polygons:
        if p.center.z < 0.02: p.material_index = 1
    return ob
