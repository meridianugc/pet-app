# bash all.sh OUT "extra args" : every gun, four at a time
P=${PY:-python}; O=$1; shift
N=$($P -c "import sys;sys.path.insert(0,'$(dirname $0)');import re;s=open('$(dirname $0)/build.py').read();import longguns;print(' '.join(re.findall(r'(\w+)=handguns',s)+list(longguns.ALL)))" 2>/dev/null)
echo $N | xargs -n 1 -P 4 $P $(dirname $0)/build.py $O $@ 2>&1 | grep "GUN\|Error\|line"
