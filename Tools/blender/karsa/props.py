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
def celldoor():      # iron bars on a frame, hinge at x 0, a meter wide
    iron = rgb('#4A443C')
    for z in (.06, 1.05, 2.06): cbox((.5, 0, z), (1.0, .03, .07), 'metal', iron, ch=.006)
    for i in range(8): tube([(.04 + i * .131, 0, .04), (.04 + i * .131, 0, 1.0), (.04 + i * .131, 0, 2.08)], .011, 'metal', rgb('#5A5046'), 8)
    cbox((.9, 0, 1.06), (.16, .07, .2), 'metal', rgb('#332E28'), ch=.012); cbox((.9, -.045, 1.02), (.02, .02, .05), 'metal', rgb('#8E8A80'), ch=.002)
def cell():      # the back of the fort's hall: x 0..8.8 along the bars (y 0), the wall behind them at y 3.2. The doorway is 2.6..3.6
    r = random.Random(9); iron = rgb('#4A443C'); H = 2.5
    def bars(x0, y0, x1, y1):
        L = math.hypot(x1 - x0, y1 - y0); n = max(1, round(L / .13)); a = math.atan2(y1 - y0, x1 - x0)
        for z in (.07, 1.2, H - .05): cbox(((x0 + x1) / 2, (y0 + y1) / 2, z), (L, .035, .07), 'metal', iron, (0, 0, a), ch=.006)
        for i in range(n + 1): t = i / n; x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t; tube([(x, y, 0), (x + r.gauss(0, .004), y, H / 2), (x, y, H)], .011, 'metal', rgb('#5A5046', r.uniform(.85, 1.15)), 8)
    bars(0, 0, 2.6, 0); bars(3.6, 0, 7.0, 0); bars(8.0, 0, 8.8, 0); bars(4.4, .02, 4.4, 3.2); [cbox((x, 0, H / 2 + .1), (.08, .08, H + .2), 'metal', iron, ch=.01) for x in (0, 2.56, 3.64, 4.4, 6.96, 8.04, 8.8)]; cbox((3.1, 0, 2.3), (1.0, .035, .4), 'metal', iron, ch=.006)
    # a mattress nobody would choose, a blanket, a bucket, a bowl, straw, and the days somebody before you counted
    for x0, c in ((.75, '#8E8468'), (7.9, '#7A7460')): cbox((x0, 2.05, .09), (.86, 1.9, .16), 'cloth', rgb(c), ch=.05); cbox((x0 + .04, 1.7, .185), (.8, 1.0, .05), 'cloth', rgb('#5E5A48'), (.02, 0, .08), ch=.02); cbox((x0, 2.78, .2), (.5, .3, .09), 'cloth', rgb('#9A9078'), ch=.04)
    tube([(4.0, 2.8, 0), (4.0, 2.8, .16), (4.0, 2.8, .32)], [.12, .14, .16], 'metal', rgb('#6E726C'), 16); a = np.linspace(0, math.pi, 9); tube(np.stack([4.0 + .16 * np.cos(a), np.full(9, 2.8), .32 + .13 * np.sin(a)], 1), .005, 'metal', iron, 5); tube([(2.0, .5, .01), (2.0, .5, .03), (2.0, .5, .06)], [.05, .08, .10], 'metal', rgb('#8E8A80'), 14, caps=True)
    for i in range(110): x, y, q = r.uniform(.2, 4.2), r.uniform(.3, 3.1), r.uniform(0, 3.1); L = r.uniform(.06, .17); cbox((x, y, .008 + r.random() * .012), (L, .006, .004), 'cloth', rgb('#B59A5E', r.uniform(.7, 1.15)), (0, r.gauss(0, .06), q), ch=0)
    for k in range(9):
        for i in range(4): cbox((1.7 + k * .17 + i * .028, 3.12, 1.42 - k // 5 * .0 + r.gauss(0, .006)), (.008, .012, .13), 'plaster', rgb('#E8DCC4'), (0, r.gauss(0, .07), 0), ch=0)
        if k < 8: cbox((1.742 + k * .17, 3.118, 1.42), (.15, .012, .008), 'plaster', rgb('#E8DCC4'), (0, .5, 0), ch=0)
    tube([(.3, 3.05, 1.0), (.42, 2.9, .6), (.5, 2.7, .24)], .012, 'metal', iron, 6); hull(np.array([[math.cos(a) * .05 + .3, 3.1, 1.0 + math.sin(a) * .05] for a in np.linspace(0, 5.5, 8)] + [[.3, 3.02, 1.0]]), 'metal', iron)
def guarddesk():      # his table: the cards, the tea, a lamp that's out, your things in a crate beside it
    wood = rgb('#6E5638'); cbox((0, 0, .76), (1.3, .75, .045), 'wood', wood, ch=.008); [cbox((x, y, .37), (.06, .06, .74), 'wood', rgb('#5E4A30'), ch=.006) for x in (-.58, .58) for y in (-.31, .31)]; cbox((0, -.31, .66), (1.14, .03, .1), 'wood', wood, ch=.004); r = random.Random(3)
    for i in range(9): cbox((-.3 + i * .055, .05 + r.gauss(0, .05), .785 + i * .001), (.063, .089, .001), 'cloth', rgb('#E8E0CC'), (0, 0, r.gauss(0, .5)), ch=0)
    tube([(.35, .16, .785), (.35, .16, .81), (.35, .16, .87)], [.026, .03, .036], 'metal', rgb('#A8894A'), 14); tube([(.44, -.12, .785), (.44, -.12, .9), (.44, -.12, 1.0)], [.07, .05, .06], 'metal', rgb('#4F5A3C'), 14, caps=True); cbox((-.45, -.14, .81), (.2, .13, .05), 'metal', rgb('#2B2A26'), ch=.01); tube([(-.38, -.14, .83), (-.38, -.14, .95), (-.38, -.14, 1.1)], .004, 'metal', rgb('#2B2A26'), 5)
    cbox((.1, .72, .45), (.42, .42, .04), 'wood', wood, ch=.006); cbox((.1, .92, .72), (.42, .03, .36), 'wood', wood, ch=.006); [cbox((.1 + a * .18, .72 + b * .18, .22), (.035, .035, .44), 'wood', rgb('#5E4A30'), ch=0) for a in (-1, 1) for b in (-1, 1)]
def fallen():      # boots, a rifle with its nose in the ground, a helmet on top, two tags on a chain; about 1.25 m tall
    dark = rgb('#2A2925'); cbox((0, 0, .05), (.62, .42, .1), 'wood', rgb('#6E5638'), ch=.012)
    for s in (-1, 1): hull(np.array([(s * .1 + a * .046, -.1 + y, .10 + z) for a in (-1, 1) for y, z in ((-.14, 0), (-.15, .04), (-.06, .09), (.10, 0), (.10, .10))]), 'cloth', rgb('#6E5A40')); tube([(s * .1, .03, .16), (s * .1, .035, .25), (s * .1, .03, .34)], [.052, .05, .055], 'cloth', rgb('#76624A'), 12); cbox((s * .1, -.10, .108), (.1, .29, .02), 'cloth', rgb('#2E2A24'), ch=.004)
    tube([(0, .1, .09), (0, .1, .3), (0, .1, .52)], .011, 'metal', dark, 10); tube([(0, .1, .36), (0, .1, .48), (0, .1, .6)], .024, 'metal', rgb('#33322D'), 10); cbox((0, .1, .74), (.045, .07, .28), 'metal', dark, ch=.008); cbox((0, .02, .72), (.028, .11, .06), 'metal', dark, (.25, 0, 0), ch=.006); cbox((0, .035, .86), (.03, .09, .04), 'metal', dark, (-.3, 0, 0), ch=.006); cbox((0, .1, .99), (.036, .06, .24), 'metal', rgb('#33322D'), ch=.01)
    u, v = np.linspace(0, 2 * math.pi, 25), np.linspace(0, math.pi / 2, 9); P = lambda a, b, k=1: (math.cos(a) * math.cos(b) * .135 * k, .1 + math.sin(a) * math.cos(b) * .165 * k - .02, 1.10 + math.sin(b) * .15 * k)
    q = [[P(u[i], v[j]), P(u[i + 1], v[j]), P(u[i + 1], v[j + 1]), P(u[i], v[j + 1])] for i in range(24) for j in range(8)]; put('cloth', [[a[0], a[1], a[2]] for a in q] + [[a[0], a[2], a[3]] for a in q], rgb('#7E7050')); q = [[P(u[i], 0), P(u[i + 1], 0), P(u[i + 1], 0, .92), P(u[i], 0, .92)] for i in range(24)]; put('cloth', [[a[0], a[2], a[1]] for a in q] + [[a[0], a[3], a[2]] for a in q], rgb('#5A5038'))
    a = np.linspace(-2.6, 2.6, 13); tube(np.stack([.06 * np.sin(a), .05 - .0 * a, .82 - .1 * np.cos(a / 1.7)], 1), .0025, 'metal', rgb('#B8B4A8'), 4); [cbox((.01 * s, .012, .70 + s * .012), (.028, .003, .05), 'metal', rgb('#C8C4B8'), (0, .1 * s, 0), ch=.001) for s in (-1, 1)]
# ---------- month two (contractor build 6) ----------
def beam(a, b, w, h, mat, col, ch=.012):
    "a timber from a to b"
    a, b = np.array(a, float), np.array(b, float); d = b - a; L = np.linalg.norm(d); cbox(tuple((a + b) / 2), (w, L, h), mat, col, (math.asin(max(-1, min(1, d[2] / L))), 0, math.atan2(-d[0], d[1])), ch=ch)
def bridge():      # over the wash, along y: 13.4 long, 4.6 wide, the planks' top at 0
    r = random.Random(5)
    for i in range(48): y = -6.6 + (i + .5) * .275; cbox((r.gauss(0, .03), y, -.05 + r.gauss(0, .006)), (4.6 + r.gauss(0, .06), .262, .09), 'wood', rgb('#7A664A', r.uniform(.72, 1.12)), (r.gauss(0, .008), 0, r.gauss(0, .006)), ch=.01)
    for x in (-1.9, -.65, .65, 1.9): beam((x, -6.7, -.26), (x, 6.7, -.26), .26, .32, 'wood', rgb('#5A4630'))
    for x in (-2.18, 2.18): beam((x, -6.5, .09), (x, 6.5, .09), .2, .2, 'wood', rgb('#5E4A32')); [cbox((x * 1.03, y, .48), (.1, .1, .98), 'wood', rgb('#5E4A32', r.uniform(.85, 1.1)), (0, r.gauss(0, .02), 0), ch=.012) for y in np.linspace(-6.3, 6.3, 8)]; [beam((x * 1.03, -6.5, z), (x * 1.03, 6.5, z), .05, .12, 'wood', rgb('#6E5638')) for z in (.52, .92)]
    for y in (-3.4, 0, 3.4):
        for x in (-1.9, 1.9): tube([(x * 1.12, y, -2.0), (x * 1.05, y, -1), (x, y, -.4)], .15, 'wood', rgb('#54412C'), 9, small=False)
        beam((-2.3, y, -.5), (2.3, y, -.5), .22, .24, 'wood', rgb('#54412C')); beam((-2.1, y, -1.75), (1.9, y, -.65), .08, .16, 'wood', rgb('#5E4A32')); beam((2.1, y + .1, -1.75), (-1.9, y + .1, -.65), .08, .16, 'wood', rgb('#5E4A32'))
    for y in (-6.75, 6.75): cbox((0, y, -.6), (5.0, .5, 1.2), 'concrete', rgb('#8E8472'), ch=.05)
def bridgedown():      # what's left of it
    r = random.Random(6); burnt = rgb('#1F1A15')
    for s in (-1, 1):
        cbox((0, s * 6.75, -.6), (5.0, .5, 1.2), 'concrete', rgb('#6E6658'), ch=.05)
        for i in range(9): y = 6.45 - i * .275; q = max(0, i - 3); cbox((r.gauss(0, .06), s * y, -.05 - q * .05 + r.gauss(0, .01)), (4.6 - q * r.uniform(.1, .5), .25, .09), 'wood', rgb('#7A664A', r.uniform(.3, .9) * (1 - .08 * i)), (s * q * .05, r.gauss(0, .03), r.gauss(0, .04)), ch=.01)
        for x in (-1.9, -.65, .65, 1.9): beam((x, s * 6.7, -.26), (x + r.gauss(0, .2), s * r.uniform(3.4, 4.6), -r.uniform(.4, 1.1)), .26, .30, 'wood', rgb('#3A2D20'))
        for x in (-2.18, 2.18): beam((x, s * 6.5, .09), (x, s * 4.6, .0), .2, .2, 'wood', rgb('#4A3A28')); [cbox((x * 1.03, s * y, .46), (.1, .1, .96), 'wood', rgb('#5E4A32', .8), (r.gauss(0, .2), r.gauss(0, .2), 0), ch=.012) for y in (6.3, 4.9)]
    for i in range(34): a = np.array([r.uniform(-3, 3), r.uniform(-4.4, 4.4), r.uniform(-1.75, -1.3)]); q = r.uniform(0, 3.14); L = r.uniform(.5, 2.6); d = np.array([math.cos(q), math.sin(q), r.uniform(-.1, .5)]) * L / 2; beam(a - d, a + d, r.uniform(.08, .26), r.uniform(.05, .2), 'wood', rgb('#5A4630', r.uniform(.25, .95)))
    for x, y in ((-1.9, -3.4), (1.9, -3.4), (-1.9, 3.4), (1.9, 0)): tube([(x * 1.12, y, -2.0), (x * 1.06, y, -1.4), (x + r.gauss(0, .1), y, -r.uniform(.6, 1.0))], .15, 'wood', burnt, 9, small=False, caps=True)
def siteplan():      # a board on two stakes: this is where something could stand
    for x in (-.55, .55): cbox((x, .03, .72), (.07, .06, 1.44), 'wood', rgb('#6E5638'), ch=.008)
    cbox((0, 0, 1.1), (1.3, .03, .8), 'wood', rgb('#8A7250'), ch=.006); cbox((0, -.02, 1.1), (1.14, .008, .66), 'cloth', rgb('#3E5E86'), ch=0); w = rgb('#DCE6EE')
    for x0, z0, x1, z1 in ((-.4, .88, .4, .88), (.4, .88, .4, 1.22), (.4, 1.22, 0, 1.36), (0, 1.36, -.4, 1.22), (-.4, 1.22, -.4, .88), (-.12, .88, -.12, 1.08), (-.12, 1.08, .1, 1.08), (.1, 1.08, .1, .88)): beam((x0, -.027, z0), (x1, -.027, z1), .004, .012, 'cloth', w, ch=0) if abs(x1 - x0) < 1e-6 else cbox(((x0 + x1) / 2, -.027, (z0 + z1) / 2), (math.hypot(x1 - x0, z1 - z0), .004, .012), 'cloth', w, (0, -math.atan2(z1 - z0, x1 - x0), 0), ch=0)
    for x, y in ((-1.6, -1.2), (1.6, -1.2), (1.6, 1.6), (-1.6, 1.6)): cbox((x, y, .2), (.05, .05, .42), 'wood', rgb('#B5723A'), (r_(x), r_(y), 0), ch=.004)
    for a, b in (((-1.6, -1.2), (1.6, -1.2)), ((1.6, -1.2), (1.6, 1.6)), ((1.6, 1.6), (-1.6, 1.6)), ((-1.6, 1.6), (-1.6, -1.2))): tube([(*a, .34), ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, .30), (*b, .34)], .006, 'cloth', rgb('#E8D9A8'), 4)
def r_(v): return .05 * math.sin(v * 7)
def weights(x, y, z, L=1.9, plates=(.22, .2, .16), along=0):
    "a loaded bar"
    q = lambda t: (x + t, y, z) if not along else (x, y + t, z); tube([q(-L / 2), q(0), q(L / 2)], .014, 'metal', rgb('#8E8A80'), 8)
    for s in (-1, 1):
        for i, p in enumerate(plates): t = s * (L / 2 - .12 - i * .055); tube([q(t - .02), q(t), q(t + .02)], p, 'metal', rgb('#2C2B28' if i % 2 == 0 else '#3E3B34'), 22, caps=True)
def gym():      # 8 by 6 under a tarp: a bench, a rack, a bag, tyres, dumbbells
    r = random.Random(4); post = rgb('#6E5638')
    X, Y = np.meshgrid(np.linspace(-3.6, 3.6, 13), np.linspace(-2.7, 2.7, 9), indexing='ij'); [cbox((-3 + i * 1.5, -2 + j * 1.35, .03), (1.48, 1.33, .05), 'cloth', rgb('#2E2D2A', r.uniform(.85, 1.2)), ch=.006) for i in range(5) for j in range(4)]
    for x in (-3.8, 0, 3.8):
        for y in (-2.9, 2.9): tube([(x, y, 0), (x, y, 1.3), (x, y, 2.5)], .055, 'wood', post, 8, small=False)
    P = np.zeros((25, 13, 3))
    for i, x in enumerate(np.linspace(-4.1, 4.1, 25)):
        for j, y in enumerate(np.linspace(-3.2, 3.2, 13)): P[i, j] = (x, y, 2.95 - .10 * abs(y) + .10 * math.cos(x * 1.65) + .03 * math.sin(y * 2 + x))
    G.grid(P, 'cloth', np.array(rgb('#7E7A58')) * (.9 + .16 * noise2(P[..., 0] * .8 + 5, P[..., 1] * .8 + 9, 7, 3)[..., None]), both=True)
    # the bench and the bar over it
    cbox((-2.4, .2, .43), (.32, 1.3, .1), 'cloth', rgb('#7A2E22'), ch=.03); [cbox((-2.4, y, .2), (.3, .06, .4), 'metal', rgb('#3E3B34'), ch=.006) for y in (-.3, .7)]; [tube([(-2.4 + s * .5, .72, 0), (-2.4 + s * .5, .72, .6), (-2.4 + s * .5, .72, 1.12)], .025, 'metal', rgb('#3E3B34'), 8) for s in (-1, 1)]; weights(-2.4, .66, 1.08)
    # the rack for pull ups and squats
    for x in (-.55, .55): [tube([(x, y, 0), (x, y, 1.1), (x, y, 2.4)], .032, 'metal', rgb('#4F5A3C'), 8) for y in (1.2, 2.2)]; [tube([(x, 1.2, z), (x, 1.7, z), (x, 2.2, z)], .025, 'metal', rgb('#4F5A3C'), 6) for z in (.1, 2.38)]
    for y in (1.2, 2.2): tube([(-.55, y, 2.38), (0, y, 2.38), (.55, y, 2.38)], .022, 'metal', rgb('#8E8A80'), 8)
    weights(0, 1.12, 1.42, 1.9, (.22, .22, .22, .18))
    # the bag: canvas and tape on a chain
    beam((2.2, -2.9, 2.44), (2.2, 2.9, 2.44), .1, .14, 'wood', post); tube([(2.2, .3, 2.42), (2.2, .3, 2.2), (2.2, .3, 2.05)], .01, 'metal', rgb('#8E8A80'), 5); tube([(2.2, .3, .92), (2.2, .3, .96), (2.2, .3, 1.5), (2.2, .3, 2.0), (2.2, .3, 2.06)], [.10, .18, .185, .18, .10], 'cloth', rgb('#5E3B26'), 20, small=False, caps=True); [tube([(2.2, .3, z - .05), (2.2, .3, z), (2.2, .3, z + .05)], .19, 'cloth', rgb('#8E8A80'), 20) for z in (1.35, 1.6)]
    for i, (y, p) in enumerate(((-2.3, .09), (-2.0, .085), (-1.7, .08), (-1.4, .07), (-1.1, .06))): [tube([(-.2 + s * .1 - .03, y, .52), (-.2 + s * .1, y, .52), (-.2 + s * .1 + .03, y, .52)], p, 'metal', rgb('#2C2B28'), 6, caps=True) for s in (-1, 1)]; tube([(-.3, y, .52), (-.2, y, .52), (-.1, y, .52)], .014, 'metal', rgb('#8E8A80'), 6)
    cbox((-.2, -1.7, .4), (.46, 1.6, .05), 'wood', post, ch=.006); [cbox((-.2, y, .19), (.4, .06, .38), 'wood', post, ch=.006) for y in (-2.3, -1.1)]
    for i in range(3): G.tyre(3.0, -1.9, .16 + i * .27, (0, 0, i))
    cbox((3.55, 1.4, .5), (.5, .4, .06), 'wood', rgb('#7A664A'), ch=.006); cbox((3.55, 1.4, .24), (.44, .34, .46), 'wood', rgb('#6E5638'), ch=.01); cbox((3.55, 1.35, .6), (.3, .12, .16), 'metal', rgb('#2B2A26'), ch=.02); [tube([(3.46 + i * .18, 1.28, .6), (3.46 + i * .18, 1.285, .6), (3.46 + i * .18, 1.29, .6)], .045, 'metal', rgb('#8E8A80'), 12, caps=True) for i in (0, 1)]
def longgun(x, y, z, yaw=0, tip=0, col='#2A2925'):
    "a rifle seen on a rack, 0.9 m, muzzle up when tip is a quarter turn"
    R = G.rot(0, -tip, yaw); at = lambda *p: tuple(np.array([x, y, z]) + R @ np.array(p, float))
    for c, s, k in (((-.33, 0, -.02), (.22, .035, .10), '#3A2E20'), ((0, 0, .01), (.42, .045, .075), col), ((-.02, 0, -.10), (.05, .03, .16), col), ((.29, 0, .012), (.26, .04, .05), '#3A2E20'), ((-.12, 0, -.09), (.035, .03, .1), col), ((.02, 0, .075), (.16, .03, .04), '#191815')): cbox(at(*c), s, 'metal', rgb(k), (0, -tip, yaw), ch=.006)
    tube([at(.4, 0, .015), at(.5, 0, .015), at(.62, 0, .015)], .009, 'metal', rgb(col), 7)
def armory():      # a container with its long side open (toward -y): racks of rifles, crates, a workbench
    r = random.Random(2); L, D, H = 6.06, 2.44, 2.6; c = '#5B6B4C'
    n = 44
    for y, k in ((D / 2, 1.0),): [cbox((-L / 2 + (i + .5) * L / n, y + (.018 if i % 2 else -.018), H / 2), (L / n + .004, .03, H - .1), 'metal', rgb(c, .92 + .1 * (i % 2)), ch=0) for i in range(n)]
    for s in (-1, 1): [cbox((s * L / 2 + (.018 if i % 2 else -.018), -D / 2 + (i + .5) * D / 18, H / 2), (.03, D / 18 + .004, H - .1), 'metal', rgb(c, .92 + .1 * (i % 2)), ch=0) for i in range(18)]
    cbox((0, 0, H), (L + .08, D + .08, .08), 'metal', rgb(c, .9), ch=.01); cbox((0, 0, .06), (L, D, .1), 'wood', rgb('#6E5638'), ch=.01)
    for x in (-L / 2, L / 2):
        for y in (-D / 2, D / 2): cbox((x, y, H / 2), (.12, .12, H + .06), 'metal', rgb('#4A5840'), ch=.012)
    # the open side propped up as an awning
    for i in range(36): cbox((-L / 2 + (i + .5) * L / 36, -D / 2 - .72, H + .16 + (.014 if i % 2 else -.014)), (L / 36 + .004, 1.5, .03), 'metal', rgb(c, .9 + .1 * (i % 2)), (-.16, 0, 0), ch=0)
    for x in (-L / 2 + .1, L / 2 - .1): tube([(x, -D / 2, 1.5), (x, -D / 2 - .65, 2.05), (x, -D / 2 - 1.3, H - .02)], .02, 'metal', rgb('#8E8A80'), 6)
    # rifles upright on the back wall, more on the ends
    for z in (.62, 1.18): cbox((-.6, D / 2 - .16, z), (4.2, .10, .07), 'wood', rgb('#7A664A'), ch=.008)
    for i in range(15): longgun(-2.5 + i * .27, D / 2 - .24, .92, 0 if i % 3 else .06, math.pi / 2 - .04, ('#2A2925', '#33322D', '#3E3B34')[i % 3])
    for i in range(5): longgun(-1.9 + i * .9, D / 2 - .1, 1.86, 0, 0, '#2A2925'); [cbox((-1.9 + i * .9 + e, D / 2 - .08, 1.80), (.03, .12, .04), 'metal', rgb('#8E8A80'), ch=.003) for e in (-.2, .2)]
    cbox((2.2, .5, .92), (1.4, .8, .05), 'wood', rgb('#8A7250'), ch=.008); [cbox((2.2 + a * .62, .5 + b * .34, .5), (.07, .07, .84), 'wood', rgb('#6E5638'), ch=.006) for a in (-1, 1) for b in (-1, 1)]; longgun(2.2, .45, 1.0, .2, 0); cbox((2.7, .7, 1.02), (.2, .16, .14), 'metal', rgb('#B23A2A'), ch=.01); tube([(1.7, .7, .95), (1.7, .7, 1.02), (1.7, .7, 1.09)], .04, 'metal', rgb('#8A877C'), 12, caps=True)
    for x, y, z, k in ((-2.55, -.75, .11, .1), (-2.5, -.72, .51, -.05), (-1.55, -.8, .11, 0)): cbox((x, y, z + .19), (.86, .42, .36), 'metal', rgb('#4F5A3C'), (0, 0, k), ch=.012); cbox((x, y - .216, z + .2), (.5, .008, .07), 'cloth', rgb('#D8C98A'), (0, 0, k), ch=0); [cbox((x + e, y - .22, z + .3), (.06, .02, .08), 'metal', rgb('#8A877C'), (0, 0, k), ch=.003) for e in (-.3, .3)]
    for i in range(5): cbox((.1 + i * .17, -.85, .2), (.13, .28, .2), 'metal', rgb('#5A6040', r.uniform(.9, 1.1)), ch=.008)
    cbox((0, -D / 2 + .1, H - .12), (1.2, .1, .05), 'metal', rgb('#F2E8C8'), ch=.004)
def medtent():      # the field hospital: a white tent 9 long with a red cross you can see from the air, four beds, lights, a table that matters
    import camp; camp.MX = 0.; camp.tent(0, 24, 9, 7.2, '#CFC8B4', cots=False); red, white = rgb('#B23A2A'), rgb('#ECE6D8'); r = random.Random(3)
    for s in (-1, 1): a = math.atan2(.45, 1.8) * s; [cbox((s * 1.0, 0, 2.93), (w, l, .02), 'cloth', red, (0, a, 0), ch=0) for w, l in ((1.3, .42), (.42, 1.3))]
    for y in (-3.0, .2):
        for s in (-1, 1):
            x = s * 2.45; cbox((x, y, .62), (.9, 2.0, .12), 'cloth', white, ch=.04); cbox((x, y + .74, .73), (.6, .36, .12), 'cloth', rgb('#F4F0E4'), ch=.05); cbox((x, y - .35, .70), (.92, 1.15, .05), 'cloth', rgb('#7F9A98'), (r.gauss(0, .01), 0, r.gauss(0, .02)), ch=.02); [tube([(x + a * .42, y + b * .92, 0), (x + a * .42, y + b * .92, .3), (x + a * .42, y + b * .92, .58)], .018, 'metal', rgb('#B8B4A8'), 6) for a in (-1, 1) for b in (-1, 1)]
            for z in (.75, .95): tube([(x - .42, y + .98, z), (x, y + .98, z + .04), (x + .42, y + .98, z)], .014, 'metal', rgb('#B8B4A8'), 6)
            q = x - s * .62; tube([(q, y + .8, 0), (q, y + .8, 1), (q, y + .8, 1.95)], .012, 'metal', rgb('#B8B4A8'), 6); cbox((q, y + .8, 1.8), (.11, .04, .2), 'cloth', rgb('#DDE6E2'), ch=.015); tube([(q, y + .8, 1.7), (q + s * .2, y + .7, 1.1), (x - s * .1, y + .3, .74)], .004, 'cloth', rgb('#E8E4D8'), 4)
    cbox((0, 2.6, .85), (.75, 1.9, .1), 'metal', rgb('#A8A69C'), ch=.02); cbox((0, 2.6, .92), (.7, 1.85, .06), 'cloth', rgb('#5E7F7A'), ch=.02); tube([(0, 2.6, 0), (0, 2.6, .4), (0, 2.6, .82)], [.26, .09, .09], 'metal', rgb('#8E8A80'), 12); tube([(0, 2.6, 2.95), (0, 2.6, 2.7), (.1, 2.5, 2.3)], .02, 'metal', rgb('#8E8A80'), 6); tube([(.1, 2.5, 2.34), (.1, 2.5, 2.28), (.1, 2.5, 2.2)], [.1, .24, .26], 'metal', rgb('#D8D6CC'), 20, caps=True)
    for x in (-2.9, 2.9): cbox((x, 3.3, .95), (.6, 1.6, 1.9), 'metal', rgb('#B9B6AA'), ch=.02); [cbox((x - math.copysign(.31, x), 3.3 + e * .4, 1.3), (.012, .7, .9), 'metal', rgb('#CFCCC0'), ch=.004) for e in (-1, 1)]; [cbox((x - math.copysign(.32, x), 3.3 + e, 1.3 + f), (.01, a, b), 'cloth', red, ch=0) for e, f, a, b in ((-.4, 0, .3, .1), (-.4, 0, .1, .3))]
def tower():      # like the two in the corners, with a machine gun over the edge (toward +y)
    import camp; camp.MX = 0.; camp.tower(0, 24); dark = rgb('#2A2925'); z = 7.62
    tube([(0, 1.3, 7.1), (0, 1.3, 7.35), (0, 1.3, 7.55)], .03, 'metal', rgb('#4A473E'), 8); cbox((0, 1.25, z), (.09, .62, .13), 'metal', dark, ch=.012); tube([(0, 1.5, z + .02), (0, 1.95, z + .02), (0, 2.4, z + .02)], .024, 'metal', dark, 9); [cbox((s * .07, .88, z - .02), (.03, .1, .12), 'metal', dark, ch=.006) for s in (-1, 1)]; cbox((.17, 1.28, z - .06), (.2, .26, .2), 'metal', rgb('#4F5A3C'), ch=.012)
    for s in (-1, 1): G.bags(s * .9, 1.5, math.pi / 2, .9, 2, 5 + s) if False else None
    tube([(-1.0, -.9, 8.35), (-1.0, -.9, 8.2), (-1.0, -.9, 8.1)], [.05, .13, .14], 'metal', rgb('#D8D2B0'), 14, caps=True)
def padlights():      # round the helicopter's square (18 by 16): lights, a wind sock, a fuel bladder with its pump
    r = random.Random(7)
    for x, y in [(a, b) for a in (-9, -3, 3, 9) for b in (-8, 8)] + [(a, b) for a in (-9, 9) for b in (-3, 3)]: tube([(x, y, 0), (x, y, .1), (x, y, .16)], [.14, .13, .08], 'metal', rgb('#D8A03A'), 12, caps=True); tube([(x, y, .16), (x, y, .22), (x, y, .27)], [.07, .075, .04], 'metal', rgb('#9FF0C0'), 10, caps=True)
    tube([(9.6, 8.4, 0), (9.6, 8.4, 2.4), (9.6, 8.4, 4.6)], .05, 'metal', rgb('#D8D2C2'), 8, small=False); a = np.linspace(0, 1, 9); P = np.zeros((9, 15, 3))
    for i, t in enumerate(a):
        for j, q in enumerate(np.linspace(0, 2 * math.pi, 15)): w = .26 - .12 * t; P[i, j] = (9.6 - t * 1.6, 8.4 + math.cos(q) * w, 4.4 + math.sin(q) * w - .5 * t * t)
    C = np.zeros((9, 15, 3)); C[:] = rgb('#D8602A'); C[(np.arange(9) // 2) % 2 == 1] = rgb('#E8E0CC'); G.grid(P, 'cloth', C, both=True)
    u, v = np.meshgrid(np.linspace(-1, 1, 17), np.linspace(-1, 1, 11), indexing='ij'); z = .78 * np.clip(1 - np.maximum(abs(u), abs(v)) ** 4, 0, 1) ** .5; P = np.stack([-7.6 + u * 1.6, 10.2 + v * 1.0, .03 + z], 2); G.grid(P, 'cloth', np.array(rgb('#3E3B34')) * (.9 + .2 * noise2(u * 3 + 9, v * 3 + 5, 4, 3)[..., None]), both=True)
    cbox((-5.2, 10.1, .4), (.8, .5, .5), 'metal', rgb('#B23A2A'), ch=.02); [tube([(-5.2 + s * .3, 9.8, .16), (-5.2 + s * .3, 9.84, .16), (-5.2 + s * .3, 9.9, .16)], .16, 'cloth', rgb('#22211E'), 14, caps=True) for s in (-1, 1)]; tube([(-6, 10.1, .2), (-5.7, 10.1, .12), (-5.5, 10.1, .3)], .035, 'cloth', rgb('#22211E'), 7); tube([(-4.8, 10, .4), (-4.2, 9.2, .04), (-3.4, 9.0, .04), (-3.0, 8.4, .04)], .03, 'cloth', rgb('#22211E'), 7)
def lampstring(a, b, n, sag=.25):
    a, b = np.array(a, float), np.array(b, float); t = np.linspace(0, 1, 15)[:, None]; tube(a + (b - a) * t - np.array([0, 0, 1.]) * sag * 4 * t * (1 - t), .006, 'cloth', rgb('#22211E'), 4)
    for i in range(n): k = (i + .5) / n; p = a + (b - a) * k - np.array([0, 0, 1.]) * sag * 4 * k * (1 - k); tube([p, p - (0, 0, .03), p - (0, 0, .06), p - (0, 0, .11), p - (0, 0, .13)], [.012, .014, .032, .034, .012], 'metal', rgb('#FFE08A'), 9, caps=True)
def bar():      # a shack of pallets and tin, 5.4 by 4.4, the counter toward -y: bottles, stools, a dartboard, strings of lights
    r = random.Random(9); wood = rgb('#6E5638')
    for x in (-2.5, 2.5):
        for y, h in ((-1.9, 2.75), (1.9, 2.45)): cbox((x, y, h / 2), (.1, .1, h), 'wood', wood, ch=.01)
    for i in range(13): z = .1 + i * .19; cbox((0, 1.95, z), (5.1, .03, .175), 'wood', rgb('#7A664A', r.uniform(.72, 1.12)), ch=.006); [cbox((s * 2.55, 0, z), (.03, 3.9, .175), 'wood', rgb('#7A664A', r.uniform(.72, 1.12)), ch=.006) for s in (-1, 1)]
    t = np.linspace(-2.9, 2.9, 110); X, Y = np.meshgrid(t, np.linspace(-2.6, 2.2, 5), indexing='ij'); G.grid(np.stack([X, Y, 2.72 - (Y + 1.9) * .08 + .02 * np.cos(X * 2 * math.pi / .21)], 2), 'metal', np.array(rgb('#8A7A64')) * (.7 + .5 * noise2(X * .8, Y * .8 + 40, 8, 3)[..., None]), both=True)
    cbox((0, -.9, 1.04), (4.0, .62, .06), 'wood', rgb('#8A5E36'), ch=.012); [cbox((-1.9 + i * .2, -.66, .52), (.18, .03, .98), 'wood', rgb('#7A664A', r.uniform(.75, 1.1)), ch=.005) for i in range(20)]
    for z in (1.25, 1.65, 2.02): cbox((0, 1.78, z), (3.8, .22, .035), 'wood', wood, ch=.005)
    for z in (1.27, 1.67, 2.04):
        for i in range(17):
            if r.random() < .16: continue
            x = -1.8 + i * .225 + r.gauss(0, .015); h = r.uniform(.2, .29); c = rgb(r.choice(('#5E3B1E', '#2E5A3A', '#8E5A2A', '#B8B08A', '#6A2A22', '#3A4A5E'))); tube([(x, 1.76, z), (x, 1.76, z + h * .6), (x, 1.76, z + h * .75), (x, 1.76, z + h)], [.036, .036, .014, .013], 'metal', c, 9, caps=True)
    for x in (-1.5, -.5, .5, 1.5): tube([(x, -1.62, .70), (x, -1.62, .73), (x, -1.62, .76)], .17, 'cloth', rgb('#7A2E22'), 16, caps=True); tube([(x, -1.62, 0), (x, -1.62, .35), (x, -1.62, .7)], [.18, .03, .03], 'metal', rgb('#4A473E'), 12)
    tube([(-1.2, -.95, 1.07), (-1.2, -.95, 1.13), (-1.2, -.95, 1.19)], .04, 'metal', rgb('#C8A24A'), 12, caps=True); tube([(.7, -.98, 1.07), (.7, -.98, 1.13), (.7, -.98, 1.19)], .04, 'metal', rgb('#C8A24A'), 12, caps=True); cbox((1.6, -.85, 1.2), (.34, .26, .26), 'metal', rgb('#2B2A26'), ch=.02)
    for k, c in ((.23, '#22211E'), (.19, '#D8CDA8'), (.12, '#2E5A3A'), (.08, '#B23A2A'), (.03, '#22211E')): y = .55; x = -2.53 + (.23 - k) * .1; tube([(x, y, 1.7), (x + .008, y, 1.7), (x + .016, y, 1.7)], k, 'cloth', rgb(c), 24, caps=True)
    lampstring((-2.8, -2.5, 2.7), (2.8, -2.5, 2.7), 11); lampstring((-2.8, -2.5, 2.7), (-3.4, -4.6, 2.9), 5, .15); lampstring((2.8, -2.5, 2.7), (3.4, -4.6, 2.9), 5, .15)
    for x in (-3.4, 3.4): tube([(x, -4.6, 0), (x, -4.6, 1.4), (x, -4.6, 2.95)], .05, 'wood', wood, 8, small=False)
    cbox((0, -2.62, 2.42), (2.2, .04, .42), 'wood', rgb('#3E2E1E'), ch=.008)
    # "BAR 9" in pale planks
    S = {'B': ((0, 0, 0, 4), (0, 4, 1.4, 4), (1.4, 4, 1.7, 3), (1.7, 3, 1.4, 2.1), (0, 2.1, 1.4, 2.1), (1.4, 2.1, 2, 1.1), (2, 1.1, 1.5, 0), (0, 0, 1.5, 0)), 'A': ((0, 0, 0, 4), (0, 4, 2, 4), (2, 4, 2, 0), (0, 2, 2, 2)), 'R': ((0, 0, 0, 4), (0, 4, 2, 4), (2, 4, 2, 2), (0, 2, 2, 2), (.6, 2, 2, 0)), '9': ((2, 0, 2, 4), (0, 4, 2, 4), (0, 4, 0, 2), (0, 2, 2, 2))}; u = .07
    for ch_, x0 in (('B', -.78), ('A', -.42), ('R', -.06), ('9', .56)):
        for a, b, c, d in S[ch_]: x1, z1, x2, z2 = x0 + a * u * 1.6, 2.28 + b * u, x0 + c * u * 1.6, 2.28 + d * u; cbox(((x1 + x2) / 2, -2.65, (z1 + z2) / 2), (math.hypot(x2 - x1, z2 - z1) + .035, .012, .035), 'cloth', rgb('#F0D890'), (0, -math.atan2(z2 - z1, x2 - x1), 0), ch=0)
def passmodel():      # the Narrows on the table, the same size as the city's
    import ridge; ridge.shelves(); k = 1 / 150; n = 84; a = np.linspace(0, 360, n + 1); X, Z = np.meshgrid(a, a, indexing='ij'); D = ridge.edge(X, Z); H = np.clip(ridge.height(X, Z, D), -1.7, 40); road = np.abs(ridge.near(ridge.ROADL, X, Z)); wash = ridge.near(ridge.WASHL, X, Z)
    P = np.stack([(X - 180) * k, (Z - 180) * k, H * k * .85], 2); C = np.where((D > 0)[..., None], np.array(rgb('#A2835C')) * (.72 + .4 * noise2(H * .33, X * .01, 50, 3)[..., None]), np.array(rgb('#C6AE82'))); C = np.where((wash < 3)[..., None], np.array(rgb('#8E7C58')), C); C = np.where((road < 3)[..., None] & (D < 0)[..., None], np.array(rgb('#8E8778')), C); G.grid(P, 'cloth', np.clip(C, 0, 1))
    for i in range(4):      # the cut sides of the block
        e = [P[:, 0], P[-1, :], P[::-1, -1], P[0, ::-1]][i]; q = np.stack([np.c_[e[:, :2], np.full(len(e), -.05)], e], 1); G.grid(q, 'cloth', rgb('#8C7650'), both=True)
    r = random.Random(3)
    for x, z in ((139, 150), (147, 158), (170, 158), (178, 149), (185, 160), (150, 128), (166, 129), (176, 131), (189, 130), (160, 163)): cbox(((x - 180) * k, (z - 180) * k, .013), (9 * k, 8 * k, .026), 'cloth', rgb('#D9C7A2', r.uniform(.9, 1.05)), ch=.0016)
    cbox(((220 - 180) * k, (58 - 180) * k, .012), (12 * k, 9 * k, .024), 'cloth', rgb('#D3BE9C'), ch=.0016); [tube([((x - 180) * k, (z - 180) * k, 0), ((x - 180) * k, (z - 180) * k, .012), ((x - 180) * k, (z - 180) * k, .024)], [.004, .013, .004], 'cloth', rgb('#6E7A44'), 7) for x in range(208, 234, 6) for z in (72, 79, 86)]
    x, z = ridge.BRIDGE; cbox(((x - 180) * k, (z - 180) * k, .006), (4.6 * k * 1.6, 14 * k, .008), 'cloth', rgb('#5A4630'), (0, 0, -math.atan2(ridge.BW[0], ridge.BW[1])), ch=0); cbox(((296 - 180) * k, (222 - 180) * k, .014), (.018, .075, .018), 'cloth', rgb('#3E4438'), (.1, 0, .6), ch=.004); [cbox(((x - 180) * k, (z - 180) * k, .01), (.05, .04, .02), 'cloth', rgb('#6A6A4C'), (0, 0, x), ch=.004) for x, z in ((98, 243), (107, 252), (103, 236))]
    cbox(((66 - 180) * k, (16 - 180) * k, .012), (.07, .02, .024), 'cloth', rgb('#5E7A56'), ch=.002)

def portmodel():      # Port Selka on the table: every wall and stack that stands there, out of its own list
    import os; k = 1 / 150; at = lambda x, z: ((x - 180) * k, (z - 180) * k); r = random.Random(6); f = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Unity/PocketPetWorld/Assets/Resources/PocketPet/War/port/city.txt')
    n = 90; a = np.linspace(0, 360, n + 1); X, Z = np.meshgrid(a, a, indexing='ij'); dry = X > 99; H = np.where(dry, 0, -.022 + .004 * noise2(X * .06, Z * .06, 60, 3)); q = noise2(X * .03, Z * .03, 61, 3)[..., None]; road = ((abs(X - 200) < 6) & (Z < 74)) | ((abs(X - 236) < 6) & (Z > 78) & (Z < 224)) | ((abs(Z - 223) < 6) & (X > 110) & (X < 242))
    C = np.where(dry[..., None], np.where(((X < 134) | ((X < 226) & (Z > 84)))[..., None], np.array(rgb('#A7A294')), np.array(rgb('#BFA67A'))) * (.84 + .3 * q), np.array(rgb('#2F5A63')) * (.75 + .6 * q)); C = np.where((road & dry)[..., None], np.array(rgb('#6E6A62')), C); P = np.stack([(X - 180) * k, (Z - 180) * k, H], 2); G.grid(P, 'cloth', np.clip(C, 0, 1))
    for i in range(4): e = [P[:, 0], P[-1, :], P[::-1, -1], P[0, ::-1]][i]; G.grid(np.stack([np.c_[e[:, :2], np.full(len(e), -.05)], e], 1), 'cloth', rgb('#7C6A4C'), both=True)
    x, z = at(99, 180); cbox((x, z, -.012), (.006, 2.4, .03), 'cloth', rgb('#8D887B'), ch=0); x, z = at(61, 311.5); cbox((x, z, -.012), (76 * k, 11 * k, .034), 'cloth', rgb('#9A9587'), ch=.001)
    box = ('#8E3B32', '#33607C', '#3E6E52', '#A98638', '#7A776E', '#A2592E')
    for l in open(f):
        w = l.split()
        if not w or w[0] != 'S': continue
        x0, x1, z0, z1, h = map(float, w[1:6]); A = (x1 - x0) * (z1 - z0); cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
        if A < 3.5 or h < 1.2 or x0 < 99 or 250 < cx < 342 and 252 < cz < 322: continue
        yard = 136 < cx < 222 and 86 < cz < 216; c = rgb(r.choice(box), r.uniform(.85, 1.15)) if yard else rgb('#8A5A48') if 135 < cx < 225 and 234 < cz < 286 else rgb('#C9BD9F', r.uniform(.85, 1.05)); h = min(h, 8); x, z = at(cx, cz); cbox((x, z, h * k * .7), (max(.006, (x1 - x0) * k), max(.006, (z1 - z0) * k), h * k * 1.4), 'cloth', c, ch=0)
    for x0, z0, R in ((268, 268, 11), (296, 268, 11), (325, 269, 11.5), (268, 304, 11), (297, 304, 10), (326, 304, 10)): x, z = at(x0, z0); tube([(x, z, 0), (x, z, 11 * k * 1.3)], R * k, 'cloth', rgb('#D8D2C2'), 16, caps=True)
    for x0, z0, h in ((262, 160, 30), (274, 166, 26), (270, 196, 34), (288, 188, 22), (322, 186, 28), (332, 200, 30), (343, 236, 45)): x, z = at(x0, z0); tube([(x, z, 0), (x, z, h * k)], .010 if h < 40 else .005, 'cloth', rgb('#B9B4A6'), 9, caps=True)
    x, z = at(343, 236); tube([(x, z, .30), (x, z, .33), (x, z, .36)], [.004, .013, .002], 'cloth', rgb('#F2A43A'), 7)
    pts = [(-10, 0), (10, 0), (10.6, 30), (10.6, 104), (7, 124), (0, 136), (-7, 124), (-10.6, 104), (-10.6, 30)]; b = [at(87 + a, 88 + c) for a, c in pts]
    for i in range(len(b)): p, q2 = b[i], b[(i + 1) % len(b)]; put('cloth', [[(*p, -.02), (*q2, -.02), (*q2, .034)], [(*p, -.02), (*q2, .034), (*p, .034)]], rgb('#37434C'))
    put('cloth', [[(*b[0], .03), (*b[i], .03), (*b[i + 1], .03)] for i in range(1, len(b) - 1)], rgb('#7C5040')); x, z = at(87, 101); cbox((x, z, .062), (.11, .11, .065), 'cloth', rgb('#D8D2C2'), ch=.002); [cbox((*at(87 + 5 * (i % 3 - 1), 120 + 8.4 * (i // 3)), .042), (.03, .046, .022), 'cloth', rgb(r.choice(box)), ch=0) for i in range(27) if i % 5]
    for zc, c in ((122, '#C9922E'), (188, '#4F7391')):
        for ex, ez in ((106, -8), (106, 8), (124, -8), (124, 8)): x, z = at(ex, zc + ez); tube([(x, z, 0), (x, z, .2)], .0035, 'cloth', rgb(c), 5)
        x, z = at(103, zc); cbox((x, z, .205), (.42, .03, .014), 'cloth', rgb(c), ch=0)
    x, z = at(30, 311.5); tube([(x, z, 0), (x, z, .05), (x, z, .075)], [.014, .011, .003], 'cloth', rgb('#C8503E'), 10)
def frontmodel():      # Sorvin under snow, both lines cut into it
    import os; k = 1 / 150; at = lambda x, z: ((x - 180) * k, (z - 180) * k); r = random.Random(12); f = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Unity/PocketPetWorld/Assets/Resources/PocketPet/War/front/')
    lo = np.frombuffer(open(f + 'low.bytes', 'rb').read(), 'u1')[:361 * 361].reshape(361, 361).T * .01      # metres down, [x, z]
    n = 120; a = np.linspace(0, 360, n + 1); X, Z = np.meshgrid(a, a, indexing='ij'); D = np.maximum.reduce([lo[(X + i).astype(int).clip(0, 360), (Z + j).astype(int).clip(0, 360)] for i in (0, 1, 2) for j in (0, 1, 2)]); q = noise2(X * .03, Z * .03, 71, 3)[..., None]; road = ((abs(X - 180) < 4) | ((abs(Z - 52) < 4) & (X > 20)) | ((abs(Z - 121) < 4) & (X > 56) & (X < 330)))[..., None]
    C = np.array(rgb('#E8ECF1')) * (.82 + .3 * q); C = np.where(road, np.array(rgb('#8B8C8E')), C); C = np.where((D > .3)[..., None], np.array(rgb('#5A4634')), C); G.grid(np.stack([(X - 180) * k, (Z - 180) * k, .012 * q[..., 0] - np.minimum(D, 1.8) * .012], 2), 'cloth', np.clip(C, 0, 1)); P = np.stack([(X - 180) * k, (Z - 180) * k, 0 * X], 2)
    for i in range(4): e = [P[:, 0], P[-1, :], P[::-1, -1], P[0, ::-1]][i][::4]; G.grid(np.stack([np.c_[e[:, :2], np.full(len(e), -.05)], e + (0, 0, .01)], 1), 'cloth', rgb('#6A5A48'), both=True)
    for l in open(f + 'city.txt'):
        w = l.split()
        if w and w[0] == 'T': x0, x1, z0, z1 = map(float, w[1:5]); h = float(w[8]); x, z = at((x0 + x1) / 2, (z0 + z1) / 2); cbox((x, z, h * k * .7), ((x1 - x0) * k, (z1 - z0) * k, h * k * 1.4), 'cloth', rgb('#B49C84', r.uniform(.85, 1.1)), ch=0); cbox((x, z, h * k * 1.4 + .003), ((x1 - x0) * k + .004, (z1 - z0) * k + .004, .006), 'cloth', rgb('#F2F4F7'), ch=.001)
        if not w or w[0] != 'S': continue
        x0, x1, z0, z1, h = map(float, w[1:6]); A = (x1 - x0) * (z1 - z0)
        if h < 1.9 or max(x1 - x0, z1 - z0) < 2.4: continue
        h = min(h, 16); x, z = at((x0 + x1) / 2, (z0 + z1) / 2); wide, deep = max(.006, (x1 - x0) * k), max(.006, (z1 - z0) * k); cbox((x, z, h * k * .7), (wide, deep, h * k * 1.4), 'cloth', rgb('#94705A', r.uniform(.85, 1.1)), ch=0); cbox((x, z, h * k * 1.4 + .002), (wide, deep, .004), 'cloth', rgb('#F2F4F7'), ch=0)
    for i in range(420):
        x, z = r.uniform(4, 356), r.uniform(140, 356)
        if (x - 180) ** 2 < 100 or lo[int(x), int(z)] > .1 or (z < 270 and r.random() < .7): continue
        X_, Z_ = at(x, z); h = r.uniform(.03, .055); put('cloth', [[(X_ - .003, Z_, 0), (X_ + .003, Z_, 0), (X_, Z_ + .001, h)], [(X_ + .003, Z_, 0), (X_ - .003, Z_, 0), (X_, Z_ + .001, h)]], rgb('#6E6258'))
WORLD = dict(home=(66, 128), karsa=(236, 172), narrows=(272, 214), selka=(196, 146), sorvin=(238, 300), strait=(150, 96), tamba=(214, 60))
def worldmodel():      # everywhere there's work: land you can feel with a finger, sea round it
    k = 1 / 150; at = lambda x, z: ((x - 180) * k, (z - 180) * k); n = 120; a = np.linspace(0, 360, n + 1); X, Z = np.meshgrid(a, a, indexing='ij'); f = noise2(X * .016 + 3, Z * .016 + 7, 81, 5); L = f - .5
    for (x, z), w, R in (((58, 140), .34, 62), ((40, 230), .3, 50), ((244, 190), .36, 66), ((262, 285), .36, 76), ((228, 48), .34, 52), ((320, 90), .2, 40)): L += w * np.exp(-((X - x) ** 2 + (Z - z) ** 2) / R ** 2)
    for (x, z), w, R in (((150, 96), -.5, 30), ((150, 190), -.4, 34), ((140, 280), -.4, 44), ((180, 120), -.25, 22)): L += w * np.exp(-((X - x) ** 2 + (Z - z) ** 2) / R ** 2)
    L -= .5 * np.clip((np.maximum(abs(X - 180), abs(Z - 180)) - 150) / 30, 0, 1); land = L > .04; m = np.clip(noise2(X * .05, Z * .05, 82, 4) * 1.7 - .55, 0, 1) * np.clip((L - .06) * 5, 0, 1) + .5 * np.exp(-((X - 278) ** 2 + (Z - 220) ** 2) / 26 ** 2) * land
    H = np.where(land, .016 + .13 * m, -.012); q = noise2(X * .09, Z * .09, 83, 3)[..., None]; north = np.clip((Z + 40 * (f - .5) - 225) / 45, 0, 1)[..., None]; south = np.clip((Z - 20) / 70, 0, 1)[..., None]; east = np.clip((X - 150) / 30, 0, 1)[..., None]
    C = np.array(rgb('#5F7B45')) * (1 - south * east) + np.array(rgb('#C6A672')) * south * east; C = np.where((X < 150)[..., None], np.array(rgb('#8A8A56')) * (.6 + .4 * south), C); C = C * (1 - north) + np.array(rgb('#E9EDF2')) * north; hi = np.clip(m * 2.2 - .7, 0, 1)[..., None]; C = C * (1 - hi) + (np.array(rgb('#8C7A66')) * (1 - north) + np.array(rgb('#D8DDE4')) * north) * hi; shore = (land & (L < .075))[..., None]; C = np.where(shore, C * .6 + np.array(rgb('#E0CFA0')) * .4, C); C = C * (.82 + .34 * q)
    sea = np.array(rgb('#275469')) * (.8 + .4 * q) + np.clip(L + .12, 0, 1)[..., None] * np.array(rgb('#3FA0A0')) * 1.4; line = ((abs(X % 45 - 22.5) < 1.3) | (abs(Z % 45 - 22.5) < 1.3))[..., None]; sea = np.where(line, sea * 1.22, sea); P = np.stack([(X - 180) * k, (Z - 180) * k, H], 2); G.grid(P, 'cloth', np.clip(np.where(land[..., None], C, sea), 0, 1))
    for i in range(4): e = [P[:, 0], P[-1, :], P[::-1, -1], P[0, ::-1]][i][::4]; G.grid(np.stack([np.c_[e[:, :2], np.full(len(e), -.05)], e], 1), 'cloth', rgb('#5A4632'), both=True)
    for i, (x, z) in enumerate(((146, 100), (158, 88))): x, z = at(x, z); cbox((x, z, .004), (.10, .022, .022), 'cloth', rgb('#3A4650'), (0, 0, .7), ch=.003); cbox((x - .025, z - .02, .022), (.02, .016, .024), 'cloth', rgb('#D8D2C2'), (0, 0, .7), ch=.001)
def tankload():      # six thousand litres, strapped onto the back of the truck (nose +y)
    c = rgb('#B7B2A4'); d = rgb('#3A3A36'); ys = np.linspace(-2.72, -.35, 9)
    tube([(0, y, 2.02) for y in ys], [.42, .72, .78, .79, .79, .79, .78, .72, .42], 'cloth', c, 22, caps=True); [tube([(math.cos(t) * .8, y, 2.02 + math.sin(t) * .8) for t in np.linspace(-.3, math.pi + .3, 16)], .025, 'metal', d, 6) for y in (-2.2, -1.55, -.9)]
    cbox((0, -1.55, 1.28), (1.5, 2.3, .16), 'metal', d, ch=.02); tube([(0, -1.55, 2.78), (0, -1.55, 2.92)], .22, 'metal', d, 14, caps=True); [cbox((s * .802, -1.55, 2.02), (.012, .62, .34), 'cloth', rgb('#C23B2E'), ch=0) for s in (-1, 1)]; tube([(.55, -2.8, 1.5), (.55, -2.95, 1.45), (.2, -3.0, 1.3)], .05, 'metal', rgb('#8A2F26'), 8)
def trophies():      # a shelf in the gun room with what came home: the ship's bell, a folded scarf, a black door plate, a cup from Post Nine, and a stone
    wood = rgb('#5A3E2A'); br = rgb('#B08A45'); cbox((0, 0, 1.1), (2.0, .34, .045), 'wood', wood, ch=.006); [cbox((s * .8, .05, .98), (.04, .22, .2), 'metal', rgb('#2C2B28'), ch=.004) for s in (-1, 1)]
    tube([(-.72, 0, 1.125 + h) for h in (0, .02, .05, .12, .2, .25, .27)], [.13, .135, .115, .095, .085, .055, .02], 'metal', br, 20, caps=True); tube([(-.72, 0, 1.39), (-.72, 0, 1.43)], .022, 'metal', br, 10, caps=True); tube([(-.72, -.02, 1.14), (-.72, -.02, 1.10)], .02, 'metal', rgb('#2C2B28'), 8, caps=True)
    [cbox((-.3, 0, 1.145 + i * .026), (.3 - i * .012, .22, .028), 'cloth', rgb('#C4AC7C' if i % 2 else '#2E2C28'), (0, 0, .04 * (i % 3 - 1)), ch=.01) for i in range(5)]
    cbox((.18, .1, 1.33), (.46, .02, .40), 'metal', rgb('#23272A'), (.16, 0, 0), ch=.006); cbox((.18, .085, 1.42), (.34, .01, .05), 'cloth', rgb('#D8D2C2'), (.16, 0, 0), ch=0); cbox((.18, .078, 1.31), (.12, .01, .07), 'cloth', rgb('#D8D2C2'), (.16, .5, 0), ch=0)
    tube([(.6, -.02, 1.125 + h) for h in (0, .01, .05, .1)], [.036, .04, .042, .044], 'cloth', rgb('#E6E0D2'), 14, caps=True); tube([(.644, -.02, 1.2), (.68, -.02, 1.18), (.644, -.02, 1.15)], .007, 'cloth', rgb('#E6E0D2'), 6); hull([(.86 + .06 * math.cos(a) * math.cos(b), .05 * math.sin(a) * math.cos(b), 1.155 + .035 * math.sin(b)) for a in np.linspace(0, 6.2, 8) for b in (-1.2, -.4, .5, 1.3)], 'cloth', rgb('#8A7C64'))

ALL = dict(truckcabin=truckcabin, truckhelm=truckhelm, bridge=bridge, bridgedown=bridgedown, siteplan=siteplan, gym=gym, armory=armory, medtent=medtent, tower=tower, padlights=padlights, bar=bar, passmodel=passmodel, portmodel=portmodel, frontmodel=frontmodel, worldmodel=worldmodel, tankload=tankload, trophies=trophies, celldoor=celldoor, cell=cell, guarddesk=guarddesk, fallen=fallen, bagwall=bagwall, mine=mine, roadbomb=roadbomb, citymodel=citymodel, flagours=flagours, flagheld=flagheld, flagjob=flagjob, doorwood=doorwood, doorsheet=doorsheet, sill=sill, charge=charge, crate=crate, chute=chute, drone=drone, blade=prop_, firedrum=firedrum, smokecan=smokecan, popfoe=popfoe, pophost=pophost, popfoot=popfoot, roadcar=roadcar, sparetire=sparetire, ruck=ruck, jumpplane=jumpplane, jumpprop=jumpprop, guntruck=guntruck, truckwheel=truckwheel)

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
        at = dict(truckcabin=(0, 12, 0), truckhelm=(0, 9, 1), bridge=(0,30,0), bridgedown=(0,50,0), siteplan=(0,-20,0), gym=(12,20,0), armory=(-12,20,0), medtent=(24,20,0), tower=(-22,20,0), padlights=(0,-90,0), bar=(-32,20,0), passmodel=(0,-30,0), portmodel=(4,-30,0), frontmodel=(8,-36,0), worldmodel=(0,-36,0), tankload=(8,-30,0), trophies=(12,-30,0), cell=(-8, 6, 0), celldoor=(-5.4, 6, 0), guarddesk=(5, 0, 0), fallen=(3, -4.4, 0), bagwall=(5, 5, 0), mine=(5, 4, 0), roadbomb=(6, 3, 0), citymodel=(0, 6, 1), flagours=(-.3, 6, 1.02), flagheld=(.3, 6.3, 1.02), flagjob=(0, 5.6, 1.02), doorwood=(-4.2, 0, 0), doorsheet=(-2.8, 0, 0), sill=(0, 0, 0), charge=(1.7, 0, 1), crate=(3, 0, 0), chute=(3, 0, 0), drone=(1.9, 0, 2), blade=(2.4, 0, 1.6), firedrum=(4.6, 0, 0), smokecan=(1.5, 0, .1), popfoe=(-3, -3, 0), pophost=(-2, -3, 0), popfoot=(-3, -3, 0), roadcar=(2, -2, 0), sparetire=(4.2, -3, .5), ruck=(-1, -3, .4), jumpplane=(0, 30, 6), jumpprop=(3.2, -3, 1.5), guntruck=(0, -60, 0), truckwheel=(3, -60, 0))
        for name, d in soups.items():
            for T, N, ax, C in d.values():
                me = bpy.data.meshes.new(name); me.from_pydata((T.reshape(-1, 3) + at[name]).tolist(), [], np.arange(len(T) * 3).reshape(-1, 3).tolist()); l = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); C = np.asarray(C, float); C = np.where(C > .04, ((C + .055) / 1.055) ** 2.4, C / 12.92)
                l.data.foreach_set('color', np.concatenate([C.reshape(-1, 3), np.ones((len(T) * 3, 1))], 1).astype('f').ravel()); me.materials.append(mt); s.collection.objects.link(bpy.data.objects.new(name, me))
        L = bpy.data.lights.new('s', 'SUN'); L.energy = 4; L.angle = .02; q = bpy.data.objects.new('s', L); s.collection.objects.link(q); q.rotation_euler = V((-.4, -.7, .6)).to_track_quat('Z', 'Y').to_euler()
        K = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(K); s.camera = K; K.location = (0, -9.5, 2.6); K.rotation_euler = (V((.4, 0, 2.2)) - K.location).to_track_quat('-Z', 'Y').to_euler(); K.data.lens = 30
        s.render.resolution_x = 1800; s.render.resolution_y = 1000; s.render.filepath = sys.argv[sys.argv.index('--render') + 1]; bpy.ops.render.render(write_still=True)
