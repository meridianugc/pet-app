# capparts.sh "city:x0,z0,x1,z1@fx,fz;... city2:..." : the 20 street parts of each capital plus its own, four at a time. ONLYOWN=1 leaves the streets out.
cd /home/user/pet-app/Tools/preview; mkdir -p ~/pv/vc; [ -n "$KEEP" ] || rm -f ~/pv/vc/*
python3 - "$1" > ~/pv/caplist.txt <<'P'
import sys,os
U=(-306,-173,-49,71,191,305);A=(-289,-185,-81,19,113,209)
for e in sys.argv[1].split():
    c,_,own=e.partition(':')
    if not os.environ.get('ONLYOWN'):
        xs=(-322,-190,-64,60,184,330);zs=(-306,-180,-60,92,224)
        for i in range(5):
            for j in range(4):
                x0,x1,z0,z1=xs[i]-5,xs[i+1]+5,zs[j]-5,zs[j+1]+5
                p=[(u,a) for u in U for a in A if x0+4<u<x1-4 and z0+4<a<z1-4]
                p=[q for q in p if not(q[0]==-173 and False)]
                p.sort(key=lambda q:(q[0]-(x0+x1)/2)**2+(q[1]-(z0+z1)/2)**2)
                print(c,f"{x0},{z0},{x1},{z1}",f"{p[0][0]},{p[0][1]}")
    for o in filter(None,own.split(';')):
        b,f=o.split('@');print(c,b,f)
P
wc -l < ~/pv/caplist.txt
run() { timeout 280 ./part.sh $1 $2 $3 > ~/pv/vc/"$1_$2".txt 2>&1; }; export -f run
cat ~/pv/caplist.txt | xargs -P 4 -L 1 bash -c 'run "$0" "$1" "$2"'
cd ~/pv/vc; echo "pass $(grep -la "^PASS.*foot" *.txt | wc -l)"; for f in *.txt; do grep -qa "^PASS.*foot" "$f" && grep -qa "^PASS.*car" "$f" || { echo "--- $f"; tail -8 "$f" | cut -c1-170; }; done
