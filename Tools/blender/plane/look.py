"""Pictures of the Skylark: python look.py OUT/skylark.blend NAME  (chase, side, cockpit, nose, under)"""
import bpy, sys, math
from mathutils import Vector as V
f, name = sys.argv[1:3]; bpy.ops.wm.open_mainfile(filepath=f); S = bpy.context.scene
W = bpy.data.worlds.new('w'); S.world = W; W.use_nodes = True; W.node_tree.nodes['Background'].inputs[0].default_value = (.55, .66, .82, 1); W.node_tree.nodes['Background'].inputs[1].default_value = .8
l = bpy.data.lights.new('s', 'SUN'); l.energy = 3.4; l.angle = .03; o = bpy.data.objects.new('s', l); S.collection.objects.link(o); o.rotation_euler = (math.radians(42), 0, math.radians(-40))
c = bpy.data.cameras.new('c'); c.sensor_fit = 'VERTICAL'; o = bpy.data.objects.new('c', c); S.collection.objects.link(o); S.camera = o; c.clip_start = .02
P = dict(chase=((-5.2, -9.5, 4.2), (0, -.2, 1.6), 34), side=((-11, .2, 1.9), (0, -.7, 1.6), 24), nose=((-4.6, 7.2, 2.2), (0, .6, 1.4), 32), under=((-6, 3.5, .5), (0, -.4, 2), 44), cockpit=((-.25, -.05, 1.985), (-.20, 2, 1.66), 62), back=((.1, -1.2, 1.95), (-.05, 1, 1.72), 62), over=((4, -7, 8), (0, -.6, 1.6), 40), tail=((-3.6, -6.2, 2.6), (0, -3.4, 2.0), 34))
if 'PropL' in bpy.data.objects: P.update(chase=((-7.5, -14.5, 5.2), (0, -1.2, 1.5), 34), side=((-15, -1.4, 2.2), (0, -1.6, 1.6), 26), nose=((-7, 9.5, 2.8), (0, .2, 1.3), 34), over=((5, -11, 11), (0, -1.6, 1.6), 40))
if 'bl-' in f: P.update(chase=((-7.5, -11.5, 4.6), (0, -1.8, 1.5), 34), nose=((-5.5, 8.5, 2.6), (0, -.4, 1.4), 36), side=((-15, -1.6, 2.0), (0, -1.6, 1.6), 26))
at, to, fov = P[name]; o.location = at; o.rotation_euler = (V(to) - V(at)).to_track_quat('-Z', 'Y').to_euler(); c.angle = math.radians(fov)
if name in ('cockpit', 'back'): [setattr(o, 'hide_render', True) for o in bpy.data.objects if o.name == 'Prop']
else: [setattr(o, 'hide_render', True) for o in bpy.data.objects if o.name.startswith('Disc')]
S.render.engine = 'CYCLES'; S.cycles.samples = 14; S.cycles.use_denoising = True; S.view_settings.view_transform = 'Standard'; S.render.resolution_x, S.render.resolution_y = 1100, 520; S.render.filepath = f.rsplit('/', 1)[0] + '/look-' + name + '.png'; bpy.ops.render.render(write_still=True)
