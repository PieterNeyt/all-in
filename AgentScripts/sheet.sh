#!/bin/bash
# Pictures Temp/Shots/<prefix>*.png in one: sheet.sh prefix columns [width]
cd "$(dirname "$0")/../Temp/Shots"; F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1); W=${3:-480}
ls $1*.png | sed "s/.*/file '&'/" > "$1.txt"; N=$(wc -l < "$1.txt"); "$F" -y -loglevel error -f concat -i "$1.txt" -vf "scale=$W:-1,tile=$2x$(( (N + $2 - 1) / $2 ))" -frames:v 1 "sheet $1.png"; echo "$N pictures"
