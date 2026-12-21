# Real-proportion people

Headless Blender (`pip install bpy`, Python 3.11) builds the 12 people in `Unity/PocketPetWorld/Assets/Resources/Packs/People`.

- Body: MakeHuman base mesh + targets (CC0) from github.com/makehumancommunity/mpfb2 (`/tmp/ext/mpfb2`), eyes from github.com/makehumancommunity/makehuman (`/tmp/ext/mh`).
- Rig: the original Quaternius skeleton names and rest axes (Bone, Body, Hips, Abdomen, Torso, Neck, Head, Shoulder/UpperArm/LowerArm/Fist, UpperLeg/LowerLeg/Foot). The body is posed into the Quaternius T-pose and every clip is retargeted by world rotation, so game code that turns bones by name still works. The original FBXs are read from git history (`orig/`).
- Looks: `people.py` (body shape, hair, outfit per model), `outfits.py` and `look.py` (skin paint + bake, eyes, lashes, hair, clothes cut from the MakeHuman helper meshes).
- Materials are named Skin, Eyes, Lashes, Hair, HairCards, Top_<fabric>, Under_<fabric>, Pants_<fabric>, Shoes_<fabric>, Sole_<fabric>; `Avatar.DressReal` loads `Packs/People/Tex/<fabric>` and tints it.
- Run: `python textures.py && ./runall.sh`; preview with `shot.py`.
