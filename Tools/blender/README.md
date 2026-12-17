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
