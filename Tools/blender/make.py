"""Build one car: python make.py NAME OUTDIR   (LITE=1 for the lighter copy traffic uses, saved as NAME-lo.blend)"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import autorow, legends, cars, civic
name, out = sys.argv[1], sys.argv[2]
if name in civic.CARS or name in autorow.CARS or name in legends.CARS:
    import legendlib as lib
    spec = civic.CARS.get(name) or autorow.CARS.get(name) or legends.CARS[name]
else:
    import carlib as lib
    spec = cars.CARS[name]
print("BUILT", lib.build(spec, os.path.join(out, name + ("-lo" if os.environ.get("LITE") else "") + ".blend")))
