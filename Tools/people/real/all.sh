export PY=/tmp/w/bv/bin/python; cd /tmp/w/pe
ls old | sed s/.fbx// | xargs -P4 -I{} bash -c '$PY build.py {} old out > s/b_{}.log 2>&1; grep -q LOD2 s/b_{}.log || tail -5 s/b_{}.log'
