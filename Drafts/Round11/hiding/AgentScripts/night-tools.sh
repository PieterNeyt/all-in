#!/bin/bash
# Tries hiding, the tools of Gerald, the three locks and the front door in the scene Night, alone. Needs the open editor.
# Every step is a line with OK or WRONG, also in Temp/Shots/night_tools.txt. Pictures: Temp/Shots/night_tools_*.png.
# Stops by itself within eight minutes. Ends with 0 only when everything is right.
cd "$(dirname "$0")/.." || exit 1
log=Temp/Shots/night_tools.txt; mkdir -p Temp/Shots; rm -f "$log"
find Temp/Shots -maxdepth 1 -name 'night_tools_*.png' -delete
said=$(bash AgentScripts/trial.sh Night TryNightTools TryNightTools.Run "[440]" 470 2>&1)
if [ -s "$log" ]; then cat "$log"; else echo "it did not begin:"; echo "$said" | head -20; exit 1; fi
echo "$said" | grep -E '"(message|stackTrace)":' | head -6
tail -1 "$log" | grep -q "^NIGHT OK"
