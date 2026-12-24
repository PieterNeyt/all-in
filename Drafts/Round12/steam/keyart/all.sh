#!/bin/bash
# all.sh <folder for the raw pictures>: every idea in both shapes, with the name, into Pictures. Needs node, ffmpeg and Chrome or Edge. Not Unity.
cd "$(dirname "$0")"; F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1); o="$1"
for i in skeleton chair smile; do for k in wide tall; do node draw.mjs $i $k "$o" & done; done; wait
node title.mjs "$F" "$o" Pictures
for i in skeleton chair smile; do "$F" -y -loglevel error -i "Pictures/$i 616x353.png" -i "Pictures/$i 600x900.png" -filter_complex "[0]pad=640:900:12:273:0x202020[a];[a][1]hstack" "$o/$i.png"; done
"$F" -y -loglevel error -i "$o/skeleton.png" -i "$o/chair.png" -i "$o/smile.png" -filter_complex "hstack=3" Pictures/sheet.png
