#!/bin/bash
# pairs.sh <room> <view ...> : before on the left, after on the right, one line per view (brightened by curve=G for judging)
cd "$(dirname "$0")/../Pictures"; r=$1; shift; in=(); f=""; n=0; v=""
for x in "$@"; do in+=(-i before/${r}_${x}_s.png -i after/${r}_${x}_s.png); f+="[$((n*2)):v][$((n*2+1)):v]hstack[r$n];"; v+="[r$n]"; n=$((n+1)); done
[ $n = 1 ] && f+="[r0]null[o]" || f+="${v}vstack=$n[o]"; ffmpeg -v error -y "${in[@]}" -filter_complex "$f;[o]eq=gamma=${G:-1}[p]" -map "[p]" -frames:v 1 "$r $1${T}.png"
