# MakeHuman (CC0) base mesh + targets, loaded without MakeHuman itself.
import gzip, json, os, numpy as np
D = '/tmp/ext/mpfb2/src/mpfb/data'

def load_obj(path):
    V, VT, F, FT, G = [], [], [], [], []
    g = None
    for line in open(path):
        if line.startswith('v '): V.append([float(x) for x in line.split()[1:4]])
        elif line.startswith('vt '): VT.append([float(x) for x in line.split()[1:3]])
        elif line.startswith('g '): g = line.split()[1]
        elif line.startswith('f '):
            idx = [p.split('/') for p in line.split()[1:]]
            F.append([int(p[0]) - 1 for p in idx])
            FT.append([int(p[1]) - 1 if len(p) > 1 and p[1] else -1 for p in idx])
            G.append(g)
    return np.array(V, float), np.array(VT, float) if VT else None, F, FT, G

_base = None
def base():
    global _base
    if _base is None: _base = load_obj(D + '/3dobjs/base.obj')
    return _base

_tcache = {}
def target(rel):
    if rel in _tcache: return _tcache[rel]
    p = D + '/targets/' + rel + '.target.gz'
    idx, off = [], []
    with gzip.open(p, 'rt') as f:
        for line in f:
            if not line.strip() or line[0] == '#': continue
            s = line.split(); idx.append(int(s[0])); off.append([float(s[1]), float(s[2]), float(s[3])])
    r = (np.array(idx, int), np.array(off, float).reshape(-1, 3))
    _tcache[rel] = r
    return r

def _split(v, lowname, avgname, highname):
    # MakeHuman style: 0..0.5 blends low->average, 0.5..1 blends average->high
    if v < 0.5: return {lowname: (0.5 - v) * 2, avgname: 1 - (0.5 - v) * 2}
    return {avgname: 1 - (v - 0.5) * 2, highname: (v - 0.5) * 2}

def body(gender=1.0, muscle=0.5, weight=0.5, height=0.5, proportions=0.8, race=None, extra=None, age=0.5):
    V, VT, F, FT, G = base()
    V = V.copy()
    race = race or {'african': 1/3, 'asian': 1/3, 'caucasian': 1/3}
    gw = {'female': 1 - gender, 'male': gender}
    mw = _split(muscle, 'minmuscle', 'averagemuscle', 'maxmuscle')
    ww = _split(weight, 'minweight', 'averageweight', 'maxweight')
    def add(rel, w):
        if w < 1e-4: return
        i, o = target(rel); V[i] += o * w
    aw = {'young': 1 - (age - 0.5) * 2, 'old': (age - 0.5) * 2} if age > 0.5 else {'young': 1}
    for g, a0 in gw.items():
      for ag, e in aw.items():
        a = a0 * e
        for r, b in race.items(): add('macrodetails/%s-%s-%s' % (r, g, ag), a * b)
        for m, c in mw.items():
            for wt, d in ww.items():
                add('macrodetails/universal-%s-%s-%s-%s' % (g, ag, m, wt), a * c * d)
                if height > 0.5: add('macrodetails/height/%s-%s-%s-%s-maxheight' % (g, ag, m, wt), a * c * d * (height - 0.5) * 2)
                elif height < 0.5: add('macrodetails/height/%s-%s-%s-%s-minheight' % (g, ag, m, wt), a * c * d * (0.5 - height) * 2)
                if proportions > 0.5: add('macrodetails/proportions/%s-%s-%s-%s-idealproportions' % (g, ag, m, wt), a * c * d * (proportions - 0.5) * 2)
    for rel, w in (extra or {}).items(): add(rel, w)
    return V

def to_blender(V):
    # MakeHuman: Y up, +Z front, decimeters. Blender: Z up, -Y front, meters.
    return np.stack([V[:, 0] * 0.1, -V[:, 2] * 0.1, V[:, 1] * 0.1], 1)

def groups():
    return json.load(open(D + '/mesh_metadata/basemesh_vertex_groups.json'))

def group_verts(name, gr=None):
    gr = gr or groups()
    out = []
    for a, b in gr[name]: out.extend(range(a, b + 1))
    return out

def joint(Vb, name, gr=None):
    return Vb[group_verts(name, gr)].mean(0)

def weights(rig='game_engine'):
    return json.load(open(D + '/rigs/standard/weights.%s.json' % rig))['weights']
