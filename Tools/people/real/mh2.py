# MakeHuman's base mesh, shapes, clothes and hair, read from the makehuman-data package.
import json, os, numpy as np
D = os.environ.get('MH_DATA', '/tmp/w/mh/d/usr/share/makehuman/data') + '/'
_B = np.load(D + '3dobjs/base.npz'); _T = np.load(D + 'targets.npz')
FS = _B['fgstr']; _ix = list(_B['fgidx']) + [len(FS)]
GROUPS = [b''.join(FS[_ix[i]:_ix[i + 1]]).decode() for i in range(len(_ix) - 1)]
BASE = _B['coord'].astype(float); TEX = _B['texco'].astype(float)
FACES = _B['fvert']; FUV = _B['fuvs']; FGROUP = _B['group']

def target(rel):
    k = 'targets/' + rel
    v = _T[k + '.vector.npy' if k + '.vector.npy' in _T else k + '.vector']
    i = _T[k + '.index.npy' if k + '.index.npy' in _T else k + '.index']
    return i.astype(int), v.astype(float) * (1e-3 if v.dtype.kind == 'i' else 1)

def split(v, lo, av, hi):
    return {lo: (0.5 - v) * 2, av: 1 - (0.5 - v) * 2} if v < 0.5 else {av: 1 - (v - 0.5) * 2, hi: (v - 0.5) * 2}

def body(gender=1.0, muscle=0.5, weight=0.5, height=0.5, proportions=0.8, race=None, extra=None, age=0.5):
    V = BASE.copy()
    race = race or {'african': 1 / 3, 'asian': 1 / 3, 'caucasian': 1 / 3}
    mw = split(muscle, 'minmuscle', 'averagemuscle', 'maxmuscle'); ww = split(weight, 'minweight', 'averageweight', 'maxweight')
    def add(rel, w):
        if w < 1e-4: return
        i, o = target(rel); V[i] += o * w
    aw = {'young': 1 - (age - 0.5) * 2, 'old': (age - 0.5) * 2} if age > 0.5 else {'young': 1}
    for g, a0 in {'female': 1 - gender, 'male': gender}.items():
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

def to_blender(V): return np.stack([V[:, 0] * 0.1, -V[:, 2] * 0.1, V[:, 1] * 0.1], 1)

SK = json.load(open(D + 'rigs/game_engine.mhskel'))
def joint(V, name): return V[SK['joints'][name]].mean(0)

def group_map(n):
    """MakeHuman game bone -> the bone names the game's clips use."""
    if n in ('pelvis', 'Root'): return 'Hips'
    if n in ('spine_01', 'spine_02'): return 'Abdomen'
    if n == 'spine_03': return 'Torso'
    if n == 'neck_01': return 'Neck'
    if n == 'head': return 'Head'
    return {'clavicle': 'Shoulder', 'upperarm': 'UpperArm', 'lowerarm': 'LowerArm', 'thigh': 'UpperLeg', 'calf': 'LowerLeg', 'foot': 'Foot', 'ball': 'Foot'}.get(n[:-2], 'Fist') + '.' + ('L' if n.endswith('_l') else 'R')

GE = list(SK['bones'])
def _weights():
    W = np.zeros((len(BASE), len(GE)))
    ref = {r: g for g, b in SK['bones'].items() for r in (b.get('reference') or [])}
    for b, l in json.load(open(D + 'rigs/default_weights.mhw'))['weights'].items():
        g = ref.get(b)
        if g is None:
            s = '_l' if b.endswith('.L') else '_r'
            g = 'spine_03' if b.startswith('breast') else 'hand' + s if b.startswith('metacarpal') else 'ball' + s if b.startswith('toe') else 'head'
        for v, w in l: W[v, GE.index(g)] += w
    s = W.sum(1, keepdims=True); s[s == 0] = 1
    return W / s
W = _weights()

class Proxy:
    """A piece of clothing, hair, brows, eyes: a mesh hung on the body's corners."""
    def __init__(self, path):
        z = np.load(D + path + '.npz')
        self.uv = z['texco'].astype(float); self.f = z['fvert']; self.fuv = z['fuvs']
        ref, w, off, self.scale, self.cut, mode = [], [], [], {}, [], None
        for ln in open(D + path + '.mhclo'):
            s = ln.split()
            if not s or s[0] == '#': continue
            if s[0] in ('x_scale', 'y_scale', 'z_scale'): self.scale[s[0][0]] = (int(s[1]), int(s[2]), float(s[3]))
            elif s[0] == 'verts': mode = 'v'
            elif s[0] == 'delete_verts': mode = 'd'
            elif mode and not s[0][0].isdigit(): mode = None if mode == 'd' else mode
            elif mode == 'v':
                if len(s) == 1: ref.append([int(s[0])] * 3); w.append([1, 0, 0]); off.append([0, 0, 0])
                elif len(s) >= 9: ref.append([int(x) for x in s[:3]]); w.append([float(x) for x in s[3:6]]); off.append([float(x) for x in s[6:9]])
                elif len(s) == 6: ref.append([int(x) for x in s[:3]]); w.append([float(x) for x in s[3:6]]); off.append([0, 0, 0])
            elif mode == 'd':
                i = 0
                while i < len(s):
                    if i + 2 < len(s) and s[i + 1] == '-': self.cut += range(int(s[i]), int(s[i + 2]) + 1); i += 3
                    else: self.cut.append(int(s[i])); i += 1
        self.ref = np.array(ref); self.w = np.array(w, float); self.off = np.array(off, float)
        assert len(self.ref) >= self.f.max() + 1, (path, len(self.ref), self.f.max())
    def fit(self, V):
        sc = np.array([abs(V[self.scale[a][0]][i] - V[self.scale[a][1]][i]) / self.scale[a][2] if a in self.scale else 1 for i, a in enumerate('xyz')])
        return (V[self.ref] * self.w[..., None]).sum(1) + self.off * sc
    def weights(self):
        w = (W[self.ref] * self.w[..., None]).sum(1); w[w < 0] = 0
        return w / np.maximum(w.sum(1, keepdims=True), 1e-9)

def rot(a, b):
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); v = np.cross(a, b); c = a @ b
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K / (1 + c)
def about(ax, deg):
    ax = ax / np.linalg.norm(ax); t = np.radians(deg); K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]])
    return np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K

FIST = {'index': (50, 70, 40), 'middle': (72, 90, 50), 'ring': (76, 94, 52), 'pinky': (78, 92, 52), 'thumb': (22, 38, 40)}
PUNCH = {'index': (84, 100, 66), 'middle': (84, 104, 66), 'ring': (86, 104, 66), 'pinky': (88, 102, 64),      # closed on nothing
         'thumb': ((.72, .42, -.55), (.62, -.12, -.77), (.3, -.93, -.2))}      # and the thumb over the fingers: along the hand, to its side, out of its back

def pose(V, want, curl=1.0, fist='', by=None):
    """Bends the A-pose body so limbs point along `want` (bone -> direction, Blender axes). Returns one 3x4 per bone.
    fist: the side ('l' or 'r') whose fingers close, as if round a handle (FIST) or to hit with (PUNCH)."""
    Vb = to_blender(V); M = {}
    def J(n, e='head'): return Vb[SK['joints'][n + '____' + e]].mean(0)
    for n, b in SK['bones'].items():
        def up(n):
            if n in M: return
            p = SK['bones'][n]['parent']
            if p: up(p)
            P = M[p] if p else (np.eye(3), np.zeros(3))
            h = J(n); R, t = P
            if n in want:
                cur = R @ (J(n, 'tail') - h); Q = rot(cur, np.array(want[n]))
                hw = R @ h + t; R = Q @ R; t = hw - R @ h
            elif n[:-5] in ('index', 'middle', 'ring', 'pinky', 'thumb'):
                s = n[-1]; seg = int(n[-3])
                ang = 8 if n[0] == 't' else {1: 12, 2: 18, 3: 14}[seg] + (4 if n[0] in 'rp' else 0)
                ax = J('index_01_' + s) - J('pinky_01_' + s)
                bend_by = (by or FIST)[n[:-5]][seg - 1] if s == fist else ang * curl
                if by and s == fist:      # each bone aimed on its own, so the fingers lie shut side by side
                    out = J('middle_01_' + s) - J('hand_' + s); out /= np.linalg.norm(out); ax = ax - out * (ax @ out); ax /= np.linalg.norm(ax); back = np.cross(out, ax) * (1 if s == 'l' else -1)
                    if n[0] == 't': a, b_, c = bend_by
                    else: th = np.radians(sum(by[n[:-5]][:seg])); a, b_, c = np.cos(th), {'i': -.06, 'm': 0, 'r': .08, 'p': .16}[n[0]], -np.sin(th)
                    Q = rot(R @ (J(n, 'tail') - h), M['hand_' + s][0] @ (out * a + ax * b_ + back * c)); hw = R @ h + t; R = Q @ R; M[n] = (R, hw - R @ h); return
                Q = about(R @ ax, bend_by * (1 if s == 'l' else -1))
                if seg == 1:     # resting fingers lie side by side, the thumb near them
                    d = R @ (J(n, 'tail') - h); m = R @ (J('middle_01_' + s, 'tail') - J('middle_01_' + s)); d /= np.linalg.norm(d); m /= np.linalg.norm(m)
                    Q = Q @ rot(d, d + (m - d) * (.3 if n[0] == 't' else .8))
                hw = R @ h + t; R = Q @ R; t = hw - R @ h
            M[n] = (R, t)
        up(n)
    return M
def bend(P, w, M):
    out = np.zeros_like(P)
    for k, n in enumerate(GE):
        if w[:, k].any(): R, t = M[n]; out += w[:, k:k + 1] * (P @ R.T + t)
    return out
