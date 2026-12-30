"""Build one car: python make.py NAME OUTDIR   (LITE=1 for the lighter copy traffic uses, saved as NAME-lo.blend)"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import autorow, legends, trucks, cars
name, out = sys.argv[1], sys.argv[2]
if name in autorow.CARS or name in legends.CARS or name in trucks.CARS:
    import legendlib as lib
    spec = autorow.CARS.get(name) or legends.CARS.get(name) or trucks.CARS[name]
else:
    import carlib as lib
    spec = cars.CARS[name]
print("BUILT", lib.build(spec, os.path.join(out, name + ("-lo" if os.environ.get("LITE") else "") + ".blend")))
