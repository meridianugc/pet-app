"""Loose things of the war zones, drawn with the same surfaces as the street (War.shader): doors that open, the low wall
of a window you climb through, a charge for a door, the supply crate and its parachute, the scout drone, a burning drum.
python3 props.py OUT.bytes [--render out.png]     read by Visual/WarProps.cs. Here x runs along it, y into it, z up."""
import sys, math, random, struct, numpy as np
import geo as G
from geo import cbox, tube, rgb, hull, put

noise2 = G.noise2
def doorwood():      # hinge at x 0, thickness round y 0
    r = random.Random(4); n = 7; w = 1.13 / n
    for i in range(n): cbox((w * (i + .5) + .005, r.gauss(0, .003), 1.33 + r.gauss(0, .008)), (w - .008, .046, 2.62 + r.gauss(0, .02)), 'wood', rgb(r.choice(('#6B5A48', '#5E4E3E', '#776552', '#665340'))), ch=.006)
    for s in (-1, 1):
        for z in (.32, 1.3, 2.3): cbox((.55, s * .031, z), (1.0, .016, .075), 'metal', rgb('#2E2A26'), ch=.004); [hull(np.array([[math.cos(a) * .015, 0, math.sin(a) * .015] for a in np.linspace(0, 5.5, 7)] + [[0, s * .012, 0]]) + (.12 + k * .17, s * .039, z), 'metal', rgb('#4A443C')) for k in range(6)]
        cbox((.55, s * .030, .82), (1.02, .02, .11), 'wood', rgb('#5A4A3B'), (0, .72, 0), ch=.005) if s > 0 else None
        cbox((1.02, s * .036, 1.12), (.10, .012, .24), 'metal', rgb('#3A342D'), ch=.003); a = np.linspace(0, 2 * math.pi, 11); tube(np.stack([1.02 + .05 * np.sin(a), np.full(11, s * .062), 1.10 + .05 * np.cos(a)], 1), .008, 'metal', rgb('#6A5F50'), 5)
def doorsheet():
    for i in range(12): cbox((.05 + i * .0945, (i % 2) * .012 - .006, 1.33), (.0945, .02, 2.62), 'metal', rgb('#4F6B6A', .92 + .12 * (i % 2)), ch=.004)
    for s in (-1, 1):
        for z in (.12, 1.33, 2.54): cbox((.565, s * .026, z), (1.12, .03, .06), 'metal', rgb('#43595A'), ch=.005)
        for x in (.03, 1.10): cbox((x, s * .026, 1.33), (.05, .03, 2.6), 'metal', rgb('#43595A'), ch=.005)
        cbox((1.00, s * .05, 1.08), (.05, .03, .30), 'metal', rgb('#8A8070'), ch=.006)
    r = random.Random(8)
    for k in range(9): p = np.array([r.uniform(.15, 1.0), .018, r.uniform(.5, 2.3)]); a = np.linspace(0, 5.6, 7); hull(np.r_[np.stack([np.cos(a) * .018, 0 * a, np.sin(a) * .018], 1), [[0, -.03, 0]]] + p, 'metal', rgb('#1C1A17'))
def sill():      # the low wall left under a window, its frame and what's left of the glass
    r = random.Random(12)
    for row in range(11):
        z = .04 + row * .078; m = 9
        for i in range(m + (row % 2)):
            x = -1.15 + (i + .5 - .5 * (row % 2)) * 2.3 / m; a, b = max(-1.15, x - 1.15 / m), min(1.15, x + 1.15 / m)
            if b - a < .05: continue
            for s in (-1, 1): cbox(((a + b) / 2, s * (.105 + r.gauss(0, .004)), z), (b - a - .012, .10, .066), 'brick', rgb('#94604A', r.uniform(.8, 1.12)), ch=.004)
    cbox((0, 0, .43), (2.29, .19, .86), 'concrete', rgb('#7E7464'), ch=0)
    for s in (-1, 1):      # plaster that came off in the middle
        xs = np.linspace(-1.15, 1.15, 26); base = np.interp(xs, [-1.15, -.7, -.45, .15, .5, .7, 1.15], [.86, .84, .46, .40, .28, .70, .84]); top = np.minimum(.865, base + (G.noise1(xs * 7, 5 + s) - .5) * .16)
        G.sheet(G.Polygon([(-1.15, 0), (1.15, 0)] + [(x, z) for x, z in zip(xs[::-1], top[::-1])]), (0, s * .172, 0), (-s, 0, 0), (0, 0, 1), 'plaster', rgb('#A98363' if s > 0 else '#B79F7C'), .016, 'plaster', rgb('#8A7A62'), back=False)
    cbox((0, 0, .895), (2.32, .40, .05), 'concrete', rgb('#A39A88'), ch=.012)
    for x in (-1.11, 1.11): cbox((x, 0, 1.80), (.07, .09, 1.78), 'wood', rgb('#5E4E3E'), ch=.008)
    cbox((0, 0, 2.66), (2.3, .09, .07), 'wood', rgb('#5E4E3E'), ch=.008)
    for x, z, w, h, t in ((-1.02, 1.0, .11, .20, .3), (-.90, .97, .10, .13, -.2), (1.03, 1.12, .10, .38, -.2), (.92, .97, .13, .12, .2), (1.02, 2.5, .10, .26, .3), (-1.03, 2.46, .10, .30, -.25), (.3, .95, .10, .07, 0)):
        hull(np.array([[x - w / 2, 0, z - .06], [x + w / 2, 0, z - .06], [x + w * t, 0, z + h], [x - w / 2, .006, z - .06], [x + w / 2, .006, z - .06], [x + w * t, .006, z + h]]), 'metal', rgb('#9FB4B0'))
    for k in range(5): cbox((r.uniform(-1, 1), r.choice((-1, 1)) * r.uniform(.26, .5), .035), (.22, .10, .066), 'brick', rgb('#94604A', r.uniform(.8, 1.1)), (0, r.gauss(0, .06), r.uniform(0, 3)), ch=.006)
def charge():      # flat against the door (y 0), the near side toward -y
    for z in (-.21, 0, .21): cbox((0, -.022, z), (.075, .042, .185), 'cloth', rgb('#5A6040'), ch=.008)
    for z in (-.29, -.105, .105, .29): cbox((0, -.024, z), (.10, .05, .022), 'metal', rgb('#22211E'), ch=.003)
    cbox((.0, -.055, .02), (.05, .03, .085), 'metal', rgb('#2C2C2A'), ch=.005); cbox((0, -.071, .045), (.018, .004, .012), 'metal', rgb('#FF3A28', 1), ch=0)
    tube([(.01, -.06, -.02), (.05, -.075, -.10), (.03, -.05, -.22)], .004, 'metal', rgb('#B03A2A'), 5); tube([(-.01, -.06, -.02), (-.06, -.08, -.06), (-.03, -.05, .20)], .004, 'metal', rgb('#D8C14A'), 5)
def crate():
    r = random.Random(3)
    for z in (.10, .27, .44, .61):
        for s in (-1, 1): cbox((0, s * .39, z), (1.16, .035, .155), 'wood', rgb('#5C6146', r.uniform(.9, 1.08)), ch=.008); cbox((s * .575, 0, z), (.035, .74, .155), 'wood', rgb('#5C6146', r.uniform(.9, 1.08)), ch=.008)
    for i in range(5): cbox((-.47 + i * .235, 0, .705), (.225, .84, .035), 'wood', rgb('#666B4E', r.uniform(.92, 1.08)), ch=.008)
    for x in (-.53, 0, .53):
        for s in (-1, 1): cbox((x, s * .42, .35), (.09, .03, .70), 'wood', rgb('#4C5139'), ch=.008)
    for x in (-.28, .28): cbox((x, 0, .37), (.06, .90, .74), 'cloth', rgb('#A08A5C'), ch=.01)
    for x in (-.28, .28): cbox((x, -.455, .5), (.075, .02, .06), 'metal', rgb('#2C2B28'), ch=.005)
    for s in (-1, 1): tube([(s * .60, -.14, .48), (s * .66, -.10, .42), (s * .66, .10, .42), (s * .60, .14, .48)], .012, 'cloth', rgb('#8A7A52'), 5)
def chute():      # over the crate: lines from its corners to the edge of a canopy that breathes
    m = 16; ring = []; cols = ['#6A7050', '#6A7050', '#B4562E', '#6A7050']
    for i in range(m):
        q = []
        for a in np.linspace(i, i + 1, 4) * 2 * math.pi / m:
            k = abs(((a * m / (2 * math.pi)) % 1) - .5) * 2; row = []
            for t in np.linspace(0, 1, 9): b = t * 1.42; rr = 2.5 * math.sin(b) * (1 - .05 * k * t); row.append((math.cos(a) * rr, math.sin(a) * rr, 4.1 + 1.75 * math.cos(b) + .10 * k * t))
            q.append(row)
        q = np.array(q); T = []
        for u in range(3):
            for v in range(8): a, b, c, d = q[u, v], q[u + 1, v], q[u + 1, v + 1], q[u, v + 1]; T += [[a, c, b], [a, d, c], [a, b, c], [a, c, d]]
        put('cloth', T, rgb(cols[i % 4])); e = q[0, -1]; c = (.5 if math.cos(math.atan2(e[1], e[0])) > 0 else -.5, .36 if e[1] > 0 else -.36, .72); tube([c, e], .009, 'cloth', rgb('#CFC6AE'), 3)
def drone():
    cbox((0, 0, 0), (.13, .26, .07), 'metal', rgb('#4A4B45'), ch=.02); cbox((0, -.02, .045), (.09, .17, .035), 'metal', rgb('#2E2F2B'), ch=.012); cbox((0, .12, -.05), (.06, .06, .055), 'metal', rgb('#1B1C1C'), ch=.015); cbox((0, .152, -.05), (.03, .01, .03), 'metal', rgb('#5C7A96'), ch=.004)
    for sx in (-1, 1):
        for sy in (-1, 1):
            tube([(sx * .05, sy * .09, 0), (sx * .21, sy * .20, .012)], .013, 'metal', rgb('#33342F'), 7); tube([(sx * .21, sy * .20, -.01), (sx * .21, sy * .20, .045)], .02, 'metal', rgb('#1E1F1E'), 9, caps=True); tube([(sx * .21, sy * .20, 0), (sx * .22, sy * .21, -.10)], .006, 'metal', rgb('#33342F'), 5)
def prop_():
    for s in (0, 1): cbox((0, 0, 0), (.24, .018, .003) if not s else (.05, .02, .01), 'metal', rgb('#161716'), (0, .0, 0), ch=0)
def firedrum():
    r = random.Random(5); a = np.linspace(0, 2 * math.pi, 21); cr = rgb('#6A3F28')
    for z0, z1, r0, r1 in ((0, .28, .285, .285), (.28, .30, .285, .297), (.30, .32, .297, .285), (.32, .58, .285, .285), (.58, .60, .285, .297), (.60, .62, .297, .285), (.62, .86, .285, .285)):
        for i in range(20):
            p = lambda q, z, R: (math.cos(a[q]) * R, math.sin(a[q]) * R, z); n = lambda q: (math.cos(a[q]), math.sin(a[q]), 0); A, B, C, D = p(i, z0, r0), p(i + 1, z0, r0), p(i + 1, z1, r1), p(i, z1, r1); k = r.uniform(.8, 1.1)
            put('metal', [[A, B, C], [A, C, D]], tuple(c * k for c in cr), [[n(i), n(i + 1), n(i + 1)], [n(i), n(i + 1), n(i)]]); put('metal', [[A, C, B], [A, D, C]], rgb('#241610'))
    tube(np.stack([np.cos(a) * .285, np.sin(a) * .285, np.full(21, .86)], 1), .012, 'metal', rgb('#54382A'), 5)
    for k in range(9): cbox((r.uniform(-.13, .13), r.uniform(-.13, .13), .72), (.06, .06, .55), 'wood', rgb('#2A1D14'), (r.gauss(0, .35), r.gauss(0, .35), 0), ch=.006)
def smokecan():
    a = np.linspace(0, 2 * math.pi, 13)
    tube([(0, 0, 0), (0, 0, .16)], .035, 'metal', rgb('#6E7466'), 12, caps=True); tube([(0, 0, .16), (0, 0, .19)], .014, 'metal', rgb('#8C9094'), 8, caps=True)

def popup(kind):
    "a target that swings up: a person-shaped board on a steel foot. Its hinge is at 0, the front looks along -y"
    pol = [(-.27, .72), (.27, .72), (.31, 1.18), (.27, 1.46), (.10, 1.53), (.10, 1.58), (.155, 1.66), (.165, 1.76), (.12, 1.86), (0, 1.90), (-.12, 1.86), (-.165, 1.76), (-.155, 1.66), (-.10, 1.58), (-.10, 1.53), (-.27, 1.46), (-.31, 1.18)]
    foe = kind == 'foe'; P = G.Polygon(pol); G.sheet(P, (0, -.012, 0), (1, 0, 0), (0, 0, 1), 'wood', rgb('#B08A5A'), .024, 'wood', rgb('#7A5C38')); f = lambda q, d, c: G.sheet(q, (0, -.013 - d * 7, 0), (1, 0, 0), (0, 0, 1), 'cloth', rgb(c), 0, small=True)
    f(P.buffer(-.012), .001, '#16181B' if foe else '#2F6FA8'); body = G.sbox(-.2, .78, .2, 1.40)
    if foe:
        f(G.Polygon([(-.16, 1.62), (.16, 1.62), (.15, 1.70), (-.15, 1.70)]), .002, '#C8452E'); f(G.Point(0, 1.18).buffer(.16).difference(G.Point(0, 1.18).buffer(.135)), .002, '#D8D2C2'); f(G.Point(0, 1.18).buffer(.05), .002, '#D8D2C2'); q = G.affinity.rotate(G.sbox(-.27, .93, .25, .985), 18, origin=(0, .95)); f(q, .003, '#6E7276'); f(G.affinity.rotate(G.sbox(-.02, .84, .03, .95), 18, origin=(0, .95)), .003, '#6E7276')
    else:
        f(G.unary_union([G.sbox(-.035, .98, .035, 1.30), G.sbox(-.14, 1.11, .14, 1.18)]), .002, '#F2EFE6'); f(G.Point(0, 1.755).buffer(.085), .002, '#E8C39A')
        for e in (-1, 1): f(G.Point(e * .23, 1.42).buffer(.05), .003, '#E8C39A')
    for e in (-.17, .17): cbox((e, .012, .38), (.045, .02, .76), 'metal', rgb('#5E5A50'), ch=.003)
    cbox((0, .03, .03), (.66, .06, .05), 'metal', rgb('#4A473E'), ch=.008)
popfoe = lambda: popup('foe'); pophost = lambda: popup('host')
def popfoot():
    cbox((0, .06, .035), (.86, .42, .07), 'metal', rgb('#4F5A3C'), ch=.012); cbox((0, -.14, .10), (.86, .03, .20), 'metal', rgb('#4F5A3C'), ch=.006); [cbox((e * .39, .03, .07), (.05, .14, .12), 'metal', rgb('#3A372F'), ch=.008) for e in (-1, 1)]

def roadcar():      # a dead car to push out of the way, along y
    import camp; camp.wreck(68, 24, math.pi / 2, '#5E4636', 3, block=False); G.solid.clear()
def sparetire(): truckwheel()
def guntruck():      # Harrow's armored truck, nose toward +y, ground at 0. Smooth paint is 'cloth' (no picture), the wheels are their own thing
    sand = rgb('#A08A64'); dk = rgb('#8C7856'); blk = rgb('#1D1C1A'); glass = rgb('#22303A'); steel = rgb('#4A4740'); M = 'cloth'; r = random.Random(12)
    def panel(a, b, c, d, col):      # paint that has been outside: cut small, so dust can lie low on it and grime run down it
        nu = max(1, int(max(np.linalg.norm(b - a), np.linalg.norm(c - d)) / .11)); nv = max(1, int(max(np.linalg.norm(d - a), np.linalg.norm(c - b)) / .11)); u, v = np.meshgrid(np.linspace(0, 1, nu + 1), np.linspace(0, 1, nv + 1), indexing='ij'); u, v = u[..., None], v[..., None]
        P = a * (1 - u) * (1 - v) + b * u * (1 - v) + c * u * v + d * (1 - u) * v; x, y, z = P[..., 0], P[..., 1], P[..., 2]; w = y + x * .7; n = noise2(w * 1.3 + 9, z * 1.3 + 3, 31, 3); f = noise2(w * 6 + 2, z * 6 + 7, 32, 3); run = noise2(w * 9 + 4, z * .8 + 1, 33, 3)
        k = np.clip((1.75 - z) / .8 + (n - .5) * 1.1, 0, 1) * (.55 + .45 * f); C = np.asarray(col) * (.70 + .52 * n + .22 * (f - .5))[..., None] * (1 - .42 * np.clip(run * 2.8 - 1.45, 0, 1))[..., None]; C = C * (1 - k[..., None]) + np.array(rgb('#86704E')) * (.8 + .4 * f)[..., None] * k[..., None]
        A = lambda Q: np.concatenate([np.stack([Q[:-1, :-1], Q[1:, :-1], Q[1:, 1:]], 2).reshape(-1, 3, 3), np.stack([Q[:-1, :-1], Q[1:, 1:], Q[:-1, 1:]], 2).reshape(-1, 3, 3)]); put(M, A(P), A(np.clip(C, 0, 1)))
    def block(rows, col):      # y stations: each (y, half width low, z low, half width mid, z mid, half width top, z top)
        P = [np.array([(-a, y, z0), (-b, y, zm), (-c, y, z1), (c, y, z1), (b, y, zm), (a, y, z0)]) for y, a, z0, b, zm, c, z1 in rows]
        for p, q in zip(P, P[1:]):
            for i in range(6): j = (i + 1) % 6; panel(p[i], p[j], q[j], q[i], col)
        for p, f in ((P[0], 1), (P[-1], -1)):
            for a, b, c, d in ((0, 5, 4, 1), (1, 4, 3, 2)): panel(*([p[a], p[b], p[c], p[d]][::f]), col)
    # the V under it, the crew box, the hood
    hull([(x, y, z) for y in (-2.85, 2.7) for x, z in ((-.35, .62), (.35, .62), (-1.05, 1.12), (1.05, 1.12))], M, dk, small=False)
    block([(-3.0, 1.12, 1.05, 1.24, 1.62, 1.05, 2.62), (-2.9, 1.18, 1.0, 1.28, 1.62, 1.10, 2.72), (.55, 1.18, 1.0, 1.28, 1.62, 1.10, 2.72), (1.16, 1.16, 1.0, 1.25, 1.60, 1.12, 1.95)], sand)
    block([(1.10, 1.10, 1.0, 1.14, 1.50, 1.02, 1.90), (2.72, 1.02, 1.0, 1.04, 1.44, .92, 1.70), (3.02, .92, 1.02, .94, 1.36, .82, 1.52)], sand)
    F = lambda pts, col, o: put(M, [[np.array(pts[0]) + o, np.array(pts[i]) + o, np.array(pts[i + 1]) + o] for i in range(1, len(pts) - 1)], col, small=True)
    def quad(a, b, c, d, col, fr=.035, lift=.012):      # a pane in a raised frame, seen from the side a b c d runs round
        a, b, c, d = (np.array(q, float) for q in (a, b, c, d)); n = np.cross(b - a, d - a); n /= np.linalg.norm(n); F([a, b, c, d], col, n * lift)
        for p, q in ((a, b), (b, c), (c, d), (d, a)): tube([p + n * lift, q + n * lift], fr, M, blk, 5)
    # windshield in two, side windows, doors
    for s in (-1, 1):
        xs = (.05, .98) if s > 0 else (-.98, -.05); lo, hi = (1.16 - .061 * 1.1, 1.95 + .077 * 1.1), (1.16 - .061 * 8.9, 1.95 + .077 * 8.9)
        quad((xs[1], *lo), (xs[0], *lo), (xs[0], *hi), (xs[1], *hi), glass)
        side = lambda y, z: (s * (np.interp(z, [1.0, 1.62, 2.72], [1.18, 1.28, 1.10]) + .004), y, z)
        def pane(ya, yb, za, zb): q = [side(ya, za), side(yb, za), side(yb, zb), side(ya, zb)]; quad(*(q if s > 0 else q[::-1]), glass)
        pane(-.04, .52, 1.92, 2.38); pane(-1.25, -.62, 1.98, 2.40); pane(-2.35, -1.72, 1.98, 2.40)
        for y in (-.18, .70): tube([side(y, 1.10), side(y, 1.62), side(y, 2.46)], .011, M, steel, 5)
        tube([side(-.18, 2.46), side(.70, 2.46)], .011, M, steel, 5); tube([side(-.18, 1.10), side(.70, 1.10)], .011, M, steel, 5)
        for z in (1.3, 1.62, 2.2): cbox(side(.72, z), (.05, .10, .12), M, steel, ch=.012, small=True)
        cbox(np.array(side(-.06, 1.72)) + (s * .035, 0, 0), (.03, .20, .035), M, blk, ch=.006, small=True)
        # step, bins, mudguards, mirror, tow eyes
        cbox((s * 1.20, .28, .72), (.26, .86, .05), M, steel, ch=.01); [cbox((s * 1.18, .28 + e * .36, .86), (.05, .05, .28), M, steel, ch=.006) for e in (-1, 1)]
        for y, l in ((-.62, .62),): cbox((s * 1.30, y, 1.24), (.24, l, .42), M, dk, ch=.02); cbox((s * 1.425, y, 1.30), (.02, .12, .06), M, blk, ch=.004)
        for y in (1.9, -1.85):
            a = np.linspace(-.15, math.pi + .15, 12); o = [(y + math.cos(q) * .70, .60 + math.sin(q) * .66) for q in a]
            G.grid(np.array([[(s * .92, u, v) for u, v in o], [(s * 1.42, u, v) for u, v in o]]), M, dk, both=True); tube([(s * 1.42, u, v) for u, v in o], .02, M, blk, 5)
            cbox((s * 1.18, y - .80, .52), (.44, .02, .40), M, blk, ch=.004)
        tube([(s * 1.10, 1.0, 2.05), (s * 1.42, 1.18, 2.12), (s * 1.46, 1.18, 2.02)], .018, M, blk, 6); cbox((s * 1.47, 1.17, 1.90), (.20, .06, .34), M, blk, ch=.02); cbox((s * 1.47, 1.136, 1.90), (.16, .006, .29), M, rgb('#8FA3AD'), ch=0)
        tube([(s * .62, 3.02, .98), (s * .62, 3.18, .98), (s * .62, 3.18, 1.10), (s * .62, 3.04, 1.12)], .024, M, steel, 7)
        # lamps in cages
        tube([(s * .74, 3.0, 1.26), (s * .74, 3.05, 1.26)], .105, M, blk, 14, caps=True); tube([(s * .74, 3.05, 1.26), (s * .74, 3.066, 1.26)], .085, M, rgb('#E9E2C8'), 14, caps=True); [cbox((s * .74 + e, 3.09, 1.26), (.012, .012, .24), M, blk, ch=0) for e in (-.05, .05)]; cbox((s * .74, 3.09, 1.26), (.24, .012, .012), M, blk, ch=0)
        cbox((s * 1.0, -3.02, 1.22), (.10, .05, .20), M, blk, ch=.008); cbox((s * 1.0, -3.05, 1.27), (.075, .02, .075), M, rgb('#B3271C'), ch=.006); cbox((s * 1.0, -3.05, 1.18), (.075, .02, .06), M, rgb('#D88A2A'), ch=.006)
    for i in range(9): cbox((-.48 + i * .12, 3.03, 1.27), (.045, .05, .30), M, blk, ch=.004)
    cbox((0, 3.10, .92), (2.2, .16, .22), M, steel, ch=.03); tube([(-.22, 3.2, .92), (.22, 3.2, .92)], .07, M, rgb('#6A655A'), 12, caps=True); [tube([(x, 3.14, .8), (x, 3.24, 1.35), (x, 3.12, 1.62)], .03, M, blk, 7) for x in (-.5, .5)]; tube([(-.5, 3.24, 1.35), (.5, 3.24, 1.35)], .03, M, blk, 7)
    for x in (-.5, 0, .5): cbox((x, 1.9, 1.83), (.30, .5, .02), M, dk, (-.115, 0, 0), ch=.004); [cbox((x, 1.74 + k * .08, 1.86 - k * .010), (.26, .02, .012), M, blk, (-.115, 0, 0), ch=0) for k in range(5)]
    # the back: one big door with its hinges and bars, a window, spare wheel, ladder, cans, step
    B = lambda x, z, d=0: (x, -3.0 - d + np.interp(z, [1.05, 1.62, 2.62], [0, 0, 0]), z)
    cbox(B(-.10, 1.80, .03), (1.02, .06, 1.36), M, dk, ch=.02); quad((-.36, -3.07, 2.02), (.16, -3.07, 2.02), (.16, -3.07, 2.34), (-.36, -3.07, 2.34), glass, lift=.004)
    for z in (1.30, 1.72, 2.26): tube([(.46, -3.09, z - .08), (.46, -3.09, z + .08)], .032, M, steel, 9, caps=True); cbox((.30, -3.075, z), (.34, .025, .07), M, steel, ch=.006)
    tube([(-.52, -3.08, 1.45), (-.52, -3.13, 1.47), (-.52, -3.13, 1.85), (-.52, -3.08, 1.87)], .016, M, blk, 6); cbox((-.40, -3.08, 1.66), (.22, .03, .06), M, blk, ch=.006)
    for x in (-.98, -.74): tube([(x, -3.08, 1.1), (x, -3.10, 2.62), (x, -2.96, 2.80), (x, -2.7, 2.80)], .017, M, blk, 6)
    for z in np.arange(1.25, 2.6, .27): tube([(-.98, -3.10, z), (-.74, -3.10, z)], .014, M, blk, 5)
    cbox((0, -3.12, .80), (1.5, .30, .05), M, steel, ch=.01); [cbox((e * .6, -3.05, .92), (.05, .14, .24), M, steel, ch=.006) for e in (-1, 1)]; cbox((0, -3.0, .98), (2.1, .10, .16), M, steel, ch=.02)
    for k in range(2): cbox((.80, -3.10, 1.46 + k * .40), (.30, .16, .36), M, rgb('#5D6247'), ch=.03); cbox((.80, -3.185, 1.46 + k * .40), (.18, .008, .22), M, rgb('#4C5139'), ch=0); tube([(.72, -3.10, 1.66 + k * .40), (.88, -3.10, 1.66 + k * .40)], .014, M, blk, 5)
    cbox((.80, -3.20, 1.66), (.34, .02, .05), M, blk, ch=.003)
    # the roof: rack with rolls, hatch ring, shield and gun, whips
    for x in (-.95, .95): tube([(x, -2.8, 2.92), (x, -.9, 2.92)], .018, M, blk, 6); [tube([(x, y, 2.70), (x, y, 2.92)], .014, M, blk, 5) for y in (-2.8, -1.85, -.9)]
    for y in (-2.8, -2.32, -1.85, -1.38, -.9): tube([(-.95, y, 2.92), (.95, y, 2.92)], .014, M, blk, 5)
    for i, (x, y, w, l, h, c) in enumerate([(-.5, -2.3, .75, .85, .34, '#6E6448'), (.42, -2.45, .85, .55, .28, '#5D6247'), (.45, -1.75, .7, .62, .24, '#7A7052'), (-.45, -1.45, .8, .5, .30, '#645A40')]): cbox((x, y, 2.93 + h / 2), (w, l, h), M, rgb(c), (0, 0, r.gauss(0, .08)), ch=.07); [cbox((x + e * w * .27, y, 2.94 + h / 2), (.04, l + .02, h + .02), M, rgb('#2E2C24'), ch=.03) for e in (-1, 1)]
    a = np.linspace(0, 2 * math.pi, 25); tube(np.stack([.48 * np.cos(a), -.18 + .48 * np.sin(a), np.full(25, 2.77)], 1), .045, M, steel, 7)
    for s in (-1, 1): cbox((s * .42, .20, 3.06), (.42, .03, .56), M, sand, (0, 0, -s * .5), ch=.01); cbox((s * .55, -.22, 3.02), (.03, .62, .48), M, sand, ch=.01)
    cbox((0, .42, 3.06), (.09, .60, .12), M, blk, ch=.015); tube([(0, .7, 3.07), (0, 1.55, 3.07)], .026, M, blk, 9, caps=True); tube([(0, .7, 3.07), (0, 1.1, 3.07)], .042, M, steel, 9); cbox((-.16, .38, 3.02), (.20, .26, .18), M, rgb('#5D6247'), ch=.012); tube([(0, .30, 2.78), (0, .30, 3.02)], .035, M, steel, 8)
    for x, h in ((-1.0, 2.1), (1.0, 1.5)): tube([(x, -2.75, 2.7), (x, -2.78, 2.7 + h * .5), (x, -2.95, 2.7 + h)], [.022, .008, .005], M, blk, 5)
    tube([(1.22, .95, 1.62), (1.30, .95, 1.85), (1.30, .95, 2.75), (1.30, .85, 2.90)], .055, M, steel, 10); tube([(1.30, .95, 1.95), (1.30, .95, 2.6)], .075, M, rgb('#6A655A'), 10)
    for s in (-1, 1):
        for y in np.arange(-2.75, .7, .23): cbox((s * 1.115, y, 2.66), (.02, .028, .028), M, dk, ch=.006, small=True)
def truckwheel():      # outside toward +x, turning round x
    a = np.linspace(0, 2 * math.pi, 33); b = np.linspace(0, 2 * math.pi, 13); u, v = np.meshgrid(a, b, indexing='ij'); w = np.sign(np.cos(v)) * np.abs(np.cos(v)) ** .6; h = np.sign(np.sin(v)) * np.abs(np.sin(v)) ** .6
    P = np.stack([.18 * h, (.43 + .13 * w) * np.cos(u), (.43 + .13 * w) * np.sin(u)], 2); c = np.stack([0 * u, .43 * np.cos(u), .43 * np.sin(u)], 2); G.grid(P, 'cloth', rgb('#23211E'), P - c)
    for q in np.arange(0, 6.28, .157):
        for s in (-1, 1): cbox((s * .085, .565 * math.cos(q + s * .04), .565 * math.sin(q + s * .04)), (.17, .06, .03), 'cloth', rgb('#1B1A18'), (q - math.pi / 2, 0, 0), ch=.006, small=True)
    tube([(-.12, 0, 0), (.06, 0, 0)], .305, 'cloth', rgb('#7C6B4C'), 24, caps=True); tube([(.05, 0, 0), (.13, 0, 0)], [.30, .315], 'cloth', rgb('#8C7856'), 24); tube([(.06, 0, 0), (.15, 0, 0), (.17, 0, 0)], [.11, .10, .07], 'cloth', rgb('#5E5340'), 14, caps=True)
    for q in np.arange(0, 6.2, .785): tube([(.05, .19 * math.cos(q), .19 * math.sin(q)), (.085, .19 * math.cos(q), .19 * math.sin(q))], .020, 'cloth', rgb('#34302A'), 6, caps=True)
    for q in np.arange(.39, 6.6, .785): tube([(.055, .25 * math.cos(q), .25 * math.sin(q)), (.064, .25 * math.cos(q), .25 * math.sin(q))], .030, 'cloth', rgb('#1D1C1A'), 9, caps=True)
def ruck():      # the pack on your back
    r = random.Random(3); cbox((0, 0, 0), (.40, .24, .60), 'cloth', rgb('#6E6448'), ch=.07, jit=.01, rnd=r); cbox((0, -.01, .33), (.42, .27, .12), 'cloth', rgb('#7A7052'), ch=.05); cbox((0, .15, -.10), (.28, .09, .28), 'cloth', rgb('#645A40'), ch=.03); [cbox((e * .23, 0, -.08), (.09, .17, .30), 'cloth', rgb('#645A40'), ch=.03) for e in (-1, 1)]; tube([(-.28, 0, .45), (0, 0, .46), (.28, 0, .45)], .085, 'cloth', rgb('#8A7E5C'), 12, caps=True); [cbox((e * .12, .135, .1), (.035, .02, .50), 'cloth', rgb('#3E3A2C'), ch=.004) for e in (-1, 1)]

def jumpplane():
    """the company's freighter, hollow, with its ramp down: floor at 0, the ramp's hinge at y 0, her nose toward +y"""
    r = random.Random(5); R = 1.75; L = 11.5; olive = rgb('#5F6454'); a = np.linspace(-.42, math.pi + .42, 19); prof = [(R * math.cos(q), 1.05 + R * .98 * math.sin(q)) for q in a]
    ys = np.linspace(0, L, 13); P = np.array([[(x, y, z) for x, z in prof] for y in ys]); G.grid(P, 'cloth', rgb('#8D9184'), -np.stack([P[..., 0], 0 * P[..., 0], P[..., 2] - 1.05], 2) / R); Q = P * (1.07, 1, 1) + (0, 0, .05); G.grid(Q, 'cloth', olive, np.stack([P[..., 0], 0 * P[..., 0], P[..., 2] - 1.05], 2) / R)
    for y in np.arange(.3, L, 1.1):      # ribs, and webbing seats between them
        tube(np.array([(x * .965, y, 1.05 + (z - 1.05) * .965) for x, z in prof]), .035, 'cloth', rgb('#6E7266'), 5)
        for s in (-1, 1): cbox((s * 1.33, y + .5, .46), (.42, .95, .03), 'cloth', rgb('#8E3A2C'), ch=.01); cbox((s * 1.56, y + .5, .86), (.03, .95, .62), 'cloth', rgb('#8E3A2C'), ch=.01); cbox((s * 1.14, y + .5, .24), (.03, .03, .46), 'cloth', rgb('#55524A'), ch=0)
    cbox((0, L / 2, -.05), (3.25, L, .09), 'cloth', rgb('#6A6C64'), ch=0); cbox((0, L / 2, -.42), (3.0, L, .6), 'cloth', olive, ch=.25)
    for y in np.arange(.4, L, .55): cbox((0, y, .003), (2.0, .05, .015), 'cloth', rgb('#4E5048'), ch=0)
    for s in (-1, 1): tube([(s * .55, .2, 2.62), (s * .55, L / 2, 2.62), (s * .55, L - .3, 2.62)], .012, 'cloth', rgb('#B8B4A6'), 5); cbox((s * 1.0, L / 2, .012), (.05, L, .012), 'cloth', rgb('#D8C23A'), ch=0)
    c = [(x, L, z) for x, z in prof]; put('cloth', [[(0, L, 1.05), c[i], c[i + 1]] for i in range(len(c) - 1)] + [[(0, L, 1.05), c[i + 1], c[i]] for i in range(len(c) - 1)], rgb('#7C8074')); cbox((0, L - .06, 1.0), (.8, .06, 1.9), 'cloth', rgb('#6A6C64'), ch=.03)
    # the ramp, its rams, the light box beside it (the game lights it) and the frame of the hole
    al = math.atan2(1.0, 3.3); G.cbox((0, -1.65, -.52), (2.7, 3.45, .10), 'cloth', rgb('#6A6C64'), (al, 0, 0), ch=.02); [G.cbox((0, -y * math.cos(al), -y * math.sin(al) + .008), (2.3, .06, .03), 'cloth', rgb('#C8B43A' if y > 3.0 else '#4E5048'), (al, 0, 0), ch=0) for y in np.arange(.3, 3.4, .42)]
    for s in (-1, 1): tube([(s * 1.42, .3, 1.9), (s * 1.38, -.8, .8), (s * 1.34, -1.8, -.45)], .04, 'cloth', rgb('#B8B4A6'), 8); cbox((s * 1.45, .16, 1.55), (.12, .16, .5), 'cloth', rgb('#2A2926'), ch=.02)
    # outside: nose, tail boom, fin, wings and four engines
    t = np.linspace(0, 1, 9); b = np.linspace(0, 2 * math.pi, 21); T_, B_ = np.meshgrid(t, b, indexing='ij'); q = np.sqrt(np.clip(1 - T_ ** 2.2, 0, 1)); G.grid(np.stack([np.cos(B_) * q * R * 1.07, L + T_ * 3.4, .95 - .35 * T_ + np.sin(B_) * q * R * 1.02], 2), 'cloth', olive)
    q = 1 - T_ * .8; G.grid(np.stack([np.cos(B_) * q * R * 1.07, -T_ * 7.5 + .02, 1.05 + T_ * 1.5 + np.where(np.sin(B_) > 0, np.sin(B_) * q * R * 1.03, np.sin(B_) * R * .1 * q + (1 - T_) * 1.0)], 2), 'cloth', olive, both=True)
    def foil(p0, p1, c0, c1, th):
        e = np.array([(0, 0), (.08, .5), (.3, 1), (.6, .7), (1, 0), (.6, -.25), (.3, -.4), (.08, -.3), (0, 0)]); p0, p1 = np.array(p0, float), np.array(p1, float); up = np.cross([0, 1., 0], (p1 - p0) / np.linalg.norm(p1 - p0)); up *= np.sign(up[2]) if abs(up[2]) > .1 else 1; k = np.linspace(0, 1, 6); G.grid(np.array([[p0 + (p1 - p0) * w - np.array([0, 1., 0]) * x * (c0 + (c1 - c0) * w) + up * y * th * (1 - .5 * w) for x, y in e] for w in k]), 'cloth', olive, both=False)
    for s in (-1, 1):
        foil((s * .8, 8.6, 2.85), (s * 16, 7.8, 3.3), 3.2, 1.7, .22); foil((s * .1, -6.3, 5.9), (s * 5.2, -7.0, 6.0), 1.9, 1.1, .12)
        for x in (4.6, 9.2): y = 9.4 - x * .03; tube([(s * x, y - 2.8, 2.75), (s * x, y - 1.0, 2.72), (s * x, y + .5, 2.72), (s * x, y + 1.0, 2.72)], [.18, .42, .42, .2], 'cloth', rgb('#565B4C'), 14, small=False, caps=True); tube([(s * x, y + 1.0, 2.72), (s * x, y + 1.15, 2.72), (s * x, y + 1.3, 2.72)], [.2, .14, .03], 'cloth', rgb('#2A2926'), 10)
    foil((0, -4.9, 2.9), (0, -7.0, 6.0), 3.0, 1.9, .14)
def jumpprop():      # one propeller, turning round y
    for i in range(4): a = i * math.pi / 2; put('cloth', [[(.0, 0, 0), (math.cos(a - .05) * 1.75, .06, math.sin(a - .05) * 1.75), (math.cos(a + .07) * 1.75, -.06, math.sin(a + .07) * 1.75)], [(.0, 0, 0), (math.cos(a + .07) * 1.75, -.06, math.sin(a + .07) * 1.75), (math.cos(a - .05) * 1.75, .06, math.sin(a - .05) * 1.75)]], rgb('#2E2C28'))

def truckcabin():      # the inside of the armored truck, for a ride seen from the seat: same space as guntruck, driver at x -.5. Its wheel is truckhelm
    M = 'cloth'; tan = rgb('#6F6350'); dk = rgb('#3B372F'); blk = rgb('#171614'); steel = rgb('#55524B'); worn = rgb('#8A7F69'); web = rgb('#4A4B36'); r = random.Random(4); face = lambda pts, col, m=M: put(m, [[pts[0], pts[i], pts[i + 1]] for i in range(1, len(pts) - 1)], col, small=True)
    def wall(a, b, c, d, col, n=5):      # a painted sheet, rubbed and dirty; a b c d run round as you see it
        a, b, c, d = (np.array(q, float) for q in (a, b, c, d)); nu = max(2, int(np.linalg.norm(b - a) / .12)); nv = max(2, int(np.linalg.norm(d - a) / .12)); u, v = (q[..., None] for q in np.meshgrid(np.linspace(0, 1, nu + 1), np.linspace(0, 1, nv + 1), indexing='ij')); P = a * (1 - u) * (1 - v) + b * u * (1 - v) + c * u * v + d * (1 - u) * v
        k = noise2((P[..., 1] + P[..., 0]) * 3 + 9, P[..., 2] * 3 + 4, 41, 3)[..., None]; q = noise2((P[..., 1] - P[..., 0]) * 9 + 5, P[..., 2] * 9 + 2, 42, 2)[..., None]; C = np.array(col) * (.66 + .5 * k + .2 * (q - .5)) * (1 - .45 * np.clip((1.35 - P[..., 2:]) / .4, 0, 1)); w = np.cross(b - a, d - a); A = lambda Q: np.concatenate([np.stack([Q[:-1, :-1], Q[1:, :-1], Q[1:, 1:]], 2).reshape(-1, 3, 3), np.stack([Q[:-1, :-1], Q[1:, 1:], Q[:-1, 1:]], 2).reshape(-1, 3, 3)]); put(M, A(P), A(np.clip(C, 0, 1)))
    X = lambda s, z: s * (np.interp(z, [1.0, 1.62, 2.72], [1.10, 1.20, 1.03]))
    def side(s, ya, yb, za, zb, col):
        q = [(X(s, za), ya, za), (X(s, za), yb, za), (X(s, zb), yb, zb), (X(s, zb), ya, zb)]; wall(*(q if s < 0 else [q[1], q[0], q[3], q[2]]), col)
    for s in (-1, 1):
        # the wall, in strips round the windows
        panes = [(-2.35, -1.72, 1.98, 2.40), (-1.25, -.62, 1.98, 2.40), (-.04, .52, 1.92, 2.38)]; y = -2.88
        for ya, yb, za, zb in panes: side(s, y, ya, 1.04, 1.62, tan); side(s, y, ya, 1.62, 2.62, tan); side(s, ya, yb, 1.04, 1.62, tan); side(s, ya, yb, 1.62, za, tan); side(s, ya, yb, zb, 2.62, tan); y = yb
        side(s, y, .74, 1.04, 1.62, tan); side(s, y, .74, 1.62, 2.62, tan)
        for ya, yb, za, zb in panes:      # thick glass sits deep in a bolted frame
            p = [(X(s, z) * .985, y, z) for y, z in ((ya, za), (yb, za), (yb, zb), (ya, zb), (ya, za))]; tube(p, .028, M, blk, 6)
            for k in range(4): a, b = np.array(p[k]), np.array(p[k + 1]); [tube([a + (b - a) * t - [s * .02, 0, 0], a + (b - a) * t - [s * .045, 0, 0]], .010, M, steel, 6, caps=True) for t in (.1, .37, .63, .9)]
        # the door: its rim, the lever and bar that lock it, a pull strap, a pouch with a map in it
        rim = [(X(s, z) * .972, y, z) for y, z in ((-.17, 1.10), (-.17, 1.62), (-.17, 2.48), (.68, 2.48), (.68, 1.62), (.68, 1.10), (-.17, 1.10))]; tube(rim, .022, M, dk, 6); cbox((X(s, 1.36) * .955, .22, 1.36), (.05, .62, .36), M, dk, ch=.02); [cbox((X(s, 1.36) * .925, .22 + e * .17, 1.38), (.02, .26, .24), M, web, (0, 0, 0), ch=.015) for e in (-1, 1)]; cbox((X(s, 1.5) * .915, .10, 1.53), (.012, .22, .16), M, rgb('#CFC7B0'), (.12, 0, 0), ch=0)
        tube([(X(s, 1.74) * .97, .50, 1.74), (X(s, 1.74) * .90, .47, 1.74), (X(s, 1.74) * .89, .22, 1.80)], [.022, .02, .017], M, steel, 8, caps=True); tube([(X(s, 1.8) * .885, .24, 1.795), (X(s, 1.8) * .885, .13, 1.82)], .024, M, blk, 9, caps=True); [tube([(X(s, z) * .96, .60, z - .16), (X(s, z) * .96, .60, z + .16)], .016, M, steel, 7) for z in (1.4, 2.1)]
        tube([(X(s, 2.44) * .95, -.02, 2.46), (X(s, 2.44) * .88, .06, 2.40), (X(s, 2.44) * .88, .30, 2.40), (X(s, 2.44) * .95, .38, 2.46)], .015, M, blk, 7)
        # ribs down the back, and a net with somebody's kit in it
        for y in (-2.6, -1.5, -.42): [tube([(X(s, z0) * .97, y, z0), (X(s, z1) * .97, y, z1)], .026, M, dk, 5) for z0, z1 in ((1.04, 1.62), (1.62, 2.62))]
    wall((-1.10, .80, 2.615), (1.10, .80, 2.615), (1.10, -2.92, 2.615), (-1.10, -2.92, 2.615), rgb('#5E5546')); wall((1.24, -2.87, 1.04), (-1.24, -2.87, 1.04), (-1.24, -2.87, 2.66), (1.24, -2.87, 2.66), tan); wall((-1.12, .95, 1.04), (-1.12, -2.88, 1.04), (1.12, -2.88, 1.04), (1.12, .95, 1.04), dk)
    for s in (-1, 1):      # past the door: the corner down to the dash, and the strip between the windshield's post and the wall
        q = [(X(s, 1.04), .72, 1.04), (X(s, 1.04), 1.14, 1.04), (X(s, 1.62) * 1.0, 1.14, 1.62), (X(s, 1.62), .72, 1.62)]; wall(*(q if s < 0 else q[::-1]), tan); q = [(X(s, 1.62), .72, 1.62), (X(s, 1.62), 1.14, 1.62), (X(s, 2.02), 1.14, 2.02), (X(s, 2.62), .72, 2.62)]; wall(*(q if s < 0 else q[::-1]), tan)
        q = [(s * .97, 1.10, 1.96), (s * 1.22, 1.10, 1.96), (s * 1.22, .60, 2.64), (s * .97, .60, 2.64)]; wall(*(q if s > 0 else [q[1], q[0], q[3], q[2]]), dk)
    # quilted pads overhead, the ring of the hatch, handles, the lamp
    for x in (-.70, .0, .70):
        for y in (.30, -1.0, -1.65, -2.3): cbox((x, y, 2.60), (.62, .50 if y > 0 else .58, .045), M, rgb('#6B6048'), ch=.02); [tube([(x + a * .16, y + b * .14, 2.575), (x + a * .16, y + b * .14, 2.582)], .014, M, dk, 6, caps=True) for a in (-1, 1) for b in (-1, 1)]
    a = np.linspace(0, 2 * math.pi, 25); tube(np.stack([.44 * np.cos(a), -.36 + .44 * np.sin(a), np.full(25, 2.59)], 1), .034, M, steel, 7); cbox((0, .04, 2.575), (.16, .07, .03), M, blk, ch=.008); cbox((0, .04, 2.556), (.11, .045, .012), M, rgb('#D8CFB4'), ch=.003)
    # round the windshield: the sill, the posts, the brow
    lo, hi = np.array([0, 1.075, 2.015]), np.array([0, .628, 2.625]); at = lambda x, t: lo + (hi - lo) * t + [x, 0, 0]; n = np.array([0, -.807, -.591])
    for x0, x1, w in ((0, 0, .055), (-1.0, -.96, .06), (1.0, .96, .06)): tube([at(x0, -.05), at(x1, 1.02)], w, M, dk, 8)
    for x0, x1 in ((-.95, -.06), (.06, .95)):
        fr = [at(x0, .02), at(x1, .02), at(x1, .98), at(x0, .98), at(x0, .02)]; tube([q + n * .03 for q in fr], .022, M, blk, 6)
        for k in range(4): [tube([fr[k] * (1 - t) + fr[k + 1] * t + n * .045, fr[k] * (1 - t) + fr[k + 1] * t + n * .065], .010, M, steel, 6, caps=True) for t in (.08, .36, .64, .92)]
        tube([at((x0 + x1) / 2 + .1, .99) + n * .05, at((x0 + x1) / 2 - .16, .30) + n * -.03], .007, M, blk, 5)
    cbox((0, .60, 2.60), (2.0, .10, .09), M, tan, ch=.03); [cbox((e * .48, .52, 2.555), (.46, .17, .022), M, dk, (-.5 if e < 0 else -.12, 0, 0), ch=.01) for e in (-1, 1)]
    # the dash: a deep shelf, a front that leans to you, a rolled edge
    top = [(1.08, 2.02), (.80, 1.985), (.735, 1.95), (.72, 1.90), (.79, 1.60), (.92, 1.42), (.95, 1.04)]
    for (ya, za), (yb, zb) in zip(top, top[1:]): wall((-1.10, yb, zb), (1.10, yb, zb), (1.10, ya, za), (-1.10, ya, za), rgb('#4A443A') if za > 1.93 else rgb('#5C5344'))
    tube([(-1.08, .728, 1.925), (1.08, .728, 1.925)], .030, M, blk, 9); D = lambda x, z, d=0.: np.array([x, np.interp(z, [1.60, 1.90], [.79, .72]) - d, z]); tl = (-.229, 0, 0)
    def dial(x, z, R, a, col='#D9D4C2'):
        o = D(x, z); w = np.array([0, -.974, -.227]); up = np.array([0, -.227, .974]); tube([o, o + w * .022], R, M, blk, 20); tube([o + w * .022, o + w * .024], [R, R * .86], M, steel, 20); tube([o + w * .010, o + w * .0125], R * .88, M, rgb('#12120F'), 20, caps=True)
        for q in np.linspace(-2.2, 2.2, 9): v = np.array([1., 0, 0]) * math.sin(q) + up * math.cos(q); tube([o + w * .0135 + v * R * .66, o + w * .0135 + v * R * .80], .0024, M, rgb(col), 4)
        v = np.array([1., 0, 0]) * math.sin(a) + up * math.cos(a); tube([o + w * .016 - v * R * .15, o + w * .016 + v * R * .70], [.0035, .0012], M, rgb('#E2572B'), 4)
    cbox(D(-.50, 1.77, .0), (.62, .035, .27), M, dk, tl, ch=.012); dial(-.60, 1.79, .072, -.5); dial(-.42, 1.79, .072, .35); [dial(x, z, .034, q) for x, z, q in ((-.75, 1.84, .2), (-.75, 1.74, -.7), (-.27, 1.84, .9), (-.27, 1.74, .1))]
    for i in range(7): o = D(-.72 + i * .072, 1.655, .012); tube([o, o + [0, -.012, 0]], .011, M, steel, 7); tube([o + [0, -.01, 0], o + [0, -.032, .014 if i % 3 else -.014]], .004, M, worn, 5, caps=True)
    # the middle: radio over radio, a handset on its coiled cord, a screen, switches under red guards
    cbox(D(.03, 1.765, .03), (.42, .10, .30), M, blk, tl, ch=.012); cbox(D(.03, 1.84, .085), (.37, .012, .11), M, web, tl, ch=.006); cbox(D(.03, 1.70, .085), (.37, .012, .13), M, rgb('#2C2E27'), tl, ch=.006); cbox(D(-.05, 1.85, .095), (.15, .006, .045), M, rgb('#1A2A1C'), tl, ch=0); cbox(D(.03, 1.71, .094), (.24, .006, .10), M, rgb('#101C22'), tl, ch=0)
    for x, z, R in ((.08, 1.85, .018), (.14, 1.85, .018), (.19, 1.855, .012), (-.13, 1.80, .012), (.19, 1.81, .012), (.19, 1.74, .014), (.19, 1.68, .014)): o = D(x, z, .09); tube([o, o + [0, -.026, -.006]], [R, R * .85], M, rgb('#0F0F0E'), 12, caps=True); cbox(o + [0, -.028, -.004], (.003, .002, R * 1.2), M, worn, ch=0)
    for i in range(4): cbox(D(-.10 + i * .035, 1.795, .092), (.022, .008, .016), M, rgb('#3A3A34'), tl, ch=.002)
    q = np.linspace(0, 1, 70); tube(np.stack([.27 + .06 * q + .012 * np.cos(q * 95), .62 + .05 * np.sin(q * 3) + .012 * np.sin(q * 95), 1.80 - .30 * np.sin(q * math.pi) * .9 - .02 * q], 1), .0035, M, blk, 4); cbox((.335, .675, 1.80), (.05, .055, .19), M, blk, (.1, 0, .1), ch=.018); [tube([(.335, .655, z), (.335, .632, z)], .029, M, blk, 12, caps=True) for z in (1.73, 1.87)]
    # your side: a bar to hold on to, a steel lid somebody scratched, a clipboard, a cup in a ring, tape
    tube([D(.50, 1.86, 0), D(.50, 1.86, .06), D(.92, 1.86, .06), D(.92, 1.86, 0)], .016, M, blk, 8); cbox(D(.71, 1.70, .004), (.46, .02, .19), M, dk, tl, ch=.01); tube([D(.71, 1.775, .015), D(.71, 1.775, .03)], .014, M, steel, 10, caps=True); [tube([D(.60 + i * .035, 1.665, .0155), D(.60 + i * .035 + (.03 if i == 4 else .004) - (.15 if i == 4 else 0), 1.725, .0155)], .0016, M, rgb('#A89F8A'), 4) for i in range(5)]
    cbox((.62, .93, 2.022), (.23, .30, .008), M, rgb('#6B4E33'), (-.10, 0, .22), ch=.002); cbox((.62, .925, 2.029), (.205, .265, .004), M, rgb('#D6CFBC'), (-.10, 0, .25), ch=0); [cbox((.62 - .02 * math.sin(.25), .985 - i * .028, 2.035 - i * -.0002 + (.985 - .925 - i * .028) * .0), (.15 - (i * 7 % 5) * .015, .004, .002), M, rgb('#57534A'), (-.10, 0, .25), ch=0) for i in range(6)]; tube([(.27, .86, 2.0), (.27, .86, 2.09)], [.034, .040], M, rgb('#8D9290'), 14, caps=True); tube([(.27, .86, 2.075), (.27, .86, 2.092)], .036, M, rgb('#2A1A10'), 14, caps=True)
    # a little horse cut from rock salt, stuck down over the wheel for luck
    h = np.array([-.22, .88, 2.0]); wh = rgb('#EFE6DC'); [tube([h + [a, b, 0], h + [a * .9, b * .8, .035]], .006, M, wh, 6, caps=True) for a in (-.011, .011) for b in (-.024, .024)]; tube([h + [0, -.034, .044], h + [0, 0, .046], h + [0, .032, .050]], [.013, .017, .015], M, wh, 9, caps=True); tube([h + [0, .028, .055], h + [0, .044, .082], h + [0, .040, .088], h + [0, .068, .076]], [.012, .009, .010, .005], M, wh, 8, caps=True); tube([h + [0, -.036, .050], h + [0, -.050, .030]], [.006, .002], M, wh, 6)
    # between the seats: the hump, the gear levers, a rifle in its clip, a red bottle for fires
    cbox((0, .10, 1.24), (.34, 1.35, .42), M, rgb('#4E473B'), ch=.05); [(tube([(x, .42, 1.44), (x + .01, .40, 1.62), (x + .01, .37, 1.70)], .009, M, steel, 7), tube([(x + .01, .37, 1.69), (x + .01, .362, 1.735)], [.020, .024], M, blk, 10, caps=True), tube([(x, .42, 1.45), (x, .42, 1.50)], [.05, .016], M, blk, 10)) for x in (-.07, .06)]
    cbox((.05, .02, 1.47), (.16, .26, .05), M, web, ch=.02); tube([(.135, .78, 1.46), (.135, .70, 2.02)], .011, M, blk, 8); tube([(.135, .775, 1.50), (.135, .74, 1.74)], .021, M, rgb('#24231F'), 8); cbox((.135, .80, 1.36), (.035, .10, .24), M, rgb('#24231F'), (.12, 0, 0), ch=.01); cbox((.135, .71, 1.70), (.05, .05, .03), M, steel, ch=.006)
    tube([(.0, -.66, 1.05), (.0, -.66, 1.12), (.0, -.66, 1.42), (.0, -.66, 1.48), (0, -.66, 1.52)], [.055, .066, .066, .045, .016], M, rgb('#A32A1E'), 14, caps=True); cbox((0, -.62, 1.55), (.02, .11, .02), M, blk, (.3, 0, 0), ch=.004)
    # the seats: tube frames, webbing over pads, a headrest, belts that hang
    for x in (-.52, .52):
        cbox((x, -.10, 1.44), (.50, .52, .11), M, web, (.06, 0, 0), ch=.045); cbox((x, -.41, 1.80), (.48, .11, .68), M, web, (.16, 0, 0), ch=.045); cbox((x, -.48, 2.24), (.30, .09, .18), M, web, (.12, 0, 0), ch=.035)
        for e in (-1, 1): tube([(x + e * .26, .14, 1.38), (x + e * .26, -.38, 1.40), (x + e * .25, -.50, 2.12)], .017, M, blk, 7); tube([(x + e * .24, .10, 1.05), (x + e * .26, .12, 1.38)], .016, M, blk, 6); tube([(x + e * .24, -.36, 1.05), (x + e * .26, -.36, 1.40)], .016, M, blk, 6); q = [(x + e * .13, -.37, 2.10), (x + e * .13, -.32, 1.90), (x + e * .16, -.30, 1.62), (x + e * .20, -.18, 1.51)]; [face([np.array(p) + [-.022, 0, .0], np.array(p) + [.022, 0, 0], np.array(p2) + [.022, 0, 0], np.array(p2) + [-.022, 0, 0]], rgb('#2E2D24')) for p, p2 in zip(q, q[1:])]
        [cbox((x + k * .12, -.352, 1.80), (.012, .012, .56), M, rgb('#3C3D2C'), (.16, 0, 0), ch=.004) for k in (-1, 0, 1)]
    # the back: the pump you're bringing, strapped in its crate; water, a tool roll, a coat, a net on the wall
    cbox((-.28, -1.95, 1.42), (.86, 1.10, .70), 'wood', rgb('#7A6040'), ch=.015); [cbox((-.28 + e * .40, -1.95, 1.42), (.08, 1.13, .74), 'wood', rgb('#6A5236'), ch=.008) for e in (-1, 1)]; [cbox((-.28, -1.95 + e * .36, 1.785), (.90, .05, .012), M, web, ch=.002) for e in (-1, 1)]; [cbox((-.28, -1.95 + e * .36, 1.42), (.90, .05, .74), M, web, ch=.004) for e in (-1, 1)]; cbox((-.28, -1.392, 1.46), (.34, .01, .16), M, rgb('#D9D2C0'), ch=0); [cbox((-.28, -1.385, 1.50 - i * .035), (.26 - i * .05, .004, .012), M, rgb('#4A2A22'), ch=0) for i in range(3)]
    for k in range(2): cbox((.72, -1.55 - k * .24, 1.27), (.36, .17, .46), M, rgb('#5D6247'), ch=.03); tube([(.62, -1.55 - k * .24, 1.52), (.82, -1.55 - k * .24, 1.52)], .013, M, blk, 6)
    cbox((.70, -2.42, 1.20), (.42, .60, .30), M, rgb('#6E6448'), (0, 0, .1), ch=.08); tube([(.42, -2.1, 1.60), (.98, -2.1, 1.62)], .075, M, rgb('#574C38'), 10, caps=True); cbox((-.80, -1.02, 2.02), (.10, .34, .70), M, rgb('#7A7052'), (0, .1, 0), ch=.045)
def truckhelm():      # its steering wheel, turning round y, the driver on the -y side
    M = 'cloth'; blk = rgb('#1A1917'); a = np.linspace(0, 2 * math.pi, 37); tube(np.stack([.215 * np.cos(a), 0 * a, .215 * np.sin(a)], 1), .0165, M, blk, 9); tube([(0, .30, 0), (0, .03, 0)], .024, M, rgb('#2E2B26'), 10); tube([(0, .035, 0), (0, -.012, 0), (0, -.02, 0)], [.055, .052, .036], M, blk, 16, caps=True)
    for q in (math.pi / 2, math.pi * 7 / 6, math.pi * 11 / 6): tube([(.04 * math.cos(q), .015, .04 * math.sin(q)), (.12 * math.cos(q), .018, .12 * math.sin(q)), (.212 * math.cos(q), 0, .212 * math.sin(q))], [.017, .012, .011], M, rgb('#3A372F'), 7)
    q = np.linspace(.3, 1.1, 14); tube(np.stack([.215 * np.cos(q), 0 * q, .215 * np.sin(q)], 1), .0195, M, rgb('#6E6148'), 9)
def citymodel():      # Karsa on Harrow's table, a hundred and fifty times smaller: 2.4 m square, its middle at 0, north toward +y
    import city, shapely
    from shapely.geometry import box; P = city.plan(); k = 1 / 150; r = random.Random(9); q = lambda x, z, y=0.: ((x - 180) * k, (z - 180) * k, y * k)
    def tile(g, y, mat, col, d=.0):
        for h in (g.geoms if hasattr(g, 'geoms') else [g]):
            if h.is_empty or h.geom_type != 'Polygon': continue
            for t in shapely.constrained_delaunay_triangles(h).geoms: c = list(t.exterior.coords)[:3]; c = c if shapely.LinearRing(c).is_ccw else c[::-1]; put(mat, [[q(x, z, y) for x, z in c]], rgb(col))
    square = box(0, 0, 360, 360); river = city.RIVER.intersection(square); tile(square.difference(river), 0, 'cloth', '#B49A6E'); tile(river, -2.4, 'cloth', '#7E7350')
    for w in ((0, -1.4), (0, 1.4)): pass
    for x0, y0, x1, y1 in ((-1.2, -1.2, 1.2, -1.2), (1.2, -1.2, 1.2, 1.2), (1.2, 1.2, -1.2, 1.2), (-1.2, 1.2, -1.2, -1.2)): put('cloth', [[(x0, y0, -.05), (x1, y1, -.05), (x1, y1, 0)], [(x0, y0, -.05), (x1, y1, 0), (x0, y0, 0)]], rgb('#8C7650'))
    for _, g in P['roads']: tile(g.intersection(square), .35, 'cloth', '#8E8778')
    for g in P['lanes']: tile(g.intersection(square), .3, 'cloth', '#A48C64')
    def block(g, h, col): x0, z0, x1, z1 = g.bounds; a, b, c = q((x0 + x1) / 2, (z0 + z1) / 2, h / 2); cbox((a, b, c), ((x1 - x0) * k, (z1 - z0) * k, h * k), 'cloth', rgb(col, r.uniform(.9, 1.07)), ch=.0016)
    for h in P['houses']:
        e = 3.1 * h['floors'] + .8; g = h['at']; col = r.choice(('#D9C7A2', '#CDB890', '#C7B596', '#D3BE9C')); block(g, e, col); x0, z0, x1, z1 = g.bounds; block(box(x0 + .8, z0 + .8, x0 + 3.4, z0 + 3.4), e + 2.2, '#BDA981')
    gold = '#C98A3A'
    for n, g, h, kind in P['places']:
        x0, z0, x1, z1 = g.bounds; cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
        if n == 'Clock Tower Square': tile(g, .5, 'cloth', '#B7AD96'); block(box(177.4, 173.4, 182.6, 178.6), 23, gold); block(box(178.4, 174.4, 181.6, 177.6), 27, '#8E5A2A')
        elif n == 'Football field': tile(g, .5, 'cloth', '#8A8F56'); [block(box(cx - 3, zz, cx + 3, zz + .5), 2.4, '#E6DEC8') for zz in (z0 + 1, z1 - 1.5)]
        elif n == 'Bus yard': tile(g, .5, 'cloth', '#7E776A'); [block(box(x0 + 3 + i * 4.6, z0 + 4, x0 + 5.8 + i * 4.6, z0 + 15), 3.2, '#B4562E') for i in range(5)]
        elif n == 'Water tower': [block(box(cx + a * 3.4 - .5, cz + b * 3.4 - .5, cx + a * 3.4 + .5, cz + b * 3.4 + .5), 18, '#8E8A80') for a in (-1, 1) for b in (-1, 1)]; tube(np.array([q(cx, cz, 17), q(cx, cz, 21), q(cx, cz, 26)]), 5 * k, 'cloth', rgb(gold), 16, small=False, caps=True)
        elif n == 'Radio mast': [tube(np.array([q(cx + a, cz + b, 0), q(cx + a * .4, cz + b * .4, 20), q(cx, cz, 38)]), .5 * k, 'cloth', rgb(gold), 5, small=False) for a, b in ((-3, -2), (3, -2), (0, 3))]
        elif n == 'Embassy': [block(box(*e), 4, '#CFC6B0') for e in ((x0, z0, x1, z0 + 1), (x0, z1 - 1, x1, z1), (x0, z0, x0 + 1, z1), (x1 - 1, z0, x1, z1))]; block(box(x0 + 16, z0 + 6, x1 - 12, z1 - 6), h, gold)
        elif n == 'Old fort': [block(box(*e), 9, gold) for e in ((x0, z0, x1, z0 + 3), (x0, z1 - 3, x1, z1), (x0, z0, x0 + 3, z1), (x1 - 3, z0, x1, z1))]; [block(box(a - 2.6, b - 2.6, a + 2.6, b + 2.6), 13, '#B9803A') for a in (x0 + 2, x1 - 2) for b in (z0 + 2, z1 - 2)]
        elif n == 'Covered market': [block(box(x0 + i * 10, z0, x0 + i * 10 + 9, z1), 5 + i % 2 * 1.6, gold) for i in range(6)]
        else: block(g, h, gold); block(box(cx - 2, cz - 2, cx + 2, cz + 2), h + 2.4, '#B9803A')
    # outside the gate: the base, in green
    def out(x0, z0, x1, z1, h, col): a, b, c = (x0 + x1) / 2, (z0 + z1) / 2, h; cbox(q(a, b, c / 2), ((x1 - x0) * k, (z1 - z0) * k, h * k), 'cloth', rgb(col), ch=.001)
def tableflag(col):      # a pin with a pennant: 13 cm tall, stuck in at 0
    tube(np.array([(0, 0, 0), (0, 0, .07), (0, 0, .14)]), .0022, 'metal', rgb('#D8D2C2'), 6); n = 7
    for i in range(n):
        a, b = i / n, (i + 1) / n; y = lambda t: .006 * math.sin(t * 7); w = lambda t: .024 * (1 - t); p = [(a * .075, y(a), .115 - w(a)), (b * .075, y(b), .115 - w(b)), (b * .075, y(b), .115 + w(b)), (a * .075, y(a), .115 + w(a))]
        for t in ((0, 1, 2), (0, 2, 3)): put('cloth', [[p[m] for m in t]], rgb(col)); put('cloth', [[(p[m][0], p[m][1] + .0008, p[m][2]) for m in t[::-1]]], rgb(col))
    hull(np.array([[math.cos(a) * s, math.sin(a) * s, z] for z, s in ((0, .012), (.006, .010)) for a in np.linspace(0, 5.6, 9)]), 'cloth', rgb(col))
def flagours(): tableflag('#3F9A6E')
def flagheld(): tableflag('#C23B2E')
def flagjob(): tableflag('#F0B63C')

def bagwall():      # two metres of sandbags, along x, to put where you like
    G.bags(0, 0, math.pi / 2, 2.2, 6, 5)
def mine():      # a mine on two legs with its wire, facing +y
    cbox((0, 0, .14), (.24, .05, .13), 'cloth', rgb('#5A6040'), ch=.012); [tube([(s * .07, 0, .09), (s * .09, .03, .04), (s * .11, .05, 0)], .005, 'metal', rgb('#2C2B28'), 5) for s in (-1, 1)]; tube([(0, -.03, .2), (.05, -.2, .05), (.02, -.6, .01)], .004, 'metal', rgb('#B03A2A'), 5)
def roadbomb():      # what's under a road that wasn't there yesterday: turned earth, a shell, a wire off to the side
    r = random.Random(5)
    for i in range(46): a = r.uniform(0, 6.28); d = r.random() ** .6 * .62; e = r.uniform(.05, .13) * (1.2 - d); hull(np.random.default_rng(i).normal(0, .6, (8, 3)) * e + (math.cos(a) * d, math.sin(a) * d, .10 * (1 - d) + .02), 'cloth', rgb('#7E6B4C', r.uniform(.75, 1.15)))
    tube([(-.34, .05, .17), (0, .02, .21), (.34, 0, .16)], .08, 'metal', rgb('#4F5A3C'), 12, caps=True); tube([(.34, 0, .16), (1.3, .5, .02), (3.4, .7, .015), (6.5, 1.4, .02)], .008, 'cloth', rgb('#B03A2A'), 5); cbox((.06, -.1, .29), (.09, .05, .03), 'cloth', rgb('#20201E'), ch=.004)
ALL = dict(bagwall=bagwall, mine=mine, roadbomb=roadbomb, citymodel=citymodel, flagours=flagours, flagheld=flagheld, flagjob=flagjob, doorwood=doorwood, doorsheet=doorsheet, sill=sill, charge=charge, crate=crate, chute=chute, drone=drone, blade=prop_, firedrum=firedrum, smokecan=smokecan, popfoe=popfoe, pophost=pophost, popfoot=popfoot, roadcar=roadcar, sparetire=sparetire, ruck=ruck, jumpplane=jumpplane, jumpprop=jumpprop, guntruck=guntruck, truckwheel=truckwheel, truckcabin=truckcabin, truckhelm=truckhelm)

def make(f):
    G.parts.clear(); f(); d = {}
    for (m, b, kind), l in G.parts.items(): d.setdefault(m, []).extend(l)
    return {m: tuple(np.concatenate([q[k] for q in l]) for k in range(4)) for m, l in d.items()}

if __name__ == '__main__':
    out = open(sys.argv[1], 'wb'); out.write(b'WPR1' + struct.pack('<I', len(ALL))); soups = {}
    for name, f in ALL.items():
        d = make(f); soups[name] = d; out.write(struct.pack('<B', len(name)) + name.encode() + struct.pack('<B', len(d))); tot = 0
        for m, (T, N, ax, C) in d.items():
            n = len(T); p = T.reshape(-1, 3); q = N.reshape(-1, 3); w = np.repeat(np.array([0, 57, 127])[ax], 3); c = C.reshape(-1, 3)
            v = np.c_[np.round(p, 4), np.round(q * 127), w, np.round(np.clip(c, 0, 1) * 255)]; u, ix = np.unique(v, axis=0, return_inverse=True); ix = ix.ravel().reshape(-1, 3)[:, ::-1].ravel(); assert len(u) < 65536      # y and z change places below, which turns every triangle over: turn them back
            out.write(struct.pack('<BII', G.MATS.index(m), len(u), len(ix)))
            rec = np.zeros(len(u), dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('t', 'u1', 4)]); rec['p'] = u[:, [0, 2, 1]]; rec['n'] = u[:, [3, 5, 4, 6]]; rec['t'][:, :3] = u[:, 7:]; rec['t'][:, 3] = 255
            out.write(rec.tobytes() + ix.astype('<u2').tobytes()); tot += n
        print(name, tot, 'triangles', list(d))
    out.close()
    if '--render' in sys.argv:
        import bpy
        from mathutils import Vector as V
        bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 24; s.cycles.use_denoising = True; W = bpy.data.worlds.new('w'); s.world = W; W.use_nodes = True; W.node_tree.nodes['Background'].inputs[0].default_value = (.6, .65, .75, 1)
        mt = bpy.data.materials.new('v'); mt.use_nodes = True; c = mt.node_tree.nodes.new('ShaderNodeVertexColor'); c.layer_name = 'c'; mt.node_tree.links.new(c.outputs[0], mt.node_tree.nodes['Principled BSDF'].inputs[0])
        at = dict(truckcabin=(0, 12, 0), truckhelm=(0, 9, 1), bagwall=(5, 5, 0), mine=(5, 4, 0), roadbomb=(6, 3, 0), citymodel=(0, 6, 1), flagours=(-.3, 6, 1.02), flagheld=(.3, 6.3, 1.02), flagjob=(0, 5.6, 1.02), doorwood=(-4.2, 0, 0), doorsheet=(-2.8, 0, 0), sill=(0, 0, 0), charge=(1.7, 0, 1), crate=(3, 0, 0), chute=(3, 0, 0), drone=(1.9, 0, 2), blade=(2.4, 0, 1.6), firedrum=(4.6, 0, 0), smokecan=(1.5, 0, .1), popfoe=(-3, -3, 0), pophost=(-2, -3, 0), popfoot=(-3, -3, 0), roadcar=(2, -2, 0), sparetire=(4.2, -3, .5), ruck=(-1, -3, .4), jumpplane=(0, 30, 6), jumpprop=(3.2, -3, 1.5), guntruck=(0, -60, 0), truckwheel=(3, -60, 0))
        for name, d in soups.items():
            for T, N, ax, C in d.values():
                me = bpy.data.meshes.new(name); me.from_pydata((T.reshape(-1, 3) + at[name]).tolist(), [], np.arange(len(T) * 3).reshape(-1, 3).tolist()); l = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); C = np.asarray(C, float); C = np.where(C > .04, ((C + .055) / 1.055) ** 2.4, C / 12.92)
                l.data.foreach_set('color', np.concatenate([C.reshape(-1, 3), np.ones((len(T) * 3, 1))], 1).astype('f').ravel()); me.materials.append(mt); s.collection.objects.link(bpy.data.objects.new(name, me))
        L = bpy.data.lights.new('s', 'SUN'); L.energy = 4; L.angle = .02; q = bpy.data.objects.new('s', L); s.collection.objects.link(q); q.rotation_euler = V((-.4, -.7, .6)).to_track_quat('Z', 'Y').to_euler()
        K = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(K); s.camera = K; K.location = (0, -9.5, 2.6); K.rotation_euler = (V((.4, 0, 2.2)) - K.location).to_track_quat('-Z', 'Y').to_euler(); K.data.lens = 30
        s.render.resolution_x = 1800; s.render.resolution_y = 1000; s.render.filepath = sys.argv[sys.argv.index('--render') + 1]; bpy.ops.render.render(write_still=True)
