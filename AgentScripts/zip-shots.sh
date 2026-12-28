#!/bin/bash
# The burst of the zipper frame by frame: zip-shots.sh [gore 0 or 1] [scares 0 or 1]. One sheet: Temp/Shots/zip.png
cd "$(dirname "$0")/.."; rm -f Temp/Shots/zip_*.png
bash AgentScripts/trial.sh Trip ZipShots ZipShots.Run "[${1:-1},${2:-1}]" 120
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
"$F" -y -loglevel error -f image2 -pattern_type sequence -i /dev/null 2>/dev/null; L=Temp/Shots/zip_list.txt; for p in Temp/Shots/zip_[0-9]*.png; do echo "file '$(basename "$p")'"; done > $L
"$F" -y -loglevel error -f concat -i $L -vf "scale=640:-1,tile=3x6" -frames:v 1 Temp/Shots/zip.png
