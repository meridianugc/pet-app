"The street the way the game's shader draws it: python3 prev.py <baked> <tiles> out.png x y z tx ty tz [w h]"
import sys, math, os, numpy as np, bpy
from mathutils import Vector as V
from geo import TILE; TILE.setdefault('rock', 7.0)
bk, tl, out = sys.argv[1:4]; a = [float(q) for q in sys.argv[4:10]]; w, h = (int(q) for q in (sys.argv[10:12] or (1200, 560))); D = np.load('/tmp/karsa_prev.npz'); T, N, AX, C, K, UV, LT, keys = (D[k] for k in ('T', 'N', 'AX', 'C', 'K', 'UV', 'light', 'keys')); FRONT = 'TLF' in os.environ; FOG = (.60, .64, .70) if FRONT else (.62, .50, .37); G = {l.split()[0]: tuple(map(float, l.split()[2:5])) for l in open(bk + '/looks.txt') if l.strip()}
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 8; s.cycles.use_denoising = False; s.cycles.max_bounces = 0; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = .55
W = bpy.data.worlds.new('w'); s.world = W; W.use_nodes = True; W.node_tree.nodes['Background'].inputs[0].default_value = (.66, .70, .76, 1) if FRONT else (.80, .70, .56, 1)
SUN = V((-.62, -.55, .36)).normalized(); lin = lambda c: np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)
def mat(name, mapped):
    m = bpy.data.materials.new(name + str(mapped)); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); n = nt.nodes.new; L = nt.links.new; o = n('ShaderNodeOutputMaterial'); e = n('ShaderNodeEmission'); L(e.outputs[0], o.inputs[0])
    def tex(f, uv, nc): t = n('ShaderNodeTexImage'); t.image = bpy.data.images.load(f, check_existing=True); t.image.colorspace_settings.name = 'Non-Color' if nc else 'sRGB'; t.extension = 'MIRROR'; u = n('ShaderNodeUVMap'); u.uv_map = uv; L(u.outputs[0], t.inputs[0]); return t
    def vm(op, x, y): q = n('ShaderNodeVectorMath'); q.operation = op; [L(v, q.inputs[i]) if hasattr(v, 'links') else setattr(q.inputs[i], 'default_value', v) for i, v in enumerate((x, y))]; return q
    vc = lambda k: (lambda q: (setattr(q, 'layer_name', k), q)[1])(n('ShaderNodeVertexColor')); f = f'{tl}/{name}_c.png'; tint = vc('c')
    gain = G[name]
    alb = vm('MULTIPLY', tex(f, 'uv', False).outputs[0], tint.outputs[0]).outputs[0] if os.path.exists(f) else vm('SCALE', tint.outputs[0], (0, 0, 0)).outputs[0]
    if not os.path.exists(f): alb.node.inputs['Scale'].default_value = 1
    ga = vm('MULTIPLY', alb, gain); alb = ga.outputs[0]
    g = n('ShaderNodeNewGeometry'); nn = g.outputs['Normal']; fn = f'{tl}/{name}_n.png'
    if os.path.exists(fn):   # bumps: along the surface's own two directions
        t = tex(fn, 'uv', True); sp = n('ShaderNodeSeparateColor'); L(t.outputs[0], sp.inputs[0]); p = vc('par'); ps = n('ShaderNodeSeparateColor'); L(p.outputs[0], ps.inputs[0])
        # which axis: from the normal
        ax = n('ShaderNodeSeparateXYZ'); L(nn, ax.inputs[0]); M = lambda op, x, y=0: (lambda q: (setattr(q, 'operation', op), [L(v, q.inputs[i]) if hasattr(v, 'links') else setattr(q.inputs[i], 'default_value', v) for i, v in enumerate((x, y))], q.outputs[0])[2])(n('ShaderNodeMath'))
        bx = M('MULTIPLY', M('SUBTRACT', sp.outputs[0], .5), 3.2); by = M('MULTIPLY', M('SUBTRACT', sp.outputs[1], .5), 3.2); up = M('GREATER_THAN', M('ABSOLUTE', ax.outputs[2]), .72); sd = M('MULTIPLY', M('SUBTRACT', 1, up), M('GREATER_THAN', M('ABSOLUTE', ax.outputs[0]), M('ABSOLUTE', ax.outputs[1])))
        cx = n('ShaderNodeCombineXYZ'); L(M('MULTIPLY', bx, M('SUBTRACT', 1, sd)), cx.inputs[0]); L(M('ADD', M('MULTIPLY', bx, sd), M('MULTIPLY', by, up)), cx.inputs[1]); L(M('MULTIPLY', by, M('SUBTRACT', 1, up)), cx.inputs[2]); q = vm('ADD', nn, cx.outputs[0]); z = n('ShaderNodeVectorMath'); z.operation = 'NORMALIZE'; L(q.outputs[0], z.inputs[0]); nn = z.outputs[0]
    d = vm('DOT_PRODUCT', nn, tuple(SUN)); cl = n('ShaderNodeClamp'); L(d.outputs['Value'], cl.inputs[0])
    if mapped: t = tex(bk + '/map.png', 'lm', False); t.image.alpha_mode = 'CHANNEL_PACKED'; am, su = t.outputs
    else: t = vc('l'); am = t.outputs[0]; q = vc('sun'); z = n('ShaderNodeSeparateColor'); L(q.outputs[0], z.inputs[0]); su = z.outputs[0]
    k = n('ShaderNodeMath'); k.operation = 'MULTIPLY'; L(cl.outputs[0], k.inputs[0]); L(su, k.inputs[1]); sv = n('ShaderNodeVectorMath'); sv.operation = 'SCALE'; sv.inputs[0].default_value = (1.9, 1.6, 1.25) if FRONT else (3.4, 3.4 * .72, 3.4 * .45); L(k.outputs[0], sv.inputs['Scale']); a2 = vm('SCALE', am, (0, 0, 0)); a2.inputs['Scale'].default_value = 3.2; tot = vm('ADD', a2.outputs[0], sv.outputs[0]); fin = vm('MULTIPLY', alb, tot.outputs[0])
    # haze
    cd = n('ShaderNodeCameraData'); r = n('ShaderNodeMath'); r.operation = 'MULTIPLY'; L(cd.outputs['View Distance'], r.inputs[0]); r.inputs[1].default_value = -.0036; x = n('ShaderNodeMath'); x.operation = 'EXPONENT'; L(r.outputs[0], x.inputs[0]); mx = n('ShaderNodeMix'); mx.data_type = 'RGBA'; L(x.outputs[0], mx.inputs[0]); mx.inputs[6].default_value = (*FOG, 1); L(fin.outputs[0], mx.inputs[7]); L(mx.outputs[2], e.inputs[0]); return m
for i, key in enumerate(keys):
    name, band, kind = key.split('|')
    if band == '255': continue
    m = np.flatnonzero(K == i); t = T[m]; k = len(t); me = bpy.data.meshes.new(key); me.vertices.add(k * 3); me.vertices.foreach_set('co', t.ravel()); me.loops.add(k * 3); me.loops.foreach_set('vertex_index', np.arange(k * 3, dtype='i')); me.polygons.add(k); me.polygons.foreach_set('loop_start', np.arange(0, k * 3, 3, dtype='i')); me.update(calc_edges=True)
    ax = AX[m][:, None]; uv = np.stack([np.where(ax == 0, t[..., 1], t[..., 0]), np.where(ax == 2, t[..., 1], t[..., 2])], 2) / TILE[name]; me.uv_layers.new(name='uv').data.foreach_set('uv', uv.astype('f').ravel()); me.uv_layers.new(name='lm').data.foreach_set('uv', UV[m].ravel())
    def col(nm, c): me.color_attributes.new(nm, 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', np.concatenate([c.reshape(-1, 3), np.ones((k * 3, 1))], 1).astype('f').ravel())
    col('c', lin(C[m])); col('l', lin(LT[m][..., :3])); col('sun', np.repeat(LT[m][..., 3:], 3, 2)); me.normals_split_custom_set(N[m].reshape(-1, 3).tolist()); me.materials.append(mat(name, kind == 'map')); s.collection.objects.link(bpy.data.objects.new(key, me))
Kc = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(Kc); s.camera = Kc; Kc.location = a[:3]; Kc.rotation_euler = (V(a[3:]) - V(a[:3])).to_track_quat('-Z', 'Y').to_euler(); Kc.data.lens = 21; Kc.data.clip_end = 1500; Kc.data.clip_start = .05; s.render.resolution_x = w; s.render.resolution_y = h; s.render.filepath = out; bpy.ops.render.render(write_still=True)
