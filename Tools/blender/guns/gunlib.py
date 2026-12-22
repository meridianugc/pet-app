"""Building blocks for real-gun models. Millimetres, side view: x = forward, z = up, y = left.
The hand holds the gun at the origin. Everything is joined into one mesh with named materials."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))

def srgb(h):
    h = h.lstrip('#'); c = [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)

# name: color, metallic, roughness, texture
MATERIALS = {
    "Blued": ("#2F3238", 0.85, 0.32, "metal"), "Park": ("#3A3B3E", 0.55, 0.5, "metal"),
    "Stainless": ("#B9BBBE", 1.0, 0.28, "metal"), "Nickel": ("#D5D3CC", 1.0, 0.14, None),
    "Worn": ("#54555A", 0.85, 0.42, "metal"), "Polymer": ("#232427", 0.0, 0.58, "polymer"),
    "Olive": ("#4A4F38", 0.0, 0.6, "polymer"), "Tan": ("#9A8260", 0.0, 0.6, "polymer"),
    "TanMetal": ("#8F7A5B", 0.35, 0.5, "metal"), "Wood": ("#5C361E", 0.0, 0.42, "wood"),
    "WoodRed": ("#64301A", 0.0, 0.36, "wood"), "WoodPale": ("#A9713E", 0.0, 0.45, "wood"),
    "Smoke": ("#33302C", 0.0, 0.18, None), "Bakelite": ("#47200F", 0.0, 0.3, None), "Rubber": ("#121213", 0.0, 0.82, "polymer"),
    "Dark": ("#050506", 0.0, 0.9, None), "Brass": ("#C79A45", 1.0, 0.25, None),
    "Lens": ("#22406A", 0.6, 0.05, None), "White": ("#E9E9E4", 0.0, 0.5, None), "RedDot": ("#C4261D", 0.0, 0.4, None),
}
_m = {}

def mat(name):
    if name in _m: return _m[name]
    col, metal, rough, tex = MATERIALS[name]
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    c = (*srgb(col), 1)
    b.inputs["Base Color"].default_value = c; b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = rough
    m.diffuse_color = c
    if tex:
        img = nt.nodes.new("ShaderNodeTexImage"); img.image = bpy.data.images.load(os.path.join(HERE, "tex", tex + ".png"), check_existing=True)
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 1
        mix.inputs[6].default_value = c
        nt.links.new(img.outputs[0], mix.inputs[7]); nt.links.new(mix.outputs[2], b.inputs["Base Color"])
    _m[name] = m
    return m

PARTS = []
BORE = [0, 0]   # muzzle x, z

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); _m.clear(); PARTS.clear()

def _add(bm, m, bevel=0, seg=2, angle=30, smooth=35):
    me = bpy.data.meshes.new("p"); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("p", me); bpy.context.scene.collection.objects.link(o); me.materials.append(mat(m))
    if bevel > 0:
        b = o.modifiers.new("B", 'BEVEL'); b.width = bevel; b.segments = seg; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(angle)
        b.use_clamp_overlap = True; b.harden_normals = False
    o["smooth"] = smooth
    PARTS.append(o)
    return o

def rounded(pts, r=0, n=4):
    """Rounds polygon corners. A point may carry its own radius as a third number."""
    out = []; N = len(pts)
    for i, p in enumerate(pts):
        rad = p[2] if len(p) > 2 else r
        P = Vector(p[:2]); A = Vector(pts[i-1][:2]); B = Vector(pts[(i+1) % N][:2])
        if rad <= 0: out.append(P); continue
        a, b = A - P, B - P
        la, lb = a.length, b.length
        if la < 1e-6 or lb < 1e-6: out.append(P); continue
        a /= la; b /= lb
        ang = math.acos(max(-1, min(1, a.dot(b))))
        if ang > math.radians(172): out.append(P); continue
        d = min(rad / math.tan(ang / 2), la * 0.48, lb * 0.48)
        s, e = P + a * d, P + b * d
        for k in range(n + 1):
            t = k / n
            out.append((1-t)**2 * s + 2*t*(1-t) * P + t*t * e)
    return out

def prof(pts, w, m, r=0, bevel=1.2, y=0, seg=2, n=4, top=None):
    """Side outline pushed out to width w. `top` narrows the upper edge (slide or receiver slope)."""
    p = rounded(pts, r, n); bm = bmesh.new()
    zs = [q[1] for q in p]; lo, hi = min(zs), max(zs)
    def half(z): return w / 2 if top is None else w / 2 * (1 - (1 - top) * max(0, ((z - lo) / (hi - lo) - 0.55) / 0.45))
    a = [bm.verts.new((q[0], y - half(q[1]), q[1])) for q in p]; b = [bm.verts.new((q[0], y + half(q[1]), q[1])) for q in p]
    bm.faces.new(a); bm.faces.new(reversed(b))
    for i in range(len(p)):
        j = (i + 1) % len(p); bm.faces.new((a[i], b[i], b[j], a[j]))
    return _add(bm, m, bevel, seg)

def box(x0, x1, z0, z1, w, m, bevel=0.8, y=0): return prof([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], w, m, 0, bevel, y)

def lathe(sections, z, m, y=0, v=28, smooth=35):
    """Turned part along the barrel: [(x, radius), ...]."""
    bm = bmesh.new(); rings = []
    for x, r in sections:
        rings.append([bm.verts.new((x, y + r * math.cos(2*math.pi*k/v), z + r * math.sin(2*math.pi*k/v))) for k in range(v)])
    for A, B in zip(rings, rings[1:]):
        for k in range(v): bm.faces.new((A[k], A[(k+1) % v], B[(k+1) % v], B[k]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1])
    return _add(bm, m, 0, smooth=smooth)

def bar(x0, x1, z, r, m, y=0, v=24): 
    c = min(1.0, r * 0.15, abs(x1 - x0) * 0.3)
    return lathe([(x0, r - c), (x0 + c, r), (x1 - c, r), (x1, r - c)], z, m, y, v)

def muzzle(x, z, r=4.5):
    """The dark hole at the end of the barrel; also marks where the flash comes out."""
    lathe([(x - 3, r), (x + 0.25, r)], z, "Dark", v=18)
    BORE[0], BORE[1] = x, z

def pin(x, z, w, r, m, y=0, v=16):
    """A pin, screw or knob across the gun."""
    bm = bmesh.new(); c = min(0.6, r * 0.25)
    rings = []
    for yy, rr in ((-w/2, r - c), (-w/2 + c, r), (w/2 - c, r), (w/2, r - c)):
        rings.append([bm.verts.new((x + rr*math.cos(2*math.pi*k/v), y + yy, z + rr*math.sin(2*math.pi*k/v))) for k in range(v)])
    for A, B in zip(rings, rings[1:]):
        for k in range(v): bm.faces.new((A[k], A[(k+1) % v], B[(k+1) % v], B[k]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1])
    return _add(bm, m)

def post(x, z0, z1, r, m, y=0, v=16):
    bm = bmesh.new()
    A = [bm.verts.new((x + r*math.cos(2*math.pi*k/v), y + r*math.sin(2*math.pi*k/v), z0)) for k in range(v)]
    B = [bm.verts.new((x + r*math.cos(2*math.pi*k/v), y + r*math.sin(2*math.pi*k/v), z1)) for k in range(v)]
    for k in range(v): bm.faces.new((A[k], A[(k+1) % v], B[(k+1) % v], B[k]))
    bm.faces.new(A); bm.faces.new(B)
    return _add(bm, m, 0.5, 1)

def rod(p, q, r, m, v=12):
    """A straight rod between two 3D points (bipod legs, bolt handles)."""
    p, q = Vector(p), Vector(q); d = (q - p); L = d.length; rot = d.to_track_quat('Z', 'Y').to_matrix()
    bm = bmesh.new(); A = []; B = []
    for k in range(v):
        o = rot @ Vector((r*math.cos(2*math.pi*k/v), r*math.sin(2*math.pi*k/v), 0))
        A.append(bm.verts.new(p + o)); B.append(bm.verts.new(q + o))
    for k in range(v): bm.faces.new((A[k], A[(k+1) % v], B[(k+1) % v], B[k]))
    bm.faces.new(A); bm.faces.new(B)
    return _add(bm, m, 0.4, 1)

def ball(x, y, z, r, m):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=r)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(x, y, z)); return _add(bm, m)

def smooth_path(pts, r, n=5):
    q = rounded([pts[0]] + list(pts[1:-1]) + [pts[-1]], 0)
    out = [Vector(pts[0][:2])]
    for i in range(1, len(pts) - 1):
        P = Vector(pts[i][:2]); a = Vector(pts[i-1][:2]) - P; b = Vector(pts[i+1][:2]) - P
        d = min(r, a.length * 0.48, b.length * 0.48); s = P + a.normalized() * d; e = P + b.normalized() * d
        for k in range(n + 1):
            t = k / n; out.append((1-t)**2 * s + 2*t*(1-t) * P + t*t * e)
    out.append(Vector(pts[-1][:2])); return out

def strip(pts, t, w, m, r=8, bevel=0.7, y=0):
    """A bent strap following a path: trigger guards, triggers, wire stocks, slings loops."""
    p = smooth_path(pts, r); L = []; R = []
    for i, q in enumerate(p):
        d = (p[min(i+1, len(p)-1)] - p[max(i-1, 0)]).normalized(); nrm = Vector((-d.y, d.x)) * t / 2
        L.append(q + nrm); R.append(q - nrm)
    return prof([tuple(v) for v in L + R[::-1]], w, m, 0, bevel, y, 1)

def guard(x0, x1, ztop, zlow, m, w=9, t=3, square=False, r=14):
    strip([(x0, ztop), (x0 + (0 if square else 3), zlow), (x1 - (0 if square else 6), zlow), (x1, ztop)], t, w, m, 4 if square else r)

def trigger(x, z, h=24, m="Park", w=6, straight=False):
    strip([(x, z), (x - (1 if straight else 5), z - h * 0.55), (x + 4, z - h)], 4, w, m, 10)

def ribs(x0, x1, z0, z1, w, n, m, slant=0, t=0.45, duty=0.5):
    """Grasping grooves: thin raised bars on both sides."""
    step = (x1 - x0) / n
    for i in range(n):
        x = x0 + i * step
        for s in (-1, 1):
            prof([(x, z0), (x + step * duty, z0), (x + step * duty + slant, z1), (x + slant, z1)], t * 2, m, 0, 0.25, s * w / 2, 1)

def slot(x0, x1, z0, z1, w, m="Dark", side=0, t=0.3):
    """A cut-out drawn as a dark panel sitting flush on the surface. side: 0 both, -1 right, 1 left."""
    for s in ((-1, 1) if side == 0 else (side,)):
        r = min(z1 - z0, x1 - x0) * 0.3
        prof([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], t * 2, m, r, 0, s * w / 2, n=3)

def rail(x0, x1, z, w=21, m="Park", down=False, y=0, side=0):
    """Picatinny rail. side = -1/1 puts it on the right or left of the gun at height z."""
    k = -1 if down else 1; n = int((x1 - x0) / 10)
    if side:
        prof([(x0, z - 7), (x1, z - 7), (x1, z + 7), (x0, z + 7)], 3, m, 0, 0.4, y + side * 1.5, 1)
        for i in range(n): prof([(x0 + i*10 + 2.6, z - 10), (x0 + i*10 + 7.8, z - 10), (x0 + i*10 + 7.8, z + 10), (x0 + i*10 + 2.6, z + 10)], 3.2, m, 0, 0.6, y + side * 4.4, 1)
        return
    a, b = sorted((z, z + 3 * k)); box(x0, x1, a, b, w * 0.72, m, 0.3, y)
    for i in range(n):
        a, b = sorted((z + 2.8 * k, z + 6 * k)); box(x0 + i*10 + 2.6, x0 + i*10 + 7.8, a, b, w, m, 0.6, y)

def scope(x0, x1, z, m="Park", tube=15, bell=26, eye=21, base=None, mounts=None):
    L = x1 - x0
    lathe([(x0, eye - 1), (x0 + 2, eye), (x0 + L*0.16, eye), (x0 + L*0.22, tube), (x0 + L*0.66, tube), (x0 + L*0.78, bell), (x1 - 2, bell), (x1, bell - 1)], z, m, v=32)
    lathe([(x1 - 4, bell - 3), (x1 + 0.3, bell - 3)], z, "Lens", v=28); lathe([(x0 - 0.3, eye - 3), (x0 + 3, eye - 3)], z, "Lens", v=28)
    xc = x0 + L * 0.44
    bar(xc - 17, xc + 17, z, tube + 4, m); post(xc, z, z + tube + 16, 10, m); pin(xc, z, 0.1, 1, m)
    bm_y = tube + 8
    pin(xc, z, 2 * bm_y - 2, 10, m)
    ribs(x0 + L*0.17, x0 + L*0.2, z - 2, z + 2, eye * 2 - 4, 1, m)
    for xm in (mounts or (x0 + L*0.3, x0 + L*0.6)):
        bar(xm - 9, xm + 9, z, tube + 3.5, m)
        if base is not None: box(xm - 8, xm + 8, base, z - tube + 2, 20, m, 1)
        pin(xm, z - tube - 1, 34, 3.4, m)

def bipod(x, z, m="Park", h=210, spread=85, fwd=10, fold=False):
    box(x - 14, x + 14, z - 14, z, 30, m, 2)
    for s in (-1, 1):
        if fold: 
            rod((x, s*14, z - 10), (x + h, s*17, z - 12), 5.5, m); rod((x + h - 25, s*17, z - 12), (x + h, s*17, z - 12), 8, "Rubber")
        else:
            rod((x, s*12, z - 8), (x + fwd, s*spread, z - h), 5.5, m); rod((x + 2, s*20, z - 30), (x + fwd*0.6, s*spread*0.66, z - h*0.64), 7.5, m)
            ball(x + fwd, s*spread, z - h, 9, "Rubber")

def curved_mag(x, z, w, m, length=190, front=62, curve=0.35, tilt=8, steps=9, rib=True, floor=True):
    """A banana magazine hanging from (x = middle, z = top). curve: how far it swings forward (radians)."""
    F = []; R = []; px, pz = x, z; a = math.radians(-90 + tilt); step = length / steps
    for i in range(steps + 1):
        d = Vector((math.cos(a), math.sin(a))); nrm = Vector((-d.y, d.x))   # forward side
        F.append((px + nrm.x * front/2, pz + nrm.y * front/2)); R.append((px - nrm.x * front/2, pz - nrm.y * front/2))
        px += d.x * step; pz += d.y * step; a += curve / steps
    prof(F + R[::-1], w, m, 0, 2, seg=2)
    if rib:
        for f in (0.32, 0.62):
            mid = [(F[i][0]*(1-f) + R[i][0]*f, F[i][1]*(1-f) + R[i][1]*f) for i in range(1, steps)]
            strip(mid, 5, w + 2.2, m, 3)
    if floor:
        a0, b0 = Vector(F[-1]), Vector(R[-1]); d = Vector((math.cos(a), math.sin(a))) * 6; e = (a0 - b0).normalized() * 3
        prof([tuple(a0 + e), tuple(b0 - e), tuple(b0 - e + d), tuple(a0 + e + d)], w + 4, m, 0, 1)

def finish(name):
    """Applies everything, unwraps by box projection and joins into one mesh in metres."""
    sc = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get(); mats = []; bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    for o in PARTS:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); t = bmesh.new(); t.from_mesh(me)
        lim = math.radians(o["smooth"])
        for f in t.faces: f.smooth = True
        for e in t.edges: e.smooth = len(e.link_faces) == 2 and e.calc_face_angle(0) < lim
        t.to_mesh(me); t.free()
        k = o.material_slots[0].material
        if k not in mats: mats.append(k)
        n0 = len(bm.faces); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        for f in bm.faces[n0:]: f.material_index = mats.index(k)
        bpy.data.meshes.remove(me)
    for f in bm.faces:
        n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            c = l.vert.co
            l[uvl].uv = (c.x / 160, c.z / 160) if ax == 1 else (c.x / 160, c.y / 160) if ax == 2 else (c.y / 160, c.z / 160)
    for v in bm.verts: v.co *= 0.001
    bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for o in list(PARTS): bpy.data.objects.remove(o)
    PARTS.clear()
    ob = bpy.data.objects.new("Gun", me); sc.collection.objects.link(ob)
    for k in mats: me.materials.append(k)
    mz = bpy.data.objects.new("Muzzle", None); mz.location = (BORE[0] / 1000, 0, BORE[1] / 1000); sc.collection.objects.link(mz)
    me.calc_loop_triangles()
    return ob, mz, len(me.loop_triangles)
