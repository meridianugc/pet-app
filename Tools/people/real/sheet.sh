# sheet.sh out.jpg "name view skin hair top pants clip frame shapes" ...
cd /tmp/w/pe; out=$1; shift; i=0; fs=""
for a in "$@"; do set -- $a; $PY shot.py $1 s/x$i.png $2 ${@:3} > s/log$i 2>&1 & fs="$fs s/x$i.png"; i=$((i+1)); [ $((i%2)) = 0 ] && wait; done; wait
$PY - $out $fs <<'P'
import sys; from PIL import Image
f=sys.argv[2:]; n=min(4,len(f)); W=Image.new('RGB',(500*n,660*((len(f)+n-1)//n)))
for i,k in enumerate(f): W.paste(Image.open(k).convert('RGB'),(i%n*500,i//n*660))
W.save(sys.argv[1])
P
