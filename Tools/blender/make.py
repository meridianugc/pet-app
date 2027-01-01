"""Build one car: python make.py NAME OUTDIR   (LITE=1 for the lighter copy traffic uses, saved as NAME-lo.blend)"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import autorow, legends, trucks, brandcars, worldcars, civic, cars
name, out = sys.argv[1], sys.argv[2]
for made in (civic, autorow, legends, trucks, brandcars, worldcars):
    if name in made.CARS:
        import legendlib as lib
        spec = made.CARS[name]; break
else:
    import carlib as lib
    spec = cars.CARS[name]
print("BUILT", lib.build(spec, os.path.join(out, name + ("-lo" if os.environ.get("LITE") else "") + ".blend")))
