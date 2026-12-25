# Vests

The street vest and the tactical vest, cut to each of the 12 people. Needs `pip install bpy scipy pillow` (Python 3.11).

- `vest.py <name> <People folder> <out>`: measures the body, lays every piece on it, copies the skeleton, and tucks long hair into the collar. Three levels (`Vest2_LOD0-2`), bullet holes (`Vest2_Hit1-7`), hair (`Hair_LOD0-2`).
- `paint.py`: draws the cloth, webbing, stitches and patches. One sheet per vest, shared by everyone.
- `all.sh <python> <scratch folder> install`: all 12, copied into `Resources/Packs/Gear`.
- `shot.py`: quick preview in any clip, from any side.
- In the game: `Vests.cs` (wearing, holes), `ModelImport.cs` (pictures). Change a person in `../real` and run `all.sh` again.
