#!/bin/bash
# Compiles every phone plugin the way Unity's Xcode project does, and runs the shared shape blocks on this Mac's
# graphics chip. Used by .github/workflows/metal.yml and testflight.yml.
set -e
cd "$(dirname "$0")/../.."
OUT=$(mktemp -d)
bad=0
for f in Assets/Plugins/iOS/*.mm; do
  if xcrun -sdk iphoneos clang++ -arch arm64 -miphoneos-version-min=15.0 -std=c++17 -fobjc-arc -c "$f" -o "$OUT/phone.o" 2> "$OUT/said.txt"; then echo "PLUGIN $f compiles for the phone"
  else echo "PLUGIN $f does NOT compile"; grep "error" "$OUT/said.txt" | head -5; bad=1; fi
done
# The plugin with ARC, as on the phone; the test counts its references itself.
clang++ -std=c++17 -O1 -fobjc-arc -c Assets/Plugins/iOS/PocketPetShapes.mm -o "$OUT/plugin.o"
clang++ -std=c++17 -O1 -fno-objc-arc -framework Foundation -framework Metal "$OUT/plugin.o" Tools/metal/shapestest.mm -o "$OUT/shapes"
"$OUT/shapes"
echo "With Metal's own checks on:"
MTL_DEBUG_LAYER=1 "$OUT/shapes"
echo "Letting go of a buffer twice shows up here:"
MallocScribble=1 MallocCheckHeapEach=20000 "$OUT/shapes"
clang++ -std=c++17 -O1 -fobjc-arc -framework Foundation -framework Metal -weak_framework MetricKit Assets/Plugins/iOS/PocketPetReports.mm Tools/metal/chiptest.mm -o "$OUT/chip" 2> "$OUT/said.txt" || { grep error "$OUT/said.txt" | head -5; exit 1; }
"$OUT/chip" || echo "The meter is only a note in perf.txt: this doesn't stop a build"
clang++ -std=c++17 -O1 -fobjc-arc -framework Foundation -framework Metal Assets/Plugins/iOS/PocketPetPasses.mm Tools/metal/passestest.mm -o "$OUT/passes" 2> "$OUT/said.txt" || { grep error "$OUT/said.txt" | head -5; exit 1; }
MTL_DEBUG_LAYER=1 "$OUT/passes" || bad=1
exit $bad
