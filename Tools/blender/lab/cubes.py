"""What shiny things in the lab see: the room all round the middle of each zone, six square pictures side by side, one row
for the lamps and one for the day. python3 cubes.py <out folder> [quick]"""
import sys, math, numpy as np, bpy, scene, lab
from mathutils import Matrix
from PIL import Image
out = sys.argv[1]; quick = 'quick' in sys.argv; Q = 256; SP = 24 if quick else 160; EXPO = .8; TOP = 8.0; enc = scene.lin and (lambda c: np.where(c > .0031308, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055, c * 12.92))
EYES = [(4, -92.5, 8.7), (4, -66.2, 5.3), (29.8, -67.5, 5.0), (-28, -69, 4.9)]      # zones in order: deck, hall, cars, tunnel
scene.make(real=True, day=0); s = bpy.context.scene; s.cycles.samples = SP; s.render.resolution_x = s.render.resolution_y = Q; s.render.image_settings.file_format = 'OPEN_EXR'; s.render.image_settings.color_depth = '32'; s.view_settings.view_transform = 'Raw'; s.render.use_persistent_data = True
c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera = c; c.data.sensor_width = 32; c.data.lens = 16; c.data.clip_start = .3
# the game's six faces, in its axes (x, up, ahead): the way it looks, right on the picture, down on the picture
FACES = [((1, 0, 0), (0, 0, -1), (0, -1, 0)), ((-1, 0, 0), (0, 0, 1), (0, -1, 0)), ((0, 1, 0), (1, 0, 0), (0, 0, 1)), ((0, -1, 0), (1, 0, 0), (0, 0, -1)), ((0, 0, 1), (1, 0, 0), (0, -1, 0)), ((0, 0, -1), (-1, 0, 0), (0, -1, 0))]
b = lambda v: np.array([v[0], v[2], v[1]], float); W = s.world.node_tree.nodes['Background']; glow = [n for m in bpy.data.materials if m.name == 'glow' for n in m.node_tree.nodes if n.type == 'EMISSION'][0]; holo = [n for m in bpy.data.materials if m.name == 'holo' for n in m.node_tree.nodes if n.type == 'LAYER_WEIGHT']
for z, eye in enumerate(EYES):
    rows = []
    for day in (0, 1):
        W.inputs[0].default_value = (1, 1, 1, 1); W.inputs[1].default_value = day; glow.inputs[1].default_value = 0 if day else scene.GLOW; row = []
        for f, r, d in FACES:
            f, r, d = b(f), b(r), b(d); m = np.eye(4); flip = np.dot(np.cross(r, -d), -f) < 0; m[:3, 0] = -r if flip else r; m[:3, 1] = -d; m[:3, 2] = -f; m[:3, 3] = eye; c.matrix_world = Matrix(m.tolist()); s.render.filepath = '/tmp/cube.exr'; bpy.ops.render.render(write_still=True)
            i = bpy.data.images.load('/tmp/cube.exr'); a = np.empty(Q * Q * 4, 'f'); i.pixels.foreach_get(a); bpy.data.images.remove(i); a = a.reshape(Q, Q, 4)[::-1, :, :3]; row.append(a[:, ::-1] if flip else a)
        rows.append(np.concatenate(row, 1))
    lamp = enc(np.clip(rows[0] * EXPO / TOP, 0, 1)); sky = np.repeat(enc(np.clip(rows[1] @ np.array([.2126, .7152, .0722]), 0, 1))[..., None], 3, 2); Image.fromarray((np.concatenate([lamp, sky]) * 255 + .5).astype('u1')).save(f'{out}/look{z}.jpg', quality=90)
