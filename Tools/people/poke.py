# counts places where a cloth layer shows through the layer that should cover it,
# by casting view rays from 8 sides in the rest pose and through idle/walk/sit/run frames
import sys, math; sys.path.insert(0, '/root/rh')
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
f = sys.argv[sys.argv.index('--') + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=f)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
def mesh(prefix):
    for o in bpy.data.objects:
        if o.type == 'MESH' and any(m and m.name.startswith(prefix) for m in o.data.materials): return o
pairs = [('Pants', 'Top'), ('Under', 'Pants'), ('Under', 'Top')]
acts = [a for a in bpy.data.actions if any(k in a.name.lower() for k in ('idle', 'walk', 'sit', 'run'))]
res = {}; DBG = []
def tree(o, dg):
    e = o.evaluated_get(dg); m = e.to_mesh()
    t = BVHTree.FromPolygons([e.matrix_world @ v.co for v in m.vertices], [p.vertices[:] for p in m.polygons])
    vs = [e.matrix_world @ v.co for v in m.vertices]
    e.to_mesh_clear(); return t, vs
def check(tag):
    dg = bpy.context.evaluated_depsgraph_get()
    for inner, outer in pairs:
        a, b = mesh(inner), mesh(outer)
        if not a or not b or a == b: continue
        ta, va = tree(a, dg); tb, vb = tree(b, dg)
        zs = [v.z for v in vb]; zlo, zhi = min(zs), max(zs)
        cx = sum(v.x for v in vb) / len(vb); cy = sum(v.y for v in vb) / len(vb)
        n = 0
        for k in range(8):
            ang = k * math.pi / 4; d = Vector((math.cos(ang), math.sin(ang), 0))
            side = Vector((-d.y, d.x, 0))
            for iz in range(int((zhi - zlo) / 0.01)):
                z = zlo + iz * 0.01
                for ix in range(-35, 36):
                    o = Vector((cx, cy, z)) - d * 1.0 + side * (ix * 0.01)
                    ha = ta.ray_cast(o, d, 2.0); hb = tb.ray_cast(o, d, 2.0)
                    if ha[0] is None or hb[0] is None: continue
                    if ha[3] < hb[3] and hb[3] - ha[3] < 0.03:
                        n += 1
                        if tag == "rest": DBG.append((k, round(z - zlo, 2), ix, round((hb[3]-ha[3])*1000,1)))
        res.setdefault((inner, outer), []).append((tag, n))
check('rest')
for a in acts:
    arm.animation_data_create(); arm.animation_data.action = a
    s, e = map(int, a.frame_range)
    for fr in range(s, e + 1, max(1, (e - s) // 3)):
        bpy.context.scene.frame_set(fr); check(a.name.split('|')[-1] + '@' + str(fr))
for k, v in res.items():
    bad = [x for x in v if x[1]]
    print('POKE', f.split('/')[-1], k, 'rest', v[0][1], 'total', sum(x[1] for x in v), 'worst', max(v, key=lambda x: x[1]), 'frames_bad', len(bad), '/', len(v))
if '-v' in sys.argv:
    from collections import Counter
    print('zlo-rel z hist', sorted(Counter(x[1] for x in DBG).items())[:40])
    print('azimuth hist', sorted(Counter(x[0] for x in DBG).items()))
    print('gap mm hist', sorted(Counter(int(x[3]) for x in DBG).items()))
