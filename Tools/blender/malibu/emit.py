"""Turns a houselib builder into Blender objects, and exports / previews them."""
import bpy, os, math, sys
import numpy as np
from houselib import B, TEX
TEXDIR = os.environ.get("TEXDIR", os.path.join(os.path.dirname(__file__), "../../../Unity/PocketPetWorld/Assets/Resources/PocketPet/Tex/House"))

def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]; return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c]
def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); kind, hx = name.split("#"); tex, tile, sm = TEX[kind]; col = srgb(hx)
    m.diffuse_color = (*col, 1); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*col, 1); b.inputs["Roughness"].default_value = 1 - sm
    if kind == "Metal": b.inputs["Metallic"].default_value = .7
    if kind in ("Glass", "Rail"):
        b.inputs["Alpha"].default_value = .38 if kind == "Glass" else .22; b.inputs["Roughness"].default_value = .03
    if kind == "Water": b.inputs["Roughness"].default_value = .05; b.inputs["Alpha"].default_value = .8
    if kind in ("Glow", "Lamp"): b.inputs["Emission Color"].default_value = (*col, 1); b.inputs["Emission Strength"].default_value = 2
    if tex:
        uv = nt.nodes.new("ShaderNodeUVMap"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1 / tile, 1 / tile, 1); nt.links.new(uv.outputs[0], mp.inputs[0])
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{TEXDIR}/{tex}.jpg", check_existing=True); nt.links.new(mp.outputs[0], t.inputs[0])
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; mx.inputs[7].default_value = (*col, 1); nt.links.new(t.outputs[0], mx.inputs[6]); nt.links.new(mx.outputs[2], b.inputs["Base Color"])
        n = nt.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(f"{TEXDIR}/{tex}_n.png", check_existing=True); n.image.colorspace_settings.name = 'Non-Color'; nt.links.new(mp.outputs[0], n.inputs[0])
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs[0].default_value = .8; nt.links.new(n.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], b.inputs["Normal"])
    # the game culls back faces, so the previews do too
    out = nt.nodes["Material Output"]; g = nt.nodes.new("ShaderNodeNewGeometry"); tr = nt.nodes.new("ShaderNodeBsdfTransparent"); ms = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(g.outputs["Backfacing"], ms.inputs[0]); nt.links.new(b.outputs[0], ms.inputs[1]); nt.links.new(tr.outputs[0], ms.inputs[2]); nt.links.new(ms.outputs[0], out.inputs[0])
    return m
def planar(kind, pts):
    """box projection in metres (u level, v up); vertical boards swap them"""
    p = np.array(pts, float); n = np.zeros(3)
    for i in range(1, len(p) - 1): n += np.cross(p[i] - p[0], p[i + 1] - p[0])
    L = np.linalg.norm(n); n = n / L if L > 1e-9 else np.array([0, 0, 1.])
    if abs(n[2]) > .7: u, v = p[:, 0], p[:, 1]
    elif abs(n[0]) + abs(n[1]) < 1e-6: u, v = p[:, 0], p[:, 1]
    else:
        t = np.array([-n[1], n[0]]); t /= np.linalg.norm(t); u = p[:, 0] * t[0] + p[:, 1] * t[1]; v = p[:, 2]
    if kind.endswith("V"): u, v = v, u
    return list(zip(u.tolist(), v.tolist()))
def build(b, name="Near", smooth_angle=40):
    verts = []; index = {}; faces = []; mats = []; uvs = []; sm = []; names = []; seen = set()
    for mi, (mat, fs) in enumerate(b.q.items()):
        names.append(mat); kind = mat.split("#")[0]; tile = TEX[kind][1]
        for pts, uv, s in fs:
            ids = []
            for p in pts:
                k = (mi, round(p[0], 4), round(p[1], 4), round(p[2], 4)); i = index.get(k)
                if i is None: i = index[k] = len(verts); verts.append(p)
                ids.append(i)
            if len(set(ids)) < 3: continue
            if len(set(ids)) < len(ids):
                keep = [j for j in range(len(ids)) if ids[j] not in ids[:j]]; ids = [ids[j] for j in keep]; pts = [pts[j] for j in keep]; uv = [uv[j] for j in keep] if uv else None
            k2 = tuple(ids[ids.index(min(ids)):] + ids[:ids.index(min(ids))])
            if k2 in seen: continue
            seen.add(k2); faces.append(ids); mats.append(mi); sm.append(s); uvs.extend(uv or planar(kind, pts))
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(map(float, v)) for v in verts], [], faces)
    if len(me.polygons) != len(faces): raise RuntimeError("face mismatch")
    for n in names: me.materials.append(material(n))
    me.polygons.foreach_set("material_index", mats); me.polygons.foreach_set("use_smooth", sm)
    l = me.uv_layers.new(name="UVMap"); l.data.foreach_set("uv", np.array(uvs, np.float32).ravel()); me.update(); me.set_sharp_from_angle(angle=math.radians(smooth_angle))
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def export(objs, path):
    """Unity local axes come out as x = x, y = z, z = y."""
    for o in objs:
        o.data.transform(__import__("mathutils").Matrix.Rotation(math.pi, 4, 'Z')); o.data.update()
        # metres-per-tile goes into the UVs, so the game needs no per-material tiling
        u = o.data.uv_layers[0].data; a = np.zeros(len(u) * 2, np.float32); u.foreach_get("uv", a); a = a.reshape(-1, 2); k = np.ones(len(u), np.float32)
        for p in o.data.polygons: k[p.loop_start:p.loop_start + p.loop_total] = 1 / TEX[o.data.materials[p.material_index].name.split("#")[0]][1]
        u.foreach_set("uv", (a * k[:, None]).ravel())
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
        axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', use_mesh_modifiers=False, add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
def far_builder(b):
    f = B()
    for m, x0, x1, y0, y1, z0, z1 in b.far: f.box(m, x0, x1, y0, y1, z0, z1, skip="B")
    return f
def stage(sun=(48, 205), ground=None, night=False):
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 20; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 6; sc.cycles.transparent_max_bounces = 12
    sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .3
    w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (.45, .66, .95, 1) if not night else (.02, .03, .07, 1); bg.inputs[1].default_value = .9 if not night else .5
    l = bpy.data.lights.new("Sun", 'SUN'); l.energy = 4.2 if not night else .15; l.color = (1, .9, .76); l.angle = .01; o = bpy.data.objects.new("Sun", l); sc.collection.objects.link(o)
    el, az = math.radians(sun[0]), math.radians(sun[1]); d = __import__("mathutils").Vector((math.sin(az) * math.cos(el), math.cos(az) * math.cos(el), -math.sin(el))); o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
def shot(path, loc, tgt, lens=32, res=(1100, 620), samples=20):
    from mathutils import Vector
    sc = bpy.context.scene; c = bpy.data.cameras.new("C"); c.lens = lens; c.clip_end = 3000; o = bpy.data.objects.new("C", c); sc.collection.objects.link(o); sc.camera = o; o.location = loc; o.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x, sc.render.resolution_y = res; sc.cycles.samples = samples; sc.render.filepath = path; sc.render.image_settings.file_format = 'PNG'; bpy.ops.render.render(write_still=True)
