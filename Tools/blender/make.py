import sys, importlib
sys.path.insert(0, "/home/user/car")
import carlib, cars
name = sys.argv[1]
carlib.build(cars.CARS[name], f"/home/user/car/out/{name}/{name}.blend")
print("BUILT", name)
