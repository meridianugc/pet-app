"""A checked head scarf wound round the head and face, with a slit for the eyes, for the militia in the war zones.
It is laid over the measured heads of the men who wear it, so it fits all of them. Millimetres from the head bone,
x = the way the face looks, y = left, z = up, for someone 1.72 m tall.
Run: python scarf.py <out dir> <tex dir> <man.fbx>..."""
import bpy, bmesh, math, os, sys
import numpy as np
from PIL import Image, ImageFilter

NA, NZ = 76, 50
A = np.linspace(-math.pi, math.pi, NA, endpoint=False)          # 0 = front
TOP, LOW, DOME = 172, -138, 70

def head(f):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); bone = np.array(arm.matrix_world @ arm.data.bones['Head'].head_local)
    o = next(o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith('LOD0'))
    V = np.array([o.matrix_world @ v.co for v in o.data.vertices]); Q = (V - bone) * 1720 / np.ptp(V[:, 2])
    keep = np.abs(Q[:, 0]) < 135; Q = Q[keep & (Q[:, 2] > -190)]
    return np.c_[-Q[:, 1], Q[:, 0], Q[:, 2]]

def noise(rng, sx, sy):
    """Smooth, closed round the head."""
    g = rng.standard_normal((sy, sx)); y = np.linspace(0, sy - 1.001, NZ); x = np.arange(NA) / NA * sx
    xi, yi = x.astype(int), y.astype(int); fx, fy = x - xi, (y - yi)[:, None]; s = lambda t: t * t * (3 - 2 * t); fx, fy = s(fx), s(fy)
    a = g[yi][:, xi] * (1 - fx) + g[yi][:, (xi + 1) % sx] * fx; b = g[yi + 1][:, xi] * (1 - fx) + g[yi + 1][:, (xi + 1) % sx] * fx
    return a * (1 - fy) + b * fy

def cloth(P):
    """Rows of points from the shoulders to the crown, lying on the heads, then folded."""
    # Up to the ears it is a tube, above them a dome: s runs 0..1 along the path up.
    straight = DOME - LOW; arc = 150; L = straight + arc; rows = []
    for k in range(NZ):
        s = k / (NZ - 1) * L
        rows.append((LOW + s, 0.0) if s <= straight else (DOME, (s - straight) / arc * math.pi / 2))
    ang = np.arctan2(P[:, 1], P[:, 0] + 0.0); R = np.zeros((NZ, NA)); C = np.array([0, 0, DOME])
    flat = np.hypot(P[:, 0], P[:, 1]); up = np.arctan2(P[:, 2] - DOME, flat); full = np.linalg.norm(P - C, axis=1)
    for j, a in enumerate(A):
        d = np.abs((ang - a + math.pi) % (2 * math.pi) - math.pi)
        for k, (z, el) in enumerate(rows):
            if el == 0: m = (d < .16) & (np.abs(P[:, 2] - z) < 9); R[k, j] = flat[m].max() if m.any() else 0
            else:
                m = (np.abs(up - el) < .1) & (d < .16 / max(.12, math.cos(el))); R[k, j] = full[m].max() if m.any() else 0
    for k in range(NZ):
        if (R[k] == 0).any(): R[k][R[k] == 0] = R[k][R[k] > 0].mean() if (R[k] > 0).any() else R[k - 1].mean()
    # Cloth doesn't go into hollows: it hangs from the chin and the back of the head and spreads on the shoulders.
    for k in range(NZ - 1, -1, -1):
        z, el = rows[k]
        if el == 0 and z < 5: R[k] = np.maximum(np.minimum(R[k], 150), R[k + 1] - 1.6 - .9 * np.cos(A))
        if el == 0 and z < -70: R[k] = np.maximum(R[k], 88 + (-70 - z) * .3 + 8 * np.abs(np.sin(A)))
    ker = np.array([1, 4, 6, 4, 1]) / 16
    for _ in range(5):
        R = sum(w * np.roll(R, i - 2, 1) for i, w in enumerate(ker)); E = np.pad(R, ((2, 2), (0, 0)), 'edge'); R = sum(w * E[i:i + NZ] for i, w in enumerate(ker))
    rng = np.random.default_rng(7); n1, n2, n3 = noise(rng, 7, 6), noise(rng, 16, 14), noise(rng, 5, 4)
    Z = np.array([z + el / (math.pi / 2) * 105 for z, el in rows])[:, None]; F = np.zeros_like(R)
    # Wound round the brow in turns that cross; hanging in loops under the chin.
    crown = np.clip((Z - 48) / 16, 0, 1) * np.clip((172 - Z) / 30, 0, 1); lower = np.clip((22 - Z) / 24, 0, 1)
    ph = (Z - 17 * np.cos(A - .7) * np.clip((Z - 60) / 40, 0, 1) + n1 * 7) / 21 * 2 * math.pi
    F += crown * (7 * np.abs(np.sin(ph / 2)) ** .7 + 1.0 * np.sin(ph * 2.0 + n2 * 2))
    loop = (Z + 34 * np.cos(A * 1.0) ** 2 * np.clip(np.cos(A), 0, 1) - 14 * np.sin(A + .6) + n1 * 10) / 25 * 2 * math.pi
    F += lower * (11 * np.abs(np.sin(loop / 2)) ** .8 * np.clip((0 - Z) / 60 + .35, .25, 1) + 1.1 * np.sin(loop * 1.7 + n2 * 2.4))
    F += n2 * 1.8 + n3 * 2.4
    # The turn over the brow is thickest, and the edge over the nose is rolled.
    F += 5 * np.exp(-((Z - 70 - 6 * np.cos(A - .7)) / 10) ** 2) + 3 * np.exp(-((Z - 14) / 6) ** 2) * (np.cos(A) > .1)
    R = R + 7 + F; pts = np.zeros((NZ, NA, 3))
    for k, (z, el) in enumerate(rows):
        pts[k] = np.c_[R[k] * np.cos(A) * math.cos(el), R[k] * np.sin(A) * math.cos(el), np.full(NA, z if el == 0 else DOME) + R[k] * math.sin(el)]
    return pts, Z[:, 0]

def slit(a, z): return abs(a) < 1.12 and 20 + 5 * math.cos(a * 1.4) < z < 62 - 13 * (abs(a) / 1.12) ** 3

def make(men):
    pts, Z = cloth(np.concatenate([head(f) for f in men])); bpy.ops.wm.read_factory_settings(use_empty=True)
    V = [tuple(p / 1000) for r in pts for p in r]; faces = []; uv = []; u = np.arange(NA + 1) / NA * 660 / 160; v = Z / 160
    for k in range(NZ - 1):
        for j in range(NA):
            if slit(A[j] + math.pi / NA, (Z[k] + Z[k + 1]) / 2): continue
            j2 = (j + 1) % NA; faces.append((k * NA + j, k * NA + j2, (k + 1) * NA + j2, (k + 1) * NA + j)); uv.append([(u[j], v[k]), (u[j + 1], v[k]), (u[j + 1], v[k + 1]), (u[j], v[k + 1])])
    # The loose end over the left shoulder, narrow at the knot, with folds along it.
    rng = np.random.default_rng(3); w = rng.standard_normal(9); base = len(V); T, S = 16, 9
    for i in range(T):
        t = i / (T - 1); half = 26 + 34 * t ** .7; x0 = -92 - 62 * min(1, t * 2.2) ** .8; z0 = -40 - 235 * t; y0 = 40 + 10 * math.sin(t * 3)
        for q in range(S):
            e = q / (S - 1) * 2 - 1; V.append(((x0 - 34 * (1 - e * e) * .25 - 5 * math.sin(e * 7 + w[q % 9] * .4 + t * 1.5) * (.4 + t)) / 1000, (y0 + e * half) / 1000, (z0 + 10 * e * t) / 1000))
    for i in range(T - 1):
        for q in range(S - 1): a = base + i * S + q; faces.append((a, a + S, a + S + 1, a + 1)); uv.append([(q / 9, -i / 11), (q / 9, -(i + 1) / 11), ((q + 1) / 9, -(i + 1) / 11), ((q + 1) / 9, -i / 11)])
    me = bpy.data.meshes.new("Scarf"); me.from_pydata(V, [], faces); l = me.uv_layers.new(name="UVMap")
    for p, c in zip(me.polygons, uv):
        p.use_smooth = True
        for i, x in zip(p.loop_indices, c): l.data[i].uv = x
    me.materials.append(bpy.data.materials.new("Scarf")); ob = bpy.data.objects.new("Gun", me); bpy.context.scene.collection.objects.link(ob)
    # Only the edges show how thick it is: they turn in. The loose end has a back.
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); uvl = bm.loops.layers.uv.active; tail = [f for f in bm.faces if f.verts[0].index >= base]
    edges = [e for e in bm.edges if e.is_boundary and e.verts[0].index < base]
    new = bmesh.ops.extrude_edge_only(bm, edges=edges)['geom']; bm.normal_update()
    for v in (x for x in new if isinstance(x, bmesh.types.BMVert)): h = math.hypot(v.co.x, v.co.y); v.co.x *= 1 - .011 / h; v.co.y *= 1 - .011 / h
    for f in (x for x in new if isinstance(x, bmesh.types.BMFace)):
        f.smooth = True
        for lp in f.loops: a = math.atan2(lp.vert.co.y, lp.vert.co.x); lp[uvl].uv = (a * .66, lp.vert.co.z / .16)
    back = bmesh.ops.duplicate(bm, geom=tail)['geom']; bmesh.ops.reverse_faces(bm, faces=[x for x in back if isinstance(x, bmesh.types.BMFace)])
    bm.to_mesh(me); bm.free(); return ob

def print_cloth(path):
    """The woven check: dark hooks on pale cotton, threads, and a stripe where the pattern stops. It tiles."""
    n = 512; y, x = np.mgrid[0:n, 0:n]; c = n // 16; u, v = x % c / c, y % c / c; odd = (x // c + y // c) % 2
    hook = np.where(odd == 1, (np.abs(u - .5) < .3) & (np.abs(v - .5) < .3) | (np.abs(u - v) < .16), (np.abs(u + v - 1) < .10))
    g = np.where(hook, .36, .86); im = Image.fromarray((g * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(1.3)); g = np.asarray(im) / 255.
    rng = np.random.default_rng(1); weave = .93 + .07 * np.sin(x * math.pi) * np.sin(y * math.pi) + .06 * ((x + y) % 4 < 2); spots = np.asarray(Image.fromarray((rng.random((16, 16)) * 255).astype('uint8')).resize((n, n), 3)) / 255.
    g = g * weave * (.84 + .22 * spots); Image.fromarray(np.clip(g * 255, 0, 255).astype('uint8')).convert('RGB').resize((256, 256), 1).save(path)

if __name__ == "__main__":
    out, tex, *men = sys.argv[1:]; os.makedirs(out, exist_ok=True); print_cloth(f"{tex}/scarf.png"); ob = make(men); ob.data.calc_loop_triangles(); print("SCARF", len(ob.data.loop_triangles), [round(d * 1000) for d in ob.dimensions])
    bpy.ops.wm.save_as_mainfile(filepath="/tmp/ppl/scarf.blend") if os.path.isdir("/tmp/ppl") else None
    root = bpy.data.objects.new("scarf", None); bpy.context.scene.collection.objects.link(root); ob.parent = root; root.rotation_euler = (0, 0, -math.pi / 2)
    bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = root; bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    bpy.ops.export_scene.fbx(filepath=f"{out}/scarf.fbx", object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
