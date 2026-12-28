#!/bin/bash
# Plays the scene Night in Play Mode, alone. Needs the open editor. Every step is a line with OK or WRONG, also in Temp/Shots/night_loop.txt.
#   night-loop.sh           the whole evening, from the key to CONTINUE; without the hunter
#   night-loop.sh rooms     every room and door, with all locks taken away
#   night-loop.sh large     everything large, from the narrow corridor to the bedroom
#   night-loop.sh stashes   opens every place for loot in every room and takes what lies there
#   night-loop.sh loot      counts the loot in every room for three nights, and pictures of focus
#   night-loop.sh hides     into every cupboard, and looks around in it
#   night-loop.sh alive     every kind of loot in the hand, and who hears it
#   night-loop.sh parts     the first meeting with Gerald and all his parts, with CONTINUE halfway
#   night-loop.sh partsave  only whether given parts are kept
#   night-loop.sh hunter    he takes the player; only with the real hunter
# Pictures: Temp/Shots/night_*.png. Stops by itself within ten minutes, the stashes within twenty. Ends with 0 only when everything is right.
cd "$(dirname "$0")/.." || exit 1
seconds=540
case "$1" in
"") entry=Run; pictures='night_[0-9]*' ;;
rooms) entry=Rooms; pictures='night_all_*' ;;
large) entry=Large; pictures='night_large_*' ;;
stashes) entry=Stashes; seconds=1200; pictures='night_stash_*' ;;
loot) entry=Loot; pictures='night_loot_*' ;;
hides) entry=Hides; pictures='night_hide_*' ;;
alive) entry=Alive; pictures='night_alive_*' ;;
partsave) entry=PartSave; pictures='night_save_*' ;;
parts) entry=Parts; pictures='night_part_*' ;;
hunter) entry=Hunted; pictures='night_hunter_*' ;;
*) sed -n 2,13p "$0"; exit 1 ;;
esac
log=Temp/Shots/night_loop.txt; mkdir -p Temp/Shots; rm -f "$log"
find Temp/Shots -maxdepth 1 -name "$pictures.png" -delete
said=$(bash AgentScripts/trial.sh Night TryNightLoop "TryNightLoop.$entry" "[$seconds]" $((seconds + 40)) 2>&1)
if [ -s "$log" ]; then cat "$log"; else echo "it did not begin:"; echo "$said" | head -20; exit 1; fi
echo "$said" | grep -E '"(message|stackTrace)":' | head -6
tail -1 "$log" | grep -q "^NIGHT OK"
