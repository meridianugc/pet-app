#!/bin/bash
# The wall scan for one part of a city, in seconds instead of minutes: part.sh <land> x0,z0,x1,z1 [fromx,fromz] (local meters). PROBE=x,z shows what it knows there.
cd ~/pv/bin; mkdir -p out/part$$; echo "a 0 2 0 0 2 10 60" > part$$.txt; [ -n "$3" ] && export FROM=$3; BOX=$2 WALLS=1 ~/pv/E/mono/bin/mono --optimize=all run.exe $1 out/part$$ part$$.txt 640 | grep -vE "^stood|shut in"
rm -rf out/part$$ part$$.txt
