#!/bin/bash
# See a city without Unity: preview.sh <land id> [shots file or -] [width]. Pictures land in ~/pv/out/<land>. First run copies
# Unity's dlls out of the game's build image (needs Docker). "preview.sh build" only compiles.
set -e
here=$(cd "$(dirname "$0")" && pwd); P=~/pv; S=$here/../../Unity/PocketPetWorld/Assets; mkdir -p $P/bin $P/patched
if [ ! -d $P/E ]; then mkdir -p $P/E; docker run --rm -v $P:/pv unityci/editor:ubuntu-6000.3.30f1-ios-4 bash -c 'E=/opt/unity/Editor/Data; mkdir -p /pv/E/mono/lib/mono; cp -r $E/MonoBleedingEdge/bin $E/MonoBleedingEdge/etc /pv/E/mono/; cp -r $E/MonoBleedingEdge/lib/mono/{4.5,gac,4.7.1-api,net_4_x-linux} /pv/E/mono/lib/mono/; cp $E/MonoBleedingEdge/lib/*.so* /pv/E/mono/lib/ 2>/dev/null; cp -r $E/Managed/UnityEngine /pv/E/ue; cp $E/PlaybackEngines/iOSSupport/il2cpp/build/deploy_x86_64/Mono.Cecil*.dll /pv/E/; chmod -R a+rw /pv/E'; fi
MONO="$P/E/mono/bin/mono"; CSC="$MONO $P/E/mono/lib/mono/4.5/csc.exe -nologo -langversion:preview -nowarn:0618,0414,0649,0168,0219,0162,0108,0436,1701,1702"; NS=-r:$P/E/mono/lib/mono/4.5/Facades/netstandard.dll; UE=$(ls $P/E/ue/UnityEngine*.dll | sed 's/^/-r:/' | tr '\n' ' ')
if [ "$1" = build ] || [ ! -f $P/bin/run.exe ] || [ -n "$(find $S/PocketPet/Scripts $here -name '*.cs' -newer $P/bin/run.exe | head -1)" ]; then
  [ -f $P/UnityEngine.UI.dll ] || cp $HOME/cc/UnityEngine.UI.dll $P/ || { echo 'Run the compile check once first (/mnt/project-files/tools/cc): it makes UnityEngine.UI.dll'; exit 1; }; U=-r:$P/UnityEngine.UI.dll; cd $S/PocketPet/Scripts
  [ -f $P/game.dll ] && [ -z "$(find . $here/stub.cs -name '*.cs' -newer $P/game.dll | head -1)" ] || $CSC -t:library -out:$P/game.dll $U $NS $UE $here/stub.cs $(find . -name "*.cs" -not -path "./Net/*" -not -path "./Editor/*" -not -name "Lighting.cs" -not -name "OnePass.cs") | grep -v warning || true
  $CSC -t:library -out:$P/Shim.dll $NS $UE $U -r:$P/game.dll $here/Shim.cs | grep -v warning || true
  $CSC -out:$P/run0.exe $NS $UE $U -r:$P/game.dll -r:$P/Shim.dll $here/Run.cs | grep -v warning || true
  cp $P/E/Mono.Cecil*.dll $P/; $CSC -out:$P/patch.exe -r:$P/Mono.Cecil.dll $NS $here/patch.cs | grep -v warning || true
  $MONO $P/patch.exe $P/E/ue $P/Shim.dll $P/game.dll $P/bin $P $P/UnityEngine.UI.dll $P/E/mono/lib/mono; cp $P/Shim.dll $P/bin/; [ -d $P/bin/surf ] || python3 $here/bake.py $S $P/bin; cp $P/run0.exe $P/bin/run.exe
fi
[ "$1" = build ] && exit 0
out=$P/out/$1; rm -rf $out; mkdir -p $out /tmp/preview; cd $P/bin; J=${JOBS:-3}; for i in $(seq 0 $((J-1))); do PART=$i/$J $MONO --optimize=all run.exe $1 $out ${2:--} ${3:-960} > $out/log$i.txt 2>&1 & done; wait; cat $out/log?.txt | tee $out/log.txt; rm $out/log?.txt; python3 $here/sheet.py $out
