#!/bin/bash
# Two games in Play Mode, only for what breaks them: errors in the log and things that cannot be done. Needs the open editor.
#   break.sh           both, one after the other
#   break.sh first     from NEW GAME to CONTINUE: the abilities, midnight, all loot, caught, on a hook and down again
#   break.sh death     a friend dies, comes back in the witch room; one o'clock, CONTINUE while dead, alone on a hook, nobody left
# Every step is a line with OK or NOT OK, also in Temp/Shots/break.txt (of the last one); a step that went wrong has a picture Temp/Shots/break_*.png.
# Each stops by itself within six minutes. Ends with 0 only when everything is right.
cd "$(dirname "$0")/.." || exit 1
case "$1" in
"") bash AgentScripts/break.sh first; a=$?; bash AgentScripts/break.sh death && exit $a; exit 1 ;;
first) scene=Menu; entry=Run ;;
death) scene=Night; entry=Death ;;
*) sed -n 3,5p "$0"; exit 1 ;;
esac
log=Temp/Shots/break.txt; mkdir -p Temp/Shots; rm -f "$log"
find Temp/Shots -maxdepth 1 -name 'break_*.png' -delete
said=$(bash AgentScripts/trial.sh $scene TryBreak TryBreak.$entry "[330]" 345 2>&1)
if [ -s "$log" ]; then cat "$log"; else echo "it did not begin:"; echo "$said" | head -20; exit 1; fi
tail -1 "$log" | grep -q "BREAK " || { echo "BREAK NOT OK: it hangs after the last line above"; echo "$said" | head -10; }
echo "$said" | grep -E '"(message|stackTrace)":' | head -6
tail -1 "$log" | grep -q "BREAK OK"
