"""Kite, the company's helicopter: a smooth utility helicopter with open doors, door guns and seats.
    python3 kite.py OUT [look]     # OUT/bl-kite.fbx and OUT/kite.png (paint with panel lines, dust and shade); look = OUT/look.png
Nose at -y here, which is forward in the game. Pieces: Body (paint), Trim, Cabin, Windows, Rotor, TailRotor."""
import sys, os, math, numpy as np, bpy, bmesh
from mathutils import Matrix as M, Euler, Vector
OUT = sys.argv[1]; LOOK = 'look' in sys.argv; os.makedirs(OUT, exist_ok=True); pi = math.pi
bpy.ops.wm.read_factory_settings(use_empty=True); SC = bpy.context.scene

def rbox(sx, sy, sz, r=.01, at=(0, 0, 0), rot=(0, 0, 0), seg=1):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    if seg: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(r, .45 * min(sx, sy, sz)), segments=seg, affect='EDGES', profile=.5)
    bmesh.ops.transform(bm, matrix=M.Translation(at) @ Euler(rot).to_matrix().to_4x4(), verts=bm.verts); return bm

def cyl(r, d, at, rot=(0, 0, 0), bev=.01, seg=18):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=d)
    if bev: bmesh.ops.bevel(bm, geom=[e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) < 1e-6], offset=bev, segments=1, affect='EDGES')
    bmesh.ops.transform(bm, matrix=M.Translation(at) @ Euler(rot).to_matrix().to_4x4(), verts=bm.verts); return bm

def mat(n, c=(.5, .5, .5), rough=.6):
    m = bpy.data.materials.get(n) or bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = rough; return m

PAINT, GLASS, TRIM, GEAR, SEAT, FLOOR = mat('KitePaint', (.075, .083, .045)), mat('KiteGlass', (.008, .011, .013), .06), mat('Dark', (.013, .014, .018)), mat('Alloy', (.4, .42, .45), .4), mat('KiteSeat', (.16, .035, .025), .9), mat('KiteFloor', (.05, .054, .035), .9)

def part(name, bits, at=(0, 0, 0)):
    b = bmesh.new(); mats = []
    for bm, m in bits:
        if m is not None:
            if m not in mats: mats.append(m)
            for f in bm.faces: f.material_index = mats.index(m)
        t = bpy.data.meshes.new('t'); bm.to_mesh(t); bm.free(); b.from_mesh(t); bpy.data.meshes.remove(t)
    me = bpy.data.meshes.new(name); b.to_mesh(me); b.free(); [me.materials.append(m) for m in mats]
    me.transform(M.Translation(-Vector(at))); me.shade_smooth(); me.set_sharp_from_angle(angle=.65)
    o = bpy.data.objects.new(name, me); SC.collection.objects.link(o); o.location = at; return o

# ---------- the hull: rounded sections along its length ----------
S = [(-4.55, .10, 1.05, 1.25, 2), (-4.45, .34, .86, 1.46, 2.2), (-4.2, .62, .70, 1.66, 2.4), (-3.85, .86, .58, 1.86, 2.7), (-3.45, 1.02, .50, 2.10, 3), (-3.0, 1.12, .46, 2.34, 3.4), (-2.55, 1.17, .44, 2.48, 4), (-2.1, 1.18, .44, 2.54, 4.6), (-1.4, 1.18, .44, 2.56, 5), (1.0, 1.18, .44, 2.56, 5), (1.5, 1.16, .46, 2.55, 4.6), (2.1, 1.05, .60, 2.52, 3.8), (2.8, .82, .92, 2.46, 3), (3.6, .56, 1.28, 2.38, 2.5), (4.6, .40, 1.52, 2.30, 2.2), (6.0, .32, 1.64, 2.24, 2), (7.6, .26, 1.74, 2.20, 2), (8.9, .20, 1.84, 2.20, 2), (9.5, .10, 1.96, 2.18, 2)]
pr = lambda y: [float(np.interp(y, [q[0] for q in S], [q[j] for q in S])) for j in (1, 2, 3, 4)]
fine = np.arange(-4.55, 9.51, .05); T = np.array([pr(y) for y in fine])
for _ in range(12): T[1:-1] = (T[:-2] + 2 * T[1:-1] + T[2:]) / 4
ys = [-4.55, -4.52, -4.46, -4.36, -4.2, -4.02, -3.8, -3.55, -3.3, -3.06, -2.96, -2.7, -2.4, -2.08, -1.755, -.5, .755, 1.2, 1.6, 2.0, 2.4, 2.8, 3.2, 3.6, 4.2, 5, 6.4, 8, 9.1, 9.5]
N = 44; hull = bmesh.new(); rows = []
for y in ys:
    w, b, t, e = (float(np.interp(y, fine, T[:, j])) for j in range(4)); c, h, row = (b + t) / 2, (t - b) / 2, []
    for i in range(N): a = 2 * pi * (i + .5) / N; ca, sa = math.cos(a), math.sin(a); row.append(hull.verts.new((w * math.copysign(abs(ca) ** (2 / e), ca), y, c + h * math.copysign(abs(sa) ** (2 / e), sa))))
    rows.append(row)
for p, q in zip(rows, rows[1:]):
    for i in range(N): hull.faces.new((p[i], p[(i + 1) % N], q[(i + 1) % N], q[i]))
hull.faces.new(rows[0]); hull.faces.new(rows[-1])
def cut(co, no, lo, hi):
    fs = [f for f in hull.faces if lo < f.calc_center_median().y < hi]; g = set(fs) | {e for f in fs for e in f.edges} | {v for f in fs for v in f.verts}
    bmesh.ops.bisect_plane(hull, geom=list(g), plane_co=co, plane_no=no)
for z, lo, hi in ((1.60, -4.02, -3.06), (2.36, -4.02, -3.06), (1.49, -2.96, -2.08), (2.24, -2.96, -2.08), (.80, -4.36, -3.80), (1.18, -4.36, -3.80), (.72, -1.76, .76), (2.32, -1.76, .76)): cut((0, 0, z), (0, 0, 1), lo, hi)
for x, lo, hi in ((.05, -4.36, -3.06), (-.05, -4.36, -3.06), (.14, -4.36, -3.80), (-.14, -4.36, -3.80)): cut((x, 0, 0), (1, 0, 0), lo, hi)
bmesh.ops.recalc_face_normals(hull, faces=hull.faces); gone = []; glass = []
for f in hull.faces:
    c = f.calc_center_median(); s = abs(c.x)
    if -1.755 < c.y < .755 and .72 < c.z < 2.32 and s > 1: gone.append(f)
    elif (-4.02 < c.y < -3.06 and 1.60 < c.z < 2.36 and s > .05) or (-2.96 < c.y < -2.08 and 1.49 < c.z < 2.24 and s > .8) or (-4.36 < c.y < -3.80 and .80 < c.z < 1.18 and s > .14): glass.append(f)
gl = bmesh.new(); seen = {}
for f in glass: gl.faces.new([seen.setdefault(v, gl.verts.new(v.co - v.normal * .006)) if v not in seen else seen[v] for v in f.verts])
inner = bmesh.ops.duplicate(hull, geom=[f for f in hull.faces if f not in set(gone) | set(glass) and -2.1 < f.calc_center_median().y < 1.1])   # the cabin's own walls
back = [g for g in inner['geom'] if isinstance(g, bmesh.types.BMFace)]
bmesh.ops.delete(hull, geom=gone + glass, context='FACES'); back = [f for f in back if f.is_valid]
lin = bmesh.new(); seen2 = {}
for f in back: lin.faces.new([seen2[v] if v in seen2 else seen2.setdefault(v, lin.verts.new(v.co - v.normal * .05)) for v in reversed(f.verts)])
bmesh.ops.delete(hull, geom=back, context='FACES')

P, D, I, W = [(hull, PAINT)], [], [(lin, FLOOR)], [(gl, GLASS)]
def p(*b): P.extend((x, PAINT) for x in b)
def d(*b): D.extend((x, TRIM) for x in b)
def al(*b): D.extend((x, GEAR) for x in b)
for s in (-1, 1):
    x = s * 1.185
    p(rbox(.07, 2.62, .06, .015, (x, -.5, 2.34)), rbox(.05, 4.6, .045, .012, (x + s * .02, .7, 2.43)), rbox(.07, 2.6, .06, .015, (x, -.5, .70)), rbox(.07, .06, 1.66, .015, (x, -1.76, 1.53)), rbox(.07, .06, 1.66, .015, (x, .77, 1.53)))
    p(rbox(.05, 1.30, 1.60, .05, (x + s * .045, 1.52, 1.54), seg=2)); W += [(rbox(.012, .44, .52, .05, (x + s * .072, yy, 1.86)), GLASS) for yy in (1.22, 1.80)]
    d(rbox(.04, .92, .035, .01, (x + s * .01, -2.52, 2.26)), rbox(.04, .92, .035, .01, (x + s * .01, -2.52, 1.47)), rbox(.04, .035, .80, .01, (x + s * .0, -2.98, 1.87)), rbox(.04, .035, 1.5, .01, (x + s * .01, -2.05, 1.5)), rbox(.10, .05, .035, .008, (x + s * .03, -2.2, 1.36)), rbox(.10, .05, .035, .008, (x + s * .09, 1.0, 1.40)))
    p(rbox(.62, 2.5, .52, .17, (s * .62, .35, 2.80), seg=3)); d(cyl(.19, .12, (s * .62, -.93, 2.80), (pi / 2, 0, 0), .03), cyl(.17, .55, (s * .70, 1.72, 2.80), (pi / 2, 0, s * -.25), .02))
    d(cyl(.33, .22, (s * 1.42, -2.0, .33), (0, pi / 2, 0), .06, 22)); al(cyl(.10, .24, (s * 1.42, -2.0, .33), (0, pi / 2, 0), .02, 12)); p(rbox(.42, .12, .10, .03, (s * 1.22, -2.0, .42), (0, s * .25, 0)), cyl(.055, 1.0, (s * 1.32, -1.92, .88), (.15, s * -.12, 0), .01, 10))
    p(rbox(.30, 1.9, .05, .02, (s * 1.30, -.5, .47)))                                                   # step
    gx = s * 1.32
    d(*[cyl(.012, .80, (gx + .032 * math.cos(a), -2.35, 1.12 + .032 * math.sin(a)), (pi / 2, 0, 0), 0, 6) for a in np.arange(0, 6.28, 1.0472)], cyl(.055, .04, (gx, -2.70, 1.12), (pi / 2, 0, 0), .008, 12), cyl(.055, .05, (gx, -2.05, 1.12), (pi / 2, 0, 0), .008, 12), rbox(.14, .34, .16, .02, (gx, -1.80, 1.12)), rbox(.05, .05, .45, .01, (gx - s * .08, -1.80, .88)))
I += [(rbox(2.2, 3.1, .06, .01, (0, -.5, .66)), FLOOR), (rbox(2.2, .05, 1.8, .01, (0, 1.05, 1.5)), FLOOR), (rbox(2.2, .05, 1.7, .01, (0, -2.0, 1.45)), FLOOR)]
for x in (-.75, -.25, .25, .75):
    for yy, q in ((.70, 1), (-1.65, -1)): I += [(rbox(.44, .44, .06, .02, (x, yy - .05 * q, 1.08)), SEAT), (rbox(.44, .06, .62, .02, (x, yy + .20 * q, 1.44)), SEAT)]
p(rbox(.72, 3.6, .52, .18, (0, .55, 2.82), seg=3), rbox(.44, 1.0, .34, .12, (0, -.35, 3.08), seg=3)); d(cyl(.12, .62, (0, .1, 3.36)))
fn = bmesh.new(); pts = [(8.5, 2.1), (9.7, 2.05), (10.5, 3.85), (9.9, 3.9)]; a = [fn.verts.new((-.07, y, z)) for y, z in pts]; b = [fn.verts.new((.07, y, z)) for y, z in pts]
fn.faces.new(a); fn.faces.new(b[::-1]); [fn.faces.new((a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i])) for i in range(4)]; bmesh.ops.recalc_face_normals(fn, faces=fn.faces); bmesh.ops.bevel(fn, geom=fn.edges[:], offset=.05, segments=2, affect='EDGES'); p(fn, rbox(3.6, .75, .09, .035, (0, 9.35, 2.12), seg=2))
d(cyl(.05, .12, (.13, 10.15, 3.65), (0, pi / 2, 0), .01, 10))
for x in (-.42, .42): d(rbox(.03, .85, .03, .008, (x, -3.55, 2.02), (.52, 0, 0)))
d(rbox(.02, .02, .55, .004, (0, 3.6, 2.6)))
body, trim, cabin, wind = part('Body', P), part('Trim', D), part('Cabin', I), part('Windows', W)

# ---------- blades ----------
R = [(cyl(.34, .10, (0, .1, 3.62), (0, 0, 0), .03), TRIM), (cyl(.20, .12, (0, .1, 3.74), (0, 0, 0), .03), TRIM)]
for i in range(4):
    a = i * pi / 2; bm = bmesh.new(); rw = []
    for k in range(13):
        q = .35 + k / 12 * 7.7; w = .27 * (1 if k > 1 else .4 + .3 * k); sw = max(0, q - 7.0) * .22; z = 3.62 + .10 * math.sin(q / 4) - .0055 * q * q; tw = .16 - .02 * q; row = []
        for u, v in ((-.5, 0), (-.25, .05), (.5, 0), (-.25, -.035)): yy = u * 2 * w + sw; row.append(bm.verts.new((q * math.cos(a) - yy * math.sin(a), .1 + q * math.sin(a) + yy * math.cos(a), z + v + yy * tw)))
        rw.append(row)
    for k in range(12):
        for j in range(4): bm.faces.new((rw[k][j], rw[k][(j + 1) % 4], rw[k + 1][(j + 1) % 4], rw[k + 1][j]))
    bm.faces.new(rw[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); R += [(bm, TRIM), (cyl(.05, .75, (.45 * math.cos(a), .1 + .45 * math.sin(a), 3.62), (0, pi / 2, a), .01, 10), TRIM)]
rotor = part('Rotor', R, (0, .1, 3.62))
tail = part('TailRotor', [(rbox(.03, .17, 1.35, .014, (.22, 10.15 + math.sin(t) * .72, 3.65 + math.cos(t) * .72), (-t, 0, 0)), TRIM) for t in (.4 + i * pi / 2 for i in range(4))] + [(cyl(.09, .14, (.2, 10.15, 3.65), (0, pi / 2, 0), .02, 10), TRIM)], (.22, 10.15, 3.65))
pieces = [body, trim, cabin, wind, rotor, tail]

# ---------- the paint: panel lines, rivets, dust, soot and shade baked into one picture ----------
SC.render.engine = 'CYCLES'; SC.cycles.samples = 48; SC.world = bpy.data.worlds.new('w'); SC.world.use_nodes = True; SC.world.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); SC.world.light_settings.distance = 1.2
bpy.context.view_layer.objects.active = body; [o.select_set(o is body) for o in pieces]
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.004); bpy.ops.object.mode_set(mode='OBJECT')
im = bpy.data.images.new('kite', 1024, 1024); nt = PAINT.node_tree; keep = nt.nodes['Principled BSDF']; out = nt.nodes['Material Output']
def n(t, **k):
    q = nt.nodes.new('ShaderNode' + t); [setattr(q, a, v) for a, v in k.items()]; return q
def ma(op, a, b=0, c=0):
    q = n('Math', operation=op)
    for i, v in enumerate((a, b, c)):
        if hasattr(v, 'node'): nt.links.new(v, q.inputs[i])
        else: q.inputs[i].default_value = v
    return q.outputs[0]
def ramp(v, a, b, c=0, e=1):
    q = n('MapRange', interpolation_type='SMOOTHSTEP'); nt.links.new(v, q.inputs[0]); [setattr(q.inputs[i + 1], 'default_value', x) for i, x in enumerate((a, b, c, e))]; return q.outputs[0]
def mix(f, a, b):
    q = n('Mix', data_type='RGBA'); nt.links.new(f, q.inputs[0])
    for i, v in ((6, a), (7, b)):
        if hasattr(v, 'node'): nt.links.new(v, q.inputs[i])
        else: q.inputs[i].default_value = (*v, 1)
    return q.outputs[2]
co = n('TexCoord').outputs['Object']; sp = n('SeparateXYZ'); nt.links.new(co, sp.inputs[0]); X, Y, Z = sp.outputs
def noise(sc, det=6):
    q = n('TexNoise'); nt.links.new(co, q.inputs['Vector']); q.inputs['Scale'].default_value = sc; q.inputs['Detail'].default_value = det; return q.outputs[0]
line = lambda v, k: ma('ABSOLUTE', ma('SUBTRACT', ma('FRACT', ma('MULTIPLY', v, k)), .5))
ly, lz = ma('DIVIDE', line(Y, 1.1), 1.1), ma('DIVIDE', line(Z, 1.6), 1.6); near = ma('MINIMUM', ly, lz)
riv = ma('MULTIPLY', ramp(ma('ABSOLUTE', ma('SUBTRACT', near, .035)), .006, .010, 1, 0), ramp(line(ma('ADD', Y, Z), 13), .32, .40))
c = mix(ramp(noise(1.1), .35, .7), (.070, .078, .043), (.105, .112, .066)); c = mix(ramp(noise(22, 3), .55, .8, 0, .35), c, (.15, .15, .10))
c = mix(ma('MULTIPLY', ramp(ma('ADD', Z, ma('MULTIPLY', noise(2.2), 1.1)), 1.35, 2.1, .75, 0), 1), c, (.30, .235, .15))          # dust up from the ground
c = mix(ma('MULTIPLY', ma('MULTIPLY', ramp(Y, 1.7, 2.4), ramp(Y, 3.4, 6.5, 1, 0)), ma('MULTIPLY', ramp(Z, 2.0, 2.5), ramp(noise(3), .3, .6, .4, .9))), c, (.012, .012, .012))   # soot behind the exhausts
c = mix(ramp(near, .004, .010, .85, 0), c, (.012, .013, .009)); c = mix(ma('MULTIPLY', riv, .55), c, (.02, .021, .014))
ao = n('AmbientOcclusion', samples=16); ao.inputs['Distance'].default_value = .9; mu = n('Mix', data_type='RGBA', blend_type='MULTIPLY'); mu.inputs[0].default_value = .85; nt.links.new(c, mu.inputs[6]); nt.links.new(ao.outputs['Color'], mu.inputs[7])
em = n('Emission'); nt.links.new(mu.outputs[2], em.inputs[0]); nt.links.new(em.outputs[0], out.inputs[0]); tx = n('TexImage'); tx.image = im; nt.nodes.active = tx
bpy.ops.object.bake(type='EMIT', margin=6); im.filepath_raw = OUT + '/kite.png'; im.file_format = 'PNG'; im.save()
nt.links.new(tx.outputs[0], keep.inputs['Base Color']); keep.inputs['Roughness'].default_value = .55; nt.links.new(keep.outputs[0], out.inputs[0])
for x in list(nt.nodes):
    if x not in (keep, out, tx): nt.nodes.remove(x)

if LOOK:
    SC.world.node_tree.nodes['Background'].inputs[0].default_value = (.5, .62, .8, 1); SC.world.node_tree.nodes['Background'].inputs[1].default_value = .7
    su = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); su.data.energy = 3.4; su.rotation_euler = (.9, .1, -.7); SC.collection.objects.link(su); SC.view_settings.view_transform = 'AgX'
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); SC.collection.objects.link(cam); SC.camera = cam; cam.data.lens = 40; SC.cycles.samples = 20; SC.cycles.use_denoising = True; SC.render.resolution_x, SC.render.resolution_y = 1100, 560
    for k, at in enumerate(((-10, -12, 1.2), (-9, -1, -2.5))):
        cam.location = at; cam.rotation_euler = (Vector((0, 1.2, 1.9)) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); SC.render.filepath = OUT + '/look%d.png' % k; bpy.ops.render.render(write_still=True)

root = bpy.data.objects.new('bl-kite', None); SC.collection.objects.link(root); tris = 0
for o in pieces: o.parent = root; o.data.calc_loop_triangles(); tris += len(o.data.loop_triangles); print('OBJ', o.name, len(o.data.loop_triangles), [m.name for m in o.data.materials])
print('TRIS', tris); [bpy.data.objects.remove(o) for o in list(SC.objects) if o.type in ('LIGHT', 'CAMERA')]
bpy.ops.export_scene.fbx(filepath=OUT + '/bl-kite.fbx', use_selection=False, object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP')
