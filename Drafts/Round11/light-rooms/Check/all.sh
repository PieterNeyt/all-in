#!/bin/bash
# all.sh before|after <folder>: counts every room, six at a time
here="$(cd "$(dirname "$0")" && pwd -W)"; export FAST=1
for r in "Bedroom" "Arched corridor" "Library" "BathHouse" "Chair room" "Portrait gallery" "Dining hall"; do bash "$here/run.sh" $1 "$2" "$r" count list > "$2/$1 $r.txt" 2>&1 & done; wait
grep -h "view average" "$2/$1 "*.txt
