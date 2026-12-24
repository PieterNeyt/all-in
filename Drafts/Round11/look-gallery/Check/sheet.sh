#!/bin/bash
# sheet.sh <out.png> <columns> <pictures> ...
out="$1"; c="$2"; shift 2; n=$#; a=(); for f in "$@"; do a+=(-i "$f"); done; r=$(( (n + c - 1) / c )); lay=""; for ((i=0;i<n;i++)); do lay+="$((i % c * 960))_$((i / c * 540))|"; done
ffmpeg -v error -y "${a[@]}" -filter_complex "xstack=inputs=$n:layout=${lay%|}:fill=black" -frames:v 1 "$out"
