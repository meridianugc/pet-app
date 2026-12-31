"Quick pictures of geo.py with its lamps lit by Blender: python3 look.py name=x,y,z,tx,ty,tz ... [size=900x420] [n=24]"
import sys, numpy as np, bpy
from mathutils import Vector as V
import geo
P, S = geo.build(); opt = dict(a.split('=') for a in sys.argv[1:]); w, h = map(int, opt.pop('size', '900x420').split('x')); n = int(opt.pop('n', 24)); top = opt.pop('top', None)
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = n; s.cycles.use_denoising = True; s.cycles.max_bounces = 4; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = 1.0
W = bpy.data.worlds.new('w'); s.world = W; W.use_nodes = True; W.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
lin = lambda c: np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)
for mat in sorted({k[0] for k in P}):
    q = [v for k, L in P.items() if k[0] == mat for v in L]; T = np.concatenate([v[0] for v in q]); N = np.concatenate([v[1] for v in q]); C = np.concatenate([v[3] for v in q]); k = len(T)
    me = bpy.data.meshes.new(mat); me.vertices.add(k * 3); me.vertices.foreach_set('co', T.astype('f').ravel()); me.loops.add(k * 3); me.loops.foreach_set('vertex_index', np.arange(k * 3, dtype='i')); me.polygons.add(k); me.polygons.foreach_set('loop_start', np.arange(0, k * 3, 3, dtype='i')); me.update(calc_edges=True)
    l = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); l.data.foreach_set('color', np.concatenate([lin(C.reshape(-1, 3)), np.ones((k * 3, 1))], 1).astype('f').ravel()); me.normals_split_custom_set(N.reshape(-1, 3).astype('f').tolist())
    m = bpy.data.materials.new(mat); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; c = nt.nodes.new('ShaderNodeVertexColor'); c.layer_name = 'c'; nt.links.new(c.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .85
    if mat == 'glow': nt.links.new(c.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 3
    me.materials.append(m); o = bpy.data.objects.new(mat, me); s.collection.objects.link(o)
for p, c, pw, r in geo.lamps:
    L = bpy.data.lights.new('l', 'POINT'); L.energy = pw * 4 * 3.14 * 1.0; L.color = c / c.max(); L.shadow_soft_size = r; q = bpy.data.objects.new('l', L); q.location = p; s.collection.objects.link(q)
K = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(K); s.camera = K; K.data.lens = 21; K.data.clip_start = .05; s.render.resolution_x = w; s.render.resolution_y = h
for name, v in opt.items():
    a = [float(q) for q in v.split(',')]; K.location = a[:3]; K.rotation_euler = (V(a[3:]) - V(a[:3])).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = '/tmp/m_%s.png' % name; bpy.ops.render.render(write_still=True)
