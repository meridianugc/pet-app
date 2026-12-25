# all.sh <python with bpy> <scratch folder> [install]: both vests for all 12 people, then copies them into the game
cd "$(dirname "$0")"; G=../../../Unity/PocketPetWorld/Assets/Resources/Packs; mkdir -p $2/tex
ls $G/People/*.fbx | xargs -n1 basename | sed s/.fbx// | OMP_NUM_THREADS=1 xargs -P4 -I{} sh -c "$1 vest.py {} $G/People $2 > $2/{}.log 2>&1; grep -E 'Error|around' $2/{}.log"
[ "$3" = install ] && mkdir -p $G/Gear/Tex && cp $2/Vest*.fbx $G/Gear/ && cp $2/tex/vest*.png $G/Gear/Tex/
true
