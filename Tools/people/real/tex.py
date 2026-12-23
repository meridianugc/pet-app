# Turns MakeHuman's photographed cloth, hair and skin into pictures the game can tint.
import sys, os, glob; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, mh2
from PIL import Image, ImageDraw, ImageFilter
from looks import LOOKS, BROWS, zones
from isl import islands
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
D = mh2.D
def load(p, mode='RGB'):
    im = Image.open(D + p).convert(mode)
    if im.size[0] != 2048: im = im.resize((2048, 2048), Image.LANCZOS)
    return np.asarray(im).astype(np.float32) / 255
def blur(a, r):
    return np.asarray(Image.fromarray(np.uint8(np.clip(a, 0, 1) * 255)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32) / 255
def save(a, name, size):
    Image.fromarray(np.uint8(np.clip(a, 0, 1) * 255 + .5)).resize((size, size), Image.LANCZOS).save(OUT + '/' + name + '.png')
lum = lambda a: a[..., 0] * .3 + a[..., 1] * .55 + a[..., 2] * .15
def raster(n, uv, faces):
    im = Image.new('L', (n, n)); d = ImageDraw.Draw(im)
    for f in faces: d.polygon([(uv[t][0] * n, (1 - uv[t][1]) * n) for t in f], fill=255)
    return np.asarray(im.filter(ImageFilter.MaxFilter(9))) > 0
V = mh2.body(gender=1.0); Vb = mh2.to_blender(V); g = Vb[np.unique(mh2.FACES[mh2.FGROUP == 0])][:, 2].min()
def zone_faces(suit):
    p = mh2.Proxy('clothes/%s/%s' % (suit, suit)); P = mh2.to_blender(p.fit(V)); P[:, 2] -= g; I = islands(p); out = {}
    for i in np.unique(I):
        fs = np.where(I == i)[0]; u = p.uv[p.fuv[fs]].reshape(-1, 2); c = P[p.f[fs]].reshape(-1, 3)
        out.setdefault(zones(suit, (u.min(0) + u.max(0)) / 2, (c[:, 2].min() + c[:, 2].max()) / 2), []).extend(fs)
    return p, out
def nrm_from(h, k):
    gx = np.roll(h, -1, 1) - np.roll(h, 1, 1); gy = np.roll(h, 1, 0) - np.roll(h, -1, 0)
    n = np.stack([-gx * k, -gy * k, np.ones_like(h)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True) * .5 + .5
def clothes():
    for suit in sorted({l['suit'] for l in LOOKS.values()}):
        b = 'clothes/%s/%s' % (suit, suit); c = load(b + '_diffuse.png'); n = c.shape[0]; L = lum(c)
        if suit == 'female_casualsuit01': L[266:758, 1270:1844] = L[266:758, 205:779]
        if suit == 'male_casualsuit06': L[:int(.42 * n)] = .9
        if suit == 'male_casualsuit02':     # the badge: cloth from the back of the same shirt
            L[205:696, 942:1352] = L[205:696, 164:574]
        p, Z = zone_faces(suit); res = np.full_like(L, .72); ao = load(b + '_ao.png', 'L') if os.path.exists(D + b + '_ao.png') else np.ones_like(L)
        if ao.shape != L.shape: ao = np.asarray(Image.fromarray(np.uint8(ao * 255)).resize((n, n))) / 255.
        for z, fs in Z.items():
            m = raster(n, p.uv, p.fuv[fs]); md = np.median(L[m]); print(suit, z, len(fs), round(float(md), 3))
            r = L / md if z != 'Under' or md < .5 else L * 1.25
            if md < .2: r = 1 + (np.minimum(r, 2.2) - 1) * (.28 if suit != 'male_elegantsuit01' else .55)
            if z == 'Under' and suit == 'male_casualsuit05': r = 1.25 + (r - 1) * .8
            t = np.where(r > 1, 1 + (r - 1) * (.35 if z == 'Pants' else .6), r) * .74
            res[m] = t[m]
        res *= .45 + .55 * np.clip(ao, 0, 1)
        save(np.stack([res] * 3, -1), suit, 1024)
        if os.path.exists(D + b + '_normal.png'): nm = load(b + '_normal.png')
        else: nm = nrm_from(blur(L, 1.5), 9)
        if suit in ('female_casualsuit01', 'male_casualsuit02'):   # soft folds from the shading, their maps are flat on the shirt
            f = nrm_from(blur(L, 3), 14); nm = np.where((np.abs(nm - [.5, .5, 1]).max(-1) < .03)[..., None], f, nm)
        save(nm, suit + '_n', 1024)
    for s in sorted({l['shoes'] for l in LOOKS.values()}):
        c = load('clothes/%s/%s_diffuse.png' % (s, s)); L = lum(c); m = L > .03
        q = np.percentile(L[m], 80); t = np.clip(L / q, 0, 1.25) * .75; save(np.stack([t] * 3, -1), s, 512)
        save(nrm_from(blur(L, 1.5), 5), s + '_n', 512)
def hair():
    for h in sorted({l['hair'] for l in LOOKS.values() if l['hair']}):
        f = glob.glob(D + 'hair/%s/*_diffuse.png' % h)[0]; c = np.asarray(Image.open(f).convert('RGBA')).astype(np.float32) / 255; n = len(c)
        p = mh2.Proxy('hair/%s/%s' % (h, h)); m = raster(n, p.uv % 1.0001, p.fuv); a = c[..., 3] * m; L = lum(c[..., :3])
        s = a > .6; low = blur(np.where(s, L, np.median(L[s])), 40); q = np.median(L[s])
        r = (L + .03) / (low * .75 + q * .25 + .03)              # even out painted lights, keep the strands
        t = np.clip(.62 * r ** (.45 if h == 'braid01' else .9), .12, 1); t = np.where(a > .02, t, .5)
        save(np.concatenate([np.stack([t] * 3, -1), a[..., None]], -1), 'hair_' + h, 1024)
def lashes():
    im = Image.new('RGBA', (1024, 1024), (128, 128, 128, 0))
    for i, k in enumerate(BROWS):
        q = Image.open(D + 'eyebrows/eyebrow%s/eyebrow%s.png' % (k, k)).convert('RGBA').resize((256, 256)); im.paste(q, (i % 4 * 256, i // 4 * 256))
    q = Image.open(D + 'eyelashes/eyelashes02/eyelashes02.png').convert('RGBA').resize((512, 512)); im.paste(q, (0, 512))
    a = np.asarray(im).copy(); a[..., :3] = 128; a[..., 3] = np.clip(a[..., 3] * 1.5, 0, 255); Image.fromarray(a).save(OUT + '/lashes.png')
def eyes():
    for k in ('brown', 'blue', 'green', 'grey', 'brownlight'): save(load('eyes/materials/%s_eye.png' % k), 'eye_' + k, 512)
def skins():
    S = {'female': 'young_lightskinned_female_diffuse2', 'male': 'young_lightskinned_male_diffuse3', 'female_dark': 'young_darkskinned_female_diffuse', 'male_dark': 'young_darkskinned_male_diffuse', 'old': 'old_lightskinned_female_diffuse2', 'old_dark': 'old_darkskinned_female_diffuse'}
    n = 2048; Y, X = np.mgrid[0:n, 0:n] / n
    body = raster(n, mh2.TEX, mh2.FUV[mh2.FGROUP == 0])
    face = np.clip((X - .62) / .05, 0, 1) * np.clip((.90 - Y) / .02, 0, 1)           # the head's part of the sheet
    for k, f in S.items():
        c = load('skins/textures/%s.png' % f) ** 2.2
        ref = np.median(c[int(.42 * n):int(.46 * n), int(.80 * n):int(.86 * n)].reshape(-1, 3), 0); r = c / ref
        low = np.stack([blur(np.clip(r[..., i] / 2, 0, 1), 60) * 2 for i in range(3)], -1)
        flat = r / np.maximum(low, .05)
        out = r * face[..., None] + flat * (1 - face[..., None])
        tors = np.clip((X - .02) / .02, 0, 1) * np.clip((.62 - X) / .02, 0, 1) * np.clip((Y - .20) / .06, 0, 1) * np.clip((.72 - Y) / .04, 0, 1)
        tors = np.maximum(tors, (X > .24) & (X < .46) & (Y > .66) & (Y < .82))
        plain = np.clip(1 + (flat - 1) * .0, 0, 2); out = out * (1 - tors[..., None]) + plain * tors[..., None]   # always under clothes: plain
        out = np.clip(out * .62, 0, 1) ** (1 / 2.2)
        save(out, 'skin_' + k, 2048 if 'old' not in k else 1024); L = lum(out)
        h = L - blur(L, 6); h = np.where(np.abs(h) > .12, 0, h); save(nrm_from(blur(h + .5, 1.2), 3.5), 'skin_' + k + '_n', 1024)
        print(k, ref ** (1 / 2.2))
for w in (sys.argv[2:] or ['clothes', 'hair', 'lashes', 'eyes', 'skins']): globals()[w]()
