#!/bin/sh
# L3 Debloat by soybean_alien
# GPL-3.0 License
# sh build-all.sh <work folder> <themes folder>: builds every picked theme, four Chrome windows at a time.
here=$(cd "$(dirname "$0")" && pwd); work=$1; out=$2
nums=$(python -c "import json,sys;print(' '.join(map(str,json.load(open(sys.argv[1])))))" "$here/picks.json")
i=0; for w in 0 1 2 3; do eval "g$w="; done
for n in $nums; do w=$((i % 4)); eval "g$w=\"\$g$w $n\""; i=$((i + 1)); done
for w in 0 1 2 3; do eval "node \"$here/compile.mjs\" $((9310 + w)) \"$work\" \$g$w > \"$work/compile$w.log\" 2>&1 &"; done
wait
python "$here/pack.py" "$work" "$out" $nums > "$work/pack.log" 2>&1
echo finished
