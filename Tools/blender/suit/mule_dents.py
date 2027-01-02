"""Places on the Mule's plates where a bullet can leave its mark: points on the outside, with which way they face, a piece at a time.
Run with python (bpy): writes Assets/Resources/PocketPet/Suit/mule_dents.txt, in the Mule's own meters (y up, face +z)."""
import bpy, random, os, sys
from mathutils import Vector
from mathutils.bvhtree import BVHTree
here = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(here, '../../../Unity/PocketPetWorld/Assets/Resources/')
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=A + 'Packs/Suit/bl-mule.fbx')
obs = [o for o in bpy.data.objects if o.type == 'MESH']; u = lambda v: (-v.x, v.z, -v.y); r = random.Random(4)
faces, owner = [], []; verts = []
for o in obs:
    m = o.data; m.calc_loop_triangles(); base = len(verts); verts += [o.matrix_world @ v.co for v in m.vertices]
    for t in m.loop_triangles: faces.append([base + i for i in t.vertices]); owner.append((o.name, t.area))
tree = BVHTree.FromPolygons(verts, faces); rows = []
for o in obs:
    mine = [i for i, w in enumerate(owner) if w[0] == o.name]; got = []; tries = 0; want = 70 if o.name in ('PlateChest', 'Chest', 'Head') else 34
    while len(got) < want and tries < 9000:
        tries += 1; i = r.choices(mine, [owner[k][1] for k in mine])[0]; a, b, c = (verts[k] for k in faces[i]); p, q = r.random(), r.random()
        if p + q > 1: p, q = 1 - p, 1 - q
        at = a + (b - a) * p + (c - a) * q; n = (b - a).cross(c - a)
        if n.length < 1e-9: continue
        n.normalize(); edge = min((a - b).length, (b - c).length, (c - a).length)
        # Big enough to hold a mark, open to the air, and flat round about: the four corners of the mark touch the same plate.
        if edge < .02 or tree.ray_cast(at + n * .004, n, .6)[0] is not None: continue
        s = n.orthogonal().normalized(); k = n.cross(s); flat = True
        for e in (s, -s, k, -k):
            h = tree.ray_cast(at + e * .028 + n * .03, -n, .06)
            if h[0] is None or abs(h[3] - .03) > .006: flat = False; break
        if flat and all((at - g[0]).length > .035 for g in got): got.append((at, n))
    print(o.name, len(got), tries); rows += ['%s %.3f %.3f %.3f %.2f %.2f %.2f' % ((o.name,) + u(at) + u(n)) for at, n in got]
open(A + 'PocketPet/Suit/mule_dents.txt', 'w').write('\n'.join(rows)); print(len(rows))
for n in ('Back', 'Lamp', 'UpperR', 'PlateChest'):
    o = bpy.data.objects[n]; c = sum((o.matrix_world @ Vector(b) for b in o.bound_box), Vector()) / 8; print(n, u(c))
