"""Draws the one picture every tree, bush and wild plant in the game is cut from.

    python leaves.py OUT_DIR [cell ...]        (needs bpy, numpy, scipy, pillow)

Left half: four barks side by side, each 256 px around the trunk, repeating up the picture.
Right half: eight 512 px cells of real modeled twigs, rendered flat with soft shade in the depth:
  0 oak  1 linden  2 birch  3 pine  4 spruce  5 shrub  6 shrub in flower  7 meadow grass
Writes tree_c.png (color + cut-out) and tree_n.png (which way each leaf faces).
"""
import sys, os, math, random
import numpy as np
from PIL import Image
OUT = sys.argv[1]; WANT = [int(a) for a in sys.argv[2:]] or list(range(8))
os.makedirs(OUT, exist_ok=True)
import bpy
from mathutils import Vector, Matrix, Euler

RES = 512


def linear(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c]


class Sheet:
    """Collects leaf and twig faces with a color per corner."""
    def __init__(self): self.v, self.f, self.c = [], [], []

    def leaf(self, at, along, up, length, width, shape, color, fold=.25, droop=.25, vein=.8, n=7):
        along = along.normalized(); side = along.cross(up).normalized(); up = side.cross(along).normalized()
        base = len(self.v)
        for i in range(n + 1):
            t = i / n; w = shape(t) * width / 2
            mid = at + along * (length * t) - up * (droop * length * t * t)
            for s, k in ((-1, 1), (-.5, .93), (0, vein), (.5, .93), (1, 1)):
                self.v.append(mid + side * (w * s) + up * (abs(s) * w * fold))
                ripple = 1 if s == 0 else 1 + .1 * math.sin(t * 38 + abs(s) * 5)
                self.c.append([x * k * ripple for x in color])
        for i in range(n):
            for j in range(4):
                a = base + i * 5 + j; self.f.append((a, a + 1, a + 6, a + 5))

    def twig(self, a, b, r0, r1, color):
        d = (b - a).normalized(); s = d.cross(Vector((.3, .2, 1))).normalized(); u = s.cross(d); base = len(self.v)
        for p, r in ((a, r0), (b, r1)):
            for i in range(5):
                q = i * math.tau / 5; self.v.append(p + (s * math.cos(q) + u * math.sin(q)) * r); self.c.append(color)
        for i in range(5): j = (i + 1) % 5; self.f.append((base + i, base + j, base + 5 + j, base + 5 + i))


def oval(t): return max(0.02, math.sin(math.pi * min(1, t * .97 + .03) ** .8) ** .85)
def heart(t): return max(0.02, (1 - t) ** .62 * min(1, (t + .05) * 4.5) ** .6 * (1 + .35 * math.sin(math.pi * t)))
def lobed(t): return max(0.03, oval(t) * (0.72 + .3 * math.cos(t * 25)))
def strap(t): return max(0.02, min(1, t * 8) * (1 - t) ** .6)


def shade(rng, hexes, spread=.22):
    a = linear(rng.choice(hexes)); k = 1 + rng.uniform(-spread, spread)
    return [a[0] * k * (1 + rng.uniform(-.08, .12)), a[1] * k, a[2] * k * (1 + rng.uniform(-.15, .1))]


def spray(rng, tips, spots, reach=.92, wood='4A3826'):
    """Twigs fanning out from the bottom middle; gives back where leaves can sit."""
    s = Sheet(); out = []; wood = linear(wood); root = Vector((0, -.95, -.1))
    for i in range(tips):
        q = i * 2.399 + rng.random(); r = math.sqrt((i + .5) / tips) * reach
        tip = Vector((math.cos(q) * r, math.sin(q) * r, rng.uniform(-.25, .25) - r * .15))
        mid = (root * .35 + tip * .65) + Vector((rng.uniform(-.1, .1), rng.uniform(-.1, .1), -.12))
        s.twig(root, mid, .009, .007, wood); s.twig(mid, tip, .007, .003, wood)
        for k in range(spots):
            t = (k + .1) / spots; p = mid.lerp(tip, t); d = (tip - mid).normalized(); out.append((p, d, t))
        out.append((tip, (tip - mid).normalized(), 1.2))
    return s, out


def broad(seed, tips, spots, length, width, shape, hexes, flowers=None, wood='4A3826', droop=.25):
    rng = random.Random(seed); s, at = spray(rng, tips, spots, .97 - length * .75, wood)
    for p, d, t in at:
        for side in (-1, 1):
            turn = Matrix.Rotation(side * rng.uniform(.5, 1.15), 3, 'Z'); a = turn @ d; a.z += rng.uniform(-.25, .35)
            up = Vector((rng.uniform(-.55, .55), rng.uniform(-.35, .75), 1)).normalized(); k = rng.uniform(.75, 1.15)
            s.leaf(p + Vector((0, 0, rng.uniform(-.05, .12))), a, up, length * k, width * k, shape, shade(rng, hexes), rng.uniform(.1, .4), rng.uniform(.1, droop * 2), .72)
    if flowers:
        for i in range(34):
            q = i * 2.399; r = math.sqrt((i + .5) / 34) * .8; c = Vector((math.cos(q) * r, math.sin(q) * r, .3 + rng.uniform(0, .1))); tint = rng.choice(flowers)
            for n in range(5):
                a = Vector((math.cos(n * math.tau / 5 + i), math.sin(n * math.tau / 5 + i), .25)); s.leaf(c, a, Vector((0, 0, 1)), .085, .075, oval, shade(rng, [tint], .08), .2, .1, .9, 4)
            for n in range(4):
                a = Vector((math.cos(n * 1.57), math.sin(n * 1.57), .8)); s.leaf(c, a, Vector((0, 0, 1)), .02, .018, oval, linear('E8B93A'), .1, .1, 1, 3)
    return s


def bough(seed, needle, thick, step, hexes, fan, wood):
    """A flat conifer bough: a stem up the middle, side shoots, needles all round each."""
    rng = random.Random(seed); s = Sheet(); w = linear(wood)
    def dress(a, b, full):
        n = max(3, int((b - a).length / step)); d = (b - a).normalized()
        for i in range(n + 1):
            p = a.lerp(b, i / n)
            for m in range(full):
                q = rng.uniform(0, math.tau); side = d.cross(Vector((0, 0, 1))).normalized(); up = side.cross(d)
                out = (side * math.cos(q) + up * math.sin(q) * .6 + d * rng.uniform(.45, 1.0)).normalized()
                s.leaf(p, out, Vector((rng.uniform(-.3, .3), rng.uniform(-.3, .3), 1)), needle * rng.uniform(.75, 1.15), thick, strap, shade(rng, hexes, .25), .1, .1, 1, 2)
    root = Vector((0, -.98, 0)); top = Vector((0, .9, -.05)); s.twig(root, top, .022, .006, w); dress(root.lerp(top, .1), top, 5)
    for i in range(fan):
        t = .06 + .84 * i / fan; a = root.lerp(top, t); reach = (.82 * (1 - t) ** .7 + .1) * rng.uniform(.88, 1.08)
        for e in (-1, 1):
            b = a + Vector((e * reach, reach * rng.uniform(.5, .75), rng.uniform(-.12, .06))); b.x = max(-.97 + needle * .6, min(.97 - needle * .6, b.x)); b.y = min(b.y, .97 - needle * .7)
            s.twig(a, b, .01, .003, w); dress(a, b, 4)
            for h in (.4, .7):
                m = a.lerp(b, h); c = m + Vector((e * reach * .22, reach * .34, .02)); c.x = max(-.95 + needle * .6, min(.95 - needle * .6, c.x)); c.y = min(c.y, .96 - needle * .7); s.twig(m, c, .006, .002, w); dress(m, c, 4)
    return s


def meadow(seed):
    rng = random.Random(seed); s = Sheet()
    for i in range(210):
        x = rng.gauss(0, .3); x = max(-.6, min(.6, x)); h = rng.uniform(.6, 1.75) * (1 - abs(x) * .5); lean = x * .35 + rng.gauss(0, .16)
        s.leaf(Vector((x, -.99, rng.uniform(-.3, .3))), Vector((lean, 1, 0)), Vector((rng.uniform(-.5, .5), 0, 1)), h, rng.uniform(.014, .03), strap, shade(rng, ['7F9A45', '93A650', '6B8A3A', 'B0A968', 'A39A5A']), .2, rng.uniform(-.1, .2), .9, 8)
    for i in range(26):
        x = rng.uniform(-.55, .55); y = rng.uniform(.0, .75); top = Vector((x * 1.25, y, .35)); s.twig(Vector((x, -.98, .3)), top, .006, .004, linear('6E8A40'))
        kind = i % 3; tint = ['F4F1E6', 'E9C646', '8F6BC4'][kind]
        for n in range(9):
            q = n * math.tau / 9; s.leaf(top, Vector((math.cos(q), math.sin(q) * .8, .2)), Vector((0, 0, 1)), .075 if kind < 2 else .05, .03, oval, shade(rng, [tint], .08), .1, .1, .95, 3)
        for n in range(5): s.leaf(top + Vector((0, 0, .01)), Vector((math.cos(n * 1.26), math.sin(n * 1.26), .5)), Vector((0, 0, 1)), .022, .02, oval, linear('C98A1E'), 0, 0, 1, 2)
    return s


CELLS = [
    lambda: broad(1, 36, 6, .23, .125, lobed, ['4F7A2E', '5C8834', '3F6A27', '6E9640']),
    lambda: broad(2, 32, 5, .19, .15, heart, ['5B8F38', '6BA043', '497A2D', '7DAE4F']),
    lambda: broad(3, 48, 6, .125, .09, heart, ['7FA544', '93B552', '6B9338', 'A9BF5A'], wood='5A4636', droop=.4),
    lambda: bough(4, .21, .015, .021, ['3E6636', '4C7840', '2F5530', '5E8848'], 9, '6A4A32'),
    lambda: bough(5, .08, .017, .014, ['2F5438', '3A6242', '26482F', '4A7450'], 13, '5A4232'),
    lambda: broad(6, 56, 6, .115, .062, oval, ['3F6B2C', '4D7C34', '335A25', '679043']),
    lambda: broad(7, 52, 6, .12, .066, oval, ['47742F', '568538', '3A6228'], ['E46E9A', 'F3A6C2', 'D94F86', 'F7E6EC']),
    lambda: meadow(8),
]


def scene():
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 3
    sc.render.film_transparent = True; sc.view_settings.view_transform = 'Raw'; sc.render.image_settings.file_format = 'OPEN_EXR'; sc.render.image_settings.color_mode = 'RGBA'
    sc.render.resolution_x = sc.render.resolution_y = RES
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1)
    cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = 2; o = bpy.data.objects.new('c', cam); o.location = (0, 0, 5); sc.collection.objects.link(o); sc.camera = o
    return sc


def material(normals):
    m = bpy.data.materials.new('m'); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; n.clear(); out = n.new('ShaderNodeOutputMaterial')
    if normals:
        g = n.new('ShaderNodeNewGeometry'); a = n.new('ShaderNodeVectorMath'); a.operation = 'MULTIPLY_ADD'; a.inputs[1].default_value = (.5, .5, .5); a.inputs[2].default_value = (.5, .5, .5); e = n.new('ShaderNodeEmission')
        l.new(g.outputs['Normal'], a.inputs[0]); l.new(a.outputs[0], e.inputs[0]); l.new(e.outputs[0], out.inputs[0])
    else:
        c = n.new('ShaderNodeVertexColor'); c.layer_name = 'c'; d = n.new('ShaderNodeBsdfDiffuse'); l.new(c.outputs[0], d.inputs[0])
        t = n.new('ShaderNodeBsdfTranslucent'); l.new(c.outputs[0], t.inputs[0]); x = n.new('ShaderNodeMixShader'); x.inputs[0].default_value = .25; l.new(d.outputs[0], x.inputs[1]); l.new(t.outputs[0], x.inputs[2]); l.new(x.outputs[0], out.inputs[0])
    return m


def read(path):
    i = bpy.data.images.load(path); i.colorspace_settings.name = 'Non-Color'; a = np.empty(RES * RES * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(RES, RES, 4)[::-1]


def spread(rgb, a, rounds=64):
    """Runs the leaf colors out past their edges, so the cut-out never shows a dark rim."""
    from scipy import ndimage as nd
    i = nd.distance_transform_edt(a < .5, return_distances=False, return_indices=True); return rgb[tuple(i)]


def cell(k):
    s = CELLS[k](); sc = scene(); me = bpy.data.meshes.new('l'); me.from_pydata([tuple(v) for v in s.v], [], s.f); at = me.color_attributes.new('c', 'FLOAT_COLOR', 'POINT')
    at.data.foreach_set('color', np.c_[np.clip(np.array(s.c, np.float32), 0, 1), np.ones(len(s.c), np.float32)].ravel()); o = bpy.data.objects.new('l', me); sc.collection.objects.link(o)
    got = []
    for normals in (False, True):
        me.materials.clear(); me.materials.append(material(normals)); sc.render.filepath = f'/tmp/leafcell{k}{int(normals)}.exr'; bpy.ops.render.render(write_still=True); got.append(read(sc.render.filepath))
    col, nor = got; a = col[..., 3]; rgb = col[..., :3] / np.maximum(a, 1e-3)[..., None]; n = nor[..., :3] / np.maximum(nor[..., 3], 1e-3)[..., None]
    rgb = spread(rgb, a); n = spread(n, a); n = n * 2 - 1; n[..., 2] = np.abs(n[..., 2]) + .25; n /= np.linalg.norm(n, axis=-1, keepdims=True)
    edge = np.ones_like(a); edge[:6] = edge[-2:] = 0; edge[:, :6] = edge[:, -6:] = 0
    srgb = np.where(rgb <= .0031308, rgb * 12.92, 1.055 * np.maximum(rgb, 1e-6) ** (1 / 2.4) - .055)
    print('cell', k, 'cover', float((a > .5).mean()), 'color', rgb[a > .5].mean(0))
    return np.dstack([np.clip(srgb, 0, 1), a * edge]), n * .5 + .5


def barks():
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'surfaces')); keep = sys.argv; sys.argv = ['x', '/tmp/x', 'none']
    import importlib.util; spec = importlib.util.spec_from_file_location('bake', os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'surfaces', 'bake.py')); b = importlib.util.module_from_spec(spec)
    try: spec.loader.exec_module(b)
    except SystemExit: pass
    sys.argv = keep; S = b.S; out = []
    def mix(c0, c1, t): return np.array(linear(c0)) * (1 - t[..., None]) + np.array(linear(c1)) * t[..., None]
    def furrow(seed, n, lo): e = b.warp(b.noise(seed, lo, n, .6, 1, 5), seed + 7, .05); return 1 - np.abs(e * 2 - 1) ** .7
    # Oak: deep furrows. Linden/maple: shallow plates. Birch: white with dark dashes. Pine: rust plates.
    f = furrow(1, 40, 6); fine = b.noise(5, 20, 200, .6, 1, 3); h = 1 - f * .8 + fine * .15; out.append((mix('3B2E24', '8A7763', np.clip(h * .85 + fine * .2 - .15, 0, 1)), h * .025))
    f = furrow(11, 60, 10); fine = b.noise(15, 20, 200, .7, 1, 2); moss = b.noise(16, 1, 6, 1.2); h = 1 - f * .4 + fine * .2; c = mix('5B5047', 'A09586', np.clip(h * .8, 0, 1)); c = c * (1 - moss[..., None] ** 4 * .4) + np.array(linear('66703F')) * moss[..., None] ** 4 * .4; out.append((c, h * .012))
    d = b.noise(21, 6, 60, .7, 4, 1); dash = np.clip((d - .74) * 9, 0, 1); peel = b.noise(23, 3, 30, 1, 5, 1); c = mix('D9D2C4', 'F3EFE6', peel); c = c * (1 - dash[..., None]) + np.array(linear('2E2925')) * dash[..., None]; out.append((c, peel * .004 - dash * .006))
    c1, c2, i = b.cells(31, 150, 1, 5); crack = np.clip((c2 - c1) * 22, 0, 1); fine = b.noise(33, 10, 200, .7); c = mix('2F231C', '9A6A4A', crack * (.55 + fine * .5)); out.append((c, crack * .02 + fine * .004))
    cols, nors = [], []
    for c, h in out:
        gy, gx = np.gradient(np.pad(h, 2, mode='wrap')); k = S / 1.0; n = np.dstack([-gx[2:-2, 2:-2] * k, gy[2:-2, 2:-2] * k, np.ones((S, S))]); n /= np.linalg.norm(n, axis=-1, keepdims=True)
        srgb = np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - .055)
        def fit(a): return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((256, 512), Image.LANCZOS), np.float32) / 255
        cols.append(np.tile(fit(srgb), (4, 1, 1))); nors.append(np.tile(fit(n * .5 + .5), (4, 1, 1)))
    return np.concatenate(cols, 1), np.concatenate(nors, 1)


C = np.zeros((2048, 2048, 4), np.float32); N = np.full((2048, 2048, 3), .5, np.float32); N[..., 2] = 1
old = OUT + '/tree_c.png'
if os.path.exists(old) and len(WANT) < 8: C = np.asarray(Image.open(old), np.float32) / 255; N = np.asarray(Image.open(OUT + '/tree_n.png').convert('RGB'), np.float32) / 255; C = C.copy(); N = N.copy()
c, n = barks(); C[:, :1024, :3] = c; C[:, :1024, 3] = 1; N[:, :1024] = n
for k in WANT:
    c, n = cell(k); y, x = k // 2 * 512, 1024 + k % 2 * 512; C[y:y + 512, x:x + 512] = c; N[y:y + 512, x:x + 512] = n
Image.fromarray((C * 255 + .5).astype(np.uint8)).save(old); Image.fromarray((N * 255 + .5).astype(np.uint8)).save(OUT + '/tree_n.png')
