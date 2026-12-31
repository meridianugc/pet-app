"Pictures of the lab lit by Blender: python3 look.py name=x,y,z,tx,ty,tz ... [size=1280x720] [n=24] [day=1] [lens=20] [out=/tmp/l_]"
import sys, bpy; from mathutils import Vector as V; import scene
opt = dict(a.split('=') for a in sys.argv[1:]); g = lambda k, d: opt.pop(k, d); w, h = map(int, g('size', '960x540').split('x')); n = int(g('n', '24')); day = float(g('day', '1')); lens = float(g('lens', '20')); ex = float(g('ex', '0')); out = g('out', '/tmp/l_')
scene.make(day=day); s = bpy.context.scene; s.cycles.samples = n; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = ex; s.render.use_persistent_data = True
K = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(K); s.camera = K; K.data.lens = lens; K.data.clip_start = .05; s.render.resolution_x = w; s.render.resolution_y = h; s.render.image_settings.file_format = 'JPEG'
for k, v in opt.items(): a = [float(q) for q in v.split(',')]; K.location = a[:3]; K.rotation_euler = (V(a[3:]) - V(a[:3])).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = f'{out}{k}.jpg'; bpy.ops.render.render(write_still=True)
