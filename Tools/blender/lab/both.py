"The lab in its place under the manor, by day: python3 both.py <out folder> name=x,y,z,tx,ty,tz[,lens] ... [night=1]"
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path += [HERE, os.path.join(HERE, '..', 'malibu')]
import bpy, lab, scene; P = lab.build()
from manor import *; from emit import *
SIZE = (960, 540); SPP = 14
opt = dict(a.split('=') for a in sys.argv[2:]); night = opt.pop('night', None); SIZE = tuple(map(int, opt.pop('size', '960x540').split('x'))); SPP = int(opt.pop('n', 14)); clear(); b = B(21); house(b); rb = B(22); rocks(rb); build(b); build(rb, 'Rock'); g = B(); g.quad('Plain#2F8FB8', (-400, -500, -1.3), (400, -500, -1.3), (400, -44, -1.3), (-400, -44, -1.3)); build(g, 'G')
for m, (T, N, C) in scene.flatten(P).items(): scene.mesh(m, T, N, C, scene.material(m))
stage(night=bool(night))
for k, v in opt.items(): v = [float(q) for q in v.split(',')]; shot(f'{sys.argv[1]}/both-{k}.png', v[:3], v[3:6], v[6] if len(v) > 6 else 24, SIZE, SPP)
