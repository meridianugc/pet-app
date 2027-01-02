"""The suit lab under Cliffside Manor: every shape in it. bake.py lights it and writes it for the game.

You walk down a curved stair from the living room to the deck: benches behind the glass, five meters under the terrace.
From there four meters down into the hall, a round room cut out of the rock: eight glass cases in an arc, the platform where
the arms put a suit on you in the middle, a tunnel west out through the cliff, and the car gallery to the east."""
from shapes import *
R = (4., -93.); P = (4., -69.); ZD, ZH, ZT, ZC = 7.0, 3.0, 12.05, 11.0      # deck floor, hall floor, the living room, the hall's roof
RH = 17.0; RC = 13.9; SOUTH = -82.0; CASES = [161.8, 143.6, 125.4, 90., 107.2, 72.8, 54.6, 36.4]; NAMES = ['MULE', 'SALTFIRE', 'SUNCHASER', 'ANVIL', 'BLACKOUT', 'FROSTLINE', 'UNDERTOW', 'DAYBREAK']; ORDER = [0, 1, 2, 5, 3, 4, 6, 7]
BONE, CHAR, INK, COPPER, STEEL, ROCKC = '#D9D3C6', '#33363B', '#17191C', '#B9764A', '#9BA1A6', '#8B7F70'; WASH = '#FFC48A'; WARM, WHITE, COOL = '#FFB46A', '#FFF0DC', '#FFE3BE'
STAIR = dict(a0=352., a1=304., r0=9.4, r1=11.9, n=28)      # the way down: angles round R, top first
spots = {}
def pol(c, r, a, z=0): return np.array([c[0] + r * math.cos(math.radians(a)), c[1] + r * math.sin(math.radians(a)), z])
def deck_in(x, y):
    "the deck's floor plan"
    x, y = np.asarray(x, float), np.asarray(y, float); r = np.hypot(x - R[0], y - R[1]); a = np.degrees(np.arctan2(y - R[1], x - R[0])) % 360
    return (r < 16.62) & (y <= -93) & (a > 180) & (a < 339) | (y > -93.01) & (y < SOUTH) & (x > -7.5) & (x < 15.6) | (y > -96.1) & (y < -92.9) & (x > -7.5) & (x < 15.6)
def rockface(x, y, z, seed=3, amp=1.0): return amp * (.75 * (noise2(x * .30 + z * .16 + 40, y * .30 - z * .22 + 90, seed, 3) - .5) + .45 * np.abs(noise2(x * .9 + y * .5 + 70, z * .75 + 60, seed + 1, 4) - .5) * 2 + .16 * (noise2(x * 2.6 + 9, z * 2.2 + y * 2.0 + 50, seed + 2, 2) - .5))
def rocktint(P_): t = noise2(P_[..., 0] * .4 + P_[..., 1] * .3 + 30, P_[..., 2] * .9 + 40, 12, 4); return np.array(rgb(ROCKC)) * (.62 + .75 * t)[..., None]

# ---------- the hall ----------
def hall():
    with zone('hall'):
        speck = lambda x, y: .82 + .36 * noise2(x * .5 + 60, y * .5 + 200, 21, 4)
        # The floor: polished black concrete in rings, copper let in between them.
        for r0, r1, k, rows in ((2.95, 5.0, .9, 4), (5.06, 11.3, 1.0, 10), (11.42, 17.6, .8, 10)): disc(P, r0, r1, ZH, 'floor', rgb('#3B3E43', k), rows=rows, n=120, tint=speck)
        for r in (5.0,): disc(P, r, r + .06, ZH, 'copper', COPPER, rows=1, n=120)
        ring(P, 11.3, 11.42, ZH - .012, 'glow', WARM, n=120); lathe(P, [(11.3, ZH - .012), (11.3, ZH)], 'gloss', INK, n=120); lathe(P, [(11.42, ZH), (11.42, ZH - .012)], 'gloss', INK, n=120)
        # the wall: raw rock, but for the tunnel, the cars and the side open to the deck
        a = np.radians(np.linspace(-90, 270, 289)); z = np.linspace(ZH, ZC + .4, 25); A, Z = np.meshgrid(a, z, indexing='ij'); X, Y = P[0] + RH * np.cos(A), P[1] + RH * np.sin(A); d = rockface(X, Y, Z) * np.clip((Z - ZH + .3) / 1.2, .25, 1); X, Y = P[0] + (RH + .25 + d) * np.cos(A), P[1] + (RH + .25 + d) * np.sin(A); Q = np.stack([X, Y, Z], -1)
        am = np.degrees((a[1:] + a[:-1]) / 2); zm = (z[1:] + z[:-1]) / 2; ym = P[1] + RH * np.sin(np.radians(am)); keep = np.ones((len(am), len(zm)), bool); keep &= ym[:, None] > SOUTH - .6
        off = lambda c: np.abs((am - c + 180) % 360 - 180); keep &= ~((off(180) < 8.0)[:, None] & (zm[None] < ZH + 4.6)); keep &= ~((off(0) < 8.6)[:, None] & (zm[None] < ZH + 3.6)); sheet(Q, 'rock', rocktint(Q), None, np.stack([A * RH, Z], -1), keep, .8)
        # the roof: rock again, with a round lid of dark steel in it that carries the lights
        x = np.linspace(P[0] - 18.2, P[0] + 18.2, 74); y = np.linspace(SOUTH, P[1] + 18.2, 64); X, Y = np.meshgrid(x, y, indexing='ij'); rr = np.hypot(X - P[0], Y - P[1]); Z = ZC + .35 - .35 * rockface(X, Y * 1.3, X * .3, 9) - .5 * np.clip((rr - 11) / 6, 0, 1); Q = np.stack([X, Y, Z], -1); rm = (rr[1:, 1:] + rr[:-1, :-1]) / 2; sheet(Q, 'rock', rocktint(Q), None, np.stack([X, Y], -1), (rm > 6.6) & (rm < 17.9), .6)
        disc(P, 0, 7.2, ZC - .35, 'steel', '#4A4E54', up=False, rows=5, n=72, fine=.5); lathe(P, [(7.2, ZC - .35), (7.35, ZC - .2), (7.35, ZC + .4)], 'steel', CHAR, n=72)
        for r, w, c in ((6.45, .26, WHITE), (3.35, .16, WHITE)):
            ring(P, r - w / 2, r + w / 2, ZC - .52, 'glow', c, down=True, n=96); lathe(P, [(r - w / 2 - .07, ZC - .35), (r - w / 2 - .07, ZC - .56), (r - w / 2, ZC - .56), (r - w / 2, ZC - .52)], 'gloss', INK, n=96); lathe(P, [(r + w / 2, ZC - .52), (r + w / 2, ZC - .56), (r + w / 2 + .07, ZC - .56), (r + w / 2 + .07, ZC - .35)], 'gloss', INK, n=96)
        for i in range(24): q0, q1 = pol(P, 3.5, i * 15, ZC - .39), pol(P, 6.25, i * 15, ZC - .39); beam([q0, q1], .05, .09, 'steel', '#6A6F76')
        for i in range(12): q = pol(P, 4.85, i * 30 + 7.5, ZC - .5); tube([q, q + (0, 0, .16)], .11, 'gloss', INK, 14); tube([q - (0, 0, .004), q], .08, 'glow', WHITE, 14)
        # ribs: black steel up the rock and over, a line of light down each
        for a_ in RIBS:
            if a_ < 0: continue
            t = np.linspace(0, 1, 9); path = [pol(P, 16.55, a_, ZH)] + [pol(P, 16.55, a_, ZH + 5.4)] + [pol(P, 16.55 - 4.2 * (1 - math.cos(u * math.pi / 2)), a_, ZH + 5.4 + 1.95 * math.sin(u * math.pi / 2)) for u in t[1:]] + [pol(P, 7.3, a_, ZC - .45)]
            inw = np.array([-math.cos(math.radians(a_)), -math.sin(math.radians(a_)), 0]); d_ = np.gradient(np.array(path), axis=0); d_ /= np.linalg.norm(d_, axis=1)[:, None]; side = np.array([-inw[1], inw[0], 0]); up = np.cross(side, d_); up *= np.sign((up @ (inw - np.array([0, 0, .6]))))[:, None]
            beam(path, .30, .42, 'steel', '#2C2F34', up); beam(np.array(path) + up * .215, .11, .03, 'copper', COPPER, up); ribbon(np.array(path)[:-1] + up[:-1] * .232, .035, up[:-1], 'glow', WARM)
            f = Fr(*pol(P, 16.5, a_, ZH), a_ - 90); f.box((0, .02, .22), (.62, .66, .44), 'steel', '#25282C', ch=.03); [f.box((e * .24, -.33, .3), (.05, .03, .05), 'copper', COPPER) for e in (-1, 1)]
        # a pipe run and cable trays behind it all, over the cases
        for k, (r, z_, w, m, c) in enumerate(((16.75, 9.0, .09, 'copper', COPPER), (16.8, 9.25, .06, 'steel', STEEL), (16.7, 8.75, .05, 'paint', '#7E2F22'))): tube([pol(P, r, b, z_) for b in np.linspace(12, 168, 64)], w, m, c, 8, False)
        edges = sorted([a_ for a_ in RIBS if a_ >= 0] + [207., -9.]); 
        for a_, b_ in zip(edges, edges[1:]):
            if a_ in (-9., 171.6, 188.4) and b_ in (9.4, 188.4) or abs((a_ + b_) / 2 - 180) < 9 or abs((a_ + b_) / 2) < 9: continue
            g0, g1 = a_ + 1.6, b_ - 1.6; lathe(P, [(16.32, ZH), (16.32, ZH + .16), (16.28, ZH + .16), (16.28, ZH + .05), (15.98, ZH + .05), (15.98, ZH + .20), (15.92, ZH + .20), (15.92, ZH)], 'gloss', INK, g0, g1, 12, inside=True); ring(P, 16.0, 16.27, ZH + .06, 'glow', WASH, g0, g1, 12)
        platform(); [case(i) for i in range(8)]; armoury(); south(); pillars()
RIBS = [152.7, 134.5, 116.3, 98.6, 81.4, 63.7, 45.5, 171.6, 188.4, 27.3, 9.4, -1]

def platform():
    "a round of steel plates in the floor, and four arms that fold out of it"
    disc(P, 0, .55, ZH + .16, 'steel', '#53575D', rows=1, n=36); lathe(P, [(2.95, ZH), (2.95, ZH + .05), (2.72, ZH + .16)], 'steel', '#2A2D31', n=72); disc(P, 2.45, 2.72, ZH + .16, 'steel', '#3A3D42', rows=1, n=72)
    ring(P, 2.72, 2.76, ZH + .135, 'glow', WARM, n=72); ring(P, .55, .60, ZH + .15, 'glow', WHITE, n=36)
    for ringi, (r0, r1, n) in enumerate(((.62, 1.5, 8), (1.54, 2.42, 16))):
        for i in range(n):
            a0, a1 = (i + .02 / r0) * 360 / n, (i + 1 - .02 / r0) * 360 / n; a = np.radians(np.linspace(a0 + 1.2, a1 - 1.2, 6)); k = .8 + .3 * ((i * 7 + ringi * 3) % 5) / 5; Q = np.stack([np.stack([P[0] + r * np.cos(a), P[1] + r * np.sin(a), np.full(6, ZH + .165)], 1) for r in (r0, r1)]); sheet(Q, 'steel', rgb('#5A5F66', k), np.array([0, 0, 1.]), Q[..., :2])
            for q, w in ((Q[0], -1), (Q[1], 1)): K.grid(np.stack([q, q - (0, 0, .05)]), 'steel', rgb(CHAR))
            for r in (r0 + .09, r1 - .09):
                for b in (a[0] + .06 / r, a[-1] - .06 / r): q = np.array([P[0] + r * math.cos(b), P[1] + r * math.sin(b), ZH + .165]); tube([q, q + (0, 0, .008)], .018, 'copper', COPPER, 8)
    disc(P, .5, 2.95, ZH + .10, 'gloss', INK, rows=2, n=48, fine=.4)
    # two foot plates, lit round the edge
    for e in (-1, 1): f = Fr(P[0], P[1], ZH + .16, 90); f.box((e * .19, 0, .012), (.17, .40, .024), 'steel', STEEL, ch=.01); f.box((e * .19, 0, .004), (.20, .43, .010), 'glow', WARM, ch=.002)
    spots['stand'] = [(*P, ZH + .184)]
    for i, a in enumerate((45, 135, 225, 315)): arm(i, pol(P, 3.25, a, ZH), a + 90)
def joint(c, r, w, ax, mat='paint', col=BONE):
    ax = np.asarray(ax, float); tube([c - ax * w / 2, c + ax * w / 2], r, mat, col, 20); 
    for e in (-1, 1): tube([c + ax * e * w / 2, c + ax * e * (w / 2 + .012)], r * .72, 'copper', COPPER, 16); tube([c + ax * e * w / 2, c + ax * e * (w / 2 + .02)], r * .3, 'gloss', INK, 12)
def link(f, c, d, w0, w1, col=BONE):
    "a tapered boom from c to d, open in the middle"
    c, d = np.array(c, float), np.array(d, float); u = (d - c) / np.linalg.norm(d - c); s = f.r; t = np.cross(s, u)
    for e in (-1, 1):
        q = [c + t * w0 + s * e * .075, d + t * w1 + s * e * .06, d - t * w1 + s * e * .06, c - t * w0 + s * e * .075]; o = s * e * .02; put('paint', [[q[0] + o, q[1] + o, q[2] + o], [q[0] + o, q[2] + o, q[3] + o]], rgb(col), np.broadcast_to(s * e, (2, 3, 3))); put('paint', [[q[0] - o, q[1] - o, q[2] - o], [q[0] - o, q[2] - o, q[3] - o]], rgb(col, .7), np.broadcast_to(-s * e, (2, 3, 3)))
        for a, b in zip(q, q[1:] + q[:1]): n = np.cross(b - a, s * e); n /= np.linalg.norm(n) + 1e-9; m = (q[0] + q[2]) / 2; n *= np.sign(n @ ((a + b) / 2 - m)); put('paint', [[a - o, b - o, b + o], [a - o, b + o, a + o]], rgb(col, .9), np.broadcast_to(n, (2, 3, 3)))
    L = np.linalg.norm(d - c)
    for k in np.linspace(.2, .8, 4): m = c + (d - c) * k; tube([m - s * .07, m + s * .07], .018, 'steel', STEEL, 8)
    tube([c + u * L * .12, c + u * L * .55], .034, 'steel', '#3A3D42', 10); tube([c + u * L * .5, c + u * L * .9], .019, 'steel', '#D5D9DC', 10); tube([c + t * (w0 + .03), (c + d) / 2 + t * ((w0 + w1) / 2 + .05), d + t * (w1 + .03)], .012, 'rubber', INK, 6)
def arm(i, at, yaw):
    "base, turning column, two booms and a hand with three fingers and a driver. yaw: it looks ahead, at the platform"
    f = Fr(*at, yaw); c = f.o
    lathe(c[:2], [(.42, ZH), (.42, ZH + .10), (.36, ZH + .16), (.30, ZH + .17)], 'steel', '#2A2D31', n=28); ring(c[:2], .30, .33, ZH + .172, 'glow', WARM, n=28); [tube([pol(c, .37, k * 45, ZH + .12), pol(c, .37, k * 45, ZH + .165)], .022, 'copper', COPPER, 6) for k in range(8)]
    sh = c + np.array([0, 0, .70]); el = sh + f.f * -.55 + np.array([0, 0, 1.33]); wr = el + f.f * 1.30 + np.array([0, 0, .50]); s = f.r
    with piece(f'arm{i}.0', c):
        lathe(c[:2], [(.28, ZH + .172), (.28, ZH + .24), (.20, ZH + .34), (.17, ZH + .46), (0, ZH + .46)], 'paint', BONE, n=24); [f.box((e * .15, 0, .56), (.05, .28, .46), 'paint', BONE, ch=.02) for e in (-1, 1)]; joint(sh, .13, .36, s)
    with piece(f'arm{i}.1', sh): link(f, sh, el, .11, .075); joint(el, .095, .26, s)
    with piece(f'arm{i}.2', el): link(f, el, wr, .075, .05); joint(wr, .062, .17, s)
    with piece(f'arm{i}.3', wr):
        h = wr + f.f * .13; tube([wr, h], .05, 'steel', '#3A3D42', 14); tube([h, h + f.f * .05], .085, 'paint', BONE, 18); tube([h + f.f * .05, h + f.f * .056], .06, 'glow', WARM, 16)
        for k in range(3):
            b = k * 2.094 + .5; o = f.r * math.cos(b) + np.array([0, 0, 1.]) * math.sin(b); beam([h + f.f * .03 + o * .07, h + f.f * .12 + o * .115, h + f.f * .21 + o * .08, h + f.f * .25 + o * .035], .03, .022, 'steel', '#C9CDD0', np.stack([o] * 4))
        tube([h + f.f * .05, h + f.f * .17], .014, 'copper', COPPER, 8)
    spots.setdefault('arm', []).append((*c, math.radians(yaw)))

def case(i):
    "a round of glass with a lit back, for one suit"
    ang = CASES[i]; big = i == 3; c = pol(P, RC + (.35 if big else 0), ang); r = 1.95 if big else 1.18; h = 4.75 if big else 2.72; f = Fr(*c[:2], ZH, ang - 90); a0 = ang + 180; base = .30; top = ZH + base + h
    lathe(c, [(r + .16, ZH), (r + .16, ZH + .07), (r + .08, ZH + .10), (r + .08, ZH + base - .05), (r + .05, ZH + base)], 'gloss', INK, n=64); lathe(c, [(r + .085, ZH + .115), (r + .085, ZH + .135)], 'glow', WARM, n=64); disc(c, r - .1, r + .05, ZH + base, 'copper', COPPER, rows=1, n=48); disc(c, 0, r - .1, ZH + base, 'steel', '#2E3136', rows=3, n=48); ring(c, r - .30, r - .25, ZH + base + .002, 'glow', WHITE, n=48)
    # the back: a dark steel shell with ribs of light, and what feeds the suit
    lathe(c, [(r, ZH + base), (r, top)], 'steel', '#4B5057', ang - 78, ang + 78, 26, inside=True); lathe(c, [(r + .07, ZH + base), (r + .07, top)], 'gloss', CHAR, ang - 80, ang + 80, 26)
    for e in (-1, 1):
        for q, w, k in ((79, .05, WHITE), (50, .03, WHITE), (24, .02, WARM)): lathe(c, [(r - .012, ZH + base + .15), (r - .012, top - .15)], 'glow', k, ang + e * q - w / r * 57.3, ang + e * q + w / r * 57.3, 2, inside=True)
        p0 = pol(c, r - .02, ang + e * 88, 0); tube([p0 + (0, 0, ZH + base), p0 + (0, 0, top)], .035, 'copper', COPPER, 10)
    for k in range(5 if not big else 8): z_ = ZH + base + .3 + k * .52; lathe(c, [(r - .03, z_), (r - .03, z_ + .03)], 'steel', '#7C8289', ang - 46, ang + 46, 16, inside=True)
    for e in (-.32, .32): q = f.p(e * r * .85, r * .86, base + h * .55); tube([q, f.p(e * r * .6, r * .5, base + h * .52), f.p(e * r * .3, r * .33, base + h * .5)], .02, 'rubber', INK, 8); tube([f.p(e * r * .3, r * .33, base + h * .5), f.p(e * r * .25, r * .27, base + h * .5)], .035, 'copper', COPPER, 10)
    # the lid, with its own light, and a collar up to the rock
    lathe(c, [(r + .05, top), (r + .10, top + .04), (r + .10, top + .26), (r - .05, top + .36), (r * .55, top + .40), (0, top + .40)], 'gloss', INK, n=64); lathe(c, [(r + .102, top + .10), (r + .102, top + .13)], 'glow', WARM, n=64); disc(c, 0, r + .05, top, 'steel', '#3A3E44', up=False, rows=3, n=48); ring(c, r - .28, r - .14, top - .012, 'glow', WHITE, down=True, n=48); [tube([pol(c, r * .45, k * 120 + 30, top - .02), pol(c, r * .45, k * 120 + 30, top)], .09, 'glow', WHITE, 14) for k in range(3)]
    # the number and the name, cut through the foot
    text(f'{ORDER[i] + 1}', f, 0, -r - .165, .195, .13, 'glow', WARM); text(NAMES[i], f, 0, -r - .75, .003, .30, 'copper', COPPER, True); f.box((0, -r - .75, .0), (1.25 + .1 * len(NAMES[i]), .012, .004), 'copper', COPPER) if 0 else None
    # the glass: two doors that slide round
    g = np.radians(np.linspace(a0 - 98, a0 + 98, 29)); Q = np.stack([np.stack([c[0] + r * np.cos(g), c[1] + r * np.sin(g), np.full(29, z_)], 1) for z_ in (ZH + base, top)]); nn = np.stack([np.cos(g), np.sin(g), 0 * g], 1); K.grid(Q, 'glass', rgb('#DDEBEA'), np.stack([nn, nn]))
    for e in (-98, 0, 98): q = pol(c, r, a0 + e); tube([q + (0, 0, ZH + base), q + (0, 0, top)], .014, 'steel', STEEL, 6, False)
    spots.setdefault('case', []).append((c[0], c[1], ZH + base, math.radians(ang + 180), ORDER[i]))

def armoury():
    "the ninth bay: what the suits throw, on a lit rack, and what's left of one that didn't make it"
    f = Fr(*pol(P, 15.2, 18.4)[:2], ZH, 18.4 - 90)
    f.box((0, .75, 1.75), (2.9, .12, 3.3), 'steel', '#3A3E44', ch=.03); [f.box((e * 1.5, .5, 1.75), (.12, .62, 3.5), 'gloss', INK, ch=.03) for e in (-1, 1)]; f.box((0, .5, 3.5), (3.12, .62, .14), 'gloss', INK, ch=.03); f.box((0, .22, 3.42), (2.7, .06, .02), 'glow', WHITE, ch=.002); f.box((0, .35, .4), (2.9, .75, .8), 'gloss', INK, ch=.03); f.box((0, .35, .815), (2.94, .8, .03), 'copper', COPPER)
    for k in range(3): f.box((-.95 + k * .95, -.03, .42), (.88, .02, .66), 'steel', '#2A2D31', ch=.008); f.box((-.95 + k * .95, -.045, .66), (.4, .015, .02), 'copper', COPPER)
    # Splinters: a dozen darts in their clips
    for row in range(2):
        for k in range(8): p = f.p(-1.15 + k * .165, .62, 2.55 + row * .42); tube([p, p + (0, 0, .24), p + (0, 0, .31)], [.022, .022, .002], 'paint', BONE, 8); tube([p + (0, 0, .03), p + (0, 0, .06)], .026, 'copper', COPPER, 8); f.box((-1.15 + k * .165, .66, 2.57 + row * .42), (.05, .06, .03), 'gloss', INK)
    # the Lance: a long barrel across the rack
    tube([f.p(-1.2, .55, 1.95), f.p(.5, .55, 1.95)], .055, 'steel', '#565B61', 14); tube([f.p(.5, .55, 1.95), f.p(1.2, .55, 1.95)], .085, 'paint', BONE, 16); [tube([f.p(-1.1 + k * .28, .55, 1.95), f.p(-1.05 + k * .28, .55, 1.95)], .075, 'copper', COPPER, 14) for k in range(6)]; [f.box((e, .64, 1.86), (.06, .16, .10), 'gloss', INK) for e in (-.8, .8)]
    # flares in a tray
    for k in range(10): p = f.p(.25 + (k % 5) * .2, .3 + (k // 5) * .22, .83); tube([p, p + (0, 0, .16)], .045, 'paint', '#A8442F', 12); tube([p + (0, 0, .16), p + (0, 0, .175)], .036, 'copper', COPPER, 10)
    suitpart('Chest', f.p(-.75, .30, 1.28), f, 1.0, worn=True); suitpart('ShinR', f.p(-1.25, .28, 1.30), f, 1, worn=True)
    text('THE ONE THAT DIDN\'T', f, 0, .0, .74, .06, 'glow', WARM)

def south():
    "the wall under the deck, with the stair up to it in the middle"
    y = SOUTH; x0, x1 = P[0] - 11.6, P[0] + 11.6; W = 2.6; wall((x0, y), (P[0] - W - .12, y), ZH, ZD - .02, 'concrete', '#77736C', 1); wall((P[0] + W + .12, y), (x1, y), ZH, ZD - .02, 'concrete', '#77736C', 1)
    # the edge of the deck
    f = Fr(P[0], y, 0, 0)
    for a, b in ((x0, P[0] - W), (P[0] + W, x1)):
        m, l = (a + b) / 2, b - a; box((m, y + .10, ZD - .19), (l, .24, .40), 'steel', '#25282C', ch=.02); box((m, y + .225, ZD - .30), (l, .012, .05), 'glow', WARM, ch=.002); box((m, y + .23, ZD - .08), (l, .02, .05), 'copper', COPPER, ch=.006); balustrade((a + .05, y + .10), (b - .05, y + .10), ZD)
    n = 22; rise = (ZD - ZH) / n; go = .295
    for i in range(n - 1):
        z = ZD - rise * (i + 1); yy = y + go * i; P2 = np.array([[[P[0] - W, yy, z], [P[0] + W, yy, z]], [[P[0] - W, yy + go + .02, z], [P[0] + W, yy + go + .02, z]]]); xs = np.linspace(P[0] - W, P[0] + W, 9)
        Q = np.stack([np.stack([xs, np.full(9, q), np.full(9, z)], 1) for q in (yy - .01, yy + go)]); sheet(Q, 'floor', '#4A4D52', np.array([0, 0, 1.])); Q = np.stack([np.stack([xs, np.full(9, yy + go), np.full(9, q)], 1) for q in (z - rise, z)]); sheet(Q, 'concrete', '#5C5A56', np.array([0, 1., 0]))
        if i % 1 == 0: box((P[0], yy + go + .006, z - .035), (2 * W - .3, .012, .018), 'glow', WARM, ch=.001)
    Q = np.stack([np.stack([np.linspace(P[0] - W, P[0] + W, 9), np.full(9, y), np.full(9, q)], 1) for q in (ZD - rise, ZD)]); sheet(Q, 'concrete', '#5C5A56', np.array([0, 1., 0]))
    L = go * (n - 1)
    for e in (-1, 1):
        x = P[0] + e * (W + .06); a, b = np.array([x, y - .02, ZD]), np.array([x, y + L, ZH + rise]); beam([a - (0, 0, .30), b - (0, 0, .30)], .12, .62, 'steel', '#25282C'); beam([a + (0, 0, .02), b + (0, 0, .02)], .13, .02, 'copper', COPPER); rail(a, b)
    # tools on the wall to the left of the stair, screens to the right
    f = Fr(P[0] + W + 4.6, y + .02, ZH, 180); f.box((0, .05, 1.75), (7.6, .06, 2.1), 'steel', '#31353A', ch=.01); f.box((0, -.02, 2.86), (7.6, .14, .06), 'gloss', INK); f.box((0, -.10, 2.825), (7.4, .03, .012), 'glow', WHITE, ch=.001); rng = random.Random(4)
    for k in range(30):
        x = -3.55 + k * .245; t = k % 6
        if t == 0: f.tube([(x, .0, 1.3), (x, .0, 2.1)], .016, 'steel', '#C8CCCF', 8); f.box((x, .0, 2.14), (.10, .03, .12), 'steel', '#C8CCCF')
        elif t == 1: f.tube([(x, .0, 1.5), (x, .0, 1.75)], .03, 'paint', '#A8442F', 10); f.tube([(x, 0, 1.75), (x, 0, 2.3)], .012, 'steel', STEEL, 8)
        elif t == 2: f.box((x, .0, 1.55), (.05, .03, .4), 'timber', '#8C6238'); f.box((x, -.01, 1.83), (.18, .07, .08), 'steel', '#5A5F66')
        elif t == 3: [f.tube([(x - .05 + j * .05, 0, 2.3 - j * .13), (x - .05 + j * .05, 0, 2.0 - j * .10)], .008 + j * .003, 'steel', '#D0D4D7', 6) for j in range(3)]
        elif t == 4: a = np.linspace(0, 2 * math.pi, 15); f.tube([(x + .11 * math.cos(u), -.01, 1.95 + .11 * math.sin(u)) for u in a], .016, 'rubber', '#B58A2C' if rng.random() < .5 else INK, 6, False)
        else: f.box((x, -.02, 1.6), (.17, .10, .24), 'paint', '#D9A13A' if rng.random() < .5 else BONE, ch=.02); f.tube([(x, -.02, 1.72), (x, -.02, 1.98)], .02, 'steel', '#3A3D42', 8)
    f.box((0, -.32, .46), (7.6, .62, .88), 'gloss', INK, ch=.02); f.box((0, -.32, .92), (7.7, .70, .05), 'timber', '#7A5233', ch=.008)
    for k in range(8): f.box((-3.32 + k * .95, -.64, .46), (.89, .02, .76), 'steel', '#A33E28' if k in (2, 3, 4) else '#2F3338', ch=.008); [f.box((-3.32 + k * .95, -.66, .2 + j * .22), (.5, .02, .02), 'steel', STEEL, ch=.004) for j in range(3)]
    for k in range(9): f.box((-3.2 + k * .78 + rng.uniform(-.1, .1), -.32 + rng.uniform(-.1, .1), 1.03), (rng.uniform(.18, .42), rng.uniform(.15, .3), .17), 'paint', rng.choice((BONE, '#A8442F', '#4E565C', '#D9A13A', CHAR)), (0, 0, rng.uniform(-.4, .4)), .02)
    f = Fr(P[0] - W - 4.4, y + .05, ZH, 180)
    f.box((0, .02, 1.95), (6.6, .05, 2.7), 'gloss', INK, ch=.03)
    for k, (x, z, w, h) in enumerate(((-2.1, 2.35, 2.0, 1.15), (0, 2.35, 2.0, 1.15), (2.1, 2.35, 2.0, 1.15), (-2.1, 1.12, 2.0, 1.15), (0, 1.12, 2.0, 1.15), (2.1, 1.12, 2.0, 1.15))): screen(f, x, -.02, z, w, h, k)
def pillars():
    "the two corners where the hall meets the deck"
    for x in (P[0] - 11.75, P[0] + 11.75): box((x, SOUTH + .15, (ZH + ZC + .5) / 2), (1.15, 1.3, ZC + .5 - ZH), 'steel', '#25282C', ch=.05); e = 1 if x < P[0] else -1; box((x + e * .585, SOUTH + .15, 7.2), (.02, .05, 8.0), 'glow', WARM, ch=.001); box((x, SOUTH + .81, 7.2), (.05, .02, 8.0), 'glow', WARM, ch=.001)
def screen(f, x, y, z, w, h, k):
    "a picture in light: a drawing of the suit's workings, lines on dark"
    f.box((x, y, z), (w, .02, h), 'gloss', '#0D1013', ch=.008); g = Fr(*f.p(x, y - .014, z), math.degrees(f.a)); rng = random.Random(k + 50); L = lambda p, t=.006, c=WARM: ribbon([g.p(a, 0, b) for a, b in p], t, -g.f, 'glow', c)
    hw, hh = w / 2 - .06, h / 2 - .06
    if k % 6 == 0:
        for q in range(3): r = .42 - q * .12; a = np.linspace(0, math.tau, 41); L([(-.35 + r * math.cos(t), r * math.sin(t)) for t in a], .008 if q else .014, WARM if q else WHITE)
        for q in range(12): t = q * math.tau / 12; L([(-.35 + .18 * math.cos(t), .18 * math.sin(t)), (-.35 + .30 * math.cos(t), .30 * math.sin(t))])
        for q in range(7): L([(.25, .36 - q * .12), (.25 + rng.uniform(.2, .6), .36 - q * .12)], .03, WHITE if q == 2 else WARM)
    elif k % 6 == 1:      # the suit, front and side
        for cx in (-.5, .1):
            s = .62; body = [(-.06, .44), (.06, .44), (.075, .36), (.05, .31), (.17, .28), (.21, .20), (.23, .02), (.24, -.10), (.19, -.10), (.17, .02), (.13, .14), (.11, .0), (.13, -.16), (.12, -.30), (.13, -.44), (.04, -.44), (.045, -.26), (0, -.05)]; m = [(-a, b) for a, b in body[::-1]]
            L([(cx + a * (1.45 if cx < 0 else .8), b * 1.02) for a, b in body + m[:-1]], .008, WHITE)
        for q in range(6): L([(.52, .38 - q * .15), (.88, .38 - q * .15)], .02 if q % 2 else .035)
    elif k % 6 == 2: 
        for q in range(4): p = [(-hw + 1.88 * t / 40, .34 - q * .24 + .07 * math.sin(t * (.5 + q * .23) + q) * math.exp(-((t - 20) / 14) ** 2)) for t in range(41)]; L(p, .008, WHITE if q == 1 else WARM)
    elif k % 6 == 3:
        a = np.linspace(-2.6, 2.6, 40); L([(t / 3, .40 * math.exp(-t * t / 1.6) - .3) for t in a], .012, WHITE); [L([(t / 3, -.42), (t / 3, .40 * math.exp(-t * t / 1.6) - .32)], .004) for t in a[::3]]
    elif k % 6 == 4:
        for q in range(5): 
            for j in range(9): L([(-.8 + j * .2, .36 - q * .18), (-.8 + j * .2 + rng.uniform(.04, .17), .36 - q * .18)], .05, WARM if (q + j) % 4 else WHITE)
    else:
        for q in range(9): s = q / 8 - .5; L([(-.85, s * .9), (.85, s * .9)], .003); L([(s * 1.7, -.45), (s * 1.7, .45)], .003)
        L([(-.8 + t * .1, .3 * math.sin(t * .9) * (.4 + t / 24)) for t in range(17)], .014, WHITE)
def rail(a, b, post=1.2):
    "glass between posts, a round rail on top"
    a, b = np.array(a, float), np.array(b, float); n = max(1, int(round(np.linalg.norm(b - a) / post))); h = np.array([0, 0, .98]); tube([a + h, b + h], .025, 'copper', COPPER, 10); s = np.cross(b - a, [0, 0, 1.]); s /= np.linalg.norm(s)
    for i in range(n + 1): q = a + (b - a) * i / n; tube([q, q + h], .014, 'steel', STEEL, 8)
    for e in (1, -1): Q = np.stack([[a + (0, 0, .08) + s * e * .004, b + (0, 0, .08) + s * e * .004], [a + (0, 0, .92) + s * e * .004, b + (0, 0, .92) + s * e * .004]]); K.grid(Q, 'glass', rgb('#DDEBEA'), np.broadcast_to(s * e, Q.shape))
def balustrade(a, b, z): rail((*a, z), (*b, z), 1.5)

# ---------- the launch tunnel ----------
TX0, TX1 = P[0] - RH + .9, -45.2; TW, THI = 2.55, 4.5
def section(k=0): return [(-TW + k, 0), (-TW + k, THI * .62), (-TW * .62, THI - k), (TW * .62, THI - k), (TW - k, THI * .62), (TW - k, 0)]      # an eight-sided bore, flat floor
def tunnel():
    with zone('tunnel'):
        x = np.linspace(TX0, TX1, 33); q = section(); y0 = P[1]
        for (a, za), (b, zb) in zip(q, q[1:]):
            m = 4; ys, zs = np.linspace(a, b, m), np.linspace(za, zb, m); Q = np.stack([np.stack([np.full(m, u), y0 + ys, ZH + zs], 1) for u in x]); n = np.array([0, (zb - za), -(b - a)], float); n /= np.linalg.norm(n); c = np.array([0, (a + b) / 2, (za + zb) / 2 - 2.2]); n = -n if n @ c > 0 else n; sheet(Q, 'concrete', '#6B6863', n, fine=.6)
        flat(TX1, TX0, y0 - TW, y0 + TW, ZH, 'floor', '#33363A', fine=.8)
        for e in (-1, 1): box(((TX0 + TX1) / 2, y0 + e * 1.15, ZH + .012), (TX0 - TX1, .10, .024), 'steel', '#7C8289', ch=.006); box(((TX0 + TX1) / 2, y0 + e * (TW - .16), ZH + .03), (TX0 - TX1, .03, .012), 'glow', WARM, ch=.001); box(((TX0 + TX1) / 2, y0 + e * (TW - .08), ZH + .10), (TX0 - TX1, .16, .20), 'steel', '#25282C', ch=.02); tube([(TX0, y0 + e * (TW - .10), ZH + 1.9), (TX1, y0 + e * (TW - .10), ZH + 1.9)], .06, 'copper', COPPER, 8, False); tube([(TX0, y0 + e * (TW - .10), ZH + 2.1), (TX1, y0 + e * (TW - .10), ZH + 2.1)], .04, 'steel', STEEL, 8, False)
        for i in range(9):      # hoops, each with its line of light
            u = TX0 - .5 - i * 3.35; s = section(.05); d = (.34, 0, 0)
            for (a, za), (b, zb) in zip(s, s[1:]):
                A, B_ = np.array([u, y0 + a, ZH + za]), np.array([u, y0 + b, ZH + zb]); n = np.cross(B_ - A, [1, 0, 0]); n /= np.linalg.norm(n); c = np.array([0, y0, ZH + 2.2]) - (A + B_) / 2; c[0] = 0; n = n * np.sign(n @ c); beam([A, B_], .34, .16, 'steel', '#2A2D31', n); w = (B_ - A) / np.linalg.norm(B_ - A); ribbon([A + n * .084 + w * .05, B_ + n * .084 - w * .05], .05, n, 'glow', WHITE if i % 2 else WARM)
        for i in range(7): u = TX0 - 2 - i * 4; ribbon([(u + .5, y0 - .55, ZH + .004), (u, y0, ZH + .004), (u + .5, y0 + .55, ZH + .004)], .10, (0, 0, 1), 'glow', WARM)      # chevrons, pointing out
        # the mouth: a steel collar standing out of the cliff
        for (a, za), (b, zb) in zip(q, q[1:]):
            for u0, u1, k0, k1, m, c in ((TX1, -46.6, 0, 0, 'steel', '#3A3D42'), (-46.6, -46.75, 0, .5, 'copper', COPPER), (-46.75, -46.6, .5, .95, 'steel', '#2A2D31'), (-46.6, -41.2, .95, 1.6, 'concrete', '#8A8378')):
                g = lambda v, z_, k: np.array([0, y0 + v * (1 + k / TW), ZH + (z_ if z_ == 0 else z_ + k * (1 if z_ > THI * .9 else .3)) - (k if z_ == 0 else 0)]); Q = np.stack([[g(a, za, k0) + (u0, 0, 0), g(b, zb, k0) + (u0, 0, 0)], [g(a, za, k1) + (u1, 0, 0), g(b, zb, k1) + (u1, 0, 0)]]); mid = np.array([0, y0, ZH + 2.2]); K.grid(Q, m, rgb(c), both=True)
        box((-45.7, y0, ZH - .18), (2.0, 2 * TW + .6, .34), 'steel', '#3A3D42', ch=.03); [box((-46.62, y0 + e * (TW + .25), ZH + 2.6), (.05, .10, .8), 'glow', WARM) for e in (-1, 1)]
        spots['mouth'] = [(-46.7, y0, ZH)]; spots['tunnel'] = [(TX0, y0, ZH)]

# ---------- the cars ----------
def cars():
    with zone('cars'):
        x0, x1, y0, y1, zt = 21.6, 38.0, -75.0, -60.0, ZH + 4.4; g = lambda x, y: .8 + .4 * noise2(x * .45 + 80, y * .45 + 300, 22, 4)
        flat(x0, x1, y0, y1, ZH, 'floor', '#46494E', tint=g); flat(x0, x1, y0, y1, zt, 'concrete', '#4A4846', up=False, fine=.6); d = P[1] - 2.5 - y0; wall((x0, y1), (x0, y0), ZH, zt, 'concrete', '#6B6863', 1, holes=((y1 - P[1] - 2.5, y1 - P[1] + 2.5, ZH, ZH + 3.5),))
        def rockwall(p, q):
            p, q = np.array(p, float), np.array(q, float); L = np.linalg.norm(q - p); u = np.linspace(0, L, int(L / .35)); z = np.linspace(ZH, zt, 14); U, Z = np.meshgrid(u, z, indexing='ij'); t = (q - p) / L; n = np.array([t[1], -t[0]]); X, Y = p[0] + t[0] * U, p[1] + t[1] * U; k = rockface(X, Y, Z, 6) * .8 + .1; Q = np.stack([X + n[0] * k, Y + n[1] * k, Z], -1); sheet(Q, 'rock', rocktint(Q), None, np.stack([U, Z], -1), None, .8)
        rockwall((x0 - .6, y0 + .25), (x1 + .6, y0 + .25)); rockwall((x1 - .25, y0 - .6), (x1 - .25, y1 + .6)); rockwall((x1 + .6, y1 - .25), (x0 - .6, y1 - .25))
        # the way in from the hall
        for e in (-1, 1): wall((P[0] + RH - .9, P[1] + e * 2.5), (x0, P[1] + e * 2.5), ZH, ZH + 3.5, 'concrete', '#6B6863', -e); box((x0 + .02, P[1] + e * 2.62, ZH + 1.8), (.3, .24, 3.6), 'steel', '#25282C'); box((P[0] + RH - .75, P[1] + e * 2.62, ZH + 1.85), (.42, .24, 3.7), 'steel', '#25282C'); box((P[0] + RH - .97, P[1] + e * 2.62, ZH + 1.85), (.012, .05, 3.5), 'glow', WARM)
        flat(P[0] + RH - .9, x0, P[1] - 2.5, P[1] + 2.5, ZH, 'floor', '#3B3E43'); flat(P[0] + RH - .9, x0, P[1] - 2.5, P[1] + 2.5, ZH + 3.5, 'steel', '#3A3E44', up=False); box((P[0] + RH - .75, P[1], ZH + 3.62), (.42, 5.4, .24), 'steel', '#25282C'); box((x0 + .02, P[1], ZH + 3.62), (.3, 5.4, .24), 'steel', '#25282C'); text('CARS', Fr(P[0] + RH - .97, P[1], ZH, -90), 0, -.01, 3.62, .17, 'glow', WARM)
        # six-sided lamps
        for i in range(-3, 4):
            for j in range(-3, 4):
                cx, cy = 29.8 + i * 2.35 + (j % 2) * 1.175, -67.5 + j * 2.03
                if not (x0 + 1.3 < cx < x1 - 1.3 and y0 + 1.2 < cy < y1 - 1.2): continue
                h = [pol((cx, cy), 1.12, 30 + k * 60, zt - .07) for k in range(7)]
                for a, b in zip(h, h[1:]): beam([a, b], .10, .06, 'gloss', INK); ribbon([a - (0, 0, .032), b - (0, 0, .032)], .055, (0, 0, -1), 'glow', WHITE)
        # turning rounds
        for k, (cx, cy, yaw) in enumerate(((26.0, -71.2, 38), (33.6, -67.5, 90), (26.0, -63.8, 142))):
            c = (cx, cy); lathe(c, [(2.75, ZH), (2.75, ZH + .10), (2.6, ZH + .14)], 'gloss', INK, n=64); ring(c, 2.5, 2.6, ZH + .13, 'glow', WARM, n=64); disc(c, 0, 2.5, ZH + .14, 'steel', '#5A5F66', rows=4, n=64); [ring(c, r, r + .025, ZH + .1415, 'copper', COPPER, n=64) for r in (.8, 1.65)]; spots.setdefault('car', []).append((*c, ZH + .14, math.radians(yaw)))
        f = Fr(29.8, y0 + .75, ZH, 180); [tyrestack(f.p(-6.2 + k * .85, .05, 0), 4 - k % 2) for k in range(4)]; toolchest(f, 3.6, .1); toolchest(f, 5.3, .1); lift(Fr(35.2, -61.4, ZH, 0))
def tyrestack(at, n):
    for i in range(n): c = at + np.array([.01 * (i % 2), .012 * (i % 3), .12 + i * .24]); lathe(c[:2], [(.20, c[2] - .10), (.30, c[2] - .115), (.33, c[2] - .07), (.335, c[2] + .07), (.30, c[2] + .115), (.20, c[2] + .10)], 'rubber', '#1D1E20', n=28); lathe(c[:2], [(.20, c[2] + .10), (.20, c[2] - .10)], 'steel', STEEL, n=24)
def toolchest(f, x, y, col='#A33E28'):
    f.box((x, y, .62), (1.5, .6, 1.0), 'paint', col, ch=.02); f.box((x, y, 1.15), (1.54, .64, .05), 'rubber', INK); [f.box((x, y - .31, .24 + k * .17), (1.42, .02, .15), 'paint', rgb(col, .92), ch=.008) for k in range(5)]; [f.box((x, y - .33, .29 + k * .17), (1.3, .02, .02), 'steel', '#D5D9DC', ch=.004) for k in range(5)]
    for a in (-.6, .6): 
        for b in (-.2, .2): f.tube([(x + a - .025, y + b, .06), (x + a + .025, y + b, .06)], .06, 'rubber', INK, 12)
def lift(f):
    "an engine on a stand, half apart"
    f.box((0, 0, .08), (1.0, .08, .08), 'paint', '#D9A13A'); f.box((0, .45, .08), (.08, .95, .08), 'paint', '#D9A13A'); f.box((0, .02, .55), (.09, .09, .95), 'paint', '#D9A13A'); c = f.p(0, .42, 1.02)
    f.box((0, .42, .98), (.42, .62, .30), 'steel', '#5D6268', ch=.03); f.box((0, .42, .78), (.34, .56, .16), 'gloss', INK, ch=.03)
    for e in (-1, 1):
        f.box((e * .22, .42, 1.19), (.20, .60, .15), 'steel', '#8A9096', (0, e * .75, 0), .02); f.box((e * .29, .42, 1.27), (.17, .56, .07), 'paint', '#A33E28', (0, e * .75, 0), .02)
        for k in range(4): y = .20 + k * .145; f.tube([(e * .30, y, 1.10), (e * .43, y, 1.06), (e * .47, y + .02, .92), (e * .46, .5 + (k - 1.5) * .03, .74)], .026, 'copper', '#C9A07A', 8); f.tube([(e * .10, y, 1.14), (e * .06, y, 1.38)], .036, 'steel', '#D5D9DC', 12); f.tube([(e * .06, y, 1.38), (e * .055, y, 1.43)], .048, 'gloss', INK, 12)
    f.tube([(0, .08, .98), (0, .05, .98)], .11, 'steel', '#3A3D42', 20)

# ---------- the deck ----------
def deck():
    with zone('deck'):
        g = lambda x, y: .84 + .32 * noise2(x * .5 + 100, y * .5 + 260, 23, 4); s = STAIR
        flat(-7.5, 15.6, -93, SOUTH, ZD, 'floor', '#6E6C68', tint=g); disc(R, 0, 16.75, ZD, 'floor', '#6E6C68', a0=180, a1=360, n=72, rows=28, tint=g)
        flat(-7.5, 15.6, -93, SOUTH + .1, ZT - .63, 'paint', '#D8D2C6', up=False, fine=.6)
        a = np.radians(np.r_[np.linspace(180, s['a1'] - .6, 42), np.linspace(s['a1'] - .6, s['a0'], 17)[1:], 356, 360]); r_ = np.r_[np.linspace(0, s['r0'] - .12, 13), np.linspace(s['r0'] - .12, s['r1'] + .12, 5)[1:], np.linspace(s['r1'] + .12, 16.72, 8)[1:]]; A, Rr = np.meshgrid(a, r_, indexing='ij'); Q = np.stack([R[0] + Rr * np.cos(A), R[1] + Rr * np.sin(A), np.full(A.shape, ZT - .63)], -1); am, rm = (A[1:, 1:] + A[:-1, :-1]) / 2, (Rr[1:, 1:] + Rr[:-1, :-1]) / 2
        sheet(Q, 'paint', '#D8D2C6', np.array([0, 0, -1.]), Q[..., :2], ~((am > math.radians(s['a1'] - .6)) & (am < math.radians(s['a0'])) & (rm > s['r0'] - .12) & (rm < s['r1'] + .12)), .6)
        box((P[0], SOUTH + .02, ZT - .95), (2 * 11.7, .34, 1.0), 'steel', '#25282C', ch=.03); box((P[0], SOUTH - .16, ZT - 1.40), (2 * 11.6, .02, .04), 'glow', WARM, ch=.001); box((P[0], SOUTH + .20, ZT - 1.40), (2 * 11.6, .02, .05), 'copper', COPPER)
        edge = lambda p, q, **k: wall(p, q, ZD, ZT - .6, 'concrete', '#A39D92', **k)
        edge((-7.5, SOUTH), (-7.5, -93.), side=1); edge((-7.5, -93.), (-12.7, -93.), side=1); edge((15.6, SOUTH), (15.6, -96.), side=-1); q = pol(R, 16.7, 339); edge((15.6, -96.), (q[0], q[1]), side=-1); wall((15.7, -93), (21, -98.9), ZD - .2, ZT - .5, 'concrete', '#5C5A56', 1, fine=.3)      # and its back, seen through the glass from outside
        # lamps let into the ceiling, running out toward the sea
        for i in range(15):
            a = 186 + i * 10.6
            if a > 300: continue
            p, s = pol(R, 5.2, a, ZT - .66), pol(R, 15.6, a, ZT - .66); beam([p, s], .16, .06, 'gloss', INK); ribbon([p - (0, 0, .032), s - (0, 0, .032)], .07, (0, 0, -1), 'glow', COOL)
        for x in (-4.5, -1.2, 9.2, 12.5): p, s = np.array([x, SOUTH + .6, ZT - .66]) - (0, 1.5, 0), np.array([x, -92.0, ZT - .66]); beam([p, s], .16, .06, 'gloss', INK); ribbon([p - (0, 0, .032), s - (0, 0, .032)], .07, (0, 0, -1), 'glow', COOL)
        stair(); table(); extras()
        bench(Fr(*pol(R, 12.9, 214)[:2], ZD, 214 - 270 + 180), 0); bench(Fr(*pol(R, 12.9, 246)[:2], ZD, 246 - 270 + 180), 1); bench(Fr(*pol(R, 12.9, 278)[:2], ZD, 278 - 270 + 180), 2); lounge(); shelves()
        # columns, round and plain
        for x, y in ((-5.2, -88.5), (13.2, -88.5), (-5.2, -96.5)): lathe((x, y), [(.34, ZD), (.34, ZT - .63)], 'concrete', '#B9B3A8', n=28); lathe((x, y), [(.36, ZD), (.36, ZD + .12)], 'copper', COPPER, n=28); lathe((x, y), [(.352, ZD + 2.35), (.352, ZD + 2.40)], 'glow', WARM, n=28)
def extras():
    "the things that make it a workshop: a crane rail, a wind ring, half a suit on a stand, plans on the wall, crates"
    c = (R[0] - .5, R[1] - 4.6)
    for r_ in (2.6, 5.4): ring(c, r_, r_ + .05, ZD + .004, 'copper', COPPER, n=72)
    for k in range(12): a = k * 30 + 15; p, q = pol(c, 2.65, a, ZD + .004), pol(c, 5.4, a, ZD + .004); ribbon([p, q], .02, (0, 0, 1), 'steel', '#6A6F76')
    # the crane: a curved rail under the ceiling, a hook, and a chest plate hanging from it
    b = np.linspace(196, 300, 40); beam([pol(R, 9.0, a, ZT - .86) for a in b], .12, .20, 'paint', '#D9A13A'); [tube([pol(R, 9.0, a, ZT - .76), pol(R, 9.0, a, ZT - .62)], .03, 'steel', INK, 8) for a in b[::5]]
    for a, n_, z_ in ((262, 'Chest', 1.75), (232, 'BladeR2', 1.95)): h = pol(R, 9.0, a, 0); box((h[0], h[1], ZT - 1.03), (.34, .24, .16), 'gloss', INK, (0, 0, math.radians(a)), .02); [tube([h + (e * .03, 0, ZT - 1.1), h + (e * .03, 0, ZD + z_ + .28)], .006, 'steel', STEEL, 5) for e in (-1, 1)]; tube([h + (0, 0, ZD + z_ + .32), h + (0, 0, ZD + z_ + .22)], .045, 'copper', COPPER, 10); suitpart(n_, h + (0, 0, ZD + z_), Fr(h[0], h[1], ZD, a + 90), 1)
    # the wind ring: a fan as tall as you are, and the grid you stand on
    f = Fr(-3.6, -99.2, ZD, 118); w = np.linspace(0, math.tau, 41); f.tube([(1.15 * math.cos(t), 0, 1.42 + 1.15 * math.sin(t)) for t in w], .11, 'paint', BONE, 14, False); f.tube([(1.02 * math.cos(t), -.10, 1.42 + 1.02 * math.sin(t)) for t in w], .016, 'glow', WARM, 6, False); f.tube([(0, .12, 1.42), (0, -.16, 1.42), (0, -.24, 1.42)], [.20, .20, .05], 'paint', BONE, 20)
    for k in range(9): t = k * math.tau / 9; d = np.array([math.cos(t), math.sin(t)]); e = np.array([-d[1], d[0]]); q = lambda u, v, y: f.p(d[0] * u + e[0] * v, y, 1.42 + d[1] * u + e[1] * v); K.grid(np.array([[q(.18, -.07, .05), q(.6, -.13, .06), q(1.02, -.12, .05)], [q(.18, .07, -.05), q(.6, .13, -.02), q(1.02, .15, .01)]]), 'steel', rgb('#3A3D42'), both=True)
    for r_ in (.4, .7, .95): f.tube([(r_ * math.cos(t), -.19, 1.42 + r_ * math.sin(t)) for t in w], .006, 'steel', STEEL, 5, False)
    [f.box((e * .75, 0, .22), (.12, .9, .10), 'steel', '#25282C') for e in (-1, 1)]; [f.box((e * .75, 0, .10), (.10, .10, .2), 'steel', '#25282C') for e in (-1, 1)]; f.box((0, 0, .28), (1.6, .22, .16), 'steel', '#25282C')
    # a stand with the top half of a suit on it, opened up
    f = Fr(9.6, -99.0, ZD, 200); lathe(f.o[:2], [(.42, ZD), (.42, ZD + .05), (.06, ZD + .09), (.05, ZD + .95)], 'steel', '#3A3D42', n=28); suitpart('Hips', f.p(0, 0, 1.02), f); suitpart('Chest', f.p(0, 0, 1.38), f); [suitpart(n_, f.p(e * x, .0, z_), f) for e, sd in ((-1, 'L'), (1, 'R')) for n_, x, z_ in (('Shoulder' + sd, .29, 1.52), ('UpperArm' + sd, .33, 1.36))]; [f.tube([(e * .1, .12, 1.3), (e * .3, .34, 1.05), (e * .55, .30, .5), (e * .8, .2, .02)], .014, 'rubber', INK if e < 0 else '#7E2F22', 6, False) for e in (-1, 1)]
    f.box((1.0, .25, .45), (.62, .5, .9), 'paint', '#4E565C', ch=.03); f.box((1.0, -.01, .72), (.5, .02, .28), 'gloss', '#0D1013'); [ribbon([f.p(.80 + k * .045, -.025, .62), f.p(.80 + k * .045, -.025, .62 + .04 + .13 * ((k * 5) % 7) / 7)], .025, -f.f, 'glow', WARM) for k in range(10)]; [f.tube([(.8 + k * .13, -.015, .45), (.8 + k * .13, -.045, .45)], .03, 'copper', COPPER, 12) for k in range(4)]
    # plans on the wall by the shelves, and crates that came in the night
    f = Fr(-7.36, -90.9, ZD, 90); f.box((0, -.03, 1.7), (2.2, .04, 1.5), 'timber', '#8C6238', ch=.01); rng = random.Random(12)
    for k in range(8): x, z_ = -.78 + (k % 4) * .52, 2.05 - (k // 4) * .68; yy = -.056 - .002 * (k % 3); f.box((x, yy, z_), (.44, .003, .56), 'paint', '#E9E2D0' if k % 3 else '#2C4A66', (0, rng.uniform(-.06, .06), 0), .0005); g = Fr(*f.p(x, yy - .004, z_), 90); [ribbon([g.p(-.16, 0, .2 - j * .08), g.p(-.16 + rng.uniform(.1, .32), 0, .2 - j * .08 + rng.uniform(-.03, .03))], .008, -g.f, 'paint', '#3A3D42' if k % 3 else '#D8E4EC') for j in range(6)]
    for x, y, z_, s_, a in ((13.9, -91.6, 0, 1.0, .1), (12.75, -91.8, 0, .85, -.2), (13.8, -91.6, 1.0, .7, .35)): box((x, y, ZD + z_ + s_ / 2), (s_, s_, s_), 'timber', '#A07A4C', (0, 0, a), .01); [box((x, y, ZD + z_ + s_ * h), (s_ + .05, s_ + .05, .09), 'timber', '#8C6238', (0, 0, a), .008) for h in (.08, .5, .92)]
    tyrestack(np.array([14.7, -93.6, ZD]), 3); toolchest(Fr(14.9, -89.2, ZD, -90), 0, 0)
def in_stair(x, y, m=0):
    s = STAIR; x, y = np.asarray(x, float), np.asarray(y, float); r = np.hypot(x - R[0], y - R[1]); a = np.degrees(np.arctan2(y - R[1], x - R[0])) % 360; return (r > s['r0'] - m) & (r < s['r1'] + m) & (a > s['a1'] - m * 5) & (a < s['a0'] + m * 5)
def stair():
    "28 steps round the edge of the living room and down"
    s = STAIR; n = s['n']; rise = (ZT - ZD) / n; da = (s['a0'] - s['a1']) / n; r0, r1 = s['r0'], s['r1']
    for i in range(n - 1):
        z = ZT - rise * (i + 1); a0 = s['a0'] - da * i; a1 = a0 - da; a = np.linspace(a0 + .15, a1, 3)
        Q = np.stack([[pol(R, r, b, z) for r in np.linspace(r0, r1, 5)] for b in a]); sheet(Q, 'timber', '#9C7048', np.array([0, 0, 1.])); sheet(Q - (0, 0, .07), 'timber', '#7A5233', np.array([0, 0, -1.]), fine=.4); K.grid(np.stack([Q[-1], Q[-1] - (0, 0, .07)]), 'timber', rgb('#8C6238')); K.grid(np.stack([Q[0], Q[0] - (0, 0, .07)]), 'timber', rgb('#8C6238'))
        q = (Q[-1] - (0, 0, .045)); t = np.array([math.sin(math.radians(a1)), -math.cos(math.radians(a1)), 0]); ribbon([q[0] * .92 + q[-1] * .08 + t * .004, q[0] * .08 + q[-1] * .92 + t * .004], .02, t, 'glow', WARM)
    b = np.linspace(s['a0'] + .5, s['a1'] - .2, 40); zz = lambda a_: ZT - (s['a0'] - a_) / da * rise
    for r, e in ((r0 - .05, -1), (r1 + .05, 1)): p = np.array([pol(R, r, a_, min(ZT - .04, zz(a_)) - .16) for a_ in b]); beam(p, .08, .34, 'steel', '#2C2F34'); hand = np.array([pol(R, r, a_, min(ZT, zz(a_)) + .92) for a_ in b]); tube(hand, .025, 'copper', COPPER, 10); [tube([hand[k] - (0, 0, 1.0), hand[k]], .013, 'steel', STEEL, 6, False) for k in range(0, 40, 4)]; w = [pol((0, 0), 1, a_)[:3] * e for a_ in b]; Q = np.stack([hand - (0, 0, .06), hand - (0, 0, .92)]); K.grid(Q, 'glass', rgb('#DDEBEA'), np.stack([w, w])); K.grid(Q, 'glass', rgb('#DDEBEA'), -np.stack([w, w]))
    # the hole in the living room's floor: its sides, a copper lip, and glass round it
    zb = ZT - .64; a = np.linspace(s['a1'] - .6, s['a0'], 34)
    for r, e in ((r0 - .12, 1), (r1 + .12, -1)): Q = np.stack([[pol(R, r, b_, z_) for b_ in a] for z_ in (zb, ZT)]); n_ = np.stack([pol((0, 0), 1, b_) * e for b_ in a]); K.grid(Q, 'paint', rgb('#D8D2C6'), np.stack([n_, n_])); lip = np.array([pol(R, r - e * .04, b_, ZT + .01) for b_ in a]); beam(lip, .09, .03, 'copper', COPPER); up = lip + (0, 0, 1.0); tube(up, .025, 'copper', COPPER, 10); [tube([lip[k], up[k]], .014, 'steel', STEEL, 6, False) for k in range(0, 34, 3)]; Q = np.stack([up - (0, 0, .06), lip + (0, 0, .05)]); K.grid(Q, 'glass', rgb('#DDEBEA'), np.stack([n_, n_])); K.grid(Q, 'glass', rgb('#DDEBEA'), -np.stack([n_, n_]))
    e0 = s['a1'] - .6; p, q = pol(R, r0 - .12, e0), pol(R, r1 + .12, e0); t = np.array([-math.sin(math.radians(e0)), math.cos(math.radians(e0)), 0]); K.grid(np.stack([[p + (0, 0, zb), q + (0, 0, zb)], [p + (0, 0, ZT), q + (0, 0, ZT)]]), 'paint', rgb('#D8D2C6'), np.broadcast_to(t, (2, 2, 3))); beam([p + (0, 0, ZT + .01), q + (0, 0, ZT + .01)], .09, .03, 'copper', COPPER); rail(p + (0, 0, ZT), q + (0, 0, ZT))
def table():
    "the round table light stands over"
    c = (R[0] - .5, R[1] - 4.6); lathe(c, [(.55, ZD), (.62, ZD + .06), (.42, ZD + .14), (.38, ZD + .55), (1.15, ZD + .80), (1.45, ZD + .84), (1.45, ZD + .92), (1.38, ZD + .95)], 'gloss', INK, n=56); ring(c, 1.12, 1.38, ZD + .95, 'steel', '#3A3E44', n=56); lathe(c, [(1.452, ZD + .87), (1.452, ZD + .89)], 'glow', WARM, n=56); ring(c, .0, .2, ZD + .93, 'glow', WHITE, n=24); ring(c, .2, 1.05, ZD + .925, 'gloss', INK, n=56); ring(c, 1.05, 1.12, ZD + .945, 'glow', WARM, n=56); [ring(c, r, r + .008, ZD + .93, 'glow', WARM, n=56) for r in (.45, .7, .95)]
    for k in range(4): p = pol(c, 1.26, 45 + 90 * k, ZD + .955); f = Fr(*p, 45 + 90 * k + 90); f.box((0, 0, .004), (.34, .16, .008), 'gloss', '#0D1013', ch=.002); [f.box((-.12 + j * .06, 0, .01), (.04, .05, .003), 'glow', WARM if j % 2 else WHITE, ch=.0005) for j in range(5)]
    spots['table'] = [(*c, ZD + .95)]
SUIT = {}
def suitload():
    "the real suit's own pieces, colored from its painted sheet"
    import bpy; from PIL import Image
    here = os.path.join(HERE, '../../../Unity/PocketPetWorld/Assets/Resources/'); 
    def find(p, t): return p if os.path.exists(p) else t
    bpy.ops.import_scene.fbx(filepath=find(here + 'Packs/Suit/bl-saltfire.fbx', '/tmp/bl-saltfire.fbx')); im = {w: np.asarray(Image.open(find(here + f'PocketPet/Suit/{n}.png', f'/tmp/{n}.png')).convert('RGB')) / 255. for w, n in ((False, 'saltfire'), (True, 'saltfire-worn'))}
    for o in list(bpy.data.objects):
        if o.type == 'MESH' and o.name != 't':
            m = o.data; m.calc_loop_triangles(); M = np.array(o.matrix_world); v = np.array([q.co[:] for q in m.vertices]) @ M[:3, :3].T + M[:3, 3]; li = np.array([t.loops[:] for t in m.loop_triangles]); vi = np.array([t.vertices[:] for t in m.loop_triangles]); uv = np.array([q.uv[:] for q in m.uv_layers[0].data])[li]; nn = np.array([q.vector[:] for q in m.corner_normals])[li] @ np.linalg.inv(M[:3, :3]); nn /= np.linalg.norm(nn, axis=2)[..., None]; mi = np.array([m.materials[t.material_index].name.split('.')[0] for t in m.loop_triangles]); SUIT[o.name] = (v[vi], nn, uv, mi, M[:3, 3])
        bpy.data.objects.remove(o)
    SUIT['im'] = im
def suitpart(name, at, f, k=1.0, turn=(0, 0, 0), worn=False):
    "one piece of the Saltfire, its middle here, its front toward you"
    if not SUIT: suitload()
    t, n, uv, mi, _ = SUIT[name]; c = (t.reshape(-1, 3).max(0) + t.reshape(-1, 3).min(0)) / 2; Q = rot(0, 0, f.a) @ rot(*turn); p = (t - c) * k @ Q.T + at; n = n @ Q.T; im = SUIT['im'][worn]; s = im.shape[0]; col = im[np.clip(((1 - uv[..., 1]) * s).astype(int), 0, s - 1), np.clip((uv[..., 0] * s).astype(int), 0, s - 1)]
    for m in np.unique(mi):
        q = mi == m
        if m in ('Glow', 'Hot'): put('gloss' if worn else 'glow', p[q], rgb(INK if worn else WARM), n[q])
        elif m == 'Visor': put('gloss', p[q], rgb('#0C0D0F'), n[q])
        else: put('steel' if m == 'Metal' else 'paint', p[q], col[q], n[q])
def bench(f, k):
    "a heavy bench, its back to the glass, and what's being worked on"
    W_ = 3.3; f.box((0, 0, .90), (W_, .95, .07), 'timber' if k != 1 else 'steel', '#7A5233' if k != 1 else '#6A6F76', ch=.012); f.box((0, -.478, .90), (W_, .012, .035), 'copper', COPPER, ch=.002)
    for e in (-1, 1): [f.box((e * (W_ / 2 - .1), y, .43), (.09, .09, .87), 'steel', '#25282C') for y in (-.38, .38)]; f.box((e * (W_ / 2 - .1), 0, .16), (.06, .7, .06), 'steel', '#25282C')
    f.box((0, .1, .18), (W_ - .3, .62, .03), 'steel', '#4A4E54'); rng = random.Random(k); f.box((.95 if k != 1 else -.95, -.05, .60), (1.05, .74, .5), 'gloss', INK, ch=.015); [f.box((.95 if k != 1 else -.95, -.43, .42 + j * .17), (.98, .02, .15), 'steel', '#2F3338', ch=.006) for j in range(3)]; [f.box((.95 if k != 1 else -.95, -.445, .46 + j * .17), (.45, .015, .015), 'copper', COPPER, ch=.003) for j in range(3)]
    for j in range(4): f.box((-1.1 + j * .42, .1, .31), (rng.uniform(.25, .38), .4, .22), 'paint', rng.choice((BONE, '#4E565C', '#A8442F', '#D9A13A')), (0, 0, rng.uniform(-.1, .1)), .02) if k != 1 else None
    # a lamp on a jointed arm
    s = -1 if k != 1 else 1; b = [(s * 1.45, .34, .93), (s * 1.45, .34, 1.05), (s * 1.30, .30, 1.45), (s * .95, .08, 1.62)]; f.tube(b[:2], .05, 'gloss', INK, 14); f.tube(b[1:], .012, 'steel', STEEL, 8); f.tube([(b[3][0], b[3][1], 1.63), (b[3][0] - s * .06, b[3][1] - .03, 1.56)], [.03, .10], 'gloss', INK, 16); f.tube([(b[3][0] - s * .058, b[3][1] - .029, 1.562), (b[3][0] - s * .060, b[3][1] - .03, 1.560)], .088, 'glow', COOL, 14)
    # two screens on a pole, seen from where you stand
    for j, (x, yaw) in enumerate(((.30, 0), (1.12, -.35))):
        x = x if k != 1 else -x; yaw = yaw if k != 1 else -yaw; p = f.p(x, .30, 1.48); g = Fr(*p, math.degrees(f.a + yaw)); f.tube([(x, .38, .93), (x, .36, 1.4)], .018, 'steel', STEEL, 8); g.box((0, .035, 0), (.78, .03, .46), 'gloss', INK, ch=.012); screen_small(g, k * 2 + j)
    f.box((.35 if k != 1 else -.35, -.12, .945), (.42, .15, .02), 'gloss', INK, ch=.005); [f.box(((.35 if k != 1 else -.35) - .17 + (q % 9) * .043, -.155 + (q // 9) * .05, .958), (.034, .036, .008), 'paint', '#4E565C', ch=.003) for q in range(27)]
    # the job
    v = -.55 if k != 1 else .55
    if k == 0: f.box((v, .0, .955), (.34, .3, .04), 'gloss', INK); f.tube([(v, .05, .97), (v, .05, 1.10)], .03, 'steel', STEEL, 10); suitpart('Head', f.p(v, .0, 1.30), f); 
    elif k == 1: suitpart('ForeArmL', f.p(v, .0, 1.03), f, 1, (math.pi / 2, 0, 1.2)); suitpart('ForeArmR', f.p(v + .55, .1, 1.03), f, 1, (math.pi / 2, 0, 1.75))
    else: [f.box((v, .05, .95 + q * .0), (.5, .4, .03), 'gloss', INK) for q in (0,)]; suitpart('FootR', f.p(v - .15, .0, 1.05), f, 1, (0, 0, .5)); suitpart('ShinR', f.p(v + .25, .05, 1.22), f, 1, (0, 0, -.3)); suitpart('BladeL3', f.p(v - .9, .1, .98), f, .8, (math.pi / 2, 0, 1.3))
    # a vise, a spool of wire, drivers, bolts
    x = -1.35 if k != 1 else 1.2; f.box((x, -.36, .99), (.14, .20, .10), 'steel', '#4E565C', ch=.015); f.box((x, -.48, 1.03), (.16, .05, .12), 'steel', '#8A9096'); f.box((x, -.41, 1.06), (.16, .04, .08), 'steel', '#8A9096'); f.tube([(x, -.50, 1.0), (x, -.62, 1.0)], .014, 'steel', STEEL, 8); f.tube([(x - .09, -.61, 1.0), (x + .09, -.61, 1.0)], .008, 'steel', STEEL, 6)
    for j in range(5): a = rng.uniform(0, 3); x, y = rng.uniform(-1.0, 1.2), rng.uniform(-.38, -.25); d = np.array([math.cos(a), math.sin(a)]) * .11; f.tube([(x - d[0], y - d[1] * .3, .945), (x, y, .945)], .014, 'paint', rng.choice(('#A8442F', '#D9A13A')), 8); f.tube([(x, y, .945), (x + d[0], y + d[1] * .3, .945)], .005, 'steel', '#D5D9DC', 6)
    for j in range(16): x, y = rng.uniform(-1.4, 1.4), rng.uniform(-.40, .1); f.tube([(x, y, .935), (x, y, .947)], rng.uniform(.007, .013), 'copper' if j % 3 else 'steel', COPPER if j % 3 else STEEL, 6)
    # a stool
    p = f.p(.2, -1.05, 0); lathe(p[:2], [(0, ZD + .64), (.17, ZD + .64), (.19, ZD + .61), (.17, ZD + .57)], 'rubber', '#5A3A28', n=24); lathe(p[:2], [(.26, ZD), (.26, ZD + .02), (.04, ZD + .05), (.03, ZD + .57)], 'steel', STEEL, n=20)
    spots.setdefault('bench', []).append((*f.p(0, -.95, 0), f.a))
def screen_small(g, k):
    rng = random.Random(k + 9); L = lambda p, t=.004, c=WARM: ribbon([g.p(a, .018, b) for a, b in p], t, -g.f, 'glow', c); L([(-.35, .19), (-.1, .19)], .02, WHITE)
    if k % 2: a = np.linspace(0, math.tau, 25); [L([(-.12 + r * math.cos(t), -.03 + r * math.sin(t)) for t in a], .005, WHITE if r == .15 else WARM) for r in (.05, .1, .15)]; [L([(.14, .1 - q * .055), (.14 + rng.uniform(.06, .2), .1 - q * .055)], .014) for q in range(6)]
    else: [L([(-.34 + t * .028, .06 - q * .11 + .035 * math.sin(t * (.7 + q * .4))) for t in range(25)], .005, WHITE if q == 1 else WARM) for q in range(3)]
def lounge():
    "somewhere to sleep when it's going well"
    f = Fr(11.4, -84.6, ZD, 0); lea = '#5A3A28'; f.box((0, 0, .23), (2.5, .92, .24), 'rubber', lea, ch=.06); f.box((0, .40, .58), (2.5, .24, .52), 'rubber', lea, (-.12, 0, 0), .09); [f.box((e * 1.17, -.02, .47), (.24, .94, .34), 'rubber', lea, ch=.09) for e in (-1, 1)]; [f.box((e * .52, -.06, .42), (1.0, .76, .18), 'rubber', '#6A4632', (0, 0, e * .02), .06) for e in (-1, 1)]; f.box((-.75, .12, .64), (.46, .16, .42), 'rubber', '#A8442F', (-.35, .1, .2), .07); [f.box((a, b, .055), (.07, .07, .11), 'copper', COPPER) for a in (-1.1, 1.1) for b in (-.36, .36)]
    f.box((0, -1.5, .30), (1.15, .62, .05), 'timber', '#8C6238', ch=.01); [f.box((a, -1.5 + b, .14), (.06, .06, .28), 'steel', '#25282C') for a in (-.5, .5) for b in (-.24, .24)]; f.box((.18, -1.45, .345), (.36, .36, .04), 'paint', '#C9B79A', (0, 0, .3), .004); f.tube([(-.3, -1.6, .325), (-.3, -1.6, .42)], .04, 'paint', BONE, 14); f.tube([(-.3, -1.6, .421), (-.3, -1.6, .422)], .034, 'gloss', '#2A1A10', 12)
    flat(9.5, 13.3, -87.4, -84.0, ZD + .012, 'rubber', '#7A3A2A', tint=lambda x, y: .75 + .5 * ((np.floor(x * 2.5) + np.floor(y * 2.5)) % 2), step=.2)
    # a turntable cabinet and speakers, and the guitar nobody has time for
    g = Fr(15.25, -86.6, ZD, -90); g.box((0, 0, .36), (1.5, .44, .5), 'timber', '#6B452A', ch=.015); g.box((0, 0, .635), (.5, .38, .05), 'gloss', INK); q = g.p(-.03, 0, 0); lathe(q[:2], [(.16, ZD + .66), (.16, ZD + .672), (0, ZD + .672)], 'gloss', INK, n=28); lathe(q[:2], [(.05, ZD + .674), (0, ZD + .674)], 'paint', '#A8442F', n=16)
    for e in (-1, 1): g.box((e * 1.0, 0, .52), (.36, .36, 1.04), 'timber', '#6B452A', ch=.015); g.box((e * 1.0, -.185, .52), (.31, .01, .98), 'gloss', INK, ch=.003); [g.tube([(e * 1.0, -.19, z), (e * 1.0, -.20, z)], r, 'rubber', '#3A3D42', 20) for z, r in ((.36, .12), (.66, .09), (.86, .045))]
def shelves():
    "on the west wall: parts in boxes, spare helmets"
    f = Fr(-7.42, -87.3, ZD, 90); [f.box((0, -.2, z), (4.2, .42, .035), 'timber', '#7A5233', ch=.006) for z in (.5, 1.1, 1.7, 2.3)]; [f.box((x, -.2, 1.25), (.05, .42, 2.5), 'steel', '#25282C') for x in (-2.1, -.7, .7, 2.1)]; [f.box((0, -.39, z - .025), (4.1, .015, .012), 'glow', WARM, ch=.001) for z in (1.1, 1.7, 2.3)]; rng = random.Random(8)
    for z in (.52, 1.12, 1.72):
        for k in range(9):
            x = -1.85 + k * .46
            if z > 1.7 and k in (1, 4, 7): suitpart('Head', f.p(x, -.2, z + .16), f, .8, (0, 0, .2 * (k - 4) / 3), worn=k == 4); continue
            f.box((x, -.2, z + .13), (rng.uniform(.28, .4), .32, rng.uniform(.18, .3)), 'paint', rng.choice((BONE, '#4E565C', '#4E565C', '#A8442F', '#D9A13A', CHAR)), ch=.02); f.box((x, -.375, z + .12), (.12, .01, .05), 'paint', '#EDE8DC', ch=.002)
def ghosts():
    "the shapes of the suits to come, drawn in light where they'll stand. Each its own build"
    if not SUIT: suitload()
    import bpy
    bpy.ops.import_scene.fbx(filepath='/tmp/bl-mule.fbx' if os.path.exists('/tmp/bl-mule.fbx') else os.path.join(HERE, '../../../Unity/PocketPetWorld/Assets/Resources/Packs/Suit/bl-mule.fbx')); mule = []
    for o in list(bpy.data.objects):
        if o.type == 'MESH': o.data.calc_loop_triangles(); M = np.array(o.matrix_world); v = np.array([q.co[:] for q in o.data.vertices]) @ M[:3, :3].T + M[:3, 3]; mule.append(v[np.array([t.vertices[:] for t in o.data.loop_triangles])])
        bpy.data.objects.remove(o)
    def body(skip=(), scale=None, wing=0, k=1.0, head=1.0):
        out = []
        for n, v in SUIT.items():
            if n == 'im' or n.startswith('Fan') or n in skip or any(n.startswith(q) for q in skip if q in ('Blade', 'Wing')): continue
            t = v[0].copy(); pv = v[4]; s = np.array((scale or {}).get(n.rstrip('LR'), (1, 1, 1)), float); t = (t - pv) * s + pv
            if wing and n.startswith('Blade'):
                i = int(n[-1]); e = 1 if 'L' in n else -1; a = -e * math.radians(wing * (i + .6) * .35 + 52); c = np.array([e * .16, .16, 1.45]); t = (t - c) * (.72, .72, .72) @ rot(0, a, 0).T + c
            out.append(t)
        return np.concatenate(out) * k
    fat = {'UpperArm': (1.45, 1.4, 1), 'ForeArm': (1.6, 1.55, 1.05), 'Thigh': (1.35, 1.35, 1), 'Shin': (1.45, 1.45, 1), 'Chest': (1.3, 1.35, 1), 'Shoulder': (1.7, 1.6, 1.3), 'Foot': (1.4, 1.3, 1.1), 'Hips': (1.2, 1.2, 1)}
    slim = {'UpperArm': (.85, .85, 1), 'ForeArm': (.85, .85, 1), 'Thigh': (.9, .9, 1), 'Shin': (.88, .88, 1), 'Chest': (.93, .88, 1), 'Shoulder': (.7, .8, .8)}; cold = {'Chest': (1.12, 1.2, 1), 'Shoulder': (1.35, 1.3, 1.15), 'Shin': (1.25, 1.25, 1), 'ForeArm': (1.2, 1.2, 1)}; deep = {'Chest': (1.08, 1.15, 1), 'ForeArm': (1.25, 1.25, 1), 'Shin': (1.2, 1.2, 1), 'Foot': (1.1, 1.75, .8)}
    def ball(c, r): a, b = np.linspace(0, math.pi, 9), np.linspace(0, math.tau, 17); Q = np.stack([np.stack([c[0] + r * np.sin(a) * math.cos(t), c[1] + r * np.sin(a) * math.sin(t), c[2] + r * np.cos(a)], 1) for t in b]); return np.concatenate([np.stack([Q[:-1, :-1], Q[1:, :-1], Q[1:, 1:]], 2).reshape(-1, 3, 3), np.stack([Q[:-1, :-1], Q[1:, 1:], Q[:-1, 1:]], 2).reshape(-1, 3, 3)])
    look = dict(MULE=np.concatenate(mule), SUNCHASER=body(('Blade', 'Wing')), BLACKOUT=body(('Blade', 'Wing', 'Lance'), slim), ANVIL=body(('Blade', 'Wing', 'Lance'), fat, k=2.02), FROSTLINE=body(('Blade', 'Wing'), cold), UNDERTOW=np.concatenate([body(('Blade', 'Wing', 'Lance', 'Head'), deep), ball((0, 0, 1.76), .235)]), DAYBREAK=body(('Blade', 'Wing')))
    cols = dict(MULE='#D9A86A', SUNCHASER='#FFC24D', BLACKOUT='#8FA2B8', ANVIL='#FF7A3C', FROSTLINE='#BFE6F2', UNDERTOW='#3FC3B4', DAYBREAK='#FFE9C2')
    for i in range(8):
        n = NAMES[i]
        if n not in look: continue
        t = look[n]; v, inv = np.unique(np.round(t.reshape(-1, 3), 4), axis=0, return_inverse=True); me = bpy.data.meshes.new(n); fc = inv.reshape(-1, 3); fc = fc[(fc[:, 0] != fc[:, 1]) & (fc[:, 1] != fc[:, 2]) & (fc[:, 0] != fc[:, 2])]; me.from_pydata(v.tolist(), [], fc.tolist()); me.validate(); o = bpy.data.objects.new(n, me); bpy.context.scene.collection.objects.link(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, 6500 / len(fc)); bpy.context.view_layer.update(); m = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); m.calc_loop_triangles(); vv = np.array([q.co[:] for q in m.vertices]); nn = np.array([q.vector[:] for q in m.vertex_normals]); ix = np.array([q.vertices[:] for q in m.loop_triangles]); T = vv[ix]; N = nn[ix]; bpy.data.objects.remove(o)
        c = spots['case'][i]; Q = rot(0, 0, c[3] + math.pi / 2); lo = T[..., 2].min(); 
        with piece('ghost%d' % ORDER[i], c[:3]): add('holo', 'big', (T - (0, 0, lo)) @ Q.T + np.array(c[:3]) + (0, 0, .02), N @ Q.T, rgb(cols[n]))
def tableghost():
    "the Saltfire in light over the table, coming apart. Turns in the game"
    import bpy; c = np.array(spots['table'][0]); 
    with zone('deck'):
        with piece('tableghost', c):
            for n, v in SUIT.items():
                if n == 'im' or n.startswith(('Fan', 'Lance', 'Wing', 'Blade')): continue
                t = v[0]; m = t.reshape(-1, 3).mean(0); push = (m - (0, 0, 1.05)) * (.42, .42, .30); k = min(1., 700 / len(t)); T, N = thin(t, k); add('holo', 'big', (T + push) * .62 + c + (0, 0, .10), N, rgb('#FFC98A'))
def thin(t, ratio):
    import bpy
    v, inv = np.unique(np.round(t.reshape(-1, 3), 4), axis=0, return_inverse=True); me = bpy.data.meshes.new('g'); fc = inv.reshape(-1, 3); fc = fc[(fc[:, 0] != fc[:, 1]) & (fc[:, 1] != fc[:, 2]) & (fc[:, 0] != fc[:, 2])]; me.from_pydata(v.tolist(), [], fc.tolist()); me.validate(); o = bpy.data.objects.new('g', me); bpy.context.scene.collection.objects.link(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = ratio; bpy.context.view_layer.update(); m = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); m.calc_loop_triangles(); vv = np.array([q.co[:] for q in m.vertices]); nn = np.array([q.vector[:] for q in m.vertex_normals]); ix = np.array([q.vertices[:] for q in m.loop_triangles]); bpy.data.objects.remove(o); return vv[ix], nn[ix]
def floor_at(x, y):
    "how high you stand: the tunnel, the hall, the cars, the wide stair, the deck; nan in the rock (the curved stair is over the deck)"
    x, y = np.asarray(x, float), np.asarray(y, float); r = np.hypot(x - P[0], y - P[1]); d = np.hypot(x - R[0], y - R[1]); z = np.full(x.shape, np.nan)
    z[(x > TX1) & (x < P[0]) & (abs(y - P[1]) < TW)] = ZH; z[(x > P[0]) & (x < 21.7) & (abs(y - P[1]) < 2.5)] = ZH; z[(x > 21.6) & (x < 38) & (y > -75) & (y < -60)] = ZH; z[(r < 16) & (y > SOUTH)] = ZH
    q = (abs(x - P[0]) < 2.6) & (y > SOUTH) & (y < SOUTH + 6.2); z[q] = ZD - (y[q] - SOUTH) / 6.2 * (ZD - ZH); z[(y <= SOUTH) & (y > -93) & (x > -7.5) & (x < 15.6)] = ZD; z[(y <= -93) & (d < 16.6)] = ZD; return z
def build():
    import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); suitload()
    hall(); tunnel(); cars(); deck(); ghosts(); tableghost(); return parts
if __name__ == '__main__':
    build(); s = {}
    for (m, g, z), v in parts.items(): s[m] = s.get(m, 0) + sum(len(q[0]) for q in v)
    print(s, sum(s.values()), 'charts', len(charts), sum(c[0][0] * c[0][1] * c[1] ** 2 for c in charts)); g = {}
    for (m, k, z), v in parts.items(): q = ZONES[k // 8] if k < 100 else pieces[k - 100][0]; g[q] = g.get(q, 0) + sum(len(p[0]) for p in v)
    print(g)
