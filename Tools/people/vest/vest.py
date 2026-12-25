# Builds the two vests cut to one person:  python vest.py <name> <folder of the People fbx files> <out folder>
# Every piece is a padded rectangle laid on the body: s = cm around from the front (or back) middle, + is the wearer's
# left; y = cm up from the top edge of the plate; w = cm out from the clothes. Same pieces and same pictures on all 12.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np, paint
from paint import Cell, srgb
from scipy.ndimage import gaussian_filter1d as g1
from scipy.spatial import ConvexHull
name, SRC, OUT = sys.argv[1:4]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=SRC + '/' + name + '.fbx')
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); P0 = bpy.data.objects['Person_LOD0']
B = {b.name: np.array(arm.matrix_world @ b.head_local) for b in arm.data.bones}; BN = list(B)
def points(o):
    n = len(o.data.vertices); v = np.zeros(n * 3); o.data.vertices.foreach_get('co', v); v = v.reshape(-1, 3); m = np.array(o.matrix_world); v = v @ m[:3, :3].T + m[:3, 3]
    W = np.zeros((n, len(BN))); gi = {g.index: BN.index(g.name) for g in o.vertex_groups if g.name in BN}
    for q in o.data.vertices:
        for g in q.groups:
            if g.group in gi: W[q.index, gi[g.group]] = g.weight
    return v, W / np.maximum(W.sum(1, keepdims=True), 1e-9)
V, W = points(P0); tall = V[:, 2].max() - V[:, 2].min(); K = tall / 1.72 / 100          # one game centimeter
mats = [m.name for m in P0.data.materials]; hairmat = next((i for i, m in enumerate(mats) if m.startswith('Hair')), -1)
E = np.array([[a, b] for p in P0.data.polygons if mats[p.material_index].split('_')[0] in ('Skin', 'Top', 'Under', 'Pants') for a, b in zip(p.vertices, list(p.vertices)[1:] + [p.vertices[0]])])
armw = W[:, [i for i, b in enumerate(BN) if b.split('.')[0] in ('UpperArm', 'LowerArm', 'Fist')]].sum(1); headw = W[:, BN.index('Head')] + W[:, BN.index('Neck')]; E = E[(armw[E] < .35).all(1) & (headw[E] < .5).all(1)]
S = np.concatenate([V[E[:, 0]] * (1 - t) + V[E[:, 1]] * t for t in (0, .33, .66)]); SW = np.concatenate([W[E[:, 0]]] * 3)
ZT = B['UpperArm.L'][2] + 3.5 * K                                                          # top edge of the plates
ZS = np.arange(ZT - 46 * K, ZT + 8 * K, 1.0 * K); TH = np.linspace(-np.pi, np.pi, 241); mid = S[np.abs(S[:, 2] - ZT + 18 * K) < 8 * K]; CY = (mid[:, 1].min() + mid[:, 1].max()) / 2
D = np.stack([np.sin(TH), -np.cos(TH)], 1)                                                # 0 is the front (-y), + the wearer's left (+x)
R = np.zeros((len(ZS), len(TH)))
for i, z in enumerate(ZS):
    q = S[np.abs(S[:, 2] - z) < 1.2 * K][:, :2] - [0, CY]; q = np.concatenate([q, q * [-1, 1]]); h = ConvexHull(q).equations
    d = D @ h[:, :2].T; R[i] = np.where(d > 1e-6, -h[:, 2] / np.maximum(d, 1e-6), 9).min(1)
def plank(r, z):      # a stiff plate spans hollows: the outer hull of the profile from top to bottom
    h = ConvexHull(np.concatenate([np.stack([z, r], 1), [[z[0], -1], [z[-1], -1]]])).vertices; h = np.array(sorted(k for k in h if k < len(z))); return np.interp(z, z[h], r[h])
use = (ZS > ZT - 35 * K) & (ZS < ZT + .5 * K); lo, hi = np.where(use)[0][[0, -1]]
stiff = np.array([plank(R[use, j], ZS[use]) for j in range(len(TH))]).T; side = np.clip((np.abs(np.sin(TH)) - .75) / .2, 0, 1)
lean = np.clip((ZT - 16 * K - ZS[use]) / (16 * K), 0, 1)[:, None] * .5; stiff = stiff * (1 - lean) + R[use] * lean; R[use] = stiff * (1 - side) + R[use] * side
R[:lo] = np.maximum(R[lo] * .98, R[:lo]); R[hi + 1:] = R[hi]; R = g1(g1(R, 2.2, 0, mode='nearest'), 5, 1, mode='wrap')
# under the arms the sleeve pulls the shape wide while the arms are out; the vest follows the ribs just below instead
wing = np.clip((np.abs(np.sin(TH)) - .6) / .3, 0, 1); ribs = R[int(np.argmin(np.abs(ZS - (ZT - 25 * K))))] + .5 * K; up = np.clip((ZS - (ZT - 25 * K)) / (3 * K), 0, 1)[:, None] * wing; R = R * (1 - up) + np.minimum(R, ribs) * up
ring = np.stack([R * D[:, 0], CY + R * D[:, 1]], -1); seg = np.linalg.norm(np.diff(ring, axis=1), axis=2); arc = np.concatenate([np.zeros((len(ZS), 1)), np.cumsum(seg, 1)], 1) / K; mi = len(TH) // 2; arcF = arc - arc[:, mi:mi + 1]; whole = arc[:, -1]
Q = float(np.clip(whole[(ZS > ZT - 25 * K) & (ZS < ZT - 15 * K)].mean() / 101, .84, 1.06)); print(name, 'around', round(whole[len(ZS) // 2], 1), 'size', round(Q, 2))   # smaller people get a smaller cut
def bil(A, zi, t):
    zi = np.clip(zi, 0, len(ZS) - 1.001); t = np.mod(t + np.pi, 2 * np.pi) / (2 * np.pi) * (len(TH) - 1); a, b = zi.astype(int), np.minimum(t.astype(int), len(TH) - 2); f, g = zi - a, t - b
    return (A[a, b] * (1 - g) + A[a, b + 1] * g) * (1 - f) + (A[a + 1, b] * (1 - g) + A[a + 1, b + 1] * g) * f
def shell(t, y, w):
    z = ZT + y * K * Q; zi = (z - ZS[0]) / K
    def at(t, zi, z): r = bil(R, zi, t); return np.stack([r * np.sin(t), CY - r * np.cos(t), z], -1)
    p = at(t, zi, z); a = at(t + .03, zi, z) - at(t - .03, zi, z); b = at(t, zi + 1, z + K) - at(t, zi - 1, z - K); n = np.cross(a, b); n /= np.linalg.norm(n, axis=-1, keepdims=True); return p + n * (w * K)[..., None]
def th(s, y, back):
    zi = np.clip((ZT + y * K * Q - ZS[0]) / K, 0, len(ZS) - 1).round().astype(int); o = np.empty(s.shape)
    for k in np.ndindex(s.shape): a = arcF[zi[k]]; o[k] = np.interp((a[-1] - abs(s[k])) * (1 if s[k] >= 0 else -1), a, TH) if back else np.interp(s[k], a, TH)
    return o
GAP = .5
def front(s, y, w): return shell(th(s * Q, y, False), y, w + GAP)
def back(s, y, w): return shell(th(-s * Q, y, True), y, w + GAP)      # s + still the wearer's left; seen from behind that is on the left
def flank(sgn, f0, b0):      # x runs 0-1 from the front plate's edge to the back plate's
    def m(s, y, w):
        a, b = th(np.full(s.shape, f0 * Q), y, False), th(np.full(s.shape, b0 * Q), y, True); b = np.where(b < 0, -b, b); return shell(sgn * (a + (b - a) * s), y, w + GAP)
    return m
# over the shoulder: the outline of the body cut at three places, from plate to plate
def shoulder(sgn, x0, wide, dip=2.5):
    rows = []
    for e in (-1, 0, 1):
        x = (x0 + e * wide / 2) * Q * K; q = S[(np.abs(np.abs(S[:, 0]) - x) < 2 * K) & (S[:, 2] > ZT - 3 * K)][:, 1:]
        f, b = front(np.array([x / K / Q]), np.array([-dip]), np.array([.7]))[0, 1:], back(np.array([x / K / Q]), np.array([-dip]), np.array([.7]))[0, 1:]
        h = np.concatenate([q, [f, b]]); h = h[ConvexHull(h).vertices]; c = np.array([(f[0] + b[0]) / 2, min(f[1], b[1]) - 6 * K]); a = np.arctan2(h[:, 0] - c[0], h[:, 1] - c[1]); o = np.argsort(a); h, a = h[o], a[o]
        af, ab = np.arctan2(f[0] - c[0], f[1] - c[1]), np.arctan2(b[0] - c[0], b[1] - c[1]); k = (a > af) & (a < ab); h = np.concatenate([[f], h[k], [b]])
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(h, axis=0), axis=1))]); t = np.linspace(0, L[-1], 60); h = np.stack([g1(np.interp(t, L, h[:, i]), 3, mode='nearest') for i in (0, 1)], 1); h[0], h[-1] = f, b; rows.append(np.column_stack([np.full(60, sgn * x), h]))
    A = np.array(rows); A[:, :, 1:] = g1(A[:, :, 1:], 1.2, 1, mode='nearest')
    def m(s, y, w):      # s: cm across (+ outward), y: 0-1 from front to back
        e = np.clip(s / (wide / 2), -1, 1); t = np.clip(y, 0, 1) * 59
        def at(e, t):
            i = np.minimum(t.astype(int), 58); f = (t - i)[..., None]; r = lambda j: A[j][i] * (1 - f) + A[j][i + 1] * f; u = e[..., None]; return np.where(u < 0, r(0) * -u + r(1) * (1 + u), r(2) * u + r(1) * (1 - u))
        p = at(e, t); a = at(np.minimum(e + .2, 1), t) - at(np.maximum(e - .2, -1), t); b = at(e, np.minimum(t + 1, 59)) - at(e, np.maximum(t - 1, 0)); n = np.cross(a, b) * sgn; n /= np.linalg.norm(n, axis=-1, keepdims=True); n *= np.sign(n[..., 2:].sum() or 1); return p + n * ((w + .65) * K)[..., None]
    m.long = np.linalg.norm(np.diff(A[1], axis=0), axis=1).sum() / K; return m

# ---------- pieces ----------
PARTS = []      # name, sheet cell, material, map, x, y, w, h, base, thick, options
def pad(cell, mat, m, x, y, w, h, base, thick, bev=.5, r=1.0, step=2.6, lod=2, cut=0, taper=0, unit=(1, 1), curve=0, flip=False, hit=0):
    PARTS.append(dict(cell=cell, mat=mat, m=m, x=x, y=y, w=w, h=h, base=base, thick=thick, bev=bev, r=r, step=step, lod=lod, cut=cut, taper=taper, unit=unit, curve=curve, flip=flip, hit=hit))
def grid(p, lod):
    w, h = p['w'], p['h']; b = min(p['bev'], w * .3, h * .3); st = p['step'] * (1, 1.9, 4)[lod]; rim = {0: [0, .3, 1], 1: [0, 1], 2: [0, 1]}[lod]
    def ax(L): e = [-L / 2 + b * k for k in rim]; n = max(1, int(round((L - 2 * b) / st))); return np.array(e[:-1] + list(np.linspace(-L / 2 + b, L / 2 - b, n + 1)) + [-k for k in e[:-1]][::-1])
    X, Y = np.meshgrid(ax(w), ax(h)); d = np.minimum(np.minimum(w / 2 - np.abs(X), h / 2 - np.abs(Y)) / b, 1)
    hw = np.ones_like(Y) * w / 2; r = min(p['r'], w / 2, h / 2); e = np.maximum(np.abs(Y) - (h / 2 - r), 0); hw -= r - np.sqrt(np.maximum(r * r - e * e, 0))
    if p['cut']: hw -= np.clip((Y - (h / 2 - 9)) / 9, 0, 1) ** 1.15 * p['cut']           # shooter's cut at the top
    if p['taper']: hw *= 1 - p['taper'] * (h / 2 - Y) / h
    sx = X / (w / 2) * hw; z = np.sqrt(np.clip(1 - (1 - d) ** 2, 0, 1)); out = p['base'] + z * p['thick'] + p['curve'] * np.clip(1 - (X / (w / 2)) ** 2, 0, 1)
    out = np.where(d <= 0, p['base'] - .25, out); ux, uy = p['unit']
    pos = p['m'](p['x'] + sx * ux, p['y'] + Y * uy, out); u, v = X / w + .5, Y / h + .5
    if p['flip']: u = 1 - u
    ny, nx = X.shape; F = [(j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i) for j in range(ny - 1) for i in range(nx - 1)]
    return pos.reshape(-1, 3), np.stack([u.ravel(), v.ravel()], 1), F
CELLS = {}; TUBES = []; SHARP = 1.28
def cell(n, w, h, pp=21):
    if n in CELLS: return None
    pp = pp * SHARP
    CELLS[n] = Cell(w, h, pp); return CELLS[n]
def tube(pts, rad, mat='VestHard', n=6, lod=1): TUBES.append((np.array(pts), rad, mat, n, lod))

def straps(kind):
    for g in (-1, 1):
        m = shoulder(g, 8.8, 6.4); L = m.long / Q; u = (1, 1 / m.long)
        if kind == 2:
            c = cell('strap', 5, 34, 12)
            if c: c.cloth(.5, 3); c.z += .15 * np.sin(c.y * 2 * np.pi / .2); c.edge(.4); c.hem(.8); [c.stitch(-2, y, 2, y) for y in (-12, -11.4, 12, 11.4)]
            pad('strap', 'VestCloth', m, 0, .5, 4.8, m.long, .1, .45, .25, .2, 2.4, 2, unit=u)
            c = cell('shoulder', 6.6, 17, 18)
            if c: c.cloth(.47, 8); c.edge(.45); c.hem(.9); [c.web(y, -2.9, 2.9, 2.2, 2.9) for y in (-5, -1.7, 1.7, 5)]
            pad('shoulder', 'VestCloth', m, 0, .56, 6.4, min(17, m.long * .56), .4, 1.1, .7, 1.2, 1.8, 2, unit=u, curve=.25)
            c = cell('buckle', 5, 5.4, 26)
            if c:
                c.plastic(.13); [c.__setattr__('z', c.z + k * c.box(*q)) for k, q in ((2, (0, 1.2, 4.4, 2.2, .3)), (1.6, (0, -1.1, 3.4, 2, .4)), (-2.2, (-1.9, -.1, .5, 2, .2)), (-2.2, (1.9, -.1, .5, 2, .2)), (-1.2, (0, 1.9, 3.4, .35, .1)))]
            pad('buckle', 'VestHard', m, 0, .185, 4.9, 5.2, .5, .75, .3, .5, 1.8, 1, unit=u)
        else:
            c = cell('strap', 5.6, 34, 12)
            if c: c.cloth(.5, 3); c.edge(.45); c.hem(.9); c.velcro(0, 12.5, 4.2, 7, .42)
            pad('strap', 'VestCloth', m, 0, .5, 5.4, m.long, .1, .7, .5, .3, 2.2, 2, unit=u)
def bag(n, m, rows, over, h=33, thick=2.7, w=28):
    c = cell(n, w, h); 
    if c:
        c.cloth(.5, len(n)); c.edge(.55); c.hem(1.0)
        for y, half in rows: c.web(y, -half, half)
        for o in over: c.under(*o)
    pad(n, 'VestCloth', m, 0, -h / 2, w, h, 0, thick, 1.5, 2.6, 2.4, 2, cut=3.8)
def tactical():
    T = 2.7; straps(2)
    bag('front', front, [(3.2, 11.5), (-.4, 12.6)], [(0, 10.6, 19, 8.2, .4, .5), (0, -8.5, 26, 14, .75, .9)])
    # the loop panel with the flag, a name tape and the pen slots
    c = cell('admin', 19, 8, 24); c.cloth(.46, 21); c.velcro(0, 0, 18.4, 7.4, .36); c.under(4.4, -.3, 8, 4.4, .5, .2); c.under(-4.9, 1.3, 7, 2.2, .5, .2)
    pad('admin', 'VestCloth', front, 0, -6.2, 18, 7.8, T - .1, .35, .2, .7, 2.6, 1)
    c = cell('flag', 7.6, 4.1, 44); c.c[:] = .2; c.pic(paint.flag(), 0, 0, 7.6, 4.1); c.edge(.16); pad('flag', 'VestColor', front, 4.4, -6.5, 7.6, 4.1, T + .2, .22, .1, .3, 2.5, 1)
    c = cell('tape', 6.6, 1.9, 44); c.pic(paint.text('O POS', 660, 190), 0, 0, 6.6, 1.9); pad('tape', 'VestColor', front, -4.6, -4.9, 6.6, 1.9, T + .2, .2, .1, .2, 3.3, 1)
    # three rifle magazines in open pouches, held by bungee and a pull tab
    c = cell('mag', 6.6, 8, 24); c.plastic(.115); [c.__setattr__('z', c.z + 1.4 * c.box(x, -1, .9, 7, .3, .12)) for x in (-1.9, 0, 1.9)]; c.z -= 1.5 * c.box(0, 2.7, 5.6, .35, .1); c.tone(c.box(0, 3.5, 5.6, .5, .1), .2); c.under(0, -4, 8, 3, .8, .5)
    c = cell('pouch', 8, 12.6, 22); c.cloth(.5, 31); c.edge(.5); c.hem(.95); c.web(-.6, -3.7, 3.7, 2.4, 3.6); c.web(-4, -3.7, 3.7, 2.4, 3.6); c.z += 1.2 * c.box(0, 4.9, 7.4, 1.1, .2, .12); c.under(0, 4, 2.6, 3.8, .55, .25)
    c = cell('tab', 2.2, 6.4, 30); c.cloth(.62, 41); c.z += .3 * np.sin(c.y * 2 * np.pi / .22); c.edge(.25); [c.stitch(-.8, y, .8, y) for y in (-2.6, -2.1, 2.5)]
    for i in (-1, 0, 1):
        x = i * 8.4; pad('mag', 'VestHard', front, x, -18.0, 6.3, 8, T + .5, 2.0, .45, .8, 2.4, 2)
        pad('pouch', 'VestCloth', front, x, -25.4, 8, 12.4, T - .1, 3.3, 1.0, .9, 2.6, 2, taper=.05); pad('tab', 'VestCloth', front, x, -18.9, 2, 6.2, T + 2.5, .35, .2, .4, 1.6, 1, curve=.15)
        tube([front(np.array([x + e * 3.6]), np.array([-19.3 + 2.3 * (1 - e * e) ** .5]), np.array([T + 2.0 + 1.0 * (1 - e * e) ** .5]))[0] for e in np.linspace(-1, 1, 9)], .16, 'VestHard', 5, 0)
    # the wrap round the ribs: three bands with gaps, a tourniquet and a small pouch
    c = cell('band', 22, 4.4, 20); c.cloth(.47, 51); c.edge(.4); c.web(0, -10.4, 10.4, 2.7)
    c = cell('tq', 3.4, 13, 24); c.cloth(.24, 61); c.z += .3 * np.sin(c.y * 2 * np.pi / .2); c.tone(c.box(0, -5.7, 3.4, 1.6, .1), srgb('#a5301f')); c.z += 2 * c.box(0, 1, 1.1, 8, .5, .3); c.tone(c.box(0, 1, 1.1, 8, .5), .1); [c.tone(c.box(0, y, 3.2, .9, .1), .55) for y in (4, -2.4)]
    for g in (-1, 1):
        m = flank(g, 11.5, 11.5); L = whole[(ZS > ZT - 28 * K) & (ZS < ZT - 18 * K)].mean() / 2 / Q - 23
        for y in (-17.4, -22.6, -27.8): pad('band', 'VestCloth', m, .5, y, L, 4.4, .1, .75, .3, .4, 1.9, 2, unit=(1 / L, 1))
        pad('flap', 'VestCloth', m, .02, -22.6, 5, 14.4, .5, .7, .35, .7, 2.4, 1, unit=(1 / L, 1))
    c = cell('flap', 5, 14.4, 20); c.cloth(.5, 71); c.edge(.4); c.hem(.8)
    m = flank(1, 11.5, 11.5); pad('tq', 'VestColor', m, .30, -22.4, 3.2, 12.6, .8, 1.1, .5, .6, 1.8, 1, unit=(1 / L, 1))
    # the back: loop panel with Mochi's paw, webbing, a slim zip pack, the grab handle
    bag('back', back, [(-13.4, 12.4)], [(0, 11.2, 20, 6, .4, .4), (0, -2.6, 20, 19, .8, 1.1), (11, 0, 5, 14, .6, .6)])
    c = cell('loop', 19, 6.2, 22); c.cloth(.46, 81); c.velcro(0, 0, 18.4, 5.6, .36); c.under(0, 0, 5.4, 5.4, .5, .2); pad('loop', 'VestCloth', back, 0, -5.2, 17.5, 6, T - .1, .35, .2, .7, 2.6, 1)
    c = cell('paw', 5.2, 5.2, 48); c.c[:] = .11; c.pic(paint.paw(), 0, 0, 5.2, 5.2); pad('paw', 'VestColor', back, 0, -5.2, 5.2, 5.2, T + .2, .25, .1, 2.6, .4, 1)
    c = cell('pack', 19.5, 19, 21); c.cloth(.5, 91); c.edge(.5); [c.web(y, -8.4, 8.4) for y in (3.0, -.6, -4.2, -7.4)]; c.zipper(-8.9, 6.4, 8.9, 6.4); c.zipper(-8.9, -8.6, -8.9, 6.4); c.zipper(8.9, -8.6, 8.9, 6.4); c.tone(c.box(6.8, 5.7, .5, 1.8, .2), .7); c.z += c.box(6.8, 5.7, .5, 1.8, .2)
    pad('pack', 'VestCloth', back, 0, -19.3, 19.5, 19, T - .2, 3.9, 1.6, 2.2, 2.3, 2, curve=.7)
    tube([back(np.array([e * 4.6]), np.array([-.6 + 2.6 * (1 - e ** 4)]), np.array([T * .55 + 1.1 * (1 - e * e)]))[0] for e in np.linspace(-1, 1, 11)], .55, 'VestCloth', 7, 1)
    # radio on the back left, antenna up behind the shoulder, curly cord to the talk button on the front strap
    c = cell('radiopouch', 6.4, 10, 22); c.cloth(.48, 101); c.edge(.45); c.hem(.85); c.web(0, -2.9, 2.9, 2.4, 2.9); c = cell('radio', 5.6, 7, 28); c.plastic(.1); c.z += 1.5 * c.box(0, 1.9, 4.6, 1.8, .2); c.tone(c.box(0, 1.9, 3.6, 1.2, .15), (.16, .2, .17)); [c.__setattr__('z', c.z - 1 * c.box(0, -.4 - i * .5, 3.8, .2, .1)) for i in range(5)]
    pad('radio', 'VestHard', back, 12.2, -12.2, 5, 8, .9, 2.4, .5, .6, 2.2, 2); pad('radiopouch', 'VestCloth', back, 12.2, -19.4, 6, 10, .5, 3.2, .9, .9, 2.4, 2)
    a = back(np.array([13.4]), np.array([-8.6]), np.array([2.4]))[0]; tip = a + np.array([1.2, 2.6, 21.5]) * K; tube([a, a + (tip - a) * .12, a + (tip - a) * .13, tip], [.62, .55, .34, .26], 'VestHard', 7, 1); k = back(np.array([11.2]), np.array([-8.4]), np.array([2.3]))[0]; tube([k, k + np.array([0, 0, 1.5]) * K], .6, 'VestHard', 8, 1)
    ms = shoulder(1, 8.8, 6.4); path = [k + np.array([0, 0, .6]) * K] + [ms(np.array([2.6]), np.array([y]), np.array([1.7]))[0] for y in np.linspace(.94, .16, 14)]; path = np.array(path); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]); t = np.linspace(0, L[-1], 64); path = np.stack([g1(np.interp(t, L, path[:, i]), 2, mode='nearest') for i in range(3)], 1); tube(path[::2], .2, 'VestHard', 5, 0)
    c = cell('ptt', 3.2, 4.4, 34); c.plastic(.1); c.z += 2 * c.box(0, .2, 1.9, 1.9, .9, .3); c.tone(c.box(0, .2, 1.7, 1.7, .8), .22); pad('ptt', 'VestHard', ms, 1.2, .2, 2.9, 4.2, 1.2, 1.3, .4, .7, 1.8, 0, unit=(1, 1 / ms.long))
    # first aid on the back right
    c = cell('aid', 8.4, 11.6, 21); c.cloth(.5, 111); c.edge(.45); c.zipper(-3.8, 3.2, 3.8, 3.2); c.velcro(0, -1.6, 5, 5, .36); pad('aid', 'VestCloth', back, -13.4, -22.2, 8, 11.4, .5, 3.4, 1.2, 1.4, 2.4, 2, curve=.4)
    c = cell('cross', 3.4, 3.4, 40); c.pic(paint.cross(), 0, 0, 3.4, 3.4); pad('cross', 'VestColor', back, -13.4, -23.8, 3.4, 3.4, 4.7, .25, .1, .2, 3, 1)
    holes([(-6, -11.4, front, T), (9.5, -12.6, front, T), (2.2, -24.6, front, 5.8), (-9, -26.5, front, 5.8), (5, -2.4, back, T), (-3.5, -17, back, 7), (6, -23, back, 7)])
def holes(at):
    c = cell('hole', 3.4, 3.4, 40); r = np.hypot(c.x, c.y); a = np.arctan2(c.y, c.x); j = 1 + .3 * np.sin(a * 5 + 1) + .2 * np.sin(a * 9); c.cloth(.5, 121); f = np.clip((1.35 * j - r) / .4, 0, 1); c.tone(f * .7, .8); c.c *= (1 - .3 * f * (np.sin(a * 34) > 0))[..., None]; c.z += f * 1.6; m = np.clip((.62 * j - r) / .1, 0, 1); c.tone(m, .035); c.z -= m * 4
    for i, (x, y, m, w) in enumerate(at): pad('hole', 'VestCloth', m, x, y, 2.6, 2.6, w + .05, .16, .3, 1.3, 1.2, 0, hit=i + 1)
def street():
    straps(1); T = 1.7
    for n, m in (('front', front), ('back', back)):
        c = cell(n, 33, 34); c.cloth(.5, len(n), .4); c.edge(.7); c.hem(1.2)
        if n == 'front': c.velcro(-9.8, -9.5, 11, 9, .43); c.velcro(9.8, -9.5, 11, 9, .43); c.under(0, 7.8, 8.6, 2, .4, .15); c.stitch(-15, 1.5, 15, 1.5); c.zipper(-6, 1.0, 6, 1.0)
        else: c.stitch(-15, 6, 15, 6); c.stitch(-15, 5.3, 15, 5.3); c.z += 1.3 * c.box(0, 9.5, 9, 2.4, .1, .1); c.stitch(-4.2, 10.4, 4.2, 10.4); c.stitch(-4.2, 8.6, 4.2, 8.6)
        pad(n, 'VestCloth', m, 0, -17.2, 32, 33, 0, T, 1.3, 3.2, 2.3, 2, cut=5.4)
    c = cell('tape', 9, 2, 40); c.pic(paint.text('LEVEL II', 900, 200, '#6d6048', '#d9cfb4'), 0, 0, 9, 2); pad('tape', 'VestColor', front, 0, -9.4, 8.4, 1.9, T - .1, .25, .1, .2, 2.8, 1)
    c = cell('elastic', 20, 5.2, 18); c.cloth(.36, 51); c.z += .5 * np.sin(c.x * 2 * np.pi / .35); c.c *= (1 - .12 * (np.sin(c.x * 2 * np.pi / .35) < 0))[..., None]; c.edge(.4)
    c = cell('tongue', 9, 5, 22); c.cloth(.53, 71); c.edge(.4); c.hem(.8); c.stitch(-3.6, 1.7, 3.6, -1.7); c.stitch(-3.6, -1.7, 3.6, 1.7)
    for g in (-1, 1):
        m = flank(g, 14, 14); L = whole[(ZS > ZT - 28 * K) & (ZS < ZT - 18 * K)].mean() / 2 / Q - 28
        for y in (-20.2, -27): pad('elastic', 'VestCloth', m, .5, y, L * 1.15, 5, .1, .6, .25, .4, 1.9, 2, unit=(1 / L, 1)); pad('tongue', 'VestCloth', front, g * 9.8, y, 8.6, 4.8, T - .1, .5, .25, 1.0, 2.4, 1, flip=g < 0)
    holes([(-4, -12, front, T), (6, -15, front, T), (1, -24, front, T), (-7, -5, front, T), (5, -8, back, T), (-3.5, -17, back, T), (6, -23, back, T)])

# ---------- weights: stiff pieces follow the chest, bending softly to the belly; straps follow the shoulders a little ----------
torso = [BN.index(b) for b in ('Hips', 'Abdomen', 'Torso')]; core = np.abs(S[:, 0]) < 14 * K; zz = np.arange(ZT - 50 * K, ZT + 3 * K, K); prof = np.zeros((len(zz), 3))
for i, z in enumerate(zz): q = SW[core & (np.abs(S[:, 2] - z) < 2 * K)][:, torso]; prof[i] = q.mean(0) if len(q) else prof[i - 1]
prof[:, 0] *= .3; prof[zz > ZT - 15 * K] = [0, 0, 1]; prof = g1(prof, 6, 0, mode='nearest'); prof[:, 2] += .55 * (prof[:, 0] + prof[:, 1]); prof[:, :2] *= .45; prof /= prof.sum(1, keepdims=True)
from scipy.spatial import cKDTree
tree = cKDTree(S); SH = [BN.index(b) for b in ('Shoulder.L', 'Shoulder.R', 'Neck')]
def weights(p):
    w = np.zeros((len(p), len(BN)))
    for k, b in enumerate(torso): w[:, b] = np.interp(p[:, 2], zz, prof[:, k])
    up = np.clip((p[:, 2] - ZT - 1 * K) / (6 * K), 0, 1); near = SW[tree.query(p, k=24)[1]].mean(1)
    for b in SH: w[:, b] = near[:, b] * up * .6
    w[:, torso[2]] += 0; w[:, torso] *= (1 - w[:, SH].sum(1, keepdims=True)); return w
def mesh(nm, items, lod):      # items: points, uv, faces, material
    P = np.concatenate([i[0] for i in items]); o = np.cumsum([0] + [len(i[0]) for i in items]); F = [tuple(int(v) + o[k] for v in f) for k, i in enumerate(items) for f in i[2]]; U = np.concatenate([i[1] for i in items]); ms = sorted({i[3] for i in items}); MI = [ms.index(i[3]) for i in items for _ in i[2]]
    me = bpy.data.meshes.new(nm); me.from_pydata(P.tolist(), [], F); ul = me.uv_layers.new(name='UVMap'); li = np.zeros(len(me.loops), int); me.loops.foreach_get('vertex_index', li); ul.data.foreach_set('uv', U[li].astype(np.float32).ravel())
    me.polygons.foreach_set('material_index', MI); me.polygons.foreach_set('use_smooth', [True] * len(F)); [me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m)) for m in ms]
    ob = bpy.data.objects.new(nm, me); bpy.context.scene.collection.objects.link(ob); W = weights(P); hang(ob, W); me.calc_loop_triangles(); print(' ', nm, len(P), 'verts', len(me.loop_triangles), 'tris'); return ob
def hang(ob, W):
    for k, n in enumerate(BN):
        ix = np.where(W[:, k] > .004)[0]
        if len(ix) == 0: continue
        g = ob.vertex_groups.new(name=n); [g.add([int(i)], float(W[i, k]), 'REPLACE') for i in ix]
    m = ob.modifiers.new('arm', 'ARMATURE'); m.object = arm; ob.parent = arm; ob.matrix_parent_inverse = arm.matrix_world.inverted()
def pipe(pts, rad, n):
    pts = np.asarray(pts); rad = np.broadcast_to(np.asarray(rad, float), len(pts)) * K; d = np.gradient(pts, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); a = np.cross(d, [.31, .2, .93]); a /= np.linalg.norm(a, axis=1, keepdims=True); b = np.cross(d, a); t = np.linspace(0, 2 * np.pi, n, endpoint=False)
    P = (pts[:, None] + rad[:, None, None] * (a[:, None] * np.cos(t)[None, :, None] + b[:, None] * np.sin(t)[None, :, None])).reshape(-1, 3); F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(pts) - 1) for j in range(n)] + [tuple(range(n))[::-1], tuple((len(pts) - 1) * n + j for j in range(n))]
    return P, F
made = []
for kind, make in ((1, street), (2, tactical)):
    PARTS.clear(); TUBES.clear(); CELLS.clear(); make()
    at = paint.sheet(CELLS, 2048, OUT + '/tex/vest%d' % kind, save=name == 'Casual_Male')      # the same pictures fit everyone
    for lod in (0, 1, 2):
        items = []
        for p in PARTS:
            if p['hit'] or p['lod'] < lod: continue
            P, U, F = grid(p, lod); items.append((P, U, F, p, None))
        out = []
        for P, U, F, p, _ in items: x, y, w, h = at[p['cell']]; out.append((P, U * [w, h] + [x, y], F, p['mat']))
        for pts, rad, mat, n, l in TUBES:
            if l < lod: continue
            P, F = pipe(pts, rad, max(4, n - lod * 2)); x, y, w, h = at['radio' if mat == 'VestHard' else 'strap']; out.append((P, np.tile([x + w * .5, y + h * .12], (len(P), 1)) + (P[:, :1] / K % 1) * .004, F, mat))
        # every face has to look away from the piece it belongs to
        fixed = []
        for P, U, F, m in out:
            c = P.mean(0); f = np.array([[*q[:3]] for q in F]); n = np.cross(P[f[:, 1]] - P[f[:, 0]], P[f[:, 2]] - P[f[:, 0]]); outward = (n * (P[f[:, 0]] - np.array([0, CY, 0]) * 1) * [1, 1, 0]).sum() if len(F) > 40 and m != 'VestHard' else (n * (P[f[:, 0]] - c)).sum()
            fixed.append((P, U, F if outward > 0 else [q[::-1] for q in F], m))
        made.append((kind, mesh('Vest%d_LOD%d' % (kind, lod), fixed, lod)))
    for h in range(1, 8):
        ps = [p for p in PARTS if p['hit'] == h]; its = []
        for p in ps: P, U, F = grid(p, 0); x, y, w, hh = at[p['cell']]; n = np.cross(P[F[0][1]] - P[F[0][0]], P[F[0][3]] - P[F[0][0]]); mid = F[len(F) // 2]; n = np.cross(P[mid[1]] - P[mid[0]], P[mid[3]] - P[mid[0]]); its.append((P, U * [w, hh] + [x, y], F if (n * (P.mean(0) - [0, CY, P.mean(0)[2]])).sum() > 0 else [q[::-1] for q in F], p['mat']))
        if its: made.append((kind, mesh('Vest%d_Hit%d' % (kind, h), its, 0)))
# ---------- hair that would hang through the vest is tucked inside it ----------
if hairmat >= 0:
    for lod in (0, 1, 2):
        src = bpy.data.objects['Person_LOD%d' % lod]; hm = next(i for i, m in enumerate(src.data.materials) if m.name.startswith('Hair')); v, w = points(src); F = [list(p.vertices) for p in src.data.polygons if p.material_index == hm]
        ix = np.unique(np.concatenate([np.array(f) for f in F])); q = v[ix].copy()
        if q[:, 2].min() > ZT + 1.5 * K: break
        y = (q[:, 2] - ZT) / K; t = np.arctan2(q[:, 0], CY - q[:, 1]); r = np.hypot(q[:, 0], q[:, 1] - CY); zi = np.clip((q[:, 2] - ZS[0]) / K, 0, len(ZS) - 1); skin = bil(R, zi, t); k = np.clip((7 - y) / 6, 0, 1); k = k * k * (3 - 2 * k)
        x = np.sign(q[:, 0]) * np.minimum(np.abs(q[:, 0]), 8 * K * Q + .15 * np.maximum(np.abs(q[:, 0]) - 8 * K * Q, 0)); q[:, 0] = q[:, 0] * (1 - k) + x * k
        t = np.arctan2(q[:, 0], CY - q[:, 1]); r = np.hypot(q[:, 0], q[:, 1] - CY); lim = bil(R, zi, t) + 1.6 * K; r2 = r * (1 - k) + lim * k; q[:, 0] = r2 * np.sin(t); q[:, 1] = CY - r2 * np.cos(t)
        re = {int(a): i for i, a in enumerate(ix)}; low = y < -9; F2 = [(f, p) for f, p in zip(F, [p for p in src.data.polygons if p.material_index == hm]) if not all(low[re[a]] for a in f)]
        me = bpy.data.meshes.new('Hair_LOD%d' % lod); me.from_pydata(q.tolist(), [], [[re[a] for a in f] for f, _ in F2]); ul = me.uv_layers.new(name='UVMap'); su = src.data.uv_layers[0].data; k = 0
        for _, p in F2:
            for l in p.loop_indices: ul.data[k].uv = su[l].uv; k += 1
        me.polygons.foreach_set('use_smooth', [True] * len(F2)); me.materials.append(src.data.materials[hm]); ob = bpy.data.objects.new('Hair_LOD%d' % lod, me); bpy.context.scene.collection.objects.link(ob); hang(ob, w[ix]); made.append((0, ob)); print('  tucked hair', lod, len(F2))
bpy.ops.wm.save_as_mainfile(filepath=OUT + '/' + name + '.blend')
for kind in (1, 2):
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True)
    for k, o in made:
        if k in (0, kind): o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=OUT + '/Vest%d_%s.fbx' % (kind, name), use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False, path_mode='STRIP', mesh_smooth_type='FACE', use_armature_deform_only=True)
