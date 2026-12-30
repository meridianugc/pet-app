"""Loose things of the war zones, drawn with the same surfaces as the street (War.shader): doors that open, the low wall
of a window you climb through, a charge for a door, the supply crate and its parachute, the scout drone, a burning drum.
python3 props.py OUT.bytes [--render out.png]     read by Visual/WarProps.cs. Here x runs along it, y into it, z up."""
import sys, math, random, struct, numpy as np
import geo as G
from geo import cbox, tube, rgb, hull, put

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

ALL = dict(doorwood=doorwood, doorsheet=doorsheet, sill=sill, charge=charge, crate=crate, chute=chute, drone=drone, blade=prop_, firedrum=firedrum, smokecan=smokecan)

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
            v = np.c_[np.round(p, 4), np.round(q * 127), w, np.round(np.clip(c, 0, 1) * 255)]; u, ix = np.unique(v, axis=0, return_inverse=True); ix = ix.ravel(); assert len(u) < 65536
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
        at = dict(doorwood=(-4.2, 0, 0), doorsheet=(-2.8, 0, 0), sill=(0, 0, 0), charge=(1.7, 0, 1), crate=(3, 0, 0), chute=(3, 0, 0), drone=(1.9, 0, 2), blade=(2.4, 0, 1.6), firedrum=(4.6, 0, 0), smokecan=(1.5, 0, .1))
        for name, d in soups.items():
            for T, N, ax, C in d.values():
                me = bpy.data.meshes.new(name); me.from_pydata((T.reshape(-1, 3) + at[name]).tolist(), [], np.arange(len(T) * 3).reshape(-1, 3).tolist()); l = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); C = np.asarray(C, float); C = np.where(C > .04, ((C + .055) / 1.055) ** 2.4, C / 12.92)
                l.data.foreach_set('color', np.concatenate([C.reshape(-1, 3), np.ones((len(T) * 3, 1))], 1).astype('f').ravel()); me.materials.append(mt); s.collection.objects.link(bpy.data.objects.new(name, me))
        L = bpy.data.lights.new('s', 'SUN'); L.energy = 4; L.angle = .02; q = bpy.data.objects.new('s', L); s.collection.objects.link(q); q.rotation_euler = V((-.4, -.7, .6)).to_track_quat('Z', 'Y').to_euler()
        K = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(K); s.camera = K; K.location = (0, -9.5, 2.6); K.rotation_euler = (V((.4, 0, 2.2)) - K.location).to_track_quat('-Z', 'Y').to_euler(); K.data.lens = 30
        s.render.resolution_x = 1800; s.render.resolution_y = 1000; s.render.filepath = sys.argv[sys.argv.index('--render') + 1]; bpy.ops.render.render(write_still=True)
