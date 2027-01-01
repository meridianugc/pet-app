#!/bin/bash
# foot.sh <land> "x,z,yaw,meters" ["x,z,yaw,meters" ...]: walks each line on foot, four at a time, and says where it stops and how high it got.
cd ~/pv/bin; land=$1; shift
one() { d=out/foot$$; mkdir -p $d; echo "a 0 2 0 0 2 10 60" > foot$$.txt; echo "[$2] $(FOOT=$2 timeout 100 ~/pv/E/mono/bin/mono --optimize=all run.exe $1 $d foot$$.txt 320 2>&1 | grep -a FOOT | cut -c1-260)"; rm -rf $d foot$$.txt; }; export -f one
printf '%s\n' "$@" | xargs -P 4 -I{} bash -c "one $land '{}'"
