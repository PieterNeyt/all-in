#!/bin/bash
# before above after, the first row of each: pair.sh <name>
cd "$(dirname "$0")/../Pictures"; ffmpeg -v error -y -i "before/$1.png" -i "after/$1.png" -filter_complex "[0]crop=iw:ih/2:0:0[a];[1]crop=iw:ih/2:0:0[b];[a][b]vstack" "$1.png"
