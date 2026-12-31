"""The police helicopter that comes after you in the air, and Los Halcones' go-fast boat, built from Python.

    python chase.py OUT heli|tour|boat [--look]     # OUT/bl-policeheli.fbx, OUT/bl-tourheli.fbx, OUT/bl-gofast.fbx

Nose toward +Y, right side +X, Z up, meters. The helicopter stands on its skids at z = 0; the boat floats at z = 0.
Pieces the game moves: Rotor, RotorDisc, TailRotor, TailDisc (pivots on their hubs), Light (the searchlight).
Original designs: no real maker's shape, name or badge.
"""
import math, os, sys
_dir = os.path.dirname(os.path.abspath(__file__))
OUT, WHAT = sys.argv[1], sys.argv[2]
# The helpers (add, box, lathe, tube, ball, crease) are the plane's own.
src = open(os.path.join(_dir, 'skylark.py')).read()
exec(compile(src[:src.index("# ---------------------------------------------------------------- the paint sheet")], 'skylark.py', 'exec'))
M.update({n: mat(n, *a) for n, a in dict(Navy=((.012, .022, .075), .28), White=((.82, .84, .86), .3), Hull=((.028, .030, .034), .22), Deck=((.33, .32, .30), .7), Stripe=((.55, .05, .03), .3), Cushion=((.62, .58, .50), .6),
                                                 Skin=((.45, .27, .18), .6), Beam=((1, .95, .8), .1), Red=((.8, .02, .02), .2), Blue=((.02, .08, .9), .2)).items()})

TOUR = WHAT == 'tour'
if TOUR: M['Navy'], M['White'] = M['White'], M['Stripe']      # white over red, a pilot and no officers

def lerp_rows(rows, t):
    """Smooth curve through the rows (first column is the position)."""
    n = len(rows)
    for i in range(n - 1):
        if (rows[i][0] - t) * (rows[i + 1][0] - t) <= 0: break
    a, b = rows[i], rows[i + 1]; k = (t - a[0]) / (b[0] - a[0]); p, q = rows[max(i - 1, 0)], rows[min(i + 2, n - 1)]; out = []
    for c in range(1, len(a)):
        ma = (b[c] - p[c]) / (b[0] - p[0]) * (b[0] - a[0]); mb = (q[c] - a[c]) / (q[0] - a[0]) * (b[0] - a[0])
        out.append((2 * k ** 3 - 3 * k ** 2 + 1) * a[c] + (k ** 3 - 2 * k ** 2 + k) * ma + (-2 * k ** 3 + 3 * k ** 2) * b[c] + (k ** 3 - k ** 2) * mb)
    return out

def heli():
    rows = [(2.86, .10, .92, 1.12, 2.0), (2.70, .36, .74, 1.34, 2.1), (2.30, .62, .58, 1.70, 2.3), (1.70, .82, .50, 2.08, 2.5), (1.05, .90, .48, 2.32, 2.8), (.20, .92, .48, 2.42, 3.0), (-.80, .90, .50, 2.40, 3.0),
            (-1.50, .76, .66, 2.26, 2.6), (-2.10, .50, .98, 2.06, 2.3), (-2.80, .29, 1.28, 1.92, 2.0), (-4.60, .20, 1.46, 1.88, 2.0), (-7.05, .115, 1.66, 1.90, 2.0)]
    N = 72; ys = [2.86, 2.80] + [2.70 - .1 * i for i in range(0, 53)] + [-2.8 - .425 * i for i in range(1, 11)]
    ys = sorted(set(round(y, 3) for y in ys if y > -7.06), reverse=True); vs, rings = [], []
    def P(y, w, grow=0):
        hw, lo, hi, e = lerp_rows(rows, y); c, s = math.cos(w), math.sin(w); zc, hh = (lo + hi) / 2, (hi - lo) / 2
        return V((math.copysign(abs(c) ** (2 / e), c) * (hw + grow), y, zc + math.copysign(abs(s) ** (2 / e), s) * (hh + grow)))
    ang = [2 * PI * (i + .5) / N for i in range(N)]
    for y in ys: vs += [P(y, w) for w in ang]
    fs, idx = [], []
    deg = lambda i: (ang[i] + ang[(i + 1) % N]) / 2 * 180 / PI % 360
    def look(y, d):
        side = d if d <= 180 else d - 360; up = min(side, 180 - side) if side > 0 else side        # degrees above the waist, either side
        if 1.18 < y < 2.62 and up > 14 and abs(d - 90) > 2.6: return 2                               # windscreen, a post down the middle
        if 1.32 < y < 2.48 and -52 < (up if side > 0 else max(side, -180 - side)) < -16: return 2      # chin windows
        if .12 < y < 1.06 and 10 < up < 56: return 2                                                  # front doors
        if -1.12 < y < .0 and 10 < up < 56: return 2                                                  # back doors
        low = side < 0 or up < -4
        return 1 if (up < 3 and y > -1.6) or -5.6 < y < -4.9 else 0
    for k in range(len(ys) - 1):
        for i in range(N): fs.append((k * N + i, k * N + (i + 1) % N, (k + 1) * N + (i + 1) % N, (k + 1) * N + i)); idx.append(look((ys[k] + ys[k + 1]) / 2, deg(i)))
    fs += [tuple(range(N)), tuple(range((len(ys) - 1) * N, len(ys) * N))]; idx += [1, 0]
    o = outward(add('Body', 'hull', vs, fs, ['Navy', 'White', 'Glass'], idx))
    # The glass is its own piece, so it can be see-through.
    bm = bmesh.new(); bm.from_mesh(o.data); g = [f for f in bm.faces if f.material_index == 2]; vv = {}; gv, gf = [], []
    for f in g:
        r = []
        for v in f.verts:
            if v not in vv: vv[v] = len(gv); gv.append(v.co.copy())
            r.append(vv[v])
        gf.append(tuple(r))
    # Black rubber round every window.
    for e in bm.edges:
        if len(e.link_faces) == 2 and sum(f.material_index == 2 for f in e.link_faces) == 1: tube('Body', e.verts[0].co, e.verts[1].co, .013, 'Dark', n=6)
    bmesh.ops.delete(bm, geom=g, context='FACES'); bm.to_mesh(o.data); bm.free(); add('Glass', 'glass', gv, gf, 'Glass')
    # Door seams and handles.
    for sx in (1, -1):
        for y in (1.10, .06, -1.18):
            pts = [P(y, math.radians(d) if sx > 0 else PI - math.radians(d), .002) for d in range(-48, 62, 5)]
            for a, b in zip(pts, pts[1:]): tube('Body', a, b, .006, 'Dark', n=5)
        for y in (.22, -1.0): box('Body', P(y, math.radians(-4) if sx > 0 else PI + math.radians(4), .012), (.02, .15, .035), 'Chrome', bevel=.008)
    # Engine cowling on the roof, intakes, exhaust, mast.
    cr = [(1.05, .10, 2.26, 2.36, 2.2), (.80, .30, 2.24, 2.56, 2.4), (.35, .43, 2.24, 2.80, 2.6), (-.4, .46, 2.24, 2.88, 2.6), (-1.3, .42, 2.1, 2.78, 2.4), (-2.0, .30, 1.9, 2.52, 2.2), (-2.5, .12, 1.8, 2.16, 2.0)]
    n = 36; cy = [1.05 - 3.55 * i / 40 for i in range(41)]; cv = []
    for y in cy:
        hw, lo, hi, e = lerp_rows(cr, y)
        for i in range(n): c, s = math.cos(2 * PI * i / n), math.sin(2 * PI * i / n); cv.append((math.copysign(abs(c) ** (2 / e), c) * hw, y, (lo + hi) / 2 + math.copysign(abs(s) ** (2 / e), s) * (hi - lo) / 2))
    outward(add('Body', 'cowl', cv, [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(40) for i in range(n)] + [tuple(range(n)), tuple(range(40 * n, 41 * n))], 'Navy'))
    for sx in (1, -1):
        box('Body', (sx * .44, .15, 2.56), (.06, .34, .22), 'Dark', (0, 0, sx * -.12), .02); [box('Body', (sx * .475, .15 + .06 * k, 2.56), (.02, .012, .2), 'Alloy', bevel=.003) for k in range(-2, 3)]
        for k in range(6): box('Body', (sx * .455, -.75 - .07 * k, 2.55), (.03, .03, .2), 'Dark', (0, 0, 0), .006)
    lathe('Body', (0, -2.0, 2.45), (0, -2.75, 2.58), [(0, .17), (.9, .16), (1, .165), (1, .14), (.5, .13)], 'Alloy', 22)
    lathe('Body', (0, -.25, 2.8), (0, -.25, 3.22), [(0, .16), (.25, .10), (1, .055)], 'Alloy', 18); tube('Body', (0, -.25, 2.86), (0, -.25, 2.95), .21, 'Dark', n=24)
    # Tail: boom fairing, swept fin above and below, stabiliser with end plates, the guard and the drive cover.
    def slab(pts, t, m):
        k = len(pts); outward(add('Body', 'slab', [V(p) + V(t) for p in pts] + [V(p) - V(t) for p in pts], [tuple(range(k)), tuple(reversed(range(k, 2 * k)))] + [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)], m, smooth=False)); b = GROUPS['Body'][-1]; use(b); md = b.modifiers.new('b', 'BEVEL'); md.width = .018; md.segments = 3; apply(b); crease(b)
    slab([(0, -6.35, 1.84), (0, -7.05, 2.95), (0, -7.55, 2.95), (0, -7.22, 1.72)], (.035, 0, 0), 'White'); slab([(0, -6.5, 1.72), (0, -7.2, 1.72), (0, -7.5, 1.05), (0, -7.2, 1.05)], (.03, 0, 0), 'Navy')
    slab([(1.15, -4.95, 1.70), (1.15, -5.42, 1.70), (-1.15, -5.42, 1.70), (-1.15, -4.95, 1.70)], (0, 0, .025), 'Navy')
    for sx in (1, -1): slab([(sx * 1.16, -4.85, 1.45), (sx * 1.16, -5.55, 1.38), (sx * 1.16, -5.75, 2.12), (sx * 1.16, -5.35, 2.12)], (.018, 0, 0), 'White'); ball('Body', (sx * 1.19, -5.3, 1.75), (.03, .05, .03), 'Red' if sx < 0 else 'LensGreen', 10)
    # Skids: two long tubes curved up in front, cross tubes bowed down from the belly, steps.
    def path(pts, r, m, n=12):
        for a, b in zip(pts, pts[1:]): tube('Body', a, b, r, m, n=n); ball('Body', b, (r, r, r), m, n)
    for sx in (1, -1):
        path([(sx * 1.08, -1.75, .05)] + [(sx * 1.08, y, .05) for y in (1.7,)] + [(sx * 1.08, 1.7 + .5 * math.sin(a), .05 + .5 * (1 - math.cos(a))) for a in [PI / 16 * i for i in range(1, 7)]], .045, 'Dark')
        for y in (1.05, -.95): path([V((sx * (.35 + .73 * t), y, .56 - .49 * t ** 2.2 + (.03 if t == 0 else 0))) for t in [i / 8 for i in range(9)]], .04, 'Dark')
        box('Body', (sx * 1.0, .5, .30), (.16, .55, .025), 'Alloy', bevel=.01); [box('Body', (sx * .98, y, .2), (.03, .03, .22), 'Dark', bevel=.006) for y in (.28, .72)]
    # What makes it police (the sightseeing one has none of this): searchlight and camera ball under the nose, loudspeakers, antennas, beacons, the word on the boom.
    if not TOUR:
        tube('Body', (.34, 2.0, .62), (.34, 2.0, .42), .05, 'Dark'); lathe('Light', (.34, 1.88, .36), (.34, 2.2, .30), [(0, .06), (.2, .14), (.95, .16), (1, .165)], 'Dark', 24); lathe('Light', (.34, 2.19, .302), (.34, 2.215, .297), [(0, .145), (1, .14)], 'Beam', 24); PIVOT['Light'] = (.34, 2.0, .34)
        tube('Body', (-.34, 2.05, .62), (-.34, 2.05, .48), .06, 'Dark'); ball('Body', (-.34, 2.05, .38), (.17, .17, .17), 'Alloy', 26); tube('Body', (-.34, 2.16, .38), (-.34, 2.225, .38), .07, 'Dark', n=18)
        box('Body', (0, .2, .44), (.5, .6, .06), 'Dark', bevel=.02); [tube('Body', (x, -3.4, 1.86), (x * 1.6, -3.55, 2.32), .007, 'Dark', n=6) for x in (.03, -.03)]; box('Body', (0, -.9, .47), (.02, .26, .22), 'White', bevel=.006)
    ball('Body', (0, -7.3, 2.98), (.05, .07, .05), 'Red', 12); ball('Body', (0, -1.6, .60), (.07, .07, .06), 'Blue', 12); tube('Body', (0, 2.45, 1.52), (0, 2.75, 1.95), .012, 'Dark', n=6)
    for sx in (1, -1):
        for text, y, z, s in ((('BAY VIEW', -3.75, 1.56, .26),) if TOUR else (('POLICE', -3.75, 1.56, .30), ('POLICE', -.55, .74, .36))):
            bpy.ops.object.text_add(); t = bpy.context.active_object; t.data.body = text; t.data.size = s; t.data.extrude = .004; t.data.align_x = 'CENTER'; t.data.resolution_u = 3; t.data.space_character = 1.12; t.data.offset = .006
            bpy.ops.object.convert(target='MESH'); t = bpy.context.active_object; t.data.materials.clear(); t.data.materials.append(M['White' if y < -2 else 'Navy']); t.data.uv_layers.new(name='UVMap') if not t.data.uv_layers else None
            bm = bmesh.new(); bm.from_mesh(t.data); bmesh.ops.triangulate(bm, faces=bm.faces[:])
            for _ in range(5):                                           # small enough pieces to follow the curve
                long = [e for e in bm.edges if e.calc_length() > .06]
                if long: bmesh.ops.subdivide_edges(bm, edges=long, cuts=1); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
            bm.to_mesh(t.data); bm.free()
            for v in t.data.vertices:
                x0, z0, d = v.co.x, v.co.y, v.co.z; yy = y + x0 * sx; hw, lo, hi, e = lerp_rows(rows, yy); zz = z + z0; k = min(.999, abs((zz - (lo + hi) / 2) / ((hi - lo) / 2))); w = hw * (1 - k ** e) ** (1 / e)
                v.co = (sx * (w + .010 + d), yy, zz)
            t.data.update(); GROUPS.setdefault('Body', []).append(t); outward(t)
    # Inside: floor, panel, four seats, a pilot and an officer in helmets.
    box('Inside', (0, .3, .62), (1.55, 3.0, .04), 'Dark'); box('Inside', (0, 1.95, 1.05), (.75, .30, .40), 'Dark', (.3, 0, 0), .06); box('Inside', (0, -1.22, 1.35), (1.5, .05, 1.4), 'Liner')
    for x, y in ((.40, .62), (-.40, .62), (.42, -.75), (-.42, -.75)): box('Inside', (x, y, .92), (.48, .48, .14), 'Leather', bevel=.05); box('Inside', (x, y - .25, 1.32), (.46, .12, .76), 'Leather', (-.14, 0, 0), .05)
    for x, y in ((.40, .62),) if TOUR else ((.40, .62), (-.40, .62), (.42, -.75)):
        ball('Inside', (x, y - .06, 1.27), (.21, .14, .31), 'Navy', 18); ball('Inside', (x, y + .02, 1.72), (.10, .11, .13), 'Skin', 16); ball('Inside', (x, y - .01, 1.77), (.145, .155, .14), 'White', 20); box('Inside', (x, y + .125, 1.76), (.19, .05, .08), 'Dark', bevel=.02)
        for e in (1, -1): tube('Inside', (x + e * .20, y - .04, 1.45), (x + e * .22, y + .16, 1.18), .055, 'Navy', n=10); tube('Inside', (x + e * .22, y + .16, 1.18), (x + e * .10, y + .42, 1.16), .045, 'Navy', n=10); tube('Inside', (x + e * .10, y, 1.02), (x + e * .13, y + .42, 1.05), .075, 'Navy', n=10); tube('Inside', (x + e * .13, y + .42, 1.05), (x + e * .13, y + .55, .66), .06, 'Dark', n=10)
    # Main rotor: hub, grips and four blades, each cambered, twisted and drooping a little. Tail rotor on the left.
    H0 = V((0, -.25, 3.22)); tube('Rotor', H0 - V((0, 0, .06)), H0 + V((0, 0, .10)), .13, 'Alloy', n=20); ball('Rotor', H0 + V((0, 0, .12)), (.10, .10, .06), 'Dark', 16)
    def blade(g, at, a, r0, r1, chord, droop, axis, m):
        st, sec, bv = 14, [(-.5, 0), (-.38, .045), (-.15, .06), (.2, .04), (.5, .004), (.2, -.02), (-.15, -.035), (-.38, -.03)], []
        for i in range(st + 1):
            t = i / st; r = r0 + (r1 - r0) * t; tw = math.radians(9 * (1 - t)); ch = chord * (.55 + .45 * min(1, t * 8))
            for u, h in sec: x, z = u * ch, h * ch; bv.append(V((r, x * math.cos(tw) + z * math.sin(tw), z * math.cos(tw) - x * math.sin(tw) - droop * t * t)))
        q = Matrix.Rotation(a, 3, 'Z'); fl = [(i * 8 + k, i * 8 + (k + 1) % 8, (i + 1) * 8 + (k + 1) % 8, (i + 1) * 8 + k) for i in range(st) for k in range(8)] + [tuple(range(8)), tuple(range(st * 8, st * 8 + 8))]
        pts = [q @ p for p in bv]; pts = [V((p.z, p.x, p.y)) for p in pts] if axis == 'X' else pts
        crease(outward(add(g, 'blade', [at + p for p in pts], fl, m, [1 if f[0] // 8 == st - 1 else 0 for f in fl] if isinstance(m, list) else None)))
    for k in range(4): a = PI / 2 * k + .3; d = V((math.cos(a), math.sin(a), 0)); box('Rotor', H0 + d * .28, (.42, .12, .07), 'Alloy', (0, 0, a), .02); blade('Rotor', H0, a, .45, 5.1, .30, .16, 'Z', ['Dark', 'Gold'])
    T0 = V((-.24, -7.0, 1.84)); tube('Body', (-.02, -7.0, 1.84), (-.2, -7.0, 1.84), .06, 'Alloy'); tube('TailRotor', T0 - V((.05, 0, 0)), T0 + V((.05, 0, 0)), .07, 'Alloy')
    for k in range(2): blade('TailRotor', T0, PI * k + .5, .06, .82, .15, 0, 'X', ['Dark', 'White'])
    for g, at, r, ax in (('RotorDisc', H0 + V((0, 0, -.03)), 5.1, 2), ('TailDisc', T0, .82, 0)):
        c = [at] + [at + (V((math.cos(w), math.sin(w), 0)) if ax == 2 else V((0, math.cos(w), math.sin(w)))) * r for w in [2 * PI * i / 64 for i in range(64)]]; add(g, 'disc', c, [(0, i + 1, (i + 1) % 64 + 1) for i in range(64)], 'Disc'); PIVOT[g] = tuple(at)
    PIVOT['Rotor'] = tuple(H0); PIVOT['TailRotor'] = tuple(T0)

def boat():
    # keel z, chine half width / z, sheer half width / z
    rows = [(6.4, .95, .02, 1.02, .04, 1.18), (6.0, .55, .16, .80, .34, 1.17), (4.8, .02, .52, .42, .86, 1.12), (3.0, -.34, .86, .08, 1.20, 1.02), (1.0, -.48, 1.02, -.06, 1.34, .94), (-2.5, -.52, 1.06, -.12, 1.36, .86), (-6.0, -.50, 1.04, -.12, 1.30, .82)]
    ys = [6.4 - .2 * i for i in range(63)]; vs, fs, idx = [], [], []; K = 17
    for y in ys:
        zk, cw, cz, sw, sz = lerp_rows(rows, y); cw, sw = max(cw, .01), max(sw, .02)
        h = [(0, zk), (cw * .33, zk + (cz - zk) * .30), (cw * .36, zk + (cz - zk) * .30 + .03), (cw * .66, zk + (cz - zk) * .63), (cw * .69, zk + (cz - zk) * .63 + .03), (cw, cz), (cw + .03, cz + .05), ((cw + sw) / 2 + .03, (cz + sz) / 2), (sw, sz)]
        vs += [(x, y, z) for x, z in reversed(h)] + [(-x, y, z) for x, z in h[1:]]
    for k in range(len(ys) - 1):
        for i in range(K - 1): fs.append((k * K + i, k * K + i + 1, (k + 1) * K + i + 1, (k + 1) * K + i)); idx.append(1 if i in (1, 14) and -5.5 < ys[k] < 5.6 else 0)
    fs.append(tuple(range((len(ys) - 1) * K, len(ys) * K))); idx.append(0); crease(outward(add('Body', 'hull', vs, fs, ['Hull', 'Stripe'], idx)), 24)
    # Deck: cambered foredeck, an open cockpit with a sole, coamings all round.
    def deck(y0, y1, inner, m, z=0):
        yy = [y0 + (y1 - y0) * i / 24 for i in range(25)]; dv, df = [], []
        for y in yy:
            _, _, _, sw, sz = lerp_rows(rows, y); xs = [-sw + .01, -max(inner, sw * .5) if inner else -sw * .5, 0, max(inner, sw * .5) if inner else sw * .5, sw - .01]
            dv += [(x, y, sz + z + .10 * (1 - (x / max(sw, .05)) ** 2)) for x in xs]
        for k in range(24):
            for i in range(4):
                if inner and i in (1, 2): continue
                df.append((k * 5 + i, k * 5 + i + 1, (k + 1) * 5 + i + 1, (k + 1) * 5 + i))
        o = add('Body', 'deck', dv, df, m); bm = bmesh.new(); bm.from_mesh(o.data); [f.normal_flip() for f in bm.faces if f.normal.z < 0]; bm.to_mesh(o.data); bm.free()
    deck(6.38, 1.1, 0, 'Hull'); deck(1.1, -4.3, .95, 'Hull'); deck(-4.3, -5.95, 0, 'Hull'); box('Body', (0, -1.6, .30), (1.95, 5.45, .05), 'Deck'); 
    for sx in (1, -1): box('Body', (sx * .97, -1.6, .66), (.06, 5.45, .72), 'Deck', bevel=.02); tube('Body', (sx * 1.0, 1.0, 1.06), (sx * 1.0, -4.2, .98), .045, 'Cushion', n=10)
    box('Body', (0, 1.1, .66), (1.95, .06, .74), 'Deck'); box('Body', (0, -4.3, .62), (1.95, .06, .68), 'Deck'); [box('Body', (x, 3.3, 1.13), (.5, .6, .04), 'Dark', (-.03, 0, 0), .02) for x in (0,)]
    [box('Body', (sx * .32, y, 1.19 - .012 * (y - 3)), (.10, 1.9, .012), 'Stripe', bevel=.003) for sx in (1, -1) for y in (2.4, 4.45)]
    # Windscreen, wheel and dash, bolsters, bench, the load under a tarp, four big outboards, radar arch.
    pts = [(-.98, .75, 1.05), (-.75, 1.35, 1.10), (0, 1.62, 1.12), (.75, 1.35, 1.10), (.98, .75, 1.05)]; top = [(x * .86, y - .42, z + .46) for x, y, z in pts]; add('Glass', 'screen', pts + top, [(i, i + 1, 5 + i + 1, 5 + i) for i in range(4)], 'Glass', smooth=False)
    for a, b in list(zip(top, top[1:])) + [(pts[i], top[i]) for i in range(5)]: tube('Body', a, b, .016, 'Alloy', n=8)
    box('Body', (0, .72, .94), (1.8, .5, .34), 'Hull', (.25, 0, 0), .05); [tube('Body', (x, .47, .98), (x, .45, .99), .06, 'Chrome', n=16) for x in (-.72, -.5, -.05, .15, .35)]; box('Body', (.62, .46, 1.02), (.34, .03, .22), 'Screen', (.25, 0, 0), .01)
    wh = V((-.42, .32, 1.02)); [tube('Body', wh + V((math.cos(a), -.05 * math.sin(a), math.sin(a))) * .19, wh + V((math.cos(b), -.05 * math.sin(b), math.sin(b))) * .19, .016, 'Dark', n=6) for a, b in [(2 * PI * i / 18, 2 * PI * (i + 1) / 18) for i in range(18)]]; tube('Body', wh, wh + V((0, .2, 0)), .03, 'Alloy')
    for x in (-.45, .45): box('Body', (x, -.45, .82), (.56, .22, .62), 'Cushion', bevel=.08, seg=4); box('Body', (x, -.30, .56), (.56, .42, .12), 'Cushion', bevel=.05)
    box('Body', (0, -3.95, .58), (1.75, .5, .34), 'Cushion', bevel=.08, seg=4); [box('Body', (x, y, .50 + .28 * k), (.62, .46, .26), 'Deck', (0, 0, .08 * (x + k)), .05) for x in (-.4, .3) for y in (-2.0, -2.55, -3.1) for k in range(2)]
    for sx in (1, -1): p = [V((sx * 1.05, -3.4, .98)), V((sx * 1.0, -3.75, 1.75)), V((sx * .7, -3.85, 2.05)), V((0, -3.88, 2.1))]; [(tube('Body', a, b, .035, 'Alloy', n=10), ball('Body', b, (.035,) * 3, 'Alloy', 10)) for a, b in zip(p, p[1:])]
    lathe('Body', (0, -3.88, 2.12), (0, -3.88, 2.32), [(0, .27), (.8, .27), (1, .22)], 'White', 26); [tube('Body', (x, -3.85, 2.05), (x * 1.1, -4.3, 3.6), .008, 'Dark', n=6) for x in (.6, -.6)]
    for x in (-.93, -.31, .31, .93):
        lathe('Body', (x, -6.42, .92), (x, -6.42, 1.62), [(0, .19), (.12, .25), (.55, .26), (.85, .22), (1, .10)], 'Dark', 22, 1.35, (0, 1, 0)); box('Body', (x, -6.40, 1.02), (.50, .66, .05), 'Stripe', bevel=.02); box('Body', (x, -6.36, .30), (.17, .34, 1.25), 'Dark', bevel=.06); box('Body', (x, -6.15, .62), (.24, .30, .34), 'Alloy', bevel=.03)
        ball('Body', (x, -6.42, -.45), (.085, .34, .085), 'Dark', 16); box('Body', (x, -6.42, -.62), (.02, .22, .24), 'Dark', bevel=.006); box('Body', (x, -6.5, -.16), (.30, .46, .02), 'Dark', bevel=.006); [box('Body', (x + .11 * math.cos(a), -6.80, -.45 + .11 * math.sin(a)), (.18, .02, .10), 'Chrome', (.5, -a, 0), .006) for a in (0, 2.09, 4.19)]
    [box('Body', (sx * .5, 5.0, 1.24), (.05, .2, .05), 'Chrome', bevel=.015) for sx in (1, -1)]; ball('Body', (0, 6.25, 1.22), (.04, .08, .04), 'Red', 10)

GROUPS.clear(); PIVOT.clear(); (boat if WHAT == 'boat' else heli)()
tail = src[src.index("root = bpy.data.objects.new('bl-kestrel'"):]; name = 'bl-gofast' if WHAT == 'boat' else 'bl-tourheli' if TOUR else 'bl-policeheli'
tail = tail.replace("'bl-kestrel' if TWIN else 'bl-skylark'", repr(name)).replace("'kestrel.blend' if TWIN else 'skylark.blend'", repr(name + '.blend')).replace("print('DIALS', [[round(v, 4) for v in onpanel(*d, .004)] for d in DIALS], 'tilt', round(math.degrees(TILT), 2))", "pass")
exec(compile(tail, 'skylark.py', 'exec'))
