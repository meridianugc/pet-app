"""Draws the shared picture all blood on the ground, walls and cars comes from (Resources/PocketPet/Tex/blood.png,
1024x1024, grey: how thick the blood is there). Run: python3 Tools/art/blood.py [out folder]

Sixteen squares, from the top left. "Up" in a square is the way the blood flew, or up the wall:
  row 1  spray thrown along the ground
  row 2  splashes on something upright, with runs down from them
  row 3  a drag smear, two trails of drips, a hand print
  row 4  left shoe, right shoe, two round blots
"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter

out = sys.argv[1] if len(sys.argv) > 1 else 'Unity/PocketPetWorld/Assets/Resources/PocketPet/Tex'
N, S = 256, 4                       # square size, and how much bigger it's drawn

class Pad:
    def __init__(self, seed):
        self.q = np.random.default_rng(seed); self.im = Image.new('L', (N * S, N * S), 0); self.d = ImageDraw.Draw(self.im)
    def drop(self, x, y, r, long=1.0, ang=0.0, v=255):
        """An uneven drop at x, y (0..1, y down), stretched along ang."""
        k = 28; q = self.q; ph = q.random(3) * 6.28; pts = []
        for i in range(k):
            a = i * 6.283 / k; rr = r * (1 + .10 * np.sin(2 * a + ph[0]) + .08 * np.sin(3 * a + ph[1]) + .05 * np.sin(5 * a + ph[2]))
            px, py = np.cos(a) * rr, np.sin(a) * rr * long
            c, s = np.cos(ang), np.sin(ang); pts.append(((x + px * c - py * s) * N * S, (y + px * s + py * c) * N * S))
        self.d.polygon(pts, fill=v)
    def line(self, pts, w0, w1, v=255):
        for i in range(len(pts) - 1):
            t = i / max(1, len(pts) - 2); w = (w0 * (1 - t) + w1 * t) * N * S
            a, b = pts[i], pts[i + 1]; self.d.line((a[0] * N * S, a[1] * N * S, b[0] * N * S, b[1] * N * S), v, max(1, int(w)))
            self.d.ellipse((b[0] * N * S - w / 2, b[1] * N * S - w / 2, b[0] * N * S + w / 2, b[1] * N * S + w / 2), v)
    def done(self, soft=.011, rough=0.0):
        """Thick in the middle, thin at the rim, with an inked edge."""
        a = np.asarray(self.im.resize((N, N), Image.LANCZOS), 'f') / 255
        wide = np.asarray(Image.fromarray((a * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(N * soft * 2.2)), 'f') / 255
        g = np.asarray(Image.fromarray((self.q.random((40, 40)) * 255).astype('uint8')).resize((N, N), Image.BICUBIC), 'f') / 255
        v = a * (.30 + .70 * wide) * (1 - rough * g)
        y, x = np.mgrid[0:N, 0:N] / (N / 2) - 1 + 1 / N; edge = np.clip((1 - np.maximum(abs(x), abs(y))) * 18, 0, 1)
        return np.clip(v * edge, 0, 1)

def cast(seed):
    p = Pad(seed); q = p.q
    for _ in range(3): p.drop(.5 + q.normal(0, .05), .80 + q.normal(0, .04), q.uniform(.055, .095), q.uniform(1.1, 1.7))
    for _ in range(95):
        far = q.random() ** .8; y = .82 - far * .78; x = .5 + q.normal(0, .06 + far * .13); r = q.uniform(.004, .019) * (1.25 - far * .75)
        p.drop(x, y, r, 1 + far * q.uniform(1, 3.4), np.arctan2(x - .5, .95 - y) * .9)
    for _ in range(7):                       # long flung threads
        t = q.normal(0, .28); L = q.uniform(.3, .62); x0 = .5 + q.normal(0, .04); p.line([(x0 + np.sin(t) * L * k / 9, .78 - np.cos(t) * L * k / 9) for k in range(10)], q.uniform(.012, .02), .003)
    return p.done()

def splash(seed):
    p = Pad(seed); q = p.q; cx, cy = .5, .30
    for _ in range(9): p.drop(cx + q.normal(0, .06), cy + q.normal(0, .05), q.uniform(.03, .085), q.uniform(.8, 1.2))
    for _ in range(120):
        a = q.random() * 6.28; d = abs(q.normal(0, .19)) + .06; x, y = cx + np.cos(a) * d * 1.15, cy + np.sin(a) * d * .9
        if y > .02: p.drop(x, y, q.uniform(.003, .016) * (1.2 - d), 1 + d * 3, a + 1.57)
    for _ in range(q.integers(5, 9)):         # runs
        x = cx + q.normal(0, .10); y = cy + q.uniform(0, .06); L = q.uniform(.14, .60); pts = [(x, y)]
        for k in range(16): x += q.normal(0, .0022); pts.append((x, y + L * (k + 1) / 16))
        w = q.uniform(.009, .018); p.line(pts, w, w * .55); p.drop(pts[-1][0], pts[-1][1], w * .85, 1.5)
    return p.done(.008)

def smear(seed):
    p = Pad(seed); q = p.q
    for i in range(46):
        x = .5 + q.normal(0, .13); y0 = q.uniform(-.02, .5); y1 = q.uniform(.5, 1.02); v = int(q.uniform(90, 230)); w = q.uniform(.006, .034)
        p.line([(x + np.sin(k * .5 + i) * .006, y0 + (y1 - y0) * k / 12) for k in range(13)], w, w * q.uniform(.4, 1), v)
    a = p.done(.02, .55); y = np.arange(N)[:, None] / N
    return a * np.clip(np.minimum(y, 1 - y) * 9, 0, 1)

def drips(seed):
    p = Pad(seed); q = p.q
    for _ in range(q.integers(4, 7)):
        x, y, r = .5 + q.normal(0, .15), q.uniform(.12, .88), q.uniform(.022, .062); p.drop(x, y, r, q.uniform(1, 1.25))
        for _ in range(q.integers(3, 9)): a = q.random() * 6.28; p.drop(x + np.cos(a) * r * q.uniform(1.3, 2.3), y + np.sin(a) * r * q.uniform(1.3, 2.3), q.uniform(.003, .009))
    return p.done(.008)

def hand():
    p = Pad(31); q = p.q; p.drop(.5, .56, .135, 1.12)
    for i, (t, L) in enumerate(((-.42, .27), (-.14, .33), (.10, .34), (.34, .29))):
        x, y = .5 + np.sin(t) * .15, .56 - np.cos(t) * .13
        p.line([(x + np.sin(t) * L * k / 8, y - np.cos(t) * L * k / 8) for k in range(9)], .058, .05)
    p.line([(.62 + .16 * k / 8, .60 - .10 * k / 8) for k in range(9)], .066, .05)
    for i in range(4): x = .42 + i * .055; p.line([(x, .66 + .3 * k / 8) for k in range(9)], .02, .006, 200)
    return p.done(.012, .75)

def shoe(left):
    p = Pad(41); q = p.q; W = N * S; m = Image.new('L', (W, W), 0); d = ImageDraw.Draw(m)
    f = (lambda x: 1 - x) if left else (lambda x: x)
    sole = [(.40, .60), (.36, .42), (.37, .26), (.44, .13), (.53, .09), (.62, .14), (.66, .27), (.65, .42), (.60, .60)]
    d.polygon([(f(x) * W, y * W) for x, y in sole], 255)
    a, b = sorted((f(.41) * W, f(.61) * W)); d.rounded_rectangle((a, .68 * W, b, .90 * W), .08 * W, 255); m = m.filter(ImageFilter.GaussianBlur(W * .012)).point(lambda v: 255 if v > 120 else 0)
    g = Image.new('L', (W, W), 0); e = ImageDraw.Draw(g)
    for i in range(26): y = i * W / 26; e.line([(0, y), (W * .5, y + W * .03), (W, y)], 255, int(W * .013))
    p.im = Image.fromarray(np.where(np.asarray(g) > 0, 40, np.asarray(m)).astype('uint8') * (np.asarray(m) > 0)); return p.done(.012, .7)

def blot(seed):
    p = Pad(seed); q = p.q
    for _ in range(7): p.drop(.5 + q.normal(0, .07), .5 + q.normal(0, .07), q.uniform(.10, .19))
    for _ in range(45): a = q.random() * 6.28; d = q.uniform(.27, .46); p.drop(.5 + np.cos(a) * d, .5 + np.sin(a) * d, q.uniform(.004, .017), q.uniform(1, 2), a + 1.57)
    return p.done(.014)

tiles = [cast(1), cast(2), cast(3), cast(4), splash(11), splash(12), splash(13), splash(14), smear(21), drips(22), drips(23), hand(), shoe(True), shoe(False), blot(51), blot(52)]
rows = [np.hstack(tiles[i:i + 4]) for i in range(0, 16, 4)]
Image.fromarray((np.vstack(rows) * 255).astype('uint8')).save(out + '/blood.png')
