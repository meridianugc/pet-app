#!/bin/bash
# Looks for walls you can't see in whole cities, without Unity or a test machine: walls.sh <land id>... (about ten minutes each,
# four at a time). The same scan as the "wallscan" tours; results in ~/pv/walls/<land>.txt. Build first: preview.sh build.
P=~/pv; B=$P/scan-$$; cp -r $P/bin $B; mkdir -p $P/walls; echo "0 2 0 0 2 10 60" | sed 's/^/a /' > $B/one.txt
printf '%s\n' "$@" | xargs -P ${JOBS:-4} -I{} bash -c "cd $B; mkdir -p out/{}; WALLS=1 $P/E/mono/bin/mono --optimize=all run.exe {} out/{} one.txt 640 > $P/walls/{}.log 2>&1; [ -f out/{}/walls.txt ] && cp out/{}/walls.txt $P/walls/{}.txt || echo 'the scan broke, see the log' > $P/walls/{}.txt"
rm -rf $B
