import sys, math
sys.argv = sys.argv[:1] + sys.argv[1:]
from houses import *; from emit import *
name = sys.argv[1]; beach = sys.argv[2] == "beach"; out = sys.argv[3]; views = sys.argv[4] if len(sys.argv) > 4 else "so"
clear(); b = DESIGNS[name](beach); o = build(b); f = build(far_builder(b), "Far"); f.hide_render = True
print(name, "tris", tris(o), "mats", len(o.data.materials), "far", tris(f))
g = B(); g.quad("Paver#8C8A86" if 0 else "Sand#B9B4AA", (-60, 1.3, 0), (60, 1.3, 0), (60, 40, 0), (-60, 40, 0)); g.quad("Sand#EAD9B0", (-60, -60, -.02), (60, -60, -.02), (60, 1.3, -.02), (-60, 1.3, -.02)) if beach else g.quad("Leaf#7FA255", (-60, -60, -.02), (60, -60, -.02), (60, 1.3, -.02), (-60, 1.3, -.02)); build(g, "G")
stage()
if "s" in views: shot(f"{out}/{name}-{sys.argv[2]}-street.png", (13, 21, 4.2), (0, -5, 4.2), 30)
if "o" in views: shot(f"{out}/{name}-{sys.argv[2]}-ocean.png", (-15, -45, 7), (0, -12, 4.5), 34)
