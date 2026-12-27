"""The close-up surfaces of Karsa: plaster with cracks, bullet marks and brick showing, broken road, concrete, brick...
Each is one square drawn from the same recipe as the approved pictures (hd.py), colour and bumps. The game lays them
mirrored, so they need no matching edges. python3 tiles.py <folder with hd.py> <out>"""
import sys, math; sys.path.insert(0, sys.argv[1])
from hd import *
from geo import TILE
out = sys.argv[2]
LOOK = dict(plaster=('plaster', '#C8C4BC', .45, dict(mul=1.25, dirt=.5), 2048), concrete=('concrete', '#C2BEB6', .7, dict(mul=1.4, dirt=.35), 1024), brick=('brick', '#C4B4AC', 1.1, dict(mul=1.5, dirt=.4), 1024),
    road=('asphalt', '#A8A49A', .3, dict(mul=1.4, dirt=.35), 2048), dirt=('dirt', '#C0B8AC', .35, dict(mul=1.3, dirt=.3), 1024), metal=('corrugated', '#C4C2BE', .7, dict(mul=1.2, dirt=.55), 512), wood=('planks', '#C4BCB0', .6, dict(mul=1.2, dirt=.4), 512))
only = sys.argv[3:]
for name, (k, c, sc, kw, px) in LOOK.items():
    if only and name not in only: continue
    reset(); s = bpy.context.scene; T = TILE[name]; flat = name in ('road', 'dirt'); m = tm(k, c, sc, **kw)
    bpy.ops.mesh.primitive_plane_add(size=T); o = bpy.context.object; o.data.materials.append(m)
    # walls stand up (streaks run down them), well clear of the dirt band near the ground, which the game adds itself
    if not flat: o.rotation_euler = (math.pi / 2, 0, 0); o.location = (3.7, 0, 9 + T / 2)
    else: o.location = (.0 if name == 'road' else 2, 5, 0)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    s.cycles.samples = 16; s.cycles.use_denoising = False; s.render.bake.use_pass_direct = False; s.render.bake.use_pass_indirect = False; s.render.bake.use_pass_color = True; s.render.bake.margin = 0
    for kind in ('DIFFUSE', 'NORMAL'):
        w = px if kind == 'DIFFUSE' else px // 2; i = bpy.data.images.new(kind, w, w, float_buffer=kind == 'NORMAL'); 
        if kind == 'NORMAL': i.colorspace_settings.name = 'Non-Color'
        n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = i; m.node_tree.nodes.active = n; bpy.context.view_layer.objects.active = o; o.select_set(True)
        bpy.ops.object.bake(type=kind); a = np.empty(w * w * 4, 'f'); i.pixels.foreach_get(a); a = a.reshape(w, w, 4)[::-1, :, :3]
        from PIL import Image
        if kind == 'NORMAL': a = np.clip(a, 0, 1); print(name, 'normal', a.reshape(-1, 3).mean(0), a.reshape(-1, 3).std(0)); Image.fromarray((a * 255 + .5).astype('u1')).save(f'{out}/{name}_n.png')
        else: print(name, 'colour', a.reshape(-1, 3).mean(0)); Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1')).save(f'{out}/{name}_c.png')
