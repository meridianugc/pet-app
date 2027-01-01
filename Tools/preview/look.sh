# look.sh "city city ..." shotsfile|- width : builds nothing, four cities at a time, prints problems, makes sheets /tmp/<city>-N.jpg
cd /home/user/pet-app/Tools/preview; S=${2:--}; W=${3:-640}; n=0
for c in $1; do f=$S; [ "$S" = own ] && f=/tmp/shots-$c.txt; (JOBS=${JOBS:-1} ./preview.sh $c $f $W >/tmp/pv-$c.txt 2>&1)& n=$((n+1)); [ $((n%4)) = 0 ] && wait; done; wait
for c in $1; do echo "== $c"; grep -a "ERROR\|BROKE\|BLOCKED\|NO DOOR\|stroll\|NOT FOUND\|built in" ~/pv/out/$c/log.txt | cut -c1-220; python3 ~/pv/sheet.py $c $c-; done
