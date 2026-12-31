"""Lights the lab once, for good, and writes it for the game: python3 bake.py <out folder> [quick]

Blender works out the light of every strip and lamp. Walls and floors get theirs in one picture (map.png); everything
else carries it at its corners, with the way most of it comes from. A second round with the lamps out and only the sky
outside goes in the fourth channel, so the day comes in through the glass. LabRoom.cs reads it. Then cubes.py, pack.py."""
import sys, os, math, struct, numpy as np, bpy
from scipy import ndimage
from PIL import Image
import scene, lab
from shapes import MATS, TILE, charts, pieces, ZONES
out = sys.argv[1]; quick = 'quick' in sys.argv; SIZE = 1024 if quick else 2048; SP = 24 if quick else 224; AMAX = 4.0; EXPO = float(os.environ.get('EXPO', '0.8')); os.makedirs(out, exist_ok=True)
lin = scene.lin; enc = lambda c: np.where(c > .0031308, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055, c * 12.92); lum = lambda c: c @ np.array([.2126, .7152, .0722])
P_ = scene.make(diffuse=True, real=False, skip=('holo', 'glass', 'glow') + tuple(MATS)); s = bpy.context.scene; s.cycles.use_denoising = False; s.cycles.max_bounces = 8; s.cycles.sample_clamp_indirect = 8; s.render.bake.margin = 0; s.render.bake.use_pass_color = False
keys = sorted(P_); T, N, AX, C, K, UV = [], [], [], [], [], []
for i, k in enumerate(keys):
    for t, n, a, c, w in P_[k]: T.append(t); N.append(n); AX.append(a); C.append(np.broadcast_to(c, t.shape)); K.append(np.full(len(t), i)); UV.append(w if w is not None else np.zeros((len(t), 3, 3)))
T, N, AX, C, K, UV = map(np.concatenate, (T, N, AX, C, K, UV)); C = np.clip(C, 0, 1); kind = np.array([MATS.index(k[0]) for k in keys])[K]; isMap = np.array([k[2] == 'map' for k in keys])[K]; glow = kind == MATS.index('glow'); ghost = np.isin(kind, [MATS.index('glass'), MATS.index('holo')])
# where each sheet goes in the picture
def lay(s_):
    order = sorted(range(len(charts)), key=lambda i: -charts[i][0][1] * charts[i][1]); at = {}; x = y = row = 0
    for i in order:
        w, h = (int(math.ceil(q * charts[i][1] * s_)) + 5 for q in charts[i][0]); turn = h > w and False
        if x + w > SIZE: x, y, row = 0, y + row, 0
        if w > SIZE or y + h > SIZE: return None
        at[i] = (x + 2.5, y + 2.5); x += w; row = max(row, h)
    return at
sc = 40.
while (at := lay(sc)) is None: sc *= .985
print('picture:', '%.1f' % sc, 'dots a meter', len(T), 'triangles', flush=True); ci = UV[..., 2].astype(int); fine = np.array([c[1] for c in charts]); AT = np.array([at[i] for i in range(len(charts))]); uv = (UV[..., :2] * (fine[ci] * sc)[..., None] + AT[ci]) / SIZE
def material(m, img, day):
    nt = m.node_tree; n = nt.nodes.get('pic') or nt.nodes.new('ShaderNodeTexImage'); n.name = 'pic'; n.image = img; nt.nodes.active = n
mats = {}
def obj(name, sel, uv_=None):
    m = bpy.data.materials.get(name) or scene.material(name if name == 'glow' else 'flat_' + name, True); mats[name] = m; o = scene.mesh(name, T[sel], N[sel], C[sel], m)
    if uv_ is not None: l = o.data.uv_layers.new(name='u'); l.data.foreach_set('uv', uv_[sel].astype('f').ravel())
    return o
sheets = obj('sheets', isMap, uv); rest = obj('rest', ~isMap & ~glow & ~ghost); lamps = obj('glow', glow); mats['glow'].cycles.emission_sampling = 'FRONT_BACK'
# rock all round, so no sky gets in where there's none
import shapes
shapes.parts.clear(); shapes.charts.clear(); lab.lathe(lab.P, [(19.3, 8.2), (19.3, 12.0), (0, 12.0)], 'rock', '#333333', -45, 225); lab.box((4, -80, 12.2), (30, 9, .3), 'rock', '#333333'); lab.lathe(lab.R, [(0, 12.35), (19, 12.35)], 'rock', '#333333', 180, 297); lab.box((12, -88, 12.35), (14, 10, .1), 'rock', '#333333'); lab.box((-3, -88, 12.35), (14, 10, .1), 'rock', '#333333')
for (m, g, z), L in shapes.parts.items(): scene.mesh('mass', np.concatenate([q[0] for q in L]), np.concatenate([q[1] for q in L]), np.concatenate([np.broadcast_to(q[3], q[0].shape) for q in L]), mats['rest'])
W = s.world.node_tree; bg = W.nodes['Background']; tc = W.nodes.new('ShaderNodeTexCoord'); sx = W.nodes.new('ShaderNodeSeparateXYZ'); mr = W.nodes.new('ShaderNodeMapRange'); mr.inputs[1].default_value = -.15; mr.inputs[2].default_value = .05; mr.inputs[3].default_value = .35; mr.inputs[4].default_value = 1; W.links.new(tc.outputs['Generated'], sx.inputs[0]); W.links.new(sx.outputs[2], mr.inputs[0]); bg.inputs[0].default_value = (1, 1, 1, 1)
def day(on):
    "lamps out, sky in; or the other way round"
    e = next(n for n in mats['glow'].node_tree.nodes if n.type == 'EMISSION'); e.inputs[1].default_value = 0 if on else scene.GLOW
    if on: W.links.new(mr.outputs[0], bg.inputs[1])
    else:
        for l in list(bg.inputs[1].links): W.links.remove(l)
        bg.inputs[1].default_value = 0
def bake(o, size, samples):
    img = bpy.data.images.new('b', size, size, float_buffer=True); img.colorspace_settings.name = 'Non-Color'; nt = o.data.materials[0].node_tree; n = nt.nodes.get('pic') or nt.nodes.new('ShaderNodeTexImage'); n.name = 'pic'; n.image = img; nt.nodes.active = n; s.cycles.samples = samples
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True); a = np.empty(size * size * 4, 'f'); img.pixels.foreach_get(a); bpy.data.images.remove(img); return a.reshape(size, size, 4)[..., :3]
def probes(P, Nn, samples):
    "light at any points, facing any way: a speck of paper at each, which nothing else sees"
    k = len(P); size = 2 * int(math.ceil(math.sqrt(k))) + 2; a = np.where(np.abs(Nn[:, 2:3]) < .9, [[0, 0, 1.]], [[1., 0, 0]]); x = np.cross(a, Nn); x /= np.linalg.norm(x, axis=1)[:, None]; y = np.cross(Nn, x); t = np.stack([P - x * .001 - y * .001, P + x * .002 - y * .001, P - x * .001 + y * .002], 1); w = (size - 2) // 2; i, j = np.arange(k) % w, np.arange(k) // w; c = np.stack([i * 2., j * 2.], 1); u = np.stack([c + (.05, .05), c + (1.7, .05), c + (.05, 1.7)], 1) / size
    m = bpy.data.materials.get('speck') or scene.material('speck', True) if False else scene.material('flat_speck', True); o = scene.mesh('specks', t, np.repeat(Nn[:, None], 3, 1), np.ones((k, 3, 3)), m); l = o.data.uv_layers.new(name='u'); l.data.foreach_set('uv', u.astype('f').ravel())
    for q in ('camera', 'diffuse', 'glossy', 'transmission', 'volume_scatter', 'shadow'): setattr(o, 'visible_' + q, False)
    r = bake(o, size, samples)[j * 2, i * 2]; bpy.data.objects.remove(o); return r
# corners: a touch in from the corner, so what stands against it doesn't blacken it
vi = np.flatnonzero(~isMap & ~glow); VT = T[vi]; FN = np.cross(VT[:, 1] - VT[:, 0], VT[:, 2] - VT[:, 0]); FN /= np.linalg.norm(FN, axis=1)[:, None] + 1e-12; mid = VT.mean(1, keepdims=True); d = mid - VT; l = np.linalg.norm(d, axis=2, keepdims=True); VP = VT + d * np.minimum(.4, .04 / np.maximum(l, 1e-6)); VN = N[vi] * .7 + FN[:, None] * .3; VN /= np.linalg.norm(VN, axis=2)[..., None] + 1e-9
row = np.concatenate([np.round(VT.reshape(-1, 3) * 500), np.round(N[vi].reshape(-1, 3) * 12)], 1).astype(np.int32); _, first, back = np.unique(row, axis=0, return_index=True, return_inverse=True); back = back.ravel(); p, n = VP.reshape(-1, 3)[first], VN.reshape(-1, 3)[first]; p = p + n * .008
a = np.where(np.abs(n[:, 2:3]) < .9, [[0, 0, 1.]], [[1., 0, 0]]); x = np.cross(a, n); x /= np.linalg.norm(x, axis=1)[:, None]; y = np.cross(n, x)
def lit(p, n, x, y, many):
    "how bright, and which way from: brighter tipped this way or that"
    E = probes(p, n, many); t = .75; side = [lum(probes(p, n * math.cos(t) + (x * math.cos(b) + y * math.sin(b)) * math.sin(t), max(16, many // 4))) for b in (0, 2.0944, 4.18879)]; e0 = lum(E) + 1e-6; gx = (side[0] - (side[1] + side[2]) / 2) * 2 / 3 / math.sin(t); gy = (side[1] - side[2]) / math.sqrt(3) / math.sin(t); return E, n * e0[:, None] + x * gx[:, None] + y * gy[:, None]
import time; t0 = time.time(); day(False); VA, VW = lit(p, n, x, y, SP); print('corners', len(p), 'mean', VA.mean(0), 'high', np.percentile(lum(VA), [50, 90, 99, 99.9]), '%.0f s' % (time.time() - t0), flush=True)
mi = np.flatnonzero(isMap); MT = T[mi].reshape(-1, 3); MN = N[mi].reshape(-1, 3); row = np.round(np.concatenate([MT * 200, MN * 8], 1)).astype(np.int32); _, mf, mb = np.unique(row, axis=0, return_index=True, return_inverse=True); mb = mb.ravel(); q, m = MT[mf] + MN[mf] * .03, MN[mf]; a = np.where(np.abs(m[:, 2:3]) < .9, [[0, 0, 1.]], [[1., 0, 0]]); x2 = np.cross(a, m); x2 /= np.linalg.norm(x2, axis=1)[:, None]; _, MW = lit(q, m, x2, np.cross(m, x2), 64)
pic = bake(sheets, SIZE, SP); print('picture', '%.0f s' % (time.time() - t0), np.percentile(lum(pic[pic.sum(2) > 0]), [50, 90, 99, 99.9]), flush=True)
gx, gy = np.meshgrid(np.arange(-47, 40) + .5, np.arange(-111, -50) + .5); gz = lab.floor_at(gx, gy); inside = np.isfinite(gz).ravel(); g = np.stack([gx, gy, np.nan_to_num(gz) + 1.25], -1).reshape(-1, 3)[inside]; SIX = np.concatenate([np.eye(3), -np.eye(3)]); PE = np.stack([probes(g, np.broadcast_to(v, g.shape).copy(), 128) for v in SIX])
day(True); DV = lum(probes(p, n, SP // 2)); DP = lum(bake(sheets, SIZE, SP // 2)); PD = np.stack([lum(probes(g, np.broadcast_to(v, g.shape).copy(), 96)) for v in SIX]); print('day', '%.0f s' % (time.time() - t0), np.percentile(DV, [50, 90, 99]), flush=True)
np.savez('/tmp/lab_bake.npz', pic=pic, DP=DP, VA=VA, VW=VW, DV=DV, MW=MW, PE=PE, PD=PD)
def clean(a):
    "the speckle taken out, the way Blender's own denoiser does it for light pictures"
    import pyoidn as D; c = np.ascontiguousarray(a, 'f'); r = np.empty_like(c)
    with D.Device(D.OIDN_DEVICE_TYPE_CPU) as d:
        d.commit()
        f = D.Filter(d, D.OIDN_FILTER_TYPE_RT_LIGHTMAP); f.set_image(D.OIDN_IMAGE_COLOR, c, D.OIDN_FORMAT_FLOAT3, c.shape[1], c.shape[0]); f.set_image(D.OIDN_IMAGE_OUTPUT, r, D.OIDN_FORMAT_FLOAT3, c.shape[1], c.shape[0]); f.commit(); f.execute(); f.release()
        e = d.get_error(); print('cleaned', e)
    return r
# the picture: a dot nobody lit gets its neighbour's light
from scipy.ndimage import distance_transform_edt, gaussian_filter
cover = np.zeros((SIZE, SIZE), bool); from PIL import ImageDraw
im = Image.new('L', (SIZE, SIZE)); dr = ImageDraw.Draw(im); [dr.polygon([tuple(v) for v in t], fill=1) for t in (uv[isMap] * SIZE - .5)]; cover = np.asarray(im).astype(bool)
i, j = distance_transform_edt(~cover, return_distances=False, return_indices=True); pic = clean(pic[i, j]); DP = clean(np.repeat(DP[i, j][..., None], 3, 2))[..., 0]
sheet4 = np.concatenate([pic * EXPO, DP[..., None]], 2); soft = [gaussian_filter(np.where(cover, sheet4[..., c], 0), .5) for c in range(4)]; w = gaussian_filter(cover.astype('f'), .5) + 1e-6; sheet4 = np.stack([q / w for q in soft], 2); i, j = distance_transform_edt(~cover, return_distances=False, return_indices=True); sheet4 = sheet4[i, j]
px = np.concatenate([enc(np.clip(sheet4[..., :3] / AMAX, 0, 1)), enc(np.clip(sheet4[..., 3:], 0, 1))], 2); Image.fromarray((px[::-1] * 255 + .5).astype('u1'), 'RGBA').save(out + '/map.png')
light = np.ones((len(T), 3, 4)); light[vi] = np.concatenate([enc(np.clip(VA * EXPO / AMAX, 0, 1)), enc(np.clip(DV, 0, 1))[:, None]], 1)[back].reshape(-1, 3, 4)
def pack(v):
    "a direction as one 16 bit number: folded flat, 255 steps each way. In the game's axes"
    v = np.stack([v[:, 0], v[:, 2], v[:, 1]], 1); v = v / (np.abs(v).sum(1)[:, None] + 1e-9); a, b = v[:, 0].copy(), v[:, 2].copy(); lo = v[:, 1] < 0; a[lo], b[lo] = (1 - np.abs(v[lo, 2])) * np.where(v[lo, 0] >= 0, 1, -1), (1 - np.abs(v[lo, 0])) * np.where(v[lo, 2] >= 0, 1, -1); return (np.round((a * .5 + .5) * 254) * 255 + np.round((b * .5 + .5) * 254) - 32512).astype(int)
way = np.zeros((len(T), 3, 3)); way[..., 2] = 1; way[vi] = VW[back].reshape(-1, 3, 3); way[mi] = MW[mb].reshape(-1, 3, 3)
# people: for every square meter the six sides, warm lamps and the day
H, Wd = gx.shape; rec = np.zeros((H * Wd, 1 + 24), 'u1'); rec[inside, 0] = np.clip(np.round(gz.ravel()[inside] * 20), 1, 255); rec[inside, 1:] = np.round(np.concatenate([enc(np.clip(PE * EXPO / AMAX, 0, 1)), enc(np.clip(PD, 0, 1))[..., None]], 2).transpose(1, 0, 2).reshape(len(g), 24) * 255); open(out + '/people.bytes', 'wb').write(struct.pack('<iiii', Wd, H, -47, -111) + rec.tobytes())
# ---------- for the game: x, z up, y ahead ----------
pos = T[..., [0, 2, 1]]; nor = N[..., [0, 2, 1]]; blob = b''; V_ = I_ = 0
for i, key in enumerate(keys):
    m = np.flatnonzero(K == i); p = pos[m].reshape(-1, 3); c = (p.max(0) + p.min(0)) / 2; h = np.full(3, max((p.max(0) - p.min(0)).max() / 2, .01)); mp = key[2] == 'map'; r = np.zeros(len(p), dtype=[('p', '<i2', 4), ('n', 'i1', 4), ('c', 'u1', 4), ('l', 'u1', 4)])
    r['p'][:, :3] = np.round((p - c) / h * 32767); r['p'][:, 3] = pack(way[m].reshape(-1, 3)); r['n'][:, :3] = np.round(nor[m].reshape(-1, 3) * 127); r['n'][:, 3] = np.repeat(AX[m], 3) * 60; r['c'][:, :3] = np.round(C[m].reshape(-1, 3) * 255); r['c'][:, 3] = 255
    if mp: r['l'] = np.round(uv[m].reshape(-1, 2).clip(0, 1) * 65535).astype('<u2').view('u1').reshape(-1, 4)
    else: r['l'] = np.round(light[m].reshape(-1, 4).clip(0, 1) * 255)
    raw = r.view(np.dtype((np.void, r.dtype.itemsize))); _, fi, inv = np.unique(raw, return_index=True, return_inverse=True); o = np.argsort(fi); rank = np.empty(len(o), int); rank[o] = np.arange(len(o)); v = r[fi[o]]; ix = rank[inv.ravel()].reshape(-1, 3)[:, ::-1]
    wide = len(v) > 65535; blob += struct.pack('<BBBB6fII', MATS.index(key[0]), key[1], ('map', 'big', 'small').index(key[2]), wide, *c, *h, len(v), ix.size) + v.tobytes() + ix.astype('<u4' if wide else '<u2').tobytes(); blob += b'\0' * (-len(blob) % 4); V_ += len(v); I_ += len(ix)
open(out + '/mesh.bytes', 'wb').write(struct.pack('<4sIII', b'KRS1', len(keys), 0, 0) + blob); print('written', len(blob) // 1024, 'KB', V_, 'corners', I_, 'triangles', len(keys), 'pieces')
open(out + '/spots.txt', 'w').write('\n'.join(['%s ' % k + ' '.join('%.4f' % x for x in q) for k, v in lab.spots.items() for q in v] + ['piece:%d:%s:%s ' % (i, n, z) + ' '.join('%.4f' % x for x in at_) for i, (n, at_, z) in enumerate(pieces)]) + '\n')
