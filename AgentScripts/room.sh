#!/bin/bash
# One room by name: makes it, checks it and takes its pictures (Temp/Shots/<name> *.png and one sheet).
# room.sh Bedroom          everything
# room.sh Bedroom place    everything, but without making its models again
# room.sh Bedroom check    only the checks
# room.sh Bedroom look     only the pictures
cd "$(dirname "$0")/.."
ROOM="$1"; WHAT="${2:-all}"
[ -z "$ROOM" ] && { echo "Which room?"; exit 1; }
call(){ OUT=$(unity command --project-path . script "$@" < /dev/null 2>&1) || { echo "$OUT"; exit 1; }; OUT=$(echo "$OUT" | sed 's/\\n/\n/g' | grep -vE "^(compileMs|executeMs|assemblyName|entry|diagnostics)"); }
run(){ call run --timeout 580 --file "AgentScripts/$1.cs" --entry "$1.$2" --args "$3"; }
MODELS=true; [ "$WHAT" = place ] && MODELS=false
if [ "$WHAT" = all ] || [ "$WHAT" = place ]; then call eval --timeout 580 "return RoomMaker.Make(\"$ROOM\", $MODELS);"; echo "$OUT"; fi
if [ "$WHAT" != look ]; then
  run RoomCheck All "[\"$ROOM\"]"; echo "$OUT"
  PREFAB=$(echo "$OUT" | grep -oE "Assets/Rooms/.*\.prefab" | head -1)
  run Flat Find "[\"$PREFAB\",\"\"]"; echo "Surfaces in the same plane:"; echo "$OUT" | head -15
fi
if [ "$WHAT" != check ]; then
  run RoomCheck Look "[\"$ROOM\"]"
  mapfile -t FILES < <(echo "$OUT" | grep -oE "Temp/Shots/.*\.png")
  IN=(); GRAPH=""; ALL=""; PLACES=""
  for i in "${!FILES[@]}"; do IN+=(-i "${FILES[$i]}"); GRAPH+="[$i]scale=960:540[p$i];"; ALL+="[p$i]"; PLACES+="${PLACES:+|}$((i % 2 * 960))_$((i / 2 * 540))"; done
  FF=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
  "$FF" -y -loglevel error "${IN[@]}" -filter_complex "$GRAPH${ALL}xstack=inputs=${#FILES[@]}:layout=$PLACES:fill=black" -frames:v 1 "Temp/Shots/$ROOM sheet.png" && echo "Temp/Shots/$ROOM sheet.png"
fi
