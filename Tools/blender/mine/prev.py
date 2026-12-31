"The mine the way the game's shader draws it: python3 prev.py <baked> <tiles> name=x,y,z,tx,ty,tz ... [size=1200x560]"
import sys, os, numpy as np, bpy
from mathutils import Vector as V
TILE = {l.split()[0]: float(l.split()[1]) for l in open(sys.argv[1] + '/looks.txt')}; G = {l.split()[0]: tuple(map(float, l.split()[2:5])) for l in open(sys.argv[1] + '/looks.txt')}
bk, tl = sys.argv[1:3]; opt = dict(a.split('=') for a in sys.argv[3:]); w, h = map(int, opt.pop('size', '1200x560').split('x')); expo = float(opt.pop('expo', .55)); D = np.load(opt.pop('from', '/tmp/mine_prev.npz')); T, N, AX, C, K, UV, LT, WAY, keys = (D[k] for k in ('T', 'N', 'AX', 'C', 'K', 'UV', 'light', 'way', 'keys')); WAY = WAY / (np.linalg.norm(WAY, axis=2, keepdims=True) + 1e-9); FOG = (.030, .024, .019)
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 8; s.cycles.use_denoising = False; s.cycles.max_bounces = 0; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = expo; lin = lambda c: np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)
def mat(name, mapped):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); n = nt.nodes.new; L = nt.links.new; o = n('ShaderNodeOutputMaterial'); e = n('ShaderNodeEmission'); L(e.outputs[0], o.inputs[0])
    def feed(i, v): L(v, i) if hasattr(v, 'links') else setattr(i, 'default_value', v)
    def tex(f, uv, nc): t = n('ShaderNodeTexImage'); t.image = bpy.data.images.load(f, check_existing=True); t.image.colorspace_settings.name = 'Non-Color' if nc else 'sRGB'; t.extension = 'MIRROR'; u = n('ShaderNodeUVMap'); u.uv_map = uv; L(u.outputs[0], t.inputs[0]); return t.outputs[0]
    def vm(op, x, y=None, sc=None):
        q = n('ShaderNodeVectorMath'); q.operation = op; feed(q.inputs[0], x)
        if y is not None: feed(q.inputs[1], y)
        if sc is not None: feed(q.inputs['Scale'], sc)
        return q.outputs['Value'] if op == 'DOT_PRODUCT' else q.outputs[0]
    def M(op, x, y=0): q = n('ShaderNodeMath'); q.operation = op; feed(q.inputs[0], x); feed(q.inputs[1], y); return q.outputs[0]
    def vc(k): q = n('ShaderNodeVertexColor'); q.layer_name = k; return q.outputs[0]
    f = f'{tl}/{name}_c.png'; alb = vm('MULTIPLY', vc('c'), G[name]); alb = vm('MULTIPLY', alb, tex(f, 'uv', False)) if os.path.exists(f) else alb; g = n('ShaderNodeNewGeometry'); n0 = g.outputs['Normal']; nn = n0
    if os.path.exists(f'{tl}/{name}_n.png'):
        sp = n('ShaderNodeSeparateColor'); L(tex(f'{tl}/{name}_n.png', 'uv', True), sp.inputs[0]); par = n('ShaderNodeSeparateColor'); L(vc('ax'), par.inputs[0]); pr = n('ShaderNodeSeparateXYZ'); u = n('ShaderNodeUVMap'); u.uv_map = 'uv'; L(u.outputs[0], pr.inputs[0]); fl = lambda v: M('SUBTRACT', 1, M('MULTIPLY', 2, M('GREATER_THAN', M('FRACT', M('MULTIPLY', v, .5)), .5))); bx = M('MULTIPLY', M('MULTIPLY', M('SUBTRACT', sp.outputs[0], .5), 2.6), fl(pr.outputs[0])); by = M('MULTIPLY', M('MULTIPLY', M('SUBTRACT', sp.outputs[1], .5), 2.6), fl(pr.outputs[1])); up, sd = par.outputs[2], par.outputs[0]; cx = n('ShaderNodeCombineXYZ'); L(M('MULTIPLY', bx, M('SUBTRACT', 1, sd)), cx.inputs[0]); L(M('ADD', M('MULTIPLY', bx, sd), M('MULTIPLY', by, up)), cx.inputs[1]); L(M('MULTIPLY', by, M('SUBTRACT', 1, up)), cx.inputs[2]); nn = vm('NORMALIZE', vm('ADD', n0, cx.outputs[0]))
    lt = vm('SCALE', tex(bk + '/map.png', 'lm', False) if mapped else vc('l'), sc=4.0); wy = vm('NORMALIZE', vm('SUBTRACT', vm('SCALE', vc('w'), sc=2.0), (1, 1, 1))); k = M('DIVIDE', M('MAXIMUM', M('ADD', vm('DOT_PRODUCT', nn, wy), .30), .06), M('MAXIMUM', M('ADD', vm('DOT_PRODUCT', n0, wy), .30), .3)); k = M('MINIMUM', k, 2.2)
    if name == 'glow': fin = vm('SCALE', alb, sc=5)
    else:
        hv = vm('NORMALIZE', vm('ADD', wy, g.outputs['Incoming'])); sh = {'metal': 1.6, 'salt': .35, 'saltfloor': .15}.get(name, .1); fin = vm('ADD', vm('SCALE', vm('MULTIPLY', alb, lt), sc=k), vm('SCALE', lt, sc=M('MULTIPLY', M('POWER', M('MAXIMUM', vm('DOT_PRODUCT', nn, hv), 0), 22), .16 * sh)))
    cd = n('ShaderNodeCameraData'); x = M('EXPONENT', M('MULTIPLY', cd.outputs['View Distance'], -.012)); mx = n('ShaderNodeMix'); mx.data_type = 'RGBA'; L(x, mx.inputs[0]); mx.inputs[6].default_value = (*FOG, 1); L(fin, mx.inputs[7]); L(mx.outputs[2], e.inputs[0]); return m
have = {}
for i, key in enumerate(keys):
    name, band, kind = key.split('|'); m = np.flatnonzero(K == i); t = T[m]; k = len(t); me = bpy.data.meshes.new(key); me.vertices.add(k * 3); me.vertices.foreach_set('co', t.ravel()); me.loops.add(k * 3); me.loops.foreach_set('vertex_index', np.arange(k * 3, dtype='i')); me.polygons.add(k); me.polygons.foreach_set('loop_start', np.arange(0, k * 3, 3, dtype='i')); me.update(calc_edges=True); ax = AX[m][:, None]; uv = np.stack([np.where(ax == 0, t[..., 1], t[..., 0]), np.where(ax == 2, t[..., 1], t[..., 2])], 2) / TILE[name]; me.uv_layers.new(name='uv').data.foreach_set('uv', uv.astype('f').ravel()); me.uv_layers.new(name='lm').data.foreach_set('uv', UV[m].ravel())
    def col(nm, c): me.color_attributes.new(nm, 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', np.concatenate([c.reshape(-1, 3), np.ones((k * 3, 1))], 1).astype('f').ravel())
    col('c', lin(C[m])); col('l', lin(LT[m][..., :3])); col('w', WAY[m] * .5 + .5); a = AX[m]; col('ax', np.repeat(np.stack([a == 0, a == 1, a == 2], 1)[:, None], 3, 1).astype('f')); me.normals_split_custom_set(N[m].reshape(-1, 3).tolist()); kk = (name, kind == 'map'); have.setdefault(kk, None); have[kk] = have[kk] or mat(*kk); me.materials.append(have[kk]); s.collection.objects.link(bpy.data.objects.new(key, me))
Kc = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(Kc); s.camera = Kc; Kc.data.lens = 21; Kc.data.clip_start = .05; s.render.resolution_x = w; s.render.resolution_y = h
for nme, v in opt.items(): a = [float(q) for q in v.split(',')]; Kc.location = a[:3]; Kc.rotation_euler = (V(a[3:]) - V(a[:3])).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = f'/tmp/v_{nme}.png'; bpy.ops.render.render(write_still=True)
