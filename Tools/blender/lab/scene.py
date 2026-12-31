"The lab as a Blender scene, for look.py (pictures) and bake.py (stored light)."
import numpy as np, bpy, math
import lab
lin = lambda c: np.where(c > .04045, ((np.maximum(c, 0) + .055) / 1.055) ** 2.4, c / 12.92)
ROUGH = dict(rock=.9, concrete=.8, floor=.16, steel=.38, paint=.42, gloss=.12, copper=.25, timber=.5, rubber=.6)
METAL = dict(steel=.9, copper=1.0)
GLOW = 9.0
def flatten(P, skip=()):
    "all triangles of each kind: T, N, C"
    out = {}
    for mat in sorted({k[0] for k in P} - set(skip)):
        q = [v for k, L in P.items() if k[0] == mat for v in L]; out[mat] = [np.concatenate([v[i] for v in q]) for i in (0, 1, 3)]
    return out
def mesh(name, T, N, C, mat):
    k = len(T); me = bpy.data.meshes.new(name); me.vertices.add(k * 3); me.vertices.foreach_set('co', T.astype('f').ravel()); me.loops.add(k * 3); me.loops.foreach_set('vertex_index', np.arange(k * 3, dtype='i')); me.polygons.add(k); me.polygons.foreach_set('loop_start', np.arange(0, k * 3, 3, dtype='i')); me.update(calc_edges=True)
    l = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); l.data.foreach_set('color', np.concatenate([lin(C.reshape(-1, 3)), np.ones((k * 3, 1))], 1).astype('f').ravel()); me.normals_split_custom_set(N.reshape(-1, 3).astype('f').tolist()); me.materials.append(mat); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def material(name, diffuse=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; c = nt.nodes.new('ShaderNodeVertexColor'); c.layer_name = 'c'; out = nt.nodes['Material Output']
    if name == 'glow': e = nt.nodes.new('ShaderNodeEmission'); nt.links.new(c.outputs[0], e.inputs[0]); e.inputs[1].default_value = GLOW; nt.links.new(e.outputs[0], out.inputs[0]); return m
    if name in ('glass', 'holo'):
        t = nt.nodes.new('ShaderNodeBsdfTransparent'); 
        if name == 'glass': g = nt.nodes.new('ShaderNodeBsdfGlossy'); g.inputs['Roughness'].default_value = .02; x = nt.nodes.new('ShaderNodeMixShader'); f = nt.nodes.new('ShaderNodeFresnel'); nt.links.new(f.outputs[0], x.inputs[0]); nt.links.new(t.outputs[0], x.inputs[1]); nt.links.new(g.outputs[0], x.inputs[2]); nt.links.new(x.outputs[0], out.inputs[0])
        else: e = nt.nodes.new('ShaderNodeEmission'); nt.links.new(c.outputs[0], e.inputs[0]); w = nt.nodes.new('ShaderNodeLayerWeight'); w.inputs[0].default_value = .25; nt.links.new(w.outputs['Facing'], e.inputs[1]); a = nt.nodes.new('ShaderNodeAddShader'); nt.links.new(t.outputs[0], a.inputs[0]); nt.links.new(e.outputs[0], a.inputs[1]); nt.links.new(a.outputs[0], out.inputs[0])
        return m
    nt.links.new(c.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 1 if diffuse else ROUGH[name]; b.inputs['Metallic'].default_value = 0 if diffuse else METAL.get(name, 0)
    if diffuse: b.inputs['Specular IOR Level'].default_value = 0
    return m
def make(diffuse=False, real=True, skip=(), day=.0):
    P = lab.build(); F = flatten(P, skip); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.use_denoising = True; s.cycles.max_bounces = 6; s.cycles.transparent_max_bounces = 16; s.cycles.caustics_reflective = False
    W = bpy.data.worlds.new('w'); s.world = W; W.use_nodes = True; W.node_tree.nodes['Background'].inputs[0].default_value = (.55, .72, 1, 1); W.node_tree.nodes['Background'].inputs[1].default_value = day
    for m, (T, N, C) in F.items(): mesh(m, T, N, C, material(m, diffuse))
    if real:      # the Saltfire standing in its case
        c = lab.spots['case'][1]; suit(c[0], c[1], c[2], c[3], diffuse)
    return P
def suit(x, y, z, yaw, diffuse=False):
    import math; from shapes import rot
    Q = rot(0, 0, yaw + math.pi / 2); T, N, C, M = [], [], [], []
    im = lab.SUIT['im'][False]; s = im.shape[0]
    for n, v in lab.SUIT.items():
        if n == 'im' or n.startswith(('Fan', 'Lance')): continue
        t, nn, uv, mi, _ = v
        if n.startswith(('Blade', 'Wing')): e = 1 if 'L' in n else -1; A = rot(0, -e * math.radians(62), 0); o = np.array([e * .16, .16, 1.45]); t = (t - o) * .8 @ A.T + o; nn = nn @ A.T
        T.append(t @ Q.T); N.append(nn @ Q.T); c = im[np.clip(((1 - uv[..., 1]) * s).astype(int), 0, s - 1), np.clip((uv[..., 0] * s).astype(int), 0, s - 1)].copy(); c[mi == 'Visor'] = .04; C.append(c); M.append(np.where(np.isin(mi, ('Glow', 'Hot')), 2, np.where(mi == 'Metal', 1, 0)))
    T, N, C, M = map(np.concatenate, (T, N, C, M)); T = T - (0, 0, T[..., 2].min()) + (x, y, z)
    for k, m in enumerate(('paint', 'steel', 'glow')):
        if (M == k).any(): mesh('suit' + m, T[M == k], N[M == k], C[M == k], bpy.data.materials.get(m) or material(m, diffuse))
