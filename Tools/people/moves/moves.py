"""Every movement a fighter needs, for the game's own people.

python3 moves.py <person.fbx> <ual1.glb> <ual2.glb> <out.fbx> [out.blend]

Half are the CC0 clips of Quaternius' Universal Animation Library 1 and 2 (Standard), moved to our skeleton: directions
of limbs carry over, then legs and hips are solved again so feet land where they did. The rest is made here by hand:
sidesteps, crouched sidesteps, going flat, crawling, hits from the side and in the leg.
Everything runs in place. Our people face -Y, Z is up, +X is their left.
"""
import bpy, sys, math
import numpy as np
from mathutils import Matrix, Vector, Quaternion, Euler

FPS = 30
V = Vector
X, Y, Z = V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))
def rx(d): return Quaternion(X, math.radians(d))
def ry(d): return Quaternion(Y, math.radians(d))
def rz(d): return Quaternion(Z, math.radians(d))
def ease(t): t = min(1, max(0, t)); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t
def keys(t, *ks):
    """Smooth value along (time, value) keys."""
    if t <= ks[0][0]: return ks[0][1]
    for (a, u), (b, v) in zip(ks, ks[1:]):
        if t <= b: return mix(u, v, ease((t - a) / (b - a)))
    return ks[-1][1]

class Rig:
    """Rest skeleton of one of our people; poses are built as world rotations plus the Body's place."""
    ORDER = ['Bone', 'Body', 'Hips', 'Abdomen', 'Torso', 'Neck', 'Head'] + [b + s for s in ('.L', '.R') for b in ('Shoulder', 'UpperArm', 'LowerArm', 'Fist', 'UpperLeg', 'LowerLeg', 'Foot')]
    def __init__(self, arm):
        self.arm = arm; B = arm.data.bones; self.m = {n: B[n].matrix_local.copy() for n in self.ORDER}; self.up = {n: B[n].parent.name if B[n].parent else None for n in self.ORDER}
        self.at = {n: self.m[n].translation.copy() for n in self.ORDER}; self.rest = {n: self.m[n].to_quaternion() for n in self.ORDER}
        self.hip = self.at['UpperLeg.L'].z; self.ankle = self.at['Foot.L'].z
        self.thigh = (self.at['LowerLeg.L'] - self.at['UpperLeg.L']).length; self.shin = (self.at['Foot.L'] - self.at['LowerLeg.L']).length

class Pose:
    """turn[b]: world rotation on top of the rest pose. body: where the Body bone sits."""
    def __init__(self, rig):
        self.r = rig; self.turn = {n: Quaternion() for n in rig.ORDER}; self.body = rig.at['Body'].copy()
    def copy(self):
        p = Pose(self.r); p.turn = {k: v.copy() for k, v in self.turn.items()}; p.body = self.body.copy(); return p
    def places(self):
        r = self.r; at = {'Bone': r.at['Bone'].copy(), 'Body': self.body.copy()}
        for n in r.ORDER[2:]:
            p = r.up[n]; at[n] = at[p] + self.turn[p] @ (r.at[n] - r.at[p])
        return at
    def spin(self, q, *names):
        for n in names: self.turn[n] = q @ self.turn[n]
    TRUNK = ['Hips', 'Abdomen', 'Torso', 'Neck', 'Head'] + [b + s for s in ('.L', '.R') for b in ('Shoulder', 'UpperArm', 'LowerArm', 'Fist')]
    def bend(self, q, start='Abdomen'):
        """Turns everything from this bone of the trunk upward."""
        t = self.TRUNK; i = t.index(start); self.spin(q, *t[i:])
    def head(self, q, k=1): self.spin(Quaternion().slerp(q, 0.4 * k), 'Neck'); self.spin(Quaternion().slerp(q, k), 'Head')
    def leg(self, s, ankle, knee, foot=None):
        """Solves a leg: ankle to a point, knee toward a direction. foot: world turn of the foot from rest."""
        r = self.r; hip = self.places()['UpperLeg' + s]; d = ankle - hip; a, b = r.thigh, r.shin
        L = min(max(d.length, abs(a - b) + .01), (a + b) * .9985); u = d.normalized(); k = knee - u * knee.dot(u); k.normalize()
        c = (a * a + L * L - b * b) / (2 * a * L); c = min(1, max(-1, c)); n = hip + u * (a * c) + k * (a * math.sqrt(max(0, 1 - c * c))); end = hip + u * L
        for bone, frm, to, rest in (('UpperLeg', hip, n, r.at['LowerLeg' + s] - r.at['UpperLeg' + s]), ('LowerLeg', n, end, r.at['Foot' + s] - r.at['LowerLeg' + s])):
            self.turn[bone + s] = aim(rest, -Y, to - frm, k)
        if foot is not None: self.turn['Foot' + s] = foot
    def arm(self, s, hand, elbow, fist=None):
        r = self.r; at = self.places()['UpperArm' + s]; a = (r.at['LowerArm' + s] - r.at['UpperArm' + s]).length; b = (r.at['Fist' + s] - r.at['LowerArm' + s]).length
        d = hand - at; L = min(max(d.length, abs(a - b) + .01), (a + b) * .998); u = d.normalized(); k = elbow - u * elbow.dot(u); k.normalize()
        c = min(1, max(-1, (a * a + L * L - b * b) / (2 * a * L))); n = at + u * (a * c) + k * (a * math.sqrt(max(0, 1 - c * c))); end = at + u * L
        q1 = (r.at['LowerArm' + s] - r.at['UpperArm' + s]).rotation_difference(n - at); q2 = (r.at['Fist' + s] - r.at['LowerArm' + s]).rotation_difference(end - n)
        self.turn['UpperArm' + s] = q1; self.turn['LowerArm' + s] = q2; self.turn['Fist' + s] = fist if fist is not None else q2

def aim(rest_dir, rest_hint, to, hint):
    """The turn that takes one direction to another and keeps the hint (the knee) on its side."""
    def frame(d, h):
        d = d.normalized(); h = (h - d * h.dot(d)).normalized(); return Matrix((d, h, d.cross(h))).transposed()
    return (frame(to, hint) @ frame(rest_dir, rest_hint).transposed()).to_quaternion()

# ---------- Clips from the library ----------

UAL1 = {'Hips': 'DEF-hips', 'Abdomen': 'DEF-spine.001', 'Torso': 'DEF-spine.003', 'Neck': 'DEF-neck', 'Head': 'DEF-head'}
UAL2 = {'Hips': 'pelvis', 'Abdomen': 'spine_01', 'Torso': 'spine_03', 'Neck': 'neck_01', 'Head': 'Head'}
for s, t in (('.L', '_l'), ('.R', '_r')):
    for ours, one, two in (('Shoulder', 'shoulder', 'clavicle'), ('UpperArm', 'upper_arm', 'upperarm'), ('LowerArm', 'forearm', 'lowerarm'), ('Fist', 'hand', 'hand'), ('UpperLeg', 'thigh', 'thigh'), ('LowerLeg', 'shin', 'calf'), ('Foot', 'foot', 'foot')):
        UAL1[ours + s] = 'DEF-' + one + s; UAL2[ours + s] = two + t

class Library:
    def __init__(self, path, names):
        old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=path); new = [o for o in bpy.data.objects if o not in old]
        self.arm = [o for o in new if o.type == 'ARMATURE'][0]; self.names = names; self.acts = {a.name.split('.')[0]: a for a in bpy.data.actions}; self.fps = 24
        B = self.arm.data.bones; self.rest = {k: B[v].matrix_local.to_quaternion() for k, v in names.items()}; self.at = {k: B[v].head_local.copy() for k, v in names.items()}
        self.hip = self.at['UpperLeg.L'].z; self.ankle = self.at['Foot.L'].z
    def read(self, clip, frame):
        a = self.arm; act = self.acts[clip]; a.animation_data_create(); a.animation_data.action = act
        if act.slots: a.animation_data.action_slot = act.slots[0]
        f = act.frame_range[0] + frame; bpy.context.scene.frame_set(int(f), subframe=f - int(f))
        P = a.pose.bones; return {k: (P[v].matrix.to_quaternion(), P[v].head.copy()) for k, v in self.names.items()}
    def length(self, clip): r = self.acts[clip].frame_range; return r[1] - r[0]

LIMB = {'UpperArm': 'LowerArm', 'LowerArm': 'Fist', 'UpperLeg': 'LowerLeg', 'LowerLeg': 'Foot'}

def take(rig, lib, clip, frame, rise=0.0, still=False):
    """One frame of a library clip on our skeleton. rise: how much of a crouch to give back (0..1). still: hips stay over the root."""
    src = lib.read(clip, frame); p = Pose(rig); k = rig.hip / lib.hip
    for n in rig.ORDER[2:]:
        q, _ = src[n]; d = q @ lib.rest[n].inverted(); base = n[:-2] if n.endswith(('.L', '.R')) else n
        if base in LIMB:
            c = LIMB[base] + n[-2:]; a = (lib.at[c] - lib.at[n]).normalized(); b = (rig.at[c] - rig.at[n]).normalized(); d = d @ b.rotation_difference(a)
        elif base == 'Fist': d = d @ (rig.at[n] - rig.at['LowerArm' + n[-2:]]).normalized().rotation_difference((lib.at[n] - lib.at['LowerArm' + n[-2:]]).normalized())
        p.turn[n] = d
    p.turn['Body'] = p.turn['Hips'].copy()
    # The middle between the hip joints is where the pelvis is, on both.
    mid = (src['UpperLeg.L'][1] + src['UpperLeg.R'][1]) / 2; low = lib.hip - mid.z; z = mid.z + low * rise
    want = V((mid.x, mid.y, z)) * k; now = p.places(); have = (now['UpperLeg.L'] + now['UpperLeg.R']) / 2; p.body += want - have
    for s in ('.L', '.R'):
        knee = src['LowerLeg' + s][1] - (src['UpperLeg' + s][1] + src['Foot' + s][1]) / 2; f = src['Foot' + s][1]
        hint = knee.normalized() if knee.length > .02 else src['UpperLeg' + s][0] @ lib.rest['UpperLeg' + s].inverted() @ -Y
        ank = V((f.x * k, f.y * k, max(.02, f.z - lib.ankle) * (1 if f.z - lib.ankle > .02 else 0) * k + rig.ankle if f.z > lib.ankle - .03 else f.z * k))
        p.leg(s, ank, hint, p.turn['Foot' + s])
    return p

def clip(rig, lib, name, rise=0.0, start=0, end=None, speed=1.0, shift=None, after=None):
    n = lib.length(name) if end is None else end; count = max(2, round((n - start) / lib.fps * FPS / speed)); out = []
    for i in range(count + 1):
        p = take(rig, lib, name, start + (n - start) * i / count, rise)
        if after: after(p, i / count)
        out.append(p)
    return out

# ---------- Made by hand ----------

def legs(p, L, R, turnL=0, turnR=0, tipL=0, tipR=0, wide=.22, rollL=0, rollR=0):
    """Feet at (x, y, height) from the root; toes turned out by degrees, heel lifted by tip degrees."""
    for s, at, yaw, tip, side in (('.L', L, turnL, tipL, 1), ('.R', R, -turnR, tipR, -1)):
        z = rz(yaw); f = z @ rx(-tip); r = p.r; toe = z @ V((0, -.13, 0)); lift = math.sin(math.radians(max(0, tip))) * .13
        p.leg(s, V((at[0], at[1], at[2] + r.ankle + lift)), z @ V((wide * side, -1, 0)), f)

def guard(p, k=1.0):
    """Hands up in front of the chest, as if on a gun; the gun's own code places them exactly."""
    at = p.places(); chest = (at['UpperArm.L'] + at['UpperArm.R']) / 2; f = p.turn['Torso']; s = p.r.hip
    p.arm('.R', chest + f @ V((-.07, -.27, -.09)) * s, V((-.8, .1, -1))); p.arm('.L', chest + f @ V((.05, -.45, -.07)) * s, V((.6, 0, -1)))

def fighter(rig, low, blade=22, lean=8):
    """Standing ready: bladed hips, knees soft, weight a little forward. low: how far the hips come down (share of leg length)."""
    p = Pose(rig); p.body = rig.at['Body'] + V((0, .02, -low * rig.hip)); q = rz(-blade)
    p.spin(q, 'Body', *Pose.TRUNK); p.bend(rx(lean) , 'Abdomen'); p.bend(rz(blade * .5), 'Abdomen'); p.bend(rz(blade * .5), 'Torso'); p.head(rx(-lean * .8)); return p

def gait(rig, way, low, T, speed, stand, lift, lean=8, blade=22, sway=.02, bob=.014, duty=.6):
    """A walk in one direction with the chest square to the target. way: (x, y) the body goes; stand: resting places of the two feet."""
    n = round(T * FPS); out = []; s = rig.hip; step = speed * T * duty     # how far a planted foot travels back under the body
    for i in range(n + 1):
        t = i / n; p = fighter(rig, low, blade, lean); feet = []
        for j in (0, 1):
            u = (t + j * .5) % 1
            if u < duty: a = u / duty; go = .5 - a; h = 0; tip = 26 * ease((a - .72) / .28)
            else: a = (u - duty) / (1 - duty); go = -.5 + ease(a); h = math.sin(math.pi * a) * lift; tip = 26 * (1 - ease(a * 1.6)) - 8 * math.sin(math.pi * a)
            b = stand[j]; feet.append((V((b[0] * s + way[0] * go * step, b[1] * s + way[1] * go * step, h * s)), tip * (1 if way[1] < -.5 else .55)))
        w = math.cos(2 * math.pi * (t - duty / 2)); p.body += V((sway * w * s, 0, -bob * math.cos(4 * math.pi * (t - duty / 2 + .25)) * s * -1))
        p.spin(ry(2.5 * w), 'Body', 'Hips'); p.bend(ry(-1.5 * w), 'Abdomen'); p.bend(rz(2.5 * math.sin(2 * math.pi * t)), 'Abdomen'); p.head(rz(-2 * math.sin(2 * math.pi * t)))
        legs(p, feet[0][0], feet[1][0], 12, 30, feet[0][1], feet[1][1]); guard(p); out.append(p)
    out[-1] = out[0].copy(); return out

STAND = ((.115, -.13), (-.13, .14)); LOW = ((.13, -.21), (-.13, .2))

def idle(rig, low, stand, lean, tip=0, n=60):
    out = []
    for i in range(n + 1):
        b = math.sin(2 * math.pi * i / n); p = fighter(rig, low, 22, lean); p.body += V((.004 * math.cos(2 * math.pi * i / n), 0, .005 * b)); p.bend(rx(-.9 * b), 'Torso'); p.head(rx(.7 * b))
        legs(p, V((*[c * rig.hip for c in stand[0]], 0)), V((*[c * rig.hip for c in stand[1]], 0)), 12, 30, 0, tip); guard(p); out.append(p)
    return out

def blend(a, b, t):
    p = a.copy(); p.body = a.body.lerp(b.body, t)
    for n in p.turn: p.turn[n] = a.turn[n].slerp(b.turn[n] if a.turn[n].dot(b.turn[n]) >= 0 else -b.turn[n], t)
    return p

def struck(rig, n, kind, side=1):
    """A bullet lands: fast out, slow back. kind: chest, shoulder, leg, head."""
    out = []; s = rig.hip
    for i in range(n + 1):
        t = i / n; k = keys(t, (0, 0), (.16, 1), (.36, .75), (1, 0)); late = keys(t, (0, 0), (.3, 1), (.55, .7), (1, 0)); low = .05
        p = fighter(rig, low + (.07 * late if kind != 'leg' else .2 * late), 22, 8); L = V((STAND[0][0] * s, STAND[0][1] * s, 0)); R = V((STAND[1][0] * s, STAND[1][1] * s, 0)); tl = tr = 0
        if kind == 'chest':
            p.body += V((0, .13 * late, 0)); p.bend(rx(-20 * k), 'Abdomen'); p.bend(rx(16 * late), 'Torso'); p.head(rx(20 * k)); R += V((-.03, .2 * ease(t * 4) * (1 - ease((t - .6) / .4)), .07 * math.sin(math.pi * min(1, t * 4))))
        elif kind == 'shoulder':
            p.body += V((-.03 * side, .08, 0)) * late; p.bend(rz(-34 * side * k), 'Abdomen'); p.bend(ry(9 * side * k), 'Abdomen'); p.bend(rx(-8 * k), 'Torso'); p.head(rz(20 * side * k)); R += V((0, .12, 0)) * late
        elif kind == 'leg':
            p.body += V((.05 * side, -.05, 0)) * late; p.bend(rx(26 * late), 'Abdomen'); p.bend(ry(10 * side * k), 'Abdomen'); p.head(rx(-14 * late)); tr = 40 * late; tl = 6 * late
        else:
            p.body += V((0, .1 * late, 0)); p.bend(rx(-10 * k), 'Abdomen'); p.head(rx(-34 * k)); p.head(rz(18 * side * k)); R += V((0, .14, 0)) * late
        legs(p, L, R, 12, 30, tl, tr); guard(p); out.append(p)
    return out

def flat(rig, crawl=0.0, n=60, scoot=False):
    """Flat on the stomach, up on the elbows behind a gun. crawl: how far one pull goes."""
    out = []; s = rig.hip
    for i in range(n + 1):
        t = i / n; w = math.sin(2 * math.pi * t); p = Pose(rig); all_ = ['Body', *Pose.TRUNK]; b = .004 * w if not crawl else 0
        p.spin(rx(88), *all_); p.body = V((.02 * w if crawl else 0, .34 * s, .135 * s + b + (.02 * abs(w) if crawl else 0)))
        if crawl: p.spin(ry(7 * w), 'Body', 'Hips'); p.spin(rz(7 * w), 'Body', 'Hips')
        p.bend(rx(-14), 'Abdomen'); p.bend(rx(-13), 'Torso'); p.head(rx(-34)); p.spin(rx(-16), 'Head')
        at = p.places()
        for g, side in (('.L', 1), ('.R', -1)):
            u = .5 + .5 * math.sin(2 * math.pi * t + (0 if side > 0 else math.pi)) if crawl else 0; h = at['UpperLeg' + g]
            # The knee comes up along the ground and pushes away again.
            ank = V((h.x + side * mix(.1, .3, u) * s, h.y + mix(.86, .55, u) * s, .07 * s)); p.leg(g, ank, V((side * 1.0, -.25, -.12)), rz(side * 50) @ rx(82))
            q = p.places()['UpperArm' + g]; r = -math.cos(2 * math.pi * t) * side * crawl * .5
            p.arm(g, V((side * .05 * s if not crawl else side * .13 * s, q.y - (.36 if side < 0 else .46) * s + r, (.2 if not crawl else .07) * s)), V((side * .7, 0, -1)))
        out.append(p)
    if n: out[-1] = out[0].copy()
    return out

def grounded(p):
    """No foot or knee under the ground halfway through a move."""
    r = p.r
    for g, side in (('.L', 1), ('.R', -1)):
        at = p.places(); a = at['Foot' + g].copy(); toe = p.turn['Foot' + g] @ V((0, -.16, -.06)); low = max(r.ankle * .8, .03 - toe.z)
        if a.z < low: k = at['LowerLeg' + g] - (at['UpperLeg' + g] + a) / 2; a.z = low; p.leg(g, a, k.normalized() if k.length > .03 else -Y, p.turn['Foot' + g])
        k = p.places()['LowerLeg' + g].z
        if k < .06: p.body.z += .06 - k
    return p

def between(a, b, n, via=None, at=.5):
    """From one pose to another, by way of a third."""
    out = []
    for i in range(n + 1):
        t = i / n
        if via is None: out.append(blend(a, b, ease(t)))
        elif t < at: out.append(blend(a, via, ease(t / at)))
        else: out.append(blend(via, b, ease((t - at) / (1 - at))))
    return [out[0]] + [grounded(p) for p in out[1:-1]] + [out[-1]]

def kneel(rig):
    """One knee on the ground, the other foot flat in front."""
    s = rig.hip; out = []
    for i in range(61):
        b = math.sin(2 * math.pi * i / 60); p = fighter(rig, .47, 20, 6); p.body += V((0, .04, .004 * b)); p.bend(rx(-.8 * b), 'Torso')
        p.leg('.L', V((.13 * s, -.3 * s, rig.ankle)), V((.2, -1, .3)), rz(8)); p.leg('.R', V((-.12 * s, .42 * s, rig.ankle * 1.35)), V((-.12, -.35, -1)), rz(-6) @ rx(58)); guard(p); out.append(p)
    return out

def vault(rig, n=22):
    """Over something waist high, one hand on it, legs swinging past on the left. The game carries the body across and up."""
    out = []; s = rig.hip; a = fighter(rig, .06, 0, 14)
    for i in range(n + 1):
        t = i / n; up = math.sin(math.pi * min(1, max(0, (t - .08) / .84))); p = fighter(rig, .05 + .16 * keys(t, (0, 1), (.14, .3), (.8, .2), (.9, 1), (1, 0)), 0, 10 + 28 * up)
        p.spin(ry(-24 * up), 'Body', *Pose.TRUNK); p.body += V((-.06, 0, .3)) * up * s; at = p.places()
        for g, side, lag in (('.L', 1, 0), ('.R', -1, .12)):
            u = math.sin(math.pi * min(1, max(0, (t - .06 - lag) / .76))); h = at['UpperLeg' + g]; ground = V((side * .1 * s, mix(.2, -.24, t) * s * (1 if side > 0 else -1), rig.ankle)); air = V((h.x + .22 * s, h.y - .3 * s, h.z - .42 * s)); p.leg(g, ground.lerp(air, u), V((.35 * u + .1 * side, -1, .5 * u)), rx(20 * u))
        q = at['UpperArm.R']; p.arm('.L', at['UpperArm.L'] + V((.42, -.2, .02)) * s, V((.4, .5, -1))); down = V((-.2 * s, mix(-.38, .3, t) * s, q.z - .55 * s)); hang = q + V((-.12, -.2, -.42)) * s; p.arm('.R', hang.lerp(down, ease(up * 1.6)), V((-1, .4, 0))); out.append(p)
    return out

def make(rig, one, two):
    C = {}; bent = .17        # a crouch a little higher than the library's: the game's cover heights count on it
    def ready(p, t): guard(p)
    def aimed(p, t):
        # The library bends low over its knees; a gun needs the chest up and the eyes level.
        p.bend(rx(-17), 'Abdomen'); p.bend(rx(-15), 'Torso'); f = p.turn['Head'] @ -Y; p.head(rx(math.degrees(math.asin(max(-1, min(1, f.z)))) + 4), 1); guard(p)
    C['aim'] = idle(rig, .045, STAND, 8)
    C['aimf'] = gait(rig, (0, -1), .06, .8, 1.7, ((.1, 0), (-.1, 0)), .085, 10); C['aimb'] = gait(rig, (0, 1), .06, .8, 1.5, ((.11, 0), (-.11, 0)), .07, 9)
    C['aiml'] = gait(rig, (1, 0), .065, .66, 1.35, ((.2, -.09), (-.2, .1)), .06, 9); C['aimr'] = gait(rig, (-1, 0), .065, .66, 1.35, ((.2, -.09), (-.2, .1)), .06, 9)
    C['low'] = clip(rig, one, 'Crouch_Idle_Loop', bent, after=aimed)
    C['lowf'] = gait(rig, (0, -1), .5, .8, 1.5, ((.12, 0), (-.12, 0)), .07, 24, 14, .015, .012)
    C['lowb'] = gait(rig, (0, 1), .5, .8, 1.3, ((.13, 0), (-.13, 0)), .06, 22, 18, .015, .012)
    C['lowl'] = gait(rig, (1, 0), .48, .74, 1.0, ((.22, -.16), (-.22, .17)), .05, 20, 26, .015, .01); C['lowr'] = gait(rig, (-1, 0), .48, .74, 1.0, ((.22, -.16), (-.22, .17)), .05, 20, 26, .015, .01)
    C['kneel'] = kneel(rig)
    C['sprint'] = clip(rig, one, 'Sprint_Loop', after=ready)
    C['slide'] = clip(rig, two, 'Slide_Start') + clip(rig, two, 'Slide_Loop', end=12)[1:]; C['slideup'] = clip(rig, two, 'Slide_Exit')
    C['hitchest'] = struck(rig, 15, 'chest'); C['hithead'] = struck(rig, 15, 'head'); C['hitleft'] = struck(rig, 15, 'shoulder', -1); C['hitright'] = struck(rig, 15, 'shoulder', 1); C['hitleg'] = struck(rig, 24, 'leg')
    C['knockback'] = clip(rig, two, 'Hit_Knockback'); C['getup'] = clip(rig, two, 'LayToIdle', speed=1.25)
    C['throw'] = clip(rig, two, 'OverhandThrow', speed=1.3); C['climb'] = vault(rig)
    C['prone'] = flat(rig); C['crawl'] = flat(rig, .42, 36)
    stand, low, down = C['aim'][0], C['low'][0], C['prone'][0]
    C['drop'] = between(stand, down, 17, blend(low, down, .42), .45); C['rise'] = between(down, stand, 22, blend(low, down, .36), .55)
    return C

def write(rig, C):
    arm = rig.arm; arm.animation_data_clear()
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    for b in arm.pose.bones: b.rotation_mode = 'QUATERNION'
    for name, frames in C.items():
        act = bpy.data.actions.new(name); act.use_fake_user = True; arm.animation_data_create(); arm.animation_data.action = act; last = {}
        for f, p in enumerate(frames):
            for n in rig.ORDER:
                up = rig.up[n]; w = p.turn[n] @ rig.rest[n]; q = (p.turn[up] @ rig.rest[up]).inverted() @ w if up else w
                base = rig.rest[up].inverted() @ rig.rest[n] if up else rig.rest[n]; b = arm.pose.bones[n]; q = base.inverted() @ q
                if n in last and last[n].dot(q) < 0: q = -q
                last[n] = q; b.rotation_quaternion = q; b.keyframe_insert('rotation_quaternion', frame=f + 1)
                if n == 'Body': b.location = rig.m['Body'].to_3x3().inverted() @ (p.body - rig.at['Body']); b.keyframe_insert('location', frame=f + 1)
        act.frame_range  # noqa
    arm.animation_data.action = bpy.data.actions['aim']

def main():
    person, a, b, out = sys.argv[1:5]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 24
    one = Library(a, UAL1); keep = dict(one.acts); two = Library(b, UAL2); one.acts = keep; two.acts = {x.name.split('.')[0]: x for x in bpy.data.actions if x not in set(keep.values())}
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=person); mine = [o for o in bpy.data.objects if o not in old]
    arm = [o for o in mine if o.type == 'ARMATURE'][0]; arm.data.pose_position = 'POSE'; rig = Rig(arm); C = make(rig, one, two)
    for o in list(bpy.data.objects):
        if o not in mine: bpy.data.objects.remove(o)
    write(rig, C); bpy.context.scene.render.fps = FPS
    h = lambda n: C[n][0].places()['Head'].z / rig.at['Head'].z
    print('HEAD', {n: round(h(n), 2) for n in ('aim', 'aimf', 'low', 'lowf', 'lowl', 'kneel', 'prone')})
    print('CLIPS', {k: len(v) - 1 for k, v in C.items()})
    if len(sys.argv) > 5: bpy.ops.wm.save_as_mainfile(filepath=sys.argv[5])
    for o in mine:
        if o is not arm: bpy.data.objects.remove(o)
    # A second thing next to the skeleton: with only one, Unity folds it away and every bone's path is off by a step.
    keep = bpy.data.objects.new('Moves', None); bpy.context.scene.collection.objects.link(keep)
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); keep.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE', 'EMPTY'}, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.3, use_armature_deform_only=False)

if __name__ == '__main__': main()
