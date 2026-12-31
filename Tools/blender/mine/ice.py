"""Under the ice off Norrhamn: a fjord bed forty metres down, and the freighter Halvard broken in two across it. Light by
../karsa/bake.py; the ice overhead is a place of its own (icetop), because it's lit from the other side:
    cd ../karsa && PYTHONPATH=../mine python3 bake.py <out> <tiles> ice        (and again with icetop)

Written in the game's own metres: x to the right, z the way you swim, y up; the water starts at 0. g() turns that to Blender's
space. The ship has metres of its own: s from the stern, u to starboard, v up from the keel; aft() and fore() lay its two halves
on the bed. write() also puts down vox.bytes: every half metre that's solid, so you can swim anywhere a body fits."""
import sys, math, random, struct, zlib, numpy as np
from scipy import ndimage
import geo
from geo import put, cbox, hull, tube, noise2, rgb, wire, parts, solid, rot

TOP = 'icetop' in sys.argv; MX, SIZE = 0.0, 1024; WIDE, LONG, DEEP = 72, 216, 48
geo.MATS[:] = ['plaster', 'concrete', 'brick', 'road', 'dirt', 'metal', 'wood', 'cloth', 'salt', 'saltfloor', 'glow', 'timber']; geo.TILE.update(salt=7.0, saltfloor=5.0, dirt=6.0, metal=6.0, glow=1.0, timber=1.6)
AIM = dict(salt=.62, saltfloor=.17, dirt=.13, metal=.15, wood=.16, cloth=.24, concrete=.2, glow=2.2)
FRONT = lambda name, axis, c: 5
SUNC = np.zeros(3); LEAST = .10
def sky(d):
    up = np.clip(d[:, 2], 0, 1)[:, None]
    if TOP: return np.array([.55, .95, 1.05]) * (1.1 - .5 * np.abs(d[:, 2:3]))
    return np.array([.10, .32, .40]) * (.22 + 2.6 * up ** 2.2) * 1.5
def g(x, z, y=0.): return np.stack(np.broadcast_arrays(MX - np.asarray(x, float), 24. - np.asarray(z, float), np.asarray(y, float)), -1)
def grid(P, mat, col, to=(0, 0, 1), both=False, small=False):
    "a sheet that shows its face to that side: the game doesn't draw backs"
    P = np.asarray(P, float); N = np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1)).sum((0, 1))
    if N @ np.asarray(to, float) < 0: P = P[:, ::-1]; col = col[:, ::-1] if np.ndim(col) == 3 else col
    geo.grid(P, mat, col, both=both, small=small)
def shade(col, k): return np.clip(np.array(rgb(col)) * np.asarray(k)[..., None], 0, 1)

# ---------- the bed and the walls of the fjord ----------
def bed(x, z):
    "how deep: a shelf under the hole you came in by, then down to the wreck, and up the rock at every side"
    x, z = np.asarray(x, float), np.asarray(z, float); n = noise2(x * .045 + 40, z * .045 + 40, 3, 4) - .5; f = noise2(x * .22 + 60, z * .22 + 60, 4, 3) - .5
    t = np.clip((z - 14) / 52, 0, 1); d = -13 - 25 * t * t * (3 - 2 * t) + 4.5 * n + 1.1 * f
    side = np.abs(x) + 8 * (noise2(z * .03 + 20, 0 * x + 5, 6, 4) - .5) * 2; w = np.clip((side - 50) / 15, 0, 1); e = np.clip((8 - z) / 9, 0, 1) + np.clip((z - 196) / 14, 0, 1); w = np.clip(w + e, 0, 1); return d + (4 - d) * w ** 1.7 + 6 * n * w * (1 - w) * 2
def ground():
    xs = np.arange(-WIDE, WIDE + .1, 1.5); zs = np.arange(-6, LONG - 5, 1.5); Z, X = np.meshgrid(zs, xs, indexing='ij'); Y = bed(X, Z); n = noise2(X * .3 + 50, Z * .3 + 50, 8, 4); r = noise2(X * .06 + 70, Z * .06 + 30, 9, 3)
    steep = np.hypot(np.gradient(Y, axis=0), np.gradient(Y, axis=1)) / 1.5; k = np.clip((steep - .55) * 2.2, 0, 1)[..., None]; mud = shade('#9A9684', .62 + .75 * n) * (1 - .35 * np.clip(r - .45, 0, 1)[..., None] * 2); rock = shade('#6E6A66', .5 + .9 * n)
    geo.mapped = True; grid(g(X, Z, Y), 'saltfloor', mud * (1 - k) + rock * k); geo.mapped = False
def stone(p, size, r, col, mat='dirt', flat=.7): k = np.random.default_rng(r.randrange(1 << 30)); q = k.normal(0, 1, (15, 3)); q /= np.linalg.norm(q, axis=1)[:, None]; hull(np.asarray(p) + q * np.array([size, size * r.uniform(.7, 1.3), size * flat]) * k.uniform(.75, 1.1, (15, 1)), mat, rgb(col, r.uniform(.6, 1.15)), small=size < .7)
def life():
    "boulders the glacier left, weed on the rock, and what lives where nobody looks"
    r = random.Random(4)
    for i in range(150):
        x, z = r.uniform(-58, 58), r.uniform(6, 200); y = float(bed(x, z)); s = abs(r.gauss(.4, .8)) + .25
        if abs(x) < 16 and 60 < z < 190 and s > .8: s = .5
        stone(g(x, z, y + s * .15), min(s, 3.2), r, r.choice(['#6A6660', '#7A7468', '#58564F']))
    for i in range(70):
        # weed: long blades off one foot, all leaning with the water
        s = r.choice((-1, 1)); x, z = s * r.uniform(30, 56), r.uniform(8, 196); y = float(bed(x, z)); 
        if y > -5: continue
        for j in range(r.randint(3, 6)):
            h = r.uniform(1.6, 4.6); a = r.uniform(0, 6.28); w = r.uniform(.10, .2); t = np.linspace(0, 1, 7); c = np.stack([x + math.cos(a) * .3 + .5 * t * h * .5 + .18 * np.sin(t * 7 + a), z + math.sin(a) * .3 + .25 * t * h * .4, y + t * h], 1)
            P = np.stack([g(c[:, 0] + e * w * np.sin(math.pi * (.12 + .86 * t)) * math.cos(a), c[:, 1] + e * w * np.sin(math.pi * (.12 + .86 * t)) * math.sin(a), c[:, 2]) for e in (-1, 1)], 1); geo.grid(P, 'cloth', rgb(r.choice(['#4E5A2A', '#5E5A26', '#3E4E2A']), r.uniform(.7, 1.2)), both=True, small=True)
    for i in range(110):
        x, z = r.gauss(0, 26), r.uniform(20, 196); y = float(bed(x, z)); c = r.choice(['#B8563A', '#C98A5A', '#C9B8A4', '#9A4A5A'])
        if r.random() < .5:      # starfish
            a0 = r.random() * 6; o = g(x, z, y + .05); q = [o + np.array([math.cos(a0 + k * math.pi / 5) * R, math.sin(a0 + k * math.pi / 5) * R, .0]) for k in range(10) for R in [.24 if k % 2 == 0 else .08]]; put('cloth', [[o + (0, 0, .06), q[k], q[(k + 1) % 10]] for k in range(10)], rgb(c), small=True)
        else:                    # soft corals, like small bare trees
            for j in range(5): a = r.random() * 6.28; h = r.uniform(.25, .7); b = g(x, z, y); tube([b, b + (math.cos(a) * .1, math.sin(a) * .1, h * .6), b + (math.cos(a) * .28, math.sin(a) * .28, h)], [.04, .035, .05], 'cloth', rgb(c, r.uniform(.8, 1.1)), 5)
    # a car that didn't make it across, one spring long ago
    x, z = -21, 40; y = float(bed(x, z)); R = rot(.10, .22, .7); o = g(x, z, y + .55); B = lambda p, s, m, c, **k: cbox(o + R @ np.array(p, float), s, m, rgb(c), (.10, .22, .7), **k)
    B((0, 0, .1), (1.6, 4.1, .55), 'metal', '#7A5A44', ch=.14); B((0, -.2, .62), (1.38, 2.0, .5), 'metal', '#6E5242', ch=.2); B((0, -.2, .64), (1.42, 1.7, .32), 'cloth', '#10181A', ch=.05); B((0, 1.95, .12), (1.2, .1, .14), 'metal', '#8A8E8C')
    for e in (-1, 1):
        for f in (-1.25, 1.3): c = o + R @ np.array([e * .74, f, -.18]); d = R @ np.array([.12, 0, 0]); tube([c - d, c + d], .33, 'cloth', rgb('#1C1E1E'), 14, small=False, caps=True)
        B((e * .5, 2.03, .16), (.26, .06, .2), 'cloth', '#A8B4B0')

# ---------- the ship ----------
LEN, CUT_A, CUT_F, HIGH = 120.0, 60.0, 65.0, 11.0; RED, BLUE, WHITE, DECK = '#7A2E22', '#22384E', '#B8B4A6', '#5A4A3C'
def half_wide(s, v):
    "how wide the hull is to one side, at that height"
    s, v = np.asarray(s, float), np.asarray(v, float); h = np.clip(v / 2.2, 0, 1); b = 9.0 * (1 - (1 - h) ** 2.6 * .55); fine = np.clip((LEN + .35 * (v - 6) - s) / (30 - .9 * v), 0, 1); a = np.clip((s + 2.0 * np.clip(v / HIGH, 0, 1) + .2) / (15 - .85 * v), 0, 1)
    return b * np.sin(fine * math.pi / 2) ** .72 * np.sin(a * math.pi / 2) ** .60 + .02
class Half:
    "one half where it came to rest"
    def __init__(q, s0, at, yaw, heel, trim): q.s0, q.at, q.M = s0, np.array(at, float), rot(0, 0, 0); cy, sy = math.cos(yaw), math.sin(yaw); Y = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]); X = rot(trim, 0, 0); Z = rot(0, 0, heel); q.M = Y @ X @ Z
    def __call__(q, s, u, v):      # -> Blender's space
        p = np.stack(np.broadcast_arrays(np.asarray(u, float), np.asarray(v, float), np.asarray(s, float) - q.s0), -1) @ q.M.T + q.at; return g(p[..., 0], p[..., 2], p[..., 1])
    def way(q, s, u, v): return q(s, u, v) - q(0, 0, 0)
    def box(q, c, size, mat, col, ch=.03, small=False):
        "a box square to the ship: size along s, u, v"
        a = np.array(size, float) / 2; k = min(ch, a.min() * .6); P = [q(c[0] + x * (a[0] - (i != 0) * k), c[1] + y * (a[1] - (i != 1) * k), c[2] + z * (a[2] - (i != 2) * k)) for i in range(3) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]; hull(P, mat, rgb(col) if isinstance(col, str) else col, small=small)
    def rod(q, pts, r, col='#6A5A4A', n=6, mat='metal', small=True): tube([q(*p) for p in pts], r, mat, rgb(col), n, small=small)
aft, fore = Half(60, (3, -36.4, 104), .10, .30, .035), Half(65, (-6, -37.2, 124), -.42, -.42, -.05)

def torn(q, seed): return 2.6 * (noise2(q * 3.1 + 20, q * 0 + seed, 11, 4) - .5) * 2
def plating(H, s0, s1, end):
    "the hull between two places: paint outside, rust and ribs inside, torn at the end where it broke"
    vs = np.array([0, 0, 0, .25, .7, 1.3, 2.0, 3.2, 4.6, 6.0, 7.4, 8.8, 10, HIGH, HIGH + 1.0]); ks = np.array([0, .4, .8] + [1] * 12); m = len(vs); n = int((s1 - s0) / 1.25) + 1
    for e in (-1, 1):
        S = np.linspace(s0, s1, n)[:, None] * np.ones((1, m)); q = np.arange(m) / 6. + (5 if e > 0 else 0); t = np.clip((S - s1 + 8) / 8, 0, 1) if end > 0 else np.clip((s0 + 8 - S) / 8, 0, 1); S = S + t * torn(q, 3 if end > 0 else 7)[None] ; V = np.broadcast_to(vs, S.shape); U = half_wide(S, V) * ks * e; bent = t ** 2 * (noise2(S * .5 + 9, V * .6 + 9, 13, 3) - .5) * 1.8
        k = noise2(S * .35 + 30, V * .5 + 30 + e, 15, 4); streak = noise2(S * 1.3 + 30, V * .12 + 40, 16, 3); c = np.where((V < 6.1)[..., None], shade(RED, .55 + .9 * k), shade(BLUE, .6 + .8 * k)); line = (np.abs(V - 6.0) < .1)[..., None]; c = np.where(line, shade(WHITE, .5 + .5 * k), c); w = np.clip((streak - .47) * 5, 0, 1)[..., None]; c = c * (1 - w) + shade('#7E5236', .5 + .9 * k) * w; w = np.clip((.55 - V / 8) * (k > .4), 0, 1)[..., None] * .7; c = c * (1 - w) + shade('#4E5A44', .6 + k) * w
        P = H(S, U + bent * e, V); out = H.way(0, e, 0); grid(P, 'metal', c, out); grid(H(S, U - .09 * e + bent * e, np.maximum(V, .09)), 'metal', shade('#6E4E3A', .5 + .9 * k), -out)
        for s in np.arange(math.ceil((s0 + 1) / 1.8) * 1.8, s1 - 3 if end > 0 else s1, 1.8):      # ribs
            if end < 0 and s < s0 + 3: continue
            v = np.array([1.35, 2.2, 3.4, 5, 7, 9, 10.9]); a = half_wide(s, v) - .10; b = a - .30; P = np.stack([H(s, e * a, v), H(s, e * b, v)], 1); geo.grid(P, 'metal', rgb('#5E4030', .8 + .4 * math.sin(s * 7) ** 2), both=True); geo.grid(np.stack([H(s - .09, e * b, v), H(s + .09, e * b, v)], 1), 'metal', rgb('#6A4834'), both=True, small=True)
        for v in (4.2, 7.6): s = np.arange(s0 + 2, s1 - 2, 2.5); a = half_wide(s, v) - .12; grid(np.stack([H(s, e * a, v), H(s, e * (a - .42), v)], 1), 'metal', rgb('#5A3E2E'), H.way(0, 0, 1), both=True)
    # weed and mussels hang off the lowest rail and the keel line
def floor_(H, s0, s1, v, col='#4E3C30', both=True):
    s = np.linspace(s0, s1, max(2, int((s1 - s0) / 2)) + 1); q = np.linspace(-1, 1, 7); S, Q = np.meshgrid(s, q, indexing='ij'); k = noise2(S * .5 + 20, Q * 4 + 20 + v, 17, 3); grid(H(S, Q * (half_wide(S, v) - .08), v), 'metal', shade(col, .6 + .8 * k), H.way(0, 0, 1), both=both)
def wall(H, s, v0, v1, col='#5E4636', hole=None):
    "a bulkhead across the ship, with a doorway if there's one"
    v = np.linspace(v0, v1, 7); 
    for a, b in ([(-1, 1)] if hole is None else [(-1, None), (None, 1)]):
        for v_, w_ in zip(v, v[1:]):
            m = (v_ + w_) / 2; lo, hi = (a if a is not None else 0), (b if b is not None else 0); W0, W1 = float(half_wide(s, v_)) - .08, float(half_wide(s, w_)) - .08; h = hole[1] if hole and m < hole[2] else 0; L = lambda W, e, inner: H(s, (hole[0] + e * h) if inner else e * W, 0)
            ends = (-1, 1) if hole is None else ((-1, 0) if b is None else (0, 1)); x0 = [W * ends[0] if ends[0] else hole[0] + h for W in (W0, W1)]; x1 = [W * ends[1] if ends[1] else hole[0] - h for W in (W0, W1)]
            P = np.array([[H(s, x0[0], v_), H(s, x1[0], v_)], [H(s, x0[1], w_), H(s, x1[1], w_)]]); geo.grid(P, 'metal', rgb(col, .8 + .3 * random.Random(int(s * 9 + m * 31)).random()), both=True)
    for u in np.arange(-7, 7.1, 1.4):
        if hole and abs(u - hole[0]) < hole[1] + .2: continue
        top = [vv for vv in np.linspace(v0, v1, 8) if half_wide(s, vv) > abs(u) + .2]
        if len(top) > 1: H.box((s + .12, u, (top[0] + top[-1]) / 2), (.2, .08, top[-1] - top[0]), 'metal', '#5A4232', small=True)
def deck(H, s0, s1, hatch, end=0):
    "the main deck round its hatch, the raised edge of the hatch, rails"
    a, b, w = hatch; k = lambda S, Q: shade(DECK, .55 + .9 * noise2(S * .4 + 30, Q * 3 + 30, 18, 4)); up = H.way(0, 0, 1)
    for x0, x1, m0, m1 in ((s0, a, None, None), (b, s1, None, None), (a, b, -1, 0), (a, b, 1, 0)):
        if x1 - x0 < .2: continue
        s = np.linspace(x0, x1, max(2, int((x1 - x0) / 1.6)) + 1)
        if m0 is None: S, Q = np.meshgrid(s, np.linspace(-1, 1, 11), indexing='ij'); U = Q * half_wide(S, HIGH)
        else: S, Q = np.meshgrid(s, np.linspace(0, 1, 4), indexing='ij'); U = m0 * (w + Q * (np.maximum(half_wide(S, HIGH), w + .1) - w))
        j = (np.clip((S - (s1 - 5)) / 5, 0, 1) if end > 0 else np.clip((s0 + 5 - S) / 5, 0, 1)) if end else 0 * S; S2 = S + j * torn(U * .2 + 9, 5); drop = -j ** 2 * 1.6 * noise2(U * .4 + 20, S * .3 + 20, 19, 2); grid(H(S2, U, HIGH + drop), 'metal', k(S, Q), up, both=True)
    for e in (-1, 1): H.box(((a + b) / 2, e * w, HIGH + .55), (b - a, .16, 1.1), 'metal', '#6E5240'); H.box((a if e < 0 else b, 0, HIGH + .55), (.16, 2 * w, 1.1), 'metal', '#6E5240')
    for e in (-1, 1):
        s = np.arange(max(s0, 22 if s0 < 22 else s0) + 1, min(s1, 108) - (4 if end > 0 else 0), 2.4); P = [(x, e * (float(half_wide(x, HIGH)) - .1), HIGH + 1.0) for x in s]
        for i, (p, q) in enumerate(zip(P, P[1:])):
            if math.sin(i * 12.9 + e) > .55: continue      # gone
            for h in (.45, .95): H.rod([(p[0], p[1], p[2] + h), (q[0], q[1], q[2] + h)], .03, '#8A8478', 4)
            H.rod([p, (p[0], p[1], p[2] + .97)], .035, '#8A8478', 4)
def cover(H, c, w, r): H.box((c[0], c[1], c[2]), (2.6, w, .22), 'metal', '#5E5A4A', ch=.04); [H.box((c[0], c[1] + y, c[2] + .16), (2.5, .12, .14), 'metal', '#6E6450', small=True) for y in np.arange(-w / 2 + .6, w / 2, 1.5)]
def crate(H, c, r, open_=False):
    "a tall case for one suit: planks, corner irons, a stencil; the lid's off the open ones, and there's a cradle inside"
    s, u, v = c; L, W, T = 1.5, 1.7, 2.7; col = r.choice(['#7A6448', '#6E5A40', '#84704E']); 
    for e in (-1, 1): H.box((s, u + e * W / 2, v + T / 2), (L, .08, T), 'wood', rgb(col, r.uniform(.7, 1.1)), .01)
    H.box((s + L / 2, u, v + T / 2), (.08, W, T), 'wood', rgb(col, .8), .01); H.box((s, u, v + .06), (L, W, .12), 'wood', rgb(col, .7), .01)
    if not open_:
        H.box((s - L / 2, u, v + T / 2), (.08, W, T), 'wood', rgb(col, r.uniform(.8, 1.1)), .01); H.box((s, u, v + T), (L, W, .08), 'wood', rgb(col), .01); [H.box((s - L / 2 - .06, u, v + T * f), (.05, W, .14), 'wood', rgb(col, .7), .008, small=True) for f in (.15, .5, .85)]; H.box((s - L / 2 - .05, u, v + T * .67), (.02, .7, .34), 'cloth', '#C8C4B4', small=True)
    else: H.box((s + L * .32, u, v + T * .55), (.12, .5, T * .8), 'metal', '#4A5054'); [H.box((s + L * .15, u + e * .42, v + T * f), (.4, .07, .07), 'metal', '#8A9094', small=True) for e in (-1, 1) for f in (.35, .72)]; H.box((s + L * .30, u, v + T * .72), (.06, .16, .5), 'glow', '#9FD0FF', small=True)
    for a in (-1, 1):
        for b in (-1, 1): H.box((s + a * L / 2, u + b * W / 2, v + T / 2), (.12, .12, T + .06), 'metal', '#4A4640', small=True)
def container(M, c, col, r, open_=False):
    "a six metre box: M puts its own metres (along, across, up) in the world"
    L, W, T = 6.06, 2.44, 2.59; F = lambda a, b, h: M(c[0] + a, c[1] + b, c[2] + h); n = 34; a = np.linspace(-L / 2, L / 2, n); dip = np.where(np.arange(n) % 4 < 2, 0, .06); k = .7 + .5 * noise2(a[:, None] * 1.2 + 9, np.linspace(0, 3, 5)[None] + 9 + c[0], 21, 3); C = shade(col, k); h = np.linspace(.1, T - .06, 5)
    for e in (-1, 1): grid(np.stack([F(a, e * (W / 2 - dip), q) for q in h], 1), 'metal', C, F(0, e, 0) - F(0, 0, 0), both=True)
    b = np.linspace(-W / 2, W / 2, 14); d2 = np.where(np.arange(14) % 4 < 2, 0, .05); grid(np.stack([F(L / 2 - d2, b, q) for q in h], 1), 'metal', C[:14], F(1, 0, 0) - F(0, 0, 0), both=True)
    grid(np.stack([F(a, q, T - dip * .5) for q in (-W / 2, 0, W / 2)], 1), 'metal', C[:, :3], F(0, 0, 1) - F(0, 0, 0), both=True); grid(np.stack([F(np.array([-L / 2, L / 2]), q, .12) for q in (-W / 2, W / 2)], 1), 'wood', rgb('#5E4E3A'), F(0, 0, 1) - F(0, 0, 0), both=True)
    if not open_: grid(np.stack([F(-L / 2, b, q) for q in h], 1), 'metal', C[:14], F(-1, 0, 0) - F(0, 0, 0), both=True); [tube([F(-L / 2 - .05, q, .15), F(-L / 2 - .05, q, T - .15)], .03, 'metal', rgb('#8A8A82'), 5) for q in (-.8, -.3, .3, .8)]
    for x in (-1, 1):
        for y in (-1, 1): tube([F(x * L / 2, y * W / 2, 0), F(x * L / 2, y * W / 2, T)], .09, 'metal', rgb(col, .7), 4, small=False)
        for h_ in (.05, T - .03): tube([F(-L / 2, x * W / 2, h_), F(L / 2, x * W / 2, h_)], .07, 'metal', rgb(col, .7), 4, small=False); tube([F(x * L / 2, -W / 2, h_), F(x * L / 2, W / 2, h_)], .07, 'metal', rgb(col, .7), 4, small=False)

def stern():
    H, r = aft, random.Random(9); plating(H, 0, CUT_A, 1); floor_(H, 16, CUT_A - 2.5, 1.35); wall(H, 22, 1.35, HIGH - .02, hole=(3.2, .9, 3.6)); deck(H, 0, CUT_A, (29, 52, 5.6), 1)
    v = np.linspace(0, HIGH + 1, 13); W = half_wide(0, v); k = noise2(v * .7 + 9, v * 0 + 5, 24, 3)[:, None] * np.ones(5); q = np.linspace(-1, 1, 5); c = np.where((v[:, None] < 6.1)[..., None], shade(RED, .55 + .9 * k), shade(BLUE, .6 + .8 * k)); grid(H(0, q[None] * W[:, None], v[:, None]), 'metal', c, H.way(-1, 0, 0), both=True); [H.box((-.04, u, 9.2), (.05, w, 1.0), 'cloth', '#B8B4A6', small=True) for u, w in ((-3.6, .5), (-2.7, .7), (-1.7, .45), (-.9, .7), (.1, .7), (1.1, .45), (2.0, .7), (3.0, .6))]
    wall(H, 16, 1.35, HIGH - .02); H.box((34, 0, HIGH + 1.2), (.1, 11.3, .1), 'metal', '#5A4232', small=True)
    # engine room: two diesels with their heads, pipes, a catwalk
    for e in (-1, 1):
        H.box((18.6, e * 3.2 - .2, 2.6), (3.6, 1.5, 2.4), 'metal', '#3E5648', ch=.1); [H.box((17.4 + i * .62, e * 3.2 - .2, 4.0), (.46, .7, .5), 'metal', '#4E6A5A', ch=.05) for i in range(5)]
    for v, u in ((8.2, -4), (8.6, 4.4), (7.9, 0)): H.rod([(16.5, u, v), (22, u, v), (27, u, v), (40, u, v)], .13, '#7A5A44', 8); 
    # hatch covers: three still on, one fallen into the hold on its edge
    for c in (30.4, 33.1, 50.2): cover(H, (c, 0, HIGH + 1.2), 11.3, r)
    cover(H, (44.4, 2.2, 2.9), 9.0, r)
    # the cargo: cases in rows, lashed down; some have come adrift
    for i, s in enumerate(np.arange(25.5, 50, 2.5)):
        for j, u in enumerate((-6.4, -4.5, 4.9, 6.8)):
            if (i, j) in ((3, 1), (4, 1), (7, 2), (8, 2), (8, 3), (9, 1), (0, 2), (0, 3)): continue
            if abs(u) > float(half_wide(s, 1.6)) - 1.0: continue
            crate(H, (s, u, 1.4), r, (i, j) in ((2, 1), (5, 2), (6, 1), (2, 2))); cases.append((s, u, (i, j) in ((2, 1), (5, 2), (6, 1), (2, 2))))
            if r.random() < .55 and not (i, j) in ((2, 1), (5, 2), (6, 1), (2, 2)): crate(H, (s + .05, u + .05, 4.16), r)
        if i % 3 == 0: [H.rod([(s + 1.2, e * 8.3, 1.6), (s + 1.2, e * 6, 4.6 + 2.7), (s + 1.2, e * 3.6, 1.45)], .03, '#7A766A', 4) for e in (-1, 1)]
    for k in range(9): H.box((r.uniform(40, 57), r.uniform(-2.5, 3), 1.5 + r.random() * .2), (r.uniform(.5, 2.4), .16, .05), 'wood', '#6E5A40', small=True)
    # the house aft: four floors, windows, wings of the bridge, funnel, mast
    v = HIGH
    for i, (a, b, w) in enumerate(((3.5, 20, 7.6), (4.5, 19.2, 7.0), (5.5, 18.4, 6.4), (8, 18, 6.4))):
        c = noise2(np.linspace(0, 3, 8) + i, np.linspace(0, 3, 8) + 9, 22, 2); H.box(((a + b) / 2, 0, v + 1.3), (b - a, 2 * w, 2.6), 'metal', rgb('#A8A392', .8), ch=.08); H.box(((a + b) / 2, 0, v + 2.64), (b - a + 1.2, 2 * w + 1.4, .1), 'metal', '#6E6452', ch=.02)
        for u in np.arange(-w + 1.2, w - .8, 1.55):
            lit = i == 3; H.box((b + .03, u, v + (1.55 if lit else 1.45)), (.1, 1.2 if lit else .55, 1.0 if lit else .6), 'cloth', '#0C1417', ch=.03, small=True); H.box((b + .02, u, v + (1.55 if lit else 1.45)), (.06, 1.36 if lit else .72, 1.16 if lit else .76), 'metal', '#7E7664', ch=.02, small=True)
        for s in np.arange(a + 1.4, b - .8, 2.1):
            for e in (-1, 1): H.box((s, e * (w + .03), v + 1.45), (.55, .1, .6), 'cloth', '#0C1417', ch=.03, small=True); H.box((s, e * (w + .02), v + 1.45), (.72, .06, .76), 'metal', '#7E7664', ch=.02, small=True)
            for e in (-1, 1): H.rod([(s, e * (w + .68), v + 2.7), (s, e * (w + .68), v + 3.6)], .025, '#8A8478', 4)
        for e in (-1, 1): H.rod([(a - .5, e * (w + .68), v + 3.6), ((a + b) / 2, e * (w + .68), v + 3.55), (b + .5, e * (w + .68), v + 3.6)], .03, '#8A8478', 4); H.rod([(a - .5 + i * .4, e * (w + .5), v), (a + 2.6 + i * .4, e * (w + .5), v + 2.6)], .05, '#6E6452', 4)
        v += 2.7
    for e in (-1, 1): H.box((16.6, e * 8.0, v - 1.2), (2.4, 3.4, .12), 'metal', '#6E6452'); H.box((17.8, e * 8.0, v - .7), (.08, 3.4, 1.0), 'metal', '#A8A392')
    H.box((7.4, 0, v + 1.0), (4.0, 3.0, 5.4), 'metal', '#8A3A2A', ch=.7); H.box((7.4, 0, v + 2.6), (4.06, 3.06, .8), 'metal', '#C8C2B0', ch=.3); [H.rod([(7.4 + e * .8, 0, v + 3.5), (7.2 + e * .8, 0, v + 4.6)], .3, '#2A2420', 10) for e in (-1, 1)]
    H.rod([(14, 0, v), (14.2, 0, v + 6.2)], .16, '#A8A392', 8); [H.rod([(14.1, -q, v + h), (14.1, q, v + h)], .06, '#A8A392', 5) for q, h in ((2.0, 3.2), (1.2, 5.0))]; H.box((14.3, 0, v + 4.1), (.22, 2.6, .24), 'metal', '#C8C2B0', small=True)
    H.rod([(12.6, 3, v), (12.6, 3, v + .5)], .1, '#A8A392', 6); H.box((12.6, 3, v + .9), (.9, .9, .9), 'cloth', '#C8C8BE', ch=.28)
    # a boat still in its davits on one side, bare davits on the other
    for e in (-1, 1): [H.rod([(s, e * 8.2, HIGH + 2.7), (s, e * 8.4, HIGH + 5.4), (s, e * 9.6, HIGH + 6.2)], .11, '#8A8478', 6) for s in (9, 14)]
    q = np.linspace(0, 1, 9); P = [(8.4 + 6.2 * t, 9.6 + sg * 1.05 * math.sin(math.pi * min(max(t, .04), .96)) ** .5 * w, HIGH + 4.3 + h) for t in q for sg in (-1, 1) for w, h in ((1, 1.0), (.75, .35), (.15, -.1), (.6, 1.6))]; hull([H(*p) for p in P], 'cloth', rgb('#A8552A'), small=False)
    # screw and rudder
    c = (1.2, 0, 3.0); H.rod([(4, 0, 3.0), (.6, 0, 3.0)], .42, '#7A5A34', 12, small=False)
    for k in range(4):
        a = k * math.pi / 2 + .4; hull([H(1.2 + ds, math.cos(a + da) * R, 3.0 + math.sin(a + da) * R) for R, da, ds in ((.4, -.3, .2), (.4, .3, -.2), (1.5, -.36, .32), (1.5, .30, -.3), (2.3, -.16, .2), (2.35, .16, -.1)) for ds in (ds, ds + .06)], 'metal', rgb('#8A6E3A'), small=False)
    H.box((-1.2, 0, 3.4), (2.2, .34, 5.4), 'metal', '#6E3026', ch=.12)
    # a crane lies across the deck and over the side
    H.box((55.2, -3.4, HIGH + 1.8), (1.6, 1.6, 3.6), 'metal', '#8A7A3A', ch=.1); a, b = np.array([54, -3, HIGH + 3.2]), np.array([36, 13.5, HIGH - 1.5]); 
    for e, f in ((-.4, 0), (.4, 0), (0, .7)): H.rod([a + (0, e, f), b + (0, e * .5, f * .5)], .08, '#A08C3E', 5, small=False)
    for t in np.linspace(.03, .97, 17): p, q = a + (b - a) * t, a + (b - a) * min(t + .06, 1); k = 1 - .5 * t; H.rod([p + (0, -.4 * k, 0), q + (0, .4 * k, 0), p + (0, 0, .7 * k), p + (0, -.4 * k, 0)], .04, '#8A7A3A', 4)
cases = []
def bow():
    H, r = fore, random.Random(21); plating(H, CUT_F, LEN + 1.6, -1); floor_(H, CUT_F + 2.5, 104, 1.35); wall(H, 100, 1.35, HIGH - .02); deck(H, CUT_F, LEN + 1.4, (73, 95, 5.4), -1)
    # fo'c'sle: raised deck, windlass, bollards, the mast, and the chain that ran out
    s = np.linspace(105, LEN + 1.8, 9); S, Q = np.meshgrid(s, np.linspace(-1, 1, 7), indexing='ij'); W = half_wide(S, HIGH + .9); grid(H(S, Q * W, HIGH + 2.3), 'metal', shade(DECK, .6 + .7 * noise2(S * .5 + 9, Q * 3 + 9, 23, 3)), H.way(0, 0, 1), both=True)
    for e in (-1, 1): grid(np.stack([H(s, e * half_wide(s, HIGH + .9), HIGH + h) for h in (.9, 2.3, 3.2)], 1), 'metal', rgb(BLUE, .9), H.way(0, e, 0), both=True)
    H.box((105, 0, HIGH + 1.15), (.12, 2 * float(half_wide(105, HIGH)) - .1, 2.3), 'metal', '#A8A392'); H.box((104.9, 2, HIGH + 1.05), (.14, .9, 1.9), 'cloth', '#101618', small=True)
    H.box((110.5, 0, HIGH + 2.8), (1.2, 3.6, 1.0), 'metal', '#4E5A4A', ch=.1); [H.rod([(110.5, e * 1.2 - .3, HIGH + 3.1), (110.5, e * 1.2 + .3, HIGH + 3.1)], .75, '#5A4A3A', 14, small=False) for e in (-1, 1)]; [H.rod([(107.5, e * 3, HIGH + 2.3), (107.5, e * 3, HIGH + 3.1)], .22, '#4A4038', 8) for e in (-1, 1)]
    H.rod([(106.4, 0, HIGH + 2.3), (106.6, 0, HIGH + 9.5)], .2, '#A8A392', 8); H.rod([(106.5, -1.6, HIGH + 7.4), (106.5, 1.6, HIGH + 7.4)], .07, '#A8A392', 5)
    a = H(113.5, 3.4, HIGH - 2.0); e = g(-32, 178, float(bed(-32, 178)) + .1); m = g(-20, 176, float(bed(-20, 176)) + .12); t = np.linspace(0, 1, 15)[:, None]; path = np.concatenate([a + (m - a) * t + np.array([0, 0, 1]) * (-2.0 * 4 * t * (1 - t)), m + (e - m) * np.linspace(.05, 1, 14)[:, None]]); 
    for i in range(0, len(path) - 1): p, q = path[i], path[i + 1]; n = max(1, int(np.linalg.norm(q - p) / .55)); [tube([p + (q - p) * k / n, p + (q - p) * (k + .8) / n], .10, 'metal', rgb('#5E4A3A'), 5) for k in range(n)]
    for sg in (-1, 1): hull([e + np.array([sg * x, y, z]) for x, y, z in ((0, 0, 0), (1.3, .5, .3), (1.5, 1.4, .5), (.1, .3, .4), (.2, -.2, .3))], 'metal', rgb('#4E3E32'), small=False)
    tube([e, e + (0, -2.6, .4)], .18, 'metal', rgb('#4E3E32'), 8, small=False)
    for c in (76.0, 91.4, 93.8): cover(H, (c, .3, HIGH + 1.2), 11, r)
    # boxes: two still stacked in the hold
    M = lambda a, b, h: H(np.asarray(a) + 0, b, h)
    container(M, (92, -4.4, 1.4), '#7A3A2A', r); container(M, (92, -4.4, 4.05), '#3A5A6A', r); container(M, (84.5, 5.0, 1.4), '#8A7A3A', r, True); container(M, (92, 4.6, 1.4), '#4A5A44', r)
def spill():
    "what fell out of her when she broke, and lies between the halves"
    r = random.Random(14)
    for i, (x, z, yaw, roll, col, op) in enumerate(((20, 96, .5, .12, '#8A4A2A', True), (27, 108, 1.9, 1.5, '#2E5A6E', False), (22, 122, -.4, -.25, '#7A7A6E', True), (-20, 100, 2.4, .35, '#3E6A4E', False), (30, 134, .9, .1, '#8A3030', False), (-31, 118, .2, -1.45, '#A08030', False), (12, 150, 1.2, .3, '#46566A', True))):
        y = float(bed(x, z)); R = rot(0, 0, yaw) @ rot(roll, .06, 0); o = g(x, z, y + (.1 if abs(roll) < 1 else 1.2) - .3); container(lambda a, b, h, R=R, o=o: np.stack(np.broadcast_arrays(np.asarray(a, float), np.asarray(b, float), np.asarray(h, float)), -1) @ R.T + o, (0, 0, 0), col, r, op)
    for i in range(46):
        x, z = 6 + r.gauss(0, 11), 113 + r.gauss(0, 9); y = float(bed(x, z)) + .1; k = r.random()
        if k < .45: cbox(g(x, z, y), (r.uniform(.6, 2.6), .18, .05), 'wood', rgb('#6E5A40', r.uniform(.6, 1.1)), (r.gauss(0, .1), r.gauss(0, .1), r.random() * 6), ch=.008, small=True)
        elif k < .75: a = r.random() * 6; tube([g(x, z, y), g(x, z, y) + (math.cos(a) * 1.0, math.sin(a) * 1.0, .1)], .29, 'metal', rgb(r.choice(['#7A3A2A', '#3A5A6A', '#5E4A3A'])), 12, small=False, caps=True)
        else: q = np.random.default_rng(i); w = r.uniform(.8, 2.4); P = np.array([[g(x + a * w, z + b * w, y + .25 * q.random()) for b in (0, .5, 1)] for a in (0, .5, 1)]); geo.grid(P, 'metal', rgb('#6E4A36', r.uniform(.7, 1.1)), both=True)
    # a trawl somebody lost on her, still held up by its floats
    a, b = fore(80, 9, HIGH + 1), g(8, 168, float(bed(8, 168)) + 9); t = np.linspace(0, 1, 13); lines = [np.array([a + (b - a) * q + np.array([0, 0, -1.]) * (h + 5 * q * (1 - q)) for q in t]) for h in np.linspace(0, 7, 8)]
    for i, L in enumerate(lines): tube(L + np.random.default_rng(i).normal(0, .10, L.shape), .022, 'cloth', rgb('#5E7A5A'), 3)
    for j in range(len(t)): tube([L[j] for L in lines], .018, 'cloth', rgb('#5E7A5A'), 3)
    for q in t[::2]: hull(np.random.default_rng(3).normal(0, 1, (24, 3)) / 6 + a + (b - a) * q + np.array([0, 0, -5 * q * (1 - q) + .1]), 'cloth', rgb('#C87A2A'))

# ---------- the ice from below ----------
HOLE = (0., 14., 3.4)
def under(x, z):
    "how far down the ice comes: a metre or so, more under the ridges where floes have climbed on each other"
    x, z = np.asarray(x, float), np.asarray(z, float); n = noise2(x * .10 + 60, z * .10 + 60, 41, 4); a = np.abs(noise2(x * .028 + 30, z * .022 + 30, 42, 3) - .5); keel = np.clip(1 - a / .035, 0, 1); w = noise2(x * .3 + 9, z * .3 + 9, 43, 3); return -(.7 + 1.0 * n + keel ** 1.4 * (2.2 + 4.2 * w) * np.clip((np.hypot(x - HOLE[0], z - HOLE[1]) - 8) / 8, 0, 1))
def ice():
    xs = np.arange(-WIDE, WIDE + .1, 1.2); zs = np.arange(-6, LONG - 4, 1.2); Z, X = np.meshgrid(zs, xs, indexing='ij'); Y = under(X, Z); n = noise2(X * .2 + 50, Z * .2 + 50, 44, 4); lead = np.clip(1 - np.abs(noise2(X * .035 + 80, Z * .035 + 10, 45, 4) - .5) / .012, 0, 1); thin = np.clip((Y + 3.2) / 2.6, 0, 1); d = np.hypot(X - HOLE[0], Z - HOLE[1])
    k = .20 + .42 * thin * (.55 + .9 * n) + .55 * lead * thin + 1.0 * np.exp(-np.clip(d - HOLE[2], 0, 99) / 2.6); c = np.clip(np.array(rgb('#A8E4F0')) * k[..., None], 0, 1); keep = d > HOLE[2]
    P = g(X, Z, Y); I, J = np.nonzero(keep[:-1, :-1] & keep[1:, :-1] & keep[:-1, 1:] & keep[1:, 1:]); N = np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1)); N /= np.linalg.norm(N, axis=2)[..., None]; N = np.where(N[..., 2:] > 0, -N, N)
    q = lambda A: np.concatenate([np.stack([A[I, J], A[I + 1, J], A[I + 1, J + 1]], 1), np.stack([A[I, J], A[I + 1, J + 1], A[I, J + 1]], 1)]); T, M, C = q(P), q(N), q(c); f = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])[:, 2] > 0; T[f], M[f], C[f] = T[f][:, ::-1], M[f][:, ::-1], C[f][:, ::-1]; put('salt', T, C, M)
    # the hole: a ragged shaft, bright, and the day at the top of it
    a = np.linspace(0, 2 * math.pi, 33); wob = 1 + .10 * (noise2(np.cos(a) * 2 + 9, np.sin(a) * 2 + 9, 46, 3) - .5) * 2; ring = lambda R, y: g(HOLE[0] + np.cos(a) * R * wob, HOLE[1] + np.sin(a) * R * wob, y); P = np.stack([ring(HOLE[2] + 2.2, -1.5), ring(HOLE[2] + .5, -1.7), ring(HOLE[2] - .1, -.9), ring(HOLE[2] - .3, .4)], 1); o = g(*HOLE[:2], 0.)
    N = P - o; N[..., 2] = .3; N /= -np.linalg.norm(N, axis=2)[..., None]; geo.grid(P, 'salt', np.broadcast_to(np.array(rgb('#D8F6FC')) * np.array([.7, .9, 1, 1])[None, :, None], P.shape), N)
    q = ring(HOLE[2] + .2, .35); put('glow', [[o + (0, 0, .35), q[i + 1], q[i]] for i in range(32)], rgb('#D8F4FF')); geo.mapped = True; put('saltfloor', [[g(-90, -30, 9), g(-88, -30, 9), g(-88, -28, 9)]], rgb('#808080')); geo.mapped = False
    r = random.Random(6)      # floes stuck under floes, and long teeth of clear ice
    for i in range(130):
        x, z = r.uniform(-60, 60), r.uniform(0, 200); y = float(under(x, z))
        if math.hypot(x - HOLE[0], z - HOLE[1]) < 7: continue
        if r.random() < .6: s = r.uniform(.8, 2.6); cbox(g(x, z, y - .1), (s, s * r.uniform(.5, 1.2), r.uniform(.25, .7)), 'salt', rgb('#8ED0E0', r.uniform(.45, .8)), (r.gauss(0, .25), r.gauss(0, .25), r.random() * 6), ch=.08)
        else:
            for j in range(5): q = g(x + r.gauss(0, .5), z + r.gauss(0, .5), y + .2); h = r.uniform(.5, 1.8); tube([q, q - (0, 0, h * .6), q - (0, 0, h)], [.11, .07, .01], 'salt', rgb('#C8F0F8', r.uniform(.6, .9)), 6)

spots = []
def rebands():
    "pieces by where they are, so what's out of sight isn't drawn"
    old = {k: v for k, v in parts.items()}; parts.clear()
    for (m, b, size), L in old.items():
        T, N, A, C = (np.concatenate(q) for q in zip(*[(t, n, a, np.broadcast_to(c, t.shape)) for t, n, a, c in L])); c = T.mean(1); b = np.clip((c[:, 0] + WIDE) // 48, 0, 2).astype(int) + 3 * np.clip((24 - c[:, 1]) // 36, 0, 5).astype(int)
        for k in np.unique(b): q = b == k; parts.setdefault((m, int(k), size), []).append((T[q], N[q], A[q], C[q]))
def build():
    ice() if TOP else (ground(), life(), stern(), bow(), spill()); rebands(); return parts, solid
def write(out):
    if TOP: return
    # solid half metres, x then z then y from the deepest: what the big things touch, below the bed and above the ice
    n = (WIDE * 4, LONG * 2, DEEP * 2); vox = np.zeros(n, bool); at = lambda p: np.stack([(MX - p[..., 0] + WIDE) * 2, (24 - p[..., 1] + 6) * 2, (p[..., 2] + DEEP) * 2], -1)
    for (m, b, size), L in parts.items():
        if size == 'small' or m == 'saltfloor': continue
        for t, *_ in L:
            t = at(t); k = np.maximum(1, np.ceil(np.linalg.norm(np.stack([t[:, 1] - t[:, 0], t[:, 2] - t[:, 0], t[:, 2] - t[:, 1]]), axis=2).max(0) / .6)).astype(int)
            for q in np.unique(k):
                i, j = np.meshgrid(np.arange(q + 1), np.arange(q + 1)); w = i + j <= q; a, b_ = i[w] / q, j[w] / q; T = t[k == q]; p = T[:, None, 0] + a[None, :, None] * (T[:, None, 1] - T[:, None, 0]) + b_[None, :, None] * (T[:, None, 2] - T[:, None, 0]); p = np.floor(p.reshape(-1, 3)).astype(int); p = p[((p >= 0) & (p < n)).all(1)]; vox[tuple(p.T)] = True
    X, Z = np.meshgrid((np.arange(n[0]) + .5) / 2 - WIDE, (np.arange(n[1]) + .5) / 2 - 6, indexing='ij'); Y = (np.arange(n[2]) + .5) / 2 - DEEP; vox |= Y[None, None] < bed(X, Z)[..., None]; vox |= (Y[None, None] > under(X, Z)[..., None]) & (np.hypot(X - HOLE[0], Z - HOLE[1]) > HOLE[2] - .4)[..., None]
    vox[:2] = vox[-2:] = vox[:, :2] = vox[:, -2:] = True; free = ~vox; lab, _ = ndimage.label(free); home = lab[WIDE * 2, 40, (DEEP - 6) * 2]; vox |= lab != home      # shut pockets are solid too
    open(out + '/vox.bytes', 'wb').write(struct.pack('<iii', *n) + zlib.compress(np.packbits(vox.transpose(0, 1, 2).ravel()).tobytes(), 9)); np.save('/tmp/ice_vox.npy', vox); print('solid', vox.mean(), 'KB', len(open(out + '/vox.bytes', 'rb').read()) // 1024)
    back = lambda H, s, u, v: (lambda q: (MX - q[0], q[2], 24 - q[1]))(H(s, u, v)); L = ['hole %.2f %.2f %.2f 0' % (HOLE[0], 0, HOLE[1])]
    for s, u, o in cases:
        if o: a, b = back(aft, s, u, 1.5), back(aft, s - 1, u, 1.5); L.append('case %.2f %.2f %.2f %.0f' % (a[0], a[1], a[2], math.degrees(math.atan2(b[0] - a[0], b[2] - a[2]))))
    for name, H, p in (('torn', aft, (60, 0, 5)), ('hold', aft, (42, 0, 5)), ('hatch', aft, (41, 0, HIGH + 2)), ('door', aft, (22, 3.2, 2.7)), ('engine', aft, (19, 1.2, 5)), ('bridge', aft, (20, 0, HIGH + 9.6)), ('bowhold', fore, (80, 0, 5)), ('bowtorn', fore, (64, 0, 5)), ('screw', aft, (-4, 0, 3)), ('up', aft, (42, 0, 40))): q = back(H, *p); L.append('%s %.2f %.2f %.2f 0' % (name, *q))
    L = [l.split() for l in L]; open(out + '/spots.txt', 'w').write('\n'.join('%s %s %s %.4f %s' % (a, x, z, math.radians(90 - float(d)), y) for a, x, y, z, d in L) + '\n')      # name, x, z, which way, height
if __name__ == '__main__':
    P, S = build(); print('triangles', sum(len(a[0]) for v in P.values() for a in v), {m: sum(len(a[0]) for q in P if q[0] == m for a in P[q]) for m in {q[0] for q in P}})
