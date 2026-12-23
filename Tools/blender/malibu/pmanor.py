import sys, math
from manor import *; from emit import *
out = sys.argv[1]; views = sys.argv[2].split(",")
clear(); b = B(21); house(b); driveway(b); rb = B(22); rocks(rb)
d = B(); doors(d, 0); doors(d, 1); D = build(d, "Doors")
o = build(b); r = build(rb, "Rock"); print("house", tris(o), len(o.data.materials), "rock", tris(r))
g = B(); g.quad("Plain#2F8FB8", (-400, -500, -1.3), (400, -500, -1.3), (400, -44, -1.3), (-400, -44, -1.3)); g.quad("Sand#EAD9B0", (-400, -50, -.3), (400, -50, -.3), (400, 3, -.01), (-400, 3, -.01)); g.quad("Paver#8A8A8C", (-400, 3, 0), (400, 3, 0), (400, 90, 0), (-400, 90, 0)); build(g, "G")
stage()
V = dict(ocean=((-55, -175, 22), (0, -86, 11), 32), ocean2=((62, -165, 9), (4, -88, 12), 34), street=((8, 34, 5), (0, -40, 11), 26), court=((-12, -46, 15.5), (6, -86, 14.6), 22), air=((70, -30, 50), (0, -76, 10), 30), living=((-3, -82.5, 14.2), (8, -100, 13.0), 17), west=((-75, -120, 16), (-8, -80, 13), 32), hall=((4, -72, 14), (4, -90, 13.8), 20), sea=((-20, -190, 2), (4, -90, 9), 40))
for v in views: shot(f"{out}/manor-{v}.png", *V[v][:2], V[v][2], samples=14)
