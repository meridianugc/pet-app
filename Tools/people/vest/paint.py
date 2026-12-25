# Paints the vest pictures: every piece is a flat rectangle (cm), painted as color, height (mm) and shade, packed on one sheet.
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter as G, zoom
RNG = np.random.default_rng(4)
class Cell:
    def __init__(s, w, h, pp):
        s.w, s.h, s.pp = w, h, pp; s.H, s.W = max(4, int(round(h * pp))), max(4, int(round(w * pp)))
        s.c = np.full((s.H, s.W, 3), .5, np.float32); s.z = np.zeros((s.H, s.W), np.float32); s.a = np.ones((s.H, s.W), np.float32)
        s.y, s.x = np.mgrid[0:s.H, 0:s.W].astype(np.float32); s.x = (s.x + .5) / pp - w / 2; s.y = h / 2 - (s.y + .5) / pp      # cm, middle is 0,0, up is +
    def box(s, x, y, w, h, r=.3, soft=.05):      # 1 inside a rounded rectangle, 0 outside
        dx, dy = np.abs(s.x - x) - w / 2 + r, np.abs(s.y - y) - h / 2 + r
        d = np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) + np.minimum(np.maximum(dx, dy), 0) - r
        return np.clip(.5 - d / soft / 2, 0, 1)
    def noise(s, cm, seed=0):
        r = np.random.default_rng(seed + 11)
        if cm > min(s.w, s.h) / 3: return np.zeros((s.H, s.W), np.float32)
        n = r.standard_normal((s.H, s.W)).astype(np.float32); n = G(n, max(.4, cm * s.pp)); n -= n.mean(); return n / (n.std() + 1e-6)
    def tone(s, m, v): s.c = s.c * (1 - m[..., None]) + np.asarray(v, np.float32) * m[..., None]
    def under(s, x, y, w, h, deep=.55, spread=.7):   # shade around something sitting on top
        m = G(s.box(x, y, w, h), spread * s.pp); s.a *= 1 - deep * np.clip(m * 1.25, 0, 1)
    def cloth(s, v=.5, seed=0, blot=1):
        s.c[:] = v; s.c *= (1 + .05 * s.noise(.03, seed) + .045 * blot * s.noise(.8, seed + 1) + .05 * blot * s.noise(3, seed + 2))[..., None]
        s.z += .05 * s.noise(.05, seed) + .25 * s.noise(1.6, seed + 3)
    def stitch(s, x0, y0, x1, y1, gap=.34, v=.62):
        L = np.hypot(x1 - x0, y1 - y0); t = ((s.x - x0) * (x1 - x0) + (s.y - y0) * (y1 - y0)) / L; d = np.abs((s.x - x0) * (y1 - y0) - (s.y - y0) * (x1 - x0)) / L
        on = (t > 0) & (t < L); line = np.clip(1 - d / .1, 0, 1) * on; dash = line * (np.mod(t, gap) < gap * .68)
        s.z -= G((d < .16) * on * 1., .06 * s.pp) * .55; s.z += dash * .35; s.tone(dash * .7, v)
    def hem(s, inset=.55, w=None, h=None):
        w, h = (w or s.w) - inset * 2, (h or s.h) - inset * 2
        for a in ((-w / 2, h / 2, w / 2, h / 2), (-w / 2, -h / 2, w / 2, -h / 2), (-w / 2, -h / 2, -w / 2, h / 2), (w / 2, -h / 2, w / 2, h / 2)): s.stitch(*a)
    def edge(s, w=.5):      # binding tape round the rim, a little worn
        e = 1 - s.box(0, 0, s.w - w * 2, s.h - w * 2, .5, .06); s.z += G(e, .05 * s.pp) * .5; s.tone(e * .35, .62); s.a *= 1 - .22 * G(e, .12 * s.pp) * (1 - e)
    def web(s, y, x0, x1, h=2.5, bar=3.8, v=.56):     # one row of webbing, tacked down every inch and a half
        x, w = (x0 + x1) / 2, x1 - x0; m = s.box(x, y, w, h, .08); s.under(x, y - .12, w, h, .35, .22); s.a = s.a * (1 - m) + m
        rib = np.sin(s.y * 2 * np.pi / .16) * .5 + .5; s.tone(m, v); s.c *= (1 - m * .16 * rib)[..., None]; s.z += m * (1.3 + .1 * rib)
        n = max(1, int(round(w / bar)))
        for i in range(n + 1):
            bx = x0 + .35 + (w - .7) * i / n; b = s.box(bx, y, .3, h * .84, .05, .04); s.z -= G(b, .1 * s.pp) * 1.1; s.a *= 1 - .3 * G(b, .16 * s.pp); s.tone(b * (.55 + .45 * (np.mod(s.y, .17) < .09)), .7)
        for i in range(n):      # it lifts a little between the tacks
            cx = x0 + .35 + (w - .7) * (i + .5) / n; s.z += m * np.exp(-((s.x - cx) / (w / n * .3)) ** 2) * .9
    def velcro(s, x, y, w, h, v=.40):
        m = s.box(x, y, w, h, .25); f = np.clip(s.noise(.03, 5), -2, 2); s.tone(m, v); s.c *= (1 + m * .10 * f)[..., None]; s.z += m * (.8 + .14 * f)
        for a in ((x - w / 2 + .3, y + h / 2 - .3, x + w / 2 - .3, y + h / 2 - .3), (x - w / 2 + .3, y - h / 2 + .3, x + w / 2 - .3, y - h / 2 + .3), (x - w / 2 + .3, y - h / 2 + .3, x - w / 2 + .3, y + h / 2 - .3), (x + w / 2 - .3, y - h / 2 + .3, x + w / 2 - .3, y + h / 2 - .3)): s.stitch(*a)
    def zipper(s, x0, y0, x1, y1):
        L = np.hypot(x1 - x0, y1 - y0); t = ((s.x - x0) * (x1 - x0) + (s.y - y0) * (y1 - y0)) / L; d = ((s.x - x0) * (y1 - y0) - (s.y - y0) * (x1 - x0)) / L; on = (t > 0) & (t < L)
        tape = on * (np.abs(d) < .75); s.tone(tape * .8, .3); s.a *= 1 - .3 * G(tape * 1., .15 * s.pp)
        teeth = on * (np.abs(d) < .24); s.tone(teeth * 1., .16); s.z += teeth * (.5 + .6 * (np.mod(t + (d > 0) * .11, .22) < .12))
    def plastic(s, v=.12, seed=9): s.c[:] = v; s.c *= (1 + .07 * s.noise(.05, seed) + .06 * s.noise(.9, seed + 1))[..., None]; s.z += .05 * s.noise(.05, seed)
    def pic(s, im, x, y, w, h, puff=.7):      # an embroidered picture
        W, H = int(w * s.pp), int(h * s.pp); a = np.asarray(im.convert('RGBA').resize((W, H), Image.LANCZOS), np.float32) / 255
        ox, oy = int((x - w / 2 + s.w / 2) * s.pp), int((s.h / 2 - y - h / 2) * s.pp); m = np.zeros((s.H, s.W, 4), np.float32); ox, oy = max(ox, 0), max(oy, 0); b = a[:s.H - oy, :s.W - ox]; m[oy:oy + b.shape[0], ox:ox + b.shape[1]] = b
        th = .5 + .5 * np.sin((s.x * .5 + s.y) * 2 * np.pi / .11); s.c = s.c * (1 - m[..., 3:]) + m[..., :3] * m[..., 3:] * (.86 + .2 * th)[..., None]; s.z += m[..., 3] * (puff * m[..., :3].mean(-1) + .12 * th)
def srgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)
def flag():      # stars and stripes in patch gray
    im = Image.new('RGBA', (760, 400), '#8d9088'); d = ImageDraw.Draw(im)
    for i in range(0, 13, 2): d.rectangle([0, i * 400 / 13, 760, (i + 1) * 400 / 13], fill='#33363a')
    d.rectangle([0, 0, 304, 7 * 400 / 13], fill='#24272b')
    for r in range(9):
        for c in range(6 - r % 2):
            x, y = 25 + c * 50.6 + (r % 2) * 25.3, 12 + r * 23.6; p = [(x + (9.5 if k % 2 == 0 else 3.8) * np.sin(k * np.pi / 5), y - (9.5 if k % 2 == 0 else 3.8) * np.cos(k * np.pi / 5)) for k in range(10)]; d.polygon(p, fill='#a3a69e')
    return im
def paw():      # Mochi's paw
    im = Image.new('RGBA', (500, 500), (0, 0, 0, 0)); d = ImageDraw.Draw(im); d.ellipse([4, 4, 496, 496], fill='#1d1f22'); d.ellipse([14, 14, 486, 486], outline='#8b8e86', width=16); f = '#b4b7ae'
    d.ellipse([160, 245, 340, 400], fill=f); d.ellipse([140, 310, 235, 405], fill=f); d.ellipse([265, 310, 360, 405], fill=f)
    for x, y, r in ((112, 215, 1), (190, 135, 1.12), (310, 135, 1.12), (388, 215, 1)): d.ellipse([x - 38 * r, y - 50 * r, x + 38 * r, y + 50 * r], fill=f)
    return im
def text(t, w, h, bg='#2a2c2f', fg='#a9aca3'):
    im = Image.new('RGBA', (w, h), bg); d = ImageDraw.Draw(im); f = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', int(h * .62)); b = d.textbbox((0, 0), t, font=f)
    d.text(((w - b[2] - b[0]) / 2, (h - b[3] - b[1]) / 2), t, font=f, fill=fg); d.rectangle([3, 3, w - 4, h - 4], outline=fg, width=max(3, h // 28)); return im
def cross():
    im = Image.new('RGBA', (300, 300), '#7e2420'); d = ImageDraw.Draw(im); d.rectangle([115, 50, 185, 250], fill='#dcd9d0'); d.rectangle([50, 115, 250, 185], fill='#dcd9d0'); return im
def sheet(cells, size, out, pad=5, save=True):
    """Packs the cells; returns where each one landed (0-1, y up)."""
    order = sorted(cells, key=lambda n: -cells[n].H); x = y = pad; row = 0; at = {}; C = np.full((size, size, 3), .3, np.float32); N = np.zeros((size, size, 3), np.float32); N[..., 2] = 1
    for n in order:
        c = cells[n]
        if x + c.W + pad > size: x = pad; y += row + pad * 2; row = 0
        assert y + c.H + pad <= size, 'sheet full at ' + n
        z = np.pad(c.z, pad, 'edge') * c.pp / 10; gy, gx = np.gradient(z); nn = np.dstack([-gx, gy, np.ones_like(gx)]); nn /= np.linalg.norm(nn, axis=2, keepdims=True)
        a = np.clip(c.c * np.clip(c.a, .12, 1)[..., None] * (1 + np.clip(c.z - G(c.z, .18 * c.pp), -1, 1) * .22)[..., None], 0, 1)
        C[y - pad:y + c.H + pad, x - pad:x + c.W + pad] = np.pad(a, ((pad, pad), (pad, pad), (0, 0)), 'edge'); N[y - pad:y + c.H + pad, x - pad:x + c.W + pad] = nn
        at[n] = (x / size, 1 - (y + c.H) / size, c.W / size, c.H / size); x += c.W + pad * 2; row = max(row, c.H)
    print(out, 'used', round((y + row) / size, 2))
    if save: Image.fromarray((C * 255).astype(np.uint8)).save(out + '.png'); Image.fromarray(((N * .5 + .5) * 255).astype(np.uint8)).save(out + '_n.png')
    return at
