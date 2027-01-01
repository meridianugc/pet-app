"""The Equinox: Casimir Dray's auction house, which flies. Two long gasbags with a street of a deck slung between them, a hall for the
sale at the back with its roof open to the sky, the bridge above it, and four engines out on arms to each side. It keeps above the
weather. Light by ../karsa/bake.py:
    cd ../karsa && PYTHONPATH=../mine python3 bake.py <out> <tiles> aloft

In the game's own metres: x to starboard, z from the stern to the bow, y up from the deck. write() also puts down vox.bytes: every half
metre that's solid, since you can fly under it, over it and through it."""
import sys, math, random, struct, zlib, numpy as np
from scipy import ndimage
import geo
from geo import put, hull, noise2, rgb, wire, parts, solid, rot

MX, SIZE = 0.0, 2048; WIDE, LONG, LOW, HIGH = 60, 196, 24, 44; Z0 = -14
geo.MATS[:] = ['plaster', 'concrete', 'brick', 'road', 'dirt', 'metal', 'wood', 'cloth', 'salt', 'saltfloor', 'glow', 'timber']; geo.TILE.update(salt=7.0, saltfloor=2.0, metal=6.0, glow=1.0, timber=1.6, cloth=1.0, plaster=6.0)
AIM = dict(saltfloor=.19, metal=.24, wood=.22, cloth=.24, glow=3.2, plaster=.4, timber=.17)
SUN = np.array([-.52, -.40, .76]); SUNC = np.array([.52, .66, 1.0]) * .62; LEAST = .02      # the moon
GLOW = .34; LAMPS = []      # where, colour, how strong, how far
def sky(d):
    u = d[:, 2:3]; up = np.clip(u, 0, 1); dn = np.clip(-u, 0, 1); return np.array([.055, .075, .125]) * (1.1 - .5 * up) + np.array([.050, .062, .085]) * dn ** .5
def g(x, z, y=0.): return np.stack(np.broadcast_arrays(MX - np.asarray(x, float), 24. - np.asarray(z, float), np.asarray(y, float)), -1)
def G(p): p = np.asarray(p, float); return g(p[..., 0], p[..., 2], p[..., 1])
def lamp(x, y, z, col='#FFB46A', power=5.0, far=14.): LAMPS.append((g(x, z, y), np.array(rgb(col)) ** 1.15 * power, far))
def box(c, s, mat, col, turn=0., ch=.03, small=False, tilt=(0, 0)):
    "centre and size as x, y, z; turn is the game's yaw in degrees"
    if min(s) < .13 or max(s) < .5: small = True
    geo.cbox(G(c), (s[0], s[2], s[1]), mat, rgb(col) if isinstance(col, str) else col, (tilt[0], tilt[1], math.radians(turn)), ch=ch, small=small)
def rod(pts, r, mat='metal', col='#8A7A66', n=8, small=True, caps=False): geo.tube(G(pts), r, mat, rgb(col) if isinstance(col, str) else col, n, small=small, caps=caps)
def sheet(P, mat, col, to, both=False, small=False):
    P = G(P); N = np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1)).sum((0, 1)); w = G(np.array(to, float)) - G(np.zeros(3))
    if N @ w < 0: P = P[:, ::-1]; col = col[:, ::-1] if np.ndim(col) == 3 else col
    geo.grid(P, mat, col, both=both, small=small)
def shade(col, k): return np.clip(np.array(rgb(col)) * np.asarray(k)[..., None], 0, 1)
def ring(c, r, axis, t, col='#B4763E', n=24, mat='metal', a0=0., a1=360., small=True):
    a = np.radians(np.linspace(a0, a1, n + 1)); u, v = {'x': ((0, 1, 0), (0, 0, 1)), 'y': ((1, 0, 0), (0, 0, 1)), 'z': ((1, 0, 0), (0, 1, 0))}[axis]; rx, ry = r if isinstance(r, tuple) else (r, r); rod(np.array(c) + np.cos(a)[:, None] * rx * np.array(u) + np.sin(a)[:, None] * ry * np.array(v), t, mat, col, 6, small)
COPPER, BONE, CHAR, NAVY, TEAK = '#B4763E', '#CFC6B4', '#3A3E46', '#2E3A4C', '#7A5636'; R = random.Random(8)

# ---------- the gasbags ----------
CX, CY, RX, RY, BA, BB = 27.5, 4.0, 13.0, 12.5, -10.0, 172.0
def fat(z): t = np.clip((np.asarray(z, float) - BA) / (BB - BA), 0, 1); return np.clip(1 - np.abs(1 - np.clip(t / .20, 0, 1)) ** 2.3, 0, 1) ** .5 * np.clip(1 - np.clip((t - .74) / .26, 0, 1) ** 2.4, 0, 1) ** .55
def bags():
    zs = BA + (BB - BA) * (.5 - .5 * np.cos(np.linspace(0, math.pi, 66))); a = np.radians(np.linspace(0, 360, 41))
    for e in (-1, 1):
        Z, A = np.meshgrid(zs, a, indexing='ij'); f = fat(Z); seg = np.abs(np.sin(A * 6)) ** .5; q = 1 - .018 * (1 - seg); X = e * CX + np.cos(A) * RX * f * q; Y = CY + np.sin(A) * RY * f * q
        n = noise2(Z * .12 + 30, A * 2 + 20 + e, 4, 4); stripe = (np.abs(np.sin(A + .0) - .02) < .10) ; c = shade(NAVY, .75 + .6 * n); c = np.where((np.sin(A) > .52)[..., None], shade(BONE, .55 + .45 * n), c); c = np.where(stripe[..., None], shade(COPPER, .8 + .4 * n), c); c *= (1 - .35 * np.clip(noise2(Z * .5 + 9, A * .6 + 9, 6, 3) * 2 - 1.1, 0, 1))[..., None]
        P = np.stack([X, Y, Z], -1); Nn = np.stack([np.cos(A) / RX, np.sin(A) / RY, 0 * A], -1); dz = np.gradient(fat(zs), zs)[:, None] * np.ones_like(A); Nn[..., 2] = -dz / 1.0 * .08 * 1.0; Nn /= np.linalg.norm(Nn, axis=2)[..., None]; Nb = np.stack([-Nn[..., 0], -Nn[..., 2], Nn[..., 1]], -1); geo.grid(G(P), 'cloth', c, Nb)
        for z in np.arange(4, 166, 9.0):       # hoops, and the straps that carry the deck
            f_ = float(fat(z)); ring((e * CX, CY, z), (RX * f_ + .07, RY * f_ + .07), 'z', .10, COPPER if int(z / 9) % 3 == 0 else CHAR, 40)
        for k in range(12):
            w = math.radians(30 * k + 15); zz = np.linspace(BA + 2, BB - 2, 34); rod(np.stack([e * CX + math.cos(w) * RX * fat(zz) * 1.002, CY + math.sin(w) * RY * fat(zz) * 1.002, zz], 1), .055, 'metal', CHAR, 5)
        # nose cap and mooring ring, tail cone, and three fins
        hull(G([(e * CX + math.cos(t) * r, CY + math.sin(t) * r, z) for r, z in ((3.6, 168.2), (2.4, 171.4), (.6, 173.2)) for t in np.linspace(0, 6.283, 17)]), 'metal', rgb(COPPER, .9), small=False); ring((e * CX, CY, 173.6), .55, 'x', .12, CHAR, 14)
        for ax, ay in ((0, 1), (0, -1), (e, 0)):
            r0, r1 = 7.0, 22.0; o = np.array([e * CX, CY, 0.]); d = np.array([ax, ay, 0.]); w = np.array([ay, ax, 0.]) * .32; q = [(r0, 24), (r1 - 3, 9), (r1, 0), (r1 - 1.5, -8), (r0 - 3, -7)]; hull(G([o + d * r + w * s * (1 if r < r1 - 4 else .35) + np.array([0, 0, z]) for r, z in q for s in (-1, 1)]), 'metal', rgb(NAVY, 1.1), small=False)
            rod([o + d * r + np.array([0, 0, z]) for r, z in q[:4]], .16, 'metal', COPPER, 6); rod([o + d * (r1 - 1.0) + np.array([0, 0, 4.0]), o + d * (r1 + .5) + np.array([0, 0, 4.0])], .10, 'glow', '#FF5A3A' if e < 0 else '#6AF0B0', 8)
        # a promenade let into the inner side: a row of lit windows the length of the hall
        for z in np.arange(64, 150, 3.0):
            x = e * (CX - RX * float(fat(z)) - .02); box((x, 3.6, z), (.16, 1.5, 1.9), 'glow', '#FFC98A', ch=.02, small=True)
            for dz in (-1.05, 0, 1.05): box((x - e * .06, 3.6, z + dz), (.16, 1.8, .13), 'metal', COPPER, small=True)
            for dy in (-.86, .86): box((x - e * .06, 3.6 + dy, z), (.18, .16, 2.3), 'metal', COPPER, small=True)
            if int(z) % 2 == 0: lamp(x - e * .7, 3.6, z, '#FFB870', 1.3, 9)

# ---------- the deck ----------
DW = 15.6
def deckw(z): z = np.asarray(z, float); return DW * np.clip(1 - np.clip((z - 146) / 24, 0, 1) ** 2.2, 0, 1) ** .6
def deck():
    z = np.linspace(2, 169.4, 112); q = np.linspace(-1, 1, 27); Z, Q = np.meshgrid(z, q, indexing='ij'); X = Q * deckw(Z); n = noise2(X * .5 + 40, Z * .12 + 40, 9, 4); plank = .86 + .22 * noise2(np.round(X * 2.4) * .37 + 5, 0 * Z + 3, 11, 2); edge = np.abs(X) > np.maximum(deckw(Z) - 1.3, 0); c = shade(TEAK, plank * (.62 + .7 * n)); c = np.where(edge[..., None], shade('#4A4E54', .7 + .6 * n), c)
    geo.mapped = True; sheet(np.stack([X, 0 * X, Z], -1), 'saltfloor', c, (0, 1, 0)); geo.mapped = False
    a = np.linspace(0, 2 * math.pi, 61)
    for r0, r1, col in ((7.75, 8.6, BONE), (6.5, 6.8, COPPER), (2.0, 2.3, BONE)): sheet(np.stack([np.stack([np.cos(a) * r, 0 * a + .022, 132 + np.sin(a) * r], 1) for r in (r0, r1)], 1), 'cloth', rgb(col), (0, 1, 0), small=True)
    for k in range(8): t = k * math.pi / 4 + math.pi / 8; d, w = np.array([math.cos(t), 0, math.sin(t)]), np.array([-math.sin(t), 0, math.cos(t)]); put('cloth', G([np.array([0, .024, 132]) + d * 2.7 + w * .5, np.array([0, .024, 132]) + d * 2.7 - w * .5, np.array([0, .024, 132]) + d * 6.1])[None], rgb(COPPER if k % 2 else BONE), G(np.array([[0, 1., 0]] * 3)) - G(np.zeros((3, 3))), small=True)
    # underneath: a keel like a boat's, ribbed, with a gallery of lights and the hooks everything hangs from
    v = np.linspace(-1, 1, 23); Z, V = np.meshgrid(np.linspace(2, 169.4, 80), v, indexing='ij'); W = deckw(Z); n = noise2(V * 6 + 20, Z * .2 + 20, 12, 4); sheet(np.stack([V * W, -.5 - 7.6 * (1 - np.abs(V) ** 1.7) * np.clip(W / DW, 0, 1) ** .5, Z], -1), 'metal', shade('#4A5058', .55 + .8 * n), (0, -1, 0))
    for z_ in np.arange(8, 166, 6.0): w = float(deckw(z_)); vv = np.linspace(-1, 1, 21); rod(np.stack([vv * w, -.58 - 7.6 * (1 - np.abs(vv) ** 1.7) * (w / DW) ** .5, 0 * vv + z_], 1), .16, 'metal', COPPER if int(z_ / 6) % 4 == 0 else CHAR, 6)
    for e in (-1, 1):
        zz = np.linspace(2, 169, 90); rod(np.stack([e * deckw(zz), 0 * zz - .22, zz], 1), .30, 'metal', CHAR, 8, small=False)
        for z_ in np.arange(10, 160, 8.0): w = float(deckw(z_)) * .80; box((e * w, -3.9, z_), (.5, .8, 1.6), 'glow', '#BFD8FF', small=True); 
        # rails: teak on copper posts, with a gap where the gangways swing out
        zz = np.arange(66, 167, 2.0); 
        for a, b in zip(zz, zz[1:]):
            if 106 < a < 112: continue
            p, q_ = e * float(deckw(a) - .35), e * float(deckw(b) - .35); rod([(p, 1.08, a), (q_, 1.08, b)], .055, 'wood', TEAK, 6); [rod([(p, h, a), (q_, h, b)], .022, 'metal', '#9A9A92', 5) for h in (.3, .55, .8)]; rod([(p, -.1, a), (p, 1.10, a)], .040, 'metal', COPPER, 6); hull(G(np.random.default_rng(3).normal(0, 1, (18, 3)) * .035 + np.array([p, 1.18, a])), 'metal', rgb(COPPER))
        for z_ in np.arange(68, 160, 12.0):       # lamp standards, two globes each
            x = e * (float(deckw(z_)) - 1.0)
            if 106 < z_ < 112: continue
            rod([(x, 0, z_), (x, .35, z_), (x, .45, z_), (x, 3.5, z_)], [.17, .13, .06, .045], 'metal', CHAR, 10); rod([(x, 3.2, z_ - .55), (x, 3.55, z_ - .42), (x, 3.62, z_), (x, 3.55, z_ + .42), (x, 3.2, z_ + .55)], .032, 'metal', COPPER, 6)
            for s in (-.55, .55): hull(G(np.array([(math.cos(a) * math.cos(b), math.sin(b), math.sin(a) * math.cos(b)) for a in np.linspace(0, 6.28, 11) for b in (-1.5, -.8, 0, .8, 1.5)]) * .19 + np.array([x, 3.02, z_ + s])), 'glow', rgb('#FFD9A0'))
            lamp(x - e * .3, 3.0, z_, '#FFB46A', 7.5, 17)
    for z_ in np.arange(120, 146, 3.0): a = (z_ - 120) / 25 * 6.283; x, zz_ = math.cos(a) * 9.4, 132 + math.sin(a) * 9.4; rod([(x, 0, zz_), (x, .07, zz_), (x, .10, zz_)], [.17, .16, .10], 'glow', '#9FC8FF', 10); 
    # the prow: a figure cut in copper, wings back, and the bowsprit's searchlight
    rod([(0, -.4, 167), (0, .5, 171), (0, 1.0, 177)], [.8, .55, .12], 'metal', COPPER, 12, small=False)
    for e in (-1, 1): 
        for k in range(5): hull(G([(e * .4, .9 - .1 * k, 171.5 - .9 * k), (e * .4, .6 - .1 * k, 170.6 - .9 * k), (e * (2.6 + .6 * k), 2.3 - .35 * k, 166.2 - 1.6 * k), (e * (2.2 + .6 * k), 2.0 - .35 * k, 166.6 - 1.6 * k), (e * 1.4, 1.5 - .2 * k, 170 - k)]), 'metal', rgb(COPPER, 1.0 - .08 * k), small=False)

def crates():
    "what's come aboard for the sale: cases, a stack under a net, bollards, winches, coiled lines"
    for (x, z, t) in ((-10.5, 75, 8), (-10.2, 79.6, -4), (10.6, 86, 3), (10.4, 90.2, -9), (-10.8, 99, 5), (10.8, 102, 12), (-10.6, 117.5, -6)):
        w, h, l = 2.1, 2.7, 3.2; c, s = math.cos(math.radians(t)), math.sin(math.radians(t)); W = lambda a, b, d: (x + a * c + d * s, b, z - a * s + d * c); box((x, h / 2 + .12, z), (w, h, l), 'timber', rgb('#8A6A48', R.uniform(.8, 1.1)), t, ch=.02)
        for a in (-1, 1):
            for d in (-1, 1): p = W(a * w / 2, h / 2 + .12, d * l / 2); box(p, (.16, h + .10, .16), 'metal', CHAR, t, ch=.02)
            for b in (.35, 1.45, 2.5): p = W(a * (w / 2 + .03), b, 0); box(p, (.07, .20, l - .1), 'timber', '#6E5238', t, ch=.01); p = W(0, b, a * (l / 2 + .03)); box(p, (w - .1, .20, .07), 'timber', '#6E5238', t, ch=.01)
        p = W(0, h + .16, 0); box(p, (w - .5, .10, l - .5), 'metal', COPPER, t, ch=.02); [box(W(a * (w / 2 + .05), 1.95, .3), (.03, .5, .9), 'cloth', '#D8CFBC', t) for a in (-1, 1)]
    for e in (-1, 1):
        for z in (110.0, 148.0, 70.5): 
            x = e * (float(deckw(z)) - 2.0); box((x, .12, z), (.7, .24, 1.7), 'metal', CHAR, ch=.05); [rod([(x, .2, z + d), (x, .8, z + d), (x, .86, z + d), (x, .95, z + d)], [.17, .15, .24, .22], 'metal', '#5A5E62', 12, caps=True) for d in (-.5, .5)]; t = np.linspace(0, 6.283 * 5, 60); rod(np.stack([x - e * 1.7 + np.cos(t) * (.65 - t * .008), .05 + t * .010, z + np.sin(t) * (.65 - t * .008)], 1), .042, 'cloth', '#B8A888', 5)
        z = 152.5; x = e * 6.4; box((x, .55, z), (1.6, 1.1, 1.2), 'metal', '#4E5A5E', ch=.12); rod([(x - .8, .8, z + .9), (x + .8, .8, z + .9)], .46, 'metal', COPPER, 16, small=False, caps=True); [rod([(x + d, .8, z + .9), (x + d * 1.02, .8, z + .9)], .62, 'metal', CHAR, 18, caps=True) for d in (-.82, .82)]
    # two of the buyers' machines, folded up on the starboard side of the ring and behind it
    for (x, z, yaw, col) in ((9.3, 139.8, 215, '#C9C2B2'), (-9.4, 123.6, 40, '#3E4A5A')): copter(x, z, yaw, col)
def copter(x, z, yaw, col):
    c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw)); W = lambda p: (lambda p: np.stack([x + p[..., 0] * c + p[..., 2] * s, p[..., 1], z - p[..., 0] * s + p[..., 2] * c], -1))(np.asarray(p, float))
    zz = np.array([-1.6, -1.3, -.8, 0, .9, 1.7, 2.2, 2.45]); rw = np.array([.25, .55, .78, .86, .86, .70, .42, .06]); rh = np.array([.3, .62, .80, .86, .84, .66, .40, .06]); cy = np.array([1.75, 1.65, 1.55, 1.5, 1.45, 1.36, 1.28, 1.25]); a = np.linspace(0, 6.283, 21); A, I = np.meshgrid(a, np.arange(8), indexing='xy'); P = np.stack([np.cos(A) * rw[I], cy[I] + np.sin(A) * rh[I], zz[I]], -1); gl = (np.sin(A) > -.15) & (zz[I] > .55); C = np.where(gl[..., None], np.array(rgb('#0E1418')), np.array(rgb(col))); Nn = np.stack([np.cos(A), np.sin(A), 0 * A + .1], -1); Nw = W(Nn) - W(np.zeros(3)); geo.grid(G(W(P)), 'metal', C, G(Nw) - G(np.zeros(3)))
    rod(W([(0, 1.85, -1.3), (0, 1.95, -3.2), (0, 2.1, -5.0)]), [.34, .20, .11], 'metal', col, 10, small=False); hull(G(W([(d, y, zz_) for d in (-.05, .05) for y, zz_ in ((2.0, -4.6), (3.1, -5.4), (3.1, -5.0), (1.4, -5.3), (2.0, -5.2))])), 'metal', rgb(col, .8)); ring(W((.0, 2.12, -5.05)).tolist(), .48, 'x' if abs(s) < .5 else 'z', .03, CHAR, 16)
    rod(W([(0, 2.3, -.1), (0, 2.95, -.1)]), .13, 'metal', CHAR, 8); hull(G(W([(d, y, zz_) for d in (-.35, .35) for y, zz_ in ((2.25, -1.2), (2.62, -.9), (2.62, .3), (2.3, .7))])), 'metal', rgb(col, .7), small=False)
    for k in range(3): b = 24 * (k - 1); d = np.array([math.sin(math.radians(b)), 0, -math.cos(math.radians(b))]); w = np.array([d[2], 0, -d[0]]) * .13; hull(G(W([np.array([0, 2.92 - .02 * k + dy, -.1]) + d * r + w * sg + np.array([0, -.03 * r, 0]) for r in (.2, 2.2, 4.4) for sg in (-1, 1) for dy in (0, .03)])), 'metal', rgb('#2A2C30'))
    for e in (-1, 1): rod(W([(e * .95, .12, -1.7), (e * .95, .08, 0), (e * .95, .08, 1.6), (e * .95, .28, 2.1)]), .05, 'metal', CHAR, 6); [rod(W([(e * .55, .9, d), (e * .95, .10, d)]), .045, 'metal', CHAR, 6) for d in (-1.0, 1.0)]; rod(W([(e * .80, .8, 1.2), (e * .885, 2.0, 1.1)]), .022, 'metal', CHAR, 5)

# ---------- the hall ----------
HA, HB, HW = 16.0, 62.0, 13.2
def arch(z, w, y0, r, t, col, mat='metal', n=22, small=False):
    a = np.linspace(math.pi, 0, n); rod(np.concatenate([[(-w, 0, z)], np.stack([np.cos(a) * w, y0 + np.sin(a) * r, 0 * a + z], 1), [(w, 0, z)]]), t, mat, col, 8, small)
def hall():
    # walls: bays between columns, panelling below, tall windows with the night in them above
    zs = np.arange(HA, HB + .1, 5.75)
    for e in (-1, 1):
        for i, z in enumerate(zs):
            x = e * HW; rod([(x, 0, z), (x, .5, z), (x, .56, z), (x, .62, z), (x, 6.3, z), (x, 6.5, z), (x, 6.9, z), (x, 7.2, z)], [.52, .50, .42, .33, .28, .34, .46, .50], 'plaster', BONE, 14, small=False); ring((x, .62, z), .37, 'y', .05, COPPER, 14); ring((x, 6.42, z), .34, 'y', .05, COPPER, 14)
            box((e * (HW - .42), 3.9, z), (.10, .5, .22), 'metal', COPPER); hull(G(np.array([(math.cos(a) * .13, b, math.sin(a) * .13) for a in np.linspace(0, 6.28, 9) for b in (-.16, .16)]) + np.array([e * (HW - .62), 4.2, z])), 'glow', rgb('#FFD39A'))
            if i % 2 == 0: lamp(e * (HW - 1.1), 4.3, z, '#FFB066', 5.0, 13)
        for z in (zs[:-1] + zs[1:]) / 2:
            x = e * (HW + .05); box((x, .62, z), (.24, 1.24, 5.2), 'wood', rgb('#5E3E28', R.uniform(.9, 1.1)), ch=.02); [box((x - e * .13, .62, z + d), (.05, .8, 1.35), 'wood', '#7A5236', ch=.02) for d in (-1.65, 0, 1.65)]; box((x - e * .02, 1.30, z), (.36, .12, 5.3), 'metal', COPPER, ch=.03)
            box((x + e * .06, 3.75, z), (.10, 4.8, 4.9), 'cloth', '#0C131C', ch=.01); [box((x - e * .02, 3.75, z + d), (.12, 4.8, .09), 'metal', COPPER) for d in (-1.6, 0, 1.6)]; [box((x - e * .02, y, z), (.12, .09, 4.9), 'metal', COPPER) for y in (2.6, 3.9, 5.2)]; box((x, 6.5, z), (.4, .7, 5.3), 'plaster', BONE, ch=.05)
            # curtains, drawn back
            for d in (-1, 1): t = np.linspace(0, 1, 13); y = np.array([6.1, 4.4, 2.9, 1.5]); T_, Y_ = np.meshgrid(t, y, indexing='ij'); k = np.array([.95, .8, .42, .55])[None]; sheet(np.stack([0 * T_ + e * (HW - .28) - e * .09 * np.sin(T_ * 30), Y_, z + d * (2.65 - T_ * k)], -1), 'cloth', shade('#23525A', .8 + .35 * np.sin(T_ * 30)), (-e, 0, 0), both=True, small=True)
        # a gallery over each side, on brackets, for those who'd rather not be seen bidding
        x0 = e * (HW - 3.0); q = np.array([[(e * (HW - .3), 4.62, z), (x0, 4.62, z)] for z in (HA + 8, HB - 1)]); box((e * (HW - 1.65), 4.55, (HA + 7 + HB) / 2), (2.7, .16, HB - HA - 8), 'wood', '#6A482E', ch=.03); box((x0, 4.50, (HA + 7 + HB) / 2), (.14, .34, HB - HA - 8), 'metal', COPPER, ch=.04)
        rod([(x0, 5.62, HA + 8), (x0, 5.62, HB - 1)], .055, 'wood', TEAK, 8); [rod([(x0, 4.6, z), (x0, 4.9, z), (x0, 5.2, z), (x0, 5.6, z)], [.03, .055, .03, .03], 'metal', COPPER, 6) for z in np.arange(HA + 8, HB - .9, .62)]
        for z in zs[2:]: rod([(e * (HW - .3), 3.5, z), (e * (HW - 1.3), 4.0, z), (x0 + e * .1, 4.45, z)], .07, 'metal', COPPER, 6)
        box((e * (HW), 7.35, (HA + HB) / 2), (.9, .4, HB - HA + 1), 'plaster', BONE, ch=.1); box((e * (HW), 7.62, (HA + HB) / 2), (.6, .14, HB - HA + 1), 'metal', COPPER, ch=.04)
    # the roof is ribs: its glass is slid back for the night
    for i, z in enumerate(np.arange(HA, HB + .1, 5.75)): arch(z, HW, 7.6, 6.6, .17 if i % 2 == 0 else .11, COPPER if i % 2 == 0 else CHAR)
    for k in (1, 2, 6, 7): a = math.pi * k / 8; rod([(math.cos(a) * HW, 7.6 + math.sin(a) * 6.6, z) for z in (HA, (HA + HB) / 2, HB)], .09, 'metal', CHAR, 6)
    for e in (-1, 1):       # the glass, in stacks along the eaves
        for i in range(6): a = math.radians(22 + i * 2.4); c = np.array([e * math.cos(a) * (HW + .25 + .13 * i), 7.6 + math.sin(a) * (6.8 + .13 * i), 0]); box((c[0], c[1], 28 + i * .8), (.05, 3.4, 21), 'cloth', '#2A3C48', small=True, tilt=(0, e * (math.pi / 2 - a) * .5)); 
    # floor: a dark carpet up the middle, copper edged; chairs in rows that curve toward the stage
    z = np.linspace(27, 69, 22); sheet(np.stack([np.stack([0 * z + x, 0 * z + .035, z], 1) for x in np.linspace(-1.9, 1.9, 7)], 1), 'cloth', shade('#1F4A54', .8 + .3 * noise2(np.arange(22)[:, None] * .4 + 9, np.arange(7)[None] * .4 + 9, 3, 2)), (0, 1, 0)); [box((e * 1.95, .03, 48), (.10, .06, 42), 'metal', COPPER) for e in (-1, 1)]
    for r in range(7):
        for e in (-1, 1):
            for k in range(6):
                if (r, e, k) in ((3, 1, 4), (5, -1, 1), (6, 1, 0)): continue
                x = e * (3.0 + k * 1.02); z = 33.5 + r * 3.0 - .05 * k * k; chair(x, z, 180 - e * k * 3.0 + R.gauss(0, 2))
    # the stage, a proscenium of copper wings, curtains, a lectern, a gavel
    a = np.linspace(-1, 1, 15); zf = 25.6 - 2.4 * a * a; P = np.array([[(x * 11, .95, zf_), (x * 11, .95, 17)] for x, zf_ in zip(a, zf)]); sheet(P, 'wood', rgb('#7E5838'), (0, 1, 0)); sheet(np.array([[(x * 11, 0, z_), (x * 11, .95, z_)] for x, z_ in zip(a, zf)]), 'wood', rgb('#4E3220'), (0, 0, 1)); rod([(x * 11, .93, z_) for x, z_ in zip(a, zf)], .07, 'metal', COPPER, 6)
    for i, x in enumerate(np.linspace(-9.5, 9.5, 11)): zf_ = 25.75 - 2.4 * (x / 11) ** 2; hull(G([(x + dx, y, zf_ + dz) for dx in (-.2, .2) for y, dz in ((0, 0), (0, .28), (.22, .28), (.34, .1), (.34, 0))]), 'metal', rgb(COPPER)); box((x, .2, zf_ + .0), (.3, .16, .05), 'glow', '#FFD9A8', small=True)
    for s in (-1, 1): [box((s * 8.6, .16 + .32 * i, 25.9 - .34 * i), (1.8, .32, .4), 'wood', '#6A482E', ch=.02) for i in range(3)]
    for e in (-1, 1):
        for k in range(9): t0 = math.radians(6 + k * 9.6); r0, r1 = 7.6, 11.6 + .5 * math.sin(k * .9); p = lambda r, w: (e * math.cos(t0 + w) * r, 1.2 + math.sin(t0 + w) * r * .80, 17.6 + .05 * k); hull(G([np.array(p(r0, 0)) , np.array(p((r0 + r1) / 2, -.055)), np.array(p(r1, .0)), np.array(p((r0 + r1) / 2, .055))] + [np.array(p(r, w)) + np.array([0, 0, .14]) for r, w in ((r0, 0), ((r0 + r1) / 2, -.055), (r1, 0), ((r0 + r1) / 2, .055))]), 'metal', rgb(COPPER, 1.05 - .05 * (k % 2)), small=False)
        t = np.linspace(0, 1, 25); y = np.linspace(9.2, .95, 6); T_, Y_ = np.meshgrid(t, y, indexing='ij'); sheet(np.stack([e * (7.6 - T_ * 2.6 * (.6 + .4 * (Y_ / 9.2) ** 2)), Y_, 17.3 + .16 * np.sin(T_ * 40)], -1), 'cloth', shade('#23525A', .75 + .4 * np.sin(T_ * 40)), (0, 0, 1), both=True)
    box((0, 5.0, 16.2), (17, 10.4, .3), 'cloth', '#12222A', ch=.02); 
    x, z = -4.6, 23.6; rod([(x, .95, z), (x, 1.1, z), (x, 1.2, z), (x, 1.95, z)], [.42, .38, .16, .20], 'wood', '#5A3A24', 12); box((x, 2.08, z), (.9, .10, .62), 'wood', '#6A482E', tilt=(.25, 0)); rod([(x + .2, 2.2, z + .1), (x + .42, 2.22, z + .1)], .035, 'wood', '#3A2416', 8); lamp(x, 3.4, z + .6, '#FFD0A0', 3.5, 8)
    # what's for sale stands along the walls, in frames with a light over each
    for e in (-1, 1):
        for i, z in enumerate((35.0, 41.0, 47.0, 53.0)):
            x = e * 10.9; rod([(x, 0, z), (x, .34, z), (x, .40, z), (x, .46, z)], [.95, .92, .86, .80], 'wood', '#3E2A1C', 20, small=False, caps=True); ring((x, .42, z), .88, 'y', .04, COPPER, 20); [rod([(x + a_, .4, z + b_), (x + a_, 2.9, z + b_)], .028, 'metal', COPPER, 6) for a_, b_ in ((.7, .5), (.7, -.5), (-.7, .5), (-.7, -.5))]; [rod([(x + a_, 2.9, z - .5), (x + a_, 2.9, z + .5)], .028, 'metal', COPPER, 6) for a_ in (-.7, .7)]; [rod([(x - .7, 2.9, z + b_), (x + .7, 2.9, z + b_)], .028, 'metal', COPPER, 6) for b_ in (-.5, .5)]; box((x, 2.86, z), (.5, .06, .3), 'glow', '#CFE4FF', small=True); lamp(x - e * .2, 2.7, z, '#BFD8FF', 2.2, 6); spots.append(('stand', x, .46, z, -90 * e))
    # chandeliers: three wheels of lamps on chains
    for z in (31.5, 43.0, 54.5):
        y = 9.0; rod([(0, 14.1, z), (0, y + .6, z)], .035, 'metal', CHAR, 5); 
        for r, dy, n in ((2.2, 0, 14), (1.25, .55, 9)):
            ring((0, y + dy, z), r, 'y', .05, COPPER, 32)
            for k in range(n): a = 6.283 * k / n; p = np.array([math.cos(a) * r, y + dy, z + math.sin(a) * r]); rod([p, p + (0, .1, 0), p + (0, .28, 0)], [.05, .045, .03], 'glow', '#FFE0B0', 7); rod([p, p + (0, -.14, 0), p + (0, -.26, 0)], [.02, .035, .005], 'metal', '#D8CFC0', 6)
        for k in range(4): a = 6.283 * k / 4 + .4; rod([(math.cos(a) * 2.2, y, z + math.sin(a) * 2.2), (math.cos(a) * 1.25, y + .55, z + math.sin(a) * 1.25), (0, y + 2.2, z)], .022, 'metal', COPPER, 5)
        lamp(0, y - .7, z, '#FFBE7A', 26, 26)
    # the way in: two leaves standing open under the last arch, a sign over it
    for e in (-1, 1): box((e * 9.6, 3.2, HB + .1), (6.4, 6.4, .35), 'plaster', BONE, ch=.05); box((e * 6.6, 2.5, HB + 1.1), (.14, 5.0, 2.5), 'wood', '#5E3E28', turn=e * 12, ch=.03); [box((e * 6.5, y, HB + 1.1), (.06, 1.5, 1.7), 'metal', COPPER, turn=e * 12) for y in (1.4, 3.5)]; hull(G([(e * 9.6 + dx, y, HB + .32) for dx in (-1.6, 1.6) for y in (1.6, 4.6)] + [(e * 9.6, y, HB + .36) for y in (1.1, 5.2)]), 'cloth', rgb('#1F4A54'))
    a = np.linspace(math.pi, 0, 19); P = np.array([[(math.cos(t) * r * HW, 7.2 + math.sin(t) * r * 6.7, HB + .1) for r in (.80, 1.0)] for t in a]); sheet(P, 'plaster', rgb(BONE), (0, 0, 1), both=True); box((0, 6.75, HB + .1), (13.2, .8, .4), 'plaster', BONE, ch=.06)
    for k in range(13): a_ = math.pi * (k + .5) / 13; d = np.array([math.cos(a_), math.sin(a_) * .52, 0]); hull(G([np.array([0, 7.3, HB + .15]) + d * r + np.array([-d[1], d[0], 0]) * w + np.array([0, 0, dz]) for r, w in ((2.0, 0), (6, .28), (6, -.28), (9.6, 0)) for dz in (0, .12)]), 'metal', rgb(COPPER))
    rod([(0, 7.35, HB + .2), (0, 7.35, HB + .5)], 1.5, 'metal', BONE, 24, small=False, caps=True); ring((0, 7.35, HB + .5), 1.5, 'z', .09, COPPER, 28)
    for k in range(12): a_ = 6.283 * k / 12; box((math.cos(a_) * 1.22, 7.35 + math.sin(a_) * 1.22, HB + .53), (.09, .09, .05), 'metal', CHAR)
    rod([(0, 7.35, HB + .56), (0, 8.35, HB + .56)], .045, 'metal', CHAR, 5); rod([(0, 7.35, HB + .56), (.0, 6.45, HB + .56)], .035, 'metal', CHAR, 5); lamp(0, 5.4, HB + 2.2, '#FFB870', 9, 16)
def chair(x, z, yaw):
    c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw)); W = lambda a, y, d: (x + a * c + d * s, y, z - a * s + d * c)
    for a in (-.21, .21): rod([W(a, 0, .20), W(a, .44, .19)], .020, 'metal', COPPER, 4); rod([W(a, 0, -.22), W(a, .46, -.19), W(a * .95, 1.0, -.27)], .020, 'metal', COPPER, 4)
    box(W(0, .47, 0), (.48, .08, .44), 'cloth', '#23525A', yaw, ch=.025, small=True); box(W(0, .80, -.245), (.40, .36, .05), 'cloth', '#23525A', yaw, ch=.02, small=True); rod([W(-.2, 1.0, -.27), W(0, 1.08, -.28), W(.2, 1.0, -.27)], .022, 'metal', COPPER, 5)

# ---------- the bridge, over the back of the hall ----------
def bridge():
    for i, (y, a, b, w) in enumerate(((0, 2.5, 15.6, 12.5), (3.6, 3.0, 15.4, 11.4), (7.2, 3.6, 15.2, 10.2), (10.8, 4.4, 15.0, 8.8), (14.4, 6.0, 16.4, 8.2))):
        z = (a + b) / 2; top = i == 4; box((0, y + 1.75, z), (2 * w, 3.5, b - a), 'metal', rgb(BONE if i % 2 == 0 else '#B8B0A0', .95), ch=.35); box((0, y + 3.55, z), (2 * w + 1.3, .14, b - a + 1.3), 'wood', TEAK, ch=.03); rod([(-w - .6, y + 3.5, b + .6), (w + .6, y + 3.5, b + .6)], .06, 'metal', COPPER, 6)
        n = int(w * 2 / 1.7)
        for k in range(n):
            x = (k - (n - 1) / 2) * 1.7; lit = top or R.random() < .62; h = 1.7 if top else 1.1; 
            for zz, sg in ((b, 1), (a, -1)): 
                if i < 3 and sg > 0: continue
                box((x, y + 2.0, zz + sg * .03), (1.2, h, .08), 'glow' if lit else 'cloth', ('#FFCB8E' if not top else '#A8D8C8') if lit else '#0E161C', small=True); [box((x + d, y + 2.0, zz + sg * .05), (.09, h + .2, .1), 'metal', COPPER) for d in (-.64, .64)]; [box((x, y + 2.0 + d, zz + sg * .05), (1.36, .09, .1), 'metal', COPPER) for d in (-h / 2 - .04, h / 2 + .04)]
        for e in (-1, 1):
            for zz in np.arange(a + 1.5, b - 1, 2.2): lit = R.random() < .6; rod([(e * (w - .02), y + 2.0, zz), (e * (w + .06), y + 2.0, zz)], .42, 'glow' if lit else 'cloth', '#FFCB8E' if lit else '#0E161C', 16, caps=True); ring((e * (w + .06), y + 2.0, zz), .46, 'x', .06, COPPER, 18)
            rod([(e * (w + .6), y + 4.6, a - .5), (e * (w + .6), y + 4.6, b + .5)], .035, 'metal', COPPER, 5); [rod([(e * (w + .6), y + 3.6, zz), (e * (w + .6), y + 4.6, zz)], .025, 'metal', COPPER, 5) for zz in np.arange(a - .5, b + .6, 1.4)]
            if not top: rod([(e * (w + .4 - k * .36), y + .02 + k * .36, a - .1) for k in (0, 5, 10)], .05, 'metal', CHAR, 5); [box((e * (w + .4 - k * .36), y + .1 + k * .36, a + .45), (.34, .05, 1.0), 'metal', CHAR) for k in range(10)]
        lamp(0, y + 2.4, b + 1.4 if i > 2 else a - 1.4, '#FFC080', 5, 12)
    y = 18.0; rod([(0, y, 11), (0, y + 6, 11), (0, y + 12, 10.6)], [.26, .18, .06], 'metal', BONE, 10, small=False); [rod([(-q, y + h, 11), (q, y + h, 11)], .06, 'metal', BONE, 6) for q, h in ((3.2, 4), (2.2, 6.4), (1.2, 8.6))]; [rod([(sg * 3.2, y + 4, 11), (sg * 7.6, y, 9)], .025, 'metal', CHAR, 4) for sg in (-1, 1)]; hull(G(np.array([(math.cos(t) * math.cos(b_), math.sin(b_), math.sin(t) * math.cos(b_)) for t in np.linspace(0, 6.28, 15) for b_ in (-1.2, -.6, 0, .6, 1.2)]) * 1.0 + np.array([-4.4, y + 1.2, 11.5])), 'plaster', rgb(BONE), small=False)
    rod([(0, y + 12, 10.6), (0, y + 12.4, 10.6)], .12, 'glow', '#FF4A3A', 8)
    for e in (-1, 1): rod([(e * 5.5, y, 8.2), (e * 5.5, y + 2.6, 8.0), (e * 5.5, y + 2.8, 8.0)], [.62, .54, .62], 'metal', CHAR, 16, small=False, caps=True); ring((e * 5.5, y + 2.0, 8.05), .60, 'y', .06, COPPER, 18)

# ---------- eight engines ----------
def engines():
    for e in (-1, 1):
        for i, z in enumerate((26.0, 62.0, 102.0, 140.0)):
            x, y = e * 48.5, 1.5 + (i % 2) * 2.2; t = np.array([-4.6, -4.2, -3, -1, 1.4, 3.2, 4.0]); r = np.array([.35, .9, 1.55, 1.95, 2.05, 1.75, 1.45]); rod(np.stack([0 * t + x, 0 * t + y, z + t], 1), r, 'metal', NAVY, 22, small=False, caps=True); [ring((x, y, z + dz), rr, 'z', .09, COPPER, 26) for dz, rr in ((3.9, 1.5), (1.4, 2.06), (-1.0, 1.98), (-3.0, 1.58))]
            for k in range(9): a = 6.283 * k / 9; d = np.array([math.cos(a), math.sin(a), 0]); hull(G([np.array([x, y, z]) + d * 1.86 + np.array([0, 0, b]) for b in (-.6, 1.0)] + [np.array([x, y, z]) + d * 2.32 + np.array([0, 0, b]) for b in (-.5, .7)] + [np.array([x, y, z]) + d * 1.95 + np.array([-d[1], d[0], 0]) * w for w in (-.14, .14)]), 'metal', rgb('#5E6268'))
            ring((x, y, z + 4.9), 4.35, 'z', .20, CHAR, 40, small=False); ring((x, y, z + 4.6), 4.38, 'z', .10, COPPER, 40); [rod([np.array([x, y, z + 3.4]) + np.array([math.cos(a), math.sin(a), 0]) * 1.5, np.array([x, y, z + 4.8]) + np.array([math.cos(a), math.sin(a), 0]) * 4.3], .11, 'metal', CHAR, 6) for a in (.8, 2.36, 3.93, 5.5)]
            f = float(fat(z)); root = np.array([e * (CX + RX * f * .93), CY + .5, z]); 
            for dy, dz in ((1.4, 1.2), (-1.3, 1.2), (.2, -1.8)): rod([root + (-e * 1.0, dy * 1.5, dz * 1.3), np.array([x - e * 1.4, y + dy * .7, z + dz])], .24, 'metal', CHAR, 8, small=False)
            hull(G([root + (-e * .6, dy, dz) for dy in (-.9, 1.2) for dz in (-2.0, 1.9)] + [np.array([x - e * 1.6, y + dy, z + dz]) for dy in (-.4, .5) for dz in (-1.5, 1.4)]), 'metal', rgb(NAVY, .9), small=False); rod([(x, y - 2.0, z - 1.6), (x, y - 2.25, z - 1.6)], .16, 'glow', '#FFB060', 8); lamp(x - e * 2.0, y + 1.4, z + 2.4, '#FFA050', 3.0, 9); spots.append(('prop', x, y, z + 4.85, 0)); spots.append(('engine', x, y, z, 0))
    for e in (-1, 1):       # sockets for the guns: a ring in the deck's edge, and one on each bag's shoulder
        for z in (72.0, 150.0): f = float(fat(z)); top = CY + RY * f; rod([(e * CX, top - .5, z), (e * CX, top + .35, z)], [2.3, 1.9], 'metal', CHAR, 22, small=False, caps=True); ring((e * CX, top + .36, z), 1.75, 'y', .10, COPPER, 26); spots.append(('gun', e * CX, top + .36, z, 0))

spots = []
def rebands():
    old = {k: v for k, v in parts.items()}; parts.clear()
    for (m, b, size), L in old.items():
        T, N, A, C = (np.concatenate(q) for q in zip(*[(t, n, a, np.broadcast_to(c, t.shape)) for t, n, a, c in L])); c = T.mean(1); b = np.clip((c[:, 0] + 14.6) // 29.2, -1, 1).astype(int) + 1 + 3 * np.clip((24 - c[:, 1] + 14) // 40, 0, 4).astype(int)
        for k in np.unique(b): q = b == k; parts.setdefault((m, int(k), size), []).append((T[q], N[q], A[q], C[q]))
def build(): bags(); deck(); crates(); hall(); bridge(); engines(); rebands(); return parts, solid
def write(out):
    n = (WIDE * 4, LONG * 2, (LOW + HIGH) * 2); vox = np.zeros(n, bool); at = lambda p: np.stack([(MX - p[..., 0] + WIDE) * 2, (24 - p[..., 1] - Z0) * 2, (p[..., 2] + LOW) * 2], -1)
    for (m, b, size), L in parts.items():
        if size == 'small' or m == 'saltfloor': continue
        for t, *_ in L:
            t = at(t); k = np.maximum(1, np.ceil(np.linalg.norm(np.stack([t[:, 1] - t[:, 0], t[:, 2] - t[:, 0], t[:, 2] - t[:, 1]]), axis=2).max(0) / .6)).astype(int)
            for q in np.unique(k):
                i, j = np.meshgrid(np.arange(q + 1), np.arange(q + 1)); w = i + j <= q; a, b_ = i[w] / q, j[w] / q; T = t[k == q]; p = T[:, None, 0] + a[None, :, None] * (T[:, None, 1] - T[:, None, 0]) + b_[None, :, None] * (T[:, None, 2] - T[:, None, 0]); p = np.floor(p.reshape(-1, 3)).astype(int); p = p[((p >= 0) & (p < n)).all(1)]; vox[tuple(p.T)] = True
    X, Z = np.meshgrid((np.arange(n[0]) + .5) / 2 - WIDE, (np.arange(n[1]) + .5) / 2 + Z0, indexing='ij'); W = deckw(Z); Y = (np.arange(n[2]) + .5) / 2 - LOW; under = -.5 - 7.6 * (1 - np.clip(np.abs(X) / np.maximum(W, .01), 0, 1) ** 1.7); vox |= ((np.abs(X) < W) & (Z > 2) & (Z < 169))[..., None] & (Y[None, None] < 0) & (Y[None, None] > under[..., None])
    st = (np.abs(X) < 11) & (Z > 17) & (Z < 25.6 - 2.4 * (X / 11) ** 2); vox |= st[..., None] & (Y[None, None] > 0) & (Y[None, None] < 1); lab, _ = ndimage.label(~vox); home = lab[WIDE * 2, int((90 - Z0) * 2), (LOW + 3) * 2]; vox |= lab != home
    open(out + '/vox.bytes', 'wb').write(struct.pack('<iii', *n) + zlib.compress(np.packbits(vox.ravel()).tobytes(), 9)); np.save('/tmp/aloft_vox.npy', vox); print('solid', vox.mean(), 'KB', len(open(out + '/vox.bytes', 'rb').read()) // 1024)
    L = spots + [('bow', 0, 0, 132, 180), ('door', 0, 0, 65, 0), ('aisle', 0, 0, 50, 180), ('stage', 0, .95, 21.5, 0), ('lectern', -4.6, .95, 22.4, 0), ('wheel', 0, 14.4, 17.2, 0), ('roof', 0, 18.0, 12, 0), ('keel', 0, -9, 90, 0)]
    open(out + '/spots.txt', 'w').write('\n'.join('%s %.2f %.2f %.4f %.2f' % (a, x, z, math.radians(90 - d), y) for a, x, y, z, d in L) + '\n')
if __name__ == '__main__':
    P, S = build(); print('triangles', sum(len(a[0]) for v in P.values() for a in v), {m: sum(len(a[0]) for q in P if q[0] == m for a in P[q]) for m in {q[0] for q in P}}, 'lamps', len(LAMPS))
