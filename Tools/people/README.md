# Real-proportion people

Headless Blender (`pip install bpy`, Python 3.11) builds the 12 people in `Unity/PocketPetWorld/Assets/Resources/Packs/People`.

- Body: MakeHuman base mesh + targets (CC0) from github.com/makehumancommunity/mpfb2 (`/tmp/ext/mpfb2`), eyes from github.com/makehumancommunity/makehuman (`/tmp/ext/mh`).
- Rig: the original Quaternius skeleton names and rest axes (Bone, Body, Hips, Abdomen, Torso, Neck, Head, Shoulder/UpperArm/LowerArm/Fist, UpperLeg/LowerLeg/Foot). The body is posed into the Quaternius T-pose and every clip is retargeted by world rotation, so game code that turns bones by name still works. The original FBXs are read from git history (`orig/`).
- Looks: `people.py` (body shape, hair, outfit per model), `outfits.py` and `look.py` (skin paint + bake, eyes, lashes, hair, clothes cut from the MakeHuman helper meshes).
- Materials are named Skin, Eyes, Lashes, Hair, HairCards, Top_<fabric>, Under_<fabric>, Pants_<fabric>, Shoes_<fabric>, Sole_<fabric>; `Avatar.DressReal` loads `Packs/People/Tex/<fabric>` and tints it.
- Run: `python textures.py && ./runall.sh`; preview with `shot.py`.

## Layering checks

Pants stop about 4.5 cm under a closed top's hem and sit at least 9 mm inside it, and a tucked
shirt sits 6 mm inside the pants (outfits.py, `hem` / `tucked`). Before this, the pants sat 2 mm
under the top and pushed through it at the back once skinned and decimated.

- `poke.py -- file.fbx` casts view rays from 8 sides in the rest pose and idle/walk/sit/run frames
  and counts spots where an inner layer shows in front of the outer one (about 200 hits right at
  the hem edge are grazing rays, not real).
- `hemshot.py -- file.fbx out.png` renders the waist from 4 sides, standing and mid-walk, with the
  top green and the pants dark.
- `PEOPLE_DEST=/tmp/x/ bash runall.sh` builds into a scratch folder instead of the game.
