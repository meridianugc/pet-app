# Blender model scripts

Game models built from Python with Blender (no clicking, no Mac needed). Runs headless in the cloud:

```
uv venv -p 3.11 bvenv && uv pip install -p bvenv/bin/python bpy     # Blender 5.0 as a Python module
bvenv/bin/python build_car.py out                                   # builds out/tuner_car.blend
bvenv/bin/python render.py out/tuner_car.blend out/shots 1400 48    # studio previews (STOCK=1 hides kit, NIGHT=1 night)
bvenv/bin/python export_fbx.py out/tuner_car.blend bl-tuner-r.fbx   # FBX for Unity
```

The FBX goes in `Unity/PocketPetWorld/Assets/Resources/Packs/Vehicles/` with a `bl-` name.
`BlenderCar.cs` turns its named materials (Paint, Stripe, Glass, Chrome...) into URP materials,
hides the `Kit_*` parts until they are bought, and uses `HeadLamps` / `BrakeLights` as the car's lamps.

## Cars

`autorow.py` holds the 16 Row Motors cars, `legends.py` the 24 Legends cars; both use `legendlib.py`. `cars.py` + `carlib.py` are the older
builder, still used for the police car, taxi, vans and the Phantom.

```
python make.py bl-wagon out && python export_fbx.py out/bl-wagon.blend bl-wagon.fbx
LITE=1 python make.py bl-wagon out && python export_fbx.py out/bl-wagon-lo.blend bl-wagon-lo.fbx    # traffic and parked cars load NAME-lo when it exists
```

## Guns (Tools/blender/guns)

54 real guns, modeled to size. `gunlib.py` has the building blocks and materials, `handguns.py` and `longguns.py` the guns.

```
python textures.py                                  # wood, steel and polymer detail maps (copy tex/ to Resources/Packs/Guns/tex)
PY=bvenv/bin/python bash all.sh OUT --fbx DIR       # every gun as FBX -> Assets/Resources/Packs/Guns
PY=bvenv/bin/python bash all.sh OUT --render        # studio pictures -> Assets/Resources/PocketPet/GunRenders
python photos.py find WORK                          # licensed photo candidates from Wikimedia Commons
python photos.py use WORK DEST picks.txt            # chosen photos + credits.txt -> Assets/Resources/PocketPet/GunPhotos
```

`Arms.cs` lists the guns; its `Key` is the file name used by the model, the render and the photos.
