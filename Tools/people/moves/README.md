The movements everybody in the game shares: gun up and stepping four ways, the same crouched, a knee, flat on the ground,
crawling, hits, a throw, a climb. Read by Life/Moves.cs from Resources/Packs/People/Moves_M.fbx and Moves_F.fbx.
1. pip install bpy==5.1.2. Get the two free (CC0) packs from opengameart.org: universal_animation_librarystandard.zip and
   universal_animation_library_2standard.zip (by Quaternius). Only the Godot .glb of each is needed.
2. python3 moves.py <Casual_Male.fbx> <pack 1 .glb> <pack 2 .glb> <Moves_M.fbx> [m.blend], and Casual2_Female for Moves_F.
3. python3 sheet.py m.blend out.jpg quarter aim lowf hitleg   shows them in a picture, one row each, no Unity.
The import (Editor/ModelImport.cs) throws away where bones sit, except the hips, so arms and legs keep their own length.
Distances of a stride are in Moves.cs (aimFar, lowFar): change them with the speeds in make().
