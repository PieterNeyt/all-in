#!/bin/bash
# sheetof.sh out.png files...: one sheet, four beside each other
FF=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1); O="$1"; shift; IN=(); G=""; A=""; P=""; i=0
for f in "$@"; do IN+=(-i "$f"); G+="[$i]scale=640:360,setsar=1,format=rgb24[p$i];"; A+="[p$i]"; P+="${P:+|}$((i%3*640))_$((i/3*360))"; i=$((i+1)); done
"$FF" -y -loglevel error "${IN[@]}" -filter_complex "$G${A}xstack=inputs=$i:layout=$P:fill=black" -frames:v 1 "$O"
